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
                    // Prevent vanilla employee AI from overriding Kurotsuki [IA]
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
        public static bool autoOrderBoxes = true;
        public static bool autoSecurity = true;
        public static bool autoPricing = true;
        public static bool autoBills = false;
        public static bool autoSchedule = false;
        public static bool autoExpand = false;
        public static bool autoBuildShelves = false;
        public static bool autoPromos = true;
        public static bool aiAvatarEnabled = true;
        public static bool instantAllCheckouts = false;
        private float instantCheckoutTimer = 0f;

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
        private float logisticsTickTimer = 0f;
        private float economyTickTimer = 0f;
        private float growthTickTimer = 0f;
        private float patrolTimer = 0f;
        private int patrolIndex = 0;
        private float lastExpandTime = -999f;
        private float lastBudgetWarnTime = -999f;
        private float lastErrorLogTime = -999f;
        private int lastCheckedDay = -1;
        private int spawnGridIndex = 0;

        // Active movement & anti-stuck state
        private bool hasWalkTarget = false;
        private Vector3 walkTargetPos = Vector3.zero;
        private float walkStartTime = -999f;
        private float lastProgressTime = -999f;
        private Vector3 lastProgressPos = Vector3.zero;
        private string activeTaskKey = "";
        private readonly Dictionary<string, float> taskCooldowns = new Dictionary<string, float>();

        // Avatar tracking
        private NPC_Info avatarNpc = null;
        private GameObject fallbackAvatar = null;
        private float avatarScanTimer = 0f;
        private float ensureAvatarTimer = 0f;

        private static readonly MethodInfo payInvoiceMethod = typeof(DebtManager).GetMethod(
            "CmdPayInvoice", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly MethodInfo saleMethod = typeof(ProductListing).GetMethod(
            "CmdSetProductOnSale", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly MethodInfo updateArrayMethod = typeof(Data_Container).GetMethod(
            "CmdUpdateArrayValues", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly MethodInfo updateStorageArrayMethod = typeof(Data_Container).GetMethod(
            "CmdUpdateArrayValuesStorage", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly MethodInfo pricePerBoxMethod = typeof(ManagerBlackboard).GetMethod(
            "PricePerBoxRetrieve", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

        private static void UpdateShelfSlot(Data_Container dc, int rawSlotIdx, int prodId, int qty)
        {
            if (dc != null && updateArrayMethod != null)
                updateArrayMethod.Invoke(dc, new object[] { rawSlotIdx, prodId, qty });
        }

        private static void UpdateStorageSlot(Data_Container dc, int rawSlotIdx, int prodId, int qty)
        {
            if (dc != null && updateStorageArrayMethod != null)
                updateStorageArrayMethod.Invoke(dc, new object[] { rawSlotIdx, qty > 0 ? prodId : -1, Mathf.Max(0, qty) });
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
            if (decisionLog.Count > 14) decisionLog.RemoveAt(0);
        }

        private void LogErrorThrottled(string context, Exception ex)
        {
            if (Time.unscaledTime - lastErrorLogTime >= 10f)
            {
                lastErrorLogTime = Time.unscaledTime;
                Debug.LogWarning("[DiaMod AI] " + context + ": " + ex.Message);
            }
        }

        private static int GetMaxItemsPerBox(ProductListing pl, int prodId)
        {
            if (pl != null && pl.productsData != null && prodId >= 0 && prodId < pl.productsData.Length)
            {
                var pd = pl.productsData[prodId];
                if (pd != null && pd.maxItemsPerBox > 0) return pd.maxItemsPerBox;
            }
            return 12;
        }

        private static int GetProductContainerClass(ProductListing pl, int prodId)
        {
            if (pl != null && pl.productsData != null && prodId >= 0 && prodId < pl.productsData.Length)
            {
                var pd = pl.productsData[prodId];
                if (pd != null) return pd.productContainerClass;
            }
            return 0;
        }

        private static bool IsContainerCompatible(Data_Container dc, int productContainerClass)
        {
            if (dc == null) return false;
            return dc.containerClass == productContainerClass;
        }

        private static bool IsShelfOrDisplay(Data_Container dc)
        {
            if (dc == null || dc.productInfoArray == null) return false;
            string n = dc.gameObject.name.ToLowerInvariant();
            if (n.Contains("checkout") || n.Contains("storage")) return false;
            return true;
        }

        private static bool IsCheckout(Data_Container dc)
        {
            if (dc == null) return false;
            return dc.gameObject.name.ToLowerInvariant().Contains("checkout");
        }

        private static bool IsStorage(Data_Container dc)
        {
            if (dc == null || dc.productInfoArray == null) return false;
            return dc.gameObject.name.ToLowerInvariant().Contains("storage");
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
            var gui = UnityEngine.Object.FindFirstObjectByType<CoolGUI>();
            if (gui != null) gui.SaveSettings();
        }

        public static void ToggleAI()
        {
            aiEnabled = !aiEnabled;
            if (aiEnabled) EnableSmartDefaultsIfAllOff();
            currentStatus = aiEnabled ? "Actif (" + (legitMode ? "Legit" : "Turbo") + ")" : "En veille";
            LogDecision(aiEnabled ? "Bot IA demarre (" + (legitMode ? "Legit" : "Turbo") + ")" : "Bot IA arrete");
            Notify.Send(aiEnabled ? "AI Manager ON (" + (legitMode ? "Legit" : "Turbo") + ")" : "AI Manager OFF", Notify.NotificationType.Info);
            var gui = UnityEngine.Object.FindFirstObjectByType<CoolGUI>();
            if (gui != null) gui.SaveSettings();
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
            DespawnAvatar();
            CleanupDuplicates(true);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F4))
            {
                ToggleAI();
            }

            // Sync custom 3D avatar on ALL mod clients (host & friends with mod)
            if (Time.unscaledTime - avatarScanTimer >= 2.0f)
            {
                avatarScanTimer = Time.unscaledTime;
                try
                {
                    foreach (NPC_Info npc in FindObjectsByType<NPC_Info>(FindObjectsSortMode.None))
                    {
                        if (npc == null || !npc.isEmployee) continue;
                        if (npc.NetworkNPCName == tools.CustomAIAvatar.AIName)
                            tools.CustomAIAvatar.ApplyIfNeeded(npc.gameObject);
                        else
                            tools.CustomAIAvatar.RemoveIfPresent(npc.gameObject);
                    }
                }
                catch (Exception ex) { LogErrorThrottled("AvatarScan", ex); }
            }

            if (instantAllCheckouts && Time.unscaledTime - instantCheckoutTimer >= 0.25f && GameObject.Find("GameDataManager") != null)
            {
                instantCheckoutTimer = Time.unscaledTime;
                RunInstantAllCheckouts();
            }

            if (!aiEnabled)
            {
                hasWalkTarget = false;
                DespawnAvatar();
                return;
            }
            if (!aiAvatarEnabled && (avatarNpc != null || fallbackAvatar != null))
            {
                DespawnAvatar();
            }
            if (GameObject.Find("GameDataManager") == null) return;

            float now = Time.unscaledTime;

            try
            {
                if (aiAvatarEnabled && avatarNpc == null && fallbackAvatar == null && now - ensureAvatarTimer >= 1.5f)
                {
                    ensureAvatarTimer = now;
                    EnsureAvatar();
                }

                if (now - actionTickTimer >= 0.28f)
                {
                    actionTickTimer = now;
                    RunNextStoreTask();
                }

                if (now - logisticsTickTimer >= 1.5f)
                {
                    logisticsTickTimer = now;
                    RunLogisticsAndOrdering();
                }

                if (now - economyTickTimer >= 5.0f)
                {
                    economyTickTimer = now;
                    RunEconomyLoop();
                }

                if (now - growthTickTimer >= 6.0f)
                {
                    growthTickTimer = now;
                    RunGrowthLoop();
                }
            }
            catch (Exception ex)
            {
                LogErrorThrottled("UpdateLoop", ex);
            }
        }

        private void RunInstantAllCheckouts()
        {
            try
            {
                ProductCheckoutSpawn[] checkoutItems = FindObjectsByType<ProductCheckoutSpawn>(FindObjectsSortMode.None);
                if (checkoutItems != null)
                {
                    foreach (ProductCheckoutSpawn p in checkoutItems)
                    {
                        if (p != null)
                        {
                            try { p.CmdAddProductValueToCheckout(); } catch (Exception) { }
                        }
                    }
                }

                foreach (Data_Container dc in FindObjectsByType<Data_Container>(FindObjectsSortMode.None))
                {
                    if (!IsCheckout(dc) || dc.isCheckoutClosed) continue;
                    if (dc.isBroken)
                    {
                        try { dc.CmdFixBreakingEvent(); } catch (Exception) { }
                    }
                    if (dc.checkoutProductValue > 0.01f)
                    {
                        NPC_Info custInfo = dc.currentNPC != null ? dc.currentNPC.GetComponent<NPC_Info>() : null;
                        if (custInfo == null || custInfo.alreadyGaveMoney)
                        {
                            try
                            {
                                dc.CmdReceivePayment(0f);
                                totalCheckouts++;
                            }
                            catch (Exception) { }
                        }
                    }
                }
            }
            catch (Exception ex) { LogErrorThrottled("InstantCheckout", ex); }
        }

        private void DespawnAvatar()
        {
            if (fallbackAvatar != null)
            {
                Destroy(fallbackAvatar);
                fallbackAvatar = null;
            }
            if (avatarNpc != null)
            {
                try
                {
                    if (NetworkServer.active)
                        NetworkServer.Destroy(avatarNpc.gameObject);
                    else
                        Destroy(avatarNpc.gameObject);
                }
                catch (Exception) { }
                avatarNpc = null;
            }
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

                GameObject gdm = GameObject.Find("GameDataManager");
                NPC_Manager nm = gdm != null ? gdm.GetComponent<NPC_Manager>() : null;
                if (NetworkServer.active && nm != null && nm.npcAgentPrefab != null)
                {
                    Vector3 spawnPos = nm.employeeSpawnpoint != null
                        ? nm.employeeSpawnpoint.transform.position
                        : (GameObject.Find("LocalGamePlayer") != null ? GameObject.Find("LocalGamePlayer").transform.position + Vector3.forward * 2.0f : Vector3.zero);

                    NavMeshHit hit;
                    if (NavMesh.SamplePosition(spawnPos, out hit, 6.0f, NavMesh.AllAreas))
                        spawnPos = hit.position;

                    GameObject go = Instantiate(nm.npcAgentPrefab, spawnPos, Quaternion.identity);
                    if (nm.employeeParentOBJ != null)
                        go.transform.SetParent(nm.employeeParentOBJ.transform);

                    Transform trashTrig = go.transform.Find("TrashTrigger");
                    if (trashTrig != null) trashTrig.gameObject.SetActive(false);

                    NPC_Info info = go.GetComponent<NPC_Info>();
                    if (info != null)
                    {
                        info.NetworkNPCID = 0;
                        info.NetworkisEmployee = true;
                        info.NetworkNPCName = tools.CustomAIAvatar.AIName;
                        info.salary = 0;
                        info.state = -1;
                        avatarNpc = info;
                    }

                    NetworkServer.Spawn(go);

                    NavMeshAgent nav = go.GetComponent<NavMeshAgent>();
                    if (nav != null)
                    {
                        Transform sample = nm.transform.Find("AgentSample");
                        if (sample != null)
                        {
                            NavMeshAgent sampleNav = sample.GetComponent<NavMeshAgent>();
                            if (sampleNav != null) nav.agentTypeID = sampleNav.agentTypeID;
                        }
                        nav.enabled = true;
                        nav.speed = 7.0f;
                        nav.acceleration = 28f;
                        nav.angularSpeed = 720f;
                        nav.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
                    }

                    tools.CustomAIAvatar.ApplyIfNeeded(go);
                    if (fallbackAvatar != null) { Destroy(fallbackAvatar); fallbackAvatar = null; }
                    LogDecision("Avatar reseau " + tools.CustomAIAvatar.AIName + " active");
                    return;
                }

                if (fallbackAvatar == null)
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
                    nav.speed = 6.8f;
                    nav.acceleration = 24f;
                    nav.angularSpeed = 720f;
                    nav.radius = 0.35f;
                    nav.height = 1.65f;
                    nav.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
                    tools.CustomAIAvatar.ApplyIfNeeded(fallbackAvatar);
                    LogDecision("Avatar " + tools.CustomAIAvatar.AIName + " active en magasin");
                }
            }
            catch (Exception ex) { LogErrorThrottled("EnsureAvatar", ex); }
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

        private void TriggerWorkAnim(Vector3 lookTarget, float duration = 0.7f)
        {
            GameObject av = GetAvatarObject();
            if (av == null) return;
            var rig = av.GetComponentInChildren<tools.CustomAIAvatarRigMotion>(true);
            if (rig != null)
            {
                rig.workUntil = Time.unscaledTime + duration;
                rig.workLookTarget = lookTarget;
                rig.hasWorkLookTarget = true;
            }
        }

        private bool IsTaskOnCooldown(string key)
        {
            float until;
            if (taskCooldowns.TryGetValue(key, out until))
            {
                if (Time.unscaledTime < until) return true;
                taskCooldowns.Remove(key);
            }
            return false;
        }

        private Vector3 FindBestReachablePoint(Vector3 avatarPos, Vector3 targetPos, Vector3 preferFrontDir, Data_Container dc = null)
        {
            List<Vector3> candidates = new List<Vector3>();
            if (dc != null && dc.standSpot != null)
                candidates.Add(dc.standSpot.position);

            Vector3 fwd = preferFrontDir.sqrMagnitude > 0.01f ? preferFrontDir.normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;

            candidates.Add(targetPos + fwd * 1.35f);
            candidates.Add(targetPos - fwd * 1.35f);
            candidates.Add(targetPos + right * 1.25f);
            candidates.Add(targetPos - right * 1.25f);
            candidates.Add(targetPos);

            NavMeshPath path = new NavMeshPath();
            Vector3 bestPoint = Vector3.zero;
            float bestScore = float.MaxValue;

            foreach (Vector3 cand in candidates)
            {
                NavMeshHit hit;
                if (!NavMesh.SamplePosition(cand, out hit, 2.2f, NavMesh.AllAreas)) continue;

                if (NavMesh.CalculatePath(avatarPos, hit.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete)
                {
                    float pathLen = 0f;
                    for (int i = 1; i < path.corners.Length; i++)
                        pathLen += Vector3.Distance(path.corners[i - 1], path.corners[i]);
                    if (pathLen < bestScore)
                    {
                        bestScore = pathLen;
                        bestPoint = hit.position;
                    }
                }
            }

            if (bestScore < float.MaxValue) return bestPoint;

            NavMeshHit fallbackHit;
            if (NavMesh.SamplePosition(targetPos, out fallbackHit, 3.5f, NavMesh.AllAreas))
                return fallbackHit.position;
            return targetPos;
        }

        private bool WalkToTaskAndReady(string taskKey, Vector3 worldPos, Vector3 frontDir, float arriveDist = 2.4f, float speed = 7.0f, Data_Container dc = null)
        {
            if (!aiAvatarEnabled) return true;

            GameObject av = GetAvatarObject();
            if (av == null)
            {
                EnsureAvatar();
                av = GetAvatarObject();
                if (av == null) return true;
            }

            float now = Time.unscaledTime;
            if (!hasWalkTarget || activeTaskKey != taskKey)
            {
                activeTaskKey = taskKey;
                walkTargetPos = FindBestReachablePoint(av.transform.position, worldPos, frontDir, dc);
                walkStartTime = now;
                lastProgressTime = now;
                lastProgressPos = av.transform.position;
                hasWalkTarget = true;
            }

            NavMeshAgent agent = av.GetComponent<NavMeshAgent>();
            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = false;
                agent.speed = speed;
                agent.acceleration = 28f;
                agent.angularSpeed = 720f;
                agent.stoppingDistance = 0.65f;
                agent.SetDestination(walkTargetPos);
            }

            float distToDest = Vector3.Distance(av.transform.position, walkTargetPos);
            float distToObj = Vector3.Distance(av.transform.position, worldPos);
            if (distToDest <= arriveDist || distToObj <= arriveDist + 0.4f)
            {
                if (agent != null && agent.isOnNavMesh) agent.isStopped = true;
                hasWalkTarget = false;
                TriggerWorkAnim(worldPos, 0.75f);
                return true;
            }

            if (Vector3.Distance(av.transform.position, lastProgressPos) > 0.25f)
            {
                lastProgressPos = av.transform.position;
                lastProgressTime = now;
            }
            else if (now - lastProgressTime >= 1.6f)
            {
                walkTargetPos = FindBestReachablePoint(av.transform.position, worldPos, frontDir, dc);
                lastProgressTime = now;
                if (agent != null && agent.isOnNavMesh)
                    agent.SetDestination(walkTargetPos);
            }

            if (now - walkStartTime >= 7.5f)
            {
                hasWalkTarget = false;
                taskCooldowns[taskKey] = now + 6.0f;
                return false;
            }
            return false;
        }

        private void RunNextStoreTask()
        {
            // 1. Active Security: Intercept live thieves + recover dropped stolen items
            if (autoSecurity)
            {
                foreach (NPC_Info npc in FindObjectsByType<NPC_Info>(FindObjectsSortMode.None))
                {
                    if (npc == null || npc.isEmployee) continue;
                    if (!npc.isAThief) continue;
                    if (npc.productsIDCarrying == null || npc.productsIDCarrying.Count == 0) continue;
                    string key = "thief_" + npc.GetInstanceID();
                    if (IsTaskOnCooldown(key)) continue;

                    currentStatus = "Poursuit un voleur !";
                    if (WalkToTaskAndReady(key, npc.transform.position, -npc.transform.forward, 2.5f, 8.5f))
                    {
                        try
                        {
                            npc.AuxiliarAnimationPlay(0);
                            if (avatarNpc != null) avatarNpc.RpcEmployeeHitThief();
                            totalStolenSaved++;
                            LogDecision("Securite: Voleur neutralise !");
                            taskCooldowns[key] = Time.unscaledTime + 2.5f;
                        }
                        catch (Exception ex) { LogErrorThrottled("HitThief", ex); }
                    }
                    return;
                }

                StolenProductSpawn[] stolen = FindObjectsByType<StolenProductSpawn>(FindObjectsSortMode.None);
                if (stolen != null)
                {
                    foreach (StolenProductSpawn s in stolen)
                    {
                        if (s == null) continue;
                        string key = "stolen_" + s.GetInstanceID();
                        if (IsTaskOnCooldown(key)) continue;

                        currentStatus = "Recupere article vole";
                        if (WalkToTaskAndReady(key, s.transform.position, Vector3.zero, 2.5f, 7.5f))
                        {
                            s.CmdRecoverStolenProduct();
                            totalStolenSaved++;
                            LogDecision("Securite: Article vole recupere");
                        }
                        return;
                    }
                }
            }

            // 2. Checkouts: Repair broken checkouts & handle any unattended active checkout
            if (autoCheckout)
            {
                Data_Container[] allContainers = FindObjectsByType<Data_Container>(FindObjectsSortMode.None);
                ProductCheckoutSpawn[] checkoutItems = FindObjectsByType<ProductCheckoutSpawn>(FindObjectsSortMode.None);

                foreach (Data_Container dc in allContainers)
                {
                    if (!IsCheckout(dc)) continue;

                    if (dc.isBroken)
                    {
                        string key = "fix_" + dc.GetInstanceID();
                        if (IsTaskOnCooldown(key)) continue;
                        currentStatus = "Repare une caisse";
                        if (WalkToTaskAndReady(key, dc.transform.position, dc.transform.forward, 2.6f, 7.2f, dc))
                        {
                            dc.CmdFixBreakingEvent();
                            LogDecision("Caisse reparee automatiquement");
                        }
                        return;
                    }

                    if (!dc.isOccupiedByNPCCashier && !dc.isCheckoutClosed)
                    {
                        bool hasItemsOnBelt = false;
                        if (checkoutItems != null)
                        {
                            foreach (ProductCheckoutSpawn p in checkoutItems)
                            {
                                if (p != null && p.NetworkcheckoutOBJ == dc.gameObject)
                                {
                                    hasItemsOnBelt = true;
                                    break;
                                }
                            }
                        }

                        if (hasItemsOnBelt || dc.checkoutProductValue > 0.01f)
                        {
                            string key = "pay_" + dc.GetInstanceID();
                            if (IsTaskOnCooldown(key)) continue;
                            currentStatus = "Encaissement client";
                            if (WalkToTaskAndReady(key, dc.transform.position, dc.transform.forward, 2.6f, 7.2f, dc))
                            {
                                if (checkoutItems != null)
                                {
                                    foreach (ProductCheckoutSpawn p in checkoutItems)
                                    {
                                        if (p != null && (p.NetworkcheckoutOBJ == dc.gameObject || Vector3.Distance(p.transform.position, dc.transform.position) < 2.2f))
                                        {
                                            try { p.CmdAddProductValueToCheckout(); } catch (Exception) { }
                                        }
                                    }
                                }
                                try
                                {
                                    NPC_Info custInfo = dc.currentNPC != null ? dc.currentNPC.GetComponent<NPC_Info>() : null;
                                    bool readyToPay = custInfo == null || custInfo.alreadyGaveMoney;
                                    if (dc.checkoutProductValue > 0.01f && readyToPay)
                                    {
                                        dc.CmdReceivePayment(0f);
                                        totalCheckouts++;
                                        LogDecision("Encaissement client termine");
                                    }
                                }
                                catch (Exception ex) { LogErrorThrottled("CheckoutPay", ex); }
                            }
                            return;
                        }
                    }
                }
            }

            // 3. Cleanliness: Trash on the floor (clear nearby trash in same sweep)
            if (autoSecurity)
            {
                TrashSpawn[] trash = FindObjectsByType<TrashSpawn>(FindObjectsSortMode.None);
                if (trash != null)
                {
                    foreach (TrashSpawn ts in trash)
                    {
                        if (ts == null) continue;
                        string key = "trash_" + ts.GetInstanceID();
                        if (IsTaskOnCooldown(key)) continue;

                        currentStatus = "Nettoie le sol";
                        if (WalkToTaskAndReady(key, ts.transform.position, Vector3.zero, 2.6f, 6.8f))
                        {
                            Vector3 center = ts.transform.position;
                            foreach (TrashSpawn other in trash)
                            {
                                if (other != null && Vector3.Distance(other.transform.position, center) <= 2.8f)
                                    other.CmdClearTrash();
                            }
                            LogDecision("Entretien: dechet(s) nettoye(s)");
                        }
                        return;
                    }
                }
            }

            // 4. Restock shelves & clean empty boxes
            if (autoRestock)
            {
                if (TryRunRestockStep()) return;
            }

            // 5. Idle patrol in open aisles
            if (aiAvatarEnabled && Time.unscaledTime - patrolTimer >= 4.0f)
            {
                patrolTimer = Time.unscaledTime;
                PatrolStore();
            }
        }

        private bool TryRunRestockStep()
        {
            GameObject gdm = GameObject.Find("GameDataManager");
            ProductListing pl = gdm != null ? gdm.GetComponent<ProductListing>() : null;

            BoxData[] allBoxes = FindObjectsByType<BoxData>(FindObjectsSortMode.None);
            Dictionary<int, List<BoxData>> boxesByProd = new Dictionary<int, List<BoxData>>();
            int cleaned = 0;

            if (allBoxes != null)
            {
                foreach (BoxData b in allBoxes)
                {
                    if (b == null) continue;
                    if (b.NetworknumberOfProducts <= 0)
                    {
                        Mods.DeleteObject(b.gameObject);
                        cleaned++;
                        continue;
                    }
                    int pid = b.NetworkproductID;
                    if (pid >= 0)
                    {
                        if (!boxesByProd.ContainsKey(pid)) boxesByProd[pid] = new List<BoxData>();
                        boxesByProd[pid].Add(b);
                    }
                }
            }
            if (cleaned > 0) LogDecision("Entretien: " + cleaned + " carton(s) vide(s) retire(s)");

            List<Data_Container> storageContainers = new List<Data_Container>();
            List<Data_Container> storeShelves = new List<Data_Container>();
            foreach (Data_Container dc in FindObjectsByType<Data_Container>(FindObjectsSortMode.None))
            {
                if (dc == null || dc.productInfoArray == null) continue;
                if (IsCheckout(dc)) continue;
                if (IsStorage(dc)) storageContainers.Add(dc);
                else storeShelves.Add(dc);
            }

            int custs = 0;
            foreach (NPC_Info npc in FindObjectsByType<NPC_Info>(FindObjectsSortMode.None))
            {
                if (npc != null && !npc.isEmployee && !npc.isBystander) custs++;
            }
            liveCustomersCount = custs;

            int lowStock = 0;
            Data_Container bestShelf = null;
            int bestSlot = -1;
            int bestProdId = -1;
            int bestQty = 999;
            int bestMode = 0; // 1=ground box, 2=storage, 4=turbo, 5=assign empty from box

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
                                if (kv.Value.Count > 0 && kv.Value[0] != null && kv.Value[0].NetworknumberOfProducts > 0 &&
                                    IsContainerCompatible(dc, GetProductContainerClass(pl, kv.Key)))
                                {
                                    bestShelf = dc; bestSlot = slot; bestProdId = kv.Key; bestQty = 0; bestMode = 5;
                                    break;
                                }
                            }
                        }
                        if (!legitMode && bestMode == 0 && pl != null && pl.availableProducts != null)
                        {
                            foreach (int pid in pl.availableProducts)
                            {
                                if (IsContainerCompatible(dc, GetProductContainerClass(pl, pid)))
                                {
                                    bestShelf = dc; bestSlot = slot; bestProdId = pid; bestQty = 0; bestMode = 4;
                                    break;
                                }
                            }
                        }
                        continue;
                    }

                    int maxCap = Mathf.Max(8, GetMaxItemsPerBox(pl, prodId));
                    if (currentQty <= 2) lowStock++;
                    if (currentQty >= maxCap) continue;

                    string shelfKey = "restock_" + dc.GetInstanceID() + "_" + slot;
                    if (IsTaskOnCooldown(shelfKey)) continue;

                    if (boxesByProd.ContainsKey(prodId) && boxesByProd[prodId].Count > 0)
                    {
                        if (bestMode != 1 || currentQty < bestQty)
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
                        if (inStorage && (bestMode == 0 || bestMode == 5 || currentQty < bestQty))
                        {
                            bestShelf = dc; bestSlot = slot; bestProdId = prodId; bestQty = currentQty; bestMode = 2;
                            continue;
                        }
                    }

                    if (!legitMode && (bestMode == 0 || (bestMode == 4 && currentQty < bestQty)))
                    {
                        bestShelf = dc; bestSlot = slot; bestProdId = prodId; bestQty = currentQty; bestMode = 4;
                    }
                }
            }

            liveLowStockCount = lowStock;

            if (bestShelf == null || bestMode == 0)
            {
                currentStatus = "Surveillance active (" + (legitMode ? "Legit" : "Turbo") + ")";
                return false;
            }

            currentStatus = "Restock rayon";
            string taskKey = "restock_" + bestShelf.GetInstanceID() + "_" + bestSlot;
            if (!WalkToTaskAndReady(taskKey, bestShelf.transform.position, bestShelf.transform.forward, 2.6f, 7.0f, bestShelf))
                return true;

            int totalAddedOnShelf = 0;
            for (int slot = 0; slot + 1 < bestShelf.productInfoArray.Length; slot += 2)
            {
                int prodId = bestShelf.productInfoArray[slot];
                int curQty = bestShelf.productInfoArray[slot + 1];

                if (prodId < 0)
                {
                    if (bestMode == 5 && slot == bestSlot && boxesByProd.ContainsKey(bestProdId))
                    {
                        int maxCapNew = Mathf.Max(8, GetMaxItemsPerBox(pl, bestProdId));
                        int take = TakeFromGroundBoxes(boxesByProd, bestProdId, maxCapNew);
                        if (take > 0)
                        {
                            UpdateShelfSlot(bestShelf, slot, bestProdId, take);
                            totalAddedOnShelf += take;
                        }
                    }
                    else if (!legitMode && slot == bestSlot)
                    {
                        int maxCapNew = Mathf.Max(8, GetMaxItemsPerBox(pl, bestProdId));
                        UpdateShelfSlot(bestShelf, slot, bestProdId, maxCapNew);
                        totalAddedOnShelf += maxCapNew;
                    }
                    continue;
                }

                int maxCap = Mathf.Max(8, GetMaxItemsPerBox(pl, prodId));
                int needed = maxCap - curQty;
                if (needed <= 0) continue;

                if (!legitMode)
                {
                    UpdateShelfSlot(bestShelf, slot, prodId, maxCap);
                    totalAddedOnShelf += needed;
                    continue;
                }

                int added = TakeFromGroundBoxes(boxesByProd, prodId, needed);
                if (added < needed && storageContainers.Count > 0)
                {
                    added += TakeFromStorage(storageContainers, prodId, needed - added);
                }

                if (added > 0)
                {
                    UpdateShelfSlot(bestShelf, slot, prodId, curQty + added);
                    totalAddedOnShelf += added;
                }
            }

            if (totalAddedOnShelf > 0)
            {
                totalRestocked += totalAddedOnShelf;
                LogDecision("Restock rayon: +" + totalAddedOnShelf + " unites");
            }
            return true;
        }

        private static int TakeFromGroundBoxes(Dictionary<int, List<BoxData>> boxesByProd, int prodId, int needed)
        {
            if (!boxesByProd.ContainsKey(prodId) || needed <= 0) return 0;
            int added = 0;
            foreach (BoxData box in boxesByProd[prodId])
            {
                if (box == null || box.NetworknumberOfProducts <= 0 || needed <= 0) continue;
                int take = Mathf.Min(needed, box.NetworknumberOfProducts);
                box.NetworknumberOfProducts -= take;
                added += take;
                needed -= take;
                if (box.NetworknumberOfProducts <= 0)
                    Mods.DeleteObject(box.gameObject);
            }
            return added;
        }

        private static int TakeFromStorage(List<Data_Container> storageContainers, int prodId, int needed)
        {
            int added = 0;
            foreach (Data_Container st in storageContainers)
            {
                if (needed <= 0) break;
                for (int stSlot = 0; stSlot + 1 < st.productInfoArray.Length && needed > 0; stSlot += 2)
                {
                    if (st.productInfoArray[stSlot] == prodId && st.productInfoArray[stSlot + 1] > 0)
                    {
                        int take = Mathf.Min(needed, st.productInfoArray[stSlot + 1]);
                        int rem = st.productInfoArray[stSlot + 1] - take;
                        UpdateStorageSlot(st, stSlot, prodId, rem);
                        added += take;
                        needed -= take;
                    }
                }
            }
            return added;
        }

        private void RunLogisticsAndOrdering()
        {
            if (!legitMode || !autoOrderBoxes) return;

            GameObject gdm = GameObject.Find("GameDataManager");
            if (gdm == null) return;
            GameData gd = gdm.GetComponent<GameData>();
            ManagerBlackboard mb = gdm.GetComponent<ManagerBlackboard>();
            ProductListing pl = gdm.GetComponent<ProductListing>();
            if (gd == null || mb == null || pl == null || pl.productsData == null) return;

            Dictionary<int, int> availableBoxUnits = new Dictionary<int, int>();
            BoxData[] allBoxes = FindObjectsByType<BoxData>(FindObjectsSortMode.None);
            if (allBoxes != null)
            {
                foreach (BoxData b in allBoxes)
                {
                    if (b == null || b.NetworknumberOfProducts <= 0 || b.NetworkproductID < 0) continue;
                    int pid = b.NetworkproductID;
                    if (!availableBoxUnits.ContainsKey(pid)) availableBoxUnits[pid] = 0;
                    availableBoxUnits[pid] += b.NetworknumberOfProducts;
                }
            }

            List<Data_Container> shelves = new List<Data_Container>();
            int totalShelfItems = 0;
            HashSet<int> stockedAnywhere = new HashSet<int>();

            foreach (Data_Container dc in FindObjectsByType<Data_Container>(FindObjectsSortMode.None))
            {
                if (dc == null || dc.productInfoArray == null || IsCheckout(dc)) continue;
                if (IsStorage(dc))
                {
                    for (int s = 0; s + 1 < dc.productInfoArray.Length; s += 2)
                    {
                        int pid = dc.productInfoArray[s];
                        int qty = dc.productInfoArray[s + 1];
                        if (pid >= 0 && qty > 0)
                        {
                            if (!availableBoxUnits.ContainsKey(pid)) availableBoxUnits[pid] = 0;
                            availableBoxUnits[pid] += qty;
                        }
                    }
                }
                else
                {
                    shelves.Add(dc);
                    for (int s = 0; s + 1 < dc.productInfoArray.Length; s += 2)
                    {
                        int pid = dc.productInfoArray[s];
                        int qty = dc.productInfoArray[s + 1];
                        if (pid >= 0)
                        {
                            stockedAnywhere.Add(pid);
                            totalShelfItems += Mathf.Max(0, qty);
                        }
                    }
                }
            }

            float effectiveReserve = (totalShelfItems == 0 && availableBoxUnits.Count == 0) ? 0f : reserveCash;

            int orderedThisCycle = 0;
            bool blockedByBudget = false;
            float minNeededCost = float.MaxValue;

            // Pass 1: Restock assigned shelf slots that are low/empty and lack boxes
            foreach (Data_Container dc in shelves)
            {
                if (orderedThisCycle >= 3) break;
                for (int slot = 0; slot + 1 < dc.productInfoArray.Length && orderedThisCycle < 3; slot += 2)
                {
                    int pid = dc.productInfoArray[slot];
                    int qty = dc.productInfoArray[slot + 1];
                    if (pid < 0) continue;

                    int maxCap = GetMaxItemsPerBox(pl, pid);
                    int onHand = availableBoxUnits.ContainsKey(pid) ? availableBoxUnits[pid] : 0;
                    if (qty + onHand <= Mathf.Max(4, maxCap / 2))
                    {
                        float cost = GetBoxPrice(mb, pid);
                        if (cost <= 0f) continue;
                        if (gd.gameFunds >= cost + effectiveReserve)
                        {
                            SpawnOrderedBox(gd, mb, pl, pid, maxCap, cost);
                            if (!availableBoxUnits.ContainsKey(pid)) availableBoxUnits[pid] = 0;
                            availableBoxUnits[pid] += maxCap;
                            orderedThisCycle++;
                        }
                        else
                        {
                            blockedByBudget = true;
                            minNeededCost = Mathf.Min(minNeededCost, cost + effectiveReserve);
                        }
                    }
                }
            }

            // Pass 2: Assign & order products for empty shelf slots
            if (orderedThisCycle < 3 && pl.availableProducts != null)
            {
                foreach (Data_Container dc in shelves)
                {
                    if (orderedThisCycle >= 3) break;
                    for (int slot = 0; slot + 1 < dc.productInfoArray.Length && orderedThisCycle < 3; slot += 2)
                    {
                        if (dc.productInfoArray[slot] >= 0) continue;

                        int chosenPid = -1;
                        foreach (int pid in pl.availableProducts)
                        {
                            if (stockedAnywhere.Contains(pid)) continue;
                            if (!IsContainerCompatible(dc, GetProductContainerClass(pl, pid))) continue;
                            chosenPid = pid;
                            break;
                        }
                        if (chosenPid < 0 && pl.availableProducts.Count > 0)
                        {
                            foreach (int pid in pl.availableProducts)
                            {
                                if (IsContainerCompatible(dc, GetProductContainerClass(pl, pid)))
                                {
                                    chosenPid = pid;
                                    break;
                                }
                            }
                        }

                        if (chosenPid < 0) continue;
                        int maxCap = GetMaxItemsPerBox(pl, chosenPid);
                        float cost = GetBoxPrice(mb, chosenPid);
                        if (cost <= 0f) continue;

                        if (gd.gameFunds >= cost + effectiveReserve)
                        {
                            SpawnOrderedBox(gd, mb, pl, chosenPid, maxCap, cost);
                            UpdateShelfSlot(dc, slot, chosenPid, 0);
                            stockedAnywhere.Add(chosenPid);
                            if (!availableBoxUnits.ContainsKey(chosenPid)) availableBoxUnits[chosenPid] = 0;
                            availableBoxUnits[chosenPid] += maxCap;
                            orderedThisCycle++;
                        }
                        else
                        {
                            blockedByBudget = true;
                            minNeededCost = Mathf.Min(minNeededCost, cost + effectiveReserve);
                        }
                    }
                }
            }

            if (orderedThisCycle == 0 && blockedByBudget && Time.unscaledTime - lastBudgetWarnTime >= 15f)
            {
                lastBudgetWarnTime = Time.unscaledTime;
                LogDecision("Attente fonds commande (" + gd.gameFunds.ToString("0") + "$ / " + minNeededCost.ToString("0") + "$)");
            }
        }

        private void SpawnOrderedBox(GameData gd, ManagerBlackboard mb, ProductListing pl, int prodId, int maxItems, float boxCost)
        {
            gd.CmdAlterFundsWithoutExperience(-boxCost);
            totalSpent += boxCost;
            totalBoxesOrdered++;

            Vector3 basePos = mb.merchandiseSpawnpoint != null
                ? mb.merchandiseSpawnpoint.transform.position
                : (GetAvatarObject() != null ? GetAvatarObject().transform.position + Vector3.forward * 1.5f : Vector3.zero);

            int col = spawnGridIndex % 4;
            int row = (spawnGridIndex / 4) % 4;
            int stack = (spawnGridIndex / 16) % 3;
            spawnGridIndex++;

            Vector3 offset = new Vector3((col - 1.5f) * 0.72f, 0.35f + stack * 0.55f, (row - 1.5f) * 0.72f);
            Vector3 popPos = basePos + offset;

            RaycastHit hit;
            if (Physics.Raycast(new Vector3(popPos.x, basePos.y + 2.5f, popPos.z), Vector3.down, out hit, 6.0f, ~0, QueryTriggerInteraction.Ignore))
            {
                popPos.y = hit.point.y + 0.3f + stack * 0.52f;
            }

            if (NetworkServer.active)
                mb.SpawnBoxFromEmployee(popPos, prodId, maxItems);
            else
                mb.CmdSpawnBoxFromPlayer(popPos, prodId, maxItems, 0f);
            LogDecision("Carton commande ID " + prodId + " (" + maxItems + " u., -" + boxCost.ToString("0.00") + "$)");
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

                        Vector3 dest = FindBestReachablePoint(av.transform.position, c.transform.position, c.transform.forward, c);
                        if (Vector3.Distance(dest, av.transform.position) > 1.2f)
                        {
                            agent.isStopped = false;
                            agent.speed = 4.2f;
                            agent.SetDestination(dest);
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
                    if (pl != null && saleMethod != null)
                    {
                        List<int> stockedIds = new List<int>();
                        foreach (Data_Container dc in FindObjectsByType<Data_Container>(FindObjectsSortMode.None))
                        {
                            if (!IsShelfOrDisplay(dc)) continue;
                            for (int s = 0; s + 1 < dc.productInfoArray.Length; s += 2)
                            {
                                int pid = dc.productInfoArray[s];
                                int qty = dc.productInfoArray[s + 1];
                                if (pid >= 0 && qty >= 4 && !stockedIds.Contains(pid))
                                    stockedIds.Add(pid);
                            }
                        }

                        if (stockedIds.Count > 0)
                        {
                            int maxSales = Mathf.Clamp(pl.allowedSimultaneousSales, 1, Mathf.Min(3, stockedIds.Count));
                            for (int i = 0; i < maxSales; i++)
                            {
                                int idx = UnityEngine.Random.Range(0, stockedIds.Count);
                                int pid = stockedIds[idx];
                                stockedIds.RemoveAt(idx);
                                saleMethod.Invoke(pl, new object[] { pid, 1 });
                            }
                            LogDecision("Promotions activees sur " + maxSales + " produit(s) en stock");
                        }
                    }
                }
            }

            if (autoBills && gd.gameFunds > reserveCash + 150f)
            {
                DebtManager dm = gdm.GetComponent<DebtManager>();
                if (dm != null && dm.currentInvoicesData != null && payInvoiceMethod != null)
                {
                    int paid = 0;
                    for (int i = 0; i < dm.currentInvoicesData.Length; i++)
                    {
                        if (!string.IsNullOrEmpty(dm.currentInvoicesData[i]))
                        {
                            payInvoiceMethod.Invoke(dm, new object[] { i });
                            paid++;
                        }
                    }
                    if (paid > 0) LogDecision("Factures payees automatiquement: " + paid);
                }
            }

            if (autoSchedule)
            {
                if (!gd.isSupermarketOpen && gd.NetworktimeOfDay >= 8.0f && gd.NetworktimeOfDay < 21.5f)
                {
                    gd.CmdOpenSupermarket();
                    LogDecision("Ouverture automatique du magasin");
                }
                else if (gd.NetworktimeOfDay >= 23.0f && (liveCustomersCount == 0 || gd.NetworktimeOfDay >= 23.6f))
                {
                    gd.CmdEndDayFromButton();
                    LogDecision("Fermeture automatique de fin de journee");
                }
            }
        }

        private static int FindBuildablePrefabId(NetworkSpawner ns, int targetContainerClass, bool wantCheckout)
        {
            if (ns == null || ns.buildables == null) return -1;
            for (int i = 0; i < ns.buildables.Length; i++)
            {
                GameObject pref = ns.buildables[i];
                if (pref == null) continue;
                string n = pref.name.ToLowerInvariant();
                if (wantCheckout)
                {
                    if (n.Contains("checkout")) return i;
                    continue;
                }
                if (n.Contains("checkout") || n.Contains("storage")) continue;
                Data_Container pdc = pref.GetComponent<Data_Container>();
                if (pdc != null && pdc.containerClass == targetContainerClass)
                    return i;
            }
            return -1;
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

            HashSet<int> stockedProducts = new HashSet<int>();
            List<Data_Container> shelves = new List<Data_Container>();
            List<Data_Container> checkouts = new List<Data_Container>();
            int totalSlots = 0;
            int filledSlots = 0;

            foreach (Data_Container dc in FindObjectsByType<Data_Container>(FindObjectsSortMode.None))
            {
                if (dc == null) continue;
                if (IsCheckout(dc))
                {
                    checkouts.Add(dc);
                    continue;
                }
                if (IsStorage(dc) || dc.productInfoArray == null) continue;
                shelves.Add(dc);
                for (int s = 0; s + 1 < dc.productInfoArray.Length; s += 2)
                {
                    totalSlots++;
                    int pid = dc.productInfoArray[s];
                    int qty = dc.productInfoArray[s + 1];
                    if (pid >= 0)
                    {
                        stockedProducts.Add(pid);
                        if (qty > 0) filledSlots++;
                    }
                }
            }

            bool storeIsWellStocked = totalSlots > 0 && filledSlots >= Mathf.CeilToInt(totalSlots * 0.75f);
            bool noSpaceLeft = false;

            if (autoBuildShelves && ns != null && pl != null && pl.availableProducts != null)
            {
                int missingProd = -1;
                foreach (int pid in pl.availableProducts)
                {
                    if (!stockedProducts.Contains(pid)) { missingProd = pid; break; }
                }

                if (missingProd >= 0 && shelves.Count > 0)
                {
                    int targetClass = GetProductContainerClass(pl, missingProd);
                    bool hasFreeCompatibleSlot = false;
                    foreach (Data_Container dc in shelves)
                    {
                        if (!IsContainerCompatible(dc, targetClass)) continue;
                        for (int s = 0; s + 1 < dc.productInfoArray.Length; s += 2)
                        {
                            if (dc.productInfoArray[s] < 0) { hasFreeCompatibleSlot = true; break; }
                        }
                        if (hasFreeCompatibleSlot) break;
                    }

                    if (!hasFreeCompatibleSlot)
                    {
                        int prefabId = FindBuildablePrefabId(ns, targetClass, false);
                        if (prefabId < 0) prefabId = shelves[0].containerID;
                        if (prefabId >= 0 && ns.buildables != null && prefabId < ns.buildables.Length && ns.buildables[prefabId] != null)
                        {
                            Data_Container prefDc = ns.buildables[prefabId].GetComponent<Data_Container>();
                            float buildCost = prefDc != null ? prefDc.cost : 200f;
                            if (!legitMode || gd.gameFunds >= reserveCash + buildCost)
                            {
                                bool built = TryPlaceAlignedContainer(ns, prefabId, shelves, checkouts, targetClass);
                                if (built)
                                {
                                    totalShelvesBuilt++;
                                    string kind = targetClass == 1 ? "Frigo" : (targetClass == 2 ? "Congelateur" : "Rayon");
                                    LogDecision("Construction: " + kind + " aligne (pour ID " + missingProd + ")");
                                }
                                else if (shelves.Count >= 10)
                                {
                                    noSpaceLeft = true;
                                }
                            }
                        }
                    }
                }

                if (checkouts.Count > 0 && liveCustomersCount >= checkouts.Count * 7)
                {
                    int checkoutPrefabId = FindBuildablePrefabId(ns, 0, true);
                    if (checkoutPrefabId >= 0 && ns.buildables != null && checkoutPrefabId < ns.buildables.Length && ns.buildables[checkoutPrefabId] != null)
                    {
                        Data_Container prefDc = ns.buildables[checkoutPrefabId].GetComponent<Data_Container>();
                        float buildCost = prefDc != null ? prefDc.cost : 300f;
                        if (!legitMode || gd.gameFunds >= reserveCash + buildCost)
                        {
                            if (TryPlaceAlignedContainer(ns, checkoutPrefabId, checkouts, shelves, -1))
                            {
                                totalShelvesBuilt++;
                                LogDecision("Construction: Nouvelle caisse ajoutee");
                            }
                        }
                    }
                }
            }

            if (!autoExpand || !storeIsWellStocked) return;

            if (um != null && noSpaceLeft && Time.unscaledTime - lastExpandTime >= 30f)
            {
                if (um.storeSpaceUpgrades != null)
                {
                    for (int i = 0; i < um.storeSpaceUpgrades.Length; i++)
                    {
                        if (!um.storeSpaceUpgrades[i] && (!legitMode || gd.gameFunds >= reserveCash + um.spacePrice + 400f))
                        {
                            lastExpandTime = Time.unscaledTime;
                            um.CmdAddSpace(i);
                            LogDecision("Croissance: Agrandissement magasin #" + i);
                            break;
                        }
                    }
                }
            }

            if (pl != null && pl.unlockedProductTiers != null && Time.unscaledTime - lastExpandTime >= 30f && liveLowStockCount <= 3)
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
                if (nm != null && nm.numberOfHiredEmployees < um.maxEmployees && (!legitMode || gd.gameFunds >= reserveCash + 350f))
                {
                    int idx = nm.numberOfHiredEmployees;
                    nm.CmdHireEmployeeData(idx, "AI_Staff_" + (idx + 1));
                    LogDecision("Croissance: Employe embauche (#" + (idx + 1) + ")");
                }
            }
        }

        private bool TryPlaceAlignedContainer(NetworkSpawner ns, int prefabId, List<Data_Container> anchors, List<Data_Container> others, int preferClass)
        {
            GameObject av = GetAvatarObject();
            Vector3 refPos = av != null ? av.transform.position : (anchors.Count > 0 ? anchors[0].transform.position : Vector3.zero);
            NavMeshPath path = new NavMeshPath();

            foreach (Data_Container anchor in anchors)
            {
                if (anchor == null) continue;
                if (preferClass >= 0 && anchor.containerClass != preferClass && anchors.Exists(a => a != null && a.containerClass == preferClass))
                    continue;

                Vector3[] offsets = new Vector3[]
                {
                    anchor.transform.right * 2.15f,
                    -anchor.transform.right * 2.15f,
                    anchor.transform.forward * 2.9f,
                    -anchor.transform.forward * 2.9f
                };

                foreach (Vector3 off in offsets)
                {
                    Vector3 cand = anchor.transform.position + off;
                    RaycastHit floorHit;
                    if (!Physics.Raycast(cand + Vector3.up * 0.8f, Vector3.down, out floorHit, 2.5f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    cand.y = floorHit.point.y;

                    NavMeshHit navHit;
                    if (!NavMesh.SamplePosition(cand, out navHit, 1.0f, NavMesh.AllAreas)) continue;
                    if (!NavMesh.CalculatePath(refPos, navHit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                        continue;

                    bool tooClose = false;
                    foreach (Data_Container a in anchors)
                    {
                        if (a != null && Vector3.Distance(a.transform.position, cand) < 1.55f) { tooClose = true; break; }
                    }
                    if (!tooClose)
                    {
                        foreach (Data_Container o in others)
                        {
                            if (o != null && Vector3.Distance(o.transform.position, cand) < 1.55f) { tooClose = true; break; }
                        }
                    }
                    if (tooClose) continue;

                    if (Physics.CheckBox(cand + Vector3.up * 1.1f, new Vector3(0.75f, 0.8f, 0.65f), anchor.transform.rotation, ~0, QueryTriggerInteraction.Ignore))
                        continue;

                    ns.CmdSpawn(prefabId, cand, anchor.transform.eulerAngles);
                    return true;
                }
            }
            return false;
        }
    }
}
