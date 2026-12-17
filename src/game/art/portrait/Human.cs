#nullable disable
using System.Numerics;
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.PortraitArt;

public enum Sex { M, F }
public enum AgeBand { Young, Adult, Old }
public enum SkinColor { White, Bronze, Dark, Pink, Pale }
public enum EyeColor { Black, Mauve, Golden, Yellow, Purple }
public enum HairColor { Bronze, White, Grey, Black, Blond }
public enum HairShape { Curly, Wavy, Straight }
public enum EyeShape { Slanted, Round, Almond }
/// <summary>The cast of a face, drawn from the seed: the proportions the ordinary variation plays around.</summary>
public enum Visage { Oval, Long, Round, Square, Heart, Pear, Diamond, Narrow, Moon, Wedge }
/// <summary>How much of the picture the sitter fills: a small figure in its ground, down to a face cut by the frame.
/// <see cref="Shot.Extreme"/> is never drawn from a seed: cut down to an eye and a mouth, a face was no longer
/// read as one. Only tools/portrait_art forces it (<see cref="Overrides.Shot"/>). A distant or half figure is drawn
/// larger than its draw says (<see cref="Legibility.Pose"/>), so no sitter is a speck in its ground.</summary>
public enum Shot { Distant, Half, Bust, Close, Extreme }

/// <summary>What a player (or the game) says of a person: the seven arguments of the human generator.</summary>
public sealed record HumanArgs(Sex Sex, AgeBand Age, SkinColor Skin, EyeColor Eyes, HairColor Hair, HairShape HairShape, EyeShape EyeShape)
{
    /// <summary>Age on a continuous scale, 0 (about sixteen) to 1 (past seventy); null takes the band's anchor.</summary>
    public float? Age01 { get; init; }
    /// <summary>Hair turns toward grey as the age rises (the aging of a character in play); off, the colour is the argument's.</summary>
    public bool Greying { get; init; }

    public float AgeValue => Age01 ?? Age switch { AgeBand.Young => 0.12f, AgeBand.Adult => 0.45f, _ => 0.9f };
}

/// <summary>
/// The identity of a sitter: every proportion of the face and everything about how it is shown, drawn
/// from the seed alone. Nothing here reads the arguments, so one seed is one person whatever their age,
/// and the same seed with another age is the same person older.
/// </summary>
public sealed class Genome
{
    // The face, as z-scores (-1..1, bell-shaped).
    public float CranW, CranH, FaceLen, Jaw, Chin, ChinLen, Cheek, CheekY, Brow, EyeSep, EyeSize, EyeY, Tilt, NoseLen, NoseW,
        NoseProj, NoseHump, MouthW, LipU, LipL, MouthY, Ear, NeckLen, NeckW, Shoulder, Forehead, Fat, Bald, BrowArch, Lash;
    public float AsymEye, AsymBrow, AsymMouth;
    // How the sitter is shown.
    public float Yaw, Pitch, Roll, GazeX, GazeY, ScaleK, OffX, OffY, BodyTurn;
    public int Style, Expr, Beard, Moles, Catch;
    public float HairLen, HairVol, Part, FringeLen, WaveFreq, Sheen;
    public bool Fringe, Curtains, Freckles, ScleralShow;
    public float PupilK;
    public Hue LipHue, Accent;
    public float Flush;
    public Look.Rig Rig;
    public string RigName;
    public Backdrop.Kind Back;
    public bool CastShadow;
    public readonly List<string> Uncanny = new();
    public Vector2 MoleAt;
    // The second pass on variety: a cast of face, a build from gaunt (-1) to fat (+1), how far the ordinary
    // proportions stray, how much of the picture the sitter fills, a head leant hard to one side.
    public Visage Face;
    public float Build, Spread, ShotK, Lean;
    public Shot Shot;

    static readonly string[] Strange =
    {
        "wide-set eyes", "seam", "veins", "glowing eyes", "weeping glitch", "dissolving", "echo", "pupils", "averted stare", "no brows", "stillness",
    };

    public static Genome Of(uint seed)
    {
        var g = new Genome();
        var id = new Rng(seed * 0x9E3779B1u ^ 0x1D3A5u);
        float Z() => Look.Z(id);
        g.CranW = Z(); g.CranH = Z(); g.FaceLen = Z(); g.Jaw = Z(); g.Chin = Z(); g.ChinLen = Z(); g.Cheek = Z(); g.CheekY = Z();
        g.Brow = Z(); g.EyeSep = Z(); g.EyeSize = Z(); g.EyeY = Z(); g.Tilt = Z(); g.NoseLen = Z(); g.NoseW = Z(); g.NoseProj = Z();
        g.NoseHump = Z(); g.MouthW = Z(); g.LipU = Z(); g.LipL = Z(); g.MouthY = Z(); g.Ear = Z(); g.NeckLen = Z(); g.NeckW = Z();
        g.Shoulder = Z(); g.Forehead = Z(); g.Fat = Z(); g.Bald = Z(); g.BrowArch = Z(); g.Lash = Z();
        g.AsymEye = Z() * 0.5f; g.AsymBrow = Z() * 0.5f; g.AsymMouth = Z() * 0.5f;
        g.Freckles = id.Chance(0.25f); g.Moles = id.Chance(0.4f) ? 1 : 0;
        g.MoleAt = new Vector2(id.R(-0.6f, 0.6f), id.R(-0.1f, 0.9f));

        var pose = new Rng(seed * 0x85EBCA77u ^ 0x2C1B3u);
        bool frontal = pose.Chance(0.14f);
        g.Yaw = frontal ? pose.R(-0.06f, 0.06f) : (pose.Chance(0.5f) ? 1 : -1) * pose.R(0.18f, 0.62f);
        g.Pitch = pose.R(-0.12f, 0.14f);
        // The body turned further than the head, as a sitter is posed: the face comes back to the painter.
        g.BodyTurn = frontal ? pose.R(-0.1f, 0.1f) : MathF.Sign(g.Yaw) * pose.R(0.1f, 0.45f);
        g.Roll = pose.Chance(0.45f) ? pose.R(-0.13f, 0.13f) : 0;
        bool atViewer = pose.Chance(0.62f);
        g.GazeX = atViewer ? -MathF.Sin(g.Yaw) * 0.9f : pose.R(-0.8f, 0.8f);
        g.GazeY = atViewer ? 0 : pose.R(-0.4f, 0.5f);
        g.ScaleK = pose.R(-1, 1); g.OffX = pose.R(-1, 1); g.OffY = pose.R(-1, 1);
        g.Expr = pose.I(0, 6);
        g.Catch = pose.I(0, 4);
        g.PupilK = pose.R(0.36f, 0.5f);

        var hair = new Rng(seed * 0xC2B2AE3Du ^ 0x3E5F1u);
        g.Style = hair.I(0, 100);
        g.HairLen = hair.F(); g.HairVol = hair.F(); g.Part = hair.Chance(0.4f) ? 0 : hair.R(-0.45f, 0.45f);
        g.Fringe = hair.Chance(0.35f); g.FringeLen = hair.F(); g.Curtains = hair.Chance(0.6f);
        g.WaveFreq = hair.R(0.8f, 1.4f); g.Sheen = hair.R(0.5f, 1.2f);
        g.Beard = hair.I(0, 100);

        var show = new Rng(seed * 0x27D4EB2Fu ^ 0x4A7C1u);
        g.Rig = Look.Rig.Pick(show, out g.RigName);
        g.Flush = show.R(0, 1);
        g.Back = Backdrop.Pick(show);
        g.Accent = show.Chance(0.6f) ? Hue.Purple : show.Chance(0.6f) ? Hue.Gold : Hue.Grey;
        g.LipHue = show.Chance(0.6f) ? Hue.Purple : show.Chance(0.5f) ? Hue.Gold : Hue.Grey;
        g.CastShadow = show.Chance(0.3f);
        g.ScleralShow = show.Chance(0.15f);
        // One strange note, rarely two: the beauty is the face's, the unease is one detail.
        int n = show.Chance(0.2f) ? 2 : 1;
        while (g.Uncanny.Count < n)
        {
            string s = Strange[show.I(0, Strange.Length)];
            if (!g.Uncanny.Contains(s)) g.Uncanny.Add(s);
        }

        // A stream of its own, so everything above stays what it was for every seed.
        var form = new Rng(seed * 0x165667B1u ^ 0x5D2F3u);
        int fk = form.I(0, 100);
        g.Face = fk < 16 ? Visage.Oval : fk < 26 ? Visage.Long : fk < 36 ? Visage.Round : fk < 45 ? Visage.Square : fk < 55 ? Visage.Heart
               : fk < 64 ? Visage.Pear : fk < 73 ? Visage.Diamond : fk < 82 ? Visage.Narrow : fk < 91 ? Visage.Moon : Visage.Wedge;
        float bk = form.F();
        g.Build = bk < 0.13f ? -form.R(0.75f, 1f) : bk < 0.3f ? -form.R(0.3f, 0.7f) : bk < 0.64f ? form.R(-0.25f, 0.25f)
                : bk < 0.84f ? form.R(0.35f, 0.7f) : form.R(0.75f, 1f);
        g.Spread = form.Chance(0.3f) ? form.R(1.5f, 2.1f) : form.R(0.9f, 1.4f);
        int sk = form.I(0, 100);
        // A close shot stops short of cutting the brow and the chin: the head is still a head. What was an
        // extreme close-up (85 and over) is a close shot, its draw kept so that no other seed's face moves.
        g.Shot = sk < 14 ? Shot.Distant : sk < 30 ? Shot.Half : sk < 60 ? Shot.Bust : Shot.Close;
        g.ShotK = g.Shot switch
        {
            Shot.Distant => form.R(0.48f, 0.6f), Shot.Half => form.R(0.7f, 0.8f), Shot.Close => form.R(1.1f, 1.22f),
            _ => 1f,
        };
        g.Lean = form.Chance(0.14f) ? (form.Chance(0.5f) ? 1 : -1) * form.R(0.14f, 0.24f) : 0;
        return g;
    }

    public bool Has(string s) => Uncanny.Contains(s);
}

/// <summary>A genome read at an age, for a sex: the measures the sculpt and the paint use.</summary>
public sealed class Shape
{
    public float CranW, CranH, FaceLen, JawW, ChinW, ChinLen, CheekFull, CheekY, CheekBone, BrowRidge;
    public float EyeSep, EyeW, EyeH, EyeY, Tilt, LowerK, Skew, Epicanthus, Hood, Bags, IrisK;
    public float NoseLen, NoseW, NoseProj, TipDrop, Hump, MouthW, LipU, LipL, MouthY, Corner, Open;
    public float EarS, NeckLen, NeckW, ShoulderW, Jowl, Hollow, Wrinkle, Spots, Recede, Bald, Thin, Grey, Adam;
    public float BrowThick, BrowArch, BrowLift, Lash, Age;
    /// <summary>The width of the face under the cheekbones, as a factor; the flesh of a fat face and the hollows of a gaunt one, 0..1.</summary>
    public float MidW = 1, Fat, Gaunt, CheekOut;
    /// <summary>Where the neck meets the line of the shoulders, at the side: lower under a long face, so it keeps its neck.</summary>
    public float ShY => 1.12f + 0.42f * NeckLen + 1.2f * (FaceLen - 1f);

    /// <summary>What each cast of face moves, before the seed's own proportions are laid over it.</summary>
    readonly record struct Cast(float CranW = 0, float CranH = 0, float FaceLen = 0, float Jaw = 0, float Chin = 0, float ChinLen = 0,
        float CheekBone = 0, float CheekOut = 0, float Mid = 0, float Eye = 0, float Nose = 0, float Mouth = 0, float EyeSep = 0);

    /// <summary>How much longer than its skull is wide a head may be, crown to chin, before it is held back.</summary>
    public const float MaxLength = 1.55f;

    static Cast CastOf(Visage v) => v switch
    {
        Visage.Long => new(CranW: -0.05f, CranH: 0.04f, FaceLen: 0.12f, Jaw: -0.06f, Mid: -0.06f, Nose: 0.08f),
        Visage.Round => new(CranW: 0.08f, FaceLen: -0.12f, Jaw: 0.16f, Chin: 0.1f, ChinLen: -0.1f, Mid: 0.13f),
        Visage.Square => new(CranW: 0.03f, FaceLen: 0.03f, Jaw: 0.22f, Chin: 0.2f, ChinLen: -0.1f, Mid: 0.07f),
        Visage.Heart => new(CranW: 0.08f, CranH: 0.05f, Jaw: -0.17f, Chin: -0.09f, ChinLen: 0.1f, CheekBone: 0.18f, CheekOut: 0.04f, Mid: -0.08f),
        Visage.Pear => new(CranW: -0.12f, CranH: -0.08f, FaceLen: 0.03f, Jaw: 0.25f, Chin: 0.12f, Mid: 0.14f),
        Visage.Diamond => new(CranW: -0.08f, Jaw: -0.12f, Chin: -0.06f, ChinLen: 0.07f, CheekBone: 0.26f, CheekOut: 0.1f, Mid: -0.02f),
        Visage.Narrow => new(CranW: -0.09f, CranH: 0.03f, FaceLen: 0.13f, Jaw: -0.13f, Chin: -0.05f, Mid: -0.1f, Nose: 0.1f, EyeSep: -0.025f),
        Visage.Moon => new(CranW: 0.1f, FaceLen: -0.14f, Jaw: 0.26f, Chin: 0.14f, ChinLen: -0.1f, Mid: 0.2f, Eye: -0.025f, Nose: -0.05f, Mouth: -0.08f),
        Visage.Wedge => new(CranW: 0.1f, CranH: 0.12f, FaceLen: -0.06f, Jaw: -0.16f, Chin: -0.05f, Nose: -0.02f, Mouth: -0.06f),
        _ => default,
    };

    public static Shape Of(Genome g, HumanArgs a)
    {
        bool m = a.Sex == Sex.M;
        float age = a.AgeValue;
        float y = 1 - Look.Smooth(0.05f, 0.45f, age), o = Look.Smooth(0.5f, 1f, age);
        var s = new Shape { Age = age };
        var v = CastOf(g.Face);
        float z = g.Spread;                                              // how far this face strays from the common run
        float fat = Look.Smooth(0.15f, 1f, g.Build), gaunt = Look.Smooth(0.15f, 1f, -g.Build);
        s.Fat = fat; s.Gaunt = gaunt;
        s.MidW = 1 + v.Mid;
        s.CheekOut = v.CheekOut;
        s.CranW = 0.93f + 0.04f * z * g.CranW + v.CranW;
        s.CranH = 0.98f + (0.05f * g.CranH + 0.04f * g.Forehead) * z + v.CranH;
        s.FaceLen = (m ? 1.09f : 1.02f) + 0.06f * z * g.FaceLen - 0.025f * y + 0.03f * o + v.FaceLen;
        s.JawW = MathF.Max(0.44f, (m ? 0.82f : 0.7f) + 0.07f * z * g.Jaw - 0.03f * y + 0.03f * o + v.Jaw);
        s.ChinW = MathF.Max(0.11f, (m ? 0.34f : 0.29f) + 0.05f * z * g.Chin + v.Chin);
        s.ChinLen = (m ? 1.05f : 0.95f) + 0.08f * z * g.ChinLen + v.ChinLen;
        s.CheekFull = 1 + 0.1f * g.Fat + 0.05f * y - 0.3f * o + 0.35f * fat;
        s.CheekY = 0.03f * g.CheekY;
        s.CheekBone = 0.95f + 0.15f * z * g.Cheek + v.CheekBone + 0.12f * gaunt;
        s.BrowRidge = (m ? 0.15f : 0.07f) + 0.04f * g.Brow + 0.02f * o;

        s.EyeSep = 0.4f + 0.025f * z * g.EyeSep + (g.Has("wide-set eyes") ? 0.05f : 0) + v.EyeSep;
        s.EyeW = ((m ? 0.18f : 0.192f) * (Overrides.Style == SculptStyle.Organic ? 0.9f : 1f) + 0.016f * z * g.EyeSize + 0.004f * y + (g.Has("wide-set eyes") ? 0.015f : 0) + v.Eye)
                 * (1 - 0.07f * fat);
        // The opening as a share of the eye's width: an adult eye is a slit beside a child's.
        float h = a.EyeShape switch { EyeShape.Round => 0.47f, EyeShape.Almond => 0.42f, _ => 0.36f };
        s.EyeH = s.EyeW * h * (1 + 0.1f * z * g.EyeSize + 0.04f * y - 0.08f * o) * (1 - 0.25f * fat);
        s.EyeY = 0.02f + 0.025f * z * g.EyeY;
        s.Tilt = a.EyeShape switch { EyeShape.Slanted => 0.24f + 0.05f * g.Tilt, EyeShape.Almond => 0.08f + 0.05f * g.Tilt, _ => 0.02f * g.Tilt } - 0.05f * o;
        s.LowerK = a.EyeShape switch { EyeShape.Round => 0.85f, EyeShape.Almond => 0.55f, _ => 0.45f };
        s.Skew = a.EyeShape switch { EyeShape.Round => 0, EyeShape.Almond => -0.22f, _ => 0.15f };
        s.Epicanthus = a.EyeShape == EyeShape.Slanted ? 0.55f : 0;
        s.Hood = 0.12f + 0.12f * (1 - y) + 0.3f * o;
        s.Bags = MathF.Max(o, 0.45f * fat);
        s.IrisK = g.ScleralShow ? 0.64f : 0.84f;

        s.NoseLen = (m ? 1.14f : 1.04f) + 0.08f * z * g.NoseLen - 0.03f * y + 0.08f * o + v.Nose;
        s.NoseW = (m ? 1.1f : 0.95f) + 0.12f * z * g.NoseW - 0.02f * y + 0.08f * o + 0.1f * fat;
        s.NoseProj = 0.05f * z * g.NoseProj - 0.01f * y;
        s.TipDrop = 0.04f * o;
        s.Hump = MathF.Max(0, g.NoseHump) * (m ? 0.05f : 0.03f) * z;
        s.MouthW = 1.22f + 0.1f * z * g.MouthW + v.Mouth;
        s.LipU = ((m ? 0.9f : 1.15f) + 0.2f * z * g.LipU) * (1 + 0.1f * y - 0.4f * o) * (1 - 0.3f * gaunt);
        s.LipL = ((m ? 1.0f : 1.2f) + 0.2f * z * g.LipL) * (1 + 0.1f * y - 0.35f * o) * (1 - 0.25f * gaunt);
        s.MouthY = 0.66f + 0.03f * z * g.MouthY;
        s.Corner = -0.025f * o + (g.Expr == 1 ? 0.025f : 0);
        s.Open = g.Expr == 2 ? 0.035f : 0;

        s.EarS = 1 + 0.12f * z * g.Ear + 0.15f * o;
        s.NeckLen = 0.92f + 0.08f * g.NeckLen - 0.05f * o - 0.3f * fat + 0.08f * gaunt;
        s.NeckW = ((m ? 1.32f : 1.08f) + 0.06f * g.NeckW) * (1 + 0.85f * fat - 0.3f * gaunt);
        s.ShoulderW = (m ? 1.12f : 0.95f) + 0.07f * g.Shoulder + 0.24f * fat - 0.1f * gaunt;
        s.Jowl = MathF.Max(o, 0.7f * fat);
        s.Hollow = MathF.Max(o, 0.9f * gaunt);
        s.Wrinkle = Look.Smooth(0.3f, 1f, age);
        s.Spots = o;
        s.Recede = (m ? 0.18f * (1 + 0.6f * g.Bald) : 0.04f) * Look.Smooth(0.25f, 1f, age);
        s.Bald = m && g.Bald > 0.15f ? Look.Smooth(0.55f, 1f, age) * Math.Clamp((g.Bald + 0.2f) * 1.5f, 0, 1) : 0;
        s.Thin = 0.5f * o;
        s.Grey = a.Greying ? Look.Smooth(0.35f, 0.95f, age) : 0;
        s.Adam = m ? 1 : 0;
        s.BrowThick = ((m ? 0.05f : 0.034f) + 0.01f * g.Brow) * (1 + (m ? 0.2f : -0.25f) * o);
        s.BrowArch = (m ? 0.03f : 0.065f) + 0.02f * g.BrowArch;
        s.BrowLift = g.Expr == 3 ? 0.04f : g.Expr == 5 ? 0.05f : 0;
        s.Lash = (m ? 0.026f : 0.036f) + 0.006f * g.Lash;
        if (g.Expr == 4) s.Hood = MathF.Max(s.Hood, 0.45f);
        if (g.Expr == 5) s.IrisK = MathF.Min(s.IrisK, 0.66f);

        // No face much longer than its skull is wide. A narrow cast at the end of its spread came out more than
        // twice as long as wide, a face drawn and not a head lit. Past the cap the face still grows, at three
        // tenths. The length is the head rings' (crown to chin); only the face is shortened, never the skull.
        float crownH = 0.4f + 1.02f * s.CranH, chinK = 1.2f * (0.97f + 0.03f * s.ChinLen);
        float wide = 2 * 0.99f * s.CranW * (1 + 0.06f * fat - 0.03f * gaunt), len = crownH + chinK * s.FaceLen + 0.07f * fat;
        float most = MaxLength * wide;
        if (len > most) s.FaceLen = (most + (len - most) * 0.3f - crownH - 0.07f * fat) / chinK;
        return s;
    }
}

/// <summary>
/// The human portrait: a bust sculpted of ellipsoids and lit, its face painted on the sculpt in the
/// head's own frame (so a turned head foreshortens its eyes and mouth by itself), its hair a flow of
/// strokes, set against a dim backdrop in one hue, then handed to the area pictures' converter.
/// </summary>
public static class Humans
{
    // Parts of the sculpt.
    const byte Skin = 1, LipP = 2, EarP = 3, NoseP = 4, Ball = 5, BeardP = 6, Body = 7, Cap = 8;

    public static Art Draw(HumanArgs a, uint seed, int W, int H, out string notes)
    {
        var g = Genome.Of(seed);
        var s = Shape.Of(g, a);
        var c = new Canvas(W, H, seed);
        var nz = c.N;
        var r = c.Sub("paint");
        var info = new List<string>();

        // ── Composition ──
        float k = W / 80f;
        float scale = (21f + 1.4f * g.ScaleK) * k * MathF.Min(1, H / 80f);
        float ox = W / 2f - MathF.Sin(g.Yaw) * 7 * k + g.OffX * 2 * k;
        float oy = H * 0.43f + g.OffY * 1.5f * k;
        var sc = new Sculpt(c, ox, oy, scale, g.Roll);

        // ── Colour of the skin, the hair, the eyes ──
        var (skinL, skinY, skinP, shadeY, shadeP) = SkinTone(a.Skin);
        var (hairL, hairY, hairP, sheenHue) = HairTone(a.Hair, s.Grey);
        float hairBrowL = MathF.Min(hairL, 0.55f) * 0.8f + 0.04f;

        // ── Backdrop ──
        Hue accent = g.Accent;
        Backdrop.Paint(c, g.Back, c.Sub("backdrop"), ox, oy, scale * 1.25f, accent);
        info.Add(g.Back.ToString().ToLower());
        info.Add(g.RigName);

        // ── The sculpt ──
        var headRot = M3.RotY(g.Yaw) * M3.RotX(g.Pitch);
        var bodyRot = M3.RotY(g.Yaw * 0.35f + g.BodyTurn) * M3.RotX(g.Pitch * 0.2f);
        var body = sc.NewGroup(bodyRot, Vector3.Zero, 0.09f);
        BuildBody(body, s);
        var head = sc.NewGroup(headRot, Vector3.Zero, 0.06f);
        BuildHead(head, s, g, a);
        sc.Render(body, disp: p => BodyDents(p, s));
        sc.Render(head, disp: p => HeadDents(p, s, g));
        var hair = HairPlan.Of(g, s, a);
        Group cap = null;
        if (hair.CapR.X > 0)
        {
            cap = sc.NewGroup(headRot, Vector3.Zero, 0.05f);
            cap.Add(new Blob(Cap, 0, hair.CapC.Y, hair.CapC.Z, hair.CapR.X, hair.CapR.Y, hair.CapR.Z));
            sc.Render(cap, mask: p => hair.OnCap(p, nz));
        }
        sc.Normals();
        var cav = sc.Cavity(10, 0.35f, cap?.Id ?? 0);
        // The head's own shadows: the jaw's on the throat, the nose's on the cheek, the hair's on the brow.
        byte capId = cap?.Id ?? 0;
        var cast = sc.Shadows(g.Rig.Key, gid => gid == head.Id || (capId != 0 && gid == capId));
        info.Add(hair.Name);

        if (g.CastShadow)
        {
            float dx = -g.Rig.Key.X * 9 * k, dy = MathF.Max(-g.Rig.Key.Y, 0.1f) * 5 * k + 2 * k;
            Backdrop.Shadow(c, sc, dx, dy, 0.35f);
            info.Add("cast shadow");
        }

        // ── Materials ──
        byte mBg = 0;
        byte mHairBack = c.Mat("hair-back", Look.Shade, Style == SculptStyle.Organic ? Edge.None : Edge.Contour, 8, bg: 0.8f);
        var skinRamp = Overrides.SkinRamp switch
        {
            'B' => new[] { " ", "░", "▒", "▓", "█" },
            'C' => new[] { " ", ".", "·", ":", "∙", "•", "●" },
            'D' => new[] { " ", ".", ":", "=", "#", "▓", "█" },
            'E' => new[] { " ", ".", "·", "-", "=", "≡", "▒", "▓" },
            'F' => new[] { " ", "░", "░", "▒", "▒", "▓", "▓", "▓", "█", "█" },
            'G' => new[] { " ", "·", ":", "░", "▒", "▒", "▓", "▓", "█", "█" },
            'A' => Look.Skin,
            _ => new[] { " ", "░", "░", "▒", "▒", "▓", "▓", "▓", "█", "█" },
        };
        // Organic (the default): every part of the face in the skin's own ramp, no drawn outline, so
        // form is light and shade alone; toon draws the edges, the lids and the creases as lines.
        bool org = Style == SculptStyle.Organic;
        Edge skinEdge = org ? Edge.None : Edge.Contour;
        string[] lineR = org ? skinRamp : Look.Line;
        Edge lineE = org ? Edge.None : Edge.Linear;
        byte mBody = c.Mat("body", skinRamp, skinEdge, 2, bg: 0.85f);
        byte mHair = c.Mat("hair", Look.Shade, org ? Edge.None : Edge.Contour, 10, bg: 0.85f);
        byte mLoose = c.Mat("hair-loose", Look.Shade, Edge.None, 9, bg: 0.8f);
        byte mSkin = c.Mat("skin", skinRamp, skinEdge, 3, bg: 0.85f);
        byte mLip = c.Mat("lip", skinRamp, Edge.None, 4, bg: 0.9f);
        byte mInk = c.Mat("ink", Look.Line, Edge.Linear, 7, bg: 0.5f);
        byte mSclera = c.Mat("sclera", org ? skinRamp : Look.Sclera, org ? Edge.None : Edge.Contour, 6, bg: 0.7f);
        byte mIris = c.Mat("iris", org ? skinRamp : Look.Iris, Edge.None, 7, bg: 1f);
        byte mPupil = c.Mat("pupil", org ? skinRamp : Look.Pupil, Edge.None, 8, bg: 0.3f);
        byte mLid = c.Mat("lid", lineR, lineE, 9, bg: 0.6f);
        byte mBrow = c.Mat("brow", org ? Look.Shade : Look.Line, org ? Edge.None : Edge.Linear, 8, bg: 0.6f);
        byte mCrease = c.Mat("crease", lineR, lineE, 5, bg: 0.7f);
        byte mBeard = c.Mat("beard", Look.Shade, org ? Edge.None : Edge.Contour, 9, bg: 0.85f);
        byte mMouth = c.Mat("mouth", org ? skinRamp : Look.Pupil, Edge.None, 6, bg: 0.4f);
        byte mVein = c.Mat("vein", lineR, lineE, 4, bg: 0.8f);
        var stamps = new HairStamps(c);
        var rig = g.Rig;
        var (keyY, keyP) = Look.T(rig.KeyHue, rig.KeyTint);
        var (rimY, rimP) = Look.T(rig.RimHue, rig.RimTint);
        var (accY, accP) = Look.T(accent, 1);

        // ── Back hair: behind the neck and the shoulders ──
        int PW = c.PW, PH = c.PH;
        for (int py = 0; py < PH; py++)
            for (int px = 0; px < PW; px++)
            {
                int i = py * PW + px;
                byte grp = sc.Grp[i];
                var (vx, vy) = sc.View(px, py);
                // Long hair behind the head and the neck, where nothing is sculpted in front of it.
                if (grp == 0 && hair.Back(vx, vy, nz, out var hb))
                {
                    ShadeHair(ref c.Px[i], mHairBack, hb, hairL * 0.75f, hairY, hairP, sheenHue, rig, hair, g, 0.8f);
                    stamps.Add(px, py, mHairBack, hb.Flow, c.Px[i].L, hb.Curl, hair.Shape);
                }
            }

        // ── Body ──
        for (int i = 0; i < PW * PH; i++)
        {
            if (sc.Grp[i] != body.Id) continue;
            var n = sc.N[i];
            var p = sc.Local(i);
            var (diff, spec, rim) = rig.At(n, 18);
            diff *= 1 - 0.8f * cast[i]; spec *= 1 - cast[i];
            float ao = 1 - 0.85f * cav[i];
            float L = skinL * Tone((rig.Amb + diff) * ao) + spec * 0.4f * skinL;
            float ty = skinY, tp = skinP;
            // Shadows go cold: the shade's tint takes over as the light leaves.
            float sh = Look.Smooth(0.45f, 0.05f, diff * ao);
            ty += (shadeY - ty) * sh; tp += (shadeP - tp) * sh;
            ty += (keyY - ty) * diff * 0.5f; tp += (keyP - tp) * diff * 0.5f;
            if (rim > 0.05f) { L += rim * 0.5f; ty += (rimY - ty) * MathF.Min(1, rim); tp += (rimP - tp) * MathF.Min(1, rim); }
            // The bust falls away into the dark below.
            float cy = (i / PW) / (float)Canvas.S;
            L *= Look.Smooth(H * 1.08f, H * 0.78f, cy);
            ref Px px = ref c.Px[i];
            px.M = mBody; px.L = L; px.Y = ty; px.P = tp;
            // Collarbones, and the cords of an old or a thin neck.
            float shY = s.ShY;
            float clav = MathF.Min(Look.DistPoly(p.X, p.Y, new[] { (0.14f, shY + 0.44f), (0.55f, shY + 0.4f), (1.0f, shY + 0.3f) }),
                                   Look.DistPoly(p.X, p.Y, new[] { (-0.14f, shY + 0.44f), (-0.55f, shY + 0.4f), (-1.0f, shY + 0.3f) }));
            if (clav < 0.025f && p.Z > 0) { px.M = mCrease; px.L = L * 0.55f; }
            if (s.Wrinkle > 0.5f && p.Z > 0.1f)
            {
                float cord = MathF.Min(Look.Seg(p.X, p.Y, 0.3f * s.NeckW, 0.95f, 0.1f, shY + 0.4f), Look.Seg(p.X, p.Y, -0.3f * s.NeckW, 0.95f, -0.1f, shY + 0.4f));
                if (cord < 0.022f) { px.M = mCrease; px.L = L * 0.6f; }
                float ring = MathF.Abs(MathF.Sin((p.Y - 1.1f) * 9));
                if (p.Y > 1.1f && p.Y < shY + 0.2f && ring < 0.12f && MathF.Abs(p.X) < 0.35f) { px.M = mCrease; px.L = L * 0.7f; }
            }
            if (g.Has("veins") && p.Z > 0 && nz.Ridged(p.X * 4 + 9, p.Y * 3, 3) > 0.83f && p.Y < 1.9f)
            { px.M = mVein; px.L = L * 0.8f; px.Y = 0; px.P = 0.9f; }
        }

        // ── Curtains of hair falling in front of the shoulders, behind the face ──
        for (int py = 0; py < PH; py++)
            for (int px = 0; px < PW; px++)
            {
                int i = py * PW + px;
                byte grp = sc.Grp[i];
                if (grp != 0 && grp != body.Id) continue;
                var (vx, vy) = sc.View(px, py);
                if (hair.Curtain(vx, vy, g.Yaw, nz, out var hc))
                {
                    ShadeHair(ref c.Px[i], mHair, hc, hairL, hairY, hairP, sheenHue, rig, hair, g, 1f);
                    stamps.Add(px, py, mHair, hc.Flow, c.Px[i].L, hc.Curl, hair.Shape);
                }
            }

        // ── The head ──
        var eyes = new Eye[] { new(s, -1, g), new(s, 1, g) };
        // A seam, for the strange: a line from the temple down the cheek, and its stitches across it.
        (float x, float y)[] seam = null;
        var stitches = new List<(float, float, float, float)>();
        if (g.Has("seam"))
        {
            float sd = g.AsymEye >= 0 ? 1 : -1;
            seam = Look.Quad((sd * 0.82f, -0.4f), (sd * 0.42f, 0.32f), (sd * 0.12f, 1.0f * s.FaceLen), 12);
            for (int q = 1; q < seam.Length - 1; q++)
            {
                var (ax, ay) = seam[q - 1]; var (bx, by) = seam[q + 1]; var (cx, cy) = seam[q];
                float tx = bx - ax, ty = by - ay, tl = MathF.Sqrt(tx * tx + ty * ty);
                float nx = -ty / tl * 0.05f, ny = tx / tl * 0.05f;
                stitches.Add((cx - nx, cy - ny, cx + nx, cy + ny));
            }
            info.Add("seam");
        }
        for (int i = 0; i < PW * PH; i++)
        {
            if (sc.Grp[i] != head.Id) continue;
            var n = sc.N[i];
            var p = sc.Local(i);
            byte part = sc.Part[i];
            var (diff, spec, rim) = rig.At(n, part == LipP ? 30 : 16);
            diff *= 1 - 0.7f * cast[i]; spec *= 1 - cast[i];
            float ao = 1 - 0.9f * cav[i];
            float baseL = skinL, ty = skinY, tp = skinP;
            float shine = part == NoseP ? 0.7f : 0.45f;
            ref Px px = ref c.Px[i];
            byte mat = part == EarP ? mSkin : mSkin;

            if (part == LipP)
            {
                // Lips: the lip's hue, darker than the skin.
                var (ly, lp) = Look.T(g.LipHue, g.LipHue == Hue.Grey ? 0 : 0.75f);
                baseL = skinL * 0.55f + 0.06f; ty = ly; tp = lp; mat = mLip; shine = 1.2f;
            }
            float L = baseL * Tone((rig.Amb + diff) * ao) + spec * shine * MathF.Max(0.35f, baseL);
            float sh = Look.Smooth(0.45f, 0.05f, diff * ao);
            if (part != LipP) { ty += (shadeY - ty) * sh; tp += (shadeP - tp) * sh; }
            ty += (keyY - ty) * diff * 0.4f; tp += (keyP - tp) * diff * 0.4f;
            if (rim > 0.05f) { L += rim * 0.55f; ty += (rimY - ty) * MathF.Min(1, rim); tp += (rimP - tp) * MathF.Min(1, rim); }

            // Freckles, spots, a mole.
            if (p.Z > 0.3f)
            {
                if (g.Freckles && a.Skin is not SkinColor.Dark && p.Y > -0.25f && p.Y < 0.5f && MathF.Abs(p.X) < 0.75f)
                {
                    var (d1, _, _) = nz.Voronoi(p.X * 18 + 40, p.Y * 18);
                    if (d1 < 0.16f && nz.Fbm(p.X * 3, p.Y * 3) > 0.45f) { L *= 0.72f; ty = MathF.Max(ty, 0.5f); }
                }
                if (s.Spots > 0.2f)
                {
                    var (d1, _, id2) = nz.Voronoi(p.X * 7 + 11, p.Y * 7 - 3);
                    if ((id2 & 7) == 0 && d1 < 0.22f * s.Spots) { L *= 0.75f; ty = MathF.Max(ty, 0.45f); tp *= 0.5f; }
                }
                if (g.Moles > 0 && Vector2.Distance(new Vector2(p.X, p.Y), g.MoleAt) < 0.03f) L *= 0.3f;
            }
            if (Style == SculptStyle.Organic && part != LipP)
            {
                // Blood under the skin: the shadow's edge and the cheeks flush toward purple, the skin mottles.
                float term = Look.Smooth(0.04f, 0.22f, diff) * Look.Smooth(0.62f, 0.3f, diff);
                float mott = nz.Fbm(p.X * 6 + 5, p.Y * 6 - 9, 3) - 0.5f;
                float pore = nz.Fbm(p.X * 17 + 1, p.Y * 17 + 3, 2) - 0.5f;
                float cx2 = (MathF.Abs(p.X) - 0.5f) / 0.22f, cy2 = (p.Y - 0.22f) / 0.2f;
                float flush = MathF.Exp(-(cx2 * cx2 + cy2 * cy2)) * g.Flush;
                L *= 1 + 0.2f * mott + 0.16f * pore;
                tp = MathF.Min(1, tp + 0.2f * term + 0.1f * MathF.Max(0, mott) + 0.25f * flush);
            }
            px.M = mat; px.L = L; px.Y = ty; px.P = tp;

            if (p.Z < 0.25f) continue; // features are on the front of the head

            // Nostrils, under the tip.
            float tipY = 0.4f * s.NoseLen + s.TipDrop;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                float nxv = (p.X - sd * 0.075f * s.NoseW) / (0.042f * s.NoseW), nyv = (p.Y - (tipY + 0.075f)) / 0.024f;
                if (nxv * nxv + nyv * nyv < 1 && n.Y > -0.4f) { px.L *= 0.22f; px.M = mSkin; }
            }

            // The mouth: the line between the lips, or the dark of a mouth a little open.
            float mY = s.MouthY * s.FaceLen;
            float mw = 0.27f * s.MouthW;
            float tX = p.X / mw;
            if (MathF.Abs(tX) < 1.05f)
            {
                float lineY = mY + 0.004f + s.Corner * tX * tX + g.AsymMouth * 0.01f * tX;
                float half = s.Open * (1 - tX * tX);
                if (s.Open > 0 && MathF.Abs(p.Y - lineY) < half)
                {
                    px.M = mMouth; px.L = 0.03f; px.Y = 0; px.P = 0.3f;
                    // A glimpse of teeth under the upper lip.
                    if (p.Y < lineY - half * 0.2f && MathF.Abs(tX) < 0.55f) { px.L = 0.55f * skinL + 0.25f; px.P = 0; px.M = mSclera; }
                }
                else if (MathF.Abs(p.Y - lineY) < 0.016f * (1 - 0.6f * tX * tX) + 0.006f)
                { px.M = mCrease; px.L = L * 0.35f; }
            }

            // Lines of age, and the folds every adult face carries faintly.
            float w = s.Wrinkle;
            if (w > 0.05f)
            {
                float nW = 0.012f + 0.01f * w;
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    // Nasolabial fold.
                    float d = Look.DistPoly(p.X, p.Y, Look.Quad((sd * 0.17f * s.NoseW, tipY - 0.02f), (sd * 0.36f * s.MouthW, mY - 0.12f), (sd * 0.33f * s.MouthW, mY + 0.06f), 8));
                    if (d < nW && w > 0.25f) Crease(ref px, mCrease, L, 0.55f + 0.2f * (1 - w));
                    if (w > 0.55f)
                    {
                        // Marionette lines, crow's feet, the bags.
                        if (Look.Seg(p.X, p.Y, sd * mw * 1.02f, mY + 0.03f, sd * mw * 1.15f, mY + 0.24f) < nW) Crease(ref px, mCrease, L, 0.6f);
                        float ex = sd * (s.EyeSep + s.EyeW * 1.05f), ey = s.EyeY;
                        for (int f = -1; f <= 1; f++)
                            if (Look.Seg(p.X, p.Y, ex, ey + f * 0.03f, ex + sd * 0.11f, ey + f * 0.075f - 0.01f) < nW * 0.8f) Crease(ref px, mCrease, L, 0.6f);
                    }
                }
                if (w > 0.45f && p.Y < -0.38f && p.Y > -0.75f && MathF.Abs(p.X) < 0.5f)
                {
                    float fl = MathF.Abs(MathF.Sin((p.Y + 0.38f) * 32 + 0.6f * MathF.Sin(p.X * 6)));
                    if (fl < 0.11f * w) Crease(ref px, mCrease, L, 0.7f);
                }
                if (w > 0.6f && MathF.Abs(MathF.Abs(p.X) - 0.045f) < 0.008f && p.Y > -0.24f && p.Y < -0.12f) Crease(ref px, mCrease, L, 0.65f);
            }

            // Veins at the temples, for the strange.
            if (g.Has("veins") && MathF.Abs(p.X) > 0.55f && p.Y < 0.1f && p.Y > -0.7f && nz.Ridged(p.X * 5, p.Y * 5 + 3, 3) > 0.84f)
            { px.M = mVein; px.L = L * 0.85f; px.Y = 0; px.P = 0.95f; }

            if (seam != null)
            {
                float d = Look.DistPoly(p.X, p.Y, seam);
                if (d < 0.014f) Crease(ref px, mCrease, L, 0.35f);
                else if (d < 0.06f)
                    foreach (var (ax, ay, bx, by) in stitches)
                        if (Look.Seg(p.X, p.Y, ax, ay, bx, by) < 0.011f) { Crease(ref px, mCrease, L, 0.3f); break; }
            }

            // Brows.
            if (!g.Has("no brows"))
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    float bx = (p.X - sd * s.EyeSep) * sd; // outward positive
                    float lift = s.BrowLift * (g.Expr == 3 ? Look.Smooth(0.1f, -0.2f, bx) : 1) + g.AsymBrow * 0.015f * sd;
                    float t = bx / (s.EyeW * 1.35f);
                    if (t < -0.95f || t > 1.15f) continue;
                    float by = s.EyeY - s.EyeH - 0.11f - s.BrowArch * (1 - t * t) - lift + 0.03f * s.Hood * Look.Smooth(0, 1, t);
                    float thick = s.BrowThick * (1.1f - 0.55f * Look.Smooth(-0.8f, 1.1f, t));
                    if (MathF.Abs(p.Y - by) < thick)
                    {
                        var (hy2, hp2) = (hairY * 0.8f, hairP * 0.8f + 0.1f * (a.Hair == HairColor.Black ? 1 : 0));
                        px.M = mBrow; px.L = hairBrowL * (0.5f + 0.6f * diff) + 0.03f; px.Y = hy2; px.P = hp2;
                    }
                }

            // Eyes.
            foreach (var e in eyes) e.Paint(ref px, p, n, diff, L, skinL, mSclera, mIris, mPupil, mLid, mCrease, a.Eyes, g, s, accent, nz);

            // A beard and a moustache.
            if (hair.BeardOn(p, s, nz, out var fb) && hair.BeardShape == Strands.Stubble)
            {
                // Stubble is a shadow on the skin, speckled: drawn as hair it read as a black mask.
                float kb = 0.62f + 0.38f * (1 - hairL);
                px.L *= fb.Strand > 0.62f ? kb * 0.75f : kb * 1.05f;
                px.Y += (hairY - px.Y) * 0.5f; px.P += (hairP - px.P) * 0.5f;
            }
            else if (hair.BeardOn(p, s, nz, out fb))
            {
                ShadeHair(ref px, mBeard, fb, MathF.Max(hairL * 0.9f, 0.08f), hairY, hairP, sheenHue, rig, hair, g, 1.05f, Vector3.Normalize(n + new Vector3(0, -0.35f, 0.9f)));
                stamps.Add(i % PW, i / PW, mBeard, fb.Flow, px.L, fb.Curl, hair.BeardShape);
            }
        }

        // ── Ink where the sculpt folds over itself: the jaw over the throat, a turned nose over the cheek, an ear ──
        if (Ink)
            for (int py = 2; py < PH - 2; py++)
                for (int px2 = 2; px2 < PW - 2; px2++)
                {
                    int i = py * PW + px2;
                    byte gi = sc.Grp[i];
                    if (gi != head.Id && gi != body.Id) continue;
                    byte m = c.Px[i].M;
                    if (m != mSkin && m != mBody && m != mLip) continue;
                    float z = sc.Z[i], thr = 0.16f;
                    bool edge = false;
                    foreach (int j in new[] { i - 2, i + 2, i - 2 * PW, i + 2 * PW })
                    {
                        byte gj = sc.Grp[j];
                        if (gj != head.Id && gj != body.Id) continue;
                        if (z - sc.Z[j] > thr) { edge = true; break; }
                    }
                    if (edge) { c.Px[i].M = mInk; c.Px[i].L = 0.05f + 0.25f * c.Px[i].L; }
                }

        // ── Hair: the cap over the skull, then the fringe ──
        if (cap != null)
            for (int i = 0; i < PW * PH; i++)
            {
                if (sc.Grp[i] != cap.Id) continue;
                var p = sc.Local(i);
                var f = hair.CapFlow(p, headRot, nz);
                ShadeHair(ref c.Px[i], mHair, f, hairL, hairY, hairP, sheenHue, rig, hair, g, 1f, sc.N[i]);
                stamps.Add(i % PW, i / PW, mHair, f.Flow, c.Px[i].L, f.Curl, hair.Shape);
            }
        if (hair.HasFringe)
            for (int i = 0; i < PW * PH; i++)
            {
                if (sc.Grp[i] != head.Id) continue;
                var p = sc.Local(i);
                if (hair.FringeOn(p, nz, headRot, out var ff))
                {
                    ShadeHair(ref c.Px[i], mHair, ff, hairL, hairY, hairP, sheenHue, rig, hair, g, 1f, sc.N[i]);
                    stamps.Add(i % PW, i / PW, mHair, ff.Flow, c.Px[i].L, ff.Curl, hair.Shape);
                }
            }

        // ── Hair coming loose past its silhouette: no hair keeps the edge of the shape it is worn in ──
        {
            float wisp = hair.Shape switch { Strands.Curly => 3.6f, Strands.Wavy => 3.0f, Strands.Straight => 2.2f, _ => 0.6f } * (hair.Slick ? 0.45f : 1f);
            var loose = new float[PW * PH];
            for (int i = 0; i < PW * PH; i++)
            {
                byte m = c.Px[i].M;
                if ((m == mHair || m == mHairBack) && (sc.Grp[i] == 0 || (cap != null && sc.Grp[i] == cap.Id))) loose[i] = wisp;
            }
            Fringe.Grow(c, loose, i => sc.Grp[i] == 0 && c.Px[i].M != mHair && c.Px[i].M != mHairBack, stamps, mLoose, k, nz, hair.Shape, true);
        }

        stamps.Apply(a.HairColor_Is(HairColor.Black));

        // ── Eyes' glints, stamped last ──
        foreach (var e in eyes) e.Glint(c, sc, head, g);

        // ── The strange ──
        if (g.Has("glowing eyes"))
            foreach (var e in eyes)
            {
                var v = head.ToView(new Vector3(e.Cx, e.Cy, 0.85f));
                var (cx, cy) = sc.Cell(v);
                var (iy, ip) = EyeTint(a.Eyes);
                c.Glow(cx, cy, s.EyeW * scale * 1.3f, 0.25f, iy > ip ? 1 : 0, ip >= iy ? 1 : 0);
            }
        if (g.Has("weeping glitch"))
        {
            var e = eyes[r.I(0, 2)];
            var v = head.ToView(new Vector3(e.Cx, e.Cy + s.EyeH, 0.85f));
            var (cx, cy) = sc.Cell(v);
            int x0 = (int)cx;
            for (int y = (int)cy + 1; y < Math.Min(H, cy + H * 0.35f); y++)
                if (r.Chance(0.8f)) c.Stamp(x0 + (r.Chance(0.15f) ? r.I(-1, 2) : 0), y, r.Pick('¦', '|', '│', ':', '╎'), 0.75f - 0.4f * (y - cy) / H, 0, 0.9f);
        }
        if (g.Has("echo"))
            Echo(c, sc, head.Id, (g.Yaw > 0 ? -1 : 1) * 2.5f * k, -0.8f * k, accent);

        Backdrop.Patina(c, c.Sub("patina"));
        var grit = Look.Grit(c.Sub("grit"));
        if (g.Has("dissolving")) { grit.Dropout = 0.06f; grit.GlitchBands = 4; }
        var art = Converter.Convert(c, grit, "");
        if (g.Has("dissolving")) Dissolve(art, c.Sub("dissolve"));

        info.Add(string.Join("+", g.Uncanny));
        notes = string.Join(" · ", info);
        art.Caption = notes;
        return art;
    }

    static bool HairColor_Is(this HumanArgs a, HairColor h) => a.Hair == h;

    static SculptStyle Style => Overrides.Style;
    static bool Ink => Style == SculptStyle.Toon;

    /// <summary>The light on the skin, in bands (toon) or smooth (soft): bands read at this size, a gradient dissolves.</summary>
    internal static float Tone(float lit)
    {
        if (Style == SculptStyle.Organic)
        {
            // Light that rolls off slowly and keeps a floor: skin passes light under itself.
            float t = Math.Clamp(lit, 0, 1.3f) / 1.3f;
            return 0.1f + 1.1f * MathF.Pow(t, 1.15f);
        }
        if (Style == SculptStyle.Soft) return lit;
        float b1 = Look.Smooth(0.24f, 0.3f, lit), b2 = Look.Smooth(0.56f, 0.62f, lit), b3 = Look.Smooth(0.95f, 1.05f, lit);
        return 0.28f + 0.3f * b1 + 0.32f * b2 + 0.15f * b3;
    }

    static void Crease(ref Px px, byte m, float L, float k) { px.M = m; px.L = L * k; }

    public static (float L, float y, float p, float sy, float sp) SkinTone(SkinColor s) => s switch
    {
        SkinColor.White => (0.78f, 0.22f, 0.0f, 0.0f, 0.28f),
        SkinColor.Bronze => (0.6f, 0.78f, 0.0f, 0.62f, 0.12f),
        SkinColor.Dark => (0.34f, 0.55f, 0.0f, 0.4f, 0.22f),
        SkinColor.Pink => (0.74f, 0.0f, 0.42f, 0.0f, 0.6f),
        _ => (0.9f, 0.02f, 0.08f, 0.0f, 0.34f), // pale
    };

    public static (float L, float y, float p, Hue sheen) HairTone(HairColor h, float grey)
    {
        var (L, y, p, sh) = h switch
        {
            HairColor.Black => (0.1f, 0.0f, 0.22f, Hue.Purple),
            HairColor.Bronze => (0.45f, 0.9f, 0.0f, Hue.Gold),
            HairColor.Blond => (0.76f, 0.62f, 0.0f, Hue.Gold),
            HairColor.White => (0.9f, 0.0f, 0.06f, Hue.Grey),
            _ => (0.52f, 0.0f, 0.0f, Hue.Grey), // grey
        };
        if (grey > 0) { L += (0.62f + 0.25f * grey - L) * grey; y *= 1 - grey; p *= 1 - grey * 0.7f; }
        return (L, y, p, sh);
    }

    public static (float y, float p) EyeTint(EyeColor e) => e switch
    {
        EyeColor.Golden => (0.95f, 0f),
        EyeColor.Yellow => (0.75f, 0f),
        EyeColor.Mauve => (0f, 0.5f),
        EyeColor.Purple => (0f, 1f),
        _ => (0f, 0.12f),
    };

    static void ShadeHair(ref Px px, byte m, HairPx h, float baseL, float hy, float hp, Hue sheenHue, Look.Rig rig, HairPlan plan, Genome g, float k, Vector3? normal = null)
    {
        var n = normal ?? h.N;
        var (diff, _, rim) = rig.At(n, 10);
        // A band of sheen across the strands where the light glances off them.
        var key = rig.Key;
        float glance = MathF.Abs(Vector2.Dot(Vector2.Normalize(new Vector2(key.X, key.Y) + new Vector2(1e-4f, 0)), h.Flow));
        float sheen = MathF.Pow(MathF.Max(0, Vector3.Dot(n, Vector3.Normalize(key + new Vector3(0, 0, 1)))), 6) * g.Sheen * (0.6f + 0.4f * h.Strand) * (1 - 0.5f * glance);
        float L = (baseL * (rig.Amb * 1.2f + diff * 0.95f) * (0.4f + 0.6f * h.Strand) + sheen * (0.25f + 0.5f * baseL)) * k * h.Ao;
        float ty = hy, tp = hp;
        if (sheen > 0.15f) { var (sy, sp) = Look.T(sheenHue, 0.8f); if (sheenHue != Hue.Grey) { ty = sy * MathF.Min(1, sheen * 2); tp = sp * MathF.Min(1, sheen * 2); } }
        if (rim > 0.1f) { var (ry, rp) = Look.T(rig.RimHue, rig.RimTint); L += rim * 0.35f; ty += (ry - ty) * MathF.Min(1, rim); tp += (rp - tp) * MathF.Min(1, rim); }
        px.M = m; px.L = L; px.Y = ty; px.P = tp;
    }

    static void BuildBody(Group b, Shape s)
    {
        float nl = s.NeckLen, nw = s.NeckW, sw = s.ShoulderW, shY = s.ShY;
        // The neck: a thick column leaning a little forward.
        b.Add(new Blob(Body, 0, 0.78f + 0.36f * nl, -0.16f, 0.44f * nw, 0.78f * nl, 0.45f * nw).Tilt(-0.14f));
        // The trapezius: the slope from the neck down to the point of the shoulder. Without it the neck
        // stands on a shelf and reads long, whatever its length.
        for (int sd = -1; sd <= 1; sd += 2)
            b.Add(new Blob(Body, sd * 0.78f * sw, shY + 0.16f, -0.32f, 0.78f * sw, 0.3f, 0.46f).Tilt(0, 0, sd * 0.4f));
        b.Add(new Blob(Body, 0, shY + 0.62f, -0.32f, 1.85f * sw, 0.55f, 0.72f));
        b.Add(new Blob(Body, -1.6f * sw, shY + 0.78f, -0.25f, 0.52f, 0.58f, 0.56f));
        b.Add(new Blob(Body, 1.6f * sw, shY + 0.78f, -0.25f, 0.52f, 0.58f, 0.56f));
        b.Add(new Blob(Body, 0, shY + 1.05f, -0.04f, 1.35f * sw, 0.8f, 0.62f));
        if (s.Adam > 0) b.Add(new Blob(Body, 0, 1.08f + 0.12f * nl, 0.2f * nw, 0.07f, 0.09f, 0.09f));
    }

    static float BodyDents(Vector3 p, Shape s)
    {
        // The hollow at the base of the throat.
        float dx = p.X / 0.13f, dy = (p.Y - (s.ShY + 0.38f)) / 0.08f;
        return -0.05f * MathF.Exp(-(dx * dx + dy * dy));
    }

    static void BuildHead(Group h, Shape s, Genome g, HumanArgs a)
    {
        float fl = s.FaceLen;
        // The skull: its sides end above the cheekbones, so the face below is the bones' and the jaw's
        // shape, not the cranium's round.
        h.Add(new Blob(Skin, 0, -0.4f, -0.1f, 1.0f * s.CranW, 1.02f * s.CranH, 1.06f));
        h.Add(new Blob(Skin, 0, -0.47f, 0.32f, 0.8f * s.CranW, 0.56f, 0.7f));
        h.Add(new Blob(Skin, 0, 0.2f * fl, 0.24f, 0.74f, 0.62f * fl, 0.72f));
        for (int sd = -1; sd <= 1; sd += 2)
        {
            float cf = s.CheekFull;
            // The cheekbone, high and to the side; the softer cheek under it, full in youth.
            h.Add(new Blob(Skin, sd * 0.56f * s.CheekBone, (0.1f + s.CheekY) * fl, 0.4f, 0.3f, 0.17f, 0.32f).Tilt(0, 0, sd * -0.25f));
            h.Add(new Blob(Skin, sd * 0.42f, (0.3f + s.CheekY) * fl, 0.48f, 0.28f * cf, 0.22f * cf, 0.3f * cf));
            // The angle of the jaw, which every face has; a man's is set wider and squarer.
            var angle = new Blob(Skin, sd * 0.62f * s.JawW, 0.62f * fl, -0.02f, 0.2f + 0.06f * s.JawW, 0.3f, 0.34f);
            h.Add(angle.Tilt(0, 0, sd * 0.3f));
            if (s.Jowl > 0.1f) h.Add(new Blob(Skin, sd * 0.42f, (0.86f + 0.05f * s.Jowl) * fl, 0.38f, 0.22f, 0.2f * (0.6f + 0.4f * s.Jowl), 0.28f));
            h.Add(new Blob(Ball, sd * s.EyeSep, s.EyeY, 0.62f, 0.19f, 0.19f, 0.19f));
            h.Add(new Blob(NoseP, sd * 0.115f * s.NoseW, (0.44f * s.NoseLen + s.TipDrop) , 0.93f + s.NoseProj, 0.09f * s.NoseW, 0.08f, 0.09f));
            var ear = new Blob(EarP, sd * 0.96f, 0.08f, -0.12f, 0.08f, 0.24f * s.EarS, 0.18f * s.EarS) { Hard = true };
            ear.Tilt(0, sd * -0.35f);
            h.Add(ear);
        }
        h.Add(new Blob(Skin, 0, 0.64f * fl, 0.1f, 0.7f * s.JawW, 0.45f * fl, 0.62f));
        h.Add(new Blob(Skin, 0, 0.98f * fl * (0.97f + 0.03f * s.ChinLen), 0.42f, s.ChinW + 0.03f, 0.22f * s.ChinLen, 0.3f));
        h.Add(new Blob(Skin, 0, -0.22f, 0.7f, 0.74f, 0.12f + s.BrowRidge * 0.4f, 0.24f));
        // The nose: a bridge laid from the root to the tip, the tip, the wings.
        float tipY = 0.4f * s.NoseLen + s.TipDrop, tipZ = 1.1f + s.NoseProj;
        var root = new Vector3(0, -0.1f, 0.86f); var tip = new Vector3(0, tipY - 0.03f, tipZ - 0.02f);
        var mid = (root + tip) / 2; var d = tip - root;
        var bridge = new Blob(NoseP, 0, mid.Y, mid.Z + s.Hump, 0.095f * s.NoseW, d.Length() / 2 + 0.02f, 0.09f);
        bridge.Tilt(MathF.Atan2(d.Z, d.Y));
        h.Add(bridge);
        h.Add(new Blob(NoseP, 0, tipY, tipZ, 0.12f * s.NoseW, 0.105f, 0.12f));
        // The mouth: the muzzle of the lips, the lips.
        float mY = s.MouthY * fl;
        h.Add(new Blob(Skin, 0, mY - 0.02f, 0.55f, 0.42f * s.MouthW, 0.3f, 0.38f));
        h.Add(new Blob(LipP, 0, mY - 0.045f * s.LipU - s.Open * 0.6f, 0.86f, 0.27f * s.MouthW, 0.065f * s.LipU, 0.14f));
        h.Add(new Blob(LipP, 0, mY + 0.055f * s.LipL + s.Open * 0.6f, 0.84f, 0.24f * s.MouthW, 0.075f * s.LipL, 0.15f));
        if (g.Beard >= 0 && a.Sex == Sex.M && a.AgeValue > 0.25f && g.Beard < 40 && g.Beard >= 20)
            h.Add(new Blob(BeardP, 0, 1.08f * fl, 0.3f, 0.5f * s.JawW / 0.8f, 0.32f, 0.42f));
    }

    static float HeadDents(Vector3 p, Shape s, Genome g)
    {
        float dz = 0;
        for (int sd = -1; sd <= 1; sd += 2)
        {
            // Sockets: the eye sits back under the brow.
            float ex = (p.X - sd * s.EyeSep) / 0.25f, ey = (p.Y - s.EyeY + 0.02f) / 0.16f;
            dz -= (0.07f + 0.04f * s.Hollow) * MathF.Exp(-(ex * ex + ey * ey));
            // Temples hollow with age.
            float tx = (p.X - sd * 0.78f) / 0.18f, ty = (p.Y + 0.2f) / 0.22f;
            dz -= 0.06f * s.Hollow * MathF.Exp(-(tx * tx + ty * ty));
            // The cheek under the bone hollows.
            float hx = (p.X - sd * 0.45f) / 0.16f, hy = (p.Y - 0.42f * s.FaceLen) / 0.12f;
            dz -= 0.05f * s.Hollow * MathF.Exp(-(hx * hx + hy * hy));
            // Bags under the eyes.
            float bx = (p.X - sd * s.EyeSep) / 0.16f, by = (p.Y - s.EyeY - s.EyeH - 0.07f) / 0.05f;
            dz += 0.02f * s.Bags * MathF.Exp(-(bx * bx + by * by));
        }
        // The philtrum.
        float px2 = p.X / 0.04f, py2 = (p.Y - (s.MouthY * s.FaceLen - 0.13f)) / 0.06f;
        dz -= 0.015f * MathF.Exp(-(px2 * px2 + py2 * py2));
        return dz;
    }

    /// <summary>The face doubled, a few cells off, faintly: an older drawing of it showing through.</summary>
    internal static void Echo(Canvas c, Sculpt sc, byte headId, float dx, float dy, Hue hue)
    {
        var (ty, tp) = Look.T(hue, 0.9f);
        int ox = (int)(dx * Canvas.S), oy = (int)(dy * Canvas.S);
        for (int py = 0; py < c.PH; py++)
            for (int px = 0; px < c.PW; px++)
            {
                int i = py * c.PW + px;
                if (sc.Grp[i] != 0) continue;
                int sx = px - ox, sy = py - oy;
                if (sx < 1 || sy < 1 || sx >= c.PW - 1 || sy >= c.PH - 1) continue;
                int j = sy * c.PW + sx;
                bool edge = sc.Grp[j] == headId && (sc.Grp[j - 1] != headId || sc.Grp[j + 1] != headId || sc.Grp[j - c.PW] != headId || sc.Grp[j + c.PW] != headId);
                if (sc.Grp[j] == headId) { c.Px[i].L = MathF.Max(c.Px[i].L, edge ? 0.45f : 0.1f); c.Px[i].Y = ty; c.Px[i].P = tp; }
            }
    }

    /// <summary>The foot of the bust crumbles: glyphs fall out and drip down the last rows.</summary>
    internal static void Dissolve(Art a, Rng r)
    {
        for (int y = a.H * 3 / 5; y < a.H; y++)
        {
            float t = (y - a.H * 3 / 5f) / (a.H * 2 / 5f);
            for (int x = 0; x < a.W; x++)
            {
                int i = y * a.W + x;
                if (r.Chance(t * 0.6f)) { a.G[i] = r.Chance(0.5f) ? ' ' : r.Pick('.', ',', '\''); }
                else if (r.Chance(0.05f * t) && y > 0 && a.G[i - a.W] != ' ') { a.G[i] = r.Pick('|', '¦', ':'); a.Fg[i] = a.Fg[i - a.W]; }
            }
        }
    }
}
