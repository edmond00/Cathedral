#nullable disable
namespace Cathedral.Game.MindArt;

public static partial class Symbols
{
    static void Things()
    {
        Def(Sym.Purse, SymKind.Plain, p =>
        {
            p.Fill(Role.Fur, E(0, 0.3f, 0.62f, 0.58f) | P(-0.3f, -0.15f, 0.3f, -0.15f, 0.42f, -0.55f, -0.42f, -0.55f), 0.55f);
            p.Fill(Role.Cord, Q(-0.35f, -0.22f, 0, -0.1f, 0.35f, -0.22f, 0.07f, 0.07f) | Q(0.25f, -0.18f, 0.45f, 0.0f, 0.55f, 0.25f, 0.05f, 0.03f), 0.7f);
            p.Fill(Role.Gold, C(-0.15f, -0.62f, 0.1f) | C(0.08f, -0.66f, 0.1f), 0.85f);
        });

        Def(Sym.Sack, SymKind.Plain, p =>
        {
            p.Fill(Role.Cloth, E(0, 0.35f, 0.65f, 0.58f) | P(-0.2f, -0.35f, 0.2f, -0.35f, 0.5f, 0.05f, -0.5f, 0.05f), 0.6f);
            p.Fill(Role.Cloth, P(-0.15f, -0.4f, -0.35f, -0.82f, 0.35f, -0.82f, 0.15f, -0.4f), 0.5f);
            p.Fill(Role.Cord, B(0, -0.4f, 0.22f, 0.06f, 0.04f), 0.7f);
            p.Fill(Role.Ink, Q(-0.3f, 0.2f, -0.1f, 0.5f, -0.25f, 0.8f, 0.03f, 0.02f));
        });

        Def(Sym.Coin, SymKind.Plain, p =>
        {
            p.Fill(Role.Gold, C(0, 0, 0.75f), 0.75f);
            p.Fill(Role.Gold, R(0, 0, 0.6f, 0.04f), 0.5f);
            p.Fill(Role.Gold, C(0, -0.12f, 0.15f) | P(-0.3f, 0.35f, 0.3f, 0.35f, 0.15f, 0.0f, -0.15f, 0.0f), 0.9f);
            for (int i = 0; i < 24; i++)
            {
                float a = i * Pi / 12;
                p.Fill(Role.Ink, L(MathF.Cos(a) * 0.68f, MathF.Sin(a) * 0.68f, MathF.Cos(a) * 0.74f, MathF.Sin(a) * 0.74f, 0.025f));
            }
        });

        Def(Sym.Coins, SymKind.Plain, p =>
        {
            for (int i = 0; i < 5; i++)
            {
                float y = 0.7f - i * 0.2f, x = (i % 2) * 0.05f - 0.25f;
                p.Fill(Role.Gold, E(x, y, 0.45f, 0.14f) | B(x, y + 0.05f, 0.45f, 0.05f), 0.55f + i * 0.06f);
                p.Fill(Role.Ink, E(x, y + 0.1f, 0.44f, 0.02f));
            }
            p.Fill(Role.Gold, E(0.55f, 0.65f, 0.3f, 0.12f), 0.65f);
            p.Fill(Role.Gold, E(0.55f, -0.3f, 0.32f, 0.32f).Turn(0.3f, 0.55f, -0.3f), 0.8f);
        });

        Def(Sym.Gem, SymKind.Plain, p =>
        {
            var gem = P(-0.75f, -0.25f, -0.4f, -0.65f, 0.4f, -0.65f, 0.75f, -0.25f, 0, 0.85f);
            p.Fill(Role.Glass, gem, 0.65f);
            p.Fill(Role.Glass, P(-0.75f, -0.25f, 0.75f, -0.25f, 0, 0.85f), 0.5f);
            p.Fill(Role.Ink, L(-0.75f, -0.25f, 0.75f, -0.25f, 0.025f) | L(-0.2f, -0.65f, -0.35f, -0.25f, 0.02f) | L(0.2f, -0.65f, 0.35f, -0.25f, 0.02f)
                | L(-0.35f, -0.25f, 0, 0.85f, 0.02f) | L(0.35f, -0.25f, 0, 0.85f, 0.02f));
            p.Fill(Role.Light, C(-0.35f, -0.45f, 0.07f), 1f);
            p.Glow(0, -0.1f, 0.9f, 0.2f);
        });

        Def(Sym.Ring, SymKind.Plain, p =>
        {
            p.Fill(Role.Gold, Sd.ERing(0, 0.2f, 0.62f, 0.55f, 0.16f), 0.72f, 0.06f);
            p.Fill(Role.Gold, B(0, -0.38f, 0.2f, 0.1f, 0.03f), 0.6f);
            p.Fill(Role.Glass, P(-0.2f, -0.48f, 0.2f, -0.48f, 0.12f, -0.75f, -0.12f, -0.75f), 0.75f);
            p.Glow(0, -0.6f, 0.5f, 0.25f);
        });

        Def(Sym.Crown, SymKind.Sky, p =>
        {
            p.Fill(Role.Gold, P(-0.8f, 0.45f, -0.85f, -0.45f, -0.45f, 0.0f, 0, -0.65f, 0.45f, 0.0f, 0.85f, -0.45f, 0.8f, 0.45f), 0.75f);
            p.Fill(Role.Gold, B(0, 0.55f, 0.82f, 0.13f, 0.03f), 0.6f);
            p.Fill(Role.Gold, C(-0.85f, -0.52f, 0.09f) | C(0, -0.72f, 0.1f) | C(0.85f, -0.52f, 0.09f), 0.9f);
            p.Fill(Role.Glass, C(0, 0.2f, 0.12f) | C(-0.48f, 0.3f, 0.08f) | C(0.48f, 0.3f, 0.08f), 0.7f);
        });

        Def(Sym.Seal, SymKind.Plain, p =>
        {
            p.Fill(Role.Blood, C(0, 0.1f, 0.62f) | C(-0.5f, 0.45f, 0.18f) | C(0.52f, -0.25f, 0.15f) | C(0.3f, 0.62f, 0.15f), 0.55f);
            p.Fill(Role.Blood, R(0, 0.1f, 0.42f, 0.05f), 0.35f);
            p.Fill(Role.Blood, Pa(0.08f, -0.2f, 0.3f, -0.2f, -0.12f, 0, 0.12f, 0.2f, -0.12f, 0.2f, 0.3f) | L(0, -0.12f, 0, 0.3f, 0.06f), 0.75f);
            p.Fill(Role.Cord, Q(-0.3f, 0.7f, -0.45f, 0.85f, -0.2f, 0.98f, 0.08f, 0.06f) | Q(0.1f, 0.7f, 0.15f, 0.88f, 0.4f, 0.95f, 0.08f, 0.06f), 0.6f);
        });

        Def(Sym.Quill, SymKind.Long, p =>
        {
            var vane = Q(0.0f, 0.35f, -0.05f, -0.5f, 0.35f, -0.95f, 0.36f, 0.06f);
            p.Fill(Role.Feather, vane, 0.75f);
            p.Fill(Role.Bone, Q(-0.05f, 0.95f, 0.0f, 0.0f, 0.3f, -0.85f, 0.07f, 0.04f), 0.85f);
            p.Fill(Role.Ink, P(-0.07f, 0.82f, -0.02f, 0.82f, -0.05f, 0.98f), 0.05f);
        });

        Def(Sym.Book, SymKind.Plain, p =>
        {
            p.Fill(Role.Body, P(-0.95f, -0.45f, 0, -0.35f, 0.95f, -0.45f, 0.95f, 0.6f, 0, 0.72f, -0.95f, 0.6f), 0.45f);
            p.Fill(Role.Paper, P(-0.88f, -0.55f, -0.02f, -0.42f, -0.02f, 0.62f, -0.88f, 0.5f), 0.8f);
            p.Fill(Role.Paper, P(0.02f, -0.42f, 0.88f, -0.55f, 0.88f, 0.5f, 0.02f, 0.62f), 0.72f);
            for (int i = 0; i < 6; i++)
            {
                float y = -0.3f + i * 0.15f;
                p.Fill(Role.Ink, L(-0.75f, y - 0.03f, -0.15f, y + 0.04f, 0.025f) | L(0.15f, y + 0.04f, 0.75f, y - 0.03f, 0.025f));
            }
        });

        Def(Sym.Scroll, SymKind.Plain, p =>
        {
            p.Fill(Role.Paper, B(0, 0, 0.62f, 0.55f), 0.8f);
            p.Fill(Role.Paper, E(0, -0.6f, 0.72f, 0.13f) | E(0, 0.6f, 0.72f, 0.13f), 0.65f);
            p.Fill(Role.Wood, C(-0.78f, -0.6f, 0.08f) | C(0.78f, -0.6f, 0.08f) | C(-0.78f, 0.6f, 0.08f) | C(0.78f, 0.6f, 0.08f), 0.5f);
            for (int i = 0; i < 6; i++)
            {
                float y = -0.35f + i * 0.14f;
                p.Fill(Role.Ink, L(-0.45f, y, 0.45f - (i % 3) * 0.15f, y, 0.025f));
            }
        });

        Def(Sym.Rune, SymKind.Plain, p =>
        {
            p.Fill(Role.Stone, E(0, 0.05f, 0.58f, 0.85f) & B(0, 0.1f, 0.6f, 0.82f), 0.58f);
            p.Fill(Role.Ink, Pa(0.07f, -0.2f, -0.55f, -0.2f, 0.55f) | Pa(0.07f, -0.2f, -0.45f, 0.25f, -0.15f, -0.2f, 0.2f) | Pa(0.07f, 0.25f, 0.15f, 0.0f, 0.4f, 0.25f, 0.6f));
        });

        Def(Sym.Map, SymKind.Plain, p =>
        {
            var sheet = P(-0.9f, -0.6f, -0.3f, -0.72f, 0.3f, -0.6f, 0.9f, -0.72f, 0.9f, 0.62f, 0.3f, 0.75f, -0.3f, 0.62f, -0.9f, 0.75f);
            p.Fill(Role.Paper, sheet, 0.75f);
            p.Fill(Role.Ink, L(-0.3f, -0.72f, -0.3f, 0.62f, 0.02f) | L(0.3f, -0.6f, 0.3f, 0.75f, 0.02f));
            p.Fill(Role.Body, Pa(0.05f, -0.7f, 0.4f, -0.4f, 0.1f, -0.1f, 0.25f, 0.2f, -0.2f, 0.55f, -0.1f), 0.5f);
            p.Fill(Role.Blood, L(0.45f, -0.25f, 0.65f, -0.05f, 0.06f) | L(0.65f, -0.25f, 0.45f, -0.05f, 0.06f), 0.7f);
        });

        Def(Sym.Dice, SymKind.Plain, p =>
        {
            void Die(float x, float y, float r, float l, int pips)
            {
                p.Fill(Role.Bone, B(x, y, r, r, r * 0.25f).Turn(0.2f, x, y), l);
                (float, float)[] at = pips == 3 ? new[] { (-0.5f, -0.5f), (0f, 0f), (0.5f, 0.5f) } : new[] { (-0.5f, -0.5f), (0.5f, -0.5f), (0f, 0f), (-0.5f, 0.5f), (0.5f, 0.5f) };
                foreach (var (u, v) in at) p.Fill(Role.Ink, C(x + u * r * 0.9f, y + v * r * 0.9f, r * 0.15f));
            }
            Die(-0.35f, 0.3f, 0.38f, 0.8f, 5);
            Die(0.4f, -0.3f, 0.32f, 0.65f, 3);
        });

        Def(Sym.Cards, SymKind.Plain, p =>
        {
            int k = 0;
            foreach (var a in new[] { -0.55f, 0f, 0.55f })
            {
                var card = B(0, 0, 0.3f, 0.48f, 0.05f).At(0, 0.22f).Turn(a, 0, 0.85f);
                p.Fill(Role.Ink, card.Grow(0.05f));
                p.Fill(Role.Paper, card, 0.62f + k * 0.1f);
                p.Fill(k == 1 ? Role.Ink : Role.Blood, P(0, -0.12f, 0.12f, 0.06f, 0, 0.24f, -0.12f, 0.06f).At(0, 0.12f).Turn(a, 0, 0.85f), 0.6f);
                k++;
            }
        });

        Def(Sym.Puppet, SymKind.Plain, p =>
        {
            p.Fill(Role.Wood, L(-0.6f, -0.85f, 0.6f, -0.85f, 0.09f) | L(0, -0.95f, 0, -0.75f, 0.06f));
            p.Fill(Role.Cord, L(-0.5f, -0.85f, -0.35f, 0.0f, 0.02f) | L(0.5f, -0.85f, 0.35f, 0.0f, 0.02f) | L(0, -0.85f, 0, -0.5f, 0.02f), 0.45f);
            p.Fill(Role.Wood, C(0, -0.35f, 0.15f), 0.7f);
            p.Fill(Role.Cloth, P(-0.15f, -0.2f, 0.15f, -0.2f, 0.3f, 0.45f, -0.3f, 0.45f), 0.65f);
            p.Fill(Role.Wood, L(-0.12f, -0.12f, -0.35f, 0.02f, 0.07f) | L(0.12f, -0.12f, 0.35f, 0.02f, 0.07f) | L(-0.12f, 0.45f, -0.2f, 0.85f, 0.08f) | L(0.12f, 0.45f, 0.25f, 0.82f, 0.08f), 0.6f);
        });

        Def(Sym.Top, SymKind.Plain, p =>
        {
            p.Fill(Role.Wood, P(-0.6f, -0.2f, 0.6f, -0.2f, 0, 0.85f) | E(0, -0.2f, 0.6f, 0.2f), 0.65f);
            p.Fill(Role.Body, B(0, -0.05f, 0.5f, 0.06f), 0.7f);
            p.Fill(Role.Wood, L(0, -0.35f, 0, -0.8f, 0.09f), 0.55f);
            p.Fill(Role.Bone, A(0, -0.25f, 0.85f, 0.03f, -Pi * 0.95f, -Pi * 0.75f) | A(0, -0.25f, 0.85f, 0.03f, -Pi * 0.25f, -Pi * 0.05f), 0.5f);
        });

        Def(Sym.Ball, SymKind.Plain, p =>
        {
            p.Fill(Role.Hide, C(0, 0, 0.72f), 0.62f);
            p.Fill(Role.Ink, Q(-0.7f, -0.1f, 0, -0.4f, 0.7f, -0.1f, 0.03f, 0.03f) | Q(-0.15f, -0.7f, 0.25f, 0, -0.15f, 0.7f, 0.03f, 0.03f));
        });

        Def(Sym.Lute, SymKind.Long, p =>
        {
            p.Fill(Role.Wood, E(0, 0.42f, 0.48f, 0.55f), 0.62f);
            p.Fill(Role.Wood, B(0, -0.35f, 0.09f, 0.42f) | P(-0.1f, -0.75f, 0.1f, -0.75f, 0.2f, -0.98f, 0.02f, -0.98f), 0.5f);
            p.Fill(Role.Ink, C(0, 0.25f, 0.14f));
            p.Fill(Role.Cord, L(-0.04f, -0.78f, -0.06f, 0.65f, 0.015f) | L(0.04f, -0.78f, 0.06f, 0.65f, 0.015f), 0.8f);
            p.Fill(Role.Wood, B(0, 0.68f, 0.16f, 0.04f), 0.4f);
        });

        Def(Sym.Pipe, SymKind.Long, p =>
        {
            p.Fill(Role.Wood, T(0, -0.95f, 0, 0.85f, 0.18f, 0.23f) | E(0, 0.9f, 0.16f, 0.08f), 0.62f);
            for (int i = 0; i < 6; i++) p.Fill(Role.Ink, C(0, -0.45f + i * 0.2f, 0.05f));
            p.Fill(Role.Ink, B(0, -0.82f, 0.04f, 0.025f));
        });

        Def(Sym.Bugle, SymKind.Plain, p =>
        {
            p.Fill(Role.Bone, Q(-0.85f, -0.25f, -0.1f, 0.75f, 0.6f, -0.2f, 0.08f, 0.3f), 0.75f);
            p.Fill(Role.Bone, E(0.62f, -0.25f, 0.12f, 0.2f).Turn(-0.6f, 0.62f, -0.25f), 0.45f);
            p.Fill(Role.Gold, B(-0.45f, 0.12f, 0.05f, 0.08f).Turn(-0.7f, -0.45f, 0.12f) | B(0.25f, 0.28f, 0.06f, 0.12f).Turn(0.4f, 0.25f, 0.28f), 0.7f);
            p.Fill(Role.Cord, Q(-0.45f, 0.12f, 0, -0.5f, 0.25f, 0.28f, 0.03f, 0.03f), 0.55f);
        });

        Def(Sym.Drum, SymKind.Plain, p =>
        {
            p.Fill(Role.Wood, B(0, 0.25f, 0.62f, 0.42f) | E(0, 0.67f, 0.62f, 0.18f), 0.55f);
            p.Fill(Role.Hide, E(0, -0.17f, 0.62f, 0.2f), 0.78f);
            for (int i = -3; i <= 3; i++) p.Fill(Role.Cord, L(i * 0.17f, -0.05f, i * 0.17f + (i % 2 == 0 ? 0.08f : -0.08f), 0.7f, 0.025f), 0.6f);
            p.Fill(Role.Wood, L(0.3f, -0.4f, 0.75f, -0.9f, 0.06f) | C(0.25f, -0.35f, 0.07f), 0.6f);
        });

        Def(Sym.Sound, SymKind.Plain, p =>
        {
            p.Fill(Role.Body, C(-0.65f, 0, 0.12f), 0.85f);
            for (int i = 0; i < 4; i++)
                p.Fill(Role.Body, A(-0.65f, 0, 0.35f + i * 0.28f, 0.08f, -Pi * 0.28f, Pi * 0.28f), 0.85f - i * 0.12f);
        });

        Def(Sym.Scent, SymKind.Plain, p =>
        {
            for (int i = -1; i <= 1; i++)
            {
                float x = i * 0.32f;
                p.Fill(Role.Bone, Q(x, 0.9f, x - 0.25f, 0.45f, x, 0.05f, 0.13f, 0.1f) | Q(x, 0.05f, x + 0.25f, -0.35f, x, -0.75f, 0.1f, 0.03f), 0.75f - MathF.Abs(i) * 0.12f);
            }
        });

        Def(Sym.Cup, SymKind.Holder, p =>
        {
            p.Fill(Role.Gold, (E(0, -0.45f, 0.55f, 0.48f) & B(0, -0.2f, 0.6f, 0.25f)) | B(0, -0.45f, 0.55f, 0.02f), 0.75f);
            p.Fill(Role.Gold, L(0, 0.0f, 0, 0.65f, 0.1f) | C(0, 0.25f, 0.09f) | (E(0, 0.85f, 0.38f, 0.18f) & B(0, 0.78f, 0.4f, 0.1f)), 0.65f);
            p.Fill(Role.Blood, E(0, -0.45f, 0.5f, 0.07f), 0.5f);
        }, 0, -0.62f, 0.4f);

        Def(Sym.Tankard, SymKind.Plain, p =>
        {
            p.Fill(Role.Wood, B(-0.1f, 0.15f, 0.45f, 0.62f, 0.06f), 0.6f);
            p.Fill(Role.Wood, A(0.38f, 0.1f, 0.3f, 0.1f, -Pi * 0.5f, Pi * 0.5f), 0.5f);
            p.Fill(Role.Metal, B(-0.1f, -0.3f, 0.47f, 0.05f) | B(-0.1f, 0.6f, 0.47f, 0.05f), 0.55f);
            p.Fill(Role.Paper, C(-0.35f, -0.52f, 0.17f) | C(-0.05f, -0.6f, 0.2f) | C(0.22f, -0.5f, 0.15f), 0.85f);
        });

        Def(Sym.Flask, SymKind.Plain, p =>
        {
            p.Fill(Role.Glass, C(0, 0.3f, 0.55f) | B(0, -0.45f, 0.14f, 0.4f), 0.55f);
            p.Fill(Role.Water, C(0, 0.3f, 0.5f) & B(0, 0.6f, 0.6f, 0.35f), 0.7f);
            p.Fill(Role.Wood, B(0, -0.88f, 0.1f, 0.08f, 0.02f), 0.55f);
            p.Fill(Role.Light, A(0, 0.3f, 0.38f, 0.05f, -Pi * 0.95f, -Pi * 0.65f), 0.9f);
        });

        Def(Sym.Bowl, SymKind.Holder, p =>
        {
            p.Fill(Role.Wood, (E(0, -0.1f, 0.85f, 0.7f) & B(0, 0.25f, 0.9f, 0.35f)) | B(0, 0.66f, 0.3f, 0.06f), 0.62f);
            p.Fill(Role.Ink, E(0, -0.1f, 0.82f, 0.1f));
        }, 0, -0.38f, 0.55f);

        Def(Sym.Bread, SymKind.Plain, p =>
        {
            p.Fill(Role.Wood, E(0, 0.1f, 0.85f, 0.5f) & B(0, 0.05f, 0.9f, 0.48f), 0.65f);
            for (int i = -1; i <= 1; i++) p.Fill(Role.Paper, Q(i * 0.38f - 0.15f, 0.0f, i * 0.38f, -0.25f, i * 0.38f + 0.15f, -0.38f, 0.08f, 0.05f), 0.75f);
            p.Fill(Role.Wood, B(0, 0.5f, 0.82f, 0.06f), 0.35f);
        });

        Def(Sym.Jug, SymKind.Plain, p =>
        {
            p.Fill(Role.Stone, E(0, 0.25f, 0.5f, 0.62f) | B(0, -0.5f, 0.2f, 0.25f) | E(0, -0.75f, 0.27f, 0.08f), 0.6f);
            p.Fill(Role.Stone, A(0.45f, -0.2f, 0.25f, 0.09f, -Pi * 0.6f, Pi * 0.4f), 0.5f);
            p.Fill(Role.Ink, E(0, -0.75f, 0.2f, 0.04f) | L(-0.45f, 0.05f, 0.45f, 0.05f, 0.025f));
        });

        Def(Sym.Pot, SymKind.Holder, p =>
        {
            p.Fill(Role.Stone, E(0, 0.25f, 0.62f, 0.62f) | B(0, -0.42f, 0.32f, 0.15f) | E(0, -0.58f, 0.42f, 0.09f), 0.58f);
            p.Fill(Role.Ink, E(0, -0.58f, 0.34f, 0.05f));
            for (int i = 0; i < 2; i++) p.Fill(Role.Body, Q(-0.6f, 0.1f + i * 0.3f, 0, 0.25f + i * 0.3f, 0.6f, 0.1f + i * 0.3f, 0.05f, 0.05f) & E(0, 0.25f, 0.62f, 0.62f), 0.65f);
        }, 0, -0.85f, 0.45f);

        Def(Sym.Cauldron, SymKind.Plain, p =>
        {
            p.Fill(Role.Metal, (E(0, 0.0f, 0.78f, 0.68f) & B(0, 0.2f, 0.8f, 0.45f)) | L(-0.5f, 0.55f, -0.62f, 0.85f, 0.09f) | L(0.5f, 0.55f, 0.62f, 0.85f, 0.09f), 0.5f);
            p.Fill(Role.Metal, E(0, -0.25f, 0.82f, 0.1f), 0.65f);
            p.Fill(Role.Body, E(0, -0.25f, 0.72f, 0.06f), 0.6f);
            for (int i = 0; i < 3; i++) p.Fill(Role.Bone, Q(-0.3f + i * 0.3f, -0.35f, -0.45f + i * 0.3f, -0.6f, -0.25f + i * 0.3f, -0.9f, 0.07f, 0.03f), 0.45f);
            p.Fill(Role.Fire, Q(-0.3f, 0.95f, -0.25f, 0.7f, -0.15f, 0.6f, 0.15f, 0.02f) | Q(0.2f, 0.95f, 0.1f, 0.7f, 0.25f, 0.55f, 0.15f, 0.02f), 0.9f);
        });

        Def(Sym.Barrel, SymKind.Plain, p =>
        {
            var b = E(0, 0, 0.62f, 1.1f) & B(0, 0, 0.7f, 0.82f);
            p.Fill(Role.Wood, b, 0.58f);
            for (int i = -2; i <= 2; i++) p.Fill(Role.Ink, (L(i * 0.22f, -0.82f, i * 0.26f, 0.82f, 0.02f)) & b);
            p.Fill(Role.Metal, (B(0, -0.5f, 0.7f, 0.06f) | B(0, 0.5f, 0.7f, 0.06f)) & b.Grow(0.03f), 0.5f);
        });

        Def(Sym.Basket, SymKind.Holder, p =>
        {
            p.Fill(Role.Wood, A(0, -0.1f, 0.6f, 0.08f, Pi, Pi * 2), 0.55f);
            var body = P(-0.78f, -0.1f, 0.78f, -0.1f, 0.6f, 0.75f, -0.6f, 0.75f);
            p.Fill(Role.Wood, body, 0.62f);
            for (int r = 0; r < 4; r++)
                for (int i = -4; i <= 4; i++)
                    p.Fill(Role.Ink, L(i * 0.17f + (r % 2) * 0.08f, 0.05f + r * 0.18f, i * 0.17f + (r % 2) * 0.08f + 0.08f, 0.13f + r * 0.18f, 0.025f) & body);
        }, 0, -0.32f, 0.5f);

        Def(Sym.Chest, SymKind.Plain, p =>
        {
            p.Fill(Role.Wood, B(0, 0.25f, 0.82f, 0.48f, 0.04f), 0.55f);
            p.Fill(Role.Wood, (E(0, -0.22f, 0.82f, 0.42f) & B(0, -0.42f, 0.84f, 0.22f)) | B(0, -0.24f, 0.82f, 0.04f), 0.68f);
            p.Fill(Role.Metal, B(-0.55f, 0.1f, 0.06f, 0.75f) & (B(0, 0.25f, 0.82f, 0.48f) | E(0, -0.22f, 0.82f, 0.42f)), 0.55f);
            p.Fill(Role.Metal, B(0.55f, 0.1f, 0.06f, 0.75f) & (B(0, 0.25f, 0.82f, 0.48f) | E(0, -0.22f, 0.82f, 0.42f)), 0.55f);
            p.Fill(Role.Gold, B(0, 0.05f, 0.12f, 0.15f, 0.03f), 0.75f);
            p.Fill(Role.Ink, C(0, 0.02f, 0.035f));
        });

        Def(Sym.Censer, SymKind.Plain, p =>
        {
            p.Fill(Role.Cord, L(0, -0.95f, -0.4f, -0.05f, 0.025f) | L(0, -0.95f, 0.4f, -0.05f, 0.025f) | L(0, -0.95f, 0, -0.2f, 0.025f), 0.55f);
            p.Fill(Role.Gold, (E(0, 0.0f, 0.45f, 0.38f) & B(0, -0.1f, 0.48f, 0.12f)) | (E(0, 0.15f, 0.45f, 0.45f) & B(0, 0.35f, 0.48f, 0.25f)) | B(0, 0.7f, 0.18f, 0.08f), 0.7f);
            for (int i = -2; i <= 2; i++) p.Fill(Role.Ink, C(i * 0.15f, 0.25f, 0.035f));
            p.Fill(Role.Bone, Q(0.4f, -0.05f, 0.8f, -0.35f, 0.6f, -0.65f, 0.08f, 0.03f) | Q(0.6f, -0.65f, 0.4f, -0.85f, 0.75f, -0.98f, 0.04f, 0.01f), 0.45f);
            p.Glow(0, 0.1f, 0.6f, 0.2f, Hue.Gold);
        });

        Def(Sym.Halo, SymKind.Sky, p =>
        {
            for (int i = 0; i < 24; i++)
            {
                float a = i * Pi / 12;
                p.Fill(Role.Gold, T(MathF.Cos(a) * 0.62f, MathF.Sin(a) * 0.62f, MathF.Cos(a) * (i % 2 == 0 ? 0.98f : 0.82f), MathF.Sin(a) * (i % 2 == 0 ? 0.98f : 0.82f), 0.06f, 0.01f), 0.65f);
            }
            p.Fill(Role.Gold, R(0, 0, 0.55f, 0.1f), 0.85f);
            p.Glow(0, 0, 1.0f, 0.2f, Hue.Gold);
        });

        Def(Sym.Banner, SymKind.Long, p =>
        {
            p.Fill(Role.Wood, L(-0.55f, 0.95f, -0.55f, -0.85f, 0.09f) | C(-0.55f, -0.9f, 0.08f));
            var flag = P(-0.5f, -0.78f, 0.8f, -0.7f, 0.6f, -0.35f, 0.85f, 0.05f, -0.5f, 0.05f);
            p.Fill(Role.Cloth, flag, 0.65f);
            p.Fill(Role.Accent, C(0.12f, -0.35f, 0.15f), 0.7f);
        });

        Def(Sym.Chain, SymKind.Plain, p =>
        {
            for (int i = 0; i < 5; i++)
            {
                float t = i / 4f, x = -0.75f + t * 1.5f, y = -0.6f + t * 1.2f;
                var link = Sd.ERing(0, 0, 0.24f, 0.14f, 0.08f).Turn(i % 2 == 0 ? 0.65f : 0.65f + Pi / 2).At(x, y);
                p.Fill(Role.Metal, link, i % 2 == 0 ? 0.72f : 0.55f, 0.04f);
            }
        });

        Def(Sym.Boot, SymKind.Plain, p =>
        {
            p.Fill(Role.Hide, P(-0.4f, -0.9f, 0.15f, -0.9f, 0.15f, 0.3f, 0.85f, 0.45f, 0.9f, 0.8f, -0.4f, 0.8f), 0.55f);
            p.Fill(Role.Hide, B(0.25f, 0.85f, 0.67f, 0.06f), 0.35f);
            p.Fill(Role.Hide, B(-0.12f, -0.82f, 0.32f, 0.1f), 0.7f);
            for (int i = 0; i < 4; i++) p.Fill(Role.Cord, L(-0.05f, -0.5f + i * 0.22f, 0.15f, -0.42f + i * 0.22f, 0.03f), 0.6f);
        });

        Def(Sym.Glove, SymKind.Holder, p =>
        {
            p.Fill(Role.Hide, B(-0.05f, 0.25f, 0.38f, 0.42f, 0.14f) | L(-0.32f, 0.0f, -0.36f, -0.45f, 0.15f) | L(-0.12f, -0.05f, -0.12f, -0.62f, 0.16f)
                | L(0.08f, -0.05f, 0.1f, -0.6f, 0.16f) | L(0.25f, 0.0f, 0.3f, -0.42f, 0.14f) | Q(0.3f, 0.35f, 0.6f, 0.2f, 0.62f, -0.12f, 0.17f, 0.13f), 0.58f);
            p.Fill(Role.Hide, B(-0.05f, 0.78f, 0.45f, 0.18f, 0.05f), 0.45f);
            p.Fill(Role.Cord, Q(-0.3f, 0.8f, -0.55f, 0.95f, -0.75f, 0.8f, 0.04f, 0.03f), 0.6f);
        }, -0.02f, -0.75f, 0.6f);

        Def(Sym.Horseshoe, SymKind.Plain, p =>
        {
            var shoe = A(0, -0.05f, 0.6f, 0.26f, -Pi * 1.25f, Pi * 0.25f);
            p.Fill(Role.Metal, shoe, 0.68f);
            for (int i = 0; i < 6; i++)
            {
                float a = -Pi * 1.15f + i * Pi * 1.3f / 5;
                p.Fill(Role.Ink, C(MathF.Cos(a) * 0.6f, -0.05f + MathF.Sin(a) * 0.6f, 0.045f));
            }
        });

        Def(Sym.Saddle, SymKind.Plain, p =>
        {
            p.Fill(Role.Hide, Q(-0.9f, -0.35f, 0, 0.25f, 0.85f, -0.4f, 0.25f, 0.25f) | P(-0.6f, 0.0f, 0.55f, 0.0f, 0.42f, 0.4f, -0.45f, 0.4f), 0.58f);
            p.Fill(Role.Hide, E(0.85f, -0.48f, 0.12f, 0.16f), 0.7f);
            p.Fill(Role.Cord, L(0.05f, 0.35f, 0.05f, 0.85f, 0.04f), 0.5f);
            p.Fill(Role.Metal, A(0.05f, 0.75f, 0.14f, 0.05f, 0, Pi) | L(-0.1f, 0.75f, 0.2f, 0.75f, 0.05f), 0.65f);
        });

        Def(Sym.Pillow, SymKind.Plain, p =>
        {
            var pillow = P(-0.85f, -0.4f, 0, -0.3f, 0.85f, -0.4f, 0.75f, 0, 0.85f, 0.42f, 0, 0.32f, -0.85f, 0.42f, -0.75f, 0);
            p.Fill(Role.Cloth, pillow.Grow(0.06f), 0.65f);
            p.Fill(Role.Ink, Q(-0.3f, -0.05f, 0, 0.1f, 0.3f, -0.05f, 0.025f, 0.025f));
            p.Fill(Role.Gold, C(-0.88f, -0.44f, 0.06f) | C(0.88f, -0.44f, 0.06f) | C(-0.88f, 0.46f, 0.06f) | C(0.88f, 0.46f, 0.06f), 0.7f);
        });
    }
}
