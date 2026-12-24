#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

/// <summary>The patterns a sigil's field is drawn in. Each takes its measures from the mind's seed.</summary>
public enum Ground
{
    Ripples, Rings, Spiral, Lattice, Waves, Marble, Cells, Rays, Petals, Weave, Scales, Contours,
    Flames, Stars, Stripes, Hex, Mycel, Smoke, Chevron, Crackle, Moire,
    // The subjects: a picture on their own, for a bare sigil (Grounds.Subjects.cs). Keep them last.
    Plume, Drift, Gust, Rain, Breath, Vortex, Nebula,
}

/// <summary>
/// The field behind a sigil: an op-art pattern in the mind's two hues, darker than anything the motif
/// paints and brightest towards the middle, so the symbols stand on it and the frame holds it.
/// </summary>
public static partial class Grounds
{
    static float Frac(float x) => x - MathF.Floor(x);

    public static void Draw(V v, Ground g)
    {
        if (IsSubject(g)) { Subject(v, g); return; }
        var r = v.C.Sub("ground");
        Hue a = v.Main, b = v.Accent;
        float fall = r.R(0.45f, 0.85f);
        Func<float, float, float> focus = (u, w) => 0.35f + 0.65f * MathF.Exp(-V.Len(u, w) * fall);
        float lo = 0.03f, hi = r.R(0.36f, 0.46f);
        var N = v.N;
        switch (g)
        {
            case Ground.Ripples:
            {
                // Two or three drops on still water, their rings crossing.
                int n = r.I(2, 4);
                var cs = new (float x, float y, float k)[n];
                for (int i = 0; i < n; i++) cs[i] = (r.R(-1.3f, 1.3f), r.R(-0.9f, 0.9f), r.R(4f, 7f));
                byte m1 = v.Mat("g-ripple", MRamps.Waves, Edge.Contour, 2, 0.6f), m2 = v.Mat("g-still", MRamps.Dots, Edge.None, 1, 0.4f);
                v.Bands((u, w) =>
                {
                    float s = 0;
                    foreach (var c in cs) s += MathF.Sin(V.Len(u - c.x, w - c.y) * c.k);
                    return Frac(s * 0.35f + 0.5f);
                }, 2, m1, m2, a, b, lo, hi, focus: focus);
                break;
            }
            case Ground.Rings:
            {
                float k = r.R(3.2f, 5.5f), lobes = r.I(3, 9), wob = r.R(0.02f, 0.08f);
                byte m1 = v.Mat("g-ring", MRamps.Rings, Edge.Contour, 2, 0.6f), m2 = v.Mat("g-gap", MRamps.Dots, Edge.None, 1, 0.4f);
                v.Bands((u, w) => Frac(V.Len(u, w) * k + wob * MathF.Sin(MathF.Atan2(w, u) * lobes)), 2, m1, m2, a, b, lo, hi, focus: focus);
                break;
            }
            case Ground.Spiral:
            {
                int arms = r.I(1, 4); float k = r.R(2.5f, 4.5f) * (r.F() < 0.5f ? 1 : -1);
                byte m1 = v.Mat("g-arm", MRamps.Lattice, Edge.Contour, 2, 0.6f), m2 = v.Mat("g-between", MRamps.Dots, Edge.None, 1, 0.4f);
                v.Bands((u, w) => Frac(MathF.Atan2(w, u) / (2 * MathF.PI) * arms + V.Len(u, w) * k), 2, m1, m2, a, b, lo, hi, focus: focus);
                break;
            }
            case Ground.Lattice:
            {
                float k = r.R(5, 9), t = r.R(0, 0.8f), c = MathF.Cos(t), s = MathF.Sin(t);
                byte m = v.Mat("g-lattice", MRamps.Lattice, Edge.None, 1, 0.5f);
                v.Field(m, (u, w) =>
                {
                    float x = u * c - w * s, y = u * s + w * c;
                    float q = MathF.Abs(MathF.Sin(x * k)) * MathF.Abs(MathF.Sin(y * k));
                    return 1 - MathF.Pow(q, 0.35f);
                }, a, lo, hi, focus: focus);
                break;
            }
            case Ground.Waves:
            {
                float k = r.R(3, 5.5f), amp = r.R(0.08f, 0.22f), f = r.R(2.5f, 5f), ph = r.R(0, 6.3f);
                byte m1 = v.Mat("g-crest", MRamps.Waves, Edge.Contour, 2, 0.6f), m2 = v.Mat("g-trough", MRamps.Smoke, Edge.None, 1, 0.4f);
                v.Bands((u, w) => Frac((w + amp * MathF.Sin(u * f + ph) + amp * 0.4f * MathF.Sin(u * f * 2.3f)) * k), 2, m1, m2, a, b, lo, hi, focus: focus);
                break;
            }
            case Ground.Marble:
            {
                float t = r.R(0, 3.1f), k = r.R(2.5f, 4.5f), warp = r.R(1.2f, 2.4f), c = MathF.Cos(t), s = MathF.Sin(t);
                byte m1 = v.Mat("g-vein", MRamps.Smoke, Edge.Contour, 2, 0.6f), m2 = v.Mat("g-stone", MRamps.Dots, Edge.None, 1, 0.4f);
                v.Bands((u, w) => Frac((u * c + w * s) * k + warp * N.Fbm(u * 1.4f + 5, w * 1.4f - 3, 4)), 2, m1, m2, a, b, lo, hi, focus: focus);
                break;
            }
            case Ground.Cells:
            {
                int n = r.I(14, 24);
                var ps = new (float x, float y)[n];
                for (int i = 0; i < n; i++) ps[i] = (r.R(-1.9f, 1.9f), r.R(-1.4f, 1.4f));
                byte m1 = v.Mat("g-wall", MRamps.Mycel, Edge.Contour, 2, 0.6f), m2 = v.Mat("g-cell", MRamps.Dots, Edge.None, 1, 0.4f);
                v.Bands((u, w) =>
                {
                    float d1 = 9, d2 = 9;
                    foreach (var p in ps)
                    {
                        float d = V.Len(u - p.x, w - p.y);
                        if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d;
                    }
                    return Math.Clamp((d2 - d1) * 2.2f, 0, 0.999f);
                }, 3, m2, m1, b, a, lo, hi, focus: focus);
                break;
            }
            case Ground.Rays:
            {
                int n = r.I(9, 19); float twist = r.R(-0.6f, 0.6f);
                byte m1 = v.Mat("g-ray", MRamps.Rays, Edge.Contour, 2, 0.6f), m2 = v.Mat("g-dark", MRamps.Dots, Edge.None, 1, 0.4f);
                v.Bands((u, w) => Frac(MathF.Atan2(w, u) / (2 * MathF.PI) * n + V.Len(u, w) * twist), 2, m1, m2, a, b, lo, hi, focus: focus);
                break;
            }
            case Ground.Petals:
            {
                int n = r.I(4, 9); float k = r.R(2.5f, 4f), depth = r.R(0.15f, 0.35f);
                byte m1 = v.Mat("g-petal", MRamps.Rings, Edge.Contour, 2, 0.6f), m2 = v.Mat("g-sepal", MRamps.Dots, Edge.None, 1, 0.4f);
                v.Bands((u, w) => Frac(V.Len(u, w) * k - depth * MathF.Cos(MathF.Atan2(w, u) * n) * 2), 2, m1, m2, a, b, lo, hi, focus: focus);
                break;
            }
            case Ground.Weave:
            {
                float k = r.R(2.2f, 3.4f);
                byte m1 = v.Mat("g-warp", MRamps.Lattice, Edge.Contour, 2, 0.6f), m2 = v.Mat("g-weft", MRamps.Waves, Edge.Contour, 1, 0.5f);
                v.Bands((u, w) =>
                {
                    int cx = (int)MathF.Floor(u * k), cy = (int)MathF.Floor(w * k);
                    bool across = ((cx + cy) & 1) == 0;
                    float t = across ? Frac(w * k * 3) : Frac(u * k * 3);
                    return (across ? 0 : 0.5f) + t * 0.4999f;
                }, 2, m1, m2, a, b, lo, hi, focus: focus);
                break;
            }
            case Ground.Scales:
            {
                float k = r.R(3.5f, 5.5f);
                byte m1 = v.Mat("g-scale", MRamps.Feather, Edge.Contour, 2, 0.6f), m2 = v.Mat("g-under", MRamps.Dots, Edge.None, 1, 0.4f);
                v.Bands((u, w) =>
                {
                    float y = w * k, row = MathF.Floor(y), x = u * k + (((int)row & 1) == 0 ? 0 : 0.5f);
                    float cx = MathF.Floor(x) + 0.5f, d = V.Len(x - cx, (y - row) * 1.1f);
                    return Math.Clamp(d * 0.95f, 0, 0.999f);
                }, 2, m1, m2, a, b, lo, hi, focus: focus);
                break;
            }
            case Ground.Contours:
            {
                float s = r.R(0.9f, 1.6f), k = r.R(5, 8);
                byte m1 = v.Mat("g-contour", MRamps.Waves, Edge.Contour, 2, 0.6f), m2 = v.Mat("g-land", MRamps.Dots, Edge.None, 1, 0.4f);
                v.Bands((u, w) => Frac(N.Fbm(u * s + 7, w * s - 2, 4) * k), 2, m1, m2, a, b, lo, hi, focus: focus);
                break;
            }
            case Ground.Flames:
            {
                float k = r.R(2.5f, 4f), rise = r.R(0.8f, 1.4f);
                byte m1 = v.Mat("g-tongue", Ramps.Flame, Edge.None, 2, 0.7f), m2 = v.Mat("g-ember", MRamps.Dots, Edge.None, 1, 0.4f);
                v.Bands((u, w) =>
                {
                    float n = N.Fbm(u * k, w * k * 0.45f + 13, 4);
                    return Math.Clamp(n * 1.3f - (0.4f - w) * 0.35f * rise, 0, 0.999f);
                }, 3, m2, m1, b, a, lo, hi, focus: focus);
                break;
            }
            case Ground.Stars:
            {
                byte m = v.Mat("g-night", MRamps.Stars, Edge.None, 1, 0.4f);
                v.Field(m, (u, w) => N.Fbm(u * 1.6f + 3, w * 1.6f, 4) * 0.8f, b, lo, hi * 0.7f, focus: focus);
                int count = r.I(40, 70);
                for (int i = 0; i < count; i++)
                {
                    float u = r.R(-2f, 2f), w = r.R(-1.5f, 1.5f), l = r.R(0.3f, 0.9f);
                    v.Mark(u, w, r.F() < 0.15f ? '*' : r.F() < 0.5f ? '·' : '.', l, r.F() < 0.3f ? a : Hue.Grey);
                }
                break;
            }
            case Ground.Stripes:
            {
                float t = r.R(0.4f, 1.2f) * (r.F() < 0.5f ? 1 : -1), k = r.R(2.2f, 4f), bend = r.R(0.1f, 0.35f);
                float c = MathF.Cos(t), s = MathF.Sin(t);
                byte m1 = v.Mat("g-stripe", MRamps.Lattice, Edge.Contour, 2, 0.6f), m2 = v.Mat("g-ground", MRamps.Dots, Edge.None, 1, 0.4f);
                v.Bands((u, w) => Frac((u * c + w * s) * k + bend * MathF.Sin(u * 3.1f + w * 1.3f)), 2, m1, m2, a, b, lo, hi, focus: focus);
                break;
            }
            case Ground.Hex:
            {
                float k = r.R(3, 5);
                byte m1 = v.Mat("g-comb", MRamps.Lattice, Edge.Contour, 2, 0.6f), m2 = v.Mat("g-hollow", MRamps.Dots, Edge.None, 1, 0.4f);
                v.Bands((u, w) =>
                {
                    float x = u * k, y = w * k;
                    // Distance to the nearest hexagon's middle, on two offset rectangular grids.
                    float ax = Frac(x / 1.732f) * 1.732f - 0.866f, ay = Frac(y) - 0.5f;
                    float bx = Frac(x / 1.732f + 0.5f) * 1.732f - 0.866f, by = Frac(y + 0.5f) - 0.5f;
                    var (hx, hy) = ax * ax + ay * ay < bx * bx + by * by ? (ax, ay) : (bx, by);
                    float d = MathF.Max(MathF.Abs(hy), MathF.Abs(hx) * 0.866f + MathF.Abs(hy) * 0.5f);
                    return Math.Clamp(d * 1.9f, 0, 0.999f);
                }, 2, m2, m1, b, a, lo, hi, focus: focus);
                break;
            }
            case Ground.Mycel:
            {
                float s = r.R(1.5f, 2.6f);
                byte m = v.Mat("g-thread", MRamps.Mycel, Edge.None, 1, 0.5f);
                v.Field(m, (u, w) =>
                {
                    float n = N.Fbm(u * s + 1, w * s + 9, 5);
                    float ridge = 1 - MathF.Abs(n * 2 - 1);
                    return MathF.Pow(ridge, 4f);
                }, a, lo, hi, focus: focus);
                break;
            }
            case Ground.Chevron:
            {
                // Herringbone: columns of slats laid aslant, each column the other way, as a floor of
                // wood blocks or a twill cloth is laid.
                float k = r.R(4f, 6.5f), cw = r.R(0.28f, 0.42f), t = r.R(-0.25f, 0.25f), c = MathF.Cos(t), s = MathF.Sin(t);
                byte m1 = v.Mat("g-slat", MRamps.Lattice, Edge.Contour, 2, 0.6f), m2 = v.Mat("g-joint", MRamps.Dots, Edge.None, 1, 0.4f);
                v.Bands((u, w) =>
                {
                    float x = u * c + w * s, y = -u * s + w * c;
                    float col = MathF.Floor(x / cw), sign = ((int)col & 1) == 0 ? 1 : -1;
                    float lx = x - (col + 0.5f) * cw;
                    return Frac((y + sign * lx) * k + col * 0.5f);
                }, 2, m1, m2, a, b, lo, hi, focus: focus);
                break;
            }
            case Ground.Crackle:
            {
                // Craquelure: old varnish or dry earth split into plates by a web of fine cracks, the
                // plates a little uneven, the larger cracks parted again by finer ones.
                int n = r.I(30, 46);
                var ps = new (float x, float y)[n];
                for (int i = 0; i < n; i++) ps[i] = (r.R(-2.1f, 2.1f), r.R(-1.6f, 1.6f));
                float warp = r.R(0.12f, 0.24f);
                byte m = v.Mat("g-crack", MRamps.Mycel, Edge.None, 1, 0.5f);
                v.Field(m, (u, w) =>
                {
                    float wu = u + warp * N.Fbm(u * 2.2f + 3, w * 2.2f, 3), ww = w + warp * N.Fbm(u * 2.2f - 5, w * 2.2f + 7, 3);
                    float d1 = 9, d2 = 9;
                    foreach (var p in ps)
                    {
                        float d = V.Len(wu - p.x, ww - p.y);
                        if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d;
                    }
                    float crack = MathF.Max(0, 1 - (d2 - d1) * 9f);
                    float fine = MathF.Max(0, 1 - MathF.Abs(N.Fbm(wu * 5 + 11, ww * 5 - 4, 3) * 2 - 1) * 9f) * 0.45f;
                    float plate = 0.16f + 0.14f * N.Fbm(u * 3 - 2, w * 3 + 1, 2);
                    return MathF.Max(MathF.Max(crack, fine), plate);
                }, a, lo, hi, focus: focus);
                break;
            }
            case Ground.Moire:
            {
                // Moire: two sets of rings round two centres a little apart, laid one over the other,
                // and the fringes their crossing makes, as two veils of fine net seen through each other.
                float k = r.R(6f, 8.5f), gap = r.R(0.25f, 0.6f), t = r.R(0, 6.3f);
                float ax = MathF.Cos(t) * gap, ay = MathF.Sin(t) * gap;
                byte m1 = v.Mat("g-fringe", MRamps.Rings, Edge.Contour, 2, 0.6f), m2 = v.Mat("g-veil", MRamps.Dots, Edge.None, 1, 0.4f);
                v.Bands((u, w) =>
                {
                    float r1 = V.Len(u - ax, w - ay), r2 = V.Len(u + ax, w + ay);
                    // The fringes are where the two sets of rings fall in and out of step: bands along
                    // the hyperbolas of a constant difference, each shaded by one set's fine rings.
                    bool fringe = Frac((r1 - r2) * k * 0.5f) < 0.5f;
                    return (fringe ? 0.5f : 0) + Frac(r1 * k) * 0.4999f;
                }, 2, m1, m2, a, b, lo, hi, focus: focus);
                break;
            }
            default: // Smoke
            {
                float s = r.R(1.0f, 1.8f);
                byte m1 = v.Mat("g-wisp", MRamps.Smoke, Edge.None, 2, 0.6f), m2 = v.Mat("g-air", MRamps.Dots, Edge.None, 1, 0.4f);
                v.Bands((u, w) =>
                {
                    float wu = N.Fbm(u * s + 4, w * s, 3), ww = N.Fbm(u * s - 6, w * s + 2, 3);
                    return Frac(N.Fbm(u * s + wu * 2.5f, w * s + ww * 2.5f, 4) * 3.2f);
                }, 2, m1, m2, a, b, lo, hi, focus: focus);
                break;
            }
        }
    }
}
