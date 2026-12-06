"""Chooses one target answer per training prompt from the judged candidates, and writes the training
files in both formats.

    python tools/finetune/select_targets.py --scored data/scored_targets.jsonl \
        --cands data/cand_base.jsonl data/cand_teacher.jsonl [--min-score 11]

The bar (every criterion of the mm-judge rubric): F2, I2, K2 — nothing invented, nothing lost, the
kind's task done — and P>=1, R>=1, Q>=1, and still passing the mechanical checks. Among those the best
by P, then Q, R, C. A prompt with none takes the scorer's gold answer (G line) when there is one that
passes the mechanical checks; otherwise it is dropped — a prompt with no good answer teaches nothing.

Writes
  data/sft_full.jsonl, data/sft_short.jsonl   {"id", "messages": [system, user, assistant]}
  data/dpo_full.jsonl, data/dpo_short.jsonl   {"id", "prompt": [system, user], "chosen", "rejected"}
                                              rejected = a judged candidate with F0, I0, K0 or P0
  data/targets.jsonl                          {"id", "text", "from": label or "gold", score}
The same target goes to both formats: the formats differ in what the model is told, not in what it
should write.
"""
import argparse, collections, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import ftlib as F    # noqa: E402


def score(s):
    return s["F"] + s["I"] + s["K"] + s["P"] + s["R"] + s["Q"] + (s["C"] or 0)


def ok(s):
    return s["F"] == 2 and s["I"] == 2 and s["K"] == 2 and min(s["P"], s["R"], s["Q"]) >= 1


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--prompts", default=os.path.join(HERE, "data", "train_prompts.jsonl"))
    ap.add_argument("--scored", required=True)
    ap.add_argument("--cands", nargs="+", required=True)
    ap.add_argument("--gold")
    a = ap.parse_args()
    prompts = {p["id"]: p for p in F.read_jsonl(a.prompts)}
    text = {(c["id"], c["label"], c["format"], c["seed"]): c["text"] for f in a.cands for c in F.read_jsonl(f)}
    scored = collections.defaultdict(list)
    for s in F.read_jsonl(a.scored):
        s["text"] = text.get((s["id"], s["label"], s["format"], s["seed"]))
        if s["text"]:
            scored[s["id"]].append(s)
    gold_path = a.gold or a.scored.replace(".jsonl", "") + ".gold.jsonl"
    gold = {g["id"]: g["text"] for g in F.read_jsonl(gold_path)} if os.path.exists(gold_path) else {}

    targets, dpo, why = [], [], collections.Counter()
    for pid, p in prompts.items():
        ss = scored.get(pid, [])
        good = [s for s in ss if ok(s) and F.passes(p, s["text"])]
        if good:
            best = max(good, key=lambda s: (s["P"], s["Q"], s["R"], s["C"] or 0, -len(s["text"])))
            t = dict(id=pid, text=best["text"], **{"from": best["label"]}, score=score(best))
            why[best["label"]] += 1
        elif pid in gold and F.passes(p, gold[pid]):
            t = dict(id=pid, text=gold[pid], **{"from": "gold"}, score=None)
            why["gold"] += 1
        else:
            why["dropped" if ss else "unjudged"] += 1
            continue
        targets.append(t)
        bad = [s for s in ss if min(s["F"], s["I"], s["K"], s["P"]) == 0 and s["text"] != t["text"]]
        if bad:
            worst = min(bad, key=score)
            dpo.append((p, t["text"], worst["text"]))

    out = os.path.join(HERE, "data")
    F.write_jsonl(os.path.join(out, "targets.jsonl"), targets)
    for fmt in F.FORMATS:
        F.write_jsonl(os.path.join(out, f"sft_{fmt}.jsonl"),
                      [dict(id=t["id"], messages=F.messages(prompts[t["id"]], fmt)
                            + [{"role": "assistant", "content": t["text"]}]) for t in targets])
        F.write_jsonl(os.path.join(out, f"dpo_{fmt}.jsonl"),
                      [dict(id=p["id"], prompt=F.messages(p, fmt), chosen=c, rejected=r) for p, c, r in dpo])
    print(f"{len(targets)} targets from {len(prompts)} prompts: {dict(why)}; {len(dpo)} preference pairs")
    print("by kind:", dict(collections.Counter(prompts[t['id']]['kind'] for t in targets)))


if __name__ == "__main__":
    main()
