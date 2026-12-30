---
name: area-art
description: Write or change an area picture generator — the procedural 160x80 ASCII art (drawn in half cells, in the room of 80x40) of a kind of area at an hour of the day, shown at the top of the scene box (the observation of the whole place on arrival, on a new area or a new period, and again from the eye before the area's name). Use whenever a new Area kind is added (it needs a generator, and --area-art-audit fails until it has one), when asked for a new picture or to rework one, to change how the pictures look in general (the converter, the palette, the grit, the sky, the light of an hour), or to show pictures as PNGs. Carries the architecture, the kits and their recipes, the registry, the rules every generator keeps, the tool and the verification loop.
---

# Area art

Every area kind has a picture: 160x80 cells (`AreaPictures.Width`/`Height`), drawn in the terminal's half cells so it takes 80x40 of its own (`CellsW`/`CellsH`; `--area-art-size` tries another room, `--area-art-coarse` the terminal's own cells), drawn from a seed and an hour. The scene box shows it
above the text a mind writes of the place (`NarrativeController.Scenery.cs`, `ScenePicture`,
`TerminalPanelUI.RenderSceneBox`), revealing it glyph by glyph over 2.5 s in steps of 50 ms with a tick each (the rest twice as fast once the text under it is ready), before the text under it is written. The
get-up opens on a picture of its own (`SleeperArt`, a body asleep under the lone tree), and the
childhood on one of its own, the same for every memory (`MemoryArt`, `kinds/Memory.cs`: abstract and
psychedelic — a kaleidoscope, a vortex, marbling or ripples in gold, violet and grey — with no
figure in it; the concrete sleeper is the get-up's alone). The time box
(`TimePassageBox`) shows the same picture above its strip of periods and dissolves it from one hour's
light into the next as the hours pass.

**You cannot judge a picture from its characters.** Render it to a PNG and look (see "The loop").

The pictures of the minds (the `mind-art` skill) are drawn with this kit too — its `Canvas`,
`Converter`, `Palette` — and shown in the same box at their own size: a change to the converter, the
palette or the dials changes them as well, so render a sheet of both.

## Where things are

| | |
|---|---|
| `src/game/art/area/` | the generators and their kits. Namespace `Cathedral.Game.AreaArt`, `#nullable disable`. Compiled by `lib/ArtKit` (an always-optimised library the game references) **and** by `tools/area_art`, so nothing in it may reference a game type |
| `src/game/art/area/AreaArtGenerator.cs` | `Tod`, `Light` (one light per hour for every place), and the base class `AreaArtGenerator` |
| `Core.cs` | `Rng`, `Noise`, `Material`, `Canvas` (the paint), `Art` (the glyphs), `Palette`, `Converter` |
| `Surround.cs`, `Landmarks.cs` | what a picture knows of its place (see "The place around an area") and the far silhouettes of the places' great buildings |
| `Sky.cs` | the one sky: gradient, sun or moon or the day's veil, clouds, stars, birds |
| `Land.cs` / `Room.cs` / `Town.cs` / `Hollow.cs` | the four kits: outdoors, an interior, a street, underground. Each has its base generator (`LandArt`, `RoomArt`, `TownArt`, `HollowArt`) |
| `Signs.cs` | `Sign`: the signs of the made-up faiths, drawn from a seed and shared with the portraits and the mind pictures. **Never draw a cross**: an altar, a grave, a staff's head, a pendant or a mitre takes `Sign.Of(seed)` (`Sign.Worn` where it hangs on a body, `Sign.Glyph` where there is room for one character). `tools/area_art` draws a page of them as `SignSheet` |
| `Props.cs`, `Interior.cs`, `Ramps.cs` | furniture as stretchable rows, interior ramps, the shared glyph ramps |
| `kinds/*.cs` | one generator per area kind, grouped by family (`Woods`, `Waters`, `Heights`, `Plains`, `Cold`, `Under`, `Farm`, `Settlement`, `Rooms`, `Halls`, `Shops`, `Workrooms`). `kinds/Kit.cs` holds the recipes most kinds are variations of; `kinds/HallsKit.cs` the hall kit, a room in true perspective that the halls, the shops and the working rooms are drawn with |
| `BespokeIndoor.cs`, `BespokeOutdoor.cs` | the first generators, painted straight on the canvas without a kit. Fine to keep; do not copy their style |
| `src/game/art/AreaPictures.cs` | **the registry**: `[typeof(XArea)] = new XArt()`, the seed, the cache, `TodOf(TimePeriod)`. Lives outside `art/area/` because it names game types |
| `src/game/art/AreaArtAudit.cs` | `--area-art-audit` |
| `tools/area_art/` | the gallery and timing harness, and `sheet.py` for contact sheets |

## The visual identity: what a generator does not decide

A generator paints a `Canvas`: per sub-pixel (4x4 per cell) a **luminance**, a **yellow** and a
**purple** tint, and a **material**. It never picks a character. The shared second half is what
makes three hundred pictures one game:

- **`Converter`** turns paint into glyphs: each material's ramp (dark to light), contours where
  materials meet (`Edge.Contour`, `Linear`, `Box`), auto-levels, an unsharp mask, then the **grit**
  (`Converter.Grit`: shifted bands, corrupted cells, scanlines, a purple tear, dropouts). Override
  `Grit()` to calm or roughen one scene; never write a converter of your own.
- **`Converter.Contrast`** (0.5) is one dial for every picture: an S-curve on the tones pivoting on
  each picture's own middle tone, whiter edges, lines and prop outlines, and the day's lesser
  eggmoons drawn dark with a lit rim. Judge a generator at it, not around it: a scene painted to
  look right at another level is wrong in game. `ART_C=<0..1>` makes `tools/area_art` render
  another level, to compare.
- **`Converter.Darkness`** (0.5) is a second dial, applied last: the glyphs' mid tones
  sink while their lights stay, the painted backgrounds sink further, and the corners fall into a
  vignette. `ART_D=<0..1>` renders another level.
- **`Palette.Color(l, y, p)`** is the only way a colour is made: grey, pulled toward gold by `y` and
  toward purple by `p`. No generator writes an RGB. This is how the root CLAUDE.md's three-hue rule
  holds for art, and `--area-art-audit` checks every cell of every picture against it.
- **`Light(tod)`**: `K` (brightness), `Y`/`P` (the hour's tint), `Indoor` (ambient through openings).
  Read them (`l.Li.K`, `l.Li.Tint(y, p)`); never switch on the hour to invent a light of your own.
- **`Sky`**: every outdoor picture has the same sky — `l.Heavens(horizon, clouds)` — with the sun,
  the moon or the day's veil (small suns, a rare hatched day-egg) chosen by the seed. One sky in
  about sixteen (`Sky.JellyChance`) also holds a giant jellyfish of the cosmic sea, the lore's "faint
  drifting veil": drawn at night, a ghost at dawn and dusk, gone by day (`PlanJellyfish`,
  `DrawJellyfish`, its own stream; the lesser bodies keep clear of its bell, and the night's clouds
  thin under it). It needs a sky at least a quarter of the picture high. To find seeds that have one,
  render a run of seeds at night and look for "jellyfish" in the captions.

## One seed is one place

`AreaPictures.For` seeds a picture with `GameRng.DerivedSeed("area-art|<location id>|<area key>")`,
so an area looks the same on every visit and in every run of the same world, and **only the hour
relights it**. That holds only if the layout is drawn the same way at every hour:

- **Never `new Random()` and never `System.Random`.** The canvas's generators are the only ones:
  `l.R` / `c.Rng` for the layout, `c.Sub("tag")` for a stream of its own.
- **Anything drawn only at some hours** (stars, a lit window, fireflies, a lamp's glow) takes
  `c.Sub("tag")`. Drawing it from `l.R` consumes the layout stream at night only, and the whole
  place rearranges itself at dusk. The kits already do this for what they draw.
- The base class mirrors the picture on a coin from the seed (`Mirrorable`). Override it to `false`
  for a picture with writing in it or a layout that has a handedness.

## The place around an area

A picture is of an area **of a place**, and it knows the place: `Canvas.Around` is a `Surround`
(`Surround.cs`), built for every area of a scene when the scene is built
(`SceneFactory.DescribeSurround` → `AreaPictures.Describe`, kept in `Scene.AreaSurrounds`) and handed
to `AreaPictures.For` with the scene. It is plain data, so the generators still name no game type:

| | |
|---|---|
| `Landmark`, `Was` | the place's great building (`Castle`, `Temple`, `Town`, `Ruin`…; `None` in the wild) and, for a ruin, what it was. `Built` is whichever of the two the stones were |
| `Near` | how close the landmark stands to this area, 0..1, from the steps between them on the place's graph (`AreaPictures.NearnessOf`); 0 inside it |
| `Terrain` | the country (`Mountain`, `Desert`, `Jungle`, `SeaIce`…), from the location's biome |
| `Features` | flags for what stands in the area (`Statue`, `Anvil`, `Chest`, `Rubble`, `Well`…), read off its points of interest **by type** (`AreaPictures.FeaturesOf`) |
| `Sibling`, `Siblings`, `Salt` | this area's index among the place's areas of the same kind. `Deal(n, fallback)` gives each of them a different one of `n` compositions while there are enough to go round, and the seed decides past that or with no place at all |

**The landmark is drawn by the kit, not by the generator.** `Landmarks.Draw` paints the place's
building as a far silhouette (shaped by `Landmark`, sized and hazed by `Near`), and `Land` puts it in
by itself before the first near thing after the sky (`Pre()`, called from `Ground`, `Tree`, `Mound`
and the rest). So every outdoor picture of a castle's areas has the castle on its skyline with no
code of its own. A generator steers it: `l.Landmark(at, near)` to place it, `l.LandmarkX` for where a
street's end puts it, `l.NoLandmark()` to keep it out (a picture **of** the landmark — the moat, the
ruin itself — or a view with no skyline), `l.BeforeNear()` before painting near things the kit does
not draw. **The far relief follows the country too**: a far `Relief` of `Hills` or `Treeline` is read
as the terrain's own (`Land.InCountry`: mountains in the mountains, dunes in the desert, a far forest
among trees), so a generic recipe does not put rolling hills behind a desert well — except in wooded
country (`Cover`, below), where the wood's own wall closes the horizon in front of the hills.

**A picture drawn with no place is `Surround.None`**: the gallery (without `ART_CTX`), the audit, and
any call that passes no scene. Every generator must still draw something right with it — choose
from `l.R` where the place would have chosen.

**The cache key carries the surroundings** (`AreaPictures`), since the same area kind at the same
seed is now a different picture in a different place. Both the surroundings and the cover (below)
come from the scene: `AreaPictures.For(…, scene)` and `Generate(seed, w, h, tod, around, cover)`.

## Writing a generator

1. **Pick the kit** by what the place is seen as: a view under the sky (`LandArt`), a room seen from
   its open side (`RoomArt`), a street between two flanks (`TownArt`), a passage underground
   (`HollowArt`). A barn is a `RoomArt`, a farmyard a `LandArt`.
2. **Start from a recipe in `Kit`**: `Open`, `High`, `Wood`, `Coast`, `Snowfield`, `Desert`, `Rows`
   outdoors; `Cave` underground. Indoors, start from the hall kit (`new Hall(r, …)`, below) and the
   working room nearest to yours in `kinds/Workrooms.cs`. Then add **the one or two things that make
   the kind itself**, the thing a player would name it by. If two kinds call the same recipe with
   the same arguments, one of them is missing its thing.
3. **Compose back to front**: the order of calls is the painter's order. Outdoors that is
   `Heavens` → `Relief` (far, then near) → `Ground` → water → things by depth (0 at the horizon,
   1 at the foot). Indoors, `Shell` → openings → **light sources** (`Hearth`, `Brazier`, `Candle`,
   `Lamp`, `Flames`) → furniture: everything asks `LightAt`, so a source placed after the stool
   leaves the stool unlit.
4. **Size things with the kit's scale** (`l.K`, `l.Scale(d)`, `r.K`) so the picture reads the same
   at 80x40 and 160x80 and at any other size. Place by fraction and depth, never by a cell number.
5. **Add a note** for what the seed chose (`l.Notes.Add("a felled oak")`): the caption is the
   hour plus the notes, shown in the gallery and readable by `inspect scene` (`caption=`).
6. **Register it** in `AreaPictures.Generators`: `[typeof(XArea)] = new XArt()`. **By type, never by
   name** (the root CLAUDE.md's rule). The class name less `Art` is the generator's `Name`; when it
   would collide with another (`RoomArea` is drawn by `DwellingRoomArt`), override `Name`.

```csharp
public sealed class CarrArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Wood(l, GroundKind.Mud, 7, 0.4f, TreeKind.Alder, 0.2f, roots: true, shafts: 1);
        l.Water(l.Pond(l.W * l.R.R(0.3f, 0.7f), 0.55f, 14, 0.4f), 0.9f, 0.4f);
        Kit.Fringe(l, "|¦ı'", 0.25f, 0.6f);
        l.Mist(0.35f);
    }
}
```

A figure or a body is drawn as **paint**, not as a sprite: a few `Line`s and `Ellipse`s in a
material of its own, shaded by height (see `SleeperArt` in `kinds/Plains.cs`). Sprites (`Kit.Sheep`,
`Kit.Figure`…) are for small things at a distance; at the size of a person in the foreground a
sprite reads as letters.

**A kind shared between biomes is drawn in the biome it stands in.** A pond, a stream, a slope or
a riverbank is one area type whether a forest, a jungle or a plain built it, and one generator
draws it. The scene factory says which country it is (`SceneFactory.Cover`: `Open`, `Wooded`,
`Jungle`; the forest and jungle factories override it), the scene carries it (`Scene.Cover`), and
`AreaPictures.For(…, scene)` hands it to `Generate`, so a picture's cache key is (type, seed,
hour, cover, surroundings). A `LandArt` reads it as `l.Cover` and the kit does the rest by itself: the first
`Ground` call puts the wood's wall on the horizon (`CoverWall`), unless the generator already drew
a treeline (`Land.Treeline`), and after `Compose` `CoverFrame` stands trees at the sides — near and
dark, and in the middle distance — with undergrowth, and lianas in the jungle; never in water, and
not where the view is already under trees (`Land.UnderTrees`, set by the woods kit's canopy,
ranks and stands). A generator need do nothing for it. Before, a pond in a forest was a pond on a
plain. `tools/area_art` takes `ART_COVER=open|wooded|jungle`.

**Far relief is drawn as what it is.** `Relief(ReliefKind.Dunes, …)` is sand (`SandRelief`: lit
windward slopes, slip faces in shade, a crest line, ripples), not the grey rock every other kind
of relief is; a near dune is `l.Dune`, asymmetric, not a `Mound`. A street front (`SettlementKit.
Fronts`) sets some houses back from their neighbours with a return wall between, and keeps its
detail (courses, doors, sills, shutters) on the nearest walls too: a wall with nothing on it reads
as a flat board.

**Livestock is painted** (`kinds/Livestock.cs`): `Livestock.Draw(l, LivestockKind, x, d, facing, size, grazing)`
paints a sheep, horse, cow, pig, goat, hen or rabbit in profile from a few ellipses and lines, its
coat lit from above and shadowed on the ground, sized by `l.Scale(d)`; `Livestock.Flock` scatters a
number of one kind between two depths, drawn from `C.Sub("flock"+tag)`, nearest last. (Not `Beasts`:
that name is the portrait kit's, and the game sees both namespaces.) A sprite
(`Kit.Sheep`) is six cells of text and vanished at 160x80: the pens, folds and meadows of the farm
were empty fields. `Pens.Run(l, PenWall.Wattle|Rails|Drystone, xa, da, xb, db, height, gateAt)`
paints a run of fence between two points of the ground, parametrised along it: woven hurdles,
post-and-rail, coursed drystone with its coping.

**Rows that stand up** (`kinds/Rows.cs`): `StandingRows.Paint` draws rows running to the vanishing
point as walls standing on the ground (vines, beans, a hedge), each a vertical plane, nearest first,
the paint asked for (row, distance along, height up, depth); `StandingRows.Across` draws rows across
the view one behind another to the horizon, as a garden's beds are seen from its end.
`StandingRows.Vines` and `StandingRows.Beds` (cabbages, beans up their poles, leeks, flowers, a
`Plant` a row) are built on them. A row of crop drawn as a banded ramp on the ground read as
stripes; a field is not its rows' colours but their height.

**The ground's lay** (`Land.Lay`): grass is swells and blades (`Wind`), heath, moss, peat and leaves
rounded tufts lit on top (`Tussock`), mud soft with hoofprints and puddle glints (`Mire`). They
were all voronoi cells once, and every meadow read as cracked tiles; only a moraine
(`PlainsBKit`'s `Lay.Cells`) is still cut into stones, on purpose.

**Underground walls are blocks** (`UnderKit.Bore`): each stratum is broken into blocks along the
bore (`Joints`, how much of a block is its joint; `Tilts`, how far a block is tilted from its
neighbours), each with a tone of its own, and the floor is rubble in slabs with a trodden way down
its middle. Plain strata ran in unbroken rings and read as a sunburst.

**The hall kit** (`kinds/HallsKit.cs`) draws a room in true perspective from the eye:
`new Hall(r, horizon, backW, backH, eye, vx, lat, rise)` — the back wall's size as a fraction of the
picture, `eye` the eye's height as a fraction of the wall (0.2 a tall hall, 0.6 a low room), `lat`
where the eye stands across, `rise` a vault or a roof's slope. Choose the surfaces (`h.Wall`,
`h.Floor`, `h.Ceil`: `Plaster`, `Planks`, `Ashlar`, `Flags`, `Boards`, `Ribbed`…), then in this
order: the **openings and the hearth** (`BackWindow`, `SideWindows`, `BackOpening`, `SideOpening`,
`Pool`, `Hearth`) — anything that cuts a wall or the floor, or lights the room through it —
**then** `Shell()` and `Corners()`, **then** the lights that stand in the room (`Fire`, `Candle`,
`Hanging`), **then** the things (`Box`, `Drum`, `Table`, `Bench`, `Case`, `BackCase`, `Goods`,
`Wheel`…), placed by `a` (a fraction across) and `d` (a fraction in depth, 0 the back wall), sized
in metres. An opening made after the shell is never drawn, and the pool under it was the latrine's
channel that did not show.

**The shops of a city** (`kinds/Shops.cs`) share `ShopArt`, a room in the hall kit dealt one of
three plans among its siblings (`Around.Deal`): across, along or open. A trade draws its back wall
and anything that must light the room (a kiln is a `Hearth`) in `Walls()`, **before** `Shell()` —
an opening or a light made after the shell is never drawn — and its wares in `Trade()`. What a
trade's layout needs is passed in the `Shop` record, never an instance field: generators are shared
between threads.

**The working rooms of a house** (`kinds/Workrooms.cs`: kitchen, room, workshop, drying loft,
packing room, teahouse, dairy, mill, dormitory, landing, pantry, store, press) are drawn with the hall
kit, as the shops are, and each is dealt one of two or three **plans** among its siblings
(`Work.Plan(r, n)`, which is `Around.Deal` falling back to the seed): a kitchen's hearth ahead, to
one side, or its bread oven; a workshop a joiner's, a weaver's or a wheelwright's; a dormitory of
bunks, an attic of pallets or a barrack. Every plan has the thing a player names the room by, large
and near the eye: the bed, the loom, the press's screw, the churn, the millstones. They were
`RoomArt`s on one recipe (a back wall, a window, a few props) and read as the same room with
different furniture: Room, Workshop, Drying and Packing correlated at 0.93–0.95. `Work` also holds
what several of them share: `Wide`/`Deep` (the room's metres), `A`/`D` (metres to fractions across
and in depth), `Sack`, `Chair`, `Stool`, `OnBoard`, the sacking and slatted crate surfaces.
`Hall.Wheel` paints a wheel facing the eye (a cartwheel, a cog with `teeth`). The latrine, the
gatehouse and the chapel (`kinds/Halls.cs`) deal two plans the same way.

**A house's room is lit by its windows: every working room calls `h.Daylit()`** before its openings.
By day, dawn and dusk it halves the room's air, strengthens the sun and raises its shafts in the air,
and gilds the glass the sun comes through (lit, not white: at the top of the light the gold tint is
lost and a pane reads as cream). By day it also takes the sun lower (its patch lies out on the floor
and over the furniture, not under the sill) and turns it the old rooms' deep gold; dawn and dusk keep
their own lower sun and tint, so the hours stay apart. The night is left as it was. Without it a hall is lit by its air, which is right
for a nave or a shop and was wrong for these: the old `RoomArt` rooms were dark with a gold window and
a long patch of sun across the floor, and the first hall-kit rooms, lit evenly with pale windows, read
as having lost their light (the developer noticed at once). A hall that does not call it is drawn
exactly as before.

**Rooms of one kind differ by seed.** A dormitory deals how many sleep in it and whether in bunks or
on pallets, where its window is, what stands down the aisle; a landing how many doors and where.
`python3 tools/area_art/similarity.py <run.json>` (on a run of seeds 1,2,3 at one hour) lists the
kinds whose seeds are one picture, and the pairs of kinds most alike.

Glyphs: whatever a ramp, a sprite or a stamp uses must exist in one of the game's two fonts. Run
`python3 tools/glyph_audit.py` (needs `pip install fonttools`) after adding any character outside
ASCII; a missing one draws as a box in game and nowhere else.

### Scenes drawn in true perspective

`l.Scale(d)` is the kit's soft perspective, right for trees, tufts and far things and wrong for
architecture seen close: under it a wall fifteen units high at the foot of the picture stands below
eye level. Three kinds paint their own geometry in a scene class beside the generator, and are the
pattern to follow when a place is a built or carved thing seen from inside it:

- `RuinScene` (`kinds/Ruins.cs`): the eye 5 units up (a unit is about a third of a metre), things
  placed by lateral offset and distance (`SX`, `SY`, `Sc`, and `D(z)` for the kit's depth when the
  kit draws a tree there). Faces of wall (`Wall`, `PaintFace`: ashlar, courses broken off a block at a
  time, arches, ivy, a stone set in it), columns, fallen blocks and drums, drifts of sand or turf. Ten
  compositions, chosen in `RuinArt.Choose`: an anvil or a chest, then `Terrain`, a statue, a ruin
  inside a living place (`Landmark` not `Ruin`), rubble among several areas (`Sibling`; a castle's
  alternate wall and tower), `Built`, and
  last `Deal`. Keep the country ahead of the features most areas have: rubble lies in nearly every
  ruin, and checked first it made every ruin outside a ruin site the same fallen gate.
- `MoatScene` (`kinds/Moat.cs`): the curtain and its towers across the water, its reflection, the
  bridge; castle, fortress or star fort by `Landmark`.
- `RavineScene` (`kinds/Ravine.cs`): the valley raycast per sub-pixel, with a depth buffer for the
  sprites on its slopes.

## The loop

```bash
cd tools/area_art
dotnet run -c Release -- $S/x.json 160x80 '^(Carr|Fen)$' 1,2,3 day,night  # $S = your scratchpad
python3 sheet.py $S/x.json $S/x.png 2 6     # half the cell of an 80x40 sheet: the size it is seen
```

`ART_CTX` draws the gallery against a place instead of none:
`ART_CTX="landmark=Castle,near=0.8,terrain=Mountain,features=Rubble|Statue,sibling=1,siblings=4"`.
To see the pictures of real places, `dotnet run -- --area-art-tour <out.json> [filter] [ids] [hours] [all]`
builds every location factory at the given ids and draws each outdoor area (every area with `all`) as a
visit would; `sheet.py` sheets its JSON, and the `<out>.spec.jsonl` beside it names each picture's
generator, seed, hour and surroundings so another build of the generators can draw the same set.

Then Read the PNG. Look at it the way a player will, at a glance: can you name the place without
the caption? Is the one thing that makes it itself the first thing the eye finds? Does night read
as night and stay legible? Iterate on the generator, not on the converter, unless every picture is
wrong the same way.

At 160x80 a picture costs 40–110 ms (the slowest about 165); the harness lists anything over
200 ms (60 ms at 80x40). The game draws it on the main
thread the moment a scene opens (`TellSceneAsync`) and caches it, so a slow generator is a hitch in
that frame: keep under the harness's limit.

To show pictures to the user, render a sheet at `cell=7` or so (14 for an 80x40 run) and send it; the gallery page
(`.html` output) is the richer form, and the published gallery artifact is built from it.

## Verifying

- **`--area-art-audit`** (in `run_tests.sh audits`): every concrete `Area` subclass has a
  generator; every generator draws at all four lights and three seeds without throwing, at 160x80,
  not almost blank, in the three hues. Notes generators nothing registers and the slowest five.
- **`cli/system/scene_observation.cli`** and **`scene_observation_getup.cli`**: the box opens on
  arrival, on a new area and on a new hour, shows the whole picture under `--cli`, is read again
  under the pointer on the eye before the area's name (`point scene`) and opened again by a click on it
  (`click scene`), and the get-up opens on the sleeper. `scene_observation_childhood.cli`: the
  first memory opens the box on the childhood's `MemoryArt`, and no later one opens it again.
  `inspect scene` reads the box (`picture="Area · Period" caption= revealed=a/b`) and every scene
  told this visit. The box does not open by itself under `--cli` without `--scene-observation`.
- In the running game (`playtest`): the scene box at the top of a visit, and opened again from the eye before the area name.
  `--area-art-size 60x30` gives every picture another room on screen, for trying one in the real box.
- The pictures are drawn at 160x80 in the half cells of the terminal's fine layer, in the room of
  80x40 (see "The scene box" in `src/game/CLAUDE.md`); `--area-art-coarse` draws them at 80x40 in
  the terminal's own cells. A generator tuned in cells rather than by `l.K` and depth shows it at
  once at 160x80 — the trees of a wood nearly vanished. Sheet a 160x80 run at half the cell you
  would give an 80x40 one (`sheet.py … 2 6`), so it is seen at the size it is played.
  `cli/system/scene_observation_fine.cli`, `scene_observation_coarse.cli`.
