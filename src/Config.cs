using System;
using System.Collections.Generic;
using OpenTK.Mathematics;

namespace Cathedral;

/// <summary>
/// Centralized configuration for the entire application.
/// Contains all UI settings, colors, dimensions, and layout constants.
/// </summary>
public static class Config
{
    #region Randomness

    public static class Rng
    {
        /// <summary>
        /// Master seed for the entire playthrough — world layout, protagonist spawn,
        /// dice rolls, travel-path jitter, etc. all derive from it (see <see cref="GameRng"/>).
        ///
        /// <list type="bullet">
        /// <item><c>null</c> (default) → <see cref="BootSeed"/>, a constant. The launch itself is
        /// not where a world comes from any more: a run gets its seed from the moon it is started
        /// on, or from a save, and until then there is no world at all.</item>
        /// <item>a fixed integer → the exact same run can be replayed by making the same
        /// decisions, and the moon-selection screen is skipped since the world is already named.</item>
        /// </list>
        ///
        /// Set it here, or pass <c>--seed &lt;n&gt;</c> on the command line (the CLI flag
        /// overrides this value). The resolved seed is printed at startup, and a run's own seed is
        /// printed again when its world is built, so any world can be pinned afterwards.
        ///
        /// Note: this does not affect the LLM (its sampling is nondeterministic and carries
        /// no seed), nor RNG already seeded from world data such as NPC or location ids.
        /// </summary>
        public static int? Seed { get; set; } = null;

        /// <summary>
        /// The master seed a launch resolves to when nothing else names one.
        ///
        /// <para><b>A constant, not the clock.</b> It used to be <c>Environment.TickCount</c>, because
        /// the world was generated at startup and a fresh world each launch was the point. It is not
        /// generated at startup any more — a run takes its seed from the moon it is started on — so a
        /// time-based value here would leave one last source of launch-to-launch variation governing
        /// nothing anybody can see, and would make the seed printed at startup a different number
        /// every time for no reason. Every run is now reproducible from the moon it names.</para>
        /// </summary>
        public const int BootSeed = 1;

        /// <summary>
        /// True when the seed above was pinned on the command line with <c>--seed</c>, as opposed to
        /// being read back out of a save file (which <c>Program.cs</c> also writes into
        /// <see cref="Seed"/>, for a different reason).
        ///
        /// <para>The distinction is what the world-selection screen turns on. A new run normally
        /// picks its world by clicking a moon; a run whose seed was pinned on the command line has
        /// already been told which world to play, so the screen would have nothing to ask and is
        /// skipped. Testing <see cref="Seed"/> alone would skip it whenever a save merely existed —
        /// the save's seed is loaded into that same field so Continue can rebuild its world.</para>
        /// </summary>
        public static bool SeedPinned { get; set; } = false;
    }

    /// <summary>
    /// Switches that exist only to make a feature testable, set from command-line flags and never
    /// from gameplay. Anything here must be inert when left at its default, so a normal run behaves
    /// exactly as if the option did not exist.
    ///
    /// <para>Adding to this is expected: when a change is hard to reach from a <c>--cli</c> script —
    /// it needs a rare biome, a particular time of day, a specific roll — the fix is a new flag here
    /// plus a line in CLAUDE.md, not a hunt for a lucky seed.</para>
    /// </summary>
    public static class Debug
    {
        /// <summary>
        /// Time of day to arrive at every location with, instead of a random draw. Set by
        /// <c>--period &lt;dawn|morning|noon|afternoon|evening|night&gt;</c>. Night is the one that
        /// matters most: it is when every building's entry door is shut, and a random arrival hits it
        /// one visit in six.
        /// </summary>
        public static Game.Narrative.TimePeriod? ForcedPeriod { get; set; } = null;

        /// <summary>
        /// Whether the developer keyboard shortcuts respond. <b>False by default, in every build</b>:
        /// a development run has the shipped keyboard unless it passes <c>--developer-keys</c>, which a
        /// shipped build (<c>-p:Ship=true</c> defines SHIP) ignores. Off by default because the
        /// management screen's tabs answer to their initials (A, I, J, M, H, C), and several of those
        /// letters are developer keys too, which fire wherever the player is.
        ///
        /// <para>What it gates: the render-debug keys (D shader mode, M markers), the post-process
        /// tuning keys (F dither, G levels, H grain, J pulses), the debug camera (C, V), the
        /// window's diagnostic dumps (D, G), the narration's location map (Tab,
        /// <see cref="Game.LocationMap"/>), <b>and camera zoom (W, S)</b>.</para>
        ///
        /// <para>Zoom is in that list on purpose even though it is not a debug feature. The game
        /// frames its own camera — narration, travel and fights each set a distance — and a player
        /// who zooms out of that framing has no way back to it and reports the result as a bug.
        /// Rotation and re-centring (arrows, Space) stay: they cannot leave a state you cannot
        /// recover from.</para>
        ///
        /// <para><b>Escape is not gated</b> and never should be. It opens the pause menu and closes
        /// a reopened scene box; without it a player has no way out of a scene.</para>
        ///
        /// <para>Settable so a development run can turn them on (<c>--developer-keys</c>). In a SHIP
        /// build the handlers are still compiled in, but nothing turns it on.</para>
        /// </summary>
        public static bool DeveloperKeys { get; set; } = false;

        /// <summary>
        /// Whether to write the development log tree under <c>logs/</c> — a directory per LLM
        /// session, a subdirectory per slot, a further one per request holding the prompt, the
        /// full context, the reply and its timings, plus the narration-graph dumps.
        /// <b>False in a shipped build.</b>
        ///
        /// <para>That tree is a development instrument: it is how a prompt regression is found,
        /// and it is worth thousands of files. A player has no use for it, it grows without bound
        /// (~7 files and 71 KB per LLM request), and it contains the full text of everything the
        /// model was asked and answered.</para>
        ///
        /// <para>What a shipped build writes instead is <c>log.txt</c> — one file, replaced each
        /// launch, holding the console output and llama-server's output together. That is the file
        /// a player can attach to a bug report, and it is written in both builds. See
        /// <see cref="GameLog"/>.</para>
        /// </summary>
        public static bool VerboseFileLogging { get; set; } =
#if SHIP
            false;
#else
            true;
#endif

        /// <summary>
        /// Compute device for the language model, overriding both the player's setting and the
        /// first-run probe. Set by <c>--cpu</c> (and <c>--gpu</c>).
        ///
        /// <para>It lives here rather than being written into <see cref="UserSettings"/> because
        /// flags are parsed before <c>UserSettings.Load()</c> runs, so a flag that wrote to the
        /// settings object would be silently overwritten by the file a moment later. It also
        /// <i>should</i> not persist: <c>--cpu</c> is one run's instruction, not a change to what
        /// the player chose.</para>
        ///
        /// <para>Null means "no override" — the settings and the probe decide, exactly as if the
        /// flag did not exist.</para>
        ///
        /// <para>Qualified with <c>global::</c> because <see cref="Config.LLM"/> — the sampling
        /// settings nested in this same class — shadows the <c>Cathedral.LLM</c> namespace here.</para>
        /// </summary>
        public static global::Cathedral.LLM.LlamaComputeDevice? ForcedLlmDevice { get; set; } = null;

        /// <summary>
        /// <c>--llm-threads &lt;n&gt;</c>: llama-server's <c>-t</c> for this run, over the saved setting —
        /// what lets a measurement run at a player's thread count on a machine with more cores. Null
        /// leaves the setting (and llama.cpp's own default) in charge.
        /// </summary>
        public static int? ForcedLlmThreads { get; set; } = null;

        /// <summary>
        /// <c>--llm-seed &lt;n&gt;</c>: a sampler seed sent with every request, so two measured runs of one
        /// script take the same narrative path. Null sends none, as the game always has.
        /// </summary>
        public static int? LlmSeed { get; set; } = null;

        /// <summary>
        /// <c>--no-chronicler</c>: the journal records as usual but no background session writes it up —
        /// the "without" half of measuring what the chronicler costs the narration.
        /// </summary>
        public static bool ChroniclerDisabled { get; set; } = false;

        /// <summary>
        /// Biome or location name to place the protagonist on at world generation, e.g. "village".
        /// Set by <c>--start-at &lt;name&gt;</c>. Matched case-insensitively as a substring; ignored
        /// when nothing in the world matches.
        /// </summary>
        public static string? StartAt { get; set; } = null;

        /// <summary>
        /// Forces every world to be generated as this variant, whatever variant its seed names. Set
        /// by <c>--world-variant &lt;id&gt;</c> ("drowned", "montane"...).
        ///
        /// <para><b>What it is for.</b> A variant is otherwise reached only by finding a moon that
        /// happens to be it, and there are ten variants over three hundred and eighty moons. This is
        /// how a playtest looks at one on purpose, and how <c>--world-variant-audit</c>'s findings can
        /// be walked rather than only read.</para>
        ///
        /// <para><b>A save made under this flag will not continue without it.</b> The variant is part
        /// of the world's identity and is written into the save; continuing on a mismatch is refused
        /// rather than dropping the player into terrain that is not the terrain they left.</para>
        ///
        /// <para>Inert at its default of null: the seed decides, as it does in a shipped build.</para>
        /// </summary>
        public static string? WorldVariant { get; set; } = null;

        /// <summary>
        /// Forces every scene to be built as though it were this location id, whatever vertex the
        /// protagonist actually stands on. Set by <c>--location-id &lt;n&gt;</c>.
        ///
        /// <para><b>What it is for.</b> A scene is a pure function of its location id
        /// (<c>SceneFactory.CreateSeededRandom(locationId)</c>), so the id decides the layout, the
        /// room names, the objects and the people — a village rolls a Chain or a Hub with entirely
        /// different rooms depending on it. That makes every other targeting flag id-dependent:
        /// <c>--start-area "Alehouse Store"</c> and <c>--observe-only "Shelving Rack"</c> name things
        /// that exist in *some* villages.</para>
        ///
        /// <para><c>--verb-probe</c> reports the situations that reach each verb by sampling ids
        /// 0…N. Without this flag a test written from that report is aimed at a location the game
        /// will never build — <c>--start-at village</c> lands on whatever vertex the world generated,
        /// and its id is not one of the sampled ones. Pinning the id is what makes the probe's
        /// findings and the run agree, and so what makes a generated verb test hit its verb.</para>
        ///
        /// <para>Inert at its default of null: the vertex index is used, exactly as before.</para>
        /// </summary>
        public static int? LocationId { get; set; } = null;

        /// <summary>
        /// Forces which scene factory builds every location, ignoring the biome under the avatar.
        /// Set by <c>--location-type &lt;name&gt;</c> ("forest", "village", "cave"…).
        ///
        /// <para><b>Why <c>--start-at</c> is not enough.</b> That flag walks the generated world
        /// looking for a matching biome, and when the world does not contain one within reach it
        /// shrugs and uses the normal spawn. At seed 42 there is no forest near the start, so every
        /// test written for a forest ran in a plain — and, since <c>--location-id</c> pins the id but
        /// not the factory, went on to build the wrong factory at the right number.</para>
        ///
        /// <para>Together with <see cref="LocationId"/> this gives a test complete control: the
        /// factory and the id decide the whole scene, so the world need not contain the biome at all.
        /// That is what makes a verb test independent of world generation.</para>
        ///
        /// <para>Inert at its default of null.</para>
        /// </summary>
        public static string? LocationType { get; set; } = null;

        /// <summary>
        /// Area inside a location to open narration in, e.g. "pigsty". Set by
        /// <c>--start-area &lt;name&gt;</c>. Matched case-insensitively as a substring of the area's
        /// display name; ignored when the location has no such area, so it is harmless to leave on
        /// while moving between locations.
        ///
        /// <para><c>--start-at</c> gets a script to the right location; this gets it to the right room.
        /// Without it a script arrives in whichever area the factory built first — a farm's courtyard —
        /// and reaching anything else means walking there through observation, thinking and an action
        /// per step, with the persona choosing what is observable at each one. Anything that lives in a
        /// specific room (a pigsty's pigs, a smithy's anvil) is otherwise a long approach away.</para>
        /// </summary>
        public static string? StartArea { get; set; } = null;

        /// <summary>
        /// Pins every NPC to one area for the whole day, instead of following their schedule. Set by
        /// <c>--npc-static</c>.
        ///
        /// <para><b>What it is for.</b> A schedule sends somebody to their bed, their workplace and
        /// two or three other rooms across the six periods, drawn from the location seed — so "where
        /// is the brewer at dawn?" has an answer that depends on the location id and the hour, and
        /// nothing about it is guessable when writing a test. Every NPC verb (stalk, provoke,
        /// pickpocket, meet_stranger, attack …) has to find its person before it can do anything, and
        /// a test that names the wrong room finds an empty one.</para>
        ///
        /// <para>This removes the variable: the NPC is where the schedule puts them at their busiest
        /// hour, at every hour. Run <c>--verb-probe</c> with the same flag and its reported rooms are
        /// the rooms the run will use.</para>
        ///
        /// <para>Inert at its default of false — schedules are followed exactly as before, so nothing
        /// about a normal run changes.</para>
        /// </summary>
        public static bool NpcStatic { get; set; } = false;

        /// <summary>
        /// Opens no audio device at all: no music, no sound effects, no loading wash.
        ///
        /// <para>For test runs. The suite launches the game a hundred-odd times, and every one of
        /// them starts its ambience — so a full run is an hour of music from windows nobody is
        /// looking at, several of them overlapping. <c>run_tests.sh</c> passes this on every script.</para>
        ///
        /// <para>Implemented by not opening the MIDI device rather than by turning a volume down,
        /// because that is a state the engine already supports and handles everywhere: a machine with
        /// no MIDI device runs this path in production. Nothing else has to learn about silence.</para>
        ///
        /// <para>Inert at its default of false.</para>
        /// </summary>
        public static bool Silent { get; set; } = false;

        /// <summary>
        /// Which audio path to take (<c>--audio winmm|openal</c>). Null means the platform's own:
        /// WinMM and the system MIDI synth on Windows, OpenAL with an in-process SoundFont synth
        /// everywhere else. Exists so the OpenAL path can be heard on Windows beside the one players
        /// have always had. Inert at its default of null. See <see cref="Cathedral.Audio.AudioOutput"/>.
        /// </summary>
        public static Cathedral.Audio.AudioBackend? AudioBackend { get; set; } = null;

        /// <summary>
        /// A SoundFont to use instead of <c>assets/audio/soundfont.sf2</c> (<c>--soundfont &lt;file&gt;</c>),
        /// for comparing candidates on the OpenAL path. Inert at its default of null.
        /// </summary>
        public static string? SoundFontPath { get; set; } = null;

        /// <summary>
        /// Which music engine plays (<c>--music-engine synth|legacy</c>): the hierarchical composer and
        /// the game's own synthesiser, or the first engine and the system MIDI synth. The legacy one is
        /// kept so the two can be compared in play. See <see cref="Cathedral.Audio.AmbianceEngine"/>.
        /// </summary>
        public static Cathedral.Audio.MusicEngineKind MusicEngine { get; set; } = Cathedral.Audio.MusicEngineKind.Synth;

        /// <summary>
        /// <c>--music-clean</c>: the synthesiser without its wear (the reduced rate and bits and the
        /// rare faults, <see cref="Cathedral.Audio.Music.Wear"/>), for comparison.
        /// </summary>
        public static bool MusicClean { get; set; } = false;

        /// <summary>
        /// Opens the game window but never shows it. Set by <c>--hidden</c>; <c>run_tests.sh</c>
        /// passes it on every script, for the same reason it passes <c>--silent</c>: a full run
        /// launches the game a hundred-odd times, and each launch otherwise puts a window on screen
        /// and takes the keyboard focus off whatever the developer was doing.
        ///
        /// <para>Implemented as <c>StartVisible = false</c> on the window rather than as a minimised
        /// state. The GL context is created either way, so rendering, the glyph atlas and every mode
        /// still run exactly as they do in a visible run - and <c>dump</c> reads the terminal cell
        /// grid on the CPU rather than the framebuffer, so nothing a script asserts on depends on the
        /// window being mapped. Minimising instead would leave frame presentation at the driver's
        /// discretion, which is a difference between test and play for no gain.</para>
        ///
        /// <para>Two differences from a visible window, both for the suite's parallel pool: the loop
        /// runs at a fixed 60 frames a second without vsync, and only one frame in six is drawn
        /// (<c>GlyphSphereCore.HiddenDrawInterval</c>) — the update half of every frame still runs, so
        /// the CLI's frame-counted waits see the same game. A dozen hidden instances drawing every
        /// frame contended for the driver until each ran about six times slower than alone. A
        /// recording (<c>--record</c>) draws every frame regardless.</para>
        ///
        /// <para>Deliberately not implied by <c>--cli</c>: watching a script drive the game is how
        /// most CLI problems get diagnosed, and taking that away by default would be a poor trade.
        /// Inert at its default of false.</para>
        /// </summary>
        public static bool HiddenWindow { get; set; } = false;
        /// <summary>
        /// Settles every dialogue as an immediate success instead of holding it. Set by
        /// <c>--auto-dialogue</c>.
        ///
        /// <para>A dozen verbs do nothing themselves — they open a conversation, and the tree decides
        /// what follows. Without this, a test for the <i>verb</i> has to walk somebody else's tree to
        /// reach its own assertion, and is broken by any re-authoring of that tree. With it, the verb
        /// test asserts about the verb; the trees are covered separately by
        /// <c>cli/_systems/dialogue_*.cli</c>, which drive them properly.</para>
        ///
        /// <para>See <c>DialogueAutoResolve</c>: it performs exactly the writes a won conversation
        /// makes, so nothing reading the world afterwards can tell the difference.</para>
        ///
        /// <para>Inert at its default of false.</para>
        /// </summary>
        public static bool AutoDialogue { get; set; } = false;

        /// <summary>
        /// Starts every NPC at this affinity with the protagonist instead of Stranger. Set by
        /// <c>--npc-affinity &lt;level&gt;</c> (<c>distant_acquaintance</c>, <c>close_friend</c>…).
        ///
        /// <para>Six verbs are gated on already knowing somebody — <c>propose_to_buy</c>,
        /// <c>propose_to_sell</c>, <c>propose_to_join</c>, <c>request_job</c>,
        /// <c>strengthen_relationship</c> and the trade modes behind them all want
        /// DistantAcquaintance or better. Earning that in-script means holding a whole conversation
        /// first and winning its roll, which makes the test a test of <i>that</i> conversation.</para>
        ///
        /// <para>Seeded when a location's affinity store is first handed out, so it behaves exactly
        /// like a relationship built in play — including persisting, since it lands in the same
        /// backing store. Inert at its default of null.</para>
        /// </summary>
        public static Game.Dialogue.Affinity.AffinityLevel? NpcAffinity { get; set; } = null;

        /// <summary>
        /// Makes every NPC count the protagonist an enemy from the start. Set by <c>--npc-hostile</c>.
        ///
        /// <para>The counterpart to <see cref="NpcAffinity"/>, for the verbs that need somebody who
        /// already wants to fight: <c>reconcile</c> and <c>appease</c> apply only to an enemy (or an
        /// annoying acquaintance). <c>--spawn-beast</c> covers the beast case, but a wolf cannot be
        /// reconciled with — that tree needs somebody who can speak — and earning a human enemy in
        /// script means committing a crime, being caught, losing the confrontation and walking out of
        /// the resulting fight.</para>
        ///
        /// <para>Seeded into the same enemy store gameplay writes to, so it reads back exactly like a
        /// grudge earned in play. Inert at its default of false.</para>
        /// </summary>
        public static bool NpcHostile { get; set; } = false;

        /// <summary>
        /// Restricts what an observation phase may look at to objects whose name contains this, e.g.
        /// "pig". Set by <c>--observe-only &lt;name&gt;</c>. Null (the default) offers the whole scene,
        /// exactly as before.
        ///
        /// <para>A script's click on a KIND of thing (<c>click observe person</c>) lands on the first
        /// anonymous symbol of that kind, one out of a dozen — so a script that wants to act on a
        /// particular thing would hang on their order. This puts the one named first. Ignored where
        /// nothing of the kind matches (the first of the kind is taken again), so an area without the
        /// named object still answers. Read by the script driver only: a click by hand is on one
        /// symbol and is not narrowed.</para>
        /// </summary>
        public static string? ObserveOnly { get; set; } = null;

        /// <summary>
        /// Suppresses random travel encounters. Set by <c>--no-encounters</c>. Inert at its default
        /// of false: a run without the flag rolls for encounters exactly as it always did.
        ///
        /// <para>For scripted runs. A CLI script that travels somewhere and waits for
        /// <c>LocationInteraction</c> has no way to know an encounter has put the game in
        /// <c>EncounterPrompt</c> instead, so it sits there until its timeout and reports a failure
        /// that has nothing to do with what it was testing. The encounter is not the thing under
        /// test; being able to turn it off is what makes everything else testable.</para>
        /// </summary>
        public static bool NoEncounters { get; set; } = false;

        /// <summary>
        /// Lets a world-map click on the vertex the avatar is already standing on re-enter that
        /// location. Set by <c>--allow-reentry</c>.
        ///
        /// <para>The game refuses it: arriving somewhere <b>already</b> opens it
        /// (<c>OnProtagonistArrived</c> starts the interaction itself), so clicking your own vertex is
        /// only ever a way back into the place you have just walked out of — and a visit is meant to
        /// cost a journey. Every trip therefore goes somewhere new.</para>
        ///
        /// <para>For scripted runs, where it is the opposite of a nuisance: a script has to enter a
        /// location from a cold start, and the spawn vertex is the only one it can name without
        /// knowing what the seed generated. This is what <c>travel here</c> needs, so
        /// <c>run_tests.sh</c> passes it on every script. Inert at its default of false.</para>
        /// </summary>
        public static bool AllowReentry { get; set; } = false;

        /// <summary>
        /// Days to push the world clock forward once the run reaches the world map, on top of
        /// whatever travel and work have accrued. Set by <c>--advance-days &lt;n&gt;</c>.
        /// Inert at its default of 0.
        ///
        /// <para>For scripted runs. <see cref="Game.Narrative.GameClock"/> only moves on travel
        /// arrival and work stints, and a wound takes 100–1000 days to close — so without this a
        /// script that wants to see healing happen has to simulate years of journeys. Applied once,
        /// at the first entry to the world view, and then cleared.</para>
        /// </summary>
        public static double AdvanceDays { get; set; } = 0;

        /// <summary>
        /// Fills all four humor queues with black bile right after character creation, so the next
        /// journey starves the protagonist. Set by <c>--black-bile</c>. Inert at its default.
        ///
        /// <para>Starvation is the one death a script cannot otherwise stage. Old age is reachable
        /// with <c>--advance-days</c> (applied just before the old-age check) and death by wounds
        /// with <c>--start-fight</c> plus <c>fight-end death</c>, but souring the humors takes a
        /// whole run of bad organs and long journeys. A critical queue is a state the engine already
        /// handles — every consumption path checks for it — so this only forces the state, it does
        /// not special-case the death.</para>
        /// </summary>
        public static bool BlackBile { get; set; } = false;

        /// <summary>
        /// Modi mentis to grant the protagonist after character creation, and the level to set them
        /// to. Set by <c>--grant-mm &lt;id[,id…]&gt;[:level]</c>. Null means grant nothing.
        ///
        /// <para>For scripted runs. Fighting skills are gated behind their modi mentis, so without
        /// this a script cannot reach the buffs at all — and cannot exercise both ends of the
        /// level-derived vital-heat curve, which is the whole of a buff's cost model.</para>
        /// </summary>
        public static (string Id, int Level)[]? GrantModiMentis { get; set; } = null;

        /// <summary>
        /// The opinions of history every person of a place holds, in place of the ones drawn for them
        /// (<c>NpcHistory</c>): ids, or the names <c>HistoryStaging</c> knows. Set by <c>--npc-opinion</c>.
        /// </summary>
        public static System.Collections.Generic.IReadOnlyList<string>? NpcOpinions { get; set; } = null;

        /// <summary>
        /// Organ part scores to set when the protagonist is accepted, by part id, organ id or "all".
        /// Set by <c>--organs</c>. Applied before memory and humors are derived from the scores, and
        /// regardless of the creation point budget — a starting condition, like the rest of this class.
        /// Inert at null.
        /// </summary>
        public static (string Target, int Score)[]? Organs { get; set; } = null;

        /// <summary>
        /// Humors to fill the protagonist's queues with on acceptance: (queue or "all", humor name).
        /// Set by <c>--humors</c>. Inert at null.
        /// </summary>
        public static (string Queue, string Humor)[]? Humors { get; set; } = null;

        /// <summary>
        /// Creature to fight immediately on reaching the world map, e.g. "wolf". Set by
        /// <c>--start-fight &lt;creature&gt;</c>. Null means no debug fight.
        ///
        /// <para>For scripted runs, and the flag the rest of the fight work depends on: the only
        /// real ways into a fight are a random travel encounter (which every script disables with
        /// <c>--no-encounters</c>) and provoking a location NPC through a conversation and a check.
        /// Neither is a reasonable prerequisite for testing combat itself.</para>
        /// </summary>
        public static string? StartFight { get; set; } = null;

        /// <summary>
        /// Creature to force a travel encounter with on the <b>final</b> step of the next journey,
        /// e.g. "wolf". Set by <c>--encounter-on-arrival &lt;creature&gt;</c>. Fires once and clears
        /// itself. Null means no forced encounter, which is how every ordinary run behaves.
        ///
        /// <para>For scripted runs, and it covers a case no other flag reaches. The last step of a
        /// path raises <c>ProtagonistSteppedToVertex</c> and <c>ProtagonistArrivedAtLocation</c> from
        /// the <em>same</em> <c>UpdateMovement</c> call, so an encounter rolled there begins with the
        /// arrival already announced and the interface's path already cleared — the one arrangement
        /// in which winning the fight has no journey left to finish. It stranded the game in
        /// <c>Traveling</c> over a cleared terminal, and a random roll reaches it about once in a
        /// hundred journeys.</para>
        ///
        /// <para>Deliberately honoured <b>before</b> <see cref="NoEncounters"/>, so a script can
        /// suppress the random rolls and still stage this one.</para>
        /// </summary>
        public static string? EncounterOnArrival { get; set; } = null;

        /// <summary>
        /// Creature for a travel encounter forced on the first step of the next journey that is
        /// <b>not</b> its last, once. Set by <c>--encounter-mid-journey &lt;creature&gt;</c>.
        ///
        /// <para>The twin of <see cref="EncounterOnArrival"/>: winning here resumes a journey that
        /// still has a path to walk, which is the branch every player meets and no script did —
        /// <see cref="NoEncounters"/> switches the random rolls off. It walked the rest of the way
        /// over an opaque-black terminal. Honoured before <see cref="NoEncounters"/>, as its twin is.</para>
        /// </summary>
        public static string? EncounterMidJourney { get; set; } = null;

        /// <summary>
        /// Beast archetype to add to every scene as it is built, e.g. "wolf". Set by
        /// <c>--spawn-beast &lt;name&gt;</c>. Null means add nothing.
        ///
        /// <para>For scripted runs. Every beast a wilderness factory places is rolled (a wolf 10–20%
        /// of the time, a boar 25–40%) and then given a roaming schedule, so whether one is standing
        /// where the script opens is two coin flips deep — and the beast is the whole subject of
        /// appease/tame. This puts one in the opening area at every period, flagged an enemy by the
        /// same first-contact pass that flags a rolled one.</para>
        /// </summary>
        public static string? SpawnBeast { get; set; } = null;

        /// <summary>
        /// Verb id of the act a thought must come to, e.g. "tame". Set by
        /// <c>--goal-only &lt;verb-id&gt;</c> and by the CLI's <c>goal</c> command, which is what a
        /// script uses when the goal has to change between steps. Null (the default) leaves a
        /// thinking mind its best-fitting offer.
        ///
        /// <para>A click on a <c>?</c> takes that mind's best offer, so a script that means to
        /// appease — and then to tame — a beast affording a dozen acts would get whichever the mind is
        /// most drawn to. With the pin the thought is of the named verb: the mind's own offer of it,
        /// another mind's, or any act of that verb the element affords
        /// (<c>NarrativeController.PickOffer</c>). When the element affords none the best offer is
        /// taken and the miss is recorded (<c>DebugFlagAudit</c>).</para>
        /// </summary>
        public static string? GoalOnly { get; set; } = null;

        /// <summary>
        /// Modus mentis id of the one MEANS that stands beside a thought — the action modus mentis
        /// asked to carry the act out. Set by <c>--means-only &lt;mm-id&gt;</c> and the CLI's
        /// <c>means</c> command. Null (the default) leaves the three best fitted
        /// (<c>NarrativeController.RankMeans</c>).
        ///
        /// <para>Needed because willingness rules refuse by kind of mind: examining is refused by
        /// any action modus mentis without the Observation function, so a script that means to examine
        /// is otherwise at the mercy of which of the kit's action modi mentis ranks first.</para>
        /// </summary>
        public static string? MeansOnly { get; set; } = null;

        /// <summary>
        /// The mind paired with a symbol turns away from what it is asked to look at, as if it fitted
        /// the thing too poorly. Set by <c>--refuse-focus</c>. False (the default) leaves the answer to
        /// the fit (<c>NarrativeController.DecideLook</c>). A speaking mind asked about a person is
        /// not touched by it.
        ///
        /// <para><c>--playground</c> without <c>--fit</c> takes every step asked, so without this the
        /// turned-away branch — the refusal, final for the visit — cannot be reached by such a
        /// script.</para>
        /// </summary>
        public static bool RefuseFocus { get; set; } = false;

        /// <summary>
        /// Whether the scene box opens by itself — on arrival, on the first stand in an area at an
        /// hour, on a change of hour (<c>NarrativeController.Scenery</c>). On for a player. Under
        /// <c>--cli</c> it is off unless <c>--scene-observation</c> is passed, as saving is: every
        /// script written before it would otherwise meet a box at its first click and sit out its
        /// timeout. The scene can still be opened again from the eye before the area's name whether or not it opened.
        /// </summary>
        public static bool SceneObservation { get; set; } = true;

        /// <summary><c>--scene-observation</c>: open the scene box under <c>--cli</c> too.</summary>
        public static bool SceneObservationForced { get; set; } = false;

        /// <summary>
        /// <c>--tree-growth</c>: grow the tree of thoughts a cell at a time under <c>--cli</c> too,
        /// as a player sees it. Under <c>--cli</c> it is otherwise whole at once, as a walk is.
        /// </summary>
        public static bool TreeGrowthForced { get; set; } = false;

        /// <summary>
        /// <c>--picture-reveal</c>: draw a box's picture (a place's or a mind's) a step at a time under
        /// <c>--cli</c> too, as a player sees it. Under <c>--cli</c> it is otherwise whole at once.
        /// </summary>
        public static bool PictureRevealForced { get; set; } = false;

        /// <summary>
        /// <c>--portrait-frames</c>: film a face being made under <c>--cli</c> too, its loading frames shown as a
        /// player sees them. Under <c>--cli</c> a face is otherwise drawn without them (a third less work), and
        /// only the finished picture is ever shown: a script waits for it in any case.
        /// </summary>
        public static bool PortraitFramesForced { get; set; } = false;

        /// <summary>
        /// How many means asked to carry an act out still answer "unwilling", counted down as they are
        /// asked (only those a refusal is left to). Set by <c>--refuse-means &lt;n&gt;</c>.
        /// Zero (the default) leaves the answer to the fit, or to "willing" where the fit does not decide.
        ///
        /// <para>The playground without <c>--fit</c> never refuses, so without this an action modus
        /// mentis's refusal cannot be reached by such a script. A count rather than a switch, because
        /// a test wants the next means asked to take the act on.</para>
        /// </summary>
        public static int RefuseMeans { get; set; } = 0;

        /// <summary>
        /// Under <c>--playground</c>, lets the fit decide as it does in play: a mind may turn from a
        /// thing, an act may go unthought, a means may be unwilling. Set by <c>--fit</c>. False (the
        /// default) has the playground take every step asked of it, so a script's course does not
        /// hang on which minds a seed dealt. Which mind stands on which symbol is the fit's either
        /// way, and so is every coded rule.
        /// </summary>
        public static bool FitDecides { get; set; } = false;

        /// <summary>
        /// How a means that takes an act on takes it, in place of what the fit says: eager (−1 difficulty)
        /// or reluctant (+1). Set by <c>--willingness &lt;eager|willing|reluctant&gt;</c>; null (the default)
        /// leaves it to the fit, or to "willing" where the fit does not decide. The coded rules and
        /// <c>--refuse-means</c> still answer first.
        ///
        /// <para>The difficulty of an action is the verb's base plus this modifier, and difficulty 0 rolls
        /// no dice, so this is how a script reaches both ends of it: an eager means taking a difficulty-1 act
        /// to 0 (no roll), and a reluctant one raising a difficulty-0 act to 1 (rolled, and so able to fail).</para>
        /// </summary>
        public static Cathedral.Game.Narrative.Willingness? WillingnessOverride { get; set; } = null;

        /// <summary>
        /// The kind of failure penalty a failed act must draw: <c>wound</c>, <c>get_lost</c>,
        /// <c>waste_time</c> or <c>lose_focus</c>. Set by <c>--penalty-only &lt;kind&gt;</c>. Null (the
        /// default) draws from the verb's whole table.
        ///
        /// <para>The draw is uniform over a table of one to seven entries, so a script that means to
        /// see the way lost — or the hour wasted — is otherwise asserting on a coin flip. A table with
        /// no entry of that kind is a <c>DebugFlagAudit</c> miss.</para>
        /// </summary>
        public static string? PenaltyOnly { get; set; } = null;
    }

    #endregion

    #region Terminal Configuration
    public static class Name {
        /// <summary>Stylised lowercase, as the main menu draws it.</summary>
        public const string GameTitle = "proscribed palimpsest";

        /// <summary>
        /// Title case, for the OS window title bar — the one place the name appears outside the
        /// game's own typography, next to every other application's. Kept here rather than written
        /// at the window so the launchers cannot drift from the menu, which is how the title bar
        /// came to read "Cathedral - Location Travel Mode" in a shipped build.
        /// </summary>
        public const string WindowTitle =
#if DEMO
            "Proscribed Palimpsest (Demo)";
#else
            "Proscribed Palimpsest";
#endif

        public const string Chapter = "Volume 9";
        public const string ChapterSubtitle = "Of Golden Pigment in the Skin";
    }

    /// <summary>
    /// The demo build: the full game, with a limited number of runs. See <see cref="DemoLimit"/>.
    /// Compiled in by <c>package.ps1 -Demo</c> (the DEMO constant); <c>--demo</c> in development.
    /// </summary>
    public static class Demo {
        /// <summary>Runs a demo installation may start. A run is spent when a world is confirmed.</summary>
        public const int MaxRuns = 3;

        /// <summary>Where the menu sends a player whose runs are spent.</summary>
        public const string StorePage = "edmond00.itch.io/proscribed";
    }
    
    public static class Terminal
    {
        // Font configuration
        public const string FontPath = "assets/fonts/FreeMono.ttf";
        public const string FallbackFontPath = "assets/fonts/DejaVuSansMono.ttf";
        
        /// <summary>
        /// Characters the fallback font draws <b>better</b> than the main one. A preference only:
        /// which font can draw a character at all is asked of the fonts themselves
        /// (<c>Terminal.GlyphFonts.Choose</c>), so a character only the fallback font has needs no
        /// entry here, and an entry the fallback font lacks is drawn by the main font. Listing was
        /// once what routed a character, and a character listed for a font without it — or unlisted
        /// while only the fallback had it — drew as an empty box. <c>tools/glyph_audit.py</c> checks.
        /// </summary>
        public static readonly HashSet<char> FallbackGlyphs = new HashSet<char>
        {
            // Add characters here that need fallback font
            // Example: '█', '▓', '▒', '░', etc.
            '♞', '⚓',
            '✗', '✓', '❝', '⚒', // location map: a failure, a success, speech, an implement
            '⨯', // U+2A2F — vector cross used for the forbidden-travel flash on the world sphere
            '⎊', '◉', '⊚', // coin denomination glyphs (gold / silver / copper)
        };
        
        // Main terminal dimensions
        public const int MainWidth = 100;
        public const int MainHeight = 100;
        public const int MainCellSize = 35;
        public const int MainFontSize = 35;

        /// <summary>
        /// How many atlas texels the terminal rasters per <see cref="MainCellSize"/> pixel. The
        /// atlas is drawn at this multiple of the cell and font size and minified back down by the
        /// GPU; <b>every size on this class stays in cell units</b>, because <c>GlyphAtlas</c>
        /// applies the factor inside its own constructor and nothing outside it reads the raster
        /// size. Two windows also size themselves off <see cref="MainCellSize"/> directly
        /// (<c>FightAreaTestLauncher</c>, <c>ImageToTextModeLauncher</c>), which is exactly why the
        /// factor lives in the atlas and not in this constant.
        ///
        /// <para><b>It exists because a 1:1 raster has no detail left to give.</b> The grid is
        /// 100x100, so a 1440-tall panel is a 14px cell and a die — quad-scaled to about 23px — was
        /// being rastered into 35 and minified to 23. Its pips were three source pixels across,
        /// which is not enough to resolve a pip from the rule beside it however thin the
        /// emboldening pen is set: at that size the pen was the whole difference between a 5px pip
        /// and a 3px one, and 3px still blurred back into a blob. Rastering at 70 and letting
        /// minification average it down is what actually separates them.</para>
        ///
        /// <para><b>This is worth nothing without mipmaps and must not be raised without them.</b>
        /// A plain <c>Linear</c> min filter samples a 2x2 texel neighbourhood no matter how far it
        /// is minifying, so at 3x it reads two texels in every three and drops the rest — that is
        /// undersampling, and it aliases and shimmers rather than smoothing. The averaging this
        /// depends on is the mip chain, which is why <c>CreateTexture</c> builds one and filters
        /// <c>LinearMipmapLinear</c>. <see cref="GlyphAtlasPadding"/> is the other half: the mip
        /// levels this actually reaches must not blend one glyph into its neighbour.</para>
        /// </summary>
        public const int AtlasSupersample = 2;

        /// <summary>
        /// Transparent gutter between atlas cells, in cell units — the atlas multiplies it by
        /// <see cref="AtlasSupersample"/> like everything else it rasters.
        ///
        /// <para>It was 2 texels, which is the right answer for a bilinear sample off the base
        /// level and the wrong one once there is a mip chain: each level halves the gutter, so a
        /// 2-texel gutter is gone by level 2 and coarse levels start averaging a neighbouring
        /// glyph into this one's edge. 4 cell units is 8 texels at the shipped supersample, which
        /// still leaves 2 clear texels at level 2 — past the level a 100x100 grid on a 4K panel
        /// asks for, and past the level a 1200x900 window asks for either.</para>
        /// </summary>
        public const int GlyphAtlasPadding = 4;
        
        // Popup terminal dimensions
        public const int PopupWidth = 40;
        public const int PopupHeight = 40;
        public const int PopupCellSize = MainCellSize;

        // ── Glyph rendering ──────────────────────────────────────────────────
        //
        // The three below are the only knobs the player has over how readable the terminal text
        // is, and they are the reason none of them is a const: the Settings screen writes them
        // live. GlyphScale and GlyphAlphaGamma are uniforms set on every frame, so a write here
        // shows on the next one; GlyphStrokeFactor is baked into the atlas raster and a write
        // must be followed by GlyphAtlas.Rebuild(). See UserSettings.GlyphWeight for what is
        // persisted, and SettingsMenuRenderer for the rows.
        //
        // The grid itself is deliberately NOT adjustable. Cell size is the window divided by
        // MainWidth/MainHeight, and every renderer hardcodes its rows and columns against that
        // 100x100 — the grid is part of the layout, not a setting. Fullscreen is the player's
        // lever over cell size.

        /// <summary>
        /// The weight ladder the Settings screen offers, from hairline to heavy.
        ///
        /// <para><b>One row, two constants, on purpose.</b>
        /// <see cref="GlyphStrokeFactor"/> and <see cref="GlyphAlphaGamma"/> are two halves of one
        /// fix that bite at opposite ends of the cell-size range — the stroke is what carries a
        /// large cell, where there is little partial coverage for the gamma to lift, and the gamma
        /// is what carries a small one, where a stem is mostly skirt. A player cannot tell which
        /// half their panel needs, and offered as two rows the obvious thing to do with them is
        /// set one against the other. So they move together and the player sees a single weight.</para>
        ///
        /// <para>The ends are the documented failure modes rather than arbitrary limits: past
        /// ~0.04 of stroke the counters of '@', '8' and '%' begin to close at small cell sizes,
        /// and much below 0.7 of gamma the anti-aliased skirt stops reading as an edge and the
        /// text turns blocky. A player who walks to either end gets an ugly result, not a broken
        /// one — which is the right thing for a knob whose whole purpose is to be pushed until it
        /// looks right on a panel nobody here has seen.</para>
        ///
        /// <para>Declared <b>before</b> the three fields below, and that is load-bearing: static
        /// field initializers run in declaration order, so a table declared after the fields that
        /// read it is still null when they initialize.</para>
        /// </summary>
        public static readonly (string Label, float Stroke, float Gamma)[] GlyphWeightSteps =
        {
            ("THIN",   0.000f, 1.00f),
            ("LIGHT",  0.010f, 0.85f),
            ("NORMAL", 0.020f, 0.75f),   // the shipped default — see GlyphWeightDefaultStep
            ("BOLD",   0.030f, 0.68f),
            ("HEAVY",  0.040f, 0.62f),
        };

        /// <summary>Index into <see cref="GlyphWeightSteps"/> of the default, unchanged weight.</summary>
        public const int GlyphWeightDefaultStep = 2;

        // Bounds for the glyph-size row.
        //
        // The ceiling was 1.30, on the reasoning that box-drawing glyphs fill their cell and so
        // collide before letters do. Measured against the atlas raster, that is the wrong way
        // round: in FreeMono a '─' and a '█' are 0.66 cell WIDE, so a popup frame is gapped at
        // every setting and only goes solid at 1.52 — which is why the borders read as dotted.
        // The widest letters ('A', 'M') are 0.63 and touch across at 1.59. What genuinely
        // overlaps is vertical, and it is prose rather than furniture: a 'j' is 0.86 cell tall
        // against a one-cell row pitch, so a descender reaches the line above at 1.17 — BELOW
        // the default. Brackets follow at 1.25, 'Q' at 1.35, 'g' and the digits at 1.46.
        //
        // So nothing new begins to break between 1.30 and 1.50; the interleaving is already
        // there at the default and grows smoothly. 1.50 is where two things arrive at once —
        // horizontal rules finally close up, and letters come within a twentieth of a cell of
        // touching across — which makes it the honest stopping place rather than an arbitrary
        // one. Past it, glyphs would begin to merge sideways as well, and that is a different
        // kind of ugly from tight leading.
        //
        // The row is a preference on a panel nobody here has seen, and the same argument the
        // weight ladder makes applies: a player who walks to the end should get an ugly result,
        // not a broken one.
        public const float GlyphScaleDefault = 1.20f;
        public const float GlyphScaleMin     = 1.00f;
        public const float GlyphScaleMax     = 1.50f;
        public const float GlyphScaleStep    = 0.05f;

        // Glyph scale relative to cell (1.0 = exact fit, >1.0 = slight overflow for natural look)
        public static float GlyphScale = GlyphScaleDefault;

        /// <summary>
        /// Emboldening: the glyph is stroked as well as filled when rastered into the atlas, with a
        /// pen this fraction of the raster font size wide (0 disables it). FreeMono Regular is a
        /// hairline face — at the 35px raster its stems are ~2px, and a stem that thin does not
        /// survive the trip to the screen. The atlas is rastered once at 35px and every cell is
        /// then MINIFIED to whatever the window gives it (a 100x100 grid in a 1200x900 window is a
        /// 9px cell; fullscreen on a 4K panel is ~22px), with bilinear filtering and no mipmaps.
        /// Under heavy minification the stem is smeared across two pixels and reads as a grey
        /// blur; under light minification it reads as the hairline it really is — which is why the
        /// text looks THINNER in fullscreen than in a window, though it is larger there.
        /// Thickening the raster fixes both, and it is the half that matters at large cell sizes,
        /// where there is little partial coverage for <see cref="GlyphAlphaGamma"/> to work with.
        /// Above ~0.04 the counters of '@', '8' and '%' start to close at small cell sizes.
        /// <para><b>Baked into the atlas.</b> Writing this without calling
        /// <c>GlyphAtlas.Rebuild()</c> changes nothing — the glyph set is unchanged, so the atlas
        /// does not notice.</para>
        /// </summary>
        public static float GlyphStrokeFactor = GlyphWeightSteps[GlyphWeightDefaultStep].Stroke;

        /// <summary>
        /// Exponent applied to the glyph's alpha in the fragment shader (1.0 disables it). Below 1
        /// it lifts the partially-covered pixels that minification produces, so an anti-aliased
        /// stem reads as a stroke rather than as a smudge. This is the half that matters at small
        /// cell sizes, where a stem is mostly skirt. Kept mild — pushed much below 0.7 the skirt
        /// stops being an edge and the text turns blocky.
        /// </summary>
        public static float GlyphAlphaGamma = GlyphWeightSteps[GlyphWeightDefaultStep].Gamma;

        /// <summary>
        /// Which <see cref="GlyphWeightSteps"/> entry is live. Config is the truth here rather than
        /// <c>UserSettings</c>, so the Settings screen shows the real state the same way the dither
        /// toggle reads back from the renderer — there is no reverse lookup from a stroke/gamma
        /// pair to a step, and two places free to disagree about which step is current is exactly
        /// the bug that arrangement invites.
        /// </summary>
        public static int GlyphWeightStep { get; private set; } = GlyphWeightDefaultStep;

        /// <summary>
        /// Applies a weight step, clamped into range. <b>The caller must rebuild the atlas</b> —
        /// the stroke half of this is rastered, not shaded, so half the change is invisible
        /// otherwise. Kept the caller's job because at startup there is no atlas yet to rebuild.
        /// </summary>
        public static void ApplyGlyphWeight(int step)
        {
            GlyphWeightStep   = Math.Clamp(step, 0, GlyphWeightSteps.Length - 1);
            GlyphStrokeFactor = GlyphWeightSteps[GlyphWeightStep].Stroke;
            GlyphAlphaGamma   = GlyphWeightSteps[GlyphWeightStep].Gamma;
        }
    }
    
    #endregion
    
    #region GlyphSphere Configuration
    
    public static class GlyphSphere
    {
        // ── The player's two levers on the world glyphs ───────────────────────────────────────
        //
        // The counterparts of Config.Terminal's SIZE and WEIGHT, and deliberately NOT the same two
        // constants. The sphere is a different pipeline in both halves, so a single pair could not
        // have served both:
        //
        //   SIZE   — a terminal glyph is scaled inside a fixed cell, so its ceiling is the cell.
        //            A world glyph has no cell: it is a quad on a sphere, and what limits it is
        //            its neighbours. Below 1.0 the surface opens into gaps between glyphs; above
        //            it they overlap, which reads as a denser world rather than a broken one.
        //
        //   WEIGHT — the terminal blends a glyph's alpha, so its weight is a gamma on that alpha.
        //            EVERY sphere fragment shader instead thresholds the atlas luminance and is
        //            fully opaque or discarded ("if (texLuminance > cutoff) … else discard"), so
        //            there is no alpha here for a gamma to act on at all. The threshold IS the
        //            weight: lower keeps more of the anti-aliased skirt, which thickens the glyph.
        //
        // What the two ladders share is the shape — a stroke baked into the raster paired with a
        // shader-side term, moved together as one named step, because a player cannot tell which
        // half their panel needs. See Config.Terminal.GlyphWeightSteps for that argument in full.
        //
        // Declared BEFORE the fields that read them, like the terminal ladder: static field
        // initializers run in declaration order, and a table declared after its readers is still
        // null when they initialize.

        /// <summary>
        /// The world-weight ladder: an emboldening pen baked into the sphere atlas, paired with
        /// the luminance cutoff every sphere fragment shader tests against.
        ///
        /// <para><b>NORMAL is exactly what the game drew before this was a setting</b> — no pen at
        /// all and the 0.1 cutoff that was hardcoded into all nine shaders. That is why the default
        /// sits in the middle of a ladder whose lighter half needs no stroke: the two steps below
        /// are reached by raising the cutoff, which eats into the skirt, and only the two above
        /// have a pen to add. Keeping the shipped look on a named step is what lets a player who
        /// has wandered off it find their way back.</para>
        /// </summary>
        public static readonly (string Label, float Stroke, float Cutoff)[] WorldGlyphWeightSteps =
        {
            ("THIN",   0.000f, 0.30f),
            ("LIGHT",  0.000f, 0.18f),
            ("NORMAL", 0.000f, 0.10f),   // the shipped look — see WorldGlyphWeightDefaultStep
            ("BOLD",   0.015f, 0.08f),
            ("HEAVY",  0.030f, 0.06f),
        };

        /// <summary>Index into <see cref="WorldGlyphWeightSteps"/> of the default, unchanged weight.</summary>
        public const int WorldGlyphWeightDefaultStep = 2;

        // Bounds for the world-size row. Unlike the terminal's, this one has no hard edge to run
        // into — a glyph quad that outgrows its neighbours overlaps them, and the sphere simply
        // reads as denser. The ends are where it stops being the same picture: below 0.70 the
        // surface breaks into visible gaps and the terrain stops reading as ground, above 1.60 the
        // overlap swallows the single-glyph markers (the protagonist, the waypoints) that a player
        // needs to pick out of it.
        public const float WorldGlyphScaleDefault = 1.00f;
        public const float WorldGlyphScaleMin     = 0.70f;
        public const float WorldGlyphScaleMax     = 1.60f;
        public const float WorldGlyphScaleStep    = 0.05f;

        /// <summary>
        /// Live multiplier on every world glyph quad, applied as a shader uniform so a change
        /// shows on the next frame with no buffer rebuild.
        ///
        /// <para><b>Ray picking must read this too.</b> The sphere is clicked by finding the vertex
        /// nearest the ray within <c>QuadSize * VertexShaderSizeMultiplier</c>, so a drawn size that
        /// this scales while the pick radius stays fixed puts the hit target out of step with what
        /// the player can see — bigger glyphs that cannot be clicked at their edges, or smaller ones
        /// that answer a click on empty ground. <c>GlyphSphereCore.WorldGlyphPickRadius</c> is the
        /// one place both come from.</para>
        /// </summary>
        public static float WorldGlyphScale = WorldGlyphScaleDefault;

        /// <summary>
        /// Emboldening pen for the sphere atlas, as a fraction of the raster font size (0 disables
        /// it, which is where the shipped weight sits). <b>Baked into the atlas</b>: writing this
        /// without calling <c>GlyphSphereCore.RebuildGlyphAtlasForWeight()</c> changes nothing,
        /// exactly as with the terminal's <c>GlyphStrokeFactor</c>.
        /// </summary>
        public static float WorldGlyphStrokeFactor = WorldGlyphWeightSteps[WorldGlyphWeightDefaultStep].Stroke;

        /// <summary>
        /// The atlas-luminance threshold every sphere fragment shader tests: a texel below it is
        /// discarded, and one above is drawn fully opaque. Lowering it keeps more of the glyph's
        /// anti-aliased skirt and so thickens it; raising it pares the glyph back to its core.
        /// This is the shaded half of a world-weight step, standing where the terminal's alpha
        /// gamma stands — the sphere has no alpha to apply a gamma to.
        /// </summary>
        public static float WorldGlyphCutoff = WorldGlyphWeightSteps[WorldGlyphWeightDefaultStep].Cutoff;

        /// <summary>
        /// Which <see cref="WorldGlyphWeightSteps"/> entry is live. Config is the truth rather than
        /// <c>UserSettings</c>, for the reason <c>Config.Terminal.GlyphWeightStep</c> gives: there is
        /// no reverse lookup from a stroke/cutoff pair back to a step.
        /// </summary>
        public static int WorldGlyphWeightStep { get; private set; } = WorldGlyphWeightDefaultStep;

        /// <summary>
        /// Applies a world-weight step, clamped into range. <b>The caller must rebuild the sphere
        /// atlas</b> — the pen half is rastered rather than shaded, so half the step is otherwise
        /// invisible. The caller's job because at startup there is no atlas yet to rebuild.
        /// </summary>
        public static void ApplyWorldGlyphWeight(int step)
        {
            WorldGlyphWeightStep   = Math.Clamp(step, 0, WorldGlyphWeightSteps.Length - 1);
            WorldGlyphStrokeFactor = WorldGlyphWeightSteps[WorldGlyphWeightStep].Stroke;
            WorldGlyphCutoff       = WorldGlyphWeightSteps[WorldGlyphWeightStep].Cutoff;
        }

        // Sphere geometry
        public const float QuadSize = 0.3f; // Size of each glyph quad on the sphere
        public const float VertexShaderSizeMultiplier = 2.0f; // Multiplier used in vertex shader
        public const float SphereRadius = 45.0f; // Main sphere radius
        public const int SphereSubdivisions = 6; // Icosphere subdivision level (affects vertex density)
        
        // Camera settings
        public const float CameraDefaultDistance = 80.0f; // Default camera distance
        public const float CameraMinDistance = 30.0f; // Minimum camera distance
        public const float CameraMaxDistance = 200f; // Maximum camera distance
        
        // Camera zoom distances for different game phases
        public const float CameraZoomWorldView = 100.0f; // Destination selection phase (starting value)
        public const float CameraZoomTraveling = 85.0f; // Travel animation phase
        public const float CameraZoomNarration = 65.0f; // Location interaction/narration phase
        public const float CameraZoomRoutineMinimap = 50.0f; // Routines-tab minimap porthole (closer = focused minimap)
        
        // Default glyph settings
        public const char DefaultGlyph = '.';
        public const int GlyphFontSize = 65; // Raster size
        public const int GlyphCellSize = 60; // Cell in atlas
        
        // Protagonist and pathfinding characters
        public const char ProtagonistChar = '☻'; // Smiling face for protagonist
        public const char PathWaypointChar = '.'; // Dot for waypoints
        public const char PathDestinationChar = '+'; // Plus for destination
        public const char ForbiddenDestinationChar = '⨯'; // Cross for impassable tiles (sea/ocean on foot)

        // Numbered glyphs used to mark waypoints in click-order on the world map.
        // Falls back to PathDestinationChar past the array length.
        public static readonly char[] WaypointNumberChars = new[] { '①', '②', '③', '④', '⑤', '⑥', '⑦', '⑧', '⑨' };

        // Maximum number of travel waypoints that can be queued at once.
        public const int MaxTravelWaypoints = 4;

        // Protagonist and pathfinding colors (RGB 0-255)
        public static readonly System.Numerics.Vector3 ProtagonistColor = new(255, 255, 255); // Yellow
        public static readonly System.Numerics.Vector3 PathWaypointPreviewColor = new(255, 255, 255); // Light blue
        public static readonly System.Numerics.Vector3 PathDestinationPreviewColor = new(255, 255, 255); // Light red
        public static readonly System.Numerics.Vector3 PathWaypointActiveColor = new(255, 255, 255); // Gold
        public static readonly System.Numerics.Vector3 PathDestinationActiveColor = new(255, 255, 255); // Bright yellow
        public static readonly System.Numerics.Vector3 PathForbiddenColor = new(200, 60, 60); // Red for impassable cells
        
        // Update timing for interface animations
        public const float UpdateInterval = 0.1f; // Update every 100ms (10 Hz)
        
        // Pathfinding noise. The seed now comes from the central Config.Rng.Seed /
        // GameRng master seed (see GameRng.DerivedSeed("pathfinding-noise")).
        public const float PathfindingNoiseStrength = 0.25f; // 0-1, adds up to 25% terrain-correlated variation to edge costs

        /// <summary>
        /// Per-edge deterministic jitter applied on top of the terrain-correlated noise.
        /// Because the jitter is independent across edges (hashed from the edge's two
        /// vertex ids), even subtle values push A* off the dead-straight great-circle
        /// and produce visually wandering travel paths. 0.10–0.25 is a good range.
        /// </summary>
        public const float PathfindingEdgeJitterStrength = 0.15f;
        
        // Rendering
        public const float NarrationWorldDarkeningFactor = 0.3f; // 0-1, multiplier for world brightness during narration (0.3 = 70% darker)
        
        // Clip planes
        public const float NearClipPlane = 0.01f;
        public const float FarClipPlane = 800.0f; // Must be > SkyCloud.SkySphereRadius + CameraMaxDistance
    }

    #endregion

    #region World Regions

    /// <summary>
    /// How the generated world is divided into regions. See
    /// <c>src/glyph/microworld/WorldRegions.cs</c> for what each step does.
    ///
    /// <para>The numbers are all calibrated against the sphere the game actually builds: subdivision
    /// 6 at radius 45, which is ~41,000 vertices about 0.8 world units apart, roughly half of them
    /// land. Changing <see cref="GlyphSphere.SphereSubdivisions"/> or
    /// <see cref="GlyphSphere.SphereRadius"/> changes what all of these mean.</para>
    /// </summary>
    public static class WorldRegions
    {
        /// <summary>
        /// Diffusion passes applied to the settlement noise before its peaks are read as region
        /// centres. Each pass spreads a value by one vertex, so the smoothing radius grows as the
        /// square root: 90 passes is about seven world units, which is the scale a region wants and
        /// well above the three-unit speckle the raw layer is sampled at.
        /// </summary>
        public const int SmoothingPasses = 90;

        /// <summary>
        /// How much of a seed's neighbourhood must be settleable land for it to be a region's heart,
        /// as the fraction the smoothing kernel sees — so 0.55 means the majority of what lies within
        /// about ten world units is habitable ground rather than sea or mountain.
        ///
        /// <para>This is not the same rule as "the seed is on settleable land", and it is not
        /// redundant with it. The smoothed field is a weighted mean over settleable land divided by
        /// how much of it was in reach, and dividing by a small number is a noisy estimate: on a
        /// spit or a headland the mean is taken over a handful of cells and swings much wider than
        /// it does inland, so the largest values in a world land on its beaches. Two thirds of the
        /// region seeds of a test world sat on a coast tile, against coast being a sixth of its
        /// settleable land. A region's heart belongs in the middle of its country.</para>
        ///
        /// <para>A landmass with nothing clearing this — an atoll, a narrow isle — falls back to its
        /// most habitable settleable vertex, and then to any land at all. Every landmass is a region
        /// regardless.</para>
        /// </summary>
        public const float MinSeedCoverage = 0.55f;

        /// <summary>
        /// Minimum distance, in world units, between two region seeds on the same landmass. At 17 a
        /// region covers ~250 square units, which puts a score of them around the equator - large
        /// enough that a region is a place a history could be told about, small enough that a
        /// continent is divided into a good many. Seeds on different landmasses never crowd each
        /// other.
        /// </summary>
        public const float MinSeedSeparation = 17.0f;

        /// <summary>
        /// A region above this many cells is split by adding a seed at its far end. This is the
        /// floor under a landmass whose settlement field is too smooth to have offered enough peaks
        /// of its own.
        /// </summary>
        public const int MaxRegionCells = 700;

        /// <summary>
        /// A region below this many cells is folded into the neighbour it shares the most border
        /// with - unless it is an isle, which has no land neighbour to fold into and stays.
        /// </summary>
        public const int MinRegionCells = 40;

        /// <summary>
        /// Hard ceiling on region count, so a pathological world cannot run the splitter away. Well
        /// clear of what a world actually produces (fifty-odd): this is a guard, not a target, and a
        /// world that reaches it has something wrong with it rather than a lot of regions.
        /// </summary>
        public const int MaxRegions = 200;

        /// <summary>How many times the splitter may add seeds and regrow. Each pass is one Dijkstra.</summary>
        public const int MaxSplitPasses = 12;

        /// <summary>How many times the absorber may sweep. Each sweep can only shrink the region count.</summary>
        public const int MaxAbsorbPasses = 4;

        /// <summary>
        /// How many times the colour assignment may improve its worst border by swapping two
        /// regions' colours. Each pass is one swap; the search stops early the moment no swap helps,
        /// so this is a ceiling and not a cost.
        ///
        /// <para>It exists because the greedy assignment alone leaves the worst border on the world
        /// at about a third of the scale — roughly red against orange — and the regions coloured
        /// last are the ones stuck with it. Oversampling the palette instead was tried and is worse
        /// than it looks: with more colours than regions the greedy takes the most extreme it can
        /// find every time and converges on a handful of hues, so a world came out holding "red at
        /// 2 degrees", "red at 4 degrees" and "red at 5 degrees" — all unique, none of them telling
        /// two regions apart. The palette is therefore exactly one colour per region, spread over
        /// the whole wheel, and the worst border is fixed by rearranging rather than by widening.</para>
        /// </summary>
        public const int MaxColourSwapPasses = 400;

        /// <summary>
        /// How many field cells a landmass must carry before the protagonist may wake on it.
        ///
        /// <para>Farms and villages are placed only on fields, and travel on foot cannot cross water,
        /// so this is the line between a country and a rock: below it, a run has nothing within reach
        /// however rich the rest of the world is. Read by <c>InitializeProtagonist</c> and by
        /// <c>--world-variant-audit</c>, which measures how much of a variant's ground it excludes.</para>
        /// </summary>
        public const int FieldsForAHome = 20;
    }

    #endregion

    #region PostProcess Configuration

    /// <summary>
    /// Final full-screen shader layer applied to the whole render.
    /// Mutable rather than const: --dither sets it at startup and F/G/H retune it live.
    /// </summary>
    public static class PostProcess
    {
        // Resting state of the layer. 0 = off, 1 = Bayer 8x8, 2 = Bayer 4x4 two-tone, 3 = noise
        public static int DitherMode = 1;

        /// <summary>
        /// True once <c>--dither</c> has set the mode above. The saved
        /// <see cref="UserSettings.DitherEnabled"/> is applied at startup only when this is false,
        /// so a player who once turned dither on in the Settings screen does not silently break
        /// <c>--dither off</c> for every later run. The flag is one run's instruction and wins.
        /// </summary>
        public static bool DitherModeSetByFlag = false;
        public static int Levels = 6;       // Quantisation steps per channel (2 = 1 bit)
        public static int PixelScale = 1;   // Dither cell size in pixels (1 = fine, 4 = chunky)
        public static float Strength = 1.0f; // Blend between original and dithered

        // Event pulses: the layer briefly switches to a different dither on a game
        // event, the visual counterpart of the UI sound effects. See PostProcessRenderer.
        public static bool PulsesEnabled = true;
        public static float PulseDuration = 0.15f; // Seconds a pulse lasts before decaying back

        // Glow: every lit glyph bleeds its own light into the dark around it (see
        // PostProcessRenderer). Independent of the dither; the Settings screen and --glow switch it.
        public static bool GlowEnabled = true;

        /// <summary>
        /// True once <c>--glow</c> has spoken for the glow, which then outranks the saved
        /// <see cref="UserSettings.GlowEnabled"/> for this run, as <c>--dither</c> does the dither.
        /// </summary>
        public static bool GlowSetByFlag = false;
        public static float GlowStrength = 0.5f;  // Intensity of the halo added over the frame
        public static float GlowTightness = 0.55f; // Share of the halo at 2-4 px against 8-64 px
        public static float GlowProtect = 1.0f;   // Keep dark text on lit fills from the halo (0 = off)
        public static float GlowOutline = 1.0f;   // Dark contour round light text, the halo outside it (0 = off)
        public static float GlowOutlineWidth = 3f; // Its width in frame pixels
        public static float GlowDetail = 1.0f;    // Keep holes inside glyphs (a face's eyes) from the halo (0 = off)
        // The lit ground that triggers it: its brightest channel, averaged around the pixel at mip
        // level GlowProtectLod of the half-size bright-pass (2.5 = about 10 px, a glyph cell).
        public static float GlowProtectLow = 0.10f;
        public static float GlowProtectHigh = 0.28f;
        public static float GlowProtectLod = 2.5f;
        public static float GlowFlicker = 0.15f;   // How far the halo falters (0 = steady); text never does
        // Bright-pass knee, on a pixel's brightest channel: below the first nothing shines, above
        // the second all of it does. Keeps dim panel fills and dark bands from glowing.
        public static float GlowKneeLow = 0.08f;
        public static float GlowKneeHigh = 0.45f;
    }

    #endregion

    #region SkyCloud Configuration
    
    /// <summary>
    /// Configuration for decorative cloud and star sky spheres.
    /// Purely visual - no gameplay interaction.
    /// </summary>
    public static class SkyCloud
    {
        // Cloud sphere (slightly larger than world)
        public const float CloudSphereRadius = 46.0f;
        public const int CloudSubdivisions = 6;           // Icosphere detail level (6 = ~40k verts, use CloudQuadSize for coverage)
        public const float CloudRotationSpeed = 0.3f;     // Degrees per second
        public const float CloudGlyphMinSize = 0.4f;
        public const float CloudGlyphMaxSize = 0.4f;
        public const float CloudQuadSize = 1.2f;          // Base quad size for cloud glyphs (world uses 0.3). Larger = bigger cloud coverage per glyph
        public const float CloudNoiseScale = 2.5f;        // Perlin noise frequency (higher = more varied patches)
        public const float CloudNoiseThreshold = 0.55f;   // Only show clouds where noise > threshold (higher = more gaps/blue sky)
        public const float CloudBaseOpacity = 0.75f;      // Max alpha for densest cloud glyphs (0.5 = half transparent)
        public const string CloudChars = "⁙";          // Characters used for cloud glyphs (ordered by density)
        
        // Sky sphere (much larger, camera is inside it)
        public const string SkyChars = ".*oO";              // Characters for stars/planets/moons (. dim star, * bright star, o planet, O moon)
        public const float SkySphereRadius = 400.0f;
        public const int SkySubdivisions = 6;             // More vertices = more stars
        public const float SkyStarMinSize = 1.2f;
        public const float SkyStarMaxSize = 6.0f;
        public const float StarDensity = 0.25f;           // 25% of vertices become stars

        /// <summary>
        /// The seed the sky is drawn from — which vertices become bodies, and which of those are
        /// moons. Deliberately a constant and NOT <see cref="GameRng"/>: the sky is the same sky in
        /// every run on every machine, because a moon in it names a world. Seeding it from the master
        /// seed would make the moon a player picked stop existing the moment they picked it.
        /// </summary>
        public const int SkySeed = 9999;

        /// <summary>The last (rarest) character in <see cref="SkyChars"/> — the moons, and the only
        /// bodies the world-selection screen lets a player click.</summary>
        public const char MoonChar = 'O';

        /// <summary>Screen-space radius, in pixels, within which a click counts as hitting a moon.</summary>
        public const float MoonPickPixelRadius = 26f;

        /// <summary>Multiplier applied to a moon's quad size while it is hovered on the selection screen.</summary>
        public const float MoonHighlightScale = 1.5f;

        /// <summary>Colour a hovered moon is repainted in — the same bright yellow every hovered
        /// control in the game uses.</summary>
        public static readonly Vector4 MoonHighlightColor = new(1.0f, 1.0f, 0.4f, 1.0f);

        /// <summary>
        /// Multiplier and colour for the moon that has been <b>chosen</b>, as distinct from the one
        /// merely under the cursor. The two states co-exist — a choice stands while the cursor goes on
        /// wandering the sky — so they cannot share a look, or the player would have no way to tell
        /// what CONFIRM is about to take from what they happen to be pointing at. Chosen is bigger and
        /// white; hovered is smaller and yellow.
        /// </summary>
        public const float MoonSelectedScale = 2.3f;

        public static readonly Vector4 MoonSelectedColor = new(1.0f, 1.0f, 1.0f, 1.0f);
    }

    #endregion

    #region World Selection

    /// <summary>
    /// The screen where a new run picks its world by clicking a moon out of the sky.
    /// </summary>
    public static class WorldSelectionUI
    {
        public const int TitleRow  = 6;
        public const int HintRow   = 8;

        /// <summary>The information/confirmation box at the bottom of the screen.</summary>
        public const int BoxWidth        = 46;
        // Twelve rows: border, title, gap, chosen, world, empire, realms, faiths, factions, gap,
        // buttons, border. The gap above the buttons is load-bearing — text hard against a button
        // reads as part of it.
        public const int BoxHeight       = 12;
        public const int BoxBottomMargin = 8;

        public static readonly Vector4 TitleColor      = Colors.BrightYellow;
        public static readonly Vector4 HintColor       = Colors.MediumGray50;
        public static readonly Vector4 BorderColor     = Colors.DarkYellowGrey;
        public static readonly Vector4 BackgroundColor = Colors.BlackTransparent;
        public static readonly Vector4 LabelColor      = Colors.MediumGray50;
        public static readonly Vector4 ValueColor      = Colors.White;
        public static readonly Vector4 NameColor       = Colors.BrightYellow;

        // CONFIRM — the primary chip, yellow like TRAVEL.
        public static readonly Vector4 ConfirmTextColor            = Colors.Black;
        public static readonly Vector4 ConfirmBackgroundColor      = Colors.BrightYellow;
        public static readonly Vector4 ConfirmHoverTextColor       = Colors.Black;
        public static readonly Vector4 ConfirmHoverBackgroundColor = Colors.White;

        // CANCEL — the muted chip, grey like CLEAR.
        public static readonly Vector4 CancelTextColor             = Colors.LightGray85;
        public static readonly Vector4 CancelBackgroundColor       = Colors.DarkGray35;
        public static readonly Vector4 CancelHoverTextColor        = Colors.Black;
        public static readonly Vector4 CancelHoverBackgroundColor  = Colors.LightGray85;
    }

    #endregion

    #region Camera Pad

    /// <summary>
    /// The four on-screen arrows that turn the camera, so the sky and the world can both be looked
    /// around with the mouse alone. The arrow keys still work and do exactly the same thing; this is
    /// the mouse's copy of them, not a second control.
    /// </summary>
    public static class CameraPad
    {
        /// <summary>Cells between the rose's right edge and the right edge of the grid.</summary>
        public const int RightMargin = 5;
        /// <summary>
        /// Cells between the rose's top edge and the top of the grid. Two, which puts the rose clear
        /// above the world-selection screen's hint line — that line is centred and long enough to
        /// reach the rose's column, and the two were printing through each other.
        /// </summary>
        public const int TopMargin   = 2;

        public const int Width  = 13;
        public const int Height = 5;

        /// <summary>Degrees per second while an arrow is held down — the keyboard's rotation speed.</summary>
        public const float RotationSpeed = 60f;

        /// <summary>
        /// Degrees turned by a single click. A press that is released before the next frame would
        /// otherwise move the camera by an invisible fraction of a degree and read as a dead button.
        /// </summary>
        public const float ClickStep = 6f;

        // No frame and no fill: the rose is drawn as ink on the sky, the way a compass is drawn in
        // the corner of a map. Only the inked cells take a click — everything around them stays
        // transparent and falls through to whatever is behind.
        public static readonly Vector4 ArrowColor      = Colors.LightGray75;
        public static readonly Vector4 RayColor        = Colors.DarkYellowGrey;
        public static readonly Vector4 LabelColor      = Colors.MediumGray60;
        public static readonly Vector4 ArrowHoverColor = Colors.BrightYellow;
        /// <summary>Background of the blank cells inside an arm: just over the terminal's 0.01
        /// passthrough threshold, so a press there reaches the rose, and too faint to see.</summary>
        public static readonly Vector4 HitMaskColor    = new(0f, 0f, 0f, 0.02f);
    }
    
    #endregion
    
    #region Base Colors
    
    /// <summary>
    /// The game's colours. <b>Everything a player sees is purplish, yellowish or greyscale</b> — see
    /// "Colours" in CLAUDE.md. Red, Green, Blue, Magenta and Cyan below, and the ANSI <see cref="Terminal"/>
    /// table, exist for the developer tools only (the image-to-text mode, the terminal's test palette, the
    /// sphere's debug shaders); no screen of the game uses them.
    /// </summary>
    public static class Colors
    {
        // Basic colors
        public static readonly Vector4 Black = new(0.0f, 0.0f, 0.0f, 1.0f);
        public static readonly Vector4 White = new(1.0f, 1.0f, 1.0f, 1.0f);
        public static readonly Vector4 Red = new(1.0f, 0.0f, 0.0f, 1.0f);
        public static readonly Vector4 Green = new(0.0f, 1.0f, 0.0f, 1.0f);
        public static readonly Vector4 Blue = new(0.0f, 0.0f, 1.0f, 1.0f);
        public static readonly Vector4 Yellow = new(1.0f, 1.0f, 0.0f, 1.0f);
        public static readonly Vector4 Magenta = new(1.0f, 0.0f, 1.0f, 1.0f);
        public static readonly Vector4 Cyan = new(0.0f, 1.0f, 1.0f, 1.0f);
        public static readonly Vector4 Gray = new(0.5f, 0.5f, 0.5f, 1.0f);
        public static readonly Vector4 DarkGray = new(0.3f, 0.3f, 0.3f, 1.0f);
        public static readonly Vector4 LightGray = new(0.7f, 0.7f, 0.7f, 1.0f);
        public static readonly Vector4 Transparent = new(0.0f, 0.0f, 0.0f, 0.0f);
        
        // Extended colors
        public static readonly Vector4 OrangeYellow = new(1.0f, 0.8f, 0.0f, 1.0f);
        public static readonly Vector4 Ochre = new(0.85f, 0.65f, 0.15f, 1.0f);       // Warm dark gold: the palette's secondary yellow (vital heat, running, knockdown) — where orange used to be
        public static readonly Vector4 LightPurpleGray = new(0.8f, 0.8f, 0.9f, 1.0f);
        public static readonly Vector4 Gray70 = new(0.7f, 0.7f, 0.7f, 1.0f);
        public static readonly Vector4 Gray90 = new(0.9f, 0.9f, 0.9f, 1.0f);
        
        // Black/White/Yellow theme colors
        public static readonly Vector4 DarkGray20 = new(0.2f, 0.2f, 0.2f, 1.0f);
        public static readonly Vector4 DarkGray35 = new(0.35f, 0.35f, 0.35f, 1.0f);
        public static readonly Vector4 DarkGray40 = new(0.4f, 0.4f, 0.4f, 1.0f);
        public static readonly Vector4 MediumGray50 = new(0.5f, 0.5f, 0.5f, 1.0f);
        public static readonly Vector4 MediumGray60 = new(0.6f, 0.6f, 0.6f, 1.0f);
        public static readonly Vector4 LightGray75 = new(0.75f, 0.75f, 0.75f, 1.0f);
        public static readonly Vector4 LightGray85 = new(0.85f, 0.85f, 0.85f, 1.0f);
        
        // Yellow variants for the theme
        public static readonly Vector4 DarkYellow = new(0.4f, 0.4f, 0.0f, 1.0f);       // Dark yellow background for hover
        public static readonly Vector4 MediumYellow = new(0.7f, 0.7f, 0.0f, 1.0f);     // Medium yellow
        public static readonly Vector4 BrightYellow = new(1.0f, 1.0f, 0.0f, 1.0f);     // Bright yellow for headers
        public static readonly Vector4 LightYellow = new(1.0f, 1.0f, 0.6f, 1.0f);      // Light yellow for gradients
        public static readonly Vector4 DarkYellowGrey = new(0.6f, 0.6f, 0.2f, 1.0f);   // Dark yellow-grey for important non-gameplay elements
        public static readonly Vector4 GoldYellow = new(1.0f, 0.85f, 0.2f, 1.0f);      // Gold yellow for special highlights (dice sixes)

        // Coin denomination colors (gold = yellow, silver = grey, copper = dark yellow)
        public static readonly Vector4 CoinGold   = new(1.0f, 0.85f, 0.2f, 1.0f);      // bright gold yellow
        public static readonly Vector4 CoinSilver = new(0.75f, 0.75f, 0.78f, 1.0f);    // cool grey
        public static readonly Vector4 CoinCopper = new(0.72f, 0.52f, 0.18f, 1.0f);    // dark yellow / bronze
        
        // Purple variants (for negative elements, wounds, danger)
        public static readonly Vector4 DarkPurple = new(0.3f, 0.0f, 0.45f, 1.0f);     // Dark purple for depleted HP, subtle negatives
        public static readonly Vector4 Purple = new(0.55f, 0.0f, 0.75f, 1.0f);         // Standard purple for wounds, enemy UI
        public static readonly Vector4 BrightPurple = new(0.72f, 0.0f, 1.0f, 1.0f);   // Bright purple for wound headers, defeat
        public static readonly Vector4 LightPurple = new(0.85f, 0.55f, 1.0f, 1.0f);   // Light purple for severity/gradients

        // Semi-transparent colors
        public static readonly Vector4 BlackTransparent = new(0.0f, 0.0f, 0.0f, 0.9f);
        public static readonly Vector4 DarkYellowTransparent = new(0.2f, 0.2f, 0.0f, 0.9f); // Dark yellow transparent for hover backgrounds
        
        // Terminal 16-color palette
        public static readonly Vector4[] Terminal = new Vector4[]
        {
            Black,      // 0: Black
            Red,        // 1: Red
            Green,      // 2: Green
            Yellow,     // 3: Yellow
            Blue,       // 4: Blue
            Magenta,    // 5: Magenta
            Cyan,       // 6: Cyan
            White,      // 7: White
            DarkGray,   // 8: Bright Black (Dark Gray)
            new Vector4(1.0f, 0.5f, 0.5f, 1.0f),  // 9: Bright Red
            new Vector4(0.5f, 1.0f, 0.5f, 1.0f),  // 10: Bright Green
            new Vector4(1.0f, 1.0f, 0.5f, 1.0f),  // 11: Bright Yellow
            new Vector4(0.5f, 0.5f, 1.0f, 1.0f),  // 12: Bright Blue
            new Vector4(1.0f, 0.5f, 1.0f, 1.0f),  // 13: Bright Magenta
            new Vector4(0.5f, 1.0f, 1.0f, 1.0f),  // 14: Bright Cyan
            new Vector4(0.9f, 0.9f, 0.9f, 1.0f),  // 15: Bright White
        };
    }
    
    #endregion
    
    #region Symbols
    
    /// <summary>
    /// Special character symbols used throughout the UI for consistent theming.
    /// </summary>
    public static class Symbols
    {
        // ModusMentis level indicators
        public const char ModusMentisLevelIndicator = '⟐';
        
        // Noetic points marker
        public const char NoeticPointMarker = '⬤';
        
        // Dice faces (6-sided dice)
        public static readonly char[] DiceFaces = new[] { '⚀', '⚁', '⚂', '⚃', '⚄', '⚅' };
        
        // Dice side views (rolling animation)
        public static readonly char[] DiceSideViews = new[] { '⬖', '⬗', '⬘', '⬙' };
        
        // Combined dice rolling frames
        public static readonly char[] DiceRollingFrames = new[] { '⚀', '⚁', '⚂', '⚃', '⚄', '⚅', '⬖', '⬗', '⬘', '⬙' };
        
        // Difficulty level glyphs (1-10)
        public static readonly char[] DifficultyGlyphs = new[] { '①', '②', '③', '④', '⑤', '⑥', '⑦', '⑧', '⑨', '⑩' };

        // Difficulty 0: an act that cannot fail, and rolls no dice (REMEMBER, and any plain act)
        public const char AutomaticDifficultyGlyph = '○';

        // ── The location map's symbols (narration) ──────────────────────────────
        // What stands on a card before it is observed, by kind, and what a thought tree is made of.
        /// <summary>
        /// An enemy, wherever one is drawn: a fighter of the other side on the fight's board, and on
        /// the location map a living thing that counts the member played an enemy. One face, so the
        /// thing seen in a place is recognised when the fight opens against it.
        /// </summary>
        public const char EnemyChar   = '☹';

        public const char MapWay      = '∩';   // a way on: a neighbouring area, a door, a stair, a path
        public const char MapPerson   = '☺';   // a living thing that is no enemy
        public const char MapHostile  = EnemyChar; // one that is: the face an enemy wears in a fight
        public const char MapThing    = '◆';   // any other point of interest
        public const char MapContent  = '◇';   // what a container holds, disclosed and not yet observed
        public const char MapThink    = '?';   // think about this
        public const char MapWill     = '!';   // a will that wants something here
        public const char MapSpeak    = '❝';   // speak of this to a companion; and what was said
        public const char MapTool     = '⚒';   // beside a waiting act: something carried that would serve it
        public const char MapMeans    = '⟐';   // beside the thought of an act: a mind that would carry it out
        public const char MapThought  = '¶';   // a text a mind wrote: three thin bars read as a grey block at this size
        public const char MapRefusal  = '⊘';   // a refusal, whoever refused and whatever was asked
        public const char MapFolded   = '…';   // beside an element whose tree is folded away: there is more
        public const char MapRoot     = '⨀';   // the root of an area's tree, over its observed elements: folds the whole of it
        public const char MapFailure  = '✗';   // an act that failed
        public const char MapSuccess  = '✓';   // an act that succeeded
        public const char MapEmotion  = '♥';   // what it stirred
        public const char MapDialogue = '«';   // a conversation held: what was said and what it came to
        public const char MapScene    = 'ʘ';   // before the name of where the member stands: the scene told there

        /// <summary>
        /// An hour of the day at the foot of the card where the member stands, one for each hour the
        /// area has been stood in at: the sun's half on the side it lights from, the dark rising
        /// from the ground at evening and from below the horizon at dawn, most of the disc dark at
        /// night and least at noon.
        /// </summary>
        public static char MapPeriod(Cathedral.Game.Narrative.TimePeriod period) => period switch
        {
            Cathedral.Game.Narrative.TimePeriod.Dawn      => '◓',
            Cathedral.Game.Narrative.TimePeriod.Morning   => '◐',
            Cathedral.Game.Narrative.TimePeriod.Noon      => '◔',
            Cathedral.Game.Narrative.TimePeriod.Afternoon => '◑',
            Cathedral.Game.Narrative.TimePeriod.Evening   => '◒',
            _                                             => '◕',
        };

        /// <summary>
        /// Color for a difficulty level on the 1-10 scale:
        /// two-segment gradient: white (1) → yellow (5-6) → purple (10).
        /// </summary>
        public static Vector4 DifficultyLevelColor(int level)
        {
            float t = (Math.Clamp(level, 1, 10) - 1) / 9.0f; // 0.0 = easy, 1.0 = hard
            if (t <= 0.5f)
            {
                // white → yellow
                float s = t / 0.5f;
                return new Vector4(1.0f, 1.0f, 1.0f - s, 1.0f);
            }
            else
            {
                // yellow → purple: (1,1,0) → (0.72,0,1)
                float s = (t - 0.5f) / 0.5f;
                return new Vector4(1.0f - s * 0.28f, 1.0f - s, s, 1.0f);
            }
        }
        
        // Loading spinner frames
        public static readonly string[] LoadingSpinner = new[] { "⠋", "⠙", "⠹", "⠸", "⠼", "⠴", "⠦", "⠧", "⠇", "⠏" };
        
        // Line drawing characters
        public const char HorizontalLine = '─';
        public const char VerticalLine = '│';
    }
    
    #endregion
    
    #region Narrative UI
    
    public static class NarrativeUI
    {
        /// <summary>The frame round an area's picture, in the ring of cells the box leaves round it.</summary>
        public static readonly Vector4 PictureFrameColor = Colors.LightGray75;

        /// <summary>
        /// The narration's empty ground: black and opaque. The sky is drawn behind the terminal and
        /// shows in the window's margins beside it, never through the map.
        /// </summary>
        public static readonly Vector4 SkyVeil = new(0.0f, 0.0f, 0.0f, 1f);

        /// <summary>Half the beat of a confrontation's frame and of the confronter's symbol, in milliseconds: lit, then dark.</summary>
        public const long ConfrontationBeatMs = 450;

        /// <summary>
        /// The beat a picture is drawn at in a box (a place's or a mind's): every step shows the next
        /// stretch of glyphs, with a tick. Wide enough that every tick is heard whole, and the
        /// shortest gap between two words of the text written under it.
        /// </summary>
        public const long RevealStepMs = 50;

        /// <summary>How long a conversation's reply, written whole, stays in its box before the box closes by itself.</summary>
        public const int ReplyBoxHoldMs = 600;

        /// <summary>
        /// How many times faster the rest of a picture is drawn once what is to be written under it is
        /// ready: its first clause said aloud, or, where nothing is said, its first words written by
        /// the model (<see cref="Game.AreaArt.ScenePicture.Hasten"/>). The picture is the wait for the
        /// text; once the text is there it is not kept waiting the whole 2.5 s.
        /// </summary>
        public const double PictureHaste = 2;

        /// <summary>
        /// The fastest a text is written in a box, in characters a second, whatever the model's pace:
        /// a fast machine still shows it written, a word at a time, each word a tick. A slower model
        /// is shown as fast as it writes.
        /// </summary>
        public const double TextMaxCharsPerSecond = 60;

        // Layout padding - transparent lines/columns at edges for menu size control
        public const int TopPadding = 10;    // Number of transparent lines above header
        public const int BottomPadding = 10; // Number of transparent lines below status bar
        public const int LeftPadding = 1;    // Number of transparent columns on left side
        public const int RightPadding = 1;   // Number of transparent columns on right side
        
        // Top padding appearance
        public const char TopPaddingChar = ' ';
        public static readonly Vector4 TopPaddingTextColor = Colors.DarkGray20;
        public static readonly Vector4 TopPaddingBackgroundColor = Colors.Transparent;
        public const char TopPaddingEdgeChar = '▪';  // Last line of top padding (frame)
        public static readonly Vector4 TopPaddingEdgeTextColor = Colors.DarkGray20;
        public static readonly Vector4 TopPaddingEdgeBackgroundColor = Colors.Black;
        
        // Bottom padding appearance
        public const char BottomPaddingChar = ' ';
        public static readonly Vector4 BottomPaddingTextColor = Colors.DarkGray20;
        public static readonly Vector4 BottomPaddingBackgroundColor = Colors.Transparent;
        public const char BottomPaddingEdgeChar = '▪';  // First line of bottom padding (frame)
        public static readonly Vector4 BottomPaddingEdgeTextColor = Colors.DarkGray20;
        public static readonly Vector4 BottomPaddingEdgeBackgroundColor = Colors.Black;
        
        // Left padding appearance
        public const char LeftPaddingChar = ' ';
        public static readonly Vector4 LeftPaddingTextColor = Colors.DarkGray20;
        public static readonly Vector4 LeftPaddingBackgroundColor = Colors.Transparent;
        public const char LeftPaddingEdgeChar = '▪';  // Last column of left padding (frame)
        public static readonly Vector4 LeftPaddingEdgeTextColor = Colors.DarkGray20;
        public static readonly Vector4 LeftPaddingEdgeBackgroundColor = Colors.Black;
        
        // Right padding appearance
        public const char RightPaddingChar = ' ';
        public static readonly Vector4 RightPaddingTextColor = Colors.DarkGray20;
        public static readonly Vector4 RightPaddingBackgroundColor = Colors.Transparent;
        public const char RightPaddingEdgeChar = '▪';  // First column of right padding (frame)
        public static readonly Vector4 RightPaddingEdgeTextColor = Colors.DarkGray20;
        public static readonly Vector4 RightPaddingEdgeBackgroundColor = Colors.Black;
        
        // Colors following black/white/yellow theme
        public static readonly Vector4 HeaderColor = Colors.DarkYellowGrey; // Dark yellow-grey for location title
        public static readonly Vector4 ModusMentisHeaderColor = Colors.DarkYellowGrey; // Dark yellow-grey for modusMentis headers
        public static readonly Vector4 NarrativeColor = Colors.MediumGray60; // Medium grey for base text (darker for better contrast)
        public static readonly Vector4 MapArrowColor = Colors.White; // The map's pan arrows
        public static readonly Vector4 MapArrowHoverColor = Colors.BrightYellow; // Yellow text on hover
        public static readonly Vector4 MapArrowHoverBackgroundColor = Colors.DarkYellow; // Dark yellow background on hover
        public static readonly Vector4 ActionNormalColor = Colors.White; // White for interactive elements
        public static readonly Vector4 ActionHoverColor = Colors.BrightYellow; // Yellow text on hover
        public static readonly Vector4 ActionHoverBackgroundColor = Colors.DarkYellow; // Dark yellow background on hover
        public static readonly Vector4 ActionModusMentisColor = Colors.BrightYellow; // Yellow for modusMentis brackets
        public static readonly Vector4 ReasoningColor = Colors.MediumGray50; // Medium grey for reasoning text
        public static readonly Vector4 ScrollbarTrackColor = Colors.DarkGray20; // Dark grey for scrollbar track
        public static readonly Vector4 ScrollbarThumbColor = Colors.MediumGray50; // Medium grey for scrollbar thumb
        public static readonly Vector4 ScrollbarThumbHoverColor = Colors.LightGray75; // Light grey for scrollbar thumb hover
        public static readonly Vector4 StatusBarColor = Colors.MediumGray50; // Medium grey for status (darker)
        public static readonly Vector4 BackgroundColor = Colors.Black; // Black background
        public static readonly Vector4 ErrorColor = Colors.MediumYellow; // Yellow variant for errors (fits theme)
        public static readonly Vector4 LoadingColor = Colors.BrightYellow; // Bright yellow for loading
        public static readonly Vector4 SuccessColor = Colors.White; // White for success (positive end of gradient)
        public static readonly Vector4 FailureColor = Colors.DarkYellow; // Dark yellow for failure (negative end of gradient)
        public static readonly Vector4 ContinueButtonColor = Colors.Black; // Black text for better visibility
        public static readonly Vector4 ContinueButtonBackgroundColor = Colors.LightGray85; // Light grey background for visibility over text
        public static readonly Vector4 ContinueButtonHoverColor = Colors.Black; // Black text on hover
        public static readonly Vector4 MindButtonColor = Colors.BrightYellow; // A mind that may answer in a conversation, not asked yet
        public static readonly Vector4 MindButtonBackgroundColor = new(0.22f, 0.20f, 0.04f, 1.0f); // Near-black with a gold cast
        public static readonly Vector4 ContinueButtonHoverBackgroundColor = Colors.BrightYellow; // Yellow background on hover
        public static readonly Vector4 HistoryColor = Colors.DarkGray20; // Darker grey for history text (better contrast)
        public static readonly Vector4 SeparatorColor = Colors.DarkGray35; // Dark grey for separator lines
        public static readonly Vector4 DiceGoldColor = Colors.GoldYellow; // Gold yellow for dice sixes
        public static readonly Vector4 HintTextColor = Colors.MediumGray50; // Medium grey for hint text
        public static readonly Vector4 DimmedContentColor = Colors.DarkGray35; // Dark grey for content when continue button is shown

        // Outcome report chip colors (colored background, black text)
        public static readonly Vector4 OutcomeReportTextColor        = Colors.Black;
        public static readonly Vector4 OutcomeReportPositiveBackground = Colors.DarkYellow;   // dark yellow — item / skill gain
        public static readonly Vector4 OutcomeReportNegativeBackground = Colors.DarkPurple;   // dark purple — wound / combat
        public static readonly Vector4 OutcomeReportNeutralBackground  = Colors.DarkGray40;   // mid grey — location / conversation
    }

    /// <summary>
    /// The minds' voices: every text a modus mentis writes is said aloud in a voice of its own
    /// (<see cref="Cathedral.Audio.Voice.Voices"/>), and the box writes it as the voice says it.
    /// </summary>
    public static class Voice
    {
        /// <summary>
        /// Whether the minds speak. On in play when <c>models/voice/</c> is there; off under
        /// <c>--cli</c> (a script would wait on audio it cannot hear) unless <c>--voice</c> asks for it,
        /// and off for any run with <c>--no-voice</c>. Set once, in Program.cs, from the flags. The
        /// player's own switch is <see cref="UserSettings.VoiceEnabled"/> (Settings, VOICE).
        /// </summary>
        public static bool Enabled { get; set; } = true;

        /// <summary>
        /// <c>--voice</c> was passed: the minds speak for this run whatever the player's VOICE switch
        /// says, so a script asking for voices gets them on a machine where they were turned off.
        /// </summary>
        public static bool Forced { get; set; }

        /// <summary>
        /// The level a voice is played at with the VOICE slider at full (<see cref="UserSettings.VoiceVolume"/>
        /// scales it): under the clip's own, which sat over the music even ducked. A voice inside the
        /// head is heard close, not loud.
        /// </summary>
        public const float BaseGain = 0.6f;

        /// <summary>
        /// How much faster than the model's own pace every mind is heard, on top of its own speed
        /// (<c>MindVoices</c>: a procedural mind brisker, a sensory one slower): a text is said in two
        /// thirds of the time. The pauses between phrases and between clauses are divided by it; the
        /// reading itself is asked of the model at <see cref="ModelSpeed"/>.
        /// </summary>
        public const float Tempo = 1.5f;

        /// <summary>
        /// The speed the model is asked to read at for <see cref="Tempo"/>. Piper's speed is not its
        /// pace: every phoneme keeps a floor of one frame, so asking 1.5 shortens a phrase to 0.73 of
        /// its length, 1.8 to 0.67 and nothing past about 2.1 shortens it further (measured on four
        /// speakers and four phrases). Word accuracy read back by a recogniser: 0.95 at 1, 0.89 at 1.5
        /// and 1.8, 0.82 at 2.1, 0.79 at 2.4. Change the two together.
        /// </summary>
        public const float ModelSpeed = 1.8f;

        /// <summary>
        /// How strong the shared inner-voice bus is (<c>MindVoices</c>, <c>InnerVoice</c>), 0 to 3:
        /// 0 is the bus as it first was, the whispered double and the closed space sinking with the
        /// echo while the voice spoke; as it rises they are kept under the words, louder, the space
        /// smaller, the voice toned as the skull carries it, and three layers heard on one speaker as
        /// well as two come in: breath in the voice, a swell into each word, a ghost an octave down.
        /// 1.6 was a first try still heard as the voice in the room; 3 costs a third of the words a
        /// recogniser hears. Each mind hears it times how far inside the head its persona sits
        /// (<c>MindVoiceDesign.Inward</c>, 1 to 1.5): 1.75 for every mind was heard as right, and was
        /// lowered for the words, a persona of the unearthly or the hidden keeping it or more.
        /// <c>--voice-inner &lt;x&gt;</c> sets it for one run.
        /// </summary>
        public static float Inner { get; set; } = 1.5f;

        /// <summary>CPU threads the speech model reads with. Two read a line in about a twentieth of its length.</summary>
        public static int Threads { get; set; } = 2;

        /// <summary>The music's volume while a voice speaks, against what the player set it to.</summary>
        public const float MusicDuck = 0.35f;

        /// <summary>How long the voices are quiet before the music comes back up: two lines said one after another keep it down.</summary>
        public const double DuckHoldSeconds = 0.8;

        /// <summary>
        /// The music's volume while the menu is open over a run (the pause menu, Settings, the
        /// protagonist's tabs), against what the player set it to: the piece goes on, quieter, and
        /// comes back up as the phase resumes.
        /// </summary>
        public const float MenuDuck = 0.4f;

        /// <summary>
        /// How much of a person's mood is heard when what they say is read aloud (<c>NpcVoices</c>), 0
        /// to 1: the pace, pauses, pitch and throat of the mood their traits stand them in, times its
        /// strength. Tried at 0.3, 0.6 and 0.9 on a proposals page; the developer chose 0.9, which cost
        /// a recogniser nothing it did not cost at 0.6 (0.84 of the words, 0.82 at 0.6, 0.88 at 0.3).
        /// </summary>
        public const float NpcFeeling = 0.9f;
    }

    #endregion
    
    #region Location UI
    
    public static class LocationUI
    {
        // Layout constants
        public const int HeaderHeight = 3;
        public const int StatusBarHeight = 1;
        public const int ActionMenuStartY = 18;
        public const int NarrativeStartY = HeaderHeight + 1;
        public const int NarrativeHeight = ActionMenuStartY - NarrativeStartY - 1;
        
        // Colors following black/white/yellow theme
        public static readonly Vector4 HeaderColor = Colors.DarkYellowGrey; // Dark yellow-grey for headers
        public static readonly Vector4 NarrativeColor = Colors.MediumGray60; // Medium grey for narrative text (darker for better contrast)
        public static readonly Vector4 ActionNormalColor = Colors.White; // White for interactive actions
        public static readonly Vector4 ActionHoverColor = Colors.BrightYellow; // Yellow on hover
        public static readonly Vector4 ActionHoverBackgroundColor = Colors.DarkYellow; // Dark yellow background on hover
        public static readonly Vector4 StatusBarColor = Colors.MediumGray60; // Medium grey for status
        public static readonly Vector4 BackgroundColor = Colors.Black; // Black background
        public static readonly Vector4 SuccessColor = Colors.White; // White for success messages
        public static readonly Vector4 FailureColor = Colors.DarkYellow; // Dark yellow for failure messages
    }
    
    #endregion
    
    #region Exploration Popup
    
    public static class ExplorationPopup
    {
        public static readonly Vector4 LocationNameTextColor = Colors.Black; // White text for location names
        public static readonly Vector4 LocationNameBackgroundColor = Colors.BrightYellow; // Black background
    }
    
    #endregion
    
    #region Travel UI

    /// <summary>
    /// Compact UI box displayed in WorldView mode while travel waypoints are set.
    /// Sits a few rows above the bottom of the screen and is centered horizontally.
    /// </summary>
    public static class TravelUI
    {
        // Layout
        public const int BoxWidth = 40;
        // Fourteen rows: border, title, gap, destination, region, realm, travel time, vital heat,
        // encounter risk, starvation risk, warning-or-gap, buttons, gap, border.
        public const int BoxHeight = 14;
        /// <summary>Cells of empty space between the box bottom edge and the screen bottom.</summary>
        public const int BoxBottomMargin = 8;

        /// <summary>How long a transient world-map notice stays on screen.</summary>
        public const double NoticeSeconds = 4.0;

        // Colors
        public static readonly Vector4 BorderColor      = Colors.DarkYellowGrey;
        public static readonly Vector4 BackgroundColor  = Colors.BlackTransparent;
        public static readonly Vector4 TitleColor       = Colors.BrightYellow;
        public static readonly Vector4 LabelColor       = Colors.MediumGray50;
        public static readonly Vector4 ValueColor       = Colors.White;
        public static readonly Vector4 ValueAccentColor = Colors.BrightYellow;
        public static readonly Vector4 WarningColor     = Colors.OrangeYellow;
        public static readonly Vector4 DangerColor      = Colors.BrightPurple;

        // Primary action button (TRAVEL) — yellow chip.
        public static readonly Vector4 TravelButtonTextColor             = Colors.Black;
        public static readonly Vector4 TravelButtonBackgroundColor       = Colors.BrightYellow;
        public static readonly Vector4 TravelButtonHoverTextColor        = Colors.Black;
        public static readonly Vector4 TravelButtonHoverBackgroundColor  = Colors.White;

        // Secondary action button (CLEAR) — muted grey chip.
        public static readonly Vector4 ClearButtonTextColor              = Colors.LightGray85;
        public static readonly Vector4 ClearButtonBackgroundColor        = Colors.DarkGray35;
        public static readonly Vector4 ClearButtonHoverTextColor         = Colors.Black;
        public static readonly Vector4 ClearButtonHoverBackgroundColor   = Colors.LightGray85;

        public static readonly Vector4 HintColor        = Colors.DarkGray40;
    }

    #endregion

    #region Loading Messages
    
    /// <summary>
    /// The footer line under the narration panel while the game is busy. It is the player's only signal
    /// for what the wait is <i>for</i>, so each phase gets its own — but it is read from inside the
    /// fiction, so none of them names the machinery. "Narrating the outcome" tells the player there is
    /// an LLM writing a paragraph for them; "What follows" tells them the same thing about the world.
    /// <para>
    /// The register, for anything added here: three or four words, impersonal, present tense, no "you",
    /// no names, no verb the UI performs (generating, evaluating, loading). Say what is happening in the world,
    /// vaguely enough that it fits both a success and a failure — the message is up before the result
    /// is known. The trailing ellipsis is stripped and re-animated by
    /// <c>TerminalPanelUI.RenderWaitingStatus</c>; it is written here only so the strings read whole.
    /// </para>
    /// Dialogue keeps its own set, built per NPC in <c>DialogueTreeUI.BuildGeneratingText</c>.
    /// </summary>
    public static class LoadingMessages
    {
        // General — only ever seen between phases, on a state reset.
        public const string Default = "The world stirs...";

        // Observation phase — the senses reaching out, or a memory surfacing during the childhood
        // phase, where there are no surroundings to observe.
        public const string GeneratingObservations = "The senses wander...";
        public const string Remembering = "A memory surfaces...";

        // Thinking phase (keyword → modus mentis → actions).
        public const string ThinkingDeeply = "The mind turns...";

        // Speak About — the active member addresses a companion. Deliberately nameless: the player
        // picked the companion one click ago, so the name adds nothing here, and a footer that names
        // people is a footer that has to know which name is the real one.
        public const string Speaking = "Words take shape...";

        // Action: intent weighed (plausibility + difficulty) → dice → outcome. Three distinct waits,
        // and the last says nothing about which way it went — it is written before the player knows.
        public const string EvaluatingAction = "Intent gathers...";
        public const string RollingDice = "The bones fall...";
        public const string NarratingOutcome = "What follows...";
        public const string CombiningItem = "The hand weighs it...";
    }
    
    #endregion
    
    #region Dice

    public static class Dice
    {
        /// <summary>
        /// How long the dice-roll animation tumbles before the values lock in. Shared by every roll
        /// context — narrative checks, get-up, runaway, dialogue resolutions and fights — so the spin
        /// (and the dice-roll music that plays alongside it) has one consistent length.
        ///
        /// <para><b>Zero in playground mode.</b> Every one of these is time spent watching something
        /// there is nothing to decide about, and the test suite pays it once per roll across a
        /// hundred-odd scripts. Playground already replaces the thing that makes a run slow (the
        /// LLM); this replaces the rest. See <see cref="AnimationsAreInstant"/>.</para>
        /// </summary>
        public static float AnimationDurationSeconds => AnimationsAreInstant ? 0f : 2.5f;

        /// <summary>
        /// The animation duration in milliseconds, for <see cref="System.Threading.Tasks.Task.Delay(int)"/>.
        /// </summary>
        public static int AnimationDurationMs => (int)(AnimationDurationSeconds * 1000);
    }

    /// <summary>
    /// Whether purely decorative timing should be skipped: dice tumbling, a vital-heat bar draining,
    /// an AI pausing before it moves. True under <c>--playground</c>, which is the flag that means
    /// "this is a test run, not a play session".
    ///
    /// <para>Deliberately not its own switch. Every caller of this is animating a result that has
    /// already been decided, so there is nothing a script could want to observe mid-way — and a
    /// second flag would be one more thing a new test has to remember to pass.</para>
    /// </summary>
    public static bool AnimationsAreInstant => Cathedral.Game.PlaygroundMode.IsActive;

    #endregion

    #region Narrative Configuration

    public static class Narrative
    {
        /// <summary>
        /// The name used to refer to the player in prompts and UI text.
        /// Default: "player" (can be changed to "protagonist", "protagonist", etc.)
        /// </summary>
        public const string PlayerName = "character";
        
        /// <summary>
        /// Maximum character length of an LLM-generated narrative text — observation, thinking,
        /// action, outcome, speaking, dialogue, and sanitizer rewrites all share this cap. It is
        /// encoded straight into the GBNF grammar as the upper bound of the free-text body.
        /// </summary>
        public const int MaxNarrativeTextLength = 800;

        /// <summary>Length clause used for single-sentence rewrites (the default).</summary>
        private const string OneSentenceClause = "Answer in one short sentence and stop.";

        /// <summary>
        /// Brevity clause for the kinds that omit <see cref="OneSentenceClause"/> (observation,
        /// reasoning, outcome). Those are free to unfold over more than one sentence, but a small model
        /// left with no ceiling at all drifts into a paragraph that then gets cut off by the token
        /// limit — this caps the unfolding without pinning it to a single sentence.
        /// </summary>
        private const string ShortTextClause = "Write a short text: one to three sentences at most.";

        /// <summary>
        /// Grounding clause, the first of the answer instruction: keeps the rewrite faithful, and asks
        /// for words a reader can picture. The second half is for the current model, which follows a
        /// persona's taste for haze to the letter: the childhood's memories came back as "a ripple of
        /// mirth echoing from where the beasts were kept" for "the laugh of my father at the stable".
        /// </summary>
        private const string GroundingClause = "Keep every fact and name it gives and add none; say it plainly enough to be pictured at once.";

        /// <summary>
        /// Fallback styling clause used when no per-modusMentis <c>StyleInstruction</c> is supplied
        /// (e.g. NPC speaking, which carries an NPC persona rather than a modusMentis). Per-modusMentis
        /// callers pass their own <c>ModusMentis.StyleInstruction</c> instead.
        /// </summary>
        public const string DefaultStyleInstruction = "Where it fits, a figure of speech (metaphor, comparison, imagery) or an inner feeling that suits your character is welcome.";

        // There was a StyleIsNotSceneClause here, after a modus mentis's own style: "It only colours how the
        // given facts are told — what it names is not in the scene unless the given information puts it
        // there." It was written when HOSPITALITY's style listed "hearth, board and made bed" and a
        // small model furnished every scene with them; once that style was rewritten as an attitude, the
        // clause took the remaining leaks from 5 in 16 to none. Measured again over the whole corpus
        // (tools/prompts, 80 samples a side over 40 styled cases, and a blind round of 38 a side), it no
        // longer earned its 25 tokens: style words were copied into the answer as often without it (9%
        // against 11%), blind fidelity was no lower (0.60 against 0.53, and level in the other round),
        // and the clause itself was being copied — "it only colours how the given facts are told" came
        // back word for word from Pride, Dread and Arithmetic. A style is still to name a way of seeing,
        // never a list of props: the clause is gone, the rule for writing a style is not.

        /// <summary>
        /// Style clause for dialogue replies: a spoken line carries personality in its wording, not in a
        /// described tone. The broad <see cref="DefaultStyleInstruction"/> ("an inner feeling that suits
        /// your character is welcome") invites a small model to narrate its own manner ("…, you say with
        /// curiosity"), which is exactly what a spoken line must not do — so dialogue uses this instead.
        /// This clause is always in force for dialogue: a caller-supplied style is kept but this is
        /// appended after it — see <see cref="DialogueAnswerInstructionFor"/>.
        /// </summary>
        private const string DialogueStyleInstruction = "Let your wording and personality colour the words themselves; do not describe your tone, expression, or manner of speaking.";

        /// <summary>
        /// The setting + place reminder that closes every answer instruction below. Its text and the
        /// scene's place live in <see cref="Cathedral.Game.Narrative.SceneSetting"/>; it is restated
        /// per request because the system prompt's copy of the rule is too far up the context to hold
        /// a small model on its own.
        /// </summary>
        private static string SettingReminder => Cathedral.Game.Narrative.SceneSetting.Reminder();

        /// <summary>
        /// Returns the full answer instruction, appending a character reminder from PersonaReminder2 when available.
        /// Falls back to "Stay in character." when no reminder is provided. The rewrite is emitted as raw
        /// text (constrained by GBNF), so there is no "respond in JSON" clause.
        /// </summary>
        public static string AnswerInstructionFor(string? personaReminder2, string? styleInstruction = null, bool includeLengthClause = true)
        {
            string style = string.IsNullOrWhiteSpace(styleInstruction)
                ? DefaultStyleInstruction
                : $"Your way of seeing: {styleInstruction.Trim()}";
            string character = personaReminder2 != null ? $"Stay in the character of {personaReminder2}." : "Stay in character.";
            var parts = new[]
            {
                GroundingClause,
                style,
                // The length clause stands right before the closing character reminder: a one-sentence
                // kind (action, emotion) gets the one-sentence clause, the others a ceiling of three.
                includeLengthClause ? OneSentenceClause : ShortTextClause,
                character,
                SettingReminder,
            };
            return string.Join(" ", parts.Where(p => !string.IsNullOrEmpty(p)));
        }

        /// <summary>
        /// The footer for an address to a companion during narration. It is
        /// <see cref="DialogueAnswerInstructionFor"/>, because the two are the same act: words one
        /// character says to another, generated behind the same <c>I say to X : "…"</c> frame.
        /// <para>
        /// It used to carry the pronoun rules, the shape ("no narration, no third-person phrasing")
        /// and a one-sentence length clause on top of a full grounding clause. The first two the
        /// spoken prompt now states beside the grammar that enforces them, and a second wording of a
        /// rule reads to a small model as a second rule. The length clause had to go outright: the
        /// address is generated as one utterance of three merged sentences, so "answer in one short
        /// sentence and stop" contradicted the line it was attached to.
        /// </para>
        /// </summary>
        public static string SpeakingAnswerInstructionFor(string? personaReminder2, string? styleInstruction = null)
            => DialogueAnswerInstructionFor(personaReminder2, styleInstruction);

        /// <summary>
        /// The one sentence of guidance a dialogue reply gets: whose voice to choose the words in, and
        /// the setting they belong to. It is a clause of <c>PersonaRewriter.BuildDialoguePrompt</c>'s
        /// "Rewrite the description as the exact words X says to Y" line, not a paragraph of its own.
        /// <para>
        /// Deliberately shorter than every other kind's. It used to carry the reply's shape, the
        /// pronouns and the ban on narrating one's own speech — all of which the dialogue prompt already
        /// said in different words — and then a length clause and a grounding clause on top. Two
        /// wordings of one rule read to a small model as two rules, and the pile made the dialogue prompt
        /// the longest in the game while the replies got worse. The shape lives in the prompt alone, next
        /// to the grammar that enforces it; the length clause is gone (a spoken line is as long as it
        /// needs to be, and the grammar bounds it); and grounding is one short clause rather than the
        /// full <see cref="GroundingClause"/>, since the description is right there to be faithful to.
        /// </para>
        /// </summary>
        public static string DialogueAnswerInstructionFor(string? personaReminder2, string? styleInstruction = null)
        {
            // A dialogue line is spoken words, so the dialogue style clause is always in force — not just
            // as a default. A caller-supplied style (a modusMentis's, say) is written for narration, and a
            // small model reads it as licence to describe its own manner: MURMUR's "use hushed images of
            // whisper and undertone" produced «"I whisper it softly, 'that sounds like more…'"» — the real
            // line nested inside a narrated frame. Appending the dialogue clause after the caller's style
            // keeps the flavour and cancels the invitation to narrate.
            string style = string.IsNullOrWhiteSpace(styleInstruction)
                ? DialogueStyleInstruction
                : $"{styleInstruction.Trim()} {DialogueStyleInstruction}";
            string character = personaReminder2 != null
                ? $"Speak as {personaReminder2} would."
                : "Speak in your own character.";
            // No grounding clause here: the dialogue prompt's own "the meaning must not change" sentence
            // sits next to the line it applies to, and a second wording of the same rule reads to a small
            // model as a second requirement.
            return $"{character} {style} {SettingReminder}";
        }
    }

    #endregion
    
    #region Image-to-Text Conversion
    
    /// <summary>
    /// Configuration for layered image-to-text conversion with engraving-style rendering.
    /// Each layer represents a brightness range with its own glyph gradient and color.
    /// </summary>
    public static class ImageToText
    {
        /// <summary>
        /// Defines a brightness layer for image conversion
        /// </summary>
        public class BrightnessLayer
        {
            public string Name { get; set; } = "";
            public float MinBrightness { get; set; } // 0.0 to 1.0
            public float MaxBrightness { get; set; } // 0.0 to 1.0
            public string GlyphGradient { get; set; } = ""; // Characters from thinnest to boldest
            public Vector4 Color { get; set; } // Color for this layer
        }
        
        /// <summary>
        /// Layered brightness configuration for engraving-style conversion.
        /// Layers are processed from darkest to lightest.
        /// Each layer uses a distinct glyph set for varied texture.
        /// </summary>
        public static readonly List<BrightnessLayer> Layers = new()
        {
            // Layer 0: Shadows (0-33% brightness) - Shade blocks for background
            new BrightnessLayer
            {
                Name = "Shadows",
                MinBrightness = 0.0f,
                MaxBrightness = 0.25f,
                GlyphGradient = "░░▒▒▓",
                Color = new Vector4(0.1f, 0.1f, 0.1f, 1.0f) // Dark gray
            },
            
            // Layer 1: Mid-tones - Normal symbols
            new BrightnessLayer
            {
                Name = "Mid-tones",
                MinBrightness = 0.25f,
                MaxBrightness = 0.5f,
                GlyphGradient = ".:",
                Color = new Vector4(0.3f, 0.3f, 0.3f, 1.0f)
            },
            
            // Layer 2: Highlights - Bold patterns
            new BrightnessLayer
            {
                Name = "Highlights",
                MinBrightness = 0.5f,
                MaxBrightness = 0.75f,
                GlyphGradient = "~=*#",
                Color = new Vector4(0.5f, 0.5f, 0.5f, 1.0f)
            },
            
            // Layer 3: Bright - Brightest highlights
            new BrightnessLayer
            {
                Name = "Bright",
                MinBrightness = 0.75f,
                MaxBrightness = 1.0f,
                GlyphGradient = "-+@",
                Color = new Vector4(0.7f, 0.7f, 0.7f, 1.0f)
            }
        };
        
        /// <summary>
        /// Folder name prefix for output files
        /// </summary>
        public static readonly string OutputFolderPrefix = "ascii_art_layers_";
        
        /// <summary>
        /// Base output directory (relative to executable)
        /// </summary>
        public static readonly string OutputBaseDirectory = "logs";
    }
    
    #endregion
    
    #region Glyph Size Factors
    
    /// <summary>
    /// Per-glyph sizing for characters that need to read larger than ordinary text.
    ///
    /// <para><b>There are three knobs and they do different things.</b> <see cref="Factors"/> is
    /// the <i>raster</i> size — the point size the glyph is drawn at inside its atlas cell.
    /// <see cref="QuadScales"/> is the <i>quad</i> size — how much of the screen that cell is
    /// stretched over, on top of <see cref="Terminal.GlyphScale"/>. <see cref="StrokeScales"/> is
    /// the <i>weight</i> — a multiplier on the emboldening pen this glyph is stroked with.
    /// Glyphs in none of the three dictionaries are 1.0 in all of them.</para>
    ///
    /// <para><b>The raster factor has a hard ceiling and it is not obvious.</b> The atlas cell is
    /// 35px and the glyph is centred in it; ink drawn past the cell edge is simply not sampled —
    /// the UV rect <i>is</i> the cell — and it bleeds into the neighbouring atlas cell, whose
    /// 2px padding it also overruns. So the factor stops buying size at the point the ink fills
    /// the cell and starts quietly cropping instead. That is where the dice faces were: at 2.0
    /// each die was drawn 3px taller than its cell and lost the bottom rule of its box, which
    /// reads on screen as a die with a broken outline. They fit at 1.80, the side views at 1.60,
    /// at every weight on <see cref="Terminal.GlyphWeightSteps"/> — the emboldening pen widens
    /// the ink, so the ceiling is lowest at HEAVY and that is the one to check against. (The dice
    /// now take a <see cref="StrokeScales"/> of 0.0 — no pen at all — so for them the ceiling no
    /// longer moves with the weight. The raster factors were left where they are, since 1.80 was
    /// chosen against the cell, not against the pen.)</para>
    ///
    /// <para>Past that ceiling the only way to make a glyph bigger is to give it a bigger quad,
    /// which is what <see cref="QuadScales"/> is for. It costs nothing but it does overflow the
    /// cell on screen, so it suits a glyph standing in space of its own — the dice sit two cells
    /// apart in their grid — and not one set in a line of prose. The difficulty glyphs below are
    /// deliberately raster-only for that reason: they are printed mid-sentence.</para>
    /// </summary>
    public static class GlyphSizeFactors
    {
        public static readonly Dictionary<char, float> Factors = new()
        {
            { '∅', 1.5f },
            { '⎆', 1.7f },

            // Dice faces — the largest raster that still fits the atlas cell at every glyph
            // weight. Their on-screen size comes from QuadScales and their weight from
            // StrokeScales; this is only how much of the atlas cell the ink covers.
            { '⚀', 1.8f },
            { '⚁', 1.8f },
            { '⚂', 1.8f },
            { '⚃', 1.8f },
            { '⚄', 1.8f },
            { '⚅', 1.8f },

            // Dice side views (the tumbling animation). 1.60 puts the same amount of ink in the
            // cell as a face at 1.80, so a die does not pulse in size as it rolls.
            { '⬖', 1.6f },
            { '⬗', 1.6f },
            { '⬘', 1.6f },
            { '⬙', 1.6f },

            // Difficulty indicators — 1.40 is the ceiling, and they get no quad scale. Unlike a
            // die, one of these OPENS AN ACTION LINE ("⑤ [STEALTH ⟐⟐] …") and action lines stack,
            // so a glyph drawn past its cell would meet the numeral of the line above it. The
            // raster is the whole budget here; it stops where the cell does.
            { '①', 1.4f },
            { '②', 1.4f },
            { '③', 1.4f },
            { '④', 1.4f },
            { '⑤', 1.4f },
            { '⑥', 1.4f },
            { '⑦', 1.4f },
            { '⑧', 1.4f },
            { '⑨', 1.4f },
            { '⑩', 1.4f },
        };

        /// <summary>
        /// Per-glyph multiplier on the glyph quad, applied on top of
        /// <see cref="Terminal.GlyphScale"/> — so the glyph is drawn over more of the screen than
        /// its cell. Only the ten dice glyphs use it: the roll is the one place the player is
        /// asked to read a glyph rather than a word, and pips a pixel across at a 10px cell are
        /// not readable. They stand two cells apart in their grid, which is what makes the
        /// overflow safe.
        /// </summary>
        public static readonly Dictionary<char, float> QuadScales = new()
        {
            { '⚀', 1.35f },
            { '⚁', 1.35f },
            { '⚂', 1.35f },
            { '⚃', 1.35f },
            { '⚄', 1.35f },
            { '⚅', 1.35f },

            { '⬖', 1.35f },
            { '⬗', 1.35f },
            { '⬘', 1.35f },
            { '⬙', 1.35f },
        };

        /// <summary>
        /// Per-glyph multiplier on the emboldening pen — the stroke laid down alongside the fill
        /// when the glyph is rastered, whose width is <c>Terminal.GlyphStrokeFactor</c> of the font
        /// size. Below 1.0 the glyph is drawn thinner than its neighbours at the same weight; the
        /// floor is 0.0, which is the bare outline of the face with no emboldening at all.
        ///
        /// <para><b>Why an enlarged glyph needs this.</b> The pen scales off the font actually
        /// used, so a glyph carrying a <see cref="Factors"/> of 1.80 is stroked with a pen 1.80x
        /// wider than an ordinary letter's — and its stems were already 1.80x wider before the pen
        /// touched them. The emboldening exists to keep a hairline stem alive through minification
        /// to a 9px cell; a stem that starts at nearly twice the size does not need it, and gets
        /// bold instead. The knob is the correction.</para>
        ///
        /// <para>The dice are where it shows. At NORMAL the six's pips fused into two solid bars
        /// and the bars met the frame of the die; at HEAVY the four's pips closed on the corners.
        /// The roll's side views take the same scale as its faces — a die must not change weight as
        /// it tumbles, the same reason their raster factors are matched at 1.60 against 1.80.</para>
        ///
        /// <para><b>For the dice the pen is a cliff, not a dial, and 0.0 is the only useful
        /// setting.</b> Measured down the six's pip stack in the 35px atlas cell, every scale from
        /// 0.15 to 0.40 produces the identical raster — pips 5px tall separated by 2px — because
        /// the pen at those widths is sub-pixel (0.19px to 0.50px) and its partial-coverage ring
        /// still lands a whole pixel of ink on each side of every pip. Only at exactly 0.0 do the
        /// pips fall to 3px and the gap between them double to 4px. So a value chosen to be
        /// "slightly thinner" buys nothing at all; the choice is emboldened or not.</para>
        ///
        /// <para>The consequence is that the dice no longer answer the weight row in Settings.
        /// That is the honest trade and not a regression: across the whole ladder the pen was only
        /// ever making them fatter, never legibly bolder, because their stems start at 1.80x. The
        /// die's own frame is 2px of real outline at this raster and survives minification without
        /// help. If the pips ever need to be genuinely further apart than this, the lever is the
        /// atlas cell — there are only 3px of pip to work with — and not this knob.</para>
        /// </summary>
        public static readonly Dictionary<char, float> StrokeScales = new()
        {
            { '⚀', 0.0f },
            { '⚁', 0.0f },
            { '⚂', 0.0f },
            { '⚃', 0.0f },
            { '⚄', 0.0f },
            { '⚅', 0.0f },

            { '⬖', 0.0f },
            { '⬗', 0.0f },
            { '⬘', 0.0f },
            { '⬙', 0.0f },
        };

        /// <summary>
        /// Gets the raster size factor for a glyph. Returns 1.0 for normal-sized glyphs.
        /// </summary>
        public static float GetFactor(char c)
        {
            return Factors.TryGetValue(c, out float factor) ? factor : 1.0f;
        }

        /// <summary>
        /// Gets the quad multiplier for a glyph. Returns 1.0 for glyphs drawn at cell size.
        /// </summary>
        public static float GetQuadScale(char c)
        {
            return QuadScales.TryGetValue(c, out float scale) ? scale : 1.0f;
        }

        /// <summary>
        /// Gets the emboldening-pen multiplier for a glyph. Returns 1.0 for glyphs stroked at the
        /// weight the player chose.
        /// </summary>
        public static float GetStrokeScale(char c)
        {
            return StrokeScales.TryGetValue(c, out float scale) ? scale : 1.0f;
        }
    }
    
    #endregion
    
    #region LLM Configuration
    
    /// <summary>
    /// Parameters sent to the local llama.cpp server for all LLM requests.
    /// </summary>
    public static class LLM
    {
        // Nothing here names the model or the hardware, deliberately.
        //
        //   which model  — always models/model.gguf (LlamaRuntime.ModelFileName). Changing models
        //                  means replacing that file; there is no setting and no path to edit.
        //   which device — measured once by LlamaProbe and stored in UserSettings, where the
        //                  player can override it from the Settings screen. A constant cannot
        //                  know whether this machine has a working GPU.
        //
        // What remains below is sampling: properties of the prompts and the prose we want out of
        // them, which is a content decision and belongs in code.

        // Sampling parameters (narrative generation and constrained single-token requests)
        public const int GenerationMaxTokens = 512;

        // Maximum context window size in tokens passed to the llama.cpp server (-c flag)
        public const int ContextSize = 2048;
        public const double Temperature = 0.7;

        /// <summary>
        /// How long the foreground must have been quiet (nothing in flight, nothing finished more
        /// recently) before a background job — the chronicler — may start. See
        /// <c>LlamaServerManager.GenerateBackgroundAsync</c>. Long enough that the gap between two
        /// requests of one narration phase never qualifies; a player reading is what it waits for.
        /// </summary>
        public const int BackgroundQuietMs = 4000;

        /// <summary>
        /// How much of a background prompt is sent per prefill step, in characters (~16 tokens). The
        /// server can only drop a cancelled request between batches, so this bounds what a preempted
        /// chronicler job can still cost a foreground request: one step's prefill. Measured at 160 characters
        /// on a 4-thread CPU, a preempting request waited 0.9-1.8 s; see design/BELLIC_JOURNAL_REPORT.md.
        /// </summary>
        public const int BackgroundPrefillChars = 64;
        public const int TopK = 12;
        public const double TopP = 0.95;

        // Anti-repetition. Passed to the llama.cpp server at launch (not per request), so these
        // apply to every call — narration, dialogue and constrained single-token alike. That reach is
        // the thing to keep in mind: the windows are the llama.cpp defaults (--repeat-last-n 64,
        // --dry-penalty-last-n -1 = whole context), and neither is set here, so all three look at the
        // PROMPT as well as at what has been generated. Our prompts are written to be echoed — the
        // option labels a choice must name back, the sentence PersonaRewriter must re-express — so any
        // penalty raised here is aimed partly at vocabulary the game itself supplied.
        //   RepeatPenalty   — llama.cpp default 1.0 (off), and left off deliberately. It is a FLAT
        //                     divisor on any token seen in the last 64, so ordinary function words in
        //                     the prompt tail take the same hit as a looping phrase. At the usual mild
        //                     1.1 that measurably cost grammar: ~3% of persona-choice answers (10/330,
        //                     qwen2.5-3b at the sampler above) dropped the "to" out of "I want to …"
        //                     and returned "I want focus on the muck heap". At 1.0 and 1.05 it was
        //                     0/420. Turning it off cost nothing it was there for — repeated 4-grams
        //                     in long narration stayed at 0.0%, the same as with it on, because DRY
        //                     already covers looping (all three off gives 0.5%).
        //   FrequencyPenalty— llama.cpp default 0.0; usual range 0.1-0.3. Above that a 3B model
        //                     starts avoiding words it ought to repeat (names, a recurring object).
        //                     Measured clean of the effect above (0/60 at 0.2 with repeat off).
        //   DryMultiplier   — default 0.0 (off); 0.8 is the recommended on-value. Penalises
        //                     repeated *sequences* rather than tokens, so it curbs verbatim
        //                     looping without flattening vocabulary. Set to 0 to disable. This is what
        //                     carries anti-repetition now, and it is also clean of the effect (0/60).
        public const double RepeatPenalty = 1.0;
        public const double FrequencyPenalty = 0.2;
        public const double DryMultiplier = 0.8;

        // Temperature for utility requests (health-check, prompt pre-caching)
        public const double UtilityTemperature = 0.1;

        // GPU offloading and thread count used to live here as constants (-ngl 99, -t 6). Both are
        // now in UserSettings, decided per machine by LlamaProbe and overridable in the Settings
        // screen. The -ngl 99 in particular was actively harmful once a GPU backend was present:
        // it means "put all layers in VRAM" and overrides llama.cpp's own --fit, which is on by
        // default and sizes the offload to the card. See LlamaServerManager.BuildServerArguments.
    }
    
    #endregion
}
