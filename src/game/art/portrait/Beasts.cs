#nullable disable
using System.Numerics;
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.PortraitArt;

/// <summary>The species a party member can be besides a person: the tameable beasts and reptiles.</summary>
public enum Kind
{
    Wolf, Fox, Cat, Dog, Bear, Boar, Lion, Tiger, Jaguar, Puma, SnowLeopard, Hyena, Warthog,
    Crocodile, GiantMonitor, HornedLizard, CaveLizard, Carnotaurus, Stegosaurus, Triceratops, Ankylosaurus,
}

public enum Pelt { Fur, Bristle, Hide, Scale }
public enum Pat { None, Stripes, Rosettes, Spots, Tabby, Patches, Saddle, Speckle, Bands, Brindle, Mask }
public enum PupilK { Round, Slit, Pin }
public enum EarK { None, Round, Point, Tall, Flop, Small }
public enum NoseK { Pad, Dog, Disc, Nostrils, Beak }

/// <summary>A coat: the ground, the pale of the underside, the ink of the pattern (and a second patch colour).</summary>
public readonly record struct Coat(string Name, float L, float Y, float P, float BL, float BY, float BP, float KL, float KY, float KP, Pat Pat,
    float L2 = -1, float Y2 = 0, float P2 = 0);

public readonly record struct Iris(string Name, float L, float Y, float P);

/// <summary>
/// One species' head, in the head's own frame: x to its left as seen, y down, z out along the muzzle.
/// The cranium is about a unit across; every other size is relative to it.
/// </summary>
public sealed class Sp
{
    public Vector3 Cran = new(1, 0.9f, 0.95f);
    public float MuzLen = 0.8f, MuzW = 0.42f, MuzH = 0.34f, MuzDrop = 0.32f, Taper = 0.75f, JawH = 0.18f;
    public float Cheek = 0.42f, CheekX = 0.55f;
    public NoseK Nose = NoseK.Dog; public float NoseW = 0.2f;
    public float EyeX = 0.4f, EyeY = -0.1f, EyeZ = 0.72f, EyeR = 0.14f, EyeFwd = 0.8f; public PupilK Pupil = PupilK.Round; public bool Turret;
    public EarK Ears = EarK.Point; public float EarS = 1, EarX = 0.62f, EarY = -0.62f;
    public Pelt Pelt = Pelt.Fur; public float FurLen = 3, Mane, Ruff; public bool Whiskers;
    public Coat[] Coats; public Iris[] Irises;
    public bool Tusks, BigTusks, Warts, TeethRow, Frill, NasalHorn, BrowHorns, StubHorns, Crown, CornerHorns, Plates, Osteo, Scutes, Tongue, Eyeless, Veins, Pant;
    public bool Reptile;
    public float NeckLen = 1, NeckW = 0.75f, Chest = 1;
    public float Front = 0.3f, Three = 0.45f; // the odds of a frontal and a three-quarter view; the rest in profile
    public float ScaleF = 9;
    public Sp Clone() => (Sp)MemberwiseClone();
}

/// <summary>
/// Beast and reptile portraits: the same sculpt as a person's — ellipsoids melted together, lit, then
/// handed to the area pictures' converter — built on a muzzle instead of a face. A species is a preset of
/// proportions and parts; the seed jitters them and draws the coat, the eye, the pose, the mood, the
/// marks of a life (a scar, a clouded eye, a grizzled muzzle), the light and the ground.
/// </summary>
public static class Beasts
{
    const byte CoatP = 1, JawP = 2, EarP = 3, NoseP = 4, Ball = 5, BodyP = 6, ManeP = 7, HornP = 8, ToothP = 9, MawP = 10,
        TongueP = 11, FrillP = 12, PlateP = 13, BeakP = 14;

    static readonly string[] Block = { " ", "░", "░", "▒", "▒", "▓", "▓", "▓", "█", "█" };

    public static Art Draw(Kind kind, uint seed, int W, int H, out string notes)
    {
        var c = new Canvas(W, H, seed * 0x9E3779B1u ^ ((uint)kind + 1) * 0x85EBCA6Bu);
        var nz = c.N;
        var id = c.Sub("identity");
        var pose = c.Sub("pose");
        var show = c.Sub("show");
        float k = W / 80f;
        var info = new List<string>();

        // ── Who: the species, jittered, and this one's coat, eye and marks ──
        var sp = Of(kind).Clone();
        Jitter(sp, id, kind);
        var coat = sp.Coats[id.I(0, sp.Coats.Length)];
        var iris = sp.Irises[id.I(0, sp.Irises.Length)];
        info.Add(coat.Name);
        float mane = sp.Mane;
        (float L, float Y, float P) maneCol = (coat.L * 0.8f, coat.Y, coat.P);
        if (kind == Kind.Lion)
        {
            if (id.Chance(0.25f)) { mane = 0; info.Add("maneless"); }
            else
            {
                mane = id.R(0.8f, 1.25f);
                maneCol = id.Pick((0.72f, 0.55f, 0f), (0.48f, 0.8f, 0f), (0.16f, 0f, 0.16f), (0.6f, 0.3f, 0.02f));
                info.Add(maneCol.L < 0.3f ? "black mane" : "mane");
            }
        }
        bool grizzled = !sp.Reptile && id.Chance(0.22f);
        bool scar = id.Chance(0.25f);
        int milky = !sp.Eyeless && id.Chance(0.12f) ? (id.Chance(0.5f) ? -1 : 1) : 0;
        bool eyeless = sp.Eyeless && id.Chance(0.5f);
        if (kind == Kind.CaveLizard) milky = 2; // both: a cave's eyes are clouded
        if (grizzled) info.Add("grizzled");
        if (scar) info.Add("scarred");
        if (milky is -1 or 1) info.Add("clouded eye");
        if (eyeless) info.Add("sealed eyes");
        if (kind == Kind.Dog) info.Add(sp.Ears.ToString().ToLower() + " ears");

        // ── The mood ──
        float open = 0; bool bared = false, tongue = false;
        int e = show.I(0, 100);
        if (!sp.Reptile)
        {
            if (e < 22) { open = id.R(0.05f, 0.12f); bared = true; info.Add("snarling"); }
            else if (sp.Pant && e < 40) { open = 0.1f; tongue = true; info.Add("panting"); }
        }
        else
        {
            if (e < 25 && (sp.TeethRow || kind is Kind.GiantMonitor or Kind.CaveLizard)) { open = id.R(0.1f, 0.2f); info.Add("gaping"); }
            else if (sp.Tongue && e < 50) { tongue = true; info.Add("tasting the air"); }
        }

        // ── The pose ──
        float u = pose.F();
        float yawM = u < sp.Front ? pose.R(0, 0.16f) : u < sp.Front + sp.Three ? pose.R(0.42f, 0.85f) : pose.R(1.1f, 1.4f);
        float yaw = yawM * (pose.Chance(0.5f) ? 1 : -1);
        float pitch = pose.R(-0.3f, 0.2f), roll = pose.R(-0.1f, 0.1f);
        info.Add(yawM < 0.25f ? "facing" : yawM < 1 ? "three-quarter" : "profile");
        var headRot = M3.RotY(yaw) * M3.RotX(pitch);
        var bodyRot = M3.RotY(yaw * 0.7f) * M3.RotX(pitch * 0.25f);

        // ── The light and the ground ──
        var lightR = c.Sub("light");
        var rig = Look.Rig.Pick(lightR, out string rigName);
        while (rigName == "under" && lightR.Chance(0.7f)) rig = Look.Rig.Pick(lightR, out rigName);
        rig.Amb += 0.06f;
        Hue accent = show.Chance(0.55f) ? Hue.Purple : show.Chance(0.6f) ? Hue.Gold : Hue.Grey;
        var back = Backdrop.Pick(show);
        bool castShadow = show.Chance(0.3f);
        var uncanny = new List<string>();
        if (show.Chance(0.45f))
            uncanny.Add(show.Pick("glowing eyes", "echo", "dissolving", "weeping glitch", "stillness", "staring"));

        // ── The sculpt, built before it is placed, so the frame can be fitted round it ──
        var head = new Group { Rot = headRot, K = 0.07f };
        BuildHead(head, sp, open, bared, tongue, eyeless, id);
        Group maneG = null;
        if (mane > 0 || sp.Ruff > 0)
        {
            maneG = new Group { Rot = headRot, K = 0.16f };
            BuildMane(maneG, sp, mane, sp.Ruff);
        }
        var (x0, x1, y0, y1) = Extent(head, maneG);
        float bw = x1 - x0, bh = y1 - y0;
        float scale = MathF.Min(W * 0.8f / bw, H * 0.62f / bh) * pose.R(0.9f, 1.02f);
        scale = Math.Clamp(scale, W * 0.12f, W * 0.34f);
        float ox = W / 2f - (x0 + x1) / 2 * scale + pose.R(-1.5f, 1.5f) * k;
        float oy = H * 0.42f - (y0 + y1) / 2 * scale;
        var sc = new Sculpt(c, ox, oy, scale, roll);
        var body = sc.NewGroup(bodyRot, Vector3.Zero, 0.14f);
        BuildBody(body, sp);
        if (maneG != null) { var mg = sc.NewGroup(headRot, Vector3.Zero, maneG.K); mg.Blobs.AddRange(maneG.Blobs); maneG = mg; }
        var h = sc.NewGroup(headRot, Vector3.Zero, head.K); h.Blobs.AddRange(head.Blobs); head = h;

        Backdrop.Paint(c, back, c.Sub("backdrop"), W / 2f, oy, bw * scale * 0.55f, accent);
        info.Add(back.ToString().ToLower());
        info.Add(rigName);

        sc.Render(body, disp: p => BodyDisp(p, sp, nz));
        if (maneG != null) sc.Render(maneG, disp: p => 0.1f * (nz.Fbm(p.X * 3 + 9, p.Y * 3, 3) - 0.5f));
        sc.Render(head, disp: p => HeadDisp(p, sp, nz));
        sc.Normals();
        var cav = sc.Cavity(10, 0.4f, maneG?.Id ?? 0);
        if (castShadow)
        {
            float dx = -rig.Key.X * 9 * k, dy = MathF.Max(-rig.Key.Y, 0.1f) * 5 * k + 2 * k;
            Backdrop.Shadow(c, sc, dx, dy, 0.35f);
            info.Add("cast shadow");
        }

        // ── Materials: all in ramps of shade, no drawn outline, so the form is light alone ──
        byte mCoat = c.Mat("coat", Block, Edge.None, 3, bg: 0.85f);
        byte mBody = c.Mat("body", Block, Edge.None, 2, bg: 0.85f);
        byte mFur = c.Mat("fur", Look.Shade, Edge.None, 1, bg: 0.6f);
        byte mMane = c.Mat("mane", Block, Edge.None, 4, bg: 0.8f);
        byte mHorn = c.Mat("horn", Block, Edge.None, 7, bg: 0.85f);
        byte mDark = c.Mat("dark", Block, Edge.None, 6, bg: 0.5f);
        byte mEye = c.Mat("eye", Block, Edge.None, 9, bg: 0.8f);
        var stamps = new HairStamps(c);
        var (keyY, keyP) = Look.T(rig.KeyHue, rig.KeyTint);
        var (rimY, rimP) = Look.T(rig.RimHue, rig.RimTint);
        int PW = c.PW, PH = c.PH;
        var furLen = new float[PW * PH];
        var viewer = headRot.T * new Vector3(0, 0, 1);
        float z0 = sp.Cran.Z * 0.45f, zt = z0 + sp.MuzLen;
        var headC = head.ToView(Vector3.Zero);
        var scarSeg = scar ? ScarPath(id, sp) : null;
        bool flatLight = !Overrides.Sculpt;

        for (int i = 0; i < PW * PH; i++)
        {
            byte g = sc.Grp[i];
            if (g == 0) continue;
            var grp = g == head.Id ? head : g == body.Id ? body : maneG;
            var p = sc.Local(i);
            var n = sc.N[i];
            var nl = grp.Rot.T * n;
            byte part = sc.Part[i];
            if (g == body.Id) part = BodyP;
            if (maneG != null && g == maneG.Id) part = ManeP;
            var (diff, spec, rim) = rig.At(n, 14);
            float ao = 1 - 0.85f * cav[i];
            float shine = 0.25f;
            byte mat = g == body.Id ? mBody : mCoat;
            float L, Y, P;
            ref Px px = ref c.Px[i];

            switch (part)
            {
                case Ball:
                {
                    int sd = p.X >= 0 ? 1 : -1;
                    EyePx(ref px, p, sd, sp, iris, viewer, diff, milky == 2 || milky == sd, uncanny.Contains("staring"), uncanny.Contains("glowing eyes"), nz, mEye, mDark);
                    continue;
                }
                case NoseP:
                {
                    (L, Y, P) = NoseColour(sp, coat);
                    shine = 1.1f; mat = mDark;
                    if (sp.Nose is NoseK.Dog or NoseK.Disc)
                        for (int sd = -1; sd <= 1; sd += 2)
                        {
                            float nx = (p.X - sd * sp.NoseW * 0.42f) / (sp.NoseW * 0.22f), ny = (p.Y - (sp.MuzDrop - sp.MuzH * (sp.Nose == NoseK.Disc ? 0 : 0.3f))) / (sp.NoseW * 0.18f);
                            if (nx * nx + ny * ny < 1) L *= 0.2f;
                        }
                    break;
                }
                case HornP: case ToothP: case BeakP:
                {
                    float bone = part == BeakP ? 0.32f : part == ToothP ? 0.86f : 0.72f;
                    L = bone * (0.85f + 0.3f * (nz.Fbm(p.X * 9, p.Y * 9 + p.Z * 5, 2) - 0.5f)); Y = part == BeakP ? 0.1f : 0.3f; P = 0.03f;
                    shine = 0.8f; mat = mHorn;
                    break;
                }
                case MawP: L = 0.07f; Y = 0; P = 0.55f; mat = mDark; break;
                case TongueP: L = 0.5f; Y = 0; P = 0.6f; shine = 1.2f; mat = mDark; break;
                case PlateP:
                {
                    float edge = Look.Smooth(0.15f, 0.6f, MathF.Abs(nl.X));
                    L = 0.5f + 0.25f * edge; Y = coat.KY > coat.KP ? 0.6f : 0.05f; P = coat.KY > coat.KP ? 0.05f : 0.55f;
                    mat = mHorn; break;
                }
                case ManeP:
                {
                    // Long hair streaming away from the face: streaks along the radius, locks across it.
                    float ang = MathF.Atan2(p.Y - 0.2f, p.X), rad = MathF.Sqrt(p.X * p.X + (p.Y - 0.2f) * (p.Y - 0.2f));
                    float streak = nz.Fbm(ang * 9 + 3, rad * 1.5f, 3), lock_ = nz.Fbm(ang * 3, rad * 3 + 5, 2);
                    L = maneCol.L * (0.55f + 0.7f * streak) * (0.8f + 0.4f * lock_); Y = maneCol.Y; P = maneCol.P;
                    mat = mMane;
                    break;
                }
                default:
                    (L, Y, P) = CoatAt(p, nl, part, g == body.Id, sp, coat, nz, z0, zt, grizzled);
                    break;
            }

            // Texture of the pelt.
            if (part is CoatP or JawP or EarP or BodyP or FrillP)
            {
                if (sp.Pelt == Pelt.Scale)
                {
                    float f = sp.ScaleF * (part == BodyP ? 0.8f : 1) * (nl.Y < -0.45f ? 0.6f : 1);
                    float edge = Tri(p, nl, (a, b) => { var (d1, d2, _) = nz.Voronoi(a * f + 31, b * f - 7); return Look.Smooth(0, 0.16f, d2 - d1); });
                    L *= 0.55f + 0.45f * edge;
                    shine = 0.55f;
                }
                else if (sp.Pelt == Pelt.Hide)
                    L *= 0.82f + 0.2f * nz.Ridged(p.X * 6 + p.Z * 3, p.Y * 6, 3);
                else
                {
                    // Fur: fine streaks along the lie of the hair.
                    float streak = nz.Fbm((p.X + p.Z) * 22, p.Y * 4, 2);
                    L *= (sp.Pelt == Pelt.Bristle ? 0.7f : 0.82f) + (sp.Pelt == Pelt.Bristle ? 0.55f : 0.34f) * streak;
                    furLen[i] = sp.FurLen;
                }
                if (sp.Veins)
                {
                    float v = nz.Ridged(p.X * 3 + p.Z * 2 + 5, p.Y * 3 - p.Z, 3);
                    if (v > 0.78f) { L *= 0.75f; P = MathF.Min(1, P + 0.5f); Y *= 0.3f; }
                }
            }
            if (part == ManeP) furLen[i] = sp.FurLen * 2.4f;

            float lit, outL, sh;
            if (flatLight)
            {
                // Light blocked in planes as a painter lays it: lit, half, shadow, the terminator wandering,
                // the deep folds dark, the shadow's far edge catching light thrown back. No gradient.
                float d = diff * (1 - 0.5f * cav[i]) + 0.16f * (nz.Fbm(p.X * 3 + 7, p.Y * 3 + p.Z * 2, 2) - 0.5f);
                float v = d > 0.5f ? 1f : d > 0.2f ? 0.7f : 0.36f;
                if (cav[i] > 0.5f) v = MathF.Min(v, 0.24f);
                if (v < 0.5f && rim > 0.25f) v = 0.46f;
                lit = v * (rig.KeyK * 0.85f + 0.15f) + rig.Amb * 0.3f;
                outL = L * lit + (spec > 0.55f ? shine * 0.3f * MathF.Max(0.3f, L) : 0);
                sh = Look.Smooth(0.7f, 0.36f, v);
                P = MathF.Min(1, P + 0.25f * sh * (1 - Y));
                Y *= 1 - 0.35f * sh;
                Y += (keyY - Y) * (1 - sh) * 0.35f; P += (keyP - P) * (1 - sh) * 0.35f;
                if (rim > 0.35f) { outL += 0.22f; Y += (rimY - Y) * 0.8f; P += (rimP - P) * 0.8f; }
            }
            else
            {
                // Light: soft, with a floor; the shadow's edge turns cold.
                lit = Humans.Tone((rig.Amb + diff) * ao);
                outL = L * lit + spec * shine * MathF.Max(0.3f, L);
                sh = Look.Smooth(0.45f, 0.05f, diff * ao);
                P = MathF.Min(1, P + 0.25f * sh * (1 - Y));
                Y *= 1 - 0.35f * sh;
                Y += (keyY - Y) * diff * 0.35f; P += (keyP - P) * diff * 0.35f;
                if (rim > 0.05f) { outL += rim * 0.5f; Y += (rimY - Y) * MathF.Min(1, rim); P += (rimP - P) * MathF.Min(1, rim); }
            }
            px.M = mat; px.L = outL; px.Y = Y; px.P = P;

            if (g != head.Id) continue;

            // The mouth: where the jaw meets the muzzle above it.
            if (open == 0 && part is CoatP or JawP)
            {
                // The line of the mouth, from under the nose back to its corner, which turns up in a reptile.
                float zc = z0 + sp.MuzLen * (sp.Reptile ? -0.12f : 0.12f);
                if (p.Z > zc && p.Z < zt + 0.15f)
                {
                    float t = (p.Z - zc) / (zt - zc);
                    float my = sp.MuzDrop + sp.MuzH * 0.76f + (sp.Reptile ? -0.12f * (1 - t) * (1 - t) : 0.04f * (1 - t));
                    float w = (sp.Reptile ? 0.03f : 0.02f) * (0.6f + 0.4f * t);
                    if (MathF.Abs(p.Y - my) < w && MathF.Abs(nl.Y) < 0.8f) { px.M = mDark; px.L *= 0.22f; }
                }
            }
            // The dark rim round each eye, and the socket's shade.
            if (!eyeless && part is CoatP)
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    var q = p - new Vector3(sd * sp.EyeX, sp.EyeY, sp.EyeZ);
                    float d = q.Length() / sp.EyeR;
                    if (d < 1.28f) { px.M = mDark; px.L *= 0.3f; }
                    else if (d < 2.1f) px.L *= 0.7f + 0.3f * (d - 1.28f) / 0.82f;
                }
            // The line from the nose down to the mouth.
            if (!sp.Reptile && part == CoatP && MathF.Abs(p.X) < 0.018f && p.Z > zt - 0.3f && p.Y > sp.MuzDrop - sp.MuzH * 0.1f && p.Y < sp.MuzDrop + sp.MuzH * 0.85f)
            { px.M = mDark; px.L *= 0.35f; }
            // Nostrils on a reptile's snout.
            if (sp.Nose is NoseK.Nostrils or NoseK.Beak)
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    float nx = (p.X - sd * 0.09f) / 0.045f, nzv = (p.Z - (zt - 0.06f)) / 0.05f;
                    if (nx * nx + nzv * nzv < 1 && p.Y < sp.MuzDrop) { px.M = mDark; px.L *= 0.2f; }
                }
            // A snarl wrinkles the top of the muzzle.
            if (bared && part == CoatP && p.Y < sp.MuzDrop - sp.MuzH * 0.6f && p.Z > z0 + 0.1f && p.Z < zt - 0.15f)
            {
                float w = MathF.Abs(MathF.Sin((p.Z - z0) * 26 + 3 * nz.Fbm(p.X * 4, p.Z * 4, 2)));
                if (w > 0.85f) px.L *= 0.55f;
            }
            // An old wound across the face.
            if (scarSeg != null && part == CoatP && nl.Z > 0.1f)
            {
                float d = Look.DistPoly(p.X, p.Y, scarSeg);
                if (d < 0.022f) { px.L *= 0.45f; px.P = MathF.Min(1, px.P + 0.3f); }
                else if (d < 0.045f) { px.L *= 1.25f; px.Y *= 0.5f; px.P = MathF.Min(1, px.P + 0.2f); furLen[i] = 0; }
            }
        }

        // ── Fur past the silhouette: the outline is hair, not a line ──
        Fringe.Grow(c, furLen, i => sc.Grp[i] == 0, stamps, mFur, k, nz, Strands.Straight, false);
        stamps.Apply(false);

        // ── Whiskers, glints, the strange ──
        if (sp.Whiskers) Whiskers(c, sc, head, sp, zt, show);
        if (!uncanny.Contains("stillness") && !eyeless) Glints(c, sc, head, sp, rig, milky);
        if (uncanny.Contains("glowing eyes") && !eyeless)
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var v = head.ToView(new Vector3(sd * sp.EyeX, sp.EyeY, sp.EyeZ));
                var (cx, cy) = sc.Cell(v);
                c.Glow(cx, cy, sp.EyeR * scale * 2.2f, 0.3f, iris.Y > iris.P ? 1 : 0, iris.P >= iris.Y ? 1 : 0);
            }
        if (uncanny.Contains("weeping glitch") && !eyeless)
        {
            int sd = show.Chance(0.5f) ? 1 : -1;
            var v = head.ToView(new Vector3(sd * sp.EyeX, sp.EyeY + sp.EyeR, sp.EyeZ));
            var (cx, cy) = sc.Cell(v);
            for (int y = (int)cy + 1; y < Math.Min(H, cy + H * 0.35f); y++)
                if (show.Chance(0.8f)) c.Stamp((int)cx + (show.Chance(0.15f) ? show.I(-1, 2) : 0), y, show.Pick('¦', '|', '│', ':', '╎'), 0.75f - 0.4f * (y - cy) / H, 0, 0.9f);
        }
        if (uncanny.Contains("echo"))
            Humans.Echo(c, sc, head.Id, (yaw > 0 ? -1 : 1) * 2.5f * k, -0.8f * k, accent);

        // The ground sinks behind the beast, as behind a sitter; then the beast is cut in characters, as a sitter is.
        Sitters.Recede(c, i => c.Px[i].M >= mCoat && c.Px[i].M <= mEye, null);
        Backdrop.Patina(c, c.Sub("patina"));
        var grit = Look.Grit(c.Sub("grit"));
        if (uncanny.Contains("dissolving")) { grit.Dropout = 0.06f; grit.GlitchBands = 4; }
        if (!Overrides.Off.HasFlag(Layer.Letters))
            c.Letter = Letters.For(c, i =>
            {
                byte m = c.Px[i].M;
                return m < mCoat || m > mEye ? Part.Ground : m == mEye ? Part.Eye : m == mFur || m == mMane ? Part.Hair : Part.Skin;
            });
        var art = Converter.Convert(c, grit, "");
        if (uncanny.Contains("dissolving")) Humans.Dissolve(art, c.Sub("dissolve"));
        if (uncanny.Count > 0) info.Add(string.Join("+", uncanny));
        notes = string.Join(" · ", info);
        art.Caption = notes;
        return art;
    }

    // ───────────────────────────── the species ─────────────────────────────

    static Coat C(string n, float l, float y, float p, float bl, float by, float bp, float kl, float ky, float kp, Pat pat, float l2 = -1, float y2 = 0, float p2 = 0)
        => new(n, l, y, p, bl, by, bp, kl, ky, kp, pat, l2, y2, p2);

    static readonly Iris Gold = new("gold", 0.72f, 0.9f, 0), Amber = new("amber", 0.5f, 1, 0), Yellow = new("yellow", 0.9f, 0.7f, 0),
        Pale = new("pale", 0.85f, 0, 0.08f), Lilac = new("lilac", 0.72f, 0, 0.6f), Brown = new("brown", 0.26f, 0.6f, 0),
        Dark = new("dark", 0.16f, 0.35f, 0), Milk = new("milk", 0.85f, 0, 0.12f), Violet = new("violet", 0.5f, 0, 1);

    public static Sp Of(Kind k) => k switch
    {
        Kind.Wolf => new Sp
        {
            Cran = new(0.95f, 0.85f, 1f), MuzLen = 1.05f, MuzW = 0.36f, MuzH = 0.3f, MuzDrop = 0.32f, Taper = 0.7f, Cheek = 0.4f, CheekX = 0.55f,
            Nose = NoseK.Dog, NoseW = 0.17f, EyeX = 0.4f, EyeY = -0.12f, EyeZ = 0.68f, EyeR = 0.12f, EyeFwd = 0.7f,
            Ears = EarK.Tall, EarS = 0.95f, Ruff = 0.9f, FurLen = 4, Pant = true,
            Coats = new[] { C("grey", .55f, 0, 0, .88f, 0, 0, .2f, 0, .05f, Pat.Saddle), C("black", .2f, 0, .12f, .42f, 0, .06f, .07f, 0, .15f, Pat.Saddle),
                C("arctic", .86f, 0, .04f, .95f, 0, 0, .62f, 0, .08f, Pat.Saddle), C("tawny", .5f, .45f, 0, .82f, .18f, 0, .2f, .2f, 0, Pat.Saddle) },
            Irises = new[] { Gold, Amber, Pale },
        },
        Kind.Fox => new Sp
        {
            Cran = new(0.85f, 0.75f, 0.9f), MuzLen = 1.0f, MuzW = 0.27f, MuzH = 0.24f, MuzDrop = 0.3f, Taper = 0.55f, Cheek = 0.38f, CheekX = 0.5f,
            Nose = NoseK.Dog, NoseW = 0.12f, EyeX = 0.36f, EyeY = -0.12f, EyeZ = 0.62f, EyeR = 0.12f, EyeFwd = 0.65f, Pupil = PupilK.Slit,
            Ears = EarK.Tall, EarS = 1.25f, EarX = 0.52f, Ruff = 0.6f, FurLen = 4, Whiskers = true,
            Coats = new[] { C("red", .55f, .95f, 0, .92f, .05f, 0, .12f, 0, .12f, Pat.Mask), C("silver", .25f, 0, .15f, .75f, 0, 0, .08f, 0, .15f, Pat.Mask),
                C("pale", .88f, .1f, .03f, .95f, 0, 0, .5f, .1f, .1f, Pat.Mask) },
            Irises = new[] { Gold, Amber },
        },
        Kind.Cat => new Sp
        {
            Cran = new(0.95f, 0.85f, 0.9f), MuzLen = 0.42f, MuzW = 0.42f, MuzH = 0.25f, MuzDrop = 0.32f, Taper = 0.85f, Cheek = 0.4f, CheekX = 0.5f,
            Nose = NoseK.Pad, NoseW = 0.11f, EyeX = 0.38f, EyeY = -0.05f, EyeZ = 0.72f, EyeR = 0.19f, EyeFwd = 0.85f, Pupil = PupilK.Slit,
            Ears = EarK.Point, EarS = 1.15f, EarX = 0.55f, EarY = -0.6f, Whiskers = true, FurLen = 3,
            Coats = new[] { C("ginger tabby", .62f, .85f, 0, .92f, .2f, 0, .32f, .75f, 0, Pat.Tabby), C("grey tabby", .52f, 0, .03f, .85f, 0, 0, .16f, 0, .08f, Pat.Tabby),
                C("black", .1f, 0, .22f, .12f, 0, .2f, .04f, 0, .2f, Pat.None), C("white", .92f, 0, .05f, .95f, 0, 0, .8f, 0, .1f, Pat.None),
                C("tuxedo", .1f, 0, .2f, .92f, 0, 0, .1f, 0, .2f, Pat.Mask), C("calico", .9f, .05f, 0, .93f, 0, 0, .1f, 0, .15f, Pat.Patches, .6f, .85f, 0) },
            Irises = new[] { Gold, Yellow, Lilac, Amber },
        },
        Kind.Dog => new Sp
        {
            Cran = new(0.92f, 0.85f, 0.95f), MuzLen = 0.8f, MuzW = 0.4f, MuzH = 0.33f, MuzDrop = 0.34f, Taper = 0.8f, Cheek = 0.42f,
            Nose = NoseK.Dog, NoseW = 0.2f, EyeX = 0.38f, EyeY = -0.1f, EyeZ = 0.7f, EyeR = 0.13f, EyeFwd = 0.8f, FurLen = 3, Pant = true,
            Coats = new[] { C("tan", .6f, .6f, 0, .86f, .25f, 0, .3f, .4f, 0, Pat.None), C("black and tan", .12f, 0, .15f, .55f, .75f, 0, .1f, 0, .15f, Pat.Mask),
                C("brindle", .42f, .55f, 0, .7f, .3f, 0, .15f, .1f, .05f, Pat.Brindle), C("piebald", .9f, 0, 0, .92f, 0, 0, .12f, 0, .15f, Pat.Patches),
                C("grey", .5f, 0, .04f, .75f, 0, 0, .25f, 0, .05f, Pat.Saddle), C("liver", .3f, .55f, .1f, .5f, .45f, .05f, .2f, .5f, .05f, Pat.None) },
            Irises = new[] { Brown, Amber, Lilac },
        },
        Kind.Bear => new Sp
        {
            Cran = new(1.05f, 0.95f, 1f), MuzLen = 0.85f, MuzW = 0.4f, MuzH = 0.36f, MuzDrop = 0.28f, Taper = 0.8f, Cheek = 0.5f, CheekX = 0.6f,
            Nose = NoseK.Dog, NoseW = 0.2f, EyeX = 0.36f, EyeY = -0.12f, EyeZ = 0.72f, EyeR = 0.08f, EyeFwd = 0.75f,
            Ears = EarK.Round, EarS = 0.8f, EarX = 0.72f, EarY = -0.65f, FurLen = 5, Ruff = 0.5f,
            Coats = new[] { C("brown", .32f, .6f, 0, .45f, .55f, 0, .2f, .5f, 0, Pat.None), C("black", .1f, 0, .18f, .45f, .45f, 0, .05f, 0, .2f, Pat.Mask),
                C("grizzled", .55f, .45f, 0, .62f, .4f, 0, .3f, .4f, 0, Pat.Speckle), C("white", .9f, .08f, 0, .92f, .05f, 0, .7f, .1f, 0, Pat.None) },
            Irises = new[] { Dark, Brown },
        },
        Kind.Boar => new Sp
        {
            Cran = new(0.85f, 0.95f, 1f), MuzLen = 1.35f, MuzW = 0.36f, MuzH = 0.4f, MuzDrop = 0.25f, Taper = 0.7f, Cheek = 0.45f, CheekX = 0.5f,
            Nose = NoseK.Disc, NoseW = 0.24f, EyeX = 0.5f, EyeY = -0.25f, EyeZ = 0.45f, EyeR = 0.08f, EyeFwd = 0.45f,
            Ears = EarK.Point, EarS = 0.75f, EarX = 0.55f, EarY = -0.75f, Pelt = Pelt.Bristle, FurLen = 4, Tusks = true, Ruff = 0.5f, Front = 0.2f, Three = 0.5f,
            Coats = new[] { C("dark", .22f, .2f, .05f, .3f, .2f, 0, .12f, 0, .1f, Pat.None), C("grizzled", .4f, .25f, 0, .45f, .2f, 0, .62f, .1f, 0, Pat.Speckle),
                C("ginger", .45f, .7f, 0, .55f, .5f, 0, .25f, .5f, 0, Pat.None) },
            Irises = new[] { Dark, Amber },
        },
        Kind.Warthog => new Sp
        {
            Cran = new(0.95f, 0.85f, 1f), MuzLen = 1.2f, MuzW = 0.45f, MuzH = 0.32f, MuzDrop = 0.3f, Taper = 0.8f, Cheek = 0.5f, CheekX = 0.6f,
            Nose = NoseK.Disc, NoseW = 0.26f, EyeX = 0.55f, EyeY = -0.35f, EyeZ = 0.45f, EyeR = 0.08f, EyeFwd = 0.4f,
            Ears = EarK.Point, EarS = 0.7f, EarX = 0.7f, EarY = -0.5f, Pelt = Pelt.Hide, FurLen = 2, BigTusks = true, Warts = true, Mane = 0, Ruff = 0.35f, Front = 0.25f,
            Coats = new[] { C("grey", .45f, 0, .06f, .5f, 0, .05f, .3f, 0, .08f, Pat.None), C("dusky", .32f, .15f, .05f, .4f, .1f, .05f, .2f, 0, .1f, Pat.None),
                C("mud", .38f, .45f, 0, .45f, .35f, 0, .25f, .3f, 0, Pat.None) },
            Irises = new[] { Dark },
        },
        Kind.Lion => new Sp
        {
            Cran = new(1.05f, 0.95f, 1f), MuzLen = 0.75f, MuzW = 0.5f, MuzH = 0.36f, MuzDrop = 0.3f, Taper = 0.85f, Cheek = 0.48f, CheekX = 0.55f,
            Nose = NoseK.Pad, NoseW = 0.17f, EyeX = 0.38f, EyeY = -0.1f, EyeZ = 0.74f, EyeR = 0.12f, EyeFwd = 0.85f,
            Ears = EarK.Round, EarS = 0.7f, EarX = 0.7f, EarY = -0.7f, Whiskers = true, Mane = 1, FurLen = 3,
            Coats = new[] { C("tawny", .65f, .7f, 0, .9f, .25f, 0, .3f, .5f, 0, Pat.None), C("pale", .8f, .4f, 0, .92f, .15f, 0, .4f, .3f, 0, Pat.None),
                C("dark", .5f, .75f, 0, .85f, .3f, 0, .2f, .5f, 0, Pat.None) },
            Irises = new[] { Amber, Gold },
        },
        Kind.Tiger => new Sp
        {
            Cran = new(1.05f, 0.92f, 1f), MuzLen = 0.7f, MuzW = 0.5f, MuzH = 0.36f, MuzDrop = 0.3f, Taper = 0.85f, Cheek = 0.5f, CheekX = 0.58f,
            Nose = NoseK.Pad, NoseW = 0.16f, EyeX = 0.38f, EyeY = -0.1f, EyeZ = 0.74f, EyeR = 0.12f, EyeFwd = 0.85f,
            Ears = EarK.Round, EarS = 0.75f, EarX = 0.7f, EarY = -0.68f, Whiskers = true, Ruff = 0.85f, FurLen = 3,
            Coats = new[] { C("orange", .62f, 1, 0, .95f, 0, 0, .07f, 0, .12f, Pat.Stripes), C("white", .93f, 0, .05f, .96f, 0, 0, .12f, 0, .25f, Pat.Stripes),
                C("golden", .8f, .7f, 0, .95f, .1f, 0, .45f, .75f, 0, Pat.Stripes) },
            Irises = new[] { Gold, Amber, Lilac },
        },
        Kind.Jaguar => new Sp
        {
            Cran = new(1.1f, 0.95f, 1f), MuzLen = 0.62f, MuzW = 0.5f, MuzH = 0.36f, MuzDrop = 0.3f, Taper = 0.88f, Cheek = 0.5f, CheekX = 0.58f,
            Nose = NoseK.Pad, NoseW = 0.16f, EyeX = 0.38f, EyeY = -0.08f, EyeZ = 0.74f, EyeR = 0.12f, EyeFwd = 0.85f,
            Ears = EarK.Round, EarS = 0.7f, EarX = 0.7f, EarY = -0.68f, Whiskers = true, FurLen = 2.5f,
            Coats = new[] { C("gold", .62f, .95f, 0, .9f, .15f, 0, .08f, 0, .1f, Pat.Rosettes), C("black", .1f, 0, .18f, .12f, 0, .18f, .03f, 0, .3f, Pat.Rosettes) },
            Irises = new[] { Gold, Amber },
        },
        Kind.Puma => new Sp
        {
            Cran = new(0.95f, 0.85f, 0.95f), MuzLen = 0.6f, MuzW = 0.42f, MuzH = 0.32f, MuzDrop = 0.3f, Taper = 0.85f, Cheek = 0.44f, CheekX = 0.52f,
            Nose = NoseK.Pad, NoseW = 0.15f, EyeX = 0.37f, EyeY = -0.08f, EyeZ = 0.72f, EyeR = 0.13f, EyeFwd = 0.85f,
            Ears = EarK.Round, EarS = 0.85f, EarX = 0.66f, EarY = -0.66f, Whiskers = true, FurLen = 2.5f,
            Coats = new[] { C("tawny", .6f, .55f, 0, .92f, 0, 0, .15f, .1f, .05f, Pat.Mask), C("grey", .55f, .12f, .04f, .9f, 0, 0, .15f, 0, .08f, Pat.Mask) },
            Irises = new[] { Gold, Pale },
        },
        Kind.SnowLeopard => new Sp
        {
            Cran = new(1f, 0.9f, 0.95f), MuzLen = 0.55f, MuzW = 0.45f, MuzH = 0.32f, MuzDrop = 0.3f, Taper = 0.88f, Cheek = 0.46f, CheekX = 0.55f,
            Nose = NoseK.Pad, NoseW = 0.15f, EyeX = 0.38f, EyeY = -0.08f, EyeZ = 0.72f, EyeR = 0.13f, EyeFwd = 0.85f,
            Ears = EarK.Small, EarS = 0.9f, EarX = 0.68f, EarY = -0.62f, Whiskers = true, FurLen = 5, Ruff = 0.5f,
            Coats = new[] { C("pale", .82f, 0, .05f, .95f, 0, 0, .2f, 0, .1f, Pat.Rosettes), C("smoky", .66f, .12f, .04f, .9f, 0, 0, .15f, 0, .1f, Pat.Rosettes) },
            Irises = new[] { Pale, Lilac },
        },
        Kind.Hyena => new Sp
        {
            Cran = new(1f, 0.9f, 1f), MuzLen = 0.85f, MuzW = 0.44f, MuzH = 0.36f, MuzDrop = 0.35f, Taper = 0.75f, Cheek = 0.5f, CheekX = 0.58f,
            Nose = NoseK.Dog, NoseW = 0.18f, EyeX = 0.38f, EyeY = -0.12f, EyeZ = 0.68f, EyeR = 0.11f, EyeFwd = 0.75f,
            Ears = EarK.Round, EarS = 1.05f, EarX = 0.62f, EarY = -0.65f, Ruff = 0.6f, FurLen = 3, Pant = true,
            Coats = new[] { C("spotted", .62f, .55f, 0, .7f, .4f, 0, .12f, 0, .12f, Pat.Spots), C("dun", .55f, .2f, .02f, .65f, .1f, 0, .15f, 0, .1f, Pat.Spots) },
            Irises = new[] { Brown, Amber },
        },
        Kind.Crocodile => new Sp
        {
            Reptile = true, Cran = new(0.75f, 0.45f, 0.75f), MuzLen = 2.4f, MuzW = 0.42f, MuzH = 0.22f, MuzDrop = 0.08f, Taper = 0.62f, JawH = 0.16f, Cheek = 0.45f, CheekX = 0.5f,
            Nose = NoseK.Nostrils, EyeX = 0.32f, EyeY = -0.42f, EyeZ = 0.2f, EyeR = 0.11f, EyeFwd = 0.25f, Pupil = PupilK.Pin, Turret = true,
            Ears = EarK.None, Pelt = Pelt.Scale, ScaleF = 7, TeethRow = true, Scutes = true, Front = 0.1f, Three = 0.45f, NeckW = 0.75f,
            Coats = new[] { C("olive", .32f, .45f, 0, .75f, .35f, 0, .14f, .2f, 0, Pat.Bands), C("slate", .4f, 0, .04f, .7f, 0, 0, .18f, 0, .05f, Pat.Bands),
                C("dark", .2f, .2f, .05f, .6f, .2f, 0, .08f, 0, .1f, Pat.Bands) },
            Irises = new[] { Gold, Yellow },
        },
        Kind.GiantMonitor => new Sp
        {
            Reptile = true, Cran = new(0.75f, 0.55f, 0.8f), MuzLen = 1.25f, MuzW = 0.34f, MuzH = 0.26f, MuzDrop = 0.15f, Taper = 0.7f, JawH = 0.16f, Cheek = 0.42f, CheekX = 0.48f,
            Nose = NoseK.Nostrils, EyeX = 0.42f, EyeY = -0.25f, EyeZ = 0.35f, EyeR = 0.09f, EyeFwd = 0.3f,
            Ears = EarK.None, Pelt = Pelt.Scale, ScaleF = 12, Tongue = true, NeckLen = 1.2f, NeckW = 0.7f, Front = 0.15f,
            Coats = new[] { C("speckled", .38f, .25f, 0, .55f, .2f, 0, .62f, .35f, 0, Pat.Speckle), C("dark", .2f, 0, .08f, .4f, 0, .05f, .55f, .3f, 0, Pat.Speckle),
                C("ochre", .45f, .45f, 0, .6f, .35f, 0, .22f, .2f, 0, Pat.Bands) },
            Irises = new[] { Brown, Amber },
        },
        Kind.HornedLizard => new Sp
        {
            Reptile = true, Cran = new(0.85f, 0.5f, 0.75f), MuzLen = 0.38f, MuzW = 0.5f, MuzH = 0.22f, MuzDrop = 0.12f, Taper = 0.8f, Cheek = 0.45f, CheekX = 0.6f,
            Nose = NoseK.Nostrils, EyeX = 0.45f, EyeY = -0.22f, EyeZ = 0.42f, EyeR = 0.1f, EyeFwd = 0.4f,
            Ears = EarK.None, Pelt = Pelt.Scale, ScaleF = 10, Crown = true, Osteo = true, Front = 0.35f,
            Coats = new[] { C("sand", .66f, .6f, 0, .85f, .3f, 0, .32f, .4f, 0, Pat.Spots), C("dusk", .55f, .3f, .25f, .75f, .15f, .1f, .25f, .1f, .3f, Pat.Spots),
                C("ash", .6f, .05f, .03f, .8f, 0, 0, .3f, 0, .05f, Pat.Spots) },
            Irises = new[] { Gold, Amber },
        },
        Kind.CaveLizard => new Sp
        {
            Reptile = true, Cran = new(0.75f, 0.5f, 0.8f), MuzLen = 0.95f, MuzW = 0.3f, MuzH = 0.22f, MuzDrop = 0.12f, Taper = 0.65f, Cheek = 0.38f, CheekX = 0.45f,
            Nose = NoseK.Nostrils, EyeX = 0.38f, EyeY = -0.22f, EyeZ = 0.45f, EyeR = 0.07f, EyeFwd = 0.3f,
            Ears = EarK.None, Pelt = Pelt.Scale, ScaleF = 14, Veins = true, Eyeless = true, Tongue = true, Front = 0.3f,
            Coats = new[] { C("lilac", .86f, 0, .25f, .92f, 0, .15f, .55f, 0, .8f, Pat.None), C("white", .92f, 0, .08f, .95f, 0, .05f, .6f, 0, .6f, Pat.None),
                C("ashen", .7f, .05f, .12f, .85f, 0, .08f, .5f, 0, .5f, Pat.None) },
            Irises = new[] { Milk },
        },
        Kind.Carnotaurus => new Sp
        {
            Reptile = true, Cran = new(0.85f, 1f, 1f), MuzLen = 1.05f, MuzW = 0.42f, MuzH = 0.55f, MuzDrop = 0.3f, Taper = 0.8f, JawH = 0.28f, Cheek = 0.5f, CheekX = 0.5f,
            Nose = NoseK.Nostrils, EyeX = 0.45f, EyeY = -0.35f, EyeZ = 0.45f, EyeR = 0.07f, EyeFwd = 0.45f,
            Ears = EarK.None, Pelt = Pelt.Scale, ScaleF = 9, StubHorns = true, TeethRow = true, Osteo = true, NeckW = 0.85f, Front = 0.3f,
            Coats = new[] { C("blood", .4f, 0, .55f, .75f, 0, .2f, .15f, 0, .4f, Pat.Bands), C("ochre", .4f, .6f, 0, .75f, .3f, 0, .18f, .3f, 0, Pat.Bands),
                C("ash", .45f, .05f, .08f, .7f, 0, .05f, .2f, 0, .3f, Pat.Bands) },
            Irises = new[] { Gold, Violet },
        },
        Kind.Stegosaurus => new Sp
        {
            Reptile = true, Cran = new(0.6f, 0.5f, 0.75f), MuzLen = 1.0f, MuzW = 0.28f, MuzH = 0.26f, MuzDrop = 0.15f, Taper = 0.55f, JawH = 0.14f, Cheek = 0.35f, CheekX = 0.38f,
            Nose = NoseK.Beak, EyeX = 0.3f, EyeY = -0.2f, EyeZ = 0.25f, EyeR = 0.06f, EyeFwd = 0.2f,
            Ears = EarK.None, Pelt = Pelt.Scale, ScaleF = 10, Plates = true, NeckLen = 1.2f, NeckW = 0.6f, Front = 0.15f, Three = 0.45f,
            Coats = new[] { C("ochre", .5f, .35f, 0, .78f, .15f, 0, .25f, .2f, 0, Pat.Bands), C("slate", .4f, 0, .08f, .7f, 0, .05f, .2f, 0, .5f, Pat.Bands) },
            Irises = new[] { Dark },
        },
        Kind.Triceratops => new Sp
        {
            Reptile = true, Cran = new(0.9f, 0.85f, 1f), MuzLen = 1.3f, MuzW = 0.45f, MuzH = 0.55f, MuzDrop = 0.25f, Taper = 0.55f, JawH = 0.25f, Cheek = 0.55f, CheekX = 0.55f,
            Nose = NoseK.Beak, EyeX = 0.52f, EyeY = -0.25f, EyeZ = 0.45f, EyeR = 0.07f, EyeFwd = 0.35f,
            Ears = EarK.None, Pelt = Pelt.Scale, ScaleF = 7, Frill = true, NasalHorn = true, BrowHorns = true, Front = 0.25f, Three = 0.45f,
            Coats = new[] { C("grey", .5f, .1f, 0, .72f, .05f, 0, .3f, 0, .55f, Pat.Bands), C("brown", .38f, .45f, 0, .65f, .3f, 0, .6f, .8f, 0, Pat.Bands) },
            Irises = new[] { Brown },
        },
        _ => new Sp // Ankylosaurus
        {
            Reptile = true, Cran = new(1.15f, 0.62f, 0.95f), MuzLen = 0.7f, MuzW = 0.65f, MuzH = 0.32f, MuzDrop = 0.12f, Taper = 0.8f, JawH = 0.2f, Cheek = 0.55f, CheekX = 0.75f,
            Nose = NoseK.Beak, EyeX = 0.62f, EyeY = -0.12f, EyeZ = 0.45f, EyeR = 0.07f, EyeFwd = 0.4f,
            Ears = EarK.None, Pelt = Pelt.Scale, ScaleF = 6, CornerHorns = true, Osteo = true, NeckW = 0.9f, Front = 0.35f,
            Coats = new[] { C("ochre", .45f, .55f, 0, .65f, .4f, 0, .22f, .3f, 0, Pat.None), C("slate", .3f, 0, .05f, .5f, 0, 0, .15f, 0, .1f, Pat.None) },
            Irises = new[] { Dark },
        },
    };

    static void Jitter(Sp s, Rng r, Kind kind)
    {
        float J(float a) => 1 + a * Look.Z(r);
        s.Cran = new(s.Cran.X * J(0.06f), s.Cran.Y * J(0.06f), s.Cran.Z * J(0.05f));
        s.MuzLen *= J(0.12f); s.MuzW *= J(0.08f); s.MuzH *= J(0.08f); s.MuzDrop *= J(0.1f);
        s.Cheek *= J(0.1f); s.EyeR *= J(0.12f); s.EyeX *= J(0.05f); s.EarS *= J(0.12f); s.NoseW *= J(0.1f);
        s.NeckW *= J(0.08f); s.Ruff *= J(0.3f);
        if (kind == Kind.Dog)
        {
            s.MuzLen = r.R(0.45f, 1.15f);
            s.MuzW = r.R(0.32f, 0.5f);
            s.Ears = r.Pick(EarK.Point, EarK.Flop, EarK.Flop, EarK.Round);
            s.EarS = s.Ears == EarK.Flop ? r.R(0.8f, 1.25f) : r.R(0.8f, 1.15f);
            s.Cran = new(s.Cran.X * r.R(0.9f, 1.1f), s.Cran.Y, s.Cran.Z);
        }
    }

    // ───────────────────────────── the sculpt ─────────────────────────────

    /// <summary>An ellipsoid laid along a direction from its base: a horn's segment, a tooth, a tusk, a tongue.</summary>
    static Blob Along(byte part, Vector3 b, Vector3 dir, float len, float rx, float rz = -1, bool hard = true)
    {
        dir = Vector3.Normalize(dir);
        var c = b + dir * len * 0.5f;
        var bl = new Blob(part, c.X, c.Y, c.Z, rx, len * 0.5f, rz < 0 ? rx : rz) { Hard = hard };
        var any = MathF.Abs(dir.X) < 0.9f ? Vector3.UnitX : Vector3.UnitZ;
        var w = Vector3.Normalize(Vector3.Cross(any, dir));
        var u = Vector3.Cross(dir, w);
        bl.Own = new M3(u.X, dir.X, w.X, u.Y, dir.Y, w.Y, u.Z, dir.Z, w.Z);
        return bl;
    }

    /// <summary>A horn: three segments narrowing to a point, bending toward <paramref name="bend"/>.</summary>
    static void Horn(Group h, byte part, Vector3 b, Vector3 dir, float len, float rad, Vector3 bend = default)
    {
        dir = Vector3.Normalize(dir);
        float[] lens = { 0.45f, 0.33f, 0.28f }, rads = { 1, 0.66f, 0.36f };
        for (int i = 0; i < 3; i++)
        {
            float l = len * lens[i];
            h.Add(Along(part, b, dir, l * 1.25f, rad * rads[i]));
            b += dir * l;
            if (bend != default) dir = Vector3.Normalize(dir + bend * 0.45f);
        }
    }

    static void BuildHead(Group h, Sp s, float open, bool bared, bool tongue, bool eyeless, Rng id)
    {
        var cr = s.Cran;
        float z0 = cr.Z * 0.45f, zt = z0 + s.MuzLen;
        h.Add(new Blob(CoatP, 0, 0, 0, cr.X, cr.Y, cr.Z));
        h.Add(new Blob(CoatP, 0, -0.2f * cr.Y, 0.3f * cr.Z, cr.X * 0.72f, cr.Y * 0.55f, cr.Z * 0.62f));
        // The eyes sit on the skull's surface, a little proud of it.
        float SurfZ(float x, float y, Vector3 c, Vector3 r)
        {
            float q = 1 - (x - c.X) * (x - c.X) / (r.X * r.X) - (y - c.Y) * (y - c.Y) / (r.Y * r.Y);
            return q <= 0 ? float.NegativeInfinity : c.Z + r.Z * MathF.Sqrt(q);
        }
        float sz = MathF.Max(SurfZ(s.EyeX, s.EyeY, Vector3.Zero, cr), SurfZ(s.EyeX, s.EyeY, new Vector3(0, -0.2f * cr.Y, 0.3f * cr.Z), new Vector3(cr.X * 0.72f, cr.Y * 0.55f, cr.Z * 0.62f)));
        if (float.IsFinite(sz)) s.EyeZ = sz - s.EyeR * 0.3f;
        if (!s.Reptile)
            h.Add(Along(CoatP, new Vector3(0, -0.4f * cr.Y, cr.Z * 0.5f), new Vector3(0, s.MuzDrop - s.MuzH * 0.75f + 0.4f * cr.Y, s.MuzLen * 0.9f + 0.1f), s.MuzLen + 0.3f, s.MuzW * 0.5f, s.MuzW * 0.4f, false));
        for (int sd = -1; sd <= 1; sd += 2)
        {
            h.Add(new Blob(CoatP, sd * s.CheekX, 0.28f, 0.25f, s.Cheek, s.Cheek * 0.85f, s.Cheek * 0.9f));
            // The brow over the eye.
            if (!s.Reptile || s.Turret) h.Add(new Blob(CoatP, sd * s.EyeX, s.EyeY - s.EyeR * 1.05f, s.EyeZ - 0.06f, s.EyeR * 1.7f, s.EyeR * 0.7f, s.EyeR * 1.2f));
            if (s.Turret) h.Add(new Blob(CoatP, sd * s.EyeX, s.EyeY + 0.07f, s.EyeZ - 0.05f, s.EyeR * 1.7f, s.EyeR * 1.25f, s.EyeR * 1.6f));
            if (!eyeless) h.Add(new Blob(Ball, sd * s.EyeX, s.EyeY, s.EyeZ, s.EyeR, s.EyeR, s.EyeR));
            else h.Add(new Blob(CoatP, sd * s.EyeX, s.EyeY, s.EyeZ - 0.03f, s.EyeR * 1.1f, s.EyeR, s.EyeR));
        }

        // The muzzle, broad at the base, narrower at the tip; the jaw under it.
        h.Add(new Blob(CoatP, 0, s.MuzDrop * 0.75f, z0 + s.MuzLen * 0.3f, s.MuzW * 1.08f, s.MuzH * 1.05f, s.MuzLen * 0.42f + 0.1f));
        h.Add(new Blob(CoatP, 0, s.MuzDrop, z0 + s.MuzLen * 0.72f, s.MuzW * s.Taper, s.MuzH * 0.92f, s.MuzLen * 0.32f + 0.06f));
        float jawY = s.MuzDrop + s.MuzH * 0.8f + open * 0.6f;
        h.Add(new Blob(JawP, 0, jawY, z0 + s.MuzLen * 0.42f, s.MuzW * 0.82f * (0.5f + 0.5f * s.Taper), s.JawH, s.MuzLen * 0.42f + 0.05f).Tilt(-open * 1.3f));
        if (open > 0)
            h.Add(new Blob(MawP, 0, s.MuzDrop + s.MuzH * 0.75f + open * 0.4f, z0 + s.MuzLen * 0.62f, s.MuzW * 0.55f * s.Taper, s.MuzH * 0.14f + open * 0.42f, s.MuzLen * 0.34f) { Hard = true });

        // A cat's whisker pads, either side of the nose.
        if (s.Nose == NoseK.Pad)
            for (int sd = -1; sd <= 1; sd += 2)
                h.Add(new Blob(CoatP, sd * s.MuzW * 0.42f, s.MuzDrop + s.MuzH * 0.15f, zt - 0.14f, s.MuzW * 0.48f, s.MuzH * 0.55f, 0.2f));

        // The nose.
        switch (s.Nose)
        {
            case NoseK.Pad: h.Add(new Blob(NoseP, 0, s.MuzDrop - s.MuzH * 0.55f, zt + 0.02f, s.NoseW, s.NoseW * 0.72f, 0.1f)); break;
            case NoseK.Dog: h.Add(new Blob(NoseP, 0, s.MuzDrop - s.MuzH * 0.4f, zt + 0.06f, s.NoseW, s.NoseW * 0.8f, 0.14f)); break;
            case NoseK.Disc: h.Add(new Blob(NoseP, 0, s.MuzDrop, zt + 0.08f, s.NoseW, s.NoseW * 0.9f, 0.09f) { Hard = true }); break;
            case NoseK.Beak: h.Add(Along(BeakP, new Vector3(0, s.MuzDrop - s.MuzH * 0.2f, zt - 0.35f), new Vector3(0, 0.35f, 1), 0.6f, s.MuzW * 0.5f, s.MuzW * 0.5f)); break;
            default:
                h.Add(new Blob(CoatP, 0, s.MuzDrop - s.MuzH * 0.55f, zt - 0.1f, s.MuzW * 0.55f * s.Taper, s.MuzH * 0.45f, 0.18f));
                break;
        }

        // Ears.
        if (s.Ears != EarK.None)
            for (int sd = -1; sd <= 1; sd += 2)
            {
                float es = s.EarS;
                Blob ear = s.Ears switch
                {
                    EarK.Round => new Blob(EarP, sd * s.EarX, s.EarY - 0.12f * es, -0.1f, 0.26f * es, 0.24f * es, 0.08f).Tilt(-0.2f, sd * 0.35f, sd * 0.2f),
                    EarK.Small => new Blob(EarP, sd * s.EarX, s.EarY - 0.06f * es, -0.12f, 0.17f * es, 0.15f * es, 0.07f).Tilt(-0.2f, sd * 0.3f, sd * 0.3f),
                    EarK.Point => Along(EarP, new Vector3(sd * s.EarX * 0.9f, s.EarY + 0.12f, -0.05f), new Vector3(sd * 0.35f, -1, 0.05f), 0.55f * es, 0.22f * es, 0.07f),
                    EarK.Tall => Along(EarP, new Vector3(sd * s.EarX * 0.85f, s.EarY + 0.12f, -0.08f), new Vector3(sd * 0.25f, -1, 0.1f), 0.78f * es, 0.22f * es, 0.07f),
                    _ => Along(EarP, new Vector3(sd * (s.Cran.X * 0.85f), -0.45f, -0.05f), new Vector3(sd * 0.35f, 1, 0.15f), 0.75f * es, 0.2f * es, 0.09f),
                };
                ear.Hard = true;
                h.Add(ear);
            }

        // Teeth.
        if (s.TeethRow)
            for (int sd = -1; sd <= 1; sd += 2)
                for (float z = z0 + 0.15f; z < zt - 0.04f; z += 0.15f + 0.04f * id.F())
                {
                    float t = (z - z0) / s.MuzLen, hw = s.MuzW * Look.Lerp(1.02f, s.Taper, t) * 0.95f;
                    float ey = s.MuzDrop + s.MuzH * 0.7f;
                    h.Add(Along(ToothP, new Vector3(sd * hw, ey - 0.03f, z), new Vector3(0, 1, 0.1f), 0.1f + 0.06f * id.F(), 0.025f));
                    h.Add(Along(ToothP, new Vector3(sd * hw * 0.92f, ey + open * 0.9f + 0.06f, z + 0.07f), new Vector3(0, -1, 0.1f), 0.08f + 0.05f * id.F(), 0.022f));
                }
        if (bared)
            for (int sd = -1; sd <= 1; sd += 2)
            {
                h.Add(Along(ToothP, new Vector3(sd * s.MuzW * 0.5f * s.Taper, s.MuzDrop + s.MuzH * 0.62f, zt - 0.1f), new Vector3(0, 1, 0.15f), 0.2f, 0.04f));
                h.Add(Along(ToothP, new Vector3(sd * s.MuzW * 0.42f * s.Taper, s.MuzDrop + s.MuzH * 0.95f + open, zt - 0.18f), new Vector3(0, -1, 0.1f), 0.13f, 0.035f));
            }
        if (tongue && !s.Reptile)
            h.Add(Along(TongueP, new Vector3(0, s.MuzDrop + s.MuzH * 0.9f + open * 0.4f, zt - 0.35f), new Vector3(0, 0.9f, 0.55f), 0.6f, 0.14f, 0.05f));
        if (tongue && s.Reptile)
        {
            var b = new Vector3(0, s.MuzDrop + s.MuzH * 0.6f, zt - 0.1f);
            h.Add(Along(TongueP, b, new Vector3(0, 0.12f, 1), 0.55f, 0.03f));
            var tip = b + Vector3.Normalize(new Vector3(0, 0.12f, 1)) * 0.5f;
            for (int sd = -1; sd <= 1; sd += 2) h.Add(Along(TongueP, tip, new Vector3(sd * 0.5f, 0.1f, 1), 0.2f, 0.018f));
        }

        // Tusks and warts.
        if (s.Tusks)
            for (int sd = -1; sd <= 1; sd += 2)
                Horn(h, HornP, new Vector3(sd * s.MuzW * 0.8f * s.Taper, s.MuzDrop + s.MuzH * 0.6f, zt - 0.32f), new Vector3(sd * 0.45f, -1, 0.35f), 0.45f, 0.06f, new Vector3(0, 0, -1));
        if (s.BigTusks)
            for (int sd = -1; sd <= 1; sd += 2)
                Horn(h, HornP, new Vector3(sd * s.MuzW * 0.85f, s.MuzDrop + s.MuzH * 0.35f, zt - 0.42f), new Vector3(sd * 1, -0.5f, 0.25f), 0.85f, 0.08f, new Vector3(-sd * 0.4f, -1, 0));
        if (s.Warts)
            for (int sd = -1; sd <= 1; sd += 2)
            {
                h.Add(new Blob(CoatP, sd * (s.EyeX + 0.05f), s.EyeY + 0.25f, s.EyeZ + 0.05f, 0.12f, 0.1f, 0.1f));
                h.Add(new Blob(CoatP, sd * s.MuzW * 0.95f, s.MuzDrop - 0.05f, z0 + s.MuzLen * 0.45f, 0.1f, 0.08f, 0.1f));
            }

        // The armour of the great reptiles.
        if (s.StubHorns)
            for (int sd = -1; sd <= 1; sd += 2)
                Horn(h, HornP, new Vector3(sd * 0.36f, -cr.Y * 0.72f, 0.12f), new Vector3(sd * 1, -0.55f, 0.05f), 0.5f, 0.14f);
        if (s.CornerHorns)
            for (int sd = -1; sd <= 1; sd += 2)
            {
                Horn(h, HornP, new Vector3(sd * cr.X * 0.88f, -cr.Y * 0.35f, -cr.Z * 0.4f), new Vector3(sd * 0.8f, -0.25f, -0.55f), 0.55f, 0.15f);
                Horn(h, HornP, new Vector3(sd * cr.X * 0.82f, cr.Y * 0.45f, 0.1f), new Vector3(sd * 0.7f, 0.6f, -0.2f), 0.38f, 0.12f);
            }
        if (s.Crown)
        {
            for (int i = 0; i < 7; i++)
            {
                float a = -1.2f + i * 0.4f;
                float len = 0.34f + (Math.Abs(i - 3) <= 1 ? 0.16f : 0);
                Horn(h, HornP, new Vector3(MathF.Sin(a) * cr.X * 0.85f, -cr.Y * 0.35f, -cr.Z * 0.5f), new Vector3(MathF.Sin(a) * 0.8f, -0.55f, -0.7f), len, 0.07f);
            }
            for (int sd = -1; sd <= 1; sd += 2)
                for (int j = 0; j < 4; j++)
                    Horn(h, HornP, new Vector3(sd * (s.CheekX + s.Cheek * 0.8f), 0.2f + j * 0.06f, 0.35f - j * 0.18f), new Vector3(sd, 0.35f, -0.2f), 0.16f, 0.04f);
        }
        if (s.NasalHorn)
            Horn(h, HornP, new Vector3(0, s.MuzDrop - s.MuzH * 0.85f, zt - 0.4f), new Vector3(0, -1, 0.35f), 0.45f, 0.1f);
        if (s.BrowHorns)
            for (int sd = -1; sd <= 1; sd += 2)
                Horn(h, HornP, new Vector3(sd * 0.42f, -cr.Y * 0.55f, 0.35f), new Vector3(sd * 0.12f, -0.6f, 1), 1.35f, 0.12f, new Vector3(0, 0.3f, 0));
        if (s.Frill)
        {
            var fc = new Vector3(0, -cr.Y * 0.9f - 0.35f, -cr.Z * 0.5f);
            float rx = 1.85f, ry = 1.45f;
            h.Add(new Blob(FrillP, fc.X, fc.Y, fc.Z, rx, ry, 0.12f) { Hard = true }.Tilt(0.64f));
            var ya = new Vector3(0, 0.8f, 0.6f);
            for (float t = MathF.PI + 0.35f; t < 2 * MathF.PI - 0.3f; t += 0.32f)
            {
                var rp = fc + new Vector3(MathF.Cos(t) * rx * 0.97f, 0, 0) + ya * MathF.Sin(t) * ry * 0.97f;
                var dir = new Vector3(MathF.Cos(t), 0, 0) + ya * MathF.Sin(t);
                h.Add(Along(HornP, rp, dir, 0.3f, 0.09f));
            }
        }
    }

    static void BuildMane(Group m, Sp s, float mane, float ruff)
    {
        if (mane > 0)
        {
            m.Add(new Blob(ManeP, 0, 0.1f, -0.4f, 1.32f * mane, 1.38f * mane, 0.95f));
            m.Add(new Blob(ManeP, 0, 0.95f, -0.5f, 1.15f * mane, 1.05f * mane, 0.9f));
        }
        if (ruff > 0)
            for (int sd = -1; sd <= 1; sd += 2)
                m.Add(new Blob(ManeP, sd * s.Cran.X * 0.82f, 0.4f, -0.08f, 0.42f * ruff + 0.14f, 0.55f * ruff + 0.12f, 0.45f));
    }

    static void BuildBody(Group b, Sp s)
    {
        float nl = s.NeckLen, nw = s.NeckW;
        if (!s.Reptile)
        {
            b.Add(new Blob(BodyP, 0, s.Cran.Y * 0.5f + 0.3f * nl, -s.Cran.Z * 0.5f, nw, 0.85f * nl, 0.8f * nw));
            b.Add(new Blob(BodyP, 0, 1.05f + 0.6f * nl, -0.9f - 0.3f * nl, nw * 1.15f, 0.95f, nw));
            b.Add(new Blob(BodyP, 0, 2.1f + 0.5f * nl, -1.2f, 1.35f * s.Chest, 1.05f, 1.1f));
            for (int sd = -1; sd <= 1; sd += 2) b.Add(new Blob(BodyP, sd * 1.05f * s.Chest, 2.0f + 0.5f * nl, -1.5f, 0.75f, 0.95f, 0.85f));
        }
        else
        {
            b.Add(new Blob(BodyP, 0, 0.2f, -0.8f * s.Cran.Z - 0.3f * nl, nw, 0.6f, 0.75f * nl + 0.2f));
            b.Add(new Blob(BodyP, 0, 0.45f, -1.8f - 0.6f * nl, nw * 1.35f, 0.75f, 1.0f));
            b.Add(new Blob(BodyP, 0, 0.75f, -3.0f - 0.6f * nl, 1.5f, 0.95f, 1.5f));
            if (s.Plates)
                for (int j = 0; j < 7; j++)
                {
                    float zz = -0.7f - j * 0.5f - 0.3f * nl, hgt = 0.22f + 0.07f * j;
                    float top = j < 2 ? -0.35f : -0.25f - 0.06f * (j - 2);
                    b.Add(new Blob(PlateP, (j % 2 == 0 ? 0.07f : -0.07f), top - hgt * 0.8f, zz, 0.045f, hgt, hgt * 0.8f) { Hard = true }.Tilt(-0.3f));
                }
        }
    }

    static float HeadDisp(Vector3 p, Sp s, Noise nz)
    {
        float d = 0;
        if (s.Osteo && p.Y < 0.05f)
        {
            var (d1, _, _) = nz.Voronoi(p.X * 5 + 3, p.Z * 5 - 2);
            d += 0.045f * Look.Smooth(0.45f, 0.08f, d1);
        }
        if (s.Scutes && p.Y < s.MuzDrop)
        {
            var (d1, _, _) = nz.Voronoi(p.X * 9, p.Z * 9);
            d += 0.018f * Look.Smooth(0.4f, 0.08f, d1);
        }
        if (!s.Reptile)
            for (int sd = -1; sd <= 1; sd += 2)
            {
                float ex = (p.X - sd * s.EyeX) / (s.EyeR * 2.2f), ey = (p.Y - s.EyeY) / (s.EyeR * 1.8f);
                d -= 0.035f * MathF.Exp(-(ex * ex + ey * ey));
            }
        return d;
    }

    static float BodyDisp(Vector3 p, Sp s, Noise nz)
    {
        if (!s.Reptile || !(s.Scutes || s.Osteo) || p.Y > 0.2f) return 0;
        var (d1, _, _) = nz.Voronoi(p.X * 3.2f + 7, p.Z * 3.2f);
        return 0.07f * Look.Smooth(0.42f, 0.1f, d1);
    }

    static (float x0, float x1, float y0, float y1) Extent(params Group[] groups)
    {
        float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
        foreach (var g in groups)
        {
            if (g == null) continue;
            foreach (var b in g.Blobs)
            {
                if (b.Part is MawP or ToothP) continue;
                var G = g.Rot * b.Own;
                var cv = g.ToView(b.C);
                float rx2 = b.R.X * b.R.X, ry2 = b.R.Y * b.R.Y, rz2 = b.R.Z * b.R.Z;
                float ex = MathF.Sqrt(G.A * G.A * rx2 + G.B * G.B * ry2 + G.C * G.C * rz2);
                float ey = MathF.Sqrt(G.D * G.D * rx2 + G.E * G.E * ry2 + G.F * G.F * rz2);
                x0 = MathF.Min(x0, cv.X - ex); x1 = MathF.Max(x1, cv.X + ex);
                y0 = MathF.Min(y0, cv.Y - ey); y1 = MathF.Max(y1, cv.Y + ey);
            }
        }
        return (x0, x1, y0, y1);
    }

    // ───────────────────────────── the paint ─────────────────────────────

    /// <summary>Triplanar: a 2D field sampled on the three planes of the frame, weighted by how the surface faces each.</summary>
    static float Tri(Vector3 p, Vector3 n, Func<float, float, float> f)
    {
        float wx = MathF.Pow(MathF.Abs(n.X), 3), wy = MathF.Pow(MathF.Abs(n.Y), 3), wz = MathF.Pow(MathF.Abs(n.Z), 3), sum = wx + wy + wz + 1e-5f;
        return (f(p.Z, p.Y) * wx + f(p.X, p.Z + 11) * wy + f(p.X + 5, p.Y) * wz) / sum;
    }

    static (float L, float Y, float P) CoatAt(Vector3 p, Vector3 nl, byte part, bool isBody, Sp sp, Coat c, Noise nz, float z0, float zt, bool grizzled)
    {
        float L = c.L, Y = c.Y, P = c.P;
        // The pale underside: the jaw, the lower muzzle, the throat.
        float belly;
        if (isBody) belly = Look.Smooth(-0.5f, 0.15f, p.Z + 0.4f) * Look.Smooth(0.1f, 0.7f, p.Y) * 0.85f;
        else if (part == JawP) belly = 1;
        else
        {
            belly = Look.Smooth(sp.MuzDrop + sp.MuzH * 0.15f, sp.MuzDrop + sp.MuzH * 0.6f, p.Y) * Look.Smooth(-0.2f, 0.3f, p.Z);
            if (c.Pat == Pat.Mask || c.Pat == Pat.Saddle)
                belly = MathF.Max(belly, Look.Smooth(0.02f, 0.3f, p.Y) * Look.Smooth(0.25f, 0.55f, MathF.Abs(p.X)) * Look.Smooth(-0.3f, 0.25f, p.Z));
            if (c.Pat == Pat.Saddle)
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    float bx = (p.X - sd * sp.EyeX * 0.9f) / 0.1f, by = (p.Y - (sp.EyeY - sp.EyeR * 1.9f)) / 0.06f;
                    belly = MathF.Max(belly, MathF.Exp(-(bx * bx + by * by)) * 0.9f);
                }
        }
        if (sp.Reptile && part == FrillP) belly = 0;
        L += (c.BL - L) * belly; Y += (c.BY - Y) * belly; P += (c.BP - P) * belly;

        float ink = 0;
        switch (c.Pat)
        {
            case Pat.Stripes: case Pat.Tabby: case Pat.Brindle:
            {
                float fq = c.Pat == Pat.Stripes ? 3.8f : c.Pat == Pat.Tabby ? 5f : 7f;
                float th0 = c.Pat == Pat.Stripes ? 0.84f : 0.88f;
                float Stripe(float a, float b)
                {
                    float t = a * fq + 2.2f * nz.Fbm(a * 1.2f + 7, b * 1.2f, 3);
                    float s = MathF.Abs(MathF.Sin(t * MathF.PI));
                    float th = th0 + 0.08f * nz.Fbm(b * 2 + 1, a * 2, 2);
                    return Look.Smooth(th, th + 0.05f, s) * Look.Smooth(0.28f, 0.5f, nz.Fbm(b * 1.7f + 3, a * 1.7f, 2));
                }
                float wx = MathF.Abs(nl.X), wy = MathF.Abs(nl.Y), wz = MathF.Abs(nl.Z), sum = wx + wy + wz + 1e-5f;
                float front = isBody ? Stripe(p.X, p.Y) : Stripe(p.Y, p.X) * Look.Smooth(sp.EyeY + 0.02f, sp.EyeY - 0.2f, p.Y);
                ink = (Stripe(p.Z, p.Y) * wx + Stripe(p.X, p.Z) * wy + front * wz) / sum;
                if (!isBody && p.Z > z0 && MathF.Abs(p.X) < sp.MuzW * 1.1f) ink *= 0.2f;
                if (c.Pat == Pat.Brindle) ink *= 0.6f;
                break;
            }
            case Pat.Rosettes:
            {
                bool face = !isBody && p.Z > -0.2f;
                float f = face ? 6.5f : 3.2f;
                ink = Tri(p, nl, (a, b) =>
                {
                    var (d1, _, id) = nz.Voronoi(a * f + 17, b * f - 4);
                    if (face) return Look.Smooth(0.28f, 0.16f, d1 + 0.1f * nz.Fbm(a * 9, b * 9, 2));
                    float ring = Look.Smooth(0.2f, 0.28f, d1) * Look.Smooth(0.48f, 0.4f, d1) * Look.Smooth(0.3f, 0.5f, nz.Fbm(a * 7, b * 7, 2));
                    float dot = (id & 3) == 0 ? Look.Smooth(0.13f, 0.07f, d1) : 0;
                    return MathF.Max(ring, dot);
                });
                if (!isBody && p.Z > z0 + 0.1f && MathF.Abs(p.X) < sp.MuzW) ink *= 0.15f;
                break;
            }
            case Pat.Spots:
            {
                float f = isBody ? 3.2f : 4.5f;
                ink = Tri(p, nl, (a, b) => { var (d1, _, _) = nz.Voronoi(a * f + 3, b * f + 9); return Look.Smooth(0.32f, 0.2f, d1 + 0.12f * nz.Fbm(a * 8, b * 8, 2)); });
                if (!sp.Reptile && !isBody && p.Z > z0 + sp.MuzLen * 0.45f) ink = MathF.Max(ink, 0.75f); // a hyena's dark muzzle
                break;
            }
            case Pat.Speckle:
                ink = Tri(p, nl, (a, b) => { var (d1, _, id) = nz.Voronoi(a * 9 + 1, b * 9 + 2); return (id & 1) == 0 ? Look.Smooth(0.22f, 0.1f, d1) : 0; });
                break;
            case Pat.Bands:
                if (part == FrillP)
                {
                    float r = MathF.Sqrt(p.X * p.X + (p.Y + 1) * (p.Y + 1));
                    ink = Look.Smooth(0.6f, 0.75f, MathF.Abs(MathF.Sin(r * 5 + nz.Fbm(p.X * 2, p.Y * 2, 2) * 3)));
                }
                else
                {
                    float t = (p.Z * 2.2f + 1.5f * nz.Fbm(p.X * 1.5f, p.Z * 1.5f, 3));
                    ink = Look.Smooth(0.55f, 0.8f, MathF.Sin(t * MathF.PI)) * Look.Smooth(sp.MuzDrop, -0.2f, p.Y) * 0.85f;
                }
                break;
            case Pat.Patches:
            {
                float f1 = nz.Fbm(p.X * 1.4f + 40, p.Y * 1.4f + p.Z * 0.9f, 3);
                ink = Look.Smooth(0.52f, 0.58f, f1);
                if (c.L2 >= 0)
                {
                    float f2 = nz.Fbm(p.X * 1.6f - 20, p.Y * 1.6f - p.Z, 3);
                    float m2 = Look.Smooth(0.55f, 0.6f, f2) * (1 - ink);
                    L += (c.L2 - L) * m2; Y += (c.Y2 - Y) * m2; P += (c.P2 - P) * m2;
                }
                break;
            }
            case Pat.Saddle:
                ink = Look.Smooth(-0.1f, -0.55f, p.Y) * (1 - Look.Smooth(z0, zt, p.Z) * 0.6f) * 0.75f;
                if (part == EarP) ink = 0.8f;
                break;
            case Pat.Mask:
                if (part == EarP) ink = Look.Smooth(-0.2f, 0.4f, -nl.Z) * 0.9f + Look.Smooth(sp.EarY - 0.3f, sp.EarY - 0.55f, p.Y) * 0.6f;
                if (!isBody && part == CoatP)
                {
                    // Dark at the root of the whiskers.
                    float wx = (MathF.Abs(p.X) - sp.MuzW * 0.55f) / 0.12f, wy = (p.Y - sp.MuzDrop) / 0.1f;
                    ink = MathF.Max(ink, MathF.Exp(-(wx * wx + wy * wy)) * Look.Smooth(z0, zt, p.Z) * 0.8f);
                }
                break;
        }
        ink = Math.Clamp(ink, 0, 1);
        L += (c.KL - L) * ink; Y += (c.KY - Y) * ink; P += (c.KP - P) * ink;

        // The inside of an ear.
        if (part == EarP && nl.Z > 0.2f && sp.Ears != EarK.Flop)
        {
            float k = Look.Smooth(0.2f, 0.6f, nl.Z) * 0.7f;
            L += (0.55f - L) * k; P += (0.45f - P) * k; Y *= 1 - k;
        }
        if (grizzled && !isBody && p.Z > z0 - 0.1f)
        {
            float k = Look.Smooth(z0 - 0.1f, zt - 0.2f, p.Z) * 0.65f * Look.Smooth(0.3f, 0.6f, nz.Fbm(p.X * 12, p.Y * 12, 2));
            L += (0.8f - L) * k; Y *= 1 - k; P *= 1 - k;
        }
        return (L, Y, P);
    }

    static (float L, float Y, float P) NoseColour(Sp sp, Coat c) => sp.Nose switch
    {
        NoseK.Pad when c.L > 0.5f => (0.5f, 0.05f, 0.55f),
        NoseK.Pad => (0.18f, 0, 0.25f),
        NoseK.Disc => (0.42f, 0.05f, 0.35f),
        _ => (0.09f, 0, 0.12f),
    };

    static void EyePx(ref Px px, Vector3 p, int sd, Sp sp, Iris iris, Vector3 viewer, float diff, bool milky, bool staring, bool glowing, Noise nz, byte mEye, byte mDark)
    {
        var E = new Vector3(sd * sp.EyeX, sp.EyeY, sp.EyeZ);
        var D = Vector3.Normalize(new Vector3(sd * (1 - sp.EyeFwd) * 1.2f, -0.05f, sp.EyeFwd));
        var q = p - E;
        var u = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, D));
        var v = Vector3.Cross(D, u); if (v.Y < 0) v = -v;
        float R = sp.EyeR;
        float a = Vector3.Dot(q, u) / R, b = Vector3.Dot(q, v) / R, f = Vector3.Dot(q, D) / R;
        // The pupil turns a little toward whoever looks at it.
        float ga = Vector3.Dot(viewer, u) * (staring ? 0.45f : 0.22f), gb = Vector3.Dot(viewer, v) * 0.22f;
        float ar = a - ga, br = b - gb, rr = MathF.Sqrt(ar * ar + br * br);
        float wet = 0.6f + 0.4f * diff;
        if (f < 0.25f || rr > 0.9f)
        {
            px.M = mDark; px.L = 0.05f; px.Y = 0; px.P = 0.12f;
            return;
        }
        if (milky)
        {
            px.M = mEye; px.L = (0.62f + 0.2f * nz.Fbm(a * 4, b * 4, 2)) * wet; px.Y = 0; px.P = 0.15f;
            return;
        }
        bool pupil = sp.Pupil switch
        {
            PupilK.Slit => MathF.Abs(ar) < 0.13f * MathF.Sqrt(MathF.Max(0, 1 - br * br / 0.7f)),
            PupilK.Pin => MathF.Abs(ar) < 0.07f * MathF.Sqrt(MathF.Max(0, 1 - br * br / 0.75f)),
            _ => rr < (staring ? 0.18f : 0.4f),
        };
        if (pupil && !glowing) { px.M = mDark; px.L = 0.03f; px.Y = 0; px.P = 0.1f; return; }
        float ang = MathF.Atan2(br, ar);
        float fiber = 0.75f + 0.25f * (0.5f + 0.5f * MathF.Sin(ang * 11 + 4 * nz.Fbm(ang * 2, rr * 3, 2)));
        float L = iris.L * fiber * (0.55f + 0.45f * Look.Smooth(0.9f, 0.45f, rr)) * wet;
        if (glowing) L = MathF.Min(1, L * 1.4f + 0.2f);
        px.M = mEye; px.L = L; px.Y = iris.Y; px.P = iris.P;
    }


    static (float x, float y)[] ScarPath(Rng r, Sp sp)
    {
        int sd = r.Chance(0.5f) ? 1 : -1;
        float x0 = sd * r.R(0.05f, 0.25f), y0 = sp.EyeY - r.R(0.25f, 0.45f);
        float x1 = sd * r.R(0.45f, 0.8f), y1 = sp.EyeY + r.R(0.15f, 0.45f);
        return Look.Quad((x0, y0), ((x0 + x1) / 2 + sd * 0.05f, (y0 + y1) / 2), (x1, y1), 8);
    }

    static void AddFlow(HairStamps st, Sculpt sc, int i, Vector3 headC, byte mat, float l, Sp sp, bool wavy)
    {
        int px = i % sc.PW, py = i / sc.PW;
        var (vx, vy) = sc.View(px, py);
        var d = new Vector2(vx - headC.X, vy - headC.Y);
        if (d.LengthSquared() < 1e-6f) return;
        st.Add(px, py, mat, Vector2.Normalize(d), l, 0.5f + 0.5f * MathF.Sin(d.Length() * 9), wavy ? Strands.Wavy : Strands.Straight);
    }

    /// <summary>
    /// The fur past the silhouette: every background sub-pixel near a furred one takes its colour, fading,
    /// as far as a ragged length; its cell gets a stroke pointing away from the body.
    /// </summary>
    static void Whiskers(Canvas c, Sculpt sc, Group head, Sp sp, float zt, Rng r)
    {
        var tipV = head.ToView(new Vector3(0, sp.MuzDrop, zt));
        for (int sd = -1; sd <= 1; sd += 2)
        {
            var pad = new Vector3(sd * sp.MuzW * 0.7f * sp.Taper, sp.MuzDrop + sp.MuzH * 0.15f, zt - 0.15f);
            var v = head.ToView(pad);
            var (cx, cy) = sc.Cell(v);
            int spx = Math.Clamp((int)(cx * Canvas.S), 0, sc.PW - 1), spy = Math.Clamp((int)(cy * Canvas.S), 0, sc.PH - 1);
            if (MathF.Abs(sc.Z[spy * sc.PW + spx] - v.Z) > 0.12f) continue; // this side of the muzzle is turned away
            float dir = MathF.Abs(v.X - tipV.X) < 0.05f ? sd : MathF.Sign(v.X - tipV.X);
            int count = r.I(3, 6);
            for (int w = 0; w < count; w++)
            {
                float ang = -0.35f + 0.6f * w / MathF.Max(1, count - 1) + r.R(-0.08f, 0.08f);
                float len = r.R(7, 12) * c.W / 80f;
                for (float t = 1; t < len; t += 0.7f)
                {
                    float droop = 0.012f * t * t;
                    float x = cx + dir * MathF.Cos(ang) * t, y = cy + MathF.Sin(ang) * t + droop;
                    float slope = (MathF.Sin(ang) + 0.024f * t) / MathF.Cos(ang) * dir;
                    char ch = MathF.Abs(slope) < 0.35f ? '-' : slope > 0 ? '\\' : '/';
                    if (t > len - 1.2f) ch = '·';
                    c.Stamp((int)x, (int)y, ch, 0.62f - 0.3f * t / len, 0, 0.05f);
                }
            }
        }
    }

    static void Glints(Canvas c, Sculpt sc, Group head, Sp sp, Look.Rig rig, int milky)
    {
        for (int sd = -1; sd <= 1; sd += 2)
        {
            if (milky == 2 || milky == sd) continue;
            var D = Vector3.Normalize(new Vector3(sd * (1 - sp.EyeFwd) * 1.2f, -0.05f, sp.EyeFwd));
            var pt = new Vector3(sd * sp.EyeX, sp.EyeY, sp.EyeZ) + D * sp.EyeR * 0.9f + new Vector3(rig.Key.X, rig.Key.Y, 0) * sp.EyeR * 0.35f;
            var v = head.ToView(pt);
            var (cx, cy) = sc.Cell(v);
            int spx = Math.Clamp((int)(cx * Canvas.S), 0, sc.PW - 1), spy = Math.Clamp((int)(cy * Canvas.S), 0, sc.PH - 1);
            int i = spy * sc.PW + spx;
            if (sc.Grp[i] != head.Id || sc.Part[i] != Ball) continue;
            c.Stamp((int)cx, (int)cy, sp.EyeR * sc.Scale > 2.2f ? '•' : '·', 1f, 0, 0.05f);
        }
    }
}
