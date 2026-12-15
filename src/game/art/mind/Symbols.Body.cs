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

        Def(Sym.Nose, SymKind.Plain, p =>
        {
            // A face in profile, turned right, the nose foremost: what smells is a person.
            p.Fill(Role.Flesh, P(-0.75f, -0.95f, 0.02f, -0.95f, 0.12f, -0.62f, 0.08f, -0.38f, 0.48f, 0.08f, 0.44f, 0.18f, 0.14f, 0.22f,
                0.22f, 0.36f, 0.12f, 0.44f, 0.2f, 0.56f, 0.1f, 0.72f, -0.08f, 0.95f, -0.75f, 0.95f));
            p.Fill(Role.Ink, E(0.26f, 0.13f, 0.09f, 0.05f) | E(-0.08f, -0.42f, 0.1f, 0.04f) | L(0.12f, 0.44f, -0.05f, 0.44f, 0.04f));
            for (int i = 0; i < 3; i++)
                p.Fill(Role.Bone, Q(0.95f, -0.35f + i * 0.2f, 0.75f, -0.15f + i * 0.2f, 0.58f, 0.0f + i * 0.08f, 0.07f, 0.03f), 0.7f - i * 0.1f);
        });

        Def(Sym.Lips, SymKind.Plain, p =>
        {
            var upper = (E(-0.27f, -0.05f, 0.52f, 0.24f) | E(0.27f, -0.05f, 0.52f, 0.24f)) & B(0, -0.17f, 0.82f, 0.2f);
            var lower = E(0, 0.08f, 0.7f, 0.3f) & B(0, 0.22f, 0.82f, 0.2f);
            p.Fill(Role.Body, upper, 0.62f);
            p.Fill(Role.Body, lower, 0.72f);
            p.Fill(Role.Ink, Q(-0.8f, 0.0f, 0, 0.1f, 0.8f, 0.0f, 0.05f, 0.05f));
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

        Def(Sym.Fist, SymKind.Plain, p =>
        {
            // Clenched, seen from the front: the four curled fingers in rows, the thumb across them.
            for (int i = 0; i < 4; i++)
            {
                float y = -0.5f + i * 0.24f, w = 0.42f - MathF.Abs(i - 1.2f) * 0.05f;
                p.Fill(Role.Flesh, L(-w, y, w * 0.8f, y, 0.25f), 0.72f - i * 0.04f);
                p.Fill(Role.Ink, L(-w + 0.05f, y + 0.125f, w * 0.75f, y + 0.125f, 0.035f));
            }
            p.Fill(Role.Flesh, Q(-0.55f, 0.35f, -0.62f, -0.15f, 0.1f, -0.1f, 0.22f, 0.17f), 0.85f);
            p.Fill(Role.Flesh, B(-0.05f, 0.62f, 0.38f, 0.3f, 0.1f), 0.6f);
        });

        Def(Sym.Praying, SymKind.Plain, p =>
        {
            var hands = P(-0.32f, 0.85f, 0.32f, 0.85f, 0.3f, -0.15f, 0.12f, -0.8f, 0, -0.92f, -0.12f, -0.8f, -0.3f, -0.15f);
            p.Fill(Role.Flesh, hands);
            p.Fill(Role.Ink, L(0, -0.82f, 0, 0.6f, 0.03f));
            p.Fill(Role.Flesh, Q(-0.05f, 0.2f, -0.3f, 0.05f, -0.15f, -0.25f, 0.12f, 0.08f), 0.8f);
            p.Fill(Role.Cloth, B(0, 0.95f, 0.36f, 0.12f, 0.04f));
        });

        Def(Sym.Footprint, SymKind.Plain, p =>
        {
            void Foot(float x, float y, float s)
            {
                p.Fill(Role.Body, E(x, y + 0.12f, 0.25f, 0.42f).Turn(0.15f * s, x, y) | E(x + 0.02f * s, y + 0.5f, 0.19f, 0.17f));
                for (int i = 0; i < 5; i++)
                    p.Fill(Role.Body, C(x - 0.2f * s + i * 0.1f * s, y - 0.38f + MathF.Abs(i - 1.2f) * 0.05f, 0.08f - i * 0.008f));
            }
            Foot(-0.32f, -0.3f, 1);
            Foot(0.32f, 0.38f, -1);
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

        Def(Sym.Crowd, SymKind.Plain, p =>
        {
            foreach (var (x, y, l) in new[] { (-0.55f, 0.0f, 0.42f), (0.55f, 0.0f, 0.42f), (-0.28f, 0.12f, 0.55f), (0.28f, 0.12f, 0.55f), (0f, 0.22f, 0.75f) })
                p.Fill(Role.Body, C(x, y - 0.35f, 0.17f) | (E(x, y + 0.42f, 0.3f, 0.45f) & B(x, y + 0.38f, 0.32f, 0.35f)), l);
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

        Def(Sym.Babe, SymKind.Plain, p =>
        {
            p.Fill(Role.Cloth, E(0, 0.18f, 0.42f, 0.66f));
            p.Fill(Role.Flesh, C(0, -0.5f, 0.24f));
            for (int i = 0; i < 3; i++) p.Fill(Role.Ink, Q(-0.38f, 0.05f + i * 0.28f, 0, 0.18f + i * 0.28f, 0.38f, -0.05f + i * 0.28f, 0.04f, 0.04f));
            p.Fill(Role.Cloth, A(0, -0.48f, 0.3f, 0.1f, -Pi * 1.05f, Pi * 0.05f), 0.7f);
        });
    }
}
