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
            var far = T(0.34f, 0.1f, 0.62f, 0.4f, 0.1f, 0.065f) | T(0.62f, 0.4f, 0.9f, 0.36f, 0.065f, 0.05f)
                    | T(-0.5f, 0.04f, -0.72f, 0.36f, 0.12f, 0.065f) | T(-0.72f, 0.36f, -0.97f, 0.46f, 0.065f, 0.05f);
            p.Fill(Role.Ink, far.Grow(0.03f));
            p.Fill(Role.Fur, far, 0.32f);
            var body = E(0.22f, 0.0f, 0.3f, 0.29f) | E(-0.18f, -0.05f, 0.32f, 0.18f) | E(-0.46f, -0.02f, 0.21f, 0.23f)
                     | T(0.3f, -0.08f, 0.56f, -0.42f, 0.22f, 0.13f);
            var head = E(0.6f, -0.46f, 0.17f, 0.13f) | T(0.62f, -0.46f, 0.97f, -0.36f, 0.12f, 0.065f);
            var near = T(0.18f, 0.12f, 0.44f, 0.52f, 0.13f, 0.075f) | T(0.44f, 0.52f, 0.76f, 0.6f, 0.075f, 0.055f)
                     | T(-0.38f, 0.08f, -0.52f, 0.46f, 0.15f, 0.075f) | T(-0.52f, 0.46f, -0.84f, 0.7f, 0.075f, 0.055f);
            var tail = Q(-0.62f, -0.12f, -0.86f, -0.14f, -0.96f, -0.5f, 0.06f, 0.02f);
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

        Def(Sym.Rat, SymKind.Plain, p =>
        {
            p.Fill(Role.Fur, Q(-0.5f, 0.3f, -0.9f, 0.5f, -0.8f, 0.85f, 0.06f, 0.02f) | Q(-0.8f, 0.85f, -0.6f, 0.98f, -0.3f, 0.92f, 0.02f, 0.015f), 0.45f);
            p.Fill(Role.Fur, E(-0.1f, 0.25f, 0.5f, 0.32f) | P(0.25f, 0.05f, 0.88f, 0.32f, 0.3f, 0.48f));
            p.Fill(Role.Fur, C(0.32f, 0.0f, 0.13f), 0.7f);
            p.Fill(Role.Ink, C(0.52f, 0.18f, 0.035f) | C(0.88f, 0.32f, 0.035f) | L(-0.1f, 0.5f, -0.15f, 0.65f, 0.04f) | L(0.25f, 0.48f, 0.3f, 0.62f, 0.04f));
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

        // A beast's forepaw struck down: the pad and its toes, four long hooked claws out of them.
        Def(Sym.Claw, SymKind.Plain, p =>
        {
            p.Fill(Role.Fur, E(0, -0.42f, 0.6f, 0.46f) | B(0, -0.85f, 0.42f, 0.2f, 0.1f), 0.45f);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.42f + i * 0.28f, y = -0.08f + MathF.Abs(i - 1.5f) * -0.07f;
                p.Fill(Role.Fur, C(x, y, 0.15f), 0.6f);
                var claw = Q(x, y + 0.05f, x + 0.04f, y + 0.6f, x - 0.22f, y + 0.92f, 0.13f, 0.0f);
                p.Fill(Role.Ink, claw.Grow(0.03f));
                p.Fill(Role.Bone, claw, 0.85f, 0.05f);
            }
        });

        Def(Sym.Horn, SymKind.Plain, p =>
        {
            p.Fill(Role.Bone, Q(-0.35f, 0.85f, -0.75f, -0.35f, 0.45f, -0.9f, 0.42f, 0.03f), 0.78f);
            for (int i = 1; i < 5; i++)
            {
                float t = i / 6f, x = (1 - t) * (1 - t) * -0.35f + 2 * (1 - t) * t * -0.75f + t * t * 0.45f, y = (1 - t) * (1 - t) * 0.85f + 2 * (1 - t) * t * -0.35f + t * t * -0.9f;
                p.Fill(Role.Ink, L(x - 0.16f * (1 - t), y - 0.05f, x + 0.16f * (1 - t), y + 0.05f, 0.03f));
            }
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

        // An armoured tail swung round: banded plates, spikes along it, a spiked club at its end.
        Def(Sym.Tail, SymKind.Plain, p =>
        {
            float Bx(float t) => (1 - t) * (1 - t) * -0.8f + 2 * (1 - t) * t * 0.25f + t * t * 0.2f;
            float By(float t) => (1 - t) * (1 - t) * -0.72f + 2 * (1 - t) * t * -0.62f + t * t * 0.3f;
            for (int i = 0; i < 5; i++)
            {
                float t = 0.12f + i * 0.17f, x = Bx(t), y = By(t);
                float tx = Bx(t + 0.01f) - x, ty = By(t + 0.01f) - y, tl = V.Len(tx, ty);
                float nx = ty / tl, ny = -tx / tl, w = 0.2f - 0.1f * t;
                var sp = T(x + nx * w * 0.7f, y + ny * w * 0.7f, x + nx * (w + 0.32f), y + ny * (w + 0.32f), 0.2f, 0.0f);
                p.Fill(Role.Ink, sp.Grow(0.03f));
                p.Fill(Role.Bone, sp, 0.82f);
            }
            var tail = Q(-0.8f, -0.72f, 0.25f, -0.62f, 0.2f, 0.3f, 0.4f, 0.2f);
            p.Fill(Role.Ink, tail.Grow(0.03f));
            p.Fill(Role.Hide, tail, 0.6f);
            for (int i = 1; i < 8; i++)
            {
                float t = i * 0.12f, x = Bx(t), y = By(t);
                float tx = Bx(t + 0.01f) - x, ty = By(t + 0.01f) - y, tl = V.Len(tx, ty);
                float nx = ty / tl, ny = -tx / tl, w = 0.2f - 0.1f * t;
                p.Fill(Role.Ink, L(x - nx * w, y - ny * w, x + nx * w, y + ny * w, 0.03f));
            }
            var club = E(0.18f, 0.56f, 0.36f, 0.3f);
            p.Fill(Role.Ink, club.Grow(0.03f));
            p.Fill(Role.Bone, club, 0.72f);
            foreach (var (x0, y0, x1, y1) in new[] { (0.42f, 0.45f, 0.85f, 0.32f), (0.45f, 0.68f, 0.85f, 0.85f), (0.05f, 0.82f, -0.05f, 1.0f), (-0.15f, 0.5f, -0.5f, 0.42f) })
            {
                var sp = T(x0, y0, x1, y1, 0.18f, 0.0f);
                p.Fill(Role.Ink, sp.Grow(0.025f));
                p.Fill(Role.Bone, sp, 0.86f);
            }
        });

    }
}
