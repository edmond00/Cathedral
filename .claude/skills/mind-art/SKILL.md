---
name: mind-art
description: The picture of every modus mentis — a fixed 80x60 ASCII picture (half cells, in the room of 40x30) that heads every text a mind writes, in a box sized to it. Use when a modus mentis is added or renamed (it needs a sigil, and --mind-art-audit fails until it has one), when asked to redraw a mind, to add or rework a symbol, a ground or a frame, to change how mind pictures look or where they are shown, or to show them as PNGs. Carries the architecture (frames, sigils, symbols, grounds, the hand-drawn minds, the works an art mind or an iconography is drawn as), the table and how it is drafted, the rules every picture keeps, the tool and the verification loop.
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
| `Frames.cs`, `Frames.*.cs` | the twenty-six **frames** — what holds the motif and the field. Thirteen **abstract**: twelve drafted (Emblem, Vision, Lancet, Folio, Shards, Tunnel, Inkblot, Aura, Pyre, Shadow, and two that relieve the busiest: Tapestry, `Frames.Tapestry.cs`, the field woven into a hanging cloth in a few dyes with a stitched border, from a rod, its foot a fringe, points with tassels or a second rod; Eclipse, in `Frames.Light.cs`, the motif on the black disc of a darkened sun, the field in the corona's streamers, total, annular, a diamond ring or a crescent) and the Notebook, named by hand (`Frames.Notebook.cs`: a leaf of squared paper worked on, the motif its figure in a compass's circle or over a pair of axes, for the minds of number and measure); thirteen **concrete** (Plinth, Vessel, Hands, Chains, Fangs, Lightning, Flower, Web, Door, Leaves, Roots, Sea, Anvil, `Frames.IsConcrete`), named by hand (`Frames.IsNamedOnly` is both: what the drafter and `Registry.Fallback` never pick). `MindRecipe`; `Frames.Draw(recipe, frame, w, h, out look)` is the one entry point, `Frames.Looks(frame)` how many looks a frame has. `Frames.Concrete.cs` holds the stage the concrete frames are drawn on and Hands, Chains, Fangs; `Frames.Things.cs` the rest; `Frames.Vessel.cs` the vessels. A new abstract frame goes before Plinth in the enum (`IsConcrete` is `f >= Frame.Plinth`), and needs its case in `Draw`, its count in `Looks`, and a row in `FRAMES`; then pin the frame of any line whose `look=` was meant for the frame it leaves (a Folio two-picture page, a fixed emblem) |
| `Bespoke.cs` | the sixteen minds **drawn by hand**, each a `MindRecipe` with a `Field`, a `Motif` and its `Frame` |
| `Works.cs`, `Frames.Works*.cs`, `Frames.History.cs` | the **works**: the thirteen minds of an art drawn as a work of their medium (`Minds.Works`), and the history pieces an iconography (the strip) and a historical mind are drawn as; the other settings of an opinion are in `Frames.Opinions.cs`, chosen by `Historical.cs`. A work is a `MindRecipe` whose `Work` draws the whole picture, frame and ground included, in `Frame.Work` (see "Works") |
| `Sym.cs`, `Symbols.cs`, `Symbols.*.cs` | the **symbols**: about two hundred things, each drawn with a `Pen` (`Pen.cs`: signed-distance shapes `Sd`, materials by `Role`) in a square of -1..1, with a `SymKind` (Plain, Long, Sky, Holder): a long one may be crossed with another and is laid along the anvil's face. `SymDef.Extent` is the box it really fills, measured once by a measuring `Pen` (`Pen.Measure`) |
| `Grounds.cs` | the twenty-one **grounds** a sigil's field is drawn as (Ripples, Rings, Spiral, Lattice, Hex, Weave, the herringbone Chevron, the craquelure Crackle, the interference fringes of Moire…), and after them the seven **subjects** of a bare sigil (`Grounds.Subjects.cs`) |
| `Sigils.cs` | a **sigil**: one symbol (or two long ones crossed), a ground, two hues, a frame and, for some, the frame's look (`Sigil`); how a symbol is fitted and set in its frame (`Motif`, `Crossed`, `Rest`/`Lie`) |
| `Table.cs` | **generated**: the sigil of every mind not drawn by hand. Never edit it; edit `tools/mind_art/sigils.tsv` and run `draft_table.py` |
| `Registry.cs` | `Minds.For(id, name)`: the hand-drawn recipe or the work, else the table's sigil, else one made up from the id (`Fallback`); `Minds.Hash(id)`, the seed |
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

## The kinds of mind

**Drawn by hand** (`Bespoke.cs`, sixteen): a recipe with a field and a motif of its own, painted with
`V` directly. Keep these few: they are the minds a player meets first and most, and the standard the
sigils are held to.

**A work** (`Works.cs`, twelve; and every iconography): see "Works" below.

**A sigil** (`Table.cs`, every other mind): **one symbol** over a ground, in a frame, in two hues.
The symbol is what says what the mind is, so choose it as a player would read it: **what the mind is
drawn to or does, as a thing** — philosophy an owl, absolution a kneeler.

**A few minds have no symbol at all: a bare sigil, its ground the whole picture.** Where what a
mind attends to is not a thing but a stir in the air or a state — smoke rising, a scent drifting
in, the wind, the first rain, a still point, a dream — any symbol drawn for it was a pictogram
(a cloud with rain under it, three wavy lines for a smell) and read as a sign on a door. Seven
minds are drawn without one (`Sym.None`; the line is `smoke_reading	-	ground=plume	frame=vision`):
smoke reading a thread of incense smoke breaking into curls (`Plume`), scenting threads of a scent
drawn in from across the air (`Drift`), wind reading the air's lines curling into eddies (`Gust`),
petrichor rain slanting out of a low cloud onto cracked earth, rings where it strikes (`Rain`),
meditation rings going out from a still point (`Breath`), mysticism light curling in arms into a
bright middle (`Vortex`), dreamlore veils of a dim light swirled about a glow, stars between
(`Nebula`). Three rules hold them, and the drafter and the audit both keep them:

- **A subject ground is for a bare sigil only, and a bare sigil names one.** The ordinary grounds
  are dim patterns made to sit behind a symbol (lo 0.03, hi under 0.5): drawn alone they read as
  noise. The subjects (`Grounds.IsSubject`, the enum's last values; keep them last) are drawn as a
  picture, darks dark and lights lifted (`Grounds.Subjects.cs`, `Lift`), and say the mind on their
  own. Two minds never share a subject in one frame.
- **Only a frame that holds a picture in a window holds one** (`Frames.HoldsBare`: Vision, Emblem,
  Folio, Tapestry, Shards). An aura, a pyre, a shadow, an eclipse's disc and a tunnel's end are drawn
  round a thing and have nothing to draw round; the inkblot's fold makes a plume of smoke a moth;
  the lancet's leads cut the picture into panes of nothing. A concrete frame holds a thing by
  definition.
- **A bare sigil is not folded and not mirrored** (`MindRecipe.Bare`: `Fold` 0, no shield mirror):
  a kaleidoscope of smoke is a rosette, not smoke. No crossing, no facing page.

Judge a subject as a symbol is judged, by what it is mistaken for: the wind drawn as many fine
lines read as a fingerprint until the lines were few and thick and turned into the eddies' spirals;
the first rain with a breath rising off the earth read as flames; a nebula of noise read as a stain.
Give a mind no symbol only where a thing would say less than the air itself; a mind about a thing
keeps its thing.

**Two symbols only crossed, and only two long things.** A sigil used to put two side by side, over,
crossed or held (abstinence a lock and a loaf), and the pictures read as charades: cartoonish. One
pairing kept its place: **the guild's, two implements crossed** — swordsmithing a sword over a
hammer, joinery a saw over a chisel, marksman a bow over an arrow (`Sigil.Cross`; the line is
`swordsmithing	Sword	Hammer`). Both must be `SymKind.Long` (`Sigil.Crossable`; the drafter and the
audit refuse anything else), they are drawn at an angle of their own from the mind's id, the second
mirrored, and never in the Shards frame, whose cracks cut them apart. Where one thing does not say
the mind alone and no pair of tools would, the **frame** says the rest, and the frame is then a
concrete one, named by hand:

| frame | what it says, and its looks |
|---|---|
| Plinth | a thing set up to be honoured, on a column's podium |
| Vessel | kept, brewed or distilled (jar, flask, bell jar, cauldron) |
| Hands | given, held out, made or begged (two hands, one hand, reaching) |
| Chains | bound, locked away, hoarded (crossed, wound, hung, loop) |
| Fangs | seized, devoured, coveted (beast, serpent, skull) |
| Lightning | sudden, sensed, struck (storm, crackling, poles) |
| Flower | grown, tended, fragrant (rose, lily, daisy, lotus) |
| Web | caught, plotted, waited for (hub, corner, torn) |
| Door | entered, kept out, listened at (round arch, pointed arch, square lintel, seen through a keyhole, listened at a shut door) |
| Leaves | the wood and its yield (laurel, oak, ivy, boughs) |
| Roots | what lies beneath, lineage (tree, sprout, stump) |
| Sea | crossed, fished, sunk (risen, afloat, sunk, rock) |
| Anvil | forged (horned, double-horned, block) |

Abstinence is a loaf in chains, continence a heart in chains, almsgiving a loaf in two open hands. The
concrete frames are drawn on a **stage** (`Frames.Concrete.cs`: the centre at 0,0, one unit half the
height), each with the motif set where the frame holds it (`PutMotif`). A frame's look is drawn from
the mind's id unless `look=` fixes it.

**A motif is as large as its frame lets it be.** A symbol rarely fills its square, so `Sigils.Motif`
scales it by its measured extent (`Fit`: up to 1.4 times) and centres it on what it really draws. A
frame that stands a motif on something places it by `MindRecipe.Rest` (how far below its centre the
thing reaches, standing) or, for a long thing laid down, `Lie` (half its length): the anvil stands a
helm on its face and lays a sword along it. Give a concrete frame's motif the room the frame leaves,
and check it with `footprint` (below): a motif of twenty cells in a picture sixty high is too small to
read, and was the commonest fault of the concrete frames.

Two minds never share **a symbol in a frame** (the audit fails it): a key may stand on a plinth for
one mind and in chains for another.

## Works

The minds of an art and the iconographies were sigils at first, and read as more of the same: a
symbol in a frame among four hundred. A mind that is *about* an image is drawn **as one**: the
picture is a work, made in the medium's own technique, and the technique is what says the mind. A
work's recipe has `Work` set (`Func<V, Converter.Grit, string>`: it paints everything, may change
the grit, and returns its look's name) and `Frame.Work`, the last frame, which nothing drafts
(`IsNamedOnly`) and which is not concrete. `Frames.Draw` hands any recipe with a `Work` to
`DrawWork` whatever frame it is asked for. Works are drawn on the concrete frames' stage (`Stage`,
`SX`/`SY`, `UX`/`UY`) and place symbols with `PutSym`, which fits them as a sigil's motif is.

**The thirteen medium works** (`Minds.Works`, the art minds, and Iconology over them; each has no line
in `sigils.tsv`, and `draft_table.py` refuses one): `Frames.Works.Flat.cs` (Print: a woodcut on
paper, dark on light, the one such picture; Mosaic: tesserae, gold ground; Fresco: plaster in day
seams, flaking; Painting: a gilt frame on a wall, its plaque), `.Craft.cs` (Tapestry: a hanging on
its rod, millefleurs border, woven weft; Ink: a hanging scroll, a branch and a bird in wash, a
seal; Stained glass: a lancet in a dark wall, lead lines, the light it throws on the floor; Bronze:
a medal, its legend round it and its sprue), `.Stone.cs` (Statuary: a figure on a plinth between
columns; Marble: a figure half freed from its block; Relief: a frieze; Altar: an altar on its steps at night, two candles and the sign of its faith over it, an `AreaArt.Sign`; Iconology's gallery, a wall of
framed works). What each shows (a robed figure, a horseman, a ship) is chosen to read at 80x60 in
that medium; the four figures `Draped`, `Rider`, `Laureate` and `Fallen` (`Symbols.Body.cs`) were
added for them. The ink scroll's bird is no symbol: it is laid with the brush (`Curve`, `Ellipse`) as
the branch is, its eye the paper left bare. A symbol's shading, read as ink cell by cell, came out a
slab, and the perched bird drawn as a symbol for it read as a wedge.

**Cut a silhouette in quarters of a cell** (`Quarters`, `QuartersAt` in `Frames.Works.cs`): each
quarter of a cell is on where most of its sub-pixels are, and the cell takes the block glyph of its
quarters (`▘ ▝ ▀ ▖ ▌ ▞ ▛ ▗ ▚ ▐ ▜ ▄ ▙ ▟ █`). A cell's mean rounds an outline to a slab; quarters keep
it. A work that paints its paper or wall over the pixels after the motif (the scroll, the placard)
must choose the glyphs **before** that paint, as it reads the motif's cells (`Cells`). Note too that a
block glyph is drawn as wide as the font's advance and no wider, in the game as in `sheet.py`: a solid
run of `█` is a row of bars with the ground between them, never a slab, and a silhouette is read by
its outline.

**An iconography** (`Iconography.cs`, `IconographyArt`): one mind per subject of history
(`IconographyModusMentis`, made at run time, outside the registry), so no line of the table. It is
always the same piece, **an embroidered strip** (`Frames.Chronicle`): three of the subject's signs side
by side, each in one wool and held to its own room, a poplar in dark wool parting each from the next
(a tree on the border of two wools was cut in two colours), "HERE IS" and the name stitched over them.
It takes no side, as the mind does not.

**A historical mind** (`Historical.cs`, `HistoricalArt`): an event taken one way
(`HistoricalModusMentis`), the event's chief sign in one of two settings a stance, the id choosing
which, the mind's own name written on it (`Frames.History.cs`, `Frames.Opinions.cs`):

| stance | settings |
|---|---|
| praise | a triumphal arch: the name on its attic, the sign through the arch in a glory, a medallion each side · **a gonfalon**: a gold banner on a crossbar among lances, the sign on the cloth |
| blame | a placard nailed to boards: a heading crying it out (one of four, by hash), the name, a block print of the sign solid black in quarter cells with two purple flames at its feet, small print. It hatched sign, ground and flames alike once, and the sign was lost · **a gaol**: the sign behind bars in a wall, a plate over it |
| grief | a memorial tablet: pediment and hourglass, the sign in a roundel, mourning drapes, a skull on the corbel · **a vigil**: the sign over rows of candles on steps, in the dark |
| scorn | a gilt panel, its name half chiselled away, a figure's face scraped out (`FaceOf`) or any other sign struck through corner to corner · **a puppet booth**: the sign on strings under a striped awning, a crowd's heads below |

The sign is the subject kind's (`SignsOf`: a horseman for a battle, a crown for a crowning), from the
id's hash. **A name is the world's and of any length** ("the Wedding of Cynewulph Fairbourne and
Ethelwyn Marrowgate"): it is written with `Titulus`, which breaks it between words over at most two
lines of the setting's width and cuts it with an ellipsis (`Wrap`). The kit names the kinds and stances
again (`IconSubject`, `OpinionStance`), since it may not use a game type; `--art-audit` fails them out
of step, and `--mind-art-audit` draws every kind in every setting with a short name and a long one.
`dotnet run -c Release -- iconography $S/i.json [kinds]` and `-- historical $S/h.json [kinds] [stances]`
draw sheets of them, with made-up names (`SampleTitle`).

**A work keeps every rule a picture keeps**: drawn from the id alone, no state outside the canvas,
three hues, every glyph in the fonts. The worded ones turn the glyph dropout off (`grit.Dropout = 0`)
so their words are whole.

## Adding or changing a mind

1. **A new modus mentis** needs a line in `tools/mind_art/sigils.tsv`: its id, a tab, one `Sym`
   name (`philosophy	Owl`), or two long ones to cross (`joinery	Saw	Chisel`). Optionally `ground=`, `main=`, `accent=`, `frame=` to settle what would
   otherwise be drafted, and `look=` (a number below `Frames.Looks`) to fix the frame's look. **A
   concrete frame is always named** (`abstinence	Bread	frame=chains	look=0`); the drafter never
   picks one. A Folio mind also names `facing=`, the other thing drawn on the facing page of an open
   book with a picture on each, and `look=2` (in the middle of each page) or `look=3` (at the head of
   one and the foot of the other) if it is to be drawn so (see "Two pictures on two pages are two
   things"). A bare sigil's line has `-` for its symbol and names its subject `ground=` (see "A few
   minds have no symbol"); its frame, drafted or named, is one of `Frames.HoldsBare`.
2. Run `python3 tools/mind_art/draft_table.py`. It writes `Table.cs`, drafting what the line does not
   name from the mind's row of affinities (`MindAffinities`): the **abstract frame** whose row
   (`FRAMES` in `frame_fit.py`) the mind's row matches best (or, for half the minds, a close second),
   stepping round one whose symbol is taken there (and round Shards for a crossed pair); the **hues** whose aspects weigh most; the
   **ground** one of the two best by a hash of the id. `--check` reports without writing: unknown
   ids, unknown symbols, frames or grounds, a pair that is not two long things, a mind with no line,
   two minds of one symbol (or one pair) in one frame.
3. Look at it (the loop below), then `--mind-art-audit`.

A mind renamed is a line renamed. A tool's synthetic mind (`item:<id>`) has no line and is drawn from
its id.

**A later version of a mind has no line: it wears the picture of the mind it is a version of.**
`ModusMentis.Likeness` is the mind a picture and a voice are taken from, itself for every mind but
one: `ChildhoodMemoryModusMentis` (`childhood_memory`) is the childhood reminescence once the
childhood is over — the same mind to the player, same name, level carried over, rebuilt with the rules
of ordinary play — and its likeness is `ChildhoodReminescenceModusMentis`. `MindPictures.For` draws
the likeness (its id, name and page text, so the very same cached picture), and the line in
`sigils.tsv` is `childhood_reminescence`'s alone. `draft_table.py` recognises a version by its
`override ModusMentis Likeness` and refuses a line for it; the audit fails a version with a drawing or
a sigil of its own, or whose likeness is not a registered mind of the same name. Taking
`childhood_memory`'s old line out freed the Aura frame for the top, so `whirligig` names
`frame=emblem` to stay as it was drawn.

**To draw a mind by hand**, add a `MindRecipe` to `Minds.All` in `Bespoke.cs` and take its line out
of `sigils.tsv` (the audit fails a mind that has both).

**A new symbol** is a `Sym` value and a `Def(Sym.X, SymKind.…, p => …)` in the `Symbols.*.cs` of its
family: shapes in -1..1, y down, filled with `p.Fill(sd, Role.…)` and outlined; a holder says where
it holds (`hx, hy, hk`). `Pen.Fill` thickens a part too thin to read at the size it is drawn. Draw it
with the `symbols` mode first, alone, then in its frames with `sigils`.

**Judge a symbol by what it is mistaken for**, and when a thing will not read, draw another thing the
mind is just as much about. What went wrong before, so it is not drawn again:

- **Anything even reads as a face.** A saddle with its two ends equal read as a bull's skull, its
  stirrup under the middle as the nose ring; a ram from the front as a mask. Draw a thing from the
  side, uneven: a beast whole and in profile (a running hound, a ram in its fleece with the horn
  curling round its head); a head alone read as a boot. A face cut off behind the cheek read as a
  block of stone: the nose is a whole head in profile, with its hair and ear, breathing in.
- **A beast is read by what only it has.** A thin crescent read as a moon and, ringed in dark bands
  end to end, as a grub: a horn is thick and hollow at its root, faintly ringed, dark at its point.
  A pig with a crest of bristles and a tusk is a boar; a bull charges, head down and horns forward.
  Claws read as a comb or a jellyfish under a pad, as one hook when bunched, and a bird's foot as a
  stick figure: a claw is a bear's forearm and paw raking down, four thick hooked claws apart. A rat
  needs its round ear, its whiskers and its bare tail, or it is a blob; a crowd needs necks, square
  shoulders and heads taller than wide, in rows, or it is eggs.
- **A thin thing is lost.** A whip in a hand read as the bones of a hand, a briar stem as a hair:
  cruelty is a mantrap, mortification a crown of thorns, severity a pillory. Thicken a part until
  it reads at 80x60, not at the size you draw it. A mantrap standing up, its jaws closed, read as a
  mouth or a wheel: it lies open, seen a little from above, its teeth standing up round its pan,
  the far ones dim, its springs and its chain to a stake. Dice are two cubes, the ace's pip purple.
  A heart drawn as a plum is a fruit: it is the anatomical heart, its great vessels branching from
  the top; a snowflake of hairlines and smoke of one wavy line vanish: thick arms with their
  branches, and a column of billows over embers. A wave on a slope read as a ski jump: it breaks,
  its curl hollow, foam claws at its lip. Icicles under nothing read as mountains: they hang from a
  ledge, under a cap of snow, one drop falling. A leaper laid out flat read as somebody on a bench
  and with both arms up as a Y: the legs split front and back, the head up, over a small shadow.
- **A stack of discs reads as a burger, and faces in a cluster as eggs.** Coins are two columns of
  drums seen a little from above, each parted from the next by a dark line and the top one's face
  lit, with one coin stood on its edge in front, its thickness showing at the side and a plain
  four-pointed mark struck in it (a crowned head read as a letter). Under ten cells to a unit (a
  miniature on a page) two columns are bars of one cell, so one column of three thicker coins
  stands in the same box. A purse is a pear-shaped pouch hanging from its strings, not a ball with
  a string.
- **A scene needs what makes it one.** A road in perspective alone read as a mountain, on a box of
  ground as a picture of a road, flat and winding as a worm, and with ruts, a fence and tall grass
  as drapery: the road is an avenue, two rows of poplars shrinking to its vanishing point. A trail
  is a cairn by a trodden path, not a road. A field of furrows read as a curtain; dunging is a steaming muck heap with a fork in it.
- **A picture on a page has an edge.** Folio's miniature is ruled — a roundel, a panel or an arched
  panel with gilt corners — its ground laid inside the rules before the motif, so the motif's halo
  cuts it out of a light ground. A wash fading into the vellum with no edge read as a stain on the
  page; illumination is an illuminated initial, not a brush and a quill. The page is one of two, an
  open book with the picture across the gutter's shadow or a scroll between its rolls, and the
  miniature stands in its middle: the picture on one page of a book and the torn leaf were let go,
  and a miniature set high to leave the words room under it read as off its page. **The fold
  darkens the miniature, rules and all, and hides none of it**: in the two cells either side of it
  every material is drawn as a twin with no edge, its glyphs read off the shaded paint alone, and the
  gutter's shadow takes half of the picture's light where it takes most of the bare vellum's. The
  converter lights an edge, a contour or a rule whatever lies under it, so shading the paint alone
  left the panel's lines running on unbroken across the fold; blanking those two cells (a material
  with a blank ramp) parted the picture but put out whatever of the motif stood on the fold.
- **A page is written, and a book has room for it.** The words are the mind's own: its name, then
  the first two sentences of its menu description (`Minds.PageText`, passed through `Minds.For` and
  `MindPictures.For`), at `Ink` (0.8) over runes at about 0.45 — with no text the pages showed only
  initials, pilcrows and runes. The ruled box is a little smaller than the motif would like (half
  15.5 by 15 picture cells across a book's gutter, 14.5 by 14 on a scroll) so whole lines run either side of it; a
  word too long for a narrow column is broken with a hyphen, at its own if it has
  one, rather than left to wait for a wide line, which emptied every column under it. The first word,
  the mind's name under its rubricated initial, waits for a line it fits whole instead, and is broken
  only on a line of twelve or more it still does not fit ("Open-" / "Mindedness."): it used to be cut
  to whatever room the first gap gave it ("Arch" for Architecture, in a roundel's corner).
- **Two pictures on two pages are two things, in two shapes.** `FolioLayout.Diptych` (look 2) puts a
  small miniature in the middle of each page of the open book: the mind's own symbol on the left and,
  on the right, `MindRecipe.Facing` — `facing=` in `sigils.tsv`, a hand-drawn mind's own `Facing` —
  another thing that with it says the mind (bookkeeping coins facing scales, tidewatching a wave facing
  the moon). One thing twice read as a printer's ornament. A grey book or scroll faces nothing well at
  that size: it is a dim slab, and a book drawn in a book says little. `FolioLayout.Staggered`
  (look 3) is the same two pictures on the same book, the left page's at its head and the right
  page's at its foot, each across the page and set in from the leaves' edges as far as from the
  gutter, the words running under the one and over the other. Set against the outer margin with a
  column of words beside it, the picture read as pressed to the book's edge. **Only some minds take
  either** (sixteen in `sigils.tsv`, `look=2` or `look=3`: those whose two things read best
  together, eight on each); the rest keep the one picture across the gutter or on the scroll, and
  their `facing=` is drawn nowhere in the game (the audit counts a facing symbol as used only on a
  two-picture page). The facing picture is always **another shape** than the first (roundel, panel,
  arched panel), from a stream of its own (`folio-facing-shape`), as an illuminator varies them down
  a book. `MIND_LOOK=folio:2` or `folio:3` in `tools/mind_art` draws every Folio mind on either.
- **Some roles draw dark.** `Paper` and `Feather` are dim by design: a card, a quill's vane or a page
  that must stand out is `Bone`.
- **An exact thing is drawn exact.** The vision-like frames bend the motif through the melt (`V.Melt`),
  which is what makes a beast or a flame hand-drawn — and a die or a lens wobbly. A thing whose shape
  is geometry (dice, a lens, coins, a ring, a gear, dividers, scales, a wheel, a key, a lock, cards,
  a seal…) is listed in `Symbols.Exact`: its `SymDef.Crisp` is set and `Sigils.Put` draws it with no
  melt, whatever the frame. The field and the frame still melt round it. Dice are cubes in true
  isometric with their pips on the faces, not squares with dots.
- **A short run of parts is one shape.** A snake, a chain of segments or a row of studs is drawn as
  the union of its pieces, outlined and filled once: outlined piece by piece, each outline buries the
  fill of the piece before it. One fill is also one pass over the canvas where several were several.

**A new ground or frame** changes many minds at once: render a whole frame's minds (`table` with an
id filter, or the default mode for the hand-drawn ones in every frame) before and after.

## The loop

```bash
cd tools/mind_art
dotnet run -c Release -- table $S/t.json 80x60 '^(absolution|abstinence)$'       # minds as the game draws them
dotnet run -c Release -- sigils $S/s.json 'Halo:Rings:gold:grey:lancet;Bread:Hex:gold:purple:chains:all'
dotnet run -c Release -- sigils $S/x.json 'Saw+Chisel:Hex:grey:gold:emblem'       # a crossed pair
dotnet run -c Release -- symbols $S/sym.json 32 'Owl|Book'                       # symbols alone
dotnet run -c Release -- $S/f.json 80x60 'mycology' 'emblem:all,folio:all'      # a hand-drawn mind, every look of a frame
dotnet run -c Release -- footprint '.' | head -40                               # the smallest motifs, in cells
dotnet run -c Release -- extents | head -20                                      # each symbol's measured box
python3 ../area_art/sheet.py $S/t.json $S/t.png 6 6                              # $S = your scratchpad
```

Then Read the PNG. Look at it the way a player will, at a glance and at the size it is played: can
you tell which mind it is from its name and the picture? Do the symbols read as the things they are?
Does it sit with the others of its frame without being the same picture?

A picture costs about 35 ms in Release (the slowest, the Shards frame, about 200). The game draws a
party's minds on a thread of its own as a visit opens, and any other the first time it writes.
**Each `p.Fill` is one pass over the canvas its part covers**, and a frame that bends the motif
(`V.Pre`: the shards' knock, the cast shadow) widens that box by how far the bend reaches. A symbol
of thirty small fills in the Shadow frame once cost 400 ms: join small parts into one fill, and give a
bend that can be undone its inverse (`V.PreInv`, as Shadow does), so a part is painted only where it
lands. Time a symbol in the frames it is drawn in, with nothing else running: the timings mean
nothing while the audits or a suite hold the cores.

## Where it is shown

`LlmPreviewSession.BeginPart(ModusMentis)` / `BeginAccumulatingPart(ModusMentis)` begin a part
titled with the mind and headed by its picture (`ScenePicture` with `Mind` set). A part with a string title has no picture: a line
a person says, an outcome no mind narrates. `TerminalPanelUI.RenderSceneBox` draws both boxes; a
mind's has `MindTextRows` (16) of text at least and grows with a longer text, where the scene box
keeps `SceneTextRows` (9). The picture is revealed in steps with a tick each, as the scene's, the rest twice as fast once the text under it is ready; the
text is written under it a word a tick once it is whole (`TextReveal`), and CONTINUE waits for both; the same mind going on from the part before keeps its picture standing,
whole. See "The mind's picture" in `src/game/CLAUDE.md`.

**On the Memory tab** a held mind's detail box carries the picture as a vignette, in the top-left
corner of its right column with the description round it (`MemoryPanelRenderer.RenderVignette`):
`MindPictures.Vignette`, the picture brought down by `AreaPictures.Reduce` as an area's is to a
card of the narration's map — braille dots, 16x12 cells of the half-cell layer, the whole picture —
with its light stretched first. A picture on a **pale ground** (an iconography's linen, a blame
placard's paper) is set off from it as it is reduced (`AreaPictures.SetOff`): the linen dark, its signs
deeper in colour with a dark contour, the paper middling. A new frame with a large pale ground goes
that way by itself, so look at both sizes; `--mind-art-audit` fails a vignette of a mind of history
that is a nearly white sheet or has a fourth hue. A mind that reads at 80x60 and not as a vignette has a motif too
thin to survive the reduction: look at it there too (`select mm <id>`, `snap`).

## Verifying

- **`--mind-art-audit`** (in `run_tests.sh audits`): every modus mentis has a drawing or a sigil, every
  drawing and sigil is of a mind, every symbol named is drawn, a crossed pair is two long things, no
  two minds share a symbol (or a pair) in a frame, a bare sigil names a subject ground in a frame that
  holds one, with no crossing or facing, no two bare minds share a subject in a frame, no symbol is
  drawn over a subject, every fixed look is one the frame has, no two minds
  are drawn the same, every picture draws twice the same at 80x60, not almost blank, in the three
  hues, and every title fits its box; and an iconography of every kind, and an
  opinion of every kind in both settings of every stance, with a short name and a long one. Lists the bare sigils; notes the symbols nothing uses, the frames' counts, the slowest.
- **`cli/system/mind_picture.cli`**: a look, a thought, a means and an outcome each under the picture
  of the mind that wrote it, 80x60 in the room of 40x30, and the scene box still the place's at
  160x80. **`mind_picture_dialogue.cli`**: a person's line keeps the plain box, the replies a mind's
  picture. `inspect picture` reads the box: `picture box=mind|scene|plain|none title= of= mind=
  size= cells= caption= revealed= complete= written= ready= hastened=`.
- In the running game (`playtest`): any look. `snap` in a script shows the box as drawn.
