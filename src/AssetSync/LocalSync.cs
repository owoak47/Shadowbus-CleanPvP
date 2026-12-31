using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace Shadowbus.AssetSync
{
    public sealed class LocalSync
    {
        readonly string target, state, log;
        readonly List<string> roots = new List<string>(), assets = new List<string>();
        readonly string backup = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,6);
        int copied, kept, skipped;
        readonly List<string> notes = new List<string>();
        static readonly StringComparer IgnoreCase = StringComparer.OrdinalIgnoreCase;

        public LocalSync(string targetFolder, string stateFolder, IEnumerable<string> sources)
        {
            target = Path.GetFullPath(targetFolder).TrimEnd('\\');
            state = Path.GetFullPath(stateFolder);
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
                        if (Safe(path)) assets.Add(path);
                    }
                }
                catch (Exception ex) { notes.Add("略過無法讀取的來源。"+ex.Message); }
            }
        }

        static IEnumerable<string> Expand(string root)
        {
            yield return root;
            yield return Path.Combine(root,"LocalLow_Assets");
            foreach (string client in new[]{Path.Combine(root,"ShadowAlter-en","Client"),Path.Combine(root,"Client"),root})
                foreach (string locale in new[]{"cht","en","ja"})
                    yield return Path.Combine(client,"UserData",locale,"Cygames","Shadowverse");
        }

        // 不穿越連結或 junction。只允許兩個固定檔名。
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
            }
            foreach (string a in assets) yield return Path.Combine(a,Known.Card);
        }

        void SyncOne(string rel,int size,string hash,IEnumerable<string> candidates)
        {
            string dest = Path.Combine(target,rel);
            if (Known.Matches(dest,size,hash))
            {
                kept++;
                notes.Add("符合 Alter 基準 "+rel);
                return;
            }
            foreach (var path in candidates.Distinct(IgnoreCase))
            {
                if (IgnoreCase.Equals(path,dest)) continue;
                string tmp=dest+"."+Guid.NewGuid().ToString("N")+".tmp";
                try
                {
                    if (!Known.Matches(path,size,hash)) continue;
                    Directory.CreateDirectory(Path.GetDirectoryName(dest));
                    using (var input=File.OpenRead(path))
                    using (var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    {
                        input.CopyTo(output);
                        output.Flush(true);
                    }
                    if (!Known.Matches(tmp,size,hash)) continue;
                    Known.Replace(tmp,target,rel,backup);
                    copied++;
                    notes.Add("已同步 "+rel);
                    return;
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    notes.Add("略過無法存取的來源或目的檔 "+rel+" "+e.GetType().Name);
                }
                finally { if (File.Exists(tmp)) File.Delete(tmp); }
            }
            skipped++;
            notes.Add("未找到符合 Alter 基準的來源，保留原檔 "+rel);
        }

        public string Run(bool background)
        {
            var sw=Stopwatch.StartNew();
            if (!Safe(state) || !Safe(target) || !Safe(log)) throw new IOException("不允許使用連結路徑");
            Directory.CreateDirectory(state);
            notes.Add(DateTime.Now.ToString("s")+" 僅比對對戰卡檔與技能說明");
            try { SyncOne(Known.Card,Known.CardSize,Known.CardHash,CardFiles()); }
            catch(Exception ex) { skipped++; notes.Add("卡片資料未能同步。"+ex.Message); }
            try { SyncOne(Known.Skill,Known.SkillSize,Known.SkillHash,assets.Select(r=>Path.Combine(r,Known.Skill))); }
            catch(Exception ex) { skipped++; notes.Add("技能說明未能同步。"+ex.Message); }
            string summary="對戰資料共 2 檔，同步 "+copied+"，已符合 "+kept+"，未完成 "+skipped+
                "，耗時 "+sw.ElapsedMilliseconds+" ms";
            notes.Add(summary);
            File.WriteAllLines(log,notes.ToArray(),new UTF8Encoding(true));
            return summary;
        }
    }
}
