@echo off
pushd "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\Start-VnpaySandbox.ps1" -TargetEnvironment Main -Mode Ngrok -ConfigurationConfirmed
set "BookUsExit=%ERRORLEVEL%"
if "%BookUsExit%"=="0" echo IPN tunnel is ready for the Visual Studio Backend on port 7286. Use Stop-BookUs.bat to stop the tunnel.
popd
pause
exit /b %BookUsExit%
