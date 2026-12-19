#nullable disable
// The beast under the bench's camera: orthographic rays marched through its distance field, a soft cast shadow, ambient
// occlusion, the key, fill and rim of the sitters, each part painted as the game paints it (the coat and its pattern, the
// pelt's texture, nose, horn, maw, tongue, plates, mane), the details drawn on the head; then the sitters' ground.
using System.Diagnostics;
using System.Numerics;
using static Cathedral.Game.PortraitArt.Sdf;

namespace Cathedral.Game.PortraitArt.Bestiary;

/// <summary>What the glyph pass reads per pixel: a part of the beast, or the ground's own part.</summary>
static class BSeg
{
    public const byte Ground = 0, Coat = 1, Body = 2, Mane = 3, Eye = 4, Dark = 5, Bone = 6, Tongue = 7, Plate = 8, Tooth = 9, ToothL = 10;
}

sealed class BeastRender
{
    public int Px;
    public float[] L, Y, P, Z, Ink;
    public byte[] Fig, Parts; public Seg[] GSeg;
    /// <summary>Each eye seen: its centre in pixels, its radius in pixels, its side (-1, +1).</summary>
    public List<(float x, float y, float r, int side)> Eyes = new();
    public float PxPerUnit;

    public (float x, float y) Pixel(Vector3 view, float cx, float cy, float half)
    {
        float step = 2 * half / (Px - 1);
        return ((view.X - (cx - half)) / step, ((cy + half) - (-view.Y)) / step);
    }

    public static BeastRender Run(Beast b, int px, ParallelOptions po, Timings tm, Recorder rec = null)
    {
        int n = px * px;
        float cx = b.FrameX, cy = b.FrameY, half = b.FrameHalf, step = 2 * half / (px - 1);
        var R = new BeastRender { Px = px, L = new float[n], Y = new float[n], P = new float[n], Z = new float[n], Ink = new float[n], Fig = new byte[n], Parts = new byte[n], GSeg = new Seg[n], PxPerUnit = 1 / step };
        var hit = new bool[n]; var Pw = new Vector3[n]; var N = new Vector3[n]; var part = new byte[n]; var grp = new sbyte[n];
        var sh = new float[n]; var ao = new float[n];
        var rd = new Vector3(0, 0, -1);
        const float Z0 = 7, TMAX = 14;
        var sw = Stopwatch.StartNew();

        // ---- what the render has so far, as a picture: the loading animation's frame (only when recording).
        // Stage 0 the clay (the march and its normals), 1 the shadow and the occlusion, 2 the paint.
        Snap Make(int stage, int rowsDone)
        {
            var S = new Snap { L = new float[n], Y = new float[n], P = new float[n], Fig = new byte[n], Stage = stage == 0 ? "Clay" : stage == 1 ? "Shadow" : "Final",
                               Progress = (float)rowsDone / px, Front = rowsDone < px ? rowsDone : -1 };
            for (int r = 0; r < px; r++)
            {
                int lv = r < rowsDone ? stage : stage - 1;
                if (lv < 0) continue;
                for (int c = 0; c < px; c++)
                {
                    int i = r * px + c;
                    if (lv >= 2) { S.L[i] = R.L[i]; S.Y[i] = R.Y[i]; S.P[i] = R.P[i]; S.Fig[i] = R.Fig[i]; continue; }
                    if (!hit[i]) continue;
                    float nd = MathF.Max(Vector3.Dot(N[i], b.Key), 0);
                    S.L[i] = lv == 0 ? 0.5f * (0.85f * nd + 0.12f) : 0.42f * (0.85f * nd * sh[i] + 0.12f * ao[i]) * (0.6f + 0.4f * ao[i]);
                    S.Fig[i] = 1;
                }
            }
            return S;
        }
        // a pass over the rows: whole when not recording, band by band with a frame after each when recording
        void Rows(int stage, Action<int> body)
        {
            if (rec == null) { Parallel.For(0, px, po, body); return; }
            int band = Math.Max(1, px / 48);
            for (int r0 = 0; r0 < px; r0 += band)
            {
                int r1 = Math.Min(px, r0 + band);
                Parallel.For(r0, r1, po, body);
                rec.Checkpoint(() => Make(stage, r1), force: r1 == px);
            }
        }

        // ---- the march, each ray from where its block of rays found nothing in the way (asked of every blob, so safe
        // for the few each ray asks), then asking only the blobs its line passes near
        float relax = BK.Old ? 0.8f : 0.6f;
        var t0 = Renderer.StartDepths(q => b.Dist(q, ReadOnlySpan<int>.Empty), px, cx, cy, half, step, Z0, TMAX, relax, po);
        Rows(0, row =>
        {
            Span<int> buf = stackalloc int[512];
            for (int c = 0; c < px; c++)
            {
                int i = row * px + c;
                var ro = new Vector3(cx - half + c * step, cy + half - row * step, Z0);
                int nc = b.Cand(Beast.ToView(ro), new Vector3(0, 0, -1), TMAX, buf);
                if (nc == 0) continue;
                var cand = buf[..nc];
                float t = t0[i];
                for (int k = 0; k < 260; k++)
                {
                    float d = b.Dist(ro + t * rd, cand);
                    if (d < 0.0015f) { hit[i] = true; break; }
                    t += d * relax;
                    if (t > TMAX) break;
                }
                if (!hit[i]) continue;
                var p = ro + t * rd; Pw[i] = p;
                // the normal and the part, over every blob (the gradient may step off the ray's own)
                float e = 0.003f;
                N[i] = Renderer.Normal(q => b.Dist(q, ReadOnlySpan<int>.Empty), p, e);
                b.Eval(p, ReadOnlySpan<int>.Empty, out part[i], out int gg); grp[i] = (sbyte)gg;
            }
        });
        tm.Add("march", sw.Elapsed.TotalMilliseconds); sw.Restart();

        // ---- the cast shadow, and the occlusion
        Rows(1, row =>
        {
            Span<int> buf = stackalloc int[512];
            for (int c = 0; c < px; c++)
            {
                int i = row * px + c; if (!hit[i]) continue;
                var q0 = Pw[i] + N[i] * 0.01f;
                int nc = b.Cand(Beast.ToView(q0), Beast.ToView(b.Key), 4, buf);
                var cand = buf[..nc];
                float ts = 0.02f, shv = 1;
                if (nc > 0)
                    for (int k = 0; k < 40; k++)
                    {
                        float d = b.Dist(q0 + ts * b.Key, cand);
                        shv = MathF.Min(shv, Clamp(10 * d / ts, 0, 1));
                        ts += Clamp(d, 0.01f, 0.25f);
                        if (!(shv > 0.02f && ts < 4)) break;
                    }
                sh[i] = shv;
                float a = 1;
                for (int k = 1; k <= 5; k++) { float h = 0.06f * k; a -= (h - b.Dist(Pw[i] + N[i] * h, ReadOnlySpan<int>.Empty)) * (0.55f / k); }
                ao[i] = Clamp(a, 0, 1);
            }
        });
        tm.Add("shadow+occlusion", sw.Elapsed.TotalMilliseconds); sw.Restart();

        // ---- the paint and the light
        var sp = b.Sp; var nz = b.Nz;
        float sd = b.Seed % 97; var sdv = new Vector3(sd);
        var Hh = Nrm(b.Key + V(0, 0, 1));
        var viewer = b.HeadRot.T * new Vector3(0, 0, 1);
        var hc = new Vector3(0, 0.05f, -1);
        var gb = b.GroundBust;
        var gr = new Render { L = R.L, Y = R.Y, P = R.P };
        Rows(2, row =>
        {
            for (int c = 0; c < px; c++)
            {
                int i = row * px + c;
                float xr = cx - half + c * step, yr = cy + half - row * step;
                if (!hit[i])
                {
                    Renderer.Ground(gb, i, xr, yr, sd, hc, gr);
                    var gs = Seg.Ground;
                    if (Grounds.Handles(gb.Ground)) gs = Grounds.At(gb, xr, yr, sd, hc).k;
                    else if (gb.Ground == "nimbus" && MathF.Sqrt(Sq(xr - hc.X) + Sq(yr - hc.Y)) < 1.45f) gs = Seg.Nimbus;
                    else if (gb.Ground == "moon" && MathF.Sqrt(Sq(xr - gb.MoonX) + Sq(yr - 0.4f)) < 1.0f) gs = Seg.Moon;
                    R.GSeg[i] = gs;
                    R.Z[i] = float.NegativeInfinity;
                    continue;
                }
                Shade(b, i, Pw[i], N[i], part[i], grp[i], sh[i], ao[i], Hh, viewer, sdv, R);
                R.Z[i] = Pw[i].Z; R.Fig[i] = 1;
            }
        });

        // ---- the eyes seen: the centre of each ball's front, if the ball is what the ray meets there
        if (!b.Eyeless)
            for (int s = -1; s <= 1; s += 2)
            {
                var E = new Vector3(s * sp.EyeX, sp.EyeY, sp.EyeZ);
                var D = Vector3.Normalize(new Vector3(s * (1 - sp.EyeFwd) * 1.2f, -0.05f, sp.EyeFwd));
                var front = b.Head.ToView(E + D * sp.EyeR * 0.85f);
                var (ex, ey) = R.Pixel(front, cx, cy, half);
                int ix = (int)MathF.Round(ex), iy = (int)MathF.Round(ey);
                if (ix < 0 || iy < 0 || ix >= px || iy >= px) continue;
                // the ball's pixels near that point
                int cnt = 0; double sx = 0, sy = 0; int rr = (int)(sp.EyeR * R.PxPerUnit * 1.2f) + 2;
                for (int y = Math.Max(0, iy - rr); y <= Math.Min(px - 1, iy + rr); y++)
                    for (int x = Math.Max(0, ix - rr); x <= Math.Min(px - 1, ix + rr); x++)
                        if (R.Parts[y * px + x] == BSeg.Eye && (b.Head.ToLocal(Beast.ToView(Pw[y * px + x])).X >= 0 ? 1 : -1) == s) { cnt++; sx += x; sy += y; }
                if (cnt < 3) continue;
                float rad = MathF.Sqrt(cnt / MathF.PI);
                R.Eyes.Add(((float)(sx / cnt), (float)(sy / cnt), rad, s));
            }
        tm.Add("shading+ground", sw.Elapsed.TotalMilliseconds);
        return R;
    }

    static void Shade(Beast b, int i, Vector3 Pw, Vector3 N, byte part, int grp, float sh, float ao, Vector3 Hh, Vector3 viewer, Vector3 sdv, BeastRender R)
    {
        var sp = b.Sp; var nz = b.Nz;
        var g = grp == 0 ? b.Head : grp == 1 ? b.ManeG : b.Body;
        var v = Beast.ToView(Pw);
        var p = g.ToLocal(v);
        var nv = Beast.ToView(N); var nl = g.Rot.T * nv;
        // the grain of the pelt in the normal: strands running back from the muzzle, so the light catches hair, not plush
        if (part is BK.CoatP or BK.JawP or BK.EarP or BK.BodyP or BK.ManeP && sp.Pelt != Pelt.Scale)
        {
            bool mane = part == BK.ManeP;
            float fx = mane ? 14 : sp.Pelt == Pelt.Hide ? 9 : 30, fz = mane ? 3 : sp.Pelt == Pelt.Hide ? 9 : 5;
            float H(Vector3 q) => mane ? nz.Fbm(MathF.Atan2(q.Y - 0.2f, q.X) * fx, MathF.Sqrt(q.X * q.X + (q.Y - 0.2f) * (q.Y - 0.2f)) * fz, 2)
                                       : nz.Fbm((q.X + 0.3f * q.Y) * fx + 11, q.Z * fz + q.Y * fz * 0.5f, 2);
            const float e = 0.004f; float h0 = H(p);
            var gr = new Vector3(H(p + new Vector3(e, 0, 0)) - h0, H(p + new Vector3(0, e, 0)) - h0, H(p + new Vector3(0, 0, e)) - h0) / e;
            gr -= Vector3.Dot(gr, nl) * nl;
            float amt = (sp.Pelt == Pelt.Hide ? 0.012f : sp.Pelt == Pelt.Bristle ? 0.03f : 0.022f) * (mane ? 1.5f : 1);
            nl = Vector3.Normalize(nl - amt * gr);
            N = Beast.ToView(g.Rot * nl);
        }
        float L, Y, P, shine = 0.03f, shp = 10; byte seg = BSeg.Coat;
        if (grp == 2) seg = BSeg.Body; else if (grp == 1) seg = BSeg.Mane;
        switch (part)
        {
            case BK.Ball:
            {
                // the ball: the iris lit, the pupil dark (the glyph pass empties it and draws it again)
                var iris = b.Iris;
                L = iris.L * 0.5f; Y = iris.Y; P = iris.P; seg = BSeg.Eye; shine = 0.6f; shp = 200;
                break;
            }
            case BK.NoseP:
            {
                (L, Y, P) = BK.Nose(b); shine = 0.5f; shp = 30; seg = BSeg.Dark;
                if (sp.Nose is NoseK.Dog or NoseK.Disc)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float nx = (p.X - s * sp.NoseW * 0.42f) / (sp.NoseW * 0.22f), ny = (p.Y - (sp.MuzDrop - sp.MuzH * (sp.Nose == NoseK.Disc ? 0 : 0.3f))) / (sp.NoseW * 0.18f);
                        if (nx * nx + ny * ny < 1) L *= 0.2f;
                    }
                break;
            }
            case BK.ToothP: case BK.ToothL:
            {
                // the teeth: ivory, wet, the brightest thing in the mouth
                L = 0.95f * (0.9f + 0.2f * (nz.Fbm(p.X * 14, p.Y * 14 + p.Z * 6, 2) - 0.5f)); Y = 0.12f; P = 0.02f;
                shine = 0.6f; shp = 40; seg = BK.Old ? BSeg.Bone : part == BK.ToothP ? BSeg.Tooth : BSeg.ToothL;
                break;
            }
            case BK.HornP: case BK.BeakP:
            {
                float bone = part == BK.BeakP ? 0.32f : part == BK.ToothP ? 0.86f : 0.72f;
                L = bone * (0.85f + 0.3f * (nz.Fbm(p.X * 9, p.Y * 9 + p.Z * 5, 2) - 0.5f)); Y = part == BK.BeakP ? 0.1f : 0.3f; P = 0.03f;
                shine = 0.25f; shp = 24; seg = BSeg.Bone;
                break;
            }
            case BK.MawP: L = 0.04f; Y = 0; P = 0.55f; seg = BSeg.Dark; break;
            case BK.TongueP: L = 0.5f; Y = 0; P = 0.6f; shine = 0.4f; shp = 30; seg = BSeg.Tongue; break;
            case BK.PlateP:
            {
                float edge = BL.Smooth(0.15f, 0.6f, MathF.Abs(nl.X));
                L = 0.36f + 0.2f * edge; Y = b.Coat.KY > b.Coat.KP ? 0.6f : 0.05f; P = b.Coat.KY > b.Coat.KP ? 0.05f : 0.55f;
                seg = BSeg.Plate; break;
            }
            case BK.ManeP:
            {
                float ang = MathF.Atan2(p.Y - 0.2f, p.X), rad = MathF.Sqrt(p.X * p.X + (p.Y - 0.2f) * (p.Y - 0.2f));
                float streak = nz.Fbm(ang * 9 + 3, rad * 1.5f, 3), lk = nz.Fbm(ang * 3, rad * 3 + 5, 2);
                (float L, float Y, float P) mc = b.Mane > 0 ? b.ManeCol : (b.Coat.L * 0.8f, b.Coat.Y, b.Coat.P);
                L = mc.L * (0.55f + 0.7f * streak) * (0.8f + 0.4f * lk); Y = mc.Y; P = mc.P;
                break;
            }
            case BK.LidP:
                // the lids: the coat, darker, the skin bare at the edge
                (L, Y, P) = BK.Coat(p, nl, BK.CoatP, false, b); L *= b.Sp.Reptile ? 0.8f : 0.55f; seg = BSeg.Coat;
                break;
            default:
                (L, Y, P) = BK.Coat(p, nl, part, grp == 2, b);
                if (b.Coat.KL < b.Coat.L - 0.12f && b.Coat.Pat is Pat.Stripes or Pat.Tabby or Pat.Brindle or Pat.Rosettes or Pat.Spots or Pat.Speckle) R.Ink[i] = BK.LastInk;
                if (part == BK.FrillP) { seg = BSeg.Plate; L *= 0.7f; }
                break;
        }
        // the pelt's texture
        if (part is BK.CoatP or BK.JawP or BK.EarP or BK.BodyP or BK.FrillP)
        {
            if (sp.Pelt == Pelt.Scale)
            {
                float f = sp.ScaleF * (part == BK.BodyP ? 0.8f : 1) * (nl.Y < -0.45f ? 0.6f : 1);
                float edge = BK.TriOf(p, nl, (a, c) => { var (d1, d2, _) = nz.Voronoi(a * f + 31, c * f - 7); return BL.Smooth(0, 0.16f, d2 - d1); });
                L *= 0.55f + 0.45f * edge; shine = 0.12f; shp = 18;
            }
            else if (sp.Pelt == Pelt.Hide) L *= 0.82f + 0.2f * nz.Ridged(p.X * 6 + p.Z * 3, p.Y * 6, 3);
            else
            {
                float streak = nz.Fbm((p.X + p.Z) * 22, p.Y * 4, 2);
                L *= (sp.Pelt == Pelt.Bristle ? 0.7f : 0.82f) + (sp.Pelt == Pelt.Bristle ? 0.55f : 0.34f) * streak;
            }
            if (sp.Veins)
            {
                float vv = nz.Ridged(p.X * 3 + p.Z * 2 + 5, p.Y * 3 - p.Z, 3);
                if (vv > 0.78f) { L *= 0.75f; P = MathF.Min(1, P + 0.5f); Y *= 0.3f; }
            }
        }

        // ---- the details of the head, in its own frame
        if (grp == 0)
        {
            float z0 = b.Z0, zt = b.Zt;
            if (b.Open == 0 && part is BK.CoatP or BK.JawP)
            {
                float zc = z0 + sp.MuzLen * (sp.Reptile ? -0.12f : 0.12f);
                if (p.Z > zc && p.Z < zt + 0.15f)
                {
                    float t = (p.Z - zc) / (zt - zc);
                    float my = sp.MuzDrop + sp.MuzH * 0.76f + (sp.Reptile ? -0.12f * (1 - t) * (1 - t) : 0.04f * (1 - t));
                    float w = (sp.Reptile ? 0.03f : 0.02f) * (0.6f + 0.4f * t);
                    if (MathF.Abs(p.Y - my) < w && MathF.Abs(nl.Y) < 0.8f) { L *= 0.22f; seg = BSeg.Dark; }
                }
            }
            if (!b.Eyeless && part == BK.CoatP)
                for (int s = -1; s <= 1; s += 2)
                {
                    var q = p - new Vector3(s * sp.EyeX, sp.EyeY, sp.EyeZ);
                    float d = q.Length() / sp.EyeR;
                    if (BK.Old ? d < 1.28f : d < 1.04f) { L *= 0.3f; seg = BSeg.Dark; }
                    else if (d < 2.1f) L *= 0.7f + 0.3f * (d - 1.28f) / 0.82f;
                }
            if (!sp.Reptile && part == BK.CoatP && MathF.Abs(p.X) < 0.018f && p.Z > zt - 0.3f && p.Y > sp.MuzDrop - sp.MuzH * 0.1f && p.Y < sp.MuzDrop + sp.MuzH * 0.85f)
                L *= 0.35f;
            if (sp.Nose is NoseK.Nostrils or NoseK.Beak)
                for (int s = -1; s <= 1; s += 2)
                {
                    float nx = (p.X - s * 0.09f) / 0.045f, nzv = (p.Z - (zt - 0.06f)) / 0.05f;
                    if (nx * nx + nzv * nzv < 1 && p.Y < sp.MuzDrop) { L *= 0.2f; seg = BSeg.Dark; }
                }
            if (b.Bared && part == BK.CoatP && p.Y < sp.MuzDrop - sp.MuzH * 0.6f && p.Z > z0 + 0.1f && p.Z < zt - 0.15f)
            {
                float w = MathF.Abs(MathF.Sin((p.Z - z0) * 26 + 3 * nz.Fbm(p.X * 4, p.Z * 4, 2)));
                if (w > 0.85f) L *= 0.55f;
            }
            if (b.ScarSeg != null && part == BK.CoatP && nl.Z > 0.1f)
            {
                float d = BL.DistPoly(p.X, p.Y, b.ScarSeg);
                if (d < 0.022f) { L *= 0.45f; P = MathF.Min(1, P + 0.3f); }
                else if (d < 0.045f) { L *= 1.25f; Y *= 0.5f; P = MathF.Min(1, P + 0.2f); }
            }
        }

        // ---- the light: the sitters' key, fill and rim, the cookie over the key
        var Pk = Pw - Vector3.Dot(Pw, b.Key) * b.Key;
        float cookie = Clamp(0.85f + 0.5f * Fbm(Pk * 1.1f + sdv + new Vector3(5), 2), 0.45f, 1.2f);
        float nd = Vector3.Dot(N, b.Key);
        float ndl = Clamp((nd + 0.12f) / 1.12f, 0, 1);
        float ndf = Clamp(Vector3.Dot(N, b.Fill), 0, 1), ndr = Clamp(Vector3.Dot(N, b.Rim), 0, 1);
        float bounce = Clamp(-N.Y, 0, 1) * 0.05f * ao;
        float spec = MathF.Pow(Clamp(Vector3.Dot(N, Hh), 0, 1), shp);
        float Lv = L * (0.95f * ndl * sh * cookie + 0.13f * ndf * ao + 0.03f * ao + bounce) * (0.55f + 0.45f * ao) + shine * spec * sh * cookie;
        float rimL = 0.55f * b.RimK * MathF.Pow(ndr, 1.5f) * ao;
        Lv += rimL * 0.6f * MathF.Max(0.35f, L);
        float lit = Clamp(nd, 0, 1) * sh;
        R.L[i] = Lv;
        R.Y[i] = Y * (0.45f + 0.55f * lit);
        R.P[i] = Clamp(P * (0.75f + 0.25f * (1 - lit)) + 0.3f * (1 - lit) * (1 - Y) + rimL * 0.9f, 0, 1);
        R.Parts[i] = seg;
    }
}
