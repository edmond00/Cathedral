<#
.SYNOPSIS
    Fetches the minds' speech model into models/voice/, verified by hash.

.DESCRIPTION
    The voice a modus mentis reads its text in is Piper's libritts_r medium voice (904 speakers),
    as sherpa-onnx packs it: the .onnx, its tokens and the espeak-ng data its phonemizer reads.
    Like everything under models/ it is not in git (see models/README.md). Without it the game
    runs as before and the minds stay silent.

    The Linux twin is `bash tools/linux/fetch-assets.sh --voice`.

    Needs tar.exe, which Windows 10 (1803) and later carry, and network access to github.com.

.PARAMETER Force
    Fetch again even when models/voice/ already holds the model.

.EXAMPLE
    ./tools/voice/fetch_voice.ps1
#>
param(
    [switch]$Force
)

$ErrorActionPreference = "Stop"
# Windows PowerShell 5.1 redraws Invoke-WebRequest's progress bar for every chunk it receives, which
# makes an 82 MB download crawl for many minutes, and a terminal that does not draw the bar (the
# conda prompt) shows nothing at all: it looks frozen. curl.exe is used where there is one (Windows
# 10 1803 and later), with its own progress; the fallback runs with the bar off.
$ProgressPreference = "SilentlyContinue"
# 5.1 on an older .NET may not offer TLS 1.2 by itself, which GitHub requires.
try {
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
} catch { }
$root  = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$dest  = Join-Path $root "models/voice"
$model = Join-Path $dest "en_US-libritts_r-medium.onnx"

$Url    = "https://github.com/k2-fsa/sherpa-onnx/releases/download/tts-models/vits-piper-en_US-libritts_r-medium.tar.bz2"
$TarSha = "10dc268f3e371696d721486123e2705a9fc1faa113491979fde4d88dba1f1b1c"
$OnnxSha = "8cce84cee4060bc3c2194bf95d33253c48dc8ff15e197b3b7a00b334ee0017f4"

function Sha($path) { (Get-FileHash $path -Algorithm SHA256).Hash.ToLowerInvariant() }

if ((Test-Path $model) -and (Test-Path (Join-Path $dest "tokens.txt")) -and
    (Test-Path (Join-Path $dest "espeak-ng-data")) -and -not $Force) {
    Write-Host "[fetch] models/voice present"
} else {
    $tmp = Join-Path ([IO.Path]::GetTempPath()) ("cathedral-voice-" + [Guid]::NewGuid().ToString("N"))
    New-Item -ItemType Directory -Path $tmp | Out-Null
    try {
        $tar = Join-Path $tmp "voice.tar.bz2"
        Write-Host "[fetch] downloading the voice model (82 MB)"
        # "curl" alone is an alias of Invoke-WebRequest in 5.1: ask for the program.
        $curl = Get-Command curl.exe, curl -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($curl) {
            & $curl.Source -fL --retry 3 --connect-timeout 30 --progress-bar -o $tar $Url
            if ($LASTEXITCODE -ne 0) { throw "curl could not download $Url (exit $LASTEXITCODE)" }
        } else {
            Write-Host "[fetch] (no curl.exe: downloading without progress, a minute or two)"
            Invoke-WebRequest -Uri $Url -OutFile $tar -UseBasicParsing
        }
        $got = Sha $tar
        if ($got -ne $TarSha) { throw "voice.tar.bz2 sha256 $got, expected $TarSha" }
        Write-Host "[fetch] unpacking"
        # Windows' own tar.exe, by path: a GNU tar earlier on PATH (conda, Git, MSYS) reads "C:\..."
        # as a remote host and fails.
        $winTar = if ($env:SystemRoot) { Join-Path $env:SystemRoot "System32/tar.exe" } else { $null }
        $tarExe = if ($winTar -and (Test-Path $winTar)) { $winTar } else { "tar" }
        & $tarExe -xjf $tar -C $tmp
        if ($LASTEXITCODE -ne 0) { throw "tar could not unpack $tar (exit $LASTEXITCODE)" }
        New-Item -ItemType Directory -Force -Path $dest | Out-Null
        Copy-Item -Recurse -Force (Join-Path $tmp "vits-piper-en_US-libritts_r-medium/*") $dest
    } finally {
        Remove-Item -Recurse -Force $tmp -ErrorAction SilentlyContinue
    }
}

$got = Sha $model
if ($got -ne $OnnxSha) {
    Write-Host "[fetch] WARNING: $model sha256 $got, expected $OnnxSha" -ForegroundColor Yellow
    exit 1
}
Write-Host "[fetch] models/voice/en_US-libritts_r-medium.onnx verified"
