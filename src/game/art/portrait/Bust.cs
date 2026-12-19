#nullable disable
// A bust: the sitter's parameters (read from the prototype's export) and its signed distance, material by material.
// A line-for-line port of sculpt3.Bust and what it inherits from sculpt2.Rough and sculpt.Sitter.
using System.Numerics;
using static Cathedral.Game.PortraitArt.Sdf;

namespace Cathedral.Game.PortraitArt;

enum Mat { Skin, Eye, Hair, Beard, Cloth, Metal, Prop, Teeth, Fur, Glow }

struct Parts
{
    public float Skin, Eye, Hair, Beard, Cloth, Metal, Prop, Teeth, Fur, Glow;
    public int PropIndex;
    public Vector3 Pl;           // the point in the head's frame, warped
    public float Min => MathF.Min(MathF.Min(MathF.Min(MathF.Min(Skin, Eye), MathF.Min(Hair, Beard)), MathF.Min(MathF.Min(Cloth, Metal), MathF.Min(Prop, Teeth))), MathF.Min(Fur, Glow));
    public Mat Material
    {
        get
        {
            // np.argmin over MATS: the first of equal values wins
            Mat m = Mat.Skin; float b = Skin;
            if (Eye < b) { b = Eye; m = Mat.Eye; }
            if (Hair < b) { b = Hair; m = Mat.Hair; }
            if (Beard < b) { b = Beard; m = Mat.Beard; }
            if (Cloth < b) { b = Cloth; m = Mat.Cloth; }
            if (Metal < b) { b = Metal; m = Mat.Metal; }
            if (Prop < b) { b = Prop; m = Mat.Prop; }
            if (Teeth < b) { b = Teeth; m = Mat.Teeth; }
            if (Fur < b) { b = Fur; m = Mat.Fur; }
            if (Glow < b) { m = Mat.Glow; }
            return m;
        }
    }
}

sealed class Hand
{
    public Vector3 W, X, Y, Z, Bc; public float Hs, Br;
    public (Vector3 a, Vector3 b, float ra, float rb)[] Caps;
}

sealed class Prop
{
    public string Name; public float Alb;            // -1: metal
    public Vector3 C, Bx, By, Bz; public float Gx, Gz, Sk;
    // a piece built from its own distance (an accessory): its matter, its frame (the head's or the body's) and a sphere
    // that holds it, whose distance stands in for it farther than 0.3
    public Func<Vector3, float> D; public Mat M = Mat.Prop; public bool InHead; public Vector3 Bc; public float Br;
}

sealed class Bust
{
    /// <summary>The arguments the sitter was drawn under (the plate's number and caption are read off it).</summary>
    public Look Given;
    // AU indices
    public const int A1 = 0, A2 = 1, A4 = 2, A5 = 3, A6 = 4, A7 = 5, A9 = 6, A12 = 7, A15 = 8, A17 = 9, A20 = 10, A24 = 11, OPEN = 12, LIDLOW = 13;
    static readonly string[] AUS = { "A1", "A2", "A4", "A5", "A6", "A7", "A9", "A12", "A15", "A17", "A20", "A24", "open", "lidLow" };

    public int Seed; public bool Male, Beard, Moon, Scar, Stubble, Moustache, Swept;
    public float Age, Fat, SkullW, FaceLen, Jaw, Chin, Cheek, Brow, NoseOut, NoseHook, NoseW, Socket, LidDrop, BeardLen;
    public float Side, KeyUp, MoonX, SkinAlb, HairTone, ClothAlb, Wrink, NoseDev, MouthTilt, Bags;
    public float BrowY, ChinY, NoseBot, TipY, My, Hairline, EyeSep, EyeY, Er, Ez, MouthW, LipU, LipL, Canthal, EarY, EarH;
    public float HandS, GonW, NoseProj, Byaw, Yaw, Tilt, Roll, Gap, Jd, HeadR, Sw;
    public string Hair, Accent, Emotion, Ground;
    public Headgear Garb; public Gesture Pose;
    public string EyeHue;            // "gold" or "violet": the iris's hue in the hollow look
    public Vector3[] Wk = new Vector3[5], Wa = new Vector3[5]; public float[] Wph = new float[5], Ph = new float[8];
    public Vector3 ScarA, ScarB;
    public float[] EyeDy = new float[2], BrowDy = new float[2], CheekK = new float[2];   // [0] the sitter's right (x < 0), [1] left
    public float[][] Au = { new float[14], new float[14] };
    public float GazeX, GazeY, FrameX, FrameY, FrameHalf;
    public Vector3[] Shoulder = new Vector3[2];
    public List<(int sx, Vector3 E, Vector3 W)> Arms = new();
    public List<Hand> Hands = new();
    /// <summary>An ethnographic plate's sitter: no garment, the body a smooth sculpted form of skin, the arms at the sides.</summary>
    public bool BareBody;
    public List<Prop> Props = new();
    // ---- the variety: framing, light, body
    public Vector3 KeyDir, FillDir, RimDir; public float SwK = 1, RimK = 1, FurAlb = 0.4f, ShY = -2.2f, BRoll;
    public string Light = "side", Build = "plain", Nose = "straight";
    public Neckline Collar = Neckline.None;
    public float EarAng = 0.22f; public int Patch;
    public bool EarHidden => Garb is Headgear.Veil or Headgear.Hood or Headgear.Coif or Headgear.Hennin or Headgear.Wimple or Headgear.Barbette or Headgear.Kerchief || Hair == "crespine";
    // ---- the look: the game's arguments (Look), and what they set in the sculpture
    public string SkinC = "white", EyeC = "golden", HairC = "bronze", HairShape = "wavy", EyeShape = "almond", ClothHue = "purple";
    public float Grey;                                                  // the hair greyed by the years, 0..1
    public float EyeW = 0.155f, LidUK = 1, LidLK = 1, CreaseK = 1, Fold; // the eye's opening: width, lids, crease, inner fold
    public string SkinHue = "ochre"; public Trinket Jewel = Trinket.None; public bool HairGrey;
    public Vector3? Flame;
    public float RayN = 24, ArchX, ArchW = 2, PatK = 0.55f; public bool PatGold;      // the ground's measures                    // a candle's flame, in the body's frame
    public Func<Vector3, float> HairKeep;     // where hair may be, under a close headgear (null: anywhere)       // Patch: the eye under a patch (-1 the sitter's right, 1 left, 0 none)
    public bool Gold => Accent == "gold";
    public bool Hooded => Garb == Headgear.Hood || Garb == Headgear.Veil;

    static int I(int sx) => sx < 0 ? 0 : 1;



    // ------------------------------------------------------------ constants of the sitter, computed once
    float cyaw, syaw, ctilt, stilt, croll, sroll, cbyaw, sbyaw;
    readonly (Vector3 a, Vector3 b)[] jawUp = new (Vector3, Vector3)[2], jawFwd = new (Vector3, Vector3)[2], browBone = new (Vector3, Vector3)[2], browSoft = new (Vector3, Vector3)[2];
    readonly (Vector3 a, Vector3 b, float ra, float rb)[] browHair = new (Vector3, Vector3, float, float)[4];
    readonly (Vector3 a, Vector3 b, float r)[] lashes = new (Vector3, Vector3, float)[12];
    readonly (Vector3 a, Vector3 b)[] crow = new (Vector3, Vector3)[6];
    readonly float[] hu = new float[2], hl = new float[2], hsSide = new float[2], cornerSide = new float[2], dep = new float[2];
    readonly (Vector3 a, Vector3 b)[] fold = new (Vector3, Vector3)[2];
    float a1m, a2m, a4m, a9m, a17m, envW;
    Vector3 tip, bridge, low, mid, cavC, cavR; float noseR2, tipR, wingR;
    float ce, se, cbr = 1, sbr;

    /// <summary>Once every parameter is set: the constants the distance reads.</summary>
    public void Finish() => Prepare();

    void Prepare()
    {
        cyaw = MathF.Cos(Yaw); syaw = MathF.Sin(Yaw); ctilt = MathF.Cos(Tilt); stilt = MathF.Sin(Tilt);
        croll = MathF.Cos(Roll); sroll = MathF.Sin(Roll); cbyaw = MathF.Cos(Byaw); sbyaw = MathF.Sin(Byaw);
        cbr = MathF.Cos(BRoll); sbr = MathF.Sin(BRoll);
        float jd = Jd, my = My, cyb = ChinY, gw = GonW;
        a1m = (Au[0][A1] + Au[1][A1]) / 2; a2m = (Au[0][A2] + Au[1][A2]) / 2; a4m = (Au[0][A4] + Au[1][A4]) / 2;
        a9m = (Au[0][A9] + Au[1][A9]) / 2; a17m = (Au[0][A17] + Au[1][A17]) / 2;
        envW = 0.18f + 0.2f * a2m / (a1m + a2m + 1e-3f);
        float Zs(float x_, float y_) => -0.08f + 0.92f * MathF.Sqrt(MathF.Max(1 - Sq(x_ / SkullW) - Sq((y_ - 0.25f) / 0.9f), 0.05f));
        float th = Male ? 0.03f : 0.022f;
        foreach (int sx in new[] { -1, 1 })
        {
            int i = I(sx); var A = Au[i];
            var g_ = V(sx * gw, my + 0.02f - 0.3f * jd, -0.1f);
            jawUp[i] = (V(sx * (gw + 0.03f), NoseBot + 0.05f, -0.14f), g_);
            jawFwd[i] = (g_, V(sx * 0.15f, cyb + 0.12f - jd, 0.5f));
            browBone[i] = (V(sx * 0.03f, 0.2f, 0.6f), V(sx * 0.44f, 0.2f + BrowDy[i], 0.56f));
            var (bi, bo, bm) = BrowLine(sx);
            float xi = 0.07f - 0.03f * A[A4];
            browSoft[i] = (V(sx * xi, bi - 0.025f, Zs(xi, bi) - 0.035f), V(sx * 0.43f, bo - 0.03f, Zs(0.43f, bo) - 0.02f));
            // the brows' hair
            float xh = sx * (0.075f - 0.03f * A[A4]);
            var pi = V(xh, bi, Zs(xh, bi) + 0.005f + 0.01f); var pm = V(sx * 0.25f, bm, Zs(0.25f, bm) + 0.005f); var po = V(sx * 0.43f, bo, Zs(0.43f, bo) + 0.005f + 0.015f);
            browHair[2 * i] = (pi, pm, th, th * 0.85f); browHair[2 * i + 1] = (pm, po, th * 0.85f, th * 0.5f);
            // the lids
            hu[i] = LidUK * 0.05f * Clamp(1 + 0.65f * A[A5] - 0.45f * A[A7] - 0.8f * A[LIDLOW] - 0.2f * A[A4], 0.08f, 2);
            hl[i] = LidLK * 0.042f * Clamp(1 - 0.55f * A[A7] - 0.45f * A[A6] + 0.3f * A[A5], 0.15f, 2);
            float ey = EyeY + EyeDy[i], cx = sx * EyeSep, R = Er + 0.018f;
            var pts = new Vector3[7];
            for (int k = 0; k < 7; k++)
            {
                float t = -0.92f + 1.84f * k / 6;
                float xx = cx + t * EyeW;
                float yy = ey + hu[i] * MathF.Sqrt(MathF.Max(1 - t * t, 0)) + Canthal * (xx - cx) * sx - InnerFold(xx, cx, sx);
                float zz = Ez + MathF.Sqrt(MathF.Max(R * R - Sq(xx - cx) - Sq(yy - ey), 1e-4f));
                pts[k] = V(xx, yy, zz);
            }
            for (int k = 0; k < 6; k++)
            {
                float r0 = 0.011f * (1 - 0.4f * MathF.Abs(-1 + 2f * k / 6));
                lashes[6 * i + k] = (pts[k], pts[k + 1], r0);
            }
            int c = 0;
            foreach (float ang in new[] { -0.45f, 0.0f, 0.4f })
            {
                var o2 = V(sx * (EyeSep + 0.15f), ey, 0); var tt = V(sx * MathF.Cos(ang), MathF.Sin(ang), 0) * 0.06f;
                crow[3 * i + c++] = (o2, o2 + tt);
            }
            hsSide[i] = MouthW * (1 + 0.14f * A[A12] + 0.15f * A[A20] - 0.08f * A[A24]);
            cornerSide[i] = 0.11f * A[A12] - 0.08f * A[A15] + MouthTilt * 0.5f * sx;
            dep[i] = 0.006f + 0.022f * Wrink + 0.03f * A[A12] + 0.012f * A[A6] + 0.012f * A[A9] + 0.01f * A[A20];
        }
        float tz = 0.74f + NoseProj;
        tip = V(NoseDev, TipY + 0.012f * a9m, tz);
        bridge = V(0, 0.1f, 0.765f);
        low = V(NoseDev * 0.8f, TipY + 0.06f, tz - 0.115f);
        mid = (bridge + low) / 2 + V(NoseDev * 0.5f, 0, NoseHook * 0.6f);
        noseR2 = 0.105f + 0.25f * (NoseW - 0.09f);
        tipR = 0.06f + 0.2f * (NoseW - 0.09f);
        wingR = NoseW * (0.78f + 0.15f * a9m);
        foreach (int sx in new[] { -1, 1 })
        {
            int i = I(sx);
            fold[i] = (tip + V(sx * 0.13f, 0.0f, -0.08f), V(sx * (hsSide[i] + 0.02f), my - 0.04f + cornerSide[i] * 0.6f, 0.58f));
        }
        float hwS = MouthW * (1 + 0.07f * (Au[0][A12] + Au[1][A12]) + 0.075f * (Au[0][A20] + Au[1][A20]));
        cavC = V(0, my - jd * 0.45f + 0.012f * (Au[0][A12] - Au[0][A15] + Au[1][A12] - Au[1][A15]), 0.62f);
        cavR = V(hwS * 0.95f, Gap / 2 + jd * 0.45f + 0.01f, 0.2f);
        ce = MathF.Cos(EarAng); se = MathF.Sin(EarAng);
    }

    public (float bi, float bo, float bm) BrowLine(int sx)
    {
        var a = Au[I(sx)];
        float bi = 0.215f + 0.075f * a[A1] - 0.08f * a[A4] + BrowDy[I(sx)];
        float bo = 0.22f + 0.07f * a[A2] - 0.04f * a[A4] + BrowDy[I(sx)];
        float bm = (bi + bo) / 2 + 0.03f + 0.02f * a[A2] - 0.01f * a[A4];
        return (bi, bo, bm);
    }

    // ------------------------------------------------------------ frames
    public Vector3 ToHead(Vector3 pw)
    {
        float qx = pw.X, qy = pw.Y + 0.6f, qz = pw.Z;
        float x = qx * cyaw - qz * syaw, z = qx * syaw + qz * cyaw, y = qy;
        float y2 = y * ctilt - z * stilt, z2 = y * stilt + z * ctilt;
        float x3 = x * croll - y2 * sroll, y3 = x * sroll + y2 * croll;
        return new Vector3(x3, y3 - 0.6f, z2);
    }

    public Vector3 FromHead(Vector3 ph)
    {
        float x = ph.X, y = ph.Y + 0.6f, z = ph.Z;
        float cr = MathF.Cos(-Roll), sr = MathF.Sin(-Roll);
        (x, y) = (x * cr - y * sr, x * sr + y * cr);
        float ct = MathF.Cos(-Tilt), st = MathF.Sin(-Tilt);
        (y, z) = (y * ct - z * st, y * st + z * ct);
        float cy = MathF.Cos(-Yaw), sy = MathF.Sin(-Yaw);
        (x, z) = (x * cy - z * sy, x * sy + z * cy);
        return new Vector3(x, y - 0.6f, z);
    }

    public Vector3 ToBody(Vector3 pw)
    {
        float x = pw.X * cbyaw - pw.Z * sbyaw, z = pw.X * sbyaw + pw.Z * cbyaw, y = pw.Y + 2.6f;
        return new(x * cbr - y * sbr, x * sbr + y * cbr - 2.6f, z);
    }

    public Vector3 FromBody(Vector3 qb)
    {
        float y = qb.Y + 2.6f;
        float x = qb.X * cbr + y * sbr, yy = -qb.X * sbr + y * cbr - 2.6f, z = qb.Z;
        return new(x * cbyaw + z * sbyaw, yy, -x * sbyaw + z * cbyaw);
    }

    public Vector3 Warp(Vector3 p)
    {
        var w = Vector3.Zero;
        for (int k = 0; k < 5; k++) w += Wa[k] * MathF.Sin(Vector3.Dot(p, Wk[k]) + Wph[k]);
        return w;
    }

    // ------------------------------------------------------------ the head
    float AuAt(float x, int name)
    {
        float w = Clamp(x / 0.25f + 0.5f, 0, 1);
        return Au[0][name] * (1 - w) + Au[1][name] * w;
    }

    public float Head(Vector3 p)
    {
        float x = p.X, y = p.Y, z = p.Z;
        float front = Clamp((z - 0.25f) / 0.2f, 0, 1);
        float side = x < 0 ? -1 : 1;
        float fl = FaceLen, jd = Jd, my = My, cyb = ChinY;
        float d = Ellipsoid(p, V(0, 0.25f, -0.08f), V(SkullW, 0.9f, 0.92f));
        d = Smin(d, Ellipsoid(p, V(0, -0.18f, 0.06f), V(SkullW * 0.9f, 0.62f, 0.62f)), 0.22f);
        d = Smin(d, Ellipsoid(p, V(0, my + 0.02f - jd * 0.3f, 0.4f), V(0.34f, 0.34f + jd * 0.3f, 0.36f)), 0.16f);
        float gw = GonW;
        for (int sx = -1; sx <= 1; sx += 2)
        {
            int i = I(sx);
            d = Smin(d, Capsule(p, jawUp[i].a, jawUp[i].b, 0.08f + 0.03f * Fat), 0.15f);
            d = Smin(d, Capsule(p, jawFwd[i].a, jawFwd[i].b, 0.085f + 0.05f * Fat), 0.16f);
            float cb = Ellipsoid(p, V(sx * 0.42f, -0.06f, 0.4f), V(0.22f, 0.14f, 0.2f));
            d = Smin(d, cb, (0.12f + 0.1f * Cheek) * CheekK[i]);
            d += (0.015f + 0.04f * (1 - Fat) * (0.3f + Age)) * CheekK[1 - i] * Bump(p, V(sx * 0.48f, my + 0.12f, 0.45f), V(0.14f, 0.16f, 0.25f));
            d += (0.015f + 0.03f * Age) * Bump(p, V(sx * 0.72f, 0.3f, 0.3f), V(0.12f, 0.16f, 0.2f));
            d -= 0.035f * Age * (0.4f + Fat) * Bump(p, V(sx * (gw + 0.02f), my - 0.08f - jd * 0.6f, 0.25f), V(0.13f, 0.12f, 0.2f));
        }
        d = Smin(d, Ellipsoid(p, V(0, cyb + 0.14f - jd, 0.52f), V(0.12f + 0.5f * Chin, 0.14f, 0.18f)), 0.12f);
        for (int sx = -1; sx <= 1; sx += 2)
        {
            int i = I(sx);
            d -= 0.055f * Au[i][A6] * Bump(p, V(sx * 0.32f, -0.2f, 0.6f), V(0.14f, 0.1f, 0.12f));
            d -= 0.03f * Au[i][A12] * Bump(p, V(sx * 0.3f, my + 0.08f, 0.6f), V(0.1f, 0.1f, 0.12f));
            d = Smin(d, Capsule(p, browBone[i].a, browBone[i].b, Brow), 0.1f);
            d = Smin(d, Capsule(p, browSoft[i].a, browSoft[i].b, 0.045f), 0.06f);
        }
        float env = MathF.Exp(-Sq(x / envW) - Sq((y - 0.44f) / 0.13f)) * front;
        if (env > 1e-7f)
            d += (0.011f * Wrink + 0.007f * MathF.Max(a1m, a2m)) * MathF.Sin(y * 52 + 5 * VNoise(p * V(2.5f, 0.6f, 1.0f) + new Vector3(11))) * env;
        for (int sx = -1; sx <= 1; sx += 2)
            d += (0.004f * (0.3f + Age) + 0.012f * a4m) * MathF.Exp(-Sq((x - sx * 0.045f) / 0.013f) - Sq((y - 0.22f) / 0.08f)) * front;
        d += 0.006f * a9m * MathF.Sin(y * 90) * MathF.Exp(-Sq(x / 0.07f) - Sq((y - 0.1f) / 0.05f)) * front;
        for (int sx = -1; sx <= 1; sx += 2)
        {
            int i = I(sx);
            float ey = EyeY + EyeDy[i], cx = sx * EyeSep;
            d = Smax(d, -Ellipsoid(p, V(cx, ey + 0.03f, 0.72f), V(0.17f, 0.11f, Socket)), 0.07f);
        }
        for (int sx = -1; sx <= 1; sx += 2)
        {
            int i = I(sx); var a = Au[i];
            float ey = EyeY + EyeDy[i], cx = sx * EyeSep;
            var c = V(cx, ey, Ez);
            float w = EyeW;
            float t = Clamp(1 - Sq((x - cx) / w), 0, 1);
            float tc = Canthal * (x - cx) * sx;
            float yu = ey + hu[i] * MathF.Sqrt(t) + tc - InnerFold(x, cx, sx), yl = ey - hl[i] * t + tc;
            float o = MathF.Min(yu - y, y - yl);
            float lid = Smax(Sphere(p, c, Er + 0.016f), o, 0.01f);
            d = Smin(d, lid, 0.02f);
            d += CreaseK * (0.007f + 0.004f * Age) * MathF.Exp(-Sq((y - (yu + 0.045f + 0.02f * a[A5])) / 0.013f)) * Clamp(1 - Sq((x - cx) / (w * 1.05f)), 0, 1) * front;
            var b = V(cx, ey - 0.11f, 0.6f);
            d -= 0.014f * Bags * Bump(p, b, V(0.11f, 0.035f, 0.08f));
            d += 0.007f * Bags * Bump(p, b + V(0, -0.045f, 0), V(0.12f, 0.012f, 0.1f));
            float kc = 0.003f * Wrink + 0.004f * a[A6];
            for (int k = 0; k < 3; k++)
                d += kc * MathF.Exp(-Sq(Seg2(p, crow[3 * i + k].a, crow[3 * i + k].b) / 0.012f)) * front;
        }
        // the nose
        float tz = 0.74f + NoseProj;
        float nose = Smin(ConeCapsule(p, bridge, mid, 0.045f, 0.075f), ConeCapsule(p, mid, low, 0.075f, noseR2), 0.05f);
        nose = Smin(nose, Sphere(p, tip - V(0, 0, 0.055f), tipR), 0.05f);
        for (int sx = -1; sx <= 1; sx += 2)
            nose = Smin(nose, Sphere(p, V(NoseDev + sx * 0.11f, NoseBot + 0.055f + 0.02f * a9m, tz - 0.17f), wingR), 0.05f);
        for (int sx = -1; sx <= 1; sx += 2)
            nose = Smax(nose, -Ellipsoid(p, V(NoseDev + sx * 0.06f, NoseBot + 0.02f, tz - 0.12f), V(0.035f, 0.018f, 0.05f)), 0.015f);
        d = Smin(d, nose, 0.06f);
        // the mouth
        float a12 = AuAt(x, A12), a15 = AuAt(x, A15), a20 = AuAt(x, A20), a24 = AuAt(x, A24), a17 = AuAt(x, A17);
        float hw = MouthW * (1 + 0.14f * a12 + 0.15f * a20 - 0.08f * a24);
        float corner = 0.11f * a12 - 0.08f * a15 + MouthTilt * 0.5f * side;
        float xr = Clamp(x / hw, -1, 1);
        float ym = my + corner * xr * xr;
        float zl = 0.745f - 1.5f * x * x - 0.05f * a12 * xr * xr;
        float g = Gap, fall = MathF.Sqrt(Clamp(1 - xr * xr, 0, 1));
        float fp = MathF.Pow(fall, 0.6f);
        float ru = LipU * (1 - 0.5f * a24 - 0.25f * a12) * fp + 0.005f;
        float rl = LipL * (1 - 0.4f * a24 - 0.2f * a12) * fp + 0.005f;
        float yU = ym + g / 2 * fall + 0.7f * ru;
        float yL = ym - g / 2 * fall - 0.7f * rl - jd * 0.5f + 0.015f * a17;
        float ul = Smax(MathF.Sqrt(Sq(y - yU) + Sq(z - zl)) - ru, MathF.Abs(x) - hw, 0.02f);
        float ll = Smax(MathF.Sqrt(Sq(y - yL) + Sq(z - zl)) - rl, MathF.Abs(x) - hw, 0.02f);
        d = Smin(d, ul, 0.035f); d = Smin(d, ll, 0.035f);
        d = Smax(d, -Ellipsoid(p, cavC, cavR), 0.012f);
        d += 0.006f * MathF.Exp(-Sq(x / 0.03f)) * Clamp((y - my - 0.05f) / 0.04f, 0, 1) * Clamp((NoseBot - y) / 0.04f, 0, 1) * front;
        d -= 0.02f * a17m * Bump(p, V(0, -0.88f * fl - jd + 0.08f, 0.5f), V(0.12f, 0.08f, 0.1f));
        for (int sx = -1; sx <= 1; sx += 2)
        {
            int i = I(sx);
            d += 0.012f * Age * Bump(p, V(sx * (hsSide[i] - 0.01f), my + cornerSide[i] - 0.03f, 0.56f), V(0.03f, 0.04f, 0.06f));
            var qe = p - V(sx * SkullW, EarY, -0.14f);
            qe = new Vector3(qe.X, qe.Y * ce + qe.Z * se, -qe.Y * se + qe.Z * ce);
            float ear = Ellipsoid(qe, Vector3.Zero, V(0.05f, EarH, 0.12f));
            ear = Smax(ear, -Ellipsoid(qe, V(sx * 0.045f, 0.02f, 0.0f), V(0.03f, EarH * 0.7f, 0.075f)), 0.02f);
            if (!EarHidden) d = Smin(d, ear, 0.05f);
            d += dep[i] * MathF.Exp(-Sq(Capsule(p, fold[i].a, fold[i].b, 0) / 0.035f));
        }
        if (Scar)
        {
            float ds = Seg2(p, ScarA, ScarB);
            d += (0.005f * MathF.Exp(-Sq(ds / 0.018f)) - 0.002f * MathF.Exp(-Sq((ds - 0.035f) / 0.015f))) * front;
        }
        return d;
    }

    /// <summary>The head's surface lies within <see cref="HeadR0"/> of <see cref="HeadC"/> (it reaches 1.31 at most over
    /// the twelve sitters), and beyond <see cref="HeadSkip"/> its formula never falls under 0.357, above the 0.334 at which
    /// a shadow ray stops reading a distance: there the distance to the sphere stands in, a true lower bound, and the
    /// shadows, the occlusion and the materials are those of the full formula (checked by --check-bounds).</summary>
    public static readonly Vector3 HeadC = new(0, -0.1f, 0.05f);
    public const float HeadR0 = 1.32f, HeadSkip = 1.95f;
    public float HeadBounded(Vector3 p)
    {
        if (Opt.Bounds) { float r = (p - HeadC).Length(); if (r > HeadSkip) return r - HeadR0; }
        return Head(p);
    }

    public float Brows(Vector3 p)
    {
        if (Opt.Bounds)
        {
            float bb = Box(p, V(0, 0.15f, 0.62f), V(0.52f, 0.25f, 0.3f)) - 0.04f;
            if (bb > Opt.Margin) return bb;
        }
        float d = 9;
        for (int k = 0; k < 4; k++) d = MathF.Min(d, ConeCapsule(p, browHair[k].a, browHair[k].b, browHair[k].ra, browHair[k].rb));
        d -= 0.008f * VNoise(p * V(40, 25, 40));
        for (int k = 0; k < 12; k++) d = MathF.Min(d, Capsule(p, lashes[k].a, lashes[k].b, lashes[k].r));
        return d;
    }

    public float Eyes(Vector3 p) => MathF.Min(Sphere(p, V(-EyeSep, EyeY + EyeDy[0], Ez), Er), Sphere(p, V(EyeSep, EyeY + EyeDy[1], Ez), Er));

    public float Teeth(Vector3 p)
    {
        if (Gap < 0.012f) return 9;
        float hw = MouthW;
        float up = Ellipsoid(p, V(0, My + 0.025f + Gap * 0.1f, 0.63f), V(hw * 0.68f, 0.045f, 0.08f));
        float lo = Ellipsoid(p, V(0, My - 0.03f - Gap * 0.45f - Jd * 0.55f, 0.61f), V(hw * 0.6f, 0.04f, 0.075f));
        return MathF.Min(up, lo);
    }

    /// <summary>The epicanthic fold: the upper lid drawn down over the inner corner of the eye.</summary>
    float InnerFold(float x, float cx, int sx) => Fold <= 0 ? 0 : Fold * 0.032f * MathF.Exp(-Sq((x - (cx - sx * EyeW * 0.72f)) / 0.06f));

    public float HairD(Vector3 p)
    {
        if (Hair == "none") return 9;
        float x = p.X, y = p.Y, z = p.Z;
        bool longH = Hair is "long" or "wild", wild = Hair == "wild", bowl = Hair == "bowl", tight = Hair is "bun" or "crespine";
        bool curly = HairShape == "curly", straight = HairShape == "straight";
        float puff = tight ? 0 : curly ? 0.09f : straight ? -0.015f : 0.02f;    // curls stand off the head, straight hair lies on it
        float shell = Ellipsoid(p, V(0, 0.27f, -0.1f), V(SkullW + (wild ? 0.13f : tight ? 0.035f : 0.06f) + puff, (wild ? 1.0f : 0.94f) + puff * 0.6f, (wild ? 1.02f : 0.96f) + puff * 0.6f));
        if (longH) shell = Smin(shell, Ellipsoid(p, V(0, curly ? -0.5f : -0.7f, -0.32f), V(SkullW + 0.2f + 1.5f * puff, curly ? 0.95f : 1.1f, 0.6f + puff)), 0.35f);
        if (Hair == "bun") shell = Smin(shell, Ellipsoid(p, V(0, 0.05f, -1.0f), V(0.36f, 0.32f, 0.3f)), 0.12f);
        float amp = wild ? 1.7f : bowl ? 0.5f : tight ? 0.45f : 1;
        float take = amp * 0.15f + 0.005f;                                         // the most the locks can take off
        float sd = Seed % 89;
        float locks = !Male && longH ? FrontLocks(p, sd, curly, wild) : 9;
        if (Opt.Bounds && shell - take > Opt.Margin) return MathF.Min(shell - take, locks);
        float a = MathF.Atan2(x, z + 0.1f);
        float lck = Ridge(VNoise(V(a * 6, y * 0.9f, sd)));
        float fine = Ridge(VNoise(V(a * 19, y * 2.2f, sd + 3.3f)));
        float strands = (Swept ? 0.03f : 0.08f) * MathF.Pow(Ridge(VNoise(V(x * 7, 0, sd + 7))), 3);
        float line = bowl ? Hairline - 0.12f + 0.02f * VNoise(V(x * 30, 0, sd))
                          : Hairline + (Swept ? 0.22f : 0.1f) - 0.3f * MathF.Pow(MathF.Abs(x), 1.5f) + 0.07f * Fbm(p * V(9, 3, 9), 2) - strands;
        float zs = Clamp(z / 0.15f, 0, 1);
        float taper = Clamp((y - line) / 0.22f, 0, 1) * zs + (1 - zs);
        float surf;
        if (curly)          // tight spirals: many small round knots
            surf = 0.05f * lck * lck + 0.055f * Ridge(VNoise(p * 13 + new Vector3(sd))) + 0.03f * Ridge(VNoise(p * 26 + new Vector3(sd + 2))) - 0.035f;
        else if (straight)  // fine, combed and falling: grooves along the fall, little relief across it
            surf = 0.03f * lck * lck + 0.035f * Ridge(VNoise(V(a * 34, y * 0.6f, sd + 3.3f))) + 0.01f * Fbm(p * V(5, 1, 5), 2) - 0.025f;
        else                // waves: ridges that undulate as they fall
            surf = 0.07f * lck * lck + 0.022f * fine + 0.03f * MathF.Abs(MathF.Sin(y * 9 + a * 3 + 2 * VNoise(V(a * 4, y, sd)))) + 0.02f * Fbm(p * V(5, 2, 5), 2) - 0.04f;
        shell = shell - amp * surf * taper + 0.07f * (1 - taper);
        if (Seed % 3 == 0 || (!Male && Seed % 3 == 1))
            shell += 0.04f * MathF.Exp(-Sq(x / 0.035f)) * Clamp((y - 0.35f) / 0.1f, 0, 1) * Clamp((z + 0.3f) / 0.1f, 0, 1);
        float bottom = longH ? (curly ? -0.95f : -1.2f) + 0.32f * MathF.Abs(VNoise(V(a * 9, 0, sd + 1)))
                             : tight ? EarY - 0.25f
                             : bowl ? EarY + 0.05f + 0.03f * MathF.Abs(VNoise(V(a * 20, 0, sd + 1)))
                             : -0.2f + 0.3f * Clamp((z + 0.3f) / 0.3f, 0, 1) + 0.08f * MathF.Abs(VNoise(V(a * 11, 0, sd + 1)));
        float face = MathF.Max(MathF.Abs(x) - (longH ? SkullW + 0.02f : 0.9f), 0.1f - z);
        float cut = MathF.Max(bottom - y, -MathF.Max(face, y - line));
        float hair = Smax(shell, cut, 0.06f);
        if (!Male && longH) hair = Smin(hair, locks, 0.08f);
        if (Hair == "tonsure") hair = Smax(hair, y - 0.66f - 0.05f * Clamp(-z, 0, 1), 0.05f);
        return hair;
    }

    /// <summary>
    /// A woman's long hair falls in front of her shoulders as well as down her back: two locks from the temples,
    /// past the ears, onto the breast. Seen from the front at eighty characters it is the hair framing the face
    /// down to the shoulders, where a man's long hair is behind him, that says a woman.
    /// </summary>
    float FrontLocks(Vector3 p, float sd, bool curly, bool wild)
    {
        float x = MathF.Abs(p.X), sx = p.X < 0 ? -1 : 1;
        float spread = curly ? 0.08f : wild ? 0.05f : 0;
        float len = curly ? 1.3f : 1.65f + 0.2f * (MathF.Abs(MathF.Sin(sd * 3.1f)));   // how far down the breast
        var q = V(x, p.Y, p.Z);
        var t = V(SkullW - 0.04f, 0.32f, -0.02f);
        var m = V(SkullW + 0.12f + spread, -0.62f, 0.06f);
        var e = V(SkullW + 0.2f + spread, -0.1f - len, 0.26f);
        float d = Smin(ConeCapsule(q, t, m, 0.15f + spread, 0.17f + spread), ConeCapsule(q, m, e, 0.17f + spread, 0.1f), 0.1f);
        if (Opt.Bounds && d - 0.06f > Opt.Margin) return d;
        // strands along the fall: grooves across the lock, a wave down it, curls for curly hair
        float u = p.Y;
        float groove = curly ? 0.045f * Ridge(VNoise(p * 12 + new Vector3(sd + sx)))
                             : 0.03f * Ridge(VNoise(V((x - 0.06f * u) * 22, u * 0.8f, sd + 5 + sx))) + 0.012f * MathF.Sin(u * 7 + sd);
        // keep the lock off the cheek: never in front of the face's own surface
        float cheek = Ellipsoid(q, V(0, -0.1f, 0.25f), V(SkullW - 0.02f, 1.0f, 0.62f));
        return Smax(d - groove + 0.02f, -cheek, 0.04f);
    }

    public float BeardD(Vector3 p)
    {
        if (!(Beard || Moustache)) return 9;
        float x = p.X, y = p.Y, z = p.Z;
        float b = 9;
        float a = MathF.Atan2(x, z);
        float sd = Seed % 83;
        if (Beard)
        {
            b = Ellipsoid(p, V(0, -0.78f * FaceLen - 0.2f * BeardLen, 0.3f), V(Jaw * 0.95f, 0.38f + 0.4f * BeardLen, 0.42f));
            if (Opt.Bounds && b - 0.1f > Opt.Margin && !Moustache) return b - 0.1f;  // the clumps take off at most 0.089
            float tw = a * 6 + 1.6f * Fbm(p * V(3, 2, 3) + new Vector3(sd), 2) + y * 1.5f;
            float lck = Ridge(VNoise(V(tw, y * 2.2f, sd)));
            b = b - 0.055f * lck * lck * Clamp(0.5f + VNoise(V(a * 3, y, sd + 9)), 0, 1) - 0.045f * Fbm(p * V(7, 4, 7) + new Vector3(sd), 2);
            float top = y - (-0.35f * FaceLen + 0.08f * MathF.Abs(x) - 0.05f * VNoise(V(x * 9, 0, sd + 5)));
            b = Smax(b, top, 0.05f);
            b = Smax(b, -z - 0.05f, 0.05f);
            float lowY = -0.78f * FaceLen - 0.2f * BeardLen - (0.32f + 0.4f * BeardLen) * 0.9f;
            b = Smax(b, lowY + 0.09f * VNoise(V(x * 6, 0, sd + 2)) - y, 0.06f);
        }
        if (Moustache)
        {
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float m = Capsule(p, V(sx * 0.02f, My + 0.075f, 0.74f), V(sx * 0.24f, My - 0.06f + 0.12f * (1 - Age), 0.6f), 0.038f);
                b = MathF.Min(b, m - 0.015f * VNoise(p * V(30, 8, 30)));
            }
        }
        return b;
    }

    // ------------------------------------------------------------ the body
    public (float neck, float cloth) Body(Vector3 q)
    {
        float x = q.X, y = q.Y;
        float neck = ConeCapsule(q, V(0, -0.5f, -0.32f), V(0, -1.85f, -0.22f), (Male ? 0.44f : 0.39f) + 0.06f * Fat - 0.03f * Age, Male ? 0.55f : 0.5f);
        for (int sx = -1; sx <= 1; sx += 2)
            neck = Smin(neck, Capsule(q, V(sx * 0.5f, -0.45f, -0.25f), V(sx * 0.08f, -1.7f, 0.2f), 0.07f + 0.01f * Age), 0.12f - 0.05f * Age);
        if (Male) neck = Smin(neck, Ellipsoid(q, V(0, -1.3f, 0.24f), V(0.07f, 0.09f, 0.07f)), 0.07f);
        if (BareBody)
        {
            // the torso as skin, smooth as a carved bust; the upper arms hanging at the sides
            float t = Torso(q);
            for (int sx = -1; sx <= 1; sx += 2)
                t = Smin(t, ConeCapsule(q, V(sx * (Sw - 0.12f), ShY - 0.05f, -0.3f), V(sx * (Sw + 0.1f), ShY - 2.1f, -0.3f), 0.42f, 0.33f), 0.18f);
            return (Smin(neck, t, 0.15f), 9f);
        }
        float cloth = Torso(q);
        float drop = Clamp(-y - 1.65f, 0, 1);
        if (Opt.Bounds && cloth - 0.04f > Opt.Margin) cloth -= 0.04f * drop;     // the folds take off at most 0.04
        else
        {
            float n1 = Fbm(q * V(1.1f, 0.35f, 1.1f), 2);
            float folds = 0.6f * MathF.Abs(MathF.Sin(x * 5.2f + 2.4f * n1 + Ph[0])) + 0.4f * MathF.Abs(MathF.Sin(x * 9.1f - 1.7f * n1 + Ph[1]));
            cloth -= 0.04f * drop * folds;
        }
        foreach (var (sx, E, W) in Arms)
        {
            var S_ = Shoulder[I(sx)];
            float up = ConeCapsule(q, S_, E, 0.43f, 0.37f);
            var dv = Nrm(W - E); var We = W - 0.06f * dv;
            float fo = ConeCapsule(q, E, We, 0.36f, 0.44f);
            fo = Smax(fo, -ConeCapsule(q, We - 0.45f * dv, We + 0.2f * dv, 0.25f, 0.37f), 0.02f);
            float sleeve = Smin(up, fo, 0.12f);
            if (Opt.Bounds && sleeve - 0.023f > MathF.Min(cloth + 0.12f, Opt.Margin + 0.12f))
            {
                // beyond the blend the arm leaves the cloth as it is; far from both it is a bound
                if (sleeve - 0.023f < cloth + 0.12f) cloth = Smin(cloth, sleeve - 0.023f, 0.12f);
                continue;
            }
            float arm = sleeve - 0.03f * Fbm(q * 3.2f + new Vector3(sx * 5), 2);
            cloth = Smin(cloth, arm, 0.12f);
        }
        return (neck, cloth);
    }

    /// <summary>The robe's body without its folds or its arms: what a band, a trim or a collar lies on.</summary>
    public float Torso(Vector3 q)
    {
        float sw = Sw, sy = ShY;
        float chest = Ellipsoid(q, V(0, -3.0f, -0.25f), V(sw - 0.15f, 1.35f, 0.74f + 0.1f * Fat));
        chest = Smin(chest, Ellipsoid(q, V(0, -4.9f, -0.3f), V(sw - 0.1f, 1.6f, 0.78f + 0.1f * Fat)), 0.4f);   // below the frame's old edge
        float shl = Capsule(q, V(-(sw - 0.1f), sy, -0.3f), V(sw - 0.1f, sy, -0.3f), 0.44f);
        float cloth = Smin(chest, shl, 0.35f);
        for (int sx = -1; sx <= 1; sx += 2)
            cloth = Smin(cloth, Capsule(q, V(sx * 0.35f, -1.55f, -0.35f), V(sx * (sw - 0.35f), sy + 0.25f, -0.32f), 0.3f), 0.3f);
        cloth = Smin(cloth, Ellipsoid(q, V(0, -1.75f, -0.2f), V(0.75f, 0.3f, 0.58f)), 0.4f);
        if (!Male)
            for (int sx = -1; sx <= 1; sx += 2)
                cloth = Smin(cloth, Ellipsoid(q, V(sx * 0.42f, -2.78f, 0.32f), V(0.36f, 0.3f, 0.28f)), 0.25f);
        return cloth;
    }

    public float HoodD(Vector3 p)
    {
        float x = p.X, y = p.Y, z = p.Z;
        float outer = Ellipsoid(p, V(0, 0.34f, -0.12f), V(1.04f, 1.18f, 1.1f));
        outer = Smin(outer, ConeCapsule(p, V(0, 0.85f, -0.35f), V(0, 1.25f, -0.95f), 0.55f, 0.08f), 0.25f);
        outer = Smin(outer, Ellipsoid(p, V(0, -1.35f, -0.35f), V(1.5f, 1.25f, 1.0f)), 0.45f);
        float cav = Ellipsoid(p, V(0, 0.26f, 0.05f), V(0.95f, 1.1f, 1.08f));
        cav = Smin(cav, Ellipsoid(p, V(0, -1.0f, 0.0f), V(0.85f, 1.0f, 0.95f)), 0.3f);
        float d = Smax(outer, -cav, 0.04f);
        float ex = x / 0.66f, ey = (y + 0.12f) / 0.98f;
        float rr = MathF.Sqrt(ex * ex + ey * ey);
        float opening = MathF.Max(rr - 1, 0.25f - z);
        d = Smax(d, -opening, 0.06f);
        if (z > 0.2f) d -= 0.028f * MathF.Exp(-Sq((rr - 1.07f) / 0.06f));
        if (Opt.Bounds && d - 0.121f > Opt.Margin) return d - 0.121f;            // the folds take off at most 0.12
        float ang = MathF.Atan2(x, z + 0.5f);
        float n = Fbm(p * 0.9f, 2);
        float sd = Seed % 61;
        float a1 = Clamp(0.45f + 1.1f * VNoise(V(ang * 1.6f, y * 0.5f, sd)), 0, 1);
        float a2 = Clamp(0.3f + 1.1f * VNoise(V(ang * 2.3f, y * 0.7f, sd + 4)), 0, 1);
        float fold = Clamp(-y * 0.6f + 0.4f, 0.15f, 1) * (1 - 0.85f * MathF.Exp(-Sq((rr - 1) / 0.4f)) * (z > 0 ? 1 : 0));
        float f = a1 * MathF.Abs(MathF.Sin(ang * 6 + y * 1.3f + 1.8f * n + Ph[3])) + 0.6f * a2 * MathF.Abs(MathF.Sin(ang * 11 - y * 0.8f + 2.5f * n + Ph[4]));
        return d - 0.075f * fold * f;
    }

    public float VeilD(Vector3 p)
    {
        float x = p.X, y = p.Y, z = p.Z;
        float outer = Ellipsoid(p, V(0, 0.3f, -0.12f), V(SkullW + 0.13f, 1.0f, 1.0f));
        outer = Smin(outer, Ellipsoid(p, V(0, -1.25f, -0.42f), V(1.38f, 1.25f, 0.92f)), 0.4f);
        float cav = Ellipsoid(p, V(0, 0.28f, -0.06f), V(SkullW + 0.06f, 0.95f, 0.94f));
        float d = Smax(outer, -cav, 0.03f);
        float ex = x / 0.55f, ey = (y + 0.1f) / 0.84f;
        float rr = MathF.Sqrt(ex * ex + ey * ey);
        d = Smax(d, -MathF.Max(rr - 1, 0.2f - z), 0.05f);
        if (z > 0.2f) d -= 0.02f * MathF.Exp(-Sq((rr - 1.05f) / 0.06f));
        if (Opt.Bounds && d - 0.051f > Opt.Margin) return d - 0.051f;            // the folds take off at most 0.05
        float ang = MathF.Atan2(x, z + 0.5f);
        float fold = Clamp(-y * 0.5f + 0.3f, 0.1f, 1) * (1 - 0.85f * MathF.Exp(-Sq((rr - 1) / 0.4f)) * (z > 0 ? 1 : 0));
        return d - 0.05f * fold * MathF.Abs(MathF.Sin(ang * 7 + y * 1.1f + 1.6f * Fbm(p * 0.9f, 2) + Ph[5]));
    }

    public static float InsideHoodCavity(Vector3 p) => Ellipsoid(p, V(0, 0.26f, 0.05f), V(0.95f, 1.1f, 1.08f));

    public float HelmD(Vector3 p)
    {
        float dome = Ellipsoid(p, V(0, 0.3f, -0.08f), V(SkullW + 0.1f, 0.95f, 0.98f));
        dome = Smax(dome, 0.12f - p.Y, 0.03f);
        float band = MathF.Abs(Ellipsoid(p, V(0, 0.3f, -0.08f), V(SkullW + 0.12f, 0.97f, 1.0f))) - 0.02f;
        band = Smax(band, MathF.Abs(p.Y - 0.14f) - 0.05f, 0.01f);
        float nasal = Capsule(p, V(0, 0.2f, 0.98f), V(0, -0.22f, 1.02f + NoseOut * 0.3f), 0.045f);
        float rdg = Smax(MathF.Abs(p.X) - 0.035f, Ellipsoid(p, V(0, 0.3f, -0.08f), V(SkullW + 0.14f, 1.0f, 1.02f)), 0.01f);
        return MathF.Min(MathF.Min(dome, band), MathF.Min(nasal, rdg));
    }

    public float CrownD(Vector3 p)
    {
        const float y0 = 0.62f;
        var c = V(0, y0, -0.08f); var r = V(SkullW * 0.95f + 0.12f, 0.3f, 0.98f);
        float e = Ellipsoid(p, c, r);
        float ring = Smax(MathF.Abs(e) - 0.03f, MathF.Abs(p.Y - y0) - 0.08f, 0.01f);
        float ang = MathF.Atan2(p.X, p.Z);
        float v = ang / (2 * MathF.PI) * 9; v -= MathF.Floor(v);
        float tooth = MathF.Abs(v - 0.5f) * 2;
        float spike = Smax(MathF.Abs(e) - 0.025f, MathF.Max(p.Y - (y0 + 0.28f - 0.25f * tooth), y0 - p.Y), 0.01f);
        return MathF.Min(ring, spike);
    }

    public static float HandD(Vector3 q, Hand H)
    {
        float hs = H.Hs;
        var ql = Local(q, H.W, H.X, H.Y, H.Z);
        float d = Box(ql, V(0, 0.5f * hs, -0.01f * hs), V(0.28f * hs, 0.36f * hs, 0.035f * hs), 0.06f * hs);
        d = Smin(d, Ellipsoid(ql, V(0, 0.55f * hs, 0.0f), V(0.36f, 0.42f, 0.11f) * hs), 0.04f);
        d = Smin(d, Ellipsoid(ql, V(0.24f * hs, 0.3f * hs, -0.06f * hs), V(0.15f, 0.24f, 0.11f) * hs), 0.05f);
        d = Smin(d, Ellipsoid(ql, Vector3.Zero, V(0.2f, 0.3f, 0.13f) * hs), 0.08f);
        foreach (var (a, b, ra, rb) in H.Caps) d = Smin(d, ConeCapsule(q, a, b, ra, rb), 0.03f);
        return d;
    }

    static float Book(Vector3 q)
    {
        float d = Box(q, Vector3.Zero, V(0.52f, 0.7f, 0.12f), 0.03f);
        for (int cx = -1; cx <= 1; cx += 2)
            for (int cy = -1; cy <= 1; cy += 2)
                d = MathF.Min(d, Sphere(q, V(cx * 0.44f, cy * 0.62f, 0.14f), 0.05f));
        return d;
    }

    static float Skull(Vector3 q)
    {
        float x = q.X, z = q.Z;
        float d = Ellipsoid(q, V(0, 0.18f, -0.1f), V(0.7f, 0.75f, 0.88f));
        d = Smin(d, Ellipsoid(q, V(0, -0.3f, 0.3f), V(0.48f, 0.4f, 0.5f)), 0.2f);
        for (int sx = -1; sx <= 1; sx += 2)
        {
            d = Smin(d, Ellipsoid(q, V(sx * 0.44f, -0.18f, 0.32f), V(0.16f, 0.11f, 0.2f)), 0.08f);
            d = Smax(d, -Ellipsoid(q, V(sx * 0.23f, -0.06f, 0.74f), V(0.17f, 0.16f, 0.2f)), 0.04f);
            d += 0.03f * Bump(q, V(sx * 0.42f, 0.3f, 0.45f), V(0.12f, 0.15f, 0.2f));
        }
        d = Smax(d, -Ellipsoid(q, V(0, -0.33f, 0.8f), V(0.09f, 0.13f, 0.2f)), 0.02f);
        d = Smax(d, -Ellipsoid(q, V(0, -0.66f, 0.6f), V(0.4f, 0.06f, 0.3f)), 0.01f);
        float teeth = Smax(Ellipsoid(q, V(0, -0.6f, 0.55f), V(0.3f, 0.09f, 0.22f)), 0.012f - MathF.Abs(MathF.Sin(MathF.Atan2(x, z) * 16)) * 0.03f, 0.01f);
        return Smin(d, teeth, 0.01f);
    }

    public static float PropD(Prop pr, Vector3 q)
    {
        float gx = pr.Gx, gz = pr.Gz;
        switch (pr.Name)
        {
            case "book": return Book(Local(q, pr.C, pr.Bx, pr.By, pr.Bz));
            case "clasp": return Box(Local(q, pr.C, pr.Bx, pr.By, pr.Bz), V(0.55f, 0, 0), V(0.06f, 0.09f, 0.1f), 0.015f);
            case "pommel": return Ellipsoid(q, V(gx, -2.3f, gz), V(0.15f, 0.13f, 0.15f));
            case "grip": return Capsule(q, V(gx, -2.4f, gz), V(gx, -3.3f, gz), 0.072f) - 0.006f * MathF.Abs(MathF.Sin(q.Y * 60));
            case "guard":
                return Smin(Capsule(q, V(gx - 0.66f, -3.36f, gz), V(gx + 0.66f, -3.36f, gz), 0.06f),
                            MathF.Min(Sphere(q, V(gx - 0.7f, -3.36f, gz), 0.09f), Sphere(q, V(gx + 0.7f, -3.36f, gz), 0.09f)), 0.03f);
            case "blade":
                return Box(q, V(gx, -4.6f, gz), V(0.13f, 1.2f, 0.025f), 0.01f) + 0.03f * Clamp(-q.Y - 3.4f, 0, 1) * Clamp(MathF.Abs(q.X - gx) / 0.13f, 0, 1);
            case "skull": return Skull(Local(q, pr.C, pr.Bx, pr.By, pr.Bz) / pr.Sk) * pr.Sk;
        }
        throw new InvalidOperationException(pr.Name);
    }

    // ------------------------------------------------------------ all of it
    public Parts Eval(Vector3 pw)
    {
        var p = ToHead(pw); p += Warp(p);
        var qb = ToBody(pw);
        Parts o = default;
        o.Pl = p;
        float hb = (p - V(0, -0.15f, 0)).Length() - HeadR;
        if (hb < 0.35f)
        {
            o.Skin = HeadBounded(p);
            o.Eye = Eyes(p);
            o.Hair = HairD(p);
            float bd = BeardD(p);
            if (Beard)
                bd = Smax(bd, -Ellipsoid(p, V(0, My - Jd * 0.4f, 0.68f), V(MouthW + 0.05f, 0.08f + Gap * 0.6f + Jd * 0.4f, 0.25f)), 0.02f);
            o.Beard = MathF.Min(bd, Brows(p));
            o.Teeth = Teeth(p);
        }
        else { o.Skin = o.Eye = o.Hair = o.Beard = o.Teeth = hb; }
        var (neck, cloth) = Body(qb);
        float skin = Smin(o.Skin, neck, 0.15f);
        foreach (var H in Hands)
        {
            float b = (qb - H.Bc).Length() - H.Br;
            if (b < 0.35f) b = HandD(qb, H);
            skin = MathF.Min(skin, b);
        }
        o.Skin = skin; o.Cloth = cloth;
        if (Hooded)
        {
            float g = Garb == Headgear.Hood ? HoodD(p) : VeilD(p);
            o.Cloth = MathF.Min(cloth, g);
            o.Hair = MathF.Max(o.Hair, InsideHoodCavity(p));
        }
        float metal = 9, prop = 9, fur = 9, glow = 9; int pi = -1;
        if (HairKeep != null) o.Hair = MathF.Max(o.Hair, HairKeep(p));
        if (Garb == Headgear.Helm)
        {
            metal = HelmD(p);
            if (!(Hair is "long" or "wild")) o.Hair = Smax(o.Hair, 0.1f - p.Y, 0.05f);
        }
        if (Garb == Headgear.Crown) metal = CrownD(p);
        for (int k = 0; k < Props.Count; k++)
        {
            var pr = Props[k];
            if (pr.D == null)
            {
                float dd = PropD(pr, qb);
                if (pr.Alb < 0) metal = MathF.Min(metal, dd);
                else if (dd < prop) { prop = dd; pi = k; }
                continue;
            }
            var q = pr.InHead ? p : qb;
            float bnd = (q - pr.Bc).Length() - pr.Br;
            float d = bnd > 0.3f ? bnd : pr.D(q);
            switch (pr.M)
            {
                case Mat.Metal: metal = MathF.Min(metal, d); break;
                case Mat.Cloth: o.Cloth = MathF.Min(o.Cloth, d); break;
                case Mat.Fur: fur = MathF.Min(fur, d); break;
                case Mat.Glow: glow = MathF.Min(glow, d); break;
                case Mat.Skin: o.Skin = MathF.Min(o.Skin, d); break;
                case Mat.Hair: o.Hair = MathF.Min(o.Hair, d); break;
                default: if (d < prop) { prop = d; pi = k; } break;
            }
        }
        o.Metal = metal; o.Prop = prop; o.PropIndex = pi; o.Fur = fur; o.Glow = glow;
        return o;
    }

    public float Dist(Vector3 pw) => Eval(pw).Min;
}
