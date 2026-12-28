@echo off
title Gravebound - One-Click Installer
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0installer\build-installer.ps1"
if errorlevel 1 (
    echo Build failed. Check the messages above.
    pause
    exit /b 1
)
start "" "%~dp0dist\Gravebound-Setup.exe" %*
