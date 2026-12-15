#nullable disable
using System.Linq;
namespace Cathedral.Game.AreaArt;

/// <summary>
/// The woods' and the cold's share of the crop field's way of seeing: a light at the end of a ride
/// and the trunks standing dark against it in ranks that close on the vanishing point, a roof of
/// leaves drawn down at the sides into an arch, pools and bands of light laid over the floor in
/// perspective; and for the snow, the sand and the ice, wind bands, crests lit on one face and dark
/// on the other, a line of marker poles or footprints running away to the horizon. All of it is
/// paint over what <see cref="Land"/> has laid, sized by <see cref="Land.Scale"/> and placed by
/// fraction and depth.
/// </summary>
public static class WoodsColdKit
{

    static readonly string[] Glare = { " ", " ", ".", "·", ":", "·" };
    static readonly string[] Pale = { " ", ".", ":", "|", "‖", "│" };

    /// <summary>+1 when the light comes from the right of x, -1 from the left.</summary>
    public static float Side(Land l, float x) => l.Sun.x < -50 ? 1 : l.Sun.x > x ? 1 : -1;

    /// <summary>
    /// A trunk standing at (x, depth d) and rising to <paramref name="top"/> (a y; off the picture by
    /// default): nearly black, with a rim of light on the side the day is, paler and hazier with
    /// distance as the far ranks of a wood are. <paramref name="width"/> is at the foreground scale.
    /// </summary>
    public static void Trunk(Land l, float x, float d, float width, float top = -2, float lean = 0f, bool roots = false,
        bool pale = false, float bright = 1f)
    {
        float s = l.Scale(d), w = MathF.Max(0.3f, width * s), b = l.YAt(d);
        byte bark = l.C.Mat($"wc-trunk{l.C.Mats.Count}", pale ? Pale : Ramps.Bark, Edge.Contour, 6 + (int)(Math.Clamp(d, 0, 1) * 5));
        float side = Side(l, x);
        var (fl, fy, fp) = l.Far(1f);
        float haze = MathF.Pow(1 - Math.Clamp(d, 0, 1), 2.2f) * 0.85f;
        float o = x * 1.7f + d * 13;
        var (ty, tp) = l.Li.Tint(0.55f, l.Li.Dark ? 0.55f : 0.08f);
        l.C.Paint((float px, float py, ref Px p) =>
        {
            float up = b - py;
            float cx = x + lean * up;
            float flare = 1 + (roots ? 2.2f : 0.7f) * MathF.Pow(MathF.Max(0, 1 - up / ((roots ? 3f : 2f) * s)), 2);
            float u = (px - cx) / (w * flare);
            if (MathF.Abs(u) > 1) return;
            float rim = Math.Clamp((u * side - 0.35f) * 2.2f, 0, 1);
            float bk = l.N.Fbm(o + px * 1.5f / l.K, py * 0.25f / l.K, 3);
            float lum = (pale ? 0.35f : 0.03f) + l.Li.K * bright * ((pale ? 0.3f : 0.05f) + 0.55f * rim) * (0.6f + 0.6f * bk);
            p.M = bark;
            p.L = lum + (fl * 0.75f - lum) * haze;
            p.Y = ty * rim + (fy - ty * rim) * haze;
            p.P = tp + (fp - tp) * haze;
        }, x - w * 3.5f - MathF.Abs(lean) * l.H, top, x + w * 3.5f + MathF.Abs(lean) * l.H, b + 0.4f);
    }

    /// <summary>
    /// Ranks of trunks either side of a ride running to (vx, horizon): each rank a step nearer by
    /// <paramref name="ratio"/>, so they close up towards the vanishing point as the crop field's
    /// fence posts do. <paramref name="gap"/> is the ride's half width at the foot, a fraction of
    /// the picture's width. Drawn far to near.
    /// </summary>
    public static void Ranks(Land l, float vx, float gap, int n, float width, float ratio = 0.7f, float jitter = 0.25f,
        bool roots = false, bool pale = false, float top = -2, Action<float, float> crown = null)
    {
        l.UnderTrees = true;
        var spots = new List<(float x, float d)>();
        float span = l.H + 3 - l.Horizon, depth = MathF.Max(1, l.H - l.Horizon);
        for (int side = -1; side <= 1; side += 2)
        {
            float ph = l.R.R(0, 1);
            for (int k = 0; k < n; k++)
            {
                float t = MathF.Pow(ratio, k + ph);
                float d = t * span / depth;
                float x = vx + side * gap * l.W * t * (1 + l.R.R(-jitter, jitter)) + l.R.R(-1, 1) * jitter * 2 * l.K;
                spots.Add((x, d));
                // a second, deeper rank behind the first, half hidden
                if (l.R.Chance(0.35f)) spots.Add((x + side * l.R.R(0.4f, 0.9f) * gap * l.W * t, d * l.R.R(0.75f, 0.92f)));
            }
        }
        foreach (var (x, d) in spots.OrderBy(q => q.d))
        {
            if (crown != null) crown(x, d);
            Trunk(l, x, d, width * l.R.R(0.75f, 1.25f), top, l.R.R(-0.03f, 0.03f), roots && d > 0.5f, pale);
        }
    }

    /// <summary>Trunks scattered at random depths (a wood with no ride), far to near.</summary>
    public static void Stand(Land l, int n, float d0, float d1, float width, float x0 = -3, float x1 = float.NaN,
        bool roots = false, bool pale = false, float top = -2, (float x, float w)? avoid = null)
    {
        l.UnderTrees = true;
        if (float.IsNaN(x1)) x1 = l.W + 3;
        var spots = new List<(float x, float d)>();
        for (int i = 0; i < n; i++)
        {
            float d = MathF.Pow(l.R.R(0, 1), 1.4f) * (d1 - d0) + d0, x = l.R.R(x0, x1);
            if (avoid is { } a && MathF.Abs(x - a.x) < a.w * l.W * (0.15f + d)) continue;
            spots.Add((x, d));
        }
        foreach (var (x, d) in spots.OrderBy(q => q.d))
            Trunk(l, x, d, width * l.R.R(0.7f, 1.3f), top, l.R.R(-0.04f, 0.04f), roots && d > 0.4f, pale);
    }

    /// <summary>
    /// A roof of leaves drawn down at the sides into an arch over (vx): high and open over the
    /// ride, low and closed at the edges, almost black underneath with flecks of lit leaf.
    /// <paramref name="open"/> is the arch's height over the ride (a y), <paramref name="low"/> its
    /// lowest at the edges (a y).
    /// </summary>
    public static void Vault(Land l, float vx, float open, float low, float spread = 0.45f, bool needles = false, float flecks = 0.25f)
        => Vault(l, x => open + (low - open) * MathF.Pow(Math.Clamp(MathF.Abs(x - vx) / (spread * l.W), 0, 1), 0.75f), MathF.Max(open, low), needles, flecks);

    /// <summary>A roof of leaves down to <paramref name="edge"/>(x), ragged, almost black with flecks of lit leaf.</summary>
    public static void Vault(Land l, Func<float, float> edgeAt, float lowest, bool needles = false, float flecks = 0.25f)
    {
        l.UnderTrees = true;
        byte leaf = l.C.Mat($"wc-vault{l.C.Mats.Count}", needles ? Ramps.Needles : Ramps.Foliage, Edge.Contour, 11, bg: 1.1f);
        float o = l.R.R(0, 100);
        var (fy, fp) = l.Li.Tint(0.75f, l.Li.Dark ? 0.55f : 0.08f);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float rag = (l.N.Fbm(o + x * 0.18f / l.K, y * 0.3f / l.K, 3) - 0.5f) * 5 * l.K;
            float edge = edgeAt(x) + rag;
            if (y > edge) return;
            float n = l.N.Fbm(o + x * 0.35f / l.K, y * 0.6f / l.K, 3);
            float hole = l.N.Fbm(o * 2 + x * 0.25f / l.K, y * 0.45f / l.K, 2);
            if (hole > 0.74f && y > 1) return;                  // a gap, the sky through it
            float fleck = n > 1 - flecks ? (n - (1 - flecks)) / flecks : 0;
            float near = Math.Clamp((edge - y) / (4 * l.K), 0, 1);
            p.M = leaf;
            p.L = 0.03f + l.Li.K * (0.05f + 0.12f * n + 0.6f * fleck * (1 - 0.5f * near));
            p.Y = fy * fleck; p.P = fp;
        }, 0, 0, l.W, lowest + 6 * l.K);
    }

    /// <summary>
    /// Light laid over what is already painted between y0 and y1: lum is multiplied by
    /// (dim + (1 - dim) * k) and pulled to gold where k is high. The pools and bands of light on a
    /// wood's floor, the shadow of a crest on snow.
    /// </summary>
    public static void Lay(Land l, Func<float, float, float> k, float y0, float y1, float dim = 0.3f, float gold = 0.8f, float boost = 1.25f)
    {
        float yT = gold;
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float v = Math.Clamp(k(x, y), 0, 1.2f);
            p.L = MathF.Min(1, p.L * (dim + (boost - dim) * v));
            if (!l.Li.Dark) p.Y = MathF.Max(p.Y * (0.5f + 0.5f * v), yT * v * MathF.Min(1, l.Li.K + 0.2f));
            else p.P = MathF.Max(p.P, 0.55f);
        }, 0, y0, l.W, y1);
    }

    /// <summary>
    /// Bands of light running across the ground in perspective, as the wind runs over the crop:
    /// lit where the band is, the ground darker between. Slanted by <paramref name="slant"/>.
    /// Returns the band function for reuse.
    /// </summary>
    public static Func<float, float, float> Bands(Land l, float freq = 1f, float slant = 0.6f, float sharp = 2f)
    {
        float o = l.R.R(0, 100), vx = l.Vx;
        float depth = MathF.Max(1, l.H - l.Horizon);
        return (x, y) =>
        {
            float dy = MathF.Max(0.4f, y - l.Horizon);
            float z = depth / dy;                          // distance into the picture
            float u = (x - vx) / dy;                        // across
            float t = z * 0.9f * freq + u * slant * freq + l.N.Fbm(o + x * 0.05f / l.K, y * 0.1f / l.K, 3) * 1.6f;
            float s = 0.5f + 0.5f * MathF.Sin(t * MathF.Tau * 0.5f);
            return MathF.Pow(s, sharp);
        };
    }

    /// <summary>The ride's floor: lit along the ride, falling into shade under the trees at its sides.</summary>
    public static Func<float, float, float> RideLight(Land l, float vx, float gap)
        => (x, y) =>
        {
            float dy = MathF.Max(0.4f, y - l.Horizon);
            float u = MathF.Abs(x - vx) / (dy * gap * l.W / MathF.Max(1, l.H - l.Horizon) + 0.5f);
            return Math.Clamp(1.3f - u * 0.9f, 0, 1);
        };

    /// <summary>
    /// A bright opening at the end of a ride or the far side of a wood: the far distance glowing
    /// gold (or the night's purple), drawn over the sky and the far relief around (x, y).
    /// </summary>
    public static void Opening(Land l, float x, float y, float rx, float ry, float strength = 0.55f)
    {
        float k = l.Li.Dark ? 0.35f : 1f;
        l.C.Glow(x, y, rx, strength * k, l.Li.Dark ? 0.1f : 0.95f, l.Li.Dark ? 0.6f : 0.05f, rx / ry);
    }

    /// <summary>
    /// The depth of a wood seen between its trunks: a haze down to the horizon from
    /// <paramref name="top"/>, brightest about (x) where the light comes through, with the far ranks
    /// of stems standing faint in it. Gold by day, low purple at night.
    /// </summary>
    public static void Haze(Land l, float x, float top, float rx, float bright = 1f, float stems = 0.5f)
    {
        byte m = l.C.Mat($"wc-haze{l.C.Mats.Count}", Glare, Edge.None, 2, bg: 2f);
        float o = l.R.R(0, 100);
        var (fl, fy, fp) = l.Far(1f);
        float hy = MathF.Max(0.35f, l.Li.Y + (l.Li.Dark ? 0 : 0.45f));
        l.C.Paint((float px, float py, ref Px p) =>
        {
            float u = (px - x) / rx, v = MathF.Max(0, (l.Horizon - py) / MathF.Max(1, l.Horizon - top));
            float k = MathF.Exp(-u * u * 1.5f) * (1 - 0.6f * v);
            float sv = l.N.Value(o + px * 0.45f / l.K, 3);
            float stem = sv > 0.8f ? 1 - stems * (0.3f + 0.7f * (1 - k)) * (1 - 0.5f * v) : 1;
            float lum = ((0.25f + 0.75f * k) * (l.Li.Dark ? 0.35f : 0.95f) * bright + 0.05f) * stem;
            lum *= 0.9f + 0.2f * l.N.Fbm(o + px * 0.2f, py * 0.3f, 2);
            p.M = m; p.L = lum;
            p.Y = l.Li.Dark ? 0.05f : hy * (0.5f + 0.5f * k);
            p.P = l.Li.Dark ? 0.6f : fp * (1 - k);
        }, 0, top, l.W, l.Horizon + 0.6f);
    }

    /// <summary>
    /// The wood seen from outside it: a wall of crowns standing dark on the horizon (or on
    /// <paramref name="baseY"/>), each crown its own bump — round for leaves, a spike for needles —
    /// its top rimmed with the sky's light, the dark under the eaves broken by a few pale trunks.
    /// The crop field's copse, the whole width of the picture. Returns the wall's top.
    /// </summary>
    public static Func<float, float> WoodWall(Land l, float height, bool pine, float x0 = -4, float x1 = float.NaN, float? baseY = null,
        float crown = 1f, float bright = 1f)
    {
        if (float.IsNaN(x1)) x1 = l.W + 4;
        if (x1 - x0 > l.W * 0.6f) l.Treeline = true;
        float b = baseY ?? l.Horizon + 0.5f, h = height * l.K / 0.75f;
        var cs = new List<(float x, float r, float t)>();
        for (float x = x0; x < x1;)
        {
            float r = l.R.R(1.6f, 3.2f) * crown * l.K / 0.75f * (pine ? 0.75f : 1f);
            cs.Add((x, r, h * l.R.R(0.65f, 1.05f)));
            x += r * l.R.R(0.9f, 1.5f);
        }
        var arr = cs.ToArray();
        Func<float, float> top = x =>
        {
            float best = b - h * 0.45f;
            foreach (var (cx, r, t) in arr)
            {
                float u = (x - cx) / r;
                if (MathF.Abs(u) >= 1) continue;
                float prof = pine ? 1 - MathF.Abs(u) : MathF.Sqrt(1 - u * u);
                best = MathF.Min(best, b - t + r * (1 - prof) * (pine ? 2.2f : 0.9f));
            }
            return best;
        };
        byte m = l.C.Mat($"wc-wall{l.C.Mats.Count}", pine ? Ramps.Needles : Ramps.Foliage, Edge.Contour, 4, bg: 1.1f);
        var (sl, sy, sp) = l.Far(1f);
        float o = l.R.R(0, 100);
        float rimY = l.Li.Low ? 0.95f : l.Li.Dark ? 0.1f : 0.5f;
        float sideK = Side(l, l.W / 2f);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float t = top(x);
            if (y < t || y > b) return;
            float into = (y - t) / MathF.Max(1, b - t);
            float n = l.N.Fbm(o + x * 0.5f / l.K, y * 0.8f / l.K, 3);
            // the crown this point is on, rounded and lit from the day's side
            float lit = 0;
            foreach (var (cx, r, ct) in arr)
            {
                float u = (x - cx) / r;
                if (MathF.Abs(u) >= 1) continue;
                float v = (y - (b - ct + r * 0.9f)) / (r * 0.9f);
                if (v < -1.2f || v > 1) continue;
                lit = MathF.Max(lit, Math.Clamp(0.5f + 0.5f * u * sideK - 0.4f * v, 0, 1) * (1 - Math.Clamp(v, 0, 1)));
            }
            n = n * 0.6f + lit * 0.7f;
            float rim = y - t < 0.9f * l.K ? 1 : 0;
            float trunk = into > 0.55f && l.N.Value(o + x * 0.6f / l.K, 7) > 0.82f ? 0.12f : 0;
            p.M = m;
            p.L = (0.03f + (0.04f + 0.42f * n * (1 - 0.7f * into)) * bright + trunk + rim * 0.3f * (0.3f + 0.7f * l.Li.K)) * (0.5f + 0.5f * l.Li.K) + sl * 0.08f;
            p.Y = rim > 0 ? rimY : MathF.Max(sy * 0.3f, l.Li.Dark ? 0 : 0.3f * n); p.P = MathF.Max(sp * 0.6f, l.Li.Dark ? 0.6f : 0.05f);
        }, x0 - 4, b - h * 1.2f - 4, x1 + 4, b + 0.5f);
        return top;
    }

    /// <summary>
    /// Water as a mirror: wherever <paramref name="water"/> says, what stands above the
    /// <paramref name="line"/> is laid into it upside down, darkened and broken by the ripple, so a
    /// dark wood or a pale berg stands on its own image. Call after the things to be reflected.
    /// </summary>
    public static void Mirror(Land l, Func<float, float, bool> water, float line, float strength = 0.7f, float ripple = 1f)
    {
        float o = l.R.R(0, 100);
        var c = l.C;
        l.C.Paint((float x, float y, ref Px p) =>
        {
            if (!water(x, y)) return;
            float dy = y - line;
            float wob = (l.N.Fbm(o + x * 0.15f, y * 1.6f, 2) - 0.5f) * ripple * (0.6f + dy * 0.15f);
            float sy = line - dy * 0.85f;
            if (sy < 0) return;
            var src = c.At(x + wob, sy);
            float k = strength * (0.75f + 0.25f * l.N.Value(o + x * 0.4f, y * 2.2f));
            p.L += (src.L * 0.85f - p.L) * k;
            p.Y += (src.Y * 0.8f - p.Y) * k;
            p.P += (MathF.Max(src.P, 0.25f) - p.P) * k * 0.7f;
        }, 0, line, l.W, l.H);
    }

    /// <summary>
    /// A roof of tree crowns seen from above it, rolling away in perspective from
    /// <paramref name="d0"/> to the horizon: rows of rounded crowns closing up with distance, each
    /// lit on its sunward shoulder and dark in the troughs, the wind's bands of light running over
    /// them. The crop's rows, made of trees.
    /// </summary>
    public static void Roof(Land l, float d0 = 0f, bool pine = false, float bright = 1f)
    {
        l.UnderTrees = true;
        byte leaf = l.C.Mat($"wc-roof{l.C.Mats.Count}", pine ? Ramps.Needles : Ramps.Foliage, Edge.Contour, 9, bg: 1.3f);
        var r = l.C.Rng;
        float sx = l.Sun.x < -50 ? l.W * 0.3f : l.Sun.x;
        var bands = Bands(l, 0.6f, 0.8f, 1.5f);
        var puffs = new List<(float x, float d, float s)>();
        for (int k = 0; k < 18; k++)
        {
            float d = MathF.Pow(0.74f, k) * 1.15f;
            if (d < d0) break;
            float s = l.Scale(d);
            float step = 8.5f * s * (pine ? 0.6f : 1f);
            for (float x = -step * r.R(0, 1); x < l.W + step; x += step * r.R(0.75f, 1.2f))
                puffs.Add((x + r.R(-0.3f, 0.3f) * step, d + r.R(-0.02f, 0.02f) * d, s));
        }
        foreach (var (x, d, s) in puffs.OrderBy(t => t.d))
        {
            float rx = 5.2f * s * (0.7f + 0.6f * d) * (pine ? 0.55f : 1f) * r.R(0.85f, 1.2f), ry = 2.6f * s * (pine ? 1.5f : 1f) * r.R(0.85f, 1.15f);
            float cy = l.YAt(Math.Min(d, 1.3f)) - ry * 0.3f, o = r.R(0, 100);
            float haze = MathF.Pow(1 - Math.Clamp(d, 0, 1), 3) * 0.6f;
            var (fl, fy, fp) = l.Far(1f);
            l.C.Paint((float px, float py, ref Px p) =>
            {
                float u = (px - x) / rx, v = (py - cy) / ry;
                float rag = (l.N.Fbm(o + px * 0.6f / l.K, py * 0.8f / l.K, 2) - 0.5f) * 0.5f;
                float shape = pine ? MathF.Abs(u) * 1.2f + MathF.Max(0, -v) * 0.9f - 0.2f : u * u + v * v;
                if (shape > 1 + rag || v > 0.7f) return;
                float lit = Math.Clamp(0.55f - 0.5f * v + 0.35f * u * (sx > x ? 1 : -1), 0, 1);
                float leaves = l.N.Fbm(px * 1.2f / l.K + o, py * 1.6f / l.K, 3);
                float band = 0.55f + 0.6f * bands(px, MathF.Max(py, l.Horizon + 0.5f));
                float lum = (0.02f + 0.85f * lit * lit * (0.6f + 0.6f * leaves) * band) * l.Li.K * bright + 0.02f;
                p.M = leaf; p.L = lum + (fl * 0.75f - lum) * haze;
                var (ty, tp) = l.Li.Tint(0.25f + 0.65f * lit * band, l.Li.Dark ? 0.55f : 0.04f);
                p.Y = ty + (fy - ty) * haze; p.P = tp + (fp - tp) * haze;
            }, x - rx - 2, cy - ry * 1.6f - 2, x + rx + 2, cy + ry);
        }
    }

    /// <summary>A path running from the horizon at the vanishing point to the foot of the picture.</summary>
    public static Func<float, float, bool> Path(Land l, float vx, float nx, float nearW, float wiggle = 3f)
        => l.River(vx, nx, 0.3f, nearW, wiggle);

    /// <summary>
    /// Glyphs standing in a line from the near edge of the picture to the vanishing point, closing
    /// up with distance: marker poles, posts, footprints, stakes. The eye's way in.
    /// </summary>
    public static void Line(Land l, float x0, float vx, int n, float height, float lum = 0.5f, float y = 0.3f, float p = 0f,
        float ratio = 0.74f, float wobble = 0f, char? glyph = null, float width = 0.8f)
    {
        byte m = l.C.Mat($"wc-line{l.C.Mats.Count}", new[] { "." }, Edge.Linear, 9);
        var r = l.C.Sub("line" + x0);
        var (ty, tp) = l.Li.Tint(y, p);
        for (int k = 0; k < n; k++)
        {
            float t = MathF.Pow(ratio, k + 0.3f);
            float py = l.Horizon + (l.H + 2 - l.Horizon) * t;
            float px = vx + (x0 - vx) * t + MathF.Sin(k * 1.3f + x0) * wobble * t * l.K;
            if (px < -1 || px > l.W + 1 || py > l.H + 0.5f) continue;
            if (glyph is char g) { l.C.Stamp((int)px, (int)py, g, lum * (0.45f + 0.55f * l.Li.K) + 0.05f, ty, tp); continue; }
            float h = height * t * l.K / 0.75f;
            l.C.Line(m, px, py, px, py - h, MathF.Max(0.35f, width * t), lum * (0.35f + 0.65f * l.Li.K) + 0.05f, ty, tp);
        }
    }

    /// <summary>
    /// Ridges across the ground in perspective, each with a face lit towards the day and a face in
    /// shade, sharp at the crest: dune crests, sastrugi, swell of snow. <paramref name="freq"/> is
    /// how many crests, <paramref name="wave"/> how far they curve.
    /// </summary>
    public static void Crests(Land l, GroundKind g, float freq = 1f, float wave = 0.6f, float contrast = 0.8f, float y0 = -1, float gold = -1)
    {
        var (ramp, l0, yy, pp) = l.GroundLook(g);
        byte m = l.C.Mat($"wc-crest{l.C.Mats.Count}", ramp, Edge.None, 3, bg: 1.4f);
        byte sh = l.C.Mat($"wc-crestShade{l.C.Mats.Count}", Ramps.Dark, Edge.None, 3, bg: 1.2f);
        float o = l.R.R(0, 100), vx = l.Vx, depth = MathF.Max(1, l.H - l.Horizon);
        float side = Side(l, l.W / 2);
        var (fl, fy, fp) = l.Far(1f);
        float top = y0 < 0 ? l.Horizon : y0;
        float yT = gold >= 0 ? gold : g is GroundKind.Snow or GroundKind.Ice ? 0.42f : MathF.Min(0.95f, yy * 1.6f + 0.06f);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float dy = MathF.Max(0.35f, y - l.Horizon);
            float d = Math.Clamp(dy / depth, 0, 1), z = depth / dy;
            float u = (x - vx) / dy;
            float t = z * 0.55f * freq + MathF.Sin(u * 1.3f + o) * wave + (l.N.Fbm(o + x * 0.04f / l.K, y * 0.08f / l.K, 3) - 0.5f) * 1.4f;
            float f = t - MathF.Floor(t);
            // the near face of a crest (f near 1) is towards the viewer; lit or shaded by where the
            // day is against the crest's lean
            // the long windward slope rises lit to the crest; the steep slip face behind it falls
            // into shade, softened where the crest turns towards the light
            float lean = 0.5f + 0.5f * MathF.Cos(u * 1.3f + o) * side;
            bool lit = f < 0.68f;
            float shade = lit ? 0.6f + 0.5f * (f / 0.68f) : 0.16f + 0.25f * lean;
            float lum = (1.2f * l0) * (1 - contrast + contrast * shade) * (0.85f + 0.3f * l.N.Fbm(x * 0.9f, y * 1.3f, 2)) * (0.65f + 0.5f * d);
            lum = lum * (0.3f + 0.7f * l.Li.K) + 0.03f;
            float haze = MathF.Pow(1 - d, 4) * 0.45f;
            var (ty, tp) = l.Li.Tint(lit ? yT : yT * 0.3f, pp + (lit ? 0 : 0.2f));
            p.M = lit ? m : sh;
            p.L = lum + (fl * 0.8f - lum) * haze;
            p.Y = ty + (fy - ty) * haze; p.P = tp + (fp - tp) * haze;
        }, 0, top, l.W, l.H);
    }

    /// <summary>A shape standing dark on the horizon against the light: a far line of trees, a
    /// headland, an ice wall, at <paramref name="near"/> close to black.</summary>
    public static void Skyline(Land l, ReliefKind kind, float height, float x0 = 0, float x1 = float.MaxValue)
        => l.Relief(kind, height, 1f, x0: x0, x1: x1);

    /// <summary>Glyphs in purple scattered over the near ground: the one accent of a cold or dark place.</summary>
    public static void Accent(Land l, string glyphs, float density, float d0 = 0.4f, float d1 = 1f, string tag = "accent")
        => l.Scatter(glyphs, density, 0.8f, 0, 0.95f, d0, d1, tag: tag);
}
