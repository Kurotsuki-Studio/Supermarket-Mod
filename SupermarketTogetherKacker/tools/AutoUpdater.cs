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
        private static float lastCheckTime = 0f;
        private static bool initialized = false;

        private static string CooldownFile
        {
            get { return Path.Combine(Paths.ConfigPath, "DiaModUpdater.txt"); }
        }

        public static void Tick()
        {
            if (!initialized)
            {
                initialized = true;
                lastCheckTime = Time.unscaledTime;
                return;
            }
            if (Time.unscaledTime - lastCheckTime >= 300f)
            {
                lastCheckTime = Time.unscaledTime;
                CheckForUpdates(false);
            }
        }

        private static bool IsNewerVersion(string remote, string current)
        {
            Version vRemote, vCurrent;
            if (Version.TryParse(remote, out vRemote) && Version.TryParse(current, out vCurrent))
            {
                return vRemote > vCurrent;
            }
            return false;
        }

        public static void CheckForUpdates(bool manual = false)
        {
            if (string.IsNullOrEmpty(UpdateBaseUrl) || isChecking) return;

            if (!manual)
            {
                try
                {
                    if (File.Exists(CooldownFile))
                    {
                        string[] parts = File.ReadAllText(CooldownFile).Split('|');
                        if (parts.Length >= 1 && long.TryParse(parts[0], out long lastUnix))
                        {
                            if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() - lastUnix < 120)
                                return;
                        }
                    }
                }
                catch (Exception) { }
            }

            isChecking = true;
            lastCheckTime = Time.unscaledTime;

            Task.Run(() =>
            {
                try
                {
                    ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                    try
                    {
                        File.WriteAllText(CooldownFile, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString());
                    }
                    catch (Exception) { }

                    using (WebClient wc = new WebClient())
                    {
                        wc.Headers.Add("Cache-Control", "no-cache");
                        string cacheBust = "?t=" + DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                        string remoteVer = wc.DownloadString(UpdateBaseUrl + "version.txt" + cacheBust).Trim();

                        if (IsNewerVersion(remoteVer, CurrentVersion))
                        {
                            string scriptsDir = Path.Combine(Paths.BepInExRootPath, "scripts");
                            Directory.CreateDirectory(scriptsDir);
                            string dllPath = Path.Combine(scriptsDir, "SupermarketTogetherKacker.dll");
                            string pdbPath = Path.Combine(scriptsDir, "SupermarketTogetherKacker.pdb");
                            string binPath = Path.Combine(scriptsDir, "ai_model.bin");
                            wc.DownloadFile(UpdateBaseUrl + "SupermarketTogetherKacker.pdb" + cacheBust, pdbPath + ".tmp");
                            wc.DownloadFile(UpdateBaseUrl + "SupermarketTogetherKacker.dll" + cacheBust, dllPath + ".tmp");
                            try
                            {
                                wc.DownloadFile(UpdateBaseUrl + "ai_model.bin" + cacheBust, binPath + ".tmp");
                                File.Copy(binPath + ".tmp", binPath, true);
                                File.Delete(binPath + ".tmp");
                            }
                            catch (Exception) { }
                            File.Copy(pdbPath + ".tmp", pdbPath, true);
                            File.Copy(dllPath + ".tmp", dllPath, true);
                            File.Delete(pdbPath + ".tmp");
                            File.Delete(dllPath + ".tmp");
                            Notify.Send("Mod mis a jour vers v" + remoteVer + " !", Notify.NotificationType.Success, 5f);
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
