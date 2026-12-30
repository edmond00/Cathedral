# Working under `src/game/history/`

Every world carries a history: the empire's (the lore, hardcoded, the same everywhere) and its own
(generated from the seed, over its regions). Nothing in the game reads it yet except the K overlay
and the CLI; it is the source that books, chronicles and inscriptions will be written from, each one
a deliberate distortion of it (see `lore/11_texts_and_sources.md`). The books themselves now exist
as history data, and decide what can be known where (see "Books, expeditions and what a place knows").

`lore/` is the prose source of truth for the empire. `lore/EmpireLore*.cs` is that prose as objects.
When one changes, the other must follow, and `--history-audit` checks the objects.

## The shape of it

| | |
|---|---|
| `HistoricDate` | a round (360 days) in FC, with a precision: exact, circa, **unknown**. `HistoryCalendar` holds the fixed points: Foundation 0, Hatching 3579, present 4191 (612 AH, the same on every world), local history from −1000 (moved up from −2000 to keep a past readable: every round is another generation of rulers) |
| `HistoricInfo` | what history is about: `HistoricFigure`, `HistoricFaction` (and `Realm`), `Religion`, `Deity`, `Place`, `War`, `WorldInfo`. Each has a `Scope`, Empire or World |
| `HistoricEvent` | a dated, typed thing that happened, naming its infos (`Involved`) and describing itself in one neutral sentence (`Describe`). Typed where code needs to ask (`AccessionEvent`, `ImperialEvent`, `WarStartedEvent`...), `ChronicleEvent` for everything that only needs telling |
| `Chronology` | the ordered event list. Recording links the event into its infos' `Events`, **only for infos of the chronology's own scope** |
| `EmpireLore` | the lore catalogue, built once, no randomness. Fields for everything code refers to |
| `WorldHistory` | one world's result: its chronology, infos, region names, who owns each region at the present, the proscribed faiths, the hash |
| `HistorySimulation` | the engine and the one door every change to a world goes through |
| `WorldProfile` | which seeds a world gets. `GenericWorldProfile` by imperial status; the lore profiles in `worlds/LoreWorldProfiles.cs` |
| `LoreMoons` | which sky ordinals are lore worlds, their names and forced variants |

**An event has two wordings.** `Describe` is the chronicle's: present tense, terse, and part of the
history's hash, so rewording one makes every save on that world refuse to continue. `Telling.Of` is how a
person says it: past tense, whole sentences, no date, no bracket; use it for anything spoken or given to
the language model. It tells an event from its fields, and puts a sentence that is text (a
`ChronicleEvent`, a `FaithPresenceEvent`…) in the past from a table of verbs. **A new sentence whose
verb the table lacks fails `--history-audit`**: add the verb to `Telling.Verbs`, or to `Bases` for a
plural's. The audit sees a sentence with no past verb at all, not one verb left in the present beside
others, so read a new sentence's telling as well.

## Sow and sprout

A seed (`HistorySeed`) is something that must happen, sown before anyone knows how: a realm will be
founded, the empire will come, someone will die. The simulation keeps them in a queue by round (then
`Priority`, then sowing order), advances the chronology's cursor to each one's round, and asks
`CanSprout`: a seed that no longer makes sense (a war with one realm left, a death of the already dead)
is skipped and counted. A seed that sprouts changes the world through the simulation's helpers,
records events **at the current round**, and may sow more seeds **in the future**.

`PulseSeed`s are the background rhythm (war, settlement, union, breakup, faith, building, catastrophe):
they act or find nothing to act on, and always sow their next beat. `ScriptedSeed` is a lore beat: an
action at a date. Lore profiles are mostly made of these.

## The rules that keep a generated past coherent

- **Nothing is written into the past.** `Chronology.Record` throws on an event before the cursor, and
  `Sow` throws on a seed due before it. So a person invented at round R (a realm's founder) cannot
  have a birth event: their `Born` stays **unknown**, and only their death is sown. Anyone born during
  the simulation (`HistorySimulation.Birth`) has both.
- **Every change goes through `HistorySimulation`.** `SetRegion` keeps the ownership table and each
  realm's `Regions` in step, and gives a realm proclaimed with nothing (a province at the start of a
  conquest) its capital in the first region it gains. `Transfer` dissolves a realm left with nothing;
  `Kill` opens the succession. A seed that edits `Realm.Regions` directly makes the two disagree,
  which the audit names but nothing else would.
- **The empire catalogue is shared and must never be written by a world.** A world may crown an empire
  figure (Jelebanne rules the Kingdom of Belune), name one in an event, or adopt an empire faith, but
  never kill one, give one a child, marry one, or change an empire info's fields. `Kill`, `Crown`'s
  heir seeds, `Succeed`'s choice of heir and `FoundRealm`'s affiliation all check `Scope`. The
  audit fingerprints the catalogue before and after generating forty worlds.
- **Proscription is per world** (`WorldHistory.Proscribed`), never `Religion.Proscribed`, which is
  descriptive and empire-level. The Inquisition proscribing Medusosianism on Belune must not proscribe
  it on the next world generated.
- **Never identify content by a string** (the root rule). Imperial works are places whose `Builder` is
  an empire faction (`Place.IsImperialWork`), not places whose name ends in "trading post".
- **Determinism.** Two streams: `GameRng.For("history-language")` for names, `GameRng.For("history")`
  for everything else, both fresh `Random`s off the master seed. Iterate lists, never a `HashSet` or a
  `Dictionary` whose order you would then draw from. The audit generates every world twice and
  compares hashes, because Continue refuses a save whose regenerated history hashes differently.

## The viewer

With viewers on (`--view`, or `--debug` without `--hidden`) the world-selection screen opens the
**world history viewer** (`src/debug/WorldHistoryWindow.cs`): tabs for an overview, the chronology
(filters by era and kind, can merge the empire's own events), realms, figures, faiths, places, wars,
regions and the empire's lore, each a searchable list with a details pane whose linked entries jump
to their own tab on a double-click. It follows the chosen moon, then the run's world once one exists.

The chosen moon's history is built **before** the moon is taken, by `WorldHistoryPreview`: headless,
off the main thread, cached by seed. That is only safe because generation takes its seed as a
parameter and draws through `GameRng.ForWorld`, which reseeds nothing global; `HeadlessWorld` does the
same. Never make either reach for `GameRng.For` or `Reseed` again: a preview would then race the game
for the master seed. `cli/system/world_history_viewer.cli` checks that the previewed history is the
one the run gets (`preview=match`); under the CLI the preview is built even with no window, so the
check runs in the suite.

## Faiths: open, hidden, gone

`WorldHistory.Religions` is every faith that ever reached the world; `Presence` says how each lives
**now**: `Open`, `Clandestine` (a hidden sect) or `Extinct`. `Proscribed` is separate: who has banned
it, not whether anyone still keeps it. Change any of the three only through the simulation
(`Adopt`, `Smuggle`, `Proscribe`, `Surface`, `DieOut`), which keep them consistent.

- **Proscription drives a faith underground** (or, by chance, ends it): the Inquisition, or the
  strongest realm banning a faith no realm keeps.
- **Any empire faith can reach any world the empire touched, in hiding.** Each first contact sows a
  few `ClandestineArrivalSeed`s before the Hatching, carried by a flavoured story (a book in a
  sailor's kit, an exile preaching at night, a palimpsest's lower text, a red thread on a door...).
  Faiths forbidden at that date (`Religion.ForbiddenSince`) travel most.
- **`Religion.ClandestineAbroad`** marks the empire faiths that may be open only on their own lore
  world (Medusosianism on Belune, the Fallen God on Oox's worlds, Beatildism on New Varam, the Last
  Empress on Golden Avoria; the Far Lore, the Rede cult and the Stillness nowhere).
  `WorldProfile.MayHoldOpenly` is the one question, and `Adopt` obeys it: adopting such a faith
  elsewhere smuggles it as a hidden sect instead. The audit fails any faith open where it may not be.
- `ClandestinePulseSeed` is a hidden sect's life: it spreads, is found out (martyrs, sometimes the
  end), dies out, or surfaces, which needs a realm, a world that allows it, and no imperial
  province watching.

## Organisations

`Organisation` (a `HistoricFaction`) is everything organised that is not a realm: knightly orders,
craft, merchant and miners' guilds, monastic orders, colleges, healers, bards, hunters' lodges,
mercenary and pirate companies, thieves and assassins, secret societies, and **imperial branches**.
Each has a home region, maybe a patron realm, a faith it serves, an empire counterpart it is a branch,
cell or heir of, and a `Clandestine` flag.

- `OrganisationPulseSeed` founds one when the world can carry it (guilds need towns, pirates a coast,
  knights a realm worth serving, a secret society often a hidden faith), up to a cap of a fifth of the
  regions. Names come from `OrganisationGenerator`, several templates per kind.
- `OrganisationLifePulseSeed`: a new master of its home charters it, bans it or breaks it up; an order
  whose faith is banned goes underground, whose faith is gone ends; it spreads, splits (over a
  quarrel that fits its kind), is absorbed, comes out of hiding, or dwindles with age.
- The empire brings **branches** (`ImperialBranchSeed`: IISTG factor-houses, Plebeian courts, Knights'
  chapters, Inquisition tribunals) and **hidden cells** (`ClandestineCellSeed`: Ticklers, Beatildist
  wells, Far Lodges, Red Tribunal remnants, the Wakeful). The Inquisition's arrival is a crackdown
  (`Crackdown.Apply`). A branch is **exempt from the life pulse while the empire stands**: its fate is
  the empire's, not a local master's.
- **After the Hatching**, every branch becomes a local faction or ends (`BranchAfterHatchingSeed`: a
  Knights' chapter becomes the Stranded Knights or the Order of the Last Ship, a tribunal the Grey
  Brotherhood or a lynching, a factor-house the Guild of the Rusting Hulls...). The successor
  **keeps the institution as its `ImperialCounterpart`**, which is its lineage. Every hidden cell
  either goes its own way under its own name or dwindles (`CellAfterHatchingSeed`). The audit fails
  any branch still standing at the present, and fails if no branch on the sampled held worlds ever
  survives as a faction of its own; it prints what became of each on three worlds.
- Lore worlds found their own (`LoreWorldProfile.OrganisationBeat`): the Physicians of the Springs,
  the Salt Brothers, the Wells of New Varam, the Priests of the Pit...

## The moon box

The world-selection box reads the chosen moon's history, built in the background by
`WorldHistoryPreview` the moment the moon is chosen (always, not only with viewers): its relation to
the empire (`WorldHistory.EmpireRelation`), and how many realms, faiths and factions stand today, with
the hidden ones counted apart. `inspect world-preview` carries the same values for scripts.

## Regenerated, never saved

Like the terrain, a history is a pure function of the seed, rebuilt by `GenerateWorld` on New and on
Continue. The save stores only `HistoryHash`; `TryContinueSavedRun` refuses a mismatch, which can only
mean the generator lost its determinism. Generation takes 50 to 550 ms.

## Balance

Two opposed pressures keep the map at the lore's post-imperial shape (realms and free cities, neither
one crown over a world nor one per region), and the audit fails outside three to half-the-regions
standing realms:

- **Consolidation**: conquest takes border land and swallows beaten small realms; marriage unites
  neighbours; free land goes to neighbours. When the world is **crowded** (more than a quarter as many
  realms as regions) routine breakaways and new foundations hold back.
- **Fragmentation**: `BreakupPulseSeed` presses on the largest realm once it passes a sixth of the
  world; contested successions split; unions that would build a great realm do not happen.

The imperial province is exempt from both while the empire stands (its revolts are `RevoltPulseSeed`'s),
and the Stranding's breakup is `forced`, because a stranded province comes apart however crowded the
map already is.

## Lore worlds

`LoreMoons.Named` puts 27 lore worlds on fixed sky ordinals, all at 20 or above, since scripts name the
first moons (Armoth, Belavel). `SkyMoons.Name` and `WorldVariants.ForSeed` both consult it, so a lore
moon shows its lore name in the moon box and is forced to the terrain the lore describes (the
climate variants carry the lore's deserts and ice: Golden Avoria is Arid, Green Avoria Tropical,
Zuilkansia Tabular, New Varam Glacial, Nadirine Polar). Eleven more moons are
Oox's unnamed worlds and twenty-one Fogun's, chosen by a fixed hash, keeping their sky names. **Moving
an ordinal re-rolls that moon and invalidates saves on it.**

A lore profile keeps the generic native past and replaces the imperial chapter with the lore's dates,
people and places. The audit fails any `ScriptedSeed` that did not sprout, which is how a beat sown
past the present, or one whose world was not in the state it expected, gets noticed.

## Adding to it

- **A new seed**: a class in `engine/seeds/`, changing the world only through `HistorySimulation`,
  guarded by `CanSprout`. Sow it from a profile or from another seed.
- **A new lore world**: an info in `EmpireLore.BuildWorlds`, an entry in `LoreMoons.Named` (a free
  ordinal of 20 or more), a profile. Run `--history-audit`.
- **A new event type**: only if code needs to ask about it; otherwise it is a `ChronicleEvent`.
- **A new place kind**: a `PlaceKind`, its category in `PlaceSites.CategoryOf` and its ground in
  `PlaceSites.Fits`, a location key in `SettlementSprawl.LocationKeyOf`, a glyph in
  `BiomeDatabase.SettledGlyphs`, and a programme in `HistoricSceneFactory`. `--history-audit` fails a
  place standing where its kind may not.

## History on the map

Every world place stands on a **vertex** (`Place.Vertex`), picked when it is founded by
`PlaceSites.PickSite` among its region's cells of the right ground: urban places (citadel, port,
palace, imperial school) on plain, mountain or the steppes, never jungle or snowfield, ports and
commanderies by water; rural ones (castle, fortress, temples, commandery) on livable ground; isolated
ones (monastery, mine, sanctuary, burial field, pyramid, and every ruin) where their kind belongs. A
kind no cell of the region can host is not drawn at all (`DrawPlaceKind`'s filter), and
`HistorySimulation.NewPlace` falls back to the owner's other regions, then to any.

**Castles are sown, not drawn**: `RealmFoundationSeed` sows a `CastleSeed` for every realm that rises
on free land (the initial founders and later free-land foundings — never a split or a revolt), and the
seed re-sows itself until a livable cell is free. The audit holds every such realm that lived twenty
years to having one.

**The sprawl is a second pass, after history and before play** (`SettlementSprawl`, run from
`MicroworldInterface.BuildSettlement`): every standing place takes its own cell; urban places sprawl
one to three city cells, and from those and from every rural place the farmland grows outward one to
three cells per ring over two or three rings, a third of the outer cells turning into a settlement or
stock instead. What grows where is `SettlementTable` (the location table): one column per livable
biome. A ruin does not sprawl, and **no sprawl crosses a border**: a cell is taken only if its region is held by the realm holding the place (`realmAt`). Free space within the realm is the only limit, the biome under a location never changes, and
forest is not livable. `WorldVariant.SettlementDensity` scales the branching.

**A factory finds its place by its vertex.** `WorldSites` publishes the map, the history and the biome
lookup; `HistoricSceneFactory` names a castle "the castle of Varsk" from it, `RuinSceneFactory` says
what a ruin was, `CitySceneFactory` names its streets after the place it grew round, and every
settled factory builds in the material of the ground it stands on. With no world published (the
audits), each falls back to a generic place of its kind. `SettledSceneFactories` is the one list of
location key to factory, read by the launcher and every audit.

## Books, expeditions and what a place knows

What can be known at a location is what its **books** tell. `HistoryKnowledge.Query(world, where,
maxDepth = 2)` takes a node (`KnowledgeWhere`: the world, a realm, a region, a place), collects every
book held there **or under it** (a realm's regions are the ones it holds today; unclaimed regions
belong to the world alone), and returns every event those books tell, and those the books they cite
tell, down to `maxDepth` books from the shelf, each `KnownEvent` with its `Provenance`: the holding,
the chain of books, and the teller's reference (stance, distortion). It runs on demand: the history is
regenerated on every New and Continue, so a stored answer would only be the same pass made earlier.

- **WHERE, not scope.** `HistoricEvent.Where` (`EventWhere`: place, region, realm or world) says where
  on the world an event happened, **stamped once in `HistorySimulation.Record`** by `WhereRules`, a
  rule per event type that may read the event's fields (a death is its ruler's realm's, or the whole
  world's when that realm holds half of it or is the province). Never compute it afterwards: a
  realm's regions and the ownership table are the present's. `Scope` is unchanged and still means
  whose catalogue; empire events have no WHERE and reach a world only through books.
  `WorldHistory.Index` keeps the events by WHERE as they are recorded.
- **Books** (`Book`, `Books.cs`): an author, a date, a place, a `BookKind` and `References`, each to an
  event or an earlier book, with a `Stance` and maybe a `Distortion` (a shifted date, blame laid
  elsewhere, a death recast, the book's own version). The true event is always the one referred to;
  nothing is invented. A kind is a **class** (`BookKinds.cs`, like `PoiKinds`): what it may cite, how
  many, where it is written, how it reads its subject. Kinds that are not `Generated` exist for the
  empire's library only.
- **The empire's library is handwritten** (`lore/EmpireLore.Books.cs`, mirrored by the table in
  `lore/11_texts_and_sources.md` section 6): the lore's named texts, their versions from section 4.
  Change one, change the other.
- **A world's own authors** are written by `BookPulseSeed`: a house of letters (a court, a cloister, a
  school) gets a book from someone living there, an expeditioner of the region, or a new writer. An
  author may cite an event whose WHERE is a place, region or realm they had lived in by then (the
  realm that held the region **while they lived there**, `Residence.Realm`), or the whole world; and
  any earlier book held anywhere on the world (`AuthorReach`, `BookWriter`). Their stance follows
  their allegiance against the event's sides, and the kind; a partisan may distort.
- **Residences** are given to authors and expeditioners only (`HistorySimulation.Settle`, a
  `ResidenceEvent`), never to an empire figure. Settling somewhere brings the person's books (written
  or carried) along: a book is then held there too.
- **Books are never lost** (`WorldHistory.Holdings` only grows); one holding per book per place, or
  per region for a landing where nothing stood.
- **Expeditions** (`Expedition`, `ExpeditionSeeds.cs`): the first contact lands the first one, and
  `ExpeditionPulseSeed` brings more until the Hatching (every 15 to 45 rounds to a held world, 40 to
  140 to a visited one; none to an unvisited one). The crew are world figures born in the empire, who
  settle where they land and may move on; the cargo is up to three empire books already written,
  those suiting the errand likelier. Their books land in the arrival region (at the landing place if
  one stood) and follow any crew who move.
- **Lore worlds may write their voyages** (`WorldProfile.HandwrittenExpeditions`, `Voyage` in
  `LoreWorldProfiles.cs`): Belune (Josu Exculato, Barnoix, the first mission, the springs, the
  Sanatorium ship, Bemakor's escort, the grey ships) and New Varam (Gereston Bolish, the refugees of
  the Wells), then the pulse takes over. A named lore leader stays an empire figure and gets no life
  on the world; the crew always do. Books the lore wrote on a lore world (Josu's journal, the Descent,
  the Northern Letters) are held there from their date (`WrittenHere`). The other lore worlds use the
  pulse.

- **The library draws from its own stream.** Book and expedition seeds are `ILibrarySeed`s and sprout
  inside `HistorySimulation.Library()`, which switches `Rng` to the `history-library` stream and
  `Names` to a fork of the world's language (same sounds, names drawn apart, never one the world
  gave); a figure made there dies on that stream too. So adding books changed nothing else: every
  realm, war, place and name is drawn as before, and so is the terrain sprawled from them. Keep it
  so: anything a library seed does must be drawn inside `Library()`, and no seed of the world's
  own may read the library (authors, holdings, expeditions) as a reason to draw differently. The
  world-variant audit's floors sit close enough to some worlds that a reshuffled history fails them.

`--history-audit` checks all of it (see the `audits` skill): who may cite what, nothing cited or
carried before it existed, the filter against itself, every generated kind produced somewhere.

## Art: what a place shows of its history

**A settled place's art shows what its region's books tell, and nothing else.** `ArtKnowledge.InRegion`
is the history filter of the section above, asked at a region (`KnowledgeWhere.InRegion`): every event
any book of the region tells, each with the **stance** of the nearest book that tells it (its
provenance) and that book's distortion if any, then the people, houses, faiths, realms and places
those events involve (the first named takes the event's stance, the rest are neutral). A region no
book reached has no art at all. It is cached per world and region.

- **A subject holds several images, by stance** (`Iconography`, a `Depiction(Stance, Scene)` list on
  `HistoricEvent.Iconography` and `HistoricInfo.Iconography`). The lore's are written by hand in
  `lore/14_iconography.md` and drafted into `EmpireLore.Iconography.cs` by
  `tools/lore/draft_iconography.py` (`--check` says whether the file is current); a generated world's
  are made from templates the first time they are asked for (`IconographyTemplates`, seeded from the
  subject's key, so the same in every run): praise, blame, grief, scorn and two neutral, per
  `SubjectKind`. `Iconography.Choose` takes the image of the knowing book's stance, else a neutral one.
  A chronicle entry says what kind of subject it is with `DepictedAs`; everything else is read off its type.
  One named by a sentence ("Josu reaches Belune") is given the title its art bears (`ArtTitle`, the
  lore file's Titles table), since a piece is named "Fresco of <title>". The images use the game's
  own words (eggmoon, ember, spirit): `--forbidden-words-audit` scans the minds' personas, not these.
- **A subject's key is its place in its list** (`Iconography.KeyOf`: `e.e3` the empire's fourth event,
  `w.f12` the world's thirteenth figure, `w.g2` a world-scope faith). That is what an iconography
  mind's id holds, and it is why the lists must stay deterministic: the history is regenerated, never
  saved, and a save holds only the id. `Continue` refuses a save whose iconography no longer resolves.
- **The pieces** are `ArtPiecePointOfInterest`s (`src/game/scene/ArtPoiKinds.cs`), one type per
  medium: fresco, painting, marble, tapestry, print, ink drawing and stained glass indoors; bronze,
  stone, mosaic, bas-relief and the altar outdoors. A sculpture shows a person, a realm, a faith, a crowning, a
  death, but not a battle, a war, a conquest, a calamity, a ruin or a place; an **altar** shows only
  what is of a faith (`Iconography.IsOfFaith`, by type: a faith, what happened to one, a holy place, a
  monastic order); the rest show anything (`ArtMedia.Shows`). `ArtPlacement` lays none to two in each area of a settled place that suits art
  (halls, chapels, galleries, libraries, taverns, squares, gates, a house's room now and then; any
  area of a ruin, weathered and broken), on a generator seeded from the location and added to what
  the factory placed, so the factory's own draws are unchanged and two pieces of a place never show
  the same subject. Farms and herds have none (`SceneFactory.PlacesArt`).
- **An art site is filled first** (`ArtSites`): a village's square and its offering path, a temple
  quarter's street, a holy place's forecourt and sanctum. The factory stands a worn stone there, with
  what lies at its foot, its senses and its lessons, and `ArtPlacement.SettleSites` puts a piece in its
  place on a generator of its own: an altar where an unshown subject of a faith is known, else another
  medium of the open air, else the stone stays. The piece takes the items, and an altar the senses and
  the lessons too. These were a stone cross and shrines with no history. The furniture of a rite is an
  `OfferingTablePointOfInterest`, which shows nothing.
- **Examining a piece teaches the iconography of its subject; contemplating it teaches the lore of
  its medium.** The first is `IconographyModusMentis`, one mind per subject, filled at run time and
  so outside the registry. **It is neutral whatever the piece's stance**: the image slants, the mind
  does not, and an opinion is learnt from people only (below). The second is one of the twelve
  `*LoreModusMentis` (`ArtLoreModiMentis.cs`). The generic mind of images is **Iconology**.
- **An event with no name must be given one** (`HistoricEvent.ArtTitle`): a chronicle entry that is a
  sentence alone is recorded with `HistorySimulation.ChronicleKnownAs(name, …)`, since the name
  stands after "of" in a mind's ("Providence of the Hard Cold of Yr"). `--art-audit` fails one without.

## Opinions: what the people of a place hold of its history

**The books decide both what is known in a region and what may be thought of it.** `Opinions.InRegion`
is every way the region's books take each event they tell, one `HistoricOpinion` an event and stance
(neutral is no opinion). Where `ArtKnowledge` gives an event the nearest book's stance, this gives
them all, so two neighbours may disagree. For it to say anything **every kind of event must be told
with every stance somewhere**: four partisan book kinds and a cartulary are written for that, and
`BookWriter` reads an author's stance off who their enemies are. `--history-audit` counts opinions by
kind and stance and how many have a related one beside them.

**`NpcHistory`** gives each human of a place one to four of them (priests and nobles 3 to 4, burghers
and soldiers 2 to 3, the rest 1 or 2), one an event, drawn from the region the party stands in and
leaning by walk of life (a soldier's battles, a priest's faiths, a noble's crowns), on a generator of
its own so that no other draw of the person moves. They are `HistoricalModusMentis` in the person's
memory; the player learns them by asking (see "Hidden acts, and the minds of history" in
`src/game/CLAUDE.md`). Of the opinions a region holds about half have a related one in the region, so
a mind of history often has to be carried elsewhere before it finds anybody to ask.

`--art-audit` builds sample worlds whole (terrain, history, the settled map), publishes them as the
game does, builds their settled places and checks every piece: shown only where a book of its region
tells it, in a medium that may show it, no subject twice in a place, the same art on a second build,
an iconography that resolves from its id alone, and every lore subject an empire book tells with an
image written by hand. It also makes every opinion and iconography the sampled regions can teach and
holds each to the rules of a mind, and draws people of every walk of life to check that they hold
only what their region's books tell. With a path it writes the stats and examples as JSON.
