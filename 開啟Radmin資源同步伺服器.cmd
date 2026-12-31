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
set "SCRIPT=%~dp0Mods\host_radmin_asset_server.py"
if not exist "%SCRIPT%" set "SCRIPT=%~dp0tools\host_radmin_asset_server.py"
if /i "%~1"=="--check" goto check
echo [Shadowbus] Radmin VPN 私人分享。僅供分享有權提供的資料。
echo 服務使用 TCP 29605，按 Q 正常退出可移除本次專用的防火牆規則。
"%CONDAHOME%\python.exe" -X utf8 "%SCRIPT%"
if errorlevel 1 pause
exit /b
:check
"%CONDAHOME%\python.exe" -X utf8 "%SCRIPT%" --check
exit /b %ERRORLEVEL%
:no_conda
echo 找不到 C:\ProgramData\anaconda3 的 Anaconda 環境。
if /i not "%~1"=="--check" pause
exit /b 1

