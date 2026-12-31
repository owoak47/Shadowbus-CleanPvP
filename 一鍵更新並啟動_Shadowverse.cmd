@echo off
chcp 65001 >nul
setlocal
set "REPO=owoak47/Shadowbus-CleanPvP"
set "PLUGIN_DIR=%~dp0BepInEx\plugins"
if not exist "%PLUGIN_DIR%" (
    if exist "E:\SteamLibrary\steamapps\common\Shadowverse\BepInEx\plugins" set "PLUGIN_DIR=E:\SteamLibrary\steamapps\common\Shadowverse\BepInEx\plugins"
    if exist "C:\Program Files (x86)\Steam\steamapps\common\Shadowverse\BepInEx\plugins" set "PLUGIN_DIR=C:\Program Files (x86)\Steam\steamapps\common\Shadowverse\BepInEx\plugins"
)
if not exist "%PLUGIN_DIR%" (
    echo [ERROR] Cannot find BepInEx\plugins folder! Please place this script inside your Steam Shadowverse folder.
    pause
    exit /b 1
)

echo ==================================================
echo   Shadowbus CleanPvP - GitHub Auto Updater
echo ==================================================
powershell -NoProfile -Command "$ProgressPreference='SilentlyContinue'; [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12; $dir='%PLUGIN_DIR%'; $verFile=Join-Path $dir 'shadowbus_version.txt'; $cur=if(Test-Path $verFile){(Get-Content $verFile -Raw).Trim()}else{''}; try { $rel=Invoke-RestMethod -Uri 'https://api.github.com/repos/%REPO%/releases/latest' -Headers @{'User-Agent'='Shadowbus-Updater'} -TimeoutSec 8; $tag=$rel.tag_name; $asset=$rel.assets | Where-Object { $_.name -eq 'Shadowbus.dll' } | Select-Object -First 1; if (-not $asset) { Write-Host '[WARN] No Shadowbus.dll in latest release.'; exit 0 }; if ($cur -eq $tag -and (Test-Path (Join-Path $dir 'Shadowbus.dll'))) { Write-Host ('[OK] Already latest version: ' + $tag) } else { Write-Host ('[UPDATE] Downloading ' + $tag + ' ...'); $tmp=Join-Path $dir 'Shadowbus.dll.tmp'; Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $tmp -Headers @{'User-Agent'='Shadowbus-Updater'} -TimeoutSec 25; if ((Get-Item $tmp).Length -gt 100000) { Move-Item -Path $tmp -Destination (Join-Path $dir 'Shadowbus.dll') -Force; Set-Content -Path $verFile -Value $tag -Encoding ASCII; Write-Host ('[OK] Updated to ' + $tag) } else { Remove-Item $tmp -Force; Write-Host '[WARN] Downloaded file invalid, keeping current version.' } } } catch { Write-Host ('[WARN] Update check skipped: ' + $_.Exception.Message) }"

echo.
echo Launching Shadowverse via Steam...
start "" "steam://rungameid/453480"
timeout /t 2 >nul