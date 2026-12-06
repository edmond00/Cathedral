"""Blind sheets for the Claude sessions that judge answers, and the merge of their score lines.
The rubric and the procedure are the `mm-judge` skill (.claude/skills/mm-judge/SKILL.md).

    # targets: several candidates per prompt, mechanically pre-filtered, sources hidden
    python tools/finetune/judge.py sheet --mode targets --prompts data/train_prompts.jsonl \
        --cands data/cand_base.jsonl data/cand_teacher.jsonl --out sheets/targets/t --per-sheet 40

    # evaluation: every system's answers to a case side by side, systems hidden
    python tools/finetune/judge.py sheet --mode eval --prompts data/eval_prompts.jsonl \
        --cands data/eval_samples.jsonl --out sheets/eval/e --per-sheet 30

    python tools/finetune/judge.py merge --key sheets/targets/t.key.json \
        --scores sheets/targets/t*.scores.txt --out data/scored_targets.jsonl

A sheet is plain text: per prompt a header (kind, persona, reminder, style, place, person observed,
the neutral line IN:), then one line per answer `A1234: <text>`. A scorer writes one score line per
answer to `<sheet>.scores.txt`:
    A1234 F2 I2 K2 P1 C1 R2 Q2 | facts
and in target mode, when no answer reaches the bar, a gold answer of its own:
    G t00012 | I ...
The key file maps answer ids back to (prompt id, label, format, seed); the scorers never see it.
"""
import argparse, collections, glob, json, os, random, re, sys, textwrap

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import ftlib as F    # noqa: E402


def header(p, i):
    per = p["persona"]
    bits = [f"kind={p['kind']}", f"persona={per.get('name') or per['id']}"]
    if per.get("reminder2"):
        bits.append(f"reminder={per['reminder2']!r}")
    if per.get("style"):
        bits.append(f"style={per['style']!r}")
    if p.get("place"):
        bits.append(f"place={p['place']!r}")
    if p.get("other"):
        bits.append(f"observed={p['other']!r}")
    return f"## {p['id']} #{i}\n  " + "  ".join(bits) + "\n  IN: " + p["neutral"]


def sheet(a):
    prompts = {p["id"]: p for f in a.prompts for p in F.read_jsonl(f)}
    by = collections.defaultdict(list)
    for f in a.cands:
        for c in F.read_jsonl(f):
            if c["id"] in prompts:
                by[c["id"]].append(c)
    rng = random.Random(a.seed)
    if a.mode == "targets":
        for pid, cs in list(by.items()):
            seen, keep = set(), []
            # passing candidates first, teacher and base interleaved by the shuffle
            rng.shuffle(cs)
            cs.sort(key=lambda c: len(c["checks"]["fails"]))
            for c in cs:
                t = c["text"].strip()
                if t.lower() in seen or (c["checks"]["fails"] and len(keep) >= 2):
                    continue
                seen.add(t.lower())
                keep.append(c)
                if len(keep) >= a.max_per_prompt:
                    break
            by[pid] = keep
    order = sorted(by)
    rng.shuffle(order)
    if a.limit:
        order = order[: a.limit]
    n_ans = sum(len(by[k]) for k in order)
    ids = rng.sample(range(1000, 99999), n_ans)
    key, k = {}, 0
    nsheets = max(1, -(-len(order) // a.per_sheet))
    parts = [[] for _ in range(nsheets)]
    for i, pid in enumerate(order):
        cs = by[pid][:]
        rng.shuffle(cs)
        block = [header(prompts[pid], i)]
        for c in cs:
            aid = f"A{ids[k]}"; k += 1
            key[aid] = dict(id=pid, label=c["label"], format=c["format"], seed=c["seed"])
            block.append(textwrap.fill(f"{aid}: {c['text']}", 110, initial_indent="  ", subsequent_indent="          "))
        parts[i // a.per_sheet].append("\n".join(block) + "\n")
    os.makedirs(os.path.dirname(os.path.abspath(a.out)), exist_ok=True)
    for j, p in enumerate(parts, 1):
        head = (f"# {a.mode} sheet {j}/{nsheets} — score every answer per the mm-judge skill"
                + (" (target mode: write a G line where no answer reaches the bar)" if a.mode == "targets" else "")
                + "\n\n")
        open(f"{a.out}{j:03d}.txt", "w", encoding="utf-8").write(head + "\n".join(p))
    json.dump(key, open(a.out + ".key.json", "w"), indent=0)
    print(f"{n_ans} answers for {len(order)} prompts in {nsheets} sheets: {a.out}001.txt …")


LINE = re.compile(r"^\s*(A\d{4,5})\s+F(\d)\s+I(\d)\s+K(\d)\s+P(\d)\s+C([01-])\s+R(\d)\s+Q(\d)\s*(?:\|\s*(.*))?$")
GOLD = re.compile(r"^\s*G\s+(\S+)\s*\|\s*(.+?)\s*$")


def merge(a):
    key = json.load(open(a.key))
    out, gold, seen = [], [], set()
    for p in sorted(set(x for pat in a.scores for x in glob.glob(pat))):
        for line in open(p, encoding="utf-8"):
            m = LINE.match(line)
            if m and m.group(1) in key and m.group(1) not in seen:
                seen.add(m.group(1))
                f, i, kk, pp, c, r, q = m.group(2, 3, 4, 5, 6, 7, 8)
                out.append(dict(key[m.group(1)], aid=m.group(1), F=int(f), I=int(i), K=int(kk), P=int(pp),
                                C=None if c == "-" else int(c), R=int(r), Q=int(q), facts=(m.group(9) or "").strip()))
                continue
            g = GOLD.match(line)
            if g:
                gold.append(dict(id=g.group(1), text=g.group(2), sheet=os.path.basename(p)))
    F.write_jsonl(a.out, out)
    if gold:
        F.write_jsonl(a.out.replace(".jsonl", "") + ".gold.jsonl", gold)
    print(f"{len(out)} scored, {len(set(key) - seen)} missing, {len(gold)} gold answers")


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    sp = ap.add_subparsers(dest="cmd", required=True)
    s1 = sp.add_parser("sheet")
    s1.add_argument("--mode", choices=["targets", "eval"], required=True)
    s1.add_argument("--prompts", nargs="+", required=True)
    s1.add_argument("--cands", nargs="+", required=True)
    s1.add_argument("--out", required=True)
    s1.add_argument("--per-sheet", type=int, default=40)
    s1.add_argument("--max-per-prompt", type=int, default=4)
    s1.add_argument("--limit", type=int)
    s1.add_argument("--seed", type=int, default=7)
    s2 = sp.add_parser("merge")
    s2.add_argument("--key", required=True)
    s2.add_argument("--scores", nargs="+", required=True)
    s2.add_argument("--out", required=True)
    a = ap.parse_args()
    sheet(a) if a.cmd == "sheet" else merge(a)
