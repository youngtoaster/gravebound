@echo off
title Gravebound - One-Click Installer
setlocal
set "SCRIPT_DIR=%~dp0"
if exist "%SCRIPT_DIR%dist\Gravebound-Setup.exe" (
    start "" "%SCRIPT_DIR%dist\Gravebound-Setup.exe" %*
    exit /b 0
)
echo Gravebound-Setup.exe was not found next to this script.
echo Building installer now...
powershell -NoProfile -ExecutionPolicy Bypass -File "%SCRIPT_DIR%installer\build-installer.ps1"
if errorlevel 1 (
    echo Build failed. Press any key to close.
    pause >nul
    exit /b 1
)
start "" "%SCRIPT_DIR%dist\Gravebound-Setup.exe" %*
