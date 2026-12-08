@echo off
chcp 65001 >nul
echo Rubinite Arabic - Uninstall / إزالة التعريب
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0installer\Install-RubiniteArabic.ps1" -Action Uninstall
echo.
pause
