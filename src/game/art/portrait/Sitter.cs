#nullable disable
using System.Numerics;
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.PortraitArt;

/// <summary>
/// The head as a stack of rings, for drawing rather than rendering: at each height its half-width, how far
/// its front and its back stand from its axis, and where that axis is. The rings give the silhouette of a
/// turned head, the line where light gives way to shadow, and a place on the face for every feature; the
/// picture itself is cut from flat shapes.
/// </summary>
public sealed class HeadRings
{
    public readonly float Cos, Sin, Crown, ChinY;
    readonly float[] _y, _a, _f, _b, _z;

    public HeadRings(Shape s, float yaw)
    {
        Cos = MathF.Cos(yaw); Sin = MathF.Sin(yaw);
        float cw = s.CranW, fl = s.FaceLen, jaw = s.JawW, chin = s.ChinW, hol = s.Hollow, jowl = s.Jowl, fat = s.Fat, gaunt = s.Gaunt;
        Crown = -0.4f - 1.02f * s.CranH;
        ChinY = 1.2f * fl * (0.97f + 0.03f * s.ChinLen) + 0.07f * fat;
        var rows = new (float y, float a, float f, float b, float z)[]
        {
            (Crown, 0.02f, 0.35f, 0.4f, -0.12f),
            (Crown + 0.06f, 0.33f * cw, 0.5f, 0.6f, -0.12f),
            (Crown + 0.2f, 0.6f * cw, 0.72f, 0.85f, -0.12f),
            (Crown + 0.45f, 0.83f * cw, 0.9f, 1.02f, -0.12f),
            (-0.75f, 0.95f * cw, 0.98f, 1.1f, -0.12f),
            (-0.42f, 0.99f * cw, 1.02f, 1.1f, -0.12f),
            (-0.2f, (0.95f - 0.05f * hol - 0.05f * gaunt) * cw, 1.08f, 1.02f, -0.12f),
            (-0.02f, (0.93f - 0.04f * hol) * cw, 1.0f, 0.95f, -0.1f),
            (0.12f * fl, cw * (0.86f + 0.09f * s.CheekBone) + s.CheekOut + 0.18f * fat - 0.03f * gaunt, 1.0f, 0.85f, -0.1f),
            // Under the cheekbone: the cast's width, the hollow of a gaunt face, the flesh of a fat one. The fat is
            // spread over the whole face, the cheeks as much as the jaw: laid on the jaw, every fat face was a pear.
            (0.36f * fl, (0.8f + 0.07f * (s.CheekFull - 1) - 0.03f * hol - 0.2f * gaunt) * s.MidW + 0.24f * fat, 1.0f, 0.68f, -0.08f),
            (0.62f * fl, s.JawW + 0.05f * jowl + 0.2f * fat - 0.1f * gaunt, 0.93f, 0.5f, -0.08f),
            (0.86f * fl, 0.5f * (jaw + chin) + 0.07f * jowl + 0.24f * fat - 0.06f * gaunt, 0.92f, 0.38f, -0.04f),
            (1.04f * fl, chin + 0.04f + 0.22f * fat, 0.9f, 0.32f, 0f),
            (MathF.Min(1.14f * fl, ChinY - 0.03f), chin * 0.7f + 0.24f * fat, 0.82f, 0.3f, 0f),
            (ChinY, 0.04f + 0.1f * fat, 0.7f, 0.3f, 0f),
        };
        // A fat head is fuller all the way up, a gaunt one narrower: the skull a little, the face more.
        for (int i = 0; i < rows.Length; i++)
            rows[i].a *= rows[i].y < 0 ? 1 + 0.06f * fat - 0.03f * gaunt : 1 + 0.08f * fat - 0.07f * gaunt;
        // No lower face much wider than the head over it. A pear cast on a stout sitter came out with a jaw half as
        // wide again as the skull and the cheekbones, a mask more than a face. Past the cap the width still grows,
        // at a quarter, so a pear is still a pear and a fat face still full.
        float cap = 1.05f * MathF.Max(rows[5].a, rows[8].a);
        for (int i = 9; i <= 12; i++)
            if (rows[i].a > cap) rows[i].a = cap + (rows[i].a - cap) * 0.25f;
        // Nor a chin come to a point: under the mouth the face keeps a share of the jaw's width, or a heart or a
        // diamond narrowed to a V.
        rows[12].a = MathF.Max(rows[12].a, 0.44f * rows[10].a);
        rows[13].a = MathF.Max(rows[13].a, 0.28f * rows[10].a);
        _y = rows.Select(r => r.y).ToArray(); _a = rows.Select(r => r.a).ToArray();
        _f = rows.Select(r => r.f).ToArray(); _b = rows.Select(r => r.b).ToArray(); _z = rows.Select(r => r.z).ToArray();
    }

    float At(float[] v, float y)
    {
        if (y <= _y[0]) return v[0];
        for (int k = 1; k < _y.Length; k++)
            if (y <= _y[k]) { float t = (y - _y[k - 1]) / (_y[k] - _y[k - 1]); return v[k - 1] + (v[k] - v[k - 1]) * t; }
        return v[^1];
    }

    public float A(float y) => At(_a, y);
    public float F(float y) => At(_f, y);
    public float B(float y) => At(_b, y);
    public float Z(float y) => At(_z, y);

    public Vector3 Surf(float x, float y)
    {
        float a = A(y), u = Math.Clamp(x / a, -1, 1);
        return new(x, y, Z(y) + F(y) * MathF.Sqrt(1 - u * u));
    }

    public Vector2 P(Vector3 q) => new(q.X * Cos + q.Z * Sin, q.Y);
    public Vector2 S(float x, float y, float dz = 0) { var q = Surf(x, y); q.Z += dz; return P(q); }
    public Vector2 S(Vector2 p, float dz = 0) => S(p.X, p.Y, dz);
    public float Depth(Vector3 q) => -q.X * Sin + q.Z * Cos;

    /// <summary>Left and right edges of the ring at height y, grown by <paramref name="grow"/>.</summary>
    public (float l, float r) Extent(float y, float grow)
    {
        float a = A(y) + grow, f = F(y) + grow, b = B(y) + grow, z = Z(y);
        float lo = float.MaxValue, hi = float.MinValue;
        for (int k = 0; k < 40; k++)
        {
            float ph = k * MathF.PI * 2 / 40, s = MathF.Sin(ph);
            float X = a * MathF.Cos(ph) * Cos + (z + (s > 0 ? f : b) * s) * Sin;
            lo = MathF.Min(lo, X); hi = MathF.Max(hi, X);
        }
        return (lo, hi);
    }

    /// <summary>The outline between two heights, as a polygon: down the right edge and back up the left.</summary>
    public List<Vector2> Outline(float y0, float y1, Func<float, float> grow, Func<float, float> wobble = null, int n = 70)
    {
        var right = new List<Vector2>(); var left = new List<Vector2>();
        for (int k = 0; k <= n; k++)
        {
            float y = y0 + (y1 - y0) * k / n;
            var (l, r) = Extent(y, grow(y));
            float w = wobble?.Invoke(y) ?? 0;
            right.Add(new(r + w, y)); left.Add(new(l - w, y));
        }
        left.Reverse(); right.AddRange(left);
        return right;
    }

    /// <summary>Where light gives way to shadow on the ring at height y, in view x.</summary>
    public float Terminator(float y, Vector3 lightLocal)
    {
        float a = A(y), f = F(y), z = Z(y);
        float ph = MathF.Atan2(-lightLocal.X / a, lightLocal.Z / f);
        if (MathF.Sin(ph) < 0) ph += MathF.PI;
        return a * MathF.Cos(ph) * Cos + (z + f * MathF.Sin(ph)) * Sin;
    }

    // Row tables, so a per-pixel question is a lookup: the edges bare and grown, and the terminator.
    const float Step = 0.004f;
    float _t0 = float.NaN;
    float[] _l0, _r0, _lg, _rg, _term;
    Vector2[][] _locX; Vector3[][] _locQ;

    public void Prepare(float grow, Vector3 light, Noise nz, float y0, float y1)
    {
        _t0 = y0;
        int n = (int)((y1 - y0) / Step) + 2;
        _l0 = new float[n]; _r0 = new float[n]; _lg = new float[n]; _rg = new float[n]; _term = new float[n];
        _locX = new Vector2[n][]; _locQ = new Vector3[n][];
        for (int k = 0; k < n; k++)
        {
            float y = y0 + k * Step;
            (_l0[k], _r0[k]) = Extent(y, 0);
            (_lg[k], _rg[k]) = Extent(y, grow);
            float yy = Math.Clamp(y, Crown + 0.02f, ChinY - 0.02f);
            _term[k] = Terminator(yy, light) + 0.06f * (nz.Fbm(y * 3 + 11, 1.7f, 2) - 0.5f);
        }
    }

    int Row(float y) => Math.Clamp((int)MathF.Round((y - _t0) / Step), 0, _l0.Length - 1);
    public (float l, float r) Edges(float y) { int k = Row(y); return (_l0[k], _r0[k]); }
    public (float l, float r) HairEdges(float y) { int k = Row(y); return (_lg[k], _rg[k]); }
    public float Term(float y) => _term[Row(y)];

    /// <summary>The point of the face under a view point, when it is on the front of the head (from a row table).</summary>
    public bool Local(float X, float Y, out Vector3 p)
    {
        p = default;
        if (Y < Crown || Y > ChinY) return false;
        if (float.IsNaN(_t0)) return LocalSlow(X, Y, out p);
        int r = Row(Y);
        if (_locX[r] == null)
        {
            // The visible samples of this row, near side first, up to the silhouette.
            float yr = _t0 + r * Step, a = A(yr);
            const int N = 40;
            int dir = Sin >= 0 ? 1 : -1;
            var xs = new List<Vector2>(); var qs = new List<Vector3>();
            float prev = float.NaN;
            for (int k = 0; k <= N; k++)
            {
                var q = Surf(dir * (-a + 2 * a * k / N), yr);
                float px = P(q).X;
                if (!float.IsNaN(prev) && (px - prev) * dir <= 0) break;
                xs.Add(new Vector2(px, 0)); qs.Add(q); prev = px;
            }
            _locX[r] = xs.ToArray(); _locQ[r] = qs.ToArray();
        }
        var X0 = _locX[r]; var Q0 = _locQ[r];
        int d = Sin >= 0 ? 1 : -1;
        for (int k = 1; k < X0.Length; k++)
        {
            float a0 = X0[k - 1].X, a1 = X0[k].X;
            if ((X - a0) * d >= 0 && (X - a1) * d <= 0)
            {
                float t = (X - a0) / (a1 - a0);
                p = Vector3.Lerp(Q0[k - 1], Q0[k], t);
                p.Y = Y;
                return true;
            }
        }
        return false;
    }

    bool LocalSlow(float X, float Y, out Vector3 p)
    {
        p = default;
        float a = A(Y);
        const int N = 40;
        int dir = Sin >= 0 ? 1 : -1;
        float prevX = 0; Vector3 prev = default;
        for (int k = 0; k <= N; k++)
        {
            float x = dir * (-a + 2 * a * k / N);
            var q = Surf(x, Y);
            float px = P(q).X;
            if (k > 0)
            {
                if ((px - prevX) * dir <= 0) return false;
                if ((X - prevX) * dir >= 0 && (X - px) * dir <= 0)
                {
                    float t = (X - prevX) / (px - prevX);
                    p = Vector3.Lerp(prev, q, t);
                    return true;
                }
            }
            prev = q; prevX = px;
        }
        return false;
    }
}

/// <summary>
/// The human portrait drawn flat: the same genome and the same arguments as the sculpted one, but the
/// picture is cut from shapes, as the area and the mind pictures are. A silhouette from the head's rings,
/// two or three flat planes of light divided where the rings turn from the light, shadows that are shapes
/// (the socket, the side of the nose and what it casts, under the lip, under the jaw), features drawn as
/// shapes and inked strokes, hair as ragged masses of locks.
/// </summary>
public static class Sitters
{
    /// <summary>The neck's shadow plane: between the face's shadow and its half-light.</summary>
    static float NeckShadow => Overrides.Try.HasFlag(Trial.Tenebrism) ? 0.22f : 0.45f;
    /// <summary>The eye light, legible (as a share of the skin's light): round the eye toward the light, and round the far eye.</summary>
    const float EyeLit = 0.72f, EyeFill = 0.5f;
    const byte RHairB = 1, RBody = 2, RHead = 3, RNose = 4, REye = 5, RLip = 6, RBeard = 7, RCap = 8, REar = 9, RCurtain = 10;
    /// <summary>The trial garb's regions (<see cref="Trial.Garb"/>): cloth, metal, the dark inside a hood.</summary>
    const byte RCloth = 11, RMetal = 12, RHoodIn = 13;

    /// <summary>
    /// Draws a person. With <paramref name="plate"/> they are drawn as an ethnographic plate
    /// (<see cref="Plate"/>), the composition every people is shown in, in place of the picture of their own.
    /// </summary>
    public static Art Draw(HumanArgs a, uint seed, int W, int H, out string notes, Plate plate = null)
    {
        var g = Genome.Of(seed);
        if (plate != null) Cathedral.Game.PortraitArt.Plate.Pose(g);
        // What the gallery tool forces, to compare one choice across seeds (the game forces nothing).
        if (Overrides.Face is { } face) g.Face = face;
        if (Overrides.Build is { } build) g.Build = build;
        if (Overrides.Shot is { } shot)
        {
            g.Shot = shot;
            g.ShotK = g.Shot switch { Shot.Distant => 0.54f, Shot.Half => 0.75f, Shot.Close => 1.16f, Shot.Extreme => 1.82f, _ => 1f };
        }
        if (Overrides.Back is { } forcedBack) g.Back = forcedBack;
        if (Overrides.Spread is { } spread) g.Spread = spread;
        if (Overrides.Yaw is { } yawK) g.Yaw = yawK;
        var lg = Overrides.Legible ?? Legibility.All;
        if (lg.HasFlag(Legibility.Pose) && plate == null)
        {
            // A turned head, never near a profile: the drawn 0.18 to 0.62 is pressed into 0.1 to 0.4, so a
            // three-quarter face shows both eyes and the far cheek. The body turns no further than 0.3.
            if (Overrides.Yaw == null && MathF.Abs(g.Yaw) > 0.1f)
            {
                // Eyes that met the viewer's go on meeting them.
                bool atViewer = MathF.Abs(g.GazeX + MathF.Sin(g.Yaw) * 0.9f) < 1e-4f;
                g.Yaw = MathF.Sign(g.Yaw) * (0.1f + (MathF.Abs(g.Yaw) - 0.18f) / 0.44f * 0.3f);
                if (atViewer) g.GazeX = -MathF.Sin(g.Yaw) * 0.9f;
            }
            g.BodyTurn = Math.Clamp(g.BodyTurn, -0.3f, 0.3f);
            g.Lean *= 0.5f;
            // No speck of a figure: a distant sitter is a half figure, a half figure is nearer a bust.
            if (g.Shot == Shot.Distant) g.ShotK = 0.68f + (g.ShotK - 0.48f) / 0.12f * 0.08f;
            else if (g.Shot == Shot.Half) g.ShotK = 0.82f + (g.ShotK - 0.7f) * 0.8f;
        }
        var s = Shape.Of(g, a);
        var off = Overrides.Off;
        if (off.HasFlag(Layer.Strange)) g.Uncanny.Clear();
        var qk = Quirks.Of(seed, s, off.HasFlag(Layer.Quirks) ? new List<Quirk>() : Overrides.Quirks);
        var trial = Overrides.Try;
        if (trial.HasFlag(Trial.Grim)) Trials.Grim(g, s, qk);
        if (trial.HasFlag(Trial.Tenebrism) && plate == null) Trials.Tenebrism(g);
        if (trial.HasFlag(Trial.Nocturne) && plate == null) g.Back = Backdrop.Kind.Nocturne;
        var odd = new Rng(seed * 0x2C9277B5u ^ 0x77F1u);
        var frame = Frames.Pick(odd);
        // A close shot stands behind no parapet: the ledge rises to its mouth and leaves half a face.
        if (frame == Frame.Parapet && g.Shot is Shot.Close or Shot.Extreme) frame = Frame.Border;
        if (Overrides.Frame is { } forceF) frame = forceF;
        if (off.HasFlag(Layer.Frame) || plate != null) frame = Frame.None;
        float grainK = 0.55f + 0.45f * a.AgeValue + 0.4f * odd.F();
        var c = new Canvas(W, H, seed);
        var nz = c.N;
        var r = c.Sub("paint");
        var info = new List<string>();

        // ── Composition: a turned head, set off-centre toward the side it faces away from ──
        float k = W / 80f;
        float yaw = Math.Clamp(g.Yaw * 1.1f, -0.68f, 0.68f);
        // How much of the picture the sitter fills: from a small figure low in its ground to a face the frame cuts.
        float scale = (20f + 1.3f * g.ScaleK) * k * MathF.Min(1, H / 80f) * g.ShotK;
        float drift = g.Shot is Shot.Distant or Shot.Half ? 6f : g.Shot == Shot.Bust ? 2f : 1f;
        float ox = W / 2f - MathF.Sin(yaw) * 6 * k * MathF.Min(1, g.ShotK) + g.OffX * drift * k;
        float oy = g.Shot switch
        {
            Shot.Distant => H * 0.52f, Shot.Half => H * 0.47f, Shot.Close => H * 0.47f, Shot.Extreme => H * 0.41f, _ => H * 0.43f,
        } + g.OffY * 1.5f * k;
        var f = new Flat(c, ox, oy, scale, g.Roll * 0.8f + g.Lean);
        info.Add($"{g.Face.ToString().ToLower()} face");
        info.Add(g.Build < -0.6f ? "gaunt" : g.Build < -0.25f ? "lean" : g.Build > 0.6f ? "fat" : g.Build > 0.25f ? "stout" : "middling");
        info.Add(g.Shot.ToString().ToLower() + (g.Lean != 0 ? " leaning" : ""));
        var hr = new HeadRings(s, yaw);
        var hair = HairPlan.Of(g, s, a);
        info.Add(hair.Name);

        // ── Colour ──
        var (skinL, skinY, skinP, shadeY, shadeP) = Humans.SkinTone(a.Skin);
        var (hairL, hairY, hairP, sheenHue) = Humans.HairTone(a.Hair, s.Grey);
        var rig = g.Rig;
        var key = rig.Key;
        float ls = key.X >= 0 ? 1 : -1;
        var Ll = new Vector3(key.X * hr.Cos - key.Z * hr.Sin, key.Y, key.X * hr.Sin + key.Z * hr.Cos);
        // The side the light is on, in the head's own frame, which is the frame its terminator is found in. A
        // light from nearly in front (a butterfly, an icon) is on the other side of a turned head than of the
        // picture, and taking the picture's side put the whole face in its shadow plane.
        float lsHead = Ll.X >= 0 ? 1 : -1;
        bool fromAbove = key.Y < 0;
        var (keyY, keyP) = Look.T(rig.KeyHue, rig.KeyTint);
        var (rimY, rimP) = Look.T(rig.RimHue, rig.RimTint);
        Hue accent = g.Accent;

        // ── Backdrop ──
        Backdrop.Paint(c, g.Back, c.Sub("backdrop"), ox, oy, scale * 1.25f, accent);
        // The ground's own stamps, to tell them from the figure's when a frame is drawn behind the figure.
        var groundStamps = (StampCell[])c.Stamps.Clone();
        var groundPx = trial.HasFlag(Trial.Garb) ? (Px[])c.Px.Clone() : null;
        info.Add(g.Back.ToString().ToLower());
        info.Add(rig.Name);

        // ── Materials ──
        string[] skinRamp = { " ", "░", "░", "▒", "▒", "▓", "▓", "▓", "█", "█" };
        byte mSkin = c.Mat("skin", skinRamp, Edge.None, 3, bg: 0.85f);
        byte mBody = c.Mat("body", skinRamp, Edge.None, 2, bg: 0.85f);
        byte mFeat = c.Mat("feature", skinRamp, Edge.None, 5, bg: 0.8f);
        byte mInk = c.Mat("ink", Look.Line, Edge.Linear, 9, bg: 0.5f);
        byte mHair = c.Mat("hair", Look.Shade, Edge.None, 10, bg: 0.85f);
        byte mHairBack = c.Mat("hair-back", Look.Shade, Edge.None, 8, bg: 0.8f);
        byte mLoose = c.Mat("hair-loose", Look.Shade, Edge.None, 9, bg: 0.8f);
        byte mBrow = c.Mat("brow", Look.Shade, Edge.None, 8, bg: 0.7f);
        byte mBeard = c.Mat("beard", skinRamp, Edge.None, 7, bg: 0.8f);
        var stamps = new HairStamps(c);
        var plane = new float[f.PW * f.PH];
        int PW = f.PW, PH = f.PH;

        // Three values and a band between: the light, the half-light, the shadow.
        float PlaneAt(float X, float Y, float l, float rr)
        {
            float xt = hr.Term(Y);
            float d = (X - xt) * lsHead;
            float v = d > 0.08f ? 1f : d > -0.02f ? Look.HalfLight : Look.Shadow;
            if (MathF.Abs(key.Z) > 0.9f) v = 1;
            // The far edge in shadow catches light thrown back into it.
            float edge = lsHead > 0 ? X - l : rr - X;
            if (v < 0.5f && edge < 0.1f) v = 0.46f;
            // Every edge turns away a little.
            if (MathF.Min(X - l, rr - X) < 0.05f) v *= 0.85f;
            return v * (rig.KeyK * 0.85f + 0.15f) + rig.Amb * 0.3f;
        }

        // The form under the planes. The three planes alone read as a flat cut-out, a face drawn rather than
        // a head lit, and a frontal light left one plane and nothing else. So within each plane the head still
        // turns: what faces the key (or, in the shadow, the fill) keeps its value, what turns from it and from
        // the eye sinks, and the hollows a skull has (the temples, under the cheekbone, the corners of the
        // mouth) hold a little dark whatever the light. A factor on the plane's value, 1 at most.
        var Fl = new Vector3(rig.Fill.X * hr.Cos - rig.Fill.Z * hr.Sin, rig.Fill.Y, rig.Fill.X * hr.Sin + rig.Fill.Z * hr.Cos);
        var View = new Vector3(-hr.Sin, 0, hr.Cos);
        float Gauss(float d) => MathF.Exp(-d * d);
        float SegD(Vector2 p, Vector2 a0, Vector2 b0)
        {
            var ab = b0 - a0; float t = Math.Clamp(Vector2.Dot(p - a0, ab) / ab.LengthSquared(), 0, 1);
            return Vector2.Distance(p, a0 + ab * t);
        }
        float Relief(float X, float Y, float v)
        {
            if (!hr.Local(X, Y, out var q)) return 1;
            const float e = 0.02f;
            var dx = hr.Surf(q.X + e, q.Y) - hr.Surf(q.X - e, q.Y);
            var dy = hr.Surf(q.X, q.Y + e) - hr.Surf(q.X, q.Y - e);
            var n = Vector3.Cross(dx, dy);
            if (n.LengthSquared() < 1e-8f) return 1;
            n = Vector3.Normalize(n); if (n.Z < 0) n = -n;
            float lit = Look.Smooth(Look.Shadow * 0.9f, 0.95f, v);
            float keyF = 0.36f + 0.64f * Look.Smooth(-0.2f, 0.8f, Vector3.Dot(n, Ll));
            float fillF = 0.68f + 0.32f * Look.Smooth(-0.1f, 0.8f, Vector3.Dot(n, Fl));
            float k = fillF + (keyF - fillF) * lit;
            // Turning from the eye: the head's sides and its underside go dark before its edge; in the shadow
            // a little less, or the side away from the light is lost in the dark around it.
            float turn = 0.42f + 0.22f * (1 - lit);
            k *= turn + (1 - turn) * Look.Smooth(0.1f, 0.8f, Vector3.Dot(n, View));
            float fl0 = s.FaceLen, u = q.X / MathF.Max(0.05f, hr.A(q.Y)), ax = MathF.Abs(q.X), au = MathF.Abs(u);
            var pq = new Vector2(ax, q.Y);
            // The temple, sunk between the brow's end and the hair.
            float temple = Gauss((au - 0.86f) / 0.16f) * Gauss((q.Y + 0.32f) / 0.26f);
            k *= 1 - temple * (0.34f + 0.2f * s.Gaunt + 0.1f * s.Hollow - 0.14f * s.Fat);
            // The hollow under the cheekbone, running from the ear toward the mouth: every grown face has a little.
            float cheek = Gauss(SegD(pq, new Vector2(0.74f, (0.3f + 0.1f * s.CheekY) * fl0), new Vector2(0.4f, 0.64f * fl0)) / 0.11f);
            k *= 1 - cheek * Math.Clamp(0.28f + 0.22f * s.Hollow + 0.2f * s.Gaunt - 0.18f * s.Fat + 0.06f * s.CheekBone, 0.08f, 0.6f);
            // The bone above it takes the light: a ridge from the eye's outer corner out to the ear.
            float bone = Gauss(SegD(pq, new Vector2(s.EyeSep + 0.1f, s.EyeY + 0.17f * fl0), new Vector2(0.78f, (0.18f + 0.08f * s.CheekY) * fl0)) / 0.07f);
            k *= 1 + bone * 0.1f * lit;
            // The corners of the mouth turn in, and the flesh beside the chin.
            float mY0 = s.MouthY * fl0;
            k *= 1 - 0.3f * Gauss(Vector2.Distance(pq, new Vector2(0.3f * s.MouthW + 0.05f, mY0 + 0.01f)) / 0.08f);
            k *= 1 - 0.18f * Gauss((ax - 0.36f) / 0.12f) * Gauss((q.Y - 0.9f * fl0) / 0.14f);
            // The brow's ridge, over the socket, catches the light.
            k *= 1 + 0.08f * lit * Gauss((q.Y - (s.EyeY - s.EyeH - 0.2f)) / 0.07f) * Gauss(ax / 0.55f) * (0.6f + 0.6f * s.BrowRidge);
            return MathF.Min(1.08f, k);
        }

        void SkinPx(ref Px p, byte m, float v, float baseL, float ty0, float tp0, float X, float Y)
        {
            float mott = nz.Fbm(X * 7 + 5, Y * 7 - 9, 2) - 0.5f;
            float L = baseL * v * (1 + 0.12f * mott);
            float sh = Look.Smooth(0.7f, 0.36f, v);
            float ty = ty0 + (shadeY - ty0) * sh, tp = tp0 + (shadeP - tp0) * sh;
            ty += (keyY - ty) * (1 - sh) * 0.5f; tp += (keyP - tp) * (1 - sh) * 0.5f;
            p.M = m; p.L = L; p.Y = ty; p.P = tp;
        }

        // ── Hair: its outline, ragged ──
        float vol = MathF.Max(0.02f, hair.CapR.X - 1.05f);
        hr.Prepare(vol, Ll, nz, hr.Crown - vol - 0.1f, 4.6f);
        float hairBottom = hair.HasBack ? 0.3f : MathF.Min(0.42f, 0.12f + vol * 2);
        bool curly = hair.Shape == Strands.Curly;
        uint hs = (uint)(seed * 0x9E37u);
        Func<float, float> growAt = y => vol * Look.Smooth(hr.Crown - vol, hr.Crown + 0.25f, y) + (y > hr.Crown + 0.25f ? 0 : 0);
        Func<float, float> wob = y => vol * 0.5f * (nz.Fbm(y * 4 + hs % 97, 3.1f, 2) - 0.5f) + (curly ? 0.06f * MathF.Abs(MathF.Sin(y * 13 + hs % 7)) : 0);
        var hairOutline = hair.Bald > 0.95f ? null : hr.Outline(hr.Crown - vol, hairBottom, growAt, wob);
        if (hair.HasBack && hairOutline != null) hairOutline = LongHair(hr, hair, vol, hairOutline, nz, hs);

        // Hair shading: the strands flow from the parting, gather into locks, and a band of sheen crosses the crown.
        var parting = new Vector2(hr.P(hr.Surf(hair.Part * 0.55f, hr.Crown + 0.15f)).X, hr.Crown + 0.1f);
        float curlF = 7 + 3 * g.WaveFreq;
        void HairPx(int i, float X, float Y, byte m, float k0, bool back)
        {
            var d = new Vector2(X - parting.X, Y - parting.Y + 0.3f);
            if (hair.Slick && !back) d = new Vector2((X - parting.X) * 0.25f, -1);
            if (back || Y > 0.1f) d = new Vector2((X - parting.X) * 0.25f + hair.Sway * 0.5f * MathF.Cos(Y * hair.Freq * 3 + hair.Phase), 1);
            var flow = Vector2.Normalize(d + new Vector2(1e-4f, 0));
            float across = back || Y > 0.1f ? X * 3 : MathF.Atan2(d.X, d.Y), along = d.Length();
            float curl = 0;
            if (hair.Shape == Strands.Wavy)
            {
                float ph = along * hair.Freq * 6 + across * 3 + hair.Phase;
                float an = hair.Sway * MathF.Sin(ph);
                flow = new Vector2(flow.X * MathF.Cos(an) - flow.Y * MathF.Sin(an), flow.X * MathF.Sin(an) + flow.Y * MathF.Cos(an));
                curl = MathF.Cos(ph);
            }
            float strand = 0.5f + 0.5f * MathF.Sin(across * 24 + 4 * nz.Fbm(X * 3, Y * 3, 2));
            float lockN = nz.Fbm(across * 3.5f + 17, along * 1.5f + 3, 2);
            strand *= 0.3f + 0.7f * Look.Smooth(0.3f, 0.62f, lockN);
            if (curly)
            {
                var (d1, d2, _) = nz.Voronoi(X * curlF + 31, Y * curlF);
                curl = Math.Clamp(d1 * 1.6f, 0, 1);
                strand = 0.3f + 0.7f * (1 - curl) * Look.Smooth(0, 0.25f, d2 - d1);
            }
            if (hair.Shape == Strands.Stubble) strand = 0.4f + 0.6f * nz.H((int)(X * 60), (int)(Y * 60));
            var (l, rr) = hr.HairEdges(Math.Clamp(Y, hr.Crown, 0.3f));
            float v = PlaneAt(X, Y, l, rr);
            float sheenBand = MathF.Exp(-MathF.Pow((Y - (hr.Crown + 0.38f)) / 0.12f, 2)) * (v > 0.9f ? 1 : 0) * g.Sheen;
            float L = hairL * (0.35f + 0.75f * v) * (0.4f + 0.6f * strand) * k0 + sheenBand * strand * (0.15f + 0.4f * hairL);
            float ty = hairY, tp = hairP;
            if (sheenBand * strand > 0.25f && sheenHue != Hue.Grey) { var (sy, sp) = Look.T(sheenHue, 0.8f); ty = sy; tp = sp; }
            ref Px p = ref c.Px[i];
            p.M = m; p.L = L; p.Y = ty; p.P = tp;
            int px = i % PW, py = i / PW;
            stamps.Add(px, py, m, flow, L, curl, hair.Shape);
        }

        // ── 1. The hair behind: all of the mass, before anything stands in front of it ──
        if (hairOutline != null)
            f.Fill(hairOutline, null, (int i, float X, float Y, ref Px p) => HairPx(i, X, Y, mHairBack, 0.78f, true), RHairB);

        // ── 2. The neck and the shoulders ──
        float bt = yaw * 0.35f + g.BodyTurn, bc = MathF.Cos(bt), bsn = MathF.Sin(bt);
        Vector2 B(float x, float y, float z) => new(x * bc + z * bsn, y);
        // The light's side in the body's frame, as the head's is in the head's: a near-frontal light and a
        // turned body otherwise left the whole neck in shadow under a lit face, and the head floated.
        float lsBody = key.X * bc - key.Z * bsn >= 0 ? 1 : -1;
        float nw = s.NeckW * 0.44f, sw = s.ShoulderW, shY = s.ShY;
        float foot = MathF.Max(4.5f, (H - oy) / scale + 1.5f);
        var bodyPts = new List<Vector2>
        {
            B(-2.3f * sw - 0.25f * (foot - 4.5f), foot, -0.2f), B(-2.15f * sw, shY + 1.3f, -0.25f), B(-1.85f * sw, shY + 0.75f, -0.3f),
            B(-1.2f * sw, shY + 0.4f, -0.35f), B(-0.62f * nw / 0.44f * 0.44f - 0.12f, shY + 0.08f, -0.2f),
            B(-nw * 1.02f, 0.62f, -0.15f), B(-nw, 0.35f, -0.15f),
            B(nw, 0.35f, -0.15f), B(nw * 1.02f, 0.62f, -0.15f), B(0.62f * nw / 0.44f * 0.44f + 0.12f, shY + 0.08f, -0.2f),
            B(1.2f * sw, shY + 0.4f, -0.35f), B(1.85f * sw, shY + 0.75f, -0.3f), B(2.15f * sw, shY + 1.3f, -0.25f), B(2.3f * sw + 0.25f * (foot - 4.5f), foot, -0.2f),
        };
        float footY = (H - oy) / scale + 0.4f, fadeTop = shY + 0.6f;
        var bodyPoly = Flat.Spline(bodyPts, false, 5);
        bodyPoly.Add(B(-2.3f * sw - 0.25f * (foot - 4.5f), foot, -0.2f));
        f.Fill(bodyPoly, null, (int i, float X, float Y, ref Px p) =>
        {
            // The neck a column, the chest a broad drum: each turned from the light by the same rule.
            bool neck = Y < shY + 0.25f;
            float a0 = neck ? nw : 1.7f * sw, f0 = neck ? 0.45f : 0.6f;
            float ph = MathF.Atan2(-(key.X * bc - key.Z * bsn) / a0, (key.X * bsn + key.Z * bc) / f0);
            if (MathF.Sin(ph) < 0) ph += MathF.PI;
            float xt = a0 * MathF.Cos(ph) * bc + f0 * MathF.Sin(ph) * bsn + 0.08f * (nz.Fbm(Y * 2, 5.5f, 2) - 0.5f);
            float dd = (X - xt) * lsBody;
            // The neck's far side is not let fall as deep as a face's: in the dark it was a gap under the chin,
            // and the head floated over a lit chest. It faces the painter and takes the fill.
            float v = dd > 0.08f ? 1f : dd > -0.03f ? Look.HalfLight : neck ? NeckShadow : Look.Shadow;
            v = v * (rig.KeyK * 0.85f + 0.15f) + rig.Amb * 0.3f;
            // The chest falls into the dark toward the foot of the picture. Only when the foot is below the
            // shoulders: in a close shot the fade ran the other way and took the whole neck down to a third.
            if (footY > fadeTop) v *= (trial.HasFlag(Trial.Tenebrism) ? 0.08f : 0.35f) + (trial.HasFlag(Trial.Tenebrism) ? 0.92f : 0.65f) * Look.Smooth(footY, fadeTop, Y);
            // A column and a drum are round: their sides turn from the eye and darken before the edge.
            float across = MathF.Abs(X - (neck ? -0.15f : -0.3f) * bsn) / MathF.Max(0.05f, a0 * MathF.Abs(bc) + f0 * MathF.Abs(bsn) * 0.5f);
            float face = MathF.Sqrt(MathF.Max(0, 1 - MathF.Min(1, across) * MathF.Min(1, across)));
            v *= neck ? 0.62f + 0.38f * Look.Smooth(0f, 0.75f, face) : 0.62f + 0.38f * Look.Smooth(0f, 0.6f, face);
            plane[i] = v;
            SkinPx(ref p, mBody, v, skinL * 0.92f, skinY, skinP, X, Y);
        }, RBody);
        // Collarbones and the pit of the throat: drawn, not modelled.
        for (int sd = -1; sd <= 1; sd += 2)
        {
            var clav = Flat.Quad(B(sd * 0.16f, shY + 0.46f, 0.4f), B(sd * 0.6f, shY + 0.36f, 0.35f), B(sd * 1.15f, shY + 0.36f, 0.2f), 8);
            f.Stroke(clav, 0.035f, 0.02f, true, i => f.Reg[i] == RBody, (int i, float X, float Y, float t, float u, ref Px p) => { p.L *= 0.62f; }, 0);
        }
        f.Fill(Ellipse(B(0, shY + 0.47f, 0.4f), 0.07f, 0.05f, 10), i => f.Reg[i] == RBody, (int i, float X, float Y, ref Px p) => { p.L *= 0.55f; });
        if (s.Wrinkle > 0.55f || s.Hollow > 0.6f || s.Gaunt > 0.4f)
            for (int sd = -1; sd <= 1; sd += 2)
                f.Stroke(new[] { B(sd * nw * 0.75f, 0.75f, 0.3f), B(sd * 0.12f, shY + 0.42f, 0.4f) }, 0.03f, 0.02f, true, i => f.Reg[i] == RBody,
                    (int i, float X, float Y, float t, float u, ref Px p) => { p.L *= 0.72f; });

        // ── 2a. The trial's garb over the shoulders: a mantle, its clasp, the tunic in its opening ──
        Garb garb = Overrides.Garb ?? Trials.PickGarb(seed);
        bool garbOn = trial.HasFlag(Trial.Garb) && plate == null;
        byte mCloth = 0, mMetal = 0;
        var (clothY, clothP) = Look.T(accent == Hue.Gold ? Hue.Grey : accent, 0.3f);
        float claspY = shY + 0.3f;
        Vector2 clasp = B(0, claspY, 0.45f);
        float ClothLight(float X, float Y)
        {
            float a0 = 1.85f * sw, f0 = 0.65f;
            float ph = MathF.Atan2(-(key.X * bc - key.Z * bsn) / a0, (key.X * bsn + key.Z * bc) / f0);
            if (MathF.Sin(ph) < 0) ph += MathF.PI;
            float xt = a0 * MathF.Cos(ph) * bc + f0 * MathF.Sin(ph) * bsn + 0.1f * (nz.Fbm(Y * 2, 7.5f, 2) - 0.5f);
            float dd = (X - xt) * lsBody;
            float v = dd > 0.1f ? 1f : dd > -0.04f ? Look.HalfLight : Look.Shadow;
            v = v * (rig.KeyK * 0.85f + 0.15f) + rig.Amb * 0.3f;
            if (footY > fadeTop) v *= (trial.HasFlag(Trial.Tenebrism) ? 0.08f : 0.3f) + (trial.HasFlag(Trial.Tenebrism) ? 0.92f : 0.7f) * Look.Smooth(footY, fadeTop, Y);
            float across = MathF.Min(1, MathF.Abs(X + 0.3f * bsn) / MathF.Max(0.05f, a0 * MathF.Abs(bc) + f0 * MathF.Abs(bsn) * 0.5f));
            return v * (0.5f + 0.5f * Look.Smooth(0f, 0.6f, MathF.Sqrt(1 - across * across)));
        }
        void ClothPx(ref Px p, float X, float Y, float v, float baseL, float foldK)
        {
            // Folds hang from the shoulders and deepen toward the foot.
            float fold = 0.5f + 0.5f * MathF.Sin((X - clasp.X) * 11f + 7f * nz.Fbm(X * 1.2f, Y * 0.5f + 3, 2));
            float amt = foldK * Look.Smooth(shY - 0.2f, shY + 1.4f, Y);
            p.M = mCloth; p.L = baseL * v * (1 - 0.55f * amt * (1 - fold)) * (0.92f + 0.08f * nz.Fbm(X * 9, Y * 9, 2)); p.Y = clothY; p.P = clothP;
        }
        if (garbOn)
        {
            mCloth = c.Mat("cloth", skinRamp, Edge.None, 4, bg: 0.85f);
            mMetal = c.Mat("metal", skinRamp, Edge.None, 6, bg: 0.85f);
            float jx = nw * 1.05f + 0.12f;
            float Neckline(float X) { float u = Math.Clamp(MathF.Abs(X - clasp.X) / jx, 0, 1); return shY - 0.06f + (claspY - shY + 0.06f) * (1 - u * u); }
            float e = 0.25f * (foot - 4.5f);
            var mPts = new List<Vector2>
            {
                B(-2.45f * sw - e, foot, -0.2f), B(-2.3f * sw, shY + 1.3f, -0.25f), B(-2.0f * sw, shY + 0.68f, -0.3f), B(-1.3f * sw, shY + 0.26f, -0.35f),
                B(-jx - 0.06f, shY - 0.12f, -0.2f), B(-jx + 0.12f, shY - 0.42f, -0.3f), B(jx - 0.12f, shY - 0.42f, -0.3f), B(jx + 0.06f, shY - 0.12f, -0.2f),
                B(1.3f * sw, shY + 0.26f, -0.35f), B(2.0f * sw, shY + 0.68f, -0.3f), B(2.3f * sw, shY + 1.3f, -0.25f), B(2.45f * sw + e, foot, -0.2f),
            };
            var mPoly = Flat.Spline(mPts, false, 5);
            mPoly.Add(B(-2.45f * sw - e, foot, -0.2f));
            bool InNeck(float X, float Y) => MathF.Abs(X - clasp.X) < jx && Y < Neckline(X);
            f.Fill(mPoly, i => { var v = f.View(i % PW, i / PW); return !(f.Reg[i] == RBody && InNeck(v.X, v.Y)); }, (int i, float X, float Y, ref Px p) =>
            {
                float v = ClothLight(X, Y);
                float dx = X - clasp.X;
                if (InNeck(X, Y)) { ClothPx(ref p, X, Y, v * 0.35f, 0.42f, 0); return; }          // the collar behind the neck
                float open = Y > claspY ? 0.04f + 0.16f * (Y - claspY) : -1;
                if (MathF.Abs(dx) < open)
                {
                    // The tunic in the opening: darker, ribbed across.
                    p.M = mCloth; p.L = 0.2f * v * (0.75f + 0.25f * MathF.Sin(Y * 70)); p.Y = 0; p.P = 0.05f;
                    return;
                }
                bool trim = Y - Neckline(X) < 0.07f && MathF.Abs(dx) < jx + 0.1f || open > 0 && MathF.Abs(dx) < open + 0.06f;
                if (trim) { p.M = mMetal; p.L = 0.62f * v + 0.06f; p.Y = 0.75f; p.P = 0; return; }
                ClothPx(ref p, X, Y, v, 0.46f, 1f);
            }, RCloth);
            // The clasp at the throat: a gilt ring, a dark stone in it.
            f.Fill(Ellipse(clasp, 0.13f, 0.11f, 16), null, (int i, float X, float Y, ref Px p) =>
            {
                float d = Vector2.Distance(new Vector2(X, Y), clasp) / 0.12f;
                p.M = mMetal; p.L = d < 0.45f ? 0.3f : 0.85f; p.Y = d < 0.45f ? 0 : 0.85f; p.P = d < 0.45f ? 0.9f : 0;
            }, RMetal);
            info.Add(garb.ToString().ToLower());
        }

        // ── 2b. A second chin, under the first, on a fat sitter ──
        float jowlW = 0, fat2 = s.Fat;
        if (fat2 > 0.3f)
        {
            float fl0 = s.FaceLen;
            jowlW = (0.5f * (s.JawW + s.ChinW) + 0.32f * fat2) * 0.82f;
            jowlW = MathF.Min(jowlW, 0.92f * hr.A(0.88f * fl0)); // under the jaw, never wider than it
            Vector2 chinP = hr.S(0, hr.ChinY - 0.01f), lft = hr.S(-jowlW, 0.88f * fl0), rgt = hr.S(jowlW, 0.88f * fl0);
            float drop = 0.1f + 0.16f * fat2;
            var bottom = new Vector2(chinP.X, chinP.Y + drop);
            var lobe = Flat.Spline(new[] { lft, new Vector2(lft.X + 0.05f, bottom.Y - 0.05f), bottom, new Vector2(rgt.X - 0.05f, bottom.Y - 0.05f), rgt,
                                           new Vector2(chinP.X, 0.8f * fl0) }, true, 6);
            f.Fill(lobe, null, (int i, float X, float Y, ref Px p) =>
            {
                float v = PlaneAt(X, Y, lft.X, rgt.X) * (fromAbove ? 0.92f : 1f);
                // The fold faces down: its lower part turns from a light above.
                if (fromAbove) v *= 1 - 0.22f * Look.Smooth(chinP.Y + 0.5f * drop, bottom.Y, Y);
                plane[i] = v;
                SkinPx(ref p, mSkin, v, skinL, skinY, skinP, X, Y);
            }, RHead);
        }

        // ── 3. The head ──
        var headPoly = hr.Outline(hr.Crown, hr.ChinY, _ => 0);
        f.Fill(headPoly, null, (int i, float X, float Y, ref Px p) =>
        {
            var (l, rr) = hr.Edges(Y);
            float v = PlaneAt(X, Y, l, rr);
            v *= Relief(X, Y, v);
            // Under the jaw the form faces down, away from a light above.
            if (fromAbove && Y > 0.92f * s.FaceLen && MathF.Min(X - l, rr - X) < 0.18f) v *= 0.8f;
            plane[i] = v;
            SkinPx(ref p, mSkin, v, skinL, skinY, skinP, X, Y);
            if (hr.Local(X, Y, out var q)) Marks(ref p, q, X, Y);
        }, RHead);

        void Marks(ref Px p, Vector3 q, float X, float Y)
        {
            if (g.Freckles && a.Skin is not SkinColor.Dark && q.Y > -0.25f && q.Y < 0.5f && MathF.Abs(q.X) < 0.75f)
            {
                var (d1, _, _) = nz.Voronoi(q.X * 18 + 40, q.Y * 18);
                if (d1 < 0.16f && nz.Fbm(q.X * 3, q.Y * 3) > 0.45f) { p.L *= 0.72f; p.Y = MathF.Max(p.Y, 0.5f); }
            }
            if (s.Spots > 0.2f)
            {
                var (d1, _, id2) = nz.Voronoi(q.X * 7 + 11, q.Y * 7 - 3);
                if ((id2 & 7) == 0 && d1 < 0.22f * s.Spots) { p.L *= 0.75f; p.Y = MathF.Max(p.Y, 0.45f); p.P *= 0.5f; }
            }
            if (g.Moles > 0 && Vector2.Distance(new Vector2(q.X, q.Y), g.MoleAt) < 0.03f) p.L *= 0.3f;
            // Blood under the skin: the cheeks flush toward purple.
            float cx2 = (MathF.Abs(q.X) - 0.5f) / 0.22f, cy2 = (q.Y - 0.22f) / 0.2f;
            p.P = MathF.Min(1, p.P + 0.25f * MathF.Exp(-(cx2 * cx2 + cy2 * cy2)) * g.Flush);
        }

        // The crease where the chin sits on the second.
        if (jowlW > 0)
        {
            var crease = Flat.Quad(hr.S(-jowlW * 0.72f, 0.97f * s.FaceLen), hr.S(0, hr.ChinY - 0.01f) + new Vector2(0, 0.035f), hr.S(jowlW * 0.72f, 0.97f * s.FaceLen), 12);
            f.Stroke(crease, 0.03f, 0.03f, true, i => f.Reg[i] == RHead, (int i, float X, float Y, float t, float u, ref Px p) => { p.L *= 0.5f; p.P = MathF.Min(1, p.P + 0.06f); });
        }

        bool OnFace(int i) => f.Reg[i] == RHead || f.Reg[i] == RNose;
        bool OnSkin(int i) => f.Reg[i] is RHead or RNose or REye or RLip or RBeard;
        Vector2 S(float x, float y, float dz = 0) => hr.S(x, y, dz);
        float lsLocal = Ll.X >= 0 ? 1 : -1; // the side of the face, in its own frame, the light comes from

        // ── 4. The nose: its mass, its planes, what it casts ──
        float fl = s.FaceLen, tipY = 0.4f * s.NoseLen + s.TipDrop, nwid = s.NoseW;
        float tipDz = 0.28f + s.NoseProj + 0.5f * s.Hump;
        // A crooked nose leans its lower half off the line of the face.
        Vector2 SN(float x, float y, float dz = 0) => S(x + qk.NoseBend * Look.Smooth(-0.05f, tipY + 0.05f, y), y, dz);
        Vector2 root = SN(0, -0.08f, 0.03f), tip = SN(0, tipY, tipDz), colum = SN(0, tipY + 0.075f, tipDz - 0.1f);
        Vector2 WingP(int sd) => SN(sd * 0.17f * nwid, tipY + 0.035f, 0.06f);
        Vector2 TipP(int sd) => SN(sd * 0.075f * nwid, tipY - 0.005f, tipDz - 0.03f);
        Vector2 RootP(int sd) => SN(sd * 0.07f, -0.06f, 0.02f);
        var nosePoly = new List<Vector2> { RootP(-1), TipP(-1), WingP(-1), colum, WingP(1), TipP(1), RootP(1) };
        float noseLit = 0.92f * (rig.KeyK * 0.85f + 0.15f) + rig.Amb * 0.3f;
        f.Fill(nosePoly, null, (int i, float X, float Y, ref Px p) =>
        {
            float v = f.Reg[i] == RHead || f.Reg[i] == RNose ? plane[i] : 1f;
            // The nose stands out of the face and has two sides of its own: the one toward the light is lit
            // wherever the face's shadow falls. Under a side light it took the face's planes and was lost in the
            // cheeks either side of it, and the face read as having none.
            float t = Math.Clamp((Y - root.Y) / MathF.Max(0.01f, tip.Y - root.Y), 0, 1);
            if ((X - (root.X + (tip.X - root.X) * t)) * lsLocal > 0) v = MathF.Max(v, noseLit);
            plane[i] = v;
            SkinPx(ref p, mSkin, v, skinL, skinY, skinP, X, Y);
        }, RNose);
        // The side of the nose turned from the light.
        int shadeSide = -(int)lsLocal;
        f.Fill(new[] { root, tip, TipP(shadeSide), WingP(shadeSide), SN(shadeSide * 0.12f, tipY - 0.12f, 0.05f) }, i => OnFace(i),
            (int i, float X, float Y, ref Px p) => { p.L *= 0.48f; p.P = MathF.Min(1, p.P + 0.08f); });
        // Where its lit side meets the cheek the nose turns from the eye: a soft edge, or a nose lit as the cheek
        // beside it is lost in it.
        f.Stroke(new[] { RootP((int)lsLocal), TipP((int)lsLocal) + new Vector2(lsLocal * 0.04f * nwid, 0), WingP((int)lsLocal) }, 0.03f, 0.02f, true, i => OnFace(i),
            (int i, float X, float Y, float t, float u, ref Px p) => { p.L *= 0.8f - 0.12f * t; });
        // Its underside, and the cast shadow it throws on the lip and the cheek. The underside faces down, so only
        // a light from below leaves it unshaded: it is what says a nose is there when the light is from in front.
        if (!fromAbove && key.Y < 0.5f)
            f.Fill(new[] { WingP(-1), TipP(-1), tip, TipP(1), WingP(1), colum }, i => OnFace(i), (int i, float X, float Y, ref Px p) => { p.L *= 0.62f; });
        if (fromAbove)
        {
            f.Fill(new[] { WingP(-1), TipP(-1), tip, TipP(1), WingP(1), colum }, i => OnFace(i), (int i, float X, float Y, ref Px p) => { p.L *= 0.52f; });
            var sv = Vector2.Normalize(new Vector2(-key.X, -key.Y)) * (0.1f + 0.22f * (1 - MathF.Abs(key.Z)));
            f.Fill(new[] { WingP(shadeSide), colum, colum + sv, WingP(shadeSide) + sv * 0.8f, tip + sv * 0.6f }, i => f.Reg[i] == RHead,
                (int i, float X, float Y, ref Px p) => { p.L *= 0.46f; p.P = MathF.Min(1, p.P + 0.06f); });
        }
        // The ridge catching the light.
        f.Stroke(new[] { SN(lsLocal * 0.03f, -0.02f, 0.05f), SN(lsLocal * 0.035f, tipY - 0.04f, tipDz - 0.02f) }, 0.035f, 0.045f, true, i => f.Reg[i] == RNose,
            (int i, float X, float Y, float t, float u, ref Px p) => { p.L *= 1.25f; });
        // Nostrils and the wings' creases.
        for (int sd = -1; sd <= 1; sd += 2)
        {
            var nc = SN(sd * 0.075f * nwid, tipY + 0.07f, tipDz - 0.12f);
            f.Fill(Ellipse(nc, 0.05f * nwid * (0.55f + 0.45f * MathF.Abs(hr.Cos)), 0.028f, 10), i => OnFace(i), (int i, float X, float Y, ref Px p) => { p.L *= 0.22f; });
            var wing = Flat.Quad(SN(sd * 0.1f * nwid, tipY - 0.03f, 0.12f), SN(sd * 0.23f * nwid, tipY + 0.0f, 0.06f), SN(sd * 0.13f * nwid, tipY + 0.085f, 0.06f), 8);
            f.Stroke(wing, 0.03f, 0.03f, true, i => OnFace(i), (int i, float X, float Y, float t, float u, ref Px p) => { p.L *= sd == shadeSide ? 0.45f : 0.7f; });
        }

        // ── 5. The sockets, the cheek under the bone ──
        var eyeC = new Vector2[2];
        for (int e = 0; e < 2; e++)
        {
            int sd = e == 0 ? -1 : 1;
            float ex = sd * s.EyeSep + g.AsymEye * 0.01f * sd, ey = s.EyeY + qk.EyeDy[e];
            eyeC[e] = new Vector2(ex, ey);
            var sock = new List<Vector2>();
            for (int q = 0; q < 18; q++)
            {
                float t = q / 18f * MathF.PI * 2;
                // The socket keeps a grown skull's size however small the eye in it: an adult's eyes sit deep.
                float rx = (0.07f + s.EyeW) * 1.22f * qk.EyeK[e], ry = (MathF.Sin(t) < 0 ? MathF.Max(s.EyeH, 0.075f) + 0.13f : MathF.Max(s.EyeH, 0.075f) + 0.07f + 0.05f * s.Bags) * qk.EyeK[e];
                sock.Add(S(ex - sd * 0.02f + rx * MathF.Cos(t), ey - 0.03f + ry * MathF.Sin(t), -0.04f));
            }
            float depth = (sd == shadeSide ? 0.6f : 0.8f) - 0.12f * s.Hollow - 0.1f * s.Gaunt;
            if (!fromAbove) depth = 0.88f;
            f.Fill(sock, i => OnFace(i), (int i, float X, float Y, ref Px p) => { p.L *= depth; p.P = MathF.Min(1, p.P + 0.05f); });
            if (s.Hollow > 0.25f)
            {
                float hk = 1 + 0.6f * s.Gaunt;
                var hol = Ellipse(S(sd * 0.5f, (0.42f + 0.04f * s.Gaunt) * fl, -0.03f), 0.15f * hk * MathF.Max(0.3f, MathF.Abs(hr.Cos + sd * hr.Sin * 0.3f)), 0.1f * hk, 12);
                f.Fill(hol, i => f.Reg[i] == RHead, (int i, float X, float Y, ref Px p) => { p.L *= 1 - 0.25f * s.Hollow - 0.12f * s.Gaunt; p.P = MathF.Min(1, p.P + 0.06f * s.Gaunt); });
            }
            if (s.Gaunt > 0.3f)
            {
                // The bone standing out over the hollow, and the temple sunk above the brow's end.
                var bone = Flat.Quad(S(sd * 0.36f, 0.17f * fl, 0.02f), S(sd * 0.62f, 0.2f * fl, 0), S(sd * 0.8f, 0.12f * fl, -0.04f), 8);
                f.Stroke(bone, 0.05f, 0.03f, true, i => f.Reg[i] == RHead, (int i, float X, float Y, float t, float u, ref Px p) => { p.L *= 1 + 0.18f * s.Gaunt * (sd == shadeSide ? 0.5f : 1f); });
                var tmp = Ellipse(S(sd * 0.78f, -0.3f, -0.05f), 0.09f * MathF.Max(0.3f, MathF.Abs(hr.Cos + sd * hr.Sin * 0.3f)), 0.13f, 10);
                f.Fill(tmp, i => f.Reg[i] == RHead, (int i, float X, float Y, ref Px p) => { p.L *= 1 - 0.28f * s.Gaunt; });
            }
            if (s.Fat > 0.3f && sd != shadeSide)
            {
                // A fat cheek takes the light as a round.
                var pad = Ellipse(S(sd * 0.5f, 0.5f * fl, 0.05f), 0.18f * MathF.Max(0.3f, MathF.Abs(hr.Cos + sd * hr.Sin * 0.3f)), 0.12f, 14);
                f.Fill(pad, i => f.Reg[i] == RHead, (int i, float X, float Y, ref Px p) => { p.L *= 1 + 0.14f * s.Fat; });
            }
        }

        // ── 6. The eyes ──
        var (iL, iY, iP) = IrisTone(a.Eyes);
        // A small head opens its eyes a little wider than it should, or a grown eye shrinks to a line under its lid.
        float legible = 1 + 0.25f * Look.Smooth(1.3f, 0.75f, g.ShotK);
        var irisAt = new Vector2[2];
        var irisR = new float[2];
        for (int e = 0; e < 2; e++)
        {
            int sd = e == 0 ? -1 : 1;
            float ex = eyeC[e].X, ey = eyeC[e].Y;
            float tl = s.Tilt * s.EyeW * 0.45f;
            float ew = s.EyeW * 1.08f * qk.EyeK[e], eh = s.EyeH * 1.3f * qk.EyeK[e] * legible;
            var inner = new Vector2(ex - sd * ew, ey + tl + 0.01f);
            var outer = new Vector2(ex + sd * ew, ey - tl);
            float skew = s.Skew * sd * ew * 0.5f;
            float upH = eh * (1.25f - 0.55f * s.Hood) * (g.Expr == 4 ? 0.7f : 1);
            var up = Flat.Quad(hr.S(inner, -0.03f), S(ex + skew, ey - upH * 2 + tl * 0.2f, -0.01f), hr.S(outer, -0.03f), 10);
            var lo = Flat.Quad(hr.S(outer, -0.03f), S(ex - skew * 0.5f, ey + eh * s.LowerK * 1.6f, -0.02f), hr.S(inner, -0.03f), 10);
            var eyePoly = new List<Vector2>(up); eyePoly.AddRange(lo);
            // Visible only where the face is: the far eye goes behind the nose and the cheek.
            // The white was drawn darker than the skin round it, and a dark face's eyes read as holes. Legible, it
            // is lighter than any skin and keeps more of its light in the shadow: a wet eye catches what there is.
            bool brightEyes = lg.HasFlag(Legibility.Eyes);
            float sclL = brightEyes ? 0.5f + 0.3f * skinL : skinL * 0.62f + 0.08f;
            f.Fill(eyePoly, i => OnFace(i), (int i, float X, float Y, ref Px p) =>
            {
                float v = plane[i];
                float lidShade = brightEyes ? (Flat.Dist(up, X, Y, false) < eh * 0.3f ? 0.86f : 1f) : Flat.Dist(up, X, Y, false) < eh * 0.4f ? 0.7f : 1f;
                p.M = mFeat; p.L = sclL * (brightEyes ? 0.62f + 0.38f * v : 0.45f + 0.55f * v) * lidShade; p.Y = skinY * 0.3f; p.P = skinP * 0.3f + 0.05f;
            }, REye);
            // The iris, turned with the gaze, cut by the lids.
            float gx = (g.GazeX + qk.Gaze[e].X) * s.EyeW * 0.38f, gy = (g.GazeY + qk.Gaze[e].Y) * s.EyeH * 0.4f;
            float ir = ew * 0.5f * s.IrisK;
            // A grown eye rests its iris on the lower lid and tucks its top under the upper; only a stare shows white all round.
            bool stare = g.ScleralShow || g.Expr == 5;
            float seat = stare ? -0.005f : MathF.Min(0.8f * s.LowerK * eh - 0.92f * ir, -0.005f);
            var ic = S(ex + gx, ey + seat + gy * (stare ? 1 : 0.5f), -0.01f);
            float irx = MathF.Abs(S(ex + gx + ir, ey, -0.01f).X - S(ex + gx - ir, ey, -0.01f).X) / 2;
            irisAt[e] = ic; irisR[e] = ir;
            float pr = ir * g.PupilK * qk.PupilK[e] * (g.Has("pupils") ? 1.2f : 1);
            f.Fill(Ellipse(ic, irx, ir, 20), i => f.Reg[i] == REye, (int i, float X, float Y, ref Px p) =>
            {
                float dx = (X - ic.X) / MathF.Max(irx, 1e-3f), dy = (Y - ic.Y) / ir, rr = MathF.Sqrt(dx * dx + dy * dy);
                float lidShade = Flat.Dist(up, X, Y, false) < eh * 0.25f ? 0.75f : 1f;
                float L = (iL * 0.85f + 0.12f) * (rr > 0.78f ? (brightEyes ? 0.32f : 0.5f) : 1f) * (brightEyes ? 0.68f + 0.32f * plane[i] : 0.55f + 0.45f * plane[i]) * lidShade;
                float pupil = g.Has("pupils") ? MathF.Abs(dx) * 3.2f + MathF.Abs(dy) * 0.6f : rr * ir / pr;
                if (pupil < 1) L = 0.03f;
                p.M = mFeat; p.L = L; p.Y = iY; p.P = iP;
            }, REye);
            // The eye's contour, drawn in whole cells. At the size a face is drawn an eye is a few cells wide and two
            // or three high, the brow, the crease and the lid lie within three rows of each other, and all of it lies
            // in the socket's shadow: a lid line under a cell wide was averaged into that shadow and the three ran into
            // one dark smudge with a speck of white in it. Legible, an eye light gives back round the open eye the
            // light the socket took, and on the side in shadow brings the skin there up to half its light (and out of
            // the shadow's purple), as a painter picks out the far eye with what the room throws back; the lid line
            // then has something to be dark against, and it is a cell wide and more at the outer corner.
            float cell = 1f / scale;
            float cr = eh * (1.6f - 0.7f * s.Hood) + 0.05f;
            var crease = Flat.Quad(S(inner.X + sd * 0.03f, inner.Y - 0.05f, -0.02f), S(ex + skew, ey - cr * 2 + 0.06f, 0), S(outer.X + sd * 0.03f, outer.Y - 0.05f - 0.04f * s.Hood, -0.02f), 10);
            if (brightEyes)
            {
                Vector2 c0 = hr.S(inner, -0.03f), c1 = hr.S(outer, -0.03f), mid = (c0 + c1) / 2 + new Vector2(0, -0.2f * eh);
                float rx = Vector2.Distance(c0, c1) / 2 + 2f * cell, ry = 1.8f * eh + 2f * cell;
                float target = skinL * (sd == shadeSide ? EyeFill : EyeLit);
                f.Fill(Ellipse(mid, rx, ry, 24), i => OnFace(i), (int i, float X, float Y, ref Px p) =>
                {
                    float dx = (X - mid.X) / rx, dy = (Y - mid.Y) / ry;
                    float w = Look.Smooth(1f, 0.5f, MathF.Sqrt(dx * dx + dy * dy));
                    if (p.L < target) { float k = (target - p.L) / MathF.Max(target, 1e-3f) * w; p.L += (target - p.L) * w; p.Y += (skinY - p.Y) * k; p.P += (skinP - p.P) * k; }
                });
            }
            // The upper lid: the one line every eye has, heavy toward the outer corner (the path runs from the inner
            // corner to the outer, for both eyes). Legible, it runs on a little past the outer corner and is not
            // tapered there, so the corner keeps its weight.
            float lashIn = brightEyes ? MathF.Max(0.026f, 0.8f * cell) : 0.026f, lashOut = brightEyes ? MathF.Max(0.04f, 1.35f * cell) : 0.04f;
            var lidUp = up.Select(q => q + new Vector2(0, -0.012f - (brightEyes ? 0.2f * lashOut : 0))).ToList();
            if (brightEyes)
            {
                var run = Vector2.Normalize(lidUp[^1] - lidUp[^3]);
                lidUp.Add(lidUp[^1] + run * 0.7f * cell + new Vector2(0, 0.2f * cell));
            }
            f.Stroke(lidUp, lashIn, lashOut, !brightEyes, i => OnFace(i) || f.Reg[i] == REye,
                (int i, float X, float Y, float t, float u, ref Px p) => { p.M = mFeat; p.L = 0.03f + 0.04f * skinL; p.P = MathF.Min(1, p.P + 0.1f); });
            // The lower lid, lighter, and the crease above, lower with age; legible, the lower lid runs nearly corner to
            // corner and the crease is fainter, or it is one more dark line beside the lid's.
            var lowMid = brightEyes ? lo.GetRange(1, 9) : lo.GetRange(2, 7);
            float lowW = brightEyes ? MathF.Max(0.022f, 0.8f * cell) : 0.022f;
            f.Stroke(lowMid, lowW, lowW, true, i => OnFace(i), (int i, float X, float Y, float t, float u, ref Px p) => { p.L *= brightEyes ? 0.66f : 0.62f; });
            f.Stroke(crease, 0.025f, 0.025f, true, i => OnFace(i), (int i, float X, float Y, float t, float u, ref Px p) => { p.L *= brightEyes ? 0.8f : 0.66f; });
            if (qk.Has(Quirk.DoubleLids))
            {
                // A second lid under the first, and a second crease above: an eye drawn twice.
                var low2 = lowMid.Select(q => q + new Vector2(0, 0.05f + 0.02f * s.Bags)).ToList();
                f.Stroke(low2, 0.022f, 0.022f, true, i => OnFace(i), (int i, float X, float Y, float t, float u, ref Px p) => { p.L *= 0.6f; });
                var cr2 = crease.Select(q => q + new Vector2(0, -0.045f)).ToList();
                f.Stroke(cr2, 0.02f, 0.02f, true, i => OnFace(i), (int i, float X, float Y, float t, float u, ref Px p) => { p.L *= 0.72f; });
            }
            if (s.Bags > 0.3f)
            {
                var bag = Flat.Quad(S(inner.X + sd * 0.02f, inner.Y + 0.09f, -0.02f), S(ex, ey + s.EyeH + 0.15f, -0.01f), S(outer.X, outer.Y + 0.08f, -0.02f), 8);
                f.Stroke(bag, 0.025f, 0.02f, true, i => OnFace(i), (int i, float X, float Y, float t, float u, ref Px p) => { p.L *= 1 - 0.3f * s.Bags; });
            }
            // The brow: a tapered stroke of hair over the ridge.
            if (!g.Has("no brows"))
            {
                float lift = s.BrowLift + g.AsymBrow * 0.015f * sd;
                float by = ey - s.EyeH - 0.11f - lift;
                var brow = Flat.Quad(S(ex - sd * s.EyeW * 0.95f, by + 0.015f, 0.03f), S(ex + sd * s.EyeW * 0.15f, by - s.BrowArch * 2, 0.04f), S(ex + sd * s.EyeW * 1.35f, by + 0.04f + 0.03f * s.Hood, 0.02f), 10);
                float th = s.BrowThick * 2.2f;
                var bdir = Vector2.Normalize(brow[^1] - brow[0]);
                f.Stroke(brow, th * 1.1f, th * 0.45f, false, i => OnFace(i), (int i, float X, float Y, float t, float u, ref Px p) =>
                {
                    float L = (MathF.Min(hairL, 0.55f) * 0.8f + 0.04f) * (0.55f + 0.45f * plane[i]);
                    p.M = mBrow; p.L = L; p.Y = hairY * 0.8f; p.P = hairP * 0.8f + 0.05f;
                    stamps.Add(i % PW, i / PW, mBrow, Vector2.Normalize(bdir + new Vector2(0, -0.35f)), L, 0, Strands.Straight);
                });
            }
        }

        // ── 7. The mouth ──
        float mY = s.MouthY * fl, mw = 0.3f * s.MouthW, droop = -s.Corner * 1.4f;
        bool[] mouthGap = null;
        Vector2 M(float x, float y, float dz = 0) => S(x, y, dz + 0.02f);
        float liftL = qk.LiftL, liftR = qk.LiftR;
        var cornerL = M(-mw, mY + droop + g.AsymMouth * 0.01f - liftL); var cornerR = M(mw, mY + droop - g.AsymMouth * 0.01f - liftR);
        var line = Flat.Spline(new[] { cornerL, M(-mw * 0.5f, mY + 0.01f - 0.3f * liftL), M(0, mY + 0.014f), M(mw * 0.5f, mY + 0.01f - 0.3f * liftR), cornerR }, false, 4);
        var upperLip = Flat.Spline(new[] { cornerL, M(-mw * 0.55f, mY - 0.045f * s.LipU - 0.3f * liftL), M(-0.075f, mY - 0.072f * s.LipU), M(0, mY - 0.058f * s.LipU), M(0.075f, mY - 0.072f * s.LipU), M(mw * 0.55f, mY - 0.045f * s.LipU - 0.3f * liftR), cornerR }, false, 4);
        var upperPoly = new List<Vector2>(upperLip); var back = new List<Vector2>(line); back.Reverse(); upperPoly.AddRange(back);
        var lowerLip = Flat.Spline(new[] { cornerR, M(mw * 0.5f, mY + 0.06f * s.LipL + 0.6f * s.Open - 0.3f * liftR), M(0, mY + 0.085f * s.LipL + s.Open), M(-mw * 0.5f, mY + 0.06f * s.LipL + 0.6f * s.Open - 0.3f * liftL), cornerL }, false, 4);
        var lowerPoly = new List<Vector2>(line); lowerPoly.AddRange(lowerLip);
        var (lipY, lipP) = Look.T(g.LipHue, g.LipHue == Hue.Grey ? 0 : 0.6f);
        f.Fill(upperPoly, i => OnFace(i), (int i, float X, float Y, ref Px p) =>
        {
            float v = plane[i] * (fromAbove ? 0.62f : 1.05f);
            p.M = mFeat; p.L = (skinL * 0.62f + 0.05f) * v; p.Y = lipY + (skinY - lipY) * 0.4f; p.P = lipP + (skinP - lipP) * 0.4f;
        }, RLip);
        f.Fill(lowerPoly, i => OnFace(i), (int i, float X, float Y, ref Px p) =>
        {
            float v = plane[i] * (fromAbove ? 1f : 0.7f);
            float hl = MathF.Abs(X - M(0, mY).X) < mw * 0.35f && Y < mY + 0.05f * s.LipL && Y > mY + 0.025f ? 1.18f : 1;
            p.M = mFeat; p.L = (skinL * 0.7f + 0.06f) * v * hl; p.Y = lipY + (skinY - lipY) * 0.4f; p.P = lipP + (skinP - lipP) * 0.4f;
        }, RLip);
        if (s.Open > 0)
        {
            var gap = Flat.Spline(new[] { cornerL, M(-mw * 0.55f, mY + s.Open * 0.62f - 0.3f * liftL), M(0, mY + s.Open * 0.8f), M(mw * 0.55f, mY + s.Open * 0.62f - 0.3f * liftR), cornerR,
                                          M(mw * 0.5f, mY - s.Open * 0.25f - 0.3f * liftR), M(0, mY - s.Open * 0.3f), M(-mw * 0.5f, mY - s.Open * 0.25f - 0.3f * liftL) }, true, 4);
            mouthGap = new bool[PW * PH];
            var gapMask = mouthGap;
            f.Fill(gap, null, (int i, float X, float Y, ref Px p) => { p.M = mFeat; p.L = 0.03f; p.Y = 0; p.P = 0.25f; gapMask[i] = true; });
        }
        bool teethShown = qk.TeethKind > 0 && s.Open > 0.04f;
        f.Stroke(line, 0.035f, 0.035f, true, i => OnSkin(i), (int i, float X, float Y, float t, float u, ref Px p) =>
        {
            if (teethShown && t > 0.1f && t < 0.9f) return;
            p.M = mFeat; p.L = 0.04f; p.P = MathF.Min(1, p.P + 0.1f);
        });
        // A smile presses a crease beside each lifted corner.
        for (int sd = -1; sd <= 1; sd += 2)
        {
            float lift = sd < 0 ? liftL : liftR;
            if (lift < 0.03f) continue;
            float cy0 = mY + droop - lift;
            var crease = Flat.Quad(M(sd * mw * 1.04f, cy0 - 0.07f), M(sd * mw * 1.2f, cy0 + 0.0f), M(sd * mw * 1.08f, cy0 + 0.08f), 8);
            f.Stroke(crease, 0.03f, 0.022f, true, i => f.Reg[i] == RHead, (int i, float X, float Y, float t, float u, ref Px p) => { p.L *= 0.68f; });
        }
        // The shadow under the lower lip, where the chin turns in.
        if (fromAbove)
        {
            var under = Flat.Spline(new[] { M(-mw * 0.45f, mY + 0.085f * s.LipL), M(0, mY + 0.11f * s.LipL + s.Open), M(mw * 0.45f, mY + 0.085f * s.LipL), M(0, mY + 0.17f * s.LipL + s.Open) }, true, 5);
            f.Fill(under, i => f.Reg[i] == RHead, (int i, float X, float Y, ref Px p) => { p.L *= 0.62f; });
        }

        // ── 8. What age draws on a face, and what every adult face carries faintly ──
        float grown = Look.Smooth(0.05f, 0.45f, s.Age);
        float w = s.Wrinkle, wf = MathF.Max(MathF.Max(w, 0.5f * s.Fat + 0.3f * s.Gaunt), 0.3f + 0.14f * grown);   // the cheek's fold: age, a fat cheek over it, a gaunt one, or faintly any grown face
        if (wf > 0.15f)
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var fold = Flat.Quad(S(sd * 0.19f * nwid, tipY + 0.02f, 0.06f), S(sd * 0.4f * s.MouthW, mY - 0.12f, 0.03f), S(sd * 0.36f * s.MouthW, mY + 0.07f, 0.02f), 10);
                float depth = 1 - 0.35f * Look.Smooth(0.15f, 0.8f, wf) * (sd == shadeSide ? 1.2f : 0.9f);
                f.Stroke(fold, 0.035f, 0.02f, true, i => f.Reg[i] == RHead, (int i, float X, float Y, float t, float u, ref Px p) => { p.L *= depth; });
                if (w > 0.55f)
                {
                    f.Stroke(new[] { M(sd * mw * 1.05f, mY + 0.03f), M(sd * mw * 1.15f, mY + 0.24f) }, 0.03f, 0.02f, true, i => f.Reg[i] == RHead,
                        (int i, float X, float Y, float t, float u, ref Px p) => { p.L *= 0.7f; });
                    float cx = sd * (s.EyeSep + s.EyeW * 1.1f);
                    for (int q = -1; q <= 1; q++)
                        f.Stroke(new[] { S(cx, s.EyeY + q * 0.035f, -0.02f), S(cx + sd * 0.11f, s.EyeY + q * 0.07f - 0.01f, -0.04f) }, 0.022f, 0.015f, true, i => f.Reg[i] == RHead,
                            (int i, float X, float Y, float t, float u, ref Px p) => { p.L *= 0.68f; });
                }
            }
        if (w > 0.45f)
            for (int q = 0; q < 2 + (int)(w * 2); q++)
            {
                float yy = -0.42f - q * 0.075f;
                var row = new List<Vector2>();
                for (int t = 0; t <= 10; t++) { float x = -0.42f + 0.84f * t / 10; row.Add(S(x, yy + 0.015f * MathF.Sin(x * 7 + q), 0.01f)); }
                f.Stroke(row, 0.022f, 0.022f, true, i => f.Reg[i] == RHead, (int i, float X, float Y, float t, float u, ref Px p) => { p.L *= 0.72f; });
            }
        if (g.Has("veins"))
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var vein = Flat.Spline(new[] { S(sd * 0.72f, -0.55f), S(sd * 0.8f, -0.35f), S(sd * 0.76f, -0.18f), S(sd * 0.84f, 0.02f) }, false, 5);
                f.Stroke(vein, 0.025f, 0.02f, true, i => f.Reg[i] == RHead, (int i, float X, float Y, float t, float u, ref Px p) => { p.L *= 0.8f; p.Y = 0; p.P = 0.95f; });
            }
        if (g.Has("seam"))
        {
            float sd = g.AsymEye >= 0 ? 1 : -1;
            var seam = Flat.Spline(new[] { S(sd * 0.82f, -0.4f), S(sd * 0.5f, 0.15f), S(sd * 0.3f, 0.6f), S(sd * 0.12f, 1.0f * fl) }, false, 6);
            f.Stroke(seam, 0.03f, 0.03f, true, i => OnFace(i), (int i, float X, float Y, float t, float u, ref Px p) => { p.M = mInk; p.L = 0.05f; });
            for (int q = 1; q < seam.Count - 1; q += 2)
            {
                var tn = Vector2.Normalize(seam[q + 1] - seam[q - 1]);
                var nrm = new Vector2(-tn.Y, tn.X) * 0.055f;
                f.Stroke(new[] { seam[q] - nrm, seam[q] + nrm }, 0.022f, 0.022f, false, i => OnFace(i), (int i, float X, float Y, float t, float u, ref Px p) => { p.L *= 0.35f; });
            }
            info.Add("seam");
        }

        // ── 9. A beard ──
        if (hair.Beard > 0)
            f.Fill(headPoly, i => f.Reg[i] is RHead or RLip, (int i, float X, float Y, ref Px p) =>
            {
                if (!hr.Local(X, Y, out var q) || !hair.BeardOn(q, s, nz, out var fb)) return;
                if (hair.BeardShape == Strands.Stubble)
                {
                    float kb = 0.62f + 0.38f * (1 - hairL);
                    p.L *= fb.Strand > 0.62f ? kb * 0.75f : kb * 1.05f;
                    p.Y += (hairY - p.Y) * 0.5f; p.P += (hairP - p.P) * 0.5f;
                    return;
                }
                // Near its upper edge the beard thins into locks with skin between them.
                if (hair.Beard is 1 or 2 && fb.Strand < 0.75f * (1 - fb.Fade)) return;
                float v = plane[i];
                float L = MathF.Max(hairL * 0.95f, 0.12f) * (0.4f + 0.7f * v) * (0.5f + 0.5f * fb.Strand) * (0.75f + 0.25f * fb.Fade);
                p.M = mBeard; p.L = L; p.Y = hairY; p.P = hairP;
                f.Reg[i] = RBeard;
            });

        // ── 10. The jaw's shadow on the throat: cast from a light above, and under any light the throat is
        // tucked in under the jaw, where little light reaches ──
        {
            // Short and soft: the shadow takes the top of the neck, never all of it, or the head floats.
            int reach = (int)((fromAbove ? 0.12f + 0.14f * (1 - MathF.Abs(key.Z)) : 0.1f) * scale * Canvas.S);
            int shift = fromAbove ? (int)(-key.X * 0.15f * scale * Canvas.S) : 0;
            float jawK = fromAbove ? 0.5f : 0.3f;
            for (int px = 0; px < PW; px++)
            {
                int low = -1;
                int sx = Math.Clamp(px - shift, 0, PW - 1);
                for (int py = PH - 1; py >= 0; py--) { byte rg = f.Reg[py * PW + sx]; if (rg is RHead or RNose or RBeard or RLip) { low = py; break; } }
                if (low < 0) continue;
                for (int py = low + 1; py < Math.Min(PH, low + reach); py++)
                {
                    int i = py * PW + px;
                    if (f.Reg[i] != RBody) continue;
                    float t = (py - low) / (float)reach;
                    float dark = jawK * (1 - Look.Smooth(0.35f, 1f, t + 0.25f * (nz.Fbm(px * 0.05f, py * 0.02f, 2) - 0.5f)));
                    c.Px[i].L *= 1 - dark; c.Px[i].P = MathF.Min(1, c.Px[i].P + 0.1f * dark);
                }
            }
        }

        // ── 11. The ear on the near side, unless the hair is over it ──
        bool earsHidden = hair.HasCurtains || (hair.HasBack && hair.Len > 1.1f) || hair.Name == "cloud";
        if (!earsHidden)
            for (int sd = -1; sd <= 1; sd += 2)
            {
                if (MathF.Abs(yaw) > 0.12f && MathF.Sign(yaw) == sd) continue; // the far ear is behind the head
                float ay = 0.1f, ea = hr.A(ay), ez = hr.Z(ay);
                var ear = new List<Vector2>();
                for (int q = 0; q < 20; q++)
                {
                    float t = q / 20f * MathF.PI * 2;
                    float y = ay + 0.24f * s.EarS * MathF.Sin(t), z = ez - 0.1f + 0.13f * s.EarS * MathF.Cos(t);
                    float x = sd * (ea + 0.01f + 0.08f * s.EarS * (0.5f - 0.5f * MathF.Cos(t)));
                    ear.Add(hr.P(new Vector3(x, y, z)));
                }
                bool lit = sd * lsHead > 0 || MathF.Abs(key.Z) > 0.9f;
                f.Fill(ear, null, (int i, float X, float Y, ref Px p) =>
                {
                    float v = (lit ? 0.95f : 0.4f) * (rig.KeyK * 0.85f + 0.15f) + rig.Amb * 0.3f;
                    SkinPx(ref p, mSkin, v, skinL, skinY, skinP + 0.05f, X, Y);
                    plane[i] = v;
                }, REar);
                var concha = new List<Vector2>();
                for (int q = 0; q < 14; q++)
                {
                    float t = q / 14f * MathF.PI * 2;
                    concha.Add(hr.P(new Vector3(sd * (ea + 0.06f * s.EarS), ay + 0.03f + 0.12f * s.EarS * MathF.Sin(t), ez - 0.12f + 0.06f * s.EarS * MathF.Cos(t))));
                }
                f.Fill(concha, i => f.Reg[i] == REar, (int i, float X, float Y, ref Px p) => { p.L *= 0.5f; });
            }

        // ── 12. The hair over the skull, cut at the hairline; a fringe; curtains over the cheeks ──
        if (hairOutline != null)
        {
            var bare = BareFace(hr, hair, nz);
            float bald = hair.Bald;
            var (cl, crr) = hr.Extent(hr.Crown + 0.4f, 0);
            float ccx = (cl + crr) / 2, cw2 = (crr - cl) / 2;
            f.Fill(hairOutline, i => f.Reg[i] is RHead or RNose or REar or RBody, (int i, float X, float Y, ref Px p) =>
            {
                if (Y > hairBottom + 0.05f && !hair.HasBack) return;
                if (f.Reg[i] == RBody && !(hair.HasBack && Y < 0.9f)) return;
                if (f.Reg[i] != RBody && Flat.Inside(bare, X, Y)) return;
                if (bald > 0 && MathF.Pow((X - ccx) / (cw2 * 0.92f), 2) + MathF.Pow((Y - hr.Crown - 0.05f) / (0.15f + 1.0f * bald), 2) < 1) return;
                if (f.Reg[i] == RBody && Y > 0.35f) return;
                HairPx(i, X, Y, mHair, 1f, false);
                f.Reg[i] = RCap;
            });
            if (hair.HasFringe)
                f.Fill(FringePoly(hr, hair, nz), null, (int i, float X, float Y, ref Px p) => { HairPx(i, X, Y, mHair, 0.95f, false); }, RCap);
            if (hair.HasCurtains)
                foreach (var cur in Curtains(hr, hair, yaw, nz, hs))
                    f.Fill(cur, null, (int i, float X, float Y, ref Px p) => { HairPx(i, X, Y, mHair, 0.92f, true); }, RCurtain);

            // The hair's shadow on the brow under it, cast from a light above and, under any light, the skin
            // tucked under the hair's mass; and the same beside a curtain hanging past the cheek.
            {
                int reach = (int)((fromAbove ? 0.13f : 0.08f) * scale * Canvas.S), side = (int)(0.07f * scale * Canvas.S);
                float hk = fromAbove ? 0.58f : 0.38f;
                bool Skin(byte rg) => rg is RHead or RNose or REye or REar;
                if (reach > 0)
                    for (int px = 0; px < PW; px++)
                    {
                        int run = 0;
                        for (int py = 0; py < PH; py++)
                        {
                            int i = py * PW + px;
                            byte rg = f.Reg[i];
                            if (rg is RCap or RCurtain) { run = reach; continue; }
                            if (run > 0 && Skin(rg)) { c.Px[i].L *= 1 - hk * MathF.Pow(run / (float)reach, 1.4f); run--; }
                            else run = 0;
                        }
                    }
                if (side > 0)
                    for (int py = 0; py < PH; py++)
                        for (int dir = -1; dir <= 1; dir += 2)
                        {
                            int run = 0;
                            for (int q = 0; q < PW; q++)
                            {
                                int px = dir > 0 ? q : PW - 1 - q, i = py * PW + px;
                                byte rg = f.Reg[i];
                                if (rg is RCurtain) { run = side; continue; }
                                if (run > 0 && Skin(rg)) { c.Px[i].L *= 1 - 0.4f * MathF.Pow(run / (float)side, 1.4f); run--; }
                                else run = 0;
                            }
                        }
            }

            // Hair coming loose past its outline.
            float wisp = hair.Shape switch { Strands.Curly => 3.6f, Strands.Wavy => 3.0f, Strands.Straight => 2.2f, _ => 0.6f } * (hair.Slick ? 0.45f : 1f);
            var loose = new float[PW * PH];
            for (int i = 0; i < PW * PH; i++) if (f.Reg[i] is RHairB or RCap or RCurtain) loose[i] = wisp;
            Fringe.Grow(c, loose, i => f.Reg[i] == 0, stamps, mLoose, k, nz, hair.Shape, true);

            // A few locks escaping the hairline onto the brow.
            if (!hair.Slick && hair.Bald < 0.5f)
            {
                var stray = new float[PW * PH];
                float sl = hair.Shape == Strands.Curly ? 1.3f : 0.9f;
                for (int i = 0; i < PW * PH; i++) if (f.Reg[i] == RCap) stray[i] = sl;
                float browY = s.EyeY - s.EyeH - 0.16f;
                Fringe.Grow(c, stray, i => f.Reg[i] == RHead && f.View(i % PW, i / PW).Y < browY, stamps, mLoose, k, nz, hair.Shape, true);
            }
        }

        // ── 12b. The trial's garb over the head: a hood or a mail coif, or a circlet over the hair ──
        if (garbOn && garb is Garb.Hood or Garb.Coif)
        {
            bool coif = garb == Garb.Coif;
            float grow = coif ? 0.13f : MathF.Max(0.34f, vol + 0.1f);
            float yTop = s.EyeY - s.EyeH - (coif ? 0.36f : 0.46f);
            float yPeak = hr.Crown - grow;
            float yNeck = 0.6f * fl, yEnd = shY + (coif ? 0.6f : 1.0f), capeW = (coif ? 1.4f : 1.85f) * sw;
            (float mid, float half) Outer(float y)
            {
                if (y < yNeck)
                {
                    // A cowl's crown is a dome over the head, grown as the hair's cap is: never a cone.
                    float gy = grow * MathF.Sqrt(Look.Smooth(yPeak - 0.02f, hr.Crown + 0.3f, y));
                    var (l, r) = hr.Extent(Math.Clamp(y, hr.Crown + 0.01f, hr.ChinY), gy);
                    return ((l + r) / 2, (r - l) / 2);
                }
                var (l0, r0) = hr.Extent(yNeck, grow);
                float t = Look.Smooth(yNeck, yEnd, y);
                return (Look.Lerp((l0 + r0) / 2, 0, t), Look.Lerp((r0 - l0) / 2, capeW, t));
            }
            float inset = coif ? -0.1f : -0.04f, yBot = coif ? hr.ChinY + 0.03f : claspY;
            (float mid, float half) Opening(float y, float more)
            {
                float yt = yTop - more;
                if (y < yt) return (0, 0);
                var (l, r) = hr.Extent(Math.Clamp(y, hr.Crown + 0.02f, hr.ChinY - 0.02f), inset + more);
                float m = (l + r) / 2, hw = (r - l) / 2;
                hw *= MathF.Sqrt(Look.Smooth(yt - 0.001f, yt + 0.3f, y));
                if (coif) return (m, hw * MathF.Sqrt(Look.Smooth(yBot + more + 0.001f, yBot + more - 0.3f, y)));
                if (y > 0.62f * fl)
                {
                    float t = Look.Smooth(0.62f * fl, shY, y);
                    m = Look.Lerp(m, clasp.X, t);
                    hw = MathF.Max(hw, nw * (1 - 0.1f * t) + more);
                    hw *= Look.Smooth(yBot + more + 0.001f, shY - 0.1f, y);
                }
                return (m, hw);
            }
            List<Vector2> Poly(Func<float, (float mid, float half)> at, float y0, float y1)
            {
                var right = new List<Vector2>(); var left = new List<Vector2>();
                for (int q = 0; q <= 60; q++)
                {
                    float y = y0 + (y1 - y0) * q / 60f;
                    var (m, hw) = at(y);
                    right.Add(new(m + hw, y)); left.Add(new(m - hw, y));
                }
                left.Reverse(); right.AddRange(left);
                return right;
            }
            var outer = new bool[PW * PH]; var hole = new bool[PW * PH]; var lip = new bool[PW * PH];
            f.Fill(Poly(Outer, yPeak, yEnd), null, (int i, float X, float Y, ref Px p) => outer[i] = true);
            f.Fill(Poly(y => Opening(y, 0), yTop, yBot), null, (int i, float X, float Y, ref Px p) => hole[i] = true);
            f.Fill(Poly(y => Opening(y, 0.09f), yTop - 0.09f, yBot + 0.09f), null, (int i, float X, float Y, ref Px p) => lip[i] = true);
            var peak = new Vector2(Outer(yPeak + 0.02f).mid, yPeak);
            float shade = fromAbove ? (coif ? 0.35f : 0.95f) : (coif ? 0.22f : 0.55f);
            for (int i = 0; i < PW * PH; i++)
            {
                byte rg = f.Reg[i];
                bool hairy = rg is RHairB or RCap or RCurtain || (rg == 0 && c.Px[i].M == mLoose);
                if (!outer[i])
                {
                    // Hair the hood holds in does not show past it: the ground is given back.
                    if (hairy) { c.Px[i] = groundPx[i]; f.Reg[i] = 0; }
                    continue;
                }
                var v2 = f.View(i % PW, i / PW);
                float X = v2.X, Y = v2.Y;
                ref Px p = ref c.Px[i];
                if (hole[i])
                {
                    if (rg == 0 || rg == RHairB || (coif && rg is RCap or RCurtain))
                    {
                        // The dark inside the hood, round the face.
                        p.M = mCloth; p.L = 0.02f; p.Y = 0; p.P = 0.08f; f.Reg[i] = RHoodIn;
                        continue;
                    }
                    // The brim's shadow on the face: from the top of the opening, and from its sides.
                    var (om, oh) = Opening(Y, 0);
                    float top = MathF.Pow(Look.Smooth(0, 1, (Y - yTop) / shade), 1.3f);
                    float sideD = oh - MathF.Abs(X - om);
                    float sideK = Look.Smooth(0, coif ? 0.1f : 0.2f, sideD);
                    bool darkSide = (X - om) * lsHead < 0;
                    p.L *= Look.Lerp(0.12f, 1, top) * Look.Lerp(darkSide ? 0.2f : 0.45f, 1, sideK);
                    continue;
                }
                // The hood's cloth: lit across its round, the folds running from its peak, the brim turned back and lit.
                var (cm2, ch) = Outer(Y);
                float u = Math.Clamp((X - cm2) / MathF.Max(0.05f, ch), -1, 1);
                float lu = u * lsHead;
                float v = lu > 0.1f ? 1f : lu > -0.12f ? Look.HalfLight : Look.Shadow;
                v = (v * (rig.KeyK * 0.85f + 0.15f) + rig.Amb * 0.3f) * (0.55f + 0.45f * MathF.Sqrt(1 - u * u));
                if (fromAbove) v *= 1 - 0.3f * Look.Smooth(hr.ChinY, yEnd, Y);
                if (footY > fadeTop) v *= (trial.HasFlag(Trial.Tenebrism) ? 0.08f : 0.3f) + (trial.HasFlag(Trial.Tenebrism) ? 0.92f : 0.7f) * Look.Smooth(footY, fadeTop, Y);
                if (coif)
                {
                    float ring = lip[i] ? 0.45f : 0.82f + 0.18f * ((Noise.Hash(i % PW / 2, i / PW / 2, 0x3A1u) & 0xFF) / 255f);
                    p.M = mMetal; p.L = 0.55f * v * ring; p.Y = 0.05f; p.P = 0.04f; f.Reg[i] = RMetal;
                    continue;
                }
                float ang = MathF.Atan2(X - peak.X, Y - peak.Y);
                float fold = 0.5f + 0.5f * MathF.Sin(ang * 18 + 5 * nz.Fbm(X * 1.5f, Y * 1.5f, 2));
                float L = 0.44f * v * (1 - 0.5f * (1 - fold) * Look.Smooth(yPeak, yPeak + 0.8f, Y));
                if (lip[i]) L = 0.44f * v * 1.45f;
                p.M = mCloth; p.L = L; p.Y = clothY; p.P = clothP; f.Reg[i] = RCloth;
            }
            // The face under a hood is in its shadow: what the room gives back is all that lights it.
            info.Add(coif ? "mail coif" : "hood");
        }
        if (garbOn && garb == Garb.Circlet)
        {
            float yC = -0.52f - 0.08f * s.CranH;
            float ca = hr.A(yC) * 0.97f;
            var band = new List<Vector2>();
            for (int q = 0; q <= 24; q++) band.Add(hr.S(-ca + 2 * ca * q / 24f, yC + 0.03f * MathF.Pow((q - 12) / 12f, 2), 0.03f));
            f.Stroke(band, 0.085f, 0.085f, false, i => f.Reg[i] is RHead or RCap or RHairB or RCurtain or RNose, (int i, float X, float Y, float t, float u, ref Px p) =>
            {
                bool lit = (X - hr.S(0, yC).X) * lsHead > -0.15f;
                p.M = mMetal; p.L = (lit ? 0.85f : 0.45f) * (u > 0.6f ? 0.7f : 1f); p.Y = 0.85f; p.P = 0;
            }, RMetal);
            var gem = hr.S(0, yC + 0.01f, 0.04f);
            f.Fill(Ellipse(gem, 0.06f, 0.075f, 12), null, (int i, float X, float Y, ref Px p) => { p.M = mMetal; p.L = 0.7f; p.Y = 0; p.P = 1f; }, RMetal);
            var gc = f.Cell(gem);
            c.Keep ??= new float[W * H];
            c.Keep[Math.Clamp((int)gc.Y, 0, H - 1) * W + Math.Clamp((int)gc.X, 0, W - 1)] = 0.7f;
            info.Add("circlet");
        }

        // ── Grain: the skin is not paint ──
        // ── Teeth: drawn as glyphs, a tooth to a cell, since a tooth painted at this size is averaged away ──
        if (qk.TeethKind > 0 && mouthGap != null)
            Teeth(c, f, mouthGap, qk, mFeat, f.Cell(cornerL).X, f.Cell(cornerR).X, c.Sub("teeth"), lg.HasFlag(Legibility.Eyes));

        if (!off.HasFlag(Layer.Grain)) Surface.Grain(c, i =>
        {
            byte m = c.Px[i].M;
            return m == mSkin || m == mBody ? grainK : m == mFeat && f.Reg[i] == RLip ? grainK * 0.6f : 0;
        }, seed * 31u + 7u);

        stamps.Apply(a.Hair == HairColor.Black);

        // ── 13. Glints, the strange ──
        bool still = g.Has("stillness");
        for (int e = 0; e < 2; e++)
        {
            if (still) break;
            var gp = irisAt[e] + new Vector2(ls * irisR[e] * 0.35f, -irisR[e] * 0.45f);
            int gi = f.Index(gp);
            if (gi < 0 || f.Reg[gi] != REye) continue;
            var cell = f.Cell(gp);
            c.Stamp((int)cell.X, (int)cell.Y, g.Catch == 0 ? '•' : '·', 1f, 0, 0);
            if (lg.HasFlag(Legibility.Eyes)) { c.Keep ??= new float[W * H]; c.Keep[(int)cell.Y * W + (int)cell.X] = 1f; }
        }
        if (lg.HasFlag(Legibility.Eyes)) KeepEyes(c, f);
        if (g.Has("glowing eyes"))
            for (int e = 0; e < 2; e++)
            {
                var cell = f.Cell(irisAt[e]);
                c.Glow(cell.X, cell.Y, s.EyeW * scale * 1.3f, 0.25f, iY > iP ? 1 : 0, iP >= iY ? 1 : 0);
            }
        if (g.Has("weeping glitch"))
        {
            var cell = f.Cell(irisAt[r.I(0, 2)]);
            int x0 = (int)cell.X;
            for (int y = (int)cell.Y + 1; y < Math.Min(H, cell.Y + H * 0.35f); y++)
                if (r.Chance(0.8f)) c.Stamp(x0 + (r.Chance(0.15f) ? r.I(-1, 2) : 0), y, r.Pick('¦', '|', '│', ':', '╎'), 0.75f - 0.4f * (y - cell.Y) / H, 0, 0.9f);
        }
        if (lg.HasFlag(Legibility.Halo)) Halo(c, f, scale);
        if (g.Has("echo")) Echo(c, f, (yaw > 0 ? -1 : 1) * 2.5f * k, -0.8f * k, accent);

        // ── 14. The frame it is seen through, behind the sitter, and the ground sinking ──
        // The sitter's age in years, for an inscription: from the age, with a few years either way kept by the seed.
        int years = (int)MathF.Round(14 + 58 * a.AgeValue + new Rng(seed * 0x1B873593u ^ 0xA5Eu).R(-3f, 3f));
        // What the figure is drawn in, before the frame and the plate add materials of their own.
        int figureMats = c.Mats.Count;
        // The figure's stamps (a strand of hair over the ground, a glint) stay in front of the frame and do not sink.
        var figureStamps = new bool[W * H];
        for (int i = 0; i < W * H; i++) figureStamps[i] = c.Stamps[i].On && !Frames.Same(c.Stamps[i], groundStamps[i]);
        string frameName = frame == Frame.None ? ""
            : Frames.Behind(c, i => f.Reg[i] != 0, groundStamps, () => Frames.Draw(c, frame, c.Sub("frame"), ox, oy, scale * 1.25f, accent, years));
        if (plate == null) Recede(c, i => f.Reg[i] != 0, figureStamps);
        if (plate != null) { Cathedral.Game.PortraitArt.Plate.Draw(c, plate); frameName = "plate " + Cathedral.Game.PortraitArt.Plate.Roman(Math.Max(1, plate.Number)); }

        // Where the face is, in cells, for the signal's failures to find it.
        int fx0 = W, fx1 = 0, fy0 = H, fy1 = 0;
        for (int i = 0; i < PW * PH; i++)
            if (f.Reg[i] is RHead or RNose)
            {
                int cx = i % PW / Canvas.S, cy = i / PW / Canvas.S;
                fx0 = Math.Min(fx0, cx); fx1 = Math.Max(fx1, cx); fy0 = Math.Min(fy0, cy); fy1 = Math.Max(fy1, cy);
            }
        if (fx1 <= fx0) { fx0 = W / 3; fx1 = 2 * W / 3; fy0 = H / 4; fy1 = H * 3 / 4; }

        Backdrop.Patina(c, c.Sub("patina"));
        if (trial.HasFlag(Trial.Tenebrism) && plate == null)
        {
            // A pool of light, not a lit room: everything falls off from where the key strikes the face, the ground most.
            var hit = hr.S(lsHead * 0.38f, -0.12f);
            int moonMat = c.Mats.FindIndex(m => m.Name == "noc-moon");
            for (int i = 0; i < PW * PH; i++)
            {
                if (c.Px[i].M == moonMat) continue;
                var v = f.View(i % PW, i / PW);
                float d2 = Vector2.DistanceSquared(v, hit) / 1.9f;
                c.Px[i].L *= f.Reg[i] != 0 ? 0.45f + 0.55f * MathF.Exp(-d2) : 0.15f + 0.85f * MathF.Exp(-d2 * 0.5f);
            }
        }
        if (lg.HasFlag(Legibility.Expose)) Expose(c, f);
        var glitches = off.HasFlag(Layer.Glitch) ? new List<string>() : Surface.Glitch(c, c.Sub("glitch"), fx0, fx1, fy0, fy1);
        var grit = Look.Grit(c.Sub("grit"));
        if (g.Has("dissolving")) { grit.Dropout = 0.06f; grit.GlitchBands = 4; }
        if (plate != null) grit.Vignette = Cathedral.Game.PortraitArt.Plate.Vignette;
        if (!off.HasFlag(Layer.Letters))
            c.Letter = Letters.For(c, i => c.Px[i].M >= figureMats ? Part.Ground : f.Reg[i] switch
            {
                0 => Part.Ground,
                RHairB or RCap or RCurtain or RBeard => Part.Hair,
                REye => Part.Eye,
                RCloth or RHoodIn => Part.Cloth,
                RMetal => Part.Metal,
                _ => Part.Skin,
            });
        if (trial.HasFlag(Trial.Nocturne)) Trials.KeepMoon(c);
        var art = Converter.Convert(c, grit, "");
        if (g.Has("dissolving")) Humans.Dissolve(art, c.Sub("dissolve"));
        var inv = c.Sub("invert");
        if (inv.Chance(0.45f) && !off.HasFlag(Layer.Invert) && plate == null) { Surface.Invert(art, inv, fx0, fx1, fy0, fy1); glitches.Add("inverted cells"); }
        if (trial.HasFlag(Trial.Duotone)) Trials.Duotone(art, rig.KeyHue == Hue.Gold && rig.KeyTint > 0.3f ? Hue.Gold : accent);

        if (frameName != "") info.Add(frameName);
        info.Add(string.Join("+", g.Uncanny));
        info.Add(qk.Names);
        info.Add(string.Join("+", glitches));
        notes = string.Join(" · ", info);
        art.Caption = notes;
        return art;
    }

    /// <summary>
    /// Stamps teeth into the cells of the open mouth that are still mouth (nothing grown over them):
    /// a row hanging from the lip, both rows clenched and interlocking, or filed to points. Paler at the
    /// middle, one perhaps gone and one perhaps dark.
    /// </summary>
    static void Teeth(Canvas c, Flat f, bool[] gap, Quirks qk, byte mouthMat, float cxL, float cxR, Rng r, bool bright = false)
    {
        int S = Canvas.S, PW = f.PW;
        float mid = 0.5f * (cxL + cxR), half = MathF.Max(1, 0.5f * MathF.Abs(cxR - cxL));
        int dark = r.Chance(0.4f) ? r.I(-3, 4) : 99;
        for (int cx = 0; cx < c.W; cx++)
        {
            float tx = MathF.Abs(cx + 0.5f - mid) / half;
            if (tx > 0.86f) continue;
            int col = cx - (int)MathF.Floor(mid);
            if (qk.GapTooth >= 0 && (col == qk.GapTooth + 1 || col == qk.GapTooth + 2)) continue;
            int top = -1, n = 0;
            for (int cy = 0; cy < c.H; cy++)
            {
                int k = 0;
                for (int sy = 0; sy < S; sy++)
                    for (int sx = 0; sx < S; sx++)
                    {
                        int i = (cy * S + sy) * PW + cx * S + sx;
                        if (gap[i] && c.Px[i].M == mouthMat && c.Px[i].L < 0.1f) k++;
                    }
                if (k >= 6) { if (top < 0) top = cy; n++; }
                else if (top >= 0) break;
            }
            if (top < 0) continue;
            float L = (bright ? 0.96f - 0.3f * tx * tx : 0.82f - 0.42f * tx * tx) * r.R(0.85f, 1f);
            float y = 0.3f + 0.12f * tx, p = 0.03f;
            if (col == dark) { L *= 0.5f; y = 0.45f; }
            // Not a row of tiles: a tooth shorter than its neighbours, one set crooked.
            bool shortT = r.Chance(0.22f), crooked = r.Chance(0.1f);
            switch (qk.TeethKind)
            {
                case 2:
                    if (n >= 2) { c.Stamp(cx, top, crooked ? '▐' : '▌', L, y, p); c.Stamp(cx, top + 1, shortT ? '▗' : crooked ? '▌' : '▐', L * 0.7f, y, p); }
                    else c.Stamp(cx, top, crooked ? '▞' : '▚', L, y, p);
                    break;
                case 3:
                    c.Stamp(cx, top, shortT ? 'v' : 'V', L, y, p);
                    break;
                default:
                    c.Stamp(cx, top, n >= 2 && !shortT ? (crooked ? '▐' : '▌') : (crooked ? '▝' : '▘'), L, y, p);
                    break;
            }
            if (bright && col != dark)
            {
                c.Keep ??= new float[c.W * c.H];
                c.Keep[top * c.W + cx] = 0.75f;
                if (qk.TeethKind == 2 && n >= 2 && top + 1 < c.H) c.Keep[(top + 1) * c.W + cx] = 0.5f;
            }
        }
    }

    static (float L, float y, float p) IrisTone(EyeColor e) => e switch
    {
        EyeColor.Black => (0.1f, 0f, 0.12f),
        EyeColor.Mauve => (0.55f, 0f, 0.5f),
        EyeColor.Golden => (0.6f, 0.95f, 0f),
        EyeColor.Yellow => (0.85f, 0.75f, 0f),
        _ => (0.5f, 0f, 1f),
    };

    static List<Vector2> Ellipse(Vector2 c, float rx, float ry, int n)
    {
        var o = new List<Vector2>(n);
        for (int i = 0; i < n; i++) { float t = i / (float)n * MathF.PI * 2; o.Add(c + new Vector2(rx * MathF.Cos(t), ry * MathF.Sin(t))); }
        return o;
    }

    /// <summary>Long hair: the outline over the skull carried down behind the neck, its foot ending in locks.</summary>
    static List<Vector2> LongHair(HeadRings hr, HairPlan h, float vol, List<Vector2> cap, Noise nz, uint hs)
    {
        // The cap's outline down to the top of the hanging part, then the sides and the locks.
        var (l0, r0) = hr.Extent(0.3f, vol);
        float capW = (r0 - l0) / 2, cx = (r0 + l0) / 2;
        var right = new List<Vector2>(); var left = new List<Vector2>();
        int n = 30;
        float len = h.Len;
        for (int q = 0; q <= n; q++)
        {
            float y = 0.3f + (len - 0.3f) * q / n;
            float half = capW * (1 + h.Flare * Look.Smooth(0.3f, len, y)) + h.Width * 0.5f * Look.Smooth(0.3f, 1.2f, y);
            float sway = h.Sway * 0.25f * MathF.Sin(y * h.Freq * 3 + h.Phase);
            float jag = 0.05f * (nz.Fbm(y * 5 + hs % 53, 7.7f, 2) - 0.5f);
            right.Add(new(cx + sway + half + jag, y)); left.Add(new(cx + sway - half - jag, y));
        }
        // The foot: locks, each to a point, the middle hanging lowest.
        var foot = new List<Vector2>();
        var bl = left[^1]; var br = right[^1];
        int locks = 5 + (int)(hs % 4);
        for (int q = 0; q <= locks * 4; q++)
        {
            float t = q / (float)(locks * 4), x = br.X + (bl.X - br.X) * t;
            float u = (t - 0.5f) * 2;
            float tri = MathF.Abs((t * locks) % 1 - 0.5f) * 2;
            float y = h.Blunt ? len - 0.05f * nz.Fbm(x * 9 + 7, 1.3f, 2) - 0.04f * tri : len - 0.25f * nz.Fbm(x * 3 + 7, 1.3f, 3) - 0.3f * u * u - 0.16f * tri;
            foot.Add(new(x, y));
        }
        // Top half of the cap outline (down to y = 0.3 on each side) then the hanging sides.
        int mid = cap.Count / 2;
        var o = new List<Vector2>(cap.GetRange(0, mid));
        o.AddRange(right);
        o.AddRange(foot);
        left.Reverse();
        o.AddRange(left);
        o.AddRange(cap.GetRange(mid, cap.Count - mid));
        return o;
    }

    /// <summary>The face the hair leaves bare: above it the hairline, at its sides the sideburns, open below.</summary>
    static List<Vector2> BareFace(HeadRings hr, HairPlan h, Noise nz)
    {
        float front = h.Front - h.Recede;
        var pts = new List<Vector2>();
        float side = 0.93f;
        float peak = nz.Fbm(0.37f, 9.1f, 1) > 0.58f ? 1 : 0;
        pts.Add(new(hr.S(-side, 0.3f).X, 3f));
        pts.Add(hr.S(-side, 0.3f));
        pts.Add(hr.S(-side, 0.02f));
        for (int q = 0; q <= 24; q++)
        {
            float x = -0.88f + 1.76f * q / 24, ax = MathF.Abs(x);
            float y = front + (-0.02f - front) * Look.Smooth(0.5f, 0.95f, ax);
            y -= h.Recede * 1.6f * MathF.Exp(-MathF.Pow((ax - 0.55f) / 0.18f, 2));
            // A hairline is never a ruled edge: a slow wander, a fine tooth of locks, sometimes a peak.
            y += 0.09f * (nz.Fbm(x * 5 + 5, 2.2f, 2) - 0.5f) + 0.035f * (nz.Fbm(x * 28 + 1, 4.1f, 1) - 0.5f);
            y += peak * 0.14f * MathF.Exp(-x * x / 0.012f);
            pts.Add(hr.S(x, y, 0.01f));
        }
        pts.Add(hr.S(side, 0.02f));
        pts.Add(hr.S(side, 0.3f));
        pts.Add(new(hr.S(side, 0.3f).X, 3f));
        return pts;
    }

    /// <summary>A fringe over the forehead: from the hairline down to an edge of locks.</summary>
    static List<Vector2> FringePoly(HeadRings hr, HairPlan h, Noise nz)
    {
        float front = h.Front - h.Recede;
        var top = new List<Vector2>(); var bot = new List<Vector2>();
        for (int q = 0; q <= 20; q++)
        {
            float x = -0.8f + 1.6f * q / 20, ax = MathF.Abs(x);
            float yTop = front + (-0.02f - front) * Look.Smooth(0.5f, 0.95f, ax) - 0.06f;
            float jag = 0.05f * (nz.Fbm(x * 12, 3.3f, 2) - 0.5f) + 0.045f * MathF.Abs(MathF.Sin(x * 19));
            float yb = h.FringeKind switch
            {
                0 => -0.38f + 0.2f * h.FringeLen,
                1 => -0.62f + 0.55f * Look.Smooth(-0.7f, 0.7f, x * h.FringeSide),
                _ => -0.6f + 0.45f * ax * (0.6f + 0.4f * h.FringeLen),
            } + jag;
            if (yb < yTop + 0.03f) yb = yTop + 0.03f;
            top.Add(hr.S(x, yTop, 0.05f)); bot.Add(hr.S(x, yb, 0.05f));
        }
        bot.Reverse(); top.AddRange(bot);
        return top;
    }

    /// <summary>Locks falling past the cheeks and over the shoulders, in view.</summary>
    static IEnumerable<List<Vector2>> Curtains(HeadRings hr, HairPlan h, float yaw, Noise nz, uint hs)
    {
        for (int sd = -1; sd <= 1; sd += 2)
        {
            var left = new List<Vector2>(); var right = new List<Vector2>();
            float x0 = sd * 0.97f * MathF.Cos(yaw) + 0.05f * MathF.Sin(yaw);
            int n = 24;
            for (int q = 0; q <= n; q++)
            {
                float vy = -0.45f + (h.Len + 0.1f) * q / n;
                float t = Look.Smooth(-0.45f, h.Len, vy);
                float sway = h.Sway * 0.18f * MathF.Sin(vy * h.Freq * 3.2f + h.Phase + sd);
                float cx = x0 + sd * (0.06f + 0.18f * t + h.Flare * 0.4f * t) + sway;
                float half = h.Width * (0.55f + 0.5f * Look.Smooth(-0.45f, 0.6f, vy)) + 0.15f * h.Flare * t;
                float jag = 0.04f * (nz.Fbm(vy * 6 + sd * 13 + hs % 31, 2.1f, 2) - 0.5f);
                left.Add(new(cx - half - jag, vy)); right.Add(new(cx + half + jag, vy));
            }
            var bl = left[^1]; var br = right[^1];
            var foot = new List<Vector2>();
            int locks = 2 + (int)(hs % 2);
            for (int q = 0; q <= locks * 4; q++)
            {
                float tt = q / (float)(locks * 4), x = br.X + (bl.X - br.X) * tt;
                float tri = MathF.Abs((tt * locks) % 1 - 0.5f) * 2;
                foot.Add(new(x, h.Blunt ? br.Y - 0.03f * tri - 0.04f * nz.Fbm(x * 9 + sd * 13, 2.1f, 2) : br.Y + 0.12f - 0.25f * tri - 0.2f * nz.Fbm(x * 4 + sd * 13, 2.1f, 2)));
            }
            var poly = new List<Vector2>(right); poly.AddRange(foot); left.Reverse(); poly.AddRange(left);
            yield return poly;
        }
    }

    /// <summary>The head doubled, a few cells off, faintly: an older drawing of it showing through.</summary>
    /// <summary>
    /// Spares the eyes the gloom: each cell where the open eye is lit (its white, a pale iris) keeps its glyph's
    /// light past the darkness and the ceiling, as far as the eye fills it. The glints and the teeth are kept
    /// where they are stamped.
    /// </summary>
    static void KeepEyes(Canvas c, Flat f)
    {
        int S = Canvas.S;
        c.Keep ??= new float[c.W * c.H];
        for (int cy = 0; cy < c.H; cy++)
            for (int cx = 0; cx < c.W; cx++)
            {
                int n = 0, lit = 0;
                for (int sy = 0; sy < S; sy++)
                    for (int sx = 0; sx < S; sx++)
                    {
                        int i = (cy * S + sy) * c.PW + cx * S + sx;
                        if (f.Reg[i] != REye) continue;
                        n++;
                        if (c.Px[i].L > 0.22f) lit++;
                    }
                if (n == 0) continue;
                int j = cy * c.W + cx;
                c.Keep[j] = MathF.Max(c.Keep[j], 0.6f * MathF.Min(1, lit / (S * S * 0.5f)));
            }
    }

    /// <summary>
    /// Parts the figure from its ground, the way a painter keeps a sitter off the wall behind: within a few
    /// cells of the figure the ground is darkened where the figure's edge is lit, and lifted a little where the
    /// edge is in shadow, so a lit cheek stands on the dark and a dark one on a faint light. The figure's light
    /// is read a little inside its edge (a box of it, blurred), since the very edge turns from the eye and is
    /// dark on every face. A busy ground loses its pattern there too, and the head is not lost in it.
    /// </summary>
    static void Halo(Canvas c, Flat f, float scale)
    {
        int PW = c.PW, PH = c.PH, n = PW * PH;
        // The figure's light, blurred over its own pixels only (an integral image of light and of coverage).
        var sumL = new double[(PW + 1) * (PH + 1)];
        var sumN = new int[(PW + 1) * (PH + 1)];
        for (int y = 0; y < PH; y++)
            for (int x = 0; x < PW; x++)
            {
                int i = y * PW + x;
                bool fig = f.Reg[i] != 0;
                int a = (y + 1) * (PW + 1) + x + 1;
                sumL[a] = (fig ? c.Px[i].L : 0) + sumL[a - 1] + sumL[a - PW - 1] - sumL[a - PW - 2];
                sumN[a] = (fig ? 1 : 0) + sumN[a - 1] + sumN[a - PW - 1] - sumN[a - PW - 2];
            }
        int br = Math.Max(2, (int)(0.07f * scale * Canvas.S));
        float Blurred(int i)
        {
            int x = i % PW, y = i / PW;
            int x0 = Math.Max(0, x - br), x1 = Math.Min(PW, x + br + 1), y0 = Math.Max(0, y - br), y1 = Math.Min(PH, y + br + 1);
            int A = y0 * (PW + 1) + x0, B = y0 * (PW + 1) + x1, C = y1 * (PW + 1) + x0, D = y1 * (PW + 1) + x1;
            int cnt = sumN[D] - sumN[B] - sumN[C] + sumN[A];
            return cnt == 0 ? 0 : (float)((sumL[D] - sumL[B] - sumL[C] + sumL[A]) / cnt);
        }
        // How far every ground pixel is from the figure, and which figure pixel is nearest (a two-pass chamfer).
        var d = new float[n]; var src = new int[n];
        for (int i = 0; i < n; i++) { bool fig = f.Reg[i] != 0; d[i] = fig ? 0 : 1e9f; src[i] = fig ? i : -1; }
        const float D1 = 1f, D2 = 1.414f;
        void Relax(int i, int j, float w) { if (src[j] >= 0 && d[j] + w < d[i]) { d[i] = d[j] + w; src[i] = src[j]; } }
        for (int y = 0; y < PH; y++)
            for (int x = 0; x < PW; x++)
            {
                int i = y * PW + x;
                if (x > 0) Relax(i, i - 1, D1);
                if (y > 0) { Relax(i, i - PW, D1); if (x > 0) Relax(i, i - PW - 1, D2); if (x < PW - 1) Relax(i, i - PW + 1, D2); }
            }
        for (int y = PH - 1; y >= 0; y--)
            for (int x = PW - 1; x >= 0; x--)
            {
                int i = y * PW + x;
                if (x < PW - 1) Relax(i, i + 1, D1);
                if (y < PH - 1) { Relax(i, i + PW, D1); if (x < PW - 1) Relax(i, i + PW + 1, D2); if (x > 0) Relax(i, i + PW - 1, D2); }
            }
        float R = MathF.Max(8, 0.32f * scale * Canvas.S);
        var lightAt = new Dictionary<int, float>();
        // A moon behind the head is its own parting: the figure stands dark against it, and it is left as it is.
        int moonMat = Overrides.Try.HasFlag(Trial.Nocturne) ? c.Mats.FindIndex(m => m.Name == "noc-moon") : -1;
        for (int i = 0; i < n; i++)
        {
            if (src[i] < 0 || d[i] <= 0 || d[i] >= R) continue;
            if (moonMat >= 0 && c.Px[i].M == moonMat) continue;
            if (!lightAt.TryGetValue(src[i], out float fl)) lightAt[src[i]] = fl = Blurred(src[i]);
            float w = MathF.Pow(1 - d[i] / R, 1.2f);
            ref Px p = ref c.Px[i];
            // Under tenebrism the dark side is let go into the dark around it (a lost edge), and only the lit side is parted.
            float target = fl > 0.3f ? MathF.Min(p.L, fl * 0.18f)
                : Overrides.Try.HasFlag(Trial.Tenebrism) ? MathF.Min(p.L, 0.04f) : MathF.Max(p.L, MathF.Min(0.46f, fl + 0.24f));
            p.L += (target - p.L) * w;
        }
    }

    /// <summary>
    /// Exposes the picture for the face, as a portrait is: the lit side of the face (its 85th percentile)
    /// is brought to 0.8 of white, the rest of the figure by the same gain and the ground and the frame by a
    /// third of it, and everything brighter (white hair, gilt, a lit ground) pressed into the light above it. A
    /// face only ever gains: one already the brightest thing is left as it is. The converter's levels and the gloom then work on a picture whose key is the face.
    /// </summary>
    static void Expose(Canvas c, Flat f)
    {
        var face = new List<float>();
        for (int i = 0; i < c.Px.Length; i++) if (f.Reg[i] is RHead or RNose) face.Add(c.Px[i].L);
        if (face.Count < 16) return;
        face.Sort();
        float key = face[(int)(face.Count * 0.85f)];
        const float Target = 0.8f;
        float gain = Math.Clamp(Target / MathF.Max(key, 1e-3f), 1f, 2.6f);
        if (gain <= 1.001f) return;
        // The ground and the frame take a third of the gain: the light goes to the sitter, the room stays dim.
        float groundGain = 1 + (gain - 1) * 0.35f;
        for (int i = 0; i < c.Px.Length; i++)
        {
            float x = c.Px[i].L * (f.Reg[i] != 0 ? gain : groundGain);
            c.Px[i].L = x <= Target ? x : Target + (1 - Target) * (1 - MathF.Exp(-(x - Target) * 2.2f));
        }
    }

    /// <summary>How far the ground sinks behind the sitter, the frame with it: its light, and its gold and purple.</summary>
    const float GroundDim = 0.9f, GroundMute = 0.85f;

    /// <summary>
    /// The ground and the frame sink behind the sitter: darker, and their tints muted, so the figure is what the eye
    /// finds and the room it stands in stays a room. Not on a plate, whose engraved ground is drawn for the page.
    /// <paramref name="figure"/> says which pixels are the figure's; the stamps of the ground sink with it, but not the
    /// figure's (<paramref name="figureStamps"/>, null to leave every stamp as it is).
    /// </summary>
    internal static void Recede(Canvas c, Func<int, bool> figure, bool[] figureStamps)
    {
        int moon = Overrides.Try.HasFlag(Trial.Nocturne) ? c.Mats.FindIndex(m => m.Name == "noc-moon") : -1;
        for (int i = 0; i < c.Px.Length; i++)
        {
            if (figure(i)) continue;
            ref Px p = ref c.Px[i];
            if (moon >= 0 && p.M == moon) continue;      // the trial's moon is the light behind the sitter, and does not sink
            p.L *= GroundDim * Trials.GroundSink.dim; p.Y *= GroundMute * Trials.GroundSink.mute; p.P *= GroundMute * Trials.GroundSink.mute;
        }
        if (figureStamps == null) return;
        for (int i = 0; i < c.Stamps.Length; i++)
        {
            ref StampCell st = ref c.Stamps[i];
            int cx = i % c.W, cy = i / c.W;
            if (!st.On || figureStamps[i] || figure((cy * Canvas.S + Canvas.S / 2) * c.PW + cx * Canvas.S + Canvas.S / 2)) continue;
            st.L *= GroundDim * Trials.GroundSink.dim; st.Y *= GroundMute * Trials.GroundSink.mute; st.P *= GroundMute * Trials.GroundSink.mute;
        }
    }

    static void Echo(Canvas c, Flat f, float dx, float dy, Hue hue)
    {
        var (ty, tp) = Look.T(hue, 0.9f);
        int ox = (int)(dx * Canvas.S), oy = (int)(dy * Canvas.S);
        for (int py = 1; py < c.PH - 1; py++)
            for (int px = 1; px < c.PW - 1; px++)
            {
                int i = py * c.PW + px;
                if (f.Reg[i] != 0) continue;
                int sx = px - ox, sy = py - oy;
                if (sx < 1 || sy < 1 || sx >= c.PW - 1 || sy >= c.PH - 1) continue;
                int j = sy * c.PW + sx;
                bool inHead = f.Reg[j] is RHead or RCap or RNose;
                if (!inHead) continue;
                bool edge = !(f.Reg[j - 1] is RHead or RCap or RNose) || !(f.Reg[j + 1] is RHead or RCap or RNose)
                         || !(f.Reg[j - c.PW] is RHead or RCap or RNose) || !(f.Reg[j + c.PW] is RHead or RCap or RNose);
                c.Px[i].L = MathF.Max(c.Px[i].L, edge ? 0.45f : 0.1f); c.Px[i].Y = ty; c.Px[i].P = tp;
            }
    }
}
