#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

// ── The art minds: each a work in its own medium ──

public static partial class Frames
{
    static float Sat(float x) => Math.Clamp(x, 0, 1);

    // ── Print: a woodcut pulled on paper ──
    //
    // The one picture of the game that is dark on light: a sheet of paper, the plate's sunken edge, the
    // scene cut as a woodcut — the sky in level lines, the ground in diagonal hatching, the figure white
    // with a black outline — a caption under it for the market, and a wash of colour laid on by hand
    // afterward, off its mark. A worn block drops a line here and there.
    public static string Print(V v, Converter.Grit grit, SymDef motif, string caption, string imprint)
    {
        int w = v.W, h = v.H;
        grit.BgLevel = 0.62f; grit.Darkness = 0.12f; grit.Vignette = 0.25f; grit.Dropout = 0.004f; grit.Scan = 1f;
        var r = v.C.Sub("print");
        int px0 = 9, px1 = w - 10, py0 = 4, py1 = h - 13;
        float horizon = py0 + (py1 - py0) * 0.66f;

        // The scene as a picture would be painted, to be cut.
        byte sky = v.Mat("p-sky", MRamps.Solid, Edge.None, 1);
        byte ground = v.Mat("p-ground", MRamps.Solid, Edge.None, 1);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            if (y < horizon) { p.M = sky; p.L = 0.25f + 0.7f * Sat((y - py0) / (horizon - py0)); }
            else { p.M = ground; p.L = 0.62f - 0.5f * Sat((y - horizon) / (py1 - horizon)) + 0.12f * (v.N.Fbm(x * 0.3f, y * 0.6f, 2) - 0.5f); }
        });
        // A glory of light behind the figure, the sky lit in a circle round it.
        Stage(v);
        float gx = SX(v, 0), gy = SY(v, -0.25f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float d = V.Len(x - gx, (y - gy) * 1.2f);
            if (y < horizon) p.L = MathF.Max(p.L, 1 - Sat((d - 10) / 8f));
        });
        v.BeginMotif();
        PutSym(v, motif, 0, -0.06f, 0.82f);
        var cells = Cells(v);

        // The sheet: everything goes back to paper, the plate a little darker; the hand colour off its mark.
        byte paper = v.Mat("paper", new[] { " " }, Edge.None, 0, bg: 1f);
        float wx = SX(v, 0.10f), wy = SY(v, -0.02f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            bool plate = x >= px0 && x <= px1 && y >= py0 && y <= py1;
            float fox = v.N.Fbm(x * 0.12f + 40, y * 0.12f, 3);
            p.M = paper; p.L = (plate ? 0.80f : 0.88f) - 0.10f * fox; p.Y = 0.12f + 0.25f * Sat((fox - 0.62f) * 4); p.P = 0;
            // The wash: a hand's dab of colour, a little wide of the figure.
            float d = V.Len((x - wx) / 8f, (y - wy) / 10f) + 0.15f * v.N.Fbm(x * 0.2f, y * 0.2f, 2);
            if (plate && d < 1) { p.Y = 0.55f; p.L *= 0.92f; }
        });

        // Cut the block: each cell of the plate takes a stroke for how dark it was.
        const float ink = 0.06f;
        string[] level = { " ", " ", " ", "-", "-", "=", "≡", "█" };
        string[] hatch = { " ", ".", "/", "/", "X", "X", "▓", "█" };
        string[] shade = { " ", " ", " ", "/", "/", "X", "▓", "█" };
        for (int cy = py0; cy <= py1; cy++)
            for (int cx = px0; cx <= px1; cx++)
            {
                var cl = cells[cy * w + cx];
                if (r.F() < 0.05f) continue;                                  // a worn line
                string[] ramp;
                if (cl.motif > 0 && cl.motif < 12) { v.C.Stamp(cx, cy, cl.motif > 5 ? '▓' : EdgeGlyph(v, cx, cy), ink); continue; }   // the outline
                if (cl.motif >= 12) ramp = shade;
                else ramp = cy < horizon ? level : hatch;
                // The figure is cut dark, its lit parts in a close hatching; the ground behind it lighter.
                float dark = cl.motif >= 12 ? Sat(1.05f - cl.L * 0.55f) : Sat((1 - cl.L) * 0.85f);
                int k = Math.Clamp((int)MathF.Round(dark * (ramp.Length - 1) + (r.F() - 0.5f) * 0.6f), 0, ramp.Length - 1);
                // The sky's lines run in rows: every other row is left white.
                if (ramp == level && (cy & 1) == 1 && k < 6) continue;
                char ch = ramp[k][0];
                if (ch != ' ') v.C.Stamp(cx, cy, ch, ink);
            }
        // A crack across the block, printing white.
        float ca = r.R(-0.3f, 0.3f), cyy = r.R(py0 + 6, py1 - 6);
        for (int cx = px0; cx <= px1; cx++)
        {
            int cy = (int)(cyy + (cx - px0) * ca * 0.3f + 1.5f * MathF.Sin(cx * 0.4f));
            if (cy > py0 && cy < py1 && cells[cy * w + cx].motif < 8) v.C.Stamp(cx, cy, ' ', ink);
        }
        // The plate's edge, pressed into the paper.
        const float edge = 0.32f;
        for (int cx = px0 - 1; cx <= px1 + 1; cx++) { v.C.Stamp(cx, py0 - 1, '─', edge); v.C.Stamp(cx, py1 + 1, '─', edge); }
        for (int cy = py0 - 1; cy <= py1 + 1; cy++) { v.C.Stamp(px0 - 1, cy, '│', edge); v.C.Stamp(px1 + 1, cy, '│', edge); }
        v.C.Stamp(px0 - 1, py0 - 1, '┌', edge); v.C.Stamp(px1 + 1, py0 - 1, '┐', edge);
        v.C.Stamp(px0 - 1, py1 + 1, '└', edge); v.C.Stamp(px1 + 1, py1 + 1, '┘', edge);
        // The caption, and the printer's line under it.
        Title(v, py1 + 4, caption, ink, Hue.Grey, 0);
        Title(v, py1 + 6, imprint, 0.22f, Hue.Grey, 0);
        return "woodcut";
    }

    // ── Mosaic: an apse set in tesserae ──
    //
    // Every cell a tessera, square, the grout dark between them. The ground is gold glass, each tile set
    // at a slightly different tilt and so catching the lamp differently; the figure is outlined with a row
    // of dark tiles and a row of ground tiles laid round it, as a mosaicist follows a contour; a border of
    // running waves; and a patch where tiles were lost and set again later in plain stone.
    public static string Mosaic(V v, Converter.Grit grit, SymDef motif, (float x, float y) head)
    {
        int w = v.W, h = v.H;
        grit.BgLevel = 0.18f; grit.Sharpen = 0; grit.Dropout = 0.002f;
        var r = v.C.Sub("mosaic");
        Stage(v);
        bool Apse(float sx, float sy) => MathF.Abs(sx) < 1.06f && sy < 0.94f && (sy > -0.1f || V.Len(sx, sy + 0.1f) < 1.06f);
        bool Inner(float sx, float sy) => MathF.Abs(sx) < 0.94f && sy < 0.82f && (sy > -0.1f || V.Len(sx, sy + 0.1f) < 0.94f);

        // The picture laid out before it is set: the gold, a strip of ground, the figure.
        byte gold = v.Mat("m-gold", MRamps.Solid, Edge.None, 1);
        v.C.Paint((float x, float y, ref Px p) => { p.M = gold; p.L = 0.7f; p.Y = 0.85f; p.P = 0; });
        v.BeginMotif();
        PutSym(v, motif, 0, -0.04f, 0.62f);
        var dist = CellDistance(v);
        var cells = Cells(v);
        var (hx, hy) = SymAt(motif, 0, -0.04f, 0.62f, head.x, head.y);
        float hr = 0.26f * 0.62f * Sigils.Fit(motif) / 0.7f;

        // The grout, and the dark wall round the apse.
        byte grout = v.Mat("grout", new[] { " " }, Edge.None, 0, bg: 1f);
        Fill(v, grout, (x, y) => Apse(UX(v, x), UY(v, y)) ? 0.32f : 0.05f + 0.05f * v.N.Fbm(x * 0.3f, y * 0.3f, 2));

        float patchX = r.R(-0.7f, -0.3f), patchY = r.R(0.1f, 0.5f);
        for (int cy = 0; cy < h; cy++)
            for (int cx = 0; cx < w; cx++)
            {
                float sx = UX(v, cx + 0.5f), sy = UY(v, cy + 0.5f);
                if (!Apse(sx, sy)) continue;
                var cl = cells[cy * w + cx];
                float d = dist[cy * w + cx];
                float jit = (r.F() - 0.5f) * 0.16f;
                if (!Inner(sx, sy))
                {
                    // The border: an outer row of dark stone, then tiles of purple and gold in turn.
                    bool outer = !(MathF.Abs(sx) < 1.0f && sy < 0.88f && (sy > -0.1f || V.Len(sx, sy + 0.1f) < 1.0f));
                    if (outer) { v.C.Stamp(cx, cy, '■', 0.22f + jit, 0, 0); continue; }
                    bool tg = ((cx + cy) / 2 & 1) == 0;
                    v.C.Stamp(cx, cy, '■', (tg ? 0.8f : 0.5f) + jit, tg ? 0.9f : 0, tg ? 0 : 0.8f);
                    continue;
                }
                if (sy > 0.6f)
                {
                    // A strip of ground under the figure, in rows of purple.
                    v.C.Stamp(cx, cy, '■', 0.3f + 0.1f * ((cy & 1) == 0 ? 1 : 0) + jit, 0, 0.6f);
                    continue;
                }
                float hd = V.Len(cx + 0.5f - SX(v, hx), cy + 0.5f - SY(v, hy)) / (v.H / 2f);
                if (cl.motif >= 8)
                {
                    // The robe in purple tiles with a light row down each fold, the face and hands in pale stone.
                    bool flesh = cl.L > 0.6f && cl.Y < 0.5f;
                    v.C.Stamp(cx, cy, '■', Sat(0.3f + cl.L * 0.9f + jit), flesh ? 0.2f : 0, flesh ? 0 : 0.7f);
                    continue;
                }
                if (hd < hr) { v.C.Stamp(cx, cy, hd > hr - 0.05f ? '■' : '■', hd > hr - 0.05f ? 0.3f : 0.98f, hd > hr - 0.05f ? 0 : 0.95f, hd > hr - 0.05f ? 0.8f : 0); continue; }
                if (d < 1.2f) { v.C.Stamp(cx, cy, '■', 0.14f, 0, 0); continue; }                  // the dark outline row
                if (d < 2.3f) { v.C.Stamp(cx, cy, '■', 0.62f + jit, 0.55f, 0); continue; }        // the row laid round it
                // A patch set again in plain stone.
                if (V.Len(sx - patchX, (sy - patchY) * 1.3f) + 0.08f * v.N.Fbm(cx * 0.4f, cy * 0.4f, 2) < 0.22f)
                { v.C.Stamp(cx, cy, '▪', 0.42f + jit, 0, 0); continue; }
                // The gold: each tile at its own tilt; a few blaze in the lamp.
                float tilt = r.F();
                float l = tilt < 0.06f ? 1f : 0.45f + 0.45f * tilt;
                v.C.Stamp(cx, cy, tilt > 0.9f ? '▪' : '■', l, 0.9f, 0);
            }
        return "apse";
    }

    // ── Fresco: a lunette of painted plaster ──
    //
    // A round-headed field of lime plaster in a wall of dressed stone. Painted on it: an ochre border, a
    // sky of blue (our purple) laid on dry plaster and so flaking away to the bare lime, a ground, and a
    // saint with a gilt halo. The seams where one day's patch met the next run across it, one round the
    // head (a head was a day's work); two losses show the rough render under the paint, and cracks.
    public static string Fresco(V v, Converter.Grit grit, SymDef motif, (float x, float y) head)
    {
        int w = v.W, h = v.H;
        grit.GlitchBands = 1; grit.Tear = 0.08f;
        var r = v.C.Sub("fresco");
        Stage(v);
        bool Field(float sx, float sy) => MathF.Abs(sx) < 0.98f && sy < 0.9f && (sy > -0.05f || V.Len(sx, sy + 0.05f) < 0.98f);

        // The wall of dressed stone round it: courses of blocks, the joints dark.
        byte stone = v.Mat("f-stone", Ramps.Rock, Edge.None, 2, bg: 0.6f);
        byte joint = v.Mat("f-joint", new[] { " " }, Edge.Box, 3, bg: 0.2f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            int row = (int)(y / 4.5f);
            float bx = x + (row % 2) * 5.5f;
            bool j = y - row * 4.5f < 0.5f || bx % 11f < 0.5f;
            p.M = j ? joint : stone; p.L = j ? 0.1f : 0.26f + 0.14f * v.N.Fbm(x * 0.2f, y * 0.2f, 3); p.Y = 0.05f; p.P = 0;
        });

        // The plaster, and what is painted on it.
        byte plaster = v.Mat("f-plaster", Ramps.Plaster, Edge.Contour, 5, bg: 0.9f);
        byte ochre = v.Mat("f-ochre", MRamps.Solid, Edge.Contour, 6, bg: 0.9f);
        byte azure = v.Mat("f-azure", MRamps.Smoke, Edge.Contour, 6, bg: 0.9f);
        byte earth = v.Mat("f-earth", Ramps.Plaster, Edge.Contour, 6, bg: 0.9f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            if (!Field(sx, sy)) return;
            float n = v.N.Fbm(x * 0.15f, y * 0.15f, 3);
            p.M = plaster; p.L = 0.55f + 0.2f * n; p.Y = 0.22f; p.P = 0;
            bool border = !(MathF.Abs(sx) < 0.88f && sy < 0.8f && (sy > -0.05f || V.Len(sx, sy + 0.05f) < 0.88f));
            if (border) { p.M = ochre; p.L = 0.5f + 0.15f * n; p.Y = 0.7f; return; }
            if (sy < 0.42f)
            {
                // The blue, laid on dry plaster: where it held, and where it fell to the lime.
                float flake = v.N.Fbm(x * 0.22f + 9, y * 0.22f, 4);
                if (flake < 0.56f) { p.M = azure; p.L = 0.42f + 0.2f * n; p.Y = 0; p.P = 0.6f; }
            }
            else { p.M = earth; p.L = 0.38f + 0.15f * n; p.Y = 0.45f; }
        });

        // The saint: a gilt halo laid first, the figure over it.
        var (hsx, hsy) = SymAt(motif, 0, 0.16f, 0.78f, head.x, head.y);
        float hx = SX(v, hsx), hy = SY(v, hsy), hr = 0.15f * v.H / 2;
        byte halo = v.Mat("f-halo", MRamps.Rings, Edge.Contour, 7, bg: 1f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float d = V.Len(x - hx, y - hy);
            if (d > hr) return;
            p.M = halo; p.L = d > hr - 0.6f ? 0.95f : 0.7f + 0.2f * MathF.Sin(MathF.Atan2(y - hy, x - hx) * 12); p.Y = 0.9f; p.P = 0;
        });
        v.BeginMotif();
        PutSym(v, motif, 0, 0.16f, 0.78f);
        // Painted flat, as on a wall: the relief the pen gives a symbol is laid down to three tones.
        for (int i = 0; i < v.C.Px.Length; i++)
            if (v.C.Px[i].M >= v.MotifFrom) v.C.Px[i].L = 0.3f + 0.55f * MathF.Round(Sat(v.C.Px[i].L) * 3) / 3;

        // The day seams: one round the head and shoulders, one across the sky, one down a side.
        byte seam = v.Mat("f-seam", new[] { " ", ".", "'" }, Edge.Linear, 12, bg: 0.4f);
        void SeamPath(params (float x, float y)[] pts)
        {
            for (int i = 1; i < pts.Length; i++)
                v.C.Line(seam, SX(v, pts[i - 1].x), SY(v, pts[i - 1].y), SX(v, pts[i].x), SY(v, pts[i].y), 0.45f, 0.3f);
        }
        SeamPath((-0.88f, 0.30f), (-0.42f, 0.34f), (-0.36f, -0.2f), (-0.2f, -0.78f));
        SeamPath((0.88f, 0.26f), (0.44f, 0.30f), (0.38f, -0.2f), (0.24f, -0.78f));
        // Losses: the paint and the fine plaster gone to the rough render, its broken rim lit.
        byte render = v.Mat("f-render", Ramps.Rock, Edge.Contour, 13, bg: 0.6f);
        for (int i = 0; i < 2; i++)
        {
            float lx = SX(v, i == 0 ? r.R(-0.8f, -0.45f) : r.R(0.45f, 0.75f)), ly = SY(v, i == 0 ? r.R(0.45f, 0.7f) : r.R(-0.3f, 0.2f));
            float lr = r.R(3.5f, 5.5f);
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float d = V.Len(x - lx, (y - ly) * 1.25f) + 2.2f * (v.N.Fbm(x * 0.35f, y * 0.35f, 3) - 0.5f);
                if (d > lr) return;
                p.M = render; p.L = d > lr - 0.6f ? 0.28f : 0.55f + 0.2f * v.N.Fbm(x, y, 2); p.Y = 0.1f; p.P = 0;
            }, lx - lr - 3, ly - lr - 3, lx + lr + 3, ly + lr + 3);
        }
        // Cracks.
        byte crack = v.Mat("f-crack", new[] { " ", ".", ":" }, Edge.Linear, 14, bg: 0.2f);
        for (int i = 0; i < 3; i++)
        {
            float x0 = SX(v, r.R(-0.8f, 0.8f)), y0 = SY(v, r.R(-0.7f, 0.8f)), x = x0, y = y0, a = r.R(0, 6.3f);
            for (int s = 0; s < 6; s++)
            {
                float nx = x + MathF.Cos(a) * 2.2f, ny = y + MathF.Sin(a) * 2.2f;
                v.C.Line(crack, x, y, nx, ny, 0.4f, 0.12f);
                x = nx; y = ny; a += r.R(-0.7f, 0.7f);
            }
        }
        // Clip everything to the lunette and its wall: the stone stays outside.
        return "lunette";
    }

    // ── Painting: a panel in a gilt frame ──
    //
    // A carved frame, its moulding lit from the upper left (the top and left of each bead bright, the
    // bottom and right in shadow), ornaments swelling at the corners; inside, a picture in a varnish gone
    // brown, lit as a painter lights, from one side, the craquelure over all of it, and the ghost of a
    // first figure the painter painted over. It hangs on a cord from a nail; a small plaque under it.
    public static string Painting(V v, Converter.Grit grit, SymDef motif, string plaque)
    {
        int w = v.W, h = v.H;
        var r = v.C.Sub("painting");
        Stage(v);
        float fx0 = -1.02f, fx1 = 1.02f, fy0 = -0.74f, fy1 = 0.74f, fw = 0.16f;

        // The wall: a dark damask.
        byte wall = v.Mat("g-wall", MRamps.Dots, Edge.None, 1, bg: 0.7f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            float dam = MathF.Abs(MathF.Sin(sx * 9) * MathF.Sin(sy * 9 + MathF.Sin(sx * 9) * 0.8f));
            p.M = wall; p.L = 0.06f + 0.08f * dam; p.Y = 0; p.P = 0.35f;
        });
        // The cord and its nail.
        byte cord = v.Mat("g-cord", MRamps.Thread, Edge.Linear, 4, bg: 0.4f);
        float nx = SX(v, 0), ny = SY(v, -0.96f);
        v.C.Line(cord, nx, ny, SX(v, fx0 + 0.3f), SY(v, fy0), 0.4f, 0.4f, 0.3f);
        v.C.Line(cord, nx, ny, SX(v, fx1 - 0.3f), SY(v, fy0), 0.4f, 0.4f, 0.3f);
        v.C.Stamp((int)nx, (int)ny, '●', 0.6f);

        // The picture, before its varnish: a sky going light at the horizon, a sea, the motif.
        byte canvas = v.Mat("g-canvas", MRamps.Smoke, Edge.None, 2, bg: 0.8f);
        float horizon = 0.25f;
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            if (sx < fx0 + fw || sx > fx1 - fw || sy < fy0 + fw || sy > fy1 - fw) return;
            float n = v.N.Fbm(x * 0.12f, y * 0.25f, 3);
            p.M = canvas;
            if (sy < horizon) { p.L = 0.32f + 0.5f * Sat((sy - fy0) / (horizon - fy0)) + 0.15f * (n - 0.5f); p.Y = 0.55f; p.P = 0; }
            else { p.L = 0.22f + 0.1f * MathF.Sin(sy * 40 + n * 6); p.Y = 0.2f; p.P = 0.45f; }
        });
        // The first figure, painted out and showing through, then the one painted over it.
        v.BeginMotif();
        int ghostFrom = v.C.Mats.Count;
        PutSym(v, motif, -0.30f, -0.04f, 0.5f);
        for (int i = 0; i < v.C.Px.Length; i++)
            if (v.C.Px[i].M >= ghostFrom) { v.C.Px[i].M = canvas; v.C.Px[i].L = v.C.Px[i].L * 0.25f + 0.15f; }
        v.BeginMotif();
        PutSym(v, motif, 0.08f, 0.04f, 0.72f);
        for (int i = 0; i < v.C.Px.Length; i++) if (v.C.Px[i].M >= v.MotifFrom) v.C.Px[i].L = MathF.Min(1, v.C.Px[i].L * 1.3f + 0.1f);
        v.Halo(1.2f, 0.6f);
        // The varnish and the light: a pool from the upper left, brown everywhere; the craquelure.
        float lx = SX(v, -0.5f), ly = SY(v, -0.5f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            if (sx < fx0 + fw || sx > fx1 - fw || sy < fy0 + fw || sy > fy1 - fw) return;
            float pool = 1 - Sat(V.Len(x - lx, y - ly) / 75f);
            p.L *= 0.6f + 0.6f * pool;
            p.Y = MathF.Max(p.Y, 0.45f); p.P *= 0.5f;
            var (d1, d2, _) = v.N.Voronoi(x * 0.45f, y * 0.75f);
            if (d2 - d1 < 0.07f) p.L *= 0.5f;
        });

        // The frame: a moulding of five members round the picture, lit from the upper left.
        byte gilt = v.Mat("g-gilt", MRamps.Solid, Edge.Contour, 9, bg: 0.95f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            if (sx < fx0 || sx > fx1 || sy < fy0 || sy > fy1) return;
            float dl = sx - fx0, dr = fx1 - sx, dt = sy - fy0, db = fy1 - sy;
            float d = MathF.Min(MathF.Min(dl, dr), MathF.Min(dt, db));
            if (d > fw) return;
            float t = d / fw;   // 0 outside, 1 at the picture
            // Which side: the light falls on the top and the left.
            float lit = d == dt || d == dl ? 1 : -1;
            // The profile's slope: a lip, a cove, a bead, a flat, the sight edge.
            float slope = t < 0.18f ? 1 : t < 0.48f ? -0.8f : t < 0.6f ? MathF.Cos((t - 0.48f) / 0.12f * MathF.PI) : t < 0.86f ? 0.15f : -1;
            float l = 0.5f + 0.42f * slope * lit;
            // Carving in the cove: a run of leaves.
            if (t > 0.2f && t < 0.46f) l += 0.18f * MathF.Sin((dl + dt + dr + db) * 0 + (MathF.Abs(sx) + MathF.Abs(sy)) * 38);
            p.M = gilt; p.L = Sat(l + 0.08f * (v.N.Fbm(x * 0.6f, y * 0.6f, 2) - 0.5f)); p.Y = 0.85f; p.P = 0;
        });
        // Ornaments swelling at the corners and the middles.
        foreach (var (ox, oy) in new[] { (fx0, fy0), (fx1, fy0), (fx0, fy1), (fx1, fy1), (0f, fy0), (0f, fy1) })
        {
            float cx = SX(v, ox + (ox < 0 ? fw / 2 : ox > 0 ? -fw / 2 : 0)), cy = SY(v, oy + (oy < 0 ? fw / 2 : -fw / 2));
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float d = V.Len(x - cx, (y - cy) * 1.3f);
                if (d > 4.2f) return;
                float nxl = -(x - cx) / 4.2f, nyl = -(y - cy) / 4.2f;
                p.M = gilt; p.L = Sat(0.45f + 0.6f * (nxl * 0.6f + nyl * 0.8f) + 0.2f * MathF.Sin(d * 2.4f)); p.Y = 0.9f; p.P = 0;
            }, cx - 5, cy - 4, cx + 5, cy + 4);
        }
        // The plaque under it.
        int prow = (int)SY(v, 0.86f);
        byte brass = v.Mat("g-brass", MRamps.Solid, Edge.Box, 8, bg: 0.6f);
        int pw = plaque.Length + 4, pxs = w / 2 - pw / 2;
        v.C.Rect(brass, pxs, prow - 1, pxs + pw, prow + 2, (x, y) => 0.3f, 0.8f);
        Title(v, prow, plaque, 0.9f, Hue.Gold, 0.6f);
        return "gilt panel";
    }
}
