#nullable disable
using System.Numerics;
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.PortraitArt;

/// <summary>A 3x3 matrix, column-vector convention: <c>m * v</c>.</summary>
public readonly struct M3
{
    public readonly float A, B, C, D, E, F, G, H, I; // row-major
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

/// <summary>An ellipsoid of a sculpt, in its group's own frame (a head's: X right, Y down, Z out of the face).</summary>
public sealed class Blob
{
    public Vector3 C, R;
    public M3 Own = M3.Id;
    public byte Part;
    /// <summary>Joined to the rest without blending (an ear, a horn): its own silhouette stays sharp.</summary>
    public bool Hard;
    public Blob(byte part, float cx, float cy, float cz, float rx, float ry, float rz) { Part = part; C = new(cx, cy, cz); R = new(rx, ry, rz); }
    public Blob Tilt(float x, float y = 0, float z = 0) { Own = M3.RotY(y) * M3.RotX(x) * M3.RotZ(z); return this; }
}

/// <summary>A group of blobs turned as one (a head, a body), placed in the view.</summary>
public sealed class Group
{
    public readonly List<Blob> Blobs = new();
    public M3 Rot = M3.Id;
    public Vector3 Origin;          // the group's origin in view units
    public float K = 0.06f;         // how softly the blobs melt into each other, in the group's units
    public byte Id;
    public Blob Add(Blob b) { Blobs.Add(b); return b; }
    public Vector3 ToView(Vector3 p) => Rot * p + Origin;
    public Vector3 ToLocal(Vector3 v) => Rot.T * (v - Origin);
}

/// <summary>
/// The sculpt: a few groups of ellipsoids, each a smooth union in depth, seen orthographically. For every
/// sub-pixel of the canvas it keeps the front surface's depth, the group and the part, and from the depth
/// the normal: a bust built of a dozen blobs and lit like a model under a lamp, at a few milliseconds.
/// View space: x right, y down, z toward the viewer, 1 unit = <see cref="Scale"/> cells.
/// </summary>
public sealed class Sculpt
{
    public readonly Canvas C;
    public readonly int PW, PH;
    public readonly float[] Z;
    public readonly byte[] Grp, Part;
    public readonly Vector3[] N;
    public float Ox, Oy, Scale, Roll;
    readonly List<Group> _groups = new();
    public IReadOnlyList<Group> Groups => _groups;

    public Sculpt(Canvas c, float ox, float oy, float scale, float roll = 0)
    {
        C = c; PW = c.PW; PH = c.PH; Ox = ox; Oy = oy; Scale = scale; Roll = roll;
        Z = new float[PW * PH]; Grp = new byte[PW * PH]; Part = new byte[PW * PH]; N = new Vector3[PW * PH];
        Array.Fill(Z, float.NegativeInfinity);
    }

    public Group NewGroup(M3 rot, Vector3 origin, float k = 0.06f)
    {
        var g = new Group { Rot = rot, Origin = origin, K = k, Id = (byte)(_groups.Count + 1) };
        _groups.Add(g);
        return g;
    }

    /// <summary>View coordinates of a sub-pixel's centre.</summary>
    public (float x, float y) View(int px, int py)
    {
        float x = ((px + 0.5f) / Canvas.S - Ox) / Scale, y = ((py + 0.5f) / Canvas.S - Oy) / Scale;
        if (Roll != 0) { float c = MathF.Cos(-Roll), s = MathF.Sin(-Roll); (x, y) = (x * c - y * s, x * s + y * c); }
        return (x, y);
    }

    /// <summary>Cell coordinates of a view point (for placing a stamp or a glow).</summary>
    public (float x, float y) Cell(Vector3 v)
    {
        float x = v.X, y = v.Y;
        if (Roll != 0) { float c = MathF.Cos(Roll), s = MathF.Sin(Roll); (x, y) = (x * c - y * s, x * s + y * c); }
        return (Ox + x * Scale, Oy + y * Scale);
    }

    readonly struct Pre
    {
        public readonly Vector3 Cv; public readonly float A11, A12, A13, A22, A23, A33, Ex, Ey; public readonly byte Part; public readonly bool Hard;
        public Pre(Group g, Blob b)
        {
            var G = g.Rot * b.Own;
            Cv = g.ToView(b.C);
            float ix = 1 / (b.R.X * b.R.X), iy = 1 / (b.R.Y * b.R.Y), iz = 1 / (b.R.Z * b.R.Z);
            // A = G diag(1/r²) Gᵀ
            A11 = G.A * G.A * ix + G.B * G.B * iy + G.C * G.C * iz;
            A12 = G.A * G.D * ix + G.B * G.E * iy + G.C * G.F * iz;
            A13 = G.A * G.G * ix + G.B * G.H * iy + G.C * G.I * iz;
            A22 = G.D * G.D * ix + G.E * G.E * iy + G.F * G.F * iz;
            A23 = G.D * G.G * ix + G.E * G.H * iy + G.F * G.I * iz;
            A33 = G.G * G.G * ix + G.H * G.H * iy + G.I * G.I * iz;
            float rx2 = b.R.X * b.R.X, ry2 = b.R.Y * b.R.Y, rz2 = b.R.Z * b.R.Z;
            Ex = MathF.Sqrt(G.A * G.A * rx2 + G.B * G.B * ry2 + G.C * G.C * rz2);
            Ey = MathF.Sqrt(G.D * G.D * rx2 + G.E * G.E * ry2 + G.F * G.F * rz2);
            Part = b.Part; Hard = b.Hard;
        }
    }

    /// <summary>
    /// Renders a group into the depth buffer: where its surface is in front of what is there, it takes
    /// the sub-pixel. <paramref name="mask"/> (local point) may refuse a point of the surface — a hair
    /// cap cut at the hairline. <paramref name="disp"/> (local point) pushes the surface in or out
    /// along the view, after the union: dents for the eye sockets, a fold, a wrinkle.
    /// </summary>
    public void Render(Group g, Func<Vector3, bool> mask = null, Func<Vector3, float> disp = null, bool depthTest = true)
    {
        var pre = g.Blobs.Select(b => new Pre(g, b)).ToArray();
        float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
        foreach (var p in pre) { minX = MathF.Min(minX, p.Cv.X - p.Ex); maxX = MathF.Max(maxX, p.Cv.X + p.Ex); minY = MathF.Min(minY, p.Cv.Y - p.Ey); maxY = MathF.Max(maxY, p.Cv.Y + p.Ey); }
        // The box in sub-pixels (roll widens it; take the whole canvas when rolled).
        int x0 = 0, x1 = PW, y0 = 0, y1 = PH;
        if (Roll == 0)
        {
            x0 = Math.Max(0, (int)((Ox + minX * Scale) * Canvas.S) - 2); x1 = Math.Min(PW, (int)((Ox + maxX * Scale) * Canvas.S) + 3);
            y0 = Math.Max(0, (int)((Oy + minY * Scale) * Canvas.S) - 2); y1 = Math.Min(PH, (int)((Oy + maxY * Scale) * Canvas.S) + 3);
        }
        float k = g.K;
        for (int py = y0; py < y1; py++)
            for (int px = x0; px < x1; px++)
            {
                var (vx, vy) = View(px, py);
                float m = float.NegativeInfinity, sum = 0, hardZ = float.NegativeInfinity, best = float.NegativeInfinity;
                byte part = 0, hardPart = 0;
                for (int i = 0; i < pre.Length; i++)
                {
                    ref readonly var p = ref pre[i];
                    float dx = vx - p.Cv.X; if (dx > p.Ex || dx < -p.Ex) continue;
                    float dy = vy - p.Cv.Y; if (dy > p.Ey || dy < -p.Ey) continue;
                    float a = p.A33, b = p.A13 * dx + p.A23 * dy;
                    float c = p.A11 * dx * dx + 2 * p.A12 * dx * dy + p.A22 * dy * dy - 1;
                    float disc = b * b - a * c;
                    if (disc < 0) continue;
                    float z = p.Cv.Z + (-b + MathF.Sqrt(disc)) / a;
                    if (p.Hard) { if (z > hardZ) { hardZ = z; hardPart = p.Part; } continue; }
                    if (z > best) { best = z; part = p.Part; }
                    // A running log-sum-exp: the smooth maximum of the depths.
                    if (z > m) { sum = sum * MathF.Exp((m - z) / k) + 1; m = z; }
                    else sum += MathF.Exp((z - m) / k);
                }
                float zz = float.NegativeInfinity;
                if (sum > 0) zz = m + k * MathF.Log(sum);
                if (hardZ > zz) { zz = hardZ; part = hardPart; }
                if (float.IsNegativeInfinity(zz)) continue;
                if (mask != null || disp != null)
                {
                    var local = g.ToLocal(new Vector3(vx, vy, zz));
                    if (mask != null && !mask(local)) continue;
                    if (disp != null) zz += disp(local);
                }
                int idx = py * PW + px;
                if (depthTest && zz <= Z[idx]) continue;
                Z[idx] = zz; Grp[idx] = g.Id; Part[idx] = part;
            }
    }

    /// <summary>Normals from the depth buffer, per group: a neighbour of another group is a silhouette.</summary>
    public void Normals()
    {
        float h = 1f / (Canvas.S * Scale);
        for (int py = 0; py < PH; py++)
            for (int px = 0; px < PW; px++)
            {
                int i = py * PW + px;
                byte g = Grp[i];
                if (g == 0) continue;
                float z = Z[i];
                float zl = px > 0 && Grp[i - 1] == g ? Z[i - 1] : float.NaN;
                float zr = px < PW - 1 && Grp[i + 1] == g ? Z[i + 1] : float.NaN;
                float zu = py > 0 && Grp[i - PW] == g ? Z[i - PW] : float.NaN;
                float zd = py < PH - 1 && Grp[i + PW] == g ? Z[i + PW] : float.NaN;
                float dzdx = Diff(zl, z, zr, h), dzdy = Diff(zu, z, zd, h);
                // At a silhouette with nothing beside it, the surface turns away from the view.
                if (float.IsNaN(zl) && float.IsNaN(zr)) dzdx = 0;
                if (float.IsNaN(zu) && float.IsNaN(zd)) dzdy = 0;
                var n = Vector3.Normalize(new Vector3(-dzdx, -dzdy, 1));
                if (Roll != 0)
                {
                    float c = MathF.Cos(Roll), s = MathF.Sin(Roll);
                    n = new Vector3(n.X * c - n.Y * s, n.X * s + n.Y * c, n.Z);
                }
                N[i] = n;
            }
    }

    static float Diff(float a, float z, float b, float h)
    {
        bool ha = !float.IsNaN(a), hb = !float.IsNaN(b);
        float d = ha && hb ? (b - a) / (2 * h) : ha ? (z - a) / h : hb ? (b - z) / h : 0;
        return Math.Clamp(d, -12, 12);
    }

    /// <summary>A local point of the surface at a sub-pixel, in the frame of the group that holds it.</summary>
    public Vector3 Local(int i)
    {
        var g = _groups[Grp[i] - 1];
        var (x, y) = View(i % PW, i / PW);
        return g.ToLocal(new Vector3(x, y, Z[i]));
    }

    /// <summary>
    /// Ambient occlusion from the depth: how far a sub-pixel sits under the blurred depth around it, so
    /// sockets, nostrils, the corners of the mouth and the throat under the jaw darken. 0 open, 1 deep.
    /// </summary>
    public float[] Cavity(int radius, float depth, byte ignore = 0)
    {
        var src = new float[PW * PH];
        for (int i = 0; i < src.Length; i++) src[i] = Grp[i] == 0 || Grp[i] == ignore ? float.NaN : Z[i];
        var tmp = new float[PW * PH]; var cnt = new float[PW * PH];
        var outp = new float[PW * PH];
        // Separable box blur ignoring empty sub-pixels (they count as far back).
        for (int y = 0; y < PH; y++)
        {
            float s = 0; int n = 0;
            for (int x = -radius; x < PW + radius; x++)
            {
                int xa = x + radius, xr = x - radius - 1;
                if (xa >= 0 && xa < PW) { float v = src[y * PW + xa]; s += float.IsNaN(v) ? -3 : v; n++; }
                if (xr >= 0 && xr < PW) { float v = src[y * PW + xr]; s -= float.IsNaN(v) ? -3 : v; n--; }
                if (x >= 0 && x < PW) { tmp[y * PW + x] = s; cnt[y * PW + x] = n; }
            }
        }
        for (int x = 0; x < PW; x++)
        {
            float s = 0, n = 0;
            for (int y = -radius; y < PH + radius; y++)
            {
                int ya = y + radius, yr = y - radius - 1;
                if (ya >= 0 && ya < PH) { s += tmp[ya * PW + x]; n += cnt[ya * PW + x]; }
                if (yr >= 0 && yr < PH) { s -= tmp[yr * PW + x]; n -= cnt[yr * PW + x]; }
                if (y >= 0 && y < PH)
                {
                    int i = y * PW + x;
                    if (Grp[i] == 0) continue;
                    float avg = s / MathF.Max(1, n);
                    outp[i] = Math.Clamp((avg - Z[i]) / depth, 0, 1);
                }
            }
        }
        return outp;
    }

    /// <summary>
    /// Shadows cast by the sculpt on itself, marched over the depth buffer toward the light: the jaw's
    /// on the throat, the nose's on the cheek, the hair's on the brow. 0 lit, 1 in shadow, softened.
    /// <paramref name="casts"/> says which groups throw a shadow; every sculpted sub-pixel receives.
    /// </summary>
    public float[] Shadows(Vector3 key, Func<byte, bool> casts, float reach = 1.3f, float bias = 0.05f, float thick = 1.2f)
    {
        var sh = new float[PW * PH];
        const int steps = 26;
        float ppu = Scale * Canvas.S;
        float rc = MathF.Cos(Roll), rs = MathF.Sin(Roll);
        // The march in screen sub-pixels: the light's direction in view, turned by the roll.
        float kx = (key.X * rc - key.Y * rs) * ppu, ky = (key.X * rs + key.Y * rc) * ppu;
        for (int i = 0; i < sh.Length; i++)
        {
            if (Grp[i] == 0) continue;
            float x0 = i % PW + 0.5f, y0 = i / PW + 0.5f, z0 = Z[i];
            float hit = 0;
            for (int s = 1; s <= steps; s++)
            {
                float t = reach * s / steps;
                int x = (int)(x0 + kx * t), y = (int)(y0 + ky * t);
                if (x < 0 || y < 0 || x >= PW || y >= PH) break;
                int j = y * PW + x;
                byte gj = Grp[j];
                if (gj == 0 || !casts(gj)) continue;
                float over = Z[j] - (z0 + key.Z * t);
                if (over > bias && over < thick) { hit = MathF.Min(1, (over - bias) * 12); if (hit >= 1) break; }
            }
            sh[i] = hit;
        }
        // Soften by one pass of a 3x3 box: a shadow's edge is a penumbra, not a step.
        var o = new float[sh.Length];
        for (int y = 1; y < PH - 1; y++)
            for (int x = 1; x < PW - 1; x++)
            {
                int i = y * PW + x;
                if (Grp[i] == 0) continue;
                float a = 0;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) a += sh[i + dy * PW + dx];
                o[i] = a / 9;
            }
        return o;
    }
}
