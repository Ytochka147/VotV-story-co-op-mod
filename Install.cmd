@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" goto compiler
"%CSC%" /nologo /target:exe /platform:x64 /codepage:65001 /optimize+ /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:System.IO.Compression.dll /out:InstallATV.exe Installer.cs Language.cs Translations.cs
if errorlevel 1 goto failed
"%~dp0InstallATV.exe"
if errorlevel 1 goto failed
popd
exit /b 0
:compiler
echo Missing .NET Framework 4.x compiler for 64-bit Windows.
:failed
echo Stopped. Check the message above.
pause
popd
exit /b 1
