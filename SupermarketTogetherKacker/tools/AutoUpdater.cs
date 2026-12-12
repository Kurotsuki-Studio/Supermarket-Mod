using System;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using BepInEx;
using SupermarketTogetherKacker.menu;
using UnityEngine;

namespace SupermarketTogetherKacker.tools
{
    public static class AutoUpdater
    {
        public static string UpdateBaseUrl = "https://raw.githubusercontent.com/Kurotsuki-Studio/Supermarket-Mod/main/dist/";
        public static readonly string CurrentVersion = PluginInfo.Version;
        private static bool isChecking = false;
        private static float lastCheckTime = -999f;

        public static void Tick()
        {
            if (Time.unscaledTime - lastCheckTime >= 120f)
            {
                lastCheckTime = Time.unscaledTime;
                CheckForUpdates(false);
            }
        }

        public static void CheckForUpdates(bool manual = false)
        {
            if (string.IsNullOrEmpty(UpdateBaseUrl) || isChecking) return;
            isChecking = true;
            lastCheckTime = Time.unscaledTime;

            Task.Run(() =>
            {
                try
                {
                    ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                    using (WebClient wc = new WebClient())
                    {
                        wc.Headers.Add("Cache-Control", "no-cache");
                        string cacheBust = "?t=" + DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                        string remoteVer = wc.DownloadString(UpdateBaseUrl + "version.txt" + cacheBust).Trim();
                        if (!string.IsNullOrEmpty(remoteVer) && remoteVer != CurrentVersion)
                        {
                            string scriptsDir = Path.Combine(Paths.BepInExRootPath, "scripts");
                            Directory.CreateDirectory(scriptsDir);
                            string dllPath = Path.Combine(scriptsDir, "SupermarketTogetherKacker.dll");
                            string pdbPath = Path.Combine(scriptsDir, "SupermarketTogetherKacker.pdb");
                            wc.DownloadFile(UpdateBaseUrl + "SupermarketTogetherKacker.dll" + cacheBust, dllPath + ".tmp");
                            wc.DownloadFile(UpdateBaseUrl + "SupermarketTogetherKacker.pdb" + cacheBust, pdbPath + ".tmp");
                            File.Copy(dllPath + ".tmp", dllPath, true);
                            File.Copy(pdbPath + ".tmp", pdbPath, true);
                            File.Delete(dllPath + ".tmp");
                            File.Delete(pdbPath + ".tmp");
                            Notify.Send("Mod mis a jour vers v" + remoteVer + " (reload auto) !", Notify.NotificationType.Success, 5f);
                        }
                        else if (manual)
                        {
                            Notify.Send("Mod deja a jour (v" + CurrentVersion + ").", Notify.NotificationType.Info);
                        }
                    }
                }
                catch (Exception ex)
                {
                    if (manual) Notify.Send("Erreur MAJ: " + ex.Message, Notify.NotificationType.Error);
                }
                finally
                {
                    isChecking = false;
                }
            });
        }
    }
}
