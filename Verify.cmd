@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" goto compiler
"%CSC%" /nologo /target:exe /platform:x64 /codepage:65001 /optimize+ /r:System.Core.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /out:Pack.exe Installer.cs Build\Dependencies.cs
if errorlevel 1 exit /b 1
"%CSC%" /nologo /target:exe /platform:x64 /codepage:65001 /optimize+ /r:System.Windows.Forms.dll /r:System.Core.dll /r:System.Drawing.dll /out:CheckItems.exe ItemCheck.cs Language.cs Translations.cs Decor.cs
if errorlevel 1 exit /b 1
Pack.exe --selftest
if errorlevel 1 exit /b 1
CheckItems.exe --selftest
if errorlevel 1 exit /b 1
"%CSC%" /nologo /target:winexe /platform:x64 /codepage:65001 /optimize+ /r:System.Windows.Forms.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /define:STORYCOOP /main:StoryCoop.Program /out:LauncherCheck.exe Launcher\*.cs ItemCheck.cs Language.cs Translations.cs Decor.cs
if errorlevel 1 exit /b 1
"%CSC%" /nologo /target:exe /platform:x64 /codepage:65001 /optimize+ /r:System.Windows.Forms.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /define:STORYCOOP,TRIALS /main:StoryCoop.LocalTrials /out:TestCoop.exe Launcher\*.cs Tests\*.cs ItemCheck.cs Language.cs Translations.cs Decor.cs
if errorlevel 1 exit /b 1
TestCoop.exe --selftest
if errorlevel 1 exit /b 1
popd
exit /b 0
:compiler
echo Requires Windows x64 and .NET Framework 4.8
exit /b 1
