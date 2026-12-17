#nullable disable
using System.Numerics;
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.PortraitArt;

/// <summary>
/// The grounds added for variety: a country behind the sitter, a cloth of honour, an illuminated diaper,
/// a glory of rays, a thicket, a charnel wall, a pyre, a millefleur. Each paints the whole canvas, dim, so
/// the sitter keeps the light; each is in the three hues, the accent leading. Painted, never stamped: a
/// stamp would stand over the face drawn after it.
/// </summary>
public static class Grounds
{
    static readonly string[] SkyRamp = { " ", " ", ".", "·", "-", "=" };
    static readonly string[] Weave = { " ", ".", ":", "=", "≡", "▒" };
    static readonly string[] Flowers = { " ", " ", ".", "·", "∘", "*", "❋" };
    static readonly string[] Bone = { " ", ".", ":", "o", "O", "0", "@" };
    static float Frac(float v) => v - MathF.Floor(v);
    static float H01(int a, int b, uint salt) => (Noise.Hash(a, b, salt) & 0xFFFF) / 65535f;

    /// <summary>A country seen behind the sitter, as the Flemish painted it: a low horizon, hills paling into
    /// the distance, a road or a river winding toward a tower on a hill, a few trees, a sky light at the horizon.</summary>
    public static void Landscape(Canvas c, Rng r, float hx, float hy, float hr, Hue hue)
    {
        float W = c.W, H = c.H, k = W / 80f;
        var n = c.N;
        byte sky = c.Mat("land-sky", SkyRamp, Edge.None, 0, bg: 0.8f);
        byte far = c.Mat("land-far", Ramps.Far, Edge.None, 0, bg: 0.8f);
        byte near = c.Mat("land-near", Ramps.Grass, Edge.None, 0, bg: 0.8f);
        byte tree = c.Mat("land-tree", Ramps.Foliage, Edge.Contour, 0, bg: 0.8f);
        byte tower = c.Mat("land-tower", Ramps.Stone, Edge.Contour, 0, bg: 0.85f);
        byte path = c.Mat("land-road", Ramps.Sand, Edge.None, 0, bg: 0.8f);
        float y0 = MathF.Min(H * 0.8f, hy + hr * r.R(0.05f, 0.55f));
        var hue2 = hue == Hue.Gold ? Hue.Purple : hue;
        var (sy, sp) = Look.T(hue2, 0.55f);
        float[] off = { r.R(0, 50), r.R(0, 50), r.R(0, 50) };
        float[] amp = { r.R(5f, 10f) * k, r.R(4f, 8f) * k, r.R(2f, 5f) * k };
        float[] fq = { 0.035f / k, 0.05f / k, 0.07f / k };
        float Ridge(int j, float x) => y0 + j * 2.2f * k - amp[j] * n.Fbm(x * fq[j] + off[j], off[j] * 0.3f, 3);
        bool river = r.Chance(0.4f);
        float rx0 = W * r.R(0.2f, 0.8f), rA = r.R(4f, 9f) * k, rF = r.R(0.12f, 0.22f) / k;
        float tx = hx + (r.Chance(0.5f) ? -1 : 1) * W * r.R(0.28f, 0.42f);
        tx = Math.Clamp(tx, 4 * k, W - 4 * k);
        float tBase = Ridge(1, tx) + 0.6f * k, tw = r.R(2.6f, 3.8f) * k, th = r.R(9f, 14f) * k, rh = r.R(3.5f, 6f) * k;
        bool spire = r.Chance(0.6f);
        var trees = new List<(float x, float r, bool cypress)>();
        for (int q = r.I(3, 8); q > 0; q--) trees.Add((r.R(0, W), r.R(1.6f, 3f) * k, r.Chance(0.45f)));
        float lightX = hx + (r.Chance(0.5f) ? -1 : 1) * W * 0.4f;
        c.Paint((float x, float y, ref Px p) =>
        {
            // The tower on its hill, standing against the sky.
            float tdx = MathF.Abs(x - tx);
            if (y < tBase && y > tBase - th && tdx < tw / 2)
            {
                float lit = x < tx == lightX < tx ? 0.2f : 0.1f;
                bool window = tdx < 0.4f * k && MathF.Abs(y - (tBase - th * 0.7f)) < 0.7f * k;
                p.M = tower; p.L = window ? 0.8f : lit * (0.8f + 0.4f * n.Fbm(x * 0.8f, y * 0.8f, 2)); p.Y = window ? 0.9f : 0.2f; p.P = 0.05f;
                return;
            }
            float top = tBase - th;
            if (y <= top && y > top - rh && tdx < (spire ? tw * 0.6f * (y - (top - rh)) / rh : tw * 0.65f))
            {
                bool merlon = !spire && y < top - rh * 0.55f && Frac(x / (0.6f * k)) < 0.5f;
                if (!spire && y < top - rh * 0.55f && !merlon) goto land;
                p.M = tower; p.L = spire ? 0.1f : 0.14f; p.Y = 0.15f; p.P = 0.1f;
                return;
            }
            land:
            // The hills, the farthest first, each nearer one darker; the road or the river across the nearest.
            for (int j = 2; j >= 0; j--)
            {
                float ry = Ridge(j, x);
                if (y < ry) continue;
                if (j == 2)
                {
                    foreach (var (txx, tr, cy) in trees)
                    {
                        float base0 = Ridge(2, txx);
                        float dx = x - txx, dy = y - (base0 - (cy ? 2.2f : 1.2f) * tr);
                        if (cy ? dx * dx / (0.16f * tr * tr) + dy * dy / (4.8f * tr * tr) < 1 : dx * dx + dy * dy < tr * tr)
                        { p.M = tree; p.L = 0.05f + 0.07f * n.Fbm(x * 1.2f, y * 1.2f, 2); p.Y = 0.1f; p.P = sp * 0.5f; return; }
                    }
                    float depth = Math.Clamp((y - y0) / MathF.Max(1, H - y0), 0, 1);
                    float cx = rx0 + rA * MathF.Sin(y * rF + off[2]) * (0.3f + depth);
                    float rw = (0.3f + (river ? 3.2f : 2.4f) * depth) * k;
                    if (MathF.Abs(x - cx) < rw)
                    {
                        p.M = path;
                        if (river) { p.L = 0.5f + 0.14f * MathF.Sin(x * 1.3f + y * 0.4f); p.Y = sy * 0.4f; p.P = MathF.Max(sp, 0.5f); }
                        else { p.L = 0.5f + 0.1f * n.Fbm(x, y, 2); p.Y = 0.7f; p.P = 0; }
                        return;
                    }
                    p.M = near; p.L = (0.3f + 0.22f * n.Fbm(x * 0.3f, y * 0.3f, 3)) * (1 - 0.3f * depth); p.Y = 0.6f; p.P = 0.05f;
                    return;
                }
                p.M = far; p.L = j == 0 ? 0.36f + 0.1f * n.Fbm(x * 0.2f, y * 0.2f, 2) : 0.24f + 0.1f * n.Fbm(x * 0.25f, y * 0.25f, 2);
                p.Y = sy * (j == 0 ? 0.5f : 0.3f); p.P = sp * (j == 0 ? 1f : 0.7f);
                return;
            }
            // The sky: light at the horizon, a few long clouds.
            float t = Look.Smooth(0, y0, y);
            float cloud = Look.Smooth(0.56f, 0.74f, n.Fbm(x * 0.035f / k + 7, y * 0.16f / k, 3)) * (1 - 0.5f * t);
            p.M = sky; p.L = 0.22f + 0.5f * t * t + 0.2f * cloud; p.Y = sy * (0.4f + 0.6f * t); p.P = sp * (0.6f + 0.4f * t);
        });
    }

    /// <summary>A cloth of honour hung behind the sitter: a woven ogee lattice with a pomegranate in each
    /// cell, the pattern in gold on a ground of the accent, the cloth falling in folds.</summary>
    public static void Damask(Canvas c, Rng r, float hx, float hy, float hr, Hue hue)
    {
        float W = c.W, H = c.H, k = W / 80f;
        var n = c.N;
        byte m = c.Mat("damask", Weave, Edge.None, 0, bg: 0.85f);
        float tw = r.R(9f, 13f) * k, th = tw * r.R(1.2f, 1.45f), amp = r.R(0.18f, 0.26f);
        float ff = r.R(0.25f, 0.4f) / k, phase = r.R(0, 6.28f);
        var ground = hue == Hue.Gold ? Hue.Purple : hue;
        var (gy, gp) = Look.T(ground, 0.8f);
        c.Paint((float x, float y, ref Px p) =>
        {
            float s = x / tw, t = y / th;
            float f1 = s + amp * MathF.Sin(t * MathF.Tau), f2 = s - amp * MathF.Sin(t * MathF.Tau);
            float d = MathF.Min(MathF.Abs(f1 - MathF.Round(f1)), MathF.Abs(f2 - MathF.Round(f2))) * tw;
            // The motif at the nearer of the two offset grids of cells.
            float ax = s - (MathF.Floor(s) + 0.5f), ay = t - (MathF.Floor(t - 0.25f) + 0.75f);
            float bx = s - MathF.Round(s), by = t - (MathF.Floor(t + 0.25f) + 0.25f);
            float ux = MathF.Abs(ay) < MathF.Abs(by) ? ax : bx, uy = MathF.Abs(ay) < MathF.Abs(by) ? ay : by;
            float mx = ux * tw, my = uy * th;
            float ang = MathF.Atan2(my, mx), rr = MathF.Sqrt(mx * mx + my * my);
            float bloom = 0.2f * tw * (0.8f + 0.2f * MathF.Cos(6 * ang));
            bool crown = my < -0.18f * tw && my > -0.32f * tw && MathF.Abs(mx) < 0.12f * tw * (1 + MathF.Cos(mx / tw * 60) * 0.3f);
            float fold = 0.5f + 0.5f * MathF.Sin((x + 5 * n.Fbm(x * 0.03f, y * 0.03f, 2)) * ff + phase);
            float shade = 0.55f + 0.55f * fold;
            p.M = m;
            if (rr < bloom || crown)
            {
                bool seed = rr < bloom * 0.45f && Frac((mx + my) / (0.9f * k)) < 0.4f;
                p.L = (seed ? 0.3f : 0.56f) * shade; p.Y = 0.85f; p.P = 0;
            }
            else if (d < 0.45f * k) { p.L = 0.44f * shade; p.Y = 0.8f; p.P = 0; }
            else { p.L = (0.16f + 0.06f * n.Fbm(x * 0.6f, y * 0.6f, 2)) * shade; p.Y = gy; p.P = gp; }
        });
    }

    /// <summary>The ground of an illumination: a chequer of gold and colour, each square with a small cross or a dot.</summary>
    public static void Diaper(Canvas c, Rng r, float hx, float hy, float hr, Hue hue)
    {
        float W = c.W, H = c.H, k = W / 80f;
        var n = c.N;
        byte m = c.Mat("diaper", Weave, Edge.None, 0, bg: 0.85f);
        float q = r.R(3.6f, 5.2f) * k;
        bool lozenge = r.Chance(0.5f);
        var col = hue == Hue.Gold ? Hue.Purple : hue;
        var (cy, cp) = Look.T(col, 0.85f);
        c.Paint((float x, float y, ref Px p) =>
        {
            float u = lozenge ? (x + y) / (q * 1.41f) : x / q, v = lozenge ? (x - y) / (q * 1.41f) : y / q;
            int iu = (int)MathF.Floor(u), iv = (int)MathF.Floor(v);
            float fu = u - iu - 0.5f, fv = v - iv - 0.5f;
            bool gold = ((iu + iv) & 1) == 0;
            float edge = 0.5f - MathF.Max(MathF.Abs(fu), MathF.Abs(fv));
            float tex = 0.85f + 0.3f * n.Fbm(x * 0.5f, y * 0.5f, 2);
            p.M = m;
            if (edge < 0.07f) { p.L = 0.04f; p.Y = 0.3f; p.P = 0.2f; return; }
            bool mark = gold ? MathF.Abs(fu) + MathF.Abs(fv) < 0.13f : (MathF.Abs(fu) < 0.05f || MathF.Abs(fv) < 0.05f) && MathF.Abs(fu) + MathF.Abs(fv) < 0.3f;
            if (gold) { p.L = (mark ? 0.14f : 0.48f) * tex; p.Y = 0.85f; p.P = 0; }
            else { p.L = (mark ? 0.55f : 0.22f) * tex; p.Y = mark ? 0.6f : cy; p.P = mark ? 0 : cp; }
        });
    }

    /// <summary>A glory: rays from behind the head, straight ones and flaming ones in turn, fading outward.</summary>
    public static void Glory(Canvas c, Rng r, float hx, float hy, float hr, Hue hue)
    {
        float W = c.W, H = c.H, k = W / 80f;
        var n = c.N;
        byte m = c.Mat("glory", Look.Rays, Edge.None, 0, bg: 0.85f);
        float cx = hx, cyy = hy - hr * r.R(0.1f, 0.35f);
        int rays = r.I(9, 18) * 2;
        float wave = r.R(0.2f, 0.45f), wf = r.R(0.25f, 0.45f) / k, rot = r.R(0, 6.28f);
        var (ty, tp) = Look.T(hue == Hue.Grey ? Hue.Gold : hue, 0.85f);
        c.Paint((float x, float y, ref Px p) =>
        {
            float dx = x - cx, dy = y - cyy, d = MathF.Sqrt(dx * dx + dy * dy);
            float a = MathF.Atan2(dy, dx) * rays / MathF.Tau + rot;
            int which = (int)MathF.Floor(a);
            bool flame = (which & 1) == 1;
            float fa = a - which - 0.5f;
            if (flame) fa += wave * 0.35f * MathF.Sin(d * wf);
            float width = (flame ? 0.3f : 0.12f) * Look.Smooth(0, hr * 0.6f, d) * (flame ? 1 - 0.5f * Look.Smooth(hr, W * 0.7f, d) : 1);
            bool on = MathF.Abs(fa) < width;
            float fade = MathF.Exp(-d / (W * 0.55f));
            float glow = 0.12f * MathF.Exp(-d * d / (hr * hr * 2.5f));
            p.M = m;
            p.L = 0.06f + 0.04f * n.Fbm(x * 0.2f, y * 0.2f, 2) + 1.6f * glow + (on ? (flame ? 0.5f : 0.66f) * (0.35f + 0.65f * fade) : 0);
            p.Y = on || glow > 0.05f ? ty : ty * 0.3f; p.P = on || glow > 0.05f ? tp : tp * 0.3f;
        });
    }

    /// <summary>A thicket at dusk: trunks in three ranks, the far ones pale in the mist, the near black with a lit
    /// edge; mist low between them; and somewhere in the dark a pair of eyes.</summary>
    public static void Thicket(Canvas c, Rng r, float hx, float hy, float hr, Hue hue)
    {
        float W = c.W, H = c.H, k = W / 80f;
        var n = c.N;
        byte bark = c.Mat("thicket", Ramps.Bark, Edge.None, 0, bg: 0.8f);
        byte mist = c.Mat("thicket-mist", Look.Dust, Edge.None, 0, bg: 0.7f);
        uint salt = (uint)r.I(0, 1 << 20);
        float[] sp = { r.R(5f, 7f) * k, r.R(8f, 11f) * k, r.R(13f, 18f) * k };
        float[] tw = { r.R(1f, 1.6f) * k, r.R(2f, 3f) * k, r.R(3.5f, 5.5f) * k };
        float[] off = { r.R(0, 30), r.R(0, 30), r.R(0, 30) };
        float lean = r.R(-0.08f, 0.08f), ls = r.Chance(0.5f) ? 1 : -1;
        var (my, mp) = Look.T(hue, 0.6f);
        var eyes = new List<Vector2>();
        for (int q = r.I(1, 3); q > 0; q--)
        {
            float ex = r.Chance(0.5f) ? r.R(0.06f, 0.28f) * W : r.R(0.72f, 0.94f) * W;
            eyes.Add(new Vector2(ex, r.R(0.3f, 0.75f) * H));
        }
        var eh = Look.T(r.Chance(0.5f) ? Hue.Gold : Hue.Purple, 0.95f);
        c.Paint((float x, float y, ref Px p) =>
        {
            foreach (var e in eyes)
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    float ddx = x - (e.X + sd * 1.1f * k), ddy = y - e.Y;
                    if (ddx * ddx * 0.8f + ddy * ddy < 0.22f * k * k) { p.M = mist; p.L = 0.95f; p.Y = eh.y; p.P = eh.p; return; }
                }
            for (int j = 2; j >= 0; j--)
            {
                float xx = x + off[j] * k + lean * (y - H / 2) * (j + 1) * 0.5f;
                int col = (int)MathF.Floor(xx / sp[j]);
                float h1 = H01(col, j, salt), h2 = H01(col, j + 7, salt);
                if (h2 < 0.2f) continue;
                float centre = (col + 0.5f + 0.5f * (h1 - 0.5f)) * sp[j];
                float w = tw[j] * (0.7f + 0.6f * h2) * (1 + 0.15f * MathF.Sin(y * 0.2f + col));
                float u = (xx - centre) / (w / 2);
                if (MathF.Abs(u) > 1) continue;
                float lit = u * ls > 0.45f ? 1.6f : 1f;
                float barkT = 0.8f + 0.4f * n.Fbm(x * 0.9f, y * 0.12f, 2);
                float L = j == 2 ? 0.13f * lit : j == 1 ? 0.24f * lit : 0.4f;
                p.M = bark; p.L = L * barkT; p.Y = my * (j == 0 ? 0.6f : 0.2f); p.P = mp * (j == 0 ? 0.8f : 0.3f);
                return;
            }
            float low = Look.Smooth(H * 0.35f, H, y);
            float drift = n.Fbm(x * 0.04f / k + 3, y * 0.09f / k, 3);
            p.M = mist; p.L = 0.12f + 0.42f * low * drift + 0.1f * Look.Smooth(H * 0.6f, 0, y); p.Y = my; p.P = mp;
        });
    }

    /// <summary>A charnel wall: skulls stacked in courses with a row of long bones between, lit from one side.</summary>
    public static void Ossuary(Canvas c, Rng r, float hx, float hy, float hr, Hue hue)
    {
        float W = c.W, H = c.H, k = W / 80f;
        var n = c.N;
        byte bone = c.Mat("ossuary", Bone, Edge.None, 0, bg: 0.8f);
        byte dark = c.Mat("ossuary-dark", Ramps.Dark, Edge.None, 0, bg: 0.5f);
        float sw = r.R(5.5f, 7.5f) * k, sh = sw * r.R(1.05f, 1.2f);
        uint salt = (uint)r.I(0, 1 << 20);
        float lx = hx + (r.Chance(0.5f) ? -1 : 1) * W * r.R(0.3f, 0.5f), ly = hy - H * r.R(0.1f, 0.3f);
        var (dy0, dp0) = Look.T(hue == Hue.Gold ? Hue.Purple : hue, 0.7f);
        c.Paint((float x, float y, ref Px p) =>
        {
            int row = (int)MathF.Floor(y / sh);
            float xx = x + (row & 1) * sw * 0.5f;
            int col = (int)MathF.Floor(xx / sw);
            float h = H01(col, row, salt), h2 = H01(col + 99, row, salt);
            float u = (xx / sw - col - 0.5f - 0.08f * (h - 0.5f)) * (0.92f + 0.16f * h2), v = y / sh - row;
            float light = MathF.Max(0.5f, 1 - MathF.Sqrt((x - lx) * (x - lx) + (y - ly) * (y - ly)) / (W * 1.6f));
            float tone = (0.75f + 0.45f * h) * light;
            p.Y = 0.3f; p.P = 0.05f;
            // The long bones laid along the course under the skulls.
            if (v > 0.86f)
            {
                float bu = Frac((x + row * 3.1f * k) / (sw * 1.6f));
                bool knob = bu < 0.08f || bu > 0.92f;
                bool gap = bu < 0.02f || bu > 0.98f;
                float vv = (v - 0.93f) / 0.07f;
                if (gap || MathF.Abs(vv) > (knob ? 1.1f : 0.6f)) { p.M = dark; p.L = 0.015f; p.Y = dy0; p.P = dp0; return; }
                p.M = bone; p.L = 0.5f * tone * (1 - 0.3f * vv * vv); return;
            }
            float cr = (u * u) / (0.42f * 0.42f) + (v - 0.4f) * (v - 0.4f) / (0.36f * 0.36f);
            bool jaw = MathF.Abs(u) < 0.26f - 0.1f * Look.Smooth(0.72f, 0.84f, v) && v > 0.55f && v < 0.84f;
            if (cr > 1 && !jaw) { p.M = dark; p.L = 0.012f + 0.01f * n.Fbm(x, y, 2); p.Y = dy0; p.P = dp0; return; }
            // Sockets, the nose, the teeth: dark in the bone.
            float ex = (MathF.Abs(u) - 0.17f) / 0.12f, ey = (v - 0.5f) / 0.1f;
            bool socket = ex * ex + ey * ey < 1;
            bool nose = v > 0.6f && v < 0.7f && MathF.Abs(u) < 0.05f * (v - 0.6f) / 0.1f + 0.01f;
            bool teeth = v > 0.74f && v < 0.82f && (MathF.Abs(MathF.Sin(u * MathF.PI * 11)) < 0.25f || MathF.Abs(v - 0.78f) < 0.008f);
            if (socket || nose) { p.M = dark; p.L = 0.01f; p.Y = dy0; p.P = dp0; return; }
            float dome = 1 - 0.35f * Look.Smooth(0.2f, 1f, cr) + 0.25f * Look.Smooth(0.3f, 0.05f, v);
            p.M = bone; p.L = (teeth ? 0.18f : 0.56f) * tone * dome * (0.85f + 0.3f * n.Fbm(x * 0.7f, y * 0.7f, 2));
        });
    }

    /// <summary>A pyre below the frame: tongues of fire licking up the sides, smoke above, embers.</summary>
    public static void Pyre(Canvas c, Rng r, float hx, float hy, float hr, Hue hue)
    {
        float W = c.W, H = c.H, k = W / 80f;
        var n = c.N;
        byte fire = c.Mat("pyre", Ramps.Flame, Edge.None, 0, bg: 0.85f);
        byte smoke = c.Mat("pyre-smoke", Look.Dust, Edge.None, 0, bg: 0.7f);
        float o1 = r.R(0, 40), o2 = r.R(0, 40), height = r.R(0.45f, 0.7f);
        uint salt = (uint)r.I(0, 1 << 20);
        var (sy, sp) = Look.T(hue == Hue.Gold ? Hue.Purple : hue, 0.7f);
        c.Paint((float x, float y, ref Px p) =>
        {
            float t = (H - y) / H;
            float warp = n.Fbm(x * 0.05f / k + o2, y * 0.05f / k, 2);
            float tongue = n.Fbm(x * 0.11f / k + o1 + 0.8f * warp, y * 0.045f / k + 1.5f * warp, 3);
            float flame = Look.Smooth(0.3f, 0.62f, tongue + 0.62f - t / height);
            int ex = (int)(x / (0.8f * k)), ey = (int)(y / (0.8f * k));
            bool ember = t < height * 1.6f && t > height * 0.6f && H01(ex, ey, salt) > 0.993f;
            if (ember) { p.M = fire; p.L = 0.7f; p.Y = 0.9f; p.P = 0; return; }
            if (flame > 0.05f)
            {
                float core = Look.Smooth(0.6f, 1f, flame) * (1 - Look.Smooth(0, height, t));
                p.M = fire; p.L = 0.12f + 0.45f * flame + 0.25f * core; p.Y = 0.75f + 0.2f * core; p.P = 0;
                return;
            }
            float sm = Look.Smooth(0.45f, 0.8f, n.Fbm(x * 0.05f / k + 9, y * 0.04f / k - 4 * warp, 3)) * Look.Smooth(height * 0.6f, 1f, t);
            p.M = smoke; p.L = 0.04f + 0.22f * sm + 0.1f * Look.Smooth(height, 0, t); p.Y = sy; p.P = sp;
        });
    }

    /// <summary>Millefleur, as on a tapestry: a dark ground strewn with small flowers and sprigs.</summary>
    public static void Millefleur(Canvas c, Rng r, float hx, float hy, float hr, Hue hue)
    {
        float W = c.W, H = c.H, k = W / 80f;
        var n = c.N;
        byte m = c.Mat("millefleur", Flowers, Edge.None, 0, bg: 0.8f);
        float g = r.R(3.6f, 4.8f) * k;
        uint salt = (uint)r.I(0, 1 << 20);
        var (gy, gp) = Look.T(hue == Hue.Gold ? Hue.Purple : hue, 0.8f);
        c.Paint((float x, float y, ref Px p) =>
        {
            int ix = (int)MathF.Floor(x / g), iy = (int)MathF.Floor(y / g);
            p.M = m; p.L = 0.1f + 0.08f * n.Fbm(x * 0.15f, y * 0.15f, 2); p.Y = gy; p.P = gp;
            for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    int cx = ix + ox, cy = iy + oy;
                    float h = H01(cx, cy, salt);
                    if (h < 0.3f) continue;
                    float fx = (cx + 0.2f + 0.6f * H01(cx, cy + 50, salt)) * g, fy = (cy + 0.2f + 0.6f * H01(cx + 50, cy, salt)) * g;
                    float dx = x - fx, dy = y - fy, d = MathF.Sqrt(dx * dx + dy * dy), a = MathF.Atan2(dy, dx);
                    if (h > 0.62f)
                    {
                        float rr = 1.35f * k * (0.45f + 0.55f * MathF.Abs(MathF.Cos(2.5f * a + h * 9)));
                        if (d < rr)
                        {
                            int kind = (int)(h * 97) % 3;
                            bool heart = d < 0.38f * k;
                            p.L = heart ? 0.34f : 0.78f;
                            (p.Y, p.P) = kind == 0 ? (0.85f, 0f) : kind == 1 ? (0f, 0.75f) : (0.15f, 0.1f);
                            return;
                        }
                    }
                    else
                    {
                        // A sprig: a leaf on a short stem.
                        float ang = h * 20, lx = dx * MathF.Cos(ang) + dy * MathF.Sin(ang), ly = -dx * MathF.Sin(ang) + dy * MathF.Cos(ang);
                        if (lx * lx / (2f * k * k) + ly * ly / (0.2f * k * k) < 1) { p.L = 0.4f; p.Y = 0.2f; p.P = 0.15f; return; }
                    }
                }
        });
    }
}
