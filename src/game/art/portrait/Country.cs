#nullable disable
using System.Collections.Generic;
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.PortraitArt;

/// <summary>
/// The country seen behind a sitter (<see cref="Backdrop.Kind.Landscape"/>), as the old masters painted one past a
/// shoulder. It used to be one picture, hills and a tower on a hill, and every landscape ground was that tower; now
/// each is put together from the backdrop's own stream out of four choices, so a seed is still one country:
/// <list type="bullet">
/// <item>the lay of the land: rolling hills, mountains with snow on them, a flat plain, a lake or the sea to a far
/// shore, a valley a river comes out of, crags and mesas;</item>
/// <item>what stands in it, if anything: a tower, a castle, a church, a windmill, a ruin, a town, standing stones, a
/// gallows, one great tree;</item>
/// <item>the sky: clear, clouded, a storm with rain or lightning, a sun going down, a moon with stars;</item>
/// <item>the trees: none, a few, a grove, a line of forest; birds, now and then.</item>
/// </list>
/// How often a landscape is the ground at all is <see cref="Backdrop"/>'s, and unchanged. Everything is painted, in
/// the three hues, and dim, so the sitter keeps the light.
/// </summary>
public static class Country
{
    public enum Lay { Hills, Mountains, Plain, Water, Valley, Crags }
    public enum Mark { None, Tower, Castle, Church, Mill, Ruin, Town, Stones, Gallows, Oak }
    public enum Weather { Clear, Clouds, Storm, Dusk, Moon }
    public enum Planting { None, Scattered, Grove, Forest }

    static readonly (Lay v, int w)[] Lays = { (Lay.Hills, 24), (Lay.Mountains, 18), (Lay.Plain, 14), (Lay.Water, 18), (Lay.Valley, 14), (Lay.Crags, 12) };
    static readonly (Mark v, int w)[] Marks =
    {
        (Mark.None, 12), (Mark.Tower, 10), (Mark.Castle, 12), (Mark.Church, 11), (Mark.Mill, 10), (Mark.Ruin, 11),
        (Mark.Town, 12), (Mark.Stones, 8), (Mark.Gallows, 6), (Mark.Oak, 8),
    };
    static readonly (Weather v, int w)[] Skies = { (Weather.Clear, 18), (Weather.Clouds, 30), (Weather.Storm, 16), (Weather.Dusk, 20), (Weather.Moon, 16) };
    static readonly (Planting v, int w)[] Plantings = { (Planting.None, 20), (Planting.Scattered, 40), (Planting.Grove, 24), (Planting.Forest, 16) };

    static T Of<T>(Rng r, (T v, int w)[] table)
    {
        int total = 0;
        foreach (var (_, w) in table) total += w;
        int k = r.I(0, total);
        foreach (var (v, w) in table) { if (k < w) return v; k -= w; }
        return table[0].v;
    }

    static readonly string[] SkyRamp = { " ", " ", ".", "·", "-", "=" };
    static float Frac(float v) => v - MathF.Floor(v);
    static float H01(int a, int b, uint salt) => (Noise.Hash(a, b, salt) & 0xFFFF) / 65535f;

    // A piece of what stands in the country: a box, a gable (a triangle on its base), a line, a disc; a hole is cut
    // out of whatever the other pieces fill.
    enum Shape : byte { Box, Gable, Line, Disc }
    readonly record struct Piece(Shape S, float A, float B, float C, float D, float E, float L, bool Lit = false, bool Hole = false, float Jag = 0);

    static bool Inside(in Piece q, float x, float y, uint salt)
    {
        switch (q.S)
        {
            case Shape.Box:
            {
                // A, B: left and right; C, D: top and bottom. Jag breaks the top, a column at a time (a ruin).
                if (x < q.A || x > q.B || y > q.D) return false;
                float top = q.C;
                if (q.Jag > 0) top += q.Jag * H01((int)MathF.Floor(x * 1.6f), 7, salt);
                return y >= top;
            }
            case Shape.Gable:
            {
                // A: the apex's x, B: its half width at the base, C: the apex's y, D: the base's y.
                if (y < q.C || y > q.D) return false;
                return MathF.Abs(x - q.A) <= q.B * (y - q.C) / MathF.Max(0.01f, q.D - q.C);
            }
            case Shape.Line:
            {
                // From (A, B) to (C, D), E thick.
                float dx = q.C - q.A, dy = q.D - q.B, l2 = dx * dx + dy * dy;
                float t = l2 > 0 ? Math.Clamp(((x - q.A) * dx + (y - q.B) * dy) / l2, 0, 1) : 0;
                float ex = x - (q.A + t * dx), ey = y - (q.B + t * dy);
                return ex * ex + ey * ey <= q.E * q.E;
            }
            default:
            {
                float dx = x - q.A, dy = y - q.B;
                return dx * dx + dy * dy <= q.C * q.C;
            }
        }
    }

    /// <summary>Paints the country over the whole canvas, and says what it painted (for the gallery's caption).</summary>
    public static string Paint(Canvas c, Rng r, float hx, float hy, float hr, Hue hue)
    {
        float W = c.W, H = c.H, k = W / 80f;
        var n = c.N;
        var lay = Of(r, Lays);
        var mark = Of(r, Marks);
        var weather = Of(r, Skies);
        var planting = Of(r, Plantings);
        uint salt = r.U();

        // The far and the middle ground are outlined (a contour where they meet the sky and each other), so the lay of
        // the land reads as a line and not as a band of dots; under the figure's depth, so the figure keeps its own.
        byte sky = c.Mat("land-sky", SkyRamp, Edge.None, 0, bg: 0.8f);
        byte far = c.Mat("land-far", lay == Lay.Crags ? Ramps.Rock : Ramps.Far, Edge.Contour, 1, bg: 0.8f);
        byte mid = c.Mat("land-mid", lay == Lay.Crags ? Ramps.Rock : Ramps.Far, Edge.Contour, 1, bg: 0.8f);
        byte near = c.Mat("land-near", lay == Lay.Crags ? Ramps.Gravel : lay == Lay.Plain ? Ramps.Wheat : Ramps.Grass, Edge.None, 1, bg: 0.8f);
        byte snow = c.Mat("land-snow", Ramps.Snow, Edge.Contour, 1, bg: 0.8f);
        byte water = c.Mat("land-water", Ramps.Water, Edge.None, 1, bg: 0.8f);
        byte tree = c.Mat("land-tree", Ramps.Foliage, Edge.Contour, 1, bg: 0.8f);
        byte stone = c.Mat("land-tower", Ramps.Stone, Edge.Contour, 1, bg: 0.85f);
        byte path = c.Mat("land-road", Ramps.Sand, Edge.None, 1, bg: 0.8f);

        // The horizon, under the head or about the shoulders; a plain's lies lower, a mountain's higher.
        float y0 = MathF.Min(H * 0.8f, hy + hr * r.R(0.05f, 0.55f) + lay switch { Lay.Plain => 3 * k, Lay.Mountains => -2 * k, _ => 0 });
        var hue2 = hue == Hue.Gold ? Hue.Purple : hue;
        var (sy, sp) = Look.T(hue2, 0.55f);
        float dark = weather switch { Weather.Moon => 0.55f, Weather.Storm => 0.72f, Weather.Dusk => 0.85f, _ => 1f };
        // The sky's light at the horizon: the land is a silhouette against it, the far ridge a little lighter (the air
        // between), the middle one darker, so each shows against the one behind it at every hour.
        float horizon = weather switch { Weather.Moon => 0.3f, Weather.Storm => 0.46f, Weather.Dusk => 0.72f, _ => 0.72f };

        // The three ridges, the farthest first (j = 0), each nearer one lower on the picture.
        float[] off = { r.R(0, 50), r.R(0, 50), r.R(0, 50) };
        float[] amp = lay switch
        {
            Lay.Mountains => new[] { r.R(17f, 26f) * k, r.R(4f, 8f) * k, r.R(2f, 4f) * k },
            Lay.Plain => new[] { r.R(1f, 3f) * k, r.R(0.6f, 1.6f) * k, r.R(0.4f, 1.2f) * k },
            Lay.Water => new[] { r.R(1.5f, 5f) * k, 0, r.R(1f, 3f) * k },
            Lay.Crags => new[] { r.R(8f, 14f) * k, r.R(3f, 6f) * k, r.R(1.5f, 4f) * k },
            _ => new[] { r.R(5f, 10f) * k, r.R(4f, 8f) * k, r.R(2f, 5f) * k },
        };
        float[] fq = { 0.035f / k, 0.05f / k, 0.07f / k };
        float vx = W * r.R(0.25f, 0.75f);                  // where a valley opens
        float shore = y0 + (H - y0) * r.R(0.35f, 0.65f);   // where a lake's near shore is
        float mesa = r.R(0.42f, 0.52f);
        float Ridge(int j, float x)
        {
            float b = y0 + j * 2.2f * k;
            switch (lay)
            {
                case Lay.Mountains when j == 0:
                    return b - amp[0] * (0.12f + 0.88f * Look.Smooth(0.2f, 0.9f, n.Ridged(x * fq[0] * 1.3f + off[0], off[0] * 0.3f, 4)));
                case Lay.Crags when j == 0:
                {
                    // Mesas: flat tops, steep sides, in steps.
                    float h = n.Fbm(x * fq[0] * 0.8f + off[0], off[0] * 0.3f, 3);
                    float step = Look.Smooth(mesa - 0.03f, mesa + 0.01f, h) + 0.6f * Look.Smooth(mesa + 0.12f, mesa + 0.15f, h);
                    return b - amp[0] * (0.15f + 0.6f * step) - 0.6f * k * n.Fbm(x * 0.4f, 3, 2);
                }
                case Lay.Valley when j <= 1:
                {
                    // Both sides rise from where the valley opens.
                    float s = MathF.Pow(MathF.Min(1, MathF.Abs(x - vx) / (W * 0.45f)), 1.2f);
                    return b - amp[j] * (0.2f + 1.3f * s) - amp[j] * 0.4f * n.Fbm(x * fq[j] + off[j], off[j] * 0.3f, 3);
                }
                case Lay.Water when j == 1:
                    return y0 + 0.3f * k;                  // the far shore's waterline
                case Lay.Water when j == 2:
                    return shore + 0.8f * k - amp[2] * n.Fbm(x * fq[2] + off[2], off[2] * 0.3f, 3);
                default:
                    return b - amp[j] * n.Fbm(x * fq[j] + off[j], off[j] * 0.3f, 3);
            }
        }
        float snowLine = y0 - amp[0] * r.R(0.45f, 0.62f);

        // A road or a river toward the horizon; a valley always has its river, a lake none.
        bool river = lay == Lay.Valley || (lay != Lay.Water && r.Chance(0.4f));
        bool road = !river && lay != Lay.Water && r.Chance(0.55f);
        float rx0 = lay == Lay.Valley ? vx : W * r.R(0.2f, 0.8f), rA = r.R(4f, 9f) * k, rF = r.R(0.12f, 0.22f) / k;

        // The light: from one side; at dusk the sun stands low on that side, under a moon the moon is high on it.
        float lightX = hx + (r.Chance(0.5f) ? -1 : 1) * W * r.R(0.3f, 0.42f);
        lightX = Math.Clamp(lightX, 3 * k, W - 3 * k);
        float sunY = weather == Weather.Dusk ? y0 - r.R(1f, 5f) * k : r.R(0.08f, 0.24f) * H;
        float sunR = (weather == Weather.Dusk ? r.R(2.2f, 3.2f) : r.R(1.5f, 2.3f)) * k;
        bool crescent = r.Chance(0.5f);
        float crescentDx = r.R(0.35f, 0.6f) * sunR * (r.Chance(0.5f) ? -1 : 1);
        bool rain = weather == Weather.Storm && r.Chance(0.55f);
        var bolt = new List<(float x, float y)>();
        if (weather == Weather.Storm && r.Chance(0.45f))
        {
            float bx = hx + (r.Chance(0.5f) ? -1 : 1) * W * r.R(0.25f, 0.45f), by = 0;
            while (by < y0) { bolt.Add((bx, by)); bx += r.R(-1.6f, 1.6f) * k; by += r.R(1.2f, 2.6f) * k; }
            bolt.Add((bx, y0));
        }

        // What stands in the country, on the middle ridge (on a lake, at the far shore's waterline, smaller), on one
        // side. Its foot is cut by the ground it stands in, so it never floats on a slope.
        float mx = Math.Clamp(hx + (r.Chance(0.5f) ? -1 : 1) * W * r.R(0.28f, 0.42f), 5 * k, W - 5 * k);
        float s1 = (lay == Lay.Water ? r.R(0.55f, 0.75f) : r.R(0.85f, 1.15f)) * k;
        float Base(float x) => Ridge(1, x) + 0.6f * s1;
        var pieces = new List<Piece>();
        bool windowsLit = weather is Weather.Dusk or Weather.Moon || r.Chance(0.25f);
        void Tower(float x, float w, float h, bool spire, float hSpire, bool window = true)
        {
            float b = Base(x);
            pieces.Add(new Piece(Shape.Box, x - w / 2, x + w / 2, b - h, b + 2 * s1, 0, 0.16f));
            if (spire) pieces.Add(new Piece(Shape.Gable, x, w * 0.62f, b - h - hSpire, b - h, 0, 0.12f));
            else
                for (float m = x - w / 2; m < x + w / 2 - 0.2f * s1; m += 1.2f * s1)
                    pieces.Add(new Piece(Shape.Box, m, MathF.Min(m + 0.6f * s1, x + w / 2), b - h - 1.1f * s1, b - h, 0, 0.16f));
            if (window && windowsLit)
                pieces.Add(new Piece(Shape.Box, x - 0.3f * s1, x + 0.3f * s1, b - h * 0.72f - 0.5f * s1, b - h * 0.72f + 0.4f * s1, 0, 0.8f, Lit: true));
        }
        void House(float x, float w, float h, float roof)
        {
            float b = Base(x);
            pieces.Add(new Piece(Shape.Box, x - w / 2, x + w / 2, b - h, b + 2 * s1, 0, 0.18f));
            pieces.Add(new Piece(Shape.Gable, x, w * 0.62f, b - h - roof, b - h, 0, 0.1f));
            if (windowsLit && r.Chance(0.55f))
            {
                float wx = x + r.R(-0.25f, 0.25f) * w;
                pieces.Add(new Piece(Shape.Box, wx - 0.3f * s1, wx + 0.3f * s1, b - h * 0.6f - 0.35f * s1, b - h * 0.6f + 0.35f * s1, 0, 0.78f, Lit: true));
            }
        }
        float Side() => mx < hx ? -1 : 1;   // away from the sitter
        switch (mark)
        {
            case Mark.Tower:
                Tower(mx, r.R(2.6f, 3.8f) * s1, r.R(9f, 14f) * s1, r.Chance(0.6f), r.R(3.5f, 6f) * s1);
                break;
            case Mark.Castle:
            {
                float half = r.R(5f, 8f) * s1, wall = r.R(3.5f, 5.5f) * s1;
                float b = Base(mx);
                pieces.Add(new Piece(Shape.Box, mx - half, mx + half, b - wall, b + 2 * s1, 0, 0.15f));
                for (float m = mx - half; m < mx + half; m += 1.3f * s1)
                    pieces.Add(new Piece(Shape.Box, m, MathF.Min(m + 0.65f * s1, mx + half), b - wall - 1f * s1, b - wall, 0, 0.15f));
                bool spires = r.Chance(0.45f);
                Tower(mx - half, r.R(2.2f, 3f) * s1, wall + r.R(3f, 5f) * s1, spires, r.R(2.5f, 4f) * s1);
                Tower(mx + half, r.R(2.2f, 3f) * s1, wall + r.R(3f, 5f) * s1, spires, r.R(2.5f, 4f) * s1);
                if (r.Chance(0.6f)) Tower(mx + r.R(-0.3f, 0.3f) * half, r.R(3f, 4f) * s1, wall + r.R(6f, 9f) * s1, r.Chance(0.5f), r.R(3f, 5f) * s1);
                break;
            }
            case Mark.Church:
            {
                float len = r.R(7f, 10f) * s1, h = r.R(3.5f, 5f) * s1, end = Side();
                float cx = mx - end * len * 0.2f;
                House(cx, len, h, r.R(2f, 3f) * s1);
                float sx = cx + end * len * 0.5f, b = Base(sx);
                float th = r.R(8f, 11f) * s1, tw = r.R(1.8f, 2.4f) * s1, sh = r.R(5f, 8f) * s1;
                Tower(sx, tw, th, true, sh, window: false);
                pieces.Add(new Piece(Shape.Line, sx, b - th - sh - 2.2f * s1, sx, b - th - sh + 0.2f * s1, 0.18f * s1, 0.2f));
                pieces.Add(new Piece(Shape.Line, sx - 0.8f * s1, b - th - sh - 1.4f * s1, sx + 0.8f * s1, b - th - sh - 1.4f * s1, 0.16f * s1, 0.2f));
                break;
            }
            case Mark.Mill:
            {
                float b = Base(mx), h = r.R(5.5f, 7.5f) * s1, w = r.R(2.6f, 3.4f) * s1;
                // The body narrows to its cap.
                pieces.Add(new Piece(Shape.Gable, mx, w * 1.4f, b - h * 2.2f, b + 2 * s1, 0, 0.17f));
                pieces.Add(new Piece(Shape.Box, mx - w, mx + w, b - h * 1.25f, b - h * 1.05f, 0, 0, Hole: true));
                pieces.Add(new Piece(Shape.Gable, mx, w * 0.75f, b - h - 1.6f * s1, b - h, 0, 0.12f));
                float hubY = b - h - 0.6f * s1, len = r.R(6f, 8.5f) * s1, a0 = r.R(0, MathF.PI / 2);
                for (int i = 0; i < 4; i++)
                {
                    float a = a0 + i * MathF.PI / 2, ex = mx + len * MathF.Cos(a), ey = hubY + len * MathF.Sin(a);
                    pieces.Add(new Piece(Shape.Line, mx, hubY, ex, ey, 0.22f * s1, 0.13f));
                    // The sail: a lattice beside the stock.
                    float px = -MathF.Sin(a) * 0.9f * s1, py = MathF.Cos(a) * 0.9f * s1;
                    pieces.Add(new Piece(Shape.Line, mx + 0.35f * (ex - mx) + px, hubY + 0.35f * (ey - hubY) + py, ex + px, ey + py, 0.5f * s1, 0.19f));
                }
                pieces.Add(new Piece(Shape.Disc, mx, hubY, 0.5f * s1, 0, 0, 0.1f));
                break;
            }
            case Mark.Ruin:
            {
                float b = Base(mx), h = r.R(7f, 11f) * s1, w = r.R(3f, 4.2f) * s1;
                pieces.Add(new Piece(Shape.Box, mx - w / 2, mx + w / 2, b - h, b + 2 * s1, 0, 0.15f, Jag: h * 0.45f));
                // A window broken through, and the sky seen through an arch.
                pieces.Add(new Piece(Shape.Box, mx - 0.5f * s1, mx + 0.5f * s1, b - h * 0.55f, b - h * 0.35f, 0, 0, Hole: true));
                pieces.Add(new Piece(Shape.Disc, mx, b - h * 0.55f, 0.5f * s1, 0, 0, 0, Hole: true));
                float ax = mx + Side() * r.R(4f, 6f) * s1, ah = r.R(4f, 6f) * s1, aw = r.R(2.6f, 3.4f) * s1;
                float ab = Base(ax);
                pieces.Add(new Piece(Shape.Box, ax - aw / 2, ax + aw / 2, ab - ah, ab + 2 * s1, 0, 0.14f, Jag: ah * 0.3f));
                pieces.Add(new Piece(Shape.Box, ax - aw * 0.3f, ax + aw * 0.3f, ab - ah * 0.55f, ab + 2 * s1, 0, 0, Hole: true));
                pieces.Add(new Piece(Shape.Disc, ax, ab - ah * 0.55f, aw * 0.3f, 0, 0, 0, Hole: true));
                if (r.Chance(0.6f))
                {
                    float wx = mx - Side() * r.R(3f, 5f) * s1;
                    pieces.Add(new Piece(Shape.Box, MathF.Min(wx, mx), MathF.Max(wx, mx), Base(wx) - r.R(1.5f, 2.5f) * s1, Base(wx) + 2 * s1, 0, 0.14f, Jag: 1.2f * s1));
                }
                break;
            }
            case Mark.Town:
            {
                float span = r.R(9f, 14f) * s1, x = mx - span;
                int spires = r.I(1, 3);
                while (x < mx + span)
                {
                    float w = r.R(2.2f, 3.6f) * s1;
                    if (spires > 0 && r.Chance(0.3f)) { Tower(x + w / 2, r.R(1.6f, 2.2f) * s1, r.R(6f, 9f) * s1, true, r.R(3f, 5f) * s1); spires--; }
                    else House(x + w / 2, w, r.R(2.2f, 4.5f) * s1, r.R(1.4f, 2.6f) * s1);
                    x += w * r.R(0.85f, 1.05f);
                }
                if (spires > 0) Tower(mx + r.R(-0.5f, 0.5f) * span, r.R(1.8f, 2.4f) * s1, r.R(7f, 10f) * s1, true, r.R(3.5f, 5.5f) * s1);
                break;
            }
            case Mark.Stones:
            {
                int count = r.I(3, 7);
                float x = mx - count * 1.2f * s1;
                var tops = new List<(float x, float top)>();
                for (int i = 0; i < count; i++)
                {
                    float w = r.R(0.9f, 1.6f) * s1, h = r.R(2.2f, 4.8f) * s1, b = Base(x);
                    pieces.Add(new Piece(Shape.Box, x - w / 2, x + w / 2, b - h, b + 2 * s1, 0, 0.17f, Jag: 0.4f * s1));
                    tops.Add((x, b - h));
                    x += r.R(1.8f, 3f) * s1;
                }
                if (r.Chance(0.5f) && tops.Count >= 2)
                {
                    int i = r.I(0, tops.Count - 1);
                    float top = MathF.Min(tops[i].top, tops[i + 1].top);
                    pieces.Add(new Piece(Shape.Box, tops[i].x - 0.8f * s1, tops[i + 1].x + 0.8f * s1, top - 0.9f * s1, top + 0.1f * s1, 0, 0.17f));
                }
                break;
            }
            case Mark.Gallows:
            {
                float b = Base(mx), h = r.R(7f, 9f) * s1, arm = r.R(3.5f, 4.5f) * s1 * Side() * -1;
                pieces.Add(new Piece(Shape.Box, mx - 0.3f * s1, mx + 0.3f * s1, b - h, b + 2 * s1, 0, 0.12f));
                pieces.Add(new Piece(Shape.Line, mx, b - h + 0.2f * s1, mx + arm, b - h + 0.2f * s1, 0.28f * s1, 0.12f));
                pieces.Add(new Piece(Shape.Line, mx, b - h + 2f * s1, mx + arm * 0.45f, b - h + 0.2f * s1, 0.18f * s1, 0.12f));
                float ex = mx + arm * 0.92f;
                pieces.Add(new Piece(Shape.Line, ex, b - h + 0.2f * s1, ex, b - h + 2.2f * s1, 0.1f * s1, 0.12f));
                if (r.Chance(0.6f))
                {
                    pieces.Add(new Piece(Shape.Disc, ex, b - h + 2.6f * s1, 0.45f * s1, 0, 0, 0.1f));
                    pieces.Add(new Piece(Shape.Box, ex - 0.4f * s1, ex + 0.4f * s1, b - h + 3f * s1, b - h + 5.2f * s1, 0, 0.1f));
                }
                break;
            }
            case Mark.Oak:
            {
                float b = Base(mx), h = r.R(6f, 9f) * s1;
                bool dead = r.Chance(0.5f);
                pieces.Add(new Piece(Shape.Gable, mx, 0.9f * s1, b - h, b + 2 * s1, 0, 0.1f));
                int boughs = r.I(4, 7);
                for (int i = 0; i < boughs; i++)
                {
                    float sy0 = b - h * r.R(0.45f, 0.95f), a = -MathF.PI / 2 + r.R(-1.3f, 1.3f), len = r.R(2.5f, 5f) * s1;
                    float ex = mx + len * MathF.Cos(a), ey = sy0 + len * MathF.Sin(a);
                    pieces.Add(new Piece(Shape.Line, mx, sy0, ex, ey, 0.22f * s1, 0.1f));
                    if (dead) pieces.Add(new Piece(Shape.Line, ex, ey, ex + r.R(-1.5f, 1.5f) * s1, ey - r.R(0.8f, 1.8f) * s1, 0.12f * s1, 0.1f));
                    else pieces.Add(new Piece(Shape.Disc, ex, ey, r.R(1.6f, 2.6f) * s1, 0, 0, 0.11f));
                }
                if (!dead) pieces.Add(new Piece(Shape.Disc, mx, b - h, r.R(2.5f, 3.5f) * s1, 0, 0, 0.11f));
                break;
            }
        }
        // A ship on the water, now and then: its own pieces, since the waterline does not cut it.
        var ship = new List<Piece>();
        if (lay == Lay.Water && r.Chance(0.45f))
        {
            float sx = Math.Clamp(hx + (r.Chance(0.5f) ? -1 : 1) * W * r.R(0.25f, 0.42f), 4 * k, W - 4 * k);
            float sy1 = y0 + (shore - y0) * r.R(0.25f, 0.6f), sk = k * r.R(0.6f, 0.9f);
            ship.Add(new Piece(Shape.Box, sx - 2.4f * sk, sx + 2.4f * sk, sy1 - 0.9f * sk, sy1, 0, 0.12f));
            ship.Add(new Piece(Shape.Line, sx, sy1 - 0.9f * sk, sx, sy1 - 6f * sk, 0.15f * sk, 0.12f));
            ship.Add(new Piece(Shape.Gable, sx + 0.3f * sk, 1.8f * sk, sy1 - 5.8f * sk, sy1 - 1.4f * sk, 0, 0.3f));
        }

        // Trees, on the nearest ridge; a forest is a line of them along the middle one.
        var trees = new List<(float x, float r, bool cypress)>();
        int treeCount = planting switch { Planting.Scattered => r.I(3, 8), Planting.Grove => r.I(6, 12), _ => 0 };
        float gx = W * r.R(0.1f, 0.9f);
        bool cypresses = r.Chance(0.5f);
        for (int q = 0; q < treeCount; q++)
        {
            float x = planting == Planting.Grove ? gx + r.R(-9f, 9f) * k : r.R(0, W);
            trees.Add((x, r.R(1.6f, 3f) * k, cypresses ? r.Chance(0.6f) : r.Chance(0.2f)));
        }
        float fx0 = W * r.R(0f, 0.5f), fx1 = fx0 + W * r.R(0.3f, 0.6f), fh = r.R(2f, 4f) * k;

        // Birds, a few strokes against the sky.
        var birds = new List<(float x, float y, float s)>();
        if (weather != Weather.Moon && r.Chance(0.35f))
        {
            float bx = W * r.R(0.1f, 0.9f), by = y0 * r.R(0.2f, 0.6f);
            for (int q = r.I(3, 8); q > 0; q--) birds.Add((bx + r.R(-8f, 8f) * k, by + r.R(-3f, 3f) * k, r.R(0.5f, 0.9f) * k));
        }

        // Which piece of a list the point is on, if any: a hole cuts through every piece, a lit window shows over
        // the wall it is in.
        bool On(List<Piece> list, float x, float y, out float l, out bool lit)
        {
            bool hit = false; l = 0; lit = false;
            foreach (var q in list)
            {
                if (!Inside(q, x, y, salt)) continue;
                if (q.Hole) return false;
                if (!hit || q.Lit) { l = q.L; lit = q.Lit; }
                hit = true;
            }
            return hit;
        }

        c.Paint((float x, float y, ref Px p) =>
        {
            // What stands in the country, against whatever is behind it; its foot in the ground it stands in.
            if ((On(ship, x, y, out float pl, out bool lit))
                || (y < Ridge(1, x) + 0.3f * s1 && On(pieces, x, y, out pl, out lit)))
            {
                p.M = stone;
                if (lit) { p.L = pl; p.Y = 0.9f; p.P = 0; return; }
                float side = (x < mx) == (lightX < mx) ? 1.25f : 0.75f;
                p.L = pl * side * dark * (0.85f + 0.3f * n.Fbm(x * 0.8f, y * 0.8f, 2)); p.Y = 0.2f; p.P = 0.08f;
                return;
            }

            // The land, the nearest ridge first.
            for (int j = 2; j >= 0; j--)
            {
                float ry = Ridge(j, x);
                if (y < ry)
                {
                    // A forest's crowns stand over the middle ridge, in front of the far one.
                    if (j == 1 && planting == Planting.Forest && x > fx0 && x < fx1 && lay != Lay.Water)
                    {
                        float top = ry - fh * (0.55f + 0.45f * n.Fbm(x * 0.9f / k, 5, 2)) * Look.Smooth(fx0, fx0 + 2 * k, x) * (1 - Look.Smooth(fx1 - 2 * k, fx1, x));
                        if (y >= top) { p.M = tree; p.L = (0.06f + 0.06f * n.Fbm(x * 1.1f, y * 1.1f, 2)) * dark; p.Y = 0.1f; p.P = sp * 0.5f; return; }
                    }
                    continue;
                }
                float depth = Math.Clamp((y - y0) / MathF.Max(1, H - y0), 0, 1);
                if (lay == Lay.Water && j == 1)
                {
                    // The water between the far shore and the near one, the sky in it and the light's path on it.
                    float ripple = 0.5f + 0.5f * MathF.Sin(x * 0.9f / k + y * 2.6f / k + off[1]);
                    float glint = weather is Weather.Dusk or Weather.Moon
                        ? MathF.Max(0, 1 - MathF.Abs(x - lightX) / ((1.2f + 3f * depth) * k)) * (ripple > 0.55f ? 1 : 0.3f) : 0;
                    p.M = water; p.L = (0.3f + 0.12f * ripple + 0.08f * (1 - depth)) * dark + 0.35f * glint;
                    p.Y = weather == Weather.Dusk ? 0.5f * glint + sy * 0.3f : sy * 0.4f; p.P = MathF.Max(sp, 0.45f);
                    return;
                }
                if (j == 2)
                {
                    foreach (var (txx, tr, cy) in trees)
                    {
                        float base0 = Ridge(2, txx);
                        float dx = x - txx, dy = y - (base0 - (cy ? 2.2f : 1.2f) * tr);
                        if (cy ? dx * dx / (0.16f * tr * tr) + dy * dy / (4.8f * tr * tr) < 1 : dx * dx + dy * dy < tr * tr)
                        { p.M = tree; p.L = (0.05f + 0.07f * n.Fbm(x * 1.2f, y * 1.2f, 2)) * dark; p.Y = 0.1f; p.P = sp * 0.5f; return; }
                    }
                    if (river || road)
                    {
                        float cx = rx0 + rA * MathF.Sin(y * rF + off[2]) * (0.3f + depth);
                        float rw = (0.3f + (river ? 3.2f : 2.4f) * depth) * k;
                        if (MathF.Abs(x - cx) < rw)
                        {
                            p.M = path;
                            if (river) { p.L = (0.5f + 0.14f * MathF.Sin(x * 1.3f + y * 0.4f)) * dark; p.Y = sy * 0.4f; p.P = MathF.Max(sp, 0.5f); }
                            else { p.L = (0.5f + 0.1f * n.Fbm(x, y, 2)) * dark; p.Y = 0.7f; p.P = 0; }
                            return;
                        }
                    }
                    p.M = near; p.L = horizon * (0.42f + 0.26f * n.Fbm(x * 0.3f, y * 0.3f, 3)) * (1 - 0.35f * depth);
                    p.Y = lay == Lay.Plain ? 0.75f : 0.6f; p.P = 0.05f;
                    return;
                }
                if (j == 0 && (lay == Lay.Mountains) && y < snowLine + 1.5f * k * n.Fbm(x * 0.3f, 9, 2) && y < ry + 4 * k)
                { p.M = snow; p.L = (0.5f + 0.12f * n.Fbm(x * 0.5f, y * 0.5f, 2)) * dark; p.Y = sy * 0.3f; p.P = sp * 0.6f; return; }
                p.M = j == 0 ? far : mid;
                p.L = horizon * (j == 0 ? 0.36f + 0.1f * n.Fbm(x * 0.2f, y * 0.2f, 2) : 0.2f + 0.08f * n.Fbm(x * 0.25f, y * 0.25f, 2));
                if (lay == Lay.Crags && j == 0) p.L *= x < lightX ? 1.1f : 0.8f;
                p.Y = sy * (j == 0 ? 0.5f : 0.3f); p.P = sp * (j == 0 ? 1f : 0.7f);
                return;
            }

            // Birds.
            foreach (var (bx, by, bs) in birds)
            {
                float dx = MathF.Abs(x - bx), dy = y - by;
                if (dx < bs && MathF.Abs(dy + 0.5f * bs - 0.5f * dx) < 0.13f * k) { p.M = sky; p.L = 0.06f; p.Y = 0; p.P = 0.1f; return; }
            }

            // The sky.
            float t = Look.Smooth(0, y0, y);
            float cloudiness = weather switch { Weather.Clear => 0, Weather.Storm => 1.6f, Weather.Moon => 0.5f, _ => 1 };
            float cloud = cloudiness == 0 ? 0
                : Look.Smooth(weather == Weather.Storm ? 0.44f : 0.56f, weather == Weather.Storm ? 0.66f : 0.74f, n.Fbm(x * 0.035f / k + 7, y * 0.16f / k, 3)) * (1 - 0.5f * t);
            float L = 0.22f + 0.5f * t * t;
            float Y = sy * (0.4f + 0.6f * t), P = sp * (0.6f + 0.4f * t);
            switch (weather)
            {
                case Weather.Storm:
                    L = 0.16f + 0.3f * t * t - 0.12f * cloud;
                    if (rain && Frac((x + y * 0.35f) / (1.1f * k) + H01((int)(x / k), 3, salt) * 3) < 0.08f) L += 0.1f;
                    break;
                case Weather.Dusk:
                {
                    float glow = MathF.Max(0, 1 - MathF.Abs(x - lightX) / (W * 0.6f)) * t;
                    L = 0.2f + 0.45f * t * t + 0.12f * glow; Y = 0.35f + 0.55f * glow * t; P = sp * 0.6f + 0.25f * (1 - t);
                    float dx = x - lightX, dy = y - sunY;
                    if (dx * dx + dy * dy < sunR * sunR) { p.M = sky; p.L = 0.86f; p.Y = 0.95f; p.P = 0; return; }
                    cloud *= 0.7f;
                    break;
                }
                case Weather.Moon:
                {
                    L = 0.1f + 0.2f * t * t;
                    float dx = x - lightX, dy = y - sunY;
                    float cdx = dx - crescentDx;
                    if (dx * dx + dy * dy < sunR * sunR && !(crescent && cdx * cdx + dy * dy < sunR * sunR * 0.85f))
                    { p.M = sky; p.L = 0.82f; p.Y = 0.15f; p.P = 0.2f; return; }
                    if (dx * dx + dy * dy < sunR * sunR * 3.2f) L += 0.08f;
                    if ((Noise.Hash((int)(x * 2), (int)(y * 2), salt + 9) & 1023) < 3 && t < 0.8f) { p.M = sky; p.L = 0.7f; p.Y = 0.1f; p.P = 0.15f; return; }
                    break;
                }
            }
            if (bolt.Count > 1 && NearBolt(bolt, x, y, 0.18f * k))
            { p.M = sky; p.L = 0.95f; p.Y = 0.1f; p.P = 0.6f; return; }
            p.M = sky; p.L = L + 0.2f * cloud * (weather == Weather.Storm ? 0.4f : 1); p.Y = Y; p.P = P;
        });
        return $"{lay} · {mark} · {weather} · {planting}".ToLowerInvariant()
               + (river ? " · river" : road ? " · road" : "") + (ship.Count > 0 ? " · ship" : "") + (birds.Count > 0 ? " · birds" : "");
    }

    static bool NearBolt(List<(float x, float y)> pts, float x, float y, float w)
    {
        for (int i = 0; i + 1 < pts.Count; i++)
        {
            var (ax, ay) = pts[i]; var (bx, by) = pts[i + 1];
            if (y < MathF.Min(ay, by) - w || y > MathF.Max(ay, by) + w) continue;
            float dx = bx - ax, dy = by - ay, l2 = dx * dx + dy * dy;
            float t = l2 > 0 ? Math.Clamp(((x - ax) * dx + (y - ay) * dy) / l2, 0, 1) : 0;
            float ex = x - (ax + t * dx), ey = y - (ay + t * dy);
            if (ex * ex + ey * ey <= w * w) return true;
        }
        return false;
    }
}
