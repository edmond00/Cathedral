#nullable disable
// The sitter, drawn: sculpt.Sitter, sculpt2.Rough and sculpt3.Bust's parameters, ported from the prototype, from a seeded
// generator. Each stage has its own stream, as the prototype's had, so a later stage can draw more without changing
// who the earlier stages made. In the game every stream is a GameRng stream.
using System.Numerics;
using static Cathedral.Game.PortraitArt.Sdf;

namespace Cathedral.Game.PortraitArt;

static class Gen
{
    static Rng Stream(int seed, ulong tag) => new((ulong)seed * 0x9E3779B97F4A7C15UL ^ (tag * 0xD1B54A32D192ED03UL + 0x5851F42D4C957F2DUL));

    sealed class U
    {
        public readonly Rng R; public U(Rng r) => R = r;
        public float F(float a, float b) => (float)R.Uniform(a, b);
        public bool P(double p) => R.Random() < p;
        public int I(int n) => R.Integers(0, n);
        public T Pick<T>(T[] xs, double[] w = null)
        {
            if (w == null) return xs[I(xs.Length)];
            double t = R.Random() * w.Sum();
            for (int k = 0; k < xs.Length; k++) { t -= w[k]; if (t < 0) return xs[k]; }
            return xs[^1];
        }
        public float N() => (float)R.Normal();
    }

    // ---------------------------------------------------------------- emotions, as facial action units
    public static readonly string[] AUS = { "A1", "A2", "A4", "A5", "A6", "A7", "A9", "A12", "A15", "A17", "A20", "A24", "open", "lidLow" };
    sealed record Emo(Dictionary<string, float> Au, float Gx = 0, float Gy = 0, float Tilt = 0, float Roll = 0, (string, float)? Uni = null, (string, float)? Uni2 = null);
    static Dictionary<string, float> D(params (string, float)[] kv) => kv.ToDictionary(x => x.Item1, x => x.Item2);
    public static readonly Dictionary<string, object> EmotionNames = new();
    static readonly Dictionary<string, Emo> EMOTIONS = new()
    {
        ["calme"] = new(D(("lidLow", 0.15f))),
        ["sérénité"] = new(D(("lidLow", 0.55f), ("A12", 0.3f), ("A1", 0.15f)), Roll: 0.14f, Tilt: 0.06f),
        ["tristesse"] = new(D(("A1", 0.95f), ("A4", 0.4f), ("A15", 0.8f), ("A17", 0.45f), ("lidLow", 0.25f)), 0, -0.3f, 0.1f, 0.1f),
        ["douleur"] = new(D(("A1", 1.0f), ("A4", 0.7f), ("A15", 0.55f), ("A7", 0.45f), ("A20", 0.35f), ("open", 0.55f)), 0, 0.2f, -0.06f, 0.2f),
        ["colère"] = new(D(("A4", 1.0f), ("A7", 0.55f), ("A5", 0.4f), ("A24", 0.7f), ("A9", 0.4f), ("A17", 0.45f)), Tilt: 0.07f),
        ["fureur"] = new(D(("A4", 1.0f), ("A5", 0.55f), ("A9", 0.6f), ("A20", 0.45f), ("open", 0.75f)), Tilt: -0.04f),
        ["effroi"] = new(D(("A1", 0.85f), ("A2", 0.85f), ("A4", 0.35f), ("A5", 1.0f), ("A20", 0.6f), ("open", 0.4f)), 0.35f, 0.05f),
        ["mépris"] = new(D(("lidLow", 0.45f), ("A4", 0.2f)), 0, -0.12f, -0.14f, Uni: ("A12", 0.8f)),
        ["méfiance"] = new(D(("A7", 0.8f), ("A24", 0.35f)), 0.5f, 0, Uni: ("A4", 0.7f), Uni2: ("A2", 0.45f)),
        ["joie"] = new(D(("A6", 0.85f), ("A12", 1.0f), ("open", 0.25f)), Roll: 0.08f),
        ["extase"] = new(D(("A1", 0.65f), ("A2", 0.55f), ("A5", 0.25f), ("open", 0.35f)), 0, 0.75f, -0.2f, 0.16f),
        ["lassitude"] = new(D(("lidLow", 0.65f), ("A1", 0.35f), ("A15", 0.4f)), 0, -0.25f, 0.1f),
        ["sévérité"] = new(D(("A4", 0.5f), ("A24", 0.55f), ("lidLow", 0.2f), ("A17", 0.35f))),
    };

    public static readonly Gesture[] POSES = { Gesture.Prayer, Gesture.Blessing, Gesture.Heart, Gesture.Sword, Gesture.Skull, Gesture.Crossed };
    static readonly Dictionary<Gesture, string[]> FEEL = new()
    {
        [Gesture.Prayer] = new[] { "sérénité", "tristesse", "extase", "douleur", "lassitude" },
        [Gesture.Blessing] = new[] { "sérénité", "sévérité", "calme", "tristesse" },
        [Gesture.Heart] = new[] { "tristesse", "douleur", "sérénité", "effroi" },
        [Gesture.Sword] = new[] { "colère", "fureur", "sévérité", "mépris", "méfiance" },
        [Gesture.Skull] = new[] { "lassitude", "tristesse", "effroi", "méfiance", "calme" },
        [Gesture.Crossed] = new[] { "sérénité", "tristesse", "effroi", "extase", "joie" },
        [Gesture.Candle] = new[] { "sérénité", "tristesse", "effroi", "lassitude", "extase" },
        [Gesture.Chalice] = new[] { "sérénité", "extase", "calme", "sévérité" },
        [Gesture.Staff] = new[] { "sévérité", "calme", "mépris", "lassitude", "colère" },
        [Gesture.Key] = new[] { "sévérité", "méfiance", "calme", "joie" },
        [Gesture.Oath] = new[] { "sévérité", "colère", "sérénité", "effroi" },
        [Gesture.Cheek] = new[] { "lassitude", "tristesse", "méfiance", "calme" },
        [Gesture.Sleeves] = new[] { "calme", "sérénité", "lassitude", "méfiance", "sévérité" },
        [Gesture.Scroll] = new[] { "calme", "sévérité", "méfiance", "mépris" },
        [Gesture.Spear] = new[] { "sévérité", "colère", "méfiance", "calme", "fureur" },
        [Gesture.Dagger] = new[] { "méfiance", "colère", "mépris", "effroi", "fureur" },
        [Gesture.Bowl] = new[] { "lassitude", "tristesse", "douleur", "sérénité", "effroi" },
        [Gesture.Purse] = new[] { "méfiance", "mépris", "calme", "joie", "sévérité" },
        [Gesture.Hammer] = new[] { "calme", "sévérité", "lassitude", "colère", "joie" },
    };

    /// <summary>The pose, among all of them, as what the sitter wears makes likely: a crozier for a mitre, a sword for mail.</summary>
    static Gesture Pose4(Bust b, U w)
    {
        var names = new[] { Gesture.Prayer, Gesture.Blessing, Gesture.Heart, Gesture.Sword, Gesture.Skull, Gesture.Crossed, Gesture.Candle, Gesture.Chalice, Gesture.Staff, Gesture.Key, Gesture.Oath, Gesture.Cheek, Gesture.Sleeves, Gesture.Scroll,
                            Gesture.Spear, Gesture.Dagger, Gesture.Bowl, Gesture.Purse, Gesture.Hammer };
        var wt = new double[] { 1, 0.8, 0.8, 0.6, 0.8, 0.8, 1.1, 0.6, 0.6, 0.5, 0.6, 0.8, 0.8, 0.6, 0.45, 0.45, 0.45, 0.45, 0.45 };
        void K(Gesture n, double f) => wt[Array.IndexOf(names, n)] *= f;
        switch (b.Garb)
        {
            case Headgear.Mitre: K(Gesture.Staff, 6); K(Gesture.Blessing, 2); K(Gesture.Chalice, 2); K(Gesture.Sword, 0.1); break;
            case Headgear.Helm or Headgear.Coif or Headgear.Kettle: K(Gesture.Sword, 4); K(Gesture.Spear, 4); K(Gesture.Oath, 2); K(Gesture.Chalice, 0.3); K(Gesture.Scroll, 0.3); K(Gesture.Bowl, 0.3); break;
            case Headgear.Cap: K(Gesture.Hammer, 2); K(Gesture.Purse, 1.5); break;
            case Headgear.Kerchief: K(Gesture.Bowl, 2); K(Gesture.Sleeves, 1.5); K(Gesture.Hammer, 1.5); break;
            case Headgear.Crown: K(Gesture.Sword, 2); K(Gesture.Oath, 2); K(Gesture.Key, 2); break;
            case Headgear.Thorns: K(Gesture.Prayer, 2); K(Gesture.Crossed, 2); K(Gesture.Heart, 2); K(Gesture.Sword, 0); K(Gesture.Dagger, 0); K(Gesture.Spear, 0); break;
            case Headgear.Hood: K(Gesture.Sleeves, 2.5); K(Gesture.Candle, 1.5); K(Gesture.Skull, 1.5); break;
            case Headgear.Veil or Headgear.Wimple: K(Gesture.Prayer, 1.5); K(Gesture.Candle, 1.5); K(Gesture.Chalice, 1.5); K(Gesture.Sword, 0.2); break;
            case Headgear.Brim: K(Gesture.Staff, 3); K(Gesture.Scroll, 1.5); break;
            case Headgear.Turban or Headgear.Skullcap: K(Gesture.Scroll, 3); K(Gesture.Cheek, 1.5); K(Gesture.Key, 1.5); break;
            case Headgear.Hennin or Headgear.Circlet: K(Gesture.Cheek, 2); K(Gesture.Heart, 1.5); K(Gesture.Sword, 0.2); break;
        }
        if (Given.Role is Role rp) wt = Wardrobe.Mask(names, wt, Wardrobe.Outfits[rp].Pose);
        return w.Pick(names, wt);
    }

    // ---------------------------------------------------------------- hands
    static readonly Dictionary<string, ((float, float, float)[] fingers, string thumb, (float, float) tcurl)> HANDPOSES = new()
    {
        ["flat"] = (Enumerable.Repeat((0.05f, 0.05f, 0.03f), 4).ToArray(), "along", (0.1f, 0.1f)),
        ["relaxed"] = (new[] { (0.25f, 0.3f, 0.2f), (0.3f, 0.35f, 0.25f), (0.35f, 0.4f, 0.25f), (0.4f, 0.45f, 0.3f) }, "along", (0.2f, 0.25f)),
        ["cup"] = (new[] { (0.45f, 0.45f, 0.3f), (0.45f, 0.5f, 0.3f), (0.5f, 0.5f, 0.3f), (0.5f, 0.55f, 0.35f) }, "out", (0.2f, 0.2f)),
        ["grip"] = (Enumerable.Repeat((1.15f, 1.25f, 0.9f), 4).ToArray(), "across", (0.35f, 0.45f)),
        ["bless"] = (new[] { (0.0f, 0.05f, 0.05f), (0.0f, 0.05f, 0.05f), (1.3f, 1.4f, 1.0f), (1.3f, 1.45f, 1.0f) }, "across", (0.5f, 0.6f)),
    };
    static readonly Dictionary<string, Vector3> THUMB = new()
    {
        ["along"] = Nrm(V(0.5f, 1, -0.35f)), ["out"] = Nrm(V(1, 0.6f, -0.4f)), ["across"] = Nrm(V(-0.25f, 0.7f, -1.0f)),
    };

    static (Vector3 X, Vector3 Y, Vector3 Z) HandAxes(Vector3 Y, Vector3 Zd, int side)
    {
        Y = Nrm(Y); var Z = Nrm(Zd - Vector3.Dot(Zd, Y) * Y);
        var X = side < 0 ? Vector3.Cross(Z, Y) : Vector3.Cross(Y, Z);
        return (Nrm(X), Y, Z);
    }

    public static (Vector3 X, Vector3 Y, Vector3 Z) Axes(Vector3 Y, Vector3 Xa, Vector3 Zd)
    {
        Y = Nrm(Y); var X = Nrm(Xa - Vector3.Dot(Xa, Y) * Y);
        var Z = Nrm(Vector3.Cross(X, Y));
        if (Vector3.Dot(Z, Zd) < 0) Z = -Z;
        return (X, Y, Z);
    }

    public static Hand BuildHand(Vector3 W, Vector3 X, Vector3 Y, Vector3 Z, string pose, float hs)
    {
        var (fingers, tmode, tcurl) = HANDPOSES[pose];
        var caps = new List<(Vector3, Vector3, float, float)>();
        Vector3 ToBody(Vector3 q) => W + q.X * X + q.Y * Y + q.Z * Z;
        void Chain(Vector3 b0, Vector3 d0, float[] lens, float[] curls, float r0)
        {
            var pts = new List<Vector3> { b0 }; float a = 0;
            for (int k = 0; k < lens.Length; k++)
            {
                a += curls[k];
                var d = Nrm(d0 * MathF.Cos(a) + V(0, 0, -1) * MathF.Sin(a));
                pts.Add(pts[^1] + lens[k] * d);
            }
            var rs = new[] { r0, r0 * 0.92f, r0 * 0.84f, r0 * 0.76f };
            for (int k = 0; k < pts.Count - 1; k++) caps.Add((ToBody(pts[k]), ToBody(pts[k + 1]), rs[k], rs[k + 1]));
        }
        float[] xs = { 0.26f, 0.085f, -0.095f, -0.265f }, ys = { 0.92f, 0.95f, 0.92f, 0.84f }, spread = { 0.07f, 0.0f, -0.05f, -0.12f };
        float[] lens = { 0.78f, 0.86f, 0.8f, 0.62f }, rad = { 0.088f, 0.09f, 0.085f, 0.074f };
        for (int k = 0; k < 4; k++)
        {
            float L = lens[k] * hs; var (c1, c2, c3) = fingers[k];
            Chain(V(xs[k] * hs, ys[k] * hs, 0), Nrm(V(MathF.Sin(spread[k]), MathF.Cos(spread[k]), 0)), new[] { L * 0.46f, L * 0.3f, L * 0.24f }, new[] { c1, c2, c3 }, rad[k] * hs);
        }
        var tb = V(0.3f * hs, 0.18f * hs, -0.06f * hs); var t0 = THUMB[tmode];
        var tp = new List<Vector3> { tb, tb + 0.4f * hs * t0 }; float ta = 0;
        var tl = new[] { 0.3f * hs, 0.26f * hs }; var tc = new[] { tcurl.Item1, tcurl.Item2 };
        for (int k = 0; k < 2; k++) { ta += tc[k]; tp.Add(tp[^1] + tl[k] * Nrm(t0 * MathF.Cos(ta) + V(0, 0, -1) * MathF.Sin(ta))); }
        var tr = new[] { 0.12f * hs, 0.1f * hs, 0.09f * hs, 0.08f * hs };
        for (int k = 0; k < 3; k++) caps.Add((ToBody(tp[k]), ToBody(tp[k + 1]), tr[k], tr[k + 1]));
        return new Hand { W = W, X = X, Y = Y, Z = Z, Hs = hs, Caps = caps.ToArray(), Bc = W + 0.8f * hs * Y, Br = 1.25f * hs };
    }

    // ---------------------------------------------------------------- the sitter
    public static Bust Make(int seed, Gesture? pose = null, string emotion = null)
    {
        var b = new Bust { Seed = seed, Given = Given };
        // ---- sculpt.Sitter
        var u = new U(Stream(seed, 1));
        b.Male = u.P(0.55);
        if (Given.Sex != null) b.Male = Given.Sex == "M";
        b.Age = Given.AgeOf(u.F(0, 1));
        b.Fat = MathF.Pow(u.F(0, 1), 2);
        float m = b.Male ? 1 : 0;
        b.SkullW = u.F(0.74f, 0.84f);
        b.FaceLen = u.F(0.92f, 1.12f) + 0.05f * m;
        b.Jaw = u.F(0.52f, 0.68f) + 0.07f * m + 0.08f * b.Fat;
        b.Chin = u.F(0.14f, 0.24f) + 0.04f * m;
        b.Cheek = u.F(0, 1);
        b.Brow = u.F(0.06f, 0.1f) + 0.035f * m;
        b.NoseOut = u.F(0.2f, 0.34f);
        b.NoseHook = u.F(-0.04f, 0.08f);
        b.NoseW = u.F(0.07f, 0.11f);
        b.Socket = u.F(0.09f, 0.13f) + 0.03f * b.Age;
        b.LidDrop = u.F(0, 0.025f) + 0.015f * b.Age;
        b.Beard = b.Male && u.P(0.5);
        b.BeardLen = u.F(0.2f, 0.7f);
        b.Hair = u.Pick(new[] { "none", "short", "long" }, b.Male ? new[] { 0.2, 0.4, 0.4 } : new[] { 0.05, 0.25, 0.7 });
        b.Garb = u.Pick(new[] { Headgear.Hood, Headgear.Helm, Headgear.Crown, Headgear.Bare }, new[] { 0.45, 0.2, 0.15, 0.2 });
        b.Side = u.P(0.5) ? 1 : -1;
        b.KeyUp = u.F(0.35f, 0.8f);
        b.MoonX = u.F(-0.5f, 0.5f);
        b.SkinAlb = u.F(0.45f, 0.85f);
        b.HairTone = u.F(0.08f, 0.7f);
        b.ClothAlb = u.F(0.15f, 0.4f);
        b.Accent = u.P(0.5) ? "gold" : "purple";
        b.Wrink = b.Age * b.Age;

        var vf = new U(Stream(seed, 22));
        if (Variety >= 2) Face2a(b, vf);
        // ---- sculpt2.Rough
        u = new U(Stream(seed, 7));
        for (int k = 0; k < 5; k++)
        {
            var w = Nrm(V(u.N(), u.N(), u.N()));
            b.Wk[k] = w * u.F(1.3f, 3.2f);
        }
        for (int k = 0; k < 5; k++) b.Wph[k] = u.F(0, 6.28f);
        for (int k = 0; k < 5; k++) b.Wa[k] = V(u.N(), u.N(), u.N()) * 0.012f;
        b.EyeDy[0] = u.F(-0.02f, 0.02f); b.EyeDy[1] = 0;
        b.BrowDy[0] = u.F(-0.035f, 0.035f); b.BrowDy[1] = u.F(-0.035f, 0.035f);
        b.CheekK[0] = u.F(0.8f, 1.2f); b.CheekK[1] = u.F(0.8f, 1.2f);
        b.NoseDev = u.F(-0.04f, 0.04f);
        b.MouthTilt = u.F(-0.07f, 0.07f);
        b.Bags = u.F(0.2f, 1.0f) * (0.3f + b.Age);
        b.Scar = u.P(0.3);
        float sc = u.P(0.5) ? 1 : -1;
        b.ScarA = V(sc * u.F(0.12f, 0.22f), u.F(-0.22f, -0.14f), 0);
        b.ScarB = V(sc * u.F(0.45f, 0.55f), u.F(-0.45f, -0.32f), 0);
        b.Stubble = b.Male && !b.Beard && u.P(0.6);
        b.Moustache = b.Male && !b.Beard && u.P(0.3);
        for (int k = 0; k < 8; k++) b.Ph[k] = u.F(0, 6.28f);
        b.Swept = u.P(0.45);

        // ---- sculpt3.Bust: the canon
        u = new U(Stream(seed, 13));
        b.BrowY = 0.2f;
        float fl = b.FaceLen;
        b.ChinY = -0.88f * fl - b.Chin;
        float lower = b.BrowY - b.ChinY;
        b.NoseBot = b.BrowY - lower * u.F(0.47f, 0.53f);
        b.TipY = b.NoseBot + 0.05f;
        b.My = b.NoseBot - (b.NoseBot - b.ChinY) * u.F(0.3f, 0.37f);
        float forehead = b.BrowY - b.NoseBot;
        b.Hairline = b.BrowY + forehead * u.F(0.86f, 1.02f) - 0.1f + (b.Male ? 0.14f * b.Age : 0);
        b.EyeSep = u.F(0.29f, 0.33f);
        b.EyeY = 0.03f; b.Er = 0.125f; b.Ez = 0.585f;
        b.MouthW = b.EyeSep * u.F(0.72f, 0.84f);
        b.Canthal = u.F(-0.02f, 0.12f);
        b.EarY = (b.BrowY + b.NoseBot) / 2;
        b.EarH = (b.BrowY - b.NoseBot) * 0.48f;
        b.HandS = (b.Male ? 1.0f : 0.9f) * u.F(0.95f, 1.04f);
        b.GonW = b.Jaw * 0.86f;
        b.NoseProj = u.F(0.17f, 0.25f) + 0.02f * m;
        b.LipU = u.F(0.034f, 0.048f) * (1.2f - 0.2f * m) * (1 - 0.25f * b.Age);
        b.LipL = b.LipU * u.F(1.15f, 1.35f);
        if (Variety >= 2) Face2b(b, vf);
        if (!b.Male)
        {
            // and finer features: a smaller, straighter nose, a fuller mouth, a smaller ear
            b.NoseProj *= 0.86f; b.NoseW *= 0.86f; b.NoseHook *= 0.55f; b.NoseDev *= 0.5f;
            b.LipU *= 1.15f; b.LipL *= 1.12f; b.MouthW *= 0.94f; b.EarH *= 0.9f;
        }
        var garb0 = b.Garb;
        var vg = new U(Stream(seed, 23));
        if (Variety >= 3) Garb3(b, vg);
        if (Variety >= 6) Look6(b, Given, new U(Stream(seed, 26)));
        // ---- the pose and the feeling
        var pose0 = u.Pick(POSES);
        b.Pose = pose ?? (Variety >= 4 ? Pose4(b, new U(Stream(seed, 24))) : pose0);
        var feel = FEEL[b.Pose];
        b.Emotion = emotion ?? feel[u.I(feel.Length)];
        if (Given.Plate > 0) { b.Pose = Gesture.Sleeves; b.Emotion = "calme"; }      // a plate: hands out of sight, the face at rest
        var E = EMOTIONS[b.Emotion];
        float kk = u.F(0.8f, 1.05f);
        int side = u.P(0.5) ? 1 : -1;
        for (int i = 0; i < 2; i++)
            for (int a = 0; a < AUS.Length; a++) b.Au[i][a] = kk * E.Au.GetValueOrDefault(AUS[a], 0);
        int Ix(int sx) => sx < 0 ? 0 : 1; int AuI(string a) => Array.IndexOf(AUS, a);
        if (E.Uni is var (ua, uv)) b.Au[Ix(side)][AuI(ua)] = MathF.Max(b.Au[Ix(side)][AuI(ua)], kk * uv);
        if (E.Uni2 is var (ub, ubv)) { b.Au[Ix(side)][AuI(ub)] = MathF.Max(b.Au[Ix(side)][AuI(ub)], kk * ubv); b.Au[Ix(-side)][AuI(ub)] = 0; }
        for (int i = 0; i < 2; i++) b.Au[i][Bust.LIDLOW] = MathF.Min(1, b.Au[i][Bust.LIDLOW] + b.LidDrop * 8);
        b.Byaw = u.F(-0.35f, 0.35f);
        b.Yaw = Math.Clamp(b.Byaw * 0.7f + u.F(-0.2f, 0.2f), -0.45f, 0.45f);
        b.Tilt = u.F(-0.04f, 0.06f) + E.Tilt * kk;
        b.Roll = u.F(-0.05f, 0.05f) + E.Roll * kk * side;
        float g0 = E.Gx * side + u.F(-0.05f, 0.05f), g1 = E.Gy + u.F(-0.03f, 0.03f);
        b.GazeX = g0 - 0.6f * b.Yaw; b.GazeY = g1 - 0.5f * b.Tilt;
        float open = MathF.Max(b.Au[0][Bust.OPEN], b.Au[1][Bust.OPEN]);
        b.Gap = 0.07f * open; b.Jd = 0.1f * open;
        if (!b.Male && garb0 == Headgear.Hood && u.P(0.6) && Variety < 3) b.Garb = Headgear.Veil;
        b.Ground = u.Pick(new[] { "nimbus", "moon", "dark" }, new[] { 0.35, 0.35, 0.3 });
        if (b.Pose == Gesture.Sword && b.Ground == "nimbus") b.Ground = "moon";
        b.Moon = b.Ground == "moon";
        b.FrameX = 0; b.FrameY = -1.35f; b.FrameHalf = 2.4f;
        b.HeadR = 2.05f;
        var v = new U(Stream(seed, 21));      // the variety: drawn apart, so the sitters above stay who they were
        if (Variety >= 1) Vary1(b, v, g0, g1, side, E, kk);
        if (Given.Plate > 0) Plate(b);
        BuildPose(b, u);
        if (Given.Plate > 0) { b.Hands.Clear(); b.Arms.Clear(); }
        b.EyeHue = u.P(0.5) ? "gold" : "violet";
        if (Variety >= 6) b.EyeHue = b.EyeC is "mauve" or "purple" ? "violet" : "gold";
        if (Variety >= 1) Dress1(b, v);
        if (Variety >= 3) Dress3(b, vg);
        if (Variety >= 5) Ground5(b, new U(Stream(seed, 25)));
        if (Given.Plate > 0) { b.Ground = "dark"; b.Moon = false; }
        b.Finish();
        return b;
    }

    /// <summary>An ethnographic plate: every people drawn the same way, so only the faces differ. Square to the
    /// viewer but for a slight turn, always the same way; the same soft light from the same side; the gaze level and
    /// on the viewer; nothing held, nothing worn but the hair. The seed's light, turn, lean and gaze are put aside.</summary>
    static void Plate(Bust b)
    {
        b.Side = -1;
        b.Byaw = 0; b.Yaw = 0; b.BRoll = 0; b.Roll = 0; b.Tilt = 0.01f;      // square to the camera
        b.GazeX = 0; b.GazeY = 0;
        b.BareBody = true;                                                   // no garment, nothing worn
        if (b.Hair == "crespine") b.Hair = "bun";
        b.ShY = -2.25f; b.SwK = 0.9f;
        b.Light = "plate";
        b.KeyDir = V(-0.5f, 0.6f, 0.85f);         // a high window to one side, the same for every plate
        b.FillDir = V(0.5f, 0.15f, 0.85f);
        b.RimDir = V(0.8f, 0.35f, -0.5f); b.RimK = 0.7f;
        b.Patch = 0;
        for (int i = 0; i < 2; i++) for (int a = 0; a < AUS.Length; a++) b.Au[i][a] = 0;
        b.Au[0][Bust.LIDLOW] = b.Au[1][Bust.LIDLOW] = MathF.Min(1, 0.12f + b.LidDrop * 8);
        b.Gap = 0; b.Jd = 0;
    }

    // ---------------------------------------------------------------- round 2: the face
    /// <summary>A kind of face first, then each measure drawn within it, so the measures agree with each other.</summary>
    static void Face2a(Bust b, U v)
    {
        float m = b.Male ? 1 : 0;
        b.Build = v.Pick(new[] { "plain", "gaunt", "heavy", "broad", "fine", "craggy" },
                         b.Male ? new[] { 0.25, 0.17, 0.14, 0.15, 0.14, 0.15 } : new[] { 0.28, 0.12, 0.12, 0.06, 0.36, 0.06 });
        switch (b.Build)
        {
            case "gaunt":
                b.Fat = v.F(0, 0.08f); b.SkullW = v.F(0.72f, 0.8f); b.FaceLen = v.F(1.05f, 1.2f) + 0.04f * m;
                b.Jaw = v.F(0.5f, 0.62f) + 0.05f * m; b.Chin = v.F(0.16f, 0.26f) + 0.03f * m; b.Cheek = v.F(0.7f, 1);
                b.Socket = v.F(0.13f, 0.17f) + 0.03f * b.Age; b.Brow = v.F(0.09f, 0.13f) + 0.02f * m; break;
            case "heavy":
                b.Fat = v.F(0.55f, 1); b.SkullW = v.F(0.8f, 0.9f); b.FaceLen = v.F(0.86f, 0.98f) + 0.04f * m;
                b.Jaw = v.F(0.66f, 0.8f) + 0.05f * m; b.Chin = v.F(0.1f, 0.18f) + 0.03f * m; b.Cheek = v.F(0, 0.4f);
                b.Socket = v.F(0.08f, 0.11f); b.Brow = v.F(0.05f, 0.09f) + 0.03f * m; break;
            case "broad":
                b.Fat = v.F(0.1f, 0.45f); b.SkullW = v.F(0.86f, 0.94f); b.FaceLen = v.F(0.9f, 1.05f) + 0.05f * m;
                b.Jaw = v.F(0.68f, 0.82f) + 0.04f * m; b.Chin = v.F(0.2f, 0.3f) + 0.03f * m; b.Cheek = v.F(0.4f, 1);
                b.Socket = v.F(0.1f, 0.14f); b.Brow = v.F(0.1f, 0.14f) + 0.03f * m; break;
            case "fine":
                b.Fat = v.F(0, 0.25f); b.SkullW = v.F(0.7f, 0.77f); b.FaceLen = v.F(0.95f, 1.1f);
                b.Jaw = v.F(0.46f, 0.56f) + 0.04f * m; b.Chin = v.F(0.1f, 0.16f) + 0.02f * m; b.Cheek = v.F(0.3f, 0.8f);
                b.Socket = v.F(0.08f, 0.11f) + 0.02f * b.Age; b.Brow = v.F(0.05f, 0.08f) + 0.02f * m; break;
            case "craggy":
                b.Fat = v.F(0, 0.3f); b.SkullW = v.F(0.76f, 0.86f); b.FaceLen = v.F(1.0f, 1.15f) + 0.04f * m;
                b.Jaw = v.F(0.58f, 0.74f) + 0.05f * m; b.Chin = v.F(0.2f, 0.3f) + 0.03f * m; b.Cheek = v.F(0.5f, 1);
                b.Socket = v.F(0.12f, 0.16f) + 0.03f * b.Age; b.Brow = v.F(0.11f, 0.15f) + 0.03f * m; break;
        }
        // the nose: its own kind
        b.Nose = v.Pick(new[] { "straight", "small", "hooked", "broad", "long", "broken" },
                        b.Male ? new[] { 0.3, 0.15, 0.17, 0.13, 0.13, 0.12 } : new[] { 0.38, 0.3, 0.1, 0.08, 0.08, 0.06 });
        (b.NoseHook, b.NoseW) = b.Nose switch
        {
            "small" => (v.F(-0.06f, 0.0f), v.F(0.06f, 0.08f)),
            "hooked" => (v.F(0.1f, 0.18f), v.F(0.08f, 0.11f)),
            "broad" => (v.F(-0.03f, 0.04f), v.F(0.12f, 0.15f)),
            "long" => (v.F(0.02f, 0.09f), v.F(0.07f, 0.1f)),
            _ => (v.F(-0.03f, 0.07f), v.F(0.075f, 0.11f)),
        };
        if (b.Build == "craggy" && b.Nose == "small") b.Nose = "hooked";
        b.Wrink = b.Age * b.Age * (b.Build == "gaunt" || b.Build == "craggy" ? 1.3f : 1);
        if (!b.Male)
        {
            // a woman's face whatever its kind: the jaw narrower, the chin and the brow's ridge smaller, the face shorter,
            // the sockets shallower, so that she does not read as a man at eighty characters
            b.Jaw *= 0.86f; b.Chin *= 0.68f; b.Brow *= 0.5f; b.FaceLen *= 0.95f; b.Socket *= 0.85f;
        }
    }

    static void Face2b(Bust b, U v)
    {
        float m = b.Male ? 1 : 0;
        b.EyeSep = v.F(0.27f, 0.35f);
        b.Er = v.F(0.112f, 0.135f);
        b.MouthW = b.EyeSep * v.F(0.66f, 0.9f) * (b.Build == "heavy" || b.Build == "broad" ? 1.08f : 1);
        b.NoseProj = b.Nose switch
        {
            "small" => v.F(0.12f, 0.17f), "long" => v.F(0.26f, 0.33f), "hooked" => v.F(0.22f, 0.3f), "broad" => v.F(0.16f, 0.22f),
            _ => v.F(0.17f, 0.25f),
        } + 0.02f * m;
        if (b.Nose == "broken") { b.NoseDev = v.F(0.05f, 0.09f) * (v.P(0.5) ? 1 : -1); b.NoseHook = v.F(0.04f, 0.12f); }
        b.LipU = v.F(0.026f, 0.054f) * (1.2f - 0.2f * m) * (1 - 0.3f * b.Age);
        b.LipL = b.LipU * v.F(1.1f, 1.45f);
        b.EarH *= v.F(0.85f, 1.3f);
        b.EarAng = v.F(0.1f, 0.55f);
        // an asymmetry: an eye set lower, a brow fallen
        if (v.P(0.35)) b.EyeDy[0] = v.F(-0.045f, 0.045f);
        if (v.P(0.25)) b.BrowDy[v.I(2)] -= v.F(0.03f, 0.06f);
        b.Patch = v.P(Given.Role is Role ro0 ? Wardrobe.Outfits[ro0].EyePatch : 0.07) ? (v.P(0.5) ? 1 : -1) : 0;
        if (Given.Plate > 0) b.Patch = 0;      // drawn all the same, so the streams after it keep their place
        if (b.Patch != 0) b.Props.AddRange(Kit.EyePatch(b, b.Patch));
    }

    // ---------------------------------------------------------------- round 3: what is worn
    static void Garb3(Bust b, U w)
    {
        b.Garb = b.Male
            ? w.Pick(new[] { Headgear.Hood, Headgear.Helm, Headgear.Crown, Headgear.Bare, Headgear.Mitre, Headgear.Coif, Headgear.Skullcap, Headgear.Circlet, Headgear.Thorns, Headgear.Brim, Headgear.Turban },
                     new[] { 0.2, 0.09, 0.07, 0.14, 0.07, 0.08, 0.07, 0.04, 0.05, 0.07, 0.12 })
            : w.Pick(new[] { Headgear.Hood, Headgear.Veil, Headgear.Crown, Headgear.Bare, Headgear.Coif, Headgear.Circlet, Headgear.Thorns, Headgear.Brim, Headgear.Turban, Headgear.Hennin, Headgear.Wimple, Headgear.Barbette, Headgear.Chaplet },
                     new[] { 0.06, 0.11, 0.06, 0.15, 0.02, 0.1, 0.03, 0.03, 0.06, 0.12, 0.11, 0.1, 0.1 });
        if (Given.Role is Role rg)
        {
            var o = Wardrobe.Outfits[rg];
            var keys = o.Garb.Keys.Where(g => Wardrobe.Fits(g, b.Male)).ToArray();
            b.Garb = w.Pick(keys, keys.Select(g => o.Garb[g] * Wardrobe.Lean(g, b.Male)).ToArray());
        }
        float bareDraw = w.F(0, 1);
        if (Given.Bare) b.Garb = bareDraw < 0.6f ? Headgear.Bare : bareDraw < 0.85f ? Headgear.Circlet : Headgear.Crown;
        if (Given.Garb is Headgear gg) b.Garb = gg;
        if (Given.Plate > 0) b.Garb = Headgear.Bare;      // a plate: nothing on the head, not even a circlet
        b.Hair = b.Male
            ? w.Pick(new[] { "none", "short", "long", "tonsure", "bowl", "wild" }, new[] { 0.12, 0.25, 0.25, 0.12, 0.12, 0.14 })
            : w.Pick(new[] { "short", "long", "braids", "wild", "bowl", "bun", "crespine" }, new[] { 0.02, 0.48, 0.22, 0.1, 0.01, 0.05, 0.12 });      // the hair is what says a woman at eighty characters
        if (Given.Bare && b.Hair == "none") b.Hair = "short";
        if (Given.Style != null) b.Hair = Given.Style;
        if (b.Hair == "crespine" && !(b.Garb is Headgear.Bare or Headgear.Circlet or Headgear.Crown or Headgear.Barbette or Headgear.Thorns)) b.Hair = "bun";
        if (b.Garb == Headgear.Chaplet && b.Hair is "bun" or "crespine" or "short" or "bowl") b.Hair = "long";      // a chaplet is worn on the hair let down
        if (b.Garb == Headgear.Barbette && b.Hair is "long" or "wild" or "braids" && w.P(0.6)) b.Hair = "crespine";
        if (Given.Role is Role rh && b.Male && b.Garb is Headgear.Bare or Headgear.Skullcap or Headgear.Hood && w.P(Wardrobe.Outfits[rh].Tonsure)) b.Hair = "tonsure";
        if (b.Hair == "tonsure" && !(b.Garb is Headgear.Bare or Headgear.Skullcap or Headgear.Hood)) b.Hair = "short";
        if (b.Hair == "braids" && b.Garb is Headgear.Hood or Headgear.Veil or Headgear.Coif or Headgear.Hennin or Headgear.Wimple or Headgear.Kerchief) b.Hair = "long";
        b.HairGrey = (b.Age > 0.6f && w.P(0.65)) || w.P(0.04);
        b.SkinHue = w.Pick(new[] { "ochre", "ashen", "pale", "livid" }, new[] { 0.5, 0.25, 0.17, b.Age > 0.5f ? 0.08 : 0.02 });
        if (b.SkinHue == "ochre" && b.Age > 0.66f && w.P(0.5)) b.SkinHue = "ashen";
        bool ears = !(b.Garb is Headgear.Hood or Headgear.Veil or Headgear.Coif or Headgear.Hennin or Headgear.Wimple or Headgear.Barbette or Headgear.Kerchief) && !(b.Hair is "long" or "wild" or "crespine");
        var jn = new[] { Trinket.None, Trinket.Sign, Trinket.Medallion, Trinket.Torc, Trinket.Earrings };
        var jw = new[] { 0.45, 0.17, 0.13, b.Male ? 0.1 : 0.03, ears ? (b.Male ? 0.05 : 0.25) : 0 };
        if (Given.Role is Role rj) { jw = Wardrobe.Mask(jn, jw.Select(x => x > 0 ? 1.0 : 0).ToArray(), Wardrobe.Outfits[rj].Jewel); if (!ears) jw[4] = 0; if (jw.Sum() <= 0) jw[0] = 1; }
        b.Jewel = w.Pick(jn, jw);
    }

    static void Dress3(Bust b, U w)
    {
        float sd = w.F(0, 50);
        switch (b.Garb)
        {
            case Headgear.Mitre: b.Props.AddRange(Kit.Mitre(b, w.F(1.15f, 1.45f))); break;
            case Headgear.Coif: b.Props.Add(Kit.Coif(b, out var keep)); b.HairKeep = keep; break;
            case Headgear.Skullcap: b.Props.Add(Kit.Skullcap(b)); break;
            case Headgear.Wimple: b.Props.AddRange(Kit.Wimple(b, sd)); break;
            case Headgear.Barbette: b.Props.AddRange(Kit.Barbette(b, w.F(0.3f, 0.45f), sd)); break;
            case Headgear.Circlet: b.Props.AddRange(Kit.Circlet(b, w.F(0.4f, 0.52f))); break;
            case Headgear.Thorns: b.Props.Add(Kit.Thorns(b, w.F(0.45f, 0.58f), sd)); break;
            case Headgear.Chaplet: b.Props.Add(Kit.Chaplet(b, w.F(0.42f, 0.55f), sd)); break;
            case Headgear.Brim: b.Props.Add(Kit.BrimHat(b, w.F(1.4f, 1.8f))); break;
            case Headgear.Turban: b.Props.Add(Kit.Turban(b, w.F(0, 1), sd)); break;
            case Headgear.Hennin: b.Props.AddRange(Kit.Hennin(b, w.F(1.5f, 2.1f))); break;
            case Headgear.Kerchief: b.Props.AddRange(Kit.Kerchief(b, sd)); break;
            case Headgear.Kettle: b.Props.Add(Kit.Kettle(b, w.F(1.35f, 1.6f))); break;
            case Headgear.Cap: b.Props.AddRange(Kit.Cap(b, sd, w.F(0, 1))); break;
        }
        if (b.Hair == "braids") b.Props.Add(Kit.Braids(b, w.F(0.6f, 1.4f)));
        if (b.Hair == "crespine") b.Props.AddRange(Kit.Crespine(b));
        if (Given.Plate > 0) b.Jewel = Trinket.None;
        switch (b.Jewel)
        {
            case Trinket.Sign: b.Props.AddRange(Kit.Chain(b, w.F(0.4f, 1.0f), true)); break;
            case Trinket.Medallion: b.Props.AddRange(Kit.Chain(b, w.F(0.4f, 1.0f), false)); break;
            case Trinket.Torc: b.Props.Add(Kit.Torc(b)); break;
            case Trinket.Earrings: b.Props.Add(Kit.Earrings(b)); break;
        }
    }

    // ---------------------------------------------------------------- round 5: what lies behind
    static void Ground5(Bust b, U w)
    {
        var names = new[] { "nimbus", "moon", "dark", "eclipse", "mandorla", "rays", "arch", "stars", "diaper" };
        var wt = new double[] { 1.2, 0.9, 0.6, 0.5, 0.3, 0.33, 0.8, 0.6, 0.7 };
        void K(string n, double f) => wt[Array.IndexOf(names, n)] *= f;
        bool holy = b.Garb is Headgear.Thorns or Headgear.Mitre || b.Pose is Gesture.Prayer or Gesture.Blessing or Gesture.Chalice or Gesture.Crossed;
        if (holy) { K("nimbus", 1.6); K("mandorla", 3); K("rays", 2); }
        if (b.Pose is Gesture.Sword or Gesture.Spear or Gesture.Dagger || b.Garb is Headgear.Helm or Headgear.Coif or Headgear.Kettle) { K("nimbus", 0); K("mandorla", 0); K("rays", 0.3); K("eclipse", 2); K("moon", 1.5); }
        if (b.Pose is Gesture.Skull or Gesture.Cheek) { K("eclipse", 2); K("stars", 1.5); }
        if (b.Garb is Headgear.Crown or Headgear.Circlet or Headgear.Hennin or Headgear.Turban) { K("diaper", 2.5); K("arch", 1.5); }
        if (b.Light == "candle") { K("arch", 2); K("dark", 2); K("nimbus", 0.5); }
        b.Ground = w.Pick(names, wt);
        b.Moon = b.Ground == "moon";
        b.RayN = 2 * w.I(8) + 16;
        b.ArchW = w.F(1.6f, 2.3f); b.ArchX = w.F(-0.3f, 0.3f);
        b.PatK = w.F(0.4f, 0.7f); b.PatGold = w.P(0.4);
    }

    /// <summary>How many of the variety rounds apply (0: the prototype's sitters).</summary>
    public static int Variety = 99;
    /// <summary>The game's arguments for every sitter of the run; what it leaves unset is drawn from the seed.</summary>
    [ThreadStatic] static Look given;
    public static Look Given { get => given ??= new(); set => given = value; }

    // ---------------------------------------------------------------- round 6: the look the game asks for
    /// <summary>Skin, eyes, hair and their shapes: the game's seven arguments, set in the sculpture and its colours.
    /// Drawn from a stream of its own (26), every draw made whether or not the argument is given, so giving one
    /// changes nothing else about the sitter.</summary>
    static void Look6(Bust b, Look l, U w)
    {
        string Draw(string[] set, string given) { var d = set[w.I(set.Length)]; return given ?? d; }
        b.SkinC = Draw(Look.Skins, l.Skin); b.EyeC = Draw(Look.EyeColors, l.Eyes); b.HairC = Draw(Look.HairColors, l.Hair);
        b.HairShape = Draw(Look.HairShapes, l.HairShape); b.EyeShape = Draw(Look.EyeShapes, l.EyeShape);
        b.Grey = l.Greying ? Math.Clamp((b.Age - 0.5f) / 0.42f, 0, 1) : 0;
        b.Grey = b.Grey * b.Grey * (3 - 2 * b.Grey);
        var (sL, sy, sp, _, _) = Look.SkinTone(b.SkinC);
        var (hL, hy, hp) = Look.HairTone(b.HairC, b.Grey);
        b.SkinAlb = 0.14f + 0.78f * sL + w.F(-0.03f, 0.03f);
        b.HairTone = 0.12f + 0.76f * hL;
        b.HairGrey = b.Grey > 0.5f || b.HairC is "grey" or "white";
        b.SkinHue = b.SkinC;
        // the eye's shape: the lids' opening, the outer corner's lift, the crease, the inner fold, the socket's depth
        float z = w.F(-1, 1);
        switch (b.EyeShape)
        {
            case "slanted": b.Canthal = 0.2f + 0.05f * z; b.LidUK = 0.72f; b.LidLK = 0.85f; b.EyeW = 0.148f; b.CreaseK = 0.25f; b.Fold = 0.75f; b.Socket *= 0.7f; break;
            case "round": b.Canthal = 0.015f * z; b.LidUK = 1.28f; b.LidLK = 1.2f; b.EyeW = 0.146f; b.CreaseK = 1.35f; b.Fold = 0; b.Socket *= 1.12f; break;
            default: b.Canthal = 0.07f + 0.03f * z; b.LidUK = 0.92f; b.LidLK = 0.72f; b.EyeW = 0.166f; b.CreaseK = 1; b.Fold = 0; break;
        }
        // the robe's hue kept apart from the hair's and, where it can be, from the skin's, so both are seen against it
        int hf = Look.Family(hy, hp), sf = Look.Family(sy, sp);
        var hues = new[] { "grey", "umber", "purple" }; var wt = new[] { 0.3, 0.2, 0.5 };     // family 0, 1, 2
        for (int k = 0; k < 3; k++) if (k == hf) wt[k] = 0;
        if (wt.Where((x, k) => k != sf).Sum() > 0) wt[sf] = 0;
        b.ClothHue = w.Pick(hues, wt);
    }

    // ---------------------------------------------------------------- round 1: the body turned, the light, the frame
    static void Vary1(Bust b, U v, float g0, float g1, int side, Emo E, float kk)
    {
        float turn = v.P(0.45) ? v.F(0.32f, 0.62f) * (v.P(0.5) ? 1 : -1) : v.F(-0.28f, 0.28f);
        b.Byaw = turn;
        b.Yaw = Math.Clamp(b.Byaw * 0.75f + v.F(-0.22f, 0.22f), -0.62f, 0.62f);
        b.BRoll = v.F(-0.05f, 0.05f);
        b.Roll += 0.5f * b.BRoll;
        b.GazeX = g0 - 0.6f * b.Yaw; b.GazeY = g1 - 0.5f * b.Tilt;
        b.ShY = v.F(-2.35f, -2.05f);
        b.SwK = v.F(0.92f, 1.1f);
        b.Light = v.Pick(new[] { "side", "high", "low", "front", "back" }, new[] { 0.38, 0.2, 0.12, 0.15, 0.15 });
        float sd = b.Side;
        switch (b.Light)
        {
            case "side": b.KeyDir = V(sd * 0.85f, b.KeyUp, 0.32f); break;
            case "high": b.KeyDir = V(sd * v.F(0.15f, 0.45f), 1.3f, v.F(0.3f, 0.55f)); break;
            case "low": b.KeyDir = V(sd * v.F(0.3f, 0.6f), -v.F(0.45f, 0.7f), 0.7f); b.FillDir = V(-sd * 0.3f, 0.6f, 0.8f); break;
            case "front": b.KeyDir = V(sd * v.F(0.15f, 0.35f), v.F(0.25f, 0.5f), 0.95f); break;
            case "back": b.KeyDir = V(sd * 0.95f, v.F(0.2f, 0.5f), -v.F(0.3f, 0.55f)); b.RimK = 1.7f; b.RimDir = V(-sd * 0.8f, 0.4f, -0.45f); break;
        }
    }

    static void Dress1(Bust b, U v)
    {
        b.Finish();
        // the frame: near or far, high or low, room left where the face looks
        bool handsLow = b.Pose is Gesture.Prayer or Gesture.Crossed or Gesture.Skull or Gesture.Heart or Gesture.Sleeves or Gesture.Chalice or Gesture.Candle or Gesture.Bowl or Gesture.Purse or Gesture.Dagger or Gesture.Hammer;
        b.FrameHalf = v.F(handsLow ? 2.3f : 2.1f, 2.72f);
        float top = v.F(1.0f, 1.3f) + (b.Garb is Headgear.Hood or Headgear.Crown or Headgear.Barbette ? 0.15f : b.Garb is Headgear.Turban or Headgear.Brim or Headgear.Kettle or Headgear.Cap ? 0.25f : b.Garb == Headgear.Kerchief ? 0.1f : 0);
        if (b.Garb is Headgear.Mitre or Headgear.Hennin) { top = v.F(1.85f, 2.15f); b.FrameHalf = MathF.Max(b.FrameHalf, v.F(2.55f, 2.85f)); }
        if (Given.Frame == "near") b.FrameHalf = b.Garb is Headgear.Mitre or Headgear.Hennin ? 2.1f : 1.62f;      // head and shoulders, for reading a face
        if (Given.Plate > 0) { b.FrameHalf = 2.8f; top = b.Hair is "bun" ? 1.5f : 1.35f; }      // head, shoulders and chest, the head high in the window
        b.FrameY = top - b.FrameHalf;
        var look = b.FromHead(V(0, 0, 1)) - b.FromHead(Vector3.Zero);
        b.FrameX = v.F(-0.12f, 0.12f) + 0.55f * look.X;
        if (Given.Plate > 0) b.FrameX = 0;
        if (b.Flame is Vector3 fl && Given.Plate == 0)
        {
            var face = b.FromHead(V(0, -0.35f, 0.6f));
            b.Light = "candle"; b.KeyDir = Nrm(Nrm(b.FromBody(fl) - face) + V(0, 0, 1.1f)); b.FillDir = V(-b.Side * 0.3f, 0.5f, 0.8f); b.RimK = 0.6f;
        }
        // a collar, a trim or a band
        bool close = b.Hooded || b.Garb is Headgear.Coif or Headgear.Hennin or Headgear.Wimple or Headgear.Kerchief;
        bool armed = b.Garb is Headgear.Helm or Headgear.Coif or Headgear.Kettle;
        var cn = new[] { Neckline.None, Neckline.Fur, Neckline.High, Neckline.Orphrey, Neckline.Pallium, Neckline.Cloak, Neckline.Gorget };
        var cw = close ? new[] { 0.35, 0, 0, 0.25, 0.15, 0.25, armed ? 0.25 : 0 } : new[] { 0.22, 0.2, 0.16, 0.14, 0.1, 0.18, armed ? 0.3 : 0.04 };
        if (Given.Role is Role rc) { cw = Wardrobe.Mask(cn, cw.Select(x => x > 0 ? 1.0 : 0).ToArray(), Wardrobe.Outfits[rc].Collar); if (cw.Sum() <= 0) cw[0] = 1; }
        b.Collar = v.Pick(cn, cw);
        b.FurAlb = v.F(0.25f, 0.65f);
        if (Given.Plate > 0) b.Collar = Neckline.None;      // a plain garment, nothing to date or rank the sitter
        b.Finish();
        switch (b.Collar)
        {
            case Neckline.Fur: b.Props.Add(Kit.FurMantle(b, v.F(0, 50), v.F(0, 1))); break;
            case Neckline.High: b.Props.AddRange(Kit.HighCollar(b, v.F(0.25f, 0.5f), b.Gold)); break;
            case Neckline.Orphrey: b.Props.Add(Kit.Band(b, false, v.F(0.15f, 0.24f))); break;
            case Neckline.Pallium: b.Props.Add(Kit.Band(b, true, v.F(0.1f, 0.14f))); break;
            case Neckline.Cloak: b.Props.AddRange(Kit.Cloak(b, v.F(0, 50), b.Gold)); break;
            case Neckline.Gorget: b.Props.AddRange(Kit.Gorget(b, v.F(0.3f, 0.5f))); break;
        }
    }

    static void BuildPose(Bust s, U u)
    {
        float hs = s.HandS;
        Vector3 J() => V(u.F(-0.04f, 0.04f), u.F(-0.04f, 0.04f), u.F(-0.03f, 0.03f));
        float sw = ((s.Male ? 1.8f : 1.55f) + 0.1f * s.Fat) * s.SwK;
        s.Sw = sw;
        s.Shoulder[0] = V(-sw, s.ShY, -0.3f); s.Shoulder[1] = V(sw, s.ShY, -0.3f);
        Hand AddHand(Vector3 W, Vector3 Y, Vector3 Zd, int side, string pose)
        {
            var (X, Y_, Z) = HandAxes(Y, Zd, side);
            var H = BuildHand(W, X, Y_, Z, pose, hs);
            s.Hands.Add(H); return H;
        }
        void Arm(int sx, Vector3 E, Vector3 W) => s.Arms.Add((sx, E, W));
        void Belt(int sx)      // the other hand loose at the belt, out of the way of what the first holds
        {
            var W2 = V(sx * 0.95f, -3.75f, 0.68f) + J();
            AddHand(W2, V(-sx * 0.35f, -0.5f, 0.8f), V(sx * 0.3f, 0.2f, 1), sx, "relaxed");
            Arm(sx, V(sx * 1.65f, -4.1f, 0.1f), W2);
        }
        switch (s.Pose)
        {
            case Gesture.Prayer:
            {
                float lean = u.F(0.12f, 0.3f);
                foreach (int sx in new[] { -1, 1 })
                {
                    var W = V(sx * 0.115f * hs, -3.45f, 0.95f);
                    AddHand(W, V(0, 1, lean), V(sx, 0, 0), sx, "flat");
                    Arm(sx, V(sx * 1.3f, -3.85f, 0.2f) + J(), W);
                }
                break;
            }
            case Gesture.Blessing:
            {
                var W = V(-1.3f, -2.75f, 0.9f) + J();
                AddHand(W, V(0.06f, 1, 0.08f), V(0, 0, -1), -1, "bless");
                Arm(-1, V(-1.85f, -3.85f, 0.3f), W);
                var C = V(0.78f, -2.95f, 0.9f);
                var (bx, by, bz) = Axes(V(-0.15f, 1, -0.35f), V(1, 0, 0), V(0, 0.3f, 1));
                s.Props.Add(new Prop { Name = "book", Alb = 0.2f, C = C, Bx = bx, By = by, Bz = bz });
                s.Props.Add(new Prop { Name = "clasp", Alb = -1, C = C, Bx = bx, By = by, Bz = bz });
                var W2 = C + bz * (0.15f + 0.11f * hs) + bx * 0.32f - by * 0.62f;
                AddHand(W2, -0.45f * bx + 0.9f * by, bz, 1, "flat");
                Arm(1, V(1.75f, -3.9f, 0.1f), W2);
                break;
            }
            case Gesture.Heart:
            {
                var W = V(-0.2f, -3.3f, 0.62f) + J();
                AddHand(W, V(0.68f, 0.72f, 0), V(0, 0.1f, 1), -1, "relaxed");
                Arm(-1, V(-1.4f, -3.95f, 0.35f), W);
                Arm(1, V(s.Sw + 0.1f, -3.9f, -0.1f), V(s.Sw + 0.15f, -5.2f, 0.1f));
                break;
            }
            case Gesture.Sword:
            {
                float gx = 0, gz = 1.05f;
                foreach (var (nm, alb) in new[] { ("pommel", -1f), ("grip", 0.12f), ("guard", -1f), ("blade", -1f) })
                    s.Props.Add(new Prop { Name = nm, Alb = alb, Gx = gx, Gz = gz });
                var W = V(-0.95f * hs, -2.86f, gz + 0.13f);
                AddHand(W, V(1, 0, 0.08f), V(0, 0, 1), -1, "grip");
                Arm(-1, V(-1.55f, -3.85f, 0.3f), W);
                var W2 = V(0.52f * hs, -2.03f, gz - 0.04f);
                AddHand(W2, V(-1, -0.1f, 0.18f), V(0, 1, 0), 1, "relaxed");
                Arm(1, V(1.6f, -3.5f, 0.25f), W2);
                break;
            }
            case Gesture.Skull:
            {
                var W = V(0.9f, -3.38f, 0.62f) + J();
                var H = AddHand(W, V(-0.4f, 0, 0.92f), V(0, -1, 0), 1, "cup");
                Arm(1, V(1.75f, -3.95f, 0), W);
                float sk = 0.72f;
                var palm = W + 0.55f * hs * H.Y;
                var C = palm + V(0, 0.11f * hs + 0.52f, 0);
                var Fw = Nrm(V(-0.45f, -0.05f, 1));
                var (cx, cy, cz) = Axes(V(0, 1, 0), Vector3.Cross(V(0, 1, 0), Fw), Fw);
                s.Props.Add(new Prop { Name = "skull", Alb = 0.58f, C = C, Bx = cx, By = cy, Bz = cz, Sk = sk });
                var W2 = C + V(-0.55f * hs - 0.16f, 0.7f, 0.02f);
                AddHand(W2, V(1, -0.28f, 0.1f), V(0.25f, 1, 0), -1, "relaxed");
                Arm(-1, V(-1.5f, -3.8f, 0.3f), W2);
                break;
            }
            case Gesture.Candle:
            {
                float cxp = u.F(-0.1f, 0.25f), czp = 1.0f;
                var bot = V(cxp, -3.35f, czp);
                float len = u.F(1.0f, 1.45f);
                s.Props.AddRange(Kit.Candle(bot, len, 0.085f));
                var W = V(cxp - 0.95f * hs, -2.95f + 0.25f * (len - 1.2f), czp + 0.13f);
                AddHand(W, V(1, 0, 0.08f), V(0, 0, 1), -1, "grip");
                Arm(-1, V(-1.55f, -3.9f, 0.3f), W);
                var W2 = V(cxp + 0.62f, -3.62f, czp - 0.3f);
                AddHand(W2, V(-0.45f, 0, 0.9f), V(0, -1, 0), 1, "cup");
                Arm(1, V(1.7f, -4.0f, 0.05f), W2);
                s.Flame = bot + V(0, len + 0.17f, 0);
                break;
            }
            case Gesture.Chalice:
            {
                float sc = u.F(0.85f, 1.05f);
                var c = V(u.F(-0.1f, 0.1f), -2.25f, 1.05f);
                s.Props.Add(Kit.Chalice(c, sc));
                float ys = c.Y - 0.5f * sc;
                var W = V(c.X - 0.95f * hs, ys - 0.05f, c.Z + 0.12f);
                AddHand(W, V(1, 0, 0.08f), V(0, 0, 1), -1, "grip");
                Arm(-1, V(-1.5f, -3.9f, 0.35f), W);
                var W2 = V(c.X + 0.62f, c.Y - 0.72f * sc - 0.3f, c.Z - 0.32f);
                AddHand(W2, V(-0.45f, 0, 0.9f), V(0, -1, 0), 1, "cup");
                Arm(1, V(1.7f, -3.95f, 0.1f), W2);
                break;
            }
            case Gesture.Key:
            {
                var W = V(-1.25f - 0.95f * hs * 0.5f, -2.45f, 0.95f) + J();
                var gx = W.X + 0.95f * hs; 
                AddHand(W, V(1, 0, 0.08f), V(0, 0, 1), -1, "grip");
                Arm(-1, V(-1.85f, -3.8f, 0.3f), W);
                float ks = u.F(1.25f, 1.6f);
                s.Props.Add(Kit.Key(V(gx, W.Y + 0.5f * ks, W.Z - 0.13f), ks));
                var W2 = V(0.15f, -3.3f, 0.62f) + J();
                AddHand(W2, V(-0.68f, 0.72f, 0), V(0, 0.1f, 1), 1, "relaxed");
                Arm(1, V(1.4f, -3.95f, 0.35f), W2);
                break;
            }
            case Gesture.Staff:
            {
                int sx = u.P(0.5) ? 1 : -1;
                float fx = sx * u.F(0.95f, 1.2f), fz = 0.85f;
                string head = s.Garb == Headgear.Mitre ? "crook" : s.Garb is Headgear.Crown or Headgear.Thorns ? "sign" : u.P(Given.Role is Role.Religious ? 0.6 : Given.Role is Role.Peasant or Role.Pauper or Role.Military or Role.Outlaw ? 0 : 0.3) ? "sign" : "knob";
                float top = u.F(0.9f, 1.6f);
                // a sign is borne beside the head and clear of it, where it is seen: at a staff's height it stood over the picture's edge
                if (head == "sign") { top -= 1.3f; fx += sx * 0.32f; }
                s.Props.AddRange(Kit.Staff(s, V(fx, -7.5f, fz), top, head, 0.075f));
                // the near hand high, the far hand crossing the body below it
                var W = V(fx - sx * 0.95f * hs, -2.6f, fz + 0.13f);
                AddHand(W, V(sx, 0, 0.08f), V(0, 0, 1), -sx, "grip");
                Arm(-sx, V(-sx * 1.5f, -3.85f, 0.4f), W);
                var W2 = V(fx + sx * 0.95f * hs, -3.45f, fz + 0.12f);
                AddHand(W2, V(-sx, 0, 0.08f), V(0, 0, 1), sx, "grip");
                Arm(sx, V(sx * 1.7f, -4.1f, 0.2f), W2);
                break;
            }
            case Gesture.Spear:
            {
                int sx = u.P(0.5) ? 1 : -1;
                float fx = sx * u.F(1.5f, 1.7f), fz = 0.7f;      // well out to the side: a spear's shaft before the face cut it in two
                s.Props.AddRange(Kit.Staff(s, V(fx, -7.5f, fz), u.F(0.4f, 0.9f), "spear", 0.07f));
                var W = V(fx - sx * 0.95f * hs, -2.7f, fz + 0.13f);
                AddHand(W, V(sx, 0, 0.08f), V(0, 0, 1), -sx, "grip");
                Arm(-sx, V(-sx * 0.6f, -3.95f, 0.75f), W);
                var W2 = V(-sx * 0.2f, -3.3f, 0.62f) + J();      // the other hand on the heart
                AddHand(W2, V(sx * 0.68f, 0.72f, 0), V(0, 0.1f, 1), sx, "relaxed");
                Arm(sx, V(sx * 1.4f, -3.95f, 0.35f), W2);
                break;
            }
            case Gesture.Dagger:
            {
                int sx = u.P(0.5) ? 1 : -1;
                var W = V(-sx * (0.45f + 0.95f * hs * 0.5f), -2.75f, 1.08f) + J();
                AddHand(W, V(sx, 0, 0.08f), V(0, 0, 1), -sx, "grip");
                Arm(-sx, V(-sx * 1.5f, -3.9f, 0.3f), W);
                var c = V(W.X + sx * 0.95f * hs, W.Y, W.Z - 0.13f);
                s.Props.AddRange(Kit.Dagger(c, V(sx * u.F(0.05f, 0.25f), 1, 0.18f), u.F(1.15f, 1.4f)));
                Belt(sx);
                break;
            }
            case Gesture.Bowl:
            {
                float sc = u.F(0.95f, 1.15f);
                var c = V(u.F(-0.1f, 0.1f), u.F(-2.85f, -2.6f), 1.15f);
                s.Props.Add(Kit.Bowl(c, sc));
                foreach (int sx in new[] { -1, 1 })
                {
                    var W = V(c.X + sx * 0.56f, c.Y - 0.31f * sc - 0.28f, c.Z - 0.28f);
                    AddHand(W, V(-sx * 0.45f, 0.05f, 0.9f), V(0, -1, 0), sx, "cup");
                    Arm(sx, V(sx * 1.6f, -3.95f, 0.1f), W);
                }
                break;
            }
            case Gesture.Purse:
            {
                int sx = u.P(0.5) ? 1 : -1;
                var W = V(-sx * (0.3f + 0.95f * hs * 0.5f), -2.35f, 1.1f) + J();
                AddHand(W, V(sx, 0, 0.08f), V(0, 0, 1), -sx, "grip");
                Arm(-sx, V(-sx * 1.5f, -3.9f, 0.35f), W);
                s.Props.AddRange(Kit.Purse(V(W.X + sx * 0.95f * hs, W.Y - 0.12f, W.Z - 0.05f), u.F(1.15f, 1.4f)));
                Belt(sx);
                break;
            }
            case Gesture.Hammer:
            {
                int sx = u.P(0.5) ? 1 : -1;
                var W = V(-sx * (0.5f + 0.95f * hs * 0.5f), -3.0f, 1.05f) + J();
                AddHand(W, V(sx, 0, 0.08f), V(0, 0, 1), -sx, "grip");
                Arm(-sx, V(-sx * 1.55f, -3.95f, 0.3f), W);
                s.Props.AddRange(Kit.Hammer(V(W.X + sx * 0.95f * hs, W.Y, W.Z - 0.13f), u.F(1.35f, 1.6f), -sx * u.F(0.3f, 0.5f)));
                Belt(sx);
                break;
            }
            case Gesture.Oath:
            {
                var W = V(-1.35f, -2.65f, 0.85f) + J();
                AddHand(W, V(0.05f, 1, 0.08f), V(0.1f, 0, -1), -1, "flat");
                Arm(-1, V(-1.85f, -3.85f, 0.3f), W);
                var W2 = V(0.15f, -3.3f, 0.62f) + J();
                AddHand(W2, V(-0.68f, 0.72f, 0), V(0, 0.1f, 1), 1, "relaxed");
                Arm(1, V(1.4f, -3.95f, 0.35f), W2);
                break;
            }
            case Gesture.Cheek:
            {
                int sx = u.P(0.5) ? 1 : -1;
                s.Finish();
                var cheek = s.ToBody(s.FromHead(V(sx * 0.42f, -0.85f, 0.32f)));
                var Y = Nrm(V(-sx * 0.15f, 1, 0.12f));
                var W = cheek - Y * 0.95f * hs + V(sx * 0.06f, 0, 0.1f);
                AddHand(W, Y, V(sx * 0.7f, 0, 0.7f), sx, "relaxed");
                Arm(sx, V(sx * 0.75f, -3.85f, 0.95f), W);
                // the other forearm across, holding the elbow
                var W2 = V(sx * 0.55f, -3.75f, 1.05f);
                AddHand(W2, V(sx, 0.05f, 0.05f), V(0, 0.2f, 1), -sx, "relaxed");
                Arm(-sx, V(-sx * 1.3f, -4.0f, 0.5f), W2);
                break;
            }
            case Gesture.Sleeves:
            {
                // the hands hidden in the sleeves, the sleeves meeting
                Arm(-1, V(-1.4f, -3.9f, 0.3f), V(0.2f, -3.2f, 0.95f) + J());
                Arm(1, V(1.4f, -3.95f, 0.25f), V(-0.2f, -3.27f, 0.9f) + J());
                break;
            }
            case Gesture.Scroll:
            {
                var c = V(u.F(-0.1f, 0.1f), u.F(-2.6f, -2.35f), 1.0f);
                float half = u.F(0.8f, 0.98f);
                s.Props.Add(Kit.Scroll(c, half));
                foreach (int sx in new[] { -1, 1 })
                {
                    var W = V(c.X + sx * (half - 0.05f), c.Y - 1.2f * hs, c.Z + 0.13f);
                    AddHand(W, V(sx * 0.12f, 1, 0.05f), V(0, 0, 1), sx, "grip");
                    Arm(sx, V(sx * 1.5f, -3.95f, 0.3f), W);
                }
                break;
            }
            case Gesture.Crossed:
            {
                foreach (var (sx, zz, yy) in new[] { (-1, 0.7f, -3.02f), (1, 0.6f, -3.12f) })
                {
                    var W = V(-sx * 0.28f, yy, zz) + J();
                    AddHand(W, V(-sx * 0.55f, 0.83f, -0.12f), V(-sx * 0.3f, 0.2f, 1), sx, "relaxed");
                    Arm(sx, V(sx * 1.45f, -3.95f, sx < 0 ? 0.35f : 0.25f), W);
                }
                break;
            }
        }
    }
}
