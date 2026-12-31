# Shadowbus CleanPvP Edition (繁體中文潔淨雙人對戰版)

> **原作者致謝與版權聲明 / Credits & Copyright Notice**
> - 本專案基於開源專案 **[AraragiHoozuki/Shadowbus](https://github.com/AraragiHoozuki/Shadowbus)**（v2.5.1）進行二次修改與客製化，原始核心架構與離線／連線引擎版權歸原作者 **AraragiHoozuki** 所有。
> - **本儲存庫不包含任何 Cygames 官方遊戲主程式或素材檔案**。使用者需自行透過 Steam 安裝原版《Shadowverse》並具備合法遊戲資源。

## 主要客製化特色

1. **一次下載，自動從 GitHub 更新**：
   - `Shadowbus.dll` 內建 `AutoUpdater`：每次開啟遊戲時會在背景自動檢查本專案最新的 GitHub Release，發現新版會自動下載驗證並在關閉遊戲時無痛套用。
   - 另附 `一鍵更新並啟動_Shadowverse.cmd`：雙擊即可先從 GitHub 拉取最新版 `Shadowbus.dll` 再啟動 Steam 遊戲。
2. **預設優先使用 Radmin VPN 低延遲直連**：
   - 開房時自動偵測本機 Radmin VPN 網卡（`26.x.x.x`），免手動改設定檔即享低延遲點對點直連；未開啟 Radmin 時自動退回內建免防火牆 SSH 加密隧道。
3. **對戰中 60 秒斷線重連保護**：
   - 牌局中若任一方暫時斷線，伺服器會保留座位與待同步封包 **60 秒**（可在設定檔 `DisconnectGraceSeconds` 調整），期間連回即可無縫接續對戰。
4. **潔淨卡池與介面體驗優化**：
   - 卡片持有上限調整為正常的 **3 張**（移除異常的 99 張顯示），隱藏測試／劇情／Token 卡。
   - 戰績、勝場、BP/MP 歸零，段位設為合法初階（Beginner 0），保留造型與卡背。
   - 「連線錯誤」視窗右上角提供單一原生 `X` 關閉鈕，可直接返回主頁面而不必退回標題畫面。
   - 新增 **讀取逾時（8 秒）或隨時按 `F8` 返回大廳** 防卡死保護。

## 安裝與啟動流程（只需做一次，之後全自動更新）

1. **準備素材（首次）**：先透過 Steam 安裝《Shadowverse》，若缺少 13.6 GB 遊戲素材，先用 ShadowAlter 簡易開啟載完素材即可關閉 ShadowAlter。
2. **安裝本版模組**：從右側 **[Releases](https://github.com/owoak47/Shadowbus-CleanPvP/releases/latest)** 下載：
   - `Shadowbus.dll` → 放進 Steam 遊戲目錄 `Shadowverse\BepInEx\plugins\Shadowbus.dll`
   - `Sync_And_Launch_CleanPvP.cmd` → 放進 Steam 遊戲根目錄 `Shadowverse\`
   - `Setup_Radmin_Host.cmd` → 若要當房主用 Radmin 直連，執行一次放行僅限 Radmin（`26.0.0.0/8`）的 `TCP 29600` 防火牆規則。
3. **一鍵同步素材 + 自動從 GitHub 更新 + 啟動**：
   - 雙擊 **`Sync_And_Launch_CleanPvP.cmd`**：
     - 若偵測到 `LocalLow` 缺少素材或 `card_master_1`，會自動把你本機 ShadowAlter 載好的素材與 `card_master_1` 搬移到 Steam `LocalLow`（已存在則直接跳過）。
     - 自動檢查 GitHub 最新 Release 並更新 `Shadowbus.dll`。
     - 自動啟動 Steam 繁中雙人版《Shadowverse》！
4. **（選用）私人鏡像同步 `Sync_Assets.cmd`**：也可貼上房主私訊提供的自架鏡像網址（如 Radmin 內網 `http://26.x.x.x:29605`）或 `.zip` 連結進行增量同步。
