@echo off
pushd "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\Start-VnpaySandbox.ps1" -Mode Stop
set "SandboxExit=%ERRORLEVEL%"
if not "%SandboxExit%"=="0" echo Could not completely stop the managed session. Read the error above.
popd
pause
exit /b %SandboxExit%
