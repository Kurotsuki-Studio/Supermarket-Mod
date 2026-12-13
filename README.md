# 🛒 Supermarket Together — Mod Menu

![License](https://img.shields.io/badge/License-GPL--3.0-blue.svg)
![Game](https://img.shields.io/badge/Game-Supermarket%20Together-green.svg)
![BepInEx](https://img.shields.io/badge/BepInEx-5.4.23.2%20x64-orange.svg)
![Hot Reload](https://img.shields.io/badge/ScriptEngine-Hot--Reload-purple.svg)

Mod Menu complet pour **Supermarket Together**, développé et maintenu par **Kurotsuki-Studio** (basé sur *Project Dia* / `SupermarketTogetherKacker`).  
Il inclut un installateur automatique clé en main, le rechargement à chaud (*Hot-Reload*) via **ScriptEngine**, ainsi qu'un large éventail de fonctionnalités pour la gestion du magasin, le serveur, les PNJ, les performances et le débogage.

---

## 📋 Prérequis

- **Windows** (64-bit)
- **Supermarket Together** (Steam)
- **BepInEx 5.4.23.2 (x64)** *(installé automatiquement par le script)*
- **ScriptEngine r11.2** *(installé automatiquement par le script)*

---

## ⚡ Installation rapide (Recommandée)

Le script [`dist/install.ps1`](dist/install.ps1) s'occupe de tout automatiquement sans laisser de fichiers temporaires.

### Option 1 : Via PowerShell

Ouvrez **PowerShell** et exécutez la commande suivante :

```powershell
irm https://raw.githubusercontent.com/Kurotsuki-Studio/Supermarket-Mod/main/dist/install.ps1 | iex
```

### Option 2 : Via CMD (Invite de commandes)

Ouvrez l'**Invite de commandes (`cmd`)** et exécutez la commande suivante :

```cmd
powershell -NoProfile -ExecutionPolicy Bypass -Command "irm https://raw.githubusercontent.com/Kurotsuki-Studio/Supermarket-Mod/main/dist/install.ps1 | iex"
```

### Que fait le script automatiquement ?
1. **Détecte le dossier du jeu** automatiquement via le registre Windows, `libraryfolders.vdf` et les emplacements Steam courants (ou vous demande le chemin si introuvable).
2. **Installe BepInEx x64 (`v5.4.23.2`)** s'il n'est pas déjà présent.
3. **Installe ScriptEngine (`r11.2`)** dans `BepInEx/plugins/` pour permettre le chargement et le rechargement à chaud.
4. **Configure automatiquement** :
   - `doorstop_config.ini` (`enabled = true`)
   - `BepInEx/config/com.bepis.bepinex.scriptengine.cfg` (`LoadOnStart = true`, `EnableFileSystemWatcher = true`, `ReloadKey = F6`)
   - `BepInEx/config/BepInEx.cfg` (`HideManagerGameObject = true`)
5. **Télécharge la dernière version du mod** (`SupermarketTogetherKacker.dll`, `SupermarketTogetherKacker.pdb` et `ai_model.bin`) dans `BepInEx/scripts/`.
6. **Nettoie** tous les fichiers temporaires à la fin de l'installation.

> **Note :** Vous pouvez également relancer cette commande à tout moment pour mettre à jour le mod vers la dernière version, ou utiliser [`dist/install_mod.bat`](dist/install_mod.bat).

---

## 🛠️ Installation manuelle

Si vous préférez tout installer vous-même :

1. Téléchargez **[BepInEx v5.4.23.2 (win_x64)](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.2/BepInEx_win_x64_5.4.23.2.zip)** et extrayez son contenu à la racine du dossier du jeu (là où se trouve `Supermarket Together.exe`).
2. Téléchargez **[ScriptEngine r11.2](https://github.com/BepInEx/BepInEx.Debug/releases/download/r11.2/ScriptEngine_r11.2.zip)** et placez `ScriptEngine.dll` dans `BepInEx/plugins/`.
3. Créez le dossier `BepInEx/scripts/` s'il n'existe pas encore.
4. Téléchargez les fichiers depuis le dossier [`dist/`](dist/) de ce dépôt et placez-les dans `BepInEx/scripts/` :
   - `SupermarketTogetherKacker.dll`
   - `SupermarketTogetherKacker.pdb`
   - `ai_model.bin`
5. Lancez **Supermarket Together**.

---

## ⌨️ Raccourcis clavier

| Touche | Action |
| :---: | :--- |
| **`F1`** | Ouvrir / fermer le Mod Menu |
| **`F2`** | Activer / libérer le curseur |
| **`F3`** | Activer / désactiver le mode **Fly** |
| **`F6`** | Recharger le mod à chaud (**Reload** via ScriptEngine) |

---

## ✨ Fonctionnalités

### 🏪 Market Mods (Magasin)
- **Open Market** : Ouvrir le magasin
- **Close Market** : Fermer le magasin (fermeture normale)
- **Free Expansion** : Agrandissement gratuit du magasin
- **Free Storage** : Agrandissement gratuit du stockage
- **Lots of Water** : Générateur serveur de cartons d'eau
- **Lots of Everything** : Fait apparaître une grande quantité de produits *(peut provoquer des ralentissements)*

### 💰 Stat Mods (Statistiques)
- **Add Money** : Ajouter de l'argent
- **Spam Add Money** : Ajout continu d'argent
- **Add Points** : Ajouter des points de compétence

### 🗺️ Map Mods (Carte)
- **Disable Barrier** : Désactiver les barrières de la carte
- **Become Cool** : Débloquer l'accès à la salle DLC
- **No Jail** : Désactiver la prison

### 🌐 Server Mods (Serveur & Multijoueur)
- **Progression & Employés** : `Max Level`, `Add Random Perks`, `Perk Spam`, `Add Employee`, `Employee Spammer`
- **Interactions Joueurs** : `Push Others`, `Spam Push Others`, `Push Everyone`, `Spam Push`, `Disable Others Movement`, `Disable Movement`, `Bring All Players`, `Players to Nothing`
- **Chat & Enseigne** : `Spam Message`, `Message Crasher`, `Bright Sign`, `Change Supermarket Name`, `Enable Voice Chat`
- **Cartons & Objets** : `Max Boxes`, `Water Infection`, `No Products`, `Water Everywhere`, `Classic Box Spam`, `Bring All Boxes`, `Boxes To Nothing`, `Bring All Debris`, `Bring all Store Items`, `Store Items to Nothing`, `Bring all Networked Items`, `Networked Items to Nothing`, `Clear Trash`
- **Monde & Serveur** : `Destroy Floor Colliders`, `NPCs to Nothing`, `Become Host`, `Instant Crasher`, `Box Crasher`

### 🧩 Extra Mods (Utilitaires & Performances)
- **No Tutorial** : Passer / désactiver le tutoriel
- **Scan All** : Scanner tous les articles
- **Auto Checkout** : Passage en caisse automatique
- **Break Checkouts** : Casser les caisses
- **Change Username** : Modifier le pseudo (Chat, Info Page et menu Host)
- **Cool Hecker** : Exécute diverses fonctions aléatoires
- **Grab all Stolen** : Récupérer tous les produits volés tombés au sol
- **Anti Crash** : Protection contre les tentatives de crash
- **Unlock FPS** : Débloquer la limite de FPS
- **FPS Booster** : Optimisations pour améliorer les performances

### 🚶 NPC Mods (PNJ)
- **Hit NPC** : Frapper un PNJ
- **Spam Hit NPCs** : Frapper les PNJ en continu

### 📊 Info Page
- **Lobby** : Type de lobby, Lobby ID, statut d'ouverture/fermeture
- **Joueurs** : Nom, Position, statut Host, Net ID, Server Player ID, Steam ID, lien profil Steam, état accroupi (`Is Crouching`), Character ID, Broom ID, Hat ID

### 🐞 Debug
- **Dump Prefabs** : Exporter la liste des prefabs du jeu

---

## 📁 Structure du projet

```text
Supermarket-Mod/
├── SupermarketTogetherKacker/     # Code source C# du mod
├── dist/                          # Fichiers compilés & scripts d'installation
│   ├── SupermarketTogetherKacker.dll
│   ├── SupermarketTogetherKacker.pdb
│   ├── ai_model.bin
│   ├── install.ps1                # Installateur automatique PowerShell
│   ├── install_mod.bat            # Lanceur batch
│   └── version.txt
├── IDEAS.md                       # Idées et fonctionnalités prévues
├── SupermarketTogetherKacker.sln  # Solution Visual Studio / Rider
├── LICENSE                        # Licence GPL-3.0
└── README.md
```

---

## ⚠️ Avertissement

Ce projet est fourni à des fins éducatives et de divertissement (notamment en parties privées entre amis). L'utilisation de certaines fonctionnalités dans des lobbies publics peut perturber l'expérience des autres joueurs. Utilisez-le de manière responsable.

---

## 🤝 Crédits & Licence

- **Mainteneur :** [Kurotsuki-Studio](https://github.com/Kurotsuki-Studio)
- **Base originale :** Project Dia (`DiaSupermarketTogetherMenu`) & remerciements à `bxware` / `4bx9`.
- **Licence :** Distribué sous licence [GNU General Public License v3.0 (GPL-3.0)](LICENSE).
