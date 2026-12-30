using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Cathedral.Terminal;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Cathedral.Game.Cli;

/// <summary>
/// Reads commands from stdin (and optionally a script file) and applies them to the running game.
///
/// <para><b>Threading.</b> stdin is read on a background thread and commands are queued; they are
/// executed from <see cref="Pump"/> on the game's update tick. Executing them on the reader thread
/// would race every piece of game state, and reading stdin on the update tick would stall rendering.</para>
///
/// <para><b>Design.</b> Commands name things, not coordinates — <c>click think hearth</c>, not
/// <c>click 34 12</c>. Coordinate-based scripts break on every layout change and are unwritable
/// without seeing the screen. Use <c>regions</c> to discover what is actionable right now.</para>
///
/// <para><b>Output.</b> Every response is prefixed <c>[cli]</c> so it can be separated from the
/// game's own logging, which shares stdout.</para>
/// </summary>
public sealed class CliDriver
{
    private readonly LocationTravelGameController _game;
    private readonly ConcurrentQueue<string> _queue = new();
    private Thread? _reader;

    /// <summary>Frames still to wait before the next command runs (set by <c>wait</c>).</summary>
    private int _idleFramesRequired;
    private int _idleFramesSeen;
    private bool _waiting;

    /// <summary>Whether the in-flight wait is an `advance` — see the drain block in <see cref="Pump"/>.</summary>
    private bool _draining;
    // `wait hold`: the wait is on the clock alone, not on the game being idle.
    private bool _holdOnly;

    /// <summary>Remaining preview CONTINUE presses `advance` may make before giving up.</summary>
    private int _drainPressesLeft;

    /// <summary>
    /// Wall-clock deadline for the current wait. Deliberately not a frame count: the update loop
    /// runs anywhere from 8 to 60 fps depending on what is being rendered, so a frame budget is
    /// minutes in one run and seconds in another.
    /// </summary>
    private DateTime _waitDeadline;

    /// <summary>
    /// Extra condition a <c>wait</c> must satisfy on top of idleness — e.g. "mode is
    /// LocationInteraction". Needed because parts of startup advance on their own: the game can be
    /// perfectly idle at ProtagonistCreation while still on its way to narration.
    /// </summary>
    private Func<bool>? _waitCondition;
    private string _waitDescription = "idle";

    /// <summary>Commands deferred until the current <c>wait</c> completes.</summary>
    private readonly Queue<string> _deferred = new();

    /// <summary>Frames of consecutive idleness required before `wait` returns.</summary>
    private const int IdleFramesToSettle = 3;

    /// <summary>Give up on a `wait` after this long rather than hanging the run.</summary>
    private static readonly TimeSpan DefaultWaitTimeout = TimeSpan.FromSeconds(30);

    /// <summary>Hard deadline for the whole run; the game closes itself when it passes.</summary>
    private DateTime _runDeadline;

    /// <summary>The --record filter: every command passes it first. Null outside a recording.</summary>
    private readonly Record.RecordGate? _record;

    public CliDriver(LocationTravelGameController game)
    {
        _game = game ?? throw new ArgumentNullException(nameof(game));
        _runDeadline = DateTime.UtcNow + CliMode.RunTimeout;
        if (Record.RecordMode.IsActive && Record.RecordSession.Pointer is { } pointer)
            _record = new Record.RecordGate(game, this, pointer);
    }

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    public void Start()
    {
        if (CliMode.ScriptPath is { } path)
        {
            if (File.Exists(path))
            {
                foreach (var line in File.ReadAllLines(path)) _queue.Enqueue(line);
                CliMode.Emit($"script loaded: {path}");
            }
            else
            {
                CliMode.Emit($"error: script not found: {path}");
            }
        }

        _reader = new Thread(ReadLoop) { IsBackground = true, Name = "cli-stdin" };
        _reader.Start();

        CliMode.Emit("ready — type `help` for commands");
    }

    private void ReadLoop()
    {
        try
        {
            string? line;
            while ((line = Console.ReadLine()) != null)
                _queue.Enqueue(line);
        }
        catch (Exception ex)
        {
            CliMode.Emit($"error: stdin closed ({ex.GetType().Name})");
        }
    }

    /// <summary>
    /// Drain and execute queued commands. Call once per update tick, on the game thread.
    /// </summary>
    public void Pump()
    {
        if (DateTime.UtcNow >= _runDeadline)
        {
            CliMode.HasFailedAssertion = true;
            CliMode.Emit($"FAIL: run timeout ({CliMode.RunTimeout.TotalSeconds:F0}s) — closing. mode={_game.CurrentMode}");
            _runDeadline = DateTime.MaxValue;   // only fire once
            _game.CliRequestClose();
            return;
        }

        // --record: a gesture or a held shot plays out before anything else runs — a `wait` included,
        // since the click it follows has not landed until the cursor arrives and presses.
        if (_record != null && _record.Tick()) return;

        // An in-flight `wait` gates everything behind it, so a script reads as a straight sequence.
        if (_waiting)
        {
            bool satisfied = (_holdOnly || _game.CliIsIdle()) && (_waitCondition?.Invoke() ?? true);
            if (satisfied) _idleFramesSeen++;
            else           _idleFramesSeen = 0;

            if (_idleFramesSeen >= _idleFramesRequired)
            {
                _waiting = false;

                // `advance` keeps pressing the preview box's CONTINUE until the box is gone. The box
                // may hold more than one text and each press only clears one, so a script that
                // presses once can land mid-stack and find no act waiting. Draining here rather than in the command means each press gets
                // a fresh settle before the next.
                if (_draining)
                {
                    // The time box sits between the dice and the narration (a wait asks how long) and
                    // after a commit (the hours rolling by): `advance` presses through it like a
                    // preview, taking the next period when it asks — the wait as it was before it
                    // asked — so a script that only means to get past it need not know it is there.
                    if (_drainPressesLeft > 0 && _game.CliNarration is { } tn
                        && tn.CliTimeBoxState() is "choosing" or "settled")
                    {
                        _drainPressesLeft--;
                        if (tn.CliTimeBoxState() == "choosing")
                            CmdClick(new[] { "period", tn.CliTimeBoxChoices()[0].Period.ToString() });
                        else
                            CmdClick(new[] { "continue" });
                        RestartWait($"advance ({_drainPressesLeft} press(es) left)", _drainTimeout);
                        return;
                    }

                    var pv = ActivePreview();
                    if (pv is { Active: true, Complete: true } && _drainPressesLeft > 0)
                    {
                        _drainPressesLeft--;
                        if (_record != null) _record.PressContinue();   // aimed and pressed like any click
                        else CmdClick(new[] { "continue" });
                        RestartWait($"advance ({_drainPressesLeft} press(es) left)", _drainTimeout);
                        return;
                    }

                    _draining = false;
                    CliMode.Emit(pv is { Active: true }
                        ? "advance done (preview still generating — try a longer timeout)"
                        : "advance done (no preview pending)");
                }
                else
                {
                    CliMode.Emit($"wait done ({_waitDescription})");
                }
            }
            else if (DateTime.UtcNow >= _waitDeadline)
            {
                // Never hang: report and fall through so the script reaches its `quit`.
                _waiting = false;
                CliMode.HasFailedAssertion = true;
                CliMode.Emit($"FAIL: wait timed out ({_waitDescription}; mode={_game.CurrentMode}, idle={_game.CliIsIdle()})");
            }
            else
            {
                return;
            }
        }

        // A started gesture (--record) parks what follows exactly as a wait does.
        bool Blocked() => _waiting || (_record?.Busy ?? false);

        while (_deferred.Count > 0)
        {
            Execute(_deferred.Dequeue());
            if (Blocked()) return;   // a deferred command started another wait
        }

        while (_queue.TryDequeue(out var line))
        {
            Execute(line);
            if (Blocked())
            {
                // Park the rest of this batch behind the wait.
                while (_queue.TryDequeue(out var rest)) _deferred.Enqueue(rest);
                return;
            }
        }
    }

    // ── Dispatch ──────────────────────────────────────────────────────────────

    private void Execute(string raw)
    {
        string line = raw.Trim();
        if (line.Length == 0 || line.StartsWith('#')) return;

        CliMode.Emit($"> {line}");

        var parts = Tokenize(line);
        string cmd = parts[0].ToLowerInvariant();
        var rest = parts.Skip(1).ToArray();

        // --record: pointer commands become gestures, and what a player cannot do is refused.
        if (_record != null && _record.Intercept(cmd, rest, line)) return;

        try
        {
            switch (cmd)
            {
                case "help":        CmdHelp();                        break;
                // `when <GameMode> <command…>`: run the command only in that mode. For scripts driving a
                // real model, whose path a script cannot know in advance (an act may open a conversation).
                case "when":
                    if (rest.Length >= 2 && Enum.TryParse<GameMode>(rest[0], ignoreCase: true, out var whenMode))
                    {
                        if (_game.CurrentMode == whenMode) Execute(string.Join(' ', rest.Skip(1)));
                        else CliMode.Emit($"skipped: not in {whenMode}");
                    }
                    else CliMode.Emit("error: when <GameMode> <command…>");
                    break;
                case "state":       CmdState();                       break;
                case "dump":        CmdDump(rest);                    break;
                case "snap":        CmdSnap(rest);                    break;
                case "glow":        CmdGlow(rest);                    break;
                case "dither":      CmdDither(rest);                  break;
                case "regions":     CmdRegions();                     break;
                case "world":       CmdWorld();                       break;
                case "world-regions": CmdWorldRegions(rest);         break;
                case "world-variant": CmdWorldVariant();             break;
                case "history":
                    foreach (var l in _game.CliHistoryLines(rest.Length > 0 ? rest[0].ToLowerInvariant() : "summary"))
                        CliMode.Emit(l);
                    break;
                case "destinations":CmdDestinations(rest);            break;
                case "click":       CmdClick(rest);                   break;
                case "point":       CmdPoint(rest);                   break;
                case "travel":      CmdTravel(rest);                  break;
                case "travel-go":   CmdTravelGo();                    break;
                case "gather":      CmdGather(rest);                  break;
                case "trade":       CmdTrade(rest);                   break;
                case "craft":       CmdCraft(rest);                   break;
                case "manage":      CmdManage(rest);                  break;
                case "select":      CmdSelect(rest);                  break;
                case "key":         CmdKey(rest);                     break;
                case "scroll":      CmdScroll(rest);                  break;
                case "strategy":    CmdStrategy(rest);                break;
                case "goal":        CmdGoal(rest);                    break;
                case "means":       CmdMeans(rest);                   break;
                case "refuse-focus": CmdRefuseFocus(rest);            break;
                case "observe":     CmdObserve(rest);                 break;
                case "fight-end":   CmdFightEnd(rest);                break;
                case "fight-deplete": CmdFightDeplete(rest);          break;
                case "fight-wound": CmdFightWound(rest);              break;
                case "wound":       CmdWound(rest);                   break;
                case "cripple":     CmdCripple(rest);                 break;
                case "starve":      CmdStarve(rest);                  break;
                case "hostile":     CmdHostile(rest);                 break;
                case "clock":       CmdClock(rest);                   break;
                case "wait":        CmdWait(rest);                    break;
                case "advance":     CmdAdvance(rest);                 break;
                case "expect":      CmdExpect(rest, expectPresent: true);  break;
                case "expect-not":  CmdExpect(rest, expectPresent: false); break;
                case "expect-legend":     CmdExpect(rest, expectPresent: true, legend: true);  break;
                case "expect-not-legend": CmdExpect(rest, expectPresent: false, legend: true); break;
                case "expect-verb": CmdExpectVerb(rest);              break;
                case "expect-no-verb": CmdExpectNoVerb(rest);         break;
                case "inspect":     CmdInspect(rest);                  break;
                case "expect-state":    CmdExpectState(rest, want: true);  break;
                case "expect-no-state": CmdExpectState(rest, want: false); break;
                case "expect-outcome": CmdExpectOutcome(rest, want: true);  break;
                case "expect-no-outcome": CmdExpectOutcome(rest, want: false); break;
                case "allow-flag-miss": CmdAllowFlagMiss(rest);       break;
                case "save":        CmdSave(rest);                    break;
                case "crash-report": CmdCrashReport(rest);            break;
                case "journal":     Report(rest.Length == 2 && rest[0] == "dump" && _game.CliDumpJournal(rest[1])
                                               ? null : "journal dump <file.json> — needs a run and a writable path",
                                           $"journal written to {(rest.Length > 1 ? rest[1] : "")}"); break;
                case "pause":       Report(_game.CliOpenPauseMenu() ? null : "could not open the pause menu",
                                           "opened the pause menu"); break;
                case "quit":        CmdQuit();                        break;
                default:            CliMode.Emit($"error: unknown command '{cmd}' (try `help`)"); break;
            }
        }
        catch (Exception ex)
        {
            CliMode.Emit($"error: {ex.GetType().Name}: {ex.Message}");
        }
    }

    /// <summary>
    /// The preview box currently on screen, wherever it lives. Narration owns one and a conversation
    /// owns another, and <c>advance</c> has to drain whichever is up.
    ///
    /// <para>Reading only narration's made <c>advance</c> a no-op in Dialogue mode, so a dialogue
    /// script had to press <c>click continue</c> by hand and guess how many times. Same
    /// idiom everywhere now.</para>
    /// </summary>
    private (bool Active, string Title, string Text, bool Complete)? ActivePreview()
    {
        var dialogue = _game.CliDialogue?.Controller?.CliPreview();
        if (dialogue is { Active: true }) return dialogue;
        return _game.CliNarration?.CliPreview();
    }

    /// <summary>Split on whitespace, honouring "double quoted" arguments.</summary>
    private static string[] Tokenize(string line)
    {
        var tokens = new List<string>();
        var sb = new StringBuilder();
        bool inQuotes = false;
        foreach (char c in line)
        {
            if (c == '"') { inQuotes = !inQuotes; continue; }
            if (!inQuotes && char.IsWhiteSpace(c))
            {
                if (sb.Length > 0) { tokens.Add(sb.ToString()); sb.Clear(); }
                continue;
            }
            sb.Append(c);
        }
        if (sb.Length > 0) tokens.Add(sb.ToString());
        return tokens.Count > 0 ? tokens.ToArray() : new[] { "" };
    }

    // ── Commands: observation ─────────────────────────────────────────────────

    private static void CmdHelp() => CliMode.EmitBlock("""
        Observation
          state                     current mode + phase flags (loading, dice, noetic, …)
          dump [--color]            the terminal grid as text; --color annotates greyed lines
          snap <file.png>           the next frame drawn, as a PNG — colours and layout, which
                                    `dump` cannot see. Waits until it is written
          glow [on|off|<strength>]  switch the glow layer for this run, or set its strength
                                    (nothing saved); bare `glow` reports it. With `snap`, the
                                    way to take a before/after of one frame
          glow flicker <amount>     how far the halo falters (0 = steady, default 0.15)
          glow protect <0..1>       how firmly dark text on a lit fill is kept from the halo
          glow outline <0..1> [px]  the dark contour round light text, and its width
          glow detail <0..1>        keep holes inside glyphs (a face's eyes) from the halo
          glow clock <secs|live>    pin the falter's clock, so frames snapped at fixed steps
                                    film it evenly; `live` hands it back to the frame clock
          dither [on|off]           the same for the dither layer
          regions                   what is actionable right now (the handles `click` accepts)
          world                     avatar vertex, biome, location, travel range, region
          world-variant             which kind of world this is, its thresholds, and the whole table
          world-regions [vertex]    the world's division into regions: sizes, seeds, borders,
                                    palette. With a vertex, just that vertex's region
          history [what]            the world's generated history: summary (default), realms,
                                    faiths, places, figures, seeds, events (last 60), all, empire.
                                    `key K` toggles the realm overlay. To ASSERT, use
                                    `inspect world-history` / `inspect world-realms`
          destinations              reachable vertices, by name
        Action
          click end-run             the death screen's END RUN button, back to the main menu
          save roundtrip            capture the run, serialise it, rebuild it and compare. Fails
                                    naming the first field that did not survive. The save test that
                                    fits a one-launch-per-script runner
          save dump | save read     print the LIVE run / what is ON DISK. To ASSERT on either, use
                                    `inspect save` / `inspect savefile` with expect-state — `expect`
                                    scans the rendered screen and never sees these
          save write | save erase   force a write / delete the save, bypassing autosave and death
          crash-report [text]       write a crash report and preserve log.txt under a name the next
                                    launch will not overwrite, then print that name. The reporter is
                                    otherwise unreachable from a script: it fires only when a phase
                                    fails, and --playground never makes the calls that can fail
          allow-flag-miss <flag>    declare that a narrowing flag is expected to match nothing, so
                                    its miss does not fail the run. For scripts that test an ABSENCE
          observe <name|none>       pin what `click observe <kind>` lands on, the way `goal` pins
                                    the act. Same switch as --observe-only
          expect-verb <verb-id>     assert which verb the last executed action carried. What a
                                    verb test must assert: `expect SUCCESS` matches ANY action's
                                    outcome banner and so passes on the wrong verb
          expect-no-verb <verb-id>  assert an action ran and it was NOT that verb. For a gate that
                                    withholds a verb: `goal` falls back to the other goals when its
                                    verb is not offered, so the action that runs is the proof
          inspect [subject]         print the game state an outcome can change, by STABLE id:
                                    items / coins / where / party / wounds / skills / npcs / pois /
                                    routines / noetic / humors / trees / known / world-regions / world-variant /
                                    world-history / world-realms / world-events / opinions (what each
                                    person present holds of history), or all. What
                                    cli/outcome/ asserts on — the
                                    chip says the player was told, this says the world actually
                                    moved. `noetic` carries the phase budget and the acting body's
                                    tool proficiency, neither of which `expect` can reach;
                                    `dialogue` the tree id of the last
                                    conversation queued (a confrontation's id names its crime);
                                    `trees` the played member's thought trees, node by node;
                                    `texts` (by name only) what each node says — on screen a text
                                    is read once in the preview box and then only under the pointer;
                                    `symbols` (by name only) what the map offers a click, as
                                    `regions` lists it; `offers` (by name only) the act each `!` and `?`
                                    would propose: `offer will|think verb= mind= on "<element>" text=`
          expect-state <subj> <text>  assert `inspect <subj>` reports a line containing <text>.
                                    What cli/outcome/ asserts with: `expect` reads the SCREEN,
                                    this reads the world
          expect-no-state <subj> <text>  the negative form (an NPC gone, an item no longer held)
          expect-outcome <id>       assert an outcome of that id was applied this run (see
                                    --outcome-audit for the catalogue). `expect <chip>` proves
                                    what the player was TOLD; this proves what ran, which is the
                                    only way to assert the outcomes that show no chip
          expect-no-outcome <id>    the negative form, for asserting something did NOT happen
          click observe <kind|name> [in <area>] [with <mm-id>]
                                    click an unobserved symbol on the narration map: the mind
                                    paired with it looks at it, or turns from it. A kind (way,
                                    person, hostile, thing) is the first anonymous symbol of it
                                    (--observe-only narrows which); a name is that element, known
                                    or — for a script only — not yet. `with` names the mind that
                                    looks in place of the one on the symbol (`regions` ends each
                                    line on `by <mm-id>`), which a player cannot do
          click think <name|last> [with <mm-id>]
                                    a ? after an observed element: its mind thinks of the act it
                                    is most drawn to, and leaves beside the thought the means that
                                    may carry it out. There is one ? a mind; with a goal pinned
                                    (`goal`, --goal-only) the one that would think of it. `last`
                                    is whatever was observed last (`speak` takes it too)
          click will <name|last> [with <mm-id>]
                                    a ! after an observed element: a will its course begins on
                                    proposes the first step toward what it wants. An act a will
                                    wants is offered to no ?. `with` says which will, when several
                                    want something of the element
          click speak <name> [to <member>] [with <mm-id>]
                                    a speech mark after an observed element: speak of it to a
                                    companion within hearing — there is one mark a listener, and
                                    with no `to` it is the first
          click means [<mm-id|n>]   a means beside a thought: that mind is asked to carry the act
                                    out, and takes it on (the act then waits) or refuses. With no
                                    name, the first of the latest thought — the best fitted, or
                                    the one `means` / --means-only pins. Each is asked once
          click act <n|word>        ROLL a waiting act, by position (the order proposed) or by a
                                    word of its text or its verb id. Costs no point
          click tool [<item|n>]     an implement beside a waiting act, by the thing's id or a word
                                    of its name: it serves (the act with it waits as a second
                                    act) or is refused. A point either way
          click fold <name>         an observed element: fold its tree away, or unfold it. What
                                    is folded is not drawn and answers no click (`inspect trees`
                                    says folded=yes)
          click root <area>         the root symbol of the tree under an area's card: fold the
                                    whole of that tree away, or unfold it (`regions` lists
                                    `click root "<area>"`, with `(folded)`; `inspect trees` says
                                    area_folded=yes on its elements)
          click member <name>       play another member of the party (their token on the map)
          click area <name>         walk the played member to an area by ways the party knows,
                                    as a click on its card does
          click scene               the eye before the name of where the played member stands:
                                    the scene told there opened again, picture and text, until
                                    `click continue` (`inspect scene` reads box=again)
          click exit                the way out of the place: LEAVE, or RUNAWAY when confronted
                                    (`inspect where` reports which, as exit=)
          click mind <n>            ask a mind to speak in a conversation: its reply takes the
                                    place of its name (then `click option <n>`)
          click option <n>          say a dialogue reply, by index, once its mind has spoken
          click period <name>       pick the hour a wait lasts until, while the time box asks
                                    (`advance` picks the next period by itself)
          click hour <name>         an hour at the foot of the card where the member played
                                    stands, one the area is known at: the time passes to it for
                                    nothing (tree in, hours over the picture, tree out). `wait`
                                    outlasts it; `inspect map` reads `map hours area= known= now=`
                                    and `map hours from <A> to <B> [stopped (meant <C>)] in <area>`.
                                    `point hour <name>` reads its label
          click routine <kind|name> a routine's icon, black on yellow at the right of the last row
                                    of its area's card (gather, buy, sell, work, craft: the first
                                    of that kind; or a word of its name). Plays it: the tree goes
                                    back in, the protagonist walks by known ways to where its hour
                                    was waited for, the hours pass, the walk goes on, and its menu
                                    opens over the map. `wait mode <Mode>` for the menu; closing
                                    it hands the narration back there. `inspect map` reads `map
                                    routine kind= area= time= wait= state=` and the last played;
                                    `point routine <kind|name>` reads its label
          clock <days>              DEBUG: push the world clock forward, then heal any wound
                                    whose time has come (the clock otherwise only moves on
                                    travel and work, and wounds take 100-1000 days to close)
          click skill <name>        use a fighting skill by name (see `regions` in a fight)
          click fighter <name>      click a fighter's map cell — the target step for an attack
          click end-turn            end the active fighter's turn (the END TURN button)
          click memory <button>     a Memory-tab detail button: consolidate, reject,
                                    always-reject, archive (`select mm <id>` first)
          click engage              the travel encounter prompt's ENGAGE button
          click companion-death     the companion-death notice's CONTINUE — modal over every mode
          click menu <label>        press a main-menu button (New, Continue, …)
          click menu-button         press the ☰ in the top-right corner: the main menu, in every
                                    phase Escape pauses (`inspect buttons` says whether it is up)
          click moon <name|n>       pick a world off the world-selection sky, by moon name or
                                    ordinal. Turns the sky towards it first, as the arrows would
          click sky                 press an empty patch of the world-selection sky, which releases
                                    the chosen moon without leaving the screen
          point moon <name|n>       hover a moon without choosing it. Hovering and choosing are
                                    separate states with separate looks; `click moon` drives both
          point card <area>         hover an area's card on the map shown (the narration's, the
                                    Chorography tab's), panned into view; `inspect pointer-label` reads
                                    the label it puts above the pointer, and on what ground
          point observe|think|will|speak|act|member <what>   hover a symbol of the narration's map, named
                                    as `click` names it, without pressing it: its label
                                    (`inspect pointer-label`), its line lit, a node's text read
          point knot <name>         hover the knot on the card's frame where an observed element
                                    stood: its whole branch is lit (`inspect map` → `map lit spots=`)
          point dialogue <who|last> hover a conversation kept on the trees (the « under the act
                                    that opened it), by whom it was with or `last`: the replies
                                    chosen, how it ended and its chips are then on screen
          point exit                hover the way out of the place
          point legend              hover the legend at the map's foot: over it the pointer is over
                                    nothing of the map it covers
          point scene               hover the eye before the played member's area name: the
                                    scene's text is read at the bottom (`inspect scene` reading=yes)
          point mind <n>            hover a mind that may answer in a conversation (or its reply)
          point organ <part-id>     hover an organ part on the Anatomy tab's body art (right_arm,
                                    left_hand…), so the panel shows that part's stats
          point humor <queue> <entry|end|n>  hover a place of a humor queue on the Humors tab
                                    (paunch, hepar, spleen, pulmones; n as the panel counts, 1-49)
          click world <confirm|cancel>  the world-selection screen's two buttons
          click arrow <direction>   press an on-screen camera arrow (left|right|up|down), the
                                    mouse's copy of the arrow keys
          click button              press a conversation's footer button (END / CONTINUE)
          click continue            press the CONTINUE of the box on screen: the dice's, the
                                    preview's, or an act's result box
          click cell <x> <y>        raw terminal cell click (escape hatch)
          travel <vertex|name>      plan a route to a world vertex (bypasses 3D picking)
          travel-go                 commit the planned route and set out (the TRAVEL button)
          travel neighbour          plan a route to any bordering vertex (leaving, unnamed)
          travel back               plan a route to the last location entered that is not this one
          travel new                plan a route to a bordering vertex with no mental map
          trade leave               close the trade menu without settling anything
          gather days <n>|start|continue|leave
                                    drive the gathering stay a Gather routine opens; assert
                                    with `inspect gather`
          manage [tab]              open/close the protagonist screen; with a tab name
                                    (Anatomy, Inventory, Memory, Humors, …) open it there.
                                    `manage Chorography <kind>` shows the newest map holding a
                                    routine of that kind, with that routine read out;
                                    `manage Chorography lock newest|oldest` toggles a map's lock;
                                    `manage Chorography next|prev` steps through the routines
                                    of the map shown. `manage Bellic <skill>` expands a skill;
                                    `manage member <name|slot>` picks a party member (0 = you).
                                    `manage Journal pageup|pagedown|newest|<n>` scrolls the journal.
                                    `key <letter>` opens a tab by its initial
          select [item name]        show a carried item's info panel; bare `select` lists them
          select mm <id>            show a held modus mentis's detail box on the Memory tab
          key <escape|…>            send a key
          scroll up|down [n]        scroll a conversation's history buffer
        Control
          strategy <succeed|fail-dice|auto>
                                    pin action outcomes (needs --debug)
          goal <verb-id|none>       pin the act a thought comes to to one verb (e.g. `goal tame`),
                                    set before the `click think` it should apply to
          means <mm-id|none>        pin the means that stands beside a thought — the action modus
                                    mentis asked to carry the act out — the way `goal` pins the act
          fight-end <victory|death|runaway>
                                    force-resolve a fight to test its transition
          fight-deplete [enemies|companions|<fighter>]
                                    bleed a fighter's humors dry — the OTHER way to die in a fight,
                                    which ends it without touching hit points (default: enemies)
          fight-wound [enemies|companions|<fighter>]
                                    wound one fighter to death, which `fight-end` cannot do — the
                                    only way a script can kill a COMPANION (default: enemies)
          wound [protagonist|companions|<name>] [n]
                                    wound a party member OUTSIDE a fight, as a failed act's penalty
                                    does. No count means enough to kill (default: protagonist)
          starve [protagonist|companions|<name>]
                                    sour every humor queue to critical — the other lethal state a
                                    visit can arrive at (default: protagonist)
          hostile <archetype-id|name> <area>
                                    put a person of this scene in an area, counting the party an
                                    enemy — somebody standing on the way out of the location, which
                                    a RUNAWAY must roll to get past. Moving away from an enemy is
                                    refused, so no walk a script can make stages that otherwise
          cripple <mm-id> [protagonist|companions|<name>]
                                    High-wound every organ/region a modus mentis draws on, until it
                                    is BROKEN — effective level 0 or below, so it rolls nothing and
                                    every phase refuses it. `wound` draws from the catalogue at
                                    random, so this is the only way a script can break one NAMED
                                    modus mentis (default: protagonist)
          wait [frames]             block until the game settles (no LLM/travel/dice in flight)
          advance [presses] [secs]  settle, then press the preview box's CONTINUE until it is gone
                                    (default up to 8 presses), answering a wait's hour on the
                                    way. It stops at an act's result box, which is read
                                    (`expect SUCCESS`, its chips) and closed with `click continue`
          wait mode <GameMode>      block until the game reaches a mode (e.g. LocationInteraction);
                                    a timeout is reported as FAIL
          when <GameMode> <command> run the command only in that mode (scripts on a real model)
          journal dump <file.json>  write the run's journal as JSON — material for tools/journal/
          wait for <secs>           settle, then hold that long — a player reading, which is the quiet
                                    the background chronicler waits for
          wait hold <secs>          hold that long WITHOUT settling: read the box while a voice
                                    paces its text (no other wait returns before the voice ends)
          expect <text>             assert text is on screen; failure sets a non-zero exit code
          expect-not <text>         assert text is absent
          expect-legend <text>      the same, with the narration legend's cells read too: `expect` and
                                    `expect-not` leave them out, or every glyph would be found in the key
          expect-not-legend <text>  its negative
          quit                      close the game (exit 1 if any expect failed)
        """);

    private void CmdState()
    {
        var sb = new StringBuilder();
        sb.Append($"mode={_game.CurrentMode} idle={_game.CliIsIdle()}");

        // Carrying load, and whether it is currently grounding the party. Weight never blocks a
        // pickup, so this is the only place the constraint is observable before travel is refused.
        if (_game.CliCarryLoad is { } load)
        {
            sb.Append($" carry[{load.Current}/{load.Max}");
            if (load.Blocker != null) sb.Append($" BLOCKED=\"{load.Blocker}\"");
            sb.Append(']');
        }

        if (_game.CliNarration is { } n)
        {
            var s = n.CliSnapshot();
            sb.Append($" narration[loading={s.Busy} dice={(s.DiceActive ? (s.DiceRolling ? "rolling" : "settled") : "none")}");
            sb.Append($" result={(s.Result ? "shown" : "none")} noetic={s.Noetic}/{s.MaxNoetic}");
            // What the played member has observed this visit, and what stands unobserved where they are.
            sb.Append($" observed={s.Observed} unobserved={s.Unobserved}");
            // The preview box hides the action list while it is up, which is the commonest reason
            // a script finds nothing clickable. Say so here rather than leaving it to be guessed.
            var pv = n.CliPreview();
            sb.Append($" preview={(pv.Active ? (pv.Complete ? "ready" : "generating") : "none")}");
            sb.Append($" time={n.CliTimeBoxState()} walk={(n.CliWalking ? "walking" : "none")}");
            if (n.CliExitLabel is { } exit) sb.Append($" exit={exit}");
            if (s.Error != null) sb.Append($" error=\"{s.Error}\"");
            if (s.Busy)          sb.Append($" msg=\"{s.Loading}\"");
            sb.Append(']');
        }

        if (_game.CliDialogue is { } d)
        {
            if (d.Controller is { } dc)
            {
                var s = dc.CliSnapshot();
                sb.Append($" dialogue[npc={d.TargetNpc.DisplayName} loading={s.Loading}");
                sb.Append($" dice={(s.DiceActive ? (s.DiceRolling ? "rolling" : "settled") : "none")}");
                sb.Append($" ended={s.Ended} options={s.OptionCount}]");
            }
            else sb.Append(" dialogue[starting…]");
        }

        if (_game.CliFight is { } f)
            sb.Append($" fight[enemy={f.TargetNpc.DisplayName} over={f.IsOver} result={f.Result}]");
        // Modal over every mode, so a script that does not expect it reads as simply hung.
        if (_game.CliCompanionDeathShown)
            sb.Append(" companion-death=shown");

        CliMode.Emit(sb.ToString());
    }

    private void CmdSnap(string[] args)
    {
        if (args.Length < 1) { CliMode.Emit("error: snap <file.png>"); return; }
        string path = System.IO.Path.GetFullPath(string.Join(' ', args));
        var snap = FrameSnapshot.Arm(_game.CliCore, path);
        if (snap == null) { CliMode.Emit("error: snap: the frame is already being captured (--record?)"); return; }

        _draining = false;
        RestartWait("snap");
        _waitCondition = () => snap.Done;
    }

    private void CmdGlow(string[] args)
    {
        var post = _game.CliCore.PostProcess;
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        if (args.Length >= 2 && args[0].Equals("flicker", StringComparison.OrdinalIgnoreCase)
            && float.TryParse(args[1], System.Globalization.NumberStyles.Float, inv, out float fl))
        {
            post.GlowFlicker = Math.Max(0f, fl);
        }
        else if (args.Length >= 2 && args[0].Equals("protect", StringComparison.OrdinalIgnoreCase)
            && float.TryParse(args[1], System.Globalization.NumberStyles.Float, inv, out float pr))
        {
            post.GlowProtect = Math.Clamp(pr, 0f, 1f);
            // glow protect <amount> [<low> <high> <lod>] — the knee, for tuning
            if (args.Length >= 5
                && float.TryParse(args[2], System.Globalization.NumberStyles.Float, inv, out float lo)
                && float.TryParse(args[3], System.Globalization.NumberStyles.Float, inv, out float hi)
                && float.TryParse(args[4], System.Globalization.NumberStyles.Float, inv, out float lod))
            {
                Config.PostProcess.GlowProtectLow = lo;
                Config.PostProcess.GlowProtectHigh = hi;
                Config.PostProcess.GlowProtectLod = lod;
            }
        }
        else if (args.Length >= 2 && args[0].Equals("outline", StringComparison.OrdinalIgnoreCase)
            && float.TryParse(args[1], System.Globalization.NumberStyles.Float, inv, out float ol))
        {
            // glow outline <amount> [<width px>]
            post.GlowOutline = Math.Clamp(ol, 0f, 1f);
            if (args.Length >= 3 && float.TryParse(args[2], System.Globalization.NumberStyles.Float, inv, out float ow))
                Config.PostProcess.GlowOutlineWidth = Math.Max(1f, ow);
        }
        else if (args.Length >= 2 && args[0].Equals("detail", StringComparison.OrdinalIgnoreCase)
            && float.TryParse(args[1], System.Globalization.NumberStyles.Float, inv, out float dt))
        {
            post.GlowDetail = Math.Clamp(dt, 0f, 1f);
        }
        else if (args.Length >= 2 && args[0].Equals("clock", StringComparison.OrdinalIgnoreCase))
        {
            if (args[1].Equals("live", StringComparison.OrdinalIgnoreCase)) post.GlowClockOverride = null;
            else if (float.TryParse(args[1], System.Globalization.NumberStyles.Float, inv, out float t)) post.GlowClockOverride = t;
            else { CliMode.Emit("error: glow clock <seconds|live>"); return; }
        }
        else if (args.Length >= 1)
        {
            string a = args[0].ToLowerInvariant();
            if (a == "on") post.GlowEnabled = true;
            else if (a == "off") post.GlowEnabled = false;
            else if (float.TryParse(a, System.Globalization.NumberStyles.Float,
                         System.Globalization.CultureInfo.InvariantCulture, out float k))
            { post.GlowEnabled = k > 0f; post.GlowStrength = Math.Max(0f, k); }
            else { CliMode.Emit("error: glow [on|off|<strength>]"); return; }
        }
        CliMode.Emit($"glow={(post.GlowEnabled ? "on" : "off")} strength={post.GlowStrength.ToString("0.00", inv)} " +
                     $"flicker={post.GlowFlicker.ToString("0.00", inv)} clock={(post.GlowClockOverride is float c ? c.ToString("0.000", inv) : "live")}");
    }

    private void CmdDither(string[] args)
    {
        var post = _game.CliCore.PostProcess;
        if (args.Length >= 1)
        {
            string a = args[0].ToLowerInvariant();
            if (a == "on") post.Enabled = true;
            else if (a == "off") post.Enabled = false;
            else { CliMode.Emit("error: dither [on|off]"); return; }
        }
        CliMode.Emit($"dither={(post.Enabled ? "on" : "off")}");
    }

    private void CmdDump(string[] args)
    {
        var term = _game.CliTerminal;
        if (term == null) { CliMode.Emit("error: no terminal"); return; }

        bool color = args.Contains("--color");
        var view = term.View;
        var sb = new StringBuilder();

        for (int y = 0; y < view.Height; y++)
        {
            var row = new StringBuilder();
            bool anyDim = false, anyBright = false;
            for (int x = 0; x < view.Width; x++)
            {
                var cell = view[x, y];
                row.Append(cell.Character == '\0' ? ' ' : Cathedral.Terminal.MiddleDots.Printable(cell.Character));
                if (cell.Character != ' ' && cell.Character != '\0')
                {
                    // Greyed history renders at a low, near-neutral luminance.
                    float lum = (cell.TextColor.X + cell.TextColor.Y + cell.TextColor.Z) / 3f;
                    if (lum < 0.40f) anyDim = true; else anyBright = true;
                }
            }
            string text = row.ToString().TrimEnd();
            if (color && text.Length > 0)
            {
                string tag = anyDim && !anyBright ? "dim " : anyDim ? "mix " : "lit ";
                sb.Append(tag);
            }
            sb.AppendLine(text);
        }

        CliMode.EmitBlock(sb.ToString().TrimEnd());
    }

    /// <summary>
    /// <c>clock &lt;days&gt;</c> — push the world clock forward and run the wound-healing sweep.
    ///
    /// <para>
    /// Debug-only, and the only practical way to test healing from a script: the clock advances
    /// solely on travel arrival and work stints, while a wound needs 100–1000 days to close. Unlike
    /// the <c>--advance-days</c> flag, which fires once before anything has happened, this can be
    /// called at the point in a script where the protagonist is actually wounded.
    /// </para>
    /// </summary>
    private void CmdClock(string[] a)
    {
        if (a.Length == 0 || !double.TryParse(a[0], System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out double days) || days <= 0)
        {
            CliMode.Emit("error: clock <days>  (positive number)");
            return;
        }

        Narrative.GameClock.Advance(days);
        int closed = _game.CliHealPartyWounds();
        CliMode.Emit($"ok: clock at {Narrative.GameClock.Days:F1} d; {closed} wound(s) closed");
    }

    private void CmdRegions()
    {
        bool any = false;

        if (_game.CliSpeciesButtons() is { } species)
        {
            foreach (var (label, _, _, _) in species)
                CliMode.Emit(label is "Confirm" or "Cancel" ? $"  click species {label.ToLowerInvariant()}" : $"  click species \"{label}\"");
            return;
        }

        if (_game.CliWorldSelectionButtons() is { } world)
        {
            var (count, selected, _) = _game.CliMoonState();
            CliMode.Emit(selected >= 0
                ? $"  moon {selected} selected: {Cathedral.Glyph.SkyMoons.Name(selected)} "
                  + $"(seed {Cathedral.Glyph.SkyMoons.WorldSeed(selected)}, "
                  + $"{Cathedral.Glyph.Microworld.WorldVariants.ForSeed(Cathedral.Glyph.SkyMoons.WorldSeed(selected)).Id})"
                : "  no moon selected yet");
            CliMode.Emit($"  click moon <name|ordinal>  ({count} moons, ordinals 0..{count - 1})");
            CliMode.Emit("  point moon <name|ordinal>  (hover it without choosing it)");
            CliMode.Emit("  click sky  (press empty sky — releases the chosen moon)");
            foreach (var (label, enabled, _, _) in world)
                CliMode.Emit($"  click world \"{label}\"{(enabled ? "" : "  (disabled)")}");
            CliMode.Emit("  click arrow left|right|up|down  (turn the sky)");
            return;
        }

        if (_game.CliMenuButtons() is { } menu)
        {
            foreach (var (label, enabled, _, _) in menu)
                CliMode.Emit($"  click menu \"{label}\"{(enabled ? "" : "  (disabled)")}");
            return;
        }

        if (_game.CliCreationContinue() != null)
        {
            CliMode.Emit("  click continue  (accept the generated protagonist and start the game)");
            CliMode.Emit("  click creation next  (this step's CONTINUE only)");
            if (_game.CliCreationStep() == Cathedral.Game.Creation.CreationStep.Portrait)
                CliMode.Emit("  click creation name | click creation portrait | click creation back");
            else
                CliMode.Emit("  click creation random | click creation back");
            return;
        }

        if (_game.CliNarration is { } n)
        {
            var pv = n.CliPreview();
            var time = n.CliTimeBoxState();
            if (time == "choosing")
            {
                CliMode.Emit("time box: wait until…");
                foreach (var (p, _, _, _) in n.CliTimeBoxChoices())
                    CliMode.Emit($"  click period {p}");
                any = true;
            }
            else if (time == "settled")
            {
                CliMode.Emit("time box: the hours have passed");
                CliMode.Emit("  click continue  (time)");
                any = true;
            }
            else if (time == "passing")
            {
                CliMode.Emit("time box: (the hours passing…)");
            }
            else if (n.CliWalking)
            {
                CliMode.Emit("walk: (somebody walking…)");
            }
            else if (pv.Active)
            {
                CliMode.Emit($"preview [{pv.Title}]: {pv.Text}");
                if (pv.Complete) { CliMode.Emit("  click continue  (preview)"); any = true; }
                else CliMode.Emit("  (generating…)");
            }
            else if (n.CliDiceContinue().Present)
            {
                CliMode.Emit("  click continue  [ Continue ]  (dice)");
                any = true;
            }
            else if (n.CliResult() is { } result)
            {
                CliMode.Emit($"result: {result.Title}");
                foreach (var chip in result.Chips) CliMode.Emit($"  chip {chip}");
                CliMode.Emit("  click continue  (result)");
                any = true;
            }
            else
            {
                // The map's symbols, each by what it stands for: the handle after `click`.
                foreach (var line in n.CliSymbols())
                {
                    CliMode.Emit($"  {line}");
                    any = true;
                }
            }
        }

        if (_game.CliDialogue?.Controller is { } dc)
        {
            var dpv = dc.CliPreview();
            if (dpv.Active)
            {
                CliMode.Emit($"preview [{dpv.Title}]: {dpv.Text}");
                if (dpv.Complete) { CliMode.Emit("  click continue  (preview)"); any = true; }
                else CliMode.Emit("  (generating…)");
            }
            foreach (var (i, skill, text) in dc.CliOptions())
            {
                CliMode.Emit(text == null ? $"  click mind {i}  [{skill}]" : $"  click option {i}  [{skill}] \"{text}\"");
                any = true;
            }
            var s = dc.CliSnapshot();
            if (s.DiceActive && !s.DiceRolling) { CliMode.Emit("  click continue  (dice)"); any = true; }
            CliMode.Emit("  click button  (END / INTERRUPT)");
            any = true;
        }

        if (_game.CurrentMode == GameMode.Fighting && _game.CliFight is { } fight)
        {
            CliMode.Emit(fight.CliState());
            foreach (var (name, key, usable) in fight.CliSkills())
                CliMode.Emit($"  click skill \"{name}\"{(usable ? "" : "  (unavailable)")}   [{key}]");
            foreach (var (name, fx, fy, alive, isEnemy) in fight.CliFighters())
                CliMode.Emit($"  click fighter \"{name}\"  ({fx},{fy}) {(isEnemy ? "enemy" : "party")}{(alive ? "" : " DEAD")}");
            CliMode.Emit("  click end-turn");
            any = true;
        }

        if (_game.CliCompanionDeathShown)
        {
            CliMode.Emit("  click companion-death  (CONTINUE — modal over every mode, nothing else answers)");
            any = true;
        }

        if (_game.CurrentMode == GameMode.EncounterPrompt)
        {
            CliMode.Emit("  click engage  (ENGAGE — the prompt's only button)");
            any = true;
        }

        if (_game.CurrentMode == GameMode.WorldView)
        {
            CliMode.Emit("  travel <vertex|name>  — see `destinations`");
            any = true;
        }

        if (!any) CliMode.Emit("no interactable regions (try `wait`, then `regions` again)");
    }

    private void CmdWorld()
    {
        int v = _game.CliAvatarVertex;
        var (location, biome) = _game.CliWorld.GetCurrentLocationInfo();
        var regions = _game.CliWorld.Regions;
        CliMode.Emit($"avatar_vertex={v} biome=\"{biome.Name}\" location=\"{location?.Name ?? "-"}\" " +
                     $"region={regions?.RegionAt(v) ?? -1} landmass={regions?.LandmassAt(v) ?? -1} " +
                     $"variant={_game.CliWorld.Variant.Id} " +
                     $"mode={_game.CurrentMode}");
    }

    /// <summary>
    /// Prints the kind of world this is, and the numbers behind it. The whole table is listed after
    /// it, marked, so a script can see what it did NOT get as well as what it did.
    /// </summary>
    private void CmdWorldVariant()
    {
        var live = _game.CliWorld.Variant;
        var bySeed = Cathedral.Glyph.Microworld.WorldVariants.ForSeed(GameRng.MasterSeed);

        CliMode.Emit($"variant={live.Id} name=\"{live.Name}\" seed-names={bySeed.Id} " +
                     $"forced={(live == bySeed ? "no" : "yes")}");
        CliMode.Emit($"  {live.Blurb}");
        foreach (var v in Cathedral.Glyph.Microworld.WorldVariants.All)
            CliMode.Emit($"  {(v == live ? "*" : " ")} {v.Id,-18} {v.Name}");
    }

    /// <summary>
    /// Prints the world's division into regions — the thing the developer R key colours in. Bare, it
    /// lists every region; with a vertex argument, only the region covering that vertex.
    /// </summary>
    private void CmdWorldRegions(string[] a)
    {
        var map = _game.CliWorld.Regions;
        if (map == null) { CliMode.Emit("error: no world generated"); return; }

        if (a.Length > 0)
        {
            if (!int.TryParse(a[0], out int vertex)) { CliMode.Emit("error: world-regions [vertex]"); return; }
            int id = map.RegionAt(vertex);
            if (id < 0) { CliMode.Emit($"vertex {vertex}: water (no region)"); return; }
            EmitRegion(map.Regions[id], vertex);
            return;
        }

        CliMode.Emit($"regions={map.Regions.Count} landmasses={map.LandmassCount} " +
                     $"overlay={(_game.CliWorld.RegionOverlayEnabled ? "on" : "off")}");
        foreach (var r in map.Regions) EmitRegion(r, null);
    }

    private void EmitRegion(Cathedral.Glyph.Microworld.WorldRegion r, int? queriedVertex)
    {
        var (biome, location, _) = _game.CliWorld.GetDetailedBiomeInfoAt(r.SeedVertex);
        string swatch = _game.CliWorld.Regions!.Palette[r.PaletteIndex].Name;
        string where = queriedVertex is int v ? $"vertex {v}: " : "  ";
        CliMode.Emit($"{where}region {r.Id}  landmass {r.LandmassId}  {r.CellCount} cells  " +
                     $"seed {r.SeedVertex} (\"{location?.Name ?? biome.Name}\")  " +
                     $"swatch \"{swatch}\"  borders [{string.Join(", ", r.Neighbours.OrderBy(x => x))}]");
    }

    /// <summary>
    /// Lists where the avatar can travel. Bare, it lists the immediate graph neighbours.
    ///
    /// <para><c>destinations all [filter]</c> lists everything inside the stat-derived travel radius
    /// instead, optionally filtered by biome or location name — <c>destinations all village</c>. The
    /// neighbour list is only ever half a dozen vertices of whatever the spawn point happens to
    /// border, so testing a biome-specific feature otherwise means hunting for a lucky seed.</para>
    /// </summary>
    private void CmdDestinations(string[] a)
    {
        bool all      = a.Length > 0 && a[0].Equals("all", StringComparison.OrdinalIgnoreCase);
        string filter = all ? string.Join(' ', a.Skip(1)) : string.Join(' ', a);

        IEnumerable<int> candidates;
        if (all)
        {
            candidates = _game.CliWorld.EnumerateReachableVertices();
        }
        else
        {
            var graph = _game.CliWorld.GetTravelGraph();
            if (graph == null) { CliMode.Emit("error: no travel graph"); return; }
            candidates = graph.GetConnectedNodes(_game.CliAvatarVertex);
        }

        int shown = 0;
        foreach (int v in candidates)
        {
            var (biome, location, _) = _game.CliWorld.GetDetailedBiomeInfoAt(v);
            string name = location?.Name ?? biome.Name;
            if (filter.Length > 0 && !name.Contains(filter, StringComparison.OrdinalIgnoreCase)) continue;

            bool ok = _game.CliWorld.IsVertexTraversable(v) && !_game.CliWorld.IsOutOfTravelRange(v);
            CliMode.Emit($"  travel {v}  \"{name}\"  {(ok ? "reachable" : "blocked")}");

            // Bounded so `destinations all` on a big world cannot bury the rest of a script's output.
            if (++shown >= 40) { CliMode.Emit("  … (truncated at 40; narrow with a filter)"); break; }
        }

        if (shown == 0)
            CliMode.Emit(filter.Length > 0
                ? $"no {(all ? "in-range" : "connected")} vertex matching \"{filter}\""
                : "no connected vertices");
    }

    // ── Commands: action ──────────────────────────────────────────────────────

    private void CmdClick(string[] a)
    {
        if (a.Length == 0) { CliMode.Emit("error: click <observe|think|will|speak|act|member|scene|exit|area|option|skill|fighter|end-turn|engage|menu|menu-button|button|continue|cell> …"); return; }

        switch (a[0].ToLowerInvariant())
        {
            case "observe" or "think" or "will" or "speak" or "means" or "act" or "tool" or "member" or "root":
            {
                // A symbol of the location map, by what it stands for:
                //   click root <area>                     fold the whole tree under an area's card away, or unfold it
                //   click observe person [in <area>]     the first anonymous symbol of a kind
                //   click observe <name> [in <area>]     an element remembered, or disclosed by a container
                //   click think <name> | click speak <name> [to <member>]   an element already observed
                //   click will <name> [with <mm-id>]      what a will wants of an element already observed
                //   click act <n|word>                    carry out an act waiting on a tree, by index or by its words
                //   click means [<mm-id|n>]              ask a means beside a thought to carry the act out
                //   click tool [<item|n>]                 reach for an implement beside a waiting act
                //   … with <mm-id>                        after observe / think / speak: the mind that does it
                //   click member <name>                   play another member of the party
                if (FindSymbol(a) is not { } found) return;
                Report(found.Narration.CliClickSymbol(found.Symbol, found.Mind),
                       $"clicked {found.What} \"{found.Name}\"" + (found.Mind != null ? $" with {found.Mind}" : ""));
                break;
            }
            case "hour":
            {
                // An hour at the foot of the card where the member played stands: the time passes
                // to it for nothing — the tree goes back in, the hours pass, it grows again.
                if (a.Length < 2) { CliMode.Emit("error: click hour <dawn|morning|noon|afternoon|evening|night>"); return; }
                var n = _game.CliNarration;
                if (n == null) { CliMode.Emit("error: not in narration"); return; }
                Report(n.CliClickHour(a[1]), $"passing the time to {a[1]}");
                break;
            }
            case "routine":
            {
                // A routine's icon on the card of its area: the tree goes back in, the protagonist
                // walks there by known ways — by way of where its hour was waited for — and its
                // menu opens over the map. `wait` outlasts it; `wait mode <Mode>` for the menu.
                if (a.Length < 2) { CliMode.Emit("error: click routine <gather|buy|sell|work|craft|a word of its name>"); return; }
                var n = _game.CliNarration;
                if (n == null) { CliMode.Emit("error: not in narration"); return; }
                Report(n.CliClickRoutine(string.Join(' ', a.Skip(1))), $"playing the routine {string.Join(' ', a.Skip(1))}");
                break;
            }
            case "scene":
            {
                // The eye before the name of where the member played stands: the scene told there,
                // opened again with its picture. `click continue` closes it.
                var n = _game.CliNarration;
                if (n == null) { CliMode.Emit("error: not in narration"); return; }
                Report(n.CliClickScene(), "opened the scene again");
                break;
            }
            case "exit":
            {
                // The way out of the place: LEAVE, or RUNAWAY while somebody confronts the member played.
                var n = _game.CliNarration;
                if (n == null) { CliMode.Emit("error: not in narration"); return; }
                string? label = n.CliExitLabel;
                Report(n.CliClickExit(), $"clicked the way out ({label})");
                break;
            }
            case "mind":
            {
                if (a.Length < 2 || !int.TryParse(a[1], out int who)) { CliMode.Emit("error: click mind <n>"); return; }
                var dc = _game.CliDialogue?.Controller;
                if (dc == null) { CliMode.Emit("error: not in a conversation"); return; }
                Report(dc.CliAskMind(who), $"asked mind {who} to speak");
                break;
            }
            case "option":
            {
                if (a.Length < 2 || !int.TryParse(a[1], out int idx)) { CliMode.Emit("error: click option <n>"); return; }
                var dc = _game.CliDialogue?.Controller;
                if (dc == null) { CliMode.Emit("error: not in a conversation"); return; }
                Report(dc.CliSelectOption(idx), $"picked option {idx}");
                break;
            }
            case "skill":
            {
                if (a.Length < 2) { CliMode.Emit("error: click skill <name>"); return; }
                var f = _game.CurrentMode == GameMode.Fighting ? _game.CliFight : null;
                if (f == null) { CliMode.Emit("error: not in a fight"); return; }
                string name = string.Join(' ', a[1..]).Trim('"');
                Report(f.CliClickSkill(name), $"used skill \"{name}\"");
                break;
            }
            case "menu-button":
            {
                // The ☰: the player's way to the menu without Escape. `pause` is Escape's.
                Report(_game.CliPressMenuButton(), "pressed the menu button");
                return;
            }
            case "end-run":
            {
                // The death screen's only button. Without a handle here a script can reach a death
                // but never leave it, so it cannot assert what the menu looks like afterwards.
                Report(_game.CliDeathEndRun() ? null : "not on the death screen", "ended the run");
                return;
            }

            case "end-turn":
            {
                var f = _game.CurrentMode == GameMode.Fighting ? _game.CliFight : null;
                if (f == null) { CliMode.Emit("error: not in a fight"); return; }
                Report(f.CliEndTurn(), "ended the turn");
                break;
            }
            case "companion-death":
            {
                // The notice's only button, and it is modal over every mode — a script that cannot
                // press it cannot get past a companion dying.
                Report(_game.CliDismissCompanionDeath(), "dismissed the companion-death notice");
                break;
            }
            case "engage":
            {
                // The encounter prompt's only button. Without it a staged travel encounter is a
                // dead end for a script: the prompt goes up and the fight behind it is unreachable.
                Report(_game.CliEngageEncounter(), "engaged the encounter");
                break;
            }
            case "fighter":
            {
                if (a.Length < 2) { CliMode.Emit("error: click fighter <name>"); return; }
                var f = _game.CurrentMode == GameMode.Fighting ? _game.CliFight : null;
                if (f == null) { CliMode.Emit("error: not in a fight"); return; }
                string name = string.Join(' ', a[1..]).Trim('"');
                Report(f.CliClickFighter(name), $"clicked fighter \"{name}\"");
                break;
            }
            case "memory":
            {
                // `click memory <button>`: a button of the Memory tab's detail box, pressed through
                // the player's click path. Select the slot first with `select mm <id>`.
                if (a.Length < 2) { CliMode.Emit("error: click memory <consolidate|reject|always-reject|archive>"); return; }
                var cell = _game.CliMemoryButtonCell(a[1]);
                if (cell is not { } c) { CliMode.Emit($"error: no memory button '{a[1]}' on screen (`manage Memory`, then `select mm <id>`)"); return; }
                if (!c.Enabled) { CliMode.Emit($"error: memory button '{a[1]}' is disabled"); return; }
                _game.CliClickCell(c.X, c.Y);
                CliMode.Emit($"ok: pressed memory button {a[1]}");
                break;
            }
            case "button":
            {
                var dc = _game.CliDialogue?.Controller;
                if (dc != null) { dc.CliPressExitButton(); CliMode.Emit("ok: pressed dialogue footer button"); return; }
                CliMode.Emit("error: no footer button here (the narration's way out is `click exit`)");
                break;
            }
            case "continue":
            {
                // Protagonist creation blocks startup until its Continue is pressed.
                // It presses through every step that is left (the anatomy, then the face and the
                // name), as a script that accepts the generated protagonist always has; `click
                // creation next` presses one step.
                if (_game.CliCreationContinue() is { } cc)
                {
                    for (int step = 0; step < 4 && _game.CliCreationContinue() is { } c; step++)
                    {
                        _game.CliHoverCell(c.X, c.Y);
                        _game.CliClickCell(c.X, c.Y);
                    }
                    CliMode.Emit("ok: accepted protagonist");
                    return;
                }
                // A make's dice box at a crafting station: its Continue settles the roll.
                if (_game.CurrentMode == GameMode.Crafting && _game.CliCrafting is { } cm)
                {
                    if (cm.IsRolling) { CmdCraft(new[] { "settle" }); return; }
                    CliMode.Emit("error: no dice continue button on screen"); return;
                }
                // A fight's dice box has its own Continue, and it blocks the turn until pressed.
                if (_game.CurrentMode == GameMode.Fighting && _game.CliFight is { } cf)
                {
                    Report(cf.CliDiceContinue(), "confirmed dice");
                    return;
                }
                var dc = _game.CliDialogue?.Controller;
                if (dc != null)
                {
                    // Preview box CONTINUE takes precedence over the dice overlay (they never co-occur).
                    if (dc.CliPreview().Active) { Report(dc.CliPreviewContinue(), "preview continue"); return; }
                    Report(dc.CliDiceContinue(), "confirmed dice");
                    return;
                }
                var n = _game.CliNarration;
                if (n == null) { CliMode.Emit("error: not in narration"); return; }
                // The time box is modal over everything else in the narration.
                var timeContinue = n.CliTimeBoxContinue();
                if (timeContinue.Present)
                {
                    _game.CliClickCell(timeContinue.X, timeContinue.Y);
                    CliMode.Emit("ok: time box continue");
                    return;
                }
                var preview = n.CliPreviewContinue();
                if (preview.Present)
                {
                    _game.CliClickCell(preview.X, preview.Y);
                    CliMode.Emit("ok: preview continue");
                    return;
                }
                var dice = n.CliDiceContinue();
                if (dice.Present)
                {
                    _game.CliClickCell(dice.X, dice.Y);
                    CliMode.Emit("ok: confirmed dice");
                    return;
                }
                if (n.CliResult() is { Width: > 0 } result)
                {
                    _game.CliClickCell(result.X, result.Y);
                    CliMode.Emit("ok: result continue");
                    return;
                }
                var scene = n.CliSceneOpenContinue();
                if (scene.Present)
                {
                    _game.CliClickCell(scene.X, scene.Y);
                    CliMode.Emit("ok: scene continue");
                    return;
                }
                CliMode.Emit("error: no continue button on screen");
                break;
            }
            case "area":
            {
                // A card on the location map: the member played walks there, by ways the party knows.
                if (a.Length < 2) { CliMode.Emit("error: click area <name>"); return; }
                var n = _game.CliNarration;
                if (n == null) { CliMode.Emit("error: not in narration"); return; }
                string name = string.Join(' ', a[1..]).Trim('"');
                Report(n.CliWalkTo(name), $"walking to {name}");
                break;
            }
            case "period":
            {
                // A button of the time box while it asks how long to wait.
                if (a.Length < 2) { CliMode.Emit("error: click period <dawn|morning|noon|afternoon|evening|night>"); return; }
                var n = _game.CliNarration;
                if (n == null || n.CliTimeBoxState() != "choosing") { CliMode.Emit("error: the time box is not asking"); return; }
                var match = n.CliTimeBoxChoices().FirstOrDefault(c => c.Period.ToString().Equals(a[1], StringComparison.OrdinalIgnoreCase));
                if (match.Width == 0)
                {
                    CliMode.Emit($"error: '{a[1]}' is not on offer (offered: {string.Join(", ", n.CliTimeBoxChoices().Select(c => c.Period))})");
                    return;
                }
                _game.CliHoverCell(match.X, match.Y);
                _game.CliClickCell(match.X, match.Y);
                CliMode.Emit($"ok: wait until {match.Period}");
                break;
            }
            case "moon":
            {
                if (a.Length < 2) { CliMode.Emit("error: click moon <name|ordinal>"); return; }

                int ordinal = ResolveMoon(string.Join(' ', a[1..]).Trim('\"'));
                if (ordinal < 0) return;

                Report(_game.CliSelectMoon(ordinal),
                    $"selected moon {ordinal} ({Cathedral.Glyph.SkyMoons.Name(ordinal)}, "
                    + $"seed {Cathedral.Glyph.SkyMoons.WorldSeed(ordinal)}, "
                    + $"{Cathedral.Glyph.Microworld.WorldVariants.ForSeed(Cathedral.Glyph.SkyMoons.WorldSeed(ordinal)).Id})");
                break;
            }
            case "sky":
            {
                Report(_game.CliClickEmptySky(), "pressed empty sky (choice released)");
                break;
            }
            case "creation":
            {
                // The creation screen step by step: `next` is one step's CONTINUE, `back` its BACK,
                // `random` the anatomy step's RANDOM, `name` and `portrait` the face-and-name step's
                // NEW NAME and NEW PORTRAIT.
                if (a.Length < 2) { CliMode.Emit("error: click creation <next|back|random|name|portrait>"); return; }
                var step = _game.CliCreationStep();
                if (step == null) { CliMode.Emit("error: not on the creation screen"); return; }
                var cell = a[1].ToLowerInvariant() == "next" ? _game.CliCreationContinue() : _game.CliCreationButton(a[1].ToLowerInvariant());
                if (cell is not { } at) { CliMode.Emit($"error: no \"{a[1]}\" on the {step.ToString()!.ToLowerInvariant()} step"); return; }
                _game.CliHoverCell(at.X, at.Y);
                _game.CliClickCell(at.X, at.Y);
                CliMode.Emit($"ok: pressed {a[1]} on the {step.ToString()!.ToLowerInvariant()} step");
                break;
            }
            case "species":
            {
                if (a.Length < 2) { CliMode.Emit("error: click species <name|n|confirm|cancel>"); return; }
                var buttons = _game.CliSpeciesButtons();
                if (buttons == null) { CliMode.Emit("error: the species box is not up"); return; }
                string want = string.Join(' ', a[1..]).Trim('\"');
                var rows = buttons.Skip(2).ToList();
                var match = int.TryParse(want, out int n) && n >= 0 && n < rows.Count ? rows[n]
                          : buttons.FirstOrDefault(b => b.Label.Equals(want, StringComparison.OrdinalIgnoreCase));
                if (match.Label == null) { CliMode.Emit($"error: no species or button \"{want}\" (offered: {string.Join(", ", buttons.Select(b => b.Label))})"); return; }
                _game.CliHoverCell(match.X, match.Y);
                _game.CliClickCell(match.X, match.Y);
                CliMode.Emit($"ok: pressed \"{match.Label}\"");
                break;
            }
            case "world":
            {
                if (a.Length < 2) { CliMode.Emit("error: click world <confirm|cancel>"); return; }
                var buttons = _game.CliWorldSelectionButtons();
                if (buttons == null) { CliMode.Emit("error: not on the world-selection screen"); return; }

                var match = buttons.FirstOrDefault(b => b.Label.Contains(a[1], StringComparison.OrdinalIgnoreCase));
                if (match.Label == null) { CliMode.Emit($"error: no world-selection button matching \"{a[1]}\""); return; }
                if (!match.Enabled)      { CliMode.Emit($"error: \"{match.Label}\" is disabled — no moon chosen yet"); return; }
                _game.CliHoverCell(match.X, match.Y);
                _game.CliClickCell(match.X, match.Y);
                CliMode.Emit($"ok: pressed \"{match.Label}\"");
                break;
            }
            case "arrow":
            {
                if (a.Length < 2) { CliMode.Emit("error: click arrow left|right|up|down"); return; }
                if (!Enum.TryParse<Cathedral.Game.CameraArrow>(a[1], ignoreCase: true, out var arrow)
                    || arrow == Cathedral.Game.CameraArrow.None)
                { CliMode.Emit($"error: unknown arrow '{a[1]}' (left|right|up|down)"); return; }

                var before = _game.CliCameraFacing();
                string? err = _game.CliPressCameraArrow(arrow);
                var after  = _game.CliCameraFacing();
                Report(err, $"pressed the {arrow} arrow (yaw {before.Yaw:F1}\u00b0 -> {after.Yaw:F1}\u00b0, "
                          + $"pitch {before.Pitch:F1}\u00b0 -> {after.Pitch:F1}\u00b0)");
                break;
            }
            case "menu":
            {
                if (a.Length < 2) { CliMode.Emit("error: click menu <label>"); return; }
                var menu = _game.CliMenuButtons();
                if (menu == null) { CliMode.Emit("error: not on the main menu"); return; }
                var match = menu.FirstOrDefault(b => b.Label.Contains(a[1], StringComparison.OrdinalIgnoreCase));
                if (match.Label == null) { CliMode.Emit($"error: no menu button matching \"{a[1]}\""); return; }
                if (!match.Enabled)      { CliMode.Emit($"error: menu button \"{match.Label}\" is disabled"); return; }
                _game.CliHoverCell(match.X, match.Y);
                _game.CliClickCell(match.X, match.Y);
                CliMode.Emit($"ok: pressed menu \"{match.Label}\"");
                break;
            }
            case "cell":
            {
                if (a.Length < 3 || !int.TryParse(a[1], out int x) || !int.TryParse(a[2], out int y))
                { CliMode.Emit("error: click cell <x> <y>"); return; }
                _game.CliHoverCell(x, y);
                _game.CliClickCell(x, y);
                CliMode.Emit($"ok: clicked cell {x},{y}");
                break;
            }
            case "humor":
            {
                // Select an organ's spendable humor on a settled roll — any dice box, in any mode; then
                // `click die <n>` spends it on that die. The same buttons a player clicks.
                var dice = _game.CliActiveDice;
                if (dice == null) { CliMode.Emit("error: no dice roll on screen"); CliMode.HasFailedAssertion = true; return; }
                string arg = a.Length > 1 ? a[1] : "";
                int q = Array.FindIndex(DiceRollComponent.CliQueueNames, n => n.Equals(arg, StringComparison.OrdinalIgnoreCase));
                if (q < 0 && !int.TryParse(arg, out q)) { CliMode.Emit("error: click humor paunch|hepar|spleen|pulmones"); return; }
                if (dice.CliHumorButton(q) is not { } hb)
                { CliMode.Emit("error: no humor buttons on this roll (still rolling, or the body can spend none)"); CliMode.HasFailedAssertion = true; return; }
                _game.CliHoverCell(hb.X, hb.Y);
                _game.CliClickCell(hb.X, hb.Y);
                CliMode.Emit($"ok: selected humor {DiceRollComponent.CliQueueNames[q]}");
                break;
            }
            case "die":
            {
                var dice = _game.CliActiveDice;
                if (dice == null || a.Length < 2 || !int.TryParse(a[1], out int di)) { CliMode.Emit("error: click die <n> (on a dice box)"); CliMode.HasFailedAssertion = true; return; }
                if (dice.CliDieCell(di) is not { } dc) { CliMode.Emit($"error: no die {di} on screen"); CliMode.HasFailedAssertion = true; return; }
                _game.CliHoverCell(dc.X, dc.Y);
                _game.CliClickCell(dc.X, dc.Y);
                CliMode.Emit($"ok: clicked die {di}");
                break;
            }
            default:
                CliMode.Emit($"error: unknown click target '{a[0]}'");
                break;
        }
    }

    /// <summary>
    /// <c>point moon &lt;name|ordinal&gt;</c> — put the cursor on a moon without pressing.
    ///
    /// <para>Hovering and choosing are separate states on the world-selection screen, drawn
    /// differently and held at the same time. <c>click moon</c> drives both at once, so this is the
    /// only way a script can show that a choice survives the cursor wandering off it.</para>
    /// </summary>
    /// <summary>
    /// The map symbol a command names — <c>observe person [in &lt;area&gt;]</c>, <c>think &lt;name&gt;</c>,
    /// <c>act &lt;n|word&gt;</c>, <c>member &lt;name&gt;</c> — or null having already reported why not.
    /// Shared by <c>click</c> and <c>point</c>, so what is hovered is what would be clicked.
    /// </summary>
    private (NarrativeController Narration, MapSymbol Symbol, string What, string Name, string? Mind)? FindSymbol(string[] a)
    {
        // A means and an implement may go unnamed: the first there is.
        if (a.Length < 2 && a[0].ToLowerInvariant() is not ("means" or "tool")) { CliMode.Emit($"error: {a[0]} <what>"); return null; }
        var n = _game.CliNarration;
        if (n == null) { CliMode.Emit("error: not in narration"); return null; }
        string what = a[0].ToLowerInvariant();
        string rest = string.Join(' ', a[1..]);
        // `… with <mm-id>`: the mind that looks, thinks or speaks, in place of the one on the symbol.
        string? mind = null;
        int with = rest.LastIndexOf(" with ", StringComparison.OrdinalIgnoreCase);
        if (what is "observe" or "think" or "will" or "speak" && with > 0)
        {
            mind = rest[(with + 6)..].Trim().Trim('"');
            rest = rest[..with];
        }
        string? area = null;
        int at = rest.LastIndexOf(" in ", StringComparison.OrdinalIgnoreCase);
        if (what == "observe" && at > 0)
        {
            area = rest[(at + 4)..].Trim().Trim('"');
            rest = rest[..at];
        }
        // `speak <element> to <member>`: which companion, when more than one is within hearing.
        string? listener = null;
        int to = rest.LastIndexOf(" to ", StringComparison.OrdinalIgnoreCase);
        if (what == "speak" && to > 0)
        {
            listener = rest[(to + 4)..].Trim().Trim('"');
            rest = rest[..to];
        }
        string name = rest.Trim().Trim('"');
        var (symbol, error) = n.CliFindSymbol(what, name, area, listenerName: listener, mindName: what == "will" ? mind : null);
        if (symbol == null) { CliMode.Emit($"error: {error}"); return null; }
        // An unnamed means or implement is reported as the one it came to.
        if (name.Length == 0)
            name = symbol switch
            {
                MeansSymbol m => m.Mind.ModusMentisId,
                ToolSymbol t  => t.Item.ItemId,
                _             => name,
            };
        return (n, symbol, what, name, mind);
    }

    private void CmdPoint(string[] a)
    {
        // A symbol of the narration's map, named as `click` names it: the pointer is put on it and
        // nothing is pressed, which is how its label, its text and its line are read.
        // `dialogue` is pointed at and never clicked: a conversation held is a record to read.
        if (a.Length >= 1 && a[0].ToLowerInvariant() is "observe" or "think" or "will" or "speak" or "means" or "act" or "tool" or "member" or "root" or "dialogue" or "knot" or "node")
        {
            if (FindSymbol(a) is not { } found) return;
            if (found.Narration.CliSymbolCell(found.Symbol) is not { } cell)
            { CliMode.Emit($"error: '{found.Name}' is not drawn on the map"); return; }
            _game.CliHoverCell(cell.X, cell.Y);
            CliMode.Emit($"ok: pointed at {found.What} \"{found.Name}\"");
            return;
        }
        if (a.Length >= 1 && a[0].Equals("exit", StringComparison.OrdinalIgnoreCase))
        {
            if (_game.CliNarration?.CliExitCell() is not { } cell) { CliMode.Emit("error: no way out on screen"); return; }
            _game.CliHoverCell(cell.X, cell.Y);
            CliMode.Emit("ok: pointed at the way out");
            return;
        }
        // A mind that may answer, or its reply, in a conversation: hovered, not pressed.
        if (a.Length >= 2 && a[0].Equals("mind", StringComparison.OrdinalIgnoreCase))
        {
            if (!int.TryParse(a[1], out int who) || _game.CliDialogue?.Controller?.CliOptionCell(who) is not { } cell)
            { CliMode.Emit($"error: no mind {a[1]} on screen"); return; }
            _game.CliHoverCell(cell.X, cell.Y);
            CliMode.Emit($"ok: pointed at mind {who}");
            return;
        }
        // The legend's cartouche at the map's foot: over it the pointer is over nothing of the map.
        if (a.Length >= 1 && a[0].Equals("legend", StringComparison.OrdinalIgnoreCase))
        {
            if (_game.CliNarration?.CliLegendCell() is not { } cell) { CliMode.Emit("error: no legend on screen"); return; }
            _game.CliHoverCell(cell.X, cell.Y);
            CliMode.Emit("ok: pointed at the legend");
            return;
        }
        // A routine's icon on the card of its area: its label is read.
        if (a.Length >= 2 && a[0].Equals("routine", StringComparison.OrdinalIgnoreCase))
        {
            if (_game.CliNarration is not { } rn) { CliMode.Emit("error: not in narration"); return; }
            string name = string.Join(' ', a.Skip(1));
            if (rn.CliRoutineSymbol(name).Error is { } why) { CliMode.Emit($"error: {why}"); return; }
            if (rn.CliRoutineCell(name) is not { } cell) { CliMode.Emit($"error: the routine {name} is not drawn on its card"); return; }
            _game.CliHoverCell(cell.X, cell.Y);
            CliMode.Emit($"ok: pointed at the routine {name}");
            return;
        }
        // An hour at the foot of the card where the played member stands: its label is read.
        if (a.Length >= 2 && a[0].Equals("hour", StringComparison.OrdinalIgnoreCase))
        {
            if (_game.CliNarration is not { } hn) { CliMode.Emit("error: not in narration"); return; }
            if (hn.CliHourSymbol(a[1]).Error is { } why) { CliMode.Emit($"error: {why}"); return; }
            if (hn.CliHourCell(a[1]) is not { } cell) { CliMode.Emit($"error: the hour {a[1]} is not drawn on the card"); return; }
            _game.CliHoverCell(cell.X, cell.Y);
            CliMode.Emit($"ok: pointed at the hour {a[1]}");
            return;
        }
        // The eye before the name of the area where the played member stands: the scene's text is read under it.
        if (a.Length >= 1 && a[0].Equals("scene", StringComparison.OrdinalIgnoreCase))
        {
            if (_game.CliNarration?.CliSceneEyeCell() is not { } cell) { CliMode.Emit("error: no scene eye on screen"); return; }
            _game.CliHoverCell(cell.X, cell.Y);
            CliMode.Emit("ok: pointed at the eye before the name of where I stand");
            return;
        }
        if (a.Length >= 2 && a[0].Equals("card", StringComparison.OrdinalIgnoreCase))
        {
            string name = string.Join(' ', a[1..]).Trim('"');
            Report(_game.CliPointAtCard(name), $"pointed at the card {name}");
            return;
        }
        if (a.Length >= 3 && a[0].Equals("humor", StringComparison.OrdinalIgnoreCase))
        {
            // A place of a queue as the panel counts it: entry (1), end (49), or its number.
            int place = a[2].ToLowerInvariant() switch
            {
                "entry" => 1,
                "end" => Cathedral.Game.Narrative.HumorQueue.Capacity,
                var n => int.TryParse(n, out int v) ? v : -1,
            };
            if (place < 1 || place > Cathedral.Game.Narrative.HumorQueue.Capacity)
            { CliMode.Emit($"error: point humor <paunch|hepar|spleen|pulmones> <entry|end|1-{Cathedral.Game.Narrative.HumorQueue.Capacity}>"); return; }
            Report(_game.CliPointAtHumor(a[1], place - 1), $"pointed at place {place} of the {a[1]} queue");
            return;
        }
        if (a.Length >= 2 && a[0].Equals("organ", StringComparison.OrdinalIgnoreCase))
        {
            Report(_game.CliPointAtOrganPart(a[1]), $"pointed at the organ part {a[1]}");
            return;
        }
        if (a.Length < 2 || !a[0].Equals("moon", StringComparison.OrdinalIgnoreCase))
        { CliMode.Emit("error: point moon <name|ordinal> | point card <area> | point organ <part-id> | point humor <queue> <entry|end|n> | point <observe|think|speak|act|member> <what> | point dialogue <who|last> | point exit | point scene | point hour <period> | point routine <kind|name> | point legend | point mind <n>"); return; }

        int ordinal = ResolveMoon(string.Join(' ', a[1..]).Trim('"'));
        if (ordinal < 0) return;

        Report(_game.CliPointAtMoon(ordinal),
            $"pointed at moon {ordinal} ({Cathedral.Glyph.SkyMoons.Name(ordinal)})");
    }

    /// <summary>
    /// A moon ordinal from a name or a number, or -1 having already reported why not. Names are
    /// stable across processes (the sky is drawn from a constant), so a script may use either.
    /// </summary>
    private int ResolveMoon(string token)
    {
        if (int.TryParse(token, out int parsed)) return parsed;

        var (count, _, _) = _game.CliMoonState();
        for (int i = 0; i < count; i++)
            if (string.Equals(Cathedral.Glyph.SkyMoons.Name(i), token, StringComparison.OrdinalIgnoreCase))
                return i;

        CliMode.Emit($"error: no moon named \"{token}\"");
        return -1;
    }

    private void CmdTravel(string[] a)
    {
        var (target, error) = ResolveTravel(a);
        if (error != null) { CliMode.Emit($"error: {error}"); return; }

        _game.CliClickVertex(target);

        // Two quite different things happen here and the script has to know which. Picking your own
        // vertex walks straight into the location; picking any other only *plans* a route and leaves
        // the travel box up, waiting for `travel-go`. Reporting both as "travel requested" is how a
        // script ends up parked at the travel box until its timeout, with nothing saying why.
        if (target == _game.CliAvatarVertex)
            CliMode.Emit($"ok: entering the location at vertex {target} (own vertex)");
        else
            CliMode.Emit($"ok: route planned to vertex {target} — call `travel-go` to set out");
    }

    /// <summary>
    /// The vertex a <c>travel</c> command names, or an error. Shared with <c>--record</c>, which clicks
    /// that vertex on the sphere where this driver injects it.
    /// </summary>
    internal (int Vertex, string? Error) ResolveTravel(string[] a)
    {
        if (a.Length == 0) return (-1, "travel <vertex|name>");
        if (_game.CurrentMode != GameMode.WorldView)
            return (-1, $"travel only works in WorldView (currently {_game.CurrentMode})");

        int target;
        if (int.TryParse(a[0], out int explicitVertex))
        {
            target = explicitVertex;
        }
        else
        {
            // Resolve by location/biome name, nearest first: the vertex under our feet, then immediate
            // neighbours, then anywhere inside travel range.
            //
            // The avatar's own vertex leads because clicking it *enters* the current location rather
            // than planning a route — so after `--start-at village`, `travel village` walks straight
            // in, where searching neighbours first would plan a trip to some other village and leave
            // the script sitting on the travel box waiting for a `travel-go` that never comes.
            string want  = string.Join(' ', a);
            var graph    = _game.CliWorld.GetTravelGraph();
            var searchIn = new[] { _game.CliAvatarVertex }
                .Concat(graph?.GetConnectedNodes(_game.CliAvatarVertex) ?? Enumerable.Empty<int>())
                .Concat(_game.CliWorld.EnumerateReachableVertices());

            // `travel here` enters the location the avatar is already standing on. Worth its own
            // word because it is what most scripts actually want and the alternative — travel to a
            // named biome, travel-go, wait for arrival, then name it again to go in — is four
            // commands and a race with the travel animation.
            if (want.Equals("here", StringComparison.OrdinalIgnoreCase))
                return (_game.CliAvatarVertex, null);

            // `travel back` plans a route to the last location the player was inside. A round trip is
            // the only way to walk a routine — a routine is entered on ARRIVAL — and a script
            // cannot name the vertex it started on, since that is whatever the seed put under the
            // avatar. Plans only, like any other named destination: follow with `travel-go`.
            // `travel neighbour` plans a route to any vertex bordering the avatar. The other half of
            // a round trip: a script that must leave a location and come back cannot name where it
            // is going either — `travel <name>` prefers the vertex under our feet, which would walk
            // straight back into the place it is trying to leave.
            if (want.Equals("neighbour", StringComparison.OrdinalIgnoreCase)
             || want.Equals("neighbor", StringComparison.OrdinalIgnoreCase))
            {
                int here = _game.CliAvatarVertex;
                int next = (_game.CliWorld.GetTravelGraph()?.GetConnectedNodes(here) ?? Enumerable.Empty<int>())
                    .FirstOrDefault(v => v != here
                                      && _game.CliWorld.IsVertexTraversable(v)
                                      && !_game.CliWorld.IsOutOfTravelRange(v), -1);
                return next < 0 ? (-1, "travel neighbour — no traversable neighbour in range") : (next, null);
            }

            // `travel new` is a bordering vertex the protagonist has no mental map of: a place not
            // remembered, so a script can fill the memory one visit at a time without naming places.
            if (want.Equals("new", StringComparison.OrdinalIgnoreCase))
            {
                int here = _game.CliAvatarVertex;
                int next = (_game.CliWorld.GetTravelGraph()?.GetConnectedNodes(here) ?? Enumerable.Empty<int>())
                    .FirstOrDefault(v => v != here
                                      && !_game.CliRemembers(v)
                                      && _game.CliWorld.IsVertexTraversable(v)
                                      && !_game.CliWorld.IsOutOfTravelRange(v), -1);
                return next < 0 ? (-1, "travel new — no bordering place that is not remembered") : (next, null);
            }

            if (want.Equals("back", StringComparison.OrdinalIgnoreCase))
            {
                int last = _game.CliLastLocationVertex;
                if (last < 0) return (-1, "travel back — no location has been entered yet");
                if (last == _game.CliAvatarVertex) return (-1, $"travel back — already standing on vertex {last}");
                return (last, null);
            }

            target = -1;
            foreach (int v in searchIn)
            {
                var (biome, location, _) = _game.CliWorld.GetDetailedBiomeInfoAt(v);
                string name = location?.Name ?? biome.Name;
                if (!name.Contains(want, StringComparison.OrdinalIgnoreCase)) continue;
                // The avatar's own vertex is always a valid target — range gating applies to going
                // somewhere, not to standing still.
                if (v != _game.CliAvatarVertex &&
                    (!_game.CliWorld.IsVertexTraversable(v) || _game.CliWorld.IsOutOfTravelRange(v))) continue;
                target = v;
                break;
            }
            if (target < 0) return (-1, $"no reachable destination matching \"{want}\" (try `destinations all`)");
        }
        return (target, null);
    }

    /// <summary>
    /// Commits the planned waypoints and sets out — the CLI equivalent of pressing TRAVEL.
    /// <c>travel</c> alone only plans a route; without this a script could never leave the
    /// starting vertex, and the carrying-weight gate on departure would be untestable.
    /// </summary>
    private void CmdTravelGo()
    {
        if (_game.CurrentMode != GameMode.WorldView)
        { CliMode.Emit($"error: travel-go only works in WorldView (currently {_game.CurrentMode})"); return; }

        if (_game.CliCarryLoad is { Blocker: { } blocked })
        { CliMode.Emit($"refused: {blocked}"); return; }

        _game.StartPlannedTravel();
        CliMode.Emit($"ok: travelling (mode={_game.CurrentMode})");
    }

    /// <summary>
    /// The gathering phase a Gather routine opens: <c>gather days &lt;n&gt;</c> sets the stay,
    /// <c>gather start</c> stays (rolled at once — a script does not watch the bar), <c>gather
    /// continue</c> presses CONTINUE on the yield, <c>gather leave</c> leaves without staying. Assert
    /// with <c>inspect gather</c>.
    /// </summary>
    private void CmdGather(string[] a)
    {
        if (_game.CurrentMode != GameMode.Gathering)
        { CliMode.Emit($"error: gather only works in Gathering (currently {_game.CurrentMode})"); return; }

        string sub = a.Length > 0 ? a[0].ToLowerInvariant() : "";
        bool ok = sub switch
        {
            "days"     => a.Length > 1 && int.TryParse(a[1], out int d) && _game.CliGatherSetDays(d),
            "start"    => _game.CliGatherStart(),
            "continue" => _game.CliGatherContinue(),
            "leave"    => _game.CliGatherLeave(),
            _          => false,
        };
        CliMode.Emit(ok ? $"ok: gather {string.Join(' ', a)} (mode={_game.CurrentMode})"
                        : $"error: gather days <n>|start|continue|leave — '{string.Join(' ', a)}' did nothing here");
    }

    /// <summary>
    /// The trade menu. Only <c>leave</c>: what is bought and sold is clicked through the real menu,
    /// but a script that only needs to get out of it — to see where closing it leads — says so.
    /// </summary>
    /// <summary>
    /// The trade menu: <c>trade stage &lt;line&gt; &lt;n&gt;</c> puts n of a catalogue line in the basket
    /// (pressing + and − as a player would, so the same limits apply), <c>trade coin &lt;coin&gt; &lt;n&gt;</c>
    /// sets a coin's slider, <c>trade confirm</c> presses CONFIRM (an error when it is not lit),
    /// <c>trade leave</c> presses LEAVE. Names may be quoted. <c>inspect trade</c> reads the price, the
    /// offer, the word on the scale and every slider. A refusal fails the run.
    /// </summary>
    private void CmdTrade(string[] a)
    {
        string sub = a.Length > 0 ? a[0].ToLowerInvariant() : "";
        if (sub == "leave")
        {
            bool ok = _game.CliTradeLeave();
            CliMode.Emit(ok ? $"ok: trade leave (mode={_game.CurrentMode})"
                            : $"error: trade leave — no trade menu open (currently {_game.CurrentMode})");
            return;
        }
        var menu = _game.CliTrade;
        if (menu == null) { CliMode.Emit($"error: trade {sub} — no trade menu open (currently {_game.CurrentMode})"); CliMode.HasFailedAssertion = true; return; }
        string result;
        switch (sub)
        {
            case "stage" or "coin" when a.Length >= 3 && int.TryParse(a[^1], out int n):
                string name = string.Join(' ', a.Skip(1).Take(a.Length - 2)).Trim();
                result = sub == "stage" ? menu.CliStage(name, n) : menu.CliCoin(name, n);
                break;
            case "confirm":
                result = menu.CliConfirm() ? "ok: trade confirm" : "error: trade confirm — CONFIRM is not lit";
                break;
            default:
                result = "error: trade stage <line> <n> | coin <coin> <n> | confirm | leave";
                break;
        }
        CliMode.Emit(result);
        if (result.StartsWith("error")) CliMode.HasFailedAssertion = true;
    }

    /// <summary>
    /// The crafting menu: <c>craft break &lt;item&gt;</c> destroys a carried item for the station's
    /// material, <c>craft make &lt;item&gt;</c> makes one recipe from the pool, <c>craft leave</c> closes the
    /// menu (what is left in hand is thrown away). Items are named by id or display name. A refusal
    /// fails the run, since a script that asked to make something and could not is asserting it can.
    /// </summary>
    private void CmdCraft(string[] a)
    {
        var menu = _game.CliCrafting;
        if (menu == null) { CliMode.Emit($"error: craft — no crafting menu open (currently {_game.CurrentMode})"); CliMode.HasFailedAssertion = true; return; }
        string sub  = a.Length > 0 ? a[0].ToLowerInvariant() : "";
        string name = string.Join(' ', a.Skip(1)).Trim();
        bool Named(Cathedral.Game.Narrative.Item i) => string.Equals(i.ItemId, name, StringComparison.OrdinalIgnoreCase)
                           || string.Equals(i.DisplayName, name, StringComparison.OrdinalIgnoreCase);
        switch (sub)
        {
            case "leave":
                menu.Leave();
                CliMode.Emit($"ok: craft leave (pool {menu.Pool} thrown away)");
                return;
            case "break":
                if (menu.Breakables().FirstOrDefault(Named) is { } item && menu.BreakDown(item))
                { CliMode.Emit($"ok: craft break {item.ItemId} → pool {menu.Pool} {menu.Material}"); return; }
                break;
            case "make":
                // Casts the dice and leaves them on the table, so a humor may bend them (click humor/die)
                // before `craft settle` (or `click continue`) accepts the roll.
                if (menu.Recipes.FirstOrDefault(Named) is { } recipe
                    && menu.BeginMake(recipe, instant: true) == Cathedral.Game.Management.CraftingMenuRenderer.MakeResult.Rolling)
                {
                    var d = menu.CliDice!;
                    CliMode.Emit($"ok: craft make {recipe.ItemId} → rolled {d.FinalPrimaryValues.Count(v => v == 6)}/{d.Difficulty} sixes on {d.NumberOfDice} dice "
                               + $"({(d.IsCurrentlySuccess ? "would make" : "would spoil")}; craft settle to accept) pool {menu.Pool} {menu.Material}");
                    return;
                }
                break;
            case "settle":
            {
                var made = menu.Settle();
                if (made == Cathedral.Game.Management.CraftingMenuRenderer.MakeResult.Refused) break;
                var roll = menu.LastRoll!;
                CliMode.Emit($"ok: craft settle → {(made == Cathedral.Game.Management.CraftingMenuRenderer.MakeResult.Made ? "made" : "spoiled")} "
                           + $"({roll.Sixes}/{roll.Difficulty} sixes on {roll.Dice} dice) pool {menu.Pool} {menu.Material}");
                return;
            }
            default:
                CliMode.Emit("error: craft break|make <item> | craft settle | craft leave");
                CliMode.HasFailedAssertion = true;
                return;
        }
        CliMode.Emit($"error: craft {sub} {name} — refused ({string.Join(" | ", menu.CliLines().Where(l => l.StartsWith("crafting message")))})");
        CliMode.HasFailedAssertion = true;
    }

    /// <summary>
    /// Opens the protagonist-management screen, or closes it if already open; with a tab name,
    /// opens it and switches to that tab. This is the only way a script can reach the inventory —
    /// in play the screen sits behind the main-menu overlay, which is not clickable from narration.
    /// </summary>
    private void CmdManage(string[] a)
    {
        string? tab = a.Length > 0 ? a[0] : null;

        // `manage member <name|slot>` — the P A R T Y list on the left, which every tab but the
        // protagonist-only ones follows. The screen must already be open on the tab wanted.
        if (tab != null && tab.Equals("member", StringComparison.OrdinalIgnoreCase))
        {
            string who = string.Join(' ', a.Skip(1));
            if (!_game.CliSelectManagementMember(who))
            { CliMode.Emit($"error: manage member — nobody called '{who}' on this tab (open the screen first)"); return; }
            CliMode.Emit($"ok: management member {who}");
            return;
        }

        if (tab != null && _game.CliManagementTabs.Count == 0)
        {
            // Not open yet — open it first so the tab switch has something to act on.
            if (!_game.CliToggleManagement())
            {
                CliMode.Emit("error: no protagonist yet — start a game first");
                return;
            }
        }
        else if (tab == null)
        {
            if (!_game.CliToggleManagement())
            {
                CliMode.Emit("error: no protagonist yet — start a game first");
                return;
            }
            CliMode.Emit("ok: toggled protagonist management");
            return;
        }

        if (!_game.CliSelectManagementTab(tab!))
        {
            CliMode.Emit($"error: unknown tab '{tab}' (have: {string.Join(", ", _game.CliManagementTabs)})");
            return;
        }

        // A map's lock is a checkbox in a column ordered by visit: `manage Chorography lock newest|oldest`.
        if (a.Length > 2 && a[1].Equals("lock", StringComparison.OrdinalIgnoreCase))
        {
            if (!_game.CliToggleMapLock(a[2]))
            { CliMode.Emit($"error: manage Chorography lock newest|oldest — no map to lock ('{a[2]}')"); return; }
            CliMode.Emit($"ok: toggled the lock of the {a[2]} mental map");
            return;
        }

        // The Journal tab reads back: `manage Journal pageup|pagedown|newest|<lines>`.
        if (a.Length > 1 && tab!.Equals("Journal", StringComparison.OrdinalIgnoreCase))
        {
            if (!_game.CliScrollJournal(a[1].ToLowerInvariant()))
            { CliMode.Emit("error: manage Journal pageup|pagedown|newest|<lines>"); return; }
            CliMode.Emit($"ok: management tab Journal, scrolled {a[1]}");
            return;
        }

        // A skill on the Bellic tab, expanded below the list: `manage Bellic Punch`.
        if (a.Length > 1 && tab!.Equals("Bellic", StringComparison.OrdinalIgnoreCase))
        {
            string skill = string.Join(' ', a.Skip(1));
            if (!_game.CliSelectBellicSkill(skill))
            { CliMode.Emit($"error: manage Bellic — no skill '{skill}' on the tab for this member"); return; }
            CliMode.Emit($"ok: management tab Bellic, skill {skill}");
            return;
        }

        // The stepper under the porthole: `manage Chorography next|prev`.
        if (a.Length > 1 && a[1].ToLowerInvariant() is "next" or "prev")
        {
            int step = a[1].Equals("next", StringComparison.OrdinalIgnoreCase) ? 1 : -1;
            if (!_game.CliStepRoutine(step))
            { CliMode.Emit("error: manage Chorography next|prev — not on that tab, or the map shown has fewer than two routines"); return; }
            CliMode.Emit($"ok: stepped to the {a[1].ToLowerInvariant()} routine");
            return;
        }

        // A routine on the Chorography tab is an icon on a card, whose cell moves with the layout and the
        // pan; the script names its kind instead: `manage Chorography buy`.
        if (a.Length > 1)
        {
            if (!_game.CliSelectRoutineCategory(a[1]))
            { CliMode.Emit($"error: no {a[1]} routine on any map (goto, gather, buy, sell, work, craft)"); return; }
            CliMode.Emit($"ok: management tab {tab}, a routine of kind {a[1]}");
            return;
        }
        CliMode.Emit($"ok: management tab {tab}");
    }

    /// <summary>
    /// Selects a carried item by name and shows its info panel. Without an argument, lists what is
    /// carried. Reaching the panel otherwise means clicking a body-art box whose position shifts
    /// with the art, so this is the stable handle.
    /// </summary>
    private void CmdSelect(string[] a)
    {
        if (a.Length == 0)
        {
            var carried = _game.CliCarriedItemNames;
            if (carried.Count == 0) { CliMode.Emit("error: open the protagonist screen first (`manage Inventory`)"); return; }
            foreach (var n in carried) CliMode.Emit($"  select \"{n}\"");
            return;
        }

        // `select mm <id>`: a held modus mentis on the Memory tab, whose detail box then shows.
        if (a.Length == 2 && a[0].Equals("mm", StringComparison.OrdinalIgnoreCase))
        {
            if (!_game.CliSelectModusMentis(a[1]))
            {
                CliMode.Emit($"error: no held modus mentis '{a[1]}' (open the protagonist screen first: `manage Memory`)");
                return;
            }
            CliMode.Emit($"ok: selected modus mentis {a[1]}");
            return;
        }

        string name = string.Join(' ', a);
        if (!_game.CliSelectItem(name))
        {
            CliMode.Emit($"error: no carried item matching \"{name}\" (try `select` for the list)");
            return;
        }
        CliMode.Emit($"ok: selected \"{name}\"");
    }

    private void CmdKey(string[] a)
    {
        if (a.Length == 0) { CliMode.Emit("error: key <name>"); return; }
        if (!Enum.TryParse<Keys>(a[0], ignoreCase: true, out var key))
        { CliMode.Emit($"error: unknown key '{a[0]}'"); return; }

        // F11 is the window's own, in every mode, ahead of the routing below — as the launcher does.
        if (key == Keys.F11)
        {
            bool full = _game.ToggleFullscreen();
            CliMode.Emit($"ok: sent F11 (fullscreen={(full ? "on" : "off")})");
            return;
        }

        // The window's own rule, not a shortcut around it: a key the player's keyboard would not
        // deliver here fails the run. Calling the controller directly once let `key K` pass while K
        // did nothing for a player.
        if (!LocationTravelModeLauncher.DeliversToController(_game.CurrentMode, key))
        {
            CliMode.HasFailedAssertion = true;
            CliMode.Emit($"FAIL: the window does not deliver {key} in {_game.CurrentMode}, so a player pressing it gets nothing");
            return;
        }
        _game.OnKeyDown(key);
        CliMode.Emit($"ok: sent {key}");
    }

    private void CmdScroll(string[] a)
    {
        string dir = a.Length > 0 ? a[0].ToLowerInvariant() : "down";
        int n = a.Length > 1 && int.TryParse(a[1], out int parsed) ? parsed : 1;
        for (int i = 0; i < n; i++) _game.OnMouseWheel(dir == "up" ? 1f : -1f);
        CliMode.Emit($"ok: scrolled {dir} x{n}");
    }

    // ── Commands: control ─────────────────────────────────────────────────────

    private static void CmdStrategy(string[] a)
    {
        if (a.Length == 0) { CliMode.Emit($"strategy={DebugMode.CurrentStrategy}"); return; }
        var parsed = DebugMode.ParseStrategy(a[0]);
        if (parsed == null) { CliMode.Emit($"error: unknown strategy '{a[0]}'"); return; }
        DebugMode.SetStrategy(parsed.Value);
        if (!DebugMode.IsActive)
            CliMode.Emit("warning: --debug is not enabled, so action outcomes are not overridden");
        CliMode.Emit($"ok: strategy={parsed.Value}");
    }

    /// <summary>
    /// Pins what an observation phase may look at, the way <c>goal</c> pins the goal draw. Same
    /// switch as <c>--observe-only</c>; a command too, because a script with two phases usually needs
    /// to look at two different things.
    ///
    /// <para><c>cli/tame/success.cli</c> is why: it appeases a beast in one phase and tames it in the
    /// next, and the two are different objects only because the outcome of the first changes what the
    /// second may look at. A script that needs two phases to open on two things cannot say so with a
    /// launch flag, which is set once. <c>observe none</c> hands the choice back.</para>
    /// </summary>
    private static void CmdObserve(string[] a)
    {
        if (a.Length == 0) { CliMode.Emit($"observe={Config.Debug.ObserveOnly ?? "anything"}"); return; }

        string want = a[0];
        if (want.ToLowerInvariant() is "none" or "auto" or "off" or "anything")
        {
            Config.Debug.ObserveOnly = null;
            CliMode.Emit("ok: observe=anything");
            return;
        }

        Config.Debug.ObserveOnly = want;
        CliMode.Emit($"ok: observe={want}");
    }

    /// <summary>
    /// Pins the act a thought comes to to one verb, the way <c>strategy</c> pins the dice. Set it
    /// before the <c>click think</c> whose thought should be of it; <c>goal none</c> (or
    /// <c>auto</c>) hands it back to the mind's best offer. Same switch as <c>--goal-only</c> — a command
    /// too, because a script that appeases a beast and then tames it needs to change it mid-run.
    /// </summary>
    private static void CmdGoal(string[] a)
    {
        if (a.Length == 0) { CliMode.Emit($"goal={Config.Debug.GoalOnly ?? "auto"}"); return; }

        string want = a[0].ToLowerInvariant();
        if (want is "none" or "auto" or "off")
        {
            Config.Debug.GoalOnly = null;
            CliMode.Emit("ok: goal=auto");
            return;
        }

        if (Cathedral.Game.Scene.Verbs.VerbRegistry.Instance.Get(want) == null)
        {
            CliMode.Emit($"error: no verb '{want}'");
            return;
        }

        Config.Debug.GoalOnly = want;
        CliMode.Emit($"ok: goal={want}");
    }

    /// <summary>
    /// Pins the means that stands beside a thought — the action modus mentis asked to carry the act
    /// out — the way <c>goal</c> pins the act. Same switch as <c>--means-only</c>; <c>means none</c> hands it back.
    /// </summary>
    private static void CmdMeans(string[] a)
    {
        if (a.Length == 0) { CliMode.Emit($"means={Config.Debug.MeansOnly ?? "auto"}"); return; }

        string want = a[0].ToLowerInvariant();
        if (want is "none" or "auto" or "off")
        {
            Config.Debug.MeansOnly = null;
            CliMode.Emit("ok: means=auto");
            return;
        }

        Config.Debug.MeansOnly = want;
        CliMode.Emit($"ok: means={want}");
    }

    /// <summary>
    /// Turns <c>--refuse-focus</c> on or off mid-script, so one script can have a mind turn from a
    /// thing and then let another member look at it.
    /// </summary>
    private static void CmdRefuseFocus(string[] a)
    {
        if (a.Length > 0) Config.Debug.RefuseFocus = a[0].ToLowerInvariant() is "on" or "yes" or "true";
        CliMode.Emit($"ok: refuse-focus={(Config.Debug.RefuseFocus ? "on" : "off")}");
    }

    private void CmdFightEnd(string[] a)
    {
        var fight = _game.CliFight;
        if (fight == null) { CliMode.Emit("error: no fight in progress"); return; }
        string want = a.Length > 0 ? a[0].ToLowerInvariant() : "victory";
        Fight.FightResult result = want switch
        {
            "victory" or "win"   => Fight.FightResult.PartyWon,
            "death" or "lose"    => Fight.FightResult.EnemyWon,
            "runaway" or "flee"  => Fight.FightResult.PartyFled,
            _                    => Fight.FightResult.Ongoing,
        };
        if (result == Fight.FightResult.Ongoing)
        { CliMode.Emit($"error: unknown result '{want}' (victory|death|runaway)"); return; }

        fight.CliForceEnd(result);
        CliMode.Emit($"ok: fight force-ended as {result}");
    }

    private void CmdFightDeplete(string[] a)
    {
        var fight = _game.CliFight;
        if (fight == null) { CliMode.Emit("error: no fight in progress"); return; }
        string who = a.Length > 0 ? string.Join(' ', a).Trim('"') : "enemies";
        Report(fight.CliDepleteHumors(who), $"humors depleted: {who}");
    }

    private void CmdWound(string[] a)
    {
        string who   = a.Length > 0 ? a[0].Trim('"') : "protagonist";
        int    count = a.Length > 1 && int.TryParse(a[1], out int n) ? n : 0;
        Report(_game.CliWound(who, count), $"wounded: {who}{(count > 0 ? $" x{count}" : " (mortally)")}");
    }

    /// <summary>
    /// <c>cripple &lt;mm-id&gt; [who]</c> — wound every anatomy source a modus mentis draws on until it
    /// is broken. The only deterministic way a script can reach that state: <c>wound</c> draws from
    /// the catalogue at random, so landing a High-handicap wound on one named organ is a lottery.
    /// </summary>
    private void CmdCripple(string[] a)
    {
        if (a.Length < 1) { CliMode.Emit("error: cripple <modus-mentis-id> [protagonist|companions|<name>]"); return; }
        string mmId = a[0].Trim('"');
        string who  = a.Length > 1 ? string.Join(' ', a[1..]).Trim('"') : "protagonist";
        Report(_game.CliCripple(mmId, who), $"crippled: {mmId} on {who}");
    }

    private void CmdStarve(string[] a)
    {
        string who = a.Length > 0 ? a[0].Trim('"') : "protagonist";
        Report(_game.CliStarve(who), $"humors soured: {who}");
    }

    private void CmdHostile(string[] a)
    {
        var n = _game.CliNarration;
        if (n == null) { CliMode.Emit("error: no narration in progress"); return; }
        if (a.Length < 2) { CliMode.Emit("error: hostile <archetype-id|name> <area>"); return; }
        string who = a[0].Trim('"'), area = string.Join(' ', a.Skip(1)).Trim('"');
        Report(n.CliMakeHostile(who, area), $"{who} stands in {area}, hostile");
    }

    private void CmdFightWound(string[] a)
    {
        var fight = _game.CliFight;
        if (fight == null) { CliMode.Emit("error: no fight in progress"); return; }
        string who = a.Length > 0 ? string.Join(' ', a).Trim('"') : "enemies";
        Report(fight.CliWoundToDeath(who), $"wounded to death: {who}");
    }

    /// <summary>
    /// Waits for the game to settle, then presses the preview box's CONTINUE until no box is left.
    ///
    /// <para>The narration preview arrives in segments — the goal, the modus mentis chosen for it,
    /// the persona's willingness — and CONTINUE clears one segment at a time. A script that presses
    /// once lands in the middle of the stack, where <c>click act</c> reports nothing waiting and
    /// nothing explains why. This is the "press CONTINUE until the game gives me the actions back"
    /// loop a person does without thinking about it.</para>
    /// </summary>
    /// <summary>The timeout an in-flight `advance` asked for, applied to each of its presses.</summary>
    private TimeSpan _drainTimeout = DefaultWaitTimeout;

    private void CmdAdvance(string[] a)
    {
        int maxPresses = a.Length >= 1 && int.TryParse(a[0], out int n) ? Math.Max(1, n) : 8;
        int secs       = a.Length >= 2 && int.TryParse(a[1], out int s) ? Math.Max(1, s) : 90;

        _draining         = true;
        _drainPressesLeft = maxPresses;
        // Every press gets the timeout the script asked for, not just the first: each one re-arms
        // the wait, and re-arming on the 30-second default failed a fight's first turn under the
        // suite's parallel load although the script had allowed 180.
        _drainTimeout     = TimeSpan.FromSeconds(secs);
        RestartWait($"advance (≤{maxPresses} press(es))", _drainTimeout);
    }

    /// <summary>Re-arms the frame-driven wait, keeping whatever drain state is in flight.</summary>
    private void RestartWait(string description, TimeSpan? timeout = null)
    {
        _idleFramesRequired = IdleFramesToSettle;
        _waitCondition      = null;
        _waitDescription    = description;
        _holdOnly           = false;
        _idleFramesSeen     = 0;
        _waitDeadline       = DateTime.UtcNow + (timeout ?? DefaultWaitTimeout);
        _waiting            = true;
    }

    private void CmdWait(string[] a)
    {
        _draining = false;
        _holdOnly = false;
        _idleFramesRequired = IdleFramesToSettle;
        _waitCondition = null;
        _waitDescription = "idle";

        var timeout = DefaultWaitTimeout;

        if (a.Length >= 2 && a[0].Equals("mode", StringComparison.OrdinalIgnoreCase))
        {
            if (!Enum.TryParse<GameMode>(a[1], ignoreCase: true, out var mode))
            { CliMode.Emit($"error: unknown mode '{a[1]}'"); return; }
            _waitCondition = () => _game.CurrentMode == mode;
            _waitDescription = $"mode={mode}";
            if (a.Length >= 3 && int.TryParse(a[2], out int modeSecs))
                timeout = TimeSpan.FromSeconds(Math.Max(1, modeSecs));
        }
        // `wait for <secs>`: settle, then hold for that long — a player reading. What lets a script give
        // the background chronicler the quiet it waits for, which a bare `wait` (done the moment the
        // game is idle) never does.
        else if (a.Length >= 2 && a[0].Equals("for", StringComparison.OrdinalIgnoreCase)
                 && double.TryParse(a[1], System.Globalization.NumberStyles.Float,
                                    System.Globalization.CultureInfo.InvariantCulture, out double hold))
        {
            var until = DateTime.UtcNow + TimeSpan.FromSeconds(hold);
            _waitCondition = () => DateTime.UtcNow >= until;
            _waitDescription = $"held {hold:F0}s";
            timeout = TimeSpan.FromSeconds(hold + 120);
        }
        // `wait hold <secs>`: hold that long WITHOUT settling first. Every other wait waits for the
        // game to be idle, and a box whose text is paced by a voice is not idle until the voice has
        // said its last word, so nothing else can read the text and the voice while they play.
        else if (a.Length >= 2 && a[0].Equals("hold", StringComparison.OrdinalIgnoreCase)
                 && double.TryParse(a[1], System.Globalization.NumberStyles.Float,
                                    System.Globalization.CultureInfo.InvariantCulture, out double held))
        {
            var until = DateTime.UtcNow + TimeSpan.FromSeconds(held);
            _waitCondition = () => DateTime.UtcNow >= until;
            _waitDescription = FormattableString.Invariant($"held {held:0.##}s unsettled");
            _holdOnly = true;
            _idleFramesRequired = 1;
            timeout = TimeSpan.FromSeconds(held + 5);
        }
        else if (a.Length >= 1 && int.TryParse(a[0], out int secs))
        {
            timeout = TimeSpan.FromSeconds(Math.Max(1, secs));
            _waitDescription = $"idle (≤{secs}s)";
        }

        _idleFramesSeen = 0;
        _waitDeadline = DateTime.UtcNow + timeout;
        _waiting = true;
    }

    /// <summary>
    /// Asserts which verb the last executed action actually carried.
    ///
    /// <para>The assertion a verb test needs, and the one <c>expect SUCCESS</c> is not. "SUCCESS" is
    /// the outcome banner of <i>any</i> action, so a script meant to test <c>break</c> that opened on
    /// a path instead, followed the path, and succeeded, passed. Sixty of them did. This reads the
    /// verb id off the action that ran, so a test can only pass on its own verb.</para>
    /// </summary>
    /// <summary>
    /// Declares that a narrowing flag is <i>expected</i> to match nothing, so its miss does not fail
    /// the run.
    ///
    /// <para>Needed because some scripts test an absence. <c>cli/gather/beast_barred.cli</c> checks
    /// that a beast is not offered <c>gather</c> at all — so <c>--goal-only gather</c> finding no such
    /// goal is the assertion passing, not the test misfiring. Without this the strictness that catches
    /// a mis-aimed test would make an absence test impossible to write.</para>
    /// </summary>
    private void CmdAllowFlagMiss(string[] a)
    {
        if (a.Length == 0) { CliMode.Emit("error: allow-flag-miss <flag>"); return; }
        _allowedFlagMisses.Add(a[0]);
        CliMode.Emit($"ok: a miss of {a[0]} is expected here");
    }

    /// <summary>Flags whose misses this script has declared expected — see <see cref="CmdAllowFlagMiss"/>.</summary>
    private readonly HashSet<string> _allowedFlagMisses = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The save system, in five subcommands.
    ///
    /// <para><c>roundtrip</c> is the one that earns its keep. The suite runs one script per launch, so
    /// a real save-quit-relaunch test cannot be written in it; this does the whole cycle in memory —
    /// capture, serialise, rebuild, re-capture, compare — and fails naming the first field that did not
    /// survive. Append it to any script after doing something interesting.</para>
    ///
    /// <para><c>dump</c> summarises the LIVE run, <c>read</c> summarises what is ON DISK. They differ
    /// exactly when the autosave has not fired since the last change, which is what makes them useful
    /// as two separate assertions.</para>
    /// </summary>
    /// <summary>
    /// Forces a crash report, so the reporter itself is testable.
    ///
    /// <para>Every real trigger is a phase that failed, and a phase fails on an exception a script
    /// cannot arrange — the failure this was built for was a socket fault that struck twice in 228
    /// requests. Worse, <c>--playground</c> replaces every LLM call before it is made, so the whole
    /// suite runs without ever making a call that could fail. Without this command the crash reporter
    /// would ship having only ever been exercised by the bug it exists to catch.</para>
    ///
    /// <para><b>It asserts on its own behalf</b>, the way <c>save roundtrip</c> does, because the
    /// thing worth checking is not on screen: <c>expect</c> scans the rendered terminal and a crash
    /// report is written to a file. So this reads the preserved copy back off disk and fails naming
    /// the section that is missing — which also proves the copy really contains the diagnosis, rather
    /// than proving a file of that name exists.</para>
    /// </summary>
    private void CmdCrashReport(string[] a)
    {
        string what = a.Length > 0 ? string.Join(' ', a) : "a forced test report";

        // A thrown-and-caught exception, so the report exercises the real stack-trace and
        // inner-exception formatting rather than the "(none)" branch.
        Exception captured;
        try { throw new InvalidOperationException($"Forced by the CLI: {what}"); }
        catch (Exception ex) { captured = ex; }

        string? file = CrashReport.Capture(what, captured);
        if (file == null)
        {
            CliMode.Emit("FAIL: crash report preserved no log (is log.txt open and the folder writable?)");
            CliMode.HasFailedAssertion = true;
            return;
        }

        string contents;
        try
        {
            // Beside the live log, which is where PreserveCopy puts it — not always the working
            // directory, since --log-file can move the log elsewhere.
            var folder = System.IO.Path.GetDirectoryName(GameLog.Path) ?? Environment.CurrentDirectory;
            var path   = System.IO.Path.Combine(folder, file);
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream);
            contents = reader.ReadToEnd();
        }
        catch (Exception ex)
        {
            CliMode.Emit($"FAIL: crash report '{file}' could not be read back — {ex.GetType().Name}: {ex.Message}");
            CliMode.HasFailedAssertion = true;
            return;
        }

        // The sections a reader needs, and the ones a refactor would drop in silence. "LLM server" is
        // contributed by LlamaServerManager rather than by CrashReport, so its absence would mean the
        // provider mechanism itself has stopped working.
        string[] required = { "CRASH REPORT", what, "── Exception ──", "InvalidOperationException",
                              "Stack trace:", "── Environment ──", "Wine:", "── LLM server ──",
                              "Health, pooled", "Health, fresh conn", "Last" };

        var missing = required.Where(section => !contents.Contains(section)).ToList();
        if (missing.Count > 0)
        {
            CliMode.Emit($"FAIL: crash report '{file}' is missing: {string.Join(", ", missing)}");
            CliMode.HasFailedAssertion = true;
            return;
        }

        CliMode.Emit($"ok: crash report preserved as {file} ({contents.Length} bytes, all sections present)");
    }

    private void CmdSave(string[] a)
    {
        string sub = a.Length > 0 ? a[0].ToLowerInvariant() : "dump";
        switch (sub)
        {
            case "roundtrip":
                string? divergence = _game.CliSaveRoundTrip();
                if (divergence == null)
                {
                    CliMode.Emit("ok: save round-trip survived");
                }
                else
                {
                    // A real assertion, not a report: losing state across a save is a test failure and
                    // must set the run's exit code, the way expect/expect-state do.
                    CliMode.Emit($"FAIL: save round-trip lost state — {divergence}");
                    CliMode.HasFailedAssertion = true;
                }
                break;

            case "dump":
                CliMode.EmitBlock(string.Join("\n", _game.CliSaveDump()));
                break;

            case "read":
                CliMode.EmitBlock(string.Join("\n", _game.CliSaveRead()));
                break;

            case "write":
                Report(_game.CliSaveWrite() ? null : "the save could not be written", "save written");
                break;

            case "erase":
                _game.CliSaveErase();
                CliMode.Emit("ok: save erased");
                break;

            default:
                CliMode.Emit($"error: save <roundtrip|dump|read|write|erase> (got '{sub}')");
                break;
        }
    }

    /// <summary>
    /// Asserts that an outcome of the given id has (or has not) been applied this run.
    ///
    /// <para>The counterpart to <c>expect-verb</c>, one level down. <c>expect &lt;chip&gt;</c> proves
    /// what the player was <i>told</i>; this proves what actually <i>ran</i>. That distinction is
    /// what makes the four chip-less outcomes testable at all — <c>state_capture</c> and the phase
    /// transitions show nothing on screen — and it lets a test name an outcome by its stable id
    /// rather than by wording that is free to change.</para>
    ///
    /// <para>Reads <see cref="Outcome.Applied"/>, appended by <c>Outcome.ApplyTo</c>, which is the
    /// only way an outcome can be carried out.</para>
    /// </summary>
    /// <summary>
    /// Prints the game state an outcome can change: carried items, coins, where and when, the party,
    /// wounds, skills, the scene's NPCs and the area's points of interest.
    ///
    /// <para>What the <c>cli/outcome/</c> range is built on. A verb test asserts the chip — that the
    /// player was told something happened; an outcome test inspects before and after and asserts the
    /// world really moved. Everything is named by stable id so an assertion survives a content
    /// rewrite.</para>
    /// </summary>
    private void CmdInspect(string[] a)
    {
        string subject = a.Length == 0 ? "all" : a[0].ToLowerInvariant();

        // Some facts outlive the narration that made them — the mental maps and their routines are
        // the protagonist's, and are read with no narration in progress as well as in one.
        var lines = _game.CliInspectGlobal(subject);
        if (lines == null)
        {
            var n = _game.CliNarration;
            if (n == null) { CliMode.Emit("error: not in narration"); return; }
            lines = n.CliInspect(subject);
        }
        if (lines.Count == 0) { CliMode.Emit($"inspect {subject}: (nothing)"); return; }
        foreach (var line in lines) CliMode.Emit(line);
    }

    /// <summary>
    /// Asserts that <c>inspect &lt;subject&gt;</c> does (or does not) report a line containing the
    /// given text. The assertion the <c>cli/outcome/</c> range is built on.
    ///
    /// <para>Separate from <c>expect</c> because they read different things: <c>expect</c> scans the
    /// rendered terminal, which is what the player sees, while this reads the world itself. An
    /// outcome test needs the second — a chip proves the player was told, not that anything
    /// changed.</para>
    /// </summary>
    private void CmdExpectState(string[] a, bool want)
    {
        if (a.Length < 2)
        {
            CliMode.Emit($"error: expect{(want ? "" : "-no")}-state <subject> <text>");
            return;
        }

        string subject = a[0].ToLowerInvariant();
        string needle  = string.Join(' ', a.Skip(1));

        // Same fall-through as CmdInspect: a subject that outlives narration (routines) must still
        // be assertable once the session that produced it has ended.
        var lines = _game.CliInspectGlobal(subject);
        if (lines == null)
        {
            var n = _game.CliNarration;
            if (n == null) { CliMode.Emit("error: not in narration"); return; }
            lines = n.CliInspect(subject);
        }
        // Quotes are not compared. The lines put them round names, and the text of an assertion
        // reaches here with its own stripped by the tokenizer, so `area="Test Yard"` could never
        // be asserted on as it reads.
        static string Bare(string s) => s.Replace("\"", "");
        bool   found   = lines.Any(l => Bare(l).Contains(Bare(needle), StringComparison.OrdinalIgnoreCase));

        if (found == want)
        {
            CliMode.Emit(want ? $"PASS: {subject} has \"{needle}\""
                              : $"PASS: {subject} has no \"{needle}\"");
            return;
        }

        CliMode.Emit(want
            ? $"FAIL: {subject} has no \"{needle}\" — saw: "
              + (lines.Count == 0 ? "(nothing)" : string.Join(" | ", lines.Take(8)))
            : $"FAIL: {subject} still has \"{needle}\"");
        CliMode.HasFailedAssertion = true;
    }

    private void CmdExpectOutcome(string[] a, bool want)
    {
        if (a.Length == 0)
        {
            CliMode.Emit($"error: expect{(want ? "" : "-no")}-outcome <outcome-id>");
            return;
        }

        string id      = a[0];
        bool   applied = Narrative.Outcome.Applied.Contains(id, StringComparer.OrdinalIgnoreCase);

        if (applied == want)
        {
            CliMode.Emit(want ? $"PASS: outcome '{id}' was applied"
                              : $"PASS: outcome '{id}' was not applied");
            return;
        }

        CliMode.Emit(want
            ? $"FAIL: expected outcome '{id}' — applied so far: "
              + (Narrative.Outcome.Applied.Count == 0 ? "(none)"
                 : string.Join(", ", Narrative.Outcome.Applied.Distinct()))
            : $"FAIL: outcome '{id}' was applied and should not have been");
        CliMode.HasFailedAssertion = true;
    }

    private void CmdExpectVerb(string[] a)
    {
        if (a.Length == 0) { CliMode.Emit("error: expect-verb <verb-id>"); return; }
        var n = _game.CliNarration;
        if (n == null) { CliMode.Emit("error: not in narration"); return; }

        var actual = n.CliLastExecutedVerbId();
        if (actual == null)
        {
            CliMode.Emit($"FAIL: expected verb '{a[0]}' — no action has been executed yet");
            CliMode.HasFailedAssertion = true;
            return;
        }
        if (string.Equals(actual, a[0], StringComparison.OrdinalIgnoreCase))
        {
            CliMode.Emit($"PASS: executed verb was '{actual}'");
            return;
        }
        CliMode.Emit($"FAIL: expected verb '{a[0]}' but '{actual}' was executed");
        CliMode.HasFailedAssertion = true;
    }

    /// <summary>
    /// The negative of <see cref="CmdExpectVerb"/>: an action ran, and it was not this verb. What a
    /// gate test asserts — `goal` pinned to a withheld verb falls back to the goals that remain, so
    /// whichever ran instead is the evidence the gate held. Requires that something ran, or a
    /// script that stalled before acting would pass.
    /// </summary>
    private void CmdExpectNoVerb(string[] a)
    {
        if (a.Length == 0) { CliMode.Emit("error: expect-no-verb <verb-id>"); return; }
        var n = _game.CliNarration;
        if (n == null) { CliMode.Emit("error: not in narration"); return; }

        var actual = n.CliLastExecutedVerbId();
        if (actual == null)
        {
            CliMode.Emit($"FAIL: expected some verb other than '{a[0]}' — no action has been executed yet");
            CliMode.HasFailedAssertion = true;
            return;
        }
        if (!string.Equals(actual, a[0], StringComparison.OrdinalIgnoreCase))
        {
            CliMode.Emit($"PASS: executed verb was '{actual}', not '{a[0]}'");
            return;
        }
        CliMode.Emit($"FAIL: verb '{a[0]}' was executed");
        CliMode.HasFailedAssertion = true;
    }

    private void CmdExpect(string[] a, bool expectPresent, bool legend = false)
    {
        if (a.Length == 0) { CliMode.Emit("error: expect <text>"); return; }
        string needle = string.Join(' ', a);

        var term = _game.CliTerminal;
        if (term == null) { CliMode.Emit("error: no terminal"); return; }

        // The narration map's legend names every symbol, so a glyph asserted on the map would always
        // be found in it: its cells are left out, unless asked for by `expect-legend`.
        bool skipLegend = !legend && _game.CurrentMode is GameMode.LocationInteraction or GameMode.GetUp
                          or GameMode.ChildhoodReminescence;
        var view = term.View;
        var sb = new StringBuilder();
        for (int y = 0; y < view.Height; y++)
        {
            for (int x = 0; x < view.Width; x++)
            {
                var cell = view[x, y];
                var c = cell.Character;
                if (skipLegend && Cathedral.Game.NarrationLegend.Holds(x, y, c, cell.TextColor, cell.BackgroundColor)) c = ' ';
                sb.Append(c == '\0' ? ' ' : c);
            }
            sb.Append('\n');
        }

        bool found = sb.ToString().Contains(needle, StringComparison.OrdinalIgnoreCase);
        if (found == expectPresent)
        {
            CliMode.Emit($"PASS: {(expectPresent ? "found" : "absent")} \"{needle}\"");
        }
        else
        {
            CliMode.HasFailedAssertion = true;
            CliMode.Emit($"FAIL: expected {(expectPresent ? "to find" : "NOT to find")} \"{needle}\"");
        }
    }

    private void CmdQuit()
    {
        // A narrowing flag that narrowed nothing fails the run. --start-area, --observe-only and
        // --goal-only all fall back silently when they match nothing (open where the factory did,
        // offer the whole scene, draw from every goal), which is right for a person poking at the
        // game and disastrous for a test: the script goes on to exercise something other than what it
        // was written for, and reports whatever THAT did. See DebugFlagAudit — this is not
        // hypothetical, it is how 59 verb tests came to pass without ever running their verb.
        foreach (var miss in Cathedral.Game.DebugFlagAudit.Misses)
        {
            // A script may declare a miss expected — see `allow-flag-miss`. Some tests are about an
            // absence, and for those the miss IS the result.
            if (_allowedFlagMisses.Any(f => miss.StartsWith(f, StringComparison.OrdinalIgnoreCase)))
            {
                CliMode.Emit($"ok (expected): {miss}");
                continue;
            }
            CliMode.Emit($"FAIL: {miss} — the script did not test what it names");
            CliMode.HasFailedAssertion = true;
        }

        CliMode.Emit(CliMode.HasFailedAssertion ? "quitting (assertions FAILED)" : "quitting (all assertions passed)");
        _game.CliRequestClose();
    }

    private static void Report(string? error, string okMessage)
        => CliMode.Emit(error == null ? $"ok: {okMessage}" : $"error: {error}");
}
