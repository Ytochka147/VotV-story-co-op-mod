@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "App=%~dp0Dist\StoryCoop-1.4.0-Win64\StoryCoop.exe"
if exist "%App%" goto ready
call Build.cmd
if errorlevel 1 goto failed
:ready
start "" /D "%~dp0Dist\StoryCoop-1.4.0-Win64" "%App%"
popd
exit /b 0
:failed
echo [!] StoryCoop build failed. See README.md
pause
popd
exit /b 1
