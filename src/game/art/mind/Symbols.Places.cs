#nullable disable
namespace Cathedral.Game.MindArt;

public static partial class Symbols
{
    static void Places()
    {
        Def(Sym.Tower, SymKind.Plain, p =>
        {
            var body = B(0, 0.15f, 0.36f, 0.8f) | B(0, -0.68f, 0.45f, 0.1f);
            for (int i = -2; i <= 2; i++) body |= B(i * 0.18f, -0.86f, 0.06f, 0.1f);
            p.Fill(Role.Stone, body, 0.62f);
            p.Fill(Role.Ink, (B(0, 0.7f, 0.12f, 0.25f) | C(0, 0.45f, 0.12f)) | B(0, -0.25f, 0.05f, 0.14f) | B(0, 0.1f, 0.05f, 0.1f));
            for (int r = 0; r < 6; r++) p.Fill(Role.Ink, L(-0.36f, -0.5f + r * 0.25f, 0.36f, -0.5f + r * 0.25f, 0.02f), 0.2f);
        });

        Def(Sym.Door, SymKind.Plain, p =>
        {
            var door = B(0, 0.25f, 0.5f, 0.65f) | C(0, -0.4f, 0.5f);
            p.Fill(Role.Stone, door.Grow(0.12f), 0.45f);
            p.Fill(Role.Wood, door, 0.6f);
            for (int i = -1; i <= 1; i++) p.Fill(Role.Ink, L(i * 0.25f, -0.85f, i * 0.25f, 0.9f, 0.025f) & door);
            p.Fill(Role.Metal, B(0, -0.25f, 0.48f, 0.04f) & door | B(0, 0.5f, 0.48f, 0.04f) & door, 0.5f);
            p.Fill(Role.Metal, R(0.3f, 0.15f, 0.09f, 0.04f), 0.75f);
        });

        Def(Sym.Wall, SymKind.Plain, p =>
        {
            var wall = B(0, 0.25f, 0.9f, 0.62f);
            for (int i = -3; i <= 3; i++) wall |= B(i * 0.28f, -0.48f, 0.09f, 0.12f);
            p.Fill(Role.Stone, wall, 0.62f);
            for (int r = 0; r < 5; r++)
            {
                float y = -0.25f + r * 0.25f;
                p.Fill(Role.Ink, L(-0.9f, y, 0.9f, y, 0.025f));
                for (int i = -3; i <= 3; i++)
                {
                    float x = i * 0.3f + (r % 2) * 0.15f;
                    p.Fill(Role.Ink, L(x, y, x, y + 0.25f, 0.025f) & wall);
                }
            }
        });

        Def(Sym.Arch, SymKind.Plain, p =>
        {
            var arch = B(0, 0.2f, 0.85f, 0.72f) | E(0, -0.45f, 0.85f, 0.45f);
            var hole = B(0, 0.4f, 0.48f, 0.55f) | C(0, -0.15f, 0.48f);
            p.Fill(Role.Stone, arch - hole, 0.62f);
            for (int i = 0; i < 7; i++)
            {
                float a = Pi + i * Pi / 6;
                p.Fill(Role.Ink, L(MathF.Cos(a) * 0.48f, -0.15f + MathF.Sin(a) * 0.48f, MathF.Cos(a) * 0.82f, -0.15f + MathF.Sin(a) * 0.82f, 0.025f) & arch);
            }
            p.Fill(Role.Ink, hole, 0.05f);
        });

        Def(Sym.House, SymKind.Plain, p =>
        {
            p.Fill(Role.Wood, P(-0.95f, -0.05f, 0, -0.85f, 0.95f, -0.05f), 0.5f);
            p.Fill(Role.Stone, B(0, 0.42f, 0.7f, 0.48f), 0.62f);
            p.Fill(Role.Stone, B(0.45f, -0.55f, 0.1f, 0.2f), 0.5f);
            p.Fill(Role.Wood, B(-0.25f, 0.6f, 0.17f, 0.3f), 0.45f);
            p.Fill(Role.Light, B(0.32f, 0.3f, 0.16f, 0.14f), 0.85f);
        });

        Def(Sym.Window, SymKind.Plain, p =>
        {
            var frame = B(0, 0.15f, 0.55f, 0.72f) | C(0, -0.55f, 0.55f);
            p.Fill(Role.Stone, frame.Grow(0.12f), 0.45f);
            p.Fill(Role.Light, frame, 0.9f);
            p.Fill(Role.Wood, (L(0, -1.1f, 0, 0.9f, 0.07f) | L(-0.6f, 0.0f, 0.6f, 0.0f, 0.07f)) & frame, 0.4f);
            p.Glow(0, 0, 1.0f, 0.35f, Hue.Gold);
        });

        // A road running away to the horizon: wide at the foot of the picture and narrowing to a point
        // between the hills, bending as it goes, its ruts converging; a fence beside it whose posts
        // shrink as they go, grass on the other verge, a tree on the skyline. The posts and the tufts
        // are what make the pale wedge a road: alone it read as a mountain, on a box of land as a
        // picture of one, and drawn flat and winding as a worm.
        Def(Sym.Road, SymKind.Plain, p =>
        {
            const float hy = -0.34f;
            p.Fill(Role.Stone, (E(-0.5f, hy, 0.52f, 0.22f) | E(0.45f, hy, 0.6f, 0.3f)) & B(0, hy - 0.2f, 1, 0.2f), 0.3f);
            var tree = E(-0.74f, hy - 0.24f, 0.13f, 0.16f) | L(-0.74f, hy - 0.1f, -0.74f, hy, 0.04f);
            p.Fill(Role.Ink, tree.Grow(0.03f));
            p.Fill(Role.Leaf, tree, 0.5f);
            var left = new List<float>(); var right = new List<float>(); var mid = new List<(float x, float y, float w)>();
            for (int i = 0; i <= 30; i++)
            {
                float t = i / 30f, y = 0.97f - (0.97f - hy) * (1 - MathF.Pow(1 - t, 1.7f));
                float x = -0.3f * MathF.Sin(t * Pi * 1.2f) * (1 - t) + 0.1f * t - 0.05f, w = 0.5f * MathF.Pow(1 - t, 1.2f) + 0.012f;
                left.Add(x - w); left.Add(y); mid.Add((x, y, w));
            }
            for (int i = mid.Count - 1; i >= 0; i--) { right.Add(mid[i].x + mid[i].w); right.Add(mid[i].y); }
            left.AddRange(right);
            var road = P(left.ToArray());
            p.Fill(Role.Ink, road.Grow(0.035f));
            p.Fill(Role.Stone, road, 0.7f);
            foreach (float k in new[] { -0.4f, 0.4f })
            {
                var rut = new List<float>();
                foreach (var (x, y, w) in mid.Take(26)) { rut.Add(x + w * k); rut.Add(y); }
                p.Fill(Role.Ink, Pa(0.028f, rut.ToArray()), 0.15f);
            }
            // The fence along the right verge: posts shrinking toward the horizon, a rail along their tops.
            var rail = new List<float>();
            Sd posts = default;
            for (int i = 0; i < 7; i++)
            {
                var (x, y, w) = mid[i * 4];
                float s = MathF.Pow(1 - i * 4 / 30f, 1.3f), px = x + w + 0.08f + 0.12f * s, h = 0.42f * s + 0.04f;
                var post = B(px, y - h / 2, 0.035f * s + 0.012f, h / 2);
                posts = i == 0 ? post : posts | post;
                rail.Add(px); rail.Add(y - h * 0.85f);
            }
            var fence = posts | Pa(0.03f, rail.ToArray());
            p.Fill(Role.Ink, fence.Grow(0.025f));
            p.Fill(Role.Wood, fence, 0.66f);
            // Grass on the left verge, tall near and small far.
            for (int i = 0; i < 9; i++)
            {
                var (x, y, w) = mid[i * 3];
                float s = MathF.Pow(1 - i * 3 / 30f, 1.2f), gx = x - w - 0.06f - 0.1f * s;
                for (int j = -1; j <= 1; j++)
                    p.Fill(Role.Leaf, T(gx + j * 0.05f * s, y, gx + j * 0.1f * s, y - 0.22f * s - 0.03f, 0.03f * s + 0.008f, 0.004f), 0.62f);
            }
        });

        // A fingerpost at a crossing of ways: the post with its cap, three arms pointing three ways, each
        // cut to an arrow and lettered, and the grass at its foot.
        Def(Sym.Signpost, SymKind.Plain, p =>
        {
            var post = B(0, 0.08f, 0.075f, 0.88f) | P(-0.11f, -0.8f, 0.0f, -0.98f, 0.11f, -0.8f);
            p.Fill(Role.Ink, post.Grow(0.03f));
            p.Fill(Role.Wood, post, 0.62f);
            (float y, float a, int dir, float len)[] arms = { (-0.6f, -0.16f, 1, 0.86f), (-0.2f, 0.12f, -1, 0.82f), (0.18f, -0.08f, 1, 0.7f) };
            foreach (var (y, a, dir, len) in arms)
            {
                float x0 = -dir * 0.14f, x1 = dir * len, xt = x1 + dir * 0.16f;
                var arm = P(x0, y - 0.12f, x1, y - 0.12f, xt, y, x1, y + 0.12f, x0, y + 0.12f).Turn(dir * a, 0, y);
                p.Fill(Role.Ink, arm.Grow(0.035f));
                p.Fill(Role.Wood, arm, 0.78f);
                for (int i = 0; i < 4; i++)
                {
                    float lx = dir * (0.14f + i * (len - 0.2f) / 4f);
                    p.Fill(Role.Ink, (L(lx, y - 0.05f, lx, y + 0.05f, 0.016f) | L(lx, y - 0.05f, lx + dir * 0.07f, y - 0.05f, 0.016f)).Turn(dir * a, 0, y), 0.15f);
                }
                p.Fill(Role.Metal, C(0, y, 0.035f).Turn(dir * a, 0, y), 0.7f);
            }
            for (int i = 0; i < 9; i++)
            {
                float x = -0.5f + i * 0.125f;
                p.Fill(Role.Leaf, T(x, 0.97f, x + 0.04f * MathF.Sin(i * 2.1f), 0.97f - 0.14f - 0.06f * ((i * 7) % 3), 0.035f, 0.005f), 0.6f);
            }
        });

        Def(Sym.Stairs, SymKind.Plain, p =>
        {
            for (int i = 0; i < 6; i++)
            {
                float x = -0.85f + i * 0.3f, y = 0.85f - i * 0.3f;
                p.Fill(Role.Stone, B(x + (0.85f - x) / 2 + 0.0f, y - 0.05f, (0.85f - x) / 2 + 0.02f, 0.15f), 0.4f + i * 0.08f);
            }
        });

        Def(Sym.Gate, SymKind.Plain, p =>
        {
            p.Fill(Role.Stone, B(-0.75f, 0.1f, 0.18f, 0.85f) | B(0.75f, 0.1f, 0.18f, 0.85f) | C(-0.75f, -0.8f, 0.15f) | C(0.75f, -0.8f, 0.15f), 0.6f);
            var leaf = B(0, 0.25f, 0.55f, 0.62f);
            for (int i = -3; i <= 3; i++) p.Fill(Role.Metal, (L(i * 0.16f, -0.45f, i * 0.16f, 0.88f, 0.06f) | T(i * 0.16f, -0.45f, i * 0.16f, -0.62f, 0.08f, 0.01f)), 0.65f);
            p.Fill(Role.Metal, B(0, -0.2f, 0.56f, 0.04f) | B(0, 0.6f, 0.56f, 0.04f), 0.55f);
        });

        Def(Sym.Bridge, SymKind.Plain, p =>
        {
            var deck = B(0, -0.12f, 0.95f, 0.1f);
            var arch = (B(0, 0.3f, 0.95f, 0.35f)) - E(0, 0.72f, 0.62f, 0.6f);
            p.Fill(Role.Stone, deck | arch, 0.6f);
            for (int i = -4; i <= 4; i++) p.Fill(Role.Stone, B(i * 0.22f, -0.3f, 0.04f, 0.1f), 0.5f);
            p.Fill(Role.Water, Pa(0.06f, -0.95f, 0.8f, -0.5f, 0.72f, 0f, 0.8f, 0.5f, 0.72f, 0.95f, 0.8f), 0.6f);
        });

        Def(Sym.Grave, SymKind.Plain, p =>
        {
            p.Fill(Role.Stone, B(0, 0.12f, 0.48f, 0.62f) | C(0, -0.45f, 0.48f), 0.65f);
            p.Fill(Role.Ink, L(0, -0.55f, 0, 0.0f, 0.06f) | L(-0.2f, -0.35f, 0.2f, -0.35f, 0.06f));
            p.Fill(Role.Wood, E(0, 0.8f, 0.9f, 0.15f) & B(0, 0.75f, 0.95f, 0.1f), 0.35f);
            p.Fill(Role.Leaf, Q(-0.55f, 0.72f, -0.6f, 0.5f, -0.5f, 0.4f, 0.04f, 0.02f) | Q(0.62f, 0.72f, 0.6f, 0.45f, 0.7f, 0.38f, 0.04f, 0.02f), 0.5f);
        });

        Def(Sym.Ship, SymKind.Plain, p =>
        {
            p.Fill(Role.Wood, P(-0.95f, 0.15f, 0.95f, 0.15f, 0.65f, 0.55f, -0.62f, 0.55f), 0.55f);
            p.Fill(Role.Wood, L(0, 0.15f, 0, -0.92f, 0.07f), 0.5f);
            p.Fill(Role.Cloth, Q(-0.6f, -0.78f, -0.35f, -0.35f, -0.6f, 0.05f, 0.03f, 0.03f) | P(-0.6f, -0.78f, 0.6f, -0.78f, 0.6f, 0.05f, -0.6f, 0.05f) & C(-0.8f, -0.36f, 1.3f), 0.72f);
            p.Fill(Role.Cloth, B(0.82f, -0.92f, 0.15f, 0.04f), 0.55f);
            p.Fill(Role.Water, Pa(0.06f, -0.95f, 0.65f, -0.6f, 0.6f, -0.3f, 0.65f, 0.0f, 0.6f, 0.3f, 0.65f, 0.6f, 0.6f, 0.95f, 0.65f), 0.6f);
        });

        Def(Sym.Anchor, SymKind.Long, p =>
        {
            p.Fill(Role.Metal, R(0, -0.78f, 0.14f, 0.07f) | L(0, -0.65f, 0, 0.75f, 0.11f) | L(-0.35f, -0.45f, 0.35f, -0.45f, 0.09f)
                | A(0, 0.2f, 0.62f, 0.11f, Pi * 0.15f, Pi * 0.85f) | P(-0.68f, 0.32f, -0.48f, 0.05f, -0.42f, 0.35f) | P(0.68f, 0.32f, 0.48f, 0.05f, 0.42f, 0.35f), 0.65f);
        });

        Def(Sym.Column, SymKind.Long, p =>
        {
            p.Fill(Role.Stone, B(0, 0.05f, 0.25f, 0.7f) | B(0, -0.78f, 0.42f, 0.08f) | B(0, -0.66f, 0.32f, 0.05f) | B(0, 0.85f, 0.45f, 0.1f) | B(0, 0.73f, 0.35f, 0.05f), 0.68f);
            for (int i = -2; i <= 2; i++) p.Fill(Role.Ink, L(i * 0.1f, -0.58f, i * 0.1f, 0.68f, 0.025f));
        });

        Def(Sym.Well, SymKind.Plain, p =>
        {
            p.Fill(Role.Wood, P(-0.75f, -0.35f, 0, -0.95f, 0.75f, -0.35f), 0.5f);
            p.Fill(Role.Wood, L(-0.55f, -0.4f, -0.55f, 0.3f, 0.08f) | L(0.55f, -0.4f, 0.55f, 0.3f, 0.08f) | L(-0.55f, -0.15f, 0.55f, -0.15f, 0.06f), 0.55f);
            p.Fill(Role.Cord, L(0.1f, -0.15f, 0.1f, 0.25f, 0.025f), 0.55f);
            p.Fill(Role.Wood, B(0.1f, 0.3f, 0.1f, 0.08f), 0.6f);
            p.Fill(Role.Stone, B(0, 0.65f, 0.7f, 0.3f) | E(0, 0.35f, 0.7f, 0.1f), 0.6f);
            p.Fill(Role.Ink, E(0, 0.35f, 0.55f, 0.06f));
        });

        Def(Sym.Throne, SymKind.Plain, p =>
        {
            p.Fill(Role.Wood, B(0, -0.3f, 0.4f, 0.6f, 0.04f) | P(-0.4f, -0.9f, 0, -1.0f, 0.4f, -0.9f) | B(0, 0.35f, 0.62f, 0.1f) | B(-0.55f, 0.65f, 0.07f, 0.3f) | B(0.55f, 0.65f, 0.07f, 0.3f), 0.6f);
            p.Fill(Role.Wood, B(-0.58f, 0.05f, 0.08f, 0.25f) | B(0.58f, 0.05f, 0.08f, 0.25f) | B(0, -0.1f, 0.65f, 0.05f), 0.5f);
            p.Fill(Role.Cloth, B(0, -0.35f, 0.3f, 0.45f, 0.06f), 0.65f);
            p.Fill(Role.Gold, C(0, -0.82f, 0.08f) | C(-0.58f, -0.12f, 0.06f) | C(0.58f, -0.12f, 0.06f), 0.85f);
        });

        // An altar: a stone block on a step, its frontal cloth hung over it with a worked roundel, a
        // candle burning at each end of the slab.
        Def(Sym.Altar, SymKind.Holder, p =>
        {
            p.Fill(Role.Stone, B(0, 0.9f, 0.86f, 0.08f), 0.45f);
            p.Fill(Role.Stone, B(0, 0.42f, 0.62f, 0.42f), 0.55f);
            p.Fill(Role.Stone, B(0, -0.06f, 0.76f, 0.08f), 0.75f);
            p.Fill(Role.Cloth, B(0, 0.36f, 0.42f, 0.34f), 0.68f);
            for (int i = 0; i < 9; i++) p.Fill(Role.Ink, L(-0.38f + i * 0.095f, 0.66f, -0.38f + i * 0.095f, 0.72f, 0.015f));
            p.Fill(Role.Gold, R(0, 0.3f, 0.14f, 0.035f) | C(0, 0.3f, 0.05f), 0.85f);
            foreach (float s in new[] { -1f, 1f })
            {
                p.Fill(Role.Gold, B(s * 0.6f, -0.16f, 0.1f, 0.03f), 0.7f);
                p.Fill(Role.Paper, B(s * 0.6f, -0.38f, 0.06f, 0.2f), 0.85f);
                p.Fill(Role.Fire, E(s * 0.6f, -0.68f, 0.06f, 0.11f) | P(s * 0.6f - 0.06f, -0.68f, s * 0.6f + 0.06f, -0.68f, s * 0.6f, -0.86f), 0.95f);
                p.Glow(s * 0.6f, -0.68f, 0.3f, 0.4f, Hue.Gold);
            }
        }, 0, -0.62f, 0.5f);

        Def(Sym.Tent, SymKind.Plain, p =>
        {
            p.Fill(Role.Cloth, P(-0.9f, 0.8f, 0, -0.75f, 0.9f, 0.8f), 0.62f);
            p.Fill(Role.Ink, P(-0.25f, 0.8f, 0, 0.0f, 0.25f, 0.8f));
            p.Fill(Role.Wood, L(0, -0.75f, 0, -0.98f, 0.05f), 0.5f);
            p.Fill(Role.Cloth, P(0, -0.98f, 0.35f, -0.9f, 0, -0.82f), 0.55f);
            p.Fill(Role.Cord, L(-0.9f, 0.8f, -0.98f, 0.95f, 0.025f) | L(0.9f, 0.8f, 0.98f, 0.95f, 0.025f), 0.5f);
        });

        Def(Sym.Hearth, SymKind.Plain, p =>
        {
            var arch = B(0, 0.2f, 0.85f, 0.7f) | E(0, -0.5f, 0.85f, 0.35f);
            var mouth = B(0, 0.45f, 0.52f, 0.45f) | E(0, 0.0f, 0.52f, 0.3f);
            p.Fill(Role.Stone, arch - mouth, 0.55f);
            p.Fill(Role.Ink, mouth, 0.05f);
            p.Fill(Role.Fire, Q(-0.25f, 0.85f, -0.35f, 0.45f, -0.1f, 0.1f, 0.3f, 0.02f) | Q(0.15f, 0.85f, 0.35f, 0.45f, 0.08f, 0.2f, 0.25f, 0.02f), 0.9f);
            p.Fill(Role.Wood, L(-0.4f, 0.82f, 0.4f, 0.75f, 0.1f), 0.45f);
            p.Glow(0, 0.6f, 0.9f, 0.4f, Hue.Gold);
        });

        Def(Sym.Windmill, SymKind.Plain, p =>
        {
            p.Fill(Role.Wood, P(-0.3f, 0.95f, 0.3f, 0.95f, 0.18f, -0.25f, -0.18f, -0.25f) | E(0, -0.25f, 0.2f, 0.12f), 0.55f);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Pi / 2 + 0.4f;
                var sail = B(0.42f, 0, 0.38f, 0.1f).Turn(a);
                p.Fill(Role.Cloth, sail.At(0, -0.3f), 0.7f);
            }
            p.Fill(Role.Metal, C(0, -0.3f, 0.07f), 0.7f);
        });
    }
}
