#nullable disable
using System;

namespace Cathedral.Game.AreaArt;

/// <summary>
/// What stands in one of the rows, at a point of it: <paramref name="s"/> how far along the row (1 at
/// the picture's foot, growing to the horizon, so marks spaced in s close up with distance as things
/// spaced along a real row do), <paramref name="v"/> how high (0 on the ground, 1 at the row's height)
/// and <paramref name="d"/> the depth there (0 at the horizon, 1 at the foot). Paint the pixel and
/// answer true, or answer false where the row is open and what stands behind it shows through.
/// </summary>
public delegate bool RowPaint(int row, float s, float v, float d, ref Px p);

/// <summary>
/// Rows of things standing up off the ground and running to the vanishing point: vines on their wires,
/// bean poles, hedged beds, a row of cabbages. Each row is a vertical plane in the picture's
/// perspective, so it is seen edge-on down the middle and opens out to the sides, the nearest rows in
/// front of the far ones, a lane left down the middle for the eye. Where the crop field's rows are
/// stripes laid on the ground, these stand on it.
/// </summary>
public static class StandingRows
{
    /// <summary>
    /// <paramref name="n"/> rows either side of the middle lane, <paramref name="gap"/> the distance
    /// between rows at the picture's foot as a fraction of its width, <paramref name="height"/> their
    /// height in the land's units (as a tree's or a fence's).
    /// </summary>
    public static void Paint(Land l, int n, float gap, float height, RowPaint paint, float lane = 0.5f, Func<float, float, bool> where = null)
    {
        float vx = l.Vx, hz = l.Horizon, depth = MathF.Max(1, l.H - hz);
        int total = n * 2;
        var foot = new float[total];
        var index = new int[total];
        for (int i = 0; i < n; i++)
        {
            float off = (i + lane) * gap * l.W;
            foot[i * 2] = vx - off; index[i * 2] = -(i + 1);
            foot[i * 2 + 1] = vx + off; index[i * 2 + 1] = i + 1;
        }
        var (fl, fy, fp) = l.Far(1f);
        l.C.Paint((float px, float py, ref Px p) =>
        {
            if (py <= hz + 0.3f || (where != null && !where(px, py))) return;
            float dx = px - vx;
            if (MathF.Abs(dx) < 0.05f) return;
            // Nearest first: on one side of the middle, the rows nearer the middle meet this column
            // nearer the foot, so they are walked from the middle out.
            for (int i = 0; i < n; i++)
            {
                int k = i * 2 + (dx > 0 ? 1 : 0);
                float y0 = hz + dx / (foot[k] - vx) * depth;     // where this row's plane meets the ground under px
                if (y0 <= hz + 0.3f || y0 > l.H + depth) continue;
                float d0 = (y0 - hz) / depth;
                float h = height * l.Scale(MathF.Min(d0, 1.2f));
                float v = (y0 - py) / h;
                if (v < 0 || v > 1.05f) continue;
                float s = 1 / d0;
                if (!paint(index[k], s, v, d0, ref p)) continue;
                float haze = MathF.Pow(1 - MathF.Min(1, d0), 4) * 0.45f;
                p.L += (fl * 0.8f - p.L) * haze; p.Y += (fy - p.Y) * haze; p.P += (fp - p.P) * haze;
                return;
            }
        }, 0, hz - height * l.Scale(0) - 1, l.W, l.H);
    }

    /// <summary>
    /// Rows across the view instead, one behind another to the horizon, as beds are seen from the end
    /// of a garden: <paramref name="dz"/> the distance from one row to the next in units of the
    /// distance to the picture's foot, <paramref name="paint"/> given for <c>s</c> the distance across
    /// from the middle in fractions of the picture's width at the foot (so marks spaced in it close up
    /// with distance). Nearest rows first; a row that answers false lets the one behind show.
    /// </summary>
    public static void Across(Land l, float dz, float height, RowPaint paint, Func<float, float, bool> where = null)
    {
        float vx = l.Vx, hz = l.Horizon, depth = MathF.Max(1, l.H - hz);
        int rows = Math.Min(80, (int)(13 / dz));
        var (fl, fy, fp) = l.Far(1f);
        l.C.Paint((float px, float py, ref Px p) =>
        {
            if (py <= hz + 0.2f || (where != null && !where(px, py))) return;
            for (int i = 0; i < rows; i++)
            {
                float d0 = 1 / (0.92f + i * dz);
                float y0 = hz + d0 * depth;
                if (y0 < py) return;                                   // every row from here on stands behind
                float h = height * l.Scale(d0);
                float v = (y0 - py) / h;
                if (v > 1.05f) continue;
                float sx = (px - vx) / (d0 * l.W);
                if (!paint(i, sx, v, d0, ref p)) continue;
                float haze = MathF.Pow(1 - MathF.Min(1, d0), 4) * 0.45f;
                p.L += (fl * 0.8f - p.L) * haze; p.Y += (fy - p.Y) * haze; p.P += (fp - p.P) * haze;
                return;
            }
        }, 0, hz - height * l.Scale(0) - 1, l.W, l.H);
    }

    static float Frac(float x) => x - MathF.Floor(x);

    /// <summary>Vines trained on wires between posts: the leaf a ragged band along the wire, the
    /// stocks under it, bunches hanging, a post every so often.</summary>
    public static void Vines(Land l, int n, float gap, float height = 3.2f, bool grapes = true)
    {
        var C = l.C; var N = l.N;
        byte leaf = C.Mat($"vine leaf{C.Mats.Count}", Ramps.Vine, Edge.Contour, 9, bg: 1.3f);
        byte wood = C.Mat($"vine wood{C.Mats.Count}", Ramps.Bark, Edge.Contour, 10);
        byte fruit = C.Mat($"grapes{C.Mats.Count}", new[] { " ", ".", "o", "●", "●" }, Edge.None, 11);
        float lk = 0.35f + 0.65f * l.Li.K, o = l.R.R(0, 300);
        float sun = l.Sun.x > -50 ? (l.Sun.x > l.Vx ? 1 : -1) : 1;
        var (ly, lp) = l.Li.Tint(0.35f, 0.1f);
        Paint(l, n, gap, height, (int row, float s, float v, float d, ref Px p) =>
        {
            float post = Frac(s * 0.9f + row * 0.31f);
            if (post < 0.05f && v < 1.02f) { p.M = wood; p.L = (0.45f + 0.25f * (post / 0.05f)) * lk + 0.03f; p.Y = 0.4f; p.P = lp; return true; }
            float top = 0.95f - 0.12f * N.Fbm(o + row * 5.3f + s * 3.1f, 1, 2);
            float bot = 0.38f + 0.18f * N.Fbm(o + row * 2.9f + s * 4.3f, 2, 2);
            float leafN = N.Fbm(o + row * 7.1f + s * 9f, v * 4f, 2);
            if (v > bot && v < top && leafN > 0.3f)
            {
                // A bunch hanging under the leaf, dark and purple.
                if (grapes && v < bot + 0.16f && N.H((int)(s * 5 + row * 13), row) > 0.6f && Frac(s * 5f) < 0.45f)
                { p.M = fruit; p.L = 0.35f * lk + 0.05f; p.Y = 0.05f; p.P = 0.75f; return true; }
                float lit = 0.5f + 0.5f * (leafN - 0.3f) / 0.7f;
                float side = row * sun > 0 ? 1.0f : 0.7f;
                p.M = leaf; p.L = (0.25f + 0.55f * lit) * side * lk + 0.03f; p.Y = ly; p.P = lp; return true;
            }
            if (MathF.Abs(v - 0.82f) < 0.025f) { p.M = wood; p.L = 0.3f * lk; p.Y = 0.2f; p.P = lp; return true; }   // the wire
            float stock = Frac(s * 3.2f + row * 0.17f);
            if (stock < 0.08f && v < bot + 0.05f) { p.M = wood; p.L = (0.2f + 0.2f * v) * lk + 0.03f; p.Y = 0.3f; p.P = lp; return true; }
            return false;
        });
    }

    /// <summary>
    /// Beds of a garden, a plant to a row: cabbages in heads, beans up their poles, leeks and onions
    /// in stiff green stalks, flowers in a bushy line pricked with light. <paramref name="plants"/>
    /// says which, row by row from the middle out (it repeats).
    /// </summary>
    public static void Beds(Land l, int n, float gap, Plant[] plants, float height = 4.5f, bool across = false, float lane = 0f)
    {
        var C = l.C; var N = l.N;
        byte leaf = C.Mat($"bed leaf{C.Mats.Count}", Ramps.Leafy, Edge.Contour, 9, bg: 1.3f);
        byte stalk = C.Mat($"bed stalk{C.Mats.Count}", Ramps.Shoots, Edge.Contour, 9, bg: 1.3f);
        byte pole = C.Mat($"bed pole{C.Mats.Count}", Ramps.Bark, Edge.Contour, 10);
        byte bloom = C.Mat($"bloom{C.Mats.Count}", new[] { " ", "·", "*", "✿", "✿" }, Edge.None, 11);
        float lk = (0.35f + 0.65f * l.Li.K) * 1.25f, o = l.R.R(0, 300);
        var (ly, lp) = l.Li.Tint(0.3f, 0.1f);
        var (by, bp) = l.Li.Tint(0.95f, 0.05f);
        RowPaint bed = (int row, float s, float v, float d, ref Px p) =>
        {
            if (across && MathF.Abs(s) < lane) return false;
            var kind = across ? plants[(row / 2) % plants.Length] : plants[((Math.Abs(row) - 1) % plants.Length + plants.Length) % plants.Length];
            float k = across ? MathF.Abs(s) * 10f : s;
            switch (kind)
            {
                case Plant.Cabbage:
                {
                    // Round heads, one after another, lit on top.
                    float c = Frac(k * 2.6f + row * 0.4f);
                    float r = 0.2f + 0.05f * N.H((int)(k * 2.6f), row);
                    float cx = (c - 0.5f) * 2, cy = (v - r * 0.9f) / r;
                    if (cx * cx * 0.9f + cy * cy > 1 || v > r * 1.9f) return false;
                    float lit = Math.Clamp(1 - cy, 0, 2) * 0.5f;
                    float vein = MathF.Abs(MathF.Sin(cx * 6 + cy * 2)) < 0.3f ? 0.7f : 1f;
                    p.M = leaf; p.L = (0.25f + 0.5f * lit) * vein * lk + 0.03f; p.Y = ly; p.P = lp; return true;
                }
                case Plant.Beans:
                {
                    // Poles leaning in pairs to a ridge, the vines up them, leaf heavy at the top.
                    float c = Frac(k * 1.8f + row * 0.21f);
                    float lean = (v - 0.5f) * 0.12f;
                    bool isPole = MathF.Abs(c - 0.5f - lean) < 0.05f || MathF.Abs(c - 0.5f + lean) < 0.05f;
                    float leafN = N.Fbm(o + row * 3.3f + k * 7, v * 5, 2);
                    if (v < 0.95f && leafN > 0.45f + 0.25f * (1 - v) && MathF.Abs(c - 0.5f) < 0.35f)
                    { p.M = leaf; p.L = (0.2f + 0.6f * (leafN - 0.45f) * 2) * lk + 0.03f; p.Y = ly; p.P = lp; return true; }
                    if (isPole && v < 1) { p.M = pole; p.L = 0.42f * lk + 0.03f; p.Y = 0.35f; p.P = lp; return true; }
                    return false;
                }
                case Plant.Leeks:
                {
                    // Stiff stalks fanning into leaves at the top.
                    float c = Frac(k * 7f + row * 0.13f);
                    float hh = 0.42f + 0.1f * N.H((int)(k * 7), row * 3);
                    if (v > hh) return false;
                    float w = 0.12f + 0.25f * MathF.Max(0, v - hh * 0.55f) / hh;
                    if (MathF.Abs(c - 0.5f) > w) return false;
                    p.M = stalk; p.L = (0.3f + 0.5f * (v / hh)) * lk + 0.03f; p.Y = ly; p.P = lp; return true;
                }
                default:
                {
                    // A bushy line of flowers, the heads pricked out bright against the leaf.
                    float top = 0.5f + 0.15f * N.Fbm(o + row * 4.1f + k * 3, 1, 2);
                    float leafN = N.Fbm(o + row * 5.7f + k * 9, v * 4, 2);
                    if (v > top || leafN < 0.32f) return false;
                    bool head = v > top - 0.18f && N.H((int)(k * 11 + row * 7), (int)(v * 8)) > 0.62f;
                    if (head) { p.M = bloom; p.L = 0.85f * lk + 0.1f; p.Y = row % 2 == 0 ? by : 0.2f; p.P = row % 2 == 0 ? bp : 0.6f; return true; }
                    p.M = leaf; p.L = (0.2f + 0.45f * leafN) * lk + 0.03f; p.Y = ly; p.P = lp; return true;
                }
            }
        };
        if (across) Across(l, gap, height, bed); else Paint(l, n, gap, height, bed);
    }
}

public enum Plant { Cabbage, Beans, Leeks, Flowers }
