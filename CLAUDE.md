# Cathedral

**"Cathedral" is the development name.** The game is published as **Proscribed
Palimpsest** (edmond00.itch.io/proscribed) and every player-facing surface says so: the window
title, the main menu, the shipped executable, the download. The repository, the namespaces, the
Debug binary and `%APPDATA%\Cathedral` keep the old name deliberately — see "Naming" in the
`release` skill.

A Windows desktop narrative RPG built in C# combining a 3D glyph-sphere world with local LLM-driven storytelling. The aesthetic blends roguelike exploration with Chain-of-Thought narrative AI.

## Build & Run

```bash
dotnet build
dotnet run                  # main game
dotnet run -- --help        # all options
```

**In a Linux cloud container** there is no SDK and no screen. Install the SDK from Ubuntu's archive
(`dotnet-install.sh` is blocked by the network policy) and give the game a virtual display before
launching it, or every run dies with `GLFWException: Failed to detect any supported platform`:

```bash
apt-get update && apt-get install -y dotnet-sdk-8.0
Xvfb :99 -screen 0 1280x1024x24 &
mkdir -p /tmp/xdg && chmod 700 /tmp/xdg
export DISPLAY=:99 XDG_RUNTIME_DIR=/tmp/xdg
```

The exports do not outlive one shell command, so repeat them in the command that runs the game or
`run_tests.sh`. The audits need none of the display setup.

## The player manual

`docs/` holds the player manual and nothing else. `design/` (formerly `docs/`) is drafts, location
design notes and development history — **mostly deprecated, and never a source for the manual**.

The manual explains the game's **systems**, in the manner of a tabletop rulebook: how a die pool is
assembled, what an organ score buys, what a wound costs. Not content, not the interface. It is
derived from the code, chapter by chapter.

**When a change alters a rule a player is subject to, invoke the `manual` skill** — it carries the
style guide, the chapter map and the procedure. Do not edit `docs/manual/` freehand. Purely internal
changes (rendering, CLI plumbing, packaging, audits, tests) touch no chapter and need nothing.

`/manual-sync` reconciles the whole manual against `git diff $(cat docs/manual/.synced)..HEAD`, and
is the right way to catch up after a run of commits rather than after each one.

The Markdown is the source; `python tools/build_manual.py` typesets it into
`docs/manual/ProscribedPalimpsest-Manual.pdf` (headless Chrome, no install beyond
`pip install pypdf reportlab` for page numbers). All design lives in that script — never put HTML
or styling in the chapters.

## Rules that always apply

Seven prohibitions that hold everywhere in the codebase. Every one of them fails *silently* —
nothing throws, nothing warns, and the symptom surfaces far from the cause. They are kept here,
always loaded, rather than in the skills and nested files that carry the rest of their chapters.

**Never write `new Random()`.** Every generator comes from `GameRng` (`src/Rng.cs`): `Stream("tag")`
for anything drawn from repeatedly, `For("tag")` for a one-shot, `DerivedSeed("tag")` when something
else wants a plain seed. One unseeded generator anywhere in the pipeline makes `--seed` a lie, and
the symptom — a script that passes four times and fails the fifth — never points at the cause. The
seed is resolved at the very top of `Program.cs`, before any other flag is parsed, because touching
a mode class runs its static initializers; a reader that beats the parse locks in the boot default
and `Initialize` will say so on stderr.

Two `new Random(<constant>)` calls are deliberate, both in `SkyCloudRenderer`: the star sphere
(`Config.SkyCloud.SkySeed`) and the cloud drift axes. They are seeded but *not* from `GameRng`, and
that is the point — the sky has to be the same sky in every run on every machine, because a moon in
it names a world, and a player picks their world by clicking one. A sky seeded from the master seed
would rearrange itself the instant it was used. Neither makes `--seed` a lie: both are fixed, and
neither touches gameplay.

**Never identify content by a string.** A content kind is a **type**: points of interest are
`src/game/scene/PoiKinds.cs`, areas are `AreaKinds.cs`, and both derive their `Lemma` from the class
name so the two cannot drift. Gate on the type — `ctx.Target is CorpsePointOfInterest`,
`ctx.Pov.Where is AlehouseArea` — never on a display name, a description or a reference lemma.

A string names something that need not exist and nothing notices: half the modus mentis lesson
conditions in the game once matched words like `withy`, `altar` and `padlock` that no factory built,
and the modi mentis behind them shipped unreachable. Substring matching went wrong in the other
direction too — `cross` matched "Crossing", `barrow` matched "narrow". As a type it is a build error,
and `--verb-audit` reports any kind no factory constructs. The same applies to verb gates:
`CutWoodVerb` used to accept `ReferenceLemma is "tree" or "log"`, which would have stopped offering
the verb the day a factory renamed a lemma.

Two exceptions, both deliberate: the "Broken X" replacement takes its lemma from whatever was broken,
and modus mentis ids stay strings because every one of them is checked (fatally at startup by R5/R10,
or by `--verb-audit`, `--npc-audit`, `--dialogue-audit` and `JobRegistry`).

**Name things, never coordinates.** `click think hearth` survives layout changes and reads as
intent; `click cell 34 12` breaks on the next UI tweak. Use `regions` to discover handles rather
than reading a `dump` and counting rows. (`click cell` exists as an escape hatch for UI that has no
region support yet.)

**Never enable trimming.** The audits reflect over `Outcome` and `Verb` subclasses to build their
catalogues, and Catalyst and MSAGL load types by name. A trimmer removes precisely those, and it
fails at runtime on a player's machine rather than at build.

**Shader sources must stay ASCII.** An em dash in a `//` comment inside the sphere's vertex shader
took the game down at startup with `VS compile: error C0000: syntax error, unexpected $end at token
"<EOF>"`. GLSL tokenizers reject the non-ASCII bytes even inside a comment, and report it at the end
of the source rather than at the offending line — so the message points nowhere near the cause.

**The grid is not a setting and must not become one.** `GlyphScale` grows the glyph inside its cell
because cell size is the window divided by `MainWidth`/`MainHeight`, and every renderer hardcodes
its rows against that 100x100 — the grid is layout. Fullscreen is the player's lever on cell size.
The scale ceiling is where the quad's overflow shows on box-drawing glyphs (side rails, popup
frames, the solid volume bars), which fill their cell to the edge where letters do not.

**Three hues only: purplish, yellowish, greyscale.** Nothing a player sees is red, green, blue, cyan
or orange — not an error, not a success, not a warning. The meaning is carried within the three:

| hue | means | from `Config.Colors` |
|---|---|---|
| yellow / gold | what can be clicked and what is hovered, titles, gain and success, coin; `Ochre` for a warm secondary accent (vital heat, running, knockdown) | `BrightYellow`, `GoldYellow`, `OrangeYellow`, `MediumYellow`, `DarkYellow`, `DarkYellowGrey`, `Ochre`, `Coin*` |
| purple | wounds, loss, danger, warnings and refusals, enemies, a failed or spoiled attempt, trespass | `BrightPurple`, `Purple`, `LightPurple`, `DarkPurple` |
| grey | text, the neutral and the plain, what is disabled | `White`, `LightGray*`, `MediumGray*`, `DarkGray*`, `Black` |

The world sphere enforces it in its shaders — a vertex's alpha picks a tone (grey nature, purple
water, ochre building and field) and its colour is read only as a luminance, so a biome declared
"green" draws grey; only the developer region overlay (R) opts out. **The terminal does not**: every
renderer draws exactly the colour it passes, so the rule there is a choice made at each call. Write a
dark band as a shade of one of the three (a near-black with a gold, grey or purple cast), and reach for
a named palette colour before a literal. `Red`, `Green`, `Blue`, `Magenta`, `Cyan` and the ANSI
`Colors.Terminal` table survive for the developer tools only (the image-to-text mode, the terminal's
test palette, the sphere's debug shaders). To find a stray, grep `src/game` and `src/fight` for those
names, and read every `new Vector4(r, g, b, …)` literal against the three shapes: grey has r, g and b
near equal, yellow has r and g together above b, purple has r and b above g. Anything else is a stray.

## Verifying a change (read this before testing anything)

The game is an OpenGL app driven by mouse clicks, so "run it and see" is not something an
automated agent can do directly. Use **`--cli`**: the game still opens its window and renders
normally, but it also accepts commands on stdin and can print any screen back as text.

Everything the driver prints is prefixed `[cli]`, so filter with `grep '^\[cli\]'` to separate it
from the game's (very chatty) diagnostic logging on the same stdout.

**Invoke the `verifying` skill before writing or running any `.cli` script.** It carries the
reproducibility flags, the full command vocabulary, `--debug`'s forced outcomes, the test-suite
layout, `--verb-probe`, and what `--cli` cannot check. **Invoke `audits` after touching content**
— it carries the twenty-five headless audits and says which one covers which change.

**The full suite is the release gate, not the check for a change.** `./run_tests.sh` launches the game
once per script, two hundred times, a dozen at once, and takes about a quarter of an hour. Run it only when preparing a
release (the `release` skill's steps already do), or when the user asks. While working on a task, run
the audits (`./run_tests.sh audits`, seconds) plus the scripts that exercise what you touched — the
folder of the verb or outcome you changed, and any `cli/system/` script whose subject you changed or
which reaches the code path (grep `cli/` for the feature, the flag or the expected text):

```bash
./run_tests.sh cli examine cli/system/narration_map.cli   # folders and single scripts mix
```

Say which scripts you ran, and that the full suite was not.

**Ask the user before any long run.** Before starting anything expected to keep the session busy for
more than a few minutes (the full suite, several `cli/` folders at once, a slow audit), stop and ask
with a multiple-choice question (`AskUserQuestion`) that names the run and roughly how long it takes.
Offer these choices:

- **Push, then test** (list it first, as the recommended one): commit, push to the session's branch,
  tell the user what changed and how to try it, then start the run in the background. The user can
  pull, play or read the work while the run goes on.
- **Test, then push**: run first, and commit and push only once it passes.
- **Push, don't test yet**: commit, push and present the work, then start no run until the user says.
- **Skip the run**: commit and push, run nothing, and say the run was not made.

Once the user has answered for a kind of run in this session, don't ask again for the same kind. If
the run finds a problem, fix it in a new commit; never amend or force-push a commit that is already
pushed, because the user may have pulled it.

When the user wants to *play* the change rather than read `[cli]` output — anything visual, anything
about feel, "let me try it" — **invoke `playtest`**. It carries the baseline launch command, the flags
that put them in front of a given feature, and the standing rule that a run is `--cpu` unless the GPU
itself is what is being tested.

## Where the rest of it lives

This file used to carry everything. It was ~204,000 characters, five times the size at which a memory
file starts being truncated, and all of it was re-read at the start of every session whether or not it
had anything to do with the work at hand. It is now split by *when it applies*. Nothing was deleted —
every line that left is the same text, moved.

| | loads | what is in it |
|---|---|---|
| `src/game/CLAUDE.md` | when working with files under `src/game/` | saving and the save contract; `HandleEscape` and the phases it must answer; fights, the first blow, victory, death, companion death; wounds and healing and the modi mentis a wound takes away; **narration played on the location map** (elements, symbols, thought trees, the reconciler, free walking, confrontation, the independent party, the two opening phases); verbs/actions/outcomes; the fit that pairs each mind with what it attends to; the noetic economy; tools and the four gates; emotions; corpses; crime; landscapes; recruiting; what survives a visit; what a body can do; the senses; the affinity ladder; circumstance and dialogue lessons; the human peoples, the species box and creation's two steps; a conversation's two faces |
| `src/game/history/CLAUDE.md` | when working with files under `src/game/history/` | the world history generator: the empire's lore as data, sow and sprout, the rules that keep a generated past coherent, lore moons and their profiles, realms over regions, why history is regenerated and not saved |
| `verifying` skill | on invocation | `--cli`, the reproducibility flags, the command vocabulary, forcing outcomes, the test suite and `cli/` layout, `--verb-probe`, extending the CLI, adding a debug flag, what `--cli` cannot check |
| `playtest` skill | on invocation | launching the game for the user to play by hand: the baseline command, which debug flags reach which feature, the CPU/GPU rule, when `--playground` belongs on |
| `audits` skill | on invocation | `--outcome-audit`, `--play-audit`, `--crime-audit`, `--dialogue-audit`, `--npc-audit`, `--mm-audit`, `--fit-audit`, `--fit-sample`, `--will-audit`, `--will-lesson-audit`, `--item-audit`, `--verb-audit`, `--world-variant-audit`, `--history-audit`, `--art-audit`, `--mm-grant-csv`, `--mm-reach-csv`, `--llm-probe-audit`, `--building-audit`, `--biome-audit`, `--forbidden-words-audit`, `--area-art-audit`, `--mind-art-audit`, `--portrait-art-audit`, `--voice-audit` |
| `runtime` skill | on invocation | `models/model.gguf` and the llama.cpp backends, `-ngl`, the first-run probe, the connection-pool and streaming contracts, server-start fallback, `log.txt` and the `logs/` tree, the crash report, the Settings screen |
| `release` skill | on invocation | the ten release steps, and now the packaging, publishing, naming and shipped-build-verification reference behind them; the demo build (`-Demo`, its channel, the run limit and its limits as protection) |
| `manual` skill | on invocation | the player manual's style guide, chapter map and procedure |
| `models` skill | on invocation | maintaining the `models/` folder across machines; **upgrading llama.cpp or swapping the model**, including the expected versions in `src/LLM/LlamaInstallCheck.cs` that must move in the same commit |
| `video` skill | on invocation | narrated videos about the game: `--record` (the CLI with a camera, player commands only), storyboards, manim in the game's identity, Piper voice-over, the game's own music; `tools/video/` |
| `mm-grants` skill | on invocation | writing the modus mentis grant audit by hand |
| `fit-data` skill | on invocation | writing and reviewing the fit tables that decide every pairing in place of a language model: what each modus mentis is drawn to (`MindAffinities`), what each kind of point of interest, area, archetype and item is about (`ElementAspects`), what each verb is and needs (`VerbProfiles`), what each implement can do (`ItemAffordances`), what each dialogue reply is (`PlayerOption.As`); what `--fit-audit` holds them to; the rules for a modus mentis's voice and the persona lint and probe in `tools/prompts/` |
| `music` skill | on invocation | the procedural soundtrack: the composer, the synthesiser, the seven mood gauges and the idioms they lead to (dances, chant, far music, fights, night), the live streams and the legacy engine (`--music-engine legacy`); the duck under the minds' voices; recipes for each kind of change and how to verify it; the evaluation harness in `tools/music/` (`--render-music`, `--music-census`, metrics, sheets, reading the score) and the rules for changing the music |
| `area-art` skill | on invocation | the procedural pictures of each kind of area at each hour, shown in the scene box: the kits and recipes, the registry by area type, the one-seed-one-place rule, `tools/area_art/` and the PNG loop, `--area-art-audit` |
| `mind-art` skill | on invocation | the fixed picture of every modus mentis, heading every text a mind writes in a box sized to it: the frames, the hand-drawn minds, the sigils (symbols, grounds, hues) and the table drafted from `tools/mind_art/sigils.tsv`, the one-mind-one-picture rule, `tools/mind_art/` and the PNG loop, `--mind-art-audit` |
| `anatomy-art` skill | on invocation | generating body ASCII art (`assets/art/body/<name>/`) from labelled shapes with `tools/art/`, sharing proposals as PNGs, and the art direction: anatomical, retro/glitchy, the organ glyph vocabulary |

**When a change alters a rule a player is subject to, invoke the `manual` skill** — that has not moved
and is stated in full above.
