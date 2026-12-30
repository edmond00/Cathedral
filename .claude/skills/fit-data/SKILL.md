---
name: fit-data
description: Write and review the fit tables — what every modus mentis is drawn to (MindAffinities), what every point of interest, area, archetype and item kind is about (ElementAspects), what every verb is and needs (VerbProfiles), what every implement can do (ItemAffordances), and what every dialogue reply is (PlayerOption.As). Use when adding or editing a modus mentis, a kind of point of interest or area, an NPC archetype, a combinable item, a verb or a dialogue reply; when --fit-audit names a missing or unbalanced row; when a mind is paired with something it plainly should not be, or refuses something it plainly should not; and to review a sample of decisions for inconsistencies. Also carries the rules for a modus mentis's voice (StyleInstruction, PersonaReminder2) and the persona lint and probe in tools/prompts/ that check it.
---

# The fit tables

Every decision a modus mentis used to be asked of a language model — what to look at, what to think
of doing, who carries an act out and how willingly, which reply to voice, whether an implement
serves — is now a number read from tables (`src/game/narrative/fit/`). This skill is how the tables
are written. The code says how they are *read* (`Fit.cs`, `ToolFit.cs`); nothing below repeats it
beyond what a writer needs.

## The one idea

A thing is **about** a few aspects. A mind has an **affinity** for some aspects. The fit of the mind
for the thing is its affinity averaged over what the thing is about:

```
element  Anvil       Metal 3, Craft 3, Fire 1          (whole = 7)
mind     Metalcraft  Metal 3, Craft 3, Fire 2, Might 2, Deftness 1, Trade 1
fit      (3·3 + 3·3 + 2·1) / 7 = 2.86                  → squarely its own
mind     Herblore    Plants 3, Remedy 3, …             fit 0 → not its business
```

1.0 is the line: under it a mind refuses to look. So a row is not flavour — it decides what a player
may do. Write what is true of the thing, not what would be convenient.

**Read `src/game/narrative/fit/Aspect.cs` first, every time.** The sentence on each aspect is its
definition and the only one. Seventy-five aspects in seven groups: living nature, ground and
weather, sustenance and the body, made things, the order of people, manners of doing, manners of
speaking. Use `using static Cathedral.Game.Narrative.Fit.Aspect;` and write bare names.

## Rules for every row

1. **Describe, never judge.** An aspect says what a thing is about or how an act is done. "Useful",
   "interesting", "valuable to a thief" are not aspects of a chest; `Stores` and `Wealth` are.
2. **The definition decides.** If a thing fits an aspect only by a stretch, it does not carry it.
   A bench is `Home`/`Stillness`, not `Wood` — everything is made of something, and `Wood` is for
   timber *as material* (a log, a plank stack, a woodpile).
3. **Weights are 1, 2, 3** (and −2, −3 for a mind's aversions). 3: this is what it is. 2: plainly
   part of it. 1: a real trace. No zeros, no 4s, no aspect twice.
4. **Few aspects.** A thing about six things is about nothing: every mind fits it a little and none
   fits it well.
5. **Types, not strings.** Rows are keyed by class (`t.Add<AnvilPointOfInterest>(…)`). Read the
   class's file for what it is — its doc comment, its descriptions — not its name alone. `Rack` is
   a drying rack, not a torture rack; `Press` is a wine press.
6. **One row a type, in the file its part names.** Do not edit another part's file. Do not touch
   anything outside `src/game/narrative/fit/data/` (dialogue replies excepted, see below).

## A thing: point of interest, area, archetype

`ElementAspects` — `t.Add<TKind>((Aspect, weight), …);`

- **Two to four aspects. The first weighs 3. The whole (sum) is 4 to 8.**
- First what it *is* (an anvil is `Metal` and `Craft`), then where it belongs or what it holds
  (`Fire` for the forge it stands by), then at most one manner it invites (`Might`).
- Manners of doing (`Forage`, `Stillness`, `Hunt`, `Sight`…) belong on a thing only when the thing
  exists *for* that: a bench is for sitting (`Stillness`), a snare for catching (`Hunt`), a view for
  looking (`Sight`). Never as "one could…".
- Manners of speaking never belong on a thing or an area. A person may carry one when it is the
  whole of their trade (a beggar: `Plea`).
- **Areas**: what the ground is and what is done there. A forge area is `Craft`, `Metal`, `Fire`;
  an alley `Passage`, `Outcast`, `Dark`; a scree slope `Stone`, `Height`, `Danger`. Every area is a
  place one can walk into — do not add `Passage` for that; `Passage` is for a lane, a gate, a
  corridor, a ford: places that *are* ways.
- **People**: `Folk` 1–2 for anybody human (3 only when "a person, nothing more" is all there is to
  say: a peasant, a generic settler), then the trade's matter (`Metal`, `Craft` for a smith), then
  rank where it shows (`Noble`, `Outcast`, `Rule`, `Sacred`, `War`).
- **Creatures**: the family first (`Beasts`, `Livestock`, `Birds`, `Fish`, `Vermin`), then
  `Danger` for what can kill (2–3), `Food` for what is kept to be eaten, where it lives (`Water`,
  `Dark`, `Ice`, `Waste`, `Trees`, `Sea`, `Height`), `Sound` for a singer, `Rot` for a carrion
  eater. A dog or a cat is `Beasts` with `Home`; a horse `Livestock` with `Passage`.

Reference rows:

```csharp
t.Add<AnvilPointOfInterest>((Metal, 3), (Craft, 3), (Fire, 1));
t.Add<BarrelPointOfInterest>((Stores, 3), (Drink, 2), (Wood, 1));
t.Add<BedrollPointOfInterest>((Stillness, 3), (Home, 2), (Cloth, 1));
t.Add<HerbPointOfInterest>((Plants, 3), (Remedy, 2), (Scent, 1));
t.Add<GravePointOfInterest>((Death, 3), (Earth, 2), (Sacred, 1));
t.Add<StocksPointOfInterest>((Rule, 3), (Folk, 1), (Wood, 1));
t.Add<OfferingTablePointOfInterest>((Sacred, 3), (Beauty, 1), (Stone, 1));
t.Add<StrongboxPointOfInterest>((Wealth, 3), (Mechanism, 2), (Secret, 2));
t.Add<AlehouseArea>((Drink, 3), (Folk, 2), (Mirth, 1));      // the one manner of speaking a place may carry: it is what the place is for
t.Add<ForgeArea>((Craft, 3), (Metal, 3), (Fire, 2));
t.Add<CragArea>((Stone, 3), (Height, 3), (Danger, 1));
t.Add<BlacksmithArchetype>((Metal, 3), (Craft, 2), (Folk, 2), (Fire, 1));
t.Add<WolfArchetype>((Beasts, 3), (Danger, 3), (Hunt, 1));
t.Add<LarkArchetype>((Birds, 3), (Sound, 2), (Sky, 1));
```

## A mind: `MindAffinities`

`t.Add<TMind>(…)` for a mind of one province; `t.AddBroad<TMind>(…)` for one that turns to anything.

Read the class: `MenuDescription` first (it is what the player reads), then `PersonaTone`,
`SkillMeans`, `PersonaPrompt`, its `Functions`, its `Will` targets if any. The row is that
description read against the aspects' definitions.

- **`Add`: positive weights sum to exactly 12**, over five to eight aspects, at least one 3 and no
  more than three. Typical shapes: 3-3-2-2-1-1, 3-3-3-2-1, 3-2-2-2-1-1-1.
- **`AddBroad`: positive weights sum to exactly 7**, over three to five aspects, **at most one 3**.
  Everything it does not list counts 1. Use it only for a *general disposition or sense with no
  province*: curiosity, scrutiny, instinct, gut feeling, a keen eye or ear, caution, patience,
  open-mindedness, a childhood memory. A craft, a lore, a trade, a vice with an object, a faith is
  never broad. Expect about one mind in eight.
- **The same sum for every mind is the balance rule.** It is what stops one mind from fitting
  everything better than another. `--fit-audit` fails a row with another sum.
- **Cover the mind's offices.** A mind that observes needs the *subjects* it notices (matter,
  creatures, places). A mind that thinks or acts needs the *manners* it works by (`Stealth`,
  `Might`, `Deftness`, `Hunt`, `Care`…) and the matter it works on. A mind that speaks needs its
  *manners of speaking* (`Charm`, `Plea`, `Threat`, `Mirth`, `Comfort`, `Candor`, `Pride`,
  `Sorrow`, `Wrath`) and the topics it talks of. A mind with several offices spreads its twelve
  across them — which is the point: a mind that does many things does each less singly.
- **Aversions: none, one or two, at −2 or −3**, and only what the description says the mind
  *recoils from or refuses* — mercy from violence, misanthropy from folk, a pacifist creed from
  blows. Not "has nothing to do with". An aversion makes the mind refuse, and the player pays a
  point to find that out; a mind with none simply reads 0 there. Aversions do not count in the sum.
- **Do not copy a neighbour.** Two minds with the same row are one mind. Where two are close
  (Herblore, Simpling, Apothecary Nose), find what each has that the other lacks and weigh it.
- **A beast's mind** (burrowing, scenting, howling, pounce…) is written the same way, from what
  the animal attends to and how it acts.

Reference rows:

```csharp
t.Add<HerbloreModusMentis>((Plants, 3), (Remedy, 3), (Forage, 2), (Scent, 2), (Food, 1), (Farming, 1));
t.Add<MetalcraftModusMentis>((Metal, 3), (Craft, 3), (Fire, 2), (Might, 2), (Deftness, 1), (Trade, 1));
t.Add<CutpurseModusMentis>((Theft, 3), (Deftness, 3), (Stealth, 2), (Wealth, 2), (Folk, 1), (Outcast, 1));
t.Add<BrawlingModusMentis>((Violence, 3), (Might, 3), (Danger, 2), (Wrath, 2), (Body, 1), (Outcast, 1));
t.Add<FlatteryModusMentis>((Charm, 3), (Deceit, 2), (Noble, 2), (Folk, 2), (Pride, 1), (Beauty, 1), (Wealth, 1));
t.Add<MercyModusMentis>((Comfort, 3), (Care, 3), (Outcast, 2), (Body, 2), (Folk, 1), (Sorrow, 1), (Violence, -3));
t.Add<KeenEarModusMentis>((Sound, 3), (Stillness, 2), (Birds, 2), (Dark, 2), (Sky, 1), (Secret, 1), (Hunt, 1));
t.AddBroad<CuriosityModusMentis>((Inquiry, 3), (Secret, 2), (Mechanism, 1), (Past, 1));
t.AddBroad<ScrutinyModusMentis>((Sight, 3), (Inquiry, 2), (Deftness, 1), (Measure, 1));
```

## A verb: `VerbProfiles` (one file, by hand)

`Row<TVerb>(plainness, A(aspects…), needs…)`. Aspects are the manner of the act (two to four, first
at 3). **Plainness** is the important number: 2 for what anybody does without a thought, 1 for the
ordinary (any mind not averse to it thinks of it and does it), 0 for what takes a bent. A verb at 0
is offered only to a character who holds a mind for it — that is the design, so be sure. **Needs**
are the affordances an implement may bring (below), for verbs whose `ToolUse` is not `Excluded`.

## An implement: `ItemAffordances`

`t.Add<TItem>((Affordance, weight), …);` — read `Affordance.cs` for the eighteen physical means.

- Only **combinable** items need a row: category `Tool` or `Weapon`, anything with
  `MadeForVerbIds`, a trade's implement.
- 3: it is made to do this. 2: it does it properly though made for something else. 1: it can be
  made to, clumsily. One to four affordances.
- **Physical means only**: a dagger is `Edge 3, Point 3, Probe 1`; never "good for stealth".
- A row with no affordance (`t.Add<TItem>()`) is a row: considered, serves nothing improvised.
- A weapon is judged as a *thing*: a sword has an `Edge` and a `Lever` in it, a mace `Mass`.

```csharp
t.Add<Knife>((Edge, 3), (Point, 2), (Probe, 1));
t.Add<Shovel>((Scoop, 3), (Lever, 2), (Chop, 1), (Reach, 1));
t.Add<Rope>((Bind, 3), (Climb, 3), (Net, 1));
t.Add<Crowbar>((Lever, 3), (Mass, 2), (Pick, 1));
```

## A dialogue reply: `PlayerOption.As`

Appended where the option is made, in the tree's own file:

```csharp
new PlayerOption("road_pilgrim", "name a holy place you are bound for",
    "There is an altar I mean to reach before the season turns. I only need the night.",
    "I tell {npc:name} I mean to reach an altar before the season turns, and only need the night.",
    roadPilgrimResult).As((Sacred, 2), (Plea, 2), (Passage, 1)),
```

- **Two or three aspects, whole of 4 to 6. The manner of speaking first** (`Charm`, `Plea`,
  `Threat`, `Mirth`, `Comfort`, `Candor`, `Pride`, `Sorrow`, `Wrath`, or `Deceit`, `Inquiry` when
  the reply is a lie or a question), then what it turns on (`Trade`, `Sacred`, `War`, `Wealth`…).
- Read the `Intent` and the `Replica` both: the intent says what is attempted, the line how.
- **Replies under one NPC line must differ**: they are the choice offered together, and what tells
  them apart is which mind voices which. Two replies with the same aspects are one reply.
- Change nothing else in the file: not a word of a replica, not an id.

## Checking

```bash
dotnet build 2>&1 | grep -E "error|Error\(s\)"
dotnet run --no-build -- --fit-audit
```

The audit names every type without a row, every row breaking a sum or a count, and every table
fault (a type written twice). Its balance half reads a sample of real decisions: a mind never the
best fit anywhere, a mind that beats another everywhere, refusal rates outside their bands.

### Reviewing a sample of decisions

A table lookup has no judgement of its own, so an inconsistency is found by reading what it
decided. `--fit-sample` writes one JSON line per decision taken in real places:

```bash
dotnet run --no-build -- --fit-sample /tmp/fit.jsonl     # a few thousand lines, deterministic for a seed
```

Two shapes of line. A **decision** has `Kind` (`look`, `think`, `means`, `reply`, `tool`), `Where`,
`Thing` (what it is about, as the tables know it), `Act`, `Mind`, `Fit`, `Answer` (looks / refuses,
thinks / silent, eager … unwilling, says, apt … useless), `Standing`, `Next` (the minds that came
next, with their fit) and, for a look, `Class` and `Among`. A **question** has `Judge`, `Mind`,
`Object`, `Act`, `Options` and their `Scores` side by side, and `Answer` (the option ranked first).

The procedure:

1. **Read by kind, a few hundred lines each**, grouped by `Thing` (`jq -c 'select(.Kind=="look")'`
   then sort by `.Thing`). For each line ask the one question a player would: *is this the mind I
   would expect to look at, think of, or carry out this?* A gardener's mind on a herb bed, yes; a
   butcher's mind on a lockbox, no.
2. **Flag every surprise with its numbers**: the mind, its fit, and the `Next` minds. A surprise is
   one of four faults, each fixed in one table:
   - the mind is drawn to the wrong thing → its row in `MindAffinities`;
   - the thing is about the wrong thing → its row in `ElementAspects`;
   - the act needs or is the wrong thing → `VerbProfiles`;
   - the implement can do the wrong thing → `ItemAffordances`.
   Decide which side is wrong by reading both rows; fix the row that is wrong, never the one that
   would merely move the number.
3. **Read the refusals apart**: every `refuses` and `unwilling`. A refusal by the best candidate is
   right when nothing fits; it is a fault when an obvious mind is held and scores under the
   threshold (raise the row) or when a mind turns from what its own description says it does.
4. **Read the near ties** (`Next` within 0.1 of `Fit`): there, a fixed tie-break decides, and a
   row a little off decides the pairing. Note the ones that matter.
5. **Re-run `--fit-audit` and the sample** after editing rows: a fix for one surprise can make a
   mind the best fit everywhere, which the balance half then fails.

Report what was read, how many lines, every fault with its numbers and the row changed, and what
was left as it is and why.

## Writing the voice: `StyleInstruction` and `PersonaReminder2`

Not a fit table, but written at the same moment as a mind's row. The fit never reads these two; the
rewrite reads them **in every narration request**, and the shipped model treats whatever they name
as present in the scene. Measured over the whole catalogue (`tools/prompts/NOTES.md`, "Persona
fields"): the more concrete things a style named, the more of them reached scenes that held none,
and the craft personas replaced the act itself — a greeting became "I will dip the wick in the
tallow… twenty times", breathing in a haystack became oiling a blade. Rewritten to the rules below,
the worst of them went from fidelity 0.25 to 1.41 of 2.

1. **A style is a manner, then a lens on whatever is in the scene.** "Slow, patient and exact -
   judge things by the patience in them, well made or rank." Not "Use images of rendering fat, the
   dip and the cooling coat, wicks, wax and the steady flame." No "images of…", "narrate the…",
   "describe the…" — they open a list of props. The manner (two or three attitude words) is what a
   one-line action can carry without inventing an act; a lens alone left actions bland.
2. **A reminder is a disposition, not a picture.** "someone who listens before looking and is rarely
   surprised", not "someone who finds the hidden nest by listening" (a nest in nine answers of
   sixteen).
3. **Never ask for a memory** ("let each smell pull a memory with it"): the model invents one every
   time.

Both are checked twice:

- **`--mm-audit`** (`PersonaLint`, no model) fails a style or reminder naming two or more concrete
  nouns, or a style opening a props list. Concreteness and noun-ness come from the GloVe vectors
  when `models/embeddings/glove.6B.100d.txt` is there; without the file only the props phrase is
  checked. `python tools/prompts/persona_lint.py --text "…"` checks a wording before it is written
  in.
- **`tools/prompts/persona_probe.py <id>`** (the shipped model on a llama-server, ~40 s a modus
  mentis) asks the persona the screening's probe lines and prints every answer with the words it
  carried in, and a verdict against the rewritten catalogue. Run it on a new modus mentis, and read
  the answers — the lint cannot see a persona prompt whose own examples are copied, or a memory
  invented.
