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
        public int Width => Item is List<MapSymbol> shelf ? 2 * shelf.Count - 1
                          : Item is ThoughtNode { Folded: true } ? 2 : 1;
    }

    // Owner of a taken cell: Solid for a node, a note, a run; a parent's id for its own stem, which
    // its other children may share.
    private const int Solid = 0;
    private readonly Dictionary<(int X, int Y), int> _occ = new();
    private readonly List<(int X, int Y)> _occLog = new();
    private int _owners;
    private int _budget;
    private LocationMap.MapCanvas? _layCanvas;

    /// <summary>Starts a frame's layout: what the map holds that no tree may take.</summary>
    private void BeginLayout(LocationMap.MapCanvas canvas)
    {
        _occ.Clear();
        _occLog.Clear();
        _owners = 0;
        _layCanvas = canvas;
        foreach (var way in Frame!.Ways)
            foreach (var spot in canvas.WaySpots(way.Key))
                for (int dx = -1; dx <= 1; dx++) Take(spot.X + dx, spot.Y, Solid);
        if (Frame.Exit && canvas.Exit is { } exit)
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++) Take(exit.X + dx, exit.Y + dy, Solid);
        _occLog.Clear();
    }

    private void Take(int x, int y, int owner)
    {
        if (_occ.ContainsKey((x, y))) return;
        _occ[(x, y)] = owner;
        _occLog.Add((x, y));
    }

    private void Undo(int mark)
    {
        for (int i = _occLog.Count - 1; i >= mark; i--) _occ.Remove(_occLog[i]);
        _occLog.RemoveRange(mark, _occLog.Count - mark);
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
        if (!c.InBounds(x, y) || c.IsCard(x, y) || c.BesideCard(x, y) || c.IsBorder(x, y)) return false;
        if (_occ.TryGetValue((x, y), out var who)) return owner > 0 && who == owner;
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
                                   IReadOnlyList<int>? rows, Func<object, bool> mustShow, ref int missed)
    {
        var spots = new List<Spot>();
        int owner = ++_owners;
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            bool childLive = item is ThoughtNode c
                ? (port != null ? c.Kind == ThoughtNodeKind.Element || c.IsLive
                   : fromElement ? c.IsLive || c.Kind == ThoughtNodeKind.Element : live)
                : live;
            var ink = item is ThoughtNode cn ? BranchInk(cn, childLive) : live ? StemInk : DoneStemInk;
            var spot = new Spot
            {
                Item = item, Live = childLive, Lit = lit, Ink = ink, Px = px, Py = py, Port = port,
                NoteRow = port != null || (noteRow && i == 0),
                Said = said,
            };
            if (Lay(spot, owner, first: i == 0 && port == null, childX, rows)) spots.Add(spot);
            else if (mustShow(item) && Force(spot, owner, childX, rows)) spots.Add(spot);
            else missed++;
        }
        return spots;
    }

    /// <summary>The places a child may take off its parent, best first.</summary>
    private IEnumerable<(int X, int Y)> Candidates(Spot s, bool first, int childX, IReadOnlyList<int>? rows)
    {
        var list = new List<(int X, int Y, float Cost)>();
        if (s.Port != null)
        {
            for (int i = 0; i < rows!.Count; i++)
                for (int dx = 0; dx <= 2; dx++)
                    list.Add((childX + dx, rows[i], i * 0.9f + dx * 1.2f + Crowd(childX + dx, rows[i])));
        }
        else
            for (int dx = 4; dx <= 7; dx++)
                for (int dy = -6; dy <= 6; dy++)
                {
                    int x = s.Px + dx, y = s.Py + dy;
                    float cost = Math.Abs(dy) * 0.8f + (dx - 4) * 1.1f + (dy < 0 ? 0.5f : 0f) + (first && dy != 0 ? 2.5f : 0f);
                    list.Add((x, y, cost + Crowd(x, y)));
                }
        foreach (var (x, y, _) in list.OrderBy(t => t.Cost).ThenBy(t => t.Y).ThenBy(t => t.X)) yield return (x, y);
    }

    /// <summary>
    /// What it costs to stand among what is already laid: a tree reads as branches only with air
    /// between them, so a place beside other nodes, notes or strokes is taken only when a freer one is not.
    /// </summary>
    private float Crowd(int x, int y)
    {
        float c = 0;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 2; dx++)
                if ((dx != 0 || dy != 0) && _occ.ContainsKey((x + dx, y + dy))) c += dy == 0 ? 0.4f : 0.9f;
        return c;
    }

    /// <summary>The cells a child's link takes, with the way the stroke runs through each.</summary>
    private static IEnumerable<(int X, int Y, int Dir, bool Stem)> LinkCells(Spot s, int cx, int cy)
    {
        if (s.Port is { } p)
        {
            int sx = p.Stem >> 1, r0 = p.From >> 1;
            int step = cy >= r0 ? 1 : -1;
            for (int y = r0; y != cy; y += step) yield return (sx, y, V, true);
            yield return (sx, cy, H | V, true);
            for (int x = sx + 1; x < cx; x++) yield return (x, cy, H, false);
            yield break;
        }
        if (cy == s.Py)
        {
            // The first cell is the stem's: the siblings off other rows fork from it.
            for (int x = s.Px + 1; x < cx; x++) yield return (x, cy, H, x == s.Px + 1);
            yield break;
        }
        int stem = s.Px + 1, dir = cy > s.Py ? 1 : -1;
        yield return (stem, s.Py, H | V, true);
        for (int y = s.Py + dir; y != cy; y += dir) yield return (stem, y, V, true);
        yield return (stem, cy, H | V, true);
        for (int x = stem + 1; x < cx; x++) yield return (x, cy, H, false);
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
        int width = s.Width;
        foreach (var (cx, cy) in Candidates(s, first, childX, rows))
        {
            bool fits = true;
            for (int i = 0; i < width && fits; i++) fits = Open(cx + i, cy, i % 2 == 1 && s.Item is List<MapSymbol> ? H : 0);
            if (!fits || !LinkOpen(s, cx, cy, owner)) continue;

            int mark = _occLog.Count;
            s.X = cx; s.Y = cy;
            TakeLink(s, cx, cy, owner);
            for (int i = 0; i < width; i++) Take(cx + i, cy, Solid);
            s.Kids.Clear();
            if (LaySubtree(s, strict: _budget > 0)) return true;
            Undo(mark);
            if (--_budget < 0) _budget = 0;
        }
        return false;
    }

    /// <summary>Puts a spot where it must stand when no place fits: under its parent, over whatever is there.</summary>
    private bool Force(Spot s, int owner, int childX, IReadOnlyList<int>? rows)
    {
        if (s.Port != null)
        {
            if (rows == null || rows.Count == 0) return false;
            s.X = childX; s.Y = rows[^1];
        }
        else { s.X = s.Px + 3; s.Y = s.Py + 1; }
        TakeLink(s, s.X, s.Y, owner);
        for (int i = 0; i < s.Width; i++) Take(s.X + i, s.Y, Solid);
        s.Kids.Clear();
        LaySubtree(s, strict: false);
        return true;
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
        var hanging = Hanging(node);
        if (hanging.Count == 0)
        {
            s.Said = said;
            s.Lit = lit;
            if (!node.Folded) ReserveNote(s);
            return true;
        }
        int missed = 0;
        bool anyFirstOnRow = false;
        var kids = LayChildren(hanging, s.X + s.Width - 1, s.Y, s.Live, said, lit, s.NoteRow,
                               node.Kind == ThoughtNodeKind.Element, null, 0, null,
                               item => !strict, ref missed);
        if (strict && missed > 0) return false;
        s.Kids.AddRange(kids);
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
        if (!s.NoteRow || string.IsNullOrWhiteSpace(s.Said)) return;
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
            DrawLink(s);
            switch (s.Item)
            {
                case ThoughtNode node:
                    Symbol(canvas, s.X, s.Y, NodeGlyph(node), NodeInk(node, s.Live), new NodeSymbol(node));
                    if (node.Folded) FoldMark(canvas, node, s.X + 1, s.Y);
                    break;
                case List<MapSymbol> shelf:
                    PaintShelf(canvas, shelf, s.X, s.Y);
                    break;
            }
            if (s.NoteCells > 0 && s.Said != null)
                _notes.Add((2 * (s.X + s.Width) + 1, 2 * s.Y + 1, s.Said, s.Lit ? NoteInk : DoneNoteInk, _litTree, 2 * s.NoteCells - 1));
            DrawSpots(canvas, s.Kids);
        }
    }

    private void DrawLink(Spot s)
    {
        if (s.Port is { } p)
        {
            Branch(p.Stem, p.From, p.Open, 2 * s.Y + Lane(s.X, s.Y), 2 * s.X - 1, s.Ink);
            return;
        }
        int lane = Hash(s.Px, s.Py, 5) & 1;
        if (s.Y == s.Py)
        {
            Run(2 * s.Px + 2, 2 * s.X - 1, s.Py, s.Ink, wiggle: true);
            return;
        }
        Branch(2 * s.Px + 2, 2 * s.Py + lane, W, 2 * s.Y + Lane(s.X, s.Y), 2 * s.X - 1, s.Ink);
    }
}
