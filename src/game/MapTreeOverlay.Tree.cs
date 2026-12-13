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
    /// <summary>The root that runs on from a way's tip to its line.</summary>
    private static readonly Vector4 FarRootInk = new(0.500f, 0.400f, 0.220f, 1f);
    /// <summary>A way on its line: the concrete way, part of the map.</summary>
    private static readonly Vector4 WaySpotInk = new(0.560f, 0.470f, 0.620f, 1f);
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
        PaintCardMarks(canvas, card, bx, by, alarm: false);
        int w = canvas.CardWidth, h = canvas.CardHeight;
        // The base stands a row above the card's edge: its roots flare down to the edge and along it.
        int tx = bx + w / 2, ty = by - 2;
        _litTree = card.Confronted;
        // Folded by its root: what was drawn a frame ago goes back into the base, tips first.
        if (card.Folded && _wasFolded == false) StartWither();
        _wasFolded = card.Folded;
        _recBase = (tx, ty);
        canvas.Recorder = RecordOp;
        try
        {
            // The base: the member's own glyph, on the card's top edge. A click on it folds the
            // whole tree away, or brings it back.
            Grown("base", null, 1);
            var root = new RootSymbol(card.Area);
            if (Frame.AreaRoots) Symbol(canvas, tx, ty, Config.GlyphSphere.ProtagonistChar, Config.Colors.BrightYellow, root);
            else { canvas.Put(tx, ty, Config.GlyphSphere.ProtagonistChar, Config.Colors.BrightYellow); Took(tx, ty); }
            for (int dx = -1; dx <= 1; dx++) Take(tx + dx, ty, Solid);
            if (card.Folded)
            {
                Symbol(canvas, tx + 1, ty, Config.Symbols.MapFolded, Config.Colors.BrightYellow, root);
                Take(tx + 2, ty, Solid);
            }

            // The roots and what hangs at their tips, before the branches: the trunk keeps clear of them.
            var ways = Frame.Ways.Where(x => x.Here).ToList();
            PaintRoots(canvas, card, ways, bx, by, w, h, tx, ty);

            if (!card.Folded) PaintBranches(canvas, card, ways, tx, ty);
            Flush(canvas);
            canvas.Recorder = null;
            // The frame of a confrontation goes over the roots that cross it, so it stays whole.
            if (card.Confronted) PaintAlarm(canvas, bx, by);
        }
        finally { _litTree = false; canvas.Recorder = null; }
    }

    /// <summary>
    /// The trunk and its branches: everything observed in the area, the ways leaving it once looked
    /// at, and the refusals standing there — each off the trunk at a height of its own, a side each
    /// in turn, growing out and up.
    /// </summary>
    private void PaintBranches(LocationMap.MapCanvas canvas, CardFrame card, List<WayFrame> ways, int tx, int ty)
    {
        var items = new List<object>();
        items.AddRange(card.Roots);
        foreach (var way in ways.Where(x => x.Root != null))
        {
            _glyphOf[way.Root!] = way.Glyph;
            items.Add(way.Root!);
        }
        items.AddRange(card.Strays);
        foreach (var way in ways.Where(x => x.Root is not { Folded: true })) items.AddRange(way.Strays);

        int top = ty - 2;
        var spots = new List<Spot>();
        if (items.Count > 0)
        {
            var rows = Enumerable.Range(0, MaxTreeRows).Select(i => ty - 2 - i).ToList();
            var port = (Stem: 2 * tx, From: 2 * ty - 1, Open: S);
            int missed = 0;
            _budget = LayBudget;
            _upward = true;
            _notesOn = false;
            try
            {
                // The first branch to the side with more room for it, then each side in turn.
                int first = Hash(tx, ty, 11) % 2 == 0 ? -1 : 1;
                spots = LayChildren(items, tx, ty, live: true, said: null, lit: true, noteRow: false,
                                    fromElement: false, port, tx + 2, rows,
                                    item => item is ThoughtNode n && HasBusiness(n), ref missed,
                                    dirOf: i => i % 2 == 0 ? first : -first);
            }
            finally
            {
                _upward = false;
                _notesOn = true;
            }
            foreach (var s in spots)
            {
                s.ParentKey = ("trunk", s.Y);
                top = Math.Min(top, s.Y);
            }
        }
        // Lay out done: what follows draws it.

        // The trunk: the half column of each side up to its highest branch, the two together a
        // trunk that thins where one side's branches end. A bare trunk is short.
        int leftTop = spots.Where(s => s.Dir < 0).Select(s => s.Y).DefaultIfEmpty(ty - 2).Min();
        int rightTop = spots.Where(s => s.Dir > 0).Select(s => s.Y).DefaultIfEmpty(ty - 2).Min();
        object below = "base";
        int height = Math.Max(1, ty - top);
        for (int r = ty - 1; r >= top; r--)
        {
            // Tapering as it climbs: a flare over the base, then a quarter of a cell, then an eighth.
            // Each half column draws its bar against the other, so the trunk stands centred on the
            // avatar (the bars of the right half are a shade wider: the fonts have no wider bar
            // flush right but ▐, and the offset is a sixteenth of a cell).
            int k = ty - 1 - r;
            (char Left, char Right) bar = k == 0 ? ('▐', '▌') : k * 2 < height ? ('▕', '▍') : ('▕', '▏');
            var key = ("trunk", r);
            int grown = Grown(key, below, 2);
            below = key;
            for (int side = 0; side < 2; side++)
            {
                int hx = 2 * tx + side, sideTop = side == 0 ? leftTop : rightTop;
                if (r < sideTop) continue;
                for (int i = 0; i < grown; i++)
                {
                    var half = (hx, 2 * r + 1 - i);
                    _heavy[half] = side == 0 ? bar.Left : bar.Right;
                    // The bottom half opens to the base below it; each half to the one above.
                    if (r == ty - 1 && i == 0) Mark(half, S, TrunkInk);
                    else Join(i == 0 ? (hx, 2 * r + 2) : (hx, 2 * r + 1), half, TrunkInk);
                    if (grown < 2 && !Instant) _sparks.Add(half);
                }
            }
            if (canvas.InBounds(tx, r)) Take(tx, r, Solid);
        }
        _upward = true;
        try { DrawSpots(canvas, spots); }
        finally { _upward = false; }
    }

    /// <summary>
    /// The roots: from the base along the card's top edge to each corner, and down the flanks; at
    /// their tips what is not yet observed in the area, kind by kind, and the ways leaving it. A
    /// way's root runs on from its tip to the way on its line — always from below the base, so it
    /// reads as a root whatever side of the card the line leaves by.
    /// </summary>
    private void PaintRoots(LocationMap.MapCanvas canvas, CardFrame card, List<WayFrame> ways,
                            int bx, int by, int w, int h, int tx, int ty)
    {
        var tips = Tips(card, ways);
        // The rows a tip may hang at on each side, a row apart: where nothing of the map stands.
        List<int> Slots(int x)
        {
            var rows = new List<int>();
            for (int r = by + 1; r <= by + h - 2; r++)
                if (FreeForTip(canvas, x, r) && (rows.Count == 0 || r - rows[^1] >= 2)) rows.Add(r);
            return rows;
        }
        int lx = bx - 2, rx = bx + w + 1;
        var free = new Dictionary<int, List<int>> { [-1] = Slots(lx), [1] = Slots(rx) };
        int room = free[-1].Count + free[1].Count;

        // Too many to hang: the anonymous symbols of the fullest kinds fold into one with a count.
        tips = FoldTips(card, ways, tips, room);

        // A way hangs on the side its line leaves the card by, at the row nearest where it leaves:
        // its root then meets the line a step or two away. The rest share what is left, top first.
        var hung = new Dictionary<int, List<(int Row, Tip Tip)>> { [-1] = new(), [1] = new() };
        foreach (var t in tips.Where(t => t.Way != null))
        {
            var cells = canvas.WayCells(t.Way!.Key);
            int side, want;
            if (cells.Count == 0) { side = hung[-1].Count <= hung[1].Count ? -1 : 1; want = by + h / 2; }
            else
            {
                var exit = cells.OrderBy(c => Math.Max(0, Math.Max(bx - c.X, c.X - (bx + w - 1)))
                                            + Math.Max(0, Math.Max(by - c.Y, c.Y - (by + h - 1)))).First();
                side = exit.X < bx ? -1 : exit.X > bx + w - 1 ? 1 : exit.X < tx ? -1 : 1;
                want = Math.Clamp(exit.Y, by + 1, by + h - 2);
            }
            if (free[side].Count == 0) side = -side;
            if (free[side].Count == 0) continue;
            int row = free[side].OrderBy(r => Math.Abs(r - want)).First();
            free[side].Remove(row);
            hung[side].Add((row, t));
        }
        foreach (var t in tips.Where(t => t.Way == null))
        {
            int side = free[-1].Count == 0 ? 1 : free[1].Count == 0 ? -1 : hung[-1].Count <= hung[1].Count ? -1 : 1;
            if (free[side].Count == 0) break;
            int row = free[side].Min();
            free[side].Remove(row);
            hung[side].Add((row, t));
        }

        PaintRootSide(canvas, hung[-1].OrderBy(x => x.Row).ToList(), -1, bx, tx, ty, lx);
        PaintRootSide(canvas, hung[1].OrderBy(x => x.Row).ToList(), 1, bx + w - 1, tx, ty, rx);
    }

    /// <summary>One side's root, its tips, and the roots run on from them to the ways.</summary>
    private void PaintRootSide(LocationMap.MapCanvas canvas, List<(int Row, Tip Tip)> hung, int dir,
                               int edgeX, int tx, int ty, int tipX)
    {
        if (hung.Count == 0) return;
        var tips = hung.Select(x => x.Tip).ToList();
        var rows = hung.Select(x => x.Row).ToList();
        // The corner's half column: the outer half of the ring cell beside the card.
        int flank = dir < 0 ? 2 * (edgeX - 1) : 2 * (edgeX + 1) + 1;
        // Out of the base a half cell, down to the card's edge, and along it: the foot of the trunk flares.
        int lane = 2 * ty + 3;
        int foot = dir < 0 ? 2 * tx - 1 : 2 * tx + 2;
        var path = new List<(int X, int Y)> { (foot, 2 * ty + 1), (foot, 2 * ty + 2) };
        for (int hx = foot; hx != flank + dir; hx += dir) path.Add((hx, lane));
        int lastRow = rows[tips.Count - 1];
        for (int hy = lane + 1; hy <= 2 * lastRow + 1; hy++) path.Add((flank, hy));
        // A little further down than the last tip, and out: the root's own end, not a corner.
        // The root's own end: on down a little, and out — a root, not a corner.
        path.Add((flank, 2 * lastRow + 2));
        path.Add((flank, 2 * lastRow + 3));
        path.Add((flank + dir, 2 * lastRow + 3));
        var rootKey = ("root", dir);
        int grown = Grown(rootKey, "base", path.Count);
        DrawPath(path, grown, RootInk, dir < 0 ? E : W, 0);
        foreach (var half in path.Take(grown)) TakeCell(half);
        bool rooted = grown >= path.Count;

        for (int i = 0; i < tips.Count; i++)
        {
            var tip = tips[i];
            int r = rows[i];
            int shown = rooted ? Grown(tip.Symbol ?? (object)("knot", tip.Way!.Key), rootKey, 1) : 0;
            Take(tipX, r, Solid);
            for (int c = 1; c <= tip.Count.Length; c++) Take(tipX + dir * c, r, Solid);
            if (shown == 0) continue;
            Mark((flank, 2 * r + 1), dir < 0 ? W : E, RootInk);
            // Its count, read left to right whichever side it hangs on.
            int countX = dir < 0 ? tipX - tip.Count.Length : tipX + 1;
            if (tip.Symbol is { } symbol)
            {
                Symbol(canvas, tipX, r, tip.Glyph, tip.Ink, symbol);
                for (int c = 0; c < tip.Count.Length; c++) Symbol(canvas, countX + c, r, tip.Count[c], tip.Ink, symbol);
            }
            else
            {
                canvas.Put(tipX, r, tip.Glyph, RootInk);
                Took(tipX, r);
            }
            if (tip.Way != null) PaintFarRoot(canvas, tip, tipX, r, dir);
        }
    }

    /// <summary>
    /// The root run on from a way's tip to the way on its line: out from the tip, then round
    /// whatever stands between, crossing the map's lines at right angles and never running along one.
    /// </summary>
    private void PaintFarRoot(LocationMap.MapCanvas canvas, Tip tip, int x, int y, int dir)
    {
        var line = canvas.WayCells(tip.Way!.Key).ToHashSet();
        if (line.Count == 0) return;
        var cells = RouteRoot(canvas, (x, y), dir, line);
        if (cells == null || cells.Count < 2) return;
        // Half cells on the lower lane of each row and the outer lane of each column, a step between cells.
        var path = new List<(int X, int Y)>();
        (int, int) HalfOf((int X, int Y) c) => (2 * c.X + (dir < 0 ? 0 : 1), 2 * c.Y + 1);
        for (int i = 1; i < cells.Count; i++)
        {
            var a = HalfOf(cells[i - 1]);
            var b = HalfOf(cells[i]);
            if (i == 1) path.Add(a);
            // The half between two cells' lanes: one step along, then the other.
            int mx = a.Item1 + Math.Sign(b.Item1 - a.Item1), my = a.Item2 + Math.Sign(b.Item2 - a.Item2);
            if (a.Item1 != b.Item1 && Math.Abs(b.Item1 - a.Item1) > 1) path.Add((mx, a.Item2));
            else if (a.Item2 != b.Item2 && Math.Abs(b.Item2 - a.Item2) > 1) path.Add((a.Item1, my));
            path.Add(b);
        }
        // The tip's own cell holds its symbol: the root leaves from its edge.
        if (path.Count > 0 && path[0].X >> 1 == x && path[0].Y >> 1 == y) path.RemoveAt(0);
        var last = cells[^1];
        var touch = new[] { (last.X + 1, last.Y, E), (last.X - 1, last.Y, W), (last.X, last.Y + 1, S), (last.X, last.Y - 1, N) }
                    .First(t => line.Contains((t.Item1, t.Item2)));
        int toward = touch.Item3;
        var key = ("far", tip.Way!.Key);
        int grown = Grown(key, tip.Symbol ?? (object)("knot", tip.Way.Key), path.Count + 1);
        foreach (var half in path) _dotted.Add(half);
        DrawPath(path, grown, FarRootInk, dir < 0 ? E : W, toward);
        foreach (var c in cells.Skip(1)) Take(c.X, c.Y, Solid);
    }

    /// <summary>
    /// A root's way through the map, cell by cell, from <paramref name="from"/> (leaving it going
    /// <paramref name="dir"/>) to a cell beside the way's <paramref name="line"/>: round cards,
    /// trees and symbols, across other lines and section edges at right angles. Null where none is
    /// short enough.
    /// </summary>
    private List<(int X, int Y)>? RouteRoot(LocationMap.MapCanvas canvas, (int X, int Y) from, int dir, HashSet<(int X, int Y)> line)
    {
        const int Reach = 16;
        int x0 = from.X - Reach, x1 = from.X + Reach, y0 = from.Y - Reach, y1 = from.Y + Reach;
        // A state is a cell and the way it was entered (0 E, 1 S, 2 W, 3 N); a step costs 10 and a turn 4.
        int[] ddx = { 1, 0, -1, 0 }, ddy = { 0, 1, 0, -1 };
        var cost = new Dictionary<(int, int, int), int>();
        var back = new Dictionary<(int, int, int), (int, int, int)>();
        var queue = new PriorityQueue<(int X, int Y, int D), int>();
        var start = (from.X, from.Y, dir < 0 ? 2 : 0);
        cost[start] = 0;
        queue.Enqueue(start, 0);
        // Beside the way's own line, and not on any line: the root meets it, it does not join it.
        bool Beside((int X, int Y) c) => canvas.LineSides(c.X, c.Y) == 0
            && (line.Contains((c.X + 1, c.Y)) || line.Contains((c.X - 1, c.Y)) || line.Contains((c.X, c.Y + 1)) || line.Contains((c.X, c.Y - 1)));
        while (queue.TryDequeue(out var s, out int c))
        {
            if (c != cost[s]) continue;
            if ((s.X, s.Y) != from && Beside((s.X, s.Y)))
            {
                var cells = new List<(int, int)>();
                for (var k = s; ; k = back[k])
                {
                    cells.Add((k.X, k.Y));
                    if (!back.ContainsKey(k)) break;
                }
                cells.Reverse();
                return cells;
            }
            if (c > 10 * 60) break;
            bool straight = (s.X, s.Y) != from && RootStraight(canvas, s.X, s.Y);
            for (int d = 0; d < 4; d++)
            {
                // The first step leaves the tip outward; through a line or an edge a root goes straight.
                if ((s.X, s.Y) == from && d != s.D) continue;
                if (straight && d != s.D) continue;
                int nx = s.X + ddx[d], ny = s.Y + ddy[d];
                if (nx < x0 || nx > x1 || ny < y0 || ny > y1) continue;
                if (!RootOpen(canvas, nx, ny, d)) continue;
                var n = (nx, ny, d);
                int nc = c + 10 + (d != s.D ? 4 : 0);
                if (cost.TryGetValue(n, out int was) && was <= nc) continue;
                cost[n] = nc;
                back[n] = s;
                queue.Enqueue(n, nc);
            }
        }
        return null;
    }

    /// <summary>Whether a root may step into the cell going <paramref name="d"/> (0 E, 1 S, 2 W, 3 N).</summary>
    private bool RootOpen(LocationMap.MapCanvas canvas, int x, int y, int d)
    {
        if (!canvas.InBounds(x, y) || canvas.IsCard(x, y) || canvas.BesideCard(x, y) || _occ.ContainsKey((x, y))) return false;
        bool across = d is 0 or 2;
        switch (canvas.BorderAxis(x, y))
        {
            case 1: return !across;
            case 2: return across;
            case 3: return false;
        }
        int sides = canvas.LineSides(x, y);
        if (sides != 0) return across ? sides == (1 | 4) : sides == (2 | 8);
        char g = canvas.GlyphAt(x, y);
        return g == ' ' || canvas.IsGround(x, y) || LineGlyphs.Contains(g);
    }

    /// <summary>Whether a root must go straight through the cell: a line or a section's edge runs there.</summary>
    private static bool RootStraight(LocationMap.MapCanvas canvas, int x, int y)
        => canvas.LineSides(x, y) != 0 || canvas.BorderAxis(x, y) != 0;

    private bool FreeForTip(LocationMap.MapCanvas canvas, int x, int y)
        => canvas.InBounds(x, y) && !canvas.IsCard(x, y) && !canvas.BesideCard(x, y) && canvas.LineSides(x, y) == 0
           && canvas.BorderAxis(x, y) == 0 && !_occ.ContainsKey((x, y))
           && (canvas.GlyphAt(x, y) == ' ' || canvas.IsGround(x, y));

    private void TakeCell((int X, int Y) half) => Take(half.X >> 1, half.Y >> 1, Solid);

    /// <summary>The spot of a way on its line nearest the area the tree stands in.</summary>
    private LocationMap.WaySpot? SpotOf(LocationMap.MapCanvas canvas, WayFrame way)
    {
        var spots = canvas.WaySpots(way.Key);
        if (spots.Count == 0) return null;
        return spots.FirstOrDefault(p => p.Near != null && Frame.Here != null && p.Near.Id == Frame.Here.Id, spots[0]);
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
        var key = Frame.Here is { } here ? (here.Id, Frame.Active) : ((Guid, PartyMember?)?)null;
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
            // A step to a touching cell is one; across a gap (a line the branch passes under) two.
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
