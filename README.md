# Shadowbus CleanPvP 繁中雙人對戰版

本專案以 [AraragiHoozuki/Shadowbus](https://github.com/AraragiHoozuki/Shadowbus) v2.5.1 為基礎，供已安裝 Steam 版《Shadowverse》的朋友進行私人對戰。繁體中文介面、語音和美術素材沿用各自的遊戲安裝。

## 從 Steam 更新至 v2.5.1-pvp.9

1. 已裝有自動更新版 CleanPvP 的玩家，從 Steam 啟動，看到更新下載完成的提示後正常離開遊戲，再從 Steam 開啟。雙方請使用相同版本。首次安裝才需要從 [GitHub Release](https://github.com/owoak47/Shadowbus-CleanPvP/releases/tag/v2.5.1-pvp.9) 取得 `Shadowbus_CleanPvP_Pack.rar`，解壓到含 `Shadowverse.exe` 的遊戲目錄。
2. 模組先從本機尋找相符的 Alter 版本，逐檔驗證 SHA-256。有本機 ShadowAlter 時請先關閉它。沒有安裝 ShadowAlter 的朋友也能用下方的私人配對。
3. 已配對的玩家每次從 Steam 啟動會自動比對。檔案一致就不連房主。缺少或不符時，房主必須在線並手動開啟新版工具。成功下載後正常關閉再重開才能套用，進行中的對戰不會被覆寫。

Steam 本身不會安裝 CleanPvP。新版延用已安裝模組的更新機制。舊版獨立預載器在主模組前執行，第一次升級仍可能檢查舊清單。對於已辨識的本專案 1.0.0 預載器，主模組會將它備份為 `.bak`，下次啟動由內建兩檔同步接手。其他來源的預載器維持原狀。若先前已手動安裝 1.1.0，則由它先處理本機同步。

## 同步範圍

| 檔案 | 功能 | 缺少或不符時的資料量 |
| --- | --- | ---: |
| `cardmaster/card_master_1` | 卡片與對戰技能資料 | 15,585,648 位元組 |
| `a/master_skilldesctext.unity3d` | 技能說明文字 | 2,546,804 位元組 |

兩檔合計 18,132,452 位元組。上述數字只計檔案內容。配對或下載前另有 203 位元組的清單和通訊開銷。檔案內容相同便略過。中斷後保留已完成的整份檔案，未完成的檔案下次從頭傳輸。這兩檔無法還原遊戲本體、完整素材庫、存檔或帳號。

本機也可以使用備份目錄。把 `LocalLow_Assets` 放在遊戲目錄內，或與解壓後的 `Game` 資料夾並列。也可在 `BepInEx\config\Shadowbus.AssetSync.sources.txt` 每行指定一個完整本機來源資料夾，設定後內建版只採用列出的來源。`Start_CleanPvP.cmd` 是選用的無選單啟動器，從備份目錄執行時仍須已安裝遊戲及模組。`--dry-run` 只預覽，`--sync-only` 僅進行本機兩檔同步。舊版同步腳本已改為呼叫同目錄的新版啟動器。

## 朋友首次配對

1. 雙方連上同一個 Radmin VPN 網路。私下向信任的房主取得整行 `SV7:` 配對碼，前綴沿用舊版。
2. 在遊戲標題畫面按 **F7 → 貼上配對碼 → 配對並同步**。配對碼限一次，15 分鐘到期。請勿公開配對碼。失效時由房主按 Enter 換新碼。
3. 首次配對後，Windows 會保護本機授權。按 **F7 → 重新檢查** 可重試，**解除配對** 只會移除本機授權。若房主變更位址、憑證或撤銷授權，請重新配對。舊版的配對記錄在房主與玩家授權均保留時可沿用。

## 房主手動開啟

- 房主另下載並完整解壓 `Shadowbus-Radmin-Host-v2.5.1-pvp.9.zip`，保留啟動檔旁的 `tools` 資料夾。不要混用之前的完整分享版或 HTTP 工具。
- 房主使用 `C:\ProgramData\anaconda3` 的 Anaconda 環境，需 Python 3.11 以上、cryptography 和 pywin32。用 `開啟Radmin資源同步伺服器.cmd --check` 可驗證兩檔及介面，不會開啟服務。雙擊同檔並允許提升權限才會開始分享。
- 分享服務使用 Radmin 介面 TCP 29605。啟動期間會建立專用防火牆規則。Enter 換配對碼，R 撤銷所有授權且斷線，**Q 再按 Enter** 正常結束並移除專用規則。只分享有權轉交的兩個檔案。舊版請求及清單外編號一律拒絕。
- 分享與私人對戰是獨立功能。完成同步即可關閉分享。對戰房號 `SV-` 與配對碼不同，請分開傳送。

## 對戰與不同步記錄

房主在 **對戰 → 私人對戰 → 建立對戰室** 複製房號，朋友在 **進入對戰室** 貼上房號。雙方環境、卡片、技能或版本不符時會顯示提醒，仍允許對戰。若要避免資料差異，請先同步並重開雙方遊戲。首次能將雙方操作與回應唯一配對、且偵測到公開狀態差異時，房主端會保留該場第一份報告。缺少回應時無法保證定位到根因。

- 對戰報告位於 `BepInEx\ShadowbusSync\*.json`。
- 本機同步結果位於 `BepInEx\ShadowbusAssetSync\last.log`。
- 私人同步狀態位於 `%LOCALAPPDATA%\ShadowbusCleanPvP\PrivateSync\status.log`。
- 原檔備份位於 `%USERPROFILE%\AppData\LocalLow\Cygames\Shadowverse\ShadowbusAssetBackup`。選用的 CMD 啟動器另存至相同根目錄下的 `_backup_before_sync`。

## 專案與權利說明

`src` 是相對於原專案的自訂程式檔，並非遊戲本體或完整開發相依套件。感謝原作者 AraragiHoozuki 與貢獻者。遊戲相關權利屬於 Cygames, Inc. 等權利人。本版 GitHub 發行包僅包含模組、必要執行元件、工具和說明，請自行準備合法取得的遊戲與素材。本專案供個人學習及非營利私人對戰，與官方無關。
