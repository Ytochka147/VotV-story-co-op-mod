@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" goto compiler
"%CSC%" /nologo /target:exe /platform:x64 /codepage:65001 /optimize+ /r:System.Windows.Forms.dll /r:System.Core.dll /r:System.Drawing.dll /define:STORYCOOP,TRIALS /main:StoryCoop.LocalTrials /out:TestCoop.exe Launcher\*.cs Tests\*.cs ItemCheck.cs Language.cs Translations.cs Decor.cs
if errorlevel 1 goto failed
"%~dp0TestCoop.exe"
set "result=%errorlevel%"
pause
popd
exit /b %result%
:compiler
echo Windows x64, .NET Framework 4.8
:failed
pause
popd
exit /b 1
