#nullable disable
namespace Cathedral.Game.AreaArt;

/// <summary>
/// The moat (the ditch of a castle, a fortress or a commandery): still water across the middle
/// ground and the location's wall rising straight out of it, given back upside down by the water,
/// the keep beyond it and the near bank under foot. What the wall is follows the place
/// (<see cref="Surround.Landmark"/>): a castle's curtain of round drum towers, a fortress's square
/// ones, a star fort's low brick scarp with its sentry boxes; the gallery, which has no place, draws
/// a castle. Three ways of standing at it: across the water from the curtain, at the gatehouse with
/// its drawbridge down or raised, and at a corner, the wall running away to either side.
/// </summary>
public sealed class DitchArt : LandArt
{
    protected override void Compose(Land l)
    {
        var at = l.C.Around.Landmark;
        var kind = at is Landmark.Fortress or Landmark.StarFort ? at : Landmark.Castle;
        l.NoLandmark();   // the wall is the landmark here, at arm's length
        new MoatScene(l, kind).Draw();
    }
}

sealed class MoatScene
{
    enum Lay { Across, Gate, Corner }

    sealed class Tower
    {
        public float X, R, Top, Foot;
        public bool Round, Split, Hang, Far;
        public int Roof;   // 0 a parapet of merlons, 1 a cone, 2 a pyramid, 3 a small dome
        public float Apex;
        public readonly List<(float x, float y, float h, bool round)> Slits = new();
        public bool Banner;
    }

    readonly Land l; readonly Canvas c; readonly Noise N; readonly Rng R;
    readonly Landmark kind;
    readonly float K, W, H;
    readonly Lay lay;
    readonly bool brick, sunLeft;
    readonly float cx, yc, slope, hw, shrink, bankC, mstep, mh;
    readonly List<Tower> towers = new(), keeps = new();
    readonly List<(float x, float y, float w, float h)> lamps = new();
    readonly float o;
    float ah, archTop;   // the gate's half width and the crown of its arch
    bool bridgeDown;

    public MoatScene(Land l, Landmark kind)
    {
        this.l = l; c = l.C; N = l.N; R = l.R; this.kind = kind;
        K = l.K; W = l.W; H = l.H;
        brick = kind == Landmark.StarFort;
        sunLeft = HeightsKit.SunLeft(l);
        o = R.R(0, 100);
        float roll = R.F();
        lay = brick ? (roll < 0.55f ? Lay.Corner : roll < 0.8f ? Lay.Gate : Lay.Across)
                    : (roll < 0.36f ? Lay.Across : roll < 0.7f ? Lay.Gate : Lay.Corner);
        cx = W * R.R(0.38f, 0.62f);
        if (lay == Lay.Corner)
        {
            yc = H * R.R(0.56f, 0.61f);
            slope = R.R(0.06f, 0.1f);
            shrink = R.R(0.38f, 0.52f);
        }
        else
        {
            yc = H * R.R(0.5f, 0.56f);
            slope = 0; shrink = 0;
        }
        hw = yc * (brick ? R.R(0.26f, 0.31f) : kind == Landmark.Fortress ? R.R(0.33f, 0.4f) : R.R(0.3f, 0.37f));
        bankC = yc + (H - yc) * R.R(0.64f, 0.76f);
        mstep = (kind == Landmark.Fortress ? 2.4f : 2.8f) * K;
        mh = 1.3f * K;
    }

    // ── The wall's geometry: its foot on the water, its height, its perspective ──

    float Dist(float x) => MathF.Abs(x - cx);
    float Foot(float x) => yc - slope * Dist(x);
    float Scale(float x) => lay == Lay.Corner ? MathF.Max(0.35f, 1 - shrink * Dist(x) / (W * 0.5f)) : 1f;
    float Top(float x) => Foot(x) - hw * Scale(x);
    float Bank(float x) => bankC - slope * 0.55f * Dist(x) + (N.Fbm(o + x * 0.09f / K, 4.2f, 3) - 0.5f) * 2.4f * K;
    float Horizon => lay == Lay.Corner ? Foot(cx < W / 2 ? W : 0) : yc;
    /// <summary>How much light a face of the curtain takes: the face turned to the sun, the face
    /// turned from it, or the one turned to us.</summary>
    float Face(float x) => lay != Lay.Corner ? 0.95f : (x < cx) == sunLeft ? 1.02f : 0.6f;

    public void Draw()
    {
        l.Heavens(Horizon / H, 0.3f);
        // The eye's level is hidden behind the wall, a little above its foot: the near bank's ground,
        // its rushes and reeds are laid in perspective from there.
        l.Horizon = Horizon - hw * 0.45f;
        Layout();
        var (fl, _, _) = l.Far(0.9f);
        foreach (var k in keeps) PaintTower(k, fl);
        PaintCurtain();
        foreach (var t in towers.OrderByDescending(t => Dist(t.X))) PaintTower(t, 0);
        if (lay == Lay.Gate) PaintGate();
        if (kind == Landmark.Castle && R.Chance(0.5f)) Ivy();
        Lights();
        byte water = Water();
        Weed(water);
        if (lay == Lay.Gate && bridgeDown) Bridge();
        if (R.Chance(0.35f)) Swan();
        Bank();
        if (l.Tod == Tod.Dawn) l.Mist(0.3f, yc - hw * 0.6f);
    }

    // ── Layout: towers along the curtain, the gate, the keep beyond ──

    void Layout()
    {
        bool round = kind == Landmark.Castle;
        string what = kind switch
        {
            Landmark.Fortress => "a fortress wall of square towers",
            Landmark.StarFort => "the brick scarp of a star fort",
            _ => "a curtain wall of round towers",
        };
        l.Notes.Add(what);
        l.Notes.Add("its moat");

        if (lay == Lay.Corner)
        {
            l.Notes.Add(brick ? "the point of a bastion" : "the corner tower");
            if (brick)
                towers.Add(Guerite(cx));
            else
                towers.Add(Make(cx, (round ? 5.4f : 5f) * K, R.R(0.3f, 0.5f), round, roof: Roof(round), fore: 1.2f * K, split: !round));
            foreach (int side in new[] { -1, 1 })
            {
                float x = cx + side * W * R.R(0.3f, 0.42f);
                if (x < -4 * K || x > W + 4 * K) continue;
                if (brick) { if (R.Chance(0.5f)) towers.Add(Guerite(x)); continue; }
                towers.Add(Make(x, (round ? 4.2f : 4f) * K, R.R(0.25f, 0.45f), round, roof: Roof(round), fore: 0.6f * K));
            }
        }
        else if (lay == Lay.Gate)
        {
            ah = (brick ? 2.4f : 2.7f) * K;
            bridgeDown = R.Chance(0.6f);
            l.Notes.Add(bridgeDown ? "the drawbridge down" : "the drawbridge raised");
            float gr = (round ? 4f : 3.8f) * K;
            if (!brick)
            {
                float rise = R.R(0.35f, 0.6f);
                // The gate block between its two towers, the arch cut in it.
                towers.Add(Make(cx, ah + 1.4f * K, rise * 0.55f, false, roof: 0, fore: 0.3f * K));
                bool cones = round && R.Chance(0.45f);
                foreach (int side in new[] { -1, 1 })
                    towers.Add(Make(cx + side * (ah + gr + 0.4f * K), gr, rise, round, roof: cones ? 1 : 0, fore: 0.9f * K));
            }
            else
            {
                // A star fort's gate: a portal in the scarp under a pediment, a sentry box at each end.
                towers.Add(Guerite(cx - W * R.R(0.3f, 0.4f)));
                towers.Add(Guerite(cx + W * R.R(0.3f, 0.4f)));
            }
            foreach (int side in new[] { -1, 1 })
            {
                if (brick || !R.Chance(0.75f)) continue;
                float x = cx + side * W * R.R(0.34f, 0.46f);
                if (x < -3 * K || x > W + 3 * K) continue;
                towers.Add(Make(x, (round ? 4.4f : 4f) * K, R.R(0.15f, 0.35f), round, roof: Roof(round), fore: 0.6f * K));
            }
        }
        else
        {
            l.Notes.Add("across the water");
            if (brick)
            {
                towers.Add(Guerite(W * R.R(0.15f, 0.35f)));
                if (R.Chance(0.6f)) towers.Add(Guerite(W * R.R(0.65f, 0.85f)));
            }
            else
            {
                float step = W * R.R(0.27f, 0.38f);
                bool mixed = round && R.Chance(0.3f);
                for (float x = R.R(-0.06f, 0.14f) * W; x < W + 4 * K; x += step * R.R(0.85f, 1.15f))
                {
                    bool rt = mixed ? R.Chance(0.5f) : round;
                    towers.Add(Make(x, (rt ? R.R(3.8f, 5f) : R.R(3.6f, 4.8f)) * K, R.R(0.18f, 0.5f), rt, roof: Roof(rt), fore: 0.8f * K));
                }
            }
        }

        // The keep beyond the curtain, in the colour of the distance, away from the gate.
        float kx = lay == Lay.Gate ? cx + (R.Chance(0.5f) ? -1 : 1) * W * R.R(0.16f, 0.3f) : W * R.R(0.25f, 0.75f);
        float wallTop = Top(kx);
        if (brick)
        {
            // Barracks roofs over the rampart and a flagstaff.
            var b = new Tower { X = kx, R = R.R(9, 14) * K, Far = true, Roof = 2, Foot = Foot(kx) };
            b.Top = wallTop - hw * Scale(kx) * R.R(0.35f, 0.55f);
            b.Apex = b.Top - 2.2f * K;
            b.Split = true;   // the long hipped roof: see PaintTower
            keeps.Add(b);
            var f = new Tower { X = kx + R.R(-0.6f, 0.6f) * b.R, R = 0.3f * K, Far = true, Roof = 0, Foot = b.Top };
            f.Top = b.Apex - hw * R.R(0.7f, 1f); f.Banner = true; f.Hang = true;
            keeps.Add(f);
            l.Notes.Add("the barracks roofs beyond");
        }
        else
        {
            float kr = R.R(4.2f, 5.6f) * K * Scale(kx);
            var k = new Tower { X = kx, R = kr, Far = true, Round = false, Foot = Foot(kx), Roof = kind == Landmark.Fortress ? 2 : 0 };
            k.Top = wallTop - hw * Scale(kx) * R.R(0.55f, 0.95f);
            k.Apex = k.Top - kr * 1.5f;
            int rows = R.I(1, 3);
            for (int i = 0; i < rows; i++)
                for (int j = -1; j <= 1; j += 2)
                    if (R.Chance(0.7f)) k.Slits.Add((kx + j * kr * 0.4f, k.Top + (2.2f + i * 2.6f) * K, 0.8f * K, false));
            keeps.Add(k);
            if (kind == Landmark.Castle)
            {
                bool cones = R.Chance(0.5f);
                foreach (int side in new[] { -1, 1 })
                {
                    var t = new Tower { X = kx + side * kr, R = 1.3f * K * Scale(kx), Far = true, Round = true, Foot = k.Top + 3 * K, Roof = cones ? 1 : 0 };
                    t.Top = k.Top - R.R(1.4f, 2.4f) * K;
                    t.Apex = t.Top - t.R * 2.6f;
                    t.Banner = side == 1 && R.Chance(0.5f);
                    keeps.Add(t);
                }
            }
            l.Notes.Add("the keep beyond");
        }
    }

    int Roof(bool round) => round ? (R.Chance(0.4f) ? 1 : 0) : (R.Chance(0.3f) ? 2 : 0);

    Tower Make(float x, float r, float rise, bool round, int roof, float fore, bool split = false)
    {
        float ps = Scale(x);
        var t = new Tower { X = x, R = r * ps, Round = round, Roof = roof, Split = split };
        t.Foot = Foot(x) + fore * ps;
        t.Top = Top(x) - hw * ps * rise;
        t.Apex = roof == 1 ? t.Top - t.R * 2.3f : roof == 2 ? t.Top - t.R * 1.25f : t.Top;
        int n = R.I(1, 4);
        for (int i = 0; i < n; i++)
        {
            float off = R.R(-0.45f, 0.45f) * t.R;
            float y = t.Top + (t.Foot - t.Top) * R.R(0.18f, 0.6f);
            t.Slits.Add((x + off, y, R.R(1.1f, 1.6f) * K * ps, R.Chance(0.35f)));
        }
        t.Banner = roof != 0 && R.Chance(0.3f);
        return t;
    }

    /// <summary>A star fort's sentry box: a little drum on a corbel at the top of the scarp, under a dome.</summary>
    Tower Guerite(float x)
    {
        float ps = Scale(x);
        var t = new Tower { X = x, R = 1.9f * K * ps, Round = true, Hang = true, Roof = 3 };
        t.Top = Top(x) - 1.6f * K * ps;
        t.Foot = Top(x) + 2.2f * K * ps;
        t.Apex = t.Top - t.R * 1.1f;
        t.Slits.Add((x + (sunLeft ? 0.25f : -0.25f) * t.R, t.Top + 1.4f * K * ps, 0.7f * K * ps, false));
        return t;
    }

    // ── Painting the stone ──

    (float y, float p) StoneTint => l.Li.Tint(brick ? 0.28f : 0.1f, 0.06f);

    /// <summary>Ashlar or brick at (u along the surface, v up from the foot), in unscaled cells.</summary>
    float Masonry(float x, float y, float u, float v, float ps)
    {
        float ch = (brick ? 0.62f : 1.05f) * K, cw = (brick ? 1.7f : 2.7f) * K;
        float row = v / ch; int ri = (int)MathF.Floor(row); float fr = row - ri;
        float uu = u / cw + ((ri & 1) == 1 ? 0.5f : 0f); int ci = (int)MathF.Floor(uu); float fu = uu - ci;
        float lum = 0.5f * (0.84f + 0.3f * N.H(ci, ri + 917)) * (0.86f + 0.28f * N.Fbm(o + x * 0.6f, y * 0.8f, 2));
        float jy = 0.28f / (ch * ps), jx = 0.3f / (cw * ps);
        if (fr < jy || fu < jx) lum *= 0.62f;
        // Rain streaks running down from the top, and the wet, weedy foot.
        float streak = N.Fbm(o + 3 + x * 0.45f / (K * ps), y * 0.05f / K, 3);
        if (streak > 0.55f) lum *= 1 - (streak - 0.55f) * 1.1f;
        if (v < 1.1f * K) lum *= 0.5f + 0.5f * v / (1.1f * K);
        return lum;
    }

    float Lit(float lum) => lum * (0.32f + 0.68f * l.Li.K) + 0.02f + (l.Li.Dark ? 0.03f : 0);

    // The edge against the sky catches the light: the moon's at night, the low sun's at dawn and dusk.
    (float l, float y, float p) Rim => l.Li.Dark ? (0.3f, 0f, 0.75f) : l.Li.Low ? (0.55f, 0.65f, 0.25f) : (0.62f, 0.25f, 0.05f);

    /// <summary>Whether the curtain stands at (x, y): its face, its merlons, a star fort's cordon and parapet.</summary>
    int CurtainPart(float x, float y)
    {
        float foot = Foot(x), top = Top(x), ps = Scale(x);
        if (y > foot + 0.25f) return 0;
        if (y >= top) return 1;
        if (brick)
        {
            // The grassed parapet over the cordon, its shoulder rounded, cut by embrasures.
            float ph = 2.3f * K * ps;
            float e = ((x - cx) / (8.5f * K * ps) % 1f + 1) % 1f;
            float hump = e > 0.42f && e < 0.58f ? ph * 0.35f : ph;
            return y >= top - hump ? 2 : 0;
        }
        if (y < top - mh * ps) return 0;
        float m = ((x - cx) / (mstep * ps) % 1f + 1) % 1f;
        return m < 0.58f ? 3 : 0;
    }

    int TowerPart(Tower t, float x, float y)
    {
        float u = x - t.X, au = MathF.Abs(u);
        if (au > t.R * 1.2f + 0.5f) return 0;
        if (t.Hang && y > t.Foot && y < t.Foot + t.R * 1.3f && au <= t.R * (1 - (y - t.Foot) / (t.R * 1.3f))) return 5;
        float bottom = t.Foot + (t.Round && !t.Hang ? t.R * 0.12f * MathF.Sqrt(MathF.Max(0, 1 - u * u / (t.R * t.R))) : 0);
        if (au <= t.R && y >= t.Top && y <= bottom) return 1;
        switch (t.Roof)
        {
            case 0:
            {
                float rr = t.R * 1.1f, band = 1.1f * K * (t.Far ? 0.7f : 1);
                if (au <= rr && y >= t.Top && y <= t.Top + band) return 2;
                float mhT = mh * (t.Far ? 0.6f : 0.9f) * MathF.Max(0.6f, t.R / (4 * K));
                if (au <= rr && y < t.Top && y >= t.Top - mhT)
                {
                    float a = t.Round ? MathF.Asin(Math.Clamp(u / rr, -1, 1)) * rr : u + rr;
                    float step = MathF.Max(1.2f * K, mstep * MathF.Min(1, t.R / (4 * K))) * (t.Far ? 0.6f : 1);
                    return ((a / step) % 1f + 1) % 1f < 0.58f ? 3 : 0;
                }
                return 0;
            }
            case 1:
            case 2:
            {
                if (y < t.Apex || y > t.Top + 0.3f) return 0;
                float k = (y - t.Apex) / MathF.Max(0.5f, t.Top - t.Apex);
                float half = t.R * (t.Roof == 1 ? 1.14f : 1.08f) * k;
                if (t.Split && t.Far) half = t.R * MathF.Min(1, k * 3f);   // a long hipped roof
                return au <= half ? 4 : 0;
            }
            case 3:
            {
                float a = u / (t.R * 1.06f), b = (t.Top - y) / (t.Top - t.Apex);
                if (y <= t.Top && a * a + b * b <= 1) return 4;
                if (y < t.Apex && y > t.Apex - 0.9f * K && au < 0.3f * K) return 4;
                return 0;
            }
        }
        return 0;
    }

    bool Solid(float x, float y)
    {
        if (CurtainPart(x, y) > 0) return true;
        foreach (var t in towers) if (TowerPart(t, x, y) > 0) return true;
        return false;
    }

    void PaintCurtain()
    {
        byte stone = c.Mat("curtain", brick ? Ramps.Tile : Ramps.Rock, Edge.Contour, 6, bg: 0.9f);
        byte grass = c.Mat("parapet", Ramps.Grass, Edge.Contour, 6, bg: 0.9f);
        var (sy, sp) = StoneTint;
        var (gy, gp) = l.Li.Tint(0.32f, 0.05f);
        var rim = Rim;
        float rw = 0.45f * K;
        float y0 = MathF.Min(Top(cx), Top(0)) - 2.5f * K * (brick ? 1.3f : 1), y1 = yc + 1;
        c.Paint((float x, float y, ref Px p) =>
        {
            int part = CurtainPart(x, y);
            if (part == 0) return;
            float ps = Scale(x), foot = Foot(x);
            float v = (foot - y) / ps, u = (x - cx) / ps * (x < cx ? -1 : 1);
            float lum, ty = sy, tp = sp;
            if (part == 2)
            {
                p.M = grass;
                // Lit along its rounded shoulder, darker down the slope to the cordon.
                float k = Math.Clamp((Top(x) - y) / (2.3f * K * ps), 0, 1);
                lum = (0.3f + 0.25f * k) * (0.8f + 0.4f * N.Fbm(o + x * 0.3f, y * 0.6f, 2)) * Face(x) * 1.15f;
                ty = gy; tp = gp;
            }
            else
            {
                p.M = stone;
                lum = Masonry(x, y, u, v, ps) * (brick ? 1.2f : 1f);
                if (brick && y < Top(x) + 0.75f * K * ps)
                {
                    // The cordon: a round stone moulding along the scarp's top, lit on its upper half.
                    float t = (y - Top(x)) / (0.75f * K * ps);
                    lum = 0.7f - 0.35f * t;
                }
                // The face's own light, and the line of shadow where the corner turns.
                lum *= Face(x);
                if (lay == Lay.Corner && MathF.Abs(x - cx) < 0.35f * K) lum *= 0.6f;
            }
            lum = Lit(lum);
            bool edge = !Solid(x, y - rw);
            p.L = edge ? MathF.Max(lum, rim.l) : lum;
            p.Y = edge ? rim.y : ty; p.P = edge ? rim.p : tp;
        }, 0, y0, W, y1);
    }

    void PaintTower(Tower t, float far)
    {
        byte stone = c.Mat($"tower{c.Mats.Count}", t.Far ? Ramps.Stone : brick ? Ramps.Tile : Ramps.Rock, Edge.Contour, t.Far ? 3 : 7, bg: 0.9f);
        byte roof = c.Mat($"roof{c.Mats.Count}", Ramps.Tile, Edge.Contour, t.Far ? 3 : 8, bg: 0.8f);
        var (sy, sp) = StoneTint;
        var (fl, fy, fp) = l.Far(0.9f);
        var rim = Rim;
        float rw = 0.45f * K;
        float sun = sunLeft ? -1 : 1;
        float ps = t.Far ? 1 : Scale(t.X);
        bool Here(float x, float y) => TowerPart(t, x, y) > 0;
        c.Paint((float x, float y, ref Px p) =>
        {
            int part = TowerPart(t, x, y);
            if (part == 0) return;
            float s = Math.Clamp((x - t.X) / t.R, -1, 1);
            float lam = t.Round ? 0.6f + 0.3f * s * sun + 0.12f * MathF.Sqrt(1 - s * s)
                      : t.Split ? ((x < t.X) == sunLeft ? 1.02f : 0.6f) * (MathF.Abs(x - t.X) < 0.3f * K ? 0.7f : 1)
                      : s * sun > 0.85f ? 0.98f : 0.8f;
            float lum;
            if (part == 4)
            {
                p.M = roof;
                lum = 0.3f * (0.75f + 0.5f * N.H((int)((x - t.X) / (0.7f * K)), 3)) * (0.55f + 0.6f * Math.Clamp(0.5f + 0.5f * s * sun, 0, 1));
            }
            else
            {
                p.M = stone;
                float v = (t.Foot - y) / ps, u = t.Round ? MathF.Asin(s) * t.R / ps : (x - t.X) / ps;
                lum = t.Far ? 0.5f * (0.85f + 0.3f * N.Fbm(o + x * 0.4f, y * 0.5f, 2)) : Masonry(x, y, u, v, ps);
                if (part == 2)
                {
                    // The corbelled parapet: a band standing out, its machicolations dark beneath.
                    float k = (y - t.Top) / (1.1f * K);
                    lum = 0.55f;
                    if (k > 0.5f && ((x - t.X) / (0.9f * K) % 1f + 1) % 1f < 0.4f) lum = 0.12f;
                }
                if (part == 5) lum *= 0.7f;
                lum *= lam;
            }
            foreach (var sl in t.Slits)
                if (MathF.Abs(x - sl.x) < 0.3f * K * ps && MathF.Abs(y - sl.y) < sl.h * 0.5f
                    || sl.round && (x - sl.x) * (x - sl.x) + (y - sl.y - sl.h * 0.5f) * (y - sl.y - sl.h * 0.5f) < 0.36f * K * K * ps * ps)
                { lum = 0.03f; break; }
            float ty = sy, tp = sp;
            if (t.Far)
            {
                // The distance between: paler, less of the stone in it.
                lum = fl * (0.5f + 0.5f * lum) + 0.04f;
                ty = fy * 0.6f; tp = MathF.Max(fp * 0.8f, l.Li.Dark ? 0.5f : 0.05f);
                if (part == 4) lum *= 0.8f;
            }
            lum = Lit(lum);
            bool edge = !Here(x, y - rw) && (t.Far || !Solid(x, y - rw));
            p.L = edge ? MathF.Max(lum, rim.l * (t.Far ? 0.85f : 1)) : lum;
            p.Y = edge ? rim.y : ty; p.P = edge ? rim.p : tp;
        }, t.X - t.R * 1.25f - 1, MathF.Min(t.Apex, t.Top - 2 * K) - 1, t.X + t.R * 1.25f + 1, t.Foot + t.R * 1.4f + 1);
        foreach (var sl in t.Slits) lamps.Add((sl.x, sl.y, 0.3f * K * ps, sl.h * 0.5f));
        if (t.Banner)
        {
            // A pole and a pennant, streaming to one side.
            float top = t.Apex - (t.Roof == 0 ? 0 : 0.5f * K), py = top - 4.5f * K * MathF.Max(0.5f, ps);
            byte pole = c.Mat($"pole{c.Mats.Count}", Ramps.Dark, Edge.Contour, 9, bg: 0.6f);
            c.Line(pole, t.X, top, t.X, py, 0.35f * K, Lit(0.2f));
            float dir = c.Sub("banner").Chance(0.5f) ? 1 : -1;
            float flen = 3.4f * K * MathF.Max(0.5f, ps);
            var (by, bp) = l.Li.Tint(0.15f, 0.55f);
            byte cloth = c.Mat($"banner{c.Mats.Count}", Ramps.Cloth, Edge.Contour, 9, bg: 0.8f);
            c.Paint((float x, float y, ref Px p) =>
            {
                float f = (x - t.X) * dir / flen;
                if (f < 0 || f > 1) return;
                float wave = MathF.Sin(f * 6 + o) * 0.35f * K;
                float half = 0.9f * K * MathF.Max(0.5f, ps) * (1 - 0.6f * f);
                if (MathF.Abs(y - (py + 0.9f * K + wave)) > half) return;
                p.M = cloth; p.L = Lit(0.42f); p.Y = by; p.P = bp;
            }, t.X - flen - 1, py - 1, t.X + flen + 1, py + 3 * K);
        }
    }

    // ── The gate and its drawbridge ──

    float ArchCrown(float u)
    {
        float a = MathF.Abs(u) / ah;
        if (a > 1) return float.MaxValue;
        float spring = ah * 1.25f;
        return kind switch
        {
            Landmark.Castle => spring + (1 - a) * ah * 1.05f,                 // pointed
            Landmark.StarFort => ah * 1.9f,                                   // square-headed, a pediment over it
            _ => spring + MathF.Sqrt(1 - a * a) * ah,                         // round
        };
    }

    void PaintGate()
    {
        float foot = Foot(cx);
        archTop = foot - ArchCrown(0);
        byte dark = c.Mat("gate", Ramps.Dark, Edge.Contour, 9, bg: 0.4f);
        byte iron = c.Mat("portcullis", Ramps.Rock, Edge.None, 10, bg: 0.6f);
        byte wood = c.Mat("drawbridge", Ramps.Wood, Edge.Contour, 10, bg: 0.8f);
        float drop = bridgeDown ? R.R(0.3f, 0.6f) : 1f;   // how far down the portcullis hangs
        var rim = Rim;
        if (brick)
        {
            // The pediment over the portal, in pale stone.
            byte st = c.Mat("pediment", Ramps.Stone, Edge.Contour, 9, bg: 0.9f);
            float py = archTop - 0.6f * K, ph = ah * 0.8f;
            c.Paint((float x, float y, ref Px p) =>
            {
                float u = MathF.Abs(x - cx);
                if (y > py + 0.6f * K || y < py - ph) return;
                bool frame = u < ah * 1.35f && y > py - 0.1f && y <= py + 0.6f * K;
                bool tri = y <= py && u < ah * 1.45f * (1 - (py - y) / ph);
                if (!frame && !tri) return;
                p.M = st; p.L = Lit(tri ? 0.62f - 0.25f * (py - y) / ph : 0.7f);
                var (ty, tp) = StoneTint; p.Y = ty; p.P = tp;
                if (tri && y < py - ph * 0.92f) { p.L = MathF.Max(p.L, rim.l); p.Y = rim.y; p.P = rim.p; }
            }, cx - ah * 1.6f, py - ph - 1, cx + ah * 1.6f, py + K * 1.2f);
        }
        c.Paint((float x, float y, ref Px p) =>
        {
            float u = x - cx, crown = ArchCrown(u);
            if (crown == float.MaxValue || y < foot - crown || y > foot + 0.2f) return;
            p.M = dark; p.L = 0.025f; p.Y = 0; p.P = l.Li.Dark ? 0.4f : 0.1f;
            // The portcullis, its grid hanging in the dark of the passage.
            float gy = foot - crown + (foot - (foot - crown)) * drop;
            if (y < gy)
            {
                bool bar = ((u + ah) / (0.85f * K) % 1f) < 0.28f || ((y - (foot - ArchCrown(0))) / (1.3f * K) % 1f) < 0.22f;
                bool spike = false;
                if (bar || spike) { p.M = iron; p.L = Lit(0.22f); }
            }
        }, cx - ah - 1, foot - ArchCrown(0) - 1, cx + ah + 1, foot + 1);

        if (!bridgeDown)
        {
            // The bridge drawn up against the arch: its planks upright, its chains taut.
            float x0 = cx - ah * 1.08f, x1 = cx + ah * 1.08f, top = archTop - 0.4f * K;
            c.Paint((float x, float y, ref Px p) =>
            {
                float plank = ((x - x0) / (1.1f * K) % 1f);
                float lum = 0.34f * (0.8f + 0.4f * N.H((int)((x - x0) / (1.1f * K)), 5)) * (plank < 0.12f ? 0.5f : 1);
                if (MathF.Abs(y - (top + (foot - top) * 0.3f)) < 0.3f * K || MathF.Abs(y - (top + (foot - top) * 0.75f)) < 0.3f * K) lum = 0.16f;
                p.M = wood; p.L = Lit(lum); var (ty, tp) = l.Li.Tint(0.35f, 0.05f); p.Y = ty; p.P = tp;
            }, x0, top, x1, foot + 0.1f);
            ChainsFrom(new[] { (x0 + 0.4f * K, top + 0.3f * K), (x1 - 0.4f * K, top + 0.3f * K) }, top - 2.2f * K);
        }
    }

    void ChainsFrom((float x, float y)[] ends, float slotY)
    {
        byte chain = c.Mat("chains", Ramps.Dark, Edge.None, 11, bg: 0.5f);
        foreach (var (x, y) in ends)
        {
            float sx = cx + MathF.Sign(x - cx) * ah * 1.15f;
            c.Line(chain, sx, slotY, x, y, 0.32f * K, Lit(0.1f));
            c.Paint((float px, float py, ref Px p) => { p.M = chain; p.L = 0.02f; }, sx - 0.4f * K, slotY - 0.5f * K, sx + 0.4f * K, slotY + 0.5f * K);
        }
    }

    void Bridge()
    {
        float foot = Foot(cx), bank = Bank(cx) + 0.4f * K;
        byte wood = c.Mat("drawbridge", Ramps.Wood, Edge.Contour, 10, bg: 0.8f);
        byte beam = c.Mat("drawbridge beam", Ramps.Dark, Edge.Contour, 11, bg: 0.6f);
        var (ty, tp) = l.Li.Tint(0.35f, 0.05f);
        float Half(float y) => ah * (1 + 1.35f * Math.Clamp((y - foot) / (bank - foot), 0, 1));
        c.Paint((float x, float y, ref Px p) =>
        {
            float u = MathF.Abs(x - cx), h = Half(y);
            if (u > h + 0.5f * K) return;
            float t = (y - foot) / (bank - foot);
            if (u > h) { p.M = beam; p.L = Lit(0.12f); p.Y = ty; p.P = tp; return; }
            // Planks across, closer together towards the gate.
            float z = 1 / (0.18f + t);
            float pl = (z * 2.2f) % 1f;
            float lum = 0.42f * (0.8f + 0.35f * N.Fbm(o + x * 0.4f, z * 3, 2)) * (pl < 0.14f ? 0.55f : 1) * (0.7f + 0.3f * t);
            p.M = wood; p.L = Lit(lum); p.Y = ty; p.P = tp;
        }, cx - ah * 2 - K, foot, cx + ah * 2 + K, bank + 0.6f * K);
        ChainsFrom(new[] { (cx - Half(bank) * 0.92f, bank - 0.5f * K), (cx + Half(bank) * 0.92f, bank - 0.5f * K) }, archTop - 2.2f * K);
        if (R.Chance(0.4f))
        {
            l.Notes.Add("someone on the bridge");
            float fy = foot + (bank - foot) * R.R(0.25f, 0.6f);
            l.Sprite(cx + R.R(-0.4f, 0.4f) * ah, l.DepthAt(fy), Kit.Figure, 0.3f, 0.2f, 0.1f);
        }
    }

    void Ivy()
    {
        l.Notes.Add("ivy");
        byte ivy = c.Mat("ivy", Ramps.Foliage, Edge.Contour, 9, bg: 1f);
        var (iy, ip) = l.Li.Tint(0.3f, 0.06f);
        int n = R.I(1, 3);
        for (int i = 0; i < n; i++)
        {
            float ix = W * R.R(0.05f, 0.95f), iw = W * R.R(0.06f, 0.14f), oi = R.R(0, 100);
            c.Paint((float x, float y, ref Px p) =>
            {
                if (!(c.Mats[p.M].Name.StartsWith("curtain") || c.Mats[p.M].Name.StartsWith("tower"))) return;
                float k = 1 - MathF.Abs(x - ix) / iw;
                if (k <= 0) return;
                float nn = N.Fbm(oi + x * 0.16f / K, y * 0.22f / K, 3);
                // Thickest low down, thinning as it climbs, and thrown over the merlons.
                float up = Math.Clamp((Foot(x) - y) / (hw * Scale(x) * 1.2f), 0, 1);
                if (nn < 0.62f - 0.35f * k + 0.2f * up) return;
                p.M = ivy; p.L = Lit(0.24f * (0.6f + 0.8f * (nn - 0.4f))); p.Y = iy; p.P = ip;
            }, ix - iw, 0, ix + iw, yc + 1);
        }
    }

    void Lights()
    {
        if (!(l.Li.Dark || l.Li.Low)) return;
        var lr = c.Sub("moat-lights");
        float share = l.Li.Dark ? 0.35f : 0.18f;
        foreach (var (x, y, w, h) in lamps)
        {
            if (!lr.Chance(share)) continue;
            c.Glow(x, y, MathF.Max(1.2f, h * 2.2f), l.Li.Dark ? 0.32f : 0.18f, 1, 0);
            c.Paint((float px, float py, ref Px p) =>
            {
                p.L = MathF.Max(p.L, l.Li.Dark ? 0.9f : 0.7f); p.Y = 0.95f; p.P = 0;
            }, x - w, y - h, x + w, y + h);
        }
        if (lay == Lay.Gate && bridgeDown && lr.Chance(0.7f))
            c.Glow(cx, Foot(cx) - ArchCrown(0) * 0.5f, ah * 1.4f, l.Li.Dark ? 0.35f : 0.2f, 0.9f, 0, 0.8f);
    }

    // ── The water ──

    byte Water()
    {
        byte wm = c.Mat("moat", Ramps.Water, Edge.Contour, 4, bg: 1.3f);
        float calm = R.R(0.6f, 0.95f);
        float ow = R.R(0, 100);
        float top = MathF.Min(Horizon, yc) - 0.5f;
        c.Paint((float x, float y, ref Px p) =>
        {
            float f = Foot(x), b = Bank(x);
            if (y < f || y > b + 0.8f * K) return;
            float dy = y - f, d = Math.Clamp(dy / MathF.Max(1, b - f), 0, 1);
            // The wall given back: a true reflection, broken sideways by the slow ripples.
            float wob = (N.Fbm(ow + y * 0.6f / K, x * 0.025f / K, 2) - 0.5f) * K * (0.4f + 1.8f * d) * (1.3f - calm);
            float ry = MathF.Max(0.2f, f - dy * 1.03f);
            var m = c.At(x + wob, ry);
            float lum = m.L * (0.6f + 0.12f * (1 - d));
            // Faint lines of sheen where a breath of air moves on it.
            float sheen = N.Fbm(ow + x * 0.012f / K, y * 0.8f / K, 3);
            if (sheen > 0.6f) lum += (sheen - 0.6f) * 0.6f * (0.3f + 0.7f * l.Li.K);
            // The shadow of the wall on the water at its foot.
            if (dy < 1.5f * K) lum *= 0.6f + 0.4f * dy / (1.5f * K);
            p.M = wm; p.L = MathF.Min(1, lum + 0.015f); p.Y = m.Y * 0.8f; p.P = MathF.Max(m.P * 0.9f, 0.16f + 0.12f * d);
        }, 0, top, W, bankC + 4 * K);
        return wm;
    }

    void Weed(byte wm)
    {
        float roll = R.F();
        byte weed = c.Mat("duckweed", Ramps.Moss, Edge.None, 5, bg: 0.9f);
        var (wy, wp) = l.Li.Tint(0.42f, 0.05f);
        if (roll < 0.6f)
        {
            l.Notes.Add("duckweed");
            float od = R.R(0, 100), thick = R.R(0.55f, 0.75f);
            c.Paint((float x, float y, ref Px p) =>
            {
                if (p.M != wm) return;
                float f = Foot(x), b = Bank(x), dy = y - f, d = Math.Clamp(dy / MathF.Max(1, b - f), 0, 1);
                float edge = MathF.Min(dy, b - y) / K;
                float n = N.Fbm(od + x * 0.07f / K, y * 0.32f / K / (0.4f + d), 3);
                if (n + MathF.Max(0, 1.6f - edge * 0.3f) * 0.2f < thick) return;
                p.M = weed; p.L = Lit(0.26f + 0.25f * n); p.Y = wy; p.P = wp;
            }, 0, Horizon, W, bankC + 4 * K);
        }
        if (R.Chance(0.45f))
        {
            l.Notes.Add("water lilies");
            byte pad = c.Mat("lily pad", Ramps.Leafy, Edge.Contour, 6, bg: 0.9f);
            int clusters = R.I(1, 4);
            for (int i = 0; i < clusters; i++)
            {
                float lx = W * R.R(0.05f, 0.95f), d = R.R(0.25f, 0.9f);
                if (lay == Lay.Gate && MathF.Abs(lx - cx) < ah * 2.5f) continue;
                int n = R.I(3, 8);
                for (int j = 0; j < n; j++)
                {
                    float px = lx + R.R(-6, 6) * K, f = Foot(px), b = Bank(px);
                    float dd = Math.Clamp(d + R.R(-0.12f, 0.12f), 0.1f, 0.95f), py = f + (b - f) * dd;
                    float s = (0.45f + 0.75f * dd) * K;
                    float rx = R.R(1f, 1.5f) * s, ry = rx * (0.25f + 0.2f * dd), lum = R.R(0.3f, 0.45f);
                    c.Paint((float x, float y, ref Px p) =>
                    {
                        if (p.M != wm && p.M != weed) return;
                        float u = (x - px) / rx, v = (y - py) / ry;
                        if (u * u + v * v > 1) return;
                        if (u > 0.1f && MathF.Abs(v) < 0.18f) return;   // the notch
                        p.M = pad; p.L = Lit(lum * (0.8f + 0.3f * -v)); p.Y = wy; p.P = wp;
                    }, px - rx - 1, py - ry - 1, px + rx + 1, py + ry + 1);
                    if (R.Chance(0.25f)) c.Stamp((int)px, (int)(py - ry * 0.4f), '*', Lit(0.95f), 0.25f, 0.15f);
                }
            }
        }
    }

    /// <summary>A swan on the moat: white body, the neck's curve, its shadow on the water.</summary>
    void Swan()
    {
        float sx = W * R.R(0.12f, 0.88f);
        if (lay == Lay.Gate && MathF.Abs(sx - cx) < ah * 3) sx = cx + MathF.Sign(sx - cx + 0.01f) * ah * 3.5f;
        float f = Foot(sx), b = Bank(sx), d = R.R(0.25f, 0.7f), sy = f + (b - f) * d;
        float s = (0.55f + 0.8f * d) * K, dir = R.Chance(0.5f) ? 1 : -1;
        l.Notes.Add("a swan");
        byte body = c.Mat("swan", Ramps.Stone, Edge.Contour, 12, bg: 1.1f);
        byte wm = c.Mat("swan shadow", Ramps.Water, Edge.None, 4, bg: 1.3f);
        float lum = l.Li.Dark ? 0.42f : 0.88f * (0.6f + 0.4f * l.Li.K);
        var (ty, tp) = l.Li.Tint(0.08f, 0.1f);
        c.Ellipse(wm, sx, sy + 0.5f * s, 2.6f * s, 0.45f * s, (x, y) => 0.05f, 0, 0.3f);
        c.Ellipse(body, sx, sy - 0.55f * s, 2.3f * s, 0.85f * s, (x, y) => lum * (y < sy - 0.6f * s ? 1 : 0.72f), ty, tp);
        // The tail raised a little behind, the neck rising from the breast and bending its head down.
        c.Ellipse(body, sx - dir * 2f * s, sy - 1.05f * s, 0.8f * s, 0.45f * s, (x, y) => lum * 0.9f, ty, tp);
        c.Curve(body, sx + dir * 1.5f * s, sy - 0.9f * s, sx + dir * 2.4f * s, sy - 2.4f * s, sx + dir * 1.8f * s, sy - 3.6f * s, 0.7f * s, 0.5f * s, lum, ty, tp);
        c.Ellipse(body, sx + dir * 2.1f * s, sy - 3.6f * s, 0.55f * s, 0.38f * s, (x, y) => lum, ty, tp);
        byte bill = c.Mat("bill", Ramps.Dark, Edge.None, 13, bg: 0.6f);
        c.Line(bill, sx + dir * 2.5f * s, sy - 3.5f * s, sx + dir * 3.1f * s, sy - 3.2f * s, 0.35f * s, Lit(0.3f), 0.6f, 0.1f);
    }

    // ── The near bank ──

    void Bank()
    {
        float from = bankC - slope * 0.55f * W - 3 * K;
        byte g = l.Ground(GroundKind.Grass, MathF.Max(l.Horizon, from), (x, y) => y > Bank(x), 0.6f);
        // The lip of the bank, dark earth undercut by the water.
        c.Paint((float x, float y, ref Px p) =>
        {
            if (p.M != g) return;
            float e = y - Bank(x);
            if (e < 0 || e > 0.9f * K) return;
            p.L *= 0.35f + 0.65f * e / (0.9f * K);
        }, 0, from, W, bankC + 4 * K);
        l.Scatter("|¦ı'", 0.45f, 0.55f, 0.3f, 0, 0.2f, 1f, (x, y) => y > Bank(x) - 0.4f && y < Bank(x) + 1.4f * K, "rushes");
        float roll = R.F();
        if (roll < 0.4f) WatersKit.Reeds(l, 0, R.R(0.16f, 0.3f), R.R(9, 13));
        else if (roll < 0.8f) WatersKit.Reeds(l, R.R(0.7f, 0.84f), 1, R.R(9, 13));
        else { WatersKit.Reeds(l, 0, R.R(0.12f, 0.2f), R.R(8, 11)); WatersKit.Reeds(l, R.R(0.8f, 0.88f), 1, R.R(8, 11)); }
        l.Near("ψΨ\"ʷ", 0.3f, 0.6f, 0.4f);
    }
}
