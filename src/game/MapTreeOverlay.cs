// MapTreeOverlay.cs — what the narration draws over the location map: on each card the party's
// tokens and a symbol for everything not yet observed there, and under it the thought trees of the
// member being played.
using System;
using System.Collections.Generic;
using System.Linq;
using OpenTK.Mathematics;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Tree;
using Cathedral.Game.Narrative.Routines;
using Cathedral.Game.Scene;

namespace Cathedral.Game;

/// <summary>
/// Something the pointer can be over on the narration's map. Compared by what it stands for, so the
/// symbol hovered last frame is found again in this one although every frame draws its own.
/// </summary>
public abstract record MapSymbol;

/// <summary>
/// One thing not yet observed in <paramref name="Area"/>: <paramref name="Anchor"/>, of a kind only
/// to the player until it is <paramref name="Known"/>. <paramref name="Mind"/> is the modus mentis
/// that would look at it — the one that fits it best among those the member holds — or null when
/// none attends to it. <paramref name="Spent"/>: that mind was asked and refused; the symbol stays
/// where the thing stands and answers nothing more.
/// </summary>
public sealed record TraySymbol(Area Area, ElementKind Kind, NarrativeAnchor Anchor, bool Known, ModusMentis? Mind, bool Spent = false) : MapSymbol;

/// <summary>A party member's token.</summary>
public sealed record TokenSymbol(PartyMember Member) : MapSymbol;

/// <summary>A node of a thought tree.</summary>
public sealed record NodeSymbol(ThoughtNode Node) : MapSymbol;

/// <summary>What an observed element offers to do next.</summary>
public enum StubKind { Think, Speak }

/// <summary>
/// Think about the element of <paramref name="Element"/> with <paramref name="Mind"/> — what it
/// would think of doing there is its own, and is read when the thought is written — or speak of it
/// to <paramref name="Listener"/>, with the speaking mind that fits it best: there is one speech
/// mark for each companion within hearing, so whom is said by the symbol clicked.
/// </summary>
public sealed record StubSymbol(ThoughtNode Element, StubKind Kind, ModusMentis Mind, PartyMember? Listener = null) : MapSymbol;

/// <summary>
/// Beside the thought of an act: <paramref name="Mind"/> as the means to carry it out, one of the
/// few that fit it best. A click asks it, and it takes the act on — at a difficulty its willingness
/// sets — or refuses.
/// </summary>
public sealed record MeansSymbol(ThoughtNode Thought, ModusMentis Mind) : MapSymbol;

/// <summary>
/// Beside an act still waiting: <paramref name="Item"/>, something carried that could serve it, one
/// of the few that fit it best. A click reaches for it.
/// </summary>
public sealed record ToolSymbol(ThoughtNode Act, Item Item) : MapSymbol;

/// <summary>Something an observed container holds, disclosed and not yet observed itself.</summary>
public sealed record ContentSymbol(ThoughtNode Container, int Index) : MapSymbol;

/// <summary>
/// A way not yet observed, standing on its line: the plain way between two neighbours, a door, a
/// stair, a path, a climb. <paramref name="Key"/> is what the way is recorded under
/// (<see cref="AreaVisits"/>), so one line is one symbol whichever end it is looked at from.
/// </summary>
public sealed record WaySymbol(string Key) : MapSymbol;

/// <summary>
/// The knot on a card's frame where something observed there stood before it was looked at, and
/// where the root inside the card runs to: <paramref name="Root"/> is the element (or the way)
/// observed. Under the pointer it lights the whole of what grew from that observation; a click on it
/// does nothing.
/// </summary>
public sealed record KnotSymbol(ThoughtNode Root) : MapSymbol;

/// <summary>The way out of the place: LEAVE, or RUNAWAY while somebody confronts the member played.</summary>
public sealed record ExitSymbol : MapSymbol;

/// <summary>
/// The root of an area's tree, on the first row under its card: every element observed there
/// branches from under it, and a click on it folds the whole of that tree away, or brings it back.
/// </summary>
public sealed record RootSymbol(Area Area) : MapSymbol;

/// <summary>
/// The eye at the left of the name of <paramref name="Area"/>, where the member played stands, once a
/// scene was told there: under the pointer it reads that scene again, and a click opens its picture.
/// </summary>
public sealed record SceneSymbol(Area Area) : MapSymbol;

/// <summary>
/// An hour <paramref name="Area"/> is known at, at the foot of its card while the member played
/// stands there: a click passes the time to it, for nothing. The hour it is now stands among them
/// and answers no click.
/// </summary>
public sealed record PeriodSymbol(Area Area, TimePeriod Period) : MapSymbol;

/// <summary>
/// A routine learned in this place, at the right of the last row of the card of the area it is
/// played in, as a black letter on yellow: a click walks the member played to the hour it was
/// learned at and opens it.
/// </summary>
public sealed record RoutineSymbol(Routine Routine) : MapSymbol;

/// <summary>One way drawn on its line this frame: its tree once observed, and the refusals to look at it.</summary>
public sealed class WayFrame
{
    public required string Key { get; init; }
    /// <summary>
    /// The symbol it is drawn as: the way's own while nothing is known of it, and the letter of what
    /// it turned out to be once it is — a door, a stair, a path (<see cref="LocationMap.KindLetter"/>).
    /// </summary>
    public char Glyph { get; init; } = Config.Symbols.MapWay;
    /// <summary>
    /// The end an observed way was observed from. Its tree hangs from the symbol near that card and
    /// stays there: a tree that followed the member along the line read as a second way appearing.
    /// </summary>
    public Area? From { get; init; }
    /// <summary>
    /// The end a way not yet observed would be looked at from: where the played member stands when
    /// the way leaves their area, else the end fewest known steps away.
    /// </summary>
    public Area? LookedFrom { get; init; }
    /// <summary>The observed way's tree, or null while it is only a symbol.</summary>
    public ThoughtNode? Root { get; init; }
    public List<ThoughtNode> Strays { get; } = new();
    /// <summary>
    /// The way leaves the area the member played stands in: it is part of that area's tree — a
    /// root tip while unobserved, a branch of the trunk once it is — and a root runs from the tree
    /// to its line.
    /// </summary>
    public bool Here { get; init; }
}

/// <summary>What stands on, and hangs under, one card this frame.</summary>
public sealed class CardFrame
{
    public required Area Area { get; init; }
    /// <summary>The members standing here, the one being played first.</summary>
    public List<PartyMember> Tokens { get; } = new();
    /// <summary>What is not yet observed here, grouped by kind.</summary>
    public List<TraySymbol> Tray { get; } = new();
    /// <summary>The observed elements shown under this card: the played member's, located here.</summary>
    public List<ThoughtNode> Roots { get; } = new();
    /// <summary>The whole tree of this area is folded away: only its root symbol is drawn.</summary>
    public bool Folded { get; set; }
    /// <summary>Somebody confronts a member standing here: the card is framed, and the frame beats.</summary>
    public bool Confronted { get; set; }
    /// <summary>Refusals made here that hang on no element.</summary>
    public List<ThoughtNode> Strays { get; } = new();
    /// <summary>A scene was told here, where the member played stands: its eye leads the name.</summary>
    public bool Scene { get; set; }
    /// <summary>The hours the area is known at, in the order of the day: at the foot of the card where the member played stands.</summary>
    public List<TimePeriod> Hours { get; } = new();
    /// <summary>The routines played in this area, in the order of their kinds: at the right of the card's last row.</summary>
    public List<Routine> Routines { get; } = new();
}

/// <summary>Everything the overlay draws in one frame, as the controller reads it off the game.</summary>
public sealed class MapFrame
{
    public List<CardFrame> Cards { get; } = new();
    /// <summary>The ways the map draws a line for, each on its line.</summary>
    public List<WayFrame> Ways { get; } = new();
    /// <summary>Whether the way out is drawn (a real place), for the pointer to find.</summary>
    public bool Exit { get; set; }
    /// <summary>
    /// Whether only what hangs from the one root is drawn: no card, no token, no tray, no trunk.
    /// The childhood's screen, where the fragments of a memory are all there is.
    /// </summary>
    public bool Minimal { get; set; }
    /// <summary>An area's tree hangs from a root symbol of its own, which folds it. Not in the get-up, whose screen teaches one click.</summary>
    public bool AreaRoots { get; set; }
    public MapSymbol? Hovered { get; set; }
    /// <summary>
    /// The symbols of whoever confronts a member — in the tray until they are looked at, the root
    /// of their tree after — which beat with the frame round the card they stand on.
    /// </summary>
    public HashSet<MapSymbol> Confronters { get; } = new();
    /// <summary>Which half of the beat this frame is drawn on: the frame and the confronters are lit, or dark.</summary>
    public bool BeatLit { get; set; }
    public PartyMember? Active { get; set; }
    /// <summary>Where the member played stands: the one area whose tree is drawn.</summary>
    public Area? Here { get; set; }
    /// <summary>The hour it is: among the hours at the foot of the card, the one a click does not pass the time to.</summary>
    public TimePeriod Now { get; set; }

    /// <summary>The symbol an element node is drawn with (its kind's).</summary>
    public required Func<ThoughtNode, char> ElementGlyph { get; init; }
    /// <summary>Whether the element counts the played member an enemy.</summary>
    public required Func<ThoughtNode, bool> IsHostile { get; init; }
    /// <summary>What an element node holds that is disclosed and not yet observed.</summary>
    public required Func<ThoughtNode, IReadOnlyList<NarrativeAnchor>> Contents { get; init; }
    /// <summary>Which stubs an element node shows.</summary>
    public required Func<ThoughtNode, IReadOnlyList<StubSymbol>> Stubs { get; init; }
    /// <summary>Which means the thought of an act shows beside it.</summary>
    public required Func<ThoughtNode, IReadOnlyList<MeansSymbol>> Means { get; init; }
    /// <summary>Which things carried a waiting act shows beside it.</summary>
    public required Func<ThoughtNode, IReadOnlyList<ToolSymbol>> Tools { get; init; }
    /// <summary>Whether a click on the symbol would act now. What would not is drawn grey.</summary>
    public required Func<MapSymbol, bool> Enabled { get; init; }
}

/// <summary>
/// Draws a <see cref="MapFrame"/> over the map.
///
/// <para><b>A card.</b> Tokens stand at the right of the name. The third row holds one symbol for
/// each thing not yet observed, kind by kind; when they do not fit, the kinds that have most are
/// shown once with a count — the symbols of a kind are interchangeable until one is observed.</para>
///
/// <para><b>A tree.</b> Observed elements hang from a trunk down the card's left side, one under
/// another. What a node offers next — the minds that would think of an element, the means that
/// would carry a thought out, the things carried that would serve an act — stands beside it on its
/// own row, joined by a line, as the tray stands on a card. What was clicked takes a row of its own
/// under the node. A node that offers nothing more is followed on its row by its first child, so a
/// chain that is finished reads left to right as thought, act, outcome.
/// Only the cells a tree is drawn on are taken from the map: a line running under a card shows
/// wherever the tree does not reach.</para>
///
/// <para><b>A way.</b> Its symbol stands on its line, and once observed is the root of its tree:
/// hung under the symbol where the line runs across, beside it where the line runs down, and above
/// rather than below where the map has more room there. It is never drawn over a card.</para>
///
/// <para><b>What a click acts on stands on a lit ground</b>, whatever its ink says of it; what only
/// tells is drawn on the map's own.</para>
///
/// <para><b>Room.</b> The rows of cards stand a fixed distance apart, so a card has a fixed number
/// of rows to hang its trees in. When they do not all fit, the elements with something left to do
/// are drawn first and the last row says how many finished ones are not shown.</para>
///
/// <para><b>Over the lines.</b> A tree crosses the map's lines only at right angles and never runs
/// along one; where a branch crosses a line the branch is drawn over it, the line broken for that cell. An element the player folded away (<see cref="ThoughtNode.Folded"/>)
/// is drawn alone, with a mark that there is more.</para>
/// </summary>
public sealed partial class MapTreeOverlay : LocationMap.IMapOverlay
{
    // The game's three hues: grey for what is told, yellow for what a click acts on and for gain,
    // purple for enemies and for what failed.
    private static readonly Vector4 DeadInk      = Config.Colors.DarkGray40;
    private static readonly Vector4 DisabledInk  = Config.Colors.DarkGray40;
    private static readonly Vector4 RoutineAlt   = Config.Colors.MediumYellow;
    private static readonly Vector4 HoverInk     = new(0.04f, 0.04f, 0.04f, 1f);
    private static readonly Vector4 HoverGround  = Config.Colors.GoldYellow;
    /// <summary>The ground of everything a click acts on: a dark gold, a button's face.</summary>
    private static readonly Vector4 ClickGround  = new(0.300f, 0.225f, 0.030f, 1f);
    // A confrontation: the frame round the card and the confronter's symbol, on the two halves of a beat.
    private static readonly Vector4 AlarmLit     = Config.Colors.BrightPurple;
    private static readonly Vector4 AlarmDark    = Config.Colors.DarkPurple;

    public MapFrame Frame { get; set; } = null!;

    // Set while a way's tree is drawn: it hangs in the open map, and stops at a card.
    private bool _keepOffCards;

    // While somebody is confronted, the cells left lit: the framed cards, the trees under them and
    // whatever still answers a click. Everything else on the map goes into the shade.
    private readonly HashSet<(int X, int Y)> _lit = new();
    private bool _alarm;
    // The tree being drawn hangs under a confronted card: all of it stays lit, records included.
    private bool _litTree;
    private const float ShadeInk = 0.42f, ShadeGround = 0.55f;

    public int BandRoom(Area area)
        => Frame?.Cards.FirstOrDefault(c => c.Area.Id == area.Id)?.Tokens.Count ?? 0;

    // The eye, then a space before the name.
    public int BandLead(Area area)
        => Frame?.Cards.FirstOrDefault(c => c.Area.Id == area.Id) is { Scene: true } ? 2 : 0;

    public void Paint(LocationMap.MapCanvas canvas)
    {
        if (Frame == null) return;
        _lit.Clear();
        _taken.Clear();
        _strokeCells.Clear();
        _notes.Clear();
        _alarm = Frame.Cards.Any(c => c.Confronted);
        _keepTint.Clear();
        _glyphOf.Clear();
        BeginGrowth();
        BeginLayout(canvas);
        // A way has no symbol on its line: it stands on the frame of the card it leaves, where its
        // line begins, and is reached from there.

        foreach (var card in Frame.Cards)
            if (canvas.CardOf(card.Area) is { } at)
            {
                if (Frame.Minimal) PaintMinimal(canvas, card, at.X, at.Y);
                else if (Frame.Here != null && card.Area.Id == Frame.Here.Id) PaintTreeOfThoughts(canvas, card, at.X, at.Y);
                else PaintCard(canvas, card, at.X, at.Y);
            }

        // The way out is the map's own glyph; under the pointer it is drawn as any symbol is.
        if (Frame.Exit && canvas.Exit is { } exit)
        {
            canvas.Hit(exit.X, exit.Y, new ExitSymbol());
            if (Frame.Hovered is ExitSymbol) canvas.Put(exit.X, exit.Y, LocationMap.ExitGlyph, HoverInk, HoverGround);
            _lit.Add((exit.X, exit.Y));
            _keepTint.Add((exit.X, exit.Y));
        }

        PaintNotes(canvas);
        // The tree that was, going back into its base, over the map but under nothing of the tree now.
        PaintWither(canvas);

        // The ink clears its own ground: no mark of the old map within a cell of a tree or its words.
        foreach (var (x, y) in _taken.Concat(_inked).ToList())
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    var n = (x + dx, y + dy);
                    if (canvas.IsCard(n.Item1, n.Item2)) continue;
                    if (!_strokeCells.Contains(n) && !_inked.Contains(n)) canvas.ClearHalves(n.Item1, n.Item2);
                    canvas.ClearGround(n.Item1, n.Item2);
                }
        _inked.Clear();

        // The map under the tree is cast in a dark violet, the card the tree stands on a shade
        // lighter: the tree is the light thing on the screen, and the pictures on the cards do not
        // compete with it.
        if (!Frame.Minimal)
        {
            var here = Frame.Here != null ? canvas.CardOf(Frame.Here) : null;
            canvas.Tint((x, y) =>
                // The pictures on the cards are faded by the map itself, and keep their own hues.
                _taken.Contains((x, y)) || _keepTint.Contains((x, y)) || canvas.InStrip(x, y) || canvas.IsLitLine(x, y) ? -1f
                : here is { } h && x >= h.X && x < h.X + canvas.CardWidth && y >= h.Y && y < h.Y + canvas.CardHeight ? HereLight
                : MapLight);
        }
        EndGrowth();

        // A confrontation takes the rest of the map out of the light: only the framed cards, what
        // hangs under them and what a click still acts on keep their colours. Nothing else answers
        // while it lasts, and the shade says so before the pointer has to.
        if (_alarm) canvas.Shade((x, y) => _lit.Contains((x, y)), ShadeInk, ShadeGround);
    }

    /// <summary>
    /// The minimal screen: one tree in the dark, drawn from where its card would stand. Before
    /// anything is looked at it is a single symbol — whoever is remembering, drawn as the
    /// protagonist is everywhere — and once that is looked at, the tree that grows from it: each
    /// memory hangs from the fragment remembered before it, so the tree gets a row deeper and a
    /// cell further right with every memory that comes back.
    /// </summary>
    private void PaintMinimal(LocationMap.MapCanvas canvas, CardFrame card, int bx, int by)
    {
        // A little up and left of the middle: the tree grows down and to the right.
        int x = bx + 1, y = Math.Max(0, by - 3);
        if (card.Roots.Count == 0)
        {
            foreach (var symbol in card.Tray)
            {
                char glyph = symbol.Kind == ElementKind.Person ? Config.GlyphSphere.ProtagonistChar : ElementKinds.Glyph(symbol.Kind);
                Symbol(canvas, x, y, glyph, TrayInk(symbol), symbol);
                x += 2;
            }
            return;
        }
        foreach (var root in card.Roots)
            Place(canvas, root, x, ref y, live: true, noteRow: true);
        Flush(canvas);
    }

    private void PaintCard(LocationMap.MapCanvas canvas, CardFrame card, int bx, int by)
    {
        PaintCardMarks(canvas, card, bx, by);
        // What stands in another area is shown, dimmed into the map: a click on it still walks
        // there and looks, but the light of the screen is the tree's.
        _plain = true;
        int routines = RoutineRoom(canvas, card);
        try { PaintTray(canvas, card, bx + 1, by + canvas.CardNameRow + 2, canvas.CardWidth - 2 - (routines > 0 ? routines + 1 : 0)); }
        finally { _plain = false; }
        PaintRoutines(canvas, card, bx, by);
    }

    /// <summary>The cells the routines of <paramref name="card"/> take at the right of its last row.</summary>
    private static int RoutineRoom(LocationMap.MapCanvas canvas, CardFrame card) => Math.Min(card.Routines.Count, canvas.CardWidth / 2 - 1);

    /// <summary>
    /// The routines played in the area, right-aligned on the card's last row: each a black letter on
    /// yellow, neighbours in two yellows so a row of them reads as so many and not as a word, and
    /// grey while one cannot be played. They answer on every card, the walk being part of the routine.
    /// </summary>
    private void PaintRoutines(LocationMap.MapCanvas canvas, CardFrame card, int bx, int by)
    {
        int n = RoutineRoom(canvas, card), y = by + canvas.CardHeight - 1;
        for (int i = 0; i < n; i++)
        {
            var symbol = new RoutineSymbol(card.Routines[i]);
            int x = bx + canvas.CardWidth - 1 - n + i;
            bool enabled = Frame.Enabled(symbol);
            var ground = !enabled ? DisabledInk : i % 2 == 0 ? LocationMap.IconOn : RoutineAlt;
            if (Equals(symbol, Frame.Hovered) && enabled) canvas.Put(x, y, card.Routines[i].Category.Icon(), Config.Colors.Black, Config.Colors.White);
            else canvas.Put(x, y, card.Routines[i].Category.Icon(), Config.Colors.Black, ground);
            canvas.Hit(x, y, symbol);
            _symbolCells.Add((x, y));
            Took(x, y);
            if (_alarm && enabled) _lit.Add((x, y));
        }
    }

    /// <summary>What every card carries whoever is drawn on it: the tokens, the eye before the name, the confrontation's frame.</summary>
    private void PaintCardMarks(LocationMap.MapCanvas canvas, CardFrame card, int bx, int by, bool alarm = true, bool here = false)
    {
        // Tokens, right-aligned on the name's first row. Where the tree stands the member played is
        // its base, in the middle of the card, and is not drawn a second time on the name's row.
        var tokens = here && !HoldTree ? card.Tokens.Where(t => !ReferenceEquals(t, Frame.Active)).ToList() : card.Tokens.ToList();
        for (int i = 0; i < tokens.Count; i++)
        {
            var symbol = new TokenSymbol(tokens[i]);
            int x = bx + canvas.CardWidth - 1 - tokens.Count + i;
            bool active = ReferenceEquals(tokens[i], Frame.Active);
            // Every member wears the party's face, a beast as a person does.
            Symbol(canvas, x, by + canvas.CardNameRow, Config.GlyphSphere.ProtagonistChar,
                   active ? Config.Colors.BrightYellow : Config.Colors.Ochre, symbol);
        }

        // The scene told here, at the left of the name: read again under the pointer, opened by a click.
        if (card.Scene)
        {
            var eye = new SceneSymbol(card.Area);
            Symbol(canvas, bx + 1, by + canvas.CardNameRow, Config.Symbols.MapScene, Frame.Enabled(eye) ? Config.Colors.BrightYellow : DisabledInk, eye);
        }

        // A confrontation frames the card, under everything else drawn on those cells. The card
        // and its frame stay lit while the rest of the map is shaded.
        if (card.Confronted)
        {
            if (alarm) PaintAlarm(canvas, bx, by);
            for (int y = by - 1; y <= by + canvas.CardHeight; y++)
                for (int x = bx - 1; x <= bx + canvas.CardWidth; x++)
                    _lit.Add((x, y));
        }
    }

    /// <summary>How far up from its base the tree's trunk may branch, in rows.</summary>
    private const int MaxTreeRows = 18;
    /// <summary>How many subtrees a tree may try and give up before it lays the rest where they first fit.</summary>
    private const int LayBudget = 400;

    /// <summary>
    /// The frame round a card somebody is confronted on: a double line one cell outside it, in the
    /// purple of a danger, lit and dark on the two halves of a beat. Only its ink changes with the
    /// beat — the glyphs stand — so the screen reads the same on either half. Where a line of the
    /// map already runs, the line is kept and takes the frame's ink: the frame is crossed, not cut.
    /// </summary>
    private void PaintAlarm(LocationMap.MapCanvas canvas, int bx, int by)
    {
        var ink = Frame.BeatLit ? AlarmLit : AlarmDark;
        int x0 = bx - 1, x1 = bx + canvas.CardWidth, y0 = by - 1, y1 = by + canvas.CardHeight;
        void Edge(int x, int y, char glyph)
        {
            if (!canvas.InBounds(x, y) || canvas.IsCard(x, y)) return;
            if (!canvas.IsLine(x, y)) canvas.Put(x, y, glyph, ink);
            else canvas.Ink(x, y, ink);
            _keepTint.Add((x, y));
        }
        for (int x = x0 + 1; x < x1; x++) { Edge(x, y0, '═'); Edge(x, y1, '═'); }
        for (int y = y0 + 1; y < y1; y++) { Edge(x0, y, '║'); Edge(x1, y, '║'); }
        Edge(x0, y0, '╔'); Edge(x1, y0, '╗'); Edge(x0, y1, '╚'); Edge(x1, y1, '╝');
    }

    private void Took(int x, int y)
    {
        _taken.Add((x, y));
        if (_litTree) _lit.Add((x, y));
    }

    /// <summary>The rows <paramref name="node"/> and everything under it are drawn on.</summary>
    private int Rows(ThoughtNode node)
    {
        int rows = Hanging(node).Sum(RowsOf);
        return Math.Max(1, rows);
    }

    /// <summary>The rows one hanging thing takes: a node its tree's, a shelf one.</summary>
    private int RowsOf(object item) => item is ThoughtNode child ? Rows(child) : 1;

    /// <summary>Whether anything under <paramref name="root"/> still answers a click: an act waiting, something to think of, something held.</summary>
    private bool HasBusiness(ThoughtNode root)
        => root.SelfAndDescendants().Any(n => n.IsWaitingAct
               || (n.Kind == ThoughtNodeKind.Thought && Frame.Means(n).Count > 0)
               || (n.Kind == ThoughtNodeKind.Element && (Frame.Stubs(n).Count > 0 || Frame.Contents(n).Count > 0)));

    // ── The tray ─────────────────────────────────────────────────────────────

    /// <summary>
    /// The tray: one symbol for each thing not yet observed, kind by kind, a space between kinds.
    /// Within a kind the remembered come first, each named; then the unknown, those the same mind
    /// would look at side by side; then those a mind refused. When they do not fit, the unknown
    /// ones one mind would look at fold into one symbol with a count — it stands for the first of
    /// them, the one that fits the mind best — the fullest first, until they do.
    /// </summary>
    private void PaintTray(LocationMap.MapCanvas canvas, CardFrame card, int x0, int y, int room)
    {
        var units = new List<(ElementKind Kind, List<TraySymbol> Symbols, bool Folds)>();
        foreach (var kind in ElementKinds.All)
        {
            var ofKind = card.Tray.Where(t => t.Kind == kind).ToList();
            foreach (var known in ofKind.Where(t => t.Known && !t.Spent))
                units.Add((kind, new List<TraySymbol> { known }, false));
            foreach (var group in ofKind.Where(t => !t.Known && !t.Spent).GroupBy(t => t.Mind))
                units.Add((kind, group.ToList(), true));
            if (ofKind.Where(t => t.Spent).ToList() is { Count: > 0 } spent)
                units.Add((kind, spent, true));
        }
        if (units.Count == 0) return;

        var folded = new HashSet<int>();
        int kinds = units.Select(u => u.Kind).Distinct().Count();
        int Width() => units.Select((u, i) => folded.Contains(i) ? 1 + u.Symbols.Count.ToString().Length : u.Symbols.Count).Sum() + kinds - 1;
        while (Width() > room)
        {
            int fullest = -1;
            for (int i = 0; i < units.Count; i++)
                if (units[i].Folds && !folded.Contains(i) && units[i].Symbols.Count > 1
                    && (fullest < 0 || units[i].Symbols.Count > units[fullest].Symbols.Count))
                    fullest = i;
            if (fullest < 0) break;
            folded.Add(fullest);
        }

        int x = x0;
        ElementKind? last = null;
        for (int i = 0; i < units.Count; i++)
        {
            var (kind, symbols, _) = units[i];
            if (last != null && last != kind) x++;
            last = kind;
            if (!folded.Contains(i))
            {
                foreach (var t in symbols)
                    if (x < x0 + room) Symbol(canvas, x++, y, ElementKinds.Glyph(t.Kind), TrayInk(t), t);
                continue;
            }
            // Folded: the symbol, then how many. Every cell of it is the first of them.
            string count = symbols.Count.ToString();
            if (x + count.Length < x0 + room)
            {
                Symbol(canvas, x++, y, ElementKinds.Glyph(kind), TrayInk(symbols[0]), symbols[0]);
                foreach (char digit in count)
                    Symbol(canvas, x++, y, digit, TrayInk(symbols[0]), symbols[0]);
            }
        }
    }

    /// <summary>An enemy is purple whether or not it can be looked at from here; the rest are gold, or grey out of reach.</summary>
    private Vector4 TrayInk(TraySymbol symbol)
    {
        bool enabled = Frame.Enabled(symbol);
        // Dimmed into the map, on a card the tree does not stand on.
        if (_plain)
            return symbol.Kind == ElementKind.Hostile ? Config.Colors.Purple
                 : enabled ? Config.Colors.DarkYellow : Config.Colors.DarkGray40;
        if (symbol.Kind == ElementKind.Hostile)
            return !enabled ? Config.Colors.DarkPurple : symbol.Known ? Config.Colors.BrightPurple : Config.Colors.LightPurple;
        return !enabled ? DisabledInk : symbol.Known ? Config.Colors.BrightYellow : Config.Colors.GoldYellow;
    }

    // ── A tree ───────────────────────────────────────────────────────────────

    /// <summary>
    /// What hangs from a node, the first of it on the node's own row: its shelf when it has one —
    /// what it offers next, every symbol of it joined to the last — and then its children, each on
    /// a row of its own. An element's shelf is what it holds not yet looked at, the minds that
    /// would think of it and the companions it may be spoken of to; the thought of an act's, the
    /// means that would carry it out; a waiting act's, the things carried that would serve it.
    /// </summary>
    private List<object> Hanging(ThoughtNode node)
    {
        var items = new List<object>();
        // Folded away: the element alone, whatever it holds and whatever was made of it.
        if (node.Folded) return items;
        var shelf = new List<MapSymbol>();
        switch (node.Kind)
        {
            case ThoughtNodeKind.Act when node.IsWaitingAct:
                shelf.AddRange(Frame.Tools(node));
                break;
            case ThoughtNodeKind.Thought:
                shelf.AddRange(Frame.Means(node));
                break;
            case ThoughtNodeKind.Element:
                // One symbol for each thing it holds not yet looked at.
                for (int i = 0, held = Frame.Contents(node).Count; i < held; i++) shelf.Add(new ContentSymbol(node, i));
                shelf.AddRange(Frame.Stubs(node));
                break;
        }
        // In the tree of thoughts every leaf is a child of its own, joined to the node by a branch
        // of its own; on a shelf each hung from the one before it, as though that were its parent.
        // Short of room (_compact), they stand side by side on a comb instead: one line out of the
        // node, and a short branch of its own up from it to each.
        if (_upward && _compact && shelf.Count >= 2) items.Add(new Comb(shelf));
        else if (_upward) foreach (var leaf in shelf) items.Add(new List<MapSymbol> { leaf });
        else if (shelf.Count > 0) items.Add(shelf);
        items.AddRange(node.Children);
        return items;
    }

    /// <summary>
    /// Draws <paramref name="node"/> at (<paramref name="x"/>, <paramref name="y"/>) and everything
    /// under it, leaving <paramref name="y"/> on the first row below what was drawn. The first thing
    /// under a node follows it on its row, <see cref="Step"/> cells on; the others each branch off a
    /// stem down from it, a row of their own. <paramref name="noteRow"/>: the row is an element's
    /// own, and the first words of the last text on it trail after its tip.
    /// </summary>
    private void Place(LocationMap.MapCanvas canvas, ThoughtNode node, int x, ref int y, bool live,
                       bool noteRow = false, string? said = null, bool lit = true)
    {
        int row = y;
        Symbol(canvas, x, row, NodeGlyph(node), NodeInk(node, live), new NodeSymbol(node));
        if (node.Folded) FoldMark(canvas, node, x + 1, row);
        said = TextOf(node) ?? said;
        lit &= live;

        var hanging = Hanging(node);
        if (hanging.Count == 0)
        {
            if (noteRow && !node.Folded) Note(x, row, said, lit);
            y = row + 1;
            return;
        }

        for (int i = 0; i < hanging.Count; i++)
        {
            bool childLive = hanging[i] is ThoughtNode c
                && (node.Kind == ThoughtNodeKind.Element ? c.IsLive || c.Kind == ThoughtNodeKind.Element : live);
            var ink = hanging[i] is ThoughtNode cn ? BranchInk(cn, childLive) : live ? StemInk : DoneStemInk;
            int cx;
            if (i == 0)
            {
                cx = x + Step;
                Run(2 * x + 2, 2 * cx - 1, row, ink, wiggle: true);
            }
            else
            {
                cx = x + 2;
                Branch(2 * x, 2 * row + 2, N, 2 * y + Lane(x, y), 2 * cx - 1, ink);
            }

            switch (hanging[i])
            {
                case ThoughtNode child:
                    // A branch with no act left waiting is the record of a thought, and is dimmed.
                    Place(canvas, child, cx, ref y, childLive, noteRow && i == 0, said, lit);
                    break;
                case List<MapSymbol> shelf:
                    int end = PaintShelf(canvas, shelf, cx, y);
                    if (noteRow && i == 0) Note(end, row, said, lit);
                    y++;
                    break;
            }
        }
        if (y <= row) y = row + 1;
    }

    /// <summary>
    /// A shelf: one row, every symbol on it joined to the next by a line. An element's is what it
    /// holds, then what it offers; a waiting act's is what may be done with it besides carrying it
    /// out. Returns the cell of the last symbol.
    /// </summary>
    /// <summary>
    /// A node's leaves laid as a comb: a line out of the node along a row, and from it a short
    /// branch up to each leaf on the row above — each leaf on an end of its own, in two rows where
    /// a branch each would take a fan of them.
    /// </summary>
    private sealed class Comb : List<MapSymbol>
    {
        public Comb(IEnumerable<MapSymbol> leaves) : base(leaves) { }
    }

    /// <summary>One leaf: its glyph, in the ink of whether a click answers it.</summary>
    private void PaintLeaf(LocationMap.MapCanvas canvas, MapSymbol symbol, int x, int y)
    {
        char glyph = symbol switch
        {
            StubSymbol { Kind: StubKind.Think }             => Config.Symbols.MapThink,
            StubSymbol                                      => Config.Symbols.MapSpeak,
            MeansSymbol                                     => Config.Symbols.MapMeans,
            ToolSymbol                                      => Config.Symbols.MapTool,
            _                                               => Config.Symbols.MapContent,
        };
        var ink = !Frame.Enabled(symbol) ? DisabledInk
                : symbol is ContentSymbol ? Config.Colors.GoldYellow : Config.Colors.BrightYellow;
        Symbol(canvas, x, y, glyph, ink, symbol);
    }

    private int PaintShelf(LocationMap.MapCanvas canvas, List<MapSymbol> shelf, int x, int y, int dir = 1)
    {
        MapSymbol? before = null;
        int last = x;
        foreach (var symbol in shelf)
        {
            // Everything on a shelf is joined by a line, one symbol to the next, as a tree's nodes
            // are: what a container holds, what an element offers, what may be done with a waiting
            // act. A gap left a symbol standing beside the tree and not on it.
            if (before != null)
            {
                if (dir > 0) Run(2 * x - 2, 2 * x - 1, y, StemInk, wiggle: false);
                else Run(2 * x + 2, 2 * x + 3, y, StemInk, wiggle: false);
            }
            before = symbol;
            char glyph = symbol switch
            {
                StubSymbol { Kind: StubKind.Think }             => Config.Symbols.MapThink,
                StubSymbol                                      => Config.Symbols.MapSpeak,
                MeansSymbol                                     => Config.Symbols.MapMeans,
                ToolSymbol                                      => Config.Symbols.MapTool,
                _                                               => Config.Symbols.MapContent,
            };
            var ink = !Frame.Enabled(symbol) ? DisabledInk
                    : symbol is ContentSymbol ? Config.Colors.GoldYellow : Config.Colors.BrightYellow;
            Symbol(canvas, x, y, glyph, ink, symbol);
            last = x;
            x += 2 * dir;
        }
        return last;
    }

    private char NodeGlyph(ThoughtNode node) => node.Kind switch
    {
        ThoughtNodeKind.Element => Frame.ElementGlyph(node),
        ThoughtNodeKind.Thought => Config.Symbols.MapThought,
        ThoughtNodeKind.Act     => node.Action?.DifficultyGlyph ?? '>',
        ThoughtNodeKind.Success => Config.Symbols.MapSuccess,
        ThoughtNodeKind.Failure => Config.Symbols.MapFailure,
        ThoughtNodeKind.Emotion => Config.Symbols.MapEmotion,
        ThoughtNodeKind.Speech  => Config.Symbols.MapSpeak,
        ThoughtNodeKind.Dialogue => Config.Symbols.MapDialogue,
        _                       => Config.Symbols.MapRefusal,
    };

    private Vector4 NodeInk(ThoughtNode node, bool live) => node.Kind switch
    {
        ThoughtNodeKind.Element => Frame.IsHostile(node) ? Config.Colors.LightPurple : Config.Colors.White,
        ThoughtNodeKind.Act when node.State == ActState.Waiting
                                => Frame.Enabled(new NodeSymbol(node)) ? Config.Colors.BrightYellow : Config.Colors.DarkYellow,
        ThoughtNodeKind.Act     => node.State == ActState.Done ? Config.Colors.MediumGray50 : DeadInk,
        ThoughtNodeKind.Success => Config.Colors.GoldYellow,
        // The light purple: the standard one is too dark to read on the map's near-black ground.
        ThoughtNodeKind.Failure or ThoughtNodeKind.Refusal
                                => live ? Config.Colors.LightPurple : Config.Colors.Purple,
        ThoughtNodeKind.Emotion => Config.Colors.Ochre,
        // A conversation is a record to read back, whatever became of the branch it hangs on: it
        // keeps its ink, gold when it was won and purple when it was lost or walked away from.
        ThoughtNodeKind.Dialogue => node.Dialogue?.Ending switch
        {
            Cathedral.Game.Dialogue.Runtime.DialogueEnding.Success => Config.Colors.GoldYellow,
            Cathedral.Game.Dialogue.Runtime.DialogueEnding.Failure or
            Cathedral.Game.Dialogue.Runtime.DialogueEnding.Interrupted => Config.Colors.LightPurple,
            _ => Config.Colors.LightGray75,
        },
        _                       => live ? Config.Colors.LightGray75 : DeadInk,
    };

    // ── Cells ────────────────────────────────────────────────────────────────

    /// <summary>
    /// One symbol: inverted under the pointer, on the lit ground when a click would act on it, and
    /// otherwise on whatever the map has there.
    /// </summary>
    private void Symbol(LocationMap.MapCanvas canvas, int x, int y, char glyph, Vector4 ink, MapSymbol symbol)
    {
        if (_keepOffCards && canvas.IsCard(x, y)) return;
        bool enabled = Frame.Enabled(symbol);
        // Whoever confronts a member beats with the frame round the card, whatever their own ink.
        if (Frame.Confronters.Contains(symbol)) ink = Frame.BeatLit ? AlarmLit : AlarmDark;
        // Under the pointer a symbol is inverted when a click would act on it or it has a text to
        // read; one that answers nothing stays as it is, and only its label says why.
        if (_alarm && enabled) _lit.Add((x, y));
        if (Equals(symbol, Frame.Hovered) && (enabled || symbol is NodeSymbol or KnotSymbol)) canvas.Put(x, y, glyph, HoverInk, HoverGround);
        // The root of an area's tree is drawn as the trunk is, with no ground of its own: on the
        // lit ground its line-coloured glyph was a brown square with nothing legible in it. It
        // still answers the pointer (inverted above) and the click.
        else canvas.Put(x, y, glyph, ink, enabled && !_plain && symbol is not RootSymbol ? ClickGround : null);
        canvas.Hit(x, y, symbol);
        _symbolCells.Add((x, y));
        Took(x, y);
    }

    /// <summary>The mark beside a folded element: there is more under it, and it is part of the same click.</summary>
    private void FoldMark(LocationMap.MapCanvas canvas, ThoughtNode node, int x, int y)
        => Symbol(canvas, x, y, Config.Symbols.MapFolded, Config.Colors.BrightYellow, new NodeSymbol(node));

    // ── Strokes ──────────────────────────────────────────────────────────────
    //
    // A tree's lines are drawn in half cells (LocationMap.MapCanvas.PutHalf): each half cell of a
    // stroke records which of its four sides it joins, and its glyph is read off that once the tree
    // is down — a run, a rounded elbow, or a fork where two branches leave one stem. Only those
    // glyphs are used, so the strokes always meet at their cells' edges. The symbols stay on whole
    // cells: what the pointer finds, `regions` lists and a script clicks is unchanged.

    private const int N = 1, E = 2, S = 4, W = 8;

    /// <summary>The cells between one node and the next on a row: the second stands this far on.</summary>
    private const int Step = 3;

    /// <summary>The stem of a tree: brightest where something is still to be done.</summary>
    private static readonly Vector4 StemInk     = new(0.560f, 0.490f, 0.260f, 1f);
    /// <summary>A branch whose acts are all done or lapsed: the record of a thought.</summary>
    private static readonly Vector4 DoneStemInk = new(0.330f, 0.300f, 0.200f, 1f);
    /// <summary>The words trailing a branch: the start of what the mind wrote there.</summary>
    private static readonly Vector4 NoteInk     = new(0.560f, 0.555f, 0.530f, 1f);
    private static readonly Vector4 DoneNoteInk = new(0.360f, 0.355f, 0.340f, 1f);

    private readonly Dictionary<(int X, int Y), (int Mask, Vector4 Ink)> _strokes = new();
    // The cells a symbol of the tree being drawn stands on: no stroke is drawn there.
    private readonly HashSet<(int X, int Y)> _symbolCells = new();
    // Every cell a tree took this frame, and the notes to trail once every tree is down.
    private readonly HashSet<(int X, int Y)> _taken = new();
    private readonly List<(int Hx, int Hy, string Text, Vector4 Ink, bool Lit, int Max)> _notes = new();

    private static Vector4 BranchInk(ThoughtNode node, bool live) => live ? StemInk : DoneStemInk;

    private static int Hash(int a, int b, int c = 0)
    {
        unchecked
        {
            uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ (uint)(c * 83492791);
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            return (int)(h & 0x7fffffff);
        }
    }

    /// <summary>Which half of row <paramref name="row"/> a branch arrives on: taken from where it is, so it holds still.</summary>
    private static int Lane(int x, int row) => Hash(x, row, 7) & 1;

    private void Join((int X, int Y) a, (int X, int Y) b, Vector4 ink)
    {
        int dx = b.X - a.X, dy = b.Y - a.Y;
        int ab = dx > 0 ? E : dx < 0 ? W : dy > 0 ? S : N;
        int ba = ab switch { E => W, W => E, S => N, _ => S };
        Mark(a, ab, ink);
        Mark(b, ba, ink);
    }

    private void Mark((int X, int Y) h, int side, Vector4 ink)
    {
        if (_strokes.TryGetValue(h, out var was))
            _strokes[h] = (was.Mask | side, Brighter(was.Ink, ink));
        else
            _strokes[h] = (side, ink);
    }

    private static Vector4 Brighter(Vector4 a, Vector4 b) => a.X + a.Y + a.Z >= b.X + b.Y + b.Z ? a : b;

    private void Path(List<(int X, int Y)> path, int openStart, int openEnd, Vector4 ink)
    {
        if (path.Count == 0) return;
        Mark(path[0], openStart, ink);
        for (int i = 1; i < path.Count; i++) Join(path[i - 1], path[i], ink);
        Mark(path[^1], openEnd, ink);
    }

    /// <summary>
    /// A run along row <paramref name="row"/> from half column <paramref name="hx0"/> to
    /// <paramref name="hx1"/>, open at both ends to the symbols it joins. On one half of the row, or
    /// — when <paramref name="wiggle"/> and it is long enough — stepping once to the other half
    /// partway: a link between two thoughts is a hand's line, not a rule's.
    /// </summary>
    private void Run(int hx0, int hx1, int row, Vector4 ink, bool wiggle)
    {
        if (hx1 < hx0) return;
        int h = Hash(hx0, row, 3);
        int lane = 2 * row + (h & 1);
        var path = new List<(int, int)>();
        int n = hx1 - hx0 + 1;
        int step = wiggle && n >= 4 && h % 3 != 0 ? 1 + (h >> 2) % (n - 2) : -1;
        for (int hx = hx0; hx <= hx1; hx++)
        {
            path.Add((hx, lane));
            if (hx - hx0 == step)
            {
                lane = lane % 2 == 0 ? lane + 1 : lane - 1;
                path.Add((hx, lane));
            }
        }
        Path(path, W, E, ink);
    }

    /// <summary>
    /// A branch off a stem: down (or up) half column <paramref name="stem"/> from half row
    /// <paramref name="from"/>, where it is open on <paramref name="open"/> to what it hangs from, to
    /// half row <paramref name="to"/>, then along it to <paramref name="hx1"/>, open there to the
    /// node it ends on. Branches off one stem share it, and fork from it where they leave.
    /// </summary>
    private void Branch(int stem, int from, int open, int to, int hx1, Vector4 ink)
    {
        var path = new List<(int, int)>();
        int dy = to >= from ? 1 : -1;
        for (int hy = from; hy != to; hy += dy) path.Add((stem, hy));
        path.Add((stem, to));
        for (int hx = stem + 1; hx <= hx1; hx++) path.Add((hx, to));
        Path(path, open, E, ink);
    }

    // The trunk's half cells, each with the bar it is drawn with (flush against the other half, so
    // the two make one trunk); and the half cells a branch is growing at this moment.
    private readonly Dictionary<(int X, int Y), char> _heavy = new();
    private readonly HashSet<(int X, int Y)> _sparks = new();
    // The roots run on to the ways' lines, drawn dotted: they reach for the map, they are not of the tree.
    private readonly HashSet<(int X, int Y)> _dotted = new();

    private static char StrokeGlyph(int mask) => mask switch
    {
        E or W or (E | W)   => '─',
        N or S or (N | S)   => '│',
        E | S               => '╭',
        W | S               => '╮',
        E | N               => '╰',
        W | N               => '╯',
        N | E | S           => '├',
        N | W | S           => '┤',
        E | W | S           => '┬',
        E | W | N           => '┴',
        _                   => '┼',
    };

    /// <summary>The tree's strokes, down on the map: each cell they cross gives up its glyph to them.</summary>
    private void Flush(LocationMap.MapCanvas canvas)
    {
        var cleared = new HashSet<(int, int)>();
        foreach (var ((hx, hy), (mask, ink)) in _strokes)
        {
            var cell = (hx >> 1, hy >> 1);
            if (_symbolCells.Contains(cell) || !canvas.InBounds(cell.Item1, cell.Item2)) continue;
            if (_keepOffCards && canvas.IsCard(cell.Item1, cell.Item2)) continue;
            // Where a tree crosses a line of the map the branch is drawn over it: the line breaks
            // for the one cell, as a road does under a bridge. (The layout lets a stroke cross a
            // line only at right angles, never run along it, so the line reads on either side.)
            if (cleared.Add(cell))
            {
                if (!canvas.IsFine(cell.Item1, cell.Item2) || !_strokeCells.Contains(cell))
                    canvas.Put(cell.Item1, cell.Item2, ' ', ink);
                _strokeCells.Add(cell);
                Took(cell.Item1, cell.Item2);
            }
            bool spark = _sparks.Contains((hx, hy));
            // Where a branch leaves the trunk its half is the branch's: a bar stands flush against
            // the other half and the branch's line would stop short of it.
            canvas.PutHalf(hx, hy, _heavy.TryGetValue((hx, hy), out var bar) ? ((mask & (E | W)) != 0 ? '─' : bar)
                                   : _dotted.Contains((hx, hy)) && mask is (E | W) or E or W ? '┄'
                                   : _dotted.Contains((hx, hy)) && mask is (N | S) or N or S ? '┆'
                                   : StrokeGlyph(mask),
                           spark ? Config.Colors.BrightYellow : ink);
        }
        _strokes.Clear();
        _symbolCells.Clear();
        _heavy.Clear();
        _dotted.Clear();
        _sparks.Clear();
    }

    // Cells already given to a stroke this frame: a second tree's stroke through one is added to
    // its halves, not drawn over them.
    private readonly HashSet<(int X, int Y)> _strokeCells = new();

    /// <summary>The text of a node, for the words that trail its branch: an observation's, a thought's, a refusal's.</summary>
    private static string? TextOf(ThoughtNode node)
        => node.Kind is ThoughtNodeKind.Act ? null : (node.Block?.Text ?? node.Note) is { Length: > 0 } t ? t : null;

    /// <summary>Notes the first words of <paramref name="said"/> to trail the row's tip at <paramref name="tip"/>.</summary>
    private void Note(int tip, int row, string? said, bool live)
    {
        if (string.IsNullOrWhiteSpace(said)) return;
        _notes.Add((2 * (tip + 1) + 1, 2 * row + 1, said, live ? NoteInk : DoneNoteInk, _litTree, 34));
    }

    /// <summary>
    /// The words trailing each element's branch, in half-cell letters on the lower half of its row:
    /// the start of what the mind wrote, cut at a word where the room ends — at anything another
    /// tree, a card or a symbol holds. Over the map's lines and grounds, as ink over an old map.
    /// </summary>
    private void PaintNotes(LocationMap.MapCanvas canvas)
    {
        foreach (var (hx, hy, said, ink, lit, maxHalves) in _notes)
        {
            string text = Clause(said);
            int room = 0;
            while (room < Math.Min(maxHalves, text.Length) && Free(canvas, (hx + room) >> 1, hy >> 1)) room++;
            // A cell of margin before whatever stopped it.
            if (room < text.Length) room = Math.Max(0, room - 2);
            if (room < text.Length)
            {
                int cut = text.LastIndexOf(' ', Math.Max(0, Math.Min(text.Length - 1, room - 1)));
                if (cut < 6) continue;
                text = text[..cut].TrimEnd(',', ';', ' ') + "…";
                if (text.Length > room) continue;
            }
            for (int i = 0; i < text.Length; i++)
            {
                var cell = ((hx + i) >> 1, hy >> 1);
                if (!canvas.IsFine(cell.Item1, cell.Item2) || !_noteCells.Contains(cell))
                {
                    canvas.Put(cell.Item1, cell.Item2, ' ', ink);
                    _noteCells.Add(cell);
                }
                canvas.PutHalf(hx + i, hy, text[i], ink);
                if (lit) _lit.Add(cell);
                _inked.Add(cell);
            }
        }
        _notes.Clear();
        _noteCells.Clear();
    }

    private readonly HashSet<(int X, int Y)> _noteCells = new();
    // The cells the notes were written on, kept past PaintNotes for the halo.
    private readonly HashSet<(int X, int Y)> _inked = new();

    private bool Free(LocationMap.MapCanvas canvas, int x, int y)
    {
        if (!canvas.InBounds(x, y) || canvas.IsCard(x, y) || _taken.Contains((x, y))) return false;
        char g = canvas.GlyphAt(x, y);
        return g == ' ' || canvas.IsGround(x, y) || LineGlyphs.Contains(g);
    }

    private const string LineGlyphs = "━┃┏┓┗┛┣┫┳┻╋┿┅┇─│╭╮╰╯├┤┬┴┼┄┆┈┊";

    /// <summary>The first clause of a text, on one line: what a glance at the branch reads.</summary>
    private static string Clause(string text)
    {
        var t = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).Trim('"', '\'', '«', '»', '“', '”', ' ');
        int stop = t.IndexOfAny(new[] { '.', ';', ':', '!', '?', '—' });
        if (stop > 8) t = t[..stop];
        return t.Length > 0 ? char.ToLowerInvariant(t[0]) + t[1..] : t;
    }
}
