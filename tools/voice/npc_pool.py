#!/usr/bin/env python3
"""The plain speakers the people of a place are read with (NpcVoices.Pool).

From the screen (npc_screen.tsv: two test lines read plain by every speaker whose pitch says man or
woman plainly, and the share of each line's words a recogniser heard) and the survey of the model's
speakers (speaker_survey.json, for the pitch), keeps the clearest N of each sex (pitch under 148 Hz
a man, over 165 a woman), best mean first, then best worse line, then id, and writes them into
src/game/narrative/voice/NpcVoices.cs between its markers.

    python3 tools/voice/npc_pool.py [N]        # N = 71 a sex, the pool the game ships

Run `dotnet run -- --voice-audit` after: it checks the pool and that the rows still fit.
"""
import json
import pathlib
import re
import sys

HERE = pathlib.Path(__file__).resolve().parent
ROOT = HERE.parent.parent
TARGET = ROOT / "src/game/narrative/voice/NpcVoices.cs"


def main():
    n = int(sys.argv[1]) if len(sys.argv) > 1 else 71
    survey = {s["sid"]: s for s in json.load(open(HERE / "speaker_survey.json"))}
    screen = {}
    for line in open(HERE / "npc_screen.tsv"):
        if line.startswith("#") or not line.strip():
            continue
        sid, a, b = line.split("\t")
        screen[int(sid)] = (float(a), float(b))
    pool = []
    for male in (True, False):
        c = [s for s in screen if (survey[s]["f0"] < 148) == male]
        c.sort(key=lambda s: (-(screen[s][0] + screen[s][1]) / 2, -min(screen[s]), s))
        kept = c[:n]
        low = (screen[kept[-1]][0] + screen[kept[-1]][1]) / 2
        print(f"{'men' if male else 'women'}: {len(c)} screened, {len(kept)} kept, the last heard {low:.3f}")
        pool += [(s, male, round(survey[s]["f0"])) for s in kept]
    pool.sort(key=lambda p: (not p[1], p[2], p[0]))
    rows = []
    for i in range(0, len(pool), 6):
        rows.append("        " + " ".join(f"({s}, {'true' if m else 'false'}, {f})," for s, m, f in pool[i:i + 6]))
    src = TARGET.read_text()
    begin, end = "        // npc_pool.py: begin\n", "        // npc_pool.py: end\n"
    i, j = src.index(begin) + len(begin), src.index(end)
    TARGET.write_text(src[:i] + "\n".join(rows) + "\n" + src[j:])
    print(f"wrote {len(pool)} speakers into {TARGET.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
