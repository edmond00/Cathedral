---
name: mind-art
description: The picture of every modus mentis — a fixed 80x60 ASCII picture (half cells, in the room of 40x30) that heads every text a mind writes, in a box sized to it. Use when a modus mentis is added or renamed (it needs a sigil, and --mind-art-audit fails until it has one), when asked to redraw a mind, to add or rework a symbol, a ground or a frame, to change how mind pictures look or where they are shown, or to show them as PNGs. Carries the architecture (frames, sigils, symbols, grounds, the hand-drawn minds), the table and how it is drafted, the rules every picture keeps, the tool and the verification loop.
---

# Mind art

Every modus mentis has a picture: 80x60 picture cells (`MindPictures.Width`/`Height`), drawn in the
terminal's half cells so it takes 40x30 of its own (`MindPictures.CellsW`/`CellsH`; 40x30 picture
cells under `--area-art-coarse`). It heads **every text a mind writes** — a look, a thought, a means
taking an act on or refusing it, an outcome, an emotion, a conversation's replies — in a box as wide
as the picture: half the width of the scene box, which keeps the place's own picture over the look
at the whole of it. Something somewhat abstract and psychedelic that still says what the mind is.

**You cannot judge a picture from its characters.** Render it to a PNG and look (see "The loop").

## Where things are

| | |
|---|---|
| `src/game/art/mind/` | the kit and every picture. Namespace `Cathedral.Game.MindArt`, `#nullable disable`. Compiled by the game **and** by `tools/mind_art`, so nothing in it may reference a game type. It draws with the area kit (`src/game/art/area/Core.cs`: `Canvas`, `Converter`, `Palette`, `Rng`, `Noise`) |
| `Kit.cs` | `V`, the drawing context: hues (`T`), materials (`Mat`), `Field`, `Bands`, `Shape`, `Stroke`, `Curve`, `Glow`, `Mark`, `Halo`, the fold, the warp, the melt; `MRamps`, the glyph ramps |
| `Frames.cs`, `Frames.*.cs` | the eleven **frames** — what holds the motif and the field: Emblem, Vision, Lancet, Folio, Shards, Tunnel, Inkblot, Aura, Pyre, Shadow, Plinth — and `MindRecipe`. `Frames.Draw(recipe, frame, w, h, out look)` is the one entry point |
| `Bespoke.cs` | the sixteen minds **drawn by hand**, each a `MindRecipe` with a `Field`, a `Motif` and its `Frame` |
| `Sym.cs`, `Symbols.cs`, `Symbols.*.cs` | the **symbols**: about two hundred things, each drawn with a `Pen` (`Pen.cs`: signed-distance shapes `Sd`, materials by `Role`) in a square of -1..1, with a `SymKind` (Plain, Long, Sky, Holder) that decides how it stands beside another |
| `Grounds.cs` | the eighteen **grounds** a sigil's field is drawn as (Ripples, Rings, Spiral, Lattice, Hex, Weave…) |
| `Sigils.cs` | a **sigil**: one or two symbols, a ground, two hues and a frame (`Sigil`), and how two symbols are composed (`Composition`: One, Beside, Over, Crossed, In) |
| `Table.cs` | **generated**: the sigil of every mind not drawn by hand. Never edit it; edit `tools/mind_art/sigils.tsv` and run `draft_table.py` |
| `Registry.cs` | `Minds.For(id, name)`: the hand-drawn recipe, else the table's sigil, else one made up from the id (`Fallback`); `Minds.Hash(id)`, the seed |
| `src/game/art/MindPictures.cs` | the game's door: `For(ModusMentis)`, cached per mind, safe from any thread; `Warm(minds)`, drawn off the main thread as a visit opens. Outside `art/mind/` because it names game types |
| `src/game/art/MindArtAudit.cs` | `--mind-art-audit` |
| `tools/mind_art/` | `sigils.tsv` (the symbols of each mind, by hand), `draft_table.py` (writes `Table.cs`), `frame_fit.py` (each frame's row of aspects), and the harness (`Program.cs`) |

## One mind, one picture

A mind's picture is **a fixed asset**: drawn from `Minds.Hash(id)` (FNV-1a over the id), never from
the run's seed, so a mind looks the same in every run on every machine. The audit draws every mind
twice and fails one whose two drawings differ.

- **Never `new Random()`, never `GameRng`.** The canvas's generators are the only ones: `v.R` / `c.Rng`,
  `c.Sub("tag")` for a stream of its own.
- **No state outside the canvas.** The game draws pictures on more than one thread (`Warm`, and the
  generation's own), and the audit draws every mind in parallel: a static field written while
  drawing is a race. Pass what a drawing needs as a parameter (`Sigils.Motif`'s `g`).
- **Three hues only**, as everywhere: a hue is `Hue.Gold`, `Hue.Purple` or `Hue.Grey`, made a tint by
  `v.T(hue, k)` and a colour only by `Palette.Color`. Never an RGB. The audit reads every cell.
- **Every glyph in the fonts.** Run `python3 tools/glyph_audit.py` after adding a character outside
  ASCII to a ramp, a symbol or a mark.

## The two kinds of mind

**Drawn by hand** (`Bespoke.cs`, sixteen): a recipe with a field and a motif of its own, painted with
`V` directly. Keep these few: they are the minds a player meets first and most, and the standard the
sigils are held to.

**A sigil** (`Table.cs`, every other mind): one or two symbols over a ground, in a frame, in two hues.
How the two stand is decided by their kinds (`Sigils.CompositionOf`): none second, **One**; exactly
one of the sky (a moon, a star), **Over**, the sky thing above; exactly one holder (a hand, a bowl),
**In**, the other held; both long (a sword, a key, a quill), **Crossed**; otherwise **Beside**. A
frame whose motif is small scales the whole up (`g`), so two symbols stay legible.

The symbols are what says what the mind is, so choose them as a player would read them: **what the
mind is drawn to or does, as a thing** — absolution a halo over a kneeler, abstinence bread and a
lock, philosophy an owl and a book. Two minds never share the same two symbols (the audit fails
it); one symbol alone is fine where it says enough.

## Adding or changing a mind

1. **A new modus mentis** needs a line in `tools/mind_art/sigils.tsv`: its id, a tab, one or two
   `Sym` names (`absolution	Halo	Kneeler`). Optionally `ground=`, `main=`, `accent=`, `frame=` to
   settle what would otherwise be drafted.
2. Run `python3 tools/mind_art/draft_table.py`. It writes `Table.cs`, drafting what the line does not
   name from the mind's row of affinities (`MindAffinities`): the **frame** whose row (`FRAMES` in
   `frame_fit.py`) the mind's row matches best (or, for half the minds, a close second), the **hues**
   whose aspects weigh most, the **ground** one of the two best by a hash of the id. `--check` reports
   without writing: unknown ids, unknown symbols, a mind with no line, two minds of the same pair.
3. Look at it (the loop below), then `--mind-art-audit`.

A mind renamed is a line renamed. A mind made from a run's own state (`ChildhoodMemoryModusMentis`)
is not in the registry: give it a line as any other, and the audit names it by its type. A tool's
synthetic mind (`item:<id>`) has no line and is drawn from its id.

**To draw a mind by hand**, add a `MindRecipe` to `Minds.All` in `Bespoke.cs` and take its line out
of `sigils.tsv` (the audit fails a mind that has both).

**A new symbol** is a `Sym` value and a `Def(Sym.X, SymKind.…, p => …)` in the `Symbols.*.cs` of its
family: shapes in -1..1, y down, filled with `p.Fill(sd, Role.…)` and outlined; a holder says where
it holds (`hx, hy, hk`). `Pen.Fill` thickens a part too thin to read at the size it is drawn. Draw it
with the `symbols` mode first, alone, then beside others with `sigils`.

**A new ground or frame** changes many minds at once: render a whole frame's minds (`table` with an
id filter, or the default mode for the hand-drawn ones in every frame) before and after.

## The loop

```bash
cd tools/mind_art
dotnet run -c Release -- table $S/t.json 80x60 '^(absolution|abstinence)$'       # minds as the game draws them
dotnet run -c Release -- sigils $S/s.json 'Halo+Kneeler:Rings:gold:grey:lancet;Key:Hex:grey:purple:emblem'
dotnet run -c Release -- symbols $S/sym.json 32 'Owl|Book'                       # symbols alone
dotnet run -c Release -- $S/f.json 80x60 'mycology' 'emblem:all,folio:all'      # a hand-drawn mind, every look of a frame
python3 ../area_art/sheet.py $S/t.json $S/t.png 6 6                              # $S = your scratchpad
```

Then Read the PNG. Look at it the way a player will, at a glance and at the size it is played: can
you tell which mind it is from its name and the picture? Do the symbols read as the things they are?
Does it sit with the others of its frame without being the same picture?

A picture costs about 35 ms in Release (the slowest, the Shards frame, about 200). The game draws a
party's minds on a thread of its own as a visit opens, and any other the first time it writes.

## Where it is shown

`LlmPreviewSession.BeginPart(ModusMentis)` / `BeginAccumulatingPart(ModusMentis)` begin a part
titled with the mind and headed by its picture (`ScenePicture` with `Mind` set);
`PreviewPart.NextSegment(ModusMentis)` turns the title and the picture to another mind (the
conversation's replies, each in its own voice). A part with a string title has no picture: a line
a person says, an outcome no mind narrates. `TerminalPanelUI.RenderSceneBox` draws both boxes; a
mind's has `MindTextRows` (16) of text at least and grows with a longer text, where the scene box
keeps `SceneTextRows` (9). The picture is revealed glyph by glyph with a tick, as the scene's, and
CONTINUE waits for it; the same mind going on from the part before keeps its picture standing,
whole. See "The mind's picture" in `src/game/CLAUDE.md`.

## Verifying

- **`--mind-art-audit`** (in `run_tests.sh audits`): every modus mentis has a drawing or a sigil, every
  drawing and sigil is of a mind, every symbol named is drawn, no two minds share their two symbols
  or their picture, every picture draws twice the same at 80x60, not almost blank, in the three hues,
  and every title fits its box. Notes the symbols nothing uses, the frames' counts, the slowest.
- **`cli/system/mind_picture.cli`**: a look, a thought, a means and an outcome each under the picture
  of the mind that wrote it, 80x60 in the room of 40x30, and the scene box still the place's at
  160x80. **`mind_picture_dialogue.cli`**: a person's line keeps the plain box, the replies a mind's
  picture. `inspect picture` reads the box: `picture box=mind|scene|plain|none title= of= mind=
  size= cells= caption= revealed= complete= ready=`.
- In the running game (`playtest`): any look. `snap` in a script shows the box as drawn.
