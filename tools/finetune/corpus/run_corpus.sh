#!/usr/bin/env bash
# Plays the corpus scripts under --playground, -j at once, each appending its requests to
# out/<name>.jsonl. Needs a built game (dotnet build) and, on Linux, a display (Xvfb :99).
#   bash tools/finetune/corpus/run_corpus.sh [jobs] [first-n]
set -uo pipefail
HERE="$(cd "$(dirname "$0")" && pwd)"
cd "$HERE/../../.."
JOBS=${1:-6}; FIRST=${2:-100000}
GAME=$(ls bin/Debug/net8.0*/Cathedral 2>/dev/null | head -1)
[ -n "$GAME" ] || { echo "build first: dotnet build"; exit 1; }
mkdir -p "$HERE/out" "$HERE/logs"
export ALSOFT_DRIVERS=null DISPLAY=${DISPLAY:-:99}
play() {
    name=$1; shift
    [ -s "$HERE/out/$name.jsonl" ] && return 0
    eval "set -- $*"
    timeout -k 10 600 "$GAME" "$@" --silent --hidden --allow-reentry --cli-timeout 540 \
        --cli-script "$HERE/scripts/$name.cli" --record-rewrites "$HERE/out/$name.part" \
        > "$HERE/logs/$name.txt" 2>&1
    [ -f "$HERE/out/$name.part" ] && mv "$HERE/out/$name.part" "$HERE/out/$name.jsonl"
    echo "$name $(wc -l < "$HERE/out/$name.jsonl" 2>/dev/null || echo 0)"
}
export -f play; export HERE GAME
head -n "$FIRST" "$HERE/runs.tsv" | while IFS=$'\t' read -r name flags; do
    printf '%s\0%s\0' "$name" "$flags"
done | xargs -0 -n 2 -P "$JOBS" bash -c 'play "$0" "$1"'
