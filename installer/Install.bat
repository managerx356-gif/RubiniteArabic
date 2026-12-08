@echo off
chcp 65001 >nul
echo Rubinite Arabic - Install / تثبيت التعريب
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0installer\Install-RubiniteArabic.ps1" -Action Install
echo.
pause
