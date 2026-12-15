@echo off
setlocal
pushd "%~dp0" || exit /b 1
call Verify.cmd
if errorlevel 1 exit /b 1
Pack.exe --build
set "rc=%errorlevel%"
popd
exit /b %rc%
