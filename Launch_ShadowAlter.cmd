@echo off
chcp 65001 >nul
setlocal
set "SV_DIR=%~dp0"
set "CFG_SA=%SV_DIR%Mods\shadowalter_path.txt"

echo ============================================================
echo   ShadowAlter - Standalone Direct Launcher
echo ============================================================

set "SA_DIR="
if exist "%CFG_SA%" set /p SA_DIR=<"%CFG_SA%"

if "%SA_DIR%"=="" (
    for %%D in ("C:\ShadowAlter" "D:\ShadowAlter" "E:\ShadowAlter" "E:\sv_mod\ShadowAlter" "%USERPROFILE%\Desktop\ShadowAlter" "%USERPROFILE%\Downloads\ShadowAlter") do (
        if exist "%%~D\ShadowAlter-en\ShadowAlter.exe" set "SA_DIR=%%~D"
        if exist "%%~D\ShadowAlter.exe" set "SA_DIR=%%~D"
    )
)

if "%SA_DIR%"=="" (
    echo ShadowAlter folder not found automatically.
    echo Please drag or paste your ShadowAlter folder path [ex: C:\ShadowAlter]:
    set /p SA_DIR=ShadowAlter Folder: 
)

if "%SA_DIR%"=="" (
    echo [CANCELLED] No ShadowAlter folder provided.
    pause
    exit /b 1
)

set "SA_DIR=%SA_DIR:"=%"
set "SA_EXE="
if exist "%SA_DIR%\ShadowAlter-en\ShadowAlter.exe" set "SA_EXE=%SA_DIR%\ShadowAlter-en\ShadowAlter.exe"
if "%SA_EXE%"=="" if exist "%SA_DIR%\ShadowAlter.exe" set "SA_EXE=%SA_DIR%\ShadowAlter.exe"

if "%SA_EXE%"=="" (
    echo [ERROR] Could not find ShadowAlter.exe inside "%SA_DIR%".
    pause
    exit /b 1
)

if not exist "%SV_DIR%Mods" mkdir "%SV_DIR%Mods" >nul 2>&1
> "%CFG_SA%" echo %SA_DIR%

for %%F in ("%SA_EXE%") do set "SA_WORK=%%~dpF"
set "SA_TMP=%SA_DIR%\tmp"
if not exist "%SA_TMP%" mkdir "%SA_TMP%" >nul 2>&1
set "TEMP=%SA_TMP%"
set "TMP=%SA_TMP%"

echo [OK] Launching ShadowAlter: "%SA_EXE%"
echo      Writable TEMP: "%SA_TMP%"
start "" /D "%SA_WORK%" "%SA_EXE%"
ping -n 2 127.0.0.1 >nul