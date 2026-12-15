#nullable disable
namespace Cathedral.Game.AreaArt;

// The childhood: a memory, which is no place. Nothing in it is a thing seen; it is the colour of
// remembering, bands of light that turn and fold into each other round a bright middle, gold and
// violet and grey. The concrete picture of the body asleep under the tree is the get-up's
// (SleeperArt): the childhood is what goes on behind its eyes.

/// <summary>
/// The childhood's picture: abstract and psychedelic, one of four figures drawn by the seed — a
/// kaleidoscope, a vortex, a marbling, a field of crossing ripples — laid in bands that alternate
/// gold, violet and grey, each band lit along its middle and bounded by a bright contour, round a
/// light at the middle. Every memory's area shares one key, so the whole childhood is one figure,
/// which a world's seed draws.
/// </summary>
public sealed class MemoryArt : AreaArtGenerator
{
    // The band glyphs, one ramp a hue: rings for the gold, facets for the violet, waves for the grey.
    static readonly string[] Rings = { " ", ".", "·", "∙", "°", "o", "ø", "◎" };
    static readonly string[] Facets = { " ", ".", "'", ":", "◊", "♦", "◆" };
    static readonly string[] Waves = { " ", ".", "-", "~", "≈", "≡", "▒" };

    /// <summary>A memory's figure: a field whose value lays the bands, and how lit it is there.</summary>
    delegate (float F, float Lit) Field(float x, float y);

    // A dream is not glitched as a ruin is: fewer torn bands, the tear kept, less dropped.
    protected override Converter.Grit Grit() => new() { GlitchBands = 2, Corrupt = 0.006f, Tear = 0.45f, Dropout = 0.02f, Sharpen = 0.6f };

    protected override string Draw(Canvas c, Tod tod)
    {
        var gold = c.Mat("gold band", Rings, Edge.Contour, 3);
        var violet = c.Mat("violet band", Facets, Edge.Contour, 2);
        var grey = c.Mat("grey band", Waves, Edge.Contour, 1);
        var bands = new[] { gold, violet, grey };

        var r = c.Rng;
        float cx = c.W * r.R(0.42f, 0.58f), cy = c.H * r.R(0.4f, 0.6f);
        float o = r.R(0, 500);
        // The hue each band takes in turn: gold, violet and grey, from a start the seed chooses.
        int shift = r.I(0, 3);
        int motif = r.I(0, 4);
        var (field, count, caption) = motif switch
        {
            0 => Kaleidoscope(c, r, cx, cy, o),
            1 => Vortex(c, r, cx, cy, o),
            2 => Marbling(c, r, o),
            _ => Ripples(c, r, cx, cy, o),
        };

        c.Paint((float x, float y, ref Px p) =>
        {
            var (f, lit) = field(x, y);
            float v = f * count;
            int k = (int)MathF.Floor(v);
            float frac = v - k;
            int hue = ((k + shift) % 3 + 3) % 3;
            // Each band is lit along its middle and dark at its edges, where the contour runs.
            float core = MathF.Sin(MathF.PI * frac);
            p.M = bands[hue];
            p.L = Math.Clamp(lit * (0.22f + 0.78f * core), 0, 1);
            (p.Y, p.P) = hue switch
            {
                0 => (0.9f, 0f),
                1 => (0f, 0.95f),
                _ => (0.08f, 0.12f),
            };
        });

        // The light at the middle of a figure that has one, where remembering is reached for; a
        // marbling has no middle, and a glow there reads as a smudge.
        float glow = c.H * r.R(0.1f, 0.16f);
        if (motif != 2) c.Glow(cx, cy, glow, 0.6f, 0.95f, 0f);
        // Motes drifting in it, drawn from a stream of their own.
        var m = c.Sub("motes");
        for (int i = 0; i < 18; i++)
            c.Stamp(m.I(0, c.W), m.I(0, c.H), m.Pick('·', '∙', '°', '*'), m.R(0.5f, 0.9f), m.Chance(0.5f) ? 0.8f : 0f, m.Chance(0.5f) ? 0.8f : 0f);
        return caption;
    }

    /// <summary>An n-fold kaleidoscope: a warped noise folded into mirrored sectors round the middle.</summary>
    static (Field, float, string) Kaleidoscope(Canvas c, Rng r, float cx, float cy, float o)
    {
        int n = r.Pick(5, 6, 7, 8);
        float sector = MathF.Tau / n, scale = r.R(0.035f, 0.055f), twist = r.R(-0.012f, 0.012f);
        float reach = MathF.Sqrt(c.W * c.W + c.H * c.H) * 0.5f;
        var N = c.N;
        return ((x, y) =>
        {
            float dx = x - cx, dy = y - cy;
            float rad = MathF.Sqrt(dx * dx + dy * dy);
            float a = MathF.Atan2(dy, dx) + rad * twist;
            float t = a - sector * MathF.Floor(a / sector);
            if (t > sector / 2) t = sector - t;
            float u = rad * MathF.Cos(t) * scale, v = rad * MathF.Sin(t) * scale;
            float w = N.Fbm(o + u * 0.7f, v * 0.7f, 3);
            float f = N.Fbm(o + 40 + u + w * 1.6f, v + w * 1.6f, 4) * 1.4f + rad / reach * 0.9f;
            return (f, 1.05f - 0.75f * rad / reach);
        }, r.R(7, 10), $"a kaleidoscope of {n}");
    }

    /// <summary>
    /// A vortex: spiral arms winding into the light at the middle. Three bands to each turn of an
    /// arm, one of each hue: the angle starts again where a turn ends, on the line left of the
    /// middle, and a whole turn must cross a number of bands the three hues divide, or the hue
    /// changes along that line.
    /// </summary>
    static (Field, float, string) Vortex(Canvas c, Rng r, float cx, float cy, float o)
    {
        int arms = r.Pick(2, 3, 4, 5);
        float wind = r.R(1.6f, 2.8f) * (r.Chance(0.5f) ? 1 : -1);
        float reach = MathF.Sqrt(c.W * c.W + c.H * c.H) * 0.5f;
        var N = c.N;
        return ((x, y) =>
        {
            float dx = x - cx, dy = y - cy;
            float rad = MathF.Sqrt(dx * dx + dy * dy) + 0.5f;
            float a = MathF.Atan2(dy, dx);
            float warp = N.Fbm(o + x * 0.03f, y * 0.06f, 3) - 0.5f;
            float f = MathF.Log(rad) * wind / 3f + a * arms / MathF.Tau + warp * 0.55f;
            return (f, 0.35f + 0.75f * MathF.Exp(-rad / (reach * 0.55f)));
        }, 3f, $"a vortex of {arms} arms");
    }

    /// <summary>A marbling: noise warped by noise warped by noise, its levels laid as bands.</summary>
    static (Field, float, string) Marbling(Canvas c, Rng r, float o)
    {
        float scale = r.R(0.009f, 0.014f), pull = r.R(2.6f, 3.6f);
        var N = c.N;
        return ((x, y) =>
        {
            float px = o + x * scale, py = y * scale;
            float qx = N.Fbm(px, py, 3), qy = N.Fbm(px + 5.2f, py + 1.3f, 3);
            float sx = N.Fbm(px + pull * qx + 1.7f, py + pull * qy + 9.2f, 3);
            float sy = N.Fbm(px + pull * qx + 8.3f, py + pull * qy + 2.8f, 3);
            float f = N.Fbm(px + pull * sx, py + pull * sy, 3);
            float lit = 0.3f + 0.8f * MathF.Min(1, MathF.Sqrt(qx * qx + qy * qy) * 0.9f);
            return (f, lit);
        }, r.R(5, 7), "a marbling");
    }

    /// <summary>Ripples from three sources crossing each other: the moiré of a stone thrown thrice.</summary>
    static (Field, float, string) Ripples(Canvas c, Rng r, float cx, float cy, float o)
    {
        var src = new (float X, float Y, float K)[3];
        src[0] = (cx, cy, r.R(0.22f, 0.32f));
        for (int i = 1; i < 3; i++) src[i] = (c.W * r.R(0.1f, 0.9f), c.H * r.R(0.1f, 0.9f), r.R(0.18f, 0.3f));
        float reach = MathF.Sqrt(c.W * c.W + c.H * c.H) * 0.5f;
        var N = c.N;
        return ((x, y) =>
        {
            float warp = (N.Fbm(o + x * 0.04f, y * 0.04f, 3) - 0.5f) * 6;
            float s = 0;
            foreach (var (sx, sy, k) in src)
            {
                float dx = x - sx, dy = y - sy;
                s += MathF.Sin((MathF.Sqrt(dx * dx + dy * dy) + warp) * k);
            }
            float d0 = MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
            return (s / 6 + 0.5f, 1.0f - 0.6f * d0 / reach);
        }, 3f, "ripples crossing");
    }
}
