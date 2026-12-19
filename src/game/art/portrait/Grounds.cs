#nullable disable
// What lies behind the sitter, past the three first kinds (nimbus, moon, dark): an eclipse, a mandorla, rays, a pointed
// arch onto the night, a field of stars, a diapered hanging. One function gives both the picture and the map's part, so
// the two cannot disagree.
using System.Numerics;
using static Cathedral.Game.PortraitArt.Sdf;

namespace Cathedral.Game.PortraitArt;

static class Grounds
{
    public static bool Handles(string g) => g is "eclipse" or "mandorla" or "rays" or "arch" or "stars" or "diaper";

    static float Hash(float a, float b, float sd)
    {
        float h = MathF.Sin(a * 127.1f + b * 311.7f + sd * 74.7f) * 43758.5453f;
        return h - MathF.Floor(h);
    }

    /// <summary>Stars on the dark: a sparse lattice, each cell lit or not, a few brighter.</summary>
    static float Stars(float x, float y, float sd, float density)
    {
        const float cell = 0.16f;
        float cx = MathF.Floor(x / cell), cy = MathF.Floor(y / cell);
        float L = 0;
        for (int dy = 0; dy <= 1; dy++)
            for (int dx = 0; dx <= 1; dx++)
            {
                float ax = cx + dx, ay = cy + dy, h = Hash(ax, ay, sd);
                if (h > density) continue;
                float px = (ax + 0.2f + 0.6f * Hash(ay, ax, sd + 1)) * cell, py = (ay + 0.2f + 0.6f * Hash(ax + 3, ay, sd + 2)) * cell;
                float r2 = Sq(x - px) + Sq(y - py), big = h < density * 0.15f ? 2.2f : 1;
                L = MathF.Max(L, MathF.Exp(-r2 / (0.0006f * big * big)) * (0.5f + 0.5f * big / 2.2f));
            }
        return L;
    }

    public static (float L, float Y, float P, Seg k) At(Bust s, float x, float y, float sd, Vector3 hc)
    {
        float mist = 0.035f * Clamp(Fbm(V(x * 1.4f, y * 2.2f, sd), 3) + 0.3f, 0, 1);
        float dark = 0.03f + mist;
        float r = MathF.Sqrt(Sq(x - hc.X) + Sq(y - hc.Y)), ang = MathF.Atan2(y - hc.Y, x - hc.X);
        switch (s.Ground)
        {
            case "eclipse":
            {
                // a dark sun behind the head, its corona flaring in uneven tongues
                const float R = 1.3f;
                if (r < R) return (0.006f, 0, 0.3f, Seg.Ground);
                float flare = 0.6f + 0.4f * Fbm(V(ang * 3, 0, sd), 2) + 0.35f * MathF.Pow(MathF.Abs(MathF.Cos(ang * 9 + sd)), 6);
                float L = 0.75f * MathF.Exp(-(r - R) / (0.1f + 0.12f * flare)) * flare;
                return L > 0.05f ? (L + dark, 0.9f, 0, Seg.Corona) : (dark, 0, 0.45f, Seg.Ground);
            }
            case "mandorla":
            {
                // a vesica round the whole figure, its rim drawn twice
                float ym = hc.Y - 1.7f, R = 4.06f, d = 2.06f;
                float e = MathF.Max(MathF.Sqrt(Sq(x - hc.X + d) + Sq(y - ym)), MathF.Sqrt(Sq(x - hc.X - d) + Sq(y - ym))) - R;
                if (e > 0.02f) return (dark + 0.4f * Stars(x, y, sd, 0.05f), 0, 0.45f, Seg.Ground);
                float rim = MathF.Exp(-Sq((e + 0.06f) / 0.03f)) + MathF.Exp(-Sq((e + 0.2f) / 0.02f));
                float rays = 0.06f + 0.05f * MathF.Pow(MathF.Abs(MathF.Cos(MathF.Atan2(y - ym, x - hc.X) * 20)), 8);
                return (rays + 0.45f * rim + mist, 0.8f, 0, Seg.Corona);
            }
            case "rays":
            {
                // a glory: thin rays from behind the head, fading with distance
                if (r < 1.1f) return (dark, 0, 0.45f, Seg.Ground);
                float w = MathF.Pow(MathF.Abs(MathF.Cos(ang * s.RayN * 0.5f)), 40) + 0.6f * MathF.Pow(MathF.Abs(MathF.Cos(ang * s.RayN * 0.5f + MathF.PI / 2)), 60);
                float L = 0.55f * w * MathF.Exp(-(r - 1.1f) / 2.2f) * Clamp((r - 1.1f) / 0.2f, 0, 1);
                return L > 0.06f ? (L + dark, 0.85f, 0, Seg.Corona) : (dark, 0, 0.45f, Seg.Ground);
            }
            case "arch":
            {
                // a pointed window behind the sitter: stone round it, the night through it, a mullion down its middle
                float x0 = s.ArchX, hw = s.ArchW, ys = hc.Y - 0.2f;
                float Inside(float grow)
                {
                    float side = MathF.Abs(x - x0) - (hw + grow);
                    if (y < ys) return side;
                    float a = MathF.Sqrt(Sq(x - (x0 - hw)) + Sq(y - ys)) - (2 * hw + grow), b = MathF.Sqrt(Sq(x - (x0 + hw)) + Sq(y - ys)) - (2 * hw + grow);
                    return MathF.Max(MathF.Max(a, b), side);
                }
                float din = Inside(0), dout = Inside(0.22f);
                bool mullion = MathF.Abs(x - x0) < 0.07f && y < ys + 0.5f * hw;
                if (din < 0 && !mullion)
                    return (0.05f + mist + 0.55f * Stars(x, y, sd, 0.07f), 0, 0.6f, Seg.Sky);
                if (dout < 0 || mullion)
                {
                    float block = MathF.Abs(MathF.Sin((y + 3 * x) * 9)) > 0.96f ? 0.6f : 1;
                    return ((0.16f + 0.06f * Fbm(V(x * 6, y * 6, sd), 2)) * block, 0, 0, Seg.Stone);
                }
                return (dark * 0.7f, 0, 0.45f, Seg.Ground);
            }
            case "stars":
                return (dark + 0.6f * Stars(x, y, sd, 0.09f), 0, 0.45f, Stars(x, y, sd, 0.09f) > 0.25f ? Seg.Star : Seg.Ground);
            case "diaper":
            {
                // a hanging diapered in lozenges, a dot in each
                float u = (x + y) / s.PatK, v = (x - y) / s.PatK;
                float fu = u - MathF.Floor(u), fv = v - MathF.Floor(v);
                float line = MathF.Min(MathF.Min(fu, 1 - fu), MathF.Min(fv, 1 - fv));
                float dot = MathF.Sqrt(Sq(fu - 0.5f) + Sq(fv - 0.5f));
                float L = 0.03f + 0.075f * MathF.Exp(-Sq(line / 0.03f)) + 0.09f * MathF.Exp(-Sq(dot / 0.08f));
                return (L + mist, s.PatGold ? 0.5f : 0, s.PatGold ? 0 : 0.6f, Seg.Pattern);
            }
        }
        return (dark, 0, 0.45f, Seg.Ground);
    }
}
