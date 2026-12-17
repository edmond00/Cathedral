#nullable disable
using System.Numerics;
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.PortraitArt;

/// <summary>What a sub-pixel of hair needs for its shade and its glyph.</summary>
public struct HairPx
{
    public Vector2 Flow;   // the strands' direction on screen
    public float Strand;   // 0..1 across the strands: light and dark locks
    public float Curl;     // a curl's phase (curly), the wave's side (wavy)
    public Vector3 N;      // a normal, for hair that is not sculpted
    public float Fade;     // 1 deep in a beard, falling to 0 at its ragged upper edge
    public float Ao;
}

public enum Strands { Straight, Wavy, Curly, Stubble }

/// <summary>
/// How a sitter's hair is worn: the cap on the skull (sculpted, cut at the hairline), the mass falling
/// behind the neck, the curtains over the shoulders, a fringe, a beard. The style is the seed's; the
/// shape argument picks among the styles of its shape and sets how the strands are drawn.
/// </summary>
public sealed class HairPlan
{
    public string Name;
    public Strands Shape, BeardShape = Strands.Stubble;
    public Vector3 CapC, CapR;
    public float Front, Recede, Bald, Part, Len, Width, Flare, Sway, Freq, Phase;
    public bool Slick, HasBack, HasCurtains, HasFringe;
    /// <summary>Cut level all round (a bowl), not hanging in points.</summary>
    public bool Blunt;
    public int FringeKind;
    public float FringeLen, FringeSide;
    public int Beard; // 0 none, 1 stubble, 2 full, 3 moustache, 4 goatee
    float _curl;

    static readonly (string name, int m, int f)[] StraightStyles =
        { ("cropped", 30, 8), ("bob", 6, 22), ("long", 12, 35), ("slicked", 20, 10), ("shorn", 18, 8), ("veil", 4, 17), ("bowl", 14, 10), ("tonsure", 12, 0) };
    static readonly (string name, int m, int f)[] WavyStyles =
        { ("tousled", 30, 12), ("shoulder waves", 20, 30), ("long waves", 10, 35), ("swept", 30, 13), ("bowl", 10, 6), ("tonsure", 10, 0) };
    static readonly (string name, int m, int f)[] CurlyStyles =
        { ("cropped curls", 35, 12), ("cloud", 25, 30), ("ringlets", 10, 38), ("coils", 30, 20), ("tonsure", 8, 0) };

    public static HairPlan Of(Genome g, Shape s, HumanArgs a)
    {
        var h = new HairPlan();
        var styles = a.HairShape switch { HairShape.Straight => StraightStyles, HairShape.Wavy => WavyStyles, _ => CurlyStyles };
        int total = styles.Sum(t => a.Sex == Sex.M ? t.m : t.f);
        float pick = g.Style / 100f * total;
        string name = styles[^1].name;
        foreach (var t in styles) { pick -= a.Sex == Sex.M ? t.m : t.f; if (pick < 0) { name = t.name; break; } }
        h.Name = name;
        h.Shape = a.HairShape switch { HairShape.Straight => Strands.Straight, HairShape.Wavy => Strands.Wavy, _ => Strands.Curly };
        h.Part = g.Part;
        h.Front = -0.8f - 0.06f * g.Forehead;
        h.Recede = s.Recede;
        h.Bald = s.Bald;
        h.Freq = g.WaveFreq;
        h.Phase = g.HairLen * 6.28f;
        h.Sway = h.Shape == Strands.Wavy ? 0.55f : h.Shape == Strands.Curly ? 0.3f : 0.07f;
        float vol = 0.06f + 0.06f * g.HairVol;
        h.HasFringe = g.Fringe;
        h.FringeLen = g.FringeLen;
        h.FringeKind = (int)(g.FringeLen * 3) % 3;
        h.FringeSide = g.Part >= 0 ? 1 : -1;
        switch (name)
        {
            case "cropped": vol = 0.04f + 0.03f * g.HairVol; h.HasFringe &= g.FringeLen < 0.4f; break;
            case "shorn": vol = 0.015f; h.HasFringe = false; h.Shape = Strands.Stubble; break;
            case "slicked": vol = 0.05f; h.Slick = true; h.HasFringe = false; break;
            case "bob": h.HasBack = true; h.HasCurtains = true; h.Len = 1.0f + 0.3f * g.HairLen; h.Width = 0.22f; h.Flare = 0.05f; break;
            case "long": h.HasBack = true; h.HasCurtains = g.Curtains; h.Len = 2.3f + 1.0f * g.HairLen; h.Width = 0.24f; h.Flare = 0.1f; break;
            case "veil": h.HasBack = true; h.HasCurtains = true; h.Len = 3.3f + 0.6f * g.HairLen; h.Width = 0.3f; h.Flare = 0.05f; h.Part = 0; h.HasFringe = false; break;
            case "tousled": vol = 0.12f + 0.06f * g.HairVol; h.HasFringe = true; h.FringeKind = 2; break;
            case "shoulder waves": h.HasBack = true; h.HasCurtains = true; h.Len = 1.7f + 0.5f * g.HairLen; h.Width = 0.3f; h.Flare = 0.25f; vol = 0.12f; break;
            case "long waves": h.HasBack = true; h.HasCurtains = g.Curtains; h.Len = 2.6f + 0.9f * g.HairLen; h.Width = 0.32f; h.Flare = 0.3f; vol = 0.14f; break;
            case "swept": vol = 0.13f; h.Slick = true; h.HasFringe = false; break;
            case "cropped curls": vol = 0.1f + 0.05f * g.HairVol; break;
            case "coils": vol = 0.05f; h.HasFringe = false; break;
            case "cloud": vol = 0.38f + 0.25f * g.HairVol; h.HasFringe = false; h.HasBack = true; h.Len = 0.7f + 0.5f * g.HairLen; h.Width = 0.5f; h.Flare = 0.2f; break;
            // The cut of a page or a squire: a level fringe at the brow, the rest level just under the ears.
            case "bowl": vol = 0.1f + 0.03f * g.HairVol; h.HasBack = true; h.HasCurtains = true; h.Blunt = true; h.Len = 0.62f + 0.18f * g.HairLen; h.Width = 0.2f; h.Flare = 0;
                h.HasFringe = true; h.FringeKind = 0; h.FringeLen = 0.75f + 0.25f * g.FringeLen; h.Part = 0; break;
            // A monk's corona: the crown shaven, a ring of short hair left round it, a level fringe.
            case "tonsure": vol = 0.035f; h.Bald = MathF.Max(h.Bald, 0.26f + 0.08f * g.HairVol); h.HasFringe = g.Fringe; h.FringeKind = 0; h.FringeLen = 0.3f; break;
            case "ringlets": h.HasBack = true; h.HasCurtains = true; h.Len = 2.0f + 1.0f * g.HairLen; h.Width = 0.3f; h.Flare = 0.3f; vol = 0.16f; break;
        }
        // Thinner with age: the volume goes before the colour does.
        vol *= 1 - 0.5f * s.Thin;
        h.CapC = new Vector3(0, -0.36f - 0.4f * MathF.Max(0, vol - 0.2f), -0.08f);
        h.CapR = new Vector3(1.05f + vol, 1.12f + vol * 0.9f, 1.13f + vol);
        h._curl = 7 + 3 * g.WaveFreq;

        if (a.Sex == Sex.M)
        {
            int b = g.Beard;
            bool grown = a.AgeValue > 0.25f;
            h.Beard = !grown ? (b < 15 ? 1 : 0) : b < 20 ? 1 : b < 40 ? 2 : b < 54 ? 3 : b < 64 ? 4 : 0;
            h.BeardShape = h.Beard == 1 ? Strands.Stubble : h.Shape == Strands.Stubble ? Strands.Straight : h.Shape;
            if (h.Beard == 2 && h.Shape == Strands.Straight) h.BeardShape = Strands.Wavy;
        }
        return h;
    }

    // ── The cap ──

    float Hairline(Vector3 p, Noise nz)
    {
        float phi = MathF.Atan2(MathF.Abs(p.X), p.Z - CapC.Z);
        float y = Front - Recede;
        y += (-0.02f - y) * Look.Smooth(0.45f, 1.05f, phi);                 // down the temple to above the ear
        y += 0.2f * Look.Smooth(0.85f, 1.0f, phi) * Look.Smooth(1.3f, 1.1f, phi); // a sideburn before the ear
        y += (0.78f + 0.02f) * Look.Smooth(1.65f, 2.35f, phi);               // round the ear to the nape
        y -= Recede * 1.6f * MathF.Exp(-MathF.Pow((phi - 0.62f) / 0.22f, 2)); // temples recede
        y += 0.035f * (nz.Fbm(p.X * 6 + 5, p.Z * 6, 2) - 0.5f);
        return y;
    }

    public bool OnCap(Vector3 p, Noise nz)
    {
        if (p.Y > Hairline(p, nz)) return false;
        if (Bald > 0)
        {
            float phi = MathF.Atan2(MathF.Abs(p.X), p.Z - CapC.Z);
            float top = -1.55f + 1.0f * Bald + 0.25f * Look.Smooth(1.6f, 2.6f, phi) + 0.06f * (nz.Fbm(p.X * 5, p.Z * 5) - 0.5f);
            if (p.Y < top && phi < 2.4f) return false;
        }
        return true;
    }

    public HairPx CapFlow(Vector3 p, M3 rot, Noise nz)
    {
        var h = new HairPx { Ao = 1 };
        var crown = new Vector3(Part, -1.45f, Slick ? -0.9f : 0.1f);
        Vector3 d = Slick ? new Vector3(0.15f * p.X, -0.6f, -1f) : p - crown;
        var nrm = Vector3.Normalize(new Vector3((p.X - CapC.X) / (CapR.X * CapR.X), (p.Y - CapC.Y) / (CapR.Y * CapR.Y), (p.Z - CapC.Z) / (CapR.Z * CapR.Z)));
        d += new Vector3(0, Slick ? 0 : 0.5f, 0);
        d -= nrm * Vector3.Dot(d, nrm);
        float along = (p - crown).Length();
        float across = MathF.Atan2(p.X - crown.X, p.Z - crown.Z);
        var v = rot * d;
        var flow = new Vector2(v.X, v.Y);
        if (flow.LengthSquared() < 1e-6f) flow = new Vector2(0, 1);
        flow = Vector2.Normalize(flow);
        Wave(ref h, ref flow, along * 4, across, nz, p.X, p.Y + p.Z);
        h.Flow = flow;
        return h;
    }

    void Wave(ref HairPx h, ref Vector2 flow, float along, float across, Noise nz, float nx, float ny)
    {
        if (Shape == Strands.Wavy)
        {
            float a = Sway * MathF.Sin(along * Freq * 2.2f + across * 3 + Phase);
            flow = Rotate(flow, a);
            h.Curl = MathF.Cos(along * Freq * 2.2f + across * 3 + Phase);
        }
        h.Strand = 0.5f + 0.5f * MathF.Sin(across * 26 + 5 * nz.Fbm(nx * 3, ny * 3, 2));
        // Locks: the strands gather, and the gaps between the gatherings fall dark.
        float lockN = nz.Fbm(across * 3.5f + 17, along * 0.6f + nx, 2);
        h.Strand *= 0.35f + 0.65f * Look.Smooth(0.3f, 0.65f, lockN);
        if (Shape == Strands.Curly)
        {
            var (d1, d2, _) = nz.Voronoi(nx * _curl + 31, ny * _curl);
            h.Curl = Math.Clamp(d1 * 1.6f, 0, 1);
            h.Strand = 0.35f + 0.65f * (1 - h.Curl) * Look.Smooth(0, 0.25f, d2 - d1);
        }
        if (Shape == Strands.Stubble) h.Strand = 0.4f + 0.6f * nz.H((int)(nx * 60), (int)(ny * 60));
    }

    static Vector2 Rotate(Vector2 v, float a) { float c = MathF.Cos(a), s = MathF.Sin(a); return new(v.X * c - v.Y * s, v.X * s + v.Y * c); }

    // ── The mass behind the neck ──

    public bool Back(float vx, float vy, Noise nz, out HairPx h)
    {
        h = default;
        if (!HasBack) return false;
        float capW = CapR.X;
        if (vy < -0.5f || vy > Len + 0.2f) return false;
        float half;
        if (vy < 0.3f) half = capW * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((vy - 0.3f) / 1.4f, 2)));
        else half = capW * (1 + Flare * Look.Smooth(0.3f, Len, vy)) + Width * 0.5f * Look.Smooth(0.3f, 1.2f, vy);
        float sway = Sway * 0.25f * MathF.Sin(vy * Freq * 3 + Phase);
        float x = vx - sway;
        float bottom = Len - 0.25f * nz.Fbm(vx * 3 + 7, 1.3f, 3) - 0.35f * (x / MathF.Max(0.1f, half)) * (x / MathF.Max(0.1f, half));
        if (MathF.Abs(x) > half || vy > bottom) return false;
        float u = x / half;
        h.N = Vector3.Normalize(new Vector3(u * 0.8f, -0.2f, MathF.Sqrt(MathF.Max(0.05f, 1 - u * u * 0.64f))));
        var flow = Vector2.Normalize(new Vector2(0.25f * u + Sway * MathF.Cos(vy * Freq * 3 + Phase) * 0.6f, 1));
        Wave(ref h, ref flow, vy * 2, x * 2, nz, vx, vy);
        h.Flow = flow;
        h.Ao = 0.75f - 0.2f * Look.Smooth(0.8f, 0.2f, MathF.Abs(u));
        return true;
    }

    // ── Curtains over the shoulders ──

    public bool Curtain(float vx, float vy, float yaw, Noise nz, out HairPx h)
    {
        h = default;
        if (!HasCurtains || vy < -0.45f || vy > Len + 0.1f) return false;
        for (int sd = -1; sd <= 1; sd += 2)
        {
            float x0 = sd * 0.97f * MathF.Cos(yaw) + 0.05f * MathF.Sin(yaw);
            float t = Look.Smooth(-0.45f, Len, vy);
            float sway = Sway * 0.18f * MathF.Sin(vy * Freq * 3.2f + Phase + sd);
            float cx = x0 + sd * (0.06f + 0.18f * t + Flare * 0.4f * t) + sway;
            float half = Width * (0.55f + 0.5f * Look.Smooth(-0.45f, 0.6f, vy)) + 0.15f * Flare * t;
            float bottom = Len - 0.3f * nz.Fbm(vx * 4 + sd * 13, 2.1f, 3);
            float x = vx - cx;
            if (MathF.Abs(x) > half || vy > bottom) continue;
            float u = x / half;
            h.N = Vector3.Normalize(new Vector3(u * 0.85f, 0.05f, MathF.Sqrt(MathF.Max(0.05f, 1 - u * u * 0.7f))));
            var flow = Vector2.Normalize(new Vector2(sd * 0.12f + Sway * 0.6f * MathF.Cos(vy * Freq * 3.2f + Phase + sd), 1));
            Wave(ref h, ref flow, vy * 2.4f, x * 3 + sd, nz, vx + sd * 7, vy);
            h.Flow = flow;
            h.Ao = 0.95f;
            return true;
        }
        return false;
    }

    // ── A fringe over the forehead ──

    public bool FringeOn(Vector3 p, Noise nz, M3 rot, out HairPx h)
    {
        h = default;
        if (p.Z < 0.35f || MathF.Abs(p.X) > 0.92f) return false;
        if (p.Y < Hairline(p, nz) - 0.05f) return false;
        float jag = 0.05f * (nz.Fbm(p.X * 12, 3.3f, 2) - 0.5f) + 0.035f * MathF.Abs(MathF.Sin(p.X * 22));
        float bottom = FringeKind switch
        {
            0 => -0.38f + 0.2f * FringeLen,                                         // blunt
            1 => -0.62f + 0.55f * Look.Smooth(-0.7f, 0.7f, p.X * FringeSide),        // swept across one eye
            _ => -0.6f + 0.45f * MathF.Abs(p.X) * (0.6f + 0.4f * FringeLen),         // parted curtains
        } + jag;
        if (p.Y > bottom) return false;
        h.Ao = 0.9f;
        var d = FringeKind == 1 ? new Vector3(-FringeSide * 0.8f, 1, 0.1f) : FringeKind == 2 ? new Vector3(MathF.Sign(p.X) * 0.4f, 1, 0.1f) : new Vector3(0, 1, 0.05f);
        var v = rot * d;
        var flow = Vector2.Normalize(new Vector2(v.X, v.Y));
        Wave(ref h, ref flow, p.Y * 6, p.X * 2, nz, p.X, p.Y);
        h.Flow = flow;
        return true;
    }

    // ── The beard ──

    public bool BeardOn(Vector3 p, Shape s, Noise nz, out HairPx h)
    {
        h = default;
        if (Beard == 0 || p.Z < 0.05f) return false;
        float fl = s.FaceLen, mY = s.MouthY * fl, mw = 0.27f * s.MouthW;
        // The beard's upper edge on the cheeks wanders and breaks into points: never a ruled line.
        float edge = 0.32f + 0.25f * (1 - Look.Smooth(0.25f, 0.85f, MathF.Abs(p.X)))
                     + 0.08f * (nz.Fbm(p.X * 9 + 3, 1.3f, 2) - 0.5f) + 0.03f * MathF.Abs(MathF.Sin(p.X * 47));
        float tipY = 0.4f * s.NoseLen + s.TipDrop;
        bool lipZone = MathF.Abs(p.X) < mw * 1.02f && p.Y > mY - 0.045f - 0.065f * s.LipU && p.Y < mY + 0.06f + 0.08f * s.LipL;
        bool moustache = MathF.Abs(p.X) < mw * 1.15f && p.Y > tipY + 0.09f && p.Y < mY - 0.04f - 0.04f * s.LipU + 0.02f * MathF.Abs(p.X) / mw;
        bool on = Beard switch
        {
            1 or 2 => !lipZone && (p.Y > edge && p.Y > tipY + 0.06f || moustache),
            3 => moustache,
            _ => moustache || (!lipZone && MathF.Abs(p.X) < 0.2f + 0.05f * (p.Y - mY) && p.Y > mY + 0.06f),
        };
        if (Beard == 1 && moustache) on = true;
        if (!on) return false;
        float d = 0.02f * (nz.Fbm(p.X * 14, p.Y * 14, 2) - 0.5f);
        if (Beard == 2 && p.Y < 0.38f + d && MathF.Abs(p.X) > 0.6f) return false;
        h.Ao = 0.95f;
        h.Fade = moustache ? 1 : Look.Smooth(0, 0.14f, p.Y - edge);
        float side = p.X >= 0 ? 1 : -1;
        h.Flow = moustache ? Vector2.Normalize(new Vector2(side * 0.9f, 0.5f)) : Vector2.Normalize(new Vector2(side * 0.25f, 1));
        h.Strand = 0.5f + 0.5f * MathF.Sin(p.X * 60 + 4 * nz.Fbm(p.X * 5, p.Y * 5, 2));
        if (BeardShape == Strands.Curly) { var (d1, _, _) = nz.Voronoi(p.X * 20, p.Y * 20); h.Curl = Math.Clamp(d1 * 1.6f, 0, 1); }
        if (BeardShape == Strands.Stubble) h.Strand = 0.3f + 0.7f * nz.H((int)(p.X * 90 + 300), (int)(p.Y * 90 + 300));
        return true;
    }
}

/// <summary>
/// The glyphs of hair: per cell, the strands' direction (averaged as an axis, so up and down agree),
/// the light, the curl; then one lit stamp a cell, chosen by how the strands are drawn.
/// </summary>
public sealed class HairStamps
{
    readonly Canvas _c;
    readonly Dictionary<(int, byte), Acc> _acc = new();
    sealed class Acc { public float C2, S2, L, Curl, Fx; public int N; public Strands Shape; }

    public HairStamps(Canvas c) { _c = c; }

    public void Add(int px, int py, byte mat, Vector2 flow, float l, float curl, Strands shape)
    {
        int cx = px / Canvas.S, cy = py / Canvas.S;
        var key = (cy * _c.W + cx, mat);
        if (!_acc.TryGetValue(key, out var a)) _acc[key] = a = new Acc();
        float ang = MathF.Atan2(flow.Y, flow.X);
        a.C2 += MathF.Cos(2 * ang); a.S2 += MathF.Sin(2 * ang); a.L += l; a.Curl += curl; a.N++; a.Shape = shape;
    }

    public void Apply(bool dark)
    {
        foreach (var ((cell, mat), a) in _acc)
        {
            if (a.N < 6) continue;
            int cx = cell % _c.W, cy = cell / _c.W;
            float ang = 0.5f * MathF.Atan2(a.S2, a.C2) * 180 / MathF.PI; // -90..90, 0 horizontal, y down
            float deg = ang < 0 ? ang + 180 : ang;                       // 0..180
            float curl = a.Curl / a.N, L = a.L / a.N;
            uint h = Noise.Hash(cx, cy, _c.Seed ^ 0x77u);
            char ch = a.Shape switch
            {
                Strands.Straight => deg > 72 && deg < 108 ? ((h & 3) == 0 ? '¦' : '|') : deg >= 108 && deg < 160 ? '/' : deg > 20 && deg <= 72 ? '\\' : '-',
                Strands.Wavy => deg > 65 && deg < 115 ? (curl > 0 ? ')' : '(') : deg >= 115 && deg < 160 ? ((h & 1) == 0 ? '/' : 'ʃ') : deg > 20 && deg <= 65 ? '\\' : ((h & 1) == 0 ? '~' : '≈'),
                Strands.Curly => Curl(curl, L, h),
                _ => ".,:'`"[(int)(h % 5)],
            };
            _c.StampLit(mat, cx, cy, ch, 0.85f + 0.15f * (h & 1));
        }
    }

    static char Curl(float curl, float l, uint h)
    {
        if (curl < 0.3f) return l > 0.35f ? '@' : 'o';
        if (curl < 0.6f) return "eø69&%"[(int)(h % 6)];
        return "c()ɔ°"[(int)(h % 5)];
    }
}
