@echo off
setlocal DisableDelayedExpansion
chcp 65001 >nul
set "SV_SHARE_LAUNCH=%~f0"
if /i "%~1"=="--check" goto launch
powershell.exe -NoProfile -Command "if (([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {exit 0} else {exit 1}"
if not errorlevel 1 goto launch
powershell.exe -NoProfile -Command "Start-Process -FilePath $env:SV_SHARE_LAUNCH -Verb RunAs"
exit /b
:launch
set "CONDAHOME=C:\ProgramData\anaconda3"
if not exist "%CONDAHOME%\Scripts\activate.bat" goto no_conda
call "%CONDAHOME%\Scripts\activate.bat" "%CONDAHOME%"
if errorlevel 1 goto no_conda
set "SCRIPT=%~dp0tools\host_radmin_asset_server.py"
if not exist "%SCRIPT%" goto missing
if not exist "%~dp0tools\shadowbus_index.py" goto missing
if /i "%~1"=="--check" goto check
echo [Shadowbus .9] Radmin VPN 私人分享。僅提供有權分享的卡片資料與技能文字檔。
echo 服務使用 TCP 29605，按 Q 正常退出可移除本次專用的防火牆規則。
"%CONDAHOME%\python.exe" -B -X utf8 "%SCRIPT%" --battle9
if not errorlevel 1 exit /b 0
pause
exit /b 1
:missing
echo 缺少 .9 房主服務檔，請將資料夾完整解壓縮。
if /i not "%~1"=="--check" pause
exit /b 1
:check
"%CONDAHOME%\python.exe" -B -X utf8 "%SCRIPT%" --check
exit /b %ERRORLEVEL%
:no_conda
echo 找不到 C:\ProgramData\anaconda3 的 Anaconda 環境。
if /i not "%~1"=="--check" pause
exit /b 1

