#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

public static partial class Frames
{
    /// <summary>The hue a fire or a light burns in: the main, else the accent, else gold.</summary>
    static Hue Burning(V v) => v.Main != Hue.Grey ? v.Main : v.Accent != Hue.Grey ? v.Accent : Hue.Gold;

    static float Smooth01(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    // ── Pyre: the mind in an aureole of flames ──
    //
    // The field burns: it is drawn only inside the flames, which lick out of a ring round the motif
    // (or out of an almond, curling upward as fire does; or only over the top, a burning crown; or
    // up from below the picture, a blaze with the motif held in it). A flame is a tongue of
    // a cosine raised to a power, swayed by noise more the further out it reaches, each tongue its
    // own height. The heat brightens the field toward the base; the tips may burn in the other hue.
    // The id picks, in this order: the form, how many tongues, how tall, how sharp, how they sway,
    // the wind, cold tips, the sparks.

    static string Pyre(V v, MindRecipe m, int look)
    {
        int w = v.W, h = v.H;
        var k = v.C.Sub("pyre-look");
        int pick = k.I(0, 4);
        int form = look >= 0 ? look % 4 : pick;          // 0 ring, 1 almond, 2 crown, 3 rising
        int tongues = form == 3 ? k.I(4, 7) : k.I(9, 17);
        float tall = k.R(0.6f, 1.0f);
        float sharp = k.R(1.4f, 3.0f);
        float sway = k.R(0.3f, 0.8f);
        float phase = k.R(0, 6.283f);
        float wind = (k.F() < 0.5f ? -1 : 1) * k.R(0, 0.3f);
        bool coldTips = k.F() < 0.45f;
        int sparks = k.I(12, 40);
        float cx = w / 2f, cy = form == 3 ? h * 0.42f : h * 0.5f;
        float r0 = h * 0.22f, hf = h * 0.3f * tall;
        Hue fire = Burning(v), tip = fire == Hue.Gold ? Hue.Purple : Hue.Gold;

        // The heat at a point: 1 at the root of a flame, 0 at its tip, below 0 outside.
        float Heat(float x, float y)
        {
            if (form == 3)
            {
                float yb = h * 1.02f, rise = yb - y;
                if (rise < 0) return -1;
                float xs = x + sway * (v.N.Fbm(x * 0.07f, y * 0.07f + 9, 3) - 0.5f) * rise * 0.7f + wind * rise;
                float lambda = w * 0.8f / tongues;
                float t = xs / lambda + phase;
                float tg = MathF.Pow(0.5f + 0.5f * MathF.Cos(t * 2 * MathF.PI), sharp);
                float var = v.N.H((int)MathF.Floor(t + 0.5f), 41);
                float env = MathF.Max(0, 1 - MathF.Pow((x - cx) / (w * 0.4f), 2));
                float hh = h * env * (0.42f + 0.55f * tall * tg * (0.6f + 0.6f * var));
                float t3 = 1 - rise / MathF.Max(0.5f, hh);
                return t3 - (1 - t3) * 0.9f * (v.N.Fbm(x * 0.2f + 17, y * 0.13f + 3, 3) - 0.42f);
            }
            float dx = x - cx, dy = y - cy;
            float sx = form == 1 ? 0.78f : 1, sy = form == 1 ? 1.22f : 1;
            float r = V.Len(dx / sx, dy / sy), th = MathF.Atan2(dy, dx);
            float outN = MathF.Max(0, r - r0) / hf;
            // Flames out of an almond curl upward: a tongue that left the rim at th0 is found further up.
            float th0 = th;
            if (form == 1) th0 = th + 0.9f * outN * MathF.Cos(th);
            th0 += sway * (v.N.Fbm(r * 0.1f - 3, th * 2.1f + 5, 3) - 0.5f) * 1.4f * outN + wind * outN;
            float tt = th0 / (2 * MathF.PI) * tongues + phase;
            float tongue = MathF.Pow(0.5f + 0.5f * MathF.Cos(tt * 2 * MathF.PI), sharp);
            float var2 = v.N.H((int)MathF.Floor(tt + 0.5f), 43);
            float hgt = hf * (0.25f + 0.75f * tongue) * (0.65f + 0.55f * var2);
            float up = -MathF.Sin(th);                                   // 1 straight up, -1 straight down
            if (form == 1) hgt *= 0.45f + 0.55f * Smooth01(up * 0.7f + 0.6f);
            if (form == 2) hgt *= MathF.Pow(MathF.Max(0, up), 0.8f);
            if (r < r0) return 1 - (r0 - r) / 2.2f;
            float t1 = 1 - (r - r0) / MathF.Max(0.4f, hgt + 0.9f);
            // The tips break into wisps.
            return t1 - (1 - t1) * 0.9f * (v.N.Fbm(x * 0.22f + 17, y * 0.16f + 3, 3) - 0.42f);
        }

        Void(v, 0.02f);
        // The flames: the field, swirling, only where it burns.
        v.Cx = cx; v.Cy = cy; v.S = h * 0.4f;
        v.Inside = (x, y) => Heat(x, y) > 0;
        v.Warp = 0.32f;
        m.Field(v);
        v.Warp = 0;
        v.Inside = (x, y) => true;
        var (fy, fp) = v.T(fire, 0.95f);
        var (ty, tp) = v.T(tip, 0.85f);
        byte core = v.Mat("pyre-core", MRamps.Glow, Edge.None, 3, bg: 0.7f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float t = Heat(x, y);
            if (t <= 0) return;
            float hot = MathF.Pow(t, 1.4f);
            p.L = Math.Clamp(0.05f + p.L * (0.4f + 0.4f * t) + 0.85f * hot, 0, 1);
            if (coldTips && t < 0.32f) { p.Y = ty; p.P = tp; }
            else { p.Y = MathF.Max(p.Y, fy * (0.55f + 0.45f * t)); p.P = MathF.Max(p.P, fp * (0.55f + 0.45f * t)); }
            if (t > 0.9f) { p.M = core; p.L = MathF.Min(1, p.L + 0.15f); }
        });
        // Inside the ring: dark, warmed by the fire round it, so the motif stands clear.
        if (form != 3)
        {
            float sx = form == 1 ? 0.78f : 1, sy = form == 1 ? 1.22f : 1;
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float r = V.Len((x - cx) / sx, (y - cy) / sy);
                if (r >= r0 - 2.2f) return;
                p.L = 0.02f + 0.1f * Smooth01(r / r0); p.Y = fy * 0.4f; p.P = fp * 0.4f;
            });
            v.C.Glow(cx, cy, r0 * 0.9f, 0.12f, fy, fp);
        }

        // The motif, in the heart of it.
        v.S = form == 3 ? h * 0.2f : h * 0.2f;
        v.Inside = (x, y) => V.Len(x - v.Cx, y - v.Cy) < v.S * 1.35f;
        v.Melt = 0.015f;
        v.BeginMotif();
        m.Motif(v);
        v.Melt = 0;
        v.Inside = (x, y) => true;
        v.Halo(1.5f, 0.85f);

        // Sparks flung off the tips.
        var sr = v.C.Sub("pyre-sparks");
        for (int i = 0, tries = 0; i < sparks && tries < 600; tries++)
        {
            float x = sr.R(0, w), y = sr.R(0, h);
            float t = Heat(x, y);
            if (t > -0.05f || t < -1.6f) continue;
            if (form == 3 && y > h * 0.9f) continue;
            var (sy2, sp2) = sr.F() < 0.3f ? (ty, tp) : (fy, fp);
            v.C.Stamp((int)x, (int)y, sr.Pick('.', '·', '·', '∙', '\'', '*'), sr.R(0.45f, 0.95f), sy2, sp2);
            i++;
        }

        string shape = form switch { 0 => "a ring of", 1 => "an almond of", 2 => "a crown of", _ => "a blaze of" };
        return $"{shape} {tongues} flames{(coldTips ? ", cold at their tips" : "")}{(MathF.Abs(wind) > 0.15f ? ", leaning in a wind" : "")}, {sparks} sparks";
    }

    // ── Shadow: one light, and the mind's shadow cast large behind it ──
    //
    // The field is a wall; a light the picture is lit by stands below, beside, or in it, and the
    // motif stands small between the two, its shadow thrown on the wall two or three times its size
    // (a point light's projection is the motif scaled about the light) and stretched a little along
    // the light, as a wall at an angle stretches it. The shadow is found by drawing the motif through
    // that projection, keeping where it fell, and putting the wall back. Two lights in the two hues
    // cast two shadows, each lit by the other light. The id picks, in this order: the light, its
    // side, how much larger the shadow, its stretch, how soft, the rays, how far apart two lights.

    static string Shadow(V v, MindRecipe m, int look)
    {
        int w = v.W, h = v.H;
        var k = v.C.Sub("shadow-look");
        int pick = k.I(0, 4);
        int kind = look >= 0 ? look % 4 : pick;          // 0 footlight, 1 from the side, 2 two lights, 3 a lamp
        bool left = k.F() < 0.5f;
        float s = k.R(2.0f, 2.6f);
        float stretch = k.R(1.0f, 1.3f);
        float soft = k.R(0.3f, 1.4f);
        float rays = k.R(0.1f, 0.4f);
        float apart = k.R(0.13f, 0.19f) * w;
        float jx = k.R(-0.05f, 0.05f) * w;
        float side = left ? 1 : -1;
        Hue h1 = Burning(v), h2 = h1 == Hue.Gold ? Hue.Purple : Hue.Gold;

        float mS = h * 0.2f;
        var lights = new List<(float x, float y, Hue hue, float reach)>();
        float mx, my;
        switch (kind)
        {
            case 1:
                mx = w / 2f - side * w * 0.22f; my = h * 0.7f;
                lights.Add((w / 2f - side * w * 0.54f, h * 0.86f, h1, h * 1.2f));
                break;
            case 2:
                mx = w / 2f + jx * 0.3f; my = h * 0.72f;
                lights.Add((w / 2f - apart, h * 1.03f, h1, h * 1.0f));
                lights.Add((w / 2f + apart, h * 1.03f, h2, h * 1.0f));
                break;
            case 3:
                mx = w / 2f - side * w * 0.08f; my = h * 0.64f; mS = h * 0.19f;
                lights.Add((w / 2f - side * w * 0.22f, h * 0.82f, h1, h * 0.95f));
                break;
            default:
                mx = w / 2f + jx; my = h * 0.72f;
                lights.Add((w / 2f + jx * 0.4f, h * 1.03f, h1, h * 1.1f));
                break;
        }

        // The wall: the field over the whole picture.
        Void(v, 0.01f);
        v.Cx = w / 2f; v.Cy = h / 2f; v.S = h * 0.4f;
        v.Warp = 0.12f;
        m.Field(v);
        v.Warp = 0;

        // Each light's shadow: where the motif falls when projected from the light, softened.
        int pw = v.C.PW, ph = v.C.PH;
        var shadows = new List<float[]>();
        foreach (var lt in lights)
        {
            var px0 = (Px[])v.C.Px.Clone();
            var st0 = (StampCell[])v.C.Stamps.Clone();
            float dx = mx - lt.x, dy = my - lt.y, dl = MathF.Max(0.01f, V.Len(dx, dy));
            float ux = dx / dl, uy = dy / dl;
            float scx = lt.x + dx * s, scy = lt.y + dy * s;     // where the motif's centre falls
            v.Cx = mx; v.Cy = my; v.S = mS;
            v.Pre = (x, y) =>
            {
                float rx = x - scx, ry = y - scy;
                float a = (rx * ux + ry * uy) / (s * stretch), b = (-rx * uy + ry * ux) / s;
                return (mx + a * ux - b * uy, my + a * uy + b * ux);
            };
            v.PreInv = (x, y) =>
            {
                float rx = x - mx, ry = y - my;
                float a = (rx * ux + ry * uy) * s * stretch, b = (-rx * uy + ry * ux) * s;
                return (scx + a * ux - b * uy, scy + a * uy + b * ux);
            };
            float reach = mS * 1.35f * s * stretch;
            v.Inside = (x, y) => V.Len(x - scx, y - scy) < reach;
            v.PreReach = V.Len(scx - mx, scy - my) + reach;
            v.BeginMotif();
            m.Motif(v);
            v.Inside = (x, y) => true;
            v.Pre = null;
            v.PreInv = null;
            v.PreReach = 4;
            var mask = new float[pw * ph];
            for (int i = 0; i < mask.Length; i++) mask[i] = v.C.Px[i].M >= v.MotifFrom ? 1 : 0;
            Array.Copy(px0, v.C.Px, px0.Length);
            Array.Copy(st0, v.C.Stamps, st0.Length);
            v.MotifFrom = int.MaxValue;
            BoxBlur(mask, pw, ph, Math.Max(1, (int)(soft * Canvas.S)));
            shadows.Add(mask);
        }

        // The light on the wall: each light's falloff and rays, less its shadow; the hue of the light
        // that reaches a point most.
        var tints = lights.Select(l => v.T(l.hue, 0.85f)).ToArray();
        for (int py = 0; py < ph; py++)
            for (int px = 0; px < pw; px++)
            {
                int i = py * pw + px;
                float x = (px + 0.5f) / Canvas.S, y = (py + 0.5f) / Canvas.S;
                float total = 0, best = 0; int bi = 0;
                for (int j = 0; j < lights.Count; j++)
                {
                    var lt = lights[j];
                    float d = V.Len(x - lt.x, y - lt.y);
                    float fall = 1 / (1 + MathF.Pow(d / lt.reach, 2) * 1.4f);
                    float an = MathF.Atan2(y - lt.y, x - lt.x);
                    float ray = 1 + rays * (v.N.Fbm(an * 7 + 3 * j, 0.5f + j, 2) - 0.5f) * 2.6f;
                    float got = fall * ray * (1 - 0.94f * shadows[j][i]);
                    total += got;
                    if (got > best) { best = got; bi = j; }
                }
                ref var p = ref v.C.Px[i];
                p.L = Math.Clamp((0.2f + p.L * 1.2f) * total * (lights.Count > 1 ? 0.95f : 1.3f), 0, 1);
                if (lights.Count > 1 || best > 0.25f)
                {
                    float kk = Math.Clamp(best * 1.4f, 0, 1);
                    p.Y = MathF.Max(p.Y * 0.4f, tints[bi].y * kk); p.P = MathF.Max(p.P * 0.4f, tints[bi].p * kk);
                    if (lights.Count > 1) { p.Y = tints[bi].y * kk; p.P = tints[bi].p * kk; }
                }
            }
        // The lights themselves: a glow where they stand, a burning point when it is in the picture.
        foreach (var lt in lights)
        {
            var (gy, gp) = v.T(lt.hue, 0.95f);
            v.C.Glow(lt.x, MathF.Min(lt.y, h - 0.5f), h * 0.2f, 0.45f, gy, gp);
            if (lt.y < h - 1 && lt.x > 0 && lt.x < w) v.C.Stamp((int)lt.x, (int)lt.y, '☼', 1, gy, gp);
        }

        // The motif, small, between the light and its shadow.
        v.Cx = mx; v.Cy = my; v.S = mS;
        v.Inside = (x, y) => V.Len(x - v.Cx, y - v.Cy) < v.S * 1.35f;
        v.BeginMotif();
        m.Motif(v);
        v.Inside = (x, y) => true;
        v.Halo(1.2f, 0.8f);

        string what = kind switch { 0 => "lit from below", 1 => $"lit from the {(left ? "left" : "right")}", 2 => "two lights, two shadows", _ => "a lamp beside it" };
        return $"{what}, the shadow {s:F1} times its size{(stretch > 1.15f ? ", stretched" : "")}{(soft > 1 ? ", soft" : "")}";
    }

    // ── Eclipse: the mind before a darkened sun ──
    //
    // A black disc over the sun, and the light that escapes round it: the corona, the field drawn
    // only in its streamers (rays of an angular noise, longer along one axis, fading outward), a
    // thin bright rim with a few prominences in the other hue, and the motif standing on the black
    // disc, which sets it off whatever its hue. The id picks, in this order: the eclipse (total, a
    // corona; annular, a ring of fire; a diamond ring, one bead of light on the rim; a crescent, the
    // sun not quite covered), how many streamers, how far they reach, the axis they lie along, the
    // prominences, the stars.

    static string Eclipse(V v, MindRecipe m, int look)
    {
        int w = v.W, h = v.H;
        var k = v.C.Sub("eclipse-look");
        int pick = k.I(0, 4);
        int kind = look >= 0 ? look % 4 : pick;          // 0 total, 1 annular, 2 diamond ring, 3 crescent
        int streamers = k.I(5, 12);
        float reach = k.R(0.6f, 1.1f);
        float tilt = k.R(0, 6.283f), flat = k.R(0.2f, 0.6f);
        float bead = -MathF.PI / 2 + (k.F() < 0.5f ? -1 : 1) * k.R(0.5f, 1.1f), off = k.R(0, 6.283f);
        int proms = kind == 0 || kind == 2 ? k.I(2, 5) : 0;
        var pa = new float[proms];
        var ph = new float[proms];
        for (int i = 0; i < proms; i++) { pa[i] = k.R(0, 6.283f); ph[i] = k.R(2.0f, 3.6f); }
        int stars = k.I(10, 30);
        float cx = w / 2f, cy = h / 2f, R = h * 0.33f;
        // The sun behind the disc: as large, larger (a ring of fire), or a little off it (a crescent).
        float sx = kind == 3 ? cx + MathF.Cos(off) * R * 0.24f : cx, sy = kind == 3 ? cy + MathF.Sin(off) * R * 0.24f : cy;
        float sR = kind == 1 ? R * 1.12f : R;
        Hue fire = Burning(v), other = fire == Hue.Gold ? Hue.Purple : Hue.Gold;
        float corona = kind == 0 || kind == 2 ? 1 : 0.45f;

        // How much of the corona's light is at a point: 1 on the sun itself, falling off outward.
        float Corona(float x, float y)
        {
            if (V.Len(x - cx, y - cy) < R) return 0;      // behind the disc
            float dx = x - sx, dy = y - sy, r = V.Len(dx, dy);
            if (r < sR) return 1;
            float th = MathF.Atan2(dy, dx), o = (r - sR) / (h * 0.42f * reach);
            float wav = th * streamers + 1.8f * (v.N.Fbm(th * 1.1f + 3, o * 0.8f + 1, 3) - 0.5f) * (1 + o);
            float st = MathF.Pow(0.5f + 0.5f * MathF.Cos(wav), 2.2f);
            float axis = 1 - flat + flat * MathF.Abs(MathF.Cos(th - tilt));
            return 0.95f * MathF.Exp(-o / ((0.12f + 0.75f * st) * axis * corona));
        }

        Void(v, 0.02f);
        v.Cx = cx; v.Cy = cy; v.S = h * 0.4f;
        v.Inside = (x, y) => Corona(x, y) > 0.04f;
        v.Warp = 0.25f;
        m.Field(v);
        v.Warp = 0;
        v.Inside = (x, y) => true;
        var (fy, fp) = v.T(fire, 0.95f);
        var (oy, op) = v.T(other, 0.85f);
        byte sun = v.Mat("eclipse-sun", MRamps.Glow, Edge.None, 3, bg: 0.8f);
        byte disc = v.Mat("eclipse-disc", new[] { " ", " ", ".", "·" }, Edge.Contour, 2, bg: 0.3f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float dm = V.Len(x - cx, y - cy);
            if (dm < R)
            {
                p.M = disc; p.L = 0.015f + 0.05f * MathF.Pow(dm / R, 8); p.Y = fy * 0.3f; p.P = fp * 0.3f;
                return;
            }
            float c = Corona(x, y);
            if (c >= 1) { p.M = sun; p.L = 0.95f; p.Y = fy; p.P = fp; return; }
            if (proms > 0 && dm < R + 3)
            {
                float th = MathF.Atan2(y - cy, x - cx);
                for (int i = 0; i < proms; i++)
                {
                    float d = MathF.Abs(MathF.IEEERemainder(th - pa[i], 6.283f)) * R;
                    if (d < 2.2f && dm - R < ph[i] * (1 - d * d / 5.3f)) { p.M = sun; p.L = 0.85f; p.Y = oy; p.P = op; return; }
                }
            }
            if (c <= 0.04f) return;
            p.L = Math.Clamp(0.06f + p.L * (0.45f + 0.9f * c) + 0.75f * c, 0, 1);
            p.Y = MathF.Max(p.Y, fy * (0.4f + 0.6f * c)); p.P = MathF.Max(p.P, fp * (0.4f + 0.6f * c));
            if (dm < R + 0.8f && kind != 3) { p.M = sun; p.L = MathF.Max(p.L, 0.82f); }
        });

        // The diamond ring: one bead of the sun left on the rim, its light flaring out in a cross.
        if (kind == 2)
        {
            float bx = cx + MathF.Cos(bead) * R, by = cy + MathF.Sin(bead) * R;
            // White at its heart, where the corona is in the fire's hue: in that hue the bead was lost in it.
            byte flare = v.Mat("eclipse-bead", new[] { " ", ".", "+", "*", "#", "█" }, Edge.None, 4, bg: 0.9f);
            v.C.Glow(bx, by, h * 0.17f, 0.8f, fy, fp);
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float dx = MathF.Abs(x - bx), dy = MathF.Abs(y - by), d = V.Len(dx, dy);
                float ray = MathF.Max(MathF.Exp(-dy * 2.4f) * MathF.Exp(-dx / (h * 0.2f)), MathF.Exp(-dx * 2.4f) * MathF.Exp(-dy / (h * 0.2f)));
                ray = MathF.Max(ray, MathF.Exp(-d * d / 5f));
                if (ray < 0.2f || V.Len(x - cx, y - cy) < R - 0.6f) return;
                float white = Smooth01((ray - 0.3f) / 0.5f);
                p.M = flare; p.L = MathF.Max(p.L, 0.45f + 0.55f * ray); p.Y = fy * (1 - white); p.P = fp * (1 - white);
            }, bx - h * 0.4f, by - h * 0.4f, bx + h * 0.4f, by + h * 0.4f);
        }

        // Stars, where the corona does not reach.
        var sr = v.C.Sub("eclipse-stars");
        var (dy2, dp2) = v.T(v.Accent, 0.5f);
        for (int i = 0, tries = 0; i < stars && tries < 400; tries++)
        {
            float x = sr.R(0, w), y = sr.R(0, h);
            if (Corona(x, y) > 0.03f || V.Len(x - cx, y - cy) < R + 2) continue;
            v.C.Stamp((int)x, (int)y, sr.Pick('.', '·', '·', '∙', '*', '+'), sr.R(0.35f, 0.8f), dy2, dp2);
            i++;
        }

        // The motif, standing on the dark of the disc with a little of the dark round it.
        v.S = h * 0.225f;
        v.Inside = (x, y) => V.Len(x - cx, y - cy) < R * 1.25f;
        v.Melt = 0.01f;
        v.BeginMotif();
        m.Motif(v);
        v.Melt = 0;
        v.Inside = (x, y) => true;
        v.Halo(1.4f, 0.85f);

        return kind switch
        {
            0 => $"a total eclipse, its corona in {streamers} streamers, {proms} prominences",
            1 => "an annular eclipse, a ring of fire",
            2 => $"a diamond ring, {proms} prominences",
            _ => "a crescent of the sun not quite covered",
        };
    }

    /// <summary>A box blur of radius r, run twice each way: near enough a gaussian for a penumbra.</summary>
    static void BoxBlur(float[] a, int pw, int ph, int r)
    {
        var tmp = new float[a.Length];
        for (int pass = 0; pass < 2; pass++)
        {
            for (int y = 0; y < ph; y++)
            {
                float sum = 0; int row = y * pw;
                for (int x = -r; x <= r; x++) sum += a[row + Math.Clamp(x, 0, pw - 1)];
                for (int x = 0; x < pw; x++)
                {
                    tmp[row + x] = sum / (2 * r + 1);
                    sum += a[row + Math.Min(pw - 1, x + r + 1)] - a[row + Math.Max(0, x - r)];
                }
            }
            for (int x = 0; x < pw; x++)
            {
                float sum = 0;
                for (int y = -r; y <= r; y++) sum += tmp[Math.Clamp(y, 0, ph - 1) * pw + x];
                for (int y = 0; y < ph; y++)
                {
                    a[y * pw + x] = sum / (2 * r + 1);
                    sum += tmp[Math.Min(ph - 1, y + r + 1) * pw + x] - tmp[Math.Max(0, y - r) * pw + x];
                }
            }
        }
    }
}
