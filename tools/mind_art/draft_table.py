"""Writes src/game/art/mind/Table.cs: the sigil of every modus mentis without a picture of its own.

    python3 tools/mind_art/draft_table.py [--check]

The symbol is chosen by hand, in tools/mind_art/sigils.tsv: one line a mind, its id and one symbol (a
`Sym` name), and optionally `ground=`, `main=`, `accent=` or `frame=` to settle what would otherwise be
drafted, and `look=` for the look of its frame the mind takes (Frames.Looks) where the one its id
would pick says less (a cauldron for cookery). `facing=` names a second thing, drawn on the facing page
when a folio is an open book with a picture on each page (FolioLayout.Diptych): the two together say
the mind, as one alone does elsewhere (bookkeeping Coins facing=Book).
A **concrete** frame (plinth, vessel, hands, chains, fangs, lightning, flower, web, door,
leaves, roots, sea, anvil) is a thing that holds the symbol and says, with it, what one symbol alone
cannot: it is only ever named there, never drafted. Everything not named is drawn from the mind's row
of affinities (src/game/narrative/fit/data/MindAffinities.*.cs), read the way frame_fit.py reads it:

  frame   the abstract frame whose row the mind's row matches best (FRAMES in frame_fit.py), or, for
          half of the minds whose second best comes within a fifth of it, that one; and never a frame
          another mind of the same symbol already stands in, so two minds drawn to one thing are not
          one picture in two hues;
  hues    the hue whose aspects weigh most is the main one, the next the accent;
  ground  one of the two grounds whose aspects weigh most, the choice hashed from the id, so that
          minds drawn to the same things are not all drawn on the same pattern.

A later version of a mind (a class that overrides ModusMentis.Likeness, as childhood_memory wears the
childhood reminescence) is drawn as the mind it is a version of, and has no line: one here is refused.

Run it after adding a mind (a line in sigils.tsv) or changing a row of affinities; --mind-art-audit
fails a mind with no entry. --check only reports, writing nothing.
"""
import collections
import glob
import math
import os
import re
import sys

here = os.path.dirname(os.path.abspath(__file__))
root = os.path.join(here, "..", "..")
sys.path.insert(0, here)

# frame_fit.py prints a report when imported; take its rows without running it.
src = open(os.path.join(here, "frame_fit.py"), encoding="utf-8").read()
FRAMES = eval(re.search(r"FRAMES = (\{.*?\n\})", src, re.S).group(1), {"dict": dict})
NORM = {f: math.sqrt(sum(w * w for w in row.values())) for f, row in FRAMES.items()}
# The frames that hold the symbol as a thing; named by hand, never drafted (Frames.IsConcrete).
CONCRETE = {"plinth", "vessel", "hands", "chains", "fangs", "lightning", "flower", "web", "door",
            "leaves", "roots", "sea", "anvil"}
ABSTRACT = sorted(f for f in FRAMES if f not in CONCRETE)
# Abstract frames named by hand and never drafted (Frames.IsNamedOnly): a worked notebook page says
# reckoning so plainly that only the minds of number and measure should wear it.
NAMED = {"notebook"}
# A bare sigil (the symbol column "-") draws no symbol: a subject ground is the whole picture
# (Grounds.IsSubject), named on its line, in a frame that holds a field as a picture (Frames.HoldsBare).
SUBJECTS = ["Plume", "Drift", "Gust", "Rain", "Breath", "Vortex", "Nebula"]
BARE_FRAMES = ["vision", "emblem", "folio", "tapestry", "shards"]

HUES = {
    "Gold": dict(Fire=3, Wealth=3, Sacred=2, Food=2, Drink=2, Farming=2, Mirth=2, Play=2, Noble=2, Trade=2,
                 Home=2, Sky=1, Craft=1, Metal=1, Wood=1, Hide=1, Livestock=1, Comfort=1, Beauty=1, Charm=1,
                 Pride=1, Forage=1, Stores=1, Folk=1, Sound=1, Plants=1, Care=1),
    "Purple": dict(Death=3, Dark=3, Uncanny=3, Violence=2, Wrath=2, Secret=2, Deceit=2, Sorrow=2, Water=2,
                   Sea=2, Rot=2, Threat=2, Theft=2, Fungi=2, Stealth=2, Outcast=1, Danger=1, Plea=1, Remedy=1,
                   Body=1, Vermin=1, Beasts=1, Hunt=1, Fish=1),
    "Grey": dict(Stone=3, Ice=3, Waste=2, Metal=2, Measure=2, Letters=2, Stillness=2, Rule=2, War=2, Past=2,
                 Inquiry=2, Mechanism=2, Architecture=2, Sight=1, Passage=1, Earth=1, Height=1, Might=1,
                 Agility=1, Candor=1, Cloth=1, Deftness=1),
}

GROUNDS = {
    "Ripples": dict(Water=2, Sound=2, Stillness=1, Comfort=1, Fish=1),
    "Rings": dict(Mechanism=2, Metal=1, Sound=1, Measure=1, Wealth=1, Charm=1, Craft=1),
    "Spiral": dict(Uncanny=2, Past=1, Inquiry=1, Danger=1, Agility=1, Play=1, Body=1),
    "Lattice": dict(Letters=2, Rule=2, Measure=1, Architecture=1, War=1, Secret=1, Inquiry=1),
    "Waves": dict(Sea=3, Water=2, Passage=1, Sky=1, Fish=1),
    "Marble": dict(Noble=2, Pride=2, Beauty=1, Wealth=1, Stone=1, Past=1, Sacred=1),
    "Cells": dict(Body=2, Vermin=2, Rot=1, Food=1, Remedy=1, Death=1, Care=1),
    "Rays": dict(Sacred=2, Sky=2, Violence=1, Might=1, Height=1, Wrath=1, Candor=1),
    "Petals": dict(Beauty=2, Plants=2, Charm=1, Mirth=1, Comfort=1, Care=1, Folk=1),
    "Weave": dict(Cloth=3, Craft=1, Hide=1, Deftness=1, Folk=1, Trade=1, Home=1),
    "Scales": dict(Beasts=2, Fish=2, Hunt=1, Livestock=1, Birds=1, Threat=1),
    "Contours": dict(Earth=2, Height=2, Passage=1, Stone=1, Farming=1, Waste=1, Ice=1),
    "Flames": dict(Fire=3, Wrath=2, Violence=1, Danger=1, Drink=1),
    "Stars": dict(Sky=2, Dark=2, Uncanny=1, Stillness=1, Sacred=1, Passage=1),
    "Stripes": dict(Farming=2, Livestock=1, Agility=1, War=1, Measure=1, Play=1, Trees=1),
    "Hex": dict(Stores=2, Craft=1, Mechanism=1, Vermin=1, Measure=1, Architecture=1, Trade=1),
    "Mycel": dict(Fungi=3, Rot=2, Plants=1, Trees=1, Forage=1, Death=1, Earth=1),
    "Smoke": dict(Secret=2, Deceit=2, Stealth=2, Scent=2, Theft=1, Dark=1, Sorrow=1, Drink=1),
    "Chevron": dict(Wood=2, Architecture=1, War=1, Trade=1),
    "Crackle": dict(Past=2, Stone=1, Ice=1, Death=1, Waste=1, Uncanny=1, Sorrow=1, Earth=1),
    "Moire": dict(Sight=2, Inquiry=1, Mechanism=1, Measure=1),
}


def fnv(s):
    h = 2166136261
    for ch in s:
        h = ((h ^ ord(ch)) * 16777619) & 0xFFFFFFFF
    return h


def dot(row, table):
    return sum(row.get(a, 0) * w for a, w in table.items())


# The minds: id by class, and each class's row.
rows = {}
for path in glob.glob(os.path.join(root, "src/game/narrative/fit/data/MindAffinities.*.cs")):
    for m in re.finditer(r"t\.Add(?:Broad)?<(\w+)>\(([^;]*)\);", open(path, encoding="utf-8").read()):
        rows[m.group(1)] = {a: int(w) for a, w in re.findall(r"\((\w+),\s*(-?\d+)\)", m.group(2))}
ids = {}
# The minds that are a later version of another, and wear its picture (ModusMentis.Likeness).
versions = set()
for path in glob.glob(os.path.join(root, "src/game/narrative/modimentis/*.cs")):
    text = open(path, encoding="utf-8").read()
    parts = re.split(r"\bclass\s+(\w+)\s*:\s*\w*ModusMentis\b", text)
    for cls, body in zip(parts[1::2], parts[2::2]):
        mid = re.search(r'ModusMentisId\s*=>\s*"([^"]+)"', body)
        if mid:
            ids[mid.group(1)] = cls
            if re.search(r"\boverride\s+ModusMentis\s+Likeness\b", body):
                versions.add(mid.group(1))

# The minds with a picture of their own: drawn by hand (Bespoke.cs, `Id = "…"`) or as a work of their
# medium (Works.cs, `Work("…", …)`). Neither has a line here.
mind_dir = os.path.join(root, "src/game/art/mind")
bespoke = set(re.findall(r'Id = "([a-z_]+)"', open(os.path.join(mind_dir, "Bespoke.cs"), encoding="utf-8").read()))
bespoke |= set(re.findall(r'\bWork\("([a-z_]+)"', open(os.path.join(mind_dir, "Works.cs"), encoding="utf-8").read()))
syms = set(re.findall(r"\b([A-Z]\w+)\b", open(os.path.join(root, "src/game/art/mind/Sym.cs"), encoding="utf-8").read().split("{", 1)[1]))
# What kind of thing each symbol is (Symbols.*.cs): only two long things may be crossed.
kinds = {}
for fn in os.listdir(os.path.join(root, "src/game/art/mind")):
    if fn.startswith("Symbols"):
        for sym, kind in re.findall(r"Def\(Sym\.(\w+),\s*SymKind\.(\w+)", open(os.path.join(root, "src/game/art/mind", fn), encoding="utf-8").read()):
            kinds[sym] = kind
grounds = set(GROUNDS)

problems = []
lines = []
for n, line in enumerate(open(os.path.join(here, "sigils.tsv"), encoding="utf-8"), 1):
    line = line.split("#", 1)[0].strip()
    if not line:
        continue
    parts = line.split()
    mid, rest = parts[0], parts[1:]
    picks = [p for p in rest if "=" not in p]
    opts = dict(p.split("=", 1) for p in rest if "=" in p)
    if mid not in ids:
        problems.append(f"sigils.tsv:{n}: {mid} is no modus mentis")
        continue
    if mid in bespoke:
        problems.append(f"sigils.tsv:{n}: {mid} has a picture of its own (Bespoke.cs or Works.cs)")
    if mid in versions:
        problems.append(f"sigils.tsv:{n}: {mid} is a version of another mind and wears its picture (ModusMentis.Likeness)")
        continue
    if not 1 <= len(picks) <= 2:
        problems.append(f"sigils.tsv:{n}: {mid}: one symbol, or two crossed, not {len(picks)}")
        if not picks:
            continue
    if picks == ["-"]:
        # Bare: a subject ground named, no crossing, no facing page, a frame that holds a picture.
        g = {x.lower(): x for x in SUBJECTS}.get(opts.get("ground", "").lower())
        if not g:
            problems.append(f"sigils.tsv:{n}: {mid}: a bare sigil names its subject ground= ({', '.join(SUBJECTS)})")
            continue
        if "facing" in opts:
            problems.append(f"sigils.tsv:{n}: {mid}: a bare sigil faces nothing")
        if opts.get("frame", "").lower() and opts["frame"].lower() not in BARE_FRAMES:
            problems.append(f"sigils.tsv:{n}: {mid}: a bare sigil in the {opts['frame']} frame, which draws round a thing ({', '.join(BARE_FRAMES)})")
        lines.append((mid, "None:" + g, opts))
        continue
    if {x.lower() for x in SUBJECTS} & {opts.get("ground", "").lower()}:
        problems.append(f"sigils.tsv:{n}: {mid}: {opts['ground']} is a picture of its own, for a bare sigil (-) only")
    for pk in picks[:2]:
        if pk not in syms:
            problems.append(f"sigils.tsv:{n}: {mid}: no symbol {pk}")
    if len(picks) == 2 and not (kinds.get(picks[0]) == "Long" and kinds.get(picks[1]) == "Long"):
        problems.append(f"sigils.tsv:{n}: {mid}: only two long things are crossed, not {picks[0]} and {picks[1]}")
    f = opts.get("frame", "").lower()
    if f and f not in FRAMES and f not in CONCRETE and f not in NAMED:
        problems.append(f"sigils.tsv:{n}: {mid}: no frame {f}")
    if "look" in opts and not opts["look"].isdigit():
        problems.append(f"sigils.tsv:{n}: {mid}: look= is a number")
    if "facing" in opts and opts["facing"] not in syms:
        problems.append(f"sigils.tsv:{n}: {mid}: no symbol {opts['facing']} to face it")
    if opts.get("facing") in picks:
        problems.append(f"sigils.tsv:{n}: {mid}: the facing page holds another thing, not {opts['facing']} again")
    # The pair's key is the same either way round: a sword over a hammer is a hammer over a sword.
    lines.append((mid, picks[0] if len(picks) == 1 else "+".join(picks[:2]), opts))

def Key(sym):
    return "+".join(sorted(sym.split("+")))

# The frames named by hand are taken first, so the drafted ones step round them.
taken = collections.defaultdict(list)
for mid, sym, opts in lines:
    if "frame" in opts:
        taken[(Key(sym), opts["frame"].lower())].append(mid)

entries = []
for mid, sym, opts in sorted(lines):
    row = rows.get(ids[mid], {})
    h = fnv(mid)

    hs = sorted(HUES, key=lambda k: (-dot(row, HUES[k]), k))
    main = opts.get("main", hs[0])
    accent = opts.get("accent", hs[1] if hs[0] == main else hs[0])

    gs = sorted(GROUNDS, key=lambda g: (-dot(row, GROUNDS[g]) / math.sqrt(sum(w * w for w in GROUNDS[g].values())), g))
    named = {g.lower(): g for g in list(GROUNDS) + SUBJECTS}.get(opts.get("ground", "").lower())
    if "ground" in opts and not named:
        problems.append(f"{mid}: no ground {opts['ground']}")
    ground = named or gs[h % 2]

    if "frame" in opts:
        frame = opts["frame"].lower()
    else:
        fs = {f: dot(row, FRAMES[f]) / NORM[f] for f in ABSTRACT}
        ranked = sorted(fs, key=lambda f: (-fs[f], f)) if row else ABSTRACT[h % len(ABSTRACT):] + ABSTRACT[:h % len(ABSTRACT)]
        if sym.startswith("None:"):
            ranked = [f for f in ranked if f in BARE_FRAMES]
        # A close second takes half of the minds that have one, so the trades are not all emblems.
        if row and fs[ranked[1]] >= 0.8 * fs[ranked[0]] and (h >> 8) % 2 == 1:
            ranked[0], ranked[1] = ranked[1], ranked[0]
        # Two crossed things are thin, and the shards would break each into pieces nobody can join.
        if "+" in sym:
            ranked = [f for f in ranked if f != "shards"]
        free = [f for f in ranked if (Key(sym), f) not in taken]
        frame = free[0] if free else ranked[0]
        taken[(Key(sym), frame)].append(mid)
    entries.append((mid, sym, ground, main.capitalize(), accent.capitalize(), frame.capitalize(), opts.get("look"), opts.get("facing")))

seen = {e[0] for e in entries}
for mid in sorted(ids):
    if mid not in bespoke and mid not in seen and mid not in versions:
        problems.append(f"{mid}: no line in sigils.tsv")
for (sym, frame), who in taken.items():
    if len(who) > 1:
        problems.append(f"{sym.replace('+', ' crossed with ')} in the {frame} frame for {', '.join(sorted(who))}: two minds, one picture")
for p in problems:
    print(p)
count = collections.Counter
print(f"{len(entries)} sigils;", "frames", dict(count(e[5] for e in entries).most_common()))
print("grounds", dict(count(e[2] for e in entries).most_common()))
print("hues", dict(count(f"{e[3]}/{e[4]}" for e in entries).most_common()))

if "--check" in sys.argv:
    sys.exit(1 if problems else 0)

out = ["#nullable disable",
       "// Written by tools/mind_art/draft_table.py from tools/mind_art/sigils.tsv and the rows of affinities:",
       "// change those and run it again rather than editing this file.",
       "namespace Cathedral.Game.MindArt;",
       "",
       "/// <summary>The sigil of every modus mentis without a picture of its own (<see cref=\"Minds\"/>), by id.</summary>",
       "public static class MindTable",
       "{",
       "    public static readonly IReadOnlyDictionary<string, Sigil> All = new Dictionary<string, Sigil>",
       "    {"]
w = max(len(e[0]) for e in entries)
for mid, sym, ground, main, accent, frame, look, facing in sorted(entries, key=lambda e: e[0]):
    a, _, b = ("None", "", "") if sym.startswith("None:") else sym.partition("+")
    tail = (f", Look: {look}" if look else "") + (f", Cross: Sym.{b}" if b else "") + (f", Facing: Sym.{facing}" if facing else "")
    out.append(f'        ["{mid}"] = {" " * (w - len(mid))}new(Sym.{a}, Ground.{ground}, Hue.{main}, Hue.{accent}, Frame.{frame}{tail}),')
out += ["    };", "}", ""]
open(os.path.join(root, "src/game/art/mind/Table.cs"), "w", encoding="utf-8").write("\n".join(out))
print("wrote src/game/art/mind/Table.cs")
sys.exit(1 if problems else 0)
