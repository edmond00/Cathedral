#nullable disable
namespace Cathedral.Game.MindArt;

public static partial class Symbols
{
    static void Things()
    {
        // A drawstring purse of leather: a round belly gathered in pleats at the neck, the strings
        // hanging in two knotted ends, a coin showing at its mouth.
        // A drawstring purse of leather: a pear of a bag, its neck gathered into a frill over the cord,
        // the strings hanging down in two knotted ends, two coins spilled in front of it.
        Def(Sym.Purse, SymKind.Plain, p =>
        {
            var belly = E(-0.05f, 0.36f, 0.58f, 0.5f) | P(-0.2f, -0.3f, 0.12f, -0.3f, 0.45f, 0.1f, -0.55f, 0.1f);
            p.Fill(Role.Hide, belly, 0.6f);
            for (int i = 0; i < 5; i++)
            {
                float x = -0.17f + i * 0.07f;
                p.Fill(Role.Ink, Q(x, -0.26f, x * 2.2f - 0.02f, 0.0f, x * 3.2f - 0.05f, 0.3f, 0.03f, 0.0f));
            }
            p.Fill(Role.Hide, P(-0.2f, -0.32f, -0.36f, -0.6f, -0.24f, -0.52f, -0.16f, -0.72f, -0.04f, -0.56f, 0.06f, -0.74f, 0.14f, -0.54f, 0.28f, -0.62f, 0.12f, -0.32f), 0.5f);
            p.Fill(Role.Cord, B(-0.04f, -0.3f, 0.21f, 0.05f, 0.03f), 0.78f);
            p.Fill(Role.Cord, Q(0.15f, -0.29f, 0.45f, -0.1f, 0.5f, 0.42f, 0.045f, 0.04f) | Q(0.12f, -0.27f, 0.68f, -0.2f, 0.72f, 0.22f, 0.045f, 0.04f), 0.68f);
            p.Fill(Role.Cord, E(0.5f, 0.48f, 0.06f, 0.09f) | E(0.72f, 0.28f, 0.06f, 0.09f), 0.8f);
            foreach (var (x, y) in new[] { (-0.62f, 0.86f), (-0.3f, 0.9f) })
            {
                p.Fill(Role.Ink, E(x, y, 0.19f, 0.1f));
                p.Fill(Role.Gold, E(x, y, 0.16f, 0.08f), 0.85f);
                p.Fill(Role.Gold, Sd.ERing(x, y, 0.11f, 0.05f, 0.02f), 0.5f);
            }
        });

        // A sack of coarse cloth, slumped full, tied at the neck with its top bunched over the cord,
        // a seam down its side and grain spilled at its foot.
        Def(Sym.Sack, SymKind.Plain, p =>
        {
            var body = E(0, 0.42f, 0.66f, 0.52f) | P(-0.2f, -0.32f, 0.2f, -0.32f, 0.58f, 0.2f, -0.58f, 0.2f);
            p.Fill(Role.Hide, body, 0.55f);
            p.Fill(Role.Hide, P(-0.18f, -0.36f, -0.42f, -0.7f, -0.3f, -0.78f, -0.18f, -0.68f, -0.06f, -0.88f, 0.06f, -0.72f, 0.2f, -0.86f, 0.3f, -0.7f, 0.44f, -0.74f, 0.18f, -0.36f), 0.48f);
            p.Fill(Role.Cord, B(0, -0.36f, 0.24f, 0.06f, 0.04f), 0.75f);
            p.Fill(Role.Cord, Q(0.2f, -0.34f, 0.4f, -0.25f, 0.38f, -0.02f, 0.04f, 0.03f), 0.7f);
            p.Fill(Role.Ink, Q(-0.05f, -0.3f, -0.4f, 0.2f, -0.28f, 0.85f, 0.03f, 0.02f) | Q(0.2f, -0.1f, 0.45f, 0.3f, 0.35f, 0.75f, 0.025f, 0.015f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.1f, x = 0.55f + MathF.Cos(a) * 0.08f * i, y = 0.9f - MathF.Abs(MathF.Sin(a)) * 0.04f * i;
                p.Fill(Role.Gold, E(x, y, 0.05f, 0.035f).Turn(a, x, y), 0.8f);
            }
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

        // Money as it is drawn on every sign for it: two columns of coins seen a little from above, each
        // a bright drum parted from the next by a dark line and the top one's face lit, and one coin
        // stood on its edge in front, its face to the viewer and its thickness showing at the side.
        // Three faces in a cluster read as eggs or a figure eight; the columns are what say coins, the
        // stood coin what says gold.
        Def(Sym.Coins, SymKind.Plain, p =>
        {
            void Stack(float x, float yb, int n, float rx, float ry, float t)
            {
                for (int i = 0; i < n; i++)
                {
                    float y = yb - i * t, dx = (i * 7 % 5 - 2) * 0.012f;
                    var side = B(x + dx, y - t / 2, rx, t / 2) | (E(x + dx, y, rx, ry) & B(x + dx, y + ry / 2, rx, ry / 2));
                    p.Fill(Role.Gold, side, 0.82f - 0.1f * (i % 2));
                    p.Fill(Role.Ink, Sd.ERing(x + dx, y, rx, ry, 0.026f) & B(x + dx, y + ry / 2, rx + 0.05f, ry / 2 + 0.02f));
                }
                float top = yb - n * t;
                p.Fill(Role.Gold, E(x, top, rx, ry), 0.92f);
                p.Fill(Role.Gold, Sd.ERing(x, top, rx * 0.72f, ry * 0.72f, 0.02f), 0.6f);
            }
            // Drawn small (a miniature on a page, under ten cells to a unit), two columns are bars of one
            // cell: one column of three thicker coins stands in the same box. A measuring pen has no
            // picture and measures the larger drawing.
            bool small = p.V != null && p.K * p.V.S < 10;
            if (small) Stack(-0.4f, 0.64f, 3, 0.46f, 0.18f, 0.3f);
            else
            {
                Stack(0.34f, 0.3f, 2, 0.44f, 0.17f, 0.24f);
                Stack(-0.38f, 0.64f, 4, 0.46f, 0.17f, 0.24f);
            }
            // The coin stood on its edge: its thickness a darker crescent behind the face, a broad rim,
            // and a plain mark struck in the middle (a star of four points) that reads at any size.
            float cx = small ? 0.45f : 0.46f, cy = small ? 0.52f : 0.56f, r = small ? 0.46f : 0.4f;
            p.Fill(Role.Ink, C(cx + 0.07f, cy, r + 0.035f) | C(cx, cy, r + 0.035f));
            p.Fill(Role.Gold, C(cx + 0.07f, cy, r), 0.42f);
            p.Fill(Role.Gold, C(cx, cy, r), 0.88f);
            p.Fill(Role.Ink, R(cx, cy, r * 0.74f, 0.03f));
            p.Fill(Role.Gold, C(cx, cy, r * 0.7f), 0.62f);
            p.Fill(Role.Gold, P(cx, cy - r * 0.48f, cx + r * 0.12f, cy - r * 0.12f, cx + r * 0.48f, cy, cx + r * 0.12f, cy + r * 0.12f,
                cx, cy + r * 0.48f, cx - r * 0.12f, cy + r * 0.12f, cx - r * 0.48f, cy, cx - r * 0.12f, cy - r * 0.12f), 0.98f);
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

        // A quill: a broad feather, its barbs drawn off the shaft and split here and there, the bare
        // barrel below cut to a nib with a drop of ink on it.
        Def(Sym.Quill, SymKind.Long, p =>
        {
            float Sx(float t) => (1 - t) * (1 - t) * -0.02f + 2 * (1 - t) * t * 0.02f + t * t * 0.32f;
            float Sy(float t) => (1 - t) * (1 - t) * 0.95f + 2 * (1 - t) * t * 0.0f + t * t * -0.95f;
            var vane = Q(0.0f, 0.42f, -0.12f, -0.45f, 0.32f, -0.95f, 0.5f, 0.06f);
            vane -= T(-0.2f, -0.05f, 0.0f, -0.12f, 0.08f, 0.0f) | T(0.26f, -0.3f, 0.12f, -0.36f, 0.07f, 0.0f);
            p.Fill(Role.Ink, vane.Grow(0.03f));
            p.Fill(Role.Bone, vane, 0.7f);
            for (int i = 0; i < 9; i++)
            {
                float t = 0.3f + i * 0.07f, x = Sx(t), y = Sy(t);
                p.Fill(Role.Ink, L(x, y, x - 0.22f + t * 0.12f, y + 0.1f, 0.015f) | L(x, y, x + 0.2f - t * 0.1f, y + 0.08f, 0.015f));
            }
            p.Fill(Role.Bone, Q(-0.02f, 0.95f, 0.02f, 0.0f, 0.32f, -0.95f, 0.07f, 0.03f), 0.92f);
            p.Fill(Role.Ink, P(-0.06f, 0.8f, 0.02f, 0.8f, -0.02f, 0.98f) | C(-0.02f, 0.98f, 0.05f));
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

        // An illuminated initial: a capital on a gilded square, rubricated, a vine running out of it.
        Def(Sym.Initial, SymKind.Plain, p =>
        {
            // The vine first, so the square stands over where it starts.
            p.Fill(Role.Leaf, Q(-0.55f, -0.55f, -0.95f, -0.75f, -0.85f, -0.98f, 0.07f, 0.04f) | Q(0.55f, 0.55f, 0.95f, 0.7f, 0.9f, 0.98f, 0.07f, 0.04f), 0.6f);
            p.Fill(Role.Leaf, A(-0.7f, -0.86f, 0.13f, 0.045f, -Pi, Pi * 0.4f) | A(0.74f, 0.86f, 0.13f, 0.045f, 0, Pi * 1.4f), 0.6f);
            p.Fill(Role.Leaf, E(-0.9f, -0.55f, 0.12f, 0.06f).Turn(0.7f, -0.9f, -0.55f) | E(-0.55f, -0.88f, 0.06f, 0.12f).Turn(0.5f, -0.55f, -0.88f)
                | E(0.92f, 0.5f, 0.12f, 0.06f).Turn(-0.7f, 0.92f, 0.5f) | E(0.55f, 0.88f, 0.06f, 0.12f).Turn(0.5f, 0.55f, 0.88f), 0.72f);
            p.Fill(Role.Ink, B(0, 0, 0.66f, 0.66f, 0.03f));
            p.Fill(Role.Gold, B(0, 0, 0.62f, 0.62f, 0.02f), 0.82f);
            p.Fill(Role.Gold, Sd.Box(0, 0, 0.53f, 0.53f) - Sd.Box(0, 0, 0.49f, 0.49f), 0.5f);
            // A within it, the broad stroke on the right as a pen makes it, serifs at its feet.
            var letter = L(-0.32f, 0.38f, 0.0f, -0.4f, 0.14f) | L(0.0f, -0.4f, 0.3f, 0.38f, 0.24f) | L(-0.2f, 0.1f, 0.2f, 0.1f, 0.1f)
                       | B(-0.33f, 0.41f, 0.12f, 0.04f) | B(0.32f, 0.41f, 0.15f, 0.04f) | B(-0.04f, -0.42f, 0.11f, 0.04f);
            p.Fill(Role.Ink, letter.Grow(0.035f));
            p.Fill(Role.Blood, letter, 0.55f, 0.12f);
            p.Fill(Role.Light, C(-0.36f, -0.36f, 0.035f) | C(0.38f, -0.36f, 0.035f) | C(-0.36f, 0.36f, 0.035f) | C(0.38f, 0.36f, 0.035f), 0.95f);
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

        // Two dice, true cubes: three faces of each seen, flat and lit from above, ruled edges, their
        // pips set square on each face. Ruled, not drawn by hand: a die is a thing made exact.
        Def(Sym.Dice, SymKind.Plain, p =>
        {
            void Die(float cx, float cy, float s, float turn, int top, int left, int right)
            {
                float k = 0.866f * s;
                (float x, float y) Tp = (cx, cy - s), Rp = (cx + k, cy - s / 2), Cp = (cx, cy), Lp = (cx - k, cy - s / 2),
                    Bp = (cx, cy + s), BR = (cx + k, cy + s / 2), BL = (cx - k, cy + s / 2);
                Sd Face((float x, float y) o, (float x, float y) e1, (float x, float y) e2)
                    => P(o.x, o.y, o.x + e1.x, o.y + e1.y, o.x + e1.x + e2.x, o.y + e1.y + e2.y, o.x + e2.x, o.y + e2.y).Turn(turn, cx, cy);
                (float x, float y) Sub((float x, float y) a, (float x, float y) b) => (a.x - b.x, a.y - b.y);
                var faces = new[]
                {
                    (o: Lp, e1: Sub(Tp, Lp), e2: Sub(Cp, Lp), lum: 0.96f, n: top),
                    (o: Lp, e1: Sub(Cp, Lp), e2: Sub(BL, Lp), lum: 0.7f, n: left),
                    (o: Cp, e1: Sub(Rp, Cp), e2: Sub(Bp, Cp), lum: 0.46f, n: right),
                };
                Sd all = Face(faces[0].o, faces[0].e1, faces[0].e2) | Face(faces[1].o, faces[1].e1, faces[1].e2) | Face(faces[2].o, faces[2].e1, faces[2].e2);
                p.Fill(Role.Ink, all.Grow(0.04f));
                foreach (var (o, e1, e2, lum, n) in faces)
                {
                    p.Fill(Role.Bone, Face(o, e1, e2), lum, 0.005f);
                    (float a, float b)[] at = n switch
                    {
                        1 => new[] { (0f, 0f) },
                        2 => new[] { (-0.44f, -0.44f), (0.44f, 0.44f) },
                        3 => new[] { (-0.46f, -0.46f), (0f, 0f), (0.46f, 0.46f) },
                        4 => new[] { (-0.42f, -0.42f), (0.42f, -0.42f), (-0.42f, 0.42f), (0.42f, 0.42f) },
                        5 => new[] { (-0.46f, -0.46f), (0.46f, -0.46f), (0f, 0f), (-0.46f, 0.46f), (0.46f, 0.46f) },
                        _ => new[] { (-0.42f, -0.5f), (0.42f, -0.5f), (-0.42f, 0f), (0.42f, 0f), (-0.42f, 0.5f), (0.42f, 0.5f) },
                    };
                    // The pips are round on the face: a point is taken back onto the face's square
                    // (one 2x2 inverse) and measured against circles there, which costs a polygon
                    // of the face's own and not one for every pip.
                    float pr = (n == 1 ? 0.42f : 0.29f) / 2;
                    float det = e1.x * e2.y - e1.y * e2.x, sc = MathF.Sqrt(MathF.Abs(det));
                    var (ox, oy, ax, ay, bx, by) = (o.x, o.y, e1.x, e1.y, e2.x, e2.y);
                    var cs = new float[at.Length * 2];
                    for (int j = 0; j < at.Length; j++) { cs[j * 2] = 0.5f + at[j].a / 2; cs[j * 2 + 1] = 0.5f + at[j].b / 2; }
                    float fx0 = MathF.Min(MathF.Min(ox, ox + ax), MathF.Min(ox + bx, ox + ax + bx)), fx1 = MathF.Max(MathF.Max(ox, ox + ax), MathF.Max(ox + bx, ox + ax + bx));
                    float fy0 = MathF.Min(MathF.Min(oy, oy + ay), MathF.Min(oy + by, oy + ay + by)), fy1 = MathF.Max(MathF.Max(oy, oy + ay), MathF.Max(oy + by, oy + ay + by));
                    var pips = new Sd((x, y) =>
                    {
                        float dx = x - ox, dy = y - oy;
                        float u = (dx * by - dy * bx) / det, w = (ax * dy - ay * dx) / det;
                        float best = float.MaxValue;
                        for (int j = 0; j < cs.Length; j += 2)
                            best = MathF.Min(best, V.Len(u - cs[j], w - cs[j + 1]));
                        return (pr - best) * sc;
                    }, fx0, fy0, fx1, fy1);
                    // The ace is struck in colour, as on a real die: the one pip the eye finds first.
                    if (n == 1) p.Fill(Role.Blood, pips.Turn(turn, cx, cy), 0.7f, 0.02f);
                    else p.Fill(Role.Ink, pips.Turn(turn, cx, cy));
                }
                p.Fill(Role.Ink, (L(Lp.x, Lp.y, Cp.x, Cp.y, 0.035f) | L(Cp.x, Cp.y, Rp.x, Rp.y, 0.035f) | L(Cp.x, Cp.y, Bp.x, Bp.y, 0.035f)).Turn(turn, cx, cy));
            }
            Die(0.44f, -0.42f, 0.42f, 0.14f, 3, 2, 1);
            Die(-0.26f, 0.3f, 0.62f, 0f, 4, 1, 2);
        });

        // Three playing cards fanned in a hand: pale faces, a large pip on each, the corner marks.
        Def(Sym.Cards, SymKind.Plain, p =>
        {
            float[] ang = { -0.38f, 0.0f, 0.38f };
            for (int i = 0; i < 3; i++)
            {
                float a = ang[i];
                Sd Rot(Sd s) => s.Turn(a, 0, 0.95f);
                p.Fill(Role.Ink, Rot(B(0, 0.02f, 0.4f, 0.58f, 0.07f)));
                p.Fill(Role.Bone, Rot(B(0, 0.02f, 0.34f, 0.52f, 0.06f)), 0.8f + i * 0.04f, 0.04f);
                var pip = i == 1
                    ? C(-0.1f, -0.12f, 0.11f) | C(0.1f, -0.12f, 0.11f) | P(-0.2f, -0.08f, 0.2f, -0.08f, 0, 0.2f)
                    : P(0, -0.3f, 0.17f, -0.05f, 0, 0.2f, -0.17f, -0.05f);
                p.Fill(i == 1 ? Role.Ink : Role.Blood, Rot(pip), 0.5f);
                p.Fill(i == 1 ? Role.Ink : Role.Blood, Rot(C(-0.22f, -0.38f, 0.045f) | C(0.22f, 0.42f, 0.045f)), 0.5f);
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

        // A stitched leather ball bouncing: its panels and seams, a shadow under it, the arc it came by.
        Def(Sym.Ball, SymKind.Plain, p =>
        {
            p.Fill(Role.Ink, E(0.15f, 0.88f, 0.5f, 0.08f));
            for (int i = 0; i < 5; i++)
            {
                float t = i / 5f, x = -0.95f + t * 0.55f, y = 0.55f - MathF.Sin(t * Pi * 0.9f) * 0.9f;
                p.Fill(Role.Hide, C(x, y, 0.035f + 0.01f * i), 0.4f + 0.08f * i);
            }
            const float bx = 0.15f, by = 0.05f, r = 0.62f;
            p.Fill(Role.Hide, C(bx, by, r), 0.58f);
            p.Fill(Role.Hide, (C(bx - 0.62f, by, 0.75f) & C(bx, by, r)) | (C(bx + 0.62f, by, 0.75f) & C(bx, by, r)), 0.72f);
            foreach (float s in new[] { -1f, 1f })
            {
                p.Fill(Role.Ink, A(bx + s * 0.62f, by, 0.75f, 0.035f, s < 0 ? -Pi * 0.3f : Pi * 0.7f, s < 0 ? Pi * 0.3f : Pi * 1.3f) & C(bx, by, r));
                for (int i = -3; i <= 3; i++)
                {
                    float a = (s < 0 ? 0 : Pi) + i * 0.09f, x = bx + s * 0.62f + MathF.Cos(a) * 0.75f, y = by + MathF.Sin(a) * 0.75f;
                    p.Fill(Role.Ink, L(x - 0.05f, y, x + 0.05f, y, 0.015f));
                }
            }
            p.Fill(Role.Light, E(bx - 0.25f, by - 0.32f, 0.12f, 0.07f).Turn(-0.6f, bx - 0.25f, by - 0.32f), 0.7f);
        });

        Def(Sym.Lute, SymKind.Long, p =>
        {
            p.Fill(Role.Wood, E(0, 0.42f, 0.48f, 0.55f), 0.62f);
            p.Fill(Role.Wood, B(0, -0.35f, 0.09f, 0.42f) | P(-0.1f, -0.75f, 0.1f, -0.75f, 0.2f, -0.98f, 0.02f, -0.98f), 0.5f);
            p.Fill(Role.Ink, C(0, 0.25f, 0.14f));
            p.Fill(Role.Cord, L(-0.04f, -0.78f, -0.06f, 0.65f, 0.015f) | L(0.04f, -0.78f, 0.06f, 0.65f, 0.015f), 0.8f);
            p.Fill(Role.Wood, B(0, 0.68f, 0.16f, 0.04f), 0.4f);
        });

        // Panpipes: seven reeds of falling length, bound side by side, their open tops in a row.
        Def(Sym.Pipe, SymKind.Plain, p =>
        {
            for (int i = 0; i < 7; i++)
            {
                float x = -0.6f + i * 0.2f, len = 1.45f - i * 0.15f, y0 = -0.75f + i * 0.06f;
                var reed = B(x, y0 + len / 2, 0.09f, len / 2, 0.04f);
                p.Fill(Role.Ink, reed.Grow(0.025f));
                p.Fill(Role.Wood, reed, 0.72f - (i % 2) * 0.08f);
                p.Fill(Role.Ink, E(x, y0 + 0.03f, 0.06f, 0.035f));
            }
            p.Fill(Role.Cord, L(-0.72f, -0.32f, 0.72f, -0.24f, 0.07f) | L(-0.72f, 0.02f, 0.72f, 0.1f, 0.06f), 0.6f);
        });

        // A hunting horn: a curved tube widening from its mouthpiece to a broad bell, bound with
        // bands, slung on a cord, and its call going out of the bell.
        Def(Sym.Bugle, SymKind.Plain, p =>
        {
            p.Fill(Role.Cord, Q(-0.55f, -0.08f, -0.1f, 0.95f, 0.35f, 0.05f, 0.04f, 0.04f), 0.55f);
            var horn = Q(-0.9f, -0.15f, -0.2f, 0.55f, 0.42f, -0.28f, 0.08f, 0.36f);
            p.Fill(Role.Ink, horn.Grow(0.03f));
            p.Fill(Role.Bone, horn, 0.75f, 0.06f);
            var bell = E(0.5f, -0.4f, 0.16f, 0.32f).Turn(-0.75f, 0.5f, -0.4f);
            p.Fill(Role.Bone, bell, 0.85f);
            p.Fill(Role.Ink, E(0.52f, -0.42f, 0.1f, 0.24f).Turn(-0.75f, 0.52f, -0.42f));
            p.Fill(Role.Gold, B(-0.55f, 0.1f, 0.05f, 0.1f).Turn(-0.8f, -0.55f, 0.1f) | B(0.08f, 0.1f, 0.07f, 0.17f).Turn(0.55f, 0.08f, 0.1f), 0.8f);
            p.Fill(Role.Gold, B(-0.9f, -0.15f, 0.06f, 0.04f).Turn(-0.4f, -0.9f, -0.15f), 0.85f);
            for (int i = 0; i < 3; i++)
                p.Fill(Role.Accent, A(0.52f, -0.42f, 0.42f + i * 0.17f, 0.035f, -Pi * 0.55f, -Pi * 0.05f), 0.8f - i * 0.15f);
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

        // A scent: three thick threads of it rising and curling, each ending in a turn of a spiral, and
        // fading as they rise. Three plain wavy lines were too thin to see.
        Def(Sym.Scent, SymKind.Plain, p =>
        {
            for (int i = -1; i <= 1; i++)
            {
                var pts = new List<float>();
                float x0 = i * 0.42f, ph = i * 1.3f;
                for (int j = 0; j <= 16; j++)
                {
                    float t = j / 16f, y = 0.92f - t * 1.36f, x = x0 + 0.17f * MathF.Sin(t * 7 + ph);
                    pts.Add(x); pts.Add(y);
                }
                // The curl at the top: a turn and a half round a point beside the thread's end.
                float ex = pts[^2], ey = pts[^1], cx = ex + 0.12f * (i == 0 ? 1 : -i), cy = ey;
                for (int j = 1; j <= 10; j++)
                {
                    float a = Pi + j * 0.45f * (i == 0 ? 1 : -i), r = 0.12f * (1 - j / 14f);
                    pts.Add(cx + MathF.Cos(a) * r * (i == 0 ? 1 : -i)); pts.Add(cy + MathF.Sin(a) * r);
                }
                var thread = Pa(0.12f - MathF.Abs(i) * 0.02f, pts.ToArray());
                p.Fill(Role.Ink, thread.Grow(0.035f));
                p.Fill(Role.Accent, thread, 0.85f - MathF.Abs(i) * 0.12f);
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

        // A riding boot from the side, toe to the right: the shaft swelling at the calf under a turned-
        // down cuff, the creases at the ankle, a strap and buckle over the instep, the rounded toe, the
        // stitched sole and the block of the heel. Square, it read as an L.
        Def(Sym.Boot, SymKind.Plain, p =>
        {
            var boot = P(-0.4f, -0.68f, 0.12f, -0.68f, 0.14f, -0.2f, 0.15f, 0.12f, 0.3f, 0.32f, 0.6f, 0.42f, 0.84f, 0.52f, 0.92f, 0.66f, 0.88f, 0.78f,
                -0.44f, 0.78f, -0.46f, 0.44f, -0.42f, 0.12f, -0.48f, -0.24f);
            var heel = P(-0.44f, 0.76f, -0.08f, 0.76f, -0.1f, 0.96f, -0.42f, 0.96f);
            var sole = B(0.22f, 0.8f, 0.68f, 0.05f, 0.04f) & B(0.42f, 0.8f, 0.52f, 0.08f);
            p.Fill(Role.Ink, (boot | heel | sole).Grow(0.035f));
            p.Fill(Role.Hide, heel, 0.32f);
            p.Fill(Role.Hide, sole, 0.3f);
            p.Fill(Role.Hide, boot, 0.6f, 0.14f);
            Sd stitches = C(-0.1f, 0.74f, 0.014f);
            for (int i = 1; i < 9; i++) stitches = stitches | C(-0.1f + i * 0.11f, 0.74f, 0.014f);
            p.Fill(Role.Ink, stitches);
            var cuff = P(-0.5f, -0.86f, 0.16f, -0.86f, 0.2f, -0.56f, -0.52f, -0.56f);
            p.Fill(Role.Ink, cuff.Grow(0.03f));
            p.Fill(Role.Hide, cuff, 0.78f, 0.06f);
            foreach (float y in new[] { 0.02f, 0.12f })
                p.Fill(Role.Ink, Q(-0.42f, y, -0.1f, y + 0.1f, 0.14f, y - 0.02f, 0.015f, 0.012f), 0.3f);
            var strap = L(-0.42f, 0.36f, 0.26f, 0.26f, 0.08f) & boot.Grow(0.02f);
            p.Fill(Role.Ink, strap.Grow(0.02f));
            p.Fill(Role.Hide, strap, 0.42f);
            var buckle = B(0.06f, 0.29f, 0.07f, 0.065f, 0.01f) - B(0.06f, 0.29f, 0.035f, 0.03f);
            p.Fill(Role.Metal, buckle, 0.82f, 0.02f);
            p.Fill(Role.Light, L(0.04f, -0.5f, 0.06f, -0.05f, 0.03f), 0.75f);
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

        // A saddle from the side, the horse's head to the right: the cantle leaning back like a chair's,
        // the long dip of the seat, the horn knob on the pommel in front, the broad skirt under them,
        // and the fender hanging forward to the stirrup. Uneven and offset: drawn even, its two ends
        // read as horns and the stirrup under the middle as a nose ring.
        Def(Sym.Saddle, SymKind.Plain, p =>
        {
            var skirt = P(-0.86f, -0.08f, 0.72f, -0.08f, 0.8f, 0.12f, 0.62f, 0.32f, -0.7f, 0.32f, -0.9f, 0.12f);
            p.Fill(Role.Ink, skirt.Grow(0.035f));
            p.Fill(Role.Hide, skirt, 0.42f);
            p.Fill(Role.Ink, Pa(0.014f, -0.8f, 0.0f, 0.66f, 0.0f, 0.72f, 0.12f, 0.58f, 0.25f, -0.66f, 0.25f, -0.82f, 0.12f, -0.8f, 0.0f));
            var seat = P(-0.84f, -0.02f, -0.92f, -0.3f, -0.9f, -0.56f, -0.78f, -0.62f, -0.66f, -0.44f, -0.42f, -0.24f, -0.1f, -0.18f,
                0.16f, -0.2f, 0.34f, -0.3f, 0.44f, -0.42f, 0.56f, -0.44f, 0.64f, -0.22f, 0.7f, -0.02f);
            var horn = T(0.5f, -0.4f, 0.6f, -0.66f, 0.07f, 0.05f) | E(0.62f, -0.7f, 0.11f, 0.06f).Turn(-0.3f, 0.62f, -0.7f);
            p.Fill(Role.Ink, (seat | horn).Grow(0.035f));
            p.Fill(Role.Hide, seat, 0.68f);
            p.Fill(Role.Hide, horn, 0.8f);
            p.Fill(Role.Hide, Q(-0.66f, -0.38f, -0.15f, -0.06f, 0.38f, -0.32f, 0.06f, 0.06f) & seat, 0.86f);
            p.Fill(Role.Ink, Q(-0.8f, -0.05f, -0.05f, 0.04f, 0.66f, -0.05f, 0.015f, 0.015f));
            var fender = P(0.02f, 0.0f, 0.34f, 0.0f, 0.44f, 0.58f, 0.36f, 0.66f, 0.18f, 0.66f, 0.12f, 0.5f);
            p.Fill(Role.Ink, fender.Grow(0.03f));
            p.Fill(Role.Hide, fender, 0.56f);
            p.Fill(Role.Ink, Pa(0.012f, 0.08f, 0.06f, 0.29f, 0.06f, 0.37f, 0.56f, 0.2f, 0.58f, 0.08f, 0.06f));
            var iron = B(0.32f, 0.78f, 0.17f, 0.1f, 0.06f) - B(0.32f, 0.76f, 0.1f, 0.05f, 0.03f);
            p.Fill(Role.Ink, iron.Grow(0.03f));
            p.Fill(Role.Wood, iron, 0.7f);
            var cinch = L(-0.46f, 0.3f, -0.44f, 0.62f, 0.06f) | R(-0.44f, 0.7f, 0.07f, 0.025f);
            p.Fill(Role.Ink, cinch.Grow(0.025f));
            p.Fill(Role.Cord, L(-0.46f, 0.3f, -0.44f, 0.62f, 0.06f), 0.5f);
            p.Fill(Role.Metal, R(-0.44f, 0.7f, 0.07f, 0.025f), 0.75f);
            p.Fill(Role.Gold, C(-0.78f, 0.12f, 0.04f) | C(0.56f, 0.12f, 0.04f) | C(-0.84f, -0.48f, 0.035f), 0.85f);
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
