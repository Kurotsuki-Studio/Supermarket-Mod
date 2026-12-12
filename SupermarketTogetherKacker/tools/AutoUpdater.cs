using System;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using BepInEx;
using SupermarketTogetherKacker.menu;

namespace SupermarketTogetherKacker.tools
{
    public static class AutoUpdater
    {
        // Set to raw GitHub base URL once hosted, e.g. "https://raw.githubusercontent.com/<user>/<repo>/main/dist/"
        public static string UpdateBaseUrl = "https://raw.githubusercontent.com/Kurotsuki-Studio/Supermarket-Mod/main/dist/";
        public static readonly string CurrentVersion = PluginInfo.Version;
        private static bool checkedOnce = false;

        public static void CheckForUpdates(bool manual = false)
        {
            if (string.IsNullOrEmpty(UpdateBaseUrl))
            {
                if (manual) Notify.Send("Auto-Updater non configuré (URL repo manquante).", Notify.NotificationType.Warning);
                return;
            }
            if (!manual && checkedOnce) return;
            checkedOnce = true;

            Task.Run(() =>
            {
                try
                {
                    ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                    using (WebClient wc = new WebClient())
                    {
                        string remoteVer = wc.DownloadString(UpdateBaseUrl + "version.txt").Trim();
                        if (!string.IsNullOrEmpty(remoteVer) && remoteVer != CurrentVersion)
                        {
                            string scriptsDir = Path.Combine(Paths.BepInExRootPath, "scripts");
                            Directory.CreateDirectory(scriptsDir);
                            string dllPath = Path.Combine(scriptsDir, "SupermarketTogetherKacker.dll");
                            string pdbPath = Path.Combine(scriptsDir, "SupermarketTogetherKacker.pdb");
                            wc.DownloadFile(UpdateBaseUrl + "SupermarketTogetherKacker.dll", dllPath + ".tmp");
                            wc.DownloadFile(UpdateBaseUrl + "SupermarketTogetherKacker.pdb", pdbPath + ".tmp");
                            File.Copy(dllPath + ".tmp", dllPath, true);
                            File.Copy(pdbPath + ".tmp", pdbPath, true);
                            File.Delete(dllPath + ".tmp");
                            File.Delete(pdbPath + ".tmp");
                            Notify.Send("Mod mis à jour vers v" + remoteVer + " (reload auto) !", Notify.NotificationType.Success, 5f);
                        }
                        else if (manual)
                        {
                            Notify.Send("Mod déjà à jour (v" + CurrentVersion + ").", Notify.NotificationType.Info);
                        }
                    }
                }
                catch (Exception ex)
                {
                    if (manual) Notify.Send("Erreur MAJ: " + ex.Message, Notify.NotificationType.Error);
                }
            });
        }
    }
}
