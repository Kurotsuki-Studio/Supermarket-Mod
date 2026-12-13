//using SupermarketTogetherKacker.Patches;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Reflection;
using Mirror;
using StarterAssets;
using Steamworks;
using UnityEngine;
using SupermarketTogetherKacker.tools;
using Unity.VisualScripting;
using Color = UnityEngine.Color;
using Random = System.Random;

namespace SupermarketTogetherKacker.menu
{
    public class CoolGUI : MonoBehaviour
    {
        // GUI Crap
        private Rect windowRect = new Rect(20, 20, 680, 560);
        private Vector2 modScrollPos;
        private Vector2 categoryScrollPos;
        private string menuName = "Dia Mods";
        private string menuTitle;

        // All the mods
        private bool showGUI = true;
        private float moneyAdd = 0f;
        private string moneyAddString;

        private int pointsAdd = 0;

        private int productID = 0;
        private string productIDString;
        private bool waterBoxSpammer = false;
        private bool perkSpam = false;
        private bool employeeSpam = false;
        private bool everyBoxSpam = false;
        private bool spamPushOthers = false;
        private bool moneySpam = false;
        private bool antiTheft;
        private bool spamPush;
        private bool messageSpam = false;
        private string messageString = "";
        private string newSuperMarketName = "";
        private Color lastColor;
        private bool autoCheckout;
        private string newUsername;
        private bool coolHeckerButton;
        private bool disableOthersMovement;
        private bool disableMovement;
        private bool randomBoxSpam;
        private bool spamHitNPCs;
        private bool instantCrasher;
        private bool boxLagger;
        private bool antiCrash;
        private bool classicBoxSpam;
        private bool airJump;
        private bool becomeHost;
        private bool speedBoost;
        private bool jumpBoost;
        private bool noJumpDelay;
        private bool messageCrasher;
        private bool ascendAll;
        private bool ascendOthers;
        private bool idBasedBoxSpam;
        private bool idBasedBoxSpamEverywhere;
        private bool theHolding;
        private bool theHoldingOthers;
        private bool checkoutSpaz;
        private bool freeDestruction;
        private bool nothingSpammer;
        private bool priceSpaz;

        private bool finishedSpeedBoost;
        private bool finishedJumpBoost;
        private bool finishedNoJumpDelay;
        private bool finishedAntiCrash;

        private float infoPageDelayTime = 0.1f;
        private float lastInfoPageExecutionTime = -1f;
        private string infoPageText;

        // Anti Crasher Vars
        private Vector3 lastPlayerPosition;
        private float antiCrashGameObjectTime = -1f;
        private float antiCrashGameObjectDelay = 5f;

        private float fov = 90f;

        // Boosts & QoL Vars
        public static float moneyMultiplier = 1f;
        public static bool chatCommandsEnabled = true;
        public static bool freezeTime = false;
        public static float employeeSpeedMult = 1f;
        public static bool customEmployeeSpeed = false;
        public static float playerSpeedMult = 1f;
        public static bool customPlayerSpeed = false;
        public static float playerJumpMult = 1f;
        public static bool customPlayerJump = false;
        public static bool autoAntiThief = false;
        public static bool autoRepairCheckouts = false;
        public static bool chatAdminOnly = false;
        public static bool destroyMode = false;
        public static bool unlockSteamDLC = true;
        private static GameObject lastDestroyTarget = null;
        private static int lastDestroyParentIdx = -1;
        private static int lastDestroyChildIdx = -1;
        private static HighlightPlus.HighlightEffect activeDestroyHighlight = null;
        public static bool safeMode = true;
        private float lastAutoTickTime = 0f;
        private ChatController cachedChat = null;
        private int lastChatLen = -1;
        private float lastChatCheck = 0f;
        private float lastEmpSpeedTick = 0f;
        private float lastSaveTick = 0f;
        private bool wasCustomPlayerSpeed = false;
        private bool wasCustomPlayerJump = false;
        private bool wasCustomEmployeeSpeed = false;
        private string customAmountStr = "500";
        private bool flyMode = false;
        private float flySpeed = 15f;
        private float? savedGravity = null;
        private FieldInfo verticalVelField = typeof(FirstPersonController).GetField("_verticalVelocity", BindingFlags.NonPublic | BindingFlags.Instance);
        
        private PlayerNetwork selectedPlayer = null;
        private bool ascentTarget;
        private bool waterSpammerPlayerSelected;
        private bool theHoldingPlayerSelected;
        private bool spamHitSelected;
        private bool disableMovementSelected;
        
        public enum ModCategory
        {
            Home,
            Boosts,
            AIManager,
            Market,
            Player,
            Stats,
            Map,
            Server,
            Extras,
            NPC,
            PlayerSpecific,
            Info,
            Debug,
        }

        Dictionary<ModCategory, string> ModCategoryNames = new Dictionary<ModCategory, string>
        {
            { ModCategory.Home, "Home" },
            { ModCategory.Boosts, "Boosts / QoL" },
            { ModCategory.AIManager, "AI Manager" },
            { ModCategory.Market, "Market" },
            { ModCategory.Player, "Player" },
            { ModCategory.Stats, "Stats" },
            { ModCategory.Map, "Map" },
            { ModCategory.Server, "Server" },
            { ModCategory.Extras, "Extras" },
            { ModCategory.NPC, "NPC" },
            { ModCategory.PlayerSpecific, "Player Specific" },
            { ModCategory.Info, "Info" },
            { ModCategory.Debug, "Debug" }
        };


        public ModCategory currentCategory = ModCategory.Boosts;
        
        void OnGUI()
        {
            GUI.backgroundColor = new Color(0.08f, 0.08f, 0.12f, 0.92f);
            GUI.contentColor = Color.white;
            GUI.color = Color.white;
            
            //GUI.skin.window.normal.background = Notify.MakeRoundedTexture(Notify.notifyRoundness, Color.black);
            //GUI.skin.box.normal.background = Notify.MakeRoundedTexture(Notify.notifyRoundness, Color.black);
            
            //GUI.skin.window.normal.background = Mods.MakeTex(100, 100, Color.black);
            //GUI.skin.box.normal.background = Mods.MakeTex(100, 100, Color.white);
            //GUI.skin.button.normal.background = Mods.MakeTex(1, 1, Color.HSVToRGB(330f, 15f, 5f));
            //GUI.skin.button.hover.background = Mods.MakeTex(1, 1, Color.HSVToRGB(200f, 10f, 5f));
            //GUI.skin.horizontalScrollbar.normal.background = Mods.MakeTex(1, 1, Color.HSVToRGB(330f, 0f, 0f));
            //GUI.skin.verticalScrollbar.normal.background = Mods.MakeTex(1, 1, Color.HSVToRGB(330f, 0f, 0f));
            //GUI.skin.window.border = new RectOffset(5, 5, 5, 5);
            //GUI.skin.window.padding = new RectOffset(10, 10, 10, 10);
            //GUI.skin.window.alignment = TextAnchor.MiddleCenter;

            if (showGUI)
            {
                try
                {
                    GUI.BringWindowToFront(94821);
                    windowRect = GUI.Window(94821, windowRect, WindowFunction, menuTitle);
                }
                catch (Exception) { }
            }
        }

        private GameData GetGameDataSafe()
        {
            GameObject gdm = GameObject.Find("GameDataManager");
            if (gdm == null)
            {
                Notify.Send("Pas dans une partie !", Notify.NotificationType.Error);
                return null;
            }
            GameData gd = gdm.GetComponent<GameData>();
            if (gd == null)
            {
                Notify.Send("GameData introuvable !", Notify.NotificationType.Error);
                return null;
            }
            return gd;
        }

        void WindowFunction(int windowID)
        {
            GUI.DragWindow(new Rect(0, 0, windowRect.width, 22));

            GUILayout.BeginVertical();

            // 2-row category grid (no horizontal scroll needed)
            ModCategory[] categories = (ModCategory[])Enum.GetValues(typeof(ModCategory));
            int half = (categories.Length + 1) / 2;
            GUILayout.BeginHorizontal();
            for (int i = 0; i < half; i++)
            {
                ModCategory cat = categories[i];
                string label = (cat == currentCategory) ? "<color=#00FFFF><b>" + ModCategoryNames[cat] + "</b></color>" : ModCategoryNames[cat];
                if (GUILayout.Button(label, GUILayout.Height(24)))
                {
                    currentCategory = cat;
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            for (int i = half; i < categories.Length; i++)
            {
                ModCategory cat = categories[i];
                string label = (cat == currentCategory) ? "<color=#00FFFF><b>" + ModCategoryNames[cat] + "</b></color>" : ModCategoryNames[cat];
                if (GUILayout.Button(label, GUILayout.Height(24)))
                {
                    currentCategory = cat;
                }
            }
            GUILayout.EndHorizontal();

            // Quick Bar
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("<color=#90EE90>+10$</color>", GUILayout.Height(22)))
            {
                GameData gd = GetGameDataSafe();
                if (gd != null) { gd.CmdAlterFundsWithoutExperience(10f); Notify.Send("+10$", Notify.NotificationType.Success); }
            }
            if (GUILayout.Button("<color=#90EE90>+50$</color>", GUILayout.Height(22)))
            {
                GameData gd = GetGameDataSafe();
                if (gd != null) { gd.CmdAlterFundsWithoutExperience(50f); Notify.Send("+50$", Notify.NotificationType.Success); }
            }
            if (GUILayout.Button("<color=#90EE90>+500$</color>", GUILayout.Height(22)))
            {
                GameData gd = GetGameDataSafe();
                if (gd != null) { gd.CmdAlterFundsWithoutExperience(500f); Notify.Send("+500$", Notify.NotificationType.Success); }
            }
            if (GUILayout.Button("<color=#90EE90>+5000$</color>", GUILayout.Height(22)))
            {
                GameData gd = GetGameDataSafe();
                if (gd != null) { gd.CmdAlterFundsWithoutExperience(5000f); Notify.Send("+5000$", Notify.NotificationType.Success); }
            }
            if (GUILayout.Button("<color=#90EE90>+50k$</color>", GUILayout.Height(22)))
            {
                GameData gd = GetGameDataSafe();
                if (gd != null) { gd.CmdAlterFundsWithoutExperience(50000f); Notify.Send("+50000$", Notify.NotificationType.Success); }
            }
            if (GUILayout.Button("<color=#FFD700>+10 Pts</color>", GUILayout.Height(22)))
            {
                GameObject gdm = GameObject.Find("GameDataManager");
                UpgradesManager um = gdm != null ? gdm.GetComponent<UpgradesManager>() : null;
                if (um != null) { um.CmdAcquirePerk(0, -10); Notify.Send("+10 Points", Notify.NotificationType.Success); }
                else { Notify.Send("Pas dans une partie !", Notify.NotificationType.Error); }
            }
            if (GUILayout.Button(flyMode ? "<color=green>Fly ON</color>" : "Fly (F3)", GUILayout.Height(22)))
            {
                ToggleFly();
            }
            if (GUILayout.Button("Curseur (F2)", GUILayout.Height(22)))
            {
                bool show = !Cursor.visible;
                Cursor.visible = show;
                Cursor.lockState = show ? CursorLockMode.None : CursorLockMode.Locked;
            }
            if (GUILayout.Button("Masquer (F1)", GUILayout.Height(22)))
            {
                showGUI = false;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6);

            // Vertical scrolling for mods
            modScrollPos = GUILayout.BeginScrollView(modScrollPos, GUILayout.Height(430));
            GUILayout.BeginVertical();
            try
            {
                DisplayMods();
            }
            catch (Exception ex)
            {
                GUILayout.Label("<color=red>Menu Error: " + ex.Message + "</color>");
            }
            GUILayout.EndVertical();
            GUILayout.EndScrollView();

            GUILayout.EndVertical();
        }

        void DisplayMods()
        {
            switch (currentCategory)
            {
                case ModCategory.Home:
                    DisplayHomePage();
                    break;
                case ModCategory.Boosts:
                    DisplayBoostsMods();
                    break;
                case ModCategory.AIManager:
                    DisplayAIManagerPage();
                    break;
                case ModCategory.Market:
                    DisplayMarketMods();
                    break;
                case ModCategory.Player:
                    DisplayPlayerMods();
                    break;
                case ModCategory.Stats:
                    DisplayStatsMods();
                    break;
                case ModCategory.Map:
                    DisplayMapMods();
                    break;
                case ModCategory.Server:
                    DisplayServerMods();
                    break;
                case ModCategory.Extras:
                    DisplayExtraMods();
                    break;
                case ModCategory.NPC:
                    DisplayNPCMods();
                    break;
                case ModCategory.PlayerSpecific:
                    DisplayPlayerSpecificMods();
                    break;
                case ModCategory.Info:
                    DisplayInfoPage();
                    break;
                case ModCategory.Debug:
                    DisplayDebugMods();
                    break;
            }
        }

        void DisplayAIManagerPage()
        {
            GUILayout.Label("<b><color=#00FFFF>=== AI Manager (Bot Autonome Sans Utiliser Ton Joueur) ===</color></b>");
            GUILayout.Label("Statut : <b>" + (menu.AIManager.aiEnabled ? "<color=green>" + menu.AIManager.currentStatus + "</color>" : "<color=red>En veille</color>") + "</b>   |   Raccourci : <b>[F4]</b>");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(menu.AIManager.aiEnabled ? "<color=green>ON</color>: Activer Bot IA [F4]" : "<color=red>OFF</color>: Activer Bot IA [F4]", GUILayout.Height(28)))
            {
                menu.AIManager.ToggleAI();
            }
            if (GUILayout.Button(menu.AIManager.legitMode ? "<color=#90EE90>Mode: LEGIT (Budget réel)</color>" : "<color=#FF6B6B>Mode: TURBO (Gratuit)</color>", GUILayout.Height(28)))
            {
                menu.AIManager.legitMode = !menu.AIManager.legitMode;
                menu.AIManager.LogDecision("Passage en mode " + (menu.AIManager.legitMode ? "Legit" : "Turbo"));
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Preset: Assistant Legit (0$)", GUILayout.Height(24))) menu.AIManager.ApplyPreset(0);
            if (GUILayout.Button("Preset: Pilote Auto Total", GUILayout.Height(24))) menu.AIManager.ApplyPreset(1);
            if (GUILayout.Button("Preset: Mode Turbo AFK", GUILayout.Height(24))) menu.AIManager.ApplyPreset(2);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Réserve sécurité cash : <b>" + menu.AIManager.reserveCash.ToString("0") + "$</b>", GUILayout.Width(210));
            menu.AIManager.reserveCash = Mathf.Round(GUILayout.HorizontalSlider(menu.AIManager.reserveCash, 0f, 2000f) / 50f) * 50f;
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.Label("<b><color=#00FFFF>=== Modules gérés par l'IA ===</color></b>");
            GUILayout.BeginHorizontal();
            menu.AIManager.autoCheckout = GUILayout.Toggle(menu.AIManager.autoCheckout, "Caisses & Réparations Auto");
            menu.AIManager.autoRestock = GUILayout.Toggle(menu.AIManager.autoRestock, "Restock Rayons Auto");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            menu.AIManager.autoOrderBoxes = GUILayout.Toggle(menu.AIManager.autoOrderBoxes, "Achat Cartons Auto (Legit)");
            menu.AIManager.autoSecurity = GUILayout.Toggle(menu.AIManager.autoSecurity, "Anti-Voleurs & Déchets");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            menu.AIManager.autoPricing = GUILayout.Toggle(menu.AIManager.autoPricing, "Prix Optimaux (1.85x)");
            menu.AIManager.autoBills = GUILayout.Toggle(menu.AIManager.autoBills, "Paiement Factures Auto");
            menu.AIManager.autoSchedule = GUILayout.Toggle(menu.AIManager.autoSchedule, "Ouverture/Fermeture Auto");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            menu.AIManager.autoExpand = GUILayout.Toggle(menu.AIManager.autoExpand, "Auto-Croissance (Tiers/Espace/Staff)");
            menu.AIManager.autoBuildShelves = GUILayout.Toggle(menu.AIManager.autoBuildShelves, "Auto-Construction Rayons");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            menu.AIManager.aiAvatarEnabled = GUILayout.Toggle(menu.AIManager.aiAvatarEnabled, "Avatar Kurotsuki [IA] (Visible par tous)");
            menu.AIManager.autoPromos = GUILayout.Toggle(menu.AIManager.autoPromos, "Promotions Auto");
            GUILayout.EndHorizontal();
            menu.AIManager.instantAllCheckouts = GUILayout.Toggle(menu.AIManager.instantAllCheckouts, "Auto-Caisse Instant (Toutes les caisses en même temps)");

            GUILayout.Space(6);
            GUILayout.Label("<b><color=#FFD700>Analyse en direct : </color></b>"
                + "Clients: " + menu.AIManager.liveCustomersCount
                + " | Ruptures/Bas: " + menu.AIManager.liveLowStockCount
                + " | Encaissements: " + menu.AIManager.totalCheckouts
                + " | Restock: " + menu.AIManager.totalRestocked
                + " | Achats: " + menu.AIManager.totalBoxesOrdered + " (" + menu.AIManager.totalSpent.ToString("0") + "$)"
                + " | Rayons: " + menu.AIManager.totalShelvesBuilt
                + " | Volés: " + menu.AIManager.totalStolenSaved);

            GUILayout.Space(4);
            GUILayout.Label("<b><color=#00FFFF>=== Journal des décisions IA ===</color></b>");
            for (int i = menu.AIManager.decisionLog.Count - 1; i >= 0; i--)
            {
                GUILayout.Label("<size=11>" + menu.AIManager.decisionLog[i] + "</size>");
            }
        }

        void DisplayBoostsMods()
        {
            GUILayout.BeginHorizontal();
            string dlcTopText = unlockSteamDLC ? "<color=green>ON</color>: Unlock Extension Steam (DLC)" : "<color=red>OFF</color>: Unlock Extension Steam (DLC)";
            if (GUILayout.Button(dlcTopText, GUILayout.Height(26)))
            {
                unlockSteamDLC = !unlockSteamDLC;
                if (unlockSteamDLC) ApplySteamDLCUnlock();
                Notify.Send(unlockSteamDLC ? "Extension Steam (DLC) débloquée à chaud !" : "Extension Steam (DLC) désactivée", Notify.NotificationType.Success);
            }
            if (GUILayout.Button("<color=#00FFFF>Spawn Random Box (Aléatoire)</color>", GUILayout.Height(26)))
            {
                SpawnTrulyRandomBox();
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(4);

            GUILayout.Label("<b><color=#00FFFF>=== Multiplicateur d'Argent (Ventes & Gains) ===</color></b>");
            GUILayout.BeginHorizontal();
            GUILayout.Label("Multiplicateur : <b>" + moneyMultiplier.ToString("0.0") + "x</b>", GUILayout.Width(170));
            moneyMultiplier = Mathf.Round(GUILayout.HorizontalSlider(moneyMultiplier, 1f, 50f) * 2f) / 2f;
            if (GUILayout.Button("1x", GUILayout.Width(40))) moneyMultiplier = 1f;
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label("<b><color=#00FFFF>=== Contrôle du Temps ===</color></b>");
            string freezeText = freezeTime ? "<color=green>ON</color>: Figer l'heure" : "<color=red>OFF</color>: Figer l'heure";
            if (GUILayout.Button(freezeText, GUILayout.Height(25)))
            {
                freezeTime = !freezeTime;
                GameData gd = GetGameDataSafe();
                if (gd != null && !freezeTime) gd.timeFactor = 1f;
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("09:00", GUILayout.Height(24))) { GameData gd = GetGameDataSafe(); if (gd != null) gd.NetworktimeOfDay = 9f; }
            if (GUILayout.Button("12:00", GUILayout.Height(24))) { GameData gd = GetGameDataSafe(); if (gd != null) gd.NetworktimeOfDay = 12f; }
            if (GUILayout.Button("18:00", GUILayout.Height(24))) { GameData gd = GetGameDataSafe(); if (gd != null) gd.NetworktimeOfDay = 18f; }
            if (GUILayout.Button("22:00", GUILayout.Height(24))) { GameData gd = GetGameDataSafe(); if (gd != null) gd.NetworktimeOfDay = 22f; }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label("<b><color=#00FFFF>=== Sliders Vitesse & Saut ===</color></b>");
            GUILayout.BeginHorizontal();
            customPlayerSpeed = GUILayout.Toggle(customPlayerSpeed, "Vitesse Joueur (" + playerSpeedMult.ToString("0.0") + "x)", GUILayout.Width(190));
            playerSpeedMult = Mathf.Round(GUILayout.HorizontalSlider(playerSpeedMult, 1f, 6f) * 2f) / 2f;
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            customPlayerJump = GUILayout.Toggle(customPlayerJump, "Saut Joueur (" + playerJumpMult.ToString("0.0") + "x)", GUILayout.Width(190));
            playerJumpMult = Mathf.Round(GUILayout.HorizontalSlider(playerJumpMult, 1f, 6f) * 2f) / 2f;
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            customEmployeeSpeed = GUILayout.Toggle(customEmployeeSpeed, "Vitesse Employés (" + employeeSpeedMult.ToString("0.0") + "x)", GUILayout.Width(190));
            employeeSpeedMult = Mathf.Round(GUILayout.HorizontalSlider(employeeSpeedMult, 1f, 10f) * 2f) / 2f;
            GUILayout.EndHorizontal();

            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            string flyText = flyMode ? "<color=green>ON</color>: Fly [F3]" : "<color=red>OFF</color>: Fly [F3]";
            if (GUILayout.Button(flyText, GUILayout.Width(140), GUILayout.Height(24)))
            {
                ToggleFly();
            }
            GUILayout.Label("Vitesse Fly: " + flySpeed.ToString("0"), GUILayout.Width(105));
            flySpeed = Mathf.Round(GUILayout.HorizontalSlider(flySpeed, 5f, 50f));
            GUILayout.EndHorizontal();

            string destroyText = destroyMode ? "<color=#00FFFF>ON</color>: Mode Destroy (Masse Gratuite + Glow Bleu) [F5]" : "<color=red>OFF</color>: Mode Destroy (Masse Gratuite) [F5]";
            if (GUILayout.Button(destroyText, GUILayout.Height(26)))
            {
                ToggleDestroyMode();
            }

            GUILayout.Space(8);
            GUILayout.Label("<b><color=#00FFFF>=== Magasin & Nettoyage ===</color></b>");
            if (GUILayout.Button("<color=#00FFFF>Spawn Random Box (Produit & Qté Aléatoires)</color>", GUILayout.Height(26)))
            {
                SpawnTrulyRandomBox();
            }
            string dlcText = unlockSteamDLC ? "<color=green>ON</color>: Unlock Extension Steam (DLC)" : "<color=red>OFF</color>: Unlock Extension Steam (DLC)";
            if (GUILayout.Button(dlcText, GUILayout.Height(26)))
            {
                unlockSteamDLC = !unlockSteamDLC;
                if (unlockSteamDLC) ApplySteamDLCUnlock();
                Notify.Send(unlockSteamDLC ? "Extension Steam (DLC) débloquée !" : "Extension Steam (DLC) désactivée", Notify.NotificationType.Success);
            }
            if (GUILayout.Button("Supprimer tous les cartons vides", GUILayout.Height(26)))
            {
                int count = 0;
                foreach (BoxData box in FindObjectsByType<BoxData>(FindObjectsSortMode.None))
                {
                    if (box != null && box.numberOfProducts <= 0)
                    {
                        Mods.DeleteObject(box.gameObject);
                        count++;
                    }
                }
                Notify.Send("Cartons vides supprimés : " + count, Notify.NotificationType.Success);
            }
            if (GUILayout.Button("<color=#FFD700>Reset Arbre de Skills (Garder Lvl & Récupérer Points)</color>", GUILayout.Height(26)))
            {
                int lvl = ResetSkillTree();
                if (lvl >= 0) Notify.Send("Skills reset ! Points dispo = Lvl (" + lvl + ")", Notify.NotificationType.Success);
                else Notify.Send("Pas dans une partie !", Notify.NotificationType.Error);
            }

            GUILayout.BeginHorizontal();
            customAmountStr = GUILayout.TextField(customAmountStr, GUILayout.Width(100), GUILayout.Height(25));
            if (GUILayout.Button("<color=#90EE90>+ Valeur $</color>", GUILayout.Height(25)))
            {
                float val;
                if (float.TryParse(customAmountStr, out val))
                {
                    float amount = Mathf.Abs(val);
                    GameData gd = GetGameDataSafe();
                    if (gd != null) { gd.CmdAlterFundsWithoutExperience(amount); Notify.Send("+" + amount + "$", Notify.NotificationType.Success); }
                }
            }
            if (GUILayout.Button("<color=#FF6B6B>- Valeur $</color>", GUILayout.Height(25)))
            {
                float val;
                if (float.TryParse(customAmountStr, out val))
                {
                    float amount = -Mathf.Abs(val);
                    GameData gd = GetGameDataSafe();
                    if (gd != null) { gd.CmdAlterFundsWithoutExperience(amount); Notify.Send(amount + "$", Notify.NotificationType.Success); }
                }
            }
            if (GUILayout.Button("<color=#FFD700>+ Valeur Pts</color>", GUILayout.Height(25)))
            {
                int val;
                if (int.TryParse(customAmountStr, out val))
                {
                    GameObject gdm = GameObject.Find("GameDataManager");
                    UpgradesManager um = gdm != null ? gdm.GetComponent<UpgradesManager>() : null;
                    if (um != null) { um.CmdAcquirePerk(0, -Mathf.Abs(val)); Notify.Send("+" + Mathf.Abs(val) + " Points", Notify.NotificationType.Success); }
                    else { Notify.Send("Pas dans une partie !", Notify.NotificationType.Error); }
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("<color=#FF6B6B>-10$</color>", GUILayout.Height(22))) { GameData gd = GetGameDataSafe(); if (gd != null) { gd.CmdAlterFundsWithoutExperience(-10f); Notify.Send("-10$", Notify.NotificationType.Success); } }
            if (GUILayout.Button("<color=#FF6B6B>-50$</color>", GUILayout.Height(22))) { GameData gd = GetGameDataSafe(); if (gd != null) { gd.CmdAlterFundsWithoutExperience(-50f); Notify.Send("-50$", Notify.NotificationType.Success); } }
            if (GUILayout.Button("<color=#FF6B6B>-500$</color>", GUILayout.Height(22))) { GameData gd = GetGameDataSafe(); if (gd != null) { gd.CmdAlterFundsWithoutExperience(-500f); Notify.Send("-500$", Notify.NotificationType.Success); } }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label("<b><color=#00FFFF>=== Commandes Chat (Pour tout le lobby) ===</color></b>");
            GUILayout.BeginHorizontal();
            string chatCmdText = chatCommandsEnabled ? "<color=green>ON</color>: Commandes Chat" : "<color=red>OFF</color>: Commandes Chat";
            if (GUILayout.Button(chatCmdText, GUILayout.Height(25)))
            {
                chatCommandsEnabled = !chatCommandsEnabled;
                Notify.Send(chatCommandsEnabled ? "Commandes Chat activées" : "Commandes Chat désactivées", Notify.NotificationType.Info);
            }
            string adminOnlyText = chatAdminOnly ? "<color=yellow>Admin Only: ON</color>" : "Public (Tous): ON";
            if (GUILayout.Button(adminOnlyText, GUILayout.Height(25)))
            {
                chatAdminOnly = !chatAdminOnly;
                Notify.Send(chatAdminOnly ? "Grosses commandes réservées à l'hôte" : "Commandes ouvertes à tous", Notify.NotificationType.Info);
            }
            if (GUILayout.Button(safeMode ? "<color=green>Safe Mode: ON</color>" : "<color=red>Safe Mode: OFF</color>", GUILayout.Height(25)))
            {
                safeMode = !safeMode;
                Notify.Send(safeMode ? "Boutons destructeurs protégés" : "Protection désactivée", Notify.NotificationType.Info);
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label("<b><color=#00FFFF>=== Automatisation & Magasin Pro ===</color></b>");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Prix Optimaux (1.85x)", GUILayout.Height(25)))
            {
                int n = SetOptimalPrices();
                Notify.Send("Prix optimisés : " + n + " produits", Notify.NotificationType.Success);
            }
            if (GUILayout.Button("Payer Factures & Prêts", GUILayout.Height(25)))
            {
                PayAllBillsAndLoan();
                Notify.Send("Factures et prêts payés !", Notify.NotificationType.Success);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Rassembler Cartons", GUILayout.Height(25)))
            {
                int n = GatherBoxesToHost();
                Notify.Send("Cartons rassemblés : " + n, Notify.NotificationType.Success);
            }
            if (GUILayout.Button("Supprimer Déchets", GUILayout.Height(25)))
            {
                ClearAllTrash();
                Notify.Send("Déchets supprimés !", Notify.NotificationType.Success);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(autoAntiThief ? "<color=green>ON</color>: Auto Anti-Voleurs" : "<color=red>OFF</color>: Auto Anti-Voleurs", GUILayout.Height(25)))
            {
                autoAntiThief = !autoAntiThief;
            }
            if (GUILayout.Button(autoRepairCheckouts ? "<color=green>ON</color>: Auto-Réparer Caisses" : "<color=red>OFF</color>: Auto-Réparer Caisses", GUILayout.Height(25)))
            {
                autoRepairCheckouts = !autoRepairCheckouts;
            }
            GUILayout.EndHorizontal();

            if (GUILayout.Button("Vérifier les mises à jour", GUILayout.Height(24)))
            {
                AutoUpdater.CheckForUpdates(true);
            }

            GUILayout.Space(8);
            GUILayout.Label("<b><color=#00FFFF>=== Actions sur les autres joueurs ===</color></b>");
            GUILayout.BeginHorizontal();
            string ascendOthersText = ascendOthers ? "<color=green>ON</color>: Léviter autres" : "<color=red>OFF</color>: Léviter autres";
            if (GUILayout.Button(ascendOthersText, GUILayout.Height(24)))
            {
                ascendOthers = !ascendOthers;
                Notify.Send(ascendOthers ? "Lévitation des autres activée" : "Lévitation des autres désactivée", Notify.NotificationType.Info);
            }
            if (GUILayout.Button("TP tous à moi", GUILayout.Height(24)))
            {
                GameObject lp = GameObject.Find("LocalGamePlayer");
                if (lp != null)
                {
                    Vector3 pos = lp.transform.position + new Vector3(0f, 0.5f, 2f);
                    foreach (PlayerNetwork pn in FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None))
                    {
                        if (pn != null && !pn.isLocalPlayer) Mods.MoveObject(pn.gameObject, pos);
                    }
                    Notify.Send("Joueurs téléportés", Notify.NotificationType.Success);
                }
                else { Notify.Send("Pas dans une partie !", Notify.NotificationType.Error); }
            }
            if (GUILayout.Button("Envoyer en l'air", GUILayout.Height(24)))
            {
                foreach (PlayerNetwork pn in FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None))
                {
                    if (pn != null && !pn.isLocalPlayer) Mods.PushPlayer(pn, new Vector3(0f, 500f, 0f));
                }
                Notify.Send("Joueurs propulsés", Notify.NotificationType.Success);
            }
            GUILayout.EndHorizontal();
        }

        public static int SetOptimalPrices()
        {
            GameObject gdm = GameObject.Find("GameDataManager");
            ProductListing pl = gdm != null ? gdm.GetComponent<ProductListing>() : null;
            if (pl == null || pl.productsData == null) return 0;
            int updated = 0;
            for (int i = 0; i < pl.productsData.Length; i++)
            {
                object pd = pl.productsData.GetValue(i);
                if (pd == null) continue;
                Type pdType = pd.GetType();
                FieldInfo fBase = pdType.GetField("basePricePerUnit", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                FieldInfo fTier = pdType.GetField("productTier", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (fBase == null || fTier == null) continue;
                float basePrice = (float)fBase.GetValue(pd);
                int tier = (int)fTier.GetValue(pd);
                float inflation = (pl.tierInflation != null && tier >= 0 && tier < pl.tierInflation.Length) ? pl.tierInflation[tier] : 1f;
                float best = Mathf.Round(basePrice * inflation * 1.85f * 100f) / 100f;
                if (best > 0f)
                {
                    pl.CmdUpdateProductPrice(i, best);
                    updated++;
                }
            }
            return updated;
        }

        public static void PayAllBillsAndLoan()
        {
            GameObject gdm = GameObject.Find("GameDataManager");
            DebtManager dm = gdm != null ? gdm.GetComponent<DebtManager>() : null;
            if (dm == null) return;
            MethodInfo clearLoan = typeof(DebtManager).GetMethod("CmdClearLoan", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (clearLoan != null) clearLoan.Invoke(dm, null);
            MethodInfo payInv = typeof(DebtManager).GetMethod("CmdPayInvoice", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (payInv != null && dm.currentInvoicesData != null)
            {
                for (int i = 0; i < dm.currentInvoicesData.Length; i++)
                {
                    if (!string.IsNullOrEmpty(dm.currentInvoicesData[i]))
                        payInv.Invoke(dm, new object[] { i });
                }
            }
        }

        public static int GatherBoxesToHost(GameObject targetPlayer = null)
        {
            GameObject lp = targetPlayer != null ? targetPlayer : GameObject.Find("LocalGamePlayer");
            if (lp == null) return 0;
            Vector3 origin = lp.transform.position + lp.transform.forward * 2.5f + Vector3.up * 0.5f;
            int count = 0;
            foreach (BoxData box in FindObjectsByType<BoxData>(FindObjectsSortMode.None))
            {
                if (box == null) continue;
                int row = count / 5;
                int col = count % 5;
                Vector3 pos = origin + lp.transform.right * (col * 0.8f - 1.6f) + lp.transform.forward * (row * 0.8f);
                Mods.MoveObject(box.gameObject, pos);
                count++;
            }
            return count;
        }

        public static void ClearAllTrash()
        {
            foreach (TrashSpawn ts in FindObjectsByType<TrashSpawn>(FindObjectsSortMode.None))
            {
                if (ts != null) ts.CmdClearTrash();
            }
        }

        public static void RecoverAllStolen()
        {
            foreach (StolenProductSpawn sp in FindObjectsByType<StolenProductSpawn>(FindObjectsSortMode.None))
            {
                if (sp != null) sp.CmdRecoverStolenProduct();
            }
        }

        public static void RepairAllCheckouts()
        {
            foreach (Data_Container dc in FindObjectsByType<Data_Container>(FindObjectsSortMode.None))
            {
                if (dc != null && dc.gameObject.name.ToLower().Contains("checkout"))
                {
                    dc.CmdFixBreakingEvent();
                }
            }
        }

        public static void ApplyEmployeeSpeed(float mult)
        {
            GameObject gdm = GameObject.Find("GameDataManager");
            NPC_Manager nm = gdm != null ? gdm.GetComponent<NPC_Manager>() : null;
            if (nm != null)
            {
                nm.extraEmployeeSpeedFactor = mult;
                nm.employeeItemPlaceWait = mult > 1.01f ? Mathf.Max(0.05f, 0.5f / mult) : 0.5f;
            }
            FieldInfo animField = typeof(NPC_Info).GetField("npcAnimator", BindingFlags.NonPublic | BindingFlags.Instance);
            foreach (NPC_Info npc in FindObjectsByType<NPC_Info>(FindObjectsSortMode.None))
            {
                if (npc == null || !npc.isEmployee) continue;
                UnityEngine.AI.NavMeshAgent agent = npc.GetComponent<UnityEngine.AI.NavMeshAgent>();
                if (agent != null)
                {
                    agent.speed = 3.5f * mult;
                    agent.acceleration = mult > 1.01f ? 12f * mult : 8f;
                }
                Animator anim = animField != null ? animField.GetValue(npc) as Animator : npc.GetComponentInChildren<Animator>();
                if (anim != null)
                {
                    anim.speed = mult > 1.01f ? Mathf.Min(mult, 4f) : 1f;
                }
                npc.productItemPlaceWait = mult > 1.01f ? Mathf.Max(0.05f, 0.5f / mult) : 0.5f;
            }
        }

        public static void ClearChatMessages()
        {
            foreach (TMPro.TMP_Text t in FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t != null && t.gameObject.name.Contains("UI_ChatPlayerMessage"))
                {
                    Destroy(t.gameObject);
                }
            }
        }

        public static void TrimChatMessages(int maxKeep = 10)
        {
            Transform chatParent = null;
            foreach (TMPro.TMP_Text t in FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t != null && t.gameObject.name.Contains("UI_ChatPlayerMessage"))
                {
                    chatParent = t.transform.parent;
                    break;
                }
            }
            if (chatParent != null && chatParent.childCount > maxKeep)
            {
                int toRemove = chatParent.childCount - maxKeep;
                for (int i = 0; i < toRemove; i++)
                {
                    Transform child = chatParent.GetChild(i);
                    if (child != null && child.gameObject.name.Contains("UI_ChatPlayerMessage"))
                    {
                        Destroy(child.gameObject);
                    }
                }
            }
        }

        public static int ResetSkillTree()
        {
            GameObject gdm = GameObject.Find("GameDataManager");
            GameData gd = gdm != null ? gdm.GetComponent<GameData>() : null;
            UpgradesManager um = gdm != null ? gdm.GetComponent<UpgradesManager>() : null;
            if (gd == null || um == null || um.extraUpgrades == null) return -1;

            bool[] resetArr = new bool[um.extraUpgrades.Length];
            um.NetworkextraUpgrades = resetArr;
            gd.extraCustomersPerk = 0;
            um.maxEmployees = 0;
            um.boxRecycleFactor = 1;
            um.softwareUpgradePerk = false;
            MethodInfo setPerks = typeof(UpgradesManager).GetMethod("GameStartSetPerks", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            if (setPerks != null)
            {
                object res = setPerks.Invoke(um, null);
                if (res is System.Collections.IEnumerator enumerator) um.StartCoroutine(enumerator);
            }
            if (um.UIPerksParent != null)
            {
                foreach (UnityEngine.UI.Button btn in um.UIPerksParent.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                {
                    btn.interactable = true;
                }
                foreach (PlayMakerFSM fsm in um.UIPerksParent.GetComponentsInChildren<PlayMakerFSM>(true))
                {
                    if (fsm.Fsm != null)
                    {
                        fsm.Fsm.RestartOnEnable = true;
                        fsm.enabled = false;
                        fsm.Fsm.Reinitialize();
                        fsm.enabled = true;
                    }
                }
            }
            gd.NetworkgameFranchisePoints = gd.gameFranchiseLevel;
            if (gd.UIFranchisePointsOBJ != null) gd.UIFranchisePointsOBJ.text = gd.gameFranchiseLevel.ToString();
            SaveBehaviour sb = FindAnyObjectByType<SaveBehaviour>();
            if (sb != null) sb.SavePersistentValues();
            MethodInfo autosave = typeof(GameData).GetMethod("Autosave", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            if (autosave != null)
            {
                object res = autosave.Invoke(gd, new object[] { false });
                if (res is System.Collections.IEnumerator autoEnum) gd.StartCoroutine(autoEnum);
            }
            Debug.Log("[DiaMod] ResetSkillTree executed. Level=" + gd.gameFranchiseLevel + ", len=" + resetArr.Length);
            return gd.gameFranchiseLevel;
        }

        void DisplayHomePage()
        {
            GUILayout.Label("<size=16><b><color=#00FFFF>Kurotsuki Studio — Supermarket Mod v" + PluginInfo.Version + "</color></b></size>");
            GUILayout.Label("<color=#AAAAAA>Auto-Update actif  |  Client & Hôte compatibles (sans perms requises)</color>");
            GUILayout.Space(6);

            // Live store summary
            GameObject gdm = GameObject.Find("GameDataManager");
            GameData gd = gdm != null ? gdm.GetComponent<GameData>() : null;
            if (gd != null)
            {
                int hh = Mathf.FloorToInt(gd.NetworktimeOfDay);
                int mm = Mathf.FloorToInt((gd.NetworktimeOfDay - hh) * 60f);
                GUILayout.Label(string.Format(
                    "<b><color=#FFD700>Magasin :</color></b>  Caisse: <b><color=#90EE90>{0:0.00}$</color></b>  |  Lvl: <b>{1}</b>  |  Pts: <b>{2}</b>  |  Heure: <b>{3:00}:{4:00}</b>  |  Mult: <b>{5:0.0}x</b>",
                    gd.gameFunds, gd.gameFranchiseLevel, gd.gameFranchisePoints, hh, mm, moneyMultiplier));
            }
            else
            {
                GUILayout.Label("<color=yellow>En attente d'une partie...</color>");
            }

            GUILayout.Label("<b><color=#00FFFF>IA Kurotsuki :</color></b> "
                + (menu.AIManager.aiEnabled ? "<color=green>ON</color> (" + menu.AIManager.currentStatus + ")" : "<color=red>OFF</color>")
                + "   |   <b>Auto-Caisse Instant :</b> " + (menu.AIManager.instantAllCheckouts ? "<color=green>ON</color>" : "<color=red>OFF</color>"));

            GUILayout.Space(8);
            GUILayout.Label("<b><color=#00FFFF>=== Actions Rapides ===</color></b>");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(menu.AIManager.aiEnabled ? "<color=green>ON</color>: Bot IA [F4]" : "<color=red>OFF</color>: Bot IA [F4]", GUILayout.Height(26)))
            {
                menu.AIManager.ToggleAI();
            }
            if (GUILayout.Button(menu.AIManager.instantAllCheckouts ? "<color=green>ON</color>: Auto-Caisse Instant" : "<color=red>OFF</color>: Auto-Caisse Instant", GUILayout.Height(26)))
            {
                menu.AIManager.instantAllCheckouts = !menu.AIManager.instantAllCheckouts;
                SaveSettings();
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(destroyMode ? "<color=#00FFFF>ON</color>: Mode Destroy [F5]" : "<color=red>OFF</color>: Mode Destroy [F5]", GUILayout.Height(26)))
            {
                ToggleDestroyMode();
            }
            if (GUILayout.Button(unlockSteamDLC ? "<color=green>ON</color>: Extension Steam (DLC)" : "<color=red>OFF</color>: Extension Steam (DLC)", GUILayout.Height(26)))
            {
                unlockSteamDLC = !unlockSteamDLC;
                if (unlockSteamDLC) ApplySteamDLCUnlock();
                SaveSettings();
                Notify.Send(unlockSteamDLC ? "Extension Steam (DLC) débloquée !" : "Extension Steam (DLC) désactivée", Notify.NotificationType.Success);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Prix Optimaux (1.85x)", GUILayout.Height(25)))
            {
                int n = SetOptimalPrices();
                Notify.Send("Prix optimisés sur " + n + " produits", Notify.NotificationType.Success);
            }
            if (GUILayout.Button("Payer Factures", GUILayout.Height(25)))
            {
                PayAllBillsAndLoan();
                Notify.Send("Factures & prêts soldés !", Notify.NotificationType.Success);
            }
            if (GUILayout.Button("<color=#00FFFF>Random Box</color>", GUILayout.Height(25)))
            {
                SpawnTrulyRandomBox();
            }
            if (GUILayout.Button("<color=#FFD700>+50 Jetons</color>", GUILayout.Height(25)))
            {
                GiveAllGachaponTokens(50);
            }
            if (GUILayout.Button("Reset Skills", GUILayout.Height(25)))
            {
                int lvl = ResetSkillTree();
                if (lvl >= 0) Notify.Send("Skills reset (" + lvl + " pts)", Notify.NotificationType.Success);
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label("<b><color=#00FFFF>=== Raccourcis & Tchat ===</color></b>");
            GUILayout.Label("<b>[F1]</b> Menu  |  <b>[F2]</b> Curseur  |  <b>[F3]</b> Fly  |  <b>[F4]</b> Bot IA  |  <b>[F5]</b> Mode Destroy  |  <b>[F6]</b> Reload");
            GUILayout.Label("<color=#90EE90>Tchat :</color> Tape <b>!help</b> pour la liste complète (<b>!ai</b>, <b>!autocaisse</b>, <b>!destroy</b>, <b>!dlc</b>, <b>!rdmbox</b>, <b>!money</b>, <b>!tp</b>...)");
        }
        
        void DisplayMarketMods()
        {
            if (GUILayout.Button("Open Market", GUILayout.Height(25)))
            {
                GameObject gameDataManager = GameObject.Find("GameDataManager");

                GameData gameData = gameDataManager.GetComponent<GameData>();

                if (!gameData.isSupermarketOpen)
                {
                    gameData.CmdOpenSupermarket();
                
                    Notify.Send("Opened Supermarket", Notify.NotificationType.Success);
                }
                else
                {
                    Notify.Send("Supermarket has already been opened", Notify.NotificationType.Error);
                }
            }

            if (GUILayout.Button("Close Market", GUILayout.Height(25)))
            {
                GameObject gameDataManager = GameObject.Find("GameDataManager");

                GameData gameData = gameDataManager.GetComponent<GameData>();
                
                if (gameData.NetworktimeOfDay >= 23f)
                {
                    gameData.CmdEndDayFromButton();
                    Notify.Send("Closed the Supermarket", Notify.NotificationType.Success);
                }
                else
                {
                    Notify.Send("Not time to close yet", Notify.NotificationType.Error);
                }
            }

            if (GUILayout.Button("Free Expansion (NW)", GUILayout.Height(25)))
            {
                GameObject gameDataManager = GameObject.Find("GameDataManager");

                UpgradesManager upgradesManager = gameDataManager.GetComponent<UpgradesManager>();
                
                for (int i = 0; i < 250; i++)
                {
                    upgradesManager.CmdAddStorage(i);
                }
            }

            if (GUILayout.Button("Free Storage (NW)", GUILayout.Height(25)))
            {
                GameObject gameDataManager = GameObject.Find("GameDataManager");

                UpgradesManager upgradesManager = gameDataManager.GetComponent<UpgradesManager>();

                for (int i = 0; i < 250; i++)
                {
                    upgradesManager.CmdAddStorage(i);
                }
            }

            string waterBoxSpammerText;

            if (waterBoxSpammer)
            {
                waterBoxSpammerText = "<color=green>ON</color>: Lots of Water";
            }
            else
            {
                waterBoxSpammerText = "<color=red>OFF</color>: Lots of Water";
            }

            if (GUILayout.Button(waterBoxSpammerText, GUILayout.Height(25)))
            {
                if (waterBoxSpammer)
                {
                    waterBoxSpammer = false;
                    Notify.Send("Water Box Spammer Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    waterBoxSpammer = true;
                    Notify.Send("Water Box Spammer Enabled", Notify.NotificationType.Success);
                }
            }

            string everyBoxSpamText;

            if (everyBoxSpam)
            {
                everyBoxSpamText = "<color=green>ON</color>: Lots of Everything (Crash)";
            }
            else
            {
                everyBoxSpamText = "<color=red>OFF</color>: Lots of Everything (Crash)";
            }

            if (GUILayout.Button(everyBoxSpamText, GUILayout.Height(25)))
            {
                if (everyBoxSpam)
                {
                    everyBoxSpam = false;
                    Notify.Send("Lots of Everything Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    everyBoxSpam = true;
                    Notify.Send("Lots of Everything Enabled", Notify.NotificationType.Success);
                    if (!antiCrash)
                    {
                        antiCrash = true;
                        Notify.Send("Anti Crash Enabled", Notify.NotificationType.Success);
                    }
                }
            }
        }

        void DisplayPlayerMods()
        {
            GUILayout.Label("<b><color=#00FFFF>=== Cosmétiques DLC (Visible par tous) ===</color></b>");
            GameObject lpCos = GameObject.Find("LocalGamePlayer");
            PlayerNetwork pnCos = lpCos != null ? lpCos.GetComponent<PlayerNetwork>() : null;
            if (pnCos != null)
            {
                int maxChars = pnCos.playerCharacter != null && pnCos.playerCharacter.Length > 0 ? pnCos.playerCharacter.Length : 12;
                int maxHats = pnCos.hatsArray != null && pnCos.hatsArray.Length > 0 ? pnCos.hatsArray.Length : 20;

                GUILayout.BeginHorizontal();
                GUILayout.Label("Skin #" + pnCos.characterID, GUILayout.Width(85));
                if (GUILayout.Button("<", GUILayout.Width(32), GUILayout.Height(22)))
                    pnCos.CmdChangeCharacter((pnCos.characterID - 1 + maxChars) % maxChars);
                if (GUILayout.Button(">", GUILayout.Width(32), GUILayout.Height(22)))
                    pnCos.CmdChangeCharacter((pnCos.characterID + 1) % maxChars);

                GUILayout.Space(12);
                GUILayout.Label("Chapeau #" + pnCos.hatID, GUILayout.Width(95));
                if (GUILayout.Button("<", GUILayout.Width(32), GUILayout.Height(22)))
                    pnCos.CmdChangeHat((pnCos.hatID - 1 + maxHats) % maxHats);
                if (GUILayout.Button(">", GUILayout.Width(32), GUILayout.Height(22)))
                    pnCos.CmdChangeHat((pnCos.hatID + 1) % maxHats);
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUILayout.Label("Danses :", GUILayout.Width(65));
                for (int d = 0; d < 6; d++)
                {
                    if (GUILayout.Button("D" + (d + 1), GUILayout.Height(22)))
                        pnCos.CmdPlayAnimation(d);
                }
                GUILayout.EndHorizontal();

                GUILayout.Space(4);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("<color=#90EE90>Débloquer Toutes Perms (Roue/Outils)</color>", GUILayout.Height(24)))
                {
                    PlayerPermissions pp = lpCos.GetComponent<PlayerPermissions>();
                    if (pp != null)
                    {
                        var bf = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                        foreach (string fn in new string[] { "hasGP", "hasMP", "hasCP", "hasRP", "hasSP", "hasTP" })
                        {
                            var f = typeof(PlayerPermissions).GetField(fn, bf);
                            if (f != null) f.SetValue(pp, true);
                        }
                        Notify.Send("Toutes tes permissions locales débloquées !", Notify.NotificationType.Success);
                    }
                }
                GUILayout.EndHorizontal();

                if (pnCos.equippedPrefabs != null && pnCos.equippedPrefabs.Length > 0)
                {
                    GUILayout.Label("<b><color=#00FFFF>Équiper Outil (Rouleau Peinture, Construction, Masse...):</color></b>");
                    GUILayout.BeginHorizontal();
                    for (int t = 0; t < pnCos.equippedPrefabs.Length; t++)
                    {
                        if (t > 0 && t % 4 == 0)
                        {
                            GUILayout.EndHorizontal();
                            GUILayout.BeginHorizontal();
                        }
                        string tName = pnCos.equippedPrefabs[t] != null ? pnCos.equippedPrefabs[t].name : ("Outil " + t);
                        if (tName.Length > 14) tName = tName.Substring(0, 14);
                        string lbl = (pnCos.equippedItem == t) ? "<color=#00FFFF>[" + tName + "]</color>" : tName;
                        if (GUILayout.Button(lbl, GUILayout.Height(22)))
                        {
                            pnCos.CmdChangeEquippedItem(t);
                        }
                    }
                    GUILayout.EndHorizontal();
                }
            }
            else
            {
                GUILayout.Label("<color=yellow>Rejoins une partie pour changer skin/chapeau/danse.</color>");
            }
            GUILayout.Space(6);

            string speedBoostText;

            if (speedBoost)
            {
                speedBoostText = "<color=green>ON</color>: Speedboost";
            }
            else
            {
                speedBoostText = "<color=red>OFF</color>: Speedboost";
            }

            if (GUILayout.Button(speedBoostText, GUILayout.Height(25)))
            {
                if (speedBoost)
                {
                    speedBoost = false;
                    Notify.Send("Speedboost Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    speedBoost = true;
                    Notify.Send("Speedboost Enabled", Notify.NotificationType.Success);
                }
            }

            string airJumpText;

            if (airJump)
            {
                airJumpText = "<color=green>ON</color>: Air Jump";
            }
            else
            {
                airJumpText = "<color=red>OFF</color>: Air Jump";
            }

            if (GUILayout.Button(airJumpText, GUILayout.Height(25)))
            {
                if (airJump)
                {
                    airJump = false;
                    Notify.Send("Air Jump Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    airJump = true;
                    Notify.Send("Air Jump Enabled", Notify.NotificationType.Success);
                }
            }

            string jumpBoostText;

            if (jumpBoost)
            {
                jumpBoostText = "<color=green>ON</color>: Jump Boost";
            }
            else
            {
                jumpBoostText = "<color=red>OFF</color>: Jump Boost";
            }

            if (GUILayout.Button(jumpBoostText, GUILayout.Height(25)))
            {
                if (jumpBoost)
                {
                    jumpBoost = false;
                    Notify.Send("Jump Boost Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    jumpBoost = true;
                    Notify.Send("Jump Boost Enabled");
                }
            }

            string noJumpDelayText;

            if (noJumpDelay)
            {
                noJumpDelayText = "<color=green>ON</color>: No Jump Delay";
            }
            else
            {
                noJumpDelayText = "<color=red>OFF</color>: No Jump Delay";
            }

            if (GUILayout.Button(noJumpDelayText, GUILayout.Height(25)))
            {
                if (noJumpDelay)
                {
                    noJumpDelay = false;
                    Notify.Send("No Jump Delay Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    noJumpDelay = true;
                    Notify.Send("No Jump Delay Enabled");
                }
            }
            fov = GUILayout.HorizontalSlider(fov, 10, 120);
            if (GUILayout.Button("FOV "+Mathf.Round(fov), GUILayout.Height(25)))
            {
                foreach (AuxiliarChangeFOV fover in FindObjectsByType<AuxiliarChangeFOV>(FindObjectsSortMode.None))
                {
                    fover.SetFOV(Mathf.Round(fov));
                }
                Notify.Send("FOV Set to "+Mathf.Round(fov), Notify.NotificationType.Success);
            }
        }

        void DisplayStatsMods()
        {
            string moneyAddStringDisplay = "";

            moneyAddString = GUILayout.TextField(moneyAddString, GUILayout.Height(25));

            try
            {
                moneyAdd = float.Parse(moneyAddString);
                if (moneyAdd >= 0)
                {
                    moneyAddStringDisplay = "+" + moneyAdd + "$";
                }
                else
                {
                    moneyAddStringDisplay = moneyAdd + "$";
                }
            }
            catch (Exception)
            {
                moneyAddStringDisplay = "+10000";
                moneyAdd = 10000f;
            }

            if (GUILayout.Button(moneyAddStringDisplay, GUILayout.Height(25)))
            {
                GameObject gameDataManager = GameObject.Find("GameDataManager");

                GameData gameData = gameDataManager.GetComponent<GameData>();

                gameData.CmdAlterFundsWithoutExperience(moneyAdd);
                if (moneyAdd > 0)
                {
                    Notify.Send("Giving "+moneyAdd+"$", Notify.NotificationType.Success);
                }
                else
                {
                    Notify.Send("Removing "+-1*moneyAdd+"$", Notify.NotificationType.Success);
                }
                
            }

            string moneySpamText;

            if (moneySpam)
            {
                moneySpamText = "<color=green>ON</color>: " + moneyAddStringDisplay + "$";
            }
            else
            {
                moneySpamText = "<color=red>OFF</color>: " + moneyAddStringDisplay + "$";
            }

            if (GUILayout.Button(moneySpamText, GUILayout.Height(25)))
            {
                if (moneySpam)
                {
                    moneySpam = false;
                    Notify.Send("Money Spam Disabled");
                }
                else
                {
                    moneySpam = true;
                    if (moneyAdd > 0)
                    {
                        Notify.Send("Spam giving "+moneyAdd+"$", Notify.NotificationType.Success);
                    }
                    else
                    {
                        Notify.Send("Spam removing "+-1*moneyAdd+"$", Notify.NotificationType.Success);
                    }
                }
            }

            try
            {
                pointsAdd = int.Parse(moneyAddString);
                if (pointsAdd >= 0)
                {
                    moneyAddStringDisplay = "+" + pointsAdd;
                }
                else
                {
                    moneyAddStringDisplay = pointsAdd + "";
                }
            }
            catch (Exception)
            {
                moneyAddStringDisplay = "+10";
                pointsAdd = 10;
            }

            if (GUILayout.Button(moneyAddStringDisplay + " Points", GUILayout.Height(25)))
            {
                GameObject gameDataManager = GameObject.Find("GameDataManager");

                UpgradesManager upgradesManager = gameDataManager.GetComponent<UpgradesManager>();

                upgradesManager.CmdAcquirePerk(0, -pointsAdd);
                
                Notify.Send("Giving "+Math.Abs(pointsAdd)+" points", Notify.NotificationType.Success);
            }

        }

        void DisplayMapMods()
        {
            if (GUILayout.Button("Disable Barrier", GUILayout.Height(25)))
            {
                GameObject worldBarriers = GameObject.Find("Level_Exterior/Colliders");

                if (worldBarriers != null && worldBarriers.activeSelf)
                {
                    worldBarriers.SetActive(false);
                    Notify.Send("World Borders Disabled", Notify.NotificationType.Success);
                }
                else if (worldBarriers == null)
                {
                    Notify.Send("World Borders Don't Exist", Notify.NotificationType.Error);
                }
                else if (!worldBarriers.activeSelf)
                {
                    Notify.Send("World Borders already got disabled", Notify.NotificationType.Error);
                }
                
            }

            if (GUILayout.Button("Become Cool", GUILayout.Height(25)))
            {
                GameObject worldBarriers = GameObject.Find("TheCoolRoom/AddonCollider");

                GameObject posesAndDancesText =
                    GameObject.Find("TheCoolRoom/Canvas_Skins/Container/PosesAndDancesText");

                GameObject characterNumber = GameObject.Find("TheCoolRoom/Canvas_Skins/Container/CharacterNumber");

                GameObject hatNumber = GameObject.Find("TheCoolRoom/Canvas_Skins/Container/HatNumber");

                GameObject poses = GameObject.Find("TheCoolRoom/Canvas_Skins/Container/Poses");

                GameObject tvController = GameObject.Find("TheCoolRoom/Canvas_TVsHook/Container/");

                if (posesAndDancesText != null && !posesAndDancesText.activeSelf)
                {
                    posesAndDancesText.SetActive(true);
                }

                if (characterNumber != null && !characterNumber.activeSelf)
                {
                    characterNumber.SetActive(true);
                }

                if (hatNumber != null && !hatNumber.activeSelf)
                {
                    hatNumber.SetActive(true);
                }

                if (poses != null && !poses.activeSelf)
                {
                    poses.SetActive(true);
                }

                if (tvController != null && !tvController.activeSelf)
                {
                    tvController.SetActive(true);
                }

                worldBarriers.SetActive(false);
                
                Builder_Main builderMain = GameObject.Find("GameCanvas").GetComponent<Builder_Main>();
                
                builderMain.playerIsCool = true;
                
                Traverse.Create(builderMain).Field("isCool").SetValue(true);
                Traverse.Create(builderMain).Field("canPlace").SetValue(true);
                
                builderMain.ActivateUIInfo(true);
                
                Notify.Send("You are now cool", Notify.NotificationType.Success);
            } 

            if (GUILayout.Button("No Jail", GUILayout.Height(25)))
            {
                GameObject worldBarriers = GameObject.Find("TheCoolRoom/Jail");

                if (worldBarriers != null && worldBarriers.activeSelf)
                {
                    worldBarriers.SetActive(false);
                    Notify.Send("Jail Disabled", Notify.NotificationType.Success);
                }
                else if (worldBarriers == null)
                {
                    Notify.Send("The Jail Doesn't Exist", Notify.NotificationType.Error);
                }
                else if (!worldBarriers.activeSelf)
                {
                    Notify.Send("The Jail already got disabled", Notify.NotificationType.Error);
                }
            }
            
        }

        void DisplayServerMods()
        {
            productIDString = GUILayout.TextField(productIDString, GUILayout.Height(25));

            try
            {
                productID = int.Parse(productIDString);
            }
            catch (Exception)
            {
                
            }
            
            if (GUILayout.Button("Spawn by ID", GUILayout.Height(25)))
            {
                GameObject gameDataManager = GameObject.Find("GameDataManager");

                ManagerBlackboard managerBlackboard = gameDataManager.GetComponent<ManagerBlackboard>();

                /*
                managerBlackboard.AddShoppingListProduct(1, 0.0000000000000000000001f);
                managerBlackboard.BuyCargo();
                */

                GameObject playerObject = GameObject.Find("LocalGamePlayer");

                Vector3 playerPosition = playerObject.transform.position;

                Vector3 spawnPosition = new Vector3(playerPosition.x + 2f, playerPosition.y, playerPosition.z);

                managerBlackboard.CmdSpawnBoxFromPlayer(spawnPosition, productID, 999999999, 1f);
                
                Notify.Send("Spawned box with id "+productID, Notify.NotificationType.Success);
            }
            string idBasedBoxSpamText;

            if (idBasedBoxSpam)
            {
                idBasedBoxSpamText = "<color=green>ON</color>: Spawn by ID Spam";
            }
            else
            {
                idBasedBoxSpamText = "<color=red>OFF</color>: Spawn by ID Spam";
            }

            if (GUILayout.Button(idBasedBoxSpamText, GUILayout.Height(25)))
            {
                if (idBasedBoxSpam)
                {
                    idBasedBoxSpam = false;
                    Notify.Send("ID Box Spammer Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    idBasedBoxSpam = true;
                    Notify.Send("ID Box Spammer Enabled", Notify.NotificationType.Success);
                }
            }
            
            string idBasedBoxSpamEverywhereText;

            if (idBasedBoxSpamEverywhere)
            {
                idBasedBoxSpamEverywhereText = "<color=green>ON</color>: Spawn by ID Spam Everywhere";
            }
            else
            {
                idBasedBoxSpamEverywhereText = "<color=red>OFF</color>: Spawn by ID Spam Everywhere";
            }

            if (GUILayout.Button(idBasedBoxSpamEverywhereText, GUILayout.Height(25)))
            {
                if (idBasedBoxSpamEverywhere)
                {
                    idBasedBoxSpamEverywhere = false;
                    Notify.Send("ID Box Everywhere Spammer Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    idBasedBoxSpamEverywhere = true;
                    Notify.Send("ID Box Everywhere Spammer Enabled", Notify.NotificationType.Success);
                }
            }
            
            if (GUILayout.Button("Add Random Perks", GUILayout.Height(25)))
            {
                GameObject gameDataManager = GameObject.Find("GameDataManager");
                
                UpgradesManager upgradesManager = gameDataManager.GetComponent<UpgradesManager>();

                int i = 0;
                foreach (bool boolCool in upgradesManager.extraUpgrades)
                {
                    upgradesManager.CmdAcquirePerk(i, 0);
                    i += 1;
                    upgradesManager.extraUpgrades[i] = false;
                }
                Notify.Send("Added Random Perks", Notify.NotificationType.Success);
            }

            string perkSpamText;

            if (perkSpam)
            {
                perkSpamText = "<color=green>ON</color>: Perk Spam";
            }
            else
            {
                perkSpamText = "<color=red>OFF</color>: Perk Spam";
            }

            if (GUILayout.Button(perkSpamText, GUILayout.Height(25)))
            {
                if (perkSpam)
                {
                    perkSpam = false;
                    Notify.Send("Perk Spam Enabled", Notify.NotificationType.Success);
                }
                else
                {
                    perkSpam = true;
                    Notify.Send("Perk Spam Disabled", Notify.NotificationType.Success);
                }
            }

            if (GUILayout.Button("Add Employee", GUILayout.Height(25)))
            {
                GameObject gameDataManager = GameObject.Find("GameDataManager");

                GameObject npcManager = GameObject.Find("NPC_Manager");

                UpgradesManager upgradesManager = gameDataManager.GetComponent<UpgradesManager>();

                ManagerBlackboard managerBlackboard = gameDataManager.GetComponent<ManagerBlackboard>();

                GameData gameData = gameDataManager.GetComponent<GameData>();

                NPC_Manager npcManagerClass = npcManager.GetComponent<NPC_Manager>();

                EmployeesDataGeneration employeesData = npcManager.GetComponent<EmployeesDataGeneration>();

                Random rnd = new Random();

                upgradesManager.CmdAcquirePerk(1, 0);

                upgradesManager.extraUpgrades[1] = false;

                gameData.employeesCost = 0;

                //employeesData.HireEmployee(rnd.Next(0,upgradesManager.maxEmployees), RandomString(rnd.Next(5,20)));
                
                Notify.Send("Added an Employee", Notify.NotificationType.Success);
            }

            string employeeSpamText;

            if (employeeSpam)
            {
                employeeSpamText = "<color=green>ON</color>: Employee Spam";
            }
            else
            {
                employeeSpamText = "<color=red>OFF</color>: Employee Spam";
            }

            if (GUILayout.Button(employeeSpamText, GUILayout.Height(25)))
            {
                if (employeeSpam)
                {
                    employeeSpam = false;
                    Notify.Send("Employee Spam Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    employeeSpam = true;
                    Notify.Send("Employee Spam Enabled", Notify.NotificationType.Success);
                }
            }

            if (GUILayout.Button("Push Others", GUILayout.Height(25)))
            {
                PlayerNetwork[] allPlayers = FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None);

                foreach (PlayerNetwork player in allPlayers)
                {
                    if (!player.isLocalPlayer)
                    {
                        Vector3 pushDirection = new Vector3(100, 100, 100);

                        Mods.PushPlayer(player, pushDirection);
                    }
                }
                Notify.Send("Pushed Other Players", Notify.NotificationType.Success);
            }

            string spamPushOthersText;

            if (spamPushOthers)
            {
                spamPushOthersText = "<color=green>ON</color>: Spam Push Others";
            }
            else
            {
                spamPushOthersText = "<color=red>OFF</color>: Spam Push Others";
            }

            if (GUILayout.Button(spamPushOthersText, GUILayout.Height(25)))
            {
                if (spamPushOthers)
                {
                    spamPushOthers = false;
                    Notify.Send("Push Spam Others Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    spamPushOthers = true;
                    Notify.Send("Push Spam Others Enabled", Notify.NotificationType.Success);
                }
            }

            if (GUILayout.Button("Push Everyone", GUILayout.Height(25)))
            {
                // Find all objects with the PlayerNetwork component
                PlayerNetwork[] allPlayers = FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None);

                foreach (PlayerNetwork player in allPlayers)
                {
                    Vector3 pushDirection = new Vector3(100, 100, 100);

                    Mods.PushPlayer(player, pushDirection);
                }
                Notify.Send("Push Everyone", Notify.NotificationType.Success);
            }

            string spamPushText;

            if (spamPush)
            {
                spamPushText = "<color=green>ON</color>: Spam Push";
            }
            else
            {
                spamPushText = "<color=red>OFF</color>: Spam Push";
            }

            if (GUILayout.Button(spamPushText, GUILayout.Height(25)))
            {
                if (spamPush)
                {
                    spamPush = false;
                    Notify.Send("Push Spam Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    spamPush = true;
                    Notify.Send("Push Spam Enabled", Notify.NotificationType.Success);
                }
            }

            messageString = GUILayout.TextField(messageString, GUILayout.Height(25));

            string messageStringText;

            if (messageSpam)
            {
                messageStringText = "<color=green>ON</color>: Message Spammer";
            }
            else
            {
                messageStringText = "<color=red>OFF</color>: Message Spammer";
            }

            if (GUILayout.Button(messageStringText, GUILayout.Height(25)))
            {
                if (messageSpam)
                {
                    messageSpam = false;
                    Notify.Send("Message Spammer Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    messageSpam = true;
                    Notify.Send("Message Spammer Enabled", Notify.NotificationType.Success);
                }
            }

            string messageCrasherText;

            if (messageCrasher)
            {
                messageCrasherText = "<color=green>ON</color>: Message Crasher";
            }
            else
            {
                messageCrasherText = "<color=red>OFF</color>: Message Crasher";
            }

            if (GUILayout.Button(messageCrasherText, GUILayout.Height(25)))
            {
                if (messageCrasher)
                {
                    messageCrasher = false;
                    Notify.Send("Message Crasher Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    messageCrasher = true;
                    Notify.Send("Message Crasher Enabled", Notify.NotificationType.Success);
                    if (!antiCrash)
                    {
                        antiCrash = true;
                        Notify.Send("Anti Crash Enabled", Notify.NotificationType.Success);
                    }
                }
            }

            if (GUILayout.Button("Bright Sign", GUILayout.Height(25)))
            {
                GameObject gameDataObject = GameObject.Find("GameDataManager");

                NetworkSpawner networkSpawner = gameDataObject.GetComponent<NetworkSpawner>();

                Color brightColor = new Color(255, 255, 255, 255);

                Color test;

                if (networkSpawner.SuperMarketColor != brightColor)
                {
                    lastColor = networkSpawner.SuperMarketColor;
                    test = new Color(255, 255, 255, 255);
                    Notify.Send("Here comes the sun", Notify.NotificationType.Success);
                }
                else
                {
                    test = lastColor;
                    Notify.Send("nvm it's gone now", Notify.NotificationType.Success);
                }

                networkSpawner.CmdSetSupermarketColor(test);
                
            }

            newSuperMarketName = GUILayout.TextField(newSuperMarketName, GUILayout.Height(25));
            if (GUILayout.Button("Change Supermarket Name", GUILayout.Height(25)))
            {
                GameObject gameDataObject = GameObject.Find("GameDataManager");

                NetworkSpawner networkSpawner = gameDataObject.GetComponent<NetworkSpawner>();

                networkSpawner.CmdSetSupermarketText(newSuperMarketName);
                Notify.Send("Supermarket name is now "+newSuperMarketName, Notify.NotificationType.Success);
            }

            if (GUILayout.Button("Max Boxes", GUILayout.Height(25)))
            {
                BoxData[] allBoxes = FindObjectsByType<BoxData>(FindObjectsSortMode.None);

                foreach (BoxData box in allBoxes)
                {
                    box.numberOfProducts = 999999999;

                    Type type = typeof(BoxData);
                    
                    MethodInfo privateMethod =
                        type.GetMethod("SetBoxData", BindingFlags.NonPublic | BindingFlags.Instance);

                    ParameterInfo[] parameters = privateMethod.GetParameters();

                    try
                    {
                        privateMethod.Invoke(box, null);
                        Notify.Send("Set all boxes to 999999999", Notify.NotificationType.Success);
                    }
                    catch (Exception)
                    {
                        Notify.Send("Failed to set the boxes to 999999999", Notify.NotificationType.Error);   
                    }
                    
                }
            }

            if (GUILayout.Button("Water Infection", GUILayout.Height(25)))
            {
                BoxData[] allBoxes = FindObjectsByType<BoxData>(FindObjectsSortMode.None);

                foreach (BoxData box in allBoxes)
                {
                    box.numberOfProducts = 999999999;
                    box.productID = 1;

                    Type type = typeof(BoxData);
                    
                    MethodInfo privateMethod =
                        type.GetMethod("SetBoxData", BindingFlags.NonPublic | BindingFlags.Instance);
                    
                    try
                    {
                        privateMethod.Invoke(box, null);
                        Notify.Send("Set all boxes to water", Notify.NotificationType.Success);
                    }
                    catch (Exception)
                    {
                        Notify.Send("Failed to set the boxes to water", Notify.NotificationType.Error);   
                    }

                }
            }

            if (GUILayout.Button("No Product", GUILayout.Height(25)))
            {
                BoxData[] allBoxes = FindObjectsByType<BoxData>(FindObjectsSortMode.None);

                foreach (BoxData box in allBoxes)
                {
                    box.numberOfProducts = 0;

                    Type type = typeof(BoxData);
                    
                    MethodInfo privateMethod =
                        type.GetMethod("SetBoxData", BindingFlags.NonPublic | BindingFlags.Instance);
                    
                    try
                    {
                        privateMethod.Invoke(box, null);
                        Notify.Send("Set all boxes to 0", Notify.NotificationType.Success);
                    }
                    catch (Exception)
                    {
                        Notify.Send("Failed to set the boxes to 0", Notify.NotificationType.Error);   
                    }

                }
            }

            string disableMovementText;

            if (disableMovement)
            {
                disableMovementText = "<color=green>ON</color>: Disable Movement";
            }
            else
            {
                disableMovementText = "<color=red>OFF</color>: Disable Movement";
            }

            if (GUILayout.Button(disableMovementText, GUILayout.Height(25)))
            {
                if (disableMovement)
                {
                    disableMovement = false;
                    
                    Notify.Send("Disable Movement Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    disableMovement = true;
                    Notify.Send("Disable Movement Enabled", Notify.NotificationType.Success);
                }
            }

            
            string disableOthersMovementText;

            if (disableOthersMovement)
            {
                disableOthersMovementText = "<color=green>ON</color>: Disable Others Movement";
            }
            else
            {
                disableOthersMovementText = "<color=red>OFF</color>: Disable Others Movement";
            }

            if (GUILayout.Button(disableOthersMovementText, GUILayout.Height(25)))
            {
                if (disableOthersMovement)
                {
                    disableOthersMovement = false;
                    Notify.Send("Disable Others Movement Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    disableOthersMovement = true;
                    Notify.Send("Disable Others Movement Enabled", Notify.NotificationType.Success);
                }
            }

            string randomBoxSpamText;

            if (randomBoxSpam)
            {
                randomBoxSpamText = "<color=green>ON</color>: Water Everywhere";
            }
            else
            {
                randomBoxSpamText = "<color=red>OFF</color>: Water Everywhere";
            }

            if (GUILayout.Button(randomBoxSpamText, GUILayout.Height(25)))
            {
                if (randomBoxSpam)
                {
                    randomBoxSpam = false;
                    Notify.Send("Water Everywhere Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    randomBoxSpam = true;
                    Notify.Send("Water Everywhere Enabled", Notify.NotificationType.Success);
                }
            }

            string instantCrasherText;

            if (instantCrasher)
            {
                instantCrasherText = "<color=green>ON</color>: Instant Crasher";
            }
            else
            {
                instantCrasherText = "<color=red>OFF</color>: Instant Crasher";
            }

            if (GUILayout.Button(instantCrasherText, GUILayout.Height(25)))
            {
                if (instantCrasher)
                {
                    instantCrasher = false;
                    Notify.Send("Instant Crasher Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    instantCrasher = true;
                    Notify.Send("Instant Crasher Enabled", Notify.NotificationType.Success);
                    if (!antiCrash)
                    {
                        antiCrash = true;
                        Notify.Send("Anti Crash Enabled", Notify.NotificationType.Success);
                    }
                }
            }

            string boxLaggerText;

            if (boxLagger)
            {
                boxLaggerText = "<color=green>ON</color>: Box Crasher";
            }
            else
            {
                boxLaggerText = "<color=red>OFF</color>: Box Crasher";
            }

            if (GUILayout.Button(boxLaggerText, GUILayout.Height(25)))
            {
                if (boxLagger)
                {
                    boxLagger = false;
                    Notify.Send("Box Crasher Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    boxLagger = true;
                    Notify.Send("Box Crasher Enabled", Notify.NotificationType.Success);
                    if (!antiCrash)
                    {
                        antiCrash = true;
                        Notify.Send("Anti Crash Enabled", Notify.NotificationType.Success);
                    }
                }
            }

            if (GUILayout.Button("Bring All Players", GUILayout.Height(25)))
            {
                GameObject localPlayer = GameObject.Find("LocalGamePlayer");

                Vector3 SpawnPosition = new Vector3(localPlayer.transform.position.x, localPlayer.transform.position.y,
                    localPlayer.transform.position.z + 2);

                PlayerNetwork[] playerNetworks = FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None);

                foreach (PlayerNetwork playerNetwork in playerNetworks)
                {
                    if (!playerNetwork.isLocalPlayer)
                    {
                        Mods.MoveObject(playerNetwork.gameObject, SpawnPosition);
                    }
                }
                Notify.Send("Brought all player", Notify.NotificationType.Success);
            }
            
            if (GUILayout.Button("Break + Freeze All Cameras", GUILayout.Height(25)))
            {
                Vector3 SpawnPosition = new Vector3(10000000000000000, 10000000000000000, 10000000000000000);      
                            
                
                foreach (PlayerNetwork playerNetwork in FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None))
                {
                    if (!playerNetwork.isLocalPlayer)
                    {
                        Mods.MoveObject(playerNetwork.gameObject, SpawnPosition);
                    }
                }

                Notify.Send("Broke and froze everyone's camera", Notify.NotificationType.Success);
            }
            
            if (GUILayout.Button("Break All Cameras", GUILayout.Height(25)))
            {
                Vector3 SpawnPosition = new Vector3(100000000000, 100000000000, 100000000000);      
                            
                
                foreach (PlayerNetwork playerNetwork in FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None))
                {
                    if (!playerNetwork.isLocalPlayer)
                    {
                        Mods.MoveObject(playerNetwork.gameObject, SpawnPosition);
                    }
                }

                Notify.Send("Broke everyone's camera", Notify.NotificationType.Success);
            }

            if (GUILayout.Button("Fix All Cameras (Not for normal freezer)", GUILayout.Height(25)))
            {
                foreach (PlayerNetwork playerNetwork in FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None))
                {
                    Vector3 SpawnPosition = new Vector3(0, 0, 0);

                    GameObject playerObject = playerNetwork.gameObject;
                    
                    if (float.IsNaN(playerObject.transform.position.x) ||
                        float.IsNaN(playerObject.transform.position.y) ||
                        float.IsNaN(playerObject.transform.position.z))
                    {
                        
                    }
                    else
                    {
                        Mods.MoveObject(playerObject, SpawnPosition);
                    }
                }
                
                Notify.Send("Fixed everyone's cameras", Notify.NotificationType.Success);
                
            }
            
            if (GUILayout.Button("Bring All Players Out of Map", GUILayout.Height(25)))
            {
                Vector3 SpawnPosition = new Vector3(33, 0,
                    135);

                PlayerNetwork[] playerNetworks = FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None);

                foreach (PlayerNetwork playerNetwork in playerNetworks)
                {
                    Mods.MoveObject(playerNetwork.gameObject, SpawnPosition);
                }
                Notify.Send("Brought all player out of the map", Notify.NotificationType.Success);
            }

            if (GUILayout.Button("Bring All Boxes", GUILayout.Height(25)))
            {
                GameObject localPlayer = GameObject.Find("LocalGamePlayer");

                Vector3 SpawnPosition = new Vector3(localPlayer.transform.position.x, localPlayer.transform.position.y,
                    localPlayer.transform.position.z + 2);

                BoxData[] allBoxes = FindObjectsByType<BoxData>(FindObjectsSortMode.None);

                foreach (BoxData box in allBoxes)
                {
                    Mods.MoveObject(box.gameObject, SpawnPosition);
                }
                Notify.Send("Brought all boxes", Notify.NotificationType.Success);
            }

            if (GUILayout.Button("Screen Freezer", GUILayout.Height(25)))
            {
                Vector3 SpawnPosition = new Vector3(float.NaN, float.NaN, float.NaN);

                PlayerNetwork[] playerNetworks = FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None);

                foreach (PlayerNetwork playerNetwork in playerNetworks)
                {
                    if (!playerNetwork.isLocalPlayer)
                    {
                        Mods.MoveObject(playerNetwork.gameObject, SpawnPosition);
                    }
                }
                Notify.Send("Froze everyone's screens", Notify.NotificationType.Success);
            }

            if (GUILayout.Button("Boxes To Nothing", GUILayout.Height(25)))
            {
                Vector3 SpawnPosition = new Vector3(float.NaN, float.NaN, float.NaN);

                BoxData[] boxes = FindObjectsByType<BoxData>(FindObjectsSortMode.None);

                foreach (BoxData box in boxes)
                {
                    Mods.MoveObject(box.gameObject, SpawnPosition);
                }
                Notify.Send("Brought all boxes to nothing", Notify.NotificationType.Success);
            }

            string classicBoxSpamText;

            if (classicBoxSpam)
            {
                classicBoxSpamText = "<color=green>ON</color>: Classic Box Spam";
            }
            else
            {
                classicBoxSpamText = "<color=red>OFF</color>: Classic Box Spam";
            }

            if (GUILayout.Button(classicBoxSpamText, GUILayout.Height(25)))
            {
                if (classicBoxSpam)
                {
                    classicBoxSpam = false;
                    Notify.Send("Classic Box Spam Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    classicBoxSpam = true;
                    Notify.Send("Classic Box Spam Enabled", Notify.NotificationType.Success);
                }
            }

            if (GUILayout.Button("Destroy Floor Colliders", GUILayout.Height(25)))
            {
                Vector3 SpawnPosition = new Vector3(float.NaN, float.NaN, float.NaN);

                NPC_Info[] npcs = FindObjectsByType<NPC_Info>(FindObjectsSortMode.None);

                foreach (NPC_Info npc in npcs)
                {
                    Mods.MoveObject(npc.gameObject, SpawnPosition);
                }
                Notify.Send("Destroyed Floor Colliders", Notify.NotificationType.Success);
            }
            
            if (GUILayout.Button("Bring all NPCs", GUILayout.Height(25)))
            {
                GameObject localPlayer = GameObject.Find("LocalGamePlayer");

                Vector3 SpawnPosition = new Vector3(localPlayer.transform.position.x, localPlayer.transform.position.y,
                    localPlayer.transform.position.z + 2);
                
                NPC_Info[] npcs = FindObjectsByType<NPC_Info>(FindObjectsSortMode.None);

                foreach (NPC_Info npc in npcs)
                {
                    if (npc.GetComponent<NPC_Manager>() == null)
                    {
                        Mods.MoveObject(npc.gameObject, SpawnPosition);
                    }
                }
                Notify.Send("Brought all NPCs", Notify.NotificationType.Success);
            }
            
            if (GUILayout.Button("NPCs to Nothing", GUILayout.Height(25)))
            {
                Vector3 SpawnPosition = new Vector3(float.NaN, float.NaN, float.NaN);
                
                NPC_Info[] npcs = FindObjectsByType<NPC_Info>(FindObjectsSortMode.None);

                foreach (NPC_Info npc in npcs)
                {
                    if (npc.GetComponent<NPC_Manager>() == null)
                    {
                        Mods.MoveObject(npc.gameObject, SpawnPosition);
                    }
                }
                Notify.Send("Brought all NPCs to nothing", Notify.NotificationType.Success);
            }
            
            string becomeHostText;

            if (becomeHost)
            {
                becomeHostText = "<color=green>ON</color>: Become Host (NW)";
            }
            else
            {
                becomeHostText = "<color=red>OFF</color>: Become Host (NW)";
            }

            if (GUILayout.Button(becomeHostText, GUILayout.Height(25)))
            {
                if (becomeHost)
                {
                    becomeHost = false;
                    Notify.Send("Become Host Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    becomeHost = true;
                    Notify.Send("Become Host Enabled", Notify.NotificationType.Success);
                }
            }
            if (GUILayout.Button("Enable Voicechat", GUILayout.Height(25)))
            {
                GameObject gameDataObject = GameObject.Find("GameDataManager");
                
                NetworkGameBehaviors networkGameBehaviors = gameDataObject.GetComponent<NetworkGameBehaviors>();
                
                networkGameBehaviors.CmdServerEnableVoiceChat();
                Notify.Send("Voice Chat Enabled", Notify.NotificationType.Success);
            }
            if (GUILayout.Button("Bring all Debris", GUILayout.Height(25)))
            {
                GameObject localPlayer = GameObject.Find("LocalGamePlayer");

                Vector3 SpawnPosition = new Vector3(localPlayer.transform.position.x, localPlayer.transform.position.y,
                    localPlayer.transform.position.z + 2);

                DemolishDebrisControl[] debrises = FindObjectsByType<DemolishDebrisControl>(FindObjectsSortMode.None);

                foreach (DemolishDebrisControl debis in debrises)
                {
                    Mods.MoveObject(debis.gameObject, SpawnPosition);
                }
                Notify.Send("Brought all Debris", Notify.NotificationType.Success);
            }
            if (GUILayout.Button("Debris to Nothing", GUILayout.Height(25)))
            {
                Vector3 SpawnPosition = new Vector3(float.NaN, float.NaN, float.NaN);

                DemolishDebrisControl[] debrises = FindObjectsByType<DemolishDebrisControl>(FindObjectsSortMode.None);

                foreach (DemolishDebrisControl debis in debrises)
                {
                    Mods.MoveObject(debis.gameObject, SpawnPosition);
                }
                Notify.Send("Brought all Debris to Nothing", Notify.NotificationType.Success);
            }
            
            if (GUILayout.Button("Bring all Store Items", GUILayout.Height(25)))
            {
                GameObject localPlayer = GameObject.Find("LocalGamePlayer");

                Vector3 SpawnPosition = new Vector3(localPlayer.transform.position.x, localPlayer.transform.position.y,
                    localPlayer.transform.position.z + 2);

                Data_Container[] checkouts = FindObjectsByType<Data_Container>(FindObjectsSortMode.None);

                foreach (Data_Container checkout in checkouts)
                {
                    Mods.MoveObject(checkout.gameObject, SpawnPosition);
                }
                
                BuildableInfo[] buildables = FindObjectsByType<BuildableInfo>(FindObjectsSortMode.None);

                foreach (BuildableInfo buildable in buildables)
                {
                    Mods.MoveObject(buildable.gameObject, SpawnPosition);
                }
                Notify.Send("Brought all Store Items", Notify.NotificationType.Success);
            }
            if (GUILayout.Button("Store Items to Nothing", GUILayout.Height(25)))
            {
                Vector3 SpawnPosition = new Vector3(float.NaN, float.NaN, float.NaN);

                Data_Container[] checkouts = FindObjectsByType<Data_Container>(FindObjectsSortMode.None);

                foreach (Data_Container checkout in checkouts)
                {
                    Mods.MoveObject(checkout.gameObject, SpawnPosition);
                }
                
                BuildableInfo[] buildables = FindObjectsByType<BuildableInfo>(FindObjectsSortMode.None);

                foreach (BuildableInfo buildable in buildables)
                {
                    Mods.MoveObject(buildable.gameObject, SpawnPosition);
                }
                Notify.Send("Brought all Store Items to Nothing", Notify.NotificationType.Success);
            }
            
            if (GUILayout.Button("Bring all Networked Items", GUILayout.Height(25)))
            {
                GameObject localPlayer = GameObject.Find("LocalGamePlayer");

                Vector3 SpawnPosition = new Vector3(localPlayer.transform.position.x, localPlayer.transform.position.y,
                    localPlayer.transform.position.z + 2);

                NetworkIdentity[] allItems = FindObjectsByType<NetworkIdentity>(FindObjectsSortMode.None);

                foreach (NetworkIdentity item in allItems)
                {
                    Mods.MoveObject(item.gameObject, SpawnPosition);
                }
                
                Notify.Send("Brought all Networked Items", Notify.NotificationType.Success);
            }
            if (GUILayout.Button("Networked Items to Nothing (Except Players, breaks collisions)", GUILayout.Height(25)))
            {
                Vector3 SpawnPosition = new Vector3(float.NaN, float.NaN, float.NaN);

                NetworkIdentity[] allItems = FindObjectsByType<NetworkIdentity>(FindObjectsSortMode.None);

                foreach (NetworkIdentity item in allItems)
                {
                    if (item.GetComponent<PlayerNetwork>() == null && item.GetComponent<NPC_Manager>() == null)
                    {
                        Mods.MoveObject(item.gameObject, SpawnPosition);
                    }
                }
                Notify.Send("Brought all Networked Items to Nothing", Notify.NotificationType.Success);
            }
            if (GUILayout.Button("Clear Trash", GUILayout.Height(25)))
            {
                TrashSpawn trashSpawn = FindObjectOfType<TrashSpawn>();
                
                trashSpawn.CmdClearTrash();
                Notify.Send("Cleared Trash", Notify.NotificationType.Success);
            }
            if (GUILayout.Button("Unlock Lobby", GUILayout.Height(25)))
            {
                GameObject onlineNetworkManager = GameObject.Find("OnlineNetworkManager");
                SteamLobby steamLobby = onlineNetworkManager.GetComponent<SteamLobby>();
                
                steamLobby.SetCurrentLobbyJoinable(true);
                Notify.Send("Unlocked Lobby", Notify.NotificationType.Success);
            }
            if (GUILayout.Button("Lock Lobby", GUILayout.Height(25)))
            {
                GameObject onlineNetworkManager = GameObject.Find("OnlineNetworkManager");
                SteamLobby steamLobby = onlineNetworkManager.GetComponent<SteamLobby>();
                
                steamLobby.SetCurrentLobbyJoinable(false);
                Notify.Send("Locked Lobby", Notify.NotificationType.Success);
            }

            
            if (GUILayout.Button("NaN Prices", GUILayout.Height(25)))
            {
                for (int i = 0; i < 290; i++)
                {
                    try
                    {
                        ProductListing.Instance.CmdUpdateProductPrice(i, float.NaN);
                    }
                    catch (Exception)
                    {
                        
                    }
                    
                }
                Notify.Send("Set all prices to NaN", Notify.NotificationType.Success);
            }
            if (GUILayout.Button("Max Prices", GUILayout.Height(25)))
            {
                for (int i = 0; i < 290; i++)
                {
                    try
                    {
                        ProductListing.Instance.CmdUpdateProductPrice(i, float.MaxValue);
                    }
                    catch (Exception)
                    {
                        
                    }
                    
                }
                Notify.Send("Maxed out all prices", Notify.NotificationType.Success);
            }
            if (GUILayout.Button("Negative Prices", GUILayout.Height(25)))
            {
                for (int i = 0; i < 290; i++)
                {
                    try
                    {
                        ProductListing.Instance.CmdUpdateProductPrice(i, -9999999999999f);
                    }
                    catch (Exception)
                    {
                        
                    }
                    
                }
                Notify.Send("Negative Prices", Notify.NotificationType.Success);
            }
            
            string priceSpazText;

            if (priceSpaz)
            {
                priceSpazText = "<color=green>ON</color>: Price Spaz";
            }
            else
            {
                priceSpazText = "<color=red>OFF</color>: Price Spaz";
            }

            if (GUILayout.Button(priceSpazText, GUILayout.Height(25)))
            {
                if (priceSpaz)
                {
                    priceSpaz = false;
                    Notify.Send("Price Spaz Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    priceSpaz = true;
                    Notify.Send("Price Spaz Enabled", Notify.NotificationType.Success);
                }
            }
            
            if (GUILayout.Button("Network Cube Spawn", GUILayout.Height(25)))
            {
                GameObject localPlayer = GameObject.Find("LocalGamePlayer");

                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube); 
                NetworkServer.Spawn(cube, localPlayer);
                
                Notify.Send("Spawned Networked Cube", Notify.NotificationType.Success);
            }
            
            string ascendAllText;

            if (ascendAll)
            {
                ascendAllText = "<color=green>ON</color>: Ascend All";
            }
            else
            {
                ascendAllText = "<color=red>OFF</color>: Ascend All";
            }

            if (GUILayout.Button(ascendAllText, GUILayout.Height(25)))
            {
                if (ascendAll)
                {
                    ascendAll = false;
                    Notify.Send("Ascend All Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    ascendAll = true;
                    Notify.Send("Ascend All Enabled", Notify.NotificationType.Success);
                }
            }
            
            string ascendOthersText;

            if (ascendOthers)
            {
                ascendOthersText = "<color=green>ON</color>: Ascend Others";
            }
            else
            {
                ascendOthersText = "<color=red>OFF</color>: Ascend Others";
            }

            if (GUILayout.Button(ascendOthersText, GUILayout.Height(25)))
            {
                if (ascendOthers)
                {
                    ascendOthers = false;
                    Notify.Send("Ascend Others Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    ascendOthers = true;
                    Notify.Send("Ascend Others Enabled", Notify.NotificationType.Success);
                }
            }
            if (GUILayout.Button("Give Most Perms", GUILayout.Height(25)))
            {
                GameObject localPlayerObject = GameObject.Find("LocalGamePlayer");
                
                PlayerPermissions playerPermissions = localPlayerObject.GetComponent<PlayerPermissions>();
                
                playerPermissions.RequestGP();
                playerPermissions.RequestMP();
                playerPermissions.RequestSP();
                playerPermissions.RequestTP();
                playerPermissions.RequestRP();
                playerPermissions.RequestCP();
                
                Notify.Send("Gave most perms", Notify.NotificationType.Success);
            }
            
            string theHoldingText;

            if (theHolding)
            {
                theHoldingText = "<color=green>ON</color>: The Holding";
            }
            else
            {
                theHoldingText = "<color=red>OFF</color>: The Holding";
            }

            if (GUILayout.Button(theHoldingText, GUILayout.Height(25)))
            {
                if (theHolding)
                {
                    theHolding = false;
                    Notify.Send("The Holding Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    theHolding = true;
                    Notify.Send("The Holding Enabled", Notify.NotificationType.Success);
                }
            }
            
            string theHoldingOthersText;

            if (theHoldingOthers)
            {
                theHoldingOthersText = "<color=green>ON</color>: The Holding Others";
            }
            else
            {
                theHoldingOthersText = "<color=red>OFF</color>: The Holding Others";
            }

            if (GUILayout.Button(theHoldingOthersText, GUILayout.Height(25)))
            {
                if (theHoldingOthers)
                {
                    theHoldingOthers = false;
                    Notify.Send("The Holding Others Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    theHoldingOthers = true;
                    Notify.Send("The Holding Others Enabled", Notify.NotificationType.Success);
                }
            }
            
            if (GUILayout.Button("Toggle All Checkouts", GUILayout.Height(25)))
            {
                foreach (Data_Container checkout in FindObjectsByType<Data_Container>(FindObjectsSortMode.None))
                {
                    try
                    {
                        if (checkout.gameObject.name.ToLower().Contains("checkout") && !checkout.gameObject.name.ToLower().Contains("selfcheckout") )
                        {
                            checkout.CmdCloseCheckout();
                        }
                    } catch (Exception) {}
                }
                
                Notify.Send("Toggled All Checkouts", Notify.NotificationType.Success);
            }
            
            string checkoutSpazText;

            if (checkoutSpaz)
            {
                checkoutSpazText = "<color=green>ON</color>: Checkout Spaz";
            }
            else
            {
                checkoutSpazText = "<color=red>OFF</color>: Checkout Spaz";
            }

            if (GUILayout.Button(checkoutSpazText, GUILayout.Height(25)))
            {
                if (checkoutSpaz)
                {
                    checkoutSpaz = false;
                    Notify.Send("Checkout Spaz Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    checkoutSpaz = true;
                    Notify.Send("Checkout Spaz Enabled", Notify.NotificationType.Success);
                }
            }
            if (GUILayout.Button("Force Close Lobby", GUILayout.Height(25)))
            {
                foreach (Data_Container dataContainer in FindObjectsByType<Data_Container>(FindObjectsSortMode.None))
                {
                    try
                    {
                        if (dataContainer.gameObject.name.ToLower().Contains("checkout") && !dataContainer.gameObject.name.ToLower().Contains("selfcheckout") )
                        {
                            dataContainer.DebugAdd(0,0,0);
                            dataContainer.DebugAdd(0,0,0);
                        }
                    } catch (Exception) {}
                }
                
                Notify.Send("Force closed lobby servers", Notify.NotificationType.Success);
            }
            
            string freeDestructionText;

            if (freeDestruction)
            {
                freeDestructionText = "<color=green>ON</color>: Free Destruction";
            }
            else
            {
                freeDestructionText = "<color=red>OFF</color>: Free Destruction";
            }

            if (GUILayout.Button(freeDestructionText, GUILayout.Height(25)))
            {
                if (freeDestruction)
                {
                    freeDestruction = false;
                    Notify.Send("Free Destruction Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    freeDestruction = true;
                    Notify.Send("Free Destruction Enabled", Notify.NotificationType.Success);
                }
            }
            if (GUILayout.Button("Force Close Lobby", GUILayout.Height(25)))
            {
                foreach (Data_Container dataContainer in FindObjectsByType<Data_Container>(FindObjectsSortMode.None))
                {
                    try
                    {
                        if (dataContainer.gameObject.name.ToLower().Contains("checkout") && !dataContainer.gameObject.name.ToLower().Contains("selfcheckout") )
                        {
                            dataContainer.DebugAdd(0,0,0);
                            dataContainer.DebugAdd(0,0,0);
                        }
                    } catch (Exception) {}
                }
                
                Notify.Send("Force closed lobby servers", Notify.NotificationType.Success);
            }
            string nothingSpammerText;

            if (nothingSpammer)
            {
                nothingSpammerText = "<color=green>ON</color>: Nothing Spam";
            }
            else
            {
                nothingSpammerText = "<color=red>OFF</color>: Nothing Spam";
            }

            if (GUILayout.Button(nothingSpammerText, GUILayout.Height(25)))
            {
                if (nothingSpammer)
                {
                    nothingSpammer = false;
                    Notify.Send("Nothing Spam Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    nothingSpammer = true;
                    Notify.Send("Nothing Spam Enabled", Notify.NotificationType.Success);
                }
            }
            if (GUILayout.Button("Delete All Boxes", GUILayout.Height(25)))
            {
                foreach (BoxData box in FindObjectsByType<BoxData>(FindObjectsSortMode.None))
                {
                    Mods.DeleteObject(box.gameObject);
                }
                Notify.Send("Destroyed All Boxes", Notify.NotificationType.Success);
            }
            if (GUILayout.Button("Delete All Players", GUILayout.Height(25)))
            {
                foreach (PlayerNetwork player in Mods.GetAllPlayers())
                {
                    Mods.DeleteObject(player.gameObject);
                }
                Notify.Send("Destroyed All Players", Notify.NotificationType.Success);
            }
            if (GUILayout.Button("Delete All Networked Items", GUILayout.Height(25)))
            {
                foreach (NetworkIdentity item in FindObjectsByType<NetworkIdentity>(FindObjectsSortMode.None))
                {
                    Mods.DeleteObject(item.gameObject);
                }
                Notify.Send("Destroyed All Networked Items", Notify.NotificationType.Success);
            }
            if (GUILayout.Button("Delete All Store Items", GUILayout.Height(25)))
            {
                foreach (BoxData item in FindObjectsByType<BoxData>(FindObjectsSortMode.None))
                {
                    Mods.DeleteObject(item.gameObject);
                }
                
                foreach (Data_Container item in FindObjectsByType<Data_Container>(FindObjectsSortMode.None))
                {
                    Mods.DeleteObject(item.gameObject);
                }
                Notify.Send("Destroyed All Store Items", Notify.NotificationType.Success);
            }
            if (GUILayout.Button("Delete All Networked Items", GUILayout.Height(25)))
            {
                if (safeMode) { Notify.Send("Bloqué par Safe Mode (désactive dans Boosts / QoL)", Notify.NotificationType.Warning); }
                else
                {
                    foreach (NetworkIdentity item in FindObjectsByType<NetworkIdentity>(FindObjectsSortMode.None))
                    {
                        Mods.DeleteObject(item.gameObject);
                    }
                    Notify.Send("Destroyed All Networked Items", Notify.NotificationType.Success);
                }
            }
            if (GUILayout.Button("Delete UI", GUILayout.Height(25)))
            {
                if (safeMode) { Notify.Send("Bloqué par Safe Mode (désactive dans Boosts / QoL)", Notify.NotificationType.Warning); }
                else
                {
                    Mods.DeleteObject(GameObject.Find("GameCanvas"));
                    Notify.Send("Destroyed UI", Notify.NotificationType.Success);
                }
            }
            
            if (GUILayout.Button("Delete Main Components", GUILayout.Height(25)))
            {
                Mods.DeleteObject(GameObject.Find("NPC_Manager"));
                Mods.DeleteObject(GameObject.Find("SceneManager"));
                Mods.DeleteObject(GameObject.Find("Seasonal_MisterGrusch"));
                Mods.DeleteObject(GameObject.Find("ProductCheckoutSpawn"));
                Mods.DeleteObject(GameObject.Find("TrashSpawn"));
                Mods.DeleteObject(GameObject.Find("HalloweenGhost"));
                Mods.DeleteObject(GameObject.Find("GachaponCapsule_0"));
                Mods.DeleteObject(GameObject.Find("GachaponCapsule_0"));
                Mods.DeleteObject(GameObject.Find("A_NPC_Agent"));
                Mods.DeleteObject(GameObject.Find("Seasonal_MisterGift"));
                Mods.DeleteObject(GameObject.Find("Easter_Prefab"));
                Mods.DeleteObject(GameObject.Find("StolenProductSpawn"));
                Mods.DeleteObject(GameObject.Find("GameCanvas"));
                Mods.DeleteObject(GameObject.Find("TheCoolRoom/Props/Slate_t3iq3t (2)/CoolRoomCanvas/TheCoolRoom/DrawContainer"));
                
                Mods.DeleteObject(GameObject.Find("GameDataManager"));
                Notify.Send("Destroyed UI", Notify.NotificationType.Success);
            }
            string gapochanSpammerText;

            if (nothingSpammer)
            {
                nothingSpammerText = "<color=green>ON</color>: Gapochan Spammer";
            }
            else
            {
                nothingSpammerText = "<color=red>OFF</color>: Gapochan Spammer";
            }

            if (GUILayout.Button(nothingSpammerText, GUILayout.Height(25)))
            {
                if (nothingSpammer)
                {
                    nothingSpammer = false;
                    Notify.Send("Nothing Spam Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    nothingSpammer = true;
                    Notify.Send("Nothing Spam Enabled", Notify.NotificationType.Success);
                }
            }
        }

        void DisplayExtraMods()
        {
            if (GUILayout.Button("No Tutorial",  GUILayout.Height(25)))
            {
                GameObject tutorialObject = GameObject.Find("GameCanvas/Tutorials");

                tutorialObject.SetActive(false);

                Notify.Send("Hid Tutorial", Notify.NotificationType.Success);
            }

            if (GUILayout.Button("Scan All",  GUILayout.Height(25)))
            {
                ProductCheckoutSpawn[] allProducts = FindObjectsByType<ProductCheckoutSpawn>(FindObjectsSortMode.None);

                foreach (ProductCheckoutSpawn product in allProducts)
                {
                    product.CmdAddProductValueToCheckout();
                }

                Notify.Send("Scanned All Products", Notify.NotificationType.Success);
            }

            if (GUILayout.Button("Auto Checkout",  GUILayout.Height(25)))
            {
                ProductCheckoutSpawn[] allProducts = FindObjectsByType<ProductCheckoutSpawn>(FindObjectsSortMode.None);

                foreach (ProductCheckoutSpawn product in allProducts)
                {
                    product.CmdAddProductValueToCheckout();
                }

                Data_Container[] allCheckouts = FindObjectsByType<Data_Container>(FindObjectsSortMode.None);

                foreach (Data_Container checkout in allCheckouts)
                {
                    //checkout.CmdActivateCashMethod(checkout.);
                    //checkout.CmdActivateCreditCardMethod();
                    try
                    {
                        if (checkout.productsLeft == 0 && checkout.currentNPC != null)
                        {
                            //checkout.CmdActivateCreditCardMethod();
                            checkout.CmdReceivePayment(checkout.currentAmountToReturn);
                        }
                    }
                    catch (Exception)
                    {
                    }

                }

                Notify.Send("Auto Checked Out", Notify.NotificationType.Success);
            }

            string autoCheckoutText;

            if (autoCheckout)
            {
                autoCheckoutText = "<color=green>ON</color>: Break Checkout";
            }
            else
            {
                autoCheckoutText = "<color=red>OFF</color>: Break Checkout";
            }

            if (GUILayout.Button(autoCheckoutText,  GUILayout.Height(25)))
            {
                if (autoCheckout)
                {
                    autoCheckout = false;
                    Notify.Send("Break Checkout Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    autoCheckout = true;
                    Notify.Send("Break Checkout Enabled", Notify.NotificationType.Success);
                }
            }

            newUsername = GUILayout.TextField(newUsername,  GUILayout.Height(25));

            if (GUILayout.Button("Set Name",  GUILayout.Height(25)))
            {
                Mods.SetPlayerName(newUsername);
                Notify.Send("Player name set to " + newUsername, Notify.NotificationType.Success);
            }

            string coolHeckerText;

            if (coolHeckerButton)
            {
                coolHeckerText = "<color=green>ON</color>: Cool Hecker";
            }
            else
            {
                coolHeckerText = "<color=red>OFF</color>: Cool Hecker";
            }

            if (GUILayout.Button(coolHeckerText,  GUILayout.Height(25)))
            {
                if (coolHeckerButton)
                {
                    coolHeckerButton = false;
                    Notify.Send("Cool Hecker Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    coolHeckerButton = true;
                    Notify.Send("Cool Hecker Enabled", Notify.NotificationType.Success);
                }
            }

            if (GUILayout.Button("Grab All Stollen",  GUILayout.Height(25)))
            {
                StolenProductSpawn[] allCheckouts = FindObjectsByType<StolenProductSpawn>(FindObjectsSortMode.None);

                foreach (StolenProductSpawn checkout in allCheckouts)
                {
                    checkout.CmdRecoverStolenProduct();
                }

                Notify.Send("Grabbed all Stolen Productws", Notify.NotificationType.Success);
            }

            string antiCrashText;

            if (antiCrash)
            {
                antiCrashText = "<color=green>ON</color>: Anti Crash";
            }
            else
            {
                antiCrashText = "<color=red>OFF</color>: Anti Crash";
            }

            if (GUILayout.Button(antiCrashText,  GUILayout.Height(25)))
            {
                if (antiCrash)
                {
                    antiCrash = false;
                    Notify.Send("Anticrash Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    antiCrash = true;
                    Notify.Send("Anticrash Enabled", Notify.NotificationType.Success);
                }
            }

            if (GUILayout.Button("Unlock FPS",  GUILayout.Height(25)))
            {
                Application.targetFrameRate = 999999999;
                QualitySettings.vSyncCount = 0;
                Notify.Send("Unlocked FPS", Notify.NotificationType.Success);
            }

            if (GUILayout.Button("Force Save",  GUILayout.Height(25)))
            {
                GameObject SceneManager = GameObject.Find("SceneManager");

                SaveBehaviour saveBehaviour = SceneManager.gameObject.GetComponent<SaveBehaviour>();

                saveBehaviour.SavePersistentValues();

                Notify.Send("Forced Save", Notify.NotificationType.Success);
            }

            string fpsBoosterText;

            if (FPSBoostCrap.fpsBoost)
            {
                fpsBoosterText = "<color=green>ON</color>: FPS Boost";
            }
            else
            {
                fpsBoosterText = "<color=red>OFF</color>: FPS Boost";
            }

            if (GUILayout.Button(fpsBoosterText,  GUILayout.Height(25)))
            {
                if (FPSBoostCrap.fpsBoost)
                {
                    FPSBoostCrap.FPSBoost();
                    FPSBoostCrap.fpsBoost = false;
                    Notify.Send("FPS Boost Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    FPSBoostCrap.FPSBoost();
                    FPSBoostCrap.fpsBoost = true;
                    Notify.Send("FPS Boost Enabled", Notify.NotificationType.Success);
                }
            }

            if (GUILayout.Button("Clear Notifications",  GUILayout.Height(25)))
            {
                Notify.ClearNotifications();
            }

            string toggleNotificationsText;

            if (Notify.enabled)
            {
                toggleNotificationsText = "<color=green>ON</color>: Notifications";
            }
            else
            {
                toggleNotificationsText = "<color=red>OFF</color>: Notifications";
            }

            if (GUILayout.Button(toggleNotificationsText,  GUILayout.Height(25)))
            {
                if (Notify.enabled)
                {
                    Notify.enabled = false;
                    Notify.ClearNotifications();
                }
                else
                {
                    Notify.enabled = true;
                    Notify.Send("Notifications Enabled", Notify.NotificationType.Success);
                }
            }

            if (GUILayout.Button("Get All Achievements",  GUILayout.Height(25)))
            {
                for (int i = 0; i < 200; i++)
                {
                    Mods.GiveAchievement(i);
                }
            }
        }

        void DisplayNPCMods()
        {
            string spamHitNPCsText;

            if (spamHitNPCs)
            {
                spamHitNPCsText = "<color=green>ON</color>: Spam Hit NPCs";
            }
            else
            {
                spamHitNPCsText = "<color=red>OFF</color>: Spam Hit NPCs";
            }

            if (GUILayout.Button(spamHitNPCsText, GUILayout.Height(25)))
            {
                if (spamHitNPCs)
                {
                    spamHitNPCs = false;
                    Notify.Send("Spam Hit NPCs Disabled", Notify.NotificationType.Success);
                }
                else
                {
                    spamHitNPCs = true;
                    Notify.Send("Spam Hit NPCs Enabled", Notify.NotificationType.Success);
                }
            }

            if (GUILayout.Button("Hit NPCs", GUILayout.Height(25)))
            {
                NPC_Info[] allNPCs = FindObjectsByType<NPC_Info>(FindObjectsSortMode.None);

                foreach (NPC_Info npc in allNPCs)
                {
                    npc.CmdAnimationPlay(0);
                }
                Notify.Send("Hit All NPCs", Notify.NotificationType.Success);
            }
        }

        void DisplayPlayerSpecificMods()
        {
            if (Mods.InLobby())
            {
                try
                {
                    if (selectedPlayer == null)
                    {
                        foreach (PlayerNetwork player in FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None))
                        {
                            PlayerObjectController playerObjectController = player.GetComponent<PlayerObjectController>();

                            if (!playerObjectController.isLocalPlayer)
                            {
                                if (GUILayout.Button(playerObjectController.NetworkPlayerName, GUILayout.Height(25)))
                                {
                                    selectedPlayer = player;
                                    Notify.Send("Targeting "+playerObjectController.NetworkPlayerName, Notify.NotificationType.Success);
                                }
                            }
                            else
                            {
                                if (GUILayout.Button("Your Self", GUILayout.Height(25)))
                                {
                                    selectedPlayer = player;
                                    Notify.Send("Targeting your self", Notify.NotificationType.Success);
                                }
                            }
                        }
                    }
                    else
                    {
                        if (selectedPlayer.gameObject == null)
                        {
                            selectedPlayer = null;
                        }
                        
                        GameObject localPlayer = Mods.GetPlayerObject();
                        
                        GameObject playerObject = selectedPlayer.gameObject;
                        PlayerObjectController playerObjectController = selectedPlayer.GetComponent<PlayerObjectController>();
                        PlayerSyncCharacter playerSyncController = selectedPlayer.GetComponent<PlayerSyncCharacter>();

                        if (GUILayout.Button("Go Back", GUILayout.Height(25)))
                        {
                            selectedPlayer = null;
                        }
                        
                        if (GUILayout.Button("Open Steam Profile Info", GUILayout.Height(25)))
                        {
                            Application.OpenURL("https://steamdb.info/calculator/" + selectedPlayer.GetComponent<PlayerObjectController>().NetworkPlayerSteamID);
                        }
                        
                        if (GUILayout.Button("TP to Player", GUILayout.Height(25)))
                        {
                            Vector3 SpawnPosition = new Vector3(playerObject.transform.position.x, playerObject.transform.position.y, playerObject.transform.position.z+2);      
                            
                            Mods.MoveObject(localPlayer, SpawnPosition);
                            
                            Notify.Send("TPed to "+playerObjectController.NetworkPlayerName, Notify.NotificationType.Success);
                        }
                        
                        if (GUILayout.Button("Bring Player", GUILayout.Height(25)))
                        {
                            Vector3 SpawnPosition = new Vector3(localPlayer.transform.position.x, localPlayer.transform.position.y, localPlayer.transform.position.z+2);      
                            
                            Mods.MoveObject(playerObject, SpawnPosition);
                            
                            Notify.Send("Brought "+playerObjectController.NetworkPlayerName, Notify.NotificationType.Success);
                        } 
                        
                        if (GUILayout.Button("Bring Player Out of Map", GUILayout.Height(25)))
                        {
                            Vector3 SpawnPosition = new Vector3(33, 0, 135);      
                            
                            Mods.MoveObject(playerObject, SpawnPosition);
                            
                            Notify.Send("Brought "+playerObjectController.NetworkPlayerName, Notify.NotificationType.Success);
                        }
                        
                        if (GUILayout.Button("Break Camera", GUILayout.Height(25)))
                        {
                            Vector3 SpawnPosition = new Vector3(100000000000, 100000000000, 100000000000);      
                            
                            Mods.MoveObject(playerObject, SpawnPosition);
                            
                            Notify.Send("Broke "+playerObjectController.NetworkPlayerName+" camera", Notify.NotificationType.Success);
                        }
                        
                        if (GUILayout.Button("Break + Freeze Camera", GUILayout.Height(25)))
                        {
                            Vector3 SpawnPosition = new Vector3(10000000000000000, 10000000000000000, 10000000000000000);      
                            
                            Mods.MoveObject(playerObject, SpawnPosition);
                            
                            Notify.Send("Broke + froze "+playerObjectController.NetworkPlayerName+" camera", Notify.NotificationType.Success);
                        }
                        
                        if (GUILayout.Button("Camera Fixer (Broken for normal freezer)", GUILayout.Height(25)))
                        {
                            Vector3 SpawnPosition = new Vector3(0, 0, 0);

                            if (float.IsNaN(playerObject.transform.position.x) ||
                                float.IsNaN(playerObject.transform.position.y) ||
                                float.IsNaN(playerObject.transform.position.z))
                            {
                                Notify.Send(playerObjectController.NetworkPlayerName+"'s camera is stuck broken", Notify.NotificationType.Error);
                            }
                            else
                            {
                                Mods.MoveObject(playerObject, SpawnPosition);
                            
                                Notify.Send("Fixed "+playerObjectController.NetworkPlayerName+"'s camera", Notify.NotificationType.Success);
                            }
                        }
                        
                        if (GUILayout.Button("Freeze Camera", GUILayout.Height(25)))
                        {
                            Vector3 SpawnPosition = new Vector3(float.NaN, float.NaN, float.NaN);      
                            
                            Mods.MoveObject(playerObject, SpawnPosition);
                            
                            Notify.Send("Froze "+playerObjectController.NetworkPlayerName+"'s camera", Notify.NotificationType.Success);
                        }
                        
                        if (GUILayout.Button("Destroy Player", GUILayout.Height(25)))
                        {
                            Mods.DestroyObject(selectedPlayer.gameObject);
                        }
                        
                        string ascendTargetText;

                        if (ascentTarget)
                        {
                            ascendTargetText = "<color=green>ON</color>: Ascend Player";
                        }
                        else
                        {
                            ascendTargetText = "<color=red>OFF</color>: Ascend Player";
                        }

                        if (GUILayout.Button(ascendTargetText, GUILayout.Height(25)))
                        {
                            if (ascentTarget)
                            {
                                ascentTarget = false;
                                Notify.Send("Ascend Player Disabled", Notify.NotificationType.Success);
                            }
                            else
                            {
                                ascentTarget = true;
                                Notify.Send("Ascend Player Enabled", Notify.NotificationType.Success);
                            }
                        }
                        
                        string waterSpammerText;

                        if (waterSpammerPlayerSelected)
                        {
                            waterSpammerText = "<color=green>ON</color>: Water Spammer";
                        }
                        else
                        {
                            waterSpammerText = "<color=red>OFF</color>: Water Spammer";
                        }

                        if (GUILayout.Button(waterSpammerText, GUILayout.Height(25)))
                        {
                            if (waterSpammerPlayerSelected)
                            {
                                waterSpammerPlayerSelected = false;
                                Notify.Send("Water Spammer Disabled", Notify.NotificationType.Success);
                            }
                            else
                            {
                                waterSpammerPlayerSelected = true;
                                Notify.Send("Water Spammer Enabled", Notify.NotificationType.Success);
                            }
                        }
                        string theHoldingText;

                        if (theHoldingPlayerSelected)
                        {
                            theHoldingText = "<color=green>ON</color>: The Holding";
                        }
                        else
                        {
                            theHoldingText = "<color=red>OFF</color>: The Holding";
                        }

                        if (GUILayout.Button(theHoldingText, GUILayout.Height(25)))
                        {
                            if (theHoldingPlayerSelected)
                            {
                                theHoldingPlayerSelected = false;
                                Notify.Send("The Holding Disabled", Notify.NotificationType.Success);
                            }
                            else
                            {
                                theHoldingPlayerSelected = true;
                                Notify.Send("The Holding Enabled", Notify.NotificationType.Success);
                            }
                        }
                        string spamHitText;

                        if (spamHitSelected)
                        {
                            spamHitText = "<color=green>ON</color>: Spam Hit";
                        }
                        else
                        {
                            spamHitText = "<color=red>OFF</color>: Spam Hit";
                        }

                        if (GUILayout.Button(spamHitText, GUILayout.Height(25)))
                        {
                            if (spamHitSelected)
                            {
                                spamHitSelected = false;
                                Notify.Send("Spam Hit Disabled", Notify.NotificationType.Success);
                            }
                            else
                            {
                                spamHitSelected = true;
                                Notify.Send("Spam Hit Enabled", Notify.NotificationType.Success);
                            }
                        }
                        string disableMovementText;

                        if (disableMovementSelected)
                        {
                            disableMovementText = "<color=green>ON</color>: Disable Movement";
                        }
                        else
                        {
                            disableMovementText = "<color=red>OFF</color>: Disable Movement";
                        }

                        if (GUILayout.Button(disableMovementText, GUILayout.Height(25)))
                        {
                            if (disableMovementSelected)
                            {
                                disableMovementSelected = false;
                                Notify.Send("Disable Movement Disabled", Notify.NotificationType.Success);
                            }
                            else
                            {
                                disableMovementSelected = true;
                                Notify.Send("Disable Movement Enabled", Notify.NotificationType.Success);
                            }
                        }
                    }
                }
                catch (Exception e)
                {
                    GUILayout.Label(e.Message);
                }
            }
            else
            {
                ascentTarget = false;
                waterSpammerPlayerSelected = false;
                theHoldingPlayerSelected = false;
                spamHitSelected = false;
                disableMovementSelected = false;
                selectedPlayer = null;
                
                GUILayout.Label("<size=50><b><color=yellow>You are not connected to a server</color><b></size>\n");
            }
        }

        void DisplayInfoPage()
        {
            // Check if the delay has passed
            if (lastInfoPageExecutionTime == -1f || Time.time - lastInfoPageExecutionTime >= infoPageDelayTime)
            {
                lastInfoPageExecutionTime = Time.time;

                infoPageText = "";

                if (Mods.InLobby())
                {
                    infoPageText += "\n<color=#00FFFF>Player Info</color>\n\n";

                    PlayerNetwork[] allPlayers = FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None);

                    foreach (PlayerNetwork player in allPlayers)
                    {
                        try
                        {
                            if (player != null && player.gameObject != null &&
                                player.gameObject.transform.position != new Vector3(0, 0, 0) &&
                                player.gameObject.gameObject.transform.rotation != new Quaternion(0, 0, 0, 0) &&
                                player.netId != null)
                            {
                                PlayerObjectController playerObjectController =
                                    player.GetComponent<PlayerObjectController>();
                                PlayerSyncCharacter playerSyncController = player.GetComponent<PlayerSyncCharacter>();

                                if (!player.isLocalPlayer)
                                {
                                    infoPageText += "<color=yellow>Name: " + playerObjectController.NetworkPlayerName +
                                                    "</color>\n";
                                }

                                infoPageText += "<color=yellow>Position: " + player.gameObject.transform.position +
                                                "</color>\n";
                                infoPageText += "<color=yellow>Velocity: " + playerSyncController.playerVelocity +
                                                "</color>\n";
                                infoPageText += "<color=#00FFFF>Is Host: " + player.authority + "</color>\n";
                                infoPageText += "<color=#00FFFF>Net ID: " + player.netId + "</color>\n";
                                infoPageText += "<color=#00FFFF>Player ID: " + playerObjectController.PlayerIdNumber +
                                                "</color>\n";
                                infoPageText += "<color=#00FFFF>Steam ID: " +
                                                playerObjectController.NetworkPlayerSteamID + "</color>\n";
                                infoPageText += "<color=#00FFFF>Steam URL: https://steamcommunity.com/profiles/" +
                                                playerObjectController.NetworkPlayerSteamID + "</a></color>\n";
                                infoPageText += "<color=yellow>Is Crouching: " + player.isCrouching + "</color>\n";
                                infoPageText += "<color=green>Character ID: " + player.characterID + "</color>\n";
                                infoPageText += "<color=green>Broom ID: " + playerSyncController.broomSkin +
                                                "</color>\n";
                                infoPageText += "<color=green>Hat ID: " + player.hatID + "</color>\n";
                                if (player.isLocalPlayer)
                                {

                                }

                                infoPageText += "==================================\n\n";
                            }
                            else
                            {
                                infoPageText += "Failed to get player info.\n";
                                infoPageText += "==================================\n\n";
                            }
                        }
                        catch (Exception)
                        {
                            
                        }
                    }

                    infoPageText += "</size></b>";
                }
                else
                {
                    infoPageText += "<size=50><b><color=yellow>You are not connected to a server</color><b></size>\n";
                }
            }

            GUILayout.Label(infoPageText);
        }
        
        void DisplayDebugMods()
        {
            if (GUILayout.Button("Dump Lobby Data", GUILayout.Height(25)))
            {
                GameObject onlineNetworkManager = GameObject.Find("OnlineNetworkManager");
                SteamLobby steamLobby = onlineNetworkManager.GetComponent<SteamLobby>();

                CSteamID lobbyCode = new CSteamID(steamLobby.CurrentLobbyID);
                
                string text = "      Start of dump      \n---------------------\n";
                
                Filestuff filestuff = new Filestuff();

                for (int i = 0; i < SteamMatchmaking.GetLobbyDataCount(lobbyCode); i++)
                {
                    bool success = SteamMatchmaking.GetLobbyDataByIndex(lobbyCode, i, out string key, 256, out string value, 256);
                    if (success)
                    {
                        text += key + ": " + value;
                        text += "\n";
                    }
                }
                
                filestuff.WriteToFile("lobby_data_dump_"+steamLobby.CurrentLobbyIDStr+".txt", text);
                Notify.Send("Dumped Lobby Data", Notify.NotificationType.Success);
            }
            if (GUILayout.Button("Dump Product IDs", GUILayout.Height(25)))
            {
                
                GameObject onlineNetworkManager = GameObject.Find("OnlineNetworkManager");
                SteamLobby steamLobby = onlineNetworkManager.GetComponent<SteamLobby>();

                CSteamID lobbyCode = new CSteamID(steamLobby.CurrentLobbyID);
                
                string text = "      Start of dump      \n---------------------\n";
                
                Filestuff filestuff = new Filestuff();

                for (int i = 0; i < SteamMatchmaking.GetLobbyDataCount(lobbyCode); i++)
                {
                    bool success = SteamMatchmaking.GetLobbyDataByIndex(lobbyCode, i, out string key, 256, out string value, 256);
                    if (success)
                    {
                        text += key + ": " + value;
                        text += "\n";
                    }
                }
                
                filestuff.WriteToFile("lobby_data_dump_"+steamLobby.CurrentLobbyIDStr+".txt", text);
                Notify.Send("Dumped Product IDs", Notify.NotificationType.Success);
            }
        }

        private static string SettingsPath
        {
            get { return System.IO.Path.Combine(BepInEx.Paths.ConfigPath, "DiaModSettings.ini"); }
        }

        public void SaveSettings()
        {
            try
            {
                string[] lines = new string[]
                {
                    "moneyMultiplier=" + moneyMultiplier.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    "employeeSpeedMult=" + employeeSpeedMult.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    "customEmployeeSpeed=" + customEmployeeSpeed,
                    "playerSpeedMult=" + playerSpeedMult.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    "customPlayerSpeed=" + customPlayerSpeed,
                    "playerJumpMult=" + playerJumpMult.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    "customPlayerJump=" + customPlayerJump,
                    "flyMode=" + flyMode,
                    "flySpeed=" + flySpeed.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    "freezeTime=" + freezeTime,
                    "autoAntiThief=" + autoAntiThief,
                    "autoRepairCheckouts=" + autoRepairCheckouts,
                    "chatCommandsEnabled=" + chatCommandsEnabled,
                    "chatAdminOnly=" + chatAdminOnly,
                    "showGUI=" + showGUI,
                    "fpsBoost=" + FPSBoostCrap.fpsBoost,
                    "aiEnabled=" + menu.AIManager.aiEnabled,
                    "aiLegit=" + menu.AIManager.legitMode,
                    "aiReserve=" + menu.AIManager.reserveCash.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    "aiOrder=" + menu.AIManager.autoOrderBoxes,
                    "aiExpand=" + menu.AIManager.autoExpand,
                    "aiBuild=" + menu.AIManager.autoBuildShelves,
                    "aiBills=" + menu.AIManager.autoBills,
                    "aiSchedule=" + menu.AIManager.autoSchedule,
                    "aiPromos=" + menu.AIManager.autoPromos,
                    "aiAvatar=" + menu.AIManager.aiAvatarEnabled,
                    "aiInstantCheckouts=" + menu.AIManager.instantAllCheckouts,
                    "destroyMode=" + destroyMode,
                    "unlockSteamDLC=" + unlockSteamDLC,
                    "safeMode=" + safeMode,
                    "currentCategory=" + (int)currentCategory,
                    "winX=" + windowRect.x.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    "winY=" + windowRect.y.ToString(System.Globalization.CultureInfo.InvariantCulture)
                };
                System.IO.File.WriteAllLines(SettingsPath, lines);
            }
            catch (Exception) { }
        }

        public void LoadSettings()
        {
            try
            {
                if (!System.IO.File.Exists(SettingsPath)) return;
                foreach (string line in System.IO.File.ReadAllLines(SettingsPath))
                {
                    int idx = line.IndexOf('=');
                    if (idx <= 0) continue;
                    string k = line.Substring(0, idx).Trim();
                    string v = line.Substring(idx + 1).Trim();
                    var ci = System.Globalization.CultureInfo.InvariantCulture;
                    switch (k)
                    {
                        case "moneyMultiplier": if (float.TryParse(v, System.Globalization.NumberStyles.Float, ci, out float mm)) moneyMultiplier = mm; break;
                        case "employeeSpeedMult": if (float.TryParse(v, System.Globalization.NumberStyles.Float, ci, out float es)) employeeSpeedMult = es; break;
                        case "customEmployeeSpeed": if (bool.TryParse(v, out bool ces)) customEmployeeSpeed = ces; break;
                        case "playerSpeedMult": if (float.TryParse(v, System.Globalization.NumberStyles.Float, ci, out float ps)) playerSpeedMult = ps; break;
                        case "customPlayerSpeed": if (bool.TryParse(v, out bool cps)) customPlayerSpeed = cps; break;
                        case "playerJumpMult": if (float.TryParse(v, System.Globalization.NumberStyles.Float, ci, out float pj)) playerJumpMult = pj; break;
                        case "customPlayerJump": if (bool.TryParse(v, out bool cpj)) customPlayerJump = cpj; break;
                        case "flyMode": if (bool.TryParse(v, out bool fm)) flyMode = fm; break;
                        case "flySpeed": if (float.TryParse(v, System.Globalization.NumberStyles.Float, ci, out float fs)) flySpeed = fs; break;
                        case "freezeTime": if (bool.TryParse(v, out bool ft)) freezeTime = ft; break;
                        case "autoAntiThief": if (bool.TryParse(v, out bool aat)) autoAntiThief = aat; break;
                        case "autoRepairCheckouts": if (bool.TryParse(v, out bool arc)) autoRepairCheckouts = arc; break;
                        case "chatCommandsEnabled": if (bool.TryParse(v, out bool cce)) chatCommandsEnabled = cce; break;
                        case "chatAdminOnly": if (bool.TryParse(v, out bool cao)) chatAdminOnly = cao; break;
                        case "showGUI": if (bool.TryParse(v, out bool sg)) showGUI = sg; break;
                        case "fpsBoost": if (bool.TryParse(v, out bool fb)) FPSBoostCrap.fpsBoost = fb; break;
                        case "aiEnabled": if (bool.TryParse(v, out bool aie)) menu.AIManager.aiEnabled = aie; break;
                        case "aiLegit": if (bool.TryParse(v, out bool ail)) menu.AIManager.legitMode = ail; break;
                        case "aiReserve": if (float.TryParse(v, System.Globalization.NumberStyles.Float, ci, out float air)) menu.AIManager.reserveCash = air; break;
                        case "aiOrder": if (bool.TryParse(v, out bool aio)) menu.AIManager.autoOrderBoxes = aio; break;
                        case "aiExpand": if (bool.TryParse(v, out bool aix)) menu.AIManager.autoExpand = aix; break;
                        case "aiBuild": if (bool.TryParse(v, out bool aib)) menu.AIManager.autoBuildShelves = aib; break;
                        case "aiBills": if (bool.TryParse(v, out bool aibl)) menu.AIManager.autoBills = aibl; break;
                        case "aiSchedule": if (bool.TryParse(v, out bool ais)) menu.AIManager.autoSchedule = ais; break;
                        case "aiPromos": if (bool.TryParse(v, out bool aip)) menu.AIManager.autoPromos = aip; break;
                        case "aiAvatar": if (bool.TryParse(v, out bool aia)) menu.AIManager.aiAvatarEnabled = aia; break;
                        case "aiInstantCheckouts": if (bool.TryParse(v, out bool aic)) menu.AIManager.instantAllCheckouts = aic; break;
                        case "destroyMode": if (bool.TryParse(v, out bool dm)) destroyMode = dm; break;
                        case "unlockSteamDLC": if (bool.TryParse(v, out bool udlc)) unlockSteamDLC = udlc; break;
                        case "safeMode": if (bool.TryParse(v, out bool sm)) safeMode = sm; break;
                        case "currentCategory": if (int.TryParse(v, out int cc) && Enum.IsDefined(typeof(ModCategory), cc)) currentCategory = (ModCategory)cc; break;
                        case "winX": if (float.TryParse(v, System.Globalization.NumberStyles.Float, ci, out float wx)) windowRect.x = wx; break;
                        case "winY": if (float.TryParse(v, System.Globalization.NumberStyles.Float, ci, out float wy)) windowRect.y = wy; break;
                    }
                }
            }
            catch (Exception) { }
        }

        void Start()
        {
            LoadSettings();
            try
            {
                GameObject gdm = GameObject.Find("GameDataManager");
                GameData gd = gdm != null ? gdm.GetComponent<GameData>() : null;
                if (!freezeTime && gd != null && gd.timeFactor <= 0f) gd.timeFactor = 1f;
                ScalableBufferManager.ResizeBuffers(1f, 1f);
                if (FPSBoostCrap.fpsBoost)
                {
                    FPSBoostCrap.fpsBoost = false;
                    FPSBoostCrap.FPSBoost();
                    FPSBoostCrap.fpsBoost = true;
                }
                else
                {
                    QualitySettings.globalTextureMipmapLimit = 0;
                }
                if (!flyMode && FirstPersonController.Instance != null && FirstPersonController.Instance.Gravity == 0f)
                    FirstPersonController.Instance.Gravity = -15f;
                TrimChatMessages(10);
            }
            catch (Exception) { }
        }

        private void OnDestroy()
        {
            SaveSettings();
            try
            {
                GameObject gdm = GameObject.Find("GameDataManager");
                GameData gd = gdm != null ? gdm.GetComponent<GameData>() : null;
                if (gd != null && gd.timeFactor <= 0f) gd.timeFactor = 1f;
            }
            catch (Exception) { }
        }

        void ToggleFly()
        {
            flyMode = !flyMode;
            if (FirstPersonController.Instance != null)
            {
                if (flyMode)
                {
                    if (!savedGravity.HasValue && FirstPersonController.Instance.Gravity != 0f)
                        savedGravity = FirstPersonController.Instance.Gravity;
                    FirstPersonController.Instance.Gravity = 0f;
                    if (verticalVelField != null) verticalVelField.SetValue(FirstPersonController.Instance, 0f);
                }
                else
                {
                    FirstPersonController.Instance.Gravity = (savedGravity.HasValue && savedGravity.Value != 0f) ? savedGravity.Value : -15f;
                }
            }
            Notify.Send(flyMode ? "Fly activé (Espace = monter, Ctrl = descendre)" : "Fly désactivé", Notify.NotificationType.Info);
        }

        public static void SpawnTrulyRandomBox()
        {
            try
            {
                GameObject gdm = GameObject.Find("GameDataManager");
                ManagerBlackboard mb = gdm != null ? gdm.GetComponent<ManagerBlackboard>() : null;
                ProductListing pl = gdm != null ? gdm.GetComponent<ProductListing>() : null;
                GameObject lp = GameObject.Find("LocalGamePlayer");
                if (mb == null || lp == null)
                {
                    Notify.Send("Pas dans une partie !", Notify.NotificationType.Error);
                    return;
                }
                int maxProd = (pl != null && pl.productsData != null && pl.productsData.Length > 1) ? pl.productsData.Length : 50;
                int prodId = UnityEngine.Random.Range(0, maxProd);
                int qty = UnityEngine.Random.Range(1, 51);
                Vector3 pos = lp.transform.position + lp.transform.forward * 1.8f + Vector3.up * 0.6f;
                mb.CmdSpawnBoxFromPlayer(pos, prodId, qty, UnityEngine.Random.Range(0f, 360f));
                Notify.Send("Random Box : Produit #" + prodId + " (x" + qty + ")", Notify.NotificationType.Success);
            }
            catch (Exception) { }
        }

        public static void GiveAllGachaponTokens(int amount = 50)
        {
            try
            {
                int count = 0;
                foreach (AchievementsManager am in FindObjectsByType<AchievementsManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (am == null || am.evtsTkns == null) continue;
                    for (int i = 0; i < am.evtsTkns.Length; i++)
                    {
                        am.AddToken(i, amount);
                        count++;
                    }
                }
                Notify.Send("+" + amount + " Jetons Gachapon ajoutés (" + count + " machines) !", Notify.NotificationType.Success);
            }
            catch (Exception) { }
        }

        public static void ApplySteamDLCUnlock()
        {
            try
            {
                foreach (LayoutManager lm in FindObjectsByType<LayoutManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (lm == null) continue;
                    if (lm.DLCBlockColliderOBJ != null) lm.DLCBlockColliderOBJ.gameObject.SetActive(false);
                    if (lm.canvasSkins != null)
                    {
                        lm.canvasSkins.gameObject.SetActive(false);
                        lm.canvasSkins.gameObject.SetActive(true);
                        foreach (CanvasGroup cg in lm.canvasSkins.GetComponentsInChildren<CanvasGroup>(true))
                        {
                            cg.interactable = true;
                            cg.blocksRaycasts = true;
                        }
                    }
                    if (lm.TVsSetContainer != null) lm.TVsSetContainer.gameObject.SetActive(true);
                    if (lm.browserContainer != null) lm.browserContainer.gameObject.SetActive(true);
                    if (lm.drawContainer != null) lm.drawContainer.gameObject.SetActive(true);
                    if (lm.catPlace != null) lm.catPlace.gameObject.SetActive(true);
                    if (lm.gachaPlaceTransform != null) lm.gachaPlaceTransform.gameObject.SetActive(true);
                    if (lm.kofiTransform != null) lm.kofiTransform.gameObject.SetActive(true);
                }
                foreach (PictureFrameBehaviour pf in FindObjectsByType<PictureFrameBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (pf == null) continue;
                    if (pf.DLCBlockOBJ != null) pf.DLCBlockOBJ.SetActive(false);
                    if (pf.activationCanvas != null) pf.activationCanvas.SetActive(true);
                }
                foreach (OtherPropsBehaviour op in FindObjectsByType<OtherPropsBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (op != null) op.allowOtherPlayersToChangeURL = true;
                }
                foreach (GameObject go in FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (go == null) continue;
                    string n = go.name.ToLowerInvariant();
                    if (n.Contains("dlcblock") || n.Contains("dlc_block") || n.Contains("dlcdisclaimer"))
                    {
                        go.SetActive(false);
                    }
                }
                foreach (Builder_Main bm in FindObjectsByType<Builder_Main>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (bm != null)
                    {
                        var f = typeof(Builder_Main).GetField("activateDLCsignsCache", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        if (f != null) f.SetValue(bm, true);
                        var m = typeof(Builder_Main).GetMethod("ReassignBuildablesData", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        if (m != null) m.Invoke(bm, null);
                    }
                }
                foreach (AchievementsManager am in FindObjectsByType<AchievementsManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (am != null && am.unlockedArray != null)
                    {
                        for (int i = 0; i < am.unlockedArray.Length; i++) am.unlockedArray[i] = true;
                        var mInit = typeof(AchievementsManager).GetMethod("InitUIUnlockablesCreation", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        if (mInit != null) mInit.Invoke(am, null);
                    }
                    if (am != null && am.evtsTkns != null)
                    {
                        for (int i = 0; i < am.evtsTkns.Length; i++)
                        {
                            if (am.evtsTkns[i] < 10) am.AddToken(i, 50);
                        }
                    }
                }
            }
            catch (Exception) { }
        }

        public static void ToggleDestroyMode()
        {
            destroyMode = !destroyMode;
            if (!destroyMode) ClearDestroyHighlight();
            Notify.Send(destroyMode ? "Mode Destroy ON [Clic Gauche = Detruire | F5]" : "Mode Destroy OFF", Notify.NotificationType.Info);
        }

        private static void ClearDestroyHighlight()
        {
            if (activeDestroyHighlight != null)
            {
                try { activeDestroyHighlight.highlighted = false; } catch (Exception) { }
                activeDestroyHighlight = null;
            }
            lastDestroyTarget = null;
            lastDestroyParentIdx = -1;
            lastDestroyChildIdx = -1;
        }

        private static void ApplyBlueHighlight(GameObject target)
        {
            if (target == null) return;
            try
            {
                var he = target.GetComponent<HighlightPlus.HighlightEffect>();
                if (he == null) he = target.AddComponent<HighlightPlus.HighlightEffect>();
                he.outline = 1f;
                he.outlineColor = new Color(0f, 0.78f, 1f, 1f);
                he.glow = 1.25f;
                he.glowHQColor = new Color(0f, 0.72f, 1f, 1f);
                he.highlighted = true;
                activeDestroyHighlight = he;
            }
            catch (Exception) { }
        }

        private void UpdateDestroyMode()
        {
            if (!destroyMode)
            {
                if (lastDestroyTarget != null || activeDestroyHighlight != null) ClearDestroyHighlight();
                return;
            }

            Camera cam = Camera.main;
            if (cam == null) return;

            GameObject newTarget = null;
            int newParentIdx = -1;
            int newChildIdx = -1;

            RaycastHit hit;
            if (Physics.Raycast(cam.transform.position, cam.transform.forward, out hit, 12f, ~0, QueryTriggerInteraction.Ignore) && hit.collider != null)
            {
                Transform tr = hit.collider.transform;

                // 1. Check DemolishableManager pillars/walls first
                GameObject gdm = GameObject.Find("GameDataManager");
                DemolishableManager dm = gdm != null ? gdm.GetComponent<DemolishableManager>() : null;
                if (dm != null && dm.demolishableParentRootOBJ != null)
                {
                    Transform root = dm.demolishableParentRootOBJ.transform;
                    if (tr.IsChildOf(root))
                    {
                        for (int i = 0; i < root.childCount; i++)
                        {
                            Transform group = root.GetChild(i);
                            if (tr.IsChildOf(group))
                            {
                                for (int j = 0; j < group.childCount; j++)
                                {
                                    Transform item = group.GetChild(j);
                                    if (tr == item || tr.IsChildOf(item))
                                    {
                                        newTarget = item.gameObject;
                                        newParentIdx = i;
                                        newChildIdx = j;
                                        break;
                                    }
                                }
                                break;
                            }
                        }
                    }
                }

                // 2. Otherwise check shelves, fridges, checkouts, boxes, props (NetworkIdentity)
                if (newTarget == null)
                {
                    Data_Container dc = tr.GetComponentInParent<Data_Container>();
                    if (dc != null)
                    {
                        newTarget = dc.gameObject;
                    }
                    else
                    {
                        BoxData box = tr.GetComponentInParent<BoxData>();
                        if (box != null)
                        {
                            newTarget = box.gameObject;
                        }
                        else
                        {
                            Mirror.NetworkIdentity ni = tr.GetComponentInParent<Mirror.NetworkIdentity>();
                            if (ni != null &&
                                ni.GetComponent<PlayerObjectController>() == null &&
                                ni.GetComponent<NPC_Info>() == null &&
                                !ni.gameObject.name.Contains("GameDataManager"))
                            {
                                newTarget = ni.gameObject;
                            }
                        }
                    }
                }
            }

            if (newTarget != lastDestroyTarget)
            {
                ClearDestroyHighlight();
                lastDestroyTarget = newTarget;
                lastDestroyParentIdx = newParentIdx;
                lastDestroyChildIdx = newChildIdx;
                if (newTarget != null) ApplyBlueHighlight(newTarget);
            }

            if (lastDestroyTarget != null && !showGUI && !Cursor.visible && Input.GetMouseButtonDown(0))
            {
                try
                {
                    if (lastDestroyParentIdx >= 0 && lastDestroyChildIdx >= 0)
                    {
                        GameObject gdm = GameObject.Find("GameDataManager");
                        DemolishableManager dm = gdm != null ? gdm.GetComponent<DemolishableManager>() : null;
                        GameData gd = gdm != null ? gdm.GetComponent<GameData>() : null;
                        if (dm != null)
                        {
                            dm.CmdDemolishItem(lastDestroyParentIdx, lastDestroyChildIdx);
                            if (gd != null && dm.demolishingCosts != null && lastDestroyParentIdx < dm.demolishingCosts.Length && dm.demolishingCosts[lastDestroyParentIdx] > 0f)
                            {
                                gd.CmdAlterFundsWithoutExperience(dm.demolishingCosts[lastDestroyParentIdx]);
                            }
                            Notify.Send("Pilier / mur détruit gratuitement !", Notify.NotificationType.Success);
                        }
                    }
                    else
                    {
                        Mods.DeleteObject(lastDestroyTarget, true);
                        Notify.Send("Objet détruit !", Notify.NotificationType.Success);
                    }
                    ClearDestroyHighlight();
                }
                catch (Exception) { }
            }
        }

        void Update()
        {
            menuTitle = menuName + " v" + PluginInfo.Version + " - FPS: " + Mathf.Ceil(1f / Time.unscaledDeltaTime).ToString() + "  |  [F1] Menu  [F2] Curseur  [F3] Fly  [F6] Reload";
            AutoUpdater.Tick();

            if (Input.GetKeyDown(KeyCode.F3))
            {
                ToggleFly();
            }

            try
            {
                if (flyMode && FirstPersonController.Instance != null)
                {
                    if (!savedGravity.HasValue) savedGravity = FirstPersonController.Instance.Gravity;
                    FirstPersonController.Instance.Gravity = 0f;
                    float vVel = 0f;
                    if (Input.GetKey(KeyCode.Space)) vVel = flySpeed;
                    else if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C)) vVel = -flySpeed;
                    if (verticalVelField != null) verticalVelField.SetValue(FirstPersonController.Instance, vVel);
                }
                if (freezeTime)
                {
                    GameObject gdm = GameObject.Find("GameDataManager");
                    GameData gd = gdm != null ? gdm.GetComponent<GameData>() : null;
                    if (gd != null) gd.timeFactor = 0f;
                }
                if (customEmployeeSpeed)
                {
                    if (Time.unscaledTime - lastEmpSpeedTick > 0.5f)
                    {
                        lastEmpSpeedTick = Time.unscaledTime;
                        ApplyEmployeeSpeed(employeeSpeedMult);
                    }
                    wasCustomEmployeeSpeed = true;
                }
                else if (wasCustomEmployeeSpeed)
                {
                    ApplyEmployeeSpeed(1f);
                    wasCustomEmployeeSpeed = false;
                }
                if (customPlayerSpeed && FirstPersonController.Instance != null)
                {
                    FirstPersonController.Instance.MoveSpeed = 5f * playerSpeedMult;
                    FirstPersonController.Instance.SprintSpeed = 10f * playerSpeedMult;
                    wasCustomPlayerSpeed = true;
                }
                else if (wasCustomPlayerSpeed && FirstPersonController.Instance != null)
                {
                    FirstPersonController.Instance.MoveSpeed = 5f;
                    FirstPersonController.Instance.SprintSpeed = 10f;
                    wasCustomPlayerSpeed = false;
                }
                if (customPlayerJump && FirstPersonController.Instance != null)
                {
                    FirstPersonController.Instance.JumpHeight = 1.2f * playerJumpMult;
                    wasCustomPlayerJump = true;
                }
                else if (wasCustomPlayerJump && FirstPersonController.Instance != null)
                {
                    FirstPersonController.Instance.JumpHeight = 1.2f;
                    wasCustomPlayerJump = false;
                }

                if ((autoAntiThief || autoRepairCheckouts) && Time.time - lastAutoTickTime > 1.0f)
                {
                    lastAutoTickTime = Time.time;
                    if (autoAntiThief) RecoverAllStolen();
                    if (autoRepairCheckouts) RepairAllCheckouts();
                }

                if (Time.unscaledTime - lastChatCheck > 0.25f)
                {
                    lastChatCheck = Time.unscaledTime;
                    TrimChatMessages(10);
                }
                if (Time.unscaledTime - lastSaveTick > 3.0f)
                {
                    lastSaveTick = Time.unscaledTime;
                    SaveSettings();
                }
            }
            catch (Exception) { }

            // Keybinds
            if (Input.GetKeyDown(KeyCode.F1))
            {
                showGUI = !showGUI;
            }

            if (Input.GetKeyDown(KeyCode.F5))
            {
                ToggleDestroyMode();
            }

            UpdateDestroyMode();

            if (Input.GetKeyDown(KeyCode.F2))
            {
                if (!Cursor.visible)
                {
                    Cursor.visible = true;
                    Cursor.lockState = CursorLockMode.None;
                }
                else
                {
                    Cursor.visible = false;
                    Cursor.lockState = CursorLockMode.Locked;
                }
            }

            /*
            if (Mathf.Ceil(1f / Time.unscaledDeltaTime) < 10)
            {
                antiCrash = true;
            }
            */

            if (waterBoxSpammer)
            {
                GameObject gameDataManager = GameObject.Find("GameDataManager");

                ManagerBlackboard managerBlackboard = gameDataManager.GetComponent<ManagerBlackboard>();

                /*
                managerBlackboard.AddShoppingListProduct(1, 0.0000000000000000000001f);
                managerBlackboard.BuyCargo();
                */

                GameObject playerObject = GameObject.Find("LocalGamePlayer");

                Vector3 playerPosition = playerObject.transform.position;

                Vector3 spawnPosition = new Vector3(playerPosition.x + 2f, playerPosition.y, playerPosition.z);

                for (int i = 0; i < 15; i++)
                {
                    managerBlackboard.CmdSpawnBoxFromPlayer(spawnPosition, 1, 999999999, 1f);
                }
            }

            if (perkSpam)
            {
                GameObject gameDataManager = GameObject.Find("GameDataManager");

                ManagerBlackboard managerBlackboard = gameDataManager.GetComponent<ManagerBlackboard>();

                UpgradesManager upgradesManager = gameDataManager.GetComponent<UpgradesManager>();

                GameData gameData = gameDataManager.GetComponent<GameData>();

                int i = 0;
                foreach (bool boolCool in upgradesManager.extraUpgrades)
                {
                    upgradesManager.CmdAcquirePerk(i, 0);
                    i += 1;
                    upgradesManager.extraUpgrades[i] = false;
                }
            }

            if (employeeSpam)
            {
                GameObject gameDataManager = GameObject.Find("GameDataManager");

                ManagerBlackboard managerBlackboard = gameDataManager.GetComponent<ManagerBlackboard>();

                UpgradesManager upgradesManager = gameDataManager.GetComponent<UpgradesManager>();

                GameData gameData = gameDataManager.GetComponent<GameData>();

                upgradesManager.CmdAcquirePerk(1, 0);
                upgradesManager.extraUpgrades[1] = false;
            }

            if (everyBoxSpam)
            {
                GameObject gameDataManager = GameObject.Find("GameDataManager");

                ManagerBlackboard managerBlackboard = gameDataManager.GetComponent<ManagerBlackboard>();

                /*
                managerBlackboard.AddShoppingListProduct(1, 0.0000000000000000000001f);
                managerBlackboard.BuyCargo();
                */

                GameObject playerObject = GameObject.Find("LocalGamePlayer");

                Vector3 playerPosition = playerObject.transform.position;

                Vector3 spawnPosition = new Vector3(playerPosition.x + 2f, playerPosition.y, playerPosition.z);

                for (int i = 0; i < 250; i++)
                    if (everyBoxSpam)
                    {
                        managerBlackboard.CmdSpawnBoxFromPlayer(spawnPosition, i, 999999999, 1f);
                    }
                    else
                    {
                        break;
                    }
            }

            if (spamPushOthers)
            {
                PlayerNetwork[] allPlayers = FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None);

                foreach (PlayerNetwork player in allPlayers)
                {
                    if (!player.isLocalPlayer)
                    {
                        Vector3 pushDirection = new Vector3(100, 100, 100);

                        Mods.PushPlayer(player, pushDirection);
                    }
                }
            }

            if (spamPush)
            {
                PlayerNetwork[] allPlayers = FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None);

                foreach (PlayerNetwork player in allPlayers)
                {
                    Vector3 pushDirection = new Vector3(100, 100, 100);

                    Mods.PushPlayer(player, pushDirection);
                }
            }

            if (moneySpam)
            {
                GameObject gameDataManager = GameObject.Find("GameDataManager");

                GameData gameData = gameDataManager.GetComponent<GameData>();

                gameData.CmdAlterFundsWithoutExperience(moneyAdd);
            }

            if (messageSpam)
            {
                // Find the GameObject
                GameObject localPlayer = GameObject.Find("LocalGamePlayer");

                PlayerObjectController playerObjectController = localPlayer.GetComponent<PlayerObjectController>();

                for (int i = 0; i < 15; i++)
                {
                    playerObjectController.SendChatMsg(messageString);
                }
            }

            if (autoCheckout)
            {
                // Find all objects with the PlayerNetwork component
                ProductCheckoutSpawn[] allProducts = FindObjectsByType<ProductCheckoutSpawn>(FindObjectsSortMode.None);

                foreach (ProductCheckoutSpawn product in allProducts)
                {
                    product.CmdAddProductValueToCheckout();
                }

                // Find all objects with the PlayerNetwork component
                Data_Container[] allCheckouts = FindObjectsByType<Data_Container>(FindObjectsSortMode.None);

                foreach (Data_Container checkout in allCheckouts)
                {
                    try
                    {
                        if (checkout.productsLeft == 0 && checkout.currentNPC != null)
                        {
                            //checkout.CmdActivateCreditCardMethod();
                            checkout.CmdReceivePayment(checkout.currentAmountToReturn);
                        } 
                    }catch (Exception){}
                    //checkout.CmdActivateCashMethod(checkout.);
                    //checkout.CmdActivateCreditCardMethod();
                    
                }
            }

            if (coolHeckerButton)
            {
                // Find the GameObject
                GameObject localPlayer = GameObject.Find("LocalGamePlayer");

                PlayerNetwork[] allPlayers = FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None);

                PlayerObjectController playerObjectController = localPlayer.GetComponent<PlayerObjectController>();

                GameObject gameDataManager = GameObject.Find("GameDataManager");

                GameData gameData = gameDataManager.GetComponent<GameData>();
                NetworkSpawner networkSpawner = gameDataManager.GetComponent<NetworkSpawner>();
                UpgradesManager upgradesManager = gameDataManager.GetComponent<UpgradesManager>();
                ManagerBlackboard managerBlackboard = gameDataManager.GetComponent<ManagerBlackboard>();

                Mods.SetPlayerName("HACKED");

                foreach (PlayerNetwork player in allPlayers)
                {
                    Vector3 playerPosition = player.gameObject.transform.position;

                    Vector3 spawnPosition = new Vector3(playerPosition.x + 2f, playerPosition.y, playerPosition.z);

                    managerBlackboard.CmdSpawnBoxFromPlayer(spawnPosition, 1, 999999999, 1f);

                    Vector3 pushDirection = new Vector3(0, 0, 0);

                    Mods.PushPlayer(player, pushDirection);

                    // Find all objects with the PlayerNetwork component
                    NPC_Info[] allNPCs = FindObjectsByType<NPC_Info>(FindObjectsSortMode.None);

                    foreach (NPC_Info npc in allNPCs)
                    {
                        npc.CmdAnimationPlay(0);
                    }
                }

                for (int i = 0; i < 15; i++)
                {
                    playerObjectController.SendChatMsg("GET HACKED DIA MENU ON TOP");
                }

                gameData.CmdAlterFundsWithoutExperience(-10000000000f);
                networkSpawner.CmdSetSupermarketText("HACKEDBOZO");
                networkSpawner.CmdSetSupermarketColor(Color.red);

                for (int i = 0; i < 1000; i++)
                {
                    upgradesManager.CmdAcquirePerk(i, 999999999);
                }

                // Find all objects with the PlayerNetwork component
                ProductCheckoutSpawn[] allProducts = FindObjectsByType<ProductCheckoutSpawn>(FindObjectsSortMode.None);

                foreach (ProductCheckoutSpawn product in allProducts)
                {
                    product.CmdAddProductValueToCheckout();
                }

                // Find all objects with the PlayerNetwork component
                Data_Container[] allCheckouts = FindObjectsByType<Data_Container>(FindObjectsSortMode.None);

                foreach (Data_Container checkout in allCheckouts)
                {
                    //checkout.CmdActivateCashMethod(checkout.);
                    //checkout.CmdActivateCreditCardMethod();
                    if (checkout.productsLeft == 0 && checkout.currentNPC != null)
                    {
                        try
                        {
                            checkout.CmdReceivePayment(checkout.currentAmountToReturn);
                        } catch (Exception){}
                    }
                }

                Vector3 SpawnPosition = new Vector3(float.NaN, float.NaN, float.NaN);

                /*
                Data_Container[] checkouts = FindObjectsByType<Data_Container>();

                foreach (Data_Container checkout in checkouts)
                {
                    Mods.MoveObject(checkout.gameObject, SpawnPosition);
                }
                */

                BuildableInfo[] buildables = FindObjectsByType<BuildableInfo>(FindObjectsSortMode.None);

                foreach (BuildableInfo buildable in buildables)
                {
                    Mods.MoveObject(buildable.gameObject, SpawnPosition);
                }

                NPC_Info[] npcs = FindObjectsByType<NPC_Info>(FindObjectsSortMode.None);

                foreach (NPC_Info npc in npcs)
                {
                    Mods.MoveObject(npc.gameObject, SpawnPosition);
                }
            }

            if (disableOthersMovement)
            {
                PlayerNetwork[] allPlayers = FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None);

                foreach (PlayerNetwork player in allPlayers)
                {
                    if (!player.isLocalPlayer)
                    {
                        Vector3 pushDirection = new Vector3(0, 0, 0);

                        Mods.PushPlayer(player, pushDirection);
                    }
                }
            }

            if (disableMovement)
            {
                PlayerNetwork[] allPlayers = FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None);

                foreach (PlayerNetwork player in allPlayers)
                {
                    Vector3 pushDirection = new Vector3(0, 0, 0);

                    Mods.PushPlayer(player, pushDirection);
                }
            }

            if (randomBoxSpam)
            {
                // Find the GameObject
                GameObject localPlayer = GameObject.Find("LocalGamePlayer");

                PlayerNetwork[] allPlayers = FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None);

                PlayerObjectController playerObjectController = localPlayer.GetComponent<PlayerObjectController>();

                GameObject gameDataManager = GameObject.Find("GameDataManager");

                GameData gameData = gameDataManager.GetComponent<GameData>();
                NetworkSpawner networkSpawner = gameDataManager.GetComponent<NetworkSpawner>();
                UpgradesManager upgradesManager = gameDataManager.GetComponent<UpgradesManager>();
                ManagerBlackboard managerBlackboard = gameDataManager.GetComponent<ManagerBlackboard>();

                foreach (PlayerNetwork player in allPlayers)
                {
                    for (int i = 0; i < 15; i++)
                    {
                        Vector3 playerPosition = player.gameObject.transform.position;

                        Vector3 spawnPosition = new Vector3(playerPosition.x + 2f, playerPosition.y, playerPosition.z);

                        managerBlackboard.CmdSpawnBoxFromPlayer(spawnPosition, 1, 999999999, 1f);
                    }
                }
            }

            if (antiTheft)
            {
                // Find all objects with the PlayerNetwork component
                NPC_Info[] allNPCs = FindObjectsByType<NPC_Info>(FindObjectsSortMode.None);
                StolenProductSpawn[] allCheckouts = FindObjectsByType<StolenProductSpawn>(FindObjectsSortMode.None);

                foreach (NPC_Info npc in allNPCs)
                {
                    AntiTheftBehaviour antiTheftBehaviour = new AntiTheftBehaviour();

                    antiTheftBehaviour.CheckThief(npc.gameObject);

                    if (npc.isAThief || npc.thiefFleeing || npc.productsIDCarrying.Count > 0)
                    {
                        npc.CmdAnimationPlay(0);
                    }
                }

                foreach (StolenProductSpawn checkout in allCheckouts)
                {
                    checkout.CmdRecoverStolenProduct();
                }
            }

            if (spamHitNPCs)
            {
                // Find all objects with the PlayerNetwork component
                NPC_Info[] allNPCs = FindObjectsByType<NPC_Info>(FindObjectsSortMode.None);

                foreach (NPC_Info npc in allNPCs)
                {
                    npc.CmdAnimationPlay(0);
                }
            }

            if (instantCrasher)
            {
                PlayerNetwork[] allPlayers = FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None);
                GameObject gameDataManager = GameObject.Find("GameDataManager");

                ManagerBlackboard managerBlackboard = gameDataManager.GetComponent<ManagerBlackboard>();

                /*
                managerBlackboard.AddShoppingListProduct(1, 0.0000000000000000000001f);
                managerBlackboard.BuyCargo();
                */

                foreach (PlayerNetwork player in allPlayers)
                {
                    Vector3 playerPosition = player.gameObject.transform.position;

                    Vector3 spawnPosition = new Vector3(playerPosition.x + 2f, playerPosition.y, playerPosition.z);

                    for (int i = 0; i < 175; i++)
                        if (instantCrasher)
                        {
                            managerBlackboard.CmdSpawnBoxFromPlayer(spawnPosition, i, 999999999, 1f);
                        }
                        else
                        {
                            break;
                        }
                }
            }

            if (boxLagger) // shout out to 4bx9 for setting up the method
            {
                GameObject g = GameObject.Find("GameDataManager");

                ManagerBlackboard m = g.GetComponent<ManagerBlackboard>();

                Vector3 pp = new Vector3(float.NaN, float.NaN, float.NaN);

                for (int i = 0; i < 175; i++)
                {
                    m.CmdSpawnBoxFromPlayer(pp, i, int.MaxValue, float.NaN);
                    m.CmdSpawnBoxFromPlayer(pp, i, int.MaxValue, float.NaN);
                    m.CmdSpawnBoxFromPlayer(pp, i, int.MaxValue, float.NaN);
                }
            }

            if (antiCrash)
            {
                GameObject playerObject = GameObject.Find("LocalGamePlayer");
                BoxData[] allBoxes = FindObjectsByType<BoxData>(FindObjectsSortMode.None);

                // Box Based Crasher Reducer
                foreach (BoxData box in allBoxes)
                {
                    box.gameObject.SetActive(false);
                }

                // Chat Based Crasher Ruducer
                GameObject chatObject = GameObject.Find("GameCanvas/ChatContainer");

                if (chatObject != null && chatObject.activeSelf)
                {
                    chatObject.SetActive(false);
                }

                // Position Based Crashers Reduced
                if (!float.IsNaN(playerObject.transform.position.x) &&
                    !float.IsNaN(playerObject.transform.position.y) &&
                    !float.IsNaN(playerObject.transform.position.z) && playerObject.transform.position.x < 10000f &&
                    playerObject.transform.position.y < 10000f && playerObject.transform.position.z < 10000f &&
                    !float.IsInfinity(playerObject.transform.position.x) &&
                    !float.IsInfinity(playerObject.transform.position.y) &&
                    !float.IsInfinity(playerObject.transform.position.z))
                {
                    lastPlayerPosition = playerObject.transform.position;
                }
                else
                {
                    Mods.MoveObject(playerObject, lastPlayerPosition);
                }

                // NaN Gameobject based
                GameObject[] allObjects = FindObjectsByType<GameObject>(FindObjectsSortMode.None);
                bool nanFound = false;

                if (nanFound && Time.time - antiCrashGameObjectTime >= antiCrashGameObjectDelay)
                {
                    foreach (GameObject coolObject in allObjects)
                    {
                        if (coolObject != null || coolObject.activeInHierarchy &&
                            coolObject.GetComponent<FirstPersonController>())
                        {
                            Vector3 position = coolObject.transform.position;

                            if (float.IsNaN(position.x) || float.IsNaN(position.y) || float.IsNaN(position.z) ||
                                float.IsInfinity(position.x) || float.IsInfinity(position.y) ||
                                float.IsInfinity(position.z))
                            {
                                coolObject.SetActive(false);
                            }
                        }
                    }

                    antiCrashGameObjectTime = -1f;
                }
                else if (!nanFound)
                {
                    antiCrashGameObjectTime = -1f;
                }



                // Debris Crash Reducer
                DemolishDebrisControl[] debrises = FindObjectsByType<DemolishDebrisControl>(FindObjectsSortMode.None);

                foreach (DemolishDebrisControl debis in debrises)
                {
                    GameObject debrisObject = debis.gameObject;

                    debrisObject.SetActive(false);
                }

                if (!finishedAntiCrash)
                {
                    // Boost the FPS with crap graphics
                    //FPSBoostCrap.FPSBoost();
                    //FPSBoostCrap.fpsBoost = false;

                    finishedAntiCrash = true;
                }
            }
            else
            {
                if (finishedAntiCrash)
                {
                    // Turns back on the chat
                    GameObject chatObject = GameObject.Find("GameCanvas/ChatContainer");

                    chatObject.SetActive(true);

                    // Decrapify the graphics
                    //FPSBoostCrap.FPSBoost();
                    //FPSBoostCrap.fpsBoost = true;

                    finishedAntiCrash = false;
                }
            }

            if (classicBoxSpam)
            {
                GameObject gameDataManager = GameObject.Find("GameDataManager");
                ManagerBlackboard managerBlackboard = gameDataManager.GetComponent<ManagerBlackboard>();

                managerBlackboard.AddShoppingListProduct(1, 0.0000000000000000000001f);
                managerBlackboard.BuyCargo();
            }

            if (airJump)
            {
                if (!Input.GetKeyDown(KeyCode.LeftControl))
                {
                    FirstPersonController.Instance.Grounded = true;
                }
            }

            if (becomeHost)
            {
                GameObject localPlayer = GameObject.Find("LocalGamePlayer");

                FieldInfo activeField =
                    typeof(NetworkServer).GetField("active", BindingFlags.NonPublic | BindingFlags.Static);
                activeField.SetValue(null, true);

                PlayerNetwork playerNetwork = localPlayer.GetComponent<PlayerNetwork>();

                Traverse.Create(playerNetwork).Field("isOwned").SetValue(true);
                Traverse.Create(playerNetwork).Field("isServer").SetValue(true);
                Traverse.Create(playerNetwork).Field("authority").SetValue(true);

                PlayerPermissions playerPermissions = localPlayer.GetComponent<PlayerPermissions>();

                Traverse.Create(playerPermissions).Field("isOwned").SetValue(true);
                Traverse.Create(playerPermissions).Field("isServer").SetValue(true);
                Traverse.Create(playerPermissions).Field("authority").SetValue(true);
            }

            if (speedBoost)
            {
                if (!finishedSpeedBoost)
                {
                    FirstPersonController.Instance.MoveSpeed = 20f;
                    FirstPersonController.Instance.SprintSpeed = 40f;
                    FirstPersonController.Instance.CrouchSpeed = 16f;

                    finishedSpeedBoost = true;
                }
            }
            else
            {
                if (finishedSpeedBoost)
                {
                    FirstPersonController.Instance.MoveSpeed = 5f;
                    FirstPersonController.Instance.SprintSpeed = 10f;
                    FirstPersonController.Instance.CrouchSpeed = 4f;

                    finishedSpeedBoost = false;
                }
            }

            if (jumpBoost)
            {
                if (!finishedJumpBoost)
                {
                    FirstPersonController.Instance.JumpHeight = 5f;

                    finishedJumpBoost = true;
                }
            }
            else
            {
                if (finishedJumpBoost)
                {
                    FirstPersonController.Instance.JumpHeight = 1.2f;

                    finishedJumpBoost = false;
                }
            }

            if (noJumpDelay)
            {
                if (!finishedNoJumpDelay)
                {
                    FirstPersonController.Instance.JumpTimeout = 0f;

                    finishedNoJumpDelay = true;
                }
            }
            else
            {
                if (finishedNoJumpDelay)
                {
                    FirstPersonController.Instance.JumpTimeout = 0.1f;
                }
            }

            if (messageCrasher)
            {
                // Find the GameObject
                GameObject localPlayer = GameObject.Find("LocalGamePlayer");

                PlayerObjectController playerObjectController = localPlayer.GetComponent<PlayerObjectController>();

                for (int i = 0; i < 500; i++)
                {
                    playerObjectController.SendChatMsg(messageString);
                }
            }

            if (ascendAll)
            {
                foreach (PlayerNetwork player in FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None))
                {
                    Mods.MoveObject(player.gameObject,
                        new Vector3(player.gameObject.transform.position.x, player.gameObject.transform.position.y + 5f,
                            player.gameObject.transform.position.z));
                }
            }

            if (ascendOthers)
            {
                foreach (PlayerNetwork player in FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None))
                {
                    if (!player.isLocalPlayer)
                    {
                        Mods.MoveObject(player.gameObject,
                            new Vector3(player.gameObject.transform.position.x,
                                player.gameObject.transform.position.y + 5f, player.gameObject.transform.position.z));
                    }
                }
            }

            if (idBasedBoxSpam)
            {
                GameObject gameDataManager = GameObject.Find("GameDataManager");

                ManagerBlackboard managerBlackboard = gameDataManager.GetComponent<ManagerBlackboard>();

                GameObject playerObject = GameObject.Find("LocalGamePlayer");

                Vector3 playerPosition = playerObject.transform.position;

                Vector3 spawnPosition = new Vector3(playerPosition.x + 2f, playerPosition.y, playerPosition.z);

                for (int i = 0; i < 15; i++)
                {
                    managerBlackboard.CmdSpawnBoxFromPlayer(spawnPosition, productID, 999999999, 1f);
                }
            }

            if (idBasedBoxSpamEverywhere)
            {
                GameObject gameDataManager = GameObject.Find("GameDataManager");

                ManagerBlackboard managerBlackboard = gameDataManager.GetComponent<ManagerBlackboard>();

                for (int i = 0; i < 15; i++)
                {
                    foreach (PlayerNetwork player in FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None))
                    {
                        Vector3 spawnPosition = new Vector3(player.transform.position.x + 2f,
                            player.transform.position.y, player.transform.position.z);

                        managerBlackboard.CmdSpawnBoxFromPlayer(spawnPosition, productID, 999999999, 1f);
                    }
                }
            }

            if (ascentTarget)
            {
                Mods.MoveObject(selectedPlayer.gameObject,
                    new Vector3(selectedPlayer.gameObject.transform.position.x,
                        selectedPlayer.gameObject.transform.position.y + 5f,
                        selectedPlayer.gameObject.transform.position.z));
            }

            if (waterSpammerPlayerSelected)
            {
                GameObject gameDataManager = GameObject.Find("GameDataManager");

                ManagerBlackboard managerBlackboard = gameDataManager.GetComponent<ManagerBlackboard>();

                Vector3 playerPosition = selectedPlayer.gameObject.transform.position;

                for (int i = 0; i < 15; i++)
                {
                    Vector3 spawnPosition = new Vector3(playerPosition.x + 2f, playerPosition.y, playerPosition.z);

                    managerBlackboard.CmdSpawnBoxFromPlayer(spawnPosition, 1, 999999999, 1f);
                }
            }
            
            if (theHolding)
            {
                foreach (PlayerNetwork player in FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None))
                {
                    Mods.MoveObject(player.gameObject, new Vector3(-15, 15, -20));
                }
            }

            if (theHoldingOthers)
            {
                foreach (PlayerNetwork player in FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None))
                {
                    if (!player.isLocalPlayer)
                    {
                        Mods.MoveObject(player.gameObject, new Vector3(-15, 15, -20));
                    }
                }
            }

            if (theHoldingPlayerSelected)
            {
                Mods.MoveObject(selectedPlayer.gameObject, new Vector3(-15, 15, -20));
            }

            if (checkoutSpaz)
            {
                foreach (Data_Container checkout in FindObjectsByType<Data_Container>(FindObjectsSortMode.None))
                {
                    try
                    {
                        if (checkout.gameObject.name.ToLower().Contains("checkout") && !checkout.gameObject.name.ToLower().Contains("selfcheckout") )
                        {
                            checkout.CmdCloseCheckout();
                        }
                    } catch (Exception) {}
                }
            }

            if (spamHitSelected)
            {
                Vector3 pushDirection = new Vector3(100, 100, 100);
                
                Mods.PushPlayer(selectedPlayer, pushDirection);
            }
            
            if (disableMovementSelected)
            {
                Vector3 pushDirection = new Vector3(0, 0, 0);
                
                Mods.PushPlayer(selectedPlayer, pushDirection);
            }

            if (freeDestruction)
            {
                GameObject gameDataManager = GameObject.Find("GameDataManager");

                DemolishableManager demolishableManager = gameDataManager.GetComponent<DemolishableManager>();

                for (int i = 0; i < demolishableManager.demolishableValues.Length; i++)
                {
                    demolishableManager.demolishingCosts[i] = 0f;
                }
            }
            
            if (nothingSpammer)
            {
                GameObject gameDataManager = GameObject.Find("GameDataManager");

                ManagerBlackboard managerBlackboard = gameDataManager.GetComponent<ManagerBlackboard>();

                for (int i = 0; i < 15; i++)
                {
                    managerBlackboard.CmdSpawnBoxEmpty();
                }
            }

            if (priceSpaz)
            {
                for (int i = 0; i < 290; i++)
                {
                    try
                    {
                        ProductListing.Instance.CmdUpdateProductPrice(i, (float)(new Random().NextDouble() * (0f - 100000000000000f) + 0f));
                    }
                    catch (Exception)
                    {
                        
                    }
                }
            }
        }
    }
}