using System.IO;
using System.Security.Cryptography;

namespace Shadowbus.AssetSync
{
    // 與房主清單共用固定的比對基準。每次讀取檔案內容，不依賴大小及修改時間快取。
    internal static class Known
    {
        internal const string Card = @"cardmaster\card_master_1";
        internal const int CardSize = 15585648;
        internal const string CardHash = "109644c58a9ea638c637002d15215da922959281fa8e5509a35455b6cc175911";
        internal const string Skill = @"a\master_skilldesctext.unity3d";
        internal const int SkillSize = 2546804;
        internal const string SkillHash = "4e528ceecb575b4f9d872907c3e0ec260032c13b23ed0b67718904f131f6a3ee";

        internal static bool Matches(string path, int size, string hash)
        {
            if (!LocalSync.Safe(path)) throw new IOException("路徑包含連結");
            if (!File.Exists(path) || new FileInfo(path).Length != size) return false;
            using (var stream = new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,131072,FileOptions.SequentialScan))
            using (var sha = SHA256.Create())
                return System.BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant() == hash;
        }

        internal static void Replace(string temp, string target, string relative, string backup)
        {
            string dest = Path.Combine(target, relative);
            if (!LocalSync.Safe(dest) || !LocalSync.Safe(temp)) throw new IOException("路徑包含連結");
            Directory.CreateDirectory(Path.GetDirectoryName(dest));
            if (File.Exists(dest))
            {
                string old = Path.Combine(target,"ShadowbusAssetBackup",backup,relative);
                if (!LocalSync.Safe(old)) throw new IOException("備份路徑包含連結");
                Directory.CreateDirectory(Path.GetDirectoryName(old));
                File.Replace(temp,dest,old);
            }
            else File.Move(temp,dest);
        }
    }
}
