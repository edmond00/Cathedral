#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

public static partial class Frames
{
    // ── Tapestry: the mind woven into a hanging ──
    //
    // A cloth hung from a rod: the field woven into it in a few dyes, as a tapestry has them (its
    // light stepped, and every thread of the weave showing), the motif woven in its middle, a border
    // of a running pattern round it, and the cloth falling in shallow folds. Its foot is a fringe, a
    // row of points each with its tassel, or a second rod. The id picks, in this order: the foot, the
    // border's pattern (a zigzag, crosses and beads, a chain of lozenges), how many dyes, how deep the folds,
    // how many points.

    static string Tapestry(V v, MindRecipe m, int look)
    {
        int w = v.W, h = v.H;
        var k = v.C.Sub("tapestry-look");
        int pick = k.I(0, 3);
        int foot = look >= 0 ? look % 3 : pick;          // 0 fringe, 1 points and tassels, 2 a second rod
        int border = k.I(0, 3);                           // 0 zigzag, 1 crosses and beads, 2 lozenges
        int dyes = k.I(3, 6);
        float folds = k.R(0.14f, 0.26f), foldK = k.R(0.3f, 0.5f), foldPh = k.R(0, 6.3f);
        int points = k.I(3, 6);

        float cx = w / 2f, hw = w * 0.31f, top = h * 0.11f, bottom = foot == 2 ? h * 0.86f : h * 0.8f;
        float bw = 3.4f;                                  // the border's breadth, in cells
        float inL = cx - hw + bw, inR = cx + hw - bw, inT = top + bw, inB = bottom - bw;
        float pointDepth = h * 0.09f;

        // How far below the cloth's straight foot its edge reaches at x: points hang lower.
        float Hem(float x)
        {
            if (foot != 1) return 0;
            float t = (x - (cx - hw)) / (2 * hw) * points;
            return pointDepth * (1 - 2 * MathF.Abs(t - MathF.Floor(t) - 0.5f));
        }
        bool OnCloth(float x, float y) => x >= cx - hw && x <= cx + hw && y >= top && y <= bottom + Hem(x);
        bool InPanel(float x, float y) => x >= inL && x <= inR && y >= inT && y <= inB;
        // The folds: a little light and dark across the cloth, as it hangs.
        float Fold(float x) => 1 - folds + folds * 2 * (0.5f + 0.5f * MathF.Cos((x - cx) * foldK + foldPh));

        Void(v, 0.025f);

        // The field, woven: drawn on the panel, then its light stepped into a few dyes and crossed by
        // the weave.
        v.Cx = cx; v.Cy = (inT + inB) / 2; v.S = h * 0.36f;
        v.Inside = InPanel;
        v.Warp = 0.12f;
        m.Field(v);
        v.Warp = 0;
        v.Inside = (x, y) => true;
        byte weft = v.Mat("tapestry-weft", new[] { " ", ".", "-", "=", "≡", "▒" }, Edge.None, 2, bg: 0.7f);
        byte warp = v.Mat("tapestry-warp", new[] { " ", ".", ":", "¦", "|", "‖" }, Edge.None, 2, bg: 0.7f);
        var (my, mp) = v.T(v.Main, 0.75f);
        var (ay, ap) = v.T(v.Accent == Hue.Grey ? v.Main : v.Accent, 0.75f);
        // A cell is one stitch of one dye: the field's light, averaged over the cell and its
        // neighbours (so a fine ground leaves its broad forms, not its grain), stretched to the
        // panel's own range and stepped. The dyes go in the two hues by turns.
        int c0 = (int)MathF.Ceiling(inL), c1 = (int)MathF.Floor(inR), r0 = (int)MathF.Ceiling(inT), r1 = (int)MathF.Floor(inB);
        int cw = c1 - c0, ch = r1 - r0;
        var mean = new float[cw * ch];
        for (int j = 0; j < ch; j++)
            for (int i = 0; i < cw; i++)
            {
                float sum = 0;
                for (int sy = 0; sy < Canvas.S; sy++)
                    for (int sx = 0; sx < Canvas.S; sx++)
                        sum += v.C.Px[((r0 + j) * Canvas.S + sy) * v.C.PW + (c0 + i) * Canvas.S + sx].L;
                mean[j * cw + i] = sum / (Canvas.S * Canvas.S);
            }
        var soft = new float[cw * ch];
        float lo = float.MaxValue, hi = float.MinValue;
        for (int j = 0; j < ch; j++)
            for (int i = 0; i < cw; i++)
            {
                float sum = 0; int n = 0;
                for (int dj = -1; dj <= 1; dj++)
                    for (int di = -1; di <= 1; di++)
                    {
                        int ii = i + di, jj = j + dj;
                        if (ii < 0 || jj < 0 || ii >= cw || jj >= ch) continue;
                        sum += mean[jj * cw + ii] * (di == 0 && dj == 0 ? 2 : 1); n += di == 0 && dj == 0 ? 2 : 1;
                    }
                soft[j * cw + i] = sum / n;
                lo = MathF.Min(lo, soft[j * cw + i]); hi = MathF.Max(hi, soft[j * cw + i]);
            }
        v.C.Paint((float x, float y, ref Px p) =>
        {
            int i = (int)MathF.Floor(x) - c0, j = (int)MathF.Floor(y) - r0;
            if (i < 0 || j < 0 || i >= cw || j >= ch) { p.L = 0.02f; return; }
            float t = (soft[j * cw + i] - lo) / MathF.Max(1e-4f, hi - lo);
            int dye = Math.Min(dyes - 1, (int)(t * dyes));
            float l = dye / (float)(dyes - 1);
            p.M = (((i + c0) + (j + r0)) & 1) == 0 ? weft : warp;
            p.L = (0.08f + 0.64f * l) * Fold(x);
            (p.Y, p.P) = (dye & 1) == 0 ? (my, mp) : (ay, ap);
        }, inL, inT, inR, inB);

        // The border: a dark band of the accent's hue round the panel, ruled either side, and its
        // running pattern stitched down its middle a glyph a cell: drawn as paint, a pattern three
        // cells across read as a dotted frame.
        byte band = v.Mat("tapestry-border", new[] { " ", ".", "·", "+", "#", "▓" }, Edge.None, 3, bg: 0.8f);
        byte edge = v.Mat("tapestry-edge", new[] { " ", ".", ":", "=", "█" }, Edge.Box, 3, bg: 0.8f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            if (!OnCloth(x, y) || InPanel(x, y)) return;
            float dl = x - (cx - hw), dr = cx + hw - x, dt = y - top, db = bottom - y;
            float across = MathF.Min(MathF.Min(dl, dr), MathF.Min(dt, MathF.Max(0, db)));
            if (y > bottom) across = 0;
            float a = across / bw;
            if (a < 0.16f || a > 0.84f) { p.M = edge; p.L = 0.58f * Fold(x); p.Y = my; p.P = mp; }
            else { p.M = band; p.L = 0.1f * Fold(x); p.Y = ay * 0.7f; p.P = ap * 0.7f; }
        }, cx - hw, top, cx + hw, bottom + pointDepth + 1);
        int mx0 = (int)MathF.Floor(cx - hw + bw / 2), mx1 = (int)MathF.Floor(cx + hw - bw / 2);
        int my0 = (int)MathF.Floor(top + bw / 2), my1 = (int)MathF.Floor(bottom - bw / 2);
        char Stitch(int i, bool down) => border switch
        {
            0 => (i & 1) == 0 ? '/' : '\\',
            1 => (i & 1) == 0 ? 'x' : '•',
            _ => (i & 1) == 0 ? '◆' : '·',
        };
        for (int x = mx0; x <= mx1; x++)
            foreach (int y in new[] { my0, my1 })
            {
                bool corner = x == mx0 || x == mx1;
                v.C.Stamp(x, y, corner ? '◆' : Stitch(x - mx0, false), 0.92f * Fold(x + 0.5f), my, mp);
            }
        for (int y = my0 + 1; y < my1; y++)
            foreach (int x in new[] { mx0, mx1 })
                v.C.Stamp(x, y, Stitch(y - my0, true), 0.92f * Fold(x + 0.5f), my, mp);

        // The rod it hangs from, with its knobs, and the cords up to a nail.
        byte wood = v.Mat("tapestry-rod", new[] { " ", ".", "-", "=", "▬", "█" }, Edge.Contour, 4, bg: 0.8f);
        var (gy, gp) = v.T(Hue.Gold, 0.55f);
        void Rod(float y)
        {
            v.C.Paint((float x, float yy, ref Px p) =>
            {
                float dx = MathF.Abs(x - cx), dy = MathF.Abs(yy - y);
                bool bar = dx < hw + 2.5f && dy < 0.75f;
                bool knob = MathF.Abs(dx - (hw + 3.4f)) < 1.2f && dy < 1.1f;
                if (!bar && !knob) return;
                p.M = wood; p.L = knob ? 0.72f : 0.6f - dy * 0.25f; p.Y = gy; p.P = gp;
            }, cx - hw - 5, y - 2, cx + hw + 5, y + 2);
        }
        Rod(top - 0.6f);
        // Two cords up to a nail, stitched a glyph a row: painted, a line half a cell wide was lost.
        float nailY = top - h * 0.085f;
        for (int y = (int)MathF.Ceiling(nailY + 0.5f); y < (int)(top - 1.2f); y++)
        {
            float t = (y + 0.5f - nailY) / (top - 1.2f - nailY);
            v.C.Stamp((int)MathF.Floor(cx - hw * 0.7f * t), y, '/', 0.6f, gy, gp);
            v.C.Stamp((int)MathF.Floor(cx + hw * 0.7f * t), y, '\\', 0.6f, gy, gp);
        }
        v.C.Stamp((int)cx, (int)nailY, '•', 0.7f, gy, gp);

        // Its foot: a fringe, tassels at the points, or a second rod.
        if (foot == 2) Rod(bottom + 0.6f);
        else
        {
            byte thread = v.Mat("tapestry-fringe", new[] { " ", ".", ":", "¦", "|" }, Edge.None, 3, bg: 0.5f);
            var fr = v.C.Sub("tapestry-fringe");
            if (foot == 0)
                for (float x = cx - hw + 0.5f; x < cx + hw; x += 1f)
                {
                    float len = fr.R(3.0f, 4.6f);
                    v.C.Paint((float xx, float y, ref Px p) =>
                    {
                        if (MathF.Abs(xx - x) > 0.36f) return;
                        p.M = thread; p.L = 0.68f * (1 - (y - bottom) / len * 0.45f) * Fold(x); p.Y = my; p.P = mp;
                    }, x - 0.5f, bottom, x + 0.5f, bottom + len);
                }
            else
                for (int i = 0; i < points; i++)
                {
                    float x = cx - hw + (i + 0.5f) * 2 * hw / points, y = bottom + pointDepth;
                    v.C.Paint((float xx, float yy, ref Px p) =>
                    {
                        float dx = xx - x, dy = yy - y;
                        bool cordUp = MathF.Abs(dx) < 0.3f && dy < 1.2f;
                        bool knot = V.Len(dx, (dy - 1.4f) * 1.3f) < 0.7f;
                        bool skirt = dy > 1.8f && dy < 4.6f && MathF.Abs(dx) < 0.35f + (dy - 1.8f) * 0.32f;
                        if (!cordUp && !knot && !skirt) return;
                        p.M = thread; p.L = knot ? 0.75f : 0.55f; p.Y = my; p.P = mp;
                    }, x - 2.5f, y - 0.5f, x + 2.5f, y + 5);
                }
        }

        // The motif, woven in the middle of the panel.
        v.S = h * 0.26f;
        v.Inside = (x, y) => InPanel(x, y);
        v.BeginMotif();
        m.Motif(v);
        v.Inside = (x, y) => true;
        v.Halo(1.2f, 0.75f);

        string footName = foot switch { 0 => "a fringe", 1 => $"{points} points with tassels", _ => "a second rod" };
        string borderName = border switch { 0 => "a zigzag", 1 => "crosses and beads", _ => "lozenges" };
        return $"{dyes} dyes, a border of {borderName}, its foot {footName}";
    }
}
