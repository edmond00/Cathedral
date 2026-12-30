#nullable disable
namespace Cathedral.Game.AreaArt;

/// <summary>
/// <b>The sign of a faith</b>: what an altar bears, what a priest wears at the throat or carries on a
/// staff, what is cut on a tomb. Every world's faiths are made up, so their signs are too: a head
/// (a ring, a crescent, a flame, an eye…), on a stem or none, over a foot, drawn from a seed.
///
/// <para><b>It is never a cross, by the way it is made</b>, and no part added here may make it one: nothing
/// ever crosses a stem or stands out at both its sides, nothing is crossed with anything, and no head has
/// arms. The signs of the other faiths of our own world are kept out the same way: a head
/// has seven or nine rays, never five or six; a crescent has no star in it; a ring never stands on a stem with arms.
/// The game showed a stone cross in every square and at every priest's throat, and it read as
/// Christianity's, which none of its faiths is.</para>
///
/// <para>A sign is a distance: <see cref="Sd"/> at a point of its own square (-1..1, y down, its foot at
/// 1), negative inside. The kit that draws it decides the size, the material and the light, so the same
/// sign can be cut in stone, cast as a pendant or inked on a page. The same seed is the same sign.</para>
/// </summary>
public sealed class Sign
{
    enum Head { Ring, DottedRing, TwinRings, Crescent, Arch, Lozenge, Triangle, Eye, Spiral, Rays, Flame, Trident, Beads, Leaf, Hourglass }
    enum Stem { None, Plain, Knopped, Forked, Wavy }
    enum Foot { None, Bar, Steps, Disc, Bowl }

    const int Heads = 15;

    readonly Head _head;
    readonly Stem _stem;
    readonly Foot _foot;
    readonly int _rays;
    readonly float _w;

    /// <summary>What it is, in a few words, for a picture's caption.</summary>
    public string Name { get; }

    Sign(uint seed, bool pendant)
    {
        var r = new Rng(seed ^ 0x51674EUL);
        _head = (Head)r.I(0, Heads);
        _stem = (Stem)r.I(0, 5);
        _foot = (Foot)r.I(0, 5);
        _rays = r.Pick(7, 9);
        _w = r.R(0.085f, 0.115f);
        // Worn or carried, it is all head: a stem and a foot are lost at that size.
        if (pendant) { _stem = Stem.None; _foot = Foot.None; }
        // A stem in a bowl is an anchor, which was a hidden cross once; and a stem stands on something.
        if (_stem != Stem.None && _foot == Foot.Bowl) _foot = Foot.Disc;
        if (_stem != Stem.None && _foot == Foot.None) _foot = Foot.Steps;
        if (_head == Head.Arch) _stem = Stem.None;
        Name = _head switch
        {
            Head.Ring => "a ring", Head.DottedRing => "a ring with a point in it", Head.TwinRings => "two rings", Head.Crescent => "a crescent",
            Head.Arch => "an arch over a point", Head.Lozenge => "a lozenge", Head.Triangle => "a triangle", Head.Eye => "an eye", Head.Spiral => "a spiral",
            Head.Rays => $"a star of {_rays} rays", Head.Flame => "a flame", Head.Trident => "a trident", Head.Beads => "three beads", Head.Leaf => "a leaf",
            _ => "an hourglass",
        };
    }

    /// <summary>The sign a seed draws, whole: a head, its stem and its foot.</summary>
    public static Sign Of(uint seed) => new(seed, false);

    /// <summary>The same sign as it is worn or carried: the head alone, filling its square.</summary>
    public static Sign Worn(uint seed) => new(seed, true);

    /// <summary>
    /// A sign small enough to be one character: cut on a tomb, set on a cloth, struck at the foot of a
    /// seal. Each is in the game's fonts.
    /// </summary>
    public static char Glyph(uint seed) => Glyphs[(int)(new Rng(seed ^ 0x61F9UL).Next() % (ulong)Glyphs.Length)];
    public static readonly char[] Glyphs = { '☉', '☽', '∴', '◊', 'ψ', 'Ω', '◉', '∞' };

    // ── The shape ──

    /// <summary>The distance to the sign at a point of its square, negative inside; <paramref name="grow"/> thickens every line of it.</summary>
    public float Sd(float x, float y, float grow = 0)
    {
        if (_stem == Stem.None && _foot == Foot.None) return HeadSd(x, y, 0.82f, _w * 1.7f) - grow;
        float hy = _stem == Stem.None ? 0.02f : -0.42f, hr = _stem == Stem.None ? 0.66f : 0.5f;
        float d = HeadSd(x, y - hy, hr, _w * 1.15f);
        float y0 = hy + hr, y1 = 0.88f, w = _w * 0.75f;
        if (_head is Head.Crescent) y0 = hy + hr * 0.75f;
        switch (_stem)
        {
            case Stem.Plain: d = MathF.Min(d, Seg(x, y, 0, y0, 0, y1) - w); break;
            case Stem.Knopped:
                d = MathF.Min(d, Seg(x, y, 0, y0, 0, y1) - w);
                d = MathF.Min(d, Len(x, y - (y0 + y1) / 2) - 0.14f);
                break;
            case Stem.Forked:
                d = MathF.Min(d, Seg(MathF.Abs(x), y, 0, y0, 0.26f, y1) - w);
                break;
            case Stem.Wavy:
            {
                float t = Math.Clamp((y - y0) / (y1 - y0), 0, 1), sx = 0.1f * MathF.Sin(t * MathF.PI * 2);
                d = MathF.Min(d, MathF.Max(MathF.Abs(x - sx) - w, MathF.Max(y0 - y, y - y1)));
                break;
            }
        }
        d = MathF.Min(d, _foot switch
        {
            Foot.Bar => Box(x, y - 0.92f, 0.42f, 0.08f),
            Foot.Steps => MathF.Min(Box(x, y - 0.94f, 0.5f, 0.06f), Box(x, y - 0.84f, 0.28f, 0.07f)),
            Foot.Disc => Len(x, y - 0.84f) - 0.16f,
            // A bowl it stands in: the lower half of a ring.
            Foot.Bowl => MathF.Max(MathF.Abs(Len(x, y - 0.6f) - 0.34f) - _w * 0.8f, 0.6f - y),
            _ => 9f,
        });
        return d - grow;
    }

    /// <summary>How far down its square it reaches, 1 the foot: where what bears it meets it.</summary>
    public float Low
    {
        get
        {
            for (float y = 1; y > 0; y -= 0.04f)
                for (float x = 0; x < 1; x += 0.05f)
                    if (Sd(x, y) <= 0 || Sd(-x, y) <= 0) return y;
            return 0;
        }
    }

    float HeadSd(float x, float y, float r, float w)
    {
        float ax = MathF.Abs(x), l = Len(x, y);
        switch (_head)
        {
            case Head.Ring: return MathF.Abs(l - (r - w)) - w;
            case Head.DottedRing: return MathF.Min(MathF.Abs(l - (r - w)) - w, l - r * 0.3f);
            case Head.TwinRings:
                return MathF.Min(MathF.Abs(Len(x, y + r * 0.42f) - (r * 0.56f - w)) - w, MathF.Abs(Len(x, y - r * 0.42f) - (r * 0.56f - w)) - w);
            case Head.Crescent: return MathF.Max(l - r, r * 0.82f - Len(x, y + r * 0.42f));            // its horns up
            case Head.Arch:
            {
                // An arch on its two legs, a point under it.
                float top = MathF.Abs(Len(x, y + r * 0.2f) - (r * 0.78f - w)) - w;
                float legs = Box(ax - (r * 0.78f - w), y - r * 0.4f, w, r * 0.6f);
                return MathF.Min(MathF.Min(MathF.Max(top, y + r * 0.2f), legs), Len(x, y + r * 0.08f) - r * 0.24f);
            }
            case Head.Lozenge:
            {
                float d = (ax * 1.25f + MathF.Abs(y) - r) / 1.6f;
                return MathF.Min(MathF.Max(d, -d - w * 1.7f), l - r * 0.2f);
            }
            case Head.Triangle:
            {
                float d = MathF.Max((ax * 1.732f - (y + r)) / 2f, y - r * 0.72f);
                return MathF.Max(d, -d - w * 1.8f);
            }
            case Head.Eye:
            {
                float a = r * 1.02f, h = r * 0.62f, rr = (a * a + h * h) / (2 * h);
                float d = MathF.Max(Len(x, y - (rr - h)) - rr, Len(x, y + (rr - h)) - rr);
                return MathF.Min(MathF.Max(d, -d - w * 1.4f), l - r * 0.26f);
            }
            case Head.Spiral:
            {
                // An arm wound twice from its middle.
                float a = MathF.Atan2(y, x), pitch = r / 2.15f, best = 9;
                for (int k = 0; k < 3; k++)
                {
                    float turn = (a + MathF.PI) / (2 * MathF.PI) + k;
                    if (turn > 2.1f) continue;
                    best = MathF.Min(best, MathF.Abs(l - turn * pitch));
                }
                return best - w * 0.9f;
            }
            case Head.Rays:
            {
                float seg = 2 * MathF.PI / _rays, a = MathF.Atan2(x, -y);
                a = MathF.Abs(a - MathF.Round(a / seg) * seg);
                float px = l * MathF.Cos(a), py = l * MathF.Sin(a);
                float ray = MathF.Max(py - w * 1.25f * MathF.Max(0, 1.15f - px / r), px - r);
                return MathF.Min(ray, l - r * 0.4f);
            }
            case Head.Flame:
            {
                // A drop drawn up to a point, leaning, with its heart cut out.
                float t = Math.Clamp((r - y) / (2 * r), 0, 1), lean = r * 0.13f * MathF.Sin(t * 5.2f);
                float half = r * 0.72f * MathF.Pow(MathF.Max(0, MathF.Sin(MathF.PI * MathF.Pow(t, 0.62f))), 0.9f) * (1 - 0.35f * t);
                float d = MathF.Max(MathF.Abs(x - lean) - half, MathF.Abs(y) - r) * 0.75f;
                return MathF.Max(d, -(Len(x * 1.25f, y - r * 0.42f) - r * 0.26f));
            }
            case Head.Trident:
            {
                w *= 0.75f;
                // Three prongs rising from a bowl: nothing passes through the middle one.
                float bowl = MathF.Max(MathF.Abs(Len(x, y - r * 0.12f) - r * 0.62f) - w, r * 0.12f - y);
                float prongs = MathF.Min(Seg(ax, y, r * 0.62f, r * 0.12f, r * 0.62f, -r * 0.62f), Seg(x, y, 0, r * 0.7f, 0, -r * 0.88f)) - w;
                return MathF.Min(MathF.Min(bowl, prongs), MathF.Min(Len(ax - r * 0.62f, y + r * 0.7f), Len(x, y + r * 0.92f)) - w * 1.7f);
            }
            case Head.Beads:
                return MathF.Min(Len(x, y - r * 0.5f), Len(ax - r * 0.52f, y + r * 0.42f)) - r * 0.42f;
            case Head.Leaf:
            {
                float a = r * 0.6f, rr = (r * r + a * a) / (2 * a);
                float d = Len(ax + (rr - a), y) - rr;
                return MathF.Max(d, -(MathF.Max(ax - w * 0.45f, MathF.Abs(y) - r * 0.55f)));
            }
            default:
            {
                // An hourglass: two triangles tip to tip.
                float h = MathF.Abs(y);
                return MathF.Max((ax - h * 0.85f - w * 0.7f) * 0.76f, h - r);
            }
        }
    }

    static float Len(float x, float y) => MathF.Sqrt(x * x + y * y);
    static float Box(float x, float y, float hw, float hh)
    {
        float dx = MathF.Abs(x) - hw, dy = MathF.Abs(y) - hh;
        return MathF.Min(MathF.Max(dx, dy), 0) + Len(MathF.Max(dx, 0), MathF.Max(dy, 0));
    }
    static float Seg(float x, float y, float ax, float ay, float bx, float by)
    {
        float vx = bx - ax, vy = by - ay, k = vx * vx + vy * vy;
        float t = k <= 0 ? 0 : Math.Clamp(((x - ax) * vx + (y - ay) * vy) / k, 0, 1);
        return Len(x - ax - vx * t, y - ay - vy * t);
    }

    // ── Painted on an area's or a mind's canvas ──

    /// <summary>
    /// Paints it on a canvas in cells: centred on (<paramref name="cx"/>, <paramref name="cy"/>),
    /// <paramref name="half"/> cells from its middle to its edge, lit by <paramref name="light"/> (across, -1..1).
    /// </summary>
    public void Paint(Canvas c, byte mat, float cx, float cy, float half, Func<float, float> light, float yT = 0, float pT = 0)
    {
        // A line thinner than half a cell is lost by the converter: the smaller it is drawn, the bolder.
        float grow = MathF.Max(0, 0.42f / MathF.Max(0.5f, half) - _w * 0.8f);
        c.Paint((float x, float y, ref Px p) =>
        {
            float u = (x - cx) / half, v = (y - cy) / half;
            if (Sd(u, v, grow) > 0) return;
            p.M = mat; p.L = light(u); p.Y = yT; p.P = pT;
        }, cx - half * 1.1f - 1, cy - half * 1.1f - 1, cx + half * 1.1f + 1, cy + half * 1.1f + 1);
    }

    /// <summary>The seed of the sign of a place: one sign for all its areas where the place is known, the picture's own elsewhere.</summary>
    public static uint SeedOf(Canvas c) => c.Around.Salt != 0 ? c.Around.Salt : c.Sub("sign").U();
}
