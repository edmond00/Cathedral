// MapTreeOverlay.Layout.cs — where a thought tree's nodes stand. The trees are laid out afresh every
// frame on a grid of what is already taken: the cards and the ring round them, the sections' edges,
// the symbols of the ways, the way out, and every tree laid before. Each node tries a few places off
// its parent — on its row, then rows above and below, then a little further out — and keeps the
// first whose node, link and whole subtree fit. A tree may cross a line of the map, never run along
// one, and never covers anything another tree or the map holds.

#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using OpenTK.Mathematics;
using Cathedral.Game.Narrative.Tree;

namespace Cathedral.Game;

public sealed partial class MapTreeOverlay
{
    /// <summary>One thing hung in a tree: a node or a shelf, where it stands, and how it is joined to what it hangs from.</summary>
    private sealed class Spot
    {
        public required object Item;        // ThoughtNode, or List<MapSymbol> (a shelf)
        public int X, Y;
        public bool Live, Lit;
        public string? Said;
        public bool NoteRow;
        public int NoteCells;
        public Vector4 Ink;
        // The link: from a parent node at (Px, Py), or from a port (a stem already running).
        public int Px, Py;
        public (int Stem, int From, int Open)? Port;
        public readonly List<Spot> Kids = new();
        /// <summary>Which way the branch grows: +1 to the right of the trunk, -1 to the left. A spot's cells run that way from X.</summary>
        public int Dir = 1;
        /// <summary>Its place among its parent's children: on a trunk, the height it aims to branch at.</summary>
        public int Order;
        /// <summary>What its growth is kept under, from frame to frame, and what it grows after.</summary>
        public object Key = null!;
        public object? ParentKey;
        public int Width => Item is List<MapSymbol> shelf ? 2 * shelf.Count - 1
                          : Item is ThoughtNode { Folded: true } ? 2 : 1;
        /// <summary>
        /// The half column its link climbs (or falls) from its parent's row, when it is not on that
        /// row: each child off a node has its own, those reaching furthest nearest the node, so every
        /// child is joined to its parent by a branch of its own and no two cross.
        /// </summary>
        public int StemH = int.MinValue;
        /// <summary>On its parent's row with siblings off other rows: its link runs straight, the others fork from it.</summary>
        public bool Plain;
        /// <summary>The outer cell: where its children leave from.</summary>
        public int Tip => X + Dir * (Width - 1);
    }

    /// <summary>The words trailing a branch: off for the tree of thoughts, whose leaves are read under the pointer.</summary>
    private bool _notesOn = true;
    /// <summary>The way children grow off a node: upward, as a tree's branches do, rather than down a page.</summary>
    private bool _upward;

    // Owner of a taken cell: Solid for a node, a note, a run; a parent's id for its own stem, which
    // its other children may share.
    private const int Solid = 0;
    // A cell a symbol of a tree stands on: taken as Solid is, and kept clear round (Spaced).
    private const int NodeCell = -1;
    // What is taken: a cell of the canvas in a flat grid (Vacant where nothing is), anything off the
    // canvas in a dictionary. The layout asks it tens of thousands of times a frame, and a dictionary
    // keyed by cell was most of the cost of laying a big tree out.
    private const int Vacant = int.MinValue;
    private int[] _occ = Array.Empty<int>();
    private int _occW, _occH;
    private readonly Dictionary<(int X, int Y), int> _occOff = new();
    private readonly List<(int X, int Y)> _occLog = new();
    private int _owners;
    private int _budget;
    private LocationMap.MapCanvas? _layCanvas;

    /// <summary>Starts a frame's layout: what the map holds that no tree may take.</summary>
    private void BeginLayout(LocationMap.MapCanvas canvas)
    {
        _occW = Math.Max(0, canvas.Width);
        _occH = Math.Max(0, canvas.Height);
        if (_occ.Length != _occW * _occH) _occ = new int[_occW * _occH];
        Array.Fill(_occ, Vacant);
        _occOff.Clear();
        _occLog.Clear();
        _owners = 0;
        _layCanvas = canvas;
        if (Frame.Exit && canvas.Exit is { } exit)
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++) Take(exit.X + dx, exit.Y + dy, Solid);
        _occLog.Clear();
    }

    /// <summary>Whether a tree took the cell, and whose it is.</summary>
    private bool Taken(int x, int y, out int who)
    {
        if ((uint)x < (uint)_occW && (uint)y < (uint)_occH)
        {
            who = _occ[y * _occW + x];
            return who != Vacant;
        }
        return _occOff.TryGetValue((x, y), out who);
    }

    private void Take(int x, int y, int owner)
    {
        if ((uint)x < (uint)_occW && (uint)y < (uint)_occH)
        {
            int i = y * _occW + x;
            if (_occ[i] != Vacant) return;
            _occ[i] = owner;
        }
        else
        {
            if (_occOff.ContainsKey((x, y))) return;
            _occOff[(x, y)] = owner;
        }
        _occLog.Add((x, y));
    }

    private void Undo(int mark)
    {
        for (int i = _occLog.Count - 1; i >= mark; i--)
        {
            var (x, y) = _occLog[i];
            if ((uint)x < (uint)_occW && (uint)y < (uint)_occH) _occ[y * _occW + x] = Vacant;
            else _occOff.Remove((x, y));
        }
        _occLog.RemoveRange(mark, _occLog.Count - mark);
    }

    // ── What a layout reads, kept for the length of one ──────────────────────
    //
    // Nothing is painted while a tree is laid out, and nothing of the tree changes: what the canvas
    // says of a cell, whether a node is live and what hangs from it are the same at every one of the
    // thousands of tries the layout makes. They are read once and kept until it ends.

    /// <summary>Set while a tree is laid out: the canvas and the tree stand still.</summary>
    private bool _laying;
    // Per cell of the canvas, what Open reads off it: 0 not yet read; else Read, and Blocked (a card
    // or the ring round one), and whether it is open to a node, to a stroke across and to one down.
    private byte[] _openAt = Array.Empty<byte>();
    private const byte Read = 1, Blocked = 2, OpenNode = 4, OpenAcross = 8, OpenDown = 16;
    private readonly Dictionary<ThoughtNode, bool> _liveAt = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<(ThoughtNode Node, bool Upward, bool Compact), List<object>> _hangingAt = new();

    /// <summary>Begins laying a tree out on <paramref name="canvas"/>; <see cref="EndLaying"/> ends it.</summary>
    private void BeginLaying(LocationMap.MapCanvas canvas)
    {
        int cells = Math.Max(0, canvas.Width) * Math.Max(0, canvas.Height);
        if (_openAt.Length != cells) _openAt = new byte[cells];
        else Array.Clear(_openAt);
        _liveAt.Clear();
        _hangingAt.Clear();
        _laying = true;
    }

    private void EndLaying()
    {
        _laying = false;
        _liveAt.Clear();
        _hangingAt.Clear();
    }

    /// <summary><see cref="ThoughtNode.IsLive"/>, read once a layout.</summary>
    private bool LiveOf(ThoughtNode node)
    {
        if (!_laying) return node.IsLive;
        if (!_liveAt.TryGetValue(node, out var live)) _liveAt[node] = live = node.IsLive;
        return live;
    }

    /// <summary><see cref="Hanging"/>, read once a layout for each shape a node's leaves may take.</summary>
    private List<object> HangingOf(ThoughtNode node)
    {
        if (!_laying) return Hanging(node);
        var key = (node, _upward, _compact);
        if (!_hangingAt.TryGetValue(key, out var items)) _hangingAt[key] = items = Hanging(node);
        return items;
    }

    private const int H = 1, V = 2;

    /// <summary>
    /// Whether a tree may use the cell: for a node (<paramref name="dir"/> 0) nothing may be there;
    /// a stroke running across (<see cref="H"/>) or down (<see cref="V"/>) may cross a line of the
    /// map at right angles. <paramref name="owner"/>: a stem's, which its own siblings may share.
    /// </summary>
    private bool Open(int x, int y, int dir, int owner = -1)
    {
        var c = _layCanvas!;
        if (!c.InBounds(x, y)) return false;
        if (_laying && dir is 0 or H or V)
        {
            int i = y * c.Width + x;
            byte m = _openAt[i];
            if (m == 0) _openAt[i] = m = ReadOpen(c, x, y);
            if ((m & Blocked) != 0) return false;
            if (Taken(x, y, out var taker)) return owner > 0 && taker == owner;
            return (m & (dir == 0 ? OpenNode : dir == H ? OpenAcross : OpenDown)) != 0;
        }
        if (c.IsCard(x, y) || c.BesideCard(x, y)) return false;
        if (Taken(x, y, out var who)) return owner > 0 && who == owner;
        return OpenOnCanvas(c, x, y, dir);
    }

    /// <summary>What the canvas says of a cell for <see cref="Open"/>, whatever the trees took.</summary>
    private static byte ReadOpen(LocationMap.MapCanvas c, int x, int y)
    {
        if (c.IsCard(x, y) || c.BesideCard(x, y)) return Read | Blocked;
        byte m = Read;
        if (OpenOnCanvas(c, x, y, 0)) m |= OpenNode;
        if (OpenOnCanvas(c, x, y, H)) m |= OpenAcross;
        if (OpenOnCanvas(c, x, y, V)) m |= OpenDown;
        return m;
    }

    /// <summary>Whether the map's own marks leave a cell (not a card's, nor beside one) to a tree, a node there or a stroke across or down.</summary>
    private static bool OpenOnCanvas(LocationMap.MapCanvas c, int x, int y, int dir)
    {
        // A section's edge is crossed at right angles, as a line is, and nothing stands on one.
        switch (c.BorderAxis(x, y))
        {
            case 1: return dir == V;
            case 2: return dir == H;
            case 3: return false;
        }
        int sides = c.LineSides(x, y);
        if (sides != 0)
        {
            if (dir == H) return sides == (1 | 4);
            if (dir == V) return sides == (2 | 8);
            return false;
        }
        char g = c.GlyphAt(x, y);
        return g == ' ' || c.IsGround(x, y) || LineGlyphs.Contains(g);
    }

    /// <summary>
    /// Lays <paramref name="items"/> as children of a parent node at (<paramref name="px"/>,
    /// <paramref name="py"/>), or off a port when <paramref name="port"/> is given (a stem running
    /// from (<paramref name="px"/>, <paramref name="py"/>), children at <paramref name="childX"/>
    /// on rows <paramref name="rows"/>). Returns the spots laid; an item that cannot be laid is
    /// left out, and counted in <paramref name="missed"/>.
    /// </summary>
    private List<Spot> LayChildren(List<object> items, int px, int py, bool live, string? said, bool lit, bool noteRow,
                                   bool fromElement, (int Stem, int From, int Open)? port, int childX,
                                   IReadOnlyList<int>? rows, Func<object, bool> mustShow, ref int missed,
                                   int dir = 1, object? parentKey = null, Func<int, int>? dirOf = null)
    {
        var spots = new List<Spot>();
        int owner = ++_owners;
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            int d = dirOf?.Invoke(i) ?? dir;
            bool childLive = item is ThoughtNode c
                ? (port != null ? c.Kind == ThoughtNodeKind.Element || LiveOf(c)
                   : fromElement ? LiveOf(c) || c.Kind == ThoughtNodeKind.Element : live)
                : live;
            var ink = item is ThoughtNode cn ? BranchInk(cn, childLive) : live ? StemInk : DoneStemInk;
            var spot = new Spot
            {
                Item = item, Live = childLive, Lit = lit, Ink = ink, Px = px, Py = py, Port = port,
                NoteRow = port != null || (noteRow && i == 0),
                Said = said,
                Dir = d,
                Key = item is ThoughtNode keyed ? keyed
                    : item is List<MapSymbol> { Count: 1 } leaf ? (parentKey ?? (object)"tree", "leaf", leaf[0])
                    : (parentKey ?? (object)"tree", "shelf"),
                ParentKey = parentKey,
                Order = i,
            };
            int cx = port != null && dirOf != null ? px + d * Math.Abs(childX - px) : childX;
            if (port != null && _upward && dirOf != null && rows != null)
            {
                // A branch off the trunk: first in the room over the card, on its own side then the
                // other, its leaves each on a branch fanning off its node; then higher up, still
                // spread; only then on a comb, low and then high. Going straight to the first place
                // where the whole of a big branch fitted sent it to the top of the map on a trunk as
                // tall as the screen; keeping it in the room over the card, combed and then forced
                // there, piled what did not fit on the room's top row, icons on icons.
                bool laid = false;
                foreach (var (side, compact, room) in TrunkTries(d))
                {
                    spot.Dir = side;
                    _compact = compact;
                    _budget = LayBudget;
                    var tried = room ? rows.Take(TrunkRoomRows).ToList() : rows;
                    if (Lay(spot, owner, first: false, px + side * Math.Abs(childX - px), tried)) { laid = true; break; }
                }
                if (!laid)
                {
                    spot.Dir = d;
                    _compact = true;
                    if (mustShow(item) && Force(spot, owner, cx, rows)) laid = true;
                }
                _compact = false;
                if (laid) spots.Add(spot); else missed++;
                continue;
            }
            if (Lay(spot, owner, first: i == 0 && port == null, cx, rows)) spots.Add(spot);
            else if (mustShow(item) && Force(spot, owner, cx, rows)) spots.Add(spot);
            else missed++;
        }
        return spots;
    }

    /// <summary>The rows over a card a branch of its trunk tries first: the room up to the card above it.</summary>
    private const int TrunkRoomRows = LocationMap.TreeRoom - 2;

    /// <summary>
    /// While set, a node's leaves (its <c>?</c>, its means, its implements) are laid on a comb
    /// (<see cref="Comb"/>) rather than each on a branch fanning off the node: the shape a big
    /// branch takes where the room over the card is too small for it spread out.
    /// </summary>
    private bool _compact;

    /// <summary>How many spots of the tree being laid were put where they had to stand, over whatever was there.</summary>
    private int _forced;

    /// <summary>While set, a symbol may stand without the air <see cref="Spaced"/> keeps round it: the last try before one is forced.</summary>
    private bool _loose;

    /// <summary>
    /// How a branch off the trunk is tried, in order: (side, leaves gathered, in the room over the
    /// card only). Spread before gathered: a branch climbs higher with its leaves each on a branch
    /// of its own, with air round every symbol, before they are combed.
    /// </summary>
    private static IEnumerable<(int Side, bool Compact, bool Room)> TrunkTries(int d)
    {
        yield return (d, false, true);
        yield return (-d, false, true);
        yield return (d, false, false);
        yield return (-d, false, false);
        yield return (d, true, true);
        yield return (-d, true, true);
        yield return (d, true, false);
        yield return (-d, true, false);
    }

    /// <summary>
    /// While set, a child looks for its place further off its parent than it otherwise would
    /// (<see cref="Candidates"/>): the try <see cref="Force"/> makes before a spot is put anywhere
    /// with no air round it, or over what is there.
    /// </summary>
    private bool _wide;

    /// <summary>
    /// The places a child may take off its parent where its own cells fit (<see cref="CellsFit"/>),
    /// best first: by cost, then row, then column. No two share a cell, so the order is the whole of
    /// it. A place whose cells do not fit is left out before it is costed: <see cref="Lay"/> undoes
    /// every place it tries and gives up, so the grid each place is tried against is the grid as
    /// it was when <see cref="Lay"/> began, and a place that does not fit now never will.
    /// </summary>
    private List<(int X, int Y, float Cost)> Candidates(Spot s, bool first, int childX, IReadOnlyList<int>? rows)
    {
        var list = new List<(int X, int Y, float Cost)>();
        int d = s.Dir;
        if (s.Port != null)
        {
            // Off a trunk each branch aims at a height of its own, the next one up the other side.
            float aim = _upward ? s.Order : 0;
            for (int i = 0; i < rows!.Count; i++)
                for (int dx = 0; dx <= 2; dx++)
                {
                    int x = childX + d * dx;
                    if (!CellsFit(s, x, rows[i])) continue;
                    float cost = (_upward ? Math.Abs(i - aim) : i) * 0.9f + dx * 1.2f;
                    list.Add((x, rows[i], cost + Crowd(x, rows[i])));
                }
        }
        else if (_upward)
            // A branch grows out and up: the first child a step out and a row higher, the others
            // further up still, and down only where up is taken.
            for (int dx = 3; dx <= (_wide ? 10 : 6); dx++)
                for (int dy = _wide ? -10 : -5; dy <= (_wide ? 6 : 3); dy++)
                {
                    int x = s.Px + d * dx, y = s.Py + dy;
                    if (!CellsFit(s, x, y)) continue;
                    float cost = first ? (dy == -1 ? 0f : dy == 0 ? 0.5f : 0.4f + Math.Abs(dy + 1) * 0.9f)
                                       : Math.Abs(dy + 2) * 0.7f + (dy > 0 ? 1.4f : 0f);
                    cost += (dx - 3) * 1.0f;
                    list.Add((x, y, cost + Crowd(x, y)));
                }
        else
            for (int dx = 4; dx <= (_wide ? 10 : 7); dx++)
                for (int dy = _wide ? -10 : -6; dy <= (_wide ? 10 : 6); dy++)
                {
                    int x = s.Px + dx, y = s.Py + dy;
                    if (!CellsFit(s, x, y)) continue;
                    float cost = Math.Abs(dy) * 0.8f + (dx - 4) * 1.1f + (dy < 0 ? 0.5f : 0f) + (first && dy != 0 ? 2.5f : 0f);
                    list.Add((x, y, cost + Crowd(x, y)));
                }
        list.Sort(ByCost);
        return list;
    }

    private static readonly Comparison<(int X, int Y, float Cost)> ByCost = (a, b) =>
    {
        int c = a.Cost.CompareTo(b.Cost);
        if (c != 0) return c;
        c = a.Y.CompareTo(b.Y);
        return c != 0 ? c : a.X.CompareTo(b.X);
    };

    /// <summary>
    /// What it costs to stand among what is already laid: a tree reads as branches only with air
    /// between them, so a place beside other nodes, notes or strokes is taken only when a freer one is not.
    /// </summary>
    private float Crowd(int x, int y)
    {
        float c = 0;
        if (x >= 2 && x + 3 < _occW && y >= 2 && y + 2 < _occH)
        {
            // Wholly on the canvas, the common case: the same cells in the same order, read
            // straight off the grid.
            int k = 0;
            for (int dy = -2; dy <= 2; dy++)
            {
                int row = (y + dy) * _occW + x;
                for (int dx = -2; dx <= 3; dx++, k++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int who = _occ[row + dx];
                    if (who == Vacant) continue;
                    c += who == NodeCell ? CrowdNodeWeight[k] : CrowdWeight[k];
                }
            }
            return c;
        }
        for (int dy = -2; dy <= 2; dy++)
            for (int dx = -2; dx <= 3; dx++)
            {
                if ((dx == 0 && dy == 0) || !Taken(x + dx, y + dy, out var who)) continue;
                bool near = Math.Abs(dy) <= 1 && dx >= -1 && dx <= 2;
                float w = near ? (dy == 0 ? 0.8f : 1.6f) : 0.35f;
                c += who == NodeCell ? 2 * w : w;
            }
        return c;
    }

    // What each cell round a place weighs in Crowd, row by row from (-2, -2) to (3, 2): beside it a
    // stroke 0.8 on its row and 1.6 on the rows next to it, further off 0.35; a symbol twice that.
    private static readonly float[] CrowdWeight = CrowdWeights(1);
    private static readonly float[] CrowdNodeWeight = CrowdWeights(2);

    private static float[] CrowdWeights(int times)
    {
        var weights = new float[30];
        int k = 0;
        for (int dy = -2; dy <= 2; dy++)
            for (int dx = -2; dx <= 3; dx++, k++)
            {
                bool near = Math.Abs(dy) <= 1 && dx >= -1 && dx <= 2;
                float w = near ? (dy == 0 ? 0.8f : 1.6f) : 0.35f;
                weights[k] = times == 2 ? 2 * w : w;
            }
        return weights;
    }

    /// <summary>
    /// Whether a symbol may stand at the cell for the symbols already laid: none on its row within
    /// two cells, none on the rows above and below within two cells. Siblings stacked a row apart,
    /// their links climbing side by side, read as one tangle; a row and two columns of air between
    /// any two symbols is what lets each be seen on a branch of its own.
    /// </summary>
    private bool Spaced(int x, int y)
    {
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -2; dx <= 2; dx++)
                if ((dx != 0 || dy != 0) && Taken(x + dx, y + dy, out var who) && who == NodeCell) return false;
        return true;
    }

    /// <summary>
    /// The cells a child's link takes, with the way the stroke runs through each. Off a node, the
    /// two columns beside it are its children's stems (each child climbs a half column of its own
    /// there), shared by them and by nothing else.
    /// </summary>
    private static IEnumerable<(int X, int Y, int Dir, bool Stem)> LinkCells(Spot s, int cx, int cy)
    {
        int d = s.Dir;
        if (s.Port is { } p)
        {
            int sx = p.Stem >> 1, r0 = p.From >> 1;
            int step = cy >= r0 ? 1 : -1;
            for (int y = r0; (cy - y) * step > 0; y += step) yield return (sx, y, V, true);
            yield return (sx, cy, H | V, true);
            for (int x = sx + d; (cx - x) * d > 0; x += d) yield return (x, cy, H, false);
            yield break;
        }
        int a = s.Px + d, b = s.Px + 2 * d;
        if (cy == s.Py)
        {
            // The first two cells are the stems': the siblings off other rows fork from them.
            for (int x = a; (cx - x) * d > 0; x += d) yield return (x, cy, H, x == a || x == b);
            yield break;
        }
        int dir = cy > s.Py ? 1 : -1;
        yield return (a, s.Py, H | V, true);
        yield return (b, s.Py, H | V, true);
        for (int y = s.Py + dir; (cy - y) * dir > 0; y += dir)
        {
            yield return (a, y, V, true);
            yield return (b, y, V, true);
        }
        yield return (a, cy, H | V, true);
        yield return (b, cy, H | V, true);
        for (int x = b + d; (cx - x) * d > 0; x += d) yield return (x, cy, H, false);
    }

    /// <summary>
    /// Gives each child of <paramref name="s"/> off its row a half column of its own to climb or
    /// fall by: those reaching furthest the nearest the node, spread over the two columns beside it.
    /// </summary>
    private static void AssignStems(Spot s)
    {
        int d = s.Dir;
        var ups = s.Kids.Where(k => k.Y < s.Y).OrderBy(k => k.Y).ToList();
        var downs = s.Kids.Where(k => k.Y > s.Y).OrderByDescending(k => k.Y).ToList();
        foreach (var group in new[] { ups, downs })
            for (int i = 0; i < group.Count; i++)
            {
                int off = group.Count == 1 ? 0 : (int)Math.Round(i * 3.0 / (group.Count - 1));
                group[i].StemH = d > 0 ? 2 * s.Tip + 2 + off : 2 * s.Tip - 1 - off;
            }
        bool fan = ups.Count + downs.Count > 0;
        foreach (var k in s.Kids.Where(k => k.Y == s.Y)) k.Plain = fan;
    }

    private bool LinkOpen(Spot s, int cx, int cy, int owner)
    {
        foreach (var (x, y, dir, stem) in LinkCells(s, cx, cy))
        {
            int d = dir == (H | V) ? 0 : dir;
            if (!Open(x, y, d, stem ? owner : -1)) return false;
        }
        return true;
    }

    private void TakeLink(Spot s, int cx, int cy, int owner)
    {
        foreach (var (x, y, _, stem) in LinkCells(s, cx, cy)) Take(x, y, stem ? owner : Solid);
    }

    /// <summary>Lays one spot and everything under it; false (and nothing taken) when it does not fit anywhere.</summary>
    private bool Lay(Spot s, int owner, bool first, int childX, IReadOnlyList<int>? rows)
    {
        // Candidates holds only the places whose cells fit; the link is weighed here, in order.
        foreach (var (cx, cy, _) in Candidates(s, first, childX, rows))
        {
            if (!LinkOpen(s, cx, cy, owner)) continue;

            int mark = _occLog.Count;
            s.X = cx; s.Y = cy;
            TakeLink(s, cx, cy, owner);
            TakeCells(s);
            s.Kids.Clear();
            if (LaySubtree(s, strict: _budget > 0)) return true;
            Undo(mark);
            if (--_budget < 0) _budget = 0;
        }
        return false;
    }

    /// <summary>Whether the cells <paramref name="s"/> would stand on from (cx, cy) are open to it, its link aside.</summary>
    private bool CellsFit(Spot s, int cx, int cy)
    {
        int width = s.Width;
        bool fits = true;
        if (s.Item is Comb)
            // The comb's line along its row, and its leaves on the row above, a cell apart.
            for (int i = 0; i < width && fits; i++)
                fits = Open(cx + s.Dir * i, cy, H) && (i % 2 == 1 || Open(cx + s.Dir * i, cy - 1, 0) && (_loose || Spaced(cx + s.Dir * i, cy - 1)));
        else
            for (int i = 0; i < width && fits; i++)
            {
                bool between = i % 2 == 1 && s.Item is List<MapSymbol>;
                fits = Open(cx + s.Dir * i, cy, between ? H : 0) && (between || _loose || Spaced(cx + s.Dir * i, cy));
            }
        return fits;
    }

    /// <summary>Whether a spot <paramref name="width"/> wide, laid from <paramref name="x"/> toward <paramref name="dir"/>, stands inside the canvas.</summary>
    private bool InCanvas(int x, int dir, int width)
    {
        int end = x + dir * (width - 1);
        return Math.Min(x, end) >= 1 && Math.Max(x, end) <= _layCanvas!.Width - 2;
    }

    /// <summary>Puts a spot where it must stand when no place fits: under its parent, over whatever is there.</summary>
    private bool Force(Spot s, int owner, int childX, IReadOnlyList<int>? rows)
    {
        // First further off its parent with the air round it, then anywhere it fits without that
        // air (Spaced), everything under it laid the same way: crowded is better than standing
        // over a card or on top of another branch.
        if (!_wide && s.Port == null)
        {
            _wide = true;
            int budget = _budget;
            _budget = LayBudget;
            try { if (Lay(s, owner, first: false, childX, rows)) return true; }
            finally { _wide = false; _budget = budget; }
        }
        if (!_loose)
        {
            _loose = true;
            _wide = s.Port == null;
            int budget = _budget;
            _budget = LayBudget;
            try { if (Lay(s, owner, first: false, childX, rows)) return true; }
            finally { _loose = false; _wide = false; _budget = budget; }
        }
        _forced++;
        if (s.Port != null)
        {
            if (rows == null || rows.Count == 0) return false;
            // The lowest row whose cells the spot would stand on are free, the link aside: a branch
            // over another's line is read, one over another's symbol hides it.
            s.X = childX;
            s.Y = rows.FirstOrDefault(y => Free(childX, y, s, spaced: true),
                  rows.FirstOrDefault(y => Free(childX, y, s, spaced: false), rows[^1]));
        }
        else
        {
            // Never off the canvas: a symbol there is not drawn, and its link ran on to nothing. A
            // parent at the edge turns its child back the other way rather than over itself: the
            // link runs out from the parent in the child's direction, and one held behind it
            // would be walked for ever.
            if (!InCanvas(s.Px + 3 * s.Dir, s.Dir, s.Width)) s.Dir = -s.Dir;
            s.X = s.Px + 3 * s.Dir; s.Y = s.Py + (_upward ? -1 : 1);
            // Up and out from there to the nearest place its cells are free, with air round them
            // if there is one, else without.
            foreach (bool spaced in new[] { true, false })
            {
                (int X, int Y) near = (-1, -1);
                for (int r = 0; r <= 8 && near.X < 0; r++)
                    near = Enumerable.Range(-r, 2 * r + 1)
                        .SelectMany(dy => new[] { (X: s.Px + (3 + r) * s.Dir, Y: s.Py + dy), (X: s.Px + 3 * s.Dir, Y: s.Py + (_upward ? -1 : 1) - r) })
                        .FirstOrDefault(c => InCanvas(c.X, s.Dir, s.Width) && Free(c.X, c.Y, s, spaced), (X: -1, Y: -1));
                if (near.X < 0) continue;
                (s.X, s.Y) = near;
                break;
            }
        }
        var c = _layCanvas!;
        s.X = s.Dir > 0 ? Math.Clamp(s.X, 1, Math.Max(1, c.Width - 1 - s.Width))
                        : Math.Clamp(s.X, Math.Min(s.Width, c.Width - 2), Math.Max(s.Width, c.Width - 2));
        s.Y = Math.Clamp(s.Y, 1, Math.Max(1, c.Height - 2));
        TakeLink(s, s.X, s.Y, owner);
        TakeCells(s);
        s.Kids.Clear();
        LaySubtree(s, strict: false);
        return true;
    }

    /// <summary>
    /// Whether the cells a spot would stand on from (x, y) are all free, its link aside; with
    /// <paramref name="spaced"/>, with the air round its symbols as well (<see cref="Spaced"/>).
    /// </summary>
    private bool Free(int x, int y, Spot s, bool spaced)
    {
        for (int i = 0; i < s.Width; i++)
        {
            int cx = x + s.Dir * i;
            bool symbol = s.Item is not Comb && (i % 2 == 0 || s.Item is not List<MapSymbol>);
            if (!Open(cx, y, 0) || spaced && symbol && !Spaced(cx, y)) return false;
            if (s.Item is Comb && i % 2 == 0 && (!Open(cx, y - 1, 0) || spaced && !Spaced(cx, y - 1))) return false;
        }
        return true;
    }

    /// <summary>The cells a laid spot stands on: its row, and a comb's leaves on the row above.</summary>
    private void TakeCells(Spot s)
    {
        for (int i = 0; i < s.Width; i++)
        {
            bool symbol = s.Item is not Comb && (i % 2 == 0 || s.Item is not List<MapSymbol>);
            Take(s.X + s.Dir * i, s.Y, symbol ? NodeCell : Solid);
            if (s.Item is Comb && i % 2 == 0) Take(s.X + s.Dir * i, s.Y - 1, NodeCell);
        }
    }

    /// <summary>The children of a laid node, and the note trailing it. With <paramref name="strict"/>, false when any child does not fit.</summary>
    private bool LaySubtree(Spot s, bool strict)
    {
        if (s.Item is not ThoughtNode node)
        {
            ReserveNote(s);
            return true;
        }
        string? said = TextOf(node) ?? s.Said;
        bool lit = s.Lit && s.Live;
        var hanging = HangingOf(node);
        if (hanging.Count == 0)
        {
            s.Said = said;
            s.Lit = lit;
            if (!node.Folded) ReserveNote(s);
            return true;
        }
        int missed = 0;
        bool anyFirstOnRow = false;
        var kids = LayChildren(hanging, s.Tip, s.Y, s.Live, said, lit, s.NoteRow,
                               node.Kind == ThoughtNodeKind.Element, null, 0, null,
                               item => !strict, ref missed, s.Dir, s.Key);
        if (strict && missed > 0) return false;
        s.Kids.AddRange(kids);
        AssignStems(s);
        // The note trails the row's tip: when the first child left the row, it trails the node itself.
        anyFirstOnRow = kids.Count > 0 && kids[0].Y == s.Y;
        if (s.NoteRow && !anyFirstOnRow)
        {
            s.Said = said;
            s.Lit = lit;
            ReserveNote(s);
        }
        return true;
    }

    /// <summary>The cells after a spot on its row its note may take, held so no later tree covers them.</summary>
    private void ReserveNote(Spot s)
    {
        if (!_notesOn || !s.NoteRow || string.IsNullOrWhiteSpace(s.Said)) return;
        int x = s.X + s.Width, n = 0;
        while (n < MaxNoteCells && Open(x + n, s.Y, 0)) n++;
        if (n < MinNoteCells) return;
        s.NoteCells = n;
        for (int i = 0; i < n; i++) Take(x + i, s.Y, Solid);
    }

    private const int MaxNoteCells = 17, MinNoteCells = 5;

    /// <summary>Draws a laid tree: every link, every node, every shelf, and the notes to trail.</summary>
    private void DrawSpots(LocationMap.MapCanvas canvas, IEnumerable<Spot> spots)
    {
        foreach (var s in spots)
        {
            // A spot grows after what it hangs from: its link first, then its symbol at the end of it.
            var link = LinkHalves(s);
            int grown = Grown(s.Key, s.ParentKey, link.Count + 1);
            DrawPath(link, grown, _litSpots?.Contains(s) == true ? HoverStroke : s.Ink, s.Port is { } port ? port.Open : (s.Dir > 0 ? W : E), s.Dir > 0 ? E : W);
            if (grown <= link.Count) continue;
            switch (s.Item)
            {
                case Comb comb:
                    DrawComb(canvas, s, comb);
                    break;
                case ThoughtNode node:
                    Symbol(canvas, s.X, s.Y, NodeGlyphOf(node), NodeInk(node, s.Live), new NodeSymbol(node));
                    if (node.Folded) FoldMark(canvas, node, s.X + s.Dir, s.Y);
                    break;
                case List<MapSymbol> shelf:
                    PaintShelf(canvas, shelf, s.X, s.Y, s.Dir);
                    break;
            }
            if (s.NoteCells > 0 && s.Said != null)
                _notes.Add((2 * (s.X + s.Width) + 1, 2 * s.Y + 1, s.Said, s.Lit ? NoteInk : DoneNoteInk, _litTree, 2 * s.NoteCells - 1));
            DrawSpots(canvas, s.Kids);
        }
    }

    /// <summary>
    /// A comb: its line on the lower half of its row from where its link arrives to the last leaf,
    /// then a short branch up from the line to each leaf, each growing on its own once the line
    /// is whole. Pointed at, the line and the branch of the leaf under the pointer are lit.
    /// </summary>
    private void DrawComb(LocationMap.MapCanvas canvas, Spot s, Comb comb)
    {
        int d = s.Dir, hy = 2 * s.Y + 1;
        int Stem(int i) => 2 * (s.X + 2 * d * i) + (d > 0 ? 0 : 1);
        var line = new List<(int X, int Y)>();
        int first = d > 0 ? 2 * s.X : 2 * s.X + 1, last = Stem(comb.Count - 1);
        for (int hx = first; ((last + d) - hx) * d > 0; hx += d) line.Add((hx, hy));
        bool lit = _litSpots?.Contains(s) == true;
        var lineKey = (s.Key, "comb");
        int grown = Grown(lineKey, s.Key, line.Count);
        DrawPath(line, grown, lit ? HoverStroke : s.Ink, d > 0 ? W : E, 0);
        if (grown < line.Count) return;
        for (int i = 0; i < comb.Count; i++)
        {
            var stub = new List<(int X, int Y)> { (Stem(i), hy), (Stem(i), hy - 1) };
            int g = Grown((s.Key, "leaf", comb[i]), lineKey, stub.Count + 1);
            bool leafLit = lit && (_litWhole || Equals(Frame.Hovered, comb[i]));
            DrawPath(stub, g, leafLit ? HoverStroke : s.Ink, 0, N);
            if (g > stub.Count) PaintLeaf(canvas, comb[i], s.X + 2 * d * i, s.Y - 1);
        }
    }

    /// <summary>
    /// The half cells of a spot's link, from what it hangs from to the spot, in the order it grows.
    /// On a trunk only the run out from the stem: the trunk itself is drawn on its own.
    /// </summary>
    private List<(int X, int Y)> LinkHalves(Spot s)
    {
        int d = s.Dir;
        // The half next to the spot's own cell, on the side it is reached from.
        int end = d > 0 ? 2 * s.X - 1 : 2 * s.X + 2;
        var path = new List<(int, int)>();
        bool comb = s.Item is Comb;
        if (s.Port is { } p)
        {
            int to = 2 * s.Y + (comb ? 1 : Lane(s.X, s.Y));
            // A trunk is two half columns, one for each side's branches.
            int stemH = _upward ? 2 * (p.Stem >> 1) + (d > 0 ? 1 : 0) : p.Stem;
            if (!_upward)
            {
                int dy = to >= p.From ? 1 : -1;
                for (int hy = p.From; (to - hy) * dy > 0; hy += dy) path.Add((stemH, hy));
            }
            path.Add((stemH, to));
            for (int hx = stemH + d; ((end + d) - hx) * d > 0; hx += d) path.Add((hx, to));
            return path;
        }
        int lane = Hash(s.Px, s.Py, 5) & 1;
        int start = d > 0 ? 2 * s.Px + 2 : 2 * s.Px - 1;
        if (s.Y == s.Py)
        {
            // Along the row, stepping once to the other half partway: a hand's line, not a rule's —
            // unless siblings fork off it, when it keeps their lane.
            int h = Hash(start, s.Py, 3), row = 2 * s.Py + (comb ? 1 : s.Plain ? lane : h & 1);
            int n = Math.Abs(end - start) + 1;
            int step = !comb && !s.Plain && n >= 4 && h % 3 != 0 ? 1 + (h >> 2) % (n - 2) : -1;
            for (int i = 0, hx = start; i < n; i++, hx += d)
            {
                path.Add((hx, row));
                if (i == step) { row = row % 2 == 0 ? row + 1 : row - 1; path.Add((hx, row)); }
            }
            return path;
        }
        // Out of the node along its row to the child's own stem, up (or down) it, and along to the child.
        int stem = s.StemH != int.MinValue ? s.StemH : start;
        int from = 2 * s.Py + lane, target = 2 * s.Y + (comb ? 1 : Lane(s.X, s.Y));
        for (int hx = start; (stem - hx) * d > 0; hx += d) path.Add((hx, from));
        int dir = target >= from ? 1 : -1;
        for (int hy = from; (target - hy) * dir > 0; hy += dir) path.Add((stem, hy));
        path.Add((stem, target));
        for (int hx = stem + d; ((end + d) - hx) * d > 0; hx += d) path.Add((hx, target));
        return path;
    }
}
