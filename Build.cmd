@echo off
setlocal
cd /d "%~dp0" || exit /b 1
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (echo Compiler .NET Framework tidak ditemukan. & exit /b 1)
set "DEST=%~dp0bin"
if exist "D:\Codex\" set "DEST=D:\Codex\Build\OBS-CunTrack\0.8.10\Release\AnyCPU"
if exist "D:\Codex\Temp\" (set "TEMP=D:\Codex\Temp"& set "TMP=D:\Codex\Temp")
if not exist "%DEST%\" mkdir "%DEST%" || exit /b 1
set "FLAGS=/nologo /optimize+ /codepage:65001 /platform:anycpu /win32icon:AB-Track.ico /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll"
set "FILES=Form.cs Tracking.cs Obs.cs Tests.cs QualityTests.cs Studio.cs AppServices.cs AppUpdateUi.cs TierUi.cs"
"%CSC%" %FLAGS% /target:winexe "/out:%DEST%\AB-Track-0.8.10.exe" %FILES% || exit /b 1
echo %DEST%\AB-Track-0.8.10.exe
if /i not "%~1"=="test" exit /b 0
for %%T in (UiChecks DemoChecks WorshipChecks UpdateChecks SizeChecks TierChecks) do (
  "%CSC%" %FLAGS% /target:exe /main:%%T "/out:%DEST%\%%T.exe" %FILES% %%T.cs || exit /b 1
  "%DEST%\%%T.exe" || exit /b 1
)
"%CSC%" %FLAGS% /target:exe "/out:%DEST%\RecoveryChecks.exe" "/r:%DEST%\AB-Track-0.8.10.exe" RecoveryChecks.cs || exit /b 1
"%DEST%\RecoveryChecks.exe" || exit /b 1
start "" /b /wait "%DEST%\AB-Track-0.8.10.exe" --self-test || exit /b 1
start "" /b /wait "%DEST%\AB-Track-0.8.10.exe" --quality || exit /b 1
exit /b 0



