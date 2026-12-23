#nullable disable
// The cut into characters (glyphs.fit, the light fit), and the cut as the game's picture.
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.PortraitArt;

sealed class Glyphs
{
    public string Chars; public float[][] M; public float[] Mm, Ink;
    public Dictionary<char, float> InkOf;      // the share of a cell a glyph inks, for every glyph the cut or a ramp can set

    /// <summary>The 8x8 masks of the glyphs the cut chooses from (DejaVu Sans Mono), built once from <see cref="GlyphMasks"/>.</summary>
    public static Glyphs Default => _default.Value;
    static readonly Lazy<Glyphs> _default = new(() =>
    {
        var g = new Glyphs { Chars = GlyphMasks.Chars };
        g.M = Floats(GlyphMasks.Masks).Chunk(64).ToArray();
        g.Mm = g.M.Select(m => m.Sum(v => v * v)).ToArray();
        g.Ink = g.M.Select(m => m.Sum()).ToArray();
        g.InkOf = new Dictionary<char, float>();
        for (int k = 0; k < g.Chars.Length; k++) g.InkOf[g.Chars[k]] = g.Ink[k] / 64;
        var extra = Floats(GlyphMasks.ExtraInk);
        for (int k = 0; k < GlyphMasks.ExtraChars.Length; k++) g.InkOf[GlyphMasks.ExtraChars[k]] = extra[k];
        return g;
    });
    static float[] Floats(string b64) { var b = Convert.FromBase64String(b64); var f = new float[b.Length / 4]; Buffer.BlockCopy(b, 0, f, 0, b.Length); return f; }
}

static class Cut
{
    public const int Cells = 80, C = 8;

    /// <summary>Each cell matched against every glyph's bitmap: the glyph, its light and its ground's light.</summary>
    public static (int[] g, float[] fg, float[] bg) Fit(float[] img, int W, Glyphs G, float ground = 0.18f, float inkCost = 0.002f, ParallelOptions po = null)
    {
        int n = Cells * Cells, ng = G.M.Length;
        var g = new int[n]; var fg = new float[n]; var bg = new float[n];
        Parallel.For(0, Cells, po ?? new ParallelOptions(), cy =>
        {
            var R = new float[64];
            for (int cx = 0; cx < Cells; cx++)
            {
                float mean = 0;
                for (int y = 0; y < C; y++) for (int x = 0; x < C; x++) mean += img[(cy * C + y) * W + cx * C + x];
                mean /= 64;
                float b = ground * mean, rr = 0;
                for (int y = 0; y < C; y++) for (int x = 0; x < C; x++) { float v = img[(cy * C + y) * W + cx * C + x] - b; R[y * C + x] = v; rr += v * v; }
                int best = 0; float bestE = float.MaxValue, bestA = 0;
                for (int k = 0; k < ng; k++)
                {
                    var m = G.M[k]; float mr = 0;
                    for (int j = 0; j < 64; j++) mr += R[j] * m[j];
                    float mm = G.Mm[k];
                    float a = mm > 1e-6f ? Math.Clamp(mr / MathF.Max(mm, 1e-6f), 0, 1.5f) : 0;
                    float e = rr - 2 * a * mr + a * a * mm + inkCost * G.Ink[k];
                    if (e < bestE) { bestE = e; best = k; bestA = a; }
                }
                int i = cy * Cells + cx;
                g[i] = best; bg[i] = b;
                fg[i] = G.Mm[best] < 1e-6f ? b : b + bestA;
                fg[i] = Math.Clamp(fg[i], 0, 1); bg[i] = Math.Clamp(bg[i], 0, 1);
            }
        });
        return (g, fg, bg);
    }

    public static float[] CellMean(float[] a, int W)
    {
        int k = W / Cells; var o = new float[Cells * Cells];
        for (int y = 0; y < W; y++) for (int x = 0; x < W; x++) o[(y / k) * Cells + x / k] += a[y * W + x];
        for (int i = 0; i < o.Length; i++) o[i] /= k * k;
        return o;
    }

    // ------------------------------------------------------------ the palette (glyphs.color)
    static readonly float[][] YEL = { new[] { 0f, 0, 0, 0 }, new[] { 0.30f, 0.30f, 0.23f, 0.05f }, new[] { 0.60f, 0.85f, 0.65f, 0.15f }, new[] { 0.82f, 1.0f, 0.85f, 0.20f }, new[] { 1f, 1.0f, 1.0f, 0.62f } };
    static readonly float[][] PUR = { new[] { 0f, 0, 0, 0 }, new[] { 0.28f, 0.16f, 0.02f, 0.25f }, new[] { 0.52f, 0.36f, 0.03f, 0.52f }, new[] { 0.74f, 0.62f, 0.10f, 0.88f }, new[] { 0.88f, 0.75f, 0.35f, 1.0f }, new[] { 1f, 0.90f, 0.75f, 1.0f } };

    static (float, float, float) Ramp(float[][] k, float v)
    {
        if (v <= 0) return (0, 0, 0);
        for (int i = 1; i < k.Length; i++)
            if (v <= k[i][0])
            {
                float f = (v - k[i - 1][0]) / (k[i][0] - k[i - 1][0]);
                return (k[i - 1][1] + (k[i][1] - k[i - 1][1]) * f, k[i - 1][2] + (k[i][2] - k[i - 1][2]) * f, k[i - 1][3] + (k[i][3] - k[i - 1][3]) * f);
            }
        var l = k[^1]; return (l[1], l[2], l[3]);
    }

    static string Color(float l, float y, float p)
    {
        l = Math.Clamp(l, 0, 1); y = Math.Clamp(y, 0, 1); p = Math.Clamp(p, 0, 1);
        float r = l, g = l, b = l;
        if (y >= p && y > 0.01f) { float t = y - p * 0.5f; var (tr, tg, tb) = Ramp(YEL, l); r += (tr - r) * t; g += (tg - g) * t; b += (tb - b) * t; }
        else if (p > 0.01f) { float t = p - y * 0.5f; var (tr, tg, tb) = Ramp(PUR, l); r += (tr - r) * t; g += (tg - g) * t; b += (tb - b) * t; }
        return $"{(int)(r * 255 + 0.5f):X2}{(int)(g * 255 + 0.5f):X2}{(int)(b * 255 + 0.5f):X2}";
    }

    /// <summary>The cut as the game's picture: a glyph where the ink stands above its ground, each colour quantized
    /// to 48 levels and put through the game's palette (gold or purple, never both).</summary>
    public static Art ToArt(string label, char[] ch, float[] fg, float[] bg, float[] Y, float[] P)
    {
        static float Q(float v) => (float)(Math.Round(v * 48.0) / 48.0);
        var art = new Art { W = Cells, H = Cells, G = new char[ch.Length], Fg = new uint[ch.Length], Bg = new uint[ch.Length], Caption = label };
        for (int i = 0; i < ch.Length; i++)
        {
            art.G[i] = fg[i] > bg[i] + 0.01f ? ch[i] : ' ';
            art.Fg[i] = Palette.Color(Q(fg[i]), Q(Y[i]), Q(P[i]));
            art.Bg[i] = Palette.Color(Q(bg[i]), Q(Y[i]), Q(P[i]));
        }
        return art;
    }

    public static Art ToArt(string label, Glyphs G, int[] g, float[] fg, float[] bg, float[] Y, float[] P)
        => ToArt(label, g.Select(k => G.Chars[k]).ToArray(), fg, bg, Y, P);

    /// <summary>Bilinear, pixel centres aligned (as PIL's resize up).</summary>
    public static float[] Resize(float[] a, int n, int m)
    {
        var o = new float[m * m]; float k = (float)n / m;
        for (int y = 0; y < m; y++)
        {
            float sy = Math.Clamp((y + 0.5f) * k - 0.5f, 0, n - 1); int y0 = (int)sy, y1 = Math.Min(y0 + 1, n - 1); float fy = sy - y0;
            for (int x = 0; x < m; x++)
            {
                float sx = Math.Clamp((x + 0.5f) * k - 0.5f, 0, n - 1); int x0 = (int)sx, x1 = Math.Min(x0 + 1, n - 1); float fx = sx - x0;
                o[y * m + x] = (a[y0 * n + x0] * (1 - fx) + a[y0 * n + x1] * fx) * (1 - fy) + (a[y1 * n + x0] * (1 - fx) + a[y1 * n + x1] * fx) * fy;
            }
        }
        return o;
    }
}
