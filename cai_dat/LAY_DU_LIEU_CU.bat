@echo off
rem Chay tren may dang co ban cu: gom du lieu de mang sang may chu moi (chi doc).
net session >nul 2>&1
if %errorlevel% neq 0 (
  powershell -NoProfile -Command "Start-Process -Verb RunAs -FilePath '%~f0'"
  exit /b
)
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0LAY_DU_LIEU_CU.ps1" %*
pause
