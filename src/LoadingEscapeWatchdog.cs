using System;
using System.Reflection;
using Cute;
using UnityEngine;
using Wizard;

namespace Shadowbus
{
    /// <summary>
    /// Watches for stuck/timed-out loading screens (e.g. > 8s continuous loading or an unhandled
    /// exception during scene transition) and shows a top-right button to jump safely back to MyPage.
    /// Also supports pressing F8 at any time to return to MyPage.
    /// </summary>
    internal sealed class LoadingEscapeWatchdog : MonoBehaviour
    {
        private const float TimeoutSeconds = 8.0f;

        private float _loadingElapsed;
        private bool _exceptionDuringLoad;
        private bool _showButton;
        private float _lastCheckTime;
        private bool _cachedLoadingActive;

        private GUIStyle _buttonStyle;
        private Texture2D _bgNormal;
        private Texture2D _bgHover;

        private void OnEnable()
        {
            Application.logMessageReceived += OnUnityLog;
        }

        private void OnDisable()
        {
            Application.logMessageReceived -= OnUnityLog;
        }

        private void OnUnityLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Exception && (_cachedLoadingActive || _loadingElapsed > 0.2f))
            {
                _exceptionDuringLoad = true;
                _showButton = true;
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F8))
            {
                ReturnToLobby();
                return;
            }

            if (Input.GetKeyDown(KeyCode.F9) && Server.OnlineRuntime.IsWaitingForOpponentReconnect)
            {
                Server.OnlineRuntime.ForceFinishPendingDisconnect();
                return;
            }

            if (Time.unscaledTime - _lastCheckTime >= 0.25f)
            {
                _lastCheckTime = Time.unscaledTime;
                _cachedLoadingActive = DetectLoadingActive();
            }

            if (_cachedLoadingActive)
            {
                _loadingElapsed += Time.unscaledDeltaTime;
                if (_loadingElapsed >= TimeoutSeconds || _exceptionDuringLoad)
                {
                    _showButton = true;
                }
            }
            else
            {
                if (_loadingElapsed > 0f)
                {
                    _loadingElapsed = 0f;
                    _exceptionDuringLoad = false;
                    _showButton = false;
                }
            }
        }

        private static bool DetectLoadingActive()
        {
            try
            {
                if (Toolbox.NetworkManager != null && Toolbox.NetworkManager.isConnect)
                    return true;

                UIManager ui = UIManager.GetInstance();
                if (ui == null)
                    return false;

                Type t = ui.GetType();
                string[] boolMembers = { "IsLoading", "isLoading", "isNowLoading", "IsNowLoading", "isSceneChanging" };
                foreach (string name in boolMembers)
                {
                    PropertyInfo prop = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (prop != null && prop.PropertyType == typeof(bool) && (bool)prop.GetValue(ui, null))
                        return true;

                    FieldInfo field = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (field != null && field.FieldType == typeof(bool) && (bool)field.GetValue(ui))
                        return true;
                }

                // Also check common NowLoading canvas/object active state
                FieldInfo loadingObjField = t.GetField("nowLoading", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    ?? t.GetField("_nowLoading", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (loadingObjField != null)
                {
                    object val = loadingObjField.GetValue(ui);
                    if (val is GameObject go && go != null && go.activeInHierarchy)
                        return true;
                    if (val is Component comp && comp != null && comp.gameObject != null && comp.gameObject.activeInHierarchy)
                        return true;
                }
            }
            catch { }

            return false;
        }

        private void EnsureStyles()
        {
            if (_buttonStyle != null)
                return;

            _bgNormal = MakeTex(new Color(0.08f, 0.16f, 0.30f, 0.92f));
            _bgHover = MakeTex(new Color(0.14f, 0.30f, 0.55f, 0.96f));

            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _buttonStyle.normal.textColor = Color.white;
            _buttonStyle.hover.textColor = Color.white;
            _buttonStyle.active.textColor = new Color(0.85f, 0.95f, 1f);
            _buttonStyle.normal.background = _bgNormal;
            _buttonStyle.hover.background = _bgHover;
            _buttonStyle.active.background = _bgHover;
        }

        private static Texture2D MakeTex(Color color)
        {
            Texture2D tex = new Texture2D(2, 2);
            Color[] pix = { color, color, color, color };
            tex.SetPixels(pix);
            tex.Apply();
            return tex;
        }

        private void OnGUI()
        {
            Server.AlterSync.Draw();
            bool waitingReconnect = Server.OnlineRuntime.IsWaitingForOpponentReconnect;
            if (!_showButton && !waitingReconnect)
                return;

            EnsureStyles();
            const float width = 300f;
            const float height = 48f;
            float y = 20f;

            if (waitingReconnect)
            {
                Rect rRect = new Rect(Screen.width - width - 20f, y, width, height);
                if (GUI.Button(rRect, "對手斷線 — 立刻結束判勝 (F9)", _buttonStyle))
                {
                    Server.OnlineRuntime.ForceFinishPendingDisconnect();
                }
                y += height + 10f;
            }

            if (_showButton)
            {
                Rect rect = new Rect(Screen.width - width - 20f, y, width, height);
                string label = _exceptionDuringLoad
                    ? "讀取異常 — 返回大廳 (F8)"
                    : $"讀取逾時 ({(int)_loadingElapsed}s) — 返回大廳 (F8)";

                if (GUI.Button(rect, label, _buttonStyle))
                {
                    ReturnToLobby();
                }
            }
        }

        private void ReturnToLobby()
        {
            Plugin.Logger.LogInfo("[LoadingEscape] Returning to MyPage (lobby) via timeout/F8 button.");
            _loadingElapsed = 0f;
            _exceptionDuringLoad = false;
            _showButton = false;

            try
            {
                if (Server.OnlineRuntime.IsServerRunning)
                {
                    Server.OnlineRuntime.StopServer();
                }
            }
            catch { }

            try
            {
                if (Toolbox.NetworkManager != null)
                {
                    Toolbox.NetworkManager.isConnect = false;
                    Toolbox.NetworkManager.isError = false;
                    Toolbox.NetworkManager.isTimeOut = false;
                    Toolbox.NetworkManager.ClearLastRequestTask();
                    if (Toolbox.NetworkManager.NetworkUI is NetworkUI nui)
                    {
                        nui.keepLastRequest = false;
                        nui.StopLoading();
                    }
                }
            }
            catch { }

            try
            {
                UIManager ui = UIManager.GetInstance();
                if (ui != null)
                {
                    ui.closeInSceneCenterLoading(force: true);
                    ui.CloseInSceneLoadingMatching();
                    ui.isErrorProc = false;
                    ui.isRetryProc = false;
                    ui.CreatFadeOpen();
                    ui.ChangeViewScene(UIManager.ViewScene.MyPage);
                }
            }
            catch (Exception ex)
            {
                Plugin.Logger.LogWarning($"[LoadingEscape] Error returning to MyPage: {ex.Message}");
            }
        }
    }
}
