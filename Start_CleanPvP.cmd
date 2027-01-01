@echo off
setlocal
chcp 65001 >nul
set "SV_SCRIPT_FILE=%~f0"
set "SV_MODE_FLAG=%~1"
powershell.exe -NoLogo -NoProfile -Command "$s=[IO.File]::ReadAllText($env:SV_SCRIPT_FILE,[Text.Encoding]::UTF8); $m='#__PS_'+'START__'; $i=$s.IndexOf($m); if ($i -lt 0) { exit 1 }; & ([scriptblock]::Create($s.Substring($i)))"
exit /b %ERRORLEVEL%
#__PS_START__
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$scriptDir = [IO.Path]::GetDirectoryName($env:SV_SCRIPT_FILE)
$dryRun = $env:SV_MODE_FLAG -eq '--dry-run'
$syncOnly = $env:SV_MODE_FLAG -eq '--sync-only'
$verifyOnly = $env:SV_MODE_FLAG -eq '--verify-only'
$launchAlter = $env:SV_MODE_FLAG -eq '--alter'
$alterDryRun = $env:SV_MODE_FLAG -eq '--alter-dry-run'
$script:pendingSync = $false
$ll = Join-Path $env:USERPROFILE 'AppData\LocalLow\Cygames\Shadowverse'
$batch = (Get-Date -Format 'yyyyMMdd_HHmmss_fff') + '_' + $PID

function Find-SteamGame {
    $candidates = @($scriptDir)
    $steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
    if ($steam) {
        $steam = $steam.Replace('/', '\')
        $candidates += Join-Path $steam 'steamapps\common\Shadowverse'
        $vdf = Join-Path $steam 'steamapps\libraryfolders.vdf'
        if ([IO.File]::Exists($vdf)) {
            foreach ($match in [regex]::Matches([IO.File]::ReadAllText($vdf), '"path"\s+"([^"]+)"')) {
                $library = $match.Groups[1].Value.Replace('\\', '\')
                $candidates += Join-Path $library 'steamapps\common\Shadowverse'
            }
        }
    }
    $candidates += @(
        'E:\SteamLibrary\steamapps\common\Shadowverse',
        'D:\SteamLibrary\steamapps\common\Shadowverse',
        'C:\Program Files (x86)\Steam\steamapps\common\Shadowverse'
    )
    foreach ($candidate in ($candidates | Select-Object -Unique)) {
        if ([IO.File]::Exists((Join-Path $candidate 'Shadowverse.exe'))) { return $candidate }
    }
}

function Resolve-AlterDir($path) {
    if (-not $path) { return }
    if ([IO.File]::Exists((Join-Path $path 'ShadowAlter-en\ShadowAlter.exe'))) { return $path }
    if ([IO.File]::Exists((Join-Path $path 'ShadowAlter.exe'))) {
        if ((Split-Path $path -Leaf) -eq 'ShadowAlter-en') { return (Split-Path $path -Parent) }
        return $path
    }
}

function Find-AlterDir($gameDir) {
    $cfg = Join-Path $gameDir 'Mods\shadowalter_path.txt'
    if ([IO.File]::Exists($cfg)) {
        $saved = [IO.File]::ReadAllText($cfg).Trim().Trim('"')
        $hit = Resolve-AlterDir $saved
        if ($hit) { return $hit }
    }
    $proc = Get-Process ShadowAlter -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($proc.Path) {
        $hit = Resolve-AlterDir (Split-Path $proc.Path -Parent)
        if ($hit) { return $hit }
    }
    $skip = @('Windows','Program Files','Program Files (x86)','ProgramData','Users','$Recycle.Bin','System Volume Information','Recovery','PerfLogs')
    $roots = @("$env:USERPROFILE\Desktop", "$env:USERPROFILE\Downloads")
    $roots += (Get-PSDrive -PSProvider FileSystem | Where-Object { $_.Free -ne $null -and $_.Name.Length -eq 1 -and -not $_.DisplayRoot }).Root
    foreach ($root in ($roots | Where-Object { $_ } | Select-Object -Unique)) {
        if (-not [IO.Directory]::Exists($root)) { continue }
        $level = Get-ChildItem -LiteralPath $root -Directory -ErrorAction SilentlyContinue |
            Where-Object { $_.Name -notin $skip -and -not ($_.Attributes -band [IO.FileAttributes]::ReparsePoint) }
        foreach ($dir in $level) {
            if ($dir.Name -like '*ShadowAlter*') {
                $hit = Resolve-AlterDir $dir.FullName
                if ($hit) { return $hit }
            }
        }
        foreach ($dir in $level) {
            foreach ($child in (Get-ChildItem -LiteralPath $dir.FullName -Directory -Filter '*ShadowAlter*' -ErrorAction SilentlyContinue)) {
                $hit = Resolve-AlterDir $child.FullName
                if ($hit) { return $hit }
            }
        }
    }
}

function Assert-LocalPath($path) {
    $part = [IO.Path]::GetFullPath($path)
    if ($part -notmatch '^[A-Za-z]:\\') { throw '僅接受本機檔案路徑' }
    while ($part) {
        if ([IO.File]::Exists($part) -or [IO.Directory]::Exists($part)) {
            if ([IO.File]::GetAttributes($part) -band [IO.FileAttributes]::ReparsePoint) { throw '略過含連結的檔案或資料夾' }
        }
        $part = [IO.Path]::GetDirectoryName($part)
    }
}

function Test-VerifiedFile($path, [long]$size, $digest) {
    Assert-LocalPath $path
    if (-not [IO.File]::Exists($path) -or ([IO.FileInfo]::new($path)).Length -ne $size) { return $false }
    return ((Get-FileHash -LiteralPath $path -Algorithm SHA256 -ErrorAction Stop).Hash -eq $digest)
}

# 暫存檔與目標在同一目錄。先驗證，再以原子替換保留舊版，最後重讀確認。
function Install-VerifiedFile($stage, $dest, $bak, [long]$size, $digest) {
    if (-not (Test-VerifiedFile $stage $size $digest)) { throw '暫存檔的大小或 SHA-256 不符，取消替換' }
    $existing = [IO.File]::Exists($dest)
    if ($existing) {
        Assert-LocalPath $bak
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($bak))
        [IO.File]::Replace($stage, $dest, $bak, $true)
    } else {
        [IO.File]::Move($stage, $dest)
    }
    try {
        if (-not (Test-VerifiedFile $dest $size $digest)) { throw '寫入後驗證失敗' }
    } catch {
        if ($existing) { [IO.File]::Replace($bak, $dest, $stage, $true) }
        else { [IO.File]::Delete($dest) }
        throw
    }
}

function Get-BattleSources($relative) {
    foreach ($folder in (@($scriptDir,$svDir) | Select-Object -Unique)) {
        Join-Path $folder "LocalLow_Assets\$relative"
        Join-Path (Split-Path $folder -Parent) "LocalLow_Assets\$relative"
    }
    if ($script:assetRoot) {
        Join-Path $script:assetRoot $relative
        Join-Path $script:assetRoot "LocalLow_Assets\$relative"
    }
}

function Sync-BattleFile($relative, [long]$size, $digest) {
    $dest = Join-Path $ll $relative
    if (Test-VerifiedFile $dest $size $digest) {
        Write-Host "  已驗證，無需更新 $relative"
        return
    }
    if (-not $syncOnly) {
        $script:pendingSync = $true
        Write-Host "  與 Google Drive 基準不符或缺檔 $relative，保留原檔。請執行 Start_CleanPvP.cmd --sync-only 修復。"
        return
    }
    $src = $null
    foreach ($candidate in (Get-BattleSources $relative)) {
        try {
            if (Test-VerifiedFile $candidate $size $digest) { $src = $candidate; break }
        } catch { Write-Host "  無法讀取來源 $candidate" }
    }
    if (-not $src) {
        $script:pendingSync = $true
        Write-Host "  未找到符合基準的 $relative，請檢查五卷解壓後的 LocalLow_Assets。原檔保持不變。"
        return
    }
    $bak = Join-Path $ll "_backup_before_sync\$batch\$relative"
    $stage = $dest + '.' + [guid]::NewGuid().ToString('N') + '.tmp'
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($dest))
    try {
        [IO.File]::Copy($src, $stage)
        Install-VerifiedFile $stage $dest $bak $size $digest
        Write-Host "  已更新並驗證 $relative"
        if ([IO.File]::Exists($bak)) { Write-Host "  原檔備份於 $bak" }
    } finally { if ([IO.File]::Exists($stage)) { [IO.File]::Delete($stage) } }
}

function Update-Plugin {
    $repo = 'owoak47/Shadowbus-CleanPvP'
    $rel = Invoke-RestMethod -Uri "https://api.github.com/repos/$repo/releases/latest" -Headers @{'User-Agent'='Shadowbus-Auto'} -TimeoutSec 6
    $tag = [string]$rel.tag_name
    $assets = @($rel.assets | Where-Object { $_.name -ceq 'Shadowbus.dll' })
    if ($tag -cnotmatch '^v\d+\.\d+\.\d+-pvp\.\d+$' -or $assets.Count -ne 1) { throw '找不到可驗證的正式版 Shadowbus.dll' }
    $asset = $assets[0]
    $url = "https://github.com/$repo/releases/download/$tag/Shadowbus.dll"
    if ($asset.browser_download_url -cne $url -or $asset.digest -notmatch '^sha256:([0-9a-f]{64})$' -or -not $asset.digest) {
        throw 'GitHub 附件網址或 SHA-256 不符合要求'
    }
    $digest = $asset.digest.Substring(7)
    $size = [long]$asset.size
    if ($size -le 0) { throw 'GitHub 附件缺少有效長度' }
    $dest = Join-Path $pDir 'Shadowbus.dll'
    if ([IO.File]::Exists($dest)) {
        $installed = [Reflection.AssemblyName]::GetAssemblyName($dest).Version
        $remote = [version]($tag.Substring(1).Replace('-pvp.', '.'))
        if ($installed -gt $remote) { Write-Host "  保留較新本機版本 $installed"; return }
    }
    if (Test-VerifiedFile $dest $size $digest) { Write-Host "  已驗證目前版本 $tag"; return }
    $stage = $dest + '.' + [guid]::NewGuid().ToString('N') + '.tmp'
    $bak = Join-Path $svDir "Mods\_backup_before_sync\$batch\Shadowbus.dll.bak"
    try {
        Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $stage -TimeoutSec 30
        Install-VerifiedFile $stage $dest $bak $size $digest
        Write-Host "  已更新並驗證 Shadowbus.dll $tag"
    } finally { [IO.File]::Delete($stage) }
}

function Start-ShadowAlter($gameDir, $dry) {
    $found = $null
    try { $found = Find-AlterDir $gameDir } catch { }
    if (-not $found -and -not $dry) {
        Write-Host ''
        Write-Host '尚未自動偵測到 ShadowAlter 資料夾。'
        Write-Host '請拖曳或貼上含 ShadowAlter.exe 的資料夾路徑（注意：不是 Steam 的 Shadowverse 資料夾）：'
        $inputPath = Read-Host 'ShadowAlter 路徑'
        if ($inputPath) {
            $clean = $inputPath.Trim().Trim('"')
            $found = Resolve-AlterDir $clean
            if (-not $found) {
                Write-Host "[錯誤] 在 `"$clean`" 內找不到 ShadowAlter.exe（請確認不是選到 Steam 的 Shadowverse 資料夾）。"
                if ([Environment]::UserInteractive) { [void](Read-Host '按 Enter 結束') }
                exit 1
            }
        } else {
            Write-Host '[已取消] 未輸入 ShadowAlter 路徑。'
            exit 1
        }
    }
    if (-not $found) {
        Write-Host '[錯誤] 未找到 ShadowAlter.exe。'
        exit 1
    }
    $exe = Join-Path $found 'ShadowAlter-en\ShadowAlter.exe'
    if (-not [IO.File]::Exists($exe)) { $exe = Join-Path $found 'ShadowAlter.exe' }
    if (-not [IO.File]::Exists($exe)) {
        Write-Host "[錯誤] 找不到執行檔：$exe"
        exit 1
    }
    if ($gameDir -and -not $dry) {
        $modsDir = Join-Path $gameDir 'Mods'
        [void][IO.Directory]::CreateDirectory($modsDir)
        [IO.File]::WriteAllText((Join-Path $modsDir 'shadowalter_path.txt'), $found, (New-Object System.Text.UTF8Encoding($false)))
    }
    $workDir = Split-Path $exe -Parent
    $tmpDir = Join-Path $found 'tmp'
    if ($dry) {
        Write-Host "[Alter 預覽] ShadowAlter 執行檔：$exe"
        Write-Host "[Alter 預覽] 工作目錄：$workDir"
        Write-Host "[Alter 預覽] 暫存目錄：$tmpDir"
        exit 0
    }
    [void][IO.Directory]::CreateDirectory($tmpDir)
    $env:TEMP = $tmpDir
    $env:TMP = $tmpDir
    Write-Host "[啟動 ShadowAlter] $exe"
    Start-Process -FilePath $exe -WorkingDirectory $workDir
    exit 0
}

Write-Host 'Shadowverse CleanPvP   |   統一啟動器（CleanPvP 雙人對戰 / ShadowAlter）'
if ($dryRun) { Write-Host '預覽模式，僅檢查本機檔案。' }

$svDir = Find-SteamGame
if ($launchAlter -or $alterDryRun) {
    Start-ShadowAlter $svDir $alterDryRun
}
if (-not $dryRun -and -not $syncOnly -and -not $verifyOnly -and $env:SV_MODE_FLAG -ne '--clean' -and [Environment]::UserInteractive) {
    Write-Host ''
    Write-Host '  [1] 啟動 CleanPvP 雙人對戰版（預設，直接按 Enter）'
    Write-Host '  [2] 啟動 ShadowAlter 私服客戶端'
    Write-Host ''
    $pick = Read-Host '請選擇模式 [1/2]'
    if ($pick.Trim() -eq '2') {
        Start-ShadowAlter $svDir $false
    }
}

if (-not $svDir) { Write-Host '[1/5] 找不到已安裝的 Shadowverse，請先以 Steam 安裝遊戲。此腳本不安裝遊戲本體。'; exit 1 }
Write-Host "[1/5 遊戲目錄] $svDir"
$pDir = Join-Path $svDir 'BepInEx\plugins'
if (-not [IO.Directory]::Exists($pDir)) { Write-Host '[1/5] 缺少 BepInEx\plugins，請先將 CleanPvP 模組包解壓到既有遊戲目錄。'; exit 1 }

$script:assetRoot = $null
Write-Host '[2/5 來源] Google Drive 五卷遊戲包，無需掛載或安裝 Alter。'

if (-not $dryRun -and -not $verifyOnly -and (Get-Process -Name Shadowverse,ShadowAlter -ErrorAction SilentlyContinue)) {
    Write-Host '請先關閉正在執行的 Shadowverse 或 ShadowAlter，已略過本次更新。'
    exit 2
}
Write-Host '[3/5 對戰資料] 核對 Google Drive 基準（.17 內建卡檔與技能說明摘要）。'
$files = @(
    @{ relative='cardmaster\card_master_1'; size=15585648; digest='109644c58a9ea638c637002d15215da922959281fa8e5509a35455b6cc175911' },
    @{ relative='a\master_skilldesctext.unity3d'; size=2546804; digest='4e528ceecb575b4f9d872907c3e0ec260032c13b23ed0b67718904f131f6a3ee' }
)
foreach ($entry in $files) {
    try { Sync-BattleFile @entry }
    catch { $script:pendingSync = $true; Write-Host "  $($entry.relative) 無法完成驗證或更新，$($_.Exception.Message)" }
}

if ($script:pendingSync -and -not $dryRun -and -not $verifyOnly -and -not $syncOnly -and $env:SV_MODE_FLAG -ne '--clean' -and [Environment]::UserInteractive) {
    Write-Host '請準備私人 Google Drive 五卷解壓後的 LocalLow_Assets。'
    if ((Read-Host '按 R 修復後繼續，或按 Enter 保留原檔並啟動') -eq 'R') {
        $inputRoot = (Read-Host '貼上 LocalLow_Assets 路徑，若在遊戲目錄或上一層則直接按 Enter').Trim().Trim('"')
        if ($inputRoot) {
            Assert-LocalPath $inputRoot
            $script:assetRoot = $inputRoot
        }
        $syncOnly = $true
        $script:pendingSync = $false
        foreach ($entry in $files) {
            try { Sync-BattleFile @entry }
            catch { $script:pendingSync = $true; Write-Host "  修復失敗，$($_.Exception.Message)" }
        }
        $syncOnly = $false
    }
}
if ($syncOnly -or $verifyOnly) {
    if ($script:pendingSync) { exit 2 }
    exit 0
}
if ($dryRun) {
    Write-Host '[4/5 防火牆] 預覽模式略過。'
    Write-Host '[5/5 GitHub] 預覽模式略過更新與啟動。'
    exit 0
}

try {
    $rip = Get-NetIPAddress -AddressFamily IPv4 -ErrorAction SilentlyContinue | Where-Object { $_.IPAddress -like '26.*' -and $_.InterfaceAlias -like '*Radmin*' } | Select-Object -First 1
    if ($rip) {
        $null = & netsh.exe advfirewall firewall show rule name=Shadowbus_Radmin_29600 2>&1
        if ($LASTEXITCODE -ne 0) {
            Write-Host '[4/5 Radmin] 正在請求允許 Radmin 網段使用 TCP 29600。'
            $rule = Start-Process -FilePath 'netsh.exe' -Verb RunAs -WindowStyle Hidden -Wait -PassThru -ArgumentList 'advfirewall firewall add rule name=Shadowbus_Radmin_29600 dir=in action=allow protocol=TCP localport=29600 remoteip=26.0.0.0/8'
            if ($rule.ExitCode -ne 0) { throw '防火牆規則未建立' }
        } else { Write-Host '[4/5 Radmin] 已有防火牆規則。' }
        foreach ($protocol in @('TCP','UDP')) {
            $name = "Shadowbus_Radmin_Friends_29601_$protocol"
            $null = & netsh.exe advfirewall firewall show rule "name=$name" 2>&1
            if ($LASTEXITCODE -ne 0) {
                Write-Host "[4/5 Radmin] 正在請求允許 Radmin 好友服務 $protocol 29601-29609。"
                $argsList = "advfirewall firewall add rule name=$name dir=in action=allow protocol=$protocol localport=29601-29609 remoteip=26.0.0.0/8 localip=$($rip.IPAddress)"
                $rule = Start-Process -FilePath 'netsh.exe' -ArgumentList $argsList -Verb RunAs -WindowStyle Hidden -Wait -PassThru
                if ($rule.ExitCode -ne 0) { throw '無法建立好友規則' }
            }
        }
    } else { Write-Host '[4/5 Radmin] 未偵測到使用中的 Radmin 網卡，略過防火牆檢查。' }
} catch { Write-Host "[4/5 Radmin] 無法設定防火牆，$($_.Exception.Message)" }

Write-Host '[5/5 GitHub] 檢查 Shadowbus.dll'
try { Update-Plugin }
catch { Write-Host "  未完成更新，$($_.Exception.Message)" }
Start-Process 'steam://rungameid/453480'
