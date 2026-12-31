@echo off
chcp 65001 >nul
set "SV_SCRIPT_DIR=%~dp0"
set "SV_MODE_FLAG=%~1"
powershell -NoProfile -ExecutionPolicy Bypass -Command "$s = [IO.File]::ReadAllText('%~f0', [Text.UTF8Encoding]::new($false)); $m = '#__PS_' + 'START__'; $i = $s.IndexOf($m); Invoke-Expression $s.Substring($i)"
exit /b %ERRORLEVEL%
#__PS_START__
$scriptDir = $env:SV_SCRIPT_DIR
$modeFlag = $env:SV_MODE_FLAG
$ErrorActionPreference = 'Continue'
$ProgressPreference = 'SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$t0 = Get-Date

Write-Host '============================================================'
Write-Host '  Shadowverse CleanPvP - Full Auto-Detect Launcher'
Write-Host '============================================================'

# [1/5] Auto-detect Steam Shadowverse directory (self -> Steam registry + libraryfolders.vdf -> common drives)
$svDir = if ($scriptDir) { $scriptDir.TrimEnd('\') } else { (Get-Location).Path }
if (-not (Test-Path (Join-Path $svDir 'Shadowverse.exe'))) {
    $cands = @()
    $stReg = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
    if ($stReg) {
        $stRoot = $stReg -replace '/', '\'
        $cands += Join-Path $stRoot 'steamapps\common\Shadowverse'
        $vdf = Join-Path $stRoot 'steamapps\libraryfolders.vdf'
        if (Test-Path $vdf) {
            foreach ($m in [regex]::Matches((Get-Content $vdf -Raw), '"path"\s+"([^"]+)"')) {
                $lib = $m.Groups[1].Value -replace '\\\\', '\'
                $cands += Join-Path $lib 'steamapps\common\Shadowverse'
            }
        }
    }
    $cands += @(
        'E:\SteamLibrary\steamapps\common\Shadowverse',
        'D:\SteamLibrary\steamapps\common\Shadowverse',
        'C:\Program Files (x86)\Steam\steamapps\common\Shadowverse'
    )
    foreach ($c in ($cands | Select-Object -Unique)) {
        if (Test-Path (Join-Path $c 'Shadowverse.exe')) { $svDir = $c; break }
    }
}
Write-Host "[1/5 遊戲目錄] $svDir"

# [2/5] Auto-detect ShadowAlter (saved -> running process -> Desktop/Downloads/all local drives depth 2)
$cfgSa = Join-Path $svDir 'Mods\shadowalter_path.txt'
$saDir = $null
$saExe = $null
if (Test-Path $cfgSa) {
    $saved = (Get-Content $cfgSa -Raw).Trim([char]0xFEFF, ' ', "`r", "`n", '"')
    if ($saved -and (Test-Path $saved)) { $saDir = $saved }
}
if (-not $saDir) {
    $proc = Get-Process ShadowAlter -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($proc -and $proc.Path) { $saDir = Split-Path (Split-Path $proc.Path -Parent) -Parent }
}
if (-not $saDir) {
    $skipDirs = @('Windows','Program Files','Program Files (x86)','ProgramData','Users','$Recycle.Bin','System Volume Information','Recovery','PerfLogs')
    $roots = @("$env:USERPROFILE\Desktop", "$env:USERPROFILE\Downloads")
    foreach ($drv in (Get-PSDrive -PSProvider FileSystem | Where-Object { $_.Free -ne $null -and $_.Name.Length -eq 1 })) {
        $roots += ($drv.Name + ':\')
    }
    foreach ($r in ($roots | Select-Object -Unique)) {
        if (-not (Test-Path $r)) { continue }
        $hit = Get-ChildItem $r -Directory -Filter '*ShadowAlter*' -ErrorAction SilentlyContinue | Select-Object -First 1
        if (-not $hit) {
            foreach ($d1 in (Get-ChildItem $r -Directory -ErrorAction SilentlyContinue)) {
                if ($skipDirs -contains $d1.Name) { continue }
                $hit = Get-ChildItem $d1.FullName -Directory -Filter '*ShadowAlter*' -ErrorAction SilentlyContinue | Select-Object -First 1
                if ($hit) { break }
            }
        }
        if ($hit) { $saDir = $hit.FullName; break }
    }
}
if ($saDir) {
    if (Test-Path (Join-Path $saDir 'ShadowAlter-en\ShadowAlter.exe')) { $saExe = Join-Path $saDir 'ShadowAlter-en\ShadowAlter.exe' }
    elseif (Test-Path (Join-Path $saDir 'ShadowAlter.exe')) { $saExe = Join-Path $saDir 'ShadowAlter.exe' }
    if ($saExe) {
        New-Item -ItemType Directory -Path (Join-Path $svDir 'Mods') -Force | Out-Null
        [IO.File]::WriteAllText($cfgSa, $saDir, [Text.UTF8Encoding]::new($false))
    }
}
Write-Host ("[2/5 ShadowAlter] " + $(if ($saExe) { $saExe } else { '未自動偵測到（將沿用現有 LocalLow 素材）' }))

# [3/5] Auto-diff & auto-backup LocalLow vs ShadowAlter (card_master_1 + manifest.db + master_*.unity3d + missing assets)
$ll = Join-Path $env:USERPROFILE 'AppData\LocalLow\Cygames\Shadowverse'
if ($saDir) {
    $saRes = @(
        'ShadowAlter-en\Client\UserData\en\Cygames\Shadowverse',
        'Client\UserData\en\Cygames\Shadowverse',
        'ShadowAlter-en\Client\UserData\ja\Cygames\Shadowverse',
        'Client\UserData\ja\Cygames\Shadowverse'
    ) | ForEach-Object { Join-Path $saDir $_ } | Where-Object { Test-Path $_ } | Select-Object -First 1

    $cmSrc = @((Join-Path $saDir 'tmp'), $env:TEMP, $saDir) |
        Where-Object { Test-Path $_ } |
        ForEach-Object { Get-ChildItem $_ -Filter 'card_master_1' -Recurse -ErrorAction SilentlyContinue } |
        Sort-Object Length -Descending | Select-Object -First 1

    if (-not $saRes -and -not $cmSrc -and $saExe) {
        Write-Host '[3/5 資源對齊] 偵測到 ShadowAlter 尚未初始化下載素材！'
        if ($modeFlag -ne '--dry-run') {
            $saTmp = Join-Path $saDir 'tmp'
            New-Item -ItemType Directory -Path $saTmp -Force | Out-Null
            $env:TEMP = $saTmp; $env:TMP = $saTmp
            Start-Process -FilePath $saExe -WorkingDirectory (Split-Path $saExe -Parent)
        }
        exit 0
    }

    $ts = Get-Date -Format 'yyyyMMdd_HHmmss'
    $bakDir = Join-Path (Join-Path $ll '_backup_before_sync') $ts
    $copied = 0; $updated = 0; $backedUp = 0
    New-Item -ItemType Directory -Path $ll -Force | Out-Null

    function Sync-One($srcF, $relP, $hashChk) {
        $dstF = Join-Path $ll $relP
        if (-not (Test-Path $dstF)) {
            New-Item -ItemType Directory -Path (Split-Path $dstF -Parent) -Force | Out-Null
            Copy-Item $srcF $dstF -Force
            $script:copied++
            return
        }
        try {
            $diff = ((Get-Item $srcF).Length -ne (Get-Item $dstF).Length)
            if (-not $diff -and $hashChk) {
                $h1 = (Get-FileHash $srcF -Algorithm SHA256 -ErrorAction Stop).Hash
                $h2 = (Get-FileHash $dstF -Algorithm SHA256 -ErrorAction Stop).Hash
                $diff = ($h1 -ne $h2)
            }
            if ($diff) {
                $bakF = Join-Path $bakDir $relP
                New-Item -ItemType Directory -Path (Split-Path $bakF -Parent) -Force | Out-Null
                Copy-Item $dstF $bakF -Force -ErrorAction Stop
                Copy-Item $srcF $dstF -Force -ErrorAction Stop
                $script:backedUp++
                $script:updated++
            }
        } catch {
            Write-Host "     (略過使用中的檔案: $relP)"
        }
    }

    if ($cmSrc) { Sync-One $cmSrc.FullName 'cardmaster\card_master_1' $true }
    if ($saRes) {
        if (Test-Path (Join-Path $saRes 'manifest.db')) {
            Sync-One (Join-Path $saRes 'manifest.db') 'manifest.db' $true
        }
        foreach ($m in (Get-ChildItem (Join-Path $saRes 'a') -Filter 'master_*.unity3d' -File -ErrorAction SilentlyContinue)) {
            Sync-One $m.FullName ('a\' + $m.Name) $true
        }
        $saCount = if (Test-Path (Join-Path $saRes 'a')) { [IO.Directory]::GetFiles((Join-Path $saRes 'a')).Length } else { 0 }
        $llCount = if (Test-Path (Join-Path $ll 'a')) { [IO.Directory]::GetFiles((Join-Path $ll 'a')).Length } else { 0 }
        if ($llCount -lt $saCount) {
            Write-Host "[3/5 資源對齊] 偵測到缺少素材 (LocalLow=$llCount < ShadowAlter=$saCount)，正在補齊..."
            & robocopy $saRes $ll /E /XC /XN /XO /MT:8 /NFL /NDL /NJH /NJS | Out-Null
            $copied += ($saCount - $llCount)
        }
    }
    if ($backedUp -gt 0) {
        Write-Host "[3/5 資源對齊] 已將 $backedUp 個不一致原檔備份至 $bakDir 並更新完成！"
    } else {
        Write-Host "[3/5 資源對齊] OK！card_master_1 與核心素材已與 ShadowAlter 完全一致 (補齊=$copied)"
    }
} else {
    Write-Host '[3/5 資源對齊] 沿用現有 LocalLow 素材。'
}

# [4/5] Auto-detect Radmin VPN & Firewall rule
$rip = (Get-NetIPAddress -AddressFamily IPv4 -ErrorAction SilentlyContinue | Where-Object { $_.IPAddress -like '26.*' } | Select-Object -First 1).IPAddress
if ($rip) {
    $null = & netsh advfirewall firewall show rule name=Shadowbus_Radmin_29600 2>&1
    if ($LASTEXITCODE -ne 0) {
        Write-Host "[4/5 Radmin防火牆] 偵測到 Radmin ($rip) 但尚未放行 29600！"
        if ($modeFlag -ne '--dry-run') {
            Start-Process -FilePath 'netsh.exe' -Verb RunAs -Wait -ArgumentList 'advfirewall firewall add rule name=Shadowbus_Radmin_29600 dir=in action=allow protocol=TCP localport=29600 remoteip=26.0.0.0/8'
        } else {
            Write-Host '     (dry-run 模式跳過 UAC 彈窗)'
        }
    } else {
        Write-Host "[4/5 Radmin防火牆] OK ($rip, 規則已存在)"
    }
} else {
    $rvGui = 'C:\Program Files (x86)\Radmin VPN\RvRvpnGui.exe'
    if (Test-Path $rvGui) { Write-Host '[4/5 Radmin防火牆] 偵測到已裝 Radmin 但未啟動，建議開啟。' }
    else { Write-Host '[4/5 Radmin防火牆] 未裝 Radmin，將自動退回內建免防火牆隧道。' }
}

# [5/5] Auto-check GitHub Release for Shadowbus.dll
$pDir = Join-Path $svDir 'BepInEx\plugins'
$vFile = Join-Path $pDir 'shadowbus_version.txt'
$cur = if (Test-Path $vFile) { (Get-Content $vFile -Raw).Trim() } else { '' }
try {
    $rel = Invoke-RestMethod -Uri 'https://api.github.com/repos/owoak47/Shadowbus-CleanPvP/releases/latest' -Headers @{'User-Agent'='Shadowbus-Auto'} -TimeoutSec 6
    $tag = $rel.tag_name
    $asset = $rel.assets | Where-Object { $_.name -eq 'Shadowbus.dll' } | Select-Object -First 1
    if ($asset -and ($cur -ne $tag -or -not (Test-Path (Join-Path $pDir 'Shadowbus.dll')))) {
        Write-Host "[5/5 自動更新] 下載新版 $tag ..."
        $tmp = Join-Path $pDir 'Shadowbus.dll.tmp'
        Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $tmp -TimeoutSec 20
        if ((Get-Item $tmp).Length -gt 100000) {
            Move-Item $tmp (Join-Path $pDir 'Shadowbus.dll') -Force
            Set-Content $vFile $tag -Encoding ASCII
            Write-Host "[5/5 自動更新] 已更新至 $tag"
        }
    } else {
        Write-Host "[5/5 自動更新] OK (已是最新 $tag)"
    }
} catch {
    Write-Host "[5/5 自動更新] 略過 ($($_.Exception.Message))"
}

$dt = [math]::Round(((Get-Date) - $t0).TotalSeconds, 2)
Write-Host "[完成] 全部 5 項自動偵測耗時 ${dt} 秒！"
if ($modeFlag -ne '--dry-run') {
    Start-Process 'steam://rungameid/453480'
}