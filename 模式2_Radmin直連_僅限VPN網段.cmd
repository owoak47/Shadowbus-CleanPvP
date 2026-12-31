@echo off
chcp 65001 >nul
setlocal
set "CFG=%~dp0BepInEx\config\08c8e386-a794-442f-a98c-aec65a183898.cfg"

echo ==================================================
echo   Shadowverse Radmin VPN Direct Setup
echo ==================================================
for /f "usebackq delims=" %%I in (`powershell -NoProfile -Command "(Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.IPAddress -like '26.*' } | Select-Object -First 1).IPAddress"`) do set "RADMIN_IP=%%I"
if "%RADMIN_IP%"=="" (
    echo [ERROR] Radmin VPN IP (26.x.x.x) not detected! Please open Radmin VPN and join your friend group first.
    pause
    exit /b 1
)
echo Detected Radmin VPN IP: %RADMIN_IP%
if exist "%CFG%" (
    powershell -NoProfile -Command "$p = '%CFG%'; $ip = '%RADMIN_IP%'; $c = Get-Content -LiteralPath $p -Raw; $c = $c -replace '(?m)^BindAddress\s*=.*$', ('BindAddress = ' + $ip); $c = $c -replace '(?m)^AdvertisedAddress\s*=.*$', ('AdvertisedAddress = ' + $ip); $c = $c -replace '(?m)^Port\s*=.*$', 'Port = 29600'; $c = $c -replace '(?m)^DisconnectGraceSeconds\s*=.*$', 'DisconnectGraceSeconds = 60'; $c = $c -replace '(?m)^SshTarget\s*=.*$', 'SshTarget = '; Set-Content -LiteralPath $p -Value $c -Encoding UTF8"
)
echo Adding Windows Firewall rule (TCP 29600, Radmin 26.0.0.0/8 ONLY)...
powershell -NoProfile -Command "Start-Process -FilePath 'netsh.exe' -Verb RunAs -Wait -ArgumentList 'advfirewall firewall add rule name=Shadowbus_Radmin_29600 dir=in action=allow protocol=TCP localport=29600 remoteip=26.0.0.0/8'"
echo [OK] Radmin Direct Mode Ready (%RADMIN_IP%:29600)
pause