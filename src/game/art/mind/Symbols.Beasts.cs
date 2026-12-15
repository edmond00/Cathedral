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

        Def(Sym.Hound, SymKind.Plain, p =>
        {
            var neck = P(-0.6f, -0.05f, -0.15f, 0.05f, 0.05f, 0.95f, -0.75f, 0.95f);
            var skull = E(-0.15f, -0.15f, 0.42f, 0.36f);
            var muzzle = P(0.05f, -0.28f, 0.82f, -0.02f, 0.88f, 0.12f, 0.75f, 0.25f, 0.05f, 0.2f);
            p.Fill(Role.Fur, neck | skull | muzzle);
            p.Fill(Role.Fur, P(-0.42f, -0.35f, -0.25f, -0.95f, -0.05f, -0.42f), 0.45f);
            p.Fill(Role.Ink, C(0.85f, 0.03f, 0.07f) | E(0.1f, -0.18f, 0.07f, 0.04f) | L(0.75f, 0.2f, 0.25f, 0.15f, 0.03f));
            for (int i = 0; i < 3; i++) p.Fill(Role.Ink, Q(-0.55f + i * 0.12f, 0.2f + i * 0.2f, -0.4f + i * 0.1f, 0.35f + i * 0.2f, -0.45f + i * 0.12f, 0.55f + i * 0.2f, 0.025f, 0.02f));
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

        Def(Sym.Ram, SymKind.Plain, p =>
        {
            p.Fill(Role.Fur, E(0.25f, 0.15f, 0.25f, 0.55f).Turn(-0.85f, 0.25f, 0.15f) | C(0.62f, 0.45f, 0.17f) | E(-0.25f, -0.05f, 0.38f, 0.42f), 0.55f);
            var pts = new List<float>();
            for (int i = 0; i <= 40; i++)
            {
                float t = i / 40f, a = -Pi * 0.6f + t * 1.7f * 2 * Pi, r = 0.5f - 0.38f * t;
                pts.Add(-0.25f + MathF.Cos(a) * r); pts.Add(-0.05f + MathF.Sin(a) * r);
            }
            p.Fill(Role.Bone, Pa(0.16f, pts.ToArray()), 0.75f, 0.06f);
            p.Fill(Role.Ink, C(0.35f, 0.12f, 0.045f) | E(0.7f, 0.5f, 0.04f, 0.05f));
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

        Def(Sym.Snake, SymKind.Plain, p =>
        {
            var body = Q(-0.6f, 0.85f, 0.6f, 0.75f, 0.35f, 0.25f, 0.2f, 0.15f) | Q(0.35f, 0.25f, 0.05f, -0.2f, -0.35f, -0.25f, 0.15f, 0.12f)
                     | Q(-0.35f, -0.25f, -0.62f, -0.6f, -0.1f, -0.7f, 0.12f, 0.1f);
            p.Fill(Role.Body, body);
            p.Fill(Role.Body, E(0.05f, -0.72f, 0.2f, 0.13f).Turn(-0.2f, 0.05f, -0.72f), 0.75f);
            p.Fill(Role.Blood, Pa(0.03f, 0.24f, -0.75f, 0.4f, -0.8f, 0.48f, -0.88f) | Pa(0.03f, 0.4f, -0.8f, 0.5f, -0.75f), 0.65f);
            p.Fill(Role.Ink, C(0.08f, -0.78f, 0.035f));
            for (int i = 0; i < 6; i++)
            {
                float t = i / 6f;
                p.Fill(Role.Ink, C(-0.45f + t * 0.8f, 0.8f - t * 0.55f - MathF.Sin(t * Pi) * 0.1f, 0.03f));
            }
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

        Def(Sym.Claw, SymKind.Plain, p =>
        {
            for (int i = -1; i <= 1; i++)
                p.Fill(Role.Bone, Q(i * 0.35f, 0.75f, i * 0.45f + 0.35f, -0.05f, i * 0.2f + 0.1f, -0.85f, 0.26f, 0.02f), 0.75f - MathF.Abs(i) * 0.12f);
            p.Fill(Role.Fur, E(0, 0.85f, 0.7f, 0.18f), 0.45f);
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

        Def(Sym.Fang, SymKind.Plain, p =>
        {
            p.Fill(Role.Flesh, E(0, -0.75f, 0.6f, 0.2f), 0.45f);
            p.Fill(Role.Bone, Q(-0.22f, -0.7f, 0.35f, -0.05f, 0.05f, 0.92f, 0.46f, 0.02f), 0.85f);
            p.Fill(Role.Blood, C(0.08f, 0.82f, 0.06f), 0.6f);
        });

        Def(Sym.Tail, SymKind.Plain, p =>
        {
            p.Fill(Role.Stone, Q(-0.95f, -0.6f, 0.2f, -0.5f, 0.45f, 0.45f, 0.44f, 0.18f), 0.6f);
            for (int i = 0; i < 5; i++)
            {
                float t = 0.15f + i * 0.17f, s = 1 - t;
                float x = s * s * -0.95f + 2 * s * t * 0.2f + t * t * 0.45f, y = s * s * -0.6f + 2 * s * t * -0.5f + t * t * 0.45f;
                p.Fill(Role.Bone, T(x, y - 0.1f, x + 0.12f, y - 0.42f + t * 0.1f, 0.16f, 0.01f), 0.75f);
            }
            p.Fill(Role.Stone, C(0.5f, 0.6f, 0.26f), 0.65f);
            p.Fill(Role.Bone, T(0.5f, 0.6f, 0.85f, 0.75f, 0.12f, 0.01f) | T(0.5f, 0.6f, 0.4f, 0.98f, 0.12f, 0.01f), 0.8f);
        });
    }
}
