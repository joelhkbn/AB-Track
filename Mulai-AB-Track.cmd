@echo off
setlocal
cd /d "%~dp0" || exit /b 1
if not exist "AB-Track-0.8.10.exe" (
  echo AB-Track-0.8.10.exe tidak ada. Ekstrak seluruh ZIP terlebih dahulu.
  pause
  exit /b 1
)
start "" "%~dp0AB-Track-0.8.10.exe"
exit /b %errorlevel%




