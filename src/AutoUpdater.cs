using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;
using UnityEngine;

namespace Shadowbus
{
    /// <summary>
    /// Lightweight background auto-updater that checks GitHub Releases for owoak47/Shadowbus-CleanPvP.
    /// Downloads a newer Shadowbus.dll to Shadowbus.dll.new (verifying PE 'MZ' header) and schedules
    /// a clean swap on game exit so players only ever need to install once.
    /// </summary>
    internal sealed class AutoUpdater : MonoBehaviour
    {
        public const string RepoOwner = "owoak47";
        public const string RepoName = "Shadowbus-CleanPvP";
        public const string CurrentVersion = "v2.5.1-pvp.5";

        private static readonly string LatestApiUrl =
            $"https://api.github.com/repos/{RepoOwner}/{RepoName}/releases/latest";

        private volatile string _pendingNewVersion;
        private volatile string _stagedDllPath;
        private volatile bool _swapScheduled;

        private GUIStyle _bannerStyle;
        private Texture2D _bannerBg;
        private float _bannerShowUntil;

        private void Start()
        {
            ThreadPool.QueueUserWorkItem(_ => CheckForUpdateBackground());
        }

        private void CheckForUpdateBackground()
        {
            try
            {
                // Ensure TLS 1.2 on .NET 4.6 / Unity Mono
                try
                {
                    ServicePointManager.SecurityProtocol |=
                        (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
                }
                catch { }

                string json = HttpGetString(LatestApiUrl, 6000);
                if (string.IsNullOrEmpty(json))
                    return;

                Match tagMatch = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
                if (!tagMatch.Success)
                    return;

                string latestTag = tagMatch.Groups[1].Value.Trim();
                if (latestTag.StartsWith("v2.5.1-pvp.", StringComparison.OrdinalIgnoreCase) &&
                    int.TryParse(latestTag.Substring("v2.5.1-pvp.".Length), out int revision) && revision <= 5)
                {
                    Plugin.Logger.LogInfo($"[AutoUpdater] Already up to date ({CurrentVersion}).");
                    return;
                }

                // Find browser_download_url ending with Shadowbus.dll
                Match assetMatch = Regex.Match(
                    json,
                    "\"browser_download_url\"\\s*:\\s*\"([^\"]+Shadowbus\\.dll)\"",
                    RegexOptions.IgnoreCase);
                if (!assetMatch.Success)
                {
                    Plugin.Logger.LogWarning($"[AutoUpdater] Release {latestTag} found, but no Shadowbus.dll asset.");
                    return;
                }

                string downloadUrl = assetMatch.Groups[1].Value;
                string currentDllPath = typeof(Plugin).Assembly.Location;
                if (string.IsNullOrEmpty(currentDllPath) || !File.Exists(currentDllPath))
                    return;

                string stagedPath = currentDllPath + ".new";
                Plugin.Logger.LogInfo($"[AutoUpdater] Downloading update {latestTag} from {downloadUrl}...");

                byte[] data = HttpGetBytes(downloadUrl, 20000);
                if (data == null || data.Length < 100000 || data[0] != (byte)'M' || data[1] != (byte)'Z')
                {
                    Plugin.Logger.LogWarning("[AutoUpdater] Downloaded file failed validation; skipping update.");
                    return;
                }

                File.WriteAllBytes(stagedPath, data);
                _stagedDllPath = stagedPath;
                _pendingNewVersion = latestTag;
                _bannerShowUntil = Time.unscaledTime + 15f;
                ScheduleSwapOnExit(currentDllPath, stagedPath);
                Plugin.Logger.LogInfo($"[AutoUpdater] Update {latestTag} staged ({data.Length} bytes). Will apply on exit.");
            }
            catch (Exception ex)
            {
                Plugin.Logger.LogInfo($"[AutoUpdater] Update check skipped ({ex.Message}).");
            }
        }

        private void ScheduleSwapOnExit(string targetDll, string stagedDll)
        {
            if (_swapScheduled)
                return;
            _swapScheduled = true;

            try
            {
                int pid = Process.GetCurrentProcess().Id;
                // Hidden cmd watcher waits until this Shadowverse.exe PID exits, then moves .new -> .dll
                string cmdArgs =
                    $"/c \"for /L %i in (1,1,600) do (tasklist /FI \"PID eq {pid}\" 2>nul | find \"{pid}\" >nul && ping -n 2 127.0.0.1 >nul || (move /Y \"{stagedDll}\" \"{targetDll}\" >nul & exit))\"";
                var psi = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = cmdArgs,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                Plugin.Logger.LogWarning($"[AutoUpdater] Could not schedule DLL swap: {ex.Message}");
            }
        }

        private static string HttpGetString(string url, int timeoutMs)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "Shadowbus-CleanPvP-AutoUpdater/1.0";
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream stream = resp.GetResponseStream())
            using (StreamReader reader = new StreamReader(stream))
            {
                return reader.ReadToEnd();
            }
        }

        private static byte[] HttpGetBytes(string url, int timeoutMs)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "Shadowbus-CleanPvP-AutoUpdater/1.0";
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            req.AllowAutoRedirect = true;
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream stream = resp.GetResponseStream())
            using (MemoryStream ms = new MemoryStream())
            {
                byte[] buffer = new byte[16384];
                int read;
                while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    ms.Write(buffer, 0, read);
                }
                return ms.ToArray();
            }
        }

        private void OnGUI()
        {
            if (string.IsNullOrEmpty(_pendingNewVersion) || Time.unscaledTime > _bannerShowUntil)
                return;

            if (_bannerStyle == null)
            {
                _bannerBg = new Texture2D(2, 2);
                Color c = new Color(0.06f, 0.24f, 0.14f, 0.92f);
                _bannerBg.SetPixels(new[] { c, c, c, c });
                _bannerBg.Apply();
                _bannerStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft,
                    padding = new RectOffset(14, 14, 8, 8)
                };
                _bannerStyle.normal.textColor = Color.white;
                _bannerStyle.normal.background = _bannerBg;
            }

            Rect rect = new Rect(20f, 20f, 440f, 42f);
            GUI.Box(rect, $"[自動更新] 已下載新版 {_pendingNewVersion}，重開遊戲自動套用！", _bannerStyle);
        }
    }
}
