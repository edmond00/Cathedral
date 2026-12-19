#!/usr/bin/env python3
"""Writes THIRD-PARTY-NOTICES.txt: every third-party component a packaged build ships, its licence,
and the licence texts and notices those licences require to travel with the copies.

    python tools/notices/make_notices.py            # restore win-x64 and linux-x64, rewrite the file
    python tools/notices/make_notices.py --check    # exit 1 if a package of the LAST restore is not
                                                    # covered (package.ps1 runs the same check)

Run it after a dependency changes: a NuGet package added, removed or moved to another version, a
llama.cpp upgrade, a model or voice swap, a new font. package.ps1 refuses to package while a
NuGet package the build restores is missing from the file (it reads obj/project.assets.json, as
--check does), so a new package cannot ship without its notice.

Two sources, on purpose:

  * NuGet packages are ENUMERATED from obj/project.assets.json after a restore for each shipped
    runtime (win-x64 and linux-x64, which differ: Windows adds the WinForms graph viewer), so a
    transitive dependency nobody chose by hand is listed too. Each must match one GROUP below,
    or the script fails naming it: a new package needs a decision about where its licence text
    comes from, not a silent omission.
  * Everything else (the .NET runtime, llama.cpp, the model, the voice, the vectors, the fonts)
    is declared in COMPONENTS, because nothing machine-readable says it ships.

Licence texts come from the package's own file in the NuGet cache where it carries one, and
otherwise from URLs pinned to the shipped version where upstream tags one (fetched once, cached
under the system temp folder). Nothing here decides whether a licence is acceptable: that is in
the conversation recorded in models/README.md ("Licences to weigh before shipping it").
"""

import argparse
import glob
import hashlib
import json
import os
import re
import sys
import tempfile
import textwrap
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "THIRD-PARTY-NOTICES.txt"
ASSETS = ROOT / "obj" / "project.assets.json"
CSPROJ = ROOT / "Cathedral.csproj"
NUGET = Path(os.environ.get("NUGET_PACKAGES", Path.home() / ".nuget" / "packages"))
CACHE = Path(tempfile.gettempdir()) / "cathedral-notices-cache"

GH = "https://raw.githubusercontent.com"

# ── Shared licence texts, printed once in the appendix and referred to by name ──────────────────
TEXTS = {
    "Apache-2.0": f"{GH}/k2-fsa/sherpa-onnx/v1.13.8/LICENSE",
    "GPL-3.0": f"{GH}/csukuangfj/espeak-ng/ed530aa113046142eb5115cf2fc9157854d0ffe1/COPYING",
    "MPL-2.0": "https://gitlab.com/libeigen/eigen/-/raw/5.0.1/COPYING.MPL2",
    "BSD-3-Clause": f"{GH}/mborgerding/kissfft/master/LICENSES/BSD-3-Clause",
    "Apache-2.0 WITH LLVM-exception": f"{GH}/llvm/llvm-project/llvmorg-22.1.8/openmp/LICENSE.TXT",
}

# ── Third-party notices of bundled runtimes, reproduced whole at the end ───────────────────────
NOTICE_FILES = {
    ".NET 8 runtime": f"{GH}/dotnet/runtime/v8.0.0/THIRD-PARTY-NOTICES.TXT",
    "Windows Forms for .NET 8 (Windows only)": f"{GH}/dotnet/winforms/v8.0.0/THIRD-PARTY-NOTICES.TXT",
    ".NET 9 libraries (System.Text.Json and others)": f"{GH}/dotnet/runtime/v9.0.9/THIRD-PARTY-NOTICES.TXT",
    "ML.NET 4.0.2": f"{GH}/dotnet/machinelearning/v4.0.2/THIRD-PARTY-NOTICES.TXT",
    "ONNX Runtime 1.28.2": f"{GH}/microsoft/onnxruntime/v1.28.2/ThirdPartyNotices.txt",
}

LLAMA = f"{GH}/ggml-org/llama.cpp/b13494"

# ── Components that are not NuGet packages ──────────────────────────────────────────────────────
# text: a URL (fetched and printed in full), a key of TEXTS (printed once in the appendix), or
# literal text (no scheme). Several texts are allowed.
COMPONENTS = [
    dict(
        name=".NET 8 runtime, and Windows Forms on Windows",
        where="inside ProscribedPalimpsest(.exe) (the package is self-contained)",
        license="MIT",
        note="Copyright (c) .NET Foundation and Contributors. Their own third-party notices are "
             "reproduced in Part 3.",
        texts=[f"{GH}/dotnet/runtime/v8.0.0/LICENSE.TXT"],
    ),
    dict(
        name="llama.cpp b13494 (llama-server, llama-bench and the ggml libraries)",
        where="models/llama/, models/llama-arm64/ (Windows), models/llama-linux/ (Linux)",
        license="MIT",
        source="https://github.com/ggml-org/llama.cpp/tree/b13494",
        texts=[f"{LLAMA}/LICENSE"],
    ),
    dict(
        name="Libraries compiled into llama.cpp",
        where="the same folders",
        license="various (below)",
        note="cpp-httplib (MIT), nlohmann/json (MIT), Wuffs (MIT or Apache-2.0), xxHash "
             "(BSD-2-Clause), rotate-bits (MIT), miniaudio (public domain or MIT-0), "
             "subprocess.h (Unlicense, public domain), the SHA-1 and SHA-256 code (public domain). "
             "llama-server also embeds the web interface built from llama.cpp's ui/ directory, "
             "whose licences are in that directory at the tag above; the game never serves it. "
             "The Vulkan backend's shaders are compiled with shaderc (licence below).",
        texts=[f"{LLAMA}/vendor/cpp-httplib/LICENSE",
               f"{LLAMA}/licenses/LICENSE-jsonhpp",
               f"{LLAMA}/vendor/wuffs/LICENSE",
               f"{LLAMA}/vendor/hash/xxhash/LICENSE",
               f"{LLAMA}/vendor/hash/rotate-bits/LICENSE.md",
               f"{LLAMA}/licenses/LICENSE-shaderc"],
    ),
    dict(
        name="LLVM OpenMP runtime (libomp.dll)",
        where="models/llama/, models/llama-arm64/ (Windows only), with its licence beside it",
        license="Apache-2.0 WITH LLVM-exception",
        texts=["Apache-2.0 WITH LLVM-exception"],
    ),
    dict(
        name="Gemma 4 E4B (instruction-tuned), Q4_K_M quantization",
        where="models/model.gguf",
        license="Apache-2.0",
        note="Gemma 4 is a model by Google DeepMind, released under the Apache License 2.0 "
             "(https://ai.google.dev/gemma/docs/gemma_4_license). The GGUF quantization is "
             "Unsloth's (https://huggingface.co/unsloth/gemma-4-E4B-it-GGUF). Not modified.",
        texts=["Apache-2.0"],
    ),
    dict(
        name="GloVe word vectors, 6B tokens, 100 dimensions",
        where="models/embeddings/",
        license="ODC Public Domain Dedication and License (PDDL) 1.0",
        note="Jeffrey Pennington, Richard Socher and Christopher D. Manning. 2014. GloVe: Global "
             "Vectors for Word Representation. https://nlp.stanford.edu/projects/glove/ - made "
             "available under the PDDL (https://opendatacommons.org/licenses/pddl/1-0/), which "
             "requires no notice; credited here as a courtesy.",
    ),
    dict(
        name="Piper voice en_US-libritts_r-medium",
        where="models/voice/ (the .onnx model, tokens.txt, the .onnx.json config, MODEL_CARD)",
        license="MIT (Piper voices) / CC BY 4.0 (training data)",
        note="A voice of Piper, by Michael Hansen (https://github.com/rhasspy/piper, "
             "https://huggingface.co/rhasspy/piper-voices, published under the MIT licence), as "
             "exported for sherpa-onnx (https://huggingface.co/csukuangfj/vits-piper-en_US-libritts_r-medium). "
             "Its model card states it was trained on LibriTTS-R and fine-tuned from Piper's "
             "en_US lessac medium voice, whose training data is the Lessac Technologies data "
             "of the Blizzard Challenge 2013.\n\n"
             "LibriTTS-R: Yuma Koizumi, Heiga Zen, Shigeki Karita, Yifan Ding, Kohei Yatabe, "
             "Nobuyuki Morioka, Michiel Bacchiani, Yu Zhang, Wei Han and Ankur Bapna, "
             "\"LibriTTS-R: A Restored Multi-Speaker Text-to-Speech Corpus\", 2023. "
             "https://www.openslr.org/141/ - licensed under the Creative Commons Attribution 4.0 "
             "International licence, https://creativecommons.org/licenses/by/4.0/\n\n"
             "Changes: the game writes voices of its own design into the model's table of "
             "speakers, in a copy it makes at run time; the shipped file is unmodified.",
        texts=[f"{GH}/csukuangfj/piper-phonemize/f3ff95afc03640bc1399e113e83361192a2fafb4/LICENSE.md"],
    ),
    dict(
        name="eSpeak NG data",
        where="models/voice/espeak-ng-data/",
        license="GPL-3.0-or-later",
        note="Part of eSpeak NG (https://github.com/espeak-ng/espeak-ng), in the revision "
             "sherpa-onnx builds against. Source: "
             "https://github.com/csukuangfj/espeak-ng/tree/ed530aa113046142eb5115cf2fc9157854d0ffe1",
        texts=["GPL-3.0"],
    ),
    dict(
        name="GNU FreeFont - FreeMono",
        where="assets/fonts/FreeMono.ttf",
        license="GPL-3.0-or-later, with the font exception",
        note="Copyleft 2002, 2003, 2005, 2008, 2009, 2010 Free Software Foundation. "
             "https://www.gnu.org/software/freefont/ - source (the .sfd files): "
             "https://ftp.gnu.org/gnu/freefont/\n\n"
             "As a special exception, if you create a document which uses this font, and embed "
             "this font or unaltered portions of this font into the document, this font does not "
             "by itself cause the resulting document to be covered by the GNU General Public "
             "License. This exception does not however invalidate any other reasons why the "
             "document might be covered by the GNU General Public License. If you modify this "
             "font, you may extend this exception to your version of the font, but you are not "
             "obligated to do so. If you do not wish to do so, delete this exception statement "
             "from your version.",
        texts=["GPL-3.0"],
    ),
    dict(
        name="DejaVu Sans Mono 2.34",
        where="assets/fonts/DejaVuSansMono.ttf",
        license="Bitstream Vera Fonts licence; DejaVu changes in the public domain",
        texts=[f"{GH}/dejavu-fonts/dejavu-fonts/master/LICENSE"],
    ),
]

# What sherpa-onnx's native library carries inside it, read off the 1.13.8 binary and the
# cmake/*.cmake of its source at that tag.
SHERPA_BUNDLED = dict(
    note="sherpa-onnx-c-api is one native library that has these compiled into it:\n"
         "  eSpeak NG (GPL-3.0-or-later; its getopt is BSD-2-Clause), as forked for Piper:\n"
         "      https://github.com/csukuangfj/espeak-ng/tree/ed530aa113046142eb5115cf2fc9157854d0ffe1\n"
         "  piper-phonemize (MIT), Michael Hansen\n"
         "  kaldi-native-fbank 1.22.3 (Apache-2.0), with KISS FFT (BSD-3-Clause, Mark Borgerding)\n"
         "  kaldi-decoder 0.3.0 and kaldifst (Apache-2.0)\n"
         "  OpenFst 1.8.5 (Apache-2.0)\n"
         "  simple-sentencepiece 0.7 (Apache-2.0)\n"
         "  Eigen 5.0.1 (MPL-2.0; source: https://gitlab.com/libeigen/eigen/-/tree/5.0.1)\n"
         "  hclust-cpp / fastcluster (BSD-2-Clause)\n"
         "  nlohmann/json 3.12.0 (MIT), cppjieba (MIT)\n"
         "and loads ONNX Runtime 1.28.2 (MIT, Microsoft), shipped beside it, whose own\n"
         "third-party notices are reproduced in Part 3.\n"
         "The source of sherpa-onnx 1.13.8: https://github.com/k2-fsa/sherpa-onnx/tree/v1.13.8",
    texts=["Apache-2.0", "GPL-3.0", "MPL-2.0", "BSD-3-Clause",
           f"{GH}/csukuangfj/espeak-ng/ed530aa113046142eb5115cf2fc9157854d0ffe1/COPYING.BSD2",
           f"{GH}/csukuangfj/piper-phonemize/f3ff95afc03640bc1399e113e83361192a2fafb4/LICENSE.md",
           f"{GH}/mborgerding/kissfft/master/COPYING",
           f"{GH}/csukuangfj/hclust-cpp/2026-02-25/LICENSE",
           f"{GH}/yanyiwu/cppjieba/master/LICENSE",
           f"{GH}/microsoft/onnxruntime/v1.28.2/LICENSE"],
)

# ── NuGet groups. Every runtime package must match exactly one. ─────────────────────────────────
# text: "pkg" reads the package's own licence file from the NuGet cache; otherwise as above.
GROUPS = [
    dict(match=r"^org\.k2fsa\.sherpa\.onnx", name="sherpa-onnx 1.13.8 (the voice's runtime)",
         license="Apache-2.0", extra=SHERPA_BUNDLED,
         note="Copyright 2019-2023 Xiaomi Corporation and the Next-gen Kaldi development team."),
    dict(match=r"^SixLabors\.", name="Six Labors ImageSharp, ImageSharp.Drawing and Fonts",
         license="Six Labors Split License 1.0 (Apache-2.0 for this use)", texts=["pkg", "Apache-2.0"]),
    dict(match=r"^OpenTK\.redist\.glfw$", name="GLFW 3.4 (OpenTK.redist.glfw)", license="Zlib",
         texts=["pkg"]),
    dict(match=r"^OpenTK(\.|$)", name="OpenTK 4.9.4", license="MIT",
         texts=[f"{GH}/opentk/opentk/master/LICENSE.md"]),
    dict(match=r"^Microsoft\.Extensions\.(Caching|Options|Primitives)",
         name="ASP.NET Core extensions 2.2", license="Apache-2.0",
         texts=[f"{GH}/aspnet/AspNetCore/2.0.0/LICENSE.txt", "Apache-2.0"]),
    dict(match=r"^Microsoft\.ML", name="ML.NET 4.0.2", license="MIT",
         note="Its third-party notices are reproduced in Part 3.",
         texts=[f"{GH}/dotnet/machinelearning/v4.0.2/LICENSE"]),
    dict(match=r"^Microsoft\.Recognizers\.", name="Microsoft Recognizers Text", license="MIT",
         texts=[f"{GH}/microsoft/Recognizers-Text/master/LICENSE"]),
    dict(match=r"^Microsoft\.Msagl", name="Microsoft Automatic Graph Layout (MSAGL)", license="MIT",
         texts=[f"{GH}/microsoft/automatic-graph-layout/master/LICENSE"]),
    dict(match=r"^(System\.|Microsoft\.Extensions\.|Microsoft\.NET\.StringTools)",
         name=".NET libraries (Microsoft)", license="MIT",
         note="Their third-party notices are reproduced in Part 3.",
         texts=[f"{GH}/dotnet/runtime/v9.0.9/LICENSE.TXT"]),
    dict(match=r"^(Catalyst|Mosaik\.Core)", name="Catalyst and Mosaik.Core (Curiosity GmbH)",
         license="MIT", texts=[f"{GH}/curiosity-ai/catalyst/master/LICENSE"],
         note="Catalyst.Models.English also carries: Copyright (c) 2019, HoldOffHunger."),
    dict(match=r"^HtmlAgilityPack$", name="Html Agility Pack", license="MIT",
         texts=[f"{GH}/zzzprojects/html-agility-pack/master/LICENSE"]),
    dict(match=r"^MessagePack", name="MessagePack for C#", license="MIT",
         texts=[f"{GH}/MessagePack-CSharp/MessagePack-CSharp/master/LICENSE"]),
    dict(match=r"^Melanchall\.DryWetMidi$", name="DryWetMIDI", license="MIT",
         texts=[f"{GH}/melanchall/drywetmidi/develop/LICENSE"]),
    dict(match=r"^MeltySynth$", name="MeltySynth", license="MIT", texts=["pkg"]),
    dict(match=r"^Newtonsoft\.Json$", name="Json.NET", license="MIT", texts=["pkg"]),
    dict(match=r"^Nito\.", name="Nito.AsyncEx and its companions (Stephen Cleary)", license="MIT",
         texts=[f"{GH}/StephenCleary/AsyncEx/master/LICENSE"]),
]

# Packages that restore but put nothing in the build output (analyzers, build tools).
NOT_SHIPPED = {"MessagePackAnalyzer", "NuGet.CommandLine", "vswhere"}


def fetch(url):
    CACHE.mkdir(parents=True, exist_ok=True)
    f = CACHE / hashlib.sha256(url.encode()).hexdigest()[:20]
    if not f.exists():
        req = urllib.request.Request(url, headers={"User-Agent": "notices-generator"})
        with urllib.request.urlopen(req, timeout=60) as r:
            f.write_bytes(r.read())
    return f.read_text(encoding="utf-8-sig", errors="replace").replace("\r\n", "\n").strip()


def shipped_packages():
    """(id, version) of every NuGet package with runtime assets, minus what the csproj excludes."""
    if not ASSETS.exists():
        sys.exit(f"{ASSETS} not found: run `dotnet restore` (or build) first")
    data = json.loads(ASSETS.read_text(encoding="utf-8"))
    excluded = set(re.findall(r'Include="([^"]+)"[^>]*ExcludeAssets="all"', CSPROJ.read_text()))
    found = {}
    for target in data["targets"].values():
        for key, info in target.items():
            if info.get("type") != "package":
                continue
            pid, ver = key.split("/")
            if pid in excluded or pid in NOT_SHIPPED:
                continue
            runtime = [k for k in info.get("runtime", {}) if not k.endswith("_._")]
            native = info.get("runtimeTargets", {}) or info.get("native", {})
            if runtime or native:
                found[pid] = ver
    return sorted(found.items(), key=lambda p: p[0].lower())


SHIPPED_RUNTIMES = ["win-x64", "linux-x64"]


def restored_packages():
    """The union of shipped_packages() over a restore for every runtime package.ps1 builds.
    Restoring rewrites obj/project.assets.json; the next build restores it again as it needs."""
    import subprocess
    found = {}
    for rid in SHIPPED_RUNTIMES:
        r = subprocess.run(["dotnet", "restore", str(CSPROJ), "-r", rid, f"-p:RuntimeIdentifier={rid}", "-p:Ship=true"],
                           capture_output=True, text=True)
        if r.returncode != 0:
            sys.exit(f"dotnet restore -r {rid} failed:\n{r.stdout[-2000:]}{r.stderr[-2000:]}")
        for pid, ver in shipped_packages():
            if found.get(pid, ver) != ver:
                sys.exit(f"{pid} restores as {found[pid]} on one runtime and {ver} on another")
            found[pid] = ver
    return sorted(found.items(), key=lambda p: p[0].lower())


def group_of(pid):
    hits = [g for g in GROUPS if re.search(g["match"], pid)]
    return hits[0] if hits else None


def package_licence_file(pid, ver):
    d = NUGET / pid.lower() / ver
    for pat in ("LICENSE*", "License*", "license*", "COPYING*"):
        for f in sorted(glob.glob(str(d / pat))):
            if Path(f).is_file():
                return Path(f).read_text(encoding="utf-8-sig", errors="replace").replace("\r\n", "\n").strip()
    sys.exit(f"{pid} {ver}: no licence file in {d}")


def wrap(text, width=100):
    out = []
    for para in text.split("\n"):
        if len(para) > width and not para.startswith("  "):
            para = textwrap.fill(para, width, break_on_hyphens=False, break_long_words=False)
        out.append(para)
    return "\n".join(out)


def rule(char="="):
    return char * 100


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--check", action="store_true", help="only check coverage of the shipped packages")
    args = ap.parse_args()

    packages = shipped_packages() if args.check else restored_packages()
    unmatched = [p for p, _ in packages if not group_of(p)]
    if unmatched:
        sys.exit("No licence group for: " + ", ".join(unmatched) +
                 "\nAdd a GROUP to tools/notices/make_notices.py (where its licence text comes from).")

    if args.check:
        text = OUT.read_text(encoding="utf-8") if OUT.exists() else ""
        missing = [f"{p} {v}" for p, v in packages if f"{p} {v}" not in text]
        if missing:
            print("THIRD-PARTY-NOTICES.txt does not list:\n  " + "\n  ".join(missing))
            print("Run: python tools/notices/make_notices.py")
            sys.exit(1)
        print(f"THIRD-PARTY-NOTICES.txt covers all {len(packages)} shipped packages")
        return

    used_texts = []

    def render_texts(items, pkg=None):
        parts, refs = [], []
        for t in items:
            if t == "pkg":
                parts.append(package_licence_file(*pkg))
            elif t in TEXTS:
                if t not in used_texts:
                    used_texts.append(t)
                refs.append(t)
            elif re.match(r"^https?://", t):
                parts.append(fetch(t))
            else:
                parts.append(t)
        if refs:
            names = refs[0] if len(refs) == 1 else ", ".join(refs[:-1]) + " and " + refs[-1]
            noun = "text is" if len(refs) == 1 else "texts are"
            parts.insert(0, f"[The {names} licence {noun} reproduced in Part 2.]")
        return ("\n\n" + rule("-") + "\n\n").join(parts)

    out = []
    out.append(rule())
    out.append("PROSCRIBED PALIMPSEST - THIRD-PARTY NOTICES")
    out.append(rule())
    out.append(wrap(
        "Proscribed Palimpsest includes software, a language model, a voice model, word vectors and "
        "fonts made by others. Each is listed below with its licence and the notices that licence "
        "asks to be distributed with it. Part 1 lists the components, Part 2 reproduces the long "
        "licence texts several of them share, and Part 3 reproduces the third-party notices of the "
        "runtimes the game bundles.\n\n"
        "Where a licence requires the source code to be available (the GNU GPL for eSpeak NG and "
        "GNU FreeFont, the MPL for Eigen), the place to get the exact source is given with the "
        "component."))
    out.append("")

    out.append(rule())
    out.append("PART 1 - COMPONENTS")
    out.append(rule())

    for c in COMPONENTS:
        out.append("")
        out.append(rule("-"))
        out.append(c["name"])
        out.append(f"  Licence: {c['license']}")
        out.append(f"  In the package: {c['where']}")
        if c.get("source"):
            out.append(f"  Source: {c['source']}")
        out.append(rule("-"))
        if c.get("note"):
            out.append(wrap(c["note"]))
            out.append("")
        if c.get("texts"):
            out.append(render_texts(c["texts"]))

    for g in GROUPS:
        members = [(p, v) for p, v in packages if group_of(p) is g]
        if not members:
            continue
        out.append("")
        out.append(rule("-"))
        out.append(g["name"])
        out.append(f"  Licence: {g['license']}")
        out.append("  In the package: inside ProscribedPalimpsest(.exe), or beside it for native code")
        out.append("  NuGet packages:")
        for p, v in members:
            out.append(f"    {p} {v}")
        out.append(rule("-"))
        if g.get("note"):
            out.append(wrap(g["note"]))
            out.append("")
        if g.get("extra"):
            out.append(g["extra"]["note"])
            out.append("")
        texts = list(g.get("texts", ["Apache-2.0"] if g["license"] == "Apache-2.0" else []))
        if g.get("extra"):
            texts += [t for t in g["extra"]["texts"] if t not in texts]
        if texts:
            out.append(render_texts(texts, members[0]))

    out.append("")
    out.append(rule())
    out.append("PART 2 - LICENCE TEXTS")
    out.append(rule())
    for t in used_texts:
        out.append("")
        out.append(rule("-"))
        out.append(t)
        out.append(rule("-"))
        out.append(fetch(TEXTS[t]))

    out.append("")
    out.append(rule())
    out.append("PART 3 - THIRD-PARTY NOTICES OF BUNDLED RUNTIMES")
    out.append(rule())
    for name, url in NOTICE_FILES.items():
        out.append("")
        out.append(rule("-"))
        out.append(name)
        out.append(rule("-"))
        out.append(fetch(url))

    text = "\n".join(out).rstrip() + "\n"
    # Plain text for a player's Notepad: CRLF is added by git where configured; strip control chars.
    text = re.sub(r"[\x00-\x08\x0b\x0c\x0e-\x1f\x7f]", "", text)
    OUT.write_text(text, encoding="utf-8")
    print(f"wrote {OUT.relative_to(ROOT)}: {len(packages)} packages, {len(COMPONENTS)} other components, "
          f"{len(text) // 1024} KB")


if __name__ == "__main__":
    main()
