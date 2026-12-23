#nullable disable
namespace Cathedral.Game.AreaArt;

public enum WallKind { Plaster, Brick, Ashlar, Timber, Rock, Wattle, Planks, Ice, Canvas }
public enum FloorKind { Boards, Flags, Earth, Straw, Tiles, Rock, Water, Sand }

/// <summary>
/// The interior kit: a room seen from its open side in one-point perspective — the back wall face
/// on, the side walls, the floor and the ceiling converging on it — lit by its openings and by the
/// light sources placed in it. Furniture stands on the floor by depth (0 against the back wall, 1 at
/// the picture's foot), larger and darker the nearer it is.
///
/// <para>Light is one model for the whole room: the hour's light through the openings
/// (<see cref="Light.Indoor"/>) plus every source added with <see cref="Fire"/>, <see cref="Candle"/>
/// or <see cref="Lamp"/>. Everything painted asks <see cref="LightAt"/>, so a stool beside the hearth
/// is lit and one in the corner is not. Sources must therefore be placed before the furniture.</para>
/// </summary>
public sealed class Room
{
    public readonly Canvas C;
    public readonly Rng R;
    public readonly Noise N;
    public readonly Light Li;
    public readonly Tod Tod;
    public readonly int W, H;
    public readonly float K;
    /// <summary>The back wall: x from BX0 to BX1, y from BY0 (ceiling) to FloorY (its foot).</summary>
    public float BX0, BX1, BY0, FloorY;
    public float Vx, Vy;
    public float Ambient;
    public readonly List<(float x, float y, float r, float s, float yT, float pT)> Sources = new();
    public readonly List<string> Notes = new();
    /// <summary>The warm or cold cast of the room's own light (a hearth, candles).</summary>
    public float WarmY, WarmP;

    public Room(Canvas c, Tod tod, float depth = 0.5f, float height = 0.5f)
    {
        C = c; R = c.Rng; N = c.N; Tod = tod; Li = new Light(tod);
        W = c.W; H = c.H; K = W / 80f;
        // depth: 0 a shallow room (big back wall), 1 a long hall (small back wall).
        float inset = 0.12f + 0.16f * depth;
        BX0 = W * (inset + R.R(-0.04f, 0.04f));
        BX1 = W * (1 - inset + R.R(-0.04f, 0.04f));
        BY0 = H * (0.08f + 0.1f * depth);
        FloorY = H * (0.62f + 0.06f * height - 0.05f * depth);
        Vx = (BX0 + BX1) / 2; Vy = (BY0 + FloorY) / 2;
        Ambient = Li.Indoor * 1.35f + 0.04f;
        WarmY = 0.3f; WarmP = 0.15f;
    }

    public string Caption => string.Join(", ", new[] { Tod.ToString().ToLower() }.Concat(Notes));

    byte M(string name, string[] ramp, Edge e, int z, float bg = 1f) => C.Mat(name, ramp, e, z, bg: bg);

    /// <summary>How lit a point of the room is: the openings' ambient light and every source.</summary>
    public float LightAt(float x, float y)
    {
        float l = Ambient;
        foreach (var s in Sources)
        {
            float dx = (x - s.x) / s.r, dy = (y - s.y) / s.r * 1.3f;
            float d2 = dx * dx + dy * dy;
            if (d2 < 1) { float k = 1 - d2; l += s.s * k * k; }
        }
        return MathF.Min(1.1f, l);
    }

    /// <summary>The tint at a point: the hour's cast near the openings, the fire's cast near a fire.</summary>
    public (float y, float p) TintAt(float x, float y, float baseY = 0, float baseP = 0)
    {
        float ty = baseY, tp = MathF.Max(baseP, Li.Dark ? 0.45f : Li.P * 0.5f);
        foreach (var s in Sources)
        {
            float dx = (x - s.x) / s.r, dy = (y - s.y) / s.r;
            float k = MathF.Max(0, 1 - dx * dx - dy * dy);
            ty = MathF.Max(ty, s.yT * k * 1.2f);
            tp += (s.pT - tp) * k;
        }
        return (MathF.Min(1, ty), MathF.Min(1, tp));
    }

    // ── Where a point is ──
    /// <summary>The floor's y at depth d (0 the back wall's foot, 1 the bottom).</summary>
    public float YAt(float d) => FloorY + d * (H - FloorY);
    /// <summary>The x of a point at horizontal fraction f across the room, at depth d.</summary>
    public float XAt(float f, float d)
    {
        float l = BX0 + (0 - BX0) * d * 1.15f, r = BX1 + (W - BX1) * d * 1.15f;
        return l + (r - l) * f;
    }
    public float Scale(float d) => (0.55f + 0.6f * d) * K;

    // ── The shell ──

    /// <summary>Back wall, side walls, ceiling and floor.</summary>
    public void Shell(WallKind wall, FloorKind floor, WallKind? sides = null, bool beams = false, bool vault = false)
    {
        var sw = sides ?? wall;
        PaintWall(wall, (x, y) => x >= BX0 && x <= BX1 && y >= BY0 && y <= FloorY, 1f, 0);
        // Side walls: between the frame's edge and the back wall's, inside the converging lines.
        PaintWall(sw, (x, y) => x < BX0 && y > BY0 * (x / BX0) && y < H + (FloorY - H) * (x / BX0), 0.85f, -1);
        PaintWall(sw, (x, y) => x > BX1 && y > BY0 * ((W - x) / (W - BX1)) && y < H + (FloorY - H) * ((W - x) / (W - BX1)), 0.85f, 1);
        // Ceiling.
        byte ceil = M("ceiling", vault ? Ramps.Stone : Ramps.Wood, Edge.None, 1);
        C.Paint((float x, float y, ref Px p) =>
        {
            float t = x < BX0 ? BY0 * (x / BX0) : x > BX1 ? BY0 * ((W - x) / (W - BX1)) : BY0;
            if (y > t) return;
            p.M = ceil; p.L = LightAt(x, y) * 0.45f * (0.7f + 0.4f * N.Fbm(x * 0.2f, y * 0.5f, 2)) + 0.02f;
            (p.Y, p.P) = TintAt(x, y, 0.1f, 0.1f);
        }, 0, 0, W, BY0 + 1);
        if (beams)
        {
            byte beam = M("beam", Ramps.Wood, Edge.Contour, 3);
            int n = 4;
            for (int i = 0; i <= n; i++)
            {
                float f = i / (float)n;
                // Beams run front to back: from the frame's top edge to the back wall's top edge.
                float xb = BX0 + (BX1 - BX0) * f, xf = -W * 0.1f + W * 1.2f * f;
                C.Line(beam, xf, -0.5f, xb, BY0, 1.1f * K, LightAt(xb, BY0) * 0.35f + 0.03f, 0.35f, 0.1f);
            }
            C.Rect(beam, BX0, BY0 - 0.2f, BX1, BY0 + 0.8f, (x, y) => LightAt(x, y) * 0.35f + 0.03f, 0.35f, 0.1f);
        }
        if (vault)
        {
            byte rib = M("rib", new[] { "." }, Edge.Linear, 3);
            for (int i = 0; i < 3; i++)
            {
                float y0 = BY0 * (0.2f + 0.3f * i);
                C.Curve(rib, 0, y0 + BY0 * 0.6f, W / 2f, y0 - BY0 * 0.3f, W, y0 + BY0 * 0.6f, 0.5f, 0.5f, 0.18f + Ambient * 0.3f);
            }
        }
        PaintFloor(floor);
    }

    void PaintWall(WallKind kind, Func<float, float, bool> where, float bright, int side)
    {
        string[] ramp = kind switch
        {
            WallKind.Plaster or WallKind.Wattle => Ramps.Plaster,
            WallKind.Brick => Ramps.Stone,
            WallKind.Ashlar => Ramps.Stone,
            WallKind.Timber or WallKind.Planks => Ramps.Wood,
            WallKind.Ice => Ramps.Ice,
            WallKind.Canvas => Ramps.Cloth,
            _ => Ramps.Rock,
        };
        byte m = M($"wall{kind}{side}", ramp, Edge.Contour, side == 0 ? 2 : 1);
        float o = R.R(0, 100);
        C.Paint((float x, float y, ref Px p) =>
        {
            if (!where(x, y)) return;
            float lum = LightAt(x, y) * bright;
            float tex = N.Fbm(o + x * 0.15f, y * 0.25f, 4);
            float pat = 1f;
            switch (kind)
            {
                case WallKind.Ashlar:
                {
                    int course = (int)MathF.Floor(y / (2.2f * K));
                    float bx = (x + (course & 1) * 2.5f * K) / (5 * K);
                    float fy = y / (2.2f * K) - course, fx = bx - MathF.Floor(bx);
                    pat = (fy < 0.12f || fx < 0.06f) ? 0.4f : 0.85f + 0.3f * N.H((int)bx, course);
                    break;
                }
                case WallKind.Timber:
                case WallKind.Planks:
                {
                    float u = x / (2.2f * K);
                    pat = u - MathF.Floor(u) < 0.12f ? 0.45f : 0.9f + 0.2f * N.Fbm(u, y * 0.4f, 2);
                    break;
                }
                case WallKind.Rock:
                {
                    var (d1, d2, id) = N.Voronoi(o + x / (5 * K), y / (3 * K));
                    pat = (0.55f + 0.45f * ((id >> 3) & 0xFF) / 255f) * (0.55f + 0.45f * Math.Clamp((d2 - d1) * 3, 0, 1));
                    break;
                }
                case WallKind.Wattle:
                    pat = 0.7f + 0.3f * MathF.Sin(x * 2.4f / K + MathF.Sin(y * 1.6f) * 1.2f);
                    break;
                case WallKind.Ice:
                    lum = lum * 0.7f + 0.25f;
                    break;
            }
            var (ty, tp) = TintAt(x, y, kind == WallKind.Timber || kind == WallKind.Planks ? 0.35f : 0.05f, kind == WallKind.Ice ? 0.3f : 0.05f);
            p.M = m; p.L = lum * (0.45f + 0.55f * tex) * pat + 0.03f; p.Y = ty; p.P = tp;
        });
        if (kind == WallKind.Brick && side == 0)
        {
            byte brick = M($"brick{side}", Ramps.Stone, Edge.None, 1);
            Interior.Brick(C, brick, m, where, (x, y) => LightAt(x, y) * bright * 0.7f + 0.03f, WarmY * 0.6f, 0.08f, 1f, 4f * K);
        }
    }

    void PaintFloor(FloorKind kind)
    {
        byte m = M("floor", kind switch
        {
            FloorKind.Boards => Ramps.Wood,
            FloorKind.Flags or FloorKind.Tiles => Ramps.Flags,
            FloorKind.Straw => Ramps.Straw,
            FloorKind.Water => Ramps.Water,
            FloorKind.Sand => Ramps.Sand,
            FloorKind.Rock => Ramps.Rock,
            _ => Ramps.Soil,
        }, Edge.None, 2, bg: kind == FloorKind.Water ? 1.3f : 1f);
        float o = R.R(0, 100);
        C.Paint((float x, float y, ref Px p) =>
        {
            if (y < FloorY) return;
            float l = x < BX0 ? H + (FloorY - H) * (x / BX0) : x > BX1 ? H + (FloorY - H) * ((W - x) / (W - BX1)) : FloorY;
            if (y < l) return;
            float dy = MathF.Max(0.3f, y - Vy);
            float u = (x - Vx) / dy, z = 30 / dy;
            float pat = 1;
            switch (kind)
            {
                case FloorKind.Boards:
                {
                    float f = u * 1.8f - MathF.Floor(u * 1.8f);
                    pat = f < 0.08f ? 0.45f : 0.8f + 0.35f * N.Fbm(u * 3, z * 0.8f, 3);
                    break;
                }
                case FloorKind.Flags:
                {
                    var (d1, d2, _) = N.Voronoi(o + u * 1.3f, z * 0.45f);
                    pat = d2 - d1 < 0.05f ? 0.6f : 0.85f + 0.25f * N.Fbm(u, z, 2);   // joints thin: thick ones crossed every floor with black
                    break;
                }
                case FloorKind.Tiles:
                {
                    bool odd = (((int)MathF.Floor(u * 1.6f) + (int)MathF.Floor(z * 0.5f)) & 1) == 1;
                    pat = odd ? 0.55f : 1f;
                    break;
                }
                case FloorKind.Water:
                    pat = 0.5f + 0.7f * N.Fbm(o + x * 0.1f, z * 0.6f, 3);
                    break;
                default:
                    pat = 0.6f + 0.6f * N.Fbm(o + x * 0.3f, y * 0.8f, 3);
                    break;
            }
            float lum = LightAt(x, y) * (0.5f + 0.25f * (y - FloorY) / (H - FloorY));
            var (ty, tp) = TintAt(x, y, kind is FloorKind.Boards or FloorKind.Straw ? 0.35f : 0.05f, kind == FloorKind.Water ? 0.3f : 0.05f);
            p.M = m; p.L = lum * pat + 0.03f; p.Y = ty; p.P = tp;
        }, 0, FloorY, W, H);
    }

    // ── Openings ──

    /// <summary>
    /// A window on the back wall at horizontal fraction f: the sky of the hour in its panes, a cross of
    /// glazing bars, and the light it lets in. Raises the room's ambient light by day.
    /// </summary>
    public void Window(float f, float w = 8, float h = 7, float top = 0.18f, bool bars = true, bool arched = false)
    {
        w *= K; h *= K;
        float wx = BX0 + (BX1 - BX0) * f - w / 2, wy = BY0 + (FloorY - BY0) * top;
        byte glass = M($"glass{C.Mats.Count}", Sky.SkyRamp, Edge.None, 2, bg: 1.6f);
        C.Paint((float x, float y, ref Px p) =>
        {
            if (arched)
            {
                float u = (x - wx - w / 2) / (w / 2), v = (y - wy - w / 2) / (w / 2);
                if (y < wy + w / 2 && u * u + v * v > 1) return;
            }
            var (l, yy, pp) = Sky.At(Tod, (y - wy) / h * 0.7f + 0.3f);
            p.M = glass; p.L = l; p.Y = yy; p.P = pp;
        }, wx, wy, wx + w, wy + h);
        if (Li.Dark)
        {
            var r = C.Sub("window stars" + f);
            for (int i = 0; i < 4; i++) C.Stamp((int)r.R(wx + 1, wx + w - 1), (int)r.R(wy + 1, wy + h - 1), r.Pick('·', '+', '.', '*'), 0.8f, 0, 0.4f);
        }
        byte frame = M($"frame{C.Mats.Count}", Ramps.Wood, Edge.BoxDouble, 6);
        void Bar(float a, float b, float x1, float y1) => C.Rect(frame, a, b, x1, y1, (x, y) => 0.25f + Ambient * 0.3f, 0.4f, Li.P * 0.4f);
        Bar(wx - 0.6f, wy + h - 0.2f, wx + w + 0.6f, wy + h + 0.6f);
        Bar(wx - 0.6f, wy - 0.6f, wx + 0.2f, wy + h + 0.6f); Bar(wx + w - 0.2f, wy - 0.6f, wx + w + 0.6f, wy + h + 0.6f);
        if (!arched) Bar(wx - 0.6f, wy - 0.6f, wx + w + 0.6f, wy + 0.2f);
        if (bars) { Bar(wx + w / 2 - 0.3f, wy, wx + w / 2 + 0.3f, wy + h); Bar(wx, wy + h / 2 - 0.3f, wx + w, wy + h / 2 + 0.3f); }
        // The light it lets in: by day a pale shaft to the floor, at night almost nothing.
        float s = Li.Dark ? 0.08f : Li.Low ? 0.22f : 0.32f;
        Sources.Add((wx + w / 2, wy + h, w * 1.6f, s, Li.Dark ? 0 : Li.Y + 0.3f, Li.Dark ? 0.6f : Li.P));
        Ambient += Li.Dark ? 0.01f : 0.06f;
    }

    /// <summary>A doorway in the back wall, open on the outside's light, or a dark opening.</summary>
    public void Doorway(float f, float w = 5, float h = 0.7f, bool outside = true, bool arched = true)
    {
        w *= K;
        float dh = (FloorY - BY0) * h;
        float dx = BX0 + (BX1 - BX0) * f - w / 2, dy = FloorY - dh;
        byte m = M($"door{C.Mats.Count}", outside ? Sky.SkyRamp : Ramps.Dark, Edge.Contour, 3, bg: outside ? 1.6f : 1f);
        C.Paint((float x, float y, ref Px p) =>
        {
            if (arched && y < dy + w / 2)
            {
                float u = (x - dx - w / 2) / (w / 2), v = (y - dy - w / 2) / (w / 2);
                if (u * u + v * v > 1) return;
            }
            p.M = m;
            if (outside) { var (l, yy, pp) = Sky.At(Tod, 0.9f); p.L = l * (0.8f + 0.2f * (y - dy) / dh); p.Y = yy; p.P = pp; }
            else { p.L = 0.03f; p.Y = 0; p.P = 0.3f; }
        }, dx, dy, dx + w, FloorY);
        if (outside) Sources.Add((dx + w / 2, FloorY, w * 2.5f, Li.Dark ? 0.05f : 0.25f, Li.Y + 0.2f, Li.P));
    }

    // ── Light sources ──

    /// <summary>A hearth in the back wall at f: the opening, its fire, and the light it throws.</summary>
    public void Hearth(float f, float w = 9, float h = 6, float fire = 0.9f)
    {
        w *= K; h *= K;
        float hx = BX0 + (BX1 - BX0) * f, hy = FloorY;
        byte stone = M($"hearthStone{C.Mats.Count}", Ramps.Stone, Edge.Box, 5);
        byte soot = M($"soot{C.Mats.Count}", Ramps.Dark, Edge.None, 4);
        Sources.Add((hx, hy - h * 0.3f, W * 0.55f * fire, 0.55f * fire, 1f, 0f));
        C.Rect(stone, hx - w / 2 - 1.2f * K, hy - h - 1.2f * K, hx + w / 2 + 1.2f * K, hy, (x, y) => LightAt(x, y) * 0.5f + 0.05f, 0.4f, 0.05f);
        C.Rect(soot, hx - w / 2, hy - h, hx + w / 2, hy, (x, y) => 0.04f, 0, 0.2f);
        Flames(hx, hy, w * 0.8f, h * 0.85f, fire);
        Notes.Add(fire > 0.6f ? "fire" : "embers");
    }

    /// <summary>Flames standing on (x, baseY): tongues of the flame ramp, gold, with a glow.</summary>
    public void Flames(float x, float baseY, float w, float h, float fire = 0.9f)
    {
        byte flame = M($"flame{C.Mats.Count}", Ramps.Flame, Edge.None, 6, bg: 1.5f);
        float o = R.R(0, 100);
        C.Paint((float px, float py, ref Px p) =>
        {
            float u = (px - x) / (w / 2), t = (baseY - py) / h;
            if (MathF.Abs(u) > 1 || t < 0 || t > 1) return;
            float tongue = N.Fbm(o + px * 0.6f, py * 0.35f, 3);
            float k = (1 - MathF.Abs(u)) * (1 - t) * fire * (0.6f + 0.8f * tongue);
            if (k < 0.18f) return;
            p.M = flame; p.L = MathF.Min(1, 0.3f + k); p.Y = 1; p.P = 0;
        }, x - w / 2, baseY - h, x + w / 2, baseY);
        C.Glow(x, baseY - h * 0.4f, w * 2f, 0.3f * fire, 1, 0);
    }

    /// <summary>A candle on whatever stands at (x, y), and its small light.</summary>
    public void Candle(float x, float y, float s = 0.35f)
    {
        Sources.Add((x, y - 1, W * 0.28f, s, 1, 0));
        C.Stamp((int)x, (int)y, '▐', 0.8f, 0.2f);
        C.Stamp((int)x, (int)y - 1, '♦', 1f, 1f);
        C.Glow(x, y - 1, 3.5f * K, 0.35f, 1, 0);
    }

    /// <summary>A lamp hanging from the ceiling at x, on a chain.</summary>
    public void Lamp(float x, float drop = 0.35f, float s = 0.45f)
    {
        float y = BY0 + (FloorY - BY0) * drop;
        byte chain = M($"chain{C.Mats.Count}", new[] { "." }, Edge.Linear, 7);
        C.Line(chain, x, 0, x, y - 1, 0.4f, 0.25f, 0.3f);
        Sources.Add((x, y, W * 0.45f, s, 1, 0));
        C.StampText((int)x - 1, (int)y, "(◘)", 0.9f, 0.9f);
        C.Glow(x, y, 5 * K, 0.4f, 1, 0);
        Notes.Add("lamp");
    }

    /// <summary>A brazier standing on the floor at (f, d).</summary>
    public void Brazier(float f, float d, float fire = 0.8f)
    {
        float x = XAt(f, d), y = YAt(d), s = Scale(d);
        Sources.Add((x, y - 3 * s, W * 0.4f * fire, 0.5f * fire, 1, 0));
        Flames(x, y - 2.5f * s, 3.5f * s, 3.5f * s, fire);
        C.StampText((int)(x - 1.5f * s), (int)(y - 2 * s), "\\▄▄/", 0.3f, 0.3f);
        C.Stamp((int)x, (int)(y - 1), '|', 0.25f, 0.2f);
        C.StampText((int)(x - 1), (int)y, "/ \\", 0.25f, 0.2f);
        Notes.Add("brazier");
    }

    // ── Furniture ──

    /// <summary>
    /// A piece of furniture from a nine-slice template, standing on the floor at (f, d), w x h cells
    /// before the depth's scale. Lit by the room's light where it stands.
    /// </summary>
    public (float x0, float y0, int w, int h) Thing(string[][] rows, int midFrom, int midTo, float f, float d, float w, float h, float yT = 0.45f, float pT = 0f)
    {
        float s = Scale(d) / K * K; // scale in cells
        int iw = Math.Max(2, (int)MathF.Round(w * Scale(d))), ih = Math.Max(rows.Length > 1 ? 2 : 1, (int)MathF.Round(h * Scale(d)));
        float x0 = XAt(f, d) - iw / 2f, y0 = YAt(d) - ih;
        float lit = LightAt(x0 + iw / 2f, y0 + ih / 2f);
        byte m = M($"thing{C.Mats.Count}", Ramps.Wood, Edge.None, 8 + (int)(d * 6));
        var (ty, tp) = TintAt(x0 + iw / 2f, y0, yT, pT);
        C.Prop(m, x0, y0, iw, ih, rows, midFrom, midTo, (ch, i, j) => Props.Shade(ch) * MathF.Min(1, 0.35f + lit * 1.1f), ty, tp, 0.15f + lit * 0.35f);
        return (x0, y0, iw, ih);
    }

    /// <summary>A row of shelves on the back wall between fractions f0 and f1, from y fraction t0
    /// down, each holding a run of <paramref name="goods"/>.</summary>
    public void Shelves(float f0, float f1, float t0, int rows, string goods, float spacing = 3)
    {
        float x0 = BX0 + (BX1 - BX0) * f0, x1 = BX0 + (BX1 - BX0) * f1;
        byte plank = M($"shelf{C.Mats.Count}", Ramps.Wood, Edge.Box, 4);
        var r = C.Sub("shelves" + f0);
        for (int i = 0; i < rows; i++)
        {
            float y = BY0 + (FloorY - BY0) * t0 + i * spacing * K;
            if (y > FloorY - 1) break;
            C.Rect(plank, x0, y, x1, y + 0.6f, (x, yy) => LightAt(x, yy) * 0.5f + 0.06f, 0.4f, 0.05f);
            for (int cx = (int)x0 + 1; cx < x1 - 1; cx++)
                if (r.Chance(0.7f))
                {
                    var (ty, tp) = TintAt(cx, y, r.Chance(0.3f) ? 0.6f : 0.1f, r.Chance(0.25f) ? 0.6f : 0f);
                    C.Stamp(cx, (int)y - 1, goods[r.I(0, goods.Length)], MathF.Min(1, LightAt(cx, y) * 1.1f + 0.15f), ty, tp);
                }
        }
    }

    /// <summary>Things hanging from a rail or the beams: hams, herbs, tools, pots, garments.</summary>
    public void Hanging(float f0, float f1, float t, string goods, float every = 3)
    {
        float x0 = BX0 + (BX1 - BX0) * f0, x1 = BX0 + (BX1 - BX0) * f1, y = BY0 + (FloorY - BY0) * t;
        byte rail = M($"rail{C.Mats.Count}", Ramps.Wood, Edge.Box, 4);
        C.Rect(rail, x0, y - 0.4f, x1, y + 0.2f, (x, yy) => LightAt(x, yy) * 0.45f + 0.05f, 0.4f, 0.05f);
        var r = C.Sub("hanging" + f0);
        for (float x = x0 + 1; x < x1 - 1; x += every * K * r.R(0.7f, 1.3f))
        {
            int len = r.I(1, 3);
            for (int j = 1; j <= len; j++) C.Stamp((int)x, (int)y + j, j == len ? goods[r.I(0, goods.Length)] : '|', MathF.Min(1, LightAt(x, y) + 0.12f), j == len ? 0.5f : 0.2f, 0.05f);
        }
    }

    /// <summary>Small loose things on the floor (straw, shavings, bones, scraps).</summary>
    public void Litter(string glyphs, float density, float yT = 0.3f, float pT = 0f)
    {
        var r = C.Sub("litter" + glyphs);
        for (int y = (int)FloorY + 1; y < H; y++)
            for (int x = 0; x < W; x++)
                if (r.Chance(density)) C.Stamp(x, y, glyphs[r.I(0, glyphs.Length)], MathF.Min(1, LightAt(x, y) * 0.9f + 0.1f), yT, pT);
    }

    /// <summary>Dust or steam in the air, lit where the light is.</summary>
    public void Haze(float strength = 0.2f, float yT = 0.2f, float pT = 0.1f)
    {
        float o = R.R(0, 100);
        C.Paint((float x, float y, ref Px p) =>
        {
            float k = strength * N.Fbm(o + x * 0.07f, y * 0.15f, 3) * LightAt(x, y);
            p.L = MathF.Min(1, p.L + k * 0.6f); p.Y = MathF.Max(p.Y, yT * k * 3); p.P = MathF.Max(p.P, pT * k * 3);
        });
    }
}

/// <summary>An interior composed with the <see cref="Room"/> kit.</summary>
public abstract class RoomArt : AreaArtGenerator
{
    /// <summary>0 a shallow room, 1 a long hall.</summary>
    protected virtual float Depth => 0.5f;
    protected virtual float Height => 0.5f;

    protected sealed override string Draw(Canvas c, Tod tod)
    {
        var r = new Room(c, tod, Depth, Height);
        Compose(r);
        return r.Caption;
    }

    protected abstract void Compose(Room r);
}
