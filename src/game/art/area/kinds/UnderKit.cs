#nullable disable
namespace Cathedral.Game.AreaArt;

/// <summary>What stands nearest the viewer in an underground picture, framing the passage.</summary>
public enum Nearest { None, Stalagmite, Boulder, Pillar, Bars }

/// <summary>What is seen through a mouth: land with trees on it, the sea, or a lit court.</summary>
public enum Outside { Land, Sea, Court }

/// <summary>
/// The underground as the crop field is drawn: a passage converging on its far end, the far end
/// the brightest thing in the picture (a mouth onto the day, a lamp, a shaft of light, a glow), the
/// walls in bands that run to it as the crop's rows run to the horizon, each band lit hard on the
/// face that turns to the light and black in its crevice, and a dark shape standing in the
/// foreground. Built on the <see cref="Hollow"/>'s geometry (its vanishing point, its section and
/// <see cref="Hollow.DepthAt"/>), lit by a light model of its own: every point of rock is a point
/// in the passage, and its brightness is what each source gives the face it turns.
/// </summary>
public sealed class Bore
{
    public readonly Hollow Ho;
    readonly Canvas C;
    readonly Rng R;
    readonly Noise N;
    readonly Light Li;
    readonly Tod Tod;
    public readonly int W, H;
    public readonly float K;

    public WallKind Walls = WallKind.Rock;
    public FloorKind Floor = FloorKind.Rock;
    /// <summary>How many bands of rock run round the section towards the far end.</summary>
    public float Strata = 16;
    /// <summary>The share of a band that is lit face; the rest is crevice.</summary>
    public float Fill = 0.62f;
    /// <summary>How often a band breaks into ledges along its length.</summary>
    public float Ledges = 1.6f;
    /// <summary>The share of a block's length that is the dark joint before the next (0: the bands run on unbroken).</summary>
    public float Joints = 0.14f;
    /// <summary>How far each block's face is turned from its band's (radians either way): broken rock.</summary>
    public float Tilts = 1.1f;
    /// <summary>How much the rock is gathered into lit buttresses and dark bays (0 even, 1 strong).</summary>
    public float Masses = 1f;
    /// <summary>Folds of poured stone hanging down the walls, this many to a unit of depth (0 none).</summary>
    public float Drapes;
    /// <summary>Where a lamp hangs in the section (-1..1 across, -1 the roof).</summary>
    public float LampX = 0.35f, LampY = -0.72f;
    /// <summary>Where a shaft of daylight falls (across, and depth).</summary>
    public float ShaftX, ShaftZ;
    /// <summary>The land seen through a mouth: its horizon in the opening (-1 top, 1 bottom).</summary>
    public float MouthHorizon = 0.3f;
    /// <summary>Shafts of light thrown from a mouth or a shaft across the rock.</summary>
    public float RayStrength = 1f;
    /// <summary>The light that is everywhere, so the dark near the viewer still has a texture.</summary>
    public float Ambient = 0.06f;
    /// <summary>The size of a mouth's opening against the passage's far section.</summary>
    public float MouthSize = 0.85f;
    /// <summary>How far out from the middle the nearest shape stands (1 a quarter to a third of the way in).</summary>
    public float Spread = 1f;
    /// <summary>A doorway's arch instead of a ragged mouth.</summary>
    public bool Arch;
    public Outside View = Outside.Land;
    /// <summary>Rails along the floor, this far either side of the middle (0 none): a mine's way.</summary>
    public float Rails;
    /// <summary>A band of coal in the side walls between these heights (-1 roof .. 1 floor).</summary>
    public float SeamY0 = float.NaN, SeamY1 = float.NaN;
    /// <summary>Water held in steps of flowstone: the rims of the pools run across the passage.</summary>
    public bool Terraces;
    /// <summary>A hole in the floor under the shaft (its radius across the passage, 0 for none).</summary>
    public float PitR;
    /// <summary>How much light the floor gives back.</summary>
    public float FloorAlbedo = 1f;

    readonly List<Solid> _solids = new();
    float _o;
    byte _rock, _floor, _end, _sky, _land, _rail, _sleeper, _coal, _rim;

    public Bore(Hollow h)
    {
        Ho = h; C = h.C; R = h.R; N = h.N; Li = h.Li; Tod = h.Tod; W = h.W; H = h.H; K = h.K;
        ShaftX = R.R(-0.3f, 0.3f);
        ShaftZ = 0;
        _o = R.R(0, 100);
    }

    float Day => Ho.MouthDay;
    bool OpenEnd => Ho.Lit is HollowLight.Mouth or HollowLight.Glow;

    // ── The light ──

    /// <summary>The tint of daylight underground: gold by day and in the low hours, purple at night.</summary>
    (float y, float p) DayTint => Tod switch
    {
        Tod.Day => (0.6f, 0f),
        Tod.Dawn => (0.75f, 0.15f),
        Tod.Dusk => (0.7f, 0.4f),
        _ => (0.1f, 0.75f),
    };

    /// <summary>The light a face at (X, Y, Z), turned along (nx, ny, nz), receives, and its tint.</summary>
    public (float l, float y, float p) LightOn(float X, float Y, float Z, float nx, float ny, float nz)
    {
        float l = Ambient, ly = 0, lp = 0.02f;
        void Add(float sx, float sy, float sz, float power, float reach, float wrap, float ty, float tp, float across = 1f)
        {
            float vx = sx - X, vy = sy - Y, vz = sz - Z;
            float d = MathF.Sqrt(vx * vx + vy * vy + vz * vz) + 1e-4f;
            // A lamp lights the section it hangs in all round, and falls off along the passage: a
            // ring of lit stone, dark before it and after.
            float d2 = (vx * vx + vy * vy) * across + vz * vz;
            float lam = (nx * vx + ny * vy + nz * vz) / d;
            lam = Math.Clamp((lam + wrap) / (1 + wrap), 0, 1);
            float k = power / (1 + d2 * reach) * lam;
            l += k; ly += k * ty; lp += k * tp;
        }
        var (dy, dp) = DayTint;
        switch (Ho.Lit)
        {
            case HollowLight.Mouth:
                Add(0, 0.1f, Ho.ZMax + 0.6f, 2.6f * (0.35f + 0.65f * Day), 0.26f, 0.35f, dy, dp);
                break;
            case HollowLight.Lamp:
                Add(LampX, LampY + 0.15f, Ho.LampZ, 1.8f, 0.9f, 0.45f, 0.85f, 0.04f, 0.2f);
                break;
            case HollowLight.Shaft:
                Add(ShaftX, -0.4f, ShaftZ, 2.8f * (0.3f + 0.7f * Day), 0.8f, 0.2f, dy, dp);
                Add(ShaftX, 0.95f, ShaftZ, 1.0f * (0.3f + 0.7f * Day), 0.8f, 0.3f, dy, dp);
                break;
            case HollowLight.Glow:
                Add(0, 0.2f, Ho.ZMax + 0.4f, 2.2f, 0.3f, 0.35f, 0.05f, 0.95f);
                break;
        }
        float t = l + 1e-4f;
        return (l, ly / t, lp / t);
    }

    // ── Things standing in the passage ──

    enum Shape { Box, Disc }

    sealed class Solid
    {
        public Shape Shape;
        public float X0, X1, Y0, Y1, Z0, Z1;     // a box
        public float Cy, Cz, Rad;                // a disc in the plane X = X0, facing -sign(X0)
        public byte Mat;
        public float Albedo = 1f, Ty = 0.2f, Tp = 0f;
        public bool Grain;                       // wood grain along the box
        public Func<float, float, float, float> Pattern;
    }

    /// <summary>A box in the passage: X across (-1..1), Y down (-1 roof, 1 floor), Z along (1 the
    /// near section). Lit by the light model face by face, so its faces read as planes.</summary>
    public void Box(byte mat, float x0, float x1, float y0, float y1, float z0, float z1, float albedo = 1f, float ty = 0.2f, float tp = 0f, bool grain = false, Func<float, float, float, float> pattern = null)
        => _solids.Add(new Solid { Shape = Shape.Box, X0 = x0, X1 = x1, Y0 = y0, Y1 = y1, Z0 = z0, Z1 = z1, Mat = mat, Albedo = albedo, Ty = ty, Tp = tp, Grain = grain, Pattern = pattern });

    /// <summary>A round end (a barrel's head) in the plane X = <paramref name="x"/>, facing the aisle.</summary>
    public void Disc(byte mat, float x, float cy, float cz, float rad, float albedo = 1f, float ty = 0.4f, float tp = 0f)
        => _solids.Add(new Solid { Shape = Shape.Disc, X0 = x, Cy = cy, Cz = cz, Rad = rad, Mat = mat, Albedo = albedo, Ty = ty, Tp = tp });

    public byte Mat(string name, string[] ramp, Edge e, int z, float bg = 1f) => C.Mat(name + C.Mats.Count, ramp, e, z, bg: bg);

    bool Hit(Solid s, float ex, float ey, out float hz, out float nx, out float ny, out float nz, out float u, out float v)
    {
        hz = float.MaxValue; nx = ny = nz = 0; u = v = 0;
        if (s.Shape == Shape.Disc)
        {
            if (MathF.Abs(ex) < 1e-4f) return false;
            float z = s.X0 / ex;
            if (z <= 0.2f) return false;
            float y = ey * z;
            float dy = y - s.Cy, dz = z - s.Cz;
            float r = MathF.Sqrt(dy * dy + dz * dz);
            if (r > s.Rad) return false;
            hz = z; nx = -MathF.Sign(s.X0); u = r / s.Rad; v = MathF.Atan2(dy, dz);
            return true;
        }
        bool any = false;
        // The near face (Z = Z0).
        {
            float z = s.Z0, x = ex * z, y = ey * z;
            if (z > 0.2f && x >= s.X0 && x <= s.X1 && y >= s.Y0 && y <= s.Y1) { hz = z; nx = 0; ny = 0; nz = -1; u = (x - s.X0) / (s.X1 - s.X0); v = (y - s.Y0) / (s.Y1 - s.Y0); any = true; }
        }
        // The top (Y = Y0), seen from above when it lies below the eye.
        if (ey > 1e-4f && s.Y0 > 0)
        {
            float z = s.Y0 / ey, x = ex * z;
            if (z >= s.Z0 && z <= s.Z1 && x >= s.X0 && x <= s.X1 && z < hz) { hz = z; nx = 0; ny = -1; nz = 0; u = (x - s.X0) / (s.X1 - s.X0); v = z; any = true; }
        }
        // The underside (Y = Y1), seen from below when it hangs above the eye.
        if (ey < -1e-4f && s.Y1 < 0)
        {
            float z = s.Y1 / ey, x = ex * z;
            if (z >= s.Z0 && z <= s.Z1 && x >= s.X0 && x <= s.X1 && z < hz) { hz = z; nx = 0; ny = 1; nz = 0; u = (x - s.X0) / (s.X1 - s.X0); v = z; any = true; }
        }
        // The sides facing the axis.
        if (MathF.Abs(ex) > 1e-4f)
        {
            float sx = s.X0 > 0 ? s.X0 : s.X1 < 0 ? s.X1 : float.NaN;
            if (!float.IsNaN(sx))
            {
                float z = sx / ex, y = ey * z;
                if (z > 0.2f && z >= s.Z0 && z <= s.Z1 && y >= s.Y0 && y <= s.Y1 && z < hz) { hz = z; nx = -MathF.Sign(sx); ny = 0; nz = 0; u = (y - s.Y0) / (s.Y1 - s.Y0); v = z; any = true; }
            }
        }
        return any;
    }

    // ── The passage ──

    /// <summary>Walls, roof, floor and far end, and whatever <see cref="Box"/> and <see cref="Disc"/>
    /// put in it. Call after the solids are declared.</summary>
    public void Paint()
    {
        string[] wallRamp = Walls switch
        {
            WallKind.Ice => Ramps.Ice,
            WallKind.Ashlar or WallKind.Brick => new[] { " ", ".", ":", "-", "=", "≡", "▒" },
            _ => new[] { " ", ".", ":", ";", "%", "#", "@" },
        };
        _rock = C.Mat("brock", wallRamp, Edge.Contour, 3, bg: 1.2f);
        _floor = C.Mat("bfloor", Floor switch
        {
            FloorKind.Water => Ramps.Water,
            FloorKind.Sand => Ramps.Sand,
            FloorKind.Earth => Ramps.Soil,
            FloorKind.Straw => Ramps.Straw,
            FloorKind.Flags => Ramps.Flags,
            _ => new[] { " ", ".", ",", ":", "∙", "°", "o" },
        }, Edge.None, 2, bg: Floor == FloorKind.Water ? 1.4f : 1.1f);
        _end = C.Mat("bend", new[] { " ", " ", ".", "·", ":" }, Edge.Contour, 1, bg: 1.6f);
        _sky = C.Mat("bsky", new[] { " ", " ", " ", " ", "·" }, Edge.None, 0, bg: 2.0f);
        _land = C.Mat("bland", View == Outside.Sea ? Ramps.Water : View == Outside.Court ? Ramps.Flags : Ramps.Foliage, Edge.Contour, 2, bg: 1.2f);
        _rail = C.Mat("brail", new[] { "." }, Edge.Linear, 6);
        _sleeper = C.Mat("bsleeper", Ramps.Wood, Edge.Contour, 4);
        _rim = C.Mat("brim", new[] { " ", ".", "-", "=", "≡", "▬" }, Edge.Contour, 3);
        _coal = C.Mat("bcoal", new[] { " ", " ", ".", "▬", "■", "█" }, Edge.Contour, 4, bg: 0.8f);

        float A = Ho.A, B = Ho.B, vx = Ho.Vx, vy = Ho.Vy, zMax = Ho.ZMax;
        bool water = Floor == FloorKind.Water;
        C.Paint((float x, float y, ref Px p) =>
        {
            float ex = (x - vx) / A, ey = (y - vy) / B;
            float z = Ho.DepthAt(x, y);

            // The nearest solid in front of the rock.
            float bestZ = z;
            Solid hit = null; float hnx = 0, hny = 0, hnz = 0, hu = 0, hv = 0;
            foreach (var s in _solids)
                if (Hit(s, ex, ey, out float sz, out float nx, out float ny, out float nz, out float u, out float v) && sz < bestZ)
                { bestZ = sz; hit = s; hnx = nx; hny = ny; hnz = nz; hu = u; hv = v; }
            if (hit != null)
            {
                float X = ex * bestZ, Y = ey * bestZ;
                var (l, ly, lp) = LightOn(X, Y, bestZ, hnx, hny, hnz);
                float tex = 0.75f + 0.25f * N.Fbm(x * 0.7f, y * 0.9f, 2);
                if (hit.Grain) tex *= 0.7f + 0.3f * MathF.Abs(MathF.Sin(hu * 12 + hv * 0.3f));
                if (hit.Pattern != null) tex *= hit.Pattern(hu, hv, hnz);
                if (hit.Shape == Shape.Disc) tex *= hu > 0.82f ? 0.15f : hu > 0.7f ? 1.25f : hu < 0.15f ? 0.4f : 0.85f;
                p.M = hit.Mat; p.L = l * hit.Albedo * tex * 0.8f + 0.01f;
                p.Y = MathF.Max(ly, hit.Ty * MathF.Min(1, l * 2)); p.P = MathF.Max(lp, hit.Tp);
                return;
            }

            if (z > zMax && OpenEnd)
            {
                // The opening is a rounder, raggeder hole than the passage's section: what is left
                // of the section round it is the lip of rock, lit hardest of all.
                float ox = ex * zMax / MouthSize, oy = ey * zMax / MouthSize;
                bool open;
                if (Arch)
                {
                    float ax = ox / 0.42f, ay = (oy + 0.25f) / 0.42f;
                    open = MathF.Abs(ax) < 1 && oy < 1.2f && (oy > -0.25f || ax * ax + ay * ay < 1);
                }
                else
                {
                    float ang = MathF.Atan2(ey, ex);
                    open = MathF.Sqrt(ox * ox + oy * oy * 1.5f) < 0.85f + 0.3f * N.Fbm(_o + 7 + ang * 1.6f, 2, 3);
                }
                if (open) { End(x, y, ox, oy, ref p); return; }
                z = zMax;
            }

            float fade = 1;
            if (!OpenEnd && z > zMax)
            {
                fade = 1 / (1 + (z - zMax) * 0.5f);
                if (z > zMax * 2.4f) { p.M = _end; p.L = 0; p.Y = 0; p.P = 0.3f; return; }
            }
            float Xw = ex * z, Yw = ey * z;
            if (Ho.IsFloor(x, y))
            {
                FloorAt(x, y, ex, ey, z, fade, water, ref p);
                return;
            }
            WallAt(x, y, Xw, Yw, z, fade, ref p);
        });
    }

    void WallAt(float x, float y, float X, float Y, float z, float fade, ref Px p)
    {
        float r = MathF.Sqrt(X * X + Y * Y) + 1e-4f;
        float nx = -X / r, ny = -Y / r;
        float band, f;
        float tilt, blockTone = 1f;
        if (Walls is WallKind.Ashlar or WallKind.Brick)
        {
            // Courses run along the passage: on a side wall a course is a height, on the vault an
            // offset across; both converge on the far end as the crop's rows do.
            bool side = MathF.Abs(X) > MathF.Abs(Y) * 1.2f;
            float c = (side ? Y : X) * 4.2f;
            band = MathF.Floor(c); f = c - band;
            float j = z * 0.9f + band * 0.5f;
            float jf = j - MathF.Floor(j);
            tilt = f < 0.82f && jf < 0.88f ? (f / 0.82f - 0.5f) * 0.9f : float.NaN;
        }
        else if (Drapes > 0)
        {
            // Stone poured down the walls: folds that hang straight, each a band in depth, closer
            // together into the distance; a fold's face turns to the light along the passage.
            float ang = MathF.Atan2(Y, X);
            float u = z * Drapes + (N.Fbm(_o + ang * 2.5f, z * 0.3f, 3) - 0.5f) * 1.2f;
            band = MathF.Floor(u); f = u - band;
            float fill = Fill * (0.6f + 0.6f * N.Value(band * 3.1f, ang * 3 + _o));
            if (f < fill)
            {
                float t = (f / fill - 0.5f) * 1.8f;
                float cs0 = MathF.Cos(t), sn0 = MathF.Sin(t);
                var (dl, dly, dlp) = LightOn(X, Y, z, nx * cs0, ny * cs0, sn0);
                float dtex = 0.75f + 0.25f * N.Fbm(x * 0.3f + _o, y * 1.6f, 2);
                p.M = _rock; p.L = dl * dtex * fade * 0.8f + 0.01f; p.Y = dly; p.P = MathF.Max(dlp, 0.05f);
                return;
            }
            p.M = _rock; p.L = 0.012f; p.Y = 0; p.P = 0.25f;
            return;
        }
        else
        {
            float ang = MathF.Atan2(Y, X);
            float wob = (N.Fbm(_o + z * 0.35f, ang * 1.7f, 3) - 0.5f) * Ho.Ragged * 3.4f;
            // Bands of uneven width: the angle is warped before it is cut.
            float warp = (N.Fbm(_o + 53 + ang * 1.1f, z * 0.15f, 2) - 0.5f) * Strata * 0.12f;
            float u = ang / (2 * MathF.PI) * Strata + wob + warp;
            band = MathF.Floor(u); f = u - band;
            // Each band breaks along its length into blocks, staggered from band to band, each a face
            // of its own turned its own way and of its own tone, the joints between them dark: rock
            // broken into masses, not one sunburst of rays running to the far end.
            float hb = N.H((int)band, 913);
            float bz = z * Ledges * (0.7f + 0.9f * hb) + hb * 3.7f + (N.Fbm(_o + 71 + ang * 3, z * 0.5f, 2) - 0.5f) * 0.9f;
            float blk = MathF.Floor(bz), fz = bz - blk;
            float hk = N.H((int)band * 31 + 7, (int)blk);
            float fill = Fill * (0.55f + 0.7f * hk);
            float joint = Joints * (0.5f + N.H((int)blk + 11, (int)band));
            tilt = f < fill && fz > joint ? (f / fill - 0.5f) * 1.6f + (hk - 0.5f) * Tilts : float.NaN;
            blockTone = 0.6f + 0.7f * N.H((int)band + 3, (int)blk * 7 + 1);
        }
        p.M = _rock;
        if (!float.IsNaN(SeamY0) && Y > SeamY0 + (N.Fbm(_o + z * 0.6f, 9, 2) - 0.5f) * 0.3f && Y < SeamY1 + (N.Fbm(_o + z * 0.6f, 4, 2) - 0.5f) * 0.3f && MathF.Abs(X) > 0.4f)
        {
            // The seam: black, and glittering where the light finds a facet.
            var (cl, cy, cp) = LightOn(X, Y, z, nx, ny, -0.2f);
            float facet = N.H((int)(x * 2), (int)(y * 3)) > 0.82f ? 1.6f : 0.15f;
            p.M = _coal; p.L = cl * facet * fade * 0.6f + 0.005f; p.Y = cy; p.P = MathF.Max(cp, 0.3f);
            return;
        }
        if (float.IsNaN(tilt))
        {
            p.L = 0.012f; p.Y = 0; p.P = 0.25f;
            return;
        }
        // The face turns about the passage's axis: one side of each band faces the light.
        float cs = MathF.Cos(tilt), sn = MathF.Sin(tilt);
        float fx = nx * cs - ny * sn, fy = nx * sn + ny * cs;
        var (l, ly, lp) = LightOn(X, Y, z, fx, fy, -0.15f);
        float tex = (0.7f + 0.3f * N.Fbm(x * 0.6f + _o, y * 0.8f, 2)) * blockTone;
        // Great masses of the rock: buttresses standing into the light and bays in their shadow,
        // so the bands are not one even sunburst.
        float mass = Math.Clamp((N.Fbm(_o + 31 + MathF.Atan2(Y, X) * 1.3f, z * 0.45f, 3) - 0.38f) * 3.2f, 0, 1);
        tex *= 0.2f + 0.95f * mass * Masses + (1 - Masses);
        float shade = Walls == WallKind.Ice ? 1.15f : 1f;
        p.L = l * tex * fade * shade * 0.75f + 0.01f; p.Y = ly; p.P = MathF.Max(lp, Walls == WallKind.Ice ? 0.35f : 0.05f);
    }

    void FloorAt(float x, float y, float ex, float ey, float z, float fade, bool water, ref Px p)
    {
        float Z = ey > 0.02f ? MathF.Min(z, 1 / ey) : z;
        float X = ex * Z;
        p.M = _floor;
        // Rows to the far end, as the crop's: the floor's grain laid along the passage.
        float u = X * 3.2f + (N.Fbm(_o + Z * 0.4f, X, 2) - 0.5f) * 0.8f;
        float f = u - MathF.Floor(u);
        var (l, ly, lp) = LightOn(X, 1, Z, 0, -1, 0);
        float pat;
        if (PitR > 0)
        {
            // The drop: black in the middle, its far inner wall lit just under the rim, the near
            // rim caught by the light falling in.
            float dx = X - ShaftX, dz = (Z - ShaftZ) * 0.35f;
            float d = MathF.Sqrt(dx * dx + dz * dz) + (N.Fbm(_o + X * 2, Z, 2) - 0.5f) * 0.14f;
            if (d < PitR)
            {
                float t = d / PitR;
                float wall = Z > ShaftZ ? MathF.Pow(t, 4) : 0;
                p.L = l * 0.8f * wall * fade + 0.003f; p.Y = ly; p.P = MathF.Max(lp, 0.2f);
                return;
            }
            if (d < PitR * 1.12f)
            {
                p.L = (l * 1.4f + 0.04f) * fade; p.Y = MathF.Max(ly, 0.4f); p.P = lp;
                return;
            }
        }
        if (Rails > 0)
        {
            // Two rails to the far end, and the sleepers under them shrinking away: the leading line.
            float d = MathF.Min(MathF.Abs(X - Rails), MathF.Abs(X + Rails));
            if (d < 0.035f + 0.004f * Z)
            {
                p.M = _rail; p.L = (l * 1.5f + 0.06f) * fade; p.Y = MathF.Max(ly, 0.3f); p.P = lp;
                return;
            }
            float sl = Z * 2.2f; sl -= MathF.Floor(sl);
            if (MathF.Abs(X) < Rails * 1.45f && sl < 0.32f)
            {
                p.M = _sleeper; p.L = l * 0.8f * fade + 0.01f; p.Y = MathF.Max(ly, 0.45f); p.P = lp;
                return;
            }
        }
        switch (Floor)
        {
            case FloorKind.Water:
                {
                    // Ripples across the passage, closer together into the distance.
                    float rip = 0.5f + 0.5f * MathF.Sin(Z * 5.5f + N.Fbm(x * 0.15f, Z * 0.8f, 2) * 6);
                    pat = 0.15f + 0.6f * rip * rip;
                    // The far light laid on the water towards the viewer: the leading line.
                    float src = Ho.Lit == HollowLight.Lamp ? LampX : Ho.Lit == HollowLight.Shaft ? ShaftX : 0;
                    float wid = Ho.Lit is HollowLight.Mouth or HollowLight.Glow ? 0.38f * MouthSize : 0.2f;
                    float col = MathF.Max(0, 1 - MathF.Abs(X - src) / (wid * (1 + 0.12f * Z) * (0.7f + 0.6f * N.Value(Z * 3, 1))));
                    col *= 0.35f + 0.65f * rip;
                    float glint = (Ho.Lit is HollowLight.Mouth or HollowLight.Glow ? 1.1f * (0.35f + 0.65f * Day) : 0.8f) * col * MathF.Min(1, Z / 2f);
                    if (Terraces)
                    {
                        // A rim of stone, wavy, every so far along: lit on its lip, the pool behind it dark.
                        float t = Z * 1.25f + (N.Fbm(_o + X * 1.3f, Z * 0.3f, 2) - 0.5f) * 0.9f;
                        float tf = t - MathF.Floor(t);
                        if (tf < 0.16f)
                        {
                            p.M = _rim; p.L = (l * 1.3f + 0.05f) * (1 - tf * 3) * fade + 0.02f; p.Y = ly; p.P = MathF.Max(lp, 0.15f);
                            return;
                        }
                        glint *= MathF.Min(1, tf * 2);
                    }
                    p.L = (l * pat * 0.7f + glint) * fade + 0.01f;
                    var (dy, dp) = Ho.Lit == HollowLight.Lamp ? (0.85f, 0.05f) : Ho.Lit == HollowLight.Glow ? (0.05f, 0.9f) : DayTint;
                    p.Y = glint > 0.05f ? dy : ly; p.P = MathF.Max(glint > 0.05f ? dp : lp, 0.3f);
                    return;
                }
            case FloorKind.Flags:
                {
                    float j = Z * 1.4f; float jf = j - MathF.Floor(j);
                    pat = f < 0.86f && jf < 0.85f ? 0.6f + 0.4f * N.Value(MathF.Floor(u) * 3, MathF.Floor(j) * 5) : 0.08f;
                    break;
                }
            case FloorKind.Straw:
                pat = 0.4f + 0.6f * N.Fbm(x * 0.9f, y * 1.6f, 2);
                break;
            case FloorKind.Earth:
            default:
                {
                    // Broken rock on the floor, or trodden earth with stones in it: slabs and stones
                    // laid in the passage's own plane, so they shrink toward the far end as anything
                    // lying there does, and a trodden way down the middle, smoother and paler, which
                    // is the leading line the rows to the far end used to be.
                    bool earth = Floor == FloorKind.Earth;
                    float way = Math.Clamp(1 - MathF.Abs(X + (N.Fbm(_o + Z * 0.3f, 3, 2) - 0.5f) * 0.6f) / 0.32f, 0, 1);
                    var (d1, d2, id) = N.Voronoi(_o + X * 2.6f, Z * 1.6f);
                    float edge = Math.Clamp((d2 - d1) * 3.2f, 0, 1);
                    float stone = 0.55f + 0.45f * ((id & 255) / 255f);
                    float rubble = Math.Clamp((N.Fbm(_o + 19 + X * 0.9f, Z * 0.7f, 2) - (earth ? 0.5f : 0.3f)) * 3f, 0, 1) * (1 - way * 0.8f);
                    float grit = 0.45f + 0.55f * N.Fbm(x * 0.9f, y * 1.4f, 2);
                    float slab = edge < 0.25f ? 0.08f : stone * (0.6f + 0.4f * edge);
                    pat = grit * (earth ? 0.7f : 0.55f) * (1 - rubble) + slab * rubble;
                    pat = pat * (1 + way * 0.35f) + (u - MathF.Floor(u) < 0.06f && way < 0.2f ? -0.0f : 0f);
                    break;
                }
        }
        p.L = l * pat * fade * 0.8f * FloorAlbedo + 0.01f; p.Y = ly; p.P = MathF.Max(lp, 0.08f);
    }

    /// <summary>The far end: the day seen through a mouth, a land against it; or a glow.</summary>
    void End(float x, float y, float ox, float oy, ref Px p)
    {
        if (Ho.Lit == HollowLight.Glow)
        {
            var (d1, d2, _) = N.Voronoi(x * 0.6f + _o, y * 0.9f);
            float shard = Math.Clamp((d2 - d1) * 3, 0, 1);
            p.M = _end; p.L = 0.45f + 0.5f * shard; p.Y = 0.05f; p.P = 0.95f;
            return;
        }
        // The opening, -1..1 each way; what lies outside across it.
        float hz;
        if (View == Outside.Sea)
        {
            hz = MouthHorizon;
            if (oy > hz)
            {
                // The sea to its horizon, a road of light on it.
                float d = (oy - hz) + 0.05f;
                float wave = 0.5f + 0.5f * MathF.Sin(1 / d * 2.2f + N.Fbm(x * 0.2f, y, 2) * 4);
                var (sl, wy, wp) = Sky.At(Tod, 0.9f);
                float road = MathF.Max(0, 1 - MathF.Abs(ox) * 2.5f) * wave;
                p.M = _land; p.L = sl * (0.4f + 0.35f * wave) + road * 0.4f; p.Y = wy; p.P = MathF.Max(wp, Li.Dark ? 0.6f : 0.15f);
                return;
            }
        }
        else if (View == Outside.Court)
        {
            hz = MouthHorizon;
            if (oy > hz)
            {
                var (sl, gy, _) = Sky.At(Tod, 1);
                float g = (oy - hz) * 6; g -= MathF.Floor(g);
                p.M = _land; p.L = sl * (g < 0.8f ? 0.75f : 0.4f) + 0.05f; p.Y = MathF.Max(gy, 0.25f); p.P = Li.Dark ? 0.6f : 0.05f;
                return;
            }
        }
        else
        {
            hz = MouthHorizon + (N.Fbm(_o + ox * 1.6f, 3, 3) - 0.5f) * 0.5f;
            float trees = N.Fbm(_o + ox * 7f, 5, 2);
            hz -= MathF.Max(0, trees - 0.45f) * 0.9f;
            if (oy > hz)
            {
                var (sl, _, _) = Sky.At(Tod, 1);
                p.M = _land; p.L = sl * 0.18f + 0.015f + 0.03f * N.Fbm(x, y * 2, 2);
                var (ty, tp) = Li.Tint(0.2f, 0.1f); p.Y = ty; p.P = Li.Dark ? 0.6f : tp;
                return;
            }
        }
        float t = Math.Clamp((oy + 1) / (hz + 1), 0, 1);
        var (l, sy, sp) = Sky.At(Tod, t * 0.6f + 0.4f);
        p.M = _sky;
        p.L = Tod == Tod.Night ? l * 1.4f + 0.1f : MathF.Min(1, l * 1.35f + 0.25f);
        p.Y = sy + (Tod == Tod.Day ? 0.1f : 0); p.P = sp;
    }

    // ── Light in the air ──

    /// <summary>Broad bands of light thrown from the far end across rock and floor, as the wind's
    /// bands run across the crop.</summary>
    public void Rays()
    {
        if (RayStrength <= 0 || Ho.Lit is not (HollowLight.Mouth or HollowLight.Shaft)) return;
        float mx = Ho.Vx, my = Ho.Vy;
        float size = Ho.A / Ho.ZMax;
        if (Ho.Lit == HollowLight.Shaft) { mx = Ho.Vx + ShaftX * Ho.A / ShaftZ; my = Ho.Vy - Ho.B / ShaftZ; size = Ho.A * 0.3f / ShaftZ; }
        float o = R.R(0, 100);
        var (ty, tp) = DayTint;
        float power = RayStrength * (Tod == Tod.Night ? 0.25f : Tod == Tod.Day ? 0.55f : 0.45f);
        C.Paint((float x, float y, ref Px p) =>
        {
            if (p.M == _sky || p.M == _land || p.M == _end) return;
            float dx = x - mx, dy = (y - my) * 2;
            float d = MathF.Sqrt(dx * dx + dy * dy);
            if (d < size * 0.8f) return;
            float a = MathF.Atan2(dy, dx);
            float beam = N.Fbm(o + a * 3.5f, 0.5f, 3);
            beam = Math.Clamp((beam - 0.5f) * 5, 0, 1);
            float fall = 1 / (1 + d / (W * 0.35f));
            float k = power * beam * fall;
            if (k <= 0.01f) return;
            p.L = MathF.Min(1, p.L + k * (0.4f + 0.6f * MathF.Min(1, p.L * 4)));
            p.Y = MathF.Max(p.Y, ty * MathF.Min(1, k * 3)); p.P = MathF.Max(p.P, tp * MathF.Min(1, k * 3));
        });
    }

    /// <summary>The column of daylight down the shaft and the hole it falls from.</summary>
    public void ShaftColumn()
    {
        if (Ho.Lit != HollowLight.Shaft) return;
        float sx = Ho.Vx + ShaftX * Ho.A / ShaftZ, top = Ho.Vy - Ho.B / ShaftZ * 1.05f, bot = Ho.Vy + Ho.B / ShaftZ;
        float w = Ho.A * 0.22f / ShaftZ;
        var (ty, tp) = DayTint;
        float power = 0.2f + 0.45f * Day;
        float o = R.R(0, 100);
        C.Paint((float x, float y, ref Px p) =>
        {
            float t = Math.Clamp((y - top) / (bot - top), 0, 1);
            float cx = sx + (t - 0.5f) * w * 0.6f;
            float d = MathF.Abs(x - cx) / (w * (0.8f + 0.4f * t));
            if (d > 1) return;
            float dust = 0.6f + 0.4f * N.Fbm(o + x * 1.5f, y * 0.25f, 2);
            float k = (1 - d * d) * power * dust;
            p.L = MathF.Min(1, p.L + k); p.Y = MathF.Max(p.Y, ty * 0.8f); p.P = MathF.Max(p.P, tp * 0.8f);
        }, sx - w * 2, 0, sx + w * 2, bot + 1);
        // The hole in the roof: a patch of the sky.
        C.Paint((float x, float y, ref Px p) =>
        {
            float dx = (x - sx) / (w * 1.3f), dy = (y - top) / (w * 0.45f);
            if (dx * dx + dy * dy > 1) return;
            var (l, sy, sp) = Sky.At(Tod, 0.5f);
            p.M = _sky; p.L = Tod == Tod.Night ? l * 1.6f + 0.1f : MathF.Min(1, l * 1.4f + 0.3f); p.Y = sy; p.P = sp;
        }, sx - w * 1.5f, 0, sx + w * 1.5f, top + w);
        Ho.Notes.Add("shaft of light");
    }

    /// <summary>The lamp itself, hung at its depth.</summary>
    public void LampGlyph(string glyph = "(◘)")
    {
        if (Ho.Lit != HollowLight.Lamp) return;
        float lx = Ho.Vx + LampX * Ho.A / Ho.LampZ, ly = Ho.Vy + LampY * Ho.B / Ho.LampZ;
        C.Glow(lx, ly + 0.5f, 7 * K / Ho.LampZ * 2, 0.45f, 1, 0);
        C.StampText((int)lx - glyph.Length / 2, (int)ly, glyph, 1f, 1f);
        float ry = Ho.Vy - Ho.B / Ho.LampZ;
        for (int y = (int)ry; y < (int)ly; y++) C.Stamp((int)lx, y, '|', 0.35f, 0.4f);
        Ho.Notes.Add("lamp");
    }

    /// <summary>A glint of something set in the rock or lying on the floor, lit where it is.</summary>
    public void Glints(string glyphs, float density, bool onFloor, float ty, float tp, bool glow = false, float zMin = 1, float zMax = 99)
    {
        var r = C.Sub("glints" + glyphs);
        for (int cy = 0; cy < H; cy++)
            for (int cx = 0; cx < W; cx++)
            {
                float x = cx + 0.5f, y = cy + 0.5f;
                float z = Ho.DepthAt(x, y);
                if (!r.Chance(density / MathF.Max(1, z * 0.5f))) continue;
                if (z > Ho.ZMax || z < zMin || z > zMax || Ho.IsFloor(x, y) != onFloor) continue;
                ref var px = ref C.At(x, y);
                if (px.M != _rock && px.M != _floor) continue;
                float ex = (x - Ho.Vx) / Ho.A, ey = (y - Ho.Vy) / Ho.B;
                var (l, _, _) = LightOn(ex * z, ey * z, z, -ex, -ey, 0);
                float lum = glow ? 0.95f : Math.Clamp(0.3f + l * 0.9f, 0, 1);
                if (glow) C.Glow(x, y, (2f + 3f / z) * K, 0.25f, ty, tp);
                C.Stamp(cx, cy, glyphs[r.I(0, glyphs.Length)], lum, ty, tp);
            }
    }

    /// <summary>Stalactites from the roof and stalagmites from the floor, in the passage, each lit
    /// on the side its light comes from.</summary>
    public void Dripstone(int n, bool ice = false)
    {
        byte m = C.Mat("bdrip", ice ? Ramps.Ice : new[] { " ", ".", ":", "|", "¦", "‖" }, Edge.Contour, 5);
        var r = C.Sub("bdrip");
        for (int i = 0; i < n; i++)
        {
            float x = r.R(0, W);
            bool up = r.Chance(0.35f);
            float y = up ? H - 1 : 0, step = up ? -0.5f : 0.5f;
            while (y >= 0 && y < H && Ho.DepthAt(x, y) < 1.05f) y += step;
            if (y < 0 || y >= H) continue;
            float z = Ho.DepthAt(x, y);
            if (z > Ho.ZMax * 0.95f) continue;
            float len = r.R(2, 7) * K / MathF.Max(1, z * 0.5f), w = r.R(0.6f, 1.4f) * K / MathF.Max(1, z * 0.4f);
            float ex = (x - Ho.Vx) / Ho.A;
            float yy = y;
            C.Paint((float px, float py, ref Px p) =>
            {
                float t = up ? (yy - py) / len : (py - yy) / len;
                if (t < 0 || t > 1) return;
                float hw = w * (1 - t);
                float d = (px - x) / MathF.Max(hw, 0.1f);
                if (MathF.Abs(d) > 1) return;
                // The side towards the axis catches the light of the far end.
                float face = 0.35f + 0.65f * Math.Clamp(0.5f - d * MathF.Sign(ex) * 0.8f, 0, 1);
                float ey = (py - Ho.Vy) / Ho.B;
                var (l, ly, lp) = LightOn(ex * z, ey * z, z, -MathF.Sign(ex) * 0.7f, 0, -0.7f);
                p.M = m; p.L = l * face * 0.8f + 0.01f; p.Y = ly; p.P = MathF.Max(lp, ice ? 0.35f : 0.05f);
            }, x - w - 1, up ? y - len - 1 : y - 1, x + w + 1, up ? y + 1 : y + len + 1);
        }
        Ho.Notes.Add(ice ? "icicles" : "dripstone");
    }

    /// <summary>
    /// The dark shape nearest the viewer, standing against the light: a stalagmite, a boulder, a
    /// pillar, or bars. Black but for a rim on the side that faces the far end. <paramref name="side"/>
    /// is -1 for the left, 1 for the right.
    /// </summary>
    public void Near(Nearest kind, float side, float size = 1f)
    {
        if (kind == Nearest.None) return;
        byte m = C.Mat("bnear", new[] { " ", ".", ":", "%", "#" }, Edge.Contour, 9, bg: 0.6f);
        float o = R.R(0, 100);
        float bx = Ho.Vx + W * side * R.R(0.07f, 0.13f) * Spread;
        float rimDir = -MathF.Sign(side);  // the rim is on the side towards the middle
        float rimL = Ho.Lit switch
        {
            HollowLight.Mouth => 0.45f + 0.5f * Day,
            HollowLight.Shaft => 0.2f + 0.35f * Day,
            _ => 0.5f,
        };
        var (ty, tp) = Ho.Lit is HollowLight.Lamp ? (0.8f, 0.05f) : Ho.Lit == HollowLight.Glow ? (0.05f, 0.9f) : DayTint;
        Func<float, float, bool> inside;
        switch (kind)
        {
            case Nearest.Stalagmite:
                {
                    float hgt = (H - Ho.Vy - H * R.R(0.0f, 0.1f)) * size, bw = R.R(6f, 8.5f) * K * size;
                    float tipH = H * R.R(0.12f, 0.3f) * size * (R.Chance(0.5f) ? 1 : 0), tipW = R.R(2.5f, 4f) * K * size;
                    float tx = bx + side * R.R(3, 8) * K;
                    inside = (x, y) =>
                    {
                        float t = (H - y) / hgt;
                        if (t >= 0 && t <= 1)
                        {
                            float hw = bw * MathF.Pow(1 - t, 0.75f) * (1 + 0.18f * MathF.Sin(t * 11 + o)) + (N.Fbm(o + y * 0.4f, 1, 2) - 0.5f) * 1.2f;
                            if (MathF.Abs(x - bx) < hw) return true;
                        }
                        float s = y / tipH;
                        if (s >= 0 && s <= 1)
                        {
                            float hw = tipW * MathF.Pow(1 - s, 0.9f) * (1 + 0.2f * MathF.Sin(s * 9 + o * 2));
                            if (MathF.Abs(x - tx) < hw) return true;
                        }
                        return false;
                    };
                    Ho.Notes.Add("a stalagmite in front");
                    break;
                }
            case Nearest.Boulder:
                {
                    float rx = R.R(8, 12) * K * size, ry = H * R.R(0.2f, 0.3f) * size;
                    inside = (x, y) =>
                    {
                        float dx = (x - bx) / rx, dy = (y - H) / ry;
                        float a = MathF.Atan2(dy, dx);
                        float rr = 1 + (N.Fbm(o + a * 2, 2, 3) - 0.5f) * 0.4f;
                        return dx * dx + dy * dy < rr * rr;
                    };
                    Ho.Notes.Add("fallen rock");
                    break;
                }
            case Nearest.Pillar:
                {
                    float hw = R.R(2.8f, 4f) * K * size;
                    inside = (x, y) =>
                    {
                        float w = hw;
                        if (y > H - 2.2f * K || y < 2.2f * K) w *= 1.35f;   // base and capital
                        return MathF.Abs(x - bx) < w;
                    };
                    Ho.Notes.Add("a pillar");
                    break;
                }
            default:
                {
                    float gap = R.R(3.2f, 4.2f) * K;
                    float x0 = side < 0 ? 0 : W * 0.62f, x1 = side < 0 ? W * 0.38f : W;
                    inside = (x, y) =>
                    {
                        if (x < x0 || x > x1) return false;
                        float f = (x - x0) / gap; f -= MathF.Floor(f);
                        if (f < 0.24f) return true;
                        return MathF.Abs(y - H * 0.12f) < 0.7f || MathF.Abs(y - H * 0.88f) < 0.7f;
                    };
                    Ho.Notes.Add("bars");
                    break;
                }
        }
        C.Paint((float x, float y, ref Px p) =>
        {
            if (!inside(x, y)) return;
            // How near the lit edge: the rim, a half-lit band behind it, then the dark of the body.
            int edge = 0;
            if (!inside(x + rimDir * 2.6f, y)) edge = 1;
            if (!inside(x + rimDir * 1.4f, y)) edge = 2;
            if (!inside(x + rimDir * 0.6f, y) || (kind == Nearest.Boulder && !inside(x, y - 0.6f))) edge = 3;
            float n = N.Fbm(o + x * 0.7f, y * 0.9f, 2);
            float flute = kind == Nearest.Stalagmite ? 0.6f + 0.4f * MathF.Sin(x * 2.3f + n * 3) : 1;
            p.M = m;
            float k = edge switch { 3 => 1f, 2 => 0.5f, 1 => 0.2f, _ => 0f };
            p.L = 0.01f + rimL * k * (0.7f + 0.3f * n) * flute + 0.02f * n;
            p.Y = k > 0 ? ty : 0; p.P = k > 0 ? tp : 0.2f;
        });
    }

    /// <summary>
    /// The lip of rock nearest the viewer, all round the picture: a black, ragged frame to look out
    /// of, its inner edge catching the light. <paramref name="depth"/> is how far into the passage
    /// the lip reaches (1.1 a thin rim, 1.5 a heavy one).
    /// </summary>
    public void Lip(float depth = 1.25f, bool floorToo = false)
    {
        byte m = C.Mat("blip", new[] { " ", ".", ":", "%", "#" }, Edge.Contour, 8, bg: 0.6f);
        float o = R.R(0, 100);
        var (ty, tp) = Ho.Lit is HollowLight.Lamp ? (0.8f, 0.05f) : Ho.Lit == HollowLight.Glow ? (0.05f, 0.9f) : DayTint;
        float rimL = Ho.Lit == HollowLight.Mouth ? 0.3f + 0.35f * Day : 0.35f;
        Func<float, float, float> reach = (x, y) =>
        {
            float a = MathF.Atan2((y - Ho.Vy) / Ho.B, (x - Ho.Vx) / Ho.A);
            return depth * (0.9f + 0.25f * N.Fbm(o + a * 3.2f, 1, 4));
        };
        C.Paint((float x, float y, ref Px p) =>
        {
            if (!floorToo && Ho.IsFloor(x, y)) return;
            float z = Ho.DepthAt(x, y), r = reach(x, y);
            if (z > r) return;
            float edge = Math.Clamp(1 - (r - z) / 0.12f, 0, 1);
            float n = N.Fbm(o + x * 0.6f, y * 0.8f, 2);
            p.M = m; p.L = 0.01f + 0.015f * n + rimL * edge * edge; p.Y = edge > 0.2f ? ty : 0; p.P = edge > 0.2f ? tp : 0.25f;
        });
    }

    /// <summary>The first plane: big glyphs of what lies on the floor nearest the viewer, lit by
    /// what reaches them.</summary>
    public void Foreground(string glyphs, float density = 0.3f, int rows = 2, float ty = 0.3f, float tp = 0.05f)
    {
        var r = C.Sub("bfore" + glyphs);
        for (int cy = H - rows; cy < H; cy++)
            for (int cx = 0; cx < W; cx++)
            {
                if (!r.Chance(density)) continue;
                float x = cx + 0.5f, y = cy + 0.5f;
                if (!Ho.IsFloor(x, y)) continue;
                ref var px = ref C.At(x, y);
                if (px.M != _floor) continue;
                float ex = (x - Ho.Vx) / Ho.A, ey = (y - Ho.Vy) / Ho.B;
                float Z = 1 / MathF.Max(ey, 0.05f);
                var (l, ly, lp) = LightOn(ex * Z, 1, Z, 0, -0.7f, 0.7f);
                C.Stamp(cx, cy, glyphs[r.I(0, glyphs.Length)], Math.Clamp(0.25f + l * 1.1f, 0, 1), MathF.Max(ty * MathF.Min(1, l * 3), ly * 0.8f), MathF.Max(tp, lp * 0.8f));
            }
    }

    /// <summary>Small black shapes against the mouth's light (bats leaving, birds), and a few
    /// more on the roof near it. Same at every hour: they are the place's.</summary>
    public void Flyers(int n, string glyphs = "^vʌ")
    {
        var r = C.Sub("flyers");
        float mw = Ho.A * MouthSize / Ho.ZMax, mh = Ho.B * MouthSize / Ho.ZMax;
        for (int i = 0; i < n; i++)
        {
            bool out_ = r.Chance(0.75f);
            float x = Ho.Vx + r.R(-1, 1) * mw * (out_ ? 0.75f : 1.8f), y = Ho.Vy + r.R(-0.75f, out_ ? 0.2f : -1.8f) * mh;
            ref var px = ref C.At(x, y);
            bool onSky = px.M == _sky;
            C.Stamp((int)x, (int)y, glyphs[r.I(0, glyphs.Length)], onSky ? 0.04f : 0.55f, 0.1f, onSky ? 0.3f : 0.2f);
        }
    }

    /// <summary>Roots hanging through the hole a shaft falls from, lit where the shaft catches them.</summary>
    public void Roots(int n)
    {
        if (Ho.Lit != HollowLight.Shaft) return;
        byte m = C.Mat("broot", new[] { "." }, Edge.Linear, 7);
        var r = C.Sub("roots");
        float sx = Ho.Vx + ShaftX * Ho.A / ShaftZ, top = Ho.Vy - Ho.B / ShaftZ * 1.05f, w = Ho.A * 0.3f / ShaftZ;
        var (ty, tp) = DayTint;
        for (int i = 0; i < n; i++)
        {
            float x = sx + r.R(-1.6f, 1.6f) * w, len = r.R(0.2f, 0.7f) * (Ho.Vy - top + Ho.B * 0.3f);
            float lit = MathF.Abs(x - sx) < w ? 0.5f + 0.3f * Day : 0.2f;
            C.Curve(m, x, top - 1, x + r.R(-1.5f, 1.5f), top + len * 0.5f, x + r.R(-2, 2), top + len, 0.5f, 0.3f, lit, ty, tp);
        }
        Ho.Notes.Add("roots hanging");
    }

    /// <summary>A glyph set on the near face of a thing at (X, Y, Z) in the passage, lit as the
    /// face is: a cross on a tomb, a bung on a barrel.</summary>
    public void Mark(float X, float Y, float Z, char ch, float ty = 0.3f, float tp = 0.05f)
    {
        float x = Ho.Vx + X / Z * Ho.A, y = Ho.Vy + Y / Z * Ho.B;
        if (x < 0 || y < 0 || x >= W || y >= H) return;
        var (l, ly, lp) = LightOn(X, Y, Z, -MathF.Sign(X) * 0.5f, 0, -0.85f);
        C.Stamp((int)x, (int)y, ch, Math.Clamp(0.2f + l * 1.2f, 0, 1), MathF.Max(ty * MathF.Min(1, l * 2), ly), MathF.Max(tp, lp));
    }

    /// <summary>Stars in the mouth at night, from a stream of their own.</summary>
    public void MouthStars()
    {
        if (Ho.Lit != HollowLight.Mouth || Tod is Tod.Day or Tod.Dawn) return;
        var r = C.Sub("mouthstars");
        for (int i = 0; i < 40; i++)
        {
            float x = r.R(0, W), y = r.R(0, H);
            float b = r.F();
            if (Tod == Tod.Dusk && b < 0.7f) continue;
            ref var px = ref C.At(x, y);
            if (px.M != _sky) continue;
            C.Stamp((int)x, (int)y, b > 0.9f ? '*' : b > 0.6f ? '+' : '·', 0.5f + b * 0.5f, 0, 0.4f);
        }
    }
}

public static class UnderKit
{
    /// <summary>A bore on the hollow, with its section and light set up.</summary>
    public static Bore Bore(Hollow h, WallKind walls, FloorKind floor, float ragged, HollowLight lit)
    {
        h.Ragged = ragged; h.Lit = lit;
        return new Bore(h) { Walls = walls, Floor = floor };
    }

    /// <summary>Which side the nearest thing stands on, -1 or 1.</summary>
    public static float Side(Hollow h) => h.R.Chance(0.5f) ? -1 : 1;

    /// <summary>
    /// Where the eye stands. 1: in the middle of the passage at a man's height, the far end a little
    /// above the middle of the picture. 2: low and to one side, the far end low and off centre, near,
    /// big. 3: high, looking down a long floor to a small far end.
    /// </summary>
    public static void Eye(Hollow h, int eye, float side, float z0, float z1)
    {
        var r = h.R;
        float a = r.R(0, 1), b = r.R(0, 1), c = r.R(z0, z1);
        switch (eye)
        {
            case 2:
                h.Vx = h.W * (0.5f - side * (0.16f + 0.06f * a)); h.Vy = h.H * (0.54f + 0.06f * b); h.A *= 1.15f; h.ZMax = c * 0.85f;
                break;
            case 3:
                h.Vx = h.W * (0.4f + 0.2f * a); h.Vy = h.H * (0.3f + 0.05f * b); h.B *= 1.1f; h.ZMax = c * 1.35f;
                break;
            default:
                h.Vx = h.W * (0.42f + 0.16f * a); h.Vy = h.H * (0.4f + 0.06f * b); h.ZMax = c;
                break;
        }
    }

    /// <summary>A mine's timber sets, every so far along: two posts and a cap, lit face by face.</summary>
    public static void Timbers(Bore b, float every, float from, bool props = false)
    {
        byte m = b.Mat("timber", Ramps.Wood, Edge.Box, 6);
        float zEnd = b.Ho.ZMax * 2.2f;
        for (float z = from; z < zEnd; z += every)
        {
            float t = 0.13f;
            b.Box(m, 0.78f, 0.93f, -0.82f, 1.1f, z, z + t, 1.1f, 0.5f, 0, grain: true);
            b.Box(m, -0.93f, -0.78f, -0.82f, 1.1f, z, z + t, 1.1f, 0.5f, 0, grain: true);
            if (!props) b.Box(m, -0.93f, 0.93f, -0.98f, -0.8f, z, z + t, 1.1f, 0.5f, 0, grain: true);
        }
        b.Ho.Notes.Add("timbered");
    }

    /// <summary>The dead shelved in the walls: two tiers of tombs down both sides.</summary>
    public static void Loculi(Bore b, float every)
    {
        byte m = b.Mat("tomb", new[] { " ", ".", ":", "=", "≡", "▒" }, Edge.Contour, 6);
        float zEnd = b.Ho.ZMax * 2f;
        int k = 0;
        for (float z = 1.15f; z < zEnd; z += every, k++)
            foreach (float s in new[] { -1f, 1f })
                foreach (var (y0, y1) in new[] { (0.12f, 0.48f), (-0.5f, -0.14f) })
                {
                    float x0 = s > 0 ? 0.62f : -0.98f, x1 = s > 0 ? 0.98f : -0.62f;
                    b.Box(m, x0, x1, y0, y1, z, z + every * 0.82f, 1f, 0.15f, 0.05f);
                }
        b.Ho.Notes.Add("tombs in the walls");
    }

    /// <summary>A stone coffin lying along the passage near the viewer, its lid catching the lamp.</summary>
    public static void Sarcophagus(Bore b, float x, float z)
    {
        byte m = b.Mat("sarco", new[] { " ", ".", ":", "=", "≡", "▓" }, Edge.Contour, 7);
        b.Box(m, x - 0.3f, x + 0.3f, 0.52f, 1.05f, z, z + 1.5f, 1f, 0.15f, 0.05f);
        b.Box(m, x - 0.35f, x + 0.35f, 0.44f, 0.53f, z - 0.05f, z + 1.55f, 1.2f, 0.2f, 0.05f);
        b.Ho.Notes.Add("a stone coffin");
    }

    /// <summary>Barrels down one side of a vault, their heads to the aisle, one or two tiers.</summary>
    public static void Barrels(Bore b, float side, int tiers)
    {
        byte m = b.Mat("barrel", new[] { " ", ".", "o", "O", "0", "@" }, Edge.Contour, 6);
        byte rack = b.Mat("rack", Ramps.Wood, Edge.Box, 5);
        float x = side * 0.74f;
        for (int t = 0; t < tiers; t++)
            for (float z = 1.4f; z < b.Ho.ZMax * 2f; z += 0.78f)
                b.Disc(m, x, 0.62f - t * 0.72f, z, 0.35f, 1.2f, 0.6f, 0.02f);
        // The rack they lie on, a beam running the length of the row.
        b.Box(rack, side > 0 ? 0.6f : -1f, side > 0 ? 1f : -0.6f, 0.97f, 1.05f, 1.2f, b.Ho.ZMax * 2.2f, 0.9f, 0.5f, 0f);
    }

    /// <summary>Steps rising along the passage to the door at its head: the treads lit from the door,
    /// the risers dark, in bands to the light as the crop's rows.</summary>
    public static void Steps(Bore b, int n)
    {
        byte m = b.Mat("steps", Ramps.Flags, Edge.Contour, 6);
        float zTop = b.Ho.ZMax, run = (zTop - 1.05f) / n, rise = 0.62f / n;
        for (int k = 0; k < n; k++)
            b.Box(m, -1f, 1f, 1 - (k + 1) * rise, 2f, 1.05f + k * run, zTop + 3, 1.1f, 0.3f, 0.05f);
    }
}
