"""LoRA fine-tuning of the shipped model's base (Qwen2.5-3B-Instruct) on the selected targets.

    python tools/finetune/train_lora.py --data data/sft_full.jsonl --out runs/lora_full
    python tools/finetune/train_lora.py --data data/sft_short.jsonl --out runs/lora_short
    # optional second stage, preference pairs, on top of the SFT adapter:
    python tools/finetune/train_lora.py --dpo data/dpo_full.jsonl --init runs/lora_full/adapter --out runs/lora_full_dpo

On a 24 GB GPU (RTX 4090, A10G, L4) in bf16: ~3k examples x 2 epochs takes 10-20 minutes.

The loss is on the answer only: the prompt is tokenised with the model's own chat template up to the
assistant turn (exactly what llama-server sends for /v1/chat/completions), and its tokens are masked.
The answer is the target text, which opens with the "I " / "I will " the game's grammar forces, then
<|im_end|>. A slice of the data (--val 0.05) is held out for the eval loss.

Outputs in --out: adapter/ (PEFT), and, with --gguf, adapter.gguf converted by llama.cpp's
convert_lora_to_gguf.py (--llama-cpp points at a checkout of the llama.cpp release the game ships, so
the file format matches). The game's llama-server loads it with `--lora adapter.gguf` over the
unchanged Q4_K_M base: no new model file to ship, only the adapter (~30-60 MB at rank 16).
"""
import argparse, json, os, random, subprocess, sys

BASE = "Qwen/Qwen2.5-3B-Instruct"


def load(path):
    with open(path, encoding="utf-8") as f:
        return [json.loads(l) for l in f if l.strip()]


def sft(a):
    import torch
    from transformers import (AutoModelForCausalLM, AutoTokenizer, Trainer, TrainingArguments,
                              DataCollatorForSeq2Seq)
    from peft import LoraConfig, get_peft_model
    from datasets import Dataset

    tok = AutoTokenizer.from_pretrained(a.base)
    rows = load(a.data)
    random.Random(1).shuffle(rows)

    def encode(r):
        msgs = r["messages"]
        prompt = tok.apply_chat_template(msgs[:-1], tokenize=False, add_generation_prompt=True)
        p_ids = tok(prompt, add_special_tokens=False)["input_ids"]
        a_ids = tok(msgs[-1]["content"] + "<|im_end|>", add_special_tokens=False)["input_ids"]
        ids = (p_ids + a_ids)[: a.max_len]
        labels = ([-100] * len(p_ids) + a_ids)[: a.max_len]
        return dict(input_ids=ids, attention_mask=[1] * len(ids), labels=labels)

    n_val = max(16, int(len(rows) * a.val))
    train = Dataset.from_list([encode(r) for r in rows[n_val:]])
    val = Dataset.from_list([encode(r) for r in rows[:n_val]])
    print(f"train {len(train)}  val {len(val)}  longest {max(len(x) for x in train['input_ids'])} tokens")

    model = AutoModelForCausalLM.from_pretrained(a.base, torch_dtype=torch.bfloat16, attn_implementation="sdpa")
    model.gradient_checkpointing_enable()
    model.enable_input_require_grads()
    model = get_peft_model(model, LoraConfig(
        r=a.rank, lora_alpha=2 * a.rank, lora_dropout=0.05, task_type="CAUSAL_LM",
        target_modules=["q_proj", "k_proj", "v_proj", "o_proj", "gate_proj", "up_proj", "down_proj"]))
    model.print_trainable_parameters()
    args = TrainingArguments(
        output_dir=os.path.join(a.out, "ckpt"), num_train_epochs=a.epochs, learning_rate=a.lr,
        per_device_train_batch_size=a.batch, gradient_accumulation_steps=max(1, 32 // a.batch),
        per_device_eval_batch_size=a.batch, lr_scheduler_type="cosine", warmup_ratio=0.03,
        logging_steps=10, eval_strategy="steps", eval_steps=50, save_strategy="no", bf16=True,
        report_to=[], seed=1, group_by_length=True)
    Trainer(model=model, args=args, train_dataset=train, eval_dataset=val,
            data_collator=DataCollatorForSeq2Seq(tok, padding=True, label_pad_token_id=-100)).train()
    model.save_pretrained(os.path.join(a.out, "adapter"))
    tok.save_pretrained(os.path.join(a.out, "adapter"))


def dpo(a):
    import torch
    from transformers import AutoModelForCausalLM, AutoTokenizer
    from peft import PeftModel
    from datasets import Dataset
    from trl import DPOConfig, DPOTrainer

    tok = AutoTokenizer.from_pretrained(a.base)
    rows = load(a.dpo)
    data = Dataset.from_list([dict(
        prompt=tok.apply_chat_template(r["prompt"], tokenize=False, add_generation_prompt=True),
        chosen=r["chosen"] + "<|im_end|>", rejected=r["rejected"] + "<|im_end|>") for r in rows])
    model = AutoModelForCausalLM.from_pretrained(a.base, torch_dtype=torch.bfloat16)
    model = PeftModel.from_pretrained(model, a.init, is_trainable=True)
    cfg = DPOConfig(output_dir=os.path.join(a.out, "ckpt"), beta=0.1, learning_rate=a.lr / 4,
                    num_train_epochs=1, per_device_train_batch_size=a.batch,
                    gradient_accumulation_steps=max(1, 16 // a.batch), bf16=True, logging_steps=10,
                    save_strategy="no", report_to=[], max_length=a.max_len, max_prompt_length=a.max_len - 160,
                    gradient_checkpointing=True)
    DPOTrainer(model=model, ref_model=None, args=cfg, train_dataset=data, processing_class=tok).train()
    model.save_pretrained(os.path.join(a.out, "adapter"))
    tok.save_pretrained(os.path.join(a.out, "adapter"))


def to_gguf(a):
    conv = os.path.join(a.llama_cpp, "convert_lora_to_gguf.py")
    out = os.path.join(a.out, "adapter.gguf")
    subprocess.check_call([sys.executable, conv, os.path.join(a.out, "adapter"), "--base-model-id", a.base,
                           "--outtype", "f16", "--outfile", out])
    print("wrote", out)


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("--data", help="sft_*.jsonl")
    ap.add_argument("--dpo", help="dpo_*.jsonl (needs --init)")
    ap.add_argument("--init", help="an SFT adapter directory to continue from (DPO)")
    ap.add_argument("--out", required=True)
    ap.add_argument("--base", default=BASE)
    ap.add_argument("--rank", type=int, default=16)
    ap.add_argument("--lr", type=float, default=2e-4)
    ap.add_argument("--epochs", type=float, default=2)
    ap.add_argument("--batch", type=int, default=8)
    ap.add_argument("--max-len", type=int, default=1024)
    ap.add_argument("--val", type=float, default=0.05)
    ap.add_argument("--gguf", action="store_true")
    ap.add_argument("--llama-cpp", default=os.environ.get("LLAMA_CPP", "llama.cpp"))
    a = ap.parse_args()
    os.makedirs(a.out, exist_ok=True)
    if a.dpo:
        dpo(a)
    elif a.data:
        sft(a)
    if a.gguf:
        to_gguf(a)
