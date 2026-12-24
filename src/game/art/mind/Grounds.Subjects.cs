#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

/// <summary>
/// The grounds that are a picture on their own (<see cref="Grounds.IsSubject"/>): for a mind that is
/// best said by what it reads in the air or the dark rather than by a thing — the smoke a reader of
/// smoke follows, the scent a tracker draws in, the wind, the rain on dry earth. A bare sigil
/// (<see cref="Sym.None"/>) is drawn with one and nothing on it, so it is composed round the motif's
/// place, as bright as a motif, where the other grounds are a pattern kept dark behind one.
/// </summary>
public static partial class Grounds
{
    /// <summary>Whether a ground is a subject: a picture of something, drawn only with no symbol over it.</summary>
    public static bool IsSubject(Ground g) => g >= Ground.Plume;

    static float Smooth(float a, float b, float x)
    {
        float t = Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }

    static float Ridge(float x) => 1 - MathF.Abs(2 * Frac(x) - 1);

    /// <summary>Paints the field: each point's material, light, hue and tint.</summary>
    const float Lift = 1.3f;

    static void Paint(V v, Func<float, float, (byte m, float l, Hue h, float k)> f)
    {
        v.C.Paint((float x, float y, ref Px p) =>
        {
            if (!v.Inside(x, y)) return;
            var (u, w) = v.FL(x, y);
            var (m, l, h, k) = f(u, w);
            var (ty, tp) = v.T(h, k);
            // Lifted: a subject is the whole picture, and drawn at a ground's light it sat a shade under
            // the pictures with a symbol in them. The darks stay dark; what is lit comes up.
            p.M = m; p.L = Math.Clamp(l < 0.1f ? l : 0.1f + (l - 0.1f) * Lift, 0, 1); p.Y = ty; p.P = tp;
        });
    }

    static void Subject(V v, Ground g)
    {
        var r = v.C.Sub("subject");
        Hue a = v.Main, b = v.Accent;
        var N = v.N;
        byte air = v.Mat("s-air", MRamps.Dots, Edge.None, 1, 0.4f);
        Func<float, float, float> dark = (u, w) => 0.025f + 0.05f * N.Fbm(u * 1.7f + 2, w * 1.7f - 5, 3);
        switch (g)
        {
            case Ground.Plume:
            {
                // A thread of smoke from a point below, rising straight, then breaking into curls and
                // spreading as it climbs: what a reader of smoke watches.
                float x0 = r.R(-0.2f, 0.2f), drift = r.R(-0.55f, 0.55f), sway = r.R(2.4f, 4.2f), ph = r.R(0, 6.3f);
                float turb = r.R(1.1f, 1.5f), src = 1.05f;
                byte wisp = v.Mat("s-wisp", MRamps.Smoke, Edge.Contour, 2, 0.6f), core = v.Mat("s-core", MRamps.Waves, Edge.None, 2, 0.7f);
                Paint(v, (u, w) =>
                {
                    float t = Math.Clamp((src - w) / 2.4f, 0, 1.25f);
                    float k = turb * MathF.Pow(t, 1.5f);
                    float qx = N.Fbm(u * 1.6f + 3, w * 1.6f - 1, 3) - 0.5f, qy = N.Fbm(u * 1.6f - 7, w * 1.6f + 5, 3) - 0.5f;
                    float uu = u + k * 1.5f * qx, ww = w + k * 0.9f * qy;
                    uu += k * 0.6f * (N.Fbm(uu * 3.2f + 11, ww * 3.2f, 2) - 0.5f);
                    float xc = x0 + drift * t * t + 0.12f * t * MathF.Sin(ww * sway + ph);
                    float wid = 0.03f + 0.62f * MathF.Pow(t, 1.3f);
                    float s = (uu - xc) / wid;
                    float env = MathF.Exp(-s * s * 0.7f) * (w > src ? MathF.Exp(-(w - src) * 40) : 1) * (1 - 0.3f * MathF.Min(t, 1));
                    float fil = Ridge(s * 0.7f + 0.5f + 0.3f * t);
                    float d = env * (0.35f + 0.65f * fil * fil);
                    if (d < 0.07f) return (air, dark(u, w), b, 0.3f);
                    return (fil > 0.6f ? core : wisp, 0.1f + 0.85f * d, d > 0.45f ? a : b, 0.35f + 0.55f * d);
                });
                v.Glow(x0, src + 0.02f, 0.16f, 0.6f, Hue.Gold);
                v.Notes.Add("a thread of smoke breaking into curls");
                break;
            }
            case Ground.Drift:
            {
                // Threads of a scent drifting across the air from one side, wavering and beaded in
                // puffs, drawn together towards where it comes from: what a tracker draws in.
                int n = r.I(5, 8);
                bool toRight = r.F() < 0.5f;
                var th = new (float y0, float amp, float f, float ph, float wid, float bead)[n];
                for (int i = 0; i < n; i++)
                    th[i] = (-0.95f + 1.9f * (i + r.R(0.2f, 0.8f)) / n, r.R(0.08f, 0.2f), r.R(2.2f, 4f), r.R(0, 6.3f), r.R(0.035f, 0.06f), r.R(5f, 9f));
                float gx = r.R(0.9f, 1.3f) * (toRight ? 1 : -1), gy = r.R(-0.3f, 0.3f);
                byte thread = v.Mat("s-thread", MRamps.Smoke, Edge.Contour, 2, 0.6f), puff = v.Mat("s-puff", MRamps.Waves, Edge.None, 2, 0.7f);
                Paint(v, (u, w) =>
                {
                    // 0 far from the source, 1 at it: the threads close in on it.
                    float c = Smooth(-1.8f, 1.6f, toRight ? u : -u);
                    float best = 0, bead = 0;
                    for (int i = 0; i < n; i++)
                    {
                        var t = th[i];
                        // Sines, not noise: seven threads of noise at every point cost a picture 200 ms.
                        float y = gy + (t.y0 - gy) * (1 - 0.8f * c) + t.amp * (1 - 0.5f * c) * MathF.Sin(u * t.f + t.ph)
                                  + 0.06f * MathF.Sin(u * 1.7f + i * 2.1f) + 0.04f * MathF.Sin(u * 3.3f + i * 4.7f);
                        float wd = t.wid * (1 + 0.3f * MathF.Sin(u * 2.3f + i * 1.9f + t.ph));
                        float e = MathF.Exp(-MathF.Pow((w - y) / wd, 2));
                        float bd = 0.55f + 0.45f * MathF.Sin(u * t.bead + t.ph * 2);
                        if (e * bd > best) { best = e * bd; bead = bd; }
                    }
                    // The air between is not empty: a haze the threads come out of.
                    float haze = 0.06f * N.Fbm(u * 1.3f - 4, w * 2.6f + 1, 3) * (0.5f + 0.5f * c);
                    if (best < 0.1f) return (air, dark(u, w) + haze, b, 0.3f);
                    return (bead > 0.8f ? puff : thread, 0.1f + 0.8f * best, best > 0.5f ? a : b, 0.35f + 0.55f * best);
                });
                v.Notes.Add($"{n} threads of a scent drifting in");
                break;
            }
            case Ground.Gust:
            {
                // The wind made visible: lines of the air streaming across and curling into two or three
                // eddies, as the winds are drawn in an old map's corners. Near an eddy the lines turn
                // into its spiral, an arm or two winding into the middle.
                int n = r.I(2, 4);
                var ed = new (float x, float y, float sig, int arms, float tw)[n];
                for (int i = 0; i < n; i++)
                {
                    float ex = -1.1f + 2.2f * (i + r.R(0.25f, 0.75f)) / n;
                    ed[i] = (ex, r.R(-0.6f, 0.6f), r.R(0.32f, 0.5f), r.I(1, 3), r.R(2.2f, 3.2f) * (r.F() < 0.5f ? 1 : -1));
                }
                float k = r.R(3.6f, 4.8f), slope = r.R(-0.2f, 0.2f), wave = r.R(0.08f, 0.16f), f = r.R(1.6f, 2.6f);
                byte line = v.Mat("s-stream", MRamps.Waves, Edge.Contour, 2, 0.6f), curl = v.Mat("s-curl", MRamps.Smoke, Edge.Contour, 2, 0.65f);
                Paint(v, (u, w) =>
                {
                    float q = (w + slope * u + wave * MathF.Sin(u * f) + 0.1f * (N.Fbm(u * 1.3f + 5, w * 1.3f, 3) - 0.5f)) * k, near = 0;
                    foreach (var e in ed)
                    {
                        float dx = u - e.x, dy = w - e.y, d = V.Len(dx, dy) + 1e-4f;
                        float g = MathF.Exp(-MathF.Pow(d / e.sig, 3));
                        if (g < 0.01f) continue;
                        // A whole number of arms keeps the spiral whole round its middle.
                        float sp = MathF.Atan2(dy, dx) / (2 * MathF.PI) * e.arms + MathF.Log(d) * e.tw;
                        q = q * (1 - g) + sp * g;
                        near = MathF.Max(near, g);
                    }
                    float l = MathF.Pow(Ridge(q), 3f + 2f * near) * (0.6f + 0.4f * near);
                    if (l < 0.1f) return (air, dark(u, w) + 0.03f * near, b, 0.3f);
                    return (near > 0.5f ? curl : line, 0.08f + 0.85f * l, near > 0.4f ? a : b, 0.35f + 0.55f * l);
                });
                v.Notes.Add($"the wind curling in {n} eddies");
                break;
            }
            case Ground.Rain:
            {
                // Rain slanting down out of a low cloud on dry, cracked earth, struck into rings where it
                // lands: the first rain, and the smell it raises.
                float slant = r.R(-0.45f, 0.45f), hz = r.R(0.42f, 0.6f);
                byte cloud = v.Mat("s-cloud", MRamps.Smoke, Edge.None, 2, 0.6f), earth = v.Mat("s-earth", MRamps.Dots, Edge.None, 1, 0.5f);
                byte crack = v.Mat("s-crack", MRamps.Mycel, Edge.None, 2, 0.6f);
                int np = r.I(16, 24);
                var ps = new (float x, float y)[np];
                for (int i = 0; i < np; i++) ps[i] = (r.R(-2.4f, 2.4f), r.R(0, 1.6f));
                Paint(v, (u, w) =>
                {
                    if (w > hz)
                    {
                        // The earth, split into plates, in perspective: wider and lower as they come near.
                        float depth = (w - hz) + 0.12f, pu = u / (depth * 2.2f + 0.4f), pw = MathF.Log(depth * 6);
                        float d1 = 9, d2 = 9;
                        foreach (var p in ps)
                        {
                            float dd = V.Len(pu - p.x, (pw - p.y) * 1.4f);
                            if (dd < d1) { d2 = d1; d1 = dd; } else if (dd < d2) d2 = dd;
                        }
                        float cr = MathF.Max(0, 1 - (d2 - d1) * 5f);
                        float near = Smooth(hz, hz + 0.9f, w), wet = N.Fbm(u * 2.5f + 3, w * 4 - 1, 3);
                        if (cr > 0.35f) return (crack, 0.06f + 0.06f * near, b, 0.4f);
                        return (earth, 0.14f + 0.4f * near * (0.6f + 0.4f * wet), a, 0.45f);
                    }
                    // A low cloud above, heavy with it.
                    float cl = Smooth(0.45f, 0.75f, N.Fbm(u * 1.2f + 7, w * 2.2f - 3, 4)) * Smooth(-0.3f, -1.4f, w);
                    if (cl > 0.12f) return (cloud, 0.06f + 0.4f * cl, b, 0.4f);
                    return (air, dark(u, w), b, 0.3f);
                });
                // The rain: short strokes, slanted with the wind, a cell wide, as it falls in a picture.
                var rr = v.C.Sub("rain-drops");
                char ch = slant > 0.15f ? '/' : slant < -0.15f ? '\\' : '|';
                var (dy, dp) = v.T(b, 0.45f);
                int cx0 = (int)(v.Cx - 1.9f * v.S), cx1 = (int)(v.Cx + 1.9f * v.S), top = (int)(v.Cy - 1.4f * v.S), foot = (int)(v.Cy + hz * v.S);
                for (int i = 0; i < 110; i++)
                {
                    int x = rr.I(Math.Max(0, cx0), Math.Min(v.W, cx1)), y = rr.I(Math.Max(0, top), Math.Max(1, foot - 1)), len = rr.I(2, 6);
                    float l = rr.R(0.45f, 0.85f);
                    for (int j = 0; j < len && y + j < foot; j++)
                    {
                        int xx = x - (int)MathF.Round(j * slant * 1.6f);
                        if (xx < 0 || xx >= v.W || !v.Inside(xx + 0.5f, y + j + 0.5f)) continue;
                        v.C.Stamp(xx, y + j, ch, l * (1 - 0.18f * j), dy, dp);
                    }
                }
                // Where it strikes: a few rings on the earth.
                for (int i = 0; i < 10; i++)
                    v.Mark(rr.R(-1.6f, 1.6f), rr.R(hz + 0.12f, hz + 0.9f), rr.Pick('°', 'o', '·', '∘'), rr.R(0.55f, 0.85f), b);
                v.Notes.Add("rain on dry earth");
                break;
            }
            case Ground.Breath:
            {
                // Rings going out from a still point, slow, their spacing widening as a breath does,
                // the first ones bright and the last fading: a mind sitting still.
                float k = r.R(2.6f, 3.4f), squash = r.R(0.85f, 1.1f), wob = r.R(0.02f, 0.05f);
                int lobes = r.I(3, 7);
                byte ring = v.Mat("s-ring", MRamps.Rings, Edge.Contour, 2, 0.6f);
                Paint(v, (u, w) =>
                {
                    float rad = V.Len(u, w * squash), ang = MathF.Atan2(w, u);
                    // sqrt spacing: rings close at the middle, wider outward.
                    float q = MathF.Sqrt(rad) * k * 2 + wob * MathF.Sin(ang * lobes);
                    float rl = MathF.Pow(Ridge(q), 4f);
                    float fade = MathF.Exp(-rad * 0.8f);
                    float l = rl * fade + 0.9f * MathF.Exp(-rad * rad * 60);
                    if (l < 0.07f) return (air, dark(u, w), b, 0.3f);
                    return (ring, 0.08f + 0.82f * l, rad < 0.6f ? a : b, 0.35f + 0.55f * l);
                });
                v.Notes.Add("rings going out from a still point");
                break;
            }
            case Ground.Vortex:
            {
                // Light drawn round and in, arms of it curling into a bright middle, and motes caught
                // in them: what is above, opened.
                int arms = r.I(2, 5);
                float tw = r.R(2.2f, 3.4f) * (r.F() < 0.5f ? 1 : -1);
                byte arm = v.Mat("s-arm", MRamps.Smoke, Edge.Contour, 2, 0.6f), eye = v.Mat("s-eye", MRamps.Rings, Edge.None, 2, 0.7f);
                Paint(v, (u, w) =>
                {
                    float rad = V.Len(u, w) + 1e-4f, ang = MathF.Atan2(w, u);
                    float sp = ang / (2 * MathF.PI) * arms + MathF.Log(rad) * tw + 0.25f * N.Fbm(u * 2 + 4, w * 2, 3);
                    float al = MathF.Pow(Ridge(sp), 2.5f) * MathF.Exp(-rad * 0.9f) * Smooth(0.03f, 0.25f, rad);
                    float core = MathF.Exp(-rad * rad * 18);
                    float l = MathF.Max(al, core);
                    if (l < 0.07f) return (air, dark(u, w), b, 0.3f);
                    return (core > al ? eye : arm, 0.08f + 0.85f * l, core > 0.3f || al > 0.55f ? a : b, 0.35f + 0.55f * l);
                });
                var mr = v.C.Sub("vortex-motes");
                for (int i = 0; i < 26; i++)
                {
                    float t = mr.R(0.15f, 1.5f), an = mr.R(0, 6.3f);
                    v.Mark(MathF.Cos(an) * t, MathF.Sin(an) * t, mr.Pick('·', '*', '.'), mr.R(0.4f, 0.85f), mr.F() < 0.4f ? a : Hue.Grey);
                }
                v.Notes.Add($"light curling in {arms} arms");
                break;
            }
            default: // Nebula
            {
                // Veils of a dim light swirled about a glow, a few bright folds where they turn over and
                // stars between: the country of dreams, seen as a sleeper sees it.
                float s = r.R(0.75f, 1.05f), ox = r.R(-5, 5), oy = r.R(-5, 5), swirl = r.R(1.2f, 2f) * (r.F() < 0.5f ? 1 : -1);
                float gx = r.R(-0.35f, 0.35f), gy = r.R(-0.25f, 0.25f);
                byte cloud = v.Mat("s-cloud", MRamps.Smoke, Edge.None, 2, 0.6f), fold = v.Mat("s-fold", MRamps.Waves, Edge.Contour, 2, 0.7f);
                Paint(v, (u, w) =>
                {
                    // Turned about the glow, more near it: the veils wind round it.
                    float du = u - gx, dw = w - gy, rad = V.Len(du, dw), t = swirl * MathF.Exp(-rad * 0.9f);
                    float cu = du * MathF.Cos(t) - dw * MathF.Sin(t), cw = du * MathF.Sin(t) + dw * MathF.Cos(t);
                    float qx = N.Fbm(cu * s + ox, cw * s + oy, 3), qy = N.Fbm(cu * s - oy, cw * s + ox, 3);
                    float d = N.Fbm(cu * s * 1.2f + qx * 1.8f, cw * s * 1.2f + qy * 1.8f, 4);
                    float glow = MathF.Exp(-rad * rad * 1.6f);
                    float veil = MathF.Pow(Smooth(0.3f, 0.85f, d), 1.6f) * (0.35f + 0.65f * glow);
                    float rim = MathF.Pow(Ridge(d * 3.2f), 10f) * Smooth(0.45f, 0.62f, d) * (0.5f + 0.5f * glow);
                    float l = MathF.Max(MathF.Max(veil * 0.85f, rim * 0.9f), 0.55f * glow * glow);
                    if (l < 0.07f) return (air, dark(u, w), b, 0.3f);
                    bool f = rim > veil;
                    return (f ? fold : cloud, 0.06f + 0.84f * l, f || glow > 0.55f ? a : b, 0.4f + 0.5f * l);
                });
                var sr = v.C.Sub("nebula-stars");
                for (int i = 0; i < 34; i++)
                    v.Mark(sr.R(-2f, 2f), sr.R(-1.5f, 1.5f), sr.F() < 0.15f ? '*' : sr.F() < 0.5f ? '·' : '.', sr.R(0.3f, 0.8f), sr.F() < 0.3f ? a : Hue.Grey);
                v.Notes.Add("veils of a dim light about a glow");
                break;
            }
        }
    }
}
