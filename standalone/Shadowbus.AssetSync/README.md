# Shadowbus Asset Sync 1.1.0

CleanPvP .9 已內建相同功能。此目錄提供給需要在 BepInEx 更早載入階段執行同步的使用者。程式只比對 `cardmaster/card_master_1` 及 `a/master_skilldesctext.unity3d`，不再掃描完整素材。

以本機的 `SHADOWVERSE_DIR` 或 MSBuild `GameDir` 指定含 BepInEx 的遊戲目錄，使用 `dotnet build -c Release` 編譯。關閉遊戲後將 `Shadowbus.AssetSync.dll` 放入 `BepInEx\patchers`。主模組偵測到本預載器會略過重複的本機同步。若未使用主模組，單獨的預載器沒有網路分享或配對功能。

[本機來源、驗證與備份](../../README.md)。原作 [AraragiHoozuki/Shadowbus](https://github.com/AraragiHoozuki/Shadowbus)。
