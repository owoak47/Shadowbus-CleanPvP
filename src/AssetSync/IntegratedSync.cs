using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using BepInEx;
using BepInEx.Configuration;

namespace Shadowbus.AssetSync
{
    // 由 Plugin.Awake 呼叫，先於遊戲建立 CardMaster。已載入的預載器優先。
    internal static class IntegratedSync
    {
        internal static void Start()
        {
            try
            {
                var result = Run(Paths.GameRootPath, Paths.BepInExRootPath,
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                        @"AppData\LocalLow\Cygames\Shadowverse"));
                Plugin.Logger.LogInfo("[AssetSync] " + result);
            }
            catch (Exception error)
            {
                Plugin.Logger.LogWarning("[AssetSync] 本機同步未完成，遊戲繼續啟動。"+error.Message);
            }
        }

        internal static string Run(string game, string root, string target)
        {
            if (AppDomain.CurrentDomain.GetAssemblies().Any(a =>
                string.Equals(a.GetName().Name, "Shadowbus.AssetSync", StringComparison.OrdinalIgnoreCase)))
                return "已載入獨立預載器，略過重複同步。";

            var settings = new ConfigFile(Path.Combine(root, "config", "shadowbus.local.assetsync.cfg"), false);
            if (!settings.Bind("General","Enabled",true,"啟動時從本機同步相容的 ShadowAlter 資料。").Value)
                return "已依設定停用。";

            using (var mutex = new Mutex(false, @"Local\Shadowbus.AssetSync.1"))
            {
                bool acquired;
                try { acquired = mutex.WaitOne(0); }
                catch (AbandonedMutexException) { acquired = true; }
                if (!acquired) return "另一個同步程序正在執行。";
                try
                {
                    if (Process.GetProcessesByName("Shadowverse").Length > 1 ||
                        Process.GetProcessesByName("ShadowAlter").Length > 0)
                        return "偵測到其他 Shadowverse 或 ShadowAlter 程序，本次略過同步。";
                    return new LocalSync(target, Path.Combine(root, "ShadowbusAssetSync"), Sources(game)).Run(true);
                }
                finally { mutex.ReleaseMutex(); }
            }
        }

        private static IEnumerable<string> Sources(string game)
        {
            var list = Path.Combine(game, @"BepInEx\config\Shadowbus.AssetSync.sources.txt");
            if (File.Exists(list))
            {
                foreach (string root in File.ReadAllLines(list)) yield return root;
                yield break;
            }
            foreach (string name in new[]{"shadowalter_path.txt","asset_source.txt"})
            {
                string path = Path.Combine(game, "Mods", name);
                if (File.Exists(path)) yield return File.ReadAllText(path);
            }
            foreach (var drive in DriveInfo.GetDrives())
            {
                if (drive.DriveType != DriveType.Fixed) continue;
                yield return Path.Combine(drive.Name, @"sv_mod\ShadowAlter");
                yield return Path.Combine(drive.Name, "ShadowAlter");
                yield return Path.Combine(drive.Name, "ShadowAlter-en");
            }
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            foreach (var folder in new[]{"Desktop","Downloads"})
                foreach (var dir in new[]{"ShadowAlter","ShadowAlter-en"})
                    yield return Path.Combine(home, folder, dir);
        }
    }
}

