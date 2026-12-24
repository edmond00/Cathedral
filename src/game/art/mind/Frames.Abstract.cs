#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

public static partial class Frames
{
    // ── Tunnel: the field wound round a tunnel falling away to a point ──
    //
    // Every point of the picture is read as a place on the wall of a tunnel seen from inside: how far
    // round it is (the angle about the vanishing point) and how deep (the log of its distance), and the
    // field is laid on that wall, mirrored where it would seam, turning as it goes down. Seams ring the
    // tunnel at every period of depth, closer and closer toward the point. The id picks, in this order:
    // the tunnel's section (round, or a square, a hexagon, an octagon), its turn, how deep a ring is,
    // whether the far end is lit or an abyss, where the point is, how often the field goes round.

    static string Tunnel(V v, MindRecipe m, int look)
    {
        int w = v.W, h = v.H;
        var k = v.C.Sub("tunnel-look");
        int pick = k.I(0, 4);
        int sides = new[] { 0, 4, 6, 8 }[look >= 0 ? look % 4 : pick];
        float twist = (k.F() < 0.5f ? -1 : 1) * k.R(0.25f, 1.0f);
        float period = k.R(0.42f, 0.75f);
        bool lit = k.F() < 0.5f;
        float vx = w / 2f + k.R(-0.07f, 0.07f) * w, vy = h / 2f + k.R(-0.06f, 0.06f) * h;
        float squash = k.R(0.8f, 1.0f);
        int reps = k.I(1, 3);
        float spin = k.R(0, 6.283f);
        int spokes = sides > 0 ? sides * k.I(1, 3) : 2 * k.I(4, 8);
        bool checker = k.F() < 0.7f;
        float mouth = h * 0.62f;

        // Depth and angle of a point on the wall: the angle turned by the depth, the depth by the section.
        (float z, float a) Wall(float x, float y)
        {
            float dx = x - vx, dy = (y - vy) / squash, len = MathF.Max(0.05f, V.Len(dx, dy));
            float th = MathF.Atan2(dy, dx);
            if (sides > 0)
            {
                float wedge = 2 * MathF.PI / sides, ph = ((th + spin) % wedge + wedge) % wedge - wedge / 2;
                len *= MathF.Cos(ph);
            }
            float z = MathF.Log(mouth / len);
            return (z, th + twist * z);
        }
        static float Tri(float t) => 2 * MathF.Abs(t - MathF.Floor(t + 0.5f));

        v.Cx = vx; v.Cy = vy; v.S = h * 0.4f;
        v.Pre = (x, y) =>
        {
            var (z, a) = Wall(x, y);
            float u = (Tri(a / (2 * MathF.PI) * reps) - 0.5f) * 2.6f, d = (Tri(z / period * 0.5f) - 0.5f) * 2.6f;
            return (vx + u * v.S, vy + d * v.S);
        };
        v.Warp = 0.1f;
        m.Field(v);
        v.Warp = 0;
        v.Pre = null;

        // The light down the tunnel, and its seams: rings at every period of depth, and spokes along it
        // that the turn winds into spirals.
        byte seam = v.Mat("tunnel-seam", new[] { " ", " ", ".", "·", ":" }, Edge.None, 5, bg: 0.4f);
        byte lip = v.Mat("tunnel-lip", new[] { " ", ".", "·", ":", "∙", "○" }, Edge.None, 5, bg: 0.6f);
        var (sy, sp) = v.T(v.Accent, 0.7f);
        var (ly, lp) = v.T(v.Main, 0.8f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            var (z, a) = Wall(x, y);
            float depth = MathF.Max(0, z);
            float light = lit ? 0.5f + 0.5f * (1 - MathF.Exp(-depth * 0.55f)) : MathF.Min(1, MathF.Exp(-(depth - 0.6f) * 0.5f));
            float f = z / period - MathF.Floor(z / period);
            float g = a / (2 * MathF.PI) * spokes; g -= MathF.Floor(g);
            // A spoke's width in cells: its angular width times the distance from the point.
            float rad = MathF.Max(0.5f, V.Len(x - vx, (y - vy) / squash)), gw = MathF.Min(g, 1 - g) * 2 * MathF.PI / spokes * rad;
            p.L = Math.Clamp((0.08f + 1.05f * p.L) * light * (f > 0.12f && f < 0.24f ? 1.3f : 1), 0, 1);
            // The wall checkered, ring against spoke: every other tile in the shade and the accent's hue.
            int tile = (int)MathF.Floor(z / period) + (int)MathF.Floor(a / (2 * MathF.PI) * spokes);
            if (checker && (tile & 1) == 1) { p.L *= 0.32f; p.Y = sy * 0.8f; p.P = sp * 0.8f; }
            if (depth > 4.8f) return;
            if (f < 0.07f || gw < 0.32f) { p.M = seam; p.L = 0.015f; p.Y = sy; p.P = sp; }
            else if (f < 0.13f || gw < 0.62f) { p.M = lip; p.L = MathF.Min(1, p.L + 0.28f * light); p.Y = MathF.Max(p.Y, ly); p.P = MathF.Max(p.P, lp); }
        });
        var (gy, gp) = v.T(v.Main, 0.85f);
        if (lit) v.C.Glow(vx, vy, h * 0.2f, 0.6f, gy, gp);
        else v.C.Paint((float x, float y, ref Px p) =>
        {
            float r = V.Len(x - vx, (y - vy) / squash);
            if (r < 3.5f) p.L *= r / 3.5f;
        });

        // The motif, floating at the mouth: large enough to read over the rings (at 0.21 of the height a
        // beast or a figure was lost in them).
        v.S = h * 0.28f;
        v.Inside = (x, y) => V.Len(x - v.Cx, y - v.Cy) < v.S * 1.35f;
        v.Melt = 0.02f;
        v.BeginMotif();
        m.Motif(v);
        v.Melt = 0;
        v.Inside = (x, y) => true;
        v.Halo(1.6f, 0.85f);

        string section = sides switch { 4 => "square", 6 => "hexagonal", 8 => "octagonal", _ => "round" };
        return $"{section} tunnel{(checker ? ", checkered" : "")}, {spokes} spokes turning {(twist > 0 ? "right" : "left")}, {(lit ? "a light at its end" : "an abyss at its end")}";
    }

    // ── Inkblot: the mind folded on itself ──
    //
    // An ink blot as a card of the test would have it: ink pressed between the halves of a folded
    // sheet, so the two sides mirror each other across the crease. The blot is a noise thresholded
    // inside an ellipse, read on the distance from the fold so it is symmetric by construction; the ink
    // is the field, mirrored too, gathered at the blot's edges as ink is; a second ink in the accent's
    // hue pools in some lobes; drops are flung beside it. The motif is mirrored as well: one figure
    // across the fold, or two facing each other over it. The id picks, in this order: one figure or
    // two, the blot's breadth and height, its lobes, the second ink, the spatter.

    static string Inkblot(V v, MindRecipe m, int look)
    {
        int w = v.W, h = v.H;
        var k = v.C.Sub("inkblot-look");
        bool pair = look >= 0 ? look % 2 == 1 : k.F() < 0.5f;
        float spread = w * k.R(0.33f, 0.45f), tall = h * k.R(0.36f, 0.46f);
        float freq = k.R(0.055f, 0.1f), rough = k.R(1.1f, 1.7f), ox = k.R(0, 50), oy = k.R(0, 50);
        bool second = k.F() < 0.55f;
        float o2x = k.R(0, 50), o2y = k.R(0, 50);
        int drops = k.I(6, 22);
        float ax = w / 2f, cy = h / 2f + k.R(-0.03f, 0.03f) * h;

        float Blot(float x, float y)
        {
            float q = MathF.Abs(x - ax), dy = (y - cy) / tall;
            float b = 1 - MathF.Pow(q / spread, 2) - dy * dy;
            float n = v.N.Fbm(q * freq + ox, y * freq * 1.3f + oy, 4) - 0.5f;
            return b * 0.75f + n * rough + 0.3f * MathF.Exp(-q / 4) * (1 - MathF.Abs(dy));
        }
        bool Ink(float x, float y) => Blot(x, y) > 0;

        // The sheet: dark, with the fold down it.
        Void(v, 0.02f);
        byte fold = v.Mat("fold", new[] { " ", ".", "¦", "|" }, Edge.None, 1, bg: 0.4f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float d = MathF.Abs(x - ax);
            if (d < 0.35f) { p.M = fold; p.L = 0.09f; p.Y = 0; p.P = 0; }
            else if (d < 1.2f) p.L *= 0.6f;
        });

        // The ink: the field, mirrored, gathered at the edges, the second ink pooled in its lobes.
        v.Cx = ax; v.Cy = cy; v.S = h * 0.4f;
        v.Mirror = true;
        v.Inside = Ink;
        v.Warp = 0.15f;
        m.Field(v);
        v.Warp = 0;
        var (my, mp) = v.T(v.Main, 0.75f);
        Hue other = v.Accent == v.Main || v.Accent == Hue.Grey ? (v.Main == Hue.Purple ? Hue.Gold : Hue.Purple) : v.Accent;
        var (oy2, op2) = v.T(other, 0.8f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float b = Blot(x, y);
            if (b <= 0) return;
            float q = MathF.Abs(x - ax);
            float edge = MathF.Exp(-b / 0.07f), mottle = v.N.Fbm(q * 0.35f + 7, y * 0.35f, 2);
            p.L = Math.Clamp(p.L * (0.55f + 0.45f * mottle) + 0.32f * edge + 0.04f, 0, 1);
            p.Y = MathF.Max(p.Y, my * (0.6f + 0.4f * edge)); p.P = MathF.Max(p.P, mp * (0.6f + 0.4f * edge));
            if (second && v.N.Fbm(q * freq * 1.6f + o2x, y * freq * 1.8f + o2y, 3) > 0.58f && b > 0.06f)
            { p.Y = oy2; p.P = op2; p.L = MathF.Min(1, p.L * 1.15f + 0.05f); }
        });
        v.Mirror = false;
        v.Inside = (x, y) => true;

        // The spatter: drops flung off the blot, the same on both sides.
        var dr = v.C.Sub("inkblot-drops");
        for (int i = 0, tries = 0; i < drops && tries < 400; tries++)
        {
            float q = dr.R(1, spread * 1.25f), y = dr.R(cy - tall * 1.15f, cy + tall * 1.15f);
            float b = Blot(ax + q, y);
            if (b > -0.04f || b < -0.35f) continue;
            char ch = dr.Pick('.', '·', '∙', '•', 'o');
            float l = dr.R(0.4f, 0.8f);
            v.C.Stamp((int)(ax + q), (int)y, ch, l, my, mp);
            v.C.Stamp((int)MathF.Floor(ax - q), (int)y, ch, l, my, mp);
            i++;
        }

        // The motif, mirrored across the fold: one figure, or two facing.
        v.S = pair ? h * 0.19f : h * 0.26f;
        v.Cx = pair ? ax - v.S * 0.72f : ax;
        v.Pre = (x, y) => (ax - MathF.Abs(x - ax), y);
        v.PreReach = 2 * MathF.Abs(ax - v.Cx) + 2.2f * v.S;   // the mirrored half lies across the fold
        float mcx = v.Cx;
        v.Inside = (x, y) => V.Len(ax - MathF.Abs(x - ax) - mcx, y - v.Cy) < v.S * 1.35f;
        v.Melt = 0.02f;
        v.BeginMotif();
        m.Motif(v);
        v.Melt = 0;
        v.Pre = null;
        v.PreReach = 4;
        v.Inside = (x, y) => true;
        v.Halo(1.3f, 0.8f);

        return $"{(pair ? "two figures facing across the fold" : "one figure folded on itself")}{(second ? ", in two inks" : "")}, {drops} drops";
    }

    // ── Aura: the motif's outline echoed outward ──
    //
    // The motif stands in the middle and its outline is repeated outward band after band, wavering a
    // little, as far as it fades into the dark; each band shows the field turned a little further than
    // the one inside it, so the pattern shears from band to band like an echo. The id picks, in this
    // order: how the bands are told apart (the field and the dark in turn, lines on the field, the two
    // hues in turn), their width, their turn, their wavering, how far they reach.

    static string Aura(V v, MindRecipe m, int look)
    {
        int w = v.W, h = v.H;
        var k = v.C.Sub("aura-look");
        int pick = k.I(0, 3);
        int style = look >= 0 ? look % 3 : pick;
        float bw = k.R(2.0f, 3.4f);
        float turn = (k.F() < 0.5f ? -1 : 1) * k.R(0.04f, 0.13f);
        float wob = k.R(0.4f, 1.6f);
        float reach = k.R(0.45f, 0.8f) * h;

        Void(v, 0.03f);
        v.Cx = w / 2f; v.Cy = h / 2f; v.S = h * 0.3f;
        v.Warp = 0.2f;
        m.Field(v);
        v.Warp = 0;
        var field = (Px[])v.C.Px.Clone();
        byte line = v.Mat("aura-line", new[] { " ", ".", ":", "∘", "○" }, Edge.Linear, 6, bg: 0.6f);
        byte dark = v.Mat("aura-dark", MRamps.Stars, Edge.None, 0, bg: 0.4f);
        v.Inside = (x, y) => V.Len(x - v.Cx, y - v.Cy) < v.S * 1.35f;
        v.BeginMotif();
        m.Motif(v);
        v.Inside = (x, y) => true;

        var d = v.MotifDistance();
        int pw = v.C.PW, ph = v.C.PH;
        var (my, mp) = v.T(v.Main, 0.8f);
        var (ay, ap) = v.T(v.Accent == Hue.Grey ? v.Main : v.Accent, 0.8f);
        for (int py = 0; py < ph; py++)
            for (int px = 0; px < pw; px++)
            {
                int i = py * pw + px;
                ref var p = ref v.C.Px[i];
                if (p.M >= v.MotifFrom) continue;
                float x = (px + 0.5f) / Canvas.S, y = (py + 0.5f) / Canvas.S;
                float dc = d[i] / Canvas.S + wob * (v.N.Fbm(x * 0.12f, y * 0.12f, 2) - 0.5f) * 4;
                if (dc > 1e6f) continue;
                int band = (int)MathF.Floor(MathF.Max(0, dc) / bw);
                float f = MathF.Max(0, dc) / bw - band;
                float fade = MathF.Exp(-MathF.Max(0, dc) / reach);
                // The field this band shows, turned about the middle by the band's turn.
                float a = turn * band, ca = MathF.Cos(a), sa = MathF.Sin(a);
                float sx = v.Cx + (x - v.Cx) * ca - (y - v.Cy) * sa, sy = v.Cy + (x - v.Cx) * sa + (y - v.Cy) * ca;
                int si = Math.Clamp((int)(sy * Canvas.S), 0, ph - 1) * pw + Math.Clamp((int)(sx * Canvas.S), 0, pw - 1);
                var src = field[si];
                float shape = MathF.Sin(f * MathF.PI);
                switch (style)
                {
                    case 0:
                        if ((band & 1) == 1) { p.M = dark; p.L = 0.02f; p.Y = 0; p.P = 0; }
                        else { p = src; p.L = (0.06f + src.L * (0.6f + 0.7f * shape)) * fade; }
                        break;
                    case 1:
                        p = src; p.L = src.L * 0.55f * fade;
                        if (f < 0.16f) { p.M = line; p.L = 0.75f * fade + 0.05f; p.Y = my; p.P = mp; }
                        break;
                    default:
                        p = src; p.L = (0.04f + src.L * (0.45f + 0.8f * shape)) * fade;
                        (p.Y, p.P) = (band & 1) == 1 ? (ay, ap) : (my, mp);
                        break;
                }
                if (band == 0 && f < 0.5f) p.L *= 0.2f;                      // a dark gap round the motif
            }

        string how = style switch { 0 => "the field and the dark in turn", 1 => "lines on the field", _ => "the two hues in turn" };
        return $"bands of {how}, {bw:F1} wide, turning {(turn > 0 ? "right" : "left")}";
    }
}
