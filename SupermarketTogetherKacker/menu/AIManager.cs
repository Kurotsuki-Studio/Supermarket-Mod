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
        public static bool autoOrderBoxes = false;
        public static bool autoSecurity = true;
        public static bool autoPricing = true;
        public static bool autoBills = false;
        public static bool autoSchedule = false;
        public static bool autoExpand = false;
        public static bool autoBuildShelves = false;
        public static bool autoPromos = true;
        public static bool aiAvatarEnabled = true;

        // Telemetry
        public static int totalRestocked = 0;
        public static int totalBoxesOrdered = 0;
        public static int totalCheckouts = 0;
        public static int totalStolenSaved = 0;
        public static int totalShelvesBuilt = 0;
        public static float totalSpent = 0f;
        public static int liveLowStockCount = 0;
        public static int liveCustomersCount = 0;
        public static string currentStatus = "En veille";
        public static readonly List<string> decisionLog = new List<string>();

        private float fastTickTimer = 0f;
        private float stockTickTimer = 0f;
        private float economyTickTimer = 0f;
        private float growthTickTimer = 0f;
        private float patrolTimer = 0f;
        private int patrolIndex = 0;
        private float lastOrderTime = -999f;
        private float lastExpandTime = -999f;
        private int lastCheckedDay = -1;
        private bool hasActiveTask = false;
        private Vector3 currentTaskPos = Vector3.zero;
        private float currentTaskStartTime = -999f;
        private NPC_Info avatarNpc = null;
        private GameObject fallbackAvatar = null;
        private bool avatarConfigured = false;
        private bool hireAttempted = false;
        private float hireAttemptTime = -999f;
        private float avatarScanTimer = 0f;

        private static readonly MethodInfo updateArrayMethod = typeof(Data_Container).GetMethod(
            "CmdUpdateArrayValues", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly MethodInfo updateStorageArrayMethod = typeof(Data_Container).GetMethod(
            "CmdUpdateArrayValuesStorage", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly MethodInfo pricePerBoxMethod = typeof(ManagerBlackboard).GetMethod(
            "PricePerBoxRetrieve", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

        private static void UpdateShelfSlot(Data_Container dc, int slotIdx, int prodId, int qty)
        {
            if (dc != null && updateArrayMethod != null)
            {
                updateArrayMethod.Invoke(dc, new object[] { slotIdx, prodId, qty });
            }
        }

        private static void UpdateStorageSlot(Data_Container dc, int slotIdx, int prodId, int qty)
        {
            if (dc != null && updateStorageArrayMethod != null)
            {
                updateStorageArrayMethod.Invoke(dc, new object[] { slotIdx, qty > 0 ? prodId : -1, Mathf.Max(0, qty) });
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

        public static void ApplyPreset(int preset)
        {
            if (preset == 0) // Assistant Legit (0$ depense)
            {
                legitMode = true; autoCheckout = true; autoRestock = true; autoOrderBoxes = false;
                autoSecurity = true; autoPricing = true; autoBills = false; autoSchedule = false;
                autoExpand = false; autoBuildShelves = false; aiEnabled = true;
                LogDecision("Preset: Assistant Legit (0$ depense)");
            }
            else if (preset == 1) // Pilote Auto Total (Legit avec budget)
            {
                legitMode = true; autoCheckout = true; autoRestock = true; autoOrderBoxes = true;
                autoSecurity = true; autoPricing = true; autoBills = true; autoSchedule = true;
                autoExpand = true; autoBuildShelves = false; aiEnabled = true;
                LogDecision("Preset: Pilote Auto Total (Legit)");
            }
            else if (preset == 2) // Mode Turbo AFK
            {
                legitMode = false; autoCheckout = true; autoRestock = true; autoOrderBoxes = false;
                autoSecurity = true; autoPricing = true; autoBills = true; autoSchedule = true;
                autoExpand = true; autoBuildShelves = true; aiEnabled = true;
                LogDecision("Preset: Mode Turbo AFK");
            }
            currentStatus = "Actif (" + (legitMode ? "Legit" : "Turbo") + ")";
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

            // Apply custom 3D avatar on ALL mod clients (host & friends with mod)
            if (Time.unscaledTime - avatarScanTimer >= 2.0f)
            {
                avatarScanTimer = Time.unscaledTime;
                try
                {
                    foreach (NPC_Info npc in FindObjectsByType<NPC_Info>(FindObjectsSortMode.None))
                    {
                        if (npc == null || !npc.isEmployee) continue;
                        if (npc.NetworkNPCName == tools.CustomAIAvatar.AIName)
                        {
                            tools.CustomAIAvatar.ApplyIfNeeded(npc.gameObject);
                        }
                        else
                        {
                            tools.CustomAIAvatar.RemoveIfPresent(npc.gameObject);
                        }
                    }
                }
                catch (Exception) { }
            }

            if (!aiEnabled)
            {
                if (fallbackAvatar != null) { Destroy(fallbackAvatar); fallbackAvatar = null; }
                return;
            }
            if (!NetworkServer.active) return;

            try
            {
                float now = Time.unscaledTime;
                if (aiAvatarEnabled && avatarNpc == null && now - avatarScanTimer >= 1.5f)
                {
                    EnsureAvatar();
                }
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
                if (now - growthTickTimer >= 10.0f)
                {
                    growthTickTimer = now;
                    RunGrowthLoop();
                }
                if (aiAvatarEnabled && (!hasActiveTask || now - currentTaskStartTime > 5.0f) && now - patrolTimer >= 6.0f)
                {
                    hasActiveTask = false;
                    patrolTimer = now;
                    PatrolStore();
                }
            }
            catch (Exception) { }
        }

        private void EnsureAvatar()
        {
            if (!aiAvatarEnabled) return;
            try
            {
                NPC_Info[] all = FindObjectsByType<NPC_Info>(FindObjectsSortMode.None);
                foreach (NPC_Info n in all)
                {
                    if (n != null && n.isEmployee && n.NetworkNPCName == tools.CustomAIAvatar.AIName)
                    {
                        avatarNpc = n;
                        avatarConfigured = true;
                        if (fallbackAvatar != null) { Destroy(fallbackAvatar); fallbackAvatar = null; }
                        tools.CustomAIAvatar.ApplyIfNeeded(avatarNpc.gameObject);
                        return;
                    }
                }

                if (!hireAttempted)
                {
                    hireAttempted = true;
                    hireAttemptTime = Time.unscaledTime;
                    GameObject gdm = GameObject.Find("GameDataManager");
                    NPC_Manager nm = gdm != null ? gdm.GetComponent<NPC_Manager>() : null;
                    UpgradesManager um = gdm != null ? gdm.GetComponent<UpgradesManager>() : null;
                    if (nm != null && um != null)
                    {
                        if (nm.numberOfHiredEmployees >= um.maxEmployees) um.maxEmployees = nm.numberOfHiredEmployees + 1;
                        int idx = nm.numberOfHiredEmployees;
                        nm.CmdHireEmployeeData(idx, tools.CustomAIAvatar.AIName);
                        LogDecision("Embauche " + tools.CustomAIAvatar.AIName + " (#" + (idx + 1) + ")");
                    }
                    return;
                }

                if (Time.unscaledTime - hireAttemptTime > 2.0f && fallbackAvatar == null)
                {
                    CleanupDuplicates(true);
                    GameObject lp = GameObject.Find("LocalGamePlayer");
                    Vector3 spawnPos = lp != null ? lp.transform.position + lp.transform.forward * 2.0f : Vector3.zero;
                    UnityEngine.AI.NavMeshHit hit;
                    if (UnityEngine.AI.NavMesh.SamplePosition(spawnPos, out hit, 6.0f, UnityEngine.AI.NavMesh.AllAreas))
                        spawnPos = hit.position;
                    fallbackAvatar = new GameObject("Kurotsuki_AI_Standalone");
                    fallbackAvatar.transform.position = spawnPos;
                    UnityEngine.AI.NavMeshAgent nav = fallbackAvatar.AddComponent<UnityEngine.AI.NavMeshAgent>();
                    nav.speed = 5.5f;
                    nav.radius = 0.35f;
                    nav.height = 1.65f;
                    tools.CustomAIAvatar.ApplyIfNeeded(fallbackAvatar);
                    LogDecision("Avatar " + tools.CustomAIAvatar.AIName + " apparu devant toi");
                }
            }
            catch (Exception) { }
        }

        private void Start()
        {
            CleanupDuplicates(true);
        }

        private void OnDestroy()
        {
            CleanupDuplicates(true);
        }

        private void CleanupDuplicates(bool removeAllStandalone)
        {
            try
            {
                foreach (GameObject go in FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                {
                    if (go != null && go.name == "Kurotsuki_AI_Standalone")
                    {
                        if (removeAllStandalone || go != fallbackAvatar)
                            Destroy(go);
                    }
                }
            }
            catch (Exception) { }
        }

        private Vector3 GetAvatarPos()
        {
            if (avatarNpc != null) return avatarNpc.transform.position;
            if (fallbackAvatar != null) return fallbackAvatar.transform.position;
            return Vector3.zero;
        }

        private bool WalkToAndCheckArrived(Vector3 targetPos, float arriveDist = 3.5f)
        {
            if (aiAvatarEnabled)
            {
                if (avatarNpc == null && fallbackAvatar == null) EnsureAvatar();
                UnityEngine.AI.NavMeshHit hit;
                Vector3 navTarget = UnityEngine.AI.NavMesh.SamplePosition(targetPos, out hit, 4.0f, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : targetPos;
                hasActiveTask = true;
                currentTaskPos = navTarget;
                currentTaskStartTime = Time.unscaledTime;
                MoveAvatarTo(navTarget);
            }
            return true;
        }

        private void PatrolStore()
        {
            try
            {
                Data_Container[] containers = FindObjectsByType<Data_Container>(FindObjectsSortMode.None);
                if (containers != null && containers.Length > 0)
                {
                    patrolIndex = (patrolIndex + 1) % containers.Length;
                    Data_Container c = containers[patrolIndex];
                    if (c != null)
                    {
                        Vector3 aislePos = c.transform.position + c.transform.forward * 1.4f;
                        UnityEngine.AI.NavMeshHit hit;
                        if (UnityEngine.AI.NavMesh.SamplePosition(aislePos, out hit, 3.0f, UnityEngine.AI.NavMesh.AllAreas))
                            MoveAvatarTo(hit.position);
                    }
                }
            }
            catch (Exception) { }
        }

        private void MoveAvatarTo(Vector3 targetPos)
        {
            if (!aiAvatarEnabled) return;
            try
            {
                if (avatarNpc == null || !avatarNpc.isEmployee)
                {
                    EnsureAvatar();
                }

                if (avatarNpc != null)
                {
                    UnityEngine.AI.NavMeshAgent agent = avatarNpc.GetComponent<UnityEngine.AI.NavMeshAgent>();
                    if (agent != null && agent.isOnNavMesh)
                    {
                        agent.speed = 6.5f;
                        agent.SetDestination(targetPos);
                    }
                }
                else if (fallbackAvatar != null)
                {
                    UnityEngine.AI.NavMeshAgent nav = fallbackAvatar.GetComponent<UnityEngine.AI.NavMeshAgent>();
                    if (nav != null && nav.isOnNavMesh)
                    {
                        nav.speed = 6.5f;
                        nav.SetDestination(targetPos);
                    }
                }
            }
            catch (Exception) { }
        }

        private void RunFastLoop()
        {
            if (autoCheckout)
            {
                bool hasCashier = false;
                foreach (NPC_Info npc in FindObjectsByType<NPC_Info>(FindObjectsSortMode.None))
                {
                    if (npc != null && npc.isEmployee && npc.employeeAssignedCheckoutIndex >= 0)
                    {
                        hasCashier = true;
                        break;
                    }
                }

                if (!hasCashier)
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
                            if (WalkToAndCheckArrived(dc.transform.position, 3.2f))
                            {
                                dc.CmdFixBreakingEvent();
                                LogDecision("Caisse reparee automatiquement");
                            }
                            return;
                        }
                        if (dc.checkoutProductValue > 0.01f)
                        {
                            if (WalkToAndCheckArrived(dc.transform.position, 3.2f))
                            {
                                try
                                {
                                    dc.CmdReceivePayment(dc.currentAmountToReturn);
                                    totalCheckouts++;
                                    if (scanned > 0) LogDecision("Encaissement auto (" + scanned + " art.)");
                                }
                                catch (Exception) { }
                            }
                            return;
                        }
                    }
                }
                else
                {
                    // Even with a cashier, still repair broken checkouts
                    foreach (Data_Container dc in FindObjectsByType<Data_Container>(FindObjectsSortMode.None))
                    {
                        if (dc != null && dc.gameObject.name.ToLowerInvariant().Contains("checkout") && dc.isBroken)
                        {
                            WalkToAndCheckArrived(dc.transform.position, 3.2f);
                            dc.CmdFixBreakingEvent();
                            LogDecision("Caisse reparee automatiquement");
                            break;
                        }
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
                            if (WalkToAndCheckArrived(s.transform.position, 3.2f))
                            {
                                s.CmdRecoverStolenProduct();
                                totalStolenSaved++;
                                LogDecision("Securite: article vole recupere");
                            }
                            return;
                        }
                    }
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
            int lowStock = 0;

            List<Data_Container> storageContainers = new List<Data_Container>();
            List<Data_Container> storeShelves = new List<Data_Container>();
            foreach (Data_Container dc in FindObjectsByType<Data_Container>(FindObjectsSortMode.None))
            {
                if (dc == null || dc.productInfoArray == null) continue;
                string n = dc.gameObject.name.ToLowerInvariant();
                if (n.Contains("checkout")) continue;
                if (n.Contains("storage")) storageContainers.Add(dc);
                else storeShelves.Add(dc);
            }

            foreach (Data_Container dc in storeShelves)
            {

                for (int slot = 0; slot + 1 < dc.productInfoArray.Length; slot += 2)
                {
                    int prodId = dc.productInfoArray[slot];
                    int currentQty = dc.productInfoArray[slot + 1];

                    // Smart auto-assign: if slot is empty, fill it from an available ground box!
                    if (prodId < 0)
                    {
                        foreach (var kv in boxesByProd)
                        {
                            foreach (BoxData box in kv.Value)
                            {
                                if (box != null && box.numberOfProducts > 0)
                                {
                                    if (!WalkToAndCheckArrived(dc.transform.position, 3.5f)) return;
                                    int take = Mathf.Min(12, box.numberOfProducts);
                                    box.numberOfProducts -= take;
                                    if (box.numberOfProducts <= 0) Mods.DeleteObject(box.gameObject);
                                    UpdateShelfSlot(dc, slot / 2, kv.Key, take);
                                    totalRestocked += take;
                                    restockedThisPass++;
                                    LogDecision("Rayon vide assigne a ID " + kv.Key + " (+" + take + ")");
                                    break;
                                }
                            }
                            if (dc.productInfoArray[slot] >= 0) break;
                        }
                        continue;
                    }

                    int targetQty = 12;
                    if (currentQty <= 2) lowStock++;
                    if (currentQty >= targetQty) continue;
                    int needed = targetQty - currentQty;

                    if (!legitMode)
                    {
                        UpdateShelfSlot(dc, slot / 2, prodId, targetQty);
                        totalRestocked += needed;
                        restockedThisPass++;
                        continue;
                    }

                    // Legit mode: 1) pull from ground boxes, 2) pull from storage shelves, 3) optional buy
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

                    if (needed > 0 && storageContainers.Count > 0)
                    {
                        foreach (Data_Container st in storageContainers)
                        {
                            if (needed <= 0) break;
                            for (int stSlot = 0; stSlot + 1 < st.productInfoArray.Length && needed > 0; stSlot += 2)
                            {
                                if (st.productInfoArray[stSlot] == prodId && st.productInfoArray[stSlot + 1] > 0)
                                {
                                    int take = Mathf.Min(needed, st.productInfoArray[stSlot + 1]);
                                    int rem = st.productInfoArray[stSlot + 1] - take;
                                    UpdateStorageSlot(st, stSlot / 2, prodId, rem);
                                    added += take;
                                    needed -= take;
                                }
                            }
                        }
                    }

                    if (added > 0)
                    {
                        if (!WalkToAndCheckArrived(dc.transform.position, 3.5f)) return;
                        UpdateShelfSlot(dc, slot / 2, prodId, currentQty + added);
                        totalRestocked += added;
                        restockedThisPass++;
                    }
                    else if (autoOrderBoxes && mb != null && currentQty <= 2 && orderedThisPass < 3 && Time.unscaledTime - lastOrderTime >= 4f)
                    {
                        float boxCost = GetBoxPrice(mb, prodId);
                        if (boxCost > 0f && boxCost < 1000f && gd.gameFunds >= boxCost + reserveCash)
                        {
                            if (orderedThisPass == 0) lastOrderTime = Time.unscaledTime;
                            WalkToAndCheckArrived(dc.transform.position, 3.5f);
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

            liveLowStockCount = lowStock;
            int custs = 0;
            foreach (NPC_Info npc in FindObjectsByType<NPC_Info>(FindObjectsSortMode.None))
            {
                if (npc != null && !npc.isEmployee) custs++;
            }
            liveCustomersCount = custs;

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

                if (autoPromos)
                {
                    ProductListing pl = gdm.GetComponent<ProductListing>();
                    MethodInfo saleMethod = typeof(ProductListing).GetMethod("CmdSetProductOnSale", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    if (pl != null && saleMethod != null && pl.availableProducts != null && pl.availableProducts.Count > 0)
                    {
                        int maxSales = Mathf.Clamp(pl.allowedSimultaneousSales, 1, 3);
                        for (int i = 0; i < maxSales && i < pl.availableProducts.Count; i++)
                        {
                            int pid = pl.availableProducts[UnityEngine.Random.Range(0, pl.availableProducts.Count)];
                            saleMethod.Invoke(pl, new object[] { pid, 1 });
                        }
                        LogDecision("Promotions du jour activees (" + maxSales + " produits)");
                    }
                }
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

        private void RunGrowthLoop()
        {
            if (!autoExpand && !autoBuildShelves) return;

            GameObject gdm = GameObject.Find("GameDataManager");
            if (gdm == null) return;
            GameData gd = gdm.GetComponent<GameData>();
            UpgradesManager um = gdm.GetComponent<UpgradesManager>();
            ProductListing pl = gdm.GetComponent<ProductListing>();
            NPC_Manager nm = gdm.GetComponent<NPC_Manager>();
            NetworkSpawner ns = gdm.GetComponent<NetworkSpawner>();
            if (gd == null) return;

            bool noSpaceLeft = false;

            // 1. Smart shelf builder FIRST (only expand store if there's truly no room left!)
            if (autoBuildShelves && ns != null && pl != null && pl.availableProducts != null)
            {
                if (!legitMode || gd.gameFunds >= reserveCash + 250f)
                {
                    HashSet<int> stockedProducts = new HashSet<int>();
                    List<Data_Container> shelves = new List<Data_Container>();
                    foreach (Data_Container dc in FindObjectsByType<Data_Container>(FindObjectsSortMode.None))
                    {
                        if (dc == null) continue;
                        string n = dc.gameObject.name.ToLowerInvariant();
                        if (n.Contains("checkout") || n.Contains("storage")) continue;
                        shelves.Add(dc);
                        if (dc.productInfoArray != null)
                        {
                            for (int s = 0; s + 1 < dc.productInfoArray.Length; s += 2)
                            {
                                if (dc.productInfoArray[s] >= 0) stockedProducts.Add(dc.productInfoArray[s]);
                            }
                        }
                    }

                    int missingProd = -1;
                    foreach (int pid in pl.availableProducts)
                    {
                        if (!stockedProducts.Contains(pid)) { missingProd = pid; break; }
                    }
                    if (missingProd >= 0 && shelves.Count > 0)
                    {
                        int shelfPrefabId = -1;
                        if (ns.buildables != null)
                        {
                            for (int i = 0; i < ns.buildables.Length; i++)
                            {
                                if (ns.buildables[i] != null && ns.buildables[i].name.ToLowerInvariant().Contains("shelf"))
                                {
                                    shelfPrefabId = i;
                                    break;
                                }
                            }
                        }
                        if (shelfPrefabId < 0) shelfPrefabId = shelves[0].containerID;
                        if (shelfPrefabId >= 0)
                        {
                            bool built = false;
                            foreach (Data_Container anchor in shelves)
                            {
                                Vector3[] offsets = new Vector3[] { anchor.transform.right * 2.1f, -anchor.transform.right * 2.1f };
                                foreach (Vector3 off in offsets)
                                {
                                    Vector3 cand = anchor.transform.position + off;
                                    if (!Physics.Raycast(cand + Vector3.up * 0.5f, Vector3.down, 2.0f)) continue;

                                    bool tooClose = false;
                                    foreach (Data_Container other in shelves)
                                    {
                                        if (Vector3.Distance(other.transform.position, cand) < 1.4f) { tooClose = true; break; }
                                    }
                                    if (tooClose) continue;

                                    if (Physics.CheckBox(cand + Vector3.up * 1.1f, new Vector3(0.65f, 0.8f, 0.55f), anchor.transform.rotation))
                                        continue;

                                    if (!WalkToAndCheckArrived(cand, 4.0f)) return;
                                    ns.CmdSpawn(shelfPrefabId, cand, anchor.transform.eulerAngles);
                                    totalShelvesBuilt++;
                                    LogDecision("Construction: Nouveau rayon aligne (pour ID " + missingProd + ")");
                                    built = true;
                                    break;
                                }
                                if (built) break;
                            }
                            if (!built) noSpaceLeft = true;
                        }
                    }
                }
            }

            if (!autoExpand) return;

            // 2. Only buy store expansion when there's NO space left for new shelves (with 30s cooldown!)
            if (um != null && (noSpaceLeft || !autoBuildShelves) && Time.unscaledTime - lastExpandTime >= 30f)
            {
                if (um.storeSpaceUpgrades != null)
                {
                    for (int i = 0; i < um.storeSpaceUpgrades.Length; i++)
                    {
                        if (!um.storeSpaceUpgrades[i] && (!legitMode || gd.gameFunds >= reserveCash + um.spacePrice))
                        {
                            lastExpandTime = Time.unscaledTime;
                            um.CmdAddSpace(i);
                            LogDecision("Croissance: Agrandissement magasin #" + i);
                            break;
                        }
                    }
                }
            }

            // 3. Unlock next product tier only if all current shelves have room or we have high funds
            if (pl != null && pl.unlockedProductTiers != null && Time.unscaledTime - lastExpandTime >= 30f)
            {
                for (int i = 0; i < pl.unlockedProductTiers.Length; i++)
                {
                    if (!pl.unlockedProductTiers[i] && (!legitMode || gd.gameFunds >= reserveCash + 600f))
                    {
                        lastExpandTime = Time.unscaledTime;
                        pl.CmdUnlockProductTier(i);
                        LogDecision("Croissance: Tier produit #" + i + " debloque");
                        break;
                    }
                }
            }

            // 4. Spend franchise points on next available perk & hire employees
            if (um != null)
            {
                if (gd.gameFranchisePoints > 0 && um.extraUpgrades != null)
                {
                    for (int i = 0; i < um.extraUpgrades.Length; i++)
                    {
                        if (!um.extraUpgrades[i])
                        {
                            um.CmdAcquirePerk(i, 1);
                            LogDecision("Croissance: Perk #" + i + " acquis");
                            break;
                        }
                    }
                }
                if (nm != null && nm.numberOfHiredEmployees < um.maxEmployees && (!legitMode || gd.gameFunds >= reserveCash + 300f))
                {
                    int idx = nm.numberOfHiredEmployees;
                    nm.CmdHireEmployeeData(idx, "AI_Staff_" + (idx + 1));
                    LogDecision("Croissance: Employe embauche (#" + (idx + 1) + ")");
                }
            }
        }
    }
}
