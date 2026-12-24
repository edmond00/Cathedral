#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

/// <summary>A modus mentis under trial: its hues, its field and its motif.</summary>
public sealed class MindRecipe
{
    public string Id, Name, Persona;
    public Hue Main, Accent;
    /// <summary>The frame the mind is shown in, in the game: the one its affinities fit best.</summary>
    public Frame Frame = Frame.Emblem;
    /// <summary>The emblem's folds (6 by default; 0 leaves the field unfolded).</summary>
    public int Fold = 6;
    public Action<V> Field;
    public Action<V> Motif;
    /// <summary>What the facing page holds when a folio is an open book with a picture on each page
    /// (<see cref="FolioLayout.Diptych"/>, <see cref="FolioLayout.Staggered"/>): another thing, which
    /// with the motif says the mind. Null draws the motif on both pages.</summary>
    public Action<V> Facing;
    /// <summary>A sample of what this mind might write, for the mock of the preview box. Made up.</summary>
    public string Sample;
    /// <summary>
    /// The look this mind takes in a frame, where its recipe wants one; null leaves it to the mind's id,
    /// so 400 minds need no list and the few that care say so next to their drawing.
    /// </summary>
    public EmblemShape? Emblem;
    public WindowShape? Window;
    public FolioLayout? Page;
    public ColumnOrder? Column;
    public VesselShape? Vessel;
    /// <summary>The look of its frame a sigil names (sigils.tsv's look=), where the mind's id would pick one
    /// that says less: a cauldron for cookery, a fist for falconry. -1 leaves it to the id.</summary>
    public int Look = -1;
    /// <summary>How far below its centre the motif reaches, in its size: where a frame that stands it on
    /// something (an anvil's face, a rock) puts its foot. A drawn mind fills its square.</summary>
    public float Rest = 0.96f;
    /// <summary>Half its width in its size: how far a long thing laid on its side stands above what it lies on.</summary>
    public float Lie = 0.96f;
    /// <summary>Whether the motif is a long thing (a blade, a key, a quill), to be laid down where it rests.</summary>
    public bool Long;
    /// <summary>
    /// The whole picture, where the mind is a work rather than a field and a motif in a frame: an art
    /// mind's work in its medium (<see cref="Minds.Works"/>), an iconography's history piece
    /// (<see cref="IconographyArt"/>). It draws everything, takes the grit to change, and returns the
    /// name of its look. Its frame is <see cref="Frame.Work"/>.
    /// </summary>
    public Func<V, Converter.Grit, string> Work;
    /// <summary>
    /// No motif: the field is the whole picture (a bare sigil, <see cref="Sym.None"/>, over a subject
    /// ground, <see cref="Grounds.IsSubject"/>). It is drawn neither folded nor mirrored, and only in the
    /// frames that hold a field as a picture (<see cref="Frames.HoldsBare"/>).
    /// </summary>
    public bool Bare;
}

/// <summary>The frames: where the motif stands, what holds the field, what lies round it.</summary>
public static partial class Frames
{
    /// <summary>
    /// Draws a mind in a frame. <paramref name="look"/> forces one of the frame's looks (its shape, its
    /// window, its page); -1 takes the mind's own, from its recipe or else from its id. <paramref name="lookName"/>
    /// says which was drawn.
    /// </summary>
    public static Art Draw(MindRecipe m, Frame f, int w, int h, out string lookName, int look = -1)
    {
        lookName = "";
        // A work draws all of itself, in whatever frame it is asked for: it is not set in one.
        if (m.Work != null) return DrawWork(m, w, h, out lookName);
        if (f == Frame.Work) f = Frame.Emblem;
        if (look < 0 && f == m.Frame) look = m.Look;
        var c = new Canvas(w, h, Minds.Hash(m.Id));   // one mind, one picture: a fixed asset
        var v = new V(c, f) { Main = m.Main, Accent = m.Accent };
        var grit = new Converter.Grit();

        switch (f)
        {
            case Frame.Emblem:
                lookName = Emblem(v, m, look);
                grit.GlitchBands = 1; grit.Tear = 0.15f;
                break;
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
                lookName = Lancet(v, m, look);
                grit.GlitchBands = 1; grit.Tear = 0.1f;
                break;
            case Frame.Folio:
                lookName = Folio(v, m, look);
                // Fewer holes than elsewhere: the words on the page should hold together.
                grit.GlitchBands = 1; grit.Tear = 0.1f; grit.Dropout = 0.012f; grit.Corrupt = 0.005f;
                break;
            case Frame.Shards:
                Shards(v, m);
                grit.GlitchBands = 6; grit.Tear = 0.8f; grit.Corrupt = 0.03f;
                break;
            case Frame.Tunnel:
                lookName = Tunnel(v, m, look);
                grit.GlitchBands = 4; grit.Tear = 0.5f; grit.Corrupt = 0.015f;
                break;
            case Frame.Inkblot:
                lookName = Inkblot(v, m, look);
                grit.GlitchBands = 1; grit.Tear = 0.2f; grit.Dropout = 0.01f;
                break;
            case Frame.Aura:
                lookName = Aura(v, m, look);
                grit.GlitchBands = 3; grit.Tear = 0.45f; grit.Corrupt = 0.012f;
                break;
            case Frame.Pyre:
                lookName = Pyre(v, m, look);
                grit.GlitchBands = 3; grit.Tear = 0.4f; grit.Corrupt = 0.012f;
                break;
            case Frame.Shadow:
                lookName = Shadow(v, m, look);
                grit.GlitchBands = 2; grit.Tear = 0.3f; grit.Dropout = 0.008f;
                break;
            case Frame.Notebook:
                lookName = Notebook(v, m, look);
                grit.GlitchBands = 2; grit.Tear = 0.15f; grit.Dropout = 0.01f; grit.Corrupt = 0.006f;
                break;
            case Frame.Tapestry:
                lookName = Tapestry(v, m, look);
                grit.GlitchBands = 1; grit.Tear = 0.15f; grit.Dropout = 0.008f;
                break;
            case Frame.Eclipse:
                lookName = Eclipse(v, m, look);
                grit.GlitchBands = 3; grit.Tear = 0.4f; grit.Corrupt = 0.012f;
                break;
            case Frame.Plinth:
                lookName = Plinth(v, m, look);
                grit.GlitchBands = 1; grit.Tear = 0.15f; grit.Dropout = 0.008f;
                break;
            case Frame.Vessel:
                lookName = Vessel(v, m, look);
                grit.GlitchBands = 1; grit.Tear = 0.2f;
                break;
            default:
                lookName = Concrete(v, m, f, look);
                grit.GlitchBands = 2; grit.Tear = 0.25f; grit.Dropout = 0.008f;
                break;
        }
        var art = Converter.Convert(c, grit, lookName == "" ? $"{m.Name} · {f}" : $"{m.Name} · {f} · {lookName}");
        return art;
    }

    /// <summary>
    /// The frames a bare sigil may be drawn in: those whose field is a picture in a window (the vision,
    /// a medallion, a page's miniature, a hanging, a broken mirror). Not the ones that draw round a thing
    /// (an aura, a pyre, a shadow, an eclipse's disc, a tunnel's end), nor the inkblot, whose fold would
    /// make a plume of smoke a moth, nor the lancet, whose leads cut the picture into panes of nothing.
    /// </summary>
    public static bool HoldsBare(Frame f) => f is Frame.Vision or Frame.Emblem or Frame.Folio or Frame.Tapestry or Frame.Shards;

    /// <summary>The dark round the picture: a little dust, a little of the main hue.</summary>
    internal static void Void(V v, float dust)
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

    /// <summary>Whether a cell is dark and of no motif: where a scraped text may show through.</summary>
    internal static bool Dark(V v, int cx, int cy, float thr)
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

    static void Shards(V v, MindRecipe m)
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
        v.PreReach = 7;   // a shard is pushed a few cells and turned a little about the knock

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
        v.PreReach = 4;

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
