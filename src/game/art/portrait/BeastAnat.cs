#nullable disable
// The bench's anatomy over the game's sculpt: the game builds each kind as a few round masses (a ball of a skull, a ball of
// a cheek, ball ears, the eye proud on the surface), which reads as a toy. Here the skull is the predator's: a low braincase,
// a wide arch of cheekbone and the jaw muscle under it, the eye sunk in a socket under a heavy brow drawn down toward the
// nose, the ears small and laid back, the lips hanging off the jaw, the hackles up behind the head. A snarl draws the lips
// up off a full set of teeth and creases the snout and the brow. Reptiles keep their shape and get a brow ridge.
using System.Numerics;

namespace Cathedral.Game.PortraitArt.Bestiary;

static partial class BK
{
    /// <summary>The game's sculpt as it was, for a before and after.</summary>
    public static readonly bool Old = false;      // the bench's earlier beasts, kept behind this switch there

    /// <summary>A lower tooth: a part of the bench's own, so the cut can point it up.</summary>
    public const byte ToothL = 15, LidP = 16;

    static float SurfZ(Blob b, float x, float y)
    {
        float q = 1 - (x - b.C.X) * (x - b.C.X) / (b.R.X * b.R.X) - (y - b.C.Y) * (y - b.C.Y) / (b.R.Y * b.R.Y);
        return q <= 0 ? float.NegativeInfinity : b.C.Z + b.R.Z * MathF.Sqrt(q);
    }

    /// <summary>The lids: an upper one slanting down to the inner corner and a lower one, cutting the ball to a narrowed almond.</summary>
    static void Lids(Group h, Sp s, int sd, float upper, float slant)
    {
        // each lid a shell a little larger than the ball, cut off by a slanting edge
        float R = s.EyeR, L = R * 1.13f;
        h.Add(new Blob(LidP, sd * s.EyeX, s.EyeY, s.EyeZ, L, L, L) { Hard = true, Cut = -R + 2 * R * upper, CutDir = 1 }.Tilt(0, 0, -sd * slant));
        h.Add(new Blob(LidP, sd * s.EyeX, s.EyeY, s.EyeZ, L * 0.98f, L * 0.98f, L * 0.98f) { Hard = true, Cut = R * 0.55f, CutDir = -1 }.Tilt(0, 0, sd * slant * 0.35f));
    }

    /// <summary>A reptile's face in bars: a boxed snout with a ridge from each eye to the nostril, the upper jaw overhanging
    /// the lower along a long gape, the hinge behind the eye, the arch under it, a heavy brow, hollows at the temple.</summary>
    static void ReptileFace(Beast bst, BR r)
    {
        var s = bst.Sp; var h = bst.Head; var L = h.Blobs; var cr = s.Cran;
        float z0 = cr.Z * 0.45f, zt = z0 + s.MuzLen, mw = s.MuzW, mh = s.MuzH, tp = s.Taper, md = s.MuzDrop;
        bool beak = s.Nose == NoseK.Beak, dino = bst.Kind is Kind.Carnotaurus or Kind.Stegosaurus or Kind.Triceratops;
        bool Near(Vector3 c, float x, float y, float z) => MathF.Abs(c.X - x) < 1e-4f && MathF.Abs(c.Y - y) < 1e-4f && MathF.Abs(c.Z - z) < 1e-4f;
        L.RemoveAll(b => b.Part is JawP or Ball || (s.TeethRow && b.Part == ToothP)
            || (b.Part == CoatP && (Near(b.C, 0, md * 0.75f, z0 + s.MuzLen * 0.3f) || Near(b.C, 0, md, z0 + s.MuzLen * 0.72f) || Near(b.C, 0, md - mh * 0.55f, zt - 0.1f)))
            || (b.Part == CoatP && MathF.Abs(b.C.Y - 0.28f) < 1e-4f && MathF.Abs(b.C.Z - 0.25f) < 1e-4f));
        // the skull: a flat table over the eyes, falling to the hinge behind
        L[0].C = new(0, 0.06f * cr.Y, -0.12f); L[0].R = new(cr.X * 0.78f, cr.Y * 0.7f, cr.Z * 1.0f);
        L[1].C = new(0, -0.12f * cr.Y, 0.3f * cr.Z); L[1].R = new(cr.X * 0.6f, cr.Y * 0.42f, cr.Z * 0.62f);
        // the body: a neck and shoulders, narrower and lower, falling away
        foreach (var b in bst.Body.Blobs)
            if (b.Part == BodyP) { b.R = new(b.R.X * 0.72f, b.R.Y * 0.85f, b.R.Z); b.C += new Vector3(0, 0.3f + 0.1f * b.R.Y, -0.1f); }

        // the eye on the side of the skull under the edge of its table, not on top of it; a great beast's large enough to be seen
        if (dino) s.EyeR = MathF.Max(s.EyeR, 0.085f);
        s.EyeX = MathF.Min(s.EyeX, L[0].R.X * 0.8f);
        s.EyeY = MathF.Max(s.EyeY, L[0].C.Y - L[0].R.Y * 0.42f);
        float Surf(float x, float y, float fb) { float z = MathF.Max(SurfZ(L[0], x, y), SurfZ(L[1], x, y)); return float.IsFinite(z) ? z : fb; }
        s.EyeZ = Surf(s.EyeX, s.EyeY, s.EyeZ) - s.EyeR * 0.55f;
        float R = MathF.Max(s.EyeR, 0.075f);
        float lipY = md + mh * 0.5f, drop = bst.Open * 0.9f;

        // the snout boxed by four bars: the upper jaw's edges below, the ridges from eye to nostril above, a core between
        float ma = mh * 0.42f + 0.02f, mb = mh * 0.26f * tp + 0.02f;
        var mA = new Vector3(mw * 0.62f, lipY - ma * 0.35f, z0 - 0.08f);
        var mB = new Vector3(mw * 0.3f * tp, lipY - mb * 0.5f, zt - mb * 0.7f);
        float ca = MathF.Min(mh * 0.3f + 0.02f, R * 1.25f), cb = MathF.Min(mh * 0.2f * tp + 0.015f, R * 0.9f);
        for (int sd = -1; sd <= 1; sd += 2)
        {
            h.Add(Blob.Bar(CoatP, mA * new Vector3(sd, 1, 1), mB * new Vector3(sd, 1, 1), ma, mb));
            float cx = s.EyeX * 0.45f, cy = s.EyeY + R * 0.3f;
            h.Add(Blob.Bar(CoatP, new Vector3(sd * cx, cy, Surf(cx, cy, s.EyeZ) - ca * 0.9f),
                                  new Vector3(sd * mw * 0.2f * tp, md - mh * 0.5f + cb, zt - cb * 0.9f - 0.03f), ca, cb));
            // the core, so the four make a box and not a bundle of rods
            float ka = MathF.Min(mh * 0.72f, mw * 0.55f), kb = MathF.Min(mh * 0.5f, mw * tp * 0.4f);
            h.Add(Blob.Bar(CoatP, new Vector3(sd * mw * 0.25f, md - mh * 0.08f, z0 - 0.1f), new Vector3(sd * mw * 0.12f * tp, md - mh * 0.05f, zt - kb - 0.02f), ka, kb));
        }

        // the beak: a hooked point of horn over the tip, and its lower half on the chin
        if (beak)
        {
            L.RemoveAll(b => b.Part == BeakP);
            float ba = MathF.Max(mb, cb) * 1.25f + 0.02f;
            h.Add(Blob.Bar(BeakP, new Vector3(0, md - mh * 0.3f, zt - 0.28f), new Vector3(0, lipY + mb * 0.3f, zt + 0.08f), ba, 0.025f));
        }

        // the lower jaw: from the hinge behind the eye to the chin, set inside the upper so the upper overhangs it
        var hinge = new Vector3(s.CheekX * 0.8f, lipY - 0.02f, -0.18f * cr.Z);
        float ja = s.JawH * 0.7f + 0.04f, jb = s.JawH * 0.42f + 0.01f;
        for (int sd = -1; sd <= 1; sd += 2)
            h.Add(Blob.Bar(JawP, hinge * new Vector3(sd, 1, 1),
                                 new Vector3(sd * mw * 0.22f * tp, lipY + mb * 0.2f + jb + drop, zt - 0.12f - drop * 0.35f), ja, jb));
        h.Add(new Blob(JawP, 0, lipY + mb * 0.2f + jb + drop, zt - 0.14f - drop * 0.35f, mw * 0.26f * tp + 0.02f, jb * 1.1f, 0.1f));

        for (int sd = -1; sd <= 1; sd += 2)
        {
            // the arch under the eye back to the hinge, and the jaw muscle bulging over the hinge
            h.Add(Blob.Bar(CoatP, new Vector3(sd * s.EyeX * 0.95f, s.EyeY + R * 1.5f, s.EyeZ - 0.02f), new Vector3(sd * hinge.X * 1.04f, hinge.Y - 0.08f, hinge.Z + 0.04f),
                                  0.05f + s.Cheek * 0.06f, 0.07f + s.Cheek * 0.1f));
            h.Add(new Blob(CoatP, sd * s.CheekX * 0.7f, (s.EyeY + hinge.Y) * 0.5f, hinge.Z - 0.05f, s.Cheek * 0.5f, s.Cheek * 0.55f, s.Cheek * 0.7f));
            // the temple hollow behind the eye
            h.Add(new Blob(CoatP, sd * s.CheekX * 0.82f, s.EyeY + R * 0.4f, s.EyeZ - 0.3f, 0.1f, 0.08f, 0.13f) { Sub = true });
            // the opening in front of the eye of the great hunters
            if (bst.Kind == Kind.Carnotaurus)
                h.Add(new Blob(CoatP, sd * (mw * 0.55f + ma * 0.9f + 0.04f), md - mh * 0.12f, z0 + s.MuzLen * 0.22f, 0.11f, mh * 0.26f, s.MuzLen * 0.2f) { Sub = true });
            // the nostril
            if (!beak) h.Add(new Blob(CoatP, sd * mw * 0.24f * tp, md - mh * 0.42f, zt - 0.1f, 0.045f, 0.035f, 0.055f) { Sub = true });

            if (!bst.Eyeless)
            {
                h.Add(new Blob(CoatP, sd * s.EyeX, s.EyeY, s.EyeZ + s.EyeR * 0.7f, s.EyeR * 1.35f, s.EyeR * 1.0f, s.EyeR * 0.85f) { Sub = true });
                h.Add(new Blob(Ball, sd * s.EyeX, s.EyeY, s.EyeZ, s.EyeR, s.EyeR, s.EyeR) { Hard = true });
                Lids(h, s, sd, 0.56f, 0.3f);
            }
            // the brow: a heavy shelf jutting over the eye, drawn down toward the snout, pressed into the skull
            {
                float bra = R * (dino ? 0.75f : 0.6f), brb = R * 0.5f;
                float x1 = s.EyeX * 0.6f, y1 = s.EyeY - R * 0.8f, x2 = s.EyeX * 1.1f, y2 = s.EyeY - R * 1.1f;
                h.Add(Blob.Bar(CoatP, new Vector3(sd * x1, y1, MathF.Max(Surf(x1, y1, s.EyeZ) - bra * 0.5f, s.EyeZ + R * 0.4f)),
                                      new Vector3(sd * x2, y2, Surf(x2, y2, s.EyeZ - R) - brb * 0.6f - R * 0.6f), bra, brb));
            }
        }

        // teeth along the edge of the upper jaw, and a lower row showing in the gape
        bool teeth = s.TeethRow || bst.Open > 0;
        if (teeth)
        {
            float big = s.TeethRow ? 1 : 0.55f;
            for (int sd = -1; sd <= 1; sd += 2)
                for (float t = 0.08f; t < 0.95f; t += 0.085f + 0.03f * r.F())
                {
                    var P = Vector3.Lerp(mA, mB, t); float rad = BL.Lerp(ma, mb, t);
                    var at = new Vector3(sd * (P.X + rad * 0.25f), P.Y + rad * 0.72f, P.Z);
                    h.Add(Along(ToothP, at, new Vector3(0, 1, 0.12f), (0.1f + 0.07f * r.F()) * big, 0.026f * big + 0.006f));
                    if (bst.Open > 0 && r.Chance(0.7f))
                    {
                        var J = Vector3.Lerp(hinge, new Vector3(mw * 0.22f * tp, lipY + mb * 0.2f + jb + drop, zt - 0.12f - drop * 0.35f), 0.25f + 0.7f * t);
                        h.Add(Along(ToothL, new Vector3(sd * J.X * 0.92f, J.Y - jb * 0.8f, J.Z), new Vector3(0, -1, 0.1f), (0.07f + 0.05f * r.F()) * big, 0.022f * big + 0.005f));
                    }
                }
        }
        foreach (var b in L) if (b.Part == ToothP && b.Own.E < 0) b.Part = ToothL;
    }

    static void Reshape(Beast bst, BR r)
    {
        var s = bst.Sp; var h = bst.Head; var L = h.Blobs; var cr = s.Cran;
        float z0 = cr.Z * 0.45f, zt = z0 + s.MuzLen;
        bool snarl = bst.Bared;

        // ---- reptiles: a brow ridge over each eye, drawn down toward the snout, and a lower tooth turned up
        if (s.Reptile)
        {
            foreach (var b in L) if (b.Part == ToothP && b.Own.E < 0) b.Part = ToothL;
            bool broad = bst.Kind is Kind.Ankylosaurus or Kind.HornedLizard;
            if (!broad && !s.Turret) { ReptileFace(bst, r); return; }
            if (!broad)
            {
                // a reptile's skull is narrow and long, its cheeks drawn in under the eye, not jowls
                L[0].R = new(cr.X * 0.82f, cr.Y * 0.84f, cr.Z * 1.05f); L[0].C = new(0, 0.04f, -0.05f);
                foreach (var b in L)
                    if (b.Part == CoatP && MathF.Abs(b.C.Y - 0.28f) < 1e-4f && MathF.Abs(b.C.Z - 0.25f) < 1e-4f)
                    { b.C = new(MathF.Sign(b.C.X) * s.CheekX * 0.85f, 0.2f, 0.3f); b.R = new(s.Cheek * 0.5f, s.Cheek * 0.55f, s.Cheek * 1.05f); }
            }
            // the body: not a balloon behind the head but a neck and shoulders, narrower and lower, falling away
            foreach (var b in bst.Body.Blobs)
                if (b.Part == BodyP) { b.R = new(b.R.X * 0.72f, b.R.Y * 0.85f, b.R.Z); b.C += new Vector3(0, 0.3f + 0.1f * b.R.Y, -0.1f); }
            if (s.Nose == NoseK.Beak)
            {
                // a broad beak: two points of horn side by side, squared across the front, not a ball
                L.RemoveAll(b => b.Part == BeakP);
                float md = s.MuzDrop, mh = s.MuzH, mw = s.MuzW;
                for (int sd = -1; sd <= 1; sd += 2)
                    h.Add(Blob.Bar(BeakP, new Vector3(sd * mw * 0.3f, md - mh * 0.25f, zt - 0.3f), new Vector3(sd * mw * 0.22f, md + mh * 0.4f, zt + 0.02f), mh * 0.42f, 0.035f));
            }
            if (bst.Eyeless) return;
            if (!s.Turret)
            {
                L.RemoveAll(b => b.Part == Ball);
                float ez = SurfZ(L[0], s.EyeX, s.EyeY);
                if (float.IsFinite(ez)) s.EyeZ = MathF.Max(s.EyeZ - s.EyeR * 0.3f, ez - s.EyeR * 0.5f);
            }
            for (int sd = -1; sd <= 1; sd += 2)
            {
                if (!s.Turret)
                {
                    h.Add(new Blob(CoatP, sd * s.EyeX, s.EyeY, s.EyeZ + s.EyeR * 0.5f, s.EyeR * 1.6f, s.EyeR * 1.15f, s.EyeR * 1.1f) { Sub = true });
                    h.Add(new Blob(Ball, sd * s.EyeX, s.EyeY, s.EyeZ, s.EyeR, s.EyeR, s.EyeR) { Hard = true });
                }
                Lids(h, s, sd, 0.52f, 0.35f);
                // the ridge over the eye, heavy and drawn down toward the snout
                h.Add(new Blob(CoatP, sd * s.EyeX * 0.92f, s.EyeY - s.EyeR * 0.85f, s.EyeZ, s.EyeR * 1.8f, s.EyeR * 0.5f, s.EyeR * 1.4f).Tilt(0.1f, 0, -sd * 0.25f));
            }
            return;
        }

        // ---- the old eyes, brows, ears and cheeks go; the new are built on the new skull
        float browY = s.EyeY - s.EyeR * 1.05f;
        L.RemoveAll(b => b.Part is Ball or EarP
            || (b.Part == CoatP && MathF.Abs(MathF.Abs(b.C.X) - s.EyeX) < 1e-4f && MathF.Abs(b.C.Y - browY) < 1e-4f)
            || (b.Part == CoatP && MathF.Abs(b.C.Y - 0.28f) < 1e-4f && MathF.Abs(b.C.Z - 0.25f) < 1e-4f));
        // the braincase low and long, the forehead a slope down to the stop
        L[0].C = new(0, 0.08f * cr.Y, -0.1f); L[0].R = new(cr.X * 0.84f, cr.Y * 0.72f, cr.Z * 1.02f);
        L[1].C = new(0, -0.08f * cr.Y, 0.38f * cr.Z); L[1].R = new(cr.X * 0.58f, cr.Y * 0.4f, cr.Z * 0.56f);

        bool cat = s.Nose == NoseK.Pad;
        s.EyeR *= cat ? 0.9f : 0.8f;
        // ---- the face in bars, not balls: the game's two muzzle masses, the ridge and the jaw go
        bool Near(Vector3 c, float x, float y, float z) => MathF.Abs(c.X - x) < 1e-4f && MathF.Abs(c.Y - y) < 1e-4f && MathF.Abs(c.Z - z) < 1e-4f;
        L.RemoveAll(b => b.Part == JawP
            || (b.Part == CoatP && (Near(b.C, 0, s.MuzDrop * 0.75f, z0 + s.MuzLen * 0.3f) || Near(b.C, 0, s.MuzDrop, z0 + s.MuzLen * 0.72f)))
            || (b.Part == CoatP && b.C.X == 0 && !b.Hard && (b.Own.B != 0 || b.Own.E != 1 || b.Own.H != 0)));
        {
            float mw = s.MuzW, mh = s.MuzH, tp = s.Taper;
            // the muzzle: two tapering bars side by side, so it is broad and squared, a groove down the top between them
            // (a cat's is short and broad, its whisker pads full)
            float ra = cat ? MathF.Max(mh, mw * 0.62f) * 0.72f : MathF.Min(mh * 0.62f, mw * 0.62f);
            float rb = cat ? mw * tp * 0.5f : MathF.Min(mh * 0.5f, mw * tp * 0.42f);
            for (int sd = -1; sd <= 1; sd += 2)
                h.Add(Blob.Bar(CoatP, new Vector3(sd * mw * (cat ? 0.36f : 0.4f), s.MuzDrop * 0.55f + mh * 0.05f, z0 - 0.08f),
                                      new Vector3(sd * mw * (cat ? 0.34f : 0.3f) * tp, s.MuzDrop + mh * 0.12f, zt - rb * 0.55f),
                                      ra, rb));
            // the bridge of the nose, from the stop between the eyes to the nose
            h.Add(Blob.Bar(CoatP, new Vector3(0, s.EyeY + s.EyeR * 0.6f, s.EyeZ - 0.05f), new Vector3(0, s.MuzDrop - mh * 0.45f, zt - 0.12f),
                           cat ? mw * 0.36f : mw * 0.26f, cat ? mw * 0.26f : mw * 0.16f));
            // the mandibles: from under the ear to the chin, dropping as the mouth opens
            float jy = s.MuzDrop + mh * 0.82f, drop = bst.Open * 0.9f;
            for (int sd = -1; sd <= 1; sd += 2)
                h.Add(Blob.Bar(JawP, new Vector3(sd * s.CheekX * 0.72f, 0.36f, -0.08f),
                                     new Vector3(sd * mw * 0.22f * tp, jy + s.JawH * 0.2f + drop, zt - 0.16f - drop * 0.3f),
                                     s.JawH * 0.75f + 0.05f, s.JawH * 0.5f));
            // the chin
            h.Add(new Blob(JawP, 0, jy + s.JawH * 0.25f + drop, zt - 0.2f - drop * 0.3f, mw * 0.3f * tp, s.JawH * 0.55f, 0.12f));
        }
        float sz = MathF.Max(SurfZ(L[0], s.EyeX, s.EyeY), SurfZ(L[1], s.EyeX, s.EyeY));
        if (float.IsFinite(sz)) s.EyeZ = sz - s.EyeR * 0.42f;

        for (int sd = -1; sd <= 1; sd += 2)
        {
            // the arch of the cheekbone, wide under the eye and running back to the ear; the jaw muscle under it
            h.Add(Blob.Bar(CoatP, new Vector3(sd * s.EyeX * 1.0f, s.EyeY + s.EyeR * 1.5f, s.EyeZ - 0.02f), new Vector3(sd * s.CheekX * 1.05f, 0.08f, -0.28f), 0.075f + s.Cheek * 0.08f, 0.1f + s.Cheek * 0.12f));
            h.Add(new Blob(CoatP, sd * s.CheekX * 0.82f, 0.4f, -0.02f, s.Cheek * 0.6f, s.Cheek * 0.72f, s.Cheek * 0.8f));
            // the socket, and the eye sunk in it
            h.Add(new Blob(CoatP, sd * s.EyeX, s.EyeY, s.EyeZ + s.EyeR * 0.75f, s.EyeR * 1.3f, s.EyeR * 0.95f, s.EyeR * 0.8f) { Sub = true });
            h.Add(new Blob(Ball, sd * s.EyeX, s.EyeY, s.EyeZ, s.EyeR, s.EyeR, s.EyeR) { Hard = true });
            // the brow: a shelf over the eye, its inner end drawn down toward the nose
            float frown = snarl ? 0.42f : 0.28f;
            float fd = frown * s.EyeR * 1.4f;
            h.Add(Blob.Bar(CoatP, new Vector3(sd * s.EyeX * 0.35f, s.EyeY - s.EyeR * 1.05f + fd, s.EyeZ + s.EyeR * 0.55f),
                                  new Vector3(sd * s.EyeX * 1.32f, s.EyeY - s.EyeR * 1.35f - fd * 0.4f, s.EyeZ - s.EyeR * 0.7f), s.EyeR * 0.5f, s.EyeR * 0.34f));
            // the lids narrow the eye: a beast does not stare round-eyed like a toy
            Lids(h, s, sd, snarl ? 0.6f : cat ? 0.46f : 0.52f, cat ? 0.32f : 0.42f);
            // hollows: under the arch of the cheekbone, and at the temple behind the eye
            h.Add(new Blob(CoatP, sd * (s.CheekX * 0.92f + 0.04f), 0.27f, 0.5f, s.Cheek * 0.32f, s.Cheek * 0.22f, s.Cheek * 0.5f) { Sub = true });
            h.Add(new Blob(CoatP, sd * s.EyeX * 1.3f, s.EyeY - s.EyeR * 0.3f, s.EyeZ - 0.28f, 0.13f, 0.11f, 0.17f) { Sub = true });
            // the lips hang off the jaw; a snarl draws them up and back off the teeth
            if (s.Nose is NoseK.Dog or NoseK.Pad)
            {
                float up = snarl ? -s.MuzH * 0.22f : 0, back = snarl ? -s.MuzLen * 0.08f : 0;
                h.Add(new Blob(CoatP, sd * s.MuzW * 0.66f * s.Taper, s.MuzDrop + s.MuzH * 0.58f + up, z0 + s.MuzLen * 0.58f + back, s.MuzW * 0.32f, s.MuzH * 0.44f, s.MuzLen * 0.38f));
            }
        }

        // ---- the ears: small, rooted on the new skull and set back; laid flat back in a snarl
        float Top(float x, float z)
        {
            var c = L[0];
            float q = 1 - (x - c.C.X) * (x - c.C.X) / (c.R.X * c.R.X) - (z - c.C.Z) * (z - c.C.Z) / (c.R.Z * c.R.Z);
            return c.C.Y - c.R.Y * MathF.Sqrt(MathF.Max(q, 0.05f));
        }
        int torn = r.Chance(0.3f) ? (r.Chance(0.5f) ? -1 : 1) : 0;
        if (s.Ears != EarK.None)
            for (int sd = -1; sd <= 1; sd += 2)
            {
                float es = s.EarS, lay = snarl ? -0.75f : -0.2f;
                s.EarX = MathF.Min(s.EarX, L[0].R.X * 0.78f);
                s.EarY = Top(s.EarX, -0.25f) - 0.04f;
                Blob ear = s.Ears switch
                {
                    EarK.Round => Along(EarP, new Vector3(sd * s.EarX * 0.95f, s.EarY + 0.07f, -0.3f), new Vector3(sd * 0.5f, -0.85f, lay - 0.1f), 0.42f * es, 0.17f * es, 0.05f),
                    EarK.Small => Along(EarP, new Vector3(sd * s.EarX * 0.95f, s.EarY + 0.07f, -0.3f), new Vector3(sd * 0.55f, -0.8f, lay - 0.1f), 0.32f * es, 0.13f * es, 0.05f),
                    EarK.Point => Along(EarP, new Vector3(sd * s.EarX * 0.88f, s.EarY + 0.08f, -0.18f), new Vector3(sd * 0.42f, -0.85f, lay), 0.6f * es, 0.17f * es, 0.045f),
                    EarK.Tall => Along(EarP, new Vector3(sd * s.EarX * 0.82f, s.EarY + 0.08f, -0.2f), new Vector3(sd * 0.3f, -0.9f, lay), 0.82f * es, 0.17f * es, 0.045f),
                    _ => Along(EarP, new Vector3(sd * (s.Cran.X * 0.8f), -0.4f, -0.12f), new Vector3(sd * 0.3f, 1, 0.05f), 0.75f * es, 0.19f * es, 0.07f),
                };
                ear.Hard = true;
                h.Add(ear);
                if (sd == torn && s.Ears != EarK.Flop)
                {
                    // an old wound: a bite out of the ear's edge
                    var dir = new Vector3(ear.Own.B, ear.Own.E, ear.Own.H);
                    var at = ear.C + dir * ear.R.Y * 0.35f + new Vector3(sd * ear.R.X * 0.9f, 0, 0);
                    h.Add(new Blob(EarP, at.X, at.Y, at.Z, ear.R.X * 0.55f, ear.R.X * 0.45f, 0.2f) { Sub = true, Hard = true });
                }
            }

        // ---- a snarl bares a full set: the game's four canines lengthened, the incisors across the front, the cheek teeth
        if (snarl)
        {
            foreach (var b in L)
                if (b.Part == ToothP)
                {
                    bool upper = b.Own.E > 0;
                    if (!upper) b.Part = ToothL;
                    float k = upper ? 1.45f : 1.35f;
                    var dir = new Vector3(b.Own.B, b.Own.E, b.Own.H); var bas = b.C - dir * b.R.Y;
                    b.R = new(b.R.X * 1.15f, b.R.Y * k, b.R.Z * 1.15f); b.C = bas + dir * b.R.Y;
                }
            float ey = s.MuzDrop + s.MuzH * 0.64f, ly = s.MuzDrop + s.MuzH * 0.92f + bst.Open;
            for (int i = -2; i <= 2; i++)
            {
                float x = i * s.MuzW * 0.11f * s.Taper;
                h.Add(Along(ToothP, new Vector3(x, ey, zt - 0.05f - 0.02f * MathF.Abs(i)), new Vector3(0, 1, 0.05f), 0.08f + 0.02f * r.F(), 0.022f));
                h.Add(Along(ToothL, new Vector3(x * 0.9f, ly, zt - 0.1f - 0.02f * MathF.Abs(i)), new Vector3(0, -1, 0.05f), 0.06f + 0.02f * r.F(), 0.02f));
            }
            for (int sd = -1; sd <= 1; sd += 2)
                for (float z = z0 + s.MuzLen * 0.35f; z < zt - 0.24f; z += 0.09f + 0.03f * r.F())
                {
                    float t = (z - z0) / s.MuzLen, hw = s.MuzW * BL.Lerp(0.95f, s.Taper, t) * 0.82f;
                    h.Add(Along(ToothP, new Vector3(sd * hw, ey - 0.02f, z), new Vector3(0, 1, 0.08f), 0.08f + 0.06f * r.F(), 0.026f));
                }
        }
        else foreach (var b in L) if (b.Part == ToothP && b.Own.E < 0) b.Part = ToothL;

        // ---- the ruff: not a ball beside each cheek but tufts swept back and down off the jaw
        if (bst.ManeG != null && s.Ruff > 0)
        {
            float rf = s.Ruff;
            bst.ManeG.Blobs.RemoveAll(b => MathF.Abs(b.C.Y - 0.4f) < 1e-4f && MathF.Abs(b.C.Z + 0.08f) < 1e-4f);
            for (int sd = -1; sd <= 1; sd += 2)
                for (int j = 0; j < 4; j++)
                {
                    float t = j / 3f;
                    var c = new Vector3(sd * (cr.X * (0.62f + 0.22f * t)), 0.18f + 0.34f * t, -0.05f - 0.3f * t);
                    bst.ManeG.Add(new Blob(ManeP, c.X, c.Y, c.Z, 0.12f + 0.12f * rf, 0.22f + 0.2f * rf, 0.14f + 0.08f * rf).Tilt(-0.5f, sd * 0.3f, sd * (0.5f + 0.4f * t)));
                }
            bst.ManeG.K = 0.1f;
        }

        // ---- the hackles up behind the head
        if (bst.Mane <= 0)
            bst.Body.Add(new Blob(BodyP, 0, cr.Y * 0.05f, -cr.Z * 0.95f, s.NeckW * 0.95f + 0.15f, 0.55f, 0.85f));
    }

    /// <summary>The body's coat in clumps that hang down, so the shoulders are not a cushion.</summary>
    public static float AnatBodyDisp(Beast b, Vector3 p)
    {
        var s = b.Sp;
        if (Old) return 0;
        if (s.Reptile)
        {
            // the loose skin of the throat and the neck in folds across it
            if (s.Turret || b.Kind is Kind.HornedLizard or Kind.Ankylosaurus) return 0;
            float w = BL.Smooth(-0.45f, 0.0f, p.Y) * BL.Smooth(-0.2f, -0.6f, p.Z) * BL.Smooth(-3.2f, -2.2f, p.Z);
            if (w < 0.01f) return 0;
            float f = MathF.Sin(p.Z * 11 + 2.5f * b.Nz.Fbm(p.X * 2 + 4, p.Y * 2, 2) + 1.5f * p.Y);
            return 0.045f * w * (BL.Smooth(0.1f, 0.85f, f) - 0.35f);
        }
        if (s.Pelt is Pelt.Hide or Pelt.Scale) return 0;
        float cl = b.Nz.Ridged(p.X * 7 + p.Z * 5 + 13, p.Y * 1.6f, 3);
        return (0.006f * s.FurLen + 0.004f) * (cl - 0.45f) * 2;
    }

    /// <summary>The mane and the ruff in ragged locks, not a smooth cushion.</summary>
    public static float ManeDisp(Beast b, Vector3 l)
    {
        if (Old) return 0.1f * (b.Nz.Fbm(l.X * 3 + 9, l.Y * 3, 3) - 0.5f);
        float ang = MathF.Atan2(l.Y - 0.2f, l.X), rad = MathF.Sqrt(l.X * l.X + (l.Y - 0.2f) * (l.Y - 0.2f) + l.Z * l.Z * 0.3f);
        float locks = b.Nz.Ridged(ang * 7 + 3, rad * 1.6f + l.Z, 3);
        return 0.08f * (b.Nz.Fbm(l.X * 3 + 9, l.Y * 3, 3) - 0.5f) + 0.09f * (locks - 0.55f);
    }

    /// <summary>The bench's relief on the head: the snout and the brow creased in a snarl, the skin round the eye in folds.</summary>
    public static float AnatDisp(Beast b, Vector3 p)
    {
        var s = b.Sp;
        if (Old || s.Reptile) return 0;
        float z0 = b.Z0, zt = b.Zt, d = 0;
        // the pelt in clumps, lying back from the muzzle: the outline goes ragged, as a wild coat does and a toy's does not
        if (s.Pelt is Pelt.Fur or Pelt.Bristle)
        {
            float w = BL.Smooth(zt - 0.15f, z0 - 0.1f, p.Z);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                float ex = (p.X - sd * s.EyeX) / (s.EyeR * 2.4f), ey = (p.Y - s.EyeY) / (s.EyeR * 2.2f);
                w *= 1 - MathF.Exp(-(ex * ex + ey * ey));
            }
            if (w > 0.02f)
            {
                float cl = b.Nz.Ridged((p.X + 0.25f * p.Y) * 11 + 5, p.Z * 2.5f - p.Y * 1.5f, 3);
                d += (0.003f * s.FurLen + 0.004f) * w * (cl - 0.45f) * 2;
            }
        }
        if (b.Bared)
        {
            // across the top of the snout, ridges that bunch toward the brow
            float onTop = BL.Smooth(s.MuzDrop - s.MuzH * 0.2f, s.MuzDrop - s.MuzH * 0.9f, p.Y) * BL.Smooth(s.MuzW * 1.1f, s.MuzW * 0.4f, MathF.Abs(p.X));
            float along = BL.Smooth(z0 - 0.05f, z0 + 0.15f, p.Z) * BL.Smooth(zt - 0.05f, zt - 0.3f, p.Z);
            if (onTop * along > 0.01f)
            {
                float w = MathF.Sin((p.Z - z0) * 34 + 4 * b.Nz.Fbm(p.X * 5 + 2, p.Z * 3, 2) + 2.5f * p.X * p.X);
                d += 0.016f * onTop * along * BL.Smooth(0.2f, 0.9f, w);
            }
            // between the brows, upright folds
            float mid = BL.Smooth(s.EyeX * 0.8f, 0.05f, MathF.Abs(p.X)) * BL.Smooth(s.EyeY + s.EyeR * 0.5f, s.EyeY - s.EyeR * 0.6f, p.Y) * BL.Smooth(s.EyeZ - 0.2f, s.EyeZ + 0.05f, p.Z);
            if (mid > 0.01f) d += 0.014f * mid * BL.Smooth(0.3f, 0.95f, MathF.Abs(MathF.Sin(p.X * 40)));
        }
        return d;
    }
}
