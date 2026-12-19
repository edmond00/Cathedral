#nullable disable
// A beast drawn from its kind and its seed: who it is (coat, eye, the marks of a life), its mood, its pose, its light and
// its ground, as the game's Beasts.Draw draws them; then its ellipsoids flattened into a distance field.
using System.Numerics;
using static Cathedral.Game.PortraitArt.Sdf;

namespace Cathedral.Game.PortraitArt.Bestiary;

struct Pre
{
    public Vector3 Cv; public M3 Mt; public Vector3 R, R2; public float Rmax, Rmin, Ex, Ey; public byte Part; public bool Hard, Sub; public byte G; public float Cut, CutDir;
    public bool Cone; public Vector3 A, BA; public float Ra, Rb, L2, RR, A2, IL2;
}

sealed class Beast
{
    public Kind Kind; public int Seed; public Sp Sp; public Coat Coat; public Iris Iris;
    public float Mane; public (float L, float Y, float P) ManeCol;
    public bool Grizzled, Eyeless, Bared, Tongue, Glowing, Staring;
    public int Milky; public float Open;
    public float Yaw, Pitch, Roll; public M3 HeadRot, BodyRot;
    public Group Head, ManeG, Body;
    public float FrameX, FrameY, FrameHalf, Scale;
    public int Side; public string Light, Ground; public Vector3 Key, Fill, Rim; public float RimK;
    public Bust GroundBust;
    public (float x, float y)[] ScarSeg;
    public List<string> Info = new();
    public GNoise Nz;
    public Pre[] Blobs; public float[] K = new float[3];
    public float Z0, Zt; public bool Low;

    public static Vector3 ToView(Vector3 w) => new(w.X, -w.Y, w.Z);
    public static Vector3 ToWorld(Vector3 v) => new(v.X, -v.Y, v.Z);

    public string Label => $"s{Seed} {Kind} | {string.Join(" · ", Info)}";

    public void Flatten()
    {
        var list = new List<Pre>();
        void Add(Group g, byte gi)
        {
            if (g == null) return;
            foreach (var b in g.Blobs)
            {
                if (b.Cone)
                {
                    Vector3 a = g.ToView(b.A), e = g.ToView(b.B), ba = e - a, mid = (a + e) / 2;
                    float l2 = ba.LengthSquared(), rr = b.Ra - b.Rb, rM = MathF.Max(b.Ra, b.Rb);
                    list.Add(new Pre
                    {
                        Cone = true, A = a, BA = ba, Ra = b.Ra, Rb = b.Rb, L2 = l2, RR = rr, A2 = l2 - rr * rr, IL2 = 1 / l2,
                        Cv = mid, Mt = M3.Id, R = Vector3.One, R2 = Vector3.One,
                        Rmax = MathF.Sqrt(l2) / 2 + rM, Rmin = 0.85f * MathF.Min(b.Ra, b.Rb),
                        Ex = MathF.Abs(ba.X) / 2 + rM, Ey = MathF.Abs(ba.Y) / 2 + rM,
                        Part = b.Part, Hard = b.Hard, Sub = b.Sub, G = gi, Cut = float.NaN, CutDir = 1,
                    });
                    continue;
                }
                var G = g.Rot * b.Own;
                float rx2 = b.R.X * b.R.X, ry2 = b.R.Y * b.R.Y, rz2 = b.R.Z * b.R.Z;
                list.Add(new Pre
                {
                    Cv = g.ToView(b.C), Mt = G.T, R = b.R, R2 = new Vector3(rx2, ry2, rz2),
                    Rmax = MathF.Max(b.R.X, MathF.Max(b.R.Y, b.R.Z)), Rmin = MathF.Min(b.R.X, MathF.Min(b.R.Y, b.R.Z)),
                    Ex = MathF.Sqrt(G.A * G.A * rx2 + G.B * G.B * ry2 + G.C * G.C * rz2), Ey = MathF.Sqrt(G.D * G.D * rx2 + G.E * G.E * ry2 + G.F * G.F * rz2),
                    Part = b.Part, Hard = b.Hard, Sub = b.Sub, G = gi, Cut = b.Cut, CutDir = b.CutDir,
                });
            }
        }
        Add(Head, 0); Add(ManeG, 1); Add(Body, 2);
        Blobs = list.ToArray();
        K[0] = Head.K; K[1] = ManeG?.K ?? 0.1f; K[2] = Body.K;
    }

    /// <summary>The smooth union, exact where the two are further apart than k (and so safe against a sentinel).</summary>
    static float Sm(float a, float b, float k) => MathF.Abs(a - b) >= k ? MathF.Min(a, b) : Smin(a, b, k);

    static float Ell(in Pre b, Vector3 v)
    {
        if (b.Cone)
        {
            // the round cone, after Quilez
            var pa = v - b.A; float y = Vector3.Dot(pa, b.BA), z = y - b.L2;
            var xv = pa * b.L2 - b.BA * y; float x2 = xv.LengthSquared(), y2 = y * y * b.L2, z2 = z * z * b.L2;
            float kk = MathF.Sign(b.RR) * b.RR * b.RR * x2;
            if (MathF.Sign(z) * b.A2 * z2 > kk) return MathF.Sqrt(x2 + z2) * b.IL2 - b.Rb;
            if (MathF.Sign(y) * b.A2 * y2 < kk) return MathF.Sqrt(x2 + y2) * b.IL2 - b.Ra;
            return (MathF.Sqrt(x2 * b.A2 * b.IL2) + y * b.RR) * b.IL2 - b.Ra;
        }
        var q = b.Mt * (v - b.Cv);
        float k0 = (q / b.R).Length(), k1 = (q / b.R2).Length();
        float e = k0 * (k0 - 1) / MathF.Max(k1, 1e-6f);
        return float.IsNaN(b.Cut) ? e : MathF.Max(e, b.CutDir * (q.Y - b.Cut));
    }

    /// <summary>The blobs whose bound comes within reach of a segment (view space), for a ray that will only ever ask there.</summary>
    public int Cand(Vector3 o, Vector3 d, float tmax, Span<int> buf)
    {
        int n = 0;
        for (int i = 0; i < Blobs.Length; i++)
        {
            ref readonly var b = ref Blobs[i];
            float reach = b.Rmax + K[b.G] + 0.16f;
            var oc = b.Cv - o; float t = Math.Clamp(Vector3.Dot(oc, d), 0, tmax);
            if ((oc - t * d).LengthSquared() < reach * reach && n < buf.Length) buf[n++] = i;
        }
        return n;
    }

    /// <summary>The distance at a world point; with <paramref name="cand"/> empty, over every blob.</summary>
    public float Dist(Vector3 w, ReadOnlySpan<int> cand) => Eval(w, cand, out _, out _);

    public float Eval(Vector3 w, ReadOnlySpan<int> cand, out byte part, out int grp)
    {
        var v = ToView(w);
        int n = cand.IsEmpty ? Blobs.Length : cand.Length;
        Span<float> ub = stackalloc float[3]; ub[0] = ub[1] = ub[2] = float.MaxValue;
        for (int j = 0; j < n; j++)
        {
            int i = cand.IsEmpty ? j : cand[j];
            ref readonly var b = ref Blobs[i];
            if (b.Sub) continue;
            float dd = (v - b.Cv).Length() - b.Rmin;
            if (dd < ub[b.G]) ub[b.G] = dd;
        }
        float best = float.MaxValue; part = 0; grp = -1;
        Span<float> gd = stackalloc float[3];
        for (int g = 0; g < 3; g++)
        {
            gd[g] = float.MaxValue;
            if (ub[g] == float.MaxValue) continue;
            float k = K[g], soft = 1e9f, hard = 1e9f, bestE = 1e9f, carve = 1e9f, carveH = 1e9f; byte bp = 0, hp = 0;
            for (int j = 0; j < n; j++)
            {
                int i = cand.IsEmpty ? j : cand[j];
                ref readonly var b = ref Blobs[i];
                if (b.G != g) continue;
                if ((v - b.Cv).Length() - b.Rmax > ub[g] + k) continue;
                float e = Ell(b, v);
                if (b.Sub) { if (b.Hard) carveH = MathF.Min(carveH, e); else carve = MathF.Min(carve, e); continue; }
                if (b.Hard) { if (e < hard) { hard = e; hp = b.Part; } }
                else { soft = Sm(soft, e, k); if (e < bestE) { bestE = e; bp = b.Part; } }
            }
            if (carve < 1e8f) soft = -Sm(-soft, carve, 0.05f);     // the sockets, cut out of the soft before the hard goes in
            if (carveH < 1e8f) hard = -Sm(-hard, carveH, 0.01f);
            float d = Sm(soft, hard, 0.012f);
            byte p = hard <= soft + 0.004f ? hp : bp;
            if (d < 0.25f)
            {
                switch (g)
                {
                    case 0: { var l = HeadRot.T * v; d -= BK.HeadDispOf(l, Sp, Nz) + BK.AnatDisp(this, l); break; }
                    case 1: { var l = HeadRot.T * v; d -= BK.ManeDisp(this, l); p = BK.ManeP; break; }
                    default: { var l = BodyRot.T * v; d -= BK.BodyDispOf(l, Sp, Nz) + BK.AnatBodyDisp(this, l); p = BK.BodyP; break; }
                }
            }
            else if (g == 1) p = BK.ManeP;
            else if (g == 2) p = BK.BodyP;
            gd[g] = d;
            if (d < best) { best = d; part = p; grp = g; }
        }
        float u = gd[0];
        if (gd[1] < float.MaxValue) u = Sm(u, gd[1], 0.05f);
        if (gd[2] < float.MaxValue) u = Sm(u, gd[2], 0.1f);
        return u;
    }
}

static partial class BK
{
    public static float HeadDispOf(Vector3 p, Sp s, GNoise nz) => HeadDisp(p, s, nz);
    public static float BodyDispOf(Vector3 p, Sp s, GNoise nz) => BodyDisp(p, s, nz);
    public static (float L, float Y, float P) Coat(Vector3 p, Vector3 nl, byte part, bool isBody, Beast b)
        => CoatAt(p, nl, part, isBody, b.Sp, b.Coat, b.Nz, b.Z0, b.Zt, b.Grizzled);
    public static (float L, float Y, float P) Nose(Beast b) => NoseColour(b.Sp, b.Coat);
    public static float TriOf(Vector3 p, Vector3 n, Func<float, float, float> f) => Tri(p, n, f);

    public static Kind KindOf(int seed) => (Kind)new BR((ulong)seed * 2654435761UL ^ 0xBEA57UL).I(0, 21);

    public static Beast Make(Kind kind, int seed)
    {
        ulong bs = (ulong)seed * 1_000_003UL + (ulong)((int)kind + 1) * 7919UL;
        var id = new BR(bs ^ 0x1D1D1D); var pose = new BR(bs ^ 0x2F2F2F); var show = new BR(bs ^ 0x3A3A3A); var light = new BR(bs ^ 0x4C4C4C);
        var b = new Beast { Kind = kind, Seed = seed, Nz = new GNoise((uint)(bs * 0x9E3779B1UL)) };
        var info = b.Info;

        // ---- who
        var sp = Of(kind).Clone();
        Jitter(sp, id, kind);
        if (!Old && !sp.Reptile)
        {
            // away from the young: a smaller braincase, a longer muzzle; a bear's long dished face
            sp.Cran *= 0.93f;
            sp.MuzLen *= kind == Kind.Bear ? 1.32f : sp.Nose == NoseK.Pad ? 1.1f : 1.1f;
            if (kind == Kind.Bear) { sp.MuzH *= 0.9f; sp.Taper *= 0.85f; }
        }
        // fewer square-on views: a beast face-on and upright is a toy on a shelf
        if (!Old) { sp.Three += sp.Front * 0.55f; sp.Front *= 0.45f; }
        // a lizard face-on is a duck: the long-headed reptiles turn away
        if (!Old && sp.Reptile && !sp.Turret && kind is not (Kind.HornedLizard or Kind.Ankylosaurus)) { sp.Three += sp.Front * 0.85f; sp.Front *= 0.15f; }
        b.Sp = sp;
        b.Coat = sp.Coats[id.I(0, sp.Coats.Length)];
        b.Iris = sp.Irises[id.I(0, sp.Irises.Length)];
        info.Add(b.Coat.Name);
        b.Mane = sp.Mane; b.ManeCol = (b.Coat.L * 0.8f, b.Coat.Y, b.Coat.P);
        if (kind == Kind.Lion)
        {
            if (id.Chance(0.25f)) { b.Mane = 0; info.Add("maneless"); }
            else
            {
                b.Mane = id.R(0.8f, 1.25f);
                b.ManeCol = id.Pick((0.72f, 0.55f, 0f), (0.48f, 0.8f, 0f), (0.16f, 0f, 0.16f), (0.6f, 0.3f, 0.02f));
                info.Add(b.ManeCol.L < 0.3f ? "black mane" : "mane");
            }
        }
        b.Grizzled = !sp.Reptile && id.Chance(0.22f);
        bool scar = id.Chance(0.25f);
        b.Milky = !sp.Eyeless && id.Chance(0.12f) ? (id.Chance(0.5f) ? -1 : 1) : 0;
        b.Eyeless = sp.Eyeless && id.Chance(0.5f);
        if (kind == Kind.CaveLizard) b.Milky = 2;
        if (b.Grizzled) info.Add("grizzled");
        if (scar) { info.Add("scarred"); b.ScarSeg = ScarPath(id, sp); }
        if (b.Milky is -1 or 1) info.Add("clouded eye");
        if (b.Eyeless) info.Add("sealed eyes");
        if (kind == Kind.Dog) info.Add(sp.Ears.ToString().ToLower() + " ears");

        // ---- the mood
        int e = show.I(0, 100);
        if (!sp.Reptile)
        {
            if (e < 32) { b.Open = id.R(0.05f, 0.12f); if (!Old) b.Open += id.R(0.04f, 0.1f); b.Bared = true; info.Add("snarling"); }
            else if (sp.Pant && e < 40) { b.Open = 0.1f; b.Tongue = true; info.Add("panting"); }
            else info.Add("still");
        }
        else
        {
            if (e < 25 && (sp.TeethRow || kind is Kind.GiantMonitor or Kind.CaveLizard)) { b.Open = id.R(0.1f, 0.2f); info.Add("gaping"); }
            else if (sp.Tongue && e < 50) { b.Tongue = true; info.Add("tasting the air"); }
            else info.Add("still");
        }
        if (show.Chance(0.12f) && !b.Eyeless) { b.Glowing = true; info.Add("glowing eyes"); }
        else if (show.Chance(0.1f)) { b.Staring = true; info.Add("staring"); }

        // ---- the pose
        float u = pose.F();
        float yawM = u < sp.Front ? pose.R(0, 0.16f) : u < sp.Front + sp.Three ? pose.R(0.42f, 0.85f) : pose.R(1.1f, 1.4f);
        b.Yaw = yawM * (pose.Chance(0.5f) ? 1 : -1);
        b.Pitch = pose.R(-0.3f, 0.2f); b.Roll = pose.R(-0.1f, 0.1f) * (Old ? 1 : 1.8f);
        if (!Old && !sp.Reptile && pose.Chance(0.35f)) { b.Pitch = pose.R(-0.55f, -0.35f); b.Low = true; }
        info.Add(yawM < 0.25f ? "facing" : yawM < 1 ? "three-quarter" : "profile");
        if (b.Low) info.Add("head low");
        var rollM = M3.RotZ(b.Roll);
        b.HeadRot = rollM * M3.RotY(b.Yaw) * M3.RotX(b.Pitch);
        b.BodyRot = rollM * M3.RotY(b.Yaw * 0.7f) * M3.RotX(b.Pitch * 0.25f);

        // ---- the sculpt
        b.Head = new Group { Rot = b.HeadRot, K = Old ? 0.055f : 0.035f };
        BuildHead(b.Head, sp, b.Open, b.Bared, b.Tongue, b.Eyeless, id);
        if (b.Mane > 0 || sp.Ruff > 0) { b.ManeG = new Group { Rot = b.HeadRot, K = 0.16f }; BuildMane(b.ManeG, sp, b.Mane, sp.Ruff); }
        b.Body = new Group { Rot = b.BodyRot, K = 0.16f };
        BuildBody(b.Body, sp);
        if (!Old) Reshape(b, new BR(bs ^ 0x5E5E5E));
        b.Z0 = sp.Cran.Z * 0.45f; b.Zt = b.Z0 + sp.MuzLen;
        b.Flatten();

        // ---- the frame, fitted round the head and the mane
        float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
        foreach (var p in b.Blobs)
        {
            if (p.G == 2 || p.Part is MawP or ToothP or FrillP or HornP) continue;
            x0 = MathF.Min(x0, p.Cv.X - p.Ex); x1 = MathF.Max(x1, p.Cv.X + p.Ex);
            y0 = MathF.Min(y0, p.Cv.Y - p.Ey); y1 = MathF.Max(y1, p.Cv.Y + p.Ey);
        }
        float bw = x1 - x0, bh = y1 - y0;
        // a long head in profile runs out of the frame at the snout rather than shrinking to a sliver in the middle of it
        bool longHead = bw > 1.6f * bh;
        float scale = MathF.Min(80 * (longHead ? 1.4f : 0.8f) / bw, 80 * 0.62f / bh) * pose.R(0.9f, 1.02f);
        scale = Math.Clamp(scale, 80 * 0.12f, 80 * 0.34f);
        b.Scale = scale; b.FrameHalf = 40 / scale;
        b.FrameX = (x0 + x1) / 2 - pose.R(-1.5f, 1.5f) / scale;
        if (bw * scale > 74)
        {
            // keep the back of the skull and the eye; the snout's tip leaves by the far side
            float snoutSide = MathF.Sign(MathF.Sin(b.Yaw));
            b.FrameX = snoutSide > 0 ? x0 - 5 / scale + b.FrameHalf : x1 + 5 / scale - b.FrameHalf;
        }
        b.FrameY = -((y0 + y1) / 2 + 0.08f * 80 / scale);

        // ---- the light
        b.Side = light.Chance(0.5f) ? 1 : -1;
        int s = b.Side;
        float lu = light.F();
        b.RimK = 1;
        if (lu < 0.4f) { b.Light = "side"; b.Key = Nrm(V(s * 0.85f, light.R(0.25f, 0.6f), 0.35f)); }
        else if (lu < 0.65f) { b.Light = "high"; b.Key = Nrm(V(s * 0.35f, 0.85f, 0.45f)); }
        else if (lu < 0.85f) { b.Light = "rim"; b.Key = Nrm(V(s * 0.9f, 0.3f, -0.05f)); b.RimK = 1.6f; }
        else if (!Old && lu < 0.93f) { b.Light = "low"; b.Key = Nrm(V(s * 0.35f, -0.7f, 0.62f)); }
        else { b.Light = "front"; b.Key = Nrm(V(s * 0.3f, 0.35f, 0.9f)); }
        b.Fill = Nrm(V(-s * 0.4f, 0.1f, 0.9f));
        b.Rim = Nrm(V(-s * 0.75f, 0.35f, -0.6f));

        // ---- the ground: the sitters' grounds, less the vesica cut for a standing figure
        var names = new[] { "nimbus", "moon", "dark", "eclipse", "rays", "arch", "stars", "diaper" };
        var wt = new[] { 1.0f, 1.0f, 0.8f, 0.6f, 0.4f, 0.6f, 0.7f, 0.5f };
        float t = light.F() * wt.Sum(); int gi = 0;
        for (; gi < names.Length - 1; gi++) { t -= wt[gi]; if (t < 0) break; }
        b.Ground = names[gi];
        b.GroundBust = new Bust
        {
            Seed = seed, Ground = b.Ground, Side = s, MoonX = light.R(-0.5f, 0.5f), Moon = b.Ground == "moon",
            RayN = 2 * light.I(0, 8) + 16, ArchW = light.R(1.6f, 2.3f), ArchX = light.R(-0.3f, 0.3f), PatK = light.R(0.4f, 0.7f), PatGold = light.Chance(0.4f),
        };
        info.Add(b.Light + " light"); info.Add(b.Ground);
        return b;
    }
}
