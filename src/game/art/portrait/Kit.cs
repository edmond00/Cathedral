#nullable disable
// The accessories: pieces a sitter wears or holds, each a distance of its own with its matter, its frame (head or body)
// and a sphere that holds it. Built once the sitter's body is known, since a band or a trim lies on the robe.
using System.Numerics;
using static Cathedral.Game.PortraitArt.Sdf;
using Sign = Cathedral.Game.AreaArt.Sign;

namespace Cathedral.Game.PortraitArt;

static class Kit
{
    static Prop Piece(string name, Mat m, Vector3 c, float r, Func<Vector3, float> d, bool head = false, float alb = 0.4f) =>
        new() { Name = name, M = m, Bc = c, Br = r, D = d, InHead = head, Alb = alb };

    /// <summary>Where a ray along -z from (x, y) meets the robe's body, and its normal there.</summary>
    public static (Vector3 at, Vector3 n) OnTorso(Bust b, float x, float y)
    {
        var p = V(x, y, 2.5f);
        for (int k = 0; k < 80; k++) { float d = b.Torso(p); if (d < 0.002f) break; p.Z -= d; }
        const float e = 0.004f;
        var g = new Vector3(b.Torso(p + V(e, 0, 0)) - b.Torso(p - V(e, 0, 0)), b.Torso(p + V(0, e, 0)) - b.Torso(p - V(0, e, 0)), b.Torso(p + V(0, 0, e)) - b.Torso(p - V(0, 0, e)));
        return (p, Nrm(g));
    }

    static float Fur(Vector3 q, float sd, float ang) =>
        0.055f * Ridge(VNoise(V(ang * 16, q.Y * 8, sd))) + 0.03f * VNoise(q * 21 + new Vector3(sd)) + 0.02f * Ridge(VNoise(q * V(40, 14, 40)));

    // ---------------------------------------------------------------- collars and trims
    /// <summary>A short cape of fur lying on the shoulders and the top of the chest, the neck coming through it.</summary>
    public static Prop FurMantle(Bust b, float sd, float big)
    {
        float th = 0.1f + 0.07f * big, low = -2.45f - 0.35f * big;
        return Piece("fur mantle", Mat.Fur, V(0, -2.0f, -0.2f), b.Sw + 0.9f, q =>
        {
            float t = b.Torso(q);
            float shell = MathF.Abs(t - th * 0.4f) - th;
            float edge = low + 0.25f * Sq(q.X / b.Sw) + 0.1f * VNoise(V(q.X * 7, 0, sd));
            float neck = 0.5f - MathF.Sqrt(q.X * q.X + Sq(q.Z + 0.22f));
            float d = Smax(shell, MathF.Max(edge - q.Y, neck), 0.05f);
            float arms = 9;
            foreach (var (sx, E, W) in b.Arms) arms = MathF.Min(arms, ConeCapsule(q, E, W, 0.36f, 0.44f));
            foreach (var H in b.Hands) arms = MathF.Min(arms, (q - H.Bc).Length() - H.Br);
            d = Smax(d, 0.06f - arms, 0.05f);
            return (d - Fur(q, sd, MathF.Atan2(q.X, q.Z + 0.22f))) * 0.75f;
        });
    }

    /// <summary>A stiff standing collar, open at the throat, its edge in metal.</summary>
    public static IEnumerable<Prop> HighCollar(Bust b, float h, bool goldEdge)
    {
        const float ax = 0.66f, az = 0.62f, zc = -0.24f;
        float Top(Vector3 q) => -1.62f + h - 0.3f * Clamp((q.Z - zc) / az, 0, 1);
        float Shell(Vector3 q, float th)
        {
            float rx = q.X / ax, rz = (q.Z - zc) / az, r = MathF.Sqrt(rx * rx + rz * rz);
            float d = MathF.Abs((r - 1) * 0.62f) - th;
            float open = Clamp((q.Z - 0.1f) / 0.2f, 0, 1) * (0.2f - MathF.Abs(q.X) + 0.25f * (q.Y - (-1.9f)));
            return MathF.Max(d, open);
        }
        yield return Piece("high collar", Mat.Cloth, V(0, -1.6f, zc), 1.15f, q =>
            Smax(Shell(q, 0.05f), MathF.Max(q.Y - Top(q), -2.05f - q.Y), 0.03f));
        yield return Piece("collar edge", Mat.Metal, V(0, -1.6f + h * 0.5f, zc), 1.0f, q =>
            Smax(Shell(q, 0.07f), MathF.Abs(q.Y - Top(q) + 0.02f) - 0.035f, 0.01f), alb: goldEdge ? -1 : -2);
    }

    /// <summary>A band down the front of the robe (an orphrey), or a pallium's Y: embroidered, in metal thread.</summary>
    public static Prop Band(Bust b, bool yoke, float w)
    {
        var top = V(0, -1.75f, 0); var fork = V(0, -2.75f, 0); var bot = V(0, -6.5f, 0);
        var l = V(-0.85f, -1.75f, 0); var r = V(0.85f, -1.75f, 0);
        return Piece(yoke ? "pallium" : "orphrey", Mat.Metal, V(0, -3.6f, 0.2f), 3.2f, q =>
        {
            float t = b.Torso(q);
            float shell = MathF.Abs(t) - 0.035f;
            float line = yoke ? MathF.Min(MathF.Min(Seg2(q, l, fork), Seg2(q, r, fork)), Seg2(q, fork, bot)) : Seg2(q, top, bot);
            float band = Smax(shell, line - w, 0.01f);
            band = Smax(band, -q.Z - 0.05f, 0.02f);
            // the stitched knots: raised every so often along it
            float s = MathF.Abs(MathF.Sin(q.Y * 7.5f)), c = MathF.Exp(-Sq(line / (w * 0.35f)));
            return band - 0.014f * MathF.Pow(s, 10) - 0.01f * c;
        });
    }

    /// <summary>A cloak open at the front, its edges trimmed in fur and held by a round brooch.</summary>
    public static IEnumerable<Prop> Cloak(Bust b, float sd, bool gold)
    {
        var ln = new[] { V(-0.62f, -1.62f, 0), V(-0.17f, -2.15f, 0), V(-0.32f, -6.5f, 0) };
        var rn = new[] { V(0.62f, -1.62f, 0), V(0.17f, -2.15f, 0), V(0.32f, -6.5f, 0) };
        yield return Piece("cloak trim", Mat.Fur, V(0, -3.6f, 0.2f), 3.2f, q =>
        {
            float t = b.Torso(q);
            float line = MathF.Min(MathF.Min(Seg2(q, ln[0], ln[1]), Seg2(q, ln[1], ln[2])), MathF.Min(Seg2(q, rn[0], rn[1]), Seg2(q, rn[1], rn[2])));
            float d = Smax(MathF.Abs(t) - 0.08f, line - 0.12f, 0.04f);
            d = Smax(d, -q.Z + 0.05f, 0.03f);
            return (d - Fur(q, sd, q.X * 3)) * 0.8f;
        });
        var (at, n) = OnTorso(b, 0, -2.15f);
        var (X, Y, Z) = Gen.Axes(V(0, 1, 0), V(1, 0, 0), n);
        var c = at + n * 0.09f;
        yield return Piece("brooch", Mat.Metal, c, 0.4f, q =>
        {
            var l = Local(q, c, X, Y, Z);
            float rr = MathF.Sqrt(l.X * l.X + l.Y * l.Y);
            float disc = MathF.Max(rr - 0.2f, MathF.Abs(l.Z) - 0.035f);
            float ring = MathF.Sqrt(Sq(rr - 0.17f) + Sq(l.Z - 0.035f)) - 0.035f;
            float boss = Sphere(l, V(0, 0, 0.03f), 0.075f);
            float studs = 9;
            for (int k = 0; k < 6; k++) { float a = k * MathF.PI / 3; studs = MathF.Min(studs, Sphere(l, V(0.105f * MathF.Cos(a), 0.105f * MathF.Sin(a), 0.035f), 0.025f)); }
            return MathF.Min(MathF.Min(disc, ring), MathF.Min(boss, studs));
        }, alb: gold ? -1 : -2);
    }

    // ---------------------------------------------------------------- the face
    /// <summary>A leather patch over one eye, its strap round the skull.</summary>
    public static IEnumerable<Prop> EyePatch(Bust b, int sx)
    {
        int i = sx < 0 ? 0 : 1;
        var c = V(sx * b.EyeSep, b.EyeY + b.EyeDy[i] + 0.02f, b.Ez + 0.05f);
        yield return Piece("eye patch", Mat.Prop, c, 0.3f, p =>
        {
            float shell = Smax(Ellipsoid(p, c - V(0, 0, 0.1f), V(0.17f, 0.135f, 0.16f)), -(p.Z - (c.Z - 0.02f)), 0.02f);
            return shell;
        }, head: true, alb: 0.14f);
        var A = c; var B = V(-sx * 0.86f, 0.55f, -0.1f); var C = V(sx * 0.82f, -0.02f, -0.35f);
        var n = Nrm(Vector3.Cross(B - A, C - A));
        yield return Piece("patch strap", Mat.Prop, V(0, 0.25f, -0.08f), 1.25f, p =>
        {
            float skull = MathF.Abs(Ellipsoid(p, V(0, 0.25f, -0.08f), V(b.SkullW + 0.04f, 0.94f, 0.96f))) - 0.018f;
            return Smax(skull, MathF.Abs(Vector3.Dot(p - A, n)) - 0.03f, 0.01f);
        }, head: true, alb: 0.14f);
    }

    // ---------------------------------------------------------------- on the head (the head's frame)
    static float SkullShell(Bust b, Vector3 p, float grow) => Ellipsoid(p, V(0, 0.25f, -0.08f), V(b.SkullW + grow, 0.9f + grow, 0.92f + grow));

    /// <summary>A bishop's mitre: two stiff plates rising to a point, hemmed in metal, the sign of the faith on the front one.</summary>
    public static IEnumerable<Prop> Mitre(Bust b, float h)
    {
        var sign = Sign.Worn(SignSeed(b));
        float y0 = 0.5f, W = b.SkullW * 0.86f + 0.04f, D = 0.98f;
        float Body(Vector3 p)
        {
            float t = Clamp((p.Y - y0) / h, 0, 1);
            float w = W * (t < 0.5f ? 1 + 0.12f * t : 1.06f * (1 - (t - 0.5f) / 0.5f)) + 0.01f;
            float dz = D * (1 - 0.55f * t) + 0.01f;
            float zc = p.Z + 0.08f;
            float e = (MathF.Sqrt(Sq(p.X / w) + Sq(zc / dz)) - 1) * MathF.Min(w, dz);
            float d = MathF.Max(e, MathF.Max(y0 - p.Y, p.Y - (y0 + h)));
            // the cleft between the plates, from halfway up
            d = Smax(d, -MathF.Max(MathF.Abs(zc) - 0.05f, y0 + 0.5f * h - p.Y), 0.03f);
            return d;
        }
        yield return Piece("mitre", Mat.Prop, V(0, y0 + h * 0.5f, -0.08f), h * 0.5f + 1.1f, Body, head: true, alb: 0.62f);
        yield return Piece("mitre bands", Mat.Metal, V(0, y0 + h * 0.5f, -0.08f), h * 0.5f + 1.15f, p =>
        {
            float sh = MathF.Abs(Body(p)) - 0.03f;
            float band = MathF.Min(MathF.Abs(p.Y - y0 - 0.08f) - 0.08f, p.Z > 0 ? SignAt(sign, p.X, p.Y - y0 - 0.5f * h, 0.27f) : 9f);
            return Smax(sh, band, 0.01f) - 0.008f * MathF.Pow(MathF.Abs(MathF.Sin(p.X * 30) * MathF.Sin(p.Y * 30)), 4);
        }, head: true);
    }

    /// <summary>A hood of mail, tight round the face and falling on the shoulders.</summary>
    public static Prop Coif(Bust b, out Func<Vector3, float> keepHair)
    {
        float sw = b.SkullW;
        keepHair = p => Ellipsoid(p, V(0, 0.28f, -0.06f), V(sw + 0.05f, 0.95f, 0.95f));
        return Piece("coif", Mat.Metal, V(0, -0.4f, -0.2f), 2.3f, p =>
        {
            float outer = Ellipsoid(p, V(0, 0.3f, -0.1f), V(sw + 0.13f, 0.99f, 1.0f));
            outer = Smin(outer, Ellipsoid(p, V(0, -1.25f, -0.38f), V(1.3f, 1.1f, 0.9f)), 0.35f);
            float cav = Ellipsoid(p, V(0, 0.28f, -0.06f), V(sw + 0.06f, 0.95f, 0.94f));
            cav = Smin(cav, Ellipsoid(p, V(0, -1.0f, -0.1f), V(0.7f, 0.9f, 0.8f)), 0.2f);
            float d = Smax(outer, -cav, 0.03f);
            float rr = MathF.Sqrt(Sq(p.X / 0.52f) + Sq((p.Y + 0.33f) / 0.76f));
            d = Smax(d, -MathF.Max(rr - 1, 0.15f - p.Z), 0.04f);
            // the rings
            float a = MathF.Atan2(p.X, p.Z + 0.1f), row = MathF.Floor(p.Y * 16);
            float ring = MathF.Abs(MathF.Sin(a * 26 + row * 1.5708f)) * MathF.Abs(MathF.Sin(p.Y * 16 * MathF.PI));
            return d - 0.014f * ring;
        }, head: true);
    }

    /// <summary>A wimple: linen wrapped round the throat and the chin and up the cheeks, the face framed by it;
    /// a veil goes over it. All the hair is under it.</summary>
    public static List<Prop> Wimple(Bust b, float sd)
    {
        float sw = b.SkullW, chin = -0.78f * b.FaceLen;
        b.HairKeep = p => Ellipsoid(p, V(0, 0.3f, -0.1f), V(sw - 0.05f, 0.85f, 0.85f));
        var wimple = Piece("wimple", Mat.Cloth, V(0, -0.6f, -0.1f), 2.2f, p =>
        {
            float outer = Ellipsoid(p, V(0, 0.15f, -0.08f), V(sw + 0.11f, 1.1f, 1.0f));
            outer = Smin(outer, Ellipsoid(p, V(0, -1.2f, -0.3f), V(0.95f, 1.0f, 0.85f)), 0.35f);
            float cav = Ellipsoid(p, V(0, 0.22f, -0.04f), V(sw + 0.04f, 1.02f, 0.93f));
            cav = Smin(cav, Ellipsoid(p, V(0, -1.0f, -0.1f), V(0.6f, 0.9f, 0.72f)), 0.2f);
            float d = Smax(outer, -cav, 0.03f);
            // the face's opening: brow to under the lip, the chin covered
            float rr = MathF.Sqrt(Sq(p.X / 0.5f) + Sq((p.Y + 0.02f) / (0.5f - 0.5f * (chin + 0.78f))));
            d = Smax(d, -MathF.Max(rr - 1, 0.12f - p.Z), 0.04f);
            if (p.Z > 0.15f) d -= 0.016f * MathF.Exp(-Sq((rr - 1.04f) / 0.05f));
            // soft folds under the chin, running round the throat
            float ang = MathF.Atan2(p.X, p.Z + 0.2f);
            return d - 0.022f * Clamp(-p.Y - 0.3f, 0, 1) * MathF.Abs(MathF.Sin(ang * 5 + p.Y * 3 + sd));
        }, head: true);
        return new List<Prop> { wimple, Piece("veil", Mat.Cloth, V(0, -0.4f, -0.3f), 2.4f, b.VeilD, head: true) };
    }

    /// <summary>A barbette and its fillet: a linen band under the chin and over the head, and a stiff round cap
    /// standing on the crown. The hair shows at the back and the sides (often in a crespine).</summary>
    public static IEnumerable<Prop> Barbette(Bust b, float h, float sd)
    {
        float sw = b.SkullW, low = -0.83f * b.FaceLen - 0.06f, top = 1.08f, yc = (top + low) / 2, ry = (top - low) / 2, rx = sw + 0.05f;
        yield return Piece("barbette", Mat.Cloth, V(0, yc, 0.05f), MathF.Max(rx, ry) + 0.3f, p =>
        {
            float zc = 0.12f + 0.12f * Clamp(-p.Y, 0, 1);                      // the band leans forward under the jaw
            float r = MathF.Sqrt(Sq(p.X / rx) + Sq((p.Y - yc) / ry));
            float ring = (r - 1) * MathF.Min(rx, ry);
            return Smax(MathF.Abs(ring) - 0.035f, MathF.Abs(p.Z - zc) - 0.15f, 0.02f);
        }, head: true);
        float R = sw * 0.9f + 0.05f, y0 = 0.68f, y1 = 0.68f + h;
        yield return Piece("fillet", Mat.Cloth, V(0, (y0 + y1) / 2, -0.1f), R + h, p =>
        {
            float rad = MathF.Sqrt(p.X * p.X + Sq(p.Z + 0.1f));
            float wall = Smax(MathF.Abs(rad - R) - 0.04f, MathF.Max(y0 - p.Y, p.Y - y1), 0.02f);
            float cap = Smax(rad - R, MathF.Abs(p.Y - y1 + 0.03f) - 0.03f, 0.02f);
            float ang = MathF.Atan2(p.X, p.Z + 0.1f);
            return MathF.Min(wall, cap) - 0.012f * MathF.Pow(MathF.Abs(MathF.Sin(ang * 14 + sd)), 6);   // fluted
        }, head: true);
    }

    /// <summary>A crespine: the hair gathered in two nets of metal thread over the ears, a band over the head joining them.</summary>
    public static IEnumerable<Prop> Crespine(Bust b)
    {
        float sw = b.SkullW;
        for (int sx = -1; sx <= 1; sx += 2)
        {
            var c = V(sx * (sw - 0.02f), b.EarY - 0.02f, -0.12f);
            int s = sx;
            yield return Piece("crespine net", Mat.Metal, c, 0.42f, p =>
            {
                var q = p - c;
                float d = Ellipsoid(q, V(0, 0, 0), V(0.22f, 0.3f, 0.3f));
                float u = q.Y * 34, v = q.Z * 34;
                float mesh = MathF.Abs(MathF.Sin(u + v)) * MathF.Abs(MathF.Sin(u - v));        // a lozenge lattice
                return d - 0.018f * (1 - MathF.Pow(mesh, 0.35f));
            }, head: true);
        }
        float yc = b.EarY + 0.5f;
        yield return Piece("crespine band", Mat.Metal, V(0, yc + 0.4f, -0.12f), sw + 0.6f, p =>
        {
            float r = MathF.Sqrt(Sq(p.X / (sw + 0.07f)) + Sq((p.Y - b.EarY) / (1.27f - b.EarY)));
            return Smax(MathF.Abs((r - 1) * 0.8f) - 0.025f, MathF.Max(MathF.Abs(p.Z + 0.12f) - 0.04f, b.EarY + 0.1f - p.Y), 0.01f);
        }, head: true);
    }

    /// <summary>A small round cap on the crown.</summary>
    public static Prop Skullcap(Bust b) => Piece("skullcap", Mat.Cloth, V(0, 0.85f, -0.08f), 0.9f, p =>
        Smax(MathF.Abs(SkullShell(b, p, 0.1f)) - 0.035f, 0.68f - p.Y + 0.12f * MathF.Max(0, -p.Z - 0.3f), 0.02f), head: true);

    /// <summary>A thin band of metal round the brow, a stone at its front.</summary>
    public static IEnumerable<Prop> Circlet(Bust b, float y)
    {
        yield return Piece("circlet", Mat.Metal, V(0, y, -0.08f), b.SkullW + 1.05f, p =>
        {
            float tilt = y + 0.1f * Clamp(-p.Z, 0, 1);
            return Smax(MathF.Abs(SkullShell(b, p, 0.11f)) - 0.025f, MathF.Abs(p.Y - tilt) - 0.035f, 0.01f);
        }, head: true);
        var c = V(0, y + 0.02f, 0.96f);
        yield return Piece("circlet stone", Mat.Metal, c, 0.2f, p => Ellipsoid(p, c, V(0.07f, 0.09f, 0.05f)), head: true);
    }

    /// <summary>A crown of thorns: two twisted strands and their spines.</summary>
    public static Prop Thorns(Bust b, float y0, float sd)
    {
        float rx = b.SkullW + 0.12f, rz = 1.02f;
        const int spines = 26;
        return Piece("thorns", Mat.Prop, V(0, y0, -0.08f), rx + 0.45f, p =>
        {
            float zc = p.Z + 0.08f, a = MathF.Atan2(p.X, zc);
            float e = MathF.Sqrt(Sq(p.X / rx) + Sq(zc / rz)), rad = (e - 1) * MathF.Min(rx, rz);
            float d = 9;
            for (int k = 0; k < 2; k++)
            {
                float ph = a * 7 + k * MathF.PI + sd;
                d = MathF.Min(d, MathF.Sqrt(Sq(rad - 0.04f * MathF.Cos(ph)) + Sq(p.Y - y0 - 0.045f * MathF.Sin(ph))) - 0.028f);
            }
            // the two nearest spines
            float cell = a / (2 * MathF.PI) * spines;
            for (int j = 0; j <= 1; j++)
            {
                float ci = MathF.Floor(cell) + j, ac = (ci + 0.5f) / spines * 2 * MathF.PI;
                float hsh = MathF.Sin(ci * 12.9898f + sd) * 43758.5453f; hsh -= MathF.Floor(hsh);
                var basep = V(rx * MathF.Sin(ac), y0 + 0.03f * (hsh - 0.5f), rz * MathF.Cos(ac) - 0.08f);
                var outw = Nrm(V(MathF.Sin(ac) / rx, 0, MathF.Cos(ac) / rz));
                var dir = Nrm(outw * 0.8f + V(0, 0.5f + 0.6f * hsh, 0) + V(MathF.Cos(ac), 0, -MathF.Sin(ac)) * (hsh - 0.5f));
                d = MathF.Min(d, ConeCapsule(p, basep, basep + dir * (0.1f + 0.08f * hsh), 0.022f, 0.002f));
            }
            return d;
        }, head: true, alb: 0.3f);
    }

    /// <summary>A chaplet: a wreath of leaves worn on loose hair, a maiden's or a bride's, a reaper's at harvest. A
    /// twisted stem round the head and leaves set on it in a herringbone, tilted out.</summary>
    public static Prop Chaplet(Bust b, float y0, float sd)
    {
        float rx = b.SkullW + 0.1f, rz = 1.0f;
        const int leaves = 24;
        return Piece("chaplet", Mat.Prop, V(0, y0, -0.08f), rx + 0.4f, p =>
        {
            float zc = p.Z + 0.08f, a = MathF.Atan2(p.X, zc);
            float e = MathF.Sqrt(Sq(p.X / rx) + Sq(zc / rz)), rad = (e - 1) * MathF.Min(rx, rz);
            float d = 9;
            for (int k = 0; k < 2; k++)
            {
                float ph = a * 9 + k * MathF.PI + sd;
                d = MathF.Min(d, MathF.Sqrt(Sq(rad - 0.02f * MathF.Cos(ph)) + Sq(p.Y - y0 - 0.025f * MathF.Sin(ph))) - 0.018f);
            }
            // the three nearest leaves, each a flattened ellipsoid along the stem, tilted up and down in turn
            float cell = a / (2 * MathF.PI) * leaves;
            for (int j = -1; j <= 1; j++)
            {
                float ci = MathF.Floor(cell) + j, ac = (ci + 0.5f) / leaves * 2 * MathF.PI;
                float hsh = MathF.Sin(ci * 12.9898f + sd) * 43758.5453f; hsh -= MathF.Floor(hsh);
                int side = ((int)ci & 1) == 0 ? 1 : -1;
                var n = Nrm(V(MathF.Sin(ac) / rx, 0, MathF.Cos(ac) / rz));
                var t = Nrm(V(MathF.Cos(ac), 0, -MathF.Sin(ac)));
                var c = V(rx * MathF.Sin(ac), y0 + side * 0.045f, rz * MathF.Cos(ac) - 0.08f) + n * 0.04f;
                var q = p - c;
                float lt = Vector3.Dot(q, t), lu = q.Y, ln = Vector3.Dot(q, n);
                float tilt = side * (0.45f + 0.3f * hsh), ct = MathF.Cos(tilt), st = MathF.Sin(tilt);
                float u = ct * lt + st * lu, v = -st * lt + ct * lu;
                float leaf = Ellipsoid(V(u, v, ln - 0.01f * Sq(u / 0.1f)), Vector3.Zero, V(0.13f + 0.03f * hsh, 0.058f, 0.022f));
                d = MathF.Min(d, leaf);
            }
            return d;
        }, head: true, alb: 0.6f);
    }

    /// <summary>A pilgrim's hat: a low crown and a broad brim that falls a little at its edge.</summary>
    public static Prop BrimHat(Bust b, float brim)
    {
        float y0 = 0.4f;
        return Piece("brimmed hat", Mat.Cloth, V(0, y0 + 0.35f, -0.08f), brim + 0.6f, p =>
        {
            float zc = p.Z + 0.08f, r = MathF.Sqrt(p.X * p.X + zc * zc);
            float yb = y0 - 0.16f * Sq(Clamp((r - 0.95f) / (brim - 0.95f), 0, 1));
            float disc = MathF.Max(MathF.Abs(p.Y - yb) - 0.035f, r - brim);
            float crown = Smax(Ellipsoid(p, V(0, y0 + 0.2f, -0.08f), V(b.SkullW + 0.15f, 0.82f, 1.04f)), y0 - p.Y, 0.03f);
            return Smin(disc, crown, 0.06f);
        }, head: true);
    }

    /// <summary>A great roll of cloth wound round the head (a chaperon or a turban), its folds twisted.</summary>
    public static Prop Turban(Bust b, float big, float sd)
    {
        float y0 = 0.62f, rx = b.SkullW + 0.12f + 0.08f * big, rz = 1.0f + 0.08f * big, tr = 0.2f + 0.1f * big;
        return Piece("turban", Mat.Cloth, V(0, y0 + 0.15f, -0.08f), rx + tr + 0.3f, p =>
        {
            float zc = p.Z + 0.08f, a = MathF.Atan2(p.X, zc);
            float e = MathF.Sqrt(Sq(p.X / rx) + Sq(zc / rz)), rad = (e - 1) * MathF.Min(rx, rz);
            float ring = MathF.Sqrt(Sq(rad) + Sq((p.Y - y0) * 0.9f)) - tr;
            float top = Ellipsoid(p, V(0, y0 + 0.1f, -0.08f), V(rx * 0.9f, 0.45f + 0.15f * big, rz * 0.9f));
            float d = Smin(ring, top, 0.15f);
            float fold = MathF.Abs(MathF.Sin(a * 5 + (p.Y - y0) * 9 + sd + 1.5f * Fbm(p * 2, 2)));
            return d - 0.045f * fold;
        }, head: true);
    }

    /// <summary>A hennin: a veil framing the face and a tall cone leaning back from the crown, a band of metal at its foot.</summary>
    public static List<Prop> Hennin(Bust b, float h)
    {
        var a = V(0, 0.95f, -0.38f); var c = a + Nrm(V(0, 1, -0.5f)) * h;
        float ra = b.SkullW * 0.72f;
        b.HairKeep = p => Bust.InsideHoodCavity(p) + 0.08f;
        return new()
        {
        Piece("hennin veil", Mat.Cloth, V(0, -0.4f, -0.3f), 2.4f, b.VeilD, head: true),
        Piece("hennin", Mat.Prop, (a + c) / 2, h / 2 + 0.85f, p => ConeCapsule(p, a, c, ra, 0.012f), head: true, alb: 0.55f),
        Piece("hennin band", Mat.Metal, a, 1.0f, p =>
            Smax(MathF.Abs(ConeCapsule(p, a, c, ra, 0.012f)) - 0.03f, MathF.Abs(Vector3.Dot(p - a, Nrm(c - a)) - 0.2f) - 0.07f, 0.01f), head: true),
        };
    }

    /// <summary>Plaits falling in front of the shoulders.</summary>
    public static Prop Braids(Bust b, float len)
    {
        return Piece("braids", Mat.Hair, V(0, -1.1f, 0), 2.1f, p =>
        {
            float d = 9;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                var a = V(sx * (b.SkullW - 0.05f), b.EarY - 0.15f, -0.25f); var m = V(sx * (b.SkullW + 0.05f), -1.0f, 0.0f); var e = V(sx * 0.62f, -1.0f - len, 0.42f);
                float t1 = Clamp(Vector3.Dot(p - a, m - a) / (m - a).LengthSquared(), 0, 1), t2 = Clamp(Vector3.Dot(p - m, e - m) / (e - m).LengthSquared(), 0, 1);
                float ys = p.Y * 14;
                float r = 0.1f * (1 + 0.28f * MathF.Abs(MathF.Sin(ys + sx * 0.7f)));
                d = MathF.Min(d, MathF.Min(Capsule(p, a, m, r), Capsule(p, m, e, r * (1 - 0.35f * t2))));
            }
            return d;
        }, head: true);
    }

    // ---------------------------------------------------------------- jewels (the body's frame)
    /// <summary>The seed of the sign of the sitter's faith: the same at the throat, on the staff and on the mitre.</summary>
    static uint SignSeed(Bust b) => (uint)b.Seed * 2654435761u ^ 0x5160u;

    /// <summary>The distance to a sign <paramref name="half"/> from its middle to its edge, at (x, y) from that middle, y up.</summary>
    static float SignAt(Sign s, float x, float y, float half) => s.Sd(x / half, -y / half) * half;

    /// <summary>A chain of beads round the neck, hanging from it the sign of a faith (<see cref="Sign"/>) or a medallion.</summary>
    public static IEnumerable<Prop> Chain(Bust b, float drop, bool holy)
    {
        var sign = holy ? Sign.Worn(SignSeed(b)) : null;
        if (holy) drop *= 0.45f;                      // high on the chest: lower, the hands of nearly every pose hid it
        var l = V(-0.62f, -1.75f, 0); var bot = V(0, -1.95f - drop, 0); var r = V(0.62f, -1.75f, 0);
        yield return Piece("chain", Mat.Metal, V(0, -1.8f - drop * 0.5f, 0.2f), 1.4f + drop * 0.5f, q =>
        {
            float t = b.Torso(q);
            // a U: a parabola through the three points, by its distance in the picture
            float yc = bot.Y + (l.Y - bot.Y) * Sq(q.X / 0.62f);
            float line = MathF.Abs(q.Y - yc) / MathF.Sqrt(1 + Sq(2 * (l.Y - bot.Y) * q.X / 0.384f));
            line = MathF.Max(line, MathF.Abs(q.X) - 0.62f);
            float bead = 0.012f * MathF.Abs(MathF.Sin(q.X * 45));
            return Smax(MathF.Abs(t) - 0.035f, line - 0.035f, 0.01f) - bead;
        });
        var (at, n) = OnTorso(b, 0, bot.Y - 0.2f);
        var (X, Y, Z) = Gen.Axes(V(0, 1, 0), V(1, 0, 0), n);
        var c = at + n * 0.06f;
        yield return Piece(holy ? "sign" : "medallion", Mat.Metal, c, 0.45f, q =>
        {
            var p = Local(q, c, X, Y, Z);
            if (holy) return Smax(SignAt(sign, p.X, p.Y, 0.3f) * 0.8f, MathF.Abs(p.Z) - 0.05f, 0.01f);
            float rr = MathF.Sqrt(p.X * p.X + p.Y * p.Y);
            return MathF.Min(MathF.Max(rr - 0.16f, MathF.Abs(p.Z) - 0.03f), MathF.Sqrt(Sq(rr - 0.13f) + Sq(p.Z - 0.03f)) - 0.025f);
        });
    }

    /// <summary>A torc: a thick twisted ring round the neck, open at the throat with two knobs.</summary>
    public static Prop Torc(Bust b) => Piece("torc", Mat.Metal, V(0, -1.62f, -0.25f), 1.0f, q =>
    {
        float zc = q.Z + 0.25f, a = MathF.Atan2(q.X, zc);
        float e = MathF.Sqrt(Sq(q.X / 0.6f) + Sq(zc / 0.62f)), rad = (e - 1) * 0.6f;
        float yc = -1.62f - 0.08f * MathF.Cos(a);
        float ring = MathF.Sqrt(Sq(rad) + Sq(q.Y - yc)) - 0.055f - 0.01f * MathF.Sin(a * 30);
        ring = MathF.Max(ring, 0.25f - MathF.Abs(a));
        float knob = 9;
        for (int sx = -1; sx <= 1; sx += 2) { float ak = sx * 0.27f; knob = MathF.Min(knob, Sphere(q, V(0.6f * MathF.Sin(ak), -1.7f, 0.62f * MathF.Cos(ak) - 0.25f), 0.085f)); }
        return MathF.Min(ring, knob);
    });

    /// <summary>A ring hanging from each ear lobe.</summary>
    public static Prop Earrings(Bust b) => Piece("earrings", Mat.Metal, V(0, b.EarY - b.EarH - 0.1f, -0.14f), b.SkullW + 0.3f, p =>
    {
        float d = 9;
        for (int sx = -1; sx <= 1; sx += 2)
        {
            var c = V(sx * (b.SkullW + 0.03f), b.EarY - b.EarH - 0.1f, -0.12f);
            var q = p - c;
            d = MathF.Min(d, MathF.Sqrt(Sq(MathF.Sqrt(q.Y * q.Y + q.Z * q.Z) - 0.075f) + q.X * q.X) - 0.018f);
        }
        return d;
    }, head: true);

    // ---------------------------------------------------------------- held (the body's frame)
    /// <summary>A candle, upright, its flame a light of its own.</summary>
    public static IEnumerable<Prop> Candle(Vector3 bot, float len, float r)
    {
        var top = bot + V(0, len, 0);
        yield return Piece("candle", Mat.Prop, (bot + top) / 2, len / 2 + 0.3f, q =>
        {
            float d = MathF.Max(MathF.Sqrt(Sq(q.X - bot.X) + Sq(q.Z - bot.Z)) - r, MathF.Max(bot.Y - q.Y, q.Y - top.Y));
            // drips down its side, a hollow at the top
            float a = MathF.Atan2(q.X - bot.X, q.Z - bot.Z);
            d -= 0.018f * MathF.Max(0, MathF.Sin(a * 5 + 1)) * Clamp((q.Y - top.Y + 0.6f) / 0.6f, 0, 1);
            return Smax(d, -Sphere(q, top + V(0, 0.04f, 0), r * 0.7f), 0.02f);
        }, alb: 0.72f);
        var f = top + V(0, 0.17f, 0);
        yield return Piece("flame", Mat.Glow, f, 0.3f, q =>
        {
            var l = q - f;
            float k = Clamp((l.Y + 0.12f) / 0.3f, 0, 1);
            return Ellipsoid(l, V(0, -0.02f, 0), V(0.075f * (1 - 0.7f * k * k), 0.15f, 0.075f * (1 - 0.7f * k * k)));
        });
    }

    /// <summary>A chalice: an open bowl on a knotted stem and a broad foot, all of metal.</summary>
    public static Prop Chalice(Vector3 c, float s) => Piece("chalice", Mat.Metal, c - V(0, 0.3f * s, 0), 0.75f * s, q =>
    {
        var l = (q - c) / s;
        float bowl = Smax(MathF.Abs(Ellipsoid(l, Vector3.Zero, V(0.3f, 0.26f, 0.3f))) - 0.025f, l.Y - 0.05f, 0.01f);
        float stem = ConeCapsule(l, V(0, -0.22f, 0), V(0, -0.62f, 0), 0.05f, 0.04f);
        float knop = Ellipsoid(l, V(0, -0.4f, 0), V(0.09f, 0.06f, 0.09f));
        float foot = Smax(ConeCapsule(l, V(0, -0.62f, 0), V(0, -0.72f, 0), 0.05f, 0.24f), -0.74f - l.Y, 0.01f);
        return MathF.Min(MathF.Min(Smin(bowl, stem, 0.04f), knop), Smin(stem, foot, 0.05f)) * s;
    });

    /// <summary>A key held upright: its bow a ring, its bit a toothed plate.</summary>
    public static Prop Key(Vector3 c, float s) => Piece("key", Mat.Metal, c, 0.8f * s, q =>
    {
        var l = (q - c) / s;
        float shaft = Capsule(l, V(0, -0.55f, 0), V(0, 0.32f, 0), 0.04f);
        float bow = MathF.Sqrt(Sq(MathF.Sqrt(l.X * l.X + Sq(l.Y - 0.47f)) - 0.15f) + l.Z * l.Z) - 0.04f;
        float bit = Box(l, V(0.1f, -0.45f, 0), V(0.1f, 0.1f, 0.025f), 0.01f);
        bit = Smax(bit, -Box(l, V(0.14f, -0.45f, 0), V(0.03f, 0.04f, 0.05f)), 0.005f);
        return MathF.Min(MathF.Min(shaft, bow), bit) * s;
    });

    /// <summary>A staff: a long pole, and at its head a crozier's crook, a knob or the sign of a faith.</summary>
    public static IEnumerable<Prop> Staff(Bust b, Vector3 foot, float topY, string head, float r)
    {
        var top = V(foot.X, topY, foot.Z);
        yield return Piece("staff", Mat.Prop, (foot + top) / 2, (topY - foot.Y) / 2 + 0.3f,
            q => Capsule(q, foot, top, r) - 0.006f * MathF.Abs(MathF.Sin(q.Y * 40)), alb: 0.32f);
        switch (head)
        {
            case "crook":
                yield return Piece("crook", Mat.Metal, top + V(0.2f, 0.35f, 0), 0.75f, q =>
                {
                    var l = q - (top + V(0.25f, 0.3f, 0));
                    float a = MathF.Atan2(l.Y, l.X);                                           // the volute: open below on the inner side
                    float ring = MathF.Sqrt(Sq(MathF.Sqrt(l.X * l.X + l.Y * l.Y) - 0.25f) + l.Z * l.Z) - r * 0.9f;
                    ring = MathF.Max(ring, -MathF.Min(a + 1.2f, 2.6f - MathF.Abs(a - 0.2f)) * 0.1f);
                    float rise = Capsule(q, top, top + V(0, 0.3f, 0), r * 1.1f);
                    float knop = Ellipsoid(q, top - V(0, 0.05f, 0), V(r * 2.2f, r * 1.6f, r * 2.2f));
                    return MathF.Min(MathF.Min(ring, rise), knop);
                });
                break;
            case "sign":
            {
                var sign = Sign.Worn(SignSeed(b));
                var c = top + V(0, 0.5f * sign.Low - 0.02f, 0);
                yield return Piece("staff sign", Mat.Metal, c, 0.8f, q =>
                {
                    float d = Smax(SignAt(sign, q.X - c.X, q.Y - c.Y, 0.5f) * 0.8f, MathF.Abs(q.Z - c.Z) - 0.05f, 0.01f);
                    return MathF.Min(d, Ellipsoid(q, top, V(r * 1.8f, r * 1.4f, r * 1.8f)));
                });
                break;
            }
            case "spear":
                yield return Piece("spear head", Mat.Metal, top + V(0, 0.45f, 0), 0.75f, q =>
                {
                    var l = q - top; float t = Clamp((l.Y - 0.1f) / 0.85f, 0, 1);
                    float w = 0.17f * MathF.Sin(MathF.Min(1, t * 1.25f + 0.08f) * MathF.PI) * (1 - 0.25f * t);
                    float leaf = MathF.Max(MathF.Max(MathF.Abs(l.X) - w, MathF.Abs(l.Z) - 0.03f * (1 - t) - 0.006f), MathF.Max(0.1f - l.Y, l.Y - 0.95f));
                    float socket = ConeCapsule(q, top - V(0, 0.2f, 0), top + V(0, 0.15f, 0), r * 1.4f, r * 1.1f);
                    return MathF.Min(leaf, socket);
                });
                break;
            default:
                yield return Piece("staff knob", Mat.Metal, top, 0.3f, q => Ellipsoid(q, top + V(0, 0.04f, 0), V(r * 2, r * 2.4f, r * 2)));
                break;
        }
    }

    /// <summary>A rolled scroll held across the body, its two ends thicker.</summary>
    public static Prop Scroll(Vector3 c, float half) => Piece("scroll", Mat.Prop, c, half + 0.3f, q =>
    {
        float d = Capsule(q, c - V(half, 0, 0), c + V(half, 0, 0), 0.085f);
        for (int sx = -1; sx <= 1; sx += 2) d = MathF.Min(d, Capsule(q, c + V(sx * (half - 0.08f), 0, 0), c + V(sx * (half + 0.06f), 0, 0), 0.11f));
        return d - 0.008f * MathF.Abs(MathF.Sin(MathF.Atan2(q.Y - c.Y, q.Z - c.Z) * 6));
    }, alb: 0.66f);

    // ---------------------------------------------------------------- the round of roles: what the common sort wear and hold
    /// <summary>A kerchief: a square of linen over the head and down the sides of the face, the face showing in its
    /// opening, knotted under the chin with the two ends hanging. No hair shows but what falls below it behind.</summary>
    public static IEnumerable<Prop> Kerchief(Bust b, float sd)
    {
        float sw = b.SkullW;
        var oc = V(0, 0.12f, -0.12f); var orr = V(sw + 0.17f, 1.14f, 1.1f);
        b.HairKeep = p => MathF.Min(Ellipsoid(p, oc, orr - V(0.05f, 0.05f, 0.05f)), p.Y + 0.95f);
        yield return Piece("kerchief", Mat.Cloth, V(0, -0.1f, -0.12f), 1.9f, p =>
        {
            float shell = MathF.Abs(Ellipsoid(p, oc, orr)) - 0.04f;
            float rr = MathF.Sqrt(Sq(p.X / 0.6f) + Sq((p.Y + 0.25f) / 0.86f));
            float d = Smax(shell, -MathF.Max(rr - 1, 0.2f - p.Z), 0.05f);                 // the face's opening
            d = Smax(d, -1.02f - p.Y + 0.15f * Clamp(-p.Z, 0, 1), 0.04f);                  // its hem, lower behind
            float folds = 0.014f * MathF.Sin(MathF.Atan2(p.X, p.Z) * 7 + sd + 2.5f * p.Y);
            return d + folds;
        }, head: true);
        var k = V(0, -1.12f, 0.42f);
        yield return Piece("kerchief knot", Mat.Cloth, k + V(0, -0.25f, 0), 0.75f, p =>
        {
            float knot = Ellipsoid(p, k, V(0.15f, 0.11f, 0.11f));
            float ends = MathF.Min(ConeCapsule(p, k, k + V(-0.22f, -0.42f, 0.08f), 0.09f, 0.035f), ConeCapsule(p, k, k + V(0.2f, -0.45f, 0.05f), 0.09f, 0.035f));
            float ties = MathF.Min(Capsule(p, k, V(-sw * 0.62f, -0.85f, 0.15f), 0.05f), Capsule(p, k, V(sw * 0.62f, -0.85f, 0.15f), 0.05f));
            return Smin(Smin(knot, ends, 0.04f), ties, 0.04f);
        }, head: true);
    }

    /// <summary>A kettle hat: an iron cap with a broad brim turned down all round, a ridge over the crown.</summary>
    public static Prop Kettle(Bust b, float brim)
    {
        float y0 = 0.42f;
        b.HairKeep = p => MathF.Min(p.Y - y0, Ellipsoid(p, V(0, y0 + 0.05f, -0.08f), V(b.SkullW + 0.1f, 0.96f, 0.96f)));      // no hair through the iron
        return Piece("kettle hat", Mat.Metal, V(0, y0 + 0.3f, -0.08f), brim + 0.6f, p =>
        {
            float zc = p.Z + 0.08f, r = MathF.Sqrt(p.X * p.X + zc * zc);
            float yb = y0 - 0.34f * Sq(Clamp((r - 0.9f) / (brim - 0.9f), 0, 1));
            float disc = MathF.Max(MathF.Abs(p.Y - yb) - 0.03f, r - brim);
            float crown = Smax(MathF.Abs(Ellipsoid(p, V(0, y0 + 0.05f, -0.08f), V(b.SkullW + 0.14f, 1.0f, 1.0f))) - 0.04f, y0 - p.Y, 0.02f);
            float ridge = Smax(Capsule(p, V(0, y0 + 0.3f, 0.85f), V(0, y0 + 0.3f, -1.0f), 0.05f) , -Ellipsoid(p, V(0, y0 + 0.05f, -0.08f), V(b.SkullW, 0.98f, 0.98f)), 0.02f);
            float rim = MathF.Max(MathF.Abs(r - brim + 0.03f) - 0.035f, MathF.Abs(p.Y - yb) - 0.05f);
            return MathF.Min(MathF.Min(Smin(disc, crown, 0.05f), ridge), rim);
        }, head: true);
    }

    /// <summary>A felt cap fitting the crown, its brim rolled up into a thick band round the head.</summary>
    public static IEnumerable<Prop> Cap(Bust b, float sd, float tall)
    {
        b.HairKeep = p => MathF.Min(p.Y - 0.48f, Ellipsoid(p, V(0, 0.45f + 0.1f * tall, -0.12f), V(b.SkullW + 0.08f, 0.71f + 0.35f * tall, 0.94f)));
        yield return Piece("cap", Mat.Cloth, V(0, 0.8f, -0.1f), 1.2f, p =>
        {
            float crown = Smax(Ellipsoid(p, V(0, 0.45f + 0.1f * tall, -0.12f), V(b.SkullW + 0.12f, 0.75f + 0.35f * tall, 0.98f)), 0.5f - p.Y, 0.03f);
            return crown + 0.01f * VNoise(p * 9 + new Vector3(sd));
        }, head: true);
        yield return Piece("cap band", Mat.Cloth, V(0, 0.5f, -0.08f), 1.25f, p =>
        {
            float sh = SkullShell(b, p, 0.12f);
            return Smax(MathF.Abs(sh) - 0.09f, MathF.Abs(p.Y - 0.52f + 0.06f * Clamp(-p.Z, 0, 1)) - 0.11f, 0.05f) - 0.01f * MathF.Abs(MathF.Sin(MathF.Atan2(p.X, p.Z) * 7 + sd));
        }, head: true, alb: 0.3f);
    }

    /// <summary>A gorget: lames of plate round the throat and over the top of the chest, a rivet at each end.</summary>
    public static IEnumerable<Prop> Gorget(Bust b, float h)
    {
        const float ax = 0.7f, az = 0.66f, zc = -0.24f;
        yield return Piece("gorget", Mat.Metal, V(0, -1.75f, zc), 1.4f, q =>
        {
            float rx = q.X / ax, rz = (q.Z - zc) / az, r = MathF.Sqrt(rx * rx + rz * rz);
            float neck = MathF.Abs((r - 1) * 0.62f) - 0.06f;
            float top = -1.62f + h;
            float collar = Smax(neck, MathF.Max(q.Y - top, -2.0f - q.Y), 0.03f);
            // the plate over the chest and the shoulders
            float plate = Smax(MathF.Abs(b.Torso(q) - 0.07f) - 0.045f, MathF.Max(q.Y - (-1.95f), (-2.55f - 0.25f * Sq(q.X / 1.2f)) - q.Y), 0.04f);
            plate = MathF.Max(plate, MathF.Abs(q.X) - 1.35f);
            float d = Smin(collar, plate, 0.08f);
            float lame = MathF.Abs(MathF.Sin((q.Y + 1.62f) * 21));
            return d - 0.012f * Clamp(lame * 2 - 1, 0, 1);
        });
    }

    /// <summary>A dagger held point up in the fist: a narrow blade, a short cross, a round pommel.</summary>
    public static IEnumerable<Prop> Dagger(Vector3 c, Vector3 up, float len)
    {
        up = Nrm(up);
        var g = c + up * 0.22f;
        var tip = g + up * len;
        var side = Nrm(Vector3.Cross(up, V(0, 0, 1)));
        yield return Piece("dagger blade", Mat.Metal, (g + tip) / 2, len / 2 + 0.25f, q =>
        {
            var l = q - g; float t = Clamp(Vector3.Dot(l, up) / len, 0, 1);
            var a = l - up * (t * len);
            float w = 0.11f * (1 - t * t * 0.95f);
            return MathF.Max(MathF.Max(MathF.Abs(Vector3.Dot(a, side)) - w, MathF.Abs(a.Z) - 0.022f), MathF.Max(-Vector3.Dot(l, up), Vector3.Dot(l, up) - len));
        });
        yield return Piece("dagger guard", Mat.Metal, g, 0.5f, q => Capsule(q, g - side * 0.28f, g + side * 0.28f, 0.045f));
        yield return Piece("dagger grip", Mat.Prop, c, 0.5f, q => Capsule(q, c - up * 0.25f, g, 0.06f), alb: 0.18f);
        yield return Piece("dagger pommel", Mat.Metal, c - up * 0.3f, 0.25f, q => Sphere(q, c - up * 0.3f, 0.09f));
    }

    /// <summary>A wooden bowl, round and deep, held in front of the body.</summary>
    public static Prop Bowl(Vector3 c, float s) => Piece("bowl", Mat.Prop, c, 0.6f * s, q =>
    {
        var l = (q - c) / s;
        float outer = Ellipsoid(l, V(0, 0.05f, 0), V(0.46f, 0.32f, 0.4f));
        float d = Smax(MathF.Abs(outer) - 0.035f, l.Y - 0.06f, 0.01f);
        float foot = Smax(ConeCapsule(l, V(0, -0.22f, 0), V(0, -0.3f, 0), 0.16f, 0.18f), -0.31f - l.Y, 0.01f);
        return Smin(d, foot, 0.04f) * s - 0.004f * MathF.Abs(MathF.Sin(MathF.Atan2(l.X, l.Z) * 11));
    }, alb: 0.34f);

    /// <summary>A purse of leather hanging from the hand by its cords, gathered at the neck.</summary>
    public static IEnumerable<Prop> Purse(Vector3 top, float s)
    {
        var c = top + V(0, -0.42f * s, 0.04f);
        yield return Piece("purse", Mat.Prop, c, 0.55f * s, q =>
        {
            var l = (q - c) / s;
            float sack = Ellipsoid(l, V(0, -0.05f, 0), V(0.3f, 0.32f, 0.2f));
            float neck = ConeCapsule(l, V(0, 0.18f, 0), V(0, 0.36f, 0), 0.13f, 0.06f);
            float d = Smin(sack, neck, 0.08f);
            return d * s + 0.008f * MathF.Abs(MathF.Sin(MathF.Atan2(l.X, l.Z) * 7 + l.Y * 9));
        }, alb: 0.24f);
        yield return Piece("purse cords", Mat.Prop, top, 0.3f, q => Capsule(q, top, c + V(0, 0.3f * s, 0), 0.025f), alb: 0.5f);
        yield return Piece("purse ring", Mat.Metal, c + V(0, 0.27f * s, 0.1f), 0.2f, q =>
            MathF.Sqrt(Sq(MathF.Sqrt(Sq(q.X - c.X) + Sq(q.Y - c.Y - 0.27f * s)) - 0.12f * s) + Sq(q.Z - c.Z - 0.1f * s)) - 0.025f);
    }

    /// <summary>A hammer held head up: a wooden haft, an iron head with a face and a peen.</summary>
    public static IEnumerable<Prop> Hammer(Vector3 grip, float len, float tilt)
    {
        var up = Nrm(V(tilt, 1, 0.05f));
        var top = grip + up * len;
        yield return Piece("hammer haft", Mat.Prop, (grip + top) / 2 - up * 0.2f, len / 2 + 0.5f,
            q => Capsule(q, grip - up * 0.45f, top, 0.065f), alb: 0.34f);
        var side = Nrm(Vector3.Cross(up, V(0, 0, 1)));
        yield return Piece("hammer head", Mat.Metal, top, 0.55f, q =>
        {
            var l = q - top;
            float x = Vector3.Dot(l, side), y = Vector3.Dot(l, up), z = l.Z;
            float body = Box(V(x, y, z), V(0, 0, 0), V(0.36f, 0.13f, 0.13f), 0.02f);
            float face = Box(V(x, y, z), V(-0.4f, 0, 0), V(0.06f, 0.16f, 0.16f), 0.02f);
            float peen = Box(V(x, y, z), V(0.38f, 0.02f, 0), V(0.1f, 0.06f, 0.09f), 0.02f);
            return MathF.Min(MathF.Min(body, face), peen);
        });
    }
}
