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
     - `Sync_And_Launch_CleanPvP.cmd` → 放入 `Shadowverse\` 根目錄（一鍵同步素材 ＋ GitHub 自動更新 ＋ 啟動繁中雙人版）
     - `Launch_ShadowAlter.cmd` → 放入 `Shadowverse\` 根目錄（選用：想單開連進 ShadowAlter 時雙擊即可，自動修正 TEMP 權限不閃退）
     - `Setup_Radmin_Host.cmd` → 放入 `Shadowverse\` 根目錄
5. **放行 Radmin 專用防火牆（想當房主開房必做，只做一次）**
   - 雙擊 **`Setup_Radmin_Host.cmd`**，跳出系統管理員確認按 **「是」**。
   - *此規則僅允許 Radmin 虛擬內網 `26.0.0.0/8` 連入 `TCP 29600`，不會對公網開放。*
6. **一鍵同步素材 ＋ 自動更新 ＋ 啟動遊戲**
   - 雙擊 **`Sync_And_Launch_CleanPvP.cmd`**：
     - 若偵測到 `LocalLow` 缺少素材或 `card_master_1`，會提示輸入本機素材／ShadowAlter 資料夾路徑並自動增量同步（已存在則秒跳過）。
     - 自動檢查 GitHub 最新 Release 並更新 `Shadowbus.dll`。
     - 自動透過 Steam 啟動繁中雙人版《Shadowverse》。

*(選用：若房主私下提供自架 Radmin 內網鏡像網址或 `.zip` 連結，也可使用 `Sync_Assets.cmd` 貼上私訊網址進行增量同步。)*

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
