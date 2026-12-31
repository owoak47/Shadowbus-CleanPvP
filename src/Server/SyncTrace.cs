using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Shadowbus.Server
{
    // 每個 BattleSession 獨立維護。兩端 pubSeq 各自遞增，不能直接比較。
    internal sealed class SyncTrace
    {
        private sealed class Frame
        {
            public string role,uri,state;
            public int pubSeq,playSeq,type,playIdx,orders,step;
        }
        private readonly List<Frame> pending=new List<Frame>();
        private readonly Queue<Frame> recent=new Queue<Frame>();
        private readonly HashSet<string> seen=new HashSet<string>();
        private readonly string id=DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,8);
        private int step;
        private bool saved;
        private string report;
        internal static bool Tracks(string uri) => uri=="PlayActions" || uri=="TurnStart" || uri=="TurnEndActions" ||
            uri=="Echo" || uri=="TurnEnd" || uri=="Judge";
        private static int Number(JToken token) => int.TryParse(token?.ToString(),out int n)?n:-1;
        private static string State(JToken t)
        {
            if(t?.Type!=JTokenType.String) return null;
            string s=(string)t;
            if(s.Length>2048 || !Regex.IsMatch(s,@"\A[0-9,/:|-]+\z")) return null;
            var sides=s.Split('|');
            return sides.Length==2 && sides.All(p=>p.Split(',').Length==8)?s:null;
        }
        private static string[] Differences(string left,string right)
        {
            string[] fields={"回合","PP","PP上限","進化點","手牌數","牌庫數","墓場數","主戰者與場面"};
            var result=new List<string>();
            for(int i=0;i<2;i++)
            {
                var a=left.Split('|')[i].Split(',');
                var b=right.Split('|')[i].Split(',');
                for(int j=0;j<fields.Length;j++)
                    if(a[j]!=b[j]) result.Add((i==0?"房主":"客方")+fields[j]+" "+a[j]+" vs "+b[j]);
            }
            return result.ToArray();
        }
        private void Save()
        {
            if(saved || report==null) return;
            var dir=Directory.CreateDirectory(Path.Combine(BepInEx.Paths.BepInExRootPath,"ShadowbusSync"));
            string file=Path.Combine(dir.FullName,id+".json");
            File.WriteAllText(file+".tmp",report);
            File.Move(file+".tmp",file);
            saved=true;
            AlterSync.Notify("偵測到首筆狀態差異，報告已存入 BepInEx/ShadowbusSync/"+id+".json");
        }
        internal void Observe(bool host,JObject msg,int delivery)
        {
            lock(pending)
            try
            {
                if(report!=null){ Save(); return; }
                string uri=msg?["uri"]?.ToString();
                if(!Tracks(uri)) return;
                var f=new Frame{role=host?"host":"guest",uri=uri,pubSeq=Number(msg["pubSeq"]),playSeq=delivery,
                    type=Number(msg["type"]),playIdx=Number(msg["playIdx"]),orders=(msg["orderList"] as JArray)?.Count??0,
                    state=State(msg["sbState"])};
                if(f.pubSeq>0 && !seen.Add(f.role+"/"+f.pubSeq)) return;
                if(uri!="Echo" && uri!="Judge")
                {
                    if(uri=="TurnStart") Flush();
                    f.step=++step;
                    pending.Add(f);
                    if(pending.Count>64) pending.RemoveAt(0);
                    return;
                }
                // 有些操作不產生 Echo。不可把下一個回報直接配給佇列首項。
                var candidates=pending.Where(x=>x.role!=f.role && (uri=="Judge"?x.uri=="TurnEnd":
                    x.uri!="TurnEnd" && x.playIdx==f.playIdx && x.type==f.type)).ToList();
                if(candidates.Count!=1)
                {
                    Plugin.Logger.LogWarning("[AlterSync] 無法唯一配對 "+uri+" pubSeq="+f.pubSeq);
                    return;
                }
                var a=candidates[0];
                pending.Remove(a);
                f.step=a.step;
                if(a.state==null || f.state==null)
                    Plugin.Logger.LogWarning("[AlterSync] 缺少狀態 step="+a.step+" "+a.uri);
                else if(a.state!=f.state)
                {
                    string[] diff=Differences(a.state,f.state);
                    report=JsonConvert.SerializeObject(new {utc=DateTime.UtcNow,version=AutoUpdater.CurrentVersion,
                        baseline=AlterSync.BaseHash,action=a,reply=f,differences=diff,previous=recent.ToArray(),
                        unpaired=pending.ToArray(),layout="房主|客方，各為回合,PP,PP上限,進化點,手牌數,牌庫數,墓場數,場面（卡號:攻:生命:進化）"},Formatting.Indented);
                    Plugin.Logger.LogWarning("[AlterSync] FIRST "+a.uri+" step="+a.step+" pubSeq="+a.pubSeq+" "+string.Join("；",diff));
                    Save();
                    return;
                }
                else Plugin.Logger.LogInfo("[AlterSync] OK step="+a.step+" "+a.uri+" pubSeq="+a.pubSeq+" reply="+f.pubSeq);
                recent.Enqueue(a);
                if(recent.Count>6) recent.Dequeue();
            }
            catch(Exception e){Plugin.Logger.LogWarning("[AlterSync] 診斷失敗 "+e.Message);}
        }
        internal void Flush()
        {
            lock(pending)
            {
                foreach(var a in pending)
                    Plugin.Logger.LogInfo("[AlterSync] 未配對 step="+a.step+" "+a.uri+" pubSeq="+a.pubSeq);
                pending.Clear();
            }
        }
    }
}
