#nullable disable
namespace Cathedral.Game.AreaArt;

/// <summary>
/// What the waters add to the outdoor kit, composed as the crop field is composed: the water a
/// mirror of the sky above it, broken into ripples that crowd towards the horizon, with the day's
/// light running down it as a path of glitter; dark banks, reeds and stakes standing against it as
/// silhouettes; a near band of big glyphs for the viewer to stand in.
/// </summary>
public static class WatersKit
{

    /// <summary>
    /// Turn the water painted in <paramref name="water"/> into a mirror of what stands above
    /// <paramref name="axis"/> (the horizon when omitted): the sky bright near the horizon and
    /// darkening towards the viewer, a far bank as a dark band under itself, broken by ripples laid in
    /// perspective. Under the day's light (or the moon) the ripples' crests catch it: the glitter path.
    /// </summary>
    public static void Mirror(Land l, byte water, float strength = 0.8f, float calm = 0.5f, Func<float, float> axis = null, float glitter = 1f, float bright = 1.5f)
    {
        var c = l.C; var N = l.N;
        float o = l.R.R(0, 100);
        float depth = MathF.Max(1, l.H - l.Horizon), K = l.K;
        float sx = l.Sun.x, sr = MathF.Max(1.5f, l.Sun.r);
        bool night = l.Tod == Tod.Night;
        c.Paint((float x, float y, ref Px p) =>
        {
            if (p.M != water) return;
            float a = axis?.Invoke(x) ?? l.Horizon;
            float dy = MathF.Max(0.3f, y - l.Horizon);
            float zf = depth / dy, d = dy / depth;
            // Ripples: bands even in 1/distance, so they crowd towards the horizon as rows do.
            float band = zf * (3.2f - 2f * calm) + N.Fbm(o + x * 0.1f / K, y * 0.25f, 2) * 1.6f;
            float f = band - MathF.Floor(band);
            float crest = f < 0.45f ? 1f : 0.5f;
            float off = (N.Fbm(o + x * 0.35f / K, zf * 1.5f, 2) - 0.5f) * 4 * K * (0.3f + d) * (1.2f - calm);
            // The water's depth below the axis maps onto the whole sky above it, so even the near
            // water has a sky to mirror and not the dark beyond the frame's top.
            float t = Math.Clamp((y - a) / MathF.Max(1, l.H - a), 0, 1);
            float my = MathF.Max(0.2f, a - a * 0.9f * MathF.Pow(t, 2.2f));
            var m = c.At(x + off, my);
            float k = strength * (0.45f + 0.55f * (1 - d));          // the far water mirrors more
            float lum = MathF.Min(1, m.L * (0.62f + 0.45f * crest) * bright);
            p.L += (lum - p.L) * k;
            p.Y += (m.Y * 0.9f - p.Y) * k;
            p.P += (MathF.Max(m.P, 0.2f) - p.P) * k;
            // The glitter: under the light, the crests flash.
            if (glitter > 0 && sx > -50)
            {
                float w = sr * (0.5f + 1.8f * d) * (1.3f - calm * 0.5f);
                float u = MathF.Abs(x - sx + (N.Fbm(o + y * 0.4f, 7, 2) - 0.5f) * 3 * K) / w;
                if (u < 1)
                {
                    // Broken dashes, longer near, each a crest catching the light.
                    float v = N.Value(o + x * 0.8f / K * MathF.Sqrt(zf), MathF.Floor(band) * 1.7f + 3);
                    if (crest > 0.9f && v > 0.35f + 0.45f * u * u)
                    {
                        float g = glitter * (1 - u * u * 0.6f);
                        p.L = MathF.Min(1, MathF.Max(p.L, (night ? 0.55f : 0.75f) * g + 0.2f * l.Li.K));
                        if (night) { p.P = MathF.Max(p.P, 0.5f); p.Y *= 0.5f; } else { p.Y = MathF.Max(p.Y, MathF.Min(1, 0.95f * g)); p.P *= 0.4f; }
                    }
                }
            }
        }, 0, l.Horizon, l.W, l.H);
    }

    /// <summary>Water and its mirror in one call: what most of the waters use.</summary>
    public static byte Sheet(Land l, Func<float, float, bool> where, float calm = 0.6f, float strength = 0.8f, Func<float, float> axis = null,
        float glitter = 1f, float? from = null, bool frozen = false)
    {
        byte w = l.Water(where, calm, 0, from, frozen);
        if (!frozen) Mirror(l, w, strength, calm, axis, glitter);
        return w;
    }

    /// <summary>
    /// A bed of reeds in the foreground, the viewer standing in its edge as in the crop field's near
    /// rows: a dark mass along the foot of the picture between fractions <paramref name="f0"/> and
    /// <paramref name="f1"/> of its width, and out of it tall stalks lit on the dark, some with their
    /// heads. <paramref name="height"/> in cells at 80 columns.
    /// </summary>
    public static void Reeds(Land l, float f0, float f1, float height = 9f, float density = 0.55f, bool heads = true, float lum = 1f, float y = 0.8f)
    {
        var c = l.C; var N = l.N;
        var r = c.Sub("reeds" + f0 + f1);
        float K = l.K; int H = l.H;
        float x0 = f0 * l.W, x1 = f1 * l.W, hh = height * K;
        byte mass = c.Mat($"reedbed{c.Mats.Count}", Ramps.Dark, Edge.None, 12, bg: 0.6f);
        float o = l.R.R(0, 100);
        float Fade(float x) => f0 <= 0 && f1 >= 1 ? 1 : f0 <= 0 ? (x1 - x) / (x1 - x0) : f1 >= 1 ? (x - x0) / (x1 - x0) : 1 - MathF.Abs((x - x0) / (x1 - x0) * 2 - 1);
        Func<float, float> top = x => H - hh * MathF.Sqrt(Math.Clamp(Fade(x), 0, 1)) * (0.45f + 0.7f * N.Fbm(o + x * 0.3f / K, 3, 3));
        c.Paint((float x, float py, ref Px p) =>
        {
            if (py < top(x) + 1.2f) return;
            p.M = mass; p.L = 0.04f + 0.05f * N.Value(x * 2, py * 2); p.Y *= 0.5f;
        }, x0, H - hh - 1, x1, H);
        var (ty, tp) = l.Li.Tint(y, l.Li.Dark ? 0.55f : 0.05f);
        for (int cx = (int)x0; cx < x1 && cx < l.W; cx++)
        {
            if (cx < 0 || !r.Chance(density)) continue;
            int t = (int)MathF.Ceiling(top(cx + 0.5f) + r.R(-1, 1.5f));
            char stem = r.Pick('|', '|', '¦', 'ı', '/', '\\');
            float lit = lum * r.R(0.6f, 1.1f) * (0.3f + 0.7f * l.Li.K) + 0.06f;
            for (int cy = Math.Max(t, (int)l.Horizon + 1); cy < H; cy++)
            {
                float k = 1 - (cy - t) / MathF.Max(1, H - t) * 0.6f;   // brighter at the tips
                char ch = cy == t && heads && r.Chance(0.3f) ? '▌' : stem;
                c.Stamp(cx, cy, ch, MathF.Min(1, lit * k), ty, tp);
            }
        }
    }

    /// <summary>
    /// Stakes standing in the water in a line to the vanishing point, closing up with distance as
    /// the crop field's fence posts do, each with its dark reflection under it: a weir, moorings,
    /// the posts of a jetty long gone. <paramref name="side"/> -1 starts them off the left, 1 the right.
    /// </summary>
    public static void Stakes(Land l, float side, int posts = 9, float height = 5f, float spread = 0.7f, float ratio = 0.74f, bool rail = false)
    {
        var c = l.C;
        byte post = c.Mat($"stake{c.Mats.Count}", new[] { "." }, Edge.Linear, 9);
        float vx = l.Vx, x0 = vx + side * l.W * spread, hgt = height * l.K / 0.75f;
        float L = 0.22f * l.Li.K + 0.05f;
        for (int k = 0; k < posts; k++)
        {
            float t = MathF.Pow(ratio, k), t2 = MathF.Pow(ratio, k + 1);
            float py = l.Horizon + (l.H + 3 - l.Horizon) * t, px = vx + (x0 - vx) * t;
            if (px < -1 || px > l.W + 1) continue;
            float w = MathF.Max(0.35f, 1.1f * t);
            c.Line(post, px, py, px, py - hgt * t, w, L, 0.3f, l.Li.P);
            c.Line(post, px, py, px, py + hgt * t * 0.35f, w, L * 0.6f, 0.2f, MathF.Max(l.Li.P, 0.2f));
            if (rail)
            {
                float py2 = l.Horizon + (l.H + 3 - l.Horizon) * t2, px2 = vx + (x0 - vx) * t2;
                c.Line(post, px, py - hgt * t * 0.8f, px2, py2 - hgt * t2 * 0.8f, MathF.Max(0.3f, 0.6f * t), L, 0.3f, l.Li.P);
            }
        }
    }

    /// <summary>A small boat lying on the water at (x, d), a dark hull with somebody in it.</summary>
    public static void Boat(Land l, float x, float d, bool figure = true)
    {
        string[] rows = figure ? new[] { "  o  ", "\\_|_/" } : new[] { "\\___/" };
        if (d > 0.6f) rows = figure ? new[] { "   o   ", "  /|   ", "\\_____/" } : new[] { "\\_____/" };
        l.Sprite(x, d, rows, 0.35f, 0.2f, 0.05f);
    }

    /// <summary>Surf or a wet line where the water meets the land: glyphs along the near edge of
    /// <paramref name="water"/>.</summary>
    public static void Surf(Land l, Func<float, float, bool> water, string glyphs = "~≈", float density = 0.35f, float lum = 0.95f, float y = 0.1f, float reach = 1.2f, string tag = "edge")
        => l.Scatter(glyphs, density, lum, y, 0.15f, 0.02f, 1f, (x, yy) => water(x, yy) && !water(x, yy + reach), tag);

    /// <summary>The water on one side of a line running from the vanishing point down to the foot:
    /// a shore, a quay, a bank seen along its length. <paramref name="left"/> puts the water left of it;
    /// <paramref name="slope"/> is cells across per cell down.</summary>
    public static Func<float, float, bool> Side(Land l, bool left, float slope = 1.4f, float rag = 2f)
    {
        float vx = l.Vx, o = l.R.R(0, 100);
        return (x, y) =>
        {
            if (y < l.Horizon) return false;
            float e = vx + (left ? -1 : 1) * (y - l.Horizon) * slope + (l.N.Fbm(o + x * 0.15f, y * 0.25f, 2) - 0.5f) * rag * l.K * (0.3f + l.DepthAt(y));
            return left ? x < e : x > e;
        };
    }

    /// <summary>A canal or a ditch: water between straight banks running to the vanishing point,
    /// <paramref name="half"/> cells wide at the foot on each side.</summary>
    public static Func<float, float, bool> Straight(Land l, float half, float off = 0f)
        => (x, y) => y > l.Horizon && MathF.Abs(x - l.Vx - off * (y - l.Horizon) / (l.H - l.Horizon)) < 0.3f + half * l.K * l.DepthAt(y);

    /// <summary>The crop field's skyline over the water: a dark hedge or wood along the horizon, a
    /// copse and maybe a house with its lit window.</summary>
    public static void Skyline(Land l, float hedge = 2f, bool copse = true, bool house = false, ReliefKind kind = ReliefKind.Treeline)
    {
        if (hedge > 0) l.Hedge(hedge, kind);
        if (copse) l.Copse(house, l.R.R(0.7f, 1.1f));
    }

    /// <summary>
    /// A headland standing dark against the sea and sky: land running out from one edge of the picture
    /// to <paramref name="reach"/> of its width, its back <paramref name="height"/> cells high falling
    /// to the point, its sheer face coming down into the water and nearer the viewer the closer it is
    /// to the edge. <paramref name="near"/> is the depth its base reaches at the picture's edge.
    /// </summary>
    public static void Point(Land l, bool left, float reach, float height, float near = 0.4f, float lum = 0.1f)
    {
        var c = l.C; var N = l.N;
        byte rock = c.Mat($"point{c.Mats.Count}", Sky.StrataRamp, Edge.Contour, 7, bg: 1.1f);
        float o = l.R.R(0, 100), span = reach * l.W, hh = height * l.K;
        bool lit = left ? l.Sun.x > span : l.Sun.x < l.W - span;
        c.Paint((float x, float y, ref Px p) =>
        {
            float u = (left ? x : l.W - x) / span;
            if (u > 1) return;
            float top = l.Horizon - hh * MathF.Pow(MathF.Max(0, 1 - u), 0.7f) * (0.85f + 0.3f * N.Fbm(o + x * 0.12f / l.K, 1, 3)) - 0.3f;
            float bottom = l.YAt(near * (1 - u) * (1 - u));
            if (y < top || y > bottom + 0.4f) return;
            float face = Math.Clamp((bottom - y) / MathF.Max(1, bottom - top), 0, 1);
            p.M = rock;
            p.L = (lum + (lit ? 0.18f : 0.08f) * (1 - face) * u + 0.1f * N.Fbm(o + x * 0.5f, y * 0.9f, 2)) * (0.4f + 0.6f * l.Li.K) + 0.02f;
            (p.Y, p.P) = l.Li.Tint(0.2f, l.Li.Dark ? 0.5f : 0.1f);
        }, left ? 0 : l.W - span - 1, l.Horizon - hh - 2, left ? span + 1 : l.W, l.H);
    }
}
