#nullable disable
// Area art proof of concept: the shared machinery every area generator paints with.
//
// A generator never types characters. It paints a supersampled field (4x4 sub-pixels per cell)
// of luminance, a yellow tint, a purple tint and a material id, exactly as a painter would block
// in a picture. The converter then reads each cell's 16 sub-pixels and decides the glyph:
//   - Texture : the material's glyph ramp, indexed by luminance and Bayer-dithered;
//   - Contour : where two materials meet, a line glyph (_ - ‾ | / \) oriented along the boundary,
//               which is what makes generated art read like a hand-drawn ASCII piece;
//   - Linear  : strokes (stems, cracks, planks) take their glyph from the stroke's principal axis;
//   - Box     : frames, mortar and beams take box-drawing glyphs from their neighbour cells.
// Stamps put a chosen glyph on a cell (a berry, a star, a flame). Grit runs last.
//
// Colours are only ever grey, yellow or purple: each pixel carries a luminance and two tints,
// and the dominant tint wins (never a mix, which would drift to pink).

namespace Cathedral.Game.AreaArt;

public sealed class Rng
{
    ulong _s;
    public Rng(ulong seed) { _s = seed * 0x9E3779B97F4A7C15UL ^ 0xD1B54A32D192ED03UL; }
    public ulong Next()
    {
        ulong z = _s += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }
    public float F() => (Next() >> 40) / 16777216f;
    public float R(float a, float b) => a + (b - a) * F();
    public int I(int a, int bExclusive) => a + (int)(Next() % (ulong)(bExclusive - a));
    public bool Chance(float p) => F() < p;
    public T Pick<T>(params T[] xs) => xs[I(0, xs.Length)];
    public uint U() => (uint)Next();
}

public sealed class Noise
{
    readonly uint _seed;
    public Noise(uint seed) { _seed = seed; }

    public static uint Hash(int x, int y, uint s)
    {
        uint h = (uint)x * 374761393u + (uint)y * 668265263u + s * 2246822519u;
        h = (h ^ (h >> 13)) * 1274126177u;
        return h ^ (h >> 16);
    }
    public float H(int x, int y) => (Hash(x, y, _seed) & 0xFFFFFF) / 16777215f;

    public float Value(float x, float y)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y);
        float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float a = H(xi, yi), b = H(xi + 1, yi), c = H(xi, yi + 1), d = H(xi + 1, yi + 1);
        return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
    }

    /// <summary>Fractal noise normalised to 0..1.</summary>
    public float Fbm(float x, float y, int oct = 4, float gain = 0.5f)
    {
        float sum = 0, amp = 1, norm = 0, f = 1;
        for (int i = 0; i < oct; i++)
        {
            sum += Value(x * f + i * 17.3f, y * f - i * 9.1f) * amp;
            norm += amp; amp *= gain; f *= 2.03f;
        }
        return sum / norm;
    }

    /// <summary>Cellular noise: distance to the nearest and second-nearest seed, and the nearest's id.
    /// Shards of rock, flagstones, cobbles.</summary>
    public (float d1, float d2, uint id) Voronoi(float x, float y)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y);
        float d1 = 9, d2 = 9; uint id = 0;
        for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                uint h = Hash(xi + i, yi + j, _seed ^ 0x51u);
                float px = xi + i + (h & 0xFFFF) / 65535f * 0.9f + 0.05f;
                float py = yi + j + (h >> 16) / 65535f * 0.9f + 0.05f;
                float d = MathF.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
                if (d < d1) { d2 = d1; d1 = d; id = h; } else if (d < d2) d2 = d;
            }
        return (d1, d2, id);
    }

    /// <summary>Ridged noise, 0..1, sharp crests: rock, cracks, veins.</summary>
    public float Ridged(float x, float y, int oct = 4)
    {
        float sum = 0, amp = 1, norm = 0, f = 1;
        for (int i = 0; i < oct; i++)
        {
            float v = 1 - MathF.Abs(Value(x * f + i * 31.7f, y * f + i * 7.7f) * 2 - 1);
            sum += v * v * amp; norm += amp; amp *= 0.5f; f *= 2.1f;
        }
        return sum / norm;
    }
}

public enum Edge { None, Contour, Linear, Box, BoxDouble }

public sealed class Material
{
    public string Name;
    public string[] Ramp;   // dark -> light; each level may hold several equivalent glyphs
    public Edge Edge;
    public int Z;           // which side draws the contour where two materials meet
    public bool SketchLines = true; // Linear: _ - | / \  (false: ─ │ ╱ ╲)
    public float Bg = 1f;           // background strength: a sky glows, a wall stays behind its glyphs
}

public struct Px { public float L, Y, P; public byte M; }

public struct StampCell { public bool On, Lit; public byte Mat; public char Ch; public float L, Y, P; }

public delegate void PxFn(float x, float y, ref Px p);

/// <summary>A cell's glyph, chosen by the picture (<see cref="Canvas.Letter"/>).</summary>
public delegate char LetterFn(int cx, int cy, char ramp, ref float light, ref float ground);

public sealed class Canvas
{
    public const int S = 4;                     // sub-pixels per cell side
    public readonly int W, H, PW, PH;
    public readonly Px[] Px;
    public readonly StampCell[] Stamps;
    /// <summary>Per cell, 0 to 1, how far its glyph is spared the darkness and the ceiling (<see cref="Converter.Grit"/>):
    /// the few small lights a picture must keep however gloomy it is drawn, a portrait's eyes and teeth. Null
    /// spares nothing, which is every area picture.</summary>
    public float[] Keep;
    /// <summary>Per cell, the glyph a picture chooses for itself in place of the one its material's ramp gives: called with
    /// the cell, the ramp's glyph, the light it is drawn at and the light of the cell's ground (either of which it may
    /// change), only where a ramp chose. A portrait
    /// cuts its figure in characters by the light within the cell (the portrait kit's <c>Letters</c>). Null for every area
    /// picture.</summary>
    public LetterFn Letter;
    /// <summary>Per cell, 0 to 1, how far its ground (the painted field under the glyph) is spared the darkness
    /// (<see cref="Converter.Grit"/>): a portrait's figure, cut in characters (<see cref="Letter"/>), keeps a dim ground of
    /// its own tone, where a glyph covering a third of its cell could not carry the light alone. Null spares nothing.</summary>
    public float[] Hold;
    public readonly List<Material> Mats = new();
    public readonly Rng Rng;
    public readonly Noise N;
    public readonly uint Seed;
    /// <summary>What grows over the country the place stands in (<see cref="AreaArt.Cover"/>).</summary>
    public Cover Cover { get; init; }

    /// <summary>
    /// Where the place stands (<see cref="Surround"/>): the country, the location's landmark and how
    /// near, what the area holds. <see cref="Surround.None"/> when the picture is drawn out of any
    /// location (the gallery, the audit, the get-up). Never null.
    /// </summary>
    public Surround Around { get; set; } = Surround.None;

    public Canvas(int w, int h, uint seed)
    {
        W = w; H = h; PW = w * S; PH = h * S; Seed = seed;
        Px = new Px[PW * PH];
        Stamps = new StampCell[W * H];
        Rng = new Rng(seed);
        N = new Noise(seed * 2654435761u + 17);
        Mat("void", new[] { " " }, Edge.None, 0);
    }

    /// <summary>A random stream of its own, from the seed and a tag. Anything drawn only at some
    /// hours (stars, birds, a lit window) takes one, so the layout stream is consumed the same way
    /// whatever the hour, and one seed keeps one shape in every light.</summary>
    public Rng Sub(string tag)
    {
        uint h = 2166136261u;
        foreach (char ch in tag) h = (h ^ ch) * 16777619u;
        return new Rng(((ulong)Seed << 32) ^ h);
    }

    public byte Mat(string name, string[] ramp, Edge edge, int z, bool sketch = true, float bg = 1f)
    {
        Mats.Add(new Material { Name = name, Ramp = ramp, Edge = edge, Z = z, SketchLines = sketch, Bg = bg });
        return (byte)(Mats.Count - 1);
    }

    /// <summary>Run fn over every sub-pixel of the cell-space rectangle; x,y are in cells.</summary>
    public void Paint(PxFn fn, float x0 = 0, float y0 = 0, float x1 = float.MaxValue, float y1 = float.MaxValue)
    {
        int px0 = Math.Max(0, (int)(x0 * S)), py0 = Math.Max(0, (int)(y0 * S));
        int px1 = Math.Min(PW, x1 >= W ? PW : (int)MathF.Ceiling(x1 * S));
        int py1 = Math.Min(PH, y1 >= H ? PH : (int)MathF.Ceiling(y1 * S));
        const float inv = 1f / S;
        for (int py = py0; py < py1; py++)
        {
            float y = (py + 0.5f) * inv;
            int row = py * PW;
            for (int px = px0; px < px1; px++)
                fn((px + 0.5f) * inv, y, ref Px[row + px]);
        }
    }

    /// <summary>A stroke of the given width (cells) along a segment.</summary>
    public void Line(byte mat, float ax, float ay, float bx, float by, float width, float l, float yT = 0, float pT = 0)
    {
        float r = width * 0.5f;
        float dx = bx - ax, dy = by - ay, len2 = dx * dx + dy * dy + 1e-6f;
        Paint((float x, float y, ref Px p) =>
        {
            float t = Math.Clamp(((x - ax) * dx + (y - ay) * dy) / len2, 0, 1);
            float ex = ax + dx * t - x, ey = ay + dy * t - y;
            if (ex * ex + ey * ey <= r * r) { p.M = mat; p.L = l; p.Y = yT; p.P = pT; }
        }, MathF.Min(ax, bx) - r, MathF.Min(ay, by) - r, MathF.Max(ax, bx) + r, MathF.Max(ay, by) + r);
    }

    /// <summary>A quadratic Bezier stroke whose width tapers from w0 to w1.</summary>
    public void Curve(byte mat, float ax, float ay, float cx, float cy, float bx, float by, float w0, float w1, float l, float yT = 0, float pT = 0, int steps = 16)
    {
        float px = ax, py = ay;
        for (int i = 1; i <= steps; i++)
        {
            float t = i / (float)steps, u = 1 - t;
            float x = u * u * ax + 2 * u * t * cx + t * t * bx;
            float y = u * u * ay + 2 * u * t * cy + t * t * by;
            Line(mat, px, py, x, y, w0 + (w1 - w0) * t, l, yT, pT);
            px = x; py = y;
        }
    }

    public void Rect(byte mat, float x0, float y0, float x1, float y1, Func<float, float, float> l, float yT = 0, float pT = 0)
        => Paint((float x, float y, ref Px p) => { p.M = mat; p.L = l(x, y); p.Y = yT; p.P = pT; }, x0, y0, x1, y1);

    public void Ellipse(byte mat, float cx, float cy, float rx, float ry, Func<float, float, float> l, float yT = 0, float pT = 0)
        => Paint((float x, float y, ref Px p) =>
        {
            float u = (x - cx) / rx, v = (y - cy) / ry;
            if (u * u + v * v <= 1) { p.M = mat; p.L = l(x, y); p.Y = yT; p.P = pT; }
        }, cx - rx, cy - ry, cx + rx, cy + ry);

    /// <summary>Light that adds luminance and pulls the tint towards its hue.</summary>
    public void Glow(float cx, float cy, float radius, float strength, float yT, float pT, float aspectY = 1f)
        => Paint((float x, float y, ref Px p) =>
        {
            float dx = (x - cx) / radius, dy = (y - cy) / radius * aspectY;
            float d2 = dx * dx + dy * dy;
            if (d2 >= 1) return;
            float k = (1 - d2); k *= k * strength;
            p.L = MathF.Min(1, p.L + k);
            p.Y += (yT - p.Y) * MathF.Min(1, k * 1.5f);
            p.P += (pT - p.P) * MathF.Min(1, k * 1.5f);
        }, cx - radius, cy - radius / aspectY, cx + radius, cy + radius / aspectY);

    public void Stamp(int cx, int cy, char ch, float l, float yT = 0, float pT = 0)
    {
        if (cx < 0 || cy < 0 || cx >= W || cy >= H) return;
        Stamps[cy * W + cx] = new StampCell { On = true, Ch = ch, L = l, Y = yT, P = pT };
    }

    /// <summary>A glyph that belongs to a material: it takes the light where it stands, and it is
    /// dropped if anything painted later covers that material in its cell.</summary>
    public void StampLit(byte mat, int cx, int cy, char ch, float l, float yT = 0, float pT = 0)
    {
        if (cx < 0 || cy < 0 || cx >= W || cy >= H) return;
        Stamps[cy * W + cx] = new StampCell { On = true, Lit = true, Mat = mat, Ch = ch, L = l, Y = yT, P = pT };
    }

    public void StampText(int cx, int cy, string s, float l, float yT = 0, float pT = 0)
    {
        for (int i = 0; i < s.Length; i++)
            if (s[i] != '\0' && s[i] != '`') Stamp(cx + i, cy, s[i], l, yT, pT);
    }

    /// <summary>
    /// A prop drawn from a hand-made template, stretched to w x h cells by nine-slicing: each row is
    /// (left cap, fill pattern, right cap) with the fill tiled to the width, and the rows from midFrom
    /// to midTo (exclusive) repeat to the height. A backquote is a hole; every other cell paints the
    /// prop's material into the canvas (so contours, glows and the background treat it as a solid)
    /// and carries a lit stamp, which takes the light falling where it stands.
    /// </summary>
    public void Prop(byte mat, float x0, float y0, int w, int h, string[][] rows, int midFrom, int midTo,
        Func<char, int, int, float> shade, float yT, float pT, float baseL = 0.3f)
    {
        int ix = (int)MathF.Round(x0), iy = (int)MathF.Round(y0);
        int top = midFrom, bot = rows.Length - midTo, mid = Math.Max(1, midTo - midFrom);
        for (int j = 0; j < h; j++)
        {
            string[] row = j < top ? rows[j]
                : j >= h - bot ? rows[rows.Length - (h - j)]
                : rows[midFrom + (j - top) % mid];
            string line = Stretch(row, w);
            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];
                if (ch == '`') continue;
                int cx = ix + i, cy = iy + j;
                if (cx < 0 || cy < 0 || cx >= W || cy >= H) continue;
                float l = shade(ch, i, j);
                for (int sy = 0; sy < S; sy++)
                    for (int sx = 0; sx < S; sx++)
                    {
                        ref Px p = ref Px[(cy * S + sy) * PW + cx * S + sx];
                        p.M = mat; p.L = baseL * (0.6f + 0.6f * l); p.Y = yT; p.P = pT;
                    }
                Stamps[cy * W + cx] = new StampCell { On = true, Lit = true, Mat = mat, Ch = ch, L = l, Y = yT, P = pT };
            }
        }
    }

    static string Stretch(string[] row, int w)
    {
        string l = row[0], f = row.Length > 1 ? row[1] : " ", r = row.Length > 2 ? row[2] : "";
        int n = Math.Max(0, w - l.Length - r.Length);
        var sb = new System.Text.StringBuilder(l);
        // The fill is centred, so a pattern of panels sits evenly between the caps.
        int start = f.Length > 1 ? (f.Length - n % f.Length) / 2 % f.Length : 0;
        for (int i = 0; i < n; i++) sb.Append(f.Length == 0 ? ' ' : f[(start + i) % f.Length]);
        sb.Append(r);
        return sb.ToString();
    }

    public ref Px At(float x, float y)
    {
        int px = Math.Clamp((int)(x * S), 0, PW - 1), py = Math.Clamp((int)(y * S), 0, PH - 1);
        return ref Px[py * PW + px];
    }
}

public sealed class Art
{
    public int W, H;
    public char[] G;
    public uint[] Fg, Bg;
    public string Caption;
}

public static class Palette
{
    // Key points of the two tints, taken from Config.Colors (Ochre, GoldYellow, LightYellow;
    // DarkPurple, Purple, BrightPurple, LightPurple) and run down to black.
    static readonly (float t, float r, float g, float b)[] Yel =
    {
        (0f, 0f, 0f, 0f), (0.30f, 0.30f, 0.23f, 0.05f), (0.60f, 0.85f, 0.65f, 0.15f),
        (0.82f, 1.0f, 0.85f, 0.20f), (1f, 1.0f, 1.0f, 0.62f),
    };
    static readonly (float t, float r, float g, float b)[] Pur =
    {
        (0f, 0f, 0f, 0f), (0.28f, 0.16f, 0.02f, 0.25f), (0.52f, 0.36f, 0.03f, 0.52f),
        (0.74f, 0.62f, 0.10f, 0.88f), (0.88f, 0.75f, 0.35f, 1.0f), (1f, 0.90f, 0.75f, 1.0f),
    };

    static (float, float, float) Ramp((float t, float r, float g, float b)[] k, float v)
    {
        if (v <= 0) return (0, 0, 0);
        for (int i = 1; i < k.Length; i++)
            if (v <= k[i].t)
            {
                float f = (v - k[i - 1].t) / (k[i].t - k[i - 1].t);
                return (k[i - 1].r + (k[i].r - k[i - 1].r) * f, k[i - 1].g + (k[i].g - k[i - 1].g) * f, k[i - 1].b + (k[i].b - k[i - 1].b) * f);
            }
        var l = k[^1]; return (l.r, l.g, l.b);
    }

    public static uint Color(float l, float y, float p)
    {
        l = Math.Clamp(l, 0, 1); y = Math.Clamp(y, 0, 1); p = Math.Clamp(p, 0, 1);
        float r = l, g = l, b = l;
        // Dominant tint only, weakened by the other one: never a yellow+purple mix.
        if (y >= p && y > 0.01f)
        {
            float t = y - p * 0.5f; var (tr, tg, tb) = Ramp(Yel, l);
            r += (tr - r) * t; g += (tg - g) * t; b += (tb - b) * t;
        }
        else if (p > 0.01f)
        {
            float t = p - y * 0.5f; var (tr, tg, tb) = Ramp(Pur, l);
            r += (tr - r) * t; g += (tg - g) * t; b += (tb - b) * t;
        }
        return ((uint)(r * 255 + 0.5f) << 16) | ((uint)(g * 255 + 0.5f) << 8) | (uint)(b * 255 + 0.5f);
    }
}

public static class Converter
{
    static readonly float[] Bayer4 = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    public static float Bayer(int x, int y) => (Bayer4[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f;

    public sealed class Grit
    {
        public int GlitchBands = 3;     // bands of rows shifted one cell sideways
        public float Corrupt = 0.012f;  // share of cells replaced by a block glyph
        public float Scan = 0.9f;       // odd rows' luminance factor
        public float Tear = 0.3f;       // chance of one purple tear line
        public float Dropout = 0.04f;   // share of cells whose glyph drops to a dot
        public float BgLevel = 0.3f;
        public float Sharpen = 0.8f;    // unsharp mask on the glyph choice   // how much of the luminance the background carries
        /// <summary>This picture's <see cref="Converter.Darkness"/>, in place of the one every picture shares.</summary>
        public float? Darkness;
        /// <summary>How much light the darkness takes from the corners, times its strength (0.55 for every picture).</summary>
        public float Vignette = 0.55f;
        /// <summary>The brightest a glyph is drawn: every light is scaled under it (1 leaves them as they are).</summary>
        public float Ceiling = 1f;
        /// <summary>How much of the gold and the purple is taken out, 0 to 1: a muted picture leans to grey.</summary>
        public float Muted;
        /// <summary>The share of the picture the auto-levels let burn to white, in place of the 3 to 7% every
        /// picture allows. A picture whose lights are one broad form (a face) sets it low, or the whole form
        /// burns to one flat value and its modelling is lost.</summary>
        public float? Burn;
    }

    /// <summary>How hard the picture is pushed apart, 0 to 1: a deeper black point and an S-curve on the
    /// paint, darker shadows and whiter lights in the glyphs, a stronger edge, and lit edges on
    /// contours, lines and boxes (a table's rim, a beam). 0.5 is the game's look; 0 is the softer
    /// look the pictures were first drawn in.</summary>
    public static float Contrast = 0.5f;

    /// <summary>How dark the picture is drawn, 0 to 1: the mid tones of the glyphs sink while their
    /// lights stay (a lamp, the sun, a lit rim), the painted backgrounds sink further, and the corners
    /// fall into a vignette. 0.5 is the game's look; 0 is the brighter look before it.</summary>
    public static float Darkness = 0.5f;

    public static Art Convert(Canvas c, Grit grit, string caption)
    {
        float kC = Math.Clamp(Contrast, 0, 1);
        int W = c.W, H = c.H, S = Canvas.S, PW = c.PW;
        var art = new Art { W = W, H = H, G = new char[W * H], Fg = new uint[W * H], Bg = new uint[W * H], Caption = caption };
        var fgL = new float[W * H]; var fgY = new float[W * H]; var fgP = new float[W * H];
        var bgL = new float[W * H]; var bgY = new float[W * H]; var bgP = new float[W * H];
        Span<int> count = stackalloc int[256];
        Span<float> lumBy = stackalloc float[256];

        Levels(c, kC, grit.Burn);
        // Cell luminance and its local average: the difference sharpens edges (an unsharp mask),
        // so shapes read at a glance instead of dissolving into even texture.
        var cellL = new float[W * H];
        for (int cy = 0; cy < H; cy++)
            for (int cx = 0; cx < W; cx++)
            {
                float s = 0;
                for (int j = 0; j < S; j++) { int row = (cy * S + j) * PW + cx * S; for (int i = 0; i < S; i++) s += c.Px[row + i].L; }
                cellL[cy * W + cx] = s / (S * S);
            }
        var blurL = new float[W * H];
        for (int cy = 0; cy < H; cy++)
            for (int cx = 0; cx < W; cx++)
            {
                float s = 0; int n = 0;
                for (int j = -2; j <= 2; j++) for (int i = -2; i <= 2; i++)
                {
                    int x = cx + i, y = cy + j;
                    if (x < 0 || y < 0 || x >= W || y >= H) continue;
                    s += cellL[y * W + x]; n++;
                }
                blurL[cy * W + cx] = s / n;
            }

        for (int cy = 0; cy < H; cy++)
            for (int cx = 0; cx < W; cx++)
            {
                count.Clear(); lumBy.Clear();
                float sl = 0, sy = 0, sp = 0;
                for (int j = 0; j < S; j++)
                {
                    int row = (cy * S + j) * PW + cx * S;
                    for (int i = 0; i < S; i++)
                    {
                        ref Px p = ref c.Px[row + i];
                        count[p.M]++; lumBy[p.M] += p.L;
                        sl += p.L; sy += p.Y; sp += p.P;
                    }
                }
                const float inv = 1f / (Canvas.S * Canvas.S);
                float L = sl * inv, Yt = sy * inv, Pt = sp * inv;
                int m1 = 0, m2 = -1;
                for (int m = 0; m < c.Mats.Count; m++)
                {
                    if (count[m] > count[m1]) { m2 = m1; m1 = m; }
                    else if (m != m1 && (m2 < 0 || count[m] > count[m2])) m2 = m;
                }
                if (m2 >= 0 && count[m2] == 0) m2 = -1;
                int idx = cy * W + cx;
                float bayer = Bayer(cx, cy);

                // Background: a posterised, darker copy of the luminance - the painted field.
                float bl = MathF.Pow(L, 1.5f + 0.7f * kC) * grit.BgLevel * c.Mats[m1].Bg;
                bl = MathF.Round(bl * 32) / 32f;
                bgL[idx] = bl; bgY[idx] = Yt; bgP[idx] = Pt;

                char g = ' ';
                float gl = L;
                var mat1 = c.Mats[m1];

                // A box material anywhere in the cell takes the cell.
                int box = -1;
                for (int m = 1; m < c.Mats.Count; m++)
                    if ((c.Mats[m].Edge == Edge.Box || c.Mats[m].Edge == Edge.BoxDouble) && count[m] >= 6 && (box < 0 || count[m] > count[box])) box = m;
                int lin = -1;
                for (int m = 1; m < c.Mats.Count; m++)
                    if (c.Mats[m].Edge == Edge.Linear && count[m] >= 3 && (lin < 0 || c.Mats[m].Z > c.Mats[lin].Z)) lin = m;

                if (box >= 0 && (lin < 0 || c.Mats[box].Z >= c.Mats[lin].Z))
                {
                    g = BoxGlyph(c, cx, cy, (byte)box, c.Mats[box].Edge == Edge.BoxDouble);
                    gl = lumBy[box] / count[box];
                    gl = MathF.Min(1, gl * (1 + 0.4f * kC) + 0.3f * kC);
                }
                else if (lin >= 0)
                {
                    g = LineGlyph(c, cx, cy, (byte)lin);
                    gl = lumBy[lin] / count[lin];
                    gl = MathF.Min(1, gl * (1 + 0.4f * kC) + 0.3f * kC);
                }
                else if (m2 >= 0 && count[m1] <= 13 && count[m2] >= 3 && (c.Mats[m1].Edge == Edge.Contour || c.Mats[m2].Edge == Edge.Contour))
                {
                    // Contour: the front material (higher Z) draws the line.
                    int front = c.Mats[m1].Z >= c.Mats[m2].Z ? m1 : m2;
                    if (c.Mats[front].Edge != Edge.Contour) front = front == m1 ? m2 : m1;
                    g = ContourGlyph(c, cx, cy, (byte)front, count[front]);
                    float lf = lumBy[front] / count[front];
                    int other = front == m1 ? m2 : m1;
                    float lo = lumBy[other] / count[other];
                    gl = MathF.Min(1, MathF.Max(lf, lo) * (1.05f + 0.2f * kC) + 0.06f + 0.22f * kC);
                }
                else
                {
                    var ramp = mat1.Ramp;
                    float lm = Math.Clamp(lumBy[m1] / count[m1] + grit.Sharpen * (1 + 0.8f * kC) * (cellL[idx] - blurL[idx]), 0, 1);
                    float v = MathF.Pow(lm, 0.8f) * (ramp.Length - 1) + (bayer - 0.5f) * 0.6f + (c.N.H(cx * 7 + 3, cy * 5 - 11) - 0.5f) * 0.2f;
                    int k = Math.Clamp((int)MathF.Round(v), 0, ramp.Length - 1);
                    string lvl = ramp[k];
                    g = lvl.Length == 1 ? lvl[0] : lvl[(int)(Noise.Hash(cx, cy, c.Seed) % (uint)lvl.Length)];
                    gl = lm;
                    // A cell a stamp will take keeps the ramp's ground: the letter's is for a letter.
                    var sc = c.Stamps[idx];
                    if (c.Letter != null && !(sc.On && (!sc.Lit || count[sc.Mat] >= S * S / 2)))
                    {
                        float gr = bgL[idx];
                        g = c.Letter(cx, cy, g, ref gl, ref gr);
                        bgL[idx] = MathF.Round(gr * 32) / 32f;
                    }
                }

                // Glyph brightness: lifted so the glyph stands off its background.
                fgL[idx] = MathF.Min(1, (0.2f - 0.12f * kC) + (0.95f + 0.25f * kC) * MathF.Pow(MathF.Max(gl, 0), 0.8f + 0.1f * kC));
                fgY[idx] = Yt; fgP[idx] = Pt;
                art.G[idx] = g;

                var st = c.Stamps[idx];
                if (st.On && st.Lit && count[st.Mat] >= S * S / 2)
                {
                    // A prop's glyph keeps its drawn shade but takes the light where it stands.
                    art.G[idx] = st.Ch;
                    fgL[idx] = MathF.Min(1, 0.12f + st.L * (0.25f + 1.1f * MathF.Pow(L, 0.7f)));
                    // With contrast, a prop's outline (its rails, rims and corners) is lit whiter.
                    if (kC > 0) fgL[idx] = MathF.Min(1, fgL[idx] * (1 + 0.3f * kC) + (IsOutline(st.Ch) ? 0.28f : 0.06f) * kC);
                    fgY[idx] = MathF.Max(Yt, st.Y * 0.6f); fgP[idx] = Pt;
                }
                else if (st.On && !st.Lit)
                {
                    art.G[idx] = st.Ch; fgL[idx] = st.L; fgY[idx] = st.Y; fgP[idx] = st.P;
                    if (kC > 0 && IsOutline(st.Ch)) fgL[idx] = MathF.Min(1, st.L * (1 + 0.5f * kC) + 0.25f * kC);
                }
            }

        ApplyGrit(c, art, grit, fgL, fgY, fgP, bgL, bgY, bgP);
        // A kept cell's glyph as it stood before the darkness, to be given back as far as it is kept.
        float[] lit = c.Keep != null ? (float[])fgL.Clone() : null;
        Darken(W, H, fgL, bgL, grit, c.Hold);
        if (grit.Ceiling < 1 || grit.Muted > 0)
            for (int i = 0; i < W * H; i++)
            {
                fgL[i] *= grit.Ceiling; bgL[i] *= grit.Ceiling;
                float keep = 1 - Math.Clamp(grit.Muted, 0, 1);
                fgY[i] *= keep; fgP[i] *= keep; bgY[i] *= keep; bgP[i] *= keep;
            }
        if (lit != null)
            for (int i = 0; i < W * H; i++)
                if (c.Keep[i] > 0) fgL[i] += (MathF.Min(1, lit[i]) - fgL[i]) * Math.Clamp(c.Keep[i], 0, 1);

        for (int i = 0; i < W * H; i++)
        {
            art.Fg[i] = Palette.Color(fgL[i], fgY[i], fgP[i]);
            art.Bg[i] = Palette.Color(bgL[i], bgY[i], bgP[i]);
        }
        return art;
    }

    /// <summary>The <see cref="Darkness"/> pass, on the finished luminances.</summary>
    static void Darken(int W, int H, float[] fgL, float[] bgL, Grit grit, float[] hold = null)
    {
        float kD = Math.Clamp(grit.Darkness ?? Darkness, 0, 1);
        if (kD <= 0) return;
        float gamma = 1 + 0.9f * kD, ground = 1 - 0.6f * kD;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                // The vignette: nothing at the middle, a share of the light gone at the corners.
                float vx = (x + 0.5f) / W * 2 - 1, vy = (y + 0.5f) / H * 2 - 1;
                float r2 = Math.Clamp((vx * vx + vy * vy) / 2f, 0, 1);
                float vig = 1 - grit.Vignette * kD * MathF.Pow(r2, 1.3f);
                int i = y * W + x;
                fgL[i] = MathF.Pow(Math.Clamp(fgL[i], 0, 1), gamma) * vig;
                bgL[i] = bgL[i] * (hold == null ? ground : ground + (1 - ground) * Math.Clamp(hold[i], 0, 1)) * vig;
            }
    }

    static bool IsOutline(char ch) => ch is >= '\u2500' and <= '\u257F' or '/' or '\\' or '|' or '_' or '-' or '=' or '[' or ']' or '(' or ')';

    static readonly Dictionary<char, char> MirrorMap = Build("/\\()<>┌┐└┘├┤╔╗╚╝╠╣◖◗▏▕╱╲‹›[]{}▌▐◄►▖▗▘▝");
    static Dictionary<char, char> Build(string pairs)
    {
        var d = new Dictionary<char, char>();
        for (int i = 0; i + 1 < pairs.Length; i += 2) { d[pairs[i]] = pairs[i + 1]; d[pairs[i + 1]] = pairs[i]; }
        return d;
    }

    /// <summary>Flip a finished picture left to right, swapping handed glyphs.</summary>
    public static void Mirror(Art a)
    {
        for (int y = 0; y < a.H; y++)
            for (int x = 0; x < a.W / 2; x++)
            {
                int i = y * a.W + x, j = y * a.W + a.W - 1 - x;
                (a.G[i], a.G[j]) = (a.G[j], a.G[i]); (a.Fg[i], a.Fg[j]) = (a.Fg[j], a.Fg[i]); (a.Bg[i], a.Bg[j]) = (a.Bg[j], a.Bg[i]);
            }
        for (int i = 0; i < a.G.Length; i++) if (MirrorMap.TryGetValue(a.G[i], out var m)) a.G[i] = m;
    }

    /// <summary>Auto-levels: stretch the painted luminance to use the full ramp. A dark scene keeps a
    /// lower ceiling, so night stays night.</summary>
    static void Levels(Canvas c, float k = 0, float? burn = null)
    {
        var hist = new int[256];
        foreach (ref readonly var p in c.Px.AsSpan()) hist[Math.Clamp((int)(p.L * 255), 0, 255)]++;
        int total = c.Px.Length, acc = 0, lo = 0, hi = 255;
        for (int i = 0; i < 256; i++) { acc += hist[i]; if (acc >= total * (0.02f + 0.04f * k)) { lo = i; break; } }
        acc = 0;
        for (int i = 255; i >= 0; i--) { acc += hist[i]; if (acc >= total * (burn ?? 0.03f + 0.04f * k)) { hi = i; break; } }
        // The black point is capped: a scene with no shadow in it (a bright meadow) keeps its middle
        // tones instead of having its darkest grass stretched to black.
        float flo = MathF.Min(lo / 255f, 0.08f + 0.08f * k), fhi = MathF.Max(hi / 255f, flo + 0.05f);
        float top = Math.Clamp(fhi * 1.5f, 0.6f, 1f);
        acc = 0; int med = 128;
        for (int i = 0; i < 256; i++) { acc += hist[i]; if (acc >= total / 2) { med = i; break; } }
        float mid = Math.Clamp((med / 255f - flo) / (fhi - flo), 0.18f, 0.7f);
        var px = c.Px;
        for (int i = 0; i < px.Length; i++)
        {
            float v = Math.Clamp((px[i].L - flo) / (fhi - flo), 0, 1.15f);
            if (k > 0 && v < 1)
            {
                // An S-curve pivoting on the picture's own middle tone: what is darker than most of it
                // goes down, what is lighter goes up, so a dark scene is pulled apart, not darkened.
                float g = 1 + 0.9f * k;
                v = v < mid ? mid * MathF.Pow(v / mid, g) : 1 - (1 - mid) * MathF.Pow((1 - v) / (1 - mid), g);
            }
            px[i].L = v * top;
        }
    }

    static int Cov(Canvas c, int cx, int cy, byte m)
    {
        if (cx < 0 || cy < 0 || cx >= c.W || cy >= c.H) return 0;
        int n = 0;
        for (int j = 0; j < Canvas.S; j++)
        {
            int row = (cy * Canvas.S + j) * c.PW + cx * Canvas.S;
            for (int i = 0; i < Canvas.S; i++) if (c.Px[row + i].M == m) n++;
        }
        return n;
    }

    static char BoxGlyph(Canvas c, int cx, int cy, byte m, bool dbl)
    {
        bool u = Cov(c, cx, cy - 1, m) >= 6, d = Cov(c, cx, cy + 1, m) >= 6;
        bool l = Cov(c, cx - 1, cy, m) >= 6, r = Cov(c, cx + 1, cy, m) >= 6;
        int key = (u ? 1 : 0) | (d ? 2 : 0) | (l ? 4 : 0) | (r ? 8 : 0);
        string s = dbl ? "═║╔╗╚╝╠╣╦╩╬" : "─│┌┐└┘├┤┬┴┼";
        // A band two cells thick is one beam, not a row of tees: a cell whose neighbour across the band
        // runs the same way joins the run instead of branching into it (this is what drew "╦╦╦╦" as IIII).
        bool Run(int x, int y) => Cov(c, x, y, m) >= 6 && Cov(c, x - 1, y, m) >= 6 && Cov(c, x + 1, y, m) >= 6;
        bool Col(int x, int y) => Cov(c, x, y, m) >= 6 && Cov(c, x, y - 1, m) >= 6 && Cov(c, x, y + 1, m) >= 6;
        if (l && r && (key == 14 && Run(cx, cy + 1) || key == 13 && Run(cx, cy - 1))) return s[0];
        if (u && d && (key == 11 && Col(cx + 1, cy) || key == 7 && Col(cx - 1, cy))) return s[1];
        if (key == 15)
        {
            bool hr = Run(cx, cy - 1) || Run(cx, cy + 1), vc = Col(cx - 1, cy) || Col(cx + 1, cy);
            if (hr && !vc) return s[0];
            if (vc && !hr) return s[1];
        }
        return key switch
        {
            0 => '■',
            1 or 2 or 3 => s[1],
            4 or 8 or 12 => s[0],
            10 => s[2],  // d r
            6 => s[3],   // d l
            9 => s[4],   // u r
            5 => s[5],   // u l
            11 => s[6],  // u d r
            7 => s[7],   // u d l
            14 => s[8],  // d l r
            13 => s[9],  // u l r
            _ => s[10],
        };
    }

    static char LineGlyph(Canvas c, int cx, int cy, byte m)
    {
        // Principal axis of the stroke's sub-pixels over the 3x3 cell neighbourhood.
        float sx = 0, sy = 0, sxx = 0, syy = 0, sxy = 0; int n = 0;
        float ccx = 0, ccy = 0; int cn = 0;
        int S = Canvas.S;
        for (int py = (cy - 1) * S; py < (cy + 2) * S; py++)
        {
            if (py < 0 || py >= c.PH) continue;
            for (int px = (cx - 1) * S; px < (cx + 2) * S; px++)
            {
                if (px < 0 || px >= c.PW || c.Px[py * c.PW + px].M != m) continue;
                float x = px, y = py;
                sx += x; sy += y; sxx += x * x; syy += y * y; sxy += x * y; n++;
                if (px >= cx * S && px < (cx + 1) * S && py >= cy * S && py < (cy + 1) * S) { ccx += x; ccy += y; cn++; }
            }
        }
        var mat = c.Mats[m];
        if (n < 3) return mat.SketchLines ? '.' : '·';
        float mx = sx / n, my = sy / n;
        float vxx = sxx / n - mx * mx, vyy = syy / n - my * my, vxy = sxy / n - mx * my;
        float ang = 0.5f * MathF.Atan2(2 * vxy, vxx - vyy); // radians, y down
        float deg = ang * 180 / MathF.PI;
        float spread = MathF.Sqrt(MathF.Max(vxx, vyy) + 1e-3f) / (MathF.Sqrt(MathF.Min(vxx, vyy)) + 1e-3f);
        if (spread < 1.15f) return mat.Ramp[0][0];
        float cyRel = cn > 0 ? (ccy / cn - cy * S) / S : 0.5f;
        if (MathF.Abs(deg) < 22.5f)
            return mat.SketchLines ? (cyRel > 0.66f ? '_' : cyRel < 0.3f ? '‾' : '-') : '─';
        if (MathF.Abs(deg) > 67.5f) return mat.SketchLines ? '|' : '│';
        // y grows downward: a positive angle runs down-right, which is '\'.
        return deg > 0 ? (mat.SketchLines ? '\\' : '╲') : (mat.SketchLines ? '/' : '╱');
    }

    static char ContourGlyph(Canvas c, int cx, int cy, byte front, int cover)
    {
        float sx = 0, sy = 0; int n = 0; int S = Canvas.S;
        for (int j = 0; j < S; j++)
            for (int i = 0; i < S; i++)
                if (c.Px[(cy * S + j) * c.PW + cx * S + i].M == front) { sx += i - 1.5f; sy += j - 1.5f; n++; }
        if (n == 0) return ' ';
        float nx = sx / n, ny = sy / n;          // points from the cell centre into the front material
        float cv = cover / 16f;
        float ax = MathF.Abs(nx), ay = MathF.Abs(ny);
        if (ay > ax * 2.2f)
        {
            if (ny > 0) return cv < 0.4f ? '_' : cv < 0.7f ? '-' : '‾';
            return cv < 0.4f ? '‾' : cv < 0.7f ? '-' : '_';
        }
        if (ax > ay * 2.2f)
        {
            if (cv < 0.35f) return nx > 0 ? '▕' : '▏';
            return '|';
        }
        return nx * ny > 0 ? '/' : '\\';
    }

    static void ApplyGrit(Canvas c, Art art, Grit grit, float[] fgL, float[] fgY, float[] fgP, float[] bgL, float[] bgY, float[] bgP)
    {
        var rng = new Rng(c.Seed ^ 0xA5A5u);
        int W = art.W, H = art.H;

        // Glitched bands: a run of rows shifted one cell, as a badly synced scan.
        for (int b = 0; b < grit.GlitchBands; b++)
        {
            int y0 = rng.I(0, H), len = rng.I(1, 3), dir = rng.Chance(0.5f) ? 1 : -1;
            for (int y = y0; y < Math.Min(H, y0 + len); y++)
            {
                Shift(art.G, y, W, dir); Shift(fgL, y, W, dir); Shift(fgY, y, W, dir); Shift(fgP, y, W, dir);
                Shift(bgL, y, W, dir); Shift(bgY, y, W, dir); Shift(bgP, y, W, dir);
            }
        }

        // One purple tear: a row whose background flares and whose glyphs smear.
        if (rng.Chance(grit.Tear))
        {
            int y = rng.I(H / 5, H - 2), x0 = rng.I(0, W - W / 8), x1 = Math.Min(W, x0 + rng.I(W / 10, W / 4));
            for (int x = x0; x < x1; x++)
            {
                int i = y * W + x;
                bgP[i] = MathF.Max(bgP[i], 0.75f); bgY[i] = 0; bgL[i] = MathF.Max(bgL[i], 0.16f);
                if (rng.Chance(0.3f)) art.G[i] = rng.Pick('▬', '─', '═', '¬');
            }
        }

        const string corrupt = "▒▓¦╌¬░";
        for (int i = 0; i < W * H; i++)
        {
            int y = i / W;
            if (rng.Chance(grit.Corrupt)) { art.G[i] = corrupt[rng.I(0, corrupt.Length)]; fgL[i] *= 0.7f; }
            else if (art.G[i] != ' ' && rng.Chance(grit.Dropout)) { art.G[i] = rng.Chance(0.5f) ? '·' : ' '; }
            if ((y & 1) == 1) { fgL[i] *= grit.Scan; bgL[i] *= grit.Scan; }
        }
    }

    static void Shift<T>(T[] a, int row, int w, int dir)
    {
        int o = row * w;
        if (dir > 0) { var last = a[o + w - 1]; Array.Copy(a, o, a, o + 1, w - 1); a[o] = last; }
        else { var first = a[o]; Array.Copy(a, o + 1, a, o, w - 1); a[o + w - 1] = first; }
    }
}
