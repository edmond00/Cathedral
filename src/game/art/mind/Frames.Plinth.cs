#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

public static partial class Frames
{
    // ── Plinth: the mind raised on a column ──
    //
    // A column seen from the front holds the motif up as a statue is held: a shaft shaded as a
    // cylinder lit from one side, tapering as it rises, on a base and a flight of steps, under a
    // capital of one of the orders — or broken off, the motif hovering over the break. Behind the
    // motif the field is a glory, rays fading out from it; or the whole wall, dimmed, the column's
    // shadow thrown on it. The id picks, in this order: the order, the shaft (plain, fluted,
    // twisted), the steps, the ground, the side the light comes from, the shaft's girth and taper.

    static string Plinth(V v, MindRecipe m, int look)
    {
        int w = v.W, h = v.H;
        var k = v.C.Sub("plinth-look");
        int pick = k.I(0, 4);
        int order = look >= 0 ? look % 4 : (int)(m.Column ?? (ColumnOrder)pick);   // 0 Doric, 1 Ionic, 2 Corinthian, 3 broken
        int shaft = k.I(0, 3);                            // 0 plain, 1 fluted, 2 twisted
        int steps = k.I(1, 4);
        bool nimbus = k.F() < 0.55f;
        float side = k.F() < 0.5f ? -1 : 1;               // where the light comes from
        float r0 = w * k.R(0.058f, 0.075f);
        float taper = k.R(0.08f, 0.18f);
        int flutes = k.I(9, 15);
        float twist = (k.F() < 0.5f ? -1 : 1) * k.R(0.12f, 0.22f);
        float cx = w / 2f + k.R(-0.03f, 0.03f) * w;
        float slant = (k.F() < 0.5f ? -1 : 1) * k.R(0.25f, 0.6f);
        int glory = 2 * k.I(6, 12);

        // Rows, top down: the motif, the capital, the shaft, the base, the steps.
        float my = h * 0.2f, mS = h * 0.16f;
        float capTop = h * 0.43f;
        float capH = order switch { 0 => 3.4f, 1 => 3.2f, 2 => 5.2f, _ => 0 };
        float shaftTop = capTop + capH, stepH = 1.7f;
        float stepsTop = h - steps * stepH - 0.2f;
        float baseH = 2.8f, shaftBot = stepsTop - baseH;
        float abacus = r0 * (order == 2 ? 1.7f : 1.55f);
        float RAt(float y)
        {
            float t = Math.Clamp((shaftBot - y) / (shaftBot - shaftTop), 0, 1);   // 0 at the foot, 1 at the top
            return r0 * (1 - taper * t + 0.05f * MathF.Sin(t * MathF.PI));        // a little entasis
        }
        float rTop = RAt(shaftTop);
        // A broken shaft ends on a jagged line.
        float BreakY(float x) => shaftTop + 2.5f + slant * (x - cx) + 4.5f * v.N.Fbm(x * 0.4f + 4, 2.5f, 3) + 1.2f * MathF.Abs(MathF.Sin(x * 1.9f));

        Void(v, 0.03f);
        var (my2, mp2) = v.T(v.Main, 0.7f);
        var (ay, ap) = v.T(v.Accent == Hue.Grey ? v.Main : v.Accent, 0.75f);

        // The ground: a nimbus behind the motif, or the whole wall dimmed.
        v.Cx = cx; v.Cy = my; v.S = h * 0.32f;
        float nim = h * 0.34f;
        if (nimbus) v.Inside = (x, y) => V.Len(x - cx, y - my) < nim;
        v.Warp = 0.18f;
        m.Field(v);
        v.Warp = 0;
        v.Inside = (x, y) => true;
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float d = V.Len(x - cx, y - my);
            if (nimbus)
            {
                // A glory: the field fading out from the motif, cut into rays; no rim, or it is a ball.
                if (d >= nim) return;
                float an = MathF.Atan2(y - my, x - cx);
                float ray = 0.55f + 0.45f * MathF.Pow(0.5f + 0.5f * MathF.Cos(an * glory), 2);
                p.L *= Smooth01((nim - d) / (nim * 0.75f)) * (0.35f + 0.9f * ray) * 1.1f;
            }
            else
            {
                // The wall, dim, lit from above; the column's shadow thrown away from the light.
                p.L *= 0.32f + 0.45f * Smooth01(1 - y / h) ;
                float sx = cx - side * (y - capTop) * 0.35f;
                if (y > capTop && MathF.Abs(x - sx) < RAt(y) * 1.15f + 1) p.L *= 0.25f;
            }
        });

        // The stone: a cylinder lit from one side; flutes or a twist cut into it.
        byte stone = v.Mat("stone", shaft == 0 ? MRamps.Solid : MRamps.Rays, Edge.Contour, 8, bg: 0.85f);
        byte groove = v.Mat("groove", new[] { " ", ".", "|" }, Edge.Linear, 9, bg: 0.5f);
        byte slab = v.Mat("slab", MRamps.Solid, Edge.Contour, 8, bg: 0.85f);
        var (sy, sp) = v.T(v.Main, 0.14f);
        float la = side * 0.65f;
        float Lit(float nx) => 0.12f + 0.88f * MathF.Max(0, MathF.Cos(MathF.Asin(Math.Clamp(nx, -1, 1)) - la));
        v.C.Paint((float x, float y, ref Px p) =>
        {
            if (y < shaftTop || y > shaftBot) return;
            if (order == 3 && y < BreakY(x)) return;
            float r = RAt(y), nx = (x - cx) / r;
            if (MathF.Abs(nx) > 1) return;
            float th = MathF.Asin(nx);
            float l = Lit(nx);
            p.M = stone; p.Y = sy; p.P = sp;
            if (shaft == 0) { p.L = l; return; }
            float ph2 = (th / MathF.PI + 0.5f) * flutes * 0.5f + (shaft == 2 ? twist * y : 0);
            float f = ph2 - MathF.Floor(ph2);
            p.L = l * (0.7f + 0.3f * MathF.Sin(f * MathF.PI));
            if ((f < 0.13f || f > 0.94f) && MathF.Abs(nx) < 0.93f) { p.M = groove; p.L = l * 0.35f; }
        });

        // A slab, a band or a flaring course: a half-width at each row, lit as the shaft is.
        void Course(float y0, float y1, Func<float, float> half, float lift = 0)
        {
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float t = (y - y0) / (y1 - y0), a = half(t);
                float nx = (x - cx) / a;
                if (MathF.Abs(nx) > 1) return;
                p.M = slab; p.Y = sy; p.P = sp;
                p.L = Math.Clamp(Lit(nx * 0.8f) * (0.85f + lift) * (t > 0.78f ? 0.45f : 1) + (t < 0.2f ? 0.14f : 0), 0, 1);
            }, cx - abacus * 2.5f, y0, cx + abacus * 2.5f, y1);
        }

        // The capital.
        switch (order)
        {
            case 0:     // Doric: a cushion flaring to a square slab
                Course(capTop, capTop + 1.5f, t => abacus);
                Course(capTop + 1.5f, shaftTop, t => rTop + (abacus * 0.92f - rTop) * MathF.Pow(1 - t, 0.6f));
                break;
            case 1:     // Ionic: a thin slab, a band, and a volute curling down at each end
            {
                Course(capTop, capTop + 1.1f, t => abacus * 1.08f);
                Course(capTop + 1.1f, shaftTop, t => abacus * (0.95f - 0.25f * t));
                byte volute = v.Mat("volute", MRamps.Solid, Edge.Linear, 10, bg: 0.8f);
                foreach (float sgn in new[] { -1f, 1f })
                {
                    float vx = cx + sgn * (abacus * 1.0f), vy = capTop + 2.9f;
                    float px = vx + sgn * 3.2f, py = vy;
                    for (int i = 1; i <= 40; i++)
                    {
                        float t = i / 40f, a = t * 1.7f * 2 * MathF.PI, rr = 3.2f * (1 - t * 0.75f);
                        float qx = vx + sgn * rr * MathF.Cos(a), qy = vy + rr * MathF.Sin(a);
                        v.C.Line(volute, px, py, qx, qy, 0.7f, 0.55f + 0.45f * Lit(sgn * 0.7f), sy, sp);
                        px = qx; py = qy;
                    }
                }
                break;
            }
            case 2:     // Corinthian: a bell of leaves under a slab with curling corners
            {
                Course(capTop, capTop + 1.1f, t => abacus * (1.05f - 0.1f * MathF.Sin(t * MathF.PI)));
                Course(capTop + 1.1f, shaftTop, t => abacus * 0.95f - (abacus * 0.95f - rTop) * MathF.Pow(t, 0.8f));
                var (ly, lp) = v.T(v.Main, 0.55f);
                for (int row = 0; row < 2; row++)
                {
                    float yy = capTop + 2.1f + row * 1.6f;
                    float half = abacus * 0.95f - (abacus * 0.95f - rTop) * MathF.Pow((yy - capTop - 1.1f) / (shaftTop - capTop - 1.1f), 0.8f);
                    for (float xx = cx - half + 1 + row * 0.9f; xx < cx + half - 0.5f; xx += 2.2f)
                        v.C.Stamp((int)xx, (int)yy, row == 0 ? 'ψ' : 'Ψ', Lit((xx - cx) / half * 0.8f) * 0.9f + 0.1f, ly, lp);
                }
                break;
            }
        }

        // The base: a torus and a plinth; the steps under it, each wider than the last.
        Course(shaftBot, shaftBot + 1.3f, t => r0 * 1.12f + 0.9f * MathF.Sin(t * MathF.PI));
        Course(shaftBot + 1.3f, stepsTop, t => r0 * 1.45f + 1.2f);
        for (int i = 0; i < steps; i++)
        {
            float y0 = stepsTop + i * stepH, half = r0 * 1.45f + 3.5f + i * 3.4f;
            Course(y0, y0 + stepH, t => half, -0.1f * i);
        }

        // A broken column's pieces at its foot.
        if (order == 3)
        {
            var pr = v.C.Sub("plinth-rubble");
            int n = pr.I(2, 5);
            for (int i = 0; i < n; i++)
            {
                float px = cx + pr.R(-1, 1) * (r0 * 1.45f + 3 + steps * 3), py = stepsTop - pr.R(0.3f, 1.2f);
                float rx = pr.R(0.8f, 2.2f), ry = rx * pr.R(0.45f, 0.8f);
                v.C.Ellipse(slab, px, py, rx, ry, (x, y) => Lit((x - px) / rx * 0.8f) * 0.8f, sy, sp);
            }
        }

        // The motif, raised over it in a little light.
        v.Cx = cx; v.Cy = my; v.S = mS;
        var (gy, gp) = v.T(v.Main, 0.8f);
        v.C.Glow(cx, capTop - 0.5f, abacus * 1.4f, 0.18f, gy, gp, 2.2f);
        v.Inside = (x, y) => V.Len(x - v.Cx, y - v.Cy) < v.S * 1.3f;
        v.BeginMotif();
        m.Motif(v);
        v.Inside = (x, y) => true;
        v.Halo(1.4f, 0.85f);

        string o = order switch { 0 => "a Doric column", 1 => "an Ionic column", 2 => "a Corinthian column", _ => "a broken column" };
        string s = shaft switch { 0 => "plain", 1 => "fluted", _ => "twisted" };
        return $"{o}, {s}, on {(steps == 1 ? "one step" : steps == 2 ? "two steps" : "three steps")}, {(nimbus ? "a glory behind" : "its shadow on the wall")}";
    }
}
