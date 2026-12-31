@echo off
chcp 65001 >nul
setlocal
set "REPO=owoak47/Shadowbus-CleanPvP"
set "LOCALLOW=%USERPROFILE%\AppData\LocalLow\Cygames\Shadowverse"
set "SV_DIR=%~dp0"
if not exist "%SV_DIR%Shadowverse.exe" (
    if exist "E:\SteamLibrary\steamapps\common\Shadowverse\Shadowverse.exe" set "SV_DIR=E:\SteamLibrary\steamapps\common\Shadowverse\"
    if exist "E:\steam\steamapps\common\Shadowverse\Shadowverse.exe" set "SV_DIR=E:\steam\steamapps\common\Shadowverse\"
    if exist "C:\Program Files (x86)\Steam\steamapps\common\Shadowverse\Shadowverse.exe" set "SV_DIR=C:\Program Files (x86)\Steam\steamapps\common\Shadowverse\"
    if exist "D:\SteamLibrary\steamapps\common\Shadowverse\Shadowverse.exe" set "SV_DIR=D:\SteamLibrary\steamapps\common\Shadowverse\"
)
set "PLUGIN_DIR=%SV_DIR%BepInEx\plugins"
set "CFG_FILE=%SV_DIR%BepInEx\config\08c8e386-a794-442f-a98c-aec65a183898.cfg"
set "CFG_SA=%SV_DIR%Mods\shadowalter_path.txt"

:MENU
cls
echo ============================================================
echo   Shadowverse 繁中潔淨雙人版 [CleanPvP] - 一鍵主選單
echo ============================================================
echo.
echo   [1] 直接開始遊戲 [自動從 GitHub 更新 + 開啟繁中雙人版]
echo   [2] 新手首次設定 [同步 ShadowAlter 素材 + Radmin 防火牆 + 啟動]
echo   [3] 單開 ShadowAlter 啟動器 [下載 13.6GB 素材 / 玩私人日服]
echo   [4] 僅設定 Radmin 開房防火牆 [只允許 26.0.0.0/8 連入 29600]
echo   [0] 離開
echo.
set "CHOICE=1"
set /p CHOICE=請輸入選項 [1-4, 直接按 Enter 預設 1]: 

if "%CHOICE%"=="0" exit /b 0
if "%CHOICE%"=="1" goto :OPT_PLAY
if "%CHOICE%"=="2" goto :OPT_FIRST_SETUP
if "%CHOICE%"=="3" goto :OPT_SHADOWALTER
if "%CHOICE%"=="4" goto :OPT_RADMIN_FW
goto :MENU

:OPT_FIRST_SETUP
call :DO_SYNC_ASSETS
call :DO_RADMIN_FW
goto :OPT_PLAY

:OPT_PLAY
call :DO_GITHUB_UPDATE
echo.
echo [啟動] 正在透過 Steam 開啟 Shadowverse 繁中雙人版...
start "" "steam://rungameid/453480"
ping -n 3 127.0.0.1 >nul
exit /b 0

:OPT_SHADOWALTER
call :FIND_SHADOWALTER
if "%SA_EXE%"=="" (
    echo [取消] 找不到 ShadowAlter.exe。
    pause
    goto :MENU
)
for %%F in ("%SA_EXE%") do set "SA_WORK=%%~dpF"
set "SA_TMP=%SA_DIR%\tmp"
if not exist "%SA_TMP%" mkdir "%SA_TMP%" >nul 2>&1
set "TEMP=%SA_TMP%"
set "TMP=%SA_TMP%"
echo [啟動] 正在開啟 ShadowAlter: "%SA_EXE%"
start "" /D "%SA_WORK%" "%SA_EXE%"
ping -n 3 127.0.0.1 >nul
exit /b 0

:OPT_RADMIN_FW
call :DO_RADMIN_FW
pause
goto :MENU

:DO_SYNC_ASSETS
echo.
echo [步驟 1] 檢查本機 13.6GB 素材與 card_master_1 ...
if exist "%LOCALLOW%\a" if exist "%LOCALLOW%\cardmaster\card_master_1" (
    echo [OK] 本機素材與 card_master_1 皆已齊全，略過複製。
    exit /b 0
)
call :FIND_SHADOWALTER
if "%SA_DIR%"=="" (
    echo [提醒] 略過素材同步。若尚未下載素材，請先選 [3] 開啟 ShadowAlter 載完素材。
    exit /b 0
)
set "SA_RES="
if exist "%SA_DIR%\ShadowAlter-en\Client\UserData\en\Cygames\Shadowverse" set "SA_RES=%SA_DIR%\ShadowAlter-en\Client\UserData\en\Cygames\Shadowverse"
if "%SA_RES%"=="" if exist "%SA_DIR%\Client\UserData\en\Cygames\Shadowverse" set "SA_RES=%SA_DIR%\Client\UserData\en\Cygames\Shadowverse"
if "%SA_RES%"=="" if exist "%SA_DIR%\ShadowAlter-en\Client\UserData\ja\Cygames\Shadowverse" set "SA_RES=%SA_DIR%\ShadowAlter-en\Client\UserData\ja\Cygames\Shadowverse"
if "%SA_RES%"=="" if exist "%SA_DIR%\Client\UserData\ja\Cygames\Shadowverse" set "SA_RES=%SA_DIR%\Client\UserData\ja\Cygames\Shadowverse"
if "%SA_RES%"=="" if exist "%SA_DIR%\a" set "SA_RES=%SA_DIR%"

if not "%SA_RES%"=="" (
    echo [同步中] 正在從 "%SA_RES%" 複製缺少的素材到 LocalLow ...
    if not exist "%LOCALLOW%" mkdir "%LOCALLOW%" >nul 2>&1
    robocopy "%SA_RES%" "%LOCALLOW%" /E /XC /XN /XO /MT:8 /NFL /NDL /NJH /NJS >nul
    echo [OK] 素材同步完成！
) else (
    echo [警告] 在 "%SA_DIR%" 中找不到已下載的素材，請先選 [3] 開啟 ShadowAlter 下載完素材。
)

if not exist "%LOCALLOW%\cardmaster\card_master_1" (
    powershell -NoProfile -Command "$roots=@('%SA_DIR%\tmp', $env:TEMP, '%SA_DIR%'); $found=$null; foreach($r in $roots){ if(Test-Path $r){ $found=Get-ChildItem -Path $r -Filter 'card_master_1' -Recurse -ErrorAction SilentlyContinue | Sort-Object Length -Descending | Select-Object -First 1; if($found){ break } } }; if($found){ New-Item -ItemType Directory -Path '%LOCALLOW%\cardmaster' -Force | Out-Null; Copy-Item $found.FullName '%LOCALLOW%\cardmaster\card_master_1' -Force; Write-Host ('[OK] 已複製 card_master_1 (' + $found.Length + ' bytes)') } else { Write-Host '[警告] 尚未找到 card_master_1，請先開一次 ShadowAlter。' }"
)
exit /b 0

:FIND_SHADOWALTER
set "SA_DIR="
set "SA_EXE="
if exist "%CFG_SA%" set /p SA_DIR=<"%CFG_SA%"
if "%SA_DIR%"=="" (
    for %%D in ("C:\ShadowAlter" "D:\ShadowAlter" "E:\ShadowAlter" "E:\sv_mod\ShadowAlter" "%USERPROFILE%\Desktop\ShadowAlter" "%USERPROFILE%\Downloads\ShadowAlter") do (
        if exist "%%~D\ShadowAlter-en\ShadowAlter.exe" set "SA_DIR=%%~D"
        if exist "%%~D\ShadowAlter.exe" set "SA_DIR=%%~D"
    )
)
if "%SA_DIR%"=="" (
    echo 請將你的 ShadowAlter 資料夾直接拖進此視窗後按 Enter [直接按 Enter 跳過]:
    set /p SA_DIR=ShadowAlter 資料夾: 
)
if "%SA_DIR%"=="" exit /b 0
set "SA_DIR=%SA_DIR:"=%"
if exist "%SA_DIR%\ShadowAlter-en\ShadowAlter.exe" set "SA_EXE=%SA_DIR%\ShadowAlter-en\ShadowAlter.exe"
if "%SA_EXE%"=="" if exist "%SA_DIR%\ShadowAlter.exe" set "SA_EXE=%SA_DIR%\ShadowAlter.exe"
if not exist "%SV_DIR%Mods" mkdir "%SV_DIR%Mods" >nul 2>&1
> "%CFG_SA%" echo %SA_DIR%
exit /b 0

:DO_RADMIN_FW
echo.
echo [步驟 2] 檢查 Radmin VPN 與開房防火牆 ...
for /f "usebackq delims=" %%I in (`powershell -NoProfile -Command "(Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.IPAddress -like '26.*' } | Select-Object -First 1).IPAddress"`) do set "RADMIN_IP=%%I"
if "%RADMIN_IP%"=="" (
    echo [提醒] 尚未偵測到 Radmin VPN [26.x.x.x]，若要使用 Radmin 直連請先開啟 Radmin VPN。
) else (
    echo [OK] 偵測到本機 Radmin IP: %RADMIN_IP%
)
echo 正在新增防火牆規則 Shadowbus_Radmin_29600 [僅限 Radmin 26.0.0.0/8]，跳出確認請按「是」...
powershell -NoProfile -Command "Start-Process -FilePath 'netsh.exe' -Verb RunAs -Wait -ArgumentList 'advfirewall firewall add rule name=Shadowbus_Radmin_29600 dir=in action=allow protocol=TCP localport=29600 remoteip=26.0.0.0/8'"
echo [OK] Radmin 防火牆設定完成！
exit /b 0

:DO_GITHUB_UPDATE
echo.
echo [更新] 檢查 GitHub [%REPO%] 最新版 Shadowbus.dll ...
if not exist "%PLUGIN_DIR%" (
    echo [錯誤] 找不到 BepInEx\plugins，請確認已將模組包解壓進 Shadowverse 資料夾。
    pause
    exit /b 1
)
powershell -NoProfile -Command "$ProgressPreference='SilentlyContinue'; [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12; $dir='%PLUGIN_DIR%'; $verFile=Join-Path $dir 'shadowbus_version.txt'; $cur=if(Test-Path $verFile){(Get-Content $verFile -Raw).Trim()}else{''}; try { $rel=Invoke-RestMethod -Uri 'https://api.github.com/repos/%REPO%/releases/latest' -Headers @{'User-Agent'='Shadowbus-Menu'} -TimeoutSec 8; $tag=$rel.tag_name; $asset=$rel.assets | Where-Object { $_.name -eq 'Shadowbus.dll' } | Select-Object -First 1; if (-not $asset) { exit 0 }; if ($cur -eq $tag -and (Test-Path (Join-Path $dir 'Shadowbus.dll'))) { Write-Host ('[OK] 已是最新版本: ' + $tag) } else { Write-Host ('[下載中] 正在更新至 ' + $tag + ' ...'); $tmp=Join-Path $dir 'Shadowbus.dll.tmp'; Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $tmp -Headers @{'User-Agent'='Shadowbus-Menu'} -TimeoutSec 25; if ((Get-Item $tmp).Length -gt 100000) { Move-Item -Path $tmp -Destination (Join-Path $dir 'Shadowbus.dll') -Force; Set-Content -Path $verFile -Value $tag -Encoding ASCII; Write-Host ('[OK] 更新完成: ' + $tag) } else { Remove-Item $tmp -Force } } } catch { Write-Host ('[提醒] 略過線上更新檢查: ' + $_.Exception.Message) }"
exit /b 0