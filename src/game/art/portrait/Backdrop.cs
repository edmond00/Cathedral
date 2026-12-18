#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.PortraitArt;

/// <summary>
/// What a sitter is set against. Always dim, so the subject holds the light; always in one hue, the
/// picture's accent. The kinds are the gallery a seed draws from, not a menu.
/// </summary>
public static class Backdrop
{
    /// <summary>Gold leaf: a little denser than the gilt of a frame's dots, so it reads as a laid surface.</summary>
    static readonly string[] LeafGround = { " ", ".", "·", ":", "=", "≡", "▒" };

    public enum Kind
    {
        Void, Nimbus, Palimpsest, Drape, Stone, Niche, Smoke, Gilt, Vault, Glass, Landscape, Damask, Diaper, Glory, Thicket, Ossuary, Pyre, Millefleur,
        /// <summary>The ground of an ethnographic plate (<see cref="Plate"/>): an engraver's ruled tone, a little
        /// lighter behind the head. Never drawn at random.</summary>
        Engraved,
        /// <summary>A trial (<see cref="Trial.Nocturne"/>): a moon behind the head, stars, a black skyline. Never drawn at random.</summary>
        Nocturne,
    }

    /// <summary>How often each ground is drawn, in hundredths.</summary>
    static readonly (Kind kind, int w)[] Weights =
    {
        (Kind.Stone, 8), (Kind.Niche, 7), (Kind.Smoke, 6), (Kind.Palimpsest, 5), (Kind.Drape, 5), (Kind.Void, 4), (Kind.Nimbus, 6),
        (Kind.Gilt, 8), (Kind.Vault, 5), (Kind.Glass, 5), (Kind.Landscape, 9), (Kind.Damask, 6), (Kind.Diaper, 5), (Kind.Glory, 5),
        (Kind.Thicket, 5), (Kind.Ossuary, 4), (Kind.Pyre, 4), (Kind.Millefleur, 3),
    };

    /// <summary>The grounds of old painted portraits: a wall, a niche, smoke, an older text, a halo; gold leaf
    /// tooled round a punched halo, a vault of stars, a window of stained glass; a country behind, a cloth of
    /// honour, an illuminated diaper, a glory, a thicket, a charnel wall, a pyre, a millefleur.</summary>
    public static Kind Pick(Rng r)
    {
        int k = r.I(0, 100);
        foreach (var (kind, w) in Weights) { if (k < w) return kind; k -= w; }
        return Kind.Stone;
    }

    static readonly string[] Stars = { " ", " ", ".", "·", ":", "+", "*" };
    static readonly string[] Panes = { " ", ".", "·", "░", "▒", "▓" };

    /// <summary>Paints the whole canvas. (hx, hy) is where the head is, in cells; hr its radius in cells.</summary>
    public static void Paint(Canvas c, Kind kind, Rng r, float hx, float hy, float hr, Hue hue)
    {
        float W = c.W, H = c.H, k = W / 80f;
        var n = c.N;
        float phase = r.R(0, 6.28f);
        switch (kind)
        {
            case Kind.Engraved:
            {
                // Ruled lines, one cell in two, their weight swelling behind the head as an engraver's tone does.
                byte m = c.Mat("engraved", new[] { " ", " ", "·", "-", "─" }, Edge.None, 0, bg: 0.5f);
                c.Paint((float x, float y, ref Px p) =>
                {
                    p.M = m; p.Y = 0.1f; p.P = 0;
                    if ((int)y % 2 == 1) { p.L = 0.02f; return; }
                    float d = MathF.Sqrt((x - hx) * (x - hx) + (y - hy) * (y - hy) * 0.6f) / (W * 0.55f);
                    p.L = 0.08f + 0.3f * MathF.Max(0, 1 - d) + 0.04f * n.Fbm(x * 0.2f, y * 0.2f, 2);
                });
                break;
            }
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
            case Kind.Gilt:
            {
                // Gold leaf laid in squares, the field tooled in a diaper with a punch at each crossing; round
                // the head a burnished halo with incised rays, ringed by incised lines and a row of punches.
                byte leaf = c.Mat("gilt", LeafGround, Edge.None, 0, bg: 0.85f);
                float R = hr * r.R(1.2f, 1.45f), cy = hy - hr * r.R(0.08f, 0.2f);
                float lattice = r.R(3.5f, 5.5f) * k, sq = r.R(5f, 7f) * k, punch = r.R(1.1f, 1.5f) * k;
                int rays = r.Chance(0.6f) ? r.I(24, 40) : 0;
                bool tooled = r.Chance(0.7f);
                c.Paint((float x, float y, ref Px p) =>
                {
                    float dx = x - hx, dy = y - cy, d = MathF.Sqrt(dx * dx + dy * dy);
                    float tex = 0.82f + 0.32f * n.Fbm(x * 0.5f, y * 0.5f, 2);
                    float su = x / sq, sv = y / sq + (MathF.Floor(x / sq) % 2) * 0.5f;
                    float seam = MathF.Min(MathF.Abs(su - MathF.Round(su)), MathF.Abs(sv - MathF.Round(sv))) * sq;
                    if (seam < 0.12f * k) tex *= 0.8f;
                    float L;
                    if (d < R)
                    {
                        float t = d / R, rim = R - d, ang = MathF.Atan2(dy, dx);
                        L = 0.56f * tex;
                        if (rays > 0 && t > 0.3f && t < 0.84f && MathF.Abs(MathF.Sin(ang * rays * 0.5f)) < 0.1f) L *= 0.6f;
                        if (rim < 0.35f * k || MathF.Abs(rim - 2.1f * k) < 0.25f * k) L *= 0.4f;
                        float s = ang * (R - 1.2f * k) / punch;
                        float along = (s - MathF.Round(s)) * punch, across = rim - 1.2f * k;
                        if (along * along + across * across < 0.32f * k * 0.32f * k) L *= 0.3f;
                    }
                    else
                    {
                        L = 0.4f * tex * (1 - 0.3f * Look.Smooth(R, W * 0.8f, d));
                        if (tooled)
                        {
                            float a1 = (x + y) / lattice, a2 = (x - y) / lattice;
                            float f1 = MathF.Abs(a1 - MathF.Round(a1)), f2 = MathF.Abs(a2 - MathF.Round(a2));
                            if (f1 < 0.05f || f2 < 0.05f) L *= 0.62f;
                            if (f1 < 0.14f && f2 < 0.14f) L *= 0.45f;
                        }
                    }
                    p.M = leaf; p.L = L; p.Y = 0.85f; p.P = 0;
                });
                break;
            }
            case Kind.Vault:
            {
                // A vault painted with stars: a deep field, gilt stars set in a loose lattice, two ribs crossing.
                byte m = c.Mat("vault", Stars, Edge.None, 0, bg: 0.7f);
                byte rib = c.Mat("rib", Ramps.Stone, Edge.None, 0, bg: 0.8f);
                float g = r.R(5f, 7f) * k;
                uint salt = (uint)r.I(0, 1 << 20);
                bool ribs = r.Chance(0.6f);
                var (vy, vp) = Look.T(Hue.Purple, 0.9f);
                c.Paint((float x, float y, ref Px p) =>
                {
                    float L = 0.05f + 0.07f * n.Fbm(x * 0.08f, y * 0.08f, 3);
                    p.M = m; p.Y = vy; p.P = vp;
                    int gx = (int)MathF.Floor(x / g), gy2 = (int)MathF.Floor(y / g);
                    uint h = Noise.Hash(gx, gy2, salt);
                    float sx = (gx + 0.2f + 0.6f * (h & 255) / 255f) * g, sy = (gy2 + 0.2f + 0.6f * ((h >> 8) & 255) / 255f) * g;
                    float size = (h >> 16 & 3) == 0 ? 1.1f : 0.6f;
                    float ax = MathF.Abs(x - sx), ay = MathF.Abs(y - sy);
                    if ((ax < size * k && ay < 0.28f * k) || (ay < size * k && ax < 0.28f * k) || (ax + ay < size * 0.55f * k))
                    { L = (h >> 16 & 3) == 0 ? 0.9f : 0.62f; p.Y = 0.95f; p.P = 0; }
                    if (ribs)
                    {
                        float d1 = MathF.Abs((x - hx) - (y - hy) * 0.9f) / 1.35f, d2 = MathF.Abs((x - hx) + (y - hy) * 0.9f) / 1.35f;
                        float dd = MathF.Min(d1, d2);
                        if (dd < 1.1f * k && y < hy) { p.M = rib; L = 0.14f + 0.12f * (1 - dd / (1.1f * k)); p.Y = 0.2f; p.P = 0.1f; }
                    }
                    p.L = L;
                });
                break;
            }
            case Kind.Glass:
            {
                // A lancet of stained glass behind the head, lit from outside: panes in lead, iron bars across.
                byte pane = c.Mat("glass", Panes, Edge.None, 0, bg: 0.9f);
                byte lead = c.Mat("lead", Ramps.Dark, Edge.None, 0, bg: 0.4f);
                float halfw = hr * r.R(1.05f, 1.35f), R = halfw * r.R(1.3f, 1.7f);
                float spring = MathF.Max(hy - hr * 0.6f, 2f * k + MathF.Sqrt(R * R - (R - halfw) * (R - halfw)));
                float fq = r.R(0.15f, 0.22f) / k, bar = r.R(8f, 11f) * k;
                uint salt = (uint)r.I(0, 1 << 20);
                c.Paint((float x, float y, ref Px p) =>
                {
                    float side = MathF.Abs(x - hx) - halfw;
                    float d = y >= spring ? side
                        : MathF.Max(MathF.Max(MathF.Sqrt((x - (hx + R - halfw)) * (x - (hx + R - halfw)) + (y - spring) * (y - spring)) - R,
                                              MathF.Sqrt((x - (hx - R + halfw)) * (x - (hx - R + halfw)) + (y - spring) * (y - spring)) - R), side);
                    if (d > 0)
                    {
                        p.M = lead; p.L = d < 0.6f * k ? 0.16f : 0.03f + 0.03f * n.Fbm(x * 0.3f, y * 0.3f, 2); p.Y = 0; p.P = 0.2f;
                        return;
                    }
                    var (d1, d2, id) = n.Voronoi(x * fq, y * fq * 0.8f);
                    float by = y / bar;
                    if (d2 - d1 < 0.09f || MathF.Abs(by - MathF.Round(by)) * bar < 0.3f * k || d > -0.5f * k)
                    { p.M = lead; p.L = 0.03f; p.Y = 0; p.P = 0.1f; return; }
                    uint h = Noise.Hash((int)id, 3, salt);
                    float lum = (0.22f + 0.3f * (h & 255) / 255f) * (1.15f - 0.45f * Look.Smooth(spring - halfw, H, y));
                    int tint = (int)(h >> 8) % 3;
                    p.M = pane; p.L = lum * (0.85f + 0.3f * n.Fbm(x * 0.7f, y * 0.7f, 2));
                    p.Y = tint == 0 ? 0.85f : 0; p.P = tint == 1 ? 0.9f : 0.05f;
                });
                break;
            }
            case Kind.Landscape: Grounds.Landscape(c, r, hx, hy, hr, hue); break;
            case Kind.Nocturne: Trials.Nocturne(c, r, hx, hy, hr, hue); break;
            case Kind.Damask: Grounds.Damask(c, r, hx, hy, hr, hue); break;
            case Kind.Diaper: Grounds.Diaper(c, r, hx, hy, hr, hue); break;
            case Kind.Glory: Grounds.Glory(c, r, hx, hy, hr, hue); break;
            case Kind.Thicket: Grounds.Thicket(c, r, hx, hy, hr, hue); break;
            case Kind.Ossuary: Grounds.Ossuary(c, r, hx, hy, hr, hue); break;
            case Kind.Pyre: Grounds.Pyre(c, r, hx, hy, hr, hue); break;
            case Kind.Millefleur: Grounds.Millefleur(c, r, hx, hy, hr, hue); break;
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
        // Scratches in the varnish: long, thin, nearly straight, lit, broken here and there.
        int scratches = r.I(0, 4);
        for (int q = 0; q < scratches; q++)
        {
            float x0 = r.R(0, c.W), slope = r.R(-0.25f, 0.25f), y0 = r.R(-0.2f, 0.5f) * c.H, len = r.R(0.35f, 1f) * c.H;
            for (float t = 0; t < len; t += 0.25f)
            {
                float y = y0 + t, x = x0 + slope * t + 0.6f * (n.Fbm(t * 0.05f + q * 7, 2.2f, 2) - 0.5f);
                if (n.Fbm(t * 0.12f + q * 13, 4.4f, 2) < 0.42f) continue;
                int px = (int)(x * Canvas.S), py = (int)(y * Canvas.S);
                if (px < 0 || py < 0 || px >= PW || py >= PH) continue;
                ref Px p = ref c.Px[py * PW + px];
                p.L = MathF.Min(1, p.L + 0.28f); p.Y *= 0.5f; p.P *= 0.5f;
            }
        }
        // Foxing: rust-gold spots where damp got under the varnish.
        int spots = r.I(1, 7);
        for (int q = 0; q < spots; q++)
        {
            float sx = r.R(0, c.W), sy = r.R(0, c.H), rad = r.R(0.6f, 2.2f) * c.W / 80f;
            for (int py = Math.Max(0, (int)((sy - rad - 1) * Canvas.S)); py < Math.Min(PH, (int)((sy + rad + 1) * Canvas.S)); py++)
                for (int px = Math.Max(0, (int)((sx - rad - 1) * Canvas.S)); px < Math.Min(PW, (int)((sx + rad + 1) * Canvas.S)); px++)
                {
                    float x = px * inv, y = py * inv;
                    float d = MathF.Sqrt((x - sx) * (x - sx) + (y - sy) * (y - sy)) / rad + 0.4f * (n.Fbm(x * 0.9f, y * 0.9f, 2) - 0.5f);
                    if (d > 1) continue;
                    ref Px p = ref c.Px[py * PW + px];
                    p.L *= 0.6f + 0.25f * d; p.Y = MathF.Max(p.Y, 0.55f); p.P *= 0.3f;
                }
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
