#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

public static partial class Frames
{
    // ── Lancet: a window in a dark wall, the mind as stained glass ──
    //
    // An opening is a signed distance (cells, > 0 inside, `inset` cells in from its rim); a window is
    // one opening or three, and a rose has tracery of its own. The mind's id picks, in this order: the
    // opening, how the glass is leaded, the wall, and whether the light falls on a floor below.

    static string Lancet(V v, MindRecipe m, int look)
    {
        int w = v.W, h = v.H;
        var k = v.C.Sub("window-look");
        int pick = k.I(0, 4);
        var shape = look >= 0 ? (WindowShape)(look % 4) : m.Window ?? (WindowShape)pick;
        int leads = k.I(0, 3);                 // 0 pieces, 1 quarries, 2 a border of small panes
        bool rubble = k.F() < 0.4f;
        bool pool = k.F() < 0.55f && shape != WindowShape.Rose;
        int spokes = 8 + 4 * k.I(0, 2);

        float cx = w / 2f, top = h * 0.03f, sill = h * (pool ? 0.80f : 0.9f);
        const float jamb = 1.8f;
        var lights = new List<Func<float, float, float, float>>();
        Func<float, float, float, float> main;
        float sillHalf, rose = 0, oculus = 0, roseY = h * 0.5f;
        switch (shape)
        {
            case WindowShape.RoundArch:
                main = Round(cx, w * 0.25f, top + 1, sill);
                lights.Add(main);
                sillHalf = w * 0.25f + 2.5f;
                v.Cy = top + (sill - top) * 0.55f; v.S = h * 0.24f;
                break;
            case WindowShape.Rose:
                rose = h * 0.47f; oculus = rose * 0.5f;
                main = (x, y, inset) => rose - inset - V.Len(x - cx, y - roseY);
                lights.Add(main);
                sillHalf = 0;
                v.Cy = roseY; v.S = oculus * 0.86f;
                break;
            case WindowShape.Triplet:
            {
                float ac = w * 0.16f, aside = w * 0.105f, gap = 2.6f, off = ac + gap + aside;
                main = Pointed(cx, ac, top, sill, 1.9f);
                lights.Add(main);
                lights.Add(Pointed(cx - off, aside, top + h * 0.2f, sill, 1.9f));
                lights.Add(Pointed(cx + off, aside, top + h * 0.2f, sill, 1.9f));
                sillHalf = off + aside + 2.5f;
                v.Cy = top + (sill - top) * 0.55f; v.S = h * 0.18f;
                break;
            }
            default:
                main = Pointed(cx, w * 0.215f, top, sill, 1.9f);
                lights.Add(main);
                sillHalf = w * 0.215f + 2.5f;
                v.Cy = top + (sill - top) * 0.56f; v.S = h * (pool ? 0.2f : 0.21f);
                break;
        }
        v.Cx = cx;
        float Open(float x, float y, float inset)
        {
            float best = float.MinValue;
            foreach (var l in lights) best = MathF.Max(best, l(x, y, inset));
            return best;
        }
        // A rose's stone: the ring round its eye and the spokes out to its rim.
        bool Tracery(float x, float y)
        {
            if (rose == 0) return false;
            float dx = x - cx, dy = y - roseY, r = V.Len(dx, dy);
            if (MathF.Abs(r - oculus) < 0.8f) return true;
            if (r < oculus) return false;
            float t = MathF.Atan2(dy, dx) / (2 * MathF.PI) * spokes;
            return MathF.Abs(t - MathF.Round(t)) * 2 * MathF.PI / spokes * r < 0.65f;
        }
        bool Glass(float x, float y) => Open(x, y, jamb) > 0 && !Tracery(x, y);

        // The wall: dark ashlar or rubble, lit by the glass near the window.
        byte wall = v.Mat("wall", new[] { " ", " ", ".", ":" }, Edge.None, 0, bg: 0.5f);
        var (my, mp) = v.T(v.Main, 0.7f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            bool joint;
            if (rubble)
            {
                var (d1, d2, _) = v.N.Voronoi(x * 0.22f, y * 0.34f);
                joint = d2 - d1 < 0.08f;
            }
            else
            {
                int course = (int)(y / 3.2f);
                float bx = x + (course % 2) * 4.1f;
                joint = y - course * 3.2f < 0.35f || bx % 8.2f < 0.35f;
            }
            float l = joint ? 0.01f : 0.05f + 0.05f * v.N.Fbm(x * 0.5f, y * 0.5f, 2);
            float near = Open(x, y, 0);
            if (near < 0) l += 0.16f * MathF.Exp(near / 5f) * (joint ? 0.3f : 1);
            float kk = near < 0 ? MathF.Exp(near / 6f) : 0;
            p.M = wall; p.L = l; p.Y = my * kk; p.P = mp * kk;
        });

        // The glass: the field in every light, the motif in the main one.
        v.Inside = Glass;
        m.Field(v);
        v.Inside = shape switch
        {
            WindowShape.Rose => (x, y) => V.Len(x - cx, y - roseY) < oculus - 0.8f,
            WindowShape.Triplet => (x, y) => main(x, y, jamb) > 0,
            _ => Glass,
        };
        v.BeginMotif();
        m.Motif(v);
        v.Halo(1.6f, 0.9f);
        v.Inside = Glass;

        // The leads: the field cut into panes, each pane flattened toward its own tone and hue.
        (uint id, bool lead, int border) Pane(float x, float y)
        {
            if (leads == 2)
            {
                float e = Open(x, y, jamb);
                if (e < 2.6f)
                {
                    if (e > 2.25f) return (0, true, 0);
                    float qx = x / 2.4f, qy = y / 2.4f;
                    int ix = (int)MathF.Floor(qx), iy = (int)MathF.Floor(qy);
                    bool l = qx - ix < 0.12f || qy - iy < 0.12f;
                    return ((uint)(ix * 73856093 ^ iy * 19349663) | 0x80000000u, l, 1 + ((ix + iy) & 1));
                }
            }
            if (leads == 1)
            {
                float a = (x * 0.8f + y) / 4.4f, b = (-x * 0.8f + y) / 4.4f;
                float fa = a - MathF.Floor(a), fb = b - MathF.Floor(b);
                bool l = MathF.Min(fa, 1 - fa) < 0.07f || MathF.Min(fb, 1 - fb) < 0.07f;
                return ((uint)((int)MathF.Floor(a) * 83492791) ^ (uint)((int)MathF.Floor(b) * 19349663), l, 0);
            }
            var (d1, d2, id) = v.N.Voronoi(x * 0.16f, y * 0.16f);
            return (id, d2 - d1 < 0.1f, 0);
        }
        var sums = new Dictionary<uint, (float l, int n)>();
        v.C.Paint((float x, float y, ref Px p) =>
        {
            if (!Glass(x, y) || p.M >= v.MotifFrom) return;
            var (id, lead, _) = Pane(x, y);
            if (lead) return;
            sums.TryGetValue(id, out var s); sums[id] = (s.l + p.L, s.n + 1);
        });
        float top2 = 0;
        foreach (var (sl0, n0) in sums.Values) top2 = MathF.Max(top2, sl0 / n0);
        byte lead = v.Mat("lead", new[] { " " }, Edge.Linear, 11, bg: 0.1f);
        var (ay, ap) = v.T(v.Accent, 0.8f);
        var (by, bp) = v.T(v.Main == Hue.Grey ? Hue.Gold : v.Main, 0.8f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            if (!Glass(x, y)) return;
            bool motif = p.M >= v.MotifFrom;
            var (id, isLead, border) = Pane(x, y);
            bool bar = rose == 0 && MathF.Abs((y - top + 40) % 8.5f) < 0.3f;
            if (!motif && (isLead || bar)) { p.M = lead; p.L = 0.0f; return; }
            if (motif) { p.L = MathF.Min(1, p.L * 1.2f + 0.05f); return; }
            float hash = ((id * 2654435761u) >> 8) / 16777216f;
            if (border > 0)
            {
                // The border: small panes of the two hues by turns, bright, as round a 13th-century light.
                p.L = 0.4f + 0.2f * hash;
                (p.Y, p.P) = border == 1 ? (by, bp) : (ay, ap);
                return;
            }
            sums.TryGetValue(id, out var s);
            float mean = s.n > 0 ? s.l / s.n : p.L;
            // Glass is lit from behind: every pane glows, the field's own pattern faint in it.
            float pane = 0.12f + 0.4f * MathF.Sqrt(mean / MathF.Max(top2, 1e-3f)) + (hash - 0.5f) * 0.1f;
            p.L = Math.Clamp(0.3f * p.L + 0.7f * pane, 0, 1);
            if (hash < 0.3f) { p.Y = ay; p.P = ap; }
        });

        // The jambs, the tracery and the sill.
        v.Inside = (x, y) => true;
        byte stone = v.Mat("jamb", MRamps.Solid, Edge.Contour, 12, bg: 0.7f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float o = Open(x, y, 0), i = Open(x, y, jamb);
            if ((o > 0 && i <= 0) || (i > 0 && Tracery(x, y)))
            {
                p.M = stone; p.L = 0.2f + 0.12f * v.N.Value(x * 1.5f, y * 1.5f) + 0.1f * MathF.Max(0, (cx - x) / (w * 0.3f)); p.Y = my * 0.3f; p.P = mp * 0.3f;
            }
            else if (sillHalf > 0 && y >= sill && y < sill + 1.8f && MathF.Abs(x - cx) < sillHalf)
            {
                p.M = stone; p.L = 0.34f - 0.08f * (y - sill); p.Y = my * 0.4f; p.P = mp * 0.4f;
            }
        });

        // The light the glass throws on the flags below it, its panes stretched toward the viewer.
        if (pool)
        {
            byte floor = v.Mat("floor", new[] { " ", ".", ":", "=" }, Edge.None, 0, bg: 0.6f);
            int pw = v.C.PW;
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float fy = y - (sill + 1.8f);
                if (fy < 0) return;
                bool joint = (x + fy * 2.5f) % 9f < 0.35f || fy % 2.6f < 0.3f;
                float l = joint ? 0.01f : 0.04f + 0.03f * v.N.Fbm(x * 0.4f, y * 0.9f, 2);
                float yy = 0, pp = 0;
                float wx = cx + (x - cx) * 0.55f, wy = sill - jamb - 0.5f - fy * 4.2f;
                if (wy > 0 && Glass(wx, wy))
                {
                    var g = v.C.Px[(int)(wy * Canvas.S) * pw + (int)(wx * Canvas.S)];
                    float fade = MathF.Exp(-fy / 9f) * (joint ? 0.4f : 1);
                    l += 0.85f * g.L * fade; yy = MathF.Min(1, g.Y * 1.2f) * fade; pp = MathF.Min(1, g.P * 1.2f) * fade;
                }
                p.M = floor; p.L = l; p.Y = yy; p.P = pp;
            });
        }

        string[] leadNames = { "pieces", "quarries", "bordered" };
        string name = shape switch { WindowShape.RoundArch => "round arch", WindowShape.Rose => "rose", WindowShape.Triplet => "three lights", _ => "lancet" };
        return $"{name}, {leadNames[leads]}, {(rubble ? "rubble" : "ashlar")}{(pool ? ", light on the floor" : "")}";
    }

    /// <summary>A pointed arch on a sill: two arcs of radius <paramref name="rk"/> half-widths meeting at the top.</summary>
    static Func<float, float, float, float> Pointed(float cx, float a, float top, float sill, float rk)
    {
        float R = a * rk, spring = top + MathF.Sqrt(R * R - (R - a) * (R - a));
        return (x, y, inset) =>
        {
            if (y > sill - inset) return Math.Min(-0.01f, sill - inset - y);
            float side = a - inset - MathF.Abs(x - cx);
            if (y >= spring) return side;
            float dl = R - inset - V.Len(x - (cx - a + R), y - spring), dr = R - inset - V.Len(x - (cx + a - R), y - spring);
            return MathF.Min(side, MathF.Min(dl, dr));
        };
    }

    /// <summary>A round arch on a sill: a half disc on two straight sides.</summary>
    static Func<float, float, float, float> Round(float cx, float a, float top, float sill)
    {
        float spring = top + a;
        return (x, y, inset) =>
        {
            if (y > sill - inset) return Math.Min(-0.01f, sill - inset - y);
            if (y >= spring) return a - inset - MathF.Abs(x - cx);
            return a - inset - V.Len(x - cx, y - spring);
        };
    }
}
