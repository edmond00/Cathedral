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

        // A clump of bulrushes: stems standing out of the water, their brown heads, long leaves bending.
        Def(Sym.Reed, SymKind.Plain, p =>
        {
            p.Fill(Role.Leaf, Q(-0.1f, 0.9f, -0.55f, 0.1f, -0.92f, -0.2f, 0.12f, 0.0f) | Q(0.1f, 0.9f, 0.6f, 0.2f, 0.95f, 0.0f, 0.12f, 0.0f), 0.45f);
            foreach (var (x, top, lean, l) in new[] { (-0.32f, -0.55f, -0.12f, 0.55f), (0.3f, -0.62f, 0.1f, 0.6f), (0.0f, -0.92f, 0.0f, 0.72f) })
            {
                p.Fill(Role.Leaf, Q(x * 0.3f, 0.9f, x, 0.2f, x + lean, top + 0.3f, 0.08f, 0.05f), l);
                var head = E(x + lean, top + 0.12f, 0.1f, 0.26f).Turn(lean, x + lean, top + 0.12f);
                p.Fill(Role.Ink, head.Grow(0.03f));
                p.Fill(Role.Hide, head, 0.55f + l * 0.2f);
                p.Fill(Role.Leaf, L(x + lean, top - 0.14f, x + lean * 1.2f, top - 0.32f, 0.03f), l);
            }
            p.Fill(Role.Leaf, Q(0.02f, 0.9f, -0.15f, 0.0f, -0.45f, -0.35f, 0.1f, 0.0f), 0.62f);
            p.Fill(Role.Water, E(0, 0.92f, 0.9f, 0.08f), 0.5f);
            p.Fill(Role.Ink, L(-0.6f, 0.92f, -0.2f, 0.92f, 0.015f) | L(0.25f, 0.94f, 0.65f, 0.94f, 0.015f));
        });

        // A briar: a thick stem bowed across, long hooked thorns along both sides, two leaves on a
        // shoot.
        Def(Sym.Thorn, SymKind.Plain, p =>
        {
            float Bx(float t) => (1 - t) * (1 - t) * -0.78f + 2 * (1 - t) * t * -0.1f + t * t * 0.78f;
            float By(float t) => (1 - t) * (1 - t) * 0.72f + 2 * (1 - t) * t * -0.15f + t * t * -0.62f;
            p.Fill(Role.Leaf, Q(-0.1f, 0.12f, 0.25f, 0.5f, 0.55f, 0.6f, 0.08f, 0.05f), 0.55f);
            p.Fill(Role.Leaf, E(0.62f, 0.56f, 0.28f, 0.13f).Turn(-0.4f, 0.62f, 0.56f) | E(0.24f, 0.66f, 0.24f, 0.11f).Turn(0.5f, 0.24f, 0.66f), 0.65f);
            p.Fill(Role.Ink, L(0.4f, 0.64f, 0.82f, 0.47f, 0.02f) | L(0.06f, 0.57f, 0.42f, 0.75f, 0.02f));
            for (int i = 0; i < 6; i++)
            {
                float t = 0.1f + i * 0.15f, x = Bx(t), y = By(t);
                float tx = Bx(t + 0.01f) - x, ty = By(t + 0.01f) - y, tl = V.Len(tx, ty);
                tx /= tl; ty /= tl;
                float side = i % 2 == 0 ? 1 : -1, nx = -ty * side, ny = tx * side;
                // Hooked back along the stem, as a briar's are.
                float len = 0.42f;
                var th = T(x, y, x + (nx * 0.85f - tx * 0.45f) * len, y + (ny * 0.85f - ty * 0.45f) * len, 0.26f, 0.0f);
                p.Fill(Role.Ink, th.Grow(0.03f));
                p.Fill(Role.Wood, th, 0.8f);
            }
            var stem = Q(-0.78f, 0.72f, -0.1f, -0.15f, 0.78f, -0.62f, 0.2f, 0.13f);
            p.Fill(Role.Ink, stem.Grow(0.03f));
            p.Fill(Role.Wood, stem, 0.55f);
        });

        // A crown of thorns, seen a little from above: two briar stems wound round each other into a ring,
        // thorns standing out all round it, a drop where one has drawn blood.
        Def(Sym.Thorns, SymKind.Plain, p =>
        {
            const float cx = 0, cy = 0.08f, rx = 0.74f, ry = 0.4f;
            void Ring(bool front)
            {
                for (int s = 0; s < 2; s++)
                    for (int i = 0; i < 36; i++)
                    {
                        float a0 = i * Pi / 18, a1 = (i + 1) * Pi / 18;
                        if ((MathF.Sin((a0 + a1) / 2) > 0) != front) continue;
                        float o0 = 0.06f * MathF.Sin(a0 * 5 + s * Pi), o1 = 0.06f * MathF.Sin(a1 * 5 + s * Pi);
                        float x0 = cx + MathF.Cos(a0) * (rx + o0), y0 = cy + MathF.Sin(a0) * (ry + o0);
                        float x1 = cx + MathF.Cos(a1) * (rx + o1), y1 = cy + MathF.Sin(a1) * (ry + o1);
                        p.Fill(Role.Wood, L(x0, y0, x1, y1, 0.13f), front ? 0.6f + 0.12f * s : 0.32f + 0.06f * s, 0.04f);
                    }
                for (int i = 0; i < 26; i++)
                {
                    float a = (i + 0.37f * (i % 3)) * Pi / 13;
                    if ((MathF.Sin(a) > 0) != front) continue;
                    float x = cx + MathF.Cos(a) * rx, y = cy + MathF.Sin(a) * ry;
                    // Outward, or up, or in: a thorn points where it grew.
                    float nx = MathF.Cos(a) / rx, ny = MathF.Sin(a) / ry, nl = V.Len(nx, ny);
                    nx /= nl; ny /= nl;
                    float k = i % 3 == 0 ? -0.6f : 1;
                    float dx = nx * k * 0.7f + (i % 2 == 0 ? 0.25f : -0.25f) * -ny, dy = ny * k * 0.7f - 0.45f;
                    float dl = V.Len(dx, dy), len = i % 4 == 0 ? 0.34f : 0.26f;
                    p.Fill(Role.Wood, T(x, y, x + dx / dl * len, y + dy / dl * len, 0.13f, 0.0f), front ? 0.78f : 0.42f);
                }
            }
            Ring(false);
            Ring(true);
            p.Fill(Role.Blood, C(0.22f, cy + ry + 0.2f, 0.06f) | P(0.16f, cy + ry + 0.2f, 0.28f, cy + ry + 0.2f, 0.22f, cy + ry + 0.06f), 0.6f);
            p.Fill(Role.Blood, C(-0.4f, cy + ry + 0.12f, 0.045f) | P(-0.445f, cy + ry + 0.12f, -0.355f, cy + ry + 0.12f, -0.4f, cy + ry + 0.01f), 0.5f);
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

        // A snowflake: six thick arms each feathered with two pairs of branches, round a hexagon. Thin
        // arms were lost at the size it is played: arms and branches are one shape, outlined once.
        Def(Sym.Snowflake, SymKind.Sky, p =>
        {
            Sd flake = default;
            for (int i = 0; i < 6; i++)
            {
                float a = i * Pi / 3 - Pi / 2, c = MathF.Cos(a), s = MathF.Sin(a);
                var arm = T(0, 0, c * 0.94f, s * 0.94f, 0.2f, 0.1f);
                foreach (float t in new[] { 0.42f, 0.68f })
                {
                    float bx = c * t, by = s * t, k = 0.34f * (1.15f - t);
                    arm = arm | T(bx, by, bx + MathF.Cos(a + 0.75f) * k, by + MathF.Sin(a + 0.75f) * k, 0.12f, 0.06f)
                              | T(bx, by, bx + MathF.Cos(a - 0.75f) * k, by + MathF.Sin(a - 0.75f) * k, 0.12f, 0.06f);
                }
                flake = i == 0 ? arm : flake | arm;
            }
            var hex = P(0.2f, 0, 0.1f, 0.17f, -0.1f, 0.17f, -0.2f, 0, -0.1f, -0.17f, 0.1f, -0.17f);
            flake = flake | hex;
            p.Fill(Role.Ink, flake.Grow(0.04f));
            p.Fill(Role.Glass, flake, 0.85f, 0.04f);
            p.Fill(Role.Ink, P(0.1f, 0, 0.05f, 0.085f, -0.05f, 0.085f, -0.1f, 0, -0.05f, -0.085f, 0.05f, -0.085f), 0.3f);
        });

        // A great wave breaking: the wall of water rising from the right, its crest curling over to the
        // left into a hollow, claws of foam along its lip and spray off them, the sea at its foot. A
        // slope with a hook on it read as a ski jump.
        Def(Sym.Wave, SymKind.Plain, p =>
        {
            var curl = (C(0.02f, -0.12f, 0.74f) - C(-0.2f, -0.02f, 0.4f)) - B(-0.6f, 0.4f, 0.5f, 0.42f);
            var back = E(0.56f, 0.46f, 0.48f, 0.4f) | P(0.7f, -0.3f, 1.0f, 0.3f, 1.0f, 0.62f, 0.4f, 0.62f);
            var sea = B(0, 0.78f, 1.0f, 0.2f);
            var water = curl | back | sea;
            p.Fill(Role.Ink, water.Grow(0.04f));
            p.Fill(Role.Water, water, 0.55f, 0.08f);
            Sd lines = default;
            for (int i = 0; i < 4; i++)
            {
                float r = 0.48f + i * 0.06f;
                var ln = A(-0.06f + i * 0.02f, -0.07f, r, 0.022f, -Pi * 0.95f, Pi * 0.25f);
                lines = i == 0 ? ln : lines | ln;
            }
            p.Fill(Role.Ink, lines & curl.Grow(-0.03f), 0.18f);
            Sd foam = default;
            for (int i = 0; i < 7; i++)
            {
                float a = -Pi * (1.0f - i * 0.1f), x = 0.02f + MathF.Cos(a) * 0.74f, y = -0.12f + MathF.Sin(a) * 0.74f;
                var claw = Q(x, y, x - 0.1f, y - 0.06f, x - 0.14f, y + 0.08f, 0.09f, 0.0f) | C(x, y, 0.07f);
                foam = i == 0 ? claw : foam | claw;
            }
            foam = foam | E(-0.62f, -0.06f, 0.1f, 0.14f) | E(0.0f, 0.66f, 0.6f, 0.06f) | E(0.6f, 0.62f, 0.3f, 0.05f);
            p.Fill(Role.Ink, foam.Grow(0.03f));
            p.Fill(Role.Bone, foam, 0.92f);
            Sd spray = C(-0.88f, -0.52f, 0.04f) | C(-0.78f, -0.7f, 0.035f) | C(-0.94f, -0.28f, 0.035f) | C(-0.66f, -0.84f, 0.03f) | C(-0.98f, -0.06f, 0.03f);
            p.Fill(Role.Bone, spray, 0.85f);
        });

        Def(Sym.Drop, SymKind.Plain, p =>
        {
            p.Fill(Role.Water, C(0, 0.3f, 0.5f) | P(-0.46f, 0.15f, 0.46f, 0.15f, 0, -0.9f), 0.65f);
            p.Fill(Role.Light, E(-0.18f, 0.25f, 0.07f, 0.15f).Turn(0.3f, -0.18f, 0.25f), 0.8f);
        });

        // A mountain: the great peak lit on one face and in shadow on the other along its ridge, a lesser
        // peak behind, snow on the summit running down the gullies in tongues, foothills at its foot.
        // One flat triangle read as a sign.
        Def(Sym.Peak, SymKind.Plain, p =>
        {
            var far = P(-0.98f, 0.82f, -0.52f, -0.3f, -0.3f, -0.08f, 0.0f, 0.82f);
            p.Fill(Role.Ink, far.Grow(0.03f));
            p.Fill(Role.Stone, far, 0.32f);
            p.Fill(Role.Paper, P(-0.66f, -0.06f, -0.52f, -0.3f, -0.4f, -0.16f, -0.48f, -0.1f, -0.56f, -0.0f), 0.72f);
            var peak = P(-0.66f, 0.82f, 0.08f, -0.9f, 0.98f, 0.82f);
            p.Fill(Role.Ink, peak.Grow(0.035f));
            p.Fill(Role.Stone, peak, 0.66f);
            p.Fill(Role.Stone, P(0.08f, -0.9f, 0.98f, 0.82f, 0.36f, 0.82f, 0.22f, 0.2f, 0.24f, -0.3f), 0.38f);
            var snow = P(-0.26f, -0.28f, 0.08f, -0.9f, 0.42f, -0.24f, 0.34f, -0.18f, 0.3f, -0.02f, 0.22f, -0.2f, 0.12f, -0.1f,
                         0.06f, -0.32f, -0.04f, -0.1f, -0.1f, -0.26f, -0.2f, -0.16f);
            p.Fill(Role.Ink, snow.Grow(0.025f));
            p.Fill(Role.Bone, snow, 0.92f);
            p.Fill(Role.Ink, L(-0.3f, 0.3f, -0.12f, 0.0f, 0.025f) | L(0.46f, 0.4f, 0.4f, 0.1f, 0.025f) | L(-0.04f, 0.6f, 0.04f, 0.3f, 0.025f), 0.2f);
            var hills = E(-0.6f, 0.92f, 0.5f, 0.16f) | E(0.5f, 0.94f, 0.6f, 0.14f);
            p.Fill(Role.Ink, hills.Grow(0.03f));
            p.Fill(Role.Leaf, hills, 0.36f);
        });

        // A boulder sitting on the ground: broad and lumpy, rounded by weather, split by a crack or two,
        // a crust of lichen on it and pebbles at its foot. Faceted to a point it read as a tent.
        Def(Sym.Rock, SymKind.Plain, p =>
        {
            p.Fill(Role.Stone, E(0.05f, 0.78f, 0.98f, 0.12f), 0.18f);
            var rock = (E(-0.3f, 0.3f, 0.6f, 0.5f) | E(0.32f, 0.38f, 0.58f, 0.42f) | E(-0.02f, 0.0f, 0.42f, 0.36f)) & B(0, 0.1f, 1, 0.68f);
            p.Fill(Role.Ink, rock.Grow(0.04f));
            p.Fill(Role.Stone, rock, 0.64f, 0.45f);
            p.Fill(Role.Stone, (E(0.42f, 0.5f, 0.5f, 0.34f) & rock), 0.42f, 0.2f);
            p.Fill(Role.Ink, Pa(0.03f, -0.12f, -0.3f, -0.05f, -0.05f, -0.16f, 0.18f, -0.08f, 0.42f, -0.18f, 0.7f) | Pa(0.025f, 0.38f, 0.02f, 0.3f, 0.25f, 0.4f, 0.45f));
            for (int i = 0; i < 6; i++)
                p.Fill(Role.Leaf, C(-0.55f + (i * 0.23f) % 0.7f, -0.02f + (i * 0.17f) % 0.3f, 0.05f + 0.02f * (i % 2)) & rock, 0.55f);
            var pebbles = E(0.82f, 0.82f, 0.12f, 0.07f) | E(-0.82f, 0.84f, 0.09f, 0.06f) | E(0.62f, 0.88f, 0.06f, 0.04f);
            p.Fill(Role.Ink, pebbles.Grow(0.025f));
            p.Fill(Role.Stone, pebbles, 0.6f);
        });

        // A flame: a tall tongue between two shorter ones leaning out, a hot heart at its foot.
        Def(Sym.Flame, SymKind.Plain, p =>
        {
            var outer = Q(0, 0.85f, -0.4f, 0.1f, 0.06f, -0.98f, 0.52f, 0.0f)
                      | Q(-0.15f, 0.8f, -0.75f, 0.35f, -0.52f, -0.5f, 0.34f, 0.0f)
                      | Q(0.15f, 0.8f, 0.72f, 0.3f, 0.5f, -0.36f, 0.32f, 0.0f)
                      | E(0, 0.55f, 0.46f, 0.38f);
            p.Fill(Role.Fire, outer, 0.7f);
            p.Fill(Role.Light, Q(0, 0.8f, -0.22f, 0.25f, 0.04f, -0.45f, 0.3f, 0.0f) | E(0, 0.6f, 0.24f, 0.22f), 1f);
            p.Fill(Role.Ink, Q(-0.2f, 0.25f, -0.32f, -0.05f, -0.28f, -0.3f, 0.03f, 0.0f) | Q(0.2f, 0.25f, 0.3f, 0.0f, 0.28f, -0.2f, 0.03f, 0.0f));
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

        // A ploughed field running away in ridges to the horizon, a heap of dung steaming at its edge.
        Def(Sym.Furrow, SymKind.Plain, p =>
        {
            const float hy = -0.42f;
            var field = P(-0.98f, 0.95f, 0.98f, 0.95f, 0.62f, hy, -0.62f, hy);
            p.Fill(Role.Wood, field, 0.28f);
            for (int i = 0; i < 8; i++)
            {
                float x0 = -0.98f + (i + 0.15f) * 0.245f, x1 = x0 + 0.13f, u0 = -0.62f + (i + 0.15f) * 0.155f, u1 = u0 + 0.075f;
                p.Fill(Role.Wood, P(x0, 0.95f, x1, 0.95f, u1, hy, u0, hy), 0.7f);
            }
            p.Fill(Role.Leaf, E(0, hy - 0.02f, 0.98f, 0.05f), 0.35f);
            p.Fill(Role.Leaf, E(0.72f, hy - 0.22f, 0.13f, 0.17f) | L(0.72f, hy - 0.1f, 0.72f, hy, 0.04f), 0.5f);
            var heap = E(-0.62f, 0.95f, 0.36f, 0.3f) & B(-0.62f, 0.8f, 0.4f, 0.15f);
            p.Fill(Role.Ink, heap.Grow(0.04f));
            p.Fill(Role.Hide, heap, 0.32f);
            for (int i = 0; i < 3; i++)
            {
                var pts = new List<float>();
                for (int j = 0; j <= 8; j++) { float t = j / 8f; pts.Add(-0.78f + i * 0.15f + 0.06f * MathF.Sin(t * 7 + i)); pts.Add(0.6f - t * 0.4f); }
                p.Fill(Role.Paper, Pa(0.035f, pts.ToArray()), 0.6f);
            }
        });

        // A muck heap steaming in the cold, straw in it, a fork plunged into it at a slant.
        Def(Sym.Muck, SymKind.Plain, p =>
        {
            var handle = L(0.1f, 0.2f, 0.62f, -0.92f, 0.08f);
            p.Fill(Role.Ink, handle.Grow(0.03f));
            p.Fill(Role.Wood, handle, 0.66f);
            var heap = (E(0, 0.92f, 0.9f, 0.62f) | E(-0.35f, 0.55f, 0.32f, 0.2f) | E(0.3f, 0.5f, 0.34f, 0.24f)) & B(0, 0.62f, 1, 0.34f);
            p.Fill(Role.Ink, heap.Grow(0.04f));
            p.Fill(Role.Hide, heap, 0.42f);
            for (int i = 0; i < 12; i++)
            {
                float x = -0.7f + i * 0.125f, y = 0.48f + 0.36f * MathF.Abs(x) * MathF.Abs(x) + 0.08f * ((i * 5) % 3);
                float a = (i * 37 % 7 - 3) * 0.2f;
                p.Fill(Role.Gold, L(x - 0.09f * MathF.Cos(a), y - 0.09f * MathF.Sin(a), x + 0.09f * MathF.Cos(a), y + 0.09f * MathF.Sin(a), 0.018f) & heap, 0.55f);
            }
            var tines = L(-0.02f, 0.18f, 0.2f, 0.26f, 0.05f) | L(-0.04f, 0.18f, -0.18f, 0.62f, 0.035f) | L(0.06f, 0.21f, -0.05f, 0.66f, 0.035f) | L(0.16f, 0.24f, 0.08f, 0.68f, 0.035f);
            p.Fill(Role.Ink, (tines & B(0, 0.3f, 1, 0.16f)).Grow(0.025f));
            p.Fill(Role.Metal, tines & B(0, 0.3f, 1, 0.16f), 0.75f);
            for (int i = 0; i < 3; i++)
            {
                var pts = new List<float>();
                for (int j = 0; j <= 10; j++) { float t = j / 10f; pts.Add(-0.55f + i * 0.32f + 0.08f * MathF.Sin(t * 6.5f + i * 1.7f)); pts.Add(0.32f - t * 0.95f); }
                p.Fill(Role.Accent, Pa(0.055f - 0.01f * i, pts.ToArray()), 0.55f);
            }
        });

        // Smoke going up from a bed of embers: a column that widens and leans as it rises, billowing at
        // its edge, lit down one side, thinning into wisps at the top. A single wavy line read as a hair
        // and a stack of puffs, each outlined, as a snowman.
        Def(Sym.Smoke, SymKind.Plain, p =>
        {
            var embers = E(-0.2f, 0.86f, 0.34f, 0.1f);
            p.Fill(Role.Ink, embers.Grow(0.03f));
            p.Fill(Role.Fire, embers, 0.75f);
            p.Fill(Role.Fire, C(-0.34f, 0.82f, 0.05f) | C(-0.08f, 0.84f, 0.05f) | C(-0.2f, 0.78f, 0.04f), 0.95f);
            Sd column = default, lit = default;
            for (int i = 0; i < 11; i++)
            {
                float t = i / 10f, y = 0.74f - t * 1.6f, x = -0.2f + 0.62f * t * t - 0.12f * MathF.Sin(t * 5);
                float r = 0.1f + 0.3f * t + 0.05f * MathF.Sin(i * 2.1f);
                var puff = C(x, y, r) | C(x + r * 0.75f, y + r * 0.3f, r * 0.55f) | C(x - r * 0.7f, y + r * 0.1f, r * 0.5f);
                column = i == 0 ? puff : column | puff;
                var hi = C(x - r * 0.3f, y - r * 0.15f, r * 0.55f);
                lit = i == 0 ? hi : lit | hi;
            }
            p.Fill(Role.Ink, column.Grow(0.04f));
            p.Fill(Role.Bone, column, 0.48f);
            p.Fill(Role.Bone, lit & column.Grow(-0.04f), 0.72f);
            var wisps = Q(0.2f, -0.9f, 0.4f, -1.0f, 0.62f, -0.94f, 0.06f, 0.02f) | Q(0.5f, -0.66f, 0.78f, -0.7f, 0.9f, -0.86f, 0.06f, 0.02f);
            p.Fill(Role.Bone, wisps, 0.55f);
        });

        // Icicles hanging from a ledge of ice under its cap of snow, long and short, each glassy with a
        // streak of light down it, a drop at the longest one's point. Three upright cones read as
        // mountains or teeth.
        Def(Sym.Ice, SymKind.Plain, p =>
        {
            var ledge = B(0, -0.62f, 0.96f, 0.16f, 0.08f);
            (float x, float len, float w)[] cs = { (-0.74f, 0.5f, 0.17f), (-0.44f, 0.92f, 0.22f), (-0.14f, 0.62f, 0.18f), (0.16f, 1.38f, 0.24f), (0.46f, 0.78f, 0.2f), (0.74f, 0.42f, 0.15f) };
            Sd ice = ledge, light = default;
            for (int i = 0; i < cs.Length; i++)
            {
                var (x, len, w) = cs[i];
                ice = ice | T(x, -0.5f, x + 0.02f, -0.5f + len, w * 2, 0.0f);
                var l = L(x - w * 0.35f, -0.44f, x - w * 0.12f + 0.01f, -0.5f + len * 0.6f, 0.025f);
                light = i == 0 ? l : light | l;
            }
            p.Fill(Role.Ink, ice.Grow(0.04f));
            p.Fill(Role.Glass, ice, 0.72f, 0.06f);
            p.Fill(Role.Light, light & ice, 0.92f);
            var snow = E(0, -0.78f, 0.98f, 0.12f) | E(-0.5f, -0.82f, 0.36f, 0.12f) | E(0.42f, -0.84f, 0.4f, 0.12f);
            p.Fill(Role.Ink, snow.Grow(0.03f));
            p.Fill(Role.Bone, snow, 0.9f);
            var drop = E(0.18f, 0.98f, 0.045f, 0.06f);
            p.Fill(Role.Water, drop, 0.85f);
        });

        // The mouth of a cave in a rocky hillside: the hill broken and bedded in strata, the opening
        // ragged and black, teeth of stone hanging in it and rising from its floor, rubble at its foot.
        // A smooth dome with a round door read as an oven.
        Def(Sym.Cave, SymKind.Plain, p =>
        {
            var hill = P(-0.98f, 0.9f, -0.96f, 0.12f, -0.8f, -0.3f, -0.55f, -0.46f, -0.38f, -0.7f, -0.05f, -0.8f, 0.22f, -0.66f, 0.5f, -0.62f,
                0.78f, -0.32f, 0.96f, 0.06f, 0.98f, 0.9f);
            p.Fill(Role.Ink, hill.Grow(0.035f));
            p.Fill(Role.Stone, hill, 0.56f, 0.2f);
            // The strata: five shallow curves across the hill. Each is a quadratic whose control
            // point stands midway in x, so x runs evenly along it and the curve is y as a function
            // of x: measured straight up and down, five sums and not sixty segments a point, which
            // the Shadow frame pays again over the whole cast shadow.
            var strata = new Sd((x, y) =>
            {
                float t = Math.Clamp((x + 0.98f) / 1.96f, 0, 1), s = 1 - t, best = float.MaxValue;
                for (int i = 0; i < 5; i++)
                {
                    float yy = -0.5f + i * 0.28f;
                    float cy = s * s * (yy + 0.06f) + 2 * s * t * (yy - 0.06f) + t * t * (yy + 0.08f);
                    best = MathF.Min(best, MathF.Abs(y - cy));
                }
                return 0.009f - best;
            }, -0.98f, -0.6f, 0.98f, 0.7f);
            p.Fill(Role.Ink, strata & hill, 0.3f);
            var mouth = P(-0.56f, 0.9f, -0.62f, 0.42f, -0.5f, 0.02f, -0.3f, -0.24f, 0.02f, -0.32f, 0.3f, -0.2f, 0.5f, 0.12f, 0.58f, 0.5f, 0.6f, 0.9f);
            p.Fill(Role.Ink, mouth.Grow(0.04f));
            p.Fill(Role.Stone, mouth, 0.16f, 0.25f);
            p.Fill(Role.Ink, mouth.Grow(-0.12f));
            Sd drips = P(-0.4f, -0.26f, -0.28f, -0.26f, -0.34f, -0.04f);
            foreach (var (x, len) in new[] { (-0.18f, 0.32f), (-0.02f, 0.2f), (0.14f, 0.3f), (0.3f, 0.16f) })
            {
                float top = -0.34f + MathF.Abs(x) * 0.25f;
                drips = drips | P(x - 0.06f, top, x + 0.06f, top, x, top + len);
            }
            p.Fill(Role.Stone, drips & mouth.Grow(0.03f), 0.62f, 0.03f);
            p.Fill(Role.Stone, P(-0.37f, 0.9f, -0.23f, 0.9f, -0.3f, 0.72f) | P(0.15f, 0.9f, 0.29f, 0.9f, 0.22f, 0.66f) | P(0.33f, 0.9f, 0.47f, 0.9f, 0.4f, 0.78f), 0.4f, 0.03f);
            var rubble = E(-0.66f, 0.86f, 0.14f, 0.08f) | E(0.7f, 0.84f, 0.16f, 0.1f) | E(0.52f, 0.9f, 0.08f, 0.05f);
            p.Fill(Role.Ink, rubble.Grow(0.025f));
            p.Fill(Role.Stone, rubble, 0.62f);
        });
    }
}
