#nullable disable
using System.Runtime.CompilerServices;
namespace Cathedral.Game.AreaArt;

/// <summary>
/// The crop field's look, indoors: a room in true one-point perspective (<see cref="Eye"/>) whose
/// floorboards run to the vanishing point as the crop's rows do (<see cref="Floor"/>), dark but for
/// one source — a window throwing its panes onto the floor as bright bands crossing the boards and a
/// shaft through the dust (<see cref="SideSun"/>, <see cref="BackSun"/>, <see cref="Sunlight"/>,
/// <see cref="Shafts"/>), or a hearth pooling gold — with the room's own light settled only once
/// every source is placed (<see cref="Gloom"/> … <see cref="Relight"/>), and one big dark object
/// standing between the viewer and the light (<see cref="Silhouette"/>).
///
/// <para>Opt-in: nothing here changes what <see cref="Room"/> draws for a generator that does not
/// call it. A recipe is, in painter's order:</para>
/// <code>
/// RoomsKit.Eye(r, 0.5f, 0.42f, 0.36f);        // where the viewer stands
/// var m = RoomsKit.Gloom(r, 0.3f);            // a dark room, light still to come
/// r.Shell(...);
/// RoomsKit.SideSun(r, 1, ...); r.Hearth(...)  // the sources and openings
/// RoomsKit.Relight(r, m);                     // the shell takes the light of every source
/// RoomsKit.Floor(r, FloorKind.Boards);        // the rows of the picture
/// RoomsKit.Sunlight(r);                       // the panes laid on the floor
/// ...furniture...
/// RoomsKit.Shafts(r); RoomsKit.Silhouette(...)
/// </code>
/// </summary>
public static class RoomsKit
{
    // ── Geometry: the room as a box in one-point perspective ──

    /// <summary>
    /// Stand the viewer: the vanishing point at (<paramref name="vx"/>, <paramref name="vy"/>) as
    /// fractions of the frame, and the back wall the frame shrunk about it by <paramref name="s"/>
    /// (small: a long room). Every line of the shell then runs to the one point, as the crop's rows do.
    /// </summary>
    public static void Eye(Room r, float vx, float vy, float s)
    {
        float x = r.W * vx, y = r.H * vy;
        r.BX0 = x * (1 - s); r.BX1 = x + s * (r.W - x);
        r.BY0 = y * (1 - s); r.FloorY = y + s * (r.H - y);
        r.Vx = x; r.Vy = y;
        // The left wall's formulas divide by BX0, the right's by W - BX1.
        r.BX0 = MathF.Max(r.BX0, 0.5f); r.BX1 = MathF.Min(r.BX1, r.W - 0.5f);
    }

    /// <summary>The back wall's scale: 1 at the frame, s at the back.</summary>
    static float Back(Room r) => MathF.Max(0.05f, (r.BX1 - r.BX0) / r.W);

    /// <summary>
    /// A point of the room on screen: <paramref name="X"/> across (0 the left wall, 1 the right),
    /// <paramref name="t"/> into it (0 the back wall, 1 the frame) and <paramref name="V"/> up
    /// (0 the floor, 1 the ceiling). Depth is foreshortened as a perspective does.
    /// </summary>
    public static (float x, float y) At(Room r, float X, float t, float V)
    {
        float s = Back(r);
        // Linear in 1/Z: t=1 is scale 1, t=0 scale s.
        float k = 1 / (1 / s + (1 - 1 / s) * t);
        return (r.Vx + (X * r.W - r.Vx) * k, r.Vy + ((1 - V) * r.H - r.Vy) * k);
    }

    /// <summary>Whether a point of the screen is on the floor.</summary>
    public static bool OnFloor(Room r, float x, float y)
    {
        if (y < r.FloorY) return false;
        float l = x < r.BX0 ? r.H + (r.FloorY - r.H) * (x / r.BX0) : x > r.BX1 ? r.H + (r.FloorY - r.H) * ((r.W - x) / (r.W - r.BX1)) : r.FloorY;
        return y >= l;
    }

    // ── Recipes ──

    /// <summary>
    /// The window-lit room: the eye toward one side of the back wall, so the other side wall is
    /// broad, and a big window in it throwing its panes across the floor as the crop's wind bands
    /// cross its rows. Returns the mark for <see cref="Settle"/>; place the room's other sources
    /// (a hearth, a lamp) between the two.
    /// </summary>
    public static Mark SideLit(Room r, WallKind wall, FloorKind floor, WallKind? sides = null, bool beams = true, bool vault = false,
        float s = 0.42f, int cols = 3, int rows = 2, float t0 = 0.3f, float t1 = 0.85f, float v0 = 0.25f, float v1 = 0.85f, float gloom = 0.75f)
    {
        Eye(r, r.R.R(0.24f, 0.34f), r.R.R(0.37f, 0.43f), s);
        var m = Gloom(r, gloom);
        r.Shell(wall, floor, sides, beams, vault);
        SideSun(r, 1, t0, t1, v0, v1, cols, rows);
        return m;
    }

    /// <summary>The room seen straight down its length, its light at the far end (a hearth, a
    /// door, a window, added by the caller before <see cref="Settle"/>).</summary>
    public static Mark BackLit(Room r, WallKind wall, FloorKind floor, WallKind? sides = null, bool beams = true, bool vault = false,
        float s = 0.38f, float vy = 0.42f, float gloom = 0.7f, float wander = 0.06f, float deep = 0f)
    {
        // Where the eye stands across the room and how far off the back wall is are the seed's: a
        // kind that passes a wider wander or a depth is not seen from the same spot in every place.
        Eye(r, r.R.R(0.5f - wander, 0.5f + wander), r.R.R(vy - 0.03f, vy + 0.03f), deep > 0 ? s * r.R.R(1 - deep, 1 + deep) : s);
        var m = Gloom(r, gloom);
        r.Shell(wall, floor, sides, beams, vault);
        return m;
    }

    /// <summary>The light settled once every source is placed: the shell relit, the floor laid in
    /// rows, the panes on it. Furniture follows.</summary>
    public static void Settle(Room r, Mark m, FloorKind floor, float width = 3.2f)
    {
        Relight(r, m);
        Floor(r, floor, width);
        Sunlight(r);
    }

    // ── Light settled after the sources ──

    public sealed class Mark { internal int Mats, Sources; internal float Ambient; }

    /// <summary>A dark room: the openings' ambient light cut to <paramref name="k"/>. Call before
    /// the shell; <see cref="Relight"/> then lights the shell by every source placed after it.</summary>
    public static Mark Gloom(Room r, float k = 0.75f)
    {
        r.Ambient *= k;
        return new Mark { Mats = r.C.Mats.Count, Sources = r.Sources.Count, Ambient = r.Ambient };
    }

    static float LightWith(Room r, float x, float y, float ambient, int n)
    {
        float l = ambient;
        for (int i = 0; i < n; i++)
        {
            var s = r.Sources[i];
            float dx = (x - s.x) / s.r, dy = (y - s.y) / s.r * 1.3f;
            float d2 = dx * dx + dy * dy;
            if (d2 < 1) { float k = 1 - d2; l += s.s * k * k; }
        }
        return MathF.Min(1.1f, l);
    }

    /// <summary>
    /// Lights the walls, ceiling and beams the shell painted under <paramref name="m"/> by every
    /// source placed since, and darkens them toward the frame's edges by <paramref name="vignette"/>:
    /// the corners of a room are where the light does not reach.
    /// </summary>
    public static void Relight(Room r, Mark m, float vignette = 0.4f, float walls = 1f)
    {
        int end = r.C.Mats.Count;
        var shell = new bool[256];
        for (int i = m.Mats; i < Math.Min(end, r.C.Mats.Count); i++)
        {
            string n = r.C.Mats[i].Name;
            if (n.StartsWith("wall") || n.StartsWith("ceiling") || n.StartsWith("beam") || n.StartsWith("brick") || n.StartsWith("rib")) shell[i] = true;
        }
        r.C.Paint((float x, float y, ref Px p) =>
        {
            if (!shell[p.M]) return;
            float old = LightWith(r, x, y, m.Ambient, m.Sources);
            float now = r.LightAt(x, y);
            p.L *= MathF.Pow(now / MathF.Max(0.02f, old), 0.6f) * Reach(r, x, y, vignette) * walls;
            (p.Y, p.P) = r.TintAt(x, y, p.Y, p.P);
        });
    }

    /// <summary>How much of the light reaches a point near the frame's edge.</summary>
    public static float Reach(Room r, float x, float y, float vignette)
    {
        float ex = MathF.Abs(x / r.W - 0.5f) * 2, ey = MathF.Abs(y / r.H - 0.45f) * 2;
        float e = MathF.Max(ex * ex, ey * ey * 0.8f);
        return 1 - vignette * e;
    }

    // ── The floor: the picture's rows ──

    public static readonly string[] Planks = { " ", ".", "-", "=", "≡", "▬" };

    /// <summary>
    /// The floor repainted as the crop field is: boards (or flags, straw, earth) running to the
    /// vanishing point, lit hard on their faces and black in their seams, finer with distance.
    /// <paramref name="width"/> is a board's width at the frame, in cells.
    /// </summary>
    public static void Floor(Room r, FloorKind kind, float width = 3.2f, float vignette = 0.5f, float gain = 1f)
    {
        var C = r.C; var N = r.N;
        string[] ramp = kind switch
        {
            FloorKind.Boards => Planks,
            FloorKind.Flags or FloorKind.Tiles => Ramps.Flags,
            FloorKind.Straw => Ramps.Straw,
            FloorKind.Rock => Ramps.Rock,
            FloorKind.Sand => Ramps.Sand,
            _ => Ramps.Soil,
        };
        byte face = C.Mat($"floorface{C.Mats.Count}", ramp, Edge.None, 2, bg: 1.3f);
        byte seam = C.Mat($"floorseam{C.Mats.Count}", Ramps.Dark, Edge.None, 2);
        // Near seams are drawn as lines, so the boards are seen running to the vanishing point.
        byte line = C.Mat($"floorline{C.Mats.Count}", new[] { "." }, Edge.Linear, 3);
        float o = r.R.R(0, 100);
        float wk = width * r.K / 0.75f;
        float straw = kind == FloorKind.Straw ? 1 : 0;
        bool warm = kind is FloorKind.Boards or FloorKind.Straw;
        C.Paint((float x, float y, ref Px p) =>
        {
            if (!OnFloor(r, x, y)) return;
            float dy = MathF.Max(0.3f, y - r.Vy);
            float near = (y - r.FloorY) / MathF.Max(1, r.H - r.FloorY);
            // u: which row, as the crop's (x - vx) / (y - horizon); z: how far, for the cross joints.
            float u = (x - r.Vx) / dy * (r.H - r.Vy) / wk;
            float z = (r.H - r.Vy) / dy;
            float row = MathF.Floor(u), f = u - row;
            float hb = N.H((int)row, 7);
            float lit = (r.LightAt(x, y) + 0.12f * r.Li.K) * Reach(r, x, y, vignette);
            bool gap; float tex;
            switch (kind)
            {
                case FloorKind.Boards:
                {
                    float joint = z * 0.55f + hb * 3.1f;
                    gap = f < 0.09f + (1 - near) * 0.1f || joint - MathF.Floor(joint) < 0.035f * z;
                    tex = 0.6f + 0.25f * N.Fbm(o + u * 2.5f, z * 3, 2) + 0.25f * hb;
                    break;
                }
                case FloorKind.Flags:
                case FloorKind.Tiles:
                {
                    // Flags laid in courses running in, each course's joints staggered.
                    float cu = u * 0.5f, col = MathF.Floor(cu), fc = cu - col;
                    float jz = z * 0.9f + N.H((int)col, 3) * 0.7f;
                    gap = fc < 0.1f + (1 - near) * 0.06f || jz - MathF.Floor(jz) < 0.05f * z;
                    float id = N.H((int)col, (int)MathF.Floor(jz));
                    tex = 0.55f + 0.35f * id + 0.15f * N.Fbm(u * 2, z * 2, 2);
                    break;
                }
                case FloorKind.Straw:
                {
                    // Straw lies in drifts, combed toward the door: streaks along the rows.
                    float s = N.Fbm(o + u * 1.7f, z * 0.6f, 3);
                    gap = s < 0.4f;
                    tex = 0.5f + 0.6f * N.Fbm(o + u * 6, z * 4, 2);
                    break;
                }
                default:
                {
                    // Trodden earth: worn paths running in, dark between.
                    float s = N.Fbm(o + u * 0.8f, z * 1.4f, 3);
                    gap = s < 0.36f;
                    tex = 0.45f + 0.45f * N.Fbm(o + x * 0.4f, y * 0.9f, 2);
                    break;
                }
            }
            float dist = 0.6f + 0.5f * near;
            var (ty, tp) = r.TintAt(x, y, warm ? 0.45f : 0.12f, 0.05f);
            bool lineSeam = kind is FloorKind.Boards or FloorKind.Flags or FloorKind.Tiles;
            if (gap && lineSeam && near > 0.3f && f < 0.5f) { p.M = line; p.L = lit * 0.5f + 0.04f; p.Y = ty * 0.5f; p.P = tp; }
            else if (gap) { p.M = seam; p.L = lit * 0.12f + 0.01f; p.Y = ty * 0.5f; p.P = tp; }
            else { p.M = face; p.L = MathF.Min(1, lit * tex * dist * 1.5f * gain) + 0.03f; p.Y = ty; p.P = tp; }
        }, 0, r.FloorY, r.W, r.H);
    }

    // ── Sunlight: panes on the floor, a shaft through the dust ──

    sealed class Beam
    {
        public Func<float, float, (float X, float t, float V)> Window;   // (a, b) in the window → the room
        public float DX, DT;                                               // per unit drop
        public int Cols, Rows;
        public float Strength, Y, P;
    }

    sealed class State { public readonly List<Beam> Beams = new(); public float[] Patch, Shaft; public float KeyX = float.NaN, KeyY; }
    static readonly ConditionalWeakTable<Room, State> States = new();
    static State Of(Room r) => States.GetValue(r, _ => new State());

    /// <summary>The sun's (or the moon's) strength and colour through a window at this hour.</summary>
    static (float s, float y, float p) SunOf(Room r) => r.Tod switch
    {
        Tod.Day => (0.8f, 0.75f, 0f),
        Tod.Dawn => (0.8f, 0.9f, 0.1f),
        Tod.Dusk => (0.7f, 0.95f, 0.25f),
        _ => (0.22f, 0f, 0.75f),
    };

    /// <summary>How far the light slants at this hour: low sun, long throw.</summary>
    static float Throw(Room r) => r.Tod switch { Tod.Day => 1.0f, Tod.Night => 1.15f, _ => 1.5f };

    static void Glass(Room r, Func<float, float, (float a, float b)?> local, int cols, int rows, float x0, float y0, float x1, float y1)
    {
        var C = r.C;
        byte glass = C.Mat($"glass{C.Mats.Count}", Sky.SkyRamp, Edge.None, 3, bg: 1.6f);
        byte bar = C.Mat($"mullion{C.Mats.Count}", new[] { "." }, Edge.Linear, 6);
        float bw = 0.09f;
        C.Paint((float x, float y, ref Px p) =>
        {
            var q = local(x, y);
            if (q == null) return;
            var (a, b) = q.Value;
            float fa = a * cols, fb = b * rows;
            bool isBar = a < bw / cols * 1.2f || a > 1 - bw / cols * 1.2f || b < bw / rows || b > 1 - bw / rows
                || (cols > 1 && MathF.Abs(fa - MathF.Round(fa)) < bw) || (rows > 1 && MathF.Abs(fb - MathF.Round(fb)) < bw);
            if (isBar) { p.M = bar; p.L = 0.08f + r.Ambient * 0.3f; p.Y = 0.3f; p.P = r.Li.P * 0.4f; return; }
            var (l, yy, pp) = Sky.At(r.Tod, 0.25f + 0.7f * (1 - b));
            p.M = glass; p.L = l; p.Y = yy; p.P = pp;
        }, x0, y0, x1, y1);
        if (r.Li.Dark)
        {
            var g = C.Sub("pane stars" + x0);
            for (int i = 0; i < 3; i++) C.Stamp((int)g.R(x0 + 1, x1 - 1), (int)g.R(y0 + 1, y1 - 1), g.Pick('·', '+', '.', '*'), 0.8f, 0, 0.4f);
        }
    }

    /// <summary>
    /// A window in a side wall (<paramref name="side"/> -1 left, 1 right), between depths
    /// <paramref name="t0"/>..<paramref name="t1"/> (0 back, 1 frame) and heights
    /// <paramref name="v0"/>..<paramref name="v1"/> (0 floor, 1 ceiling), of
    /// <paramref name="cols"/> x <paramref name="rows"/> panes. The sun comes through it across the
    /// room and down: its panes fall on the floor as bright bands across the boards. Adds a source
    /// where they fall, so call it before <see cref="Relight"/> and the furniture.
    /// </summary>
    public static void SideSun(Room r, int side, float t0, float t1, float v0, float v1, int cols = 2, int rows = 2, float forward = 0.25f)
    {
        float th = Throw(r);
        var beam = new Beam
        {
            Window = (a, b) => (side > 0 ? 1 : 0, t0 + (t1 - t0) * a, v0 + (v1 - v0) * b),
            DX = -side * 0.75f * th, DT = forward * th,
            Cols = cols, Rows = rows,
        };
        (beam.Strength, beam.Y, beam.P) = SunOf(r);
        Of(r).Beams.Add(beam);
        // The glass, on the wall: invert the wall's mapping.
        float s = Back(r);
        var (ax, ay) = At(r, side > 0 ? 1 : 0, t0, v1);
        var (bx, by) = At(r, side > 0 ? 1 : 0, t1, v0);
        Glass(r, (x, y) =>
        {
            // depth from x on that wall, then height from y at that depth
            float k = side > 0 ? (x - r.Vx) / (r.W - r.Vx) : (r.Vx - x) / MathF.Max(0.5f, r.Vx);
            if (k <= 0) return null;
            float t = (1 / k - 1 / s) / (1 - 1 / s);
            float V = 1 - ((y - r.Vy) / k + r.Vy) / r.H;
            float a = (t - t0) / (t1 - t0), b = (V - v0) / (v1 - v0);
            if (a < 0 || a > 1 || b < 0 || b > 1) return null;
            return (a, b);
        }, cols, rows, MathF.Min(ax, bx) - 1, MathF.Min(ay, by) - 1, MathF.Max(ax, bx) + 1, MathF.Max(ay, by) + 1);
        AddPool(r, beam);
        r.Ambient += r.Li.Dark ? 0.005f : 0.03f;
        r.Notes.Add("sun through the window");
    }

    /// <summary>
    /// A window (or, with <paramref name="door"/>, a door open on the day) in the back wall, between
    /// fractions <paramref name="x0"/>..<paramref name="x1"/> of it and heights
    /// <paramref name="v0"/>..<paramref name="v1"/>. Its light runs toward the viewer, its panes
    /// spreading on the floor: <paramref name="slant"/> leans it to one side.
    /// </summary>
    public static void BackSun(Room r, float x0, float x1, float v0, float v1, int cols = 2, int rows = 2, float slant = 0.3f, bool door = false)
    {
        float th = Throw(r);
        float s = Back(r);
        // Back-wall fractions to room X (the back wall spans BX0..BX1 of the frame).
        float X0 = r.BX0 / r.W + (r.BX1 - r.BX0) / r.W * x0, X1 = r.BX0 / r.W + (r.BX1 - r.BX0) / r.W * x1;
        // The back wall stands at t=0; a fraction X of it is X itself in room units only at s=1, so
        // map through the screen: room X at the back = (screen - Vx)/s + Vx over W.
        float RX(float sx) => ((sx * r.W - r.Vx) / s + r.Vx) / r.W;
        float rx0 = RX(X0), rx1 = RX(X1);
        var beam = new Beam
        {
            Window = (a, b) => (rx0 + (rx1 - rx0) * a, 0, v0 + (v1 - v0) * b),
            DX = slant * th, DT = 0.55f * th,
            Cols = door ? 1 : cols, Rows = door ? 1 : rows,
        };
        (beam.Strength, beam.Y, beam.P) = SunOf(r);
        if (door) beam.Strength *= 1.15f;
        Of(r).Beams.Add(beam);
        var (ax, ay) = At(r, rx0, 0, v1);
        var (bx, by) = At(r, rx1, 0, v0);
        if (door)
        {
            byte m = r.C.Mat($"door{r.C.Mats.Count}", Sky.SkyRamp, Edge.Contour, 3, bg: 1.6f);
            r.C.Paint((float x, float y, ref Px p) =>
            {
                var (l, yy, pp) = Sky.At(r.Tod, 0.55f + 0.4f * (y - ay) / MathF.Max(1, by - ay));
                p.M = m; p.L = l; p.Y = yy; p.P = pp;
            }, ax, ay, bx, by);
        }
        else
            Glass(r, (x, y) =>
            {
                float a = (x - ax) / (bx - ax), b = 1 - (y - ay) / (by - ay);
                if (a < 0 || a > 1 || b < 0 || b > 1) return null;
                return (a, b);
            }, cols, rows, ax, ay, bx, by);
        AddPool(r, beam);
        r.Ambient += r.Li.Dark ? 0.005f : 0.03f;
        r.Notes.Add(door ? "the day through the door" : "sun through the window");
    }

    /// <summary>A radial source where a beam's panes land, so what stands in them is lit.</summary>
    static void AddPool(Room r, Beam b)
    {
        var (X, t, V) = b.Window(0.5f, 0.5f);
        var (fx, fy) = At(r, X + V * b.DX, t + V * b.DT, 0);
        var (wx, wy) = At(r, X, t, V);
        float rad = MathF.Max(6, MathF.Sqrt((fx - wx) * (fx - wx) + (fy - wy) * (fy - wy)) * 0.8f);
        r.Sources.Add((fx, fy - 1, rad, b.Strength * 0.35f, b.Y * 0.8f, b.P));
        Key(r, (fx + wx) / 2, (fy + wy) / 2);
    }

    /// <summary>Where the room's main light is (the first source declared through this kit): the
    /// side a silhouette is rim-lit from.</summary>
    public static (float x, float y) Key(Room r)
    {
        var st = Of(r);
        return float.IsNaN(st.KeyX) ? (r.Vx, r.Vy) : (st.KeyX, st.KeyY);
    }

    /// <summary>Declares where the main light is, unless one already is.</summary>
    public static void Key(Room r, float x, float y)
    {
        var st = Of(r);
        if (float.IsNaN(st.KeyX)) { st.KeyX = x; st.KeyY = y; }
    }

    static void Splat(Room r, State st)
    {
        if (st.Patch != null) return;
        int PW = r.C.PW, PH = r.C.PH, S = Canvas.S;
        st.Patch = new float[PW * PH]; st.Shaft = new float[PW * PH];
        foreach (var b in st.Beams)
        {
            // Sample the window's panes densely enough that neighbours land a sub-pixel apart.
            var (w0x, w0y) = At(r, b.Window(0, 0).X, b.Window(0, 0).t, b.Window(0, 0).V);
            var (w1x, w1y) = At(r, b.Window(1, 1).X, b.Window(1, 1).t, b.Window(1, 1).V);
            int na = 70, nb = 70, ns = 60;
            for (int i = 0; i < na; i++)
            {
                float a = (i + 0.5f) / na, fa = a * b.Cols;
                if (b.Cols > 1 && MathF.Abs(fa - MathF.Round(fa)) < 0.12f) continue;
                for (int j = 0; j < nb; j++)
                {
                    float bb = (j + 0.5f) / nb, fb = bb * b.Rows;
                    if (b.Rows > 1 && MathF.Abs(fb - MathF.Round(fb)) < 0.12f) continue;
                    var (X, t, V) = b.Window(a, bb);
                    // Down the ray to the floor.
                    for (int k = 0; k <= ns; k++)
                    {
                        float q = k / (float)ns, drop = V * q;
                        float rx = X + drop * b.DX, rt = t + drop * b.DT, rv = V - drop;
                        if (rt > 1.05f) break;
                        var (sx, sy) = At(r, rx, rt, rv);
                        int px = (int)(sx * S), py = (int)(sy * S);
                        if (px < 0 || py < 0 || px >= PW || py >= PH) continue;
                        if (k == ns)
                        {
                            // The patch: a few sub-pixels round the landing, so neighbours join.
                            for (int oy = 0; oy <= 1; oy++) for (int ox = -1; ox <= 1; ox++)
                            {
                                int qx = px + ox, qy = py + oy;
                                if (qx >= 0 && qy >= 0 && qx < PW && qy < PH) st.Patch[qy * PW + qx] = MathF.Max(st.Patch[qy * PW + qx], b.Strength);
                            }
                        }
                        else st.Shaft[py * PW + px] = MathF.Max(st.Shaft[py * PW + px], b.Strength * (1 - q * 0.55f));
                    }
                }
            }
        }
        Blur(st.Patch, PW, PH); Blur(st.Shaft, PW, PH); Blur(st.Shaft, PW, PH);
    }

    static void Blur(float[] a, int w, int h)
    {
        var t = new float[a.Length];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float s = 0; int n = 0;
                for (int i = -1; i <= 1; i++) { int xx = x + i; if (xx < 0 || xx >= w) continue; s += a[y * w + xx]; n++; }
                t[y * w + x] = s / n;
            }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float s = 0; int n = 0;
                for (int j = -1; j <= 1; j++) { int yy = y + j; if (yy < 0 || yy >= h) continue; s += t[yy * w + x]; n++; }
                a[y * w + x] = s / n;
            }
    }

    /// <summary>Lays the windows' panes on the floor: call after <see cref="Floor"/>, before the
    /// furniture (which the pool's source lights).</summary>
    public static void Sunlight(Room r, float gain = 1f)
    {
        var st = Of(r);
        if (st.Beams.Count == 0) return;
        Splat(r, st);
        var (_, y, p) = SunOf(r);
        int PW = r.C.PW, S = Canvas.S;
        var px = r.C.Px;
        for (int i = 0; i < px.Length; i++)
        {
            float k = st.Patch[i] * gain;
            if (k < 0.02f) continue;
            float x = (i % PW + 0.5f) / S, yy = (i / PW + 0.5f) / S;
            if (!OnFloor(r, x, yy)) continue;
            ref Px q = ref px[i];
            q.L = MathF.Min(1.1f, q.L * (1 + 2.2f * k) + 0.35f * k);
            q.Y = MathF.Max(q.Y, y * MathF.Min(1, k * 1.6f)); q.P = r.Li.Dark ? MathF.Max(q.P, p) : q.P * (1 - MathF.Min(1, k));
        }
    }

    /// <summary>The shafts: dust lit along the light's way from the window to the floor, over
    /// everything painted so far.</summary>
    public static void Shafts(Room r, float strength = 0.6f)
    {
        var st = Of(r);
        if (st.Beams.Count == 0) return;
        Splat(r, st);
        var (_, y, p) = SunOf(r);
        float o = r.R.R(0, 100);
        var N = r.N;
        r.C.Paint((float x, float yy, ref Px q) =>
        {
            int i = (int)(yy * Canvas.S) * r.C.PW + (int)(x * Canvas.S);
            float k = st.Shaft[i] * strength;
            if (k < 0.01f) return;
            k *= 0.55f + 0.7f * N.Fbm(o + x * 0.12f, yy * 0.35f, 3);
            q.L = MathF.Min(1.1f, q.L + k * 0.7f);
            q.Y = MathF.Max(q.Y, y * MathF.Min(1, k * 2.5f));
            if (r.Li.Dark) q.P = MathF.Max(q.P, p * MathF.Min(1, k * 3));
        });
        // Rays: a few strokes along the light's way through each pane, the dust caught in it.
        var g = r.C.Sub("rays");
        var (ty, tp) = r.Li.Dark ? (0f, p) : (y, 0f);
        foreach (var b in st.Beams)
            for (int ci = 0; ci < b.Cols; ci++)
                for (int ri = 0; ri < b.Rows; ri++)
                    for (int k = 0; k < 2; k++)
                    {
                        float a = (ci + 0.3f + 0.4f * k) / b.Cols, bb = (ri + 0.5f) / b.Rows;
                        var (X, t, V) = b.Window(a, bb);
                        var (x0, y0) = At(r, X, t, V);
                        var (x1, y1) = At(r, X + V * b.DX, t + V * b.DT, 0);
                        float dx = x1 - x0, dy = y1 - y0, len = MathF.Sqrt(dx * dx + dy * dy);
                        if (len < 2) continue;
                        float ang = MathF.Atan2(dy, dx) * 180 / MathF.PI;   // 90 straight down
                        char ch = ang > 70 && ang < 110 ? '|' : ang >= 110 && ang < 160 ? '/' : ang > 20 && ang <= 70 ? '\\' : '-';
                        for (float q = 1.5f; q < len - 1; q += g.R(1.2f, 2.6f))
                        {
                            float sx = x0 + dx * q / len, sy = y0 + dy * q / len;
                            if (g.Chance(0.35f)) continue;
                            float fade = 1 - q / len * 0.6f;
                            r.C.Stamp((int)sx, (int)sy, ch, (0.45f + 0.35f * fade) * b.Strength / 0.8f * (r.Li.Dark ? 0.7f : 1f), ty, tp);
                        }
                    }
    }

    // ── A hearth's light, declared before the shell ──

    /// <summary>The light of a hearth in the back wall at <paramref name="f"/>, declared ahead of
    /// <see cref="Room.Hearth"/> so the shell is painted lit by it. Call <see cref="Room.Hearth"/>
    /// after the shell with the same arguments, then <see cref="Unlight"/> to drop its second source.</summary>
    public static void HearthGlow(Room r, float f, float h, float fire, float reach = 1f)
    {
        float hx = r.BX0 + (r.BX1 - r.BX0) * f, hy = r.FloorY;
        Key(r, hx, hy - h * r.K * 0.4f);
        r.Sources.Add((hx, hy + 1, r.W * 0.36f * fire * reach, 0.6f * fire, 1f, 0f));
        r.Sources.Add((hx, hy - h * r.K * 0.4f, r.W * 0.16f * fire * reach, 0.35f * fire, 1f, 0f));
    }

    /// <summary>Drops the last source added (a kit method's own, already declared ahead).</summary>
    public static void Unlight(Room r) { if (r.Sources.Count > 0) r.Sources.RemoveAt(r.Sources.Count - 1); }

    // ── The dark foreground ──

    /// <summary>
    /// A big dark shape between the viewer and the light: painted near black, a contour round it,
    /// its edge rim-lit gold on the side facing (<paramref name="lx"/>, <paramref name="ly"/>) —
    /// where the light is. <paramref name="inside"/> is the shape in cells.
    /// </summary>
    public static void Silhouette(Room r, Func<float, float, bool> inside, float x0, float y0, float x1, float y1, float lx, float ly, float rim = 0.6f, string[] ramp = null)
    {
        var C = r.C;
        byte m = C.Mat($"silhouette{C.Mats.Count}", ramp ?? Ramps.Dark, Edge.Contour, 14);
        float o = r.R.R(0, 100);
        C.Paint((float x, float y, ref Px p) =>
        {
            if (!inside(x, y)) return;
            float dx = lx - x, dy = ly - y, len = MathF.Max(0.01f, MathF.Sqrt(dx * dx + dy * dy));
            dx /= len; dy /= len;
            bool edge = !inside(x + dx * 0.7f, y + dy * 0.7f);
            float lit = MathF.Min(1, r.LightAt(x, y));
            p.M = m;
            p.L = edge ? rim * lit + 0.05f : 0.015f + 0.05f * r.N.Fbm(o + x * 0.3f, y * 0.3f, 2);
            p.Y = edge ? 0.85f : 0.2f; p.P = r.Li.Dark && !edge ? 0.4f : 0.05f;
        }, x0, y0, x1, y1);
    }

    /// <summary>The outdoor twin of <see cref="Silhouette(Room, Func{float, float, bool}, float)"/>:
    /// a dark shape over the whole frame with a gold rim on the side facing the sun (or the bright
    /// middle of the horizon when the sun is off the frame), for a near thing seen against the sky.</summary>
    public static void Silhouette(Land l, Func<float, float, bool> inside, float rim = 0.6f)
    {
        var C = l.C;
        byte m = C.Mat($"silhouette{C.Mats.Count}", Ramps.Dark, Edge.Contour, 14);
        float o = l.R.R(0, 100);
        bool sun = l.Sun.x > 0 && l.Sun.x < l.W && l.Sun.y > 0;
        float lx = sun ? l.Sun.x : l.W * 0.5f, ly = sun ? l.Sun.y : l.Horizon - 2;
        C.Paint((float x, float y, ref Px p) =>
        {
            if (!inside(x, y)) return;
            float dx = lx - x, dy = ly - y, len = MathF.Max(0.01f, MathF.Sqrt(dx * dx + dy * dy));
            dx /= len; dy /= len;
            bool edge = !inside(x + dx * 0.7f, y + dy * 0.7f);
            p.M = m;
            p.L = edge ? rim * (0.35f + 0.65f * l.Li.K) + 0.05f : 0.015f + 0.05f * l.N.Fbm(o + x * 0.3f, y * 0.3f, 2);
            p.Y = edge ? 0.85f : 0.2f; p.P = l.Li.Dark && !edge ? 0.4f : 0.05f;
        });
    }

    /// <summary>A silhouette over the whole frame, rim-lit from the room's key light.</summary>
    public static void Silhouette(Room r, Func<float, float, bool> inside, float rim = 0.6f)
    {
        var (lx, ly) = Key(r);
        Silhouette(r, inside, 0, 0, r.W, r.H, lx, ly, rim);
    }

    /// <summary>A lamp's light declared ahead (as <see cref="Room.Lamp"/> throws it), for
    /// <see cref="Relight"/>; call <see cref="Room.Lamp"/> after with the same arguments and
    /// <see cref="Unlight"/>.</summary>
    public static void LampGlow(Room r, float x, float drop = 0.35f, float s = 0.45f)
    {
        float y = r.BY0 + (r.FloorY - r.BY0) * drop;
        Key(r, x, y);
        r.Sources.Add((x, y, r.W * 0.45f, s, 1, 0));
    }

    /// <summary>A lantern standing or hung low at (x, y): a small warm source, its glyph and glow.
    /// Placed before <see cref="Relight"/> it lights the shell too.</summary>
    public static void Lantern(Room r, float x, float y, float s = 0.5f)
    {
        Key(r, x, y);
        r.Sources.Add((x, y, r.W * 0.38f, s, 1, 0));
        r.C.Stamp((int)x, (int)y - 1, '^', 0.6f, 0.4f);
        r.C.StampText((int)x - 1, (int)y, "[◘]", 1f, 1f);
        r.C.Glow(x, y, 4.5f * r.K, 0.45f, 1, 0);
        r.Notes.Add("lantern");
    }

    // ── Things built in the room's own perspective ──

    static float Kt(Room r, float t) { float s = Back(r); return 1 / (1 / s + (1 - 1 / s) * t); }
    static float Tk(Room r, float k) { float s = Back(r); return (1 / k - 1 / s) / (1 - 1 / s); }

    /// <summary>
    /// A long level thing in the room's perspective — a table, a counter, a bed of earth — from
    /// <paramref name="X0"/>..<paramref name="X1"/> across and <paramref name="t0"/>..<paramref name="t1"/>
    /// in, its top at height <paramref name="V"/> and its near face <paramref name="thick"/> deep:
    /// its sides run to the vanishing point, a leading line. Lit where it stands.
    /// </summary>
    public static void Slab(Room r, float X0, float X1, float t0, float t1, float V, float thick, string[] ramp = null, float yT = 0.45f, float pT = 0f, float bright = 1f, float face = 0.25f, string[] faceRamp = null)
    {
        var C = r.C;
        byte top = C.Mat($"slab{C.Mats.Count}", ramp ?? Ramps.Wood, Edge.Contour, 9);
        byte fm = C.Mat($"slabface{C.Mats.Count}", faceRamp ?? Ramps.Dark, Edge.Contour, 10);
        float kn = Kt(r, t1), kf = Kt(r, t0);
        var (ax, ay) = At(r, X0, t1, V - thick); var (bx, by) = At(r, X1, t1, V - thick);
        var (cx, cy) = At(r, X0, t0, V); var (dx, dy) = At(r, X1, t0, V);
        float x0 = MathF.Min(MathF.Min(ax, cx), MathF.Min(bx, dx)) - 1, x1 = MathF.Max(MathF.Max(ax, cx), MathF.Max(bx, dx)) + 1;
        float y0 = MathF.Min(cy, dy) - 1, y1 = MathF.Max(ay, by) + 1;
        float hv = (1 - V) * r.H - r.Vy;
        C.Paint((float x, float y, ref Px p) =>
        {
            // The near face: a vertical plane at t1.
            {
                float X = ((x - r.Vx) / kn + r.Vx) / r.W, Vf = 1 - ((y - r.Vy) / kn + r.Vy) / r.H;
                if (X >= X0 && X <= X1 && Vf <= V && Vf >= V - thick)
                {
                    var (ty, tp) = r.TintAt(x, y, yT * 0.6f, pT);
                    p.M = fm; p.L = r.LightAt(x, y) * face * bright * (faceRamp == null ? 1 : 0.7f + 0.5f * r.N.Fbm(x * 0.8f, y * 1.6f, 2)) + 0.02f; p.Y = ty; p.P = tp; return;
                }
            }
            // The top: a level plane at V.
            if (MathF.Abs(hv) < 0.01f) return;
            float k = (y - r.Vy) / hv;
            if (k <= kf * 0.999f || k > kn) return;
            float t = Tk(r, k), Xt = ((x - r.Vx) / k + r.Vx) / r.W;
            if (Xt < X0 || Xt > X1 || t < t0 || t > t1) return;
            var (ty2, tp2) = r.TintAt(x, y, yT, pT);
            p.M = top; p.L = MathF.Min(1, r.LightAt(x, y) * (0.55f + 0.3f * r.N.Fbm(Xt * 20, t * 6, 2)) * bright) + 0.03f; p.Y = ty2; p.P = tp2;
        }, x0, y0, x1, y1);
    }

    /// <summary>Glyphs set along a line of the room, from depth <paramref name="t0"/> to
    /// <paramref name="t1"/> at (X, V): the things standing on a slab, hanging from a beam, lying
    /// in a bed. The step closes up with distance.</summary>
    public static void Along(Room r, float X, float t0, float t1, float V, string glyphs, float step = 0.06f, float lum = 0.8f, float yT = 0.5f, float pT = 0f, string tag = "along")
    {
        var g = r.C.Sub(tag + X + V);
        for (float t = t1; t >= t0; t -= step * (0.6f + 0.8f * g.F()))
        {
            var (x, y) = At(r, X, t, V);
            var (ty, tp) = r.TintAt(x, y, yT, pT);
            r.C.Stamp((int)x, (int)y, glyphs[g.I(0, glyphs.Length)], MathF.Min(1, lum * (0.35f + r.LightAt(x, y))), ty, tp);
        }
    }

    /// <summary>A door or a dark panel in a side wall (<paramref name="side"/> -1 left, 1 right),
    /// between depths <paramref name="t0"/>..<paramref name="t1"/> and heights
    /// <paramref name="v0"/>..<paramref name="v1"/>, lit where it stands, its frame a contour.</summary>
    public static void Panel(Room r, int side, float t0, float t1, float v0, float v1, string[] ramp = null, float yT = 0.4f)
    {
        float s = Back(r);
        byte m = r.C.Mat($"panel{r.C.Mats.Count}", ramp ?? Ramps.Wood, Edge.Contour, 5);
        var (ax, ay) = At(r, side > 0 ? 1 : 0, t0, v1);
        var (bx, by) = At(r, side > 0 ? 1 : 0, t1, v0);
        r.C.Paint((float x, float y, ref Px p) =>
        {
            float k = side > 0 ? (x - r.Vx) / (r.W - r.Vx) : (r.Vx - x) / MathF.Max(0.5f, r.Vx);
            if (k <= 0) return;
            float t = (1 / k - 1 / s) / (1 - 1 / s);
            float V = 1 - ((y - r.Vy) / k + r.Vy) / r.H;
            if (t < t0 || t > t1 || V < v0 || V > v1) return;
            var (ty, tp) = r.TintAt(x, y, yT, 0.05f);
            p.M = m; p.L = r.LightAt(x, y) * 0.35f * (0.7f + 0.3f * MathF.Sin((t - t0) / (t1 - t0) * 18)) + 0.02f; p.Y = ty; p.P = tp;
        }, MathF.Min(ax, bx) - 1, MathF.Min(ay, by) - 1, MathF.Max(ax, bx) + 1, MathF.Max(ay, by) + 1);
    }

    /// <summary>A glazed roof: the ceiling is panes of the hour's sky between glazing bars that run
    /// to the vanishing point, crossed by purlins. Raises the room's light.</summary>
    public static void Glaze(Room r, int bars = 7, int purlins = 4)
    {
        var C = r.C;
        byte glass = C.Mat($"roofglass{C.Mats.Count}", Sky.SkyRamp, Edge.None, 3, bg: 1.5f);
        byte bar = C.Mat($"glazingbar{C.Mats.Count}", new[] { "." }, Edge.Linear, 6);
        float s = Back(r);
        C.Paint((float x, float y, ref Px p) =>
        {
            float top = x < r.BX0 ? r.BY0 * (x / r.BX0) : x > r.BX1 ? r.BY0 * ((r.W - x) / (r.W - r.BX1)) : r.BY0;
            if (y > top) return;
            // The ceiling plane V=1: k from y, then X and t.
            float k = (y - r.Vy) / (0 - r.Vy);
            if (k <= 0) return;
            float t = (1 / k - 1 / s) / (1 - 1 / s), X = ((x - r.Vx) / k + r.Vx) / r.W;
            float fb = X * bars, ft = t * purlins;
            bool isBar = MathF.Abs(fb - MathF.Round(fb)) < 0.06f + 0.04f * (1 - t) || MathF.Abs(ft - MathF.Round(ft)) < 0.05f;
            if (isBar) { p.M = bar; p.L = 0.06f + r.Ambient * 0.2f; p.Y = 0.3f; p.P = r.Li.P * 0.4f; return; }
            var (l, yy, pp) = Sky.At(r.Tod, 0.2f + 0.6f * t);
            p.M = glass; p.L = l; p.Y = yy; p.P = pp;
        }, 0, 0, r.W, r.BY0 + 1);
        r.Ambient += r.Li.Dark ? 0.02f : 0.12f;
        r.Notes.Add("a glass roof");
    }

    /// <summary>One glyph set into the room at (x, y), lit where it stands.</summary>
    public static void Dot(Room r, float x, float y, char ch, float yT = 0.4f, float pT = 0f)
    {
        var (ty, tp) = r.TintAt(x, y, yT, pT);
        r.C.Stamp((int)x, (int)y, ch, MathF.Min(1, 0.3f + r.LightAt(x, y) * 0.9f), ty, tp);
    }

    /// <summary>How many cells a thing of one cell at the frame measures at depth t: what a
    /// silhouette standing at t is scaled by.</summary>
    public static float ScaleAt(Room r, float t) => Kt(r, t) * r.H / 30f;

    /// <summary>
    /// A round thing in the room's perspective — a millstone, a vat, a well-head — centred at
    /// (<paramref name="cx"/>, <paramref name="ct"/>) with radius <paramref name="rad"/> across,
    /// its top at height <paramref name="V"/> and its side <paramref name="thick"/> deep.
    /// </summary>
    public static void Disc(Room r, float cx, float ct, float rad, float V, float thick, string[] ramp = null, float yT = 0.3f, float pT = 0f, float hole = 0f)
    {
        var C = r.C;
        byte top = C.Mat($"disc{C.Mats.Count}", ramp ?? Ramps.Stone, Edge.Contour, 9);
        byte side = C.Mat($"discside{C.Mats.Count}", Ramps.Dark, Edge.Contour, 10);
        // Depth is foreshortened: the disc's radius in t is its radius across times the room's
        // proportions, taken at its centre.
        float rt = rad * 1.6f;
        float hv = (1 - V) * r.H - r.Vy;
        var (x0, y0) = At(r, cx - rad, ct - rt, V); var (x1, y1) = At(r, cx + rad, ct + rt, V - thick);
        float xa = MathF.Min(x0, x1) - 3, xb = MathF.Max(x0, x1) + 3;
        C.Paint((float x, float y, ref Px p) =>
        {
            if (MathF.Abs(hv) > 0.01f)
            {
                float k = (y - r.Vy) / hv;
                if (k > 0)
                {
                    float t = Tk(r, k), X = ((x - r.Vx) / k + r.Vx) / r.W;
                    float dx = (X - cx) / rad, dt = (t - ct) / rt, d2 = dx * dx + dt * dt;
                    if (d2 <= 1)
                    {
                        var (ty, tp) = r.TintAt(x, y, yT, pT);
                        p.M = top; p.L = MathF.Min(1, r.LightAt(x, y) * (d2 < hole * hole ? 0.15f : 0.5f + 0.25f * MathF.Sin(MathF.Sqrt(d2) * 14))) + 0.03f; p.Y = ty; p.P = tp;
                        return;
                    }
                }
            }
            // The side: below the top's rim, down to the floor of the thickness.
            for (float vv = V - thick; vv < V; vv += thick / 6)
            {
                float hh = (1 - vv) * r.H - r.Vy, k2 = (y - r.Vy) / hh;
                if (k2 <= 0) continue;
                float t2 = Tk(r, k2), X2 = ((x - r.Vx) / k2 + r.Vx) / r.W;
                float ex = (X2 - cx) / rad, et = (t2 - ct) / rt;
                if (ex * ex + et * et <= 1 && et > -0.2f)
                {
                    p.M = side; p.L = r.LightAt(x, y) * 0.22f + 0.02f; p.Y = yT * 0.5f; p.P = pT; return;
                }
            }
        }, xa, MathF.Min(y0, y1) - 2, xb, MathF.Max(y0, y1) + 2);
    }

    /// <summary>A person seen from behind, seated or standing, head and shoulders black against
    /// what they look at; (x, y) is the foot of the shoulders, s the scale.</summary>
    public static Func<float, float, bool> Sitter(float x, float y, float s) =>
        Or(Ell(x, y + 0.5f * s, 5.2f * s, 3.4f * s), Ell(x, y - 3.6f * s, 2.1f * s, 2.4f * s), Box(x - 0.9f * s, y - 2f * s, x + 0.9f * s, y));

    // ── Shapes, in cells ──

    public static Func<float, float, bool> Or(params Func<float, float, bool>[] fs) => (x, y) => { foreach (var f in fs) if (f(x, y)) return true; return false; };
    public static Func<float, float, bool> Ell(float cx, float cy, float rx, float ry) => (x, y) => InEllipse(x, y, cx, cy, rx, ry);
    public static Func<float, float, bool> Box(float x0, float y0, float x1, float y1) => (x, y) => InRect(x, y, x0, y0, x1, y1);
    public static Func<float, float, bool> Bar(float ax, float ay, float bx, float by, float w) => (x, y) =>
    {
        float dx = bx - ax, dy = by - ay, t = Math.Clamp(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy + 1e-6f), 0, 1);
        float ex = ax + dx * t - x, ey = ay + dy * t - y;
        return ex * ex + ey * ey <= w * w / 4;
    };

    /// <summary>A barrel standing on <paramref name="bottom"/>: bellied staves.</summary>
    public static Func<float, float, bool> Barrel(float cx, float bottom, float w, float h) => (x, y) =>
    {
        float v = (y - (bottom - h)) / h;
        if (v < 0 || v > 1) return false;
        return MathF.Abs(x - cx) < w / 2 * (0.82f + 0.18f * MathF.Sin(v * MathF.PI));
    };

    /// <summary>A sack slumped on <paramref name="bottom"/>, tied at the neck.</summary>
    public static Func<float, float, bool> Sack(float cx, float bottom, float w, float h) =>
        Or(Ell(cx, bottom - h * 0.38f, w / 2, h * 0.4f), Ell(cx, bottom - h * 0.75f, w * 0.32f, h * 0.22f), Box(cx - w * 0.08f, bottom - h, cx + w * 0.08f, bottom - h * 0.8f));

    /// <summary>A heap of hay or straw on <paramref name="bottom"/>, its top ragged.</summary>
    public static Func<float, float, bool> Heap(Noise n, float cx, float bottom, float w, float h, float o = 0) => (x, y) =>
    {
        float u = (x - cx) / (w / 2);
        if (MathF.Abs(u) > 1 || y > bottom) return false;
        float top = bottom - h * MathF.Sqrt(1 - u * u) * (0.8f + 0.35f * n.Fbm(o + x * 0.7f, 3, 2));
        return y >= top;
    };

    /// <summary>A post of a doorway standing at the frame's edge (<paramref name="side"/> -1 left, 1
    /// right), with its lintel across the top when <paramref name="lintel"/> &gt; 0: the viewer is
    /// standing in the doorway.</summary>
    public static void Doorframe(Room r, int side, float width = 3.5f, float lintel = 2.5f)
    {
        float w = width * r.K / 0.75f, l = lintel * r.K / 0.75f;
        float lx = r.Vx, ly = r.Vy;
        Silhouette(r, (x, y) => (side <= 0 && x < w) || (side >= 0 && x > r.W - w) || y < l, 0, 0, r.W, r.H, lx, ly, 0.5f);
    }

    /// <summary>A beam across the top of the frame, the nearest of the ceiling's, black against
    /// what it frames.</summary>
    public static void TieBeam(Room r, float y = 0.04f, float thick = 2.2f, float sag = 0f)
    {
        float t = thick * r.K / 0.75f, yy = r.H * y;
        Silhouette(r, (x, py) => py > yy + sag * MathF.Sin(x / r.W * MathF.PI) && py < yy + t + sag * MathF.Sin(x / r.W * MathF.PI), 0, 0, r.W, yy + t + sag + 1, r.Vx, r.Vy, 0.35f);
    }

    /// <summary>A rank of a prop along one wall, receding to the vanishing point: the row of beds,
    /// stalls, tables or barrels the eye runs down into the picture.</summary>
    public static void Rank(Room r, string[][] rows, float f, int n, float d0, float d1, float w, float h, float y = 0.45f, float p = 0f)
    {
        for (int i = n - 1; i >= 0; i--)
        {
            float d = n == 1 ? d0 : d0 + (d1 - d0) * i / (n - 1);
            Kit.Put(r, rows, f, d, w, h, y, p);
        }
    }

    // ── Shapes for silhouettes (in cells) ──

    public static bool InEllipse(float x, float y, float cx, float cy, float rx, float ry)
    {
        float u = (x - cx) / rx, v = (y - cy) / ry; return u * u + v * v <= 1;
    }

    public static bool InRect(float x, float y, float x0, float y0, float x1, float y1) => x >= x0 && x <= x1 && y >= y0 && y <= y1;
}
