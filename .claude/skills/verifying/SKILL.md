---
name: verifying
description: Drive and test the game from a script: the --cli driver, the reproducibility flags, the command vocabulary, forcing outcomes with --debug, the test suite layout and the cli/ ranges, extending the CLI for a new feature, and adding a debug flag when a feature is hard to reach. Use whenever writing or running a .cli script, adding a debug flag, verifying a change by running the game, or asking how to reach a phase, verb or object from a cold start.
---

# Verifying a change

The game is an OpenGL app driven by mouse clicks, so "run it and see" is not something an
automated agent can do directly. Use **`--cli`**: the game still opens its window and renders
normally, but it also accepts commands on stdin and can print any screen back as text.

Everything the driver prints is prefixed `[cli]`, so filter with `grep '^\[cli\]'` to separate it
from the game's (very chatty) diagnostic logging on the same stdout.

> Two rules from the root `CLAUDE.md` bear repeating here, because they bite hardest in scripts:
> **never write `new Random()`** (it makes `--seed` a lie), and **name things, never coordinates**.

### The flags that make a run reproducible

| Flag | Why you want it when testing |
|---|---|
| `--cli` | Drive from stdin, observe as text. |
| `--cli-script <file>` | Run a command script at startup (implies `--cli`). |
| `--cli-timeout <secs>` | Hard limit before the run closes itself. **Always pass this** — without it a script that never reaches `quit` hangs forever. |
| `--playground` | Replaces every LLM call with instant placeholder text. No model, no server, no waiting. |
| `--seed <n>` | Fixes the master RNG so the run is repeatable — world, spawn, dice, the starting kit, and every choice `--playground` stands in for. Two runs with the same seed produce byte-identical `[cli]` output; only LLM text (which carries no seed) is exempt. **It also skips the world-selection screen**: a new run normally picks its world by clicking a moon out of the sky, and this flag has already named one, so `click menu New` goes straight to `ProtagonistCreation` as it always did. A script testing that screen must therefore run *without* `--seed` — see `cli/system/world_selection.cli`, which is still reproducible because the sky is drawn from a constant. |
| `--skip-childhood` | Skips the childhood + get-up phases and fills starting skills/items randomly — from the master seed, so the same seed gives the same kit. |
| `--debug` | Lets `strategy` force action outcomes. Under `--cli` it never prompts — see below. |
| `--start-at <name>` | Spawns the protagonist on the first biome or location matching `<name>` (`village`, `farm`, `wheat field`, `castle`, `cave`…). Without it you get wherever the seed puts you, which is usually plain or forest — testing anything village-specific otherwise means hunting for a lucky seed.  It searches the spawn candidates first and then any land, so a climate biome (`desert`, `glacier`, `sea ice`…) is reachable even in a world whose temperate ground outranks it as a waking place — pair it with `--world-variant arid` or the like so there is one to find. |
| `--start-area <name>` | Opens narration in the first area of the location whose name matches `<name>` (`pigsty`, `smithy`, `hall`…). `--start-at` picks the location, this picks the room. Without it you arrive in whichever area the factory built first — a farm's courtyard — and reaching any other one costs a look, a thought and a means **per step** the first time, and a roll (a way once taken is walked for nothing). It also moves the way out: the exit glyph joins the map at the area the place is entered by. Anything that lives in one room (a pigsty's pigs, a smithy's anvil) is otherwise a long walk away. Inert when the location has no such area, so it can be left on across a multi-location run. |
| `--observe-only <name>` | Narrows which element `click observe <kind>` lands on. Every anonymous symbol on a card is one element already paired with the mind that would look at it, and a click on a kind takes the first of that kind — with this flag, the first matching `<name>`. Whole words match before substrings (`pig` means the pig, not the Orchard–Pigsty Track), and where nothing of the clicked kind matches the click lands on the first of the kind as if the flag were absent — **silently**: unlike the other narrowing flags this one records no `DebugFlagAudit` miss, since a run that pins "brewer" must still be able to look at a way. **A script has a second, sharper tool**: `click observe "<name>"` names the element itself, whatever kind it is, so most scripts name the thing at the click and keep this flag only as a belt for the run. The `observe <name\|none>` command sets the same switch mid-run. It is read by the script driver only: a click by hand is on one symbol and is not narrowed. |
| `--no-encounters` | Suppresses random travel encounters. **Pass this in every script that travels.** An encounter puts the game in `EncounterPrompt`, where a script waiting for `LocationInteraction` sits until its timeout and reports a failure that has nothing to do with what it was testing. |
| `--allow-reentry` | Lets a world-map click on the vertex the avatar already stands on enter that location. **The game refuses it** — arriving somewhere already opens it (`OnProtagonistArrived` starts the interaction itself), so that click is only ever a way back into the place just walked out of, and a visit is meant to cost a journey. `travel here` is exactly that click, and the spawn vertex is the only one a script can name from a cold start, so **`run_tests.sh` passes this on every script** — you do not put it in a `# FLAGS:` header. |
| `--period <name>` | Pins the arrival time of day (`dawn`…`night`) instead of the location's own arrival hour. Every location opens at a fixed daytime period hashed from its id (`SceneFactory.ArrivalPeriodFor`) — never night — so anything period-gated needs this: every building's entry door shuts at `night`, which no arrival reaches otherwise. The dice draw the old random period used is still made and discarded, so seeded rolls did not move. |
| `--fill-party` | Fills the companion roster to its heart-derived ceiling (`max_companions`) right after the childhood phase, with NPCs generated from random archetypes — the **last** slot a beast, every slot before it a human. Recruiting even one companion in play takes a conversation and a check (or an appease *and* a tame), which is a long approach for anything that just needs a populated party. Every member enters a place at its entry area with a token of their own; `click member <name>` plays one, and each has their own area, pool and trees (`inspect party`). Note the ceiling is the *heart* score, and a script stands on a heart of 1 (the runner's `--organs all=1`) — so a plain script gets one beast and nothing else. For humans too, raise the heart first: `--organs heart=5` (the creation screen's points now come from the people's five region pools, and the trunk's may not stretch that far). |
| `--start-fight <creature>` | Drops straight into a fight on reaching the world map (`wolf`, `bear`, `bandit`, `brigand`, and the climate beasts `lion`, `hyena`, `jaguar`, `tiger`, `puma`, `snow leopard`, `white bear`, `white wolf`, and the great reptiles `crocodile`, `giant monitor`, `horned lizard`, `cave lizard`, `carnotaurus`, `stegosaurus`, `triceratops`, `ankylosaurus`). **The only way a script can reach fight mode at all** — the real routes in are a random travel encounter (which every script disables with `--no-encounters`, precisely because it fires unpredictably) and provoking a location NPC through a conversation and a check. |
| `--encounter-on-arrival <creature>` | Forces a travel encounter on the **final step** of the next journey, once. `--start-fight` reaches a fight with no journey under it and a random roll almost always fires mid-path; this reaches the third case, and it is the one that broke. The last step raises `ProtagonistSteppedToVertex` and `ProtagonistArrivedAtLocation` from **one** `UpdateMovement` call and clears the path between them, so the fight begins with the arrival already announced and nothing left to walk. Honoured **ahead of** `--no-encounters`, so a script can suppress the random rolls and still stage this one. |
| `--encounter-mid-journey <creature>` | Forces a travel encounter on the first step of the next journey that is **not** its last, once — the third staged branch beside `--encounter-on-arrival` and `--start-fight`, and the one every player meets: winning it resumes a walk with path left. Needs a journey of two steps or more (`travel port` at seed 42). Honoured ahead of `--no-encounters`. Under `--playground` the rest of the walk is walked within a frame, so assert it with `inspect overlay`'s `overlay-entry Traveling` line, not a `wait mode Traveling` — see `cli/system/fight_victory_travel_midway.cli`. |
| `--grant-mm <id[:lvl][,id[:lvl]…]>` | Grants the named modi mentis, each at its own level (default 1), after character creation; the older `a,b:3` still means every id at level 3. Fighting skills are gated behind their modi mentis, so this is what makes a given skill reachable — and since a **buff's cost falls as its level rises**, it is also how you exercise both ends of that curve. Unknown ids are reported on stderr. An iconography is granted by its id (`iconography:e.e269#0`, `iconography:w.e3928#4`: the subject's key, `#`, the image), which resolves against the world's history and is reported unknown where the world has no such subject. |
| `--organs <part\|organ\|body part\|all>=<n>[,…]` | Sets organ part scores the moment the protagonist is built (before `--weapons` and `--grant-item` hand anything out, since what is acquired is placed by the arms) and again when creation is accepted, ignoring the creation point budget — before memory, noetic points and humor queues are derived from them. Given twice, the second is applied after the first. The scores are otherwise the body the creation screen opens on: **every organ at 0**, the people's pools whole for the player to place. So **`run_tests.sh` passes `--organs all=1` ahead of every script's own flags**: a script stands on every organ at 1, and its own `--organs` goes over that. Run by hand without it, a script stands on a body of zeros (female, no heart, no companion). Applied in the protagonist's constructor before the name is drawn, so the name is for the sex the flag sets; a species chosen over the sky opens the body again, bare, until acceptance. An unknown id prints every valid one. |
| `--humors <humor>[,…]` / `--humors <queue>=<humor>,…` | Fills humor queues (paunch, hepar, spleen, pulmones; bare names fill all four, named queues override) with the given humors, after creation rebuilds them. What makes the dice humor layer testable: which humor sits at a queue's tail decides which dice it can change, and that is otherwise rolled. `--black-bile` remains the starvation-specific form. |
| `--spawn-beast <name>` | Puts a beast (`wolf`, `boar`, `bear`, `black bear`, `stray dog`, `fox`, `cat`, and the climate beasts `lion`, `hyena`, `jaguar`, `tiger`, `puma`, `warthog`, `snow leopard`, `white bear`, `white wolf`, and the great reptiles — `crocodile`, `giant monitor`, `horned lizard`, `cave lizard`, `carnotaurus`, `stegosaurus`, `triceratops`, `ankylosaurus`) in the **opening area** of every scene, at every period, flagged an enemy by the same first-contact pass that flags a rolled one. An enemy where the visit opens **confronts the party at once**: only it can be looked at, and the way out is RUNAWAY — which is what a script about a beast wants, and what any other script must avoid. Everything a script does *to* a beast — appease, tame, track — starts with one being where the script opens, and no factory guarantees that: a wolf is rolled 10–20% of the time, a boar 25–40%, and whichever is rolled then roams between areas with the hour. Follows `--start-area`, since it spawns into whichever area narration opens in. |
| `--goal-only <verb-id>` | Names the act a thought comes to. A click on a `?` otherwise takes that mind's best-fitting offer — deterministic, no draw — so a script meaning to `appease` a beast and then `tame` it would get whichever the mind is most drawn to. With the pin, `click think` takes the `?` of the mind that would think of that verb, and the thought is of it: that mind's own offer, else another mind's offer of the verb, else any act of that verb the element affords and that is not on the tree yet, thought of by the clicked mind all the same. The CLI's `goal` command sets the same switch, which is what a script that needs two different goals in one run should use. When the element affords no such act the mind's best offer is taken and the miss goes through `DebugFlagAudit`. |
| `--means-only <mm-id>` | Names the **means** that stands beside a thought — the action modus mentis asked to carry the act out. A thought otherwise leaves its three best-fitted means; with the pin that one stands first and the best-fitted others after it, so a bare `click means` asks it and a refusal still leaves another to ask. The coded rules still answer: **examining is refused by any action modus mentis without the Observation function**, so a script that means to examine grants one and pins it (`--grant-mm woodcraft --means-only woodcraft`). The CLI's `means` command sets the same switch. A modus mentis the member does not hold as an action mind is a miss, through `DebugFlagAudit`. |
| `--no-chronicler` | The journal records as usual, but no background session writes it up: closed visits stay pending, so the queue and its save can be read (`cli/system/journal_capture.cli`), and a real-model run can be timed without it (`tools/journal/latency.cli`). |
| `--llm-threads <n>` / `--llm-seed <n>` | Real-model runs only: llama-server's `-t` for this run over the saved setting, and a sampler seed on every request so two runs of one script take the same narrative path. What `tools/journal/` measures latency with. |
| `--refuse-focus` | Makes the mind paired with a symbol turn from what it is asked to look at. The refusal is a text and costs its point, and **it is final for the visit**: the symbol stays on its card spent and greyed, `regions` lists it as `refused observe … (disabled) by <mind>`, and a second click reports that the mind turned from it already. `--playground` without `--fit` takes every step asked, so this is how a script reaches the branch; the script command `refuse-focus on|off` turns it on for one look. No effect in the two opening phases or on a speaking mind asked about a person (it never turns from one). |
| `--scene-observation` | Lets the scene box open by itself under `--cli`: the area's picture and a free look at the whole place, the first time a member stands in an area at an hour (arrival, a new area, a new period, the get-up). Off under `--cli` otherwise, so no other script has one more box to press through on arrival. `advance` presses it away like any preview, and `wait` holds until it is up — a script that wants to read it after a walk or a result `wait`s rather than `advance`s. `inspect scene`, `point scene`; `cli/system/scene_observation.cli`, `scene_observation_getup.cli`. |
| `--voice` | The minds speak under `--cli`, whatever the Settings VOICE switch says: each text a mind writes is read aloud a clause at a time as it streams, and the box writes it at the voice's pace (see "The voice" in `src/game/CLAUDE.md`). Off under `--cli` and `--record` otherwise, where texts are written at once; on in play. Needs `models/voice/` (`tools/linux/fetch-assets.sh --voice`). `--no-voice` turns it off in play. Under the runner's `--silent` no device opens and the voice is timed on a clock of its own. `inspect voice`, `wait hold`; `cli/system/voice_paces_text.cli`. `--voice-threads <n>` sets the threads a voice is read on, `--voice-inner <x>` how strong the shared inner-voice bus is (`Config.Voice.Inner`, 0 to 3, 1.5 by default and times each mind's `Inward`; 0 as first made); neither changes what a script can assert. |
| `--picture-reveal` | Draws a box's picture (a place's, a mind's) step by step under `--cli`, as a player sees it, instead of whole at once. What a script about the reveal itself needs: the text waits for the picture, and the rest of the picture is drawn twice as fast once the text under it is ready (`inspect picture` → `revealed=`, `hastened=`). The text is still written at once, but only as far as each picture allows, so a mind's box in a conversation, which closes by itself, stays up long enough to be read (`wait hold 0.2` after `click mind`; `cli/system/dialogue_ask_minds.cli`). Pair it with `--voice` to give the first clause a voice to be made; `cli/system/picture_haste.cli`. |
| `--refuse-means <n>` | The first `n` means asked to carry an act out answer "unwilling" (only those a refusal is left to: a means a coded rule bars refuses anyway, and one a rule makes eager or forbids to refuse is not counted). The playground otherwise takes every means asked as willing, so an action modus mentis's refusal is unreachable from a script without it or `--fit`. A refused means leaves a refusal node and its `⟐` is gone; it is not asked again, and the next `click means` asks the next one beside the thought. |
| `--willingness <eager\|willing\|reluctant>` | A means that takes an act on takes it this way instead of as the fit says (`--refuse-means` and the coded rules answer first). An action's difficulty is the verb's base plus −1 / 0 / +1 for it, and **difficulty 0 rolls no dice and succeeds**, so this is how a script reaches both ends: `eager` takes a difficulty-1 act to 0 (`cli/system/difficulty_zero_eager.cli`), `reluctant` raises a difficulty-0 act to 1 so it can fail — every base-0 verb's `fail.cli` runs with it. |
| `--fit` | Under `--playground`, lets the fit decide as it does in play: a mind may turn from a thing, an act its best mind would not think of is not offered, a means may be unwilling or reluctant, an implement beyond the hand is refused. Without it the playground takes every step asked — which mind stands on which symbol is the fit's either way, and so is every coded rule — so a script's course does not hang on which minds a seed dealt. Pass it in a script that is *about* a refusal the tables make. |
| `--penalty-only <kind>` | Narrows a failed act's penalty draw to one kind: `wound`, `get_lost`, `waste_time` or `lose_focus`. Every failure costs something now — one entry is drawn uniformly from a table of one to seven — so a script that means to see the way lost, the hour wasted or a noetic point gone is otherwise asserting on a coin flip. **It also changes what your `fail.cli` does next**: a failed `move`, `follow_path`, `track`, `stalk` or `voyage_toward` may lose the way, and the `click continue` that closes the result box then leaves the location; a failed climb, swim or crossing may move the hour on. A table with none of the kind is a `DebugFlagAudit` miss. |
| `--advance-days <n>` | Pushes the world clock forward `n` days on first arrival at the world map. The clock only moves on travel arrival and work stints while a wound needs 100–1000 days to close, so without this nothing about healing is observable. Fires once, before anything has happened — for healing *a wound taken in play*, use the `clock` command instead. |
| `--location-type test` | Builds the **test location** (`TestSceneFactory`) — a kitchen sink holding one of everything, under names that never change. This is what the whole CLI suite runs in; see "The test location" below. It is attached to no biome, so this flag is the only way in. |
| `--log-file <path>` | Writes the run's log to `<path>` instead of `log.txt`. `run_tests.sh` gives every run its own, which is what lets instances run in parallel (`log.txt` is opened for exclusive writing) and keeps the suite off the developer's `log.txt`. Not honoured by a shipped build. |
| `--silent` | Opens no audio device: no music, no sound effects, no loading wash. `run_tests.sh` passes it on every script — a full run launches the game a hundred-odd times, and without it that is an hour of overlapping music from windows nobody is watching. Implemented by not opening the MIDI device, which is a state the engine already handles (a machine with no MIDI runs the same path). |
| `--world-variant <id>` | Forces every world to be generated as that variant (`temperate`, `drowned`, `continental`, `insular`, `montane`, `eroded`, `sylvan`, `arable`, `desolate`, `littoral`, and the climate ten: `torrid`, `arid`, `tropical`, `tabular`, `xeric`, `hiemal`, `glacial`, `boreal`, `polar`, `tundral`) instead of the one its seed names. A variant is otherwise reached only by finding a moon that happens to be it, which is one seed in ten. **A save written under this flag will not continue without it** — the variant is stored beside the seed and a mismatch is refused, because the avatar's vertex means nothing in a world shaped differently. An unknown id falls back to the seed's own variant and records a `DebugFlagAudit` miss, which fails the script. |
| `--location-type <name>` | Forces which scene factory builds every location (`village`, `forest`, `cave`…), ignoring the biome underfoot. **Prefer this to `--start-at` in a test.** `--start-at` searches the *generated world* and shrugs when it finds nothing — at seed 42 there is no forest in reach, so every forest test silently ran in a plain. This builds one regardless, so a test does not depend on world generation at all. |
| `--location-id <n>` | Builds every scene as location id `n`. A scene is a pure function of its id (`CreateSeededRandom(locationId)`), so the id decides the layout, the room names, the objects and the people — a village rolls a Chain or a Hub with entirely different rooms. Together with `--location-type` it determines the whole scene, which is what makes `--verb-probe`'s reported rooms actually exist in the run. |
| `--npc-static` | Pins every NPC to the area they spend most of the day in, instead of following their schedule. Where somebody stands at a given hour is drawn from the location seed across six periods, so an NPC verb's test cannot otherwise name the room — and a test that names the wrong one finds it empty. `--verb-probe` sets the same flag, so its rooms and the run's agree by construction. |
| `--npc-opinion <id[,id…]>` | Every person a scene builds holds exactly these opinions of history in place of the ones drawn for them. An opinion's own id holds a position in the world's event list, so a script names them by part instead, here and in `--grant-mm`: `history-here` (one the avatar's region tells that has a related one there), `history-related` (that other one), `history-unrelated` (one touching neither), `history-image` (the iconography of `history-here`'s event). The usual pair is `--grant-mm history-here --npc-opinion history-related`: a will, and somebody it wants to ask. `inspect opinions` lists what each person present holds and whether it is told. |
| `--auto-dialogue` | Settles every conversation as an immediate success instead of holding one. A dozen verbs only *open* a dialogue and the tree decides what follows, so without this a **verb** test has to walk somebody else's tree to reach its own assertion — and breaks whenever that tree is re-authored. `DialogueAutoResolve` performs exactly the writes a won conversation makes, so nothing reading the world afterwards can tell. The conversation still starts on the CONTINUE of the act's result box, so assert its outcomes *after* that press. The trees themselves are covered by `cli/system/dialogue_*.cli`. |
| `--grant-item <id[,id…]>` | Puts named items in the starting pack (`axe`, `pick`, `shovel`, `fishing_rod`, `knife`…). Seven verbs are `ToolUsage.Required` and `RequiredToolRule` refuses them outright without one; the starting kit is random, so their success test is unwritable otherwise. Note the rule accepts only `Action.CombinedItem` — **carrying** the tool is not enough, the script must reach for it: the means asked refuses the act bare-handed and the implements grow from that refusal (`click means` → `advance` → `click tool <item-id>` → `advance` → `click act <verb-id>`, the combined act, the only one waiting). Grant the verb's own **reference tool**, which serves whatever the hand (`MadeForIt`). A substitute is scored by the fit against the hand's band: under `--playground` without `--fit` a wrong or too-hard implement is taken as accepted, but the coded gates (no proficiency, not its purpose, an excluded verb, too heavy) refuse all the same. |
| `--empty-pack` | With `--skip-childhood`: takes away the random kit the skipped childhood dealt, then hands over the `--grant-item` list again, so the pack holds exactly what the script named. A trader buys anything made of the materials of their trade, so a random kit nearly always holds something somebody buys; a script about a body that carries nothing sellable (`cli/system/will_sell_needs_goods.cli`) needs this. Coins are untouched. |
| `--grant-coins <coin=n[,coin=n…]>` | Puts coins in the party's purse once the protagonist is accepted. A coin is `low`, `middle` or `high` — a rank in the coinage spoken where the party wakes — or a coin's name, plural or id from any coinage of the world (`inspect coinage` lists them; names are generated, so a script that must survive a content change uses the ranks). The starting purse is otherwise whatever the kit rolled, and a trade script needs to know what it can offer. |

A typical invocation:

```bash
dotnet run -- --playground --skip-childhood --debug --seed 42 \
              --cli-timeout 180 --cli-script test.cli 2>&1 | grep '^\[cli\]'
```

The process exits **non-zero** if any `expect` assertion failed or any `wait` timed out, so a
script doubles as a regression test.



### Command vocabulary

Run `help` for the authoritative list. The essentials:

```
  state                     mode, plus carry[cur/max] and the travel blocker when overloaded. In a
                            narration it carries `narration[loading= dice=none|rolling|settled
                            result=none|shown noetic=<cur>/<max> observed=<n> unobserved=<n>
                            preview=none|generating|ready time=… walk=none|walking exit=LEAVE|RUNAWAY]`
                            — observed is what the played member has looked at this visit,
                            unobserved what still stands unlooked-at where they are; result=shown
                            means an act's result box is up and waiting for `click continue`
  dump [--color]            the terminal grid as text; --color tags each row dim/mix/lit
  snap <file.png>           the next frame drawn, written as a PNG, then Read it. `dump` sees
                            characters and never colours, so this is how to judge a screen's palette
                            and layout (works under --hidden; the frame is drawn into a target of
                            its own). Not with --record, which already owns the frame
  regions                   what is actionable right now — the handles `click` accepts
  world                     avatar vertex, biome, location, the region under the avatar, and which
                            world variant this world was built to
  world-variant             which KIND of world this is: its id and name, whether it was forced by
                            `--world-variant` or chosen by the seed, and the whole table of twenty with
                            the live one marked. `inspect world-variant` is the assertable form
  world-regions [vertex]    the world's division into regions -- how many, over how many
                            landmasses, each one's size, its seed vertex, its palette swatch and
                            which regions it borders. With a vertex, just that vertex's region.
                            `inspect world-regions` is the assertable form (see below); this one
                            is for reading
  history [what]            the world's generated history, for reading: summary (default), realms,
                            faiths (with presence), factions, places, figures, seeds, events (the
                            last 60), all, empire (the
                            lore's own chronology). `key K` toggles the realm overlay (R's twin; the
                            two exclude each other). Assert with `inspect world-history` (counts,
                            hash, overlay, the avatar's realm), `world-realms` (one line per standing
                            realm) and `world-events` (every event, dated: `1321 FC: Belune is made…`).
                            A lore world is reached from the sky without --seed: `click moon Belune`
                            (see cli/system/world_history_lore_moon.cli). On the selection screen,
                            `inspect world-preview` reads the chosen moon's previewed history (the
                            one the history viewer shows; `wait` outlasts its build) and, on a second
                            line, the moon box's reading (`box empire=... realms= faiths= factions=`);
                            after
                            CONFIRM the world-history line carries `preview=match|differ|none`
  key <name>                press a key. Obeys the window's own routing
                            (`LocationTravelModeLauncher.DeliversToController`): a key the player's
                            keyboard would not deliver in the current mode FAILS the run instead of
                            reaching the controller anyway, which once let `key K` pass while K did
                            nothing for a player. A new key the game should answer on the map has to
                            be added there, or it works in scripts only. The developer keys (R, K…)
                            are off unless the script's FLAGS carry `--developer-keys`. In a
                            narration the arrow keys pan the map
  destinations              vertices bordering the avatar
  destinations all [filter] every vertex inside the (stat-derived) travel range, not just the
                            neighbours; filter by biome/location name — `destinations all village`

  click menu <label>        main-menu button
  click moon <name|ordinal> pick a world off the world-selection sky. Turns the sky towards the
                            moon first (as the compass rose would), then hovers and clicks it through
                            the real screen-space picking. Names are stable: moon 0 is Armoth in
                            every process, because the sky is drawn from a constant, not the seed
  click world <confirm|cancel>
                            the world-selection screen's two buttons. CONFIRM opens the box of that
                            world's peoples over the sky; CANCEL spends nothing and returns to the menu
  click species <name|n|confirm|cancel>
                            the species box CONFIRM opens: a people by its name or its row, then
                            CONFIRM, which is what seeds the run, generates its world and goes on to
                            creation (`wait`, then `wait mode ProtagonistCreation`). CANCEL closes the
                            box, the moon still chosen. `inspect species` reads `species box world=
                            count= selected=` and a `species "<name>" skin= eyes= eye-shape= hair=
                            hair-shape= pools=` line each (`chosen` on the one taken). A script that
                            only needs a world takes the first as it stands: `click species confirm`
  click creation <next|back|random|name|portrait>
                            one step of protagonist creation: `next` is the step's CONTINUE (the
                            anatomy, then the face and the name), `back` its BACK (portrait → anatomy;
                            anatomy → the peoples box of the same moon, or the menu under --seed),
                            `random` the anatomy step's RANDOM (deals every point left; with none
                            left, the whole body anew), `name` and `portrait` the second
                            step's NEW NAME and NEW PORTRAIT. cli/system/creation_back_random.cli. `click continue` presses through every
                            step left. `inspect creation` reads `creation step=anatomy|portrait
                            species= name= male= portrait=<seed> face=shown|pending` and a `creation
                            pool <region> spent= pool= left=` line per region of the body
  click sky                 press an empty patch of the selection sky — releases the chosen moon
                            without leaving the screen (a player's way of changing their mind)
  point moon <name|n>       hover a moon WITHOUT choosing it. Hovering and choosing are separate
                            states with separate looks and are held at the same time; `click moon`
                            drives both, so this is the only way to assert that a choice survives
                            the cursor moving off it
  point card <area>         hover an area's card on the menu map shown (the Chorography tab),
                            panned into view. A menu map has no legend: what the
                            pointer is over is named in a label above it, in the mouse-following
                            popup, which `dump` does not see — read it with `inspect pointer-label`
                            In the narration it hovers the card on the narration's own map: a
                            card a click would walk to reads "walk to the test yard", on the
                            clickable ground
  point observe|think|speak|means|act|tool|member <what>
                            hover a symbol of the narration's map, named exactly as `click`
                            names it, without pressing it. What only the pointer shows is read
                            after it: the symbol's label (`inspect pointer-label`, with
                            `ground=yellow` when a click would act) — which names the mind
                            that would answer — an act's dice and sixes or
                            a node's text in the reading box (`expect`), a way's whole line lit
  point knot <name>         hover the knot (•) on the card's frame where an observed element
                            stood: its whole branch is lit. `inspect map` reads `map lit
                            spots=<n>`, the spots of the tree the pointer lights
  point node <name>         hover any element or act on the trees, a record included (a lapsed act,
                            a fragment of a closed memory): an element by its name, an act by a word
                            of its text. For what `point act` cannot reach (it finds waiting acts only)
  point dialogue <who|last> hover a conversation kept on the trees (the « under the outcome of
                            the act that opened it), by whom it was with — name, role or
                            archetype id — or the latest. The reading box then holds the replies
                            the protagonist chose, `it came to: success|failure|interrupted` and
                            the chips, for `expect`; `inspect trees` prints
                            `dialogue with=<archetype> ending=<word> replies=<n> chips=<n>` and
                            `inspect texts` a `text dialogue reply` / `text dialogue chip` line
                            each. A conversation walked away from (`click button` while it runs)
                            comes back to the map under an INTERRUPTED result box, which
                            `click continue` takes down
  point exit                hover the way out: LEAVE, or RUNAWAY
  point legend              hover the legend's cartouche at the narration map's foot. It stays
                            (`inspect map` → `map legend=shown|hidden`), and the pointer over it
                            is over nothing of the map (`map hover-card=none`, no label)
  point scene               hover the eye (ʘ) before the played member's area name on the narration map: the
                            last scene told there is read at the bottom, as any symbol's text is.
                            `inspect scene` then reads `reading=yes` (and `eye=yes|no` whether it is drawn).
  click scene               the same eye clicked: the scene opened again, picture whole, text and
                            CONTINUE; `inspect scene` reads `box=again`, `click continue` closes it.
                            `inspect scene` also reads the scene box (`box=up picture="Area · Period"
                            caption=… revealed=a/b`) and one `scene told area= period= …` line per scene
  inspect picture           the picture over the text in whichever preview box is up (a conversation's
                            or the narration's): `picture box=mind|scene|plain|none title= of= mind=
                            size= cells= caption= revealed= complete= ready= hastened=`. Every text a mind writes
                            is headed by that mind's picture (box=mind, 80x60 in the room of 40x30);
                            the scene box shows the place's (box=scene); a person's line has none
                            (box=plain). `wait` after the click, not `advance`, to read it while up.
                            Whole at once under --cli unless `--picture-reveal`; `hastened=yes` once
                            the text under it was ready and the rest was drawn twice as fast
  inspect portraits         a conversation's two faces: `portraits pc=lit|dark npc=lit|dark
                            faces=shown|pending npc-line=inline|none` — who is in the shade, and
                            whether the person's line is being written in the panel itself
  inspect dialogue-log      a conversation's log as last drawn: `dialogue-log lines= window=
                            offset= max= end=yes|no last-shown=yes|no replies-shown=<n>/<n>
                            voiced=<n>/<n>` —
                            where it is scrolled, whether its last line is in sight, and how many
                            of the replies offered stand on a row a click reaches (a mind not asked
                            yet counts), then how many minds have spoken. `scroll up|down`
                            then `wait` before reading it, since the replies are counted as drawn
  inspect peoples           the world's peoples: `peoples count=`, a `people #<i> "<name>" regions=
                            pools=` line each, `peoples here region= "<name>"=<n>%…` where the party
                            stands, and `people member= is= portrait=` for each member
  inspect semblance         the Semblance tab (`key s`, or `manage Semblance`): `semblance member=
                            face=shown|pending portrait= people=`, then a `semblance <figure>=` line
                            each (species, anatomy, sex, age, health, weight, vital-heat, black-bile…)
  inspect voice             the voice reading the box's text: `voice enabled= model=loaded|not-loaded|
                            missing output=open|none speaking=`, then `voice line=none` or `voice
                            line=waiting|ready|failed who=<mm-id> started= finished= said=<n>/<len>
                            speech=<s> render=<ms> pieces=<n>`: the segment is said a clause at a
                            time, and the line reads them as one (state, who and started from the
                            first clause; finished once every clause is said and the model is
                            done; pieces= the clauses). `inspect music` ends on `voice-duck=yes|no`
  point organ <part-id>     hover an organ part on the Anatomy tab's body art (right_arm,
                            left_hand…), so the panel shows that part's derived stats — the
                            player's hover, reached by id rather than by a cell
  point humor <queue> <entry|end|n>  hover a place of a humor queue on the Humors tab
                            (paunch, hepar, spleen, pulmones; n as the panel counts, 1-49)
  click arrow <direction>   press an arm of the compass rose (left|right|up|down) — the mouse's copy
                            of the arrow keys, drawn top-right on the world map and the selection
                            sky. Reports
                            the yaw and pitch either side of the press, which is the only way a
                            script can observe the camera at all
  click continue            the CONTINUE of whatever box is up: protagonist creation, a settled
                            dice overlay, the time box once the hours have passed, the preview box,
                            or an act's RESULT box (SUCCESS / FAILURE and its chips). A walk on the
                            map needs none: every walk ends by itself, at once under `--cli`
                            (`wait` outlasts it; `state` carries `walk=none|walking`, and
                            `inspect map` ends on `map walk from <A> to <B> … via=line|jump`;
                            a free walk also names the areas it went by, `walk from Test Field
                            to Test Yard by way of Test Shore > Test Yard`, which is how a
                            script asserts WHICH known ways were taken; so does an act's walk
                            behind somebody, `… via=line,line by way of Courtyard > Storage
                            Shed`, though it visits only its end, and a LEAVE, `walk out from
                            <A> by way of …`. Before it, `map visited <area>`, `map taken
                            <way>` and `map seen-way <way>` (looked at, never gone by) — an area
                            is visited or unknown, there is no area seen)
  click observe <kind|name> [in <area>] [with <mm-id>]
                            an unobserved symbol on the narration map: the mind paired with it
                            looks at it, or turns from it. No popup follows — every symbol
                            already carries its mind, and `regions` ends each line on
                            ` by <mm-id>`. A KIND (person, hostile, thing) is the first
                            anonymous symbol of it on the card where the member stands
                            (`--observe-only` narrows which). A NAME is a
                            remembered element or a container's content — or, for a script only,
                            something not yet known: the click then lands on that element's
                            own symbol.
                            A WAY is its own symbol on its line and is always named — the area it
                            leads to (`"Test Yard"`) or the door, stair, path or climb itself
                            (`"Test Door"`); `in <area>` says which end it is looked at from when
                            both could be. The kind `way` is the first way on a line seen from
                            where the member stands (a view is a THING of its card). In the
                            get-up "myself" is the one `person`: `click observe person` first,
                            then what it holds by name (`click observe "aching legs"`). In the
                            childhood the first memory's fragments are `thing`s on the card's
                            frame, named at once (`click observe "a scream"`), and each later
                            memory's hang from the fragment remembered before. Every card shows what stands in it, so `regions` lists the
                            symbols of areas nobody has been to as `(disabled)`.
                            Follow with `advance`. A look that was refused is final for the
                            visit: its symbol stays, spent, listed as `refused observe …
                            (disabled) by <mind>`, and clicking it again reports an error
  … with <mm-id>            after `click observe`, `click think` or `click speak`: the named
                            mind (one the played member holds) answers in place of the one on
                            the symbol. What a player cannot do, and what keeps a script about
                            something else from depending on which mind the fit pairs — most
                            scripts name the mind. It also makes a symbol no mind is paired
                            with answer. Refused under `--record`
  click think <name|last> [with <mm-id>]
                            a ? after an observed element: its mind thinks of the act it is
                            most drawn to, and leaves beside the thought the means that may
                            carry it out. There is one ? a mind with something to think of,
                            not one an act: a bare name takes the first (the best pairing),
                            or, with a goal pinned (`goal`, `--goal-only`), the one that would
                            think of that verb. `last` is whatever was observed last — for a
                            script on the real model, which has no name to give (`speak`
                            takes it too). Thinking never refuses.
                            What an observed holder holds is anonymous on the screen:
                            naming one (`click observe "a scream"`) looks at it, and naming
                            the holder (`click observe Myself` — in the childhood the memory
                            at hand, on the card's frame or under the fragment remembered last)
                            takes the first thing it holds that still answers
  click will <name|last> [with <mm-id>]
                            a ! after an observed element: the will thinks of the first step of
                            its course, and leaves its means as a `?` does. It stands only where a
                            course begins, and an act it proposes is on no `?`. `click think`
                            falls back on it, for a script only, where no `?` is left
  inspect offers            every act on offer on what is observed, whoever proposes it: `offer
                            will|think verb= mind= on "<element>" text=`
  click speak <name> [to <member>] [with <mm-id>]
                            a speech mark after an observed element: speak of it to a companion
                            in the same or an adjacent area. There is one mark for each
                            companion within hearing; with no `to` it is the first
  click means [<mm-id|n>]   a ⟐ beside a thought: that mind is asked to carry the act out, and
                            takes it on (an act then waits) or refuses — a point either way,
                            and each is asked once. By the mind's id, by its place in
                            `regions` (`click means <i> <mm-id> for "<verbatim>" on
                            "<element>"`), or unnamed: the first means of the latest open
                            thought — the best fitted, or the one `means` / `--means-only`
                            pins. Takes no `with`
  click act <n|word>        ROLL a waiting act: by position (the order proposed), or by a
                            word of its text or its verb id (`click act explain_myself`). PREFER
                            THE WORD once more than one act waits — a combined act leaves the
                            uncombined one waiting beside it, so indexes shift. Costs a
                            point, and throws the dice. An act that cannot be done bare-handed
                            never waits bare: the means refuses it, and the act combined with an
                            implement is the only one
  click tool [<item-id|n>]  an implement beside a waiting act (up to three, listed by `regions`
                            as `click tool <item-id> on <i>`, `<i>` the act's index), or growing
                            from the refusal of an act that cannot be done bare-handed (listed
                            `click tool <item-id> for "<act>" on "<element>"`, offered first;
                            `inspect trees` reads `refusal … needs_tool=yes state=awaiting`): by the
                            thing's id or a word of its name, by its place among those
                            offered, or unnamed for the first. It serves — `advance`, and the
                            act with it waits as a second act — or is refused, a point either
                            way; a refused implement is not offered for that act again
  click root <area>         the root symbol under an area's card: folds the whole tree of what
                            was observed there away, or unfolds it. `regions` lists it with
                            `(folded)`; `inspect trees` says `area_folded=yes`. What is not yet
                            observed in the area still answers
  click member <name>       play another member of the party (their token on a card). Refused
                            for a member with no noetic point left, and — while somebody
                            confronts a member — for every member who is not confronted: the
                            view goes to a confronted one by itself. `inspect known` lists what
                            is known per member (`Protagonist>poi|…`, `<Name>>npc|…`)
  click area <name>         walk the played member to an area by ways the party knows — a click on
                            its card (panned into view first). Free: no point, no roll. Refused
                            when no known way leads there, or while they are confronted
  click exit                the way out of the place, the glyph in the map's margin: LEAVE (the
                            whole party walks out), or RUNAWAY while somebody confronts the played
                            member (a roll). `inspect where` says which, as exit=. When the
                            played member spends their last noetic point the view goes by itself
                            to a companion who still has one (`inspect party` → played=), and a
                            member with none cannot be played (`click member` is refused). With
                            nobody left a box holds the screen (`inspect where` →
                            `out_of_points=yes`; `expect NO NOETIC POINT LEFT`): every other
                            click is refused and `click exit` presses its button
  click period <name>       the hour a successful sit_and_wait lasts until, while the time box
                            asks (dawn…night, the five other than now). `advance` presses through
                            the box by itself, taking the NEXT period when it asks — so a script
                            that only needs to get past a wait does nothing new; one that tests the
                            choice stops after the dice `click continue`, `wait`s, then clicks
  click hour <period>       an hour glyph at the foot of the played member's card: pass the time,
                            for nothing, to an hour already stood through in that area (the tree
                            folds, the time box plays the pictures with no text and closes itself,
                            the tree grows again). `point hour <period>` hovers it ("wait until
                            dawn", or "it is noon" for the hour it is, which answers nothing).
                            `inspect map` carries `map hours area= known=Dawn,Morning now=Morning`
                            and, once one has passed, `map hours from Morning to Dawn in <area>`
                            (`stopped (meant …)` when a trespasser's wait ended at night);
                            `inspect mental-maps` counts the hours known as `periods=`
  click routine <kind|word> a routine's letter on the card of its area (any card): play it. The tree
                            goes back in, the protagonist walks by known ways to where its hour was
                            waited for, the hours pass there, the walk goes on to its area, and its
                            menu opens over the map (`wait mode Trading|Working|Crafting|Gathering`).
                            A kind is gather, buy, sell, work or craft (the first of it); a word is
                            one of its name. `point routine <kind|word>` hovers it ("Buy from … ·
                            noon", or why it cannot be played, grey). `inspect map` carries
                            `map routine kind= area= time= wait= state=ready|"<why>"`, `map routine
                            playing <kind>` while it plays and `map routine <kind> played in <area>
                            at <Period>` (or `stopped in … : <why>`) after. Closing the menu goes
                            back to the narration at the routine's area and hour — built afresh,
                            trees gone, when a work stint or a gathering stay moved the calendar
  click humor <queue>       on any settled dice box (narration, conversation, fight, crafting): select
                            that organ's spendable humor (paunch|hepar|spleen|pulmones). Fails the
                            run when the body can spend none on this roll
  click die <n>             spend the selected humor on die n (0-based). `inspect humors` shows the
                            queue it came from one shorter; cli/system/crafting_humor.cli
  click mind <n>            ask a mind to speak in a conversation. The minds that may answer stand
                            by name alone; its box closes by itself (`advance`, or `wait`), and
                            the reply takes the name's place. `point mind <n>` hovers it
  click option <n>          say a dialogue reply — refused until its mind has been asked
  click skill <name>        a fighting skill, by name. Self-targeting skills (every buff, and
                            parry/dodge/the postures) execute at once; an attack arms targeting
                            and you follow with `click fighter`
  click fighter <name>      a fighter's map cell — the target step for an attack
  click end-turn            the fight's END TURN button
  click memory <button>     a button of the Memory tab's detail box — consolidate, reject,
                            always-reject, archive — through the player's click path. Select
                            the slot first (`manage Memory`, `select mm <id>`). `inspect skills`
                            lists ALWAYS REJECT's ignore list as `skill-rejected <id>` lines
  click engage              the travel encounter prompt's ENGAGE button — its only button, so
                            without this a staged encounter is a dead end and the fight behind
                            it is unreachable
  click button              a CONVERSATION's footer button (END / CONTINUE). The narration has
                            no footer button: its way out is `click exit`, and an act's result
                            closes with `click continue`
  travel here               enter the location the avatar is standing on — what most scripts
                            actually want, and one command instead of four
  travel <vertex|name>      plan a route to a vertex (bypasses 3D picking entirely). Naming
                            somewhere else only PLANS the route and leaves the travel box up:
                            follow with `travel-go`, wait for WorldView, then `travel here`
  travel-go                 commit the plan and set out — the TRAVEL button
  travel neighbour          plan a route to any bordering vertex — leaving, without naming where
  travel back               plan a route to the last location entered that is not this one.
                            Together these two are how a script makes a ROUND TRIP — a later
                            visit to the same place: the vertex a run starts on is whatever the
                            seed put under the avatar, and `travel <name>` prefers the vertex
                            underfoot — it would walk straight back into the location it is
                            trying to leave
  gather days <n>|start|continue|leave
                            drive the gathering phase (GameMode.Gathering, only a Gather routine
                            opens it). `start` rolls at once. Assert with `inspect gather`
  manage [tab]              open/close the protagonist screen; with a tab name
                            (Anatomy / Inventory / Memory / Humors / …) open it there.
                            `manage Chorography <kind>` shows the newest mental map holding a
                            routine of that kind, and reads that routine out below it;
                            `manage Chorography next|prev` presses the `< n/N >` arrows
                            under the porthole (the map's first routine is shown by default).
                            On this screen `key <letter>` opens the tab with that initial.
                            `manage Bellic <skill>` expands a skill on the Bellic tab;
                            `manage member <name|slot>` picks a party member (0 = protagonist);
                            `manage Journal pageup|pagedown|newest|<n>` scrolls the journal
  journal dump <file.json>  the run's journal as JSON (`inspect journal` is the assertable form:
                            `pending-groups=`, `written-groups=`, one `journal-entry` line each)
  wait for <secs>           settle, then hold that long — a player reading. The background
                            chronicler starts only after foreground quiet, which a bare `wait`
                            (done the moment the game is idle) never gives it
  wait hold <secs>          hold that long WITHOUT settling first. With `--voice` a box is not
                            idle until its voice has said its last word, so every other wait
                            returns after it; this is how a script reads the box mid-voice
  when <GameMode> <command> run the command only in that mode — for scripts on a REAL model, whose
                            path (did the act open a conversation? a fight?) a script cannot know
  select [item name]        show a carried item's info panel; bare `select` lists what
                            is carried (open `manage Inventory` first). `select mm <id>`
                            shows a held modus mentis's detail box on the Memory tab
                            (a will's targets under "Wants"). The starting kit
                            is random but seed-stable, so discover the names on one run
                            and they hold for every later run at that seed
  scroll up|down [n]        scroll a conversation's history buffer

  clock <days>              push the world clock forward, then run the wound-healing sweep and
                            report how many wounds closed. The clock otherwise only moves on
                            travel arrival and work stints, so this is the only way to see a
                            wound taken in play heal within a script
  strategy <succeed|fail-dice|auto>
  goal <verb-id|none>       pin the act a thought comes to to one verb, the way `strategy` pins
                            (`click will <name>` honours it too, when several wills have a mark there)
                            the dice — set it BEFORE the `click think` whose thought should
                            be of it. `goal none` hands it back to the mind's best offer.
                            Same switch as `--goal-only`; a command because a script that
                            appeases a beast and then tames it needs two different goals
  means <mm-id|none>        pin the means that stands first beside a thought (the action
                            modus mentis asked to carry the act out), the way `goal` pins the
                            act; the ranked others stay after it. Same switch as `--means-only`
  refuse-focus <on|off>     turn `--refuse-focus` on or off mid-script: one member turns from
                            a thing, then another looks at it
  observe <name|none>       pin what `click observe <kind>` lands on. Same switch as
                            `--observe-only`
  fight-end <victory|death|runaway>
  fight-deplete [enemies|companions|<fighter>]
                            bleed a fighter's humors dry — the OTHER way to die in a fight, which
                            ends it without touching hit points. Takes `enemies` rather than a
                            name because a narration fight pulls in every nearby NPC with
                            authority and their names are generated content
  fight-wound [enemies|companions|<fighter>]
                            wound one fighter to death. The only way a script can kill a COMPANION
                            — `fight-end` settles the whole fight and cannot single anybody out
  wound [protagonist|companions|<name>] [n]
                            wound a party member OUTSIDE a fight, as a failed act's penalty does.
                            No count means enough to kill. A failed act's penalty is DRAWN from its
                            verb's table, and `--penalty-only wound` is the only way to make one injure
  hostile <archetype-id|name> <area>
                            put a person of the scene in an area for the rest of the visit, counting
                            the party an enemy. Stages somebody standing on the way OUT of a location
                            (a RUNAWAY rolls in every such area): moving away from an enemy is
                            refused, so no walk a script makes can leave one behind it. The arrival
                            and departure walks end by themselves (`wait` outlasts them), and
                            `inspect map` reads `map walk in to <A>`, `walk out from <A>` or
                            `walk from <A> to <B> … stopped` for them. cli/system/runaway_route.cli
  click menu-button         the ☰ in the top-right corner, through the player's click path: the
                            main menu, in exactly the phases Escape pauses (one list,
                            PausedPhaseName). Unlike `pause` it backs out of nothing first.
                            Fails when it is not drawn — `wait` a frame after entering a phase
  click companion-death     the companion-death notice's CONTINUE. Modal over every mode, so a
                            script that does not press it cannot get past a companion dying;
                            `state` reports `companion-death=shown`
  advance [presses] [secs]  settle, then press the preview box's CONTINUE until it is gone,
                            answering a wait's hour on the way. USE THIS, not a bare
                            `click continue`, after every click that starts a text — see the
                            trap below. It STOPS at an act's result box, which is then read
                            (`expect SUCCESS`, its chips) and closed with `click continue`
  wait [secs] | wait mode <GameMode> [secs]
  inspect [subject]         the game state an outcome can change, by STABLE id — items, coins,
                            where, party, wounds, skills, npcs, pois, routines, or all. What
                            cli/outcome/ reads: `expect` scans the SCREEN, this reads the world.
                            `where` carries trespass=yes|no (the header's ◆ TRESPASSING ◆),
                            day=<n> (the calendar), confronted=<Kind:archetype>|none
                            (ConfrontationSelector.Current) and exit=LEAVE|RUNAWAY, and a
                            second line for the last thing that came in and was looked at
                            for nothing (`where noticed "<name>" by <mm-id> came= of=`); `party` one
                            `member "<name>" area="…" noetic=<cur>/<max> played=yes|no` line each;
                            `trees` the played member's thought trees, node by node (`tree element
                            "<name>" kind= area= observer=`, `tree act state=waiting|done|
                            refused|lapsed verb= means= difficulty= text=`, …); `known` what
                            the place remembers (`known npc|…`, `known poi|…`); and two asked for
                            BY NAME ONLY, not part of `inspect all`: `texts` what every node says
                            (`text <kind> mind=<id> "<text>"`) — the way to assert prose, since
                            a text is on screen only while its preview box is up — and `symbols`
                            what `regions` lists, for asserting what is or is NOT offered
                            (`expect-no-state symbols think`); each line ends on ` by <mm-id>`,
                            the mind paired with the symbol, after any `(disabled)`. `time` the time
                            box (box=none|choosing|passing|settled destination=…); `will` every
                            held will's nearest course (ActionPathPlanner.Course, one per target):
                            `will <id> steps=<n> first="…" goal="…" target=<archetype-id|name>
                            from="<area>" [tool_step=<k>] aim=<k>/<n> purpose="…"` — from= is the area
                            the course begins in, the only one its `!` stands in; aim is which
                            of the will's targets it reaches, by declaration order — or `steps=none`
                            where it cannot be done here; then one `will-course <id> …` line, same
                            form, for every target that can be reached (will_course_area.cli).
                            state assertions ignore double quotes on both sides, so
                            `expect-state will will lockpicking steps=2` and
                            `expect-state trees area=Test Yard` both read as written;
                            `mental-maps` each map remembered, oldest first
                            (`mental-map location= name= locked= routines= visited= hours= periods=`)
                            and `mental-maps used= usable= grid=`;
                            `pointer-label` what the mouse-following popup shows (a map's label
                            above the pointer, the world map's location name), as
                            `pointer-label ground=yellow|grey text=…` — yellow when a click acts
                            on what it names, grey when it only tells;
                            `overlay` how much of the terminal hides the world, as `overlay world=shown|hidden
                            visible= opaque=<n>/<total>` — `dump` cannot tell an opaque-black blank from a
                            transparent one — then `sky shows|hidden|off see_through=<n>` (now only: the
                            narration's sky shows through its veiled empty cells), then `fine cells=<n>` (the terminal cells the half-cell layer
                            shows through: a scene picture, unless `--area-art-coarse`), plus `overlay-entry <Mode> world=…` per mode, the reading taken
                            as that mode was last entered (for a phase gone before any command can read it);
                            `coins` the party's purse (`coins value=<base> kinds=`, then a `coin <id>
                            name= system= count=` line each) and `coinage` the world's money
                            (`coinage local=<id> systems=<n> world=yes|no`, then one `coinage system`
                            line per coinage with its realms and coins as name:value);
                            `buttons` whether the ☰ is on screen, as `buttons menu=shown|hidden`;
                            `gather` the gathering phase's forecast and yield;
                            `music` what the game last asked of the music, as `music tracks=<0-4>
                            filter=<MusicFilter> cold= fear= mystery= intensity= festivity= night=yes|no sacred= far= confronted=yes|no wear=on|off` (the
                            target mood, not the glide). Answers under --silent: the engine starts
                            there with no sound and no composing (cli/system/pause_music_resumes.cli).
                            `routines` and `mental-maps` are answerable with NO narration in
                            progress too: what a place remembers outlives the visit.
                            `world-regions` is answerable at the WORLD MAP and carries the region
                            division: counts, the region under the avatar, and two numbers about
                            the colouring, which is otherwise pixels a script cannot see —
                            `conflicts=` (bordering pairs sharing a colour; the invariant, always 0)
                            and `minborder=` with its verdict `borders=distinct|muddy` (how far
                            apart the closest bordering pair on the world is; the quality).
                            `world-variant` carries the kind of world: `id=`, `forced=yes|no` and
                            `seed-names=` (what the seed would have picked, which differs from `id`
                            exactly when `--world-variant` is in play), plus the thresholds and
                            scales the terrain was read through. That last group is the only proof
                            a variant's numbers reached the generator rather than sitting unread in
                            the table — every other reading of a world also varies by seed
  expect-state <subj> <text> | expect-no-state <subj> <text>
                            assert `inspect <subj>` does (or does not) report a line containing
                            <text>. The outcome range's assertion
  expect-outcome <id> | expect-no-outcome <id>
                            assert an outcome of that id was applied this run. `expect <chip>`
                            proves what the player was TOLD; this proves what ran — the only way
                            to assert the outcomes that show no chip at all
  trade stage <line|n> <k>  stage k of a basket line, by a word of its name or its index
  trade coin <coin> <k>     set how many of a coin are offered (buying) or asked (selling): low,
                            middle, high (the local coinage's ranks), a name or an id. Prices are
                            hidden, so assert with `inspect trade`: `trade mode= local= price= offer=
                            word= acceptable= confirm=lit|dim` (selling, with `buys=<materials>
                            lines= page=`), a `trade line "<name>"` per ware — selling, `share=`
                            (all, 1/2, 1/3: the part of it made of what the trader buys) `wants=`
                            `[own-line]` `have=` `staged= unit=` — and a `trade coin` per slider
                            (local|foreign, held=, offered=, max=). price=, offer= and unit= are in
                            base coins, which nothing on screen shows
  trade confirm             press CONFIRM — refused (and fails the run) while it is dim
  trade leave               close the trade menu without settling anything — enough to assert
                            where closing it leads (a routine's trade returns to the narration,
                            at the routine's area and hour)
  inspect avatar            the avatar's vertex against the last journey's ends:
                            `on=origin|destination|elsewhere`. How cli/system/fight_runaway_travel_arrival.cli
                            proves a flight from a last-step encounter falls back to where it came from
  expect-no-verb <verb-id>  assert an action ran and it was NOT that verb. The assertion for a
                            gate that withholds a verb: `goal` pinned to it falls back to the
                            mind's best offer, so whatever ran instead is the proof (pair it with
                            `allow-flag-miss --goal-only`). See cli/verb/propose_to_buy/off_premises.cli
  expect <text> | expect-not <text>
  expect-legend <text> | expect-not-legend <text>
                            the same with the narration legend's cells read too. `expect` leaves
                            out what the legend wrote (it names every symbol, so `expect ⊘` would
                            always pass); a cell a box has written over is read as the box's
  crash-report [text]       force a crash report and preserve log.txt under a name the next launch
                            cannot overwrite. Asserts on its own behalf — it reads the preserved
                            copy back and fails naming any missing section, because `expect` scans
                            the terminal and never sees a file
  quit
```


**`wait` is the load-bearing command.** Observation generation, dialogue replies and travel are all
asynchronous — a script that acts and immediately dumps reads a half-built frame. `wait` blocks
until the game is settled (no LLM task in flight, not mid-travel, no dice rolling). Use
`wait mode <GameMode>` for the parts of startup that advance on their own, and note that some
screens **never** advance without input: `ProtagonistCreation` needs `click continue`, and
`WorldView` needs a `travel`.

### Forcing outcomes with `--debug`

`--cli` owns stdin, so `--debug`'s normal console prompts would steal commands and deadlock.
Under `--cli` they are suppressed and the preset strategy answers every decision instead:

```
strategy succeed        # the dice succeed
strategy fail-dice      # the dice fail
strategy auto           # no override; the RNG decides
```

`strategy custom` degrades to `auto`, since per-node prompting is interactive by nature.
Set the strategy *before* the action that should be affected. It reaches the action roll, the conversation
rolls and the RUNAWAY exit roll (`succeed` lands one six, `fail-dice` none), so a script can test
both ends of fleeing a witness or an enemy. `inspect dialogue` names the tree of the last
conversation queued — `caught_red_handed_murderer` says which crime a confrontation accuses you of.

**A forced narration success caps the difficulty at the dice pool.** A verb harder than the chain
that reached it — `tame` is difficulty 4, and an observe→think→act chain of three unlevelled modi
mentis rolls three dice — needs more sixes than there are dice, so no arrangement of the pool
succeeds. `strategy succeed` asking for one used to **hang the game outright** (the forced-values
generator spinning for a six it had nowhere left to put, window alive and answering nothing). The
roll now caps the demand at the pool and says so on stdout, the same way the fight path guarantees a
forced success at least one die.

**Fight dice honour it too.** `strategy succeed` pins every attack die to a six and every defence
die to a one (and `fail-dice` the reverse), so a script can make a blow land instead of waiting for
luck. A forced success also guarantees at least one die: a fighter with an unlevelled organ and no
contributing modus mentis rolls an empty pool, which would otherwise miss no matter what was asked
for — and every consequence downstream of a hit (wounds, bleeding, knockdown, healing) would be
unreachable.

### A worked example: the shape of every act

A visit is played on a map of the location. Nothing is observed on arrival: each card carries one
symbol per thing not yet looked at, each already paired with the mind that would answer, and
everything a script does is a chain of four clicks — **observe** something, **think** about what was
observed, ask a **means** to carry the thought's act out, and roll the **act** that then waits. No
popup opens anywhere: the mind is on the symbol. All four cost a noetic point each; the first three
write a text that is read in the preview box (drain it with `advance`), the roll narrates and
ends on a result box — and a success hands the whole pool back. A verb that needs an implement adds
a fifth click before the roll, `click tool`, for one more point.

```
# FLAGS: --playground --skip-childhood --debug --seed 42 --no-encounters --auto-dialogue --location-type test --location-id 0 --start-area "Test Field" --period dawn --observe-only "Test Ford"

wait
click menu New
wait mode ProtagonistCreation 20
click continue
wait mode WorldView 60
travel here                 # enters the location under your feet; never hard-code a vertex
                            # number — it moves the moment anything upstream of spawn changes
wait mode LocationInteraction 60

strategy succeed
goal gather                 # pin the act BEFORE the thought that should be of it
regions                     # what the map offers: observe / think / means / act / tool / member /
                            # exit lines, each ending on the mind paired with it (`by <mm-id>`)

click observe "Test Ford" with childhood_memory   # `with` names the mind, so the script does not
                                                  # hang on which one the fit pairs
advance 12 180              # the observation's text; CONTINUE roots the element's tree
click think "Test Ford" with ripelore             # its ? → a thought about one act
advance 12 180              # the thought; up to three means now stand beside it
click means                 # the first of them is asked to carry it out
advance 12 180              # its answer → an act now waits on the tree (or a refusal)

click act 0                 # the roll, free; or by a word: click act gather
                            # (an act that needs an implement: click tool <item-id>, advance,
                            #  then the combined act)
advance 12 180
click continue              # the dice — ABSENT at difficulty 0, where there is no roll to confirm
advance 12 180              # the outcome's text (and an emotion's, when one is stirred)

expect SUCCESS              # the result box, with its chips
expect Item received:
expect-verb gather
expect-outcome item_acquisition
click continue              # closes it — a fight, a conversation or a crafting menu the act
                            # opened starts HERE, not before
quit
```

Things this shape depends on, each of which has cost a script:

- **`expect` reads the screen, and a text is on screen only while its preview box is up.** Once
  CONTINUE is pressed the text lives on its node and is shown again only under the pointer. Assert
  prose with `expect-state texts <fragment>`, never `expect`. The result box's title and chips *are*
  on screen until its CONTINUE, which is why `advance` stops there.
- **Every phase an act opens waits for the result's CONTINUE.** After `expect-outcome
  dialogue_trigger`, nothing the conversation does has happened yet: `click continue`, `advance`,
  then assert. The same for `wait mode Fighting` and `wait mode Crafting`.
- **Difficulty 0 has no dice.** `open_door`, the stairs, `sit_and_wait` and the plain conversation
  openers go from `click act` straight to the outcome: one `advance`, then `expect SUCCESS`. A
  `click continue` written there for dice that are not coming closes the result box instead.
- **A look, a thought, a means, an implement and the roll each cost a point, refused or not. The
  default pool is 6** (`encephalon / 2 + 4`,
  every organ at 1, the body `run_tests.sh` puts every script on), so one chain of four leaves two points over. A success refills the pool; a
  failure, a refusal and a refused implement do not, and at zero the out-of-points box takes the screen
  and nothing but `click exit` answers — an act left waiting cannot be rolled either. A script that
  needs more room takes it with `--organs encephalon=2` (9 points) or `=4` (14) rather than
  rearranging its steps, and one that needs less with `--organs encephalon=0` (4: exactly one chain). Assert the pool with
  `expect-state noetic points=`.
- **A second act on the same element needs no second observation**: `click think "<name>"` again,
  while a `?` is left on it (there is one for each mind with something still to think of).
- **A refusal is final for the visit.** A look refused leaves its symbol spent, a means that refused
  is gone, an implement refused is not offered for that act again — nothing is retried, and no
  second ask is accepted. A script goes on with another symbol: the next `click means`, another
  `?`. An act all of whose means refused is not thought of again this visit.
  Somebody who walked in (drawn by a noise, a householder at nightfall, brought by the turn of the
  hour) and a body that has just fallen are **looked at for nothing**, by the mind on their symbol,
  the first time the screen is free — after the CONTINUE that closes the act's result box, a
  preview box comes up with that look. `advance` presses it away like any other (`wait` alone
  stops with it up, to read it), and then think about them directly, with no `click observe`. Only
  one a burst: two bodies after a fight leave one looked at and one symbol. `inspect where` names
  it: `where noticed "<name>" by <mm-id> came=Fell|ForMe|WithTheHour of=<n>`
  (`cli/system/appearance_corpse.cli`, `appearance_hour.cli`).
  Whoever merely **confronts** the member is not (the wolf in the den the visit opens in, whoever
  stopped a walk): `click observe hostile` (or `person`) first, which lands on the confronter.
- **Private ground, by day.** Arriving in a private room whose householder is awake means being
  confronted at once (`inspect where` → `confronted=NoBusinessHere:…`, `exit=RUNAWAY`), and a
  confronted member is offered only the acts that answer the confronter unless a discreet means is held. Scripts about what is *in* such a room run at
  `--period night`: asleep, the householder witnesses nothing (`cli/verb/steal/`).
- **State assertions ignore double quotes.** The tokenizer has no `\"`, and `inspect symbols` and
  `inspect trees` print names in quotes — so `expect-state` compares with the quotes taken out of
  both sides: write the line as it reads without them (`expect-state trees refusal area=Test Yard
  mind=comradeship`, `expect-state symbols click think the goat (disabled)`).

### The test suite

```bash
./run_tests.sh              # every audit, then every CLI script — the release gate
./run_tests.sh audits       # the headless audits only (seconds)
./run_tests.sh cli          # the CLI scripts only
./run_tests.sh cli gather   # just cli/verb/gather/
./run_tests.sh cli examine cli/system/narration_map.cli   # several folders and/or single scripts
```

Exit code is the number of failures. `--playground` makes every animation instant
(`Config.AnimationsAreInstant`: the 5-second dice tumble, the vital-heat bar, the fight AI's pause,
movement framing), which takes a script's own run from ~45 s to ~10 s, launch and world build
included.

**Tests run in parallel**, `JOBS` at a time — half the logical cores by default, `JOBS=12
./run_tests.sh` to choose, `JOBS=1` for one after another. The audits join the same pool first, so
the ten-minute verb audit runs beside the scripts rather than ahead of them. What makes the instances
independent, and must stay true of anything a script writes:

- each run logs to its own `--log-file` under `$TMPDIR/cathedral-tests/game/`, never `log.txt` —
  so the suite also leaves the developer's `log.txt` alone;
- a script that saves names its own `--save-path` (saving is otherwise off under `--cli`);
- `--playground` starts no LLM server;
- the runner launches `bin/Debug/.../Cathedral.exe` directly rather than `dotnet run`, so `timeout`
  reaches the game itself.

A `--hidden` window runs at a fixed 60 frames a second and draws one frame in six (see
`Config.Debug.HiddenWindow`): a dozen instances drawing every frame contended for the driver until
each ran six times slower than alone. (The runner used to warm a word-vector cache before the pool
started; keywords were the vectors' only reader in a played game, and the step — which, once nothing
loaded them, sat out a four-minute timeout on every invocation — is gone with them.)

**So the full suite runs before a release, not after every change.** It takes about a quarter of an
hour; the
`release` skill runs it as a gate, and otherwise only when the user asks. While working on a task,
run the audits plus the scripts that reach what you touched:

- **a verb** — its folder (`cli examine`), and the folder of any outcome it produces;
- **an outcome** — its `cli/outcome/<id>/` folder, and the folders of the verbs that produce it;
- **a system** — the `cli/system/` scripts about it. Grep `cli/` for the feature's name, the flag
  that reaches it and the text it prints; a script whose `expect` lines quote that text is affected;
- **anything every visit passes through** (the map, observation, the trees, the preview box, the
  result box) — also the `cli/system/` scripts that do **not** pass `--observe-only`, since those
  are the ones that click a kind with nothing narrowing which element of it answers: `grep -L -- --observe-only $(grep -rl '^# FLAGS:' cli/system)`.

Report which scripts ran and that the full suite did not. When a targeted run turns up a failure,
read the script before changing it: a script that is right about the old behaviour and wrong about
the new is updated in the same change, and one that caught a real regression is not.

**Layout: three ranges, and each answers a different question.**

```
cli/verb/<verb-id>/success.cli    the verb carried through   (strategy succeed  → expect SUCCESS)
cli/verb/<verb-id>/fail.cli       the verb attempted, missed (strategy fail-dice → expect FAILURE)
cli/verb/<verb-id>/success2.cli   a second script where the verb has genuinely different outcomes
cli/outcome/<outcome-id>/success.cli   one per entry in the outcome catalogue
cli/system/                       scripts that test a system rather than a verb or an outcome —
                                  the map, the preview box, speaking to a companion, the crime
                                  chain, routine recording and replay
```

`./run_tests.sh cli verb` runs a whole range; `./run_tests.sh cli gather` runs one folder inside one.

**The two ranges compose, and that composition is the point.** A verb test asserts that the verb
declares the right outcome; an outcome test asserts that the outcome really changes the world. Put
together they say the verb changes the world — without either range having to know both halves:

```
cli/verb/gather/     GRAB the bramble  →  "Item received: …" is printed
cli/outcome/item_acquisition/          →  after that chip, the item IS in the pack
```

They overlap on purpose: the same scenario, asked two different questions.

**Where the composition needs care.** It covers the *mechanism* but not the *arguments*.
`AreaMoveOutcome(destination)` takes its destination from the verb, so a verb producing
`AreaMoveOutcome(wrong_area)` would satisfy both halves. That is why a verb test asserts the **whole
chip**, `Moved to: Test Wood`, and not just its prefix — the test location's names never change, so
the argument is assertable there even though it is not in the real world.

**Every new verb arrives with its folder and at least those two scripts; every new outcome arrives
with a `cli/outcome/<id>/` folder.** Both are enforced: `--verb-audit` names a verb nothing offers,
and `--outcome-audit` names an outcome with no test folder. Add a third verb script when the outcome
genuinely forks (`cli/verb/gather/beast_barred.cli` is the anatomy gate, which is neither a success
nor a failure of the roll).

**The test location.** Every script in the suite runs in one place: `--location-type test`, built by
`src/game/scene/test/TestSceneFactory.cs`. It is a kitchen sink — ten areas holding one of every kind
of thing the game has, and covering **44 of the 54 registered verbs** from a cold start.

It exists because the alternative did not survive development. Scripts used to run against the real
factories and name what they aimed at (`--start-area "Alehouse Store"`, `--observe-only "Shelving
Rack"`), and those names are *rolled*. Adding a single `rng.NextDouble()` to the middle of
`BuildingFactory` — one new content roll — re-seeded every draw after it, renamed the buildings and
the people in them, and broke six unrelated tests. Moving the roll to the end of the method fixes it
exactly once, until the next piece of content.

So **nothing in this factory is rolled.** The `rng` handed to `BuildSections` is deliberately never
touched: every area, object and description is written out, and a script pinned to `"Test Yard"` stays
pinned to it forever. That includes paths, which every other factory gets at random from
`SceneFactory.Build`: here `LaysPaths` is off and the one path is written out, `Field–Rock Track`
from the field past the yard to the rock. Neighbours are joined by graph edges only, so walking to
one is `move`; `follow_path` is a test of skipping the area between.

Two things follow from that, and both matter:

- **It is not content, and the audits do not sweep it.** `--verb-audit` covers the nine real factories
  only. If a verb becomes reachable *only* in the test location, the audit's dead-verb warning is
  exactly what should say so — whether the real world places a lockable door, an ore seam or a
  sleeping NPC is that audit's job, not a verb test's.
- **The types are the content.** Verbs gate on a *subclass* or a reference lemma — `dig` wants a
  `DiggableGroundPointOfInterest`, `mine` an `OreVeinPointOfInterest`, `cut_wood` a lemma of
  `tree`/`log`/`stump`, `fish` a water crossing with `HoldsFish`, a sleeper a bed whose lemma is
  `pallet`, and every extraction verb also wants items still on the target. A plain `PointOfInterest`
  named "Test Ore Seam" reads correctly and is offered to nobody; the first draft of the file was
  written that way and covered 25 verbs instead of 44.

The ten it does not cover are situational rather than missing: `get_up` and `remember` are phase-only,
`cut` needs a corpse and `tame` an appeased beast (their scripts build that first), and the six
affinity-gated dialogue verbs are invisible to `--verb-probe` because affinity is applied when a scene
is attached to its instance state, long after the factory build the probe inspects.

Four things that are not obvious until a script hits them, all of them learned by a test failing for
a reason that had nothing to do with its verb:

- **An enemy in the room confronts whoever stands there, whatever `--observe-only` says.** A
  confronted member cannot walk away, is offered only the acts that answer the confronter unless a
  discreet means is held, has any other means refused on the click, and the way out reads RUNAWAY. A wolf in the wood would therefore lock every script that started there out of the thing
  it came for. The wolf has a den of its own, and only the scripts that want it go in.
- **A verb that produces an item is refused by the carry rule before it reaches the dice** if nothing
  carried can hold the result — "I have nowhere left to put a log", with no roll and no banner. A `Log`
  is `ItemSize.Large` and needs a container, so `cli/verb/cut_wood/` grants `axe,sack`. This is not about a
  full pack: emptying it changes nothing.
- **A landed `attack` shows its result like any act, and the fight waits behind it.** `expect
  SUCCESS` and the blow's chips are read off the result box; `click continue` then opens the fight,
  and `wait mode Fighting` asserts it. A missed attack is the same with FAILURE and the enemy's
  initiative.
- **Never `--observe-only` a generated name.** `--verb-probe` reports an NPC's display name because
  that is what it has, but names come from the name generator — content, free to change. Use the
  archetype id (`brewer`, `weaver`, `plowman`), which is what `TargetingAliases` accepts — including
  for a **sleeper**, who is observable only as the merged `SleepingNpcPointOfInterest` and now hands
  through the species and archetype id of the person inside it. Same for assertions:
  `cli/verb/tame/success.cli` asserts the `P A R T Y` header rather than the beast's name.

**Adding a verb? Add what it needs to the test location, and its `cli/verb/<verb>/` folder.**

**Each script carries its own flags** on a `# FLAGS:` header line, which is what the runner executes:

```
# FLAGS: --playground --skip-childhood --debug --seed 42 --no-encounters \
#        --start-at mountain --start-area "Boulder Field" --period dawn --observe-only "Boulder"
```

A test that needs a particular biome, room, hour or object says so in the one place a reader looks.

**Finding those flags: `--verb-probe`.** Do not hunt for a seed.

```bash
dotnet run -- --verb-probe
```

It sweeps every factory × location id × area × period × object and prints, per verb, the situations
that offered it — as the flags themselves:

```
── gather
     [12/12 ids] --start-at mountain --start-area "Boulder Field" --period dawn --observe-only "Boulder"
```

Two things about that output are load-bearing:

- **The `[12/12 ids]` count.** Area and object names are *per location id* — a village rolls a Chain
  or a Hub layout with different rooms — so a combination found in one id opens somewhere else on
  another seed. Prefer the ubiquitous ones; anything thin is a script that will fail when something
  upstream of spawn changes.
- **It reports the observable, not the target.** An item is acted on through what holds it
  (`SceneViewAdapter` folds an item's verbs into its holding PoI's action list), so `--observe-only`
  and `click observe` name the holder, and `click think` is on the holder. Pinning to `"Rock"` when
  the rock lives in a `"Boulder"` matches nothing, and a click on the kind then lands on the first
  symbol of that kind on the card.

It also lists the verbs no cold start reaches, with the reason (`tame` needs an appeased beast, `cut`
needs a corpse, `request_job` needs an acquaintance). Those need a script that builds the situation
first — `cli/verb/tame/success.cli` appeases before it tames — or a debug flag that sets it up.

**Assert the verb, never the banner.** `expect SUCCESS` matches the outcome banner of *any* action,
so a script aimed at `break` that opened on a path, followed the path and succeeded, passed. Sixty of
them did. **`expect-verb <verb-id>`** reads the verb id off the action that actually ran, and is what
makes a verb test a verb test. It cannot survive a scene rebuild (a new `NarrativeController` resets
what it recorded), so anything crossing a location boundary must assert some other way.

**And assert the outcome, not just the roll.** The banner is printed from `result.Succeeded` — the
dice — and says nothing about what the verb *did*. A verb whose `SuccessReports` stopped returning
anything would still roll, still print SUCCESS, still satisfy `expect-verb`, and gather nothing. So
every `success.cli` also asserts the chip its outcome puts in the result box:

| outcome | chip | verbs |
|---|---|---|
| `ItemAcquisitionOutcome` / `ItemGrantOutcome` | `Item received:` | gather, grab, steal, cut, and the four extraction verbs |
| `AreaMoveOutcome` | `Moved to:` | move, the climbs, the crossings, voyage_toward, track, stalk |
| `NpcSlaynOutcome` | `Slain:` | slay, murder |
| `DoorUnlockOutcome` | `Door unlocked` | unlock_door |
| `RecruitedOutcome` | `Joined you:` | tame |
| `AffinityChangeOutcome` | `Appeasement:` | appease |
| `PoiReplacementOutcome` | `Broken:` | break |
| `SleeperRousedOutcome` | `Woken:` | wake_up |
| `TimeShiftOutcome` | `Time passes:` | sit_and_wait, hide_and_wait |
| `TinyCreatureRemovedOutcome` | `Caught:` / `Crushed:` | catch, crush |
| `CoinGrantOutcome` | `Coins received:` | pickpocket |
| `DialogueTriggerOutcome` | `Conversation:` | the eleven verbs that open one |
| `FirstBlowOutcome` | `First blow:` | attack |
| the modus mentis grant | `Modus mentis` | examine, listen, smell, contemplate, play — no scene outcome of their own |
| `LostWayOutcome` / `TimeWastedOutcome` / `FocusLostOutcome` | `Lost the way` / `Time wasted:` / `Focus lost:` | a failure's penalty, drawn from the verb's table — assert them with `--penalty-only` |
| `TrespassToleratedOutcome` / `ShownTheDoorOutcome` | `… lets you stay` / `… shows you the door` | `found_waiting`, the householder who comes in at night — a village pantry at `--period evening` is the reliable stage (see `cli/outcome/trespass_tolerated`) |

Match the **prefix** only; what follows is a name or a room and moves with the content. `Modus mentis`
is deliberately cut short of its noun: a first grant reads `acquired`, a repeat reads `learned`
(`ModusMentisPracticeOutcome`, whose `ShowInUI` is false when nothing moved).

Three verbs assert something else instead, and for a reason: **`get_up`** and **`remember`** are
phase transitions, and **`ignore`** does nothing by design. **`attack`** used to be a fourth — the
fight screen replaced the narration before any chip could be read, so `wait mode Fighting` was the
only assertion available. It now holds the fight for the CONTINUE, so its chips are readable like
anything else and `wait mode Fighting` comes *after* that press.

**Put the assertion after the verb under test, not after the setup.** A result box shows only its
own act's chips, so `expect <chip>` is safe while that box is up — but `expect-outcome` remembers
every outcome applied in the run, and `expect-state texts` every text on the trees.
`cli/verb/cut/success.cli` slays before it cuts and asserts `Slain:` on the kill and `Item
received:` on the cut, each while its own result is on screen — asserting both at the end would pass
while proving nothing about the verb the folder is named for.

**A narrowing flag that narrows nothing fails the run.** `--start-at`, `--start-area`,
`--goal-only`, `--means-only` and `--penalty-only` all *fall back* when they match nothing — open
where the factory did, take the mind's best offer. (`--observe-only` is the exception: it falls back
without a miss, see its row. A script that must have *that* element names it at the click, and
`click observe "<name>"` reports an error when nothing answers to it.) That is right for a person poking at the game and
disastrous for a test, which then exercises something else and reports whatever that did. Every miss
now goes through `DebugFlagAudit` and fails the run naming the flag. A script that is testing an
**absence** (`cli/verb/gather/beast_barred.cli` checks a beast is *not* offered `gather`) declares it with
`allow-flag-miss <flag>`.

**Dialogue.** `--playground` stubs `DialogueTreeAdapter`'s LLM slot — it was the one place in the
dialogue path still reaching for the server, so before that every tree in the game was unreachable
under playground: `Setup` threw, the conversation "completed" instantly, and a verb test watched a
dialogue open and close without a word being said. `advance` drains whichever preview box is up
(narration's or the conversation's), and `strategy` now reaches the resolution roll, which it never
did — so the failure branch of a tree is finally testable. Verb tests pass `--auto-dialogue` and
assert about their verb; `cli/system/dialogue_*.cli` drive a real tree and assert on the branch's
success vs failure replica.

**Naming what a script looks at.** `click observe "<name>"` matches as `--observe-only` does: the
whole name first, then a whole word of one, then any part ("pig" is the pig, not the Pigsty Track).
For a person use the archetype id (`brewer`), never the generated name. Naming something not yet
known lands on that element's own symbol — a player cannot tell them apart, a script may — and a
script that wants whichever comes first clicks the kind instead (`click observe thing`). Add
`with <mm-id>` unless the pairing itself is what the script is about. After the observation the
same name finds the element for `click think` and `click speak`; `regions` prints the exact names
when in doubt (a person is "the brewer" until introduced, a way is "the way to Test Field").

### Extending the CLI for a new feature

When you add UI, add its handles too, or it will not be testable:

1. Expose the hit regions your renderer already tracks (see `MainMenuRenderer.CliButtons`,
   `DialogueTreeController.CliOptions`). On the narration map a clickable thing is a `MapSymbol`
   record tagged on its cell (`MapCanvas.Hit`): add the record, give it a line in
   `NarrativeController.CliSymbols` (what `regions` and `inspect symbols` print) and a case in
   `CliFindSymbol`, and its click goes through `ClickSymbol` exactly as the mouse's does.
2. Surface them on `LocationTravelGameController` as a `Cli*` member — that class is the single
   seam the driver talks to.
3. List them in `CliDriver.CmdRegions` and handle them in `CmdClick`.

If the new phase is asynchronous, make sure `LocationTravelGameController.CliIsIdle()` accounts for
it, otherwise `wait` will return while the phase is still building.

**The trap that bites first**: the narration **preview box** comes up after every click that has a
mind write — a look, a thought, a means, an implement — and its CONTINUE commits *one text per
press*: only then does that text's node hang on the tree. A script that goes on before the box is
gone finds nothing there yet, and `click act 0` then reports "no waiting act '0' (0 waiting)" with
nothing to say why. Use `advance`, which settles and presses until the box is
gone. `state` reports `preview=none|generating|ready` so a stuck script can be diagnosed from its
own output, and the map answers no click while a box is up ("the map does not answer a click now").

**A second trap**: a dice box's "rolling" flag says nothing when no box is up — `state` reads
`dice=none` from the box's visibility first, and `CliIsIdle` must do the same when testing for
business. Reading the rolling flag alone already caused one bug there.

### Adding a debug flag when a feature is hard to reach

**Adding new debug-only command-line options is expected, not a last resort.** If the thing you
changed sits behind a rare biome, a particular time of day, a specific roll or a long approach, do
not hunt for a seed that happens to line it up — add a flag, use it, and document it here so the
next person can reuse it.

The rules:

- Put the switch on `Config.Debug` (`src/Config.cs`) and parse it in `Program.cs` beside `--seed`.
- **It must be inert at its default.** A run without the flag has to behave exactly as if the option
  did not exist; every one of these reads `?? <the normal behaviour>`.
- Add it to the `--help` block, to the flag table above, and say what it is *for* — the next reader
  needs to know which problem it solves, not just what it sets.

`--start-at` and `--period` were both added this way: the first because villages rarely spawn within
travel range, the second because the night door rule fires in one period out of six. `destinations
all` exists for the same reason — the plain `destinations` list is only the handful of vertices
bordering the spawn point, while travel range reaches far further.

### What `--cli` cannot check

- **Anything about pixels, except through `snap`**: `snap <file.png>` writes the next frame, so a
  menu's colours and layout can be looked at; it proves nothing by itself — read the image. Camera framing, the glyph atlas, sky/cloud rendering, and whether the
  3D sphere looks right. `dump` sees the terminal cell grid, not the framebuffer. **`--record <dir>`
  can**: the same driver, filmed, hidden and silent — extract a frame from `game.mkv` at a time read
  off `timeline.jsonl` and look at it. It accepts only what a player can do (no `strategy`), and every
  click goes through the real pointer path, ray-picking included. See the `video` skill. This now includes
  the world-selection sky: a script can prove which moon it picked and which world that gave it, but
  not that the hovered moon lit up, that the chosen one vanished from the sky, or that the sphere
  stopped being drawn behind it. Those want an eye.
- **Ray picking**: `travel` injects a vertex index directly, bypassing
  `GlyphSphereCore.FindVertexByMagentaRayIntersection`. If that math breaks, scripts stay green
  while the game becomes unclickable. Keep one manual click-through in your release routine.
- **Narration quality**: `--playground` produces placeholder prose. A passing script proves flow,
  state and layout — never that the prompts still produce good writing.
- **Whether a pairing is a good one.** Which mind stands on which symbol is computed from the fit
  tables, with or without `--playground`, and under `--playground` without `--fit` every step asked
  is taken. A script proves the flow around a decision (what a card offers, the refusal
  `--refuse-focus` forces, a rule's refusal), not that Beast Sense *should* look at the
  wolf. That is the tables': `--fit-audit` checks them and `--fit-sample` writes decisions out to be
  read (the `audits` and `fit-data` skills).
- **How the trees look.** `inspect trees` and `inspect symbols` say what is on the map and what a
  click would do; whether the panel, the trunk and the shelf read well is `snap` and an eye.
