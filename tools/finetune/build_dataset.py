"""Turns the recorded requests into the prompt sets the rest of the kit works from.

    python tools/finetune/build_dataset.py [--per-line 3] [--eval 360]

Reads
  corpus/out/*.jsonl                       playground playthroughs (corpus/make_scripts.py), with
                                           corpus/runs.tsv saying which location type each one was
  ../prompts/cases.jsonl                   the 143 requests recorded on the real model (held-out runs)
Writes
  data/train_prompts.jsonl                 prompt records to make targets for and train on
  data/eval_prompts.jsonl                  never trained on: held-out location types, a share of
                                           personas never seen in training, every kind
  data/eval_real.jsonl                     the recorded held-out playthroughs (the person
                                           experiment's held-out set), with today's persona fields
  data/stats.txt

A record: id, split, kind, neutral, place, other, forced_prefix, loc_type, source,
persona {id, name, prompt, reminder2, style}, seen_persona (eval only).

Each distinct line (kind + neutral text) is asked of `per-line` minds able to voice that kind in the
game (ftlib.VOICES): the one that spoke it in the playthrough, then the least used so far, so the
catalogue is covered evenly rather than by whichever minds the kits happened to hold. The prompts are
rebuilt with ftlib.messages, and a mirror check compares the rebuilt user message with the one the
game recorded: a mismatch means prompt_lib has drifted from the C# source and nothing here can be
trusted until it is fixed.
"""
import argparse, collections, glob, hashlib, json, os, random, sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import ftlib as F    # noqa: E402

# Location types never trained on: one of each family (wild, cold, hot, farmland, settlement, holy, ruin).
EVAL_TYPES = {"coast", "snowfield", "canyon", "rice paddy", "townlet", "monastery", "wreck"}
HELDOUT_PERSONA_SHARE = 0.12


def stable(s):
    return int(hashlib.sha1(s.encode()).hexdigest()[:8], 16)


def identify(r, mms):
    for mid, m in mms.items():
        if (m.get("reminder2") or None) == (r.get("personaReminder2") or None) and \
           (m.get("style") or None) == (r.get("styleInstruction") or None):
            return mid
    return None


def persona_of(m):
    return dict(id=m["id"], name=m.get("name"), prompt=m["prompt"], reminder2=m.get("reminder2"), style=m.get("style"))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--per-line", type=int, default=3)
    ap.add_argument("--eval", type=int, default=360)
    a = ap.parse_args()
    mms = F.load_personas()
    heldout_personas = {m for m in mms if stable("persona:" + m) % 1000 < HELDOUT_PERSONA_SHARE * 1000}

    loc = {}
    runs = os.path.join(HERE, "corpus", "runs.tsv")
    for line in open(runs):
        name, flags = line.rstrip("\n").split("\t")
        loc[name] = flags.split('--location-type "')[1].split('"')[0]

    lines, mirror_bad, mirror_n = {}, [], 0
    for path in sorted(glob.glob(os.path.join(HERE, "corpus", "out", "*.jsonl"))):
        name = os.path.basename(path)[:-6]
        for r in F.read_jsonl(path):
            if r["kind"] not in F.KINDS or not r.get("neutralText"):
                continue
            src = identify(r, mms)
            p = dict(kind=r["kind"], neutral=r["neutralText"].strip(), place=r.get("place") or "",
                     other=r.get("observedOther"), forced_prefix=r.get("forcedPrefix"),
                     loc_type=loc.get(name, "?"), source="corpus", source_persona=src)
            if src and r.get("prompt"):
                mirror_n += 1
                built = F.messages(dict(p, persona=persona_of(mms[src])), "full")[1]["content"]
                if built != r["prompt"]:
                    mirror_bad.append((r["prompt"], built))
            key = (p["kind"], p["neutral"])
            lines.setdefault(key, p)

    # split lines: held-out location types go to eval
    rng = random.Random(20261206)
    keys = sorted(lines)
    rng.shuffle(keys)
    use = collections.Counter()
    train, evalp = [], []
    by_kind = collections.defaultdict(list)
    for k in keys:
        by_kind[lines[k]["kind"]].append(k)

    def pick(p, n, allow):
        pool = [m for m in mms if set(mms[m]["functions"]) & F.VOICES[p["kind"]] and allow(m)]
        chosen = []
        if p.get("source_persona") in pool:
            chosen.append(p["source_persona"])
        for m in sorted(pool, key=lambda m: (use[m], stable(m + p["neutral"]))):
            if len(chosen) >= n:
                break
            if m not in chosen:
                chosen.append(m)
        for m in chosen:
            use[m] += 1
        return chosen

    eval_quota = collections.Counter()
    per_kind_eval = {k: max(20, a.eval * len(v) // max(1, len(keys))) for k, v in by_kind.items()}
    for k in keys:
        p = lines[k]
        is_eval = p["loc_type"] in EVAL_TYPES
        if is_eval:
            if eval_quota[p["kind"]] >= per_kind_eval[p["kind"]]:
                continue
            eval_quota[p["kind"]] += 1
            # one mind per eval line, a share of them never seen in training
            unseen = stable(p["neutral"]) % 3 == 0
            ms = pick(p, 1, (lambda m: m in heldout_personas) if unseen else (lambda m: m not in heldout_personas))
            if not ms:
                ms = pick(p, 1, lambda m: True)
            for m in ms:
                evalp.append(dict(p, persona=persona_of(mms[m]), split="eval", seen_persona=m not in heldout_personas))
        else:
            for m in pick(p, a.per_line, lambda m: m not in heldout_personas):
                train.append(dict(p, persona=persona_of(mms[m]), split="train"))
    for i, r in enumerate(train):
        r["id"] = f"t{i:05d}"
    for i, r in enumerate(evalp):
        r["id"] = f"e{i:04d}"

    # the real recorded held-out runs, with today's persona fields
    real = []
    for c in F.read_jsonl(os.path.join(F.ROOT, "tools", "prompts", "cases.jsonl")):
        r = c["record"]
        if c["split"] != "heldout" or c["variant"] == "loose" or r["kind"] not in F.KINDS:
            continue
        m = mms.get(c["persona"]["id"])
        if not m:
            continue
        real.append(dict(id="r" + c["id"].replace(":", "_"), split="eval_real", kind=r["kind"],
                         neutral=r["neutralText"], place=r.get("place") or "", other=r.get("observedOther"),
                         forced_prefix=r.get("forcedPrefix"), loc_type=c["run"], source="recorded",
                         persona=persona_of(m), seen_persona=m["id"] not in heldout_personas))

    out = os.path.join(HERE, "data")
    F.write_jsonl(os.path.join(out, "train_prompts.jsonl"), train)
    F.write_jsonl(os.path.join(out, "eval_prompts.jsonl"), evalp)
    F.write_jsonl(os.path.join(out, "eval_real.jsonl"), real)
    st = [f"distinct lines {len(lines)}; train prompts {len(train)}; eval {len(evalp)}; eval_real {len(real)}",
          f"mirror check: {mirror_n - len(mirror_bad)}/{mirror_n} rebuilt user messages identical to the game's",
          f"personas: {len(mms)} ({len(heldout_personas)} held out of training); used in train {len({r['persona']['id'] for r in train})}",
          "train by kind: " + str(dict(collections.Counter(r['kind'] for r in train))),
          "eval by kind: " + str(dict(collections.Counter(r['kind'] for r in evalp))),
          "eval unseen personas: " + str(sum(not r['seen_persona'] for r in evalp)),
          "train location types: " + str(len({r['loc_type'] for r in train})),
          "eval location types: " + ", ".join(sorted({r['loc_type'] for r in evalp}))]
    open(os.path.join(out, "stats.txt"), "w").write("\n".join(st) + "\n")
    print("\n".join(st))
    if mirror_bad:
        print("\nMIRROR MISMATCH, first one:\n--- game\n" + mirror_bad[0][0] + "\n--- rebuilt\n" + mirror_bad[0][1])
        sys.exit(1)


if __name__ == "__main__":
    main()
