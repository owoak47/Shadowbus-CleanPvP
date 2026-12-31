using BepInEx;
using System;
using System.Diagnostics;
using System.IO;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using UnityEngine;

namespace Shadowbus.AssetSync
{
    internal sealed class PrivateSync : MonoBehaviour
    {
        static readonly string User=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ShadowbusCleanPvP","PrivateSync");
        static readonly string Pair=Path.Combine(User,"friend.dpapi");
        static readonly string Target=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            @"AppData\LocalLow\Cygames\Shadowverse");
        static readonly string Journal=Path.Combine(User,"status.log");

        volatile string message="從房主取得一次性配對碼，複製後在此貼上。";
        volatile bool busy,paired,announce;
        bool panel;
        float until;
        volatile bool stopping;
        volatile AssetLink connection;
        string entry="";
        static bool IsBlocked() => Process.GetProcessesByName("Shadowverse").Length>1 ||
            Process.GetProcessesByName("ShadowAlter").Length>0;
        static string ReadPair()
        {
            RemoteCatalog.CheckPath(Pair);
            return Encoding.ASCII.GetString(PairStore.ConvertBytes(File.ReadAllBytes(Pair),false));
        }
        void Notify(string text)
        {
            message=text;
            announce=true;
            try
            {
                RemoteCatalog.CheckPath(Journal);
                Directory.CreateDirectory(User);
                File.AppendAllText(Journal,DateTime.Now.ToString("s")+" "+text+Environment.NewLine);
            }
            catch { }
        }
        void Awake()
        {
            paired=File.Exists(Pair);
            if (!paired) return;
            try
            {
                if (IsBlocked()) { Notify("請先關閉 ShadowAlter 或另一個遊戲程序。"); return; }
                AssetLink.Parse(ReadPair(),false);
                var catalog=new RemoteCatalog(Target,User,RemoteCatalog.ExpectedIndex());
                int applied=catalog.Apply();
                if (applied>0) Notify("已套用 "+applied+" 個對戰資料檔。");
            }
            catch (Exception ex) { Notify("套用私人資料未完成，保留原檔。"+ex.GetType().Name); }
        }
        void Start()
        {
            if (paired) Begin(null);
            else until=Time.unscaledTime+15;
        }
        void Begin(string code)
        {
            if (busy || stopping) return;
            busy=true;
            message="正在確認私人分享服務…";
            new Thread(()=>Worker(code)){ IsBackground=true,Priority=System.Threading.ThreadPriority.BelowNormal }.Start();
        }
        void Worker(string code)
        {
            try
            {
                if (IsBlocked()) { Notify("請先關閉 ShadowAlter 或另一個遊戲程序。"); return; }
                bool first=code!=null;
                var fields=AssetLink.Parse(first?code:ReadPair(),first);
                // 配對過的朋友先在本機比對。檔案符合時不需要連上 VPN，也不下載網路清單。
                var catalog=new RemoteCatalog(Target,User,RemoteCatalog.ExpectedIndex());
                var need=catalog.Plan(t=>{ if (stopping) throw new OperationCanceledException(); message=t; },out int staged);
                int bytes=0;
                foreach (var item in need) bytes+=item.Size;
                if (stopping) return;
                if (first || need.Count!=0)
                {
                    string token=first?AssetLink.Token():fields[3];
                    using (var link=AssetLink.Connect(fields))
                    {
                        connection=link;
                        if (stopping) return;
                        link.Login(token,first?fields[3]:null);
                        if (first)
                        {
                            fields[3]=token;
                            RemoteCatalog.Store(Pair,PairStore.ConvertBytes(Encoding.ASCII.GetBytes(string.Join(":",fields)),true));
                            paired=true;
                        }
                        var index=link.Index(RemoteCatalog.IndexLength);
                        if (AssetLink.Hash(index)!=RemoteCatalog.IndexDigest) throw new InvalidDataException();
                        if (need.Count>0)
                            catalog.Fetch(link,need,t=>{ if (stopping) throw new OperationCanceledException(); message=t; });
                    }
                }
                if (staged+need.Count>0)
                    Notify("下載 "+need.Count+" 檔（"+bytes.ToString("N0")+" 位元組），已有 "+(staged+need.Count)+" 檔備妥。請重開遊戲。");
                else Notify("卡檔及技能說明符合 Alter 基準，本次下載 0 檔。");
            }
            catch (FormatException) { Notify("配對碼格式不正確，請完整複製 SV7 開頭的一行。"); }
            catch (AuthenticationException) { Notify("無法核對房主憑證。請向房主重新取得配對碼。"); }
            catch (UnauthorizedAccessException) { Notify("授權失敗，請確認寫入權限，或請房主按 Enter 換新碼。"); }
            catch (InvalidDataException) { Notify("清單或檔案不符，請確認房主使用 .9 兩檔分享工具。"); }
            catch (InvalidOperationException e) when (e.Message=="空間不足") { Notify("可用磁碟空間不足，請清出空間再試。"); }
            catch (InvalidOperationException e) when (e.Message=="Radmin") { Notify("請先連上 Radmin VPN。"); }
            catch (CryptographicException) { Notify("無法讀取此 Windows 帳號的授權，請重新配對。"); }
            catch (Exception ex)
            {
                if(!stopping) Notify("服務離線或同步中斷。已保留完成的檔案，按 F7 重試。"+ex.GetType().Name);
            }
            finally { connection=null; busy=false; }
        }
        void OnDestroy()
        {
            stopping=true;
            try { connection?.Dispose(); } catch { }
        }
        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F7)) panel=!panel;
            if (announce) { announce=false; until=Time.unscaledTime+14; }
        }
        void OnGUI()
        {
            if (!panel)
            {
                if (!busy && Time.unscaledTime>until) return;
                string hint=busy||paired||announce?message:"F7  私人對戰資料同步";
                if(GUI.Button(new Rect(16,126,Math.Min(540,Screen.width-32),38),hint)) panel=true;
                return;
            }
            float width=Math.Min(590,Screen.width-24);
            var rect=new Rect((Screen.width-width)/2,(Screen.height-292)/2,width,292);
            GUI.Box(rect,"");
            GUILayout.BeginArea(new Rect(rect.x+15,rect.y+12,width-30,267),GUI.skin.window);
            GUILayout.Label("私人對戰資料同步    /    Radmin VPN    ·    F7 關閉");
            GUILayout.Space(6);
            GUILayout.Label(message, GUILayout.Height(46));
            bool previousEnabled=GUI.enabled;
            GUI.enabled=!busy;
            GUILayout.BeginHorizontal();
            entry=GUILayout.PasswordField(entry,'*',160,GUILayout.Height(32));
            if(GUILayout.Button("貼上配對碼",GUILayout.Width(130),GUILayout.Height(32)))
            {
                string value=(GUIUtility.systemCopyBuffer??"").Replace("\r","").Replace("\n","");
                entry=value.Trim().Length<=160?value.Trim():"";
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(5);
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("配對並同步",GUILayout.Height(36))){Begin(entry.Trim());entry="";}
            GUI.enabled=paired&&!busy;
            if(GUILayout.Button("重新檢查",GUILayout.Height(36))) Begin(null);
            if(GUILayout.Button("解除配對",GUILayout.Height(36)))
            {
                try { RemoteCatalog.CheckPath(Pair); File.Delete(Pair); paired=false; Notify("已移除本機授權，保留遊戲檔案。"); }
                catch { Notify("無法移除授權，請檢查資料夾權限。"); }
            }
            GUILayout.EndHorizontal();
            GUI.enabled=previousEnabled;
            GUILayout.Space(4);
            GUILayout.Label("只向信任的房主取得卡檔和技能說明，最多 18.13 MB，重開套用。");
            if(GUILayout.Button("關閉面板",GUILayout.Height(30))) panel=false;
            GUILayout.EndArea();
        }
    }
}

