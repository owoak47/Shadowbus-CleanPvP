using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;
using UnityEngine;

namespace Shadowbus
{
    /// <summary>
    /// Lightweight background auto-updater that checks GitHub Releases for owoak47/Shadowbus-CleanPvP.
    /// Downloads a newer Shadowbus.dll to Shadowbus.dll.new (verifying PE header and GitHub SHA-256) and schedules
    /// a clean swap on game exit so players only ever need to install once.
    /// </summary>
    internal sealed class AutoUpdater : MonoBehaviour
    {
        public const string RepoOwner = "owoak47";
        public const string RepoName = "Shadowbus-CleanPvP";
        public const string CurrentVersion = "v2.5.1-pvp.6";

        private static readonly string LatestApiUrl =
            $"https://api.github.com/repos/{RepoOwner}/{RepoName}/releases/latest";

        private volatile string _pendingNewVersion;
        private volatile string _stagedDllPath;
        private volatile bool _swapScheduled;

        private GUIStyle _bannerStyle;
        private Texture2D _bannerBg;
        private long _bannerUntilTicks;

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

                var release = Newtonsoft.Json.Linq.JObject.Parse(json);
                string latestTag = (string)release["tag_name"];
                if (!IsNewer(latestTag))
                {
                    Plugin.Logger.LogInfo($"[AutoUpdater] Already up to date ({CurrentVersion}).");
                    return;
                }

                string expectedUrl = $"https://github.com/{RepoOwner}/{RepoName}/releases/download/{latestTag}/Shadowbus.dll";
                var assets = release["assets"] as Newtonsoft.Json.Linq.JArray;
                var asset = assets?.FirstOrDefault(a => (string)a["name"] == "Shadowbus.dll" &&
                    (string)a["browser_download_url"] == expectedUrl);
                string digest = (string)asset?["digest"];
                if (digest == null || !Regex.IsMatch(digest, @"\Asha256:[0-9a-f]{64}\z"))
                {
                    Plugin.Logger.LogWarning("[AutoUpdater] 找不到帶有 SHA-256 的正式 Shadowbus.dll，保留現有版本。");
                    return;
                }
                string downloadUrl = expectedUrl;

                string currentDllPath = typeof(Plugin).Assembly.Location;
                if (string.IsNullOrEmpty(currentDllPath) || !File.Exists(currentDllPath))
                    return;

                string stagedPath = currentDllPath + ".new";
                Plugin.Logger.LogInfo($"[AutoUpdater] Downloading update {latestTag} from {downloadUrl}...");

                byte[] data = HttpGetBytes(downloadUrl, 20000);
                if (!Verified(data, digest))
                {
                    Plugin.Logger.LogWarning("[AutoUpdater] Downloaded file failed validation; skipping update.");
                    return;
                }

                File.WriteAllBytes(stagedPath, data);
                _stagedDllPath = stagedPath;
                if (!ScheduleSwapOnExit(currentDllPath, stagedPath)) return;
                Interlocked.Exchange(ref _bannerUntilTicks, DateTime.UtcNow.AddSeconds(15).Ticks);
                _pendingNewVersion = latestTag;
                Plugin.Logger.LogInfo($"[AutoUpdater] Update {latestTag} staged ({data.Length} bytes). Will apply on exit.");
            }
            catch (Exception ex)
            {
                Plugin.Logger.LogInfo($"[AutoUpdater] Update check skipped ({ex.Message}).");
            }
        }

        internal static bool IsNewer(string candidate)
        {
            if (string.IsNullOrEmpty(candidate) ||
                !Regex.IsMatch(candidate, @"\Av[0-9]+\.[0-9]+\.[0-9]+-pvp\.[0-9]+\z")) return false;
            return Version.TryParse(candidate.Substring(1).Replace("-pvp.", "."), out var next) &&
                next.CompareTo(new Version(CurrentVersion.Substring(1).Replace("-pvp.", "."))) > 0;
        }

        internal static bool Verified(byte[] bytes, string expected)
        {
            if (bytes == null || bytes.Length < 100000 || bytes[0] != 'M' || bytes[1] != 'Z') return false;
            using (var hash = System.Security.Cryptography.SHA256.Create())
                return expected == "sha256:" + BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }


        private bool ScheduleSwapOnExit(string targetDll, string stagedDll)
        {
            if (_swapScheduled)
                return true;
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
                using (var watcher = Process.Start(psi)) return watcher != null;
            }
            catch (Exception ex)
            {
                Plugin.Logger.LogWarning($"[AutoUpdater] Could not schedule DLL swap: {ex.Message}");
                return false;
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
            if (string.IsNullOrEmpty(_pendingNewVersion) || DateTime.UtcNow.Ticks > Interlocked.Read(ref _bannerUntilTicks))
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
