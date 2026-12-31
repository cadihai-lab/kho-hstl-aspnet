@echo off
rem Phuc hoi du lieu tu mot ban sao luu.
net session >nul 2>&1
if %errorlevel% neq 0 (
  powershell -NoProfile -Command "Start-Process -Verb RunAs -FilePath '%~f0'"
  exit /b
)
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0PHUC_HOI.ps1" %*
pause
