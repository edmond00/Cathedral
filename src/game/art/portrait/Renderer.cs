#nullable disable
// The camera and the light: sculpt3.render, ported. Orthographic rays from z = 4, a hard key with soft shadows, a fill,
// a rim, ambient occlusion, bumped matter per material, the eye's iris and pupil, then the ground (nimbus, moon or dark).
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Numerics;
using static Cathedral.Game.PortraitArt.Sdf;

namespace Cathedral.Game.PortraitArt;

sealed class Render
{
    public int Px;
    public float[] L, Y, P;
    public byte[] Fig, Mat;          // Mat: material + 1, 0 the ground
    public Vector3[] Nrm;
    // what the segmentation reads: which rays landed, where, in the head's frame, on which prop, and how deep
    public bool[] Hit; public Vector3[] Pw, Pl, N0; public sbyte[] PropIdx; public float[] T;
}

sealed class Timings
{
    public readonly Dictionary<string, double> Ms = new();
    public void Add(string k, double ms) => Ms[k] = Ms.GetValueOrDefault(k) + ms;
    public double Total => Ms.Values.Sum();
}

static class Renderer
{
    static T Time<T>(Timings tm, string name, Func<T> f)
    {
        var sw = Stopwatch.StartNew(); var r = f(); tm.Add(name, sw.Elapsed.TotalMilliseconds); return r;
    }
    static void Time(Timings tm, string name, Action f)
    {
        var sw = Stopwatch.StartNew(); f(); tm.Add(name, sw.Elapsed.TotalMilliseconds);
    }

    static Vector3 Grad(Func<Vector3, float> f, Vector3 p, float e)
    {
        var ex = new Vector3(e, 0, 0); var ey = new Vector3(0, e, 0); var ez = new Vector3(0, 0, e);
        return new Vector3(f(p + ex) - f(p - ex), f(p + ey) - f(p - ey), f(p + ez) - f(p - ez)) / (2 * e);
    }

    /// <summary>The direction a field grows in, from four samples at a tetrahedron's corners (six for the central
    /// differences of <see cref="Grad"/>): the surface's normal, for a third less of the field's cost.</summary>
    internal static Vector3 Normal(Func<Vector3, float> f, Vector3 p, float e)
    {
        var a = new Vector3(1, -1, -1); var b = new Vector3(-1, -1, 1); var c = new Vector3(-1, 1, -1); var d = new Vector3(1, 1, 1);
        var g = a * f(p + a * e) + b * f(p + b * e) + c * f(p + c * e) + d * f(p + d * e);
        return g / MathF.Max(g.Length(), 1e-6f);
    }

    /// <summary>
    /// How deep every ray may start without passing anything: blocks of pixels marched together, coarse then finer,
    /// each along its middle with the distance less the block's half diagonal, so the step is safe for every ray in
    /// the block (the camera is orthographic, the rays parallel). The march from there takes four or five steps where
    /// it took eighteen from the frame.
    /// </summary>
    internal static float[] StartDepths(Func<Vector3, float> dist, int px, float cx, float cy, float half, float step, float z0, float tmax, float relax, ParallelOptions po)
    {
        var start = new float[px * px];
        float[] parent = null; int pb = 0, pnb = 0;
        foreach (int B in new[] { 16, 4, 2 })
        {
            int nb = (px + B - 1) / B;
            var tb = new float[nb * nb];
            float rb = (B - 1) * 0.5f * step * 1.4143f + 1e-4f;
            Parallel.For(0, nb, po, by =>
            {
                for (int bx = 0; bx < nb; bx++)
                {
                    float t = parent == null ? 0 : parent[(by * B / pb) * pnb + bx * B / pb];
                    var ro = new Vector3(cx - half + (bx * B + (B - 1) * 0.5f) * step, cy + half - (by * B + (B - 1) * 0.5f) * step, z0);
                    for (int k = 0; k < 120 && t <= tmax; k++)
                    {
                        float adv = relax * dist(ro + new Vector3(0, 0, -t)) - rb;
                        if (adv < 0.25f * rb) break;
                        t += adv;
                    }
                    tb[by * nb + bx] = t;
                }
            });
            parent = tb; pb = B; pnb = nb;
        }
        for (int i = 0; i < start.Length; i++) start[i] = parent[(i / px / pb) * pnb + (i % px) / pb];
        return start;
    }

    /// <summary>
    /// A smooth pass (a shadow, an occlusion) made at every other pixel each way, the pixels between filled from the
    /// four made round them where those agree within <paramref name="tol"/> and lie on the same surface (within
    /// <paramref name="dt"/> in depth), and made like the others where not: a shadow's edge, a figure's outline, a
    /// fold. About a third of the rays. Band by band when <paramref name="checkpoint"/> is given (a frame after each),
    /// to the same values either way.
    /// </summary>
    internal static void Sparse(int px, bool[] hit, float[] depth, float dt, Action<int> exact, float[][] vals, float tol,
                                ParallelOptions po, int band, Action<int> checkpoint)
    {
        int n = px * px;
        var have = new bool[n];
        bool Coarse(int x) => (x & 1) == 0 || x == px - 1;
        int Lo(int x) => Coarse(x) ? x : x - 1;
        int Hi(int x) => Coarse(x) ? x : Math.Min(x + 1, px - 1);
        void MakeCoarse(int ra, int rb) => Parallel.For(ra, rb + 1, po, r =>
        {
            if (!Coarse(r)) return;
            for (int c = 0; c < px; c++)
            {
                int i = r * px + c;
                if (!Coarse(c) || !hit[i] || have[i]) continue;
                exact(i); have[i] = true;
            }
        });
        void Fill(int ra, int rb) => Parallel.For(ra, rb, po, r =>
        {
            int r0 = Lo(r), r1 = Hi(r);
            Span<int> k = stackalloc int[4];
            for (int c = 0; c < px; c++)
            {
                int i = r * px + c;
                if (!hit[i] || (Coarse(r) && Coarse(c))) continue;
                int c0 = Lo(c), c1 = Hi(c);
                k[0] = r0 * px + c0; k[1] = r0 * px + c1; k[2] = r1 * px + c0; k[3] = r1 * px + c1;
                bool ok = true;
                for (int j = 0; j < 4 && ok; j++) ok = hit[k[j]] && MathF.Abs(depth[k[j]] - depth[i]) < dt;
                for (int v = 0; v < vals.Length && ok; v++)
                {
                    var a = vals[v];
                    float lo = MathF.Min(MathF.Min(a[k[0]], a[k[1]]), MathF.Min(a[k[2]], a[k[3]]));
                    float hi = MathF.Max(MathF.Max(a[k[0]], a[k[1]]), MathF.Max(a[k[2]], a[k[3]]));
                    ok = hi - lo < tol;
                }
                if (!ok) { exact(i); continue; }
                for (int v = 0; v < vals.Length; v++) { var a = vals[v]; a[i] = 0.25f * (a[k[0]] + a[k[1]] + a[k[2]] + a[k[3]]); }
            }
        });
        if (checkpoint == null) { MakeCoarse(0, px - 1); Fill(0, px); return; }
        for (int r0 = 0; r0 < px; r0 += band)
        {
            int r1 = Math.Min(px, r0 + band);
            MakeCoarse(r0, Math.Min(px - 1, r1 + 1));
            Fill(r0, r1);
            checkpoint(r1);
        }
    }

    static Vector3 Perturb(Vector3 N, Vector3 g, float k)
    {
        g -= Vector3.Dot(g, N) * N;
        var nb = N - k * g;
        return nb / MathF.Max(nb.Length(), 1e-6f);
    }

    enum Lv { Carve, Clay, Bump, Shadow, Occl, Final }
    public static string CarveLook = "relief";

    public static Render Run(Bust s, int px, ParallelOptions po, Timings tm, Recorder rec = null)
    {
        int n = px * px;
        float cx = s.FrameX, cy = s.FrameY, half = s.FrameHalf;
        float step = 2 * half / (px - 1);
        var rd = new Vector3(0, 0, -1);
        var hit = new bool[n]; var t = new float[n]; var done = new bool[n]; var dl = new float[n];
        Vector3 Ro(int i) => new(cx - half + (i % px) * step, cy + half - (i / px) * step, 4.0f);

        var key = s.KeyDir != Vector3.Zero ? Nrm(s.KeyDir) : Nrm(V(s.Side * 0.85f, s.KeyUp, 0.32f));
        var fill = s.FillDir != Vector3.Zero ? Nrm(s.FillDir) : Nrm(V(-s.Side * 0.4f, 0.1f, 0.9f));
        var rim = s.RimDir != Vector3.Zero ? Nrm(s.RimDir) : Nrm(V(-s.Side * 0.75f, 0.35f, -0.6f));
        var P = new Vector3[n]; var N0 = new Vector3[n]; var pl = new Vector3[n];
        var mat = new byte[n]; var propIdx = new sbyte[n];
        var convex = new float[n]; var concave = new float[n];
        var N = new Vector3[n]; var sh = new float[n]; var ao = new float[n];
        var R = new Render { Px = px, L = new float[n], Y = new float[n], P = new float[n], Fig = new byte[n], Mat = new byte[n], Nrm = N };

        // ---- what the render has so far, as a picture: the loading animation's frame (only when recording)
        float Alb(int i) => (Mat)mat[i] switch
        {
            Mat.Skin => s.SkinAlb, Mat.Eye => 0.3f, Mat.Hair => s.HairTone, Mat.Beard => s.HairTone * 0.8f, Mat.Cloth => s.ClothAlb,
            Mat.Metal => 0.38f, Mat.Prop => propIdx[i] >= 0 ? s.Props[propIdx[i]].Alb : 0.4f, Mat.Fur => s.FurAlb, Mat.Glow => 1f, _ => 0.5f,
        };
        Snap Make(Lv level, int rowsDone)
        {
            var S = new Snap { L = new float[n], Y = new float[n], P = new float[n], Fig = new byte[n], Stage = level.ToString(), Progress = (float)rowsDone / px, Front = level > Lv.Carve && rowsDone < px ? rowsDone : -1 };
            for (int r = 0; r < px; r++)
            {
                var lv = r < rowsDone ? level : level - 1;
                for (int c = 0; c < px; c++)
                {
                    int i = r * px + c;
                    if (lv >= Lv.Final) { S.L[i] = R.L[i]; S.Y[i] = R.Y[i]; S.P[i] = R.P[i]; S.Fig[i] = R.Fig[i]; continue; }
                    if (lv <= Lv.Carve)
                    {
                        // the depth the rays have reached: a pin screen pressing onto the sitter
                        if (done[i] && !hit[i]) continue;
                        float T(int rr, int cc) { int j = rr * px + cc; return done[j] && !hit[j] ? t[i] : MathF.Min(t[j], 8); }
                        float gx = (T(r, Math.Min(c + 1, px - 1)) - T(r, Math.Max(c - 1, 0))) / (2 * step);
                        float gy = (T(Math.Max(r - 1, 0), c) - T(Math.Min(r + 1, px - 1), c)) / (2 * step);
                        var nn = Vector3.Normalize(new Vector3(gx, gy, 1));
                        float relief = 0.85f * MathF.Max(Vector3.Dot(nn, key), 0) + 0.12f;
                        float landed = hit[i] ? 1 : MathF.Exp(-dl[i] / 0.03f);
                        float zf = 4 - MathF.Min(t[i], 8), yw = cy + half - r * step;
                        switch (CarveLook)
                        {
                            case "land": S.L[i] = 0.5f * relief * (0.3f + 0.7f * landed); break;
                            case "scan":
                            {
                                // stripes thrown across the depth, as a structured-light scanner would see them
                                float ph = (yw + 0.55f * zf) * 5.5f; ph -= MathF.Floor(ph);
                                float line = MathF.Exp(-Sq((ph - 0.5f) / 0.15f));
                                S.L[i] = 0.5f * (0.16f + 0.84f * line) * (0.4f + 0.6f * relief) * (0.7f + 0.3f * landed);
                                break;
                            }
                            default: S.L[i] = 0.5f * relief; break;
                        }
                        S.Fig[i] = 1; S.Hi = 0.5f; continue;
                    }
                    if (!hit[i]) continue;
                    var Nn = lv >= Lv.Bump ? N[i] : N0[i];
                    float nd = MathF.Max(Vector3.Dot(Nn, key), 0);
                    float shv = lv >= Lv.Shadow ? sh[i] : 1, aov = lv >= Lv.Occl ? ao[i] : 1;
                    S.L[i] = Alb(i) * (0.85f * nd * shv + 0.12f * aov) * (lv >= Lv.Occl ? 0.6f + 0.4f * aov : 1);
                    S.Fig[i] = 1;
                }
            }
            return S;
        }
        // a pass over the rows: whole when timing, band by band with a frame after each when recording
        void Rows(string name, Lv level, Action<int> body)
        {
            Time(tm, name, () =>
            {
                if (rec == null) { Parallel.For(0, px, po, body); return; }
                int band = Math.Max(1, px / 64);
                for (int r0 = 0; r0 < px; r0 += band)
                {
                    int r1 = Math.Min(px, r0 + band);
                    Parallel.For(r0, r1, po, body);
                    rec.Checkpoint(() => Make(level, r1), force: r1 == px);
                }
            });
        }

        // ---- A: the march, each ray from where its block found nothing in the way. Recording, every ray advances one
        // step at a time, so the frames show the depth closing in; the arithmetic is the same either way.
        var t0 = Time(tm, "march-start", () => StartDepths(s.Dist, px, cx, cy, half, step, 4.0f, 8, 0.7f, po));
        Array.Copy(t0, t, n);
        if (rec == null)
            Time(tm, "march", () => Parallel.For(0, px, po, row =>
            {
                for (int c = 0; c < px; c++)
                {
                    int i = row * px + c; var ro = Ro(i); float tt = t0[i];
                    for (int k = 0; k < 180; k++)
                    {
                        float d = s.Dist(ro + tt * rd);
                        tt += d * 0.7f;
                        if (d < 0.002f) { hit[i] = true; break; }
                        if (tt > 8) break;
                    }
                    t[i] = tt;
                }
            }));
        else
            Time(tm, "march", () =>
            {
                var alive = new int[n]; for (int i = 0; i < n; i++) alive[i] = i;
                int cnt = n;
                for (int k = 0; k < 180 && cnt > 0; k++)
                {
                    var al = alive; int c0 = cnt;
                    Parallel.ForEach(Partitioner.Create(0, c0, 1024), po, rg =>
                    {
                        for (int j = rg.Item1; j < rg.Item2; j++)
                        {
                            int i = al[j]; float tt = t[i];
                            float d = s.Dist(Ro(i) + tt * rd);
                            tt += d * 0.7f; t[i] = tt; dl[i] = d;
                            if (d < 0.002f) { hit[i] = true; done[i] = true; }
                            else if (tt > 8) done[i] = true;
                        }
                    });
                    int w = 0;
                    for (int j = 0; j < c0; j++) if (!done[al[j]]) alive[w++] = al[j];
                    cnt = w;
                    rec.Checkpoint(() => Make(Lv.Carve, px), force: k == 0 || cnt == 0);
                }
                for (int i = 0; i < n; i++) if (!hit[i]) done[i] = true;
            });

        // ---- B: the surface's normal and what it is made of
        Func<Vector3, float> dist = s.Dist;
        Rows("normals+materials", Lv.Clay, row =>
        {
            for (int c = 0; c < px; c++)
            {
                int i = row * px + c; if (!hit[i]) continue;
                var p = Ro(i) + t[i] * rd; P[i] = p;
                N0[i] = Normal(dist, p, 0.004f);
                var parts = s.Eval(p);
                mat[i] = (byte)parts.Material; pl[i] = parts.Pl; propIdx[i] = (sbyte)parts.PropIndex;
            }
        });

        // ---- C: the form read off the picture: ridges and creases, from the unbumped normal
        Time(tm, "curvature", () =>
        {
            var nx = new float[n]; var ny = new float[n];
            for (int i = 0; i < n; i++) if (hit[i]) { nx[i] = N0[i].X; ny[i] = N0[i].Y; }
            float pix = 2 * half / px;
            var curv = new float[n];
            for (int r = 0; r < px; r++)
                for (int c = 0; c < px; c++)
                {
                    int i = r * px + c;
                    float gx = c == 0 ? nx[i + 1] - nx[i] : c == px - 1 ? nx[i] - nx[i - 1] : (nx[i + 1] - nx[i - 1]) / 2;
                    float gy = r == 0 ? ny[i + px] - ny[i] : r == px - 1 ? ny[i] - ny[i - px] : (ny[i + px] - ny[i - px]) / 2;
                    bool inner = hit[((r - 1 + px) % px) * px + c] && hit[((r + 1) % px) * px + c] && hit[r * px + (c - 1 + px) % px] && hit[r * px + (c + 1) % px];
                    curv[i] = inner ? (gx - gy) / pix : 0;
                }
            var tmp = new float[n];
            for (int r = 0; r < px; r++)
                for (int c = 0; c < px; c++)
                {
                    int i = r * px + c;
                    tmp[i] = (curv[i] + (r > 0 ? curv[i - px] : 0) + (r < px - 1 ? curv[i + px] : 0)) / 3;
                }
            for (int r = 0; r < px; r++)
                for (int c = 0; c < px; c++)
                {
                    int i = r * px + c;
                    float v = (tmp[i] + (c > 0 ? tmp[i - 1] : 0) + (c < px - 1 ? tmp[i + 1] : 0)) / 3;
                    convex[i] = Clamp(v / 8, 0, 1); concave[i] = Clamp(-v / 8, 0, 1);
                }
        });

        float sd = s.Seed % 97;
        var sdv = new Vector3(sd);

        // ---- D: the matter: a bump per material
        Func<Vector3, float> fSkin = q => 0.6f * Fbm(q * 6 + sdv, 2) + 0.2f * VNoise(q * 20 + sdv);
        Func<Vector3, float> fCloth = q => 0.5f * Fbm(q * 11 + sdv, 2) + 0.3f * VNoise(q * V(40, 12, 40));
        Func<Vector3, float> fMetal = q => 0.6f * VNoise(q * 6 + sdv) + 0.25f * VNoise(q * 30);
        Func<Vector3, float> fProp = q => 0.6f * Fbm(q * 7 + sdv, 2) + 0.3f * VNoise(q * 25);
        Func<Vector3, float> fStrand = q => Ridge(VNoise(V(MathF.Atan2(q.X, q.Z + 0.1f) * 34 + 3 * Fbm(q * V(3, 1, 3), 2), q.Y * 3, sd)));
        float kSkin = 0.003f + 0.0025f * s.Age;
        Rows("bump", Lv.Bump, row =>
        {
            for (int c = 0; c < px; c++)
            {
                int i = row * px + c; if (!hit[i]) continue;
                var nn = N0[i];
                switch ((Mat)mat[i])
                {
                    case Mat.Skin: nn = Perturb(nn, Grad(fSkin, P[i], 0.006f), kSkin); break;
                    case Mat.Cloth: nn = Perturb(nn, Grad(fCloth, P[i], 0.006f), 0.006f); break;
                    case Mat.Metal: nn = Perturb(nn, Grad(fMetal, P[i], 0.006f), 0.03f); break;
                    case Mat.Prop: nn = Perturb(nn, Grad(fProp, P[i], 0.006f), 0.012f); break;
                    case Mat.Hair: case Mat.Beard: case Mat.Fur: nn = Perturb(nn, Grad(fStrand, P[i], 0.004f), 0.01f); break;
                }
                N[i] = nn;
            }
        });

        // ---- E: the cast shadow
        // (both smooth but at their edges, so made sparsely: Sparse)
        int sband = Math.Max(2, px / 64);
        Time(tm, "shadow", () => Sparse(px, hit, t, 0.03f, i =>
        {
            var q0 = P[i] + N0[i] * 0.01f; float ts = 0.02f, shv = 1;
            for (int k = 0; k < 48; k++)
            {
                float d = s.Dist(q0 + ts * key);
                shv = MathF.Min(shv, Clamp(12 * d / ts, 0, 1));
                ts += Clamp(d, 0.01f, MathF.Max(0.2f, 0.6f * d));      // longer strides where nothing is near
                if (!(shv > 0.02f && ts < 4)) break;
            }
            sh[i] = shv;
        }, new[] { sh }, 0.06f, po, sband, rec == null ? null : r1 => rec.Checkpoint(() => Make(Lv.Shadow, r1), force: r1 == px)));

        // ---- F: ambient occlusion
        Time(tm, "occlusion", () => Sparse(px, hit, t, 0.03f, i =>
        {
            float a = 1;
            for (int k = 1; k <= 5; k++) { float h = 0.05f * k; a -= (h - s.Dist(P[i] + N0[i] * h)) * (0.6f / k); }
            ao[i] = Clamp(a, 0, 1);
        }, new[] { ao }, 0.05f, po, sband, rec == null ? null : r1 => rec.Checkpoint(() => Make(Lv.Occl, r1), force: r1 == px)));

        // ---- G: the light, and the ground
        var Hh = Nrm(key + V(0, 0, 1));
        var gv = Nrm(V(MathF.Sin(s.GazeX) * MathF.Cos(s.GazeY), MathF.Sin(s.GazeY), MathF.Cos(s.GazeX) * MathF.Cos(s.GazeY)));
        bool gold = s.Gold;
        Vector3 hc = s.FromHead(V(0, 0.15f, -0.4f));
        Rows("shading+ground", Lv.Final, row =>
        {
            for (int c = 0; c < px; c++)
            {
                int i = row * px + c;
                if (hit[i]) Shade(s, i, P[i], N0[i], N[i], pl[i], (Mat)mat[i], propIdx[i], sh[i], ao[i], convex[i], concave[i], key, fill, rim, Hh, gv, gold, sdv, R);
                else Ground(s, i, cx - half + c * step, cy + half - row * step, sd, hc, R);
            }
        });
        R.Hit = hit; R.Pw = P; R.Pl = pl; R.N0 = N0; R.PropIdx = propIdx; R.T = t;
        return R;
    }

    static void Shade(Bust s, int i, Vector3 P, Vector3 N0, Vector3 N, Vector3 pl, Mat m, int pidx, float sh, float ao, float convex, float concave,
                      Vector3 key, Vector3 fill, Vector3 rim, Vector3 Hh, Vector3 gv, bool gold, Vector3 sdv, Render R)
    {
        bool skin = m == Mat.Skin, eye = m == Mat.Eye, hair = m == Mat.Hair, beard = m == Mat.Beard, cloth = m == Mat.Cloth,
             metal = m == Mat.Metal, prop = m == Mat.Prop, teeth = m == Mat.Teeth, fur = m == Mat.Fur, glow = m == Mat.Glow;
        float alb = m switch
        {
            Mat.Skin => s.SkinAlb, Mat.Eye => 0.3f, Mat.Hair => s.HairTone, Mat.Beard => s.HairTone * 0.8f, Mat.Cloth => s.ClothAlb,
            Mat.Metal => 0.38f, Mat.Prop => pidx >= 0 ? s.Props[pidx].Alb : 0.4f, Mat.Fur => s.FurAlb, Mat.Glow => 1f, _ => 0.5f,
        };
        if (skin)
        {
            float mott = 1 + 0.14f * Fbm(P * 2.6f + sdv, 2) + 0.07f * VNoise(P * 9 + sdv);
            float socket = 0;
            for (int sx = -1; sx <= 1; sx += 2)
                socket += MathF.Exp(-Sq((pl.X - sx * s.EyeSep) / 0.17f) - Sq((pl.Y - 0.03f - s.EyeDy[sx < 0 ? 0 : 1]) / 0.12f));
            socket *= Clamp((pl.Z - 0.3f) / 0.2f, 0, 1);
            float my = s.My;
            float lipsM = MathF.Exp(-MathF.Pow(pl.X / (s.MouthW * 0.95f), 4) - Sq((pl.Y - my) / 0.055f)) * (pl.Z > 0.4f ? 1 : 0);
            float headM = (pl - V(0, -0.15f, 0)).Length() < 1.4f ? 1 : 0;
            float sk = mott * (1 - 0.24f * socket) * (1 - 0.16f * lipsM);
            if (s.Stubble)
            {
                float jawM = Clamp((my + 0.13f - pl.Y) / 0.08f, 0, 1) * Clamp((pl.Y + 1.05f * s.FaceLen) / 0.1f, 0, 1) * (pl.Z > -0.25f ? 1 : 0) * (1 - lipsM);
                sk *= 1 - 0.3f * jawM * headM * (0.5f + 0.5f * Clamp(VNoise(P * 70) + 0.5f, 0, 1));
            }
            float spots = Clamp((VNoise(P * 8 + sdv + new Vector3(3)) - 0.4f) * 5, 0, 1) * s.Age * s.Age;
            sk *= 1 - 0.16f * spots;
            alb = alb * sk * (0.78f + 0.22f * ao);
        }
        else if (cloth) alb = alb * (1 + 0.22f * Fbm(P * 1.8f + sdv, 2)) * (0.5f + 0.5f * ao) * (1 - 0.35f * concave) + 0.12f * convex;
        else if (metal) alb = alb * (0.55f + 0.45f * ao) * (1 - 0.3f * concave) + 0.35f * convex;
        else if (prop) alb = alb * (0.85f + 0.3f * Fbm(P * 3 + sdv, 2)) * (0.45f + 0.55f * ao) * (1 - 0.3f * concave) + 0.08f * convex;
        else if (hair)
        {
            float a = MathF.Atan2(pl.X, pl.Z + 0.1f);
            float strand = (0.6f + 0.4f * MathF.Sin(a * 38 + Fbm(pl * V(4, 1.2f, 4)) * 15) * Clamp(0.6f + VNoise(pl * V(6, 2, 6) + sdv), 0, 1)) * (0.75f + 0.5f * Fbm(pl * V(7, 2, 7)));
            alb = alb * strand * (0.6f + 0.4f * ao);
        }
        else if (beard) alb = MathF.Min(alb, 0.32f) * (0.8f + 0.35f * Fbm(pl * V(9, 4, 9) + sdv, 2)) * (0.6f + 0.4f * ao);
        else if (fur) alb = alb * (0.7f + 0.5f * Fbm(P * V(9, 5, 9) + sdv, 2)) * (0.55f + 0.45f * ao);
        if (glow)
        {
            // a flame or an ember: its own light, brightest at its heart
            float core = Clamp(Vector3.Dot(N, V(0, 0, 1)), 0, 1);
            R.L[i] = 0.9f + 0.6f * core; R.Y[i] = 0.9f; R.P[i] = 0; R.Fig[i] = 1; R.Mat[i] = (byte)((int)m + 1);
            return;
        }

        var Pk = P - Vector3.Dot(P, key) * key;
        float cookie = Clamp(0.85f + 0.5f * Fbm(Pk * 1.1f + sdv + new Vector3(5), 2), 0.45f, 1.2f);
        float nd = Vector3.Dot(N, key);
        float wrap = skin ? 0.18f : 0;
        float ndl = Clamp((nd + wrap) / (1 + wrap), 0, 1);
        float ndf = Clamp(Vector3.Dot(N, fill), 0, 1), ndr = Clamp(Vector3.Dot(N, rim), 0, 1);
        float bounce = Clamp(-N.Y, 0, 1) * 0.05f * ao;
        float spec = Clamp(Vector3.Dot(N, Hh), 0, 1);
        float shp = metal ? 26 : eye ? 300 : 10;
        float ks = metal ? 0.7f : eye ? 0.6f : skin ? 0.05f + 0.13f * Clamp(Fbm(P * 5 + sdv, 2) + 0.5f, 0, 1) : teeth ? 0.15f : 0.02f;
        bool face = skin || eye;
        float L = alb * (0.95f * ndl * sh * cookie + (face ? 0.1f : 0.04f) * ndf * ao + 0.015f * ao + bounce) + ks * MathF.Pow(spec, shp) * sh * cookie;
        if (cloth) L += 0.07f * MathF.Pow(1 - MathF.Abs(N.Z), 3) * Clamp(nd, 0, 1) * sh;
        if (eye)
        {
            int sx = pl.X > 0 ? 1 : -1;
            var en = pl - V(sx * s.EyeSep, s.EyeY + s.EyeDy[sx < 0 ? 0 : 1], s.Ez);
            en /= MathF.Max(en.Length(), 1e-6f);
            float cg = Vector3.Dot(en, gv);
            bool iris = cg > 0.87f, pupil = cg > 0.982f;
            if (iris) L = L * 0.3f + ks * MathF.Pow(spec, 160) * sh;
            if (pupil) L *= 0.3f;
            float eyeL = (iris ? (pupil ? 0.015f : 0.05f) : 0.09f) + 0.4f * MathF.Pow(ndf, 120);
            L = MathF.Max(L, eyeL) * (N0.Y > 0.25f ? 0.55f : 1.0f);
        }
        if (teeth) L *= 0.7f;
        if (s.Hooded && cloth && Bust.InsideHoodCavity(pl) < 0.04f) L *= 0.35f;
        float rimL = 0.55f * s.RimK * MathF.Pow(ndr, 1.5f) * ao;
        L += rimL * 0.6f;

        float lit = Clamp(nd, 0, 1) * sh;
        bool warm = skin || hair || beard;
        float term = skin ? Clamp(1 - MathF.Abs(nd - 0.05f) / 0.25f, 0, 1) * sh : 0;
        R.L[i] = L;
        R.Y[i] = metal ? (gold ? 0.55f : 0) : warm ? 0.3f * lit + 0.25f * term : prop ? 0.12f * lit : 0;
        R.P[i] = Clamp(rimL * 1.4f + 0.35f * (1 - lit) * (metal ? 0 : 1), 0, 1) * (1 - 0.6f * (metal ? 1 : 0)) + (metal && !gold ? 0.45f : 0);
        R.Fig[i] = 1;
        R.Mat[i] = (byte)((int)m + 1);
    }

    internal static void Ground(Bust s, int i, float xr, float yr, float sd, Vector3 hc, Render R)
    {
        if (Grounds.Handles(s.Ground)) { var g = Grounds.At(s, xr, yr, sd, hc); R.L[i] = g.L; R.Y[i] = g.Y; R.P[i] = g.P; return; }
        float mist = 0.035f * Clamp(Fbm(V(xr * 1.4f, yr * 2.2f, sd), 3) + 0.3f, 0, 1);
        if (s.Ground == "nimbus")
        {
            float dm = MathF.Sqrt(Sq(xr - hc.X) + Sq(yr - hc.Y));
            const float mr = 1.45f;
            float disc = Clamp((mr - dm) * 40, 0, 1);
            float L = 0.03f + mist, Y = 0;
            if (disc > 0)
            {
                float rings = 1 - 0.55f * (MathF.Exp(-Sq((dm - 1.3f) / 0.025f)) + MathF.Exp(-Sq((dm - 1.12f) / 0.02f)));
                float ang = MathF.Atan2(yr - hc.Y, xr - hc.X);
                float dots = 1 - 0.5f * (MathF.Cos(ang * 64) > 0.6f ? 1 : 0) * MathF.Exp(-Sq((dm - 1.21f) / 0.035f));
                float rays = 1 + 0.1f * MathF.Cos(ang * 18) * Clamp((1.05f - dm) / 1.05f, 0, 1);
                float tex = (0.34f + 0.07f * Fbm(V(xr * 4, yr * 4, 2.0f), 2)) * rings * dots * rays;
                tex *= 0.85f + 0.25f * Clamp((xr - hc.X) * s.Side, -1, 1);
                L = disc * tex + (1 - disc) * (0.03f + mist);
                Y = disc * 0.75f;
            }
            R.L[i] = L; R.Y[i] = Y; R.P[i] = (1 - disc) * 0.45f;
        }
        else if (s.Ground == "moon")
        {
            float mx = s.MoonX, my = 0.4f, mr = 1.0f;
            float dm = MathF.Sqrt(Sq(xr - mx) + Sq(yr - my));
            float disc = Clamp((mr - dm) * 40, 0, 1);
            float tex = disc > 0 ? 0.62f + 0.12f * Fbm(V(xr * 3, yr * 3, 0)) : 0;
            float glow = 0.12f * MathF.Exp(-MathF.Max(dm - mr, 0) * 3);
            R.L[i] = disc * tex + (1 - disc) * (glow + mist); R.P[i] = 0.22f;
        }
        else
        {
            R.L[i] = 0.03f + mist + 0.04f * Clamp(-yr - 2.8f, 0, 1); R.P[i] = 0.5f;
        }
    }
}
