"""The evaluation: blind scores and mechanical numbers per system, with paired comparisons.

    python tools/finetune/analyze.py --scored data/scored_eval.jsonl --samples data/eval_samples.jsonl \
        --prompts data/eval_prompts.jsonl data/eval_real.jsonl [--ref base/full] [--json results.json]

A system is `label/format` (base/full, lora_full/full, lora_short/short, base/short …). For each
criterion of the mm-judge rubric, its mean per system; then, against --ref, the paired difference
over prompts (each prompt's mean over its seeds, the same prompts on both sides) with a 95% bootstrap
interval: a difference whose interval holds 0 is not a difference. Broken down by kind, by eval set
(held-out location types / recorded playthroughs), and by persona seen or unseen in training.

The mechanical numbers come from every sample, judged or not: share failing each check, content
words kept, 4-grams copied from the line, words, prompt tokens, and — from a sequential timing
run (generate.py -j 1 on CPU) — wall time per request.
"""
import argparse, collections, json, os, random, sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import ftlib as F    # noqa: E402

CRIT = ["F", "I", "K", "P", "C", "R", "Q"]


def mean(xs):
    xs = [x for x in xs if x is not None]
    return sum(xs) / len(xs) if xs else None


def boot(d, n=4000):
    rng = random.Random(1)
    ms = sorted(sum(rng.choice(d) for _ in d) / len(d) for _ in range(n))
    return ms[int(.025 * n)], ms[int(.975 * n)]


def table(rows, systems, ref, title, out):
    print(f"\n== {title}")
    print(f"{'system':22} {'n':>4} " + " ".join(f"{c:>5}" for c in CRIT) + "   F=0  ok")
    g = {}
    for s in systems:
        rs = [r for r in rows if r["sys"] == s]
        if not rs:
            continue
        m = {c: mean([r[c] for r in rs]) for c in CRIT}
        m["F0"] = mean([int(r["F"] == 0) for r in rs])
        m["ok"] = mean([int(r["F"] == 2 and r["I"] == 2 and r["K"] == 2 and r["P"] >= 1) for r in rs])
        g[s] = dict(n=len(rs), **m)
        print(f"{s:22} {len(rs):4} " + " ".join(f"{m[c]:5.2f}" if m[c] is not None else "    -" for c in CRIT)
              + f"  {100 * m['F0']:3.0f}% {100 * m['ok']:3.0f}%")
    for s in systems:
        if s == ref or s not in g:
            continue
        line = []
        for c in CRIT + ["F0", "ok"]:
            per = collections.defaultdict(lambda: collections.defaultdict(list))
            for r in rows:
                if r["sys"] in (s, ref):
                    v = r[c] if c in CRIT else (int(r["F"] == 0) if c == "F0" else
                                                int(r["F"] == 2 and r["I"] == 2 and r["K"] == 2 and r["P"] >= 1))
                    if v is not None:
                        per[r["id"]][r["sys"]].append(v)
            d = [mean(x[s]) - mean(x[ref]) for x in per.values() if s in x and ref in x]
            if len(d) < 5:
                continue
            lo, hi = boot(d)
            g[s].setdefault("diff", {})[c] = dict(d=mean(d), lo=lo, hi=hi, n=len(d))
            line.append(f"{c}{mean(d):+.2f}{'*' if lo > 0 or hi < 0 else ''}")
        print(f"   {s} − {ref}: " + " ".join(line))
    out[title] = g


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--scored", required=True)
    ap.add_argument("--samples", nargs="+", required=True)
    ap.add_argument("--prompts", nargs="+", required=True)
    ap.add_argument("--timing", nargs="*", default=[])
    ap.add_argument("--ref", default="base/full")
    ap.add_argument("--json")
    a = ap.parse_args()
    prompts = {p["id"]: p for f in a.prompts for p in F.read_jsonl(f)}
    rows = []
    for s in F.read_jsonl(a.scored):
        p = prompts[s["id"]]
        rows.append(dict(s, sys=f"{s['label']}/{s['format']}", kind=p["kind"], set=p["split"],
                         seen=p.get("seen_persona", True)))
    systems = sorted({r["sys"] for r in rows}, key=lambda s: (s != a.ref, s))
    out = {}
    table(rows, systems, a.ref, "all", out)
    for st in sorted({r["set"] for r in rows}):
        table([r for r in rows if r["set"] == st], systems, a.ref, f"set {st}", out)
    for k in F.KINDS:
        table([r for r in rows if r["kind"] == k], systems, a.ref, f"kind {k}", out)
    table([r for r in rows if not r["seen"]], systems, a.ref, "personas unseen in training", out)

    print("\n== mechanical (every sample)")
    samples = [s for f in a.samples for s in F.read_jsonl(f)]
    mech = {}
    for s in sorted({f"{x['label']}/{x['format']}" for x in samples}):
        xs = [x for x in samples if f"{x['label']}/{x['format']}" == s]
        fails = collections.Counter(f for x in xs for f in x["checks"]["fails"])
        m = dict(n=len(xs), any_fail=mean([int(bool(x["checks"]["fails"])) for x in xs]),
                 recall=mean([x["checks"]["recall"] for x in xs]), parrot=mean([x["checks"]["parrot"] for x in xs]),
                 words=mean([x["checks"]["words"] for x in xs]), prompt_tokens=mean([x.get("prompt_tokens") for x in xs]),
                 fails={k: v / len(xs) for k, v in fails.most_common()})
        mech[s] = m
        print(f"{s:22} n={m['n']:4} fail={100 * m['any_fail']:3.0f}% recall={m['recall']:.2f} parrot={m['parrot']:.2f} "
              f"words={m['words']:.0f} prompt_tok={m['prompt_tokens'] or 0:.0f}  "
              + " ".join(f"{k}={100 * v:.0f}%" for k, v in list(m["fails"].items())[:5]))
    out["mechanical"] = mech
    if a.timing:
        print("\n== timing (sequential)")
        ts = [t for f in a.timing for t in F.read_jsonl(f)]
        tim = {}
        for s in sorted({f"{x['label']}/{x['format']}" for x in ts}):
            xs = [x for x in ts if f"{x['label']}/{x['format']}" == s]
            tim[s] = dict(n=len(xs), wall=mean([x["wall"] for x in xs]), prompt_n=mean([x.get("prompt_n") for x in xs]),
                          prompt_ms=mean([x.get("prompt_ms") for x in xs]), predicted_n=mean([x.get("predicted_n") for x in xs]))
            print(f"{s:22} wall {tim[s]['wall']:.2f}s  prompt {tim[s]['prompt_n'] or 0:.0f} tok in {tim[s]['prompt_ms'] or 0:.0f} ms"
                  f"  generated {tim[s]['predicted_n'] or 0:.0f}")
        out["timing"] = tim
    if a.json:
        json.dump(out, open(a.json, "w"), indent=1)


if __name__ == "__main__":
    main()
