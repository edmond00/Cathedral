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

/// <summary>The three frames: where the motif stands, what holds the field, what lies round it.</summary>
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
            case Frame.Head:
            {
                var head = HeadPoly(w, h);
                bool In(float x, float y) => V.InPoly(x, y, head);
                // The skull's middle: the motif lives there.
                v.Cx = w * 0.43f; v.Cy = h * 0.40f; v.S = h * 0.27f;
                Aura(v, head);
                v.Inside = In;
                m.Field(v);
                v.BeginMotif();
                m.Motif(v);
                v.Halo(1.4f, 0.85f);
                v.Inside = (x, y) => true;
                Outline(v, head);
                grit.GlitchBands = 2; grit.Tear = 0.3f;
                break;
            }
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

    /// <summary>A head in profile, facing right, in canvas cells.</summary>
    static (float u, float v)[] HeadPoly(int w, int h)
    {
        (float x, float y)[] n =
        {
            (0.30f, 1.02f), (0.29f, 0.82f), (0.20f, 0.66f), (0.14f, 0.48f), (0.15f, 0.30f), (0.24f, 0.15f),
            (0.38f, 0.06f), (0.55f, 0.05f), (0.69f, 0.12f), (0.77f, 0.24f), (0.80f, 0.36f), (0.82f, 0.41f),
            (0.79f, 0.45f), (0.81f, 0.49f), (0.89f, 0.60f), (0.83f, 0.63f), (0.84f, 0.68f), (0.81f, 0.71f),
            (0.83f, 0.74f), (0.79f, 0.79f), (0.81f, 0.85f), (0.73f, 0.91f), (0.62f, 0.90f), (0.60f, 1.02f),
        };
        // The head's box: square cells, so it keeps its proportions; set a little left of centre.
        float bh = h * 0.98f, bw = bh * 0.80f, bx = w * 0.40f - bw * 0.48f, by = h * 0.02f;
        return n.Select(p => (bx + p.x * bw, by + p.y * bh)).ToArray();
    }

    /// <summary>Round the head: dark, with the accent's rays leaving the skull.</summary>
    static void Aura(V v, (float u, float v)[] head)
    {
        Void(v, 0.06f);
        byte rays = v.Mat("aura", MRamps.Rays, Edge.None, 0, bg: 0.7f);
        var (ty, tp) = v.T(v.Accent, 0.6f);
        float cx = v.Cx, cy = v.Cy;
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float dx = x - cx, dy = y - cy, r = MathF.Sqrt(dx * dx + dy * dy);
            float a = MathF.Atan2(dy, dx);
            float ray = MathF.Pow(MathF.Max(0, MathF.Sin(a * 13 + 0.4f * MathF.Sin(r * 0.15f))), 6);
            float fall = MathF.Exp(-r / (v.H * 0.55f));
            float l = 0.05f + 0.35f * ray * fall;
            if (l < 0.1f) return;
            p.M = rays; p.L = l; p.Y = ty; p.P = tp;
        });
    }

    /// <summary>The head's rim: a lit line where the skull meets the dark.</summary>
    static void Outline(V v, (float u, float v)[] head)
    {
        byte rim = v.Mat("rim", new[] { " ", ".", "·", ":", "|" }, Edge.Contour, 12, bg: 0.5f);
        var (ty, tp) = v.T(v.Main, 0.8f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float best = float.MaxValue;
            for (int i = 0, j = head.Length - 1; i < head.Length; j = i++)
                best = MathF.Min(best, V.Seg(x, y, head[j].u, head[j].v, head[i].u, head[i].v));
            if (best > 0.45f) return;
            if (head[0].v - 0.5f < y && y > v.H - 0.6f) return;
            p.M = rim; p.L = 0.75f; p.Y = ty; p.P = tp;
        });
    }
}
