using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Mirror;
using UnityEngine;
using UnityEngine.AI;

namespace SupermarketTogetherKacker.menu
{
    [HarmonyPatch(typeof(NPC_Manager), "EmployeeNPCControl")]
    public static class AIEmployeeControlOverridePatch
    {
        [HarmonyPrefix]
        public static bool Prefix(NPC_Manager __instance, int __0)
        {
            if (!AIManager.aiEnabled || !AIManager.aiAvatarEnabled || __instance == null) return true;

            GameObject npcObj = null;
            if (__instance.employeesArray != null && __0 >= 0 && __0 < __instance.employeesArray.Length)
                npcObj = __instance.employeesArray[__0];
            if (npcObj == null && __instance.NPCsEmployeesArray != null && __0 >= 0 && __0 < __instance.NPCsEmployeesArray.Length)
                npcObj = __instance.NPCsEmployeesArray[__0];

            if (npcObj != null)
            {
                NPC_Info info = npcObj.GetComponent<NPC_Info>();
                if (info != null && info.NetworkNPCName == tools.CustomAIAvatar.AIName)
                {
                    // Prevent vanilla employee AI from sending Kurotsuki [IA] to the wall rest spot
                    return false;
                }
            }
            return true;
        }
    }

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

        private float actionTickTimer = 0f;
        private float economyTickTimer = 0f;
        private float growthTickTimer = 0f;
        private float patrolTimer = 0f;
        private int patrolIndex = 0;
        private float lastOrderTime = -999f;
        private float lastExpandTime = -999f;
        private int lastCheckedDay = -1;

        // Active movement target state
        private bool hasWalkTarget = false;
        private Vector3 walkTargetPos = Vector3.zero;
        private float walkStartTime = -999f;
        private string activeTaskKey = "";

        // Avatar tracking
        private NPC_Info avatarNpc = null;
        private GameObject fallbackAvatar = null;
        private bool hireAttempted = false;
        private float hireAttemptTime = -999f;
        private float avatarScanTimer = 0f;
        private float ensureAvatarTimer = 0f;

        private static readonly MethodInfo updateArrayMethod = typeof(Data_Container).GetMethod(
            "CmdUpdateArrayValues", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly MethodInfo updateStorageArrayMethod = typeof(Data_Container).GetMethod(
            "CmdUpdateArrayValuesStorage", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly MethodInfo pricePerBoxMethod = typeof(ManagerBlackboard).GetMethod(
            "PricePerBoxRetrieve", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly MethodInfo addProductToSpawnListMethod = typeof(ManagerBlackboard).GetMethod(
            "CmdAddProductToSpawnList", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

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

        private static int GetMaxItemsPerBox(ProductListing pl, int prodId)
        {
            if (pl != null && pl.productsData != null && prodId >= 0 && prodId < pl.productsData.Length)
            {
                object pd = pl.productsData.GetValue(prodId);
                if (pd != null)
                {
                    FieldInfo f = pd.GetType().GetField("maxItemsPerBox", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    if (f != null && f.GetValue(pd) is int m && m > 0) return m;
                }
            }
            return 12;
        }

        private static int GetProductContainerClass(ProductListing pl, int prodId)
        {
            if (pl != null && pl.productsData != null && prodId >= 0 && prodId < pl.productsData.Length)
            {
                object pd = pl.productsData.GetValue(prodId);
                if (pd != null)
                {
                    FieldInfo f = pd.GetType().GetField("productContainerClass", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    if (f != null && f.GetValue(pd) is int c) return c;
                }
            }
            return 0;
        }

        private static bool IsContainerCompatible(Data_Container dc, int productContainerClass)
        {
            if (dc == null) return false;
            string n = dc.gameObject.name.ToLowerInvariant();
            bool isFridge = n.Contains("fridge") || n.Contains("cooler");
            bool isFreezer = n.Contains("freezer");
            if (productContainerClass == 1) return isFridge;
            if (productContainerClass == 2) return isFreezer;
            return !isFridge && !isFreezer;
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

        private static void EnableSmartDefaultsIfAllOff()
        {
            if (!autoOrderBoxes && !autoBuildShelves && !autoExpand && !autoBills && !autoSchedule)
            {
                autoCheckout = true;
                autoRestock = true;
                autoOrderBoxes = true;
                autoSecurity = true;
                autoPricing = true;
                autoBills = true;
                autoSchedule = true;
                autoExpand = false;
                autoBuildShelves = true;
            }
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
                autoExpand = true; autoBuildShelves = true; aiEnabled = true;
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
            var gui = UnityEngine.Object.FindFirstObjectByType<CoolGUI>(); if (gui != null) gui.SaveSettings();
        }

        public static void ToggleAI()
        {
            aiEnabled = !aiEnabled;
            if (aiEnabled) EnableSmartDefaultsIfAllOff();
            currentStatus = aiEnabled ? "Actif (" + (legitMode ? "Legit" : "Turbo") + ")" : "En veille";
            LogDecision(aiEnabled ? "Bot IA demarre (" + (legitMode ? "Legit" : "Turbo") + ")" : "Bot IA arrete");
            Notify.Send(aiEnabled ? "AI Manager ON (" + (legitMode ? "Legit" : "Turbo") + ")" : "AI Manager OFF", Notify.NotificationType.Info);
            var gui = UnityEngine.Object.FindFirstObjectByType<CoolGUI>(); if (gui != null) gui.SaveSettings();
        }

        private void Start()
        {
            CleanupDuplicates(true);
            if (aiEnabled)
            {
                EnableSmartDefaultsIfAllOff();
                currentStatus = "Actif (" + (legitMode ? "Legit" : "Turbo") + ")";
            }
        }

        private void OnDestroy()
        {
            CleanupDuplicates(true);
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
                hasWalkTarget = false;
                if (fallbackAvatar != null) { Destroy(fallbackAvatar); fallbackAvatar = null; }
                return;
            }
            if (!NetworkServer.active) return;

            try
            {
                float now = Time.unscaledTime;

                if (aiAvatarEnabled && avatarNpc == null && now - ensureAvatarTimer >= 1.5f)
                {
                    ensureAvatarTimer = now;
                    EnsureAvatar();
                }

                if (now - actionTickTimer >= 0.45f)
                {
                    actionTickTimer = now;
                    RunNextStoreTask();
                }

                if (now - economyTickTimer >= 6.0f)
                {
                    economyTickTimer = now;
                    RunEconomyLoop();
                }

                if (now - growthTickTimer >= 8.0f)
                {
                    growthTickTimer = now;
                    RunGrowthLoop();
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
                    NavMeshHit hit;
                    if (NavMesh.SamplePosition(spawnPos, out hit, 6.0f, NavMesh.AllAreas))
                        spawnPos = hit.position;
                    fallbackAvatar = new GameObject("Kurotsuki_AI_Standalone");
                    fallbackAvatar.transform.position = spawnPos;
                    NavMeshAgent nav = fallbackAvatar.AddComponent<NavMeshAgent>();
                    nav.speed = 6.5f;
                    nav.radius = 0.35f;
                    nav.height = 1.65f;
                    tools.CustomAIAvatar.ApplyIfNeeded(fallbackAvatar);
                    LogDecision("Avatar " + tools.CustomAIAvatar.AIName + " apparu devant toi");
                }
            }
            catch (Exception) { }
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

        private GameObject GetAvatarObject()
        {
            if (avatarNpc != null) return avatarNpc.gameObject;
            return fallbackAvatar;
        }

        private Vector3 FindWalkablePointNear(Vector3 targetPos, Vector3 preferFrontDir)
        {
            Vector3 candidate = targetPos + preferFrontDir.normalized * 1.35f;
            NavMeshHit hit;
            if (NavMesh.SamplePosition(candidate, out hit, 2.5f, NavMesh.AllAreas))
                return hit.position;
            if (NavMesh.SamplePosition(targetPos, out hit, 3.5f, NavMesh.AllAreas))
                return hit.position;
            return targetPos;
        }

        private bool WalkToTaskAndReady(string taskKey, Vector3 worldPos, Vector3 frontDir, float arriveDist = 2.6f)
        {
            if (!aiAvatarEnabled) return true;

            GameObject av = GetAvatarObject();
            if (av == null)
            {
                EnsureAvatar();
                av = GetAvatarObject();
                if (av == null) return true;
            }

            Vector3 navDest = FindWalkablePointNear(worldPos, frontDir);
            if (!hasWalkTarget || activeTaskKey != taskKey)
            {
                activeTaskKey = taskKey;
                walkTargetPos = navDest;
                walkStartTime = Time.unscaledTime;
                hasWalkTarget = true;
            }

            NavMeshAgent agent = av.GetComponent<NavMeshAgent>();
            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = false;
                agent.speed = 6.5f;
                agent.stoppingDistance = 0.8f;
                agent.SetDestination(walkTargetPos);
            }

            float dist = Vector3.Distance(av.transform.position, walkTargetPos);
            float elapsed = Time.unscaledTime - walkStartTime;
            if (dist <= arriveDist || elapsed >= 4.0f)
            {
                hasWalkTarget = false;
                return true;
            }
            return false;
        }

        private void RunNextStoreTask()
        {
            // 1. Security: Stolen products
            if (autoSecurity)
            {
                StolenProductSpawn[] stolen = FindObjectsByType<StolenProductSpawn>(FindObjectsSortMode.None);
                if (stolen != null)
                {
                    foreach (StolenProductSpawn s in stolen)
                    {
                        if (s == null) continue;
                        currentStatus = "Recupere article vole";
                        if (WalkToTaskAndReady("stolen_" + s.GetInstanceID(), s.transform.position, Vector3.zero, 2.5f))
                        {
                            s.CmdRecoverStolenProduct();
                            totalStolenSaved++;
                            LogDecision("Securite: article vole recupere");
                        }
                        return;
                    }
                }

                // 2. Cleanliness: Trash on the floor
                TrashSpawn[] trash = FindObjectsByType<TrashSpawn>(FindObjectsSortMode.None);
                if (trash != null)
                {
                    foreach (TrashSpawn ts in trash)
                    {
                        if (ts == null) continue;
                        currentStatus = "Nettoie le sol";
                        if (WalkToTaskAndReady("trash_" + ts.GetInstanceID(), ts.transform.position, Vector3.zero, 2.8f))
                        {
                            ts.CmdClearTrash();
                            LogDecision("Entretien: dechet nettoye");
                        }
                        return;
                    }
                }
            }

            // 3. Checkouts: Repair broken checkouts & handle unattended checkouts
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

                foreach (Data_Container dc in FindObjectsByType<Data_Container>(FindObjectsSortMode.None))
                {
                    if (dc == null || !dc.gameObject.name.ToLowerInvariant().Contains("checkout")) continue;

                    if (dc.isBroken)
                    {
                        currentStatus = "Repare une caisse";
                        if (WalkToTaskAndReady("fix_" + dc.GetInstanceID(), dc.transform.position, dc.transform.forward, 2.8f))
                        {
                            dc.CmdFixBreakingEvent();
                            LogDecision("Caisse reparee automatiquement");
                        }
                        return;
                    }

                    if (!hasCashier && dc.checkoutProductValue > 0.01f)
                    {
                        currentStatus = "Encaissement client";
                        if (WalkToTaskAndReady("pay_" + dc.GetInstanceID(), dc.transform.position, dc.transform.forward, 2.8f))
                        {
                            foreach (ProductCheckoutSpawn p in FindObjectsByType<ProductCheckoutSpawn>(FindObjectsSortMode.None))
                            {
                                if (p != null) p.CmdAddProductValueToCheckout();
                            }
                            try
                            {
                                dc.CmdReceivePayment(dc.currentAmountToReturn);
                                totalCheckouts++;
                                LogDecision("Encaissement auto");
                            }
                            catch (Exception) { }
                        }
                        return;
                    }
                }
            }

            // 4. Restock shelves & clean empty boxes
            if (autoRestock)
            {
                if (TryRunSingleRestockStep()) return;
            }

            // 5. Idle patrol in open aisles (only when nothing else to do)
            if (aiAvatarEnabled && Time.unscaledTime - patrolTimer >= 4.5f)
            {
                patrolTimer = Time.unscaledTime;
                PatrolStore();
            }
        }

        private bool TryRunSingleRestockStep()
        {
            GameObject gdm = GameObject.Find("GameDataManager");
            GameData gd = gdm != null ? gdm.GetComponent<GameData>() : null;
            ManagerBlackboard mb = gdm != null ? gdm.GetComponent<ManagerBlackboard>() : null;
            ProductListing pl = gdm != null ? gdm.GetComponent<ProductListing>() : null;
            if (gd == null) return false;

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

            int lowStock = 0;
            int custs = 0;
            foreach (NPC_Info npc in FindObjectsByType<NPC_Info>(FindObjectsSortMode.None))
            {
                if (npc != null && !npc.isEmployee) custs++;
            }
            liveCustomersCount = custs;

            HashSet<int> stockedAnywhere = new HashSet<int>();
            foreach (Data_Container dc in storeShelves)
            {
                for (int slot = 0; slot + 1 < dc.productInfoArray.Length; slot += 2)
                {
                    if (dc.productInfoArray[slot] >= 0) stockedAnywhere.Add(dc.productInfoArray[slot]);
                }
            }

            Data_Container bestShelf = null;
            int bestSlot = -1;
            int bestProdId = -1;
            int bestQty = 999;
            int bestMode = 0; // 1=ground box, 2=storage, 3=order, 4=turbo, 5=assign empty

            foreach (Data_Container dc in storeShelves)
            {
                for (int slot = 0; slot + 1 < dc.productInfoArray.Length; slot += 2)
                {
                    int prodId = dc.productInfoArray[slot];
                    int currentQty = dc.productInfoArray[slot + 1];

                    if (prodId < 0)
                    {
                        if (bestMode == 0 && boxesByProd.Count > 0)
                        {
                            foreach (var kv in boxesByProd)
                            {
                                if (kv.Value.Count > 0 && kv.Value[0] != null && kv.Value[0].numberOfProducts > 0 &&
                                    IsContainerCompatible(dc, GetProductContainerClass(pl, kv.Key)))
                                {
                                    bestShelf = dc; bestSlot = slot; bestProdId = kv.Key; bestQty = 0; bestMode = 5;
                                    break;
                                }
                            }
                        }
                        if (bestMode == 0 && pl != null && pl.availableProducts != null)
                        {
                            foreach (int pid in pl.availableProducts)
                            {
                                if (stockedAnywhere.Contains(pid)) continue;
                                if (!IsContainerCompatible(dc, GetProductContainerClass(pl, pid))) continue;

                                if (!legitMode)
                                {
                                    bestShelf = dc; bestSlot = slot; bestProdId = pid; bestQty = 0; bestMode = 4;
                                    break;
                                }
                                if (autoOrderBoxes && mb != null && Time.unscaledTime - lastOrderTime >= 6.0f)
                                {
                                    float boxCost = GetBoxPrice(mb, pid);
                                    if (boxCost > 0f && boxCost < 1000f && gd.gameFunds >= boxCost + reserveCash)
                                    {
                                        bestShelf = dc; bestSlot = slot; bestProdId = pid; bestQty = 0; bestMode = 3;
                                        break;
                                    }
                                }
                            }
                        }
                        continue;
                    }

                    if (currentQty <= 2) lowStock++;
                    if (currentQty >= 12) continue;

                    if (boxesByProd.ContainsKey(prodId) && boxesByProd[prodId].Count > 0)
                    {
                        if (currentQty < bestQty || bestMode == 0 || bestMode == 5)
                        {
                            bestShelf = dc; bestSlot = slot; bestProdId = prodId; bestQty = currentQty; bestMode = 1;
                        }
                        continue;
                    }

                    if (bestMode != 1 && storageContainers.Count > 0)
                    {
                        bool inStorage = false;
                        foreach (Data_Container st in storageContainers)
                        {
                            for (int stSlot = 0; stSlot + 1 < st.productInfoArray.Length; stSlot += 2)
                            {
                                if (st.productInfoArray[stSlot] == prodId && st.productInfoArray[stSlot + 1] > 0)
                                {
                                    inStorage = true;
                                    break;
                                }
                            }
                            if (inStorage) break;
                        }
                        if (inStorage && (currentQty < bestQty || bestMode == 0 || bestMode == 5))
                        {
                            bestShelf = dc; bestSlot = slot; bestProdId = prodId; bestQty = currentQty; bestMode = 2;
                            continue;
                        }
                    }

                    if (!legitMode && bestMode == 0)
                    {
                        bestShelf = dc; bestSlot = slot; bestProdId = prodId; bestQty = currentQty; bestMode = 4;
                    }
                    else if (legitMode && autoOrderBoxes && mb != null && currentQty <= 4 && Time.unscaledTime - lastOrderTime >= 6.0f && (bestMode == 0 || bestMode == 5))
                    {
                        float boxCost = GetBoxPrice(mb, prodId);
                        if (boxCost > 0f && boxCost < 1000f && gd.gameFunds >= boxCost + reserveCash)
                        {
                            bestShelf = dc; bestSlot = slot; bestProdId = prodId; bestQty = currentQty; bestMode = 3;
                        }
                    }
                }
            }

            liveLowStockCount = lowStock;

            if (bestShelf == null || bestMode == 0)
            {
                currentStatus = "Surveillance active (" + (legitMode ? "Legit" : "Turbo") + ")";
                return false;
            }

            currentStatus = bestMode == 3 ? "Commande & Restock" : "Restock rayon";
            string taskKey = "restock_" + bestShelf.GetInstanceID() + "_" + bestSlot;
            if (!WalkToTaskAndReady(taskKey, bestShelf.transform.position, bestShelf.transform.forward, 2.8f))
                return true; // Still walking to this shelf

            int needed = 12 - bestQty;
            if (bestMode == 4) // Turbo
            {
                UpdateShelfSlot(bestShelf, bestSlot / 2, bestProdId, 12);
                totalRestocked += needed;
                LogDecision("Restock Turbo ID " + bestProdId + " (+" + needed + ")");
                return true;
            }
            if (bestMode == 5 && boxesByProd.ContainsKey(bestProdId)) // Empty slot from ground box
            {
                BoxData box = boxesByProd[bestProdId][0];
                if (box != null && box.numberOfProducts > 0)
                {
                    int take = Mathf.Min(12, box.numberOfProducts);
                    box.numberOfProducts -= take;
                    if (box.numberOfProducts <= 0) Mods.DeleteObject(box.gameObject);
                    UpdateShelfSlot(bestShelf, bestSlot / 2, bestProdId, take);
                    totalRestocked += take;
                    LogDecision("Rayon vide assigne a ID " + bestProdId + " (+" + take + ")");
                }
                return true;
            }
            if (bestMode == 1 && boxesByProd.ContainsKey(bestProdId))
            {
                int added = 0;
                foreach (BoxData box in boxesByProd[bestProdId])
                {
                    if (box == null || box.numberOfProducts <= 0 || needed <= 0) continue;
                    int take = Mathf.Min(needed, box.numberOfProducts);
                    box.numberOfProducts -= take;
                    added += take;
                    needed -= take;
                    if (box.numberOfProducts <= 0) Mods.DeleteObject(box.gameObject);
                }
                if (added > 0)
                {
                    UpdateShelfSlot(bestShelf, bestSlot / 2, bestProdId, bestQty + added);
                    totalRestocked += added;
                    LogDecision("Restock depuis carton ID " + bestProdId + " (+" + added + ")");
                }
                return true;
            }
            if (bestMode == 2)
            {
                int added = 0;
                foreach (Data_Container st in storageContainers)
                {
                    if (needed <= 0) break;
                    for (int stSlot = 0; stSlot + 1 < st.productInfoArray.Length && needed > 0; stSlot += 2)
                    {
                        if (st.productInfoArray[stSlot] == bestProdId && st.productInfoArray[stSlot + 1] > 0)
                        {
                            int take = Mathf.Min(needed, st.productInfoArray[stSlot + 1]);
                            int rem = st.productInfoArray[stSlot + 1] - take;
                            UpdateStorageSlot(st, stSlot / 2, bestProdId, rem);
                            added += take;
                            needed -= take;
                        }
                    }
                }
                if (added > 0)
                {
                    UpdateShelfSlot(bestShelf, bestSlot / 2, bestProdId, bestQty + added);
                    totalRestocked += added;
                    LogDecision("Restock depuis reserve ID " + bestProdId + " (+" + added + ")");
                }
                return true;
            }
            if (bestMode == 3 && mb != null)
            {
                float boxCost = GetBoxPrice(mb, bestProdId);
                if (boxCost > 0f && boxCost < 1000f && gd.gameFunds >= boxCost + reserveCash)
                {
                    lastOrderTime = Time.unscaledTime;
                    gd.CmdAlterFundsWithoutExperience(-boxCost);
                    totalSpent += boxCost;
                    int maxItems = GetMaxItemsPerBox(pl, bestProdId);
                    Vector3 popPos = mb.merchandiseSpawnpoint != null
                        ? mb.merchandiseSpawnpoint.transform.position + new Vector3(UnityEngine.Random.Range(-0.8f, 0.8f), 0.35f, UnityEngine.Random.Range(-0.8f, 0.8f))
                        : bestShelf.transform.position + bestShelf.transform.forward * 1.2f + Vector3.up * 0.5f;
                    mb.CmdSpawnBoxFromPlayer(popPos, bestProdId, maxItems, 0f);
                    if (bestQty == 0) UpdateShelfSlot(bestShelf, bestSlot / 2, bestProdId, 0);
                    totalBoxesOrdered++;
                    LogDecision("Carton achete ID " + bestProdId + " (" + maxItems + " u., -" + boxCost.ToString("0.00") + "$)");
                }
                return true;
            }
            return false;
        }

        private void PatrolStore()
        {
            try
            {
                GameObject av = GetAvatarObject();
                if (av == null) return;
                NavMeshAgent agent = av.GetComponent<NavMeshAgent>();
                if (agent == null || !agent.isOnNavMesh) return;

                Data_Container[] containers = FindObjectsByType<Data_Container>(FindObjectsSortMode.None);
                if (containers != null && containers.Length > 0)
                {
                    for (int attempt = 0; attempt < Math.Min(6, containers.Length); attempt++)
                    {
                        patrolIndex = (patrolIndex + 1) % containers.Length;
                        Data_Container c = containers[patrolIndex];
                        if (c == null) continue;

                        Vector3 aislePos = c.transform.position + c.transform.forward * 1.6f;
                        NavMeshHit hit;
                        if (NavMesh.SamplePosition(aislePos, out hit, 2.5f, NavMesh.AllAreas) &&
                            Vector3.Distance(hit.position, c.transform.position) > 0.7f)
                        {
                            agent.isStopped = false;
                            agent.speed = 4.5f;
                            agent.SetDestination(hit.position);
                            return;
                        }
                    }
                }
            }
            catch (Exception) { }
        }

        private void RunEconomyLoop()
        {
            GameObject gdm = GameObject.Find("GameDataManager");
            GameData gd = gdm != null ? gdm.GetComponent<GameData>() : null;
            if (gd == null) return;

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
                                Vector3[] offsets = new Vector3[]
                                {
                                    anchor.transform.right * 2.1f,
                                    -anchor.transform.right * 2.1f,
                                    anchor.transform.forward * 2.8f,
                                    -anchor.transform.forward * 2.8f
                                };
                                foreach (Vector3 off in offsets)
                                {
                                    Vector3 cand = anchor.transform.position + off;
                                    if (!Physics.Raycast(cand + Vector3.up * 0.5f, Vector3.down, 2.0f)) continue;
                                    NavMeshHit navHit;
                                    if (!NavMesh.SamplePosition(cand, out navHit, 1.0f, NavMesh.AllAreas)) continue;

                                    bool tooClose = false;
                                    foreach (Data_Container other in shelves)
                                    {
                                        if (Vector3.Distance(other.transform.position, cand) < 1.5f) { tooClose = true; break; }
                                    }
                                    if (tooClose) continue;

                                    if (Physics.CheckBox(cand + Vector3.up * 1.1f, new Vector3(0.75f, 0.8f, 0.65f), anchor.transform.rotation))
                                        continue;

                                    ns.CmdSpawn(shelfPrefabId, cand, anchor.transform.eulerAngles);
                                    totalShelvesBuilt++;
                                    LogDecision("Construction: Nouveau rayon aligne (pour ID " + missingProd + ")");
                                    built = true;
                                    break;
                                }
                                if (built) break;
                            }
                            if (!built && shelves.Count >= 12) noSpaceLeft = true;
                        }
                    }
                }
            }

            if (!autoExpand) return;

            if (um != null && noSpaceLeft && Time.unscaledTime - lastExpandTime >= 30f)
            {
                if (um.storeSpaceUpgrades != null)
                {
                    for (int i = 0; i < um.storeSpaceUpgrades.Length; i++)
                    {
                        if (!um.storeSpaceUpgrades[i] && (!legitMode || gd.gameFunds >= reserveCash + um.spacePrice + 500f))
                        {
                            lastExpandTime = Time.unscaledTime;
                            um.CmdAddSpace(i);
                            LogDecision("Croissance: Agrandissement magasin #" + i);
                            break;
                        }
                    }
                }
            }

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
