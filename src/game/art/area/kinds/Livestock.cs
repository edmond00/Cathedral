#nullable disable
using System;
using System.Linq;

namespace Cathedral.Game.AreaArt;

public enum LivestockKind { Sheep, Horse, Cow, Pig, Goat, Hen, Rabbit }

/// <summary>
/// Beasts painted, not typed: a body, a head, legs and a tail as shapes of paint in a material of their
/// own, lit on the back and dark underneath, with a shadow on the ground under them. At 160x80 a beast
/// written as a sprite (" ,@@@.") is six cells of letters in a field and is not seen; painted at the
/// scale of where it stands it is the first thing a pen, a paddock or a corral is recognised by.
/// </summary>
public static class Livestock
{
    /// <summary>
    /// A beast standing at (x, depth d), facing right when <paramref name="facing"/> is 1, its head
    /// down to graze when <paramref name="grazing"/>. <paramref name="size"/> about 1.
    /// </summary>
    public static void Draw(Land l, LivestockKind k, float x, float d, float facing = 1, float size = 1, bool grazing = false)
    {
        var C = l.C;
        float u = l.Scale(d) * 3.6f * size, b = l.YAt(d), f = facing < 0 ? -1 : 1;
        float lk = 0.4f + 0.6f * l.Li.K;
        bool dark = l.Li.Dark;
        float sunSide = l.Sun.x > -50 ? (l.Sun.x > x ? 1 : -1) : 1;
        // What the beast is: its coat's light, the gold or purple of it, and the ramp it is drawn in.
        var (coat, cy, cp, ramp) = k switch
        {
            LivestockKind.Sheep => (0.95f, 0.45f, 0.05f, Ramps.Snow),
            LivestockKind.Horse => (0.62f, 0.8f, 0.05f, Ramps.Bark),
            LivestockKind.Cow => (0.6f, 0.55f, 0.05f, Ramps.Cloth),
            LivestockKind.Pig => (0.85f, 0.35f, 0.3f, Ramps.Plaster),
            LivestockKind.Goat => (0.75f, 0.4f, 0.05f, Ramps.Straw),
            LivestockKind.Hen => (0.85f, 0.7f, 0.05f, Ramps.Straw),
            _ => (0.82f, 0.55f, 0.05f, Ramps.Straw),
        };
        if (dark) { cy *= 0.4f; cp = MathF.Max(cp, 0.5f); }
        byte m = C.Mat($"beast{k}{C.Mats.Count}", ramp, Edge.Contour, 12 + (int)(d * 4), bg: 1.3f);
        byte dk = C.Mat($"beastDark{C.Mats.Count}", Ramps.Bark, Edge.Contour, 11 + (int)(d * 4));
        var N = l.N; float o = x * 0.37f + d * 11;

        // Lit along the back and on the side of the light, dark toward the belly.
        Func<float, float, float> Shade(float top, float bot) => (px, py) =>
        {
            float v = Math.Clamp((py - top) / MathF.Max(0.5f, bot - top), 0, 1);
            float rim = Math.Clamp((px - x) * sunSide / (1.2f * u), 0, 1) * 0.25f;
            float tex = k == LivestockKind.Sheep ? 0.8f + 0.35f * N.Fbm(o + px * 1.1f, py * 1.1f, 2) : 0.9f + 0.15f * N.Fbm(o + px * 0.7f, py, 2);
            return coat * (1.15f - 0.75f * v + rim) * tex * lk + 0.03f;
        };
        float legL = 0.3f * lk + 0.04f;

        // The shadow under it, darkening whatever ground is there.
        float sw = k switch { LivestockKind.Horse or LivestockKind.Cow => 1.5f, LivestockKind.Hen or LivestockKind.Rabbit => 0.45f, _ => 1.05f } * u;
        C.Paint((float px, float py, ref Px p) =>
        {
            float a = (px - x - sunSide * -0.3f * u) / sw, c = (py - b) / (0.18f * u + 0.5f);
            float q = a * a + c * c;
            if (q < 1) p.L *= 0.35f + 0.65f * q;
        }, x - sw - u, b - 0.3f * u - 1, x + sw + u, b + 0.3f * u + 1);

        switch (k)
        {
            case LivestockKind.Sheep:
            {
                float top = b - 1.45f * u, bot = b - 0.45f * u;
                for (int i = 0; i < 4; i++)
                {
                    float lx = x + (i < 2 ? -0.5f : 0.45f) * u + (i % 2) * 0.12f * u;
                    C.Line(dk, lx, b - 0.6f * u, lx, b, 0.16f * u, legL);
                }
                // The fleece, lumpy at its edge, and the black face.
                C.Paint((float px, float py, ref Px p) =>
                {
                    float ex = (px - x) / (0.9f * u), ey = (py - (b - 0.95f * u)) / (0.52f * u);
                    float lump = 0.12f * (N.Fbm(o + px * 0.9f, py * 0.9f, 2) - 0.5f);
                    if (ex * ex + ey * ey > 1 + lump) return;
                    p.M = m; p.L = Shade(top, bot)(px, py); p.Y = cy; p.P = cp;
                }, x - u, top - 1, x + u, bot + 1);
                float hx = x + f * 0.95f * u, hy = grazing ? b - 0.42f * u : b - 1.15f * u;
                C.Line(dk, x + f * 0.7f * u, b - 1.0f * u, hx, hy, 0.32f * u, 0.12f * lk + 0.03f);
                C.Ellipse(dk, hx + f * 0.12f * u, hy, 0.25f * u, 0.17f * u, (_, _) => 0.14f * lk + 0.03f);
                C.Line(dk, hx - f * 0.08f * u, hy - 0.1f * u, hx - f * 0.3f * u, hy - 0.02f * u, 0.1f * u, 0.12f * lk); // an ear
                break;
            }
            case LivestockKind.Horse:
            {
                float top = b - 2.0f * u, bot = b - 1.15f * u;
                for (int i = 0; i < 4; i++)
                {
                    float lx = x + (i < 2 ? -0.85f : 0.8f) * u + (i % 2) * 0.16f * u;
                    float bend = (i % 2 == 0 ? 0.08f : -0.05f) * u;
                    C.Line(dk, lx, b - 1.25f * u, lx + bend, b - 0.55f * u, 0.2f * u, legL + 0.04f);
                    C.Line(dk, lx + bend, b - 0.55f * u, lx, b, 0.15f * u, legL);
                }
                C.Ellipse(m, x, b - 1.55f * u, 1.1f * u, 0.45f * u, Shade(top, bot), cy, cp);          // barrel
                C.Ellipse(m, x - f * 0.85f * u, b - 1.6f * u, 0.45f * u, 0.45f * u, Shade(top, bot), cy, cp); // rump
                C.Ellipse(m, x + f * 0.8f * u, b - 1.55f * u, 0.42f * u, 0.48f * u, Shade(top, bot), cy, cp);  // chest
                // The neck up and forward, the head down from it.
                float nx = x + f * 1.25f * u, ny = grazing ? b - 0.9f * u : b - 2.55f * u;
                C.Line(m, x + f * 0.85f * u, b - 1.75f * u, nx, ny, 0.5f * u, coat * 0.95f * lk + 0.03f, cy, cp);
                float hx = nx + f * 0.45f * u, hy = grazing ? b - 0.25f * u : ny + 0.35f * u;
                C.Line(m, nx, ny, hx, hy, 0.32f * u, coat * 0.9f * lk + 0.03f, cy, cp);
                C.Line(dk, nx - f * 0.05f * u, ny - 0.15f * u, nx - f * 0.12f * u, ny - 0.42f * u, 0.1f * u, 0.1f * lk); // ear
                // Mane and tail, dark.
                C.Line(dk, x + f * 0.75f * u, b - 1.95f * u, nx - f * 0.1f * u, ny - 0.05f * u, 0.16f * u, 0.08f * lk + 0.02f);
                C.Curve(dk, x - f * 1.25f * u, b - 1.8f * u, x - f * 1.6f * u, b - 1.4f * u, x - f * 1.4f * u, b - 0.7f * u, 0.22f * u, 0.1f * u, 0.08f * lk + 0.02f);
                break;
            }
            case LivestockKind.Cow:
            {
                float top = b - 1.75f * u, bot = b - 0.8f * u;
                for (int i = 0; i < 4; i++)
                {
                    float lx = x + (i < 2 ? -0.85f : 0.8f) * u + (i % 2) * 0.16f * u;
                    C.Line(dk, lx, b - 0.95f * u, lx, b, 0.2f * u, legL);
                }
                // A long box of a body, its hip bones standing, piebald.
                C.Paint((float px, float py, ref Px p) =>
                {
                    float ex = (px - x) / (1.2f * u), ey = (py - (b - 1.3f * u)) / (0.5f * u);
                    if (MathF.Pow(MathF.Abs(ex), 3) + MathF.Pow(MathF.Abs(ey), 3) > 1) return;
                    bool patch = N.Fbm(o + px * 0.35f / u * 3, py * 0.35f / u * 3, 2) > 0.55f;
                    p.M = m; p.L = Shade(top, bot)(px, py) * (patch ? 0.35f : 1.3f); p.Y = cy; p.P = cp;
                }, x - 1.3f * u, top - 1, x + 1.3f * u, bot + 1);
                float hx = x + f * 1.4f * u, hy = grazing ? b - 0.35f * u : b - 1.3f * u;
                C.Line(m, x + f * 1.05f * u, b - 1.45f * u, hx, hy, 0.48f * u, coat * lk + 0.04f, cy, cp);
                C.Line(m, hx, hy, hx + f * 0.25f * u, hy + 0.3f * u, 0.36f * u, coat * 1.1f * lk + 0.04f, cy, cp);
                C.Line(dk, hx - f * 0.1f * u, hy - 0.25f * u, hx + f * 0.2f * u, hy - 0.45f * u, 0.09f * u, 0.55f * lk); // horn
                C.Curve(dk, x - f * 1.2f * u, b - 1.6f * u, x - f * 1.4f * u, b - 1.2f * u, x - f * 1.32f * u, b - 0.6f * u, 0.1f * u, 0.14f * u, 0.1f * lk);
                break;
            }
            case LivestockKind.Pig:
            {
                float top = b - 1.05f * u, bot = b - 0.25f * u;
                for (int i = 0; i < 4; i++)
                {
                    float lx = x + (i < 2 ? -0.55f : 0.5f) * u + (i % 2) * 0.12f * u;
                    C.Line(dk, lx, b - 0.4f * u, lx, b, 0.16f * u, legL + 0.05f);
                }
                C.Ellipse(m, x, b - 0.65f * u, 0.95f * u, 0.42f * u, Shade(top, bot), cy, cp);
                float hx = x + f * 0.95f * u, hy = grazing ? b - 0.3f * u : b - 0.6f * u;
                C.Ellipse(m, hx, hy, 0.3f * u, 0.26f * u, Shade(top, bot), cy, cp);
                C.Line(m, hx, hy + 0.04f * u, hx + f * 0.38f * u, hy + 0.08f * u, 0.2f * u, coat * 1.05f * lk + 0.04f, cy, cp); // snout
                C.Line(dk, hx - f * 0.05f * u, hy - 0.2f * u, hx + f * 0.12f * u, hy - 0.36f * u, 0.12f * u, 0.2f * lk); // ear
                C.Curve(dk, x - f * 0.95f * u, b - 0.8f * u, x - f * 1.15f * u, b - 1.0f * u, x - f * 1.05f * u, b - 0.75f * u, 0.07f * u, 0.07f * u, 0.15f * lk);
                break;
            }
            case LivestockKind.Goat:
            {
                float top = b - 1.4f * u, bot = b - 0.75f * u;
                for (int i = 0; i < 4; i++)
                {
                    float lx = x + (i < 2 ? -0.5f : 0.45f) * u + (i % 2) * 0.12f * u;
                    C.Line(dk, lx, b - 0.85f * u, lx, b, 0.12f * u, legL);
                }
                C.Ellipse(m, x, b - 1.08f * u, 0.75f * u, 0.36f * u, Shade(top, bot), cy, cp);
                float nx = x + f * 0.9f * u, ny = grazing ? b - 0.5f * u : b - 1.65f * u;
                C.Line(m, x + f * 0.6f * u, b - 1.2f * u, nx, ny, 0.28f * u, coat * lk + 0.03f, cy, cp);
                C.Line(m, nx, ny, nx + f * 0.32f * u, ny + 0.22f * u, 0.22f * u, coat * lk + 0.03f, cy, cp);
                C.Curve(dk, nx - f * 0.02f * u, ny - 0.12f * u, nx - f * 0.3f * u, ny - 0.55f * u, nx - f * 0.45f * u, ny - 0.2f * u, 0.1f * u, 0.05f * u, 0.5f * lk); // horn swept back
                C.Line(dk, nx + f * 0.25f * u, ny + 0.3f * u, nx + f * 0.2f * u, ny + 0.5f * u, 0.07f * u, 0.15f * lk); // beard
                C.Line(m, x - f * 0.72f * u, b - 1.25f * u, x - f * 0.85f * u, b - 1.5f * u, 0.12f * u, coat * lk); // tail up
                break;
            }
            case LivestockKind.Hen:
            {
                float s = 0.8f, top = b - 1.0f * u * s, bot = b - 0.35f * u * s;
                C.Line(dk, x, b - 0.35f * u * s, x, b, 0.07f * u, legL + 0.1f);
                C.Line(dk, x - f * 0.1f * u * s, b - 0.35f * u * s, x - f * 0.12f * u * s, b, 0.07f * u, legL + 0.1f);
                C.Ellipse(m, x, b - 0.62f * u * s, 0.42f * u * s, 0.3f * u * s, Shade(top, bot), cy, cp);
                C.Line(m, x - f * 0.25f * u * s, b - 0.7f * u * s, x - f * 0.55f * u * s, b - 1.05f * u * s, 0.28f * u * s, coat * 0.8f * lk, cy, cp); // tail
                float hx = x + f * (grazing ? 0.5f : 0.32f) * u * s, hy = b - (grazing ? 0.3f : 0.98f) * u * s;
                C.Ellipse(m, hx, hy, 0.17f * u * s, 0.15f * u * s, Shade(top, bot), cy, cp);
                C.Line(dk, hx, hy - 0.15f * u * s, hx + f * 0.06f * u * s, hy - 0.25f * u * s, 0.12f * u * s, 0.35f * lk, 0.1f, 0.6f); // comb
                C.Line(dk, hx + f * 0.14f * u * s, hy, hx + f * 0.28f * u * s, hy + 0.04f * u * s, 0.07f * u * s, 0.5f * lk, 0.6f); // beak
                break;
            }
            default: // Rabbit
            {
                float s = 0.75f, top = b - 0.8f * u * s, bot = b;
                C.Ellipse(m, x, b - 0.32f * u * s, 0.45f * u * s, 0.32f * u * s, Shade(top, bot), cy, cp);
                float hx = x + f * 0.4f * u * s, hy = b - 0.55f * u * s;
                C.Ellipse(m, hx, hy, 0.2f * u * s, 0.17f * u * s, Shade(top, bot), cy, cp);
                C.Line(m, hx - f * 0.05f * u * s, hy - 0.1f * u * s, hx - f * 0.22f * u * s, hy - 0.62f * u * s, 0.11f * u * s, coat * 0.9f * lk, cy, cp);
                C.Line(m, hx + f * 0.02f * u * s, hy - 0.1f * u * s, hx - f * 0.08f * u * s, hy - 0.6f * u * s, 0.11f * u * s, coat * 0.8f * lk, cy, cp);
                C.Ellipse(m, x - f * 0.45f * u * s, b - 0.4f * u * s, 0.1f * u * s, 0.1f * u * s, (_, _) => 0.9f * lk + 0.05f, 0.1f, cp); // scut
                break;
            }
        }
    }

    /// <summary>
    /// A flock or a herd: <paramref name="n"/> beasts between x0..x1 and depths d0..d1, nearest drawn
    /// last, each facing its own way, some grazing. Drawn from a stream of its own, so a flock does
    /// not move the rest of the place.
    /// </summary>
    public static void Flock(Land l, LivestockKind k, int n, float x0, float x1, float d0, float d1, float size = 1,
        float grazing = 0.5f, string tag = null, Func<float, float, bool> where = null)
    {
        var r = l.C.Sub("flock" + (tag ?? k.ToString()));
        var spots = Enumerable.Range(0, n)
            .Select(_ => (x: r.R(x0, x1), d: r.R(d0, d1), f: r.Chance(0.5f) ? 1f : -1f, g: r.Chance(grazing), s: r.R(0.85f, 1.12f)))
            .Where(s => where == null || where(s.x, s.d))
            .OrderBy(s => s.d).ToList();
        foreach (var s in spots) Draw(l, k, s.x, s.d, s.f, size * s.s, s.g);
    }
}

public enum PenWall { Wattle, Rails, Drystone }

/// <summary>
/// The walls of a beasts' ground, painted as panels standing on the ground between two points of it:
/// wattle hurdles woven between stakes, posts and rails, or a drystone wall of coursed stones with
/// its coping on end. They stand at the height of where they stand, so a run into the picture closes
/// up as the crop field's rows do. Thicker than <see cref="Land.Fence"/>, whose lines are lost at 160x80.
/// </summary>
public static class Pens
{
    public static void Run(Land l, PenWall kind, float xa, float da, float xb, float db, float height = 1f, float gateAt = -1f)
    {
        var C = l.C; var N = l.N;
        float ya = l.YAt(da), yb = l.YAt(db);
        if (MathF.Abs(xb - xa) < 0.5f) { xb = xa + 0.5f; }
        float hu = kind switch { PenWall.Wattle => 2.6f, PenWall.Rails => 3.4f, _ => 2.2f } * height;
        byte m = C.Mat($"pen{kind}{C.Mats.Count}", kind switch { PenWall.Wattle => Ramps.Thatch, PenWall.Rails => Ramps.Wood, _ => Ramps.Stone },
            Edge.Contour, 10 + (int)(MathF.Max(da, db) * 4), bg: 1.2f);
        float lk = 0.35f + 0.65f * l.Li.K;
        var (ty, tp) = l.Li.Tint(kind == PenWall.Drystone ? 0.1f : 0.45f, 0.05f);
        float o = xa * 0.13f + da * 7;
        float x0 = MathF.Min(xa, xb), x1 = MathF.Max(xa, xb);
        float top = MathF.Min(ya - hu * l.Scale(da), yb - hu * l.Scale(db));
        C.Paint((float px, float py, ref Px p) =>
        {
            float t = (px - xa) / (xb - xa);
            if (t < 0 || t > 1) return;
            float d = da + (db - da) * t, s = l.Scale(d);
            float base_ = ya + (yb - ya) * t, h = hu * s;
            float v = (base_ - py) / h;                       // 0 at the foot, 1 at the top
            if (v < 0 || v > 1.05f) return;
            // Along the run in units of the ground where it stands, so marks close up with distance.
            float len = MathF.Abs(xb - xa);
            float sAlong = t * len / ((l.Scale(da) + l.Scale(db)) * 0.5f);
            if (gateAt >= 0 && MathF.Abs(t - gateAt) * len < 2.2f * s) return;
            float lum;
            switch (kind)
            {
                case PenWall.Wattle:
                {
                    if (v > 0.93f + 0.07f * N.Value(o + sAlong * 3, 1)) return;
                    float panel = sAlong / 2.6f; if (panel - MathF.Floor(panel) < 0.025f) return;   // between hurdles
                    float stake = sAlong * 1.6f; stake -= MathF.Floor(stake);
                    int row = (int)(v * 9);
                    float rod = MathF.Sin(sAlong * 5f + row * MathF.PI);
                    lum = stake < 0.12f ? 0.75f : rod > 0 ? 0.55f + 0.35f * rod : 0.18f;
                    lum *= 0.85f + 0.3f * N.Fbm(o + px * 0.8f, py * 0.8f, 2);
                    if ((v * 9 - row) < 0.15f) lum *= 0.5f;
                    break;
                }
                case PenWall.Rails:
                {
                    float post = sAlong / 2.4f; post -= MathF.Floor(post);
                    bool isPost = post < 0.07f;
                    bool isRail = MathF.Abs(v - 0.9f) < 0.07f || MathF.Abs(v - 0.55f) < 0.07f || MathF.Abs(v - 0.2f) < 0.06f;
                    if (!isPost && !isRail) return;
                    if (isPost) lum = 0.4f + 0.5f * (post / 0.07f < 0.5f ? 1 : 0.5f);
                    else { float rv = (v * 100) % 35 / 35f; lum = 0.75f - 0.35f * Math.Clamp(MathF.Abs(v - 0.9f) < 0.07f ? (v - 0.83f) / 0.14f : 0.5f, 0, 1); }
                    lum *= 0.85f + 0.25f * N.Fbm(o + sAlong * 4, v * 3, 2);
                    break;
                }
                default:
                {
                    if (v > 0.9f + 0.1f * N.Value(o + sAlong * 2.5f, 3)) return;
                    if (v > 0.78f)
                    {
                        // The coping: stones set on end along the top.
                        float c = sAlong * 3.2f; float cf = c - MathF.Floor(c);
                        lum = cf < 0.18f ? 0.1f : 0.55f + 0.3f * N.H((int)MathF.Floor(c), 5);
                        break;
                    }
                    int course = (int)(v / 0.78f * 5);
                    float cv = v / 0.78f * 5 - course;
                    float sx = sAlong * 1.4f + course * 0.5f + N.H(course, (int)(sAlong * 1.4f)) * 0.3f;
                    float sf = sx - MathF.Floor(sx);
                    bool joint = cv < 0.16f || sf < 0.1f;
                    lum = joint ? 0.06f : (0.5f + 0.45f * N.H((int)MathF.Floor(sx) * 7 + course, course)) * (0.7f + 0.4f * cv);
                    break;
                }
            }
            p.M = m; p.L = lum * lk * (0.7f + 0.4f * MathF.Min(1, d * 1.4f)) + 0.03f; p.Y = ty; p.P = tp;
        }, x0, top - 1, x1, MathF.Max(ya, yb) + 1);
    }
}
