# Optional in a source checkout. Release builds embed only the generated pattern and tone files in TestCoop.
$ErrorActionPreference = 'Stop'
$root = Join-Path (Split-Path -Parent $PSScriptRoot) 'FixtureMedia'
if (Test-Path -LiteralPath $root) { throw 'Use an empty checkout' }
New-Item -ItemType Directory -Path $root | Out-Null
$zip = Join-Path $root 'audio.zip'
$tool = Join-Path $root 'ffmpeg.exe'
Invoke-WebRequest -UseBasicParsing -Uri 'https://github.com/GyanD/codexffmpeg/releases/download/9.1/ffmpeg-9.1-essentials_build.zip' -OutFile $zip -MaximumRetryCount 2
if ((Get-FileHash -LiteralPath $zip).Hash -ne 'b9bbbb3acece000cbeec994f856649354e52c773807841e78908374b24d658fd') { throw 'Unexpected FFmpeg archive' }
$pack = [IO.Compression.ZipFile]::OpenRead($zip)
try {
    $bin = @($pack.Entries | Where-Object { $_.Name -eq 'ffmpeg.exe' })
    if ($bin.Count -ne 1) { throw 'Invalid archive' }
    [IO.Compression.ZipFileExtensions]::ExtractToFile($bin[0],$tool)
} finally { $pack.Dispose() }
if ((Get-FileHash -LiteralPath $tool).Hash -ne 'ed8f66cb877087a96f5bbb40a2944f0e764f2ad8870d5cb647360d912e62bc07') { throw 'Unexpected FFmpeg executable' }
Push-Location -LiteralPath $root
try {
    foreach ($n in 1,2) {
        $sound = 'sine=frequency=' + (220*$n) + ':sample_rate=44100'
        $filters = if ($n -eq 1) { 'format=yuv420p' } else { 'hflip,negate,format=yuv420p' }
        & $tool -nostdin -loglevel error -f lavfi -i 'testsrc=size=320x180:rate=15' -f lavfi -i $sound -t 90 -vf $filters -af 'volume=0.1' -c:v libx264 -preset fast -crf 26 -pix_fmt yuv420p -g 30 -c:a aac -b:a 64k -movflags +faststart "sc$n.mp4"
        if ($LASTEXITCODE) { throw 'Video test pattern' }
        & $tool -nostdin -loglevel error -f lavfi -i $sound -t 90 -af 'volume=0.1' -c:a libmp3lame -b:a 64k "sc$n.mp3"
        if ($LASTEXITCODE) { throw 'Radio test tone' }
        foreach ($file in @("sc$n.mp4","sc$n.mp3")) {
            & $tool -nostdin -loglevel error -xerror -i $file -f null -
            if ($LASTEXITCODE) { throw "Decode failed for $file" }
            Write-Output "OK / game media $file / $((Get-Item -LiteralPath $file).Length) bytes"
        }
    }
} finally { Pop-Location }
