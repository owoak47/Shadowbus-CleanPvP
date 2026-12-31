# Shadowbus Asset Sync 1.0.0

適用於 Windows 上已安裝 BepInEx 6 和 Shadowbus CleanPvP v2.5.1-pvp.5 的 Steam 初代 Shadowverse。
原作 [AraragiHoozuki/Shadowbus](https://github.com/AraragiHoozuki/Shadowbus)。此附加模組不含遊戲本體、卡片資料、語音、素材或帳號。

## 安裝一次

1. 關閉遊戲與 ShadowAlter。將壓縮包中的 BepInEx 資料夾解壓到包含 Shadowverse.exe 的資料夾。確認檔案位於 BepInEx\patchers\Shadowbus.AssetSync.dll，請勿放進 plugins。
2. 每台電腦使用自己已取得的相容 ShadowAlter 檔案。自動搜尋本機固定磁碟的 ShadowAlter、sv_mod\ShadowAlter、桌面或下載資料夾下的 ShadowAlter，以及 Mods\shadowalter_path.txt 和 Mods\asset_source.txt 內的本機路徑。
3. 若位置不同，建立 UTF-8 文字檔 BepInEx\config\Shadowbus.AssetSync.sources.txt。每行填一個本機完整資料夾路徑，依序放 ShadowAlter 根目錄（內含 ShadowAlter-en 和 tmp）與選用的相容備份目錄（內含 manifest.db 和 cardmaster）。這個檔案存在時只用列出的路徑。
4. 從 Steam 啟動。查看 BepInEx\ShadowbusAssetSync\last.log 了解結果。如果 ShadowAlter 或另一個遊戲程序仍在執行，本次會略過，原因見 BepInEx\LogOutput.log。

## 同步方式

- 每次啟動核對 cardmaster\card_master_1，採用本版已驗證的 Alter base、server-cardmaster 或相容備份。SHA-256 為 109644c58a9ea638c637002d15215da922959281fa8e5509a35455b6cc175911。不同基準版本需更新同步模組和對戰外掛。
- 只依已知版本清單補齊或修復相容檔案。現有繁中及 Alter 音效皆可通過驗證。保留多餘檔案、帳號、設定及重播。無相符來源時保留現況，模組不會從網路下載素材。
- 缺檔、已知異常檔和已驗證後發生變動的素材在啟動時處理。缺少大量素材時第一次複製可能較久。初次遇到同大小的現有素材時，背景會讀取內容並建立快取，發現異常會等下次啟動再修復。提前關閉可於下次繼續檢查。
- 若需重新檢查所有檔案，先關閉遊戲，將 BepInEx\ShadowbusAssetSync\verified-v1.tsv 改名為 verified-v1.old，再從 Steam 啟動。
- 需要覆蓋時先驗證暫存檔。舊檔保留於 %USERPROFILE%\AppData\LocalLow\Cygames\Shadowverse\ShadowbusAssetBackup 下，按批次及原相對路徑排列。還原前先停用同步並關閉遊戲。
- 如需停用，把 BepInEx\config\shadowbus.local.assetsync.cfg 內 Enabled 設成 false，或關閉遊戲後移出這個附加 DLL。原有 Shadowbus.dll 的連線及版本更新不變。

