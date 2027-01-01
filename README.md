# Shadowbus CleanPvP｜繁中私人對戰

**[下載 .17 完整模組包（RAR）](https://github.com/owoak47/Shadowbus-CleanPvP/releases/download/v2.5.1-pvp.17/Shadowbus_CleanPvP_Pack.rar)** · [查看版本與更新紀錄](https://github.com/owoak47/Shadowbus-CleanPvP/releases/latest)

兩位玩家都要有能從 Steam 啟動的《Shadowverse》一代，並加入同一個 [Radmin VPN](https://www.radmin-vpn.com/) 網路。雙方都能開房。加過好友後，下一次直接邀請就能玩，不必再貼房號。

## 1. 下載需要的檔案

| 你的情況 | 需要下載什麼 |
| --- | --- |
| 已有遊戲，第一次裝 CleanPvP | 下載上方的 `Shadowbus_CleanPvP_Pack.rar`，先做第 2、3 步。 |
| 已裝過舊版 CleanPvP | 這次也請覆蓋完整模組包。只更新 `Shadowbus.dll` 會漏掉新版啟動器和預載器。 |
| 啟動器提示卡檔或技能說明不符，手邊沒有備份 | 向朋友取得私人 Google Drive 連結與帳號授權，下載五卷到同一個資料夾。 |

**兩檔都相同就可以跳過五卷下載。** 需要五卷時，確認 `part1.rar` 到 `part5.rar` 都已下載完，用 WinRAR 從 `part1.rar` 解壓一次。保留解壓後的 `LocalLow_Assets`。五卷內的啟動器和模組較舊，請以 GitHub 模組包為準。無須安裝 ShadowAlter 或 Google Drive 電腦版。

## 2. 安裝模組

1. 關閉遊戲和 ShadowAlter。在 Steam 收藏庫右鍵點選《Shadowverse》，選 **管理 → 瀏覽本機檔案**。
2. 找到 `Shadowverse.exe`。若裝過舊版，先把 `Mods` 和 `BepInEx` 備份到遊戲目錄外。
3. 把 GitHub 模組包的**內容**解壓到這裡，合併同名資料夾並覆蓋舊版檔案。不要刪掉原本的個人設定。
4. 確認目錄如下。若 `Start_CleanPvP.cmd` 和 `Shadowverse.exe` 隔了一層資料夾，請將模組包內容往上移一層。

```text
Shadowverse/
├─ Shadowverse.exe
├─ Start_CleanPvP.cmd
├─ BepInEx/
├─ Mods/
├─ doorstop_config.ini
└─ winhttp.dll
```

## 3. 第一次啟動

1. 開啟 Radmin VPN，加入朋友提供的私人網路，確認雙方都在線。
2. 雙擊**遊戲目錄內**的 `Start_CleanPvP.cmd`，選 **1** 或直接按 Enter。第一次設定 Radmin 防火牆時，Windows 可能要求確認。
3. 看到兩個「已驗證，無需更新」就能繼續。若出現不符提示，按 **R**，貼上解壓後的 `LocalLow_Assets` 資料夾路徑，再按 Enter。資料夾已放在遊戲目錄或上一層時，直接按 Enter 即可。
4. 等 Steam 開啟遊戲，點擊標題畫面進入主頁。之後可以直接從 Steam 啟動。

啟動器只核對對戰卡檔與技能說明。修復時會先備份不符的舊檔，已相同的檔案保持原樣。略過修復仍能進房，但雙方資料不同可能導致對戰不同步。

## 4. 加好友，只需一次

1. 雙方在遊戲主頁按 **F6**，開啟「好友與私人對戰」。
2. 其中一人在「附近玩家」找到對方，核對名稱與 ID，按 **加好友**。
3. 另一人按 **接受好友**。雙方都在「我的好友」看到彼此後，即可邀請。

**附近找不到對方時**，請一方按 **複製我的好友碼**，私訊給另一方。收到的人複製整段好友碼，在 F6 按 **讀取剪貼簿好友碼 → 申請加入**，再由對方接受。請勿公開好友碼或 VPN 資訊。

## 5. 邀請對戰

| 房主 | 朋友 |
| --- | --- |
| 從「對戰」進入「私人對戰」，建立房間並選擇規則。 | 留在主頁的對戰選單，先不要進入其他房間。 |
| 按 **F6**，在「我的好友」找到顯示「在線」的朋友，按 **邀請對戰**。 | 收到邀請後按 **接受並加入**。若沒看到邀請，按 **F6** 查看。 |
| 確認雙方都已進房，選擇牌組並按 **準備完成**。 | 選擇符合房規的牌組，按 **準備完成**，等待對戰開始。 |

邀請約 **60 秒**後失效。若逾時，朋友先回到主頁的對戰選單，再請房主重新邀請。

## 遇到問題

- **F6 沒反應或跳出結束服務公告**　關閉遊戲，重新檢查第 2 步的目錄，確認使用的是 GitHub 新版模組包。
- **好友一直離線**　確認 Radmin VPN 在同一個網路，雙方都先關閉遊戲，再用啟動器選 1 重新檢查防火牆。
- **看不到「邀請對戰」**　只有已開房的房主能邀請。請朋友先退出其他房間或對戰。
- **對戰不同步**　雙方先確認模組版本一致，再關閉遊戲，按第 3 步重新核對兩個檔案。

---

基於 [AraragiHoozuki/Shadowbus](https://github.com/AraragiHoozuki/Shadowbus) v2.5.1 製作的非官方模組。GitHub 模組包不含遊戲本體。
