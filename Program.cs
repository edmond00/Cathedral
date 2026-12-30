using System.Linq;
using Cathedral.LLM;
using Cathedral.Game;

// A shipped build is compiled WinExe and owns no console. If it was launched from a terminal
// anyway — which is the only way --cli is driven against a packaged build — join that terminal so
// the diagnostic stream and the CLI driver have somewhere to talk. No-op in a console build, and
// no-op when double-clicked. Touches no game state, so it may precede the seed.
Cathedral.ConsoleAttach.AttachToParentIfPresent();

// One log file per run, truncated at launch, carrying the console output and llama-server's output
// together. Opened immediately after the console is attached so that nothing worth keeping is
// printed before it exists.
Cathedral.GameLog.Initialize();

// A shipped build answers only the handful of options a player might need to get out of trouble;
// every development flag below is stripped here, before anything can read it. Inert in a
// development build. This has to precede the seed parse for the same reason the seed parse
// precedes everything else: an option removed after it has been acted on has not been removed.
args = Cathedral.ShipArguments.Filter(args);

// ── Master seed: resolved FIRST, before any other flag is looked at ──────────
// Every other flag handler below sets a static on some mode class, and touching one of those runs
// its static initializers — several of which ask GameRng for a stream. The first such ask resolves
// the master seed permanently, so parsing --seed any later than this silently produced a run on the
// boot default with --seed on the command line (which is exactly what happened with
// --skip-childhood) — and, now, one that stops at the moon-selection screen it was meant to skip.
// Nothing above this line may touch game state.
for (int i = 0; i < args.Length; i++)
{
    if (args[i] == "--seed" && i + 1 < args.Length && int.TryParse(args[i + 1], out int parsedSeed))
    {
        Cathedral.Config.Rng.Seed = parsedSeed;
        // Pinned by hand, which is a different thing from a seed recovered from a save below: this
        // one names the world to play, and so skips the screen that would ask which world to play.
        Cathedral.Config.Rng.SeedPinned = true;
        break;
    }
}

// The save's own seed is resolved here too, for the same reason and under the same rule: it is pure
// file IO and touches no game state. The world — terrain, where each location sits, and the people
// inside it — is generated from the master seed at startup, so a run can only be continued if the
// process boots on the seed that run was played with. Reading it here means Continue rebuilds nothing.
//
// --seed still wins outright, which is what keeps every scripted run reproducible; the consequence is
// that under --seed a save from a different seed is simply unloadable, and Continue greys out.
{
    string? savePathOverride = null;
    bool noSave = false;
    for (int i = 0; i < args.Length; i++)
    {
        if (args[i] == "--save-path" && i + 1 < args.Length) savePathOverride = args[i + 1];
        if (args[i] == "--no-save") noSave = true;
    }
    // --record drives the game through the CLI, so it keeps away from the player's save the same way.
    bool cliActive = System.Array.IndexOf(args, "--cli") >= 0
                  || System.Array.IndexOf(args, "--cli-script") >= 0
                  || System.Array.IndexOf(args, "--record") >= 0;
    Cathedral.Game.Save.SaveFile.Configure(savePathOverride, noSave, cliActive);
    // The demo's run counter is not the save: --save-path and --no-save leave it alone, and so does
    // deleting the save. Pure file IO, so it may sit up here with the save's own setup.
    Cathedral.DemoLimit.Configure(args);
    // Which product this is, on one line publish.ps1's smoke test reads: it refuses to push a demo to
    // the paid channel, or the full game to the demo channel. The two builds differ by one constant,
    // and nothing else about the staged folder would tell them apart.
    Console.WriteLine(Cathedral.DemoLimit.IsActive
        ? $"Build: demo, {Cathedral.DemoLimit.MaxRuns} run(s)"
        : "Build: full");

    if (Cathedral.Config.Rng.Seed == null)
        Cathedral.Config.Rng.Seed = Cathedral.Game.Save.SaveFile.PeekSeed();

    // Say what was found, always. Until now a normal launch said nothing about the save at all —
    // SaveFile only speaks up when saving is disabled or a save is the wrong version — so log.txt
    // could not answer the first question anyone asks about the main menu: why is Continue the way
    // it is? Continue is enabled exactly when a readable save exists, and this is the line that
    // makes that checkable from a player's log rather than by guessing.
    if (!Cathedral.Game.Save.SaveFile.Disabled)
    {
        var peeked = Cathedral.Game.Save.SaveFile.Read();
        Console.WriteLine(peeked == null
            ? $"SaveFile: no readable save at {Cathedral.Game.Save.SaveFile.Path_} — Continue will be greyed out."
            : $"SaveFile: readable save at {Cathedral.Game.Save.SaveFile.Path_} (seed {peeked.Seed}, day {peeked.Days:F0}) — Continue will be enabled.");
    }
}

Cathedral.GameRng.Initialize(Cathedral.Config.Rng.Seed);

// Check for help option
if (args.Length >= 1 && (args[0] == "--help" || args[0] == "-h"))
{
    // From the running executable, not a literal: the shipped build is ProscribedPalimpsest.exe
    // and the development one is Cathedral.exe, and a usage line naming the wrong one is exactly
    // the sort of thing nobody notices until a player pastes it into a bug report.
    Console.WriteLine($"Usage: {System.IO.Path.GetFileNameWithoutExtension(Environment.ProcessPath) ?? "Cathedral"} [options]");
    Console.WriteLine();

    // A shipped build lists what it will actually answer. Printing the full development list
    // would be worse than printing nothing: every line of it is an instruction that silently
    // does nothing, and the reader has no way to tell which.
    if (Cathedral.ShipArguments.IsRestricted)
    {
        Console.WriteLine("Options:");
        Console.WriteLine("  --cpu                              Run the language model on the CPU (use if the GPU misbehaves)");
        Console.WriteLine("  --gpu                              Run the language model on the GPU, overriding detection");
        Console.WriteLine("  --no-llm-probe                     Skip hardware detection at startup");
        Console.WriteLine("  --silent                           Start with no audio device opened");
        Console.WriteLine("  --no-voice                         The minds do not speak their texts aloud");
        Console.WriteLine("  --help, -h                         Show this help message");
        Console.WriteLine();
        Console.WriteLine("Everything else is configured in the game's Settings screen.");
        return;
    }

    Console.WriteLine("Options:");
    Console.WriteLine("  (no args)                          Launch the narrative exploration game");
    Console.WriteLine("  --music                            Run the procedural ambient music PoC");
    Console.WriteLine("  --fight-area [options]             Run the fight area generator test");
    Console.WriteLine("    --mode <random|...>              Fight area generation mode (default: random)");
    Console.WriteLine("  --draw <folder>                    Display previously saved layered ASCII art");
    Console.WriteLine("  --img-to-txt <image> [options]    Convert an image to ASCII text art");
    Console.WriteLine("    --width <w>                      Max output width (default: terminal width)");
    Console.WriteLine("    --height <h>                     Max output height (default: terminal height)");
    Console.WriteLine("    --contrast <c>                   Contrast multiplier (default: 1.0)");
    Console.WriteLine("    --negative                       Invert brightness");
    Console.WriteLine("    --auto-contrast                  Automatically stretch contrast");
    Console.WriteLine("    --stretch                        Stretch/shrink to exact width/height (ignore aspect ratio)");
    Console.WriteLine("  --cli                              Drive the game from stdin and observe it as text (for scripted/automated verification)");
    Console.WriteLine("  --cli-script <file>                Run a newline-separated command script at startup (implies --cli)");
    Console.WriteLine("  --cli-timeout <seconds>            Hard limit for a --cli run before it closes itself (default 300)");
    Console.WriteLine("  --record <dir>                     Film a CLI-driven run: player-only commands, a drawn cursor, game.mkv + timeline.jsonl + music.mid");
    Console.WriteLine("                                     in <dir>. Hidden, silent and CPU-only unless told otherwise (implies --cli)");
    Console.WriteLine("    --record-visible                 Show the window while recording");
    Console.WriteLine("    --record-size <WxH>              Footage size (default 1440x1080)");
    Console.WriteLine("    --record-fps <n>                 Footage frame rate (default 30)");
    Console.WriteLine("    --record-ffmpeg <exe>            ffmpeg to encode with (default: tools/video's, CATHEDRAL_FFMPEG, PATH)");
    Console.WriteLine("    --record-cursor-speed <px/s>     How fast the drawn cursor travels (default 1500)");
    Console.WriteLine("  --export-sfx <dir>                 Write the UI sounds (click, hover, swish, the glyph tick) as WAV files and exit");
    Console.WriteLine("  --export-music <out.mid> [--seconds n] [--mood m] [--tracks n]  Compose with the game's music engine (silently, in real time) and write MIDI");
    Console.WriteLine("  --render-music <out.wav> [--seconds n] [--mood m] [--seed n] [--tracks n] [--journey j.json]  Render the music faster than real time, with its score (tools/music)");
    Console.WriteLine("  --music-audition <dir>             Every instrument of the music synthesiser alone, one WAV each");
    Console.WriteLine("  --scene-export <key> [--biome b] [--ids a-b] [--out f]  Write a settled factory's scenes (areas, paths, doors, people) as JSON and exit");
    Console.WriteLine("  --debug                            Enable debug mode (override LLM/RNG decisions via console) + viewers");
    Console.WriteLine("  --view                             Show the LLM, scene and world-history viewers without console decision overriding");
    Console.WriteLine("  --dialogue-view                    Open a window graphing every dialogue tree (neutral replica text per node)");
    Console.WriteLine("  --dialogue-audit                   Print the dialogue-tree shape report (reply counts, branch lengths, bad tokens) and exit");
    Console.WriteLine("  --npc-audit                        Print the NPC generation report (determinism, trait resolution, body/skill/inventory shape) and exit");
    Console.WriteLine("  --item-audit                       Print the item catalogue report (identity, reachability, weights, trade coverage) and exit");
    Console.WriteLine("  --area-art-audit                   Every area kind has a scene picture, and every picture draws (sizes, hues) and exit");
    Console.WriteLine("  --portrait-art-audit               Every portrait draws (sizes, hues, the same twice), every species has one, and the worlds' human species keep their rules, and exit");
    Console.WriteLine("  --mind-art-audit                   Every modus mentis has a picture, and every picture draws (sizes, hues, one per mind) and exit");
    Console.WriteLine("  --voice-audit                      Every organ a modus mentis names has a voice, the people's voices fit; list every mind's voice and exit");
    Console.WriteLine("  --voice-render <out.wav|dir> [--voice-mind id|all] [--voice-text t]  Read a text in a mind's voice to a WAV, with its timings; exit");
    Console.WriteLine("  --voice-render-npc <dir> <sample.tsv> [--voice-dry] [--voice-people <world> | --voice-accents <ids>]  Read people's lines in their voices to WAVs; exit");
    Console.WriteLine("  --voice / --no-voice               The minds speak (default in play) / do not (default under --cli and --record)");
    Console.WriteLine("  --voice-threads <n>                CPU threads the speech model reads with (default 2)");
    Console.WriteLine("  --voice-inner <x>                  How much of the shared inner-voice bus is kept under the words (0-3, default 1.75; 0 = as first made)");
    Console.WriteLine("  --area-art-tour <out.json> [filter] [ids] [hours] [all]");
    Console.WriteLine("                                     Build every kind of location and draw its outdoor areas' pictures against");
    Console.WriteLine("                                     their real surroundings, as the gallery's JSON (and <out>.spec.jsonl); exit");
    Console.WriteLine("  --building-audit                   Print the building/schedule report (section partition, locks, beds, hall staffing) and exit");
    Console.WriteLine("  --world-variant-audit              Print the world-variant report (land, fields, spawns, marooned spawns, regions) and exit");
    Console.WriteLine("  --coinage-audit [n] [out.json]     Generate n worlds' histories and report their coinages (3 to 10 a world, one for every realm); exit");
    Console.WriteLine("  --art-audit [out.json]             Build sample worlds and their settled places, check the art and what it teaches, and exit");
    Console.WriteLine("  --history-audit                    Check the empire's lore history and generate world histories (lore worlds + a sample), report faults and exit");
    Console.WriteLine("  --playground                       Replace all LLM calls with instant placeholders (no server needed)");
    Console.WriteLine("  --skip-childhood                   Skip the childhood reminescence + get-up phases; randomly fill starting skills/items as if they had run");
    Console.WriteLine("  --mm                               After the childhood reminescence phase, fill every empty memory slot with random unheld modiMentis");
    Console.WriteLine("  --weapons                          Give the protagonist a starter weapon loadout (Arming Sword, Hunting Bow, Round Shield)");
    Console.WriteLine("  --location-type <name>             DEBUG: force which scene factory builds every location (forest, village,");
    Console.WriteLine("                                     cave…), ignoring the biome underfoot. --start-at only finds a biome the");
    Console.WriteLine("                                     world happens to contain; this builds one regardless");
    Console.WriteLine("  --npc-hostile                      DEBUG: every NPC counts the protagonist an enemy from the start. reconcile");
    Console.WriteLine("                                     and appease apply only to an enemy, and earning a HUMAN one in script means");
    Console.WriteLine("                                     a crime, a catch, a lost confrontation and a fight walked out of");
    Console.WriteLine("  --npc-affinity <level>             DEBUG: start every NPC at this affinity (DistantAcquaintance, CloseFriend…)");
    Console.WriteLine("                                     instead of Stranger. Six verbs are gated on already knowing somebody;");
    Console.WriteLine("                                     earning it in-script makes the test a test of that conversation instead");
    Console.WriteLine("  --auto-dialogue                    DEBUG: settle every dialogue as an immediate success instead of holding");
    Console.WriteLine("                                     it. A dozen verbs only OPEN a conversation; this lets their test assert");
    Console.WriteLine("                                     about the verb rather than walk somebody else's tree");
    Console.WriteLine("  --npc-static                       DEBUG: pin every NPC to one area all day instead of following their schedule.");
    Console.WriteLine("  --silent                           DEBUG: open no audio device — no music, no sound effects. Used by the test suite.");
    Console.WriteLine("  --audio <winmm|openal>             Audio path: WinMM + system MIDI (Windows default) or OpenAL + SoundFont (elsewhere)");
    Console.WriteLine("  --soundfont <file>                 With the OpenAL path: play music with <file> instead of assets/audio/soundfont.sf2");
    Console.WriteLine("  --music-engine <synth|legacy>      Music: the composer and synthesiser (default) or the first engine via MIDI, for comparison");
    Console.WriteLine("  --music-clean                      Music without its wear (reduced rate and bits, rare tape faults), for comparison");
    Console.WriteLine("  --log-file <path>                  DEBUG: write the run's log to <path> instead of log.txt. Used by the test suite.");
    Console.WriteLine("  --hidden                           DEBUG: create the window without showing it — no window on screen, no focus");
    Console.WriteLine("                                     taken. The GL context and every mode still run. Used by the test suite.");
    Console.WriteLine("                                     Where somebody stands at a given hour is drawn from the location seed, so an");
    Console.WriteLine("                                     NPC verb's test cannot otherwise name the room");
    Console.WriteLine("  --location-id <n>                  DEBUG: build every scene as location id <n>, whatever vertex you stand on.");
    Console.WriteLine("                                     A scene is a pure function of its id, so this is what makes --verb-probe's");
    Console.WriteLine("                                     reported rooms and objects actually exist in the run");
    Console.WriteLine("  --grant-item <id[,id…]>            DEBUG: put named items in the starting pack (e.g. axe, pick, shovel, fishing_rod).");
    Console.WriteLine("  --empty-pack                       DEBUG: with --skip-childhood, take the random starting kit away (--grant-item still given), so a script knows what is carried.");
    Console.WriteLine("  --grant-coins <coin=n[,…]>         DEBUG: put coins in the purse: low|middle|high of the local coinage, or a coin's name.");
    Console.WriteLine("                                     Five verbs are tool-gated and refused outright without one, and the starting");
    Console.WriteLine("                                     kit is random — so their success test is unwritable without this");
    Console.WriteLine("  --fill-party                       DEBUG: after the childhood phase, fill the party to max_companions with generated");
    Console.WriteLine("                                     NPCs — the last slot a beast, every slot before it a human");
    Console.WriteLine("  --cpu                              Run LLM on CPU only, overriding the setting and the first-run probe");
    Console.WriteLine("  --gpu                              Run LLM on the installed GPU backend (models/llama/backends/), same override");
    Console.WriteLine("  --no-llm-probe                     Skip first-run compute-device detection; use whatever is already saved");
    Console.WriteLine("  --llm-threads <n>                  DEBUG: llama-server's -t for this run, over the saved setting — to measure at a");
    Console.WriteLine("                                     player's thread count on a machine with more cores");
    Console.WriteLine("  --llm-seed <n>                     DEBUG: send a sampler seed with every request, so two measured runs of one");
    Console.WriteLine("                                     script take the same narrative path");
    Console.WriteLine("  --no-chronicler                    DEBUG: record the journal but never write it up in the background — the");
    Console.WriteLine("                                     'without' half of measuring what the chronicler costs");
    Console.WriteLine("  --developer-keys                   Enable the developer keyboard shortcuts (D/M/F/G/H/J, R/K, C/V, W/S zoom,");
    Console.WriteLine("                                     Tab outside exploration). Off by default, as in a shipped build,");
    Console.WriteLine("                                     which ignores this flag");
    Console.WriteLine("  --seed <n>                         Fix the master RNG seed for a reproducible run (world, spawn, dice).");
    Console.WriteLine("                                     Names the world outright, so New skips the moon-selection screen");
    Console.WriteLine("  --start-at <name>                  DEBUG: spawn on the first biome/location matching <name> (e.g. village, farm)");
    Console.WriteLine("  --world-variant <id>               DEBUG: generate every world as that variant instead of the one its seed names");
    Console.WriteLine("                                     (temperate, drowned, continental, insular, montane, eroded, sylvan,");
    Console.WriteLine("                                     arable, desolate, littoral). A save made under it will not continue without it");
    Console.WriteLine("  --start-area <name>                DEBUG: open narration in the first area of the location matching <name>");
    Console.WriteLine("                                     (e.g. pigsty, smithy). --start-at picks the location, this picks the room:");
    Console.WriteLine("                                     without it a script lands in whichever area was built first and has to walk");
    Console.WriteLine("  --observe-only <name>              DEBUG: a script's `click observe <kind>` lands on the element matching <name> (e.g. pig).");
    Console.WriteLine("                                     It otherwise lands on the first symbol of that kind out of a dozen,");
    Console.WriteLine("                                     so a script that wants to act on one thing cannot count on reaching it");
    Console.WriteLine("  --period <name>                    DEBUG: arrive at every location at this time of day (dawn…night) instead of a random one");
    Console.WriteLine("  --dither [mode[:levels[:scale]]]   Retune the final full-screen dither layer (mode off|bayer|mono|noise).");
    Console.WriteLine("                                     Resting state is bayer:6:1; game events pulse it for 0.15s.");
    Console.WriteLine("                                     In-game: F cycles the mode, G the palette depth, H the grain, J the event pulses");
    Console.WriteLine("  --glow [on|off|<strength>]         The glow layer: the halo every lit glyph sheds into the dark. Outranks the");
    Console.WriteLine("                                     saved Settings switch for this run; a number sets its strength (default 0.5)");
    Console.WriteLine("  --no-encounters                    DEBUG: never roll a random travel encounter. For scripted runs: an");
    Console.WriteLine("                                     encounter puts the game in EncounterPrompt, where a script waiting");
    Console.WriteLine("                                     for LocationInteraction hangs until its timeout");
    Console.WriteLine("  --allow-reentry                    DEBUG: let a world-map click on your own vertex re-enter that location.");
    Console.WriteLine("                                     The game refuses it — arriving somewhere already opens it, so a visit");
    Console.WriteLine("                                     costs a journey. Scripts need it: `travel here` is how they get in");
    Console.WriteLine("  --start-fight <creature>           DEBUG: begin a fight on reaching the world map (wolf, bear, bandit, brigand,");
    Console.WriteLine("                                     the climate beasts, and the great reptiles: crocodile, giant monitor, horned");
    Console.WriteLine("                                     lizard, cave lizard, carnotaurus, stegosaurus, triceratops, ankylosaurus).");
    Console.WriteLine("                                     The only way a script can reach fight mode: the real routes in are a random");
    Console.WriteLine("                                     travel encounter (which scripts disable) or provoking an NPC through dialogue");
    Console.WriteLine("  --encounter-on-arrival <creature>  DEBUG: force a travel encounter on the FINAL step of the next journey, once.");
    Console.WriteLine("                                     That step raises the step and arrival events from one call, so the fight begins");
    Console.WriteLine("                                     with no path left to walk — the case that stranded the run in Traveling");
    Console.WriteLine("  --encounter-mid-journey <creature> DEBUG: force a travel encounter on the first step of the next journey that is");
    Console.WriteLine("                                     not its last, once. Winning it resumes the walk — the case that walked the rest of");
    Console.WriteLine("                                     the way over a black screen. Needs a journey of two steps or more");
    Console.WriteLine("  --spawn-beast <name>               DEBUG: put a beast (wolf, boar, bear, black bear, stray dog, fox, the climate");
    Console.WriteLine("                                     beasts, or a great reptile such as crocodile or stegosaurus) in the opening");
    Console.WriteLine("                                     area of every scene, at every period. A wilderness factory only rolls one in");
    Console.WriteLine("                                     10-40% of the time and then lets it roam, so appease/tame are otherwise luck");
    Console.WriteLine("  --goal-only <verb-id>              DEBUG: the act a thought comes to must be of this verb (e.g. tame). Without");
    Console.WriteLine("                                     it a thinking mind takes the act it is most drawn to among those the");
    Console.WriteLine("                                     observed object affords.");
    Console.WriteLine("                                     The CLI's `goal` command sets the same thing, for a script that needs to change it");
    Console.WriteLine("  --means-only <mm-id>               DEBUG: the one means left beside a thought (the action modus mentis asked to");
    Console.WriteLine("                                     carry the act out) is this one. Examining is refused by any action modus mentis");
    Console.WriteLine("                                     without Observation, so an examine script names one. CLI twin: `means`");
    Console.WriteLine("  --scene-observation                DEBUG: under --cli, open the scene box (picture and overall observation) on arrival,");
    Console.WriteLine("                                     on a new area or a new hour, as a player sees it. Off under --cli by default");
    Console.WriteLine("  --tree-growth                      DEBUG: under --cli, grow the tree of thoughts a cell at a time as a player sees it,");
    Console.WriteLine("                                     instead of whole at once (`wait for` between snaps to catch it growing)");
    Console.WriteLine("  --picture-reveal                   DEBUG: under --cli, draw a box's picture (a place's, a mind's) step by step as a");
    Console.WriteLine("                                     player sees it, instead of whole at once");
    Console.WriteLine("  --portrait-frames                  DEBUG: under --cli, film a face being made (its loading frames), as in play");
    Console.WriteLine("  --area-art-size <WxH>              DEBUG: give the area pictures this room on screen instead of 80x40 cells (e.g. 60x30)");
    Console.WriteLine("  --area-art-coarse                  DEBUG: draw the area pictures in the terminal's own cells (80x40) instead of half cells (160x80)");
    Console.WriteLine("  --fit                              DEBUG: under --playground, let the fit decide as in play: a mind may turn from");
    Console.WriteLine("                                     a thing, an act may go unthought, a means may be unwilling. Without it the");
    Console.WriteLine("                                     playground takes every step asked (which mind is paired with what is the fit's either way)");
    Console.WriteLine("  --refuse-focus                     DEBUG: every mind turns from what it is asked to look at (but a will from its");
    Console.WriteLine("                                     course, and a speaker from a person). The thing is then not looked at again this visit");
    Console.WriteLine("  --refuse-means <n>                 DEBUG: the first n means asked to carry an act out answer \"unwilling\"");
    Console.WriteLine("                                     (only those a refusal is left to)");
    Console.WriteLine("  --willingness <eager|reluctant>    DEBUG: a means takes an act on this way instead of as the fit says (difficulty");
    Console.WriteLine("                                     -1 / +1). Eager takes a difficulty-1 act to 0, which rolls no dice; reluctant raises 0 to 1");
    Console.WriteLine("  --penalty-only <kind>              DEBUG: a failed act draws only this kind of penalty from its verb's table:");
    Console.WriteLine("                                     wound, get_lost, waste_time or lose_focus. The draw is otherwise uniform,");
    Console.WriteLine("                                     so this is how a script reaches one. A table with none of it is a miss");
    Console.WriteLine("  --advance-days <n>                 DEBUG: push the world clock forward <n> days on first arrival at the world");
    Console.WriteLine("                                     map. The clock only moves on travel and work, and a wound takes 100-1000");
    Console.WriteLine("                                     days to close, so this is how a script sees healing without simulating years");
    Console.WriteLine("  --save-path <file>                 Use <file> as the save instead of %APPDATA%\\Cathedral\\save.json. Saving is");
    Console.WriteLine("                                     OFF by default under --cli, so a scripted run cannot clobber a real save;");
    Console.WriteLine("                                     pass this to turn it back on against a file of the script's own");
    Console.WriteLine("  --no-save                          Disable reading and writing the save entirely");
    Console.WriteLine("  --black-bile                       DEBUG: fill all four humor queues with black bile after creation, so the");
    Console.WriteLine("                                     next journey starves the protagonist. The only way a script can stage a");
    Console.WriteLine("                                     starvation death (old age uses --advance-days, wounds --start-fight)");
    Console.WriteLine("  --grant-mm <id[:lvl][,id[:lvl]…]>  DEBUG: grant modi mentis, each at its own level (default 1), into free memory slots. A mind of history is granted by its id (iconography:<subject>, historical:<event>:<stance>), if the world has its subject, or as history-here, history-related, history-unrelated, history-image.");
    Console.WriteLine("  --npc-opinion <id[,id…]>           DEBUG: what every person of a place holds of history, in place of what is drawn for them (same names)");
    Console.WriteLine("                                     The older 'a,b:3' still means every id at level 3");
    Console.WriteLine("  --organs <part|organ|all>=<n>[,…] DEBUG: set organ part scores on accepting the protagonist (ignores the point budget),");
    Console.WriteLine("                                     e.g. all=3,encephalon=5,viscera=5. Memory, noetic points and humors follow from them.");
    Console.WriteLine("                                     Given twice, the second is applied after the first");
    Console.WriteLine("  --humors <humor>[,…] | <queue>=<humor>[,…]  DEBUG: fill humor queues (paunch, hepar, spleen, pulmones, or all)");
    Console.WriteLine("                                     with these humors, e.g. voluptas or hepar=juvenescence,spleen=laetitia");
    Console.WriteLine("  --craft-audit [out.json]           Print the crafting audit (materials, trades, stations, supply) and exit");
    Console.WriteLine("  --mm-audit                         Print the modus-mentis content audit (hard-rule violations, coverage, soft stats) and exit");
    Console.WriteLine("  --will-audit [out.json]            Plan every will across the location kinds and its own places: coverage, related coverage, breadth");
    Console.WriteLine("  --will-trace <will-id> [location]  Why a will has or lacks something to do: its plans and every action its verbs are offered on");
    Console.WriteLine("  --play-audit                       Print the PLAY audit (share of areas holding a play, kinds of play, lessons) and exit");
    Console.WriteLine("  --will-lesson-audit                Every object that teaches a will must be one that will acts on or passes through on its way");
    Console.WriteLine("  --verb-audit                       Print the verb-coverage audit (verbs per observable vs targets, dead verbs,");
    Console.WriteLine("                                     unresolvable modus-mentis and tool ids, landmark counts) and exit");
    Console.WriteLine("  --outcome-audit                    Print the outcome catalogue (every consequence, who produces it, what produces nothing) and exit");
    Console.WriteLine("  --verb-probe                       Print, per verb, the flags that reach it from a cold start (for writing cli tests) and exit");
    Console.WriteLine("  --mm-reach-csv [path]              Write one CSV row per modus mentis: which of the five routes reaches it (childhood,");
    Console.WriteLine("                                     fight, action, dialogue, work) and which bodies can hold it (default mm_reachability.csv) and exit");
    Console.WriteLine("  --crime-audit                      Print the crime audit (contextual verb legality, the morality choice rules,");
    Console.WriteLine("                                     enmity surviving a rebuild and a save) and exit");
    Console.WriteLine("  --llm-probe-audit                  Re-measure every compute device (prompt-read and generate rates, cost per");
    Console.WriteLine("                                     request) and print which one wins and why, ignoring the cached result, and exit");
    Console.WriteLine("  --demo                             Behave as a demo build: limited runs (Config.Demo.MaxRuns), demo line on the menu");
    Console.WriteLine("  --demo-max-runs <n>                Demo mode with n runs instead of the configured number");
    Console.WriteLine("  --demo-state-dir <dir>             Demo mode with both run-count copies kept under <dir> instead of AppData");
    Console.WriteLine("  --demo-reset                       With --demo-state-dir: start from a fresh installation (for CLI scripts)");
    Console.WriteLine("  --forbidden-words-audit            Check the Layer 1 word list (placeholder names, re-replaced forms, known rewrites) and exit");
    Console.WriteLine("  --forbidden-words-dump <file.tsv>  Write the Layer 1 word list (category, form, replacement) as TSV and exit");
    Console.WriteLine("  --persona-flavour-scan <file>      Apply Layer 1 then each line's modus mentis flavour (lines: Class<TAB>text), print the changes and exit");
    Console.WriteLine("  --forbidden-words-scan <file>      Apply the Layer 1 word list to each line of a text file, print every change and exit");
    Console.WriteLine("  --demo-audit                       Check the demo run limit (tampering, missing/corrupt/inconsistent copies, the limit) and exit");
    Console.WriteLine("  --help, -h                         Show this help message");
    return;
}

// Dialogue-tree shape audit: print the report (warnings are listed, not fatal) and exit. Headless —
// no LLM, no game state, no window; the text counterpart of --dialogue-view.
if (args.Length >= 1 && args[0] == "--dialogue-audit")
{
    Console.WriteLine(Cathedral.Game.Dialogue.Tree.DialogueTreeAudit.BuildReport());
    return;
}

// ── Debug targeting flags, parsed BEFORE any early-returning mode ───────────
// The audits and --verb-probe return without ever reaching the rest of the argument parsing, so a
// flag read further down is invisible to them. --verb-probe in particular exists to report the
// situations that reach each verb, and it has to be able to sweep under the same conditions a test
// will run under — otherwise it reports that six affinity-gated verbs are unreachable, which is
// only true because it never saw the flag that would have unlocked them.

// --npc-affinity <level>: start every NPC at this affinity instead of Stranger.
for (int i = 0; i < args.Length - 1; i++)
{
    if (args[i] != "--npc-affinity") continue;
    if (Enum.TryParse<Cathedral.Game.Dialogue.Affinity.AffinityLevel>(args[i + 1], ignoreCase: true, out var lvl))
        Cathedral.Config.Debug.NpcAffinity = lvl;
    else
        Console.Error.WriteLine($"[debug] --npc-affinity: '{args[i + 1]}' is not an affinity level — ignored. "
                                + $"Try: {string.Join(", ", Enum.GetNames<Cathedral.Game.Dialogue.Affinity.AffinityLevel>())}");
    break;
}

// --auto-dialogue: settle every conversation as a success without entering Dialogue mode.
if (args.Any(a => a == "--auto-dialogue")) Cathedral.Config.Debug.AutoDialogue = true;

if (args.Any(a => a == "--npc-static")) Cathedral.Config.Debug.NpcStatic = true;

// --silent: open no audio device. The test suite passes this on every script.
if (args.Any(a => a == "--silent")) Cathedral.Config.Debug.Silent = true;

// --voice / --no-voice: whether the minds speak their texts aloud (models/voice/, src/audio/voice/).
// On in play; off for a script (--cli, --cli-script, --record), which would otherwise wait on every
// voice to be read and said, unless --voice asks for it. --no-voice wins, and a shipped build keeps it.
// --voice-threads n: the CPU threads the speech model reads with (default 2).
// --voice-inner x: how strong the shared inner-voice bus is (0-3, default 1.75), for trials.
{
    bool scripted = args.Any(a => a is "--cli" or "--cli-script" or "--record");
    Cathedral.Config.Voice.Enabled = !args.Contains("--no-voice") && (!scripted || args.Contains("--voice"));
    Cathedral.Config.Voice.Forced = args.Contains("--voice") && !args.Contains("--no-voice");
    int vt = Array.IndexOf(args, "--voice-threads");
    if (vt >= 0 && vt + 1 < args.Length && int.TryParse(args[vt + 1], out int threads))
        Cathedral.Config.Voice.Threads = Math.Clamp(threads, 1, 8);
    int vi = Array.IndexOf(args, "--voice-inner");
    if (vi >= 0 && vi + 1 < args.Length && float.TryParse(args[vi + 1], System.Globalization.NumberStyles.Float,
                                                          System.Globalization.CultureInfo.InvariantCulture, out float inner))
        Cathedral.Config.Voice.Inner = Math.Clamp(inner, 0f, 3f);
    // Every mind's own speaker is written into the model's table as it loads (MindVoiceDesign).
    Cathedral.Game.Narrative.MindVoices.Install();
}

// --audio <winmm|openal>: which audio path. Default is the platform's own (WinMM on Windows, OpenAL
// elsewhere); naming openal on Windows is how the cross-platform path is compared with it.
{
    int i = Array.IndexOf(args, "--audio");
    if (i >= 0 && i + 1 < args.Length)
    {
        if (args[i + 1].Equals("openal", StringComparison.OrdinalIgnoreCase)) Cathedral.Config.Debug.AudioBackend = Cathedral.Audio.AudioBackend.OpenAL;
        else if (args[i + 1].Equals("winmm", StringComparison.OrdinalIgnoreCase)) Cathedral.Config.Debug.AudioBackend = Cathedral.Audio.AudioBackend.WinMM;
        else Console.Error.WriteLine($"--audio {args[i + 1]}: expected winmm or openal; using the platform default.");
    }
}

// --soundfont <file>: the SoundFont the OpenAL path plays music with, instead of assets/audio/soundfont.sf2.
{
    int i = Array.IndexOf(args, "--soundfont");
    if (i >= 0 && i + 1 < args.Length) Cathedral.Config.Debug.SoundFontPath = args[i + 1];
}

// --music-clean: the music without its wear (reduced rate and bits, rare tape faults), for comparison.
if (args.Contains("--music-clean")) Cathedral.Config.Debug.MusicClean = true;

// --music-engine <synth|legacy>: which music engine plays. The legacy engine (MIDI to the system
// synth, or a SoundFont off Windows) is kept for comparison with the new one.
{
    int i = Array.IndexOf(args, "--music-engine");
    if (i >= 0 && i + 1 < args.Length)
    {
        if (Enum.TryParse<Cathedral.Audio.MusicEngineKind>(args[i + 1], ignoreCase: true, out var kind)) Cathedral.Config.Debug.MusicEngine = kind;
        else Console.Error.WriteLine($"--music-engine {args[i + 1]}: expected synth or legacy; using synth.");
    }
}

// --hidden: create the window without showing it. What run_tests.sh uses so a suite run does not put
// a hundred windows on screen and take the keyboard focus a hundred times.
if (args.Any(a => a == "--hidden")) Cathedral.Config.Debug.HiddenWindow = true;

// --record <dir>: film a CLI-driven run (see Cathedral.Game.Record.RecordMode). Parsed here, beside
// --silent and --hidden, because it sets both — and --debug/--view below read HiddenWindow.
for (int i = 0; i < args.Length; i++)
{
    if (args[i] != "--record") continue;
    Cathedral.Game.Record.RecordMode.IsActive = true;
    Cathedral.Game.Record.RecordMode.OutputDir =
        i + 1 < args.Length && !args[i + 1].StartsWith("--") ? args[i + 1] : "recording";
    for (int j = 0; j < args.Length - 1; j++)
    {
        string v = args[j + 1];
        switch (args[j])
        {
            case "--record-fps" when int.TryParse(v, out int fps):
                Cathedral.Game.Record.RecordMode.Fps = Math.Clamp(fps, 10, 60); break;
            case "--record-size":
                var wh = v.Split('x', 'X');
                if (wh.Length == 2 && int.TryParse(wh[0], out int rw) && int.TryParse(wh[1], out int rh))
                { Cathedral.Game.Record.RecordMode.Width = rw; Cathedral.Game.Record.RecordMode.Height = rh; }
                break;
            case "--record-ffmpeg":
                Cathedral.Game.Record.RecordMode.FfmpegPath = v; break;
            case "--record-cursor-speed" when double.TryParse(v, System.Globalization.NumberStyles.Float,
                                                              System.Globalization.CultureInfo.InvariantCulture, out double cs):
                Cathedral.Game.Record.RecordMode.CursorSpeed = Math.Clamp(cs, 200, 6000); break;
        }
    }
    Cathedral.Game.Record.RecordMode.Visible = args.Any(a => a == "--record-visible");

    // A recording runs in the background while its author does something else: no window unless asked
    // for, nothing played aloud (the music is captured as MIDI instead), and the model on the CPU — the
    // GPU has taken this machine's desktop down before. --gpu, parsed further down, still overrides that.
    Cathedral.Config.Debug.HiddenWindow = !Cathedral.Game.Record.RecordMode.Visible;
    Cathedral.Config.Debug.Silent = true;
    Cathedral.Config.Debug.ForcedLlmDevice = Cathedral.LLM.LlamaComputeDevice.Cpu;
    Cathedral.Audio.MidiCapture.Start(() => Cathedral.Game.Record.RecordMode.Now);
    Cathedral.Game.Record.RecordSession.Configure(args);
    Cathedral.Game.Cli.CliMode.IsActive = true;

    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"*** RECORD MODE: {Cathedral.Game.Record.RecordMode.OutputDir} " +
                      $"({Cathedral.Game.Record.RecordMode.Width}x{Cathedral.Game.Record.RecordMode.Height} @ {Cathedral.Game.Record.RecordMode.Fps} fps, " +
                      $"{(Cathedral.Game.Record.RecordMode.Visible ? "visible" : "hidden")}) ***");
    Console.ResetColor();
    break;
}

// --npc-hostile: every NPC counts the protagonist an enemy from the start.
if (args.Any(a => a == "--npc-hostile")) Cathedral.Config.Debug.NpcHostile = true;

// --location-type <name>: force which factory builds every location, ignoring the biome underfoot.
// --start-at only finds a biome the generated world happens to contain; this builds one regardless.
for (int i = 0; i < args.Length - 1; i++)
{
    if (args[i] != "--location-type") continue;
    Cathedral.Config.Debug.LocationType = args[i + 1];
    break;
}

// --world-variant <id>: generate every world as that variant instead of the one its seed names.
// Parsed here, before the audits return, so --world-variant-audit could honour it too.
for (int i = 0; i < args.Length - 1; i++)
{
    if (args[i] != "--world-variant") continue;
    Cathedral.Config.Debug.WorldVariant = args[i + 1];
    break;
}

// --location-id <n>: build every scene as that location id. What makes --verb-probe's findings and
// a real run agree — see Config.Debug.LocationId.
for (int i = 0; i < args.Length - 1; i++)
{
    if (args[i] != "--location-id") continue;
    if (int.TryParse(args[i + 1], out int locId)) Cathedral.Config.Debug.LocationId = locId;
    else Console.Error.WriteLine($"[debug] --location-id: '{args[i + 1]}' is not a number — ignored.");
    break;
}


// NPC generation audit: spawn a sample of every archetype twice, check determinism, trait
// resolution and body/skill/inventory shape, then exit. Headless — no LLM, no window, no world.
if (args.Length >= 1 && args[0] == "--npc-audit")
{
    Console.WriteLine(Cathedral.Game.Npc.Generation.NpcAudit.BuildReport());
    return;
}

// Item catalogue audit: report identity clashes, unreachable liquids, unweighed items and thin
// trade tags, then exit. Headless — reads ItemRegistry only, so no LLM, no window, no world.
// Crafting audit: materials, trades, where every station stands and what there is to work. Headless.
if (args.Length >= 1 && args[0] == "--craft-audit")
{
    Console.WriteLine(Cathedral.Game.Narrative.Crafting.CraftAudit.BuildReport(
        args.Length >= 2 && !args[1].StartsWith("--") ? args[1] : null));
    return;
}

// Fit audit: every mind, kind, archetype, implement, verb and dialogue reply has a row in the fit
// tables, every row keeps its rules, and the rows are balanced. Headless.
if (args.Length >= 1 && args[0] == "--fit-audit")
{
    Console.WriteLine(Cathedral.Game.Narrative.Fit.FitAudit.BuildReport(
        args.Length >= 2 && !args[1].StartsWith("--") ? args[1] : null));
    return;
}

// Fit sample: the decisions the fit makes in real places, as JSON lines, to be read by eye (the
// fit-data skill has the procedure). Headless.
if (args.Length >= 1 && args[0] == "--fit-sample")
{
    string path = args.Length >= 2 && !args[1].StartsWith("--") ? args[1] : "fit_sample.jsonl";
    var sample = Cathedral.Game.Narrative.Fit.FitSample.Draw(
        perFactory: args.Length >= 3 && int.TryParse(args[2], out int per) ? per : 2);
    Cathedral.Game.Narrative.Fit.FitSample.Write(sample, path);
    Console.WriteLine($"{sample.Decisions.Count} decisions and {sample.Questions.Count} questions from {sample.Scenes} places written to {path}");
    return;
}

if (args.Length >= 1 && args[0] == "--item-audit")
{
    Console.WriteLine(Cathedral.Game.Narrative.ItemAudit.BuildReport());
    return;
}

// Building + schedule audit: generate every inhabited location type across a sample of ids and check
// the invariants that fail silently — section partition, node-id collisions, doors bypassed by
// area-graph edges, workers with no bed, empty shop counters. Headless: no LLM, no window.
if (args.Length >= 1 && args[0] == "--building-audit")
{
    Console.WriteLine(Cathedral.Game.Scene.Building.BuildingAudit.BuildReport());
    return;
}

// Area art audit: every concrete area kind has a picture generator, and every generator draws at every
// light without throwing, at the right size, in the three hues. Headless.
if (args.Length >= 1 && args[0] == "--area-art-audit")
{
    Console.WriteLine(Cathedral.Game.AreaArt.AreaArtAudit.BuildReport());
    return;
}

// Mind art audit: every modus mentis has a picture (drawn by hand or a sigil of the table), and every
// picture draws, the same twice, at the right size, in the three hues. Headless.
if (args.Length >= 1 && args[0] == "--mind-art-audit")
{
    Console.WriteLine(Cathedral.Game.AreaArt.MindArtAudit.BuildReport());
    return;
}

// Portrait art audit: every face draws (every value of every argument, every beast), the same twice,
// at the right size, in the three hues; every species a member can be has one; and the human species
// of fifty worlds keep their rules (count, pools, names). Headless.
if (args.Length >= 1 && args[0] == "--portrait-art-audit")
{
    Console.WriteLine(Cathedral.Game.AreaArt.PortraitArtAudit.BuildReport());
    return;
}

// Voice audit: every organ a modus mentis names has a voice (a family that places it, colours it
// lends), and every mind's voice is listed. Headless; needs no model.
if (args.Length >= 1 && args[0] == "--voice-audit")
{
    Environment.ExitCode = Cathedral.Game.Narrative.VoiceTool.Audit();
    return;
}

// --voice-render <out.wav|dir> [--voice-mind <id>|all] [--voice-text "..."]: a mind's voice, read
// offline into a WAV (stereo, 32 kHz) with its timings; `all` writes one per mind into a folder.
// --voice-render-npc <dir> <sample.tsv> [--voice-dry] [--voice-people <world>]: people's lines read in
// their voices, as a stranger (and dry beside it), or in the accent of each people of a world; the
// sample's format is on VoiceTool.RenderNpcs.
if (args.Length >= 3 && args[0] == "--voice-render-npc")
{
    Environment.ExitCode = Cathedral.Game.Narrative.VoiceTool.RenderNpcs(args);
    return;
}

if (args.Length >= 2 && args[0] == "--voice-render")
{
    Environment.ExitCode = Cathedral.Game.Narrative.VoiceTool.Render(args);
    return;
}

// Area art tour: build every kind of location and draw its areas' pictures as a visit would, against
// the surroundings the build gives them, in the gallery's JSON format. Headless; a tool, not an audit.
if (args.Length >= 2 && args[0] == "--area-art-tour")
{
    Console.WriteLine(Cathedral.Game.AreaArt.AreaArtTour.Run(args[1],
        args.Length > 2 ? args[2] : ".", args.Length > 3 ? args[3] : "11", args.Length > 4 ? args[4] : "day",
        args.Length > 5 && args[5] == "all"));
    return;
}

// Biome audit: build a sample of every wilderness location and score it for diversity (three of a kind
// should be three different places), layout coherence (the map reads as the land) and exploration (the
// ways of moving besides a walk). Headless. An optional second argument narrows it to one biome.
if (args.Length >= 1 && args[0] == "--biome-audit")
{
    var report = Cathedral.Game.Scene.BiomeAudit.BuildReport(args.Length >= 2 ? args[1] : null);
    Console.WriteLine(report);
    return;
}

// World variant audit: build the terrain of every world variant across the first moons a player
// could pick it on, and check the things that make a world playable rather than merely generatable -
// land to walk on, fields to hang farms off, somewhere to spawn that is not a bare island. Headless:
// builds the mesh through IcosphereGeometry, so no window and no GL.
if (args.Length >= 1 && args[0] == "--world-variant-audit")
{
    Console.WriteLine(Cathedral.Glyph.Microworld.WorldVariantAudit.BuildReport());
    return;
}

// History audit: check the empire's hardcoded history (the Register of Blood, lifespans, accessions),
// then generate the history of every lore world and a sample of the rest, twice each, and check them
// for what fails silently - nondeterminism, a crowned corpse, a landlocked port, a realm holding
// nothing, a lore beat that never sprouted. Headless: builds worlds through HeadlessWorld.
// Coinage audit: the money of a sample of worlds - coinages per world, coins per coinage, what
// they are made of - and every rule it must keep (3 to 10 coinages, a coinage for every realm).
if (args.Length >= 1 && args[0] == "--coinage-audit")
{
    int count = args.Length >= 2 && int.TryParse(args[1], out var n) ? n : 40;
    string? json = args.Length >= 3 ? args[2] : null;
    string report = Cathedral.Game.Economy.CoinageAudit.BuildReport(count, json);
    Console.WriteLine(report);
    if (report.Contains("✗")) Environment.ExitCode = 1;
    return;
}

// Art audit: build sample worlds whole, place their art, and check every piece against what its region
// knows, the media rules, the iconography it teaches and the lore's images. Headless.
if (args.Length >= 1 && args[0] == "--art-audit")
{
    Console.WriteLine(Cathedral.Game.Scene.ArtAudit.BuildReport(args.Length >= 2 && !args[1].StartsWith("--") ? args[1] : null));
    return;
}

if (args.Length >= 1 && args[0] == "--history-audit")
{
    Console.WriteLine(Cathedral.Game.History.HistoryAudit.BuildReport());
    return;
}

// Verb-coverage audit: how much there is to DO in each location type, against the design targets.
// Headless — builds scenes and asks every verb whether it applies; no LLM, no window.
if (args.Length >= 1 && args[0] == "--verb-audit")
{
    Console.WriteLine(Cathedral.Game.Scene.VerbAudit.BuildReport());
    return;
}

// Play audit: where PLAY is offered (a quarter of the areas is the aim), what is played, what it teaches.
if (args.Length >= 1 && args[0] == "--play-audit")
{
    Console.WriteLine(Cathedral.Game.Scene.PlayAudit.BuildReport());
    return;
}

// Verb probe: for each verb, the exact flags that reach it from a cold start. What a CLI test for
// that verb has to open with. Headless: builds scenes and asks every verb; no LLM, no window.
// Outcome audit: the catalogue of consequences, who produces each, and the two silent faults —
// an outcome nothing produces, and a verb that rolls but changes nothing. Headless.
if (args.Length >= 1 && args[0] == "--outcome-audit")
{
    Console.WriteLine(Cathedral.Game.Narrative.OutcomeAudit.BuildReport());
    return;
}

// Demo run limit: tampering, missing and corrupted copies, inconsistent copies and the limit itself,
// against throwaway folders. Headless; never touches the real state files.
// Layer 1 word list: its structural rules and the sentences whose rewrite is known. Headless.
if (args.Length >= 1 && args[0] == "--forbidden-words-audit")
{
    Cathedral.Game.Narrative.Sanitizer.ForbiddenWordsAudit.Run();
    return;
}

// --forbidden-words-dump <file.tsv>: the whole Layer 1 list, by category.
if (args.Length >= 2 && args[0] == "--forbidden-words-dump")
{
    Cathedral.Game.Narrative.Sanitizer.ForbiddenWordsAudit.Dump(args[1]);
    return;
}

// --persona-flavour-scan <file>: lines of "ModusMentisClass<TAB>text", rewritten as the rewriter does.
if (args.Length >= 2 && args[0] == "--persona-flavour-scan")
{
    Cathedral.Game.Narrative.Sanitizer.ForbiddenWordsAudit.ScanFlavour(args[1]);
    return;
}

// --forbidden-words-scan <file>: apply the Layer 1 list to each line of a text file, print the changes.
if (args.Length >= 2 && args[0] == "--forbidden-words-scan")
{
    Cathedral.Game.Narrative.Sanitizer.ForbiddenWordsAudit.Scan(args[1]);
    return;
}

if (args.Length >= 1 && args[0] == "--demo-audit")
{
    Cathedral.DemoLimitAudit.Run();
    return;
}

// --journal-prompts <journals-dir> <out.jsonl>: the chronicler's prompts for tools/journal/ (see ChroniclerBench)
if (args.Length >= 3 && args[0] == "--journal-prompts")
{
    Cathedral.Game.Narrative.ChroniclerBench.Run(args[1], args[2]);
    return;
}

if (args.Length >= 1 && args[0] == "--save-audit")
{
    Cathedral.Game.Save.SaveAudit.Run();
    return;
}

// --export-sfx <dir>: the UI click and hover as WAV files — what tools/video lays under a recording.
if (args.Length >= 2 && args[0] == "--export-sfx")
{
    Cathedral.Audio.UiSfxPlayer.ExportWavs(args[1]);
    Console.WriteLine($"--export-sfx: hover.wav, click.wav and transition.wav written to {args[1]}");
    return;
}

// --export-music <out.mid> [--seconds n] [--mood name] [--tracks n]: the game's composer, captured as
// MIDI with no device open — a soundtrack for tools/video.
if (args.Length >= 1 && args[0] == "--export-music")
{
    Environment.ExitCode = Cathedral.Audio.MusicExport.Run(args);
    return;
}

// --render-music <out.wav> [--seconds n] [--mood m] [--seed n] [--tracks n] [--journey j.json]: the music,
// rendered faster than real time with its score beside it — what tools/music measures.
if (args.Length >= 1 && args[0] == "--music-census")
{
    Environment.ExitCode = Cathedral.Audio.Music.Orchestra.Census(args);
    return;
}

if (args.Length >= 1 && args[0] == "--render-music")
{
    Environment.ExitCode = Cathedral.Audio.Music.OfflineRender.Run(args);
    return;
}

// --music-audition <dir>: every instrument of the music synthesiser alone, one WAV each.
if (args.Length >= 1 && args[0] == "--music-audition")
{
    Environment.ExitCode = Cathedral.Audio.Music.Audition.Run(args);
    return;
}

// --scene-export <key> [--biome b] [--ids a-b] [--out file]: settled scenes as JSON, for charts and
// diagrams drawn from the generator itself. Headless.
if (args.Length >= 1 && args[0] == "--scene-export")
{
    Environment.ExitCode = Cathedral.Debug.SceneExport.Run(args);
    return;
}

if (args.Length >= 1 && args[0] == "--verb-probe")
{
    Console.WriteLine(Cathedral.Game.Scene.VerbProbe.BuildReport());
    return;
}

// Modus-mentis reachability: one CSV row per modus mentis, saying which of the five routes a player
// can actually reach it by — childhood, fight, action, dialogue, work — and which bodies can hold
// the lesson. The question the mm-grants skill raises and cannot settle, since reading the verbs
// route of five. Headless: no LLM, no window.
if (args.Length >= 1 && args[0] == "--mm-reach-csv")
{
    string reachPath = args.Length >= 2 && !args[1].StartsWith("--") ? args[1] : "mm_reachability.csv";
    string reachCsv  = Cathedral.Game.Narrative.MmReachAudit.BuildCsv(out string reachSummary);
    System.IO.File.WriteAllText(reachPath, reachCsv, new System.Text.UTF8Encoding(true));
    Console.WriteLine();
    Console.WriteLine(reachSummary);
    Console.WriteLine($"[mm-reach-csv] written to {System.IO.Path.GetFullPath(reachPath)}");
    return;
}

// Crime audit: contextual verb legality, the coded choice rules, and enmity outliving a visit —
// the three parts of the crime system that fail silently and that a --cli walk cannot reach.
// Headless: builds scenes and asks the rules directly; no LLM, no window.
if (args.Length >= 1 && args[0] == "--crime-audit")
{
    Console.WriteLine(Cathedral.Game.Scene.CrimeAudit.BuildReport());
    return;
}

// Will coverage audit: plan every will from every sampled location kind and from the places it
// belongs in, and report where it has something to do. Headless. An optional argument writes the
// numbers as JSON (reports/multi-target-wills.html is built from two such files).
if (args.Length >= 1 && args[0] == "--will-audit")
{
    Console.WriteLine(Cathedral.Game.Narrative.WillCoverageAudit.BuildReport(args.Length >= 2 && !args[1].StartsWith('-') ? args[1] : null));
    return;
}

// Will lesson audit: every object that teaches a will must be something that will acts on, or on its
// way — else picking the mind the object taught refuses the object. Headless.
if (args.Length >= 1 && args[0] == "--will-lesson-audit")
{
    Console.WriteLine(Cathedral.Game.Narrative.WillLessonAudit.BuildReport());
    return;
}

if (args.Length >= 2 && args[0] == "--will-trace")
{
    Console.WriteLine(Cathedral.Game.Narrative.WillCoverageAudit.Trace(args[1], args.Length >= 3 && !args[2].StartsWith('-') ? args[2] : null));
    return;
}

// Modus-mentis content audit mode: print the report (violations are listed, not fatal) and exit.
if (args.Length >= 1 && args[0] == "--mm-audit")
{
    // The persona-wording section tells a concrete noun by its word vector (PersonaLint).
    Cathedral.Game.Narrative.WordEmbedding.InitializeAsync().GetAwaiter().GetResult();
    Console.WriteLine(Cathedral.Game.Narrative.ModusMentisRuleValidator.BuildAuditReport());
    return;
}

// Compute-device audit: re-run the probe and print what it measured, ignoring the cached answer.
// The decision used to be invisible — a wrong one showed up as a game that sat on its loading bar,
// with nothing in the log to say the GPU had been picked on a rate that did not matter.
if (args.Length >= 1 && args[0] == "--llm-probe-audit")
{
    Console.WriteLine(Cathedral.LLM.LlamaProbe.BuildAuditReport());
    return;
}

// Validate the modus-mentis hard rules at every launch: any violation aborts the run.
try
{
    Cathedral.Game.Narrative.ModusMentisRuleValidator.ValidateOrThrow();
}
catch (Exception ex)
{
    Console.WriteLine($"❌ MODUS MENTIS VALIDATION FAILED:\n{ex.Message}");
    Console.WriteLine("Run with --mm-audit for the full content report.");
    return;
}

// Validate the childhood-reminescence outcome rules: the protagonist must always leave the
// childhood phase with at least one Semantic, one Procedural and one Sensory modusMentis.
try
{
    Cathedral.Game.Narrative.Reminescence.ReminescenceRuleValidator.ValidateOrThrow();
}
catch (Exception ex)
{
    Console.WriteLine($"❌ REMINESCENCE VALIDATION FAILED:\n{ex.Message}");
    return;
}

// Check for procedural music PoC mode
if (args.Length >= 1 && args[0] == "--music")
{
    Cathedral.Audio.MusicModeLauncher.Launch(args);
    return;
}

// Check for dialogue-tree viewer mode (graph every registered dialogue tree; no LLM/game needed)
if (args.Length >= 1 && args[0] == "--dialogue-view")
{
    Cathedral.Debug.DialogueViewLauncher.Launch();
    return;
}

// Check for fight area generator test mode
if (args.Length >= 1 && args[0] == "--fight-area")
{
    string mode = "random";
    var modeArgs = new System.Collections.Generic.Dictionary<string, string>();
    for (int i = 1; i < args.Length; i++)
    {
        if (args[i] == "--mode" && i + 1 < args.Length)
        {
            mode = args[++i];
        }
        else if (args[i].StartsWith("--") && i + 1 < args.Length && !args[i + 1].StartsWith("--"))
        {
            string key = args[i][2..]; // strip "--"
            modeArgs[key] = args[++i];
        }
    }
    Cathedral.Fight.FightAreaTestLauncher.Launch(mode, modeArgs);
    return;
}

// Check for draw mode (display previously saved layered ASCII art)
if (args.Length >= 2 && args[0] == "--draw")
{
    string folderPath = args[1];
    Cathedral.Game.ImageToTextModeLauncher.LaunchDrawMode(folderPath);
    return;
}

// Check for image-to-text converter mode
if (args.Length >= 2 && args[0] == "--img-to-txt")
{
    string imagePath = args[1];
    int maxImageWidth = 0;   // 0 means use full terminal width
    int maxImageHeight = 0;  // 0 means use full terminal height
    bool useNegative = false;
    bool autoContrast = false;
    float manualContrast = 1.0f; // 1.0 = no change, >1.0 = increase, <1.0 = decrease
    bool stretchToFit = false;
    
    // Parse optional arguments
    for (int i = 2; i < args.Length; i++)
    {
        if (args[i] == "--width" && i + 1 < args.Length && int.TryParse(args[i + 1], out int w))
        {
            maxImageWidth = w;
            i++; // Skip next arg
        }
        else if (args[i] == "--height" && i + 1 < args.Length && int.TryParse(args[i + 1], out int h))
        {
            maxImageHeight = h;
            i++; // Skip next arg
        }
        else if (args[i] == "--contrast" && i + 1 < args.Length && float.TryParse(args[i + 1], out float c))
        {
            manualContrast = c;
            i++; // Skip next arg
        }
        else if (args[i] == "--negative")
        {
            useNegative = true;
        }
        else if (args[i] == "--auto-contrast")
        {
            autoContrast = true;
        }
        else if (args[i] == "--stretch")
        {
            stretchToFit = true;
        }
    }
    
    Cathedral.Game.ImageToTextModeLauncher.Launch(imagePath, maxImageWidth, maxImageHeight, useNegative, autoContrast, manualContrast, stretchToFit);
    return;
}

// Check for --playground flag (replace all LLM calls with instant placeholders)
if (args.Any(a => a == "--playground"))
{
    Cathedral.Game.PlaygroundMode.IsActive = true;
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("*** PLAYGROUND MODE ACTIVE ***");
    Console.WriteLine("All LLM calls are replaced with placeholder text. No LLM server needed.");
    Console.ResetColor();
    Console.WriteLine();
}

// Check for --debug flag (can be combined with default launch)
if (args.Any(a => a == "--debug"))
{
    Cathedral.Game.DebugMode.IsActive = true;

    // The viewers are windows, and --hidden means no windows. This matters because every CLI script
    // passes --debug — it is what `strategy` needs — so without this a suite run opens the graph and
    // LLM viewers a hundred-odd times over, which is the thing --hidden exists to stop.
    Cathedral.Game.DebugMode.ShowViewers = !Cathedral.Config.Debug.HiddenWindow;

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("*** DEBUG MODE ACTIVE ***");
    if (Cathedral.Config.Debug.HiddenWindow)
        Console.WriteLine("Viewers suppressed by --hidden.");
    if (args.Any(a => a == "--cli" || a == "--cli-script"))
        Console.WriteLine("Combined with --cli: outcomes follow the preset `strategy` (no console prompts).");
    else
        Console.WriteLine("Dice rolls will prompt for manual override via console.");
    Console.ResetColor();
    Console.WriteLine();
}

// Check for --cli flag (drive the game from stdin and observe it as text)
if (args.Any(a => a == "--cli") || args.Any(a => a == "--cli-script") || Cathedral.Game.Record.RecordMode.IsActive)
{
    Cathedral.Game.Cli.CliMode.IsActive = true;
    for (int i = 0; i < args.Length; i++)
    {
        if (args[i] == "--cli-script" && i + 1 < args.Length)
            Cathedral.Game.Cli.CliMode.ScriptPath = args[i + 1];
        if (args[i] == "--cli-timeout" && i + 1 < args.Length && int.TryParse(args[i + 1], out int secs))
            Cathedral.Game.Cli.CliMode.RunTimeout = TimeSpan.FromSeconds(Math.Max(5, secs));
    }
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("*** CLI MODE ACTIVE ***");
    Console.WriteLine("The game is driven from stdin. Type `help` for the command list.");
    if (Cathedral.Game.Cli.CliMode.ScriptPath != null)
        Console.WriteLine($"Script: {Cathedral.Game.Cli.CliMode.ScriptPath}");
    Console.ResetColor();
    Console.WriteLine();
}

// Check for --view flag: viewers only, no console overriding
if (args.Any(a => a == "--view"))
{
    // --hidden wins: asking for both is contradictory, and the one that says "put nothing on screen"
    // is the more specific instruction. Said out loud, because a silently ignored --view is worse.
    Cathedral.Game.DebugMode.ShowViewers = !Cathedral.Config.Debug.HiddenWindow;
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("*** VIEW MODE ACTIVE ***");
    Console.WriteLine(Cathedral.Config.Debug.HiddenWindow
        ? "Viewers suppressed by --hidden, which overrides --view."
        : "LLM and scene viewers will open. No console decision overriding.");
    Console.ResetColor();
    Console.WriteLine();
}

// Check for --skip-childhood flag (skip ChildhoodReminescence + GetUp, randomly fill outcomes)
if (args.Any(a => a == "--skip-childhood"))
{
    Cathedral.Game.SkipChildhoodMode.IsActive = true;
    Console.ForegroundColor = ConsoleColor.Magenta;
    Console.WriteLine("*** SKIP-CHILDHOOD MODE ACTIVE ***");
    Console.WriteLine("Childhood reminescence + get-up phases will be skipped; starting skills/items are randomized.");
    Console.ResetColor();
    Console.WriteLine();
}

// Check for --mm flag (fill empty memory slots with random unheld modiMentis after childhood)
if (args.Any(a => a == "--mm"))
{
    Cathedral.Game.FillMemoryMode.IsActive = true;
    Console.ForegroundColor = ConsoleColor.Magenta;
    Console.WriteLine("*** FILL-MEMORY MODE ACTIVE ***");
    Console.WriteLine("After the childhood reminescence phase, empty memory slots are filled with random unheld modiMentis.");
    Console.ResetColor();
    Console.WriteLine();
}

// Check for --fill-party flag (fill the companion roster to its heart-derived ceiling after childhood)
if (args.Any(a => a == "--fill-party"))
{
    Cathedral.Game.FillPartyMode.IsActive = true;
    Console.ForegroundColor = ConsoleColor.Magenta;
    Console.WriteLine("*** FILL-PARTY MODE ACTIVE ***");
    Console.WriteLine("After the childhood phase, the party is filled to max_companions with generated NPCs (last one a beast).");
    Console.ResetColor();
    Console.WriteLine();
}

// Check for --weapons flag (give protagonist starter weapons)
// --npc-static: pin every NPC to one area all day, so a test can name the room they are in.
// --grant-item <id[,id…]>: seed the starting pack. What makes a tool-gated verb's success test
// writable at all — see GrantItemMode.
// --grant-coins <coin=n[,…]>: seed the purse, by rank of the local coinage (low|middle|high) or by name.
for (int i = 0; i < args.Length - 1; i++)
{
    if (args[i] != "--grant-coins") continue;
    var grants = new List<(string, int)>();
    foreach (var part in args[i + 1].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    {
        var kv = part.Split('=', 2);
        if (kv.Length == 2 && int.TryParse(kv[1], out int n)) grants.Add((kv[0], n));
        else Console.Error.WriteLine($"[debug] --grant-coins: '{part}' is not coin=n — skipped.");
    }
    Cathedral.Game.GrantCoinsMode.Grants = grants;
    break;
}

for (int i = 0; i < args.Length - 1; i++)
{
    if (args[i] != "--grant-item") continue;
    Cathedral.Game.GrantItemMode.ItemIds = args[i + 1]
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    break;
}

if (args.Any(a => a == "--empty-pack"))
    Cathedral.Game.GrantItemMode.EmptyPack = true;

if (args.Any(a => a == "--weapons"))
{
    Cathedral.Game.WeaponsMode.IsActive = true;
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("*** WEAPONS MODE ACTIVE ***");
    Console.WriteLine("Protagonist will start with an Arming Sword, a Hunting Bow, and a Round Shield.");
    Console.ResetColor();
    Console.WriteLine();
}

// Check for --cpu flag (run LLM on CPU only)
if (args.Any(a => a == "--cpu"))
{
    Cathedral.Config.Debug.ForcedLlmDevice = Cathedral.LLM.LlamaComputeDevice.Cpu;
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("*** CPU-ONLY MODE ***");
    Console.WriteLine("LLM will run entirely on CPU (no GPU layer offloading).");
    Console.ResetColor();
    Console.WriteLine();
}

// Check for --gpu flag (force the installed GPU backend, overriding the probe)
if (args.Any(a => a == "--gpu"))
{
    Cathedral.Config.Debug.ForcedLlmDevice = Cathedral.LLM.LlamaComputeDevice.Gpu;
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("*** GPU MODE ***");
    Console.WriteLine("LLM will use the installed GPU backend. Falls back to CPU if it cannot serve the model.");
    Console.ResetColor();
    Console.WriteLine();
}

// --llm-threads <n>: llama-server's thread count for this run (measuring at a player's core count)
{
    int i = Array.IndexOf(args, "--llm-threads");
    if (i >= 0 && i + 1 < args.Length && int.TryParse(args[i + 1], out int n) && n > 0)
        Cathedral.Config.Debug.ForcedLlmThreads = n;
}

// --llm-seed <n>: a sampler seed on every request, so two measured runs follow one path
{
    int i = Array.IndexOf(args, "--llm-seed");
    if (i >= 0 && i + 1 < args.Length && int.TryParse(args[i + 1], out int n))
        Cathedral.Config.Debug.LlmSeed = n;
}

// --no-chronicler: record the journal but never write it up in the background
if (args.Any(a => a == "--no-chronicler"))
    Cathedral.Config.Debug.ChroniclerDisabled = true;

// Check for --no-llm-probe (skip first-run hardware detection)
if (args.Any(a => a == "--no-llm-probe"))
{
    Cathedral.LLM.LlamaProbe.Enabled = false;
}

// Check for --developer-keys: the developer shortcuts are off by default, so a development run has
// the shipped keyboard (whose letters the management tabs use) unless it asks for them. A shipped
// build ignores the flag.
#if !SHIP
if (args.Any(a => a == "--developer-keys"))
{
    Cathedral.Config.Debug.DeveloperKeys = true;
}
#endif

// Reported every run, so a --cli script (and a player's log) can tell which keyboard is live.
// ASCII only: this goes to a console whose code page mangles an em dash when redirected.
Console.WriteLine(Cathedral.Config.Debug.DeveloperKeys
    ? "Developer keys: enabled (D/M/F/G/H/J, C/V, W/S zoom)"
    : "Developer keys: disabled - arrows rotate, Space re-centres, Escape opens the menu");

// (--seed is parsed and locked in at the very top of this file — see the comment there.)

// Debug placement/time flags. Both are inert unless passed, and exist so a --cli script can reach a
// feature directly instead of depending on where the seed happened to put the protagonist.
for (int i = 0; i < args.Length; i++)
{
    if (args[i] == "--start-at" && i + 1 < args.Length && !args[i + 1].StartsWith("--"))
        Cathedral.Config.Debug.StartAt = args[i + 1];

    if (args[i] == "--start-area" && i + 1 < args.Length && !args[i + 1].StartsWith("--"))
        Cathedral.Config.Debug.StartArea = args[i + 1];

    if (args[i] == "--observe-only" && i + 1 < args.Length && !args[i + 1].StartsWith("--"))
        Cathedral.Config.Debug.ObserveOnly = args[i + 1];

    if (args[i] == "--period" && i + 1 < args.Length &&
        Enum.TryParse<Cathedral.Game.Narrative.TimePeriod>(args[i + 1], ignoreCase: true, out var forced))
        Cathedral.Config.Debug.ForcedPeriod = forced;

    if (args[i] == "--no-encounters")
        Cathedral.Config.Debug.NoEncounters = true;

    if (args[i] == "--allow-reentry")
        Cathedral.Config.Debug.AllowReentry = true;

    if (args[i] == "--start-fight" && i + 1 < args.Length && !args[i + 1].StartsWith("--"))
        Cathedral.Config.Debug.StartFight = args[i + 1];

    if (args[i] == "--encounter-on-arrival" && i + 1 < args.Length && !args[i + 1].StartsWith("--"))
        Cathedral.Config.Debug.EncounterOnArrival = args[i + 1];

    if (args[i] == "--encounter-mid-journey" && i + 1 < args.Length && !args[i + 1].StartsWith("--"))
        Cathedral.Config.Debug.EncounterMidJourney = args[i + 1];

    if (args[i] == "--spawn-beast" && i + 1 < args.Length && !args[i + 1].StartsWith("--"))
        Cathedral.Config.Debug.SpawnBeast = args[i + 1];

    if (args[i] == "--goal-only" && i + 1 < args.Length && !args[i + 1].StartsWith("--"))
        Cathedral.Config.Debug.GoalOnly = args[i + 1];

    if (args[i] == "--means-only" && i + 1 < args.Length && !args[i + 1].StartsWith("--"))
        Cathedral.Config.Debug.MeansOnly = args[i + 1];

    if (args[i] == "--refuse-focus")
        Cathedral.Config.Debug.RefuseFocus = true;

    if (args[i] == "--scene-observation")
        Cathedral.Config.Debug.SceneObservationForced = true;

    if (args[i] == "--tree-growth")
        Cathedral.Config.Debug.TreeGrowthForced = true;

    if (args[i] == "--picture-reveal")
        Cathedral.Config.Debug.PictureRevealForced = true;

    if (args[i] == "--portrait-frames")
        Cathedral.Config.Debug.PortraitFramesForced = true;

    if (args[i] == "--area-art-coarse")
        Cathedral.Game.AreaArt.AreaPictures.Scale = 1;

    if (args[i] == "--area-art-size" && i + 1 < args.Length && !args[i + 1].StartsWith("--"))
    {
        var wh = args[i + 1].Split('x', 'X');
        if (wh.Length == 2 && int.TryParse(wh[0], out var artW) && int.TryParse(wh[1], out var artH)
            && artW is >= 20 and <= 90 && artH is >= 10 and <= 45)
        {
            Cathedral.Game.AreaArt.AreaPictures.CellsW = artW;
            Cathedral.Game.AreaArt.AreaPictures.CellsH = artH;
        }
        else
            Console.Error.WriteLine($"--area-art-size: expected WxH within 20x10..90x45, got '{args[i + 1]}'");
    }

    if (args[i] == "--penalty-only" && i + 1 < args.Length && !args[i + 1].StartsWith("--"))
    {
        if (Cathedral.Game.Scene.FailurePenalty.ParseKind(args[i + 1]) != null)
            Cathedral.Config.Debug.PenaltyOnly = args[i + 1];
        else
            Console.Error.WriteLine($"--penalty-only: unknown kind '{args[i + 1]}' (wound, get_lost, waste_time, lose_focus)");
    }

    if (args[i] == "--refuse-means" && i + 1 < args.Length && int.TryParse(args[i + 1], out var refuseMeans))
        Cathedral.Config.Debug.RefuseMeans = Math.Max(0, refuseMeans);

    if (args[i] == "--willingness" && i + 1 < args.Length && !args[i + 1].StartsWith("--"))
    {
        if (Enum.TryParse<Cathedral.Game.Narrative.Willingness>(args[i + 1], ignoreCase: true, out var willingness)
            && Enum.IsDefined(willingness) && willingness != Cathedral.Game.Narrative.Willingness.Unwilling)
            Cathedral.Config.Debug.WillingnessOverride = willingness;
        else
            Console.Error.WriteLine($"--willingness: unknown stance '{args[i + 1]}' (eager, willing, reluctant; a refusal is --refuse-means)");
    }

    if (args[i] == "--fit")
        Cathedral.Config.Debug.FitDecides = true;

    if (args[i] == "--advance-days" && i + 1 < args.Length &&
        double.TryParse(args[i + 1], System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out var advDays))
        Cathedral.Config.Debug.AdvanceDays = advDays;

    // --black-bile: sour every humor queue, so the next journey starves the protagonist.
    if (args[i] == "--black-bile")
        Cathedral.Config.Debug.BlackBile = true;

    // --npc-opinion <id[,id...]>
    if (args[i] == "--npc-opinion" && i + 1 < args.Length && !args[i + 1].StartsWith("--"))
        Cathedral.Config.Debug.NpcOpinions = args[i + 1].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    // --grant-mm <id[,id...]>[:level]
    if (args[i] == "--grant-mm" && i + 1 < args.Length && !args[i + 1].StartsWith("--"))
    {
        // Each entry is id[:level]. The original form "a,b:3" — one level after the last id — still
        // means every id at that level; any other spelling gives each id its own (default 1).
        var tokens = args[i + 1].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(t =>
            {
                int colon = t.LastIndexOf(':');
                return colon > 0 && int.TryParse(t[(colon + 1)..], out var l) ? (Id: t[..colon], Level: (int?)l) : (Id: t, Level: (int?)null);
            }).ToArray();
        bool sharedLevel = tokens.Length > 1 && tokens[^1].Level != null && tokens[..^1].All(t => t.Level == null);
        int shared = sharedLevel ? tokens[^1].Level!.Value : 1;
        if (tokens.Length > 0)
            Cathedral.Config.Debug.GrantModiMentis = tokens.Select(t => (t.Id, t.Level ?? shared)).ToArray();
    }

    // --organs <part|organ|all>=<n>[,…]. Given twice, the second is applied after the first: the
    // test runner puts every script on a body of every organ at 1, and a script's own scores go
    // over it.
    if (args[i] == "--organs" && i + 1 < args.Length)
    {
        var organs = args[i + 1].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(t => t.Split('=')).Where(p => p.Length == 2 && int.TryParse(p[1], out _))
            .Select(p => (p[0].ToLowerInvariant(), int.Parse(p[1])));
        Cathedral.Config.Debug.Organs = (Cathedral.Config.Debug.Organs ?? Array.Empty<(string, int)>()).Concat(organs).ToArray();
    }

    // --humors <humor>[,…] | <queue>=<humor>[,…]
    if (args[i] == "--humors" && i + 1 < args.Length)
    {
        Cathedral.Config.Debug.Humors = args[i + 1].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(t => t.Split('=') is var p && p.Length == 2 ? (p[0].ToLowerInvariant(), p[1]) : ("all", t)).ToArray();
    }
}
// Check for --dither [mode[:levels[:scale]]] — turns on the final full-screen shader layer.
// Bare --dither is bayer:4:2; F/G/H retune it live once the window is up.
for (int i = 0; i < args.Length; i++)
{
    if (args[i] != "--dither") continue;

    // The flag is this run's instruction and outranks the saved on/off state, which is applied
    // at startup only when nothing on the command line has spoken for the layer.
    Cathedral.Config.PostProcess.DitherModeSetByFlag = true;
    Cathedral.Config.PostProcess.DitherMode = 1;

    if (i + 1 < args.Length && !args[i + 1].StartsWith("--"))
    {
        string[] parts = args[i + 1].Split(':');
        Cathedral.Config.PostProcess.DitherMode = parts[0].ToLowerInvariant() switch
        {
            "off" => 0,
            "bayer" => 1,
            "mono" => 2,
            "noise" => 3,
            _ => 1
        };
        if (parts.Length > 1 && int.TryParse(parts[1], out int levels))
            Cathedral.Config.PostProcess.Levels = Math.Max(2, levels);
        if (parts.Length > 2 && int.TryParse(parts[2], out int scale))
            Cathedral.Config.PostProcess.PixelScale = Math.Max(1, scale);
    }

    Console.WriteLine($"Post-process: dither mode={Cathedral.Config.PostProcess.DitherMode} " +
                      $"levels={Cathedral.Config.PostProcess.Levels} pixelScale={Cathedral.Config.PostProcess.PixelScale}");
    break;
}

// Check for --glow [on|off|<strength>] — the halo layer. Like --dither, it outranks the saved switch.
for (int i = 0; i < args.Length; i++)
{
    if (args[i] != "--glow") continue;

    Cathedral.Config.PostProcess.GlowSetByFlag = true;
    Cathedral.Config.PostProcess.GlowEnabled = true;
    if (i + 1 < args.Length && !args[i + 1].StartsWith("--"))
    {
        string v = args[i + 1].ToLowerInvariant();
        if (v == "off") Cathedral.Config.PostProcess.GlowEnabled = false;
        else if (float.TryParse(v, System.Globalization.NumberStyles.Float,
                     System.Globalization.CultureInfo.InvariantCulture, out float k))
        {
            Cathedral.Config.PostProcess.GlowStrength = Math.Max(0f, k);
            Cathedral.Config.PostProcess.GlowEnabled = k > 0f;
        }
    }
    break;
}

// Validate narrative structure at startup
try
{
    Cathedral.Game.Narrative.NarrativeValidator.ValidateNarrativeStructure();
    Console.WriteLine();
}
catch (Exception ex)
{
    Console.WriteLine($"❌ NARRATIVE STRUCTURE VALIDATION FAILED: {ex.Message}");
    Console.WriteLine("Please fix the issues before continuing.");
    return;
}

Console.WriteLine("=== Cathedral - Location Travel Mode ===\n");
Console.WriteLine("Launching the integrated narrative exploration system...");
Console.WriteLine("Press Ctrl+C to exit at any time.\n");

if (Cathedral.Game.Record.RecordMode.IsActive)
    Cathedral.Game.LocationTravelModeLauncher.Launch(Cathedral.Game.Record.RecordMode.Width, Cathedral.Game.Record.RecordMode.Height);
else
    Cathedral.Game.LocationTravelModeLauncher.Launch();

// A --cli run fails its build step when any `expect` assertion failed.
if (Cathedral.Game.Cli.CliMode.IsActive && Cathedral.Game.Cli.CliMode.HasFailedAssertion)
{
    Console.WriteLine("[cli] run finished with FAILED assertions");
    Environment.ExitCode = 1;
}

