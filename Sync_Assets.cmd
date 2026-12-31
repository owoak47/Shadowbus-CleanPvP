@echo off
setlocal DisableDelayedExpansion
chcp 65001 >nul
if not exist "%~dp0Start_CleanPvP.cmd" (
    echo 請先將 .9 版 Start_CleanPvP.cmd 放在相同資料夾。
    exit /b 1
)
"%~dp0Start_CleanPvP.cmd" "--sync-only"
