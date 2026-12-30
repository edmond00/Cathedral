#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

// ── The works of the art minds: tapestry, ink, stained glass, bronze (see Frames.Works.cs) ──

public static partial class Frames
{
    // ── Tapestry: a hanging on its rod ──
    //
    // A cloth hung from a rod with a knob at each end, its foot fringed and sagging between the folds.
    // Woven, so nothing in it is smooth: every cell one of four tones of wool, steps where an edge
    // runs on the slant, a slit left open here and there where two colours meet up the warp. A border
    // of flowers on a dark ground all round it, a hunt in the field.
    public static string Tapestry(V v, Converter.Grit grit, SymDef motif, SymDef second)
    {
        int w = v.W, h = v.H;
        grit.Sharpen = 0; grit.BgLevel = 0.2f;
        var r = v.C.Sub("tapestry");
        Stage(v);
        float tx0 = -1.04f, tx1 = 1.04f, ty0 = -0.84f, ty1 = 0.80f, bw = 0.14f;
        float Foot(float sx) => ty1 + 0.05f * MathF.Cos(sx * 7.5f);

        // The scene, as the cartoon the weavers worked from: a sky, a meadow, the hunt.
        byte cart = v.Mat("t-cartoon", MRamps.Solid, Edge.None, 1);
        float meadow = 0.2f;
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sy = UY(v, y);
            p.M = cart;
            if (sy < meadow) { p.L = 0.3f + 0.22f * Sat((sy - ty0) / (meadow - ty0)); p.Y = 0.3f; p.P = 0; }
            else { p.L = 0.35f; p.Y = 0; p.P = 0.5f; }
        });
        v.BeginMotif();
        PutSym(v, motif, -0.12f, -0.02f, 0.62f);
        PutSym(v, second, 0.62f, 0.44f, 0.3f);
        var cells = Cells(v);

        // The wall behind, and the rod.
        byte wall = v.Mat("t-wall", new[] { " " }, Edge.None, 0, bg: 1f);
        Fill(v, wall, (x, y) => 0.05f);
        for (int cy = 0; cy < h; cy++)
            for (int cx = 0; cx < w; cx++)
            {
                float sx = UX(v, cx + 0.5f), sy = UY(v, cy + 0.5f);
                // The folds: the cloth turns away from the light and back, every so often.
                float fold = 0.88f + 0.12f * MathF.Cos(sx * 7.5f);
                if (sx < tx0 || sx > tx1 || sy < ty0) continue;
                float foot = Foot(sx);
                if (sy > foot)
                {
                    // The fringe: a thread every other cell, hanging a little further than the next.
                    if (sy < foot + 0.07f + 0.03f * (cx % 3) && (cx & 1) == 0) v.C.Stamp(cx, cy, '│', 0.45f * fold, 0.5f, 0);
                    continue;
                }
                bool border = sx < tx0 + bw || sx > tx1 - bw || sy < ty0 + bw || sy > foot - bw;
                if (border)
                {
                    // Millefleurs: a dark ground strewn with small flowers, and a light rule inside it.
                    bool rule = MathF.Abs(sx - (tx0 + bw)) < 0.025f || MathF.Abs(sx - (tx1 - bw)) < 0.025f
                             || MathF.Abs(sy - (ty0 + bw)) < 0.03f || MathF.Abs(sy - (foot - bw)) < 0.03f;
                    if (rule) { v.C.Stamp(cx, cy, '▒', 0.62f * fold, 0.8f, 0); continue; }
                    float f = v.C.N.H(cx * 3 + 1, cy * 5 + 7);
                    if (f < 0.22f) v.C.Stamp(cx, cy, f < 0.11f ? '✿' : '❀', (0.75f + 0.5f * f) * fold, f < 0.11f ? 0.9f : 0, f < 0.11f ? 0 : 0.8f);
                    else if (f < 0.34f) v.C.Stamp(cx, cy, '♣', 0.42f * fold, 0.15f, 0);
                    else v.C.Stamp(cx, cy, '▒', 0.2f * fold, 0, 0.45f);
                    continue;
                }
                var cl = cells[cy * w + cx];
                // Four tones of wool; the motif in its own.
                int tone = Math.Clamp((int)(cl.L * 4) + (cl.motif >= 8 ? 1 : 0), 0, 3);
                char g = tone switch { 0 => '░', 1 => '▒', 2 => '▓', _ => '█' };
                float l = (0.18f + 0.22f * tone) * fold;
                float ty = cl.motif >= 8 ? 0.85f : cl.Y, tp = cl.motif >= 8 ? 0 : cl.P;
                // A slit where two colours meet up the warp: the cell left open.
                if (cy > 0 && cy < h - 1)
                {
                    var up = cells[(cy - 1) * w + cx];
                    bool edge = (up.motif >= 8) != (cl.motif >= 8) && r.F() < 0.0f;
                    var left = cells[cy * w + Math.Max(0, cx - 1)];
                    bool slit = (left.motif >= 8) != (cl.motif >= 8) && MathF.Abs(UX(v, cx) - UX(v, cx - 1)) < 1 && r.F() < 0.35f
                             && ((cells[(cy + 1) * w + cx].motif >= 8) == (cl.motif >= 8)) && ((up.motif >= 8) == (cl.motif >= 8));
                    if (slit || edge) { v.C.Stamp(cx, cy, '¦', 0.08f, 0, 0); continue; }
                }
                if (cl.motif < 4 && cl.P > 0.3f && v.C.N.H(cx * 7 + 3, cy * 3 + 1) < 0.12f) { v.C.Stamp(cx, cy, '✿', 0.7f * fold, 0.8f, 0); continue; }
                v.C.Stamp(cx, cy, g, l, ty, tp);
            }
        // The rod and its knobs, and the loops the cloth hangs by.
        int ry = (int)SY(v, ty0) - 2, rx0 = (int)SX(v, tx0) - 3, rx1 = (int)SX(v, tx1) + 3;
        for (int cx = rx0; cx <= rx1; cx++) v.C.Stamp(cx, ry, '█', 0.5f, 0.7f, 0);
        v.C.Stamp(rx0 - 1, ry, '●', 0.8f, 0.8f, 0); v.C.Stamp(rx1 + 1, ry, '●', 0.8f, 0.8f, 0);
        for (int cx = (int)SX(v, tx0) + 1; cx < (int)SX(v, tx1); cx += 5) v.C.Stamp(cx, ry + 1, '∩', 0.5f, 0.5f, 0);
        return "hanging";
    }

    // ── Ink: a hanging scroll ──
    //
    // A long sheet mounted on silk, a roller at its foot and a cord at its head. On it a brush
    // painting: a branch laid in one stroke, a bird on it, far hills in a wash so pale they are almost
    // not there; the ink bleeds where the brush stopped, the first sketch shows under the finished
    // line, a column of writing runs down one side and a seal is pressed at its foot.
    public static string InkWash(V v, Converter.Grit grit)
    {
        int w = v.W, h = v.H;
        grit.BgLevel = 0.62f; grit.Darkness = 0.15f; grit.Vignette = 0.2f; grit.Scan = 1f; grit.Dropout = 0.002f; grit.Sharpen = 0;
        var r = v.C.Sub("ink");
        Stage(v);
        float px0 = -0.42f, px1 = 0.42f, py0 = -0.74f, py1 = 0.70f;
        float mx0 = -0.56f, mx1 = 0.56f, my0 = -0.90f, my1 = 0.84f;

        // The painting, before it is read as ink: the hills, the branch, the bird.
        byte paint = v.Mat("i-paint", MRamps.Solid, Edge.None, 1);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            float hill = -0.05f + 0.12f * MathF.Sin(sx * 5 + 1) + 0.06f * MathF.Sin(sx * 13);
            p.M = paint; p.L = sy > hill && sy < hill + 0.5f ? 0.82f - 0.25f * Sat((sy - hill) / 0.5f) : 1f; p.Y = 0; p.P = 0;
        });
        byte branch = v.Mat("i-branch", MRamps.Solid, Edge.None, 2);
        var (bx0, by0) = (SX(v, -0.5f), SY(v, 0.62f));
        var (bcx, bcy) = (SX(v, -0.05f), SY(v, 0.05f));
        var (bx1, by1) = (SX(v, 0.44f), SY(v, 0.12f));
        v.C.Curve(branch, bx0, by0, bcx, bcy, bx1, by1, 1.9f, 0.5f, 0.1f);
        v.C.Curve(branch, SX(v, -0.16f), SY(v, 0.22f), SX(v, -0.26f), SY(v, -0.1f), SX(v, -0.2f), SY(v, -0.38f), 0.9f, 0.35f, 0.1f);

        // The bird, in a few strokes of the brush as a painter lays one: facing left on the bough, a
        // round head with the beak out of it and the eye left bare, a plump body leaning back, the wing
        // folded on it in a paler ink, the tail split in two long strokes, two legs down to the wood.
        // Drawn with the brush rather than as a symbol: a symbol's shading, read as ink, came out a slab.
        byte bird = v.Mat("i-bird", MRamps.Solid, Edge.None, 3);
        byte wing = v.Mat("i-wing", MRamps.Solid, Edge.None, 4);
        byte eye = v.Mat("i-eye", MRamps.Solid, Edge.None, 5);
        float fx = 0.058f, fy = 0.166f, k = 1.2f;             // where the feet grip the branch; the bird's size
        (float, float) B(float x, float y) => (SX(v, fx + x * k), SY(v, fy + y * k));
        void Stroke(byte m, (float x, float y) a, (float x, float y) c, (float x, float y) b, float w0, float w1)
        {
            var (ax, ay) = B(a.x, a.y); var (qx, qy) = B(c.x, c.y); var (ex, ey) = B(b.x, b.y);
            v.C.Curve(m, ax, ay, qx, qy, ex, ey, w0 * k * v.H / 2, w1 * k * v.H / 2, 0.1f);
        }
        float hu = k * v.H / 2f;
        var (headX, headY) = B(-0.085f, -0.165f);
        // The tail first, so the body's stroke closes over its root.
        Stroke(bird, (0.08f, -0.08f), (0.17f, -0.03f), (0.27f, 0.05f), 0.05f, 0.012f);
        Stroke(bird, (0.07f, -0.06f), (0.13f, 0.02f), (0.19f, 0.11f), 0.04f, 0.01f);
        // The body: an egg leaning back from the head, and the breast swelling under it.
        var (ox, oy) = B(0.0f, -0.09f);
        float lean = 0.55f, ca = MathF.Cos(lean), sa = MathF.Sin(lean);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float dx = x - ox, dy = y - oy;
            float a = (dx * ca + dy * sa) / (0.115f * hu), b = (-dx * sa + dy * ca) / (0.068f * hu);
            if (a * a + b * b <= 1) { p.M = bird; p.L = 0.1f; }
        }, ox - 0.13f * hu, oy - 0.13f * hu, ox + 0.13f * hu, oy + 0.13f * hu);
        v.C.Ellipse(bird, headX, headY, 0.058f * hu, 0.054f * hu, (x, y) => 0.1f);
        // The beak: a short wedge to the left of the head.
        Stroke(bird, (-0.13f, -0.17f), (-0.155f, -0.165f), (-0.185f, -0.158f), 0.03f, 0.006f);
        // The wing, folded along the back in a drier, paler stroke.
        Stroke(wing, (-0.04f, -0.12f), (0.03f, -0.115f), (0.10f, -0.06f), 0.05f, 0.015f);
        // The legs, two short strokes to the bough.
        Stroke(bird, (-0.015f, -0.04f), (-0.012f, -0.02f), (-0.01f, 0.0f), 0.014f, 0.012f);
        Stroke(bird, (0.025f, -0.035f), (0.027f, -0.018f), (0.03f, 0.0f), 0.014f, 0.012f);
        // The eye: the paper left bare, a little behind the beak.
        v.C.Ellipse(eye, headX - 0.02f * hu, headY - 0.008f * hu, 0.017f * hu, 0.017f * hu, (x, y) => 1f);
        int eyeX = (int)(headX - 0.02f * hu), eyeY = (int)(headY - 0.008f * hu);
        var cells = Cells(v);
        // Where the branch's own material lies, for the ink and the sketch under it.
        var onBranch = new int[w * h];
        for (int cy = 0; cy < h; cy++)
            for (int cx = 0; cx < w; cx++)
            {
                int n = 0;
                for (int j = 0; j < Canvas.S; j++)
                    for (int i = 0; i < Canvas.S; i++)
                        if (v.C.Px[(cy * Canvas.S + j) * v.C.PW + cx * Canvas.S + i].M == branch) n++;
                onBranch[cy * w + cx] = n;
            }
        // And the bird's, its wing apart.
        var birdAt = new int[w * h];
        var wingAt = new int[w * h];
        for (int cy = 0; cy < h; cy++)
            for (int cx = 0; cx < w; cx++)
                for (int j = 0; j < Canvas.S; j++)
                    for (int i = 0; i < Canvas.S; i++)
                    {
                        byte m = v.C.Px[(cy * Canvas.S + j) * v.C.PW + cx * Canvas.S + i].M;
                        if (m == bird || m == wing || m == eye) birdAt[cy * w + cx]++;
                        if (m == wing) wingAt[cy * w + cx]++;
                    }
        // Their glyphs, chosen now: the paper is painted over every pixel next.
        var birdGlyph = new char[w * h];
        var wingGlyph = new char[w * h];
        for (int cy = 0; cy < h; cy++)
            for (int cx = 0; cx < w; cx++)
            {
                if (birdAt[cy * w + cx] == 0) continue;
                birdGlyph[cy * w + cx] = Quarters(v, cx, cy, p => p.M == bird || p.M == wing || p.M == eye);
                wingGlyph[cy * w + cx] = Quarters(v, cx, cy, p => p.M == wing);
            }

        // The mount, the paper, the wall.
        byte wall = v.Mat("i-wall", new[] { " " }, Edge.None, 0, bg: 0.25f);
        byte silk = v.Mat("i-silk", new[] { " " }, Edge.None, 0, bg: 0.55f);
        byte paper = v.Mat("i-paper", new[] { " " }, Edge.None, 0, bg: 1f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            bool inMount = sx > mx0 && sx < mx1 && sy > my0 && sy < my1;
            bool inPaper = sx > px0 && sx < px1 && sy > py0 && sy < py1;
            if (inPaper) { p.M = paper; p.L = 0.86f - 0.06f * v.N.Fbm(x * 0.2f, y * 0.1f, 3); p.Y = 0.08f; p.P = 0; }
            else if (inMount)
            {
                // Brocade: a small pattern woven into the silk.
                float pat = (MathF.Abs(MathF.Sin(x * 1.3f) * MathF.Sin(y * 1.3f)) > 0.6f) ? 0.08f : 0;
                p.M = silk; p.L = 0.34f + pat; p.Y = 0.35f; p.P = 0;
            }
            else { p.M = wall; p.L = 0.1f; p.Y = 0; p.P = 0.2f; }
        });

        const float ink = 0.06f;
        int ppx0 = (int)SX(v, px0), ppx1 = (int)SX(v, px1), ppy0 = (int)SY(v, py0), ppy1 = (int)SY(v, py1);
        for (int cy = ppy0 + 1; cy < ppy1; cy++)
            for (int cx = ppx0 + 1; cx < ppx1; cx++)
            {
                var cl = cells[cy * w + cx];
                int b = onBranch[cy * w + cx];
                // The bird: its outline cut in quarters of a cell; the wing a paler ink over it; the eye bare.
                if (cx == eyeX && cy == eyeY) continue;
                if (birdAt[cy * w + cx] > 0)
                {
                    if (wingGlyph[cy * w + cx] != ' ' && wingAt[cy * w + cx] >= 8) { v.C.Stamp(cx, cy, '▓', ink + 0.22f); continue; }
                    char g = birdGlyph[cy * w + cx];
                    if (g != ' ') { v.C.Stamp(cx, cy, g, ink); continue; }
                }
                if (b >= 10) { v.C.Stamp(cx, cy, '█', ink); continue; }
                if (b > 0) { v.C.Stamp(cx, cy, b > 5 ? '▓' : '▒', ink + 0.1f); continue; }
                // The wet bleed round the stroke, where the brush stopped and the paper drank it.
                bool near = false;
                for (int dy = -1; dy <= 1 && !near; dy++)
                    for (int dx = -1; dx <= 1 && !near; dx++)
                    {
                        int nx = cx + dx, ny = cy + dy;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        near = onBranch[ny * w + nx] >= 10 || birdAt[ny * w + nx] >= 8;
                    }
                if (near && r.F() < 0.45f) { v.C.Stamp(cx, cy, '░', 0.42f); continue; }
                // The hills, in a pale wash.
                if (cl.L < 0.8f && r.F() < 0.7f) v.C.Stamp(cx, cy, cl.L < 0.68f ? '░' : '·', 0.4f + cl.L * 0.2f);
            }
        // The first sketch, a little off the finished branch: a broken pale line.
        for (int i = 0; i <= 40; i++)
        {
            float t = i / 40f, u = 1 - t;
            float x = u * u * bx0 + 2 * u * t * (bcx + 1.5f) + t * t * bx1, y = u * u * (by0 - 1.5f) + 2 * u * t * (bcy - 2.2f) + t * t * (by1 - 1.4f);
            int cx = (int)x, cy = (int)y;
            if (cx > ppx0 && cx < ppx1 && cy > ppy0 && cy < ppy1 && onBranch[cy * w + cx] == 0 && (i % 3) != 2)
                v.C.Stamp(cx, cy, '·', 0.35f);
        }
        // The writing, a column down the left; the seal at its foot.
        var rr = v.C.Sub("ink-runes");
        int col = ppx0 + 3;
        for (int cy = ppy0 + 3; cy < ppy0 + 3 + 16; cy++) if (rr.F() < 0.85f) v.C.Stamp(col, cy, Runes[rr.I(0, Runes.Length)], 0.1f);
        for (int cy = ppy0 + 5; cy < ppy0 + 3 + 11; cy++) if (rr.F() < 0.85f) v.C.Stamp(col + 2, cy, Runes[rr.I(0, Runes.Length)], 0.1f);
        int sy0 = ppy0 + 21;
        for (int j = 0; j < 3; j++)
            for (int i = 0; i < 3; i++)
                v.C.Stamp(col + i, sy0 + j, (i == 1 && j == 1) ? '◊' : '█', (i == 1 && j == 1) ? 0.85f : 0.45f, 0, (i == 1 && j == 1) ? 0.2f : 0.9f);
        // The roller at the foot, the stick and cord at the head.
        int ry = (int)SY(v, my1) + 1, rx0 = (int)SX(v, mx0) - 2, rx1 = (int)SX(v, mx1) + 2;
        for (int cx = rx0; cx <= rx1; cx++) { v.C.Stamp(cx, ry, '█', 0.32f, 0.4f, 0); v.C.Stamp(cx, ry + 1, '▀', 0.2f, 0.4f, 0); }
        v.C.Stamp(rx0 - 1, ry, '●', 0.7f, 0.7f, 0); v.C.Stamp(rx1 + 1, ry, '●', 0.7f, 0.7f, 0);
        int hy = (int)SY(v, my0) - 1;
        for (int cx = (int)SX(v, mx0); cx <= (int)SX(v, mx1); cx++) v.C.Stamp(cx, hy, '▄', 0.35f, 0.4f, 0);
        int top = hy - 7;
        for (int i = 1; i < 7; i++) { v.C.Stamp(w / 2 - i * 2, top + i, '/', 0.3f, 0.3f, 0); v.C.Stamp(w / 2 - i * 2 - 1, top + i, '/', 0.3f, 0.3f, 0); v.C.Stamp(w / 2 + i * 2, top + i, '\\', 0.3f, 0.3f, 0); v.C.Stamp(w / 2 + i * 2 - 1, top + i, '\\', 0.3f, 0.3f, 0); }
        v.C.Stamp(w / 2, top, '●', 0.5f);
        return "hanging scroll";
    }

    // ── Stained glass: a lancet window ──
    //
    // A tall window with a pointed head, set deep in a dark wall. The glass is pieces, each one colour,
    // held in lead: the lead follows the figure's outline and cuts the ground into small panes, and two
    // iron bars cross the whole light. The faces are clear glass painted in grey. Below it the floor
    // takes the window's colours, cast long by a low sun.
    public static string Glass(V v, Converter.Grit grit, SymDef motif, (float x, float y) head)
    {
        int w = v.W, h = v.H;
        grit.BgLevel = 0.45f; grit.Sharpen = 0; grit.Dropout = 0.003f;
        var r = v.C.Sub("glass");
        Stage(v);
        float half = 0.42f, spring = -0.30f, bottom = 0.42f, rad = 0.62f;
        bool Light(float sx, float sy)
        {
            if (MathF.Abs(sx) > half || sy > bottom) return false;
            if (sy > spring) return true;
            // A pointed head: inside both circles struck from the far side of the light.
            float cxa = half - rad, cxb = rad - half;
            return V.Len(sx - cxa, sy - spring) < rad && V.Len(sx - cxb, sy - spring) < rad;
        }

        // The design: a ground of two colours in a lattice, the saint, a halo.
        byte cart = v.Mat("g-cart", MRamps.Solid, Edge.None, 1);
        v.C.Paint((float x, float y, ref Px p) => { p.M = cart; p.L = 0.5f; p.Y = 0; p.P = 0.8f; });
        v.BeginMotif();
        PutSym(v, motif, 0, 0.06f, 0.62f);
        var cells = Cells(v);
        var (hx, hy) = SymAt(motif, 0, 0.06f, 0.62f, head.x, head.y);
        float hr = 0.11f;

        // The wall, the splay of the window's jamb, the floor.
        byte stone = v.Mat("g-stone", Ramps.Rock, Edge.None, 1, bg: 0.4f);
        float floorY = 0.62f;
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            p.M = stone; p.Y = 0; p.P = 0.1f;
            if (sy > floorY) { p.L = 0.1f + 0.06f * ((((int)(x / 6) + (int)(y / 3)) & 1)); return; }
            int row = (int)(y / 3.5f);
            bool joint = y - row * 3.5f < 0.45f || (x + (row % 2) * 4) % 8 < 0.45f;
            p.L = joint ? 0.04f : 0.12f + 0.06f * v.N.Fbm(x * 0.2f, y * 0.2f, 2);
        });

        const float lead = 0.03f;
        for (int cy = 0; cy < h; cy++)
            for (int cx = 0; cx < w; cx++)
            {
                float sx = UX(v, cx + 0.5f), sy = UY(v, cy + 0.5f);
                if (!Light(sx, sy))
                {
                    // The splay: the jamb cut back round the light, lit by it.
                    if (Light(sx * 0.86f, (sy - 0.02f) * 0.9f) && sy < bottom + 0.06f) v.C.Stamp(cx, cy, '▒', 0.32f, 0.2f, 0);
                    continue;
                }
                // The iron: two bars across, and the edge of the light.
                if (MathF.Abs(sy - (-0.05f)) < 0.02f || MathF.Abs(sy - 0.22f) < 0.02f || !Light(sx * 1.06f, sy * 1.03f))
                { v.C.Stamp(cx, cy, '█', lead, 0, 0); continue; }
                var cl = cells[cy * w + cx];
                float hd = V.Len(sx - hx, sy - hy);
                char g = r.F() < 0.18f ? '▓' : '█';
                if (cl.motif > 0 && cl.motif < 10) { v.C.Stamp(cx, cy, '█', lead); continue; }   // lead round the figure
                if (cl.motif >= 10)
                {
                    // Flesh is clear glass painted in grey; the robe gold; the mantle purple.
                    bool flesh = cl.L > 0.62f && cl.Y < 0.45f;
                    if (flesh) v.C.Stamp(cx, cy, g, 0.85f, 0.1f, 0);
                    else if (cl.L > 0.42f) v.C.Stamp(cx, cy, g, 0.55f + 0.3f * cl.L, 0.95f, 0);
                    else v.C.Stamp(cx, cy, g, 0.42f + 0.3f * cl.L, 0, 0.9f);
                    continue;
                }
                if (MathF.Abs(hd - hr) < 0.018f) { v.C.Stamp(cx, cy, '█', lead); continue; }
                if (hd < hr) { v.C.Stamp(cx, cy, g, 0.95f, 0.95f, 0); continue; }
                // The ground: a lattice of quarries, each pane its own shade, lead between them.
                float qx = (sx * 7 + sy * 4.5f), qy = (sx * 7 - sy * 4.5f);
                float fx = qx - MathF.Floor(qx), fy = qy - MathF.Floor(qy);
                if (fx < 0.12f || fy < 0.12f) { v.C.Stamp(cx, cy, '█', lead); continue; }
                int pane = (int)MathF.Floor(qx) * 7 + (int)MathF.Floor(qy) * 13;
                float shade = 0.45f + 0.35f * ((pane & 7) / 7f);
                bool goldPane = (pane & 3) == 0;
                v.C.Stamp(cx, cy, g, shade, goldPane ? 0.85f : 0, goldPane ? 0 : 0.9f);
            }
        // The light thrown on the floor: the window again, long and pale, leaning with the sun.
        int fy0 = (int)SY(v, floorY) + 1;
        for (int cy = fy0; cy < h; cy++)
            for (int cx = 0; cx < w; cx++)
            {
                float t = (cy - fy0) / (float)(h - fy0);
                float sx = UX(v, cx + 0.5f) * 1.25f - t * 0.55f + 0.1f;
                float sy = -0.9f + t * 1.3f;
                if (!Light(sx, sy) || MathF.Abs(sx) > half * 0.98f) continue;
                int qx = (int)MathF.Floor(sx * 7 + sy * 4.5f), qy = (int)MathF.Floor(sx * 7 - sy * 4.5f);
                int pane = qx * 7 + qy * 13;
                bool goldPane = (pane & 3) == 0;
                v.C.Stamp(cx, cy, r.F() < 0.5f ? '▒' : '▓', 0.42f + 0.2f * (1 - t), goldPane ? 0.8f : 0, goldPane ? 0 : 0.8f);
            }
        return "lancet window";
    }

    // ── Bronze: a cast medal ──
    //
    // A disc on dark velvet: a raised rim, a legend in capitals round it, a head in relief. The metal
    // is dark, gone purple with patina in the hollows; the high points — the rim, the cheek, the
    // wreath, the letters — rubbed back to bright gold by hands. A seam where the two halves of the
    // mould met crosses the rim, and the stub of the pour stands at the top.
    public static string Bronze(V v, Converter.Grit grit, SymDef motif, string legend, string exergue)
    {
        int w = v.W, h = v.H;
        grit.Sharpen = 0.9f;
        Stage(v);
        float R = 0.9f, rim = 0.1f;
        float cx0 = SX(v, 0), cy0 = SY(v, 0), Rc = R * v.H / 2;

        byte velvet = v.Mat("b-velvet", MRamps.Dots, Edge.None, 1, bg: 0.5f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            p.M = velvet; p.L = 0.08f + 0.05f * v.N.Fbm(x * 0.1f, y * 0.1f, 2); p.Y = 0; p.P = 0.5f;
        });
        byte metal = v.Mat("b-metal", MRamps.Solid, Edge.Contour, 3, bg: 0.9f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float dx = x - cx0, dy = y - cy0, d = V.Len(dx, dy) / (v.H / 2);
            bool sprue = MathF.Abs(dx) < 1.2f && y < cy0 && d < R + 0.04f;
            if (d > R && !sprue) return;
            p.M = metal;
            if (d > R - rim || sprue)
            {
                // The rim: a rounded bead, lit from the upper left.
                float t = Sat((d - (R - rim)) / rim);
                float nx = dx / (d * v.H / 2 + 1e-3f), ny = dy / (d * v.H / 2 + 1e-3f);
                float slope = t < 0.5f ? -1 : 1;
                float lit = -(nx * -0.6f + ny * -0.8f) * slope * -1;
                p.L = Sat(0.5f + 0.42f * lit * MathF.Sin(t * MathF.PI) + 0.25f * (1 - MathF.Abs(t - 0.5f) * 2)); p.Y = 0.8f; p.P = 0;
                if (sprue && d > R) { p.L = 0.55f; }
            }
            else
            {
                // The field: dark, with the patina in it.
                float pat = v.N.Fbm(x * 0.18f, y * 0.18f, 3);
                p.L = 0.24f + 0.1f * pat; p.Y = pat > 0.55f ? 0.35f : 0; p.P = pat > 0.55f ? 0 : 0.55f;
            }
        });
        // The seam of the mould, across the rim at one side.
        byte seam = v.Mat("b-seam", new[] { " ", "." }, Edge.Linear, 9, bg: 0.3f);
        float sa = 0.35f;
        v.C.Line(seam, cx0 + MathF.Cos(sa) * (Rc - rim * v.H / 2 - 1), cy0 + MathF.Sin(sa) * (Rc - rim * v.H / 2 - 1), cx0 + MathF.Cos(sa) * (Rc + 1.5f), cy0 + MathF.Sin(sa) * (Rc + 1.5f), 0.4f, 0.1f);
        v.C.Line(seam, cx0 - MathF.Cos(sa) * (Rc - rim * v.H / 2 - 1), cy0 - MathF.Sin(sa) * (Rc - rim * v.H / 2 - 1), cx0 - MathF.Cos(sa) * (Rc + 1.5f), cy0 - MathF.Sin(sa) * (Rc + 1.5f), 0.4f, 0.1f);

        // The head in relief; its high points rubbed bright, its hollows gone to patina.
        v.BeginMotif();
        PutSym(v, motif, 0.02f, -0.04f, 0.5f);
        for (int i = 0; i < v.C.Px.Length; i++)
        {
            ref var px = ref v.C.Px[i];
            if (px.M < v.MotifFrom) continue;
            if (px.L > 0.68f) { px.L = MathF.Min(1, px.L + 0.12f); px.Y = 0.95f; px.P = 0; }
            else if (px.L < 0.4f) { px.Y = 0; px.P = 0.5f; }
            else { px.Y = 0.6f; px.P = 0; }
        }
        // The legend round the top, letters standing on the field; the exergue under a line.
        float tr = (R - rim - 0.07f) * v.H / 2;
        int n = legend.Length;
        float a0 = MathF.PI * 1.02f, a1 = MathF.PI * 1.98f;
        for (int i = 0; i < n; i++)
        {
            float a = a0 + (a1 - a0) * (i + 0.5f) / n;
            if (legend[i] != ' ') v.C.Stamp((int)MathF.Round(cx0 + MathF.Cos(a) * tr), (int)MathF.Round(cy0 + MathF.Sin(a) * tr), legend[i], 1f, 0.95f, 0);
        }
        int ey = (int)SY(v, 0.56f);
        for (int cx = (int)SX(v, -0.5f); cx <= (int)SX(v, 0.5f); cx++) v.C.Stamp(cx, ey, '─', 0.7f, 0.8f, 0);
        Title(v, ey + 3, exergue, 0.85f, Hue.Gold, 0.9f);
        return "cast medal";
    }
}
