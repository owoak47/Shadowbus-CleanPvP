# Shadowbus CleanPvP Edition（以 ShadowAlter 資源為基準的繁中雙人對戰版）

本專案以 **ShadowAlter（最終補丁資源與 `card_master_1`）為唯一標準基準**，搭配基於開源 **[AraragiHoozuki/Shadowbus](https://github.com/AraragiHoozuki/Shadowbus)**（v2.5.1）客製化的繁體中文潔淨雙人對戰模組：
- **所有玩家統一以 ShadowAlter 下載的 13.6 GB 素材與 `card_master_1` 為準**，徹底避免不同版本卡檔導致的對戰不同步（Desync）。
- **單檔解壓即用**、**開遊戲自動從 GitHub 更新**、**預設 Radmin VPN 低延遲直連**、**斷線重連保護與 `F9` 秒結算**。

---

## ⚠️ 版權與免責聲明 / Copyright & Disclaimer

1. **原作者致謝（Open-Source Attribution）**：
   - 本專案修改自開源專案 **[AraragiHoozuki/Shadowbus](https://github.com/AraragiHoozuki/Shadowbus)**，其原始核心架構、離線與 Socket.IO 連線引擎版權皆歸原作者 **AraragiHoozuki** 及原專案貢獻者所有。
2. **遊戲資產版權聲明（Cygames, Inc.）**：
   - 《Shadowverse（闇影詩章）》及其所有美術、音訊、卡片文字與遊戲主程式之智慧財產權皆歸 **Cygames, Inc.** 所有。
   - **本儲存庫及 Release 均不包含任何 Cygames 官方遊戲主程式、加密資源檔或素材檔案**，亦不提供任何繞過平台驗證之工具。使用者必須自行透過合法管道擁有原版遊戲。
3. **非營利與使用風險**：
   - 本專案僅供個人學習、技術研究與朋友間非營利離線／私人對戰使用，與 Cygames, Inc. 及任何官方團隊無關。請勿將本工具用於商業用途或干擾任何第三方伺服器運作。

---

## 🎮 新手 3 步快速安裝（以 ShadowAlter 為主，只需做一次）

> **架構說明**：因為 `ShadowAlter.exe` 啟動時會清理自身目錄內的額外模組檔，所以我們採 **「ShadowAlter 負責提供統一資源與最新卡檔 ＋ Steam `Shadowverse\` 掛載繁中雙人模組」** 的共存方式，兩邊互不干擾、一鍵切換！

1. **準備 ShadowAlter 與 Radmin VPN**
   - 安裝並開啟 **Radmin VPN** → 加入房主私訊提供的網路名稱與密碼（綠燈在線）。
   - 準備好 **ShadowAlter** 啟動器（並確保 Steam 端已有《Shadowverse》主程式；若商店隱藏，按 `Win + R` 輸入 `steam://install/453480`）。
2. **下載並解壓單一模組包**
   - 前往 **[Releases 最新版本](https://github.com/owoak47/Shadowbus-CleanPvP/releases/latest)**，**只要下載 `Shadowbus_CleanPvP_Pack.rar`**（約 5.6 MB），全部解壓覆蓋進 `Shadowverse\` 根目錄。
3. **雙擊 `Start_CleanPvP.cmd` 照選單按數字**
   - **首次先按 `[3]`**：開啟 **ShadowAlter** 完整下載 13.6 GB 官方素材與最新 `card_master_1`（進到標題畫面後即可關閉）。
   - **接著按 `[2]`（新手首次設定）**：一鍵把 ShadowAlter 載好的統一素材與 `card_master_1` 同步進繁中版 ＋ 自動放行僅限 Radmin（`26.0.0.0/8`）的開房防火牆 ＋ 自動從 GitHub 更新並啟動遊戲！
   - **以後平常玩**：
     - 直接按 **`Enter` 或 `[1]`**：自動檢查 GitHub 更新 ＋ 開啟 **繁中雙人對戰版**。
     - 按 **`[3]`**：隨時單開 **ShadowAlter**。
     - 按 **`[4]`**：僅重新設定 Radmin 開房防火牆（`TCP 29600`）。

---

## ⚔️ 平時雙人開打流程（雙方皆可當房主）

- **開房方**：確認 Radmin VPN 綠燈在線 → 進遊戲點 **對戰 → 私人對戰 → 建立對戰室** → 複製整串 **`SV-...`** 房號傳給對手。
- **加入方**：複製 **`SV-...`** 房號 → 進遊戲點 **對戰 → 私人對戰 → 進入對戰室** → 點右下角 **「貼上」** → **「決定」** 開打！

---

## ✨ 內建功能與防卡死保護

- **以 ShadowAlter 為統一基準防不同步**：自動同步 `card_master_1` 並自動停用原版示範改卡 `.json`，確保雙方牌局運算一致。
- **開遊戲自動從 GitHub 更新**：`Shadowbus.dll` 內建 `AutoUpdater`，每次開遊戲會自動檢查最新 Release 並於下次重開無痛套用。
- **預設自動走 Radmin VPN 直連**：開房自動偵測 `26.x.x.x` 網卡，免改設定檔；未開 Radmin 時自動退回內建免防火牆 SSH 隧道。
- **斷線重連保護 ＋ `F9` 立刻判勝**：對戰中對手斷線保留座位 **15 秒** 供重連；若已分勝負或對方強退，點右上角 **`對手斷線 — 立刻結束判勝 (F9)`**（或按 `F9`）即可立刻結算回房間。
- **防卡死保護**：
  - 「連線錯誤」視窗右上角提供單一原生 **`X`** 直接返回主頁面。
  - 連續讀取超過 **8 秒** 右上角出現 **「返回大廳 (F8)」** 按鈕，或隨時按鍵盤 **`F8`** 安全跳回大廳。
- **潔淨卡池**：卡片持有上限回歸正常的 **3 張**、隱藏測試／劇情／Token 卡、戰績歸零且段位設為合法初階（Beginner 0）。
