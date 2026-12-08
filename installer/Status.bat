@echo off
chcp 65001 >nul
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0installer\Install-RubiniteArabic.ps1" -Action Status
pause
