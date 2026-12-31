@echo off
chcp 65001 >nul
setlocal
set "DST=%USERPROFILE%\AppData\LocalLow\Cygames\Shadowverse"
set "CFG=%~dp0Mods\asset_source.txt"

echo ==================================================
echo   Shadowbus CleanPvP - Optional Asset Sync Tool
echo   Target: %DST%
echo ==================================================
echo.
echo Supported inputs (paste the private URL or local path from your host):
echo   1) Custom HTTP/HTTPS Mirror Base URL (e.g. http://26.x.x.x:29605)
echo   2) Direct .zip Archive URL (e.g. https://.../assets.zip)
echo   3) Local Folder Path (e.g. D:\Backup\Shadowverse_Assets)
echo.

set "SRC="
if exist "%CFG%" (
    set /p SRC=<"%CFG%"
)
if not "%SRC%"=="" (
    echo Saved source: %SRC%
    set /p NEW_SRC=Press Enter to reuse saved source, or paste a new URL/path: 
    if not "%NEW_SRC%"=="" set "SRC=%NEW_SRC%"
) else (
    set /p SRC=Paste your private Asset API URL or local folder path: 
)

if "%SRC%"=="" (
    echo [CANCELLED] No source provided.
    pause
    exit /b 0
)

if not exist "%~dp0Mods" mkdir "%~dp0Mods" >nul 2>&1
> "%CFG%" echo %SRC%

powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$ErrorActionPreference='Stop'; [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12;" ^
  "$src='%SRC%'.Trim().TrimEnd('/'); $dst='%DST%'; New-Item -ItemType Directory -Path $dst -Force | Out-Null;" ^
  "if ($src -match '^https?://') {" ^
  "  if ($src -match '\.zip(\?.*)?$') {" ^
  "    $tmp = Join-Path $env:TEMP 'sv_assets_dl.zip';" ^
  "    Write-Host '[DOWNLOAD] Fetching archive...' ;" ^
  "    Invoke-WebRequest -Uri $src -OutFile $tmp -UseBasicParsing;" ^
  "    Write-Host '[EXTRACT] Extracting to LocalLow...' ;" ^
  "    Expand-Archive -Path $tmp -DestinationPath $dst -Force;" ^
  "    Remove-Item $tmp -Force;" ^
  "    Write-Host '[OK] Archive extracted successfully!';" ^
  "  } else {" ^
  "    $manifestUrl = $src + '/manifest.json';" ^
  "    Write-Host ('[CHECK] Reading ' + $manifestUrl);" ^
  "    $list = Invoke-RestMethod -Uri $manifestUrl -TimeoutSec 15;" ^
  "    $total = $list.Count; $done = 0; $skipped = 0; $downloaded = 0;" ^
  "    foreach ($item in $list) {" ^
  "      $rel = $item.path -replace '^/+', '';" ^
  "      $localPath = Join-Path $dst ($rel -replace '/', '\');" ^
  "      if ((Test-Path $localPath) -and ((Get-Item $localPath).Length -eq [long]$item.size)) { $skipped++; $done++; continue }" ^
  "      $parent = Split-Path $localPath -Parent; if (-not (Test-Path $parent)) { New-Item -ItemType Directory -Path $parent -Force | Out-Null };" ^
  "      $fileUrl = $src + '/' + ($rel -replace ' ', '%%20');" ^
  "      Invoke-WebRequest -Uri $fileUrl -OutFile $localPath -UseBasicParsing -TimeoutSec 30;" ^
  "      $downloaded++; $done++;" ^
  "      if (($downloaded %% 25) -eq 0 -or $done -eq $total) { Write-Host ('  Progress: ' + $done + '/' + $total + ' (downloaded=' + $downloaded + ', skipped=' + $skipped + ')') }" ^
  "    }" ^
  "    Write-Host ('[OK] Sync complete! Downloaded=' + $downloaded + ', Skipped(already existed)=' + $skipped);" ^
  "  }" ^
  "} else {" ^
  "  if (-not (Test-Path $src)) { throw ('Source folder not found: ' + $src) };" ^
  "  Write-Host ('[COPY] Mirroring missing files from ' + $src + ' ...');" ^
  "  & robocopy $src $dst /E /XC /XN /XO /MT:8 /NFL /NDL /NJH /NJS;" ^
  "  Write-Host '[OK] Local folder sync complete!';" ^
  "}"

echo.
pause