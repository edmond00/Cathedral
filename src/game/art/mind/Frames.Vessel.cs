#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

public static partial class Frames
{
    // ── Vessel: the mind kept in glass, or brewed in a pot (a concrete frame) ──
    //
    // A glass vessel is a signed distance (cells, > 0 inside its outer face) with a wall `G` cells thick;
    // what is inside is the field as a liquid up to a level (a vapour under a bell jar), the motif hung in
    // it, the glass bending both a little. The mind's id picks, in this order: the vessel, the shelf or the
    // candle behind it, a label, how it is stoppered, the candle's side, a cauldron's chain, the level.

    const float G = 1.1f;

    static string Vessel(V v, MindRecipe m, int look)
    {
        int w = v.W, h = v.H;
        var k = v.C.Sub("vessel-look");
        int pick = k.I(0, 4);
        var shape = look >= 0 ? (VesselShape)(look % 4) : m.Vessel ?? (VesselShape)pick;
        bool candle = k.F() < 0.5f;
        bool label = k.F() < 0.6f;
        int seal = k.I(0, 3);                  // a jar's: 0 a lid, 1 a cloth tied on, 2 a cork under wax
        float side = k.F() < 0.5f ? -1 : 1;    // where the candle stands
        bool hung = k.F() < 0.5f;
        float fill = k.R(0, 1);
        if (shape == VesselShape.Cauldron) return Cauldron(v, m, hung);

        float cx = w / 2f;
        Func<float, float, float> outer;
        float half, bodyTop, bodyBot, level, baseY, mouth, neck;
        bool sphere = false;
        float bcy = 0, R = 0;
        switch (shape)
        {
            case VesselShape.Flask:
            {
                R = h * 0.3f; bcy = h * 0.6f; sphere = true; neck = 3.6f; mouth = h * 0.08f;
                float n = neck, mo = mouth, c = bcy, rr = R;
                outer = (x, y) => MathF.Max(MathF.Max(rr - V.Len(x - cx, y - c), MathF.Min(n - MathF.Abs(x - cx), MathF.Min(y - mo, c - y))),
                                            MathF.Min(n + 1 - MathF.Abs(x - cx), MathF.Min(y - mo, mo + 1.3f - y)));
                half = R; bodyTop = bcy - R; bodyBot = bcy + R;
                level = bcy - R * (0.5f + 0.3f * fill);
                baseY = bodyBot;
                v.Cy = bcy; v.S = R * 0.64f;
                break;
            }
            case VesselShape.BellJar:
            {
                half = w * 0.235f; float yS = h * 0.4f, yB = h * 0.86f, a = half;
                outer = (x, y) => MathF.Min(a - V.Len(x - cx, MathF.Max(0, yS - y)), yB - y);
                bodyTop = yS - half; bodyBot = yB; level = -1; baseY = yB; mouth = bodyTop; neck = 0;
                v.Cy = h * 0.56f; v.S = h * 0.26f;
                break;
            }
            default:
            {
                half = w * 0.235f; bodyTop = h * 0.27f; bodyBot = h * 0.88f; neck = half * 0.7f; mouth = h * 0.15f;
                float rc = half * 0.45f, a = half, t = bodyTop, b = bodyBot, n = neck, mo = mouth;
                outer = (x, y) => MathF.Max(MathF.Max(RBox(x, y, cx, (t + b) / 2, a, (b - t) / 2, rc),
                                                      MathF.Min(n - MathF.Abs(x - cx), MathF.Min(y - mo, t + rc - y))),
                                            MathF.Min(n + 1.2f - MathF.Abs(x - cx), MathF.Min(y - mo, mo + 1.4f - y)));
                level = bodyTop + 1 + (mouth + 3 - bodyTop - 1) * fill;
                baseY = bodyBot;
                if (label) { v.Cy = bodyTop + (bodyBot - bodyTop) * 0.42f; v.S = (bodyBot - bodyTop) * 0.3f; }
                else { v.Cy = (bodyTop + bodyBot) / 2; v.S = (bodyBot - bodyTop) * 0.36f; }
                break;
            }
        }
        v.Cx = cx;
        bool Inner(float x, float y) => outer(x, y) > G;
        // The surface rises a little where it meets the glass.
        float Surface(float x) => level - 1.1f * MathF.Exp(-(half - G - MathF.Abs(x - cx)) / 1.3f);
        bool Liquid(float x, float y) => Inner(x, y) && (level < 0 || y > Surface(x));

        // ── Behind it: a shelf among other jars, or a table by a candle ──
        var (my, mp) = v.T(v.Main, 0.5f);
        var (ay, ap) = v.T(v.Accent, 0.6f);
        float flameX = cx + side * w * 0.39f, flameY = baseY - 14;
        if (!candle)
        {
            byte wall = v.Mat("shelf-back", new[] { " ", " ", ".", ":" }, Edge.None, 0, bg: 0.5f);
            v.C.Paint((float x, float y, ref Px p) =>
            {
                bool joint = x % 7.3f < 0.3f;
                float l = joint ? 0.01f : 0.04f + 0.05f * v.N.Fbm(x * 0.9f, y * 0.12f, 3);
                p.M = wall; p.L = l * (0.6f + 0.4f * MathF.Min(1, y / (h * 0.5f))); p.Y = 0.25f; p.P = 0;
            });
            byte board = v.Mat("shelf", MRamps.Solid, Edge.Contour, 3, bg: 0.7f);
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float d = y - baseY;
                if (d < -0.2f || d > 3.6f) return;
                p.M = board; p.Y = 0.35f; p.P = 0;
                p.L = d < 1.2f ? 0.2f + 0.04f * v.N.Fbm(x * 0.3f, 1, 2) : d < 1.6f ? 0.3f : 0.1f + 0.03f * v.N.Fbm(x * 0.5f, 5, 2);
            });
            v.C.Paint((float x, float y, ref Px p) => { float d = y - baseY - 3.6f; if (d > 0) p.L *= 0.3f + 0.7f * MathF.Min(1, d / 3); });
            // The neighbours, cut by the edges: a bottle, a squat pot, a little flask.
            var nr = v.C.Sub("vessel-neighbours");
            foreach (float s in new[] { -1f, 1f })
            {
                int kind = nr.I(0, 3);
                float b = nr.R(5, 8), hb = kind == 1 ? nr.R(9, 13) : nr.R(16, 26);
                float ncx = cx + s * (half + 3 + b + nr.R(0, 3));
                Neighbour(v, kind, ncx, baseY, b, hb, nr.R(0.3f, 0.7f));
            }
        }
        else
        {
            float back = baseY - 4;
            byte wall = v.Mat("plaster", new[] { " ", " ", ".", "·", ":" }, Edge.None, 0, bg: 0.5f);
            byte table = v.Mat("table", new[] { " ", ".", "-", "=" }, Edge.Contour, 2, bg: 0.6f);
            v.C.Paint((float x, float y, ref Px p) =>
            {
                if (y < back)
                {
                    p.M = wall; p.L = 0.03f + 0.04f * v.N.Fbm(x * 0.15f, y * 0.15f, 4); p.Y = 0.1f; p.P = 0;
                }
                else
                {
                    float d = y - back;
                    bool joint = MathF.Abs((d * 1.0f) % 3.3f) < 0.25f;
                    p.M = table; p.L = joint ? 0.02f : 0.07f + 0.04f * v.N.Fbm(x * 0.12f, y * 1.4f, 3); p.Y = 0.35f; p.P = 0;
                }
            });
            // The vessel's shadow, thrown on the wall away from the flame.
            v.C.Paint((float x, float y, ref Px p) =>
            {
                if (y >= back) return;
                float sx = cx + (x - cx - (-side) * 9) / 1.15f, sy = baseY - (baseY - y) / 1.1f;
                if (outer(sx, sy) > 0) p.L *= 0.35f;
            });
            // The light through the liquid, thrown on the table on the far side.
            v.C.Glow(cx - side * half * 0.85f, baseY - 1, half * 0.7f, 0.25f, my * 1.6f, mp * 1.6f, 3f);
            v.C.Glow(flameX, flameY, w * 0.42f, 0.22f, 0.8f, 0);
        }

        // ── A bell jar's plinth ──
        if (shape == VesselShape.BellJar)
        {
            byte wood = v.Mat("plinth", MRamps.Solid, Edge.Contour, 9, bg: 0.8f);
            float pw = w * 0.3f;
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float dx = MathF.Abs(x - cx), d = y - baseY;
                bool top = d >= -0.3f && d < 1.4f && dx < pw - 1.5f, body = d >= 1.4f && d < 6f && dx < pw;
                if (!top && !body) return;
                p.M = wood; p.Y = 0.45f; p.P = 0;
                p.L = top ? 0.3f : 0.14f + 0.06f * v.N.Fbm(x * 0.8f, y * 0.3f, 2) + (d < 2 ? 0.1f : 0);
            });
        }

        // ── Inside: the field as the liquid, the motif in it, both bent by the glass ──
        float ai = (sphere ? R : half) - G;
        v.Pre = (x, y) =>
        {
            if (!Inner(x, y)) return (x, y);
            if (sphere)
            {
                float dx = x - cx, dy = y - bcy, r = V.Len(dx, dy);
                if (r < 1e-3f) return (x, y);
                float t = MathF.Min(0.999f, r / ai), f = 0.5f * t + 0.5f * MathF.Asin(t) * 2 / MathF.PI;
                return (cx + dx / r * f * ai, bcy + dy / r * f * ai);
            }
            float u = Math.Clamp((x - cx) / ai, -0.999f, 0.999f);
            return (cx + ai * (0.5f * u + 0.5f * MathF.Asin(u) * 2 / MathF.PI), y);
        };
        v.Inside = Liquid;
        v.Warp = 0.12f;
        m.Field(v);
        v.Warp = 0;
        byte murk = v.Mat("vessel-air", new[] { " ", " ", ".", "·" }, Edge.None, 1, bg: 0.4f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            if (!Inner(x, y)) return;
            if (!Liquid(x, y)) { p.L *= 0.75f; p.Y = p.Y * 0.6f + ay * 0.3f; p.P = p.P * 0.6f + ap * 0.3f; if (p.M == 0) p.M = murk; return; }
            if (level < 0) { p.L = 0.04f + 0.55f * p.L; return; }          // a vapour under a bell jar, thinner
            float under = y - Surface(x), deep = (y - level) / MathF.Max(1, bodyBot - level);
            p.L = Math.Clamp(0.12f + 0.95f * p.L + 0.2f * MathF.Exp(-under / 3f) - 0.14f * deep * deep, 0, 1);
            p.Y = MathF.Max(p.Y, my); p.P = MathF.Max(p.P, mp);
        });
        v.Inside = Inner;
        v.BeginMotif();
        m.Motif(v);
        v.Halo(1.4f, 0.85f);
        v.Pre = null;
        v.Inside = (x, y) => true;

        // ── The surface, the bubbles, the motes ──
        if (level > 0)
        {
            byte meniscus = v.Mat("meniscus", new[] { " ", ".", "-", "~", "≈" }, Edge.None, 10, bg: 0.8f);
            v.C.Paint((float x, float y, ref Px p) =>
            {
                if (!Inner(x, y) || p.M >= v.MotifFrom) return;
                if (MathF.Abs(y - Surface(x)) < 0.45f) { p.M = meniscus; p.L = 0.6f; p.Y = my * 1.2f; p.P = mp * 1.2f; }
            });
        }
        var br = v.C.Sub("vessel-bubbles");
        int pwc = v.C.PW;
        bool Free(int x, int y)
        {
            if (!Liquid(x + 0.5f, y + 0.5f)) return false;
            var px = v.C.Px[(y * Canvas.S + 2) * pwc + x * Canvas.S + 2];
            return px.M < v.MotifFrom;
        }
        for (int i = 0; i < (level < 0 ? 22 : 7); i++)
        {
            float bx = cx + br.R(-0.8f, 0.8f) * ai, by = bodyBot - 2;
            for (int j = 0; j < 6; j++)
            {
                by -= br.R(2.5f, 5.5f);
                bx += br.R(-0.6f, 0.6f);
                if (by < (level < 0 ? bodyTop : level) + 1) break;
                if (level < 0) { if (Free((int)bx, (int)by)) v.C.Stamp((int)bx, (int)by, br.Pick('·', '.', '∙'), br.R(0.35f, 0.7f), ay, ap); break; }
                if (Free((int)bx, (int)by)) v.C.Stamp((int)bx, (int)by, j < 2 ? 'o' : br.Pick('°', '∘', '·'), 0.55f + 0.08f * j, my, mp);
            }
        }

        // ── The glass, its stopper and its glints ──
        byte glass = v.Mat("glass", MRamps.Solid, Edge.Contour, 12, bg: 0.6f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float o = outer(x, y);
            if (o <= 0 || o > G) return;
            p.M = glass; p.L = 0.2f + 0.08f * MathF.Max(0, -side * (x - cx) / half); p.Y = ay * 0.4f; p.P = ap * 0.4f;
        });
        byte glint = v.Mat("glint", new[] { " ", ".", "'", "¦", "|" }, Edge.None, 13, bg: 0.9f);
        float gs = candle ? side : -1;   // the bright side is the flame's, else the left
        v.C.Paint((float x, float y, ref Px p) =>
        {
            if (!Inner(x, y)) return;
            float l;
            if (sphere)
            {
                float dx = x - cx, dy = y - bcy, r = V.Len(dx, dy), a = MathF.Atan2(dy, dx * gs);
                if (y < bcy - R) { l = MathF.Abs(x - (cx + gs * neck * 0.45f)) < 0.5f ? 0.75f : 0; }
                else l = MathF.Abs(r - ai * 0.8f) < 0.55f && a < -1.75f && a > -2.75f ? 0.85f : (V.Len(dx - gs * ai * 0.4f, dy + ai * 0.45f) < 0.9f ? 1 : 0);
            }
            else
            {
                float gx = cx + gs * ai * 0.72f, gx2 = cx - gs * ai * 0.82f;
                l = MathF.Abs(x - gx) < 0.45f && y > bodyTop + 3 && y < bodyBot - 3 ? 0.8f
                  : MathF.Abs(x - gx2) < 0.3f && y > bodyTop + 6 && y < bodyTop + 14 ? 0.45f : 0;
                if (shape == VesselShape.BellJar && y < bodyTop + half)
                {
                    float r = V.Len(x - cx, y - (bodyTop + half)), a = MathF.Atan2(y - (bodyTop + half), (x - cx) * gs);
                    if (MathF.Abs(r - ai * 0.82f) < 0.5f && a < -0.6f && a > -1.4f) l = 0.85f;
                }
            }
            if (l > 0) { p.M = glint; p.L = MathF.Max(p.L, l); p.Y = 0; p.P = 0; }
        });

        string stopper = "";
        byte cap = v.Mat("stopper", MRamps.Solid, Edge.Contour, 14, bg: 0.8f);
        if (shape == VesselShape.Flask)
        {
            stopper = "corked";
            v.C.Paint((float x, float y, ref Px p) =>
            {
                if (MathF.Abs(x - cx) < neck * 0.95f && y > mouth - 3 && y < mouth + 2.4f)
                { p.M = cap; p.L = 0.28f + 0.08f * v.N.Value(x * 2, y * 2); p.Y = 0.45f; p.P = 0; }
            });
        }
        else if (shape == VesselShape.BellJar)
        {
            float ky = bodyTop - 1.2f;
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float d = V.Len(x - cx, (y - ky) * 1.2f);
                if (d < 1.7f) { p.M = cap; p.L = 0.3f + 0.3f * MathF.Max(0, 1 - V.Len(x - cx + gs * -0.5f, y - ky + 0.5f)); p.Y = ay * 0.4f; p.P = ap * 0.4f; }
            });
        }
        else if (seal == 0)
        {
            stopper = "lidded";
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float dx = MathF.Abs(x - cx);
                bool lid = dx < neck + 1.8f - MathF.Max(0, mouth - 1.2f - y) * 1.4f && y > mouth - 2.4f && y < mouth + 0.2f;
                bool knob = V.Len(x - cx, (y - (mouth - 3.4f)) * 1.3f) < 1.7f;
                if (lid || knob) { p.M = cap; p.L = 0.22f + 0.1f * MathF.Max(0, gs * (x - cx) / neck); p.Y = ay * 0.5f; p.P = ap * 0.5f; }
            });
        }
        else if (seal == 1)
        {
            stopper = "tied with a cloth";
            byte cloth = v.Mat("cloth", new[] { " ", ".", ":", "≡" }, Edge.Contour, 14, bg: 0.8f);
            byte cord = v.Mat("cord", MRamps.Solid, Edge.Contour, 15, bg: 0.6f);
            float cw = neck + 2.2f;
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float dx = MathF.Abs(x - cx);
                float hem = mouth + 4.2f + 0.8f * MathF.Sin(x * 1.1f);
                bool dome = V.Len((x - cx) / cw, (y - mouth) / 2.6f) < 1 && y < mouth;
                bool skirt = y >= mouth && y < hem && dx < cw + (y - mouth) * 0.3f;
                if (!dome && !skirt) return;
                if (MathF.Abs(y - (mouth + 1.8f)) < 0.45f && dx < cw + 0.6f) { p.M = cord; p.L = 0.12f; p.Y = 0.3f; p.P = 0; return; }
                p.M = cloth; p.L = 0.25f + 0.12f * (0.5f + 0.5f * MathF.Sin((x - cx) * 1.6f)) * (y > mouth ? 1 : 0.5f); p.Y = my * 0.6f; p.P = mp * 0.6f;
            });
            float tx = cx + gs * (cw + 0.4f);
            v.C.Curve(cord, tx, mouth + 1.8f, tx + gs * 1.5f, mouth + 4, tx + gs * 0.6f, mouth + 7.5f, 0.6f, 0.4f, 0.14f, 0.3f, 0);
            v.C.Curve(cord, tx, mouth + 1.8f, tx + gs * 3f, mouth + 3, tx + gs * 3.2f, mouth + 6.5f, 0.6f, 0.4f, 0.14f, 0.3f, 0);
        }
        else
        {
            stopper = "corked under wax";
            var dr = v.C.Sub("vessel-wax");
            float cw = neck * 0.62f, top = mouth - 3.2f;
            var drips = new (float x, float len)[] { (cx - cw * dr.R(0.3f, 0.8f), dr.R(2.5f, 5)), (cx + cw * dr.R(0.2f, 0.9f), dr.R(1.5f, 4)) };
            var (wy, wp) = v.T(v.Main == Hue.Purple || v.Accent == Hue.Purple ? Hue.Purple : Hue.Gold, 0.85f);
            byte wax = v.Mat("wax", MRamps.Solid, Edge.Contour, 15, bg: 0.8f);
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float dx = MathF.Abs(x - cx);
                bool cork = dx < cw && y > top && y < mouth + 1.5f;
                bool blob = V.Len(dx / (cw + 0.8f), (y - top) / 1.6f) < 1;
                bool drip = false;
                foreach (var (ddx, len) in drips)
                    if (MathF.Abs(x - ddx) < 0.6f && y >= top && y < top + len || V.Len(x - ddx, y - (top + len)) < 0.85f) drip = true;
                if (blob || drip) { p.M = wax; p.L = 0.55f + 0.15f * MathF.Max(0, gs * (x - cx) / cw); p.Y = wy * 0.8f; p.P = wp * 0.8f; }
                else if (cork) { p.M = cap; p.L = 0.26f + 0.08f * v.N.Value(x * 2, y * 2); p.Y = 0.45f; p.P = 0; }
            });
        }

        // ── The name: a label on the jar, a tag on the flask's neck, a plaque on the plinth ──
        string named = "";
        if (label)
        {
            byte paper = v.Mat("label", new[] { " ", ".", ":", "=", "≡" }, Edge.Contour, 16, bg: 0.9f);
            string text = m.Name;
            switch (shape)
            {
                case VesselShape.Flask:
                {
                    float tx0 = cx + neck + 5, ty0 = h * 0.17f, tw = text.Length + 3;
                    if (tx0 + tw > w - 1) break;
                    named = "tagged";
                    byte cord = v.Mat("tag-string", MRamps.Solid, Edge.None, 15, bg: 0.5f);
                    v.C.Curve(cord, cx + neck, mouth + 3, tx0 - 2, mouth + 4, tx0 + 0.5f, ty0 + 1.5f, 0.35f, 0.35f, 0.3f, 0.3f, 0);
                    v.C.Paint((float x, float y, ref Px p) =>
                    {
                        float dx = x - tx0, dy = y - ty0;
                        if (dx < 0 || dx > tw || dy < 0 || dy > 3) return;
                        if (dx < 1.4f && (dy < 1.4f - dx || dy > 1.6f + dx)) return;     // the clipped end
                        p.M = paper; p.L = V.Len(dx - 1.4f, dy - 1.5f) < 0.5f ? 0.02f : 0.34f + 0.05f * v.N.Value(x, y); p.Y = 0.25f; p.P = 0;
                    });
                    v.C.StampText((int)(tx0 + 2.5f), (int)(ty0 + 1.5f), text, 1f);
                    break;
                }
                case VesselShape.BellJar:
                {
                    float pw = text.Length / 2f + 2;
                    if (pw > w * 0.3f - 1) break;
                    named = "a plaque";
                    byte brass = v.Mat("plaque", new[] { " ", ".", ":", "=", "≡" }, Edge.Contour, 16, bg: 0.9f);
                    v.C.Paint((float x, float y, ref Px p) =>
                    {
                        if (MathF.Abs(x - cx) < pw && y > baseY + 2 && y < baseY + 5) { p.M = brass; p.L = 0.34f; p.Y = 0.7f; p.P = 0; }
                    });
                    v.C.StampText((int)MathF.Round(cx - text.Length / 2f), (int)(baseY + 3.5f), text, 1f);
                    break;
                }
                default:
                {
                    float lw = MathF.Max(text.Length / 2f + 2.5f, half * 0.55f);
                    if (lw > half - 2) break;
                    named = "labelled";
                    float ly0 = bodyBot - (bodyBot - bodyTop) * 0.28f, ly1 = ly0 + 5.5f;
                    v.C.Paint((float x, float y, ref Px p) =>
                    {
                        float t = (x - cx) / lw, bow = 0.9f * t * t;
                        if (MathF.Abs(t) > 1 || y < ly0 + bow || y > ly1 + bow) return;
                        bool rule = MathF.Abs(y - (ly0 + bow + 1.1f)) < 0.2f || MathF.Abs(y - (ly1 + bow - 1.1f)) < 0.2f;
                        p.M = paper; p.L = rule ? 0.12f : 0.34f + 0.06f * v.N.Value(x * 0.7f, y) - 0.1f * t * t; p.Y = 0.3f; p.P = 0;
                    });
                    int row = (int)((ly0 + ly1) / 2);
                    v.C.StampText((int)MathF.Round(cx - text.Length / 2f), row, text, 1f);
                    break;
                }
            }
        }

        // ── The candle, last: it stands in front of the wall it lights ──
        if (candle)
        {
            byte wax = v.Mat("candle", MRamps.Solid, Edge.Contour, 17, bg: 0.8f);
            byte flame = v.Mat("flame", MRamps.Glow, Edge.None, 18, bg: 1.2f);
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float dx = x - flameX;
                if (MathF.Abs(dx) < 1.3f && y > flameY + 1.2f && y < baseY - 1)
                { p.M = wax; p.L = 0.42f + 0.2f * MathF.Max(0, 1 - (y - flameY) / 6) - 0.1f * dx * side; p.Y = 0.3f; p.P = 0; }
                else if (V.Len(dx / 3.4f, (y - (baseY - 1)) / 0.9f) < 1 && y > baseY - 1.6f)
                { p.M = wax; p.L = 0.2f; p.Y = 0.5f; p.P = 0; }
                else if (V.Len(dx / 0.8f, (y - flameY + 0.3f) / (y < flameY ? 2f : 1.2f)) < 1)
                { p.M = flame; p.L = 1; p.Y = 0.9f; p.P = 0; }
            });
            v.C.Glow(flameX, flameY, 5, 0.5f, 0.9f, 0);
        }

        string vessel = shape switch { VesselShape.Flask => "flask", VesselShape.BellJar => "bell jar", _ => "jar" };
        var parts = new List<string> { vessel };
        if (stopper != "") parts.Add(stopper);
        if (named != "") parts.Add(named);
        parts.Add(candle ? "by a candle" : "on a shelf");
        return string.Join(", ", parts);
    }

    /// <summary>A rounded box: positive inside, in cells.</summary>
    static float RBox(float x, float y, float cx, float cy, float hx, float hy, float r)
    {
        float qx = MathF.Abs(x - cx) - (hx - r), qy = MathF.Abs(y - cy) - (hy - r);
        return -(V.Len(MathF.Max(qx, 0), MathF.Max(qy, 0)) + MathF.Min(MathF.Max(qx, qy), 0) - r);
    }

    /// <summary>Another vessel on the shelf, half in the dark: a bottle, a squat pot or a small flask.</summary>
    static void Neighbour(V v, int kind, float cx, float baseY, float b, float hb, float fill)
    {
        Func<float, float, float> sd = kind switch
        {
            1 => (x, y) => MathF.Max(RBox(x, y, cx, baseY - hb / 2, b, hb / 2, b * 0.5f), MathF.Min(b * 0.8f - MathF.Abs(x - cx), MathF.Min(y - (baseY - hb - 1.5f), baseY - hb + 2 - y))),
            2 => (x, y) => MathF.Max(b * 1.1f - V.Len(x - cx, y - (baseY - b * 1.1f)), MathF.Min(1.6f - MathF.Abs(x - cx), MathF.Min(y - (baseY - b * 2.2f - 6), baseY - b - y))),
            _ => (x, y) => MathF.Max(RBox(x, y, cx, baseY - hb * 0.35f, b, hb * 0.35f, b * 0.6f), MathF.Min(1.7f - MathF.Abs(x - cx), MathF.Min(y - (baseY - hb), baseY - hb * 0.5f - y))),
        };
        float top = kind == 2 ? baseY - b * 2.2f : baseY - hb * (kind == 1 ? 1 : 0.7f);
        float level = baseY - (baseY - top) * fill;
        byte rim = v.Mat("other-glass", MRamps.Solid, Edge.Contour, 4, bg: 0.4f);
        byte inside = v.Mat("other-inside", new[] { " ", ".", ":", "∘" }, Edge.None, 3, bg: 0.4f);
        var (ay, ap) = v.T(v.Accent == Hue.Grey ? v.Main : v.Accent, 0.7f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float d = sd(x, y);
            if (d <= 0) return;
            if (d < 0.8f) { p.M = rim; p.L = 0.13f; p.Y = 0.1f; p.P = 0; return; }
            bool wet = y > level;
            p.M = inside;
            p.L = wet ? 0.07f + 0.07f * v.N.Fbm(x * 0.3f, y * 0.3f, 2) : 0.025f;
            (p.Y, p.P) = wet ? (ay, ap) : (0, 0);
            if (MathF.Abs(x - (cx - b * 0.55f)) < 0.35f && y > top + 2 && y < baseY - 2) { p.L = 0.3f; p.Y = 0; p.P = 0; }
        });
    }

    // ── The cauldron: the mind brewed, rising from the pot in its steam ──

    static string Cauldron(V v, MindRecipe m, bool hung)
    {
        int w = v.W, h = v.H;
        float cx = w / 2f, rimY = h * 0.6f, rx = w * 0.27f, ry = 3.2f;
        float bodyCy = h * 0.71f, brx = w * 0.3f, bry = h * 0.16f, bottom = bodyCy + bry;
        var (my, mp) = v.T(v.Main, 0.6f);

        // The hearth: dark courses of stone, lit from the fire below.
        byte wall = v.Mat("hearth", new[] { " ", " ", ".", ":" }, Edge.None, 0, bg: 0.5f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            int course = (int)(y / 3.4f);
            float bx = x + (course % 2) * 3.5f;
            bool joint = y - course * 3.4f < 0.35f || bx % 7f < 0.35f;
            float fire = MathF.Exp(-V.Len(x - cx, (y - h) * 1.4f) / 22f);
            p.M = wall; p.L = (joint ? 0.01f : 0.04f + 0.03f * v.N.Fbm(x * 0.4f, y * 0.4f, 2)) + 0.22f * fire * (joint ? 0.3f : 1);
            p.Y = 0.75f * fire; p.P = 0;
        });

        // The steam: the field, thin and rising, widening as it goes.
        float Plume(float x, float y)
        {
            if (y > rimY) return -1;
            float rise = rimY - y, hw = rx * 0.55f + rise * 0.35f + 6 * (v.N.Fbm(y * 0.12f, x * 0.02f + 3, 2) - 0.5f);
            return hw - MathF.Abs(x - cx + 4 * MathF.Sin(rise * 0.12f));
        }
        v.Cx = cx; v.Cy = h * 0.3f; v.S = h * 0.21f;
        v.Inside = (x, y) => Plume(x, y) > 0;
        v.Warp = 0.3f;
        m.Field(v);
        v.Warp = 0;
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float pl = Plume(x, y);
            if (pl <= 0) return;
            float edge = MathF.Min(1, pl / 6), f = v.N.Fbm(x * 0.12f + y * 0.04f, y * 0.22f, 3);
            float wisp = Math.Clamp((f - 0.42f) / 0.25f, 0, 1);
            p.L = MathF.Max(p.L * 0.75f * edge * (0.25f + 0.75f * wisp), 0.03f) + 0.12f * MathF.Exp(-(rimY - y) / 5);
        });
        v.Inside = (x, y) => true;
        v.Melt = 0.03f;
        v.BeginMotif();
        m.Motif(v);
        v.Halo(1.6f, 0.85f);
        v.Melt = 0;

        // The chain, or the legs, and the fire.
        byte iron = v.Mat("iron", MRamps.Solid, Edge.Contour, 10, bg: 0.8f);
        if (hung)
        {
            byte chain = v.Mat("chain", new[] { " ", ".", "o", "0" }, Edge.Contour, 9, bg: 0.7f);
            float bailTop = rimY - rx * 0.55f;
            v.C.Paint((float x, float y, ref Px p) =>
            {
                if (y > bailTop) return;
                float link = (y % 2.4f) / 2.4f;
                bool on = link < 0.5f ? V.Len((x - cx) / 0.9f, (link - 0.25f) * 2.4f / 1.2f) is > 0.45f and < 1 : MathF.Abs(x - cx) < 0.3f;
                if (on) { p.M = chain; p.L = 0.25f; p.Y = 0.3f; p.P = 0; }
            });
            // The bail, from lug to lug over the pot.
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float r = V.Len((x - cx) / (rx + 1), (y - rimY) / (rimY - bailTop));
                if (y < rimY && MathF.Abs(r - 1) < 0.035f) { p.M = iron; p.L = 0.2f; p.Y = 0.3f; p.P = 0; }
            });
        }
        // The fire under it, and the logs.
        byte fire = v.Mat("fire", MRamps.Glow, Edge.None, 8, bg: 1.1f);
        byte log = v.Mat("log", MRamps.Solid, Edge.Contour, 7, bg: 0.6f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float dx = x - cx;
            if (y > h - 2.6f && MathF.Abs(dx) < rx * 0.9f && MathF.Abs(MathF.Abs(dx) - (h - y) * 2.5f) < 9)
            { p.M = log; p.L = 0.1f + 0.1f * v.N.Value(x, y); p.Y = 0.6f; p.P = 0; return; }
            // Tongues: a column's reach is its own, and each narrows to a point as it rises.
            float up = h - 2.2f - y, col = v.N.Fbm(x * 0.45f, 7.3f, 2), reach = 2 + (h - bottom + 1) * col * 1.3f;
            if (up < 0 || MathF.Abs(dx) > rx * 0.85f || up > reach) return;
            float tongue = MathF.Sin(x * 1.3f + v.N.Value(x * 0.2f, y * 0.3f) * 3) * 0.5f + 0.5f;
            if (tongue < up / reach * 0.9f) return;
            p.M = fire; p.L = 0.5f + 0.4f * (1 - up / reach); p.Y = 0.9f; p.P = 0;
        });
        if (!hung)
            foreach (float lx in new[] { -0.6f, 0, 0.6f })
            {
                float fx = cx + lx * brx;
                v.C.Paint((float x, float y, ref Px p) =>
                {
                    if (MathF.Abs(x - fx) < 1.4f - (y - bottom) * 0.15f && y > bottom - 2 && y < h - 0.5f) { p.M = iron; p.L = 0.12f; p.Y = 0.4f; p.P = 0; }
                });
            }

        // The pot: black iron, the fire's light on its belly, a dull sheen up on one side.
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float e = V.Len((x - cx) / brx, (y - bodyCy) / bry);
            if (e >= 1 || y < rimY) return;
            float below = Math.Clamp((y - bodyCy) / bry, 0, 1), sheen = MathF.Exp(-V.Len((x - (cx - brx * 0.45f)) / 4, (y - (bodyCy - bry * 0.35f)) / 3));
            float lip = MathF.Max(0, e - 0.86f) / 0.14f * below;     // the fire's light caught on the belly's edge
            p.M = iron; p.L = 0.07f + 0.3f * below * below * below + 0.22f * sheen + 0.35f * lip; p.Y = 0.8f * below; p.P = 0;
        });
        // The rim, and the brew inside it: the field again, seen flat, glowing.
        v.Cx = cx; v.Cy = rimY; v.S = rx * 0.9f;
        v.Pre = (x, y) => (x, rimY + (y - rimY) * rx / ry);
        v.Inside = (x, y) => V.Len((x - cx) / (rx - 1.4f), (y - rimY) / (ry - 1)) < 1;
        m.Field(v);
        v.Pre = null; v.Inside = (x, y) => true;
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float e = V.Len((x - cx) / (rx - 1.4f), (y - rimY) / (ry - 1));
            if (e < 1) { p.L = 0.25f + 0.6f * p.L; return; }
            float o = V.Len((x - cx) / rx, (y - rimY) / ry);
            if (o < 1) { p.M = iron; p.L = 0.16f + 0.12f * MathF.Max(0, -(x - cx) / rx); p.Y = 0.2f; p.P = 0; }
        });
        v.C.Glow(cx, rimY - 1, rx * 0.9f, 0.25f, my, mp, 2.5f);
        v.C.Glow(cx, h + 1, rx * 1.1f, 0.35f, 0.9f, 0, 1.6f);
        var br = v.C.Sub("vessel-bubbles");
        for (int i = 0; i < 6; i++)
            v.C.Stamp((int)(cx + br.R(-0.75f, 0.75f) * rx), (int)(rimY + br.R(-1.2f, 1.2f)), br.Pick('o', '°', 'O'), 0.85f, my, mp);

        return (hung ? "cauldron, hung on a chain" : "cauldron, on legs over the fire");
    }
}
