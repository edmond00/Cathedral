#nullable disable
using System.Linq;
namespace Cathedral.Game.AreaArt;

/// <summary>
/// What the open-country pictures (kinds/Plains.cs) share beyond the outdoor kit: the wild sward
/// painted as the crop field paints its rows (two materials, the lit blade and the dark ground
/// between, laid in perspective and crossed by broad bands of wind), silhouettes that stand dark
/// against the sky with a rim of the day's light, a worn path that leads the eye in, and a row of
/// cottages for a green.
/// </summary>
public static class PlainsAKit
{
    /// <summary>The stone at the head of a grave: a slab, round-headed, gabled or square, leaning a little,
    /// or a low boulder; on the larger ones the place's sign (<see cref="Sign"/>) is cut.</summary>
    public static void Headstone(Land l, byte stone, byte cut, float x, float foot, float h, float lum, Rng r)
    {
        int kind = r.I(0, 4);
        float hw = h * r.R(0.26f, 0.36f), lean = r.R(-0.12f, 0.12f), tone = lum * r.R(0.85f, 1.15f), tp = l.Li.Dark ? 0.5f : 0.05f;
        if (kind == 3) { h *= 0.6f; hw *= 1.2f; }
        l.C.Paint((float px, float py, ref Px p) =>
        {
            float v = (foot - py) / h, u = (px - x - lean * (foot - py)) / hw;
            if (v < 0 || v > 1 || MathF.Abs(u) > 1) return;
            float top = kind switch { 0 => 1 - 0.38f * (1 - MathF.Sqrt(MathF.Max(0, 1 - u * u))), 1 => 1 - 0.3f * MathF.Abs(u), 2 => 1, _ => MathF.Sqrt(MathF.Max(0, 1 - u * u)) };
            if (v > top) return;
            p.M = stone; p.L = Math.Clamp(tone * (1.05f - 0.35f * u - 0.25f * (1 - v)), 0.05f, 1); p.Y = 0.15f; p.P = tp;
        }, x - hw * 1.6f, foot - h - 1, x + hw * 1.6f, foot + 0.5f);
        if (h > 5 && kind != 3)
            Sign.Worn(Sign.SeedOf(l.C)).Paint(l.C, cut, x + lean * h * 0.6f, foot - h * 0.6f, hw * 0.66f, _ => lum * 0.45f, 0.1f, tp);
    }

    /// <summary>The dark ground between the tufts.</summary>
    public static readonly string[] Under = { " ", " ", ".", ",", "'" };

    /// <summary>
    /// A wild sward in perspective. Tufts of <paramref name="blade"/> sit in cells that shrink to the
    /// horizon and converge on the vanishing point, each lit and tinted gold (<paramref name="yT"/>)
    /// by the broad diagonal bands of the wind, the dark ground showing between them as the soil
    /// shows between the crop's rows. <paramref name="gap"/> is how much of the ground shows;
    /// <paramref name="swell"/> rolls the land in lit crests and dark troughs that close up with
    /// distance; <paramref name="streaks"/> combs the grass into lines to the vanishing point.
    /// </summary>
    public static void Sward(Land l, string[] blade, float yT, float p = 0f, float cell = 3.2f, float gap = 0.35f,
        float swell = 0f, float wind = 1f, float bright = 1f, string[] under = null, Func<float, float, bool> where = null,
        bool streaks = false, float? from = null, float windAngle = 0.55f, float tilt = 0f, bool swathes = false)
    {
        var C = l.C; var N = l.N;
        byte lit = C.Mat($"sward{C.Mats.Count}", blade, Edge.None, 5, bg: 1.5f);
        byte dark = C.Mat($"underSward{C.Mats.Count}", under ?? Under, Edge.None, 4, bg: 1.2f);
        float vx = l.Vx, depth = MathF.Max(1, l.H - l.Horizon), o = l.R.R(0, 500), K = l.K;
        float top = from ?? l.Horizon;
        float nightP = l.Li.Dark ? 0.55f : 0f;
        float lk = 0.35f + 0.65f * l.Li.K;
        var (fl, fy, fp) = l.Far(1f);
        C.Paint((float x, float y, ref Px px) =>
        {
            float hz = l.Horizon + tilt * (x - l.W * 0.5f);
            if (y < top + tilt * (x - l.W * 0.5f) || (where != null && !where(x, y))) return;
            float dy = MathF.Max(0.35f, y - hz);
            float d = Math.Clamp(dy / depth, 0, 1), zf = depth / dy, u = (x - vx) / dy;
            float tex = N.Fbm(o + x * 0.9f, y * 1.3f, 2);
            // The wind: broad diagonal bands of light running across the sward.
            float ws = 0.5f + 0.5f * MathF.Sin(x * 0.16f / K + y * windAngle / K + N.Fbm(o + x * 0.04f, y * 0.09f, 3) * 6.5f);
            float wf = 1 - MathF.Min(0.7f, wind * 0.6f) * (1 - ws * ws);
            if (swell > 0)
            {
                float s = 0.5f + 0.5f * MathF.Sin(zf * 2.2f + N.Fbm(o + x * 0.035f / K, 3.3f, 2) * 4f);
                wf *= 1 - swell * 0.6f * (1 - s);
            }
            float t;
            if (swathes)
            {
                // Bands across the view, closing up to the horizon, each broken into tufts.
                float f = zf * cell * 0.9f + N.Fbm(o + x * 0.05f / K, y * 0.1f, 2) * 0.8f;
                float row = f - MathF.Floor(f);
                float along = N.Value(o + u * cell * 1.6f, MathF.Floor(f) * 1.7f);
                t = row > gap * d ? (0.6f + 0.4f * along) * (0.6f + 0.4f * row) : 0f;
            }
            else if (streaks)
            {
                float f = u * 4.5f + N.Fbm(o + x * 0.06f, y * 0.15f, 2) * 0.5f;
                float row = f - MathF.Floor(f);
                float along = N.Value(o + MathF.Floor(f) * 3.1f, zf * 0.9f);
                t = row < 0.5f + (1 - d) * 0.3f ? 0.55f + 0.45f * along : 0f;
            }
            else
            {
                // Swells of grass and the blades in them, upright strokes shrinking to the horizon; the
                // dark of the ground shows between blades and in the hollows, never as joints round
                // cells (which read as a field of cracked mud).
                float sw = N.Fbm(o + u * cell * 0.55f, zf * cell * 0.42f, 3);
                float bl = N.Fbm(o + 40 + u * cell * 7f, zf * cell * 1.4f, 2);
                float v = sw * 0.6f + bl * 0.55f;
                float g = 0.3f + gap * d * (2 - d) * 0.9f;
                t = v > g ? 0.55f + 0.45f * Math.Clamp((v - g) / (1 - g) * 1.6f, 0, 1) : 0f;
            }
            float haze = MathF.Pow(1 - d, 4) * 0.4f;
            if (t > 0)
            {
                px.M = lit;
                px.L = (0.45f + 0.45f * d + 0.3f * tex) * (0.7f + 0.3f * t) * wf * lk * bright;
                px.Y = yT * (0.45f + 0.55f * ws); px.P = MathF.Max(p * (1 - 0.6f * ws), nightP);
            }
            else
            {
                px.M = dark;
                px.L = (0.1f + 0.18f * tex) * (0.6f + 0.6f * d) * lk + 0.03f;
                px.Y = 0.3f; px.P = MathF.Max(p * 0.5f, nightP);
            }
            px.L += (fl * 0.8f - px.L) * haze; px.Y += (fy - px.Y) * haze; px.P += (fp - px.P) * haze;
        }, 0, top - MathF.Abs(tilt) * l.W * 0.5f, l.W, l.H);
    }

    /// <summary>Which side the day's light comes from at x: 1 from the right.</summary>
    static float SunSide(Land l, float x) => l.Sun.x > -50 ? (l.Sun.x > x ? 1 : -1) : -1;

    /// <summary>
    /// A tree standing dark against the sky, as the crop field's copse stands: a crown of lumps
    /// in the horizon's darkest shade with a rim of gold on the side of the day's light, a trunk, and
    /// a pool of shadow at its foot. <paramref name="d"/> is its depth, <paramref name="size"/> about 1.
    /// </summary>
    public static void Lone(Land l, TreeKind kind, float x, float d, float size = 1f, float rim = 1f, float dark = 1f, float? at = null, float shadow = 1f)
    {
        var C = l.C; var N = l.N;
        float s = l.Scale(d) * size, b = at ?? l.YAt(d);
        var (sl, sy, sp) = l.Far(1f);
        float nightP = l.Li.Dark ? 0.6f : 0f;
        float side = SunSide(l, x);
        float body = (sl * 0.22f + 0.03f) * (2 - dark);
        byte leaf = C.Mat($"lone{C.Mats.Count}", kind is TreeKind.Conifer ? Ramps.Needles : Ramps.Foliage, Edge.Contour, 7 + (int)(d * 4), bg: 1.1f);
        byte bark = C.Mat($"loneBark{C.Mats.Count}", Ramps.Bark, Edge.Contour, 6 + (int)(d * 4));
        float rimY = l.Li.Dark ? 0.2f : 0.95f, rimL = (0.35f + 0.4f * l.Li.K) * rim;
        // The crown as a union of lumps.
        var lumps = new List<(float x, float y, float rx, float ry)>();
        float h, w;
        switch (kind)
        {
            case TreeKind.Acacia:
                h = 8 * s; w = 6.5f * s;
                for (int i = 0; i < 5; i++) lumps.Add((x + l.R.R(-w, w) * 0.75f, b - h + l.R.R(-0.4f, 0.4f) * s, w * l.R.R(0.35f, 0.55f), 1.0f * s));
                break;
            case TreeKind.Dead:
                h = 9 * s; w = 0;
                break;
            case TreeKind.Conifer:
                h = 12 * s; w = 3 * s;
                break;
            case TreeKind.Birch:
                h = 10 * s; w = 2.6f * s;
                for (int i = 0; i < 5; i++) lumps.Add((x + l.R.R(-1.6f, 1.6f) * s, b - h * l.R.R(0.55f, 0.95f), w * l.R.R(0.6f, 0.9f), 1.8f * s));
                break;
            case TreeKind.Shrub:
                h = 2.5f * s; w = 3f * s;
                for (int i = 0; i < 4; i++) lumps.Add((x + l.R.R(-w, w) * 0.6f, b - h * l.R.R(0.4f, 0.7f), w * l.R.R(0.45f, 0.7f), h * l.R.R(0.5f, 0.75f)));
                break;
            default:
                h = 9 * s; w = 5f * s;
                for (int i = 0; i < 7; i++)
                {
                    float a = l.R.R(0, MathF.Tau), rr = l.R.R(0, 1);
                    lumps.Add((x + MathF.Cos(a) * rr * w * 0.6f, b - h * 0.72f + MathF.Sin(a) * rr * h * 0.22f, w * l.R.R(0.45f, 0.65f), h * l.R.R(0.2f, 0.3f)));
                }
                break;
        }
        // Shadow pool on the ground.
        C.Paint((float px, float py, ref Px p) =>
        {
            float uu = (px - x + side * 1.2f * s) / (w + 2.5f * s), vv = (py - b) / (0.9f * s + 0.3f);
            float q = uu * uu + vv * vv;
            if (q > 1) return;
            p.L *= 1 - shadow * 0.65f * (1 - q);
        }, x - w - 4 * s, b - 2 * s, x + w + 4 * s, b + 2 * s);
        // Trunk and limbs.
        float tw = MathF.Max(0.45f, (kind == TreeKind.Birch ? 0.6f : 1.1f) * s);
        float bl = kind == TreeKind.Birch ? 0.5f * l.Li.K + 0.1f : body * 0.9f;
        if (kind == TreeKind.Conifer)
        {
            C.Line(bark, x, b, x, b - h * 0.2f, tw, bl, sy * 0.3f, nightP);
            C.Paint((float px, float py, ref Px p) =>
            {
                float t = (py - (b - h)) / (h * 0.9f);
                if (t < 0 || t > 1) return;
                float tier = t * 4 - MathF.Floor(t * 4);
                float half = w * (0.15f + 0.85f * t) * (0.65f + 0.35f * tier);
                float sd = (px - x) / half;
                if (MathF.Abs(sd) > 1) return;
                bool r = sd * side > 0.55f && tier > 0.5f;
                p.M = leaf; p.L = r ? rimL : body + 0.05f * N.Value(px * 2, py * 2);
                p.Y = r ? rimY : sy * 0.4f; p.P = MathF.Max(sp * 0.6f, nightP);
            }, x - w - 1, b - h - 1, x + w + 1, b);
            return;
        }
        if (kind == TreeKind.Dead)
        {
            C.Line(bark, x, b, x + 0.4f * s, b - h, tw, bl, sy * 0.3f, nightP);
            for (int i = 0; i < 6; i++)
            {
                float by = b - h * l.R.R(0.35f, 0.95f), dir = l.R.Chance(0.5f) ? 1 : -1;
                float bx = x + dir * l.R.R(1.5f, 4.5f) * s, ey = by - l.R.R(1, 3) * s;
                C.Line(bark, x, by, bx, ey, MathF.Max(0.35f, 0.5f * s), bl, sy * 0.3f, nightP);
                C.Line(bark, bx, ey, bx + dir * l.R.R(0.5f, 1.5f) * s, ey - l.R.R(0.5f, 1.5f) * s, 0.35f, bl, sy * 0.3f, nightP);
            }
            return;
        }
        if (kind == TreeKind.Acacia)
        {
            C.Line(bark, x, b, x - 0.6f * s, b - h * 0.55f, tw, bl, sy * 0.3f, nightP);
            C.Line(bark, x - 0.6f * s, b - h * 0.55f, x - 3f * s, b - h * 0.95f, tw * 0.6f, bl, sy * 0.3f, nightP);
            C.Line(bark, x - 0.6f * s, b - h * 0.55f, x + 2.5f * s, b - h * 0.95f, tw * 0.6f, bl, sy * 0.3f, nightP);
        }
        else if (kind != TreeKind.Shrub)
        {
            C.Line(bark, x, b, x + 0.3f * s, b - h * 0.6f, tw, bl, sy * 0.3f, nightP);
            C.Line(bark, x + 0.3f * s, b - h * 0.5f, x - side * 1.8f * s, b - h * 0.75f, tw * 0.5f, bl, sy * 0.3f, nightP);
        }
        float o = l.R.R(0, 100);
        float x0 = lumps.Min(q => q.x - q.rx) - 1, x1 = lumps.Max(q => q.x + q.rx) + 1;
        float y0 = lumps.Min(q => q.y - q.ry) - 1, y1 = lumps.Max(q => q.y + q.ry) + 1;
        C.Paint((float px, float py, ref Px p) =>
        {
            float best = 0; float gx = 0, gy = 0;
            foreach (var q in lumps)
            {
                float uu = (px - q.x) / q.rx, vv = (py - q.y) / q.ry;
                float v = 1 - (uu * uu + vv * vv) + (N.Value(o + px * 1.1f / l.K, py * 1.3f / l.K) - 0.5f) * 0.45f;
                if (v > best) { best = v; gx = uu; gy = vv; }
            }
            if (best <= 0) return;
            // The rim: the edge of a lump facing the light and the sky.
            float facing = gx * side * 0.8f - gy * 0.6f;
            bool r = best < 0.38f && facing > 0.25f;
            p.M = leaf;
            p.L = r ? rimL * (0.7f + 0.3f * facing) : body + 0.06f * N.Value(px * 2.1f, py * 2.1f);
            p.Y = r ? rimY : sy * 0.4f; p.P = MathF.Max(sp * 0.6f, nightP);
        }, x0, y0, x1, y1);
    }

    /// <summary>
    /// A worn path from the horizon at <paramref name="fx"/> to the foot at <paramref name="nx"/>:
    /// pale bare earth between darker verges, two ruts in it, widening as it comes. Returns its centre
    /// at a row.
    /// </summary>
    public static Func<float, float> Path(Land l, float fx, float nx, float farW, float nearW, float wiggle = 3f, float bright = 1f)
    {
        var C = l.C; var N = l.N;
        float o = l.R.R(0, 100), K = l.K;
        Func<float, float> cx = y =>
        {
            float d = l.DepthAt(y);
            return fx + (nx - fx) * d * d + (N.Fbm(o + d * 2.5f, 1, 2) - 0.5f) * wiggle * K * (0.3f + d);
        };
        byte m = C.Mat($"path{C.Mats.Count}", Ramps.Sand, Edge.Contour, 4, bg: 2.2f);
        float lk = 0.3f + 0.7f * l.Li.K, nightP = l.Li.Dark ? 0.5f : 0f;
        C.Paint((float x, float y, ref Px p) =>
        {
            if (y < l.Horizon + 0.3f) return;
            float d = l.DepthAt(y);
            float w = (farW + (nearW - farW) * d * d) * K * 0.5f;
            float r = (x - cx(y)) / w;
            if (MathF.Abs(r) > 1) return;
            float rut = MathF.Abs(MathF.Abs(r) - 0.5f) < 0.12f ? 0.55f : 1f;
            float tex = N.Fbm(o + x * 0.8f, y * 1.2f, 2);
            p.M = m; p.L = (0.55f + 0.3f * d + 0.2f * tex) * rut * lk * bright * (1 - 0.3f * MathF.Abs(r));
            p.Y = 0.5f; p.P = nightP;
        }, 0, l.Horizon, l.W, l.H);
        return cx;
    }

    /// <summary>
    /// Cottages standing dark along the horizon, gable after gable, their windows lit at dusk and
    /// night (from a stream of their own).
    /// </summary>
    public static void Cottages(Land l, float x0, float x1, int n, float height = 4f, bool thatch = true)
    {
        var C = l.C; var N = l.N;
        var (sl, sy, sp) = l.Far(1f);
        float nightP = l.Li.Dark ? 0.6f : 0f, K = l.K / 0.75f;
        byte wall = C.Mat($"cottage{C.Mats.Count}", new[] { " ", ".", ":", "▒" }, Edge.Contour, 4);
        byte roof = C.Mat($"cottageRoof{C.Mats.Count}", thatch ? Ramps.Thatch : Ramps.Tile, Edge.Contour, 5);
        var houses = new List<(float x, float w, float h)>();
        for (int i = 0; i < n; i++)
        {
            float x = x0 + (x1 - x0) * (i + l.R.R(0.1f, 0.9f)) / n;
            houses.Add((x, l.R.R(4f, 6.5f) * K, height * l.R.R(0.8f, 1.2f) * K));
        }
        var lit = C.Sub("cottage windows");
        foreach (var (x, w, h) in houses)
        {
            float b = l.Horizon + 0.4f, eaves = b - h * 0.55f;
            C.Paint((float px, float py, ref Px p) =>
            {
                float dx = MathF.Abs(px - x);
                if (dx > w / 2 + 0.6f || py > b) return;
                float ridge = eaves - h * 0.45f * (1 - dx / (w / 2 + 0.6f));
                if (py < ridge) return;
                bool isRoof = py < eaves;
                if (!isRoof && dx > w / 2) return;
                p.M = isRoof ? roof : wall;
                p.L = (isRoof ? sl * 0.3f + 0.05f : sl * 0.2f + 0.04f) + 0.04f * N.Value(px * 2, py * 2);
                p.Y = sy * 0.4f; p.P = MathF.Max(sp * 0.6f, nightP);
            }, x - w / 2 - 1, b - h - 1, x + w / 2 + 1, b + 0.5f);
            if ((l.Tod is Tod.Dusk or Tod.Night) && lit.Chance(0.8f))
            {
                float wx = x + lit.R(-0.25f, 0.25f) * w, wy = b - h * 0.3f;
                C.Glow(wx, wy, 2.2f * l.K, 0.35f, 1, 0);
                C.Stamp((int)wx, (int)wy, '▪', 1, 1, 0);
            }
        }
    }

    /// <summary>
    /// A hill seen whole, standing on the ground at (x, d): a dome of <paramref name="ramp"/> lit on
    /// the side of the day's light, ringed by the sheep tracks that follow its contours, the wind
    /// running over it. Returns the height of its crown.
    /// </summary>
    public static float Dome(Land l, float x, float d, float width, float height, string[] ramp, float yT)
    {
        var C = l.C; var N = l.N;
        float s = l.Scale(d), w = width * s, h = height * s, b = l.YAt(d), K = l.K;
        byte m = C.Mat($"dome{C.Mats.Count}", ramp, Edge.Contour, 5 + (int)(d * 4), bg: 1.4f);
        byte track = C.Mat($"domeTrack{C.Mats.Count}", Under, Edge.None, 6);
        float side = SunSide(l, x), o = l.R.R(0, 100), lk = 0.3f + 0.7f * l.Li.K, nightP = l.Li.Dark ? 0.55f : 0f;
        C.Paint((float px, float py, ref Px p) =>
        {
            float u = (px - x) / w;
            if (MathF.Abs(u) > 1) return;
            float prof = MathF.Pow(1 - u * u, 0.5f);
            float top = b - h * prof;
            if (py < top || py > b) return;
            float q = (b - py) / MathF.Max(0.5f, h * prof);          // 0 at the foot, 1 on the skyline
            float ws = 0.5f + 0.5f * MathF.Sin(px * 0.16f / K + py * 0.55f / K + N.Fbm(o + px * 0.04f, py * 0.09f, 3) * 6.5f);
            float lit = Math.Clamp(0.45f + 0.5f * u * side + 0.25f * q, 0, 1) * (0.6f + 0.4f * ws);
            float tex = N.Fbm(o + px * 0.9f, py * 1.3f, 2);
            float f = q * 7 + N.Fbm(o + px * 0.05f, 2, 2) * 0.8f;
            bool onTrack = f - MathF.Floor(f) < 0.13f && q < 0.92f;
            if (onTrack) { p.M = track; p.L = 0.06f * lk + 0.02f; p.Y = 0.3f; p.P = nightP; return; }
            p.M = m; p.L = (0.15f + 0.75f * lit) * (0.8f + 0.3f * tex) * lk;
            p.Y = yT * (0.35f + 0.65f * lit); p.P = nightP;
        }, x - w - 1, b - h - 1, x + w + 1, b + 0.5f);
        return b - h;
    }

    /// <summary>A church tower dark on the skyline at x, with its spire.</summary>
    public static void Spire(Land l, float x, float height)
    {
        var (sl, sy, sp) = l.Far(1f);
        float K = l.K / 0.75f, w = 1.6f * K, h = height * K, b = l.Horizon + 0.4f, nightP = l.Li.Dark ? 0.6f : 0f;
        byte m = l.C.Mat($"tower{l.C.Mats.Count}", new[] { " ", ".", ":", "▒" }, Edge.Contour, 5);
        l.C.Paint((float px, float py, ref Px p) =>
        {
            float dx = MathF.Abs(px - x);
            float eaves = b - h * 0.6f;
            if (py > b || dx > w) return;
            if (py < eaves && dx > w * (py - (b - h)) / (eaves - (b - h))) return;
            p.M = m; p.L = sl * 0.2f + 0.04f; p.Y = sy * 0.4f; p.P = MathF.Max(sp * 0.6f, nightP);
        }, x - w - 1, b - h - 1, x + w + 1, b + 0.5f);
        l.Notes.Add("a chapel");
    }

    /// <summary>
    /// A hedge running from beyond the picture's near edge on <paramref name="side"/> (-1 left) to
    /// the vanishing point: a dark bank of leaves whose lumpy top catches the light, its height
    /// shrinking with distance as the crop field's fence posts do. <paramref name="spread"/> is where
    /// its inner foot meets the picture's lower edge, as a fraction of the width from the vanishing
    /// point.
    /// </summary>
    public static void HedgeBank(Land l, float side, float spread, float height)
    {
        var C = l.C; var N = l.N;
        var (sl, sy, sp) = l.Far(1f);
        byte m = C.Mat($"hedgebank{C.Mats.Count}", Ramps.Foliage, Edge.Contour, 9, bg: 1.1f);
        float vx = l.Vx, o = l.R.R(0, 100), nightP = l.Li.Dark ? 0.6f : 0f, K = l.K;
        float sunSide = SunSide(l, vx), rimL = 0.35f + 0.45f * l.Li.K, rimY = l.Li.Dark ? 0.2f : 0.95f;
        C.Paint((float px, float py, ref Px p) =>
        {
            float d = (px - vx) / (side * spread * l.W);
            if (d <= 0.01f) return;
            float yG = l.YAt(d), s = l.Scale(d);
            float lump = N.Fbm(o + 6f / (d + 0.05f), 1.7f, 3);
            float top = yG - height * s * (0.75f + 0.5f * lump);
            if (py < top || py > yG + 0.5f) return;
            float tex = N.Value(o + px * 1.4f / K, py * 1.6f / K);
            bool rim = py - top < 0.9f * s && sunSide * side < 0.5f;
            p.M = m;
            p.L = rim ? rimL * (0.7f + 0.3f * tex) : (sl * 0.18f + 0.04f + 0.1f * tex * l.Li.K) * (0.7f + 0.3f * (py - top) / MathF.Max(1, yG - top));
            p.Y = rim ? rimY : sy * 0.4f; p.P = MathF.Max(sp * 0.5f, nightP);
        }, side < 0 ? 0 : vx, l.Horizon - height * K, side < 0 ? vx : l.W, l.H);
    }

    /// <summary>A tussock at (x, d): a hummock of bleached grass lit gold on its crown, dark at its
    /// foot, blades standing out of it.</summary>
    public static void Tussock(Land l, float x, float d, float size = 1f)
    {
        var C = l.C; var N = l.N;
        float s = l.Scale(d) * size, b = l.YAt(d), w = 2.6f * s, h = 2.2f * s;
        byte m = C.Mat($"tussock{C.Mats.Count}", Ramps.Straw, Edge.Contour, 6 + (int)(d * 4), bg: 1.3f);
        float side = SunSide(l, x), lk = 0.3f + 0.7f * l.Li.K, nightP = l.Li.Dark ? 0.55f : 0f, o = l.R.R(0, 100);
        C.Paint((float px, float py, ref Px p) =>
        {
            float u = (px - x) / w;
            if (MathF.Abs(u) > 1) return;
            float top = b - h * MathF.Sqrt(1 - u * u) * (0.85f + 0.3f * N.Value(o + px * 2 / l.K, 0));
            if (py < top || py > b) return;
            float q = (b - py) / h;
            float lit = Math.Clamp(0.3f + 0.6f * q + 0.3f * u * side, 0, 1);
            p.M = m; p.L = (0.06f + 0.8f * lit * lit) * lk; p.Y = 0.85f * lit; p.P = nightP;
        }, x - w - 1, b - h * 1.3f - 1, x + w + 1, b + 0.5f);
        byte blade = C.Mat($"tussockBlade{C.Mats.Count}", new[] { "." }, Edge.Linear, 7 + (int)(d * 4));
        for (int i = 0; i < 4; i++)
        {
            float a = l.R.R(-0.9f, 0.9f);
            C.Line(blade, x + a * w * 0.4f, b - h * 0.8f, x + a * w * 1.1f, b - h * (1.4f + l.R.R(0, 0.4f)), 0.35f, 0.7f * lk, 0.9f, nightP);
        }
    }

    /// <summary>
    /// A field of hummocks set out in perspective like the rows of a crop, each a dome of grass gold on
    /// its crown and dark at its foot, the gaps between them in shadow. Two materials for all of them.
    /// </summary>
    public static void TussockField(Land l, int rows = 6, float spacing = 6.5f, float size = 2.4f, float near = 0.28f)
    {
        var C = l.C; var N = l.N;
        byte m = C.Mat("tussocks", Ramps.Meadow, Edge.None, 7, bg: 1.3f);
        byte blade = C.Mat("tussock blades", new[] { "." }, Edge.Linear, 9);
        float lk = 0.3f + 0.7f * l.Li.K, nightP = l.Li.Dark ? 0.55f : 0f, o = l.R.R(0, 100);
        for (int k = 0; k < rows; k++)
        {
            float d = near + (1 - near) * MathF.Pow((k + 0.5f) / rows, 1.3f);
            float sc = l.Scale(d) * size, sp = spacing * sc * 0.75f, x = -l.R.R(0, sp);
            while (x < l.W + sp)
            {
                float cx = x + l.R.R(-0.3f, 0.3f) * sp, dd = Math.Clamp(d + l.R.R(-0.25f, 0.25f) / rows, 0, 1);
                float sz = size * l.R.R(0.8f, 1.15f), s = l.Scale(dd) * sz, b = l.YAt(dd), w = 2.6f * s, h = 2.0f * s;
                float side = SunSide(l, cx), jag = l.R.R(0, 100);
                // The shade it casts on the ground behind and beside it.
                C.Paint((float px, float py, ref Px p) =>
                {
                    float uu = (px - cx + side * 0.8f * s) / (w * 1.3f), vv = (py - b) / (0.7f * s + 0.3f);
                    float q = uu * uu + vv * vv;
                    if (q < 1) p.L *= 0.35f + 0.65f * q;
                }, cx - w * 2, b - s, cx + w * 2, b + s);
                C.Paint((float px, float py, ref Px p) =>
                {
                    float u = (px - cx) / w;
                    if (MathF.Abs(u) > 1) return;
                    float top = b - h * MathF.Pow(1 - u * u, 0.6f) * (0.8f + 0.4f * N.Value(jag + px * 2.5f / l.K, 0));
                    if (py < top || py > b) return;
                    float q = (b - py) / h;
                    float lit = Math.Clamp(0.35f + 0.6f * MathF.Sqrt(q) + 0.3f * u * side, 0, 1) * (q < 0.15f ? 0.4f : 1f);
                    float tex = N.Value(o + px * 1.7f, py * 2.3f);
                    p.M = m; p.L = (0.04f + 0.9f * lit * lit) * (0.8f + 0.35f * tex) * lk;
                    p.Y = 0.85f * lit + 0.1f; p.P = nightP;
                }, cx - w - 1, b - h * 1.3f - 1, cx + w + 1, b + 0.5f);
                if (s > 1.6f)
                    for (int i = 0; i < 2; i++)
                    {
                        float a = l.R.R(-0.9f, 0.9f);
                        C.Line(blade, cx + a * w * 0.4f, b - h * 0.8f, cx + a * w * 1.1f, b - h * (1.3f + l.R.R(0, 0.4f)), 0.35f, 0.7f * lk, 0.9f, nightP);
                    }
                x += sp;
            }
        }
    }

    /// <summary>
    /// A standing stone, or a cairn when <paramref name="cairn"/>, dark against the sky with a rim of
    /// the day's light down its lit side and a shadow at its foot.
    /// </summary>
    public static void Stone(Land l, float x, float d, float width, float height, bool cairn = false)
    {
        var C = l.C; var N = l.N;
        float s = l.Scale(d), w = width * s, h = height * s, b = l.YAt(d);
        var (sl, sy, sp) = l.Far(1f);
        float side = SunSide(l, x), nightP = l.Li.Dark ? 0.6f : 0f;
        float body = sl * 0.2f + 0.05f, rimL = 0.3f + 0.45f * l.Li.K, rimY = l.Li.Dark ? 0.2f : 0.85f;
        byte m = C.Mat($"stone{C.Mats.Count}", Ramps.Rock, Edge.Contour, 7 + (int)(d * 4));
        float lean = l.R.R(-0.12f, 0.12f), o = l.R.R(0, 100);
        C.Paint((float px, float py, ref Px p) =>
        {
            float uu = (px - x + side * 1.5f * s) / (w * 1.6f + 1.5f * s), vv = (py - b) / (0.7f * s + 0.3f);
            float q = uu * uu + vv * vv;
            if (q < 1) p.L *= 0.4f + 0.6f * q;
        }, x - w * 2 - 3 * s, b - s, x + w * 2 + 3 * s, b + s);
        var stones = new List<(float cx, float cy, float rx, float ry)>();
        if (cairn)
        {
            float y = b;
            int n = 6;
            for (int i = 0; i < n; i++)
            {
                float rx = w * (1 - i * 0.13f) * l.R.R(0.85f, 1.05f), ry = h / n * 0.75f;
                stones.Add((x + l.R.R(-0.15f, 0.15f) * w, y - ry, rx, ry));
                y -= ry * 1.45f;
            }
        }
        C.Paint((float px, float py, ref Px p) =>
        {
            float gx, gy;
            if (cairn)
            {
                float best = 0; gx = gy = 0;
                foreach (var q in stones)
                {
                    float uu = (px - q.cx) / q.rx, vv = (py - q.cy) / q.ry;
                    float v = 1 - (uu * uu + vv * vv);
                    if (v > best) { best = v; gx = uu; gy = vv; }
                }
                if (best <= 0) return;
            }
            else
            {
                float t = (b - py) / h;
                if (t < 0 || t > 1) return;
                float cx = x + lean * t * h, hw = w * (1 - 0.45f * t * t) * (0.9f + 0.2f * N.Value(o, py * 0.7f));
                gx = (px - cx) / hw; gy = -t;
                if (MathF.Abs(gx) > 1) return;
            }
            bool rim = gx * side > 0.5f || (gy < -0.6f && cairn);
            p.M = m;
            p.L = rim ? rimL * (0.75f + 0.25f * N.Value(px * 2, py * 2)) : body + 0.08f * N.Fbm(o + px * 1.3f, py * 1.3f, 2);
            p.Y = rim ? rimY : sy * 0.35f; p.P = MathF.Max(sp * 0.6f, nightP);
        }, x - w * 1.3f - 1, b - h * 1.2f - 1, x + w * 1.3f + h * 0.15f + 1, b + 0.3f);
    }

    /// <summary>A wall of trees across the horizon (or <paramref name="baseY"/>): dark, its crowns
    /// lumped and rimmed with the day's light where they face it.</summary>
    public static void Treeline(Land l, float height, float? baseY = null, float x0 = 0, float x1 = float.MaxValue,
                                float crown = 2.2f, float bump = 0.2f)
    {
        var C = l.C; var N = l.N;
        var (sl, sy, sp) = l.Far(1f);
        float b = baseY ?? l.Horizon + 0.4f, K = l.K, hh = height * K, o = l.R.R(0, 100);
        float nightP = l.Li.Dark ? 0.6f : 0f, rimL = 0.3f + 0.45f * l.Li.K, rimY = l.Li.Dark ? 0.2f : 0.9f;
        float sunX = l.Sun.x > -50 ? l.Sun.x : l.W * 0.5f;
        byte m = C.Mat($"treeline{C.Mats.Count}", Ramps.Foliage, Edge.Contour, 4, bg: 1.1f);
        Func<float, float> top = x =>
        {
            float u = x / (crown * K) + o, f = u - MathF.Floor(u);
            float cr = MathF.Sqrt(MathF.Max(0, 1 - (2 * f - 1) * (2 * f - 1)));
            return b - hh * (0.55f + 0.3f * N.Fbm(o + x * 0.08f / K, 1, 2) + bump * cr * (0.4f + 0.6f * N.Value(MathF.Floor(u), 3)));
        };
        C.Paint((float px, float py, ref Px p) =>
        {
            float t = top(px);
            if (py < t || py > b) return;
            float slope = top(px + 0.5f) - top(px - 0.5f);
            bool rim = py - t < 0.7f && slope * (sunX - px) < 0;
            p.M = m;
            // The upper part of each crown catches a little of the light, so the wall reads as
            // crowns and not as a cut-out.
            float lift = bump > 0.25f ? Math.Clamp(1 - (py - t) / (hh * 0.3f), 0, 1) * (slope * (sunX - px) < 0 ? 0.16f : 0.07f) * (0.3f + 0.7f * l.Li.K) : 0;
            p.L = rim ? rimL : sl * 0.18f + 0.04f + lift + 0.08f * N.Value(px * 1.7f, py * 1.7f);
            p.Y = rim ? rimY : sy * 0.35f; p.P = MathF.Max(sp * 0.6f, nightP);
        }, x0, b - hh * 1.2f - 1, x1, b + 0.5f);
    }

    /// <summary>
    /// The flank of a valley on <paramref name="side"/>: its foot running from the near corner of the
    /// picture to the vanishing point, its crest rising outward to <paramref name="height"/> cells,
    /// dark, scored with gullies, its crest rimmed where it faces the light.
    /// </summary>
    public static void Flank(Land l, float side, float height, float spread = 0.55f)
    {
        var C = l.C; var N = l.N;
        var (sl, sy, sp) = l.Far(1f);
        float vx = l.Vx, K = l.K, o = l.R.R(0, 100), nightP = l.Li.Dark ? 0.6f : 0f;
        bool faces = SunSide(l, vx) * side < 0;
        float rimL = 0.3f + 0.45f * l.Li.K, rimY = l.Li.Dark ? 0.2f : 0.9f;
        byte m = C.Mat($"flank{C.Mats.Count}", Ramps.Rock, Edge.Contour, 5, bg: 1.1f);
        C.Paint((float px, float py, ref Px p) =>
        {
            float dist = side * (px - vx);
            if (dist <= 0.5f) return;
            float foot = l.YAt(dist / (spread * l.W));
            float rise = MathF.Pow(Math.Clamp(dist / (l.W * 0.5f), 0, 1), 0.8f);
            float top = l.Horizon - height * K * rise * (0.75f + 0.4f * N.Fbm(o + px * 0.05f / K, 1, 3)) + 1;
            if (py < top || py > foot) return;
            float gully = N.Ridged(o + px * 0.35f / K + py * 0.12f * side, py * 0.05f, 3);
            bool rim = py - top < 0.8f && faces;
            float lit = faces ? 0.25f + 0.35f * gully : 0.1f + 0.15f * gully;
            p.M = m;
            p.L = rim ? rimL : (sl * 0.15f + 0.04f + lit * 0.35f * l.Li.K) * (0.7f + 0.3f * (py - top) / MathF.Max(1, foot - top));
            p.Y = rim ? rimY : sy * 0.3f + 0.1f * gully; p.P = MathF.Max(sp * 0.5f, nightP);
        }, side < 0 ? 0 : vx, 0, side < 0 ? vx : l.W, l.H);
    }

    /// <summary>A thorn bush at (x, d): a dark tangle with spines standing out of it.</summary>
    public static void Thorn(Land l, float x, float d, float size = 1f)
    {
        Lone(l, TreeKind.Shrub, x, d, size, rim: 1.2f, shadow: 0.4f);
        var (sl, sy, sp) = l.Far(1f);
        float s = l.Scale(d) * size, b = l.YAt(d), nightP = l.Li.Dark ? 0.6f : 0f;
        byte m = l.C.Mat($"spines{l.C.Mats.Count}", new[] { "." }, Edge.Linear, 8 + (int)(d * 4));
        for (int i = 0; i < 11; i++)
        {
            float a = l.R.R(-2.7f, -0.45f), r = l.R.R(3f, 5f) * s;
            float bx = x + l.R.R(-1.5f, 1.5f) * s, by = b - l.R.R(0.5f, 1.5f) * s;
            l.C.Line(m, bx, by, bx + MathF.Cos(a) * r * 1.2f, by + MathF.Sin(a) * r * 0.8f, 0.35f, sl * 0.2f + 0.06f, sy * 0.3f, nightP);
        }
    }
}
