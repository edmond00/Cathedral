#nullable disable
using Cathedral.Game.AreaArt;

namespace MindArtTool;

public static partial class Frames
{
    // ── Vessel: the mind held in a glass of no use ──
    //
    // No shelf, no candle, no label and no cork: a glass hanging in the dark, its form drawn from the
    // mind's id so that no two minds hold the same one. The form is a profile turned about an axis: a
    // half-width r(t) at every height t from the lip (0) to the foot (1), made of bulbs, a neck, a tube
    // that threads stacked chambers, a stem, the whole tilted a little. Inside is the field as a liquid
    // up to a level that stays level whatever the tilt (a vapour in a sealed glass), the motif hung in
    // the widest bulb, the glass bending both. The id draws, in this order and always all of it (so a
    // forced build keeps the rest): the build, its proportions, the foot, the tilt, the fill, the
    // flutes and rings of the glass, the side the light comes from.

    const float G = 1.1f;
    const int ProfileSteps = 600;

    static string Vessel(V v, Mind m, int look)
    {
        int w = v.W, h = v.H;
        var k = v.C.Sub("vessel-look");
        int pick = k.I(0, 3);
        var form = look >= 0 ? (VesselForm)(look % 3) : (VesselForm)pick;
        float maxR = w * k.R(0.19f, 0.28f);
        float neckR = MathF.Max(2.3f, maxR * k.R(0.12f, 0.3f));
        float neckLen = k.R(0.08f, 0.3f);
        float flare = k.F() < 0.5f ? 0 : neckR * k.R(0.2f, 0.7f);
        int foot = k.I(0, 4);                       // 0 round, 1 flat, 2 a stem on a disc, 3 drawn to a point
        float belly = k.R(0.35f, 0.68f), q = k.R(1.6f, 3.4f), p = k.R(0.42f, 0.85f);
        int chambers = k.I(2, 4);
        var weights = new[] { k.R(0.5f, 1), k.R(0.5f, 1), k.R(0.5f, 1) };
        float tube = k.R(0.6f, 1.15f);
        float spindle = k.R(0.55f, 1.5f);
        float stemAt = k.R(0.7f, 0.82f), flatCut = k.R(0.12f, 0.4f);
        float tilt = k.F() < 0.35f ? 0 : k.R(-1, 1) * 0.17f;
        float fill = k.R(0.25f, 0.9f);
        bool vapour = k.F() < 0.5f;
        int flutes = k.F() < 0.4f ? k.I(6, 13) : 0;
        int rings = k.I(0, 3);
        float ringA = k.R(0.15f, 0.85f), ringB = k.R(0.15f, 0.85f);
        float gs = k.F() < 0.5f ? -1 : 1;           // the side the light comes from
        float y0 = h * k.R(0.05f, 0.11f), y1 = h * k.R(0.88f, 0.95f);
        float cx = w / 2f + k.R(-0.04f, 0.04f) * w, py = (y0 + y1) / 2, span = y1 - y0;

        // ── The profile ──
        var bulbs = new List<(float t0, float t1, float rw)>();
        bool sealed_ = form == VesselForm.Spindle;
        bool flat = !sealed_ && foot == 1, stem = !sealed_ && foot == 2, point = !sealed_ && foot == 3;
        float bodyEnd = stem ? stemAt : 1;
        float tubeR = 0;
        switch (form)
        {
            case VesselForm.Spindle:
                break;
            case VesselForm.Chambers:
            {
                // The largest chamber, the motif's, takes the most of the height; none is wider than it is tall.
                int main = 0;
                for (int i = 1; i < chambers; i++) if (weights[i] > weights[main]) main = i;
                weights[main] *= 1.8f;
                float sum = 0, wmax = 0;
                for (int i = 0; i < chambers; i++) { sum += weights[i]; wmax = MathF.Max(wmax, weights[i]); }
                float t = neckLen;
                for (int i = 0; i < chambers; i++)
                {
                    float len = (bodyEnd - neckLen) * weights[i] / sum;
                    float t1 = t + len + (i == chambers - 1 && flat ? len * flatCut : 0);
                    bulbs.Add((t, t1, MathF.Min(maxR * weights[i] / wmax, len * span * 0.8f)));
                    t += len;
                }
                tubeR = neckR * tube;
                break;
            }
            default:
                bulbs.Add((neckLen, bodyEnd + (flat ? (bodyEnd - neckLen) * flatCut : 0), maxR));
                break;
        }
        float Bulb(float t, (float t0, float t1, float rw) b, bool last)
        {
            if (t <= b.t0 || t >= b.t1) return 0;
            float tb = b.t0 + (b.t1 - b.t0) * belly;
            float s = t < tb ? (tb - t) / (tb - b.t0) : (t - tb) / (b.t1 - tb);
            if (last && point && t > tb) return b.rw * MathF.Pow(1 - s, 1.25f);     // drawn down to a point
            return b.rw * MathF.Pow(MathF.Max(0, 1 - MathF.Pow(s, q)), p);
        }
        var prof = new float[ProfileSteps + 1];
        for (int i = 0; i <= ProfileSteps; i++)
        {
            float t = i / (float)ProfileSteps, r = 0;
            if (sealed_)
            {
                float tt = Math.Clamp((t - 0.06f) / 0.88f, 0, 1);
                r = maxR * MathF.Pow(MathF.Max(0, MathF.Sin(MathF.PI * tt)), spindle);
                if (t < 0.08f || t > 0.92f) r = MathF.Max(r, 0.9f);              // the sealed tips
            }
            else
            {
                for (int b = 0; b < bulbs.Count; b++) r = MathF.Max(r, Bulb(t, bulbs[b], b == bulbs.Count - 1));
                float neckTo = bulbs[0].t0 + (bulbs[0].t1 - bulbs[0].t0) * belly;
                if (t < neckTo) r = MathF.Max(r, neckR + (t < 0.05f ? flare * (1 - t / 0.05f) * (1 - t / 0.05f) : 0));
                if (tubeR > 0 && t < bodyEnd) r = MathF.Max(r, tubeR);
                if (stem && t >= bodyEnd - 0.02f) r = MathF.Max(r, t > 0.965f ? maxR * 0.5f : 0.9f);
            }
            prof[i] = r;
        }
        float R(float t) => prof[Math.Clamp((int)(t * ProfileSteps), 0, ProfileSteps)];
        float Slope(float t)
        {
            int i = Math.Clamp((int)(t * ProfileSteps), 1, ProfileSteps - 1);
            return (prof[i + 1] - prof[i - 1]) / (2f / ProfileSteps) / span;
        }

        // World and the vessel's own frame, turned by the tilt about its middle.
        float c = MathF.Cos(tilt), s = MathF.Sin(tilt);
        (float lx, float ly) ToLocal(float x, float y) { float dx = x - cx, dy = y - py; return (cx + dx * c + dy * s, py - dx * s + dy * c); }
        (float x, float y) ToWorld(float lx, float ly) { float dx = lx - cx, dy = ly - py; return (cx + dx * c - dy * s, py + dx * s + dy * c); }

        float Outer(float x, float y)
        {
            var (lx, ly) = ToLocal(x, y);
            float t = (ly - y0) / span;
            if (t < 0 || t > 1) return -1;
            float sl = Slope(t), o = (R(t) - MathF.Abs(lx - cx)) / MathF.Sqrt(1 + sl * sl);
            return MathF.Min(o, MathF.Min(ly - y0 + (sealed_ ? 0 : 0.6f), y1 - ly + 0.6f));
        }
        bool Inner(float x, float y)
        {
            var (lx, ly) = ToLocal(x, y);
            float t = (ly - y0) / span;
            if (t < 0 || t > 1) return false;
            if (stem && t > bodyEnd - 0.01f) return false;
            float sl = Slope(t);
            if ((R(t) - MathF.Abs(lx - cx)) / MathF.Sqrt(1 + sl * sl) <= G) return false;
            if (sealed_ && ly - y0 <= G + 1.5f) return false;
            if (flat && y1 - ly <= G) return false;
            return true;
        }

        // Where the inside reaches, in the world, for the level.
        float top = float.MaxValue, bottom = float.MinValue;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (Inner(x + 0.5f, y + 0.5f)) { top = MathF.Min(top, y + 0.5f); bottom = MathF.Max(bottom, y + 0.5f); }
        bool liquid = !(sealed_ && vapour);
        float mouthY = sealed_ ? top : ToWorld(cx, y0 + span * MathF.Max(0.05f, neckLen * 0.6f)).y;
        float level = liquid ? mouthY + (bottom - mouthY) * (1 - fill) : -1;
        bool Liquid(float x, float y) => Inner(x, y) && (!liquid || y > level);

        // The motif, in the widest bulb.
        float mt = 0.5f, ms = MathF.Min(maxR, span * 0.4f) * 0.58f;
        if (!sealed_)
        {
            var big = bulbs.OrderByDescending(b => b.rw).First();
            float t1 = MathF.Min(big.t1, bodyEnd);
            mt = big.t0 + (t1 - big.t0) * belly;
            ms = MathF.Min(big.rw * 0.62f, (t1 - big.t0) * span * 0.34f);
        }
        var (mx, my0) = ToWorld(cx, y0 + span * mt);
        v.Cx = mx; v.Cy = my0; v.S = MathF.Max(ms, h * 0.12f);

        // ── The dark, and the vessel's own light in it ──
        var (hy, hp) = v.T(v.Main, 0.6f);
        var (ay, ap) = v.T(v.Accent, 0.6f);
        Void(v, 0.06f);
        v.C.Glow(mx, my0, maxR * 1.9f, 0.13f, hy, hp);
        v.C.Glow(mx, my0, maxR * 0.9f, 0.1f, hy, hp);

        // ── Inside: the field as the liquid, bent by the glass ──
        v.Pre = (x, y) =>
        {
            if (!Inner(x, y)) return (x, y);
            var (lx, ly) = ToLocal(x, y);
            float ai = MathF.Max(1, R((ly - y0) / span) - G);
            float u = Math.Clamp((lx - cx) / ai, -0.999f, 0.999f);
            return ToWorld(cx + ai * (0.5f * u + 0.5f * MathF.Asin(u) * 2 / MathF.PI), ly);
        };
        v.Inside = Liquid;
        v.Warp = 0.12f;
        m.Field(v);
        v.Warp = 0;
        byte air = v.Mat("vessel-air", new[] { " ", " ", ".", "·" }, Edge.None, 1, bg: 0.4f);
        v.C.Paint((float x, float y, ref Px px) =>
        {
            if (!Inner(x, y)) return;
            if (!Liquid(x, y)) { px.M = air; px.L = 0.035f + 0.03f * v.N.Fbm(x * 0.3f, y * 0.3f, 2); px.Y = ay * 0.4f; px.P = ap * 0.4f; return; }
            var (lx, ly) = ToLocal(x, y);
            float ai = MathF.Max(1, R((ly - y0) / span) - G), u = (lx - cx) / ai;
            float flute = flutes > 0 ? 0.82f + 0.18f * MathF.Cos(MathF.Asin(Math.Clamp(u, -1, 1)) * flutes) : 1;
            if (!liquid) { px.L = (0.05f + 0.6f * px.L) * flute; return; }
            float under = y - level, deep = (y - level) / MathF.Max(1, bottom - level);
            px.L = Math.Clamp((0.1f + 0.95f * px.L + 0.18f * MathF.Exp(-under / 3f) - 0.12f * deep * deep) * flute, 0, 1);
            px.Y = MathF.Max(px.Y, hy); px.P = MathF.Max(px.P, hp);
        });
        v.Inside = Inner;
        v.BeginMotif();
        m.Motif(v);
        v.Halo(1.4f, 0.85f);
        v.Pre = null;
        v.Inside = (x, y) => true;

        // ── The surface, the bubbles ──
        if (liquid)
        {
            byte meniscus = v.Mat("meniscus", new[] { " ", ".", "-", "~", "≈" }, Edge.None, 10, bg: 0.8f);
            v.C.Paint((float x, float y, ref Px px) =>
            {
                if (!Inner(x, y) || px.M >= v.MotifFrom) return;
                if (MathF.Abs(y - level) < 0.45f) { px.M = meniscus; px.L = 0.6f; px.Y = hy * 1.2f; px.P = hp * 1.2f; }
            });
        }
        var br = v.C.Sub("vessel-bubbles");
        int pwc = v.C.PW;
        bool Free(int x, int y)
        {
            if (x < 0 || y < 0 || x >= w || y >= h || !Liquid(x + 0.5f, y + 0.5f)) return false;
            return v.C.Px[(y * Canvas.S + 2) * pwc + x * Canvas.S + 2].M < v.MotifFrom;
        }
        for (int i = 0; i < (liquid ? 8 : 22); i++)
        {
            float bx = mx + br.R(-0.9f, 0.9f) * maxR, by = bottom;
            for (int j = 0; j < 7; j++)
            {
                by -= br.R(2.5f, 5.5f);
                bx += br.R(-0.6f, 0.6f);
                if (liquid && by < level + 1) break;
                if (!liquid) { if (Free((int)bx, (int)by)) v.C.Stamp((int)bx, (int)by, br.Pick('·', '.', '∙'), br.R(0.35f, 0.7f), ay, ap); break; }
                if (Free((int)bx, (int)by)) v.C.Stamp((int)bx, (int)by, j < 2 ? 'o' : br.Pick('°', '∘', '·'), 0.55f + 0.06f * j, hy, hp);
            }
        }

        // ── The glass: its wall, the mouth seen from a little above, its rings, its flutes, its glints ──
        byte glass = v.Mat("glass", MRamps.Solid, Edge.Contour, 12, bg: 0.6f);
        v.C.Paint((float x, float y, ref Px px) =>
        {
            float o = Outer(x, y);
            if (o <= 0 || Inner(x, y)) return;
            var (lx, _) = ToLocal(x, y);
            px.M = glass; px.L = 0.2f + 0.1f * MathF.Max(0, gs * (lx - cx) / maxR); px.Y = ay * 0.4f; px.P = ap * 0.4f;
        });
        byte rim = v.Mat("glass-rim", MRamps.Solid, Edge.Linear, 13, bg: 0.7f);
        void Ring(float t, float l, bool whole)
        {
            float rr = R(t), ry = MathF.Max(0.6f, rr * 0.16f), ly = y0 + span * t;
            v.C.Paint((float x, float y, ref Px px) =>
            {
                var (lx, ly2) = ToLocal(x, y);
                float e = V.Len((lx - cx) / rr, (ly2 - ly) / ry);
                if (MathF.Abs(e - 1) * MathF.Min(rr, ry * 4) > 0.45f) return;
                if (!whole && ly2 < ly) return;                    // a ring on the body shows its near half
                px.M = rim; px.L = MathF.Max(px.L, l); px.Y = ay * 0.5f; px.P = ap * 0.5f;
            });
        }
        if (!sealed_) Ring(0.002f, 0.45f, true);
        if (stem) Ring(0.985f, 0.3f, true);
        var ringTs = new List<float>();
        if (rings > 0) ringTs.Add(ringA);
        if (rings > 1) ringTs.Add(ringB);
        foreach (float rt in ringTs)
        {
            float t = sealed_ ? 0.1f + 0.8f * rt : neckLen + (bodyEnd - neckLen) * rt;
            if (R(t) > 3) Ring(t, 0.4f, false);
        }
        byte glint = v.Mat("glint", new[] { " ", ".", "'", "¦", "|" }, Edge.None, 14, bg: 0.9f);
        v.C.Paint((float x, float y, ref Px px) =>
        {
            if (!Inner(x, y)) return;
            var (lx, ly) = ToLocal(x, y);
            float t = (ly - y0) / span, ai = R(t) - G;
            if (ai < 3) return;
            float u = (lx - cx) / ai, l = 0;
            if (MathF.Abs(u - gs * 0.74f) * ai < 0.45f) l = 0.8f * MathF.Min(1, (ai - 3) / 3);
            else if (MathF.Abs(u + gs * 0.84f) * ai < 0.3f) l = 0.4f * MathF.Min(1, (ai - 3) / 3);
            else if (flutes > 0 && MathF.Abs(MathF.Cos(MathF.Asin(Math.Clamp(u, -1, 1)) * flutes)) > 0.985f) l = 0.3f;
            if (l > 0) { px.M = glint; px.L = MathF.Max(px.L, l); px.Y = 0; px.P = 0; }
        });

        // The caption: what the glass is, how it hangs and what is in it.
        string build = form switch
        {
            VesselForm.Spindle => "a sealed spindle",
            VesselForm.Chambers => $"{(chambers == 2 ? "two" : "three")} chambers on a tube",
            _ => neckLen > 0.2f ? "a bulb under a long neck" : "a bulb under a short neck",
        };
        var parts = new List<string> { build };
        if (!sealed_) parts.Add(foot switch { 1 => "flat-bottomed", 2 => "on a stem", 3 => "drawn to a point", _ => "round-bottomed" });
        if (flutes > 0) parts.Add($"{flutes} flutes");
        if (ringTs.Count > 0) parts.Add(ringTs.Count == 1 ? "a ring" : "two rings");
        if (tilt != 0) parts.Add(tilt > 0 ? "leaning right" : "leaning left");
        parts.Add(liquid ? (fill > 0.66f ? "nearly full" : fill > 0.4f ? "half full" : "a little in it") : "full of vapour");
        return string.Join(", ", parts);
    }
}
