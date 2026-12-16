// MapTreeOverlay.cs — what the narration draws over the location map: on each card the party's
// tokens and a symbol for everything not yet observed there, and under it the thought trees of the
// member being played.
using System;
using System.Collections.Generic;
using System.Linq;
using OpenTK.Mathematics;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Tree;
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
/// <para><b>Over the lines.</b> A tree is drawn over the map's lines, and on each of its rows what
/// the map had between its first and last cell is taken off (<see cref="Settle"/>), so no line runs
/// through the middle of one. An element the player folded away (<see cref="ThoughtNode.Folded"/>)
/// is drawn alone, with a mark that there is more.</para>
/// </summary>
public sealed class MapTreeOverlay : LocationMap.IMapOverlay
{
    // The game's three hues: grey for what is told, yellow for what a click acts on and for gain,
    // purple for enemies and for what failed.
    private static readonly Vector4 LineInk      = new(0.460f, 0.410f, 0.240f, 1f);
    private static readonly Vector4 DeadInk      = Config.Colors.DarkGray40;
    private static readonly Vector4 DisabledInk  = Config.Colors.DarkGray40;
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

    // The cells of the tree being drawn, and on each of its rows the first and the last of them.
    // A tree is drawn over the map's lines: once it is down, whatever the map had between two of
    // its cells on a row is taken off (Settle), so a line never runs through the middle of one.
    private readonly HashSet<(int X, int Y)> _treeCells = new();
    private readonly Dictionary<int, (int Min, int Max)> _treeSpans = new();

    // While somebody is confronted, the cells left lit: the framed cards, the trees under them and
    // whatever still answers a click. Everything else on the map goes into the shade.
    private readonly HashSet<(int X, int Y)> _lit = new();
    private bool _alarm;
    // The tree being drawn hangs under a confronted card: all of it stays lit, records included.
    private bool _litTree;
    private const float ShadeInk = 0.42f, ShadeGround = 0.55f;
    private bool _tracking;

    // One paint's answers. Nothing the frame is read from moves while it is painted, and the same
    // things are asked of the same nodes at every level of a tree: what hangs from a node, how many
    // rows it takes, whether a branch is live, whether a symbol answers. Each is asked once a paint.
    private bool _painting;
    private readonly Dictionary<ThoughtNode, List<object>> _hanging = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<ThoughtNode, int> _rows = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<ThoughtNode, bool> _live = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<MapSymbol, bool> _enabled = new();

    // The cards of the frame by area, the first of each as the list has them.
    private MapFrame? _cardsOf;
    private int _cardsCounted;
    private readonly Dictionary<Guid, CardFrame> _cardByArea = new();

    private CardFrame? CardFor(Area area)
    {
        if (Frame == null) return null;
        if (!ReferenceEquals(_cardsOf, Frame) || _cardsCounted != Frame.Cards.Count)
        {
            _cardByArea.Clear();
            foreach (var card in Frame.Cards) _cardByArea.TryAdd(card.Area.Id, card);
            _cardsOf = Frame;
            _cardsCounted = Frame.Cards.Count;
        }
        return _cardByArea.TryGetValue(area.Id, out var found) ? found : null;
    }

    public int BandRoom(Area area)
        => CardFor(area)?.Tokens.Count ?? 0;

    // The eye, then a space before the name.
    public int BandLead(Area area)
        => CardFor(area) is { Scene: true } ? 2 : 0;

    public void Paint(LocationMap.MapCanvas canvas)
    {
        if (Frame == null) return;
        ForgetPaint();
        _painting = true;
        try { PaintFrame(canvas); }
        finally
        {
            _painting = false;
            ForgetPaint();
        }
    }

    private void ForgetPaint()
    {
        _hanging.Clear();
        _rows.Clear();
        _live.Clear();
        _enabled.Clear();
    }

    /// <summary>Whether a click on <paramref name="symbol"/> would act now (<see cref="MapFrame.Enabled"/>).</summary>
    private bool Enabled(MapSymbol symbol)
    {
        if (!_painting) return Frame.Enabled(symbol);
        if (_enabled.TryGetValue(symbol, out bool kept)) return kept;
        return _enabled[symbol] = Frame.Enabled(symbol);
    }

    /// <summary>Whether anything under <paramref name="node"/> is still to be done (<see cref="ThoughtNode.IsLive"/>).</summary>
    private bool Live(ThoughtNode node)
    {
        if (!_painting) return node.IsLive;
        if (_live.TryGetValue(node, out bool kept)) return kept;
        return _live[node] = node.IsLive;
    }

    private void PaintFrame(LocationMap.MapCanvas canvas)
    {
        _lit.Clear();
        _alarm = Frame.Cards.Any(c => c.Confronted);
        foreach (var card in Frame.Cards)
            if (canvas.CardOf(card.Area) is { } at)
            {
                if (Frame.Minimal) PaintMinimal(canvas, card, at.X, at.Y);
                else PaintCard(canvas, card, at.X, at.Y);
            }

        // The ways after the cards' trees: theirs are the smaller, and where the pointer goes for one.
        _keepOffCards = true;
        foreach (var way in Frame.Ways)
        {
            var spots = canvas.WaySpots(way.Key);
            if (spots.Count == 0) continue;
            // A long line carries the symbol near each card while the way is unobserved, so it is
            // marked wherever it is looked at from. Observed, it is drawn once, where it was
            // observed from, and its tree does not move.
            var hung = spots.FirstOrDefault(p => p.Near != null && p.Near.Id == way.From?.Id, spots[0]);
            foreach (var spot in spots)
                if (way.Root == null || spot == hung)
                {
                    // Under a confrontation a way is looked at from where the member is held, and
                    // only its symbol at that end answers. The copy a long line carries near its
                    // far card stayed lit and gold in the middle of a greyed map, as though
                    // something over there could be clicked: it is drawn spent, and tagged nothing.
                    if (_alarm && way.Root == null && way.LookedFrom != null && spot.Near != null
                        && spot.Near.Id != way.LookedFrom.Id)
                    {
                        if (!canvas.IsCard(spot.X, spot.Y)) canvas.Put(spot.X, spot.Y, way.Glyph, DisabledInk);
                        continue;
                    }
                    Track();
                    PaintWay(canvas, way, spot.X, spot.Y, spot.Vertical, spot.Up, hang: spot == hung);
                    Settle(canvas);
                }
        }
        _keepOffCards = false;

        // The way out is the map's own glyph; under the pointer it is drawn as any symbol is.
        if (Frame.Exit && canvas.Exit is { } exit)
        {
            canvas.Hit(exit.X, exit.Y, new ExitSymbol());
            if (Frame.Hovered is ExitSymbol) canvas.Put(exit.X, exit.Y, LocationMap.ExitGlyph, HoverInk, HoverGround);
            _lit.Add((exit.X, exit.Y));
        }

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
            Place(canvas, root, x, ref y, live: true);
    }

    private void PaintCard(LocationMap.MapCanvas canvas, CardFrame card, int bx, int by)
    {
        // Tokens, right-aligned on the name's first row.
        for (int i = 0; i < card.Tokens.Count; i++)
        {
            var symbol = new TokenSymbol(card.Tokens[i]);
            int x = bx + canvas.CardWidth - 1 - card.Tokens.Count + i;
            bool active = ReferenceEquals(card.Tokens[i], Frame.Active);
            // Every member wears the party's face, a beast as a person does.
            Symbol(canvas, x, by, Config.GlyphSphere.ProtagonistChar,
                   active ? Config.Colors.BrightYellow : Config.Colors.Ochre, symbol);
        }

        // The scene told here, at the left of the name: read again under the pointer, opened by a click.
        if (card.Scene)
        {
            var eye = new SceneSymbol(card.Area);
            Symbol(canvas, bx + 1, by, Config.Symbols.MapScene, Enabled(eye) ? Config.Colors.BrightYellow : DisabledInk, eye);
        }

        // A confrontation frames the card, under everything else drawn on those cells. The card
        // and its frame stay lit while the rest of the map is shaded.
        if (card.Confronted)
        {
            PaintAlarm(canvas, bx, by);
            for (int y = by - 1; y <= by + canvas.CardHeight; y++)
                for (int x = bx - 1; x <= bx + canvas.CardWidth; x++)
                    _lit.Add((x, y));
        }

        PaintTray(canvas, card, bx + 1, by + 2, canvas.CardWidth - 2);

        // The trunk, and each observed element on a row of its own under the card.
        var hanging = card.Roots.Concat(card.Strays).ToList();
        if (hanging.Count == 0) return;
        _litTree = card.Confronted;
        try { PaintTrees(canvas, card, hanging, bx, by); }
        finally { _litTree = false; }
    }

    /// <summary>The trees under a card: its root symbol, then each observed element on rows of its own.</summary>
    private void PaintTrees(LocationMap.MapCanvas canvas, CardFrame card, List<ThoughtNode> hanging, int bx, int by)
    {

        Track();
        int y = by + canvas.CardHeight, trunk = bx, last = -1;
        // The tree's own root, over everything observed here: the elements branch from under it,
        // and a click on it folds the whole tree away. Folded, it stands alone with the mark that
        // there is more.
        if (Frame.AreaRoots)
        {
            var root = new RootSymbol(card.Area);
            // In the trunk's own ink: the root is where the tree's lines start, not one more thing
            // standing in the place. What says it can be clicked is the pointer over it.
            Symbol(canvas, trunk, y, Config.Symbols.MapRoot, LineInk, root);
            if (card.Folded)
            {
                Symbol(canvas, trunk + 1, y, Config.Symbols.MapFolded, Config.Colors.BrightYellow, root);
                Settle(canvas);
                return;
            }
            last = y++;
        }
        // What does not fit is what is finished: the elements with something left to do come first.
        int room = canvas.TreeRows - (Frame.AreaRoots ? 1 : 0);
        int shown = hanging.Count, used = hanging.Sum(Rows);
        if (used > room)
        {
            hanging = hanging.OrderBy(n => HasBusiness(n) ? 0 : 1).ToList();
            // One row is kept to say how many are not shown.
            shown = 0; used = 0;
            while (shown < hanging.Count && used + Rows(hanging[shown]) <= room - 1)
                used += Rows(hanging[shown++]);
        }
        int hidden = hanging.Count - shown;

        for (int i = 0; i < shown; i++)
        {
            for (int r = last + 1; last >= 0 && r < y; r++) Line(canvas, trunk, r, '│');
            Line(canvas, trunk, y, i == shown - 1 && hidden == 0 ? '└' : '├');
            Line(canvas, trunk + 1, y, '─');
            last = y;
            Place(canvas, hanging[i], trunk + 2, ref y, live: hanging[i].Kind == ThoughtNodeKind.Element || Live(hanging[i]));
        }
        if (hidden > 0)
        {
            for (int r = last + 1; last >= 0 && r < y; r++) Line(canvas, trunk, r, '│');
            string more = $"└ +{hidden}";
            for (int i = 0; i < more.Length; i++)
            {
                canvas.Put(trunk + i, y, more[i], DeadInk);
                Took(trunk + i, y);
            }
        }
        Settle(canvas);
    }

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
            if (canvas.GlyphAt(x, y) == ' ') canvas.Put(x, y, glyph, ink);
            else canvas.Ink(x, y, ink);
        }
        for (int x = x0 + 1; x < x1; x++) { Edge(x, y0, '═'); Edge(x, y1, '═'); }
        for (int y = y0 + 1; y < y1; y++) { Edge(x0, y, '║'); Edge(x1, y, '║'); }
        Edge(x0, y0, '╔'); Edge(x1, y0, '╗'); Edge(x0, y1, '╚'); Edge(x1, y1, '╝');
    }

    /// <summary>Starts taking note of the cells a tree is drawn on.</summary>
    private void Track()
    {
        _treeCells.Clear();
        _treeSpans.Clear();
        _tracking = true;
    }

    private void Took(int x, int y)
    {
        if (_litTree) _lit.Add((x, y));
        if (!_tracking) return;
        _treeCells.Add((x, y));
        _treeSpans[y] = _treeSpans.TryGetValue(y, out var span) ? (Math.Min(span.Min, x), Math.Max(span.Max, x)) : (x, x);
    }

    /// <summary>
    /// The tree is down: on each of its rows, what the map had between its first and its last cell
    /// is taken off. Only there — a line beside a tree, or under a card where no tree reaches, is
    /// left as it was.
    /// </summary>
    private void Settle(LocationMap.MapCanvas canvas)
    {
        _tracking = false;
        foreach (var (y, (min, max)) in _treeSpans)
            for (int x = min + 1; x < max; x++)
                if (!_treeCells.Contains((x, y))) canvas.Blank(x, y);
    }

    /// <summary>The rows <paramref name="node"/> and everything under it are drawn on.</summary>
    private int Rows(ThoughtNode node)
    {
        if (_painting && _rows.TryGetValue(node, out int kept)) return kept;
        int rows = Math.Max(1, Hanging(node).Sum(RowsOf));
        if (_painting) _rows[node] = rows;
        return rows;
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
        bool enabled = Enabled(symbol);
        if (symbol.Kind == ElementKind.Hostile)
            return !enabled ? Config.Colors.DarkPurple : symbol.Known ? Config.Colors.BrightPurple : Config.Colors.LightPurple;
        return !enabled ? DisabledInk : symbol.Known ? Config.Colors.BrightYellow : Config.Colors.GoldYellow;
    }

    // ── A way ────────────────────────────────────────────────────────────────

    /// <summary>
    /// A way's symbol on its line and what hangs from it: its tree once observed, and any refusal to
    /// look at it. Under the symbol where the line runs across — every row a branch off a trunk down
    /// from it — and beside it where the line runs down, the first branch on the symbol's own row.
    /// Above instead of below when <paramref name="up"/>. Only the symbol when not <paramref name="hang"/>:
    /// the far one of a long line's two.
    /// </summary>
    private void PaintWay(LocationMap.MapCanvas canvas, WayFrame way, int x, int y, bool vertical, bool up, bool hang)
    {
        var items = new List<object>();
        if (way.Root is { } root)
        {
            Symbol(canvas, x, y, way.Glyph, NodeInk(root, live: true), new NodeSymbol(root));
            if (root.Folded) FoldMark(canvas, root, x + 1, y);
            items.AddRange(Hanging(root));
        }
        else
        {
            var symbol = new WaySymbol(way.Key);
            Symbol(canvas, x, y, way.Glyph, Enabled(symbol) ? Config.Colors.BrightYellow : DisabledInk, symbol);
        }
        // The refusals to look at the way hang from the same symbol as its tree, and are folded
        // away with it: folding left them standing, a tree put away with its refusals still out.
        if (way.Root is not { Folded: true }) items.AddRange(way.Strays);
        if (!hang || items.Count == 0) return;

        // Where each branch starts: one under another, from the top.
        int total = items.Sum(RowsOf);
        int top = vertical ? (up ? y - total + 1 : y) : (up ? y - total : y + 1);
        int trunk = vertical ? x + 1 : x;
        var starts = new List<int>();
        for (int i = 0, r = top; i < items.Count; r += RowsOf(items[i]), i++) starts.Add(r);

        // The trunk, from the symbol to the furthest branch.
        int first = Math.Min(starts[0], vertical ? y : y + 1), last = Math.Max(starts[^1], vertical ? y : y - 1);
        for (int r = first; r <= last; r++)
        {
            // Under or over the symbol, the trunk runs on to it; beside it, it joins it on its row.
            bool branch = starts.Contains(r);
            bool above = r > first || (!vertical && !up), below = r < last || (!vertical && up);
            char glyph = vertical && r == y
                ? (branch ? (above && below ? '┼' : above ? '┴' : below ? '┬' : '─') : (above && below ? '┤' : above ? '┘' : '┐'))
                : (branch ? (above && below ? '├' : above ? '└' : below ? '┌' : '─') : '│');
            Line(canvas, trunk, r, glyph);
        }

        for (int i = 0; i < items.Count; i++)
        {
            int row = starts[i];
            switch (items[i])
            {
                case ThoughtNode child:
                    Place(canvas, child, trunk + 1, ref row,
                          live: Live(child) || child.Kind == ThoughtNodeKind.Element);
                    break;
                case List<MapSymbol> shelf:
                    PaintShelf(canvas, shelf, trunk + 1, row);
                    break;
            }
        }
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
        if (!_painting) return HangingNow(node);
        if (_hanging.TryGetValue(node, out var kept)) return kept;
        return _hanging[node] = HangingNow(node);
    }

    private List<object> HangingNow(ThoughtNode node)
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
        if (shelf.Count > 0) items.Add(shelf);
        items.AddRange(node.Children);
        return items;
    }

    /// <summary>
    /// Draws <paramref name="node"/> at (<paramref name="x"/>, <paramref name="y"/>) and everything
    /// under it, leaving <paramref name="y"/> on the first row below what was drawn.
    /// </summary>
    private void Place(LocationMap.MapCanvas canvas, ThoughtNode node, int x, ref int y, bool live)
    {
        int row = y;
        Symbol(canvas, x, row, NodeGlyph(node), NodeInk(node, live), new NodeSymbol(node));
        if (node.Folded) FoldMark(canvas, node, x + 1, row);

        var hanging = Hanging(node);
        if (hanging.Count == 0) { y = row + 1; return; }

        int lastCorner = row;
        for (int i = 0; i < hanging.Count; i++)
        {
            int cx;
            if (i == 0)
            {
                // The first follows on the node's own row.
                Line(canvas, x + 1, row, '─');
                cx = x + 2;
            }
            else
            {
                // The others each start a row under it, joined by a line down from the node.
                for (int r = lastCorner + 1; r < y; r++) Line(canvas, x, r, '│');
                Line(canvas, x, y, i == hanging.Count - 1 ? '└' : '├');
                lastCorner = y;
                cx = x + 1;
            }

            switch (hanging[i])
            {
                case ThoughtNode child:
                    // A branch with no act left waiting is the record of a thought, and is dimmed.
                    Place(canvas, child, cx, ref y,
                          live: node.Kind == ThoughtNodeKind.Element ? Live(child) || child.Kind == ThoughtNodeKind.Element : live);
                    break;
                case List<MapSymbol> shelf:
                    PaintShelf(canvas, shelf, cx, y);
                    y++;
                    break;
            }
        }
        if (y <= row) y = row + 1;
    }

    /// <summary>
    /// A shelf: one row, every symbol on it joined to the next by a line — what a node offers next.
    /// </summary>
    private void PaintShelf(LocationMap.MapCanvas canvas, List<MapSymbol> shelf, int x, int y)
    {
        MapSymbol? before = null;
        foreach (var symbol in shelf)
        {
            // Everything on a shelf is joined by a line, one symbol to the next, as a tree's nodes
            // are. A gap left a symbol standing beside the tree and not on it.
            if (before != null) Line(canvas, x - 1, y, '─');
            before = symbol;
            char glyph = symbol switch
            {
                StubSymbol { Kind: StubKind.Think }             => Config.Symbols.MapThink,
                StubSymbol                                      => Config.Symbols.MapSpeak,
                MeansSymbol                                     => Config.Symbols.MapMeans,
                ToolSymbol                                      => Config.Symbols.MapTool,
                _                                               => Config.Symbols.MapContent,
            };
            var ink = !Enabled(symbol) ? DisabledInk
                    : symbol is ContentSymbol ? Config.Colors.GoldYellow : Config.Colors.BrightYellow;
            Symbol(canvas, x, y, glyph, ink, symbol);
            x += 2;
        }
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
                                => Enabled(new NodeSymbol(node)) ? Config.Colors.BrightYellow : Config.Colors.DarkYellow,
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
        bool enabled = Enabled(symbol);
        // Whoever confronts a member beats with the frame round the card, whatever their own ink.
        if (Frame.Confronters.Contains(symbol)) ink = Frame.BeatLit ? AlarmLit : AlarmDark;
        // Under the pointer a symbol is inverted when a click would act on it or it has a text to
        // read; one that answers nothing stays as it is, and only its label says why.
        if (_alarm && enabled) _lit.Add((x, y));
        if (Equals(symbol, Frame.Hovered) && (enabled || symbol is NodeSymbol)) canvas.Put(x, y, glyph, HoverInk, HoverGround);
        // The root of an area's tree is drawn as the trunk is, with no ground of its own: on the
        // lit ground its line-coloured glyph was a brown square with nothing legible in it. It
        // still answers the pointer (inverted above) and the click.
        else canvas.Put(x, y, glyph, ink, enabled && symbol is not RootSymbol ? ClickGround : null);
        canvas.Hit(x, y, symbol);
        Took(x, y);
    }

    /// <summary>The mark beside a folded element: there is more under it, and it is part of the same click.</summary>
    private void FoldMark(LocationMap.MapCanvas canvas, ThoughtNode node, int x, int y)
        => Symbol(canvas, x, y, Config.Symbols.MapFolded, Config.Colors.BrightYellow, new NodeSymbol(node));

    private void Line(LocationMap.MapCanvas canvas, int x, int y, char glyph)
    {
        if (_keepOffCards && canvas.IsCard(x, y)) return;
        canvas.Put(x, y, glyph, LineInk);
        Took(x, y);
    }
}
