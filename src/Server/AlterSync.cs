using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using Wizard;

namespace Shadowbus.Server
{
    internal static class AlterSync
    {
        internal const string BaseHash = AssetSync.Known.CardHash;
        internal static volatile string Manifest;
        internal static volatile bool Patched;
        private static volatile string notice;
        private static long expiry;
        internal static void Notify(string text)
        {
            System.Threading.Interlocked.Exchange(ref expiry,DateTime.UtcNow.AddSeconds(15).Ticks);
            notice = text;
            Plugin.Logger.LogWarning("[AlterSync] " + text);
        }
        internal static void Draw()
        {
            if (notice != null && DateTime.UtcNow.Ticks < System.Threading.Interlocked.Read(ref expiry))
                GUI.Box(new Rect(10,76,Math.Min(680,Screen.width-20),44),notice);
        }
        private static string Hash(Stream input)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant();
        }
        private static string Digest(string text)
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(text));
            return Hash(stream);
        }
        internal static string FileHash(string path)
        {
            using var stream = File.OpenRead(path);
            return Hash(stream);
        }
        internal static string Difference(string local,string remote)
        {
            if (string.IsNullOrEmpty(local) || string.IsNullOrEmpty(remote)) return "缺少同步驗證，請雙方更新 CleanPvP。";
            var a=local.Split('|'); var b=remote.Split('|');
            string[] labels={"版本","Alter 卡檔","遊戲程式","Shadowbus DLL","外掛","卡片數值與技能"};
            if (a.Length!=labels.Length || b.Length!=labels.Length) return "同步驗證格式不同";
            for(int i=0;i<labels.Length;i++)
                if(a[i]!=b[i] || a[i].Length==0) return labels[i]+"不一致，請確認雙方安裝內容。";
            return null;
        }
        internal static void ValidateLoaded(CardMaster master)
        {
            try
            {
                string actual=Build(master);
                Plugin.Logger.LogInfo("[AlterSync] 已檢查載入中的卡片與技能 "+actual);
            }
            catch(Exception e){ Plugin.Logger.LogWarning("[AlterSync] 初始檢查 "+e.Message); }
        }
        private static string Build(CardMaster master=null)
        {
            string path=Path.Combine(Application.persistentDataPath,AssetSync.Known.Card);
            if(!AssetSync.Known.Matches(path,AssetSync.Known.CardSize,BaseHash))
                throw new InvalidDataException("卡檔不符合 Alter 基準，請按 F7 同步並重開遊戲");
            string skill=Path.Combine(Application.persistentDataPath,AssetSync.Known.Skill);
            if(!AssetSync.Known.Matches(skill,AssetSync.Known.SkillSize,AssetSync.Known.SkillHash))
                throw new InvalidDataException("技能說明檔不符合 Alter 基準，請按 F7 同步並重開遊戲");
            if(Patched || Directory.GetFiles(Plugin.CardMasterPath,"*.json").Length!=0)
                throw new InvalidDataException("請停用 Mods/CardMaster 內的 JSON 改卡並重開遊戲");
            var cards=(master??CardMaster.GetInstanceForBattle()).GetAllParameters().Where(c=>c!=null).OrderBy(c=>c.CardId).ToList();
            if(cards.Count==0) throw new InvalidDataException("卡片資料未載入");
            var rows=new StringBuilder();
            foreach(var c in cards)
            {
                foreach(object value in new object[]{c.CardId,c.Clan,c.CharType,c.Cost,c.Atk,c.Life,c.EvoAtk,c.EvoLife,
                    c.BaseCardId,c.NormalCardId,c.FoilCardId,c.Skill,c.SkillTiming,c.SkillCondition,c.SkillTarget,c.SkillOption,c.SkillPreprocess})
                {
                    var v=Convert.ToString(value,System.Globalization.CultureInfo.InvariantCulture)??"";
                    rows.Append(v.Length).Append(':').Append(v);
                }
            }
            var plugins=Directory.GetFiles(BepInEx.Paths.PluginPath,"*.dll",SearchOption.AllDirectories)
                .Select(f=>Path.GetFileName(f).ToLowerInvariant()+"="+FileHash(f)).OrderBy(v=>v,StringComparer.Ordinal);
            return string.Join("|",AutoUpdater.CurrentVersion,BaseHash,FileHash(Path.Combine(Application.dataPath,"Managed","Assembly-CSharp.dll")),
                FileHash(typeof(AlterSync).Assembly.Location),Digest(string.Join("\n",plugins)),Digest(rows.ToString()));
        }
        internal static string Check(string expected=null)
        {
            try
            {
                string actual=Build();
                string error=expected==null?null:Difference(actual,expected);
                if(error==null)
                {
                    Manifest=actual;
                    Plugin.Logger.LogInfo("[AlterSync] Alter 環境驗證完成 "+actual);
                    return null;
                }
                Manifest=null;
                Notify(error);
                return error;
            }
            catch(Exception e)
            {
                string error="環境驗證失敗，"+e.Message;
                Manifest=null;
                Notify(error);
                return error;
            }
        }

        // 同一份資料按房主、客方排序。隱藏區只傳數量。
        private static string Player(BattlePlayerBase p)
        {
            var field=p.ClassAndInPlayCardList.Select(c=>string.Join(":",c.CardId,c.Atk,c.Life,c.IsEvolution?1:0));
            return string.Join(",",p.Turn,p.Pp,p.PpTotal,p.CurrentEpCount,p.HandCardList.Count,p.DeckCardList.Count,
                p.CemeteryList.Count,string.Join("/",field));
        }

        [HarmonyPatch(typeof(RealTimeNetworkAgent),"EmitMsgUriPack",new[]{typeof(Dictionary<string,object>),typeof(bool),typeof(bool),typeof(int),typeof(bool)})]
        [HarmonyPrefix]
        private static void Attach(Dictionary<string,object> __0)
        {
            if(!OnlineRuntime.IsEnabled || __0==null || !__0.TryGetValue("uri",out object name)) return;
            try
            {
                string uri=name.ToString();
                if(uri=="InitRoomBattle")
                {
                    __0["sbAlter"]=Manifest!=null && Check(Manifest)==null ? Manifest : "";
                    return;
                }
                if(!SyncTrace.Tracks(uri)) return;
                var mgr=GameMgr.GetIns()._battleMgr;
                var a=mgr.GetBattlePlayer(true);
                var b=mgr.GetBattlePlayer(false);
                if(a.IsPlayer==b.IsPlayer) throw new InvalidDataException("無法確認玩家視角");
                __0["sbState"]=a.IsPlayer==OnlineRuntime.IsServerRunning?Player(a)+"|"+Player(b):Player(b)+"|"+Player(a);
            }
            catch(Exception ex) { Plugin.Logger.LogWarning("[AlterSync] 無法取得狀態 "+ex.Message); }
        }
    }
}
