#nullable disable
using System.Linq;
namespace Cathedral.Game.AreaArt;

/// <summary>How a <see cref="PlainsBKit.Field"/> lays its two materials on the ground.</summary>
public enum Lay
{
    /// <summary>Rows running to the vanishing point, as the crop field's.</summary>
    Rows,
    /// <summary>Bands lying across the view, closing up towards the horizon: ridges, ripples, terraces.</summary>
    Ridges,
    /// <summary>Tiles in perspective: frost polygons, cracked mud, sorted stone rings.</summary>
    Cells,
}

/// <summary>
/// The crop field's manner taken to the wild ground of the open country (the barrows, the tablelands,
/// the outwash and the rest of the second half of <c>Plains.cs</c>): a ground of two materials of
/// strong contrast laid in perspective, the wind running over it in bands of light, landforms modelled
/// hard on the face the light is on and darker below, a gold rim where their edge meets the sky, and
/// things set out along a line that runs to the vanishing point.
/// </summary>
public static class PlainsBKit
{

    /// <summary>
    /// A ground of two materials in perspective, painted as the crop field paints its rows: the lit
    /// material in a band of <paramref name="lit"/> tinted gold by <paramref name="yLit"/>, the dark
    /// one between in <paramref name="dark"/>, finer towards the horizon, and broad diagonal bands of
    /// wind light running across both when <paramref name="wind"/> is above 0.
    /// </summary>
    public static void Field(Land l, string[] lit, string[] dark, float yLit, float pLit = 0f, Lay lay = Lay.Rows,
        float freq = 0.65f, float fill = 0.55f, float wind = 1f, Func<float, float, bool> where = null, float bright = 1f,
        float yDark = 0.3f, float pDark = 0.05f, float wobble = -1f, float darkL = 1f, float? from = null, float vx = float.NaN, bool invert = false)
    {
        byte mLit = l.C.Mat($"fieldLit{l.C.Mats.Count}", lit, Edge.None, 5, bg: 1.5f);
        byte mDark = l.C.Mat($"fieldDark{l.C.Mats.Count}", dark, Edge.None, 4, bg: 1.2f);
        float v = float.IsNaN(vx) ? l.Vx : vx, o = l.R.R(0, 100), depth = MathF.Max(1, l.H - l.Horizon), K = l.K;
        float nightP = l.Li.Dark ? 0.55f : 0f, top = from ?? l.Horizon;
        if (wobble < 0) wobble = lay == Lay.Ridges ? 1.4f : lay == Lay.Rows ? 0.15f : 0f;
        var (fl, fy, _) = l.Far(1f);
        var N = l.N; float lk = 0.35f + 0.65f * l.Li.K;
        l.C.Paint((float x, float y, ref Px px) =>
        {
            float dy = y - l.Horizon;
            if (dy <= 0.4f || y < top || (where != null && !where(x, y))) return;
            float d = dy / depth, zf = depth / dy, u = (x - v) / dy;
            float w = wind > 0 ? 1 + wind * (0.35f * MathF.Sin(x * 0.18f / K + y * 0.55f / K + N.Fbm(o + x * 0.05f, y * 0.1f, 3) * 7) - 0.25f) : 1f;
            bool on; float shape = 1;
            switch (lay)
            {
                case Lay.Rows:
                {
                    float f = u * freq * 4.5f / K + N.Fbm(o + x * 0.06f, y * 0.15f, 2) * wobble;
                    f -= MathF.Floor(f);
                    on = f < fill + (1 - d) * 0.2f;
                    shape = on ? 0.75f + 0.25f * MathF.Sin(f / (fill + (1 - d) * 0.2f) * MathF.PI) : 1;
                    break;
                }
                case Lay.Ridges:
                {
                    float f = zf * freq * 1.6f + N.Fbm(o + x * 0.05f / K, y * 0.1f, 3) * wobble;
                    f -= MathF.Floor(f);
                    on = f < fill;
                    shape = on ? 0.6f + 0.4f * (f / fill) : 1;   // each ridge lit at its crest
                    break;
                }
                default:
                {
                    var (d1, d2, id) = N.Voronoi(o + u * freq * 3.2f, zf * freq * 2.4f);
                    float edge = Math.Clamp((d2 - d1) * 3f, 0, 1);
                    on = invert ? edge < fill : edge > 1 - fill;
                    shape = on ? (invert ? 0.7f + 0.3f * (1 - edge / MathF.Max(0.01f, fill)) : 0.6f + 0.4f * edge) * (0.85f + 0.3f * (id % 5) / 5f) : 1;
                    break;
                }
            }
            float tex = N.Fbm(x * 0.9f, y * 1.3f, 2);
            float haze = MathF.Pow(1 - d, 4) * 0.35f;
            if (on)
            {
                px.M = mLit;
                px.L = (0.38f + 0.35f * d + 0.3f * tex) * w * shape * lk * bright;
                px.Y = yLit * (0.6f + 0.4f * w); px.P = MathF.Max(pLit, nightP);
            }
            else
            {
                px.M = mDark; px.L = ((0.16f + 0.22f * tex) * lk * (0.6f + 0.6f * d) + 0.03f) * darkL;
                px.Y = yDark; px.P = MathF.Max(pDark, nightP);
            }
            px.L += (fl * 0.8f - px.L) * haze; px.Y += (fy - px.Y) * haze;
        }, 0, top, l.W, l.H);
    }

    /// <summary>
    /// A landform standing on <paramref name="baseY"/>: <paramref name="top"/> is its skyline. Lit on the
    /// face towards the light, darker below and away from it; <paramref name="sil"/> 1 keeps it a dark
    /// silhouette with only its rim lit, 0 models it whole. The rim where it meets the sky catches the
    /// light in gold. <paramref name="cx"/>/<paramref name="hw"/> say where its middle and half width are,
    /// for the shading across it.
    /// </summary>
    public static void Mass(Land l, Func<float, float> top, float baseY, float cx, float hw, string[] ramp,
        float y = 0.3f, float p = 0.05f, float sil = 0.3f, float strata = 0f, float rim = 1f, int z = 6,
        float yRim = 0.85f, float bright = 1f, Func<float, float, bool> hole = null, Func<float, float> shade = null, float bands = 0f)
    {
        byte m = l.C.Mat($"mass{l.C.Mats.Count}", ramp, Edge.Contour, z, bg: 1.2f);
        float o = l.R.R(0, 100);
        float lx = l.Sun.x > -50 ? (l.Sun.x > cx ? 1 : -1) : (l.R.Chance(0.5f) ? 1 : -1);
        float minTop = baseY;
        for (float x = cx - hw * 1.6f; x <= cx + hw * 1.6f; x += 0.5f) minTop = MathF.Min(minTop, top(x));
        var N = l.N; var Li = l.Li;
        l.C.Paint((float x, float py, ref Px px) =>
        {
            float t = top(x);
            if (py < t || py > baseY || (hole != null && hole(x, py))) return;
            var st = shade ?? top;
            float slope = Math.Clamp((st(x - 0.8f) - st(x + 0.8f)) * 0.6f, -1, 1);
            float u = Math.Clamp((x - cx) / hw, -1.2f, 1.2f);
            float vv = Math.Clamp((baseY - py) / MathF.Max(0.5f, baseY - t), 0, 1);
            float face = Math.Clamp(0.42f + lx * (0.45f * u + 0.55f * slope) + 0.18f * vv, 0, 1);
            float band = strata > 0 ? 1 - strata * 0.25f + strata * 0.3f * MathF.Sin(py * 1.6f + N.Fbm(x * 0.1f, py * 0.1f, 2) * 2.5f) : 1;
            float lum = (0.1f + 0.8f * MathF.Pow(face, 1.3f)) * band * (0.8f + 0.35f * N.Fbm(o + x * 0.6f, py * 0.6f, 2));
            lum *= 1 - sil * 0.75f;
            var (ty, tp) = Li.Tint(y + (yRim - y) * face * 0.5f, p + (1 - face) * 0.12f);
            if (bands > 0)
            {
                // Strata in two tones, as the crop field's rows: pale beds lit gold, dark beds between.
                float f = py * bands * 0.75f / l.K + N.Fbm(o + x * 0.06f / l.K, py * 0.05f, 2) * 1.2f;
                f -= MathF.Floor(f);
                float grain = 0.85f + 0.25f * N.Fbm(o + x * 0.7f, py * 1.1f, 2);
                if (f < 0.45f) { lum = (0.45f + 0.5f * face) * grain * (1 - sil * 0.45f); (ty, tp) = Li.Tint(0.45f + 0.45f * face, 0.04f); }
                else { lum = (0.1f + 0.22f * face) * grain * (1 - sil * 0.4f); (ty, tp) = Li.Tint(0.25f, 0.1f + 0.12f * (1 - face)); }
            }
            if (py - t < 0.75f * rim && rim > 0)
            {
                float k = 0.35f + 0.65f * face;
                lum = MathF.Max(lum, (0.5f + 0.45f * k) * rim);
                (ty, tp) = Li.Tint(yRim * k, p);
            }
            px.M = m; px.L = lum * Li.K * bright + 0.03f; px.Y = ty; px.P = tp;
        }, cx - hw * 1.6f - 1, minTop - 1, cx + hw * 1.6f + 1, baseY + 0.5f);
    }

    /// <summary>
    /// Call <paramref name="draw"/> for <paramref name="n"/> places along a line from off the near
    /// corner on <paramref name="side"/> to the vanishing point, closing up with distance as the crop
    /// field's fence posts do, farthest first: draw(x, baseY, t), t the size (1 at the foot).
    /// </summary>
    public static void Along(Land l, float side, int n, Action<float, float, float> draw, float spread = 0.9f, float ratio = 0.72f, float start = 1f)
    {
        float vx = l.Vx, x0 = vx + side * l.W * spread;
        for (int k = n - 1; k >= 0; k--)
        {
            float t = start * MathF.Pow(ratio, k);
            float py = l.Horizon + (l.H + 4 - l.Horizon) * t, px = vx + (x0 - vx) * t;
            if (px < -6 || px > l.W + 6) continue;
            draw(px, py, t);
        }
    }

    /// <summary>A standing stone or post at (x, baseY), t its size: dark, lit on the light's side, its top
    /// edge catching gold.</summary>
    public static void Stone(Land l, float x, float baseY, float h, float w, float lean = 0f, float y = 0.1f, float p = 0.08f, float top = 0.35f)
    {
        byte m = l.C.Mat($"stone{l.C.Mats.Count}", Ramps.Rock, Edge.Contour, 8);
        float lx = l.Sun.x > x ? 1 : -1, o = l.R.R(0, 100);
        var N = l.N; var Li = l.Li;
        l.C.Paint((float px, float py, ref Px pp) =>
        {
            float t = (baseY - py) / h;
            if (t < 0 || t > 1) return;
            float c = x + lean * t * h, hw = w * (1 - top * t * t);
            float u = (px - c) / hw;
            if (MathF.Abs(u) > 1) return;
            float face = Math.Clamp(0.5f + u * lx * 0.6f, 0, 1);
            float lum = (0.1f + 0.62f * face) * (0.8f + 0.35f * N.Fbm(o + px * 0.8f, py * 0.5f, 2));
            var (ty, tp) = Li.Tint(y + 0.4f * face, p + 0.1f * (1 - face));
            if (t > 1 - 0.6f / MathF.Max(1, h)) { lum = MathF.Max(lum, 0.55f + 0.3f * face); (ty, tp) = Li.Tint(0.8f * face, p); }
            pp.M = m; pp.L = lum * Li.K + 0.03f; pp.Y = ty; pp.P = tp;
        }, x - w - MathF.Abs(lean) * h - 1, baseY - h - 1, x + w + MathF.Abs(lean) * h + 1, baseY + 0.3f);
    }

    /// <summary>A hoodoo at (x, baseY): a banded column of soft rock waisted by the wind, under a cap of
    /// harder stone whose top catches the light.</summary>
    public static void Hoodoo(Land l, float x, float baseY, float h, float w)
    {
        byte m = l.C.Mat($"hoodoo{l.C.Mats.Count}", Sky.StrataRamp, Edge.Contour, 8);
        byte cap = l.C.Mat($"hoodoo cap{l.C.Mats.Count}", Ramps.Rock, Edge.Contour, 9);
        float lx = l.Sun.x > x ? 1 : -1, o = l.R.R(0, 100), lean = l.R.R(-0.05f, 0.05f);
        var N = l.N; var Li = l.Li;
        l.C.Paint((float px, float py, ref Px p) =>
        {
            float t = (baseY - py) / h;
            if (t < 0 || t > 1) return;
            bool isCap = t > 0.84f;
            float hw = isCap ? w * 1.25f * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((t - 0.92f) / 0.08f, 2)))
                             : w * (1.05f - 0.45f * t + 0.12f * MathF.Sin(t * 13 + o)) * (t < 0.12f ? 1 + (0.12f - t) * 4 : 1);
            float u = (px - x - lean * t * h) / MathF.Max(0.3f, hw);
            if (MathF.Abs(u) > 1) return;
            float face = Math.Clamp(0.45f + 0.55f * u * lx, 0, 1);
            float f = py * 0.75f / l.K * 0.6f + N.Fbm(o, py * 0.2f, 2) * 0.6f;
            bool pale = !isCap && f - MathF.Floor(f) < 0.5f;
            float lum = isCap ? (0.08f + 0.4f * face) : pale ? 0.4f + 0.5f * face : 0.1f + 0.25f * face;
            var (ty, tp) = Li.Tint(isCap ? 0.15f : pale ? 0.45f + 0.4f * face : 0.25f, 0.06f + 0.14f * (1 - face));
            if (isCap && t > 0.97f) { lum = MathF.Max(lum, 0.6f + 0.3f * face); (ty, tp) = Li.Tint(0.85f, 0.05f); }
            p.M = isCap ? cap : m; p.L = lum * Li.K + 0.03f; p.Y = ty; p.P = tp;
        }, x - w * 2 - 1, baseY - h - 1, x + w * 2 + 1, baseY + 0.3f);
    }

    /// <summary>A ridge running into the picture, its crest at cxAt(depth): cross-sections painted near
    /// over far, each lit on the light's side, its crest a gold line.</summary>
    public static void Ridge(Land l, Func<float, float> cxAt, float d0, float d1, Func<float, float> half, Func<float, float> height, string[] ramp, float y = 0.15f)
    {
        byte m = l.C.Mat($"ridge{l.C.Mats.Count}", ramp, Edge.Contour, 7, bg: 1.2f);
        const int n = 70;
        var sl = new (float cx, float b, float hw, float h)[n];
        for (int i = 0; i < n; i++)
        {
            float dd = d0 + (d1 - d0) * MathF.Pow((i + 0.5f) / n, 1.6f);
            sl[i] = (cxAt(dd), l.Horizon + dd * (l.H - l.Horizon), half(dd), height(dd));
        }
        float lx = l.Sun.x > -50 ? (l.Sun.x > l.W / 2 ? 1 : -1) : 1;
        var N = l.N; var Li = l.Li;
        l.C.Paint((float x, float py, ref Px p) =>
        {
            for (int i = n - 1; i >= 0; i--)
            {
                var s = sl[i];
                float u = (x - s.cx) / s.hw;
                if (MathF.Abs(u) >= 1) continue;
                float top = s.b - s.h * MathF.Pow(1 - u * u, 0.7f);
                if (py < top || py > s.b) continue;
                float face = Math.Clamp(0.45f + 0.55f * u * lx, 0, 1);
                float lum = (0.12f + 0.8f * face) * (0.8f + 0.35f * N.Fbm(x * 0.7f, py * 0.7f, 2));
                var (ty, tp) = Li.Tint(y + 0.6f * face, 0.05f + 0.15f * (1 - face));
                if (py - top < 0.7f) { lum = MathF.Max(lum, 0.55f + 0.35f * face); (ty, tp) = Li.Tint(0.85f * face, 0.05f); }
                p.M = m; p.L = lum * Li.K + 0.03f; p.Y = ty; p.P = tp;
                return;
            }
        }, 0, l.Horizon - 1, l.W, l.H);
    }

    /// <summary>The skyline of a dome or a mound: (1 - u^2)^pow over a half width, from baseY up h.</summary>
    public static Func<float, float> Dome(float cx, float baseY, float hw, float h, float pow = 0.6f, Func<float, float> rough = null)
        => x =>
        {
            float u = (x - cx) / hw;
            if (MathF.Abs(u) >= 1) return baseY + 1;
            return baseY - h * MathF.Pow(1 - u * u, pow) * (rough == null ? 1 : rough(x));
        };

    /// <summary>A few glyphs of a purple accent: flowers, a stain, a wet glint. Drawn from a stream of their own.</summary>
    public static void Accent(Land l, string glyphs, int n, float d0, float d1, float lum = 0.75f, Func<float, float, bool> where = null, string tag = "accent")
    {
        var r = l.C.Sub(tag + glyphs);
        for (int i = 0; i < n; i++)
        {
            float d = r.R(d0, d1), x = r.R(0, l.W), y = l.YAt(d);
            if (where != null && !where(x, y)) continue;
            l.C.Stamp((int)x, (int)y, glyphs[r.I(0, glyphs.Length)], lum * (0.4f + 0.6f * l.Li.K) + 0.1f, 0, 0.9f);
        }
    }

    /// <summary>A pool lying on the ground that holds the sky: brighter than the land around it.</summary>
    public static void Mirror(Land l, Func<float, float, bool> where, float bright = 1f, float shore = float.NaN, float reflect = 0.65f)
    {
        byte m = l.C.Mat($"mirror{l.C.Mats.Count}", Ramps.Water, Edge.Contour, 4, bg: 1.3f);
        var (sl, sy, sp) = l.Far(0.7f);
        float o = l.R.R(0, 100);
        var N = l.N;
        l.C.Paint((float x, float y, ref Px p) =>
        {
            if (y < l.Horizon || !where(x, y)) return;
            float d = l.DepthAt(y);
            float ripple = N.Fbm(o + x * 0.15f, y * 2.2f / (0.3f + d), 2);
            float lum = MathF.Min(1, (sl * 1.25f + 0.22f) * (0.75f + 0.45f * ripple) * bright), yy = sy * 0.9f;
            if (!float.IsNaN(shore) && y > shore)
            {
                // What stands on the far shore, upside down in the water and broken by the ripples.
                float my = 2 * shore - y + (ripple - 0.5f) * 0.6f;
                if (my > 0)
                {
                    var src = l.C.At(x + (ripple - 0.5f) * 0.8f, my);
                    lum += (src.L * 0.8f - lum) * reflect;
                    yy += (src.Y - yy) * reflect * 0.8f;
                }
            }
            p.M = m; p.L = lum;
            p.Y = yy; p.P = MathF.Max(sp, l.Li.Dark ? 0.45f : 0.1f);
        }, 0, l.Horizon, l.W, l.H);
    }
}
