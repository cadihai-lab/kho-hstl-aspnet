@echo off
rem Sao luu ngay.
net session >nul 2>&1
if %errorlevel% neq 0 (
  powershell -NoProfile -Command "Start-Process -Verb RunAs -FilePath '%~f0'"
  exit /b
)
"%~dp0ung_dung\KhoHstl.exe" sao-luu
pause
