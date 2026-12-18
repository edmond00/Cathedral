#nullable disable
using System.Numerics;
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.PortraitArt;

/// <summary>
/// The dark-fantasy trials (<see cref="Trial"/>, PA_TRY in tools/portrait_art). None of it runs in the game: every
/// entry point is reached only when <see cref="Overrides.Try"/> names it.
/// </summary>
public static class Trials
{
    /// <summary>
    /// A face that does not smile at the painter. The smiles, the grins and the rows of teeth go (filed teeth stay: they
    /// menace), the corners of the mouth fall a little, the lips thin and lose their tint, the cheeks lose their flush, the
    /// eyes narrow under a heavier lid, the brows thicken, flatten and come down over them, and every face carries a
    /// little of the hollow under the cheekbone. What read as a doll reads as an effigy.
    /// </summary>
    public static void Grim(Genome g, Shape s, Quirks qk)
    {
        g.Flush = 0;
        g.LipHue = Hue.Grey;
        if (qk.Has(Quirk.Grin)) s.MouthW /= 1.28f;
        if (qk.TeethKind is 1 or 2) { qk.TeethKind = 0; s.Open = 0; }
        else if (qk.TeethKind == 0) s.Open = 0;
        qk.LiftL = MathF.Min(qk.LiftL, 0.012f);
        qk.LiftR = MathF.Min(qk.LiftR, 0.012f);
        s.Corner = MathF.Min(s.Corner, -0.012f - 0.015f * s.Age);
        s.LipU *= 0.78f; s.LipL *= 0.85f;
        s.EyeW *= 0.92f; s.EyeH *= 0.84f;
        s.Hood = MathF.Min(0.75f, s.Hood + 0.14f);
        s.BrowThick *= 1.3f; s.BrowArch *= 0.45f; s.BrowLift -= 0.025f;
        s.Hollow = MathF.Max(s.Hollow, 0.35f);
        s.CheekBone += 0.08f;
    }

    /// <summary>
    /// One hard light. A light from in front (the icon, the butterfly) is moved to the side as a Rembrandt light,
    /// and what fills the shadows is mostly taken away, so the side of the face away from the light falls toward the
    /// dark around it; the shadow plane itself is deeper (<see cref="Look.Shadow"/>, <see cref="Look.HalfLight"/>).
    /// </summary>
    public static void Tenebrism(Genome g)
    {
        var rig = g.Rig;
        if (rig.Name is "icon" or "butterfly")
        {
            float side = rig.Key.X >= 0 ? 1 : -1;
            rig.Key = Vector3.Normalize(new(side * 0.75f, -0.5f, 0.5f));
            rig.Fill = Vector3.Normalize(new(-rig.Key.X, 0.1f, 0.9f));
            rig.Name = "rembrandt";
            g.RigName = rig.Name;
        }
        rig.Amb *= 0.45f;
        rig.FillK *= 0.4f;
        rig.Wrap = MathF.Min(rig.Wrap, 0.12f);
        rig.RimK *= 0.7f;
    }

    static readonly string[] NightSky = { " ", " ", ".", "·", ":", "+", "*" };
    static readonly string[] MoonRamp = { " ", ".", "·", ":", "o", "O", "0", "@" };
    static readonly string[] BlackRamp = { " ", " ", ".", ":" };

    /// <summary>
    /// The night a figure stands out of: a black sky, a few stars, a great pale moon behind the head (a halo that is a
    /// moon) or a smaller one high to the side, a band of mist, and at the foot a black skyline: firs, or a keep on its
    /// crag with one window lit. A moon is the lore's own, so it is never quite white: it takes the accent's tint.
    /// </summary>
    public static void Nocturne(Canvas c, Rng r, float hx, float hy, float hr, Hue hue)
    {
        float W = c.W, H = c.H, k = W / 80f;
        var n = c.N;
        byte sky = c.Mat("noc-sky", NightSky, Edge.None, 0, bg: 0.7f);
        byte moon = c.Mat("noc-moon", MoonRamp, Edge.Contour, 0, bg: 0.9f);
        byte land = c.Mat("noc-land", BlackRamp, Edge.Contour, 0, bg: 0.6f);
        var (ty, tp) = Look.T(hue == Hue.Grey ? Hue.Purple : hue, 0.5f);
        float side = r.Chance(0.5f) ? 1 : -1;
        bool halo = r.Chance(0.7f);
        float mx = halo ? hx + side * hr * 0.25f : hx + side * hr * r.R(0.95f, 1.2f);
        float my = halo ? hy - hr * r.R(0.4f, 0.55f) : hy - hr * r.R(0.8f, 1.0f);
        float mr = halo ? hr * r.R(1.3f, 1.5f) : hr * r.R(0.32f, 0.42f);
        float phase = halo ? 0 : r.R(0.2f, 0.55f);                       // a side moon may be gibbous
        if (!halo) { mx = Math.Clamp(mx, mr + 3 * W / 80f, W - mr - 3 * W / 80f); my = MathF.Max(my, mr + 3 * W / 80f); }
        float horizon = H * r.R(0.74f, 0.84f);
        bool keep = r.Chance(0.5f);
        float kx = hx - side * W * r.R(0.3f, 0.42f);
        var firs = new List<(float x, float w, float h)>();
        for (int q = r.I(9, 16); q > 0; q--) firs.Add((r.R(-0.05f, 1.05f) * W, r.R(1.6f, 3.2f) * k, r.R(5f, 13f) * k));
        float off = r.R(0, 100);
        float Crag(float x) => horizon - (keep ? 9f * k * MathF.Exp(-MathF.Pow((x - kx) / (9f * k), 2)) : 0) - 2.2f * k * n.Fbm(x * 0.06f / k + off, 1.7f, 3);
        bool Keep(float x, float y, out bool window)
        {
            window = false;
            if (!keep) return false;
            float baseY = Crag(kx) + 0.5f * k, dx = x - kx;
            // A square keep, a taller tower beside it with a cone, crenels on the keep.
            if (MathF.Abs(dx) < 3.2f * k && y > baseY - 8f * k && y < baseY)
            {
                window = MathF.Abs(dx - 0.8f * k) < 0.45f * k && MathF.Abs(y - (baseY - 5.5f * k)) < 0.5f * k;
                return true;
            }
            if (MathF.Abs(dx) < 3.2f * k && y > baseY - 9f * k && y <= baseY - 8f * k) return ((int)((dx + 10 * k) / (0.9f * k)) & 1) == 0;
            float tx = dx + side * 4f * k;
            if (MathF.Abs(tx) < 1.5f * k && y > baseY - 12f * k && y < baseY) return true;
            if (y <= baseY - 12f * k && y > baseY - 16f * k && MathF.Abs(tx) < 1.5f * k * (y - (baseY - 16f * k)) / (4f * k)) return true;
            return false;
        }
        c.Paint((float x, float y, ref Px p) =>
        {
            float dx = (x - mx) / mr, dy = (y - my) / mr, d = MathF.Sqrt(dx * dx + dy * dy);
            // The skyline, black, its top edge rimmed by the moon behind it.
            float ground = Crag(x);
            bool fir = false;
            foreach (var (fx, fw, fh) in firs)
            {
                float t = (ground + 1.5f * k - y) / fh;
                if (t < 0 || t > 1) continue;
                float half = fw * (1 - t) * (0.65f + 0.35f * Frac(t * 4.5f));
                if (MathF.Abs(x - fx) < half) { fir = true; break; }
            }
            if (y > ground || fir || Keep(x, y, out bool win))
            {
                Keep(x, y, out win);
                p.M = land; p.L = win ? 0.85f : 0.025f + 0.02f * n.Fbm(x * 0.3f, y * 0.3f, 2); p.Y = win ? 0.95f : 0; p.P = win ? 0 : tp * 0.4f;
                return;
            }
            if (d < 1)
            {
                // The moon: lit toward its limb as a ball is not, a moon being flat to the eye; its seas darker.
                float sea = Look.Smooth(0.5f, 0.62f, n.Fbm(dx * 2.2f + off, dy * 2.2f, 3));
                float lit = 0.74f + 0.16f * n.Fbm(dx * 6 + 3, dy * 6, 2) - 0.2f * sea;
                lit *= 0.82f + 0.18f * MathF.Sqrt(MathF.Max(0, 1 - d * d));
                // A gibbous moon: the side away from the sun in the earthlight's faint grey.
                if (phase > 0) { float term = side * dx + MathF.Sqrt(MathF.Max(0, 1 - dy * dy)) * (1 - 2 * phase); if (term < 0) lit *= 0.12f; }
                p.M = moon; p.L = lit; p.Y = ty * 0.5f; p.P = tp * 0.5f;
                return;
            }
            float glow = 0.16f * MathF.Exp(-(d - 1) * 3.2f) * (halo ? 1.2f : 0.8f);
            float mist = 0.07f * Look.Smooth(horizon - 10 * k, horizon, y) * Look.Smooth(0.4f, 0.7f, n.Fbm(x * 0.04f / k + off, y * 0.25f / k, 3));
            float L = 0.02f + 0.035f * (1 - y / H) + glow + mist;
            uint hsh = Noise.Hash((int)x, (int)y, 0x5747u);
            if ((hsh & 0x7F) == 0 && d > 1.25f) L = 0.25f + 0.35f * ((hsh >> 8 & 0xFF) / 255f);
            p.M = sky; p.L = L; p.Y = ty * 0.7f; p.P = tp * 0.7f;
        });
    }

    static float Frac(float v) => v - MathF.Floor(v);

    /// <summary>
    /// The moon is spared the gloom, as the eyes are: the gloom darkens the ground most of all, and a moon at the
    /// light of the rest of the night is no moon. Its glyph and its ground are kept as far as the cell is moon.
    /// </summary>
    public static void KeepMoon(Canvas c)
    {
        int moon = c.Mats.FindIndex(m => m.Name == "noc-moon"), S = Canvas.S;
        if (moon < 0) return;
        c.Keep ??= new float[c.W * c.H];
        c.Hold ??= new float[c.W * c.H];
        for (int cy = 0; cy < c.H; cy++)
            for (int cx = 0; cx < c.W; cx++)
            {
                int n = 0;
                for (int sy = 0; sy < S; sy++)
                    for (int sx = 0; sx < S; sx++)
                        if (c.Px[(cy * S + sy) * c.PW + cx * S + sx].M == moon) n++;
                if (n == 0) continue;
                int j = cy * c.W + cx;
                float k = n / (float)(S * S);
                c.Keep[j] = MathF.Max(c.Keep[j], 0.55f * k);
                c.Hold[j] = MathF.Max(c.Hold[j], 0.7f * k);
            }
    }

    /// <summary>What a sitter wears, from a stream of its own so nothing else about them moves.</summary>
    public static Garb PickGarb(uint seed)
    {
        int k = new Rng(seed * 0x3C6EF372u ^ 0x9A1Fu).I(0, 100);
        return k < 38 ? Garb.Hood : k < 60 ? Garb.Mantle : k < 76 ? Garb.Coif : Garb.Circlet;
    }

    /// <summary>
    /// The finished picture posterised to five tones of one hue, as a tape's cover was photocopied: black, three tones of
    /// the hue, and a bone white; the steps between them dithered in the ordered pattern of an old screen.
    /// The ground under the glyphs is black or one of two dark steps. The tones are read against the picture's own brightest
    /// glyphs, so a dark face and a light one both use all five.
    /// </summary>
    public static void Duotone(Art a, Hue hue)
    {
        var (ty, tp) = Look.T(hue, 1f);
        int n = a.W * a.H;
        static float V(uint c) => MathF.Max((c >> 16) & 0xFF, MathF.Max((c >> 8) & 0xFF, c & 0xFF)) / 255f;
        var lit = new List<float>(n);
        for (int i = 0; i < n; i++) if (a.G[i] != ' ') lit.Add(V(a.Fg[i]));
        lit.Sort();
        float hi = lit.Count > 0 ? MathF.Max(0.1f, lit[(int)(lit.Count * 0.95f)]) : 1;
        uint[] fg = { 0, Palette.Color(0.3f, ty, tp), Palette.Color(0.5f, ty, tp), Palette.Color(0.72f, ty * 0.8f, tp * 0.8f), Palette.Color(0.92f, ty * 0.2f, tp * 0.2f) };
        uint[] bg = { 0, Palette.Color(0.09f, ty, tp), Palette.Color(0.2f, ty, tp) };
        for (int i = 0; i < n; i++)
        {
            float d = Converter.Bayer(i % a.W, i / a.W) - 0.5f;
            int q = Math.Clamp((int)MathF.Round(MathF.Pow(MathF.Min(1, V(a.Fg[i]) / hi), 0.85f) * 4 + d * 0.9f), 0, 4);
            if (q == 0) a.G[i] = ' ';
            a.Fg[i] = fg[q];
            a.Bg[i] = bg[Math.Clamp((int)MathF.Round(V(a.Bg[i]) / hi * 9 + d * 0.8f), 0, 2)];
        }
    }

    /// <summary>Under tenebrism the ground sinks much further behind the sitter than it does in the game.</summary>
    public static (float dim, float mute) GroundSink => Overrides.Try.HasFlag(Trial.Tenebrism) ? (0.42f, 0.6f) : (1f, 1f);
}
