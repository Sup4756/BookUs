@echo off
pushd "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\Start-VnpaySandbox.ps1" -TargetEnvironment Main -Mode Stop
set "BookUsExit=%ERRORLEVEL%"
popd
pause
exit /b %BookUsExit%
