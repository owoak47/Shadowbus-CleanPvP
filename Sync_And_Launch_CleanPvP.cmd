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
set "CFG_SA=%SV_DIR%Mods\shadowalter_path.txt"

echo ============================================================
echo   Shadowbus CleanPvP - One-Click Sync, Update and Launch
echo   Game Dir : %SV_DIR%
echo   LocalLow : %LOCALLOW%
echo ============================================================
echo.

:: Step 1: Check if LocalLow assets already exist; if missing or user wants sync, sync from ShadowAlter
if not exist "%LOCALLOW%\a" goto :DO_SYNC
if not exist "%LOCALLOW%\cardmaster\card_master_1" goto :DO_SYNC
echo [OK] 1. LocalLow assets and card_master_1 already present! (Skipping copy)
goto :DO_UPDATE

:DO_SYNC
echo [SYNC] 1. LocalLow assets or card_master_1 missing. Looking for ShadowAlter folder...
set "SA_DIR="
if exist "%CFG_SA%" set /p SA_DIR=<"%CFG_SA%"
if "%SA_DIR%"=="" (
    for %%D in ("E:\sv_mod\ShadowAlter" "C:\ShadowAlter" "D:\ShadowAlter" "E:\ShadowAlter" "%USERPROFILE%\Desktop\ShadowAlter" "%USERPROFILE%\Downloads\ShadowAlter") do (
        if exist "%%~D\ShadowAlter-en\Client\UserData" set "SA_DIR=%%~D"
        if exist "%%~D\Client\UserData" set "SA_DIR=%%~D"
    )
)
if "%SA_DIR%"=="" (
    echo Please drag or paste your ShadowAlter folder path (e.g. C:\ShadowAlter), or press Enter to skip:
    set /p SA_DIR=ShadowAlter Folder: 
)
if "%SA_DIR%"=="" (
    echo [WARN] Skipped ShadowAlter asset sync.
    goto :DO_UPDATE
)
set "SA_DIR=%SA_DIR:"=%"
if not exist "%SV_DIR%Mods" mkdir "%SV_DIR%Mods" >nul 2>&1
> "%CFG_SA%" echo %SA_DIR%

set "SA_RES="
if exist "%SA_DIR%\ShadowAlter-en\Client\UserData\en\Cygames\Shadowverse" set "SA_RES=%SA_DIR%\ShadowAlter-en\Client\UserData\en\Cygames\Shadowverse"
if "%SA_RES%"=="" if exist "%SA_DIR%\Client\UserData\en\Cygames\Shadowverse" set "SA_RES=%SA_DIR%\Client\UserData\en\Cygames\Shadowverse"
if "%SA_RES%"=="" if exist "%SA_DIR%\ShadowAlter-en\Client\UserData\ja\Cygames\Shadowverse" set "SA_RES=%SA_DIR%\ShadowAlter-en\Client\UserData\ja\Cygames\Shadowverse"
if "%SA_RES%"=="" if exist "%SA_DIR%\Client\UserData\ja\Cygames\Shadowverse" set "SA_RES=%SA_DIR%\Client\UserData\ja\Cygames\Shadowverse"
if "%SA_RES%"=="" if exist "%SA_DIR%\a" set "SA_RES=%SA_DIR%"

if not "%SA_RES%"=="" (
    echo [COPY] Syncing missing assets from "%SA_RES%" ...
    if not exist "%LOCALLOW%" mkdir "%LOCALLOW%" >nul 2>&1
    robocopy "%SA_RES%" "%LOCALLOW%" /E /XC /XN /XO /MT:8 /NFL /NDL /NJH /NJS >nul
    echo [OK] Assets synced to LocalLow!
) else (
    echo [WARN] Could not find UserData\en\Cygames\Shadowverse inside "%SA_DIR%".
)

if not exist "%LOCALLOW%\cardmaster\card_master_1" (
    powershell -NoProfile -Command "$roots=@('%SA_DIR%\tmp', $env:TEMP, '%SA_DIR%'); $found=$null; foreach($r in $roots){ if(Test-Path $r){ $found=Get-ChildItem -Path $r -Filter 'card_master_1' -Recurse -ErrorAction SilentlyContinue | Sort-Object Length -Descending | Select-Object -First 1; if($found){ break } } }; if($found){ New-Item -ItemType Directory -Path '%LOCALLOW%\cardmaster' -Force | Out-Null; Copy-Item $found.FullName '%LOCALLOW%\cardmaster\card_master_1' -Force; Write-Host ('[OK] Copied card_master_1 (' + $found.Length + ' bytes)') } else { Write-Host '[WARN] card_master_1 not found yet; run ShadowAlter once to generate it.' }"
)

:DO_UPDATE
echo.
echo [UPDATE] 2. Checking GitHub (%REPO%) for latest Shadowbus.dll ...
if not exist "%PLUGIN_DIR%" (
    echo [ERROR] BepInEx\plugins not found in "%SV_DIR%".
    echo         Please make sure BepInEx is extracted into your Steam Shadowverse folder first!
    pause
    exit /b 1
)
powershell -NoProfile -Command "$ProgressPreference='SilentlyContinue'; [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12; $dir='%PLUGIN_DIR%'; $verFile=Join-Path $dir 'shadowbus_version.txt'; $cur=if(Test-Path $verFile){(Get-Content $verFile -Raw).Trim()}else{''}; try { $rel=Invoke-RestMethod -Uri 'https://api.github.com/repos/%REPO%/releases/latest' -Headers @{'User-Agent'='Shadowbus-Launcher'} -TimeoutSec 8; $tag=$rel.tag_name; $asset=$rel.assets | Where-Object { $_.name -eq 'Shadowbus.dll' } | Select-Object -First 1; if (-not $asset) { Write-Host '[WARN] No Shadowbus.dll in latest release.'; exit 0 }; if ($cur -eq $tag -and (Test-Path (Join-Path $dir 'Shadowbus.dll'))) { Write-Host ('[OK] Already latest version: ' + $tag) } else { Write-Host ('[DOWNLOAD] Updating Shadowbus.dll to ' + $tag + ' ...'); $tmp=Join-Path $dir 'Shadowbus.dll.tmp'; Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $tmp -Headers @{'User-Agent'='Shadowbus-Launcher'} -TimeoutSec 25; if ((Get-Item $tmp).Length -gt 100000) { Move-Item -Path $tmp -Destination (Join-Path $dir 'Shadowbus.dll') -Force; Set-Content -Path $verFile -Value $tag -Encoding ASCII; Write-Host ('[OK] Updated to ' + $tag) } else { Remove-Item $tmp -Force; Write-Host '[WARN] Invalid download, keeping existing DLL.' } } } catch { Write-Host ('[WARN] Update check skipped: ' + $_.Exception.Message) }"

echo.
echo [LAUNCH] 3. Starting Shadowverse (CleanPvP Edition) via Steam...
start "" "steam://rungameid/453480"
ping -n 3 127.0.0.1 >nul