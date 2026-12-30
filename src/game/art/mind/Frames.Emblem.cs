#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

public static partial class Frames
{
    // ── Emblem: a badge, a seal, a coin, a shield ──
    //
    // The outline is a signed distance (cells, > 0 inside) about the emblem's centre, so one rim, one
    // legend and one ring of signs follow any of the six shapes. What the mind's id picks, in this
    // order and always all of it (so forcing the shape keeps the rest): the shape, the rim, the ground
    // round it, and how a shield's field is divided.

    static string Emblem(V v, MindRecipe m, int look)
    {
        int w = v.W, h = v.H;
        var k = v.C.Sub("emblem-look");
        int pick = k.I(0, 6);
        var shape = look >= 0 ? (EmblemShape)(look % 6) : m.Emblem ?? (EmblemShape)pick;
        int rim = k.I(0, 4);      // 0 rope, 1 beads, 2 legend, 3 signs
        int ground = k.I(0, 4);   // 0 dust, 1 diaper, 2 glory, 3 dark
        int party = k.I(0, 4);    // 0 plain, 1 per pale, 2 per bend, 3 quarterly: shields and lozenges only
        int rays = 20 + 4 * k.I(0, 4);

        float cx = w / 2f, cy = shape == EmblemShape.Shield ? h * 0.43f : h / 2f;
        float H = h * 0.47f;
        Func<float, float, float> sd;
        float S;
        switch (shape)
        {
            case EmblemShape.Vesica:
            {
                // A pointed oval, as church and guild seals were: two discs, intersected.
                float hh = H, ww = h * 0.33f, R = (ww + hh * hh / ww) / 2, o = R - ww;
                sd = (x, y) => MathF.Min(R - V.Len(x + o, y), R - V.Len(x - o, y));
                S = h * 0.25f;
                break;
            }
            case EmblemShape.Shield:
            {
                // A heater shield: flat top, straight sides, two arcs meeting at the point.
                float top = -h * 0.40f, point = h * 0.43f, ww = h * 0.38f;
                float sp = top + (point - top) * 0.42f, d = point - sp, R = (ww * ww + d * d) / (2 * ww);
                sd = (x, y) =>
                {
                    float ax = MathF.Abs(x), s = MathF.Min(ww - ax, y - top);
                    if (y > sp) s = MathF.Min(s, R - V.Len(ax - (ww - R), y - sp));
                    return s;
                };
                S = h * 0.27f;
                break;
            }
            case EmblemShape.Lozenge:
            {
                float a = h * 0.42f, b = H, n = a * b / MathF.Sqrt(a * a + b * b);
                sd = (x, y) => (1 - MathF.Abs(x) / a - MathF.Abs(y) / b) * n;
                S = h * 0.25f;
                break;
            }
            case EmblemShape.Quatrefoil:
            {
                float c = h * 0.235f, rf = h * 0.235f;
                sd = (x, y) => MathF.Max(MathF.Max(MathF.Max(rf - V.Len(x - c, y), rf - V.Len(x + c, y)),
                                                   MathF.Max(rf - V.Len(x, y - c), rf - V.Len(x, y + c))),
                                         c - MathF.Max(MathF.Abs(x), MathF.Abs(y)));
                S = h * 0.29f;
                break;
            }
            case EmblemShape.Octagon:
            {
                float ap = H * 0.97f, d = MathF.Sqrt(0.5f);
                // The farthest of the eight sides: flat top and sides, and the four diagonals.
                sd = (x, y) => ap - MathF.Max(MathF.Max(MathF.Abs(x), MathF.Abs(y)), (MathF.Abs(x) + MathF.Abs(y)) * d);
                S = h * 0.30f;
                break;
            }
            default:
                sd = (x, y) => H - V.Len(x, y);
                S = h * 0.30f;
                break;
        }
        float bw = rim switch { 0 => 2.6f, 1 => 3.0f, _ => 3.6f };
        float Sd(float x, float y) => sd(x - cx, y - cy);

        // The ground round the emblem.
        Void(v, ground == 0 ? 0.10f : 0);
        var (gy, gp) = v.T(v.Main, 0.55f);
        if (ground == 1)
        {
            // A diaper: a lozenge trellis with a knot at each crossing, as behind a figure in a seal.
            byte diaper = v.Mat("diaper", new[] { " ", ".", "·", ":", "+" }, Edge.None, 1, bg: 0.4f);
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float s = Sd(x, y);
                if (s > 0) return;
                float a = (x + y) / 6f, b = (x - y) / 6f;
                float da = MathF.Abs(a - MathF.Round(a)), db = MathF.Abs(b - MathF.Round(b));
                float l = (da < 0.05f && db < 0.05f) ? 0.34f : (da < 0.035f || db < 0.035f) ? 0.1f : 0.02f;
                l *= Math.Clamp(-s / 3f, 0, 1);
                p.M = diaper; p.L = l; p.Y = gy; p.P = gp;
            });
        }
        else if (ground == 2)
        {
            // A glory: rays from behind the emblem, fading outward.
            byte glory = v.Mat("glory", MRamps.Rays, Edge.None, 1, bg: 0.6f);
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float s = Sd(x, y);
                if (s > 0) return;
                float t = MathF.Atan2(y - cy, x - cx);
                float ray = MathF.Pow(0.5f + 0.5f * MathF.Cos(t * rays), 6);
                p.M = glory; p.L = 0.02f + 0.42f * ray * MathF.Exp(s / 16f) * Math.Clamp(-s / 1.5f, 0, 1); p.Y = gy; p.P = gp;
            });
        }

        // The field and the motif, inside the rim.
        v.Cx = cx; v.Cy = shape == EmblemShape.Shield ? cy - h * 0.03f : cy; v.S = S;
        v.Fold = shape == EmblemShape.Shield ? 0 : m.Fold;
        v.Mirror = shape == EmblemShape.Shield && !m.Bare;
        v.Inside = (x, y) => Sd(x, y) > bw;
        int fieldFrom = v.C.Mats.Count;
        m.Field(v);
        v.Fold = 0; v.Mirror = false;
        v.BeginMotif();
        m.Motif(v);
        v.Halo(1.6f, 0.85f);
        v.Inside = (x, y) => true;

        // A shield or a lozenge may be divided, the field in the mind's two hues: heraldry's tinctures.
        if (party > 0 && (shape == EmblemShape.Shield || shape == EmblemShape.Lozenge))
        {
            var (ay, ap) = v.T(v.Accent, 0.6f);
            v.C.Paint((float x, float y, ref Px p) =>
            {
                if (p.M < fieldFrom || p.M >= v.MotifFrom) return;
                float dx = x - v.Cx, dy = y - v.Cy;
                bool other = party switch { 1 => dx > 0, 2 => dx + dy * 0.8f > 0, _ => (dx > 0) ^ (dy > 0) };
                if (!other) return;
                p.L *= 0.8f; p.Y = ay; p.P = ap;
            });
        }

        // The rim: two lines and the band between them, in the main hue (gold for a grey mind).
        var (ry, rp) = v.T(v.Main == Hue.Grey ? Hue.Gold : v.Main, 0.8f);
        byte line = v.Mat("rim", new[] { " ", ".", "·", "o", "O" }, Edge.Contour, 10, bg: 0.9f);
        byte band = v.Mat("rim-band", rim == 0 ? new[] { " ", ".", ":", "/", "%" } : new[] { " ", " ", "." }, Edge.None, 9, bg: 0.5f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float s = Sd(x, y);
            if (s < -0.1f || s > bw) return;
            if (s < 0.55f || s > bw - 0.55f) { p.M = line; p.L = 0.8f; p.Y = ry; p.P = rp; return; }
            p.M = band; p.Y = ry; p.P = rp;
            if (rim == 0)
            {
                // A rope: a twist that runs round the band.
                float t = MathF.Atan2(y - cy, x - cx);
                p.L = 0.1f + 0.5f * MathF.Pow(0.5f + 0.5f * MathF.Sin(t * 46 + s * 2.4f), 2);
            }
            else p.L = 0.04f;
        });

        // What runs round the band: beads, the mind's name, or its signs.
        var path = Loop(cx, cy, (x, y) => Sd(x, y) - bw / 2, h);
        var used = new HashSet<int>();
        void Put(float x, float y, char ch, float l, float yt, float pt)
        {
            int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
            if (!used.Add(iy * w + ix)) return;
            v.C.Stamp(ix, iy, ch, l, yt, pt);
        }
        var (sy, sp2) = v.T(v.Main == Hue.Grey ? Hue.Gold : v.Main, 0.9f);
        if (rim == 1)
        {
            for (float s = 0; s < path.Length; s += 2.0f) { var (x, y) = path.At(s); Put(x, y, 'o', 0.85f, sy, sp2); }
        }
        else if (rim == 2)
        {
            // The legend of a seal: the name on the upper arc, one letter to a cell, read left to right;
            // a sign at the foot, the one that opens and closes it, and points round the rest.
            char sign = Sign.Glyph(Minds.Hash(m.Id));
            string name = $"{sign} {m.Name.ToUpperInvariant()} {sign}";
            var cells = path.Cells();
            float topAt = path.Nearest(cx, cy - h);
            int ti = 0;
            for (int i = 0; i < cells.Count; i++) if (MathF.Abs(cells[i].s - topAt) < MathF.Abs(cells[ti].s - topAt)) ti = i;
            int n0 = ti - name.Length / 2;
            for (int i = 0; i < name.Length; i++)
            {
                var c = cells[((n0 + i) % cells.Count + cells.Count) % cells.Count];
                if (name[i] != ' ') Put(c.x + 0.5f, c.y + 0.5f, name[i], 0.95f, sy, sp2);
                else used.Add(c.y * w + c.x);
            }
            float footAt = path.Nearest(cx, cy + h);
            var (fx, fy) = path.At(footAt);
            Put(fx, fy, sign, 0.9f, sy, sp2);
            for (int i = name.Length + 1; i < cells.Count - 1; i += 2)
            {
                var c = cells[((n0 + i) % cells.Count + cells.Count) % cells.Count];
                if (!used.Contains(c.y * w + c.x - 1) && !used.Contains(c.y * w + c.x + 1)) Put(c.x + 0.5f, c.y + 0.5f, '·', 0.7f, sy, sp2);
            }
        }
        else if (rim == 3)
        {
            var r2 = v.C.Sub("signs");
            char[] signs = { '☉', '☽', '◉', '♃', '♄', '◈', '∴', '◊', '⊕', '⊗', 'ψ', 'Ω', '∞', '♆', '♅', '⍟' };
            int n = Math.Max(8, (int)(path.Length / 3.4f));
            for (int i = 0; i < n; i++) { var (x, y) = path.At(i * path.Length / n); Put(x, y, signs[r2.I(0, signs.Length)], 1f, sy, sp2); }
        }

        // Under a shield, a ribbon with the name, its tails forked.
        if (shape == EmblemShape.Shield) Ribbon(v, m.Name.ToUpperInvariant(), cx, h * 0.915f, w * 0.36f);

        string[] rims = { "rope", "beads", "legend", "signs" }, grounds = { "dust", "diaper", "glory", "dark" };
        string div = party > 0 && (shape == EmblemShape.Shield || shape == EmblemShape.Lozenge) ? new[] { "", ", per pale", ", per bend", ", quarterly" }[party] : "";
        return $"{shape.ToString().ToLowerInvariant()}, {rims[rim]}, {grounds[ground]}{div}";
    }

    /// <summary>A banner across the foot of a shield, bowed, with the name on it.</summary>
    static void Ribbon(V v, string text, float cx, float cy, float half)
    {
        byte ribbon = v.Mat("ribbon", new[] { " ", ".", ":", "=", "≡" }, Edge.Contour, 14, bg: 0.9f);
        var (ty, tp) = v.T(v.Main == Hue.Grey ? Hue.Gold : v.Main, 0.6f);
        float Bow(float dx) => -2.4f * (dx / half) * (dx / half);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float dx = x - cx, ax = MathF.Abs(dx), dy = y - (cy + Bow(dx));
            if (ax > half || MathF.Abs(dy) > 1.7f) return;
            float tail = ax - (half - 3.2f);
            if (tail > 0 && MathF.Abs(dy) < tail * 0.55f) return;   // the fork
            float fold = ax > half - 5.5f ? 0.55f : 1;               // the ends turn under
            p.M = ribbon; p.L = (0.3f + 0.12f * (1 - MathF.Abs(dy) / 1.7f)) * fold; p.Y = ty; p.P = tp;
        }, cx - half - 1, cy - 5, cx + half + 1, cy + 3);
        int x0 = (int)MathF.Round(cx - text.Length / 2f);
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == ' ') continue;
            float x = x0 + i + 0.5f;
            v.C.Stamp(x0 + i, (int)MathF.Floor(cy + Bow(x - cx)), text[i], 1f, 0, 0);
        }
    }

    /// <summary>
    /// A closed path round a centre, where <paramref name="f"/> crosses zero going outward: the middle
    /// of a band of any star-shaped outline. Read by arc length.
    /// </summary>
    sealed class LoopPath
    {
        public (float x, float y)[] P;
        public float[] Acc;
        public float Length;
        public (float x, float y) At(float s)
        {
            s = ((s % Length) + Length) % Length;
            int i = Array.BinarySearch(Acc, s);
            if (i < 0) i = ~i;
            i = Math.Clamp(i, 1, P.Length - 1);
            float t = (s - Acc[i - 1]) / MathF.Max(1e-6f, Acc[i] - Acc[i - 1]);
            return (P[i - 1].x + (P[i].x - P[i - 1].x) * t, P[i - 1].y + (P[i].y - P[i - 1].y) * t);
        }
        /// <summary>The cells the loop passes through, in order, each once, with the arc length it enters them at.</summary>
        public List<(int x, int y, float s)> Cells()
        {
            var list = new List<(int x, int y, float s)>();
            var seen = new HashSet<(int, int)>();
            for (float s = 0; s < Length; s += 0.1f)
            {
                var (x, y) = At(s);
                int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
                if (seen.Add((ix, iy))) list.Add((ix, iy, s));
            }
            return list;
        }
        /// <summary>The arc length of the point nearest (x, y).</summary>
        public float Nearest(float x, float y)
        {
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < P.Length; i++)
            {
                float d = (P[i].x - x) * (P[i].x - x) + (P[i].y - y) * (P[i].y - y);
                if (d < bd) { bd = d; best = i; }
            }
            return Acc[best];
        }
    }

    static LoopPath Loop(float cx, float cy, Func<float, float, float> f, float reach)
    {
        const int N = 720;
        var pts = new (float x, float y)[N + 1];
        for (int i = 0; i <= N; i++)
        {
            // Clockwise on screen from the left, so the top of the loop reads left to right.
            float t = MathF.PI + i * 2 * MathF.PI / N, c = MathF.Cos(t), s = MathF.Sin(t), r = 0;
            while (r < reach && f(cx + c * r, cy + s * r) > 0) r += 0.05f;
            pts[i] = (cx + c * r, cy + s * r);
        }
        var acc = new float[N + 1];
        for (int i = 1; i <= N; i++) acc[i] = acc[i - 1] + V.Len(pts[i].x - pts[i - 1].x, pts[i].y - pts[i - 1].y);
        return new LoopPath { P = pts, Acc = acc, Length = acc[N] };
    }
}
