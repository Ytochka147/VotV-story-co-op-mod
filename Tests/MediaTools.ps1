# Windows CI only. No account, YouTube request, user media or game files.
$ErrorActionPreference = 'Stop'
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
} finally { Pop-Location }
