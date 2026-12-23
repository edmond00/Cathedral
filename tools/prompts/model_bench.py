"""Runs a candidate language model through the game's own requests, to compare it with the shipped one.

    python tools/prompts/model_bench.py NAME path/to/model.gguf --out DIR [--llama DIR] [--only STEPS]

Nothing here decides anything in play: since the fit tables (src/game/narrative/fit/) the model only
writes text, so what is measured is the text and its cost. The server is started the way the game
starts its own (LlamaServerManager.BuildServerArguments on a CPU install, as serve.sh), on PROMPT_PORT,
`--reasoning off` included: a template that opens a reasoning block by default (Gemma 4, Qwen3.5,
Granite) would otherwise spend the whole token budget thinking. Each request also carries
`chat_template_kwargs {"enable_thinking": false}`, for a template that reads that instead. A template
with no reasoning ignores both. template.json records, per model, whether the template reads the
flag, and the prompt it renders, so a template that still opens a block shows.

Steps, each resumable, each to its own file under DIR/NAME/:

  cases     cases.jsonl     the stratified final set of this harness (sets/final_dev.txt and
                            sets/final_heldout.txt: 69 recorded requests of every narration kind, in
                            their own, a swapped and a loosened persona), seeds 1 and 2, in the wording
                            the C# has NOW (prompt_lib.T_NOW) and the persona fields as the modus
                            mentis sources have them now
  halluc    halluc.jsonl    hallucination_probe.py's contexts (a locked door, a missing tool, a failed
                            act), seed 1000; score them with hallucination_probe.score
  chronicle chronicle.jsonl the chronicler's shipped prompts for the eight journals of
                            tools/journal/material/ (rendered by the game: --journal-prompts)
  timing    timing.jsonl    12 requests measured as the game meets them: the persona and the slot's
                            history already cached, then the request alone (timing.py's protocol)
  bench     bench.json      llama-bench pp512 / tg128 on every core

Nothing else may run on the machine during `timing` and `bench`.
"""
import argparse, json, os, signal, subprocess, sys, time, urllib.request

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(REPO, "tools", "journal"))
PORT = int(os.environ.get("PROMPT_PORT", "8092"))

import prompt_lib as P            # noqa: E402
import personas as PS             # noqa: E402

THINK_OFF = {"enable_thinking": False}


def post(path, body, timeout=900):
    req = urllib.request.Request(f"http://127.0.0.1:{PORT}{path}", json.dumps(body).encode(),
                                 {"Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=timeout) as resp:
        return json.load(resp)


def generate(messages, gbnf, seed, max_tokens=280, sampling=None):
    """prompt_lib.generate with the reasoning channel kept, should a template open one anyway."""
    body = dict(model="local", messages=messages, max_tokens=max_tokens, stream=False, cache_prompt=True,
                seed=seed, chat_template_kwargs=THINK_OFF,
                **(sampling or dict(top_k=12, temperature=0.7, top_p=0.95)))
    if gbnf:
        body["grammar"] = gbnf
    t0 = time.time()
    d = post("/v1/chat/completions", body)
    wall = time.time() - t0
    tm = d.get("timings", {})
    msg = d["choices"][0]["message"]
    return dict(text=msg.get("content") or "", reasoning=msg.get("reasoning_content"), wall=wall,
                finish=d["choices"][0].get("finish_reason"),
                prompt_tokens=d.get("usage", {}).get("prompt_tokens"),
                prompt_n=tm.get("prompt_n"), prompt_ms=tm.get("prompt_ms"),
                predicted_n=tm.get("predicted_n"), predicted_ms=tm.get("predicted_ms"))


def tokens(text):
    return len(post("/tokenize", {"content": text})["tokens"])


def start_server(llama, gguf, log):
    args = [os.path.join(llama, "llama-server"), "-m", gguf, "-c", "2048", "--port", str(PORT),
            "--cache-type-k", "f16", "--cache-type-v", "f16",
            "--repeat-penalty", "1.0", "--frequency-penalty", "0.2", "--dry-multiplier", "0.8", "-ngl", "0",
            "--reasoning", "off"]
    p = subprocess.Popen(args, stdout=open(log, "w"), stderr=subprocess.STDOUT, start_new_session=True)
    for _ in range(900):
        try:
            with urllib.request.urlopen(f"http://127.0.0.1:{PORT}/health", timeout=2) as r:
                if r.status == 200:
                    return p
        except Exception:
            pass
        if p.poll() is not None:
            raise SystemExit(f"llama-server died, see {log}")
        time.sleep(1)
    raise SystemExit("llama-server never became healthy")


def load_cases():
    mms = PS.load_modi_mentis()
    ids = []
    for f in ("final_dev.txt", "final_heldout.txt"):
        ids += [i for i in open(os.path.join(HERE, "sets", f)).read().replace("\n", ",").split(",") if i]
    allc = {c["id"]: c for c in (json.loads(l) for l in open(os.path.join(HERE, "cases.jsonl")) if l.strip())}
    out = []
    for i in ids:
        c = json.loads(json.dumps(allc[i]))
        pid = c["persona"]["id"]
        if pid in mms:                       # the persona as the source has it today
            m = mms[pid]
            c["persona"] = dict(id=pid, prompt=m["prompt"], reminder2=m["reminder2"], style=m["style"])
        out.append(c)
    return out


def request_for(case):
    r = dict(case["record"], _run=case["run"])
    persona = case["persona"]
    r["personaReminder2"] = persona.get("reminder2")
    r["styleInstruction"] = persona.get("style")
    msgs = P.messages_for(P.T_NOW, r, persona=persona["prompt"], prior=case.get("prior", []))
    return r, msgs


def done_keys(path, key):
    if not os.path.exists(path):
        return set()
    return {tuple(json.loads(l)[k] for k in key) for l in open(path) if l.strip()}


def check_template(out):
    """The prompt the template renders for one exchange, and whether it reads the thinking flag."""
    props = json.load(urllib.request.urlopen(f"http://127.0.0.1:{PORT}/props"))
    tpl = props.get("chat_template") or ""
    msgs = [dict(role="system", content="SYSTEM"), dict(role="user", content="USER")]
    rendered = post("/apply-template", dict(messages=msgs, chat_template_kwargs=THINK_OFF)).get("prompt")
    json.dump(dict(reads_enable_thinking="enable_thinking" in tpl, rendered=rendered,
                   model_path=props.get("model_path"), chat_template=tpl),
              open(os.path.join(out, "template.json"), "w"), indent=1)


def run_cases(name, out):
    path = os.path.join(out, "cases.jsonl")
    done = done_keys(path, ("case", "seed"))
    with open(path, "a") as fo:
        for i, c in enumerate(load_cases()):
            r, msgs = request_for(c)
            utoks = None
            for seed in (1, 2):
                if (c["id"], seed) in done:
                    continue
                if utoks is None:
                    utoks = tokens(msgs[-1]["content"])
                g = generate(msgs, P.grammar(r), seed)
                text = g.pop("text")
                if r["kind"] in ("DialogueReplica", "Speaking"):
                    text = P.strip_frame(text, r.get("addressee"))
                fo.write(json.dumps(dict(model=name, case=c["id"], seed=seed, kind=r["kind"], text=text,
                                         user_tokens=utoks, prompt=msgs[-1]["content"], **g)) + "\n")
                fo.flush()
            print(f"[cases] {name} {i + 1} {c['id']}", flush=True)


def run_halluc(name, out):
    import hallucination_probe as H
    path = os.path.join(out, "halluc.jsonl")
    done = done_keys(path, ("context", "persona", "seed"))
    with open(path, "a") as fo:
        for cid, verb, kind, neutral, pids, place in H.contexts(H.VARIANTS["base"]):
            for pid in pids:
                seed = 1000
                if (cid, pid, seed) in done:
                    continue
                r = H.record(kind, neutral, H.MMS[pid], place)
                msgs = r["history"] + [{"role": "user", "content": P.build_prompt(P.T_NOW, r)}]
                g = generate(msgs, P.grammar(r), seed)
                fo.write(json.dumps(dict(model=name, variant="base", context=cid, verb=verb, kind=kind, persona=pid,
                                         seed=seed, neutral=neutral, output=g["text"], wall=g["wall"],
                                         reasoning=g["reasoning"])) + "\n")
                fo.flush()
    print(f"[halluc] {name} done", flush=True)


def run_chronicle(name, out, prompts):
    import journal_lib as J
    path = os.path.join(out, "chronicle.jsonl")
    done = done_keys(path, ("source", "group"))
    rows = [json.loads(l) for l in open(prompts, encoding="utf-8")]
    rows = [r for r in rows if r["variant"] == "shipped" and r["grouping"] == "visit"]
    with open(path, "a") as fo:
        for r in rows:
            if (r["source"], r["group"]) in done:
                continue
            user = "\n".join(l for l in r["user"].split("\n") if "{MEMORY}" not in l)
            msgs = [dict(role="system", content=r["system"]), dict(role="user", content=user)]
            g = generate(msgs, None, 7, max_tokens=r["max_tokens"], sampling=J.SAMPLING)
            fo.write(json.dumps(dict(r, model=name, sent_user=user, raw=g["text"], output=J.clean(g["text"]),
                                     **{k: v for k, v in g.items() if k != "text"})) + "\n")
            fo.flush()
    print(f"[chronicle] {name} done", flush=True)


def run_timing(name, out):
    path = os.path.join(out, "timing.jsonl")
    if os.path.exists(path) and sum(1 for _ in open(path)) >= 12:
        return
    pick = [c for c in load_cases() if c["split"] == "dev"][::4][:12]
    with open(path, "w") as fo:
        for c in pick:
            r, msgs = request_for(c)
            # what the game has cached by the time it asks: the persona and the slot's history
            post("/v1/chat/completions", dict(model="local", messages=msgs[:-1] + [dict(role="user", content=".")],
                                              max_tokens=1, stream=False, cache_prompt=True, seed=1,
                                              chat_template_kwargs=THINK_OFF))
            g = generate(msgs, P.grammar(r), 51)
            g.pop("text")
            fo.write(json.dumps(dict(model=name, case=c["id"], kind=r["kind"],
                                     user_tokens=tokens(msgs[-1]["content"]), **g)) + "\n")
            fo.flush()
    print(f"[timing] {name} done", flush=True)


def run_bench(name, llama, gguf, out):
    path = os.path.join(out, "bench.json")
    if os.path.exists(path) and os.path.getsize(path) > 0:
        return
    res = subprocess.run([os.path.join(llama, "llama-bench"), "-m", gguf, "-p", "512", "-n", "128", "-r", "2",
                          "-o", "json"], capture_output=True, text=True)
    open(path, "w").write(res.stdout)
    print(f"[bench] {name} done", flush=True)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("name")
    ap.add_argument("gguf")
    ap.add_argument("--out", required=True)
    ap.add_argument("--llama", default=os.path.join(REPO, "models", "llama-linux"))
    ap.add_argument("--journal-prompts", help="the game's --journal-prompts output, for the chronicle step")
    ap.add_argument("--only", default="cases,halluc,chronicle,timing,bench")
    a = ap.parse_args()
    out = os.path.join(a.out, a.name)
    os.makedirs(out, exist_ok=True)
    steps = a.only.split(",")
    if set(steps) & {"cases", "halluc", "chronicle", "timing"}:
        p = start_server(a.llama, a.gguf, os.path.join(out, "server.log"))
        try:
            check_template(out)
            if "cases" in steps:
                run_cases(a.name, out)
            if "halluc" in steps:
                run_halluc(a.name, out)
            if "chronicle" in steps and a.journal_prompts:
                run_chronicle(a.name, out, a.journal_prompts)
            if "timing" in steps:
                run_timing(a.name, out)
        finally:
            os.killpg(p.pid, signal.SIGTERM)
            p.wait()
    if "bench" in steps:
        run_bench(a.name, a.llama, a.gguf, out)


if __name__ == "__main__":
    main()
