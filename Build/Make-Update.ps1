# Windows x64, .NET Framework 4.8. The player runs a single offline executable.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$project = Split-Path -Parent $PSScriptRoot
$compiler = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$zip = 'StoryCoop-1.4.2-Win64.zip'

$name = 'StoryCoop-Update-1.4.2.exe'
Push-Location -LiteralPath $project
try {
    $out = Join-Path $project 'Dist'
    if (-not (Test-Path -LiteralPath $out)) { New-Item -ItemType Directory -Path $out | Out-Null }
    if ((Get-Item -LiteralPath $out).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Use an ordinary Dist folder' }
    $archive = Join-Path $out $zip
    $hash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
    $size = (Get-Item -LiteralPath $archive).Length
    if ((Get-Content -LiteralPath ($archive+'.sha256') -Raw).Trim() -ne ($hash+'  '+$zip)) { throw 'Portable ZIP mismatch' }
    $pin = Join-Path $out 'BuildDigest.cs'
    [IO.File]::WriteAllText($pin, ('internal static class BuildDigest { internal const string Hash="'+$hash+'"; internal const long Size='+$size+'L; }'))
    $shared = @('/nologo','/platform:x64','/optimize+','/codepage:65001','/r:System.Core.dll','/r:System.Windows.Forms.dll',
        '/r:System.Drawing.dll','/r:System.IO.Compression.dll',"/resource:$archive,v142.zip",$pin,
        'Update\Package.cs','Update\Storage.cs','Update\Upgrade.cs','Update\Words.cs','Update\Window.cs')
    $file = Join-Path $out $name
    if (Test-Path -LiteralPath $file) { throw 'Choose a clean build directory' }
    & $compiler /target:winexe /main:StoryCoop.Update.Entry "/out:$file" @shared
    if ($LASTEXITCODE -ne 0) { throw 'Updater compilation failed' }
    $test = Start-Process -FilePath $file -ArgumentList '--verify' -WindowStyle Hidden -PassThru -Wait
    if ($test.ExitCode -ne 0) { throw 'Embedded release verification failed' }
    Write-Output 'OK / verified embedded v1.4.2 ZIP, 110 game entries and 14 mod components'
    $runner = Join-Path $out ('upgrade-test-' + [guid]::NewGuid().ToString('N') + '.exe')
    $stub = Join-Path $out 'TestLegacyLauncher.exe'
    & $compiler /nologo /target:winexe "/out:$stub" Tests\Updater\OldLauncher.cs
    if ($LASTEXITCODE -ne 0) { throw 'Fixture launcher compilation failed' }
    $stub141 = Join-Path $out 'TestLegacy141.exe'
    & $compiler /nologo /target:winexe /define:RELEASE141 "/out:$stub141" Tests\Updater\OldLauncher.cs
    if ($LASTEXITCODE -ne 0) { throw 'Fixture 1.4.1 compilation failed' }
    & $compiler /target:exe /main:StoryCoop.Update.Fixtures "/out:$runner" @shared Tests\Updater\UpgradeFixtures.cs
    if ($LASTEXITCODE -ne 0) { throw 'Fixture compilation failed' }
    & $runner
    if ($LASTEXITCODE -ne 0) { throw 'Upgrade checks failed' }
    $digest = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant()
    [IO.File]::WriteAllText($file+'.sha256', $digest+'  '+$name+[char]10, [Text.UTF8Encoding]::new($false))
    Write-Output "OK / $name / SHA-256 $digest"
}
finally { Pop-Location }
