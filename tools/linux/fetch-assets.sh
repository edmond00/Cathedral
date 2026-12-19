#!/usr/bin/env bash
#
# Fetches the gitignored runtime assets a non-playground run needs, verified against the SHA-256
# recorded in models/README.md. Both are large, so they are separate from cloud-setup.sh and
# fetched only when a run actually needs them.
#
#   bash tools/linux/fetch-assets.sh --glove           # models/embeddings/glove.6B.100d.txt (822 MB zip)
#   bash tools/linux/fetch-assets.sh --model           # models/model.gguf (5.0 GB)
#   bash tools/linux/fetch-assets.sh --glove --model
#   bash tools/linux/fetch-assets.sh --voice           # models/voice/, the minds' speech model (80 MB, 359 files)
#
# Needs network access to nlp.stanford.edu and huggingface.co.

set -euo pipefail
cd "$(dirname "$0")/../.."

MODEL_URL="https://huggingface.co/unsloth/gemma-4-E4B-it-GGUF/resolve/bfc15c382204943c3a8fff0c750b94ae2364d7a3/gemma-4-E4B-it-Q4_K_M.gguf"
MODEL_SHA="85a896a047553e842f25297ee5b031d64ff30147d9c4af17b1e4b394cd1fab87"
GLOVE_URL="https://nlp.stanford.edu/data/glove.6B.zip"
GLOVE_SHA="95dde4dfd627ab26608d33e76d1195ec059734bd29089ea52cadb08d07c64544"
# The speech model: Piper's libritts_r medium voice as sherpa-onnx packs it, with the espeak-ng data
# its phonemizer reads. Taken file by file from the Hugging Face repository at a pinned commit, as
# tools/voice/fetch_voice.ps1 takes it on Windows (whose tar cannot always open the release's
# .tar.bz2), so both machines hold the same bytes. Every file is checked against the listing's size,
# the large ones against their SHA-256, and the .onnx against the hash in models/README.md.
VOICE_REPO="csukuangfj/vits-piper-en_US-libritts_r-medium"
VOICE_REV="fe872db7e697e9f2a45d09328953f1fd2a9df630"
VOICE_FILES=359
VOICE_SHA="acd9425049d887a4d04681010c3b2ed143898b824e5bc1f2ef6ddaee4b11ad0e"

say() { echo "[fetch] $*"; }

check() {  # file sha
    local got; got=$(sha256sum "$1" | cut -d' ' -f1)
    if [ "$got" = "$2" ]; then say "$1 verified"; else say "WARNING: $1 sha256 $got, expected $2"; fi
}

want_glove=0; want_model=0; want_voice=0
for a in "$@"; do
    case "$a" in
        --glove) want_glove=1 ;;
        --model) want_model=1 ;;
        --voice) want_voice=1 ;;
        *) echo "usage: $0 [--glove] [--model] [--voice]" >&2; exit 2 ;;
    esac
done
[ $want_glove = 1 ] || [ $want_model = 1 ] || [ $want_voice = 1 ] || { echo "usage: $0 [--glove] [--model] [--voice]" >&2; exit 2; }

if [ $want_glove = 1 ]; then
    F=models/embeddings/glove.6B.100d.txt
    if [ -f "$F" ]; then say "$F present"; else
        mkdir -p models/embeddings
        TMP=$(mktemp -d)
        say "downloading glove.6B.zip"
        curl -sSL "$GLOVE_URL" -o "$TMP/glove.zip"
        unzip -q -j "$TMP/glove.zip" glove.6B.100d.txt -d models/embeddings
        rm -rf "$TMP"
    fi
    # The README notes the hash is of the local extracted copy, not confirmed upstream, so a
    # mismatch here is a warning to investigate, not proof of a bad file.
    check "$F" "$GLOVE_SHA"
fi

if [ $want_model = 1 ]; then
    F=models/model.gguf
    if [ -f "$F" ]; then say "$F present"; else
        say "downloading model (5.0 GB)"
        curl -sSL "$MODEL_URL" -o "$F.part"
        mv "$F.part" "$F"
    fi
    check "$F" "$MODEL_SHA"
fi

if [ $want_voice = 1 ]; then
    F=models/voice/en_US-libritts_r-medium.onnx
    if [ -f "$F" ] && [ -f models/voice/tokens.txt ] && [ -d models/voice/espeak-ng-data ]; then say "models/voice present"; else
        TMP=$(mktemp -d)
        trap 'rm -rf "$TMP"' EXIT
        say "listing $VOICE_REPO@${VOICE_REV:0:7}"
        curl -sSfL "https://huggingface.co/api/models/$VOICE_REPO/tree/$VOICE_REV?recursive=true" -o "$TMP/tree.json"
        # The listing as `size<TAB>sha256-or-dash<TAB>path` lines, and a curl config fetching each file.
        python3 -I - "$TMP/tree.json" "$TMP/files.tsv" "$TMP/curl.cfg" "$TMP/out" \
            "https://huggingface.co/$VOICE_REPO/resolve/$VOICE_REV/" <<'PY'
import json, sys, urllib.parse
tree, tsv, cfg, out, base = sys.argv[1:]
top = {"en_US-libritts_r-medium.onnx", "en_US-libritts_r-medium.onnx.json", "tokens.txt", "MODEL_CARD"}
files = [f for f in json.load(open(tree)) if f["type"] == "file"
         and (f["path"] in top or f["path"].startswith("espeak-ng-data/"))]
q = lambda s: '"' + s.replace("\\", "\\\\").replace('"', '\\"') + '"'
with open(tsv, "w") as t, open(cfg, "w") as c:
    for f in files:
        t.write("%d\t%s\t%s\n" % (f["size"], (f.get("lfs") or {}).get("oid", "-"), f["path"]))
        c.write("url = %s\noutput = %s\n" % (q(base + urllib.parse.quote(f["path"])), q(out + "/" + f["path"])))
PY
        n=$(wc -l < "$TMP/files.tsv")
        [ "$n" = "$VOICE_FILES" ] || { say "ERROR: the listing has $n files to fetch, expected $VOICE_FILES"; exit 1; }
        say "downloading the voice model and the espeak-ng data ($n files, 80 MB)"
        curl -sSfL --retry 3 --create-dirs --parallel --parallel-max 8 -K "$TMP/curl.cfg"
        while IFS=$'\t' read -r size oid path; do
            [ -f "$TMP/out/$path" ] || { say "ERROR: $path was not downloaded"; exit 1; }
            got=$(stat -c %s "$TMP/out/$path")
            [ "$got" = "$size" ] || { say "ERROR: $path is $got bytes, expected $size"; exit 1; }
            [ "$oid" = "-" ] || [ "$(sha256sum "$TMP/out/$path" | cut -d' ' -f1)" = "$oid" ] \
                || { say "ERROR: $path sha256 does not match the listing"; exit 1; }
        done < "$TMP/files.tsv"
        mkdir -p models/voice
        cp -r "$TMP"/out/. models/voice/
    fi
    check "$F" "$VOICE_SHA"
fi
