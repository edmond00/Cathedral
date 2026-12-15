#nullable disable
using Cathedral.Game.AreaArt;

namespace MindArtTool;

/// <summary>A modus mentis under trial: its hues, its field and its motif.</summary>
public sealed class Mind
{
    public string Id, Name, Persona;
    public Hue Main, Accent;
    /// <summary>The emblem's folds (6 by default; 0 leaves the field unfolded).</summary>
    public int Fold = 6;
    public Action<V> Field;
    public Action<V> Motif;
    /// <summary>A sample of what this mind might write, for the mock of the preview box. Made up.</summary>
    public string Sample;
}

/// <summary>The five frames: where the motif stands, what holds the field, what lies round it.</summary>
public static class Frames
{
    public static Art Draw(Mind m, Frame f, int w, int h)
    {
        uint seed = 2166136261u;
        foreach (char ch in m.Id) seed = (seed ^ ch) * 16777619u;   // one mind, one picture: a fixed asset
        var c = new Canvas(w, h, seed);
        var v = new V(c, f) { Main = m.Main, Accent = m.Accent };
        var grit = new Converter.Grit();

        switch (f)
        {
            case Frame.Emblem:
            {
                v.Cx = w / 2f; v.Cy = h / 2f; v.S = h * 0.30f;
                float rd = h * 0.47f, ri = rd * 0.84f;
                Void(v, 0.10f);
                v.Fold = m.Fold;
                v.Inside = (x, y) => (x - v.Cx) * (x - v.Cx) + (y - v.Cy) * (y - v.Cy) < ri * ri;
                m.Field(v);
                v.Fold = 0;
                v.BeginMotif();
                m.Motif(v);
                v.Halo(1.6f, 0.85f);
                v.Inside = (x, y) => true;
                Medallion(v, ri, rd);
                grit.GlitchBands = 1; grit.Tear = 0.15f;
                break;
            }
            case Frame.Vision:
            {
                v.Cx = w / 2f; v.Cy = h / 2f; v.S = h * 0.40f;
                v.Warp = 0.35f;
                m.Field(v);
                v.Warp = 0;
                v.Melt = 0.035f;
                v.BeginMotif();
                m.Motif(v);
                v.Halo(2.0f, 0.85f);
                grit.GlitchBands = 5; grit.Tear = 0.7f; grit.Corrupt = 0.02f;
                break;
            }
            case Frame.Lancet:
                Lancet(v, m);
                grit.GlitchBands = 1; grit.Tear = 0.1f;
                break;
            case Frame.Folio:
                Folio(v, m);
                grit.GlitchBands = 1; grit.Tear = 0.1f;
                break;
            case Frame.Shards:
                Shards(v, m);
                grit.GlitchBands = 6; grit.Tear = 0.8f; grit.Corrupt = 0.03f;
                break;
        }
        var art = Converter.Convert(c, grit, $"{m.Name} · {f}");
        return art;
    }

    /// <summary>The dark round the picture: a little dust, a little of the main hue.</summary>
    static void Void(V v, float dust)
    {
        var r = v.C.Sub("void");
        byte dark = v.Mat("void-dark", MRamps.Stars, Edge.None, 0, bg: 0.6f);
        var (ty, tp) = v.T(v.Accent, 0.35f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float n = v.N.Fbm(x * 0.08f, y * 0.08f, 3);
            p.M = dark; p.L = 0.02f + 0.06f * n; p.Y = ty; p.P = tp;
        });
        int count = (int)(v.W * v.H * dust * 0.05f);
        for (int i = 0; i < count; i++)
        {
            int x = r.I(0, v.W), y = r.I(0, v.H);
            v.C.Stamp(x, y, r.Pick('.', '·', '·', '∙', '*'), r.R(0.2f, 0.6f), ty, tp);
        }
    }

    /// <summary>The emblem's ring: a band between ri and rd, with the signs of the mind round it.</summary>
    static void Medallion(V v, float ri, float rd)
    {
        byte band = v.Mat("ring", new[] { " ", " ", "." }, Edge.None, 9, bg: 0.4f);
        byte rim = v.Mat("rim", new[] { " ", ".", "·", "o", "O" }, Edge.Contour, 10, bg: 0.9f);
        var (ty, tp) = v.T(v.Main, 0.8f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float dx = x - v.Cx, dy = y - v.Cy, r = MathF.Sqrt(dx * dx + dy * dy);
            if (r < ri - 0.6f || r > rd + 0.6f) return;
            bool edge = MathF.Abs(r - ri) < 0.55f || MathF.Abs(r - rd) < 0.55f;
            if (edge) { p.M = rim; p.L = 0.8f; p.Y = ty; p.P = tp; }
            else if (r > ri && r < rd) { p.M = band; p.L = 0.04f; p.Y = ty; p.P = tp; }
        }, v.Cx - rd - 2, v.Cy - rd - 2, v.Cx + rd + 2, v.Cy + rd + 2);
        // Signs round the ring, read as a script nobody can read: the mind's alphabet.
        var r2 = v.C.Sub("signs");
        char[] signs = { '☉', '☽', '♁', '♃', '♄', '☿', '∴', '◊', '⊕', '⊗', 'ψ', 'Ω', '∞', '♆', '♅', '⍟' };
        int n = 22;
        float rm = (ri + rd) / 2;
        var (sy, sp) = v.T(v.Main, 0.9f);
        for (int i = 0; i < n; i++)
        {
            float a = i * 2 * MathF.PI / n - MathF.PI / 2;
            int x = (int)MathF.Floor(v.Cx + rm * MathF.Cos(a)), y = (int)MathF.Floor(v.Cy + rm * MathF.Sin(a));
            v.C.Stamp(x, y, signs[r2.I(0, signs.Length)], 1f, sy, sp);
        }
    }

    // ── Lancet: a pointed window, the mind as stained glass ──

    static void Lancet(V v, Mind m)
    {
        int w = v.W, h = v.H;
        float cx = w / 2f, a = w * 0.215f, top = h * 0.03f, sill = h * 0.9f;
        float R = a * 1.9f, spring = top + MathF.Sqrt(R * R - (R - a) * (R - a));
        // > 0 inside the arch drawn `inset` cells in from its rim.
        float Arch(float x, float y, float inset)
        {
            if (y > sill - inset) return Math.Min(-0.01f, sill - inset - y);
            float side = a - inset - MathF.Abs(x - cx);
            if (y >= spring) return side;
            float dl = R - inset - V.Len(x - (cx - a + R), y - spring), dr = R - inset - V.Len(x - (cx + a - R), y - spring);
            return MathF.Min(side, MathF.Min(dl, dr));
        }
        const float jamb = 1.8f;

        // The wall: dark ashlar, lit by the glass near the window.
        byte wall = v.Mat("wall", new[] { " ", " ", ".", ":" }, Edge.None, 0, bg: 0.5f);
        var (my, mp) = v.T(v.Main, 0.7f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            int course = (int)(y / 3.2f);
            float bx = x + (course % 2) * 4.1f;
            bool joint = y - course * 3.2f < 0.35f || bx % 8.2f < 0.35f;
            float l = joint ? 0.01f : 0.05f + 0.05f * v.N.Fbm(x * 0.5f, y * 0.5f, 2);
            float near = Arch(x, y, 0);
            if (near < 0) l += 0.16f * MathF.Exp(near / 5f) * (joint ? 0.3f : 1);
            float k = near < 0 ? MathF.Exp(near / 6f) : 0;
            p.M = wall; p.L = l; p.Y = my * k; p.P = mp * k;
        });

        // The glass: the field and the motif, as they would be drawn anywhere, inside the jambs.
        v.Cx = cx; v.Cy = top + (sill - top) * 0.56f; v.S = h * 0.21f;
        v.Inside = (x, y) => Arch(x, y, jamb) > 0;
        m.Field(v);
        v.BeginMotif();
        m.Motif(v);
        v.Halo(1.6f, 0.9f);

        // The leads: the field cut into panes, each pane flattened toward its own tone and hue.
        var sums = new Dictionary<uint, (float l, int n)>();
        v.C.Paint((float x, float y, ref Px p) =>
        {
            if (!v.Inside(x, y) || p.M >= v.MotifFrom) return;
            var (_, _, id) = v.N.Voronoi(x * 0.16f, y * 0.16f);
            sums.TryGetValue(id, out var s); sums[id] = (s.l + p.L, s.n + 1);
        });
        float top2 = 0;
        foreach (var (sl0, n0) in sums.Values) top2 = MathF.Max(top2, sl0 / n0);
        byte lead = v.Mat("lead", new[] { " " }, Edge.Linear, 11, bg: 0.1f);
        var (ay, ap) = v.T(v.Accent, 0.8f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            if (!v.Inside(x, y)) return;
            bool motif = p.M >= v.MotifFrom;
            var (d1, d2, id) = v.N.Voronoi(x * 0.16f, y * 0.16f);
            bool bar = MathF.Abs((y - spring + 40) % 8.5f) < 0.3f;
            if (!motif && (d2 - d1 < 0.1f || bar)) { p.M = lead; p.L = 0.0f; return; }
            if (motif) { p.L = MathF.Min(1, p.L * 1.2f + 0.05f); return; }
            var (sl, n) = sums[id];
            float hash = ((id * 2654435761u) >> 8) / 16777216f;
            // Glass is lit from behind: every pane glows, the field's own pattern faint in it.
            float pane = 0.12f + 0.4f * MathF.Sqrt((sl / n) / MathF.Max(top2, 1e-3f)) + (hash - 0.5f) * 0.1f;
            p.L = Math.Clamp(0.3f * p.L + 0.7f * pane, 0, 1);
            if (hash < 0.3f) { p.Y = ay; p.P = ap; }
        });

        // The jambs and the sill.
        v.Inside = (x, y) => true;
        byte stone = v.Mat("jamb", MRamps.Solid, Edge.Contour, 12, bg: 0.7f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float o = Arch(x, y, 0), i = Arch(x, y, jamb);
            if (o > 0 && i <= 0) { p.M = stone; p.L = 0.2f + 0.12f * v.N.Value(x * 1.5f, y * 1.5f) + 0.1f * MathF.Max(0, (cx - x) / a); p.Y = my * 0.3f; p.P = mp * 0.3f; }
            else if (y >= sill && y < sill + 1.8f && MathF.Abs(x - cx) < a + 2.5f) { p.M = stone; p.L = 0.34f - 0.08f * (y - sill); p.Y = my * 0.4f; p.P = mp * 0.4f; }
        });
    }

    // ── Folio: a page of a palimpsest ──

    static readonly char[] Runes = "ᚠᚢᚦᚨᚱᚲᚷᚹᚺᚾᛁᛃᛇᛈᛉᛊᛏᛒᛖᛗᛚᛜᛞᛟ".ToCharArray();

    static void Folio(V v, Mind m)
    {
        int w = v.W, h = v.H;
        float x0 = w * 0.25f, x1 = w - 3, y0 = 3, y1 = h * 0.79f;

        // The vellum: dim and warm, stained, darker toward its edges.
        byte vellum = v.Mat("vellum", new[] { " ", " ", ".", "·" }, Edge.None, 0, bg: 0.7f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float ex = MathF.Min(x, w - x) / w, ey = MathF.Min(y, h - y) / h;
            float edge = Math.Clamp(MathF.Min(ex, ey) * 9, 0, 1);
            p.M = vellum; p.L = (0.06f + 0.06f * v.N.Fbm(x * 0.12f, y * 0.12f, 3)) * (0.4f + 0.6f * edge); p.Y = 0.3f; p.P = 0;
        });

        // The illumination: the field and the motif in a ruled panel.
        v.Cx = (x0 + x1) / 2; v.Cy = (y0 + y1) / 2; v.S = h * 0.235f;
        v.Inside = (x, y) => x > x0 + 1.7f && x < x1 - 1.7f && y > y0 + 1.7f && y < y1 - 1.7f;
        m.Field(v);
        v.BeginMotif();
        m.Motif(v);
        v.Halo(1.4f, 0.8f);
        v.Inside = (x, y) => true;

        byte rule = v.Mat("rule", new[] { " ", ".", "·", "o" }, Edge.Contour, 12, bg: 0.8f);
        var (ry, rp) = v.T(v.Main == Hue.Grey ? Hue.Gold : v.Main, 0.75f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float d = MathF.Min(MathF.Min(x - x0, x1 - x), MathF.Min(y - y0, y1 - y));
            if (d < -0.1f || d > 1.75f) return;
            if (d < 0.5f || (d > 1.15f && d < 1.65f)) { p.M = rule; p.L = 0.75f; p.Y = ry; p.P = rp; }
            else { p.M = rule; p.L = 0.03f; p.Y = ry; p.P = rp; }
        }, x0 - 1, y0 - 1, x1 + 1, y1 + 1);
        foreach (var (cx, cy) in new[] { (x0 + 0.5f, y0 + 0.5f), (x1 - 1, y0 + 0.5f), (x0 + 0.5f, y1 - 1), (x1 - 1, y1 - 1) })
            v.C.Stamp((int)cx, (int)cy, '◈', 1f, ry, rp);

        // The mind's own words, the newer text: a column beside the panel and lines under it.
        var words = (m.Persona + ". " + m.Sample).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int wi = 0;
        var lines = new List<(int x0, int x1, int y)>();
        for (int y = 4; y < y1; y += 2) lines.Add((3, (int)x0 - 3, y));
        for (int y = (int)y1 + 3; y < h - 2; y += 2) lines.Add((3, w - 4, y));
        var (py, pp) = v.T(Hue.Purple, 0.9f);
        int manicule = (int)((y0 + y1) / 2) & ~1;
        foreach (var (lx0, lx1, ly) in lines)
        {
            int x = lx0;
            if (ly == manicule && lx1 < x0) { v.C.Stamp(lx1 - 1, ly, '☞', 0.9f, 0, 0); continue; }
            if (ly == 4 || (ly * 7 % 11 == 3)) { v.C.Stamp(x, ly, ly == 4 ? char.ToUpper(words[0][0]) : '¶', 0.95f, py, pp); x += 2; }
            while (true)
            {
                string word = words[wi % words.Length];
                if (x + word.Length > lx1) break;
                wi++;
                for (int i = 0; i < word.Length; i++) v.C.Stamp(x + i, ly, word[i], 0.42f, 0.1f, 0);
                x += word.Length + 1;
            }
        }

        // The older text, scraped off and showing through: runes down the page, in columns, faint.
        var rr = v.C.Sub("runes");
        for (int x = 2; x < w - 2; x += 2)
        {
            int gap = rr.I(2, 6);
            for (int y = 2; y < h - 2; y++)
            {
                if (--gap == 0) { gap = rr.I(3, 8); continue; }
                int idx = y * w + x;
                if (v.C.Stamps[idx].On || !Dark(v, x, y, 0.16f)) continue;
                v.C.Stamp(x, y, Runes[rr.I(0, Runes.Length)], 0.3f + rr.R(0, 0.08f), py * 0.9f, pp * 0.9f);
            }
        }
    }

    /// <summary>Whether a cell is dark and of no motif: where a scraped text may show through.</summary>
    static bool Dark(V v, int cx, int cy, float thr)
    {
        float s = 0;
        for (int j = 0; j < Canvas.S; j++)
            for (int i = 0; i < Canvas.S; i++)
            {
                var px = v.C.Px[(cy * Canvas.S + j) * v.C.PW + cx * Canvas.S + i];
                if (px.M >= v.MotifFrom) return false;
                s += px.L;
            }
        return s / (Canvas.S * Canvas.S) < thr;
    }

    // ── Shards: the vision struck like a mirror ──

    static void Shards(V v, Mind m)
    {
        int w = v.W, h = v.H;
        float ix = w * 0.57f, iy = h * 0.43f;
        var r = v.C.Sub("shards");
        var seeds = new List<(float x, float y)>();
        float[] radii = { 2.5f, 6, 11, 18, 27, 38, 52 };
        int[] counts = { 3, 5, 7, 9, 11, 13, 15 };
        for (int k = 0; k < radii.Length; k++)
        {
            float off = r.R(0, 6.3f), step = 2 * MathF.PI / counts[k];
            for (int i = 0; i < counts[k]; i++)
            {
                float t = off + i * step + r.R(-0.35f, 0.35f) * step, rad = radii[k] * r.R(0.85f, 1.15f);
                seeds.Add((ix + MathF.Cos(t) * rad, iy + MathF.Sin(t) * rad));
            }
        }
        int n = seeds.Count, pw = v.C.PW, ph = v.C.PH;
        var near = new int[pw * ph];
        var second = new int[pw * ph];
        var gap = new float[pw * ph];
        for (int py = 0; py < ph; py++)
            for (int px = 0; px < pw; px++)
            {
                float x = (px + 0.5f) / Canvas.S, y = (py + 0.5f) / Canvas.S;
                float b1 = float.MaxValue, b2 = float.MaxValue; int i1 = 0, i2 = 0;
                for (int i = 0; i < n; i++)
                {
                    float dx = x - seeds[i].x, dy = y - seeds[i].y, d = dx * dx + dy * dy;
                    if (d < b1) { b2 = b1; i2 = i1; b1 = d; i1 = i; }
                    else if (d < b2) { b2 = d; i2 = i; }
                }
                int idx = py * pw + px;
                near[idx] = i1; second[idx] = i2;
                // Distance to the bisector between the two nearest seeds, in cells.
                var (ax, ay) = seeds[i1]; var (bx, by) = seeds[i2];
                gap[idx] = (b2 - b1) / (2 * MathF.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay)) + 1e-6f);
            }
        // Each shard knocked a little askew: turned about the impact and pushed, more the further out.
        var turn = new float[n]; var push = new (float x, float y)[n]; var bright = new float[n]; var flip = new bool[n]; var gone = new bool[n];
        for (int i = 0; i < n; i++)
        {
            float d = V.Len(seeds[i].x - ix, seeds[i].y - iy);
            turn[i] = r.R(-1, 1) * 0.05f * MathF.Min(1, d / 20);
            push[i] = (r.R(-1, 1) * (0.4f + d * 0.045f), r.R(-1, 1) * (0.4f + d * 0.045f));
            bright[i] = r.R(0.65f, 1.25f);
            flip[i] = r.F() < 0.14f;
            gone[i] = d > 34 && r.F() < 0.16f;
        }
        v.Pre = (x, y) =>
        {
            int px = Math.Clamp((int)(x * Canvas.S), 0, pw - 1), py = Math.Clamp((int)(y * Canvas.S), 0, ph - 1);
            int k = near[py * pw + px];
            float dx = x - ix, dy = y - iy, c = MathF.Cos(turn[k]), s = MathF.Sin(turn[k]);
            return (ix + dx * c - dy * s + push[k].x, iy + dx * s + dy * c + push[k].y);
        };

        Void(v, 0.05f);
        v.Cx = w / 2f; v.Cy = h / 2f; v.S = h * 0.40f;
        v.Warp = 0.15f;
        m.Field(v);
        v.Warp = 0;
        v.Melt = 0.015f;
        v.BeginMotif();
        m.Motif(v);
        v.Halo(1.8f, 0.85f);
        v.Pre = null;

        // The cracks, dark, with a glint on the edge of the outer shard; a shard that fell is black.
        byte crack = v.Mat("crack", new[] { " " }, Edge.Linear, 13, bg: 0.1f);
        byte hole = v.Mat("fallen", new[] { " " }, Edge.None, 0, bg: 0f);
        var (fy, fp) = v.T(v.Accent, 0.9f);
        for (int idx = 0; idx < pw * ph; idx++)
        {
            ref var p = ref v.C.Px[idx];
            int k = near[idx], k2 = second[idx];
            if (gone[k]) { p.M = hole; p.L = 0; continue; }
            float g = gap[idx];
            // The crack itself catches the light; the outer shard's lip beside it is in shadow.
            if (g < 0.16f) { p.M = crack; p.L = 0.85f; p.Y = 0; p.P = 0; continue; }
            bool outer = V.Len(seeds[k].x - ix, seeds[k].y - iy) > V.Len(seeds[k2].x - ix, seeds[k2].y - iy);
            if (g < 0.6f && outer && !gone[k2]) { p.L *= 0.2f; continue; }
            p.L = MathF.Min(1, p.L * bright[k]);
            if (flip[k]) { float t = p.Y + p.P > 0 ? 1 : 0.5f; p.Y = fy * t; p.P = fp * t; }
        }
    }
}
