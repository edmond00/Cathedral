#nullable disable
namespace Cathedral.Game.AreaArt;

/// <summary>
/// A ruin, and not always the same one. What stands in the area chooses the picture first
/// (<see cref="Surround.Features"/>): an anvil is the old smithy, a chest the undercroft. Then the
/// country (<see cref="Surround.Terrain"/>: walls drowned in sand, a stair swallowed by roots), a
/// statue (the roofless hall, or a temple's columns), a ruin inside a living place (foundations), the
/// rubble of a ruin of several areas (the fallen gate, then runs of old wall or, in a castle, a torn
/// tower), what the place was (<see cref="Surround.Was"/>: a castle leaves a broken tower, a temple
/// its columns), and failing those the seed. The ruins of one place are dealt different pictures
/// (<see cref="Surround.Deal"/>), and what the place was shapes its windows and its stone throughout.
/// </summary>
public sealed class RuinArt : LandArt
{
    enum Kind { Gate, Hall, Undercroft, Wall, Smithy, Columns, Tower, Buried, Overgrown, Foundations }

    protected override void Compose(Land l)
    {
        var a = l.C.Around;
        var k = Choose(l, a);
        var s = new RuinScene(l);
        switch (k)
        {
            case Kind.Gate: s.Gate(); break;
            case Kind.Hall: s.Hall(a.Has(Feature.Statue)); break;
            case Kind.Undercroft: s.Undercroft(); break;
            case Kind.Wall: s.WallRun(); break;
            case Kind.Smithy: s.Smithy(); break;
            case Kind.Columns: s.Columns(a.Has(Feature.Statue)); break;
            case Kind.Tower: s.Tower(); break;
            case Kind.Buried: s.Buried(); break;
            case Kind.Overgrown: s.Overgrown(); break;
            default: s.Foundations(); break;
        }
    }

    static Kind Choose(Land l, Surround a)
    {
        int roll = l.R.I(0, 1000);   // drawn whatever decides, so the layout stream is the same for every place
        bool templeLike = a.Built is Landmark.Temple or Landmark.Monastery or Landmark.Sanctuary or Landmark.Palace or Landmark.School;
        if (a.Has(Feature.Anvil) || a.Has(Feature.Hearth)) return Kind.Smithy;
        if (a.Has(Feature.Chest)) return Kind.Undercroft;
        if (a.Terrain is Terrain.Desert or Terrain.HotSteppe or Terrain.Canyon) return Kind.Buried;
        if (a.Terrain is Terrain.Jungle) return Kind.Overgrown;
        if (a.Has(Feature.Statue)) return templeLike ? Kind.Columns : Kind.Hall;
        // A ruin inside a living place (the old foundations by a temple, the workers' village under a
        // pyramid) is what is left of something older and lower, whatever lies about in it.
        if (a.Landmark is not (Landmark.Ruin or Landmark.None)) return roll % 3 == 0 ? Kind.Columns : Kind.Foundations;
        bool castleLike = a.Built is Landmark.Castle or Landmark.Fortress or Landmark.StarFort;
        // The rubble of a ruin of several areas: its first is the gate, the rest runs of wall, and in a
        // castle every other one a torn tower standing in its curtain.
        if (a.Has(Feature.Rubble) && a.Siblings > 1)
            return a.Sibling == 0 ? Kind.Gate : castleLike && a.Sibling % 2 == 1 ? Kind.Tower : Kind.Wall;
        if (castleLike) return a.Deal(2, roll) == 0 ? Kind.Tower : Kind.Wall;
        if (templeLike) return a.Deal(2, roll) == 0 ? Kind.Columns : Kind.Hall;
        if (a.Built is Landmark.Pyramid) return Kind.Foundations;
        var all = new[] { Kind.Hall, Kind.Gate, Kind.Columns, Kind.Tower, Kind.Wall, Kind.Foundations, Kind.Undercroft, Kind.Buried, Kind.Overgrown };
        return all[a.Deal(all.Length, roll)];
    }
}

/// <summary>The stonework of a ruin, in true perspective: the eye <see cref="Eye"/> units above the
/// ground (a unit about a third of a metre), things placed by their offset across the view and their
/// distance ahead. Faces of wall broken off course by course and holed with arches; columns, fallen
/// blocks and drums; sand or turf drifted over them; and the compositions built of them.</summary>
sealed class RuinScene
{
    const float Eye = 5f;
    readonly Land l; readonly Canvas c; readonly Noise N; readonly Rng R;
    readonly float K, W, H, F;
    readonly int arch;        // 1 round heads, 2 pointed
    readonly bool sand, cold, ruinItself;
    readonly TreeKind tree;
    readonly float stoneY;

    public RuinScene(Land l)
    {
        this.l = l; c = l.C; N = l.N; R = l.R; K = l.K; W = l.W; H = l.H;
        F = W * 0.62f;
        var a = c.Around;
        arch = a.Built is Landmark.Temple or Landmark.Monastery or Landmark.Sanctuary ? 2
             : a.Built is Landmark.Palace or Landmark.School or Landmark.Castle or Landmark.Fortress or Landmark.StarFort ? 1 : R.Pick(1, 1, 2);
        sand = a.Terrain is Terrain.Desert or Terrain.HotSteppe or Terrain.Canyon;
        cold = a.Terrain is Terrain.Snowfield or Terrain.Glacier or Terrain.SeaIce;
        ruinItself = a.Landmark is Landmark.Ruin or Landmark.None;
        tree = sand ? TreeKind.Palm : a.Terrain is Terrain.Jungle ? TreeKind.Fig
             : a.Terrain is Terrain.Mountain or Terrain.Peak or Terrain.ColdSteppe ? TreeKind.Conifer
             : cold ? TreeKind.Dead : R.Pick(TreeKind.Broadleaf, TreeKind.Fig, TreeKind.Birch, TreeKind.Dead, TreeKind.Broadleaf);
        stoneY = sand ? 0.4f : 0.12f;
    }

    // ── Projection ──

    float Sc(float z) => F / z;
    float SX(float lat, float z) => l.Vx + lat * F / z;
    float SY(float h, float z) => l.Horizon + (Eye - h) * F / z;
    /// <summary>The kit's depth of a distance, for what the kit draws (trees, the near fringe).</summary>
    float D(float z) => Eye * F / z / MathF.Max(1, H - l.Horizon);
    float LatAt(float x, float z) => (x - l.Vx) / Sc(z);
    float K2 => 0.3f + 0.7f * l.Li.K;
    int SunSide => HeightsKit.SunLeft(l) ? -1 : 1;
    byte Layer(string name, string[] ramp, float z, float bg = 1f) => c.Mat($"{name}{c.Mats.Count}", ramp, Edge.Contour, 6 + Math.Clamp((int)(D(z) * 5), 0, 7), bg: bg);

    void TreeAt(TreeKind kind, float lat, float z, float size = 1f)
    {
        float d = D(z);
        if (d <= 0.02f) return;
        float fit = Math.Clamp(Sc(z) / l.Scale(d) * 0.5f, 0.5f, 2.4f);
        l.Tree(kind, SX(lat, z), d, size * fit);
    }

    // ── Pieces ──

    public sealed class Hole
    {
        public float S0, S1, V0, V1; public int Shape; public bool Ring, Dark;
        public bool In(float s, float v, float grow = 0)
        {
            float s0 = S0 - grow, s1 = S1 + grow, v1 = V1 + grow;
            if (s < s0 || s > s1 || v < V0) return false;
            float cs = (s0 + s1) / 2, r = (s1 - s0) / 2;
            return Shape switch
            {
                1 => v <= v1 - r + MathF.Sqrt(MathF.Max(0, r * r - (s - cs) * (s - cs))),
                2 => v <= v1 - r * 1.3f * MathF.Pow(MathF.Abs(s - cs) / MathF.Max(0.01f, r), 1.4f),
                _ => v <= v1,
            };
        }
    }

    public sealed class Face
    {
        public float La, Za, Lb, Zb, Ha, Hb, Peak, Len, Broken = 0.5f, Light = 0.85f, Ivy, Seed;
        public Func<float, float, float> Top;        // (s, full height) -> the height standing there
        public readonly List<Hole> Holes = new();
        public Func<float, float, (bool on, float lum)> Slab;   // a stone set in it, drawn over the coursing
        public void Arch(float s0, float s1, float v0, float v1, int shape, bool ring = true, bool dark = false)
            => Holes.Add(new Hole { S0 = s0, S1 = s1, V0 = v0, V1 = v1, Shape = shape, Ring = ring, Dark = dark });
    }

    /// <summary>A face of wall from (lateral <paramref name="la"/>, distance <paramref name="za"/>) to
    /// (<paramref name="lb"/>, <paramref name="zb"/>), <paramref name="ha"/> to <paramref name="hb"/> high.</summary>
    Face Wall(float la, float za, float lb, float zb, float ha, float hb, float broken = 0.5f)
        => new Face { La = la, Za = za, Lb = lb, Zb = zb, Ha = ha, Hb = hb, Len = MathF.Sqrt((lb - la) * (lb - la) + (zb - za) * (zb - za)), Broken = broken, Seed = R.R(0, 100) };

    /// <summary>The ashlar at (s along the face, v up), in units; <paramref name="sc"/> cells to a unit here.</summary>
    float Masonry(float s, float v, float sc, float seed)
    {
        const float ch = 1.05f, cw = 2.3f;
        float row = v / ch; int ri = (int)MathF.Floor(row); float fr = row - ri;
        float uu = s / cw + ((ri & 1) == 1 ? 0.5f : 0f); int ci = (int)MathF.Floor(uu); float fu = uu - ci;
        float lum = 0.7f * (0.8f + 0.34f * N.H(ci + (int)seed, ri + 917)) * (0.85f + 0.3f * N.Fbm(seed + s * 1.3f, v * 1.6f, 2));
        float jr = 0.28f / (ch * sc);
        if (jr < 0.34f && (fr < jr || fu < jr * ch / cw)) lum *= 0.5f;
        if (N.Fbm(seed + 11 + s * 0.6f, v * 0.7f, 3) > 0.66f) lum *= 1.2f;       // lichen
        if (v < 1.2f) lum *= 0.62f + 0.38f * MathF.Max(0, v) / 1.2f;               // damp at the foot
        return lum;
    }

    /// <summary>The height standing at s: the full height, broken off a block at a time.</summary>
    float Broken(Face f, float s, float full)
    {
        const float blk = 2.3f, ch = 1.05f;
        int bi = (int)MathF.Floor(s / blk);
        float n = N.Fbm(f.Seed + s * 0.055f, 2.2f, 3);
        float top = full * (1 - f.Broken * Math.Clamp((n - 0.3f) * 2f, 0, 1));
        top += (N.H(bi + (int)f.Seed, 41) - 0.5f) * 2.2f * ch;          // a block more or less, block by block
        return Math.Clamp(MathF.Floor(top / ch) * ch, ch, full);
    }

    public void PaintFace(Face f)
    {
        float xa = SX(f.La, f.Za), xb = SX(f.Lb, f.Zb), sa = Sc(f.Za), sb = Sc(f.Zb);
        float ya = SY(0, f.Za), yb = SY(0, f.Zb);
        if (MathF.Abs(xb - xa) < 0.5f) return;
        byte stone = Layer("ruin", Ramps.Rock, MathF.Min(f.Za, f.Zb));
        byte ivy = Layer("ruin ivy", Ramps.Foliage, MathF.Min(f.Za, f.Zb), 1.1f);
        var (ty, tp) = l.Li.Tint(stoneY, 0.05f);
        var (iy, ip) = l.Li.Tint(0.3f, 0.06f);
        float ry = l.Li.Dark ? 0f : l.Li.Low ? 0.6f : MathF.Max(0.3f, stoneY), rp = l.Li.Dark ? 0.75f : l.Li.Low ? 0.25f : 0.05f;
        float k = K2, peak = MathF.Max(f.Peak, MathF.Max(f.Ha, f.Hb));
        float top = MathF.Min(ya - peak * sa, yb - peak * sb) - 2;
        c.Paint((float x, float y, ref Px p) =>
        {
            float t = (x - xa) / (xb - xa);
            if (t < 0 || t > 1) return;
            float sc = (1 - t) * sa + t * sb;              // 1/z is linear across the screen
            float w = t * sb / sc;                          // and so the place along the wall is this
            float s = w * f.Len;
            float baseY = ya + (yb - ya) * t;
            float v = (baseY - y) / sc;
            if (v < -0.15f) return;
            float full = f.Ha + (f.Hb - f.Ha) * w;
            float h = f.Top != null ? f.Top(s, full) : Broken(f, s, full);
            if (v > h) return;
            bool ringed = false;
            foreach (var hole in f.Holes)
            {
                if (hole.In(s, v))
                {
                    if (!hole.Dark) return;
                    p.M = stone; p.L = 0.015f; p.Y = 0.02f; p.P = l.Li.Dark ? 0.4f : 0.1f;
                    return;
                }
                if (hole.Ring && hole.In(s, v, 0.9f)) ringed = true;
            }
            float lum;
            if (f.Slab != null && f.Slab(s, v) is (true, float sl)) { lum = sl; p.M = stone; }
            else if (f.Ivy > 0 && N.Fbm(f.Seed + 3 + s * 0.32f, v * 0.42f, 3) > 1.02f - f.Ivy * (1 - 0.5f * v / MathF.Max(1, full)))
            {
                float nn = N.Fbm(f.Seed + 9 + s * 1.4f, v * 1.6f, 2);
                p.M = ivy; p.L = (0.16f + 0.3f * nn) * k + 0.02f; p.Y = iy * nn; p.P = ip;
                return;
            }
            else
            {
                p.M = stone;
                lum = Masonry(s, v, sc, f.Seed);
                if (ringed) lum = 0.66f * (0.82f + 0.3f * N.H((int)(s * 1.7f), (int)(v * 1.7f) + 7));   // voussoirs
            }
            lum *= f.Light;
            bool edge = v > h - 0.6f / MathF.Min(1, sc) && v > h - 0.6f;
            p.L = edge ? MathF.Max(lum * k, (l.Li.Dark ? 0.3f : 0.62f) * k + 0.05f) : lum * k + 0.02f;
            p.Y = edge ? ry : ty; p.P = edge ? rp : tp;
        }, MathF.Min(xa, xb) - 1, top, MathF.Max(xa, xb) + 1, MathF.Max(ya, yb) + 1);
        // Grass and weeds in the broken top, where it is near enough to see them.
        var tufts = c.Sub("tufts" + (int)f.Seed);
        for (int i = 0; i < 18; i++)
        {
            float t = tufts.F(), sc = (1 - t) * sa + t * sb, w = t * sb / sc, s = w * f.Len;
            float full = f.Ha + (f.Hb - f.Ha) * w, h = f.Top != null ? f.Top(s, full) : Broken(f, s, full);
            float x = xa + (xb - xa) * t, y = ya + (yb - ya) * t - h * sc;
            if (h > 1.2f && sc > 1.6f) c.Stamp((int)x, (int)(y - 0.6f), tufts.Pick('"', 'ψ', ',', '\''), 0.45f * k, 0.3f, 0.05f);
        }
    }

    /// <summary>A column at (lat, z): a fluted shaft of drums on its base, whole under its capital, or broken off.</summary>
    public void Column(float lat, float z, float height, float r, float standing, bool capital)
    {
        float sc = Sc(z), x = SX(lat, z), b = SY(0, z), rr = r * sc;
        byte m = Layer("column", Ramps.Stone, z);
        var (ty, tp) = l.Li.Tint(stoneY + 0.05f, 0.05f);
        float sun = SunSide, k = K2, seed = lat * 3.7f + z;
        bool broken = standing < 0.97f;
        float top0 = height * standing;
        c.Paint((float px, float py, ref Px p) =>
        {
            float u = (px - x) / rr, v = (b - py) / sc;
            if (v < 0) return;
            float lum;
            if (v < 0.9f) { if (MathF.Abs(u) > 1.4f) return; lum = v < 0.45f ? 0.42f : 0.58f; }       // the base, two tori
            else if (capital && !broken && v > height - 1.2f)
            {
                if (v > height) return;
                float q = (v - (height - 1.2f)) / 1.2f;
                if (MathF.Abs(u) > (q > 0.6f ? 1.55f : 1.05f + 0.6f * q)) return;
                lum = q > 0.6f ? 0.7f : 0.46f + 0.2f * u * sun;
            }
            else
            {
                float top = top0;
                if (broken) top -= (N.Fbm(seed + u * 1.3f, 3, 2) - 0.3f) * r * 1.4f + u * sun * r * 0.5f;
                if (v > top || MathF.Abs(u) > 1) return;
                lum = 0.6f + 0.3f * u * sun + 0.1f * MathF.Sqrt(MathF.Max(0, 1 - u * u));
                if (rr > 2.5f && ((MathF.Asin(Math.Clamp(u, -1, 1)) * 6 / MathF.PI + 12) % 1f) < 0.2f) lum *= 0.72f;   // flutes
                if (v % 2.6f < 0.14f) lum *= 0.75f;                                                                     // drum joints
                if (v > top - 0.45f) lum = MathF.Max(lum, 0.78f);
            }
            lum *= 0.88f + 0.25f * N.Fbm(seed + px * 0.7f, py * 0.7f, 2);
            p.M = m; p.L = lum * k * 0.9f + 0.03f; p.Y = ty; p.P = tp;
        }, x - rr * 1.6f - 1, b - (height + 1) * sc - 1, x + rr * 1.6f + 1, b + 1);
    }

    /// <summary>A dressed block fallen on the ground at (lat, z), its top lit, its face in shade.</summary>
    public void Block(float lat, float z, float w, float h, float tilt = 0)
    {
        float sc = Sc(z), x = SX(lat, z), b = SY(0, z), ww = w * sc, hh = h * sc;
        float top = MathF.Max(0.6f, hh * 0.45f * Math.Clamp((Eye - h) / Eye, 0.1f, 1f));
        byte m = Layer("block", Ramps.Stone, z);
        var (ty, tp) = l.Li.Tint(stoneY + 0.05f, 0.05f);
        float k = K2, seed = lat + z * 1.7f;
        c.Paint((float px, float py, ref Px p) =>
        {
            float u = (px - x) / ww;
            if (MathF.Abs(u) > 1) return;
            float yb = b + u * tilt * hh, yt = yb - hh;
            if (py > yb || py < yt - top * (1 - 0.25f * MathF.Abs(u))) return;
            bool topFace = py < yt;
            float lum = topFace ? 0.74f : 0.36f + 0.12f * N.Value(seed + px * 0.8f, py);
            if (!topFace && MathF.Abs(u) > 0.9f) lum *= 0.7f;
            p.M = m; p.L = lum * k + 0.03f; p.Y = ty; p.P = tp;
        }, x - ww - 1, b - hh - top - MathF.Abs(tilt) * hh - 1, x + ww + 1, b + MathF.Abs(tilt) * hh + 1);
    }

    /// <summary>A column drum lying in the grass at (lat, z), its round end turned to us.</summary>
    public void Drum(float lat, float z, float r, float len, float dir)
    {
        float sc = Sc(z), x = SX(lat, z), b = SY(0, z), rr = r * sc, ll = len * sc;
        byte m = Layer("drum", Ramps.Stone, z);
        var (ty, tp) = l.Li.Tint(stoneY + 0.05f, 0.05f);
        float k = K2;
        float ex = x + dir * ll * 0.5f, cy = b - rr;
        c.Paint((float px, float py, ref Px p) =>
        {
            float vy = (py - cy) / rr;
            if (MathF.Abs(vy) > 1) return;
            float a = (px - ex) / (rr * 0.5f), e = a * a + vy * vy;
            bool end = e <= 1;
            bool body = (px - (x - dir * ll * 0.5f)) * dir >= 0 && (px - ex) * dir <= 0;
            if (!end && !body) return;
            float lum = end ? 0.48f + 0.22f * (1 - e) : 0.64f - 0.42f * MathF.Max(0, vy) + 0.08f * MathF.Max(0, -vy);
            if (body && !end && rr > 2 && MathF.Abs((vy * 4) % 1f) < 0.18f) lum *= 0.8f;   // flutes along it
            p.M = m; p.L = lum * k * 0.9f + 0.03f; p.Y = ty; p.P = tp;
        }, MathF.Min(x - ll * 0.5f, ex - rr) - 1, cy - rr - 1, MathF.Max(x + ll * 0.5f, ex + rr) + 1, b + 1);
    }

    /// <summary>A carved figure toppled face down in the grass at (lat, z): the long body, the head, an arm thrown out.</summary>
    public void Fallen(float lat, float z, float dir)
    {
        float sc = Sc(z), x = SX(lat, z), b = SY(0, z);
        byte m = Layer("toppled figure", Ramps.Stone, z, 1.1f);
        var (ty, tp) = l.Li.Tint(stoneY + 0.08f, 0.06f);
        float k = K2, len = 6.5f * sc, th = 0.9f * sc;
        c.Ellipse(m, x - dir * len * 0.55f, b - th * 0.6f, th * 1.1f, th * 0.6f, (px, py) => 0.38f * k + 0.03f, ty, tp);   // the plinth's broken foot
        c.Ellipse(m, x, b - th, len * 0.5f, th, (px, py) => (0.32f + 0.4f * Math.Clamp((b - th - py) / th + 0.5f, 0, 1)) * k + 0.03f, ty, tp);
        c.Ellipse(m, x + dir * len * 0.58f, b - th * 1.05f, th * 1.05f, th * 1.0f, (px, py) => (0.4f + 0.32f * Math.Clamp((b - th - py) / th, 0, 1)) * k + 0.03f, ty, tp);
        c.Line(m, x + dir * len * 0.18f, b - th * 1.3f, x + dir * len * 0.42f, b - th * 2.3f, th * 0.55f, 0.55f * k + 0.03f, ty, tp);
        l.Notes.Add("a toppled figure");
    }

    /// <summary>Turf or sand drifted into a hump at (lat, z), over whatever stands there.</summary>
    void Drift(float lat, float z, float hw, float h, bool sandy)
    {
        float sc = Sc(z), x = SX(lat, z), b = SY(0, z), w = hw * sc, hh = h * sc;
        byte m = Layer(sandy ? "drift" : "turf", sandy ? Ramps.Sand : Ramps.Grass, z, sandy ? 1.4f : 1.1f);
        var (ty, tp) = l.Li.Tint(sandy ? 0.55f : 0.3f, 0.05f);
        float k = K2, sun = SunSide, o = R.R(0, 100);
        c.Paint((float px, float py, ref Px p) =>
        {
            float u = (px - x) / w;
            if (MathF.Abs(u) > 1) return;
            float prof = MathF.Pow(1 - u * u, 0.9f) * (0.85f + 0.3f * N.Fbm(o + u * 3, 1, 2));
            float top = b - hh * prof;
            if (py < top || py > b + hh * 0.2f * (1 - MathF.Abs(u))) return;
            float slope = -u * sun;                     // the side towards the sun is lit
            float lum = 0.5f + 0.35f * slope + (py - top < 0.7f ? 0.15f : 0);
            lum *= 0.8f + 0.35f * N.Fbm(o + px * (sandy ? 0.15f : 0.8f), py * (sandy ? 0.6f : 1.1f), 2);
            p.M = m; p.L = lum * k * (sandy ? 1f : 0.8f) + 0.03f; p.Y = ty; p.P = tp;
        }, x - w - 1, b - hh * 1.2f - 1, x + w + 1, b + hh * 0.2f + 1);
    }

    /// <summary>Fallen blocks across the ground from <paramref name="z0"/> to <paramref name="z1"/>, between two screen columns.</summary>
    void Rubble(int n, float z0, float z1, float x0 = -1, float x1 = -1)
    {
        if (x0 < 0) x0 = 0;
        if (x1 < 0) x1 = W;
        var list = new List<(float lat, float z, float w, float h, float t)>();
        for (int i = 0; i < n; i++)
        {
            float z = R.R(z0, z1);
            list.Add((LatAt(R.R(x0, x1), z), z, R.R(0.8f, 1.8f), R.R(0.6f, 1.1f), R.R(-0.25f, 0.25f)));
        }
        foreach (var bl in list.OrderByDescending(b => b.z)) Block(bl.lat, bl.z, bl.w, bl.h, bl.t);
    }

    void Sky(float frac, float clouds = 0.35f)
    {
        if (ruinItself) l.NoLandmark();        // the ruin is the place's landmark, close to; anything else stands behind it
        l.Heavens(frac, clouds);
        if (sand) l.Relief(ReliefKind.Dunes, 3, 0.1f);
        else if (cold) l.Relief(ReliefKind.Hills, 3, 0.1f, snow: true);
        else l.Relief(R.Chance(0.6f) ? ReliefKind.Hills : ReliefKind.Treeline, 3, 0.05f);
        l.BeforeNear();
    }

    void Floor(float bright = 1f)
    {
        if (sand) PlainsBKit.Field(l, Ramps.Sand, Ramps.Soil, 0.7f, 0.03f, Lay.Ridges, freq: 0.5f, fill: 0.5f, wobble: 0.3f, yDark: 0.4f, pDark: 0.08f, bright: 1.15f * bright);
        else if (cold) PlainsBKit.Field(l, Ramps.Snow, Ramps.Gravel, 0.3f, 0.12f, Lay.Cells, freq: 0.75f, fill: 0.72f, wind: 0.7f, yDark: 0.05f, pDark: 0.25f, bright: 1.5f * bright, darkL: 0.8f);
        else l.Ground(R.Chance(0.5f) ? GroundKind.Grass : GroundKind.Meadow, null, null, 0.8f * bright, streaks: true);
    }

    void Weeds() => l.Near(sand ? "~.,'" : cold ? ".'*" : "ψ'%\"", 0.25f, 0.7f, 0.3f);

    // ── The compositions ──

    /// <summary>The fallen gate: a gateway in a wall broken low, one side of its arch still springing,
    /// the other gone; the way running through it; its stones lying where they came down.</summary>
    public void Gate()
    {
        Sky(R.R(0.44f, 0.52f));
        l.Vx = W * R.R(0.42f, 0.58f);
        Floor();
        l.Track(l.Vx + R.R(-3, 3) * K, l.Vx + R.R(-8, 8) * K, 1.5f, 24, sand ? GroundKind.Sand : GroundKind.Dust, 2);
        float z0 = R.R(28, 36);
        float la = LatAt(-6, z0), lb = LatAt(W + 6, z0);
        float aw = R.R(3.5f, 4.8f), spring = R.R(6f, 8f), fullH = spring + aw + R.R(3f, 5f);
        var f = Wall(la, z0, lb, z0, fullH, fullH, 0.5f);
        f.Light = 0.92f; f.Ivy = R.Chance(0.5f) ? 0.35f : 0;
        float mid = -la;
        int broken = R.Chance(0.5f) ? -1 : 1;
        f.Arch(mid - aw, mid + aw, -1f, spring + aw, arch);
        float pier = R.R(2.6f, 3.4f), away = fullH * R.R(0.35f, 0.6f), stub = spring * R.R(0.35f, 0.75f);
        f.Top = (s, full) =>
        {
            float d = MathF.Abs(s - mid), ds = (s - mid) * broken;
            if (d < aw + pier)
                // The pier that stands carries its half of the arch to the crown; the other is broken off low.
                return ds <= 0.3f ? MathF.Floor(full / 1.05f) * 1.05f - (d > aw + pier - 1 ? 1.05f : 0) : MathF.Floor(stub / 1.05f) * 1.05f;
            float fall = Math.Clamp((d - aw - pier) / 7f, 0, 1);       // the wall falls away from the gate
            float h = full + (away - full) * fall;
            return ds > 0 ? MathF.Min(Broken(f, s, h), stub + (d - aw - pier) * 0.5f + 1.05f) : Broken(f, s, h);
        };
        PaintFace(f);
        if (R.Chance(0.5f)) TreeAt(tree, LatAt(R.Chance(0.5f) ? W * R.R(0.05f, 0.25f) : W * R.R(0.75f, 0.95f), z0 - 6), z0 - 6);
        // The lintel and the arch's stones fallen across the way, in front of the gate.
        Block(broken * R.R(1, 3), z0 - R.R(5, 9), aw * 0.9f, 1.2f, R.R(-0.15f, 0.15f));
        Rubble(R.I(4, 8), 10, z0 - 2);
        Weeds();
        l.Notes.Add("a fallen gateway, the way through it");
    }

    /// <summary>Inside the roofless hall: its two side walls running to the gable end, their windows
    /// empty on the sky, grass for a floor, a tree grown up in the nave.</summary>
    public void Hall(bool statue)
    {
        Sky(R.R(0.48f, 0.54f));
        l.Vx = W * R.R(0.44f, 0.56f);
        Floor(0.85f);
        float zf = R.R(70, 100), wide = R.R(9, 12), hgt = R.R(17, 23);
        float bay = R.R(7, 9.5f), wh = R.R(1.1f, 1.5f);
        // The gable end, far, with its great window.
        var g = Wall(-wide, zf, wide, zf, hgt, hgt, 0.25f);
        float gh = hgt + wide * R.R(0.55f, 0.85f);
        g.Peak = gh; g.Light = 0.85f;
        g.Top = (s, full) => { float line = gh - MathF.Abs(s - wide) * (gh - hgt) / wide; return MathF.Min(Broken(g, s, line), line); };
        float gw = R.R(1.8f, 2.8f);
        g.Arch(wide - gw, wide + gw, hgt * 0.3f, hgt * 0.95f, arch);
        PaintFace(g);
        float zt = zf * R.R(0.35f, 0.6f);
        if (R.Chance(0.75f)) { TreeAt(tree, R.R(-3, 3), zt, 1.2f); l.Notes.Add("a tree grown up in the nave"); }
        foreach (int side in new[] { -1, 1 })
        {
            var f = Wall(side * wide, 8, side * wide, zf, hgt, hgt, R.R(0.3f, 0.6f));
            f.Light = side == SunSide ? 0.68f : 1f;   // the wall on the sun's side stands in its own shade
            f.Ivy = R.Chance(0.5f) ? 0.3f : 0;
            float off = R.R(0.3f, 0.9f) * bay;
            for (float s = off; s < f.Len - 2; s += bay)
                f.Arch(s - wh, s + wh, hgt * 0.32f, hgt * 0.72f, arch);
            PaintFace(f);
        }
        if (statue) Fallen(R.R(-4, 4), R.R(13, 20), R.Chance(0.5f) ? 1 : -1);
        Rubble(R.I(2, 5), 10, zf * 0.5f, W * 0.2f, W * 0.8f);
        Weeds();
        l.Notes.Add("a roofless hall");
    }

    /// <summary>The undercroft: a mound of rubble grown over, and in its face the mouth of a vault still
    /// standing, steps going down into the dark under it.</summary>
    public void Undercroft()
    {
        Sky(R.R(0.44f, 0.5f));
        l.Vx = W * R.R(0.4f, 0.6f);
        Floor();
        float z0 = R.R(22, 30);
        Drift(R.R(-2, 2), z0 + 2, R.R(22, 30), R.R(9, 12), sand);
        float aw = R.R(3.5f, 4.6f), spring = R.R(2.2f, 3.2f), half = aw + 4;
        var f = Wall(-half, z0, half, z0, spring + aw + 2.5f, spring + aw + 2.5f, 0.35f);
        f.Light = 0.9f; f.Ivy = 0.35f;
        f.Top = (s, full) => MathF.Min(Broken(f, s, full), full - MathF.Max(0, MathF.Abs(s - half) - aw - 1.2f) * 0.9f);
        f.Arch(half - aw, half + aw, -1f, spring + aw, 1);
        PaintFace(f);
        // The steps going down under the vault, each darker than the one above, into the black.
        byte steps = Layer("undercroft steps", Ramps.Stone, z0, 0.8f);
        float sc = Sc(z0), b = SY(0, z0), x0 = SX(0, z0), k = K2;
        var hole = f.Holes[0];
        float deep = (spring + aw) * sc;
        c.Paint((float x, float y, ref Px p) =>
        {
            float s = half + (x - x0) / sc, v = (b - y) / sc;
            if (!hole.In(s, v)) return;
            float t = Math.Clamp((b - y) / deep, 0, 1);           // 0 at the threshold, 1 under the crown
            float step = (t * 8) % 1f;
            float lum = t > 0.62f ? 0.008f : (step < 0.32f ? 0.5f : 0.2f) * MathF.Pow(1 - t / 0.62f, 1.6f);
            p.M = steps; p.L = lum * k + 0.01f; p.Y = 0.04f; p.P = l.Li.Dark ? 0.5f : 0.15f;
        }, x0 - aw * sc - 1, b - deep - 1, x0 + aw * sc + 1, b + 1);
        Rubble(R.I(3, 6), 9, z0 - 3);
        l.Near("♣%&\"", 0.3f, 0.6f, 0.35f);
        l.Notes.Add("a vault's mouth in the rubble, steps going down");
    }

    /// <summary>Along the old wall: a run of it still standing to head height, ivy over it, running away
    /// beside the path; a stone cut with lines of an old script set in it.</summary>
    public void WallRun()
    {
        Sky(R.R(0.44f, 0.5f));
        int side = R.Chance(0.5f) ? -1 : 1;
        l.Vx = W * (0.5f - side * R.R(0.06f, 0.14f));
        Floor();
        float lat = side * R.R(4.5f, 7f), hgt = R.R(8, 11);
        l.Track(l.Vx - side * 1.5f * K, l.Vx - side * R.R(4, 10) * K, 1, 18, sand ? GroundKind.Sand : GroundKind.Dust, 2);
        var f = Wall(lat, 8, lat, R.R(160, 220), hgt, hgt, R.R(0.25f, 0.45f));
        f.Light = side == SunSide ? 0.72f : 1f;
        f.Ivy = R.R(0.35f, 0.6f);
        float s0 = R.R(4, 8), v0 = R.R(2.2f, 3.4f);
        f.Slab = (s, v) =>
        {
            if (s < s0 || s > s0 + 3.4f || v < v0 || v > v0 + 2.2f) return (false, 0);
            // Pale dressed stone cut with rows of script.
            float row = (v - v0 - 0.3f) / 0.42f, fr = row - MathF.Floor(row);
            bool cut = row > 0 && row < 4 && fr < 0.4f && N.H((int)(s * 3.3f), (int)row + 55) > 0.3f && s > s0 + 0.3f && s < s0 + 3.1f;
            bool edge = s < s0 + 0.12f || s > s0 + 3.28f || v < v0 + 0.12f || v > v0 + 2.08f;
            return (true, cut ? 0.16f : edge ? 0.42f : 0.84f);
        };
        if (R.Chance(0.45f)) { float s1 = R.R(34, 50); f.Arch(s1, s1 + R.R(4, 6), -1, hgt * 0.72f, arch); l.Notes.Add("a doorway in it"); }
        PaintFace(f);
        Rubble(R.I(3, 6), 10, 45, side < 0 ? W * 0.25f : W * 0.35f, side < 0 ? W * 0.65f : W * 0.75f);
        if (R.Chance(0.6f)) TreeAt(tree, -side * R.R(10, 18), R.R(25, 45));
        Weeds();
        l.Notes.Add("a run of old wall, ivied");
        l.Notes.Add("a stone cut with an old script");
    }

    /// <summary>The old smithy: three walls of a forge open to the sky, the hearth still standing with
    /// its chimney broken off, the anvil rusting on its stump.</summary>
    public void Smithy()
    {
        Sky(R.R(0.46f, 0.52f));
        l.Vx = W * R.R(0.44f, 0.56f);
        Floor(0.75f);
        float zb = R.R(19, 25), wide = R.R(7, 9), hgt = R.R(8, 11);
        var back = Wall(-wide, zb, wide, zb, hgt, hgt, 0.3f);
        back.Light = 0.8f;
        PaintFace(back);
        // The hearth against the back wall: a block with its fire-mouth black and its chimney broken off.
        float hx = R.R(-0.35f, 0.35f) * wide, chim = hgt * R.R(1.1f, 1.4f);
        var hearth = Wall(hx - 3.6f, zb - 1.8f, hx + 3.6f, zb - 1.8f, 4.4f, 4.4f, 0);
        hearth.Peak = chim; hearth.Light = 1.1f;
        // The breast narrowing from the hearth to the stack, the stack broken off.
        hearth.Top = (s, full) =>
        {
            float d = MathF.Abs(s - 3.6f);
            if (d < 1.6f) return MathF.Floor(MathF.Min(chim, chim - (N.Fbm(hearth.Seed + s * 0.6f, 1, 2) - 0.4f) * 3f) / 1.05f) * 1.05f;
            return MathF.Min(chim, 4.4f + MathF.Max(0, 3.6f - d) * 2.4f);
        };
        hearth.Arch(1.6f, 5.6f, 0.6f, 3.4f, 1, ring: true, dark: true);
        PaintFace(hearth);
        foreach (int side in new[] { -1, 1 })
        {
            var f = Wall(side * wide, 6, side * wide, zb, hgt * 0.7f, hgt, R.R(0.35f, 0.6f));
            f.Light = side == SunSide ? 0.68f : 1f;
            PaintFace(f);
        }
        Anvil(R.R(-2.5f, 2.5f), R.R(10, 13));
        l.Scatter("·°▪", 0.05f, 0.25f, 0.1f, 0.1f, 0.35f, 1f, tag: "slag");
        Weeds();
        l.Notes.Add("three walls of a forge, the hearth cold");
        l.Notes.Add("an anvil rusting on its stump");
    }

    void Anvil(float lat, float z)
    {
        float sc = Sc(z), x = SX(lat, z), b = SY(0, z), k = K2;
        byte wood = Layer("anvil stump", Ramps.Bark, z, 0.9f);
        byte iron = Layer("anvil", Ramps.Rock, z - 0.5f, 0.9f);
        var (ty, tp) = l.Li.Tint(0.35f, 0.12f);
        float sw = 1.3f * sc, sh = 2.2f * sc, aw = 2.2f * sc, ah = 1.5f * sc, dir = R.Chance(0.5f) ? 1 : -1;
        c.Rect(wood, x - sw, b - sh, x + sw, b, (px, py) => (0.2f + 0.14f * N.Value(px * 3, py)) * k + 0.03f, ty, tp);
        float top = b - sh - ah;
        c.Paint((float px, float py, ref Px p) =>
        {
            float u = (px - x) / aw, v = (py - top) / ah;
            if (v < 0 || v > 1) return;
            bool face = MathF.Abs(u) < 1 && v < 0.35f;
            bool waist = MathF.Abs(u) < 0.42f - 0.12f * MathF.Sin(v * MathF.PI) && v >= 0.35f;
            bool foot = MathF.Abs(u) < 0.8f && v > 0.82f;
            bool horn = u * dir > 1 && u * dir < 1.9f && v < 0.35f * (1 - (u * dir - 1) / 0.9f);
            if (!face && !waist && !foot && !horn) return;
            p.M = iron; p.L = (v < 0.14f ? 0.85f : 0.3f + 0.1f * u * SunSide) * k + 0.03f; p.Y = ty; p.P = tp;   // the worn face catches the light
        }, x - aw * 2 - 1, top - 1, x + aw * 2 + 1, b - sh + 1);
    }

    /// <summary>The columns: a row of them running away on their platform, some whole under a piece of
    /// architrave, more broken off at a drum, their drums lying where they rolled.</summary>
    public void Columns(bool statue)
    {
        Sky(R.R(0.46f, 0.52f));
        int side = R.Chance(0.5f) ? -1 : 1;
        l.Vx = W * (0.5f + side * R.R(0.04f, 0.12f));
        Floor();
        int n = R.I(6, 10);
        float height = R.R(14, 18), r = R.R(1.0f, 1.3f), lat0 = -side * R.R(5.5f, 8f), z0 = R.R(10, 13), gap = R.R(9, 12);
        bool two = c.Around.Built is Landmark.Palace or Landmark.School || R.Chance(0.25f);
        var cols = new List<(int row, int i, float lat, float z, float stand)>();
        for (int row = 0; row < (two ? 2 : 1); row++)
            for (int i = 0; i < n; i++)
            {
                float stand = R.Chance(0.4f) ? 1f : R.Chance(0.2f) ? 0.08f : R.R(0.2f, 0.8f);
                cols.Add((row, i, lat0 - side * row * R.R(9, 11), z0 + i * gap, stand));
            }
        // The platform they stand on: its edge running with them.
        float zEnd = z0 + (n - 1) * gap + 4;
        var edge = Wall(lat0 + side * 2.2f, z0 - 4, lat0 + side * 2.2f, zEnd, 1.4f, 1.4f, 0);
        edge.Top = (s, full) => full; edge.Light = 0.95f;
        PaintFace(edge);
        foreach (var col in cols.OrderByDescending(cc => cc.z))
        {
            Column(col.lat, col.z, height, r, col.stand, true);
            // A piece of architrave still lying from this column to the next one out, when both stand whole.
            var next = cols.FirstOrDefault(cc => cc.row == col.row && cc.i == col.i + 1);
            if (col.stand >= 1 && next.stand >= 1 && next.z > 0)
            {
                var beam = Wall(col.lat, col.z, next.lat, next.z, height + 1.5f, height + 1.5f, 0);
                beam.Top = (s, full) => full;
                beam.Arch(-1, beam.Len + 1, -1, height, 0, ring: false);
                beam.Light = 1.05f;
                PaintFace(beam);
            }
        }
        if (cols.Any(cc => cc.stand >= 1 && cols.Any(o2 => o2.row == cc.row && o2.i == cc.i + 1 && o2.stand >= 1)))
            l.Notes.Add("a piece of architrave still up");
        int drums = R.I(2, 5);
        for (int i = 0; i < drums; i++)
        {
            float z = R.R(11, 40);
            Drum(LatAt(W * R.R(0.1f, 0.9f), z), z, r * R.R(0.9f, 1.1f), R.R(2, 3.5f), R.Chance(0.5f) ? 1 : -1);
        }
        if (statue) Fallen(side * R.R(1, 4), R.R(13, 18), side);
        Weeds();
        l.Notes.Add(two ? "a double row of columns, half of them fallen" : "a row of columns, half of them fallen");
    }

    /// <summary>The broken tower: a round tower torn open down one side, the hollow of it and its stair
    /// showing, a stub of curtain either side.</summary>
    public void Tower()
    {
        Sky(R.R(0.52f, 0.58f));
        l.Vx = W * R.R(0.4f, 0.6f);
        Floor();
        float z = R.R(38, 46), tl = LatAt(W * R.R(0.3f, 0.7f), z);
        float tr = R.R(6.5f, 8.5f), th = R.R(20, 25);
        foreach (int s in new[] { -1, 1 })
        {
            var cw = Wall(tl + s * tr * 0.8f, z + 2, tl + s * (tr + R.R(14, 30)), z + 2, th * R.R(0.3f, 0.45f), th * R.R(0.15f, 0.3f), 0.7f);
            cw.Light = 0.8f;
            PaintFace(cw);
        }
        float sc = Sc(z), tx = SX(tl, z), b = SY(0, z);
        byte stone = Layer("tower", Ramps.Rock, z);
        byte hollow = Layer("tower hollow", Ramps.Stone, z + 3, 0.8f);
        var (ty, tp) = l.Li.Tint(stoneY, 0.05f);
        var (dy, dp) = l.Li.Tint(0.05f, 0.3f);
        float sun = SunSide, k = K2, seed = R.R(0, 100);
        int tear = R.Chance(0.5f) ? -1 : 1;
        float rr = tr * sc;
        var slits = new List<(float u, float v)>();
        int ns = R.I(2, 5);
        for (int i = 0; i < ns; i++) slits.Add((R.R(-0.6f, 0.6f), R.R(4, th * 0.6f)));
        c.Paint((float x, float y, ref Px p) =>
        {
            float u = (x - tx) / rr;
            if (MathF.Abs(u) > 1) return;
            float v = (b - y) / sc;
            if (v < -0.2f) return;
            // The back half stands near its height; the front is torn away down one side to a ragged line.
            float back = th * (0.82f + 0.18f * N.Fbm(seed + u * 2, 1, 2)) - MathF.Max(0, u * tear) * th * 0.15f;
            float front = th * (0.3f + 0.6f * Math.Clamp(0.5f - u * tear * 0.7f, 0, 1)) + (N.Fbm(seed + 5 + u * 3, 2, 2) - 0.5f) * 5;
            front = MathF.Floor(front / 1.05f) * 1.05f;
            if (v > back) return;
            float s = MathF.Asin(Math.Clamp(u, -1, 1)) * tr;
            if (v > front)
            {
                // The inside of the far wall: concave, lit on the side away from the sun, a stair winding up it.
                float lum = (0.24f + 0.2f * (-u * sun)) * (0.8f + 0.3f * N.Fbm(seed + s, v, 2));
                float stair = ((v * 0.9f - s * 0.45f) % 3f + 3f) % 3f;
                if (stair < 0.45f && MathF.Abs(u) < 0.85f) lum += 0.28f;
                p.M = hollow; p.L = lum * k + 0.02f; p.Y = dy; p.P = dp;
                return;
            }
            float cosu = MathF.Sqrt(MathF.Max(0.12f, 1 - u * u));
            float lam = 0.78f + 0.38f * u * sun + 0.1f * cosu;
            float m = Masonry(s, v, sc * cosu, seed) * lam;
            foreach (var (su, sv) in slits) if (MathF.Abs(u - su) < 0.05f && MathF.Abs(v - sv) < 1.3f && sv < front - 1) { m = 0.03f; break; }
            bool edge = v > front - 0.6f;
            p.M = stone; p.L = (edge ? MathF.Max(m, 0.62f) : m) * k + 0.02f; p.Y = ty; p.P = tp;
        }, tx - rr - 1, b - th * sc - 1, tx + rr + 1, b + 1);
        Rubble(R.I(5, 9), 10, z - 4);
        if (R.Chance(0.5f)) TreeAt(tree, LatAt(R.Chance(0.5f) ? W * R.R(0.04f, 0.18f) : W * R.R(0.82f, 0.96f), 30), 30);
        Weeds();
        l.Notes.Add("a tower torn open, its stair showing");
    }

    /// <summary>Walls drowned in sand (or sunk in the turf): their tops and an arch standing out of the
    /// ground that has come over them.</summary>
    public void Buried()
    {
        Sky(R.R(0.44f, 0.5f));
        l.Vx = W * R.R(0.4f, 0.6f);
        Floor(0.95f);
        int n = R.I(2, 4);
        var faces = new List<Face>();
        for (int i = 0; i < n; i++)
        {
            float z = R.R(12, 34), lat = LatAt(W * R.R(0.12f, 0.88f), z), len = R.R(8, 16);
            bool recede = R.Chance(0.4f);
            var f = recede ? Wall(lat, z, lat, z + len, R.R(6, 11), R.R(6, 11), 0.5f) : Wall(lat - len / 2, z, lat + len / 2, z, R.R(6, 11), R.R(6, 11), 0.5f);
            f.Light = recede ? 0.8f : 1f;
            if (R.Chance(0.5f)) f.Arch(len / 2 - 2.3f, len / 2 + 2.3f, -1, 5.5f, arch);
            faces.Add(f);
        }
        if (R.Chance(0.6f))
        {
            // A column standing to its middle out of the drift, and the drift round its foot.
            float z = R.R(14, 26), lat = LatAt(W * R.R(0.15f, 0.85f), z);
            var col = Wall(lat - 0.01f, z + 0.01f, lat + 0.01f, z + 0.01f, 0, 0, 0);
            faces.Add(col);
        }
        foreach (var f in faces.OrderByDescending(f => MathF.Min(f.Za, f.Zb)))
        {
            if (f.Ha == 0)
            {
                float cl = (f.La + f.Lb) / 2, cz = f.Za;
                Column(cl, cz, 14, 1.2f, R.R(0.35f, 0.6f), false);
                Drift(cl + R.R(-1, 1), cz - 0.5f, R.R(4, 6), R.R(2, 3.2f), !cold);
                l.Notes.Add("a column standing out of it");
                continue;
            }
            PaintFace(f);
            // The ground come over its foot, banked against it.
            float lat = (f.La + f.Lb) / 2, z = MathF.Min(f.Za, f.Zb) + MathF.Abs(f.Zb - f.Za) * 0.3f;
            Drift(lat + R.R(-2, 2), z - 0.5f, f.Len * R.R(0.45f, 0.7f) + 3, R.R(2.5f, 4.5f), !cold);
        }
        l.Near(sand ? "~.,'" : "ψ'%\"", 0.2f, 0.6f, 0.45f);
        l.Notes.Add(sand ? "walls drowned in sand" : "walls sunk in the turf");
    }

    /// <summary>A stair swallowed by roots: the terraces of a stepped platform, its stair going up the
    /// middle, the roots of a fig poured down over it, the forest closing over.</summary>
    public void Overgrown()
    {
        if (ruinItself) l.NoLandmark();
        l.Heavens(R.R(0.56f, 0.62f), 0.3f);
        l.Relief(ReliefKind.Treeline, 6, 0.2f);
        l.BeforeNear();
        l.Vx = W * R.R(0.44f, 0.56f);
        PlainsBKit.Field(l, Ramps.Moss, Ramps.Peat, 0.4f, 0.05f, Lay.Cells, freq: 0.7f, fill: 0.6f, yDark: 0.15f, pDark: 0.2f, bright: 0.8f);
        float z0 = R.R(34, 44), rise = R.R(3.5f, 4.5f), back = R.R(4.5f, 6f), w0 = R.R(20, 28), stairW = R.R(3f, 4.2f);
        int tiers = R.I(3, 5);
        var (my, mp) = l.Li.Tint(0.25f, 0.06f);
        float k = K2;
        for (int i = tiers - 1; i >= 0; i--)
        {
            float zi = z0 + i * back, wi = w0 - i * R.R(3, 4.5f), hi = (i + 1) * rise;
            if (i < tiers - 1 && hi < Eye)
            {
                // The moss on the terrace, seen from below the eye.
                byte terr = Layer("terrace", Ramps.Moss, zi);
                float ya = SY(hi, zi), yb = SY(hi, zi + back);
                c.Paint((float x, float y, ref Px p) =>
                {
                    if (y > ya || y < yb || MathF.Abs(x - l.Vx) > wi * Sc(zi)) return;
                    p.M = terr; p.L = (0.3f + 0.25f * N.Fbm(x * 0.4f, y * 0.9f, 2)) * k + 0.03f; p.Y = my; p.P = mp;
                }, l.Vx - wi * Sc(zi) - 1, yb - 1, l.Vx + wi * Sc(zi) + 1, ya + 1);
            }
            var f = Wall(-wi, zi, wi, zi, hi, hi, 0.12f);
            f.Light = 0.85f; f.Ivy = 0.45f;
            f.Top = (s, full) => full - (N.Fbm(f.Seed + s * 0.2f, 1, 2) > 0.7f ? 1.05f : 0);
            PaintFace(f);
        }
        // The stair up the middle: risers stacked to the top, each with its lit nosing.
        int nSteps = (int)(tiers * rise / 0.75f);
        float zTop = z0 + (tiers - 1) * back, z1 = z0 - 1.5f;
        byte st = Layer("temple stair", Ramps.Stone, z1);
        var (sy, sp) = l.Li.Tint(0.15f, 0.05f);
        for (int j = nSteps - 1; j >= 0; j--)
        {
            float zj = z1 + (zTop - z1) * j / nSteps, hj = tiers * rise * j / nSteps, hh = tiers * rise / nSteps;
            float yTop = SY(hj + hh, zj), yBot = SY(hj, zj), half = stairW * Sc(zj), seed = j * 7.1f;
            float yTread = hj + hh < Eye ? SY(hj + hh, zj + (zTop - z1) / nSteps) : yTop;
            c.Paint((float x, float y, ref Px p) =>
            {
                if (MathF.Abs(x - l.Vx) > half || y < MathF.Min(yTop, yTread) || y > yBot) return;
                bool tread = y < yTop;
                float lum = tread ? 0.66f : y - yTop < 0.5f ? 0.6f : 0.28f;
                lum *= 0.8f + 0.35f * N.Value(seed + x * 0.5f, y);
                p.M = st; p.L = lum * k + 0.03f; p.Y = sy; p.P = sp;
            }, l.Vx - half - 1, MathF.Min(yTop, yTread) - 1, l.Vx + half + 1, yBot + 1);
        }
        // The fig on the top, its roots poured down over the terraces, its trunks into the canopy.
        float fl = R.R(-0.6f, 0.6f) * w0 * 0.6f, fx = SX(fl, zTop), fy = SY(tiers * rise, zTop), sc0 = Sc(z0);
        byte root = Layer("roots", Ramps.Bark, z1 - 1, 0.9f);
        var (ry, rp) = l.Li.Tint(0.2f, 0.12f);
        int roots = R.I(6, 10);
        for (int i = 0; i < roots; i++)
        {
            float ex = fx + R.R(-1, 1) * w0 * 0.7f * sc0, ey = SY(0, z0) + R.R(-0.5f, 2f) * K;
            c.Curve(root, fx + R.R(-2, 2) * K, fy, (fx + ex) / 2 + R.R(-5, 5) * K, fy + (ey - fy) * R.R(0.2f, 0.5f), ex, ey, R.R(1.2f, 2.2f) * K, 0.4f * K, (0.16f + R.R(0, 0.1f)) * k + 0.03f, ry, rp);
        }
        for (int i = 0; i < 3; i++)
            c.Curve(root, fx + R.R(-2, 2) * K, fy + K, fx + R.R(-8, 8) * K, fy - R.R(8, 14) * K, fx + R.R(-14, 14) * K, -2, R.R(2, 3.2f) * K, R.R(1, 1.6f) * K, (0.15f + R.R(0, 0.08f)) * k + 0.03f, ry, rp);
        l.Canopy(R.R(0.12f, 0.2f), TreeKind.Broadleaf, 0.35f);
        l.Near("♣%&\"", 0.35f, 0.55f, 0.35f);
        l.Notes.Add("a stair swallowed by roots");
    }

    /// <summary>Foundations in the grass: the low courses of rooms long gone, their lines running away,
    /// a column base or two, a threshold still in place.</summary>
    public void Foundations()
    {
        Sky(R.R(0.42f, 0.48f));
        l.Vx = W * R.R(0.4f, 0.6f);
        Floor();
        float cellW = R.R(9, 13);
        int cols = R.I(3, 5);
        float lat0 = -cellW * cols / 2 + R.R(-3, 3);
        var faces = new List<Face>();
        for (int i = 0; i <= cols; i++)
        {
            if (R.Chance(0.25f)) continue;
            float lat = lat0 + i * cellW;
            faces.Add(Wall(lat, R.R(9, 14), lat, R.R(70, 120), R.R(1.4f, 3.2f), R.R(1.4f, 3.2f), 0.6f));
        }
        foreach (var f in faces) PaintFace(f);
        var across = new List<Face>();
        for (float z = R.R(12, 18); z < 90; z += R.R(10, 16))
        {
            int a = R.I(0, cols), bb = Math.Min(cols, a + R.I(1, 3));
            across.Add(Wall(lat0 + a * cellW, z, lat0 + bb * cellW, z, R.R(1.4f, 3f), R.R(1.4f, 3f), 0.6f));
        }
        foreach (var f in across.OrderByDescending(f => f.Za)) { f.Light = 0.95f; PaintFace(f); }
        int bases = R.I(1, 4);
        for (int i = 0; i < bases; i++)
        {
            float z = R.R(14, 50);
            Column(lat0 + R.I(0, cols + 1) * cellW + R.R(-1, 1), z, 12, 1.1f, R.R(0.05f, 0.22f), false);
        }
        Weeds();
        l.Notes.Add("foundations in the grass");
    }
}
