#nullable disable
using System.Numerics;
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.PortraitArt;

/// <summary>
/// What a sitter is seen through: the opening of a painted arch on its columns, a tondo, a quatrefoil, a
/// lozenge, a beaded oval, the margin of a page with its vine, a scroll with a legend, the bowl of a great
/// initial, a page torn or burnt at its edge, a briar of thorns, a stone parapet across the foot. Moulded in
/// stone or in gilt, and always behind the sitter (<see cref="Frames.Behind"/>): a frame laid over the figure
/// cut the head and the shoulders, and on a close shot the face itself, as a window would.
/// </summary>
public enum Frame { None, PointedArch, RoundArch, Trefoil, Tondo, Quatrefoil, Border, Legend, Lozenge, Oval, Initial, Torn, Thorns, Parapet }

public static class Frames
{
    public static readonly string[] Gilt = { " ", ".", "·", ":", "∙", "=", "≡" };
    /// <summary>The frame's own surface: denser than the backdrop's, so it reads as the nearer thing.</summary>
    public static readonly string[] Leaf = { " ", ".", ":", "=", "≡", "▒", "▓" };
    public static readonly string[] Ashlar = { " ", ".", ":", ";", "▒", "▒", "▓" };

    static readonly (Frame f, int w)[] Weights =
    {
        (Frame.None, 20), (Frame.PointedArch, 8), (Frame.RoundArch, 6), (Frame.Trefoil, 5), (Frame.Tondo, 7), (Frame.Quatrefoil, 6),
        (Frame.Border, 8), (Frame.Legend, 6), (Frame.Lozenge, 5), (Frame.Oval, 6), (Frame.Initial, 6), (Frame.Torn, 6),
        (Frame.Thorns, 5), (Frame.Parapet, 6),
    };

    /// <summary>One draw from the stream, whatever the table holds, so the draws after it stay where they were.</summary>
    public static Frame Pick(Rng r)
    {
        int k = r.I(0, Weights.Sum(w => w.w));
        foreach (var (f, w) in Weights) { if (k < w) return f; k -= w; }
        return Frame.None;
    }

    public static string Name(Frame f) => f switch
    {
        Frame.PointedArch => "pointed arch", Frame.RoundArch => "round arch", Frame.Trefoil => "trefoil arch",
        Frame.Tondo => "tondo", Frame.Quatrefoil => "quatrefoil", Frame.Border => "vine border", Frame.Legend => "legend",
        Frame.Lozenge => "lozenge", Frame.Oval => "beaded oval", Frame.Initial => "historiated initial", Frame.Torn => "torn page",
        Frame.Thorns => "briar of thorns", Frame.Parapet => "parapet", _ => "",
    };

    /// <summary>How far a frame sinks once drawn: its light, and its gilt and its colour, by these shares. A frame drawn at
    /// the light it was made with was the brightest thing in the picture after the eyes, a saturated purple band round
    /// some heads; it is the room the sitter is seen in, and stays under them.</summary>
    public const float Dim = 0.88f, Mute = 0.7f, GlyphDim = 0.88f;

    /// <summary>
    /// Draws a frame (<paramref name="draw"/>) behind the figure and lets it sink. Whatever the frame painted over a pixel
    /// of the figure, and whatever it stamped or cleared in a cell the figure fills, is put back as it was: the figure
    /// stands in front of every frame, its hair and what it holds included. <paramref name="ground"/> is the stamps as the
    /// backdrop left them, which tells the figure's stamps (a strand of hair over the ground, a glint) from the ground's:
    /// the figure's are kept wherever they stand, the ground's go where the frame covers them. Then every pixel and
    /// stamp of the frame's own is darkened and muted (<see cref="Dim"/>, <see cref="Mute"/>, <see cref="GlyphDim"/>).
    /// </summary>
    public static string Behind(Canvas c, Func<int, bool> figure, StampCell[] ground, Func<string> draw)
    {
        int S = Canvas.S, mats = c.Mats.Count;
        var px = (Px[])c.Px.Clone();
        var before = (StampCell[])c.Stamps.Clone();
        string name = draw();
        for (int i = 0; i < c.Px.Length; i++)
        {
            if (figure(i)) { c.Px[i] = px[i]; continue; }
            ref Px p = ref c.Px[i];
            if (p.M >= mats) { p.L *= Dim; p.Y *= Mute; p.P *= Mute; }
        }
        for (int cy = 0; cy < c.H; cy++)
            for (int cx = 0; cx < c.W; cx++)
            {
                int ci = cy * c.W + cx, cover = 0;
                for (int j = 0; j < S; j++)
                    for (int k = 0; k < S; k++)
                        if (figure((cy * S + j) * c.PW + cx * S + k)) cover++;
                bool figures = before[ci].On && !Same(before[ci], ground[ci]);
                if (figures || 2 * cover >= S * S) { c.Stamps[ci] = before[ci]; continue; }
                ref StampCell st = ref c.Stamps[ci];
                if (st.On && !Same(st, before[ci])) { st.L *= GlyphDim; st.Y *= Mute; st.P *= Mute; }
            }
        return name;
    }

    /// <summary>Whether two stamps are the same glyph in the same light.</summary>
    public static bool Same(StampCell a, StampCell b) => a.On == b.On && a.Ch == b.Ch && a.Lit == b.Lit && a.Mat == b.Mat && a.L == b.L && a.Y == b.Y && a.P == b.P;

    /// <summary>Paints the frame on the canvas and clears the stamps it covers (<see cref="Behind"/> then gives the figure
    /// back). (hx, hy) is the head, hr its size, in cells; years is the sitter's age, for an inscription. Returns what was
    /// drawn, for the caption.</summary>
    public static string Draw(Canvas c, Frame kind, Rng r, float hx, float hy, float hr, Hue hue, int years = 0)
    {
        switch (kind)
        {
            case Frame.None: return "";
            case Frame.Border: Border(c, r, hue); return Name(kind);
            case Frame.Legend: Legend(c, r, hue); return Name(kind);
            case Frame.Initial: return Initial(c, r, hue);
            case Frame.Torn: return Torn(c, r, hue);
            case Frame.Thorns: Thorns(c, r, hue); return Name(kind);
            case Frame.Parapet: return Parapet(c, r, hue, years);
        }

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
        // A beaded roll: pearls round the opening, counted by the angle about its centre.
        bool beads = false; Vector2 bc = default, bAxes = Vector2.One; int nb = 0;
        var corners = new[] { new Vector2(3.5f * k, 3.5f * k), new Vector2(W - 3.5f * k, 3.5f * k), new Vector2(3.5f * k, H - 3.5f * k), new Vector2(W - 3.5f * k, H - 3.5f * k) };
        switch (kind)
        {
            case Frame.Tondo:
            {
                float R = MathF.Min(W, H) * r.R(0.44f, 0.48f), cy = H * 0.5f;
                sd = (x, y) => MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - R;
                ornaments = corners;
                ornR = 2.2f * k;
                if (r.Chance(0.4f)) { beads = true; bc = new Vector2(cx, cy); bAxes = new Vector2(R, R); nb = (int)MathF.Round(2 * MathF.PI * R / (1.7f * k)); }
                break;
            }
            case Frame.Lozenge:
            {
                // A diamond standing on its point, its four corners filled with the frame and an oculus each.
                float a = W * r.R(0.43f, 0.48f), b = H * r.R(0.48f, 0.53f), cy = H * 0.5f, len = MathF.Sqrt(a * a + b * b);
                sd = (x, y) => (MathF.Abs(x - cx) * b + MathF.Abs(y - cy) * a - a * b) / len;
                ornaments = new[] { new Vector2(W * 0.13f, H * 0.13f), new Vector2(W * 0.87f, H * 0.13f), new Vector2(W * 0.13f, H * 0.87f), new Vector2(W * 0.87f, H * 0.87f) };
                ornR = 3f * k;
                break;
            }
            case Frame.Oval:
            {
                // An upright oval, its roll set with pearls.
                float a = W * r.R(0.36f, 0.41f), b = H * r.R(0.44f, 0.48f), cy = H * 0.5f;
                sd = (x, y) =>
                {
                    float dx = x - cx, dy = y - cy;
                    float f = dx * dx / (a * a) + dy * dy / (b * b) - 1;
                    float gx = dx / (a * a), gy = dy / (b * b);
                    return f / (2 * MathF.Sqrt(gx * gx + gy * gy) + 1e-4f);
                };
                ornaments = corners;
                ornR = 2.4f * k;
                beads = true; bc = new Vector2(cx, cy); bAxes = new Vector2(a, b);
                nb = (int)MathF.Round(MathF.PI * (a + b) / (1.6f * k));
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
            else if (u < 2.4f)
            {
                float t = (u - 0.6f) / 1.8f;
                L = (0.3f + 0.45f * MathF.Sin(t * MathF.PI)) * (0.75f + 0.45f * lit);
                if (beads)
                {
                    float th = MathF.Atan2((y - bc.Y) / bAxes.Y, (x - bc.X) / bAxes.X);
                    float fa = th / (2 * MathF.PI) * nb;
                    float bu = (fa - MathF.Floor(fa) - 0.5f) * 2, bv = (t - 0.5f) * 2;
                    L = bu * bu + bv * bv < 0.7f ? (0.55f + 0.35f * (1 - bu * bu - bv * bv)) * (0.8f + 0.35f * lit) : 0.07f;
                }
            }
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
        string name = Name(kind) + (gilt ? ", gilt" : "");
        // A window's sill: some arches stand on a parapet.
        if (kind is Frame.PointedArch or Frame.RoundArch or Frame.Trefoil && r.Chance(0.35f))
            name += " over a " + Parapet(c, r, hue, years);
        return name;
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

    static readonly string[] Pen = { " ", ".", ",", ":", "~", "≈", "§" };

    /// <summary>
    /// The sitter in the bowl of a great initial, as on an illuminated page: an O, a D or a Q in a broad
    /// band split by a hairline, its field filled with pen-flourished curls, a fillet round the whole.
    /// </summary>
    static string Initial(Canvas c, Rng r, Hue hue)
    {
        float W = c.W, H = c.H, k = W / 80f;
        char letter = r.Pick('O', 'D', 'Q');
        bool goldLetter = r.Chance(0.6f);
        var accentHue = hue == Hue.Gold || hue == Hue.Grey ? Hue.Purple : hue;
        var (ly, lp) = goldLetter ? (0.9f, 0f) : Look.T(accentHue, 0.85f);
        var (fy, fp) = goldLetter ? Look.T(accentHue, 0.8f) : (0.75f, 0f);
        byte mat = c.Mat("initial", Frames.Leaf, Edge.None, 12, bg: 0.9f);
        byte pen = c.Mat("initial-pen", Pen, Edge.None, 12, bg: 0.9f);
        float ccx = W / 2f + (letter == 'D' ? 2.5f * k : 0), ccy = H * r.R(0.48f, 0.52f);
        float a = W * r.R(0.29f, 0.33f), b = H * r.R(0.36f, 0.4f), th = r.R(4.5f, 6f) * k;
        float stemX = ccx - a * 0.78f;
        float curl = r.R(8f, 10f) * k;
        var n = c.N;
        float Ell(float x, float y)
        {
            float dx = x - ccx, dy = y - ccy;
            float f = dx * dx / (a * a) + dy * dy / (b * b) - 1;
            float gx = dx / (a * a), gy = dy / (b * b);
            return f / (2 * MathF.Sqrt(gx * gx + gy * gy) + 1e-4f);
        }
        // The counter (negative inside) and the band's own thickness there.
        (float d, float t) Counter(float x, float y)
        {
            // A pen's stress: the upright strokes broad, the top and the foot of the bowl thin.
            float stress = 0.4f + 0.85f * MathF.Abs(MathF.Cos(MathF.Atan2((y - ccy) / b, (x - ccx) / a)));
            if (letter == 'D' && x < ccx)
                return (MathF.Max(MathF.Abs(y - ccy) - b, stemX - x), stemX - x > MathF.Abs(y - ccy) - b ? th * 1.3f : th * 0.4f);
            return (Ell(x, y), th * stress);
        }
        // The Q's tail, a stroke out of the bowl at its foot.
        Vector2 q0 = new(ccx + 0.2f * a, ccy + 0.8f * b), q1 = new(ccx + 1.15f * a, ccy + 1.3f * b);
        float Tail(float x, float y)
        {
            var d = q1 - q0; var pnt = new Vector2(x, y) - q0;
            float t = Math.Clamp(Vector2.Dot(pnt, d) / d.LengthSquared(), 0, 1);
            return Vector2.Distance(new Vector2(x, y), q0 + t * d) - th * (0.55f - 0.3f * t);
        }
        float E(float x, float y) => MathF.Min(MathF.Min(x, W - x), MathF.Min(y, H - y));
        c.Paint((float x, float y, ref Px p) =>
        {
            var (d, t) = Counter(x, y);
            bool tail = letter == 'Q' && Tail(x, y) < 0;
            if (d < 0 && !tail) return;
            if (tail || d < t)
            {
                // The letter's band: a dark edge each side, a hairline down its middle, lit toward the top left.
                float u = tail ? 0.5f : d / t;
                float lit = 0.8f + 0.3f * (ccx - x + ccy - y) / (a + b);
                p.M = mat; p.Y = ly; p.P = lp;
                p.L = u < 0.08f || u > 0.92f ? 0.06f : MathF.Abs(u - 0.5f) < 0.035f ? 0.2f : 0.68f * lit * (0.9f + 0.2f * n.Fbm(x * 0.5f, y * 0.5f, 2));
                return;
            }
            float e = E(x, y);
            if (e < 1.2f * k) { p.M = mat; p.L = e < 0.5f * k ? 0.05f : 0.55f; p.Y = 0.9f; p.P = 0; return; }
            // The field: dark, flourished with curls on a grid, each wound from its centre.
            float gxx = x / curl, gyy = y / curl;
            float cxx = (MathF.Floor(gxx) + 0.5f) * curl, cyy = (MathF.Floor(gyy) + 0.5f) * curl;
            float rx = x - cxx, ry = y - cyy, rho = MathF.Sqrt(rx * rx + ry * ry);
            float ang = MathF.Atan2(ry, rx) * ((int)(MathF.Floor(gxx) + MathF.Floor(gyy)) % 2 == 0 ? 1 : -1);
            float sp = rho / (1.5f * k) - ang / (2 * MathF.PI);
            bool line = rho < curl * 0.44f && sp - MathF.Floor(sp) < 0.32f;
            bool hair = MathF.Abs(rx) < 0.3f * k && MathF.Abs(ry) > curl * 0.44f;
            p.M = pen; p.Y = fy; p.P = fp;
            p.L = line || hair ? 0.75f : 0.1f + 0.06f * n.Fbm(x * 0.3f, y * 0.3f, 2);
        });
        ClearStamps(c, (x, y) => { var (d, _) = Counter(x, y); return d > -0.2f * k || (letter == 'Q' && Tail(x, y) < 0.2f * k); });
        return Name(Frame.Initial) + " " + letter;
    }

    /// <summary>The picture on a scrap of page torn from its book, its edge ragged, sometimes burnt, on a dark board.</summary>
    static string Torn(Canvas c, Rng r, Hue hue)
    {
        float W = c.W, H = c.H, k = W / 80f;
        var n = c.N;
        bool burnt = r.Chance(0.55f);
        float base0 = r.R(1.5f, 3f) * k, amp = r.R(6f, 9f) * k, o1 = r.R(0, 50);
        byte board = c.Mat("torn-board", Ramps.Dark, Edge.None, 12, bg: 0.6f);
        byte edge = c.Mat("torn-edge", Frames.Gilt, Edge.None, 12, bg: 0.8f);
        uint salt = (uint)r.I(0, 1 << 20);
        float Sd(float x, float y)
        {
            float e = MathF.Min(MathF.Min(x, W - x), MathF.Min(y, H - y));
            float m = base0 + amp * Look.Smooth(0.3f, 0.8f, n.Fbm(x * 0.1f / k + o1, y * 0.1f / k, 3)) + 2.2f * k * n.Fbm(x * 0.45f / k, y * 0.45f / k + o1, 2);
            return m - e;                                                     // negative on the page
        }
        c.Paint((float x, float y, ref Px p) =>
        {
            float d = Sd(x, y);
            if (d > 0)
            {
                // The board it lies on: dark, its grain running across.
                bool ash = burnt && d < 3 * k && (Noise.Hash((int)(x * 2), (int)(y * 2), salt) & 0xFF) < 6;
                p.M = board; p.L = ash ? 0.35f : 0.04f + 0.05f * n.Fbm(x * 0.04f / k, y * 0.6f / k, 2); p.Y = 0.3f; p.P = 0.1f;
                return;
            }
            if (burnt)
            {
                if (d > -0.6f * k) { p.M = edge; p.L = 0.04f; p.Y = 0.4f; p.P = 0; return; }
                if (d > -2.6f * k)
                {
                    // The scorch over the picture: browned toward the char, the paint still under it.
                    float t = (d + 2.6f * k) / (2 * k);
                    p.L *= 1 - 0.65f * t; p.Y = p.Y + (0.85f - p.Y) * t; p.P *= 1 - t;
                }
                return;
            }
            if (d > -0.55f * k) { p.M = edge; p.L = 0.62f; p.Y = 0.3f; p.P = 0.05f; }
        });
        ClearStamps(c, (x, y) => Sd(x, y) > -0.3f * k);
        return burnt ? "burnt page" : Name(Frame.Torn);
    }

    static readonly string[] Briar = { " ", ".", ",", ";", "~", "≈", "§" };

    /// <summary>The sitter seen through a briar: a dark tangle round a ragged opening, its thorns all turned inward.</summary>
    static void Thorns(Canvas c, Rng r, Hue hue)
    {
        float W = c.W, H = c.H, k = W / 80f, cx = W / 2f;
        var n = c.N;
        byte mat = c.Mat("briar", Briar, Edge.None, 12, bg: 0.8f);
        float a = W * r.R(0.37f, 0.42f), b = H * r.R(0.42f, 0.47f), cy = H * r.R(0.48f, 0.54f), o1 = r.R(0, 50);
        int m = r.I(5, 9);
        float ph0 = r.R(0, 6.28f), ph1 = r.R(0, 6.28f);
        var (sy, sp) = Look.T(hue == Hue.Gold ? Hue.Purple : hue, 0.6f);
        uint salt = (uint)r.I(0, 1 << 20);
        float Ell(float x, float y)
        {
            float dx = x - cx, dy = y - cy;
            float f = dx * dx / (a * a) + dy * dy / (b * b) - 1;
            float gx = dx / (a * a), gy = dy / (b * b);
            return f / (2 * MathF.Sqrt(gx * gx + gy * gy) + 1e-4f);
        }
        float Sd(float x, float y) => Ell(x, y) + 2f * k * (n.Fbm(x * 0.15f / k + o1, y * 0.15f / k, 2) - 0.5f);
        c.Paint((float x, float y, ref Px p) =>
        {
            float d = Sd(x, y);
            if (d < 0) return;
            float th = MathF.Atan2((y - cy) / b, (x - cx) / a);
            p.M = mat; p.Y = sy; p.P = sp;
            // Two stems twisting round the opening, then the tangle beyond.
            for (int s = 0; s < 3; s++)
            {
                float rr = (1.8f + 1.4f * s) * k + 1.2f * k * MathF.Sin(th * (m + s) + (s == 0 ? ph0 : ph1) + s * 3.1f);
                if (MathF.Abs(d - rr) < 0.55f * k) { p.L = 0.55f + 0.2f * MathF.Cos(th * m * 2); p.Y = 0.15f; p.P = sp * 0.5f; return; }
            }
            float ridge = n.Ridged(x * 0.13f / k + o1, y * 0.13f / k, 3);
            p.L = ridge > 0.82f ? 0.36f * Look.Smooth(12 * k, 2 * k, d) + 0.16f : 0.03f + 0.03f * n.Fbm(x * 0.3f, y * 0.3f, 2);
        });
        ClearStamps(c, (x, y) => Sd(x, y) > -0.2f * k);
        // The thorns, each pointing at the sitter; under a few of them, a drop.
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
            {
                float px = x + 0.5f, py = y + 0.5f, d = Sd(px, py);
                if (d < 0.1f * k || d > 1.5f * k || (Noise.Hash(x, y, salt) & 0xFF) > 150) continue;
                float dx = cx - px, dy = cy - py;
                char ch = MathF.Abs(dx) * b > MathF.Abs(dy) * a ? (dx > 0 ? '>' : '<') : (dy > 0 ? 'v' : '^');
                c.Stamp(x, y, ch, 0.9f, 0.12f, 0.1f);
                if ((Noise.Hash(x, y, salt + 1) & 0xFF) < 22)
                {
                    int tx = x + (ch == '>' ? 1 : ch == '<' ? -1 : 0), ty = y + (ch == 'v' ? 1 : ch == '^' ? -1 : 0);
                    if (tx >= 0 && ty >= 0 && tx < c.W && ty < c.H - 1) { c.Stamp(tx, ty, '•', 0.7f, 0, 0.95f); c.Stamp(tx, ty + 1, '.', 0.6f, 0, 0.9f); }
                }
            }
    }

    static string Roman(int v)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var (n, s) in new[] { (50, "L"), (40, "XL"), (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I") })
            while (v >= n) { sb.Append(s); v -= n; }
        return sb.ToString();
    }

    /// <summary>
    /// A stone ledge across the foot of the picture, the sitter standing behind it as at a window: its top lit,
    /// its arris bright, its face coursed, and on some the old inscription of the sitter's age.
    /// </summary>
    static string Parapet(Canvas c, Rng r, Hue hue, int years)
    {
        float W = c.W, H = c.H, k = W / 80f;
        var n = c.N;
        float ph = H * r.R(0.15f, 0.22f), y0 = H - ph, tf = r.R(2f, 3f) * k;
        float block = r.R(9f, 14f) * k, off = r.R(0, block);
        bool gilt = r.Chance(0.3f);
        byte mat = c.Mat("parapet", Frames.Ashlar, Edge.None, 13, bg: 0.85f);
        var (sy, sp) = gilt ? (0.6f, 0f) : Look.T(hue, 0.15f);
        bool shadowLeft = r.Chance(0.5f);
        c.Paint((float x, float y, ref Px p) =>
        {
            // The shadow the ledge throws on what stands behind it.
            if (y < y0 && y > y0 - 1.2f * k) { p.L *= 0.55f + 0.45f * (y0 - y) / (1.2f * k); return; }
            if (y < y0) return;
            p.M = mat; p.Y = sy; p.P = sp;
            float tex = 0.85f + 0.3f * n.Fbm(x * 0.4f, y * 0.4f, 3);
            if (y < y0 + tf) { p.L = 0.8f * tex * (1 - 0.15f * (y - y0) / tf); return; }
            if (y < y0 + tf + 0.5f * k) { p.L = 0.92f; return; }
            float u = (y - y0 - tf) / MathF.Max(1, ph - tf);
            float bx = (x + off) / block;
            bool joint = bx - MathF.Floor(bx) < 0.04f;
            float side = shadowLeft ? x / W : 1 - x / W;
            p.L = joint ? 0.08f : 0.6f * tex * (0.75f + 0.3f * side) * (1 - 0.3f * u);
            if (n.Ridged(x * 0.25f, y * 0.25f, 3) > 0.86f) p.L *= 0.45f;
        });
        ClearStamps(c, (x, y) => y > y0);
        if (years <= 0 || !r.Chance(0.6f)) return Name(Frame.Parapet);
        string text = r.Pick("AETATIS·SVAE·", "ANNO·AETATIS·", "AET·SVAE·") + Roman(years);
        int ty = (int)MathF.Floor(y0 + tf + 0.5f * k + (ph - tf) * 0.45f);
        int x0 = (int)(W / 2 - text.Length / 2f);
        for (int q = 0; q < text.Length; q++)
            if (x0 + q >= 0 && x0 + q < c.W && ty < c.H) c.Stamp(x0 + q, ty, text[q], 0.92f, 0.9f, 0);
        return Name(Frame.Parapet) + ", aetatis " + years;
    }
}
