#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

// ── The works of the art minds: statuary, marble, relief, and Iconology's gallery (see Frames.Works.cs) ──

public static partial class Frames
{
    /// <summary>The motif's pixels made stone: grey, the pen's light pushed harder from the left.</summary>
    static void Stone(V v, float contrast, float lift)
    {
        for (int i = 0; i < v.C.Px.Length; i++)
        {
            ref var px = ref v.C.Px[i];
            if (px.M < v.MotifFrom) continue;
            px.L = Sat((px.L - 0.45f) * contrast + 0.45f + lift); px.Y = 0.04f; px.P = 0;
        }
    }

    // ── Statuary: a statue in its niche ──
    //
    // A niche with a shell for its head, between two fluted pilasters under a cornice; in it a
    // figure on a pedestal, lit hard from one side so the other falls into shadow and throws it on the
    // back of the niche. Out of doors for a long time: lichen on the shoulders and the head, the neck
    // broken and set back with a seam.
    public static string Statuary(V v, Converter.Grit grit, SymDef motif, (float x, float y) neck)
    {
        int w = v.W, h = v.H;
        var r = v.C.Sub("statuary");
        Stage(v);
        float nx0 = -0.40f, nx1 = 0.40f, nTop = -0.30f, nBot = 0.62f;
        bool Niche(float sx, float sy) => sx > nx0 && sx < nx1 && sy < nBot && (sy > nTop || V.Len(sx, sy - nTop) < (nx1 - nx0) / 2);

        byte wall = v.Mat("s-wall", Ramps.Rock, Edge.None, 1, bg: 0.6f);
        byte joint = v.Mat("s-joint", new[] { " " }, Edge.Box, 2, bg: 0.2f);
        byte pil = v.Mat("s-pilaster", MRamps.Rays, Edge.Contour, 3, bg: 0.8f);
        byte niche = v.Mat("s-niche", MRamps.Smoke, Edge.Contour, 3, bg: 0.7f);
        byte shell = v.Mat("s-shell", MRamps.Rays, Edge.Contour, 4, bg: 0.8f);
        byte ped = v.Mat("s-pedestal", MRamps.Solid, Edge.Contour, 4, bg: 0.8f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            p.Y = 0.08f; p.P = 0;
            // The cornice over all.
            if (sy > -0.98f && sy < -0.80f && MathF.Abs(sx) < 0.92f)
            { p.M = ped; p.L = sy < -0.92f ? 0.72f : sy < -0.86f ? 0.38f : 0.58f; return; }
            // The pilasters: a capital, a fluted shaft, a base.
            float ax = MathF.Abs(sx);
            if (ax > 0.54f && ax < 0.76f && sy > -0.80f && sy < 0.80f)
            {
                if (sy < -0.70f || sy > 0.70f) { p.M = ped; p.L = sy < -0.74f || sy > 0.76f ? 0.62f : 0.42f; return; }
                float fl = MathF.Cos((ax - 0.54f) / 0.22f * MathF.PI * 4);
                p.M = pil; p.L = 0.42f + 0.2f * fl * (sx < 0 ? 1 : 0.5f) + (sx < 0 ? 0.08f : -0.08f); return;
            }
            if (Niche(sx, sy))
            {
                // The niche is in its own shade, darker at the back; the shell's flutes in its head.
                if (sy < nTop)
                {
                    float a = MathF.Atan2(sy - nTop, sx);
                    p.M = shell; p.L = 0.3f + 0.18f * MathF.Cos(a * 13) - 0.1f * Sat(-(sy - nTop) / 0.4f); return;
                }
                p.M = niche; p.L = 0.16f + 0.1f * Sat((sx - nx0) / (nx1 - nx0)); return;
            }
            int row = (int)(y / 5f);
            bool j = y - row * 5f < 0.45f || (x + (row % 2) * 6) % 12 < 0.45f;
            p.M = j ? joint : wall; p.L = j ? 0.08f : 0.22f + 0.12f * v.N.Fbm(x * 0.15f, y * 0.15f, 3);
        });
        // The pedestal the figure stands on.
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            if (MathF.Abs(sx) < 0.24f && sy > 0.50f && sy < 0.66f) { p.M = ped; p.L = sy < 0.54f ? 0.7f : 0.38f + (sx < 0 ? 0.1f : -0.05f); p.Y = 0.08f; p.P = 0; }
        });

        v.BeginMotif();
        float my = 0.06f, ms = 0.56f;
        PutSym(v, motif, 0, my, ms);
        Stone(v, 1.7f, 0.06f);
        // The cast shadow on the back of the niche, to the right of the figure.
        var motifAt = new bool[v.C.Px.Length];
        for (int i = 0; i < motifAt.Length; i++) motifAt[i] = v.C.Px[i].M >= v.MotifFrom;
        int sh = 3 * Canvas.S, sv = 1 * Canvas.S;
        for (int py = 0; py < v.C.PH; py++)
            for (int px = sh; px < v.C.PW; px++)
            {
                int i = py * v.C.PW + px, j = Math.Max(0, py - sv) * v.C.PW + px - sh;
                if (!motifAt[i] && motifAt[j] && v.C.Px[i].M == niche) v.C.Px[i].L *= 0.35f;
            }
        var cells = Cells(v);
        // Lichen where rain does not wash: the tops of the shoulders and the head.
        for (int cy = 1; cy < h; cy++)
            for (int cx = 0; cx < w; cx++)
                if (cells[cy * w + cx].motif >= 10 && cells[(cy - 1) * w + cx].motif < 6 && v.C.N.Fbm(cx * 0.5f, cy * 0.5f, 2) > 0.42f)
                    v.C.Stamp(cx, cy, r.F() < 0.5f ? '∙' : '•', 0.62f, 0.55f, 0);
        // The neck broken and set back: a seam round it.
        var (kx, ky) = SymAt(motif, 0, my, ms, neck.x, neck.y);
        int ncy = (int)SY(v, ky), ncx = (int)SX(v, kx);
        for (int cx = ncx - 3; cx <= ncx + 3; cx++)
            if (cells[ncy * w + cx].motif >= 4) v.C.Stamp(cx, ncy, cx % 2 == 0 ? '~' : '-', 0.12f);
        return "niche";
    }

    // ── Altar: a stone raised in the open ──
    //
    // Night outside: an altar on its steps, its front carved with a kneeling figure in an arch, two candles
    // burning at the ends of the slab with their wax run down it, and over it the sign of its faith
    // (AreaArt.Sign), gilt, with light standing out from it.
    public static string Altar(V v, Converter.Grit grit, SymDef figure, Sign sign)
    {
        Stage(v);
        const float slab = 0.16f, foot = 0.74f, half = 0.66f, signY = -0.44f, signK = 0.40f;
        byte sky = v.Mat("a-sky", MRamps.Rays, Edge.None, 1, bg: 0.6f);
        byte block = v.Mat("a-block", Ramps.Rock, Edge.Contour, 4, bg: 0.7f);
        byte top = v.Mat("a-slab", MRamps.Solid, Edge.Contour, 5, bg: 0.9f);
        byte niche = v.Mat("a-niche", MRamps.Smoke, Edge.Contour, 5, bg: 0.6f);
        byte wax = v.Mat("a-wax", MRamps.Solid, Edge.Contour, 6, bg: 0.9f);
        byte flame = v.Mat("a-flame", MRamps.Dots, Edge.None, 7, bg: 1.2f);
        byte gilt = v.Mat("a-sign", MRamps.Solid, Edge.Contour, 9, bg: 1.2f);
        bool Arch(float sx, float sy) => MathF.Abs(sx) < 0.30f && sy < 0.70f && (sy > 0.44f || V.Len(sx, sy - 0.44f) < 0.30f) && sy > slab + 0.09f;
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y), ax = MathF.Abs(sx);
            // The steps, wider as they go down, each tread lit.
            for (int i = 0; i < 2; i++)
            {
                float y0 = foot + i * 0.12f;
                if (sy >= y0 && sy < y0 + 0.12f && ax < half + 0.14f + i * 0.18f)
                { p.M = top; p.L = sy < y0 + 0.035f ? 0.62f : 0.26f; p.Y = 0.1f; p.P = 0; return; }
            }
            if (sy >= slab && sy < slab + 0.09f && ax < half + 0.1f) { p.M = top; p.L = sy < slab + 0.035f ? 0.92f : 0.5f; p.Y = 0.25f; p.P = 0; return; }
            if (sy >= slab && sy < foot && ax < half)
            {
                if (Arch(sx, sy)) { p.M = niche; p.L = 0.14f; p.Y = 0.05f; p.P = 0.15f; return; }
                p.M = block; p.L = 0.40f + 0.16f * v.N.Fbm(x * 0.2f, y * 0.2f, 3) - 0.12f * ax; p.Y = 0.1f; p.P = 0; return;
            }
            // The night, and the light standing out from the sign.
            float dx = sx, dy = sy - signY, d = V.Len(dx, dy), a = MathF.Atan2(dy, dx);
            float ray = MathF.Pow(0.5f + 0.5f * MathF.Cos(a * 17), 2) * Sat(1.25f - d);
            p.M = sky; p.L = sy > foot ? 0.08f : 0.08f + 0.36f * ray; p.Y = 0.5f * ray; p.P = 0.6f * (1 - ray);
        });
        // The candles at the slab's ends, one burnt lower, the wax run down the stone.
        foreach (var (cx, len) in new[] { (-0.58f, 0.30f), (0.58f, 0.21f) })
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float sx = UX(v, x) - cx, sy = UY(v, y);
                if (MathF.Abs(sx) < 0.055f && sy > slab - len && sy < slab + 0.16f * (0.5f + 0.5f * v.N.Fbm(x * 0.9f, 3, 2)))
                { p.M = wax; p.L = 0.85f - 0.25f * Sat(sx * 9 + 0.5f); p.Y = 0.3f; p.P = 0; return; }
                float fy = (slab - len - sy) / 0.2f;
                if (fy > 0 && fy < 1 && MathF.Abs(sx) < 0.055f * MathF.Sin(MathF.Sqrt(fy) * MathF.PI) + 0.012f)
                { p.M = flame; p.L = 1 - 0.3f * fy; p.Y = 1; p.P = 0; }
            });
        v.BeginMotif();
        PutSym(v, figure, 0, 0.47f, 0.24f);
        Stone(v, 1.6f, 0.08f);
        sign.Paint(v.C, gilt, SX(v, 0), SY(v, signY), signK * v.H / 2f, t => 0.95f - 0.25f * t, 0.9f, 0);
        return $"an altar under {sign.Name}";
    }

    // ── Marble: a figure left in its block ──
    //
    // Unfinished: a figure coming out of the block it was cut from. The head and the shoulders are
    // polished and white; below them the body is only roughed out, then the block itself, worked over
    // with the claw chisel in patches of parallel strokes, its veins running through all of it.
    public static string Marble(V v, Converter.Grit grit, SymDef motif)
    {
        int w = v.W, h = v.H;
        var r = v.C.Sub("marble");
        Stage(v);
        float[] bx = { -0.66f, 0.58f, 0.74f, -0.72f }, by = { -0.86f, -0.94f, 0.86f, 0.92f };
        bool Block(float sx, float sy)
        {
            // A rough quadrilateral, its edges chipped.
            float chip = 0.04f * (v.N.Fbm(sx * 6, sy * 6, 2) - 0.5f);
            return V.InPoly(sx + chip, sy - chip, new[] { (bx[0], by[0]), (bx[1], by[1]), (bx[2], by[2]), (bx[3], by[3]) });
        }
        float Vein(float x, float y) => MathF.Abs(v.N.Fbm(x * 0.05f + 3, y * 0.09f, 4) * 2 - 1 + 0.25f * MathF.Sin(x * 0.12f + y * 0.05f));

        byte floor = v.Mat("m-floor", MRamps.Dots, Edge.None, 1, bg: 0.4f);
        byte rough = v.Mat("m-rough", MRamps.Solid, Edge.Contour, 3, bg: 0.8f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            if (!Block(sx, sy)) { p.M = floor; p.L = sy > 0.82f ? 0.12f : 0.05f; p.Y = 0; p.P = 0.15f; return; }
            // The claw chisel: patches each worked one way, in rows of parallel grooves.
            var (_, _, id) = v.N.Voronoi(x * 0.09f, y * 0.12f);
            float ang = (id % 7) * 0.45f;
            float gro = MathF.Sin((x * MathF.Cos(ang) + y * 2 * MathF.Sin(ang)) * 1.8f);
            p.M = rough; p.L = 0.26f + 0.05f * gro + 0.06f * (v.N.Fbm(x * 0.3f, y * 0.3f, 2) - 0.5f);
            p.L += sx < 0 ? 0.04f : -0.05f;
            if (Vein(x, y) < 0.035f) { p.L *= 0.55f; p.P = 0.3f; } else p.P = 0;
            p.Y = 0.05f;
        });
        // The figure, then where it goes back into the stone: below a ragged line it is only blocked out.
        v.BeginMotif();
        float my = 0.08f, ms = 0.84f;
        PutSym(v, motif, 0, my, ms);
        Stone(v, 1.2f, 0.38f);
        for (int py = 0; py < v.C.PH; py++)
            for (int px = 0; px < v.C.PW; px++)
            {
                int i = py * v.C.PW + px;
                ref var p = ref v.C.Px[i];
                if (p.M < v.MotifFrom) continue;
                float x = (px + 0.5f) / Canvas.S, y = (py + 0.5f) / Canvas.S;
                float sy = UY(v, y), cut = 0.08f + 0.22f * v.N.Fbm(x * 0.12f, 9, 3);
                if (sy > cut + 0.25f) { p.M = rough; p.L = 0.3f + 0.05f * MathF.Sin(x * 1.8f + y * 0.9f); p.Y = 0.05f; }
                else if (sy > cut) { p.M = rough; p.L = p.L * 0.5f + 0.15f + 0.06f * MathF.Sin(y * 3.6f); }
                if (Vein(x, y) < 0.03f) { p.L *= 0.7f; p.P = 0.3f; }
            }
        var cells = Cells(v);
        // Drill holes beside the figure, where the waste was taken off.
        for (int i = 0; i < 9; i++)
        {
            int cx = (int)SX(v, r.R(-0.45f, 0.45f)), cy = (int)SY(v, r.R(0.2f, 0.7f));
            if (cells[cy * w + cx].motif < 2) v.C.Stamp(cx, cy, '•', 0.1f);
        }
        // Chips on the floor.
        for (int i = 0; i < 22; i++)
        {
            int cx = (int)r.R(4, w - 4), cy = (int)r.R(SY(v, 0.9f), h - 1);
            v.C.Stamp(cx, cy, r.F() < 0.5f ? '▪' : '·', 0.5f);
        }
        return "unfinished";
    }

    // ── Relief: a frieze ──
    //
    // A band of stone across the wall, under a cornice of egg-and-dart and dentils, over a plain
    // fascia. Along it a procession in low relief, lit by a raking light from the left so every figure
    // throws its shadow on the ground behind it. One face has been hacked off; in the hollows a trace
    // of old paint is left; a joint between two slabs runs down through a figure.
    public static string Relief(V v, Converter.Grit grit, SymDef figure, SymDef rider)
    {
        int w = v.W, h = v.H;
        var r = v.C.Sub("relief");
        Stage(v);
        float fy0 = -0.36f, fy1 = 0.42f;
        byte wall = v.Mat("r-wall", Ramps.Rock, Edge.None, 1, bg: 0.5f);
        byte joint = v.Mat("r-joint", new[] { " " }, Edge.Box, 2, bg: 0.2f);
        byte band = v.Mat("r-band", MRamps.Dots, Edge.None, 2, bg: 0.8f);
        byte mould = v.Mat("r-moulding", MRamps.Solid, Edge.Contour, 3, bg: 0.8f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            p.Y = 0.05f; p.P = 0;
            if (sy > fy0 && sy < fy1) { p.M = band; p.L = 0.32f + 0.05f * v.N.Fbm(x * 0.3f, y * 0.3f, 2); return; }
            // Egg-and-dart, then dentils, over the band.
            if (sy > fy0 - 0.30f && sy <= fy0)
            {
                p.M = mould;
                if (sy < fy0 - 0.22f) { p.L = sy < fy0 - 0.27f ? 0.72f : 0.4f; return; }               // the cornice's lip
                if (sy < fy0 - 0.12f)
                {
                    float ph = ((x % 6) + 6) % 6;                                                           // eggs, darts between
                    float ex = (ph - 3) / 2.2f, ey = (sy - (fy0 - 0.17f)) / 0.05f;
                    p.L = ex * ex + ey * ey < 1 ? 0.62f - 0.25f * ex : (MathF.Abs(ph - 0.2f) < 0.5f ? 0.5f : 0.14f);
                    return;
                }
                if (sy < fy0 - 0.03f) { float ph = ((x % 4) + 4) % 4; p.L = ph < 2.4f ? (ph < 0.6f ? 0.7f : 0.5f) : 0.12f; return; }   // dentils
                p.L = 0.2f; return;
            }
            if (sy >= fy1 && sy < fy1 + 0.16f) { p.M = mould; p.L = sy < fy1 + 0.04f ? 0.72f : sy < fy1 + 0.10f ? 0.45f : 0.15f; return; }
            int row = (int)(y / 4.5f);
            bool j = y - row * 4.5f < 0.45f || (x + (row % 2) * 5) % 10 < 0.45f;
            p.M = j ? joint : wall; p.L = j ? 0.06f : 0.16f + 0.1f * v.N.Fbm(x * 0.15f, y * 0.15f, 3);
        });

        // The procession: three on foot, one riding, all going the same way.
        v.BeginMotif();
        float py = 0.05f, ps = 0.36f;
        float[] xs = { -1.02f, -0.48f, 0.12f, 0.72f };
        for (int i = 0; i < xs.Length; i++)
        {
            var def = i == 2 ? rider : figure;
            PutSym(v, def, xs[i], i == 2 ? 0.03f : py, i == 2 ? 0.4f : ps);
        }
        Stone(v, 1.8f, 0.12f);
        // The raking light: each figure's shadow cast on the band behind it, to the right.
        var motifAt = new bool[v.C.Px.Length];
        for (int i = 0; i < motifAt.Length; i++) motifAt[i] = v.C.Px[i].M >= v.MotifFrom;
        int sh = (int)(1.6f * Canvas.S);
        for (int pyy = 0; pyy < v.C.PH; pyy++)
            for (int px = sh; px < v.C.PW; px++)
            {
                int i = pyy * v.C.PW + px;
                if (!motifAt[i] && motifAt[i - sh] && v.C.Px[i].M == band) v.C.Px[i].L *= 0.3f;
            }
        // The second figure's face, hacked away.
        var (fx, fy) = SymAt(figure, xs[1], py, ps, 0.02f, -0.73f);
        float gx = SX(v, fx), gy = SY(v, fy), gr = 2.6f;
        v.C.Paint((float x, float y, ref Px p) =>
        {
            if (V.Len(x - gx, y - gy) + 0.8f * v.N.Fbm(x, y, 2) > gr || p.M < v.MotifFrom) return;
            p.L = 0.16f + 0.2f * v.N.Fbm(x * 2, y * 2, 2);
        }, gx - gr - 2, gy - gr - 2, gx + gr + 2, gy + gr + 2);
        var cells = Cells(v);
        // Old paint in the hollows round the figures.
        var dist = CellDistance(v);
        for (int cy = 0; cy < h; cy++)
            for (int cx = 0; cx < w; cx++)
            {
                float sy = UY(v, cy + 0.5f);
                if (sy < fy0 || sy > fy1 || cells[cy * w + cx].motif > 0) continue;
                float d = dist[cy * w + cx];
                if (d < 1.5f && r.F() < 0.3f) v.C.Stamp(cx, cy, '·', 0.45f, r.F() < 0.5f ? 0.7f : 0, r.F() < 0.5f ? 0 : 0.7f);
            }
        // The joint between two slabs, down through the band.
        int jx = (int)SX(v, 0.44f);
        for (int cy = (int)SY(v, fy0 - 0.3f); cy <= (int)SY(v, fy1 + 0.16f); cy++) v.C.Stamp(jx + ((cy / 5) & 1), cy, '│', 0.08f);
        return "frieze";
    }

    // ── Iconology: a gallery wall ──
    //
    // Pictures hung close on a dark wall, frame against frame, as a collector hangs them: one large in
    // the middle, lit, and round it smaller ones of every shape — a landscape, a head on a coin-like
    // oval, a ship in a roundel, a still life, a skull. The mind that reads images in general.
    public static string Gallery(V v, Converter.Grit grit, SymDef main, SymDef[] small)
    {
        int w = v.W, h = v.H;
        Stage(v);
        byte wall = v.Mat("y-wall", MRamps.Dots, Edge.None, 1, bg: 0.7f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            float dam = MathF.Abs(MathF.Sin(sx * 11) * MathF.Sin(sy * 11 + MathF.Sin(sx * 11) * 0.8f));
            p.M = wall; p.L = 0.07f + 0.07f * dam; p.Y = 0; p.P = 0.4f;
        });
        byte gilt = v.Mat("y-gilt", MRamps.Solid, Edge.Contour, 6, bg: 0.95f);
        byte canvas = v.Mat("y-canvas", MRamps.Smoke, Edge.None, 4, bg: 0.8f);

        // shape: 0 rectangle, 1 oval, 2 round
        void Hang(float x0, float y0, float x1, float y1, int shape, float light, Action inside)
        {
            float cx = (x0 + x1) / 2, cy = (y0 + y1) / 2, hw = (x1 - x0) / 2, hh = (y1 - y0) / 2, fw = 0.06f;
            float Dist(float sx, float sy) => shape switch
            {
                0 => MathF.Max(MathF.Abs(sx - cx) - hw, MathF.Abs(sy - cy) - hh),
                _ => (V.Len((sx - cx) / hw, (sy - cy) / hh) - 1) * MathF.Min(hw, hh),
            };
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float sx = UX(v, x), sy = UY(v, y);
                float d = Dist(sx, sy);
                if (d > 0) return;
                if (d > -fw)
                {
                    float t = -d / fw;
                    float lit = (sx < cx ? 0.5f : -0.3f) + (sy < cy ? 0.5f : -0.3f);
                    p.M = gilt; p.L = Sat(0.45f + 0.35f * MathF.Cos(t * MathF.PI * 2) * lit + 0.15f); p.Y = 0.85f; p.P = 0; return;
                }
                p.M = canvas; p.L = 0.12f + light * (0.25f + 0.2f * Sat(1 - (sy - (cy - hh)) / (2 * hh))); p.Y = 0.45f; p.P = 0;
            }, SX(v, x0) - 1, SY(v, y0) - 1, SX(v, x1) + 1, SY(v, y1) + 1);
            inside();
        }

        Hang(-0.40f, -0.56f, 0.40f, 0.32f, 0, 1.4f, () => { v.BeginMotif(); PutSym(v, main, 0, -0.10f, 0.36f); v.Halo(1f, 0.6f); });
        Hang(-1.22f, -0.90f, -0.56f, -0.36f, 0, 0.9f, () =>
        {
            // A landscape: hills in bands.
            v.C.Paint((float x, float y, ref Px p) =>
            {
                if (p.M != canvas) return;
                float sx = UX(v, x), sy = UY(v, y);
                float hill = -0.6f + 0.06f * MathF.Sin(sx * 9);
                if (sy > hill) { p.L = 0.18f + 0.06f * MathF.Sin(sy * 60); p.Y = 0; p.P = 0.4f; }
            }, SX(v, -1.22f), SY(v, -0.9f), SX(v, -0.56f), SY(v, -0.36f));
        });
        Hang(-1.18f, -0.24f, -0.60f, 0.46f, 1, 0.8f, () => { v.BeginMotif(); PutSym(v, small[0], -0.89f, 0.11f, 0.22f); });
        Hang(0.60f, -0.92f, 1.16f, -0.36f, 2, 0.9f, () => { v.BeginMotif(); PutSym(v, small[1], 0.88f, -0.64f, 0.18f); });
        Hang(0.58f, -0.22f, 1.24f, 0.44f, 0, 0.8f, () => { v.BeginMotif(); PutSym(v, small[2], 0.91f, 0.11f, 0.22f); });
        Hang(-0.30f, 0.46f, 0.30f, 0.90f, 0, 0.7f, () => { v.BeginMotif(); PutSym(v, small[3], 0, 0.68f, 0.15f); });
        // A lamp over the large one.
        v.C.Glow(SX(v, 0), SY(v, -0.75f), 22, 0.35f, 0.7f, 0);
        return "a hang of pictures";
    }
}
