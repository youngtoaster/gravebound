@echo off
setlocal
title Gravebound - Build mod
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0installer\build-mod.ps1" %*
if errorlevel 1 (
    echo Build failed. Check the messages above.
    pause
    exit /b 1
)
echo Built "%~dp0dist\Gravebound.tmod"
pause
