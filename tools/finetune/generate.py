"""Samples answers for prompt records from a llama-server (OpenAI-compatible chat endpoint).

    python tools/finetune/generate.py --prompts data/train_prompts.jsonl --out data/cand_base.jsonl \
        --label base --n 4 --temperature 0.9 [--format full] [--url http://127.0.0.1:8092] [-j 16]

Used three ways:
  * candidates for the targets: the shipped model at a higher temperature (--label base) and a larger
    teacher (--label teacher, e.g. Qwen2.5-32B-Instruct GGUF on the GPU), several each;
  * the evaluation: base or base + LoRA at the game's own settings (--game-settings: top_k 12,
    temperature 0.7, top_p 0.95; frequency/DRY penalties live on the server command line, see
    serve.sh), one or two seeds, either format;
  * timing: -j 1 against a one-slot CPU server (serve.sh, NP=1) records prompt tokens and wall time
    per request, as a player waits for them.

Every request carries the game's grammar (forced "I " / "I will " opening, no quotes) unless
--no-grammar. Resumable: rows already in --out (same id, label, format, seed) are skipped.
Each row: id, label, format, seed, text, prompt_tokens, predicted_n, wall, checks (ftlib.checks).
"""
import argparse, concurrent.futures as cf, json, os, sys, threading, time, urllib.request

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import ftlib as F    # noqa: E402


def post(url, body, timeout=600):
    req = urllib.request.Request(url, json.dumps(body).encode(), {"Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=timeout) as r:
        return json.load(r)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--prompts", required=True)
    ap.add_argument("--out", required=True)
    ap.add_argument("--label", required=True)
    ap.add_argument("--format", default="full", choices=F.FORMATS)
    ap.add_argument("--n", type=int, default=1, help="samples per prompt (seeds 1..n)")
    ap.add_argument("--temperature", type=float, default=0.9)
    ap.add_argument("--game-settings", action="store_true", help="top_k 12, temp 0.7, top_p 0.95")
    ap.add_argument("--no-grammar", action="store_true")
    ap.add_argument("--url", default=os.environ.get("LLM_URL", "http://127.0.0.1:8092"))
    ap.add_argument("-j", type=int, default=16)
    ap.add_argument("--limit", type=int)
    a = ap.parse_args()

    prompts = F.read_jsonl(a.prompts)[: a.limit]
    done = set()
    if os.path.exists(a.out):
        done = {(r["id"], r["label"], r["format"], r["seed"]) for r in F.read_jsonl(a.out)}
    jobs = [(p, s) for p in prompts for s in range(1, a.n + 1) if (p["id"], a.label, a.format, s) not in done]
    print(f"{len(jobs)} requests ({len(done)} already done)", flush=True)
    lock = threading.Lock()
    fo = open(a.out, "a", encoding="utf-8")

    def one(job):
        p, seed = job
        body = dict(model="local", messages=F.messages(p, a.format), max_tokens=200, stream=False,
                    cache_prompt=True, seed=seed)
        if a.game_settings:
            body.update(top_k=12, temperature=0.7, top_p=0.95)
        else:
            body.update(top_k=40, temperature=a.temperature, top_p=0.95)
        if not a.no_grammar:
            body["grammar"] = F.grammar(p)
        for attempt in range(5):
            try:
                t0 = time.time()
                d = post(a.url.rstrip("/") + "/v1/chat/completions", body)
                break
            except Exception as e:      # a busy or restarting server
                if attempt == 4:
                    print("failed", p["id"], e, file=sys.stderr)
                    return
                time.sleep(2 * (attempt + 1))
        text = d["choices"][0]["message"]["content"].strip()
        tm = d.get("timings", {})
        row = dict(id=p["id"], label=a.label, format=a.format, seed=seed, text=text,
                   prompt_tokens=d.get("usage", {}).get("prompt_tokens"), prompt_n=tm.get("prompt_n"),
                   prompt_ms=tm.get("prompt_ms"), predicted_n=tm.get("predicted_n"),
                   predicted_ms=tm.get("predicted_ms"), wall=round(time.time() - t0, 3),
                   checks=F.checks(p, text))
        with lock:
            fo.write(json.dumps(row, ensure_ascii=False) + "\n")
            fo.flush()

    t0 = time.time()
    with cf.ThreadPoolExecutor(a.j) as ex:
        for i, _ in enumerate(ex.map(one, jobs), 1):
            if i % 200 == 0:
                print(f"{i}/{len(jobs)}  {i / (time.time() - t0):.1f} req/s", flush=True)
    print("done", len(jobs), f"in {time.time() - t0:.0f}s")


if __name__ == "__main__":
    main()
