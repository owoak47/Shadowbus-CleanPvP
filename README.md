# Shadowbus CleanPvP Edition（繁體中文潔淨雙人對戰版）

基於開源專案 **[AraragiHoozuki/Shadowbus](https://github.com/AraragiHoozuki/Shadowbus)**（v2.5.1）客製化的雙人私人對戰版本，主打 **一次下載終身從 GitHub 自動更新**、**預設 Radmin VPN 低延遲直連**、**60 秒對戰斷線重連保護** 與 **防卡死逃生保護**。

---

## ⚠️ 版權與免責聲明 / Copyright & Disclaimer

1. **原作者致謝（Open-Source Attribution）**：
   - 本專案修改自開源專案 **[AraragiHoozuki/Shadowbus](https://github.com/AraragiHoozuki/Shadowbus)**，其原始核心架構、離線與 Socket.IO 連線引擎版權皆歸原作者 **AraragiHoozuki** 及原專案貢獻者所有。
2. **遊戲資產版權聲明（Cygames, Inc.）**：
   - 《Shadowverse（闇影詩章）》及其所有美術、音訊、卡片文字與遊戲主程式之智慧財產權皆歸 **Cygames, Inc.** 所有。
   - **本儲存庫及 Release 均不包含任何 Cygames 官方遊戲主程式、加密資源檔或素材檔案**，亦不提供任何繞過 Steam / DMM 平台驗證之工具。使用者必須自行透過合法管道擁有原版遊戲。
3. **非營利與使用風險**：
   - 本專案僅供個人學習、技術研究與朋友間非營利離線／私人對戰使用，與 Cygames, Inc. 及任何官方團隊無關。請勿將本工具用於商業用途或干擾任何第三方伺服器運作。

---

## v2.5.1-pvp.7 私人素材同步（選用）

已安裝具備自動更新功能的 CleanPvP，請先從 Steam 啟動，等左上角出現下載完成提示，正常關閉後再從 Steam 開啟。房主與朋友都要升級。正在進行的對戰不會被強制更新。

### 朋友端

1. 在同一個 Radmin VPN 網路內，複製信任的房主私下提供的整行 `SV7:` 配對碼。朋友端不需安裝 ShadowAlter、Anaconda 或房主工具。
2. 在遊戲標題畫面按 **F7 → 貼上配對碼 → 配對並同步**。請僅向有權提供這些資料的房主取得素材。每碼限用一次，有效 15 分鐘。
3. 首次若沒有素材，完整資料約 14.3 GB，請預留足夠的空間供暫存和備份。等畫面提示已備妥，正常關閉遊戲，從 Steam 重開套用。大量檔案套用時需等待驗證。
4. 此後從 Steam 開啟時會檢查已配對的素材清單，缺少或損壞時才向房主下載。主機離線時保留原檔，按 F7 可重新檢查。中途中斷會保留已完成的整份檔案。同步期間不會覆寫正在使用的檔案。

配對後的授權由 Windows 使用者帳號保護。F7「解除配對」可移除本機授權，不會刪除遊戲檔案。狀態記錄在 `%LOCALAPPDATA%\ShadowbusCleanPvP\PrivateSync\status.log`。房主更換 Radmin 位址或憑證時需重新配對。

### 房主端

- 僅房主需要 `Shadowbus-Radmin-Host-v2.5.1-pvp.7.zip`。解壓到遊戲主目錄。手動啟動 `開啟Radmin資源同步伺服器.cmd`，分享期間保留視窗，遊戲本身不用開著。
- 啟動器使用系統管理員權限的 Anaconda Prompt，需安裝在 `C:\ProgramData\anaconda3`，Python 3.11 以上且有 cryptography 和 pywin32。服務檢查 Radmin 介面並將 TCP 29605 限制在該介面的 VPN 位址，啟動時新增專用防火牆規則，按 Q 正常結束會移除。若強制關窗，規則可能殘留。
- 將視窗中的 `SV7:` 整行私下交給一位朋友。Enter 產生下一組並使上一組未使用的碼失效。按 R 撤銷全部授權並中止連線，按 Q 關閉服務並保留已配對名單。請勿公開配對碼、私人索引或授權檔。
- 此版限定已核對的繁中與 Alter 相容資料組，共 52,791 個檔案。房主的卡檔或素材若不符會拒絕傳送。只傳送指定編號且通過 SHA-256 驗證的檔案，不提供目錄瀏覽。清單版本改變時須更新程式。請勿使用舊的 HTTP 資源同步工具。
- GitHub 僅提供程式碼及工具，不包含遊戲檔案、房主位址、私人配對資訊或完整素材索引。



## 本機同步（不用私人連線也可使用）

`v2.5.1-pvp.6` 已把 Shadowbus Asset Sync 內建在 `Shadowbus.dll`。雙方都使用同一版即可。

1. 有自動更新功能的舊版玩家直接從 Steam 開啟遊戲。等左上角出現下載完成提示後，正常關閉遊戲。
2. 等 Steam 顯示遊戲已停止，再從 Steam 開啟。新版會在遊戲啟動時檢查本機資料。無須下載另一個 DLL、壓縮包或執行 CMD。若發布當下已在遊戲內，下一次啟動才會檢查新版。
3. 在 `BepInEx/LogOutput.log` 搜尋 `[AssetSync]` 或 `Shadowbus Asset Sync`。同步結果在 `BepInEx/ShadowbusAssetSync/last.log`。已安裝獨立預載器 1.0.0 的玩家由原預載器執行，不會重複掃描。

### 本機素材來源

沒有配對時，同步器只讀取本機已取得的相容資料。既有卡檔與素材完整時可直接使用。GitHub 不提供遊戲本體、卡片資料或素材。

- 內建版會讀取 `Mods/shadowalter_path.txt`、`Mods/asset_source.txt` 的本機路徑，也會搜尋固定磁碟根目錄的 `ShadowAlter`、`sv_mod/ShadowAlter`、`ShadowAlter-en` 與桌面及下載目錄的常見安裝位置。
- 若來源裝在其他位置，可在 `BepInEx/config/Shadowbus.AssetSync.sources.txt` 每行填一個本機資料夾完整路徑。這個檔案存在時只使用列出的來源。建議填含 `ShadowAlter-en` 和 `tmp` 的上層目錄，或含 `manifest.db` 和 `cardmaster` 的相容備份資料夾。
- 開啟 Steam 版前請先關閉 ShadowAlter。卡檔採用已核對的 `base`、`server-cardmaster` 或相容備份，排除暫時的 `active`。不相容或缺少來源時保留原檔。首次補齊大量素材可能較久，請等遊戲載入。
- 同大小的現有素材在初次背景檢查後，若發現異常會於下一次啟動修復。舊檔備份位於遊戲的 LocalLow 資料目錄下的 `ShadowbusAssetBackup`。若要停用，請將 `BepInEx/config/shadowbus.local.assetsync.cfg` 中的 `Enabled` 設為 `false`。



## ✨ 主要客製化特色

- **一次下載，自動從 GitHub 更新**：`Shadowbus.dll` 內建背景檢查機制，每次開啟遊戲會自動比對最新 Release，發現新版自動下載驗證並在關閉遊戲時無痛套用。
- **預設自動走 Radmin VPN 低延遲直連**：開房時自動偵測本機 Radmin VPN 網卡（`26.x.x.x`），免手動改設定檔；未開啟 Radmin 時自動退回內建免防火牆 SSH 加密隧道。
- **對戰中 60 秒斷線重連保護**：牌局中若任一方暫時斷線，伺服器保留座位與待同步封包 **60 秒**（可在設定檔 `DisconnectGraceSeconds` 調整），期間重新連回即可無縫接續牌局。
- **潔淨卡池與防卡死保護**：
  - 卡片持有上限回歸正常的 **3 張**（隱藏測試／劇情／Token 卡），戰績與 BP/MP 歸零、段位設為合法初階（Beginner 0），保留造型與卡背。
  - 「連線錯誤」視窗右上角提供單一原生 **`X`** 關閉鈕，可直接返回主頁面而不必退回標題畫面。
  - 連續讀取超過 **8 秒**（或讀取期間發生異常）右上角自動出現 **「返回大廳 (F8)」** 逃生按鈕，隨時按鍵盤 **`F8`** 亦可安全返回主頁面。

---

## 🎮 完整安裝與對戰流程

### 一、首次安裝（只需做一次，之後全自動更新）

1. **準備 Radmin VPN（低延遲直連）**
   - 安裝並開啟 **Radmin VPN**。
   - 點「網路 → 加入現有網路」，輸入房主私訊提供的 **網路名稱** 與 **密碼**，確認列表顯示綠燈在線（加入過一次後，之後開機皆會自動連線）。
2. **準備《Shadowverse》遊戲主程式**
   - 透過 Steam 安裝已入庫之《Shadowverse》（若商店頁面已隱藏，可按 `Win + R` 輸入 `steam://install/453480` 觸發官方下載）。
3. **首次補齊遊戲素材（若本機已有完整 `LocalLow` 素材可跳過）**
   - 若本機尚未具備完整的 `AppData\LocalLow\Cygames\Shadowverse\` 素材，可先透過合法取得之本機素材備份或啟動器補齊後關閉。
4. **下載並安裝本版模組**
   - 前往 **[Releases 最新版本](https://github.com/owoak47/Shadowbus-CleanPvP/releases/latest)** 下載：
     - `Shadowbus.dll` → 放入 `Shadowverse\BepInEx\plugins\Shadowbus.dll`（需已安裝 BepInEx 6 Unity.Mono x86 與 `Newtonsoft.Json.dll`）
5. **從 Steam 啟動**
   - 啟動時會自動檢查本機素材和外掛更新。要開房時，請確認雙方使用相同版本、已連上同一個 Radmin VPN 網路，且房主防火牆允許對戰所需的 TCP 29600 連線。

---

### 二、平時開打流程（雙方皆可當房主）

- **開房方**：
  1. 確認 Radmin VPN 綠燈在線。
  2. 進遊戲點 **對戰 → 私人對戰 → 建立對戰室**（系統會自動偵測 Radmin IP 並產出 `SV-...` 房號）。
  3. 複製整串 `SV-...` 房號貼給對手。
- **加入方**：
  1. 複製對方給的 `SV-...` 房號。
  2. 進遊戲點 **對戰 → 私人對戰 → 進入對戰室** → 點右下角 **「貼上」** → **「決定」** 即可開打！

---

### 三、防斷線與防卡死小技巧

- **自動更新**：每次進遊戲會在背景自動檢查 GitHub 新版；下載完成後左上角會顯示綠色提示，重開遊戲自動生效。
- **對戰中斷線保護**：牌局中若有人暫時斷線，房間會保留座位 **60 秒**，對方重新連回即可直接接續牌局。
- **誤點離線按鈕跳「連線錯誤」**：直接點視窗右上角的 **`X`** 即可返回主頁面。
- **讀取畫面卡住**：等待 8 秒點右上角 **「返回大廳 (F8)」**，或直接按鍵盤 **`F8`** 安全跳回大廳。
