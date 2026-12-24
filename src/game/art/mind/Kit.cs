#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

/// <summary>The three hues a picture may use (the root CLAUDE.md's rule).</summary>
public enum Hue { Grey, Gold, Purple }

/// <summary>
/// How a mind's picture is framed — the directions under trial.
/// <list type="bullet">
/// <item><b>Emblem</b>: a medallion, the field folded into a kaleidoscope round the motif, a ring of signs.</item>
/// <item><b>Vision</b>: the field fills the picture, warped like a liquid light show, the motif melting in it.</item>
/// <item><b>Lancet</b>: a pointed window in a dark wall, the field and the motif as stained glass between leads.</item>
/// <item><b>Folio</b>: a page of a palimpsest, the motif an illumination in a ruled panel, the mind's own words
/// round it and an older, scraped text in runes showing through.</item>
/// <item><b>Shards</b>: the vision struck like a mirror, its shards knocked askew round the point of impact.</item>
/// <item><b>Tunnel</b>: the field wound round a tunnel that falls away to a point, the motif at its mouth.</item>
/// <item><b>Inkblot</b>: the mind as an ink blot folded on itself, the field the ink, the motif mirrored in it.</item>
/// <item><b>Aura</b>: the motif's outline echoed outward in bands, each band the field turned a little further.</item>
/// <item><b>Pyre</b>: the mind in an aureole of flames, the field the fire.</item>
/// <item><b>Shadow</b>: one light, the motif small before it and its shadow cast large on the field behind.</item>
/// <item><b>Notebook</b>: a leaf of squared paper worked on, the motif its figure (in a compass's circle,
/// or over a pair of axes), the field the figure's shading. Named by hand for the minds of number and
/// measure, never drafted.</item>
/// </list>
/// The frames from <see cref="Plinth"/> on are <b>concrete</b>: a thing that holds the mind's one symbol and
/// says, with it, what a second symbol used to (bread in chains is abstinence, a rat in jaws the death
/// shake). They are named by hand for the minds that need them (<c>frame=</c> in sigils.tsv) and never
/// drafted; every other mind takes one of the abstract frames above, drafted from its affinities.
/// <list type="bullet">
/// <item><b>Plinth</b>: raised on a column as a statue is, a nimbus of the field behind it.</item>
/// <item><b>Vessel</b>: kept in a jar, a flask or a bell jar, or brewed in a cauldron.</item>
/// <item><b>Hands</b>: held up in two hands, offered on one, or reached for.</item>
/// <item><b>Chains</b>: bound with chains, crossed, wound round, hung, or looped and locked.</item>
/// <item><b>Fangs</b>: in open jaws: a beast's, a serpent's, a bare skull's.</item>
/// <item><b>Lightning</b>: struck from a storm, crackling round, or between two poles.</item>
/// <item><b>Flower</b>: at the heart of a great flower: a rose, a lily, a daisy, a lotus.</item>
/// <item><b>Web</b>: caught in a spider's web, whole or torn, the spider waiting.</item>
/// <item><b>Door</b>: seen through an open door in a dark wall, or through a keyhole.</item>
/// <item><b>Leaves</b>: in a wreath of laurel or oak, in ivy, under a canopy.</item>
/// <item><b>Roots</b>: held in the earth among the roots of a tree, a sprout or a stump.</item>
/// <item><b>Sea</b>: risen over the sea, afloat on it, sunk in it, or on a rock in it.</item>
/// <item><b>Anvil</b>: laid on an anvil, hot, the sparks flying.</item>
/// </list>
/// </summary>
public enum Frame { Emblem, Vision, Lancet, Folio, Shards, Tunnel, Inkblot, Aura, Pyre, Shadow, Notebook, Tapestry, Eclipse,
                    Plinth, Vessel, Hands, Chains, Fangs, Lightning, Flower, Web, Door, Leaves, Roots, Sea, Anvil,
                    // Not a frame a symbol is set in: the mind is a work, which draws all of itself (MindRecipe.Work).
                    Work }

/// <summary>The vessel: a jar, a flask, a bell jar, a cauldron.</summary>
public enum VesselShape { Jar, Flask, BellJar, Cauldron }

/// <summary>The emblem's outline: a roundel, a seal, a shield, a lozenge, a quatrefoil, an octagonal guild seal.</summary>
public enum EmblemShape { Roundel, Vesica, Shield, Lozenge, Quatrefoil, Octagon }

/// <summary>The window's opening: a pointed lancet, a round arch, a rose, three lights.</summary>
public enum WindowShape { Lancet, RoundArch, Rose, Triplet }

/// <summary>The column's order: Doric, Ionic, Corinthian, or broken off with no capital.</summary>
public enum ColumnOrder { Doric, Ionic, Corinthian, Broken }

/// <summary>What the page is: an open book with the picture across the fold, a scroll, an open book
/// with a small picture in the middle of each page, or one with a picture at the head of the left page
/// and the foot of the right. The two last show the mind's motif on the left and
/// <see cref="MindRecipe.Facing"/> on the right, and only for a mind that names them.</summary>
public enum FolioLayout { Spread, Scroll, Diptych, Staggered }

/// <summary>
/// The kit a mind's picture is painted with. Everything a recipe draws is placed in <b>local</b>
/// coordinates: (0,0) is the motif's centre and 1 is the motif's size (<see cref="S"/> cells), so one
/// recipe draws in all three frames. A field is sampled through <see cref="FL"/> (folded for the
/// emblem, warped for the vision) and a motif through <see cref="ML"/> (melted for the vision).
/// </summary>
public sealed class V
{
    public readonly Canvas C;
    public readonly int W, H;
    public readonly Noise N;
    public readonly Rng R;
    public readonly Frame F;
    public float Cx, Cy, S;
    /// <summary>How far a sigil's symbol is turned, in radians (a blade laid flat on an anvil).</summary>
    public float Turn;
    public Hue Main, Accent;
    /// <summary>Kaleidoscope folds for the emblem's field; 0 none.</summary>
    public int Fold;
    /// <summary>The field mirrored left to right (a shield's: heraldry is symmetric).</summary>
    public bool Mirror;
    /// <summary>How far the vision bends the field and the motif, in local units.</summary>
    public float Warp, Melt;
    /// <summary>Where a field may be painted (the medallion, the skull).</summary>
    public Func<float, float, bool> Inside = (x, y) => true;
    public readonly List<string> Notes = new();
    /// <summary>Materials made from here on are the motif's: the halo clears the field round them.</summary>
    public int MotifFrom = int.MaxValue;
    /// <summary>Motif materials that take no halo (birds that must stand against the bright field).</summary>
    public readonly HashSet<byte> NoHalo = new();

    public V(Canvas c, Frame f)
    {
        C = c; W = c.W; H = c.H; N = c.N; R = c.Rng; F = f;
    }

    public (float y, float p) T(Hue h, float k) => h switch
    {
        Hue.Gold => (k, 0f),
        Hue.Purple => (0f, k),
        _ => (0f, 0f),
    };

    public byte Mat(string name, string[] ramp, Edge e = Edge.None, int z = 1, float bg = 1f) => C.Mat(name, ramp, e, z, bg: bg);

    /// <summary>A transform of canvas points ahead of everything placed (the shards' knocks); null for none.</summary>
    public Func<float, float, (float x, float y)> Pre;
    /// <summary>How far, in cells, <see cref="Pre"/> may carry a point: a knock a few cells, a cast shadow the whole picture.</summary>
    public float PreReach = 4;
    /// <summary>
    /// Where <see cref="Pre"/> sends a point back from, when it can be undone (a cast shadow is the
    /// motif scaled about a light): a shape is then painted in the box its own corners fall in, not
    /// over the whole reach, which made a shadow cost as many whole pictures as the motif has parts.
    /// </summary>
    public Func<float, float, (float x, float y)> PreInv;

    /// <summary>Local coordinates of a canvas point, through <see cref="Pre"/>.</summary>
    public (float u, float v) L(float x, float y)
    {
        if (Pre != null) (x, y) = Pre(x, y);
        return ((x - Cx) / S, (y - Cy) / S);
    }

    /// <summary>Local coordinates for a field: folded into a wedge for the emblem, bent for the vision.</summary>
    public (float u, float v) FL(float x, float y)
    {
        var (u, v) = L(x, y);
        if (Mirror) u = -MathF.Abs(u);
        if (Fold > 0)
        {
            float r = MathF.Sqrt(u * u + v * v), a = MathF.Atan2(v, u) + MathF.PI / 2;
            float w = 2 * MathF.PI / Fold;
            a = ((a % w) + w) % w;
            if (a > w / 2) a = w - a;
            a -= MathF.PI / 2;
            u = r * MathF.Cos(a); v = r * MathF.Sin(a);
        }
        if (Warp > 0)
        {
            float wu = N.Fbm(u * 1.3f + 11, v * 1.3f, 3) - 0.5f, wv = N.Fbm(u * 1.3f - 7, v * 1.3f + 31, 3) - 0.5f;
            u += Warp * wu * 2; v += Warp * wv * 2;
        }
        return (u, v);
    }

    /// <summary>Local coordinates for a motif: melted a little in the vision, as they are elsewhere.</summary>
    public (float u, float v) ML(float x, float y)
    {
        var (u, v) = L(x, y);
        if (Melt > 0)
        {
            u += Melt * (MathF.Sin(v * 5.1f + 1.3f) + 0.6f * (N.Fbm(u * 2 + 3, v * 2, 2) - 0.5f) * 2);
            v += Melt * 0.6f * MathF.Sin(u * 4.3f + 0.7f);
        }
        return (u, v);
    }

    public void BeginMotif() => MotifFrom = C.Mats.Count;

    /// <summary>
    /// How far each sub-pixel is from what the motif painted, in sub-pixels (0 on the motif): a
    /// two-pass chamfer distance, enough for a halo or for bands that follow the motif's outline.
    /// </summary>
    public float[] MotifDistance()
    {
        int pw = C.PW, ph = C.PH;
        var d = new float[pw * ph];
        for (int i = 0; i < d.Length; i++)
        {
            byte m = C.Px[i].M;
            d[i] = m >= MotifFrom && !NoHalo.Contains(m) ? 0 : 1e9f;
        }
        const float D = 1.4142f;
        for (int y = 0; y < ph; y++)
            for (int x = 0; x < pw; x++)
            {
                int i = y * pw + x; float v = d[i];
                if (x > 0) v = MathF.Min(v, d[i - 1] + 1);
                if (y > 0) { v = MathF.Min(v, d[i - pw] + 1); if (x > 0) v = MathF.Min(v, d[i - pw - 1] + D); if (x < pw - 1) v = MathF.Min(v, d[i - pw + 1] + D); }
                d[i] = v;
            }
        for (int y = ph - 1; y >= 0; y--)
            for (int x = pw - 1; x >= 0; x--)
            {
                int i = y * pw + x; float v = d[i];
                if (x < pw - 1) v = MathF.Min(v, d[i + 1] + 1);
                if (y < ph - 1) { v = MathF.Min(v, d[i + pw] + 1); if (x < pw - 1) v = MathF.Min(v, d[i + pw + 1] + D); if (x > 0) v = MathF.Min(v, d[i + pw - 1] + D); }
                d[i] = v;
            }
        return d;
    }

    /// <summary>
    /// A dark ring round everything the motif painted: the field is pressed down within
    /// <paramref name="radius"/> cells of it, so the motif stands clear of the pattern behind it.
    /// </summary>
    public void Halo(float radius, float strength)
    {
        var d = MotifDistance();
        float rp = radius * Canvas.S;
        for (int i = 0; i < d.Length; i++)
        {
            if (d[i] <= 0 || d[i] >= rp) continue;
            float k = 1 - d[i] / rp;
            C.Px[i].L *= 1 - strength * k * k * (3 - 2 * k);
        }
    }

    // ── Fields ──

    /// <summary>A field over the whole domain: f(u,v) 0..1 drawn between lo and hi, tinted by the hue.</summary>
    public void Field(byte mat, Func<float, float, float> f, Hue h, float lo, float hi, float tint = 0.55f, Func<float, float, float> focus = null)
    {
        C.Paint((float x, float y, ref Px p) =>
        {
            if (!Inside(x, y)) return;
            var (u, v) = FL(x, y);
            float k = Math.Clamp(f(u, v), 0, 1) * (focus?.Invoke(u, v) ?? 1);
            var (ty, tp) = T(h, tint * (0.4f + 0.6f * k));
            p.M = mat; p.L = lo + (hi - lo) * k; p.Y = ty; p.P = tp;
        });
    }

    /// <summary>
    /// A field cut into bands: f(u,v) quantised into <paramref name="n"/> steps, alternating two
    /// materials (and two hues), so a contour runs between every band — the op-art of the trial.
    /// </summary>
    public void Bands(Func<float, float, float> f, int n, byte a, byte b, Hue ha, Hue hb, float lo, float hi, float tint = 0.85f, Func<float, float, float> focus = null)
    {
        C.Paint((float x, float y, ref Px p) =>
        {
            if (!Inside(x, y)) return;
            var (u, v) = FL(x, y);
            float val = Math.Clamp(f(u, v), 0, 0.9999f);
            int band = (int)(val * n);
            float inBand = val * n - band;              // 0..1 across a band: shades it like a ridge
            float k = focus?.Invoke(u, v) ?? 1;
            bool odd = (band & 1) == 1;
            float l = lo + (hi - lo) * k * (0.35f + 0.65f * MathF.Sin(inBand * MathF.PI));
            var (ty, tp) = T(odd ? hb : ha, tint * (0.5f + 0.5f * k));
            p.M = odd ? b : a; p.L = l; p.Y = ty; p.P = tp;
        });
    }

    // ── Motifs ──

    /// <summary>A shape: where inside(u,v) &gt; 0 (motif coordinates), painted with light(u,v, depth).</summary>
    public void Shape(byte mat, Func<float, float, float> inside, Func<float, float, float, float> light, Hue h, float tint = 0.6f, bool clip = true)
        => Shape(mat, inside, light, h, tint, clip, -1e9f, -1e9f, 1e9f, 1e9f);

    /// <summary>
    /// A shape painted only within a box of motif coordinates (u0,v0)-(u1,v1): what the symbols use,
    /// so a small thing costs the canvas it covers and not the whole picture.
    /// </summary>
    public void Shape(byte mat, Func<float, float, float> inside, Func<float, float, float, float> light, Hue h, float tint, bool clip,
        float u0, float v0, float u1, float v1)
    {
        var (ty, tp) = T(h, tint);
        // Whatever bends a point before it is placed (a shard's knock, the vision's melt) can bring
        // a canvas point from a little outside the box into it.
        float m = 1 + (Pre != null ? PreReach : 0) + Melt * 1.7f * S;
        float x0 = u0 < -1e8f ? 0 : Cx + u0 * S - m, x1 = u1 > 1e8f ? float.MaxValue : Cx + u1 * S + m;
        float y0 = v0 < -1e8f ? 0 : Cy + v0 * S - m, y1 = v1 > 1e8f ? float.MaxValue : Cy + v1 * S + m;
        if (Pre != null && PreInv != null && u0 > -1e8f && u1 < 1e8f && v0 > -1e8f && v1 < 1e8f)
        {
            // The box's corners, widened by the melt, sent back through the transform.
            float mm = 1 + Melt * 1.7f * S;
            float px0 = Cx + u0 * S - mm, px1 = Cx + u1 * S + mm, py0 = Cy + v0 * S - mm, py1 = Cy + v1 * S + mm;
            x0 = y0 = float.MaxValue; x1 = y1 = float.MinValue;
            foreach (var (cx, cy) in new[] { (px0, py0), (px1, py0), (px0, py1), (px1, py1) })
            {
                var (qx, qy) = PreInv(cx, cy);
                x0 = MathF.Min(x0, qx - 1); x1 = MathF.Max(x1, qx + 1);
                y0 = MathF.Min(y0, qy - 1); y1 = MathF.Max(y1, qy + 1);
            }
        }
        C.Paint((float x, float y, ref Px p) =>
        {
            if (clip && !Inside(x, y)) return;
            var (u, v) = ML(x, y);
            float d = inside(u, v);
            if (d <= 0) return;
            float l = light(u, v, d);
            p.M = mat; p.L = Math.Clamp(l, 0, 1); p.Y = ty; p.P = tp;
        }, MathF.Max(0, x0), MathF.Max(0, y0), x1, y1);
    }

    /// <summary>A stroke through points (motif coordinates), <paramref name="w"/> local units wide.</summary>
    public void Stroke(byte mat, float w, float l, Hue h, float tint, params (float u, float v)[] pts)
    {
        float r = w / 2;
        Shape(mat, (u, v) =>
        {
            float best = float.MaxValue;
            for (int i = 1; i < pts.Length; i++)
                best = MathF.Min(best, Seg(u, v, pts[i - 1].u, pts[i - 1].v, pts[i].u, pts[i].v));
            return r - best;
        }, (u, v, d) => l * (0.75f + 0.25f * MathF.Min(1, d / r)), h, tint);
    }

    /// <summary>A quadratic curve as a stroke, tapering from w0 to w1.</summary>
    public void Curve(byte mat, float w0, float w1, float l, Hue h, float tint, (float u, float v) a, (float u, float v) c, (float u, float v) b, int steps = 14)
    {
        var pts = new (float u, float v, float w)[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps, s = 1 - t;
            pts[i] = (s * s * a.u + 2 * s * t * c.u + t * t * b.u, s * s * a.v + 2 * s * t * c.v + t * t * b.v, w0 + (w1 - w0) * t);
        }
        Shape(mat, (u, v) =>
        {
            float best = float.MinValue;
            for (int i = 1; i < pts.Length; i++)
            {
                float d = Seg(u, v, pts[i - 1].u, pts[i - 1].v, pts[i].u, pts[i].v);
                best = MathF.Max(best, pts[i].w / 2 - d);
            }
            return best;
        }, (u, v, d) => l, h, tint);
    }

    /// <summary>Light added round a point (local coordinates): luminance and the hue's tint.</summary>
    public void Glow(float u, float v, float r, float k, Hue h, float aspect = 1)
    {
        var (ty, tp) = T(h, 0.9f);
        C.Glow(Cx + u * S, Cy + v * S, r * S, k, ty, tp, aspect);
    }

    /// <summary>A glyph at a point (local coordinates).</summary>
    public void Mark(float u, float v, char ch, float l, Hue h, float k = 0.8f)
    {
        var (ty, tp) = T(h, k);
        int x = (int)MathF.Round(Cx + u * S), y = (int)MathF.Round(Cy + v * S);
        if (!Inside(x + 0.5f, y + 0.5f)) return;
        C.Stamp(x, y, ch, l, ty, tp);
    }

    // ── Geometry ──

    public static float Seg(float px, float py, float ax, float ay, float bx, float by)
    {
        float dx = bx - ax, dy = by - ay, len2 = dx * dx + dy * dy + 1e-9f;
        float t = Math.Clamp(((px - ax) * dx + (py - ay) * dy) / len2, 0, 1);
        float ex = ax + dx * t - px, ey = ay + dy * t - py;
        return MathF.Sqrt(ex * ex + ey * ey);
    }

    public static float Len(float u, float v) => MathF.Sqrt(u * u + v * v);

    /// <summary>Inside an ellipse: 1 at the centre, 0 on the rim, negative outside.</summary>
    public static float Ell(float u, float v, float cu, float cv, float ru, float rv)
    {
        float a = (u - cu) / ru, b = (v - cv) / rv;
        return 1 - (a * a + b * b);
    }

    /// <summary>Inside a polygon (local coordinates), by the even-odd rule.</summary>
    public static bool InPoly(float u, float v, (float u, float v)[] poly)
    {
        bool c = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            if ((poly[i].v > v) != (poly[j].v > v) &&
                u < (poly[j].u - poly[i].u) * (v - poly[i].v) / (poly[j].v - poly[i].v + 1e-9f) + poly[i].u) c = !c;
        return c;
    }
}

/// <summary>The glyph ramps of the trial, dark to light. Every glyph is in DejaVu Sans Mono.</summary>
public static class MRamps
{
    public static readonly string[] Rings = { " ", "·", ":", "∘", "○", "◎", "◉" };
    public static readonly string[] Dots = { " ", " ", ".", "·", ":", "∴", "∷" };
    public static readonly string[] Waves = { " ", ".", "-", "~", "≈", "≋" };
    public static readonly string[] Smoke = { " ", ".", "·", "~", "≈", "∽", "≋" };
    public static readonly string[] Lattice = { " ", ".", "·", "+", "╪", "╬" };
    public static readonly string[] Mycel = { " ", ".", "·", "∙", "°", "o", "%" };
    public static readonly string[] Broth = { " ", ".", "∘", "o", "ø", "@" };
    public static readonly string[] Shade = { " ", "░", "▒", "▓", "█" };
    public static readonly string[] Glow = { " ", ".", ":", "*", "☼", "@" };
    public static readonly string[] Solid = { " ", ".", ":", "=", "#", "▓", "█" };
    public static readonly string[] Flesh = { " ", ".", ":", "%", "&", "@", "█" };
    public static readonly string[] Thread = { " ", "." };
    public static readonly string[] Stars = { " ", " ", ".", "·", "∙", "*" };
    public static readonly string[] Rays = { " ", ".", "'", ":", "¦", "|", "‖" };
    public static readonly string[] Bone = { " ", ".", ":", "=", "▒", "▓", "█" };
    public static readonly string[] Feather = { " ", ".", "v", "V", "W", "▼" };
}
