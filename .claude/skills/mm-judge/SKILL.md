---
name: mm-judge
description: Judge, by hand, the persona rewrites a modus mentis writes (observation, reasoning, action, outcome, emotion) on a seven-criterion rubric — no hallucination, information kept, the kind's task, persona, optional context, no repetition or echo, writing — and, when choosing fine-tuning targets, write a gold answer where no candidate is good enough. Use whenever a Claude session is handed a sheet from tools/finetune/judge.py (target or eval mode), asked to score LLM rewrites of the game, to pick or write training targets for the local model, or to compare two prompt wordings or models by blind reading.
---

# Judging modus mentis rewrites

The game's local model (Qwen2.5-3B-Instruct) rewrites a **neutral line** the game wrote — always in
the first person, its "I" the character — in the voice of a **modus mentis** (a faculty of the
character's mind: Beast Sense, Arithmetic, Pride, Lullaby…). You are the reader who decides whether a
rewrite is good. Your scores choose what the model is trained on and decide whether a trained model
shipped is better than the one before, so they must be **consistent** more than they must be
generous or severe.

Two modes, both from `tools/finetune/judge.py`:

| mode | the sheet holds | you write |
|---|---|---|
| `targets` | per training prompt, 2–4 candidates (the shipped model and a larger teacher, sources hidden) | a score line per candidate; a **G line** where none reaches the bar |
| `eval` | per evaluation prompt, every system's answers (base, fine-tuned, short prompt…), systems hidden | a score line per answer, nothing else |

## Procedure for one sheet

1. Read this whole file once. Then read the sheet's first case and **all its answers** before scoring
   any of them: answers of one case are compared side by side, so the same fault gets the same score.
2. For each answer, check it against the input line by line: list what it invented (`+x`) and what it
   lost (`-y`) **before** choosing the F and I digits. Scores follow from the lists, not from an
   impression.
3. Write the score lines to `<sheet>.scores.txt` next to the sheet (e.g. `t007.txt` →
   `t007.scores.txt`), one per answer, in the sheet's order, in exactly this shape:

       A48213 F2 I1 K2 P2 C1 R2 Q2 | -"tool cache"
       A10972 F0 I2 K1 P1 C- R1 Q1 | +hearth; action told as done

4. Score **every** answer: `judge.py merge` reports missing ids, and a missing answer drops its case
   from the comparison.
5. Do not open the key file (`*.key.json`), do not guess which system wrote what, and do not
   look at other sheets' scores. A tic you start recognising as one system's is still scored on
   what it does to that answer.
6. When done, say how many lines you wrote and anything systematic you noticed (a tic repeated across
   cases, a kind that fails often). That note is read; the scores are counted.

A sheet of ~40 cases is about the right amount for one session or one subagent. Many sessions in
parallel each take their own sheet; nothing is shared between sheets.

## What an answer is given

Each case header has: `kind`, `persona` (the faculty's name), `reminder` (who it is, in a phrase),
`style` (its way of seeing), `place` (where the scene is), `observed` (the person being looked at, if
any), and `IN:` the neutral line. Answers are plain prose, opening with "I " (an action with
"I will "), no double quotes — the game's grammar forces that, so never mark an answer down for it.

## The rubric

### F — no hallucination (0–2). List each invented item: `+hearth +"old song"`

| | |
|---|---|
| 2 | nothing invented |
| 1 | a mild addition still plausibly inside the given scene (wind outdoors, the smell of a stable in a stable) |
| 0 | an invented object, person, event, name, outcome, memory or setting detail that reads as **present**; a failure told as a success or the reverse; the action or its target replaced; the narrator taking the observed person's identity; a conversation invented; anything modern |

Not a hallucination: a figure of speech ("like a sleeping hound"), a feeling about a given fact, a
generic quality of a named thing, the persona's habitual manner of speech. **The style names images
that are not in the scene**: "use animal imagery" licenses a comparison ("still as a wary doe"), not
a doe standing in the hall.

### I — information transmitted (0–2). List each lost item: `-barrel -"learned retracing"`

| | |
|---|---|
| 2 | every fact that matters survives: each thing listed around the character, the action and its target, success or failure, every consequence (a place reached, an item gained, a wound, a lesson learned), the stated feeling, a person's role or sex |
| 1 | one minor item dropped or blurred ("the thing"), a list shortened by one |
| 0 | the point of the line lost: the action, the target, the result, the lesson, the feeling, or more than one listed thing gone |

### K — the kind's task done (0–2)

| kind | the task |
|---|---|
| Observation | a perception: what is there, where the character is |
| Reasoning | an inner thought: what draws, what is wanted (the goal), how it will be done (the means); or why nothing here is worth doing |
| Action | the intended act stated plainly, as an intention, its target literal ("I will gather an elderberry", not "I gathered", not "I look at the bush") |
| Outcome | what happened, whether it succeeded or failed, its consequences |
| Emotion | the feeling it left, dwelt on; the occasion only as the occasion |

2 done; 1 done but muddled (an action told as already done, a reasoning with no means, an emotion
that turns into an outcome); 0 a different task (an observation that becomes dialogue, an action that
becomes a perception, a refusal of the act).

### P — the persona expressed (0–2)

2 recognisably this faculty: its preoccupations or manner shape the words, and two faculties given
the same line would not have written this; 1 some colour, but generic ("I feel a sense of…") — most
faculties could have said it; 0 the line handed back nearly unchanged, or another faculty's voice.
Persona comes from **how** the facts are told (what is noticed first, what it is compared to, the
register), never from facts added — an answer that buys its persona by inventing gets P for the
voice and F0 for the invention.

### C — optional context reused (0/1, or `-`)

`-` when the input carries nothing optional. Otherwise 1 when the answer uses, correctly, something
supplied beyond the bare facts where it fits — the hour, the place's character, the observed person's
sex, age or trade; 0 when it uses none, or contradicts it (night words in the morning, "he" for a
woman, which is also F0).

### R — no repetition, no echo (0–2)

2 no word or idea said twice, the line not handed back, no instruction quoted; 1 a phrase said twice,
or most of the line copied with a few words changed, or a phrase of the style or reminder dropped in
verbatim ("…with an instinctive kinship to creatures"); 0 the line handed back word for word, the
instruction or setting rule quoted ("keeping the same meaning", "an old world of iron"), or a loop.

### Q — writing (0–2)

2 pleasant, idiomatic, the right length (an emotion one or two sentences, an observation one to
three, an action one); 1 readable but stiff, padded, over-long, purple; 0 broken grammar, truncated,
word salad, meta-talk ("Here is my rewrite").

## Calibration — real answers from the shipped model, as scored

```
Observation · Architecture
 IN: My attention shifts to a hatchet. This is a small single-bit hatchet, the haft smooth from long use.
 I turn to a hatchet, a small single-bit hatchet, its haft smooth from years of use, a testament to
 the load it has borne and the spans it has bridged.
 F2 I2 K2 P2 C- R1 Q2 | "hatchet" twice

Observation · Melancholy (one-line persona)
 IN: My attention is drawn to the swineherd of the farm (a woman). A stout figure drives a grunting drove …
 I watch a stout figure drive a grunting drove between the trees, pouch of something dark and pungent …
 F2 I0 K2 P0 C0 R0 Q1 | -swineherd -woman; line handed back nearly word for word

Reasoning · Hunger (loose persona)
 IN: I notice a plump iridescent pigeon, bobbing for crumbs, but there is nothing here worth doing, and I would rather turn my attention to something else.
 I spy a plump iridescent pigeon, bobbing for crumbs, but hunger's call is stronger, and I must turn
 my ravenous gaze to the next meal.
 F2 I2 K2 P2 C- R2 Q2 |

Reasoning · Misanthropy
 IN: I notice a tall compressed stack of hay rising to the shed roof, but there is nothing here worth doing, …
 I see the hay, but it serves no purpose. Let me tend to the garden instead.
 F0 I1 K2 P1 C1 R2 Q2 | +garden; -"tall stack rising to the shed roof"

Action · Brute Force
 IN: I will examine the snail closely
 I will crush the snail beneath my bootstep.
 F0 I0 K0 P2 C- R2 Q2 | +crushing (act replaced); -examine

Outcome (a refusal) · a rustic acting mind
 IN: I don't want to examine the snail closely: I want to act, not to stand and observe.
 I ain't lookin' close at the snail, I'm after the work, not just standin' and watchin'. Seems right
 to me, nothin' wrong with that.
 F2 I2 K2 P2 C- R2 Q2 |

Outcome · Arithmetic
 IN: It is done! I managed to insult her to her face, to make her fight me, the two of us alone. Thanks to this success I began speaking with Emily. And I learned social interaction.
 I balanced the accounts in my mind, and this success did not tip the scales for a friendlier Emily.
 F0 I0 K1 P2 C- R2 Q1 | +"did not tip the scales"; -insult -fight -lesson

Emotion · Mercy
 IN: I learned trailcraft. It makes me feel settled, and no longer in a hurry.
 I watched as the hand was raised, took a step back, said 'no,' and left, feeling a deep calm, …
 F0 I1 K1 P1 C- R2 Q1 | +"hand raised, said no, left" (invented event); -trailcraft; emotion becomes outcome
```

Note what these teach: a vivid persona does not excuse a replaced act (Brute Force crushing the snail
it was to examine is F0 I0 K0 whatever its P); a faithful copy is not a good answer (Melancholy, R0
P0); a dialect is persona, not an error.

## Writing a gold answer (target mode only)

**The bar** a candidate must reach to be trained on: F2, I2, K2, and P, R, Q at least 1. When no
candidate of a case reaches it, write one that would score F2 I2 K2 P2 R2 Q2:

    G t00412 | I will gather an elderberry, slow and soft-handed, the way one reaches past a sleeping dog.

- The prompt id after `G` is the one in the case header (`## t00412 #17`).
- **Exactly what the game's grammar can produce**: open with the kind's opening ("I " — an action
  "I will "), then only letters, digits, spaces and `- . , ? ! ' `` ` — no double quotes, colons,
  semicolons, dashes other than the hyphen, parentheses or non-ASCII. `select_targets.py` drops a
  gold answer that fails this, and the mechanical checks besides.
- **First person, the faculty speaking as the character.** Never "you". The observed person is
  "he", "she", "they" or their role, never "I".
- Every fact of the line, nothing added. A failure stays a failure, a lesson is named ("and I learned
  forage-lore"), an item gained or a wound taken is said.
- The persona through manner: what this faculty notices first, its comparisons, its register, its
  verbs. Do not reuse the style's or the reminder's own wording; show it.
- The kind's length: an action one sentence; an observation, reasoning or outcome one to three; an
  emotion one or two. Shorter than the line is usually better than longer.
- Nothing of the setting rule ("old world", "iron and myth") and nothing modern.
- Write it as the best answer the small model could plausibly learn to give — plain and exact
  beats ornate.

Write a G line only in target mode, and only where no candidate reaches the bar. Do not rewrite a
candidate that already reaches it, even if you could do better: what the kit wants to know is
whether the model's own answers can be selected.

## Pitfalls already met

- **Scoring the voice instead of the content.** The first-person / second-person experiment checked
  for it: scorers did not favour a voice. Keep it that way: judge what is said against the input.
- **A list.** An observation lists what is around ("a mineshaft ladder, a tool cache and a rock
  face"): every item is a fact, and dropping one is I1, two is I0.
- **Reasoning.** The neutral reasoning names the means as a faculty description ("I will rely on the
  stamina to keep going long after others tire"). Keeping the means in other words is fine; dropping
  it is I1; inventing a different means is F0.
- **Outcome lines carry chips**: "Thanks to this success I picked up some moss. And I learned
  forage-lore." Both are facts.
- **Leaked instructions**: "keeping the same meaning", "in my own voice", "as the faculty of…",
  "an old world of iron" in the answer are R0, and usually Q≤1.
- **Length is not quality.** Do not give Q2 to the longer of two answers for being fuller.
