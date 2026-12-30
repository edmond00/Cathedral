#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

// ── History pieces: the strip every iconography is, and four settings of an opinion ──
//
// The plain record embroiders its subject on a strip: every iconography (Iconography.cs). An opinion
// (Historical.cs) treats it as an image of its stance would: praise raises an arch to it, blame nails
// it up on a placard, grief sets it in a tablet on a church wall, scorn scratches it out. The other
// setting of each stance is in Frames.Opinions.cs. Each carries a titulus, the subject's or the mind's name.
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

    // ── Blame: a placard ──
    //
    // A printed sheet nailed to boards, torn at a corner: a heading crying out over the name, a woodcut,
    // lines of small print. The cut is a block print's: the sign solid black on the white of the paper,
    // its outline kept to the quarter of a cell, its lights cut away to the paper; the flames at its
    // feet apart, dabbed purple by hand; a sky of ruled lines thinning down to the horizon, the ground a
    // few strokes, a printed rule round it all. It used to hatch the sign, the ground and the flames
    // alike, and the figure was lost in its own ground.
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
        int horizon = (int)SY(v, 0.20f);

        // The picture to be cut: the sign, then the flames, told apart by what the flames painted over.
        byte pic = v.Mat("bs-pic", MRamps.Solid, Edge.None, 1);
        v.C.Paint((float x, float y, ref Px p) => { p.M = pic; p.L = 1; });
        v.BeginMotif();
        PutSym(v, main, 0, -0.10f, 0.34f);
        int n = v.C.Px.Length;
        var was = new Px[n];
        Array.Copy(v.C.Px, was, n);
        PutSym(v, flame, -0.36f, 0.20f, 0.18f);
        PutSym(v, flame, 0.36f, 0.21f, 0.18f, 0, true);
        var isFlame = new bool[n];
        var isSign = new bool[n];
        for (int i = 0; i < n; i++)
        {
            ref var px = ref v.C.Px[i];
            isFlame[i] = px.M >= v.MotifFrom && (px.M != was[i].M || px.L != was[i].L);
            isSign[i] = !isFlame[i] && was[i].M >= v.MotifFrom;
        }
        // Each cell's glyphs and light, read now: the paper is painted over every pixel next.
        var signGlyph = new char[w * h]; var flameGlyph = new char[w * h];
        var signL = new float[w * h]; var flameL = new float[w * h];
        for (int cy = iy0; cy <= iy1; cy++)
            for (int cx = ix0; cx <= ix1; cx++)
            {
                int c = cy * w + cx, ns = 0, nf = 0;
                float ls = 0, lf = 0;
                for (int j = 0; j < Canvas.S; j++)
                    for (int i = 0; i < Canvas.S; i++)
                    {
                        int k = (cy * Canvas.S + j) * v.C.PW + cx * Canvas.S + i;
                        if (isSign[k]) { ns++; ls += was[k].L; }
                        if (isFlame[k]) { nf++; lf += v.C.Px[k].L; }
                    }
                signGlyph[c] = ns > 0 ? QuartersAt(v, cx, cy, k => isSign[k]) : ' ';
                flameGlyph[c] = nf > 0 ? QuartersAt(v, cx, cy, k => isFlame[k]) : ' ';
                signL[c] = ns > 0 ? ls / ns : 0;
                flameL[c] = nf > 0 ? lf / nf : 0;
            }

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

        // The cut.
        const float ink = 0.06f;
        for (int cy = iy0; cy <= iy1; cy++)
            for (int cx = ix0; cx <= ix1; cx++)
            {
                // The printed rule round the picture.
                bool top = cy == iy0, bottom = cy == iy1, left = cx == ix0, right = cx == ix1;
                if (top || bottom || left || right)
                {
                    char rule = top ? (left ? '┌' : right ? '┐' : '─') : bottom ? (left ? '└' : right ? '┘' : '─') : '│';
                    v.C.Stamp(cx, cy, rule, ink);
                    continue;
                }
                int c = cy * w + cx;
                // The flames: purple laid on by hand, their hearts a lighter ink.
                char fg = flameGlyph[c];
                if (fg != ' ') { v.C.Stamp(cx, cy, fg == '█' && flameL[c] > 0.7f ? '▓' : fg, 0.34f, 0, 0.95f); continue; }
                // The sign: solid ink, its lights cut away to the paper, its middle tones a coarser cut.
                char sg = signGlyph[c];
                if (sg != ' ')
                {
                    if (sg == '█' && signL[c] > 0.8f) continue;
                    v.C.Stamp(cx, cy, sg == '█' && signL[c] > 0.6f ? '▒' : sg, ink);
                    continue;
                }
                // The sky: ruled lines, close at the top, thinning to nothing at the horizon.
                if (cy < horizon)
                {
                    float depth = (cy - iy0) / (float)(horizon - iy0);
                    if ((cy - iy0) % 2 == 1 && r.F() < 0.95f - depth * 1.3f) v.C.Stamp(cx, cy, '─', ink);
                    continue;
                }
                // The horizon, and a few strokes of ground growing closer towards the foot.
                if (cy == horizon) { if (r.F() < 0.85f) v.C.Stamp(cx, cy, '─', ink); continue; }
                float below = (cy - horizon) / (float)(iy1 - horizon), f = r.F();
                if (f < 0.06f + 0.22f * below) v.C.Stamp(cx, cy, f < 0.04f ? ',' : f < 0.12f ? '-' : '.', ink);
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
        Title(v, (int)SY(v, 0.22f), "REQUIESCAT", 0.9f, Hue.Grey, 0);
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
    //
    // A panel on its gold ground, the image on it attacked as an image people hate is attacked. A figure
    // has its face gouged out, and only its face: a ragged hollow cut back into the wood, as large as the
    // head and no larger, scored across by the blade, the halo still punched in the gold round it. A sign
    // with no face is struck through: two slashes across it from corner to corner, cut down to the white
    // ground, a shadow along each. Both are scratched over, and the name under them is chiselled away but
    // for a few letters. The gouge used to be a hollow the size of a chest wherever the sign was, and on
    // a crown or a ship it read as a black blot laid over the picture.
    public static string Defaced(V v, Converter.Grit grit, SymDef sign, (float x, float y, float r)? face, string title)
    {
        int w = v.W, h = v.H;
        grit.Dropout = 0; grit.Corrupt = 0;
        var r = v.C.Sub("defaced");
        Stage(v);
        float px0 = -0.74f, px1 = 0.74f, py0 = -0.66f, py1 = 0.70f;
        bool Panel(float sx, float sy) => MathF.Abs(sx) < px1 && sy < py1 && (sy > py0 || V.Len(sx, sy - py0) < px1);
        const float at = 0.12f, size = 0.7f;
        float unit = size * Sigils.Fit(sign) * v.H / 2;          // cells to one unit of the sign's square
        float hx = -999, hy = -999, hr = 0;
        if (face is { } f)
        {
            var (fsx, fsy) = SymAt(sign, 0, at, size, f.x, f.y);
            hx = SX(v, fsx); hy = SY(v, fsy); hr = MathF.Max(2.4f, f.r * unit * 1.25f);
        }

        byte wall = v.Mat("df-wall", MRamps.Dots, Edge.None, 1, bg: 0.6f);
        byte gild = v.Mat("df-gold", MRamps.Dots, Edge.Contour, 3, bg: 0.9f);
        byte frame = v.Mat("df-frame", MRamps.Solid, Edge.Contour, 4, bg: 0.9f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            if (!Panel(sx, sy)) { p.M = wall; p.L = 0.06f; p.Y = 0; p.P = 0.3f; return; }
            if (!Panel(sx * 1.08f, (sy - 0.02f) * 1.04f)) { p.M = frame; p.L = sx < 0 ? 0.55f : 0.32f; p.Y = 0.4f; p.P = 0; return; }
            // The gold ground, dull with age; round a face, its halo tooled with a ring of punched dots.
            float d = V.Len(x - hx, y - hy), ring = hr + 2.6f;
            float punch = MathF.Abs(d - ring) < 0.5f && ((int)(MathF.Atan2(y - hy, x - hx) * 9) & 1) == 0 ? 0.25f : 0;
            p.M = gild; p.L = 0.42f + 0.08f * v.N.Fbm(x * 0.3f, y * 0.3f, 2) + punch + (d < ring - 0.4f ? 0.12f : 0); p.Y = 0.5f; p.P = 0;
        });
        v.BeginMotif();
        PutSym(v, sign, 0, at, size);
        var cells = Cells(v);
        // Scratches over the image, where it stands: short strokes of a blade, down to the white ground.
        for (int i = 0, tries = 0; i < 7 && tries < 200; tries++)
        {
            int sx0 = r.I(0, w), sy0 = r.I(0, h);
            if (cells[sy0 * w + sx0].motif < 8) continue;
            float a = r.R(-1.3f, -0.25f) + (i % 2) * 1.55f, len = r.R(4, 9);
            for (float t = 0; t < len; t += 0.7f)
            {
                int cx = (int)(sx0 + MathF.Cos(a) * t), cy = (int)(sy0 + MathF.Sin(a) * t);
                if (cx < 0 || cy < 0 || cx >= w || cy >= h || cells[cy * w + cx].motif < 4) continue;
                v.C.Stamp(cx, cy, Scratch(a), 0.85f, 0, 0.3f);
            }
            i++;
        }
        if (face != null)
        {
            // Scraped out: the face cut back to the white ground under the paint, ragged at the edge, in
            // shadow under the upper lip of the cut, and scored over and over across it. Pale, so that it
            // reads on a dark figure as on a light one: a dark hollow on a dark head was only a dark head.
            byte gouge = v.Mat("df-gouge", Ramps.Plaster, Edge.Contour, 9, bg: 0.8f);
            float Gouge(float x, float y) => V.Len(x - hx, (y - hy) / 1.1f) / hr + 0.45f * (v.N.Fbm(x * 0.5f, y * 0.5f, 3) - 0.5f);
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float d = Gouge(x, y);
                if (d > 1) return;
                float lip = Sat((d - 0.72f) / 0.28f);
                p.M = gouge; p.Y = 0.12f; p.P = 0.05f;
                p.L = 0.72f + 0.1f * v.N.Fbm(x * 0.9f, y * 0.25f, 2) - lip * (y < hy ? 0.55f : 0.15f);
            }, hx - hr * 1.6f, hy - hr * 1.8f, hx + hr * 1.6f, hy + hr * 1.8f);
            // The scraped ground itself, pale: the converter's plaster at that light came out a mid grey.
            for (int cy = Math.Max(0, (int)(hy - hr * 1.3f)); cy <= Math.Min(h - 1, (int)(hy + hr * 1.3f)); cy++)
                for (int cx = Math.Max(0, (int)(hx - hr * 1.3f)); cx <= Math.Min(w - 1, (int)(hx + hr * 1.3f)); cx++)
                {
                    float d = Gouge(cx + 0.5f, cy + 0.5f);
                    if (d < 0.8f) v.C.Stamp(cx, cy, r.F() < 0.3f ? '▒' : '▓', 0.78f + 0.1f * r.F(), 0.1f, 0);
                    else if (d < 1 && cy < hy) v.C.Stamp(cx, cy, '▓', 0.2f, 0.1f, 0.2f);   // the shadow under the cut's upper lip
                }
            // Scored across, again and again: dark strokes of the blade through the scraped face and
            // out past its edge into the paint.
            for (int i = 0; i < 6; i++)
            {
                float a = r.R(-0.7f, 0.7f) + (i % 2 == 0 ? 0.8f : -0.8f);
                float ox = hx + r.R(-0.35f, 0.35f) * hr, oy = hy + r.R(-0.35f, 0.35f) * hr, reach = hr * r.R(0.9f, 1.3f);
                for (float t = -reach; t <= reach; t += 0.6f)
                {
                    int cx = (int)(ox + MathF.Cos(a) * t), cy = (int)(oy + MathF.Sin(a) * t);
                    if (cx < 0 || cy < 0 || cx >= w || cy >= h) continue;
                    bool inside = Gouge(cx + 0.5f, cy + 0.5f) < 0.95f;
                    v.C.Stamp(cx, cy, Scratch(a), inside ? 0.08f : 0.8f, 0, inside ? 0.2f : 0.35f);
                }
            }
        }
        else
        {
            // Struck through: two slashes from corner to corner of the sign, white where the blade cut
            // the gold down to the ground, dark along the lower edge of each cut.
            var (x0, y0, x1, y1) = sign.Extent;
            float ix = (x1 - x0) * 0.08f, iy = (y1 - y0) * 0.08f;
            foreach (var (ax, ay, bx, by) in new[] { (x0 + ix, y0 + iy, x1 - ix, y1 - iy), (x1 - ix, y0 + iy, x0 + ix, y1 - iy) })
            {
                var (sax, say) = SymAt(sign, 0, at, size, ax, ay);
                var (sbx, sby) = SymAt(sign, 0, at, size, bx, by);
                float cax = SX(v, sax), cay = SY(v, say), cbx = SX(v, sbx), cby = SY(v, sby);
                float len = V.Len(cbx - cax, cby - cay), a = MathF.Atan2(cby - cay, cbx - cax);
                char along = Scratch(a);
                for (float t = 0; t <= len; t += 0.5f)
                {
                    float jx = cax + (cbx - cax) * t / len, jy = cay + (cby - cay) * t / len + 0.35f * MathF.Sin(t * 0.9f);
                    int cx = (int)jx, cy = (int)jy;
                    if (cx < 0 || cy < 1 || cx >= w || cy >= h - 1) continue;
                    // A dark lip along both edges of the cut, so it shows on a bright sign as on the gold.
                    v.C.Stamp(cx, cy - 1, '▄', 0.08f, 0, 0.3f);
                    v.C.Stamp(cx, cy + 1, '▀', 0.08f, 0, 0.3f);
                    v.C.Stamp(cx, cy, '█', 0.9f, 0, 0.12f);
                    // The splinters at its edges, where the blade went in and came out.
                    if ((t < 2 || t > len - 2) && r.F() < 0.5f) v.C.Stamp(cx + (r.F() < 0.5f ? -1 : 1), cy - 1, along, 0.85f, 0, 0.3f);
                }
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

    /// <summary>The glyph a scratch at angle <paramref name="a"/> (y down) is drawn with.</summary>
    static char Scratch(float a)
    {
        float c = MathF.Cos(a), s = MathF.Sin(a);
        if (MathF.Abs(c) > 2.2f * MathF.Abs(s)) return '-';
        if (MathF.Abs(s) > 2.2f * MathF.Abs(c)) return '|';
        return c * s > 0 ? '\\' : '/';
    }

    // ── The plain record: an embroidered chronicle ──
    public static string Chronicle(V v, Converter.Grit grit, SymDef[] scenes, string title)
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
        // Each scene is held to its own room by what it really draws, so that bare linen and a tree
        // stand between it and the next and no two signs run together.
        const float Step = 0.88f, HalfW = 0.30f, HalfH = 0.37f, SceneY = 0.14f;
        float At(int i) => (i - (n - 1) / 2f) * Step;
        for (int i = 0; i < n; i++)
        {
            var (x0, y0, x1, y1) = scenes[i].Extent;
            float k = MathF.Min(2 * HalfW / (x1 - x0), 2 * HalfH / (y1 - y0));
            PutSym(v, scenes[i], At(i), SceneY, k / Sigils.Fit(scenes[i]));
        }
        var cells = Cells(v);
        // The scene a cell is nearest to: the whole of a sign is in one wool, its room holding all of it.
        int SceneOf(int cx) => Math.Clamp((int)MathF.Round(UX(v, cx + 0.5f) / Step + (n - 1) / 2f), 0, n - 1);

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
        // Between two scenes a poplar in dark wool, of neither scene's colour: it parts them. Its
        // crown is a spindle of leaves, widest low down, on a stem with a foot, or it reads as a bar.
        for (int i = 0; i < n - 1; i++)
        {
            int tx = (int)SX(v, (At(i) + At(i + 1)) / 2), top = (int)SY(v, SceneY - 0.24f), foot = (int)SY(v, SceneY + HalfH) - 1;
            int crown = foot - 4 - top;
            for (int cy = top; cy <= foot; cy++)
            {
                int down = cy - top;
                float t = down / (float)crown;
                int half = down > crown ? (cy == foot ? 1 : 0) : t < 0.2f || t > 0.95f ? 0 : t < 0.5f ? 1 : 2;
                for (int dx = -half; dx <= half; dx++)
                {
                    char g = down > crown ? (cy == foot ? '▀' : '┃') : half == 0 ? '♦' : (down & 1) == 0 ? '≡' : '█';
                    v.C.Stamp(tx + dx, cy, g, down > crown ? 0.12f : 0.2f, 0, 0);
                }
            }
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
