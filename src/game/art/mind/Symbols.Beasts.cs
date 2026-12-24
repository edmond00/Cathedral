#nullable disable
namespace Cathedral.Game.MindArt;

public static partial class Symbols
{
    static void Beasts()
    {
        Def(Sym.Bird, SymKind.Sky, p =>
        {
            p.Fill(Role.Feather, P(-0.38f, 0.12f, -0.92f, -0.05f, -0.85f, 0.32f), 0.5f);
            p.Fill(Role.Feather, E(0, 0.1f, 0.45f, 0.2f).Turn(-0.15f), 0.62f);
            p.Fill(Role.Feather, C(0.45f, -0.06f, 0.16f), 0.62f);
            p.Fill(Role.Gold, P(0.57f, -0.11f, 0.86f, -0.01f, 0.57f, 0.03f), 0.75f);
            p.Fill(Role.Feather, P(-0.2f, 0.02f, 0.25f, 0.0f, 0.0f, -0.45f, -0.25f, -0.92f, -0.55f, -0.62f), 0.8f);
            p.Fill(Role.Ink, C(0.49f, -0.1f, 0.035f));
        });

        Def(Sym.Owl, SymKind.Plain, p =>
        {
            p.Fill(Role.Feather, E(0, 0.2f, 0.55f, 0.72f) | P(-0.5f, -0.25f, -0.42f, -0.82f, -0.18f, -0.45f) | P(0.5f, -0.25f, 0.42f, -0.82f, 0.18f, -0.45f), 0.55f);
            p.Fill(Role.Bone, C(-0.22f, -0.22f, 0.23f) | C(0.22f, -0.22f, 0.23f), 0.75f);
            p.Fill(Role.Gold, C(-0.22f, -0.22f, 0.12f) | C(0.22f, -0.22f, 0.12f), 0.85f);
            p.Fill(Role.Ink, C(-0.22f, -0.22f, 0.06f) | C(0.22f, -0.22f, 0.06f));
            p.Fill(Role.Gold, P(-0.06f, -0.08f, 0.06f, -0.08f, 0, 0.08f), 0.6f);
            for (int r = 0; r < 3; r++)
                for (int i = -1; i <= 1; i++)
                    p.Fill(Role.Ink, Pa(0.03f, i * 0.2f - 0.07f, 0.2f + r * 0.18f, i * 0.2f, 0.26f + r * 0.18f, i * 0.2f + 0.07f, 0.2f + r * 0.18f));
            p.Fill(Role.Gold, L(-0.15f, 0.9f, -0.15f, 0.98f, 0.06f) | L(0.15f, 0.9f, 0.15f, 0.98f, 0.06f), 0.6f);
        });

        Def(Sym.Hen, SymKind.Plain, p =>
        {
            p.Fill(Role.Feather, P(-0.5f, 0.05f, -0.85f, -0.55f, -0.55f, -0.35f, -0.35f, -0.05f), 0.5f);
            p.Fill(Role.Feather, E(-0.05f, 0.2f, 0.6f, 0.42f), 0.65f);
            p.Fill(Role.Feather, C(0.45f, -0.35f, 0.2f) | L(0.25f, 0.0f, 0.42f, -0.3f, 0.25f), 0.7f);
            p.Fill(Role.Blood, C(0.38f, -0.58f, 0.07f) | C(0.48f, -0.6f, 0.07f) | C(0.56f, -0.55f, 0.06f) | E(0.55f, -0.18f, 0.05f, 0.08f), 0.6f);
            p.Fill(Role.Gold, P(0.62f, -0.4f, 0.8f, -0.33f, 0.62f, -0.28f), 0.75f);
            p.Fill(Role.Ink, C(0.5f, -0.4f, 0.035f));
            p.Fill(Role.Feather, E(-0.1f, 0.15f, 0.32f, 0.18f).Turn(0.2f), 0.45f);
            p.Fill(Role.Gold, Pa(0.05f, -0.1f, 0.55f, -0.12f, 0.9f, -0.02f, 0.92f) | Pa(0.05f, 0.12f, 0.55f, 0.12f, 0.9f, 0.22f, 0.92f), 0.6f);
        });

        Def(Sym.Feather, SymKind.Plain, p =>
        {
            var shape = (E(0, -0.1f, 0.3f, 0.85f) | E(0.02f, 0.3f, 0.25f, 0.45f)).Turn(0.35f);
            p.Fill(Role.Feather, shape, 0.7f);
            p.Fill(Role.Ink, L(0.05f, -0.45f, -0.12f, 0.2f, 0.02f) | L(0.15f, -0.2f, -0.18f, -0.25f, 0.02f), 0.2f);
            p.Fill(Role.Bone, Q(0.32f, -0.88f, 0.1f, 0.0f, -0.38f, 0.95f, 0.05f, 0.06f), 0.85f);
        });

        Def(Sym.Fish, SymKind.Plain, p =>
        {
            p.Fill(Role.Body, P(0.5f, 0, 0.95f, -0.38f, 0.88f, 0, 0.95f, 0.38f), 0.5f);
            p.Fill(Role.Body, P(-0.05f, -0.2f, 0.2f, -0.45f, 0.35f, -0.18f) | P(0.0f, 0.2f, 0.18f, 0.4f, 0.28f, 0.16f), 0.45f);
            p.Fill(Role.Body, C(0, 0.55f, 0.82f) & C(0, -0.55f, 0.82f) & B(-0.05f, 0, 0.7f, 0.4f) | E(-0.45f, 0, 0.32f, 0.24f), 0.7f);
            p.Fill(Role.Ink, C(-0.55f, -0.04f, 0.05f) | A(-0.35f, 0, 0.18f, 0.03f, -Pi * 0.4f, Pi * 0.4f));
            for (int i = 0; i < 3; i++) p.Fill(Role.Ink, A(-0.12f + i * 0.18f, 0, 0.14f, 0.025f, -Pi * 0.35f, Pi * 0.35f), 0.15f);
        });

        // A hound at full stretch, running to the right: the deep chest and the tucked waist, the long
        // head with its ear hanging, the forelegs reaching and the hind legs thrown back, the tail
        // streaming. The whole running body says hound where a head alone read as a boot.
        Def(Sym.Hound, SymKind.Plain, p =>
        {
            var far = T(0.34f, 0.1f, 0.62f, 0.4f, 0.14f, 0.09f) | T(0.62f, 0.4f, 0.9f, 0.36f, 0.09f, 0.07f)
                    | T(-0.5f, 0.04f, -0.72f, 0.36f, 0.16f, 0.09f) | T(-0.72f, 0.36f, -0.97f, 0.46f, 0.09f, 0.07f);
            p.Fill(Role.Ink, far.Grow(0.03f));
            p.Fill(Role.Fur, far, 0.32f);
            var body = E(0.22f, 0.0f, 0.32f, 0.31f) | E(-0.18f, -0.05f, 0.34f, 0.2f) | E(-0.46f, -0.02f, 0.23f, 0.25f)
                     | T(0.3f, -0.08f, 0.56f, -0.42f, 0.26f, 0.16f);
            var head = E(0.6f, -0.46f, 0.17f, 0.13f) | T(0.62f, -0.46f, 0.97f, -0.36f, 0.12f, 0.065f);
            var near = T(0.18f, 0.12f, 0.44f, 0.52f, 0.18f, 0.1f) | T(0.44f, 0.52f, 0.76f, 0.6f, 0.1f, 0.075f)
                     | T(-0.38f, 0.08f, -0.52f, 0.46f, 0.2f, 0.1f) | T(-0.52f, 0.46f, -0.84f, 0.7f, 0.1f, 0.075f);
            var tail = Q(-0.62f, -0.12f, -0.86f, -0.14f, -0.96f, -0.5f, 0.09f, 0.03f);
            var all = body | head | near | tail;
            p.Fill(Role.Ink, all.Grow(0.035f));
            p.Fill(Role.Fur, all, 0.64f);
            p.Fill(Role.Fur, E(-0.12f, -0.14f, 0.3f, 0.09f) & body, 0.42f);
            var ear = E(0.53f, -0.4f, 0.065f, 0.14f).Turn(0.45f, 0.53f, -0.4f);
            p.Fill(Role.Ink, ear.Grow(0.025f));
            p.Fill(Role.Fur, ear, 0.34f);
            p.Fill(Role.Hide, L(0.38f, -0.42f, 0.6f, -0.25f, 0.05f) & body.Grow(0.02f), 0.5f);
            p.Fill(Role.Ink, C(0.68f, -0.5f, 0.03f) | C(0.96f, -0.37f, 0.035f) | L(0.76f, -0.33f, 0.93f, -0.32f, 0.015f));
        });

        Def(Sym.Cat, SymKind.Plain, p =>
        {
            var head = E(0, 0.15f, 0.62f, 0.55f) | P(-0.58f, 0.0f, -0.48f, -0.82f, -0.12f, -0.32f) | P(0.58f, 0.0f, 0.48f, -0.82f, 0.12f, -0.32f);
            p.Fill(Role.Fur, head);
            p.Fill(Role.Gold, E(-0.24f, 0.05f, 0.14f, 0.1f) | E(0.24f, 0.05f, 0.14f, 0.1f), 0.8f);
            p.Fill(Role.Ink, E(-0.24f, 0.05f, 0.03f, 0.09f) | E(0.24f, 0.05f, 0.03f, 0.09f) | P(-0.07f, 0.3f, 0.07f, 0.3f, 0, 0.38f));
            p.Fill(Role.Ink, Pa(0.025f, 0, 0.38f, 0, 0.45f, -0.1f, 0.52f) | Pa(0.025f, 0, 0.45f, 0.1f, 0.52f));
            foreach (float s in new[] { -1f, 1f })
                for (int i = 0; i < 3; i++)
                    p.Fill(Role.Bone, L(s * 0.15f, 0.42f + i * 0.04f, s * 0.92f, 0.3f + i * 0.14f, 0.02f), 0.7f);
        });

        Def(Sym.Horse, SymKind.Plain, p =>
        {
            var neck = P(-0.6f, -0.5f, -0.1f, -0.72f, 0.15f, 0.95f, -0.8f, 0.95f);
            var head = E(0.18f, -0.18f, 0.24f, 0.62f).Turn(-0.85f, 0.18f, -0.18f) | C(0.62f, 0.25f, 0.2f);
            p.Fill(Role.Fur, neck | head);
            p.Fill(Role.Fur, P(-0.18f, -0.62f, -0.12f, -0.98f, 0.04f, -0.62f), 0.45f);
            p.Fill(Role.Ink, Pa(0.12f, -0.15f, -0.65f, -0.5f, -0.45f, -0.7f, 0.0f, -0.82f, 0.5f), 0.1f);
            p.Fill(Role.Ink, C(0.02f, -0.35f, 0.05f) | E(0.72f, 0.28f, 0.05f, 0.07f) | L(0.75f, 0.42f, 0.45f, 0.42f, 0.03f));
        });

        Def(Sym.Ox, SymKind.Plain, p =>
        {
            p.Fill(Role.Bone, Q(-0.38f, -0.35f, -0.95f, -0.42f, -0.82f, -0.95f, 0.15f, 0.03f) | Q(0.38f, -0.35f, 0.95f, -0.42f, 0.82f, -0.95f, 0.15f, 0.03f), 0.8f);
            p.Fill(Role.Fur, E(-0.62f, -0.15f, 0.22f, 0.09f).Turn(0.3f, -0.62f, -0.15f) | E(0.62f, -0.15f, 0.22f, 0.09f).Turn(-0.3f, 0.62f, -0.15f), 0.45f);
            p.Fill(Role.Fur, E(0, 0.12f, 0.4f, 0.65f) | B(0, -0.3f, 0.46f, 0.2f, 0.12f));
            p.Fill(Role.Fur, E(0, 0.62f, 0.32f, 0.22f), 0.75f);
            p.Fill(Role.Ink, C(-0.12f, 0.62f, 0.05f) | C(0.12f, 0.62f, 0.05f) | C(-0.22f, -0.12f, 0.05f) | C(0.22f, -0.12f, 0.05f));
        });

        // A ram standing in profile, facing right: a cloud of fleece on thin dark legs, the long dark
        // face, and the horn curling round the side of the head. Seen from the front the horns and the
        // face read as a mask.
        Def(Sym.Ram, SymKind.Plain, p =>
        {
            var far = B(-0.36f, 0.6f, 0.05f, 0.24f) | B(0.26f, 0.6f, 0.05f, 0.24f);
            p.Fill(Role.Ink, far.Grow(0.03f));
            p.Fill(Role.Fur, far, 0.2f);
            var near = B(-0.52f, 0.64f, 0.055f, 0.26f) | B(0.1f, 0.64f, 0.055f, 0.26f);
            Sd fleece = E(-0.2f, 0.08f, 0.6f, 0.34f) | E(0.32f, -0.04f, 0.2f, 0.22f);
            for (int i = 0; i < 16; i++)
            {
                float a = i * Pi * 2 / 16;
                fleece = fleece | C(-0.2f + MathF.Cos(a) * 0.58f, 0.08f + MathF.Sin(a) * 0.32f, 0.1f);
            }
            fleece = fleece | C(-0.84f, -0.06f, 0.09f);
            p.Fill(Role.Ink, (fleece | near).Grow(0.035f));
            p.Fill(Role.Fur, near, 0.28f);
            p.Fill(Role.Fur, fleece, 0.82f);
            for (int i = 0; i < 11; i++)
            {
                float x = -0.66f + (i % 4) * 0.3f + (i / 4 % 2) * 0.15f, y = -0.12f + (i / 4) * 0.17f;
                p.Fill(Role.Ink, A(x, y, 0.06f, 0.018f, Pi * 0.1f, Pi * 1.3f), 0.2f);
            }
            var head = E(0.6f, -0.14f, 0.15f, 0.12f) | T(0.62f, -0.12f, 0.88f, 0.18f, 0.12f, 0.07f);
            p.Fill(Role.Ink, head.Grow(0.035f));
            p.Fill(Role.Fur, head, 0.4f);
            for (int i = 0; i < 26; i++)
            {
                // The horn: up from the crown, back, down round the cheek and forward, curling in.
                float t0 = i / 26f, t1 = (i + 1) / 26f;
                float a0 = -Pi * 0.5f - t0 * Pi * 1.75f, a1 = -Pi * 0.5f - t1 * Pi * 1.75f, r0 = 0.3f - 0.19f * t0, r1 = 0.3f - 0.19f * t1;
                float x0 = 0.5f + MathF.Cos(a0) * r0, y0 = -0.06f + MathF.Sin(a0) * r0, x1 = 0.5f + MathF.Cos(a1) * r1, y1 = -0.06f + MathF.Sin(a1) * r1;
                float w = 0.17f - 0.1f * t0;
                p.Fill(Role.Ink, L(x0, y0, x1, y1, w + 0.03f));
            }
            for (int i = 0; i < 26; i++)
            {
                float t0 = i / 26f, t1 = (i + 1) / 26f;
                float a0 = -Pi * 0.5f - t0 * Pi * 1.75f, a1 = -Pi * 0.5f - t1 * Pi * 1.75f, r0 = 0.3f - 0.19f * t0, r1 = 0.3f - 0.19f * t1;
                float x0 = 0.5f + MathF.Cos(a0) * r0, y0 = -0.06f + MathF.Sin(a0) * r0, x1 = 0.5f + MathF.Cos(a1) * r1, y1 = -0.06f + MathF.Sin(a1) * r1;
                float w = 0.17f - 0.1f * t0;
                p.Fill(Role.Bone, L(x0, y0, x1, y1, w), 0.82f - 0.25f * t0, 0.04f);
                if (i % 3 == 1) p.Fill(Role.Ink, L(x0 + (y1 - y0) * 1.2f, y0 - (x1 - x0) * 1.2f, x0 - (y1 - y0) * 1.2f, y0 + (x1 - x0) * 1.2f, 0.014f));
            }
            p.Fill(Role.Ink, C(0.74f, -0.02f, 0.03f) | C(0.86f, 0.16f, 0.025f));
        });

        Def(Sym.Pig, SymKind.Plain, p =>
        {
            p.Fill(Role.Flesh, E(-0.05f, 0.15f, 0.72f, 0.45f) | B(0.72f, 0.12f, 0.12f, 0.16f, 0.06f) | B(-0.45f, 0.62f, 0.09f, 0.18f, 0.04f) | B(0.35f, 0.62f, 0.09f, 0.18f, 0.04f));
            p.Fill(Role.Flesh, P(0.35f, -0.18f, 0.48f, -0.5f, 0.6f, -0.12f), 0.5f);
            p.Fill(Role.Ink, C(0.5f, 0.0f, 0.04f) | C(0.8f, 0.08f, 0.03f) | C(0.8f, 0.18f, 0.03f));
            p.Fill(Role.Flesh, A(-0.85f, 0.0f, 0.12f, 0.05f, -Pi * 0.2f, Pi * 1.4f), 0.6f);
        });

        Def(Sym.Bee, SymKind.Plain, p =>
        {
            p.Fill(Role.Glass, E(-0.38f, -0.35f, 0.36f, 0.17f).Turn(0.45f, -0.38f, -0.35f) | E(0.38f, -0.35f, 0.36f, 0.17f).Turn(-0.45f, 0.38f, -0.35f), 0.7f);
            p.Fill(Role.Ink, Pa(0.03f, -0.22f, -0.1f, -0.45f, 0.1f, -0.5f, 0.4f) | Pa(0.03f, 0.22f, -0.1f, 0.45f, 0.1f, 0.5f, 0.4f));
            p.Fill(Role.Gold, E(0, 0.35f, 0.27f, 0.45f), 0.75f);
            for (int i = 0; i < 3; i++) p.Fill(Role.Ink, B(0, 0.18f + i * 0.2f, 0.3f, 0.04f) & E(0, 0.35f, 0.27f, 0.45f));
            p.Fill(Role.Ink, C(0, -0.22f, 0.17f) | C(0, -0.52f, 0.13f));
            p.Fill(Role.Ink, Q(-0.05f, -0.62f, -0.15f, -0.9f, -0.3f, -0.92f, 0.025f, 0.02f) | Q(0.05f, -0.62f, 0.15f, -0.9f, 0.3f, -0.92f, 0.025f, 0.02f));
        });

        Def(Sym.Hive, SymKind.Plain, p =>
        {
            var skep = E(0, 0.2f, 0.65f, 0.78f) & B(0, 0.08f, 0.7f, 0.65f);
            p.Fill(Role.Wood, skep, 0.62f);
            for (int i = 0; i < 5; i++)
            {
                float y = -0.35f + i * 0.22f;
                p.Fill(Role.Ink, Q(-0.7f, y + 0.08f, 0, y + 0.16f, 0.7f, y + 0.08f, 0.03f, 0.03f) & skep);
            }
            p.Fill(Role.Ink, E(0, 0.62f, 0.13f, 0.1f));
            p.Fill(Role.Wood, B(0, 0.8f, 0.82f, 0.08f), 0.4f);
            foreach (var (x, y) in new[] { (0.55f, -0.6f), (0.75f, -0.3f), (-0.65f, -0.5f) })
                p.Fill(Role.Gold, E(x, y, 0.06f, 0.04f), 0.8f);
        });

        // A rat in profile, running to the right: the long low body, the pointed head with its round
        // ear and bead of an eye, the whiskers, small pink feet and the bare tail in a long curve.
        // A body with a snout alone read as a blob.
        Def(Sym.Rat, SymKind.Plain, p =>
        {
            var tail = Q(-0.6f, 0.38f, -0.98f, 0.5f, -0.86f, 0.9f, 0.1f, 0.03f) | Q(-0.86f, 0.9f, -0.72f, 1.0f, -0.42f, 0.94f, 0.03f, 0.02f);
            p.Fill(Role.Ink, tail.Grow(0.025f));
            p.Fill(Role.Flesh, tail, 0.5f);
            var feet = E(-0.42f, 0.56f, 0.1f, 0.05f) | E(0.28f, 0.56f, 0.08f, 0.04f) | L(-0.38f, 0.38f, -0.42f, 0.54f, 0.07f) | L(0.26f, 0.38f, 0.28f, 0.54f, 0.06f);
            p.Fill(Role.Ink, feet.Grow(0.025f));
            p.Fill(Role.Flesh, feet, 0.55f);
            var body = E(-0.18f, 0.2f, 0.52f, 0.3f) | E(-0.44f, 0.24f, 0.28f, 0.3f)
                     | P(0.18f, -0.02f, 0.48f, 0.04f, 0.9f, 0.27f, 0.86f, 0.33f, 0.5f, 0.42f, 0.22f, 0.44f);
            p.Fill(Role.Ink, body.Grow(0.04f));
            p.Fill(Role.Fur, body, 0.6f);
            p.Fill(Role.Fur, E(-0.2f, 0.36f, 0.4f, 0.12f) & body, 0.4f);
            var ear = C(0.32f, -0.08f, 0.14f);
            p.Fill(Role.Ink, ear.Grow(0.03f));
            p.Fill(Role.Fur, ear, 0.62f);
            p.Fill(Role.Flesh, C(0.33f, -0.07f, 0.08f), 0.5f);
            p.Fill(Role.Ink, C(0.55f, 0.12f, 0.045f) | C(0.88f, 0.3f, 0.04f));
            p.Fill(Role.Bone, L(0.78f, 0.3f, 0.98f, 0.18f, 0.018f) | L(0.78f, 0.32f, 1f, 0.3f, 0.018f) | L(0.78f, 0.34f, 0.97f, 0.43f, 0.018f), 0.7f);
        });

        // A snake coiled and rearing to strike: two coils on the ground, the neck rising high in a curve,
        // the broad wedge of the head with its eye, the forked tongue out, a chain of diamonds down its
        // back. A plain S read as a letter.
        Def(Sym.Snake, SymKind.Plain, p =>
        {
            // Four runs of body, each outlined and filled whole: from the tail round the back of the
            // lower coil, its front, the upper coil, then the neck. What comes later lies over what
            // came before; outlined segment by segment, each outline buried the segment before it.
            var runs = new List<List<(float x, float y, float w)>>();
            void Loop(float cx, float cy, float rx, float ry, float a0, float a1, float w0, float w1, int n)
            {
                var run = new List<(float x, float y, float w)>();
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n, a = a0 + (a1 - a0) * t;
                    run.Add((cx + MathF.Cos(a) * rx, cy + MathF.Sin(a) * ry, w0 + (w1 - w0) * t));
                }
                runs.Add(run);
            }
            Loop(-0.08f, 0.72f, 0.56f, 0.18f, Pi * 0.12f, -Pi * 1.12f, 0.04f, 0.18f, 22);
            Loop(-0.08f, 0.72f, 0.56f, 0.18f, Pi * 0.88f, Pi * 0.2f, 0.18f, 0.19f, 16);
            Loop(-0.1f, 0.54f, 0.42f, 0.14f, Pi * 0.1f, -Pi * 1.0f, 0.19f, 0.18f, 18);
            Loop(-0.1f, 0.54f, 0.42f, 0.14f, Pi * 1.0f, Pi * 0.35f, 0.18f, 0.17f, 12);
            var neck = new[] { (0.1f, 0.62f), (0.34f, 0.38f), (0.34f, 0.06f), (0.1f, -0.2f), (-0.12f, -0.42f), (-0.08f, -0.62f) };
            var rise = new List<(float x, float y, float w)> { (neck[0].Item1, neck[0].Item2, 0.17f) };
            for (int i = 1; i < neck.Length; i++)
                for (int j = 1; j <= 4; j++)
                {
                    float t = j / 4f;
                    rise.Add((neck[i - 1].Item1 + (neck[i].Item1 - neck[i - 1].Item1) * t, neck[i - 1].Item2 + (neck[i].Item2 - neck[i - 1].Item2) * t, 0.17f - 0.04f * (i - 1 + t) / (neck.Length - 1)));
                }
            runs.Add(rise);
            foreach (var run in runs)
            {
                Sd body = T(run[0].x, run[0].y, run[1].x, run[1].y, run[0].w, run[1].w);
                for (int i = 2; i < run.Count; i++) body = body | T(run[i - 1].x, run[i - 1].y, run[i].x, run[i].y, run[i - 1].w, run[i].w);
                p.Fill(Role.Ink, body.Grow(0.035f));
                p.Fill(Role.Body, body, 0.84f, 0.07f);
                for (int i = 3; i < run.Count; i += 4)
                {
                    var (x0, y0, _) = run[i - 1]; var (x1, y1, w1) = run[i];
                    if (w1 < 0.1f) continue;
                    float dx = x1 - x0, dy = y1 - y0, dl = MathF.Sqrt(dx * dx + dy * dy) + 1e-6f;
                    dx /= dl; dy /= dl;
                    float sz = w1 * 0.55f;
                    p.Fill(Role.Accent, P(x1 - dx * sz, y1 - dy * sz, x1 - dy * sz * 0.6f, y1 + dx * sz * 0.6f, x1 + dx * sz, y1 + dy * sz, x1 + dy * sz * 0.6f, y1 - dx * sz * 0.6f), 0.42f, 0.02f);
                }
            }
            var head = P(-0.26f, -0.6f, -0.12f, -0.82f, 0.22f, -0.88f, 0.5f, -0.76f, 0.58f, -0.66f, 0.32f, -0.54f, -0.02f, -0.5f);
            p.Fill(Role.Ink, head.Grow(0.04f));
            p.Fill(Role.Body, head, 0.9f, 0.1f);
            p.Fill(Role.Blood, Pa(0.03f, 0.58f, -0.68f, 0.76f, -0.7f, 0.88f, -0.8f) | Pa(0.03f, 0.76f, -0.7f, 0.9f, -0.64f), 0.6f);
            p.Fill(Role.Gold, E(0.16f, -0.72f, 0.075f, 0.06f), 0.88f);
            p.Fill(Role.Ink, E(0.16f, -0.72f, 0.02f, 0.05f) | C(0.48f, -0.7f, 0.02f) | Q(0.0f, -0.62f, 0.3f, -0.58f, 0.56f, -0.66f, 0.014f, 0.012f));
        });

        Def(Sym.Paw, SymKind.Plain, p =>
        {
            p.Fill(Role.Body, E(0, 0.35f, 0.42f, 0.34f) | E(-0.28f, 0.55f, 0.18f, 0.12f) | E(0.28f, 0.55f, 0.18f, 0.12f));
            foreach (var (x, y) in new[] { (-0.55f, -0.08f), (-0.2f, -0.38f), (0.2f, -0.38f), (0.55f, -0.08f) })
            {
                p.Fill(Role.Body, E(x, y, 0.16f, 0.21f));
                p.Fill(Role.Bone, T(x, y - 0.18f, x * 1.15f, y - 0.45f, 0.08f, 0.01f), 0.7f);
            }
        });

        // A bear's forepaw raking down: the shaggy forearm coming in from above, the broad paw, and
        // four long claws out of it, thick at the root and hooked to a point, raking side by side
        // with a gap between each. Straight claws under a pad read as a comb or a jellyfish, claws
        // bunched together as one white hook, and a bird's foot as a stick figure.
        Def(Sym.Claw, SymKind.Plain, p =>
        {
            var arm = T(-0.95f, -0.95f, -0.42f, -0.36f, 0.5f, 0.5f);
            var paw = E(-0.3f, -0.2f, 0.4f, 0.3f).Turn(0.75f, -0.3f, -0.2f);
            p.Fill(Role.Ink, (arm | paw).Grow(0.04f));
            p.Fill(Role.Fur, arm | paw, 0.4f);
            Sd strokes = default;
            for (int i = 0; i < 6; i++)
            {
                float t = i / 6f, x = -0.9f + t * 0.4f, y = -0.95f + t * 0.5f;
                var st = L(x - 0.12f, y + 0.02f, x + 0.12f, y - 0.06f, 0.025f);
                strokes = i == 0 ? st : strokes | st;
            }
            p.Fill(Role.Ink, strokes & arm.Grow(-0.05f), 0.12f);
            Sd claws = default, toes = default;
            for (int i = 0; i < 4; i++)
            {
                float bx = -0.12f + 0.14f * i, by = -0.56f + 0.3f * i;
                var toe = C(bx, by, 0.13f);
                var claw = Q(bx, by, bx + 0.48f, by - 0.02f, bx + 0.56f, by + 0.44f, 0.24f, 0.0f);
                toes = i == 0 ? toe : toes | toe;
                claws = i == 0 ? claw : claws | claw;
            }
            p.Fill(Role.Ink, claws.Grow(0.04f));
            p.Fill(Role.Bone, claws, 0.88f, 0.06f);
            p.Fill(Role.Ink, toes.Grow(0.03f));
            p.Fill(Role.Fur, toes, 0.55f);
        });

        // A horn as it grows on the beast, torn from it: thick and hollow at its root, faintly ringed
        // with growth, curving up and round to a dark sharp point. A thin crescent read as a moon, and
        // ringed in dark bands from end to end as a grub.
        Def(Sym.Horn, SymKind.Plain, p =>
        {
            float Bx(float t) => (1 - t) * (1 - t) * -0.42f + 2 * (1 - t) * t * -0.98f + t * t * 0.62f;
            float By(float t) => (1 - t) * (1 - t) * 0.8f + 2 * (1 - t) * t * -0.66f + t * t * -0.72f;
            var horn = Q(-0.42f, 0.8f, -0.98f, -0.66f, 0.62f, -0.72f, 0.66f, 0.01f, 18);
            p.Fill(Role.Ink, horn.Grow(0.045f));
            p.Fill(Role.Bone, horn, 0.82f);
            p.Fill(Role.Hide, horn & C(0.62f, -0.72f, 0.62f), 0.42f);
            p.Fill(Role.Hide, horn & C(0.62f, -0.72f, 0.34f), 0.26f);
            Sd rings = default;
            for (int i = 1; i < 6; i++)
            {
                float t = i / 9f, x = Bx(t), y = By(t);
                float tx = Bx(t + 0.01f) - x, ty = By(t + 0.01f) - y, tl = V.Len(tx, ty);
                float nx = ty / tl, ny = -tx / tl, w = 0.33f * (1 - t) + 0.02f;
                var ring = Q(x - nx * w, y - ny * w, x + tx / tl * 0.06f, y + ty / tl * 0.06f, x + nx * w, y + ny * w, 0.022f, 0.022f, 6);
                rings = i == 1 ? ring : rings | ring;
            }
            p.Fill(Role.Bone, rings & horn, 0.55f, 0.01f);
            var mouth = E(-0.42f, 0.8f, 0.33f, 0.12f).Turn(0.12f, -0.42f, 0.8f);
            p.Fill(Role.Ink, mouth.Grow(0.03f));
            p.Fill(Role.Bone, mouth, 0.6f);
            p.Fill(Role.Ink, E(-0.42f, 0.81f, 0.22f, 0.065f).Turn(0.12f, -0.42f, 0.81f));
        });

        // An upper jaw: the gum, small teeth, and two long fangs curving down out of it.
        Def(Sym.Fang, SymKind.Plain, p =>
        {
            var gum = Q(-0.9f, -0.4f, 0, -0.95f, 0.9f, -0.4f, 0.28f, 0.28f);
            p.Fill(Role.Flesh, gum, 0.42f);
            for (int i = -2; i <= 2; i++)
            {
                if (i == 0) { p.Fill(Role.Bone, B(0, -0.5f, 0.07f, 0.1f, 0.04f), 0.8f); continue; }
                float x = i * 0.15f;
                p.Fill(Role.Bone, B(x, -0.48f - MathF.Abs(i) * 0.02f, 0.065f, 0.1f, 0.04f), 0.78f);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                var fang = Q(s * 0.5f, -0.55f, s * 0.6f, 0.15f, s * 0.32f, 0.82f, 0.3f, 0.0f);
                p.Fill(Role.Ink, fang.Grow(0.03f));
                p.Fill(Role.Bone, fang, 0.88f, 0.06f);
            }
            p.Fill(Role.Blood, C(0.33f, 0.92f, 0.05f) | P(0.28f, 0.92f, 0.38f, 0.92f, 0.33f, 0.8f), 0.6f);
        });

        // An armoured tail swung round: thick at its root and tapering in a long S, banded with
        // plates, a row of great spikes along its back, and a two-lobed club of bone at its end.
        Def(Sym.Tail, SymKind.Plain, p =>
        {
            float[] cx = { -0.95f, -0.2f, 0.55f, -0.1f }, cy = { -0.85f, -0.95f, -0.05f, 0.45f };
            (float x, float y) At(float t)
            {
                float u = 1 - t;
                return (u * u * u * cx[0] + 3 * u * u * t * cx[1] + 3 * u * t * t * cx[2] + t * t * t * cx[3],
                        u * u * u * cy[0] + 3 * u * u * t * cy[1] + 3 * u * t * t * cy[2] + t * t * t * cy[3]);
            }
            float W(float t) => 0.21f - 0.11f * t;
            const int n = 20;
            Sd tail = default, spikes = default;
            for (int i = 1; i <= n; i++)
            {
                var (x0, y0) = At((i - 1f) / n); var (x1, y1) = At(i / (float)n);
                var seg = T(x0, y0, x1, y1, W((i - 1f) / n) * 2, W(i / (float)n) * 2);
                tail = i == 1 ? seg : tail | seg;
            }
            for (int i = 2; i < n - 1; i += 3)
            {
                float t = i / (float)n;
                var (x, y) = At(t); var (xa, ya) = At(t + 0.01f);
                float tx = xa - x, ty = ya - y, tl = V.Len(tx, ty), nx = ty / tl, ny = -tx / tl, w = W(t);
                var sp = P(x + nx * w * 0.6f - tx / tl * 0.11f, y + ny * w * 0.6f - ty / tl * 0.11f,
                           x + nx * w * 0.6f + tx / tl * 0.11f, y + ny * w * 0.6f + ty / tl * 0.11f,
                           x + nx * (w + 0.36f), y + ny * (w + 0.36f));
                spikes = i == 2 ? sp : spikes | sp;
            }
            p.Fill(Role.Ink, spikes.Grow(0.035f));
            p.Fill(Role.Bone, spikes, 0.86f, 0.05f);
            p.Fill(Role.Ink, tail.Grow(0.04f));
            p.Fill(Role.Hide, tail, 0.62f);
            Sd bands = default;
            for (int i = 1; i < n; i += 2)
            {
                float t = i / (float)n;
                var (x, y) = At(t); var (xa, ya) = At(t + 0.01f);
                float tx = xa - x, ty = ya - y, tl = V.Len(tx, ty), nx = ty / tl, ny = -tx / tl, w = W(t);
                var band = L(x - nx * w, y - ny * w, x + nx * w, y + ny * w, 0.03f);
                bands = i == 1 ? band : bands | band;
            }
            p.Fill(Role.Ink, bands & tail, 0.15f);
            var club = E(-0.24f, 0.6f, 0.3f, 0.24f) | E(0.16f, 0.62f, 0.3f, 0.26f);
            p.Fill(Role.Ink, club.Grow(0.04f));
            p.Fill(Role.Bone, club, 0.74f);
            p.Fill(Role.Ink, Q(-0.04f, 0.4f, -0.08f, 0.62f, -0.02f, 0.86f, 0.03f, 0.03f), 0.2f);
        });

        // A bull charging, in profile to the right: the great hump of the shoulders, the head down and
        // the horns thrust forward, the forelegs braced, the hind legs driving, the tail lashed up. A
        // head alone, seen from the front, read as a skull or a mask.
        Def(Sym.Bull, SymKind.Plain, p =>
        {
            var far = T(0.24f, 0.28f, 0.42f, 0.76f, 0.15f, 0.1f) | T(-0.56f, 0.24f, -0.76f, 0.7f, 0.16f, 0.1f);
            p.Fill(Role.Ink, far.Grow(0.03f));
            p.Fill(Role.Fur, far, 0.24f);
            var body = E(0.1f, -0.06f, 0.46f, 0.4f) | E(-0.46f, 0.02f, 0.34f, 0.32f) | E(0.0f, -0.3f, 0.38f, 0.22f)
                     | P(-0.6f, 0.2f, 0.3f, 0.32f, 0.12f, -0.2f, -0.5f, -0.2f);
            var head = E(0.6f, 0.12f, 0.2f, 0.27f).Turn(-0.5f, 0.6f, 0.12f) | E(0.74f, 0.34f, 0.14f, 0.12f);
            var near = T(0.34f, 0.24f, 0.62f, 0.62f, 0.18f, 0.11f) | T(0.62f, 0.62f, 0.66f, 0.9f, 0.11f, 0.1f)
                     | T(-0.48f, 0.2f, -0.36f, 0.58f, 0.2f, 0.11f) | T(-0.36f, 0.58f, -0.6f, 0.86f, 0.11f, 0.1f);
            var tail = Q(-0.76f, -0.1f, -0.98f, -0.18f, -0.9f, -0.62f, 0.07f, 0.04f) | E(-0.88f, -0.66f, 0.06f, 0.1f);
            var all = body | head | near | tail;
            p.Fill(Role.Ink, all.Grow(0.04f));
            p.Fill(Role.Fur, all, 0.55f);
            p.Fill(Role.Fur, E(0.0f, -0.36f, 0.32f, 0.12f) & body, 0.72f);
            var hooves = B(0.68f, 0.92f, 0.07f, 0.05f) | B(-0.64f, 0.88f, 0.07f, 0.05f);
            p.Fill(Role.Ink, hooves);
            var farHorn = Q(0.56f, -0.04f, 0.66f, -0.42f, 0.92f, -0.5f, 0.12f, 0.02f);
            p.Fill(Role.Ink, farHorn.Grow(0.03f));
            p.Fill(Role.Bone, farHorn, 0.6f, 0.04f);
            var horns = Q(0.5f, 0.02f, 0.74f, -0.2f, 0.98f, -0.18f, 0.17f, 0.02f);
            p.Fill(Role.Ink, horns.Grow(0.035f));
            p.Fill(Role.Bone, horns, 0.9f, 0.05f);
            p.Fill(Role.Ink, C(0.6f, 0.08f, 0.04f) | E(0.8f, 0.38f, 0.04f, 0.03f));
            p.Fill(Role.Light, C(0.61f, 0.075f, 0.016f), 0.9f);
        });

        // A boar in profile, to the right: the heavy forequarters under a crest of bristles, the long
        // snout ending in its flat disc, the tusk curving up out of the lower jaw, a small pricked ear,
        // short legs and a thin tail. A pig with tusks: the crest and the tusk are what say wild.
        Def(Sym.Boar, SymKind.Plain, p =>
        {
            var far = B(-0.44f, 0.62f, 0.07f, 0.22f, 0.03f) | B(0.26f, 0.6f, 0.07f, 0.22f, 0.03f);
            p.Fill(Role.Ink, far.Grow(0.03f));
            p.Fill(Role.Fur, far, 0.22f);
            var body = E(-0.12f, 0.16f, 0.6f, 0.36f) | E(0.22f, 0.02f, 0.36f, 0.4f)
                     | P(0.42f, -0.18f, 0.9f, 0.18f, 0.92f, 0.36f, 0.5f, 0.42f);
            var near = B(-0.56f, 0.66f, 0.08f, 0.24f, 0.03f) | B(0.14f, 0.64f, 0.08f, 0.24f, 0.03f);
            var tail = Q(-0.7f, 0.0f, -0.9f, -0.04f, -0.86f, 0.2f, 0.05f, 0.03f);
            var all = body | near | tail;
            p.Fill(Role.Ink, all.Grow(0.04f));
            p.Fill(Role.Fur, all, 0.46f);
            // The crest: bristles standing along the back, highest over the shoulders.
            Sd crest = default;
            for (int i = 0; i < 11; i++)
            {
                float t = i / 10f, x = -0.6f + t * 0.98f, y = 0.0f - 0.36f * MathF.Sin(t * Pi * 0.9f + 0.2f) - 0.02f;
                float h = 0.12f + 0.14f * MathF.Sin(t * Pi * 0.85f + 0.3f);
                var b = T(x, y + 0.08f, x - 0.06f, y - h, 0.07f, 0.0f);
                crest = i == 0 ? b : crest | b;
            }
            p.Fill(Role.Ink, crest.Grow(0.025f));
            p.Fill(Role.Fur, crest, 0.3f);
            var ear = P(0.34f, -0.3f, 0.44f, -0.52f, 0.5f, -0.26f);
            p.Fill(Role.Ink, ear.Grow(0.03f));
            p.Fill(Role.Fur, ear, 0.38f);
            var snout = E(0.9f, 0.27f, 0.06f, 0.11f);
            p.Fill(Role.Ink, snout.Grow(0.025f));
            p.Fill(Role.Flesh, snout, 0.5f);
            var tusk = Q(0.64f, 0.42f, 0.9f, 0.4f, 0.82f, -0.04f, 0.14f, 0.0f);
            p.Fill(Role.Ink, tusk.Grow(0.03f));
            p.Fill(Role.Bone, tusk, 0.92f, 0.04f);
            p.Fill(Role.Ink, C(0.56f, 0.0f, 0.04f) | B(-0.56f, 0.9f, 0.08f, 0.03f) | B(0.14f, 0.88f, 0.08f, 0.03f));
            p.Fill(Role.Light, C(0.57f, -0.005f, 0.015f), 0.9f);
        });

    }
}
