# Fine-tuning the modus mentis voice — the kit

A LoRA adapter on the shipped model (Qwen2.5-3B-Instruct, the game's `models/model.gguf` at
Q4_K_M) for the five narration kinds a modus mentis rewrites: Observation, Reasoning, Action, Outcome,
Emotion. Two adapters are trained from the same targets:

| adapter | trained on | the question it answers |
|---|---|---|
| `lora_full` | the game's prompts as they are (`ftlib.messages(p, "full")`) | does training improve the rewrites the game already asks for? |
| `lora_short` | the same requests with the explanations left out (`"short"`) | can the instructions be learned instead of read, so every request is shorter and faster? |

Nothing in the game changes until the evaluation says so. Shipping an adapter would then be: the
`.gguf` adapter next to the model, `--lora` on the server's command line (`LlamaServerManager`), and —
for the short format — the prompt builders in `PersonaRewriter` changed to match `ftlib.messages(…,
"short")`.

**Licence.** Qwen2.5-3B-Instruct is under the Qwen Research License, not Apache-2.0 (unlike the 0.5B,
1.5B, 7B, 14B and 32B). Read it before shipping a model derived from it in a game that is sold; the
teacher used here (32B) is Apache-2.0.

## The pipeline

```
 game (--playground --record-rewrites)        corpus/        ~50 real requests per playthrough
        │
 build_dataset.py ───────────────────────────▶ data/train_prompts.jsonl   eval_prompts.jsonl   eval_real.jsonl
        │                                         (each line × 3 minds)   (held-out places,     (recorded on the
        │                                                                   unseen minds)         real model)
 generate.py  base ×4, teacher ×2  [GPU]  ───▶ data/cand_base.jsonl  cand_teacher.jsonl
        │                                        (each with ftlib.checks)
 judge.py sheet --mode targets ──────────────▶ sheets/targets/t001.txt …
        │
 Claude sessions, mm-judge skill  ───────────▶ t001.scores.txt …  (score lines, G lines)
        │
 judge.py merge → select_targets.py ─────────▶ data/sft_full.jsonl  sft_short.jsonl  dpo_*.jsonl
        │
 train_lora.py  [GPU]  ──────────────────────▶ runs/lora_full/adapter.gguf   runs/lora_short/adapter.gguf
        │
 generate.py --game-settings  [GPU]  ────────▶ data/eval_samples.jsonl  (base/full, base/short, lora_full/full, lora_short/short)
 generate.py -j 1  [CPU]  ───────────────────▶ data/timing.jsonl
        │
 judge.py sheet --mode eval → Claude sessions → judge.py merge → analyze.py
```

## 0. The corpus (any Linux machine, no GPU) — done once, extendable

`--record-rewrites <file>` (a debug flag, `Config.Debug.RecordRewritesPath`) appends every rewrite
request the game builds to a file, under `--playground` too, where no model is asked and every choice
is a seeded draw. So a playthrough plays the real code — real descriptions, verbs, outcomes, wounds,
lessons — in minutes, where one on the model collects a dozen requests an hour.

```bash
dotnet build
Xvfb :99 -screen 0 1280x1024x24 &
export DISPLAY=:99 XDG_RUNTIME_DIR=/tmp/xdg; mkdir -p /tmp/xdg; chmod 700 /tmp/xdg
python tools/finetune/corpus/make_scripts.py --runs 240      # 48 location types × 5 hours
bash tools/finetune/corpus/run_corpus.sh 4 96                # jobs, how many scripts
```

Each game renders on the CPU in Xvfb, so a playthrough takes ~3 min alone and ~10 min with four
sharing four cores; on a pod with 16 vCPUs, `run_corpus.sh 12` goes three times faster. The script
skips playthroughs already in `corpus/out/`, so more can be added at any time and the dataset rebuilt.

## 1. The prompt sets (anywhere)

```bash
python tools/finetune/build_dataset.py --per-line 3 --eval 360
cat tools/finetune/data/stats.txt
```

It fails loudly if a rebuilt user message differs from the one the game recorded (the mirror check):
`prompt_lib.py` must be fixed before anything else, or the model is trained on prompts the game does
not send. Held out of training: seven location types (`EVAL_TYPES`, one per family) and 12% of the
personas (by hash) — so the evaluation reads places and minds the adapter never saw — plus
`eval_real.jsonl`, the held-out playthroughs recorded on the real model, the same set as the
first/second-person experiment (`tools/prompts/person/`).

## 2. A GPU box

RunPod, Secure Cloud, an RTX 4090 (24 GB) with the PyTorch template and a 100 GB volume at
`/workspace`. Clone the repository into `/workspace` and:

```bash
bash tools/finetune/setup_gpu.sh
export BIN=/workspace/llama.cpp/build/bin/llama-server LLAMA_CPP=/workspace/llama.cpp HF_HOME=/workspace/hf
```

That builds llama.cpp **at the release the game ships** with CUDA, installs the Python packages
(`requirements.txt`), and downloads the shipped GGUF, the 32B teacher (Q4_K_M, ~20 GB) and the bf16
base for training. A 48 GB card (L40S, A6000) runs the teacher with more slots; on 24 GB keep `NP=4`.
A Claude session can drive the box through Remote Control (`claude remote-control` in the repo).

## 3. Candidates (GPU, ~1 h)

```bash
NGL=99 NP=16 bash tools/finetune/serve.sh &                     # the shipped model
python tools/finetune/generate.py --prompts tools/finetune/data/train_prompts.jsonl \
    --out tools/finetune/data/cand_base.jsonl --label base --n 4 --temperature 0.9 -j 16
kill %1
MODEL=/workspace/models/teacher/qwen2.5-32b-instruct-q4_k_m-00001-of-00005.gguf NGL=99 NP=4 \
    bash tools/finetune/serve.sh &
python tools/finetune/generate.py --prompts tools/finetune/data/train_prompts.jsonl \
    --out tools/finetune/data/cand_teacher.jsonl --label teacher --n 2 --temperature 0.8 -j 4
kill %1
```

Both under the game's grammar and the game's full prompt. Four samples of the shipped model at a
higher temperature: the targets are then mostly answers the model can already give, picked for being
good — the gentlest kind of training. Two of the teacher, for the cases where none of those is. Each
row carries `ftlib.checks` (the forced opening, the grammar's charset, length, a lesson lost, a
failure told as success, the setting rule or the style copied, an echo of the line, a loop).

## 4. Choosing the targets — Claude sessions

```bash
python tools/finetune/judge.py sheet --mode targets --prompts tools/finetune/data/train_prompts.jsonl \
    --cands tools/finetune/data/cand_base.jsonl tools/finetune/data/cand_teacher.jsonl \
    --out tools/finetune/sheets/targets/t --per-sheet 40
```

Per prompt the sheet shows up to four candidates: the distinct ones that pass the mechanical checks
first, sources hidden. Each sheet is one session's work (or one subagent's), scored by the
**`mm-judge` skill** — the rubric, the score-line format, calibration examples and the rules for a
gold answer. A typical instruction to a session:

> Invoke the mm-judge skill and score `tools/finetune/sheets/targets/t007.txt` in target mode. Write
> the score lines and any G lines to `t007.scores.txt`, then commit and push it.

~3,000 prompts at 40 a sheet is ~75 sheets. Then:

```bash
python tools/finetune/judge.py merge --key tools/finetune/sheets/targets/t.key.json \
    --scores 'tools/finetune/sheets/targets/t*.scores.txt' --out tools/finetune/data/scored_targets.jsonl
python tools/finetune/select_targets.py --scored tools/finetune/data/scored_targets.jsonl \
    --cands tools/finetune/data/cand_base.jsonl tools/finetune/data/cand_teacher.jsonl
```

A target must score F2 I2 K2 and P, R, Q at least 1 and still pass the mechanical checks; the best of
those by persona, then writing. A prompt with none takes the scorer's gold answer, or is dropped.
The same target goes into `sft_full.jsonl` and `sft_short.jsonl`; `dpo_*.jsonl` pairs it with a
candidate the scorer gave a 0 on F, I, K or P.

Before spending the sessions on all of it, score two or three sheets and look at the share of prompts
that get a target: below ~60% means the candidates need more samples or a better teacher, not more
reading.

## 5. Training (GPU, ~15 min each)

```bash
B=/workspace/models/Qwen2.5-3B-Instruct
python tools/finetune/train_lora.py --base $B --data tools/finetune/data/sft_full.jsonl  --out runs/lora_full  --gguf
python tools/finetune/train_lora.py --base $B --data tools/finetune/data/sft_short.jsonl --out runs/lora_short --gguf
# optional, on top of SFT:
python tools/finetune/train_lora.py --base $B --dpo tools/finetune/data/dpo_full.jsonl --init runs/lora_full/adapter \
    --out runs/lora_full_dpo --gguf
```

Rank 16, all projections, lr 2e-4, 2 epochs, loss on the answer only, 5% held out for the eval loss.
Watch the eval loss: if it rises in the second epoch, use `--epochs 1`.

## 6. Evaluation

Samples at the game's settings, two seeds, every system on the same prompts (GPU):

```bash
P="tools/finetune/data/eval_prompts.jsonl tools/finetune/data/eval_real.jsonl"
NGL=99 NP=16 bash tools/finetune/serve.sh &
for f in $P; do for fmt in full short; do
  python tools/finetune/generate.py --prompts $f --out tools/finetune/data/eval_samples.jsonl --label base --format $fmt --n 2 --game-settings
done; done; kill %1
for v in full short; do
  LORA=runs/lora_$v/adapter.gguf NGL=99 NP=16 bash tools/finetune/serve.sh &
  for f in $P; do
    python tools/finetune/generate.py --prompts $f --out tools/finetune/data/eval_samples.jsonl --label lora_$v --format $v --n 2 --game-settings
  done; kill %1
done
```

Speed is a CPU question — players run on CPU — so time it as the game runs, one request at a time
on a one-slot CPU server (this container or the developer's machine), on 40 prompts:

```bash
NP=1 bash tools/finetune/serve.sh &               # and LORA=… for the adapters
python tools/finetune/generate.py --prompts tools/finetune/data/eval_prompts.jsonl --limit 40 \
    --out tools/finetune/data/timing.jsonl --label base --format full --game-settings -j 1
```

Then blind reading, every system's answers to a case on one sheet:

```bash
python tools/finetune/judge.py sheet --mode eval --prompts $P --cands tools/finetune/data/eval_samples.jsonl \
    --out tools/finetune/sheets/eval/e --per-sheet 30
# … Claude sessions score each sheet with the mm-judge skill (eval mode) …
python tools/finetune/judge.py merge --key tools/finetune/sheets/eval/e.key.json \
    --scores 'tools/finetune/sheets/eval/e*.scores.txt' --out tools/finetune/data/scored_eval.jsonl
python tools/finetune/analyze.py --scored tools/finetune/data/scored_eval.jsonl \
    --samples tools/finetune/data/eval_samples.jsonl --prompts $P --timing tools/finetune/data/timing.jsonl \
    --json tools/finetune/results.json
```

`analyze.py` prints each criterion per system and the paired difference against `base/full` (the
game today) with a 95% bootstrap interval, by kind, by evaluation set, and for personas unseen in
training. The verdict to look for:

- `lora_full/full` against `base/full`: F, I and P up, R not down — the adapter is worth shipping;
- `lora_short/short` against `lora_full/full`: no criterion significantly down, with fewer prompt
  tokens and less wall time per request — the short prompts are worth adopting with it;
- `base/short` is the control: the short prompt without training should be clearly worse, which is
  what makes a good `lora_short` the training's doing;
- the unseen personas: an adapter that only learned the training personas' voices shows here.

## Cost (rough)

RunPod Secure Cloud RTX 4090 ≈ $0.70/h: candidates ~1–1.5 h, training ~0.5 h for both adapters plus
DPO, evaluation samples ~0.5 h, the teacher download included — about **$3–5 of GPU**. The reading
is the larger cost: ~75 target sheets and ~25 evaluation sheets of Claude sessions.

## Files

| | |
|---|---|
| `ftlib.py` | the personas, the two formats, the grammar, the mechanical checks |
| `corpus/make_scripts.py`, `corpus/run_corpus.sh` | the playground playthroughs that record requests |
| `build_dataset.py` | prompt sets, mirror check, splits |
| `generate.py` | samples from any llama-server (candidates, evaluation, timing) |
| `judge.py` | blind sheets and the merge of score lines |
| `select_targets.py` | the targets, SFT and DPO files in both formats |
| `train_lora.py` | LoRA SFT / DPO, export to a GGUF adapter |
| `analyze.py` | the evaluation's numbers |
| `serve.sh`, `setup_gpu.sh`, `requirements.txt` | the server as the game runs it; the GPU box |
| `.claude/skills/mm-judge/` | how a Claude session scores a sheet and writes a gold answer |
