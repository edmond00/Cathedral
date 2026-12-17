#nullable disable
using System.Numerics;
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.PortraitArt;

public delegate void FillFn(int i, float x, float y, ref Px p);
public delegate void StrokeFn(int i, float x, float y, float t, float u, ref Px p);

/// <summary>
/// A flat drawing: shapes in view units (the head's half-width is about 1, y down) filled in painter's
/// order straight onto the canvas, each sub-pixel remembering which region last took it. Nothing here is
/// lit or sculpted; a shape is a polygon or a stroke, and what it paints is the caller's.
/// </summary>
public sealed class Flat
{
    public readonly Canvas C;
    public readonly int PW, PH;
    public readonly float Ox, Oy, Scale;
    readonly float _rc, _rs;
    public readonly byte[] Reg;

    public Flat(Canvas c, float ox, float oy, float scale, float roll)
    {
        C = c; PW = c.PW; PH = c.PH; Ox = ox; Oy = oy; Scale = scale;
        _rc = MathF.Cos(roll); _rs = MathF.Sin(roll);
        Reg = new byte[PW * PH];
    }

    /// <summary>View coordinates of a sub-pixel's centre (the roll undone).</summary>
    public Vector2 View(int px, int py)
    {
        float x = ((px + 0.5f) / Canvas.S - Ox) / Scale, y = ((py + 0.5f) / Canvas.S - Oy) / Scale;
        return new(x * _rc + y * _rs, -x * _rs + y * _rc);
    }

    /// <summary>Cell coordinates of a view point.</summary>
    public Vector2 Cell(Vector2 v) => new(Ox + (v.X * _rc - v.Y * _rs) * Scale, Oy + (v.X * _rs + v.Y * _rc) * Scale);

    public int Index(Vector2 v)
    {
        var c = Cell(v);
        int px = (int)(c.X * Canvas.S), py = (int)(c.Y * Canvas.S);
        return px < 0 || py < 0 || px >= PW || py >= PH ? -1 : py * PW + px;
    }

    void Bounds(IList<Vector2> pts, float pad, out int x0, out int y0, out int x1, out int y1)
    {
        float a = float.MaxValue, b = float.MaxValue, c = float.MinValue, d = float.MinValue;
        foreach (var p in pts) { var q = Cell(p); a = MathF.Min(a, q.X); b = MathF.Min(b, q.Y); c = MathF.Max(c, q.X); d = MathF.Max(d, q.Y); }
        float pc = pad * Scale + 1;
        x0 = Math.Max(0, (int)((a - pc) * Canvas.S)); y0 = Math.Max(0, (int)((b - pc) * Canvas.S));
        x1 = Math.Min(PW - 1, (int)((c + pc) * Canvas.S)); y1 = Math.Min(PH - 1, (int)((d + pc) * Canvas.S));
    }

    public static bool Inside(IList<Vector2> poly, float x, float y)
    {
        bool c = false;
        for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
        {
            var a = poly[i]; var b = poly[j];
            if ((a.Y > y) != (b.Y > y) && x < (b.X - a.X) * (y - a.Y) / (b.Y - a.Y) + a.X) c = !c;
        }
        return c;
    }

    public static float Dist(IList<Vector2> pl, float x, float y, bool closed)
    {
        float best = float.MaxValue;
        int n = pl.Count;
        for (int k = closed ? 0 : 1; k < n; k++)
        {
            var a = pl[(k - 1 + n) % n]; var b = pl[k];
            best = MathF.Min(best, Look.Seg(x, y, a.X, a.Y, b.X, b.Y));
        }
        return best;
    }

    /// <summary>Fills a closed polygon: every sub-pixel inside it that <paramref name="where"/> allows (scanline, in sub-pixels).</summary>
    public void Fill(IList<Vector2> poly, Func<int, bool> where, FillFn fn, byte reg = 0)
    {
        if (poly == null || poly.Count < 3) return;
        int n = poly.Count;
        var px = new float[n]; var py = new float[n];
        float y0 = float.MaxValue, y1 = float.MinValue;
        for (int k = 0; k < n; k++)
        {
            var q = Cell(poly[k]);
            px[k] = q.X * Canvas.S; py[k] = q.Y * Canvas.S;
            y0 = MathF.Min(y0, py[k]); y1 = MathF.Max(y1, py[k]);
        }
        int r0 = Math.Max(0, (int)MathF.Floor(y0)), r1 = Math.Min(PH - 1, (int)MathF.Ceiling(y1));
        var xs = new List<float>(16);
        for (int row = r0; row <= r1; row++)
        {
            float yc = row + 0.5f;
            xs.Clear();
            for (int a = 0, b = n - 1; a < n; b = a++)
                if ((py[a] > yc) != (py[b] > yc)) xs.Add(px[a] + (yc - py[a]) * (px[b] - px[a]) / (py[b] - py[a]));
            xs.Sort();
            for (int q = 0; q + 1 < xs.Count; q += 2)
            {
                int c0 = Math.Max(0, (int)MathF.Ceiling(xs[q] - 0.5f)), c1 = Math.Min(PW - 1, (int)MathF.Floor(xs[q + 1] - 0.5f));
                for (int col = c0; col <= c1; col++)
                {
                    int i = row * PW + col;
                    if (where != null && !where(i)) continue;
                    var v = View(col, row);
                    fn(i, v.X, v.Y, ref C.Px[i]);
                    if (reg != 0) Reg[i] = reg;
                }
            }
        }
    }

    /// <summary>
    /// A stroke along a path, w0 wide at its start and w1 at its end, its ends tapered to a point when
    /// <paramref name="taper"/>. The callback gets t (0..1 along the path) and u (0 on the line, 1 at its edge).
    /// </summary>
    public void Stroke(IList<Vector2> path, float w0, float w1, bool taper, Func<int, bool> where, StrokeFn fn, byte reg = 0)
    {
        int n = path.Count;
        if (n < 2) return;
        var cum = new float[n];
        for (int k = 1; k < n; k++) cum[k] = cum[k - 1] + Vector2.Distance(path[k - 1], path[k]);
        float total = MathF.Max(1e-5f, cum[n - 1]);
        Bounds(path, MathF.Max(w0, w1) / 2, out int x0, out int y0, out int x1, out int y1);
        for (int py = y0; py <= y1; py++)
            for (int px = x0; px <= x1; px++)
            {
                var v = View(px, py);
                float best = float.MaxValue, bt = 0;
                for (int k = 1; k < n; k++)
                {
                    var a = path[k - 1]; var b = path[k];
                    float dx = b.X - a.X, dy = b.Y - a.Y, len2 = dx * dx + dy * dy + 1e-12f;
                    float s = Math.Clamp(((v.X - a.X) * dx + (v.Y - a.Y) * dy) / len2, 0, 1);
                    float ex = a.X + dx * s - v.X, ey = a.Y + dy * s - v.Y, d = MathF.Sqrt(ex * ex + ey * ey);
                    if (d < best) { best = d; bt = (cum[k - 1] + s * (cum[k] - cum[k - 1])) / total; }
                }
                float w = (w0 + (w1 - w0) * bt) / 2;
                if (taper) w *= MathF.Min(1, MathF.Min(bt, 1 - bt) * 5 + 0.2f);
                if (best > w) continue;
                int i = py * PW + px;
                if (where != null && !where(i)) continue;
                fn(i, v.X, v.Y, bt, best / MathF.Max(w, 1e-5f), ref C.Px[i]);
                if (reg != 0) Reg[i] = reg;
            }
    }

    /// <summary>A Catmull-Rom curve through control points.</summary>
    public static List<Vector2> Spline(IList<Vector2> c, bool closed, int per = 6)
    {
        var o = new List<Vector2>();
        int n = c.Count, segs = closed ? n : n - 1;
        for (int s = 0; s < segs; s++)
        {
            Vector2 p0 = c[closed ? (s - 1 + n) % n : Math.Max(0, s - 1)], p1 = c[s], p2 = c[(s + 1) % n], p3 = c[closed ? (s + 2) % n : Math.Min(n - 1, s + 2)];
            for (int k = 0; k < per; k++)
            {
                float t = k / (float)per, t2 = t * t, t3 = t2 * t;
                o.Add(0.5f * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (3 * p1 - p0 - 3 * p2 + p3) * t3));
            }
        }
        if (!closed) o.Add(c[n - 1]);
        return o;
    }

    public static List<Vector2> Quad(Vector2 a, Vector2 c, Vector2 b, int n = 10)
    {
        var o = new List<Vector2>(n + 1);
        for (int i = 0; i <= n; i++) { float t = i / (float)n, s = 1 - t; o.Add(s * s * a + 2 * s * t * c + t * t * b); }
        return o;
    }
}
