#nullable disable
// Distance primitives and value noise: a line-for-line port of sculpt.py's helpers, one point at a time.
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Cathedral.Game.PortraitArt;

static class Sdf
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 V(float x, float y, float z) => new(x, y, z);

    // ---------------------------------------------------------------- noise
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static float Hash(float ix, float iy, float iz)
    {
        float h = MathF.Sin(ix * 127.1f + iy * 311.7f + iz * 74.7f) * 43758.5453f;
        return h - MathF.Floor(h);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static float IHash(int ix, int iy, int iz)
    {
        uint h = unchecked((uint)ix * 0x8DA6B343u ^ (uint)iy * 0xD8163841u ^ (uint)iz * 0xCB1AB31Fu);
        h ^= h >> 16; h *= 0x7FEB352Du; h ^= h >> 15; h *= 0x846CA68Bu; h ^= h >> 16;
        return h * (1f / 4294967296f);
    }

    static float VNoiseFast(Vector3 p)
    {
        float fx0 = MathF.Floor(p.X), fy0 = MathF.Floor(p.Y), fz0 = MathF.Floor(p.Z);
        int ix = (int)fx0, iy = (int)fy0, iz = (int)fz0;
        float fx = p.X - fx0, fy = p.Y - fy0, fz = p.Z - fz0;
        float ux = fx * fx * (3 - 2 * fx), uy = fy * fy * (3 - 2 * fy), uz = fz * fz * (3 - 2 * fz);
        float c000 = IHash(ix, iy, iz), c100 = IHash(ix + 1, iy, iz);
        float c010 = IHash(ix, iy + 1, iz), c110 = IHash(ix + 1, iy + 1, iz);
        float c001 = IHash(ix, iy, iz + 1), c101 = IHash(ix + 1, iy, iz + 1);
        float c011 = IHash(ix, iy + 1, iz + 1), c111 = IHash(ix + 1, iy + 1, iz + 1);
        float x00 = c000 + (c100 - c000) * ux, x10 = c010 + (c110 - c010) * ux;
        float x01 = c001 + (c101 - c001) * ux, x11 = c011 + (c111 - c011) * ux;
        float y0 = x00 + (x10 - x00) * uy, y1 = x01 + (x11 - x01) * uy;
        return (y0 + (y1 - y0) * uz) * 2 - 1;
    }

    public static float VNoise(Vector3 p)
    {
        if (Opt.FastHash) return VNoiseFast(p);
        float ix = MathF.Floor(p.X), iy = MathF.Floor(p.Y), iz = MathF.Floor(p.Z);
        float fx = p.X - ix, fy = p.Y - iy, fz = p.Z - iz;
        float ux = fx * fx * (3 - 2 * fx), uy = fy * fy * (3 - 2 * fy), uz = fz * fz * (3 - 2 * fz);
        float c000 = Hash(ix, iy, iz), c100 = Hash(ix + 1, iy, iz);
        float c010 = Hash(ix, iy + 1, iz), c110 = Hash(ix + 1, iy + 1, iz);
        float c001 = Hash(ix, iy, iz + 1), c101 = Hash(ix + 1, iy, iz + 1);
        float c011 = Hash(ix, iy + 1, iz + 1), c111 = Hash(ix + 1, iy + 1, iz + 1);
        float x00 = c000 + (c100 - c000) * ux, x10 = c010 + (c110 - c010) * ux;
        float x01 = c001 + (c101 - c001) * ux, x11 = c011 + (c111 - c011) * ux;
        float y0 = x00 + (x10 - x00) * uy, y1 = x01 + (x11 - x01) * uy;
        return (y0 + (y1 - y0) * uz) * 2 - 1;
    }

    public static float Fbm(Vector3 p, int oct = 3)
    {
        float s = 0, a = 0.5f; var q = p;
        for (int i = 0; i < oct; i++) { s += a * VNoise(q); q = q * 2.03f + new Vector3(17.1f); a *= 0.5f; }
        return s;
    }

    // ---------------------------------------------------------------- primitives
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Ellipsoid(Vector3 p, Vector3 c, Vector3 r)
    {
        var q = (p - c) / r;
        float k0 = q.Length(), k1 = (q / r).Length();
        return k0 * (k0 - 1) / MathF.Max(k1, 1e-6f);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Sphere(Vector3 p, Vector3 c, float r) => (p - c).Length() - r;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Capsule(Vector3 p, Vector3 a, Vector3 b, float r)
    {
        var pa = p - a; var ba = b - a;
        float h = Clamp(Vector3.Dot(pa, ba) / Vector3.Dot(ba, ba), 0, 1);
        return (pa - h * ba).Length() - r;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ConeCapsule(Vector3 p, Vector3 a, Vector3 b, float ra, float rb)
    {
        var pa = p - a; var ba = b - a;
        float h = Clamp(Vector3.Dot(pa, ba) / Vector3.Dot(ba, ba), 0, 1);
        return (pa - h * ba).Length() - (ra + (rb - ra) * h);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Smin(float a, float b, float k)
    {
        float h = Clamp(0.5f + 0.5f * (b - a) / k, 0, 1);
        return b + (a - b) * h - k * h * (1 - h);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Smax(float a, float b, float k) => -Smin(-a, -b, k);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Bump(Vector3 p, Vector3 c, Vector3 r)
    {
        var q = (p - c) / r;
        return MathF.Exp(-Vector3.Dot(q, q));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Box(Vector3 p, Vector3 c, Vector3 b, float r = 0)
    {
        var q = Vector3.Abs(p - c) - b;
        return Vector3.Max(q, Vector3.Zero).Length() + MathF.Min(MathF.Max(q.X, MathF.Max(q.Y, q.Z)), 0) - r;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 Local(Vector3 p, Vector3 o, Vector3 X, Vector3 Y, Vector3 Z)
    {
        var q = p - o;
        return new(Vector3.Dot(q, X), Vector3.Dot(q, Y), Vector3.Dot(q, Z));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Ridge(float x) => 1 - MathF.Abs(x);

    /// <summary>Distance in the picture plane (x, y) from p to the segment a-b.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Seg2(Vector3 p, Vector3 a, Vector3 b)
    {
        float pax = p.X - a.X, pay = p.Y - a.Y, bax = b.X - a.X, bay = b.Y - a.Y;
        float h = Clamp((pax * bax + pay * bay) / (bax * bax + bay * bay), 0, 1);
        float dx = pax - h * bax, dy = pay - h * bay;
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Sq(float x) => x * x;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 Nrm(Vector3 v) => v / v.Length();
}
