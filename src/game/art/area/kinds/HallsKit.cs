#nullable disable
namespace Cathedral.Game.AreaArt;

/// <summary>What fills an opening of a <see cref="Hall"/>.</summary>
public enum HallOpen { Glass, Dark, Outside, Fire, Niche, Water }

/// <summary>
/// The halls' kit: a room drawn as a true one-point perspective, ray cast. The eye stands in a box
/// (floor, two side walls, a flat or vaulted ceiling, the back wall at Z = 1) and every sub-pixel
/// is traced to the surface it meets, so the floor's joints, the wall courses and the vault's ribs
/// all run to the one vanishing point and grow finer toward it, as the crop field's rows do. Light
/// is one model in three dimensions: shafts of the hour through the openings (each a hard-edged
/// patch on whatever it falls on, and a beam in the dusty air), and points (a fire, a candle, a
/// lamp) falling off with distance. Things are boxes and upright cylinders, traced against a depth
/// buffer, so a table near the eye is a big dark mass cut by the frame and the far one a small lit
/// block, with no painter's order to get wrong.
///
/// <para>Positions are given as a fraction across the hall (0 the left wall, 1 the right) and a
/// depth (0 the back wall, 1 the picture's foot; past 1 is nearer still, cut by the frame), sizes
/// in metres. The scale comes from the eye: the eye is 1.6 m above the floor.</para>
/// </summary>
public sealed class Hall
{
    public readonly Room Rm;
    public readonly Canvas C;
    public readonly Rng R;
    public readonly Noise N;
    public readonly Light Li;
    public readonly int W, H;
    public readonly float F, Vx, Vy;
    /// <summary>The planes: side walls X = Xl / Xr, floor Y = Yf (down is +Y), springing line Y = Yc,
    /// the back wall Z = 1. Rise is the vault's height above Yc (0: a flat ceiling).</summary>
    public readonly float Xl, Xr, Yf, Yc, Rise, Xm, Hw;
    /// <summary>Units per metre.</summary>
    public readonly float M;
    /// <summary>The depth of the floor at the picture's foot.</summary>
    public readonly float Zn;
    public float Amb, AmbY, AmbP;
    public float HazeK = 1f;
    /// <summary>How much of the ambient light is left at the eye (1: even, 0.3: a dark foreground).</summary>
    public float DepthLight = 0.6f;
    readonly float[] _z;
    readonly byte[] _face;
    public readonly List<Lamp> Lamps = new();
    public readonly List<Sun> Suns = new();
    public readonly List<Opening> Openings = new();
    public List<string> Notes => Rm.Notes;

    public enum Face : byte { None, Floor, Ceil, Left, Right, Back, Thing }

    public sealed class Lamp { public float X, Y, Z, R, S, Ty, Tp; }

    /// <summary>The light of the hour through the openings of one plane, travelling along D.</summary>
    public sealed class Sun
    {
        public Face Plane; public float Dx, Dy, Dz, S, Ty, Tp, Haze;
        public readonly List<Opening> Holes = new();
    }

    public sealed class Opening
    {
        public Face Face; public float U0, U1, V0, V1; public bool Arch; public HallOpen Kind;
        /// <summary>Upright bars (mullions, or a cell's iron) and a transom across: they stand in the glass and in the shaft.</summary>
        public int Mullions = 1; public bool Transom = true; public float BarW = 0.09f;
        /// <summary>How far down the opening the bars reach (a portcullis half raised).</summary>
        public float BarTo = 1f;
        public bool Bar(float u, float v)
        {
            float fu = (u - U0) / (U1 - U0), fv = (v - V0) / (V1 - V0);
            if (fv > BarTo) return false;
            if (Mullions > 0) { float k = fu * (Mullions + 1); float fk = k - MathF.Floor(k); if (fk < BarW || fk > 1 - BarW) return k > 0.5f && k < Mullions + 0.5f; }
            return Transom && MathF.Abs(fv - 0.55f) < BarW * 0.4f;
        }
    }

    /// <summary>A surface: two materials (the stone and its joints) and the pattern choosing between them.</summary>
    public sealed class Surf
    {
        public byte A, B;
        /// <summary>The material of a thing's upright faces, when they differ from its top.</summary>
        public byte Side;
        public float Albedo = 1f, Ty, Tp;
        /// <summary>(u, v in metres, face) → albedo; negative picks the second material (the joint).</summary>
        public Func<float, float, Face, float> Pat;
    }

    public Surf Wall, Floor, Ceil, BackWall;

    /// <param name="horizon">the vanishing point's height, a fraction of the picture</param>
    /// <param name="backW">the back wall's width, a fraction of the picture (small: a long hall)</param>
    /// <param name="backH">the back wall's height up to the springing line, a fraction of the picture</param>
    /// <param name="eye">the eye's height as a fraction of the wall's (0.2: a tall hall, 0.6: a low room)</param>
    /// <param name="vx">the vanishing point across the picture</param>
    /// <param name="lat">where the eye stands across the hall (0.5 the middle)</param>
    /// <param name="rise">the vault's rise as a fraction of the half-width (0 flat, 1 a round barrel)</param>
    public Hall(Room r, float horizon, float backW, float backH, float eye, float vx = 0.5f, float lat = 0.5f, float rise = 0f)
    {
        Rm = r; C = r.C; R = r.R; N = r.N; Li = r.Li; W = r.W; H = r.H;
        F = W * 0.5f;
        Vx = W * vx; Vy = H * horizon;
        float bh = H * backH, bw = W * backW;
        float floorY = Vy + eye * bh, by0 = floorY - bh, bx0 = Vx - bw * lat;
        Xl = (bx0 - Vx) / F; Xr = (bx0 + bw - Vx) / F; Yf = (floorY - Vy) / F; Yc = (by0 - Vy) / F;
        Xm = (Xl + Xr) / 2; Hw = (Xr - Xl) / 2; Rise = rise * Hw;
        M = Yf / 1.6f;
        Zn = MathF.Min(1, F * Yf / (H - Vy));
        r.BX0 = bx0; r.BX1 = bx0 + bw; r.BY0 = by0; r.FloorY = floorY; r.Vx = Vx; r.Vy = Vy;
        _z = new float[C.PW * C.PH];
        _face = new byte[C.PW * C.PH];
        Array.Fill(_z, 99f);
        (Amb, AmbY, AmbP) = Li.Tod switch
        {
            Tod.Day => (0.46f, 0.1f, 0f),
            Tod.Dawn => (0.38f, 0.25f, 0.15f),
            Tod.Dusk => (0.3f, 0.12f, 0.4f),
            _ => (0.18f, 0f, 0.55f),
        };
    }

    // ── Where things are ──

    public float XOf(float a) => Xl + a * (Xr - Xl);
    public float ZOf(float d) => 1 - d * (1 - Zn);
    public float YUp(float m) => Yf - m * M;
    public float Sx(float X, float Z) => Vx + F * X / Z;
    public float Sy(float Y, float Z) => Vy + F * Y / Z;
    /// <summary>Cells per metre at depth Z.</summary>
    public float CellsPerM(float Z) => F * M / Z;

    // ── Surfaces ──

    byte Mat(string name, string[] ramp, Edge e, int z, float bg = 1f) => C.Mat(name + C.Mats.Count, ramp, e, z, bg: bg);

    public static readonly string[] Joint = { " ", " ", ".", "·", ":" };

    public Surf Ashlar(float course = 0.6f, float block = 1.3f, string[] ramp = null) => new()
    {
        A = Mat("ashlar", ramp ?? Ramps.Stone, Edge.None, 1), B = Mat("joint", Joint, Edge.None, 1), Ty = 0.05f, Tp = 0.03f,
        Pat = (u, v, f) =>
        {
            float cv = v / course; int row = (int)MathF.Floor(cv);
            float cu = u / block + (row & 1) * 0.5f; int col = (int)MathF.Floor(cu);
            float fv = cv - row, fu = cu - col;
            if (fv < 0.12f || fu < 0.06f) return -0.5f;
            return 0.75f + 0.35f * N.H(col, row) + 0.15f * N.Value(u * 3, v * 3);
        },
    };

    public Surf Brick() => Ashlar(0.16f, 0.45f, Ramps.Stone);

    public Surf Plaster(float timber = 0f) => new()
    {
        A = Mat("plaster", Ramps.Plaster, Edge.None, 1), B = Mat("timber", Ramps.Wood, Edge.None, 2), Ty = 0.08f, Tp = 0.03f,
        Pat = (u, v, f) =>
        {
            if (timber > 0)
            {
                float pu = u / timber; float fu = pu - MathF.Floor(pu);
                float rv = MathF.Abs(v - YUp(1.1f) / M);
                if (fu < 0.1f || rv < 0.12f) return -(0.5f + 0.2f * N.Fbm(u * 4, v, 2));
            }
            return 0.7f + 0.4f * N.Fbm(u * 0.8f + 7, v * 0.8f, 3);
        },
    };

    public Surf Planks(float board = 0.25f, bool upright = true) => new()
    {
        A = Mat("planks", Ramps.Wood, Edge.None, 1), B = Mat("seam", Joint, Edge.None, 1), Ty = 0.4f, Tp = 0.02f,
        Pat = (u, v, f) =>
        {
            float a = upright ? u : v, b = upright ? v : u;
            float k = a / board, fk = k - MathF.Floor(k);
            if (fk < 0.1f) return -0.4f;
            return 0.65f + 0.3f * N.H((int)MathF.Floor(k), 3) + 0.25f * N.Fbm(a * 2, b * 0.3f, 2);
        },
    };

    public Surf Rock() => new()
    {
        A = Mat("rock", Ramps.Rock, Edge.None, 1), B = Mat("crack", Joint, Edge.None, 1), Ty = 0.04f, Tp = 0.06f,
        Pat = (u, v, f) =>
        {
            var (d1, d2, id) = N.Voronoi(u * 0.9f, v * 1.2f);
            if (d2 - d1 < 0.08f) return -0.5f;
            return 0.55f + 0.45f * ((id >> 5) & 0xFF) / 255f;
        },
    };

    /// <summary>Flagstones: rows running to the vanishing point, staggered joints across them.</summary>
    public Surf Flags(float size = 0.9f) => new()
    {
        A = Mat("flags", Ramps.Flags, Edge.None, 2, 1.2f), B = Mat("fjoint", Joint, Edge.None, 2), Ty = 0.05f, Tp = 0.03f,
        Pat = (u, v, f) =>
        {
            float cu = u / size; int col = (int)MathF.Floor(cu);
            float cv = v / (size * 1.3f) + N.H(col, 9) * 0.7f; int row = (int)MathF.Floor(cv);
            float fu = cu - col, fv = cv - row;
            if (fu < 0.07f || fv < 0.07f) return -0.45f;
            return 0.7f + 0.3f * N.H(col, row) + 0.2f * N.Fbm(u * 2, v * 2, 2);
        },
    };

    /// <summary>A checker of tiles in perspective: the sharpest two-material pattern there is.</summary>
    public Surf Tiles(float size = 1.3f) => new()
    {
        A = Mat("tile", Ramps.Flags, Edge.None, 2, 1.3f), B = Mat("tile2", new[] { " ", ".", ":", "∙", "▪" }, Edge.None, 2), Ty = 0.05f, Tp = 0.08f,
        Pat = (u, v, f) =>
        {
            int a = (int)MathF.Floor(u / size), b = (int)MathF.Floor(v / size);
            float g = 0.85f + 0.2f * N.Value(u * 2, v * 2);
            return ((a + b) & 1) == 0 ? g : -0.3f * g;
        },
    };

    /// <summary>Boards running away from the eye, their end joints staggered.</summary>
    public Surf Boards(float board = 0.3f) => new()
    {
        A = Mat("boards", Ramps.Wood, Edge.None, 2, 1.2f), B = Mat("bseam", Joint, Edge.None, 2), Ty = 0.45f, Tp = 0.02f,
        Pat = (u, v, f) =>
        {
            float k = u / board; int col = (int)MathF.Floor(k); float fk = k - col;
            float e = v / 3.5f + N.H(col, 4); float fe = e - MathF.Floor(e);
            if (fk < 0.1f || fe < 0.02f) return -0.4f;
            return 0.6f + 0.25f * N.H(col, (int)MathF.Floor(e)) + 0.3f * N.Fbm(u * 4, v * 0.5f, 2);
        },
    };

    public Surf Earth(string[] ramp = null) => new()
    {
        A = Mat("earth", ramp ?? Ramps.Soil, Edge.None, 2, 1.2f), B = Mat("rut", Joint, Edge.None, 2), Ty = 0.3f, Tp = 0.05f,
        Pat = (u, v, f) =>
        {
            float n = N.Fbm(u * 0.7f + 3, v * 0.5f, 3);
            float streak = MathF.Sin(u * 2.3f + N.Fbm(u * 0.3f, v * 0.2f, 2) * 4);
            return streak > 0.85f ? -0.4f : 0.5f + 0.6f * n;
        },
    };

    /// <summary>A barrel vault's ribs across it and its ridge rib along the crown.</summary>
    public Surf Ribbed(float bay = 3f, string[] ramp = null) => new()
    {
        A = Mat("vault", ramp ?? Ramps.Stone, Edge.None, 1), B = Mat("rib", new[] { " ", ".", "-", "=", "≡" }, Edge.None, 3), Ty = 0.05f, Tp = 0.05f,
        Pat = (u, v, f) =>
        {
            float b = v / bay, fb = b - MathF.Floor(b);
            float ridge = MathF.Abs(u - Xm / M);
            if (fb < 0.09f || ridge < 0.15f) return -1.5f;
            return 0.45f + 0.25f * N.Fbm(u * 1.5f, v * 1.5f, 2);
        },
    };

    /// <summary>Joists crossing a flat ceiling: dark bars, their undersides lit.</summary>
    public Surf Joists(float every = 1.2f) => new()
    {
        A = Mat("ceil", Ramps.Wood, Edge.None, 1), B = Mat("joist", Ramps.Bark, Edge.None, 3), Ty = 0.35f, Tp = 0.05f,
        Pat = (u, v, f) =>
        {
            float b = v / every, fb = b - MathF.Floor(b);
            if (fb < 0.22f) return -(0.5f + 0.5f * fb / 0.22f);
            return 0.35f + 0.2f * N.Fbm(u, v * 2, 2);
        },
    };

    // ── Openings and light ──

    /// <summary>How far the room is lit by its windows rather than its air (0: the kit as the halls have
    /// it; 1: a working room of a house, see <see cref="Daylit"/>).</summary>
    float _daylit;

    /// <summary>A room lit by its windows, as a house's rooms are: by day and at dawn and dusk the air of
    /// the room sinks, the sun comes in lower so its patch lies well out on the floor and its shaft stands
    /// in the air, and the glass it comes through glows with it. The night is left as it was: the room's
    /// own lights are its light then. Call it before the openings, whose suns read it.</summary>
    public void Daylit(float k = 1f)
    {
        _daylit = k;
        if (Li.Dark) return;
        Amb *= 1 - 0.5f * k;
        HazeK *= 1 + 1.2f * k;
    }

    /// <summary>The light of the hour through openings: direction and strength by the hour.</summary>
    Sun SunFor(Face plane, float across, float toward)
    {
        // A low sun at dawn and dusk lays long shafts; noon falls steeply.
        float drop = Li.Tod switch { Tod.Day => 1.25f, Tod.Night => 1f, _ => 0.6f };
        // A room lit by its windows takes the noon sun lower, so its patch is out on the floor, not under
        // the sill; dawn and dusk keep their own, lower still, so the hours stay apart.
        if (plane != Face.Ceil && Li.Tod == Tod.Day) drop += (0.8f - drop) * _daylit;
        float dx = 0, dz = 0;
        switch (plane)
        {
            case Face.Left: dx = 1; dz = toward; break;
            case Face.Right: dx = -1; dz = toward; break;
            case Face.Back: dz = -1; dx = across; break;
            case Face.Ceil: dz = toward; dx = across; drop = 2.2f; break;
        }
        float n = MathF.Sqrt(dx * dx + drop * drop + dz * dz);
        var (s, ty, tp) = Li.Tod switch
        {
            Tod.Day => (0.9f, 0.6f, 0f),
            Tod.Dawn => (0.85f, 0.9f, 0.1f),
            Tod.Dusk => (0.75f, 0.85f, 0.3f),
            _ => (0.3f, 0f, 0.8f),
        };
        // The sun of a room lit by its windows is the old rooms' deep gold, not the pale of the halls.
        if (!Li.Dark) s *= 1 + 0.35f * _daylit;
        if (Li.Tod == Tod.Day) ty += (0.95f - ty) * 0.8f * _daylit;
        var sun = new Sun { Plane = plane, Dx = dx / n, Dy = drop / n, Dz = dz / n, S = s, Ty = ty, Tp = tp, Haze = Li.Dark ? 0.12f : 0.3f };
        Suns.Add(sun);
        return sun;
    }

    /// <summary>Windows down one side wall (-1 left, +1 right), evenly spaced between depths d0 and d1;
    /// the hour's light comes through them in shafts across the floor.</summary>
    public void SideWindows(int side, int n, float d0, float d1, float sill, float head, float width, bool arch = true, float toward = -0.4f, bool bars = true, bool light = true)
    {
        var face = side < 0 ? Face.Left : Face.Right;
        var sun = light ? SunFor(face, 0, toward) : null;
        for (int i = 0; i < n; i++)
        {
            float d = n == 1 ? (d0 + d1) / 2 : d0 + (d1 - d0) * i / (n - 1);
            float z = ZOf(d), hw = width * M / 2;
            var o = new Opening { Face = face, U0 = z - hw, U1 = z + hw, V0 = YUp(head), V1 = YUp(sill), Arch = arch, Kind = HallOpen.Glass, Mullions = bars ? 1 : 0, Transom = bars };
            Openings.Add(o);
            sun?.Holes.Add(o);
        }
    }

    /// <summary>A window in the back wall at fraction a across, its shaft falling toward the eye.</summary>
    public Opening BackWindow(float a, float sill, float head, float width, bool arch = true, float across = 0f, bool bars = true, bool light = true)
    {
        float x = XOf(a), hw = width * M / 2;
        var o = new Opening { Face = Face.Back, U0 = x - hw, U1 = x + hw, V0 = YUp(head), V1 = YUp(sill), Arch = arch, Kind = HallOpen.Glass, Mullions = bars ? 1 : 0, Transom = bars };
        Openings.Add(o);
        if (light) SunFor(Face.Back, across, 0).Holes.Add(o);
        return o;
    }

    /// <summary>An opening in the back wall: a door to the outside's light, a dark passage, a niche.</summary>
    public Opening BackOpening(float a, float width, float height, HallOpen kind, bool arch = true, float sill = 0f)
    {
        float x = XOf(a), hw = width * M / 2;
        var o = new Opening { Face = Face.Back, U0 = x - hw, U1 = x + hw, V0 = YUp(sill + height), V1 = YUp(sill), Arch = arch, Kind = kind, Mullions = 0, Transom = false };
        Openings.Add(o);
        if (kind == HallOpen.Outside && !Li.Dark)
        {
            var s = SunFor(Face.Back, 0, 0); s.S *= 0.8f; s.Haze *= 0.7f;
            // Light from an open door is the sky's as much as the sun's: it runs far along the floor.
            float n = MathF.Sqrt(0.16f + 1); s.Dx = 0; s.Dy = 0.4f / n; s.Dz = -1 / n;
            s.Holes.Add(o);
        }
        return o;
    }

    /// <summary>Let the hour's light in through an opening already made.</summary>
    public void LightThrough(Opening o, float toward = -0.3f) => SunFor(o.Face, 0, toward).Holes.Add(o);

    /// <summary>An opening on a side wall at depth d.</summary>
    public Opening SideOpening(int side, float d, float width, float height, HallOpen kind, bool arch = true, float sill = 0f)
    {
        float z = ZOf(d), hw = width * M / 2;
        var o = new Opening { Face = side < 0 ? Face.Left : Face.Right, U0 = z - hw, U1 = z + hw, V0 = YUp(sill + height), V1 = YUp(sill), Arch = arch, Kind = kind, Mullions = 0, Transom = false };
        Openings.Add(o);
        return o;
    }

    /// <summary>An opening in a flat ceiling (a smoke hole, the observatory's slot) letting the light fall straight down.</summary>
    public void Skylight(float a0, float a1, float d0, float d1, bool light = true)
    {
        var o = new Opening { Face = Face.Ceil, U0 = XOf(a0), U1 = XOf(a1), V0 = ZOf(d1), V1 = ZOf(d0), Kind = HallOpen.Glass, Mullions = 0, Transom = false };
        Openings.Add(o);
        if (light) SunFor(Face.Ceil, 0.15f, -0.2f).Holes.Add(o);
    }

    public Lamp Point(float X, float Y, float Z, float reachM, float s, float ty = 1f, float tp = 0f)
    {
        var l = new Lamp { X = X, Y = Y, Z = Z, R = reachM * M, S = s, Ty = ty, Tp = tp };
        Lamps.Add(l);
        return l;
    }

    static bool InHole(float u, float v, float u0, float u1, float v0, float v1, bool arch)
    {
        if (u < u0 || u > u1 || v < v0 || v > v1) return false;
        if (!arch) return true;
        float rad = (u1 - u0) / 2, cy = v0 + rad;
        if (v >= cy) return true;
        float du = (u - (u0 + rad)) / rad, dv = (v - cy) / rad;
        return du * du + dv * dv <= 1;
    }

    /// <summary>How much of a sun reaches the point.</summary>
    public float SunAt(Sun s, float X, float Y, float Z)
    {
        float t, u, v;
        switch (s.Plane)
        {
            case Face.Left: t = (X - Xl) / s.Dx; if (t < 0) return 0; u = Z - t * s.Dz; v = Y - t * s.Dy; break;
            case Face.Right: t = (X - Xr) / s.Dx; if (t < 0) return 0; u = Z - t * s.Dz; v = Y - t * s.Dy; break;
            case Face.Back: t = (Z - 1) / s.Dz; if (t < 0) return 0; u = X - t * s.Dx; v = Y - t * s.Dy; break;
            default: t = (Y - Yc) / s.Dy; if (t < 0) return 0; u = X - t * s.Dx; v = Z - t * s.Dz; break;
        }
        foreach (var h in s.Holes) if (InHole(u, v, h.U0, h.U1, h.V0, h.V1, h.Arch)) return h.Bar(u, v) ? 0 : 1;
        return 0;
    }

    /// <summary>The light at a point with normal n, and its tint.</summary>
    public (float l, float y, float p) Lit(float X, float Y, float Z, float nx, float ny, float nz, float ambK = 1f)
    {
        // The room's own light gathers toward its far end: the eye stands in the dark.
        float amb = Amb * ambK * (DepthLight + (1 - DepthLight) * MathF.Min(1, Z));
        float l = amb, wy = amb * AmbY, wp = amb * AmbP;
        foreach (var a in Lamps)
        {
            float dx = a.X - X, dy = a.Y - Y, dz = a.Z - Z;
            float d2 = (dx * dx + dy * dy + dz * dz) / (a.R * a.R);
            if (d2 >= 1) continue;
            float d = MathF.Sqrt(dx * dx + dy * dy + dz * dz) + 1e-5f;
            float face = MathF.Max(0.2f, (nx * dx + ny * dy + nz * dz) / d);
            float k = (1 - d2) * (1 - d2) * a.S * face;
            l += k; wy += k * a.Ty; wp += k * a.Tp;
        }
        foreach (var s in Suns)
        {
            float face = -(nx * s.Dx + ny * s.Dy + nz * s.Dz);
            if (face <= 0) continue;
            float k = SunAt(s, X, Y, Z) * s.S * (0.35f + 0.65f * face);
            l += k; wy += k * s.Ty; wp += k * s.Tp;
        }
        return (l, MathF.Min(1, wy / l), MathF.Min(1, wp / l));
    }

    /// <summary>The tone curve: the half-lit middle lifted so its pattern reads, the lit kept brightest.</summary>
    public float ToneK = 0.55f;
    public float Tone(float x) => x * (1 + ToneK) / (x + ToneK);

    // ── The shell ──

    (Face f, float t) Trace(float dx, float dy)
    {
        float t = 1; Face f = Face.Back;
        if (dx < 0) { float tl = Xl / dx; if (tl < t) { t = tl; f = Face.Left; } }
        else if (dx > 0) { float tr = Xr / dx; if (tr < t) { t = tr; f = Face.Right; } }
        if (dy > 0) { float tf = Yf / dy; if (tf < t) { t = tf; f = Face.Floor; } }
        else if (dy < 0)
        {
            float tc = Yc / dy;
            if (tc < t)
            {
                if (Rise <= 0) { t = tc; f = Face.Ceil; }
                else
                {
                    float a = dx * dx / (Hw * Hw) + dy * dy / (Rise * Rise);
                    float b = -2 * (dx * Xm / (Hw * Hw) + dy * Yc / (Rise * Rise));
                    float c = Xm * Xm / (Hw * Hw) + Yc * Yc / (Rise * Rise) - 1;
                    float disc = b * b - 4 * a * c;
                    if (disc > 0)
                    {
                        float t2 = (-b + MathF.Sqrt(disc)) / (2 * a);
                        if (t2 < t) { t = t2; f = Face.Ceil; }
                    }
                }
            }
        }
        return (f, t);
    }

    /// <summary>Paint the shell: walls, floor, ceiling and the openings in them.</summary>
    readonly List<Action> AfterShell = new();

    public void Shell()
    {
        Wall ??= Ashlar(); Floor ??= Flags(); Ceil ??= Rise > 0 ? Ribbed() : Joists(); BackWall ??= Wall;
        byte glass = Mat("glass", Sky.SkyRamp, Edge.None, 2, 1.8f);
        byte lead = Mat("lead", new[] { " ", ".", "|", "+" }, Edge.None, 3);
        byte dark = Mat("dark", Ramps.Dark, Edge.Contour, 2);
        byte outside = Mat("outside", Sky.SkyRamp, Edge.Contour, 2, 1.8f);
        byte water = Mat("water", Ramps.Water, Edge.Contour, 3, 1.3f);
        float o = R.R(0, 100);
        int pw = C.PW;
        // The glass a sun comes through, in a room lit by its windows, glows with that sun.
        var sunlit = new Dictionary<Opening, Sun>();
        if (_daylit > 0 && !Li.Dark)
            foreach (var sn in Suns) foreach (var hole in sn.Holes) sunlit.TryAdd(hole, sn);
        C.Paint((float sx, float sy, ref Px p) =>
        {
            float dx = (sx - Vx) / F, dy = (sy - Vy) / F;
            var (f, t) = Trace(dx, dy);
            float X = dx * t, Y = dy * t, Z = t;
            int idx = (int)(sy * Canvas.S) * pw + (int)(sx * Canvas.S);
            _z[idx] = Z; _face[idx] = (byte)f;
            float u, v, nx = 0, ny = 0, nz = 0; Surf s;
            switch (f)
            {
                case Face.Floor: u = X; v = Z; ny = -1; s = Floor; break;
                case Face.Left: u = Z; v = Y; nx = 1; s = Wall; break;
                case Face.Right: u = Z; v = Y; nx = -1; s = Wall; break;
                case Face.Back: u = X; v = Y; nz = -1; s = BackWall; break;
                default:
                    u = X; v = Z; s = Ceil;
                    if (Rise > 0) { nx = (Xm - X) / (Hw * Hw); ny = (Yc - Y) / (Rise * Rise); float nn = MathF.Sqrt(nx * nx + ny * ny); nx /= nn; ny /= nn; }
                    else ny = 1;
                    break;
            }
            foreach (var op in Openings)
            {
                if (op.Face != f || !InHole(u, v, op.U0, op.U1, op.V0, op.V1, op.Arch)) continue;
                float hv = (v - op.V0) / (op.V1 - op.V0);
                switch (op.Kind)
                {
                    case HallOpen.Glass:
                    {
                        var (gl, gy, gp) = Sky.At(Li.Tod, 0.35f + 0.6f * hv);
                        bool bar = op.Bar(u, v);
                        if (!bar && sunlit.TryGetValue(op, out var through))
                        {
                            // Gold where the sun stands in the pane, toward its head: lit, not white, or the
                            // tint is lost at the top of the ramp and the pane reads as cream.
                            float k = _daylit * (0.75f + 0.25f * (1 - hv));
                            gl += (0.6f + 0.08f * (1 - hv) - gl) * k; gy += (through.Ty - gy) * k; gp += (through.Tp - gp) * k * 0.6f;
                        }
                        p.M = bar ? lead : glass; p.L = bar ? 0.08f : MathF.Min(1, gl * 1.25f + 0.12f); p.Y = gy; p.P = gp; return;
                    }
                    case HallOpen.Outside:
                    {
                        var (gl, gy, gp) = Sky.At(Li.Tod, 0.8f + 0.2f * hv);
                        if (op.Bar(u, v)) { p.M = lead; p.L = 0.06f; p.Y = 0; p.P = 0.2f; return; }
                        p.M = outside; p.L = MathF.Min(1, gl * 1.3f + 0.1f); p.Y = gy; p.P = gp; return;
                    }
                    case HallOpen.Dark: case HallOpen.Fire:
                        p.M = dark; p.L = 0.02f; p.Y = 0; p.P = 0.3f; _z[idx] = Z + 0.3f; return;
                    case HallOpen.Water:
                    {
                        float rip = N.Fbm(o + u / M * 0.6f, v / M * 2.2f, 3);
                        var (wl, wy, wp) = Lit(X, Y, Z, 0, -1, 0);
                        p.M = water; p.L = Tone((0.25f + 0.55f * rip) * wl * 0.9f) + 0.02f; p.Y = wy; p.P = MathF.Max(wp, 0.25f);
                        // The still water mirrors the far wall: the eye's ray bounced off the surface,
                        // carried on to Z = 1, and broken by the ripples into bands.
                        float mx = X / Z + (rip - 0.5f) * 0.25f * M, my = Yf * (2 * Z - 1) / Z;
                        foreach (var far in Openings)
                        {
                            if (far.Face != Face.Back || far.Kind is not (HallOpen.Glass or HallOpen.Outside)) continue;
                            if (!InHole(mx, my, far.U0, far.U1, far.V0, far.V1, far.Arch) || far.Bar(mx, my)) continue;
                            float fv = (my - far.V0) / (far.V1 - far.V0);
                            var (gl, gy, gp) = Sky.At(Li.Tod, 0.35f + 0.6f * fv);
                            float band = MathF.Abs(MathF.Sin((v / M) * 7f + rip * 6f));
                            p.L = MathF.Max(p.L, MathF.Min(1, gl * 1.1f) * (0.45f + 0.45f * band));
                            p.Y = MathF.Max(p.Y, gy); p.P = gp;
                            break;
                        }
                        return;
                    }
                    case HallOpen.Niche:
                        p.M = dark; p.L = 0.05f + 0.1f * hv; p.Y = 0.2f; p.P = 0.2f; return;
                }
            }
            float pat = s.Pat(u / M, v / M, f);
            var (l, ty, tp) = Lit(X, Y, Z, nx, ny, nz);
            // The corners gather the dark, as the far rows of a field do.
            float occ = f switch { Face.Floor => 1f, Face.Back => 0.8f, Face.Ceil => 0.55f, _ => 0.7f };
            if (f == Face.Floor || f == Face.Ceil) occ *= Math.Clamp(MathF.Min(X - Xl, Xr - X) / (0.8f * M), 0.4f, 1f);
            else if (f != Face.Back) occ *= Math.Clamp((Yf - Y) / (0.6f * M), 0.5f, 1f);
            p.M = pat < 0 ? s.B : s.A;
            p.L = Tone(MathF.Abs(pat) * s.Albedo * l * occ) + 0.01f;
            p.Y = MathF.Max(ty, s.Ty * MathF.Min(1, l)); p.P = MathF.Max(tp * 0.9f, s.Tp);
        });
        foreach (var draw in AfterShell) draw();
        AfterShell.Clear();
    }

    /// <summary>The lines where the walls meet the floor and the back wall, drawn to the vanishing point.</summary>
    public void Corners(float lum = 0.12f)
    {
        byte line = Mat("corner", new[] { "." }, Edge.Linear, 4);
        float zn = 0.05f;
        foreach (float X in new[] { Xl, Xr })
        {
            C.Line(line, Sx(X, zn), Sy(Yf, zn), Sx(X, 1), Sy(Yf, 1), 0.45f, lum, AmbY, AmbP);
            if (Rise <= 0) C.Line(line, Sx(X, zn), Sy(Yc, zn), Sx(X, 1), Sy(Yc, 1), 0.45f, lum, AmbY, AmbP);
            C.Line(line, Sx(X, 1), Sy(Yc, 1), Sx(X, 1), Sy(Yf, 1), 0.45f, lum, AmbY, AmbP);
        }
        C.Line(line, Sx(Xl, 1), Sy(Yf, 1), Sx(Xr, 1), Sy(Yf, 1), 0.45f, lum, AmbY, AmbP);
    }

    // ── Things ──

    /// <summary>A material for a thing, outlined against what is behind it.</summary>
    public Surf Stuff(string[] ramp, float ty = 0.4f, float tp = 0f, float albedo = 0.8f, Func<float, float, Face, float> pat = null, string[] ramp2 = null) => new()
    {
        A = Mat("thing", ramp, Edge.Contour, 10, 1.1f), B = Mat("thing2", ramp2 ?? Joint, Edge.None, 10),
        Ty = ty, Tp = tp, Albedo = albedo, Pat = pat ?? ((u, v, f) => 0.8f + 0.3f * N.Fbm(u * 3 + 11, v * 3, 2)),
    };

    public static readonly string[] Panel = { " ", ".", ":", "|", "‖", "▌", "█" };
    public Surf Wood(float ty = 0.45f)
    {
        var s = Stuff(Ramps.Wood, ty, 0, 0.8f, (u, v, f) => 0.65f + 0.35f * N.Fbm(u * 0.8f + 5, v * 6, 2));
        s.Side = Mat("woodside", Panel, Edge.Contour, 10, 1.1f);
        return s;
    }
    public Surf Stone(float albedo = 0.85f) => Stuff(Ramps.Stone, 0.06f, 0.04f, albedo);
    public Surf Cloth(float ty = 0.2f, float tp = 0f) => Stuff(Ramps.Cloth, ty, tp, 0.8f, (u, v, f) => 0.6f + 0.4f * MathF.Abs(MathF.Sin(u * 9 + N.Fbm(u, v, 2) * 3)));
    public Surf Metal(float ty = 0.5f) => Stuff(new[] { " ", ".", ":", "=", "≡", "#" }, ty, 0, 0.9f);
    public Surf Books() => Stuff(new[] { " ", ".", "|", "‖", "▌", "▐", "█" }, 0.35f, 0, 0.8f, (u, v, f) =>
    {
        if (f != Face.Back) return 0.6f;
        float shelf = v / 0.4f, fs = shelf - MathF.Floor(shelf);
        if (fs < 0.15f) return -0.3f;
        float k = u / 0.06f; int b = (int)MathF.Floor(k);
        return N.H(b, (int)shelf) < 0.12f ? -0.2f : 0.45f + 0.6f * N.H(b, (int)shelf + 50);
    }, Ramps.Wood);

    /// <summary>Paint a sub-pixel of a thing if it is the nearest thing there.</summary>
    bool Take(float sx, float sy, float t)
    {
        int idx = (int)(sy * Canvas.S) * C.PW + (int)(sx * Canvas.S);
        if (t >= _z[idx]) return false;
        _z[idx] = t; _face[idx] = (byte)Face.Thing;
        return true;
    }

    public float DepthAt(float sx, float sy) => _z[Math.Clamp((int)(sy * Canvas.S), 0, C.PH - 1) * C.PW + Math.Clamp((int)(sx * Canvas.S), 0, C.PW - 1)];

    /// <summary>An upright box: centre (a, d), w across, l deep and h high in metres, standing y0 above the floor.</summary>
    public void Box(Surf s, float a, float d, float w, float l, float h, float y0 = 0)
        => BoxU(s, XOf(a) - w * M / 2, XOf(a) + w * M / 2, YUp(y0 + h), YUp(y0), ZOf(d) - l * M / 2, ZOf(d) + l * M / 2);

    /// <summary>A box in units: X, Y (down) and Z ranges.</summary>
    public void BoxU(Surf s, float x0, float x1, float y0, float y1, float z0, float z1)
    {
        if (z0 < 0.02f) z0 = 0.02f;
        if (z1 <= z0) return;
        // The screen bounds of the corners.
        float sx0 = float.MaxValue, sy0 = float.MaxValue, sx1 = float.MinValue, sy1 = float.MinValue;
        foreach (float X in new[] { x0, x1 }) foreach (float Y in new[] { y0, y1 }) foreach (float Z in new[] { z0, z1 })
        { float px = Sx(X, Z), py = Sy(Y, Z); sx0 = MathF.Min(sx0, px); sx1 = MathF.Max(sx1, px); sy0 = MathF.Min(sy0, py); sy1 = MathF.Max(sy1, py); }
        C.Paint((float sx, float sy, ref Px p) =>
        {
            float dx = (sx - Vx) / F, dy = (sy - Vy) / F;
            float tn = z0, tf = z1; int axis = 2;
            if (MathF.Abs(dx) < 1e-6f) { if (0 < x0 || 0 > x1) return; }
            else
            {
                float ta = x0 / dx, tb = x1 / dx; if (ta > tb) (ta, tb) = (tb, ta);
                if (ta > tn) { tn = ta; axis = 0; }
                tf = MathF.Min(tf, tb);
            }
            if (MathF.Abs(dy) < 1e-6f) { if (0 < y0 || 0 > y1) return; }
            else
            {
                float ta = y0 / dy, tb = y1 / dy; if (ta > tb) (ta, tb) = (tb, ta);
                if (ta > tn) { tn = ta; axis = 1; }
                tf = MathF.Min(tf, tb);
            }
            if (tn > tf) return;
            if (!Take(sx, sy, tn)) return;
            float X = dx * tn, Y = dy * tn, Z = tn;
            float nx = 0, ny = 0, nz = 0, u, v; Face f;
            if (axis == 0) { nx = dx > 0 ? -1 : 1; u = Z; v = Y; f = Face.Left; }
            else if (axis == 1) { ny = dy > 0 ? -1 : 1; u = X; v = Z; f = Face.Floor; }
            else { nz = -1; u = X; v = Y; f = Face.Back; }
            Shade(ref p, s, X, Y, Z, nx, ny, nz, u, v, f);
        }, sx0 - 0.5f, sy0 - 0.5f, sx1 + 0.5f, sy1 + 0.5f);
    }

    void Shade(ref Px p, Surf s, float X, float Y, float Z, float nx, float ny, float nz, float u, float v, Face f)
    {
        float pat = s.Pat(u / M, v / M, f);
        // The room's light comes from above: a top catches it, a front gets half, and the foot of a
        // thing stands in its own shadow. So things have a lit top and a dark face, and stand off the floor.
        float hemi = 0.62f + 0.38f * MathF.Max(0, -ny);
        float foot = 0.7f + 0.3f * Math.Clamp((Yf - Y) / (0.9f * M), 0, 1);
        var (l, ty, tp) = Lit(X, Y, Z, nx, ny, nz, hemi * foot);
        p.M = pat < 0 ? s.B : s.Side != 0 && MathF.Abs(ny) < 0.5f ? s.Side : s.A;
        p.L = Tone(MathF.Abs(pat) * s.Albedo * l) + 0.01f;
        p.Y = MathF.Max(ty, s.Ty * MathF.Min(1, l * 1.5f)); p.P = MathF.Max(tp * 0.9f, s.Tp);
    }

    /// <summary>An upright cylinder: a barrel, a vat, a column. Centre (a, d), radius and height in metres.</summary>
    public void Drum(Surf s, float a, float d, float rad, float h, float y0 = 0, float bulge = 0f, bool lid = true)
    {
        float cx = XOf(a), cz = ZOf(d), r = rad * M, yt = YUp(y0 + h), yb = YUp(y0);
        float sx0 = Sx(cx - r * (1 + bulge), MathF.Max(0.03f, cz - r)) - 1, sx1 = Sx(cx + r * (1 + bulge), MathF.Max(0.03f, cz - r)) + 1;
        float zt = MathF.Max(0.03f, cz - r);
        float sy0 = MathF.Min(Sy(yt, zt), Sy(yt, cz + r)) - 1, sy1 = MathF.Max(Sy(yb, zt), Sy(yb, cz + r)) + 1;
        C.Paint((float sx, float sy, ref Px p) =>
        {
            float dx = (sx - Vx) / F, dy = (sy - Vy) / F;
            // The side: (t dx - cx)^2 + (t - cz)^2 = r'^2, r' swelling at mid-height for a barrel.
            float best = float.MaxValue, X = 0, Y = 0, Z = 0, nx = 0, ny = 0, nz = 0;
            for (int pass = 0; pass < 2; pass++)
            {
                float rr = r;
                if (bulge > 0 && pass == 1)
                {
                    // Refine the radius by the height the first pass met.
                    float hv = (Y - yt) / (yb - yt);
                    rr = r * (1 + bulge * MathF.Sin(MathF.PI * Math.Clamp(hv, 0, 1)));
                }
                float qa = dx * dx + 1, qb = -2 * (dx * cx + cz), qc = cx * cx + cz * cz - rr * rr;
                float disc = qb * qb - 4 * qa * qc;
                if (disc < 0) { if (pass == 0) break; else continue; }
                float t = (-qb - MathF.Sqrt(disc)) / (2 * qa);
                float yy = dy * t;
                if (t > 0.02f && yy >= yt && yy <= yb) { best = t; X = dx * t; Y = yy; Z = t; nx = (X - cx) / rr; nz = (Z - cz) / rr; ny = 0; }
                else if (pass == 0 && bulge > 0) { best = float.MaxValue; Y = MathF.Min(MathF.Max(yy, yt), yb); }
                if (bulge <= 0) break;
            }
            if (lid && dy > 0)
            {
                float t = yt / dy, X2 = dx * t;
                if (t > 0.02f && t < best && (X2 - cx) * (X2 - cx) + (t - cz) * (t - cz) <= r * r) { best = t; X = X2; Y = yt; Z = t; nx = 0; ny = -1; nz = 0; }
            }
            if (best == float.MaxValue || !Take(sx, sy, best)) return;
            float ang = MathF.Atan2(X - cx, Z - cz);
            Shade(ref p, s, X, Y, Z, nx, ny, nz, ang * rad * M, Y, ny < 0 ? Face.Floor : Face.Back);
        }, sx0, sy0, sx1, sy1);
    }

    /// <summary>A pillar from floor to springing line at (a, d), square or round.</summary>
    public void Pillar(Surf s, float a, float d, float thick, bool round = true)
    {
        float hm = (Yf - Yc) / M;
        if (round) Drum(s, a, d, thick / 2, hm, 0, 0, false);
        else Box(s, a, d, thick, thick, hm);
        // Base and capital, a little wider.
        Box(s, a, d, thick * 1.35f, thick * 1.35f, 0.35f);
        Box(s, a, d, thick * 1.35f, thick * 1.35f, 0.35f, hm - 0.35f);
    }

    /// <summary>A row of pillars down the hall at fraction a, from depth d0 (far) to d1 (near), each
    /// arched to the next; the nearest one a dark mass against the light.</summary>
    public void Arcade(Surf s, float a, float d0, float d1, int n, float thick, bool round = true, bool arches = true)
    {
        for (int i = 0; i < n; i++)
        {
            float d = d0 + (d1 - d0) * i / Math.Max(1, n - 1);
            Pillar(s, a, d, thick, round);
        }
        if (!arches) return;
        // The arches between them: a wall of stone above each opening, cut in a half circle.
        float x = XOf(a), hw = thick * M / 2, top = Yc - Rise * 0.2f;
        for (int i = 0; i + 1 < n; i++)
        {
            float za = ZOf(d0 + (d1 - d0) * i / Math.Max(1, n - 1)), zb = ZOf(d0 + (d1 - d0) * (i + 1) / Math.Max(1, n - 1));
            float near = MathF.Min(za, zb), far = MathF.Max(za, zb);
            float span = far - near, rad = span / 2, cz = (far + near) / 2, spring = Yc + MathF.Min(rad, (Yf - Yc) * 0.4f);
            ArchWall(s, x - hw, x + hw, top, spring, near, far, cz, rad);
        }
    }

    void ArchWall(Surf s, float x0, float x1, float top, float spring, float z0, float z1, float cz, float rad)
    {
        float sx0 = MathF.Min(Sx(x0, z0), Sx(x0, z1)), sx1 = MathF.Max(Sx(x1, z0), Sx(x1, z1));
        float sy0 = MathF.Min(Sy(top, z0), Sy(top, z1)), sy1 = MathF.Max(Sy(spring, z0), Sy(spring, z1));
        C.Paint((float sx, float sy, ref Px p) =>
        {
            float dx = (sx - Vx) / F, dy = (sy - Vy) / F;
            // The face of the arch wall turned to the eye.
            float plane = (x0 + x1) / 2 < 0 ? x1 : x0;
            if (MathF.Abs(dx) < 1e-6f) return;
            float t = plane / dx; if (t < z0 || t > z1) return;
            float Y = dy * t;
            if (Y < top || Y > spring) return;
            float dz = (t - cz) / rad;
            // Cut the opening: below the arch's curve is open.
            float curve = spring - rad * MathF.Sqrt(MathF.Max(0, 1 - dz * dz));
            if (Y > curve) return;
            if (!Take(sx, sy, t)) return;
            Shade(ref p, s, plane, Y, t, plane < Xm ? 1 : -1, 0, 0, t, Y, Face.Left);
        }, sx0, sy0, sx1, sy1);
    }

    /// <summary>A transverse arch across the hall at depth d: a band of stone over the whole span.</summary>
    public void Rib(Surf s, float d, float thickM, float dropM = 0.6f)
    {
        float z = ZOf(d), th = thickM * M;
        float sx0 = Sx(Xl, z) - 1, sx1 = Sx(Xr, z) + 1, sy0 = Sy(Yc - Rise, z) - 1, sy1 = Sy(Yc + dropM * M + th, z) + 1;
        C.Paint((float sx, float sy, ref Px p) =>
        {
            float t = z, X = (sx - Vx) / F * t, Y = (sy - Vy) / F * t;
            if (X < Xl || X > Xr) return;
            float inner = Rise > 0 ? Yc - Rise * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((X - Xm) / Hw, 2))) : Yc;
            float edge = MathF.Min(X - Xl, Xr - X);
            float lower = inner + th + (edge < dropM * M ? 0 : 0);
            if (Y < inner - 0.001f || Y > lower) return;
            if (!Take(sx, sy, t)) return;
            Shade(ref p, s, X, Y, t, 0, 0, -1, X, Y, Face.Back);
        }, MathF.Max(0, sx0), MathF.Max(0, sy0), MathF.Min(W, sx1), MathF.Min(H, sy1));
    }

    // ── Light sources ──

    /// <summary>Flames at (X, Y bottom, Z), w and h in metres, and the light they throw.</summary>
    public void Fire(float X, float Y, float Z, float wm, float hm, float fire = 0.9f, float reach = 9f)
    {
        Point(X, Y - hm * M * 0.5f, Z - 0.3f * M, reach, 0.9f * fire, 1f, 0f);
        Flames(X, Y, Z, wm, hm, fire);
    }

    /// <summary>The flames alone, painted where nothing nearer stands.</summary>
    void Flames(float X, float Y, float Z, float wm, float hm, float fire)
    {
        float w = wm * M, h = hm * M;
        byte flame = Mat("flame", Ramps.Flame, Edge.None, 12, 1.5f);
        float o = R.R(0, 100);
        float sx0 = Sx(X - w / 2, Z), sx1 = Sx(X + w / 2, Z), sy0 = Sy(Y - h, Z), sy1 = Sy(Y, Z);
        C.Paint((float sx, float sy, ref Px p) =>
        {
            float u = (sx - (sx0 + sx1) / 2) / ((sx1 - sx0) / 2), t = (sy1 - sy) / (sy1 - sy0);
            if (MathF.Abs(u) > 1 || t < 0 || t > 1) return;
            float tongue = N.Fbm(o + sx * 0.6f, sy * 0.35f, 3);
            float k = (1 - MathF.Abs(u)) * (1 - t) * fire * (0.6f + 0.8f * tongue);
            if (k < 0.18f || !Take(sx, sy, Z - 0.001f)) return;
            p.M = flame; p.L = MathF.Min(1, 0.45f + k); p.Y = 1; p.P = 0;
        }, sx0, sy0, sx1, sy1);
        C.Glow((sx0 + sx1) / 2, sy1 - (sy1 - sy0) * 0.4f, MathF.Max(2, (sx1 - sx0) * 1.6f), 0.35f * fire, 1, 0);
    }

    /// <summary>A hearth in the back wall at a: the opening, the fire in it, its stone surround.</summary>
    public void Hearth(float a, float w = 2.2f, float h = 1.5f, float fire = 0.9f)
    {
        var o = BackOpening(a, w, h, HallOpen.Fire, arch: false);
        float x = XOf(a), z = 1f - 0.05f * M;
        Point(x, Yf - h * 0.8f * M * 0.5f, z - 0.3f * M, 10f, 0.9f * fire, 1f, 0f);
        // The shell paints the opening dark: the flames and the surround go over it afterwards.
        AfterShell.Add(() =>
        {
            Flames(x, Yf, z, w * 0.75f, h * 0.8f, fire);
            var st = Stone(0.9f);
            BoxU(st, o.U0 - 0.3f * M, o.U1 + 0.3f * M, o.V0 - 0.35f * M, o.V0, 1 - 0.35f * M, 1);
            BoxU(st, o.U0 - 0.3f * M, o.U0, o.V0, Yf, 1 - 0.3f * M, 1);
            BoxU(st, o.U1, o.U1 + 0.3f * M, o.V0, Yf, 1 - 0.3f * M, 1);
        });
        Notes.Add(fire > 0.6f ? "fire" : "embers");
    }

    /// <summary>A candle standing at (X, Y, Z): its flame stamped, a small light thrown.</summary>
    public void Candle(float X, float Y, float Z, float s = 0.45f, float reach = 3.5f)
    {
        Point(X, Y - 0.15f * M, Z, reach, s, 1f, 0f);
        float sx = Sx(X, Z), sy = Sy(Y, Z);
        if (DepthAt(sx, sy - 0.5f) + 0.002f < Z) return;
        C.Stamp((int)sx, (int)(sy - 0.5f), '♦', 1f, 1f);
        if (CellsPerM(Z) > 2.5f) C.Stamp((int)sx, (int)(sy + 0.5f), '▐', 0.75f, 0.5f);
        C.Glow(sx, sy - 0.5f, 2.5f, 0.3f, 1, 0);
    }

    /// <summary>A torch or lamp on a side wall at depth d, h metres up.</summary>
    public void Sconce(int side, float d, float hm = 2.2f, float s = 0.7f, float reach = 6f)
    {
        float X = side < 0 ? Xl + 0.25f * M : Xr - 0.25f * M, Z = ZOf(d), Y = YUp(hm);
        Fire(X, Y, Z, 0.35f, 0.55f, 0.85f, reach);
        Lamps[^1].S = s;
        var w = Wood(0.3f);
        BoxU(w, X - 0.06f * M, X + 0.06f * M, Y, Y + 0.45f * M, Z - 0.06f * M, Z + 0.06f * M);
    }

    /// <summary>A lamp hanging on a chain at (a, d), hm metres above the floor.</summary>
    public void Hanging(float a, float d, float hm, float s = 0.75f, float reach = 8f)
    {
        float X = XOf(a), Z = ZOf(d), Y = YUp(hm);
        Point(X, Y, Z, reach, s, 1f, 0f);
        float sx = Sx(X, Z), sy = Sy(Y, Z);
        byte chain = Mat("chain", new[] { "." }, Edge.Linear, 9);
        float top = Rise > 0 ? Sy(Yc - Rise * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((X - Xm) / Hw, 2))), Z) : Sy(Yc, Z);
        C.Line(chain, sx, MathF.Max(0, top), sx, sy - 1, 0.4f, 0.25f, 0.3f);
        C.StampText((int)sx - 1, (int)sy, "(◘)", 1f, 1f);
        C.Glow(sx, sy, CellsPerM(Z) * 1.6f + 2, 0.45f, 1, 0);
        Notes.Add("lamp");
    }

    // ── The air and the frame ──

    /// <summary>The shafts in the dusty air, and the dark gathered at the frame. Call last.</summary>
    public void Air(float vignette = 0.35f)
    {
        // The shafts are marched at half the sub-pixel resolution: they are soft, and many.
        const int n = 12;
        int hw = C.PW / 2, hh = C.PH / 2;
        var haze = new float[hw * hh]; var hy = new float[hw * hh]; var hp = new float[hw * hh];
        var dust = C.Sub("hall dust");
        float o = dust.R(0, 100);
        bool any = false;
        foreach (var s in Suns) any |= s.Haze > 0;
        if (any)
            for (int j = 0; j < hh; j++)
                for (int i = 0; i < hw; i++)
                {
                    float sx = (i * 2 + 1f) / Canvas.S, sy = (j * 2 + 1f) / Canvas.S;
                    float dx = (sx - Vx) / F, dy = (sy - Vy) / F;
                    float zmax = MathF.Min(_z[(j * 2 + 1) * C.PW + i * 2 + 1], 1.2f);
                    foreach (var s in Suns)
                    {
                        if (s.Haze <= 0) continue;
                        int hits = 0;
                        for (int k = 0; k < n; k++)
                        {
                            float t = zmax * (k + 0.5f) / n;
                            if (SunAt(s, dx * t, dy * t, t) > 0) hits++;
                        }
                        if (hits == 0) continue;
                        float k2 = 0.85f * s.Haze * HazeK * hits * MathF.Min(1, zmax * 2f) * (0.7f + 0.6f * N.Value(o + sx * 0.12f - sy * 0.05f, sy * 0.25f));
                        int q = j * hw + i;
                        haze[q] += k2; hy[q] = MathF.Max(hy[q], s.Ty); hp[q] = MathF.Max(hp[q], s.Tp);
                    }
                }
        C.Paint((float sx, float sy, ref Px p) =>
        {
            int q = Math.Min(hh - 1, (int)(sy * Canvas.S) / 2) * hw + Math.Min(hw - 1, (int)(sx * Canvas.S) / 2);
            float hl = haze[q];
            if (hl > 0)
            {
                hl = hl / (1 + hl);
                p.L = MathF.Min(1, p.L + hl * 0.8f);
                p.Y += (hy[q] - p.Y) * MathF.Min(1, hl * 2); p.P += (hp[q] - p.P) * MathF.Min(1, hl * 2);
            }
            if (vignette > 0)
            {
                float ex = (sx / W - 0.5f) * 2, ey = (sy / H - 0.45f) * 2;
                p.L *= 1 - vignette * Math.Clamp(ex * ex * 0.7f + ey * ey * 0.5f - 0.2f, 0, 1);
            }
        });
    }

    /// <summary>A dark frame near the eye: an arch the eye looks through (a door it stands in), its
    /// inner edge lit by the room beyond.</summary>
    public void Frame(float topFrac = 0.12f, float side = 0.08f, bool arch = true, string[] ramp = null)
    {
        byte m = Mat("frame", ramp ?? Ramps.Stone, Edge.Contour, 14);
        float x0 = W * side, x1 = W * (1 - side), rad = (x1 - x0) / 2, cy = H * topFrac + (arch ? rad * 0.55f : 0);
        float o = R.R(0, 100);
        C.Paint((float x, float y, ref Px p) =>
        {
            bool inside = x > x0 && x < x1 && y > H * topFrac;
            if (inside && arch && y < cy)
            {
                float u = (x - (x0 + x1) / 2) / rad, v = (y - cy) / (rad * 0.55f);
                inside = u * u + v * v < 1;
            }
            if (inside) return;
            float edge = MathF.Min(MathF.Min(MathF.Abs(x - x0), MathF.Abs(x - x1)), MathF.Abs(y - H * topFrac));
            p.M = m; p.L = 0.03f + 0.05f * N.Fbm(o + x * 0.3f, y * 0.3f, 2) + (edge < 0.8f ? Amb * 0.8f : 0);
            p.Y = AmbY * 0.5f; p.P = MathF.Max(0.15f, AmbP);
            int idx = (int)(y * Canvas.S) * C.PW + (int)(x * Canvas.S);
            _z[idx] = 0.01f;
        });
    }

    /// <summary>A figure standing at (a, d): head, shoulders and a robe, as a dark shape lit where it faces the light.</summary>
    public void Figure(float a, float d, float hm = 1.7f, float ty = 0.1f, float tp = 0f, bool seated = false)
    {
        var s = Stuff(Ramps.Cloth, ty, tp, 0.75f);
        float h = seated ? hm * 0.72f : hm;
        Drum(s, a, d, 0.24f, h * 0.82f, 0, 0, true);
        Drum(s, a, d, 0.13f, 0.24f, h * 0.84f, 0, true);
    }

    // ── Furniture ──

    /// <summary>A pool sunk in the floor between fractions a0..a1 across and depths d0..d1.</summary>
    public void Pool(float a0, float a1, float d0, float d1)
        => Openings.Add(new Opening { Face = Face.Floor, U0 = XOf(a0), U1 = XOf(a1), V0 = ZOf(d1), V1 = ZOf(d0), Kind = HallOpen.Water });

    /// <summary>A table: a thick top on four legs. w across, l deep.</summary>
    public void Table(Surf s, float a, float d, float w, float l, float h = 0.8f)
    {
        Box(s, a, d, w, l, 0.1f, h - 0.1f);
        float dx = (w / 2 - 0.12f) / ((Xr - Xl) / M), dz = (l / 2 - 0.12f) * M / (1 - Zn);
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
            Box(s, a + sx * dx, d + sz * dz, 0.12f, 0.12f, h - 0.1f);
    }

    /// <summary>A bench: a plank on two boards.</summary>
    public void Bench(Surf s, float a, float d, float w, float l, float h = 0.45f, float back = 0f)
    {
        Box(s, a, d, w, l, 0.07f, h - 0.07f);
        bool across = w > l;
        float off = across ? (w / 2 - 0.2f) / ((Xr - Xl) / M) : (l / 2 - 0.2f) * M / (1 - Zn);
        foreach (float k in new[] { -1f, 1f })
            if (across) Box(s, a + k * off, d, 0.08f, l * 0.8f, h - 0.07f);
            else Box(s, a, d + k * off, w * 0.8f, 0.08f, h - 0.07f);
        if (back > 0)
        {
            if (across) Box(s, a, d - (l / 2 - 0.04f) * M / (1 - Zn), w, 0.08f, back, h);
            else Box(s, a, d, 0.08f, l, back, h);
        }
    }

    /// <summary>A chest with a lid and an iron band.</summary>
    public void Chest(Surf s, float a, float d, float w, float l, float h = 0.6f)
    {
        Box(s, a, d, w, l, h * 0.75f);
        Box(s, a, d, w + 0.06f, l + 0.06f, h * 0.25f, h * 0.75f);
        Box(Metal(0.3f), a, d, w + 0.08f, l + 0.08f, 0.06f, h * 0.6f);
    }

    /// <summary>Shelving against a side wall from depth d0 to d1: its face carries the pattern of what is shelved.</summary>
    public void Case(Surf s, int side, float d0, float d1, float h, float deep = 0.45f, float y0 = 0f)
    {
        float x0 = side < 0 ? Xl : Xr - deep * M, x1 = side < 0 ? Xl + deep * M : Xr;
        BoxU(s, x0, x1, YUp(y0 + h), YUp(y0), ZOf(d1), ZOf(d0));
    }

    /// <summary>Shelving against the back wall from a0 to a1.</summary>
    public void BackCase(Surf s, float a0, float a1, float h, float deep = 0.45f, float y0 = 0f)
        => BoxU(s, XOf(a0), XOf(a1), YUp(y0 + h), YUp(y0), 1 - deep * M, 1);

    /// <summary>Shelves (or books, scrolls, pots) on a face: rows every <paramref name="shelf"/> metres, items in columns.</summary>
    public Surf Shelved(string[] ramp, float shelf = 0.45f, float item = 0.08f, float gap = 0.15f, float ty = 0.35f, float tp = 0f) =>
        Flat(Stuff(ramp, ty, tp, 0.85f, (u, v, f) =>
        {
            if (f == Face.Floor) return 0.55f;
            float k = v / shelf, fk = k - MathF.Floor(k);
            if (fk < 0.16f) return -0.8f;
            int b = (int)MathF.Floor(u / item);
            float hv = N.H(b, (int)MathF.Floor(k));
            if (hv < gap) return -0.3f;
            return fk > 1 - (0.3f + 0.5f * N.H(b, 77)) * 0.85f ? 0.6f + 0.6f * N.H(b, (int)k + 50) : -0.3f;
        }, Ramps.Wood));

    /// <summary>A thing whose pattern draws it: no contour between its two materials.</summary>
    public Surf Flat(Surf s) { C.Mats[s.A].Edge = Edge.None; return s; }

    public static readonly string[] BookRamp = { " ", ".", "|", "‖", "▌", "▐", "█" };

    /// <summary>A bed along a side or across: a frame, a mattress and a blanket.</summary>
    public void Bed(Surf frame, Surf blanket, float a, float d, float w, float l, float h = 0.55f)
    {
        Box(frame, a, d, w, l, h * 0.6f);
        Box(blanket, a, d, w - 0.05f, l - 0.05f, h * 0.4f, h * 0.6f);
    }

    public void Barrel(Surf s, float a, float d, float rad = 0.38f, float h = 0.95f, float y0 = 0f)
        => Drum(s, a, d, rad, h, y0, 0.15f, true);

    /// <summary>A lectern: a post and a sloped desk (a box tilted is beyond a box: a desk top on a post).</summary>
    public void Lectern(Surf s, float a, float d, float h = 1.2f)
    {
        Box(s, a, d, 0.12f, 0.12f, h - 0.15f);
        Box(s, a, d, 0.6f, 0.45f, 0.15f, h - 0.15f);
        Box(s, a, d, 0.5f, 0.4f, 0.08f);
    }

    /// <summary>Glyphs set along a line in the room from (X0, Y0, Z0) to (X1, Y1, Z1), every <paramref name="every"/>
    /// metres, each lit by the light where it stands and hidden by anything nearer.</summary>
    public void Goods(string glyphs, float X0, float Y0, float Z0, float X1, float Y1, float Z1, float every, float ty = 0.4f, float tp = 0f, float lum = 1f, float chance = 0.85f)
    {
        float len = MathF.Sqrt((X1 - X0) * (X1 - X0) + (Y1 - Y0) * (Y1 - Y0) + (Z1 - Z0) * (Z1 - Z0)) / M;
        int n = Math.Max(1, (int)(len / every));
        int lastX = int.MinValue, lastY = int.MinValue;
        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)n;
            char ch = glyphs[R.I(0, glyphs.Length)];
            bool on = R.Chance(chance);
            float X = X0 + (X1 - X0) * t, Y = Y0 + (Y1 - Y0) * t, Z = Z0 + (Z1 - Z0) * t;
            if (!on || Z < 0.03f) continue;
            float sx = Sx(X, Z), sy = Sy(Y, Z);
            int cx = (int)sx, cy = (int)sy;
            if (cx == lastX && cy == lastY) continue;
            if (DepthAt(sx, sy) < Z - 0.01f * M * 10) continue;
            lastX = cx; lastY = cy;
            var (l, y, p) = Lit(X, Y, Z, 0, 0, -1);
            C.Stamp(cx, cy, ch, MathF.Min(1, 0.2f + Tone(l) * 0.85f) * lum, MathF.Max(y, ty * MathF.Min(1, l * 1.5f)), MathF.Max(p * 0.9f, tp));
        }
    }

    /// <summary>The sign of the place's faith (<see cref="Sign"/>) standing on a thing: its foot at height
    /// <paramref name="hm"/>, <paramref name="halfM"/> metres its half, in gilt lit where it stands.</summary>
    public void SignOf(Sign sign, float a, float hm, float d, float halfM)
    {
        float X = XOf(a), Z = ZOf(d), half = halfM * M * F / Z;
        var (l, y, p) = Lit(X, YUp(hm + halfM), Z, 0, 0, -1);
        float t = MathF.Min(1, 0.42f + Tone(l) * 0.75f);
        byte m = C.Mat($"sign{C.Mats.Count}", new[] { ".", ":", "∙", "▒", "▓", "█" }, Edge.Contour, 11, bg: 1.2f);
        sign.Paint(C, m, Sx(X, Z), Sy(YUp(hm), Z) - half * sign.Low, half, u => t * (1 - 0.25f * u), MathF.Max(y, 0.7f), p * 0.5f);
        Notes.Add($"{sign.Name} on the altar");
    }

    /// <summary>A side wall's run of goods (hooks, racks, shelves) at a height, from depth d0 to d1.</summary>
    public void WallGoods(int side, float d0, float d1, float hm, string glyphs, float every, float ty = 0.4f, float tp = 0f, float off = 0.12f)
    {
        float X = side < 0 ? Xl + off * M : Xr - off * M;
        Goods(glyphs, X, YUp(hm), ZOf(d0), X, YUp(hm), ZOf(d1), every, ty, tp);
    }

    /// <summary>The back wall's run of goods across from a0 to a1.</summary>
    public void BackGoods(float a0, float a1, float hm, string glyphs, float every, float ty = 0.4f, float tp = 0f, float off = 0.1f)
        => Goods(glyphs, XOf(a0), YUp(hm), 1 - off * M, XOf(a1), YUp(hm), 1 - off * M, every, ty, tp);

    /// <summary>A wheel standing face on to the eye at (a, d), its hub <paramref name="hm"/> metres up: a rim of
    /// <paramref name="rad"/> metres, spokes and a hub, and cogs round the rim when <paramref name="teeth"/> is above
    /// 0. A cartwheel against a wall, a mill's pit wheel, turned by <paramref name="turn"/> (radians).</summary>
    public void Wheel(Surf s, float a, float d, float rad, float hm, int spokes = 8, int teeth = 0, float rim = 0.1f, float turn = 0f)
    {
        float cx = XOf(a), cy = YUp(hm), z = ZOf(d);
        if (z < 0.03f) return;
        float r0 = rad * M, cog = teeth > 0 ? 0.14f * M : 0, rw = rim * M, sw = 0.045f * M, hub = MathF.Max(rw * 1.3f, 0.13f * M), ext = r0 + cog;
        C.Paint((float sx, float sy, ref Px p) =>
        {
            float X = (sx - Vx) / F * z, Y = (sy - Vy) / F * z, dx = X - cx, dy = Y - cy, rr = MathF.Sqrt(dx * dx + dy * dy);
            if (rr > ext) return;
            float ang = MathF.Atan2(dy, dx) + turn;
            bool on = rr < hub || (rr >= r0 - rw && rr <= r0);
            if (!on && rr > r0) { float k = ang / MathF.Tau * teeth; on = k - MathF.Floor(k) < 0.45f; }
            if (!on && rr < r0)
            {
                float k = ang / MathF.Tau * spokes, da = (k - MathF.Round(k)) * MathF.Tau / spokes;
                on = MathF.Abs(MathF.Sin(da)) * rr < sw * (1.6f - 0.6f * rr / r0);
            }
            if (!on || !Take(sx, sy, z)) return;
            Shade(ref p, s, X, Y, z, 0, 0, -1, X + rr * 0.3f, Y, Face.Back);
        }, Sx(cx - ext, z) - 1, Sy(cy - ext, z) - 1, Sx(cx + ext, z) + 1, Sy(cy + ext, z) + 1);
    }

    /// <summary>A plain thin panel hung from a line: linen, a hide, a tapestry. Facing the eye.</summary>
    public void Sheet(Surf s, float a, float d, float w, float h, float top)
        => Box(s, a, d, w, 0.03f, h, top - h);
}
