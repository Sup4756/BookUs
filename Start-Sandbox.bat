@echo off
pushd "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\Start-VnpaySandbox.ps1" -Mode All -ConfigurationConfirmed
set "SandboxExit=%ERRORLEVEL%"
if not "%SandboxExit%"=="0" (
  echo Sandbox failed to start. Read the error above and service logs.
) else (
  echo Sandbox launcher finished. Use Stop-Sandbox.bat if a managed session is still running.
)
popd
pause
exit /b %SandboxExit%
