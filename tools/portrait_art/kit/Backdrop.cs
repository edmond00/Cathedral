#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.PortraitArt;

/// <summary>
/// What a sitter is set against. Always dim, so the subject holds the light; always in one hue, the
/// picture's accent. The kinds are the gallery a seed draws from, not a menu.
/// </summary>
public static class Backdrop
{
    public enum Kind { Void, Nimbus, Palimpsest, Drape, Stone, Niche, Smoke }

    /// <summary>The grounds of old painted portraits: a wall, a niche, smoke, an older text, a gilt halo.</summary>
    public static Kind Pick(Rng r)
    {
        int k = r.I(0, 100);
        return k < 20 ? Kind.Stone : k < 36 ? Kind.Niche : k < 54 ? Kind.Smoke : k < 68 ? Kind.Palimpsest : k < 80 ? Kind.Drape : k < 90 ? Kind.Void : Kind.Nimbus;
    }

    /// <summary>Paints the whole canvas. (hx, hy) is where the head is, in cells; hr its radius in cells.</summary>
    public static void Paint(Canvas c, Kind kind, Rng r, float hx, float hy, float hr, Hue hue)
    {
        float W = c.W, H = c.H, k = W / 80f;
        var n = c.N;
        float phase = r.R(0, 6.28f);
        switch (kind)
        {
            case Kind.Void:
            {
                byte m = c.Mat("void-dust", Look.Dust, Edge.None, 0, bg: 0.8f);
                c.Paint((float x, float y, ref Px p) =>
                {
                    float d = MathF.Sqrt((x - hx) * (x - hx) + (y - hy) * (y - hy)) / (W * 0.7f);
                    float l = 0.22f * MathF.Max(0, 1 - d) + 0.06f * n.Fbm(x * 0.12f, y * 0.12f, 3);
                    var (ty, tp) = Look.T(hue, 0.5f);
                    p.M = m; p.L = l; p.Y = ty; p.P = tp;
                });
                break;
            }
            case Kind.Nimbus:
            {
                byte ring = c.Mat("nimbus", Look.Rings, Edge.Contour, 1, bg: 0.9f);
                byte dark = c.Mat("nimbus-ground", Look.Dust, Edge.None, 0, bg: 0.6f);
                float R = hr * r.R(1.45f, 1.8f), cy = hy - hr * 0.15f;
                int bands = r.I(3, 7);
                c.Paint((float x, float y, ref Px p) =>
                {
                    float d = MathF.Sqrt((x - hx) * (x - hx) + (y - cy) * (y - cy));
                    if (d < R)
                    {
                        float t = d / R;
                        float band = 0.5f + 0.5f * MathF.Cos(t * bands * MathF.PI * 2 + phase);
                        float l = 0.12f + 0.22f * band * (0.4f + 0.6f * t) + 0.1f * MathF.Pow(t, 6);
                        var (ty, tp) = Look.T(hue, 0.85f);
                        p.M = ring; p.L = l; p.Y = ty; p.P = tp;
                    }
                    else
                    {
                        float l = 0.05f + 0.05f * n.Fbm(x * 0.2f, y * 0.2f, 2);
                        var (ty, tp) = Look.T(hue, 0.3f);
                        p.M = dark; p.L = l; p.Y = ty; p.P = tp;
                    }
                });
                break;
            }
            case Kind.Palimpsest:
            {
                byte m = c.Mat("script", Look.Script, Edge.None, 0, bg: 0.7f);
                c.Paint((float x, float y, ref Px p) =>
                {
                    // Lines of an older text, scraped: rows of letters, faded in patches.
                    float row = MathF.Abs(MathF.Sin((y + 0.5f) * MathF.PI / 2.2f));
                    float scraped = Look.Smooth(0.35f, 0.7f, n.Fbm(x * 0.07f + 3, y * 0.09f, 3));
                    float d = MathF.Sqrt((x - hx) * (x - hx) + (y - hy) * (y - hy)) / (W * 0.75f);
                    float l = (0.08f + 0.2f * row * scraped) * (1 - 0.5f * d);
                    var (ty, tp) = Look.T(hue, 0.6f);
                    p.M = m; p.L = l; p.Y = ty; p.P = tp;
                });
                break;
            }
            case Kind.Drape:
            {
                byte m = c.Mat("drape", Look.Drape, Edge.None, 0, bg: 0.9f);
                float f = r.R(0.25f, 0.45f);
                c.Paint((float x, float y, ref Px p) =>
                {
                    float w = x + 6 * n.Fbm(x * 0.03f, y * 0.04f, 2);
                    float fold = 0.5f + 0.5f * MathF.Sin(w * f + phase);
                    float l = 0.05f + 0.2f * MathF.Pow(fold, 2.5f) * (0.5f + 0.5f * y / H);
                    var (ty, tp) = Look.T(hue, 0.7f);
                    p.M = m; p.L = l; p.Y = ty; p.P = tp;
                });
                break;
            }
            case Kind.Stone:
            {
                // Coursed ashlar, worn, lit from one side: the wall of a hall or a cell.
                byte m = c.Mat("stone", Ramps.Stone, Edge.None, 0, bg: 0.8f);
                byte joint = c.Mat("joint", Ramps.Dark, Edge.None, 0, bg: 0.5f);
                float ch = r.R(5f, 8f) * k, bl = ch * r.R(1.5f, 2.4f);
                float lx = hx + (r.Chance(0.5f) ? -1 : 1) * W * r.R(0.25f, 0.5f), ly = hy - H * r.R(0.1f, 0.35f);
                uint salt = (uint)r.I(0, 1 << 20);
                c.Paint((float x, float y, ref Px p) =>
                {
                    float yy = y + 0.25f * ch * (n.Fbm(x * 0.05f, y * 0.05f, 2) - 0.5f);
                    int row = (int)MathF.Floor(yy / ch);
                    float off = (row & 1) * bl * 0.5f + (Noise.Hash(row, 7, salt) & 255) / 255f * bl * 0.3f;
                    float xx = x + off;
                    int col = (int)MathF.Floor(xx / bl);
                    float u = xx / bl - col, v = yy / ch - row;
                    float edge = MathF.Min(MathF.Min(u, 1 - u) * bl, MathF.Min(v, 1 - v) * ch);
                    float tone = 0.7f + 0.5f * (Noise.Hash(row, col, salt) & 255) / 255f;
                    float tex = 0.7f + 0.6f * n.Fbm(x * 0.35f + col * 3.1f, y * 0.35f, 3);
                    float pit = n.Ridged(x * 0.2f, y * 0.25f, 3) > 0.8f ? 0.55f : 1f;
                    float d = MathF.Sqrt((x - lx) * (x - lx) + (y - ly) * (y - ly)) / (W * 1.1f);
                    float light = MathF.Max(0.12f, 1 - d);
                    var (ty, tp) = Look.T(hue, 0.3f);
                    float wobble = 0.3f * (n.Fbm(x * 0.4f, y * 0.4f + 9, 2) - 0.5f);
                    if (edge < 0.32f + wobble) { p.M = joint; p.L = 0.015f; p.Y = ty; p.P = tp; return; }
                    float bevel = Look.Smooth(0.2f, 1.4f, edge);
                    p.M = m; p.L = (0.05f + 0.4f * light * light) * tone * tex * pit * (0.5f + 0.5f * bevel); p.Y = ty; p.P = tp;
                });
                break;
            }
            case Kind.Niche:
            {
                // An arched niche behind the sitter, deep in shadow, set in a plastered wall.
                byte wall = c.Mat("plaster", Ramps.Plaster, Edge.None, 0, bg: 0.8f);
                byte deep = c.Mat("niche", Ramps.Dark, Edge.None, 0, bg: 0.5f);
                byte reveal = c.Mat("reveal", Ramps.Stone, Edge.None, 0, bg: 0.8f);
                float aw = hr * r.R(1.05f, 1.3f), pointed = r.Chance(0.6f) ? r.R(0.25f, 0.7f) : 0;
                float R = aw * (1 + pointed);
                float rise = MathF.Sqrt(R * R - (R - aw) * (R - aw));
                float apex = MathF.Max(1.5f * k, hy - hr * r.R(1.15f, 1.4f));
                float spring = apex + rise, rv = r.R(1.2f, 2.2f) * k, side = r.Chance(0.5f) ? 1 : -1;
                var (ty, tp) = Look.T(hue, 0.35f);
                c.Paint((float x, float y, ref Px p) =>
                {
                    float dx = x - hx;
                    float inside;
                    if (y >= spring) inside = aw - MathF.Abs(dx);
                    else
                    {
                        float d1 = MathF.Sqrt((x - (hx - aw + R)) * (x - (hx - aw + R)) + (y - spring) * (y - spring));
                        float d2 = MathF.Sqrt((x - (hx + aw - R)) * (x - (hx + aw - R)) + (y - spring) * (y - spring));
                        inside = MathF.Min(R - d1, R - d2);
                    }
                    float stain = n.Fbm(x * 0.08f + 3, y * 0.05f, 3);
                    if (inside > rv)
                    {
                        float l = 0.02f + 0.05f * n.Fbm(x * 0.15f, y * 0.15f, 2) * Look.Smooth(apex, H, y);
                        p.M = deep; p.L = l; p.Y = ty; p.P = tp;
                    }
                    else if (inside > 0)
                    {
                        // The reveal: the arch's thickness, lit on the side the light comes from.
                        float lit = MathF.Sign(dx) == side ? 0.08f : 0.32f;
                        p.M = reveal; p.L = lit * (0.7f + 0.6f * stain); p.Y = ty; p.P = tp;
                    }
                    else
                    {
                        float fall = Look.Smooth(W * 0.9f, W * 0.2f, MathF.Abs(x - (hx + side * W * 0.3f)));
                        float crack = n.Ridged(x * 0.12f, y * 0.12f, 3) > 0.86f ? 0.5f : 1f;
                        p.M = wall; p.L = (0.1f + 0.28f * fall) * (0.6f + 0.7f * stain) * crack; p.Y = ty * 0.6f; p.P = tp * 0.6f;
                    }
                });
                break;
            }
            default: // Smoke
            {
                // Smoke drifting up through the dark, lit from below by a fire out of the frame; sparks.
                byte m = c.Mat("smoke", Look.Dust, Edge.None, 0, bg: 0.8f);
                float fx = hx + (r.Chance(0.5f) ? -1 : 1) * W * r.R(0.3f, 0.6f), fy = H * r.R(0.95f, 1.2f);
                float drift = r.R(-0.4f, 0.4f);
                var (gy, gp) = Look.T(Hue.Gold, 0.7f);
                var (ty, tp) = Look.T(hue, 0.6f);
                var sparks = new List<(float x, float y)>();
                for (int s2 = r.I(4, 12); s2 > 0; s2--) sparks.Add((fx + r.R(-0.35f, 0.35f) * W, r.R(0.25f, 1f) * H));
                c.Paint((float x, float y, ref Px p) =>
                {
                    float q = n.Fbm(x * 0.035f + 11, y * 0.035f, 3);
                    float w = n.Fbm(x * 0.05f + 3 * q + drift * y * 0.05f, y * 0.025f + 2.5f * q, 4);
                    float smoke = Look.Smooth(0.42f, 0.78f, w);
                    float d = MathF.Sqrt((x - fx) * (x - fx) * 0.6f + (y - fy) * (y - fy)) / W;
                    float glow = MathF.Exp(-d * d * 3.2f);
                    float l = 0.03f + 0.1f * glow + 0.42f * smoke * (0.3f + 0.7f * glow);
                    float warm = Math.Clamp(glow * 1.3f, 0, 1);
                    p.M = m; p.L = l; p.Y = ty + (gy - ty) * warm; p.P = tp + (gp - tp) * warm;
                    foreach (var (sx, sy) in sparks)
                        if (MathF.Abs(x - sx) < 0.3f && MathF.Abs(y - sy) < 0.3f) { p.L = 0.75f; p.Y = 0.9f; p.P = 0; }
                });
                break;
            }
        }
    }

    /// <summary>
    /// Age on the picture, over everything: the lights yellowed by varnish, a net of cracks in patches
    /// (craquelure), a few flakes lost to the ground near the edges, and the corners falling dark.
    /// </summary>
    public static void Patina(Canvas c, Rng r)
    {
        var n = c.N;
        int PW = c.PW, PH = c.PH;
        float inv = 1f / Canvas.S;
        float f = r.R(0.17f, 0.26f) * 80f / c.W, ox = r.R(0, 100), oy = r.R(0, 100);
        float varnish = r.R(0.04f, 0.14f), crackK = r.R(0.6f, 0.8f), patchT = r.R(0.5f, 0.6f);
        for (int py = 0; py < PH; py++)
            for (int px = 0; px < PW; px++)
            {
                ref Px p = ref c.Px[py * PW + px];
                float x = px * inv, y = py * inv;
                p.Y = MathF.Min(1, p.Y + varnish * Look.Smooth(0.2f, 0.8f, p.L) * (1 - p.P));
                float patch = n.Fbm(x * 0.05f * 80f / c.W + ox, y * 0.05f * 80f / c.H + oy, 2);
                if (patch > patchT)
                {
                    var (d1, d2, _) = n.Voronoi(x * f + ox, y * f * 1.15f + oy);
                    float w = 0.05f * Look.Smooth(patchT, patchT + 0.2f, patch);
                    if (d2 - d1 < w) p.L *= crackK;
                }
                float vx = (x / c.W - 0.5f) * 2, vy = (y / c.H - 0.46f) * 2;
                float rr = MathF.Sqrt(vx * vx + vy * vy * 0.85f);
                if (rr > 0.97f && n.Fbm(x * 0.3f + 7, y * 0.3f, 3) > 0.74f) { p.L = MathF.Max(p.L * 0.6f, 0.13f); p.Y = 0.35f; p.P = 0; }
                p.L *= 1 - 0.6f * Look.Smooth(0.62f, 1.3f, rr);
            }
    }

    /// <summary>
    /// The sitter's shadow on the wall behind: the silhouette moved away from the key light and laid
    /// dark over the backdrop. A face with its shadow large behind it is a little more than a face.
    /// </summary>
    public static void Shadow(Canvas c, Sculpt s, float dx, float dy, float k)
    {
        int PW = c.PW, PH = c.PH, ox = (int)(dx * Canvas.S), oy = (int)(dy * Canvas.S);
        for (int py = 0; py < PH; py++)
            for (int px = 0; px < PW; px++)
            {
                int i = py * PW + px;
                if (s.Grp[i] != 0) continue;
                int sx = px - ox, sy = py - oy;
                if (sx < 0 || sy < 0 || sx >= PW || sy >= PH) continue;
                if (s.Grp[sy * PW + sx] != 0) c.Px[i].L *= k;
            }
    }
}
