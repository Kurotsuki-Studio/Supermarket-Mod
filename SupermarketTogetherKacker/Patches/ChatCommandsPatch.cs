using System;
using System.Reflection;
using HarmonyLib;
using Mirror;
using SupermarketTogetherKacker.menu;
using UnityEngine;

namespace SupermarketTogetherKacker.Patches
{
    [HarmonyPatch(typeof(PlayerObjectController), "SendChatMsg")]
    public class ClientChatCommandsPatch
    {
        static void Postfix(PlayerObjectController __instance, string __0)
        {
            if (NetworkServer.active || __instance == null || !__instance.isLocalPlayer) return;
            ChatCommandsPatch.HandleCommand(__instance, __0);
        }
    }

    [HarmonyPatch(typeof(PlayerObjectController), "CmdSendMessage")]
    public class ClientCmdChatCommandsPatch
    {
        static void Postfix(PlayerObjectController __instance, string __0)
        {
            if (NetworkServer.active || __instance == null || !__instance.isLocalPlayer) return;
            ChatCommandsPatch.HandleCommand(__instance, __0);
        }
    }

    [HarmonyPatch(typeof(PlayerObjectController), "UserCode_CmdSendMessage__String__NetworkConnectionToClient")]
    public class ChatCommandsPatch
    {
        private static readonly MethodInfo rpcChatMethod = typeof(PlayerObjectController).GetMethod(
            "RpcReceiveChatMsg", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly MethodInfo localChatMethod = typeof(PlayerObjectController).GetMethod(
            "UserCode_RpcReceiveChatMsg__String__String", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        private static string lastHandledMsg = "";
        private static float lastHandledTime = -1f;

        private static void SendChatReply(PlayerObjectController poc, string msg)
        {
            if (poc == null && NetworkClient.localPlayer != null)
            {
                poc = NetworkClient.localPlayer.GetComponent<PlayerObjectController>();
            }
            if (poc == null)
            {
                GameObject lp = GameObject.Find("LocalGamePlayer");
                if (lp != null) poc = lp.GetComponent<PlayerObjectController>();
            }
            if (NetworkServer.active && poc != null && rpcChatMethod != null)
            {
                rpcChatMethod.Invoke(poc, new object[] { "[MOD]", msg });
                return;
            }
            bool displayed = false;
            try
            {
                ChatController cc = UnityEngine.Object.FindFirstObjectByType<ChatController>(FindObjectsInactive.Include);
                if (cc != null && cc.ChatDisplayOutput != null)
                {
                    cc.ChatDisplayOutput.text += "\n<color=#00FFFF>[MOD]:</color> " + msg;
                    displayed = true;
                }
            }
            catch (Exception) { }
            if (!displayed && poc != null && localChatMethod != null)
            {
                try
                {
                    localChatMethod.Invoke(poc, new object[] { "[MOD]", msg });
                    displayed = true;
                }
                catch (Exception) { }
            }
            if (!displayed && poc != null)
            {
                try { poc.SendChatMsg("[MOD] " + msg); displayed = true; } catch (Exception) { }
            }
            if (!displayed) Notify.Send(msg, Notify.NotificationType.Info);
        }

        private static bool IsHost(PlayerObjectController poc)
        {
            if (!NetworkServer.active) return poc != null && poc.isLocalPlayer;
            return poc == null || poc.isLocalPlayer;
        }

        static void Postfix(PlayerObjectController __instance, string message)
        {
            if (!NetworkServer.active) return;
            HandleCommand(__instance, message);
        }

        public static void HandleCommand(PlayerObjectController __instance, string message)
        {
            if (!CoolGUI.chatCommandsEnabled || string.IsNullOrEmpty(message) || !message.StartsWith("!"))
                return;

            if (message == lastHandledMsg && Time.unscaledTime - lastHandledTime < 0.25f)
                return;
            lastHandledMsg = message;
            lastHandledTime = Time.unscaledTime;

            try
            {
                string[] parts = message.Trim().Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                string cmd = parts[0].ToLowerInvariant();
                GameObject lp = GameObject.Find("LocalGamePlayer");
                PlayerObjectController hostPoc = lp != null ? lp.GetComponent<PlayerObjectController>() : __instance;
                GameObject gdm = GameObject.Find("GameDataManager");
                GameData gd = gdm != null ? gdm.GetComponent<GameData>() : null;

                if (CoolGUI.chatAdminOnly && !IsHost(__instance))
                {
                    if (cmd == "!money" || cmd == "!argent" || cmd == "!mult" || cmd == "!pts" || cmd == "!points" ||
                        cmd == "!resetskills" || cmd == "!reset" || cmd == "!endday" || cmd == "!close" ||
                        cmd == "!bestprices" || cmd == "!prices" || cmd == "!paybills" || cmd == "!bills" ||
                        cmd == "!empspeed" || cmd == "!time" || cmd == "!freeze" || cmd == "!day" || cmd == "!jour" || cmd == "!night" || cmd == "!nuit")
                    {
                        SendChatReply(hostPoc, "Mode Admin Only actif : réservé à l'hôte.");
                        return;
                    }
                }

                switch (cmd)
                {
                    case "!help":
                    case "!aide":
                        SendChatReply(hostPoc, "!ai [legit|auto|turbo|status] | !autocaisse | !destroy | !buy <id> [nb] | !stats | !tp [nom] | !up");
                        SendChatReply(hostPoc, "!money <n> | !mult <n> | !pts <n> | !box <id> [qte] | !emptybox [n] | !rdmbox [n] | !boxes | !clean");
                        SendChatReply(hostPoc, "!bestprices | !paybills | !resetskills | !clearchat | !trash | !stolen | !repair | !time <h m s> | !freeze | !open | !endday | !info");
                        break;

                    case "!destroy":
                    case "!masse":
                        CoolGUI.ToggleDestroyMode();
                        SendChatReply(hostPoc, "Mode Destroy (Masse Gratuite): " + (CoolGUI.destroyMode ? "ON [Clic Gauche]" : "OFF"));
                        break;

                    case "!dlc":
                    case "!extension":
                        CoolGUI.unlockSteamDLC = !CoolGUI.unlockSteamDLC;
                        if (CoolGUI.unlockSteamDLC) CoolGUI.ApplySteamDLCUnlock();
                        SendChatReply(hostPoc, "Extension Steam (DLC): " + (CoolGUI.unlockSteamDLC ? "UNLOCKED" : "OFF"));
                        break;

                    case "!tokens":
                    case "!jetons":
                        CoolGUI.GiveAllGachaponTokens(50);
                        SendChatReply(hostPoc, "+50 Jetons Gachapon ajoutés !");
                        break;

                    case "!ai":
                        if (!IsHost(__instance)) break;
                        if (parts.Length >= 2)
                        {
                            string sub = parts[1].ToLowerInvariant();
                            if (sub == "legit") { menu.AIManager.ApplyPreset(0); }
                            else if (sub == "auto") { menu.AIManager.ApplyPreset(1); }
                            else if (sub == "turbo") { menu.AIManager.ApplyPreset(2); }
                            else if (sub == "off") { menu.AIManager.aiEnabled = false; }
                            else if (sub == "on") { menu.AIManager.aiEnabled = true; }
                            else if (sub == "status")
                            {
                                SendChatReply(hostPoc, string.Format("IA: {0} | Clients: {1} | Ruptures: {2} | Caisses: {3} | Restock: {4}",
                                    menu.AIManager.aiEnabled ? "ON" : "OFF", menu.AIManager.liveCustomersCount, menu.AIManager.liveLowStockCount,
                                    menu.AIManager.totalCheckouts, menu.AIManager.totalRestocked));
                                break;
                            }
                        }
                        else { menu.AIManager.ToggleAI(); }
                        SendChatReply(hostPoc, "AI Manager: " + (menu.AIManager.aiEnabled ? "ON (" + (menu.AIManager.legitMode ? "Legit" : "Turbo") + ")" : "OFF"));
                        break;

                    case "!autocaisse":
                    case "!autocheckout":
                        menu.AIManager.instantAllCheckouts = !menu.AIManager.instantAllCheckouts;
                        SendChatReply(hostPoc, "Auto-Caisse Instant (toutes): " + (menu.AIManager.instantAllCheckouts ? "ON" : "OFF"));
                        break;

                    case "!clearchat":
                        CoolGUI.ClearChatMessages();
                        break;

                    case "!adminonly":
                        if (IsHost(__instance))
                        {
                            CoolGUI.chatAdminOnly = !CoolGUI.chatAdminOnly;
                            SendChatReply(hostPoc, "Mode Admin Only: " + (CoolGUI.chatAdminOnly ? "ON" : "OFF"));
                        }
                        break;

                    case "!tp":
                        if (lp != null)
                        {
                            Vector3 targetPos = lp.transform.position + lp.transform.forward * 2f + Vector3.up * 0.5f;
                            if (parts.Length >= 2)
                            {
                                string search = parts[1].ToLowerInvariant();
                                foreach (PlayerObjectController poc in UnityEngine.Object.FindObjectsByType<PlayerObjectController>(FindObjectsSortMode.None))
                                {
                                    if (poc != null && !string.IsNullOrEmpty(poc.PlayerName) && poc.PlayerName.ToLowerInvariant().Contains(search))
                                    {
                                        Mods.MoveObject(poc.gameObject, targetPos);
                                        SendChatReply(hostPoc, poc.PlayerName + " téléporté.");
                                        break;
                                    }
                                }
                            }
                            else if (__instance != null)
                            {
                                Mods.MoveObject(__instance.gameObject, targetPos);
                            }
                        }
                        break;

                    case "!tpall":
                        if (lp != null)
                        {
                            Vector3 pos = lp.transform.position + lp.transform.forward * 2f + Vector3.up * 0.5f;
                            foreach (PlayerNetwork pn in UnityEngine.Object.FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None))
                            {
                                if (pn != null && !pn.isLocalPlayer) Mods.MoveObject(pn.gameObject, pos);
                            }
                            SendChatReply(hostPoc, "Tous les joueurs téléportés.");
                        }
                        break;

                    case "!up":
                    case "!fly":
                    case "!push":
                        if (__instance != null)
                        {
                            float force = 350f;
                            if (parts.Length >= 2) float.TryParse(parts[1], out force);
                            PlayerNetwork pn = __instance.GetComponent<PlayerNetwork>();
                            if (pn != null) Mods.PushPlayer(pn, new Vector3(0f, force, 0f));
                            else Mods.MoveObject(__instance.gameObject, __instance.transform.position + Vector3.up * 6f);
                        }
                        break;

                    case "!money":
                    case "!argent":
                        if (gd != null && parts.Length >= 2 && float.TryParse(parts[1], out float moneyVal))
                        {
                            gd.CmdAlterFundsWithoutExperience(moneyVal);
                            SendChatReply(hostPoc, "Argent: " + (moneyVal >= 0 ? "+" : "") + moneyVal + "$");
                        }
                        break;

                    case "!mult":
                        if (parts.Length >= 2 && float.TryParse(parts[1], out float multVal))
                        {
                            CoolGUI.moneyMultiplier = Mathf.Clamp(multVal, 1f, 50f);
                            SendChatReply(hostPoc, "Multiplicateur argent: " + CoolGUI.moneyMultiplier.ToString("0.0") + "x");
                        }
                        break;

                    case "!pts":
                    case "!points":
                        if (gdm != null && parts.Length >= 2 && int.TryParse(parts[1], out int ptsVal))
                        {
                            UpgradesManager um = gdm.GetComponent<UpgradesManager>();
                            if (um != null)
                            {
                                um.CmdAcquirePerk(0, -ptsVal);
                                SendChatReply(hostPoc, "Points: +" + ptsVal);
                            }
                        }
                        break;

                    case "!resetskills":
                    case "!reset":
                        {
                            int lvl = CoolGUI.ResetSkillTree();
                            if (lvl >= 0) SendChatReply(hostPoc, "Skills reset ! Points dispo: " + lvl);
                        }
                        break;

                    case "!bestprices":
                    case "!prices":
                        {
                            int n = CoolGUI.SetOptimalPrices();
                            SendChatReply(hostPoc, "Prix optimisés sur " + n + " produits (1.85x).");
                        }
                        break;

                    case "!paybills":
                    case "!bills":
                        CoolGUI.PayAllBillsAndLoan();
                        SendChatReply(hostPoc, "Factures et prêts soldés !");
                        break;

                    case "!boxes":
                        {
                            int n = CoolGUI.GatherBoxesToHost(__instance != null ? __instance.gameObject : lp);
                            SendChatReply(hostPoc, "Cartons rassemblés: " + n);
                        }
                        break;

                    case "!emptybox":
                    case "!cartonvide":
                        if (gdm != null)
                        {
                            ManagerBlackboard mb = gdm.GetComponent<ManagerBlackboard>();
                            int count = 1;
                            if (parts.Length >= 2) int.TryParse(parts[1], out count);
                            count = Mathf.Clamp(count, 1, 20);
                            if (mb != null)
                            {
                                for (int i = 0; i < count; i++) mb.CmdSpawnBoxEmpty();
                                SendChatReply(hostPoc, "Carton(s) vide(s) spawn: " + count);
                            }
                        }
                        break;

                    case "!box":
                    case "!carton":
                        if (gdm != null)
                        {
                            ManagerBlackboard mb = gdm.GetComponent<ManagerBlackboard>();
                            GameObject target = __instance != null ? __instance.gameObject : lp;
                            int prodId = 0;
                            int qty = 12;
                            if (parts.Length >= 2) int.TryParse(parts[1], out prodId);
                            if (parts.Length >= 3) int.TryParse(parts[2], out qty);
                            qty = Mathf.Clamp(qty, 1, 100);
                            if (mb != null && target != null)
                            {
                                Vector3 pos = target.transform.position + target.transform.forward * 1.8f + Vector3.up * 0.6f;
                                mb.CmdSpawnBoxFromPlayer(pos, prodId, qty, 0f);
                                SendChatReply(hostPoc, "Carton ID " + prodId + " (x" + qty + ") spawn !");
                            }
                        }
                        break;

                    case "!rdmbox":
                    case "!randombox":
                        if (gdm != null)
                        {
                            ManagerBlackboard mb = gdm.GetComponent<ManagerBlackboard>();
                            ProductListing pl = gdm.GetComponent<ProductListing>();
                            GameObject target = __instance != null ? __instance.gameObject : lp;
                            int count = 1;
                            if (parts.Length >= 2) int.TryParse(parts[1], out count);
                            count = Mathf.Clamp(count, 1, 20);
                            int maxProd = (pl != null && pl.productsData != null && pl.productsData.Length > 1) ? pl.productsData.Length : 50;
                            if (mb != null && target != null)
                            {
                                for (int i = 0; i < count; i++)
                                {
                                    int rId = UnityEngine.Random.Range(0, maxProd);
                                    int rQty = UnityEngine.Random.Range(1, 51);
                                    Vector3 pos = target.transform.position + target.transform.forward * (1.8f + (i / 4) * 0.6f) + target.transform.right * ((i % 4) * 0.6f - 0.9f) + Vector3.up * 0.6f;
                                    mb.CmdSpawnBoxFromPlayer(pos, rId, rQty, UnityEngine.Random.Range(0f, 360f));
                                }
                                SendChatReply(hostPoc, "Carton(s) aléatoire(s) spawn: " + count);
                            }
                        }
                        break;

                    case "!trash":
                        CoolGUI.ClearAllTrash();
                        SendChatReply(hostPoc, "Déchets supprimés !");
                        break;

                    case "!stolen":
                        CoolGUI.RecoverAllStolen();
                        SendChatReply(hostPoc, "Articles volés récupérés !");
                        break;

                    case "!repair":
                        CoolGUI.RepairAllCheckouts();
                        SendChatReply(hostPoc, "Caisses réparées !");
                        break;

                    case "!open":
                        if (gd != null && !gd.isSupermarketOpen)
                        {
                            gd.CmdOpenSupermarket();
                            SendChatReply(hostPoc, "Magasin ouvert !");
                        }
                        break;

                    case "!endday":
                    case "!close":
                        if (gd != null)
                        {
                            gd.NetworktimeOfDay = 23.1f;
                            gd.CmdEndDayFromButton();
                            SendChatReply(hostPoc, "Fin de journée déclenchée !");
                        }
                        break;

                    case "!freeze":
                        CoolGUI.freezeTime = !CoolGUI.freezeTime;
                        if (gd != null && !CoolGUI.freezeTime) gd.timeFactor = 1f;
                        SendChatReply(hostPoc, "Heure figée: " + (CoolGUI.freezeTime ? "ON" : "OFF"));
                        break;

                    case "!day":
                    case "!jour":
                        if (gd != null)
                        {
                            gd.NetworktimeOfDay = 9f;
                            SendChatReply(hostPoc, "Heure: 09:00:00");
                        }
                        break;

                    case "!night":
                    case "!nuit":
                        if (gd != null)
                        {
                            gd.NetworktimeOfDay = 22f;
                            SendChatReply(hostPoc, "Heure: 22:00:00");
                        }
                        break;

                    case "!time":
                        if (gd != null && parts.Length >= 2)
                        {
                            float targetHour = -1f;
                            if (parts.Length >= 3 && float.TryParse(parts[1], out float h1) && float.TryParse(parts[2], out float m1))
                            {
                                float s1 = 0f;
                                if (parts.Length >= 4) float.TryParse(parts[3], out s1);
                                targetHour = h1 + (m1 / 60f) + (s1 / 3600f);
                            }
                            else
                            {
                                string raw = parts[1].ToLowerInvariant().Replace("h", ":").Replace("m", ":").Replace("s", "");
                                string[] tParts = raw.Split(new char[] { ':' }, StringSplitOptions.RemoveEmptyEntries);
                                if (tParts.Length >= 2 && float.TryParse(tParts[0], out float h2) && float.TryParse(tParts[1], out float m2))
                                {
                                    float s2 = 0f;
                                    if (tParts.Length >= 3) float.TryParse(tParts[2], out s2);
                                    targetHour = h2 + (m2 / 60f) + (s2 / 3600f);
                                }
                                else if (float.TryParse(parts[1], out float hDec))
                                {
                                    targetHour = hDec;
                                }
                            }

                            if (targetHour >= 0f)
                            {
                                targetHour = Mathf.Clamp(targetHour, 0f, 23.999f);
                                gd.NetworktimeOfDay = targetHour;
                                int hh = Mathf.FloorToInt(targetHour);
                                int mm = Mathf.FloorToInt((targetHour - hh) * 60f);
                                int ss = Mathf.FloorToInt(((targetHour - hh) * 60f - mm) * 60f);
                                SendChatReply(hostPoc, string.Format("Heure: {0:00}:{1:00}:{2:00}", hh, mm, ss));
                            }
                        }
                        break;

                    case "!clean":
                    case "!cartons":
                        {
                            int count = 0;
                            foreach (BoxData box in UnityEngine.Object.FindObjectsByType<BoxData>(FindObjectsSortMode.None))
                            {
                                if (box != null && box.numberOfProducts <= 0)
                                {
                                    Mods.DeleteObject(box.gameObject);
                                    count++;
                                }
                            }
                            SendChatReply(hostPoc, "Cartons vides supprimés: " + count);
                        }
                        break;

                    case "!empspeed":
                        if (parts.Length >= 2 && float.TryParse(parts[1], out float empVal))
                        {
                            CoolGUI.employeeSpeedMult = Mathf.Clamp(empVal, 1f, 10f);
                            CoolGUI.customEmployeeSpeed = CoolGUI.employeeSpeedMult > 1.01f;
                            CoolGUI.ApplyEmployeeSpeed(CoolGUI.employeeSpeedMult);
                            SendChatReply(hostPoc, "Vitesse employés: " + CoolGUI.employeeSpeedMult.ToString("0.0") + "x");
                        }
                        break;

                    case "!speed":
                        if (!IsHost(__instance))
                        {
                            SendChatReply(hostPoc, "!speed ne peut modifier que l'hôte (vitesse locale).");
                            break;
                        }
                        if (parts.Length >= 2 && float.TryParse(parts[1], out float spdVal))
                        {
                            CoolGUI.playerSpeedMult = Mathf.Clamp(spdVal, 1f, 6f);
                            CoolGUI.customPlayerSpeed = CoolGUI.playerSpeedMult > 1.01f;
                            if (!CoolGUI.customPlayerSpeed && StarterAssets.FirstPersonController.Instance != null)
                            {
                                StarterAssets.FirstPersonController.Instance.MoveSpeed = 5f;
                                StarterAssets.FirstPersonController.Instance.SprintSpeed = 10f;
                            }
                            SendChatReply(hostPoc, "Vitesse hôte: " + CoolGUI.playerSpeedMult.ToString("0.0") + "x");
                        }
                        break;

                    case "!jump":
                        if (!IsHost(__instance))
                        {
                            SendChatReply(hostPoc, "!jump ne peut modifier que l'hôte (saut local).");
                            break;
                        }
                        if (parts.Length >= 2 && float.TryParse(parts[1], out float jmpVal))
                        {
                            CoolGUI.playerJumpMult = Mathf.Clamp(jmpVal, 1f, 6f);
                            CoolGUI.customPlayerJump = CoolGUI.playerJumpMult > 1.01f;
                            if (!CoolGUI.customPlayerJump && StarterAssets.FirstPersonController.Instance != null)
                            {
                                StarterAssets.FirstPersonController.Instance.JumpHeight = 1.2f;
                            }
                            SendChatReply(hostPoc, "Saut hôte: " + CoolGUI.playerJumpMult.ToString("0.0") + "x");
                        }
                        break;

                    case "!info":
                        if (gd != null)
                        {
                            int hh = Mathf.FloorToInt(gd.NetworktimeOfDay);
                            int mm = Mathf.FloorToInt((gd.NetworktimeOfDay - hh) * 60f);
                            SendChatReply(hostPoc, string.Format("Argent: {0:0.00}$ | Lvl: {1} | Pts: {2} | Heure: {3:00}:{4:00} | Mult: {5:0.0}x",
                                gd.gameFunds, gd.gameFranchiseLevel, gd.gameFranchisePoints, hh, mm, CoolGUI.moneyMultiplier));
                        }
                        break;

                    case "!stats":
                        if (gd != null)
                        {
                            SendChatReply(hostPoc, string.Format("Jour {0} | Caisse: {1:0.00}$ | Clients: {2} | Ruptures: {3} | Caisses IA: {4} | Restock IA: {5}",
                                gd.gameDay, gd.gameFunds, menu.AIManager.liveCustomersCount, menu.AIManager.liveLowStockCount,
                                menu.AIManager.totalCheckouts, menu.AIManager.totalRestocked));
                        }
                        break;

                    case "!buy":
                        if (gdm != null && gd != null && parts.Length >= 2 && int.TryParse(parts[1], out int buyId))
                        {
                            ManagerBlackboard mb = gdm.GetComponent<ManagerBlackboard>();
                            GameObject target = __instance != null ? __instance.gameObject : lp;
                            int nb = 1;
                            if (parts.Length >= 3) int.TryParse(parts[2], out nb);
                            nb = Mathf.Clamp(nb, 1, 10);
                            MethodInfo pm = typeof(ManagerBlackboard).GetMethod("PricePerBoxRetrieve", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                            float price = (mb != null && pm != null && pm.Invoke(mb, new object[] { buyId }) is float pf) ? pf : 0f;
                            float total = price * nb;
                            if (price > 0f && gd.gameFunds >= total && mb != null && target != null)
                            {
                                gd.CmdAlterFundsWithoutExperience(-total);
                                for (int i = 0; i < nb; i++)
                                {
                                    Vector3 pos = target.transform.position + target.transform.forward * (1.8f + (i / 3) * 0.6f) + target.transform.right * ((i % 3) * 0.6f - 0.6f) + Vector3.up * 0.6f;
                                    mb.CmdSpawnBoxFromPlayer(pos, buyId, 12, 1f);
                                }
                                SendChatReply(hostPoc, "Achete " + nb + "x ID " + buyId + " (-" + total.ToString("0.00") + "$)");
                            }
                            else
                            {
                                SendChatReply(hostPoc, "Fonds insuffisants ou ID invalide (" + total.ToString("0.00") + "$)");
                            }
                        }
                        break;
                }
            }
            catch (Exception) { }
        }
    }

    [HarmonyPatch(typeof(Steamworks.SteamApps), "BIsDlcInstalled")]
    public class SteamDLCPatch
    {
        static bool Prefix(ref bool __result)
        {
            if (CoolGUI.unlockSteamDLC)
            {
                __result = true;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Steamworks.SteamApps), "BIsSubscribedApp")]
    public class SteamSubscribedAppPatch
    {
        static bool Prefix(ref bool __result)
        {
            if (CoolGUI.unlockSteamDLC)
            {
                __result = true;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Steamworks.SteamApps), "BIsAppInstalled")]
    public class SteamAppInstalledPatch
    {
        static bool Prefix(ref bool __result)
        {
            if (CoolGUI.unlockSteamDLC)
            {
                __result = true;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(ChatController), "AddToChatOutput")]
    public class ChatOverflowFixPatch
    {
        static void Postfix(ChatController __instance, string __0)
        {
            try
            {
                if (!NetworkServer.active && !string.IsNullOrEmpty(__0))
                {
                    // Strip TMP rich-text tags like <color=#...>Name:</color> !help
                    string plain = System.Text.RegularExpressions.Regex.Replace(__0, "<.*?>", string.Empty).Trim();
                    PlayerObjectController localPoc = NetworkClient.localPlayer != null
                        ? NetworkClient.localPlayer.GetComponent<PlayerObjectController>()
                        : null;
                    if (localPoc == null)
                    {
                        GameObject lp = GameObject.Find("LocalGamePlayer");
                        if (lp != null) localPoc = lp.GetComponent<PlayerObjectController>();
                    }
                    if (localPoc != null)
                    {
                        string cmdText = null;
                        if (plain.StartsWith("!"))
                        {
                            cmdText = plain;
                        }
                        else if (!string.IsNullOrEmpty(localPoc.PlayerName))
                        {
                            string prefix = localPoc.PlayerName + ":";
                            int idx = plain.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
                            if (idx >= 0)
                            {
                                string after = plain.Substring(idx + prefix.Length).Trim();
                                if (after.StartsWith("!")) cmdText = after;
                            }
                        }
                        if (!string.IsNullOrEmpty(cmdText))
                        {
                            ChatCommandsPatch.HandleCommand(localPoc, cmdText);
                        }
                    }
                }
                if (__instance == null || __instance.ChatDisplayOutput == null) return;
                __instance.ChatDisplayOutput.overflowMode = TMPro.TextOverflowModes.Truncate;
                string txt = __instance.ChatDisplayOutput.text;
                if (string.IsNullOrEmpty(txt)) return;
                string[] lines = txt.Replace("\r", "").Split('\n');
                if (lines.Length > 10)
                {
                    int start = lines.Length - 10;
                    __instance.ChatDisplayOutput.text = string.Join("\n", lines, start, 10);
                }
            }
            catch (Exception) { }
        }
    }
}
