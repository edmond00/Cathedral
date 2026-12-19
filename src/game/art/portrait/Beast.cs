#nullable disable
// The beasts and reptiles, sculpted as the sitters are: the game's species (Beasts.cs: the presets, the jitter, the
// ellipsoids of the head, the mane and the body, the coats and their patterns), turned from a depth-buffer sculpt into a
// distance field the bench's camera can march, light, shadow and occlude; then cut by the hollow look's rules.
// The only inputs are the kind and the seed; with no kind the seed draws one.
using System.Numerics;
using static Cathedral.Game.PortraitArt.Sdf;

namespace Cathedral.Game.PortraitArt.Bestiary;

public readonly struct M3
{
    public readonly float A, B, C, D, E, F, G, H, I;
    public M3(float a, float b, float c, float d, float e, float f, float g, float h, float i)
    { A = a; B = b; C = c; D = d; E = e; F = f; G = g; H = h; I = i; }
    public static readonly M3 Id = new(1, 0, 0, 0, 1, 0, 0, 0, 1);
    public static M3 RotX(float t) { float c = MathF.Cos(t), s = MathF.Sin(t); return new(1, 0, 0, 0, c, -s, 0, s, c); }
    public static M3 RotY(float t) { float c = MathF.Cos(t), s = MathF.Sin(t); return new(c, 0, s, 0, 1, 0, -s, 0, c); }
    public static M3 RotZ(float t) { float c = MathF.Cos(t), s = MathF.Sin(t); return new(c, -s, 0, s, c, 0, 0, 0, 1); }
    public static M3 operator *(M3 m, M3 n) => new(
        m.A * n.A + m.B * n.D + m.C * n.G, m.A * n.B + m.B * n.E + m.C * n.H, m.A * n.C + m.B * n.F + m.C * n.I,
        m.D * n.A + m.E * n.D + m.F * n.G, m.D * n.B + m.E * n.E + m.F * n.H, m.D * n.C + m.E * n.F + m.F * n.I,
        m.G * n.A + m.H * n.D + m.I * n.G, m.G * n.B + m.H * n.E + m.I * n.H, m.G * n.C + m.H * n.F + m.I * n.I);
    public static Vector3 operator *(M3 m, Vector3 v) => new(m.A * v.X + m.B * v.Y + m.C * v.Z, m.D * v.X + m.E * v.Y + m.F * v.Z, m.G * v.X + m.H * v.Y + m.I * v.Z);
    public M3 T => new(A, D, G, B, E, H, C, F, I);
}

/// <summary>An ellipsoid in its group's frame (the game's: x right as seen, y down, z out along the muzzle).</summary>
public sealed class Blob
{
    public Vector3 C, R; public M3 Own = M3.Id; public byte Part; public bool Hard, Sub; public float Cut = float.NaN, CutDir = 1;
    public Blob(byte part, float cx, float cy, float cz, float rx, float ry, float rz) { Part = part; C = new(cx, cy, cz); R = new(rx, ry, rz); }
    public Blob Tilt(float x, float y = 0, float z = 0) { Own = M3.RotY(y) * M3.RotX(x) * M3.RotZ(z); return this; }
    /// <summary>The bench's second shape: a capsule from A (radius Ra) to B (radius Rb), tapering. Bone is bars, not balls.</summary>
    public bool Cone; public Vector3 A, B; public float Ra, Rb;
    public static Blob Bar(byte part, Vector3 a, Vector3 b, float ra, float rb)
        => new(part, (a.X + b.X) / 2, (a.Y + b.Y) / 2, (a.Z + b.Z) / 2, 1, 1, 1) { Cone = true, A = a, B = b, Ra = ra, Rb = rb };
}

public sealed class Group
{
    public readonly List<Blob> Blobs = new();
    public M3 Rot = M3.Id; public float K = 0.07f;
    public Blob Add(Blob b) { Blobs.Add(b); return b; }
    public Vector3 ToView(Vector3 p) => Rot * p;
    public Vector3 ToLocal(Vector3 v) => Rot.T * v;
}

/// <summary>The game's 2D value, cellular and ridged noise (AreaArt.Noise), for the coats.</summary>
public sealed class GNoise
{
    readonly uint _seed;
    public GNoise(uint seed) { _seed = seed; }
    public static uint Hash(int x, int y, uint s)
    {
        uint h = (uint)x * 374761393u + (uint)y * 668265263u + s * 2246822519u;
        h = (h ^ (h >> 13)) * 1274126177u;
        return h ^ (h >> 16);
    }
    public float H(int x, int y) => (Hash(x, y, _seed) & 0xFFFFFF) / 16777215f;
    public float Value(float x, float y)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y);
        float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float a = H(xi, yi), b = H(xi + 1, yi), c = H(xi, yi + 1), d = H(xi + 1, yi + 1);
        return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
    }
    public float Fbm(float x, float y, int oct = 4, float gain = 0.5f)
    {
        float sum = 0, amp = 1, norm = 0, f = 1;
        for (int i = 0; i < oct; i++) { sum += Value(x * f + i * 17.3f, y * f - i * 9.1f) * amp; norm += amp; amp *= gain; f *= 2.03f; }
        return sum / norm;
    }
    public (float d1, float d2, uint id) Voronoi(float x, float y)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y);
        float d1 = 9, d2 = 9; uint id = 0;
        for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                uint h = Hash(xi + i, yi + j, _seed ^ 0x51u);
                float px = xi + i + (h & 0xFFFF) / 65535f * 0.9f + 0.05f, py = yi + j + (h >> 16) / 65535f * 0.9f + 0.05f;
                float d = MathF.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
                if (d < d1) { d2 = d1; d1 = d; id = h; } else if (d < d2) d2 = d;
            }
        return (d1, d2, id);
    }
    public float Ridged(float x, float y, int oct = 4)
    {
        float sum = 0, amp = 1, norm = 0, f = 1;
        for (int i = 0; i < oct; i++) { float v = 1 - MathF.Abs(Value(x * f + i * 31.7f, y * f + i * 7.7f) * 2 - 1); sum += v * v * amp; norm += amp; amp *= 0.5f; f *= 2.1f; }
        return sum / norm;
    }
}

/// <summary>A draw from the bench's seeded generator, with the game's helpers' names.</summary>
public sealed class BR
{
    readonly Rng r;
    public BR(ulong seed) { r = new Rng(seed); }
    public float F() => (float)r.Random();
    public float R(float a, float b) => a + (b - a) * F();
    public int I(int a, int bExclusive) => r.Integers(a, bExclusive);
    public bool Chance(float p) => F() < p;
    public T Pick<T>(params T[] xs) => xs[I(0, xs.Length)];
}

static class BL
{
    public static float Smooth(float a, float b, float x) { float t = Math.Clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
    public static float Lerp(float a, float b, float t) => a + (b - a) * t;
    public static float Z(BR r) => r.F() + r.F() - 1;
    public static (float x, float y)[] Quad((float x, float y) a, (float x, float y) b, (float x, float y) c, int n)
    {
        var o = new (float, float)[n + 1];
        for (int i = 0; i <= n; i++) { float t = (float)i / n, u = 1 - t; o[i] = (u * u * a.x + 2 * u * t * b.x + t * t * c.x, u * u * a.y + 2 * u * t * b.y + t * t * c.y); }
        return o;
    }
    public static float DistPoly(float x, float y, (float x, float y)[] pts)
    {
        float best = float.MaxValue;
        for (int i = 0; i + 1 < pts.Length; i++)
        {
            var (ax, ay) = pts[i]; var (bx, by) = pts[i + 1];
            float dx = bx - ax, dy = by - ay, t = Math.Clamp(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy + 1e-9f), 0, 1);
            float ex = x - ax - t * dx, ey = y - ay - t * dy; best = MathF.Min(best, ex * ex + ey * ey);
        }
        return MathF.Sqrt(best);
    }
}

static partial class BK
{
    public const byte CoatP = 1, JawP = 2, EarP = 3, NoseP = 4, Ball = 5, BodyP = 6, ManeP = 7, HornP = 8, ToothP = 9, MawP = 10,
        TongueP = 11, FrillP = 12, PlateP = 13, BeakP = 14;
}
/// <summary>The species a party member can be besides a person: the tameable beasts and reptiles.</summary>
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

// ---- from the game's Beasts.cs
static partial class BK
{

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

    static void Jitter(Sp s, BR r, Kind kind)
    {
        float J(float a) => 1 + a * BL.Z(r);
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

    static void BuildHead(Group h, Sp s, float open, bool bared, bool tongue, bool eyeless, BR id)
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
                    float t = (z - z0) / s.MuzLen, hw = s.MuzW * BL.Lerp(1.02f, s.Taper, t) * 0.95f;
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

    static float HeadDisp(Vector3 p, Sp s, GNoise nz)
    {
        float d = 0;
        // (the bench fades the armour out over a band; the game's hard edge shows as a seam across the reshaped skull)
        float oF = Old ? (p.Y < 0.05f ? 1 : 0) : BL.Smooth(0.12f, -0.12f, p.Y);
        if (s.Osteo && oF > 0)
        {
            var (d1, _, _) = nz.Voronoi(p.X * 5 + 3, p.Z * 5 - 2);
            d += 0.045f * oF * BL.Smooth(0.45f, 0.08f, d1);
        }
        float sF = Old ? (p.Y < s.MuzDrop ? 1 : 0) : BL.Smooth(s.MuzDrop + 0.08f, s.MuzDrop - 0.08f, p.Y);
        if (s.Scutes && sF > 0)
        {
            var (d1, _, _) = nz.Voronoi(p.X * 9, p.Z * 9);
            d += 0.018f * sF * BL.Smooth(0.4f, 0.08f, d1);
        }
        if (!s.Reptile)
            for (int sd = -1; sd <= 1; sd += 2)
            {
                float ex = (p.X - sd * s.EyeX) / (s.EyeR * 2.2f), ey = (p.Y - s.EyeY) / (s.EyeR * 1.8f);
                d -= 0.035f * MathF.Exp(-(ex * ex + ey * ey));
            }
        return d;
    }

    static float BodyDisp(Vector3 p, Sp s, GNoise nz)
    {
        if (!s.Reptile || !(s.Scutes || s.Osteo) || p.Y > 0.2f) return 0;
        var (d1, _, _) = nz.Voronoi(p.X * 3.2f + 7, p.Z * 3.2f);
        return 0.07f * BL.Smooth(0.42f, 0.1f, d1);
    }
    // ───────────────────────────── the paint ─────────────────────────────

    /// <summary>Triplanar: a 2D field sampled on the three planes of the frame, weighted by how the surface faces each.</summary>
    static float Tri(Vector3 p, Vector3 n, Func<float, float, float> f)
    {
        float wx = MathF.Pow(MathF.Abs(n.X), 3), wy = MathF.Pow(MathF.Abs(n.Y), 3), wz = MathF.Pow(MathF.Abs(n.Z), 3), sum = wx + wy + wz + 1e-5f;
        return (f(p.Z, p.Y) * wx + f(p.X, p.Z + 11) * wy + f(p.X + 5, p.Y) * wz) / sum;
    }

    [ThreadStatic] public static float LastInk;
    static (float L, float Y, float P) CoatAt(Vector3 p, Vector3 nl, byte part, bool isBody, Sp sp, Coat c, GNoise nz, float z0, float zt, bool grizzled)
    {
        float L = c.L, Y = c.Y, P = c.P;
        // The pale underside: the jaw, the lower muzzle, the throat.
        float belly;
        if (isBody) belly = BL.Smooth(-0.5f, 0.15f, p.Z + 0.4f) * BL.Smooth(0.1f, 0.7f, p.Y) * 0.85f;
        else if (part == JawP) belly = 1;
        else
        {
            belly = BL.Smooth(sp.MuzDrop + sp.MuzH * 0.15f, sp.MuzDrop + sp.MuzH * 0.6f, p.Y) * BL.Smooth(-0.2f, 0.3f, p.Z);
            if (c.Pat == Pat.Mask || c.Pat == Pat.Saddle)
                belly = MathF.Max(belly, BL.Smooth(0.02f, 0.3f, p.Y) * BL.Smooth(0.25f, 0.55f, MathF.Abs(p.X)) * BL.Smooth(-0.3f, 0.25f, p.Z));
            if (c.Pat == Pat.Saddle)
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    float bx = (p.X - sd * sp.EyeX * 0.9f) / 0.1f, by = (p.Y - (sp.EyeY - sp.EyeR * 1.9f)) / 0.06f;
                    belly = MathF.Max(belly, MathF.Exp(-(bx * bx + by * by)) * 0.9f);
                }
        }
        if (sp.Reptile && part == FrillP) belly = 0;
        L += (c.BL - L) * belly; Y += (c.BY - Y) * belly; P += (c.BP - P) * belly;

        float ink = 0, spotInk = -1;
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
                    return BL.Smooth(th, th + 0.05f, s) * BL.Smooth(0.28f, 0.5f, nz.Fbm(b * 1.7f + 3, a * 1.7f, 2));
                }
                float wx = MathF.Abs(nl.X), wy = MathF.Abs(nl.Y), wz = MathF.Abs(nl.Z), sum = wx + wy + wz + 1e-5f;
                float front = isBody ? Stripe(p.X, p.Y) : Stripe(p.Y, p.X) * BL.Smooth(sp.EyeY + 0.02f, sp.EyeY - 0.2f, p.Y);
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
                    if (face) return BL.Smooth(0.28f, 0.16f, d1 + 0.1f * nz.Fbm(a * 9, b * 9, 2));
                    float ring = BL.Smooth(0.2f, 0.28f, d1) * BL.Smooth(0.48f, 0.4f, d1) * BL.Smooth(0.3f, 0.5f, nz.Fbm(a * 7, b * 7, 2));
                    float dot = (id & 3) == 0 ? BL.Smooth(0.13f, 0.07f, d1) : 0;
                    return MathF.Max(ring, dot);
                });
                if (!isBody && p.Z > z0 + 0.1f && MathF.Abs(p.X) < sp.MuzW) ink *= 0.15f;
                break;
            }
            case Pat.Spots:
            {
                float f = isBody ? 3.2f : 4.5f;
                ink = Tri(p, nl, (a, b) => { var (d1, _, _) = nz.Voronoi(a * f + 3, b * f + 9); return BL.Smooth(0.32f, 0.2f, d1 + 0.12f * nz.Fbm(a * 8, b * 8, 2)); });
                spotInk = ink;
                if (!sp.Reptile && !isBody && p.Z > z0 + sp.MuzLen * 0.45f) ink = MathF.Max(ink, 0.75f); // a hyena's dark muzzle
                break;
            }
            case Pat.Speckle:
                ink = Tri(p, nl, (a, b) => { var (d1, _, id) = nz.Voronoi(a * 9 + 1, b * 9 + 2); return (id & 1) == 0 ? BL.Smooth(0.22f, 0.1f, d1) : 0; });
                break;
            case Pat.Bands:
                if (part == FrillP)
                {
                    float r = MathF.Sqrt(p.X * p.X + (p.Y + 1) * (p.Y + 1));
                    ink = BL.Smooth(0.6f, 0.75f, MathF.Abs(MathF.Sin(r * 5 + nz.Fbm(p.X * 2, p.Y * 2, 2) * 3)));
                }
                else
                {
                    float t = (p.Z * 2.2f + 1.5f * nz.Fbm(p.X * 1.5f, p.Z * 1.5f, 3));
                    ink = BL.Smooth(0.55f, 0.8f, MathF.Sin(t * MathF.PI)) * BL.Smooth(sp.MuzDrop, -0.2f, p.Y) * 0.85f;
                }
                break;
            case Pat.Patches:
            {
                float f1 = nz.Fbm(p.X * 1.4f + 40, p.Y * 1.4f + p.Z * 0.9f, 3);
                ink = BL.Smooth(0.52f, 0.58f, f1);
                if (c.L2 >= 0)
                {
                    float f2 = nz.Fbm(p.X * 1.6f - 20, p.Y * 1.6f - p.Z, 3);
                    float m2 = BL.Smooth(0.55f, 0.6f, f2) * (1 - ink);
                    L += (c.L2 - L) * m2; Y += (c.Y2 - Y) * m2; P += (c.P2 - P) * m2;
                }
                break;
            }
            case Pat.Saddle:
                ink = BL.Smooth(-0.1f, -0.55f, p.Y) * (1 - BL.Smooth(z0, zt, p.Z) * 0.6f) * 0.75f;
                if (part == EarP) ink = 0.8f;
                break;
            case Pat.Mask:
                if (part == EarP) ink = BL.Smooth(-0.2f, 0.4f, -nl.Z) * 0.9f + BL.Smooth(sp.EarY - 0.3f, sp.EarY - 0.55f, p.Y) * 0.6f;
                if (!isBody && part == CoatP)
                {
                    // Dark at the root of the whiskers.
                    float wx = (MathF.Abs(p.X) - sp.MuzW * 0.55f) / 0.12f, wy = (p.Y - sp.MuzDrop) / 0.1f;
                    ink = MathF.Max(ink, MathF.Exp(-(wx * wx + wy * wy)) * BL.Smooth(z0, zt, p.Z) * 0.8f);
                }
                break;
        }
        ink = Math.Clamp(ink, 0, 1); LastInk = spotInk >= 0 ? spotInk : ink;
        L += (c.KL - L) * ink; Y += (c.KY - Y) * ink; P += (c.KP - P) * ink;

        // The inside of an ear.
        if (part == EarP && nl.Z > 0.2f && sp.Ears != EarK.Flop)
        {
            float k = BL.Smooth(0.2f, 0.6f, nl.Z) * 0.7f;
            L += (0.55f - L) * k; P += (0.45f - P) * k; Y *= 1 - k;
        }
        if (grizzled && !isBody && p.Z > z0 - 0.1f)
        {
            float k = BL.Smooth(z0 - 0.1f, zt - 0.2f, p.Z) * 0.65f * BL.Smooth(0.3f, 0.6f, nz.Fbm(p.X * 12, p.Y * 12, 2));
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
    static (float x, float y)[] ScarPath(BR r, Sp sp)
    {
        int sd = r.Chance(0.5f) ? 1 : -1;
        float x0 = sd * r.R(0.05f, 0.25f), y0 = sp.EyeY - r.R(0.25f, 0.45f);
        float x1 = sd * r.R(0.45f, 0.8f), y1 = sp.EyeY + r.R(0.15f, 0.45f);
        return BL.Quad((x0, y0), ((x0 + x1) / 2 + sd * 0.05f, (y0 + y1) / 2), (x1, y1), 8);
    }
}
