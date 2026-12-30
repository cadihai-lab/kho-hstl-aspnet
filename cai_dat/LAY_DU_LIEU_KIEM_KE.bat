@echo off
rem Lay du lieu kho cho chuong trinh kiem ke bang dien thoai (chi doc).
net session >nul 2>&1
if %errorlevel% neq 0 (
  powershell -NoProfile -Command "Start-Process -Verb RunAs -FilePath '%~f0'"
  exit /b
)
"%~dp0ung_dung\KhoHstl.exe" xuat-kiem-ke --ra "%~dp0kiem_ke"
pause
