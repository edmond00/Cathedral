#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

// ── Proposals: new frames, grounds and symbols for the minds of art and history ──
//
// A trial, drawn only by the tool (`dotnet run -c Release -- proposals <out.json>`). Nothing here is
// wired into the game: the minds keep their sigils until a proposal is chosen and moved into the kit.
//
// The idea: an art mind's picture is a WORK IN ITS MEDIUM, not a symbol in a frame shared with four
// hundred minds. The medium's own technique is what is drawn: tesserae, a woodcut's hatching, plaster
// with its day seams, a woven weft, lead lines and the light they throw. An iconography's picture is
// a HISTORY PIECE: a titulus naming its subject, and a treatment that says how the image takes it — a
// triumphal arch, a placard, an epitaph, a defaced panel, an embroidered chronicle.

public sealed record Proposal(string Key, string Caption, string Id, Hue Main, Hue Accent, Func<V, Converter.Grit, string> Draw);

public static partial class Frames
{
    public static Art DrawProposal(Proposal p, int w, int h)
    {
        var c = new Canvas(w, h, Minds.Hash(p.Id));
        var v = new V(c, Frame.Anvil) { Main = p.Main, Accent = p.Accent };
        var grit = new Converter.Grit { GlitchBands = 1, Tear = 0.1f, Dropout = 0.008f, Corrupt = 0.004f };
        string look = p.Draw(v, grit);
        return Converter.Convert(c, grit, look == "" ? p.Caption : $"{p.Caption} · {look}");
    }

    // ── Shared pieces ──

    /// <summary>A symbol (or a proposed drawing) at (x, y) on the stage, s its size.</summary>
    static void PutSym(V v, SymDef def, float x, float y, float s, float turn = 0, bool mirror = false)
    {
        Stage(v);
        Sigils.Put(v, new Dictionary<Role, byte>(), def, x, y, s * Sigils.Fit(def), turn, mirror);
    }

    static void PutSym(V v, Sym sym, float x, float y, float s, float turn = 0, bool mirror = false)
        => PutSym(v, Symbols.Of(sym), x, y, s, turn, mirror);

    /// <summary>Where a point of a symbol (in its own -1..1) lands on the stage, drawn by <see cref="PutSym"/> at (x, y), size s.</summary>
    static (float x, float y) SymAt(SymDef def, float x, float y, float s, float px, float py)
    {
        var (x0, y0, x1, y1) = def.Extent;
        float k = s * Sigils.Fit(def);
        return (x + (px - (x0 + x1) / 2) * k, y + (py - (y0 + y1) / 2) * k);
    }

    /// <summary>The line a cell's edge of the motif runs along, read off which of its sub-pixels the motif covers.</summary>
    static char EdgeGlyph(V v, int cx, int cy)
    {
        float gx = 0, gy = 0;
        for (int j = 0; j < Canvas.S; j++)
            for (int i = 0; i < Canvas.S; i++)
                if (v.C.Px[(cy * Canvas.S + j) * v.C.PW + cx * Canvas.S + i].M >= v.MotifFrom) { gx += i - 1.5f; gy += j - 1.5f; }
        if (MathF.Abs(gx) > 2 * MathF.Abs(gy)) return '|';
        if (MathF.Abs(gy) > 2 * MathF.Abs(gx)) return gy > 0 ? '_' : '-';
        return gx * gy > 0 ? '/' : '\\';
    }

    /// <summary>Every cell's mean, read once.</summary>
    static (float L, float Y, float P, byte M, int motif)[] Cells(V v)
    {
        var cells = new (float L, float Y, float P, byte M, int motif)[v.W * v.H];
        for (int cy = 0; cy < v.H; cy++)
            for (int cx = 0; cx < v.W; cx++) cells[cy * v.W + cx] = Cell(v, cx, cy);
        return cells;
    }

    /// <summary>The mean light and tints of a cell, and the material most of it is.</summary>
    static (float L, float Y, float P, byte M, int motif) Cell(V v, int cx, int cy)
    {
        float l = 0, y = 0, p = 0; int motif = 0;
        var count = new Dictionary<byte, int>();
        for (int j = 0; j < Canvas.S; j++)
            for (int i = 0; i < Canvas.S; i++)
            {
                var px = v.C.Px[(cy * Canvas.S + j) * v.C.PW + cx * Canvas.S + i];
                l += px.L; y += px.Y; p += px.P;
                count[px.M] = count.GetValueOrDefault(px.M) + 1;
                if (px.M >= v.MotifFrom) motif++;
            }
        const float n = Canvas.S * Canvas.S;
        byte m = count.OrderByDescending(kv => kv.Value).First().Key;
        return (l / n, y / n, p / n, m, motif);
    }

    /// <summary>Distance from the motif, in cells, per cell (0 on it).</summary>
    static float[] CellDistance(V v)
    {
        var d = v.MotifDistance();
        var outp = new float[v.W * v.H];
        for (int cy = 0; cy < v.H; cy++)
            for (int cx = 0; cx < v.W; cx++)
            {
                float best = float.MaxValue;
                for (int j = 0; j < Canvas.S; j++)
                    for (int i = 0; i < Canvas.S; i++)
                        best = MathF.Min(best, d[(cy * Canvas.S + j) * v.C.PW + cx * Canvas.S + i]);
                outp[cy * v.W + cx] = best / Canvas.S;
            }
        return outp;
    }

    /// <summary>Text centred on a row, in cells.</summary>
    static void Title(V v, int row, string s, float l, Hue h, float k = 0.8f, int cx = -1)
    {
        var (ty, tp) = v.T(h, k);
        int x = (cx < 0 ? v.W / 2 : cx) - s.Length / 2;
        v.C.StampText(x, row, s, l, ty, tp);
    }

    /// <summary>The whole canvas set to one material and light (a sheet, a wall) before anything is drawn on it.</summary>
    static void Fill(V v, byte mat, Func<float, float, float> l, float ty = 0, float tp = 0)
        => v.C.Paint((float x, float y, ref Px p) => { p.M = mat; p.L = l(x, y); p.Y = ty; p.P = tp; });

    // ════════════════════════════════════════════════════════════════════════════════════════════
    // Proposed symbols: figures, so a history piece can show somebody doing something
    // ════════════════════════════════════════════════════════════════════════════════════════════

    static Sd C(float x, float y, float r) => Sd.Circle(x, y, r);
    static Sd E(float x, float y, float rx, float ry) => Sd.Ell(x, y, rx, ry);
    static Sd B(float x, float y, float hw, float hh, float r = 0) => Sd.Box(x, y, hw, hh, r);
    static Sd Ln(float ax, float ay, float bx, float by, float w) => Sd.Line(ax, ay, bx, by, w);
    static Sd P(params float[] xy) => Sd.Poly(xy);
    static Sd Pa(float w, params float[] xy) => Sd.Path(w, xy);
    static Sd Q(float ax, float ay, float cx, float cy, float bx, float by, float w0, float w1) => Sd.Bez(ax, ay, cx, cy, bx, by, w0, w1);
    static Sd Tp(float ax, float ay, float bx, float by, float w0, float w1) => Sd.Taper(ax, ay, bx, by, w0, w1);

    /// <summary>A robed figure standing in contrapposto, one hand raised: a saint, a ruler, a statue.</summary>
    public static readonly SymDef Draped = new(SymKind.Plain, p =>
    {
        var robe = P(-0.19f, -0.55f, 0.21f, -0.55f, 0.29f, -0.18f, 0.31f, 0.38f, 0.42f, 0.93f, -0.40f, 0.93f, -0.33f, 0.40f, -0.27f, -0.18f);
        var sleeveR = Pa(0.13f, 0.16f, -0.49f, 0.36f, -0.36f, 0.40f, -0.64f);
        var sleeveL = Pa(0.13f, -0.17f, -0.48f, -0.32f, -0.12f, -0.14f, 0.10f);
        p.Fill(Role.Cloth, robe | sleeveR | sleeveL);
        // The mantle across the body, from the left shoulder to the right hip, a shade darker.
        p.Fill(Role.Cloth, P(-0.21f, -0.52f, -0.04f, -0.53f, 0.31f, 0.24f, 0.31f, 0.44f, 0.12f, 0.36f), 0.42f);
        // The folds of the skirt.
        p.Fill(Role.Ink, Q(-0.16f, 0.36f, -0.20f, 0.66f, -0.24f, 0.91f, 0.035f, 0.05f) | Q(0.04f, 0.42f, 0.06f, 0.70f, 0.02f, 0.91f, 0.035f, 0.05f)
                       | Q(0.22f, 0.46f, 0.26f, 0.70f, 0.30f, 0.91f, 0.035f, 0.05f));
        p.Fill(Role.Flesh, C(0.02f, -0.73f, 0.135f) | B(0.02f, -0.58f, 0.055f, 0.05f) | C(0.41f, -0.70f, 0.065f) | C(-0.12f, 0.12f, 0.06f));
    });

    /// <summary>A rider on a prancing horse, seen from the side, an arm raised: a victor, a founder, a statue in a square.</summary>
    public static readonly SymDef Rider = new(SymKind.Plain, p =>
    {
        var horse = E(-0.05f, 0.08f, 0.44f, 0.21f) | E(-0.38f, 0.08f, 0.17f, 0.21f) | E(0.27f, 0.03f, 0.17f, 0.21f)
                  | Tp(0.30f, -0.04f, 0.52f, -0.42f, 0.30f, 0.18f)
                  | Tp(0.50f, -0.47f, 0.80f, -0.25f, 0.20f, 0.12f)
                  | Tp(0.49f, -0.53f, 0.45f, -0.68f, 0.08f, 0.02f)
                  | Pa(0.10f, 0.22f, 0.20f, 0.42f, 0.36f, 0.60f, 0.24f)
                  | Pa(0.10f, 0.32f, 0.22f, 0.34f, 0.54f, 0.32f, 0.88f)
                  | Pa(0.11f, -0.40f, 0.22f, -0.46f, 0.54f, -0.48f, 0.88f)
                  | Pa(0.11f, -0.26f, 0.24f, -0.20f, 0.56f, -0.26f, 0.88f)
                  | Q(-0.53f, -0.02f, -0.80f, 0.14f, -0.70f, 0.56f, 0.12f, 0.05f);
        p.Fill(Role.Body, horse);
        p.Fill(Role.Body, Tp(0.36f, -0.20f, 0.50f, -0.50f, 0.08f, 0.05f), 0.4f);          // the mane
        p.Fill(Role.Cloth, P(-0.02f, -0.44f, -0.42f, -0.32f, -0.52f, 0.0f, -0.08f, -0.10f), 0.5f);   // the cloak behind
        var rider = Tp(-0.02f, -0.06f, 0.02f, -0.48f, 0.24f, 0.19f) | C(0.03f, -0.60f, 0.11f)
                  | Pa(0.10f, 0.0f, -0.06f, 0.16f, 0.14f, 0.10f, 0.40f)
                  | Pa(0.085f, 0.06f, -0.42f, 0.24f, -0.58f, 0.30f, -0.80f);
        p.Fill(Role.Body, rider, 0.82f);
        p.Fill(Role.Metal, Ln(0.30f, -0.80f, 0.37f, -1.0f, 0.05f));
        p.Fill(Role.Ink, C(0.66f, -0.38f, 0.025f));
    });

    /// <summary>A bust in profile under a wreath, as on a coin or a medal: an emperor, a founder.</summary>
    public static readonly SymDef Laureate = new(SymKind.Plain, p =>
    {
        var head = E(-0.05f, -0.14f, 0.36f, 0.42f)
                 | P(0.10f, -0.53f, 0.27f, -0.38f, 0.32f, -0.22f, 0.33f, -0.12f, 0.47f, 0.03f, 0.34f, 0.08f, 0.36f, 0.14f,
                     0.32f, 0.17f, 0.35f, 0.22f, 0.30f, 0.33f, 0.12f, 0.40f, -0.05f, 0.36f, -0.05f, -0.2f)
                 | P(-0.20f, 0.18f, 0.16f, 0.30f, 0.14f, 0.60f, -0.28f, 0.60f);
        p.Fill(Role.Body, head);
        p.Fill(Role.Ink, Ln(0.22f, -0.12f, 0.29f, -0.11f, 0.03f) | Ln(0.20f, -0.20f, 0.31f, -0.19f, 0.03f) | Ln(0.30f, 0.17f, 0.35f, 0.17f, 0.025f));
        p.Fill(Role.Cloth, P(-0.52f, 0.86f, -0.30f, 0.52f, 0.22f, 0.52f, 0.44f, 0.86f));      // the cloak at the shoulder
        p.Fill(Role.Ink, Q(-0.20f, 0.56f, -0.10f, 0.70f, -0.22f, 0.84f, 0.025f, 0.02f) | Q(0.06f, 0.56f, 0.14f, 0.70f, 0.08f, 0.84f, 0.025f, 0.02f));
        Sd leaves = default;
        for (int i = 0; i < 10; i++)
        {
            float a = 2.85f + i * 0.27f, cx = -0.05f + MathF.Cos(a) * 0.37f, cy = -0.14f + MathF.Sin(a) * 0.43f;
            var leaf = E(0, 0, 0.11f, 0.045f).Turn(a + 1.9f).At(cx, cy);
            leaves = i == 0 ? leaf : leaves | leaf;
        }
        p.Fill(Role.Leaf, leaves, 0.8f);
        p.Fill(Role.Cloth, Q(-0.40f, 0.02f, -0.58f, 0.20f, -0.50f, 0.42f, 0.06f, 0.03f) | Q(-0.38f, 0.07f, -0.46f, 0.30f, -0.34f, 0.46f, 0.05f, 0.03f));
    });

    /// <summary>A figure fallen on its back, a knee up, an arm flung out, sword and shield dropped: the dead of a battle.</summary>
    public static readonly SymDef Fallen = new(SymKind.Plain, p =>
    {
        p.Fill(Role.Wood, E(0.60f, -0.12f, 0.24f, 0.24f), 0.5f);
        p.Fill(Role.Metal, C(0.60f, -0.12f, 0.07f));
        var body = C(-0.74f, 0.36f, 0.15f)
                 | Tp(-0.60f, 0.40f, -0.05f, 0.44f, 0.31f, 0.26f)
                 | Pa(0.13f, -0.05f, 0.40f, 0.30f, 0.06f, 0.62f, 0.46f)
                 | Pa(0.13f, -0.05f, 0.50f, 0.40f, 0.56f, 0.86f, 0.58f)
                 | Pa(0.10f, -0.50f, 0.30f, -0.58f, -0.02f, -0.44f, -0.24f)
                 | Pa(0.10f, -0.40f, 0.48f, -0.10f, 0.64f);
        p.Fill(Role.Body, body);
        p.Fill(Role.Metal, Ln(-0.34f, -0.42f, 0.36f, -0.24f, 0.06f) | Ln(-0.22f, -0.52f, -0.26f, -0.30f, 0.05f));
    });
}

public static partial class Frames
{
    /// <summary>A proposed symbol alone, on a dark ground, at the size a sigil draws one.</summary>
    public static string Plain(V v, Converter.Grit grit, SymDef def)
    {
        byte bg = v.Mat("plain", MRamps.Dots, Edge.None, 1);
        Fill(v, bg, (x, y) => 0.08f);
        v.BeginMotif();
        PutSym(v, def, 0, 0, 0.9f);
        v.Halo(1.5f, 0.8f);
        return "symbol";
    }
}
