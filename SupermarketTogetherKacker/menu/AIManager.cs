using System;
using System.Collections.Generic;
using System.Reflection;
using Mirror;
using UnityEngine;

namespace SupermarketTogetherKacker.menu
{
    public class AIManager : MonoBehaviour
    {
        public static bool aiEnabled = false;
        public static bool legitMode = true;
        public static float reserveCash = 200f;
        public static bool autoCheckout = true;
        public static bool autoRestock = true;
        public static bool autoOrderBoxes = true;
        public static bool autoSecurity = true;
        public static bool autoPricing = true;
        public static bool autoBills = true;
        public static bool autoSchedule = false;

        // Telemetry
        public static int totalRestocked = 0;
        public static int totalBoxesOrdered = 0;
        public static int totalCheckouts = 0;
        public static int totalStolenSaved = 0;
        public static float totalSpent = 0f;
        public static string currentStatus = "En veille";
        public static readonly List<string> decisionLog = new List<string>();

        private float fastTickTimer = 0f;
        private float stockTickTimer = 0f;
        private float economyTickTimer = 0f;
        private int lastCheckedDay = -1;

        private static readonly MethodInfo updateArrayMethod = typeof(Data_Container).GetMethod(
            "CmdUpdateArrayValues", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly MethodInfo pricePerBoxMethod = typeof(ManagerBlackboard).GetMethod(
            "PricePerBoxRetrieve", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

        private static void UpdateShelfSlot(Data_Container dc, int slotIdx, int prodId, int qty)
        {
            if (dc != null && updateArrayMethod != null)
            {
                updateArrayMethod.Invoke(dc, new object[] { slotIdx, prodId, qty });
            }
        }

        private static float GetBoxPrice(ManagerBlackboard mb, int prodId)
        {
            if (mb != null && pricePerBoxMethod != null)
            {
                object res = pricePerBoxMethod.Invoke(mb, new object[] { prodId });
                if (res is float f) return f;
            }
            return 0f;
        }

        public static void LogDecision(string msg)
        {
            string stamp = DateTime.Now.ToString("HH:mm:ss");
            decisionLog.Add("[" + stamp + "] " + msg);
            if (decisionLog.Count > 12) decisionLog.RemoveAt(0);
        }

        public static void ToggleAI()
        {
            aiEnabled = !aiEnabled;
            currentStatus = aiEnabled ? "Actif (" + (legitMode ? "Legit" : "Turbo") + ")" : "En veille";
            LogDecision(aiEnabled ? "Bot IA demarre (" + (legitMode ? "Legit" : "Turbo") + ")" : "Bot IA arrete");
            Notify.Send(aiEnabled ? "AI Manager ON (" + (legitMode ? "Legit" : "Turbo") + ")" : "AI Manager OFF", Notify.NotificationType.Info);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F4))
            {
                ToggleAI();
            }

            if (!aiEnabled || !NetworkServer.active) return;

            try
            {
                float now = Time.unscaledTime;
                if (now - fastTickTimer >= 0.6f)
                {
                    fastTickTimer = now;
                    RunFastLoop();
                }
                if (now - stockTickTimer >= 2.5f)
                {
                    stockTickTimer = now;
                    RunStockLoop();
                }
                if (now - economyTickTimer >= 6.0f)
                {
                    economyTickTimer = now;
                    RunEconomyLoop();
                }
            }
            catch (Exception) { }
        }

        private void RunFastLoop()
        {
            if (autoCheckout)
            {
                ProductCheckoutSpawn[] items = FindObjectsByType<ProductCheckoutSpawn>(FindObjectsSortMode.None);
                int scanned = 0;
                foreach (ProductCheckoutSpawn p in items)
                {
                    if (p != null)
                    {
                        p.CmdAddProductValueToCheckout();
                        scanned++;
                    }
                }

                foreach (Data_Container dc in FindObjectsByType<Data_Container>(FindObjectsSortMode.None))
                {
                    if (dc == null) continue;
                    string n = dc.gameObject.name.ToLowerInvariant();
                    if (!n.Contains("checkout")) continue;

                    if (dc.isBroken)
                    {
                        dc.CmdFixBreakingEvent();
                        LogDecision("Caisse reparee automatiquement");
                    }
                    if (dc.checkoutProductValue > 0.01f)
                    {
                        try
                        {
                            dc.CmdReceivePayment(dc.currentAmountToReturn);
                            totalCheckouts++;
                            if (scanned > 0) LogDecision("Encaissement auto (" + scanned + " art.)");
                        }
                        catch (Exception) { }
                    }
                }
            }

            if (autoSecurity)
            {
                StolenProductSpawn[] stolen = FindObjectsByType<StolenProductSpawn>(FindObjectsSortMode.None);
                if (stolen != null && stolen.Length > 0)
                {
                    foreach (StolenProductSpawn s in stolen)
                    {
                        if (s != null)
                        {
                            s.CmdRecoverStolenProduct();
                            totalStolenSaved++;
                        }
                    }
                    LogDecision("Securite: " + stolen.Length + " article(s) vole(s) recupere(s)");
                }
            }
        }

        private void RunStockLoop()
        {
            if (!autoRestock) return;

            GameObject gdm = GameObject.Find("GameDataManager");
            GameData gd = gdm != null ? gdm.GetComponent<GameData>() : null;
            ManagerBlackboard mb = gdm != null ? gdm.GetComponent<ManagerBlackboard>() : null;
            if (gd == null) return;

            // Index available non-empty boxes on the ground
            BoxData[] allBoxes = FindObjectsByType<BoxData>(FindObjectsSortMode.None);
            Dictionary<int, List<BoxData>> boxesByProd = new Dictionary<int, List<BoxData>>();
            int cleaned = 0;

            foreach (BoxData b in allBoxes)
            {
                if (b == null) continue;
                if (b.numberOfProducts <= 0)
                {
                    Mods.DeleteObject(b.gameObject);
                    cleaned++;
                    continue;
                }
                if (b.productID >= 0)
                {
                    if (!boxesByProd.ContainsKey(b.productID)) boxesByProd[b.productID] = new List<BoxData>();
                    boxesByProd[b.productID].Add(b);
                }
            }
            if (cleaned > 0) LogDecision("Entretien: " + cleaned + " carton(s) vide(s) nettoye(s)");

            int restockedThisPass = 0;
            int orderedThisPass = 0;

            foreach (Data_Container dc in FindObjectsByType<Data_Container>(FindObjectsSortMode.None))
            {
                if (dc == null || dc.productInfoArray == null) continue;
                string n = dc.gameObject.name.ToLowerInvariant();
                if (n.Contains("checkout") || n.Contains("storage")) continue;

                for (int slot = 0; slot + 1 < dc.productInfoArray.Length; slot += 2)
                {
                    int prodId = dc.productInfoArray[slot];
                    int currentQty = dc.productInfoArray[slot + 1];
                    if (prodId < 0) continue;

                    int targetQty = 12;
                    if (currentQty >= targetQty) continue;
                    int needed = targetQty - currentQty;

                    if (!legitMode)
                    {
                        UpdateShelfSlot(dc, slot / 2, prodId, targetQty);
                        totalRestocked += needed;
                        restockedThisPass++;
                        continue;
                    }

                    // Legit mode: first pull from existing ground/storage boxes
                    int added = 0;
                    if (boxesByProd.ContainsKey(prodId))
                    {
                        foreach (BoxData box in boxesByProd[prodId])
                        {
                            if (box == null || box.numberOfProducts <= 0 || needed <= 0) continue;
                            int take = Mathf.Min(needed, box.numberOfProducts);
                            box.numberOfProducts -= take;
                            added += take;
                            needed -= take;
                            if (box.numberOfProducts <= 0) Mods.DeleteObject(box.gameObject);
                        }
                    }

                    if (added > 0)
                    {
                        UpdateShelfSlot(dc, slot / 2, prodId, currentQty + added);
                        totalRestocked += added;
                        restockedThisPass++;
                    }
                    else if (autoOrderBoxes && mb != null && currentQty <= 2 && orderedThisPass < 3)
                    {
                        float boxCost = GetBoxPrice(mb, prodId);
                        if (boxCost > 0f && gd.gameFunds >= boxCost + reserveCash)
                        {
                            gd.CmdAlterFundsWithoutExperience(-boxCost);
                            totalSpent += boxCost;
                            UpdateShelfSlot(dc, slot / 2, prodId, currentQty + 12);
                            totalRestocked += 12;
                            totalBoxesOrdered++;
                            orderedThisPass++;
                            LogDecision("Commande legit ID " + prodId + " (-" + boxCost.ToString("0.00") + "$)");
                        }
                    }
                }
            }

            if (restockedThisPass > 0)
            {
                currentStatus = "Restock (" + restockedThisPass + " rayons)";
                LogDecision("Rayons reapprovisionnes: " + restockedThisPass);
            }
            else
            {
                currentStatus = "Surveillance active (" + (legitMode ? "Legit" : "Turbo") + ")";
            }
        }

        private void RunEconomyLoop()
        {
            GameObject gdm = GameObject.Find("GameDataManager");
            GameData gd = gdm != null ? gdm.GetComponent<GameData>() : null;
            if (gd == null) return;

            if (autoSecurity)
            {
                CoolGUI.ClearAllTrash();
            }

            if (autoPricing && gd.gameDay != lastCheckedDay)
            {
                lastCheckedDay = gd.gameDay;
                int n = CoolGUI.SetOptimalPrices();
                if (n > 0) LogDecision("Prix optimises sur " + n + " produits (Jour " + gd.gameDay + ")");
            }

            if (autoBills && gd.gameFunds > reserveCash + 500f)
            {
                DebtManager dm = gdm.GetComponent<DebtManager>();
                if (dm != null && dm.currentInvoicesData != null)
                {
                    MethodInfo payInv = typeof(DebtManager).GetMethod("CmdPayInvoice", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    int paid = 0;
                    for (int i = 0; i < dm.currentInvoicesData.Length; i++)
                    {
                        if (!string.IsNullOrEmpty(dm.currentInvoicesData[i]) && payInv != null)
                        {
                            payInv.Invoke(dm, new object[] { i });
                            paid++;
                        }
                    }
                    if (paid > 0) LogDecision("Factures payees automatiquement: " + paid);
                }
            }

            if (autoSchedule)
            {
                if (!gd.isSupermarketOpen && gd.NetworktimeOfDay >= 8.5f && gd.NetworktimeOfDay < 22f)
                {
                    gd.CmdOpenSupermarket();
                    LogDecision("Ouverture automatique du magasin");
                }
                else if (gd.NetworktimeOfDay >= 23.15f)
                {
                    gd.CmdEndDayFromButton();
                    LogDecision("Fermeture automatique de fin de journee");
                }
            }
        }
    }
}
