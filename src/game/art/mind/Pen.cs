#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

/// <summary>
/// A shape as a signed distance in a symbol's own units (positive inside, roughly the distance to the
/// rim), with the box it lies in. A symbol is drawn in a square of -1..1, y down; the box is what lets
/// a part paint only the canvas it covers. Combined with | (union), &amp; (intersection) and - (cut).
/// </summary>
public readonly struct Sd
{
    public readonly Func<float, float, float> F;
    public readonly float X0, Y0, X1, Y1;

    public Sd(Func<float, float, float> f, float x0, float y0, float x1, float y1)
    {
        F = f; X0 = x0; Y0 = y0; X1 = x1; Y1 = y1;
    }

    public static Sd Circle(float cx, float cy, float r)
        => new((x, y) => r - V.Len(x - cx, y - cy), cx - r, cy - r, cx + r, cy + r);

    public static Sd Ell(float cx, float cy, float rx, float ry)
    {
        float k = MathF.Min(rx, ry);
        return new((x, y) =>
        {
            float a = (x - cx) / rx, b = (y - cy) / ry;
            return (1 - MathF.Sqrt(a * a + b * b)) * k;
        }, cx - rx, cy - ry, cx + rx, cy + ry);
    }

    /// <summary>A box of half sizes hw, hh, its corners rounded by r.</summary>
    public static Sd Box(float cx, float cy, float hw, float hh, float r = 0)
        => new((x, y) =>
        {
            float qx = MathF.Abs(x - cx) - hw + r, qy = MathF.Abs(y - cy) - hh + r;
            float outside = V.Len(MathF.Max(qx, 0), MathF.Max(qy, 0));
            return r - (outside + MathF.Min(MathF.Max(qx, qy), 0));
        }, cx - hw, cy - hh, cx + hw, cy + hh);

    /// <summary>A rod from a to b, w wide, round at both ends.</summary>
    public static Sd Line(float ax, float ay, float bx, float by, float w)
    {
        float r = w / 2;
        return new((x, y) => r - V.Seg(x, y, ax, ay, bx, by),
            MathF.Min(ax, bx) - r, MathF.Min(ay, by) - r, MathF.Max(ax, bx) + r, MathF.Max(ay, by) + r);
    }

    /// <summary>A rod through several points (x0,y0,x1,y1…), w wide.</summary>
    public static Sd Path(float w, params float[] xy)
    {
        float r = w / 2;
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        for (int i = 0; i < xy.Length; i += 2)
        {
            x0 = MathF.Min(x0, xy[i]); x1 = MathF.Max(x1, xy[i]);
            y0 = MathF.Min(y0, xy[i + 1]); y1 = MathF.Max(y1, xy[i + 1]);
        }
        return new((x, y) =>
        {
            float best = float.MaxValue;
            for (int i = 2; i < xy.Length; i += 2)
                best = MathF.Min(best, V.Seg(x, y, xy[i - 2], xy[i - 1], xy[i], xy[i + 1]));
            return r - best;
        }, x0 - r, y0 - r, x1 + r, y1 + r);
    }

    /// <summary>A rod that tapers from w0 at a to w1 at b.</summary>
    public static Sd Taper(float ax, float ay, float bx, float by, float w0, float w1)
    {
        float dx = bx - ax, dy = by - ay, len2 = dx * dx + dy * dy + 1e-9f, r = MathF.Max(w0, w1) / 2;
        return new((x, y) =>
        {
            float t = Math.Clamp(((x - ax) * dx + (y - ay) * dy) / len2, 0, 1);
            float ex = ax + dx * t - x, ey = ay + dy * t - y;
            return (w0 + (w1 - w0) * t) / 2 - MathF.Sqrt(ex * ex + ey * ey);
        }, MathF.Min(ax, bx) - r, MathF.Min(ay, by) - r, MathF.Max(ax, bx) + r, MathF.Max(ay, by) + r);
    }

    /// <summary>A quadratic curve from a to b bent towards c, tapering from w0 to w1.</summary>
    public static Sd Bez(float ax, float ay, float cx, float cy, float bx, float by, float w0, float w1, int steps = 12)
    {
        var pts = new float[(steps + 1) * 3];
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps, s = 1 - t;
            pts[i * 3] = s * s * ax + 2 * s * t * cx + t * t * bx;
            pts[i * 3 + 1] = s * s * ay + 2 * s * t * cy + t * t * by;
            pts[i * 3 + 2] = (w0 + (w1 - w0) * t) / 2;
        }
        float r = MathF.Max(w0, w1) / 2;
        return new((x, y) =>
        {
            float best = float.MinValue;
            for (int i = 1; i <= steps; i++)
            {
                float d = V.Seg(x, y, pts[i * 3 - 3], pts[i * 3 - 2], pts[i * 3], pts[i * 3 + 1]);
                best = MathF.Max(best, pts[i * 3 + 2] - d);
            }
            return best;
        }, MathF.Min(ax, MathF.Min(bx, cx)) - r, MathF.Min(ay, MathF.Min(by, cy)) - r,
           MathF.Max(ax, MathF.Max(bx, cx)) + r, MathF.Max(ay, MathF.Max(by, cy)) + r);
    }

    /// <summary>A polygon through its corners (x0,y0,x1,y1…).</summary>
    public static Sd Poly(params float[] xy)
    {
        int n = xy.Length / 2;
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        for (int i = 0; i < n; i++)
        {
            x0 = MathF.Min(x0, xy[i * 2]); x1 = MathF.Max(x1, xy[i * 2]);
            y0 = MathF.Min(y0, xy[i * 2 + 1]); y1 = MathF.Max(y1, xy[i * 2 + 1]);
        }
        return new((x, y) =>
        {
            float best = float.MaxValue; bool inside = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float xi = xy[i * 2], yi = xy[i * 2 + 1], xj = xy[j * 2], yj = xy[j * 2 + 1];
                best = MathF.Min(best, V.Seg(x, y, xi, yi, xj, yj));
                if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi + 1e-9f) + xi) inside = !inside;
            }
            return inside ? best : -best;
        }, x0, y0, x1, y1);
    }

    /// <summary>A ring of radius r, w wide.</summary>
    public static Sd Ring(float cx, float cy, float r, float w)
        => new((x, y) => w / 2 - MathF.Abs(V.Len(x - cx, y - cy) - r), cx - r - w, cy - r - w, cx + r + w, cy + r + w);

    /// <summary>An oval ring.</summary>
    public static Sd ERing(float cx, float cy, float rx, float ry, float w)
    {
        float k = MathF.Min(rx, ry);
        return new((x, y) =>
        {
            float a = (x - cx) / rx, b = (y - cy) / ry;
            return w / 2 - MathF.Abs(MathF.Sqrt(a * a + b * b) - 1) * k;
        }, cx - rx - w, cy - ry - w, cx + rx + w, cy + ry + w);
    }

    /// <summary>A stretch of ring from angle a0 to a1 (radians, 0 to the right, growing downward).</summary>
    public static Sd Arc(float cx, float cy, float r, float w, float a0, float a1)
    {
        float mid = (a0 + a1) / 2, half = MathF.Abs(a1 - a0) / 2;
        return new((x, y) =>
        {
            float a = MathF.Atan2(y - cy, x - cx) - mid;
            a = MathF.IEEERemainder(a, 2 * MathF.PI);
            if (MathF.Abs(a) <= half) return w / 2 - MathF.Abs(V.Len(x - cx, y - cy) - r);
            // Past the ends: round caps.
            float e0x = cx + MathF.Cos(a0) * r, e0y = cy + MathF.Sin(a0) * r, e1x = cx + MathF.Cos(a1) * r, e1y = cy + MathF.Sin(a1) * r;
            return w / 2 - MathF.Min(V.Len(x - e0x, y - e0y), V.Len(x - e1x, y - e1y));
        }, cx - r - w, cy - r - w, cx + r + w, cy + r + w);
    }

    public static Sd operator |(Sd a, Sd b)
    {
        var fa = a.F; var fb = b.F;
        return new((x, y) => MathF.Max(fa(x, y), fb(x, y)),
            MathF.Min(a.X0, b.X0), MathF.Min(a.Y0, b.Y0), MathF.Max(a.X1, b.X1), MathF.Max(a.Y1, b.Y1));
    }

    public static Sd operator &(Sd a, Sd b)
    {
        var fa = a.F; var fb = b.F;
        return new((x, y) => MathF.Min(fa(x, y), fb(x, y)),
            MathF.Max(a.X0, b.X0), MathF.Max(a.Y0, b.Y0), MathF.Min(a.X1, b.X1), MathF.Min(a.Y1, b.Y1));
    }

    public static Sd operator -(Sd a, Sd b)
    {
        var fa = a.F; var fb = b.F;
        return new((x, y) => MathF.Min(fa(x, y), -fb(x, y)), a.X0, a.Y0, a.X1, a.Y1);
    }

    /// <summary>Moved by (dx, dy).</summary>
    public Sd At(float dx, float dy)
    {
        var f = F;
        return new((x, y) => f(x - dx, y - dy), X0 + dx, Y0 + dy, X1 + dx, Y1 + dy);
    }

    /// <summary>Turned by a radians about (cx, cy).</summary>
    public Sd Turn(float a, float cx = 0, float cy = 0)
    {
        var f = F; float c = MathF.Cos(a), s = MathF.Sin(a);
        float r = MathF.Max(MathF.Max(V.Len(X0 - cx, Y0 - cy), V.Len(X1 - cx, Y1 - cy)), MathF.Max(V.Len(X0 - cx, Y1 - cy), V.Len(X1 - cx, Y0 - cy)));
        return new((x, y) =>
        {
            float dx = x - cx, dy = y - cy;
            return f(cx + dx * c + dy * s, cy - dx * s + dy * c);
        }, cx - r, cy - r, cx + r, cy + r);
    }

    /// <summary>Mirrored left to right about x = 0.</summary>
    public Sd Flip()
    {
        var f = F;
        return new((x, y) => f(-x, y), -X1, Y0, -X0, Y1);
    }

    /// <summary>The shape and its mirror image about x = 0: most made things are symmetric.</summary>
    public Sd Twin() => this | Flip();

    /// <summary>Grown (d &gt; 0) or shrunk by d.</summary>
    public Sd Grow(float d)
    {
        var f = F;
        return new((x, y) => f(x, y) + d, X0 - d, Y0 - d, X1 + d, Y1 + d);
    }
}

/// <summary>
/// What a part of a symbol is made of. Each is a material of its own (a ramp, a contour) and a hue,
/// so the iron of a hammer reads as iron and its haft as wood in every picture, whatever the mind's
/// hues; Body and Accent are the mind's own.
/// </summary>
public enum Role
{
    Body, Accent, Metal, Gold, Wood, Stone, Cloth, Flesh, Bone, Leaf, Fire, Water, Glass, Ink, Paper, Fur, Feather, Blood, Light, Cord, Hide,
}

/// <summary>
/// Places a symbol in a motif and paints its parts. A symbol draws in its own square of -1..1 (y down);
/// the pen puts that square at (X, Y) in the motif's local coordinates, K wide, turned by A, mirrored
/// if asked. Parts are lit as raised work under a light from the upper left: a rim that faces it is
/// bright and one that turns away is dark, so a flat shape reads as relief in glyphs.
/// </summary>
public sealed class Pen
{
    public readonly V V;
    public float X, Y, K = 1, A;
    public bool Mirror;
    readonly Dictionary<Role, byte> _mats;
    readonly float[] _bounds;   // a measuring pen's box (x0, y0, x1, y1): it paints nothing

    public Pen(V v, Dictionary<Role, byte> mats)
    {
        V = v; _mats = mats;
    }

    Pen(float[] bounds) { _bounds = bounds; }

    /// <summary>A pen at another place, sharing this one's materials (a thing held in a hand).</summary>
    public Pen Child(float x, float y, float k, float a = 0, bool mirror = false)
    {
        // (x, y) in this pen's symbol units.
        var (u, v) = Place(x, y);
        var p = _bounds != null ? new Pen(_bounds) : new Pen(V, _mats);
        p.X = u; p.Y = v; p.K = K * k; p.A = A + (Mirror ? -a : a); p.Mirror = Mirror ^ mirror;
        return p;
    }

    /// <summary>
    /// Where a drawing's parts really lie, in its own units: the box round every point inside a part,
    /// sampled every 0.03. A symbol is drawn in -1..1 but few fill it; this is what lets a frame draw
    /// one that leaves its square half empty at the size of one that does not.
    /// </summary>
    public static (float X0, float Y0, float X1, float Y1) Measure(Action<Pen> draw)
    {
        var b = new[] { float.MaxValue, float.MaxValue, float.MinValue, float.MinValue };
        draw(new Pen(b));
        return b[0] > b[2] ? (-1, -1, 1, 1) : (b[0], b[1], b[2], b[3]);
    }

    void Sample(Sd s)
    {
        const float step = 0.03f;
        float x0 = MathF.Max(s.X0, -3), y0 = MathF.Max(s.Y0, -3), x1 = MathF.Min(s.X1, 3), y1 = MathF.Min(s.Y1, 3);
        for (float y = y0; y <= y1; y += step)
            for (float x = x0; x <= x1; x += step)
            {
                if (s.F(x, y) <= 0) continue;
                var (u, v) = Place(x, y);
                _bounds[0] = MathF.Min(_bounds[0], u); _bounds[1] = MathF.Min(_bounds[1], v);
                _bounds[2] = MathF.Max(_bounds[2], u); _bounds[3] = MathF.Max(_bounds[3], v);
            }
    }

    /// <summary>Motif coordinates of a symbol point.</summary>
    public (float u, float v) Place(float x, float y)
    {
        if (Mirror) x = -x;
        x *= K; y *= K;
        float c = MathF.Cos(A), s = MathF.Sin(A);
        return (X + x * c - y * s, Y + x * s + y * c);
    }

    /// <summary>Symbol coordinates of a motif point.</summary>
    public (float x, float y) Local(float u, float v)
    {
        float du = u - X, dv = v - Y, c = MathF.Cos(A), s = MathF.Sin(A);
        float x = (du * c + dv * s) / K, y = (-du * s + dv * c) / K;
        return (Mirror ? -x : x, y);
    }

    public static (string[] ramp, Edge edge, int z, float bg) Look(Role r) => r switch
    {
        Role.Body => (MRamps.Solid, Edge.Contour, 9, 0.9f),
        Role.Accent => (MRamps.Solid, Edge.Contour, 10, 0.9f),
        Role.Metal => (MRamps.Solid, Edge.Contour, 9, 0.9f),
        Role.Gold => (MRamps.Solid, Edge.Contour, 10, 0.95f),
        Role.Wood => (new[] { " ", ".", ":", "=", "+", "#", "▓" }, Edge.Contour, 8, 0.85f),
        Role.Stone => (Ramps.Rock, Edge.Contour, 8, 0.85f),
        Role.Cloth => (Ramps.Cloth, Edge.Contour, 8, 0.85f),
        Role.Flesh => (MRamps.Flesh, Edge.Contour, 9, 0.9f),
        Role.Bone => (MRamps.Bone, Edge.Contour, 9, 0.9f),
        Role.Leaf => (new[] { " ", ".", ":", "%", "&", "♣", "▓" }, Edge.Contour, 8, 0.85f),
        Role.Fire => (Ramps.Flame, Edge.None, 11, 1.1f),
        Role.Water => (MRamps.Waves, Edge.Contour, 8, 0.85f),
        Role.Glass => (Ramps.Crystal, Edge.Contour, 10, 1f),
        Role.Ink => (new[] { " ", " ", ".", ":" }, Edge.Contour, 12, 0.3f),
        Role.Paper => (Ramps.Plaster, Edge.Contour, 8, 0.9f),
        Role.Fur => (new[] { " ", ".", "'", "\"", "≈", "%", "▓" }, Edge.Contour, 8, 0.85f),
        Role.Feather => (MRamps.Feather, Edge.Contour, 9, 0.9f),
        Role.Blood => (MRamps.Flesh, Edge.Contour, 10, 0.9f),
        Role.Light => (MRamps.Glow, Edge.None, 12, 1.1f),
        Role.Cord => (new[] { " ", ".", ":", "~", "≈", "%", "▓" }, Edge.Contour, 10, 0.85f),
        Role.Hide => (new[] { " ", ".", ":", "=", "≡", "▒", "▓" }, Edge.Contour, 9, 0.85f),
        _ => (MRamps.Solid, Edge.Contour, 9, 0.9f),
    };

    /// <summary>The hue a material is tinted with, and how strongly.</summary>
    public (Hue h, float tint) HueOf(Role r) => r switch
    {
        Role.Body => (V.Main, 0.6f),
        Role.Accent => (V.Accent, 0.7f),
        Role.Metal => (Hue.Grey, 0f),
        Role.Gold => (Hue.Gold, 0.85f),
        Role.Wood => (Hue.Gold, 0.3f),
        Role.Stone => (Hue.Grey, 0f),
        Role.Cloth => (V.Accent == Hue.Grey ? V.Main : V.Accent, 0.45f),
        Role.Flesh => (Hue.Gold, 0.18f),
        Role.Bone => (Hue.Grey, 0f),
        Role.Leaf => (V.Main == Hue.Purple ? Hue.Purple : Hue.Grey, 0.35f),
        Role.Fire => (Hue.Gold, 0.95f),
        Role.Water => (Hue.Purple, 0.6f),
        Role.Glass => (V.Accent, 0.5f),
        Role.Ink => (Hue.Grey, 0f),
        Role.Paper => (Hue.Gold, 0.1f),
        Role.Fur => (Hue.Gold, 0.25f),
        Role.Feather => (V.Main, 0.35f),
        Role.Blood => (Hue.Purple, 0.9f),
        Role.Light => (Hue.Gold, 0.9f),
        Role.Cord => (Hue.Gold, 0.25f),
        Role.Hide => (Hue.Gold, 0.4f),
        _ => (V.Main, 0.5f),
    };

    byte MatOf(Role r)
    {
        if (_mats.TryGetValue(r, out byte m)) return m;
        var (ramp, edge, z, bg) = Look(r);
        m = V.Mat("sym-" + r.ToString().ToLowerInvariant(), ramp, edge, z, bg);
        _mats[r] = m;
        return m;
    }

    /// <summary>The usual brightness of a material: iron and bone pale, ink black.</summary>
    public static float BaseLum(Role r) => r switch
    {
        Role.Ink => 0.06f,
        Role.Bone or Role.Paper => 0.85f,
        Role.Metal => 0.72f,
        Role.Gold => 0.8f,
        Role.Fire or Role.Light => 0.95f,
        Role.Wood or Role.Leaf or Role.Hide or Role.Cord => 0.7f,
        Role.Cloth or Role.Fur => 0.62f,
        Role.Stone => 0.55f,
        Role.Water => 0.6f,
        _ => 0.68f,
    };

    /// <summary>
    /// Paints a part. <paramref name="lum"/> is its brightness (the material's own when negative),
    /// <paramref name="bevel"/> how far in from the rim the relief reaches, in symbol units.
    /// </summary>
    public void Fill(Role role, Sd s, float lum = -1, float bevel = 0.09f)
    {
        if (_bounds != null) { Sample(s); return; }
        if (lum < 0) lum = BaseLum(role);
        // Drawn small (two symbols in a narrow frame), a cord or a beam would fall between the
        // sub-pixels: every part is thickened so that nothing is thinner than about a cell.
        float cells = K * V.S;
        float grow = MathF.Max(0, 0.42f / MathF.Max(cells, 1) - 0.025f);
        if (grow > 0) s = s.Grow(grow);
        byte mat = MatOf(role);
        var (h, tint) = HueOf(role);
        var f = s.F;
        // The light, from the upper left, in symbol coordinates: turned back by the pen's angle.
        float lx = -0.6f, ly = -0.8f, c = MathF.Cos(A), sn = MathF.Sin(A);
        float slx = lx * c + ly * sn, sly = -lx * sn + ly * c;
        if (Mirror) slx = -slx;
        bool flat = role is Role.Ink or Role.Fire or Role.Light;
        float hd = 0.012f;
        // The box, in motif coordinates.
        float u0 = float.MaxValue, v0 = float.MaxValue, u1 = float.MinValue, v1 = float.MinValue;
        foreach (var (bx, by) in new[] { (s.X0, s.Y0), (s.X1, s.Y0), (s.X0, s.Y1), (s.X1, s.Y1) })
        {
            var (u, v) = Place(bx, by);
            u0 = MathF.Min(u0, u); u1 = MathF.Max(u1, u); v0 = MathF.Min(v0, v); v1 = MathF.Max(v1, v);
        }
        V.Shape(mat, (u, v) =>
        {
            var (x, y) = Local(u, v);
            return f(x, y);
        }, (u, v, d) =>
        {
            if (flat) return lum;
            var (x, y) = Local(u, v);
            float e = Math.Clamp(d / bevel, 0, 1);
            if (e >= 1) return lum * (1.04f - 0.1f * (x + y));
            float gx = f(x + hd, y) - d, gy = f(x, y + hd) - d, gl = V.Len(gx, gy) + 1e-6f;
            // The outward normal is against the gradient.
            float ndl = -(gx * slx + gy * sly) / gl;
            float rim = 0.5f + 0.5f * ndl + (ndl > 0.55f ? 0.15f : 0);
            return lum * (rim + (1.04f - 0.1f * (x + y) - rim) * e * e);
        }, h, tint, true, u0, v0, u1, v1);
    }

    /// <summary>Light round a symbol point, r in symbol units.</summary>
    public void Glow(float x, float y, float r, float k, Hue? h = null)
    {
        if (_bounds != null) return;
        var (u, v) = Place(x, y);
        V.Glow(u, v, r * K, k, h ?? (V.Accent == Hue.Grey ? V.Main : V.Accent));
    }
}
