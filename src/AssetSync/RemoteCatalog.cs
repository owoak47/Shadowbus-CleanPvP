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
        internal const int IndexLength=203;
        internal const string IndexDigest="c71c191b2b714d3e80479564d2b0d472542574467de6b08ebe58a58412b353e0";
        internal sealed class Item
        {
            internal readonly int Id, Size;
            internal readonly string Name, Hash;
            internal Item(int id,string name,int size,string hash)
            {
                Id=id; Name=name; Size=size; Hash=hash;
            }
        }
        internal readonly List<Item> Items=new List<Item> {
            new Item(0,Known.Card,Known.CardSize,Known.CardHash),
            new Item(1,Known.Skill,Known.SkillSize,Known.SkillHash)
        };

        readonly string target, stage;
        internal static byte[] ExpectedIndex()
        {
            return Encoding.ASCII.GetBytes(
                Known.Card.Replace('\\','/')+"\t"+Known.CardSize.ToString(System.Globalization.CultureInfo.InvariantCulture)+"\t"+Known.CardHash+"\n"+
                Known.Skill.Replace('\\','/')+"\t"+Known.SkillSize.ToString(System.Globalization.CultureInfo.InvariantCulture)+"\t"+Known.SkillHash+"\n");
        }
        internal RemoteCatalog(string target,string state,byte[] bytes)
        {
            if (bytes.Length!=IndexLength || AssetLink.Hash(bytes)!=IndexDigest || !bytes.SequenceEqual(ExpectedIndex()))
                throw new InvalidDataException("對戰清單不相容");
            this.target=target;
            stage=Path.Combine(target,"ShadowbusAssetStage",IndexDigest.Substring(0,16));
            CheckPath(target); CheckPath(stage); CheckPath(state);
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

        string Part(Item item) => Path.Combine(stage,item.Id+".ready");
        static bool Good(string path,Item item) => Known.Matches(path,item.Size,item.Hash);

        // 僅在載入對戰資料前套用。先重查目的檔，保留已在本機修復的內容。
        internal int Apply()
        {
            if (!Directory.Exists(stage)) return 0;
            string backup="VPN-"+Guid.NewGuid().ToString("N");
            int changed=0;
            foreach (var item in Items)
            {
                string part=Part(item);
                if (!Good(part,item)) continue;
                if (Good(Path.Combine(target,item.Name),item))
                {
                    File.Delete(part);
                    continue;
                }
                Known.Replace(part,target,item.Name,backup);
                changed++;
            }
            return changed;
        }

        internal List<Item> Plan(Action<string> status,out int ready)
        {
            ready=0;
            var need=new List<Item>();
            foreach (var item in Items)
            {
                status("正在核對 "+(item.Id==0?"卡檔":"技能說明")+"…");
                if (Good(Path.Combine(target,item.Name),item)) continue;
                if (Good(Part(item),item)) { ready++; continue; }
                need.Add(item);
            }
            return need;
        }

        internal void Fetch(AssetLink link,List<Item> need,Action<string> status)
        {
            if (need.Count==0) return;
            if (need.Count>Items.Count || need.Distinct().Count()!=need.Count || need.Any(x=>!Items.Contains(x)))
                throw new InvalidDataException("請求超出允許的兩檔清單");
            long total=need.Sum(x=>(long)x.Size), done=0;
            if (new DriveInfo(Path.GetPathRoot(target)).AvailableFreeSpace<total+16L*1024*1024)
                throw new InvalidOperationException("空間不足");
            CheckPath(stage);
            Directory.CreateDirectory(stage);
            byte[] buffer=new byte[131072];
            status("需下載 "+need.Count+" 檔，共 "+total.ToString("N0")+" 位元組");
            link.Request(need.Select(i=>i.Id));
            foreach(var item in need)
            {
                string part=Part(item);
                string temp=part+".partial";
                CheckPath(part); CheckPath(temp);
                try
                {
                    if (File.Exists(temp)) File.Delete(temp);
                    using (var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    {
                        link.Download(file,item.Size,buffer);
                        file.Flush(true);
                    }
                    if (!Good(temp,item)) throw new InvalidDataException("對戰檔案驗證失敗");
                    if (File.Exists(part)) File.Replace(temp,part,null);
                    else File.Move(temp,part);
                }
                finally { if (File.Exists(temp)) File.Delete(temp); }
                done+=item.Size;
                status("已驗證 "+done*100/total+"%　"+done.ToString("N0")+" / "+total.ToString("N0")+" 位元組");
            }
        }
    }
}
