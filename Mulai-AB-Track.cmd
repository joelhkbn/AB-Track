@echo off
setlocal
cd /d "%~dp0" || exit /b 1
if not exist "AB-Track-0.8.4.exe" (
  echo AB-Track-0.8.4.exe tidak ada. Ekstrak seluruh ZIP terlebih dahulu.
  pause
  exit /b 1
)
start "" "%~dp0AB-Track-0.8.4.exe"
exit /b %errorlevel%




