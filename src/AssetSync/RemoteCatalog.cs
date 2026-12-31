using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Shadowbus.AssetSync
{
    // 只有這一份在房主端已核對的清單可以指定目的檔名。網路不接受任意路徑。
    internal sealed class RemoteCatalog
    {
        internal const int IndexLength=5319442;
        internal const string IndexDigest="3b1b383d1edada3f1470d1f634bfdf7ad59fb1085c30574f6824541f0882b25b";
        internal sealed class Item
        {
            internal int Id, Size;
            internal string Name, Hash;
        }
        internal readonly List<Item> Items=new List<Item>();
        readonly string target, stage, state, mark;
        readonly Dictionary<int,string> verified=new Dictionary<int,string>();
        internal RemoteCatalog(string target,string state,byte[] bytes)
        {
            if (bytes.Length!=IndexLength || AssetLink.Hash(bytes)!=IndexDigest)
                throw new InvalidDataException("素材清單不相容");
            this.target=target;
            this.state=state;
            stage=Path.Combine(target,"ShadowbusAssetStage",IndexDigest.Substring(0,16));
            mark=Path.Combine(state,"verified.tsv");
            foreach(var line in Encoding.ASCII.GetString(bytes).Split('\n'))
            {
                if (line.Length==0) continue;
                var cols=line.Split('\t');
                Items.Add(new Item { Id=Items.Count,Name=cols[0].Replace('/','\\'),Size=int.Parse(cols[1]),Hash=cols[2] });
            }
            CheckPath(target); CheckPath(stage); CheckPath(mark);
            if (File.Exists(mark))
                foreach (var line in File.ReadLines(mark))
                {
                    var cols=line.Split('\t');
                    if (cols.Length==2 && int.TryParse(cols[0],out var id)) verified[id]=cols[1];
                }
        }

        internal static void CheckPath(string path)
        {
            if (!LocalSync.Safe(path)) throw new IOException("檔案位置包含連結");
        }
        internal static void Store(string path,byte[] data)
        {
            CheckPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                File.WriteAllBytes(tmp,data);
                if (File.Exists(path)) File.Replace(tmp,path,null);
                else File.Move(tmp,path);
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }

        static string Stamp(FileInfo file,Item item) => file.Length+"|"+file.LastWriteTimeUtc.Ticks+"|"+item.Hash;
        static bool Good(string path,Item item)
        {
            CheckPath(path);
            if (!File.Exists(path) || new FileInfo(path).Length!=item.Size) return false;
            using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite | FileShare.Delete,131072,FileOptions.SequentialScan);
            using var hash=System.Security.Cryptography.SHA256.Create();
            return AssetLink.Hex(hash.ComputeHash(stream))==item.Hash;
        }
        string Part(Item item) => Path.Combine(stage,item.Id+".ready");
        void Save()
        {
            var rows=new StringBuilder();
            foreach (var pair in verified) rows.Append(pair.Key).Append('\t').AppendLine(pair.Value);
            Store(mark,Encoding.ASCII.GetBytes(rows.ToString()));
        }

        // 只在 Plugin.Awake 套用已驗證的檔案。中途關閉時保留尚未處理的部分。
        internal int Apply()
        {
            if (!Directory.Exists(stage)) return 0;
            string backup=Path.Combine(target,"ShadowbusAssetBackup","VPN-"+Guid.NewGuid().ToString("N"));
            int changed=0;
            foreach (string part in Directory.EnumerateFiles(stage,"*.ready"))
            {
                if (!int.TryParse(Path.GetFileNameWithoutExtension(part),out int id) || id<0 || id>=Items.Count) continue;
                var item=Items[id];
                if (Part(item)!=part || !Good(part,item)) continue;
                string dest=Path.Combine(target,item.Name);
                CheckPath(dest);
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                if (File.Exists(dest))
                {
                    string old=Path.Combine(backup,item.Name);
                    CheckPath(old);
                    Directory.CreateDirectory(Path.GetDirectoryName(old));
                    File.Replace(part,dest,old);
                }
                else File.Move(part,dest);
                verified[id]=Stamp(new FileInfo(dest),item);
                changed++;
            }
            if(changed!=0) Save();
            return changed;
        }

        internal List<Item> Plan(Action<string> status,out int ready)
        {
            ready=0;
            var need=new List<Item>();
            var staged=new HashSet<string>(Directory.Exists(stage)?Directory.GetFiles(stage,"*.ready"):new string[0]);
            int scanned=0;
            foreach(var group in Items.GroupBy(item=>Path.GetDirectoryName(item.Name)))
            {
                string folder=Path.Combine(target,group.Key);
                CheckPath(folder);
                var files=new Dictionary<string,FileInfo>(StringComparer.OrdinalIgnoreCase);
                if (Directory.Exists(folder))
                    foreach(var file in new DirectoryInfo(folder).EnumerateFiles())
                        if ((file.Attributes&FileAttributes.ReparsePoint)==0) files[file.Name]=file;
                foreach(var item in group)
                {
                    if (scanned++%100==0) status("檢查本機素材 "+scanned+" / "+Items.Count);
                    if (staged.Contains(Part(item)) && Good(Part(item),item)) { ready++; continue; }
                    if (files.TryGetValue(Path.GetFileName(item.Name),out var f) && f.Length==item.Size)
                    {
                        string stamp=Stamp(f,item);
                        if (item.Id!=0 && verified.TryGetValue(item.Id,out var known) && known==stamp) continue;
                        if (Good(f.FullName,item))
                        {
                            verified[item.Id]=stamp;
                            if (scanned%4000==0) Save();
                            continue;
                        }
                    }
                    need.Add(item);
                }
            }
            Save();
            return need;
        }

        internal void Fetch(AssetLink link,List<Item> need,Action<string> status)
        {
            long left=need.Sum(x=>(long)x.Size), total=left;
            if (new DriveInfo(Path.GetPathRoot(target)).AvailableFreeSpace<left+256L*1024*1024)
                throw new InvalidOperationException("空間不足");
            CheckPath(stage);
            Directory.CreateDirectory(stage);
            byte[] buffer=new byte[131072];
            for(int start=0;start<need.Count;start+=64)
            {
                var batch=need.GetRange(start,Math.Min(64,need.Count-start));
                link.Request(batch.Select(i=>i.Id));
                foreach(var item in batch)
                {
                    var part=Part(item);
                    string temp=part+".partial";
                    CheckPath(part); CheckPath(temp);
                    try
                    {
                        if (File.Exists(temp)) File.Delete(temp);
                        using (var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                            link.Download(file,item.Size,buffer);
                        if (!Good(temp,item)) throw new InvalidDataException("素材驗證失敗");
                        if (File.Exists(part)) File.Replace(temp,part,null);
                        else File.Move(temp,part);
                    }
                    finally { if (File.Exists(temp)) File.Delete(temp); }
                    left-=item.Size;
                    status("下載素材 "+(total-left)*100/total+"%　"+(total-left)/1048576+" / "+total/1048576+" MiB");
                }
            }
        }
    }
}

