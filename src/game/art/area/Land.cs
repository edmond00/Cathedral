#nullable disable
using System.Linq;
namespace Cathedral.Game.AreaArt;

/// <summary>What a ground is made of: picks a ramp, a texture and a tint.</summary>
public enum GroundKind
{
    Grass, Meadow, Sand, Snow, Ice, Mud, Gravel, Heath, Reeds, Moss, Ash, Salt, Soil, Cobble,
    Flags, Straw, Peat, Lichen, Rock, Leaves, Dust,
}

/// <summary>What stands on the far horizon.</summary>
public enum ReliefKind { None, Hills, Mountains, Peaks, Mesas, Dunes, Treeline, Conifers, IceWall, Crags, Roofs, Palms }

/// <summary>The trees a scene can plant.</summary>
public enum TreeKind { Broadleaf, Conifer, Palm, Acacia, Dead, Willow, Birch, Shrub, Fig, Alder, Stump, Krumm }

/// <summary>
/// The outdoor kit: a horizon, the sky over it, far relief, a ground in perspective, water, and
/// whatever stands on the ground — trees, rocks, huts, posts — placed by depth (0 at the horizon,
/// 1 at the picture's foot) so that near things are larger, darker against the sky and drawn last.
///
/// <para>A <see cref="LandArt"/> composes a place from these calls; the order of the calls is the
/// painter's order. Everything scales with the canvas (<see cref="K"/> is 1 at 80 columns), so a
/// place reads the same at 80x40 and at 160x80, the size the game draws.</para>
/// </summary>
public sealed class Land
{
    public readonly Canvas C;
    public readonly Rng R;
    public readonly Noise N;
    public readonly Light Li;
    public readonly Tod Tod;
    public readonly int W, H;
    /// <summary>Scale of fixed sizes: 1 at 80 columns.</summary>
    public readonly float K;
    public float Horizon;
    /// <summary>What grows over the country (<see cref="AreaArt.Cover"/>), read only by an outdoor
    /// picture: <see cref="CoverOn"/> says this one is.</summary>
    public Cover Cover => C.Cover;
    public bool CoverOn;
    /// <summary>The horizon is already closed by trees (a treeline, a wall of crowns).</summary>
    public bool Treeline;
    /// <summary>The view is already among trees (a canopy, trunks, a roof of leaves).</summary>
    public bool UnderTrees;
    bool _coverWall;
    public (float x, float y, float r, Sky.Daylight light) Sun = (-100, -100, 1, Sky.Daylight.Veil);
    /// <summary>Whether the sky shows its jellyfish at this hour (<see cref="Sky.Jellyfish"/>).</summary>
    public bool Jelly;
    public readonly List<string> Notes = new();

    // The location's landmark (Landmarks), drawn once, before the first near thing painted after the
    // sky: on the far relief it stands on, behind everything else.
    bool _sky, _landmarkDone;
    Func<float, float> _farTop;

    public Land(Canvas c, Tod tod)
    {
        C = c; R = c.Rng; N = c.N; Tod = tod; Li = new Light(tod);
        W = c.W; H = c.H; K = W / 80f;
        Horizon = H * 0.45f;
    }

    public string Caption => string.Join(", ", new[] { Tod.ToString().ToLower() }.Concat(Notes));

    // ── Depth ──
    public float YAt(float d) => Horizon + d * (H - Horizon);
    public float DepthAt(float y) => Math.Clamp((y - Horizon) / MathF.Max(1, H - Horizon), 0, 1);
    /// <summary>Size of a thing standing at depth d, relative to its size in the foreground.</summary>
    public float Scale(float d) => (0.3f + 0.9f * d) * K;

    byte M(string name, string[] ramp, Edge e, int z, float bg = 1f) => C.Mat(name, ramp, e, z, bg: bg);

    // ── Sky ──

    /// <summary>The sky down to a horizon at <paramref name="frac"/> of the height: gradient, stars,
    /// the lights of the day, clouds.</summary>
    public void Heavens(float frac, float clouds = 0.35f, int stars = 60, bool bodies = true)
    {
        Horizon = H * frac;
        _sky = true;
        Sky.Paint(C, Tod, Horizon);
        Sky.Stars(C, Tod, Horizon, stars);
        if (bodies)
        {
            var s = Sky.Heavens(C, Tod, Horizon);
            Sun = (s.x, s.y, s.r, s.light);
            Jelly = s.jelly;
            string cap = Sky.Caption(s.light, Tod);
            if (cap.Length > 2) Notes.Add(cap[2..]);
            if (s.jelly) Notes.Add(Sky.JellyNote);
        }
        // The jellyfish is seen on clear nights: the clouds thin out under it.
        if (clouds > 0)
            Sky.Clouds(C, Tod, 1, Horizon * 0.85f, Tod == Tod.Night ? clouds * (Jelly ? 0.3f : 0.8f) : clouds,
                Tod == Tod.Night || !bodies ? null : (Sun.x, Sun.y, Sun.r));
    }

    /// <summary>A sky with no day-light drawn: overcast, smoke, or a picture with no room for it.</summary>
    public void Overcast(float frac, float cover = 0.8f)
    {
        Horizon = H * frac;
        _sky = true;
        Sky.Paint(C, Tod, Horizon);
        Sky.Clouds(C, Tod, 0, Horizon, cover);
        Notes.Add("overcast");
    }

    /// <summary>Distance colour: what the far relief and the haze are painted in.</summary>
    public (float l, float y, float p) Far(float t = 0.95f)
    {
        var (sl, sy, sp) = Sky.At(Tod, t);
        return (sl, sy, sp);
    }

    // ── The landmark ──

    /// <summary>
    /// The location's great building on the skyline (<see cref="Landmarks"/>), at <paramref name="at"/>
    /// cells across or where its own stream puts it, as near as <see cref="Surround.Near"/> says unless
    /// <paramref name="near"/> overrides it. Drawn once; the kit calls it by itself before the first near
    /// thing after the sky, so a generator calls it only to place it, and <see cref="NoLandmark"/> to
    /// keep it out (a picture of the landmark itself, a view with no skyline).
    /// </summary>
    public void Landmark(float? at = null, float? near = null)
    {
        if (_landmarkDone) return;
        _landmarkDone = true;
        var s = C.Around;
        if (s.Landmark == AreaArt.Landmark.None || (near ?? s.Near) <= 0.01f) return;
        float cx = at ?? LandmarkX?.Invoke() ?? W * C.Sub("landmark-x").R(0.2f, 0.8f);
        Landmarks.Draw(this, s.Landmark, s.Was, near ?? s.Near, cx, Horizon + 0.3f, _farTop);
    }

    /// <summary>Keeps the landmark out of this picture.</summary>
    public void NoLandmark() => _landmarkDone = true;

    /// <summary>Where the landmark stands when the kit draws it by itself (a street's end); null: anywhere.</summary>
    public Func<float> LandmarkX;

    /// <summary>Whether the landmark is still to be drawn: there is one and nothing has drawn it.</summary>
    public bool LandmarkPending => !_landmarkDone && C.Around.NearLandmark;

    void Pre() { if (_sky && LandmarkPending) Landmark(); }

    /// <summary>For another kit drawing on this land (a street's fronts): the landmark, if it is still
    /// to come, goes in now, behind what is about to be painted.</summary>
    public void BeforeNear() => Pre();

    /// <summary>
    /// The far relief of the location's country where a generator asked for a generic one: hills read
    /// as mountains in the mountains, as dunes in the desert, as a far forest among trees. Not where the
    /// country is drawn as wooded (<see cref="Cover"/>): there the wood's own wall closes the horizon,
    /// in front of whatever relief stands beyond it.
    /// </summary>
    ReliefKind InCountry(ReliefKind kind, ref bool snow)
    {
        if (kind is not (ReliefKind.Hills or ReliefKind.Treeline)) return kind;
        if (CoverOn && Cover != Cover.Open && C.Around.Terrain is Terrain.Forest or Terrain.Jungle) return kind;
        switch (C.Around.Terrain)
        {
            case Terrain.Mountain: return kind == ReliefKind.Hills ? ReliefKind.Mountains : ReliefKind.Conifers;
            case Terrain.Peak: snow = true; return ReliefKind.Peaks;
            case Terrain.Glacier or Terrain.Snowfield or Terrain.SeaIce: snow = true; return kind == ReliefKind.Hills ? ReliefKind.Mountains : kind;
            case Terrain.Desert: return ReliefKind.Dunes;
            case Terrain.Canyon: return ReliefKind.Mesas;
            case Terrain.Forest: return ReliefKind.Treeline;
            case Terrain.Jungle: return kind == ReliefKind.Treeline ? ReliefKind.Palms : ReliefKind.Treeline;
            case Terrain.HotSteppe: return kind == ReliefKind.Hills ? (C.Sub("country").Chance(0.5f) ? ReliefKind.Mesas : kind) : kind;
            default: return kind;
        }
    }

    // ── Far relief ──

    /// <summary>
    /// A band of relief standing on <paramref name="baseY"/> (the horizon when omitted), up to
    /// <paramref name="height"/> cells. <paramref name="near"/> 0 is the palest and farthest, 1 a
    /// near, dark silhouette.
    /// </summary>
    public Func<float, float> Relief(ReliefKind kind, float height, float near = 0f, float? baseY = null, float x0 = 0, float x1 = float.MaxValue, bool snow = false, Func<float, float> shape = null)
    {
        if (kind == ReliefKind.None) return x => Horizon;
        if (near >= 0.45f) Pre();
        else kind = InCountry(kind, ref snow);
        float b = baseY ?? Horizon + 0.3f;
        float off = R.R(0, 1000);
        height *= K;
        var (sl, sy, sp) = Far(0.95f);
        float l0 = sl * (0.75f - 0.3f * near) + 0.08f * near + 0.04f;
        float yT = sy * (0.6f - 0.3f * near), pT = MathF.Max(sp * 0.8f, Li.Dark ? 0.55f : near * 0.2f);
        float step = R.R(0.25f, 0.4f);
        Func<float, float> top = kind switch
        {
            ReliefKind.Hills => x => b - height * (0.35f + 0.65f * N.Fbm(off + x * 0.035f / K, off, 3)),
            ReliefKind.Mountains => x => b - height * N.Ridged(off + x * 0.045f / K, off * 0.5f, 4),
            ReliefKind.Peaks => x => b - height * MathF.Pow(N.Ridged(off + x * 0.06f / K, off * 0.5f, 5), 1.4f) * 1.2f,
            ReliefKind.Mesas => x =>
            {
                // Separate tables on the skyline: flat tops on sheer sides over a skirt of talus,
                // each its own height, open plain between them.
                float n = N.Fbm(off + x * 0.045f / K, off, 3);
                float thr = 0.42f + step * 0.25f;
                float top = Math.Clamp((n - thr) * 14, 0, 1);
                float talus = Math.Clamp((n - thr + 0.07f) * 4, 0, 0.35f);
                float tier = 0.75f + 0.35f * N.Value(MathF.Floor((off + x * 0.045f / K) * 1.5f), 3);
                return b - height * MathF.Max(top * tier, talus);
            },
            ReliefKind.Dunes => x =>
            {
                // Two ranges of dunes, the nearer lower: each a long windward slope rising to a sharp
                // crest and a short slip face falling from it, every dune its own height.
                float best = 0;
                for (int k = 0; k < 2; k++)
                {
                    float ph = off * (k + 1) + x * (0.038f + 0.03f * k) / K + (N.Fbm(off + x * 0.015f / K, k + 1, 2) - 0.5f) * 1.2f;
                    float f = ph - MathF.Floor(ph);
                    // windward: a slow rise that steepens a little below the crest; lee: a slip face
                    // that eases out at its foot; the crest itself rounded over a short span
                    float w = f < DuneCrest ? f / DuneCrest : (1 - f) / (1 - DuneCrest);
                    float prof = f < DuneCrest ? w * w * (3 - 2 * w) * 0.75f + 0.25f * w : w * w * (3 - 2 * w);
                    float amp = (0.45f + 0.55f * N.Value(MathF.Floor(ph) * 1.7f + k * 13, 5)) * (k == 0 ? 1f : 0.6f);
                    best = MathF.Max(best, prof * amp);
                }
                return b - height * (0.12f + 0.88f * best);
            },
            ReliefKind.Treeline => x => b - height * (0.55f + 0.45f * N.Fbm(off + x * 0.25f / K, off, 3)),
            ReliefKind.Palms => x => b - height * (0.4f + 0.6f * N.Fbm(off + x * 0.2f / K, off, 2)),
            ReliefKind.Conifers => x =>
            {
                float u = (x / K * 0.7f + off) % 3f;
                float spike = 1 - MathF.Abs(u - 1.5f) / 1.5f;
                return b - height * (0.4f + 0.6f * spike) * (0.6f + 0.5f * N.Value(MathF.Floor(x / K * 0.7f / 3f) + off, 2));
            },
            ReliefKind.IceWall => x => b - height * (0.85f + 0.15f * N.Value(MathF.Floor(x / (2.5f * K)) + off, 0)),
            ReliefKind.Crags => x => b - height * MathF.Pow(N.Fbm(off + x * 0.09f / K, off, 4), 0.8f) * 1.3f,
            ReliefKind.Roofs => x =>
            {
                float bw = 7 * K, i = MathF.Floor((x + off) / bw), f = (x + off) / bw - i;
                float h = 0.45f + 0.5f * N.H((int)i, 7);
                float gable = 1 - MathF.Abs(f - 0.5f) * 2;
                bool tower = N.H((int)i, 9) > 0.9f;
                return b - height * (tower ? 1.3f : h + gable * 0.3f);
            },
            _ => x => b,
        };
        if (shape != null) { var raw = top; top = x => b - (b - raw(x)) * shape(x); }
        if (kind is ReliefKind.Treeline or ReliefKind.Conifers or ReliefKind.Palms && near < 0.6f && x1 - x0 > W * 0.6f) Treeline = true;
        if (kind == ReliefKind.Dunes) { SandRelief(top, b, height, near, x0, x1); return top; }
        string[] ramp = kind switch
        {
            ReliefKind.Treeline or ReliefKind.Palms => Ramps.Foliage,
            ReliefKind.Conifers => Ramps.Needles,
            ReliefKind.IceWall => Ramps.Ice,
            ReliefKind.Roofs => Ramps.Tile,
            _ => near > 0.5f ? Ramps.Rock : Ramps.Far,
        };
        byte m = M($"relief{kind}{near}", ramp, Edge.Contour, 2 + (int)(near * 3), bg: 1.4f);
        bool snowy = snow;
        bool ice = kind == ReliefKind.IceWall;
        C.Paint((float x, float y, ref Px p) =>
        {
            float t = top(x);
            if (y < t || y > b) return;
            float shade = N.Fbm(x * 0.3f, y * 0.4f, 2);
            float slopeLight = Math.Clamp(0.5f + (top(x - 0.6f) - top(x + 0.6f)) * 0.6f, 0, 1);
            p.M = m;
            p.L = l0 * (0.75f + 0.35f * shade + 0.35f * slopeLight * (1 - near));
            p.Y = yT; p.P = pT;
            if (snowy && y - t < height * 0.25f) { p.L = MathF.Min(1, p.L + 0.35f * Li.K); p.P = MathF.Max(p.P, 0.2f); }
            if (ice) { p.L = MathF.Min(1, p.L + 0.25f * Li.K); p.P = MathF.Max(p.P, 0.25f); }
        }, x0, b - height * 1.4f - 1, x1, b + 0.5f);
        if (near < 0.45f && baseY == null && x0 <= 0 && x1 >= W) _farTop = top;
        return top;
    }

    /// <summary>Where a far dune's crest falls along its period: the windward slope is the long one.</summary>
    const float DuneCrest = 0.66f;

    /// <summary>
    /// Far dunes, painted as sand and not as rock: the colour of the ground they stand on, paled
    /// and cooled by the distance; the slope that faces the day lit gold to a sharp crest, the face
    /// turned from it in shade; smooth, with only the wind's ripple on them, and their foot run into
    /// the ground.
    /// </summary>
    void SandRelief(Func<float, float> top, float b, float height, float near, float x0, float x1)
    {
        var (ramp, gl, gy, gp) = GroundLook(GroundKind.Sand);
        byte lit = M($"reliefSand{near}", ramp, Edge.None, 2 + (int)(near * 3), bg: 1.4f);
        byte shade = M($"reliefSandShade{near}", Ramps.Dark, Edge.None, 2 + (int)(near * 3), bg: 1.2f);
        var (fl, fy, fp) = Far(0.95f);
        float haze = 0.55f * (1 - near);
        float side = Sun.x < -50 ? 1 : Sun.x > W / 2f ? 1 : -1;
        // the crest line, tabulated: it is asked for three times a point
        float tx0 = MathF.Max(x0, -2) - 1, tx1 = MathF.Min(x1, W + 2) + 1;
        var tab = new float[(int)((tx1 - tx0) * 8) + 2];
        for (int i = 0; i < tab.Length; i++) tab[i] = top(tx0 + i / 8f);
        // and how far down each column the face it belongs to goes: to the trough it falls to. Below
        // that the sand is seen square on, neither lit nor shaded, or every slip face would be drawn
        // as a dark pillar down to the horizon and the range would read as a row of blocks.
        var trough = new float[tab.Length];
        int reach = (int)(14 * K * 8);
        for (int i = 0; i < tab.Length; i++)
        {
            int a = Math.Max(0, i - 1), z = Math.Min(tab.Length - 1, i + 1);
            int dir = tab[z] >= tab[a] ? 1 : -1;   // the way the ground falls (y grows downwards)
            float m = tab[i];
            for (int k = 1; k <= reach; k++)
            {
                int j = i + dir * k;
                if (j < 0 || j >= tab.Length || tab[j] < m - 0.05f) break;
                m = tab[j];
            }
            trough[i] = m;
        }
        var raw = top;
        float Look(float[] arr, float x)
        {
            float f = (x - tx0) * 8;
            if (f < 0 || f >= arr.Length - 1) return float.NaN;
            int i = (int)f; float a = f - i;
            return arr[i] + (arr[i + 1] - arr[i]) * a;
        }
        top = x => Look(tab, x) is var v && !float.IsNaN(v) ? v : raw(x);
        C.Paint((float x, float y, ref Px p) =>
        {
            float t = top(x);
            if (y < t || y > b) return;
            // the slope here: which way the sand faces, and how steeply
            float slope = (top(x + 0.7f) - top(x - 0.7f)) / 1.4f;   // > 0: the ground falls to the right
            float facing = Math.Clamp(slope * side * 1.6f, -1, 1);    // > 0: towards the day
            float tr = Look(trough, x);
            if (!float.IsNaN(tr))
            {
                // the face runs down to the level of its trough; past it, the sand is seen square on
                float depth = MathF.Max(0.6f * K, tr - t);
                facing *= Math.Clamp(1.4f - (y - t) / depth, 0, 1);
                if (facing < -0.08f && y - t > depth) facing = 0;
            }
            bool sunny = facing > -0.08f;
            float crest = y - t < 0.7f * K && sunny ? 1 : 0;
            float rip = 0.9f + 0.2f * N.Fbm(x * 0.35f / K, y * 1.4f / K, 2);
            float l = sunny ? gl * (0.85f + 0.45f * MathF.Max(0, facing)) * rip : gl * (0.32f + 0.12f * (1 + facing)) * rip;
            l = l * (0.3f + 0.7f * Li.K) + 0.03f + crest * 0.12f * Li.K;
            var (ty, tp) = Li.Tint(sunny ? MathF.Min(1, gy * 1.4f) : gy * 0.35f, gp + (sunny ? 0 : 0.18f));
            float foot = Math.Clamp((y - (b - 1.2f * K)) / (1.2f * K), 0, 1);   // run into the ground below
            float hz = haze * (1 - 0.5f * foot);
            p.M = sunny ? lit : shade;
            p.L = l + (fl * 0.8f - l) * hz;
            p.Y = ty + (fy - ty) * hz; p.P = tp + (fp - tp) * hz;
        }, x0, b - height * 1.4f - 1, x1, b + 0.5f);
    }

    // ── Ground ──

    public (string[] ramp, float l, float y, float p) GroundLook(GroundKind g) => g switch
    {
        GroundKind.Grass => (Ramps.Grass, 0.6f, 0.12f, 0f),
        GroundKind.Meadow => (Ramps.Meadow, 0.62f, 0.3f, 0f),
        GroundKind.Sand => (Ramps.Sand, 0.62f, 0.6f, 0f),
        GroundKind.Dust => (Ramps.Sand, 0.58f, 0.35f, 0.05f),
        GroundKind.Snow => (Ramps.Snow, 0.85f, 0f, 0.12f),
        GroundKind.Ice => (Ramps.Ice, 0.7f, 0f, 0.28f),
        GroundKind.Mud => (Ramps.Mud, 0.38f, 0.2f, 0.12f),
        GroundKind.Gravel => (Ramps.Gravel, 0.55f, 0.05f, 0.05f),
        GroundKind.Heath => (Ramps.Heath, 0.5f, 0.05f, 0.5f),
        GroundKind.Reeds => (Ramps.Reeds, 0.52f, 0.35f, 0f),
        GroundKind.Moss => (Ramps.Moss, 0.52f, 0.15f, 0.05f),
        GroundKind.Ash => (Ramps.Ash, 0.32f, 0f, 0.1f),
        GroundKind.Salt => (Ramps.Salt, 0.88f, 0.08f, 0.08f),
        GroundKind.Soil => (Ramps.Soil, 0.45f, 0.35f, 0.05f),
        GroundKind.Cobble => (Ramps.Cobble, 0.5f, 0.08f, 0.05f),
        GroundKind.Flags => (Ramps.Flags, 0.52f, 0.05f, 0.05f),
        GroundKind.Straw => (Ramps.Straw, 0.55f, 0.65f, 0f),
        GroundKind.Peat => (Ramps.Peat, 0.36f, 0.15f, 0.25f),
        GroundKind.Lichen => (Ramps.Lichen, 0.58f, 0.2f, 0.15f),
        GroundKind.Rock => (Ramps.Rock, 0.52f, 0.05f, 0.08f),
        GroundKind.Leaves => (Ramps.Straw, 0.45f, 0.55f, 0.15f),
        _ => (Ramps.Grass, 0.45f, 0.1f, 0f),
    };

    /// <summary>Where the lines of the ground meet on the horizon. Drawn from a stream of its own so
    /// asking for it changes no other draw.</summary>
    public float Vx
    {
        get { if (float.IsNaN(_vx)) _vx = W * C.Sub("vanish").R(0.3f, 0.7f); return _vx; }
        set => _vx = value;
    }
    float _vx = float.NaN;

    enum Lay { Clumps, Wind, Furrow, Ripple, Plates, Tussock, Mire }

    static Lay LayOf(GroundKind g) => g switch
    {
        GroundKind.Grass or GroundKind.Meadow or GroundKind.Reeds or GroundKind.Straw => Lay.Wind,
        GroundKind.Soil => Lay.Furrow,
        GroundKind.Sand or GroundKind.Dust or GroundKind.Snow or GroundKind.Ash => Lay.Ripple,
        GroundKind.Ice or GroundKind.Salt or GroundKind.Cobble or GroundKind.Flags or GroundKind.Rock or GroundKind.Lichen => Lay.Plates,
        GroundKind.Heath or GroundKind.Moss or GroundKind.Peat or GroundKind.Leaves => Lay.Tussock,
        GroundKind.Mud => Lay.Mire,
        _ => Lay.Clumps,
    };

    /// <summary>
    /// Fill the ground below the horizon (or from <paramref name="from"/>) where <paramref name="where"/>
    /// says, in the texture of <paramref name="g"/>, as the crop field paints it: a pattern laid in perspective (clumps, wind, furrows,
    /// ripples or plates, by kind) whose marks shrink towards the horizon and converge on
    /// <see cref="Vx"/>, lit hard on one side and dark on the other, so the plain has a structure
    /// the eye can travel into and not one flat tone of noise. <paramref name="streaks"/> lays grass
    /// in lines to the vanishing point instead of tufts: a mown or sown field.
    /// </summary>
    public byte Ground(GroundKind g, float? from = null, Func<float, float, bool> where = null, float bright = 1f, bool streaks = false)
    {
        Pre();
        // In wooded country the first ground laid is the open ground of a place in the trees: the
        // wood closes the horizon behind it, standing in front of whatever relief is far beyond.
        if (CoverOn && !_coverWall && from == null && where == null)
        {
            _coverWall = true;
            if (Cover != Cover.Open && !Treeline) CoverWall();
        }
        var (ramp, l0, y0, p0) = GroundLook(g);
        byte m = M($"ground{g}{C.Mats.Count}", ramp, Edge.None, 3, bg: g is GroundKind.Snow or GroundKind.Salt or GroundKind.Sand ? 1.4f : 1.1f);
        float top = from ?? Horizon;
        float o = R.R(0, 500);
        float vx = Vx, depth = MathF.Max(1, H - Horizon);
        var lay = LayOf(g);
        float yT = MathF.Min(0.95f, y0 * 1.6f + 0.06f);
        var (fl, fy, fp) = Far(1f);
        C.Paint((float x, float y, ref Px p) =>
        {
            if (y < top || (where != null && !where(x, y))) return;
            float dy = MathF.Max(0.35f, y - Horizon);
            float d = Math.Clamp(dy / depth, 0, 1);
            float zf = depth / dy;                       // 1 at the foot, growing to the horizon
            float u = (x - vx) / dy;                     // constant along a line to the vanishing point
            float tex = N.Fbm(o + x * 0.9f, y * 1.3f, 2);
            float wind = 0.75f + 0.35f * MathF.Sin(x * 0.18f / K + y * 0.55f / K + N.Fbm(o + x * 0.05f, y * 0.1f, 3) * 7);
            float lit;                                   // 0 shadow .. 1 lit face
            switch (lay)
            {
                case Lay.Wind:
                {
                    if (streaks)
                    {
                        // Streaks running to the vanishing point, broken into tufts along their length.
                        float f = u * 4.2f + N.Fbm(o + x * 0.06f, y * 0.15f, 2) * 0.5f;
                        float row = f - MathF.Floor(f);
                        float along = N.Value(o + MathF.Floor(f) * 3.1f, zf * 0.9f);
                        lit = (row < 0.55f + (1 - d) * 0.3f ? 0.55f + 0.45f * along : 0.12f) * wind;
                    }
                    else
                    {
                        // Grass: soft swells of it laid in perspective, the light on the top of each,
                        // and the blades as fine upright strokes shrinking to the horizon, the wind
                        // running over all of it in bands. (It was tufts in cells with dark joints
                        // between them, which read as a field of cracked mud.)
                        float swl = N.Fbm(o + u * 2.6f, zf * 1.9f, 3);
                        float rise = swl - N.Fbm(o + u * 2.6f, zf * 1.9f + 0.18f, 3);   // lit where the swell turns to the eye
                        float blade = N.Fbm(o + 40 + u * 26f, zf * 5f, 2);
                        lit = (0.35f + 0.55f * swl + Math.Clamp(rise * 5f, -0.25f, 0.35f)) * (0.55f + 0.6f * blade) * (0.6f + 0.45f * wind);
                    }
                    break;
                }
                case Lay.Mire:
                {
                    // Trodden mud: soft and dark, pocked with hoofmarks, and puddles here and there
                    // catching the sky in streaks across the view; never cracked into plates.
                    float m = N.Fbm(o + u * 2.2f, zf * 1.6f, 3);
                    float pud = Math.Clamp((N.Fbm(o + 90 + u * 1.4f, zf * 1.1f, 3) - 0.58f) * 6f, 0, 1);
                    float prints = N.Fbm(o + 30 + u * 9f, zf * 7f, 2);
                    float glint = pud * (0.5f + 0.5f * MathF.Sin(zf * 9f + N.Fbm(o + x * 0.1f, y * 0.3f, 2) * 3));
                    lit = (0.25f + 0.55f * m) * (0.7f + 0.45f * prints) * (1 - pud * 0.6f) + glint * 0.85f;
                    break;
                }
                case Lay.Tussock:
                {
                    // Heath, moss, peat hags, leaf litter: tussocks rounded and lit on their tops, the
                    // dark wet between them, shrinking in perspective; no polygon joints.
                    float t = N.Fbm(o + u * 3.4f, zf * 2.6f, 3);
                    float top = t - N.Fbm(o + u * 3.4f, zf * 2.6f + 0.2f, 3);
                    float sprig = N.Fbm(o + 70 + u * 18f, zf * 9f, 2);
                    lit = Math.Clamp((t - 0.3f) * 1.8f, 0.05f, 1f) * (0.7f + 0.5f * sprig) + Math.Clamp(top * 4f, -0.2f, 0.3f);
                    break;
                }
                case Lay.Furrow:
                {
                    float f = u * 3.5f + N.Fbm(o + x * 0.04f, y * 0.1f, 2) * 0.4f;
                    float ridge = 0.5f + 0.5f * MathF.Sin(f * MathF.Tau);
                    lit = 0.15f + 0.85f * MathF.Pow(ridge, 1.6f);
                    break;
                }
                case Lay.Ripple:
                {
                    float r = zf * 2.8f + N.Fbm(o + x * 0.05f / K, y * 0.12f, 3) * 1.8f;
                    float f = r - MathF.Floor(r);
                    lit = f < 0.62f ? 0.62f + 0.38f * (f / 0.62f) : 0.42f + 0.2f * (1 - f);
                    break;
                }
                case Lay.Plates:
                {
                    var (d1, d2, id) = N.Voronoi(o + u * 2.4f, zf * 2.1f);
                    float joint = Math.Clamp((d2 - d1) * 5f, 0, 1);
                    lit = (0.2f + 0.8f * joint) * (0.75f + 0.35f * (id % 7) / 7f);
                    break;
                }
                default:
                {
                    var (d1, d2, id) = N.Voronoi(o + u * 2.8f, zf * 2.25f);
                    float edge = Math.Clamp((d2 - d1) * 3f, 0, 1);
                    lit = (0.3f + 0.7f * edge) * (0.7f + 0.5f * N.Fbm(o + x * 0.12f, y * 0.4f, 3)) * (0.85f + 0.3f * (id % 5) / 5f);
                    break;
                }
            }
            float swell = N.Fbm(o * 0.7f + x * 0.03f / K, y * 0.22f / K + o, 2);
            float lum = 1.55f * l0 * bright * (0.08f + 0.95f * lit) * (0.85f + 0.25f * tex) * (0.65f + 0.5f * d) * (0.85f + 0.3f * swell);
            lum = lum * (0.3f + 0.7f * Li.K) + 0.03f;
            float haze = MathF.Pow(1 - d, 4) * 0.45f;
            var (ty, tp) = Li.Tint(yT * (0.6f + 0.4f * lit), p0);
            p.M = m;
            p.L = lum + (fl * 0.8f - lum) * haze;
            p.Y = ty + (fy - ty) * haze;
            p.P = tp + (fp - tp) * haze;
        }, 0, top, W, H);
        return m;
    }

    /// <summary>Grass blades, reeds, flowers, stones: glyphs scattered over the ground, denser near.</summary>
    public void Scatter(string glyphs, float density, float l, float y = 0, float p = 0, float d0 = 0.15f, float d1 = 1f, Func<float, float, bool> where = null, string tag = "scatter")
    {
        var r = C.Sub(tag + glyphs);
        int y0 = (int)YAt(d0), y1 = (int)YAt(d1);
        for (int cy = y0; cy < H && cy <= y1; cy++)
            for (int cx = 0; cx < W; cx++)
            {
                float d = DepthAt(cy + 0.5f);
                if (!r.Chance(density * (0.3f + d))) continue;
                if (where != null && !where(cx + 0.5f, cy + 0.5f)) continue;
                char ch = glyphs[r.I(0, glyphs.Length)];
                var (ty, tp) = Li.Tint(y, p);
                C.Stamp(cx, cy, ch, (l * (0.6f + 0.5f * d)) * Li.K + 0.08f, ty, tp);
            }
    }

    // ── Water ──

    /// <summary>
    /// Water wherever <paramref name="where"/> says below the horizon: horizontal swell that widens
    /// towards the viewer and the day's light broken on it.
    /// </summary>
    public byte Water(Func<float, float, bool> where, float calm = 0.5f, float dark = 0f, float? from = null, bool frozen = false)
    {
        Pre();
        byte m = M($"water{C.Mats.Count}", frozen ? Ramps.Ice : Ramps.Water, Edge.Contour, 4, bg: 1.3f);
        var (sl, sy, sp) = Far(0.95f);
        float o = R.R(0, 100);
        float top = from ?? Horizon;
        C.Paint((float x, float y, ref Px p) =>
        {
            if (y < top || !where(x, y)) return;
            float d = DepthAt(y);
            float z = 1 / (d + 0.08f);
            float wave = N.Fbm(o + x * 0.07f * z * 0.3f, y * 1.1f * z * 0.25f * (1.5f - calm), 4);
            float l = sl * (0.5f + 0.3f * (1 - d)) * (0.55f + 0.8f * wave) * (1 - dark * 0.6f);
            float yy = sy * 0.6f, pp = MathF.Max(sp, 0.3f);
            float dx = MathF.Abs(x - Sun.x) / (Sun.r * (1.2f + d * 2.5f));
            if (dx < 1 && wave > 0.45f - calm * 0.1f && Sun.x > -50)
            {
                float k = (1 - dx) * (wave - 0.4f) * 3;
                l = MathF.Min(1, l + MathF.Max(0, k) * 0.9f);
                if (Li.Dark) pp = MathF.Max(pp, 0.45f); else yy = MathF.Max(yy, k);
            }
            if (frozen) { l = 0.35f + 0.45f * l + 0.2f * Li.K; pp = MathF.Max(pp, 0.25f); }
            p.M = m; p.L = l; p.Y = yy; p.P = pp;
        }, 0, top, W, H);
        return m;
    }

    /// <summary>A river winding from the horizon at fx to the foot at nx. Returns the test of being in it.</summary>
    public Func<float, float, bool> River(float fx, float nx, float farW, float nearW, float wiggle = 4f)
    {
        float o = R.R(0, 100);
        float Cx(float y)
        {
            float d = DepthAt(y);
            return fx + (nx - fx) * d * d + (N.Fbm(o + d * 2.5f, 1, 2) - 0.5f) * wiggle * K * (0.3f + d);
        }
        return (x, y) =>
        {
            if (y < Horizon) return false;
            float d = DepthAt(y);
            float w = (farW + (nearW - farW) * d * d) * K * 0.5f;
            return MathF.Abs(x - Cx(y)) < w;
        };
    }

    /// <summary>A pond: an ellipse lying on the ground at depth d.</summary>
    public Func<float, float, bool> Pond(float cx, float d, float rx, float ragged = 0.2f)
    {
        float cy = YAt(d), ry = rx * (0.12f + 0.35f * d) * K, rxx = rx * K;
        float o = R.R(0, 100);
        return (x, y) =>
        {
            float u = (x - cx) / rxx, v = (y - cy) / ry;
            return u * u + v * v < 1 + (N.Fbm(o + x * 0.2f, y * 0.4f, 2) - 0.5f) * ragged * 2;
        };
    }

    /// <summary>A shore line: water beyond (above) a ragged edge at depth d, sloping across.</summary>
    public Func<float, float, bool> Sea(float d, float slope = 0f, float rag = 1.5f)
    {
        float o = R.R(0, 100);
        return (x, y) => y < YAt(d) + slope * (x - W / 2f) / W * (H - Horizon) + (N.Fbm(o + x * 0.12f, 3, 3) - 0.5f) * rag * 2 * K;
    }

    // ── Things on the ground ──

    /// <summary>A tree of <paramref name="kind"/> standing at (x, depth d), <paramref name="size"/> about 1.</summary>
    public void Tree(TreeKind kind, float x, float d, float size = 1f, float shadow = 0f)
    {
        Pre();
        float s = Scale(d) * size;
        float baseY = YAt(d);
        float dk = (0.55f + 0.45f * (1 - d)) * Li.K * (1 - shadow) * 1.45f;   // far trees paler, near darker
        var (fy, fp) = Li.Tint(0.15f, Li.Dark ? 0.5f : 0.05f);
        byte bark = M($"bark{C.Mats.Count}", Ramps.Bark, Edge.Contour, 6 + (int)(d * 4));
        byte leaf = M($"leaf{C.Mats.Count}", kind is TreeKind.Conifer or TreeKind.Krumm ? Ramps.Needles : Ramps.Foliage, Edge.Contour, 7 + (int)(d * 4), bg: 1.2f);
        float lx = -0.5f, ly = -0.8f;
        if (Sun.x > x) lx = 0.5f;

        void Blob(float cx, float cy, float rx, float ry, float lit)
        {
            float o = cx * 3.1f + cy;
            C.Paint((float px, float py, ref Px p) =>
            {
                float u = (px - cx) / rx, v = (py - cy) / ry;
                float d2 = u * u + v * v;
                float lumpy = 1 + (N.Value(o + px * 1.3f / K, py * 1.3f / K) - 0.5f) * 0.5f;
                if (d2 > lumpy) return;
                float nz = MathF.Sqrt(MathF.Max(0, 1 - d2));
                float l = Math.Clamp((u * lx + v * ly) * 0.6f + nz * 0.5f, 0, 1);   // lit from above and the day's side
                p.M = leaf; p.L = 0.04f + lit * dk * (0.22f + 0.78f * l) * (0.85f + 0.3f * N.Value(px * 2.1f, py * 2.1f));
                p.Y = fy * l; p.P = fp;
            }, cx - rx - 1, cy - ry - 1, cx + rx + 1, cy + ry + 1);
        }
        void Trunk(float x0, float y0, float x1, float y1, float w) =>
            C.Line(bark, x0, y0, x1, y1, MathF.Max(0.45f, w), 0.18f * dk + 0.05f, fy * 0.5f, fp);

        switch (kind)
        {
            case TreeKind.Broadleaf:
            case TreeKind.Fig:
            case TreeKind.Alder:
            {
                float h = 9 * s, r = 4.2f * s;
                Trunk(x, baseY, x + 0.3f * s, baseY - h * 0.6f, 1.1f * s);
                if (kind == TreeKind.Fig) for (int i = -2; i <= 2; i++) Trunk(x + i * 0.9f * s, baseY, x + i * 0.3f * s, baseY - h * 0.45f, 0.5f * s);
                int blobs = 4 + (int)(s * 2);
                for (int i = 0; i < blobs; i++)
                    Blob(x + R.R(-r, r) * 0.8f, baseY - h * 0.7f + R.R(-r, r) * 0.5f, r * R.R(0.5f, 0.8f), r * R.R(0.4f, 0.6f), 1f);
                break;
            }
            case TreeKind.Birch:
            {
                float h = 10 * s;
                byte pale = M($"birch{C.Mats.Count}", new[] { " ", ".", ":", "|", "‖", "│" }, Edge.Contour, 6);
                C.Line(pale, x, baseY, x + 0.2f * s, baseY - h, MathF.Max(0.45f, 0.7f * s), 0.6f * dk + 0.08f);
                for (int i = 0; i < 3; i++) C.Stamp((int)x, (int)(baseY - h * R.R(0.1f, 0.6f)), '-', 0.1f);
                for (int i = 0; i < 4; i++) Blob(x + R.R(-2, 2) * s, baseY - h * R.R(0.6f, 0.95f), 2.2f * s, 1.8f * s, 0.9f);
                break;
            }
            case TreeKind.Willow:
            {
                float h = 8 * s, r = 5 * s;
                Trunk(x, baseY, x, baseY - h * 0.55f, 1.2f * s);
                Blob(x, baseY - h * 0.75f, r, r * 0.45f, 1f);
                byte frond = M($"frond{C.Mats.Count}", new[] { "." }, Edge.Linear, 8);
                for (int i = 0; i < 10; i++)
                {
                    float fx = x + R.R(-r, r);
                    C.Line(frond, fx, baseY - h * 0.75f, fx + R.R(-0.6f, 0.6f), baseY - R.R(0.5f, h * 0.3f), MathF.Max(0.35f, 0.3f * s), 0.35f * dk + 0.05f, fy, fp);
                }
                break;
            }
            case TreeKind.Conifer:
            case TreeKind.Krumm:
            {
                float h = (kind == TreeKind.Krumm ? 4 : 12) * s, r = (kind == TreeKind.Krumm ? 3.5f : 3f) * s;
                float lean = kind == TreeKind.Krumm ? R.R(1.5f, 3f) * s : 0;
                Trunk(x, baseY, x, baseY - h * 0.2f, 0.8f * s);
                C.Paint((float px, float py, ref Px p) =>
                {
                    float t = (py - (baseY - h)) / (h * 0.9f);
                    if (t < 0 || t > 1) return;
                    float tier = t * 4 - MathF.Floor(t * 4);
                    float half = r * (0.15f + 0.85f * t) * (0.65f + 0.35f * tier);
                    float cx = x + lean * (1 - t);
                    if (MathF.Abs(px - cx) > half) return;
                    float side = (px - cx) / half;
                    float l = Math.Clamp(0.55f + side * lx * 0.5f + 0.25f * tier, 0, 1);
                    p.M = leaf; p.L = 0.04f + dk * (0.25f + 0.6f * l); p.Y = fy * l; p.P = fp;
                }, x - r - 3, baseY - h - 1, x + r + 3 + lean, baseY);
                break;
            }
            case TreeKind.Palm:
            {
                float h = 11 * s, bend = R.R(-3, 3) * s;
                C.Curve(bark, x, baseY, x + bend * 0.2f, baseY - h * 0.5f, x + bend, baseY - h, 0.9f * s, 0.6f * s, 0.25f * dk + 0.05f, fy * 0.5f, fp);
                byte frond = M($"frond{C.Mats.Count}", new[] { "." }, Edge.Linear, 9);
                float tx = x + bend, ty = baseY - h;
                for (int i = 0; i < 7; i++)
                {
                    float a = -MathF.PI + i * MathF.PI / 6 + R.R(-0.2f, 0.2f);
                    float len = R.R(4, 6) * s;
                    float ex = tx + MathF.Cos(a) * len, ey = ty + MathF.Sin(a) * len * 0.4f + len * 0.45f;
                    C.Curve(frond, tx, ty, tx + MathF.Cos(a) * len * 0.6f, ty - 1.2f * s, ex, ey, 0.8f * s, 0.3f * s, 0.32f * dk + 0.06f, fy, fp);
                }
                break;
            }
            case TreeKind.Acacia:
            {
                // A flat crown, but a crown: a thin plate on a short trunk read as a mushroom.
                float h = 10 * s, r = 6 * s;
                Trunk(x, baseY, x - 0.8f * s, baseY - h * 0.6f, 1f * s);
                Trunk(x - 0.8f * s, baseY - h * 0.6f, x - 2.8f * s, baseY - h * 0.88f, 0.6f * s);
                Trunk(x - 0.8f * s, baseY - h * 0.6f, x + 2.2f * s, baseY - h * 0.9f, 0.6f * s);
                Blob(x, baseY - h * 0.95f, r, r * 0.32f, 1f);
                break;
            }
            case TreeKind.Dead:
            case TreeKind.Stump:
            {
                float h = (kind == TreeKind.Stump ? 2.2f : 9) * s;
                Trunk(x, baseY, x, baseY - h, 1f * s);
                if (kind == TreeKind.Dead)
                    for (int i = 0; i < 5; i++)
                    {
                        float by = baseY - h * R.R(0.4f, 0.95f), dir = R.Chance(0.5f) ? 1 : -1;
                        float bx = x + dir * R.R(1.5f, 4f) * s, ey = by - R.R(1, 3) * s;
                        Trunk(x, by, bx, ey, 0.5f * s);
                        Trunk(bx, ey, bx + dir * R.R(0.5f, 1.5f) * s, ey - R.R(0.5f, 1.5f) * s, 0.4f * s);
                    }
                else C.Stamp((int)x, (int)(baseY - h), '=', 0.4f * dk + 0.1f, 0.4f);
                break;
            }
            case TreeKind.Shrub:
            {
                float r = 2.6f * s;
                for (int i = 0; i < 3; i++) Blob(x + R.R(-r, r) * 0.6f, baseY - r * 0.4f, r * R.R(0.6f, 0.9f), r * 0.45f, 0.85f);
                break;
            }
        }
    }

    /// <summary>
    /// Plant <paramref name="n"/> trees between depths d0 and d1, far ones first. Where x is drawn
    /// from: anywhere, or kept away from a band (<paramref name="avoid"/>, an x and a half width).
    /// </summary>
    public void Trees(TreeKind kind, int n, float d0, float d1, float size = 1f, (float x, float w)? avoid = null, float x0 = -2, float x1 = float.NaN)
    {
        Pre();
        if (float.IsNaN(x1)) x1 = W + 2;
        var spots = new List<(float x, float d)>();
        for (int i = 0; i < n; i++)
        {
            float d = R.R(d0, d1), x = R.R(x0, x1);
            if (avoid is { } a && MathF.Abs(x - a.x) < a.w * (0.3f + d)) continue;
            spots.Add((x, d));
        }
        foreach (var (x, d) in spots.OrderBy(s => s.d)) Tree(kind, x, d, size * R.R(0.8f, 1.2f));
    }

    /// <summary>A rock or boulder at (x, d): a lit lump with a crack or two.</summary>
    public void Boulder(float x, float d, float size = 1f, bool snowCap = false, float y = 0, float p = 0.05f)
    {
        Pre();
        float s = Scale(d) * size, rx = 3f * s, ry = 2f * s, cy = YAt(d) - ry * 0.6f;
        byte m = M($"boulder{C.Mats.Count}", Ramps.Rock, Edge.Contour, 6 + (int)(d * 4));
        float lx = Sun.x > x ? 0.6f : -0.6f;
        float o = R.R(0, 100);
        var (ty, tp) = Li.Tint(y, p);
        C.Paint((float px, float py, ref Px pp) =>
        {
            float u = (px - x) / rx, v = (py - cy) / ry;
            float d2 = u * u + v * v * (v > 0 ? 2.5f : 1f);
            if (d2 > 1 + (N.Fbm(o + px * 0.5f, py * 0.5f, 2) - 0.5f) * 0.6f) return;
            float nz = MathF.Sqrt(MathF.Max(0, 1 - d2));
            float l = Math.Clamp(u * lx - v * 0.6f + nz * 0.4f, 0, 1);
            pp.M = m; pp.L = (0.3f + 0.75f * l) * Li.K * (0.7f + 0.3f * N.Fbm(px, py, 2)) + 0.03f; pp.Y = ty; pp.P = tp;
            if (snowCap && v < -0.3f) { pp.L = MathF.Min(1, pp.L + 0.45f * Li.K); pp.P = MathF.Max(pp.P, 0.15f); }
        }, x - rx - 1, cy - ry - 1, x + rx + 1, cy + ry + 1);
    }

    public void Boulders(int n, float d0, float d1, float size = 1f, bool snow = false)
    {
        var spots = Enumerable.Range(0, n).Select(_ => (x: R.R(-2, W + 2), d: R.R(d0, d1))).OrderBy(s => s.d).ToList();
        foreach (var (x, d) in spots) Boulder(x, d, size * R.R(0.6f, 1.3f), snow);
    }

    /// <summary>
    /// A butte or mesa standing on the ground at (x, d): sheer banded sides under a flat (or broken)
    /// top, a skirt of talus at its foot, lit on the side the light is. <paramref name="width"/> and
    /// <paramref name="height"/> are in cells at the foreground scale.
    /// </summary>
    public void Butte(float x, float d, float width, float height, bool strata = true, float broken = 0f, float y = 0.3f, float p = 0.05f)
    {
        Pre();
        float s = Scale(d), w = width * s, h = height * s, b = YAt(d);
        byte face = M($"butte{C.Mats.Count}", strata ? Sky.StrataRamp : Ramps.Rock, Edge.Contour, 6 + (int)(d * 4), bg: 1.2f);
        float o = R.R(0, 100), lean = R.R(-0.12f, 0.12f);
        float lx = Sun.x > x ? 1 : -1;
        var (ty, tp) = Li.Tint(y, p);
        C.Paint((float px, float py, ref Px pp) =>
        {
            float t = (b - py) / h;                       // 0 at the foot, 1 at the top
            if (t < 0) return;
            float talus = MathF.Max(0, 0.32f - t) * 1.6f;     // the skirt widens to the foot
            float half = w * 0.5f * (1 + talus) + (N.Fbm(o + py * 0.5f, 1, 2) - 0.5f) * 1.4f * s;
            float cx = x + lean * t * h;
            float u = (px - cx) / half;
            if (MathF.Abs(u) > 1) return;
            float topY = 1 - broken * MathF.Max(0, N.Fbm(o + px * 0.25f / K, 7, 2) - 0.35f) * 1.6f;
            if (t > topY) return;
            float side = Math.Clamp(0.5f + u * lx * 0.55f, 0, 1);
            float band = strata ? 0.8f + 0.25f * MathF.Sin(py * 1.6f + N.Fbm(px * 0.1f, py * 0.1f, 2) * 2) : 1;
            float lum = (0.36f + 0.55f * side) * band * (0.8f + 0.3f * N.Fbm(px * 0.6f, py * 0.6f, 2));
            if (t < 0.32f) lum *= 0.85f;                   // the talus in the face's shadow
            if (topY - t < 0.06f) lum += 0.15f;           // the lit rim of the top
            pp.M = face; pp.L = lum * Li.K + 0.04f; pp.Y = ty; pp.P = tp;
        }, x - w - 2, b - h - 1, x + w + 2, b + 0.5f);
    }

    /// <summary>A hoodoo, a stack or a pillar of rock at (x, d): a column narrowing to a cap.</summary>
    public void Spire(float x, float d, float width, float height, bool cap = true)
    {
        Pre();
        float s = Scale(d), w = width * s, h = height * s, b = YAt(d);
        byte m = M($"spire{C.Mats.Count}", Sky.StrataRamp, Edge.Contour, 6 + (int)(d * 4));
        float o = R.R(0, 100), lx = Sun.x > x ? 1 : -1;
        var (ty, tp) = Li.Tint(0.3f, 0.05f);
        C.Paint((float px, float py, ref Px pp) =>
        {
            float t = (b - py) / h;
            if (t < 0 || t > 1) return;
            float hw = w * 0.5f * (1.15f - 0.55f * t + 0.25f * MathF.Sin(t * 9 + o)) ;
            if (cap && t > 0.82f) hw = w * 0.5f * 1.1f * MathF.Sqrt(MathF.Max(0, 1 - (t - 0.91f) * (t - 0.91f) * 120));
            float u = (px - x) / MathF.Max(0.4f, hw);
            if (MathF.Abs(u) > 1) return;
            float lum = (0.22f + 0.6f * Math.Clamp(0.5f + u * lx * 0.6f, 0, 1)) * (0.8f + 0.25f * MathF.Sin(py * 1.8f));
            pp.M = m; pp.L = lum * Li.K + 0.04f; pp.Y = ty; pp.P = tp;
        }, x - w - 2, b - h - 1, x + w + 2, b + 0.5f);
    }

    /// <summary>A cairn at (x, d): flat stones piled into a cone, the top one smallest.</summary>
    /// <summary>Jumbled blocks of ice or rock: every block its own facet and tone, dark joints between,
    /// bigger towards the viewer. For seracs, pressure ridges, block fields. top(x) bounds them above.</summary>
    public void Blocks(Func<float, float> top, float bottom, float size, bool ice, float bright = 1f)
    {
        Pre();
        byte[] mats = { M($"blocksA{C.Mats.Count}", ice ? Ramps.Ice : Ramps.Rock, Edge.Contour, 8, bg: 1.3f),
                        M($"blocksB{C.Mats.Count}", ice ? Ramps.Snow : Ramps.Rock, Edge.Contour, 8, bg: 1.3f) };
        float o = R.R(0, 100);
        bool sunLeft = Sun.x < W / 2;
        C.Paint((float x, float y, ref Px p) =>
        {
            float t = top(x);
            if (y < t || y > bottom) return;
            float s = size * Scale(DepthAt(y)) + 0.6f;
            var (d1, d2, id) = N.Voronoi(o + x / (1.6f * s), y / s);
            var (e1, _, _) = N.Voronoi(o + (x + (sunLeft ? -0.4f : 0.4f)) / (1.6f * s), (y - 0.3f) / s);
            float face = 0.35f + 0.65f * (((id >> 5) & 0xFF) / 255f);
            float lit = Math.Clamp(0.5f + (d1 - e1) * 6, 0, 1);             // the side towards the light
            float joint = Math.Clamp((d2 - d1) * 5, 0, 1);
            float crest = y - t < 0.7f ? 0.25f : 0;
            p.M = mats[id & 1];
            p.L = MathF.Min(1, (0.08f + (ice ? 1.35f : 1f) * bright * Li.K * (face * 0.5f + lit * 0.45f + crest)) * (0.3f + 0.7f * joint));
            (p.Y, p.P) = Li.Tint(ice ? 0.02f : 0.1f, ice ? 0.3f : 0.08f);
        }, 0, 0, W, bottom + 0.5f);
    }

    /// <summary>An iceberg standing in the sea at depth d: a table with sheer walls, or a broken pinnacle;
    /// its sunward face bright, the other blue-shadowed, its image under it in the water.</summary>
    public void Berg(float x, float d, float width, float height, bool tabular)
    {
        Pre();
        float s = Scale(d), hw = width * s / 2, h = height * s, b = YAt(d), o = R.R(0, 100);
        byte m = M($"berg{C.Mats.Count}", Ramps.Snow, Edge.Contour, 10, bg: 1.5f);
        Func<float, float> top = px =>
        {
            float u = (px - x) / hw;
            if (MathF.Abs(u) >= 1) return b + 1;
            float n = N.Fbm(o + px * 0.25f / K, 1, 3);
            return tabular
                ? b - h * Math.Clamp((1 - MathF.Abs(u)) * 7, 0, 1) * (0.85f + 0.15f * n)
                : b - h * MathF.Pow(1 - MathF.Abs(u), 0.8f) * (0.55f + 0.6f * N.Ridged(o + px * 0.18f / K, 2, 3));
        };
        bool sunLeft = Sun.x < x;
        C.Paint((float px, float py, ref Px p) =>
        {
            float t = top(px);
            float u = (px - x) / hw;
            if (py >= t && py <= b)
            {
                float side = sunLeft ? -u : u;
                float slope = Math.Clamp((top(px - 0.5f) - top(px + 0.5f)) * (sunLeft ? -1 : 1) * 0.8f, -1, 1);
                float lum = 0.78f + 0.18f * side + 0.1f * slope + 0.1f * N.Fbm(px * 0.5f, py * 0.3f, 2);
                if (py - t < 0.6f) lum += 0.2f;
                p.M = m; p.L = MathF.Min(1, lum * (0.3f + 0.85f * Li.K) + 0.08f);
                p.Y = Li.Y * 0.3f; p.P = MathF.Max(Li.P, 0.2f + 0.25f * MathF.Max(0, -side));
            }
            else if (py > b && py < b + (b - t) * 0.6f && t < b)
            {
                // the reflection, broken by the swell
                float wob = N.Fbm(px * 0.3f, py * 1.5f + o, 2);
                if (wob < 0.4f) return;
                p.L = MathF.Max(p.L, (0.25f + 0.2f * wob) * (0.4f + 0.6f * Li.K)); p.P = MathF.Max(p.P, 0.3f);
            }
        }, x - hw - 1, b - h * 1.3f - 1, x + hw + 1, b + h);
    }

    public void Cairn(float x, float d, float size = 1f)
    {
        Pre();
        float s = Scale(d) * size, b = YAt(d);
        byte m = M($"cairn{C.Mats.Count}", Ramps.Rock, Edge.Contour, 7 + (int)(d * 4));
        float lx = Sun.x > x ? 1 : -1;
        int n = 5;
        float y = b;
        for (int i = 0; i < n; i++)
        {
            float rx = (2.6f - i * 0.42f) * s, ry = 0.55f * s, cx = x + R.R(-0.3f, 0.3f) * s, cy = y - ry;
            C.Paint((float px, float py, ref Px p) =>
            {
                float u = (px - cx) / rx, v = (py - cy) / ry;
                if (u * u + v * v > 1) return;
                p.M = m; p.L = (0.22f + 0.55f * Math.Clamp(0.5f + u * lx * 0.5f - v * 0.3f, 0, 1)) * Li.K + 0.04f;
                (p.Y, p.P) = Li.Tint(0.05f, 0.08f);
            }, cx - rx - 1, cy - ry - 1, cx + rx + 1, cy + ry + 1);
            y -= ry * 1.5f;
        }
    }

    /// <summary>A standing stone at (x, d).</summary>
    public void Menhir(float x, float d, float size = 1f)
    {
        Pre();
        float s = Scale(d) * size, h = 6 * s, w = 1.4f * s, b = YAt(d);
        byte m = M($"menhir{C.Mats.Count}", Ramps.Rock, Edge.Contour, 7 + (int)(d * 4));
        float lean = R.R(-0.15f, 0.15f);
        C.Paint((float px, float py, ref Px p) =>
        {
            float t = (b - py) / h;
            if (t < 0 || t > 1) return;
            float cx = x + lean * t * h, hw = w * (1 - 0.35f * t * t);
            float u = (px - cx) / hw;
            if (MathF.Abs(u) > 1) return;
            p.M = m; p.L = (0.16f + 0.6f * (Sun.x > x ? 1 + u : 1 - u) * 0.5f + 0.15f * N.Fbm(px, py * 0.5f, 2)) * Li.K + 0.03f;
            (p.Y, p.P) = Li.Tint(0.05f, 0.08f);
        }, x - w - 3, b - h - 1, x + w + 3, b + 0.3f);
    }

    /// <summary>A mound rising from the ground at (x, d): a barrow, a pingo, a termite hill, a kopje.</summary>
    public void Mound(float x, float d, float width, float height, GroundKind g, float pointed = 0f)
    {
        Pre();
        var (ramp, l0, y0, p0) = GroundLook(g);
        float s = Scale(d), w = width * s, h = height * s, b = YAt(d);
        byte m = M($"mound{C.Mats.Count}", ramp, Edge.Contour, 6 + (int)(d * 4));
        float lx = Sun.x > x ? 1 : -1;
        C.Paint((float px, float py, ref Px p) =>
        {
            float u = (px - x) / w;
            if (MathF.Abs(u) > 1) return;
            float prof = pointed > 0 ? MathF.Pow(1 - MathF.Abs(u), 1 + pointed) : MathF.Sqrt(1 - u * u);
            float top = b - h * prof;
            if (py < top || py > b) return;
            float lit = Math.Clamp(0.5f + u * lx * 0.6f + (py - top < 0.8f ? 0.25f : 0), 0, 1);
            float foot = 1 - 0.35f * Math.Clamp((py - (b - h * 0.25f)) / MathF.Max(0.5f, h * 0.25f), 0, 1);
            p.M = m; p.L = l0 * (0.5f + 1.1f * lit) * foot * (0.8f + 0.3f * N.Fbm(px * 0.5f, py * 0.5f, 2)) * Li.K + 0.04f;
            (p.Y, p.P) = Li.Tint(y0, p0);
        }, x - w - 1, b - h - 1, x + w + 1, b + 0.5f);
    }

    /// <summary>
    /// A dune standing on the ground at (x, d): a long windward slope rising to a sharp crest, the
    /// day on it, and a short slip face falling steeply from the crest into shade. Its crest is not
    /// level but runs a little up and down, and its foot spreads into the sand.
    /// </summary>
    public void Dune(float x, float d, float width, float height)
    {
        var (ramp, l0, y0, p0) = GroundLook(GroundKind.Sand);
        float s = Scale(d), w = width * s, h = height * s, b = YAt(d);
        byte lit = M($"dune{C.Mats.Count}", ramp, Edge.None, 6 + (int)(d * 4), bg: 1.4f);
        byte shade = M($"duneShade{C.Mats.Count}", Ramps.Dark, Edge.None, 6 + (int)(d * 4), bg: 1.2f);
        float side = Sun.x < -50 ? 1 : Sun.x > x ? 1 : -1;
        float c = -0.38f * side;                       // the crest, towards the shade's side
        float o = x * 0.37f + d * 11;
        var (fl, fy, fp) = Far(0.95f);
        float haze = MathF.Pow(1 - Math.Clamp(d, 0, 1), 3) * 0.45f;
        C.Paint((float px, float py, ref Px p) =>
        {
            float u = (px - x) / w;
            if (MathF.Abs(u) > 1) return;
            bool back = (u - c) * side >= 0;            // the profile's side of the crest
            float t = Math.Clamp(back ? (u - c) / (side - c) : (u - c) / (-side - c), 0, 1);   // 0 at the crest, 1 at the foot
            float prof = back ? 1 - MathF.Pow(t, 0.75f) * (0.4f + 0.6f * t) : 1 - MathF.Pow(t, 0.85f);
            float crestH = h * (0.85f + 0.3f * N.Fbm(o + px * 0.08f / K, 3, 2));
            float top = b - crestH * MathF.Max(0, prof);
            if (py < top || py > b) return;
            float below = (py - top) / MathF.Max(0.5f, b - top);
            // the crest line runs down towards us, so the slip face narrows to its foot: a triangle
            float below0 = Math.Clamp((py - (b - h)) / MathF.Max(0.5f, h), 0, 1);
            float ub = c + (-side - c) * below0 * 0.7f;
            bool windward = (u - ub) * side >= 0;
            float l, ty, tp;
            if (windward)
            {
                // lit, brightest high on the slope, rippled across by the wind
                float rip = 0.88f + 0.24f * MathF.Pow(0.5f + 0.5f * MathF.Sin((py * 1.6f + px * 0.35f * side) / K + N.Fbm(o + px * 0.2f, py * 0.3f, 2) * 3), 3);
                l = l0 * (1.15f - 0.4f * below) * rip + (py - top < 0.9f * K ? 0.3f : 0);
                (ty, tp) = Li.Tint(MathF.Min(1, y0 * 1.45f), p0);
                p.M = lit;
            }
            else
            {
                l = l0 * (0.28f + 0.18f * below);
                (ty, tp) = Li.Tint(y0 * 0.35f, p0 + 0.2f);
                p.M = shade;
            }
            l = l * (0.3f + 0.7f * Li.K) + 0.03f;
            p.L = l + (fl * 0.8f - l) * haze;
            p.Y = ty + (fy - ty) * haze; p.P = tp + (fp - tp) * haze;
        }, x - w - 1, b - h * 1.2f - 1, x + w + 1, b + 0.5f);
    }

    // ── Wooded country ──

    /// <summary>The wood round a place in the trees, closing its horizon: lower and rounder in a
    /// temperate wood, taller and denser in the jungle.</summary>
    void CoverWall()
    {
        var r = C.Sub("cover-wall");
        bool jungle = Cover == Cover.Jungle;
        bool pine = !jungle && r.Chance(0.25f);
        WoodsColdKit.WoodWall(this, jungle ? r.R(11, 15) : r.R(7, 10), pine, crown: jungle ? 1.35f : 1f, bright: 0.9f);
    }

    /// <summary>
    /// Trees standing at the sides of a view in wooded country, near and in the middle distance,
    /// with undergrowth at their feet — and in the jungle hanging lianas, big-leaved growth and more
    /// of everything. Not where the view is already among trees, and never standing in water. Called
    /// once the place itself is painted: they frame it, at its edges.
    /// </summary>
    public void CoverFrame()
    {
        if (!CoverOn || Cover == Cover.Open || UnderTrees) return;
        var r = C.Sub("cover-frame");
        bool jungle = Cover == Cover.Jungle;
        bool Wet(float x, float d)
        {
            ref var p = ref C.At(Math.Clamp(x, 0, W - 0.01f), Math.Clamp(YAt(d), 0, H - 0.01f));
            var ramp = C.Mats[p.M].Ramp;
            return ramp == Ramps.Water || ramp == Ramps.Ice;
        }
        TreeKind Kind() => jungle ? r.Pick(TreeKind.Fig, TreeKind.Fig, TreeKind.Broadleaf, TreeKind.Palm)
                                  : r.Pick(TreeKind.Broadleaf, TreeKind.Broadleaf, TreeKind.Broadleaf, TreeKind.Conifer, TreeKind.Birch);
        var trees = new List<(TreeKind k, float x, float d, float s)>();
        for (int side = -1; side <= 1; side += 2)
        {
            int near = (jungle ? 2 : 1) + r.I(0, 2), mid = (jungle ? 3 : 2) + r.I(0, 2);
            for (int i = 0; i < near; i++)
            {
                float f = r.R(-0.07f, jungle ? 0.12f : 0.09f);
                trees.Add((Kind(), side < 0 ? W * f : W * (1 - f), r.R(0.72f, 1.02f), r.R(1.6f, 2.3f) * (jungle ? 1.15f : 1f)));
            }
            for (int i = 0; i < mid; i++)
            {
                float f = r.R(0f, 0.26f);
                trees.Add((Kind(), side < 0 ? W * f : W * (1 - f), r.R(0.1f, 0.4f), r.R(1.4f, 2f)));
            }
        }
        foreach (var (k, x, d, s) in trees.OrderBy(t => t.d))
        {
            if (Wet(x, MathF.Min(d, 0.999f))) continue;
            // the near ones dark against the lit view, as the frame of a painted landscape is
            Tree(k, x, MathF.Min(d, 1.02f), s, d > 0.6f ? 0.62f : 0.5f);
        }
        Func<float, float, bool> sides = (x, y) => (x < W * 0.2f || x > W * 0.8f) && !(C.Mats[C.At(x, y).M].Ramp is var rp && (rp == Ramps.Water || rp == Ramps.Ice));
        Scatter(jungle ? "ψΨʷ\"" : "ψʷ\"'", jungle ? 0.45f : 0.3f, 0.5f, 0.25f, 0, 0.55f, 1f, sides, tag: "cover-under");
        if (!jungle) return;
        // lianas hanging from the crowns over the sides of the view
        byte vine = M("cover-liana", new[] { "." }, Edge.Linear, 12);
        var (vy, vp) = Li.Tint(0.2f, Li.Dark ? 0.5f : 0.05f);
        int n = r.I(5, 9);
        for (int i = 0; i < n; i++)
        {
            float f = r.R(0f, 0.22f), x = r.Chance(0.5f) ? W * f : W * (1 - f);
            float len = H * r.R(0.18f, 0.5f), sway = r.R(-2, 2) * K;
            C.Curve(vine, x, -1, x + sway * 0.6f, len * 0.5f, x + sway, len, MathF.Max(0.35f, 0.45f * K), 0.3f * K, 0.12f + 0.12f * Li.K, vy, vp);
        }
    }

    /// <summary>A building in the landscape: a hut, a shieling, a ruin, a barn, a mill.</summary>
    public void Hut(float x, float d, float width = 6, float height = 4, bool lit = false, bool ruined = false, bool thatch = true)
    {
        Pre();
        float s = Scale(d), w = width * s, h = height * s, b = YAt(d), roofH = h * 0.7f;
        byte wall = M($"hut{C.Mats.Count}", Ramps.Stone, Edge.Contour, 6 + (int)(d * 4));
        byte roof = M($"roof{C.Mats.Count}", thatch ? Ramps.Thatch : Ramps.Tile, Edge.Contour, 7 + (int)(d * 4));
        float o = R.R(0, 100);
        C.Paint((float px, float py, ref Px p) =>
        {
            if (px < x - w / 2 || px > x + w / 2 || py > b) return;
            float ry = b - h;
            float gable = ry - roofH * (1 - MathF.Abs(px - x) / (w / 2 + 0.6f * s));
            if (ruined)
            {
                float broken = b - h * (0.4f + 0.7f * N.Fbm(o + px * 0.4f, 1, 2));
                if (py < broken) return;
                p.M = wall; p.L = (0.26f + 0.36f * N.Fbm(px, py, 2)) * Li.K + 0.03f; (p.Y, p.P) = Li.Tint(0.05f, 0.1f);
                return;
            }
            if (py < gable) return;
            if (py < ry) { p.M = roof; p.L = (0.22f + 0.32f * (Sun.x > px ? 0.8f : 0.45f)) * Li.K + 0.03f; (p.Y, p.P) = Li.Tint(0.35f, 0.08f); return; }
            p.M = wall; p.L = (0.3f + 0.4f * (Sun.x > x ? 1 : 0.6f) * N.Fbm(px * 0.6f, py, 2)) * Li.K + 0.04f; (p.Y, p.P) = Li.Tint(0.08f, 0.05f);
        }, x - w / 2 - 1, b - h - roofH - 1, x + w / 2 + 1, b + 0.5f);
        if (!ruined)
        {
            var r = C.Sub("hut window" + x);
            int wx = (int)(x + w * 0.2f), wy = (int)(b - h * 0.55f), dx = (int)(x - w * 0.25f);
            bool on = lit && (Li.Dark || Li.Low);
            C.Stamp(wx, wy, '▪', on ? 1f : 0.08f, on ? 1f : 0, 0);
            if (on) C.Glow(wx, wy, 3 * s / K, 0.35f, 1, 0);
            for (int j = 0; j < (int)MathF.Max(1, h * 0.6f); j++) C.Stamp(dx, (int)b - 1 - j, '▌', 0.06f);
        }
    }

    /// <summary>A fence running from (xa, da) to (xb, db): posts and rails.</summary>
    public void Fence(float xa, float da, float xb, float db, int posts = 8, float height = 2.2f, bool rails = true, char post = '|')
    {
        Pre();
        byte rail = M($"rail{C.Mats.Count}", new[] { "." }, Edge.Linear, 9);
        float prevX = 0, prevY = 0, prevH = 0;
        for (int i = 0; i <= posts; i++)
        {
            float t = i / (float)posts;
            float d = da + (db - da) * t, x = xa + (xb - xa) * t, y = YAt(d), h = height * Scale(d);
            C.Line(rail, x, y, x, y - h, MathF.Max(0.45f, 0.6f * Scale(d)), 0.5f * Li.K + 0.1f, Li.Y * 0.5f + 0.2f, Li.P);
            if (rails && i > 0)
            {
                C.Line(rail, prevX, prevY - prevH * 0.8f, x, y - h * 0.8f, 0.4f, 0.45f * Li.K + 0.08f, 0.2f, Li.P);
                C.Line(rail, prevX, prevY - prevH * 0.4f, x, y - h * 0.4f, 0.4f, 0.4f * Li.K + 0.08f, 0.2f, Li.P);
            }
            prevX = x; prevY = y; prevH = h;
        }
    }

    /// <summary>A track or path running from the horizon at fx to the foot at nx.</summary>
    /// <summary>
    /// Rows of a crop running to the vanishing point, painted as the crop field paints them: each row
    /// a band of <paramref name="ramp"/> over dark soil between, wider with nearness, the wind
    /// running over them when <paramref name="wind"/>. <paramref name="heads"/> &gt; 0 breaks each
    /// row into plants at that spacing in depth (cabbages, vines); <paramref name="freq"/> is how many
    /// rows, <paramref name="fill"/> how much of a row's width is crop. <paramref name="band"/>, when
    /// given, says which ramp a row index takes (strips of several crops).
    /// </summary>
    public void CropRows(string[] ramp, float yT = 0.9f, float fill = 0.6f, float freq = 0.65f, bool wind = true, float heads = 0f,
        float p = 0f, string[] soil = null, Func<float, float, bool> where = null, Func<int, int> band = null, string[][] ramps = null, float bright = 1f)
    {
        var mats = (ramps ?? new[] { ramp }).Select((rr, i) => M($"crop{i}{C.Mats.Count}", rr, Edge.None, 5, bg: 1.5f)).ToArray();
        byte dirt = M($"soil{C.Mats.Count}", soil ?? Ramps.Soil, Edge.None, 4, bg: 1.2f);
        float vx = Vx, o = R.R(0, 100), depth = MathF.Max(1, H - Horizon);
        float nightP = Li.Dark ? 0.55f : 0f;
        var (fl, fy, fp) = Far(1f);
        C.Paint((float x, float y, ref Px px) =>
        {
            float dy = y - Horizon;
            if (dy <= 0.4f || (where != null && !where(x, y))) return;
            float d = dy / depth;
            float u = (x - vx) / dy * freq * 6 * 0.75f / K;
            float row = MathF.Floor(u), f = u - row;
            float w = wind ? 0.75f + 0.35f * MathF.Sin(x * 0.18f / K + y * 0.55f / K + N.Fbm(o + x * 0.05f, y * 0.1f, 3) * 7) : 1f;
            bool inRow = f < fill + (1 - d) * 0.2f;
            if (inRow && heads > 0)
            {
                float z = 1 / dy * 40 * K / 0.75f * heads + row * 0.5f;
                inRow = z - MathF.Floor(z) < 0.7f;
            }
            float tex = N.Fbm(x * 0.9f, y * 1.3f, 2);
            float haze = MathF.Pow(1 - d, 4) * 0.35f;
            if (inRow)
            {
                int bi = band == null ? 0 : Math.Clamp(band((int)row), 0, mats.Length - 1);
                px.M = mats[bi];
                px.L = (0.38f + 0.35f * d + 0.3f * tex) * w * (0.35f + 0.65f * Li.K) * bright;
                px.Y = yT * (0.6f + 0.4f * w); px.P = MathF.Max(p, nightP);
            }
            else
            {
                px.M = dirt; px.L = (0.16f + 0.22f * tex) * (0.35f + 0.65f * Li.K) * (0.6f + 0.6f * d) + 0.03f;
                px.Y = 0.35f; px.P = MathF.Max(p * 0.5f, nightP);
            }
            px.L += (fl * 0.8f - px.L) * haze; px.Y += (fy - px.Y) * haze;
        }, 0, Horizon, W, H);
    }

    /// <summary>
    /// A fence running from the near edge of the picture to the vanishing point, its posts closing up
    /// with distance as the crop field's does: the line the eye follows into the picture.
    /// <paramref name="side"/> -1 starts it off the left edge, 1 off the right.
    /// </summary>
    public void LeadFence(float side, int posts = 9, float height = 5.5f, float spread = 0.9f)
    {
        byte rail = M($"lead{C.Mats.Count}", new[] { "." }, Edge.Linear, 7);
        float x0 = Vx + side * W * spread;
        float hgt = height * K / 0.75f;
        for (int k = 0; k < posts; k++)
        {
            float t = MathF.Pow(0.72f, k), t2 = MathF.Pow(0.72f, k + 1);
            float py = Horizon + (H + 4 - Horizon) * t, px = Vx + (x0 - Vx) * t;
            float py2 = Horizon + (H + 4 - Horizon) * t2, px2 = Vx + (x0 - Vx) * t2;
            if (px < -1 || px > W + 1) continue;
            C.Line(rail, px, py, px, py - hgt * t, MathF.Max(0.35f, 0.9f * t), 0.3f * Li.K + 0.06f, 0.3f, Li.P);
            C.Line(rail, px, py - hgt * t * 0.75f, px2, py2 - hgt * t2 * 0.75f, MathF.Max(0.3f, 0.5f * t), 0.26f * Li.K + 0.06f, 0.3f, Li.P);
        }
    }

    /// <summary>
    /// The foreground as the crop field draws it: the nearest rows of the picture in big, distinct
    /// glyphs of what the ground is made of, so the eye has a first plane to stand on.
    /// </summary>
    public void Near(string glyphs, float density = 0.4f, float l = 0.75f, float y = 0.6f, float p = 0f, int rows = 3, Func<float, float, bool> where = null)
    {
        var r = C.Sub("near" + glyphs);
        var (ty, tp) = Li.Tint(y, p);
        for (int cy = H - rows; cy < H; cy++)
            for (int cx = 0; cx < W; cx++)
            {
                if (!r.Chance(density)) continue;
                char ch = glyphs[r.I(0, glyphs.Length)];
                float lum = (l * (0.8f + r.R(0, 0.4f))) * (0.3f + 0.7f * Li.K) + 0.05f;
                if (where != null && !where(cx + 0.5f, cy + 0.5f)) continue;
                C.Stamp(cx, cy, ch, lum, ty, tp);
            }
    }

    /// <summary>
    /// The crop field's skyline: a dark copse standing on the horizon and, when
    /// <paramref name="house"/>, a farmhouse beside it whose window is lit at dusk and night.
    /// Returns the copse's centre.
    /// </summary>
    public float Copse(bool house = true, float size = 1f, float? at = null)
    {
        var (sl, sy, sp) = Far(1f);
        float nightP = Li.Dark ? 0.6f : 0f;
        float cx = at ?? R.R(W * 0.1f, W * 0.9f);
        float half = 7 * size * K / 0.75f, tall = 5.5f * size * K / 0.75f;
        float o = R.R(0, 100);
        // A place with a landmark has it on its skyline where the copse would stand: the same draws
        // are made, so nothing else in the picture moves.
        if (_sky && LandmarkPending)
        {
            R.Pick(-1, 1); R.R(9, 14);
            Landmark(Math.Clamp(cx, W * 0.2f, W * 0.8f));
            return cx;
        }
        Pre();
        byte trees = M($"copse{C.Mats.Count}", Ramps.Foliage, Edge.Contour, 3);
        C.Paint((float x, float y, ref Px p) =>
        {
            float dx = (x - cx) / half;
            float top = Horizon - tall * MathF.Max(0, 1 - dx * dx) * (0.7f + 0.5f * N.Fbm(o + x * 0.5f, 1, 2));
            if (y < top || y > Horizon + 0.5f || MathF.Abs(dx) > 1) return;
            p.M = trees; p.L = sl * 0.3f + 0.05f + 0.1f * N.Fbm(x, y, 2); p.Y = sy * 0.4f; p.P = MathF.Max(sp * 0.7f, nightP);
        }, cx - half - 1, Horizon - tall - 2, cx + half + 1, Horizon + 1);
        float hx = cx + R.Pick(-1, 1) * R.R(9, 14) * K / 0.75f;
        if (house && hx > 4 && hx < W - 8)
        {
            byte hm = M($"farmhouse{C.Mats.Count}", new[] { " ", ".", ":", "▒" }, Edge.Contour, 4);
            float hw = 5 * K / 0.75f;
            C.Paint((float x, float y, ref Px p) =>
            {
                float roof = Horizon - 3.2f - MathF.Max(0, 2.2f - MathF.Abs(x - hx - hw / 2) * 0.9f);
                if (x < hx || x > hx + hw || y < roof || y > Horizon + 0.3f) return;
                p.M = hm; p.L = sl * 0.25f + 0.06f; p.Y = sy * 0.3f; p.P = MathF.Max(sp * 0.5f, nightP);
            }, hx - 1, Horizon - 7, hx + hw + 1, Horizon + 1);
            if (Tod is Tod.Night or Tod.Dusk) { C.Glow(hx + hw / 2, Horizon - 1.5f, 2.5f, 0.4f, 1, 0); C.Stamp((int)(hx + hw / 2), (int)(Horizon - 1.5f), '▪', 1, 1, 0); }
        }
        return cx;
    }

    /// <summary>A dark line of hedge, scrub or low trees right on the horizon, standing against the
    /// sky as the crop field's hedges do.</summary>
    public void Hedge(float height = 2.5f, ReliefKind kind = ReliefKind.Treeline, float x0 = 0, float x1 = float.MaxValue)
        => Relief(kind, height, 1f, x0: x0, x1: x1);

    public void Track(float fx, float nx, float farW, float nearW, GroundKind g = GroundKind.Dust, float wiggle = 2f)
    {
        var on = River(fx, nx, farW, nearW, wiggle);
        Ground(g, null, on, 1.15f);
    }

    /// <summary>A sheer rock wall rising on one side of the picture, from x edge to <paramref name="inner"/>.</summary>
    public Func<float, float> Wall(bool left, float inner, float top = 0f, float jag = 6f, float bright = 1f, bool strata = false, float lean = 0f)
    {
        Pre();
        string[] rr = strata ? Sky.StrataRamp : Ramps.Rock;
        byte[] mats = { M($"wallA{C.Mats.Count}", rr, Edge.Contour, 8, bg: 1.3f), M($"wallB{C.Mats.Count}", rr, Edge.Contour, 7, bg: 1.3f) };
        float o = R.R(0, 100);
        // lean > 0 brings the face further into the gap towards the top: a gully narrowing as it climbs.
        Func<float, float> edge = y => inner + (left ? 1 : -1) * lean * W * (0.5f - y / H) + (N.Fbm(o + y * 0.12f, 2, 4) - 0.5f) * jag * K * 2;
        bool facing = left ? Sun.x > W / 2 : Sun.x < W / 2;
        C.Paint((float x, float y, ref Px p) =>
        {
            float e = edge(y);
            if (left ? x > e : x < e) return;
            if (y < top + (N.Fbm(o + x * 0.1f, 5, 2) - 0.5f) * 4) return;
            var (d1, d2, id) = N.Voronoi(o + x / (6 * K), y / (2.6f * K));
            // Blocks of rock, each its own face; the joints between them dark, the edge that faces the
            // open air catching the light, and the whole wall lit more from the sky above.
            float face = 0.45f + 0.55f * (((id >> 3) & 0xFF) / 255f);
            float toward = Math.Clamp(1 - MathF.Abs(x - e) / (12 * K), 0, 1);
            float joint = Math.Clamp((d2 - d1) * 4, 0, 1);
            float sky = 0.65f + 0.35f * Math.Clamp(1 - y / H, 0, 1);
            float lum = 0.06f + bright * Li.K * sky * (face * 0.62f + toward * (facing ? 0.4f : 0.18f)) * (0.35f + 0.65f * joint);
            if (strata) lum *= 0.8f + 0.25f * MathF.Sin(y * 1.4f + N.Fbm(x * 0.1f, y * 0.1f, 2) * 3);
            p.M = mats[id & 1]; p.L = lum; (p.Y, p.P) = Li.Tint(strata ? 0.35f : 0.05f, 0.1f);
        }, left ? 0 : MathF.Max(0, inner - jag * K * 2 - lean * W * 0.5f), 0, left ? inner + jag * K * 2 + lean * W * 0.5f : W, H);
        return edge;
    }

    /// <summary>Mist lying low over the ground, thicker towards the horizon.</summary>
    public void Mist(float strength = 0.35f, float top = -1)
    {
        float o = R.R(0, 100);
        float t0 = top < 0 ? Horizon - 3 * K : top;
        var (fl, fy, fp) = Far(0.9f);
        C.Paint((float x, float y, ref Px p) =>
        {
            float d = DepthAt(y);
            float k = strength * (1 - d * 0.6f) * N.Fbm(o + x * 0.05f, y * 0.3f, 3) * Math.Clamp((y - t0) / 3, 0, 1);
            p.L += (fl * 0.9f + 0.1f - p.L) * k; p.Y += (fy - p.Y) * k; p.P = MathF.Max(p.P, Li.Dark ? 0.5f * k : fp * k);
        }, 0, t0, W, H);
        Notes.Add("mist");
    }

    /// <summary>Falling snow or rain, as stamps over everything.</summary>
    public void Fall(bool snow, float density = 0.04f)
    {
        var r = C.Sub("fall");
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                if (r.Chance(density)) C.Stamp(x, y, snow ? r.Pick('*', '·', '.', '∙') : r.Pick('/', '\'', ','), snow ? 0.85f : 0.5f, 0, snow ? 0.2f : 0.3f);
        Notes.Add(snow ? "snowfall" : "rain");
    }

    /// <summary>A little multi-row sprite (an animal, a figure, a boat) standing at (x, d).
    /// Rows are bottom-aligned on the ground; a space is left as it is.</summary>
    public void Sprite(float x, float d, string[] rows, float l = 0.7f, float y = 0, float p = 0, bool halo = true)
    {
        int bx = (int)x, by = (int)YAt(d);
        var (ty, tp) = Li.Tint(y, p);
        for (int j = 0; j < rows.Length; j++)
        {
            int cy = by - (rows.Length - 1 - j);
            int first = rows[j].Length - rows[j].TrimStart().Length, last = rows[j].TrimEnd().Length - 1;
            // A dark ground behind the figure, a cell wider each side: the ground's texture would
            // otherwise run up to its glyphs and the eye would not find it.
            if (halo && last >= first)
                for (int i = first - 1; i <= last + 1; i++) C.Stamp(bx + i - rows[j].Length / 2, cy, ' ', 0f);
            for (int i = 0; i < rows[j].Length; i++)
                if (rows[j][i] != ' ') C.Stamp(bx + i - rows[j].Length / 2, cy, rows[j][i], l * (0.45f + 0.55f * Li.K) + 0.05f, ty, tp);
        }
    }

    /// <summary>A flock or herd: the same sprite a few times around (x, d).</summary>
    public void Herd(string[] rows, int n, float x0, float x1, float d0, float d1, float l = 0.7f, float y = 0, float p = 0)
    {
        var r = C.Sub("herd" + rows[0]);
        var spots = Enumerable.Range(0, n).Select(_ => (x: r.R(x0, x1), d: r.R(d0, d1))).OrderBy(s => s.d);
        foreach (var (x, d) in spots) Sprite(x, d, rows, l, y, p);
    }

    /// <summary>Birds in the sky (by day) at a height between y0 and y1 (fractions of the horizon).</summary>
    public void Birds(int n, float y0 = 0.2f, float y1 = 0.6f)
    {
        if (Tod == Tod.Night) return;
        Sky.Birds(C, n, W * 0.1f, W * 0.9f, Horizon * y0, Horizon * y1, Tod == Tod.Day ? 0.2f : 0.1f);
    }

    /// <summary>Fireflies, sparks, glow-worms: lit points that glow, shown only in the dark hours.</summary>
    public void Lights(int n, float y0, float y1, float yT = 1, float pT = 0, bool always = false)
    {
        if (!always && !Li.Dark && Tod != Tod.Dusk) return;
        var r = C.Sub("lights");
        for (int i = 0; i < n; i++)
        {
            float fx = r.R(2, W - 2), fy = r.R(y0, y1);
            C.Glow(fx, fy, 2.2f * K, 0.25f, yT, pT);
            C.Stamp((int)fx, (int)fy, r.Pick('·', '*', '∙'), 1f, yT, pT);
        }
    }

    // ── Under trees ──

    /// <summary>
    /// A roof of leaves over the top of the picture, down to <paramref name="depth"/> of the height,
    /// ragged at its lower edge and broken by gaps of sky. Drawn after the sky, before the trunks.
    /// </summary>
    public void Canopy(float depth, TreeKind kind = TreeKind.Broadleaf, float gaps = 0.25f)
    {
        UnderTrees = true;
        Pre();
        byte leaf = M($"canopy{C.Mats.Count}", kind is TreeKind.Conifer ? Ramps.Needles : Ramps.Foliage, Edge.Contour, 9, bg: 1.2f);
        float o = R.R(0, 100);
        float lowEdge = H * depth;
        var (fy, fp) = Li.Tint(0.12f, Li.Dark ? 0.5f : 0.08f);
        C.Paint((float x, float y, ref Px p) =>
        {
            float edge = lowEdge * (0.55f + 0.6f * N.Fbm(o + x * 0.09f / K, 3, 3));
            if (y > edge) return;
            float n = N.Fbm(o + x * 0.25f / K, y * 0.45f / K, 4);
            if (n < gaps * (1 - y / edge * 0.5f) + 0.2f && y > 1) return; // a gap: the sky shows
            float l = 0.05f + Li.K * 0.4f * (0.3f + 0.7f * N.Value(x * 0.8f, y * 1.3f)) * (0.6f + 0.4f * y / edge);
            p.M = leaf; p.L = l; p.Y = fy; p.P = fp;
        }, 0, 0, W, lowEdge * 1.2f);
    }

    /// <summary>Trunks standing at depths between d0 and d1, rising into the canopy.</summary>
    public void Trunks(int n, float d0, float d1, float width = 1.6f, bool roots = false, bool pale = false)
    {
        UnderTrees = true;
        Pre();
        var r = C.Sub("trunks");
        var spots = Enumerable.Range(0, n).Select(_ => (x: r.R(-2, W + 2), d: r.R(d0, d1))).OrderBy(s => s.d).ToList();
        foreach (var (x, d) in spots)
        {
            float s = Scale(d), w = width * s, b = YAt(d), lean = r.R(-0.06f, 0.06f);
            byte bark = M($"trunk{C.Mats.Count}", pale ? new[] { " ", ".", ":", "|", "‖", "│" } : Ramps.Bark, Edge.Contour, 6 + (int)(d * 4));
            float lit = (0.4f + 0.3f * (1 - d)) * Li.K * (pale ? 1.6f : 1f);
            float side = Sun.x > x ? 1 : -1;
            C.Paint((float px, float py, ref Px p) =>
            {
                float cx = x + lean * (b - py);
                float flare = roots ? 1 + 2.2f * MathF.Pow(MathF.Max(0, 1 - (b - py) / (3 * s)), 2) : 1 + 0.6f * MathF.Pow(MathF.Max(0, 1 - (b - py) / (2 * s)), 2);
                float u = (px - cx) / (w * flare);
                if (MathF.Abs(u) > 1) return;
                float bk = N.Fbm(px * 1.5f / K, py * 0.25f / K, 3);
                p.M = bark; p.L = 0.05f + lit * (0.6f + 0.4f * u * side) * (0.7f + 0.5f * bk);
                (p.Y, p.P) = Li.Tint(0.1f, Li.Dark ? 0.5f : 0.1f);
            }, x - w * 3.5f - H * 0.08f, 0, x + w * 3.5f + H * 0.08f, b + 0.4f);
        }
    }

    /// <summary>Slanting shafts of light falling through the leaves (none at night).</summary>
    public void Shafts(int n, float slope = 0.35f)
    {
        if (Li.Dark) return;
        var r = C.Sub("shafts");
        for (int i = 0; i < n; i++)
        {
            float u0 = r.R(W * 0.1f, W * 0.9f), w = r.R(0.8f, 2.5f) * K, sl = slope * r.R(0.7f, 1.3f);
            int ii = i;
            C.Paint((float x, float y, ref Px p) =>
            {
                float d = MathF.Abs(x - (u0 + y * sl)) / w;
                if (d > 1) return;
                float k = (1 - d) * 0.25f * Li.K * (0.6f + 0.6f * N.Value(y * 0.3f, ii * 9));
                p.L = MathF.Min(1, p.L + k); p.Y = MathF.Max(p.Y, Tod == Tod.Dusk ? 0.25f : 0.7f);
            });
        }
        Notes.Add("light through leaves");
    }
}

/// <summary>An outdoor place composed with the <see cref="Land"/> kit.</summary>
public abstract class LandArt : AreaArtGenerator
{
    protected sealed override string Draw(Canvas c, Tod tod)
    {
        var l = new Land(c, tod) { CoverOn = true };
        Compose(l);
        l.CoverFrame();
        return l.Caption;
    }

    /// <summary>Paint the place, back to front.</summary>
    protected abstract void Compose(Land l);
}
