@echo off
setlocal
cd /d "%~dp0"
echo Building PowerOffFix...
dotnet build -c Release
if errorlevel 1 exit /b 1
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\create-shortcut.ps1"
echo.
echo Done: %~dp0bin\Release\net48\PowerOffFix.exe
pause