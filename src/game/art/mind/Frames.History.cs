#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

// ── The iconographies: a history piece, its treatment the stance of the image (see Iconography.cs) ──
//
// Each carries a titulus — the subject's name, as the mind is named — and treats the subject as an
// image of that stance would: praise raises an arch to it, blame nails it up on a placard, grief sets
// it in a tablet on a church wall, scorn scratches it out, the plain record embroiders it on a strip.
// A name is the world's and of any length: it is written by Titulus, broken over lines and cut to the
// box it is written in (Frames.Works.cs).

public static partial class Frames
{
    // ── Praise: a triumphal arch ──
    public static string Triumph(V v, Converter.Grit grit, SymDef main, SymDef medal, string title)
    {
        int w = v.W, h = v.H;
        grit.Dropout = 0; grit.Corrupt = 0;
        Stage(v);
        float oh = 0.36f, oTop = -0.20f;
        bool Opening(float sx, float sy) => MathF.Abs(sx) < oh && sy < 0.80f && (sy > oTop || V.Len(sx, sy - oTop) < oh);

        // A glory through the arch and over it.
        byte sky = v.Mat("tr-sky", MRamps.Rays, Edge.None, 1, bg: 0.8f);
        float gx = SX(v, 0), gy = SY(v, 0.1f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float a = MathF.Atan2(y - gy, x - gx), d = V.Len(x - gx, y - gy);
            p.M = sky; p.L = (0.18f + 0.45f * MathF.Max(0, MathF.Cos(a * 16))) * (1 - Sat(d / 60f)) + 0.08f; p.Y = 0.8f; p.P = 0;
        });
        byte stone = v.Mat("tr-stone", Ramps.Plaster, Edge.Contour, 3, bg: 0.9f);
        byte trim = v.Mat("tr-trim", MRamps.Solid, Edge.Contour, 4, bg: 0.9f);
        byte attic = v.Mat("tr-attic", new[] { " " }, Edge.Contour, 4, bg: 0.9f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y), ax = MathF.Abs(sx);
            if (ax > 0.98f || sy < -0.90f || sy > 0.90f || Opening(sx, sy)) return;
            float n = v.N.Fbm(x * 0.2f, y * 0.2f, 3);
            p.Y = 0.3f; p.P = 0;
            if (sy < -0.58f) { p.M = attic; p.L = sy < -0.86f || sy > -0.62f ? 0.72f : 0.48f; return; }   // the attic, for the words
            if (sy < -0.50f) { p.M = trim; p.L = sy < -0.55f ? 0.85f : 0.3f; return; }                      // the cornice
            if (sy > 0.80f) { p.M = trim; p.L = 0.42f; return; }                                            // the plinth
            // Columns before the piers: two each side, fluted, lit on the left.
            float c1 = MathF.Abs(ax - 0.48f), c2 = MathF.Abs(ax - 0.88f);
            if (c1 < 0.05f || c2 < 0.05f)
            {
                float c = MathF.Min(c1, c2) / 0.05f;
                p.M = trim; p.L = 0.4f + 0.4f * MathF.Cos(c * 1.5f) * (sx < 0 ? 1 : 0.7f); return;
            }
            // The archivolt: a lit band of voussoirs round the head of the opening.
            float ra = V.Len(sx, sy - oTop);
            if (sy < oTop && ra > oh && ra < oh + 0.09f) { p.M = trim; p.L = 0.82f - 0.3f * ((int)(MathF.Atan2(sy - oTop, sx) * 6) & 1); return; }
            // The arch's soffit, the deep edge round the opening.
            if (Opening(sx * 0.88f, (sy - oTop) * 0.88f + oTop) || (MathF.Abs(sx) < oh * 1.14f && sy > oTop && MathF.Abs(sx) > oh))
            { p.M = trim; p.L = 0.28f; return; }
            p.M = stone; p.L = 0.52f + 0.16f * n + (sx < 0 ? 0.06f : -0.06f);
        });
        // Medallions in the spandrels, a head in each.
        foreach (float mx in new[] { -0.68f, 0.68f })
        {
            float ccx = SX(v, mx), ccy = SY(v, -0.30f), rr = 0.13f * v.H / 2;
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float d = V.Len(x - ccx, y - ccy);
                if (d > rr) return;
                p.M = trim; p.L = d > rr - 0.8f ? 0.85f : 0.22f; p.Y = 0.6f; p.P = 0;
            }, ccx - rr - 1, ccy - rr - 1, ccx + rr + 1, ccy + rr + 1);
            v.BeginMotif();
            PutSym(v, medal, mx, -0.30f, 0.1f, 0, mx > 0);
        }
        // Through the arch: the subject.
        v.BeginMotif();
        PutSym(v, main, 0, 0.30f, 0.38f);
        v.Halo(1.2f, 0.7f);
        // The words on the attic, wreaths either side.
        int row = (int)SY(v, -0.74f);
        Titulus(v, title, row, 46, 2, 2, 0.95f, Hue.Gold, 0.95f);
        v.C.Stamp((int)SX(v, -0.88f), row, '❦', 0.9f, 0.9f, 0);
        v.C.Stamp((int)SX(v, 0.88f), row, '❦', 0.9f, 0.9f, 0);
        return "triumphal arch";
    }

    /// <summary>The cells of a rectangle cut as a woodcut, ink on the paper under it (see <see cref="Print"/>).</summary>
    static void Woodcut(V v, (float L, float Y, float P, byte M, int motif)[] cells, int x0, int y0, int x1, int y1, float horizon, Rng r, float ink = 0.06f)
    {
        string[] level = { " ", " ", " ", "-", "-", "=", "≡", "█" };
        string[] hatch = { " ", ".", "/", "/", "X", "X", "▓", "█" };
        string[] shade = { " ", " ", " ", "/", "/", "X", "▓", "█" };
        for (int cy = y0; cy <= y1; cy++)
            for (int cx = x0; cx <= x1; cx++)
            {
                var cl = cells[cy * v.W + cx];
                if (r.F() < 0.04f) continue;
                if (cl.motif > 0 && cl.motif < 12) { v.C.Stamp(cx, cy, cl.motif > 5 ? '▓' : EdgeGlyph(v, cx, cy), ink); continue; }
                string[] ramp = cl.motif >= 12 ? shade : cy < horizon ? level : hatch;
                float dark = cl.motif >= 12 ? Sat(1.05f - cl.L * 0.55f) : Sat((1 - cl.L) * 0.85f);
                int k = Math.Clamp((int)MathF.Round(dark * (ramp.Length - 1) + (r.F() - 0.5f) * 0.6f), 0, ramp.Length - 1);
                if (ramp == level && (cy & 1) == 1 && k < 6) continue;
                char ch = ramp[k][0];
                if (ch != ' ') v.C.Stamp(cx, cy, ch, ink);
            }
    }

    // ── Blame: a placard ──
    public static string Broadsheet(V v, Converter.Grit grit, SymDef main, SymDef flame, string heading, string title)
    {
        int w = v.W, h = v.H;
        grit.Dropout = 0; grit.Corrupt = 0;
        grit.BgLevel = 0.6f; grit.Darkness = 0.15f; grit.Vignette = 0.3f; grit.Scan = 1f; grit.Dropout = 0.004f;
        var r = v.C.Sub("broadsheet");
        Stage(v);
        float sx0 = -0.74f, sx1 = 0.74f, sy0 = -0.94f, sy1 = 0.92f;
        bool Torn(float sx, float sy) => sx + sy > sx1 + sy1 - 0.34f + 0.05f * MathF.Sin(sx * 40) + 0.04f * MathF.Sin(sy * 57);
        int ix0 = (int)SX(v, -0.56f), ix1 = (int)SX(v, 0.56f), iy0 = (int)SY(v, -0.50f), iy1 = (int)SY(v, 0.40f);
        float horizon = SY(v, 0.18f);

        // The picture to be cut: a sky, the ground, the condemned among flames.
        byte pic = v.Mat("bs-pic", MRamps.Solid, Edge.None, 1);
        v.C.Paint((float x, float y, ref Px p) => { p.M = pic; p.L = y < horizon ? 0.6f + 0.35f * Sat((y - iy0) / (horizon - iy0)) : 0.4f; });
        v.BeginMotif();
        PutSym(v, main, 0, -0.10f, 0.42f);
        PutSym(v, flame, -0.40f, 0.20f, 0.22f);
        PutSym(v, flame, 0.40f, 0.22f, 0.22f, 0, true);
        var cells = Cells(v);

        byte wood = v.Mat("bs-wood", new[] { " " }, Edge.None, 0, bg: 0.4f);
        byte paper = v.Mat("bs-paper", new[] { " " }, Edge.None, 0, bg: 1f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            bool onSheet = sx > sx0 && sx < sx1 && sy > sy0 && sy < sy1 && !Torn(sx, sy);
            if (onSheet)
            {
                float crease = MathF.Abs(sy - 0.02f) < 0.006f ? -0.05f : 0;
                p.M = paper; p.L = 0.84f - 0.12f * v.N.Fbm(x * 0.12f, y * 0.12f, 3) + crease; p.Y = 0.12f; p.P = 0;
                return;
            }
            // The boards it is nailed to.
            float plank = (x % 13) < 0.6f ? 0.02f : 0.14f + 0.05f * MathF.Sin(y * 0.4f + (int)(x / 13) * 2.1f + v.N.Value(x * 0.5f, y * 0.05f) * 3);
            p.M = wood; p.L = plank; p.Y = 0.35f; p.P = 0;
        });
        Woodcut(v, cells, ix0, iy0, ix1, iy1, horizon, r);
        // A dab of purple laid on the flames by hand.
        for (int cy = (int)SY(v, 0.1f); cy <= iy1; cy++)
            for (int cx = ix0; cx <= ix1; cx++)
                if (cells[cy * w + cx].motif >= 6 && MathF.Abs(UX(v, cx)) > 0.22f && v.C.Stamps[cy * w + cx].On)
                {
                    ref var st = ref v.C.Stamps[cy * w + cx];
                    st.L = 0.38f; st.P = 0.95f;
                }
        // The words: a heading in red-letter purple, the name, then lines of small print.
        Title(v, (int)SY(v, -0.80f), heading, 0.4f, Hue.Purple, 0.95f);
        Titulus(v, title, (int)SY(v, -0.64f), 40, 2, 2, 0.06f, Hue.Grey, 0);
        var rr = v.C.Sub("bs-print");
        for (float ly = 0.50f; ly < 0.86f; ly += 0.07f)
        {
            int cy = (int)SY(v, ly);
            int a = (int)SX(v, -0.6f), b = (int)SX(v, 0.6f) - (ly > 0.8f ? 14 : 0);
            for (int cx = a; cx <= b; cx++)
            {
                float sx = UX(v, cx), sy = UY(v, cy);
                if (Torn(sx, sy)) break;
                if (rr.F() < 0.82f) v.C.Stamp(cx, cy, rr.F() < 0.15f ? ' ' : "abcdeghilmnorstu"[rr.I(0, 16)], 0.12f);
            }
        }
        // The nails.
        foreach (var (nx, ny) in new[] { (sx0 + 0.05f, sy0 + 0.05f), (sx1 - 0.05f, sy0 + 0.05f), (sx0 + 0.05f, sy1 - 0.05f) })
            v.C.Stamp((int)SX(v, nx), (int)SY(v, ny), '●', 0.25f, 0, 0);
        return "placard";
    }

    // ── Grief: an epitaph on a church wall ──
    public static string Epitaph(V v, Converter.Grit grit, SymDef scene, SymDef hourglass, SymDef skull, string title)
    {
        int w = v.W, h = v.H;
        grit.Dropout = 0; grit.Corrupt = 0;
        var r = v.C.Sub("epitaph");
        Stage(v);
        float tx0 = -0.62f, tx1 = 0.62f, ty0 = -0.50f, ty1 = 0.62f;
        byte wall = v.Mat("ep-wall", Ramps.Rock, Edge.None, 1, bg: 0.5f);
        byte slab = v.Mat("ep-slab", Ramps.Plaster, Edge.Contour, 3, bg: 0.9f);
        byte trim = v.Mat("ep-trim", MRamps.Solid, Edge.Contour, 4, bg: 0.9f);
        byte drape = v.Mat("ep-drape", MRamps.Smoke, Edge.Contour, 6, bg: 0.9f);
        byte disc = v.Mat("ep-roundel", MRamps.Dots, Edge.Contour, 5, bg: 0.7f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            p.Y = 0; p.P = 0.06f;
            // The pediment, a broken triangle over the tablet.
            if (sy < ty0 && sy > -0.92f && MathF.Abs(sx) < 0.70f && (sy - (-0.92f)) > MathF.Abs(sx) * 0.55f)
            {
                bool inner = (sy - (-0.84f)) > MathF.Abs(sx) * 0.55f + 0.06f && sy < ty0 - 0.06f;
                p.M = trim; p.L = inner ? 0.25f : 0.62f; return;
            }
            if (sx > tx0 && sx < tx1 && sy > ty0 && sy < ty1)
            {
                float e = MathF.Min(MathF.Min(sx - tx0, tx1 - sx), MathF.Min(sy - ty0, ty1 - sy));
                if (e < 0.06f) { bool lit = sx - tx0 == e || sy - ty0 == e; p.M = trim; p.L = lit ? 0.7f : 0.3f; return; }
                p.M = slab; p.L = 0.44f + 0.1f * v.N.Fbm(x * 0.2f, y * 0.2f, 3); return;
            }
            // The corbel under it.
            if (sy >= ty1 && sy < 0.80f && MathF.Abs(sx) < 0.4f - (sy - ty1) * 1.4f) { p.M = trim; p.L = 0.4f - (sy - ty1); return; }
            int row = (int)(y / 4f);
            bool j = y - row * 4f < 0.45f || (x + (row % 2) * 5) % 10 < 0.45f;
            p.M = wall; p.L = j ? 0.06f : 0.14f + 0.08f * v.N.Fbm(x * 0.15f, y * 0.15f, 3);
        });
        // The roundel with the scene in it.
        float rcx = SX(v, 0), rcy = SY(v, -0.16f), rr = 0.31f * v.H / 2;
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float d = V.Len(x - rcx, y - rcy);
            if (d > rr) return;
            p.M = d > rr - 0.9f ? trim : disc; p.L = d > rr - 0.9f ? 0.78f : 0.1f + 0.06f * (1 - d / rr); p.Y = 0; p.P = d > rr - 0.9f ? 0 : 0.3f;
        }, rcx - rr - 1, rcy - rr - 1, rcx + rr + 1, rcy + rr + 1);
        v.BeginMotif();
        PutSym(v, scene, 0, -0.16f, 0.26f);
        v.Halo(1f, 0.6f);
        // Mourning cloth hung from the pediment's ends, falling in folds down both sides.
        foreach (float side in new[] { -1f, 1f })
        {
            float ax = side * 0.66f;
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float sx = UX(v, x), sy = UY(v, y);
                float t = Sat((sy + 0.56f) / 0.9f);
                float cxl = ax + side * 0.02f * t, half = 0.12f - 0.07f * t;
                if (sy < -0.56f || sy > 0.34f || MathF.Abs(sx - cxl) > half) return;
                p.M = drape; p.L = 0.3f + 0.22f * MathF.Cos((sx - cxl) / half * 5.5f); p.Y = 0; p.P = 0.85f;
            });
        }
        // A winged hourglass in the pediment, the skull on the corbel.
        v.BeginMotif();
        PutSym(v, hourglass, 0, -0.66f, 0.1f);
        PutSym(v, skull, 0, 0.72f, 0.1f);
        // The words, cut in.
        Title(v, (int)SY(v, 0.22f), "HERE IS REMEMBERED", 0.9f, Hue.Grey, 0);
        Titulus(v, title, (int)SY(v, 0.33f), 32, 2, 2, 0.95f, Hue.Purple, 0.5f);
        var rr2 = v.C.Sub("ep-words");
        for (float ly = 0.44f; ly < 0.56f; ly += 0.06f)
        {
            int cy = (int)SY(v, ly);
            for (int cx = (int)SX(v, -0.46f); cx <= (int)SX(v, 0.46f); cx++) if (rr2.F() < 0.7f) v.C.Stamp(cx, cy, rr2.F() < 0.2f ? ' ' : "aeimnorstu"[rr2.I(0, 10)], 0.62f);
        }
        return "epitaph";
    }

    // ── Scorn: an image defaced ──
    public static string Defaced(V v, Converter.Grit grit, SymDef figure, (float x, float y) head, string title)
    {
        int w = v.W, h = v.H;
        grit.Dropout = 0; grit.Corrupt = 0;
        var r = v.C.Sub("defaced");
        Stage(v);
        float px0 = -0.74f, px1 = 0.74f, py0 = -0.66f, py1 = 0.70f;
        bool Panel(float sx, float sy) => MathF.Abs(sx) < px1 && sy < py1 && (sy > py0 || V.Len(sx, sy - py0) < px1);

        byte wall = v.Mat("df-wall", MRamps.Dots, Edge.None, 1, bg: 0.6f);
        byte gild = v.Mat("df-gold", MRamps.Dots, Edge.Contour, 3, bg: 0.9f);
        byte frame = v.Mat("df-frame", MRamps.Solid, Edge.Contour, 4, bg: 0.9f);
        var (hsx, hsy) = SymAt(figure, 0, 0.12f, 0.7f, head.x, head.y);
        float hx = SX(v, hsx), hy = SY(v, hsy);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            if (!Panel(sx, sy)) { p.M = wall; p.L = 0.06f; p.Y = 0; p.P = 0.3f; return; }
            if (!Panel(sx * 1.08f, (sy - 0.02f) * 1.04f)) { p.M = frame; p.L = sx < 0 ? 0.55f : 0.32f; p.Y = 0.4f; p.P = 0; return; }
            // The gold ground, dull with age, its halo tooled with a ring of punched dots.
            float d = V.Len(x - hx, y - hy);
            float punch = MathF.Abs(d - 5.6f) < 0.5f && ((int)(MathF.Atan2(y - hy, x - hx) * 9) & 1) == 0 ? 0.25f : 0;
            p.M = gild; p.L = 0.42f + 0.08f * v.N.Fbm(x * 0.3f, y * 0.3f, 2) + punch + (d < 5.2f ? 0.12f : 0); p.Y = 0.5f; p.P = 0;
        });
        v.BeginMotif();
        PutSym(v, figure, 0, 0.12f, 0.7f);
        // Gouged out: the face and the breast cut back to the wood, ragged at the edge — a hollow in
        // shadow under its upper lip, its lower lip catching the light, the chisel's strokes down it.
        byte gouge = v.Mat("df-gouge", Ramps.Rock, Edge.Contour, 6, bg: 0.7f);
        float Gouge(float x, float y) => V.Len((x - hx) / 1.3f, (y - hy - 4) / 1.8f) + 2.2f * (v.N.Fbm(x * 0.4f, y * 0.4f, 3) - 0.5f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float d = Gouge(x, y);
            if (d > 7.5f) return;
            float lip = Sat((d - 6.2f) / 1.3f), below = y > hy + 4 ? 1 : 0;
            p.M = gouge; p.Y = 0.2f; p.P = 0.1f;
            p.L = 0.06f + 0.05f * v.N.Fbm(x * 0.9f, y * 0.25f, 2) + lip * (below > 0 ? 0.55f : 0.02f);
        }, hx - 14, hy - 12, hx + 14, hy + 20);
        for (int cy = (int)hy - 9; cy <= (int)hy + 17; cy++)
            for (int cx = (int)hx - 9; cx <= (int)hx + 9; cx++)
                if (cx >= 0 && cy >= 0 && cx < w && cy < h && Gouge(cx + 0.5f, cy + 0.5f) < 5.8f && ((cx * 7 + cy * 3) % 5) == 0)
                    v.C.Stamp(cx, cy, r.F() < 0.5f ? '¦' : '/', 0.22f, 0.3f, 0);
        // Scratches through the gold, down to the white ground under it.
        for (int i = 0; i < 9; i++)
        {
            float x0 = hx + r.R(-12, 12), y0 = hy + r.R(-6, 26), a = r.R(-1.2f, -0.3f) + (i % 2) * 1.6f, len = r.R(6, 16);
            for (float t = 0; t < len; t += 0.7f)
            {
                int cx = (int)(x0 + MathF.Cos(a) * t), cy = (int)(y0 + MathF.Sin(a) * t);
                if (cx < 0 || cy < 0 || cx >= w || cy >= h || !Panel(UX(v, cx), UY(v, cy))) continue;
                v.C.Stamp(cx, cy, MathF.Abs(MathF.Cos(a)) > 0.8f ? '-' : MathF.Cos(a) * MathF.Sin(a) > 0 ? '\\' : '/', 0.85f, 0, 0.35f);
            }
        }
        // The name under it, chiselled off but for a few letters.
        int row = (int)SY(v, 0.84f);
        var name = Wrap(title, 44, 1) is { Count: > 0 } one ? one[0] : "";
        int start = w / 2 - name.Length / 2;
        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            if (c == ' ') continue;
            bool kept = r.F() < 0.22f;
            v.C.Stamp(start + i, row, kept ? c : '▓', kept ? 0.95f : 0.5f, kept ? 0.5f : 0, kept ? 0 : 0.6f);
        }
        return "defaced";
    }

    // ── The plain record: an embroidered chronicle ──
    public static string Chronicle(V v, Converter.Grit grit, SymDef[] scenes, SymDef divider, string title)
    {
        int w = v.W, h = v.H;
        grit.Dropout = 0; grit.Corrupt = 0;
        grit.Sharpen = 0;
        var r = v.C.Sub("chronicle");
        Stage(v);
        float sy0 = -0.74f, sy1 = 0.78f, b0 = -0.56f, b1 = 0.60f;

        byte cloth = v.Mat("ch-pic", MRamps.Solid, Edge.None, 1);
        v.C.Paint((float x, float y, ref Px p) => { p.M = cloth; p.L = 0.5f; });
        v.BeginMotif();
        int n = scenes.Length;
        float span = 2.3f;
        var cuts = new List<int>();
        for (int i = 0; i < n; i++)
        {
            float x = -span / 2 + span * (i + 0.5f) / n;
            PutSym(v, scenes[i], x, 0.16f, 0.33f, 0, false);
            if (i < n - 1) PutSym(v, divider, x + span / n / 2, 0.2f, 0.22f);
        }
        var cells = Cells(v);
        // Which scene a cell belongs to, for the colour of its wool.
        int SceneOf(int cx) => Math.Clamp((int)((UX(v, cx + 0.5f) + span / 2) / span * n), 0, n - 1);

        byte wall = v.Mat("ch-wall", new[] { " " }, Edge.None, 0, bg: 1f);
        Fill(v, wall, (x, y) => 0.05f);
        for (int cy = 0; cy < h; cy++)
            for (int cx = 0; cx < w; cx++)
            {
                float sx = UX(v, cx + 0.5f), sy = UY(v, cy + 0.5f);
                // The strip, its ends frayed where it was cut from a longer one.
                float fray = 0.04f * MathF.Sin(cy * 2.3f) + 0.03f * MathF.Sin(cy * 5.1f);
                if (sy < sy0 || sy > sy1 || MathF.Abs(sx) > 1.27f + fray) continue;
                bool border = sy < b0 || sy > b1;
                if (border)
                {
                    // The borders: a stitched rule, and small beasts and knots in turn.
                    if (MathF.Abs(sy - b0) < 0.03f || MathF.Abs(sy - b1) < 0.03f) { v.C.Stamp(cx, cy, '-', 0.35f, 0, 0.6f); continue; }
                    float mid = sy < b0 ? (sy0 + b0) / 2 : (b1 + sy1) / 2;
                    int k = ((cx + 400) / 6) % 2;
                    if (MathF.Abs(sy - mid) < 0.035f && ((cx + 400) % 6) < 3)
                    { v.C.Stamp(cx, cy, k == 0 ? '♣' : '◆', 0.5f, k == 0 ? 0 : 0.8f, k == 0 ? 0.8f : 0); continue; }
                    v.C.Stamp(cx, cy, ((cx + cy) & 1) == 0 ? '░' : ' ', 0.52f, 0.1f, 0);
                    continue;
                }
                var cl = cells[cy * w + cx];
                if (cl.motif > 0 && cl.motif < 10) { v.C.Stamp(cx, cy, EdgeGlyph(v, cx, cy), 0.1f, 0, 0.6f); continue; }   // stem stitch round it
                if (cl.motif >= 10)
                {
                    // Laid and couched: rows of wool, one colour a scene, the lit parts paler.
                    bool gold = (SceneOf(cx) & 1) == 0;
                    v.C.Stamp(cx, cy, (cy & 1) == 0 ? '≡' : '█', 0.55f + 0.45f * cl.L, gold ? 0.95f : 0, gold ? 0 : 0.95f);
                    continue;
                }
                // The linen, its weave just showing.
                v.C.Stamp(cx, cy, ((cx * 3 + cy) % 5) == 0 ? '·' : ' ', 0.48f, 0.1f, 0);
            }
        // The words, stitched along the top of the band.
        Titulus(v, title, (int)SY(v, -0.40f), 70, 2, 2, 0.2f, Hue.Purple, 0.85f);
        // The linen ground under all of it, lit as cloth.
        byte linen = v.Mat("ch-linen", new[] { " " }, Edge.None, 0, bg: 1f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            float fray = 0.04f * MathF.Sin((int)y * 2.3f) + 0.03f * MathF.Sin((int)y * 5.1f);
            if (sy < sy0 || sy > sy1 || MathF.Abs(sx) > 1.27f + fray) return;
            p.M = linen; p.L = 0.62f + 0.06f * v.N.Fbm(x * 0.4f, y * 0.4f, 2); p.Y = 0.18f; p.P = 0;
        });
        grit.BgLevel = 0.45f;
        return "embroidered strip";
    }
}
