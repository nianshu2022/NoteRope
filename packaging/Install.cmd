@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0install.ps1"
if errorlevel 1 (
    if not defined NOTEROPE_TEST_ID pause
    exit /b 1
)
