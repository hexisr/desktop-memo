@echo off
setlocal
title DeskMemo Setup
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0install.ps1"
if errorlevel 1 (
    echo.
    echo [X] Install failed. See messages above.
    pause
    exit /b 1
)
timeout /t 4 >nul
exit /b 0
