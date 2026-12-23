#!/usr/bin/env python3
"""Lint a fit data file without building the game.

    python3 tools/fit/lint_rows.py src/game/narrative/fit/data/MindAffinities.A.cs
    python3 tools/fit/lint_rows.py src/game/dialogue/tree/trees/ReconcileTree.cs
    python3 tools/fit/lint_rows.py --expect names.txt <file>     # also: every class in names.txt has a row

Checks what --fit-audit checks for the rows of ONE file, plus that every class named exists in
src/: aspect and affordance names, weights, the sums and counts the fit-data skill sets for each
table, a type written twice. It reads the source as text, so it is safe to run while other files
of the project do not compile. The build and `dotnet run -- --fit-audit` remain the real check.
"""
import os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
FIT = os.path.join(ROOT, "src", "game", "narrative", "fit")

def enum_members(path, name):
    text = open(path, encoding="utf-8").read()
    body = text[text.index("enum " + name):]
    body = body[body.index("{") + 1:body.index("\n}")]
    body = re.sub(r"///.*", "", body)
    body = re.sub(r"//.*", "", body)
    return set(re.findall(r"\b([A-Z][A-Za-z]+)\b\s*,", body))

ASPECTS = enum_members(os.path.join(FIT, "Aspect.cs"), "Aspect")
AFFORDANCES = enum_members(os.path.join(FIT, "Affordance.cs"), "Affordance")
SPEECH = {"Charm", "Plea", "Threat", "Mirth", "Comfort", "Candor", "Pride", "Sorrow", "Wrath"}

_classes = None
def classes():
    global _classes
    if _classes is None:
        _classes = set()
        for d, _, fs in os.walk(os.path.join(ROOT, "src")):
            for f in fs:
                if f.endswith(".cs"):
                    text = open(os.path.join(d, f), encoding="utf-8", errors="ignore").read()
                    _classes.update(re.findall(r"\bclass\s+([A-Za-z0-9_]+)", text))
    return _classes

PAIR = re.compile(r"\(\s*([A-Za-z.]+)\s*,\s*(-?\d+)\s*\)")

def pairs(args):
    return [(n.split(".")[-1], int(w)) for n, w in PAIR.findall(args)]

def strip_comments(text):
    text = re.sub(r"/\*.*?\*/", "", text, flags=re.S)
    return re.sub(r"(?m)//.*$", "", text)

def lint_table(path, text, errors):
    name = os.path.basename(path)
    kind = ("mind" if name.startswith("MindAffinities") else
            "item" if name.startswith("ItemAffordances") else "thing")
    rows = re.findall(r"\bt\.(Add|AddBroad)<\s*([A-Za-z0-9_.]+)\s*>\s*\(([^;]*)\)\s*;", text)
    seen = {}
    for method, cls, args in rows:
        cls = cls.split(".")[-1]
        what = f"{cls}"
        if cls in seen: errors.append(f"{what}: written twice")
        seen[cls] = True
        if cls not in classes(): errors.append(f"{what}: no such class in src/")
        ps = pairs(args)
        names = [n for n, _ in ps]
        if len(set(names)) != len(names): errors.append(f"{what}: an aspect listed twice")
        vocab = AFFORDANCES if kind == "item" else ASPECTS
        for n, w in ps:
            if n not in vocab: errors.append(f"{what}: '{n}' is not {'an affordance' if kind == 'item' else 'an aspect'}")
        pos = [w for _, w in ps if w > 0]
        neg = [w for _, w in ps if w < 0]
        if any(w == 0 or w > 3 or w < -3 for _, w in ps): errors.append(f"{what}: a weight out of range")
        if kind == "mind":
            if any(w == -1 for w in neg): errors.append(f"{what}: an aversion is -2 or -3")
            if len(neg) > 2: errors.append(f"{what}: more than two aversions")
            if method == "AddBroad":
                if sum(pos) != 7: errors.append(f"{what}: a broad mind's positive weights sum to 7, not {sum(pos)}")
                if not 3 <= len(pos) <= 5: errors.append(f"{what}: a broad mind lists 3 to 5 aspects, not {len(pos)}")
                if pos.count(3) > 1: errors.append(f"{what}: a broad mind has at most one 3")
            else:
                if sum(pos) != 12: errors.append(f"{what}: positive weights sum to 12, not {sum(pos)}")
                if not 5 <= len(pos) <= 8: errors.append(f"{what}: lists 5 to 8 aspects, not {len(pos)}")
                if not 1 <= pos.count(3) <= 3: errors.append(f"{what}: one to three 3s, not {pos.count(3)}")
        elif kind == "thing":
            if method == "AddBroad": errors.append(f"{what}: AddBroad is for minds")
            if neg: errors.append(f"{what}: a thing has no negative weight")
            if not 2 <= len(ps) <= 4: errors.append(f"{what}: lists 2 to 4 aspects, not {len(ps)}")
            if ps and ps[0][1] != 3: errors.append(f"{what}: the first aspect weighs 3")
            if not 4 <= sum(pos) <= 8: errors.append(f"{what}: a whole of 4 to 8, not {sum(pos)}")
            if sum(1 for n in names if n in SPEECH) > 1: errors.append(f"{what}: more than one manner of speaking")
        else:
            if neg or len(ps) > 4: errors.append(f"{what}: zero to four affordances, each 1 to 3")
    return seen

def lint_tree(path, text, errors):
    made = len(re.findall(r"new\s+PlayerOption\s*\(", text))
    said = re.findall(r"\)\s*\.As\s*\(([^;]*?)\)\s*[,;)\n]", text)
    count = len(re.findall(r"\.As\s*\(", text))
    if count != made: errors.append(f"{made} PlayerOption(s) made and {count} .As(...) written")
    for args in re.findall(r"\.As\s*\(((?:\s*\(\s*[A-Za-z.]+\s*,\s*-?\d+\s*\)\s*,?)+)\)", text):
        ps = pairs(args)
        what = "As(" + ", ".join(f"{n} {w}" for n, w in ps) + ")"
        for n, w in ps:
            if n not in ASPECTS: errors.append(f"{what}: '{n}' is not an aspect")
            if not 1 <= w <= 3: errors.append(f"{what}: a reply's weights are 1 to 3")
        if not 2 <= len(ps) <= 3: errors.append(f"{what}: lists 2 or 3 aspects")
        if not 4 <= sum(w for _, w in ps) <= 6: errors.append(f"{what}: a whole of 4 to 6, not {sum(w for _, w in ps)}")
    return {}

def main(argv):
    expect = None
    if argv and argv[0] == "--expect":
        expect = [l.strip() for l in open(argv[1], encoding="utf-8") if l.strip()]
        argv = argv[2:]
    if not argv:
        print(__doc__); return 2
    bad = 0
    for path in argv:
        text = strip_comments(open(path, encoding="utf-8").read())
        errors = []
        if "new PlayerOption" in text and "/trees/" in path.replace("\\", "/"):
            seen = lint_tree(path, text, errors)
        else:
            seen = lint_table(path, text, errors)
            if expect is not None:
                for cls in expect:
                    if cls not in seen: errors.append(f"{cls}: expected a row, found none")
                for cls in seen:
                    if cls not in expect: errors.append(f"{cls}: a row for a class this part was not given")
        print(f"{path}: {len(seen)} row(s), {len(errors)} fault(s)")
        for e in errors: print("  ✗ " + e)
        bad += len(errors)
    return 1 if bad else 0

if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
