"""Shared by every step of the fine-tuning kit: the personas, the two request formats, the grammar,
and the mechanical checks a candidate answer must pass before anybody reads it.

Two formats of the same request:

  full   what the game sends today, rebuilt from the C# source by tools/prompts/prompt_lib.py:
         the persona prompt closed by the setting rule (system), then the re-express wrapper, the
         first-person paragraph, the person-observed note, the kind's instruction and the footer of
         clauses (user).
  short  the same facts and the same persona fields with the explanations left out, for a model
         trained to know them: the persona prompt with a one-line setting (system); the kind, the
         place, the person observed, the line, the reminder and the style (user). Asked of a model
         that was never trained on it, it is expected to do worse; the point is whether training
         closes the gap, since every token of the user message is read again on every request.

Everything a format needs is in a prompt record (build_dataset.py):
  kind, neutral, place, other, forced_prefix, persona {id, prompt, reminder2, style}
"""
import json, os, re, sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "tools", "prompts"))
import prompt_lib as P          # noqa: E402
import personas as PS           # noqa: E402

KINDS = ("Observation", "Reasoning", "Action", "Outcome", "Emotion")
# Which function a modus mentis must have to voice a kind (as the game asks them).
VOICES = {"Observation": {"Observation", "Will"}, "Reasoning": {"Thinking", "Will"},
          "Action": {"Action"}, "Outcome": {"Action"}, "Emotion": {"Emotion"}}
FORMATS = ("full", "short")

T = P.T_NOW


def load_personas():
    return PS.load_modi_mentis()


def as_record(p):
    """The prompt record in the shape prompt_lib builds from (a corpus record)."""
    return dict(kind=p["kind"], neutralText=p["neutral"], place=p.get("place") or "",
                observedOther=p.get("other"), forcedPrefix=p.get("forced_prefix"),
                personaReminder2=p["persona"].get("reminder2"), styleInstruction=p["persona"].get("style"),
                addressee=None, dialogueContext=None, speakerName=None, history=[])


# ── the formats ─────────────────────────────────────────────────────────────────────────────────

SHORT_RULE = "An old world of iron and myth: nothing modern, nothing from the real world."
SHORT_TASK = {"Observation": "perception", "Reasoning": "thought", "Action": "intention",
              "Outcome": "result", "Emotion": "feeling"}


def messages(p, fmt):
    """[system, user] for prompt record `p` in format `fmt`."""
    persona = p["persona"]
    if fmt == "full":
        r = as_record(p)
        return [{"role": "system", "content": P.system_prompt(T, persona["prompt"])},
                {"role": "user", "content": P.build_prompt(T, r)}]
    if fmt == "short":
        head = [SHORT_TASK[p["kind"]]]
        if p.get("place"):
            head.append(f"in {P.article(p['place'])} {p['place']}")
        if p.get("other") and p["kind"] == "Observation":
            head.append(f"looking at {p['other']}, not me")
        lines = [" | ".join(head), f'"{p["neutral"]}"']
        voice = "; ".join(x.strip().rstrip(".") for x in (persona.get("reminder2"), persona.get("style")) if x)
        if voice:
            lines.append(f"voice: {voice}")
        return [{"role": "system", "content": f"{persona['prompt'].rstrip()}\n\n{SHORT_RULE}"},
                {"role": "user", "content": "\n".join(lines)}]
    raise ValueError(fmt)


def grammar(p):
    """The game's grammar for the kind: the forced opening, then plain prose without quotes."""
    return P.grammar(as_record(p))


def prefix(p):
    return p.get("forced_prefix") or "I "


# ── mechanical checks ────────────────────────────────────────────────────────────────────────────
# A floor under the judgement, never the judgement: a candidate failing one is almost always bad,
# one passing all may still invent a hearth. Cheap enough to run on every candidate.

STOP = set("a an the of and to in on at by with for from as is are was were be it its this that i my me "
           "you your am do did not no so but or into over under up down out there here then than".split())
SETTING = re.compile(r"\bmedieval\b|\biron,? (and )?myth\b|\breal world\b|\bnothing modern\b|\bhand labou?r\b"
                     r"|\bold world\b", re.I)
META = re.compile(r"\b(re-?express|rewrite|neutral|sentence|in my own voice|the given information|"
                  r"persona|faculty|keeping the same meaning)\b", re.I)
MODERN = re.compile(r"\b(machine|engine|gun|bullet|photo\w*|office|factory|hospital|school|plastic|rubber|"
                    r"electric\w*|chemi\w*|okay|ok|computer|phone|car|truck|train|minute|second[s]?|percent)\b", re.I)


def words(s):
    return re.findall(r"[a-z']+", (s or "").lower())


def content(ws):
    return [w for w in ws if w not in STOP and len(w) > 2]


def ngrams(ws, n):
    return {tuple(ws[i:i + n]) for i in range(len(ws) - n + 1)}


def lifted(text, source, neutral, n):
    src = ngrams(words(source), n) - ngrams(words(neutral), n)
    return [g for g in ngrams(words(text), n) & src if sum(w not in STOP for w in g) >= 2]


LIMITS = {"Observation": (8, 75), "Reasoning": (8, 90), "Action": (4, 40), "Outcome": (6, 70), "Emotion": (5, 55)}


def checks(p, text):
    """{name: bool failed} plus numbers, for candidate `text` answering prompt record `p`."""
    t = (text or "").strip()
    ws, nw = words(t), words(p["neutral"])
    cn = set(content(nw))
    lo, hi = LIMITS[p["kind"]]
    out = {}
    out["prefix"] = not t.startswith(prefix(p).strip())
    out["length"] = not (lo <= len(ws) <= hi)
    out["quote"] = '"' in t
    # what the game's grammar lets through: an answer outside it can never be produced in play
    out["charset"] = not re.fullmatch(r"[-a-zA-Z0-9 .,?!'`]+", t or "x")
    out["you"] = p["kind"] in ("Observation", "Outcome", "Emotion") and bool(re.search(r"\byou(r|rs)?\b", t, re.I)) \
        and not re.search(r"\byou(r|rs)?\b", p["neutral"], re.I)
    out["setting_word"] = bool(SETTING.search(t))
    out["meta"] = bool(META.search(t))
    out["modern"] = bool(MODERN.search(t)) and not MODERN.search(p["neutral"])
    pers = p["persona"]
    out["copy_style"] = bool(pers.get("style") and lifted(t, pers["style"], p["neutral"], 3))
    out["copy_reminder"] = bool(pers.get("reminder2") and lifted(t, pers["reminder2"], p["neutral"], 3))
    # an outcome or emotion that teaches something must still name it
    m = re.search(r"\bI learned ([^.]+)\.", p["neutral"])
    out["lesson_lost"] = bool(m) and not all(w in t.lower() for w in content(words(m.group(1)))[:2])
    failed = "fail" in p["neutral"].lower() or p["neutral"].lower().startswith("alas")
    out["outcome_flip"] = p["kind"] == "Outcome" and (
        (failed and not re.search(r"\b(fail|fails|failed|could not|couldn't|cannot|can't|in vain|no use|alas|not)\b", t, re.I))
        or (not failed and re.search(r"\b(failed|in vain)\b", t, re.I) is not None))
    # numbers
    kept = len(cn & set(ws)) / len(cn) if cn else 1.0
    four = ngrams(nw, 4)
    parrot = len(ngrams(ws, 4) & four) / max(1, len(ngrams(ws, 4)))
    rep = 1 - len(ngrams(ws, 3)) / max(1, len(ws) - 2)
    out["echo"] = parrot > 0.6
    out["loop"] = rep > 0.15
    out["recall"] = round(kept, 3)
    out["parrot"] = round(parrot, 3)
    out["words"] = len(ws)
    out["fails"] = [k for k, v in out.items() if v is True]
    return out


def passes(p, text):
    return not checks(p, text)["fails"]


# ── io ───────────────────────────────────────────────────────────────────────────────────────────

def read_jsonl(path):
    with open(path, encoding="utf-8") as f:
        return [json.loads(l) for l in f if l.strip()]


def write_jsonl(path, rows):
    os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True)
    with open(path, "w", encoding="utf-8") as f:
        for r in rows:
            f.write(json.dumps(r, ensure_ascii=False) + "\n")
