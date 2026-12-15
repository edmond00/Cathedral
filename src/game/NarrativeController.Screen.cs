using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Audio;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Preview;
using Cathedral.Game.Narrative.Tree;
using Cathedral.Game.Npc;
using Cathedral.Game.Scene;
using Cathedral.Game.Scene.Building;
using Cathedral.Game.Scene.Verbs;
using OpenTK.Mathematics;

namespace Cathedral.Game;

// The screen: what is drawn each tick, what the pointer is over, and what a click does.
public partial class NarrativeController
{
    // The pointer, and what it is over.
    private int _lastMouseX, _lastMouseY;
    private MapSymbol? _hovered;
    private bool _mapLabelShown;

    // Buttons of the boxes drawn over the map, as last rendered (Width 0: not shown this frame).
    private (int X, int Y, int Width) _previewContinueRegion;
    private bool _previewContinueHovered;
    private string _lastPreviewText = "";
    private (int X, int Y, int Width) _resultContinueRegion;
    private bool _resultContinueHovered;
    // The out-of-points box: its buttons as last drawn (the way out first, then a member each), and
    // the one under the pointer.
    private readonly List<(int X, int Y, int Width)> _spentRegions = new();
    private int _spentHovered = -1;
    private bool _diceButtonHovered;

    // Read once a frame, for every symbol's state.
    private Confrontation? _frameConfrontation;
    // The members somebody confronts, this frame: while there is one, only they answer.
    private HashSet<PartyMember> _frameConfronted = new();
    /// <summary>The areas the played member may walk to by known ways, each with how many steps away; where they stand is 0.</summary>
    private Dictionary<Guid, int> _frameReach = new();
    /// <summary>The unobserved ways drawn on their lines: the end each is looked at from, and its observation object there.</summary>
    private readonly Dictionary<string, (Area From, NarrativeAnchor Anchor)> _frameWays = new();
    /// <summary>The same for every way drawn on a line, looked at already or not: what the ways of an area are paired among.</summary>
    private readonly Dictionary<string, (Area From, NarrativeAnchor Anchor)> _frameSides = new();

    /// <summary>
    /// Whether something holds the screen: a mind at work, a text being read, a roll, the hours
    /// passing, somebody walking, a result. Nothing on the map answers a click meanwhile.
    /// </summary>
    private bool Busy => _error != null || _loading != null || _previewSession.IsActive || _dice.IsVisible
                      || _timeBox.IsVisible || _walk != null || _result != null || _sceneOpen != null
                      || _shift != null || _routinePlay != null;

    // ── Each tick ────────────────────────────────────────────────────────────

    /// <summary>Called at 10 Hz by the game controller.</summary>
    public void Update()
    {
        // The party changes under the narration — somebody recruited by a conversation, somebody
        // dead of a wound — and nothing tells it so.
        if (SyncRoster()) ReconcileTrees();
        SettleSpent();
        SettleScene();
        // A press kept on the pan pad keeps the map moving.
        _map.Hold(!Busy && !OutOfPoints && !_core.VirtualPointerOnly
                  && _core.MouseState.IsButtonDown(OpenTK.Windowing.GraphicsLibraryFramework.MouseButton.Left));
        RenderPanel();
        UpdateMapLabel();
    }

    private void RenderPanel()
    {
        // The childhood is played in the dark: nothing of the screen but the memory and its tree.
        _ui.Blackout = Remembering;
        _ui.Clear();
        // The childhood's one card stays where it is: its avatar on the middle of the screen.
        _map.Pinned = Remembering;
        _map.PictureOnly = Remembering;

        // The dice-roll music plays only while the dice are tumbling.
        if (_ambianceEngine != null)
        {
            var desired = _dice.IsVisible && _dice.IsRolling ? MusicFilter.DiceRoll
                        : _loading != null                    ? MusicFilter.Loading
                        : MusicFilter.None;
            if (_ambianceEngine.ActiveFilter != desired) _ambianceEngine.SetFilter(desired);
            // While somebody confronts a member the place's music is its standoff: the same place,
            // held tense. Asked for every tick and acted on when it changes.
            _ambianceEngine.SetConfronted(Exploring && ConfrontedMinds.Count > 0);
        }

        _ui.RenderHeader(_active.DisplayName, Mind.Noetic, _active.MaxNoeticPoints,
            showNoeticPoints: !InOpeningPhase, trespassing: Exploring ? IsTrespassing : null);

        if (_error != null)
        {
            _ui.ShowError(_error);
            _ui.RenderStatusBar(SceneInfoLine());
            return;
        }

        AdvanceWalk();
        AdvanceShift();
        AdvanceRoutine();
        // A card's picture is drawn once the scene box has shown it whole, when the box opens at all.
        _map.StripShown = SceneOpensBySelf ? StripShown : null;
        _overlay.Frame = BuildFrame();
        _map.HoverCard = Busy || SpentBoxUp ? null : _hoveredCard;
        // The way pointed at — by its symbol, by a node of its tree, or along its line — is lit whole.
        // Only a way that answers: a symbol a click would observe, or the tree of an observed one.
        _map.LitWay = Busy ? null : _hovered switch
        {
            WaySymbol way when IsEnabled(way) => way.Key,
            NodeSymbol { Node: var over } => WayKeyOf(over.ElementNode),
            // What a node of a way's tree offers lights the way too: the light runs from it down
            // the branch and the trunk, through the root to where the line leaves the card, and on.
            StubSymbol stub => WayKeyOf(stub.Element.ElementNode),
            MeansSymbol means => WayKeyOf(means.Thought.ElementNode),
            ToolSymbol tool => WayKeyOf(tool.Act.ElementNode),
            ContentSymbol content => WayKeyOf(content.Container.ElementNode),
            KnotSymbol knot => WayKeyOf(knot.Root),
            _ => null,
        };

        // A walk to another area waits for the tree that stood here to go back into its base, and
        // the tree there grows once the member stands in it.
        _overlay.HoldTree = _walk != null || _shift != null || _routinePlay != null || _pendingRoutine != null;
        // The tree grows while the map has the screen, and waits under any box held over it — but
        // goes back in while a walk waits for it.
        _overlay.GrowthPaused = (Busy || _dice.IsVisible || _timeBox.IsVisible || _walk != null
                                 || _previewSession.IsActive || _loading != null)
                                && !((_walk != null || _shift is { Passing: false } || _routinePlay is { Started: false }) && _overlay.Withering);

        // The map is always what is drawn; everything else is a box over it.
        if (_walk is { } walk)
        {
            var step = walk.Steps[walk.Shown];
            _ui.RenderMap(_map, _scene, step.Here, Period, _overlay, (step.X, step.Y), WalkWithheld());
        }
        else
            _ui.RenderMap(_map, _scene, _pov.Where, Period, _overlay);
        // The legend lies on the map while the map is what is read: under a box, or while the reading
        // box at the foot holds what the pointer is over, it is not drawn at all. Nor in the
        // childhood, whose screen is the first a player meets and is kept to the memory alone.
        bool covered = Remembering || _dice.IsVisible || _timeBox.IsVisible || _previewSession.IsActive || _loading != null
                       || _result != null || _sceneOpen != null || SpentBoxUp
                       || (_hovered is SceneSymbol && SceneHere() != null)
                       || (_hovered is NodeSymbol { Node: var read } && ReadingOf(read) != null);
        _ui.RenderLegend(covered);
        // A tick as the tree's cells grow.
        if (_overlay.TakeTick()) _ambianceEngine?.PlaySoundEffect(SoundEffectType.GlyphTick);

        _previewContinueRegion = default;
        _resultContinueRegion  = default;
        _sceneOpenRegion       = default;
        _spentRegions.Clear();

        if (_dice.IsVisible)
        {
            _dice.Advance();
            _ui.RenderDiceComponent(_dice, _diceButtonHovered);
            _ui.RenderStatusBar(_dice.IsRolling ? Config.LoadingMessages.RollingDice
                : _dice.IsCurrentlySuccess ? "Success! Click Continue to see the outcome"
                                           : "Failed! Click Continue to see the outcome");
            return;
        }

        if (_timeBox.IsVisible)
        {
            _timeBox.Advance();
            // The hours passed for nothing go by themselves: nothing to read, nothing to press.
            if (_timeBox.AutoCloseDue) OnTimePassageContinue();
            else
            {
                _ui.RenderTimePassage(_timeBox);
                _ui.RenderStatusBar(_timeBox.IsChoosing ? "Choose the hour to wait until"
                                  : _timeBox.IsAnimating || _timeBox.AutoClose ? "Time passes..." : "Click Continue");
                return;
            }
        }

        if (_shift != null)
        {
            _ui.RenderStatusBar("Time passes...");
            return;
        }

        if (_walk != null)
        {
            _ui.RenderStatusBar(_walk.Status);
            return;
        }

        if (_routinePlay != null)
        {
            _ui.RenderStatusBar("Setting out...");
            return;
        }

        // The text being written, gated by CONTINUE: for the whole life of the preview session.
        if (_previewSession.IsActive)
        {
            var snap = _previewSession.Snapshot();
            // The glyph tick while a picture appears; the hover tick whenever new text streams in
            // (typewriter feedback) — not both at once, which is a clatter.
            TickScenePicture(snap);
            if (snap.DisplayText != _lastPreviewText)
            {
                if (snap.Picture is not { Revealed: false }) PlayHoverSound();
                _lastPreviewText = snap.DisplayText;
            }
            var region = _ui.RenderPreviewBox(snap, _previewContinueHovered);
            _previewContinueRegion = region.Present ? (region.X, region.Y, region.Width) : default;
            _ui.RenderWaitingStatus(_loading ?? "");
            return;
        }
        _lastPreviewText = "";

        if (_loading != null)
        {
            _ui.DimContent();
            _ui.RenderCenterProgressBar();
            _ui.RenderWaitingStatus(_loading);
            return;
        }

        if (_result != null)
        {
            _resultContinueRegion = _ui.RenderResultBox(_result.Succeeded, _result.Title, _result.Act, _result.Chips, _resultContinueHovered);
            _ui.RenderStatusBar("Click Continue");
            return;
        }

        // The scene opened again from its eye, until its CONTINUE.
        if (_sceneOpen is { } open)
        {
            RenderSceneOpen(open);
            _ui.RenderStatusBar("Click Continue");
            return;
        }

        // The last point is spent: the box says what that means and holds the only ways on.
        if (SpentBoxUp)
        {
            var (message, buttons) = SpentNotice();
            _spentRegions.AddRange(_ui.RenderSpentBox(" NO NOETIC POINT LEFT ", message, buttons, _spentHovered));
            _ui.RenderStatusBar(SceneInfoLine());
            return;
        }

        // Idle: what the pointer is over is read again — the scene's text, on its eye before the
        // name of where the member stands.
        if (_hovered is SceneSymbol && SceneHere() is { } told)
            _ui.RenderReadingBox(PreviewTitles.For(told.Mind), told.Text);
        else if (_hovered is NodeSymbol { Node: var node } && ReadingOf(node) is { } reading)
            _ui.RenderReadingBox(reading.Title, reading.Text, node.Block?.OutcomeReports ?? node.Dialogue?.Reports, reading.Odds);
        _ui.RenderStatusBar(SceneInfoLine());
    }

    /// <summary>
    /// The map alone, as a menu opened from the narration lies over it (<see cref="MapBackdrop"/>):
    /// header, map and footer, with no box, no label and nothing lit under the pointer.
    /// </summary>
    public void RenderBackdrop()
    {
        HideMapLabel();
        _ui.Blackout = Remembering;
        _ui.Clear();
        _ui.RenderHeader(_active.DisplayName, Mind.Noetic, _active.MaxNoeticPoints,
            showNoeticPoints: !InOpeningPhase, trespassing: Exploring ? IsTrespassing : null);
        var hovered = _hovered;
        _hovered = null;
        _overlay.Frame = BuildFrame();
        _hovered = hovered;
        _map.LitWay = null;
        _ui.RenderMap(_map, _scene, _pov.Where, Period, _overlay);
        _ui.RenderStatusBar(SceneInfoLine());
    }

    /// <summary>The footer while nothing is happening: "Biome — area | hour".</summary>
    private string SceneInfoLine()
    {
        string biome = _worldContext.DisplayName;
        string where = $"{_pov.Where.DisplayName}  |  {Period}";
        return biome.Length > 0 ? $"{biome}  —  {where}" : where;
    }

    /// <summary>
    /// What the out-of-points box says and offers: why nothing else answers, the way out — LEAVE,
    /// or RUNAWAY from whoever confronts the member — and each companion who still has a point,
    /// to be played instead.
    /// </summary>
    private (string Message, List<string> Buttons) SpentNotice()
    {
        var others = MembersWithPoints;
        // A notice of the screen's, not a text a mind wrote: one short line in the played member's
        // voice, naming the rule. Longer, it read as one more inner thought to be weighed.
        string message = ConfrontationOf(Mind) is { } confrontation
            ? $"I am out of ideas, and {NpcLabelResolver.ShortLabel(confrontation.Npc)} stands in my way: no noetic point left. I can only run."
            : "I am out of ideas here: no noetic point left. Time to leave.";
        if (others.Count > 0)
            message += others.Count == 1 ? $" But {others[0].DisplayName} can still act." : " But the others can still act.";

        // The way out under its own name: what the glyph at the map's edge is called.
        var buttons = new List<string> { ExitLabel };
        buttons.AddRange(others.Select(m => $"PLAY {m.DisplayName.ToUpperInvariant()}"));
        return (message, buttons);
    }

    /// <summary>A press on one of that box's buttons: the way out, or the member to play.</summary>
    private void ClickSpent(int button)
    {
        PlayClickSound();
        _spentHovered = -1;
        if (button == 0) { OnExitClicked(); return; }
        var others = MembersWithPoints;
        if (button - 1 < others.Count) Switch(others[button - 1]);
    }

    // ── What the map shows ───────────────────────────────────────────────────

    /// <summary>
    /// Whether the childhood is coming back: every memory is a scene of its own, played on one card
    /// whose tree stands from the first memory to the last (<see cref="MemoryCard"/>).
    /// </summary>
    private bool Remembering => _scene.Phase == NarrationPhase.ChildhoodReminescence;

    /// <summary>
    /// Whether the eye stands before the name of where the member played stands: once a scene was
    /// told there. Not in the childhood, whose card is its picture and has no name to stand before.
    /// </summary>
    private bool EyeShown => !Remembering && SceneHere() != null;

    /// <summary>What the memories' card is kept under on the map, whichever memory's area it shows.</summary>
    private static readonly Guid MemoryCard = Guid.NewGuid();

    /// <summary>Reads off the game everything the overlay draws this frame.</summary>
    private MapFrame BuildFrame()
    {
        _frameConfrontation = ConfrontationOf(Mind);
        _frameConfronted = ConfrontedMinds.Select(m => m.Member).ToHashSet();
        _frameReach = Reach(Mind).ToDictionary(r => r.Key.Id, r => r.Value.Count);
        _frameReach[_pov.Where.Id] = 0;

        var frame = new MapFrame
        {
            Active       = _active,
            Here         = _pov.Where,
            HereKey      = Remembering ? MemoryCard : null,
            TipsAllRound = Remembering,
            Now          = Period,
            Hovered      = Busy ? null : _hovered,
            // "Myself" is drawn as the protagonist is everywhere else.
            ElementGlyph = node => node.Element is Scene.GetUp.SelfPointOfInterest ? Config.GlyphSphere.ProtagonistChar
                                                                                    : ElementKinds.Glyph(KindOf(node)),
            IsHostile    = node => KindOf(node) == ElementKind.Hostile,
            Bygone       = Bygone,
            Contents     = ContentsOf,
            Stubs        = StubsOf,
            Means        = MeansOf,
            Tools        = ToolsOf,
            Enabled      = symbol => !Busy && IsEnabled(symbol),
            Exit         = Exploring,
            AreaRoots    = AreaRoots,
        };

        var cards = new Dictionary<Guid, CardFrame>();
        CardFrame Card(Area area)
        {
            if (!cards.TryGetValue(area.Id, out var card))
            {
                cards[area.Id] = card = new CardFrame { Area = area };
                frame.Cards.Add(card);
            }
            return card;
        }

        // Where everybody stands, the one played first. Whoever is walking is on the way, not on a card.
        var walking = _walk?.Walkers ?? Array.Empty<PartyMember>();
        foreach (var mind in _minds.Values.OrderBy(m => ReferenceEquals(m, Mind) ? 0 : 1))
            if (!walking.Contains(mind.Member))
                Card(mind.Pov.Where).Tokens.Add(mind.Member);

        // The eye before the name of where the member played stands, once a scene was told there.
        if (EyeShown) Card(_pov.Where).Scene = true;
        // The hours the area is known at, at the foot of its card: the hour it is among them.
        if (Exploring)
        {
            var hours = Card(_pov.Where).Hours;
            hours.AddRange(_scene.KnownHoursOf(_pov.Where));
            if (!hours.Contains(Period)) { hours.Add(Period); hours.Sort(); }
            // The routines learned here, each on the card of the area it is played in.
            foreach (var routine in RoutinesHere)
                if (routine.FindArea(_scene) is { } at)
                    Card(at).Routines.Add(routine);
        }

        // The ways, each on its line: its tree once observed, its symbol before. Which end each is
        // looked at from is read first, for every way: the ways of an area are paired with the
        // minds together.
        _frameWays.Clear();
        _frameSides.Clear();
        foreach (var (a, b, key, connector) in AreaVisits.AllLinks(_scene))
        {
            if (a.Id == b.Id || connector is LandscapePointOfInterest || !_map.DrawsWay(_scene, key)) continue;
            var root = WayRoot(Mind, key);
            if (WaySide(a, b, connector) is { } side)
            {
                _frameSides[key] = side;
                if (root == null) _frameWays[key] = side;
            }
            else if (root == null) continue;
            if (root != null && Locate(root) == null) continue;
            var way = new WayFrame
            {
                Key   = key,
                Root  = root,
                // What a way turned out to be is its symbol once it is known: seen or gone by.
                Glyph = connector != null && (_scene.SeenLinks.Contains(key) || _scene.TakenLinks.Contains(key))
                            ? LocationMap.KindLetter(connector) : Config.Symbols.MapWay,
                From  = root?.SeenFrom,
                LookedFrom = root == null && _frameWays.TryGetValue(key, out var looked) ? looked.From : null,
                // Its tree is the tree of the area it leaves where the member stands.
                Here  = root != null ? Locate(root) is { } seen && seen.Where.Id == _pov.Where.Id
                                     : _frameWays.TryGetValue(key, out var end) && end.From.Id == _pov.Where.Id,
            };
            way.Strays.AddRange(Mind.WayStrays.Where(s => s.Way == key).Select(s => s.Node));
            frame.Ways.Add(way);
        }

        // What is not yet observed, in every area, each thing with the mind that would look at it:
        // what stands in a place nobody has been to is shown too, and answers no click until a
        // known way leads there. What a mind turned from stays, spent.
        foreach (var area in _scene.AllAreas)
        {
            var tray = Card(area).Tray;
            foreach (var (anchor, kind, known) in Unobserved(area))
                tray.Add(RefusedLook(area, anchor) is { } turned
                    ? new TraySymbol(area, kind, anchor, known, turned, Spent: true)
                    : new TraySymbol(area, kind, anchor, known, LookOf(area, anchor)?.Mind));
        }

        // Only the tree of where the member stands is drawn: the others are not shown, and are
        // found again by walking there. The childhood's one tree is drawn whole on the memory's
        // card: what was observed of a memory that has closed is of a scene that is gone.
        foreach (var root in Mind.Roots)
            if (Remembering) Card(_pov.Where).Roots.Add(root);
            else if (WayKeyOf(root) == null && Locate(root) is { } at && at.Where.Id == _pov.Where.Id)
                Card(at.Where).Roots.Add(root);
        foreach (var (area, refusal) in Mind.Strays)
            if (Remembering) Card(_pov.Where).Strays.Add(refusal);
            else if (area.Id == _pov.Where.Id) Card(area).Strays.Add(refusal);
        foreach (var card in frame.Cards)
            card.Folded = Mind.FoldedAreas.Contains(card.Area.Id);

        // A confrontation is framed where it stands, and whoever confronts beats with the frame:
        // their tree's root once looked at, else their symbol in the tray.
        frame.BeatLit = Environment.TickCount64 / Config.NarrativeUI.ConfrontationBeatMs % 2 == 0;
        foreach (var mind in ConfrontedMinds)
        {
            if (ConfrontationOf(mind) is not { } confrontation) continue;
            var card = Card(mind.Pov.Where);
            card.Confronted = true;
            foreach (var root in card.Roots.Where(r => Locate(r) is { } at && IsConfronter(at.Anchor, confrontation)))
                frame.Confronters.Add(new NodeSymbol(root));
            foreach (var tray in card.Tray)
                if (IsConfronter(tray.Anchor, confrontation))
                    frame.Confronters.Add(tray);
        }

        return frame;
    }

    /// <summary>The kind an observed element is of, as the played member sees it now. A thing out of sight is a thing.</summary>
    private ElementKind KindOf(ThoughtNode element) => element.Element switch
    {
        SceneNpc npc => ElementKinds.IsHostile(npc, _active) ? ElementKind.Hostile : ElementKind.Person,
        SleepingNpcPointOfInterest asleep => ElementKinds.IsHostile(asleep.Sleeper, _active) ? ElementKind.Hostile : ElementKind.Person,
        Cathedral.Game.Scene.GetUp.SelfPointOfInterest => ElementKind.Person,
        LandscapePointOfInterest => ElementKind.Thing,
        Area or ConnectorPointOfInterest => ElementKind.Way,
        _ => ElementKind.Thing,
    };

    /// <summary>
    /// Whether the played member can get to where a waiting act is done: there already, or by ways
    /// the party knows while nobody holds them where they stand.
    /// </summary>
    private bool CanReachAct(ThoughtNode act)
        => LocateAct(act) is { } target
        && (target.Where.Id == _pov.Where.Id || (_frameConfrontation == null && _frameReach.ContainsKey(target.Where.Id)));

    /// <summary>
    /// Whether a click on <paramref name="symbol"/> would act now.
    ///
    /// <para>Looking, thinking, asking a means, reaching for an implement and rolling an act each
    /// cost a point: they are withheld without one, and with none left the member is out of points
    /// (<see cref="OutOfPoints"/>). Looking and acting need the member there, and are
    /// withheld where no known way leads. Confronted, a member cannot walk away: only what stands
    /// in their own area answers. A thing a mind turned from answers nothing for the rest of the
    /// visit.</para>
    /// </summary>
    private bool IsEnabled(MapSymbol symbol)
    {
        var confrontation = _frameConfrontation;
        // With the last point spent and nothing left to roll, only the way out and another member answer.
        if (OutOfPoints && symbol is not (ExitSymbol or TokenSymbol)) return false;
        // Somebody else is confronted: the member played waits, and only one of the confronted answers.
        if (_frameConfronted.Count > 0 && !_frameConfronted.Contains(_active) && symbol is not TokenSymbol) return false;
        // What an element folded away holds and offers is put away with it.
        if (symbol switch
            {
                NodeSymbol { Node: var under }       => FoldedAway(under),
                StubSymbol { Element: var of }       => FoldedAway(of, self: true),
                ContentSymbol { Container: var box } => FoldedAway(box, self: true),
                MeansSymbol { Thought: var thought } => FoldedAway(thought),
                ToolSymbol { Act: var beside }       => FoldedAway(beside),
                _ => false,
            }) return false;
        // What is looked at is looked at from where the member stands: what stands in another area,
        // visited or not, answers once they have walked there.
        bool Within(Area where) => where.Id == _pov.Where.Id;
        switch (symbol)
        {
            // Another member is played by a click on their token — one who can still do something:
            // a point to spend, or an act waiting to be rolled.
            // And, while somebody is confronted, one of those who are: the rest wait.
            case TokenSymbol token:
                return !ReferenceEquals(token.Member, _active)
                    && (!Exploring || (_minds.TryGetValue(token.Member, out var theirs) && CanStillAct(theirs)))
                    && (_frameConfronted.Count == 0 || _frameConfronted.Contains(token.Member));

            // An observed element: a click folds its tree away, or brings it back.
            case NodeSymbol { Node: { Kind: ThoughtNodeKind.Element } element }:
                return CanFold(element);

            // A thing in the tray: looked at by the mind on its symbol, unless one turned from it.
            case TraySymbol tray:
                return HasPoint && !tray.Spent && (tray.Mind ?? _cliMind) != null && Within(tray.Area);

            case ContentSymbol content:
                return HasPoint && Locate(content.Container) is { } held && ContentAt(content) is { } part
                    && RefusedLook(held.Where, part) == null && (LookOf(content.Container, part)?.Mind ?? _cliMind) != null && Within(held.Where);

            // A way is a root tip of the tree of where the member stands: only the ways leaving
            // that area are offered. On its line it is the concrete way and answers nothing.
            case WaySymbol way:
                return HasPoint && _frameWays.TryGetValue(way.Key, out var side) && side.From.Id == _pov.Where.Id
                    && RefusedLook(side.From, side.Anchor) == null && (LookOf(side.From, side.Anchor)?.Mind ?? _cliMind) != null && Within(side.From);

            case ExitSymbol:
                return Exploring;

            // The root of an area's tree: a click folds the whole of it away, or brings it back.
            case RootSymbol:
                return AreaRoots;

            // The eye before the name: the scene told where the member stands, opened again. Free.
            case SceneSymbol scene:
                return scene.Area.Id == _pov.Where.Id && EyeShown && CanOpenScene;

            // An hour the area is known at: the time passes to it, for nothing.
            case PeriodSymbol hour:
                return hour.Area.Id == _pov.Where.Id && CanPassTimeTo(hour.Period);

            // A routine of the place: played from wherever the member stands, the walk being part of it.
            case RoutineSymbol routine:
                return CanPlayRoutine(routine.Routine);

            case StubSymbol { Kind: StubKind.Think } think:
                return HasPoint && Locate(think.Element) is { } thought
                    && (confrontation == null || thought.Where.Id == _pov.Where.Id);

            case StubSymbol { Kind: StubKind.Speak, Listener: { } listener } speak:
                return Mind.Noetic > 0 && confrontation == null && Locate(speak.Element) != null
                    && WithinSpeech().Contains(listener);

            // A means is asked from anywhere: taking an act on is a thought, not the act.
            case MeansSymbol means:
                return HasPoint && ActOf(means.Thought) is { } meant
                    && (confrontation == null || meant.Where.Id == _pov.Where.Id);

            // The roll costs a point. An act that cannot be done bare-handed is not carried out
            // without an implement: reaching for one is then the only way on.
            case NodeSymbol { Node: { IsWaitingAct: true } act }:
                return HasPoint && !act.Action!.NeedsTool && CanReachAct(act);

            // Reaching for an implement costs a point, whether it serves or not.
            case ToolSymbol { Act: { IsWaitingAct: true } act }:
                return HasPoint && CanReachAct(act);
        }
        return false;
    }

    /// <summary>What a content symbol stands for now: the thing of that place among what its container holds.</summary>
    private NarrativeAnchor? ContentAt(ContentSymbol content)
        => ContentsOf(content.Container) is var held && content.Index < held.Count ? held[content.Index] : null;

    // ── Names and texts ──────────────────────────────────────────────────────

    /// <summary>
    /// What an element is called in a label: a person by role until introduced, a way by where it
    /// leads, anything else as a sentence names it — "the cart trail", never the title "Cart Trail".
    /// </summary>
    private string NameOf(NarrativeAnchor anchor) => anchor switch
    {
        SyntheticNpcObservationObject npc => NpcLabelResolver.ShortLabel(npc.SceneNpc.Entity),
        SyntheticAreaObservationObject area => $"the way to {NeutralNarration.AreaPhrase(area.Area.DisplayName)}",
        // A sleeper is named as anybody is: by role until introduced.
        SyntheticObservationObject { PointOfInterest: SleepingNpcPointOfInterest asleep } => asleep.Label(_active),
        SyntheticObservationObject { PointOfInterest: var poi } when IsOfMyself(poi) => poi.DisplayName.ToLowerInvariant(),
        ObservationObject obs => NeutralNarration.ThingPhrase(obs.NeutralName),
        _ => NeutralNarration.ThingPhrase(anchor.DisplayName),
    };

    /// <summary>
    /// "Myself", and what it holds in the two opening phases — a fragment of a memory, a facet of
    /// exhaustion: named as they are, not as things of a place ("myself", "aching legs", "a scream").
    /// </summary>
    private static bool IsOfMyself(Element? element)
        => element is Cathedral.Game.Scene.GetUp.SelfPointOfInterest || Cathedral.Game.Scene.GetUp.SelfPointOfInterest.Holds(element);

    private string NameOf(ThoughtNode element) => element.Element switch
    {
        SceneNpc npc => NpcLabelResolver.ShortLabel(npc.Entity),
        SleepingNpcPointOfInterest asleep => asleep.Label(_active),
        // A way is named from the end it is now seen from.
        Area or ConnectorPointOfInterest when Locate(element) is { } at => NameOf(at.Anchor),
        Area area    => $"the way to {NeutralNarration.AreaPhrase(area.DisplayName)}",
        ItemElement item => NeutralNarration.ItemPhrase(item.Item.DisplayName),
        { } own when IsOfMyself(own) => own.DisplayName.ToLowerInvariant(),
        { } other    => NeutralNarration.ThingPhrase(other.DisplayName),
        null         => "",
    };

    /// <summary>What a symbol says of itself under the pointer.</summary>
    private LocationMap.HoverLabel? LabelFor(MapSymbol symbol)
    {
        bool enabled = !Busy && IsEnabled(symbol);
        return symbol switch
        {
            // What stands where no known way leads is told, and cannot be looked at from here.
            TraySymbol tray when Exploring && !_frameReach.ContainsKey(tray.Area.Id)
                                            => new("no known way there", false),
            // What stands in another area is looked at from there: the member walks there first.
            TraySymbol tray when Exploring && tray.Area.Id != _pov.Where.Id
                                            => new("go there to look", false),
            // In the get-up what "myself" holds is a sensation, unnamed until it is looked at.
            TraySymbol tray when !ShortLabels && IsOfMyself(ElementKinds.ElementOf(tray.Anchor))
                                            => new(ByLook($"observe · {HoldingHere ?? "a memory"}", tray.Spent ? (tray.Mind, null) : (null, tray.Mind)), enabled),
            // A thing is named once it is known, and by its kind before; the mind that would look
            // at it is named with it — or the one that turned from it, or that there is none.
            // Exploring, a symbol says only the mind it would ask, known or not: the symbol itself
            // says what kind of thing it is and what a click does.
            TraySymbol { Spent: true } tray when ShortLabels => new($"{tray.Mind?.DisplayName} · refused", false),
            TraySymbol { Mind: null } when ShortLabels       => new(NoMindLooks, false),
            TraySymbol tray when ShortLabels                 => new(tray.Mind!.DisplayName, enabled),
            TraySymbol { Spent: true } tray => new($"{TrayName(tray)} · {tray.Mind?.DisplayName} turned from it", false),
            TraySymbol { Mind: null } tray  => new($"{TrayName(tray)} · {NoMindLooks}", false),
            TraySymbol { Known: false } tray => new($"observe · {ElementKinds.Word(tray.Kind)} · {tray.Mind!.DisplayName}", enabled),
            TraySymbol tray                 => new($"observe {NameOf(tray.Anchor)} · {tray.Mind!.DisplayName}", enabled),
            // Nothing a container holds is named before it is looked at — a memory, a sensation,
            // something in a chest — but the mind that would look at it is.
            ContentSymbol content           => new(ByLook(ContentLabel(content.Container),
                                                   Locate(content.Container) is { } box && ContentAt(content) is { } part
                                                       ? (RefusedLook(box.Where, part), LookOf(content.Container, part)?.Mind) : (null, null)), enabled),
            WaySymbol way                   => new(WayLabel(way), enabled),
            ExitSymbol                      => new(ExitLabel, enabled),
            TokenSymbol token when ReferenceEquals(token.Member, _active) => new(token.Member.DisplayName, enabled),
            TokenSymbol token when Exploring && _minds.TryGetValue(token.Member, out var theirs) && theirs.Noetic <= 0
                                            => new($"{token.Member.DisplayName} · no noetic point left", false),
            TokenSymbol token when _frameConfronted.Count > 0 && !_frameConfronted.Contains(token.Member)
                                            => new($"{token.Member.DisplayName} · waits: confrontation", false),
            TokenSymbol token               => new($"play {token.Member.DisplayName}", enabled),
            StubSymbol { Kind: StubKind.Think } stub when ShortLabels => new(stub.Mind.DisplayName, enabled),
            StubSymbol stub when ShortLabels  => new($"{stub.Mind.DisplayName} · to {stub.Listener?.DisplayName}", enabled),
            StubSymbol { Kind: StubKind.Think } stub => new($"think about {NameOf(stub.Element)} · {stub.Mind.DisplayName}", enabled),
            StubSymbol stub                 => new($"speak of {NameOf(stub.Element)} to {stub.Listener?.DisplayName} · {stub.Mind.DisplayName}", enabled),
            MeansSymbol means               => new(ShortLabels ? means.Mind.DisplayName : $"carry it out · {means.Mind.DisplayName}", enabled),
            ToolSymbol tool                 => new(ShortLabels ? tool.Item.DisplayName : $"do it with {tool.Item.WithArticle()}", enabled),
            // The root of an area's tree says what a click on it does to the whole of it.
            SceneSymbol                     => new("look again", enabled),
            PeriodSymbol hour when hour.Period == Period => new($"it is {hour.Period.Label().ToLowerInvariant()}", false),
            PeriodSymbol hour               => new($"wait until {hour.Period.Label().ToLowerInvariant()}", enabled),
            RoutineSymbol routine           => new(RoutineLabel(routine.Routine), enabled),
            RootSymbol root                 => new(Mind.FoldedAreas.Contains(root.Area.Id) ? "unfold all" : "fold all", enabled),
            // An observed element says what a click on it does to its tree.
            NodeSymbol { Node: { Kind: ThoughtNodeKind.Element } element } when CanFold(element)
                                            => new($"{NameOf(element)} · {(element.Folded ? "unfold" : "fold")}", enabled),
            NodeSymbol { Node: var node }   => new(LabelOf(node), enabled),
            // A knot on the frame names what was observed there; it lights that branch and answers no click.
            KnotSymbol knot                 => new(NameOf(knot.Root), false),
            _ => null,
        };
    }

    /// <summary>
    /// What a symbol of something <paramref name="container"/> holds says under the pointer. Nothing
    /// held is named before it is looked at: what "myself" holds is "a memory" or "a sensation"
    /// (<see cref="Scene.GetUp.SelfPointOfInterest.Holding"/>) whatever it hangs from, and what a
    /// chest or a body holds is something in it.
    /// </summary>
    private string ContentLabel(ThoughtNode container)
    {
        bool ofMyself = ContentsOf(container).Any(p => Cathedral.Game.Scene.GetUp.SelfPointOfInterest.Holds(ElementKinds.ElementOf(p)));
        string? holding = ofMyself ? HoldingHere : null;
        return holding != null ? $"observe · {holding}" : $"observe · something in {NameOf(container)}";
    }

    /// <summary>What "myself" holds where the member stands is called before it is looked at: "a memory", "a sensation".</summary>
    private string? HoldingHere
        => _pov.Where.PointsOfInterest.OfType<Cathedral.Game.Scene.GetUp.SelfPointOfInterest>().FirstOrDefault()?.Holding;

    /// <summary>An unobserved way under the pointer: named once seen or gone by, a way and no more before.</summary>
    private string WayLabel(WaySymbol way)
    {
        if (!_frameWays.TryGetValue(way.Key, out var side)) return "a way";
        if (!_frameReach.ContainsKey(side.From.Id)) return Exploring ? "no known way there" : "a way · no known way there";
        bool known = ElementMemory.IsKnown(_scene, side.From, side.Anchor, _active);
        return ByLook(known ? $"observe {NameOf(side.Anchor)}" : "observe · an unknown way",
                      (RefusedLook(side.From, side.Anchor), LookOf(side.From, side.Anchor)?.Mind));
    }

    private const string NoMindLooks = "no mind attends";

    /// <summary>A thing in the tray as its label names it: itself once known, its kind before.</summary>
    private string TrayName(TraySymbol tray) => tray.Known ? NameOf(tray.Anchor) : ElementKinds.Word(tray.Kind);

    /// <summary>
    /// A symbol says only the mind it would ask — its glyph says what a click does — while exploring
    /// and in the childhood. The get-up, the screen that teaches the clicks, keeps whole sentences.
    /// </summary>
    private bool ShortLabels => Exploring || Remembering;

    /// <summary>A look's label with who would look: the mind that turned from it, the mind on its symbol, or that there is none.</summary>
    private string ByLook(string label, (ModusMentis? Turned, ModusMentis? Paired) minds)
        => ShortLabels ? (minds.Turned != null ? $"{minds.Turned.DisplayName} · refused"
                        : minds.Paired != null ? minds.Paired.DisplayName
                        : NoMindLooks)
         : minds.Turned != null ? $"{label} · {minds.Turned.DisplayName} turned from it"
         : minds.Paired != null ? $"{label} · {minds.Paired.DisplayName}"
         : $"{label} · {NoMindLooks}";

    /// <summary>A card a click would walk the played member to, by ways the party knows.</summary>
    private bool CanWalkTo(Area card)
        => card.Id != _pov.Where.Id && IsAreaKnown(card) && _frameConfrontation == null && _frameReach.ContainsKey(card.Id);

    private string LabelOf(ThoughtNode node) => node.Kind switch
    {
        ThoughtNodeKind.Element => NameOf(node),
        ThoughtNodeKind.Act     => node.State switch
        {
            ActState.Waiting    => node.Action!.NeedsTool ? $"{node.Action.DisplayText} · not without an implement" : node.Action!.DisplayText,
            ActState.Done       => $"done · {node.Action!.DisplayText}",
            ActState.Refused    => $"refused · {node.Action!.DisplayText}",
            _                   => $"no longer possible · {node.Action!.DisplayText}",
        },
        ThoughtNodeKind.Thought => $"a thought · {node.Mind?.DisplayName}",
        ThoughtNodeKind.Refusal => $"a refusal · {node.Mind?.DisplayName}",
        ThoughtNodeKind.Success => "it worked",
        ThoughtNodeKind.Failure => "it failed",
        ThoughtNodeKind.Emotion => $"{node.Mind?.DisplayName}",
        ThoughtNodeKind.Speech  => $"said {node.Note}",
        ThoughtNodeKind.Dialogue when node.Dialogue is { } talk
                                => $"talked with {NpcLabelResolver.ShortLabel(talk.Npc, _active)} · {talk.EndingWord}",
        _ => "",
    };

    /// <summary>
    /// The text a node is read from again, with the mind that wrote it and its level; null for a
    /// node that carries none. An act is read with what it would be rolled with (<c>Odds</c>): the
    /// dice it would throw, one mark a die, and the sixes it needs.
    /// </summary>
    private (string Title, string Text, string? Odds)? ReadingOf(ThoughtNode node)
    {
        if (node.Kind == ThoughtNodeKind.Act && node.Action is { } action)
        {
            int dice = Math.Max(1, action.GetTotalModusMentisLevel(_active));
            string marks = new string(Config.Symbols.ModusMentisLevelIndicator, dice);
            string odds = action.IsAutomatic ? $"{action.DifficultyGlyph} cannot fail"
                        : action.DifficultyLevel > 0 ? $"{marks} {dice} {(dice == 1 ? "die" : "dice")} · {action.DifficultyGlyph} {action.DifficultyLevel} {(action.DifficultyLevel == 1 ? "six" : "sixes")} needed"
                        : $"{marks} {dice} {(dice == 1 ? "die" : "dice")}";
            return (PreviewTitles.For(action.ChainModusMentis), action.DisplayText, odds);
        }
        if (node.Kind == ThoughtNodeKind.Dialogue && node.Dialogue is { } talk)
        {
            // What the protagonist said, a reply a line; how it ended goes where an act's odds do,
            // in the reckoning's ink — it is the screen's word, not something anybody said.
            string said = talk.Replies.Count == 0 ? "Nothing was said."
                        : string.Join("\n", talk.Replies.Select(r => $"\"{r.Trim().Trim('"')}\""));
            return ($"CONVERSATION WITH {NpcLabelResolver.ShortLabel(talk.Npc, _active).ToUpper()}", said,
                    $"it came to: {talk.EndingWord}");
        }
        if (node.Block is { } block)
            return (block.ModusMentis is { } mind ? PreviewTitles.For(mind) : "", block.Text, null);
        return node.Note is { } note ? (NameOf(node).ToUpper(), note, null) : null;
    }

    /// <summary>
    /// The label above the pointer for what it is over on the map, while nothing sits over it.
    /// </summary>
    private void UpdateMapLabel()
    {
        var label = Busy ? null
                  : _map.LabelAt(_lastMouseX, _lastMouseY, tag => LabelFor((MapSymbol)tag),
                                 card => CanWalkTo(card) ? new($"walk to {NeutralNarration.AreaPhrase(card.DisplayName)}", true) : null);
        if (label == null && !_mapLabelShown) return;
        LocationMap.ShowLabel(_popup, label);
        _mapLabelShown = label != null;
    }

    /// <summary>
    /// Takes down the label the map put up, when one is up: called while another screen has the
    /// panel, which draws no map and would leave the last label following the pointer.
    /// </summary>
    public void HideMapLabel()
    {
        if (!_mapLabelShown) return;
        LocationMap.ShowLabel(_popup, null);
        _mapLabelShown = false;
    }

    // ── The pointer ──────────────────────────────────────────────────────────

    private static bool Over((int X, int Y, int Width) region, int x, int y)
        => region.Width > 0 && y == region.Y && x >= region.X && x < region.X + region.Width;

    /// <summary>The pointer moved, in terminal cells.</summary>
    public void OnMouseMove(int mouseX, int mouseY)
    {
        _lastMouseX = mouseX;
        _lastMouseY = mouseY;

        if (_dice.IsVisible)
        {
            if (_dice.IsRolling) return;
            Hover(ref _diceButtonHovered, Over(_dice.ContinueButtonRegion, mouseX, mouseY));
            _dice.HandleHumorHover(mouseX, mouseY);
            return;
        }
        if (_timeBox.IsVisible)
        {
            if (_timeBox.HandleHover(mouseX, mouseY)) PlayHoverSound();
            return;
        }

        Hover(ref _previewContinueHovered, Over(_previewContinueRegion, mouseX, mouseY));
        Hover(ref _resultContinueHovered, Over(_resultContinueRegion, mouseX, mouseY));
        Hover(ref _sceneOpenHovered, Over(_sceneOpenRegion, mouseX, mouseY));
        if (Busy) return;

        // The out-of-points box is modal: its buttons, and nothing of the map under it.
        if (SpentBoxUp)
        {
            int over = _spentRegions.FindIndex(r => Over(r, mouseX, mouseY));
            if (over != _spentHovered)
            {
                _spentHovered = over;
                if (over >= 0) PlayHoverSound();
            }
            _hovered = null;
            return;
        }

        // Over the legend the pointer is over nothing of the map it covers.
        bool onLegend = NarrationLegend.Under(mouseX, mouseY);
        if (_map.SetHover(onLegend ? -1 : mouseX, onLegend ? -1 : mouseY)) PlayHoverSound();
        var under = onLegend ? null : _map.IconAt(mouseX, mouseY) as MapSymbol;
        if (!Equals(under, _hovered))
        {
            _hovered = under;
            // The tick is for what answers the pointer: a click, or a text to read.
            if (under != null && (under is NodeSymbol { Node: var n } && !Bygone(n) || under is KnotSymbol || IsEnabled(under))) PlayHoverSound();
        }

        // A card a click would walk to is lit, and ticks as the pointer comes onto it. A symbol on
        // it is what the pointer is over then, not the card.
        var card = under == null && !onLegend && _map.AreaAt(mouseX, mouseY) is { } area && CanWalkTo(area) ? area.Id : (Guid?)null;
        if (card != _hoveredCard)
        {
            _hoveredCard = card;
            if (card != null) PlayHoverSound();
        }
    }

    // The card under the pointer that a click would walk to (see LocationMap.HoverCard).
    private Guid? _hoveredCard;

    private void Hover(ref bool state, bool over)
    {
        if (over == state) return;
        state = over;
        if (over) PlayHoverSound();
    }

    /// <summary>A click, in terminal cells.</summary>
    public void OnMouseClick(int mouseX, int mouseY)
    {
        if (_error != null) return;

        if (_dice.IsVisible)
        {
            if (_dice.IsRolling) return;
            if (Over(_dice.ContinueButtonRegion, mouseX, mouseY))
            {
                PlayClickSound();
                // A runaway's roll resolves the way out; any other, the act rolled.
                if (_runawayFrom != null) FinishRunaway();
                else OnDiceRollContinue();
            }
            else _dice.HandleHumorClick(mouseX, mouseY);
            return;
        }

        // The time box is modal: its period buttons while it asks, its Continue once the hours have passed.
        if (_timeBox.IsVisible)
        {
            if (_timeBox.IsOnContinue(mouseX, mouseY)) OnTimePassageContinue();
            else _timeBox.HandlePeriodClick(mouseX, mouseY);
            return;
        }

        // A click while somebody walks brings them there at once.
        if (_walk != null)
        {
            _walk.StepMs = 0;
            return;
        }

        // A picture still appearing: the press shows it whole.
        if (FinishScenePicture())
        {
            PlayClickSound();
            return;
        }

        if (Over(_previewContinueRegion, mouseX, mouseY))
        {
            PlayClickSound();
            _previewContinueHovered = false;
            _previewSession.TryContinue();
            return;
        }
        if (Over(_resultContinueRegion, mouseX, mouseY))
        {
            _resultContinueHovered = false;
            OnResultContinue();
            return;
        }
        if (Over(_sceneOpenRegion, mouseX, mouseY))
        {
            PlayClickSound();
            CloseScene();
            return;
        }
        if (Busy) return;

        // The out-of-points box takes every click: one of its buttons, or nothing.
        if (SpentBoxUp)
        {
            int button = _spentRegions.FindIndex(r => Over(r, mouseX, mouseY));
            if (button >= 0) ClickSpent(button);
            return;
        }

        // The legend covers the map's foot: a press on it reaches nothing beneath it.
        if (NarrationLegend.Under(mouseX, mouseY)) return;

        // The map's pan pad sits in the panel's top-right corner.
        if (_map.HandleClick(mouseX, mouseY))
        {
            PlayClickSound();
            return;
        }

        if (_map.IconAt(mouseX, mouseY) is MapSymbol symbol)
        {
            ClickSymbol(symbol);
            return;
        }

        // A card: walk there, where a known way leads and nobody holds the member where they stand.
        if (_map.AreaAt(mouseX, mouseY) is { } card && CanWalkTo(card))
        {
            PlayClickSound();
            WalkTo(card, then: () => { });
        }
    }

    /// <summary>
    /// A symbol was clicked. What is done, and by which mind, is said by the symbol: a thing to
    /// look at carries the mind that looks at it, a thought to have the mind that has it, a means
    /// the mind that would carry the act out, an implement the thing reached for. Nothing is asked
    /// after the click.
    /// </summary>
    private void ClickSymbol(MapSymbol symbol)
    {
        // A script may name the mind in place of the one paired (click observe X with <mm-id>).
        var named = _cliMind;
        bool answers = IsEnabled(symbol);
        _cliMind = null;
        if (!answers) return;
        PlayClickSound();
        _hovered = symbol;

        switch (symbol)
        {
            case TokenSymbol token:
                Switch(token.Member);
                break;

            case ExitSymbol:
                OnExitClicked();
                break;

            case TraySymbol tray when (named ?? tray.Mind) is { } mind:
                Look(new LookAsk(tray.Area, tray.Anchor, mind));
                break;

            case WaySymbol way when _frameWays.TryGetValue(way.Key, out var side)
                                    && (named ?? LookOf(side.From, side.Anchor)?.Mind) is { } mind:
                Look(new LookAsk(side.From, side.Anchor, mind, Way: way.Key));
                break;

            case ContentSymbol content when Locate(content.Container) is { } held && ContentAt(content) is { } part
                                            && (named ?? LookOf(content.Container, part)?.Mind) is { } mind:
                Look(new LookAsk(held.Where, part, mind, content.Container));
                break;

            case StubSymbol { Kind: StubKind.Think } stub:
                _loading = Config.LoadingMessages.ThinkingDeeply;
                _ = ThinkAsync(stub.Element, named ?? stub.Mind);
                break;

            case StubSymbol { Listener: { } listener } stub:
                _loading = Config.LoadingMessages.ThinkingDeeply;
                _ = SpeakAsync(stub.Element, named ?? stub.Mind, listener);
                break;

            case MeansSymbol means:
                _loading = Config.LoadingMessages.ThinkingDeeply;
                _ = MeansAsync(means.Thought, means.Mind);
                break;

            case SceneSymbol:
                OpenScene();
                break;

            // An hour known here: the tree goes back in, the hours pass, the tree grows again.
            case PeriodSymbol hour:
                PassTimeTo(hour.Period);
                break;

            // A routine: the tree goes back in, the walks and the wait are played, and its menu opens.
            case RoutineSymbol routine:
                PlayRoutine(routine.Routine);
                break;

            // The root of an area's tree: the whole of it is folded away, or brought back.
            case RootSymbol root:
                if (!Mind.FoldedAreas.Remove(root.Area.Id)) Mind.FoldedAreas.Add(root.Area.Id);
                break;

            // An observed element: its tree is folded away, or brought back.
            case NodeSymbol { Node: { Kind: ThoughtNodeKind.Element } element }:
                element.Folded = !element.Folded;
                break;

            // The act itself: rolled. Acting needs presence, so the member goes to where it is
            // to be done.
            case NodeSymbol { Node: { IsWaitingAct: true } act }:
                if (LocateAct(act) is { } target)
                    WalkTo(target.Where, then: () => _ = ActAsync(act));
                break;

            case ToolSymbol tool:
                if (LocateAct(tool.Act) is { } at)
                    WalkTo(at.Where, then: () => _ = CombineItemAsync(tool.Act, tool.Item));
                break;
        }
    }

    /// <summary>An arrow key pans the map. False for any other key.</summary>
    public bool PanMap(OpenTK.Windowing.GraphicsLibraryFramework.Keys key) => _map.HandleKey(key);

    /// <summary>Closes the scene opened from its eye, if it is up. Returns whether it was.</summary>
    public bool ClosePopup()
    {
        if (_sceneOpen == null) return false;
        CloseScene();
        return true;
    }
}
