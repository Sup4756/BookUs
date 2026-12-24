@echo off
pushd "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\Start-VnpaySandbox.ps1" -TargetEnvironment Main -Mode All -ConfigurationConfirmed
set "BookUsExit=%ERRORLEVEL%"
if not "%BookUsExit%"=="0" echo BookUs could not start. Read the error above. Stop Visual Studio debugging first if ports are occupied.
popd
pause
exit /b %BookUsExit%
