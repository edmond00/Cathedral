#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

// The concrete frames of the world round the symbol: a storm, a flower, a web, a door, leaves, roots,
// the sea and an anvil. Stage units throughout (Frames.Concrete.cs).

public static partial class Frames
{
    /// <summary>A jagged line from a to b, by halving: each middle pushed aside by up to <paramref name="rough"/> of the span.</summary>
    static List<(float x, float y)> Jag(Rng r, (float x, float y) a, (float x, float y) b, float rough, int depth)
    {
        var pts = new List<(float x, float y)> { a, b };
        for (int d = 0; d < depth; d++)
        {
            var next = new List<(float x, float y)> { pts[0] };
            for (int i = 1; i < pts.Count; i++)
            {
                var (ax, ay) = pts[i - 1]; var (bx, by) = pts[i];
                float dx = bx - ax, dy = by - ay, len = V.Len(dx, dy), off = r.R(-1, 1) * rough * len;
                next.Add(((ax + bx) / 2 - dy / (len + 1e-6f) * off, (ay + by) / 2 + dx / (len + 1e-6f) * off));
                next.Add(pts[i]);
            }
            pts = next;
        }
        return pts;
    }

    /// <summary>A line in stage units, as a thread or a bolt is drawn: cells of width, a light; skipping the motif unless asked.</summary>
    static void Strand(V v, byte mat, (float x, float y) a, (float x, float y) b, float width, float l, float ty, float tp, bool overMotif = true)
    {
        float ax = SX(v, a.x), ay = SY(v, a.y), bx = SX(v, b.x), by = SY(v, b.y), r = width / 2;
        float dx = bx - ax, dy = by - ay, len2 = dx * dx + dy * dy + 1e-6f;
        v.C.Paint((float x, float y, ref Px p) =>
        {
            if (!overMotif && p.M >= v.MotifFrom) return;
            float t = Math.Clamp(((x - ax) * dx + (y - ay) * dy) / len2, 0, 1);
            float ex = ax + dx * t - x, ey = ay + dy * t - y;
            if (ex * ex + ey * ey <= r * r) { p.M = mat; p.L = l; p.Y = ty; p.P = tp; }
        }, MathF.Min(ax, bx) - r, MathF.Min(ay, by) - r, MathF.Max(ax, bx) + r, MathF.Max(ay, by) + r);
    }

    // ── Lightning: struck, crackling, between two poles ──

    static string Lightning(V v, MindRecipe m, int look)
    {
        var k = v.C.Sub("lightning-look");
        int pick = look >= 0 ? look % 3 : k.I(0, 3);   // 0 struck from a storm, 1 crackling round it, 2 arcing between two poles
        var r = v.C.Sub("lightning");
        Void(v, 0.01f);
        float my = pick == 0 ? 0.24f : 0.02f;
        Backdrop(v, m, 0, my, 0.8f, (x, y) => true, (x, y) => 0.42f * Smooth01(1.5f - 0.65f * V.Len(x, (y - my) * 1.2f)), 0.2f);
        var hue = v.Main == Hue.Grey ? (v.Accent == Hue.Grey ? Hue.Gold : v.Accent) : v.Main;
        var (gy, gp) = v.T(hue, 0.9f);
        byte bolt = v.C.Mat("bolt", MRamps.Glow, Edge.Linear, 15, sketch: false, bg: 0.45f);

        if (pick == 0)
        {
            // The storm: clouds across the top, lit from beneath.
            byte cloud = v.Mat("storm", MRamps.Smoke, Edge.None, 3, bg: 0.7f);
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float sy = UY(v, y), n = v.N.Fbm(x * 0.05f, y * 0.12f, 4), billow = v.N.Fbm(x * 0.03f + 7, 3, 2);
                float edge = -0.62f + 0.55f * billow + 0.2f * n;
                if (sy > edge) return;
                p.M = cloud; p.L = 0.12f + 0.22f * n + 0.5f * Smooth01((sy - edge + 0.3f) / 0.3f) * n; p.Y = gy * 0.4f; p.P = gp * 0.4f;
            });
        }
        PutMotif(v, m, 0, my, 0.54f, 1.6f, 0.9f);

        void Bolt(List<(float x, float y)> pts, float width, float l)
        {
            for (int i = 0; i < pts.Count; i += 3)
                v.C.Glow(SX(v, pts[i].x), SY(v, pts[i].y), 1.8f * width, 0.035f, gy, gp);
            for (int i = 1; i < pts.Count; i++)
                Strand(v, bolt, pts[i - 1], pts[i], width, l, gy * 0.5f, gp * 0.5f, overMotif: false);
        }
        void Forked((float x, float y) a, (float x, float y) b, float width, int forks)
        {
            var main = Jag(r, a, b, 0.32f, 5);
            Bolt(main, width, 1);
            for (int f = 0; f < forks; f++)
            {
                var from = main[r.I(main.Count / 5, main.Count * 3 / 4)];
                float an = MathF.Atan2(b.y - a.y, b.x - a.x) + r.R(0.5f, 1.1f) * (r.F() < 0.5f ? -1 : 1), len = r.R(0.25f, 0.5f);
                Bolt(Jag(r, from, (from.x + MathF.Cos(an) * len, from.y + MathF.Sin(an) * len), 0.35f, 3), width * 0.55f, 0.85f);
            }
        }
        string what;
        switch (pick)
        {
            case 0:
                Stage(v);
                Forked((k.R(-0.5f, 0.5f), -0.75f), (k.R(-0.08f, 0.08f), my - 0.42f), 2.0f, 3);
                if (k.F() < 0.6f) Forked((k.R(0.7f, 1.2f) * (k.F() < 0.5f ? -1 : 1), -0.7f), (k.R(-1.2f, 1.2f), 1.05f), 1.2f, 1);
                what = "struck from a storm";
                break;
            case 1:
            {
                Stage(v);
                int n = k.I(7, 11);
                float off = k.R(0, 6.3f);
                for (int i = 0; i < n; i++)
                {
                    float an = off + i * 2 * MathF.PI / n + r.R(-0.2f, 0.2f), r0 = 0.48f, r1 = r.R(0.9f, 1.4f);
                    Forked((MathF.Cos(an) * r0, my + MathF.Sin(an) * r0 * 0.9f), (MathF.Cos(an) * r1, my + MathF.Sin(an) * r1), 1.5f, r.F() < 0.5f ? 1 : 0);
                }
                what = "crackling with lightning";
                break;
            }
            default:
            {
                // Two iron poles, a ball on each, the arcs leaping between them through it.
                var p = StagePen(v);
                foreach (float s in new[] { -1f, 1f })
                {
                    p.Fill(Role.Metal, Sd.Box(s * 1.02f, 0.42f, 0.05f, 0.62f, 0.02f), 0.5f, 0.04f);
                    p.Fill(Role.Metal, Sd.Box(s * 1.02f, 1.02f, 0.16f, 0.06f, 0.02f), 0.45f, 0.04f);
                    p.Fill(Role.Metal, Sd.Circle(s * 1.02f, -0.26f, 0.13f), 0.75f, 0.08f);
                }
                Forked((-0.92f, -0.3f), (-0.44f, my - 0.05f), 1.6f, 1);
                Forked((0.92f, -0.3f), (0.44f, my - 0.05f), 1.6f, 1);
                var arc = Jag(r, (-0.9f, -0.36f), (0.9f, -0.36f), 0.18f, 5);
                for (int i = 0; i < arc.Count; i++)
                {
                    float t = i / (float)(arc.Count - 1);
                    arc[i] = (arc[i].x, arc[i].y - 0.42f * MathF.Sin(t * MathF.PI));
                }
                Bolt(arc, 1.4f, 0.9f);
                what = "between two poles, the arcs leaping";
                break;
            }
        }
        // Sparks thrown off it.
        for (int i = 0; i < 14; i++)
        {
            float an = r.R(0, 6.3f), d = r.R(0.5f, 0.8f);
            v.C.Stamp((int)SX(v, MathF.Cos(an) * d), (int)SY(v, my + MathF.Sin(an) * d), r.Pick('*', '·', '\'', '.', '+'), r.R(0.6f, 1), gy, gp);
        }
        return what;
    }

    // ── Flower: at the heart of a great flower ──

    static string Flower(V v, MindRecipe m, int look)
    {
        var k = v.C.Sub("flower-look");
        int pick = look >= 0 ? look % 4 : k.I(0, 4);   // 0 a rose, 1 a lily, 2 a daisy, 3 a lotus on the water
        Void(v, 0.02f);
        float fy = pick == 3 ? 0.12f : -0.06f;
        Backdrop(v, m, 0, fy, 0.9f, (x, y) => true, (x, y) => 0.42f * Smooth01(1.5f - 0.6f * V.Len(x, y * 1.15f)), 0.18f);
        var p = StagePen(v);
        float turn = k.R(0, 6.3f);

        Sd Round(float len, float wid) => Sd.Ell(0, -len * 0.5f, wid * 0.5f, len * 0.5f);
        Sd Pointed(float len, float wid) => Sd.Poly(0, 0, wid * 0.5f, -len * 0.38f, wid * 0.3f, -len * 0.8f, 0, -len, -wid * 0.3f, -len * 0.8f, -wid * 0.5f, -len * 0.38f).Grow(0.02f);
        void Ring(int n, float r0, float len, float wid, float off, Role role, float lum, bool pointed, bool vein)
        {
            for (int i = 0; i < n; i++)
            {
                float an = off + i * 2 * MathF.PI / n;
                var q = p.Child(MathF.Cos(an) * r0, fy + MathF.Sin(an) * r0, 1, an + MathF.PI / 2);
                q.Fill(role, pointed ? Pointed(len, wid) : Round(len, wid), lum, wid * 0.4f);
                if (vein) q.Fill(Role.Ink, Sd.Line(0, -len * 0.12f, 0, -len * 0.72f, 0.018f));
            }
        }
        void Stem(float x0)
        {
            p.Fill(Role.Leaf, Sd.Bez(x0, fy + 0.3f, x0 + 0.18f, 0.7f, x0 + 0.08f, 1.2f, 0.09f, 0.07f), 0.5f, 0.04f);
            foreach (float s in new[] { -1f, 1f })
            {
                var q = p.Child(x0 + 0.13f, 0.72f + s * 0.06f, 0.44f, s * 1.0f);
                q.Fill(Role.Leaf, Sd.Circle(0.35f, -0.5f, 0.6f) & Sd.Circle(-0.35f, -0.5f, 0.6f), 0.52f, 0.06f);
                q.Fill(Role.Ink, Sd.Line(0, -0.05f, 0, -0.9f, 0.03f));
            }
        }

        string what;
        switch (pick)
        {
            case 0:
                Stem(0.04f);
                Ring(5, 0.28f, 0.74f, 0.74f, turn, Role.Body, 0.3f, false, true);
                Ring(5, 0.22f, 0.6f, 0.6f, turn + 0.63f, Role.Body, 0.4f, false, true);
                what = "at the heart of a rose";
                break;
            case 1:
                Stem(0.02f);
                Ring(6, 0.1f, 0.98f, 0.38f, turn, Role.Body, 0.42f, true, true);
                for (int i = 0; i < 6; i++)
                {
                    float an = turn + (i + 0.5f) * MathF.PI / 3, l = 0.5f;
                    p.Fill(Role.Accent, Sd.Line(0, fy, MathF.Cos(an) * l, fy + MathF.Sin(an) * l, 0.022f), 0.55f, 0.01f);
                    p.Fill(Role.Gold, Sd.Ell(MathF.Cos(an) * l, fy + MathF.Sin(an) * l, 0.05f, 0.03f).Turn(an, MathF.Cos(an) * l, fy + MathF.Sin(an) * l), 0.85f, 0.02f);
                }
                what = "at the heart of a lily";
                break;
            case 2:
                Stem(0.03f);
                Ring(22, 0.22f, 0.76f, 0.15f, turn, Role.Paper, 0.6f, false, false);
                Ring(22, 0.18f, 0.6f, 0.13f, turn + 0.14f, Role.Paper, 0.72f, false, false);
                what = "at the heart of a daisy";
                break;
            default:
            {
                // The water, the pads on it, and the cup of petals rising from it.
                byte water = v.Mat("pond", MRamps.Waves, Edge.None, 2, bg: 0.7f);
                var (wy, wp) = v.T(Hue.Purple, 0.45f);
                v.C.Paint((float x, float y, ref Px pp) =>
                {
                    float sy = UY(v, y);
                    if (sy < 0.48f) return;
                    float t = MathF.Sqrt(sy - 0.48f) * 9, f = t - MathF.Floor(t);
                    pp.M = water; pp.L = 0.06f + (f < 0.2f && v.N.Fbm(x * 0.2f, MathF.Floor(t) * 3, 2) > 0.45f ? 0.35f : 0.04f); pp.Y = wy; pp.P = wp;
                });
                foreach (float s in new[] { -1f, 1f })
                    p.Fill(Role.Leaf, Sd.Ell(s * k.R(0.82f, 1.02f), k.R(0.72f, 0.86f), 0.42f, 0.1f) - Sd.Poly(s * 0.9f, 0.8f, s * 1.45f, 0.7f, s * 1.45f, 0.82f), 0.42f, 0.05f);
                for (int i = 0; i < 7; i++)
                {
                    float an = -MathF.PI / 2 + (i - 3) * 0.36f, len = 0.95f - 0.08f * MathF.Abs(i - 3);
                    var q = p.Child(0, 0.66f, 1, an + MathF.PI / 2);
                    q.Fill(Role.Body, Pointed(len, 0.42f), 0.32f + 0.04f * (3 - MathF.Abs(i - 3)), 0.16f);
                    q.Fill(Role.Ink, Sd.Line(0, -len * 0.15f, 0, -len * 0.75f, 0.018f));
                }
                fy = 0.0f;
                what = "rising from a lotus";
                break;
            }
        }
        PutMotif(v, m, 0, fy, pick == 3 ? 0.48f : 0.44f, 1.2f, 0.75f);
        if (pick == 3)
        {
            // The front petals, before it.
            Stage(v);
            foreach (float s in new[] { -1f, 1f })
            {
                var q = p.Child(s * 0.1f, 0.68f, 1, s * 0.75f);
                q.Fill(Role.Body, Pointed(0.6f, 0.36f), 0.5f, 0.14f);
            }
        }
        return what;
    }

    // ── Web: caught in a spider's web ──

    static string Web(V v, MindRecipe m, int look)
    {
        var k = v.C.Sub("web-look");
        int pick = look >= 0 ? look % 3 : k.I(0, 3);   // 0 caught at its hub, 1 in a web spun from a corner, 2 in a torn web
        var r = v.C.Sub("web");
        Void(v, 0.01f);
        Backdrop(v, m, 0, 0, 0.9f, (x, y) => true, (x, y) => 0.36f * Smooth01(1.5f - 0.6f * V.Len(x, y * 1.2f)), 0.12f);
        float cs = k.F() < 0.5f ? -1 : 1;
        (float x, float y) hub = pick == 1 ? (cs * 0.95f, -0.72f) : (0, -0.02f);
        (float x, float y) at = pick == 1 ? (-cs * 0.12f, 0.12f) : hub;
        PutMotif(v, m, at.x, at.y, 0.56f, 1.2f, 0.7f);
        Stage(v);

        byte thread = v.C.Mat("thread", new[] { " ", ".", "·", ":" }, Edge.Linear, 13, sketch: false, bg: 0.5f);
        var (ty, tp) = v.T(v.Accent, 0.25f);
        int n = k.I(9, 13);
        float off = k.R(0, 6.3f);
        var angles = Enumerable.Range(0, n).Select(i => off + i * 2 * MathF.PI / n + r.R(-0.12f, 0.12f)).ToArray();
        float Reach(float an)
        {
            // How far a radial runs before it meets the picture's edge.
            float c = MathF.Cos(an), s = MathF.Sin(an), best = 9;
            if (MathF.Abs(c) > 1e-3f) best = MathF.Min(best, ((c > 0 ? 1.4f : -1.4f) - hub.x) / c);
            if (MathF.Abs(s) > 1e-3f) best = MathF.Min(best, ((s > 0 ? 1.06f : -1.06f) - hub.y) / s);
            return best;
        }
        float r0 = pick == 1 ? 0.12f : 0.44f;
        bool Torn(float an, float rr) => pick == 2 && MathF.Cos(an - off * 1.7f) > 0.55f && rr > 0.7f;
        foreach (float an in angles)
        {
            float len = Reach(an);
            if (pick == 2 && MathF.Cos(an - off * 1.7f) > 0.55f) len = MathF.Min(len, r.R(0.55f, 0.8f));
            Strand(v, thread, (hub.x + MathF.Cos(an) * r0, hub.y + MathF.Sin(an) * r0), (hub.x + MathF.Cos(an) * len, hub.y + MathF.Sin(an) * len), 0.3f, 0.62f, ty, tp, overMotif: false);
        }
        // The spiral, sagging a little between the radials.
        float dr = k.R(0.15f, 0.19f), rmax = pick == 1 ? 2.6f : 1.8f;
        var dew = new List<(float x, float y)>();
        for (float rr = r0 + 0.06f; rr < rmax; rr += dr)
            for (int i = 0; i < n; i++)
            {
                float a0 = angles[i], a1 = angles[(i + 1) % n] + (i + 1 == n ? 2 * MathF.PI : 0);
                float q0 = rr + dr * i / n, q1 = rr + dr * (i + 1) / n;
                if (q0 > Reach(a0) || q1 > Reach(a1)) continue;
                if (Torn(a0, q0) || Torn(a1, q1) || pick == 2 && r.F() < 0.08f) continue;
                var A = (hub.x + MathF.Cos(a0) * q0, hub.y + MathF.Sin(a0) * q0);
                var B = (hub.x + MathF.Cos(a1) * q1, hub.y + MathF.Sin(a1) * q1);
                var M = (hub.x + MathF.Cos((a0 + a1) / 2) * (q0 + q1) / 2 * 0.95f, hub.y + MathF.Sin((a0 + a1) / 2) * (q0 + q1) / 2 * 0.95f);
                Strand(v, thread, A, M, 0.26f, 0.48f, ty, tp, overMotif: false);
                Strand(v, thread, M, B, 0.26f, 0.48f, ty, tp, overMotif: false);
                if (r.F() < 0.05f) dew.Add(A);
            }
        // A few threads drawn tight over it: it is caught.
        for (int i = 0; i < 4; i++)
        {
            float an = r.R(0, 6.3f), d = 0.42f;
            Strand(v, thread, (at.x + MathF.Cos(an) * d, at.y + MathF.Sin(an) * d), (at.x - MathF.Cos(an + r.R(-0.5f, 0.5f)) * d, at.y - MathF.Sin(an + r.R(-0.5f, 0.5f)) * d), 0.24f, 0.4f, ty, tp);
        }
        foreach (var (x, y) in dew)
            v.C.Stamp((int)SX(v, x), (int)SY(v, y), r.Pick('∘', '°', '·'), 0.75f, ty, tp);

        // The spider: waiting at the hub's edge, or let down on a thread.
        var p = StagePen(v);
        float sx = pick == 1 ? -cs * 0.85f : cs * k.R(0.55f, 0.85f), sy = pick == 1 ? 0.62f : k.R(-0.62f, -0.4f);
        if (pick != 1) Strand(v, thread, (sx, -1.05f), (sx, sy - 0.06f), 0.26f, 0.55f, ty, tp);
        var sp = p.Child(sx, sy, 0.24f, pick == 1 ? 0.4f : 0);
        for (int i = 0; i < 4; i++)
            foreach (float s in new[] { -1f, 1f })
            {
                float a0 = -0.9f + i * 0.55f;
                float kx = s * (0.55f + 0.1f * i), ky = -0.35f + i * 0.28f;
                sp.Fill(Role.Blood, Sd.Path(0.07f, 0, -0.05f + i * 0.05f, kx, ky - 0.35f, s * (0.95f + 0.05f * i), ky + 0.25f + a0 * 0.1f), 0.22f, 0.02f);
            }
        sp.Fill(Role.Blood, Sd.Ell(0, 0.32f, 0.3f, 0.38f), 0.3f, 0.1f);
        sp.Fill(Role.Blood, Sd.Ell(0, -0.12f, 0.2f, 0.18f), 0.26f, 0.06f);
        return pick switch { 0 => "caught at the hub of a web", 1 => "caught in a web spun from a corner", _ => "caught in a torn web" };
    }

    // ── Door: seen through an open door ──

    static string Door(V v, MindRecipe m, int look)
    {
        var k = v.C.Sub("door-look");
        int pick = look >= 0 ? look % 5 : k.I(0, 4);   // 0 a round arch, 1 a pointed arch, 2 a square lintel, 3 a keyhole, 4 listened at
        float hinge = k.F() < 0.5f ? -1 : 1;
        if (pick >= 3) return DoorFace(v, m, pick == 4, hinge);
        Void(v, 0.0f);
        float hw = 0.5f, y1 = 0.8f, ys = pick == 1 ? -0.1f : -0.22f, top = pick == 2 ? -0.62f : ys - hw * (pick == 1 ? 1.45f : 1);
        float R = hw * 1.7f;
        bool Opening(float x, float y)
        {
            if (y > y1 || MathF.Abs(x) > hw) return false;
            if (y >= ys || pick == 2) return y > top;
            return pick == 0 ? V.Len(x, y - ys) < hw : V.Len(x - (hw - R), y - ys) < R && V.Len(x + (hw - R), y - ys) < R;
        }

        // The wall: stone courses.
        byte wall = v.Mat("wall", Ramps.Rock, Edge.None, 2, bg: 0.8f);
        var (wy, wp) = v.T(v.Main, 0.08f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            p.M = wall; p.Y = wy; p.P = wp;
            int course = (int)MathF.Floor((sy + 2) / 0.16f);
            float bx = sx + (course % 2) * 0.17f;
            bool joint = (sy + 2) / 0.16f - course < 0.12f || ((bx + 4) / 0.34f) % 1 < 0.06f;
            p.L = joint ? 0.03f : 0.13f + 0.1f * v.N.Fbm(x * 0.3f, y * 0.3f, 3);
        });

        // The light beyond: the field, bright, and its glow thrown out on the floor.
        Backdrop(v, m, 0, 0.1f, 0.7f, Opening, (x, y) => 0.55f + 0.7f * Smooth01(1 - V.Len(x, y - 0.15f) / 0.9f), 0.15f);
        var (ly, lp) = v.T(v.Main == Hue.Grey ? Hue.Gold : v.Main, 0.5f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            if (sy <= y1) return;
            float t = (sy - y1) / 0.3f, half = hw + 0.5f * t, cx = -hinge * 0.25f * t;
            float pool = Smooth01((half - MathF.Abs(sx - cx)) / 0.12f) * (1 - 0.5f * t);
            p.M = wall; p.L = 0.04f + 0.45f * pool; p.Y = ly * pool; p.P = lp * pool;
        });

        var pen = StagePen(v);
        // The jambs and the arch, dressed stone round the opening; the threshold.
        float spring = pick == 2 ? top : ys, apex = MathF.Acos((R - hw) / (R + 0.055f));
        foreach (float s in new[] { -1f, 1f })
            pen.Fill(Role.Stone, Sd.Box(s * (hw + 0.055f), (spring + y1) / 2, 0.055f, (y1 - spring) / 2), 0.42f, 0.05f);
        if (pick != 2)
            pen.Fill(Role.Stone, pick == 0 ? Sd.Arc(0, ys, hw + 0.055f, 0.11f, MathF.PI, 2 * MathF.PI)
                : Sd.Arc(hw - R, ys, R + 0.055f, 0.11f, -apex, 0) | Sd.Arc(R - hw, ys, R + 0.055f, 0.11f, MathF.PI, MathF.PI + apex), 0.46f, 0.05f);
        else pen.Fill(Role.Stone, Sd.Box(0, top - 0.06f, hw + 0.18f, 0.08f, 0.01f), 0.5f, 0.05f);
        pen.Fill(Role.Stone, Sd.Box(0, y1 + 0.035f, hw + 0.14f, 0.045f, 0.01f), 0.55f, 0.04f);
        PutMotif(v, m, 0, 0.28f, 0.48f, 1.4f, 0.8f);
        Stage(v);
        // The door, swung open toward us on its hinges: planks, two iron straps, a ring.
        float near = hinge * hw, far = hinge * (hw + 0.58f), lean = 0.18f;
        var leaf = Sd.Poly(near, top + 0.02f, far, top - lean, far, y1 + 0.22f, near, y1);
        pen.Fill(Role.Wood, leaf, 0.42f, 0.05f);
        for (int i = 1; i < 5; i++)
        {
            float t = i / 5f, x = near + (far - near) * t;
            pen.Fill(Role.Ink, Sd.Line(x, top + 0.02f - lean * t + 0.03f, x, y1 + 0.22f * t - 0.03f, 0.02f));
        }
        foreach (float t in new[] { 0.18f, 0.78f })
        {
            float ya = top + (y1 - top) * t, yb = top - lean + (y1 + 0.22f - top + lean) * t;
            pen.Fill(Role.Metal, Sd.Line(near, ya, far - hinge * 0.04f, yb, 0.07f), 0.5f, 0.03f);
        }
        pen.Fill(Role.Metal, Sd.Ring(near + (far - near) * 0.8f, 0.2f, 0.06f, 0.025f), 0.7f, 0.02f);
        string arch = pick switch { 0 => "a round arch", 1 => "a pointed arch", _ => "a square doorway" };
        return $"seen through an open door, {arch}";
    }

    /// <summary>
    /// A shut door seen square, filling the picture: oak planks, iron straps nailed across, a lock plate
    /// with its keyhole, and the field's light coming through it. Seen through the keyhole, the motif
    /// is in its round, the plate's rim before it; listened at, the motif is before the door, large,
    /// and the keyhole beside it, a beam of the light falling on it.
    /// </summary>
    static string DoorFace(V v, MindRecipe m, bool listened, float side)
    {
        var r = v.C.Sub("door-face");
        Void(v, 0.0f);
        // The keyhole: its round head and its flared stem, at (kx, ky), s its size.
        float kx = listened ? side * 0.8f : 0, ky = listened ? -0.06f : -0.24f, ks = listened ? 0.5f : 1f;
        bool Hole(float x, float y)
        {
            float u = (x - kx) / ks, w = (y - ky) / ks;
            return V.Len(u, w) < 0.4f || w > -0.05f && w < 0.92f && MathF.Abs(u) < 0.15f + 0.14f * (w + 0.05f);
        }
        var hole = Sd.Circle(kx, ky, 0.4f * ks) | Sd.Poly(kx - 0.15f * ks, ky - 0.05f * ks, kx + 0.15f * ks, ky - 0.05f * ks,
            kx + 0.286f * ks, ky + 0.92f * ks, kx - 0.286f * ks, ky + 0.92f * ks);

        // The planks: grain along each, the joins dark, every plank its own shade.
        byte wood = v.Mat("door-planks", new[] { " ", ".", ":", "|", "¦", "‖", "▓" }, Edge.None, 2, bg: 0.85f);
        var (wy, wp) = v.T(Hue.Gold, 0.32f);
        float plank = r.R(0.27f, 0.33f), off = r.R(0, 1);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            float pk = (sx + 3 + off * plank) / plank, i = MathF.Floor(pk), f = pk - i;
            float shade = 0.75f + 0.5f * Hash01((int)i);
            float grain = 0.5f + 0.5f * MathF.Sin(sx * 70 + 6 * v.N.Fbm(x * 0.05f + i * 3, y * 0.5f, 3));
            float edge = Smooth01(f / 0.08f) * Smooth01((1 - f) / 0.08f);
            p.M = wood; p.Y = wy; p.P = wp;
            p.L = (0.16f + 0.12f * grain) * shade * (0.15f + 0.85f * edge) * (0.8f + 0.2f * Smooth01(1.2f - MathF.Abs(sy)));
        });

        // Through the keyhole, the field: bright in it, and a little of it thrown out over the wood.
        Backdrop(v, m, kx, ky, listened ? 0.3f : 0.55f, Hole, (x, y) => 0.9f + 0.9f * Smooth01(1 - V.Len(x - kx, y - ky) / (0.9f * ks)), 0.12f);
        var (ly, lp) = v.T(v.Main == Hue.Grey ? Hue.Gold : v.Main, 0.55f);
        v.C.Glow(SX(v, kx), SY(v, ky + 0.2f * ks), listened ? 9 : 16, 0.12f, ly, lp, 1.3f);

        var pen = StagePen(v);
        // The straps, nailed across, and their nails.
        foreach (float sy in new[] { -0.74f, 0.74f })
        {
            pen.Fill(Role.Metal, Sd.Box(0, sy, 1.5f, 0.055f, 0.01f), 0.22f, 0.03f);
            for (float x = -1.25f; x <= 1.26f; x += 0.25f)
                pen.Fill(Role.Metal, Sd.Circle(x, sy, 0.028f), 0.45f, 0.02f);
        }
        if (listened)
        {
            // The lock plate beside it, the keyhole small in it; the light from it falls on the motif.
            pen.Fill(Role.Metal, Sd.Box(kx, ky + 0.14f, 0.2f, 0.36f, 0.06f) - hole, 0.36f, 0.05f);
            pen.Fill(Role.Metal, hole.Grow(0.025f) - hole, 0.6f, 0.02f);
            foreach (float dy in new[] { -0.15f, 0.43f })
                pen.Fill(Role.Metal, Sd.Circle(kx, ky + dy, 0.025f), 0.6f, 0.02f);
            float mx = -side * 0.14f;
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float sx = UX(v, x), sy = UY(v, y);
                float t = (sx - kx) / (mx - kx);
                if (t <= 0 || t >= 1.6f) return;
                float half = 0.04f + 0.4f * t, cy = ky + 0.1f;
                float beam = Smooth01((half - MathF.Abs(sy - cy)) / (0.18f * t + 0.02f)) * (1 - 0.45f * t);
                p.L += 0.22f * beam; p.Y = p.Y + (ly - p.Y) * beam; p.P = p.P + (lp - p.P) * beam;
            });
            PutMotif(v, m, mx, 0.02f, 0.64f, 1.8f, 0.9f);
            return "listened at a shut door";
        }

        // The lock plate round the keyhole, and its rim before the motif.
        PutMotif(v, m, 0, ky, 0.44f, 1.0f, 0.6f);
        Stage(v);
        var plate = Sd.Box(0, 0.08f, 0.6f, 0.9f, 0.28f);
        pen.Fill(Role.Metal, plate - hole, 0.3f, 0.07f);
        pen.Fill(Role.Metal, hole.Grow(0.05f) - hole, 0.58f, 0.03f);
        foreach (float dx in new[] { -0.44f, 0.44f })
            foreach (float dy in new[] { -0.66f, 0.82f })
                pen.Fill(Role.Metal, Sd.Circle(dx, dy, 0.035f), 0.6f, 0.02f);
        return "seen through a keyhole";
    }

    static float Hash01(int i) { uint x = (uint)i * 2654435761u; x ^= x >> 15; x *= 2246822519u; x ^= x >> 13; return (x & 0xffff) / 65535f; }

    // ── Leaves: a wreath, ivy, boughs ──

    /// <summary>A limb drawn through points, tapering from w0 to w1: a root, a vine, a bough.</summary>
    static void Limb(Pen p, Role role, IReadOnlyList<(float x, float y)> pts, float w0, float w1, float lum, float bevel = 0.03f)
    {
        float total = 0;
        for (int i = 1; i < pts.Count; i++) total += V.Len(pts[i].x - pts[i - 1].x, pts[i].y - pts[i - 1].y);
        float run = 0;
        if (pts.Count < 2) return;
        Sd shape = default;
        for (int i = 1; i < pts.Count; i++)
        {
            float len = V.Len(pts[i].x - pts[i - 1].x, pts[i].y - pts[i - 1].y);
            float a = w0 + (w1 - w0) * run / total, b = w0 + (w1 - w0) * (run + len) / total;
            var seg = Sd.Taper(pts[i - 1].x, pts[i - 1].y, pts[i].x, pts[i].y, a, b);
            shape = i == 1 ? seg : shape | seg;
            run += len;
        }
        p.Fill(role, shape, lum, bevel);
    }

    /// <summary>Points along a quadratic curve, every step of its parameter, each pushed aside by up to <paramref name="wander"/>.</summary>
    static List<(float x, float y)> Bend(Rng r, (float x, float y) a, (float x, float y) c, (float x, float y) b, int n, float wander)
    {
        var pts = new List<(float x, float y)>();
        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)n, u = 1 - t, j = i == 0 || i == n ? 0 : wander;
            pts.Add((u * u * a.x + 2 * u * t * c.x + t * t * b.x + r.R(-j, j), u * u * a.y + 2 * u * t * c.y + t * t * b.y + r.R(-j, j)));
        }
        return pts;
    }

    static string Leaves(V v, MindRecipe m, int look)
    {
        var k = v.C.Sub("leaves-look");
        int pick = look >= 0 ? look % 4 : k.I(0, 4);   // 0 a laurel wreath, 1 an oak wreath, 2 ivy, 3 boughs hanging over it
        var r = v.C.Sub("leaves");
        Void(v, 0.02f);
        if (pick < 2)
            Backdrop(v, m, 0, 0, 0.8f, (x, y) => V.Len(x, y) < 0.9f, (x, y) => 0.55f + 0.6f * Smooth01((0.9f - V.Len(x, y)) / 0.5f), 0.2f);
        else
            Backdrop(v, m, 0, 0, 0.9f, (x, y) => true, (x, y) => 0.6f * Smooth01(1.5f - 0.6f * V.Len(x, y * 1.2f)), 0.18f);
        PutMotif(v, m, 0, 0.0f, pick < 2 ? 0.54f : 0.58f, 1.2f, 0.7f);
        var p = StagePen(v);

        Sd Laurel(float len, float wid)
        {
            float rr = (len * len / 4 + wid * wid / 4) / wid, d = rr - wid / 2;
            return Sd.Circle(d, -len / 2, rr) & Sd.Circle(-d, -len / 2, rr);
        }
        Sd Oak(float len)
        {
            var s = Sd.Ell(0, -len * 0.5f, len * 0.15f, len * 0.5f);
            for (int i = 0; i < 3; i++)
            {
                float y = -len * (0.28f + 0.22f * i), w = len * (0.2f - 0.035f * i);
                s = s | Sd.Circle(w * 0.75f, y, w * 0.6f) | Sd.Circle(-w * 0.75f, y - len * 0.09f, w * 0.6f);
            }
            return s;
        }
        Sd Heart(float s) => Sd.Circle(-0.3f * s, -0.42f * s, 0.38f * s) | Sd.Circle(0.3f * s, -0.42f * s, 0.38f * s) | Sd.Poly(-0.64f * s, -0.36f * s, 0.64f * s, -0.36f * s, 0, -1.2f * s);
        void Leaf(float x, float y, float an, Sd shape, float len)
        {
            var q = p.Child(x, y, 1, an + MathF.PI / 2);
            q.Fill(Role.Leaf, shape, r.R(0.5f, 0.66f), len * 0.3f);
            q.Fill(Role.Ink, Sd.Line(0, -len * 0.08f, 0, -len * 0.85f, 0.014f));
        }
        void Along(List<(float x, float y)> pts, int every, Func<float, float> size, Func<float, Sd> shape, float spread, bool pairs)
        {
            for (int i = 1; i < pts.Count; i += every)
            {
                float t = i / (float)(pts.Count - 1), dir = MathF.Atan2(pts[i].y - pts[i - 1].y, pts[i].x - pts[i - 1].x), len = size(t);
                if (pairs)
                    foreach (float side in new[] { -1f, 1f }) Leaf(pts[i].x, pts[i].y, dir + side * spread, shape(len), len);
                else
                    Leaf(pts[i].x, pts[i].y, dir + (i / every % 2 == 0 ? 1 : -1) * spread, shape(len), len);
            }
        }

        if (pick < 2)
        {
            // Two branches round it from a bow at the foot, the leaves in pairs along them, smaller to the tips.
            float rr = 0.84f, sweep = MathF.PI - 0.5f;
            foreach (float s in new[] { -1f, 1f })
            {
                float a0 = MathF.PI / 2 - s * 0.16f;
                var arc = new List<(float x, float y)>();
                for (int i = 0; i <= 48; i++)
                {
                    float an = a0 + s * i / 48f * sweep;
                    arc.Add((MathF.Cos(an) * rr, MathF.Sin(an) * rr));
                }
                Limb(p, Role.Wood, arc, 0.05f, 0.02f, 0.5f);
                if (pick == 0)
                    Along(arc, 4, t => 0.38f * (1 - 0.4f * t), len => Laurel(len, len * 0.36f), 0.6f, true);
                else
                {
                    Along(arc, 6, t => 0.42f * (1 - 0.35f * t), Oak, 0.75f, true);
                    for (int i = 9; i < arc.Count; i += 15)
                    {
                        float ax = arc[i].x * 0.86f, ay = arc[i].y * 0.86f;
                        p.Fill(Role.Hide, Sd.Ell(ax, ay + 0.04f, 0.06f, 0.08f), 0.62f, 0.04f);
                        p.Fill(Role.Wood, Sd.Ell(ax, ay - 0.04f, 0.075f, 0.045f), 0.4f, 0.03f);
                    }
                }
                if (pick == 0)
                    for (int i = 6; i < arc.Count; i += 11)
                        p.Fill(Role.Accent, Sd.Circle(arc[i].x * 0.9f, arc[i].y * 0.9f, 0.045f), 0.7f, 0.02f);
            }
            // The bow that ties them.
            foreach (float s in new[] { -1f, 1f })
            {
                p.Fill(Role.Cloth, Sd.ERing(s * 0.13f, rr - 0.02f, 0.12f, 0.07f, 0.05f).Turn(s * 0.3f, s * 0.13f, rr - 0.02f), 0.62f, 0.03f);
                p.Fill(Role.Cloth, Sd.Taper(0, rr + 0.02f, s * 0.22f, rr + 0.26f, 0.08f, 0.06f), 0.55f, 0.03f);
            }
            p.Fill(Role.Cloth, Sd.Circle(0, rr, 0.05f), 0.7f, 0.02f);
            return pick == 0 ? "in a laurel wreath" : "in a wreath of oak";
        }
        if (pick == 2)
        {
            // Ivy: a vine down each side from the top corners, one along the foot; heart-shaped leaves.
            foreach (var (a, c, b) in new[] {
                ((-1.45f, -1.08f), (-0.55f, -0.75f), (-1.0f, 0.95f)),
                ((1.45f, -1.08f), (0.55f, -0.75f), (1.0f, 0.95f)),
                ((-1.45f, 1.0f), (0f, 0.72f), (1.45f, 1.02f)) })
            {
                var vine = Bend(r, a, c, b, 40, 0.012f);
                Limb(p, Role.Wood, vine, 0.05f, 0.025f, 0.45f);
                Along(vine, 3, t => 0.24f * (1.1f - 0.35f * t), Heart, 1.2f, false);
            }
            return "framed in ivy";
        }
        // Boughs: two from the top corners, hanging over it, the leaves long and drooping; ferns at the foot.
        foreach (float s in new[] { -1f, 1f })
        {
            var bough = Bend(r, (s * 1.5f, -1.05f), (s * 0.6f, -0.95f), (s * 0.1f, -0.52f), 36, 0.01f);
            Limb(p, Role.Wood, bough, 0.09f, 0.025f, 0.42f, 0.04f);
            Along(bough, 2, t => 0.34f * (1 - 0.3f * t), len => Laurel(len, len * 0.34f), 0.9f, true);
            var frond = Bend(r, (s * 1.3f, 1.08f), (s * 1.15f, 0.6f), (s * 0.78f, 0.36f), 24, 0.006f);
            Limb(p, Role.Leaf, frond, 0.035f, 0.015f, 0.5f);
            Along(frond, 2, t => 0.2f * (1 - 0.6f * t), len => Laurel(len, len * 0.3f), 1.15f, true);
        }
        return "under hanging boughs";
    }

    // ── Roots: held in the earth ──

    static string Roots(V v, MindRecipe m, int look)
    {
        var k = v.C.Sub("roots-look");
        int pick = look >= 0 ? look % 3 : k.I(0, 3);   // 0 under a tree, 1 under a sprout, 2 under a stump
        var r = v.C.Sub("roots");
        float gy0 = -0.56f;
        float Surface(float x) => gy0 + 0.04f * MathF.Sin(x * 3.1f + 1) + 0.025f * MathF.Sin(x * 7.3f);
        float hx = 0, hy = 0.3f, hrx = 0.62f, hry = 0.52f;
        bool Hollow(float x, float y) => V.Len((x - hx) / hrx, (y - hy) / hry) < 1;
        Void(v, 0.0f);
        // Above, the sky: the field, dim. Below, the soil in its layers.
        Backdrop(v, m, 0, -0.85f, 0.7f, (x, y) => y < Surface(x), (x, y) => 0.6f, 0.2f);
        byte soil = v.Mat("soil", new[] { " ", ".", ":", "∴", "%" }, Edge.None, 2, bg: 0.7f);
        var (sy0, sp0) = v.T(Hue.Gold, 0.3f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            if (sy < Surface(sx)) return;
            float band = MathF.Sin((sy + 0.12f * v.N.Fbm(x * 0.05f, 1, 2)) * 15);
            p.M = soil; p.L = 0.09f + 0.1f * v.N.Fbm(x * 0.4f, y * 0.4f, 3) + 0.05f * band; p.Y = sy0; p.P = sp0;
        });
        // The hollow it lies in: the field again, as a glow in the earth.
        Backdrop(v, m, hx, hy, 0.55f, Hollow, (x, y) => 0.3f + 0.6f * Smooth01(1 - V.Len((x - hx) / hrx, (y - hy) / hry)), 0.25f);
        var p = StagePen(v);
        for (int i = 0; i < 16; i++)
        {
            float x = r.R(-1.35f, 1.35f), y = r.R(-0.35f, 1.05f);
            if (V.Len((x - hx) / (hrx + 0.12f), (y - hy) / (hry + 0.12f)) < 1) continue;
            p.Fill(Role.Stone, Sd.Ell(x, y, r.R(0.04f, 0.1f), r.R(0.03f, 0.06f)).Turn(r.R(-0.5f, 0.5f), x, y), 0.4f, 0.03f);
        }
        float gy = Surface(0), tw = pick == 0 ? 0.3f : pick == 2 ? 0.34f : 0.06f, rw = pick == 1 ? 0.06f : 0.12f;

        // A root: from a point, down and out, forking as it goes.
        void Root((float x, float y) a, float an, float len, float w, int depth)
        {
            var pts = new List<(float x, float y)> { a };
            float x = a.x, y = a.y, step = len / 8;
            for (int i = 0; i < 8; i++)
            {
                an += r.R(-0.28f, 0.28f);
                x += MathF.Cos(an) * step; y += MathF.Sin(an) * step;
                if (Hollow(x, y)) { x -= MathF.Cos(an) * step; y -= MathF.Sin(an) * step; an += MathF.Sign(x - hx + 1e-3f) * -0.6f; }
                pts.Add((x, y));
            }
            Limb(p, Role.Wood, pts, w, w * 0.25f, 0.42f + 0.06f * depth, 0.03f);
            if (depth <= 0) return;
            for (int f = 0; f < 2; f++)
            {
                var from = pts[r.I(2, 7)];
                Root(from, an + r.R(-1.0f, 1.0f), len * r.R(0.35f, 0.55f), w * 0.45f, depth - 1);
            }
        }

        // Roots down both sides of the hollow, wandering and crossing, so it is held in a net of them;
        // others spreading out into the earth.
        foreach (float s in new[] { -1f, 1f })
        {
            for (int strand = 0; strand < 3; strand++)
            {
                var pts = new List<(float x, float y)> { (s * tw * r.R(0.15f, 0.45f), gy + 0.02f) };
                float spread = 1.02f + 0.1f * strand + r.R(-0.04f, 0.04f), from = r.R(0.15f, 0.4f), to = r.R(2.1f, 2.9f);
                for (int i = 0; i <= 14; i++)
                {
                    float t = i / 14f, an = -MathF.PI / 2 + s * (from + t * (to - from));
                    float rr = spread + 0.07f * MathF.Sin(t * 7 + strand * 2 + s) + r.R(-0.03f, 0.03f);
                    pts.Add((hx + MathF.Cos(an) * hrx * rr, hy + MathF.Sin(an) * hry * rr));
                }
                Limb(p, Role.Wood, pts, rw * (1 - 0.25f * strand), rw * 0.15f, 0.5f - 0.05f * strand, 0.04f);
                // Rootlets off it, out into the earth.
                for (int f = 0; f < 2; f++)
                {
                    var at = pts[r.I(4, 13)];
                    Root(at, MathF.Atan2(at.y - hy, at.x - hx) + r.R(-0.5f, 0.5f), r.R(0.25f, 0.45f), rw * 0.35f, 0);
                }
            }
            Root((s * tw * 0.5f, gy + 0.03f), MathF.PI / 2 - s * r.R(1.05f, 1.3f), r.R(0.9f, 1.2f), rw * 0.9f, 2);
            Root((s * tw * 0.45f, gy + 0.02f), MathF.PI / 2 - s * r.R(1.35f, 1.5f), r.R(0.8f, 1.1f), rw * 0.7f, 2);
        }

        // What stands on the ground over it.
        string what;
        switch (pick)
        {
            case 0:
                p.Fill(Role.Wood, Sd.Poly(-tw * 1.3f, gy + 0.05f, -tw * 0.6f, gy - 0.16f, -tw * 0.5f, -1.2f, tw * 0.5f, -1.2f, tw * 0.6f, gy - 0.16f, tw * 1.3f, gy + 0.05f), 0.45f, 0.08f);
                for (int i = 0; i < 4; i++)
                    p.Fill(Role.Ink, Sd.Line(-tw * 0.3f + i * tw * 0.2f, -1.1f, -tw * 0.36f + i * tw * 0.23f, gy - 0.05f, 0.015f));
                what = "held in a tree's roots";
                break;
            case 1:
                p.Fill(Role.Leaf, Sd.Bez(0, gy, 0.05f, gy - 0.2f, 0.01f, gy - 0.4f, 0.04f, 0.028f), 0.58f, 0.02f);
                foreach (float s in new[] { -1f, 1f })
                    p.Child(0.01f, gy - 0.38f, 0.2f, s * 1.0f).Fill(Role.Leaf, Sd.Circle(0.35f, -0.5f, 0.6f) & Sd.Circle(-0.35f, -0.5f, 0.6f), 0.62f, 0.08f);
                what = "held in the roots of a sprout";
                break;
            default:
                p.Fill(Role.Wood, Sd.Poly(-tw * 1.25f, gy + 0.05f, -tw, gy - 0.2f, tw, gy - 0.2f, tw * 1.25f, gy + 0.05f), 0.45f, 0.06f);
                p.Fill(Role.Wood, Sd.Ell(0, gy - 0.22f, tw, 0.07f), 0.68f, 0.02f);
                for (int i = 1; i < 4; i++) p.Fill(Role.Ink, Sd.ERing(0, gy - 0.22f, tw * i / 4f, 0.07f * i / 4f, 0.012f));
                what = "held in the roots of a stump";
                break;
        }
        PutMotif(v, m, hx, hy, 0.5f, 1.2f, 0.7f);
        Stage(v);
        // A rootlet or two across it, as the earth keeps what it holds.
        foreach (float s in new[] { -1f, 1f })
            if (r.F() < 0.75f)
                Limb(p, Role.Wood, Bend(r, (s * (hrx + 0.02f), hy - hry * 0.5f), (s * 0.18f, hy - 0.06f), (s * 0.3f, hy + hry * 0.8f), 12, 0.01f), 0.03f, 0.01f, 0.55f, 0.015f);
        return what;
    }

    // ── Sea: risen over it, afloat, sunk, on a rock ──

    static string Sea(V v, MindRecipe m, int look)
    {
        var k = v.C.Sub("sea-look");
        int pick = look >= 0 ? look % 4 : k.I(0, 4);   // 0 risen over the sea, 1 afloat on it, 2 sunk in it, 3 on a rock in it
        var r = v.C.Sub("sea");
        Void(v, 0.0f);
        var hue = v.Main == Hue.Grey ? Hue.Purple : v.Main;
        var (wy, wp) = v.T(hue, 0.45f);
        var (gy, gp) = v.T(v.Main == Hue.Grey ? Hue.Gold : v.Main, 0.7f);
        byte water = v.Mat("sea", MRamps.Waves, Edge.None, 2, bg: 0.75f);

        if (pick == 2)
        {
            // Sunk: the surface high, the field the water, darker as it deepens; light falling in shafts.
            float surf = -0.58f;
            float Surface(float x) => surf + 0.03f * MathF.Sin(x * 9) + 0.02f * MathF.Sin(x * 23 + 1);
            Backdrop(v, m, 0, -0.9f, 0.5f, (x, y) => y < Surface(x), (x, y) => 0.5f, 0.2f);
            Backdrop(v, m, 0, 0.2f, 0.8f, (x, y) => y >= Surface(x), (x, y) => (0.75f - 0.45f * Smooth01((y + 0.4f) / 1.5f)) * (1 + 0.35f * Smooth01(1 - MathF.Abs(((x * 0.8f + y * 0.35f + 4) % 0.5f) - 0.25f) / 0.06f) * (1 - Smooth01((y + 0.5f) / 1.4f))), 0.3f);
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float sx = UX(v, x), sy = UY(v, y);
                if (MathF.Abs(sy - Surface(sx)) < 0.025f) { p.M = water; p.L = 0.8f; p.Y = wy; p.P = wp; }
                else if (sy > 0.86f + 0.04f * v.N.Fbm(x * 0.2f, 3, 2)) { p.M = water; p.L = 0.1f + 0.08f * v.N.Fbm(x * 0.5f, y * 0.5f, 2); p.Y = gy * 0.4f; p.P = 0; }
            });
            var pen = StagePen(v);
            for (int i = 0; i < 5; i++)
            {
                float x = r.R(-1.3f, 1.3f);
                if (MathF.Abs(x) < 0.45f) continue;
                pen.Fill(Role.Leaf, Sd.Bez(x, 1.05f, x + r.R(-0.15f, 0.15f), 0.8f, x + r.R(-0.1f, 0.1f), r.R(0.45f, 0.7f), 0.05f, 0.015f), 0.4f, 0.02f);
            }
            PutMotif(v, m, 0, 0.14f, 0.52f, 1.3f, 0.75f);
            for (int i = 0; i < 16; i++)
            {
                float x = r.R(-0.2f, 0.2f) + r.R(-0.08f, 0.08f), y = r.R(-0.55f, -0.08f);
                v.C.Stamp((int)SX(v, x), (int)SY(v, y), r.Pick('o', '°', '∘', '·'), r.R(0.5f, 0.85f), wy, wp);
            }
            return "sunk in the sea";
        }

        float hz = pick == 0 ? 0.14f : pick == 1 ? -0.16f : 0.0f;
        // The sky: the field, brighter toward where the motif stands.
        float mx = 0, my = pick == 0 ? -0.3f : pick == 1 ? 0.1f : -0.4f;
        Backdrop(v, m, mx, my, 0.8f, (x, y) => y < hz, (x, y) => 0.35f + 0.55f * Smooth01(1 - V.Len(x - mx, y - my) / 1.1f), 0.2f);
        // The sea: swells in rows, closer together and smaller toward the horizon, each a curved crest
        // with foam along it and a face that darkens into the trough before the next.
        float seaPhase = k.R(0, 6.28f);
        void Waves(float from)
        {
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float sx = UX(v, x), sy = UY(v, y);
                if (sy < MathF.Max(hz, from)) return;
                float d = sy - hz, near = MathF.Min(1, d * 1.5f);
                float bend = (0.22f + 0.2f * near) * MathF.Sin(sx * (1.6f + 3.2f / (d + 0.35f)) + seaPhase + d * 7)
                           + 0.18f * (v.N.Fbm(sx * 1.5f + 3, d * 4, 2) - 0.5f);
                float t = MathF.Sqrt(d) * 9 + bend, f = t - MathF.Floor(t), row = MathF.Floor(t);
                float broken = v.N.Fbm(sx * (2.5f + 4 / (d + 0.3f)), row * 3.1f, 2);
                float foam = f < 0.1f + 0.08f * near && broken > 0.36f ? 1 : 0;
                float face = MathF.Pow(1 - f, 1.6f) * (0.35f + 0.65f * near) * (0.6f + 0.5f * broken);
                bool glint = pick == 0 && MathF.Abs(sx - mx) < 0.08f + 0.35f * d && (foam > 0 || f < 0.35f);
                p.M = water;
                p.L = glint ? 0.92f - 0.4f * f : 0.04f + 0.03f * v.N.Value(x, y) + 0.42f * face + 0.5f * foam * (0.45f + 0.55f * near);
                (p.Y, p.P) = glint ? (gy, gp) : (wy, wp);
            });
        }
        Waves(-9);
        var p = StagePen(v);
        if (pick == 3)
        {
            // A rock out of the water, the motif on it.
            p.Fill(Role.Stone, Sd.Poly(-0.62f, 0.32f, -0.42f, 0.04f, -0.16f, -0.06f, 0.12f, -0.04f, 0.4f, 0.06f, 0.68f, 0.32f), 0.45f, 0.08f);
            v.C.Glow(SX(v, 0), SY(v, my), 9, 0.12f, gy, gp);
            PutMotif(v, m, 0, my, 0.48f, 1.3f, 0.75f);
            Stage(v);
            Waves(0.3f);
            return "on a rock in the sea";
        }
        v.C.Glow(SX(v, mx), SY(v, my), 12, 0.15f, gy, gp);
        PutMotif(v, m, mx, my, pick == 0 ? 0.52f : 0.54f, 1.3f, 0.75f);
        if (pick == 1)
        {
            // The near waves over its foot: it floats.
            Stage(v);
            Waves(my + 0.26f);
            return "afloat on the sea";
        }
        return "risen over the sea";
    }

    // ── Anvil: laid on an anvil, hot ──

    static string Anvil(V v, MindRecipe m, int look)
    {
        var k = v.C.Sub("anvil-look");
        int pick = look >= 0 ? look % 3 : k.I(0, 3);   // 0 a horned anvil, 1 a double-horned anvil, 2 a block anvil on a stone
        float side = k.F() < 0.5f ? -1 : 1;             // where the forge glows
        var r = v.C.Sub("anvil");
        Void(v, 0.02f);
        float fx = side * 0.8f, fyy = -0.4f;
        Backdrop(v, m, fx, fyy, 0.7f, (x, y) => true, (x, y) => 0.12f + 0.85f * Smooth01(1 - V.Len(x - fx, (y - fyy) * 1.2f) / 1.0f), 0.2f);
        // The anvil is drawn a size smaller than the stage and set low, so the thing on it is the larger.
        const float As = 0.82f, Ay = 0.2f;
        var p = StagePen(v).Child(0, Ay, As);
        float ft = 0.22f;
        // The block it stands on.
        if (pick == 2)
            p.Fill(Role.Stone, Sd.Poly(-0.72f, 0.62f, 0.7f, 0.6f, 0.8f, 1.1f, -0.82f, 1.1f).Grow(0.03f), 0.35f, 0.08f);
        else
        {
            p.Fill(Role.Wood, Sd.Box(0, 0.92f, 0.58f, 0.26f, 0.03f), 0.38f, 0.06f);
            for (int i = 0; i < 6; i++) p.Fill(Role.Ink, Sd.Line(-0.48f + i * 0.19f, 0.7f, -0.5f + i * 0.2f, 1.1f, 0.016f));
        }
        // The anvil: face, horn or horns, waist and feet; the face's edge catching the light.
        Sd body = Sd.Box(0.04f, ft + 0.08f, 0.58f, 0.08f, 0.015f)
                | Sd.Poly(-0.32f, ft + 0.14f, 0.38f, ft + 0.14f, 0.22f, 0.5f, -0.18f, 0.5f)
                | Sd.Poly(-0.18f, 0.48f, 0.22f, 0.48f, 0.5f, 0.66f, -0.46f, 0.66f).Grow(0.01f);
        if (pick != 2) body = body | Sd.Poly(-0.54f, ft, -1.08f, ft + 0.05f, -0.54f, ft + 0.14f).Grow(0.015f);
        if (pick == 1) body = body | Sd.Poly(0.62f, ft, 1.05f, ft + 0.05f, 0.62f, ft + 0.14f).Grow(0.015f);
        p.Fill(Role.Metal, body, 0.42f, 0.05f);
        p.Fill(Role.Metal, Sd.Line(pick == 2 ? -0.54f : -1.0f, ft + 0.005f, pick == 1 ? 1.0f : 0.62f, ft + 0.005f, 0.018f), 0.95f);
        if (pick != 1) p.Fill(Role.Ink, Sd.Box(0.48f, ft + 0.035f, 0.03f, 0.015f));

        // It lies on the face, hot: a long thing laid along it, a little askew, anything else stood on it.
        float face = Ay + As * ft, tilt = m.Long ? -side * 0.1f : 0;
        float ms = m.Long ? 0.8f : 0.56f, my = (m.Long ? face - m.Lie * ms - 0.05f : face - m.Rest * ms) + 0.02f;
        PutMotif(v, m, 0.02f, my, ms, 1.2f, 0.7f, m.Long ? side * MathF.PI / 2 + tilt : 0);
        var (gy, gp) = v.T(Hue.Gold, 0.9f);
        v.C.Glow(SX(v, 0.02f), SY(v, my), 10, 0.1f, gy, gp, 1.6f);
        // The sparks, flying in arcs from it.
        for (int i = 0; i < 26; i++)
        {
            float a = r.R(-2.6f, -0.5f), sp = r.R(0.4f, 1.1f), t = r.R(0.2f, 1);
            float x = 0.02f + MathF.Cos(a) * sp * t, y = face - 0.08f + MathF.Sin(a) * sp * t + 0.5f * t * t;
            v.C.Stamp((int)SX(v, x), (int)SY(v, y), r.Pick('*', '·', '\'', '.', '`', '+'), r.R(0.6f, 1), gy, gp);
        }
        return pick switch { 0 => "on a horned anvil", 1 => "on a double-horned anvil", _ => "on a block anvil" } + ", the forge " + (side < 0 ? "to the left" : "to the right");
    }
}
