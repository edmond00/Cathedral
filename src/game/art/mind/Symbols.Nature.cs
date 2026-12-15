#nullable disable
namespace Cathedral.Game.MindArt;

public static partial class Symbols
{
    static void Nature()
    {
        Def(Sym.Tree, SymKind.Plain, p =>
        {
            p.Fill(Role.Wood, T(0, 0.95f, 0, 0.0f, 0.3f, 0.14f) | L(0, 0.2f, -0.35f, -0.2f, 0.08f) | L(0, 0.05f, 0.32f, -0.3f, 0.08f));
            var crown = C(0, -0.45f, 0.42f) | C(-0.42f, -0.22f, 0.32f) | C(0.42f, -0.25f, 0.32f) | C(-0.2f, -0.78f, 0.25f) | C(0.25f, -0.72f, 0.26f);
            p.Fill(Role.Leaf, crown);
            p.Fill(Role.Wood, E(0, 0.95f, 0.45f, 0.06f), 0.4f);
        });

        Def(Sym.Leaf, SymKind.Plain, p =>
        {
            var blade = (C(-0.3f, 0, 0.66f) & C(0.3f, 0, 0.66f)).Turn(0.55f);
            p.Fill(Role.Leaf, blade, 0.78f);
            p.Fill(Role.Wood, L(-0.38f, 0.62f, 0.28f, -0.45f, 0.07f) | L(-0.38f, 0.62f, -0.55f, 0.92f, 0.1f), 0.5f);
            for (int i = 0; i < 4; i++)
            {
                float t = 0.25f + i * 0.17f, x = -0.38f + 0.66f * t, y = 0.62f - 1.07f * t;
                p.Fill(Role.Ink, L(x, y, x + 0.22f, y + 0.08f, 0.04f) | L(x, y, x - 0.08f, y - 0.2f, 0.04f));
            }
        });

        Def(Sym.Flower, SymKind.Plain, p =>
        {
            p.Fill(Role.Leaf, Q(0, 0.95f, 0.1f, 0.4f, 0, -0.1f, 0.08f, 0.06f) | (C(-0.15f, 0.55f, 0.24f) & C(0.15f, 0.35f, 0.24f)), 0.5f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Pi / 3 - Pi / 2;
                p.Fill(Role.Body, E(MathF.Cos(a) * 0.3f, -0.42f + MathF.Sin(a) * 0.3f, 0.22f, 0.13f).Turn(a, MathF.Cos(a) * 0.3f, -0.42f + MathF.Sin(a) * 0.3f));
            }
            p.Fill(Role.Gold, C(0, -0.42f, 0.14f));
        });

        Def(Sym.Herb, SymKind.Plain, p =>
        {
            p.Fill(Role.Wood, Q(0, 0.95f, -0.05f, 0.2f, 0.05f, -0.85f, 0.09f, 0.05f), 0.55f);
            for (int i = 0; i < 5; i++)
            {
                float y = 0.55f - i * 0.32f, s = i % 2 == 0 ? -1 : 1, k = 1 - i * 0.12f;
                p.Fill(Role.Leaf, E(s * 0.24f * k, y, 0.27f * k, 0.12f * k).Turn(s * -0.5f, s * 0.22f * k, y));
                p.Fill(Role.Leaf, E(-s * 0.22f * k, y - 0.12f, 0.23f * k, 0.1f * k).Turn(s * 0.5f, -s * 0.2f * k, y - 0.12f), 0.48f);
            }
        });

        Def(Sym.Mushroom, SymKind.Plain, p =>
        {
            p.Fill(Role.Bone, B(0, 0.42f, 0.17f, 0.5f, 0.1f) | E(0, 0.88f, 0.26f, 0.1f), 0.7f);
            var cap = E(0, -0.1f, 0.85f, 0.65f) & B(0, -0.4f, 0.9f, 0.32f);
            p.Fill(Role.Body, cap);
            p.Fill(Role.Ink, E(0, -0.08f, 0.78f, 0.06f));
            foreach (var (x, y, r) in new[] { (-0.42f, -0.3f, 0.1f), (0.1f, -0.55f, 0.12f), (0.45f, -0.28f, 0.08f), (-0.1f, -0.22f, 0.07f) })
                p.Fill(Role.Paper, C(x, y, r), 0.8f);
        });

        Def(Sym.Wheat, SymKind.Long, p =>
        {
            p.Fill(Role.Gold, Q(0, 0.95f, 0.06f, 0.2f, 0, -0.35f, 0.06f, 0.04f), 0.55f);
            for (int i = 0; i < 6; i++)
            {
                float y = 0.0f - i * 0.17f;
                p.Fill(Role.Gold, E(-0.1f, y, 0.11f, 0.07f).Turn(-0.6f, -0.1f, y) | E(0.1f, y - 0.07f, 0.11f, 0.07f).Turn(0.6f, 0.1f, y - 0.07f));
                p.Fill(Role.Gold, L(-0.16f, y - 0.05f, -0.38f, y - 0.3f, 0.02f) | L(0.16f, y - 0.12f, 0.38f, y - 0.37f, 0.02f), 0.6f);
            }
            p.Fill(Role.Gold, E(0, -1.0f + 0.02f, 0.06f, 0.1f));
        });

        Def(Sym.Grapes, SymKind.Plain, p =>
        {
            p.Fill(Role.Wood, Q(0, -0.6f, 0.1f, -0.8f, 0.05f, -0.95f, 0.07f, 0.05f), 0.5f);
            p.Fill(Role.Leaf, (C(0.2f, -0.72f, 0.3f) & C(0.42f, -0.58f, 0.3f)).Grow(0.02f), 0.5f);
            int[] rows = { 4, 3, 3, 2, 1 };
            for (int r = 0; r < rows.Length; r++)
                for (int i = 0; i < rows[r]; i++)
                {
                    float x = (i - (rows[r] - 1) / 2f) * 0.26f, y = -0.42f + r * 0.24f;
                    p.Fill(Role.Body, C(x, y, 0.14f), 0.55f + 0.05f * r);
                }
        });

        Def(Sym.Apple, SymKind.Plain, p =>
        {
            p.Fill(Role.Body, C(-0.22f, 0.12f, 0.5f) | C(0.22f, 0.12f, 0.5f) | E(0, 0.35f, 0.55f, 0.45f));
            p.Fill(Role.Wood, Q(0, -0.3f, 0.02f, -0.6f, 0.12f, -0.75f, 0.07f, 0.05f), 0.45f);
            p.Fill(Role.Leaf, (C(0.18f, -0.52f, 0.25f) & C(0.38f, -0.7f, 0.25f)).Grow(0.02f), 0.55f);
            p.Fill(Role.Light, E(-0.3f, -0.05f, 0.07f, 0.12f), 0.7f);
        });

        Def(Sym.Acorn, SymKind.Plain, p =>
        {
            p.Fill(Role.Wood, E(0, 0.25f, 0.4f, 0.55f) & B(0, 0.35f, 0.45f, 0.5f), 0.65f);
            p.Fill(Role.Wood, E(0, -0.18f, 0.5f, 0.3f), 0.4f);
            for (int i = -2; i <= 2; i++) p.Fill(Role.Ink, L(i * 0.18f, -0.4f, i * 0.2f, 0.05f, 0.025f));
            p.Fill(Role.Wood, L(0, -0.45f, 0.06f, -0.75f, 0.08f), 0.5f);
        });

        Def(Sym.Sprout, SymKind.Plain, p =>
        {
            p.Fill(Role.Stone, E(0, 0.8f, 0.8f, 0.2f) & B(0, 0.85f, 0.85f, 0.2f), 0.35f);
            p.Fill(Role.Leaf, Q(0, 0.7f, -0.05f, 0.1f, 0, -0.2f, 0.08f, 0.06f), 0.5f);
            p.Fill(Role.Leaf, (C(-0.45f, -0.15f, 0.42f) & C(-0.05f, -0.55f, 0.42f)), 0.62f);
            p.Fill(Role.Leaf, (C(0.45f, -0.25f, 0.38f) & C(0.05f, -0.6f, 0.38f)), 0.55f);
        });

        Def(Sym.Reed, SymKind.Long, p =>
        {
            foreach (var (x, h, l) in new[] { (-0.3f, -0.55f, 0.5f), (0.25f, -0.75f, 0.6f), (0f, -0.95f, 0.7f) })
            {
                p.Fill(Role.Leaf, Q(x, 0.95f, x + 0.05f, 0.1f, x * 0.6f, h + 0.25f, 0.1f, 0.06f), l);
                p.Fill(Role.Wood, E(x * 0.6f, h + 0.12f, 0.1f, 0.24f), l);
            }
            p.Fill(Role.Leaf, Q(0.05f, 0.9f, 0.5f, 0.3f, 0.65f, -0.2f, 0.1f, 0.03f), 0.55f);
        });

        Def(Sym.Thorn, SymKind.Plain, p =>
        {
            var stem = Q(-0.85f, 0.75f, 0.0f, -0.4f, 0.85f, 0.55f, 0.15f, 0.12f);
            p.Fill(Role.Wood, stem, 0.5f);
            foreach (var (x, y, a) in new[] { (-0.55f, 0.4f, -2.4f), (-0.3f, 0.15f, -0.6f), (0f, 0.05f, -1.9f), (0.3f, 0.12f, -0.9f), (0.58f, 0.38f, -2.1f) })
                p.Fill(Role.Wood, T(x, y, x + MathF.Cos(a) * 0.26f, y + MathF.Sin(a) * 0.26f, 0.14f, 0.01f), 0.65f);
            p.Fill(Role.Blood, C(0.05f, -0.4f, 0.07f) | P(-0.05f, -0.4f, 0.15f, -0.4f, 0.05f, -0.58f), 0.6f);
        });

        Def(Sym.Sun, SymKind.Sky, p =>
        {
            for (int i = 0; i < 12; i++)
            {
                float a = i * Pi / 6, r0 = 0.55f, r1 = i % 2 == 0 ? 0.98f : 0.8f;
                p.Fill(Role.Gold, T(MathF.Cos(a) * r0, MathF.Sin(a) * r0, MathF.Cos(a) * r1, MathF.Sin(a) * r1, 0.14f, 0.02f), 0.7f);
            }
            p.Fill(Role.Gold, C(0, 0, 0.45f), 0.85f);
            p.Glow(0, 0, 1.1f, 0.25f, Hue.Gold);
        });

        Def(Sym.Moon, SymKind.Sky, p =>
        {
            p.Fill(Role.Bone, C(0, 0, 0.75f) - C(0.36f, -0.2f, 0.66f), 0.85f);
            p.Glow(-0.2f, 0.1f, 1.0f, 0.15f, Hue.Grey);
        });

        Def(Sym.Star, SymKind.Sky, p =>
        {
            var pts = new float[32];
            for (int i = 0; i < 16; i++)
            {
                float a = i * Pi / 8 - Pi / 2, r = i % 4 == 0 ? 0.95f : i % 2 == 0 ? 0.5f : 0.22f;
                pts[i * 2] = MathF.Cos(a) * r; pts[i * 2 + 1] = MathF.Sin(a) * r;
            }
            p.Fill(Role.Gold, P(pts), 0.85f, 0.15f);
            p.Glow(0, 0, 0.9f, 0.25f, Hue.Gold);
        });

        Def(Sym.Cloud, SymKind.Sky, p =>
        {
            p.Fill(Role.Bone, C(-0.45f, 0.08f, 0.32f) | C(0, -0.15f, 0.45f) | C(0.45f, 0.05f, 0.34f) | B(0, 0.28f, 0.75f, 0.18f, 0.15f), 0.75f);
        });

        Def(Sym.Rain, SymKind.Sky, p =>
        {
            p.Fill(Role.Bone, C(-0.42f, -0.35f, 0.28f) | C(0, -0.55f, 0.38f) | C(0.42f, -0.38f, 0.3f) | B(0, -0.2f, 0.7f, 0.16f, 0.14f), 0.6f);
            for (int i = 0; i < 6; i++)
            {
                float x = -0.55f + i * 0.22f, y = 0.15f + (i % 2) * 0.2f;
                p.Fill(Role.Water, L(x, y, x - 0.12f, y + 0.4f, 0.05f), 0.7f);
            }
        });

        Def(Sym.Bolt, SymKind.Sky, p =>
        {
            p.Fill(Role.Bone, C(-0.4f, -0.6f, 0.26f) | C(0.02f, -0.75f, 0.32f) | C(0.4f, -0.6f, 0.26f) | B(0, -0.48f, 0.62f, 0.13f, 0.12f), 0.45f);
            p.Fill(Role.Light, P(0.05f, -0.4f, -0.3f, 0.15f, -0.02f, 0.12f, -0.2f, 0.95f, 0.32f, 0.0f, 0.04f, 0.04f, 0.25f, -0.4f), 0.95f);
            p.Glow(0, 0.2f, 0.9f, 0.3f);
        });

        Def(Sym.Snowflake, SymKind.Sky, p =>
        {
            for (int i = 0; i < 6; i++)
            {
                float a = i * Pi / 3 - Pi / 2, c = MathF.Cos(a), s = MathF.Sin(a);
                p.Fill(Role.Glass, L(0, 0, c * 0.92f, s * 0.92f, 0.08f), 0.8f, 0.04f);
                foreach (float t in new[] { 0.45f, 0.7f })
                {
                    float bx = c * t, by = s * t, k = 0.25f * (1.1f - t);
                    p.Fill(Role.Glass, L(bx, by, bx + MathF.Cos(a + 0.8f) * k, by + MathF.Sin(a + 0.8f) * k, 0.05f)
                                   | L(bx, by, bx + MathF.Cos(a - 0.8f) * k, by + MathF.Sin(a - 0.8f) * k, 0.05f), 0.75f, 0.04f);
                }
            }
        });

        Def(Sym.Wave, SymKind.Plain, p =>
        {
            p.Fill(Role.Water, Q(-0.95f, 0.55f, -0.2f, 0.35f, 0.1f, -0.35f, 0.16f, 0.2f) | Q(0.1f, -0.35f, 0.3f, -0.8f, 0.7f, -0.5f, 0.2f, 0.08f)
                | B(0, 0.72f, 0.95f, 0.2f), 0.6f);
            p.Fill(Role.Water, A(0.42f, -0.28f, 0.22f, 0.1f, -Pi * 0.9f, Pi * 0.4f), 0.8f);
            p.Fill(Role.Paper, Q(0.68f, -0.52f, 0.85f, -0.4f, 0.75f, -0.2f, 0.06f, 0.02f), 0.85f);
            p.Fill(Role.Water, Pa(0.06f, -0.95f, 0.88f, -0.6f, 0.82f, -0.25f, 0.88f, 0.1f, 0.82f, 0.45f, 0.88f, 0.95f, 0.82f), 0.45f);
        });

        Def(Sym.Drop, SymKind.Plain, p =>
        {
            p.Fill(Role.Water, C(0, 0.3f, 0.5f) | P(-0.46f, 0.15f, 0.46f, 0.15f, 0, -0.9f), 0.65f);
            p.Fill(Role.Light, E(-0.18f, 0.25f, 0.07f, 0.15f).Turn(0.3f, -0.18f, 0.25f), 0.8f);
        });

        Def(Sym.Peak, SymKind.Plain, p =>
        {
            p.Fill(Role.Stone, P(-0.98f, 0.8f, -0.45f, -0.05f, -0.15f, 0.3f, 0.98f, 0.8f), 0.4f);
            p.Fill(Role.Stone, P(-0.6f, 0.8f, 0.1f, -0.85f, 0.75f, 0.8f), 0.6f);
            p.Fill(Role.Paper, P(-0.12f, -0.35f, 0.1f, -0.85f, 0.32f, -0.33f, 0.18f, -0.42f, 0.08f, -0.28f, -0.02f, -0.42f), 0.9f);
        });

        Def(Sym.Rock, SymKind.Plain, p =>
        {
            p.Fill(Role.Stone, P(-0.85f, 0.6f, -0.7f, -0.1f, -0.3f, -0.55f, 0.35f, -0.5f, 0.8f, 0.0f, 0.88f, 0.6f), 0.6f);
            p.Fill(Role.Ink, L(-0.3f, -0.55f, -0.1f, 0.0f, 0.03f) | L(-0.1f, 0f, 0.4f, 0.1f, 0.03f) | L(0.4f, 0.1f, 0.35f, -0.5f, 0.03f));
            p.Fill(Role.Stone, E(0, 0.65f, 0.95f, 0.08f), 0.25f);
        });

        Def(Sym.Flame, SymKind.Plain, p =>
        {
            var outer = Q(0, 0.9f, -0.85f, 0.4f, -0.05f, -0.95f, 0.5f, 0.02f) | Q(0, 0.9f, 0.75f, 0.35f, 0.25f, -0.55f, 0.45f, 0.02f) | C(0, 0.45f, 0.45f);
            p.Fill(Role.Fire, outer, 0.85f);
            p.Fill(Role.Light, Q(0, 0.75f, -0.35f, 0.3f, 0.02f, -0.25f, 0.3f, 0.02f) | C(0, 0.55f, 0.22f), 1f);
            p.Glow(0, 0.2f, 1.1f, 0.35f, Hue.Gold);
        });

        Def(Sym.Wind, SymKind.Sky, p =>
        {
            p.Fill(Role.Bone, Pa(0.09f, -0.95f, -0.35f, 0.3f, -0.35f) | A(0.3f, -0.58f, 0.23f, 0.09f, -Pi * 0.95f, Pi * 0.5f), 0.7f);
            p.Fill(Role.Bone, Pa(0.09f, -0.85f, 0.05f, 0.5f, 0.05f) | A(0.5f, -0.18f, 0.23f, 0.09f, -Pi * 0.5f, Pi * 0.95f), 0.6f);
            p.Fill(Role.Bone, Pa(0.08f, -0.7f, 0.45f, 0.1f, 0.45f) | A(0.1f, 0.65f, 0.2f, 0.08f, -Pi * 0.5f, Pi * 0.9f), 0.5f);
        });

        Def(Sym.Egg, SymKind.Plain, p =>
        {
            p.Fill(Role.Bone, E(0, 0.12f, 0.55f, 0.75f) | E(0, -0.15f, 0.42f, 0.7f), 0.8f);
            p.Fill(Role.Ink, Pa(0.03f, -0.5f, 0.05f, -0.3f, -0.1f, -0.12f, 0.08f, 0.05f, -0.1f, 0.2f, 0.06f, 0.4f, -0.12f), 0.1f);
        });

        Def(Sym.Shell, SymKind.Plain, p =>
        {
            p.Fill(Role.Bone, (C(0, 0.65f, 1.15f) & B(0, -0.05f, 0.95f, 0.7f)) | B(0, 0.72f, 0.25f, 0.15f, 0.05f), 0.75f);
            for (int i = -3; i <= 3; i++)
            {
                float a = -Pi / 2 + i * 0.36f;
                p.Fill(Role.Ink, L(0, 0.65f, MathF.Cos(a) * 1.1f, 0.65f + MathF.Sin(a) * 1.1f, 0.03f));
            }
        });

        Def(Sym.Spiral, SymKind.Plain, p =>
        {
            var pts = new List<float>();
            for (int i = 0; i <= 60; i++)
            {
                float t = i / 60f, a = t * 2.6f * 2 * Pi, r = 0.08f + 0.85f * t;
                pts.Add(MathF.Cos(a) * r); pts.Add(MathF.Sin(a) * r);
            }
            p.Fill(Role.Body, Pa(0.11f, pts.ToArray()), 0.7f, 0.05f);
        });

        Def(Sym.Dune, SymKind.Plain, p =>
        {
            p.Fill(Role.Gold, Q(-0.95f, 0.85f, -0.3f, -0.6f, 0.4f, 0.1f, 0.06f, 0.03f) | (P(-0.95f, 0.9f, -0.4f, -0.05f, 0.95f, 0.9f)), 0.5f);
            p.Fill(Role.Gold, P(-0.2f, 0.9f, 0.4f, 0.15f, 0.95f, 0.9f), 0.7f);
            for (int i = 0; i < 4; i++)
                p.Fill(Role.Ink, Q(-0.7f + i * 0.2f, 0.7f, -0.4f + i * 0.2f, 0.45f + i * 0.04f, -0.15f + i * 0.25f, 0.72f, 0.025f, 0.025f));
            p.Fill(Role.Gold, C(0.55f, -0.55f, 0.2f), 0.85f);
        });

        Def(Sym.Furrow, SymKind.Plain, p =>
        {
            for (int i = 0; i < 5; i++)
            {
                float y = -0.5f + i * 0.3f, w = 0.35f + i * 0.15f;
                p.Fill(Role.Wood, Q(-w, y + 0.1f, 0, y - 0.08f, w, y + 0.1f, 0.12f + i * 0.02f, 0.12f + i * 0.02f), 0.35f + i * 0.08f);
            }
            p.Fill(Role.Leaf, Q(0, -0.65f, 0.02f, -0.85f, 0.15f, -0.95f, 0.05f, 0.04f), 0.5f);
        });

        Def(Sym.Smoke, SymKind.Plain, p =>
        {
            p.Fill(Role.Bone, Q(0, 0.95f, -0.45f, 0.4f, 0.05f, 0.0f, 0.18f, 0.12f) | Q(0.05f, 0.0f, 0.45f, -0.35f, -0.05f, -0.65f, 0.12f, 0.08f)
                | Q(-0.05f, -0.65f, -0.35f, -0.85f, 0.15f, -0.98f, 0.08f, 0.03f), 0.55f);
            p.Fill(Role.Bone, Q(0.3f, 0.6f, 0.6f, 0.2f, 0.4f, -0.2f, 0.1f, 0.04f), 0.4f);
        });

        Def(Sym.Ice, SymKind.Plain, p =>
        {
            p.Fill(Role.Glass, P(-0.75f, 0.85f, -0.55f, -0.35f, -0.35f, 0.85f), 0.65f);
            p.Fill(Role.Glass, P(-0.3f, 0.85f, 0.05f, -0.9f, 0.35f, 0.85f), 0.85f);
            p.Fill(Role.Glass, P(0.3f, 0.85f, 0.6f, -0.3f, 0.85f, 0.85f), 0.55f);
            p.Fill(Role.Light, L(0.0f, -0.6f, -0.08f, 0.2f, 0.03f), 0.9f);
        });

        Def(Sym.Cave, SymKind.Plain, p =>
        {
            p.Fill(Role.Stone, P(-0.98f, 0.85f, -0.75f, -0.4f, -0.2f, -0.8f, 0.4f, -0.7f, 0.9f, -0.2f, 0.98f, 0.85f), 0.55f);
            p.Fill(Role.Ink, (E(0, 0.45f, 0.45f, 0.75f) & B(0, 0.4f, 0.5f, 0.45f)));
            p.Fill(Role.Stone, E(0, 0.85f, 0.95f, 0.06f), 0.3f);
        });
    }
}
