# Working under `src/game/`

The rules, contracts and gotchas for the game systems themselves. The root `CLAUDE.md` carries the
project-wide rules; this file carries everything that only matters once you are editing game code.

## Saving

**One save, no slots, no manual save.** `%APPDATA%\Cathedral\save.json`, written automatically at the
start of every world-travel phase and at no other point. **New erases it. Death erases it** — all
three causes, in `TriggerDeath`, so a force-quit at the death screen cannot outlive the character.
The main menu's **Continue** does two jobs from one button: resume the session in memory if there is
one, otherwise load from disk.

**Every failure is the same silent refusal**: a missing, corrupt, wrong-version or wrong-seed save
reads as no save, and Continue simply greys out. There is deliberately no migration and no partial
read — `SaveGame.CurrentVersion` confines a save to the build that wrote it, which is what lets
`PartyState.Rebuild` treat an unknown content id as corruption and **fail closed**. A partly-restored
character is worse than a refused load when there is only one save.

### What is stored, and the rule for adding to it

Six things: the master seed, the **world variant**, the clock, the avatar's vertex,
`Dictionary<int, LocationInstanceState>` verbatim, and the party. Nothing else feeds a scene build —
the world is a pure function of the seed and the variant, a scene of its location id, and so is the hour a
visit opens at (`SceneFactory.ArrivalPeriodFor`, a daytime period hashed from the id).

A seventh field is a check rather than a fact: **`HistoryHash`**, the fingerprint of the world's
generated history. The history itself is regenerated with the terrain (see
`src/game/history/CLAUDE.md`), and Continue refuses a save whose history comes out hashing
differently, since that can only mean the generator stopped being deterministic.

**The variant is normally redundant and is stored anyway.** `WorldVariants.ForSeed` derives it from
the master seed, so on any ordinary run the save says the same thing twice. `--world-variant` is what
makes it load-bearing: under that flag the terrain is not the terrain the seed names, and a save
continued without it would put the avatar back on a vertex that is now open ocean, with every
location it remembers hanging off vertices that are somewhere else entirely. Nothing about that would
throw. `TryContinueSavedRun` refuses a variant mismatch exactly as it refuses a seed mismatch, and
naming the flag to pass.

**Locations and the party are persisted by opposite means, and that is deliberate.**
`LocationInstanceState` is plain data shared *by reference*: `AttachTo` hands its dictionaries to the
scene, gameplay writes land in the saved object, and there is no save step at all. The party cannot
work that way — it is polymorphic, reference-shared and full of get-only collections — so it is
*captured* into `PartyState`, which carries the same four-rule contract in its doc comment, with rule
three inverted (**captured, not shared**).

**Adding a field to a party type means three lines**: one in `PartyState.Capture`, one in
`PartyState.Rebuild`, and one in `SaveAudit`. The audit is what makes that mandatory —
`dotnet run -- --save-audit` reflects over the party types and fails naming any public member that is
neither persisted nor recorded as derived. It exists because this failure is otherwise *silent*: the
round-trip test compares a capture against itself, so a field captured nowhere matches perfectly.

Three hazards the rebuild is written around, all of which produce quiet wrongness rather than a crash:

- **`ModiMentis` and `LearnedModiMentis` are the same `List` object.** `Rebuild` re-aliases them; two
  lists means every read path silently diverges from every write path.
- **Memory slots hold the *same instances* as `ModiMentis`.** Serialised inline in both places you get
  two objects, and consolidate/archive/reject silently no-op. `save roundtrip` asserts the topology
  separately, because a value comparison cannot see it.
- **Restore order is load-bearing**: organ scores before `InitializeMemory()`, or the modules come out
  the wrong size and every saved slot index lands elsewhere.

And one that reaches past the party, because a field is stored **as-is** rather than captured:

- **An abstract or interface-typed field must declare `[JsonPolymorphic]` and a `[JsonDerivedType]`
  per subclass.** `System.Text.Json` writes such a field by its *declared* type, so the subclass's own
  fields go missing in silence, and it refuses to read one back at all — which
  `SaveFile.Read` catches as corruption, so **one such field makes the entire save unloadable**.
  The old `RoutineStep.Constraints` was exactly this: every saved routine lost its constraint data,
  and the first player to record a routine lost the save. `Routine` itself is now abstract (one
  subclass per kind) and carries the attributes; a new kind needs its own `[JsonDerivedType]`. It is
  saved inside `MentalMap.Routines`, in `PartyState.MentalMaps`. Only
  the `cli/system/routine_*.cli` scripts reach a routine, so they carry the `save roundtrip` covering
  that branch — `save_roundtrip.cli` stacks breadth of party state by flags, and no flag records a
  routine.

### The seed is per run, not per process

The world derives from the master seed, and that seed locks before the window opens — so the save's
seed is **peeked in `Program.cs` before `GameRng.Initialize`**, and a continued run therefore builds
its world on the seed the process already holds. `--seed` still wins outright, which keeps every
scripted run reproducible and means a save from a different seed is simply unloadable.

**A launch that names no seed gets `Config.Rng.BootSeed`, a constant** — not the clock, as it was
while the world was built at startup. Nothing visible hangs off it any more: a run takes its seed
from its moon or from its save, so the boot value governs only the stretch before any run exists,
and there is no reason for it to differ between launches.

**Nothing is generated at startup.** A world belongs to a run, and until New or Continue there is no
run to own one — the launcher sets `GlyphSphereCore.WorldRenderEnabled = false` and the sphere stays
empty and undrawn, so the main menu and the world-selection screen open on nothing but stars. Both
entrances then build one: New through `StartNewRun(worldSeed)`, Continue through `GenerateWorld()` on
the seed already peeked out of the save.

`StartNewRun` is the whole of it — `GameRng.Reseed` (which also clears the streams),
`GlyphSphereCore.RebuildForNewSeed`, `MicroworldInterface.RegenerateWorld` — and it runs for *every*
New, including the first. It used to exempt the first New of a process, because that process had
booted with a world nobody owned yet; that exemption went with the boot-time generation that created
it, and with it a class of bug where the first run and every later one took different paths through
the same code. Note **three** things come off the seed, not one: terrain, per-vertex pathfinding
noise, and per-edge travel jitter. Regenerating only the terrain lays a new world over the old
world's travel costs.

### Which world: the moons

`GameMode.WorldSelection` is where a new run's seed comes from. The screen is the star sphere with
the world not drawn behind it, and the moons in it — the `'O'` glyphs, 383 of them — are clickable.
Each stands for a world: `SkyMoons` maps an ordinal to a name and to `WorldSeed(ordinal)`, and
CONFIRM feeds that seed to `StartNewRun`.

**The box also names what KIND of world the moon is**, and can only do so because
`WorldVariants.ForSeed` is a pure function of the seed rather than something the generator decides
along the way — one of twenty variants, each shifting the thresholds the terrain is read through (where
the waterline sits, how high the treeline is, how much of the land is worth farming, and — for the
ten climate variants — how far the world is set toward heat or cold; see `ClimateRule`). Like the seed
above it, the World row follows the **chosen** moon and not the hovered one: it names what CONFIRM
will hand over. `--world-variant-audit` is what keeps all ten playable; see the `audits` skill. CANCEL and Escape both go back to the menu, having spent
nothing — the save is not deleted until `StartNewRun` runs. **A press on empty sky releases the
choice** without leaving the screen: `MoonClicked` fires with -1 rather than not firing, which is the
whole of that rule.

**Hovered and chosen are two states, not one.** They are held at the same time and drawn
differently — chosen is larger and white, hovered smaller and yellow (`SetSelectedMoon` and
`SetHighlightedMoon`, ranked in `RewriteMoon` as blanked > chosen > lit) — so a player can weigh a
second moon against the one they hold without giving it up. The box reads them on separate lines for
the same reason: one line says what CONFIRM will take, the other what the cursor is over.

**The sky is not seeded from the master seed, and must not be.** It is drawn from
`Config.SkyCloud.SkySeed`, a constant, so that the third moon is the same moon with the same name
over the same world in every run on every machine. Seeding it from `GameRng` would mean the moon a
player just clicked no longer existed the moment they clicked it — clicking it is what changes the
master seed. This is one of the two deliberate `new Random(constant)` calls in the codebase.

The moon of the world you are standing in is blanked out of your sky — by `SetHiddenMoon`, which
shrinks its quad to nothing rather than painting it black (black is still a black square, and clear
depends on whatever blend state the sky pass inherits). Confirming a moon hides it; continuing a save
hides whichever moon matches the save's seed, if any does.

**`--seed` skips the screen.** It has already named the world, so New goes straight to
`ProtagonistCreation` — which is what keeps the whole CLI suite working, since every script passes
it. The distinction that makes this safe is `Config.Rng.SeedPinned`: `Program.cs` also writes a
*save's* seed into `Config.Rng.Seed`, and testing that field alone would skip the screen whenever a
save merely existed.

**Reloading re-rolls anything random that follows the save**, because RNG stream *positions* are not
stored. This is a known and accepted save-scum vector, not a bug. The fix, if it is ever wanted, is a
per-stream draw counter in `SaveGame` — cheap to add precisely because `GameRng` owns `_streams`
centrally.

### Which people: the species box, and the two steps of creation

**A human is one of a world's peoples, and the peoples are generated, never written.** The game's
`Species` stays `HumanSpecies` for every one of them — the anatomy, the wounds, the minds a body can
hold and every `is HumanSpecies` test are the same — and a `People` rides beside it on the member
(`PartyMember.People`). Beasts and reptiles have no people and keep their written species.

- **Four to twelve a world, from the seed alone** (`Peoples.Of(worldSeed)`, cached per seed, on
  `GameRng.ForWorld` streams): the same moon gives the same peoples in every run, **before its terrain
  is built** — which is what lets the species be chosen over the sky before a run is spent on the
  world — and drawing them moves no other stream.
- **A people is a name, a look and five pools.** The look is the five things a portrait is drawn from
  besides sex and age (skin, eye colour, hair colour, hair shape, eye shape). The pools are organ
  points, one per region of the body (`Peoples.Regions`: encephalon, visage, trunk, upper limbs,
  lower limbs), and keep three rules, which `Peoples.Fault` states and `--portrait-art-audit` checks on
  every people of a spread of worlds: they add up to `TotalPoints` (50, of the 93 the whole body
  can hold), each holds at least one point, and none holds more than one short of every
  organ of its region at its full score (`MaxPool`). A people is good at something by being worse at
  something else. **Every point is counted from 0, the first one too**: they used to be counted above
  a first point every organ had for nothing (28, a region at least one point over its organs), and the
  developer asked for a pool that may be too short to give each organ of its region a first point.
  **The points are dealt by capacity** (`DrawPools`: a region drawn in proportion to its leaning times
  every organ of it at its full score), so each region expects the same share of what it can hold, about
  54%. They were 56 (2 a part) dealt by the count of parts, and the limbs, whose organs top out at 2 and
  3, expected 8 against a cap of 9: one people in two had each limb pool full (9/9), which the developer
  noticed, and asked for less, dealt by capacity, after plotting the distributions. A limb is now full in
  about one people in eight. **About one people in three is short somewhere** (the audit reports 138 of
  390, most in a limb): how lopsided a people may be is `Peoples.LeanFloor` (0.7), the least a region's
  leaning is as a share of the most before it is squared. At 0.15 with 56 points by parts it was 278 of
  390, at 0.48 107. **The world's stream gives the pools what it always gave** (the leanings, and 23
  points, one draw a point) and the rest come from `peoples-points` (`DrawPools`): drawing more from `peoples` would have given every
  people after the first another look, name and accent, and every person of every place another name.
- **Where they live is coherent the way the climate is** (`PeopleGeography.Build`): each people has a
  Perlin field of its own over the sphere, read as the mean over a region's land cells and blended
  three times, half and half, with the neighbouring regions' (`SmoothingPasses`); a region is peopled
  by the **three** that score highest there, in proportion (a softmax), and a share under 8% is
  dropped. **The field alone was not enough**: bordering regions shared a fifth of their mix, barely
  more than regions far apart. `inspect peoples` measures it (`border-overlap=`, the mean over borders
  of the sum of the smaller shares, against `apart-overlap=` for regions of one landmass that do not
  border); with the blend it reads 66–88% against 12–30% on seeds 42, 7 and 1234. An island reads the
  field alone. A people that comes out on top nowhere is given a homeland
  where it fell least short. `MicroworldInterface.BuildPeoples` publishes the result as the world is
  built (`WorldPeoples`, as `Money` publishes its coinages); `inspect peoples` reads it.
- **A person of a place is drawn from where the party stands** (`WorldPeoples.SampleHere`, in
  `NamedNpcArchetype.Spawn`, off the name seed), and named in that people's way
  (`NameGenerator.GenerateHuman(male, rng, people)`, the people's `Accent`). **Because a person's
  body, skills, traits and wares are rolled off a stable id that holds the name**, every human NPC of
  every scene became somebody else when the peoples came in — expected, and the scripts that named a
  person were updated. With no world published (the audits, the main menu) a human has no people and
  is named as before.

**The species is chosen over the sky.** CONFIRM on a moon no longer starts the run: it opens a box
of that world's peoples over the sky (`SpeciesSelectionRenderer`), each with its name, its look, its
five pools and a sample face (`PortraitPictures.ShowSample`, drawn off the main thread). **The samples are
drawn one at a time**, never two at once, since they are never shown together: one lane (`Enqueue`, `Lane`),
and only the people looked at is drawn, after the one being drawn if any: none is drawn ahead, since a face
is drawn each time it is shown. A sample is filmed only while it is looked at (`Job.Record`, asked before
each frame through the recorder's `Filming`), so one left stops. A conversation's faces are not on the lane:
they are drawn side by side (`Show`, `Warm`). **Every
sample is drawn as an ethnographic plate** (`Plate`, `Sitters.Draw(…, plate)`): the one composition
for every people, so the box reads as the pages of one atlas and only the faces differ — further
back, more of the torso, bare-headed and plainly dressed, nothing in the hands, square to the
camera under the same light, `PL. <n>` and the people's name on it, and **measured** as an
anthropometric plate is (`Hollow.PlateMeasures`, the developer's ask): discreet white marks on the ground,
never on the figure — a ruler down the left side, a bracket beside the head from the crown to the chin with
dotted leaders, and callipers closing on the face at the eyes and on the shoulders at their breadth, read off
the figure as it was cut, so what is measured is each people's own proportions. Each mark has its figure beside
it, in centimetres at a made-up 0.82 a cell (the ruler every sixteen rows, the head's height, the two breadths),
written whole where it fits on the ground or not at all. The seed's garb, pose and
jewels are put aside; the person (face, build, hair) stays. `tools/portrait_art -- plate` draws
plates. CANCEL and
Escape close the box and leave the moon chosen; CONFIRM there is what calls `StartNewRun` and then
`Protagonist.BecomeOf(people)`. **`--seed` skips both screens**, as before: the protagonist is then
one of the people most of the country they wake in are (`WorldPeoples.MostCommonAt`, set in the
`Protagonist` constructor), and nothing else changes for the suite.

**Creation is two steps** (`CreationStep`):

- **Anatomy**: the organs, with **no global pool** — the points are the people's five pools, a
  region's header saying what its pool has left, and a raise is refused when its region's pool is
  empty whatever the others hold (`BodyArtViewer.RegionPools`). The name is no longer chosen here.
  **The body opens with every organ at 0** (`Protagonist.OpenBody`, from the constructor and
  `BecomeOf`) and every pool whole: the player places all 50 points (the developer's ask; a region
  that could give each organ a first point used to open with it given). With no people (the audits'
  protagonists) it opens at 1, as it always did. A body at 0 reads as female (genitories), so
  `run_tests.sh` passes `--organs all=1` ahead of every script's flags (a second `--organs` goes over
  the first), and **the constructor applies `--organs` between opening the body and drawing the name**:
  the name is drawn for the sex the flag sets, which kept seed 42's "Cynewulph Fairbourne" that seven
  scripts name, and `--weapons` and `--grant-item`, which hand things out before creation, are placed
  by arms that have a score. It is applied again at acceptance. `BecomeOf` opens the body again, bare,
  so a species chosen over the sky shows the creation screen as a player sees it.
  **RANDOM** (the footer, over BACK and CONTINUE) deals every point still left, one at a time, to an
  organ part drawn uniformly among those under their full score whose pool has a point left
  (`BodyArtViewer.FillRandomly`, the `creation-random` stream); with nothing left it opens the body
  again and deals it all anew. **BACK** lets the run go unplayed (`BackFromCreation`): the peoples box
  of the same moon reopens with the same people chosen, or the main menu under `--seed`. The save was
  already erased by `StartNewRun`, so Continue greys out; and the next `StartNewRun` spends no demo
  run (`_unplayedRun`), since going back a screen must not cost one.
- **Portrait**: the face and the name, and two buttons only, NEW NAME and NEW PORTRAIT. The name is
  drawn in the people's way and for the sex the genitories set on the step before. The face is
  `PortraitPictures.Show(member)`: the kit in `src/game/art/portrait/` (`tools/portrait_art/`
  builds the gallery from it), seeded from
  `PartyMember.PortraitSeed`, 80x80 in the half cells of a 40x40 room. NEW PORTRAIT draws a new seed
  from the `protagonist-portrait` stream. BACK and CONTINUE stand under the two buttons on this step
  (in the footer on the anatomy step), the four one group under the face; BACK returns to the anatomy
  step with the organs as they were left.
- **A face is a sculpture, filmed and cut in characters** (`src/game/art/portrait/`, namespace
  `Cathedral.Game.PortraitArt`, beasts in `.Bestiary`). Three stages, the same for a person and a beast:
  - **The bust** (`Gen.Make`, `Bust`, `Kit`, `Sdf`; beasts `BK.Make`, `BeastAnat`): a signed distance
    field of a head, a neck, a torso, arms and hands in a pose taken from medieval painting, with its
    garb, collar, jewel and what the hands hold, all drawn from the seed. The argument values the game
    passes (`HumanArgs`: sex, age, skin, eyes, hair colour and shape, eye shape) model the head as well
    as tint it: a slanted, almond or round eye is a different lid, a curly head of hair a different
    volume. `Gen.Given` is the look the bust is asked for, `[ThreadStatic]` because two faces are
    drawn at once, and kept on the `Bust` (`Given`) for the later stages. **A woman is drawn as one at
    eighty characters**: her build and nose are drawn from weights of her own (more fine and plain faces,
    small and straight noses), her jaw, chin, brow ridge and face are smaller (`Face2a`), her nose finer and
    her mouth fuller (after `Face2b`), her neck slimmer, and her hair mostly long, braided or netted
    (`Garb3`): a bun or a crop seen from the front read as a man's. **Long hair falls in front of her
    shoulders** (`Bust.FrontLocks`: two locks from the temples, past the ears, onto the breast, kept off the
    cheek), where a man's falls behind him: the hair framing the face to the shoulders is what says a woman.
    **What she wears on her head leans her way** (`Wardrobe.Lean`, over her role's weights): less often what
    hides the hair and reads as a man's (a helm, a kettle hat, a skullcap, a cap, a brim, a coif, a hood),
    more often a veil, a wimple, a barbette, a hennin, a kerchief, a circlet, a **chaplet** (`Headgear.Chaplet`,
    `Kit.Chaplet`: a wreath of leaves on the hair let down, a woman's only, in every role but the soldier's)
    or nothing. `tools/portrait_art`'s `garb=` asks for one headgear. A plate is bare-headed whatever the seed
    (`Garb3` forces `Headgear.Bare` for it, `Draw.LookOf` asks for it).
  - **The render** (`Renderer.Run`, `BeastRender.Run`): ray-marched at 640x640 over
    `ProcessorCount - 1` threads (`Kit640.Options`), with a segmentation map (skin, hair, eye, pupil,
    lip, teeth, cloth, metal, ground: `Seg`) and the face's features located (eyes, pupils, mouth, nose).
  - **The film** (`Film.Expose`, `Film.Push3`) and **the hollow cut** (`Hollow.Make`, `BeastHollow.Make`,
    `Cut`): exposed as film pushed three stops (grain, halation, crushed blacks), then cut into 80x80
    half cells by glyph shape (`Cut.Fit` against `GlyphMasks`, the masks of the game's own atlas, baked in),
    and coloured by the segmentation: skin, hair and eyes take their argument's colour within the three
    hues, a hair's glyphs follow its shape, the pupils and teeth are lit past the gloom, and a woman's lips
    and hair are lifted as a jewel is. `Cut.ToArt` makes the `Art` every screen draws.
- **What a person wears and holds fits their walk of life** (`Wardrobe`, `Role`). A named NPC's
  portrait is drawn for their `SocialCategory` (`NamedNpcArchetype.SocialOf(ArchetypeId)`, read by
  reflection over the archetypes; `PortraitPictures.RoleOf`): each of the eight roles (`Role` keeps
  the order of `SocialCategory`) has an `Outfit` — weights over headgear (`Headgear`), pose
  (`Gesture`), collar (`Neckline`) and jewel (`Trinket`), a chance of a tonsure and of an eye patch —
  and the seed draws inside it (`Wardrobe.Mask`): a soldier under a kettle hat or a helm with a spear or
  a sword and a gorget, a priest tonsured or mitred, praying, blessing or holding a candle, the sign of a made-up faith (`AreaArt.Sign`, never a cross) at
  the throat or on the staff, a peasant in a hood or a kerchief with a hammer or a bowl, a pauper hooded
  or bareheaded holding out a bowl. What is
  absent from a role is never drawn for it. A few are by sex (`Wardrobe.Fits`: a veil, a hennin, a wimple, a chaplet
  or a barbette only on a woman, a mitre only on a man). The protagonist, a companion recruited from no
  archetype, and the plates have no role and draw from everything. `--portrait-art-audit` counts each
  role's wardrobe and fails one under `MinHeadgear` 6, `MinPoses` 9, `MinCollars` 3 or `MinTrinkets` 3, or a
  `SocialCategory` with no `Role`: **a new category needs an outfit**.
  `NamedNpcArchetype.Spawn` sets `EnemyCombatant.ArchetypeId`, which it never used to; it is saved with a
  recruited companion as before.
- **A face is seen being made** (`Loading.cs`). The render can hand out its intermediate state
  (`Recorder`, `Snap`): the clay as it is marched band by band, then the shadow pass, then the paint, each
  put through the same film and cut (`Loading.Frame`, a scan line at the band being worked) and published
  no oftener than every 150 ms of render time. Only the picture is taken on the render's time (its clock
  stops for it); the frame is filmed and cut on a thread of its own while the render goes on, one at a
  time, a chance that comes while one is being made passing (`Recorder.Finish` waits for the last, so no
  frame comes after the portrait). The recorded render is the same arithmetic as the plain one and **the
  final picture is the same either way**; `--portrait-art-audit` films a soldier and a wolf and checks
  it. `tools/portrait_art -- frames` writes them.
- **A face being made is heard** (`PortraitPictures.Pulse`, asked every tick by
  `LocationTravelGameController.UpdatePortraitSound`): while a face a screen shows is still forming, the
  brown-noise wash a model call is heard under plays (`AmbianceEngine.SetPortraitWash`, a stream of its own
  beside the filter's, since a face forms over screens whose filter is somebody else's, and silent while the
  filter's own wash plays), and each new frame ticks with the hover's sound (`SoundEffectType.HoverTick`:
  the sound without the hover's dither pulse, which every 150 ms would keep the screen pulsing). On screen is
  asked of the screens themselves: a face counts while one asks for it every frame (`Show`, `ShowSample`;
  `Warm` sets faces drawing without showing them). A face drawn whole at once makes no sound, so nothing is
  heard under `--cli` without `--portrait-frames`. The log says `[portrait-art] a face forms: wash on` and
  `faces formed: wash off, <n> frame ticks`; `inspect music` ends on `portrait-wash=yes|no`.
- **A face costs about a second and a half on four cores** (640x640 on three threads; a beast about 1.2 s),
  filmed about 2.2 s, which is why it is never drawn on the main thread and why it is filmed. It took 3.7 s
  (5.5 s filmed) before three economies, each leaving the picture as it was but for a few glyphs in a
  hundred: **the march starts where blocks of rays found nothing** (`Renderer.StartDepths`: blocks of 16, 4
  and 2 pixels marched along their middle by the distance less the block's half diagonal, safe for every ray
  in the block because the camera is orthographic; a pixel then takes a few steps, not eighteen; the beasts
  too); **the shadow and the occlusion are made at every other pixel** (`Renderer.Sparse`, the pixels between
  filled from four neighbours that agree and lie on the same surface, made exactly where not); and **a
  normal is four samples, not six** (`Renderer.Normal`). `tools/portrait_art -- profile <spec|kind>` prints
  what each stage costs. A frame is some 70 ms (the film's seven noise fields are made once for the whole
  animation, `Stock`, and the grain's are turned each frame). **Under `--cli` a face is not filmed**
  (`PortraitPictures.Films`), as every picture there is shown whole; `--portrait-frames` films it.
- **The kits are always optimised** (`lib/ArtKit/ArtKit.csproj`): `src/game/art/area/` and
  `src/game/art/portrait/` are built as a library of their own with `Optimize` on, and the game references it
  (its csproj removes both folders from its own compile). Unoptimised, a face took twenty-five seconds in a
  Debug build. Both kits must stay self-contained — nothing in them may use a game type, or the library will
  not build; the game's own code that uses them (`AreaPictures`, `PortraitPictures`, the audits) stays in the
  game and reaches their internal types through `InternalsVisibleTo`.

**The save keeps the people's index and the portrait seed** (`MemberDto.PeopleIndex`,
`PortraitSeed`; `SaveGame.CurrentVersion` 13). The people itself is never saved: `RestoreMember`
takes it from `Peoples.Of(GameRng.MasterSeed)`, which the seed already names, and an index the world
does not have is corruption, refused like any other.

**The Semblance tab** (`SemblanceMenuRenderer`, first of the protagonist screen's tabs and the one it
opens on; S from any phase the menu opens over but a fight) shows the selected member's face in a
double frame and the general figures beside it: people and anatomy, sex (humans only), age and days
left (in days: the lore has no year, and its round is not the same length on every world; a human's
species is their people's name alone), health and wounds, weight, vital heat, black bile, beauty, noetic points, minds and organs, and
under the face the people's look. A beast's face is `Beasts.Draw` of its kind. `inspect semblance`
reads `semblance member= face=shown|pending portrait= people=`, then one `semblance <figure>=` line
each; `cli/system/semblance.cli`.

**A face is drawn off the main thread, and every screen that shows one asks without waiting**
(`PortraitPictures.Show`, the work started on the first ask). It answers a `Face`: the latest
loading frame, or the finished picture (`Done`), and a `Version` that moves with each frame, so a
screen that does not repaint every frame (the Semblance tab, the portrait step) redraws when it
changes. **Faces shown together are drawn together**: each is a task of its own, each render spread
over the cores, so a conversation's two faces both form at once rather than one after the other
(`Warm` starts a list). `Ready` is the finished picture or null; `For` draws and waits, with no
frames, for what cannot wait. **A face is drawn each time it is shown, never kept** (the developer's ask):
a screen asks for it every frame it is open, done or not, and a finished face no screen has asked for in a
second (`ForgetMs`; one set drawing by `Warm` and never shown, in twenty) is forgotten by `Sweep`, which
`Pulse` runs every tick, so the next screen to show it draws it again from the start, its making seen and
heard: the Semblance tab opened again, another conversation, another people looked at and back. While it
is open the same drawing is kept, by the look, seed and role. Each drawing's `Version` starts apart from
every other's, so a screen never takes a new face for the old one. Before the first frame the screen draws "a face forms…". The CLI's `wait` holds until every face
on screen is finished (`CliIsIdle`: the species box, the portrait step, the Semblance tab, the
conversation's two faces).

### Testing it

**Saving is off by default under `--cli`.** Autosave fires on every entry to the world map, so
without that rule every scripted run would overwrite the player's real save, hundreds of times per
suite. A script that is actually testing saving passes `--save-path <file>`, which turns it back on
against a file of its own; `--no-save` disables it outright.

| | |
|---|---|
| `save roundtrip` | capture → serialise → rebuild → re-capture → compare, plus the reference-topology check. Fails naming the first field that did not survive. Append it to any script after doing something interesting. |
| `inspect save` / `inspect savefile` | the live run / what is on disk, for `expect-state`. **Not `expect`** — that scans the rendered terminal and never sees them. |
| `save dump` / `save read` / `save write` / `save erase` | print or force, for diagnosis |
| `pause` | opens the main menu. Escape is handled in the launcher's key hook, not `OnKeyDown`, so `key escape` never reaches it and the menu is otherwise unreachable from a script |
| `click end-run` | the death screen's END RUN button |
| `inspect menu` | which menu buttons are enabled — a disabled button differs only by colour, so this is unassertable from the screen |
| `--black-bile` | fills every humor queue with black bile, so the next journey starves. The only death a script cannot otherwise stage (old age uses `--advance-days`, wounds `--start-fight` plus `fight-end death`) |
| `click moon` / `click world` | drive the world-selection screen. A script that wants it must run **without** `--seed`, which skips it — `cli/system/world_selection.cli` does, and is reproducible anyway because the sky is a constant |

`cli/system/save_*.cli` and `cli/system/death_*.cli` cover the lifecycle in-process.
**`tests/save_reload.sh` is the two-launch check** — save, quit, relaunch, Continue — and is
deliberately *not* wired into `run_tests.sh`, which launches the game once per script and so cannot
express a test spanning two processes. Run it by hand before a release.

### Escape, and the phases it must answer

**`LocationTravelGameController.HandleEscape` is the whole rule, and every `GameMode` is listed in
it — including the ones that deliberately do nothing.** The main menu is the only screen carrying an
Exit button, so a phase Escape does not answer is a phase from which the game cannot be quit; and
the gap this replaced was a phase nobody had thought about rather than one somebody had decided
against. Silence is therefore not allowed to mean "no": a mode that should not reach the menu says
so, and says why.

| | Escape |
|---|---|
| Fighting | cancels the armed skill or move target; pauses when nothing is armed |
| LocationInteraction, ChildhoodReminescence, GetUp | closes the scene box when it is open; otherwise pauses **as an overlay**, leaving the map standing |
| Dialogue, Working, Gathering, Trading, EncounterPrompt, WorldView | pauses. None of them is cancelled by it — walking out is the footer INTERRUPT / LEAVE / ENGAGE button's job |
| ProtagonistCreation | pauses. Not a running phase, but a screen with no other way off it |
| ProtagonistManagement | back where it was opened from, the same press as its Back button: the main menu, or — opened by a tab's letter (S, A, I, P, J, M, H, C, B, from any phase the menu opens over but a fight) — that phase |
| Settings | back to the main menu — the same press as its Back button |
| MainMenu | resumes `MenuReturnMode`, or nothing at all before a run has started |
| LLMLoading, Traveling, Death, DialogueDemo | **nothing, on purpose** — see the reasons on each case |

Three things that had to move with it, and each was its own bug:

- **The CLI's `pause` calls `HandleEscape`.** It used to carry a second, simplified copy of the rule
  ("anything that is not the menu opens the menu"), which is a test that cannot fail: `pause` opened
  the menu during childhood reminescence, so a script saw a working pause menu in the one phase
  where a player pressing Escape got nothing. Two copies of a mode list means the CLI is testing a
  paraphrase. `cli/system/pause_early_phases.cli` and `pause_later_phases.cli` walk the phases a
  script can reach.
- **`MenuReturnMode` covers the narrative phases separately.** Exploration, childhood and get-up all
  run on one `_narrativeController` with `_isInNarrativeMode` set, and are otherwise
  indistinguishable — so the flat `LocationInteraction` it used to return would have resumed
  childhood *into exploration's mode*. `_narrativePhase` records which of the three is live. Two
  more phases are derived from the object that draws them: `_protagonistCreationRenderer` and
  `_pendingEncounterNpc`.
- **`OnEnter…` must distinguish resuming from starting.** Every phase whose `OnEnter` builds a scene
  throws the previous one away on a second entry — so resuming childhood from the menu would have
  restarted it from its first reminescence. `ResumeLiveNarrativePhase` is that guard, and it is the
  same one `OnEnterLocationInteraction` has always carried inline.

### What a fight is made of

Three rules the rest of the fight code assumes, all of them recent:

- **A buff costs vital heat, not dice.** `FightingSkillEffect.Buff` — the five viscera skills plus
  Sprint and Jump — has no target and nothing to hit, so it rolls nothing. It costs
  `clamp(10 − level, 1, 10)` vital heat, which means **level makes a buff cheaper, not stronger**,
  and its whole effect is the `FightStatusEffect` returned by `CreateBuffEffect`. A consumption box
  plays for `VitalHeatBoxDuration` and hands the turn straight back — no Continue button, because
  there is nothing to decide.
- **Defence is a number of dice, so guards are bought rather than rolled.** Parry, Dodge, Cover and
  Defensive Posture cost CP and immediately grant `+TotalDice` to the defence pool for the turn.
  Feint is the one self-targeting skill that still rolls (someone has to be convinced) and its
  sixes become bonus attack dice. **No self-targeted roll can ever produce a wound** —
  `FinishAttackResolution` routes them to `CreateRolledEffect` instead. That guard is not
  theoretical: it is why a parry used to be able to injure the person parrying.
- **Adjacency is 8-way, including for attacks.** `FightResolver.IsInSkillRange` is the single
  definition, used by both the player's target highlighting and the AI's candidate filter. Range is
  Euclidean (so a bow's reach stays circular) *plus* the eight surrounding cells always count.
  Without that exception a diagonal neighbour sits at distance 1.41, out of melee range 1, and two
  fighters could stand side by side unable to swing at each other — which is what made enemies walk
  up to someone and then pass their turn.

A "this turn" effect expires in `Fighter.EndTurn`, not `StartTurn`: the start-of-turn pass only
comes round after every other fighter has acted, which would stretch it to a full round. Cold Blood
genuinely wants the round (it fires while enemies attack) and so leaves `OnTurnEnd` alone; Blood
Lust lasts the whole fight and expires nowhere.

### Opening a fight: the first blow

**`attack` used to be a doorway and nothing else.** It rolled, it printed nothing a player could
read, and the fight began with both sides untouched — so the one thing the verb was *for*, hitting
somebody, happened only after the fight screen had replaced the narration. `FirstBlowOutcome` is the
swing itself, and it is assembled in three steps that each answer a different question.

**What can this body strike with?** `FirstBlow.MediumsFor` gathers fighting mediums, and **an
implement replaces the body rather than adding to it**: a combined weapon is the whole list (a man
who draws a sword is not also kicking), and empty hands offer every organ medium the anatomy owns
plus the body-part mediums (`upper_limbs` — seize, chokehold), each needing a score above zero and no
High-handicap wound. Note it reads the **combined** item, never the equipped one — the weapon on your
belt is not the weapon in the blow unless the player put it there, and choosing to is what the tool
combination is for.

**Which blows does that allow?** Every medium's skill list, minus everything that is not
`FightingSkillEffect.Attack` (viscera is all buffs, legs all movement and guard) and everything this
body could never keep the lesson of. **An unlearned skill is a candidate** — requiring the modus
mentis would mean somebody who has never fought cannot throw a punch, which is backwards: the first
blow is where the punch is learned. What is required is that the lesson could be *held*
(`ModusMentisAnatomy.IsLearnableBy`), so a body is never taught something its anatomy caps at level 1
for ever.

**Then one is drawn uniformly, and it decides three things at once**: the blow that lands, the wound
it leaves (`FightResolver.PickWound` against a pre-rolled hit location, exactly as `SkillAction` does
it — but **armour is not consulted**, since armour buys defence *dice* and there is no roll here), and
**what the verb teaches**. That last one is why `AttackVerb.GrantedModusMentisId` returns null: a
punch teaches Brawling and a chop teaches the axe, so the lesson cannot be declared per verb the way
every other verb declares its. `--verb-audit` names attack in its `TeachesPerBlow` exemption, since a
verb teaching nothing is otherwise exactly the dead content it exists to catch.

Four rules the rest of it depends on:

- **The verb dice are the only dice.** A landed `attack` is an automatic hit; there is no second roll
  against the target's defence. The verb was hard enough to reach.
- **A first blow can never kill.** A target down to its last hit point turns it aside — the lesson is
  still learned and the fight still begins, but no wound is dealt. Without that a corpse would be left
  standing: `NpcEntity.IsAlive` reads the hit points, so a body killed here would be dead with no
  `RemoveNpcFromPlay`, no corpse, and a fight opening against somebody already gone. Killing outright
  is `slay`'s job, at a difficulty of its own.
- **A miss still starts the fight, and costs the initiative.** `FailureReports` returns a
  `FightTriggerOutcome` with `EnemyInitiative`. Attack was the only crime whose victim could not tell
  it had been attempted.
- **The fight waits for CONTINUE.** The act's result box holds it (`ActResult.Then`) until its
  CONTINUE is pressed, because `_pendingFightOutcome` is read by the game controller on the very next
  tick — and the chips (what the blow was, what it broke, what it taught) are the whole account of
  the swing, painted over by the fight screen the frame it opens. This began as attack's own rule and
  is now everybody's: every phase an act opens waits for its result's CONTINUE (see "Narration is
  played on the map"). `state` reports `result=shown`, and a script that presses nothing sits out its
  timeout.

**Effects outlive the narration.** Twelve attack skills carry a `FightStatusEffect` — Trip knocks
down, Flesh Tear starts bleeding — and a `FightStatusEffect` is meaningless without the `Fighter` it
hangs on, which does not exist until the arena is built. They ride on `NpcEntity.CarriedFightEffects`
and are drained by `FightModeAdapter.ApplyCarriedEffects` *after* the `FightState` is constructed
(`OnApply` logs, and a pushback needs the arena) and cleared as they are applied. Carried on the
individual, so a blow struck at one person cannot land on whoever the fight brings in with them.

**Shallow wildlife takes the same first two steps and neither of the last two**: no anatomy to wound
and no fight to have, so the blow kills and narration carries on. The kill itself is the ordinary
`NpcSlaynOutcome` reported beside it, which is what spawns the carcass.

`cli/verb/attack/` holds all three arms — the landed blow, the miss, and the chicken — and
`cli/outcome/first_blow/` proves the wound is really on the man.

### Winning a fight: what the victory has to hand back

`FightState.CheckFightEnd` is faction arithmetic and nothing more — the last living `Enemy` falling
is `PartyWon`, however many `Party` fighters are standing. **Companions are `FighterFaction.Party`
and `IsPlayerControlled`**, built by `BuildFighters` from the list the adapter is handed
(`FightModeAdapter.Party`): on the road that is the protagonist and every companion; in a place it
is `NarrativeController.MembersAt` — the members standing where the fight broke out, the one who
started it first, and nobody else (see "Narration is played on the map"). So a companion neither
prolongs a fight nor is waited on, and the protagonist may be absent from one. `cli/system/fight_victory_companion.cli` plays a
kill out blow by blow rather than calling `fight-end victory`, because the forced end sets the result
directly and never evaluates the condition at all.

**What the victory returns *to* is the part that is easy to get wrong, and there are three cases.**
`OnFightCompleted`'s travel branch answers all three, and answering only the middle one is what
produced a reported softlock — the travel progress box left standing over a black screen:

| | after victory |
|---|---|
| encounter **mid-journey** | resume travel — the path is still there to walk — over a **transparent** terminal (`SetTransparentWorldOverlay`): a bare `Clear` paints opaque black, and the rest of the journey was walked over a black screen. `--encounter-mid-journey`, `cli/system/fight_victory_travel_midway.cli` |
| encounter on the journey's **final step** | deliver the held arrival (`_pendingArrivalVertex`) and finish the journey |
| **no journey at all** (`--start-fight`) | back to the world view |

The middle case is the trap. `MicroworldInterface.UpdateMovement` raises `ProtagonistSteppedToVertex`
— which is where the encounter roll lives — and `ProtagonistArrivedAtLocation` from the **same call**,
with `_currentPath` nulled between the two. So the arrival is announced while the mode has already
become `EncounterPrompt`, `OnProtagonistArrived` refuses it (it only answers from `Traveling`), and
resuming travel afterwards resumes onto a path that no longer exists: `Traveling` for ever, with only
the pause menu to leave by. The arrival is therefore **held rather than dropped** and delivered once
the encounter settles; the runaway and death branches clear it, because both end the journey.

**There are two ways to die in a fight, and only one of them used to leave a mark.**
`Fighter.IsAlive` is `CurrentHp > 0 && !IsHumorDepleted`, while `NpcEntity.IsAlive` reads the hit
points alone — so a fighter bled out by `BleedingEffect` (which raises `IsHumorDepleted` when the
humor queues go fully critical) was dead for exactly as long as the fight lasted, and alive again at
full health the moment the `Fighter` wrapper was dropped. `CheckFightEnd` counted them dead and
awarded the victory; `OnFightCompleted` then asked `enemy.IsAlive`, was told yes, and skipped them.
No corpse, no `RemoveNpcFromPlay`, no `DepartedNpcs` entry — a fight won against somebody still
standing in the room, whom the next visit rebuilt from the seed regardless.

`FightModeAdapter.SettleEnemyDeaths` carries the fight's verdict back onto the NPCs, once, as the
fight ends, and for **every** result rather than only a victory: an enemy who bled out while the
party fled is no less dead. Marking is one-way, so nothing there can resurrect anybody.

`fight-deplete` is the CLI counterpart of `fight-end` for this, and exists for the same reason: the
real route is a bleed out-lasting a dozen turns of drain against full queues, and which special
effect a blow rolls is not something a script can ask for.
`cli/system/fight_victory_humor_depletion.cli` asserts both halves — a body left, and the man gone —
because spawning the corpse without the removal behind it would satisfy the first alone.

### Death, and where it is reckoned

`TriggerDeath` is the funnel for every cause, and it now **tears down a live narrative session**
before switching mode. That is not tidiness: `Update` enters its narration branch on
`_isInNarrativeMode` rather than on the mode, so a session left standing repaints itself over the
death screen every frame. `ExitNarrativeMode` and `TriggerDeath` share `TearDownNarrativeSession`,
which is everything except the mode change.

**A fight lost is a run lost, wherever it was fought.** The narration branch of `OnFightCompleted`
used to answer a `Death` result with `ExitNarrativeMode()` — so the travel encounter was the only
lethal fight in the game, and a fight picked inside a location could be lost at no cost at all, the
protagonist walking out at zero hit points and playing on.

**Unless the protagonist was not in it.** Members of the party stand where the player left them, so
a companion can be fought alone in another room. `OnFightCompleted` asks
`_fightAdapter.Party.Contains(_protagonist)`: lost with the protagonist among the fighters, the run
ends; lost by companions on their own, they are dead — the companion sweep says so on the next tick
— and the narration resumes with the protagonist played.

**Wounds and spent humors are reckoned continuously; age is reckoned on the map.**
`SettleProtagonistDeath` runs on the same tick as the companion sweep and reads `CauseOfDeath`,
taking every arm except `OldAge`. Both of the causes it takes are dealt at arbitrary moments of a
visit and neither had a check that covered those moments:

- a **wound** arrives from a blow or from the penalty a failed act *samples* — no check existed at
  all, so a mortal one left the protagonist playing on at zero health;
- the **humors** are spent by bleeding and by every buff a fight is paid for with, and all three
  starvation checks were on the travel path — so a body whose queues went critical indoors stayed
  upright until the next journey drew heat it did not have. Worse, a protagonist who bled out in a
  fight a companion then *won* walked away alive and at full health, because depletion is recorded on
  the discarded `Fighter` wrapper and nothing outside the fight reads it.

**Age stays where it is** (`CheckOldAgeDeaths`, on the world-view entry, after the healing sweep).
Sweeping it continuously would end the run mid-visit the moment the clock crossed the term — and
since a beast outlives a person, it would also make a companion's death by age unreachable, the
protagonist always falling first. There is little for a standing check to catch anyway: only a work
stint moves the calendar inside a visit. Companions are swept on all three, because their death ends
nothing.

The travel-path starvation checks are left in place and still fire first while a route is walked:
the drain notices the queues empty in the same breath as it empties them.

**One consequence to know.** `--black-bile` sours the queues at the moment the protagonist is
accepted, so that state is now lethal on sight — the run ends on reaching the world map, with no
journey attempted. `death_starvation.cli` used to prove the death happened *between two cells* and
cannot any more; it asserts the new behaviour instead. The leg-by-leg drain therefore has no
dedicated test now, which would need a way to stage a *nearly* critical body.

| | |
|---|---|
| `wound [protagonist\|companions\|<name>] [n]` | the narration counterpart of `fight-wound`. A failed act wounds only when its penalty draw says so (`--penalty-only wound` pins one), and three times on one body is more failures than a script wants to stage |
| `starve [protagonist\|companions\|<name>]` | its humoral twin, and why it is a command and not a flag: `--black-bile` can only sour the queues before the world has been touched, so it stages a body that was *always* starving, never one that starves partway through — which is also what lets `death_narration_humors.cli` assert that a save existed and was erased |

`death_narration_wounds.cli`, `death_narration_humors.cli` and `death_narration_fight.cli` are the
three new routes to the death screen, kept alongside `death_wounds.cli` and `death_starvation.cli`
because they reach `TriggerDeath` down different paths — and the difference between the paths *was*
the bug.

### When a companion dies

**Companions could not really die.** `CompanionParty.Remove` was reached by the old-age check and by
the heart-ceiling overflow and by nothing else, so a companion cut down in a fight walked out of it
at zero hit points and stayed in the party for ever — counted against the heart ceiling, still
there to be played, turning up in the next fight with nothing left to lose. One bled dry was
not even dead, for the reason above.

**One question, asked in one place.** `PartyMember.CauseOfDeath` returns `Wounds`, `Starvation` or
`OldAge` — or null — and all three are **derived**: hit points are `MaxHp` minus the wound count, a
fully-critical humor set is a state every consumption path already produces, and old age is the clock
against `GetLifetimeDays()`. So a member is dead the moment they are, whenever the question happens
to be asked, with nothing to keep in sync. `LocationTravelGameController.SettleCompanionDeaths` asks
it, and `CheckOldAgeDeaths` now delegates its companion half to the same funnel.

Three things about it that are load-bearing:

- **It is swept every tick, not called at each place a companion can be killed** — because those are
  not a closed set. A fight is the obvious one, but a failed action's wound penalty lands on whoever
  is *acting*, which is the companion whenever the player is playing one, and the humors drain on
  their own. Derived state makes the per-tick cost a few property reads, and makes it impossible for
  whatever kills somebody next to forget to call it.
- **Never while a fight is running.** The fight holds `Fighter` wrappers over these members; pulling
  one out of the party mid-swing leaves a fighter on the board belonging to nobody. `Update` gates
  the sweep on the mode, and it fires within a tick of the fight handing back. A dead companion
  therefore does *not* end the fight — `CheckFightEnd` is faction arithmetic, and it ends when the
  last `Party` fighter is down.
- **The body is only left when there is a scene to leave it in, and it is left where they stood.**
  A travel encounter and the old-age check both happen on the world map, where there is no area and
  no observation graph; there the notice is the whole of the news, which is what it always was. In
  a place the area is `NarrativeController.AreaOf(companion)`, which need not be the protagonist's:
  it used to be the acting point of view's, and a companion killed two rooms away was laid at the
  protagonist's feet. The narration drops the dead member from its roster on the same tick
  (`SyncRoster`), with their trees, and plays the protagonist if it was the one being played.

`CorpseRegistry.CreateForCompanion` is a second entry point because **a companion is not an
`NpcEntity`** — recruiting moves the `EnemyCombatant` into the party and drops the wrapper, so there
is no `Archetype` to read the species off and no `Combatant` to reach the pack through. Both come
off the `PartyMember` instead, and `CorpsePointOfInterest.NpcEntity` is nullable for exactly this
body. Everything downstream is unchanged, because `cut` and `grab` gate on the PoI's **type**.

**`CompanionDeathBox` is now modal over every mode**, gated at the top of `Update` rather than under
`_currentMode == GameMode.WorldView`. Old age was raised at the world map and nowhere else; a
companion now falls in a narration fight, and narration redraws itself every frame — a box gated
below the mode dispatch would be painted over before it was read. Dismissing it calls
`RedrawCurrentMode`, **not** `OnEnterWorldView`: the box can come up mid-session, and repainting the
map over a scene the player has not left is the bug that swap prevents. `RedrawCurrentMode` shares
`SetMode`'s mode-entry switch (`RunModeEnter`) because `SetMode` early-returns on an unchanged mode,
which is right for a transition and useless for an overlay.

| | |
|---|---|
| `fight-wound [enemies\|companions\|<fighter>]` | wound one fighter to death. **The only way a script can kill a companion** — `fight-end` settles the whole fight and cannot single anybody out, and steering the enemy AI onto one party member for long enough is not something a script can ask for |
| `fight-deplete` | the same, by humors |
| `click companion-death` | the notice's CONTINUE. Modal over every mode, so a script that cannot press it cannot get past a companion dying; `state` reports `companion-death=shown` for the same reason |

`cli/system/companion_death_wounds.cli`, `_humors.cli` and `_age.cli` cover the three causes — one
each, because only the funnel is shared, not how each death is arrived at. The humors script asserts
the notice names the *humors*, since a companion at full hit points reading as unhurt is exactly the
failure. The age script pushes the clock from **inside** a location: the body needs an area to lie
in, and a cat outlives a person (Nighthunter's span runs past 48,000 days against a heart's 43,200
ceiling), so on the world map the protagonist's own old-age check would always fire first.

`--encounter-on-arrival` exists to stage precisely that step — a random roll lands on the last cell
of a path about once in a hundred journeys, which is a bug that reaches players and not tests.
`cli/system/fight_victory_travel_arrival.cli` and `fight_victory_travel_dropin.cli` are the two
travel cases; `fight_victory_narration.cli` is the fourth route out, which returns through
`NarrativeController.OnFightCompleted` instead and is asserted on the **corpse**, since a scene
re-entered with the enemy still in it would pass a mode check and be wrong.

### Wounds and healing

A `Wound` is a **catalogue entry and immutable**; `WoundInstance` is one injury on one body.
`WoundRegistry.All` hands out a single shared template per wound type, so anything settable on
`Wound` would be shared by every character in the process — which is exactly what went wrong when
glyph positions lived there. Per-injury state (the infliction day, the resolved art cell) belongs
on the instance.

`WoundInstance.InflictedOnDay` being **null means historical** — an NPC's trait scars, a
protagonist's starting injuries — and historical wounds never heal. Everything created during play
uses `WoundInstance.Inflicted`, which stamps `GameClock.Days`. Get this wrong in either direction
and one long work stint erases every NPC's backstory.

Only Low and Medium wounds heal, over `wound_healing` days (100–1000, from the viscera). Progress is
*derived* from the clock rather than ticked, the same trick `PartyMember.BirthTimeDays` uses for
age: nothing to keep in sync, and correct whenever it happens to be read. The sweep runs on entry to
the world view, before the old-age check — healing restores HP and lifetime is wound-aware, so a
heart wound that closed on the journey must not still be counted a line later.

**A wound belongs to an anatomy, and every path that puts one on a body must ask first.**
`WoundRegistry.CanBeSufferedBy` is that question — the wound counterpart of
`ModusMentisAnatomy.IsLearnableBy`, matched by **type**, never by `WoundId`, which collides across
anatomies by design. `WoundRegistry.All` is the *human* catalogue; each anatomy factory owns its own
through `GetWoundClassMap`, and a beast has no knee, no fingers and not even a `ScarWound`.

The reason it is a rule and not a nicety is that the failure is silent twice over. A human wound on
a beast **penalises nothing** — every `Affects*` query misses an organ part the anatomy lacks, so it
costs the one hit point any wound costs and reads, if anyone looks, as a lame leg on an animal with
no knees. It then goes into the save verbatim, and `PartyState.Rebuild` resolves wounds against the
body's **own** catalogue and fails closed: one such wound, taken at generation and never noticed,
makes the whole save unloadable a dozen sessions later.

That is not hypothetical. Global personality traits used to be dealt to every anatomy and eight of
the sixty carry a human wound, so roughly **one beast in four** was given one; taming it and saving
cost the run. `PersonalityTrait.ApplyGameplay` refuses the wound and logs it, exactly as
`NpcSkillGrant` refuses an unlearnable skill — and an archetype's own trait doing it is a content
fault `--npc-audit` names. There is deliberately no translation to a beast equivalent: nothing
sensibly maps a missing finger onto a wolf.

**The global trait pool is now dealt to people only** (`PersonalityTraitRegistry.Deal`). Refusing
the wound was not enough, because a trait is two-sided and its *text* still landed: a hyena was
described with "hands that look like they have set a great many small broken things" and dressed
"with more care than the work warrants". Every global trait is written about a person; a beast gets
its archetype's traits, if any.

### A wound takes a modus mentis away, not just its growth

**A wounded anatomy source contributes a negative amount to a modus mentis's max level.** That is the
whole rule, and it is the one place in the game a derived stat goes below its `WorstValue`:

| the source | contributes |
|---|---|
| a **High**-handicap wound (`GetEffectiveScore` → `int.MinValue`) | **−2** |
| **Medium** wounds that have driven the effective score below 0 | **−1** |
| score 0 — wounded to nothing, or never invested in | +0, then the ordinary linear curve |

Since `GetMaxLevelForModusMentis` is `1 + sum(contributions)` with no clamp, enough damage drags the
ceiling under the base of 1 that every modus mentis starts from.
`PartyMember.GetEffectiveModusMentisLevel` is `min(stored level, that ceiling)`, and
**`IsModusMentisBroken` is that result at or below 0** — nothing left to roll with, so the modus
mentis cannot be used at all.

**Derived, never stored**, for the same reason age and wound healing are: the stored `ModusMentis.Level`
is what the character *learned* and no wound writes to it, so the reach comes back on its own when the
wound closes, with nothing to keep in sync and nothing to migrate in the save.

Before this, a wound was a **growth** penalty and never a **performance** one — the cap gated
`AwardModusMentisXp` and the memory panel's `L4/7`, while `GetTotalModusMentisLevel` summed the stored
levels straight into the dice. A ruined arm cost nothing at the table.

**Offered and refused, not withheld — except for speech.** A broken modus mentis stays in the
observation, thinking and action pools and the refusal is narrated in its own voice, naming the
organs and the wounds behind them. Filtering it out silently would make a player's skills disappear
with no account of where they went. It costs a noetic point, like every other refusal.

| where | what happens |
|---|---|
| **action** | `BrokenModusMentisRule`, **first** in `ActionRulesChecker` — ahead of every circumstantial rule, because a player told a witness is watching will walk to another room and one told their arm is ruined will not |
| **observation / thinking / speaking to a companion / a means** | a broken mind is still paired and still shown; asked, it refuses (`RefuseBrokenModusMentisAsync`, and `BrokenModusMentisRule` bars it in `MindRules`), and the refusal hangs as a node under the element it was about (or stands alone on the area's card when it was about none) |
| **dialogue replies** | **dropped** (`GetUsableSpeakingModiMentis`). A reply is written straight into the option list with no narration frame to carry a refusal — it would have to be worded as something the character says, which is the thing they cannot do. Emptying the list falls through to `ZeroRepliesDialogueRule`, which now answers *two* questions: no voice (fluency 0) and no means (every speaking modus mentis broken), with a different sentence for each |
| **fighting** | `FightingSkill.IsBrokenFor` is the modus-mentis sum **below zero**, tested inside `IsUnlocked` so the fight AI is gated by construction. Broken skills leave `GetUnlockedSkills` and appear greyed through `GetUnusableKnownSkills` |
| **emotions** | untouched. A disposition needs no organ to be moved by something, so a broken one still fires |

**Below zero and not at it, for fighting only, and the asymmetry is deliberate.** `GetTotalMmLevel`
returns 0 for a skill the fighter never learned, and that state must stay usable — `FirstBlow` draws
from unlearned skills on purpose, since the first punch is where the punch is learned. Inside a fight
`IsUnlocked` has already required the modus mentis to be known, so a 0 there means "known and worn
down to nothing" and *does* slip through: such a skill rolls `BaseDice` plus its medium and nothing
else. Narration has no such ambiguity and breaks at 0.

Three things that had to move with it:

- **`DerivedStat.GetValue` is now virtual, and only the two max-level contribution stats override
  it.** Every other stat degrades *towards* `WorstValue` and stops, which is right for a quantity a
  body either has or lacks. Do not widen the negative reading — that method is the read path for
  carry weight, beauty, health and noetic points.
- **Absent is not wounded.** `DerivedStat.DiscoverAll()` gives every anatomy every stat, so a human
  really does carry `FangsMaxLevelStat`. It reads +0 because `GetSourceScore` answers 0 (not
  `int.MinValue`) for a missing organ and the linear curve then divides into a `MaxScore` of 0 —
  a *different path* from the wounded one. Route absence through the negative branch and every beast
  organ named by a human's modus mentis starts costing −2.
- **`NpcAudit` needs the same floor of 1 that `NpcContentGenerator.SettleSkillLevels` applies.** An
  NPC generated with a trait scar keeps the skill at level 1 and simply has it broken; without the
  floor, 37 scarred archetypes read as "over its cap of −3".

| | |
|---|---|
| `cripple <mm-id> [who]` | High-wound every source a named modus mentis draws on until it is broken. **The only deterministic way in** — `wound` draws from the catalogue at random, so landing a High wound on one named organ is a lottery. Note it reaches further than it is aimed: a visage wound disables the eyes *and* the nose, so one call breaks every modus mentis built on either |
| `inspect skills` | now reports `effective=`, `max=` and `broken=` beside `level=`. The stored level alone cannot say whether the thing can still be used, and deriving `broken` in a script from two numbers would be a paraphrase of the rule rather than a reading of it |
| `cli/system/broken_mm.cli` | the level falls, the refusal is narrated naming the organs, a noetic point is spent, and `save roundtrip` still passes — the clamp is derived, so nothing about it reaches the file |

### Narration is played on the map: elements, symbols and thought trees

**A visit is one screen: the location's map.** There is no scrolling text and no switch between a
text and a map. `LocationMap` (`Narration = true`) draws every area as a card inside its section's
panel; `MapTreeOverlay` draws on each card what stands there and under it what the played member has
made of it. A text is read once, in the preview box, as it is written, and after that only by
pointing at the symbol it left. Everything below follows from that, and the pieces live in
`NarrativeController*.cs` (a partial class: `.Trees`, `.Thinking`, `.Acting`, `.Movement`, `.Phases`,
`.Screen`, `.Cli`), `MapTreeOverlay.cs`, `LocationMap.cs` and `src/game/narrative/tree/`.

It replaced clickable keywords in generated prose. The keyword was the weak joint of the old screen:
which word a rewrite highlighted was a ranking over word vectors that raced a background load, a
phase opened on whichever object a persona preferred out of a dozen, and reaching a second object
meant reading until its word turned up. A symbol is there from the start and says what kind of
thing it stands for.

#### An element is unknown, known or observed

| state | on the map | a click |
|---|---|---|
| **unknown** | one anonymous symbol of its **kind** on its card's third row (the tray) | asks a mind to look at *something of that kind there*; the mind picks which |
| **known** | its own symbol in the tray, a shade brighter; under the pointer, the mind that would look, as for an unknown one | asks a mind to look at *that one* |
| **observed** | the root of a tree under the card, for the member who observed it | its `?`, its speech mark, its acts |
| a **way** (any state) | its own symbol **on its line**, and once observed the root of a tree hung from that spot | asks a mind to look at *that way*: one line, one symbol, nothing to choose — unless several unknown ways join the same two areas, which stand side by side on their one line and are one question, the mind choosing which |
| what a **container holds** | one anonymous `◇` for each thing in it, joined on one row under the container | asks a mind to look at *something it holds*; the mind picks which |

The kinds are `ElementKind`: `Way` (`∩` on its line, and the letter of what it is once known:
a neighbouring area, a door, a stair, a path, a climb),
`Person` (`☺`), `Hostile` (`☹`, `Config.Symbols.EnemyChar` — the face an enemy wears on the fight's
board, so what is seen in a place is recognised when the fight opens: a living thing that counts the played member an enemy — the same
person is a `Person` to a member they have no quarrel with) and `Thing` (`◆`). **Somebody asleep in
their bed is a person too**: sleeper and bed are one element while the sleep lasts
(`SleepingNpcPointOfInterest`), and `ElementKinds.Of` reads the sleeper through it — it used to fall
to `Thing`, a `◆` among the chests. It is named as anybody is, by role until introduced
(`SleepingNpcPointOfInterest.Label`, "the weaver, asleep"): its title was built from the proper
name, which is a leak. The glyphs are
`Config.Symbols.Map*`. **Which font draws a glyph is asked of the fonts** (`Terminal.GlyphFonts.Choose`,
for the terminal's atlas and the sphere's alike): the one whose character map has it, the main font
first unless `Config.Terminal.FallbackGlyphs` prefers the fallback. That list used to be what routed
a character, and a character sent to the font that lacked it drew as the font's "missing" box with
no error and no log line — the tree root (listed for a fallback font without it), the journal's `✦`
and the `☣` and `⚡` of two humors (unlisted, and only the fallback has them) were all boxes at once.
A character neither font has still draws as a box and says so once on stderr (`[glyphs] U+…`), and
`python3 tools/glyph_audit.py` checks every literal and asset ahead of time. Note the trap behind
it: `Font.TryGetGlyphs` answers *yes* for a character a face lacks, handing back the placeholder, so
coverage is read from `FontMetrics.GetAvailableCodePoints()`.

**Every card shows its tray, visited or not.** What stands in a place nobody has been to — a
person, an enemy, a thing — is on its card, so the map says where things are before anybody goes;
it answers no click but on the card where the played member stands (`IsEnabled`'s `Within`), is
drawn grey (an enemy dark purple), and its label says "no known way there" or, on a card a known
way leads to, "go there to look": **what stands in another area is looked at from there**, the
member walking to it first by a click on its card. It used to be clickable on any card a known way
reached, the member walked there by the click; that read as looking across the map, and made a
visited card's symbols a second way of walking. `cli/system/observe_only_here.cli`. An observed person who walks into an
unvisited area takes their tree to that card for the same reason.

**A way stands on its line** (`WaySymbol(key)`, the `AreaVisits` key of the line): the plain way
between two neighbours, a door, a stair, a path, a climb, a crossing. `LocationMap.PlaceSymbols`
chooses the cell once per layout — a straight stretch only that line uses, the one from which a
small tree can hang without covering a card and with least of the room under one — and whether what
hangs from it goes below or above. **A long line carries the symbol twice, near each card it
leaves** (`WaySpot.Near`): in its middle it stood far from both, and a door looked at from the hall
grew its tree a screen away, in the yard's section. Both are the same `WaySymbol` — they hover and
click as one — **until the way is observed**: its tree then hangs from the one near the end it was
observed from (`WayFrame.From` = the root's `SeenFrom`) and the other is no longer drawn. It used
to follow the member along the line, which read as a second way appearing and the tree jumping to
it; a tree may go when what it was about is gone, but it does not move. A cell within a tree's
reach of another line's symbol costs `Crowding`, so two symbols do not stand side by side where
the lines leave room. **Several ways between the same two areas** — a stair and a chimney — are one
line on the map, and their symbols stand **side by side** on it, a cell between
(`PlaceSymbols`' `Beside`: the first is placed as any way is, the others next to each of its spots,
each hanging its tree on the other side of the line from its neighbour's). They used to be kept
apart by the crowding rule; they are together now because **they are one question**: while nothing
is known of them, a click on any of them asks a mind to look at one of the ways between those two
areas (`SiblingWays`); each is paired with its own mind like any other symbol. A way already seen or gone by is itself and no other, and so is the last one left.

**The symbol is `∩` while nothing is known of the way and the letter of what it is once it is**
(`WayFrame.Glyph`, `LocationMap.KindLetter`: D door, S stair, P path, C cliff, W water crossing,
X crossing, ^ scale, I slip-in), seen or gone by. The letter used to be a badge beside the symbol,
which was two marks for one way. The plain way between neighbours has no letter and stays `∩`. It replaced the `∩` in the tray, where a click on "a way" let the
mind choose among every way out of the area: exploring is the one thing a player should be able to
aim exactly, and a symbol on the line says which way it is without a word. Three consequences:

- **One line is one tree, from either end.** `WayKeyOf` gives the key of an anchor or of a root;
  `WaySide` picks the end an unobserved way is looked at from (where the member stands, else the
  end fewest known steps away); `Locate` answers a way's root from the far end while the member
  stands there and from the end it was observed at otherwise. An act thought of from one end is
  good from that end only — "go to the yard" means nothing in the yard — so `LocateAct` looks for
  it at the located end and then the other, the member is walked to whichever still affords it,
  and `ReconcileTrees` lapses it only when neither does.
- **Pointing at a way lights its whole line** (`LocationMap.LitWay`) — when the way answers: a
  symbol a click would observe, or a node of an observed way's tree. A symbol that cannot be
  clicked lights nothing, and neither does the bare line.
- **A view is a thing of its card.** A `LandscapePointOfInterest` is looked at from the area that
  has it and its line is only routed from where the played member stands, so `ElementKinds.Of`
  answers `Thing` for it: a `◆` in the tray, its tree under the card. `∩` on a card was read as a
  way with no line, which it was not. Only a way whose line could not be routed at all is still a
  `∩` in the tray (`LocationMap.DrawsWay` is the test).

**Every symbol is one element, with its mind on it.** An unknown thing is anonymous — the symbol
of its kind — but it is already a particular thing, paired with the mind that
fits it best (`LookOf`; see "How a mind is paired"), and the label names that mind: the persona is
the player's hint of what will be looked at. The player aims by choosing the symbol; nobody chooses a
mind from a list. It replaced a click on a kind that opened a popup of minds, the mind picked then
choosing which thing of that kind it attended to. When a kind holds more symbols than the tray has
room for they fold into one with a count. The same holds for what an observed container holds
(`ContentSymbol` is an index, not a part) and for the unknown ways between the same two areas: a
thing is named by being looked at, never before.

**Known is what a member remembers of a place.** An observation of a thing or a person writes
`ElementMemory.KeyOf(element)` — `npc|<PersistentId>`, `poi|<StableKey>` — under the observing
member's key (`EntryOf`; see "The party") into `Scene.KnownElements`, which is the mental map's own set handed over by reference
(`MentalMap.AttachTo`), so it is saved with the map and forgotten with it. A way needs no entry: a
way seen or taken is already in `SeenLinks` / `TakenLinks`. A corpse, a sleeper and whatever else
was spawned during the visit have no key and are never remembered. On the next visit the trees are
gone — they are never saved — and what was observed comes back as *known*: named, and looked at
without the mind being asked to choose. The Chorography tab's map shows the count on a visited card (`LocationMap.RememberedMark`, `◆n`).

**Two things are never symbols.** The plain way already gone by (`WaySide` skips an edge that is
`AreaVisits.IsWayBack` from both ends): its line is lit and a click on its card walks there, so a
symbol would offer a look at nothing. A door, a stair, a path or a climb keeps its
symbol however often it has been taken — there is more to do to a door than walk through it. And
what "myself" holds in the get-up, until it is observed, as for any container (below); in the
childhood the first memory's fragments are tips on the card like anything unknown.

#### A thought tree is the modus mentis chain made visible

Each member has a `MemberMind`: their point of view (`Pov` — every member stands in an area of their
own), their noetic pool, their `ActionProposalLedger`, their roots and their stray refusals. A tree
is `ThoughtNode`s:

| `ThoughtNodeKind` | glyph | holds |
|---|---|---|
| `Element` | its kind's | the observation's `NarrationBlock`, or a `Note` for what nobody observed |
| `Thought` | `¶` | a thinking's text; a tool's reasoning |
| `Refusal` | `⊘` | every refusal, whoever refused and whatever was asked: a mind that declined to look, a means that refused, a broken faculty, a refused implement |
| `Act` | its difficulty glyph | a `ParsedNarrativeAction`, in an `ActState`: `Waiting` (the one state a click rolls), `Done`, `Refused` (a rule of the moment refused it on the roll), `Lapsed` (no longer possible) |
| `Success` / `Failure` | `✓` / `✗` | the outcome's block, with its chips. A failure is not a refusal and no longer shares its glyph |
| `Emotion` | `♥` | what the outcome stirred |
| `Speech` | `❝` | what was said of the element to a companion |
| `Dialogue` | `«` | a conversation held with somebody of the place: the replies the protagonist chose, how it ended, the chips it came to (`ThoughtNode.Dialogue`, a `DialogueRecord`) |

Each node keeps the very `NarrationBlock` or action the dice read (`ChainOrigin`), so a roll needs
nothing the tree does not hold: observation → thinking → act is still the pool, and the tree is that
chain drawn. A node's first child follows it on its row; the others each start a row under it. An
element's contents (`◇`, one per part) and its stubs (`?`, `❝`) share **one last row**, its shelf,
and **every symbol on a shelf is joined to the next by a line**: `└◇─◇─?─❝`, and beside a waiting
thought its means `¶─⟐─⟐─⟐`, beside a waiting act its implements (`PaintShelf`). A gap left a
symbol standing beside the tree and not on it.
A branch with no act left waiting is the record of a thought and is drawn dimmed, never removed —
trees last the visit and are thrown away with it.

**A tree is rooted on the scene `Element`, never on the observation object, and is located afresh
every frame.** `Locate(node)` answers where the element is *now* and through which anchor it is
acted on, or null while it is out of sight. The scene makes its observation objects again as the
world changes (`SyncSpawnedObservations`) and moves a person's from node to node with the hour, so
a tree that kept the anchor would point at something stale after the first change of period. This
is also what makes time coherent for nothing: a person who walks to another area takes their tree
to that card, one who goes where they cannot be seen at all (to bed, out of the place) is not drawn,
and they come back with everything thought about them. `SeenFrom` tells apart the things that are
different from different sides — a door seen from the street and from the hall, a neighbour that is
a way only from somewhere; a person has none.

**Thinking is offered only about what affords an act now** (`StubsOf`: `GoalsOf(anchor)` holds
something other than IGNORE). A way since walked, a container emptied, a person gone to bed keep
their tree and show no `?`: a thought there would cost a point to be told there is nothing to do.

#### The frame, the symbols and the click

`BuildFrame` reads off the game everything the overlay draws this frame into a `MapFrame` — per
card its tokens, its tray, its roots and strays, per line its way (`WayFrame`: the tree, or the
refusals to look at it), plus delegates for what only the controller knows
(`ElementGlyph`, `IsHostile`, `Contents`, `Stubs`, `Enabled`). The overlay is a painter and decides
nothing. It reaches the map through `LocationMap.IMapOverlay` and a `MapCanvas`
(`CardOf`, `Put`, `Hit`, `TreeRows`), and every cell it draws is tagged with a `MapSymbol` record —
`TraySymbol`, `ContentSymbol`, `StubSymbol`, `MeansSymbol`, `ToolSymbol`, `NodeSymbol`, `TokenSymbol`,
`WaySymbol`, `ExitSymbol`, `HourSymbol`, `RoutineSymbol`. **The record is the hit
tag, the hover key and what the CLI clicks**, compared by value, so there is no second table of
regions to keep in step with what was painted — which is the bug class the keyword renderer's
region list was. `IsEnabled(symbol)` is the single rule for what a click would do now, read by the
painter, the label (grey or gold) and the click alike.

**What a click acts on stands on a lit ground** (`MapTreeOverlay.ClickGround`, a dark gold): the
painter's `Symbol` gives it to every symbol `Enabled` says yes to and to nothing else, whatever the
symbol's ink says of it. Yellow ink alone did not tell a `✓` (a record) from a `◇` (a click), and
a card a click walks to now says so too ("walk to the test yard", on the clickable label ground),
and is lit under the pointer — its frame and its name band in gold, with the tick every clickable
symbol gives as the pointer comes onto it (`LocationMap.HoverCard`, set from
`NarrativeController._hoveredCard`; `inspect map` reads `map hover-card=<area|none>`).
Under the pointer a symbol is inverted **when a click would act on it or it has a text to read**
(a node of a tree); one that answers nothing stays as it is and does not tick, and only its grey
label says why. The way out is inverted like the rest — it is tagged as an `ExitSymbol`, so
it ticks, highlights and labels as every other symbol does rather than through a path of its own.

**The same rule holds on every screen: what a click acts on lights under the pointer and ticks once
as the pointer comes onto it, and what is drawn dim does neither.** A survey (December 2026) found
the exceptions and closed them: the fight's body-part CANCEL and the action menu's scrollbar ticked
by accident or not at all, the inventory's "← item" row and its anchor headers and empty boxes did
not light, the crafting pager did not light, and a dim Settings stepper, trade CONFIRM or pager end,
companion-removal CONFIRM, management tab, crafting make and dice humor all ticked like live buttons.
A screen's hover id (`GetHoveredControlId` and the like) is therefore null for a disabled control,
which also silences its click where the click sound is gated on the same id. One exception is
deliberate: a fight's used or unaffordable skill still ticks, since hovering it reads its
description. One is left: a press on empty space in a conversation or a fight still plays the
click (`OnMouseClick` in the game controller sounds before it routes to either adapter).

**What is done, and by which mind, is said by the symbol clicked.** There is no popup and no menu
anywhere on the screen. A look is a click on the element's symbol; a thought a click on one of its
`?`, one for each mind with something to think of; a means a click on one of the three `⟐` beside a
thought; an implement a click on one of the three beside a waiting act; the roll a click on the act.
A speech mark is to one companion — there is one `❝` for each within hearing
(`StubSymbol.Listener`), spoken by the speaking mind that fits the element best (`SpeakerOf`). The
label under the pointer names the mind each would ask. This replaced a popup of every held mind
after each click, greyed row by row for the minds that had refused.

**A refused symbol is spent for the visit.** See "A refusal is final for the visit" under "How a mind
is paired". A script may name another mind (`with <mm-id>`, `_cliMind`), which a player cannot.

**One tree is drawn: the tree of thoughts of the area the played member stands in**
(`MapTreeOverlay.Tree.cs`, `MapFrame.Here`). This supersedes the per-card and per-way trees
described in places below; their layout engine is the same, turned upward.

- **The root is the member's avatar** (`ProtagonistChar`, gold) standing **in the middle of the
  card**, where a walk brings them, and it is the `RootSymbol` while trees can fold. The member
  played has no second token on the name's row there (`PaintCardMarks`, `here`). **The trunk goes
  up** from it, out through the card's top edge, and stands a row clear of the frame before it
  branches (the rows start at `by - 3`; the row over the frame is the trunk's alone). It tapers: a
  bar in each half column flush against the other — `▕▏` inside the card, `▐▌` where it leaves it,
  then `▕▍`, then `▕▏` (`_heavy`). **No trunk is drawn until something here is observed**: on
  arrival the avatar stands alone, and the trunk grows with the first branch. Every observed element of the area **and every observed way
  that leaves it** branches off the trunk, sides alternating (`LayChildren`'s `dir`), laid upward
  (`_upward`). A way's branch carries the general way symbol (`∩`, `Config.Symbols.MapWay`), not the letter its
  tip on the frame wears (`D`, `S`…): on the tree it is a way, and the label says which.
- **Every leaf has a branch of its own.** A node's children off its row each climb (or fall) by a
  half column of their own beside it (`Spot.StemH`, `AssignStems`: the furthest nearest the node),
  so each is joined to its true parent and none looks hung from its sibling. In the tree of
  thoughts there is no shelf: each `?`, `❝`, `◇`, `⟐` and implement is a child of its own
  (`Hanging`, a one-symbol list keyed `(parent, "leaf", symbol)`), and fans off its node the same
  way. The shelf (`└◇─◇─?`) is only the older flat layout's.
- **A branch off the trunk is tried in the room over the card first** (`TrunkTries`,
  `TrunkRoomRows` = `TreeRoom` − 2 = 18, the rows up to the card above): on its own side, then the other, its leaves
  each on a branch fanning off its node; then the same higher up (`MaxTreeRows` = 30), where a gap
  between the cards above leaves room; only then with each node's leaves on a **comb**
  (`_compact`, `Comb`, `DrawComb`), low and then high: one line out of the node along its row and a short branch up
  from it to each leaf on the row above — still an end of its own for each, in two rows. A shelf there (leaves strung one after the other) read as three icons on one branch. It used to take the first height at which the whole
  subtree fitted, and three thoughts on one person, three means each, sent it to the top of the
  map on a trunk as tall as the screen, with what still did not fit forced in a heap at its end.
  Then it was kept in the room (twelve rows, `TreeRoom` 14), combed there and forced there: a
  dozen observations put what did not fit on the room's top row, icons on icons (December 2026).
  **What is forced goes where its cells are free** (`Force`, `Free`): first further off its parent
  with air round it (`_wide`), then anywhere without the air (`_loose`), then the nearest free cells,
  spaced if any are; only where there are none over what is there. `inspect map` reads
  `map tree overlaps= touching= forced= height=` (`TreeShape`): symbols on one cell, symbols with no
  cell between, spots forced, rows over the card. `cli/system/tree_crowded.cli`.
- **What is not yet observed stands on the card's frame** (`PaintRoots`): the tray's symbols (one a
  thing, each with its mind; folded with a count outside the frame when the ring runs out,
  `FoldTips`) — **once the place has been seen whole**, as its picture is (`MapCanvas.PictureShown`,
  the same `StripShown`) — down the sides a cell apart, then along the foot, then in the cells between — never on
  the top, where the trunk leaves, nor on a line. **A way stands where its line meets the frame**
  (`canvas.WayCells`), so the line runs on from it; there is no way symbol on a line any more, and
  no far root. Each keeps its cell for the visit (`_slots`, by element or way key, while the card
  does not move). Once observed it is a knot (`•`) there, and **a root runs to it inside the card**
  over the picture (`PaintInnerRoots`): out of the base along its row, then along or up and down a
  turn column of its own (the furthest turning nearest the base) and on to the knot, in half cells
  on a dark ground. Pointed at, an unobserved tip shows the root it would have, dotted and gold
  (`PreviewRootInk`), without moving the roots already there (`Rank`).
- **Pointing lights the whole branch** (`LitChain`, `Lit`): the node or leaf under the pointer, every
  branch down to the trunk, the trunk from that height down (`HoverStroke`), the root inside the card
  to that element's knot, and — for anything of a way's tree — the way's line to the next card
  (`LocationMap.LitWay`, set from a `WaySymbol` and from a node, stub, means, implement or content
  of a way's tree). The violet tint does not take a lit line (`MapCanvas.IsLitLine`).
  **The knot lights the whole branch of its observation** (`KnotSymbol`, `Lit.Whole`): pointed at,
  the `•` on the frame lights everything that grew from what was observed there — every node and
  every leaf of it, combs included — the trunk from where that branch leaves it, the root to the
  knot, and a way's line. The knot is inverted and ticks as it is pointed at, names what was
  observed ("the test rack", on the grey ground) and answers no click. `point knot <name>`;
  `inspect map` reads `map lit spots=<n>`. `cli/system/tree_knot_hover.cli`.
- **The labels are short, in every phase** (`LabelFor`): a word for what a click does or what the
  node is, then the mind — **never a mind's name alone** (the developer's ask, December 2026). A
  thing or a way, known or not: `observe · Hunt` (a known one used to add its name, `the cart ·
  Hunt`, which crowded the label), ending on ` !` when a will wants something there; a `?`: `think · Mind`; a `⟐`: `means · Mind`; a speech:
  `speak to Listener · Mind`; an implement: the item's name; a refused symbol: `refused · Mind`;
  the root: `fold all` / `unfold all`; the eye: `look again`. **A node of the tree says what it is,
  never what it holds**, and every node has one, a record included: an observed element is
  `observed · Mind`, never its name (its knot on the frame names it); an act
  says its state and the mind that carries it out (`ThoughtNode.Mind`, the action's
  `ChainModusMentis`) — `act · Mind`, `needs an implement · Mind`, `done · Mind`, `refused · Mind`,
  `no longer possible · Mind` — never its words, which are read in the reading box at the bottom;
  a `♥`: `felt · Mind`. The childhood labels the same way: `observe · Childhood Reminescence`. The get-up labels the same way: it kept whole sentences (`observe · thing ·
  Bushcraft`) to teach the clicks, and they read as noise beside every other screen.
- **Every other card shows its tray and nothing else**, plain and dim (`_plain`, no lit ground).
  **Only the current area answers**: `IsEnabled(WaySymbol)` needs the way's end to be the member's
  area, a tray or content symbol the member's own area (`Within`), and `FoldedAway` asks `Elsewhere`. Walking (`click area`) to a known area is still free; it
  changes the tree shown.
- **The card's picture** (`LocationMap.PaintStrip`, the card's first `StripRows` = 9 rows of 12, the
  card 26 wide): the area's scene picture (`AreaPictures.Strip`) reduced by its light to the four
  middle dots of braille (`MiddleDots`: one char per cell, a dot a quarter, drawn as discs of 0.26 cell by the
  atlas, `GlyphAtlas.RenderDots`), the brighter colour as the dots. **They are private-use
  characters, not braille** (U+E101..U+E10F, the quarters in the low four bits): the atlas once drew
  the fifteen middle-dot braille characters as discs wherever they appeared, and the loading spinner
  swelled on two of its frames. Braille is the font's everywhere; `dump` prints the vignettes as the
  same braille (`MiddleDots.Printable`). Each picture cell's light is read
  off its glyph's ink (`GlyphInk.Quarters`), boxed down to the strip, put through `StripGamma` and
  fitted with the best of the 15 masks. It is drawn only for a visited area, and — where the scene
  box opens by itself — only once its scene has been shown whole (`StripShown`,
  `NarrativeController.StripShown`); before that, three dots. **An area seen on an earlier visit
  carries its picture at once** (`_seenBefore`: the keys of `Scene.SeenPeriods` as the visit opens,
  the mental map's), and with it the tips on its frame: coming back, the known cards are shown as
  they were left and a click walks to them by the ways gone by (`TakenLinks`, also the map's), before
  their scene is told again. `inspect map` lists `map picture <area>` for each card that has its
  picture. `cli/system/known_areas_return.cli`. Darkened and greyed by the map
  (`Faded`), never made more purple. Tree, roots and tips are drawn over it.
  **The Chorography tab's map carries it too** (`LocationMap.Pictures`, `MenuStripRows` = 6 on its
  18-wide cards), each visited card at **the hour it was last
  seen** (`Scene.SeenPeriods`, the mental map's `SeenPeriods` by `AttachTo`, saved with the map),
  not the hour the map is drawn for; the detail row and the routine icons sit under the name
  (`nameRow + 2`). The narration's own map draws every card at the hour it is now.
- **Contrast**: once painted the map is tinted (`MapCanvas.Tint`): every cell not taken by the tree
  or the roots (`_taken`, `_keepTint`), not in a card's picture and not on the lit way is pulled
  toward a violet at `MapLight`, the current card at `HereLight`.
- **The tree grows.** Every stroke is a keyed path (`Grown(key, parent, length)`), drawn half cell
  by half cell at `GrowRate` per second once its parent is whole, with a bright spark at its tip;
  a node's symbol shows when its stroke arrives. A `GlyphTick` sounds while halves appear
  (`TakeTick`, no closer than `TickGapMs`). New growth starts on a new node; the whole tree grows
  again when the member or the area changes (`BeginGrowth`). The clock stops while a box or the
  dice hold the screen (`GrowthPaused`) — but runs while a walk waits for the tree to go back in.
- **And goes back in, before the walk.** When the area or the member changes, or the tree is folded
  by its root, or **a walk sets out** (`HoldTree`, set while `_walk` stands), the tree drawn a frame
  ago goes back into its base (`StartWither`, `PaintWither`): everything the tree draws is recorded
  each frame (`MapCanvas.Recorder`), each cell ranked by its distance from the base along the tree,
  and the cells furthest out vanish first, at `WitherRate` steps a second, ticking as growth does.
  **The walker waits for it** (`AdvanceWalk` holds its first step while `Withering`, never longer
  than `WitherWaitMs`), and the wither's clock runs while it waits whatever box is pending — a walk
  hides the preview box, so a coda still being written (an emotion) once froze the wither and the
  walk with it, for good. The tree
  where the walk ends grows once the member stands there. The replay is paint only: it answers no
  click, and it stands only where the tree now drawn does not. An element folded on its own is not
  animated. Instant under `--cli` unless `--tree-growth` (`Config.Debug.TreeGrowthForced`), which
  also gives walks their time (`InstantWalk`) — a `snap` after `--tree-growth` catches it mid-growth.

**The trees are laid out, every frame, where there is room** (`MapTreeOverlay.Layout.cs`). Rows of
cards stand `TreeRoom` apart (the map's layout is routed once and does not move as trees grow), but
a tree is not confined to a box under its card: each node tries a few places off its parent — on its
row first, then rows above and below, a little further out — and keeps the first where the node,
the stroke joining it and its whole subtree fit (`Lay`, with a budget past which the rest is laid
where it first fits). What is taken is a grid (`_occ`): the cards and the ring round them, the
sections' edges and titles, the ways' symbols, the way out, and every tree laid before, notes
included (`ReserveNote` holds the cells a note will be written in). A place among other nodes costs
more (`Crowd`, two cells round, double for a symbol), and **no symbol stands within a row and two
columns of another** (`Spaced`, `NodeCell`): siblings stacked a row apart, their links climbing side
by side, read as one tangle, and a line seemed to end on nothing. Only where a branch fits nowhere
with that air is it laid without it (`_loose`, the first try of `Force`), before being forced over
whatever is there. `TreeRoom` is 20 rows for it (it was 9: a tree of four or five observations was
packed into seven rows; then 14, and a dozen observations overlapped in twelve; the map pans). A card's elements branch off the stem under its
root, rows downward; a way's tree off a stem from its symbol. When an element fits nowhere it is
left out and the stem ends on `+N` — unless something under it still answers a click, in which case
it is put where it must stand (`Force`). Nothing clickable is ever what is cut.

**A tree crosses the map's lines and never runs along them.** `Open` lets a stroke through a cell
of a line only at right angles (`MapCanvas.LineSides`), and no node stands on one. Where a branch
crosses a line the branch is drawn over it and the line breaks for that one cell, as a road under a
bridge (`Flush`); it used to be the other way, the branch passing under the line, which cut the
tree and left the line whole. The
marks of the ground (`MapGround`, `MapCanvas.IsGround`) are not obstacles: a tree draws over them,
and clears a cell of them round itself.

**Only the avatar root folds; an observed element does not** (the developer's ask, December 2026).
A click on an element node used to fold its own tree away, with `…` beside it and a label saying
"the cart · fold". It was removed with `ThoughtNode.Folded`, `CanFold` and `click fold`: an element
node answers no click, and is inverted under the pointer only for the text it has to read.

**A refusal belongs to the tree it is about.** A refusal to look at a **way**
(`MemberMind.WayStrays`) hangs from the way's symbol next to its tree. A refusal to look at a thing
**known by name** stands alone on the card until the thing is observed (`Strays`, with the element
in `MemberMind.StrayAbout`); `Root` then hangs it under the new element, so it is drawn and read as
part of it. A refusal about a *kind* of thing in an area is about no element and stays on the card.
Both are folded away with the rest by the avatar root. `cli/system/way_refused.cli`,
`refusal_under_element.cli`.

**An area's tree has a root of its own, and a click on it folds the whole tree** (now the avatar at
the tree's foot, see "One tree is drawn" above; what follows describes the older `⨀`) (`RootSymbol`,
`Config.Symbols.MapRoot` `⨀`, `MemberMind.FoldedAreas`). It is drawn **in the trunk's own ink
(`LineInk`) and on no lit ground** — the one clickable symbol without one (`Symbol`'s `RootSymbol`
case): it is where the tree's lines start, not one more thing standing in the place. It was a gold
`♣`, which read as a kind of element to learn; on the lit ground the line-coloured glyph was a
brown square. The pointer still inverts it and its label says what a click does. It stands on the first row under a card
that has anything observed, in the trunk's column, and the observed elements branch from under it —
so the trees have ten rows and not eleven while exploring (`canvas.TreeRows - 1`). Folded, it is
drawn alone with `…` beside it and nothing of that area's tree is drawn or answers a click:
`FoldedAway` asks `AreaFolded` after the element folds, which is what keeps `IsEnabled`, `CliActs`
and `regions` in step with the screen. The area is the one the element stands in **now**
(`Locate`), so somebody who walks out of a folded area is seen again on the card they walked to. A
way's tree hangs from its line and is no area's; what is not yet observed is the card's, not the
tree's, and still answers. Per member, the screen's only, and not in the two opening phases
(`AreaRoots`). Its label is "fold all" (once "all I made of the test yard · fold"). `cli/system/tree_root_fold.cli`.

#### One reconciler keeps the trees true

`ReconcileTrees` is the only place scene and trees are brought into line, and nothing in it decides
anything about the world — the scene is the truth and the trees are an account of it. In order:

1. `SyncRoster` — the members played follow the party (below).
2. `_npcPlacement.PlaceForPeriod(Period)` — where everybody is *now*.
3. `ActionPathPlanner.Forget()` — a will's path was found in the scene as it was.
4. `RefreshSceneVerbs` — every area's verbs re-expanded **from that area's own point of view**, for
   the member played, which is why an act thought of in one room is still good after walking to
   another.
5. Dead people lose their trees (their waiting acts withdrawn from the ledger).
6. Waiting acts of the played member that the element no longer affords become `Lapsed`.
7. `NoticeCorpses`, `NoticeArrivals` — below.

It runs after every outcome (`CommitOutcomeResult`), every change of hour (`ApplyTimePeriod`), every
free walk (`WalkTo`), every switch of member, and from `Update` whenever the roster changed under
it. Step 2 is there because of a bug: people used to be re-placed only by `ApplyTimePeriod`, so a
householder summoned at nightfall *after* the hour was applied, or anybody drawn in by a noise, was
displaced in the scene and stood on no card — a confrontation with nobody on the map to answer.

**What used to open a text is now what the map shows.** The corpse opener, the threat opener and
the "came to look" arrival each wrote a block at the head of the next phase. There is no next
phase. What comes into a place while a member stands in it is **looked at for nothing**, below.

**What comes in is looked at once, free, by the mind on its symbol**
(`NarrativeController.Appearances.cs`). Four things come in: a body that has just fallen
(`NoticeCorpses`, draining `Scene.PendingCorpseObservations`), somebody who heard an act go wrong and
walked in and a householder who came in at night and found a member waiting (`NoticeArrivals`,
draining `Scene.PendingArrivalObservations` — both come through `Scene.DrawNpcTo`), and somebody the
turn of the hour brings into an area a member stands in (`NoticeComers`, from `ApplyTimePeriod`:
there at the new hour by `GetNpcsAt`, not at the old; never on the hour a visit opens at). Each is
queued (`_appeared`, an `Appearance` of the element, its area and how it came). **The first tick the
screen is free** — no text, roll, box, walk or result, no scene box about to open (it comes first),
no phase about to be handed over (`AppearanceDue`) — `SettleAppearance` empties the queue and takes
**one** thing from it: in the area the member played stands in, not yet observed by them, not turned
from, with a mind paired that the body can carry; an enemy first, then whoever came for the member
(`Came.ForMe`), then whoever the hour brought, then a body, and of the same, the first that came.
That mind — `LookOf`, the one a click would ask — looks at it through `ObserveAsync(ask, noticed)`:
the same text and the same commit as a look clicked (rooted, remembered, chronicled), with three
differences — **no point is spent**, **the mind does not turn from it** (what walks in or falls in
front of a member is seen whether a mind cares for it or not; `DecideLook` is not asked), and **why it is there** is added to the account (`WhyHere`:
`NeutralNarration.JustFallen`, `ArrivalEnemyCaution`, `ArrivalWitnessNotice`, `ArrivalHouseholder`,
`ArrivalHostile`, `JustCameIn`, `CameToBed`). **Everything else that came in stays where it is**: a
symbol on the card's frame, looked at for a point like anything there — two corpses after a fight
are one look and one tip, and what came into an area the member played does not stand in is found
there like anything else. Companions standing there see nothing for free: the look is the played
member's. While one is due the hand-over of an empty pool waits for it (`SettleSpent`), so the
member it came in front of sees it before the view goes to a companion. `inspect where` carries
`where noticed "<name>" by <mm-id> came=Fell|ForMe|WithTheHour of=<n>`, and the CLI's idle test
waits for it (`CliAppearanceDue`). `cli/system/appearance_corpse.cli`, `appearance_hour.cli`.

It replaced a root put on the trees **already observed**, with a `Note` in place of a text ("…,
where it fell"; the arrival notes) and no mind behind it, for every member standing there. A
player who killed a chicken found its body on the tree, open, with nothing said of it: the one
thing they had just made was the one thing no mind had given an account of.

**Whoever confronts a member is NOT rooted for them.** The enemy in the room walked into, the
householder who sees them where they have no business, whoever stopped a walk: each is the symbol
of its kind in the tray (`☹`, `☺`) until a mind observes it, for a point, like anything else. They
used to be put on the trees already observed (`AdoptConfronters`), on the reasoning that a
confronted member could look at nobody else and so should not pay to answer the one person who
would not wait. That made the confronter the one thing in the game thought about before it was
looked at, and the reasoning went with the lock it came from (below). A look at the confronter's
kind in the member's area lands on the confronter first (`ObserveAsync`, `IsConfronter`): they are
the one standing in the way, and among several people on a card nothing else says which. A script
observes a beast that opens on it (`click observe hostile`) before thinking about it. Somebody who
confronts a member by **coming in** — at a noise, at nightfall, with the hour — is looked at for
nothing like anything else that comes in: what is free is a mind's look, never a thought before one.

#### An act, its result, and what it sets going

A click on a waiting act carries it out. That needs the member *there*:
standing elsewhere, they are walked to the element's area first (`WalkTo`, and the act is dropped if
the walk is stopped), and `ActAsync` follows on arrival. It runs the coded rules, the evaluation, the dice, the outcome preview and `CommitOutcomeResult`, which
applies the reports, hangs the outcome under its act and puts up the **result box** (`ActResult`):
SUCCESS or FAILURE, its chips, CONTINUE (the act is not repeated: its account was just read).

**Every phase an act opens waits for that CONTINUE** (`ActResult.Then`): a fight, a conversation,
the crafting menu, the next memory, the way lost. The next screen paints over the only account of
what the act did, and with the scrolling text gone there is no history to read it back from. This
was `attack`'s own rule (the first blow) and is now the general one; a conversation used to start
on the tick the outcome committed, which under the new screen meant its SUCCESS and its "learned"
chip were never seen. With no chip to show, the box is skipped and what follows starts at once.

**A conversation is kept on the tree, under the outcome of the act that opened it**
(`ThoughtNodeKind.Dialogue`, `«`; `KeepConversation`). A conversation has no result box of its own
and needs none: its own screen lists what it changed as chips before its END button. But that screen
is gone on the press, and with no scrolling text behind the map there was nowhere to read it again.
`DialogueTreeController.Record` (a `DialogueRecord`) therefore keeps the replies as they were
chosen, the ending (success, failure, interrupted, nothing settled) and the very outcomes applied,
emotional coda included; the game controller hands it to `NarrativeController.OnDialogueCompleted`,
and it hangs from the node `SetPendingDialogue` was given — the `✓` of the act, or the `✗` of the
failed act a witness caught. A conversation no act opened (a flight a witness stopped) hangs from
whoever it was with, put on the trees for it when nothing of theirs was there (`RootSpokenWith`:
having spoken with somebody is having seen them). Under the pointer it
is "talked with the reeve · success" and the reading box gives the protagonist's lines, a line each,
the ending where an act's odds stand, and the chips. It is a record: it answers no click, and it
keeps its ink whatever becomes of its branch — gold won, purple lost or walked away from.
`--auto-dialogue` leaves one too, with no reply in it.

**Walking away is the one ending put up as a result** (`INTERRUPTED`, `ActResult.Title`): the footer
INTERRUPT closes the conversation's screen on the press, so the standing it costs was shown nowhere
— its chip went to the scrolling text, which no longer exists. `cli/system/dialogue_record.cli`,
`dialogue_record_lost.cli` and `dialogue_record_interrupted.cli`.

**The noetic rules in one place** (the reasons are in "The economy of a visit"): every observation,
thinking, means, implement, speech and roll costs a point, and nothing is looked at for
free but the scene box and what has just come in (above); a successful act refills the acting member's pool then and there, a failed one does not; with
no point left nothing answers but the way out and another member; a fight, a conversation or
a menu hands back a full pool to every member standing where it happened (`ResumeNarration`); the
two opening phases cost nothing.

#### Walking, confrontation and the way out

**Walking by ways the party knows is free and is not an act.** `WalkTo` takes the played member
anywhere `AreaVisits.BackReach` reaches — never through a door locked against them, never from
other ground into private — for no point and no roll, shown as a short walk on the map (instant
under `--cli`). **Known is gone by** (`AreaVisits.IsKnownWay`: the way's key is in `TakenLinks`),
for the plain way between neighbours as for a door. It used to be "a neighbour already stood in",
and a member sent back to an area to look at something walked there by a way nobody had ever
taken; two areas each reached by other ways are not thereby joined. A plain way never taken that
leads to ground already stood on is an act like any other, and teaches what a new way back teaches
(`IsNewWayBack`, the way-back lessons). **An area is visited or unknown, and only standing in it
visits it** (`AreaVisits.Move`): following a track used to record the areas it ran past as stood in
and the plain ways between them as taken, so the player could then walk for nothing to a barn they
had only gone by. The path itself is the way now known. **A move that walks through other areas
records only where it ends** — behind somebody followed, stalked or tracked, led to premises,
presented: every area and way of such a walk used to be recorded, and LEAVE then walked back through
rooms nobody had stood in, whose scene had never been told and whose card had no picture
(`cli/system/leave_known_route.cli`). `BackReach` also enters only areas stood in, whatever recorded
the way. There used to be a third state between them, an area *seen* (named and dimmed, no picture,
no free walk), from a way looked at or a path followed past it; it decided nothing, and read on the
map as a place visited. **And a free walk by a path goes along the path's own line**
(`WalkTo`, `Leave`), as the act that followed it did: it used to be opened up into the areas the
path runs past (`ThroughPaths`) and walked card by card through them, where nobody had stood. They
are still weighed for whoever would stop the walk, and only a walk stopped in one goes into it.
`cli/system/walk_path_not_through.cli`. A click on a card does it; so does acting on something in another area (an act thought of
there). Looking at something in another area is not offered: the member walks there first. It replaced the Go Back verb, which priced the same walk at a difficulty-2 roll and asked for
its destination on a second map. A move along a way *not* yet taken is still an act: a thought on
the way's symbol and a roll. Thinking needs no presence; looking and acting do — and looking asks the member to be there
already, not to be walked there by the click.

**The walk stops where somebody would confront the walker, with no roll.** Every area on the way
but the last is weighed as though the member stood in it (`ConfrontationAt`, the areas a path runs
past among them): in the first where an enemy or a witness would stop them they stand, confronted,
and what they set out to do is dropped. Only RUNAWAY rolls.

**A confrontation holds the member where they stand, and no more** (`IsEnabled`, from
`ConfrontationOf(Mind)`): they cannot be walked away and speak to nobody, so only what is in their
own area answers — but all of it does: every symbol on their card, the ways leaving it, the `?` of
what they have observed there. It used to lock looking and thinking to the confronter alone, which
made a room with an enemy in it a room with one thing in it. **What may be done is left to the
rules, which already said it**: the rules of choice offer a thinking mind only the acts that answer
the confronter unless a discreet means is held (`ConfrontedOffersOnlyAnswersRule`), and the rules
of action refuse on the click a means that is not discreet (`UnderThreatImpossibleRule`,
`ConfrontedImpossibleRule`). `StubsOf` applies the first of those to the `?` itself: an element
that would be left no act to choose from shows none, where a thought would cost a point to find
nothing to do. Acts already waiting where the member stands stay clickable as before. Members
elsewhere are not confronted, and wait (see "The party"). `cli/system/confronted_hostile.cli`, `confronted_witness.cli`.

**A confrontation is framed, beats, and changes the music.** Nothing on the screen used to say a
member was confronted but the way out reading RUNAWAY, and with the confronter no longer put on
the trees nothing said who it was either.

- **The frame** (`CardFrame.Confronted`, `MapTreeOverlay.PaintAlarm`): a double line one cell
  outside the card of every confronted member, in purple. Where a line of the map already runs
  the line is kept and takes the frame's ink, so the frame is crossed and not cut. **It runs round
  every symbol standing on the frame** (what is unobserved here, a knot, a way's end): it is painted
  after the tree, and used to paint over the tips, so the wolf that caused the confrontation could
  not be seen at all. The cells are taken before `Flush`, which forgets them.
- **The beat** (`MapFrame.BeatLit`, `Config.NarrativeUI.ConfrontationBeatMs` = 450): the frame is
  bright purple on one half and dark purple on the other. **Only the ink changes** — the glyphs
  stand on both halves, so `dump` and `expect` read the same screen whenever they look.
- **Whoever confronts beats with it** (`MapFrame.Confronters`, read in the painter's `Symbol`
  ahead of every other ink, on a purple-black ground in place of the gold one): the root of their
  tree once looked at and the knot it is rooted at on the frame, else their symbol in the tray
  — every anonymous symbol of their kind on that card, since a look at that kind lands on them
  first. A witness's `☺` beats purple like an enemy's `☹`: which of four people on a card is the
  one who will not let you leave is exactly what the screen did not say.
- **The rest of the map goes into the shade** (`MapCanvas.Shade`, at the end of the overlay's
  `Paint`): every cell loses its hue and most of its light (ink ×0.42, ground ×0.55 of its
  luminance), glyphs standing. What stays lit is `_lit`: the framed cards with their frames, every
  cell of the trees under them (`_litTree`, records included), every symbol a click still acts on
  wherever it stands (a way leaving the area, on its line) and the way out. So the shade is the
  same statement `IsEnabled` makes — nothing out there answers while this lasts — made before the
  pointer has to find it out. **A way's far copy is spent too**: a long line carries its symbol
  near each card it leaves, both the same `WaySymbol`, so the copy beside a distant card stayed gold
  on the greyed map as if something over there answered. Under a confrontation only the copy at
  the end the way is looked at from (`WayFrame.LookedFrom`, the member's own area) is drawn live;
  the other is drawn in the disabled ink with no tag, so it neither lights nor takes a click.
- **The music** (`AmbianceEngine.SetConfronted`, asked every tick from `RenderPanel` and acted on
  when it changes): the composer writes standoff pieces while it lasts — an idiom of its own, a
  heartbeat drum under a creeping semitone figure and a few cold notes; see the `music` skill's
  `idioms.md`. It opens on 0.6 s of silence so it is heard at once, and ends through the ordinary
  bridge. The mood asked for is still the place's; `inspect music` ends on `confronted=yes|no`. `cli/system/confronted_hostile.cli` asserts the
  frame and the request.

Two things had to change for a confrontation to be liveable:

- **Somebody asleep witnesses nothing** (`WitnessSelector.SelectFrom` skips `IsSleeping`). And
  `SceneNpc.IsSleeping` had been answering *awake* about everybody actually asleep: it asked for a
  bed in the room, and `SceneNpcPlacement` takes the bed out of `BuildingRooms.BedsIn` the moment it
  merges sleeper and bed into a `SleepingNpcPointOfInterest`. So every sleeper was a Visual witness,
  and a burglar's bedroom opened on a `NoBusinessHere` confrontation by a person the map showed as
  a thing — nothing to look at, nothing to think about, only RUNAWAY. It now also recognises a
  sleeper already in their bed.
- Arriving in a private room whose householder is *awake* still means being confronted at once.
  That is the rule working; scripts that want to act there go at night.

**The way out is a glyph on the map** (`⎆`, laid only in `NarrationPhase.Exploration`), not a footer
button, and a symbol like the rest (`ExitSymbol`). It is LEAVE, or RUNAWAY while somebody confronts
the played member (`ExitLabel`; the label under the pointer says which, and `inspect where` reports
`exit=`). LEAVE walks **every** member out
from where they stand, those standing together going together, and is stopped as any walk is — the
view goes to whoever was stopped and the rest stay where they had got to. RUNAWAY is the confronted
member's alone and is the roll it always was, made again at every area on the way where somebody
would stop them (see "Crime").

#### The party: independent members

- **Each member has an area, a token and trees of their own.** A move moves the member who made it.
  All of them enter at the place's entry area. The token on a card is the protagonist glyph for every
  member, a beast as a person (which member it is, the pointer says); clicking one plays that member (`Switch`), for nothing, and re-expands every verb for
  the body that would now perform it. **The switch a click makes is shown first** (`BeginSwitch`,
  `MapTreeOverlay.Swap.cs`, a `MemberSwap` on `_overlay.Swap`): the tree goes back into its base
  (`HoldTree`), the played member's glyph walks from the base out to their token on the name row,
  then the clicked member's from their token to the middle of their card, and only then is
  `Switch` called (`AdvanceSwap`, on `SwapDone`) and the tree there grows. Busy meanwhile; a click
  makes it at once; at once under `--cli` unless `--tree-growth`, and `CliWalking` covers it. The
  switches made for the player (a spent pool, a confrontation, a stopped walk) stay instant.
- **Trees are private, and so is what is known.** What one member observed is on their map only,
  and on a later visit it is named for that member only: an entry of `Scene.KnownElements` is the
  member's key and the element's (`ElementMemory.EntryOf`, "Protagonist>poi|…", "Brindletail>npc|…";
  an entry with no member, from a save written before, reads as the protagonist's). **The areas,
  the ways and the routines stay the party's** — a way seen or gone by is known to all
  (`SeenLinks` / `TakenLinks`), so one member walks straight to ground another discovered. Known
  used to be the place's and named for everybody, which left speaking with nothing to give beyond
  the visit. The menu maps are the party's and count what any member knows (`AnybodyKnows`).
  `cli/system/known_per_member.cli`.
- **Speaking shares one element.** A `❝` on an observed element is offered to a member with a
  speaking mind for each companion standing in the same area or one next to it (`WithinSpeech`,
  `AreNextTo`: a neighbour or any connector but a view) — one mark a listener, named under the
  pointer. It costs the speaker a point, hangs what
  was said under the speaker's element, and plants that element on the listener's trees with the
  words as its root — **and makes it known to the listener** (`ElementMemory.Learn(…, companion)`),
  named on their own map of every later visit. The view stays on the speaker: speaking is not switching.
  **Told once is told**: the speech node carries its `Listener`, and `StubsOf` offers no `❝` to a
  listener the element was already told to (`cli/system/party_speak.cli`). This is what Speak
  About became — it used to hand the whole narration to the companion.
- **A fight takes the members standing where it breaks out** (`MembersAt`, the one played first),
  and whoever is fought counts those members enemies. See "Death, and where it is reckoned" for a
  fight lost without the protagonist in it.
- **A conversation with the people of a place is the protagonist's.** `Verb.MayBePerformedBy`
  (sealed into `IsPossible` beside the anatomy gate) is overridden by `DialogueVerb` to
  `actor is Protagonist`: the tree's replies, its affinity and what it settles are all keyed to the
  protagonist, and a companion two rooms away opening a tree would have had the protagonist answer
  for them from where they were not.
- **A confrontation holds the whole party** (`HeldBack`, `ConfrontedMinds`). While somebody
  confronts one member, the members nobody confronts do nothing: `SettleSpent` sends the view to a
  confronted member (one with a point first) whenever the played one is not, their tokens cannot be
  played (`IsEnabled`'s `TokenSymbol` case; the label says "waits: confrontation"),
  `MembersWithPoints` leaves them out — so the out-of-points box of a confronted member offers
  RUNAWAY and no PLAY button for them — and `IsEnabled` answers no for everything else while the
  played member is held. It used to be "members elsewhere are untouched", and a companion two rooms
  away went on with their errand while the protagonist stood under a wolf. `cli/system/confronted_party.cli`.
- **The roster follows the party** (`SyncRoster`): somebody recruited mid-visit stands where the
  member who won them over stands, with nothing observed; somebody dead or sent away is gone with
  their trees, and the protagonist is played if they were the one being played.

#### The scene box: the picture of a place, and the look at the whole of it

**The narration is the whole screen.** `NarrativeUI` has no padding: the map, its header and its
status row fill the terminal, closed by a rail down each side. `RunModeEnter` turns the world off for
`LocationInteraction` and `GetUp` but keeps the sky: the terminal is square and the window is not, so
the sky fills the margins. Inside the terminal the ground is opaque black
(`Config.NarrativeUI.SkyVeil`: the narration's `Ground` and the map's `Canvas`), so the sky is seen
round the map and never behind it; it was a veil at 0.55 once, and the stars read as noise under the
trees. Cards, lines, sections and boxes keep their own grounds. Only `ChildhoodReminescence`
turns the sky off too, and is played chromeless (see "The two opening phases"). `inspect overlay` reads `sky shows|hidden|off see_through=<cells>`. A visit used to
be a window with the world turning behind it.

**A menu a visit opens is drawn over the map, not over the world.** Dialogue, Trading, Crafting,
Working and Gathering (`IsMenuOverMap`) are entered with the map captured first
(`NarrativeController.RenderBackdrop`: header, map and status, no box, no hover), darkened to 0.38
(`MapBackdrop.Capture`), and laid under every cell the menu leaves empty (`MapBackdrop.Under`, after
each adapter's `Update`). The world stays off while it lasts, and the sky stays on. A routine's
menu is one of them: it opens over the narration's map, which the tree is kept off until it closes.

**The scene box** (`NarrativeController.Scenery.cs`) opens by itself the first time the played
member stands in an area at an hour this visit (`_scenesAsked`, keyed by area and `TimePeriod`): on
arrival, after a walk or a move into a new area, after a wait that changes the hour, on a switch to a
member standing elsewhere. **Not after an hour an act lost or spent** (a failure that wastes time,
anything else whose passage `CommitOutcomeResult` plays): the time box's passage is the look at the
new hour there, as for the hour shortcut (`EndShift`). It used to be told again, and its picture
dissolved from the old hour to the new a second time, right after the time box had. It waits for the screen to be free (`ScenePending`: nothing busy, no
popup, no out-of-points box, no phase transition). In the childhood it opens once, on the first
memory (see "The two opening phases"), and no eye opens it again.

- **The picture** is the area's (`AreaPictures.For`, 160x80 in the room of 80x40, by the area's **type**; see the
  `area-art` skill), at the hour's light, seeded from the location id and the area's key so a place
  looks the same on every visit, and in the country the factory built (`Scene.Cover`: a pond in a
  forest or a jungle is drawn among trees, the same pond on a plain is not). The get-up draws `AreaPictures.Sleeper` instead: a body asleep
  under the lone tree. `ScenePicture` reveals it glyph by glyph over 2.5 s, in steps of
  `Config.NarrativeUI.RevealStepMs` (50 ms) with a `GlyphTick` each (`TickPreview`), and **the text
  waits for it**: the scene's text is written once the picture is whole (see "The text on screen"
  below). **Once that text is ready the rest of the picture is drawn twice as fast**
  (`ScenePicture.Hasten`, `Config.NarrativeUI.PictureHaste`, from the glyph it had reached, still a
  step a tick): ready is the segment's first clause said aloud, or, where nothing is said, its first
  words written by the model (`PreviewPart.View`). The picture is the wait for the text, and it no
  longer keeps a text that has come waiting the whole 2.5 s. CONTINUE waits for both
  (`PreviewSnapshot.Ready`), and a click while either is behind finishes it (`FinishScenePicture`).
  Whole at once under `--cli` (not `--record`, nor `--picture-reveal`).
- **A place seen before at another hour is not drawn from the black.** Each telling writes the
  hour into `Scene.SeenPeriods` (by area key; the mental map's, so it holds across visits); where
  the box does not open by itself, standing in an area writes it (`SettleScene`). Told again at
  another hour — a wait, or a later visit — the picture of the hour last seen is shown whole and
  turns into this one cell by cell (`ScenePicture.From`, `CellSource`), in the time box's own
  order (`ScenePicture.DissolveOrder`, which `TimePassageBox` now shares), over the same 2.5 s.
  **After a wait it is neither**: the time box has just turned the place into its hour, and the
  scene is told over the picture it ended on, whole (`_passedTo`).
  `inspect scene` says which on each `scene told` line: `from=<Period>`, `from=black` or
  `from=passage`;
  `inspect mental-maps` counts the areas with an hour (`hours=`).
- **The text** is written under the picture by a random observing mind of the played member
  (`SceneMind`: none the body can no longer carry), from
  `NeutralNarration.SceneOverview` — the area's context, the hour, one of its descriptions — or
  `SceneWaking` in the get-up. **Confronted where it is told, the scene is the confrontation**
  (`NeutralNarration.SceneConfronted`, from `ConfrontationAt(area, _active)`): where and when, then
  who stands in the way and why (an enemy meaning harm, no business on private ground, a witness
  come for the member, a householder home to find them waiting), in place of what the place is
  like. An enemy walking in after a failed act had a text (the outcome's), an enemy already there on
  arrival had none, and the description of a den said nothing of the wolf in it. The confronter is
  named as a sentence names them (`NpcPhrase`) and is still the tray's symbol: named, not observed.
  `cli/system/scene_confronted.cli`, `scene_confronted_witness.cli`. **It costs no noetic point and puts nothing on the trees**: it is the
  look at the whole, not at any one thing, and no symbol is spent. It goes to the journal as an
  observation (`Chronicle`) on CONTINUE.
- **The eye before the area's name reads it again, and opens it**: once a scene was told where the
  played member stands, their card carries a `ʘ` (`Config.Symbols.MapScene`) at the left of its
  name's first row, the name moved two cells right (`IMapOverlay.BandLead`). It is a map symbol like
  the trees' (`SceneSymbol`, painted by `MapTreeOverlay.PaintCard`, gold on the lit ground and
  inverted under the pointer): hovered, the scene's text is read in the reading box at the bottom,
  as a node's is; clicked (`OpenScene`), the scene box opens again with the picture whole, the text
  and a CONTINUE (`_sceneOpen`, `RenderSceneOpen`), which holds the screen (`Busy`) until pressed.
  Escape closes it too (`ClosePopup`). Free: no point, nothing on the trees.
- **The picture's size**: it takes `AreaPictures.CellsW`x`CellsH` terminal cells, 80x40, and is
  drawn at `Scale` = 2 picture cells to a terminal cell each way: 160x80 (`Width`/`Height`), twice
  the definition in the same room. It was 60x30, then 80x40 in the terminal's own cells; the half
  cells are the default since the trial `--area-art-fine`. `--area-art-size <WxH>` gives it another
  room for a trial, and `--area-art-coarse` draws it in the terminal's own cells as before (the
  scene box and the time box take their size from the room).
- **The half cells are a second layer** (`src/terminal/FineLayer.cs`, `TerminalHUD.Fine`), drawn
  after the main grid and before the pointer's popup, one instanced draw of the half cells under
  marked cells only. `PictureCells.Draw` puts a picture there. **The main terminal stays the
  authority**: the layer shows only through cells marked `TerminalCell.Fine` (`MarkFine`), and any
  write to such a cell takes the mark away, so a menu or a box drawn over the picture hides it with
  nobody telling the layer. Lay a picture out by `PictureCells.CellsW`/`CellsH`, the cells it
  covers, never by its own size. Each covered cell keeps a glyph of its own for `dump`;
  `inspect overlay` counts the layer as `fine cells=<n>`. The layer rebuilds its instances when a
  half cell really changes, a mark moves, the atlas grows or the window is resized: a write that
  raised no change once left a picture drawn to the row its reveal had reached.
- **A cell can also be drawn OVER rather than replaced** (`TerminalCell.FineOver`,
  `TerminalHUD.MarkFineOver`): the cell's own glyph is drawn by the main pass and its four half
  cells on top, a half cell whose ground has an alpha under 1 letting it show through, tinted. Taken
  away by any write, as `Fine` is. `inspect overlay` reads `fine cells=<n> over=<m>`. Its two uses
  are the humors' flow (below) and **the blood in the body art** (`src/game/creation/BodyVessels.cs`): on the creation screen's organ
  step and the Anatomy tab (`BodyArtViewer.ShowVessels`, moved on by `AnimateVessels` every frame),
  arteries and veins are grown from the art's body cells at run time — from the cells of the
  subject's `HeartOrgan` (by type; the body's deepest point without one), great vessels to the local
  maxima of the distance from the heart, twigs to a hashed grid riding the nearest vessel, veins
  beside the arteries on a noise of their own — and drops of blood run along them on a heartbeat. No
  `Random`: the noise is a hash, so a body bleeds the same way in every run, and a new body art
  bleeds with no work. A vessel is a faint wash under the art (alpha 0.06–0.22), a drop of blood a
  dot (`•` with a `·` tail), never a lit square: the first version lit each drop's square and washed
  the vessels twice as strongly, which the developer found too loud; dots alone, with no wash, lost
  the vessels' shape. Purple and greyish purple only. **A vessel enters a limb only at its joint**
  (`BodyVessels.Joints`): each visual zone long enough to be a limb (its long axis at least 1.7 times its
  width) is entered only through the fifth of its length nearest the heart, so a path no longer cuts
  across from the chest into the elbow because that side of the zone is closer. **The heart beats**:
  its cells flush with a bright purple ground on the lub and the dub (alpha 0.06 to 0.56), and a
  pressure wave runs out along the arteries with each; drops alone at the heart were not seen, and
  the sound read as disconnected from the picture.
  **The heart is heard**: each beat the viewer draws (`BodyArtViewer.TakeHeartbeat`, polled by the
  controller from both screens) plays `SoundEffectType.Heartbeat`, a soft lub-dub synthesised in
  `UiSfxPlayer.HeartbeatSamples` on a waveOut voice of its own (OpenAL's rotation elsewhere); the dub's
  delay (`HeartbeatDub`) is the drawn heart's second pulse too. `--export-sfx` writes `heartbeat.wav`. Decoration: `dump` reads the art, a hovered
  part's cells are not marked (the highlight stays clean), the Inventory's dimmed body has none.
  `cli/system/body_vessels.cli`.
  **The humors flow** (`src/game/management/HumorFlow.cs`, on the Humors tab, moved on by
  `HumorMenuRenderer.Animate`): the art never said where a queue starts or ends, so drops run along
  each queue's places in order, from its entry (place 1, the centre of its spiral, where a humor is
  secreted) to its end (place 49, the middle of the art, where the four meet), built from the position
  maps alone. The entry is a well that flares gold as each wave leaves it, a wave of light runs out along
  the channel, and the end glows as each drop reaches it. A drop is a pale dot on a glow of the humor
  it passes over: a dot of that humor's own colour vanished into its symbol, and a steady faint wash,
  as the vessels have, was lost under the dither, so the wave lights whole cells and only its crest is
  drawn. **The flow ends where a humor is really spent**: at the front of the black bile stacked at
  the back (`HumorQueue.PeekConsumable`), the stack washed dark purple and still; a queue all black bile
  does not flow. The panel says which place is the `entry, newest` and which the `end, oldest`.
  `point humor <queue> <entry|end|n>` hovers a place; `cli/system/humor_flow.cli`.
- **A picture costs about 3.5 times what an 80x40 one did to generate** (median 68 ms, slowest
  165 ms in Release), on the main thread as the scene opens, and while the wait box is hovered over
  an hour not drawn yet. Each is cached for the run. `cli/system/scene_observation_fine.cli`,
  `scene_observation_coarse.cli`.

`--scene-observation` is what opens it under `--cli`: `Config.Debug.SceneObservation` is on by
default, but under `--cli` it opens only when forced, or every script would have one more box to
press through on arrival. `inspect scene` reads `scene box=up picture="Area · Period" caption=…
revealed=a/b complete= mind= text=` (or `box=again …` while opened from the eye, or `box=none opens_by_self= eye= reading=`) and one `scene told
area= period= mind= picture=160x80 caption= text=` line per scene told this visit; `point scene`
puts the pointer on the eye before the played member's area name, `click scene` clicks it. The CLI's `wait` holds while a scene is pending,
because the box takes the screen one tick after a walk or a result frees it.
`cli/system/scene_observation.cli`, `scene_observation_getup.cli`.

#### The mind's picture: every text a mind writes is headed by it

**Every modus mentis has a picture, and every text a mind writes is shown under it**: a look, a
thought, a means taking an act on or refusing it, a will declining, an outcome, an emotion, a
conversation's replies. 80x60 in half cells, in the room of 40x30 (`MindPictures`; see the
`mind-art` skill for how they are drawn). It is the scene box's layout at the picture's size: the
box is as wide as the picture (44), half the scene box's 84, so **the look at the whole place keeps
the larger box**. Under it `MindTextRows` (16) rows of text at the least, where the scene box keeps
`SceneTextRows` (9); a longer text grows the box downward rather than lose its first lines, which
the scene box's auto-scroll would. It replaced a picture-less box of half the content's width and
height with a progress bar.

- **A fixed asset, not a generator.** A mind is drawn from its id (`Minds.Hash`), never from the run's
  seed: the same picture in every run, like the sky. Sixteen minds are drawn by hand
  (`art/mind/Bespoke.cs`); the thirteen minds of an art, Iconology among them, are each drawn as a
  work of their medium (`art/mind/Works.cs`: a woodcut, a mosaic, a medal…), and every iconography
  as an embroidered strip with its subject's name stitched on it (`Frames.Chronicle`), and every
  historical mind in a setting that says its stance (`HistoricalArt`: arch or banner, placard or
  gaol, tablet or candles, defaced panel or puppet booth);
  the rest are sigils (`art/mind/Table.cs`) — one symbol in a frame, a
  concrete one (chains, open hands, a door, an anvil…) where the symbol alone would not say the
  mind, never two symbols side by side; two long implements crossed are the one pairing kept (a
  sword over a hammer for swordsmithing) — generated from `tools/mind_art/sigils.tsv` by
  `draft_table.py`. **A new modus mentis needs a line there**, and
  `--mind-art-audit` fails it until it has one — unless it is a later version of another mind
  (`ModusMentis.Likeness`: the childhood reminescence once the childhood is over, see "The two
  opening phases"), which is drawn and heard as the mind it is a version of.
- **Begun with the mind, not its title.** `LlmPreviewSession.BeginPart(ModusMentis)` and
  `BeginAccumulatingPart(ModusMentis)` title the part (`PreviewTitles.For`) and give it the picture
  (`ScenePicture` with `Mind` set, `IsMind`). A part
  begun with a string has no picture and keeps the plain box: what a person spoken to says, an
  outcome no mind narrates ("OUTCOME"). The scene part is begun with a string and given the place's
  picture.
- **Shown as the scene's is**: revealed in steps with a `GlyphTick` each, the text written under
  it only once it is whole, CONTINUE waiting for both, a click finishing whichever is behind
  (`FinishScenePicture` in the narration, the first branch of `DialogueTreeController.OnMouseClick`
  in a conversation, both `LlmPreviewSession.FinishShowing`), the rest drawn twice as fast once the
  text under it is ready; whole at once under `--cli`. **The same
  mind going on from the part begun before keeps its picture standing**, shown whole
  (`LlmPreviewSession._lastMind`), within one session: an outcome and the emotion it stirs by one
  mind are one picture, not two reveals (a thought begins a session of its own, so a look and the
  thought after it are two).
- **The text on screen is not the model's pace** (`TextReveal`, one per `PreviewPart`). The model
  streams into the part from the moment it is begun, whatever the box shows, so a slow machine
  loses nothing to the animation. The box writes what has come **a word at a time, each word a
  `GlyphTick`**, never faster than `Config.NarrativeUI.TextMaxCharsPerSecond` (60) and never two
  words closer than `RevealStepMs`; a slower model is shown as it writes. **A segment is not begun
  on screen before the picture it is written under has finished appearing** — the picture draws,
  then the text types, never both at once. Each segment of an accumulating part keeps the title
  and picture it was written under (`PreviewPart._finalizedLooks`), shown when the box reaches it, not when the
  model does.
  `PreviewSnapshot.Written` is whether all that has come is shown; `Ready` needs it, and a click
  while the text is behind shows the segment being written whole (`ShowSegment`), the next one
  starting again at the pace under its own picture. `View()` advances it as the snapshot is read,
  on the clock, under the session's lock. Instant under `--cli` (not `--record`); the CLI's
  `preview=ready`, `advance` and `Busy` read `Ready`, so a `--record` waits for the typing as a
  player does. `inspect picture` reads `written=`. **Instant still waits for each picture**
  (`TextReveal.ShowAllAllowed`): every segment is shown at once as far as its picture allows, which
  changes nothing where the pictures are whole at once, and under `--picture-reveal` lets a script
  see a box before its text is written.
- **A mind's text is said aloud, a clause at a time, and the voice is the pace**
  (`src/audio/voice/`, `src/game/narrative/voice/`). A segment a mind writes
  (`PreviewPart.Speaker`) is cut into clauses as the model streams it (`NarrationClauses`: after
  `, ; : . ! ? … — –` and a space, a clause under three words held for the next), and each clause
  is sanitized, flavoured and handed to the box (`ILlmPreviewSink.OnClause`) the moment its mark
  arrives. `Voices.Speak` reads each in the mind's voice on one worker thread, in order (Piper's
  libritts_r through sherpa-onnx, then `InnerVoice`'s effects), so the next clause is being made
  while this one plays: the first words are heard a clause after the model began, not after it
  finished. The segment's clauses are one `SpokenSegment` (pieces of `(Start, VoiceLine)`); it
  waits for its first piece (`VoiceAllows`), and `TextReveal.Advance` shows each word as the voice
  reaches it (`VoiceLine.CharsShown`, from the phrase timings the reading recorded,
  `VoiceClip.Spans`). A clause begins once the one before is `Through`: said, and the pause after
  its mark waited out (`StopPause` 0.30 s after a full stop, `PartPause` 0.16, `CommaPause` 0.10,
  divided by the tempo). `VoiceOut` mixes every line still playing, so one clause's echo rings under
  the next. A piece that fails is written at the reading pace, and an open segment with no piece
  left waits for the model. `FinalizeSegment` reconciles the pieces with the final text (`Reconcile`:
  a text cut short, a refusal that ended it early) and closes the segment. Voiced words make no tick.
  **CONTINUE waits for the last word** (`Ready` needs `Written`). A click while the text is behind
  shows it whole and the voice goes on to the segment's end (where another segment
  follows, only the clause being said is finished); CONTINUE stops whatever is still mid-word, with a 40 ms fade
  (`StopVoices`), and leaves a finished line's echo to ring. **The music ducks** while a voice plays
  (`VoiceOut.SpeakingChanged` → `AmbianceEngine`, ×`Config.Voice.MusicDuck`, held
  `DuckHoldSeconds` after the last sample), and the asked-for volume is kept apart from the duck so
  the Settings slider never fights it. Each mind's voice — speaker, pitch, speed, colours, echo,
  delivery — is derived from its organs, moral level, memory type, temper (its `MindAffinities` row)
  and what it is written to feel (its `EmotionTriggers`) (`MindVoices.For`, `MindVoiceDesign`), the
  same in every run, and every mind is heard `Config.Voice.Tempo` (1.5) times faster than that (the
  pauses divided by it, the model asked for `ModelSpeed` 1.8, since Piper's speed is not its pace: see
  the constant). **Every mind has a speaker of its own**, written into the model's table of 904
  speakers in a row no mind is read by: aimed on five traits (pitch, brightness, pace, liveliness,
  breath; `SpeakerSpace`, generated by `tools/voice/speaker_space.py`), made from the nearest of the
  206 screened speakers of `MindVoices.Pool` and given a step of its own. The sherpa-onnx runtime takes
  a model by its path, so the table is written into a copy of the model in the local application
  data's `cache/voice/` (78 MB, named by a hash of what was written: made once, made again only when
  the voices change, the stale copy removed); where that fails the model is loaded as shipped and
  each mind is read by the real speaker its own was made from (`VoiceModel`, `SpeakerTable`).
  **The temper gives a delivery** (`VoiceDelivery`): pace, pauses, a pace that drifts from clause to
  clause (`Voices.Speak`'s index, the clause's place in its text, between 0.8 and 1.25 of the
  voice's own), a sentence's end bent down or up, and a tremor, a creak or a strain where it is
  strong. **The persona gives a standing mood** (`VoiceMood`, one for each emotion humor, from the
  humors its triggers produce and its temper), laid over the delivery as far as it is strong, and
  never under 0.6 of it (`MoodStrengthFloor`: at 0.35 two thirds of the minds in a mood were heard
  as in none): a mind that rages is heard angry whatever it says. The mood does three things: the
  delivery and colours of its preset (`MindVoiceDesign.Presets`); a move of the mind's own speaker
  on the five traits (`SpeakerShift`, applied **after** the base speaker is chosen, so the same
  person is heard in the mood, not another); and the noise the model reads with (`Noise`: steady
  for calm, sadness and hardening, rough for anger and craving, halting for fear, shame and sickness;
  gladness the model's own, since a rough noise and a chorus made glad minds lose a quarter of their
  words). **The noise is the model's, not the request's** (the VITS reader takes the speaker and
  the speed a call, nothing else), so each of the three is a copy of the model loaded beside the
  first (`VoiceModel.Noisy`, about 120 MB each: a render peaks at 708 MB with them, 342 without),
  loaded by `Voices.Warm` in the background; keep the noises few. It follows the persona and never
  the moment (the developer's choice, over a mood that followed what was happening); a third of the
  minds have none and are heard by their delivery alone, and fear and anger are as strong as the
  others. **A broken persona catches on its words**: the stutter (a grain repeated) and the holes
  (`Colour.Stutter`, `Colour.Dropout`) are lent by `MindVoiceDesign.BrokenMinds` and nothing else,
  by type, a degree each (dread, rage and blood lust come apart; superstition, gold fever, rote and
  armoured wrath catch). The eyes, the teeth, the tail and the old memory once lent them, and a
  third of the minds stuttered; the developer asked for it to mean a mind not whole. **Where it
  catches is drawn afresh in each clause** (`VoiceProfile.Clause`, set by `Voices.Read`; the seed of
  the stutter, the holes, the reverse and the wear is the voice's mixed with it): drawn once a voice,
  every clause stumbled in the same places. **Twenty-two minds have a rare voice**
  (`MindVoiceDesign.RareMinds`, by type, a `RareVoice` each; heard on the proposals page and kept
  whole by the developer), an effect no other mind has: **backwards** (heresy, exorcism: a stretch of
  a clause in two played reversed, `Colour.Reverse`, never more than 0.6 of it and only where it is
  spoken); **chant** (chant, liturgy, hagiography, vigil: the pitch held near its own middle and
  falling two semitones at the end, a psalm tone, `Colour.Chant`, a fifth under it and a little more
  room; **it is the first colour**, and the organs' layer, swell and taps are taken off, or the held
  pitch was smeared by the layers made before it and the words went to mush); **many voices**
  (mimicry: each clause read by another speaker, `VoiceProfile.Voices`, its own and five minds' at
  spread places of pitch and brightness, each at that mind's pitch); **possession** (clairvoyance,
  mysticism, dreamlore: every clause read again under the voice by the mind furthest from it,
  `VoiceProfile.Possessor`, a little slower and 90 ms ahead, at 0.4 of its loudness: at 0.6 two
  fifths of the words were left); **worn tape** (lineage lore, relic lore, elegy, childhood
  reminescence, in both its versions: a narrow band, hiss, and a warble or a drag of the tape in about one clause in two,
  `Colour.Wear`); **underground** (gravesight, obsequies, sextonry, grave robbing: dark, a short
  comb and a closed room, as through earth); **whisper only** (eavesdropping, stealth, smuggling,
  sneak art: all breath, no voiced sound). They cost words: a recogniser heard 0.67 of them on
  these minds without and 0.54 with, dreamlore falling to almost none and elegy to 0.28, which the
  developer accepted. Possession and many voices read only with minds neither rare nor broken.
  Chant, possession and underground take about half the clip's length to make, where most voices
  take a third. `--voice-audit` checks every organ has a family and colours, every mind a free row,
  the rows written (finite, apart), every broken and rare type a mind of the registry and none both,
  no mind but a broken one catching on its words, and the rare colours, speakers and possessors on
  their minds alone (`rare=` on each line). **Every mind has a body behind its voice**
  (`MindVoiceDesign.Body`, a `VoiceBody`, from the persona like everything else): the size of its
  head (`Colour.Formant`: the formants moved, the pitch kept, by a cepstral envelope warp in
  `VoiceDsp.Formant`; bigger for the beast's and the gut's organs, might, the wild beasts and
  appetite, smaller for the spirit's, mirth and charm, smallest for what creeps and flies, and a
  step of the mind's own), a growl under it for the strongest strain (`Colour.Growl`, a rough
  octave down torn by noise, not the clean double of `Layer`), an octave over it for the fey and
  the vain (`Layer` +12, never on a broken or rare mind), and a vibrato (a buzz for vermin, a slow
  sway for charm; a trembling mind's tremor now shakes at a rate of its own). The head is the first
  colour (only a chant goes before it). The heads run 0.90 to 1.18 (0.94 at least for a broken
  mind); 35 minds growl, 10 have the octave, 29 a vibrato. Measured on 47 minds, three renders each
  of two sentences (**the model reads with fresh randomness every time**: two renders of one voice
  are only 0.82 to 0.96 alike, so one render a mind cannot judge a change this size), it costs 0.06
  of the words heard (0.69 to 0.63; the growling minds 0.60 to 0.49), and it does **not** spread
  the voices apart: speaker likeness between minds 0.28 before and 0.31 after, a texture distance
  unchanged. Minds alike in persona get alike bodies. It was ported for the character it gives
  (the developer's ask, after the "Mind voices: speech, rhythm, body" page, whose single-render
  figure of a spread was noise); pushing minds apart would be a pass of its own. A first setting
  (heads from 0.87, growls to 0.35, a +12 dB lift in the band's top) cost 0.08 and was lightened.
  **Every mind then goes through one shared inner-voice
  bus** (`InnerVoice.Bus`), which is what puts a voice inside the head rather than in the room. Round
  the voice: a whisper of the same words, decorrelated between the ears so it sits round the head;
  the mind's echo; a closed space the size of a skull; the room played backwards, **swelling into
  each word** before it is said. In it: **breath** (part of the voice replaced by its own whisper)
  and a tone heard from inside (a low shelf up, a high shelf down); under it, a **ghost** an octave
  down. The layers round the voice are pushed down while a word is spoken, each by a duck of its own,
  and the whisper and the space are kept under the words. One number sets all of it,
  `Config.Voice.Inner` (1.5; 0 to 3, 0 being the bus as first made, `--voice-inner <x>` for one run;
  2 was heard as right but a little strong, 1.75 as right, and it was lowered a little for the
  words), **times how far inside the head the persona sits** (`MindVoiceDesign.Inward`, 1 to 1.5:
  the unearthly, the hidden, the dark, the dead and the sacred further in; most minds 1).
  Two lessons are in it. With every layer ducked by 0.8 the voice was a dry, practically mono voice
  whenever it spoke (L-R correlation 0.994), and a mind with few colours of its own sounded like
  somebody standing in the room. Keeping the stereo layers under the words did not cure it (heard at
  1.6 as "too much like before"), because width is lost on one speaker. What cured it is the three
  layers a single speaker carries: the breath, the swell and the ghost. They cost: at 2, words
  heard by a recogniser fall from 0.86 to 0.73, mostly to the breath and then the swell (the ghost
  costs none, measured by turning each off); the minds come out about 15% less distinct; a voice takes
  0.3 of its length to make, not 0.2. **The swell needs room before the first word**:
  each clip begins 0.14 s early (`VoiceClip.Lead`, its spans moved with it), and `VoiceLine.Through`
  takes that lead off the pause after the clause before, so the reading is no slower. **Played at `Config.Voice.BaseGain` (0.6) times the
  Settings VOICE slider** (`UserSettings.VoiceVolume`), and only while the Settings VOICE switch is on
  (`UserSettings.VoiceEnabled`; `Voices.Enabled`), which `--voice` overrides for one run. On in play,
  off under `--cli` and `--record` unless `--voice`; `--no-voice` turns it off. Without
  `models/voice/` the minds stay silent and everything is as before. **The scene box is said too**:
  `TellSceneAsync` gives the part its mind as `Speaker` (a `SpokenVoice`: the profile and who it is
  for `inspect voice`), so the look at the whole place is read in that mind's voice (the scene opened
  again from the eye is not). **A person spoken to is said too, in a voice of their own**
  (`NpcVoices`, `DialogueTreeController.NpcVoice`: their lines and the line the conversation ends
  on, `who=npc:<archetype>`). Plainer than a mind's, by the developer's ask: one of 142 clear
  speakers (`NpcVoices.Pool`, 71 of each sex, at least 0.90 of the words heard,
  `tools/voice/npc_pool.py` from `npc_screen.tsv`), chosen near what their years (older lower,
  darker, slower, breathier; a boy reads with a woman's speaker, raised), their build and their
  temper ask on the five traits, among the three nearest; a step of pitch and pace of their own;
  and **the mood their traits stand them in, heard at `Config.Voice.NpcFeeling` (0.9)** of its
  strength (the developer's choice of 0.3, 0.6 and 0.9): its pace, pauses, drift, end of sentence
  and pitch, its throat's colours (push, wavering, creak) at half, and its noise for anger and fear
  only. **The mood is declared on the trait** (`PersonalityTrait.Voice`, a `TraitVoice`: a mood, a
  weight, a push of the speaker), never by its id: a global trait with none is not heard, an
  archetype's trait with none is heard through the minds it grants at a third of their strength,
  the strongest mood wins over 0.4 (about a fifth of the people have none). **Nobody of a place
  shares a speaker** (`NpcVoices.Assign` as the scene is adopted, in id order), and a person keeps
  their voice for the process; one met on the road is given one alone. **They are heard outside the
  head** (`VoiceProfile.Space`, `OuterVoice.Bus` in place of the inner bus): a few steps away to one
  side, a plain room slightly cool, the middle lifted for the words, the room never ducked
  (`NpcVoices.Stranger`, chosen over a colder room, a further one and one that warmed with
  affinity; 0.82 to 0.88 of the words heard). **Their speakers' rows**: the 27 that are also among
  the minds' 206 are read in place; the other 115 are copied as shipped into the rows the minds
  leave free, from the end (671 written of 698 free, 27 to spare), since a mind may have written
  over their own; `--voice-audit` fails when they would meet. **A person speaks with the accent of
  their people** (`PeopleAccents`, the developer's ask: an accent a species, everything else of the
  voice the person's own; minds have none). An accent is one of espeak's English voices for the
  vowels, the r and the stress (American, southern, received, Scottish, Lancastrian, West Midlands)
  and sound changes over it, as many as fill a budget (three to fourteen), espeak's own `replace` lines (th as t, s or f; no h; w as
  v; a word's last sound unvoiced; the vowels of cup, nine, say, go, now, sit, cat, put moved;
  -ing as -in; a last l as w). Drawn per world from its seed alone (`GameRng.ForWorld(seed,
  "peoples-voice")`, in the order of its peoples), the bases dealt evenly, no two peoples of a world
  alike, a change at least each. **Every base and change carries what it was measured to cost in
  words heard, and an accent is filled to a budget** (`Budget`, 0.40 of the words): changes are
  drawn, the costlier likelier, until it is within `Fill` (0.03) of it. The costs add up (drawn
  accents heard within a few hundredths of the sum), and the bases cost most (Scottish and West
  Midlands 0.17 each, through a model trained on American speech), so a costly base takes fewer
  changes and the American many. The budget was 0.20 at first (0.68 of the words heard against 0.88
  plain); the developer heard 0.30 and 0.40 and chose 0.40 (about 0.53 heard, the worst people
  0.42): a person's words are written on the screen as they are said. **No copy of the model an accent**: the model's copy names the game's espeak voice
  (`EspeakVoice.Name`, "en-xv", written over its `voice` metadata in place), espeak reads that
  voice's file every time sherpa-onnx asks for it (before every reading), and the game rewrites the
  file before each reading (`VoiceModel.Read`, under a lock of the process and one named across
  processes, so two games never read with each other's accent). For a mind the file is espeak's own
  `en-US`, and a mind is read as with the shipped model (the same lengths, differences no larger
  than two runs of the shipped model have). The file is in a copy of espeak's data in the cache
  (`cache/voice/espeak-<hash>/`), and every copy of the model (the noise copies too) must be opened
  on that one folder: espeak takes its folder once, from the first model loaded. Where it cannot be
  made, nobody has an accent (`[voice] accents: off (…)` in the log). `--voice-audit` checks the
  catalogue, the accents of 201 worlds (distinct, even bases, the budget, no change its base already
  makes), every base a voice of espeak's data, and a mind's voice file espeak's `en-US` line for line. What is not said: an outcome no mind
  narrates. `inspect voice` (`pieces=` is the clause count; `accents=on|off` on the head,
  `accent=<base:changes|none>` on the line), `wait hold`,
  `cli/system/voice_paces_text.cli`, `voice_npc.cli`, `--voice-render-npc <dir>
  tools/voice/npc_sample.tsv [--voice-dry] [--voice-people <world> | --voice-accents "plain;us:th=t;scot:"]`
  (every line once in each accent of a world's peoples, or in each accent named).
- **Nothing judges the text but a list of words.** A text a mind writes goes through
  `TextSanitizationPipeline.Sanitize`, which is `ForbiddenWordsDictionary.Apply` (Layer 1: a
  hand-written table of anachronisms and their period words) and nothing else, synchronously, a
  clause at a time. There were two more layers, a named-entity recogniser for real-world names and a
  spotter of anachronistic terms, and a hit on either sent the whole text back to the model in a slot
  of its own to be rewritten: a second generation before the text could be shown, and before the first
  word could be said. They are gone with their tables (`SpottedTerms`, `CommonWordLexicon`); a word
  that slips through is added to the list (`--forbidden-words-audit`, `--forbidden-words-scan`).
  An observation that addresses "you" or claims to be the person observed still ends before the
  offending clause (`PersonaRewriter.LeavesTheObservation`), and the neutral text stands in when
  that leaves nothing.
- **Every step and every word ticks, and nothing cuts a tick off.** A picture used to tick when
  28 ms had passed since the last tick, which at sixty frames a second missed one step in two, and
  the text used the hover tick on a frame new text streamed in, a burst at a time; and on Windows
  every tick went through WinMM `PlaySound`, which plays one sound at a time, so a hover or a click
  cut the ticks off and a tick asked for while the last was queued was lost. A step is now a tick
  (`ScenePicture.TickDue`, a step showing nothing but blanks excepted), a word is a tick
  (`TextReveal.TickDue`), and the tick plays on a waveOut voice of its own (`GlyphVoice` in
  `UiSfxPlayer.cs`, four buffers in rotation, `PlaySound` only if it cannot be opened; `log.txt`
  says which, on a line starting `[sfx] glyph tick:`). The OpenAL backend already had voices of
  its own. **The tick is the hover's own sound** (`GlyphSamples`): it was a 7 ms tick of its own,
  11.6 dB under the hover, and under the music and the loading wash nobody heard it — the one tick
  a player heard from a box was the hover the text used to play. `--export-sfx` writes it as
  `glyph.wav`.
- **Drawn off the main thread.** A picture takes some tens of milliseconds (a few up to 200 in
  Release); the parts are often begun on the main thread, before an `await`. `AdoptScene` hands
  every member's minds to `MindPictures.Warm`, which draws them on a thread of its own; the cache is
  per mind (`Lazy`), so two minds draw at once and a second ask waits for the first. The kit keeps
  no state outside its canvas for that reason, and the audit draws every mind in parallel, twice,
  to catch it.
- **`SceneBoxUp` asks for a place's picture** (`Picture is not { IsMind: true }`): a scene's title is
  a mind's title, and the part after it by the same mind used to read as the scene box still up.
- **The Memory tab shows it too, as a vignette.** A held mind's detail box carries its picture in
  the top-left corner of the right column, the description running on its right and under it as
  text round a figure (`MemoryPanelRenderer.RenderVignette`): brought down as an area's picture is
  to a card of the narration's map (`MindPictures.Vignette`, `AreaPictures.Reduce`: braille dots,
  16x12 cells of the half-cell layer whatever `--area-art-coarse` says, the whole picture, not a
  band), its light first spread over the whole range (`stretch`, a mind's picture being a lit motif
  on a dark field that averaging sinks into it; never lifted more than two and a half times, or an
  all-dim field drowns its motif). The few pictures drawn on a **pale** ground instead, an
  iconography's linen and a blame placard's paper, came out as a white sheet: the stretch gave the
  light to the cloth. `Reduce` finds such a ground (`PaleGround`) and sets the motif off from it
  (`SetOff`): linen is laid dark under its brighter signs, each in a deeper colour with a dark contour
  one dot wide; paper is laid middling under its darker print. The full picture keeps its pale cloth. Framed by the box's own rules: the rule under the title over it,
  the column divider on its left, a rail on its right rising into that rule, a short rule under it
  joined to the divider. The longest description takes
  17 of the column's 20 rows round it. `cli/system/memory_vignette.cli`.

`inspect picture` reads whichever preview box is up, a conversation's or the narration's:
`picture box=mind|scene|plain|none title= of= mind= size= cells= caption= revealed= complete=
written= ready= hastened=`. `cli/system/mind_picture.cli`, `mind_picture_dialogue.cli`,
`picture_haste.cli` (`--picture-reveal`).

#### The legend: a cartouche at the map's foot

The narration's map carries its own legend (`NarrationLegend`), drawn after the map and before any
box, in its bottom-left corner as an old map keeps one: a double frame with a fleuron at two corners
and " ❧ legenda ☙ " in its top edge, and every symbol with one word ("you", "thing", "think",
"means", "won", "refused"…), read down four columns. It is drawn in inks that sit **under** the
map's own — a dim gold glyph, a dark grey word, a dark frame on a near-black ground, the three that
mean loss or an enemy in a dark purple — so the cards and what a click acts on stay what the eye
finds first. It draws the very `Config.Symbols` glyphs the map does; a new kind of symbol on the map
wants a word in it.

- **The letters a known way wears (D, S, P, C, W, X, ^, I) are not in it.** A way is clicked on its
  line, whatever its letter, and the pointer's label says what it is.
- **A routine is one entry, whatever its kind**: one letter (`B`) on the plate every routine icon
  stands on (`Entry.Plate`, drawn on the map's ground), the word "routine". The letter on the card
  says the kind (H, B, S, C, W), and the label says the rest.
- **It stays while the pointer is over it**: the trees grow upward and the map's foot is mostly
  empty. The pointer over it is over nothing of the map it covers (`NarrationLegend.Under`, read in
  `OnMouseMove` and `OnMouseClick`): no hover, no label, no click. Something that does stand under it
  is reached by panning the map (the arrow keys); the CLI's `point` and `click` pan a symbol or a
  card out from under it by themselves. It used to go while pointed at, which flashed it away
  whenever the pointer crossed the foot of the map. **It goes while a box holds the map** — the dice, the time box, the preview, a result,
  the scene opened again, the out-of-points box — or the reading box at the foot holds what the
  pointer is over: the legend is for reading the map, and drawn under a box it showed in fragments
  round its edges. `inspect map` reads `map legend=shown|hidden`; `point legend` puts the pointer
  on it (`map hover-card=none`, no label). Not in the childhood, whose screen is the memory alone. **`expect` leaves out the cells it wrote**
  (`NarrationLegend.Drawn`, `Holds`): it names every symbol, so `expect ⊘` or `expect-not ①` would
  otherwise be answered by the key and not the map. `expect-legend` reads them too.
  `cli/system/narration_legend.cli`.
- It replaced a legend on the pause menu, shown only when the menu was opened over a narration —
  where nobody looks while reading the map.

#### The two opening phases

They are the first two screens a player meets, and each teaches one thing. The get-up is played on
the `RestingPlace` (`AreaName` "Under the Tree", `SectionName` "The Plain", built by
`GetUpSceneFactory`); the childhood on a `MemoryArea` of its own for every memory (`AreaName`
"A Memory", `SectionName` "Childhood", `StableKey` `memory` for all of them, built by
`ReminescenceSceneFactory`). Neither has a way out.

**"Myself" is an element of the get-up** (`Scene.GetUp.SelfPointOfInterest`). It *holds* the three
facets of exhaustion, exactly as a container holds its contents (`SelfPointOfInterest.Holds`,
`ContentsOf`). In the childhood it is there too but never drawn (`Unobserved` skips it): it is the
anchor the first memory's fragments are held by. **What a memory or a body holds is unnamed until
it is looked at** — under the pointer the mind alone, in both phases (`SelfPointOfInterest.Holding`,
`UnnamedHolding`, still what a text calls it) — because a memory is not known before it comes back, whatever it hangs from.
**Which of them is looked at is the mind's choice**, as for anything a container holds. A script
still names a fragment (`click observe "a scream"`), which pins that one observation to it.

- **Childhood: the ordinary narration, kept to the memory alone** (`Remembering` in
  `NarrativeController.Screen.cs`). The same map, tree of thoughts, preview box, result box and
  scene box as a visit, with everything else taken off:
  - **One card, all picture** (`LocationMap.PictureOnly`): 26 by 13, the picture's own two to one,
    with no name band, no section panel round it and no ground marks. The picture is `MemoryArt`
    (`kinds/Memory.cs`, see the `area-art` skill): abstract, a kaleidoscope, a vortex, marbling or
    ripples, seeded by the one key every memory's area shares (`ReminescenceSceneFactory.MemoryKey`),
    so the whole childhood is one picture: a memory reached for grows the tree on it and changes
    nothing else.
  - **The canvas reaches past every edge of the screen** (`LocationMap.CanvasMargin`, 40 round a
    card that is all picture, against 4 on any other map). A map of one card was the card and a
    margin of 4, and the childhood's tree, which climbs a branch further with every memory, outgrew
    it: a branch laid where nothing fitted was put off the canvas, its symbol never drawn and its
    line running on to nothing. Nothing of a section is kept off either (`BuildGrid`), since none
    is drawn. `Force`'s blind placement is held inside the canvas on every map, and a parent at
    the edge turns its child back the other way (`InCanvas`). **Every loop that walks a link from a
    node to its child tests which side it is on** (`(to - x) * step > 0`, never `x != to`): a child
    held behind its parent by that clamp made `LinkHalves` add cells for ever, and the anvil's
    result box took the game down at 7 GB (`cli/verb/use/`).
  - **The card names nothing under the pointer** (`LocationMap.LabelAt`'s `cardLabels`, off while
    `Remembering`): a memory is no place, and the card's label read "A Memory · public · you are
    here". Its symbols keep their labels.
  - **The avatar stays on the middle of the screen** (`LocationMap.Pinned`): every render puts the
    card's middle, where the one remembering stands, on the terminal's middle cell, and the pad is
    neither drawn nor answered, nor do the arrow keys pan.
  - **Chromeless** (`NarrativeUI.Blackout`): every terminal cell opaque black, no border, header,
    status row or legend (the line that says a mind is at work stays), and no ☰
    (`MenuButtonShown`; Escape still pauses). The sky and the world are not drawn at all
    (`GlyphSphereCore.SkyRenderEnabled`, set with `WorldRenderEnabled` in `RunModeEnter` — the
    terminal is square and the window is not, so the stars would show in the margins).
  - **The first memory's fragments are its roots**: tips on the card's frame, as anything unknown
    in a place is, but **spread all round it, the top included** (`MapFrame.TipsAllRound`,
    `Spread`: each next cell as far from those before as the ring allows), not down the sides first.
  - **The first memory opens the scene box, and no other** (`SceneOpensBySelf`; `ScenePending`
    asks nothing once `_memoryTip` is set): with `NeutralNarration.Awakening` — who they are is
    lost, the childhood is what is left, it must be reached for. Each later memory used to open it
    again, with a new picture and a text of its own, which read as arriving somewhere new; now the
    card already carries its picture (`StripShown` counts the first scene told for every memory)
    and only the tree grows. **The Awakening wording was chosen by trial against the shipped
    model** (its doc comment has what was tried and why the others lost); change it the same way,
    with `tools/prompts/prompt_lib.py` and the childhood persona, not by taste. There is no eye to
    open it again (`EyeShown`): the card has no name to stand before.
  - **Every memory grows the same tree.** Each memory is a scene of its own (its fragments, its
    lines for the narrator), but `ReplaceMemory` keeps the roots across `AdoptScene`, and they are
    all kept on one card (`MapFrame.HereKey` = `MemoryCard`: the tree's growth and the tips' slots
    are keyed by it, not by each memory's area, so nothing withers between memories). The next
    memory's fragments hang from the fragment just remembered as its contents (`_memoryTip`,
    `MemoryHolder`; `◇` on the tree): branches unlocked by remembering, the trunk climbing one
    branch further with every memory. `ContentsOf` gives them only once the memory's picture has
    been shown whole.
  - **What is behind is a record.** Its elements are of scenes that are gone, so nothing of it is
    located: no `?`, no fragment of an old memory to look at, and an act left waiting on a fragment
    that was not the one remembered is `Lapsed` in `ReplaceMemory`. The texts stay to be read under
    the pointer. **What led nowhere is bygone** (`Bygone`, `SettleBygone`, weighed as each memory
    closes): a fragment that was not the one remembered with all that was made of it, and under the
    one remembered a thought that came to no remembering and a lapsed act. It is drawn grey, and the
    pointer neither inverts it nor lights its branch, nor ticks (`MapFrame.Bygone`); its label and
    text are still read. `inspect trees` adds `bygone=yes`; `point node <name>` puts the pointer on
    any element or act of the trees, a record included.
  - **The labels are short, as in a visit** (`ShortLabels`, `ByLook`): a fragment, a `?` or a means
    says what a click does and the mind that would answer, "observe · Childhood Reminescence"; an act
    says its state and its mind.
  - **A will wants nothing here** (`WillPriority.Steers` is exploration only): a memory is no place.
    A mind that also observes, thinks or acts does so here in that office, will or not. The opening
    phases never refuse.
  - **The hand-over to the get-up is struck, not swept**: `SetMode` fires `GameEventType.Hit` — the
    blow landing in a fight, the loudest sound and hardest dither pulse there is — in place of the
    `Transition` every other mode change gets. It is the first sight of the sky, the plain and the
    ordinary screen.
  - **Its mind has two versions, and the player meets one.** The childhood is played by
    `ChildhoodReminescenceModusMentis` (`childhood_reminescence`), the run's first mind, with
    rules that hold there alone: it observes, thinks and acts, and `ModusMentisRuleValidator` exempts
    it from the thinking/action rule. **It thinks and acts only as the last resort**
    (`NarrativeController.LastResort`, the developer's ask, December 2026): the memories teach other
    minds as they come back, and once one that thinks (or acts) is held and can be carried, it is
    asked in the reminescence's place — the `?` of a fragment and the means beside a thought are
    theirs, and REMEMBER is told in that means' voice. The reminescence keeps its ordinary place to
    observe. It used to be the only means of REMEMBER whatever else was held. When the childhood ends (or `--skip-childhood` simulates it),
    `SwapReminescenceForChildhoodMemory` puts its second version in its place,
    `ChildhoodMemoryModusMentis` (`childhood_memory`): an observer only, a row of affinities of its
    own, a persona built from the childhood just lived, and its own id (a fresh LLM slot, saved as
    itself by `PartyState`). **It is the same mind**: the same name, the level and the progress toward
    the next one carried over, and the first version's picture and voice — its
    `ModusMentis.Likeness` is the registry's `ChildhoodReminescenceModusMentis`, which `MindPictures`
    and `MindVoices` / `MindVoiceDesign` read in its place. So it has no line in
    `tools/mind_art/sigils.tsv` and no speaker row of its own, and the worn tape is the
    reminescence's whichever version is held. Change the look or the voice of the childhood's mind on
    the first version; `--mind-art-audit` fails a version with a picture of its own.
- **Get-up: the first ordinary screen.** A new controller. Nothing is observed: the card shows
  three things (the tree, the road, the horizon) and **one person, "myself"** (`ElementKinds.Of`
  answers `Person` for it), to be noticed like the rest. Observed, it is drawn with the
  protagonist's glyph and discloses its three sensations. **Only those lead to rising**
  (`GetUpVerb.IsPossibleFor`: a `GetUpPointOfInterest`); the scenery can be looked at and no more.
  **GET UP is always rolled against one six** and shown as that before the roll
  (`ThinkingExecutor`: the verb's base, no willingness modifier) — it is the dice's tutorial; it
  used to show `○` "cannot fail" and then roll.

#### Driving it from a script

`regions` lists every symbol by the command that clicks it. The vocabulary (see the `verifying`
skill for the whole of it):

| | |
|---|---|
| `click observe <kind\|name> [in <area>] [with <mm-id>]` | a kind (`person`, `hostile`, `thing`) is the first anonymous symbol of it (the one `--observe-only` names first); a name is a known element, a way on its line (`"Test Yard"`, `"Test Door"`) or, for a script only, something still unknown. Naming the container asks for the first thing it holds. `way` is the first view in the tray, else the first way on a line looked at from where the member stands. `with` has the named mind look in place of the paired one — a script's lever, refused on camera |
| `point observe\|think\|speak\|act\|member <what>` / `point exit` / `point card <area>` | puts the pointer on a symbol, named as `click` names it, and presses nothing: `inspect pointer-label` then reads its label and whether it is on the clickable ground, a node's text is in the reading box, a way's line is lit |
| `click think <name\|last> [with <mm-id>]` / `click speak <name> [to <member>] [with <mm-id>]` | the stubs of an observed element: the first `?` (or the named mind's, or the named mind thinking the best offer when it has none of its own); a speech mark is to one companion, the first within hearing when none is named. `last` names whatever the played member's trees took in last (`_lastRooted`) |
| `click means [<mm-id\|n>]` | asks a means beside the latest open thought to carry its act out: the first, or the one named |
| `click act <n\|word>` | rolls a waiting act, by position or by a word of its text or its verb id. Free. Prefer the word once more than one act waits: a combined act leaves the uncombined one waiting beside it |
| `click tool [<item\|n>]` | reaches for an implement beside a waiting act, or growing from the refusal of an act that needs one (those first): the first, or the one named by item id |
| `point dialogue <who\|last>` | puts the pointer on a conversation kept on the trees, by whom it was with (name, role or archetype id) or the latest: its replies, its ending and its chips are then on screen for `expect`. `inspect trees` prints `dialogue with=<archetype> ending=<word> replies=<n> chips=<n>`, `inspect texts` a `text dialogue reply "…"` and a `text dialogue chip "…"` line each |
| `click root <area>` | the root symbol under an area's card: folds the whole of that area's tree away, or unfolds it. `regions` lists `click root "<area>"`, with `(folded)`; `inspect trees` says `area_folded=yes` on the elements under it |
| `click member <name>` / `click area <name>` / `click exit` | play another member; walk by known ways; LEAVE or RUNAWAY |
| `click continue` | the dice's, the preview's or the result box's CONTINUE |
| `inspect trees` / `texts` / `known` / `symbols` | the played member's trees node by node; what each node says; what the place remembers; what `regions` lists, for `expect-state symbols` |
| `inspect where` | carries `confronted=`, `exit=LEAVE\|RUNAWAY` and `out_of_points=yes\|no` (the box that says the last point is spent is up) |
| `point scene` / `click scene` / `inspect scene` | the pointer on the eye before the played member's area name, which reads the scene's text; a click on it, which opens the scene box again; the box and every scene told (see "The scene box") |
| `inspect map` | ends on the last walk, which names the areas it went by: `walk from Test Field to Test Yard by way of Test Shore > Test Yard` |

**A label and a handle are two wordings of one thing, on purpose.** Under the pointer an element
is named as a sentence names it (`NameOf`: "think about the cart trail", through
`NeutralNarration.ThingPhrase` / `AreaPhrase` / `ItemPhrase`; "myself" and what it holds as they
are) — the title "Cart Trail" reads as a proper name. What a script types and `regions`,
`inspect symbols` and `inspect trees` print is the title (`HandleOf`: `"Test Chest"`, `"the way to
Test Yard"`), so a label can be reworded without a script noticing. `CliFindSymbol` matches either.

`expect` reads the **screen**, and a text is on screen only while its preview box is up: prose is
asserted with `expect-state texts <fragment>`. State assertions compare **with double quotes
ignored on both sides** (`CmdExpectState`): the inspect lines put quotes round names and the
tokenizer strips an assertion's own, so `area="Test Yard"` could never be asserted on as it reads.
Naming an observed container in `click observe` asks for whatever it holds first (`click observe
Myself` — which in the childhood means the memory at hand: the first of its fragments, on the
card's frame or under the fragment remembered last), and a recording (`--record`) refuses a name nobody has learned (`CliFindSymbol(…,
playerOnly: true)`) — on camera an unknown thing is clicked by its kind. `advance` drains the preview and the time box and
**stops at the result box**, which is what lets `expect SUCCESS` and the chip expects read it.

### Verbs, actions and outcomes — the three types, and what each is for

The narration loop has exactly three nouns. They were once eight, several of them named "outcome",
which is why the word alone never told you which end of the pipeline you were at.

| type | what it is | when |
|---|---|---|
| `Verb` | the abstract definition — GRAB, MOVE, ATTACK. Hand-registered in `VerbRegistry`, queried before anything exists (`IsPossible`, `DifficultyFor`, `IsIllegal`, `ExpandViews`) | — |
| `VerbAction` | a verb **in context**: verb + verbatim + target + variant. What a thinking picks as a goal (`PreselectedOutcome`) and what a click on its act node executes | before |
| `Outcome` | a **consequence**: `Apply(OutcomeContext)` changes the world, `Text` is the chip, `Verbatim` is the phrase the narrator gets | after |

Two supporting types, both deliberately thin:

- **`INarratable`** — `DisplayName` + `ToNaturalLanguageString()`. All the outcome narrator needs.
  An interface, not a base class, because three unrelated families implement it and inheriting from a
  shared *base* implied kinship they do not have — a fight's entry payload derived from something
  called `OutcomeBase` purely to be passable to `NarrateOutcomeAsync`, and so read as a consequence
  for years.
- **`NarrativeAnchor`** — a place a click can land, with exactly two subclasses: `ObservationObject`
  (look at it) and `VerbAction` (do it). Both live in the same `SubOutcomes` / `PossibleOutcomes`
  lists because a thinking draws from them together: "look closer at that" and "grab the
  flower" are both answers to "what do you want to do?".

**Do not reintroduce a second class for one event.** Every consequence used to exist twice — once as
the chip the player sees, once as a narratable the LLM is told about — written separately and free to
disagree. `WoundOutcome`/`WoundInflictionOutcome`, `HumorOutcome`/`HumorChangeOutcome`,
`FightOutcome`/`FightTriggerOutcome`, `DialogueOutcome`/`DialogueTriggerOutcome`. `Outcome` implements
`INarratable` (`DisplayName => Text`, `ToNaturalLanguageString() => Verbatim`), so one object serves
both roles, and the mode-entry payloads are now the trigger outcomes themselves.

**A conversation's effects are ordinary outcomes too.** `IDialogueOutcome` is gone: its ten
implementers are `Outcome` subclasses whose `Apply` reads `ctx.Npc` and `ctx.PartyMemberId`. The only
thing that had kept them separate was an incompatible `Apply` signature, which `OutcomeContext` now
carries for both. Because such an outcome settles its own wording at apply time (an affinity move has
to phrase "Stranger → Distant Acq.", and only the code making the change sees both sides), **a tree
hands out a fresh set per access** — `SuccessOutcomes => new[] {…}`, expression-bodied, never
`{ get; } = …`. Trees are singletons in `DialogueTreeRegistry`, so an initialised auto-property would
share one mutable outcome object across every conversation in the process.

**A `Verbatim` never pastes a raw `DisplayName`.** Display names are title-cased for the screen,
and a neutral sentence that carries one reads as a proper name the rewrite then copies — "I made my
way to Wadi, learned Trailcraft." Name things through `NeutralNarration.AreaPhrase` ("the wadi"),
`ModusMentisPhrase` ("trailcraft"), `NpcPhrase` (see below) and `ItemPhrase` / `Item.WithArticle`.
Which is a proper name is decided by **type**: `NounPhrase`'s capital test cannot tell "Wadi" from
"Hugh Furrow". The chip (`Text`) keeps the display name of a place or an item — it is read on screen
beside the memory panel.

**An NPC's proper name is not known until they give it.** Every sentence the player reads about an
NPC — a verbatim, a chip, a rule's refusal, a map label, a menu title, the dialogue header —
names them through `NpcLabelResolver.ShortLabel` (or `NpcPhrase`, which is the same thing): a person
by their role until the acting member has been introduced ("the reeve"), by name after; a beast and
shallow wildlife always by their kind ("the hyena", "the pig"). The observation prompts use the
longer `NpcLabelResolver.Resolve`, which follows the same two rules. A raw `npc.DisplayName` in such
a sentence is a leak — the threat refusal once read "under the threat of Ashgorge right here" about a
hyena nobody had met. Logs and the companion's own chips ("Joined you: …") keep the name.

`Report(text)` settles that wording and sets `Reported`; an outcome that never reports changed nothing
observable, and `ShowInUI` follows. That replaced returning `null` from `Apply`.

### How a mind is paired with what it attends to: the fit

**No language model decides anything.** Which mind looks at a thing, which thinks of an act, which
carries it out, how willingly, with what implement, and which reply a speaking mind offers are all
computed — `Cathedral.Game.Narrative.Fit`, under `src/game/narrative/fit/`. The model writes the
texts and nothing else. It replaced `ChoiceJudge` (six bounded decisions read from the letter scores
of a forward pass) and `ItemUseCritic` (two questions a tool use): each cost a second or more a
click on CPU, the same mind asked twice could only answer the same, and a player had to open a popup
and guess which of a dozen minds the judge would not refuse.

**A score is a dot product of hand-written rows.** Every modus mentis has a row of what it is drawn
to (`MindAffinities`), every kind of point of interest, area, archetype and item a row of what it is
about (`ElementAspects`), every verb a row of what it is and needs (`VerbProfiles`), every implement
what it can do (`ItemAffordances`), every dialogue reply what it is (`PlayerOption.As`), all over one
vocabulary (`Aspect`, `Affordance`). The rows live in `fit/data/` and are written by the rules of the
**`fit-data` skill** — invoke it before adding a mind, a kind, an archetype, a verb, a combinable item
or a reply. `--fit-audit` fails a missing row, and its balance half fails a mind that is never the
best fit anywhere, one that beats another everywhere, and refusal rates outside their bands.

| decision | scored by | accepted at | where |
|---|---|---|---|
| which mind looks at an element | `Fit.Observe(mind, element)` | `ObserveAccept` 1.0 | `LookOf`, `DecideLook` |
| which mind thinks of an act | `Fit.Think(mind, verb, about)` | `ThinkAccept` 1.0 — below it the act is not offered at all | `OffersOf`, `StubsOf` |
| which three means carry it out, and how willingly | `Fit.Act`, `Fit.WillingnessOf` | `ActWilling` 1.2, `ActReluctant` 0.5, eager above `EagerBent` | `RankMeans`, `MeansVerdict` |
| which three implements stand beside an act | `ToolFit.Score` → `ToolDegree` (Apt, Proper, Makeshift, Useless) | the hand's band against `ToolCombinationRules.RequiredFor(degree)` | `ToolsOf`, `ToolVerdict` |
| which reply a speaking mind writes | `Fit.Reply(mind, option.About)` | the best | `DialogueOptionGenerator` |

All of it is `NarrativeController.Pairing.cs`. **Pairing is `MindPairing.Assign`, in two steps**:
every element takes its best-fitting mind, duplicates allowed; a mind not yet chosen that fits an
element above `Fit.VarietyFloor` takes it from a mind chosen several times, so a card is not five
symbols of one mind. **Wills are no part of it**: what they want is taken off the list of acts before
the thinkers are paired (`WillClaims`, below).

**The coded rules rank before the fit, never beside it.** `MindRules` gives every candidate a
`Standing` — `Barred`, `Open`, `Favoured` — from the rules of choice (discretion under a witness,
morality, a confronter to answer) and the rules of action that would refuse on
the click. A barred mind never outranks an open one whatever it scores, and a barred mind that is
still the best there is refuses when asked. So a hard rule is a refusal with a reason, in the mind's
voice, exactly as a poor fit is.

**A refusal is final for the visit.** There is no second ask and no "accepted after one refusal":
the mind asked was already the best candidate. A look refused leaves its symbol spent and greyed
(`MemberMind.RefusedLooks`, by element, by `(area, kind)` or by a way's key; `TraySymbol.Spent`); a
means that refused is a `Refusal` node and its symbol is gone; an implement refused is not offered
for that act again (`ThoughtNode.ToolsTried`). Refused looks are forgotten only when the place is
left (`ResetSession`), not when the pool refills. Thinking never refuses: an act its best mind would
not think of is simply not on the shelf.

**`FitDecides` is off under `--playground`** (`!InOpeningPhase && (!PlaygroundMode.IsActive ||
Config.Debug.FitDecides)`): the pairings and the coded rules are those of play, but every step asked
is taken, which is what lets a script walk any chain. `--fit` turns the thresholds back on;
`--refuse-focus` (and the script command `refuse-focus on|off`, to turn it on for one look),
`--refuse-means <n>` and `--willingness <eager|reluctant>` pin single answers, and `--observe-only`,
`--goal-only` / `goal` and `--means-only` / `means` pin what is looked at, thought of and by what.
A means pin puts the named means first beside the thought and keeps the ranked others after it, so
a refusal still leaves another to ask. The two opening phases never refuse: their one verb is the
only way onward.

**What is asked of whom is on the symbol.** Pointing at a symbol names the mind that would answer
— while exploring the mind's name alone ("Keen Eye", known or not),
the symbol's glyph saying what a click does — so the persona is the hint of what the text will be. A thinking symbol names the mind only: the act is
learned when the thought is written.

**Two checks, neither an LLM.** `--fit-audit` (rows present, balance) runs with the audits.
`--fit-sample [out.jsonl]` writes a few thousand decisions taken in real places, one JSON line each
with the options and their scores, to be read for inconsistencies as the `fit-data` skill describes.
The fit was compared once against the judge it replaced, on 628 sampled decisions with the shipped
model on CPU: the two agreed on 72% of keep-or-turn-away answers, the judge's goal was among the
fit's three best 83% of the time and its reply 96%, its means 64%. The judge is deleted; that
comparison cannot be repeated and is not an audit.

A beast's tracks are named by its kind (`PlaceBeastSign`: "Triceratops Tracks"), never by its
generated name.

### A will: what it wants, and the shortest way to the nearest of it

`ModusMentisFunction.Will` plus `ModusMentis.Will` (a `WillTargets`: one to `WillTargets.Max` = 5
`WillTarget`s, in order of preference) is a modus mentis that wants a few kinds of act. **It declares
only the goals — never the steps.** `WillTarget.To<TVerb>(purpose)`, a group by `ToAny(purpose, types…)`
or a base class (`DialogueVerb` is every conversation), narrowed by `.On<TElement>()`,
`.Yielding<TItem>()` / `.YieldingAny(label, types…)`, `.YieldingKind(ItemKind)` (a family across classes:
every mushroom, every blade), `.Selling(ItemKind)` (a trader whose wares hold one), `.OnHostile()`,
`.OnBeast()`, `.Teaching<TModusMentis>()` (what declares that lesson — see "A will wants what teaches
it") or `.Where(test, label)` — types and enums throughout, never names. `Purpose` is narration
only ("pick a lock"); each target has its own, and a path is narrated with the one it reaches
(`ActionPath.Target`, `WillTargets.PurposeOf`). A single target converts implicitly, so
`Will => WillTarget.To<…>(…)` is still a one-target will; several are `WillTargets.Of(t1, t2, …)`.

**A target buys or sells, never both** (R24; a will wanting both declares two targets). A will to sell
accepts only a trader who buys something carried: `ActionPathPlanner.IsGoal` asks `TradeGate.BuysSomethingOf`
(the sell menu's reading), for every plan and so for the search for a location too. The gate is the will's,
not the verb's: a free mind may still propose to sell with nothing to offer. `cli/system/will_sell_*`.

**A modus mentis builds its targets afresh on every read** (`Will =>` is expression-bodied), so never key
anything on a `WillTarget` instance across two reads of `mm.Will`: the planner's cache keys on
`WillTargets.Key` (the targets' description), `WillAudit` snapshots `mm.Will` once, and `inspect will`
finds the reached target by its description.

**Item kinds are not trade tags.** `ItemKind` (`ItemKind.cs`) is what an item *is*, generous and
cross-cutting (a hazelnut is a nut, a fruit, food); `ItemTag` is the shelf a trader stocks from, and a
catalogue draws from the whole tag, so tagging generously there would have restocked every shelf in the
game. `Item.Kinds` is `DeclaredKinds` (a family's base class declares the family's, an item adds its own)
plus what the category implies; `--item-audit` prints each kind's items and the items with none.

**`ActionPathPlanner.Plan` is the whole mechanism**: one BFS for all the targets, over (area, period, implement obtained),
successors from `Scene.View(pov, actor, verbs)` — the live gates — and from the outcomes a success
*would* apply, read and never applied: `AreaMoveOutcome` / `DoorUnlockOutcome` move,
`TimeShiftOutcome` passes the hour, and `sit_and_wait` is every other period. **One success has one
ending**: `stalk` reports the hour and the move together, and read apart they planned on standing still
at the later hour, a place the follower never is. `cli/system/will_follow_one_ending.cli`. Only
`TransitVerbTypes` plus the goal verbs are expanded, except while a missing reference tool is sought,
when every verb is (a grab that yields it, or `propose_to_buy` on someone whose `BuyCatalog` lists it —
opaque beyond, replanned once the purchase has changed the scene). The implement is a goal verb's `ReferenceToolIds` **or any item
made for it** (`Item.MadeForVerbIds`, `ToolIdsFor`): a ring of keys is a tool made for `unlock_door`, so
a will to open a lock goes for the keys on the gatehouse pegs. **An implement never refuses a will: the tool is checked on the click and nowhere else.** Fetching one is a course the
plan prefers, never a condition. When none can be had in the place the way is planned bare-handed (`ActionPath.Unarmed`, a second
search), goal and tool-required steps alike, whatever the body carries. `PathThrough` (the lesson audit's) also takes an act the
will wants that is offered right here as it stands, even while the plan means to fetch something for it; a will's course does not. `RequiredToolRule`
asks for the tool on the roll, and the fit scores what is handed over. A narrower rule (d675c418, only with something carried
that could serve) left Butchery with nothing to say about a boar in front of an empty-handed body, which read as a bug. Nothing else is modelled, so a path never passes a fight or loot, and passes only the two
conversations whose success is known in advance: `ask_to_use_workshop` (the leave, `PoV.PlannedLeave`) and
`ask_to_be_led` (`TradeGate.NextOnPremises`, read in `Destinations` as the same question
`WalkToPremises` asks), behind its introduction like any favour. **A sit is every other hour, and the path is one of them**: `PathStep.Until` keeps the
hour the search reached by it, `ThinkingExecutor` settles the will's step on it
(`SitAndWaitVerb.Until`, the period as the action's variant, "…until dawn"), and `AskWaitUntil` then
asks nothing. A player's own wait still chooses. `sit_and_wait` is the only transit verb whose
destination was left to a choice after the dice; every other is read off its success reports. Cached until `Forget()`, which `NarrativeController.ReconcileTrees` calls: after every outcome, every change of hour, every walk and every change of the member played.

**A way the party knows costs nothing.** Walking by known ways is a click on a card and no act, so the search is a 0-1 breadth-first one: from every standing, the areas `AreaVisits.BackReach` gives are reached without a step (`KnownReach`, kept with the plans) before any verb is expanded, and `Unwind` skips those step-less links. A will's `steps=` therefore counts acts, not areas crossed — lockpicking in the Test Field, with the yard already stood in and the door off it, is one step. This replaced `backtrack` as a planned step settled on an area.
Measured: under 1 ms mean, half a second for an exhausted search in the largest city.

**Nearest first, then declaration order.** The search does not return at the first goal it meets: it
finishes that depth and keeps the goal whose target is declared first (`WillTargets.IndexOf`). So a
target nearer than the first-declared one wins — metalcraft in the Test Yard takes the iron bar on the
crate, its second target, over the ore at the rock — and between equally near ones the will's chief
want does. With one target the first goal met is kept, exactly as before. The fit is not consulted for the choice of target; it ranks only between equally short ways
through one object (`WillClaims`). `cli/system/will_nearer_target.cli`.

**The planner keeps each verb's expansion and each transit's destinations per standing** (`Offered`,
`_expanded`, `_destinations`), with the plans' lifetime: most of a search is the same transit verbs
expanded at the same standings for every will and every replan through an object. `Scene.ViewElements`
gives the view's elements in `Scene.View`'s order and `Offered` interleaves the kept expansions in that
same order, so the first goal met is the one it always was — the will audit read identically, in a third
of the time.

**One course per target, from the nearest area the body walks to for nothing.** Walking by known
ways is free, so every area the member could walk to is as near as the one they stand in, and a will
offered in each of them was one want drawn on every card of the map. `ActionPathPlanner.Course` plans
each target once, from all of those areas at once (`KnownReach` of where the member stands, that area
included, every one a start of the search at depth 0): the course begins in the area nearest the
target in acts (`ActionPath.Start`, the area of its first step), and between areas equally near, in
the one first in an order hashed from the area's `StableKey` and the target (`StableHash`, FNV-1a, the
same in every process) — a choice made once and the same from wherever the member stands, not the
scene's first area every time. **The will is offered on that course and nowhere else**: in the area it
begins in, on the element its first step is taken on (`WillPriority.CoursesFrom`). A will
with several targets may stand in several areas, one course each; two targets whose courses begin on
the same element are one `!` there, asked twice. The courses are planned again when the scene changes
(`Forget()`, from `ReconcileTrees`: an outcome, an hour, a walk, a member switched), so a way newly
gone by can move a course to the area it now leaves from. It replaced a plan from the member's own
area plus "any equally short way" through each object (`WaysThrough`, `ShortestThrough`,
`Config.Narrative.WillMaxPathSteps`), under which two people to strike were both on the way and a will
appeared on every card from which its goal was within three acts. `inspect will` lists every course
(`will-course <id> … from="<area>"`) after the nearest. **A will's sentences name the person a step
acts on** (`NeutralNarration.WillStep`, `NpcPhrase` in place of the verb's first pronoun): "I must
attack him first", said of someone else in the room, named the wrong man and the rewrite made nonsense
of it; and a refusal names what it was asked about as a sentence names it (`NameOf`: "the old man",
never his proper name). `cli/system/will_course_area.cli`, `will_equal_paths.cli`.

**`WillPriority` (rules/choice/WillRules.cs) is every narrowing, exploration only** — childhood and
get-up have one verb each:

| where | what |
|---|---|
| observation | **nothing.** Being a will gives no look: a mind looks only if it bears Observation, paired and refusing by its fit like any other, and the text it writes says nothing of a course |
| the hint | **display only, and only under the pointer** (the developer's ask, December 2026): an unobserved symbol on the card's frame (a thing, a person, a way) that would show a `!` once observed is drawn as `!` while it is pointed at, and its label ends on it (`observe · Hunt !`). It never says which will. `WantedAt` (`NarrativeController.Pairing.cs`) asks `WillClaims` itself, so the hint and the mark cannot disagree; `MapFrame.Wanted`, `MapTreeOverlay.Unseen`. What a container holds has no hint. `cli/system/will_hover_mark.cli` |
| the `!` | `WillClaims` (`NarrativeController.Pairing.cs`), once the element is observed: each held will is offered the first step of each of its courses that begins in the member's area, on this element. It stands among the `?` as a stub of its own (`StubKind.Will`, `Config.Symbols.MapWill`, `!`), first of them. A click writes its thought (`ThoughtNode.ByWill`, the course as its reason) and leaves the means beside it, exactly as a `?` does |
| thinking | **an act is proposed once, and a will first**: what a will claims is off the list the thinkers share, and a step already thought of is claimed by no will (the ledger, a wait on its hour included). When two wills want the same act, the one whose course is shorter claims it, then the one more drawn to it. A mind that bears both Will and Thinking may have both marks on one element, never for the same act |
| means | ranked by the fit like any act's; a will has no place of its own. It **never refuses a step of its own course** (`WillActionNeverRefusesItsPathRule`, `WillingnessOptions.HeldByWill`): reluctant at worst, eager or willing if the fit says so. A rule of action can still bar it |
| speech | **not narrowed.** A will may bear Speaking and then replies in every conversation, whatever its target; without it, in none |

So the chain is observation, then a thought **or** a will, then a means: the wanted thing is named once,
by whoever observed it. **Will is never a mind's only office** (R2: Observation, Thinking or Action
besides), and what it does in the other one is not narrowed by what it wants.

A mind is listed among the observers, thinkers and actors by its functions alone; the wills are a list
of their own (`PartyMember.GetWillModiMentis`). **R17** (Will ⇔ 1–5 targets), **R18** (every anatomy
that can learn it can perform a verb of **each** target — a second target a wolf cannot meet would still
steer it) and **R19** (a will declares `WillPlaces`, area kinds only) are fatal; R4 and R13 accept Will as
a thinker's office. **Any two functions may stand together, up to three in all** (R3), **but never
Observation, Thinking and Action at once** (R2; `ChildhoodReminescenceModusMentis` alone has the three,
since it carries the childhood until the memories teach others): R1 (Thinking beside Action)
and R14 (Action beside Emotion) are gone.

**A will is a desire for recognisable things, never a competence.** It was once one target: lockpicking
wants a lock, gluttony something to eat, vigil a night kept. A craft or a trait whose persona covers many
acts — stealth (moving unseen anywhere), hunt, woodcraft, husbandry, athletics, surefoot, nerve,
cold_blood, a sense like beast_sense, a judgement like appraisal — was made a will of one of them and
then refused every other thing its own description says it does, so fourteen were made ordinary again.
**Several targets are the answer to exactly that, for the specific ones**: a persona that wants
recognisable things (mycology, anglery, armoury lore, a trade) may be a will of the few things it covers —
woodcraft wants sound timber, timber to cut and seasoned wood to buy; husbandry fodder, eggs, a beast to
hand, fodder to buy. **A generic or vague persona stays an ordinary mind** — finesse, patience, scrutiny,
the senses, stealth, athletics, surefoot, nerve, cold_blood, beast_sense, appraisal: a mind whose manner
serves any act is better as a means many wills can call on. Of the fourteen, woodcraft and husbandry
became wills again.

**A disposition of general meaning is the same case.** Greed wanted only to steal, gluttony one way to
food, sloth a seat, curiosity to examine, cruelty to crush something small, humility to beg — each refused
everything else its own description covers. Every one of their acts was already offered in 84–100% of
location kinds, so a second target would only have made a general mind the audit fails, not a desire:
aesthetic, reverence, exploration, topographia, humility and
high_society_manners are ordinary minds. Greed, gluttony, covetousness and curiosity are wills again
**since wanting stopped narrowing**: they observe or think of anything, and their few targets are only
what they ask for first. Each is kept to one want or one kind of goods: with a second broad target they
reached 78-85% of location kinds and failed the audit below.
**The test is breadth**: a general disposition whose acts are narrow takes several targets instead —
friendship (a friend made, a companion taken along, a quarrel mended), gregariousness (company gathered,
a song joined, the talk joined), diligence (work found, a bench asked for).

**What a will wants decides where it idles, so each declares where it belongs**: `ModusMentis.WillPlaces`,
area kinds grouped in `Places` (`Places.Woodland`, `Places.Damp`, `Places.Shops`…), required by R19.
`--will-audit` plans every will from each and reports the share that has a way to a target (see the
audits skill). A target is added, or content where the place lacks the thing: mushrooms and herbs grow
on woodland, damp and meadow ground from a generator of their own (`SceneFactory.PlaceWildGrowth`, off
in the test location), the woodshed has an axe, the ore store a pick, the churchyard a shovel, the barn
a shovel and a pruning hook, every edifice gatehouse its key pegs, the slip sailcloth and oakum.

**A target offered almost everywhere makes a will general.** `cross`, `scale_up`, `climb_down`,
`provoke`, fuel, wood, clay, stone are in nearly every place; added as a second target they turned a
desire into a general mind, and the audit fails a will with several targets that reaches more than 75%
of location kinds. A single target whose act is everywhere (spadework digs, scenting smells) is only
noted. **A buy and a sell count as one desire** (`WillCoverageAudit.DesiresOf`): R24 makes a will to trade
write them apart, and counted as two they failed every trade will at 78%, the share of kinds with a
trader. **A tool is not a target**: the planner fetches a goal verb's implement on its own, so "lay hands
on a spade" beside `dig` only widened the will (removed from five); a dig will is narrowed by what the
ground holds instead (peat, loam, a grave). Two more that had grown general were narrowed to what their
description names: jailcraft to the doors of a stronghold and its keys (it wanted any lock anywhere),
foul_play to the cheat (murdering a sleeper reached 81% alone). Brawling wants somebody hostile (`OnHostile`: an enemy-on-sight kind, or a
person who counts somebody an enemy) or a weapon to buy, not a passer-by: struck at in a street, a
peaceful citizen was a refusal waiting at the click, and the will idled in every town.

**A will wants what teaches it.** An object that declares a will its lesson (`VerbModiMentis` on a
point of interest or an archetype, `Teach((…))`, `Lessons((…))`) is the content saying the two belong
together — and the will must then be willing to act on it, or a player who picks the very mind the
object taught is told it has no interest in the object. That was the playtest: examining petroglyphs
teaches archeology, archeology wanted only to dig, study a relic or fetch a spade, and refused the
carvings. 167 (will, object kind) pairs were in that state, from the smithy's anvil (metalcraft wanted
ore and iron, not the anvil) to the bench pews (piety). Every such will now ends on one target bound to
its own lesson: `WillTarget.To<ExamineVerb>("study what old stones remember").Teaching<ArcheologyModusMentis>()`
— the verbs the lesson is declared for, and only on what declares it, instance by instance (one
`RackPointOfInterest` class teaches harvestry, laundering, husbandry or metalcraft depending on the rack).
So:

- **Declaring a will as an object's lesson for a verb the will's `Teaching<>` target names needs nothing
  more.** For any other verb, add it to that target (`ToAny(purpose, types…).Teaching<…>()`).
- **A new will that objects teach** ends on its own `Teaching<Self>()` target, which costs a slot of the five.
- **`--will-lesson-audit`** walks every object of every location factory and fails (✗) any object that
  declares a will's lesson while offering nothing that will wants or passes through on its way. Lessons
  the verb itself gives (its default, or a contextual case in `Lessons`) are printed as notes — they
  are about the act, not the object. A pairing that is right as it stands goes in
  `WillLessonAudit.Accepted`, with the reason.
- **A `Teaching<>` target is not a desire**, so `--will-audit` judges breadth without it: it reaches only
  what the content already says teaches the will, and a will made broad by it is broad because its lesson
  is declared broadly. Tillage is the example: every `DiggableGroundPointOfInterest` teaches it on examine,
  so it wants a clay bank in the wild — if that is wrong, the lesson is what changes.

**Every childhood path leaves a thinker** (rule C3, `ReminescenceRuleValidator`, fatal): a mind with the
Thinking function, a will or not. A bare want would leave a body unable to think about anything it did
not already want. **And an observer beside the first mind** (rule C5).

**Every childhood path leaves a speaker too** (rule C4, same validator): a modus mentis with the
Speaking function, a will counting since one that bears Speaking replies in every conversation.
Without one the character has no reply in any conversation, and no speech mark under what they
have observed — speaking to a companion needs a speaking mind too. A playtest
reached exactly that, through 'a scream' → 'manure smelt' → 'something kept' (then called 'nothing') → 'a dirty traveller', and
the farm's manure fragment grants shanty for it. Both rules are also failed (✗) by `--mm-audit`,
since every audit exits before the launch check runs. Every fragment grants two or three modi mentis;
the openings and endings three.

**Changing a mind's functions regenerates people.** NPC skills are drawn from the observer, thinker and
actor pools, so a mind given an office joins that pool. Each pool is now
shuffled by a generator of its own seeded with one draw of the person's (`NpcContentGenerator.
GrantArchetypeSkills`), so a catalogue change moves only skills, never the traits, wounds and belongings
drawn after them. Before, it moved everything, and every location id built different people.

**`--mm-audit` holds two shares** (`WillAudit`, ✗ outside either): wills in the catalogue at 40–50%
(44.4%: the eleven art lores became wills), and wills among the lessons the offered
acts teach at 28–42% (28.3%, from 27%; 30.7% before the general dispositions above were made ordinary) — what a played character comes to hold. It also lists every target
of every will, each ✗ where no location offers it.
**It holds the main offices level too**: Observation, Thinking and Action each borne by 38–48% of the
catalogue (✗ outside). They were 31, 27 and 49% while a will needed no main office.
The taught share once read 56%: the obvious will to unlock is the mind unlocking teaches, so nearly every verb's
default lesson had been made a will of that verb. The general ones were made ordinary again (finesse,
keywise, awe, voyage, patience, scrutiny, the senses, the climbs and crossings, trailcraft,
forage_lore) and minds learned mostly in conversation made wills in their place. The audit samples the location
factories in rounds until every will's target has been offered somewhere — wills whose verbs need a
state play brings about (a conversation, a beast to calm or tame, a corpse to cut) are listed, not
failed. It also fails a verb whose success moves the body or the hour but is missing from
`TransitVerbTypes`. Fishing is genuinely rare (water only on a third of coasts, fish in a fifth), so
only `anglery` wants it.

| | |
|---|---|
| `inspect will` | every held will's nearest course, `will <id> steps= first= goal= target=` (a person by archetype id) `from="<area>"` (where it begins) `tool_step= aim=<k>/<n>` (which target, in declaration order) `purpose="…"`, or `steps=none`; then one `will-course <id> …` line, of the same form, per target that can be reached |
| `--will-audit [out.json]` / `--will-trace <id> [location]` | coverage, related coverage and breadth per will; why one has or lacks something to do |
| `--will-lesson-audit` | every object that teaches a will and that the will refuses |
| `cli/system/will_lesson_object.cli` | archeology plans to examine the petroglyphs that taught it, one step from the Dry Wash |
| `select mm <id>` | the memory panel's detail box for a held modus mentis, which lists a will's targets under "Wants" |
| `cli/system/will_path.cli` | plan, the way observed by any mind, the `!` on it with the course as its reason, the walk carried out by a judged means (pinned to Woodcraft), the unlock |
| `cli/system/will_never_looks.cli` | no will on an unobserved symbol, and no `!` where no course begins |
| `inspect offers` | every act on offer on the observed elements: `offer will\|think verb= mind= on "<element>" text=` |
| `cli/system/will_course_area.cli` | a course begins in the area nearest its target: a yard newly gone by moves lockpicking's course out of the field, so the field offers it nothing and the yard's door does |
| `cli/system/will_equal_paths.cli` | two people equally near to strike: the course goes for one, and the other has no `!` |
| `cli/system/will_detour.cli` / `will_claims_act.cli` | no `!` on what begins no course; an act a will proposes is no thinker's, and is not proposed twice |
| `cli/system/will_and_thought.cli` | one mind with both marks on one person, for two acts |
| `cli/system/will_step_retry.cli` | a step on the way refused by one means, carried out by the next beside the thought |
| `cli/system/will_nearer_target.cli` | of several targets the nearest is taken, whichever it is in the list |
| `cli/system/will_buys_weapon_in_city.cli` | brawling, with nobody hostile in a city, plans to buy a weapon |
| `cli/system/will_mycology_forest.cli` / `will_kind_target.cli` | mycology in a forest; a desert truffle answering a target by kind |
| `cli/system/will_memory_targets.cli` | the memory panel lists each target |

### Hidden acts, and the minds of history

**A hidden act is one only a will can think of** (`Verb.OnlyByWill`). It is possible like any other
and sits in the scene's verbs, but `NarrativeController.Pairing.cs` never gives it to a thinking mind,
`ActionPathPlanner` never takes it as a step on the way to something else, and `WillTarget.Wants` does
not let a group ("any conversation") have it: the target must name that very verb. Nothing about it
belongs to history, so any later act may be made hidden by the one override. `VerbAudit` and
`VerbProbe` name such a verb as unreached by a plain sweep. `cli/system/history_hidden_action.cli`
asserts the three: no thinker offers it, another matter's will does not, a related one's does.

**`ask_of_history` is the first** (`AskOfHistoryVerb`): one act for each opinion the person holds and
the asker does not, worded by its **event** alone. It opens an `AskOfHistoryTree` **built for that
mind** (`DialogueTriggerOutcome` carries the tree, not only its id; the registry's parameterless one
is a specimen for the audits). Four ways in, the public fact of the event, seven ways of asking for
the opinion; the winning line is the opinion itself (`HistoricalMinds.SaidOf`). Won, it teaches that
historical mind and the lesson of the manner of asking (`_mannerLessons`); lost, it costs a step of
affinity and may be tried again at once — except that a step down from Distant acquaintance is
Annoying, whose refusal closes every conversation, this one too.

**The minds** (`HistoryModusMentis`, `src/game/narrative/modimentis/`), all made at run time from an
id that names a subject by key, all outside the registry, all wills:

- `IconographyModusMentis` — the neutral image of a subject, one a subject whatever image taught it;
- `HistoricalModusMentis` — an event taken one way, one an event and stance, so two contradictory ones
  may be held at once. `HistoricalMinds` is the table of the 84 (21 `EventKind` by 4 stances): the
  name ("Pietà of {0}"), the belief, and the line a person says. **A new `EventKind` needs four rows**,
  a lens and a column in `KindOf`; `--art-audit` fails until it has them. Functions, organs, temper
  and voice go by the stance: praise and scorn speak, blame and grief observe.

Both want the same two things: to ask somebody of a **related** event (`HistoryGraph.AreRelated`: the
same event, or one sharing a person, house, faith, place or war; realms and the empire do not count,
being on every page), and to examine art of a related subject not known yet. The twelve art lores are
wills too, to contemplate another piece of their medium. Since a registry audit never sees a run-time
mind, `--art-audit` holds them to the registry's rules (`ModusMentisRuleValidator.ViolationsOf`) and
the persona lint. `--npc-opinion history-related` and `--grant-mm history-here` stage a pair
(`HistoryStaging`). What a person holds is `NpcHistory`, in `src/game/history/CLAUDE.md`.

**An event is said, not read out** (`Telling`, `src/game/history/Telling.cs`): what everybody knows of
it, the opinion's line and the personas of the minds of history take the event from there, in the past
tense and with no date, never from `HistoricEvent.Describe()`, which is the chronicle's entry.

**The names of history go to the model as stand-ins** (`HistoricNameFaking`), as the names of the
scene's people do: given "Aebbaeg" it wrote "Aebbeag". `NameFaking.Fake` and `Real` do both, so every
text through `PersonaRewriter` is covered; the personas are faked where their slot is made
(`ModusMentisSlotManager`). Only the coined word is replaced ("the Principality of Zhoa" is sent as
"the Principality of Elmwick"): a word the world's language gave (`WorldLanguage.Coined`), or one of the
empire's names that is no English word (`PlainWords`; the -isms are left as they are, since a faith
called like a town reads as one). A stand-in is drawn when first needed and **kept for the run**, not
the scene, because a persona stays in the model's slot across visits. **A new pool name must be one the
game can never write itself**, or it would be turned into a name of history: `--forbidden-words-audit`
checks them against the game's name data, `--art-audit` that a text comes back as it went. A slot is
found by the mind's id **and its persona**: a historical mind's id is a place in the world's event list,
which is another event in the next run's world.

### The economy of a visit: noetic points and what has been proposed

**One thought, one noetic point.** A member's budget is **noetic points**, and every click that has
a mind write something costs one: a look, a thought, a means asked to carry an act out, an implement
reached for, a speech to a companion — refused or not — **and the roll**: a click on a waiting
act sets its means to work, and it costs a point like every other, spent on the click before the
rules can refuse it. It was free once, and an act could be left waiting with the pool empty;
now every click that is not a walk, a fold or a switch costs the same. Each member has their own
pool (`MemberMind.Noetic`).

- **The pool is `encephalon / 2 + 4`** (`NoeticPointsStat`, integer division; `WorstValue` 4, which
  is also what a disabled encephalon reads): 6 for an encephalon of 5, 15 at the human maximum of
  23, never under 4. **Four is one whole chain** — a look, a thought, a means, the roll — so every
  body can act at least once in a place. The `+ 4` went up by one when the roll began to cost its
  point. A verb that cannot be done bare-handed needs a fifth for the implement, and a body at the
  floor cannot reach one in a single pool.
- **Every observation costs a point; nothing is looked at for free**, the scene box and the one
  look at what has just come into the place apart ("What comes in is looked at once").
- **A refusal costs what the asking cost.** The point is spent on the click (`SpendPoint`), before
  the mind answers.
- **A successful act refills it, per act.** `CommitOutcomeResult` calls `MemberMind.Refill` for the
  member who acted. The pool also comes back full on the way back from a fight, a conversation or a
  menu, for every member standing where it happened (`ResumeNarration`).
- **A failed act does not.** It is also what makes **losing focus** a real cost — see "What a
  failure costs" below.
- **The two opening phases cost nothing** (`SpendPoint` and `HasPoint` read `InOpeningPhase`).
- **A member with no point cannot roll either.** An act left waiting waits for the pool to come
  back full (a return from a fight, a conversation or a menu). `CanStillAct` is a point left; it
  is what the tokens and `MembersWithPoints` read, and `OutOfPoints` is the played member's pool
  at zero.

**The chain, as it stands on the tree.** Each step is a symbol beside the node it extends; unclicked
symbols of one node line up on its row, and only a clicked one takes a row of its own.

| click | symbol | costs | leaves |
|---|---|---|---|
| look | the element's, in the tray, on a line or under its container | 1 | an `Element` node, or a `Refusal` and a spent symbol |
| think | `?`, one for each mind with something to think of (`StubSymbol(element, Think, mind)`) | 1 | a `Thought` whose `About` is the act, with its three means beside it |
| means | `⟐` (`MeansSymbol(thought, mind)`, `Config.Symbols.MapMeans`) | 1 | an `Act` node at its difficulty (eager −1, reluctant +1), or a `Refusal` — for an act that cannot be done bare-handed always a `Refusal` holding the act |
| implement | one symbol for each of the three best carried (`ToolSymbol(act, item)`), beside a waiting act or growing from the refusal of an act that needs one | 1 | a thought and a combined act under the act, or a `Refusal`; under such a refusal the combined act alone, or a `Refusal` |
| roll | the act itself | 1 | `Success` or `Failure` (or a `Refusal` under it, when a rule of the moment refuses) |

**One `?` a mind, not one an act.** `OffersOf(element)` is every act the element affords that some
thinking mind would think of, each with its best mind; `StubsOf` shows one `?` for each distinct
mind, and a click takes that mind's best offer (`PickOffer`). The others stay for the next thought.
An act no mind would think of is not shown, and neither is one already on the tree.
**A `?` is one thought, and the row of them shrinks as they are spent** (`ThinkersOf`). Every
thought takes its act off the list and the rest are paired again, which handed the mind that had
just thought the next act and a mind never shown a `?` the act another gave up — the row stayed as
long, or grew. Now a mind with a thought still open on the element has no `?` there until that
thought is done with (its act carried out, or lapsed); a mind never shown one takes one only for an
act the element did not afford before (somebody won over now offers more); and a mind that thought
and had no means for it is spent on the element for the visit.

**Nothing is proposed twice.** `ActionProposalLedger` (one a member, `MemberMind.Proposals`) holds
what has been thought of, keyed by **verb + target + variant** and not by instance, since
`RefreshSceneVerbs` re-expands every verb list on every reconcile. An act is `Propose`d when its
thought is written and `Withdraw`n when the thought is closed (`CloseThought`): carried out, lapsed,
or its person dead — so a failed `get_up` may be thought of again. **An act every
one of its three means refused stays proposed**: it is dead for the visit, and is not thought of
again to be refused again.

**Nor is what has succeeded.** `OffersOf` leaves out every act with a success on the element's own
tree (`ThoughtNode.IsAccomplished`, read off the tree, so it is per member and goes with the visit).
A thought closed used to free its act whatever came of it, and a mind's favourite came back for ever:
a blacksmith who hired was asked to grow closer, again and again, and never for work, which ranked
second. What is worth repeating is a routine, `fish`, `mine`, `dig` and `cut_wood` included, whose target
is the place and not the thing taken. Three limits: **a conversation lost is not a success** (the act that opens one only meets
somebody and always reads SUCCESS; the `Dialogue` node under it decides); **what must recur does**
(`Recurs`: the transit verbs and the waits, `attack`, `reconcile`, `wake_up`); and **nothing counts as
done while confronted**, or a second confrontation would find no answer. A script's goal pin goes
past this, as it goes past the fit. `cli/system/success_not_thought_again.cli`,
`failed_talk_thought_again.cli`.

**A thought closes when its act is done with.** An `Act` is `Waiting` (the one state a click
rolls), `Done`, `Refused` (a coded rule of the moment refused it on the roll — a witness walked in)
or `Lapsed` (the world no longer allows it). `ReconcileTrees` closes an open thought whose act is no
longer afforded, and its means go with it.

**The coded rules are asked twice, and the second is the one that binds.** When the means are
ranked, `MeansVerdict` asks the rules of choice and probes the rules of action
(`ActionRulesChecker.Probe`), so a means a witness would stop is ranked last and refuses when asked.
On the roll `ActionRulesChecker.Check` runs again against the world as it then is. A missing
implement is not probed: it is answered when the means is asked (below).

**Doubt, the retry within a thinking and Reconsider are gone.** A thinking is one thought about one
act; second thoughts are the next `?`, and another means is the next `⟐`. `DoubtLevel`, rule R23,
the YES/NO preview box, `ThinkingChain`, `ActState.Superseded` and the `↺` symbol went with them.

**A member who spends the pool without succeeding can only leave, and the screen says so.** At
zero, looking, thinking, speaking and rolling are all withheld (`OutOfPoints`, first in `IsEnabled`), which leaves the way out — a single glyph at the map's edge. Two things follow,
both in `SettleSpent` (every tick, and ahead of every CLI seam so a script sees it at once):

- **The view goes to a companion who still has a point**, one standing in the same area first
  (`MembersWithPoints`), the first time the played member is found with an empty pool and nothing
  holding the screen. **A member with none cannot be played** until their pool refills: their token
  is not lit and says "no noetic point left" (`IsEnabled`'s `TokenSymbol` case). Once per empty
  pool (`_spentSeen`): a member the game itself puts in front of the player with nothing left —
  stopped on the way out, or the one left standing when the played member died — stays there, or a
  LEAVE stopped by a confronted companion would bounce the view straight back off them.
- **When nobody has a point, a box stands over the map** (`SpentBoxUp`,
  `NarrativeUI.RenderSpentBox`): why nothing answers and a LEAVE button — RUNAWAY while somebody
  confronts the member, naming them. In the one case above where a member with nothing left is
  played while a companion still has a point, it carries a PLAY button for each such companion. It
  is modal: the map under it takes no click and no hover, and `click area` is refused with it. Its
  buttons do exactly what the glyph and the tokens do (`OnExitClicked`, `Switch`), so `click exit`
  and `click member` drive it, and a recording is given the button's cell (`CliExitCell`,
  `CliSymbolCell`). `inspect where` reports `out_of_points=yes`. **It is one short line in the
  played member's voice** — "I am out of ideas here: no noetic point left. Time to leave." — under
  a title that names the mechanic. It is a notice of the screen's, and a longer one read as one
  more inner thought written by a mind. Its wording avoids "success" and "failure", which scripts assert
  on the screen.

It is why the way out must stay ungated by anything except whoever confronts the member, who turns
it into RUNAWAY rather than closing it. `cli/system/out_of_points.cli`,
`out_of_points_confronted.cli` and `out_of_points_party.cli`.

### Difficulty 0: the act that is not rolled

An action's difficulty is `Verb.ActionDifficulty`: `DifficultyFor(target)` plus the willingness
modifier (eager −1, willing 0, reluctant +1), clamped to **0–10**. It used to be clamped to 1–10, and 0
existed only for the childhood reminescence. **Difficulty 0 now means what it means there: no dice, no
humor layer, success.** `ActAsync` checks it after the coded rules and the evaluation
and goes straight to the success path (`OnDiceRollContinue` with `_pendingSucceeded = true`), so the
wait question, the outcome preview and the lessons are the ordinary ones. `strategy
fail-dice` cannot fail it — there is no roll to force. An act's node on its tree is drawn as its
difficulty glyph, so such an act shows `○` (`Config.Symbols.AutomaticDifficultyGlyph`); an act not
yet evaluated is `NotEvaluated` (−1), no longer 0.

Two ways in:

- **Base 0** — acts with nothing in them to go wrong: `open_door` (unlocked), `go_up_stairs`,
  `go_down_stairs`, `sit_and_wait`, and the plain conversation openers whose stakes are the tree's
  (`meet_stranger`, `strengthen_relationship`, `propose_to_buy`, `propose_to_sell`, `request_job`,
  `introduce_me`, `ask_to_use_workshop`). Their failure tables stay: a reluctant means raises them to 1.
- **An eager means on a base-1 act** — `move`, `grab`, `gather`, the senses, the other social
  openers. A will is eager for its own act only where the fit says so.

Kept at 1 on purpose: `move` (getting lost is what failing to walk means, and `follow_path` is priced
one above it), the senses (a failure is "looked and saw nothing", designed), `grab`/`gather` (they
yield resources and are intrusive conduct), `wake_up`, `crush`, `reconcile` (approaching an enemy),
the `SocialDialogueVerb` family (asking, begging, provoking, bribing — the approach is the delicate
part), and `explain_myself` (failing it is a slip in front of the confronter, which opens the
ordinary tree).

**A crime is never 0.** `ActionDifficulty` floors an illegal act (`Verb.IsIllegal`, trespass
included) at 1: the whole crime chain — the Audio witness drawn in, the confronter, found waiting via
`TimeWastedOutcome` — hangs off a failed roll, and an act that cannot fail could never be heard. Do not
lift that floor for a verb without giving its crime another way to be caught.

`--willingness <eager|reluctant>` pins the playground's willingness answer (it is otherwise always
"willing"), which is how scripts reach both ends: the `fail.cli` of every base-0 verb runs reluctant,
`cli/system/difficulty_zero_eager.cli` takes `move` to 0, `difficulty_zero_no_roll.cli` shows a base-0
verb surviving `fail-dice`, and `difficulty_zero_crime_floor.cli` the trespass floor.

### What a failure costs

**No failed act is free.** `Verb.FailurePenalties(target)` is a table of `FailurePenalty` entries,
one drawn uniformly on failure (`Verb.DrawFailurePenalty`), so a repeated entry is a weighted one.
It used to be `Wound?[]` padded with nulls, and most failures drew a null. Now every entry is one of
four costs, each an ordinary outcome so it shows a chip, lands in the narration and moves emotions:

| kind | outcome | what it does |
|---|---|---|
| a wound | `WoundInflictionOutcome` | as before; `Wound` converts implicitly, so a table reads `{ FailurePenalty.WasteTime, new CutWound() }` |
| `GetLost` | `LostWayOutcome` | the CONTINUE of the act's result box ends the visit (`Scene.PendingLostWay`, read in `CommitOutcomeResult` and held as the result's `Then`) |
| `WasteTime` | `TimeWastedOutcome` | the period moves on one, exactly as `TimeShiftOutcome` — a type of its own so patience is not settled by a fumbled hour |
| `LoseFocus` | `FocusLostOutcome` | one noetic point more (`Scene.PendingFocusLoss`); kept, since a failure does not refill the pool |

The default table is `LoseFocusOnly`, so a verb with nothing more fitting — the senses, speech,
waiting — still costs something. `NoPenalty` (empty) is for `get_up` and `remember` only: their
phase has no exit and no hour, and the one verb is the only way onward. `--crime-audit` fails naming
any other verb with an empty table.

**An entry that cannot take hold is set aside and the draw made again from the rest**
(`FailurePenalty.Realise` returns null), so the others keep their weights:

- **the way lost when somebody saw or heard it.** The social ladder is resolved *first* in
  `ResolveFailureConsequences`, and any rung — fight, caught red-handed, drawn in — outranks getting
  lost: the man who caught you does not let you wander off, and the one who heard you comes to a room
  you are still in. `--crime-audit` draws `move` 200 times in front of a witness and fails on a
  single lost way;
- **the way lost outside exploration** (`FailureSituation.CanLoseTheWay`);
- **the hour wasted when the failure was seen** (`FailureSituation.Caught`: a fight or caught
  red-handed, not merely heard). The quarrel starts on the result's CONTINUE, so the period passing
  would put the time box up ahead of a fight or a dialogue that is about to take the screen;
- **focus lost at zero points**;
- **a wound the body cannot have.** A `WildcardWound` is translated to the acting anatomy's own graze
  of the same `DamageType` — a wolf scraped on scree gets a `BeastScrapeWound` — because a graze
  belongs to no organ. A named wound is never translated, as before.

`FailureSituation` carries what the executor cannot see — the noetic pool, the PoV, the phase — and
the controller builds it before the roll (`evalResult.Situation`).

**`ScrapeWound` and `StrainWound` are mishaps** (`MishapWound`, `FromBlows => false`): Low wildcards
that a failed act inflicts and a blow never does — `FightResolver.BuildAnatomyWoundPool` leaves them
out. A stumble on dangerous ground still may, since that is a mishap too. Ids `G` and `H` in both
catalogues.

`--penalty-only <wound|get_lost|waste_time|lose_focus>` narrows the table to one kind; a table with
none of it is a `DebugFlagAudit` miss. `cli/outcome/lost_way/`, `time_wasted/` and `focus_lost/` are
the three outcome tests.

### Tools: the three categories, and the four gates

`Verb.ToolUse` is `Excluded` / `Optional` / `Required`, and the test that assigns it is **mechanical,
not aesthetic**: a combined item joins the die chain as its leaf, so the question is "can holding a
thing change how well this goes?". Speech, the senses, thought, waiting and walking on the flat all
answer no structurally — 31 verbs are `Excluded`, 14 `Optional`, 8 `Required`.

**`Required` implies `Handcraft`.** `Verb.EffectiveCapabilities` ORs it in, and `IsPossible` and the
audit's anatomy table both read *that* rather than `RequiredCapabilities`. Without it a beast is
offered `slay`, refused by `RequiredToolRule`, and charged a noetic point for a refusal it could
never have avoided — a withholding dressed as a refusal, which is the whole `ChoiceRulesChecker` /
`ActionRulesChecker` distinction. Read the declared half anywhere and the beast comes out able to
slay; that was the bug the audit fix caught.

**Three implements stand beside a waiting act, and each costs a point to reach for** (`ToolsOf`):
of the things carried, the three best fitted to the act — one made for the work first, then by
`ToolFit.Score` — less those already tried. A thing plainly not for this (made for other work, no
weapon where a weapon is wanted, too heavy) is not offered; one that would serve better-trained
hands is offered and refuses. When nothing carried fits an act that cannot be done bare-handed, the
best there is stands there all the same, so the refusal says what is missing.

**An act that cannot be done bare-handed is refused by the means that takes it on, and waits in
that refusal** (`NeedToolAsync`, from `MeansAsync`). A willing means of a `ToolUsage.Required` verb
writes no act: it voices `RequiredToolRule`'s refusal (`NeutralNarration.ToolRequired`, naming the
tool the work takes), and that ⊘ holds the act (`ThoughtNode.Action` on a `Refusal`,
`IsAwaitingTool`), at the difficulty the willingness gave it. The implements carried grow from the
refusal as they stand beside a waiting act (`ToolsOf`, `OffersTools`, the overlay's `Hanging`), and
a click on one has the **same means** answer in one text: the act reworded with the thing, as an
`Act` under the refusal — whose block is the acting mind's link in the chain, as the reasoning is
for an optional implement, so the dice are the same — or a new `Refusal` saying why the thing will
not serve. No bare-handed act is ever offered, so none is greyed. The refusal stops offering when
its thought closes (`CloseThought`: the act carried out, or lapsed), and lapses with the element
like a waiting act (`ReconcileTrees`). It used to be a waiting act drawn greyed (`NeedsTool`) with
the implements beside it, which read as an act offered and then withheld. An act that still reaches
the roll bare-handed (none should) is refused there the same way, the act `Refused` and the refusal
holding it. `inspect trees` prints `refusal mind= needs_tool=yes state=awaiting|done|lapsed verb=
tools=<n>`; `cli/system/tool_required_refusal.cli`.

**A combined act hangs under the act it was combined with** (`CombineItemAsync`, for an implement a
verb takes but does not need): the acting mind's
reasoning as a thought node, and under it a new act node whose chain ends on the implement. The
plain act stays waiting beside it — combining does not roll, and the player may still do it
bare-handed. A refused combination hangs a refusal there instead, and that implement is not offered
for that act again (`ThoughtNode.ToolsTried`).

`ToolCombinationRules.Resolve` is the coded ladder, and **the order is load-bearing**:

| gate | when | verdict |
|---|---|---|
| `NoProficiency` | hands band is None | refused |
| `MadeForIt` | `Verb.UsesFightingMedium` and the item is an `IWeaponItem` | serves |
| `NotAWeapon` | `Verb.UsesFightingMedium` and it is not | not offered |
| `MadeForIt` | item is the verb's reference tool, **or** names it in `Item.MadeForVerbIds` | serves |
| `NotItsPurpose` | item declares `MadeForVerbIds` and this verb is not among them | not offered |
| `ExcludedVerb` | `ToolUse == Excluded` and the item is not made for it | not offered |
| `TooHeavy` | no hand can wield it | not offered |
| the fit | everything else | `ToolFit.Degree`, against the hand's band |

Proficiency first because a body that can use nothing can also not use the thing it was handed — and
**that one line is the whole of the rule that hands with no craft in them may use no implement at
all, for any verb**: `ToolUsageProficiencyStat` reads `DerivedStat.GetValue`, which returns the worst
value both for a score of 0 and for an organ disabled by a High-handicap wound, and the worst value
is `None`.

A verb struck with a **fighting medium** next, because for `attack` the question is not what the
implement was made for but whether it is a weapon — and the set of things one fights with is closed.

The item's own purpose next, and it settles the matter **both ways** before the verb's category is
consulted at all — `MadeForIt` and `NotItsPurpose` are one declaration read in its two directions.

**The fit gives a degree, and the hand's band decides whether that degree is within reach.**
`ToolFit.Score` matches what the verb needs done (`VerbProfiles`: cut, pry, strike, reach, hold…)
against what the item can do (`ItemAffordances`), and `ToolFit.DegreeOf` reads the score as `Apt`,
`Proper`, `Makeshift` or `Useless`. `ToolCombinationRules.RequiredFor(degree)` is the band that
clears it — Low for Apt, Medium for Proper, High for Makeshift, never for Useless — against
`ToolUsageProficiencyStat` (0 → None, 1–2 → Low, 3–4 → Medium, 5–6 → High). The item lends its whole
`UsageLevel`: the band decides whether the combination happens, never how many dice it is worth.

**Five refusals, five neutral sentences** (`ToolFailureKind`). Told only "it did not work", the
acting modus mentis rewrites it as whichever near-miss flatters the character — so the wording
distinguishes the wrong implement, the act that admits none, the implement made for other work, the
hand with no craft in it, and the sound idea beyond an unpractised hand.

Under `--playground` without `--fit`, a `WrongTool` or `BeyondSkill` verdict is taken as accepted,
like every other step; the coded gates still refuse.

**`Item.MadeForVerbIds` forbids as much as it permits, and that is the point.** A declaration means
"accepted for these acts without argument, refused for every other, also without argument" — a glass
ground to magnify cannot break ore out of a seam, and scoring whether it might would only
restate what the declaration already said. So it is for **single-purpose** implements only:
`Rope` deliberately declares nothing, because naming the four climbs would forbid the dozen other
things a rope does. When in doubt, leave it empty and let the fit score it.

A verb's `ReferenceToolIds` is the *other* side of the same idea and carries **no** exclusivity — a
knife is what `cut` is done with and is still an ordinary candidate for everything else. Only the
item-side list bars.

It is deliberately **not rendered anywhere**: an implement announcing what it was good for would
turn the phase into a list to be read off. It is also the only road into an excluded verb, which is
why `GetCombinableItems` admits **any** item declaring one regardless of category — reading lenses
are a garment, and are the case the mechanism exists for. `--item-audit` resolves every id, prints
how many verbs each declaration bars, and flags a pairing already implied by `ReferenceToolIds`
(redundant on the accepting side, and *not* harmless on the other).

**A combined implement is never consumed.** Only tools, weapons and special-use items are
combinable and none of those is spent by being used. If a consumable ever becomes combinable this
comes back as a **property of the item**.

The same rule carries into routines: a Gather routine records the implement it was learned with
(`GatherRoutine.ToolItemId`) and **requires without spending** it — "work the seam for ore" without
a pick is not a routine that can be walked, whether or not the first pick survived.

### Routines are entry points, played from the map

A routine is **an area, an hour and the menu that opens there** — Buy / Sell (the trade menu), Work
(the work menu), Gather (the gathering phase, `GameMode.Gathering`, which nothing else opens), Craft
(the crafting menu at a station). One subclass of `Routine` per kind, in
`src/game/narrative/routines/`. It replaced a recorded chain of verbs replayed headlessly, which
made every verb and every outcome answer how it bore on a recording (35 verb files of hooks and a
`RoutineChainEffect` on every report). Now:

- **It is played from the narration's map, not from the world map.** Each routine of the place is a
  letter on the card of its area (`RoutineSymbol`, `MapTreeOverlay.PaintRoutines`: black on the
  ground, at the right of the card's foot row, the letter of its kind, `RoutineCategories.Icon`), on
  every card and not only the one the member stands at. A click plays it
  (`NarrativeController.Routines.cs`); it is free, as a walk by known ways and a known hour are. The
  ROUTINES button of the travel box, its routine box (`TravelRoutinesBox`) and the arrival that
  opened a routine's menu straight off the world map are gone with it.
- **Playing replays what the protagonist did to get there** (`PlayRoutine`, `AdvanceRoutine`): the
  protagonist is played, the tree goes back in (`HoldTree` while `_routinePlay` or `_pendingRoutine`
  stands), and then, each only when it is needed — a walk by known ways to the area its hour was
  waited for, the hours passing there (`PassTimeTo`, the time box over the place's picture), the
  walk on to its area — and its menu (`StartRoutineTransition` through `PendingPhaseTransition`;
  `LocationTravelGameController.OpenRoutineMenu`). A walk stopped by somebody or a wait cut short
  ends the routine where the party got to (`EndRoutine`). **The menu opens only once all of it has
  played**, and over the map, with no tree on it.
- **Where the hour was waited for** is `Routine.WaitAreaName`: the area the last change of hour in
  the visit happened in, when the routine was learned at that hour (`RoutineRecorder.OnHourTurned`,
  from `ApplyTimePeriod`), and nowhere when it was learned at the hour the visit opened at. Played at
  another hour, the wait is made there if a known way reaches it, else in the routine's own area.
- **Closing the menu goes back to the narration where it was played**: its area and its hour
  (`ReturnFromRoutineMenu`). A trade or a bench leaves the calendar where it was, and the narration
  resumes, trees and all. A work stint or a gathering stay moves it on — wounds close, the place
  regrows, its people move — so the place is built afresh (`EstablishNarrativeContext`) and the
  party stands at the routine's area and hour (`NarrativeController.StandAt`), the trees of the
  visit left behind with the days; old age is reckoned there first, as on the world map.
- **Learning asks one question**, `RoutineRecorder.IsRecordable` — is the area somewhere the player
  may stand (`PrivacyModel.IsTrespassing`)? The same test makes every act there a crime and lights
  the narration header's ◆ TRESPASSING ◆. Nothing about the steps that led there is recorded.
- **Playing asks one question per kind**, `Routine.Unavailability`, against the live scene, except a
  gathering routine's, against a scene built **without depletion** (`BuildCheckScene`, which counts
  the empty slots too), and the area must be reached by known ways from where the protagonist
  stands. Checked when drawn (`RoutineCheck`, kept until the scene changes: `ForgetRoutineChecks`
  in `ReconcileTrees`) and again as the menu is about to open. An icon that cannot be played is grey
  and its label says why; nobody of the party may be confronted.
- **The moments that teach one**: a successful gather/extraction verb (recorder, before the reports
  apply), a trade or hire agreed (`RecordAgreementRoutines`, called from both the played and the
  `--auto-dialogue` ending), a crafting menu opened at a station the member may use
  (`RecordCraftRoutine`; not when a routine opened it). **Walking teaches nothing**: the Go to
  routine went with the walks the map made free, a way once gone by being walked again for nothing
  by a click on its card. `SaveGame.CurrentVersion` moved to 12 with it.
- **There is no Meet routine.** It opened the narration with the first observation already on a
  person, which is not a thing a visit does any more: nothing is observed until a symbol is
  clicked, and a person once observed is remembered with the place and named on its map
  (`MentalMap.KnownElements`), which is the whole of what Meet bought.
- **Learned again, refreshed.** A routine whose `Signature` is already held is not added, but its
  name and (for a trade) what is dealt in are rewritten from the new one — how a routine an older
  build recorded wrong mends itself. The direction is the trade menu's: a Buy routine keeps
  `NpcEntity.BuyCatalog` (what the NPC *sells*; the recorder once had it inverted), a Sell routine
  the trader's `BuysMaterials` and own shelf (`TradeRoutine.Materials`, `OwnLine`), and its summary
  on the Chorography tab reads what of the party's pack the trader would take, at what share, at the
  moment it is read (`NpcBuying.OffersFor`).
- **A gathering stay rolls nothing.** Every slot gives its item each time it fills within the stay,
  so the yield is linear in the days (`GatherYield`). Regrowth is `ResourceRegen`: 9 days wild,
  36 cultivated — the same clock hand-picking reads.
- **A routine lives in its place's mental map, and goes with it.** See below.
- CLI: `click routine <kind|word>` / `point routine <kind|word>`; `inspect map` lists `map routine
  kind= area= time= wait= state=ready|"<why>"`, `map routine playing <kind>` while one plays and
  `map routine <kind> played in <area> at <Period>` (or `stopped in … : <why>`) after;
  `inspect routines` one `Routine.CliLine` each. `cli/system/routine_record_replay.cli` (a Buy
  waited for in the yard, played from the next dawn), `routine_gather.cli` (the stay and the
  rebuild), `crafting_routine.cli`, `routine_movement_only.cli`, `routine_skips_one_off.cli`,
  `routine_trespass.cli`.

### Mental maps: what is remembered of a place

**`MentalMap`** (`src/game/narrative/routines/MentalMap.cs`) is one location as the protagonist
remembers it: the three `AreaVisits` stores (visited areas, taken links, seen links), the things and
people an observation has taken in there (`KnownElements`, by `ElementMemory.KeyOf` — see "Narration
is played on the map"), the hours stood through in each area (`KnownHours`, which the hour glyphs on
the current card offer — see "The hours passing") and the routines learned there. They used to live on `LocationInstanceState`, which never forgets; moved here, they
are forgotten with the map. `Protagonist.MentalMaps` is the queue, oldest first, as many as
`MentalMapsStat` (anamnesis × 4, 0–20). Routines have no cap of their own.

- **A visit enters its map** (`Protagonist.EnterMentalMap`, from `BuildSceneForLocation(visit: true)`,
  which every way into a location comes through, a routine's rebuild included — the same map again,
  held or not): a remembered map moves to the
  newest; a new one forgets the oldest **unlocked** map to make room. With no room (every map locked,
  or anamnesis 0) the visit holds an *unheld* map, private to the protagonist and never saved, which
  `LeaveMentalMap` drops in `TearDownNarrativeSession` — the visit works as any other, and leaving
  forgets it.
- **Every build is handed the map by reference** (`MentalMap.AttachTo`, after `SceneFactory.Build`):
  the visit writes straight into the memory, a routine check and the menus read what is known, and a
  place forgotten builds with nothing known. Do not put the stores back on the location state.
- **`viewOnly` builds** (the Chorography tab) skip the debug spawn (it draws from `GameRng`), first-contact
  enmity and name faking (global — the menu may be open over a visit).
- **The Chorography tab** (`MentalMapsPanelRenderer`): the selected place's `LocationMap` across the
  whole top, to the right rule, with an icon per routine on its card (`LocationMap.MapIcon`,
  black letter on yellow, `RoutineCategories.Icon`); under it, places newest first on the right
  (☐/☑ the lock), the world porthole, and at the bottom `< n/N >` (steps the routines, centring the map on each; the first is selected by default and its icon blinks) over the selected routine's detail. The tab is Chorography, not Maps: every management tab opens with its first letter, so `ManagementMenuRenderer.CheckShortcuts` refuses two tabs sharing an initial. It
  shows routines and plays none: they are played from the narration's map.
- **The menu maps have no legend** (the narration's has its cartouche, above). What the pointer is over — a card, a line, an icon, the pad —
  is named by `LocationMap.LabelAt` and put up by `LocationMap.ShowLabel` in the
  mouse-following popup (`PopupTerminalHUD`, lifted 1.5 cells off the pointer so it does not hide
  what it names): black on yellow when a click acts on it, black on grey when it only tells. The popup
  is shared — the Chorography tab clears only a label it put up (`HideLabel`), the narration only while no
  modal popup is open (`NarrativeController.UpdateMapLabel`), the world view redraws it every frame.
  **Whoever takes the panel from the narration must have its label taken down**: a conversation, a
  fight or a menu draws no map, the narration's `Update` no longer runs, and the last label ("an
  unknown way") followed the pointer through the whole conversation. `LocationTravelGameController.Update`
  calls `NarrativeController.HideMapLabel` whenever the mode is not one of the three narration modes.
- **The narration's map is darkened, not greyed.** `TerminalPanelUI.DimContent` recolours every cell
  to one grey on black, which is right for a page of text and flattens a map — drawn in grounds as
  much as in glyphs — to black with a few grey letters left. `NarrativeUI` overrides `DimFrom` to
  `TerminalHUD.ShadeRect`, which multiplies text and ground alike and keeps the hue. Unlike the
  grey-out it is not idempotent, so it is applied once a frame (`_shaded`, reset by `Clear`).
- **A press kept on the pan pad keeps the map moving** (`LocationMap.Hold`, called every tick with
  the button's state): the click makes the pad's step, and after a moment each tick makes an arrow
  key's. Both maps call it: the narration from its tick, the Chorography tab from the management
  menu's, which draws again when the view moved.
- CLI: `inspect mental-maps`, `travel new` (a bordering vertex not remembered), `manage Chorography <kind>`,
  `manage Chorography lock newest|oldest`, `point card <area>` and `inspect pointer-label`. `cli/system/mental_map_forget.cli` (anamnesis 0),
  `mental_map_queue.cli` (eviction passes over the locked map).

**`LocationMap` is one class drawn in two ways.** The Chorography tab draws it bare, with routine
icons; the narration draws it with `Narration = true`, which leaves each card's
third row and the rows under it (`TreeRoom`) to an `IMapOverlay`. It was `DebugLocationMap`, a
developer view toggled with Tab over the narration text; it is now the narration's whole screen, and
the toggle, the ↹ header button and the map's own RETURN footer are gone.

### Emotions: what an outcome does to the person who caused it

An action resolves, its consequences are applied — and then **one disposition the acting body holds
answers them**, renders 1d6 humors into the spleen, and says so in its own voice. That is the whole
system. The three nouns it adds are `ModusMentisFunction.Emotion`, `EmotionTrigger` and
`EmotionOutcome`; everything else is existing machinery reused.

**The match is on the outcome's TYPE, never on its payload**, and that discipline is the design
rather than a shortcut. Asking "was the item *fine*?" or "was the target *weaker than me*?" puts an
open-ended question in front of every consequence in the game, and the answer has to come from an
LLM — one more request per action, for a decision the player never sees. A type is a fact the
compiler already knows, so the whole resolver is type matching and two draws, with no request made.
The cost is real and worth naming: an `ItemAcquisitionOutcome` cannot tell gluttony the item was
bread, so **gluttony is not an emotion modus mentis**. That is the correct answer, not a limitation
to route around.

`EmotionTrigger.WhenSeverity` is the one concession and it reads no payload either —
`Outcome.Severity` is on the base class. It exists for `AffinityIncrementOutcome`, which is one type
carrying two opposite pieces of news (its severity is set from the delta's sign in its own
constructor), so a type-only match would make pride feel affronted by being liked.

Four rules the rest of it assumes:

- **Every modus mentis the body holds is asked, not the one that acted.** Avarice rejoices at coin
  whether or not avarice was the modus mentis that earned it. Keyed to the acting one, the emotion
  would fire in the rare case and stay silent in the common one, which is backwards — so
  `EmotionResolver.Resolve` takes a `PartyMember`, not the action's chain.
- **Exactly one emotion per action**, sampled uniformly from the matches. A wolf slain in a private
  room after a forced door matches five dispositions at once, and five texts plus five chips for one
  press would bury the action that caused them. Uniformly rather than by level, because a level is
  how well a thing is *done* and nobody feels their strongest feeling most often.
- **The narration is a second request in a different slot**, and that is the point of the text: the
  outcome was written by the ACTION modus mentis and this is written by the EMOTION one. A longer
  first request would be one persona speaking twice.
- **The feeling is named, not implied.** `BodyHumor.FeelsLike` carries one plain first-person
  sentence per mind state, and `NeutralNarration.Emotion` joins it to the outcomes' own verbatims.
  Without it the persona is handed the word "Laetitia" and invents whichever emotion flatters its
  disposition — so the humor that reached the queue and the feeling the player read would disagree.
  `NarrationKind.Emotion`'s instruction insists the stated feeling *survives* the rewrite for the
  same reason.
- **The occasion must be in the neutral line, and nothing else may be.** The emotion is written on a
  cleared slot history, restored afterwards (`NarrateEmotionAsync`): the slot is the modus mentis's
  own and also writes its dialogue replies, so a coda after a trade read as the next turn of the
  talk and addressed the trader. For the same reason every conversation outcome carries a verbatim
  ("was granted a chance to trade"); they were all empty, and a dialogue emotion had no occasion.

**`EmotionOutcome` is an `Outcome`, and the word in this codebase has never meant "something a verb
did"** — `StateCaptureOutcome` and `GetUpTransitionOutcome` are pure bookkeeping and are Outcomes
too. What the base class means is "a thing that applies its own change and can show a chip", which is
exactly this. Being one buys three things that would otherwise each need building: the chip renderer
(the result box, and the reading box under a hovered node) already draws a block's `OutcomeReports`
and already colours by `Severity` (taken here from the humor's
`VitalHeat` sign, so a humor added later is coloured right without anyone saying so), `ApplyTo` is
already the one door every state change goes through, and `expect-outcome emotion` worked the day it
was written.

**Own text, own CONTINUE, for free.** The coda is one more `LlmPreviewSession` part after the
outcome's, and the preview box already gates one part per press — nothing schedules it. Committed,
it is an `Emotion` node (`♥`) hanging from the outcome it answers, read again under the pointer. It is
generated ahead while the player reads the outcome, and it is **silent by default**: most actions
move nothing a disposition answers, `Resolve` returns null, no part is begun and no request is made.
Both wirings swallow their own exception, and that is the one narration path in the controller that
does not call `ReportPhaseFailure`: a garnish on an already-resolved action must not become a third
way for a visit to end.

**Two paths, because five outcome types live in only one of them.** `NarrativeController` resolves
from the reports gathered before the dice; `DialogueTreeController` resolves from the tree's outcome
set plus its lessons. Alms, an introduction granted, an enmity cleared, a trade or job opened, and a
conversation that came to nothing are reachable **only** through a tree, so wiring narration alone
would leave pride unable to feel a refused alm. Note what that cost: the dialogue controller now
builds its outcome set, its lessons and its no-consequence fallback **before** the commit closure
rather than inside it — a tree hands out a *fresh* outcome set on every access, so reading it twice
would resolve the emotion against instances the commit never applies.

**R15** is in `ModusMentisRuleValidator`, fatal like the rest. (R14, which forbade Action beside
Emotion, is gone with R1: any two functions may stand together.) R15 makes the function and the trigger list imply each other (as R9 does for Fighting and a skill
reference) and rejects a trigger on a humor with no `FeelsLike` — which would narrate an empty
clause.

**A technique and a feeling are still two minds where the persona names one of them.** Rage,
blood_lust, sneak_art, clenched_grit and endurance name a *technique* ("the going on after the
reasonable moment to stop"), so the feeling has a twin rather than a trigger on them: `exultation`
beside ferocity, `obduracy` beside resolve, `sangfroid` beside cold_blood, `temerity` beside
recklessness, `ruination` beside brute_force, `impatience` against patience. A persona that is both
may now bear both.

**`--mm-audit` prints the coverage table**, and the failure it exists to catch is an absence. An
outcome type no trigger names is fine when nothing feels about it and a fault when a player sees it:
`meet_stranger` — the introduction, which gates every other conversation and is therefore the most
played tree in the game — resolves to a single `AffinityTransitionOutcome`, and nothing named that
type. The most common conversation in the game could stir nobody, the wiring was correct, every test
passed, and the only symptom was silence. That one was found by hand and would not have been found
twice.

**`AffinityTransitionOutcome` is also the clearest illustration of the type-only rule biting.** It
*sets* a level rather than stepping one, and at construction it does not know the level it replaces —
so no severity can be derived and only a **direction-agnostic** disposition may answer it. That is
why gregariousness and misanthropy carry it and pride does not.

| | |
|---|---|
| `inspect humors` | all four queues by composition, newest first. The only assertable proof an emotion landed — the chip says what the player was told, the queue is what moved |
| `--grant-mm <id>` | the starting kit is random, so whether a body *holds* a disposition is otherwise a coin flip. Every emotion test grants one |
| `cli/outcome/emotion/success.cli` | the narration half — pickpocket, avarice, Voluptas into the spleen |
| `cli/system/emotion_dialogue.cli` | the conversation half, on `meet_stranger` for the reason above |

### Corpses

A kill spawns a `CorpsePointOfInterest` in the area it happened in, through
`Scene.AddPointOfInterestToArea` — the one door both routes come through, the `slay`/`attack` verb
applying `NpcSlaynOutcome` and a won fight spawning one body per dead enemy. A human additionally
leaves a plain belongings PoI holding what they carried. Tiny creatures leave nothing.

**A corpse is an ordinary area PoI, not a place you enter.** Its `Items` are the harvestable parts,
and `SyntheticObservationObject` folds a PoI's items into its own sub-outcomes — so one thought
about the body may propose "cut the pelt" or "cut the liver", and each part is also a content of the
body to be looked at on its own. Identical parts
collapse to one goal (`PersonaChoiceSelector` de-dupes by label): a pig with three `Meat` offers one
"cut the meat", and each cut removes one instance while the goal remains.

**A body yields four to eight parts; a tiny creature's `catch` yields two or three.** Below four a
carcass is one cut and a shrug, which does not pay for the kill, the knife and a noetic point per
attempt; above eight the goals run past what a pool of points can reach and past what the pack can hold, so
the surplus reads as litter. Duplicates count toward the eight and not toward the goals. **A human is
butchered like anything else** — meat, offal, bone, skull, hair — and their belongings are the
separate PoI beside the body, because that is grabbed and this is cut.

**Anybody may think of cutting, and every body rewards three senses.** `cut` is plainness 1 in
`VerbProfiles`, ordinary work like `gather`: at 0 two thinking minds in the game thought of cutting
meat and none of cutting a hide, so a kill usually offered nothing. And `CorpsePointOfInterest` sets
its own `Senses` (examine, contemplate, smell; a body makes no sound), in the constructor so that no
route to a corpse can leave it out. `cli/system/corpse_thought_and_senses.cli`, under `--fit`: without
it the playground offers every act, and no script can see either fault.

**The parts are one general vocabulary, and nothing in it names a species** (`BodyPartItem`, in
`src/game/narrative/items/corpse/BodyPartItems.cs`). A wolf, a cow and a man all give up `Meat` and
`Bone`. What makes a bear a bear is *which* parts and *how many* — a skull and two claws — never a
"Bear Meat" beside the `Meat` everything else gives. That middle case is what this replaced: there
was an `AnimalHide` and a `DeerHide` and a `GoatHide`, a `Feather` and a `ChickenFeather` and an
`EagleFeather`, so which item a carcass gave depended on which convention its archetype was written
under. Where a real distinction exists it is a **word**, not a prefix: `Hide`/`Pelt`/`Skin` are three
grades of one material, and so are `Fang`/`Tooth`, `Horn`/`Antler`, `Feather`/`Plume`. When adding an
animal, compose from what is there; add a part only when it is a thing no existing word covers.

The verb split needs no per-item reasoning: everything in a `CorpsePointOfInterest` is flesh, so
`cut` takes it and `grab`/`steal` refuse it (`ItemPickup.FindHoldingPoI` filters the type, and
`StealVerb` repeats the filter); everything in the belongings PoI beside it is cloth and steel, so
the pickup verbs take it and `cut` — which requires a `CorpsePointOfInterest` — does not.

Two rules the rest of it depends on:

- **A spawned PoI is not yet observable.** The narration graph is built once, from the areas as the
  factory left them, so anything the game spawns during play has no observation object — and an
  object with no observation object cannot be looked at or acted on, however correct it is in
  `area.PointsOfInterest`. `NarrativeController.SyncSpawnedObservations` reconciles the two on
  every reconcile and before every thinking request (it runs from `RefreshSceneVerbs`). That sync is
  why a corpse is reachable at all; without it the body existed and the player was never told.
- **A body is looked at for nothing.** `PendingCorpseObservations` collects what fell and
  `NoticeCorpses` (from `ReconcileTrees`) drains it into the things that have come in: once the
  screen is free, the member played who stands where it fell has it looked at by the mind on its
  symbol, for no point, with "It lies where it has only just fallen" — see "What comes in is looked
  at once". The mind that looked is counted in a roll made on it, as after any look. A member
  standing elsewhere finds it like anything else, as one more `◆` on that card, and so does a
  member standing there who is not played. The list is drained whether or not anybody stood there.
  It used to become the root of a tree with no text — a `Note`, "…, where it fell" — for every
  member standing there, which spared the point but left the body with no account of it on the
  tree; before that, the corpse *opener*, a block imposed at the head of the next phase.

Two bodies in one room are two same-named PoIs, deliberately unmerged, and they are two elements:
one looked at for nothing and the other a symbol when both fell in front of the member, two symbols otherwise (a choice between them shows
the name once — `DeduplicateByName` — and one stands for it; the other is still there to be looked
at next). This is the one place `Scene` does *not* follow `SceneFactory`, which merges same-named
PoIs at build time.

Historical note: a corpse used to be an enterable `Spot` holding one PoI per body part, and that was
the only content the `Spot`/`PoV.InSpot` axis ever had — no factory built one. The axis is gone.
Nothing in `design/` ever planned other spot content; the `# spots` sections in the location design
docs use the word in its pre-`c3fef5a` sense, meaning what is now a `PointOfInterest`.

### Crime: what makes an act illegal, and what it costs

**Legality is contextual, and `Verb.IsIllegal(scene, pov, target, actor)` is the only place it is
decided.** Sealed, like `IsPossible` and for the same reason — the setting test (standing in a private
area makes *anything* trespass) applies to every verb at once, and three call sites could each forget
it. The verb's own half is `protected IsIllegalFor`. What that buys:

- **a protected floor** (`AreaTenure.Protected`, stamped by `SceneFactory.MarkProtected` on every public
  room, roofs excepted, of a section whose entry door is open by day and shut at night: workshops,
  shops, inns, longhouses, edifices) is not trespass, so `IsPrivate` stays false and everything that
  reads it treats the room as public. `Verb.Conduct` (`Passive` by default, `Intrusive` on grab,
  gather, steal, use, cut, the extraction verbs and break) is what it asks:
  `PrivacyModel.IsIntrusion(scene, pov)` — protected, a living speaking master (`CraftingAccess.MasterOf`),
  no leave — makes an intrusive verb a crime from `IsIllegal`. `PrivacyModel.IsFreeToTake` chooses
  between `grab`/`gather` and `steal`: never free in a private room, leave or no leave; free on a
  protected floor once authorized. `use` is offered without leave on a protected floor only, as a crime,
  and the planner skips it and any intrusive way of obtaining a tool (a will asks, then works; leave is
  supposed through `PoV.PlannedLeave`). Asking stays trade-only, so a floor without a station is bought
  from or stolen from. A will that wants to grab or gather must be able to do so somewhere without
  leave, and a will to buy must have a seller: `--mm-audit` fails on either, and a target wanting
  `steal` is exempt. `--crime-audit` "PROTECTED FLOOR", `cli/verb/use/no_leave`,
  `cli/system/protected_floor_will`;
- `attack` / `slay` against somebody who **already counts you an enemy** is not a crime — the quarrel
  was declared before the blow. `murder` (on a sleeper) stays unconditional: a sleeper has declared
  nothing;
- `attack` / `slay` against a **beast on wild ground** is hunting, not a crime
  (`PrivacyModel.IsHunting`). An area's `Tenure` is `Private`, `Public` or `Wild`; factories set the
  first two (`IsPrivate` is a view onto it), and `SceneFactory.MarkWilderness` stamps `Wild` on every
  public area of a factory whose `IsWilderness` is true (plain, forest, cave, coast, mountain, peak,
  every `ClimateSceneFactory`) — except `scene.Stores`, since a woodshed is somebody's stock. On public
  ground the same beast is somebody's (the farm's pig) and the blow stays a crime. People are never
  game: crimes against them do not read the tenure;
- `unlock_door`, `slip_into` and `break` ask `PrivacyModel.ReachesPrivateArea(scene, target)`, **not
  `pov.Where`**. A house door is listed in the street's PoIs *and* the room's, so reading the actor's
  own area would call a burglary from the street lawful. A public storehouse's lock is nobody's
  privacy.

`PrivacyModel` answers "does this object reach into somebody's private space?" — from a connector's
own two endpoints where it has them, else from whichever areas list the PoI.

**Two rule families, and the split matters.** `ActionRulesChecker` (`IActionRule`) judges an action
already chosen: it *rejects*, the player is told why in the modus mentis's voice, and it costs a
noetic point. `ChoiceRulesChecker` (`IGoalChoiceRule`, `IWillingnessRule`) narrows what is *offered*:
it *withholds*, silently, and nothing is spent because nothing was refused. Character belongs in the
choice rules ("that never occurred to me"); circumstance belongs in the action rules ("that man is
watching"). Both are ordered lists of tiny classes — a new rule is one file and one line.

Morality now has four distinct behaviours, two per side of the chain:

| | thinking MM | action MM |
|---|---|---|
| **High** | crimes are dropped from its goal list (`HighMoralityAvoidsCrimeRule`) — filtering everything away is a legitimate result and reads as ignore | refuses while the action is thought out, before any button (`HighMoralityRefusesCrimeRule`); `IllegalActionHighMoralityRule` remains as a backstop for paths that skip willingness |
| **Low** | if any goal on offer is a crime, **only** the crimes are offered (`LowMoralityPrefersCrimeRule`), and without the decline (`ThinkingExecutor.ChooseGoalAsync`) — it chooses among them, it does not let them go | cannot refuse — the decline option is withheld, leaving eager/willing/reluctant (`LowMoralityNeverRefusesCrimeRule`) |

Both sides are needed because the goal and the means are two separate LLM decisions: a scrupulous
skill can still be picked to carry out a goal some other modus mentis chose.

**A discreet action MM cannot refuse what only its discretion allows** (`DiscreetNeverRefusesCoverRule`,
the discreet twin of `LowMoralityNeverRefusesCrimeRule`): where `IllegalActionVisualWitnessRule`,
`UnderThreatImpossibleRule` or `ConfrontedImpossibleRule` would stop a non-discreet means
(`NeedsDiscretion` asks their conditions directly, with the protagonist's affinity key as the click
does), the decline is withheld and reluctance kept. An imposed refusal (High morality) is not lifted.
`--crime-audit` §4a. Note `MoralLevel` is read
**only** off these two — R13 makes a non-Medium value on anything else fatal.

**A Speaking modus mentis puts conversation first** (`SpeakingPriority`, `rules/choice/SpeakingRules.cs`),
at each stage it holds: observing, it never declines a person — asked about the people of an area, or
about one of them by name, it attends (`ObservationController.ChooseAsync`: no decline when the whole
pool is people; this too yields to `--refuse-focus` only where a decline is allowed, so not here);
thinking, only the `DialogueVerb` goals are offered when any is (`SpeakingMindPrefersDialogueRule`,
registered **after** `LowMoralityPrefersCrimeRule` so an unscrupulous speaker keeps its crimes); the
means of a dialogue goal are narrowed to speaking action MMs when any is held (`ThinkingExecutor`); and
a speaking action MM loses the decline on a dialogue goal, reluctance kept
(`SpeakingActionNeverRefusesDialogueRule`). All of it runs under `--playground` too, so a script that
pins a non-dialogue goal on a person, or a non-speaking means for a conversation, can find its pin gone.

**Getting caught is deterministic, and it is two separate questions.** Keeping them apart is what
makes discreteness mean something:

1. **May I act at all?** Asked by the coded rules against **raw** proximity. Somebody in the room
   blocks a non-discrete MM outright. A **discrete** MM may always attempt — that permission is the
   whole of what `ActsDiscretely` buys at close range (and `CanBeUsedUnderThreat` verbs are likewise
   never blocked).
2. **What does failing cost?** Asked against **effective** proximity — `ProximityModel`, where
   discreteness applies. It silences you *through a wall*, never *in the same room*: `Audio → None`,
   `Visual → Visual`.

Three rungs of one ladder, identical for witnesses and enemies except in what the top rung is:

| effective | witness | enemy |
|---|---|---|
| **Visual** | caught red-handed → the tree | they attack, on their initiative |
| **Audio** | **they come to look** — `NpcDrawnInOutcome` (chip and narration line) moves them into your area through `Scene.DrawNpcTo`, and they are looked at there for nothing once the screen is free | same |
| **None** | nothing | nothing |

**The Audio rung is an approach, not a verdict.** Nothing is confronted yet; what it costs is that
they are now standing in the room, which closes the free exit and makes the *next* slip a caught one.
That needs real state, because position is resolved from `NpcSchedules` and
`SceneNpcPlacement.PlaceForPeriod` re-derives every NPC observation object from it on **every**
reconcile — so somebody moved any other way is put straight back at the next one, exactly as a tamed
beast's stale observation object is. `Scene.DisplacedNpcs` is consulted inside `GetNpcsAt` and
`GetAreaOf` instead: one override in one lookup, and the placement, the verb gates, both selectors and
the way out follow without knowing it exists. A displaced NPC also reads as going nowhere all day,
so `stalk` correctly declines to follow them. One visit's business — what outlasts it is whatever the
confrontation turned into.

**A witness who came for you confronts you — the witness-side twin of an enemy in the room.**
`ConfrontationSelector.Confronter` is the one place it is decided: a non-enemy speaking NPC in your
area who is displaced (drawn in by a heard crime), or the Visual witness on private ground. A person
merely standing in a public square confronts nobody. Three things read it and must not disagree:
`ConfrontedImpossibleRule` (every verb refused but `CanBeUsedWhenConfronted` — attack, slay,
`explain_myself` — unless
the MM `ActsDiscretely`); the failure ladder (`ActionEvaluationResult.Confronter`: **any** failed act,
lawful or not, is caught red-handed, ahead of the witness rung); and the map (`ConfrontationOf`:
the way out reads RUNAWAY, and looking and thinking are locked to the confronter — see "Narration is
played on the map").
The crime the confrontation names is `ConfrontationSelector.CrimeFor` — what a drawn-in witness heard
(`Scene.HeardCrimes`, written by `NpcDrawnInOutcome`), else the verb's `CrimeKinds.Of`, else
trespass. `OnDialogueCompleted` releases a drawn-in witness back to their schedule unless the
conversation made them an enemy. Before this, walking to the next area ended a heard crime for the
price of one move. `cli/system/confronted_witness.cli` and `cli/outcome/npc_drawn_in/witness.cli`.
`explain_myself` (offered only on the confronter) opens the same tree through
`CaughtRedHandedTreeFactory.CreateCameForward`: every branch end one six easier than the Hard ladder,
never below one; failing its roll is a slip in front of the confronter, so the ordinary tree opens.
`DialogueRequest` carries a prebuilt tree for it, which a verb-opened conversation used to drop.

**One `Confrontation`, read by everything that has to tell the kinds apart.**
`ConfrontationSelector.Current` returns a `Confrontation(Kind, Npc)`: `Enemy` (a Visual threat, ahead of
every witness), `CameForYou` (displaced by a heard crime), `NoBusinessHere` (Visual witness on ground
you are trespassing on), `FoundWaiting` (below). The map (the way out, what may be looked at) and the rule context read `Current`;
`Confronter` is its witness half. **`ConfrontationSelector.TreeFor` is the one place a confrontation
becomes a conversation** — the failed act, the failed runaway and `explain_myself` all ask it — so a
new kind of confrontation is one branch there, not three call sites that drift.

**Found waiting: night in another's house.** When a wait (`sit_and_wait`, or a `TimeWastedOutcome`
penalty — **not** `hide_and_wait`) brings the period to Night while the player is trespassing,
`CommitOutcomeResult` calls `ConfrontationSelector.SummonHouseholder`: the house's householder
(`Householder` — the owner of highest `AuthorityLevel`, since a village house is owned by every
resident including the apprentice; else the highest-authority resident whose night area is in the
section; never an enemy) is `Roused` — or the room's bed would put them to sleep where they stand,
`IsSleeping` following the displacement — recorded in `Scene.FoundWaitingBy` and drawn to the room
with `DrawNpcTo`, so the reconcile that follows stands them on the map there, to be looked at for
nothing once the screen is free (`NoticeArrivals`, `NeutralNarration.ArrivalHouseholder`). The summons comes *after* `ApplyTimePeriod` has placed everybody for the new
hour, which is why `ReconcileTrees` re-places people itself: placed only on a change of hour, the
householder confronted the player from no card at all. Their confrontation opens `FoundWaitingTree`
(`found_waiting`, the `Grave` ladder, Hard + 1) — unless what failed in front of them is a crime of
its own (`CrimeKinds.Of` not None/Intruder), which opens caught-red-handed as before. Won:
`TrespassToleratedOutcome` raises `NpcEntity.ToleratesTrespass`, and `OnDialogueCompleted` adds the
house to `Scene.ToleratedSections`. Lost: `ShownTheDoorOutcome` raises `ShowsTheDoor`, and the game
controller's `OnDialogueCompleted` exits straight to the world. Both flags because a dialogue outcome
reaches the NPC and nothing else.

**Tolerance is presence, not ownership.** `PrivacyModel.IsTrespassing(scene, area)` is
`IsPrivate && section not tolerated`, and it is what `Verb.IsIllegal`, the `NoBusinessHere` witness and
the header read. Everything about the room *belonging* to somebody stays on `Area.IsPrivate`: steal vs
grab (with `PrivacyModel.IsFreeToTake`, for a protected floor), `ReachesPrivateArea` (unlock / break / slip into stay crimes; open-door is lawful), lessons,
and `RoutineRecorder.IsRecordable` — a routine is walked on a later visit, where nobody gave leave.
Per visit, never persisted. `--crime-audit` §4d; `cli/outcome/trespass_tolerated`,
`cli/outcome/shown_the_door`, `cli/system/wait_stopped_by_householder.cli`.

**Private ground is behind a lock, everywhere.** Opening a plain door into a room where every act is
trespass, with nothing to say so, was the confusion; so from public ground the only ways into private
are a door locked against the comer and the intrusions (slip-in, scale, climb, crossing) — never an
open way, a stair or an unlocked door. Between private areas anything goes. Houses, shops and outdoor
ground already kept it; the great buildings did not (3131 unlocked doors and 1440 stairs into private
corridors over 4488 sampled scenes, and 1076 public rooms such as a temple's chapel reachable only
through private ones). `EdificeFactory` now makes every storey's passage public and locks every
private room's door. **`BuildingAudit.CheckPrivateBehindLocks`** holds the rule for every factory.
Two things lean on it: `AreaVisits.Route` stops only at locks and so never records a walk into private
ground from outside, and `stalk` follows its quarry until the first door locked against the follower
(`StalkVerb.Plan`: an unlocked way first, however long; else the shortest way, cut at its first lock),
says so (`QuarryBeyondOutcome`) and marks that door seen (`AreaVisits.See`), so the map names it and
the room behind it and a click attends to that door and no other.

An arrival is looked at without being looked for (`NoticeArrivals`, draining
`Scene.PendingArrivalObservations`): once the screen is free, the member played who stands where
they walked in has them looked at by the mind on their symbol, for no point, the account ending on
why they came — `NeutralNarration.ArrivalEnemyCaution` for an enemy, `ArrivalWitnessNotice` for a
witness — and only there: somebody who came to a room nobody is in is found like anybody else. See
"What comes in is looked at once".

A catch opens `CaughtRedHandedTreeFactory`'s tree, and **its failure outcome is always a fight** — the
witness's nerve used to be a per-archetype `IsBrave` flag whose timid branch wrote the same affinity
level the success branch did, so against a third of the game losing that conversation cost exactly
nothing. `IsBrave` is gone; `AuthorityLevel > 0` now carries the two things it also did (who joins a
fight as an ally, and the fight AI's aggression).

The consequence **lasts**, because `NpcEnemies` persists (see "What survives a visit"). Walking out
of the fight ends the fight, not the enmity: come back and they are still a Visual threat, the way
out is RUNAWAY, and any failed action under threat starts it again.

**Only a Visual presence gates LEAVE.** `ConfrontationSelector.Current` reads the same area on both
branches, so neither the Audio tier nor discreteness touches the way out — the exit is a property of
who is in the room with you. The witness branch additionally needs a *reason*: either the area is private, or
**they came in here after you** (`DisplacedNpcs`). Without that second condition the three crimes that
happen in the open — `pickpocket`, `stalk`, `attack` — would draw a witness across a public square who
then watched you stroll off.

**A location is left by its way in, and a RUNAWAY is checked the whole way there.** The location map
lays a way in for every real place (`LocationMap.LayExit`, `NarrationPhase.Exploration` only — the
opening phases have no way out): the fight arena's exit glyph `⎆` **just beside**
the card of the area the location is entered by, joined to it by a short line
(`SceneSyntheticGraphFactory.ResolveEntryArea`, so `--start-area` moves it). It stands on the first
open cell off the card's ring, level with the card or below it (never above, where the tree grows),
on no line and touching none (`LayExit`'s `Beside`); the canvas margin is only the fallback. It used
to run out to the margin past every section, and the developer found it could be a screen away
from the entry card. **The map pans past its edges by half the view** when moved by hand
(`ClampView`'s margin), so a card under the legend or the pad can be brought out; centring and a
walk keep to the canvas. The line is a net of its
own on the routing grid, so views routed later cross it rather than run along it. Three walks use it,
and every walk on the map **ends by itself** after a short dwell, with no Continue (`WalkDwellMs`;
instant under `--cli`, and `CliIsIdle` counts them busy until they have):

| | walk |
|---|---|
| an arrival in exploration | `⎆` → the entry card (`ShowEntryWalk`), every member's token together |
| LEAVE | each group of members, from where it stands → the entry area by known ways (`AreaVisits.BackReach`, a jump when none) → `⎆`. **Stopped like any walk**: where somebody on the way would confront one of them they stand, confronted, the leaving ends there and the view goes to whoever was stopped. No roll |
| RUNAWAY, and fleeing a fight in narration | the same way out (`EscapeRoute`), for the confronted member alone (or the members who were in the fight), but every area on it — a path opened into the areas it runs past (`ThroughPaths`) — is read with `ConfrontationSelector.Current` as if they stood there. The walk stops at the first one that confronts, they stand there (`StandIn`), and the roll is made again over the map |

**Where a runaway fails decides what it costs.** The roll made in the area RUNAWAY was clicked in is
the narration's own: failing it starts the fight (enemy) or the caught-red-handed tree (witness),
as it always did. A roll at a stop further along the walk out (`_escape.Done > 0`) is the map's:
failing it, `FinishRunaway` simply ends the escape there — the member stands in that area,
confronted by whoever stopped them, with the pool as it was. The starting area is never a stop —
its own roll, or the fight fled in it, already got the party away from it. A fight fled in a
location (`FightAdapterResult.Runaway`) no longer exits straight to the world: the game controller
calls `FleeAfterFight`, whose checks start at the next area, the fight having been the getting away
from this one. `cli/system/runaway_route.cli` (two staged enemies: a success, a stop on the way, then the narration's
own roll failing into a fight) and
`fight_runaway_narration.cli`.

There is deliberately **no criminal record**. One existed — written, escalated and cleared, with not a
single reader anywhere — and `CriminalAffinityType` survives only to word the confrontation.

**Earshot is not the area graph.** `SceneAdjacency.WithinEarshot` is the shared definition used by
both `WitnessSelector` and `ThreatSelector` (which each had a private copy of it). It walks graph
edges in both directions *and* the far side of every connector — because a gate connector carries no
`AreaGraph` edge by design, and reading the graph alone made two rooms joined by a door non-adjacent.
That erased the whole Audio tier indoors: of 3618 sampled private-area situations, **every** witness
was Visual (blocked outright) and **not one** was Audio, so the confrontation could not happen inside
a building at all. A door is a gate, not a wall. `--crime-audit` prints the tier distribution and
fails if Audio is ever empty again.

### Paths: the shortcut of open ground

Neighbouring areas are joined by **graph edges alone** (`OutdoorLayout.Link`), and `move` walks them.
A `PathPointOfInterest` is something else: a named way running **past one or two areas to a farther
one**, laid by `OutdoorLayout.LayPaths` from `SceneFactory.Build` once a factory's sections exist, so
every factory gets them and none lays its own. `follow_path` takes it at **difficulty 2**, one above
`move`, whatever its length: the price of skipping the areas between.

It used to be laid beside every edge, so every way out of an outdoor area was offered twice — the
path and the area — for the same difficulty-1 walk, with the same `AreaMoveOutcome`. Nothing a
path did was not also a `move`; observation grouping had to pair the two to keep the list short.

- **Random, per pair.** Two steps apart: `PathChanceTwoSteps` (30%); three: `PathChanceThreeSteps`
  (15%); at most `MaxPathsPerArea` (2) per area. Drawn from a generator of its own seeded by the
  location id (`SceneFactory.PathRandom`), never from the build generator, which would reshuffle every
  person and item built after the sections. The test location lays its one path by hand
  (`LaysPaths => false`): Field–Rock Track, by way of the yard.
- **Only through public open ground.** The route is a shortest walk along two-way edges whose every
  area, ends included, is outdoors and not private: a path past a private yard is trespass without
  entering, and a route along edges never passes a gate, which carries none. A pair a connector
  already joins (a rolled crossing) gets no path.
- **No edge between its ends**, which is the same as never joining neighbours: `AllowsGraphEdge` is
  false, so `CheckConnectorGraphExclusivity` holds a path to it like any gate, and `CheckPaths`
  (`--building-audit`) checks the route — two or three steps, public open ground, every step an edge.
  The audit prints how many locations of each kind got one.
- **Named after the ways it follows.** `Link` records each edge's kind of way, moods and surface in
  `Scene.WayStyles`; a path takes the commonest kind along its route, so a village gets lanes, a cave
  passages and the steppe herd trails. Its description names what it passes (`Via`).
- **Trailcraft and Parish Lore (marchstone) are taught by `follow_path` only**, and stay reachable because most kinds
  of location get a path in a good share of their builds; `--verb-audit` lists where it is offered.

### Landscapes: the one way to move without walking

A `LandscapePointOfInterest` is **a road you can see but cannot yet be on**. It hangs in an area you
had to climb to, points at another area of the same location, and `voyage_toward` walks it. It is a
`ConnectorPointOfInterest` like a door or a stair, with two differences:

- **listed at the viewpoint only** (`AttachToViewpoint`, not `AttachTo`), because a road visible from
  a rooftop is not visible from the street. Travel is therefore **one-way**: you come back by the
  ordinary graph;
- **`AllowsGraphEdge` is true**, unlike every other connector. Those are *gates* — crossing them is
  meant to cost a roll, so a graph edge beside one silently makes them decorative, which is what the
  building audit checks for. A landscape gates nothing; it is a shortcut earned by the climb, and the
  destination is expected to be walkable by road as well.

Observing one offers the journey. There is **no looking step**: this replaced a pair of verbs where
`observe_horizon` searched a horizon to record what could be seen and `go_toward` walked to it. What
that extra roll bought was a set of area ids written onto the `PoV` — and `RefreshSceneVerbs` builds a
*throwaway* `PoV` to re-gate verbs against, so the reveal worked, the knowledge was written, and the
verb that depended on it read an empty set every time. `go_toward` was unreachable in the shipped
game. Searching a scene for what is worth looking at is the narration system's job and it already
does it; a landscape is an object in an area, refreshed like any other, with no second copy to
disagree with.

**Placement is manual, per factory** — there is no automatic pass. A view over a location is a claim
about that location, and the one thing automatic placement reliably produced was a cave entrance
reporting that "the country opens out below". Today: the top of every wilderness climb that stands
over its place — a mountain's crag, a peak's summit, a forest's giant-tree crown, the jungle's
emergent crown, a canyon's mesa, a desert's dune crest and inselberg, a kopje, a plain's tor, a
coastal headland, an iceberg, a nunatak, a snowfield's cornice, a pingo (`WildSceneFactory.AddViewpoint`)
— and **every building's roof** (reached by scaling its outside wall, seeing every other outside
area — roofs do not see other roofs). Caves have none by design; a climb into an alcove, an eyrie or a
chasm is `WildSceneFactory.Climb`, with no view. Climbable areas
that had nothing to offer once climbed were deleted rather than given a view.

Examining a landscape teaches `topographia`; contemplating one teaches `aesthetic`; the voyage itself
teaches `voyage`.

### Recruiting: taming a beast, and the two-step it belongs to

Both routes into the party — `tame` for a beast, the `propose_to_join` dialogue for a person — end in
the same three writes: the NPC's `EnemyCombatant` is added to `Protagonist.CompanionParty` (nothing
is copied: an `NpcEntity` wraps the combatant, which *is* a `PartyMember`), `NpcEntity.IsAlive` is set
false so `Scene.GetNpcsAt` stops returning them, and the `SceneNpc` is dropped from `scene.Npcs` and
`scene.NpcSchedules`. `RecruitedOutcome` does it for the verb, `RecruitFromDialogue` for the tree; the
ceiling (`max_companions`, heart-derived) is re-checked in both, because a companion can be picked up
between the offer and the roll and quietly exceeding the cap is worse than declining.

Two things make the removal actually show:

- **`tame` requires an appeased beast, not merely a non-hostile one.** `AffinityTable.IsAppeased` is
  "not an enemy *and* at Suspicious" — which only `appease` and the reconcile tree produce. So a wild
  beast takes two rolls at two separate phases, and `tame` is not even offered until the first lands.
  A beast that was never hostile is not tameable at all: it sits at Stranger, which `appease` (enemy
  or AnnoyingAcquaintance only) will not touch either.
- **The observation object goes with the NPC at the reconcile that follows the outcome.**
  `SceneNpcPlacement` owns one `SyntheticNpcObservationObject` per scene NPC and re-places them all
  in `PlaceForPeriod`, which `ReconcileTrees` runs after every outcome. The tamed beast's tree goes
  with it: its element can no longer be located, so it is not drawn, and the new companion's token
  appears on the card where the tamer stands (`SyncRoster`). `cli/verb/tame/success.cli` is the
  regression script.

### What survives a visit

A scene is **rebuilt from its factory on every arrival** and thrown away on leaving, and the build is
a pure function of the location id (`CreateSeededRandom(locationId)`) — so the same rooms, the same
people and the same animals come back *identical*, down to names, stats and belongings. Anything the
player changed therefore has to be recorded in `LocationInstanceState` or it did not happen.

That class is the whole of a location's permanent memory, and a save file will read and write exactly
its fields. Four rules govern anything added to it:

- **plain data only** — dictionaries, sets and lists of primitives or enums, so it round-trips
  through `ToJson` with no custom converter. A `Guid` is re-minted by the next build and would point
  at nothing;
- **keyed by a stable id** — `INpcEntity.PersistentId` for a person or an animal (the name-derived
  `{archetypeId}_{name}`, *not* `NpcId`, which carries a random number for anyone non-persistent),
  `ItemElement.DepletionKey` for a picked slot;
- **mutable in place, shared by reference** — `LocationInstanceState.AttachTo(scene)` hands the live
  collections to the scene, so gameplay writes land in the saved state with no save step. This is why
  it is a class and not a record: a `with`-copy would silently detach a store the scene still writes;
- **wired in one place** — a new fact is one property plus one line in `AttachTo`.

Four facts live there today: `NpcAffinity`, `NpcEnemies`, `ItemDepletions`, and `DepartedNpcs` —
everyone this location has lost for good. Corpses, wounds dealt and forced doors are deliberately
*not* there: they are one visit's business.

`NpcEnemies` is separate from `NpcAffinity` because enmity is not a point on the affinity ladder —
an enemy has an affinity level as well, and the two move independently (the reconcile tree clears the
flag and leaves you `Suspicious`). Both are handed to the same `AffinityTable` by `AffinityFor`, which
shares *both* backing stores. Sharing only one is what made running away the dominant answer to every
fight: the scene was rebuilt on arrival, the grudge was not rebuilt with it, and the man who drew
steel on you last visit greeted you as a mild acquaintance.

**Every departure goes through `Scene.RemoveNpcFromPlay`** — the slay/murder verbs, a won fight,
`TameVerb`'s `RecruitedOutcome` and the `propose_to_join` tree. It does the three writes that make
someone gone from this visit (not alive, out of `Npcs`, out of `NpcSchedules`) and the fourth that
makes them gone from every later one (the id into `DepartedNpcs`). `SceneFactory.Build` drops those
ids straight after `BuildNpcs` and before `PlaceBeastSign`, so a departed beast leaves no tracks to
follow to nothing. Departure is **permanent**: a replacement drawn from the same seed would be the
very individual that left, so the spot in the world stays empty.

**A scene factory is built per scene, never reused.** Each one keeps working state while it builds —
the area list it wires paths through, a village's workshops and houses — and none of it is meant to
outlive the scene. `_sceneFactories` therefore holds `Func<SceneFactory>`, not instances. Sharing one
instance let that state pile up: the second build of a plain ran its path wiring and its beast
placement over eight areas, four belonging to a scene that no longer existed, and since the two
builds produce identically-named areas the corruption was invisible in the log. The audits never saw
it because they always built one factory per location — which is now what the game does too, so a
green audit finally covers the path the game takes.

### What a body can do

A companion may be a beast, and a beast is **played** like anybody else — click its token and it
observes, thinks, chooses goals and acts. Two things therefore decide what a party member may learn and do, and
they are decided separately:

- **Organs — free, no authoring.** Every id in a modus mentis's `Organs` must resolve on the body.
  A human cannot learn a `fangs` skill; a beast cannot learn a `hands` one. Note the ids are shared
  where the anatomy is: `LegsOrgan` and `BeastLegsOrgan` both answer `"legs"`, `BeastClawsOrgan`
  answers `"claws"`, and both trunks answer `"trunk"` — so anything reasoning about this by class
  name is wrong. `ModusMentisAnatomy.SourcesOf(anatomy)` is the list, built from the anatomy factory.
- **Capabilities — authored.** A wolf owns a tongue and a cerebrum, so nothing structural keeps
  rhetoric or lockpicking away from it. `AnatomyCapability` is three flags — **Speech** (conversation,
  not voice), **Handcraft** (tools, locks, carrying, fine work), **Abstraction** (letters, number,
  institutions) — declared **per anatomy** on `IAnatomyFactory` (Human has all three; Beast has none)
  and **required** per piece of content (`ModusMentis.RequiredCapabilities`,
  `Verb.RequiredCapabilities`, both defaulting to `None`).

The direction matters: content declares what it *needs*, anatomies declare what they *have*. Adding
an anatomy is one line on its factory — no revisiting 180 modi mentis and 54 verbs.

**A Speaking modus mentis must require `Speech` — R16, fatal at startup.** It is the only thing
between a beast and speaking to a companion: the speech mark under an observed element is offered
to a member who holds a Speaking modus mentis, and checks nothing about the body. A forgotten
declaration failed nowhere else.

Three consequences worth knowing:

- **`Verb.IsPossible` is sealed**; the per-verb condition moved to `protected IsPossibleFor`. The
  capability test lives in the sealed half so the verb audit and the debug window cannot each forget
  it (a Gather routine asks `actor.Can(verb.EffectiveCapabilities)` directly, having no target). The whole `DialogueVerb` family declares `Speech` once, `ExtractionVerb`
  declares `Handcraft` once.
- **The gate reads the acting member, not the protagonist.** `RefreshSceneVerbs` passes
  `_active`, the member being played, and the actor parameter widened from `Protagonist?` to `PartyMember?`
  throughout (`Scene.View`, `VerbRegistry.GetApplicable`, `IVerbRefreshable.RefreshVerbs`). The two
  places that genuinely need the protagonist — the `max_companions` ceiling in `TameVerb` and
  `propose_to_join` — do `actor as Protagonist`. The old routine replay engine passed
  `ActingMember as Protagonist`, i.e. **null** for every companion, skipping every actor-dependent gate.
- **Learning is refused, not capped.** An MM naming an absent organ contributes +0 to the level cap,
  so it used to be grantable and stuck at level 1 — held, useless, unexplained. Every grant path now
  asks `ModusMentisAnatomy.IsLearnableBy` first: `NpcContentGenerator` filters the three pools *before*
  sampling (so an archetype still gets the count it asked for), `NpcSkillGrant` refuses, and
  `ModusMentisGrantOutcome` teaches nothing when the acting body cannot hold the lesson. A global
  personality trait offering a skill the drawn anatomy lacks is normal and logged; an *archetype's own*
  trait doing it is a content fault, and `--npc-audit` names it.

`cli/verb/gather/beast_barred.cli` is the regression: the same thing looked at by the protagonist
(offered its gathering) and then by the party's beast, played in its turn (`goal gather` finds no
such goal, and the thought runs on something a beast can do instead). **A second gate sits beside
the anatomy one**: `Verb.MayBePerformedBy`, in the same sealed `IsPossible`, which `DialogueVerb`
overrides to the protagonist alone — a human companion has the speech and still opens no tree. `--verb-audit` prints what each anatomy is
barred from — 25 of 54 verbs for a beast.

### What a hand can hold: weapons, weights and the arms

**One weapon to a hand, by type.** `WeaponItem` seals `Item.Size` behind `WeaponSize Bulk`, which has
only `Medium` and `Large`: a hold is nine slots, so a medium weapon leaves three and two can never
share one. A new weapon declares `Bulk`, not `Size`; there is no way to author a small one.

**A real weapon out-strikes a bare limb.** `Level` is the weapon medium's level, multiplied into dice
exactly as a hand's score is, and a hand or foot tops out at 3 (`WeaponItem.StrikingLimbCeiling`). So
every weapon is levelled 4–6, and only an `IsImprovised` one (branch, wooden stick — level 0, opens the
category's skills and lends nothing) may sit at or under the ceiling. Each level above the ceiling adds
eight copper to the price (`ItemPricing.PerWeaponLevel`). A new weapon picks a level above 3 or declares
itself improvised.

**The arm behind a hand decides what it can hold** (`PartyMember.HoldLimit`, which reads the Hand Load
stats — `RightHandLoadStat` / `LeftHandLoadStat`, shown under each arm on the Anatomy tab, so the figure
on screen is the one enforced; `point organ right_arm` hovers it, `cli/system/hand_load_stat.cli`): the arm part's effective
score after wounds — `right_arm` for `RightHold`, `left_arm` for `LeftHold` — at 0 bears a light item,
1 a medium one, 2 a heavy one; a disabled arm counts as 0, and an anatomy with no arm (a beast's holds
are its mouth) is not governed. A new weapon's `Weight` is therefore also which arms can fight with it,
and `--item-audit` fails when the real weapons stop spreading over the three tiers.

- **Every placement asks `PartyMember.CanPlace(anchor, item)`**, never `EquipmentAnchor.CanAccept`
  alone: acquisition (`TryAcquireItem`, `CanAcquire`), the inventory's drag, move and drop, and the
  trade menu's room check. A heavy thing with no strong-enough hand and no container to take it is
  refused through `CanAcquire` exactly like a full pack (`InventoryCapacityRule`), worded for the
  weight. A container takes it whatever the arms.
- **Only what sits in the hand is weighed.** A bag is held by its handle: a heavy item in a medium bag
  in a level-1 hand is fine. The contents are carried, not wielded.
- **The fight reads `PartyMember.WieldedWeapons`**, never the raw hold lists: a weapon directly in the
  hand and no heavier than its arm bears. A weapon placed while the arm was sound stays in the hand when
  a wound weakens it and simply stops being one — no medium, no tab, "too heavy" on the Bellic tab.
- **A weapon combined from the pack for a first blow** must be wieldable by some hand
  (`CanWieldInSomeHand`): `ToolCombinationRules.Resolve` refuses it as `TooHeavy`, with no request made,
  and `FirstBlow.MediumsFor` agrees.
- `--weapons` lifts both arms to 1 at acceptance so its medium loadout is wielded (`--organs` still
  wins); `--grant-item` forces an item it cannot place into a hand, because the grant runs against the
  pre-creation scores. `cli/system/arm_hold_limit.cli` and `arm_hold_refuses_heavy.cli`.

### A verb teaches per body, not per verb

**A verb's lesson is a candidate list, not one id.** `Verb.GrantedModusMentisIds(target)` returns them
**most restrictive first**, and `ResolveGrantedModusMentisId(target, actor)` walks it — the target's
own override first, then the candidates — and takes the first one *this body can hold*. A null actor
(audits, tooling) takes the first without asking.

This exists because ten verbs taught the protagonist **nothing at all**. Climbing, scaling, stairs,
crossing, smelling, digging, tracking and catching are done by both anatomies and are not the same
lesson for both: a beast clambers with claws where a person scales with arms, and neither modus mentis
names an organ the other owns. With one id per verb, `ModusMentisGrantOutcome.For` refused the lesson
and wrote a log line — so `smell` had 86 authored declarations of `scenting`, a **snout** skill, and
every one of them taught a human nothing.

**Order beast before human.** A beast's lesson names a beast organ, so a human cannot hold it and
falls through cleanly. The reverse is not true — `spoor_eye` names eyes and anamnesis, which a beast
also owns — so putting the human lesson first silently takes the beast's own lesson away from it.

The pairs today: clambering/`scaling`, surefoot/`balance`, scenting/`keen_nose`, digging/`spadework`,
spoor_reading/`spoor_eye`, soft_mouth/`snatch`. `cross` puts the crossing's own lesson ahead of both.

**`--verb-audit` now asks this per anatomy** and fails naming any verb whose whole candidate list is
unlearnable by a body that could be offered it. The beast side of that fault is real and not yet
fixed: `VerbAudit.NoBeastCounterpart` lists the sixteen verbs a beast companion can be offered and
learn nothing from, with the reason. **Empty that list, do not extend it.**

### Play: the verb its object words

PLAY (`PlayVerb`) is play for its own sake — skipping stones off a creek, swinging on a liana, rolling
down a grassy bank, scratching a hound behind the ears. **It is the one verb that does not word itself.**
Two plays share nothing but being done for fun, so everything a verb normally declares belongs to the
object: a `PlayActivity` (`src/game/scene/play/`) carries the verbatim, the difficulty, the
`RequiredCapabilities`, the `Lessons` (most restrictive first, beast before human) and the
`FailurePenalties`, and `PlayVerb` reads all five off whatever `IPlayable` it is aimed at.

- **A kind of play is a type**, one `PlayActivity` subclass each (`PlayActivities.cs`), so a will narrows
  on it with `WillTarget.Playing(label, typeof(KnucklebonesPlay))` — never on a name. Where the wording
  differs by object (hay jumped into vs. a haystack slid down, a cat stroked vs. a lamb held) the
  subclass takes a `{0}` template; the kind, the lessons and the costs stay the type's.
- **A success teaches and does nothing else**: no item, no hour, no move. `SuccessReports` is empty and
  `play` is in `OutcomeAudit.TeachesOnly` with the senses. The lesson is the play's own; `playfulness`
  (a will to play) is the verb's fallback, and what kicking through a leaf drift teaches.
- **Three routes put a play in the world.** A factory sets `PointOfInterest.Play` on an object of its own
  when the play belongs to it (the jungle's hanging lianas, a loft's hay, a field's scarecrow, a felled
  log, a town fountain); an archetype declares `NpcArchetype.Play` (hound, goat, lamb, hens, stray cat and
  dog — a creature that counts the actor an enemy is refused); and `PlayPlacement`, after wild growth,
  gives a staircase or a creek its play and lays a plaything (`PlayPoiKinds.cs`) in an area by its kind,
  from a generator of its own seeded with the location id, so nothing else in the place moves. Off in
  the test location, whose `Test Pebbles` on the shore are laid by hand.
- **About a quarter of the areas hold a play**, and `--play-audit` holds it there (20–32%, mean over the
  factories; pooled is printed beside it). The chances in `PlayPlacement.Rules` were tuned against its
  by-kind table: read it before changing one, since a dormitory or a roof moves the pooled figure more
  than a whole biome does. It also prints how each carrier is worded — read it after adding a template.

Fourteen modi mentis are taught by play and by nothing else (playfulness, ducks_and_drakes, swinging,
cosseting, glissade, sand_castles, mudlarking, hopscotch, halloo, tumbling, shying, chasing, paddling,
whirligig), most of them wills for their own play. Gambling (a will too), plunge, surefoot/balance, whistling
and howling are the existing minds a game also practises. Foul play (cheating at knucklebones), carousal,
plunge and rigging want a play as one of their targets. Husbandry, pounce and vaulting were tried and
taken back: a play as a second target took each past the will audit's 75% breadth.

### The senses reach living things

`SensoryVerb` used to gate on `target is PointOfInterest`, so the four senses could not touch anything
alive: you could listen to a tree and not to the lark in it, and the only verbs a bird accepted were
the ones that killed it. Three parts now:

- **`NpcArchetype.Senses`** — the same `SensoryProfile` a PoI carries. Default `Examinable`; a person
  (`NamedNpcArchetype`) rewards all four, birds rewards all four, tiny creatures examine and
  contemplate, and the two that sing (cricket, bee) add listening;
- **`NpcArchetype.VerbModiMentis`** plus `SceneNpc : IVerbModusMentisSource` — the NPC half of the
  override mechanism `PointOfInterest` has always had, declared per *kind* rather than per individual.
  A person teaches `physiognomy` and `hearkening`; every non-human teaches the naturalist's set
  (`creature_lore`, `musk_reading`, `fellow_feeling`) and a bird adds `birdsong`. Note this is keyed
  on **species, not class** — `NamedNpcArchetype` carries every wolf and bear as well as every baker;
- **a sleeper is excluded** from the NPC branch. `SceneNpcPlacement` swaps them and their bed for one
  merged `SleepingNpcPointOfInterest`, which has its own senses and its own lessons; offering both
  would be two routes to one act, differing only in which of two symbols was looked at.

### A conversation's screen: two faces over the exchange

**A conversation is drawn under the faces of the two who hold it** (`DialogueTreeUI`). The top of
the screen is a band of two double-framed portraits, the protagonist's on the left and the person
spoken to on the right, each named on its frame's foot, a rule and a gem between them
(`RenderPortraits`, rows 1 to 44); the exchange runs in the panel under it (`PanelTop` = 46, the
panel's own paddings). The faces are `PortraitPictures` (warmed by `DialogueTreeAdapter` as the
conversation opens) and are drawn right after the screen is cleared, before anything else: a
picture in the half cells shows only through cells nothing has written since.

**Whoever is not speaking is in the shade** (the face drawn at `Shade` = 0.22 of its light, the
frame and the name in grey):

| moment | the protagonist | the person |
|---|---|---|
| the person's line being written, and while a reply of theirs or a reaction is awaited | dark | lit |
| the minds and their replies offered, waiting for the player's choice | lit | dark |
| a mind writing the protagonist's reply, the dice, an error | dark | dark |
| the conversation over | lit | lit |

**The person's line is written in the conversation itself, not in a box** (`npcLine`: a preview
with no picture). It runs under the log as `Name: text`, said aloud as it comes in the person's own
voice (`NpcVoices`), with CONTINUE under it once it is whole; the waiting status says who speaks.
**A mind writing a reply has its box** (the mind's picture over the text, as in the narration),
laid over the whole screen darkened, faces included: `TerminalPanelUI.BoxArea` is the band and the
panel together here, so the box is centred on the screen and not on the panel.

**A reply is written only when its mind is asked** (`DialogueTreeController`, December 2026). Every
reply used to be written one after another before any could be chosen, which was a long wait with
nothing to do. The person's line heard, `DialogueOptionGenerator.Offer` pairs the minds with the
branches at once (the fit, no model) and each stands in the log by its tag alone, a gold chip with
`…` after it (`DialogueOptionItem.Text` null; "let it speak" under the pointer). The tag never says
which branch the mind would voice. A click on it (`AskToSpeak`) has that mind write its reply in
its box (`VoiceAsync`); the box offers no CONTINUE and **closes by itself**
`Config.NarrativeUI.ReplyBoxHoldMs` after the reply is whole, drawn and said (`CloseReplyBox`; a
click closes it sooner), and the reply takes its place after the same tag. The player then says it,
or asks another mind. `IsLoadingReply` holds from the click to the box's closing, which is what
keeps `wait` and `advance` waiting for it. A model that fails leaves the name, to be asked again.
Once a reply is said, the replies written and not said stay greyed and the minds never asked leave
the log. The options are one block whose lines change after it is added: change the block, then call
`NarrationScrollBuffer.Refresh`. Scripts: `click mind <n>`, `advance`, `click option <n>`;
`cli/system/dialogue_ask_minds.cli`.

`inspect portraits` reads `portraits pc=lit|dark npc=lit|dark faces=shown|pending
npc-line=inline|none`; `cli/system/mind_picture_dialogue.cli` asserts the three moments.

**The log scrolls in the window it is drawn in, not the panel's** (`NarrationScrollBuffer`'s
`_windowRows`, set by `GetVisibleLines`). The buffer is built by `NarrativeController` on the
narration's layout, and it measured how far it scrolls against that layout's height: 76 rows, where
the log under the faces has 45 (and fewer while the person's line is written under it). The last 26
lines of a long conversation, the replies among them, could not be scrolled into view. It now keeps
`BottomMargin` (3) empty rows under the last line of the window it was last drawn in, follows the end
while the view is at the end (`_atEnd`, so a window that shrinks under the person's line keeps the
last lines in sight), and the scrollbar takes its window and range from it (`WindowRows`,
`MaxScroll`). `inspect dialogue-log` reads `dialogue-log lines= window= offset= max= end=yes|no
last-shown=yes|no replies-shown=<n>/<n> voiced=<n>/<n>`, the replies counted on rows a click reaches
(a mind not asked yet among them), then how many minds have spoken;
`cli/system/dialogue_scroll.cli` holds two conversations in one visit to overflow it.

### The affinity ladder, and what gates a conversation

`AffinityLevel` is an ordinary 0–5 ladder (Stranger → Close Friend) whose value is the bonus dice a
conversation gets — **plus `Suspicious` at 6, which sits off the ladder and grants 0**. Three
consequences the arithmetic will get wrong if you let it:

- **`Adjust(delta)` is a named step, never `level ± 1`.** A step down from Stranger clamps to the
  `min` (Annoying Acquaintance), and a step either way from Suspicious would land on nonsense — so
  Suspicious names both its neighbours explicitly (up = Distant Acquaintance, down = Annoying
  Acquaintance) and **`delta == 0` returns without touching the table at all**. That last one was a
  real bug with a long tail: `AffinityIncrementOutcome(0)` means "this conversation left things where
  they were", read as a step *down*, and filed the player as an irritant on first meeting — which
  then offered `reconcile` against somebody there had never been a quarrel with.
- **Suspicious must be escapable.** Refusing to move it made it a permanent dead end: an NPC talked
  down out of hostility could never be improved again, so every later conversation with them changed
  nothing.
- **A won conversation must not leave the player worse off.** `reconcile`'s success drops an *enemy*
  to Suspicious, which is right; imposing it on somebody who merely found you annoying is a
  downgrade in dice dressed as a win, so `SuspiciousAffinityOutcome(onlyWhenHostile: true)` steps a
  non-enemy up instead. It runs **before** `ClearEnemyOutcome` in the tree's outcome list — the flag
  it reads is the one that outcome removes.

**The introduction is the gate for conversation.** `meet_stranger` is what turns a stranger into a
distant acquaintance, and most else sits behind it: work through `TradeGate.IsAcquainted`, `ask_to_be_led`,
`strengthen_relationship`, `gather_knowledge` and `ask_of_history` through their own stranger check,
`introduce_me` because asking somebody who does not know you to vouch for you cannot work in that
order. `SocialDialogueVerb.RequiresAcquaintance` is the switch; **`beg_for_coin` and `provoke` opt
out**, because each is *about* addressing somebody who does not know you — behind an introduction,
begging would leave a destitute player with nothing to say to anyone, and provoking would be
unreachable against exactly the people worth using it on.

A verb that joins this set must also be named in `VerbAudit`'s `unreachable` table and
`VerbProbe.WhyUnreached`: the sweeps build scenes with no instance state, so their stand-in actor is
a stranger to everyone and an affinity-gated verb is *correctly* never offered.

### Every visit opens at the place's own hour

**A location's arrival period is fixed** — `SceneFactory.ArrivalPeriodFor(locationId)`, one of the
five daytime periods, hashed from the id and **not** drawn from the build generator (a draw there would
move every room, name and person of every location). `Scene.ArrivalPeriod` carries it; only an
arrival passes it to `NarrativeController.StartVisit`, so the childhood, the get-up and a
routine's rebuild after a long stay (`StandAt`, which stands at the routine's own hour) are untouched, and `--period` still wins. `StartVisit`
keeps making the old random draw and discards it, so every later roll of a seeded run is unchanged.

**Nobody is moved to meet an arrival.** A settlement used to guarantee somebody in the area a visit
opens in (`EnsureArrivalCompany`: one period of one schedule changed when the area was empty),
because the first text of a visit was an empty square more often than not, with a dozen people
indoors. The map now shows where everybody is on every card before anything is looked at, so an
empty square is no longer a place that looks deserted, and the pass, its audit check and
`GuaranteesArrivalCompany` are gone: people stand where their day puts them. The fixed daytime hour
stays — a first sight of a place is never of its doors shut for the night.

### The hours passing, and the turn of a day

**Every period change shows the time box** (`TimePassageBox`, drawn like the dice box over the greyed
map). `CommitOutcomeResult` plays it from the period before to the period after, and so does
`WalkToPremises`; the period itself is still written only by `ApplyTimePeriod`. **A successful
`sit_and_wait` asks first:** at the dice CONTINUE, `AskWaitUntil` opens the box with the five other
periods as buttons, and the choice is `Scene.WaitUntil`, which `SitAndWaitVerb.SuccessReports` reads
— it has to be chosen before the narration is generated, because the time shift's verbatim ("waited
until evening") is woven into it. The passage then plays, its Continue starts the outcome's narration, and
`_passagePlayed` stops the commit playing it twice. A wait chosen past night where the player is
trespassing in a house with a householder stops at Night (`WaitStopsAt`) — see found waiting above.

**The box shows the place at the hour** (`TimePassageBox.PictureOf`, set by `TimeBoxPicture` to the
played member's area through `AreaPictures.For`; exploration only). While asking, the hour under the
pointer is shown, so a player sees the light before choosing it. While passing, each step dissolves
the picture into the next hour's light, scattered cells leaning from the sky down
(`DissolveOrder`, a fixed hash), and a step lasts 750 ms instead of 380 so the dissolve is watched.
The pictures have four lights, so morning, noon and afternoon are the same picture and a step
between them changes nothing on it. `inspect time` carries `picture="<caption>"`.

**The calendar turns when the period wraps from night into dawn** (`TurnTheDayIfWrapped`, one day per
wrap; a passage never spans a full day). It moves `GameClock` only: healing and age are still settled
on the return to the map. Under `--cli`, `advance` presses through the box (taking the next period when
it asks, so older scripts are unchanged), `click period <name>` chooses, `inspect time` reads it, and
`state` carries `time=`. `cli/system/wait_until_chosen.cli`, `wait_turns_the_day.cli`.

**An hour the party has already stood through in an area is a click away, as a known area is.** The
card the played member stands in carries, on its last row, one glyph per hour known there
(`Config.Symbols.MapPeriod`: ◓ dawn, ◐ morning, ◔ noon, ◑ afternoon, ◒ evening, ◕ night), in day
order (`PeriodSymbol`, painted by `MapTreeOverlay.PaintHours` beside the card's marks). The hour it is
is drawn white and answers nothing ("it is noon"); every other is gold on the lit ground ("wait until
dawn"). Known is `Scene.KnownHours` (`"<StableKey>@<Period>"`, written by `SettleScene` for every
member standing somewhere while exploring), the mental map's own set handed over by `AttachTo`, so it
is saved and forgotten with the map; `KnownHoursOf` also takes the area's `SeenPeriods`, the hours of
maps saved before the set existed. **A click is free, as a walk is** (`NarrativeController.Hours.cs`,
`PassTimeTo`): no point and no roll, only while exploring, not confronted, and on the played member's
own card. It plays as a walk does — the tree goes back in (`HoldTree`, `_shift`), then the time box
passes the hours with the picture changing and **no text and no button** (`ShowPassage(…, autoClose:
true)`: it closes itself `AutoHoldMs` after the last step, instant under `--cli`), then the tree grows
again at the new hour. Its scene is not told again (`_scenesAsked` takes the hour before it ends): the
picture just watched is the look. It is still a wait: the day turns when it wraps (`TurnTheDayIfWrapped`),
the people move with the hour (`ApplyTimePeriod`), the householder is summoned at night, and a
trespasser's wait stops at night (`WaitStopsAt`) exactly as a `sit_and_wait` does. A newly met hour is
not one of these: it is reached by acting (a wait, a stalk) and becomes one once stood through.
`click hour <period>`, `point hour <period>`; `inspect map` carries `map hours area= known= now=` and
the last shift (`map hours from Morning to Dawn in Test Yard`); `regions` lists `click hour <Period>
in "<area>"`. `cli/system/hour_shortcut.cli`.

**Every move an act makes is walked on the map** — the commit's, an introduction's walk and a lead
to premises (`MoveOnMap`). The mover's token leaves its card and walks a cell a step from the middle
of the card left, along the line of each way of the walk `AreaVisits.Move` returns, to the middle of
the card reached. A line is walked by its **net**, not its own cell list: a branch's list starts at the
junction where it left its trunk. For the same reason a way's knowledge is painted along `Link.Path`,
its whole run card to card, or the trunk stretch of a way taken stayed dim. A move with no walk the
map draws is a jump, card to card. It plays after the time box when an act moves both (a stalk).
90 ms a cell, at most 6 s in all, then a dwell of `WalkDwellMs` and it ends by itself — no walk waits
for a Continue any more, since the map it used to stand in for is now the screen it happens on.
Instant under `--cli` (and `CliIsIdle` counts it busy until it has ended), real time under
`--record`. **What the move taught the map is revealed as the walk reaches it**: `MoveOnMap` diffs
the visit stores across `AreaVisits.Move`, and until the glyph is on a way or in a card that key is
held back from the paint.

**Seen is what an observation took in, nothing else, and only a way is seen.** An observation's
commit reaches `AreaVisits.See`: the way to a neighbouring area looked at, or a connector (door,
stair, path, climb, view). A way seen wears its letter and is drawn a shade brighter; the area at its
far end stays unknown until it is stood in. Walking through an area does not make its neighbours
seen — that was the first rule and it was wrong. `inspect map` lists `map seen-way <way>` for a way
seen and not gone by. `cli/system/map_visits.cli`.

**A way already known is walked on the map, for nothing, and is no act.** `AreaVisits.IsWayBack` — a
neighbour already stood in, or a connector (not a view) already gone by, not a door locked against the
comer, and never a step from public into private (private ground is gone back to only from within).
On such a way every verb with `Verb.MovesAlongWay` (move, open_door, the stairs, climbs, scales,
crossings, swim, follow_path) is withheld in the sealed `IsPossible` — and nothing is offered in its
place: `AreaVisits.BackReach` is every area known ways reach, fewest steps first, and
`NarrativeController.WalkTo` takes the played member to any of them on a click of its card, with no
point spent and no roll (see "Narration is played on the map" for where such a walk is stopped). An
observation of a known way says so (`NeutralNarration.KnownWay`, as a trailing sentence); the plain
way to a neighbour already stood in is not even a symbol.

This was the `backtrack` verb ("Go Back"): difficulty 2, a second map to pick the destination on
after the dice, a will's step settled on an area. It priced a walk the party had already made, and
its question-after-the-dice was a second way to be asked where to go. It is gone with all of that
(`Scene.BacktrackTo`, `AskBacktrackTo`, `Verb.Settle` for an area — `Settle` remains for a wait's
hour).

**What going back used to teach, a new way found back now teaches.** `AreaVisits.IsNewWayBack` — a
connector (never a view) the party has **not** gone by, whose far end it has already stood in: a
door, a stair, a path or a climb found to come out on known ground. `LessonContext.FindsWayBack`
carries it (set by the caller, like `Hostile`; the lesson sweep stages it on every connector, since
no swept scene has a visit behind it), and for a `MovesAlongWay` verb `Verb.ResolveLesson` puts
`WayBackLessons` **ahead of** the verb's own: `withdrawal` (enemy in sight), `nightwalking` (night),
`houseways` (private ground), then `backtrail` (a beast, by scent) before `retracing` (a person).
Ahead, because what was learned is how the place joins up, whichever door showed it. A plain
neighbour is never one — standing in an area is what makes the way to it known.

CLI: `click area <name>` walks there (panning a card off the view into it); `state` carries `walk=`.
`cli/system/walk_known_ways.cli` covers the free walk and the lesson.

### Trade happens on premises

`TradeGate.CanTrade` asks two questions: **is the player standing in one of the trader's
`NpcEntity.TradeAreaIds`?**, and is the trader not an enemy. **No introduction**: the goods are kept
somewhere — a workshop counter, a barn, a woodshed — and are not carried about, so a smith met in
the street does not sell, and a shop deals with strangers. Bartering is therefore also a way of
meeting someone, since every conversation that ends marks first contact. `request_job` instead uses
`TradeGate.IsAcquainted`: work is offered by a person, wherever met, and only to somebody known.

**`ask_to_be_led` is the bridge.** A trader met off their premises, by somebody who knows them, can
be asked to lead the way (`AskToBeLedVerb`, `AskToBeLedTree`, Easy ladder). Success raises
`NpcEntity.LeadToPremisesGranted`, and the controller calls `NarrativeController.WalkToPremises`
after the conversation — both endings, played and `--auto-dialogue`, exactly as the introduction's
hand-off. The destination is `TradeGate.NextOnPremises`: the first period, from now round the day,
at which the trader's schedule puts them on their premises; a later period is reached through
`ApplyTimePeriod`, as waiting reaches it. Not offered when that search finds nothing — and so never
under `--npc-static`, which pins everyone to one area. Its scripts run on the farm
(`--location-type farm --location-id 1`, poultry keeper in the Courtyard in the afternoon), since in
the test location everyone trades wherever they stand and so is never off their premises.

**Empty premises means trades nowhere, not everywhere.** The scene factory fills them at spawn
(`SceneFactory.TradeAt`): a town crew's `Crew.TradesAt`, a rural crew's store (`SpawnCrew(store:)`,
`Crew.Store`), the edifice entrance for a great building's keeper. A trader the factory forgets is a
seller nobody can buy from, and nothing in play says so — **`--building-audit` is what does**: every
trader must have premises and be in them at least one day period, and every store in `Scene.Stores`
(barns, fodder lofts, the farm's shed — the rural ones) must hold a trader at every day period. The
wilderness stores (woodshed, net shed, ore store) are held to the visit only; a lone woodcutter
cannot mind his shed all day.

Staffing a store and a hall from the same hands goes through **`StaffingLocks`**: each trader's one
guaranteed store visit (`EnsureVisit`) and every staffing assignment is locked, so the hall pass
cannot pull the only keeper out of the store, or a trader off the only visit they have. Staffing the
two without locks failed both checks in a few percent of locations, in opposite directions.

Most people do not trade at all — soldiers, nobles, clergy, scholars, clerks and the street poor have
no `SellTag` and no `BuysMaterials` (`NamedNpcArchetype.IsTrader` is either). A great building trades
through its keeper: the steward, a `Quartermaster`, a `Sacristan` or a `Cellarer`.

**What a trader buys is a material, not a catalogue** (`NpcBuying`, `TradeMaterial`). A fixed list
of a few items made selling a matter of luck among five hundred; each trader now names about two
materials of their trade (`BuysMaterials`: the carpenter wood and metal, the tanner hide and leather)
and takes **anything** carried that is made of them. A `TradeMaterial` is one of the eleven
`CraftMaterial`s (`ItemMaterials`, by type) or, for what has no material (only consumables), one of
five provisions read off its kinds (grain, produce, flesh, herbs, drink: `TradeMaterials.ProvisionOf`),
so the baker, the brewer and the innkeeper buy too. **An item partly of something else is bought at a
share**: units of the wanted materials over all its units (`ItemMaterials` gives every material of an
item the same units, so a thing of wood and two leathers is a third to a carpenter). The price is
the item's reference price varied ±15% per trader and item (seeded, `NpcTradeCatalog.VaryPrice`)
times the share, at least 1 coin; an item carrying the trader's own `SellTag` is taken at half its
worth (times the share), so buying off a shelf and selling it back never pays. A liquid is sold in
its vessel, as one offer, and a container holding anything else is not offered. The apprentice buys
what the master buys. `--item-audit` lists who buys each material, warns of a material nobody buys
or an item made of nothing any trader buys, and names a trader buying none or more than three.

**What a trader sells is a draw from one tag, so the tag must be the craft's shelf.** `ItemTag` has
two layers. The thirteen broad tags (`Tool` … `Pelt`) are on every tradeable item and are read by
buyers and the general dealers (merchant: `Craftware`; innkeeper and cellarer: `Foodstuff`; farmer and
reeve: `Crop`). The trade tags (`Bakery` … `Footwear`) are each one craft's, carried beside the broad
tag, and every craftsman sells from his own: the cooper `Cooperage`, the baker `Bakery`, the barber
`Surgery`, the quartermaster `Arms`. Given the broad tag, a catalogue of about five drawn from the
whole of it put relics and reading lenses on a cooper's shelf and pitchforks on a barber's. A new item
takes its trade tag when one fits; a new trader takes a trade tag, or a new one with at least five
items. `--item-audit` prints each tag's sellers and items, and marks a tag nobody sells.

The test location is the exception: there a person trades wherever their schedule takes them, because
it is a fixture and the trade scripts meet the farmer in the wood. `cli/verb/propose_to_buy/on_premises.cli`
and `off_premises.cli` exercise the real rule on the farm, whose area names are written out.

### What a price is made of

**No item writes its price.** `Item.PriceReference` is not virtual: `ItemPricing` works it out from what
the item already is, and caches it per class.

```
price = matter × craftsmanship + labour + function + rarity       (or PriceOverride)
```

| term | read from |
|---|---|
| matter | crafting materials: `ItemMaterials.Units` × the dearest material's `UnitValue` (a refined one dearer than its raw one). No material: the dearest `ItemKind`'s `KindValue`, one portion per light, two when medium, four when heavy |
| craftsmanship, labour | `Item.Craftsmanship` (Raw ×1 / Stock ×1.5+1 / Plain ×2+2 / Fine ×4+4 / Masterwork ×5+5). Defaulted by `DefaultCraftsmanship`: eaten, drunk, of no material, or raw stuff in `Crafting`/`Other` is Raw; an Aristocrat-only garment is Fine, a Pauper-only one Stock; everything else Plain |
| function | weapon level above the fist × 8, armour dice × 12, a tool's usage above 1 × 2, a container's slots × ¼ |
| rarity | `Item.Rarity`, **added** (Uncommon 5, Scarce 12, Rare 30, Precious 60), so a heavy rare thing does not run away |

Why it is a formula: crafting pays for a recipe in material units and breaking an item down gives
them back, so a price written by hand turned the smithy into a money machine (an iron bar worth 10
made seven daggers worth 20) and the saddler into a loss. Built on the same units, an item is never worth
less than what it breaks down into, and a recipe always sells for more than it costs — `--item-audit`
fails if either stops being true, and if a price runs past the cap of 90.

**To move a price, move a property, never add a number.** An item that is stock (an iron bar, flour,
ale), made by hand of raw materials (an amphora, an abacus) or finer than its kind declares
`Craftsmanship`; a spice, a gem or a relic declares `Rarity`; a diamond would be `Rarity.Precious`.
`PriceOverride` is for a worth the formula cannot see at all — a promissory note is worth its debt —
and is used once. Weight sets matter, so a price that reads wrong is often a weight label that is wrong.

### Money: a hidden base coin, and the coinages of the realms

**Every price, wage and purse is reckoned in base coins, and a base coin is never shown.** It is a
unit and not a coin: no item, chip, label or line of text names it. What a player sees is coins of a
**coinage** (`src/game/economy/`): a `CoinSystem` of 2–6 `Coin`s, each worth a whole number of base
coins, the smallest 1–5. Write a sum for the screen through a coin (`Coin.Count(n)`,
`Job.PayPhrase(system)`, the trade menu's vague scale), never as a number of base coins.

**Coinages are history, not content.** `CoinageHistory` is a post-pass of the world history, on a
stream of its own (`history-coinage`) and a fork of the world's language, so it moves nothing else
the history holds; its events are folded into `WorldHistory.Hash`, so a change to how a coinage is
named or described changes the fingerprint and every save (which is refused anyway across builds).
The imperial coinage is written by hand from the lore (`ImperialCoinage.Create`: pellet 1, scute 12,
aquila 240, ember 240, pearl 360). Coinages are **not saved**: the purse is a count per coin id
(`PartyState.Coins`), and a coin id is resolved against the regenerated world on load, failing closed.

**`Money` is the runtime's one door to it.** `MicroworldInterface.BuildSettlement` publishes the
world's coinage and the avatar's vertex; `Money.LocalSystem` is the coinage of the realm under the
avatar (vertex → region → realm), `Money.Systems` every coinage of today with the local first, and
with no world published (a headless audit, a test of an item) it is the imperial coinage alone. Read
the local coinage at the moment of paying, not when a scene is built: the party may have crossed a
border since. Foreign coin is worth `Money.ForeignRate` (0.8) of itself to a trader (`Money.WorthTo`).

Where coins are granted, and what each grants: alms and pickpocketing the local coinage's smallest
coin (pickpocketing sometimes one of the second); work one coin per job and coinage, picked by
`Job.StableHash` (FNV-1a — `string.GetHashCode` changes every process); childhood memories a coin by
`CoinRank`, named in their text through `{coin:low|middle|high}` / `{a-coin:…}` (`CoinWords`), read
against the coinage of the place the protagonist wakes in; the trade menu whatever coins the seller
asks for. `--grant-coins`, `inspect coins|coinage|trade` and `trade stage|coin|confirm` are the
script's handles (see the `verifying` skill); `--coinage-audit` reports the distributions.

### A lesson from the circumstances, not only from the act

`CircumstanceGrants` answers a different question from the verb's own grant: not "what did I just
practise?" but **"what did doing it under these conditions teach me?"** — and the conditions vary far
more than the targets do. Forcing a door is `forcing` whoever does it; forcing a door with an enemy
watching, at a difficulty well past your dice, while already wounded, is three different lessons and
none of them is about doors.

Three rules make it safe to have at all:

- **It is additional, never a replacement.** The practical lesson still lands and this is a second
  chip. Displacing the verb's grant would cost the player the craft knowledge they were going for,
  which would make every disposition read as a punishment.
- **At most one per action**, first match wins, so the ordering *is* the design: the body's condition
  outranks being watched, being watched outranks the difficulty, and the plain per-verb table at the
  bottom is what fires on an ordinary day.
- **Anatomy is not consulted here.** `ModusMentisGrantOutcome.For` refuses a lesson the body cannot
  hold and logs it, exactly as it does for a verb's own grant.

Three layers, in order: **conditional rules** (wounded, watched, illegal, private, night, at
difficulty 5), then **target rules** matched on the object's *name* — because the distinctions that
matter are content ones and not code ones, and one `DiggableGroundPointOfInterest` covers peat, a
garden bed and a grave — then the **per-verb table**, which is simply the other half of what each act
is. A miss at any layer falls through, so an unnamed object is never worse off.

The rules are `record Rule(string Id, Func<Circumstance,bool> When)` rather than lambdas returning
ids, so **the ids are data**: `AllGrantedIds` enumerates what the class can teach without executing
anything, which is what lets `--mm-reach-csv` count this as a route instead of guessing at it.

### A conversation's lesson depends on the branch and the person

`DialogueTree.AdditionalGrantedModusMentisIds(npc, resolution)` had one implementer and now has
thirteen. Begging a reeve teaches `humility` where begging a farmhand teaches `weeping`; a provocation
aimed at authority teaches `insolence` where one aimed at a peer teaches `boasting`.

**Mind the difficulty ladder when gating on it.** There are three — `Simple` (the introduction and
proposing a trade), `Easy` and `Hard` — and the latter two carry `BranchDifficulty.Raise` (2) over the
replies-only numbers they began as, because regard, attire and beauty swell the pool too. So a number
says nothing on its own: the old `Hard` reached 3 only at depth 4, and a `Difficulty >= 3` gate inside
a two-deep tree was a branch that never happened — which is exactly how `insolence`, `dramaturgy` and
`open_mindedness` were written, wired and unreachable — while today every Easy branch clears it. No
tree gates on difficulty now; key on the person or the branch instead. `--dialogue-audit` prints each tree's branch lengths; read them before choosing a gate,
or key on the person instead, which every tree can answer.

**The caught-red-handed trees are built by a factory and never registered**, so anything reading
`DialogueTreeRegistry.All` misses them — and they are the trees a thief meets most. `MmReachAudit.AllTrees`
adds them back explicitly.


### The journal, and the chronicler that writes it up

`Protagonist.Journal` is the run's story: structured `JournalEntry`s (narration, dialogue, fact,
milestone), each with day, place, area, acting member, source text, the chronicler's paragraph and a
state (raw → pending → written). Saved as plain data in `PartyState.Journal` — copied, never shared.

**Everything enters through `JournalRecorder`, at the moment it is finalised**, never where it is
generated:

| entry | taken from | so that |
|---|---|---|
| narration | `NarrativeController.Chronicle(block)`, called from each text's commit — the closure a preview part runs on its CONTINUE, the same one that hangs the node on its tree | a preview part that was reset never commits, so it never reaches the journal |
| an NPC's line | `NarrationScrollBuffer.BlockAdded` (`Speaking` blocks) — the buffer is a conversation's only, now that the narration has no scrolling text — named by the label the player knows | a generated proper name the player was never told does not leak |
| the reply picked | `DialogueTreeController.OnOptionSelected` | the options left unpicked are never recorded |
| a fact | a shown block's `OutcomeReports` with `ShowInUI`, minus bookkeeping by type (practice, grants, spent noetic points, wounds) | not `Outcome.ApplyTo`, which also runs for outcomes nobody saw. The chip text is kept for the screen; the chronicler is given the outcome's `Verbatim` (`Phrase`) — handed "Item received: Knife" it wrote it into the prose |
| a milestone | the event itself: a lesson (`PartyMember.LearnModusMentis`/`AcquireModusMentis`, party members only), a wound (`FightResolver.ApplyWound`, `WoundInflictionOutcome`), a healing, a companion joining, dying or parted with, a first visit (keyed by vertex, whatever the mental maps forget), a fight won or fled | each once, by `Key` where it could repeat |
| an event | the game's own sentence for what nothing narrates: a journey set out on (`StartPlannedTravel`), a meeting on the road (`StartTravelEncounter`), a journey given up (a fled encounter) or ended (`OnProtagonistArrived`: the lands crossed, the destination, the days); every attack in a fight, hit or miss, a fall, a bleed-out and an escape (`FightModeAdapter`) | enemies named as the player knows them (`NpcLabelResolver`), never by the fighter's generated name. A journey is its own group: it closes on arrival, before the visit opens, and is written up "on the road" |

A block no modus mentis narrated (`ModusMentis` null: a trade note, a fight's log tail) is the game
talking and is not recorded. A lesson milestone is shown but marked `Lesson` and kept from the
chronicler, which turned modus mentis names into "learning social interaction".

**Everything is recorded; the chronicler is told the events.** `ChroniclerPrompt.Item` gives lines
and facts whole; an act as what was tried and whether it worked (`NarrationBlock.Attempt`, the plain
phrase the thinking chose, kept on the entry as `Attempt`/`Succeeded`) with the first sentence of its
telling; an observation as a setting (`SCENE`, its first sentence); no thought at all, and a feeling
only to the tinted diary. An outcome with no attempt is a mind turning a goal
down before any act existed, and is left out as a thought; a refusal by a rule or as impossible
carries its attempt and reads "FAILED TO". Lines go unquoted, first sentence only. The token cap
shrinks with the notes (`ChroniclerPrompt.TokensFor`): a thin visit given 140 tokens was filled with
people and conversations that never happened. Given the narration whole, the observations (a third of
the notes, the longest) became the paragraph and the visit's events came second.

Narration is credited to whoever is being played when the block commits (`_active`): a word to a
companion is the speaker's, and what the companion then makes of it, played in their turn, is the
companion's. **A visit is the chronicler's unit**: entering the world map closes the group and its
entries turn pending, which *is* the queue — saving the entries saves it, and a quit loses nothing.

**The chronicler** (`Chronicler`, pumped every frame) writes one pending group at a time through
`LlamaServerManager.GenerateBackgroundAsync`, and applies the result on the game thread — the journal
is never touched from two threads. The gate lives in `LlamaServerManager`, not in a list of game
modes: every request is foreground unless it came through that method; a foreground request cancels a
running background one at once; a background one starts only after `Config.LLM.BackgroundQuietMs` of
foreground silence; a cancelled job returns null and is started again from the beginning, never kept
half-written. Its prompts are `ChroniclerPrompt`, kept short because llama-server only notices a
cancelled stream between batches. A written group keeps its paragraph and its milestones and drops the
entries it was written from; unwritten groups keep at most `Journal.MaxPendingSourceChars` of source.

| | |
|---|---|
| `inspect journal` | counts (`pending-groups=`, `written-groups=`, `chronicler=idle|busy|off`) and one line per entry |
| `journal dump <file>` | the journal as JSON, material for `tools/journal/` |
| `manage Journal pageup\|pagedown\|newest\|<n>` | scroll the tab |
| `wait for <secs>` | hold that long — a player reading, the quiet the chronicler waits for |
| `--no-chronicler` | record, never write up — the queue stays readable |
| `--llm-threads <n>`, `--llm-seed <n>` | measure at a player's thread count, on one narrative path |

Under `--playground` the chronicler writes a fixed `[chronicle] …` placeholder the moment a group is
queued; `cli/system/journal_capture.cli` and `journal_chronicler.cli` cover capture, the queue and the
save. **Preemption and timing need the real model** — `tools/journal/`.
