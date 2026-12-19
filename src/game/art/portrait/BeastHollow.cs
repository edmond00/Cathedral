#nullable disable
// The hollow look for a beast: the sitters' readability levers and pushed film, then each part cut in its own glyphs —
// fur stroked along its lie, a mane in locks, bristle in spikes, hide creased, scale in a lattice of rings or, on the armoured
// reptiles, of lozenges — the eyes emptied and drawn again as a pupil of the beast's kind in an iris of its colour, the fur
// running on past the silhouette, the whiskers, a glint.
using System.Diagnostics;
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.PortraitArt.Bestiary;

static class BeastHollow
{
    const int N = Cut.Cells, C = Cut.C, OUT = N * C;

    static readonly Dictionary<string, string> Ramp = new()
    {
        ["nimbus"] = " ·:*✶✦", ["ground"] = " ", ["glow"] = " ·*✶✦", ["pattern"] = " ·.:+", ["stone"] = " .:;=#▒", ["sky"] = " ", ["moon"] = " .·:;=≡",
    };

    static string GroundPart(Seg s) => s switch
    {
        Seg.Nimbus or Seg.Corona => "nimbus", Seg.Pattern => "pattern", Seg.Stone => "stone", Seg.Sky => "sky", Seg.Star => "glow", Seg.Moon => "moon", _ => "ground",
    };

    static string Part(byte s) => s switch
    {
        BSeg.Coat => "coat", BSeg.Body => "body", BSeg.Mane => "mane", BSeg.Eye => "eye", BSeg.Dark => "dark", BSeg.Bone => "bone",
        BSeg.Tongue => "tongue", BSeg.Plate => "plate", BSeg.Tooth => "tooth", BSeg.ToothL => "toothl", _ => null,
    };

    static bool Fig(string p) => p is "coat" or "body" or "mane" or "eye" or "dark" or "bone" or "tongue" or "plate" or "tooth" or "toothl";

    static float Quantile(List<float> v, float q) { if (v.Count == 0) return 0; v.Sort(); return v[(int)(q * (v.Count - 1))]; }

    public static Art Make(Beast b, BeastRender r, Glyphs G, ParallelOptions po, Timings tm)
    {
        var sw = Stopwatch.StartNew();
        int px = r.Px, n = px * px; float k = px / 640f;
        if (px != OUT) throw new ArgumentException("the beast is cut at 640 px");
        var sp = b.Sp;
        var L = Film.Expose(r.L, r.Fig);
        var Y = (float[])r.Y.Clone(); var P = (float[])r.P.Clone();
        int K(float v) => Math.Max(1, (int)MathF.Round(v * k));

        // ---- the head brought up to a working light, the body a little less: the head is the portrait
        var head = new float[n];
        for (int i = 0; i < n; i++) head[i] = r.Parts[i] is BSeg.Coat or BSeg.Mane or BSeg.Eye or BSeg.Dark or BSeg.Bone or BSeg.Tongue or BSeg.Tooth or BSeg.ToothL ? 1 : 0;
        var focal = Film.Box(head, px, px, K(6));
        {
            var hv = new List<float>(); var bv = new List<float>();
            for (int i = 0; i < n; i++) { if (r.Parts[i] == BSeg.Coat) hv.Add(L[i]); else if (r.Parts[i] == BSeg.Body) bv.Add(L[i]); }
            float coatK = Math.Clamp(0.55f + 0.6f * b.Coat.L, 0.6f, 1.15f);      // a black coat stays dark, a white one pale
            float gf = Math.Clamp(0.46f * coatK / MathF.Max(Quantile(hv, 0.75f), 0.02f), 1, 2.4f);
            float gb = Math.Clamp(0.36f * coatK / MathF.Max(Quantile(bv, 0.75f), 0.02f), 1, 1.8f);
            for (int i = 0; i < n; i++)
                if (r.Fig[i] != 0) L[i] *= 1 + (gf - 1) * focal[i] + (gb - 1) * (1 - focal[i]);
        }
        // ---- the ground falls away round the silhouette and stays behind
        {
            var fig = new float[n];
            for (int i = 0; i < n; i++) fig[i] = r.Fig[i] != 0 ? 1 : 0;
            var near = Film.Box(fig, px, px, K(9));
            for (int i = 0; i < n; i++) if (fig[i] == 0) L[i] *= (1 - 0.8f * Math.Clamp(near[i] * 2.2f, 0, 1)) * 0.62f;
        }
        // ---- the coat's markings kept dark through the dodge: stripes, rosettes and spots are the beast's name
        for (int i = 0; i < n; i++) if (r.Ink[i] > 0) L[i] *= 1 - 0.7f * r.Ink[i];
        // ---- the body sinks toward the foot of the picture, so the head stays the brightest thing in it
        for (int i = 0; i < n; i++)
            if (r.Parts[i] == BSeg.Body)
            {
                float down = Math.Clamp((i / px - 0.55f * px) / (0.45f * px), 0, 1);
                L[i] *= 1 - 0.55f * down;
            }
        // ---- the shadows opened a little
        for (int i = 0; i < n; i++) if (r.Fig[i] != 0) L[i] = MathF.Pow(Math.Clamp(L[i], 0, 1.5f), 0.9f) + 0.03f;
        // ---- the eyes emptied, a little beyond the ball; a light in each, in the iris's colour, for the film to bloom
        var eye = new float[n];
        for (int i = 0; i < n; i++) eye[i] = r.Parts[i] == BSeg.Eye ? 1 : 0;
        eye = Film.Box(eye, px, px, K(3));
        for (int i = 0; i < n; i++) if (eye[i] > 0.03f) L[i] = 0;
        var iris = b.Iris;
        foreach (var (x0, y0, er, side) in r.Eyes)
        {
            bool milky = b.Milky == 2 || b.Milky == side;
            float gr = MathF.Max(5 * k, er * 0.7f), amp = b.Glowing ? 2.2f : milky ? 0.7f : 1.3f;
            for (int y = Math.Max(0, (int)(y0 - 4 * gr)); y < Math.Min(px, (int)(y0 + 4 * gr) + 1); y++)
                for (int x = Math.Max(0, (int)(x0 - 4 * gr)); x < Math.Min(px, (int)(x0 + 4 * gr) + 1); x++)
                {
                    float a = MathF.Exp(-((x - x0) * (x - x0) + (y - y0) * (y - y0)) / (2 * gr * gr));
                    int i = y * px + x;
                    L[i] += amp * a;
                    if (!milky) { Y[i] += (iris.Y - Y[i]) * a; P[i] += (iris.P - P[i]) * a; }
                }
        }
        // ---- the teeth lit from within a little, for the film to catch
        for (int i = 0; i < n; i++) if (r.Parts[i] is BSeg.Tooth or BSeg.ToothL) { L[i] = MathF.Max(L[i], 0.7f) * 1.35f; Y[i] = 0.1f; P[i] = 0.02f; }
        tm.Add("layers", sw.Elapsed.TotalMilliseconds); sw.Restart();

        Film.Push3(L, Y, P, OUT, OUT, new Rng((ulong)b.Seed * 1_000_003UL + (ulong)b.Kind * 7919UL + 420UL), calm: focal);
        tm.Add("film", sw.Elapsed.TotalMilliseconds); sw.Restart();

        var (g, fg, bg) = Cut.Fit(L, OUT, G, po: po);
        var ch = new char[N * N];
        for (int i = 0; i < ch.Length; i++) ch[i] = G.Chars[g[i]];
        // ---- each cell's part
        var part = new string[N * N];
        Parallel.For(0, N, po, cy =>
        {
            var count = new int[16]; var gcount = new int[32];
            for (int cx = 0; cx < N; cx++)
            {
                Array.Clear(count); Array.Clear(gcount);
                for (int y = 0; y < C; y++)
                    for (int x = 0; x < C; x++)
                    {
                        int i = (cy * C + y) * px + cx * C + x;
                        count[r.Parts[i]]++;
                        if (r.Fig[i] == 0) gcount[(int)r.GSeg[i]]++;
                    }
                int fig = 0; for (int j = 1; j < count.Length; j++) fig += count[j];
                if (fig * 2 >= C * C)
                {
                    int best = 1; for (int j = 2; j < count.Length; j++) if (count[j] > count[best]) best = j;
                    part[cy * N + cx] = Part((byte)best);
                }
                else
                {
                    int best = 0; for (int j = 1; j < gcount.Length; j++) if (gcount[j] > gcount[best]) best = j;
                    part[cy * N + cx] = GroundPart((Seg)best);
                }
            }
        });
        // ---- the flow: the structure tensor of the light
        var Lb = Film.Box(L, OUT, OUT, 1);
        var gxx = new float[OUT * OUT]; var gyy = new float[OUT * OUT]; var gxy = new float[OUT * OUT];
        Parallel.For(0, OUT, po, y =>
        {
            for (int x = 0; x < OUT; x++)
            {
                int i = y * OUT + x;
                float gx = x == 0 ? Lb[i + 1] - Lb[i] : x == OUT - 1 ? Lb[i] - Lb[i - 1] : (Lb[i + 1] - Lb[i - 1]) / 2;
                float gy = y == 0 ? Lb[i + OUT] - Lb[i] : y == OUT - 1 ? Lb[i] - Lb[i - OUT] : (Lb[i + OUT] - Lb[i - OUT]) / 2;
                gxx[i] = gx * gx; gyy[i] = gy * gy; gxy[i] = gx * gy;
            }
        });
        var Jxx = Cut.CellMean(Film.Box(gxx, OUT, OUT, 4), OUT); var Jyy = Cut.CellMean(Film.Box(gyy, OUT, OUT, 4), OUT); var Jxy = Cut.CellMean(Film.Box(gxy, OUT, OUT, 4), OUT);
        var mean = Cut.CellMean(L, OUT);
        var inkC = Cut.CellMean(r.Ink, OUT);
        // the lie of the fur, from the head outward: a stroke where the light has no grain of its own
        var hcV = b.Head.ToView(new System.Numerics.Vector3(0, sp.MuzDrop, b.Zt));
        var (hcx, hcy) = r.Pixel(hcV, b.FrameX, b.FrameY, b.FrameHalf);
        bool armour = sp.Osteo || sp.Scutes;

        // ---- inside a part: its texture
        for (int i = 0; i < N * N; i++)
        {
            string p = part[i];
            if (p is null or "eye") continue;
            int cy = i / N, cx = i % N; bool inner = true;
            if (false)
                for (int dy = -1; dy <= 1 && inner; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int yy = Math.Clamp(cy + dy, 0, N - 1), xx = Math.Clamp(cx + dx, 0, N - 1);
                        if (part[yy * N + xx] != p) { inner = false; break; }
                    }
            if (!inner) continue;
            float m = mean[i]; char c;
            float bay = new[,] { { 0, 2 }, { 3, 1 } }[cy % 2, cx % 2] / 4f + 0.125f;
            float coh = MathF.Sqrt((Jxx[i] - Jyy[i]) * (Jxx[i] - Jyy[i]) + 4 * Jxy[i] * Jxy[i]) / (Jxx[i] + Jyy[i] + 1e-9f);
            float phi = 0.5f * MathF.Atan2(2 * Jxy[i], Jxx[i] - Jyy[i]);
            float th = ((phi * 180 / MathF.PI + 90) % 180 + 180) % 180;
            char Stroke(float t) => t < 22 || t >= 158 ? '-' : t < 68 ? '/' : t < 112 ? '|' : '\\';
            float Out()
            {
                // the angle, on the picture, of the line from the head's centre: fur lies away from the muzzle
                float ax = cx * C + 4 - hcx, ay = (cy * C + 4 - hcy) * 0.8f;
                float a = MathF.Atan2(-ay, ax) * 180 / MathF.PI;
                return ((a % 180) + 180) % 180;
            }
            if (Ramp.TryGetValue(p, out var rp))
            {
                if (rp == " ") c = m > 0.18f ? " .·:"[Math.Min(3, (int)(m * 5))] : ' ';
                else c = rp[Math.Min(rp.Length - 1, (int)(MathF.Sqrt(Math.Clamp(m, 0, 1)) * (rp.Length - 1) + bay))];
            }
            else if (p == "dark") c = " .,:"[Math.Min(3, (int)(m * 8))];
            else if (p == "bone")
            {
                // horn, tusk and tooth: pale and upright
                const string rr = " ·':;!|I";
                c = rr[Math.Min(rr.Length - 1, (int)(MathF.Sqrt(Math.Clamp(m, 0, 1)) * (rr.Length - 1) + bay))];
            }
            else if (p is "tooth" or "toothl")
            {
                // a fang: its body upright, its tip a point, down from the upper jaw and up from the lower
                bool up = p == "toothl";
                int nb = up ? i - N : i + N;                            // the cell toward the tip
                bool tip = nb < 0 || nb >= N * N || part[nb] != p;
                c = tip ? (up ? '▲' : '▼') : '|';
                if (!tip && (cx > 0 && part[i - 1] == p) && (cx < N - 1 && part[i + 1] == p)) c = up ? 'A' : 'V';
            }
            else if (p == "tongue") c = " ·~≈"[Math.Min(3, (int)(MathF.Sqrt(Math.Clamp(m, 0, 1)) * 3 + bay))];
            else if (m < 0.05f) c = ' ';
            else if (p == "mane")
            {
                // locks: a sway down them, a tilde across
                bool level = th < 22 || th >= 158, fall = th >= 68 && th < 112;
                if (coh < 0.3f) th = Out();
                c = level ? '~' : fall ? ((cy + (cx % 4 < 2 ? 0 : 1)) % 2 == 0 ? '(' : ')') : th < 68 ? (cy % 2 == 0 ? '/' : ')') : (cy % 2 == 0 ? '\\' : '(');
                if (m > 0.55f && (cx + cy) % 5 == 0) c = '≈';
            }
            else if (p == "plate")
            {
                // a frill or a back plate: the lattice of the scales, opened out
                bool on = ((cx + (cy % 2)) % 2) == 0;
                string rr = on ? " ·∘○◎" : " .··:";
                c = rr[Math.Min(rr.Length - 1, (int)(MathF.Sqrt(Math.Clamp(m, 0, 1)) * (rr.Length - 1) + bay * 0.6f))];
            }
            else switch (sp.Pelt)
            {
                case Pelt.Scale:
                {
                    // a lattice, each row offset by half: rings on a lizard, lozenges on the armoured
                    bool on = ((cx + (cy % 2)) % 2) == 0;
                    string rr = armour ? (on ? " ·◇◇◈◆" : " ·.:·∙") : (on ? " ·∘○○◎" : " .·∙··");
                    c = rr[Math.Min(rr.Length - 1, (int)(MathF.Sqrt(Math.Clamp(m, 0, 1)) * (rr.Length - 1) + bay * 0.6f))];
                    break;
                }
                case Pelt.Hide:
                {
                    const string rr = " .,:;~=≈";
                    c = rr[Math.Min(rr.Length - 1, (int)(MathF.Sqrt(Math.Clamp(m, 0, 1)) * (rr.Length - 1) + bay))];
                    uint h = (uint)(i * 2654435761u + (uint)b.Seed * 40503u);
                    if (coh > 0.45f && m > 0.1f && (h >> 8) % 100 < 45) c = th < 25 || th >= 155 ? '~' : th < 70 ? '/' : th < 110 ? '(' : '\\';
                    break;
                }
                case Pelt.Bristle:
                {
                    const string rr = " ',!i|l1I";
                    c = rr[Math.Min(rr.Length - 1, (int)(MathF.Sqrt(Math.Clamp(m, 0, 1)) * (rr.Length - 1) + bay))];
                    if (coh > 0.5f && m > 0.15f) c = Stroke(th) == '-' ? '~' : Stroke(th);
                    break;
                }
                default:
                {
                    // fur: the strand along the grain the light gives, where it gives one; else lying away from the head
                    bool longFur = sp.FurLen >= 4 || p == "body";
                    const string rr = " .,:;+*%";
                    c = rr[Math.Min(rr.Length - 1, (int)(MathF.Sqrt(Math.Clamp(m, 0, 1)) * (rr.Length - 1) + bay))];
                    uint h = (uint)(i * 2654435761u + (uint)b.Seed * 40503u); float u = ((h >> 8) % 1000) / 1000f;
                    if (m > 0.1f && (coh > 0.65f || (longFur && u < 0.33f)))
                    {
                        float t = coh > 0.55f ? th : p == "body" ? 90 + 25 * MathF.Sin(cx * 0.7f) : Out();
                        c = Stroke(t);
                    }
                    break;
                }
            }
            // a marking: a gap in the coat, one dim mark across it
            bool mark = inkC[i] > 0.32f && p is "coat" or "body";
            if (mark) c = inkC[i] > 0.7f ? ' ' : (cx + cy) % 2 == 0 ? '.' : ',';
            ch[i] = c;
            if (c == ' ') { fg[i] = bg[i] = mark ? 0 : 0.08f * m; continue; }
            fg[i] = MathF.Min(1, 0.25f + m / MathF.Max(G.InkOf.GetValueOrDefault(c, 0.2f), 0.08f) * 0.35f); bg[i] = 0.06f * m;
            if (mark) { fg[i] = MathF.Min(fg[i], 0.3f); bg[i] = 0; }
            if (p is "tooth" or "toothl") { fg[i] = 1; bg[i] = 0.18f; }
        }
        // ---- a ground of the cell's own light under its character; the silhouette's cells lit a little
        var figc = new bool[N * N];
        for (int i = 0; i < N * N; i++) figc[i] = Fig(part[i]);
        for (int i = 0; i < N * N; i++)
        {
            if (!figc[i] || part[i] is "eye" or "dark" or "tooth" or "toothl") continue;
            if (inkC[i] > 0.32f && part[i] is "coat" or "body") continue;
            float m = mean[i];
            bg[i] = MathF.Max(bg[i], 0.22f * MathF.Pow(Math.Clamp(m, 0, 1), 1.1f));
            fg[i] = MathF.Max(fg[i], bg[i] + 0.22f);
            int cy = i / N, cx = i % N, out_ = 0;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int yy = cy + dy, xx = cx + dx;
                    if (yy < 0 || yy >= N || xx < 0 || xx >= N || !figc[yy * N + xx]) out_++;
                }
            if (out_ >= 2) { fg[i] = MathF.Max(fg[i], 0.5f) + 0.12f; if (ch[i] == ' ') ch[i] = '·'; }
        }
        for (int i = 0; i < N * N; i++)
            if (part[i] == "dark") { fg[i] = MathF.Min(fg[i], 0.3f); bg[i] = 0; }
        for (int i = 0; i < fg.Length; i++) { fg[i] = Math.Clamp(fg[i], 0, 1) * 0.86f; bg[i] = Math.Clamp(bg[i], 0, 1) * 0.86f; }
        var Yc = Cut.CellMean(Y, OUT); var Pc = Cut.CellMean(P, OUT);
        for (int i = 0; i < N * N; i++) if (part[i] is "tooth" or "toothl") { fg[i] = 1; bg[i] = 0.36f; Yc[i] = 0.25f; Pc[i] = 0.02f; }

        // ---- the fur past the silhouette: a stroke pointing away from the body, fainter further out
        bool furry = sp.Pelt is Pelt.Fur or Pelt.Bristle;
        var rnd = new Rng((ulong)b.Seed * 77UL + (ulong)b.Kind);
        var ch0 = (char[])ch.Clone(); var fg0 = (float[])fg.Clone();
        for (int pass = 0; pass < 2; pass++)
        {
            var src = (string[])part.Clone();
            for (int i = 0; i < N * N; i++)
            {
                if (Fig(src[i]) || src[i] == "moon") continue;
                int cy = i / N, cx = i % N; float sx = 0, sy = 0; int cnt = 0, from = -1;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int yy = cy + dy, xx = cx + dx;
                        if (yy < 0 || yy >= N || xx < 0 || xx >= N) continue;
                        string q = src[yy * N + xx];
                        bool hairy = q == "mane" || (furry && q is "coat" or "body") || (pass == 1 && q == "fringe");
                        if (!hairy) continue;
                        sx += dx; sy += dy; cnt++; from = yy * N + xx;
                    }
                if (cnt == 0) continue;
                bool maneEdge = src[from] == "mane";
                float odds = pass == 0 ? Math.Clamp(sp.FurLen / 6f, 0.2f, 0.85f) * (maneEdge ? 1.3f : 1) : (maneEdge || sp.FurLen >= 5 ? 0.45f : 0.12f);
                if (rnd.Random() > odds) continue;
                float ox = -sx, oy = -sy;     // away from the body
                float a = MathF.Atan2(-oy, ox) * 180 / MathF.PI; a = ((a % 180) + 180) % 180;
                char c = a < 22 || a >= 158 ? '-' : a < 68 ? '/' : a < 112 ? '|' : '\\';
                if (pass == 1 || rnd.Random() < 0.2f) c = c == '|' ? '\'' : c == '-' ? '·' : c;
                ch[i] = c; fg[i] = MathF.Max(0.22f, fg0[from] * (pass == 0 ? 0.6f : 0.42f)); bg[i] = 0;
                Yc[i] = Yc[from]; Pc[i] = Pc[from];
                part[i] = "fringe";
            }
        }

        // ---- the whiskers
        if (sp.Whiskers)
        {
            float zt = b.Zt;
            var tipV = b.Head.ToView(new System.Numerics.Vector3(0, sp.MuzDrop, zt));
            var (tx, _) = r.Pixel(tipV, b.FrameX, b.FrameY, b.FrameHalf);
            var wr = new Rng((ulong)b.Seed * 131UL + (ulong)b.Kind);
            for (int s = -1; s <= 1; s += 2)
            {
                var pad = new System.Numerics.Vector3(s * sp.MuzW * 0.7f * sp.Taper, sp.MuzDrop + sp.MuzH * 0.15f, zt - 0.15f);
                var v = b.Head.ToView(pad);
                var (pxx, pyy) = r.Pixel(v, b.FrameX, b.FrameY, b.FrameHalf);
                int ix = (int)pxx, iy = (int)pyy;
                if (ix < 0 || iy < 0 || ix >= px || iy >= px || MathF.Abs(r.Z[iy * px + ix] - v.Z) > 0.12f) continue;
                float dir = MathF.Abs(pxx - tx) < 4 ? s : MathF.Sign(pxx - tx);
                float wcx = pxx / C, wcy = pyy / C;
                int count = wr.Integers(3, 6);
                for (int w = 0; w < count; w++)
                {
                    float ang = -0.35f + 0.6f * w / MathF.Max(1, count - 1) + (float)wr.Uniform(-0.08, 0.08);
                    float len = (float)wr.Uniform(7, 12) * b.Scale / 22f;
                    for (float t = 1; t < len; t += 0.7f)
                    {
                        float droop = 0.012f * t * t;
                        int x = (int)(wcx + dir * MathF.Cos(ang) * t), y = (int)(wcy + MathF.Sin(ang) * t + droop);
                        if (x < 0 || y < 0 || x >= N || y >= N) break;
                        float slope = (MathF.Sin(ang) + 0.024f * t) / MathF.Cos(ang) * dir;
                        char c = MathF.Abs(slope) < 0.35f ? '-' : slope > 0 ? '\\' : '/';
                        if (t > len - 1.2f) c = '·';
                        int j = y * N + x;
                        ch[j] = c; fg[j] = 0.6f - 0.28f * t / len; bg[j] = MathF.Min(bg[j], 0.05f); Yc[j] = 0.05f; Pc[j] = 0.05f;
                    }
                }
            }
        }

        // ---- the eyes drawn again: the iris in its colour, the pupil of the kind, the dark round them, a glint
        float irisFg = b.Glowing ? 1 : 0.92f, irisBg = b.Glowing ? 0.5f : 0.34f;
        // how much of each cell is the ball, so the lids cut the eye drawn again as they cut the eye sculpted
        var eyeFrac = new float[N * N];
        for (int y = 0; y < OUT; y++) for (int x = 0; x < OUT; x++) if (r.Parts[y * OUT + x] == BSeg.Eye) eyeFrac[(y / C) * N + x / C] += 1f / (C * C);
        bool Seen(int x, int y) => BK.Old || (x >= 0 && y >= 0 && x < N && y < N && eyeFrac[y * N + x] > 0.12f);
        bool NearSeen(int x, int y) { for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (Seen(x + dx, y + dy)) return true; return false; }
        foreach (var (x0, y0, er, side) in r.Eyes)
        {
            bool milky = b.Milky == 2 || b.Milky == side;
            float ecx = x0 / C, ecy = y0 / C, rc = (BK.Old ? er : MathF.Max(er, sp.EyeR * r.PxPerUnit * 0.95f)) / C;
            int pcx = (int)ecx, pcy = (int)ecy;
            void Set(int x, int y, char c, float f, float bgv, float yy, float pp)
            {
                if (x < 0 || y < 0 || x >= N || y >= N) return;
                int j = y * N + x; ch[j] = c; fg[j] = f; bg[j] = bgv; Yc[j] = yy; Pc[j] = pp;
            }
            if (rc < 1.1f)
            {
                char c = milky ? '◌' : sp.Pupil == PupilK.Round ? '●' : '◍';
                if (milky) Set(pcx, pcy, c, 0.8f, 0.25f, 0, 0.12f);
                else Set(pcx, pcy, c, irisFg, irisBg, iris.Y, iris.P);
                continue;
            }
            int R0 = (int)MathF.Ceiling(rc + 1);
            for (int y = pcy - R0; y <= pcy + R0; y++)
                for (int x = pcx - R0; x <= pcx + R0; x++)
                {
                    float dx = x + 0.5f - ecx, dy = y + 0.5f - ecy, d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d > rc + 0.6f) continue;
                    if (!Seen(x, y)) { if (NearSeen(x, y) && d <= rc + 0.2f) Set(x, y, ' ', 0, 0, 0, 0.1f); continue; }   // the lid's dark edge
                    if (d > rc * 0.95f) { Set(x, y, ' ', 0, 0, 0, 0.1f); continue; }     // the dark round the ball
                    if (milky) { Set(x, y, d < rc * 0.5f ? '◌' : '░', 0.75f, 0.22f, 0, 0.12f); continue; }
                    bool pupil = sp.Pupil switch
                    {
                        PupilK.Slit => MathF.Abs(dx) < 0.5f && MathF.Abs(dy) < rc * 0.9f,
                        PupilK.Pin => MathF.Abs(dx) < 0.5f && MathF.Abs(dy) < rc * 0.75f,
                        _ => d < rc * (b.Staring ? 0.3f : 0.5f),
                    };
                    if (pupil && !b.Glowing) { Set(x, y, ' ', 0, 0.02f, 0, 0.1f); continue; }
                    // the iris; beside a slit, half cells so the slit stands thin between them
                    char c = d > rc * 0.75f ? '·' : ':';
                    Set(x, y, c, irisFg, (b.Glowing ? 0.75f : 0.58f) * (d > rc * 0.75f ? 0.8f : 1), iris.Y, iris.P);
                }
            if (!milky)
            {
                int gx = (int)(ecx - b.Side * 0.4f * rc), gy = (int)(ecy - 0.4f * rc);
                Set(gx, gy, '•', 1, 0.3f, 0, 0);
            }
        }
        if (b.Eyeless)
            for (int s = -1; s <= 1; s += 2)
            {
                var v = b.Head.ToView(new System.Numerics.Vector3(s * sp.EyeX, sp.EyeY, sp.EyeZ + sp.EyeR));
                var (ex, ey) = r.Pixel(v, b.FrameX, b.FrameY, b.FrameHalf);
                int ix = (int)ex, iy = (int)ey;
                if (ix < 0 || iy < 0 || ix >= px || iy >= px || MathF.Abs(r.Z[iy * px + ix] - v.Z) > 0.1f) continue;
                int j = (iy / C) * N + ix / C; ch[j] = '‿'; fg[j] = 0.5f; bg[j] = 0.04f; Yc[j] = 0; Pc[j] = 0.5f;
            }
        tm.Add("cut", sw.Elapsed.TotalMilliseconds);
        return Cut.ToArt(b.Label, ch, fg, bg, Yc, Pc);
    }
}
