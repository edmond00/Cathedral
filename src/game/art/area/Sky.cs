#nullable disable
namespace Cathedral.Game.AreaArt;

/// <summary>Skies, heavenly bodies, clouds and ridgelines shared by the outdoor areas.</summary>
public static class Sky
{
    public static readonly string[] SkyRamp = { " ", " ", " ", " ", " ", "·" };
    public static readonly string[] CloudRamp = { " ", " ", ".", "·", ":", "~", "≈" };
    public static readonly string[] FarRamp = { " ", ".", "·", ":", "-", "=" };
    public static readonly string[] FoliageRamp = { " ", ".", ",", ";:", "*;", "%*", "&%♣", "@&" };
    public static readonly string[] RockRamp = { " ", ".", "·", ":", ";", "+", "%", "#", "@" };
    public static readonly string[] StrataRamp = { " ", ".", "·", ":", ";", "=", "≡", "#", "@" };
    public static readonly string[] WaterRamp = { " ", " ", "-", "~", "≈", "═" };

    public static (float L, float Y, float P) At(Tod tod, float t)
    {
        // t: 0 at the zenith, 1 at the horizon
        return tod switch
        {
            Tod.Day => (0.42f + 0.3f * t, 0.05f + 0.15f * t * t, 0.0f),
            Tod.Dawn => (0.22f + 0.70f * t * t, 0.85f * t * t, 0.75f * (1 - t)),
            Tod.Dusk => (0.12f + 0.66f * t * t * t, 0.95f * MathF.Pow(t, 4), 0.95f * (1 - MathF.Pow(t, 4))),
            _ => (0.05f + 0.18f * t * t, 0f, 0.85f),
        };
    }

    public static byte Paint(Canvas c, Tod tod, float horizon)
    {
        byte sky = c.Mat("sky", SkyRamp, Edge.None, 0, bg: 1.9f);
        c.Paint((float x, float y, ref Px p) =>
        {
            float t = Math.Clamp(y / horizon, 0, 1);
            var (l, yy, pp) = At(tod, t);
            l += (c.N.Fbm(x * 0.05f, y * 0.12f, 3) - 0.5f) * 0.06f;
            p.M = sky; p.L = l; p.Y = yy; p.P = pp;
        }, 0, 0, c.W, horizon + 1);
        return sky;
    }

    public static void Stars(Canvas c, Tod tod, float horizon, int count)
    {
        if (tod != Tod.Night && tod != Tod.Dusk) return;
        var rng = c.Sub("stars");
        for (int i = 0; i < count; i++)
        {
            // The same stars every night; dusk shows only the brightest, high up.
            int x = rng.I(0, c.W), y = rng.I(0, (int)(horizon * 0.85f));
            float b = rng.F();
            if (tod == Tod.Dusk && (b < 0.6f || y > horizon * 0.4f)) continue;
            char ch = b > 0.95f ? '*' : b > 0.85f ? '+' : b > 0.5f ? '·' : '.';
            c.Stamp(x, y, ch, 0.45f + b * 0.55f, b > 0.9f ? 0.4f : 0f, b > 0.9f ? 0f : 0.35f);
        }
    }

    // ── The heavens ──
    // There is no sun and no lone moon: the worlds are eggmoons adrift in the cosmic sea, and it is
    // their light that makes day. One bright eggmoon crosses the sky with the hours (low and gold at
    // dawn, high by day, low again at dusk, gone at night); the lesser bodies keep their places,
    // pale ghosts by day and the lamps of the night. All of them come from the seed alone, so the
    // same place has the same sky at every hour.

    public enum BodyKind { Egg, Pearl, Ringed, Banded, Hatched }

    public struct Body
    {
        public float X, Y, R, Elong, Tilt, Egg, Phase, PhaseAng, Yt, Pt;
        public BodyKind Kind;
    }

    public static readonly string[] BodyRamp = { " ", ".", ":", "o", "O", "@", "@" };

    public static Body RandomBody(Rng rng, BodyKind kind, float x, float y, float r)
    {
        int tint = rng.I(0, 3); // grey, purple or pale gold
        return new Body
        {
            X = x, Y = y, R = r, Kind = kind,
            Elong = kind == BodyKind.Pearl ? 1f : rng.R(1.1f, 1.45f),
            Tilt = rng.R(-0.9f, 0.9f),
            Egg = kind == BodyKind.Pearl ? 0 : rng.R(0.1f, 0.3f) * (rng.Chance(0.5f) ? 1 : -1),
            Phase = rng.R(0.15f, 1f), PhaseAng = rng.R(0, MathF.PI * 2),
            Yt = tint == 2 ? 0.45f : 0, Pt = tint == 1 ? 0.75f : 0.1f,
        };
    }

    /// <summary>Paint one heavenly body. bright scales its light; striped cuts it into the bars of
    /// the retro low light.</summary>
    public static void DrawBody(Canvas c, byte mat, byte ring, Body b, float bright, float horizon, bool striped = false, float yBoost = 0, float pBoost = 0, float ghost = 0)
    {
        float ca = MathF.Cos(b.Tilt), sa = MathF.Sin(b.Tilt);
        float rx = b.R * b.Elong, ext = b.Kind == BodyKind.Ringed ? rx * 2.2f : rx * 1.4f;
        // Light from a direction in 3D: Phase 1 lights the face, 0 leaves a thin rim.
        float lz = b.Phase * 2 - 1, lxy = MathF.Sqrt(MathF.Max(0, 1 - lz * lz));
        float lx = MathF.Cos(b.PhaseAng) * lxy, ly = MathF.Sin(b.PhaseAng) * lxy;
        float crackOff = Noise.Hash((int)(b.X * 7), (int)(b.Y * 3), c.Seed) % 1000 / 1000f;

        void Ring(bool front) => c.Paint((float x, float y, ref Px p) =>
        {
            if (y > horizon) return;
            float dx = x - b.X, dy = y - b.Y;
            float u = dx * ca + dy * sa, v = -dx * sa + dy * ca;
            if ((v > 0) != front) return;
            float e = MathF.Sqrt((u / (rx * 2f)) * (u / (rx * 2f)) + (v / (b.R * 0.45f)) * (v / (b.R * 0.45f)));
            if (MathF.Abs(e - 1) * rx * 2f > 0.3f) return;
            p.M = ring; p.L = bright * 0.8f; p.Y = b.Yt + yBoost; p.P = b.Pt + pBoost;
        }, b.X - ext, b.Y - ext, b.X + ext, b.Y + ext);

        if (b.Kind == BodyKind.Ringed) Ring(false);
        c.Paint((float x, float y, ref Px p) =>
        {
            if (y > horizon) return;
            float dx = x - b.X, dy = y - b.Y;
            float u = dx * ca + dy * sa, v = -dx * sa + dy * ca;
            float un = u / rx, vn = v / (b.R * (1 + b.Egg * un));
            float d2 = un * un + vn * vn;
            if (d2 > 1) return;
            if (b.Kind == BodyKind.Hatched)
            {
                // The top of the shell is gone, broken along a jagged line: a cup of a world.
                float crack = -0.15f + 0.22f * MathF.Sin(un * 9 + crackOff * 6) + 0.1f * MathF.Sin(un * 23);
                if (vn < crack)
                {
                    // Above the break: the dark inside of the far shell wall, then empty sky.
                    if (d2 > 0.8f || vn < crack - 0.75f) return;
                    p.M = mat; p.L = MathF.Max(bright * 0.06f, p.L * (ghost > 0 ? 0.75f : 0.4f)); p.Y = MathF.Min(1, b.Yt + yBoost) * 0.5f; p.P = MathF.Min(1, b.Pt + pBoost);
                    return;
                }
            }
            if (striped && dy > -b.R * 0.2f)
            {
                float band = (dy + b.R * 0.2f) / (b.R * 1.2f);
                if ((y * 1.6f % 1.6f) / 1.6f < band * 0.75f) return;
            }
            float nz = MathF.Sqrt(1 - d2);
            float lit = Math.Clamp(un * lx + vn * ly + nz * lz, 0, 1);
            float surf = b.Kind switch
            {
                BodyKind.Banded => 0.75f + 0.25f * MathF.Sin(vn * 8 + c.N.Fbm(un * 2 + b.X, vn * 2, 2) * 4),
                BodyKind.Pearl => 0.85f + 0.5f * MathF.Exp(-((un + 0.35f) * (un + 0.35f) + (vn + 0.35f) * (vn + 0.35f)) * 9),
                BodyKind.Hatched => 0.75f + 0.25f * c.N.Fbm(x * 0.8f, y * 0.8f, 2),
                _ => 0.7f + 0.3f * c.N.Fbm(x * 0.6f + b.X, y * 0.6f, 3),
            };
            float limb = 0.75f + 0.25f * nz;               // darker towards the edge
            float L = MathF.Min(1, bright * (0.1f + 0.9f * lit) * surf * limb);
            float Yb = MathF.Min(1, b.Yt + yBoost), Pb = MathF.Min(1, b.Pt + pBoost);
            if (ghost > 0)
            {
                // A ghost in a bright sky: the dark side is the sky itself, a shade deeper, and only
                // the lit crescent stands out. A body's night side drawn black by day read as a hole.
                float sk = p.L;
                L = sk * (0.86f + 0.1f * nz) + MathF.Max(0, L - sk * 0.6f) * (1 - ghost);
                float kC = Converter.Contrast;
                if (kC > 0)
                {
                    // With contrast: a dark body against the bright sky, its lit limb a thin bright rim.
                    float rim = d2 > 0.5f && lit > 0.2f ? bright : 0;
                    float dark = sk * 0.12f + 0.08f * lit;
                    L += (MathF.Max(dark, rim) - L) * kC;
                }
                Yb = p.Y + (Yb - p.Y) * (1 - ghost); Pb = p.P + (Pb - p.P) * (1 - ghost * 0.5f);
            }
            p.M = mat; p.L = MathF.Min(1, L); p.Y = Yb; p.P = Pb;
        }, b.X - ext, b.Y - ext, b.X + ext, b.Y + ext);
        if (b.Kind == BodyKind.Ringed) Ring(true);
    }

    /// <summary>The sky's bodies for one place at one hour. Returns the brightest, so a sea can
    /// carry its reflection.</summary>
    public enum Daylight { Veil, Cluster, HatchedEgg }

    public static string Caption(Daylight d, Tod tod) => tod == Tod.Night ? "" : d switch
    {
        Daylight.Veil => ", veiled light",
        Daylight.Cluster => ", a knot of suns",
        _ => ", hatched day-egg",
    };

    /// <summary>The sky's bodies. Returns where the light is (for reflections) and what gives the day.</summary>
    public static (float x, float y, float r, Daylight light) Heavens(Canvas c, Tod tod, float horizon)
    {
        var rng = c.Sub("heavens");
        byte mat = c.Mat("body", BodyRamp, Edge.Contour, 1, bg: 1.6f);
        byte day = c.Mat("dayEgg", new[] { " ", "-", "=", "≡", "≡" }, Edge.Contour, 1, bg: 2.4f);
        byte ring = c.Mat("ring", new[] { "." }, Edge.Linear, 2);
        int W = c.W;

        // The day-egg: one large bright body on an arc across the sky.
        float dr = rng.R(3.2f, 5f) * W / 80f;
        float dir = rng.Chance(0.5f) ? 1 : -1;
        (float x, float y) ArcAt(float t) => (W * (0.5f + dir * (t - 0.5f) * 0.8f), horizon - MathF.Sin(t * MathF.PI) * horizon * 0.72f + dr * 0.5f);
        var dayEgg = RandomBody(rng, rng.Chance(0.5f) ? BodyKind.Egg : BodyKind.Banded, 0, 0, dr);
        dayEgg.Phase = 1; dayEgg.Yt = 1; dayEgg.Pt = 0;
        // What gives the day, from its own stream so the rest of the sky is untouched by the choice:
        // usually a veil of light with no disc, or a knot of small suns; rarely a hatched day-egg.
        var dl = c.Sub("daylight");
        float roll = dl.F();
        var light = roll < 0.5f ? Daylight.Veil : roll < 0.87f ? Daylight.Cluster : Daylight.HatchedEgg;
        if (light == Daylight.HatchedEgg) dayEgg.Kind = BodyKind.Hatched;
        var knot = new List<(float dx, float dy, float r)>();
        int suns = dl.I(4, 8);
        for (int i = 0; i < suns; i++)
        {
            float a = dl.R(0, MathF.Tau), d = MathF.Sqrt(dl.F()) * dr * 1.8f;
            knot.Add((MathF.Cos(a) * d * 1.4f, MathF.Sin(a) * d * 0.7f, MathF.Max(1.1f, dl.R(1.0f, 2.0f) * W / 80f) * (i == 0 ? 1.5f : 1)));
        }
        float veilO = dl.R(0, 99);
        var path = new[] { ArcAt(0.1f), ArcAt(0.5f), ArcAt(0.9f) };

        // The lesser bodies, fixed in the sky, kept clear of the day-egg's path.
        var minors = new List<Body>();
        int n = rng.I(2, 6);
        for (int tries = 0; minors.Count < n && tries < 60; tries++)
        {
            var kind = (BodyKind)rng.I(0, 5);
            float r = rng.R(1.8f, 4.2f) * W / 80f;
            if (kind == BodyKind.Pearl) r *= 0.7f;
            float x = rng.R(r * 2, W - r * 2), y = rng.R(1 + r, horizon * 0.7f);
            bool clear = path.All(q => MathF.Abs(q.x - x) > dr * 1.6f + r * 2.4f + 2 || MathF.Abs(q.y - y) > dr + r * 1.6f + 1)
                && minors.All(m => MathF.Abs(m.X - x) > m.R * 2.4f + r * 2.4f + 1 || MathF.Abs(m.Y - y) > m.R + r + 1);
            if (clear) minors.Add(RandomBody(rng, kind, x, y, r));
        }

        float minorBright = tod switch { Tod.Day => 0.78f, Tod.Night => 1f, _ => 0.85f };
        float pNight = tod == Tod.Night ? 0.3f : 0;
        foreach (var m in minors)
        {
            if (tod == Tod.Night) c.Glow(m.X, m.Y, m.R * 3.5f, 0.2f * m.R / 2, m.Yt, MathF.Max(m.Pt, 0.5f));
            float ghost = tod switch { Tod.Day => 0.6f, Tod.Night => 0f, _ => 0.3f };
            DrawBody(c, mat, ring, m, m.Kind == BodyKind.Hatched ? minorBright * 0.55f : minorBright, horizon, false, 0, pNight, ghost);
        }

        if (tod == Tod.Night)
        {
            var big = minors.Count > 0 ? minors.OrderByDescending(m => m.R).First() : new Body { X = W / 2f, Y = horizon / 2, R = 1 };
            return (big.X, big.Y, big.R, light);
        }
        var (ex, ey) = tod switch { Tod.Dawn => path[0], Tod.Day => path[1], _ => path[2] };
        bool low = tod != Tod.Day;
        switch (light)
        {
            case Daylight.Veil:
            {
                // A veil: light with no disc, as if the sea itself were bright there. It brightens the sky
                // in a wide ragged smear laid in thin layers, so no edge ever reads as a rim.
                float rx = dr * (low ? 6f : 5f), ry = dr * (low ? 1f : 1.4f);
                c.Glow(ex, ey, dr * 8, low ? 0.4f : 0.22f, 0.95f, 0f, 1.6f);
                c.Paint((float x, float y, ref Px p) =>
                {
                    if (y > horizon) return;
                    float wob = c.N.Fbm(veilO + x * 0.06f, y * 0.12f, 3);
                    float u = (x - ex) / rx, v = (y - ey + (wob - 0.5f) * ry * 1.2f) / ry;
                    float k = MathF.Exp(-(u * u * 1.3f + v * v) * 1.8f) * (0.55f + 0.7f * wob);
                    float layers = 0.6f + 0.4f * MathF.Sin(y * 2.6f + wob * 5);
                    p.L = MathF.Min(1, p.L + k * layers * 0.6f); p.Y = MathF.Max(p.Y, MathF.Min(1, 1.2f * k)); p.P *= 1 - MathF.Min(1, k);
                }, ex - rx * 2.2f, ey - ry * 2.5f, ex + rx * 2.2f, ey + ry * 2.5f);
                break;
            }
            case Daylight.Cluster:
            {
                // A knot of small suns, the largest leading: round, not striped like the day-egg.
                byte sun = c.Mat("sun", new[] { " ", "·", "o", "O", "@", "@" }, Edge.Contour, 1, bg: 2.2f);
                c.Glow(ex, ey, dr * (low ? 6.5f : 5.5f), low ? 0.42f : 0.26f, 0.95f, 0f, 1.2f);
                foreach (var (dx, dy, r) in knot)
                {
                    var b = new Body { X = ex + dx, Y = ey + dy, R = r, Elong = 1, Phase = 1, Yt = 1, Kind = BodyKind.Pearl };
                    c.Glow(b.X, b.Y, r * 2.5f, 0.3f, 1, 0);
                    DrawBody(c, sun, ring, b, 1f, horizon);
                    if (b.Y < horizon) c.StampLit(sun, (int)b.X, (int)b.Y, r > 1.3f ? '@' : '●', 1f, 1f);
                }
                break;
            }
            default:
                dayEgg.X = ex; dayEgg.Y = ey;
                c.Glow(ex, ey, dr * (low ? 7 : 6), low ? 0.45f : 0.25f, 0.95f, 0f, 1.2f);
                DrawBody(c, day, ring, dayEgg, 1f, horizon, striped: low);
                break;
        }
        return (ex, ey, dr, light);
    }

    /// <summary>Clouds; with a hole, they part around that point (the day's light) instead of hiding it.</summary>
    public static void Clouds(Canvas c, Tod tod, float top, float bottom, float cover, (float x, float y, float r)? hole = null)
    {
        byte cloud = c.Mat("cloud", CloudRamp, Edge.None, 1, bg: 1.7f);
        float ox = c.Rng.R(0, 100), oy = c.Rng.R(0, 100);
        c.Paint((float x, float y, ref Px p) =>
        {
            float t = (y - top) / (bottom - top);
            float n = c.N.Fbm(ox + x * 0.045f, oy + y * 0.22f, 5);
            float thr = 1 - cover + 0.15f * MathF.Abs(t - 0.5f) * 2;
            if (hole is { } h)
            {
                float hx = (x - h.x) / (h.r * 2.2f), hy = (y - h.y) / (h.r * 1.4f);
                thr += 0.6f * MathF.Max(0, 1 - MathF.Sqrt(hx * hx + hy * hy));
            }
            if (n < thr) return;
            float k = MathF.Min(1, (n - thr) * 6);
            var (sl, sy, sp) = At(tod, Math.Clamp(y / bottom, 0, 1));
            // Lit from below at dawn and dusk, flat and pale by day, faint at night.
            float lit = tod switch { Tod.Day => 0.78f, Tod.Night => 0.24f, _ => 0.35f + 0.5f * t };
            p.M = cloud;
            p.L = sl + (lit - sl) * k;
            p.Y = tod is Tod.Dawn or Tod.Dusk ? MathF.Min(1, sy + 0.6f * t * k) : sy;
            p.P = tod is Tod.Dawn or Tod.Dusk ? sp * (1 - t * 0.8f) : sp;
        }, 0, top, c.W, bottom);
    }

    /// <summary>A ridgeline: everything below base - amp*noise(x) becomes the material.</summary>
    public static Func<float, float> Ridge(Canvas c, byte mat, float baseY, float amp, float freq, Func<float, float, float> lum, float yT, float pT, float x0 = 0, float x1 = float.MaxValue, float bottom = float.MaxValue)
    {
        float off = c.Rng.R(0, 1000);
        Func<float, float> h = x => baseY - amp * c.N.Ridged(off + x * freq, off * 0.5f, 4);
        c.Paint((float x, float y, ref Px p) =>
        {
            if (y < h(x)) return;
            p.M = mat; p.L = lum(x, y); p.Y = yT; p.P = pT;
        }, x0, baseY - amp - 1, x1, bottom);
        return h;
    }

    public static void Birds(Canvas c, int n, float x0, float x1, float y0, float y1, float l)
    {
        var rng = c.Sub("birds");
        float cx = rng.R(x0, x1), cy = rng.R(y0, y1);
        for (int i = 0; i < n; i++)
            c.Stamp((int)(cx + rng.R(-6, 6)), (int)(cy + rng.R(-2.5f, 2.5f)), rng.Pick('v', 'v', 'ˇ', '^', '‿'), l);
    }

    /// <summary>A scene-wide tint and luminance shift: the hour's light over everything already painted.</summary>
    public static void Grade(Canvas c, Tod tod, float from = 0)
    {
        c.Paint((float x, float y, ref Px p) =>
        {
            switch (tod)
            {
                case Tod.Night: p.L *= 0.55f; p.P = MathF.Max(p.P, 0.55f) ; p.Y *= 0.5f; break;
                case Tod.Dusk: p.L *= 0.8f; p.P = MathF.Max(p.P, 0.3f); break;
                case Tod.Dawn: p.Y = MathF.Max(p.Y, 0.25f); break;
            }
        }, 0, from, c.W, c.H);
    }
}
