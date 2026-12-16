#nullable disable
using System.Numerics;
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.PortraitArt;

/// <summary>
/// What a sitter is seen through, laid over everything: the opening of a painted arch on its columns,
/// a tondo, a quatrefoil, the margin of a page with its vine, a scroll with a legend. Moulded in stone
/// or in gilt; the figure behind it is cut by it as by a window.
/// </summary>
public enum Frame { None, PointedArch, RoundArch, Trefoil, Tondo, Quatrefoil, Border, Legend }

public static class Frames
{
    public static readonly string[] Gilt = { " ", ".", "·", ":", "∙", "=", "≡" };
    /// <summary>The frame's own surface: denser than the backdrop's, so it reads as the nearer thing.</summary>
    public static readonly string[] Leaf = { " ", ".", ":", "=", "≡", "▒", "▓" };
    public static readonly string[] Ashlar = { " ", ".", ":", ";", "▒", "▒", "▓" };

    public static Frame Pick(Rng r)
    {
        int k = r.I(0, 100);
        return k < 34 ? Frame.None : k < 48 ? Frame.PointedArch : k < 56 ? Frame.RoundArch : k < 63 ? Frame.Trefoil
             : k < 72 ? Frame.Tondo : k < 80 ? Frame.Quatrefoil : k < 90 ? Frame.Border : Frame.Legend;
    }

    public static string Name(Frame f) => f switch
    {
        Frame.PointedArch => "pointed arch", Frame.RoundArch => "round arch", Frame.Trefoil => "trefoil arch",
        Frame.Tondo => "tondo", Frame.Quatrefoil => "quatrefoil", Frame.Border => "vine border", Frame.Legend => "legend", _ => "",
    };

    /// <summary>Lays the frame over the canvas and clears the stamps it covers. (hx, hy) is the head, hr its size, in cells.</summary>
    public static void Draw(Canvas c, Frame kind, Rng r, float hx, float hy, float hr, Hue hue)
    {
        if (kind == Frame.None) return;
        if (kind == Frame.Border) { Border(c, r, hue); return; }
        if (kind == Frame.Legend) { Legend(c, r, hue); return; }

        float W = c.W, H = c.H, k = W / 80f, cx = W / 2f;
        bool gilt = r.Chance(0.45f);
        byte mat = gilt ? c.Mat("frame-gilt", Leaf, Edge.None, 12, bg: 0.85f) : c.Mat("frame-stone", Ashlar, Edge.None, 12, bg: 0.85f);
        float course = r.R(2.8f, 3.6f) * k, block = course * r.R(1.6f, 2.2f);
        var (fy, fp) = gilt ? (0.85f, 0f) : Look.T(hue, 0.25f);
        var n = c.N;

        // The opening as a signed distance in cells, negative inside.
        Func<float, float, float> sd;
        Vector2[] ornaments = Array.Empty<Vector2>();
        float ornR = 0;
        switch (kind)
        {
            case Frame.Tondo:
            {
                float R = MathF.Min(W, H) * r.R(0.44f, 0.48f), cy = H * 0.5f;
                sd = (x, y) => MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - R;
                ornaments = new[] { new Vector2(3.5f * k, 3.5f * k), new Vector2(W - 3.5f * k, 3.5f * k), new Vector2(3.5f * k, H - 3.5f * k), new Vector2(W - 3.5f * k, H - 3.5f * k) };
                ornR = 2.2f * k;
                break;
            }
            case Frame.Quatrefoil:
            {
                float a = W * r.R(0.17f, 0.2f), rr = W * r.R(0.25f, 0.27f), cy = H * 0.5f;
                var lobes = new[] { new Vector2(cx - a, cy), new Vector2(cx + a, cy), new Vector2(cx, cy - a), new Vector2(cx, cy + a) };
                sd = (x, y) =>
                {
                    float d = float.MaxValue;
                    foreach (var l in lobes) d = MathF.Min(d, MathF.Sqrt((x - l.X) * (x - l.X) + (y - l.Y) * (y - l.Y)) - rr);
                    return d;
                };
                ornaments = new[] { new Vector2(cx - a - rr * 0.55f, cy - a - rr * 0.55f), new Vector2(cx + a + rr * 0.55f, cy - a - rr * 0.55f),
                                    new Vector2(cx - a - rr * 0.55f, cy + a + rr * 0.55f), new Vector2(cx + a + rr * 0.55f, cy + a + rr * 0.55f) };
                ornR = 2.4f * k;
                break;
            }
            default:
            {
                // An arch on two jambs, each with its capital where the arch springs.
                float halfw = W * r.R(0.35f, 0.41f);
                float spring = hy - hr * r.R(0.05f, 0.3f);
                float R = kind == Frame.PointedArch ? halfw * r.R(1.25f, 1.7f) : halfw;
                float rise = kind == Frame.PointedArch ? MathF.Sqrt(R * R - (R - halfw) * (R - halfw)) : kind == Frame.Trefoil ? halfw * 1.05f : R;
                spring = MathF.Max(MathF.Min(spring, H * 0.62f), 2.5f * k + rise);
                float capH = 2.2f * k, capW = 1.4f * k;
                float sp = spring;
                sd = (x, y) =>
                {
                    float side = MathF.Abs(x - cx) - halfw;
                    if (y >= sp)
                    {
                        if (y < sp + capH) return MathF.Abs(x - cx) - (halfw - capW);
                        if (y < sp + capH + 0.5f * k) return MathF.Abs(x - cx) - (halfw - capW * 0.4f);
                        return side;
                    }
                    switch (kind)
                    {
                        case Frame.PointedArch:
                        {
                            float dl = MathF.Sqrt((x - (cx + R - halfw)) * (x - (cx + R - halfw)) + (y - sp) * (y - sp)) - R;
                            float dr = MathF.Sqrt((x - (cx - R + halfw)) * (x - (cx - R + halfw)) + (y - sp) * (y - sp)) - R;
                            return MathF.Max(MathF.Max(dl, dr), side);
                        }
                        case Frame.Trefoil:
                        {
                            float rs = halfw * 0.5f, rc = halfw * 0.56f;
                            float d1 = MathF.Sqrt((x - (cx - rs)) * (x - (cx - rs)) + (y - sp) * (y - sp)) - rs;
                            float d2 = MathF.Sqrt((x - (cx + rs)) * (x - (cx + rs)) + (y - sp) * (y - sp)) - rs;
                            float d0 = MathF.Sqrt((x - cx) * (x - cx) + (y - (sp - rc * 0.85f)) * (y - (sp - rc * 0.85f))) - rc;
                            return MathF.Max(MathF.Min(MathF.Min(d1, d2), d0), side);
                        }
                        default:
                            return MathF.Max(MathF.Sqrt((x - cx) * (x - cx) + (y - sp) * (y - sp)) - R, side);
                    }
                };
                // An oculus in each spandrel, where there is room.
                float apex = sp - rise;
                var cand = new[] { new Vector2(cx - halfw - 0.2f * (W / 2 - halfw), (apex + sp) * 0.5f - 1.5f * k), new Vector2(cx + halfw + 0.2f * (W / 2 - halfw), (apex + sp) * 0.5f - 1.5f * k) };
                ornR = MathF.Min(2.6f * k, (sp - apex) * 0.3f);
                ornaments = cand.Where(o => sd(o.X, o.Y) > ornR + 1.2f * k && o.Y > ornR + 0.5f).ToArray();
                break;
            }
        }

        var light = Vector2.Normalize(new Vector2(-0.6f, -0.8f));
        float diaper = r.R(2.6f, 3.6f) * k;
        c.Paint((float x, float y, ref Px p) =>
        {
            float d = sd(x, y);
            if (d < -0.45f * k) return;
            if (d <= 0)
            {
                // The fillet that runs round the opening, on the picture's side.
                p.M = mat; p.L = gilt ? 0.8f : 0.66f; p.Y = fy; p.P = fp;
                return;
            }
            // The moulding: a dark hollow, a lit roll, then the flat of the frame.
            float e = 0.25f;
            float gx = sd(x + e, y) - sd(x - e, y), gy = sd(x, y + e) - sd(x, y - e);
            var nrm = new Vector2(gx, gy);
            float lit = nrm.LengthSquared() > 1e-6f ? Vector2.Dot(Vector2.Normalize(nrm), light) : 0;
            float L;
            float u = d / k;
            if (u < 0.6f) L = 0.08f;
            else if (u < 2.4f) { float t = (u - 0.6f) / 1.8f; L = (0.3f + 0.45f * MathF.Sin(t * MathF.PI)) * (0.75f + 0.45f * lit); }
            else if (u < 2.9f) L = 0.1f;
            else
            {
                float tex = gilt ? 0.85f + 0.3f * n.Fbm(x * 0.6f, y * 0.6f, 2) : 0.65f + 0.6f * n.Fbm(x * 0.35f + 4, y * 0.35f, 3);
                L = (gilt ? 0.5f : 0.4f) * tex;
                if (gilt)
                {
                    // Tooled: a diaper of incised lines and a punch at each crossing.
                    float a1 = (x + y) / diaper, a2 = (x - y) / diaper;
                    float f1 = MathF.Abs(a1 - MathF.Round(a1)), f2 = MathF.Abs(a2 - MathF.Round(a2));
                    if (f1 < 0.07f || f2 < 0.07f) L *= 0.55f;
                    if (f1 < 0.16f && f2 < 0.16f) L *= 0.4f;
                }
                else
                {
                    // Coursed blocks, every other course set over by half a block, and a crack here and there.
                    float row = MathF.Floor(y / course), fyc = y / course - row;
                    float bx = (x + (row % 2 == 0 ? 0 : block * 0.5f)) / block, fbx = bx - MathF.Floor(bx);
                    if (fyc < 0.14f || fbx < 0.07f) L *= 0.3f;
                    else L *= 0.85f + 0.3f * Noise.Hash((int)MathF.Floor(bx), (int)row, 41) / (float)uint.MaxValue;
                    if (n.Ridged(x * 0.3f, y * 0.3f, 3) > 0.84f) L *= 0.5f;
                }
                foreach (var o in ornaments)
                {
                    float od = Vector2.Distance(new Vector2(x, y), o);
                    if (od < ornR)
                    {
                        float t = od / ornR;
                        L = t > 0.78f ? (gilt ? 0.8f : 0.62f) : t > 0.62f ? 0.07f : 0.06f + 0.14f * MathF.Abs(MathF.Sin(MathF.Atan2(y - o.Y, x - o.X) * 2)) * (t < 0.35f ? 2.5f : 1);
                    }
                }
            }
            p.M = mat; p.L = L; p.Y = fy; p.P = fp;
        });
        ClearStamps(c, (x, y) => sd(x, y) > -0.2f * k);
    }

    static void ClearStamps(Canvas c, Func<float, float, bool> covered)
    {
        for (int cy = 0; cy < c.H; cy++)
            for (int cx = 0; cx < c.W; cx++)
                if (covered(cx + 0.5f, cy + 0.5f)) c.Stamps[cy * c.W + cx] = default;
    }

    /// <summary>
    /// The margin of a page, drawn in glyphs since a painted vine is finer than a cell: a dark band
    /// between two gilt fillets, a stem winding along it in rounded rules with a leaf in each loop and
    /// a berry in the other, a boss with a rosette or a cross at each corner.
    /// </summary>
    static void Border(Canvas c, Rng r, Hue hue)
    {
        int W = c.W, H = c.H;
        float k = W / 80f;
        int M = Math.Max(4, (int)MathF.Round(r.R(4.6f, 6.2f) * k));
        int L = r.I(2, 4);                                                    // half the stem's period, in cells
        byte mat = c.Mat("border", Leaf, Edge.None, 12, bg: 0.9f);
        var groundHue = hue == Hue.Gold || hue == Hue.Grey ? Hue.Purple : hue;
        var (gy, gp) = Look.T(groundHue, 0.85f);
        int E(int x, int y) => Math.Min(Math.Min(x, W - 1 - x), Math.Min(y, H - 1 - y));
        c.Paint((float x, float y, ref Px p) =>
        {
            int cx = (int)x, cy = (int)y;
            int e = E(cx, cy);
            if (e >= M) return;
            p.M = mat;
            bool corner = Math.Min(cx, W - 1 - cx) < M && Math.Min(cy, H - 1 - cy) < M;
            if (e == 0) { p.L = 0.04f; p.Y = gy; p.P = gp; return; }
            if (e == 1 || e == M - 1) { p.L = e == 1 ? 0.36f : 0.46f; p.Y = 0.9f; p.P = 0; return; }
            if (corner)
            {
                // The boss: gilt, with a dark ring round the rosette at its heart.
                float qx = (cx < M ? x : W - x) - M / 2f, qy = (cy < M ? y : H - y) - M / 2f;
                float rr = MathF.Sqrt(qx * qx + qy * qy) / (M * 0.5f);
                p.L = rr < 0.5f ? 0.1f : rr < 0.62f ? 0.55f : 0.42f; p.Y = 0.9f; p.P = 0;
                return;
            }
            p.L = 0.13f + 0.08f * c.N.Fbm(x * 0.4f, y * 0.4f, 2); p.Y = gy; p.P = gp;
        });
        ClearStamps(c, (x, y) => E((int)x, (int)y) < M);

        // The stem: a meander over two rows (columns down the sides), its turns in rounded rules.
        int r0 = (M - 1) / 2, r1 = r0 + 1;                                    // the two rows of the band it runs in
        char leafA = '❧', leafB = '☙', berry = r.Pick('∘', '•', '◦');
        float vL = 1f, vY = 0.9f;
        void Run(int len, Action<int, int, char, float, float, float> put, bool vertical)
        {
            for (int t = 0; t < len; t++)
            {
                int ph = (t + 1) % (2 * L);
                char a = ' ', b = ' ';
                if (ph < L - 1) a = vertical ? '│' : '─';
                if (ph == L - 1) { a = vertical ? '╰' : '╮'; b = vertical ? '╮' : '╰'; }
                else if (ph >= L && ph < 2 * L - 1) b = vertical ? '│' : '─';
                else if (ph == 2 * L - 1) { b = '╯'; a = '╭'; }
                if (a != ' ') put(t, 0, a, vL, vY, 0);
                if (b != ' ') put(t, 1, b, vL, vY, 0);
                // A leaf springs into the loop the stem leaves open, a berry hangs in the other.
                if (ph == L + (L - 1) / 2 && a == ' ') put(t, 0, (t / (2 * L)) % 2 == 0 ? leafA : leafB, 0.95f, 0.85f, 0);
                if (ph == (L - 1) / 2 && b == ' ') put(t, 1, berry, 0.9f, 0, 0.85f);
            }
        }
        int lenH = W - 2 * M, lenV = H - 2 * M;
        Run(lenH, (t, side, ch, l, y, pp) => c.Stamp(M + t, side == 0 ? r0 : r1, ch, l, y, pp), false);
        Run(lenH, (t, side, ch, l, y, pp) => c.Stamp(M + t, H - 1 - (side == 0 ? r1 : r0), ch, l, y, pp), false);
        Run(lenV, (t, side, ch, l, y, pp) => c.Stamp(side == 0 ? r0 : r1, M + t, ch, l, y, pp), true);
        Run(lenV, (t, side, ch, l, y, pp) => c.Stamp(W - 1 - (side == 0 ? r1 : r0), M + t, ch, l, y, pp), true);
        char boss = r.Pick('✠', '❖', '❋', '✥');
        foreach (var (bx, by) in new[] { (M / 2, M / 2), (W - 1 - M / 2, M / 2), (M / 2, H - 1 - M / 2), (W - 1 - M / 2, H - 1 - M / 2) })
            c.Stamp(bx, by, boss, 0.95f, 0.9f, 0);
    }

    static readonly string[] Syllables =
        { "AN", "EL", "OR", "IS", "VM", "AR", "ON", "IVS", "AE", "RA", "MO", "TE", "CI", "DO", "VA", "LI", "SE", "NOX", "TRA", "QVE", "PER", "OB", "SA", "VEL" };

    /// <summary>A scroll across the foot of the picture, dark, its legend in gilt capitals.</summary>
    static void Legend(Canvas c, Rng r, Hue hue)
    {
        float W = c.W, H = c.H, k = W / 80f;
        float mx = r.R(4f, 7f) * k, bh = r.R(4.2f, 5.4f) * k, by0 = H - bh - r.R(1.5f, 3.5f) * k;
        byte mat = c.Mat("scroll", Leaf, Edge.None, 13, bg: 0.9f);
        var (gy, gp) = Look.T(hue == Hue.Gold ? Hue.Purple : hue == Hue.Grey ? Hue.Grey : hue, 0.7f);
        float wave = r.R(0.5f, 1.2f) * k, wf = r.R(0.08f, 0.14f) / k;
        float rollR = bh * 0.55f;
        Func<float, float> mid = x => by0 + bh / 2 + wave * MathF.Sin(x * wf);
        c.Paint((float x, float y, ref Px p) =>
        {
            float cy = mid(x);
            float dy = MathF.Abs(y - cy);
            // The rolled ends.
            for (int sd = -1; sd <= 1; sd += 2)
            {
                float ex = sd < 0 ? mx : W - mx;
                float d = MathF.Sqrt((x - ex) * (x - ex) + (y - mid(ex)) * (y - mid(ex)));
                if (d < rollR)
                {
                    float t = d / rollR;
                    p.M = mat; p.Y = 0.9f; p.P = 0;
                    p.L = t > 0.82f ? 0.7f : MathF.Abs(MathF.Sin(t * 9 + MathF.Atan2(y - mid(ex), x - ex))) < 0.3f ? 0.6f : 0.12f;
                    return;
                }
            }
            if (x < mx || x > W - mx || dy > bh / 2) return;
            p.M = mat;
            if (dy > bh / 2 - 1.0f * k) { p.L = 0.72f; p.Y = 0.9f; p.P = 0; return; }
            p.L = 0.1f + 0.06f * c.N.Fbm(x * 0.5f, y * 0.5f, 2); p.Y = gy; p.P = gp;
        });
        // Clear what was stamped under it, then write the legend.
        for (int cy = 0; cy < c.H; cy++)
            for (int cx = 0; cx < c.W; cx++)
                if (MathF.Abs(cy + 0.5f - mid(cx + 0.5f)) < bh / 2 + 0.5f && cx + 0.5f > mx - rollR && cx + 0.5f < W - mx + rollR)
                    c.Stamps[cy * c.W + cx] = default;
        int room = (int)(W - 2 * mx - 4 * k) - 4;
        var words = new List<string>();
        int used = 0;
        while (true)
        {
            string w = "";
            int syl = r.I(2, 4);
            for (int q = 0; q < syl; q++) w += Syllables[r.I(0, Syllables.Length)];
            int add = w.Length + (words.Count > 0 ? 3 : 0);
            if (used + add > room || words.Count >= 4) break;
            words.Add(w); used += add;
        }
        if (words.Count == 0) words.Add("ORA");
        string text = "❧ " + string.Join(" · ", words) + " ☙";
        int x0 = (int)(W / 2 - text.Length / 2f);
        for (int q = 0; q < text.Length; q++)
        {
            int x = x0 + q;
            int y = (int)MathF.Floor(mid(W / 2));
            if (text[q] != ' ') c.Stamp(x, y, text[q], 0.95f, 0.9f, 0);
        }
    }
}
