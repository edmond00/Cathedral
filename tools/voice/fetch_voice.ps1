<#
.SYNOPSIS
    Fetches the minds' speech model into models/voice/, verified file by file.

.DESCRIPTION
    The voice a modus mentis reads its text in is Piper's libritts_r medium voice (904 speakers),
    as sherpa-onnx packs it: the .onnx, its tokens and the espeak-ng data its phonemizer reads.
    Like everything under models/ it is not in git (see models/README.md). Without it the game
    runs as before and the minds stay silent.

    The files are taken one by one from the Hugging Face repository at a pinned commit, never from
    an archive: the upstream archive is a .tar.bz2, and Windows' tar.exe has no bzip2 of its own on
    every version. It then runs an outside bzip2 if one is on PATH (conda puts one there), and
    that pipe hangs. Each file is checked against the listing's size, and the large ones (the
    model among them) against their SHA-256.

    The Linux twin is `bash tools/linux/fetch-assets.sh --voice`, from the same commit.

    Needs network access to huggingface.co (and its file CDN). Uses curl.exe when there is one
    (Windows 10 1803 and later), otherwise Invoke-WebRequest.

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
# makes a large download crawl, and a terminal that does not draw the bar (the conda prompt) shows
# nothing at all. curl.exe is used where there is one; the fallback runs with the bar off.
$ProgressPreference = "SilentlyContinue"
# 5.1 on an older .NET may not offer TLS 1.2 by itself, which Hugging Face requires.
try {
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
} catch { }

$root  = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$dest  = Join-Path $root "models/voice"
$model = Join-Path $dest "en_US-libritts_r-medium.onnx"

$Repo     = "csukuangfj/vits-piper-en_US-libritts_r-medium"
$Revision = "fe872db7e697e9f2a45d09328953f1fd2a9df630"
$OnnxSha  = "acd9425049d887a4d04681010c3b2ed143898b824e5bc1f2ef6ddaee4b11ad0e"
# What the folder holds: these four, and espeak-ng-data/ whole (355 files at this commit).
$Top      = @("en_US-libritts_r-medium.onnx", "en_US-libritts_r-medium.onnx.json", "tokens.txt", "MODEL_CARD")
$Expected = 359

function Sha($path) { (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() }
function UrlOf($path) {
    $segments = $path -split "/" | ForEach-Object { [Uri]::EscapeDataString($_) }
    "https://huggingface.co/$Repo/resolve/$Revision/" + ($segments -join "/")
}

if ((Test-Path $model) -and (Test-Path (Join-Path $dest "tokens.txt")) -and
    (Test-Path (Join-Path $dest "espeak-ng-data")) -and -not $Force) {
    Write-Host "[fetch] models/voice present"
} else {
    # The listing of the pinned commit: what to fetch, and how big each file must be.
    $tree = Invoke-RestMethod -Uri "https://huggingface.co/api/models/$Repo/tree/$($Revision)?recursive=true" -UseBasicParsing
    $files = @($tree | Where-Object { $_.type -eq "file" -and ($Top -contains $_.path -or $_.path -like "espeak-ng-data/*") })
    if ($files.Count -ne $Expected) { throw "the listing of $Repo@$Revision has $($files.Count) files to fetch, expected $Expected" }

    $tmp = Join-Path ([IO.Path]::GetTempPath()) ("cathedral-voice-" + [Guid]::NewGuid().ToString("N"))
    New-Item -ItemType Directory -Path $tmp | Out-Null
    try {
        # "curl" alone is an alias of Invoke-WebRequest in 5.1: ask for the program.
        $curl = Get-Command curl.exe, curl -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
        $parallel = @()
        if ($curl) {
            $v = (& $curl.Source --version | Select-Object -First 1)
            if ($v -match "^curl (\d+)\.(\d+)" -and ([int]$Matches[1] -gt 7 -or [int]$Matches[2] -ge 66)) {
                $parallel = @("--parallel", "--parallel-max", "8")
            }
        }

        # The model first, alone, with a progress bar: it is nearly all of the bytes.
        $big = $files | Where-Object { $_.path -eq $Top[0] }
        $rest = @($files | Where-Object { $_.path -ne $Top[0] })
        Write-Host ("[fetch] the voice model ({0:N0} MB)" -f ($big.size / 1MB))
        $out = Join-Path $tmp $big.path
        if ($curl) {
            & $curl.Source -fL --retry 3 --connect-timeout 30 --progress-bar -o $out (UrlOf $big.path)
            if ($LASTEXITCODE -ne 0) { throw "curl could not download $($big.path) (exit $LASTEXITCODE)" }
        } else {
            Invoke-WebRequest -Uri (UrlOf $big.path) -OutFile $out -UseBasicParsing
        }

        # Then the rest, small: in batches on one curl each, or one request a file.
        $done = 0
        $batch = 50
        for ($i = 0; $i -lt $rest.Count; $i += $batch) {
            $chunk = $rest[$i..([Math]::Min($i + $batch, $rest.Count) - 1)]
            if ($curl) {
                $curlArgs = @("-fsSL", "--retry", "3", "--connect-timeout", "30", "--create-dirs") + $parallel
                foreach ($f in $chunk) { $curlArgs += @("-o", (Join-Path $tmp $f.path), (UrlOf $f.path)) }
                & $curl.Source @curlArgs
                if ($LASTEXITCODE -ne 0) { throw "curl could not download the espeak-ng data (exit $LASTEXITCODE)" }
            } else {
                foreach ($f in $chunk) {
                    $o = Join-Path $tmp $f.path
                    New-Item -ItemType Directory -Force -Path (Split-Path $o -Parent) | Out-Null
                    Invoke-WebRequest -Uri (UrlOf $f.path) -OutFile $o -UseBasicParsing
                }
            }
            $done += $chunk.Count
            Write-Host "[fetch] espeak-ng data and the rest: $done/$($rest.Count)"
        }

        # Every file at the size the listing gives, and the large ones at their SHA-256.
        foreach ($f in $files) {
            $o = Join-Path $tmp $f.path
            if (-not (Test-Path -LiteralPath $o)) { throw "$($f.path) was not downloaded" }
            $len = (Get-Item -LiteralPath $o).Length
            if ($len -ne $f.size) { throw "$($f.path) is $len bytes, expected $($f.size)" }
            if ($f.lfs -and (Sha $o) -ne $f.lfs.oid) { throw "$($f.path) sha256 does not match the listing" }
        }

        New-Item -ItemType Directory -Force -Path $dest | Out-Null
        Copy-Item -Recurse -Force (Join-Path $tmp "*") $dest
    } finally {
        Remove-Item -Recurse -Force $tmp -ErrorAction SilentlyContinue
    }
}

$got = Sha $model
if ($got -ne $OnnxSha) {
    Write-Host "[fetch] WARNING: $model sha256 $got, expected $OnnxSha" -ForegroundColor Yellow
    Write-Host "[fetch] (the sherpa-onnx release tarball's copy, 8cce84ce..., holds the same weights and works too)" -ForegroundColor Yellow
    exit 1
}
Write-Host "[fetch] models/voice/en_US-libritts_r-medium.onnx verified"
