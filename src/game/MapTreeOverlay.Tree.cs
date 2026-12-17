// MapTreeOverlay.Tree.cs — the tree of thoughts: the one tree the narration draws, the tree of the
// area the member played stands in. Its base is the member's own glyph, standing on the top edge of
// that area's card; its trunk goes up; what has been observed there branches off the trunk, a side
// each in turn, and grows out and up. What is not yet observed hangs at the tips of its roots, which
// leave the base along the card's top edge and go down its flanks — the card is the ground the tree
// stands in. A way leaving the area is a root tip too, and a root runs on from it to the way on its
// line, which is drawn there as the concrete way and answers nothing. The tree grows in front of the
// player, a cell at a time, with a tick.

#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using OpenTK.Mathematics;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Tree;

namespace Cathedral.Game;

public sealed partial class MapTreeOverlay
{
    // ── The palette ──────────────────────────────────────────────────────────
    //
    // The tree is the light thing on the screen and the map the dark one: a gold tree on a violet map.

    /// <summary>The trunk: the brightest of the tree's lines.</summary>
    private static readonly Vector4 TrunkInk   = new(0.900f, 0.760f, 0.400f, 1f);
    /// <summary>A root: a shade darker than a branch.</summary>
    private static readonly Vector4 RootInk    = new(0.640f, 0.520f, 0.280f, 1f);
    /// <summary>A root to come, while the pointer is on what it would reach: dotted, and brighter than a root.</summary>
    private static readonly Vector4 PreviewRootInk = Config.Colors.GoldYellow;
    /// <summary>How much light the map keeps under its violet, and the card the tree stands on.</summary>
    private const float MapLight = 0.74f, HereLight = 0.95f;

    // Set while another card's tray is drawn: dimmed into the map, on no lit ground.
    private bool _plain;
    // Cells drawn that the violet must not take, beside every cell a tree or a symbol took.
    private readonly HashSet<(int X, int Y)> _keepTint = new();
    // The glyph a node is drawn with when not its kind's: a way's root, the letter of what it is.
    private readonly Dictionary<ThoughtNode, char> _glyphOf = new();

    private char NodeGlyphOf(ThoughtNode node) => _glyphOf.TryGetValue(node, out var g) ? g : NodeGlyph(node);

    /// <summary>One thing at a root's tip: a symbol a click observes, or a knot where a root runs on to an observed way.</summary>
    private sealed record Tip(MapSymbol? Symbol, char Glyph, Vector4 Ink, string Count, WayFrame? Way);

    // ── The tree ─────────────────────────────────────────────────────────────

    private void PaintTreeOfThoughts(LocationMap.MapCanvas canvas, CardFrame card, int bx, int by)
    {
        PaintCardMarks(canvas, card, bx, by, alarm: false, here: true);
        PaintHours(canvas, card, bx, by);
        PaintRoutines(canvas, card, bx, by);
        int w = canvas.CardWidth, h = canvas.CardHeight;
        // The base stands in the middle of the card, where a walk brings the member: the trunk goes
        // up out of the card and branches above it; the roots spread inside it, over its picture.
        int tx = bx + w / 2, ty = by + h / 2;
        _litTree = card.Confronted;
        // Folded by its root: what was drawn a frame ago goes back into the base, tips first.
        if (card.Folded && _wasFolded == false) StartWither();
        _wasFolded = card.Folded;
        _recBase = (tx, ty);
        // While a walk is under way nothing of the tree is drawn: the tree that stood goes back into
        // its base as the walk sets out (the walk waits for it), and the tree where it ends grows once
        // the member stands there.
        if (HoldTree)
        {
            if (!_held) StartWither();
            _held = true;
            return;
        }
        _held = false;
        canvas.Recorder = RecordOp;
        try
        {
            // The base: the member's own glyph. A click on it folds the whole tree away, or brings it back.
            Grown("base", null, 1);
            var root = new RootSymbol(card.Area);
            if (Frame.AreaRoots) Symbol(canvas, tx, ty, Config.GlyphSphere.ProtagonistChar, Config.Colors.BrightYellow, root);
            else { canvas.Put(tx, ty, Config.GlyphSphere.ProtagonistChar, Config.Colors.BrightYellow); Took(tx, ty); }
            if (card.Folded)
                Symbol(canvas, tx + 1, ty, Config.Symbols.MapFolded, Config.Colors.BrightYellow, root);

            var ways = Frame.Ways.Where(x => x.Here).ToList();
            var spots = new List<Spot>();
            if (!card.Folded) spots = LayBranches(canvas, card, ways, tx, ty, by);
            // What the pointer is over, and everything it hangs from down to the base.
            var lit = LitChain(spots);
            LitCount = lit.Spots.Count;
            Measure(spots, by);
            // The tips on the card's frame, and the roots inside it.
            PaintRoots(canvas, card, ways, bx, by, w, h, tx, ty, lit.Root);
            // The trunk waits for the first thing observed here: a trunk with nothing on it is not drawn.
            if (!card.Folded && spots.Count > 0) PaintTrunkAndBranches(canvas, spots, tx, ty, by, lit);
            // The symbols drawn, kept before Flush forgets them: the frame of a confrontation runs
            // round the tips standing on it, which stay seen.
            var symbols = card.Confronted ? new HashSet<(int X, int Y)>(_symbolCells) : null;
            Flush(canvas);
            canvas.Recorder = null;
            if (symbols != null) PaintAlarm(canvas, bx, by, symbols);
        }
        finally { _litTree = false; canvas.Recorder = null; }
    }

    /// <summary>
    /// The hours the area is known at, on the card's last row from its left, a cell apart: the hour
    /// it is now in white, the others in gold while a click on one passes the time to it. They are
    /// the card's, not the tree's, and stand while the tree goes back in; painted before the roots,
    /// which pass under them.
    /// </summary>
    private void PaintHours(LocationMap.MapCanvas canvas, CardFrame card, int bx, int by)
    {
        int y = by + canvas.CardHeight - 1;
        for (int i = 0; i < card.Hours.Count; i++)
        {
            var period = card.Hours[i];
            var symbol = new PeriodSymbol(card.Area, period);
            var ink = period == Frame.Now ? Config.Colors.White
                    : Frame.Enabled(symbol) ? Config.Colors.BrightYellow : DisabledInk;
            Symbol(canvas, bx + 1 + 2 * i, y, Config.Symbols.MapPeriod(period), ink, symbol);
        }
    }

    /// <summary>
    /// How the last tree drawn was laid (`inspect map`'s `map tree`): symbols standing on one cell,
    /// symbols touching (side by side or a row apart with no cell between), spots put where they had
    /// to stand over whatever was there, and how many rows over the card the highest symbol stands.
    /// A tree laid as it should be reads `overlaps=0 touching=0 forced=0`.
    /// </summary>
    public (int Overlaps, int Touching, int Forced, int Height) TreeShape { get; private set; }

    private void Measure(List<Spot> spots, int by)
    {
        var cells = new List<(int X, int Y)>();
        void Walk(Spot s)
        {
            switch (s.Item)
            {
                case Comb comb:
                    for (int i = 0; i < comb.Count; i++) cells.Add((s.X + 2 * s.Dir * i, s.Y - 1));
                    break;
                case List<MapSymbol> shelf:
                    for (int i = 0; i < shelf.Count; i++) cells.Add((s.X + 2 * s.Dir * i, s.Y));
                    break;
                default:
                    cells.Add((s.X, s.Y));
                    break;
            }
            foreach (var k in s.Kids) Walk(k);
        }
        foreach (var s in spots) Walk(s);
        int overlaps = cells.Count - cells.Distinct().Count();
        var set = cells.ToHashSet();
        int touching = 0;
        foreach (var (x, y) in set)
            for (int dy = 0; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if ((dy > 0 || dx > 0) && set.Contains((x + dx, y + dy))) touching++;
        int height = cells.Count == 0 ? 0 : by - cells.Min(c => c.Y);
        TreeShape = (overlaps, touching, _forced, height);
    }

    /// <summary>How many spots of the tree the pointer lit in the last frame drawn (`inspect map`'s `map lit`).</summary>
    public int LitCount { get; private set; }

    /// <summary>Set while the member played walks to another area: the tree waits for them to stand there.</summary>
    public bool HoldTree { get; set; }
    private bool _held;

    /// <summary>Whether the last frame drawn already held the tree back: nothing is left to go back in.</summary>
    public bool TreeHeld => _held;

    /// <summary>Whether the tree that was is still going back into its base.</summary>
    public bool Withering => _wither != null;

    /// <summary>
    /// The pointer's light on the tree: the spots from what it is over down to the trunk, the trunk's
    /// row it leaves at, and the root of that branch. <paramref name="Whole"/>: every leaf of the lit
    /// spots is lit too, not only the one pointed at — the pointer is on a knot.
    /// </summary>
    private readonly record struct Lit(HashSet<Spot> Spots, int Row, object? Root, bool Whole = false);

    /// <summary>
    /// The light the hovered symbol casts on the tree: its spot and every spot it hangs from, the
    /// trunk below them, its root. A knot on the frame lights the whole branch of what was observed
    /// there instead: everything that grew from it, the trunk from where it leaves, and its root.
    /// </summary>
    private Lit LitChain(List<Spot> spots)
    {
        var chain = new HashSet<Spot>();
        if (Frame.Hovered is not { } hovered || hovered is NodeSymbol { Node: var bygone } && Frame.Bygone(bygone))
            return new Lit(chain, int.MaxValue, null);
        if (hovered is KnotSymbol knot)
        {
            var branch = spots.FirstOrDefault(s => ReferenceEquals(s.Item, knot.Root));
            if (branch == null) return new Lit(chain, int.MaxValue, RootKeyOf(knot.Root), true);
            void All(Spot s) { chain.Add(s); foreach (var kid in s.Kids) All(kid); }
            All(branch);
            return new Lit(chain, branch.Y, RootKeyOf(knot.Root), true);
        }
        Spot? top = null;
        bool Find(Spot s, Spot trunkChild)
        {
            bool here = s.Item switch
            {
                ThoughtNode n => Equals(new NodeSymbol(n), hovered),
                List<MapSymbol> shelf => shelf.Any(x => Equals(x, hovered)),
                _ => false,
            };
            if (!here)
                foreach (var kid in s.Kids)
                    if (Find(kid, trunkChild)) { here = true; break; }
            if (here) { chain.Add(s); top = trunkChild; }
            return here;
        }
        foreach (var s in spots)
            if (Find(s, s)) break;
        if (top == null) return new Lit(chain, int.MaxValue, null);
        return new Lit(chain, top.Y, top.Item is ThoughtNode n ? RootKeyOf(n) : null);
    }

    /// <summary>What a branch off the trunk is rooted by in the card: the element it is about, or the way's key.</summary>
    private object? RootKeyOf(ThoughtNode node)
    {
        foreach (var way in Frame.Ways)
            if (ReferenceEquals(way.Root, node)) return way.Key;
        return node.Kind == ThoughtNodeKind.Element ? node.Element : null;
    }

    /// <summary>
    /// The branches off the trunk, laid: everything observed in the area, the ways leaving it once
    /// looked at, and the refusals standing there — each off the trunk at a height of its own above
    /// the card, a side each in turn, growing out and up.
    /// </summary>
    private List<Spot> LayBranches(LocationMap.MapCanvas canvas, CardFrame card, List<WayFrame> ways, int tx, int ty, int by)
    {
        var items = new List<object>();
        items.AddRange(card.Roots);
        foreach (var way in ways.Where(x => x.Root != null))
        {
            // On the tree a way is a way, whatever it turned out to be: the general symbol, not the
            // letter (D, S, P…) its tip on the frame wears. The label says which way it is.
            _glyphOf[way.Root!] = Config.Symbols.MapWay;
            items.Add(way.Root!);
        }
        items.AddRange(card.Strays);
        foreach (var way in ways.Where(x => x.Root is not { Folded: true })) items.AddRange(way.Strays);
        if (items.Count == 0) return new List<Spot>();

        // The branches leave the trunk above the card: it stands a row clear of the frame first,
        // a trunk before it is a crown.
        var rows = Enumerable.Range(0, MaxTreeRows).Select(i => by - 3 - i).ToList();
        var port = (Stem: 2 * tx, From: 2 * (by - 3) + 1, Open: S);
        int missed = 0;
        // The trunk's own row over the frame is no branch's.
        if (canvas.InBounds(tx, by - 2)) Take(tx, by - 2, Solid);
        _budget = LayBudget;
        _forced = 0;
        _upward = true;
        _notesOn = false;
        BeginLaying(canvas);
        try
        {
            // The first branch to the side with more room for it, then each side in turn.
            int first = Hash(tx, ty, 11) % 2 == 0 ? -1 : 1;
            var spots = LayChildren(items, tx, ty, live: true, said: null, lit: true, noteRow: false,
                                    fromElement: false, port, tx + 2, rows,
                                    item => item is ThoughtNode n && HasBusiness(n), ref missed,
                                    dirOf: i => i % 2 == 0 ? first : -first);
            foreach (var s in spots) s.ParentKey = ("trunk", s.Y);
            return spots;
        }
        finally
        {
            EndLaying();
            _upward = false;
            _notesOn = true;
        }
    }

    /// <summary>The trunk, from the base up out of the card to its highest branch, and the branches laid off it.</summary>
    private void PaintTrunkAndBranches(LocationMap.MapCanvas canvas, List<Spot> spots, int tx, int ty, int by, Lit lit)
    {
        // The trunk: the half column of each side up to its highest branch, the two together a
        // trunk that thins where one side's branches end. A bare trunk stands just over the card.
        int bare = by - 3;
        int top = spots.Select(s => s.Y).DefaultIfEmpty(bare).Min();
        int leftTop = spots.Where(s => s.Dir < 0).Select(s => s.Y).DefaultIfEmpty(bare).Min();
        int rightTop = spots.Where(s => s.Dir > 0).Select(s => s.Y).DefaultIfEmpty(bare).Min();
        object below = "base";
        int height = Math.Max(1, by - 1 - top);
        for (int r = ty - 1; r >= top; r--)
        {
            // Inside the card the trunk is a stem over the picture, a flare where it leaves the card,
            // then tapering as it climbs: a quarter of a cell, then an eighth. Each half column draws
            // its bar against the other, so the trunk stands centred on the base.
            int k = by - 1 - r;
            (char Left, char Right) bar = r >= by ? ('▕', '▏') : k <= 1 ? ('▐', '▌') : k * 2 < height ? ('▕', '▍') : ('▕', '▏');
            var key = ("trunk", r);
            int grown = Grown(key, below, 2);
            below = key;
            var ink = r >= lit.Row ? HoverStroke : TrunkInk;
            for (int side = 0; side < 2; side++)
            {
                int hx = 2 * tx + side, sideTop = side == 0 ? leftTop : rightTop;
                if (r < by - 1 && r < sideTop) continue;
                for (int i = 0; i < grown; i++)
                {
                    var half = (hx, 2 * r + 1 - i);
                    _heavy[half] = side == 0 ? bar.Left : bar.Right;
                    // The bottom half opens to the base below it; each half to the one above.
                    if (r == ty - 1 && i == 0) Mark(half, S, ink);
                    else Join(i == 0 ? (hx, 2 * r + 2) : (hx, 2 * r + 1), half, ink);
                    if (grown < 2 && !Instant) _sparks.Add(half);
                }
            }
            if (canvas.InBounds(tx, r)) Take(tx, r, Solid);
        }
        _upward = true;
        _litSpots = lit.Spots;
        _litWhole = lit.Whole;
        try { DrawSpots(canvas, spots); }
        finally { _upward = false; _litSpots = null; _litWhole = false; }
    }

    /// <summary>The spots the pointer's light runs through while a tree is drawn.</summary>
    private HashSet<Spot>? _litSpots;

    /// <summary>Whether every leaf of the lit spots is lit, the pointer being on a knot.</summary>
    private bool _litWhole;

    /// <summary>A stroke the pointer's light runs along: from what it is over down to the base, and on along its way.</summary>
    private static readonly Vector4 HoverStroke = Config.Colors.BrightYellow;

    // ── The roots ────────────────────────────────────────────────────────────
    //
    // What is not yet observed stands on the card's frame, a symbol a cell: down its sides, then
    // along its foot, a cell apart while there is room and side by side once there is not. A way
    // stands where its line meets the frame, so the line runs on from it. Each keeps its cell for
    // the visit (_slots): once observed it is a knot there, and a root runs to it inside the card,
    // from the base over the picture, as the branch about it runs off the trunk above.

    /// <summary>Where each thing of an area stands on its card's frame, kept while the card stands where it does.</summary>
    private readonly Dictionary<Guid, ((int X, int Y) Card, Dictionary<object, (int X, int Y)> At)> _slots = new();

    /// <summary>What a tip is kept under: the element a symbol stands for, or the way's key.</summary>
    private static object? SlotKey(Tip tip) => tip.Way != null ? tip.Way.Key
        : tip.Symbol is TraySymbol t ? ElementKinds.ElementOf(t.Anchor) : null;

    /// <summary>
    /// <paramref name="cells"/> ordered so that each comes as far as it can from all before it,
    /// starting nearest <paramref name="first"/>: any first few of them are spread over the whole set.
    /// </summary>
    private static List<(int X, int Y)> Spread(List<(int X, int Y)> cells, (int X, int Y) first)
    {
        var left = new List<(int X, int Y)>(cells);
        var order = new List<(int X, int Y)>();
        static int D((int X, int Y) a, (int X, int Y) b) => (a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y);
        while (left.Count > 0)
        {
            int best = 0, bestD = order.Count == 0 ? int.MaxValue : -1;
            for (int i = 0; i < left.Count; i++)
            {
                int d = order.Count == 0 ? D(left[i], first) : order.Min(o => D(left[i], o));
                if (order.Count == 0 ? d < bestD : d > bestD) { best = i; bestD = d; }
            }
            order.Add(left[best]);
            left.RemoveAt(best);
        }
        return order;
    }

    private void PaintRoots(LocationMap.MapCanvas canvas, CardFrame card, List<WayFrame> ways,
                            int bx, int by, int w, int h, int tx, int ty, object? litRoot)
    {
        int x0 = bx - 1, x1 = bx + w, y0 = by - 1, y1 = by + h;
        bool OnRing(int x, int y) => (x == x0 || x == x1) && y > y0 && y < y1 || (y == y0 || y == y1) && x > x0 && x < x1;

        // The cells of the frame a symbol may take, best first: a cell apart down the sides, then
        // along the foot, then the cells between. Never the top, where the trunk leaves, nor a cell a
        // line runs through: that is a way's.
        var gaps = new List<(int X, int Y)>();
        var between = new List<(int X, int Y)>();
        foreach (int x in new[] { x0, x1 })
            for (int y = by; y < y1; y++) ((y - by) % 2 == 1 ? gaps : between).Add((x, y));
        for (int x = bx; x < x1; x++) ((x - bx) % 2 == 1 ? gaps : between).Add((x, y1));
        if (Frame.TipsAllRound)
        {
            // All round: the top too, clear of the trunk, and the cells a cell apart ordered so that
            // the first few are as far from one another as the ring allows.
            for (int x = bx; x < x1; x++)
                if (Math.Abs(x - tx) > 2) ((x - bx) % 2 == 1 ? gaps : between).Add((x, y0));
            gaps = Spread(gaps.Where(c => canvas.InBounds(c.X, c.Y) && !canvas.IsLine(c.X, c.Y)).ToList(), (x0, ty));
        }
        var order = gaps.Concat(between).Where(c => canvas.InBounds(c.X, c.Y) && !canvas.IsLine(c.X, c.Y)).ToList();

        var tips = Tips(card, ways);
        // What stands here unobserved is drawn once the place has been seen whole, as its picture
        // is: the scene box shows the place first, and its symbols come after it. A knot stays.
        if (!canvas.PictureShown(card.Area)) tips = tips.Where(t => t.Symbol == null).ToList();
        // Where a way's line meets the frame: its symbol stands there, on the line's end.
        (int X, int Y)? PortOf(WayFrame way)
        {
            foreach (var c in canvas.WayCells(way.Key))
                if (OnRing(c.X, c.Y)) return c;
            return null;
        }

        // The cells kept from earlier frames, while the card has not moved.
        var slots = Frame.HereKey ?? card.Area.Id;
        if (!_slots.TryGetValue(slots, out var kept) || kept.Card != (bx, by))
            _slots[slots] = kept = ((bx, by), new Dictionary<object, (int X, int Y)>());
        var at = kept.At;
        // The things observed here keep their cell as a knot, for their root.
        var observed = card.Roots.Where(n => n.Element != null).Select(n => (object)n.Element!).ToHashSet();
        foreach (var way in ways.Where(x => x.Root != null)) observed.Add(way.Key);

        int room = order.Count + tips.Count(t => t.Way != null && PortOf(t.Way) != null) - observed.Count(o => o is not string);
        tips = FoldTips(card, ways, tips, Math.Max(1, room));
        var present = tips.Select(SlotKey).Where(k => k != null).Concat(observed).ToHashSet();
        foreach (var gone in at.Keys.Where(k => !present.Contains(k)).ToList()) at.Remove(gone);

        var taken = new HashSet<(int X, int Y)>();
        (int X, int Y)? Place(object key, WayFrame? way)
        {
            if (way != null && PortOf(way) is { } port)
            {
                // Two ways on one line stand side by side along the frame.
                var cell = taken.Contains(port) ? order.Where(c => !taken.Contains(c))
                    .OrderBy(c => Math.Abs(c.X - port.X) + Math.Abs(c.Y - port.Y)).Cast<(int X, int Y)?>().FirstOrDefault() : port;
                if (cell is { } c0) { taken.Add(c0); at[key] = c0; }
                return cell;
            }
            if (at.TryGetValue(key, out var was) && order.Contains(was) && !taken.Contains(was))
            {
                taken.Add(was);
                return was;
            }
            foreach (var c in order)
                if (!taken.Contains(c) && !at.ContainsValue(c))
                {
                    taken.Add(c);
                    at[key] = c;
                    return c;
                }
            return null;
        }

        // The ways first, at their lines; then what was observed and is kept; then the rest in order.
        var placed = new List<(Tip Tip, (int X, int Y) Cell)>();
        foreach (var t in tips.Where(t => t.Way != null))
            if (Place(t.Way!.Key, t.Way) is { } c) placed.Add((t, c));
        var knots = new List<(object Key, (int X, int Y) Cell)>();
        foreach (var key in observed.Where(o => o is not string))
            if (Place(key, null) is { } c) knots.Add((key, c));
        // What each knot stands for: the root of the branch observed there.
        ThoughtNode? RootAt(object key) => key is string way ? ways.FirstOrDefault(x => x.Key == way)?.Root
            : card.Roots.FirstOrDefault(n => Equals(n.Element, key));
        foreach (var t in tips.Where(t => t.Way == null))
            if (SlotKey(t) is { } key && Place(key, null) is { } c) placed.Add((t, c));
        foreach (var (t, c) in placed.Where(p => p.Tip.Symbol == null)) knots.Add((t.Way!.Key, c));

        // The roots to what was observed, inside the card from the base; the one the pointer's
        // branch grows from lit; and a root to come, dotted, from the base to a symbol pointed at.
        var preview = placed.FirstOrDefault(p => p.Tip.Symbol != null && Equals(p.Tip.Symbol, Frame.Hovered) && Frame.Enabled(p.Tip.Symbol));
        var roots = knots.Select(k => (k.Key, k.Cell, Dotted: false)).ToList();
        if (preview.Tip != null) roots.Add((preview.Tip.Symbol!, preview.Cell, true));
        PaintInnerRoots(canvas, roots, bx, by, w, h, tx, ty, litRoot);

        foreach (var (tip, (x, y)) in placed)
        {
            Grown(tip.Symbol ?? (object)("knot", tip.Way!.Key), "base", 1);
            if (tip.Symbol is { } symbol)
            {
                Symbol(canvas, x, y, tip.Glyph, tip.Ink, symbol);
                // A folded group says how many, outside the frame, read left to right.
                int n = tip.Count.Length;
                for (int c = 0; c < n; c++)
                {
                    var (cx, cy) = x == x0 ? (x - n + c, y) : x == x1 ? (x + 1 + c, y) : y == y0 ? (x + c, y - 1) : (x + c, y + 1);
                    Symbol(canvas, cx, cy, tip.Count[c], tip.Ink, symbol);
                }
            }
            else Knot(canvas, x, y, Equals(tip.Way!.Key, litRoot), RootAt(tip.Way!.Key));
        }
        foreach (var (key, (x, y)) in knots.Where(k => k.Key is not string)) Knot(canvas, x, y, Equals(key, litRoot), RootAt(key));
    }

    /// <summary>
    /// Where a root reaches the frame: the thing observed is a knot there. Under the pointer it
    /// lights the whole branch that grew from it (<see cref="KnotSymbol"/>).
    /// </summary>
    private void Knot(LocationMap.MapCanvas canvas, int x, int y, bool lit, ThoughtNode? root)
    {
        var ink = lit ? HoverStroke : RootInk;
        if (root != null) Symbol(canvas, x, y, '•', ink, new KnotSymbol(root));
        else { canvas.Put(x, y, '•', ink); Took(x, y); }
    }

    /// <summary>A root's ink inside the card, and the dark it is drawn on over the picture.</summary>
    private static readonly Vector4 RootGround = new(0.045f, 0.040f, 0.030f, 1f);

    /// <summary>
    /// The roots inside the card: from the base to each knot on the frame, over the picture, in
    /// half cells on a dark ground. A root leaves the base along its row, turns once toward its knot
    /// and runs straight to it; those reaching further turn nearer the base, so no two cross. Each
    /// grows from the base. The name is not written over: a root passes under its letters.
    /// </summary>
    private void PaintInnerRoots(LocationMap.MapCanvas canvas, List<(object Key, (int X, int Y) Cell, bool Dotted)> roots,
                                 int bx, int by, int w, int h, int tx, int ty, object? litRoot)
    {
        if (roots.Count == 0) return;
        int hx0 = 2 * bx, hx1 = 2 * (bx + w) - 1, hy0 = 2 * by, hy1 = 2 * (by + h) - 1;
        var paths = new List<(List<(int X, int Y)> Path, object Key, bool Dotted, int Open)>();

        // The sides: by side and by way up or down, those reaching further from the base's row turning nearer it.
        foreach (int dir in new[] { -1, 1 })
            foreach (int vert in new[] { -1, 1 })
            {
                var group = roots.Where(r => (r.Cell.X < bx ? -1 : r.Cell.X >= bx + w ? 1 : 0) == dir
                                          && Math.Sign(r.Cell.Y - ty) == vert)
                                 .OrderByDescending(r => Math.Abs(r.Cell.Y - ty)).ToList();
                int inner = dir > 0 ? 2 * tx + 3 : 2 * tx - 2, outer = dir > 0 ? hx1 - 1 : hx0 + 1;
                for (int g = 0; g < group.Count; g++)
                {
                    var (key, (kx, ky), dotted) = group[g];
                    var (i, count) = Rank(group, g);
                    int turn = count == 1 ? (inner + outer) / 2 : inner + (outer - inner) * i / Math.Max(1, count - 1);
                    int lane = 2 * ty + (vert < 0 ? 0 : 1), end = 2 * ky + 1;
                    var path = new List<(int, int)>();
                    for (int hx = dir > 0 ? 2 * tx + 2 : 2 * tx - 1; ((turn + dir) - hx) * dir > 0; hx += dir) path.Add((hx, lane));
                    for (int hy = lane + vert; ((end + vert) - hy) * vert > 0; hy += vert) path.Add((turn, hy));
                    for (int hx = turn + dir; (((dir > 0 ? hx1 + 1 : hx0 - 1)) - hx) * dir > 0; hx += dir) path.Add((hx, end));
                    paths.Add((path, key, dotted, dir > 0 ? E : W));
                }
            }
        // On the base's own row: straight out.
        foreach (var (key, (kx, ky), dotted) in roots.Where(r => r.Cell.Y == ty && (r.Cell.X < bx || r.Cell.X >= bx + w)))
        {
            int dir = kx < bx ? -1 : 1;
            var path = new List<(int, int)>();
            for (int hx = dir > 0 ? 2 * tx + 2 : 2 * tx - 1; (((dir > 0 ? hx1 + 1 : hx0 - 1)) - hx) * dir > 0; hx += dir) path.Add((hx, 2 * ty + 1));
            paths.Add((path, key, dotted, dir > 0 ? E : W));
        }
        // The foot and the top: down (or up) from the base, along to the knot's column, and on to it.
        foreach (int vert in new[] { -1, 1 })
            foreach (int dir in new[] { -1, 1 })
            {
                var group = roots.Where(r => r.Cell.X >= bx && r.Cell.X < bx + w && (vert > 0 ? r.Cell.Y >= by + h : r.Cell.Y < by)
                                          && (r.Cell.X == tx ? dir > 0 : Math.Sign(r.Cell.X - tx) == dir))
                                 .OrderByDescending(r => Math.Abs(r.Cell.X - tx)).ToList();
                for (int g = 0; g < group.Count; g++)
                {
                    var (key, (kx, ky), dotted) = group[g];
                    var (i, count) = Rank(group, g);
                    int column = 2 * kx + (dir > 0 ? 0 : 1);
                    var path = new List<(int, int)>();
                    if (vert > 0)
                    {
                        int inner = 2 * ty + 3, outer = hy1 - 1;
                        int turn = count == 1 ? (inner + outer) / 2 : inner + (outer - inner) * i / Math.Max(1, count - 1);
                        int stem = 2 * tx + (dir > 0 ? 1 : 0);
                        for (int hy = 2 * ty + 2; hy <= turn; hy++) path.Add((stem, hy));
                        for (int hx = stem + dir; ((column + dir) - hx) * dir > 0; hx += dir) path.Add((hx, turn));
                        for (int hy = turn + 1; hy <= hy1; hy++) path.Add((column, hy));
                    }
                    else
                    {
                        // Up to the top: out along the base's row, then straight up beside the trunk.
                        int lane = 2 * ty;
                        for (int hx = dir > 0 ? 2 * tx + 2 : 2 * tx - 1; ((column + dir) - hx) * dir > 0; hx += dir) path.Add((hx, lane));
                        for (int hy = lane - 1; hy >= hy0; hy--) path.Add((column, hy));
                    }
                    paths.Add((path, key, dotted, vert > 0 ? S : N));
                }
            }

        var strokes = new Dictionary<(int X, int Y), (int Mask, Vector4 Ink, bool Dotted)>();
        foreach (var (path, key, dotted, open) in paths)
        {
            if (path.Count == 0) continue;
            int grown = dotted ? path.Count : Grown(("inroot", key), "base", path.Count);
            var ink = Equals(key, litRoot) ? HoverStroke : dotted ? PreviewRootInk : RootInk;
            void Add((int X, int Y) half, int side)
            {
                strokes.TryGetValue(half, out var was);
                strokes[half] = (was.Mask | side, was.Mask == 0 ? ink : Brighter(was.Ink, ink), was.Mask == 0 ? dotted : was.Dotted && dotted);
            }
            int n = Math.Min(grown, path.Count);
            // Out of the base, on to the knot once whole.
            Add(path[0], path[0].X < 2 * tx ? E : path[0].X > 2 * tx + 1 ? W : path[0].Y > 2 * ty + 1 ? N : S);
            for (int i = 1; i < n; i++)
            {
                var (a, b) = (path[i - 1], path[i]);
                int ab = b.X > a.X ? E : b.X < a.X ? W : b.Y > a.Y ? S : N;
                Add(a, ab);
                Add(b, ab switch { E => W, W => E, S => N, _ => S });
            }
            if (n >= path.Count) Add(path[^1], open);
        }
        foreach (var ((hx, hy), (mask, ink, dotted)) in strokes)
        {
            int x = hx >> 1, y = hy >> 1;
            // Under the name's letters and the symbols on the card, the root passes unseen.
            if (!canvas.IsFine(x, y) && canvas.GlyphAt(x, y) != ' ') continue;
            if (_symbolCells.Contains((x, y))) continue;
            // A root to come is dotted: every other half cell of it, where it runs alone.
            if (dotted && ((hx + hy) & 1) == 1 && mask is (E | W) or (N | S)) continue;
            canvas.PutHalf(hx, hy, StrokeGlyph(mask), ink, RootGround);
            _keepTint.Add((x, y));
        }
    }

    /// <summary>
    /// A root's place among those turning in one group: the roots already there keep theirs whatever
    /// the pointer is over, and a root to come takes the place it will have once it is drawn.
    /// </summary>
    private static (int Index, int Count) Rank(List<(object Key, (int X, int Y) Cell, bool Dotted)> group, int g)
    {
        if (group[g].Dotted) return (g, group.Count);
        int index = 0, count = 0;
        for (int j = 0; j < group.Count; j++)
        {
            if (group[j].Dotted) continue;
            if (j < g) index++;
            count++;
        }
        return (index, count);
    }

    /// <summary>What hangs at the roots' tips: one symbol for each thing not yet observed, and the ways leaving the area.</summary>
    private List<Tip> Tips(CardFrame card, List<WayFrame> ways)
    {
        var tips = new List<Tip>();
        // Kind by kind, as the tray: the remembered first, then the unknown, those the same mind would
        // look at side by side, then those a mind refused.
        foreach (var kind in ElementKinds.All)
        {
            var ofKind = card.Tray.Where(t => t.Kind == kind).ToList();
            var ordered = ofKind.Where(t => t.Known && !t.Spent)
                .Concat(ofKind.Where(t => !t.Known && !t.Spent).GroupBy(t => t.Mind).SelectMany(g => g))
                .Concat(ofKind.Where(t => t.Spent));
            foreach (var t in ordered)
                tips.Add(new Tip(t, ElementKinds.Glyph(t.Kind), TrayInk(t), "", null));
        }
        foreach (var way in ways)
            if (way.Root == null)
            {
                var symbol = new WaySymbol(way.Key);
                tips.Add(new Tip(symbol, way.Glyph, Frame.Enabled(symbol) ? Config.Colors.BrightYellow : DisabledInk, "", way));
            }
            else tips.Add(new Tip(null, '•', RootInk, "", way));
        return tips;
    }

    /// <summary>
    /// When there are more tips than rows to hang them, the unknown symbols one mind would look at
    /// fold into one with a count — it stands for the first of them, the one that fits the mind best —
    /// as do those a mind refused, the fullest group first, as the tray folds them. What still does
    /// not fit is left off: the roots of the ways first keep their place.
    /// </summary>
    private List<Tip> FoldTips(CardFrame card, List<WayFrame> ways, List<Tip> tips, int room)
    {
        while (tips.Count > room)
        {
            var fullest = tips.Where(t => t.Count == "" && t.Symbol is TraySymbol { Known: false } ts)
                .GroupBy(t => { var ts = (TraySymbol)t.Symbol!; return (ts.Kind, ts.Spent ? null : ts.Mind, ts.Spent); })
                .Where(g => g.Count() > 1).OrderByDescending(g => g.Count()).FirstOrDefault();
            if (fullest == null) break;
            var group = fullest.ToList();
            int at = tips.IndexOf(group[0]);
            tips.RemoveAll(group.Contains);
            tips.Insert(at, group[0] with { Count = group.Count.ToString() });
        }
        if (tips.Count > room)
        {
            var keep = tips.Where(t => t.Way != null).Take(room).ToList();
            keep.InsertRange(0, tips.Where(t => t.Way == null).Take(Math.Max(0, room - keep.Count)));
            tips = keep;
        }
        return tips;
    }

    // ── Growing ──────────────────────────────────────────────────────────────
    //
    // Every piece of the tree — the trunk row by row, a root, the link to a node with the node at
    // its end — is kept by a key from frame to frame, and grows only once what it hangs from is
    // whole: the trunk from the base, a branch from the trunk's row it leaves at, a node from its
    // parent. A piece seen before is drawn whole at once, so only what is new grows. The clock runs
    // only while the map has the screen, and a tick sounds as cells come.

    private sealed class Growth { public double Start = -1; public int Shown; public bool Done; }

    private readonly Dictionary<object, Growth> _growth = new();
    private readonly HashSet<object> _growthSeen = new();
    private double _clock;
    private long _lastPaintMs = -1;
    private double _lastTickClock = -1;
    private int _freshHalves;
    private (Guid Area, PartyMember? Member)? _growthFor;
    private bool _tickDue;

    /// <summary>Half cells a second the tree grows by.</summary>
    private const double GrowRate = 42;
    /// <summary>The shortest gap between two ticks, in milliseconds: a run of them at the growth's pace is a buzz.</summary>
    private const double TickGapMs = 38;

    /// <summary>Set while something holds the screen over the map (a box, a popup): the tree waits.</summary>
    public bool GrowthPaused { get; set; }

    /// <summary>Under <c>--cli</c> (not <c>--record</c>) the tree is whole at once, as a walk is.</summary>
    private static bool Instant => Cli.CliMode.IsActive && !Record.RecordMode.IsActive && !Config.Debug.TreeGrowthForced;

    /// <summary>Whether a tick is due: cells grew since the last one, and it is far enough behind. Read once a frame.</summary>
    public bool TakeTick()
    {
        bool due = _tickDue;
        _tickDue = false;
        return due;
    }

    /// <summary>Whether any of the tree is still growing.</summary>
    public bool Growing => _growth.Values.Any(g => !g.Done && g.Start >= 0);

    private void BeginGrowth()
    {
        long now = Environment.TickCount64;
        if (_lastPaintMs >= 0 && !GrowthPaused) _clock += Math.Min(120, now - _lastPaintMs);
        _lastPaintMs = now;
        _growthSeen.Clear();
        _freshHalves = 0;
        // What the tree drew last frame is kept, to be drawn going back in if it is put away now.
        (_prevRec, _rec) = (_rec, _prevRec);
        _rec.Clear();
        _prevBase = _recBase;
        // Another area or another member: the tree that was goes back into its base, and the tree
        // there grows from its base again once it has.
        var key = Frame.Here is { } here ? (Frame.HereKey ?? here.Id, Frame.Active) : ((Guid, PartyMember?)?)null;
        if (key != _growthFor)
        {
            if (_growthFor != null) StartWither();
            _growth.Clear();
            _growthFor = key;
            _wasFolded = null;
        }
    }

    private void EndGrowth()
    {
        // A piece not drawn this frame is gone, or folded away: drawn again, it grows again.
        foreach (var gone in _growth.Keys.Where(k => !_growthSeen.Contains(k)).ToList()) _growth.Remove(gone);
        if (_freshHalves > 0 && !Instant && _clock - _lastTickClock >= TickGapMs)
        {
            _tickDue = true;
            _lastTickClock = _clock;
        }
    }

    /// <summary>How much of a piece of <paramref name="length"/> half cells is shown now.</summary>
    private int Grown(object key, object? parent, int length)
    {
        _growthSeen.Add(key);
        if (Instant) return length;
        // Nothing grows while the tree that was is still going back in.
        if (_wither != null) return 0;
        if (!_growth.TryGetValue(key, out var g)) _growth[key] = g = new Growth();
        if (g.Done) return length;
        if (parent != null && (!_growth.TryGetValue(parent, out var p) || !p.Done)) return 0;
        if (g.Start < 0) g.Start = _clock;
        int shown = Math.Min(length, 1 + (int)((_clock - g.Start) * GrowRate / 1000.0));
        if (shown > g.Shown)
        {
            _freshHalves += shown - g.Shown;
            g.Shown = shown;
        }
        if (shown >= length) g.Done = true;
        return shown;
    }

    // ── Withering: the tree going back into its base ─────────────────────────

    private readonly record struct Op(bool Half, int X, int Y, char Ch, Vector4 Fg, Vector4? Bg)
    {
        public (int X, int Y) Cell => Half ? (X >> 1, Y >> 1) : (X, Y);
    }

    private sealed class Wither
    {
        public readonly List<(Op Op, int Dist)> Ops = new();
        public int Max;
        public double Start;
        public int Shown = -1;
    }

    // Everything the tree drew this frame and the frame before, and where its base stood.
    private List<Op> _rec = new(), _prevRec = new();
    private (int X, int Y) _recBase, _prevBase;
    private Wither? _wither;
    // Whether the tree here was folded by its root last frame; null when it was not drawn.
    private bool? _wasFolded;

    /// <summary>Steps away from the base a second the tree goes back in by: faster than it grows.</summary>
    private const double WitherRate = 30;

    private void RecordOp(bool half, int x, int y, char ch, Vector4 fg, Vector4? bg) => _rec.Add(new Op(half, x, y, ch, fg, bg));

    /// <summary>
    /// Puts away the tree drawn a frame ago: each of its cells is ranked by how far from the base it
    /// is along the tree (a step to a touching cell, or two across a gap), and the cells furthest out go first. A cell
    /// nothing joins to the base goes with the first.
    /// </summary>
    private void StartWither()
    {
        if (Instant || _prevRec.Count == 0) { _wither = null; return; }
        var cells = _prevRec.Select(o => o.Cell).ToHashSet();
        var dist = new Dictionary<(int, int), int>();
        var queue = new PriorityQueue<(int X, int Y), int>();
        var start = cells.Contains(_prevBase) ? _prevBase
                  : cells.OrderBy(c => Math.Abs(c.Item1 - _prevBase.X) + Math.Abs(c.Item2 - _prevBase.Y)).First();
        dist[start] = 0;
        queue.Enqueue(start, 0);
        while (queue.TryDequeue(out var c, out int at))
        {
            if (at > dist[c]) continue;
            // A step to a touching cell is one; across a gap (a cell the tree did not draw) two.
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                {
                    var n = (c.X + dx, c.Y + dy);
                    if (!cells.Contains(n)) continue;
                    int d = at + (Math.Abs(dx) <= 1 && Math.Abs(dy) <= 1 ? 1 : 2);
                    if (dist.TryGetValue(n, out var old) && old <= d) continue;
                    dist[n] = d;
                    queue.Enqueue(n, d);
                }
        }
        int max = dist.Values.DefaultIfEmpty(0).Max();
        var w = new Wither { Max = max + 1, Start = _clock };
        foreach (var op in _prevRec) w.Ops.Add((op, dist.TryGetValue(op.Cell, out var d) ? d : max + 1));
        _wither = w;
    }

    /// <summary>
    /// Draws what is left of the tree going back in, where nothing of the tree now drawn stands, and
    /// ends it once it is all in. Each step back ticks as a step of growth does.
    /// </summary>
    private void PaintWither(LocationMap.MapCanvas canvas)
    {
        if (_wither is not { } w) return;
        if (Instant) { _wither = null; return; }
        int cutoff = w.Max - (int)((_clock - w.Start) * WitherRate / 1000.0);
        if (cutoff < 0) { _wither = null; return; }
        if (w.Shown >= 0 && cutoff < w.Shown) _freshHalves += w.Shown - cutoff;
        w.Shown = cutoff;
        var now = _rec.Select(o => o.Cell).ToHashSet();
        foreach (var (op, d) in w.Ops)
        {
            if (d > cutoff || now.Contains(op.Cell)) continue;
            if (op.Half) canvas.PutHalf(op.X, op.Y, op.Ch, op.Fg, op.Bg);
            else canvas.Put(op.X, op.Y, op.Ch, op.Fg, op.Bg);
            _keepTint.Add(op.Cell);
        }
    }

    /// <summary>
    /// Marks the first <paramref name="grown"/> half cells of a path: open at its start to what it
    /// leaves, and at its end to what it reaches once whole. Its growing end is lit.
    /// </summary>
    private void DrawPath(List<(int X, int Y)> path, int grown, Vector4 ink, int openStart, int openEnd)
    {
        int n = Math.Min(grown, path.Count);
        if (n <= 0) return;
        if (openStart != 0) Mark(path[0], openStart, ink);
        for (int i = 1; i < n; i++) Join(path[i - 1], path[i], ink);
        if (grown > path.Count) { if (openEnd != 0) Mark(path[^1], openEnd, ink); }
        else if (!Instant) _sparks.Add(path[n - 1]);
    }
}
