namespace AreaArt;

public enum Tod { Dawn, Day, Dusk, Night }

public abstract class AreaArtGenerator
{
    public abstract string Name { get; }
    /// <summary>One seed is one place: its shapes come from the seed alone. The hour only relights
    /// it; left out, the PoC derives it from the seed so a list of seeds shows every hour.</summary>
    public abstract Art Generate(uint seed, int w, int h, Tod? hour = null);
    public virtual bool HasHours => true;

    /// <summary>The PoC shows every time of day: the seed's low bits pick it, the rest is random.</summary>
    protected static Tod TodOf(uint seed) => (Tod)(seed % 4);
}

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
            Tod.Day => (0.50f + 0.32f * t, 0.05f + 0.15f * t * t, 0.0f),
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

    /// <summary>Sun or moon. Returns its centre so callers can cast a reflection.</summary>
    public static (float x, float y, float r) Orb(Canvas c, Tod tod, float x, float horizon)
    {
        var rng = c.Sub("orb");
        if (tod == Tod.Night)
        {
            float r = rng.R(3.4f, 4.4f), y = rng.R(horizon * 0.25f, horizon * 0.5f);
            byte moon = c.Mat("moon", new[] { " ", ".", ":", "o", "O", "@", "@" }, Edge.Contour, 1, bg: 1.6f);
            float phase = rng.Chance(0.4f) ? 0 : rng.Pick(-1, 1) * rng.R(0.9f, 1.3f);
            c.Glow(x, y, r * 4.5f, 0.22f, 0f, 0.8f);
            c.Paint((float px, float py, ref Px p) =>
            {
                float dx = px - x, dy = py - y, d = MathF.Sqrt(dx * dx + dy * dy);
                if (d > r) return;
                // Crescent: a second, offset disc eats the shadowed side.
                float sx = px - (x + phase * r), sd = MathF.Sqrt(sx * sx + dy * dy);
                if (phase != 0 && sd < r) return;
                float mare = c.N.Fbm(px * 0.6f, py * 0.6f, 3);
                p.M = moon; p.L = 0.62f + 0.38f * mare; p.Y = 0.05f; p.P = 0.18f;
            }, x - r, y - r, x + r, y + r);
            return (x, y, r);
        }
        else
        {
            float r = tod == Tod.Day ? rng.R(2.2f, 3f) : rng.R(4.5f, 6.5f);
            float y = tod == Tod.Day ? rng.R(horizon * 0.12f, horizon * 0.35f) : horizon - r * rng.R(0.1f, 0.6f);
            byte sun = c.Mat("sun", new[] { " ", "-", "=", "≡", "≡" }, Edge.Contour, 1, bg: 2.4f);
            c.Glow(x, y, r * (tod == Tod.Day ? 6 : 7), tod == Tod.Day ? 0.25f : 0.45f, 0.95f, 0f, 1.2f);
            bool striped = tod != Tod.Day;
            c.Paint((float px, float py, ref Px p) =>
            {
                float dx = px - x, dy = py - y;
                if (dx * dx + dy * dy > r * r || py > horizon) return;
                // The low sun is cut by bars that widen towards its foot: the retro sunset.
                if (striped && dy > -r * 0.2f)
                {
                    float band = (dy + r * 0.2f) / (r * 1.2f);
                    if ((py * 1.6f % 1.6f) / 1.6f < band * 0.75f) return;
                }
                p.M = sun; p.L = 0.92f + 0.08f * (1 - dy / r); p.Y = 1f; p.P = 0f;
            }, x - r, y - r, x + r, y + r);
            return (x, y, r);
        }
    }

    public static void Clouds(Canvas c, Tod tod, float top, float bottom, float cover)
    {
        byte cloud = c.Mat("cloud", CloudRamp, Edge.None, 1, bg: 1.7f);
        float ox = c.Rng.R(0, 100), oy = c.Rng.R(0, 100);
        c.Paint((float x, float y, ref Px p) =>
        {
            float t = (y - top) / (bottom - top);
            float n = c.N.Fbm(ox + x * 0.045f, oy + y * 0.22f, 5);
            float thr = 1 - cover + 0.15f * MathF.Abs(t - 0.5f) * 2;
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
