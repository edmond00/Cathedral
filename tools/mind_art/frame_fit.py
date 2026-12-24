"""Which frame suits which mind: a trial of choosing it from the fit tables.

    python3 tools/mind_art/frame_fit.py [out.json] [--list]

Every modus mentis already has a row of what it is drawn to (MindAffinities, src/game/narrative/fit/
data/), over the Aspect vocabulary. Each frame is given a row over the same vocabulary, and a mind
takes the frame whose row its own matches best: the same dot product that pairs a mind with what it
looks at. A recipe could still name its frame outright where the score picks wrong.

This reads the C# sources with regular expressions, which is enough for a trial; done for real it
would be a few lines of C# beside MindAffinities. Writes {id: frame} for the minds that write texts
(observation, thinking or a will), and prints the share each frame takes and a sample of each.
"""
import collections
import glob
import json
import math
import os
import re
import sys

root = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")

# What each frame is for, over the fit vocabulary.
FRAMES = {
    # The sigil of a trade or a station: the made world, its goods, the hands that make them.
    "emblem": dict(Craft=3, Mechanism=3, Metal=2, Wood=2, Cloth=2, Hide=2, Trade=2, Wealth=2, Deftness=2,
                   Farming=2, Stores=1, Home=1, Livestock=1, Architecture=1, Rule=1, Noble=1, Theft=1),
    # The senses and the appetites, the living world taken in raw.
    "vision": dict(Scent=3, Sound=2, Sight=2, Body=2, Plants=2, Birds=2, Forage=2, Agility=2,
                   Water=2, Rot=1, Fungi=1, Fish=1, Vermin=1, Height=1, Sea=1),
    # The sacred and the sublime: heavens, heights, stillness, grief and consolation.
    "lancet": dict(Sacred=3, Sky=2, Stillness=2, Sorrow=2, Comfort=2, Beauty=2, Uncanny=2, Height=1, Ice=1,
                   Plea=1, Candor=1),
    # The mind that reads, reckons and remembers.
    "folio": dict(Letters=3, Measure=3, Past=2, Inquiry=2, Secret=2, Rule=1),
    # Violence, fear and wrath: the mind that breaks things.
    "shards": dict(Violence=3, Wrath=3, War=2, Threat=2, Death=2, Might=1, Danger=1, Outcast=1,
                   Pride=1, Fire=1),
    # The mind drawn on and down: the way, the dark, the pursuit, a tunnel falling away to a point.
    "tunnel": dict(Passage=3, Dark=3, Hunt=3, Stealth=2, Beasts=2, Danger=1, Earth=1, Agility=1, Height=1),
    # The mind that reads a person, and what a person hides: an ink blot folded on itself.
    "inkblot": dict(Charm=3, Deceit=3, Secret=2, Uncanny=2, Plea=2, Candor=2, Sorrow=2, Comfort=2, Care=1, Pride=1, Outcast=1, Threat=1),
    # Presence that radiates: the show, the song, the crowd and the proud, the outline echoed outward.
    "aura": dict(Play=3, Mirth=3, Sound=2, Folk=2, Noble=2, Pride=2, Might=1, Beauty=1, Body=1),
    # The fire and what it is for: the hearth, the pot, the still, the forge, the burning.
    "pyre": dict(Fire=3, Food=2, Drink=2, Remedy=2, Wrath=2, Metal=1, Sacred=1),
    # The mind that looms larger than itself: dread, the uncanny, the thief in the half-light.
    "shadow": dict(Uncanny=3, Dark=2, Stealth=2, Theft=2, Threat=2, Deceit=1, Secret=1, Death=1, Danger=1, Sorrow=1),
    # The woven world: cloth and the household, flock and field, the folk and their past, told in a hanging.
    "tapestry": dict(Cloth=3, Folk=2, Home=2, Past=2, Livestock=2, Farming=1, Noble=1, Craft=1),
    # The heavens darkened: the sky and its omens, the dark and the uncanny, death, the hidden made plain.
    "eclipse": dict(Sky=3, Dark=2, Uncanny=2, Sight=1, Death=1, Sacred=1, Secret=1, Stillness=1, Measure=1, Inquiry=1),
    # The mind raised on a column: rank, rule, fealty, the proud and the ancient, war and its walls.
    "plinth": dict(Pride=3, Noble=3, Rule=2, Might=2, Wealth=2, Past=2, Architecture=2, Beauty=1, War=1),
}
NORM = {f: math.sqrt(sum(w * w for w in row.values())) for f, row in FRAMES.items()}

# Each mind's affinities, by class name.
rows = {}
for path in glob.glob(os.path.join(root, "src/game/narrative/fit/data/MindAffinities.*.cs")):
    for m in re.finditer(r"t\.Add(?:Broad)?<(\w+)>\(([^;]*)\);", open(path, encoding="utf-8").read()):
        rows[m.group(1)] = {a: int(w) for a, w in re.findall(r"\((\w+),\s*(-?\d+)\)", m.group(2))}

# Each mind's id, name and offices, by class name.
minds = {}
for path in glob.glob(os.path.join(root, "src/game/narrative/modimentis/*.cs")):
    text = open(path, encoding="utf-8").read()
    parts = re.split(r"\bclass\s+(\w+)\s*:\s*\w*ModusMentis\b", text)
    for cls, body in zip(parts[1::2], parts[2::2]):
        mid = re.search(r'ModusMentisId\s*=>\s*"([^"]+)"', body)
        name = re.search(r'DisplayName\s*=>\s*"([^"]+)"', body)
        fns = re.search(r"Functions\s*=>[^;]*;", body)
        if not mid:
            continue
        offices = set(re.findall(r"ModusMentisFunction\.(\w+)", fns.group(0))) if fns else set()
        minds[cls] = (mid.group(1), name.group(1) if name else mid.group(1), offices)

writers = {cls: v for cls, v in minds.items() if v[2] & {"Observation", "Thinking", "Will"}}


def score(row):
    return {f: sum(row.get(a, 0) * w for a, w in fr.items()) / NORM[f] for f, fr in FRAMES.items()}


choice, missing = {}, []
for cls, (mid, name, _) in sorted(writers.items(), key=lambda kv: kv[1][0]):
    row = rows.get(cls)
    if row is None:
        missing.append(mid)
        continue
    s = score(row)
    best = max(s, key=s.get)
    choice[mid] = (best, name, s)

out = sys.argv[1] if len(sys.argv) > 1 and not sys.argv[1].startswith("--") else None
if out:
    json.dump({mid: c[0] for mid, c in choice.items()}, open(out, "w"), indent=0)

count = collections.Counter(c[0] for c in choice.values())
print(f"{len(choice)} minds that write texts ({len(missing)} without a row of affinities)")
for f in FRAMES:
    print(f"  {f:7} {count[f]:4}  {100 * count[f] / len(choice):5.1f}%")

trial = ["nightwalking", "algebraic_analysis", "astronomy", "augury", "blood_lust", "gluttony", "mycology",
         "lockpicking", "reverence", "birdsong", "charnel_sense", "awe", "busking", "mimicry", "hunt"]
print("\nthe trial's minds:")
for mid in trial:
    if mid in choice:
        best, name, s = choice[mid]
        ranked = sorted(s.items(), key=lambda kv: -kv[1])
        print(f"  {name:20} {best:7}  " + "  ".join(f"{f} {v:.1f}" for f, v in ranked))

if "--list" in sys.argv:
    for f in FRAMES:
        names = sorted(c[1] for c in choice.values() if c[0] == f)
        print(f"\n{f} ({len(names)}): " + ", ".join(names))
