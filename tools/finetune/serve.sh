#!/usr/bin/env bash
# A llama-server for the kit, started the way the game starts its own (LlamaServerManager: the same
# sampler penalties on the command line, f16 cache), with the knobs a GPU box needs.
#
#   bash tools/finetune/serve.sh                          # the shipped model, CPU, as the game runs it
#   MODEL=models/model.gguf NGL=99 NP=16 bash tools/finetune/serve.sh            # same, on a GPU, 16 slots
#   LORA=runs/lora_full/adapter.gguf NGL=99 NP=16 bash tools/finetune/serve.sh   # base + adapter
#   MODEL=/workspace/qwen2.5-32b-instruct-q4_k_m.gguf NGL=99 NP=8 PORT=8093 bash tools/finetune/serve.sh
#
# BIN defaults to the game's own Linux build under models/llama-linux; on a GPU box point it at a CUDA
# build of the same release (setup_gpu.sh builds one). Context is per slot x NP: the game's requests
# are ~500 tokens in and <200 out, so 1536 a slot is ample.
cd "$(dirname "$0")/../.."
BIN=${BIN:-models/llama-linux/llama-server}
MODEL=${MODEL:-models/model.gguf}
NP=${NP:-4}; NGL=${NGL:-0}; PORT=${PORT:-8092}
ARGS=(-m "$MODEL" -c $((1536 * NP)) -np "$NP" --port "$PORT" -ngl "$NGL"
      --cache-type-k f16 --cache-type-v f16
      --repeat-penalty 1.0 --frequency-penalty 0.2 --dry-multiplier 0.8)
[ -n "${LORA:-}" ] && ARGS+=(--lora "$LORA")
exec "$BIN" "${ARGS[@]}" "$@"
