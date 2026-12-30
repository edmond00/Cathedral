#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

// ── The historical minds: one more setting for each way of taking an event (see Historical.cs) ──
//
// Beside the four of Frames.History.cs. Praise carries its subject in procession on a banner, blame
// puts it behind bars, grief keeps a night of candles before it, scorn hangs it on strings in a
// puppet booth. Each writes the mind's name on something the setting has: the banner's band, the
// plate on the bars, the step under the candles, the board over the stage.

public static partial class Frames
{
    // ── Praise: a banner carried in procession ──
    public static string Gonfalon(V v, Converter.Grit grit, SymDef main, string title)
    {
        grit.Dropout = 0; grit.Corrupt = 0;
        Stage(v);
        byte sky = v.Mat("gf-sky", MRamps.Rays, Edge.None, 1, bg: 0.7f);
        byte pole = v.Mat("gf-pole", MRamps.Solid, Edge.Contour, 4, bg: 0.9f);
        byte cloth = v.Mat("gf-cloth", new[] { " " }, Edge.Contour, 5, bg: 1f);
        byte trim = v.Mat("gf-trim", MRamps.Solid, Edge.None, 6, bg: 1f);
        byte lance = v.Mat("gf-lance", MRamps.Solid, Edge.None, 2, bg: 0.6f);
        float gx = SX(v, 0), gy = SY(v, -0.2f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float a = MathF.Atan2(y - gy, x - gx), d = V.Len(x - gx, y - gy);
            p.M = sky; p.Y = 0.7f; p.P = 0;
            p.L = 0.06f + 0.34f * MathF.Max(0, MathF.Cos(a * 12)) * Sat(1.15f - d / 48f);
        });
        // The lances of those who walk before and behind, pennons on some.
        for (int i = -6; i <= 6; i++)
        {
            if (i == 0) continue;
            float lx = i * 0.205f, top = -0.30f - 0.16f * MathF.Abs(MathF.Sin(i * 2.7f)), lean = i * 0.008f;
            bool pennon = (i & 1) == 0;
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float sx = UX(v, x), sy = UY(v, y);
                float at = lx + lean * (0.9f - sy);
                bool shaft = sy > top && MathF.Abs(sx - at) < 0.018f;
                float px = sx - at, py = sy - top - 0.05f;
                bool flag = pennon && px > 0 && px < 0.15f && MathF.Abs(py - 0.05f) < 0.06f * (1 - px / 0.15f);
                if (!shaft && !flag) return;
                p.M = lance; p.L = flag ? 0.62f : 0.42f; p.Y = flag ? 0.8f : 0.1f; p.P = 0;
            });
        }
        // The banner: a cloth from a crossbar, cut into three tails, waving a little.
        const float bx = 0.60f, by0 = -0.70f, by1 = 0.62f;
        float Wave(float sy) => 0.022f * MathF.Sin(sy * 5.2f + 0.6f) * Sat((sy - by0) * 1.4f);
        float Foot(float sx) => by1 + 0.26f * MathF.Abs(MathF.Sin((sx / bx * 1.5f + 0.5f) * MathF.PI));
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            if (MathF.Abs(sx) < 0.022f && (sy < by0 || sy > by1)) { p.M = pole; p.L = 0.6f; p.Y = 0.3f; p.P = 0; }
            if (MathF.Abs(sy - (by0 - 0.03f)) < 0.026f && MathF.Abs(sx) < bx + 0.10f) { p.M = pole; p.L = 0.8f; p.Y = 0.7f; p.P = 0; return; }
            float cx = sx - Wave(sy);
            if (MathF.Abs(cx) > bx || sy < by0 || sy > Foot(cx)) return;
            float edge = MathF.Min(MathF.Min(bx - MathF.Abs(cx), Foot(cx) - sy), sy - by0);
            float fold = 0.05f * MathF.Sin(cx * 13 + sy * 1.5f);
            if (edge < 0.05f) { p.M = trim; p.L = 0.78f + fold; p.Y = 0.95f; p.P = 0; return; }
            p.M = cloth; p.L = 0.13f + fold; p.Y = 0.25f; p.P = 0.35f;
        });
        // The finial.
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            if (MathF.Abs(sx) + MathF.Abs(sy + 0.86f) * 0.7f > 0.075f) return;
            p.M = pole; p.L = 0.95f; p.Y = 0.9f; p.P = 0;
        });
        v.BeginMotif();
        PutSym(v, main, 0, 0.12f, 0.46f);
        v.Halo(1.0f, 0.5f);
        Titulus(v, title, (int)SY(v, -0.56f), 31, 2, 2, 0.95f, Hue.Gold, 0.95f);
        return "banner";
    }

    // ── Blame: behind bars ──
    public static string Gaol(V v, Converter.Grit grit, SymDef main, string title)
    {
        grit.Dropout = 0; grit.Corrupt = 0;
        Stage(v);
        byte wall = v.Mat("ga-wall", Ramps.Rock, Edge.None, 1, bg: 0.6f);
        byte dark = v.Mat("ga-dark", MRamps.Dots, Edge.None, 2, bg: 0.7f);
        const float hx = 0.86f, hy0 = -0.78f, hy1 = 0.80f;
        // The cell: a shaft of light down from a slit, falling on what is kept there.
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            bool arch = MathF.Abs(sx) < hx && sy < hy1 && sy > hy0 + 0.22f * (sx * sx) / (hx * hx);
            if (!arch)
            {
                int row = (int)(y / 5f);
                bool joint = y - row * 5f < 0.5f || (x + (row % 2) * 7) % 14 < 0.5f;
                p.M = wall; p.L = joint ? 0.05f : 0.24f + 0.12f * v.N.Fbm(x * 0.15f, y * 0.15f, 3); p.Y = 0; p.P = 0.25f; return;
            }
            float shaft = Sat(1 - MathF.Abs(sx - 0.05f * (sy + 0.8f)) / (0.16f + 0.24f * (sy + 0.8f)));
            p.M = dark; p.L = 0.05f + 0.26f * shaft; p.Y = 0; p.P = 0.75f;
        });
        v.BeginMotif();
        PutSym(v, main, 0, 0.16f, 0.60f);
        v.Halo(0.8f, 0.5f);
        // The bars before it, square iron, the two crosspieces riveted; one bar in the middle would cut
        // the thing in half, so they stand either side of it.
        byte iron = v.Mat("ga-iron", MRamps.Solid, Edge.Contour, 8, bg: 1f);
        float[] bars = { -0.75f, -0.45f, -0.15f, 0.15f, 0.45f, 0.75f };
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            if (MathF.Abs(sx) > hx + 0.03f || sy < hy0 - 0.02f || sy > hy1 + 0.02f) return;
            foreach (var cross in new[] { -0.40f, 0.70f })
                if (MathF.Abs(sy - cross) < 0.034f) { p.M = iron; p.L = sy < cross ? 0.62f : 0.30f; p.Y = 0; p.P = 0.12f; return; }
            foreach (var b in bars)
                if (MathF.Abs(sx - b) < 0.026f) { p.M = iron; p.L = sx < b ? 0.58f : 0.26f; p.Y = 0; p.P = 0.12f; return; }
        });
        foreach (var b in bars) foreach (var cross in new[] { -0.40f, 0.70f }) v.C.Stamp((int)SX(v, b), (int)SY(v, cross), '●', 0.85f, 0, 0.2f);
        // The plate that says what for, hung on two links.
        byte plate = v.Mat("ga-plate", new[] { " " }, Edge.None, 9, bg: 1f);
        const float px0 = 0.66f, py0 = -0.74f, py1 = -0.50f;
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            if (MathF.Abs(sx) > px0 || sy < py0 || sy > py1) return;
            bool rim = px0 - MathF.Abs(sx) < 0.03f || sy - py0 < 0.03f || py1 - sy < 0.03f;
            p.M = plate; p.L = rim ? 0.62f : 0.10f; p.Y = 0; p.P = rim ? 0.7f : 0.4f;
        });
        foreach (var lx in new[] { -0.45f, 0.45f }) v.C.Stamp((int)SX(v, lx), (int)SY(v, -0.45f), '§', 0.7f, 0, 0.2f);
        Titulus(v, title, (int)SY(v, -0.66f), 36, 2, 2, 0.95f, Hue.Purple, 0.55f);
        return "gaol";
    }

    // ── Grief: a night of candles ──
    public static string Vigil(V v, Converter.Grit grit, SymDef main, string title)
    {
        grit.Dropout = 0; grit.Corrupt = 0;
        var r = v.C.Sub("vigil");
        Stage(v);
        byte night = v.Mat("vg-night", MRamps.Dots, Edge.None, 1, bg: 0.8f);
        byte step = v.Mat("vg-step", new[] { " " }, Edge.Contour, 3, bg: 1f);
        byte wax = v.Mat("vg-wax", MRamps.Solid, Edge.None, 5, bg: 0.9f);
        // The dark, and the light of the candles going up into it.
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            float glow = Sat(1 - V.Len(sx * 0.62f, sy - 0.36f) / 0.95f);
            p.M = night; p.L = 0.02f + 0.30f * glow * glow; p.Y = 0.25f * glow; p.P = 0.7f * (1 - glow);
        });
        // What is mourned, standing over them in the half dark.
        v.BeginMotif();
        PutSym(v, main, 0, -0.34f, 0.58f);
        v.Halo(1.1f, 0.6f);
        // Three steps, the lowest the widest, the name cut in the last.
        (float y0, float half)[] steps = { (0.36f, 0.78f), (0.54f, 1.02f), (0.74f, 1.40f) };
        foreach (var (y0, half) in steps)
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float sx = UX(v, x), sy = UY(v, y);
                if (MathF.Abs(sx) > half || sy < y0) return;
                p.M = step; p.L = sy < y0 + 0.035f ? 0.50f : 0.13f; p.Y = 0.1f; p.P = 0.2f;
            });
        // The candles, uneven, some burnt low and a few out.
        for (int s = 0; s < 2; s++)
        {
            var (y0, half) = steps[s];
            int n = s == 0 ? 9 : 13;
            for (int i = 0; i < n; i++)
            {
                float cx = -half + 0.06f + (2 * half - 0.12f) * (i + 0.5f) / n + r.R(-0.015f, 0.015f);
                float tall = r.R(0.05f, 0.15f);
                bool lit = r.F() > 0.14f;
                int col = (int)SX(v, cx), foot = (int)SY(v, y0) - 1, top = (int)SY(v, y0 - tall);
                for (int cy = top; cy <= foot; cy++) v.C.Stamp(col, cy, '█', 0.72f - 0.05f * (cy - top), 0.18f, 0);
                if (!lit) { v.C.Stamp(col, top - 1, '\'', 0.35f); v.C.Stamp(col, top - 2, '~', 0.22f, 0, 0.3f); continue; }
                v.C.Stamp(col, top - 1, '▲', 1f, 0.95f, 0);
                v.C.Stamp(col, top - 2, '\'', 0.8f, 0.9f, 0);
                v.C.Glow(col + 0.5f, top - 1, 3.2f, 0.30f, 0.8f, 0, 1);
            }
        }
        Titulus(v, title, (int)SY(v, 0.84f), 62, 2, 2, 0.92f, Hue.Purple, 0.45f);
        return "vigil";
    }

    // ── Scorn: a puppet booth ──
    public static string Booth(V v, Converter.Grit grit, SymDef main, string title)
    {
        grit.Dropout = 0; grit.Corrupt = 0;
        var r = v.C.Sub("booth");
        Stage(v);
        byte back = v.Mat("bo-back", MRamps.Dots, Edge.None, 1, bg: 0.7f);
        byte wood = v.Mat("bo-wood", MRamps.Solid, Edge.Contour, 3, bg: 0.9f);
        byte cloth = v.Mat("bo-cloth", new[] { " " }, Edge.Contour, 5, bg: 1f);
        byte board = v.Mat("bo-board", new[] { " " }, Edge.Contour, 7, bg: 1f);
        byte head = v.Mat("bo-head", MRamps.Solid, Edge.Contour, 9, bg: 1f);
        const float half = 0.92f, awn = -0.44f, floor = 0.52f;
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y), ax = MathF.Abs(sx);
            p.M = back; p.Y = 0; p.P = 0.35f;
            if (ax > half) { p.L = 0.05f; return; }
            // The stage, footlights throwing up from the floor.
            p.L = 0.10f + 0.30f * Sat((sy + 0.4f) / 0.9f) * Sat(1.2f - ax);
            p.Y = 0.4f; p.P = 0;
            if (sy > floor) { p.M = wood; p.L = sy < floor + 0.05f ? 0.75f : 0.22f + 0.06f * (((int)(x / 5)) & 1); p.Y = 0.4f; }
        });
        // The strings, from a wooden cross held by nobody, then the puppet hung a little askew.
        foreach (var (tx, bx2) in new[] { (-0.24f, -0.30f), (0.0f, 0.02f), (0.24f, 0.33f) })
            for (float t = 0; t <= 1; t += 0.03f)
                v.C.Stamp((int)SX(v, tx + (bx2 - tx) * t), (int)SY(v, awn - 0.02f + 0.36f * t), '|', 0.8f);
        v.BeginMotif();
        PutSym(v, main, 0.02f, 0.13f, 0.40f, 0.20f);
        v.Halo(0.8f, 0.4f);
        // Curtains drawn back to either side, tied at the waist.
        foreach (float side in new[] { -1f, 1f })
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float sx = UX(v, x) * side, sy = UY(v, y);
                if (sy < awn || sy > floor) return;
                float t = (sy - awn) / (floor - awn);
                float inner = t < 0.62f ? 0.50f + 0.26f * MathF.Pow(t / 0.62f, 1.6f) : 0.76f - 0.10f * (t - 0.62f) / 0.38f;
                if (sx < inner || sx > half) return;
                p.M = cloth; p.L = 0.26f + 0.18f * MathF.Cos((sx - inner) / (half - inner) * 14); p.Y = 0; p.P = 0.95f;
                if (MathF.Abs(t - 0.62f) < 0.03f) { p.L = 0.8f; p.Y = 0.95f; p.P = 0; }
            });
        // The striped awning, scalloped, and the board over it.
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float sx = UX(v, x), sy = UY(v, y);
            float cell = (sx + 1.02f) / 0.17f;
            int k = (int)MathF.Floor(cell);
            float f = cell - k - 0.5f;
            if (MathF.Abs(sx) < 1.02f && sy > -0.62f && sy < awn - 0.02f + 0.08f * MathF.Sqrt(MathF.Max(0, 1 - 4 * f * f)))
            { p.M = cloth; p.L = (k & 1) == 0 ? 0.74f : 0.30f; p.Y = (k & 1) == 0 ? 0.35f : 0; p.P = (k & 1) == 0 ? 0 : 0.95f; return; }
            if (MathF.Abs(sx) < 0.80f && sy > -0.94f + 0.10f * sx * sx && sy <= -0.62f)
            {
                bool rim = 0.80f - MathF.Abs(sx) < 0.035f || sy < -0.90f + 0.10f * sx * sx || sy > -0.66f;
                p.M = board; p.L = rim ? 0.72f : 0.10f; p.Y = rim ? 0.8f : 0.1f; p.P = 0;
            }
        });
        // The crowd: heads from behind, hats on some, hands up.
        for (int i = 0; i < 9; i++)
        {
            float cx = -1.12f + 0.28f * i + r.R(-0.04f, 0.04f), cy = 0.86f + r.R(-0.05f, 0.05f), rad = r.R(0.085f, 0.11f);
            int kind = r.I(0, 3);
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float sx = UX(v, x) - cx, sy = UY(v, y) - cy;
                bool on = V.Len(sx, sy) < rad || (sy > rad * 0.6f && MathF.Abs(sx) < rad * 1.7f);
                if (kind == 0) on |= sy < -rad * 0.4f && sy > -rad * 1.9f && MathF.Abs(sx) < rad * (sy + rad * 1.9f) / (rad * 1.5f);   // a pointed cap
                if (kind == 1) on |= MathF.Abs(sy + rad * 0.5f) < rad * 0.22f && MathF.Abs(sx) < rad * 1.6f;                            // a brim
                if (!on) return;
                p.M = head; p.L = 0.10f + 0.20f * Sat(-sy / rad); p.Y = 0; p.P = 0.2f;
            });
        }
        Titulus(v, title, (int)SY(v, -0.82f), 43, 2, 2, 0.95f, Hue.Gold, 0.8f);
        return "puppet booth";
    }
}
