#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

// ── Works: a mind drawn as a work of its medium, or as a history piece ──
//
// The minds of an art (print, mosaic, fresco, painting, tapestry, ink, stained glass, bronze, statuary,
// marble, relief, and Iconology over them all) are not a symbol in a frame shared with four hundred
// minds: each is drawn as a work in its own medium, the medium's technique being what says the mind —
// tesserae, a woodcut's hatching, plaster with its day seams, a woven weft, lead lines and the light
// they throw (Frames.Works.Flat.cs, .Craft.cs, .Stone.cs; the recipes in Works.cs).
//
// An iconography (Iconography.cs) is drawn the same way, as a history piece: its subject's name
// written on it, and a treatment that says how the image it was learnt from takes the subject — a
// triumphal arch, a placard, an epitaph, a defaced panel, an embroidered chronicle (Frames.History.cs).
//
// A work draws the whole picture, frame and ground included, so it is not one of the frames a sigil
// is set in: its recipe carries the drawing (MindRecipe.Work) and Frame.Work, which nothing drafts.

public static partial class Frames
{
    /// <summary>Draws a mind that is a work (<see cref="MindRecipe.Work"/>): the drawing is all of it.</summary>
    static Art DrawWork(MindRecipe m, int w, int h, out string lookName)
    {
        var c = new Canvas(w, h, Minds.Hash(m.Id));   // one mind, one picture: a fixed asset
        var v = new V(c, Frame.Work) { Main = m.Main, Accent = m.Accent };
        // A little of the glitch every picture has, which a work may take further or take back.
        var grit = new Converter.Grit { GlitchBands = 1, Tear = 0.1f, Dropout = 0.008f, Corrupt = 0.004f };
        lookName = m.Work(v, grit);
        return Converter.Convert(c, grit, lookName == "" ? m.Name : $"{m.Name} · {lookName}");
    }

    static float Sat(float x) => Math.Clamp(x, 0, 1);

    /// <summary>A symbol at (x, y) on the stage, s its size as a sigil's would be.</summary>
    static void PutSym(V v, SymDef def, float x, float y, float s, float turn = 0, bool mirror = false)
    {
        Stage(v);
        Sigils.Put(v, new Dictionary<Role, byte>(), def, x, y, s * Sigils.Fit(def), turn, mirror);
    }

    static void PutSym(V v, Sym sym, float x, float y, float s, float turn = 0, bool mirror = false)
        => PutSym(v, Symbols.Of(sym), x, y, s, turn, mirror);

    /// <summary>Where a point of a symbol (in its own -1..1) lands on the stage, drawn by <see cref="PutSym(V, SymDef, float, float, float, float, bool)"/> at (x, y), size s.</summary>
    static (float x, float y) SymAt(SymDef def, float x, float y, float s, float px, float py)
    {
        var (x0, y0, x1, y1) = def.Extent;
        float k = s * Sigils.Fit(def);
        return (x + (px - (x0 + x1) / 2) * k, y + (py - (y0 + y1) / 2) * k);
    }

    /// <summary>The line a cell's edge of the motif runs along, read off which of its sub-pixels the motif covers.</summary>
    static char EdgeGlyph(V v, int cx, int cy)
    {
        float gx = 0, gy = 0;
        for (int j = 0; j < Canvas.S; j++)
            for (int i = 0; i < Canvas.S; i++)
                if (v.C.Px[(cy * Canvas.S + j) * v.C.PW + cx * Canvas.S + i].M >= v.MotifFrom) { gx += i - 1.5f; gy += j - 1.5f; }
        if (MathF.Abs(gx) > 2 * MathF.Abs(gy)) return '|';
        if (MathF.Abs(gy) > 2 * MathF.Abs(gx)) return gy > 0 ? '_' : '-';
        return gx * gy > 0 ? '/' : '\\';
    }

    /// <summary>The block glyph whose quarters are lit where the cell's sub-pixels pass the test: each
    /// quarter of the cell is on when at least <paramref name="min"/> of its four sub-pixels do. A blank
    /// for none, a full block for all; a silhouette cut in these keeps its outline where a cell's mean
    /// would round it to a slab.</summary>
    static char Quarters(V v, int cx, int cy, Func<Px, bool> on, int min = 2)
        => QuartersAt(v, cx, cy, i => on(v.C.Px[i]), min);

    /// <summary><see cref="Quarters"/> by the index of each sub-pixel, for a test on something kept beside the canvas.</summary>
    static char QuartersAt(V v, int cx, int cy, Func<int, bool> on, int min = 2)
    {
        int bits = 0;
        for (int q = 0; q < 4; q++)
        {
            int qx = (q & 1) * 2, qy = (q >> 1) * 2, n = 0;
            for (int j = 0; j < 2; j++)
                for (int i = 0; i < 2; i++)
                    if (on((cy * Canvas.S + qy + j) * v.C.PW + cx * Canvas.S + qx + i)) n++;
            if (n >= min) bits |= 1 << q;
        }
        return QuarterGlyphs[bits];
    }

    // Upper left 1, upper right 2, lower left 4, lower right 8.
    static readonly char[] QuarterGlyphs = { ' ', '▘', '▝', '▀', '▖', '▌', '▞', '▛', '▗', '▚', '▐', '▜', '▄', '▙', '▟', '█' };

    /// <summary>Every cell's mean (<see cref="Cell"/>), read once.</summary>
    static (float L, float Y, float P, byte M, int motif)[] Cells(V v)
    {
        var cells = new (float L, float Y, float P, byte M, int motif)[v.W * v.H];
        for (int cy = 0; cy < v.H; cy++)
            for (int cx = 0; cx < v.W; cx++) cells[cy * v.W + cx] = Cell(v, cx, cy);
        return cells;
    }

    /// <summary>The mean light and tints of a cell, the material most of it is, and how many of its sub-pixels are the motif.</summary>
    static (float L, float Y, float P, byte M, int motif) Cell(V v, int cx, int cy)
    {
        float l = 0, y = 0, p = 0; int motif = 0;
        var count = new Dictionary<byte, int>();
        for (int j = 0; j < Canvas.S; j++)
            for (int i = 0; i < Canvas.S; i++)
            {
                var px = v.C.Px[(cy * Canvas.S + j) * v.C.PW + cx * Canvas.S + i];
                l += px.L; y += px.Y; p += px.P;
                count[px.M] = count.GetValueOrDefault(px.M) + 1;
                if (px.M >= v.MotifFrom) motif++;
            }
        const float n = Canvas.S * Canvas.S;
        // The commonest material, the lowest of a tie: a dictionary's order is no rule.
        byte m = count.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).First().Key;
        return (l / n, y / n, p / n, m, motif);
    }

    /// <summary>Distance from the motif, in cells, per cell (0 on it).</summary>
    static float[] CellDistance(V v)
    {
        var d = v.MotifDistance();
        var outp = new float[v.W * v.H];
        for (int cy = 0; cy < v.H; cy++)
            for (int cx = 0; cx < v.W; cx++)
            {
                float best = float.MaxValue;
                for (int j = 0; j < Canvas.S; j++)
                    for (int i = 0; i < Canvas.S; i++)
                        best = MathF.Min(best, d[(cy * Canvas.S + j) * v.C.PW + cx * Canvas.S + i]);
                outp[cy * v.W + cx] = best / Canvas.S;
            }
        return outp;
    }

    /// <summary>Text centred on a row (on column <paramref name="cx"/>, the middle by default), in cells.</summary>
    static void Title(V v, int row, string s, float l, Hue h, float k = 0.8f, int cx = -1)
    {
        var (ty, tp) = v.T(h, k);
        int x = (cx < 0 ? v.W / 2 : cx) - s.Length / 2;
        v.C.StampText(x, row, s, l, ty, tp);
    }

    /// <summary>
    /// A name to be written in a box <paramref name="width"/> cells wide, in capitals, on at most
    /// <paramref name="lines"/> lines: broken between words, a word longer than a line cut, and the last
    /// line ended with an ellipsis where the name runs on. A subject's name is made by the world's
    /// history and may be of any length; a picture's box is not.
    /// </summary>
    internal static List<string> Wrap(string text, int width, int lines)
    {
        var words = (text ?? "").ToUpperInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var outp = new List<string>();
        var line = "";
        int i = 0;
        for (; i < words.Length; i++)
        {
            var word = words[i].Length > width ? words[i][..width] : words[i];
            if (line.Length == 0) line = word;
            else if (line.Length + 1 + word.Length <= width) line += " " + word;
            else
            {
                outp.Add(line);
                if (outp.Count == lines) break;
                line = word;
            }
        }
        if (outp.Count < lines && line.Length > 0) { outp.Add(line); i = words.Length; }
        if (i < words.Length && outp.Count > 0)
        {
            var last = outp[^1];
            outp[^1] = (last.Length + 1 > width ? last[..(width - 1)] : last) + "…";
        }
        return outp;
    }

    /// <summary>
    /// A name written centred in a box <paramref name="width"/> cells wide, its lines <paramref name="step"/>
    /// rows apart and centred on <paramref name="row"/> (see <see cref="Wrap"/>). Returns the rows taken.
    /// </summary>
    static int Titulus(V v, string text, int row, int width, int lines, int step, float l, Hue h, float k = 0.8f)
    {
        var wrapped = Wrap(text, width, lines);
        int first = row - (wrapped.Count - 1) * step / 2;
        for (int i = 0; i < wrapped.Count; i++) Title(v, first + i * step, wrapped[i], l, h, k);
        return wrapped.Count;
    }

    /// <summary>The whole canvas set to one material and light (a sheet, a wall) before anything is drawn on it.</summary>
    static void Fill(V v, byte mat, Func<float, float, float> l, float ty = 0, float tp = 0)
        => v.C.Paint((float x, float y, ref Px p) => { p.M = mat; p.L = l(x, y); p.Y = ty; p.P = tp; });
}
