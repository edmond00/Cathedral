#!/usr/bin/env bash
# Sets up a rented Linux GPU box (RunPod "PyTorch" template, Ubuntu + CUDA + Python) for the kit.
# Run from the repository root, once per fresh pod; everything lands under $WS (default /workspace,
# the volume that survives a stop), so a restarted pod only needs the apt line again.
#
#   bash tools/finetune/setup_gpu.sh            # llama.cpp (CUDA), Python packages, the models
#   TEACHER=0 bash tools/finetune/setup_gpu.sh  # without the 32B teacher (20 GB)
set -euo pipefail
WS=${WS:-/workspace}
cd "$(dirname "$0")/../.."
REPO=$(pwd)

apt-get update -qq && apt-get install -y -qq cmake build-essential git curl xvfb dotnet-sdk-8.0 >/dev/null   # dotnet + xvfb: more corpus

# llama.cpp at the release the game ships (src/LLM/LlamaInstallCheck.cs: ExpectedBuild), built for
# CUDA: the server samples on the GPU; convert_lora_to_gguf.py turns the adapter into the file format
# that same release reads.
BUILD=$(grep -oP 'ExpectedBuild = \K[0-9]+' src/LLM/LlamaInstallCheck.cs)
if [ ! -x "$WS/llama.cpp/build/bin/llama-server" ]; then
    git clone -q --depth 1 --branch "b$BUILD" https://github.com/ggml-org/llama.cpp "$WS/llama.cpp"
    cmake -S "$WS/llama.cpp" -B "$WS/llama.cpp/build" -DGGML_CUDA=ON -DLLAMA_CURL=OFF -DCMAKE_BUILD_TYPE=Release >/dev/null
    cmake --build "$WS/llama.cpp/build" -j "$(nproc)" --target llama-server >/dev/null
fi
pip install -q -r tools/finetune/requirements.txt
pip install -q -r "$WS/llama.cpp/requirements/requirements-convert_lora_to_gguf.txt" || true

mkdir -p "$WS/models"
# The shipped model (the game's models/model.gguf, same bytes: see models/README.md).
[ -f "$WS/models/model.gguf" ] || curl -sL -o "$WS/models/model.gguf" \
    https://huggingface.co/Qwen/Qwen2.5-3B-Instruct-GGUF/resolve/main/qwen2.5-3b-instruct-q4_k_m.gguf
[ -e models/model.gguf ] || ln -s "$WS/models/model.gguf" models/model.gguf
# The teacher: Qwen2.5-32B-Instruct, Q4_K_M, split in parts (Apache-2.0). ~20 GB, fits a 24 GB card.
if [ "${TEACHER:-1}" = 1 ] && [ ! -f "$WS/models/teacher/qwen2.5-32b-instruct-q4_k_m-00001-of-00005.gguf" ]; then
    huggingface-cli download Qwen/Qwen2.5-32B-Instruct-GGUF --include "qwen2.5-32b-instruct-q4_k_m*.gguf" \
        --local-dir "$WS/models/teacher"
fi
# The training base in bf16 (the GGUF is a quantised export of it).
huggingface-cli download Qwen/Qwen2.5-3B-Instruct --local-dir "$WS/models/Qwen2.5-3B-Instruct" >/dev/null

cat <<EOF

Ready. In this shell:
  export BIN=$WS/llama.cpp/build/bin/llama-server LLAMA_CPP=$WS/llama.cpp HF_HOME=$WS/hf
Base model for training: --base $WS/models/Qwen2.5-3B-Instruct
Teacher:                 MODEL=$WS/models/teacher/qwen2.5-32b-instruct-q4_k_m-00001-of-00005.gguf
EOF
