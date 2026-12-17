# Windows CI only. No account, YouTube request, user media or game files.
param([string]$Candidate = '', [string]$PortholeTest = '')
$ErrorActionPreference = 'Stop'
if ($Candidate) { $Candidate = (Resolve-Path -LiteralPath $Candidate).Path }
$root = Join-Path $env:RUNNER_TEMP ('story-media-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $root | Out-Null
Push-Location -LiteralPath $root
try {
    function Test-ReleaseFile($Url,$Sha,$File) {
        Invoke-WebRequest -UseBasicParsing -Uri $Url -OutFile $File -MaximumRetryCount 2
        if ((Get-FileHash -LiteralPath $File).Hash -ne $Sha) { throw "Bad download of $File" }
    }
    Test-ReleaseFile 'https://github.com/yt-dlp/yt-dlp/releases/download/2026.12.12/yt-dlp.exe' '4ecf269cf8d492df9a1e5c8b52658a2b531bb18cb7739045229707fa3d8c76b6' 'yt-dlp.exe'
    Test-ReleaseFile 'https://github.com/denoland/deno/releases/download/v2.9.9/deno-x86_64-pc-windows-msvc.zip' 'efdeb5d780faba02b4af2dddaaae6b360c188f97f0e43774df56e0240b7aeade' 'deno.zip'
    Test-ReleaseFile 'https://github.com/GyanD/codexffmpeg/releases/download/9.1/ffmpeg-9.1-essentials_build.zip' 'b9bbbb3acece000cbeec994f856649354e52c773807841e78908374b24d658fd' 'audio.zip'
    foreach ($zip in @('deno.zip','audio.zip')) {
        $pack = [IO.Compression.ZipFile]::OpenRead((Join-Path $root $zip))
        try {
            foreach ($item in $pack.Entries) {
                if ($item.Name -in @('ffmpeg.exe','ffprobe.exe','deno.exe')) {
                    [IO.Compression.ZipFileExtensions]::ExtractToFile($item,(Join-Path $root $item.Name))
                }
            }
        } finally { $pack.Dispose() }
    }
    foreach ($tool in @('yt-dlp.exe','deno.exe','ffmpeg.exe','ffprobe.exe')) {
        Write-Output "OK / $tool $((Get-FileHash -LiteralPath $tool).Hash)"
    }
    .\yt-dlp.exe --ignore-config --no-plugin-dirs --no-remote-components --no-js-runtimes --js-runtimes "deno:$root\deno.exe" --version
    if ($LASTEXITCODE) { throw 'Importer' }
    .\deno.exe --version
    if ($LASTEXITCODE) { throw 'JavaScript runtime' }
    .\ffmpeg.exe -v error -nostdin -f lavfi -i testsrc2=size=480x270:rate=25 -f lavfi -i sine=frequency=440 -t 2 -c:v libx264 -pix_fmt yuv420p -c:a aac source.mp4
    if ($LASTEXITCODE) { throw 'Generate video' }
    .\ffmpeg.exe -v error -nostdin -protocol_whitelist file -f mov -i source.mp4 -map 0:v:0 -map 0:a:0? -map_metadata -1 -c copy -movflags +faststart tv.mp4
    if ($LASTEXITCODE) { throw 'Make TV file' }
    .\ffmpeg.exe -v error -nostdin -protocol_whitelist file -f mov -i source.mp4 -map 0:a:0 -map_metadata -1 -c:a libmp3lame -b:a 160k radio.mp3
    if ($LASTEXITCODE) { throw 'Make radio file' }
    foreach ($test in @('tv.mp4','radio.mp3')) {
        $codec = (.\ffprobe.exe -v error -show_entries stream=codec_name -of csv=p=0 $test) -join ','
        if (($test -eq 'tv.mp4' -and $codec -ne 'h264,aac') -or ($test -eq 'radio.mp3' -and $codec -ne 'mp3')) { throw "Wrong codecs $codec" }
        Write-Output "OK / $test / $codec"
    }
    Test-ReleaseFile 'https://github.com/Ytochka147/VotV-story-co-op-mod/releases/download/v1.4.0/StoryCoop-1.4.0-Win64.zip' '1290eaeb7aa27ba54786ad8b2bb3103edfb60e950b801bc11381c063fef55075' 'release.zip'
    [IO.Compression.ZipFile]::ExtractToDirectory((Join-Path $root 'release.zip'),(Join-Path $root 'package'))
    if ($Candidate) {
        Copy-Item -LiteralPath $Candidate -Destination 'current.zip'
    } else {
        Test-ReleaseFile 'https://github.com/Ytochka147/VotV-story-co-op-mod/releases/download/v1.4.2/StoryCoop-1.4.2-Win64.zip' 'd00b5c3dc2c0e5322f727293e632b25d5a893afb3cd61dabcb535d450f36b37f' 'current.zip'
        Test-ReleaseFile 'https://github.com/Ytochka147/VotV-story-co-op-mod/releases/download/v1.4.2/StoryCoop-Update-1.4.2.exe' 'f756ddcf6e0a75e74dc69a3e1285968b552bc3a262fa9971688101d28b79d5c1' 'update.exe'
        Test-ReleaseFile 'https://github.com/Ytochka147/VotV-story-co-op-mod/releases/download/v1.4.2/ModelCheck.png' 'bd0ec651c94162a51cd568213987d53392a07542db2fa3cac5d1db33044d252d' 'ModelCheck.png'
        Write-Output 'OK / verified public 1.4.2 ZIP, offline updater and reference image'

    }
    .\ffmpeg.exe -v error -nostdin -f lavfi -i testsrc2=size=1920x1080:rate=40 -f lavfi -i sine=frequency=660 -t 1 -c:v mpeg4 -c:a aac source-legacy.mp4
    if ($LASTEXITCODE) { throw 'Generate MPEG-4 Part 2 input' }
    [IO.Compression.ZipFile]::ExtractToDirectory((Join-Path $root 'current.zip'),(Join-Path $root 'current'))
    $compiler = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    & $compiler /nologo /target:exe /platform:x64 /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /out:MediaRelease.exe (Join-Path $PSScriptRoot 'MediaRelease.cs')
    if ($LASTEXITCODE) { throw 'Fixture compile' }
    if ($PortholeTest) {
        & $PortholeTest
    } else {
        .\MediaRelease.exe .\current\StoryCoop.exe .\package\StoryCoop.exe
    }
    if ($LASTEXITCODE) { throw 'Released build media test failed' }
    if (-not (Test-Path -LiteralPath converted.mp4)) { throw 'Missing converted clip' }
    $video = .\ffprobe.exe -v error -select_streams v:0 -show_entries stream=codec_name,width,height,pix_fmt -of csv=p=0 converted.mp4
    $audio = .\ffprobe.exe -v error -select_streams a:0 -show_entries stream=codec_name -of csv=p=0 converted.mp4
    if ($video -ne 'h264,1280,720,yuv420p' -or $audio -ne 'aac') { throw "TV conversion $video and $audio" }
    Write-Output "OK / TV conversion via actual launcher / $video, $audio"
} finally { Pop-Location }
