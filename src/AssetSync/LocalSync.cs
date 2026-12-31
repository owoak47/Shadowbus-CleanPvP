using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Shadowbus.AssetSync
{
    public sealed class LocalSync
    {
        const string Card = @"cardmaster\card_master_1";
        const string CardHash = "109644c58a9ea638c637002d15215da922959281fa8e5509a35455b6cc175911";
        const string DbHash = "560d3ed7b25478d29a2f45e5fb6a959bc83b8b407f57038b56c221d255e538f1";
        readonly string target, state, cache, log;
        readonly List<string> roots = new List<string>(), assets = new List<string>();
        readonly string backup = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,6);
        int copied, kept, skipped, failures;
        readonly List<string> notes = new List<string>();
        static readonly StringComparer IgnoreCase = StringComparer.OrdinalIgnoreCase;

        public LocalSync(string targetFolder, string stateFolder, IEnumerable<string> sources)
        {
            target = Path.GetFullPath(targetFolder).TrimEnd('\\');
            state = Path.GetFullPath(stateFolder);
            cache = Path.Combine(state, "verified-v1.tsv");
            log = Path.Combine(state,"last.log");
            foreach (var line in sources)
            {
                string r = line.Trim().Trim('"').Replace('/','\\');
                if (r.Length < 4 || !char.IsLetter(r[0]) || r[1]!=':' || r[2]!='\\' ||
                    r.IndexOf(':',2)>=0 || r.IndexOfAny(Path.GetInvalidPathChars())>=0) continue;
                try
                {
                    if (new DriveInfo(r.Substring(0,3)).DriveType!=DriveType.Fixed) continue;
                    r=Path.GetFullPath(r).TrimEnd('\\');
                    if (!Directory.Exists(r) || !Safe(r) || IgnoreCase.Equals(r,target) || roots.Contains(r,IgnoreCase)) continue;
                    roots.Add(r);
                    foreach (var path in Expand(r))
                    {
                        if (!Directory.Exists(path) || IgnoreCase.Equals(path,target) || assets.Contains(path,IgnoreCase)) continue;
                        string db=Path.Combine(path,"manifest.db");
                        if (File.Exists(db) && Safe(db) && Sum(db,true)==DbHash) assets.Add(path);
                    }
                }
                catch (Exception ex) { Warn("略過無法讀取的來源。"+ex.Message); }
            }
        }

        static IEnumerable<string> Expand(string root)
        {
            yield return root;
            foreach (string client in new[]{Path.Combine(root,"ShadowAlter-en","Client"),Path.Combine(root,"Client"),root})
                foreach (string locale in new[]{"cht","en","ja"})
                    yield return Path.Combine(client,"UserData",locale,"Cygames","Shadowverse");
        }

        // 不穿越連結或 junction。檔名只從固定清單、經驗證的 manifest 及本機目錄取得。
        internal static bool Safe(string path)
        {
            for (string p=path; p!=null; p=Path.GetDirectoryName(p))
            {
                try { if ((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0) return false; }
                catch (FileNotFoundException) { }
                catch (DirectoryNotFoundException) { }
            }
            return true;
        }

        IEnumerable<string> CardFiles()
        {
            foreach (string r in roots)
            {
                foreach (string kind in new[]{"base","server-cardmaster"})
                {
                    yield return Path.Combine(r,kind,"card_master_1");
                    yield return Path.Combine(r,"runtime",kind,"card_master_1");
                }
                foreach (string temp in new[]{Path.Combine(r,"tmp"),r})
                {
                    if (!Directory.Exists(temp) || !Safe(temp)) continue;
                    foreach (string run in Directory.GetDirectories(temp,"Re-Shadowverse-*"))
                        foreach (string kind in new[]{"base","server-cardmaster"})
                            yield return Path.Combine(run,"runtime",kind,"card_master_1");
                }
                yield return Path.Combine(r,Card);
            }
            foreach (string a in assets) yield return Path.Combine(a,Card);
        }

        static string Sum(string path,bool sha)
        {
            using (HashAlgorithm h=sha?(HashAlgorithm)SHA256.Create():MD5.Create())
            using (var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,131072,FileOptions.SequentialScan))
                return BitConverter.ToString(h.ComputeHash(f)).Replace("-","").ToLowerInvariant();
        }
        static bool Matches(string actual,string expected) =>
            expected==actual || (expected.Contains(";") && expected.Split(';').Contains(actual));
        void Warn(string message)
        {
            failures++;
            if (notes.Count<45) notes.Add(message);
        }

        // 暫存於目的目錄，驗證落盤內容後才替換。原檔保留在同磁碟備份區。
        bool Install(string rel,IEnumerable<string> candidates,string expected,bool sha)
        {
            string dest=Path.Combine(target,rel);
            if (!Safe(dest)) { Warn("略過連結 "+rel); return false; }
            foreach (string path in candidates)
            {
                if (!File.Exists(path) || !Safe(path)) continue;
                string tmp=dest+"."+Guid.NewGuid().ToString("N")+".tmp";
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(dest));
                    using (var input=File.OpenRead(path))
                    using (var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    {
                        input.CopyTo(output);
                        output.Flush(true);
                    }
                    if (!Matches(Sum(tmp,sha),expected)) continue;
                    if (File.Exists(dest))
                    {
                        string old=Path.Combine(target,"ShadowbusAssetBackup",backup,rel);
                        if (!Safe(old)) throw new IOException("備份目錄不安全");
                        Directory.CreateDirectory(Path.GetDirectoryName(old));
                        File.Replace(tmp,dest,old);
                    }
                    else File.Move(tmp,dest);
                    copied++;
                    if (notes.Count<25) notes.Add("已同步 "+rel);
                    return true;
                }
                catch (IOException ex) { Warn("無法寫入 "+rel+" "+ex.Message); return false; }
                finally { if (File.Exists(tmp)) File.Delete(tmp); }
            }
            skipped++;
            if (notes.Count<35 || rel==Card) notes.Add("無相符來源，未變更 "+rel);
            return false;
        }

        void CheckCard()
        {
            string file=Path.Combine(target,Card);
            if (File.Exists(file) && Safe(file) && Sum(file,true)==CardHash)
            { notes.Add("卡檔符合 Alter 基準。"); return; }
            if (!Install(Card,CardFiles(),CardHash,true)) Warn("卡檔未通過驗證，請確認 ShadowAlter 來源。");
        }

        bool IndexFile(string rel,string expected)
        {
            string path=Path.Combine(target,rel);
            if (File.Exists(path))
            {
                if (Safe(path) && Matches(Sum(path,true),expected)) return true;
                Warn("保留不同版本的清單，略過對應資料 "+rel);
                return false;
            }
            return Install(rel,assets.Select(r=>Path.Combine(r,rel)),expected,true);
        }
        Dictionary<string,string> Catalog()
        {
            var list=new Dictionary<string,string>(IgnoreCase);
            foreach (var entry in Known.Manifests)
            {
                string rel=Path.Combine("manifest",entry.Key);
                if (!IndexFile(rel,entry.Value)) continue;
                // 音效清單有繁中和 Alter 兩種合法版本，不能據此覆寫既有的在地化檔。
                var indexes=new List<string>{Path.Combine(target,rel)};
                if (entry.Key=="soundmanifest")
                    foreach (string a in assets)
                    {
                        string file=Path.Combine(a,rel);
                        if (File.Exists(file) && Safe(file) && Matches(Sum(file,true),entry.Value)) indexes.Add(file);
                    }
                foreach (string file in indexes)
                foreach (string line in File.ReadLines(file))
                {
                    string[] fields=line.Split(',');
                    if (fields.Length<2 || fields[1].Length!=32) continue;
                    string key=fields[0].Replace('/','\\');
                    if (!key.Contains("\\")) key="a\\"+key;
                    if (key.Length<4 || key[1]!='\\' || key.IndexOf('\\',2)!=-1 ||
                        key.Contains(":") || key.Contains("..") || !"absfmv".Contains(key[0])) continue;
                    string hash=fields[1];
                    if (list.TryGetValue(key,out string prev)) hash=Matches(hash,prev)?prev:prev+";"+hash;
                    list[key]=hash;
                }
            }
            return list;
        }

        // DirectoryInfo 一次列出各資料夾的大小與時間，避免逐筆開啟五萬個檔案。
        static Dictionary<string,FileInfo> Inventory(string dir)
        {
            var result=new Dictionary<string,FileInfo>(IgnoreCase);
            if (!Directory.Exists(dir) || !Safe(dir)) return result;
            foreach (var info in new DirectoryInfo(dir).EnumerateFiles())
                if ((info.Attributes & FileAttributes.ReparsePoint)==0) result[info.Name]=info;
            return result;
        }
        static string Stamp(FileInfo f,string expected) =>
            f.Length+"|"+f.LastWriteTimeUtc.Ticks+"|"+expected;

        sealed class Pending
        {
            internal string Name,Stamp,Hash;
        }
        readonly List<Pending> queue=new List<Pending>();
        readonly Dictionary<string,string> stamps = new Dictionary<string,string>(IgnoreCase);
        void ReadCache()
        {
            if (!File.Exists(cache) || !Safe(cache)) return;
            foreach (string line in File.ReadLines(cache))
            {
                int i=line.IndexOf('\t');
                if(i>0) stamps[line.Substring(0,i)]=line.Substring(i+1);
            }
        }
        void SaveCache()
        {
            var tmp=cache+"."+Guid.NewGuid().ToString("N")+".tmp";
            if (!Safe(cache)) throw new IOException("快取路徑不安全");
            try
            {
                using (var writer=new StreamWriter(tmp,false,new UTF8Encoding(false)))
                    foreach(var row in stamps) writer.WriteLine(row.Key+"\t"+row.Value);
                if (File.Exists(cache)) File.Replace(tmp,cache,null);
                else File.Move(tmp,cache);
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }
        void CheckAssets()
        {
            if (assets.Count==0) { Warn("找不到相符的本機素材來源，保留現有素材。"); return; }
            if (!IndexFile("manifest.db",DbHash)) return;
            ReadCache();
            foreach (var group in Catalog().GroupBy(row=>row.Key.Substring(0,1)))
            {
                var current=Inventory(Path.Combine(target,group.Key));
                var sources=assets.Select(root=>Inventory(Path.Combine(root,group.Key))).ToArray();
                foreach (var row in group)
                {
                    string rel=row.Key, name=rel.Substring(2);
                    try
                    {
                        var candidates=new List<FileInfo>();
                        foreach (var source in sources)
                            if(source.TryGetValue(name,out FileInfo info)) candidates.Add(info);
                        bool exists=current.TryGetValue(name,out FileInfo file);
                        if (!exists && candidates.Count==0) { skipped++; continue; }
                        if (exists)
                        {
                            string tag=Stamp(file,row.Value);
                            bool known=stamps.TryGetValue(rel,out string old);
                            if (tag==old) { kept++; continue; }
                            if (!known && file.Length>0 && candidates.Any(c=>c.Length==file.Length))
                            {
                                queue.Add(new Pending{Name=rel,Stamp=tag,Hash=row.Value});
                                continue;
                            }
                            if (Matches(Sum(file.FullName,false),row.Value))
                            {
                                stamps[rel]=tag;
                                kept++;
                                continue;
                            }
                        }
                        if (Install(rel,candidates.Select(f=>f.FullName),row.Value,false))
                            stamps[rel]=Stamp(new FileInfo(Path.Combine(target,rel)),row.Value);
                    }
                    catch (Exception ex) { Warn("檔案未同步 "+rel+" "+ex.Message); }
                }
            }
            SaveCache();
        }

        // 首次同大小檔案的內容稽核只讀取遊戲目錄，絕不在對戰中更新素材。
        // 每筆完成後寫入快取。若遊戲提早關閉，下次從未確認的檔案繼續。
        void Audit()
        {
            try
            {
                int bad=0,errors=0;
                using (var writer=new StreamWriter(cache,true,new UTF8Encoding(false)))
                {
                    foreach (var item in queue)
                    {
                        try
                        {
                            var path=Path.Combine(target,item.Name);
                            if (!Safe(path)) { errors++; continue; }
                            string hash=Sum(path,false);
                            if (Stamp(new FileInfo(path),item.Hash)!=item.Stamp) continue;
                            bool ok=Matches(hash,item.Hash);
                            if (!ok) bad++;
                            writer.WriteLine(item.Name+"\t"+(ok?item.Stamp:"!"));
                        }
                        catch(IOException) { errors++; }
                        catch(UnauthorizedAccessException) { errors++; }
                    }
                }
                File.AppendAllText(log,"背景檢查結束，下次啟動待修復 "+bad+"，無法讀取 "+errors+Environment.NewLine);
            }
            catch (Exception ex)
            {
                try { File.AppendAllText(log,"快取未完成，將於下次重試。"+ex.Message+Environment.NewLine); }
                catch { }
            }
        }

        public string Run(bool background)
        {
            var sw=Stopwatch.StartNew();
            if (!Safe(state) || !Safe(target) || !Safe(log) || !Safe(cache)) throw new IOException("不允許使用連結路徑");
            Directory.CreateDirectory(state);
            notes.Add(DateTime.Now.ToString("s")+" 來源數 "+assets.Count);
            try { CheckCard(); } catch(Exception ex){ Warn("卡片資料未能同步。"+ex.Message); }
            try { CheckAssets(); } catch(Exception ex){ Warn("素材檢查中止。"+ex.Message); }
            string summary="同步 "+copied+"，已確認 "+kept+"，待檢查 "+queue.Count+"，無相符來源 "+skipped+
                "，警告 "+failures+"，耗時 "+sw.ElapsedMilliseconds+" ms";
            notes.Add(summary);
            File.WriteAllLines(log,notes.ToArray(),new UTF8Encoding(true));
            if (queue.Count>0)
            {
                if (background) new Thread(Audit){IsBackground=true,Priority=ThreadPriority.BelowNormal}.Start();
                else Audit();
            }
            return summary;
        }
    }
}
