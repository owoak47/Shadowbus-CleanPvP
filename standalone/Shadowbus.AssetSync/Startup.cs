using BepInEx;
using BepInEx.Preloader.Core.Patching;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace Shadowbus.AssetSync
{
    [PatcherPluginInfo("shadowbus.local.assetsync", "Shadowbus Asset Sync", "1.1.0")]
    public sealed class Startup : BasePatcher
    {
        // BepInEx 在載入遊戲組件前執行 Initialize，不需要修改任何遊戲組件。
        public override void Initialize()
        {
            try
            {
                if (!Config.Bind("General","Enabled",true,"啟動時僅同步符合 ShadowAlter 基準的卡檔和技能說明。").Value) return;
                string game = Paths.GameRootPath;
                string target = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    @"AppData\LocalLow\Cygames\Shadowverse");
                string state = Path.Combine(Paths.BepInExRootPath, "ShadowbusAssetSync");
                using (var mutex = new Mutex(false, @"Local\Shadowbus.AssetSync.1"))
                {
                    bool acquired;
                    try { acquired = mutex.WaitOne(0); }
                    catch (AbandonedMutexException) { acquired = true; }
                    if (!acquired) { Log.LogWarning("另一個同步程序正在執行。"); return; }
                    try
                    {
                        if (Process.GetProcessesByName("Shadowverse").Length > 1 ||
                            Process.GetProcessesByName("ShadowAlter").Length > 0)
                        {
                            Log.LogWarning("偵測到其他 Shadowverse 或 ShadowAlter 程序，本次略過同步。");
                            return;
                        }
                        var sync = new LocalSync(target,state,Sources(game));
                        Log.LogInfo(sync.Run(true));
                    }
                    finally { mutex.ReleaseMutex(); }
                }
            }
            catch (Exception e) { Log.LogWarning("本機同步未完成，保留現有檔案。"+e.Message); }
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
            yield return Path.Combine(game,"LocalLow_Assets");
            if (string.Equals(Path.GetFileName(game),"Game",StringComparison.OrdinalIgnoreCase))
                yield return Path.Combine(game,"..","LocalLow_Assets");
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

