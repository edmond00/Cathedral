<#
.SYNOPSIS
    Builds a distributable Proscribed Palimpsest package: a folder with ProscribedPalimpsest.exe
    and everything it needs, and a zip of that folder ready to upload to itch.io.

.DESCRIPTION
    Two rules shape what ends up in the package.

    It is SELF-CONTAINED. The .NET runtime ships inside it, so a player needs nothing installed.
    That costs about 220 MB and removes the single most common "it won't start" support request.

    The payload is an ALLOW-LIST, not an exclude-list. Only files named in $Payload below are
    copied, and every one of them must exist or this script fails before writing a zip. The
    opposite arrangement — copy the repository, delete what looks unnecessary — silently ships
    whatever was added since anyone last read the delete list, and silently breaks the moment a
    new runtime asset is added without being un-deleted.

.PARAMETER OutputDir
    Where to build. Default "dist". Wiped at the start of every run.

.PARAMETER NoModel
    Skip the 5 GB model and the 332 MB word vectors. The result cannot run — it is for checking
    the script itself in seconds rather than minutes.

.PARAMETER NoZip
    Leave the staged folder without archiving it. Useful when you want to test the build by
    running it in place.

.PARAMETER SkipManual
    Do not rebuild the PDF manual; ship whatever is already in docs/manual/. Only for a machine
    without Chrome — the shipped manual is then as old as the last successful build.

.PARAMETER Demo
    Build the demo: the same game and the same payload, compiled with DEMO (-p:Demo=true), which
    limits it to Config.Demo.MaxRuns runs (see src/DemoLimit.cs) and adds "(Demo)" to the window
    title. Stages into dist-demo/ProscribedPalimpsest-Demo by default, so packaging the demo never
    wipes the full game's dist/ and the reverse. The executable keeps its name.

.PARAMETER Runtime
    The target. win-x64 (the default) is the Windows package as it has always been. linux-x64
    packages for Linux: the same game self-contained for Linux, models/llama-linux in place of the
    two Windows toolchains, and a .tar.gz
    instead of a zip, written with explicit file modes so the game and llama-server arrive
    executable even when the package is built on Windows (tools/linux/make_tarball.py). Needs a
    Python on PATH.

.PARAMETER ReadyToRun
    Precompile to native code. Roughly 30% larger, noticeably faster to start. Off by default
    because it makes the build slower and is not needed to verify a package is correct.

.EXAMPLE
    ./package.ps1
    ./package.ps1 -NoModel -NoZip      # fast check that staging works
    ./package.ps1 -Demo                # the demo, into dist-demo/
    ./package.ps1 -Runtime linux-x64   # the Linux package, into dist-linux/, plus a .tar.gz
    ./package.ps1 -Runtime linux-x64 -Demo   # the Linux demo, into dist-demo-linux/
#>
param(
    [string]$OutputDir,
    [string]$Configuration = "Release",
    [string]$Runtime       = "win-x64",
    [switch]$NoModel,
    [switch]$NoZip,
    [switch]$ReadyToRun,
    [switch]$SkipManual,
    [switch]$Demo
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot

# The player-facing name. "Cathedral" stays the development name — the repository, the namespaces
# and the Debug binary all keep it — but nothing a player downloads should say it. The csproj
# renames the executable under the same Ship flag; these two must agree.
$ShipName  = "ProscribedPalimpsest"
# Linux executables carry no extension. Everything Linux-specific below hangs off this one test.
$LinuxTarget = $Runtime -like "linux-*"
$ShipExe   = if ($LinuxTarget) { $ShipName } else { "$ShipName.exe" }
$ManualPdf = "$ShipName-Manual.pdf"

# The demo stages under its own output folder and its own folder name. Its own folder because this
# script wipes $OutputDir at the start, and packaging one product must not destroy the other; its
# own name because that folder is what a player unpacks, and "ProscribedPalimpsest-Demo" says which
# one they have. The EXECUTABLE keeps its name — publish.ps1, the smoke test and every support
# instruction say ProscribedPalimpsest.exe.
#
# Linux stages under its own folders too (dist-linux/, dist-demo-linux/), for the same reason: a
# release packages all four products in a row, and each run wipes its own output folder. The folder
# a player unpacks keeps its name on both platforms.
if ([string]::IsNullOrWhiteSpace($OutputDir)) {
    $OutputDir = if ($Demo) { "dist-demo" } else { "dist" }
    if ($LinuxTarget) { $OutputDir += "-linux" }
}
$StageName = if ($Demo) { "$ShipName-Demo" } else { $ShipName }

$stage = Join-Path $root (Join-Path $OutputDir $StageName)

function Step($text) { Write-Host "`n== $text" -ForegroundColor Cyan }
function Note($text) { Write-Host "   $text" -ForegroundColor DarkGray }
function Fail($text) { Write-Host "`nFAILED: $text" -ForegroundColor Red; exit 1 }

# ── What ships beside the executable ─────────────────────────────────────────
#
# Required = the game cannot run without it, so a missing one fails the build.
# Optional = a feature degrades but the game still starts, so a missing one only warns.
#            Only the voice is optional: VoiceModel disables its speech and says so rather
#            than throwing.
$Payload = @(
    # Fonts and terminal art. Resolved RELATIVE TO THE WORKING DIRECTORY (Config.FontPath is
    # "assets/fonts/FreeMono.ttf"), which is the exe's folder for a double-click or a normal
    # shortcut — but not if someone sets "Start in" to somewhere else.
    @{ Path = "assets/art";                       Required = $true  }
    @{ Path = "assets/fonts";                     Required = $true  }

    # The language model. Always this name — see models/README.md.
    @{ Path = "models/model.gguf";                Required = $true;  Big = $true }

    # The llama.cpp toolchains: Windows x64 and ARM64, or the Linux one. Exactly one platform's,
    # since neither can run the other's executables.
    if (-not $LinuxTarget) {
        # The llama.cpp runtime, including any GPU backend under backends/.
        @{ Path = "models/llama";                 Required = $true  }

        # The native ARM64 runtime, for Windows-on-ARM machines (Snapdragon X and successors).
        # LlamaRuntime picks this over models/llama when OSArchitecture is Arm64 and it is present,
        # so shipping it is the whole of ARM64 support — the GAME stays x64 and runs emulated, while
        # the server it starts runs native. That works because the server is a subprocess spoken to
        # over HTTP, so its architecture is independent of the game's.
        #
        # Worth the 22 MB: measured on a Snapdragon X, native reads prompts 5.6x faster than the same
        # build emulated (76.1 vs 13.6 tok/s), and prompt reading is most of this game's LLM wait.
        @{ Path = "models/llama-arm64";           Required = $true  }
    } else {
        # The Linux runtime (see tools/linux/cloud-setup.sh, which fetches and prunes it), including
        # any GPU backend under backends/.
        @{ Path = "models/llama-linux";           Required = $true  }

        # No SoundFont: the music synthesises its own instruments on every platform, and only the
        # legacy engine (--music-engine legacy, a development flag ShipArguments strips) reads
        # assets/audio/soundfont.sf2. Shipping 32+ MB nothing can reach would be dead weight.
    }

    # GloVe vectors. WordEmbedding treats these as mandatory and errors out without them.
    @{ Path = "models/embeddings";                Required = $true;  Big = $true }

    # (models/en_scowl_40.txt is no longer shipped: the sanitizer's layer 2, its only reader, is gone.)

    # The minds' voice (Piper's libritts_r, read by sherpa-onnx; see models/README.md, which
    # also names the licences to weigh). Optional: without it the minds stay silent. Fetch it
    # with tools/voice/fetch_voice.ps1, or tools/linux/fetch-assets.sh --voice.
    @{ Path = "models/voice";                     Required = $false }

    # Player-facing documentation for the one thing a player may want to change.
    @{ Path = "models/README.md";                 Required = $false }

    # The manual, rebuilt from docs/manual/*.md just above. At the root rather than in a docs
    # folder: a player who opens the game's folder should see the game and its rulebook.
    @{ Path = "docs/manual/$ManualPdf";           Required = $true;  Dest = $ManualPdf }

    # Every third-party component's licence and the notices those licences require to travel with
    # the copies (MIT, Apache-2.0, GPL-3.0 among them): a page on itch.io does not go along with a
    # zip that is passed on. Generated by tools/notices/make_notices.py; step 1b below refuses to
    # package while a NuGet package the build restored is missing from it.
    @{ Path = "THIRD-PARTY-NOTICES.txt";          Required = $true }
)

# Deliberately NOT shipped, recorded here so the reasoning survives:
#   data/        design source (skills.csv, items, body_parts.md) — nothing reads it at runtime
#   assets/old/  superseded art, unreferenced. Excluded for free: the payload above names
#                assets/art and assets/fonts individually rather than copying assets/ whole.
#   src/         shaders under src/terminal/Shaders are read from disk IF PRESENT and otherwise
#                fall back to strings embedded in the renderers, so a shipped build uses the
#                embedded copies. Keep the two in sync when editing a shader.
#   cli/ docs/ design/ tools/ logs/ cache/ models_old/ DEPRECATED/   development only
#                docs/ is the player manual (design/ is the drafts and development history);
#                neither is shipped — the manual is published alongside the game, not inside it
#   *.pdb        debug symbols; suppressed at publish rather than deleted afterwards

# ── 0. The manual ────────────────────────────────────────────────────────────
#
# Rebuilt from docs/manual/*.md every time, before anything else. The chapters are the source and
# the PDF is a build artefact, so shipping whatever PDF happened to be lying in the working tree
# would eventually ship a manual describing rules the game no longer has — and nothing about the
# file would say so. A failure here stops the package rather than falling back to the stale copy,
# for the same reason.

if (-not $SkipManual) {
    Step "Building the manual"

    # WHICH python matters, and "python" is not the answer. The interpreter first on PATH depends
    # on the shell: a conda-activated prompt resolves it to the active environment, which is not
    # the one the manual's dependencies were installed into. That produced a build failure whose
    # message named the right fix and the wrong environment to apply it in.
    #
    # pypdf is NOT optional despite what build_manual.py once claimed: the chapters are rendered
    # as separate PDFs and pypdf is what joins them, so without it the script exits.
    #
    # EVERY python on PATH, not just the first. That distinction is the whole point: in a
    # conda-activated prompt the environment's interpreter shadows the one the dependencies were
    # installed into, and both are on PATH. Probing only the first finds the conda one, fails, and
    # reports a missing package that is in fact installed a few entries further down.
    # find_spec rather than a plain import, so a missing package returns None instead of
    # raising: the probe then writes NOTHING to stderr. That matters because redirecting a native
    # command's stderr with 2>$null in Windows PowerShell 5.1 wraps each line in an ErrorRecord,
    # which under ErrorActionPreference=Stop aborts the script — the same trap this file already
    # documents for dotnet publish, walked into a second time.
    #
    # Single quotes INSIDE, double quotes outside. PowerShell strips embedded double quotes when
    # it hands an argument to a native executable, so a probe written with "pypdf" reaches Python
    # as a bare name and fails with NameError rather than reporting whether the module is there.
    $probe = "import importlib.util as u, sys; sys.exit(0 if u.find_spec('pypdf') and u.find_spec('reportlab') else 1)"
    $python = $null
    $tried = @()

    foreach ($src in (Get-Command python, python3 -All -ErrorAction SilentlyContinue |
                      Select-Object -ExpandProperty Source -Unique)) {
        $tried += $src
        & $src -c $probe
        if ($LASTEXITCODE -eq 0) { $python = $src; Note "using $src"; break }
    }

    # The py launcher last: it is absent on plenty of machines, and where it exists it points at
    # a system install that the loop above has usually already tried.
    if (-not $python -and (Get-Command py -ErrorAction SilentlyContinue)) {
        $tried += "py -3"
        & py -3 -c $probe
        if ($LASTEXITCODE -eq 0) { $python = "py"; Note "using py -3" }
    }

    if (-not $python) {
        Fail @"
no Python with the manual's dependencies.

Tried, in PATH order: $($tried -join ', ')

The manual needs pypdf (to join the separately rendered chapters — without it the build exits)
and reportlab (for folios, running heads and contents page numbers), plus Chrome or Edge, which
it finds by itself. Install them into whichever interpreter you run:

    pip install pypdf reportlab

If your prompt shows a conda environment, that is the one pip will install into, and it is the
one this script found first. Or pass -SkipManual to ship the PDF already in docs/manual/, which
will be whatever was built last, however old.
"@
    }

    $script = Join-Path $root "tools/build_manual.py"
    if ($python -eq "py") { & py -3 $script } else { & $python $script }
    if ($LASTEXITCODE -ne 0) {
        Fail "the manual failed to build (returned $LASTEXITCODE). See the output above; -SkipManual ships the existing PDF."
    }
}

# ── 1. Publish ───────────────────────────────────────────────────────────────

Step "Publishing ($Configuration, $Runtime, self-contained)"

if (Test-Path (Join-Path $root $OutputDir)) {
    Note "clearing $OutputDir"
    Remove-Item (Join-Path $root $OutputDir) -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $stage | Out-Null

$publishArgs = @(
    "publish", (Join-Path $root "Cathedral.csproj"),
    "-c", $Configuration,
    "-r", $Runtime,
    "--self-contained", "true",
    "-o", $stage,
    # GUI subsystem: no console window behind the game for a player who double-clicks it.
    # A developer's `dotnet build` / `dotnet run` is unaffected and keeps its console.
    # ConsoleAttach still joins a terminal when the exe is launched from one, so `--cli` works
    # against this package — which is how the build below is verified.
    "-p:Ship=true",
    # No symbols in a player build: ~1 MB of nothing they can use.
    "-p:DebugType=none",
    "-p:DebugSymbols=false",
    # Trimming is NOT enabled and must not be. The audits reflect over Outcome and Verb
    # subclasses to build their catalogues, and Catalyst/MSAGL load types by name; a trimmer
    # removes exactly those and the failure appears at runtime, not at build.
    "-p:PublishTrimmed=false",

    # One executable instead of ~290 loose assemblies. Without this the folder a player opens
    # holds 301 files with the game buried in the middle of them, alphabetically between
    # PresentationFramework.dll and System.Private.CoreLib.dll.
    #
    # Bundling, NOT trimming: every assembly is still present, just inside the exe, so the
    # reflection the audits and Catalyst depend on is untouched. Managed code runs from the
    # bundle without being extracted anywhere, so there is no first-run unpacking cost. The
    # handful of unmanaged libraries that cannot be bundled stay beside it.
    "-p:PublishSingleFile=true",

    # The unmanaged libraries too, so the folder holds the game, assets/ and models/ and nothing
    # else. Without this they sit beside the executable, because the OS loader looks for a native
    # DLL next to the process — they cannot simply be moved to a subdirectory.
    #
    # The trade: these are unpacked to %TEMP%\.net\ the first time the game runs, which costs a
    # moment on that one launch and needs a writable TEMP. If an antivirus ever objects to the
    # self-extraction, dropping this one line puts the DLLs back beside the executable and changes
    # nothing else.
    "-p:IncludeNativeLibrariesForSelfExtract=true",

    # The game is English-only, and satellite resources are 13 folders and 221 files of
    # localised framework strings that nothing will ever read.
    "-p:SatelliteResourceLanguages=en"
)
if ($ReadyToRun) { $publishArgs += "-p:PublishReadyToRun=true" }
# DEMO: the run limit. Nothing else in the build changes; see src/DemoLimit.cs.
if ($Demo) { $publishArgs += "-p:Demo=true"; Note "DEMO build: limited to Config.Demo.MaxRuns runs" }

# Deliberately not redirected with 2>&1. In Windows PowerShell 5.1 that wraps every stderr line
# from a native command in an ErrorRecord and clears $?, which under ErrorActionPreference=Stop
# turns MSBuild's ordinary warning chatter into a failed build. $LASTEXITCODE is the truth.
& dotnet @publishArgs
if ($LASTEXITCODE -ne 0) { Fail "dotnet publish returned $LASTEXITCODE" }

$exe = Join-Path $stage $ShipExe
if (-not (Test-Path $exe)) { Fail "no $ShipExe in the publish output" }

# Two native libraries the SDK copies that this build can never load: a macOS dylib, and the
# 32-bit MIDI native in a process that is x64 by <PlatformTarget>. Small, but the point of the
# single-file bundle is that what remains beside the executable is the short list a player can
# look at and see nothing out of place.
# On Linux every .dll the SDK copies is Windows-only (DryWetMidi's MIDI native in both widths): the
# managed assemblies are inside the bundle, so nothing beside the executable may be a .dll at all.
$junkPatterns = if ($LinuxTarget) { @("*.dylib", "*.dll") } else { @("*.dylib", "*Native32.dll") }
foreach ($junk in $junkPatterns) {
    Get-ChildItem $stage -File -Filter $junk -ErrorAction SilentlyContinue | ForEach-Object {
        Note ("removed {0} (cannot load on {1})" -f $_.Name, $Runtime)
        Remove-Item $_.FullName -Force
    }
}
Note ("runtime: {0:N0} files, {1:N1} MB" -f `
    (Get-ChildItem $stage -Recurse -File).Count,
    ((Get-ChildItem $stage -Recurse -File | Measure-Object Length -Sum).Sum / 1MB))

# ── 1b. The notices cover what was published ─────────────────────────────────
#
# The publish just restored obj/project.assets.json for this runtime, so it names every NuGet
# package in the build, transitive ones included. Each that puts code in the output must be listed
# in THIRD-PARTY-NOTICES.txt as "<id> <version>": a package added or moved to another version
# otherwise ships without the licence text its licence asks for, and nothing else would notice.
# The same rule as tools/notices/make_notices.py --check, here so packaging needs no Python.

Step "Checking the third-party notices"

$noticesPath = Join-Path $root "THIRD-PARTY-NOTICES.txt"
if (-not (Test-Path $noticesPath)) { Fail "THIRD-PARTY-NOTICES.txt is missing: python tools/notices/make_notices.py" }
$notices = Get-Content $noticesPath -Raw
$assets = Get-Content (Join-Path $root "obj/project.assets.json") -Raw | ConvertFrom-Json
$csproj = Get-Content (Join-Path $root "Cathedral.csproj") -Raw
$excluded = [regex]::Matches($csproj, 'Include="([^"]+)"[^>]*ExcludeAssets="all"') | ForEach-Object { $_.Groups[1].Value }
$notShipped = @("MessagePackAnalyzer", "NuGet.CommandLine", "vswhere")   # analyzers and build tools
$uncovered = @{}
foreach ($target in $assets.targets.PSObject.Properties) {
    foreach ($lib in $target.Value.PSObject.Properties) {
        if ($lib.Value.type -ne "package") { continue }
        $id, $version = $lib.Name -split "/"
        if ($excluded -contains $id -or $notShipped -contains $id) { continue }
        # Not $runtime: PowerShell names are case-insensitive, and that is this script's -Runtime.
        $managed = @(); if ($lib.Value.runtime) { $managed = @($lib.Value.runtime.PSObject.Properties.Name | Where-Object { $_ -notlike "*_._" }) }
        $natives = @(); if ($lib.Value.runtimeTargets) { $natives = @($lib.Value.runtimeTargets.PSObject.Properties.Name) }
        if ($lib.Value.native) { $natives += @($lib.Value.native.PSObject.Properties.Name) }
        if (($managed.Count + $natives.Count) -eq 0) { continue }
        if (-not $notices.Contains("$id $version")) { $uncovered["$id $version"] = $true }
    }
}
if ($uncovered.Count -gt 0) {
    Fail ("THIRD-PARTY-NOTICES.txt does not list:`n     " + (($uncovered.Keys | Sort-Object) -join "`n     ") +
          "`n   Run python tools/notices/make_notices.py (after a restore for this runtime) and commit the result.")
}
Note "every shipped NuGet package is listed"

# ── 2. Stage the payload ─────────────────────────────────────────────────────

Step "Copying runtime files"

foreach ($item in $Payload) {
    $src = Join-Path $root $item.Path

    if ($NoModel -and $item.Big) {
        Note ("skipped (-NoModel): {0}" -f $item.Path)
        continue
    }

    if (-not (Test-Path $src)) {
        if ($item.Required) { Fail ("required payload missing: {0}" -f $item.Path) }
        Write-Host ("   WARNING: optional payload missing: {0}" -f $item.Path) -ForegroundColor Yellow
        continue
    }

    # Dest lets a payload entry land somewhere other than its source path — the manual is
    # built under docs/manual/ but ships at the root where a player will see it.
    $relative = if ($item.ContainsKey("Dest")) { $item.Dest } else { $item.Path }
    $dest = Join-Path $stage $relative
    $destParent = Split-Path $dest -Parent
    if (-not (Test-Path $destParent)) { New-Item -ItemType Directory -Force -Path $destParent | Out-Null }

    if (Test-Path $src -PathType Container) {
        Copy-Item $src $dest -Recurse -Force
    } else {
        Copy-Item $src $dest -Force
    }

    $shown = $relative
    $bytes = if (Test-Path $dest -PathType Container) {
        (Get-ChildItem $dest -Recurse -File | Measure-Object Length -Sum).Sum
    } else {
        (Get-Item $dest).Length
    }
    Note ("{0,-28} {1,8:N1} MB" -f $shown, ($bytes / 1MB))
}

# ── 3. Verify before archiving ───────────────────────────────────────────────
#
# A package that is missing one file is worse than a build that failed, because it fails on the
# player's machine instead of here. These are the paths the game resolves at startup.

Step "Verifying"

$mustExist = if ($LinuxTarget) {
    @($ShipExe, $ManualPdf, "THIRD-PARTY-NOTICES.txt", "assets/fonts/FreeMono.ttf", "models/llama-linux/llama-server",
      "models/llama-linux/llama-bench", "models/llama-linux/BUILD.txt")
} else {
    @($ShipExe, $ManualPdf, "THIRD-PARTY-NOTICES.txt", "assets/fonts/FreeMono.ttf", "models/llama/llama-server.exe",
      "models/llama-arm64/llama-server.exe")
}
if (-not $NoModel) { $mustExist += @("models/model.gguf", "models/embeddings/glove.6B.100d.txt") }

$missing = $mustExist | Where-Object { -not (Test-Path (Join-Path $stage $_)) }
if ($missing) { Fail ("staged package is missing:`n     " + ($missing -join "`n     ")) }
Note ("checked {0} required paths, all present" -f $mustExist.Count)

# The CPU backends are not interchangeable — one per microarchitecture, chosen at runtime by
# host ISA. Shipping a subset silently gives some players a slower path or none at all.
#
# x64 ONLY. The ARM64 toolchain ships a single ggml-cpu.dll because ARM64 has no equivalent
# microarchitecture fan-out, so applying this count to it would fail a correct package.
if ($LinuxTarget) {
    # The same fan-out as on Windows: one CPU backend per microarchitecture, chosen at runtime.
    $cpuBackends = (Get-ChildItem (Join-Path $stage "models/llama-linux") -Filter "libggml-cpu-*.so").Count
    if ($cpuBackends -lt 10) { Fail "only $cpuBackends libggml-cpu-*.so present; expected the full set" }
    Note "$cpuBackends CPU backends (linux x64)"

    $gpuBackends = Get-ChildItem (Join-Path $stage "models/llama-linux/backends") -Directory -ErrorAction SilentlyContinue |
                   Where-Object { (Get-ChildItem $_.FullName -Filter "libggml-*.so").Count -gt 0 }
    if ($gpuBackends) {
        Note ("GPU backends: " + (($gpuBackends | ForEach-Object { $_.Name }) -join ", "))
    } else {
        Write-Host "   NOTE: no GPU backend bundled — every player runs on CPU." -ForegroundColor Yellow
        Write-Host "         tools/linux/cloud-setup.sh --vulkan fetches the Vulkan one." -ForegroundColor Yellow
    }
} else {
$cpuBackends = (Get-ChildItem (Join-Path $stage "models/llama") -Filter "ggml-cpu-*.dll").Count
if ($cpuBackends -lt 10) { Fail "only $cpuBackends ggml-cpu-*.dll present; expected the full set" }
Note "$cpuBackends CPU backends (x64)"

# The ARM64 toolchain is what a Windows-on-ARM machine actually runs; without it those players
# fall back to the emulated x64 build at roughly a fifth of the prompt-processing speed. Verified
# by architecture rather than by file count, because shipping the x64 binaries under an arm64
# folder name would satisfy every other check here and be wrong on exactly the machines it exists
# for. 0xAA64 is IMAGE_FILE_MACHINE_ARM64 in the PE header.
$armServer = Join-Path $stage "models/llama-arm64/llama-server.exe"
$fs = [IO.File]::OpenRead($armServer)
try {
    $br = New-Object IO.BinaryReader($fs)
    $fs.Position = 0x3C
    $fs.Position = $br.ReadInt32() + 4
    $machine = $br.ReadUInt16()
} finally { $fs.Close() }
if ($machine -ne 0xAA64) { Fail ("models/llama-arm64/llama-server.exe is not ARM64 (machine 0x{0:X})" -f $machine) }
Note "ARM64 toolchain present and native"

$gpuBackends = Get-ChildItem (Join-Path $stage "models/llama/backends") -Directory -ErrorAction SilentlyContinue |
               Where-Object { (Get-ChildItem $_.FullName -Filter "ggml-*.dll").Count -gt 0 }
if ($gpuBackends) {
    Note ("GPU backends: " + (($gpuBackends | ForEach-Object { $_.Name }) -join ", "))
} else {
    Write-Host "   NOTE: no GPU backend bundled — every player runs on CPU." -ForegroundColor Yellow
    Write-Host "         See models/llama/backends/README.md." -ForegroundColor Yellow
}
}

$staged = (Get-ChildItem $stage -Recurse -File | Measure-Object Length -Sum).Sum
Note ("package: {0:N1} GB across {1:N0} files" -f ($staged / 1GB), (Get-ChildItem $stage -Recurse -File).Count)

# ── 4. Archive ───────────────────────────────────────────────────────────────

if ($NoZip) {
    Step "Done (no zip requested)"
    Write-Host "   $stage"
    exit 0
}

Step "Archiving"

$stamp = Get-Date -Format "yyyyMMdd"

if ($LinuxTarget) {
    # A tar.gz written by Python with the modes set by name (tools/linux/make_tarball.py): built on
    # Windows, nothing on disk carries an executable bit, so a zip would unpack on Linux with a game
    # that will not start. tarfile is in Python's standard library, so any interpreter will do.
    $python = $null
    foreach ($src in (Get-Command python3, python -All -ErrorAction SilentlyContinue |
                      Select-Object -ExpandProperty Source -Unique)) {
        & $src -c "import tarfile"
        if ($LASTEXITCODE -eq 0) { $python = $src; break }
    }
    if (-not $python) { Fail "no Python on PATH to write the .tar.gz with (tools/linux/make_tarball.py)" }

    $tarball = Join-Path $root (Join-Path $OutputDir "$StageName-linux64-$stamp.tar.gz")
    & $python (Join-Path $root "tools/linux/make_tarball.py") $stage $tarball $ShipExe
    if ($LASTEXITCODE -ne 0) { Fail "make_tarball.py returned $LASTEXITCODE" }

    $tarBytes = (Get-Item $tarball).Length
    Note ("{0}  ({1:N2} GB)" -f (Split-Path $tarball -Leaf), ($tarBytes / 1GB))
    Step "Done"
    Write-Host "   $tarball"
    exit 0
}

$zip = Join-Path $root (Join-Path $OutputDir "$StageName-win64-$stamp.zip")

# ZipFile, not Compress-Archive: the cmdlet in Windows PowerShell 5.1 fails on inputs above 2 GB,
# and this package is larger than that before the model is even counted.
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory(
    $stage, $zip, [System.IO.Compression.CompressionLevel]::Optimal, $true)

$zipBytes = (Get-Item $zip).Length
Note ("{0}  ({1:N2} GB)" -f (Split-Path $zip -Leaf), ($zipBytes / 1GB))

Step "Done"
Write-Host "   $zip"
if ($zipBytes -gt 1GB) {
    Write-Host "`n   Over 1 GB: itch.io's browser uploader will refuse this." -ForegroundColor Yellow
    Write-Host "   Use butler:  butler push `"$zip`" user/cathedral:windows" -ForegroundColor Yellow
}
