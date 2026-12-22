#nullable disable
// The exposure and the pushed film, three stops (film2.push3 over film2.matter), ported. Every mark is drawn from a
// generator seeded by the portrait's seed, so a portrait always carries the same damage.
namespace Cathedral.Game.PortraitArt;

/// <summary>A small seeded generator (xoshiro256**), never the clock. In the game this is a GameRng stream.</summary>
sealed class Rng
{
    ulong s0, s1, s2, s3; double spare; bool hasSpare;
    public Rng(ulong seed)
    {
        ulong x = seed;
        ulong Next() { x += 0x9E3779B97F4A7C15UL; ulong z = x; z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL; z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL; return z ^ (z >> 31); }
        s0 = Next(); s1 = Next(); s2 = Next(); s3 = Next();
    }
    static ulong Rotl(ulong v, int k) => (v << k) | (v >> (64 - k));
    public ulong NextU64()
    {
        ulong r = Rotl(s1 * 5, 7) * 9, t = s1 << 17;
        s2 ^= s0; s3 ^= s1; s1 ^= s2; s0 ^= s3; s2 ^= t; s3 = Rotl(s3, 45);
        return r;
    }
    public double Random() => (NextU64() >> 11) * (1.0 / (1UL << 53));
    public double Uniform(double a, double b) => a + (b - a) * Random();
    public int Integers(int lo, int hi) => lo + (int)(Random() * (hi - lo));
    /// <summary>A copy at the same point of its sequence.</summary>
    public Rng Clone() => (Rng)MemberwiseClone();
    /// <summary>Moves this generator to where another stands.</summary>
    public void Set(Rng o) { s0 = o.s0; s1 = o.s1; s2 = o.s2; s3 = o.s3; spare = o.spare; hasSpare = o.hasSpare; }
    public double Normal()
    {
        if (hasSpare) { hasSpare = false; return spare; }
        double u, v, q;
        do { u = 2 * Random() - 1; v = 2 * Random() - 1; q = u * u + v * v; } while (q >= 1 || q == 0);
        double f = Math.Sqrt(-2 * Math.Log(q) / q);
        spare = v * f; hasSpare = true; return u * f;
    }
}

static class Film
{
    public static float[] Expose(Render r) => Expose(r.L, r.Fig);

    public static float[] Expose(float[] src, byte[] fig, float fixedHi = 0)
    {
        int n = src.Length;
        var vals = new List<float>(n);
        for (int i = 0; i < n; i++) if (fig[i] != 0) vals.Add(MathF.Max(src[i], 0));
        float hi = fixedHi > 0 ? fixedHi : 1;
        if (fixedHi <= 0 && vals.Count > 0)
        {
            var a = vals.ToArray(); Array.Sort(a);
            double pos = 0.99 * (a.Length - 1); int lo = (int)pos; double f = pos - lo;
            hi = (float)(a[lo] + (a[Math.Min(lo + 1, a.Length - 1)] - a[lo]) * f);
        }
        var L = new float[n];
        float div = MathF.Max(hi, 1e-3f);
        for (int i = 0; i < n; i++) L[i] = MathF.Pow(Math.Clamp(MathF.Max(src[i], 0) / div, 0, 1), 0.9f);
        return L;
    }

    /// <summary>A box blur of radius k along each axis, twice, the edges held (analog.box).</summary>
    public static float[] Box(float[] a, int W, int H, int k)
    {
        var cur = (float[])a.Clone(); var tmp = new float[a.Length];
        float inv = 1f / (2 * k + 1);
        for (int pass = 0; pass < 2; pass++)
        {
            // Down the columns, all of them at once a row at a time (the same sums in the same order as one column
            // after another, so the same picture, but read along memory rather than across it).
            var sums = new double[W];
            for (int j = -k; j <= k; j++)
            {
                int o = Math.Clamp(j, 0, H - 1) * W;
                for (int x = 0; x < W; x++) sums[x] += cur[o + x];
            }
            for (int y = 0; y < H; y++)
            {
                int o = y * W, oa = Math.Min(y + k + 1, H - 1) * W, ob = Math.Max(y - k, 0) * W;
                for (int x = 0; x < W; x++)
                {
                    tmp[o + x] = (float)(sums[x] * inv);
                    sums[x] += cur[oa + x] - cur[ob + x];
                }
            }
            for (int y = 0; y < H; y++)
            {
                int o = y * W; double sum = 0;
                for (int j = -k; j <= k; j++) sum += tmp[o + Math.Clamp(j, 0, W - 1)];
                for (int x = 0; x < W; x++)
                {
                    cur[o + x] = (float)(sum * inv);
                    sum += tmp[o + Math.Min(x + k + 1, W - 1)] - tmp[o + Math.Max(x - k, 0)];
                }
            }
        }
        return cur;
    }

    public static double NoiseMs;
    static float[] LowNoise(Rng rng, int H, int W, int scale)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try { return LowNoise0(rng, H, W, scale); } finally { NoiseMs += sw.Elapsed.TotalMilliseconds; }
    }
    static float[] LowNoise0(Rng rng, int H, int W, int scale)
    {
        var a = new float[H * W];
        for (int i = 0; i < a.Length; i++) a[i] = (float)rng.Normal();
        var b = Box(a, W, H, scale);
        double m = 0, s2 = 0;
        foreach (var v in b) m += v;
        m /= b.Length;
        foreach (var v in b) s2 += (v - m) * (v - m);
        float sd = (float)Math.Max(Math.Sqrt(s2 / b.Length), 1e-6);
        for (int i = 0; i < b.Length; i++) b[i] /= sd;
        return b;
    }

    static float[] Smooth1d(Rng rng, int n, int scale)
    {
        var v = new double[n / scale + 3];
        for (int i = 0; i < v.Length; i++) v[i] = rng.Normal();
        var o = new float[n];
        for (int k = 0; k < n; k++)
        {
            double x = (double)k / scale; int i = (int)x; double f = x - i; f = f * f * (3 - 2 * f);
            o[k] = (float)(v[i] * (1 - f) + v[i + 1] * f);
        }
        return o;
    }

    static float Toe(float x, float black, float soft, float gamma)
    {
        static float F(float v, float b, float s) => ((v - b) + MathF.Sqrt((v - b) * (v - b) + s * s)) / 2;
        return MathF.Pow(Math.Clamp(F(MathF.Max(x, 0), black, soft) / F(1, black, soft), 0, 1), gamma);
    }

    /// <summary>
    /// Pushed three stops: the shadows crushed by a toe, then the film's matter with grainless blacks.
    /// <para>With a second generator, the grain, the flicker and the dust come from it and the rest (scratches,
    /// hairs, gate, leak) from the first: a loading animation changes its grain every frame and keeps its damage.</para>
    /// </summary>
    public static void Push3(float[] L, float[] Y, float[] P, int W, int H, Rng rng, Rng grainRng = null, float[] calm = null, Stock stock = null)
    {
        for (int i = 0; i < L.Length; i++) L[i] = Toe(L[i] * 1.05f, 0.24f, 0.03f, 0.75f);
        Matter(L, Y, P, W, H, rng, grain: 0.5f, halo: 0.9f, lift: 0f, leak: 0.14f, vig: 1.1f, scratch: 0.6f, clean: true, grainRng: grainRng, calm: calm, stock: stock);
    }

    public static void Matter(float[] L, float[] Y, float[] P, int W, int H, Rng rng, float grain = 0.27f, float halo = 0.6f,
                              int dustLo = 14, int dustHi = 28, float leak = 0.25f, float vig = 0.95f, float lift = 0.05f,
                              float flicker = 0.22f, int scrLo = 3, int scrHi = 7, float scratch = 1f, bool clean = false, Rng grainRng = null, float[] calm = null,
                              Stock stock = null)
    {
        var gr = grainRng ?? rng;
        // Seven noise fields, most of the film's cost. A loading animation films the same portrait twenty times over:
        // it makes them once (Stock) and turns the grain's each frame; the finished picture makes its own.
        float[] Noise(Rng r, int scale, int key, bool grainField)
            => stock == null ? LowNoise(r, H, W, scale) : stock.Field(key, r, W, H, () => LowNoise(r, H, W, scale), grainField);
        int n = W * H;
        var hl = new float[n];
        for (int i = 0; i < n; i++) hl[i] = Math.Clamp(L[i] - 0.45f, 0, 1);
        hl = Box(hl, W, H, 12);
        var fl = Noise(gr, 36, 0, true);
        for (int i = 0; i < n; i++) L[i] = (L[i] + halo * hl[i]) * (1 + flicker * fl[i]);
        var g1 = Noise(gr, 1, 1, true); var g3 = Noise(gr, 3, 2, true); var g6 = Noise(gr, 6, 3, true);
        for (int i = 0; i < n; i++)
        {
            float g = 0.5f * g1[i] + 0.6f * g3[i] + 0.45f * g6[i];
            float lv = Math.Clamp(L[i] * (1 - L[i]), 0, 0.25f);
            float env = clean ? 4 * lv : MathF.Sqrt(lv) * 2;
            L[i] += (grain * g * env + lift * g) * (calm == null ? 1 : 1 - 0.7f * calm[i]);
        }
        // scratches, a letter wide
        int ns = rng.Integers(scrLo, scrHi);
        for (int s = 0; s < ns; s++)
        {
            float x0 = (float)rng.Uniform(0, W); var wob = Smooth1d(rng, H, 80);
            float w = (float)rng.Uniform(1.2, 3.5);
            float a = (rng.Random() < 0.3 ? -1 : 1) * (float)rng.Uniform(0.4, 0.9) * scratch;
            int ya = rng.Integers(0, H), yb = rng.Integers(0, H);
            int y0 = Math.Min(ya, yb), y1 = Math.Max(ya, yb);
            if (rng.Random() < 0.6) y0 = 0;
            if (rng.Random() < 0.6) y1 = H;
            for (int y = y0; y < y1; y++)
            {
                float xc = x0 + 5 * wob[y];
                int lo = Math.Max(0, (int)(xc - 4 * w)), hi = Math.Min(W - 1, (int)(xc + 4 * w) + 1);   // beyond 4w it is under 1e-7
                for (int x = lo; x <= hi; x++) L[y * W + x] += a * MathF.Exp(-Sdf.Sq((x - xc) / w)) * (calm == null ? 1 : 1 - 0.75f * calm[y * W + x]);
            }
        }
        // dust
        int nd = gr.Integers(dustLo, dustHi);
        for (int k = 0; k < nd; k++)
        {
            float cy = (float)gr.Uniform(0, H), cx = (float)gr.Uniform(0, W), rr = (float)gr.Uniform(1.2, 4.5);
            float st = (float)gr.Uniform(0.5, 1.5);
            float val = gr.Random() < 0.65 ? 0 : 1;
            if (calm != null && calm[Math.Clamp((int)cy, 0, H - 1) * W + Math.Clamp((int)cx, 0, W - 1)] > 0.4f) continue;   // no dust on the face
            int y0 = (int)MathF.Max(cy - 12, 0), y1 = (int)MathF.Min(cy + 13, H), x0 = (int)MathF.Max(cx - 12, 0), x1 = (int)MathF.Min(cx + 13, W);
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    float m = Math.Clamp(rr - MathF.Sqrt(Sdf.Sq(y - cy) + Sdf.Sq((x - cx) * st)), 0, 1);
                    L[y * W + x] = L[y * W + x] * (1 - m) + m * val;
                }
        }
        // a hair or two
        int nh = rng.Integers(1, 3);
        for (int k = 0; k < nh; k++)
        {
            double px = rng.Uniform(0, W), py = rng.Uniform(0, H), a = rng.Uniform(0, 6.28);
            int steps = rng.Integers(200, 420);
            for (int t = 0; t < steps; t++)
            {
                a += rng.Normal() * 0.12; px += Math.Cos(a); py += Math.Sin(a);
                int xi = (int)px, yi = (int)py;
                if (xi >= 1 && xi < W - 1 && yi >= 1 && yi < H - 1)
                { L[(yi - 1) * W + xi - 1] = 0; L[(yi - 1) * W + xi] = 0; L[yi * W + xi - 1] = 0; L[yi * W + xi] = 0; }
            }
        }
        // the vignette, the gate, the light leak
        var n30 = Noise(rng, 30, 4, false); var n10 = Noise(rng, 10, 5, false);
        float cxl = rng.Random() < 0.5 ? -1 : 1, cyl = rng.Random() < 0.5 ? -1 : 1;
        var n40 = Noise(rng, 40, 6, false);
        for (int y = 0; y < H; y++)
        {
            float v = -1 + 2f * y / (H - 1);
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                float u = -1 + 2f * x / (W - 1);
                float vg = MathF.Max((u * u + v * v) / 2 * (1 + 0.3f * n30[i]), 0);
                float l = L[i] * Math.Clamp(1 - vig * MathF.Pow(vg, 1.3f), 0, 1);
                float edge = MathF.Min(MathF.Min(u + 1, 1 - u), MathF.Min(v + 1, 1 - v)) * W / 2;
                l *= Math.Clamp((edge - 6 - 6 * n10[i]) / 4, 0, 1);
                float lk = MathF.Exp(-(Sdf.Sq((u - cxl) / 0.5f) + Sdf.Sq((v - cyl) / 0.6f))) * Math.Clamp(0.8f + 0.5f * n40[i], 0, 1.6f);
                l += leak * lk;
                L[i] = Math.Clamp(l, 0, 1);
                Y[i] = Math.Clamp(Y[i] + 4 * leak * lk, 0, 1);
                P[i] *= 1 - Math.Clamp(lk * 1.5f * (leak > 0 ? 1 : 0), 0, 1);
            }
        }
    }
}

/// <summary>
/// The film's noise fields, made once for all the frames of one loading animation. A field of the damage (drawn from the
/// portrait's own generator, the same every frame) is handed back as it was made, the generator moved on to where making
/// it left it, so what is drawn after it is what it would have been. A field of the grain (drawn from the frame's) is
/// handed back turned or flipped and perhaps negated, one of sixteen ways chosen by the frame's generator: the grain
/// moves every frame, with no seam, at the cost of two draws. One animation at a time: not shared between threads.
/// </summary>
sealed class Stock
{
    readonly Dictionary<int, (float[] field, Rng after)> made = new();

    public float[] Field(int key, Rng r, int W, int H, Func<float[]> make, bool grain)
    {
        if (!made.TryGetValue(key, out var e))
        {
            var f = make();
            made[key] = (f, r.Clone());
            return f;
        }
        if (!grain || W != H) { if (!grain) r.Set(e.after); return e.field; }
        int turn = r.Integers(0, 8);
        float sign = r.Random() < 0.5 ? -1 : 1;
        var src = e.field; var o = new float[src.Length];
        int n = W - 1;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int sx, sy;
                switch (turn)
                {
                    case 0: sx = x; sy = y; break;
                    case 1: sx = n - x; sy = y; break;
                    case 2: sx = x; sy = n - y; break;
                    case 3: sx = n - x; sy = n - y; break;
                    case 4: sx = y; sy = x; break;
                    case 5: sx = n - y; sy = x; break;
                    case 6: sx = y; sy = n - x; break;
                    default: sx = n - y; sy = n - x; break;
                }
                o[y * W + x] = sign * src[sy * W + sx];
            }
        return o;
    }
}
