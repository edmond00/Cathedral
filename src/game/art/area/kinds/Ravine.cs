#nullable disable
namespace Cathedral.Game.AreaArt;

/// <summary>
/// A ravine, from the stream at its bottom: two steep slopes rising on either hand to rims against a
/// narrow wedge of sky, hung with fern, moss and outcrops of rock, trees standing up them and dark
/// along both rims, the stream coming down between boulders from where the ravine turns out of
/// sight. The valley is cast ray by ray (<see cref="RavineScene"/>), so its slopes, its rims and its
/// stream keep one perspective, and a slope nearer the eye hides what stands on the one beyond.
/// </summary>
public sealed class RavineArt : LandArt
{
    protected override void Compose(Land l) => new RavineScene(l).Draw();
}

sealed class RavineScene
{
    readonly Land l; readonly Canvas c; readonly Noise N; readonly Rng R;
    readonly float K, W, H, f, vx, hz, e, cam, bend, w0, tL, tR, rimL, rimR, o, hazeD;
    readonly bool conifers, broadleaf, litLeft;
    readonly float[] zb;

    public RavineScene(Land l)
    {
        this.l = l; c = l.C; N = l.N; R = l.R;
        K = l.K; W = l.W; H = l.H;
        o = R.R(0, 100);
        f = W * R.R(0.46f, 0.56f);
        hz = H * R.R(0.36f, 0.46f);
        vx = W * R.R(0.4f, 0.6f);
        e = 1.6f;
        cam = R.R(-0.8f, 0.8f);
        w0 = R.R(1.2f, 2.1f);
        tL = R.R(1.3f, 3.2f); tR = R.R(1.3f, 3.2f);
        rimL = R.R(16, 30); rimR = R.R(16, 30);
        bend = (R.Chance(0.5f) ? -1 : 1) * R.R(0.08f, 0.55f);
        hazeD = R.R(55, 90);
        var t = c.Around.Terrain;
        conifers = t is Terrain.Mountain or Terrain.Peak or Terrain.ColdSteppe or Terrain.Snowfield or Terrain.Glacier
            || t is not (Terrain.Forest or Terrain.Jungle or Terrain.Plain) && R.Chance(0.5f);
        broadleaf = !conifers || R.Chance(0.3f);
        litLeft = !HeightsKit.SunLeft(l);   // the sun on the right lights the slope that faces it, on the left
        zb = new float[c.PW * c.PH];
    }

    float Xc(float z) => bend * z * z * 0.004f;                     // the ravine turning away
    float HalfW(float z) => w0 * (0.8f + 0.4f * N.Fbm(o + z * 0.06f, 2.5f, 2));
    float Rim(bool left, float z) => (left ? rimL : rimR) * (0.7f + 0.6f * N.Fbm(o + (left ? 0 : 50) + z * 0.05f, 7.1f, 3));
    (float x, float y) Project(float x, float y, float z) => (vx + (x - cam) * f / z, hz + (e - y) * f / z);
    float WallX(bool left, float y, float z) => left ? Xc(z) - HalfW(z) - y / tL : Xc(z) + HalfW(z) + y / tR;

    /// <summary>What the ray through (a, b) meets first: 0 nothing (the sky), 1 the left slope, 2 the
    /// right, 3 the stream; and where, in the valley's own units.</summary>
    int Cast(float a, float b, out float Z, out float X, out float Y)
    {
        Z = float.MaxValue; X = 0; Y = 0; int kind = 0;
        float q = bend * 0.004f;
        for (int side = 0; side < 2; side++)
        {
            bool left = side == 0;
            float t = left ? tL : tR, w = w0, z = -1;
            // The slope is X = Xc(z) -/+ (w + Y / t) with Xc quadratic in z, so where the ray meets it
            // is a quadratic; solved with the stream's width at the last guess, twice.
            for (int i = 0; i < 2; i++)
            {
                z = left ? Root(t * q, b - a * t, -(e + t * (w + cam)))
                         : Root(t * q, -(b + a * t), e + t * (w - cam));
                if (z <= 0) break;
                w = HalfW(z);
            }
            if (z <= 0.2f) continue;
            float y = e - b * z;
            if (y < -0.05f || y > Rim(left, z)) continue;
            if (z < Z) { Z = z; Y = y; X = cam + a * z; kind = left ? 1 : 2; }
        }
        if (b > 1e-4f)
        {
            float z = e / b, x = cam + a * z;
            if (z < Z && MathF.Abs(x - Xc(z)) <= HalfW(z) + 0.05f) { Z = z; X = x; Y = 0; kind = 3; }
        }
        return kind;
    }

    /// <summary>The smallest positive root of A z^2 + B z + C, or -1.</summary>
    static float Root(float A, float B, float C)
    {
        if (MathF.Abs(A) < 1e-7f) return MathF.Abs(B) < 1e-7f ? -1 : -C / B > 0 ? -C / B : -1;
        float disc = B * B - 4 * A * C;
        if (disc < 0) return -1;
        float sq = MathF.Sqrt(disc);
        float r1 = (-B - sq) / (2 * A), r2 = (-B + sq) / (2 * A);
        float lo = MathF.Min(r1, r2), hi = MathF.Max(r1, r2);
        return lo > 0 ? lo : hi > 0 ? hi : -1;
    }

    public void Draw()
    {
        l.Heavens(hz / H, 0.3f);
        l.Horizon = hz; l.Vx = vx;
        l.NoLandmark();   // shut in by its own slopes
        l.Notes.Add(conifers ? "pines up the slopes" : "trees up the slopes");
        Valley();
        Stream();
        Trees();
        Spans();
        l.Near("♣%&\"", 0.3f, 0.5f, 0.35f, 0.05f, 3, (x, y) => MathF.Abs(x - vx) > W * 0.2f);
        if (l.Tod == Tod.Dawn) l.Mist(0.4f, hz - 2 * K);
    }

    void Valley()
    {
        byte moss = c.Mat("ravine moss", Ramps.Heath, Edge.Contour, 4, bg: 1.2f);
        byte gravel = c.Mat("ravine gravel", Ramps.Gravel, Edge.Contour, 3, bg: 1.2f);
        byte fern = c.Mat("ravine fern", Ramps.Foliage, Edge.Contour, 5, bg: 1.1f);
        byte rock = c.Mat("ravine rock", Ramps.Rock, Edge.Contour, 6, bg: 1f);
        byte water = c.Mat("ravine water", Ramps.Water, Edge.Contour, 3, bg: 1.3f);
        var (fl, fy, fp) = l.Far(0.9f);
        var (sl, sy, sp) = l.Far(0.98f);
        var (ly, lp) = l.Li.Tint(0.5f, 0.04f);
        var (dy, dp) = l.Li.Tint(0.05f, 0.35f);
        float k = 0.3f + 0.7f * l.Li.K;
        int PW = c.PW;
        c.Paint((float x, float y, ref Px p) =>
        {
            int idx = (int)(y * Canvas.S) * PW + (int)(x * Canvas.S);
            float a = (x - vx) / f, b = (y - hz) / f;
            int kind = Cast(a, b, out float Z, out float X, out float Y);
            if (kind == 0)
            {
                zb[idx] = 1e9f;
                if (b > 0) { p.M = moss; p.L = fl * 0.9f + 0.05f; p.Y = fy; p.P = fp; }   // lost in the haze
                return;
            }
            zb[idx] = Z;
            float haze = 1 - MathF.Exp(-Z / hazeD);
            float lum, ty, tp;
            if (kind == 3)
            {
                // The stream: the sky's light on it, broken white where it runs over stones.
                // The stream winds over its bed of stones; between it and the slopes, gravel.
                float across = (X - Xc(Z) - HalfW(Z) * 0.35f * (N.Fbm(o + 5, Z * 0.08f, 2) - 0.5f) * 2) / HalfW(Z);
                if (MathF.Abs(across) > 0.62f)
                {
                    p.M = gravel; ty = sy * 0.4f; tp = sp * 0.5f;
                    lum = 0.5f * (0.6f + 0.6f * N.Fbm(o + X * 2.2f, Z * 1.1f, 2));
                }
                else
                {
                    // Ripples in the water's own plane (perspective crowds them), a white line where it
                    // drops over a step, the sky's light on it.
                    float run = N.Fbm(o + X * 1.4f, Z * 0.7f, 3);
                    float steps = (Z * 0.075f + N.Fbm(o + 9, X * 0.4f + Z * 0.05f, 2) * 0.6f) % 1f;
                    lum = sl * (0.35f + 0.45f * run);
                    p.M = water; ty = sy * 0.7f; tp = MathF.Max(sp, 0.25f);
                    if (steps < 0.045f || run > 0.7f) { lum = MathF.Min(1, sl * 0.95f + 0.15f); tp *= 0.6f; }
                }
            }
            else
            {
                bool left = kind == 1, lit = left == litLeft;
                float rim = Rim(left, Z), up = Math.Clamp(Y / rim, 0, 1);
                float n1 = N.Fbm(o + Z * 0.22f, Y * 0.3f, 3), n2 = N.Fbm(o + 31 + Z * 0.55f, Y * 0.7f, 3);
                float grain = N.Fbm(o + 70 + Z * 1.6f, Y * 2.2f, 2);
                float sun = lit ? 1.3f : 0.75f;
                // The bottom of a ravine is in its own gloom; the light reaches down the lit slope only so far.
                float gloom = 0.68f + 0.32f * MathF.Pow(up, 0.7f);
                if (n1 + (grain - 0.5f) * 0.2f > 0.6f + 0.1f * (1 - up))
                {
                    p.M = rock;
                    float ledge = ((Y * 1.1f + n2 * 1.5f) % 1f) < 0.25f ? 0.55f : 1f;
                    lum = 0.72f * ledge * (0.75f + 0.4f * grain);
                }
                else if (n2 + (grain - 0.5f) * 0.3f > 0.5f)
                {
                    p.M = fern;
                    lum = 0.6f * (0.6f + 0.8f * (n2 - 0.5f)) * (0.7f + 0.5f * grain);
                }
                else
                {
                    p.M = moss;
                    lum = 0.46f * (0.75f + 0.45f * grain);
                }
                lum *= sun * gloom;
                ty = lit ? ly * gloom : dy; tp = lit ? lp : dp;
                if (lit && p.M == fern) ty = MathF.Max(ty, ly * 0.8f);
            }
            lum = lum * k + 0.02f;
            p.L = lum + (fl * 0.85f + 0.05f - lum) * haze * 0.85f;
            p.Y = ty + (fy - ty) * haze;
            p.P = tp + (MathF.Max(fp, l.Li.Dark ? 0.5f : 0.1f) - tp) * haze;
        }, 0, 0, W, H);
    }

    // ── What stands in the valley, each tested against what the cast found nearer ──

    void ZPaint(float z, float x0, float y0, float x1, float y1, PxFn fn)
    {
        int PW = c.PW;
        c.Paint((float x, float y, ref Px p) =>
        {
            int idx = (int)(y * Canvas.S) * PW + (int)(x * Canvas.S);
            if (z > zb[idx] * 1.06f + 0.3f) return;
            float before = p.L; byte m = p.M;
            fn(x, y, ref p);
            if (p.M != m || p.L != before) zb[idx] = MathF.Min(zb[idx], z);
        }, x0, y0, x1, y1);
    }

    float Haze(float z) => 1 - MathF.Exp(-z / hazeD);

    void Stream()
    {
        // Boulders in the stream and at its edges, dark and wet, lit on top.
        byte stone = c.Mat("ravine boulder", Ramps.Rock, Edge.Contour, 8, bg: 1f);
        var (fl, fy, fp) = l.Far(0.9f);
        var (ly, lp) = l.Li.Tint(0.35f, 0.08f);
        int n = R.I(6, 13);
        var list = new List<(float x, float z, float r)>();
        for (int i = 0; i < n; i++)
        {
            float z = MathF.Pow(R.F(), 1.5f) * 60 + 5f;
            float side = R.Pick(-1f, 1f, R.R(-0.6f, 0.6f));
            list.Add((Xc(z) + side * HalfW(z) * R.R(0.6f, 1.05f), z, R.R(0.3f, 0.75f)));
        }
        foreach (var (bx, bz, br) in list.OrderByDescending(b => b.z))
        {
            var (sx, sy) = Project(bx, 0, bz);
            float rx = br * f / bz * 1.1f, ry = br * f / bz * 0.75f;
            if (rx < 0.4f) continue;
            float h = Haze(bz), k = 0.3f + 0.7f * l.Li.K;
            ZPaint(bz, sx - rx - 1, sy - ry * 1.4f - 1, sx + rx + 1, sy + ry * 0.3f + 1, (float x, float y, ref Px p) =>
            {
                float u = (x - sx) / rx, v = (y - (sy - ry * 0.4f)) / ry;
                if (u * u + v * v > 1 || y > sy + ry * 0.25f) return;
                float top = Math.Clamp(-v, 0, 1);
                float lum = (0.18f + 0.55f * top * top) * k * (0.8f + 0.4f * N.Value(x * 2, y * 2));
                p.M = stone; p.L = lum + (fl * 0.8f - lum) * h; p.Y = ly * top; p.P = lp + (fp - lp) * h;
            });
        }
        if (list.Count > 0) l.Notes.Add("a stream among boulders");
    }

    void Trees()
    {
        var trees = new List<(bool left, float z, float y, float h, bool pine)>();
        int n = R.I(40, 70);
        for (int i = 0; i < n; i++)
        {
            bool left = R.Chance(0.5f);
            float z = 3 + MathF.Pow(R.F(), 1.4f) * 140;
            float rim = Rim(left, z);
            float y = R.Chance(0.45f) ? rim : rim * R.R(0.15f, 0.95f);
            bool pine = conifers && (!broadleaf || R.Chance(0.65f));
            trees.Add((left, z, y, R.R(5, 10) * (pine ? 1.1f : 0.9f), pine));
        }
        byte needles = c.Mat("ravine pines", Ramps.Needles, Edge.Contour, 9, bg: 0.9f);
        byte leaves = c.Mat("ravine leaves", Ramps.Foliage, Edge.Contour, 9, bg: 1.1f);
        byte bark = c.Mat("ravine bark", Ramps.Bark, Edge.Contour, 9, bg: 0.8f);
        var (fl, fy, fp) = l.Far(0.9f);
        var (ly, lp) = l.Li.Tint(0.3f, 0.06f);
        var (dy, dp) = l.Li.Tint(0.05f, 0.4f);
        float k = 0.3f + 0.7f * l.Li.K;
        foreach (var t in trees.OrderByDescending(t => t.z))
        {
            float x = WallX(t.left, t.y, t.z);
            var (sx, sy) = Project(x, t.y, t.z);
            float h = t.h * f / t.z;
            if (h < 1.2f || sx < -h || sx > W + h || sy < -1 || sy - h > H) continue;
            float haze = Haze(t.z);
            bool lit = t.left == litLeft;
            float lean = (t.left ? 1 : -1) * h * 0.06f;   // reaching out over the cut for the light
            float o2 = t.z * 7.3f;
            if (t.pine)
            {
                ZPaint(t.z, sx - h * 0.4f - 1, sy - h - 1, sx + h * 0.4f + 1, sy + 1, (float px, float py, ref Px p) =>
                {
                    float q = (sy - py) / h;
                    if (q < 0 || q > 1) return;
                    float cx = sx + lean * q;
                    float half = (q < 0.1f ? 0.05f : (1 - q) * 0.34f * (0.7f + 0.3f * MathF.Abs(MathF.Sin(q * 13 + o2)))) * h;
                    float u = (px - cx) / MathF.Max(0.3f, half);
                    if (MathF.Abs(u) > 1) return;
                    float side = (litLeft ? -u : u) * 0.5f + 0.5f;   // lit on the sun's side
                    float lum = (0.06f + (lit ? 0.2f : 0.1f) * side) * k;
                    p.M = needles; p.L = lum + (fl * 0.85f - lum) * haze; p.Y = (lit ? ly : dy) * side; p.P = (lit ? lp : dp) + (fp - dp) * haze;
                });
            }
            else
            {
                ZPaint(t.z, sx - h * 0.5f - 1, sy - h - 1, sx + h * 0.5f + 1, sy + 1, (float px, float py, ref Px p) =>
                {
                    float q = (sy - py) / h;
                    if (q < 0 || q > 1) return;
                    float cx = sx + lean * q;
                    float lum;
                    if (q < 0.4f)
                    {
                        if (MathF.Abs(px - cx) > MathF.Max(0.35f, h * 0.05f)) return;
                        p.M = bark; lum = 0.12f * k;
                    }
                    else
                    {
                        float u = (px - cx) / (h * 0.42f), v = (q - 0.7f) / 0.3f;
                        float lumpy = 1 + (N.Value(o2 + px * 1.4f / K, py * 1.4f / K) - 0.5f) * 0.6f;
                        if (u * u + v * v > lumpy) return;
                        float side = Math.Clamp((litLeft ? -u : u) * 0.5f + 0.5f + v * -0.3f, 0, 1);
                        p.M = leaves; lum = (0.08f + (lit ? 0.32f : 0.14f) * side) * k * (0.8f + 0.4f * N.Value(px * 2.1f, py * 2.1f));
                    }
                    p.L = lum + (fl * 0.85f - lum) * haze; p.Y = (lit ? ly : dy) + (fy - (lit ? ly : dy)) * haze; p.P = (lit ? lp : dp) + (fp - dp) * haze;
                });
            }
        }
    }

    /// <summary>What crosses the stream or comes down into it: a fallen trunk, a fall from the rim.</summary>
    void Spans()
    {
        var (fl, fy, fp) = l.Far(0.9f);
        float k = 0.3f + 0.7f * l.Li.K;
        if (R.Chance(0.35f))
        {
            l.Notes.Add("a fallen trunk across");
            // Fallen from one slope, its crown on the other bank: one end high, the other in the gravel.
            bool high = R.Chance(0.5f);
            float z = R.R(7, 18), z2 = z + R.R(-3, 3), y1 = R.R(1.5f, 4f), y2 = R.R(-0.1f, 0.4f);
            var (ax, ay) = Project(WallX(high, y1, z) + (high ? 0.4f : -0.4f), y1, z);
            var (bx, by) = Project(WallX(!high, y2, z2) + (high ? 0.6f : -0.6f), y2, z2);
            z = MathF.Min(z, z2);
            float w = 0.55f * f / z, haze = Haze(z);
            byte trunk = c.Mat("fallen trunk", Ramps.Bark, Edge.Contour, 10, bg: 0.8f);
            float dx = bx - ax, dyy = by - ay, len2 = dx * dx + dyy * dyy + 1e-4f;
            ZPaint(z, MathF.Min(ax, bx) - w, MathF.Min(ay, by) - w, MathF.Max(ax, bx) + w, MathF.Max(ay, by) + w, (float x, float yy, ref Px p) =>
            {
                float t = Math.Clamp(((x - ax) * dx + (yy - ay) * dyy) / len2, 0, 1);
                float ex = x - (ax + dx * t), ey = yy - (ay + dyy * t);
                float d = MathF.Sqrt(ex * ex + ey * ey) / (w * 0.5f);
                if (d > 1) return;
                // Round: lit along its top, dark beneath; its bark in strips along its length.
                float across = ey / (w * 0.5f);
                float bark = N.Value(t * 40, across * 3 + 7);
                float lum = (0.08f + 0.4f * MathF.Max(0, 1 - (across + 0.6f) * 0.8f)) * k * (0.7f + 0.5f * bark);
                p.M = trunk; p.L = lum + (fl * 0.8f - lum) * haze; var (ty, tp) = l.Li.Tint(0.3f, 0.1f); p.Y = ty; p.P = tp;
            });
        }
        if (R.Chance(0.35f))
        {
            l.Notes.Add("a fall of water from the rim");
            bool left = R.Chance(0.5f);
            float z = R.R(25, 70), rim = Rim(left, z);
            byte fall = c.Mat("waterfall", Ramps.Water, Edge.Contour, 9, bg: 1.3f);
            float haze = Haze(z), wv = 0.7f * f / z;
            var (tx, ty) = Project(WallX(left, rim, z), rim, z);
            var (bx, by) = Project(WallX(left, 0, z), 0, z);
            var (sl, _, sp) = l.Far(0.98f);
            ZPaint(z - 0.5f, MathF.Min(tx, bx) - wv - 1, ty, MathF.Max(tx, bx) + wv + 1, by + 0.5f, (float x, float y, ref Px p) =>
            {
                float t = (y - ty) / MathF.Max(1, by - ty);
                float cx = tx + (bx - tx) * t;
                float half = wv * (0.6f + 0.8f * t);
                if (MathF.Abs(x - cx) > half) return;
                float streak = N.Value(x * 3 / MathF.Max(0.5f, wv), y * 0.4f);
                float lum = (0.45f + 0.45f * streak) * k;
                p.M = fall; p.L = lum + (fl - lum) * haze * 0.6f; p.Y = 0.1f; p.P = MathF.Max(sp, 0.2f);
            });
        }
    }
}
