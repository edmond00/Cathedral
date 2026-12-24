#nullable disable
namespace Cathedral.Game.MindArt;

public static partial class Symbols
{
    static void Body()
    {
        Def(Sym.Eye, SymKind.Plain, p =>
        {
            var lens = C(0, 0.62f, 1.0f) & C(0, -0.62f, 1.0f);
            p.Fill(Role.Bone, lens, 0.78f);
            p.Fill(Role.Accent, C(0, 0, 0.34f) & lens, 0.55f);
            p.Fill(Role.Ink, C(0, 0, 0.14f));
            p.Fill(Role.Light, C(-0.11f, -0.1f, 0.06f));
            p.Fill(Role.Body, A(0, 0.62f, 1.06f, 0.08f, -Pi * 0.8f, -Pi * 0.2f), 0.6f);
            p.Fill(Role.Body, A(0, -0.62f, 1.04f, 0.05f, Pi * 0.24f, Pi * 0.76f), 0.45f);
        });

        Def(Sym.Ear, SymKind.Plain, p =>
        {
            var outer = E(0.02f, -0.12f, 0.5f, 0.74f) | E(0.06f, 0.55f, 0.22f, 0.25f);
            p.Fill(Role.Flesh, outer);
            p.Fill(Role.Flesh, A(-0.02f, -0.15f, 0.32f, 0.1f, -Pi * 1.1f, Pi * 0.35f), 0.42f);
            p.Fill(Role.Ink, E(-0.08f, 0.08f, 0.13f, 0.2f));
        });

        // A face in profile, turned right and cut by the edge behind the cheek: brow, a long nose
        // foremost, lips, chin; three threads of scent drawn into the nostril.
        Def(Sym.Nose, SymKind.Plain, p =>
        {
            var face = P(-0.98f, -0.98f, -0.3f, -0.98f, -0.2f, -0.7f, -0.18f, -0.45f, -0.24f, -0.34f,
                -0.12f, -0.22f, 0.38f, 0.2f, 0.36f, 0.3f, 0.02f, 0.3f, 0.04f, 0.38f, -0.05f, 0.44f, 0.02f, 0.52f,
                -0.08f, 0.64f, -0.24f, 0.74f, -0.5f, 0.7f, -0.56f, 0.98f, -0.98f, 0.98f);
            p.Fill(Role.Flesh, face, 0.62f);
            p.Fill(Role.Ink, A(0.06f, 0.24f, 0.08f, 0.035f, -Pi * 0.3f, Pi * 0.9f) | Q(-0.42f, -0.32f, -0.33f, -0.36f, -0.26f, -0.3f, 0.035f, 0.02f)
                | L(-0.12f, 0.44f, -0.03f, 0.44f, 0.03f) | Q(-0.48f, -0.42f, -0.36f, -0.5f, -0.22f, -0.44f, 0.03f, 0.02f));
            for (int i = 0; i < 3; i++)
            {
                var pts = new List<float>();
                float y0 = -0.42f + i * 0.38f;
                for (int j = 0; j <= 14; j++)
                {
                    float t = j / 14f, x = 0.98f - t * 0.82f;
                    pts.Add(x); pts.Add(y0 + (0.32f - y0) * t * t + 0.09f * MathF.Sin(t * 8 + i * 2) * (1 - t));
                }
                p.Fill(Role.Accent, Pa(0.08f - i * 0.01f, pts.ToArray()), 0.92f - i * 0.08f);
            }
        });

        // A mouth, the lips a little parted: the upper lip drawn up in the bow under the nose, the
        // fuller lower lip with its light and its fine creases, the dark between them and the edge of
        // the teeth. A flat, even pair of lips read as a bun.
        Def(Sym.Lips, SymKind.Plain, p =>
        {
            var upper = P(-0.88f, 0.04f, -0.62f, -0.12f, -0.38f, -0.26f, -0.19f, -0.34f, -0.08f, -0.3f, 0.0f, -0.23f, 0.08f, -0.3f, 0.19f, -0.34f,
                0.38f, -0.26f, 0.62f, -0.12f, 0.88f, 0.04f, 0.56f, 0.0f, 0.26f, -0.04f, 0.08f, -0.05f, 0.0f, -0.01f, -0.08f, -0.05f, -0.26f, -0.04f, -0.56f, 0.0f);
            var lower = P(-0.88f, 0.04f, -0.56f, 0.08f, -0.26f, 0.1f, 0.0f, 0.09f, 0.26f, 0.1f, 0.56f, 0.08f, 0.88f, 0.04f,
                0.64f, 0.26f, 0.34f, 0.42f, 0.0f, 0.47f, -0.34f, 0.42f, -0.64f, 0.26f);
            var mouth = P(-0.8f, 0.04f, -0.56f, 0.0f, -0.26f, -0.04f, 0.0f, -0.01f, 0.26f, -0.04f, 0.56f, 0.0f, 0.8f, 0.04f,
                0.56f, 0.08f, 0.26f, 0.1f, 0.0f, 0.09f, -0.26f, 0.1f, -0.56f, 0.08f);
            p.Fill(Role.Ink, (upper | lower | mouth).Grow(0.04f));
            p.Fill(Role.Ink, mouth);
            p.Fill(Role.Bone, B(0, 0.035f, 0.3f, 0.022f, 0.02f) & mouth, 0.8f);
            p.Fill(Role.Body, upper, 0.56f, 0.12f);
            p.Fill(Role.Body, lower, 0.74f, 0.16f);
            p.Fill(Role.Light, E(0.12f, 0.24f, 0.2f, 0.06f).Turn(-0.08f, 0.12f, 0.24f), 0.9f);
            p.Fill(Role.Light, E(-0.24f, -0.2f, 0.1f, 0.03f).Turn(-0.4f, -0.24f, -0.2f), 0.75f);
            foreach (float x in new[] { -0.42f, -0.22f, 0.3f, 0.48f })
                p.Fill(Role.Ink, L(x, 0.17f, x * 1.06f, 0.33f, 0.012f) & lower, 0.3f);
            p.Fill(Role.Ink, L(-0.07f, -0.36f, -0.06f, -0.5f, 0.018f) | L(0.07f, -0.36f, 0.06f, -0.5f, 0.018f), 0.3f);
        });

        Def(Sym.Hand, SymKind.Holder, p =>
        {
            var palm = B(0, 0.35f, 0.34f, 0.38f, 0.16f);
            var fingers = L(-0.25f, 0.05f, -0.3f, -0.55f, 0.16f) | L(-0.08f, 0, -0.09f, -0.78f, 0.17f)
                        | L(0.09f, 0, 0.1f, -0.8f, 0.17f) | L(0.25f, 0.05f, 0.3f, -0.6f, 0.15f);
            var thumb = Q(-0.28f, 0.45f, -0.6f, 0.3f, -0.66f, -0.08f, 0.2f, 0.14f);
            p.Fill(Role.Flesh, palm | fingers | thumb | B(0, 0.82f, 0.24f, 0.14f));
            p.Fill(Role.Ink, Q(-0.22f, 0.25f, 0, 0.45f, 0.25f, 0.2f, 0.03f, 0.03f));
        }, 0, -0.32f, 0.55f);

        // A fist raised, its back to us: compact as a stone, the four curled fingers a row of squat
        // segments under the arch of the knuckles, the thumb clamped across the front of them with its
        // nail, the heel of the hand, the wrist. Tall finger columns read as a glove or a crown, and two
        // rows of segments as fingers held straight.
        Def(Sym.Fist, SymKind.Plain, p =>
        {
            var arm = P(-0.26f, 0.48f, 0.3f, 0.48f, 0.26f, 0.98f, -0.22f, 0.98f);
            p.Fill(Role.Ink, arm.Grow(0.03f));
            p.Fill(Role.Flesh, arm, 0.44f);
            p.Fill(Role.Cloth, B(0.02f, 0.9f, 0.3f, 0.09f, 0.03f), 0.42f);
            var palm = B(0.0f, 0.04f, 0.5f, 0.44f, 0.2f);
            p.Fill(Role.Ink, palm.Grow(0.035f));
            p.Fill(Role.Flesh, palm, 0.56f, 0.14f);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.36f + i * 0.24f, top = -0.56f + MathF.Abs(i - 1.3f) * 0.05f, s = i == 3 ? 0.88f : 1f;
                var seg = B(x, top + 0.15f, 0.115f * s, 0.15f, 0.09f);
                p.Fill(Role.Ink, seg.Grow(0.03f));
                p.Fill(Role.Flesh, seg, 0.78f, 0.07f);
                p.Fill(Role.Light, E(x - 0.02f, top + 0.05f, 0.06f, 0.03f), 0.9f);
            }
            var thumb = T(-0.6f, 0.08f, 0.12f, -0.06f, 0.18f, 0.13f);
            p.Fill(Role.Ink, thumb.Grow(0.035f));
            p.Fill(Role.Flesh, thumb, 0.84f, 0.07f);
            var nail = E(0.05f, -0.06f, 0.09f, 0.065f).Turn(-0.2f, 0.05f, -0.06f);
            p.Fill(Role.Ink, nail.Grow(0.02f));
            p.Fill(Role.Bone, nail, 0.88f);
            p.Fill(Role.Ink, A(-0.38f, 0.02f, 0.08f, 0.016f, Pi * 0.6f, Pi * 1.3f), 0.3f);
            p.Fill(Role.Ink, Q(0.2f, 0.28f, 0.34f, 0.2f, 0.42f, 0.0f, 0.016f, 0.012f), 0.3f);
        });

        // Two hands pressed together upright, seen a little from the side: the near hand's fingers each
        // drawn, the thumbs crossed, the sleeves falling from the wrists.
        Def(Sym.Praying, SymKind.Plain, p =>
        {
            p.Fill(Role.Cloth, P(-0.3f, 0.5f, -0.02f, 0.55f, -0.18f, 0.98f, -0.62f, 0.98f), 0.4f);
            p.Fill(Role.Cloth, P(0.02f, 0.55f, 0.32f, 0.5f, 0.62f, 0.98f, 0.18f, 0.98f), 0.5f);
            // The far hand, only its edge showing beyond the near one.
            p.Fill(Role.Flesh, P(-0.02f, -0.9f, -0.14f, -0.72f, -0.22f, -0.3f, -0.28f, 0.1f, -0.26f, 0.55f, -0.02f, 0.55f), 0.5f);
            // The near hand's four fingers, tips stepping down from the middle one.
            float[] tip = { -0.62f, -0.92f, -0.82f, -0.66f };
            for (int i = 3; i >= 0; i--)
            {
                float x = 0.04f + i * 0.07f;
                var f = L(x, tip[i] + 0.08f, x + 0.03f, 0.05f, 0.15f);
                p.Fill(Role.Ink, f.Grow(0.025f));
                p.Fill(Role.Flesh, f, 0.85f - i * 0.06f);
            }
            p.Fill(Role.Flesh, B(0.13f, 0.32f, 0.2f, 0.26f, 0.08f), 0.72f);
            var thumb = Q(0.06f, 0.35f, -0.08f, 0.15f, -0.06f, -0.12f, 0.13f, 0.09f);
            p.Fill(Role.Ink, thumb.Grow(0.025f));
            p.Fill(Role.Flesh, thumb, 0.9f);
        });

        // Two bare footprints, one after the other: the sole with its arch, the heel, five toes.
        Def(Sym.Footprint, SymKind.Plain, p =>
        {
            void Foot(float x, float y, float s, float lum)
            {
                // s = 1: a right foot (the big toe on the left).
                var sole = E(x, y - 0.06f, 0.19f, 0.22f) | E(x + 0.05f * s, y + 0.18f, 0.12f, 0.22f) | E(x + 0.01f * s, y + 0.36f, 0.14f, 0.13f);
                sole -= E(x - 0.2f * s, y + 0.16f, 0.09f, 0.18f);
                p.Fill(Role.Body, sole, lum);
                float[] tx = { -0.13f, -0.01f, 0.08f, 0.15f, 0.2f }, ty = { -0.42f, -0.43f, -0.39f, -0.33f, -0.25f }, tr = { 0.085f, 0.06f, 0.055f, 0.05f, 0.045f };
                for (int i = 0; i < 5; i++) p.Fill(Role.Body, E(x + tx[i] * s, y + ty[i], tr[i], tr[i] * 1.2f), lum);
            }
            Foot(-0.36f, 0.42f, -1, 0.62f);
            Foot(0.32f, -0.4f, 1, 0.78f);
        });

        Def(Sym.Heart, SymKind.Plain, p =>
        {
            var body = E(0.02f, 0.25f, 0.55f, 0.62f).Turn(-0.45f, 0.02f, 0.25f);
            p.Fill(Role.Blood, A(0.08f, -0.42f, 0.28f, 0.17f, -Pi, 0), 0.5f);
            p.Fill(Role.Blood, L(-0.22f, -0.42f, -0.24f, -0.88f, 0.16f) | L(0.1f, -0.55f, 0.14f, -0.92f, 0.13f), 0.45f);
            p.Fill(Role.Blood, body);
            p.Fill(Role.Ink, Q(-0.1f, -0.15f, 0.25f, 0.2f, 0.05f, 0.75f, 0.04f, 0.02f));
        });

        Def(Sym.Skull, SymKind.Plain, p =>
        {
            p.Fill(Role.Bone, C(0, -0.22f, 0.6f) | B(0, 0.2f, 0.42f, 0.28f, 0.15f));
            p.Fill(Role.Bone, B(0, 0.6f, 0.3f, 0.15f, 0.08f), 0.7f);
            p.Fill(Role.Ink, C(-0.24f, -0.06f, 0.16f) | C(0.24f, -0.06f, 0.16f) | P(-0.07f, 0.3f, 0.07f, 0.3f, 0, 0.12f));
            for (int i = -2; i <= 2; i++) p.Fill(Role.Ink, L(i * 0.1f, 0.47f, i * 0.1f, 0.72f, 0.03f));
        });

        Def(Sym.Bone, SymKind.Long, p =>
        {
            p.Fill(Role.Bone, L(0, -0.7f, 0, 0.7f, 0.2f) | C(-0.13f, -0.78f, 0.15f) | C(0.13f, -0.78f, 0.15f) | C(-0.13f, 0.78f, 0.15f) | C(0.13f, 0.78f, 0.15f));
        });

        Def(Sym.Tooth, SymKind.Plain, p =>
        {
            p.Fill(Role.Bone, E(0, -0.3f, 0.5f, 0.42f) | T(-0.24f, -0.1f, -0.3f, 0.85f, 0.3f, 0.08f) | T(0.24f, -0.1f, 0.3f, 0.85f, 0.3f, 0.08f));
            p.Fill(Role.Ink, Q(-0.2f, -0.55f, 0, -0.4f, 0.2f, -0.55f, 0.03f, 0.03f));
        });

        Def(Sym.Mask, SymKind.Plain, p =>
        {
            p.Fill(Role.Body, E(0, 0, 0.6f, 0.82f));
            p.Fill(Role.Ink, E(-0.24f, -0.15f, 0.19f, 0.1f).Turn(0.2f, -0.24f, -0.15f) | E(0.24f, -0.15f, 0.19f, 0.1f).Turn(-0.2f, 0.24f, -0.15f));
            p.Fill(Role.Ink, E(0, 0.42f, 0.2f, 0.05f));
            p.Fill(Role.Body, L(-0.02f, -0.05f, -0.06f, 0.25f, 0.06f), 0.85f);
            p.Fill(Role.Cord, Q(-0.6f, -0.1f, -0.85f, 0.0f, -0.9f, 0.55f, 0.05f, 0.04f));
        });

        // ── Figures: thin, upright, the manner of a carving rather than a cartoon ──

        Def(Sym.Figure, SymKind.Plain, p =>
        {
            p.Fill(Role.Body, C(0, -0.72f, 0.16f));
            p.Fill(Role.Body, T(0, -0.5f, 0, 0.15f, 0.32f, 0.22f) | L(-0.06f, 0.12f, -0.18f, 0.92f, 0.17f) | L(0.06f, 0.12f, 0.18f, 0.92f, 0.17f)
                | L(-0.12f, -0.42f, -0.36f, 0.12f, 0.14f) | L(0.12f, -0.42f, 0.36f, 0.12f, 0.14f));
        });

        Def(Sym.Kneeler, SymKind.Plain, p =>
        {
            p.Fill(Role.Body, C(0.14f, -0.6f, 0.17f));
            p.Fill(Role.Body, T(0.08f, -0.4f, -0.05f, 0.28f, 0.28f, 0.24f) | Pa(0.2f, -0.05f, 0.28f, 0.32f, 0.72f, -0.42f, 0.78f)
                | Pa(0.15f, 0.1f, -0.32f, 0.38f, -0.42f, 0.42f, -0.62f));
        });

        Def(Sym.Runner, SymKind.Plain, p =>
        {
            p.Fill(Role.Body, C(0.28f, -0.68f, 0.15f));
            p.Fill(Role.Body, T(0.2f, -0.48f, 0, 0.08f, 0.28f, 0.2f) | Pa(0.15f, 0.14f, -0.38f, 0.45f, -0.12f, 0.6f, -0.32f)
                | Pa(0.15f, 0.1f, -0.38f, -0.2f, -0.12f, -0.38f, 0.12f) | Pa(0.19f, 0, 0.08f, 0.32f, 0.38f, 0.3f, 0.9f)
                | Pa(0.19f, 0, 0.08f, -0.3f, 0.42f, -0.68f, 0.3f));
        });

        Def(Sym.Leaper, SymKind.Plain, p =>
        {
            // Over a bar: the body laid out flat in the air, arms forward, legs trailing.
            p.Fill(Role.Body, C(0.62f, -0.35f, 0.16f));
            p.Fill(Role.Body, T(0.45f, -0.25f, -0.25f, -0.05f, 0.28f, 0.22f) | Pa(0.15f, 0.4f, -0.3f, 0.85f, -0.55f) | Pa(0.15f, 0.35f, -0.18f, 0.7f, -0.1f)
                | Pa(0.19f, -0.2f, -0.08f, -0.6f, 0.15f, -0.92f, 0.0f) | Pa(0.19f, -0.25f, 0.0f, -0.55f, 0.35f, -0.85f, 0.42f));
            p.Fill(Role.Wood, L(-0.95f, 0.75f, 0.95f, 0.75f, 0.09f) | L(-0.9f, 0.75f, -0.9f, 0.98f, 0.08f) | L(0.9f, 0.75f, 0.9f, 0.98f, 0.08f), 0.55f);
        });

        // A crowd: five people shoulder to shoulder, two nearer, three behind, each cut out from the next.
        Def(Sym.Crowd, SymKind.Plain, p =>
        {
            void Bust(float x, float y, float s, float l)
            {
                var b = C(x, y - 0.42f * s, 0.18f * s) | (E(x, y + 0.2f * s, 0.36f * s, 0.34f * s) & B(x, y + 0.26f * s, 0.4f * s, 0.28f * s))
                      | B(x, y - 0.18f * s, 0.07f * s, 0.08f * s);
                p.Fill(Role.Ink, b.Grow(0.04f));
                p.Fill(Role.Body, b, l);
            }
            Bust(-0.6f, -0.1f, 0.72f, 0.4f);
            Bust(0.6f, -0.1f, 0.72f, 0.42f);
            Bust(0.0f, -0.2f, 0.76f, 0.48f);
            Bust(-0.3f, 0.34f, 0.92f, 0.66f);
            Bust(0.32f, 0.36f, 0.9f, 0.74f);
        });

        Def(Sym.Pair, SymKind.Plain, p =>
        {
            // Two standing side by side, the near hands joined between them.
            foreach (float s in new[] { -1f, 1f })
            {
                float x = s * 0.36f;
                p.Fill(Role.Body, C(x, -0.68f, 0.16f) | T(x, -0.48f, x, 0.15f, 0.32f, 0.22f) | L(x - 0.05f, 0.12f, x - 0.14f, 0.92f, 0.16f)
                    | L(x + 0.05f, 0.12f, x + 0.14f, 0.92f, 0.16f) | L(x + s * 0.13f, -0.4f, x + s * 0.24f, 0.15f, 0.13f)
                    | Pa(0.13f, x - s * 0.12f, -0.4f, x - s * 0.3f, -0.05f, 0, -0.02f), s < 0 ? 0.6f : 0.75f);
            }
        });

        Def(Sym.Swimmer, SymKind.Plain, p =>
        {
            p.Fill(Role.Body, C(0.62f, -0.12f, 0.15f));
            p.Fill(Role.Body, T(0.45f, -0.05f, -0.45f, 0.08f, 0.24f, 0.16f) | L(-0.45f, 0.08f, -0.88f, 0.0f, 0.1f) | Q(0.32f, -0.05f, 0.15f, -0.6f, -0.3f, -0.35f, 0.11f, 0.09f));
            for (int i = 0; i < 2; i++)
            {
                float y = 0.2f + i * 0.28f;
                p.Fill(Role.Water, Pa(0.08f, -0.95f, y, -0.6f, y - 0.1f, -0.25f, y, 0.1f, y - 0.1f, 0.45f, y, 0.8f, y - 0.1f, 0.95f, y), 0.65f - i * 0.15f);
            }
        });

        // A swaddled babe: a round sleeping face in a hood, the body wrapped close and bound crosswise.
        Def(Sym.Babe, SymKind.Plain, p =>
        {
            var body = E(0, 0.28f, 0.44f, 0.66f);
            p.Fill(Role.Cloth, body, 0.62f);
            for (int i = 0; i < 3; i++)
            {
                float y = -0.05f + i * 0.3f;
                p.Fill(Role.Cord, (L(-0.42f, y, 0.42f, y + 0.24f, 0.05f) | L(0.42f, y, -0.42f, y + 0.24f, 0.05f)) & body, 0.78f);
            }
            p.Fill(Role.Cloth, C(0, -0.5f, 0.38f), 0.72f);
            p.Fill(Role.Flesh, C(0, -0.46f, 0.27f), 0.8f);
            p.Fill(Role.Ink, A(-0.1f, -0.5f, 0.06f, 0.025f, 0, Pi) | A(0.1f, -0.5f, 0.06f, 0.025f, 0, Pi) | A(0, -0.34f, 0.05f, 0.02f, 0, Pi));
            p.Fill(Role.Flesh, C(-0.14f, -0.4f, 0.05f) | C(0.14f, -0.4f, 0.05f), 0.92f);
        });

        // The figures of a history piece: somebody doing something, for the works and the iconographies
        // (Frames.Works*.cs, Frames.History.cs) more than for a sigil.

        // A robed figure standing in contrapposto, one hand raised: a saint, a ruler, a statue.
        Def(Sym.Draped, SymKind.Plain, p =>
        {
            var robe = P(-0.19f, -0.55f, 0.21f, -0.55f, 0.29f, -0.18f, 0.31f, 0.38f, 0.42f, 0.93f, -0.40f, 0.93f, -0.33f, 0.40f, -0.27f, -0.18f);
            var sleeveR = Pa(0.13f, 0.16f, -0.49f, 0.36f, -0.36f, 0.40f, -0.64f);
            var sleeveL = Pa(0.13f, -0.17f, -0.48f, -0.32f, -0.12f, -0.14f, 0.10f);
            p.Fill(Role.Cloth, robe | sleeveR | sleeveL);
            // The mantle across the body, from the left shoulder to the right hip, a shade darker.
            p.Fill(Role.Cloth, P(-0.21f, -0.52f, -0.04f, -0.53f, 0.31f, 0.24f, 0.31f, 0.44f, 0.12f, 0.36f), 0.42f);
            // The folds of the skirt.
            p.Fill(Role.Ink, Q(-0.16f, 0.36f, -0.20f, 0.66f, -0.24f, 0.91f, 0.035f, 0.05f) | Q(0.04f, 0.42f, 0.06f, 0.70f, 0.02f, 0.91f, 0.035f, 0.05f)
                           | Q(0.22f, 0.46f, 0.26f, 0.70f, 0.30f, 0.91f, 0.035f, 0.05f));
            p.Fill(Role.Flesh, C(0.02f, -0.73f, 0.135f) | B(0.02f, -0.58f, 0.055f, 0.05f) | C(0.41f, -0.70f, 0.065f) | C(-0.12f, 0.12f, 0.06f));
        });

        // A rider on a prancing horse, seen from the side, an arm raised: a victor, a founder, a statue in a square.
        Def(Sym.Rider, SymKind.Plain, p =>
        {
            var horse = E(-0.05f, 0.08f, 0.44f, 0.21f) | E(-0.38f, 0.08f, 0.17f, 0.21f) | E(0.27f, 0.03f, 0.17f, 0.21f)
                      | T(0.30f, -0.04f, 0.52f, -0.42f, 0.30f, 0.18f)
                      | T(0.50f, -0.47f, 0.80f, -0.25f, 0.20f, 0.12f)
                      | T(0.49f, -0.53f, 0.45f, -0.68f, 0.08f, 0.02f)
                      | Pa(0.10f, 0.22f, 0.20f, 0.42f, 0.36f, 0.60f, 0.24f)
                      | Pa(0.10f, 0.32f, 0.22f, 0.34f, 0.54f, 0.32f, 0.88f)
                      | Pa(0.11f, -0.40f, 0.22f, -0.46f, 0.54f, -0.48f, 0.88f)
                      | Pa(0.11f, -0.26f, 0.24f, -0.20f, 0.56f, -0.26f, 0.88f)
                      | Q(-0.53f, -0.02f, -0.80f, 0.14f, -0.70f, 0.56f, 0.12f, 0.05f);
            p.Fill(Role.Body, horse);
            p.Fill(Role.Body, T(0.36f, -0.20f, 0.50f, -0.50f, 0.08f, 0.05f), 0.4f);          // the mane
            p.Fill(Role.Cloth, P(-0.02f, -0.44f, -0.42f, -0.32f, -0.52f, 0.0f, -0.08f, -0.10f), 0.5f);   // the cloak behind
            var rider = T(-0.02f, -0.06f, 0.02f, -0.48f, 0.24f, 0.19f) | C(0.03f, -0.60f, 0.11f)
                      | Pa(0.10f, 0.0f, -0.06f, 0.16f, 0.14f, 0.10f, 0.40f)
                      | Pa(0.085f, 0.06f, -0.42f, 0.24f, -0.58f, 0.30f, -0.80f);
            p.Fill(Role.Body, rider, 0.82f);
            p.Fill(Role.Metal, L(0.30f, -0.80f, 0.37f, -1.0f, 0.05f));
            p.Fill(Role.Ink, C(0.66f, -0.38f, 0.025f));
        });

        // A bust in profile under a wreath, as on a coin or a medal: an emperor, a founder.
        Def(Sym.Laureate, SymKind.Plain, p =>
        {
            var head = E(-0.05f, -0.14f, 0.36f, 0.42f)
                     | P(0.10f, -0.53f, 0.27f, -0.38f, 0.32f, -0.22f, 0.33f, -0.12f, 0.47f, 0.03f, 0.34f, 0.08f, 0.36f, 0.14f,
                         0.32f, 0.17f, 0.35f, 0.22f, 0.30f, 0.33f, 0.12f, 0.40f, -0.05f, 0.36f, -0.05f, -0.2f)
                     | P(-0.20f, 0.18f, 0.16f, 0.30f, 0.14f, 0.60f, -0.28f, 0.60f);
            p.Fill(Role.Body, head);
            p.Fill(Role.Ink, L(0.22f, -0.12f, 0.29f, -0.11f, 0.03f) | L(0.20f, -0.20f, 0.31f, -0.19f, 0.03f) | L(0.30f, 0.17f, 0.35f, 0.17f, 0.025f));
            p.Fill(Role.Cloth, P(-0.52f, 0.86f, -0.30f, 0.52f, 0.22f, 0.52f, 0.44f, 0.86f));      // the cloak at the shoulder
            p.Fill(Role.Ink, Q(-0.20f, 0.56f, -0.10f, 0.70f, -0.22f, 0.84f, 0.025f, 0.02f) | Q(0.06f, 0.56f, 0.14f, 0.70f, 0.08f, 0.84f, 0.025f, 0.02f));
            Sd leaves = default;
            for (int i = 0; i < 10; i++)
            {
                float a = 2.85f + i * 0.27f, cx = -0.05f + MathF.Cos(a) * 0.37f, cy = -0.14f + MathF.Sin(a) * 0.43f;
                var leaf = E(0, 0, 0.11f, 0.045f).Turn(a + 1.9f).At(cx, cy);
                leaves = i == 0 ? leaf : leaves | leaf;
            }
            p.Fill(Role.Leaf, leaves, 0.8f);
            p.Fill(Role.Cloth, Q(-0.40f, 0.02f, -0.58f, 0.20f, -0.50f, 0.42f, 0.06f, 0.03f) | Q(-0.38f, 0.07f, -0.46f, 0.30f, -0.34f, 0.46f, 0.05f, 0.03f));
        });

        // A figure fallen on its back, a knee up, an arm flung out, sword and shield dropped: the dead of a battle.
        Def(Sym.Fallen, SymKind.Plain, p =>
        {
            p.Fill(Role.Wood, E(0.60f, -0.12f, 0.24f, 0.24f), 0.5f);
            p.Fill(Role.Metal, C(0.60f, -0.12f, 0.07f));
            var body = C(-0.74f, 0.36f, 0.15f)
                     | T(-0.60f, 0.40f, -0.05f, 0.44f, 0.31f, 0.26f)
                     | Pa(0.13f, -0.05f, 0.40f, 0.30f, 0.06f, 0.62f, 0.46f)
                     | Pa(0.13f, -0.05f, 0.50f, 0.40f, 0.56f, 0.86f, 0.58f)
                     | Pa(0.10f, -0.50f, 0.30f, -0.58f, -0.02f, -0.44f, -0.24f)
                     | Pa(0.10f, -0.40f, 0.48f, -0.10f, 0.64f);
            p.Fill(Role.Body, body);
            p.Fill(Role.Metal, L(-0.34f, -0.42f, 0.36f, -0.24f, 0.06f) | L(-0.22f, -0.52f, -0.26f, -0.30f, 0.05f));
        });

    }
}
