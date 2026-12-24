#nullable disable
namespace Cathedral.Game.MindArt;

public static partial class Symbols
{
    static void Tools()
    {
        // Long things are drawn upright, haft at the foot, so that two of them cross as a saltire.

        Def(Sym.Hammer, SymKind.Long, p =>
        {
            p.Fill(Role.Wood, L(0, 0.95f, 0, -0.55f, 0.18f));
            p.Fill(Role.Metal, B(0.05f, -0.64f, 0.4f, 0.17f, 0.03f) | B(-0.38f, -0.64f, 0.08f, 0.2f, 0.03f));
        });

        Def(Sym.Anvil, SymKind.Holder, p =>
        {
            var top = P(-0.95f, -0.28f, -0.5f, -0.4f, 0.62f, -0.4f, 0.62f, -0.12f, -0.5f, -0.12f);
            var waist = P(-0.3f, -0.12f, 0.42f, -0.12f, 0.3f, 0.35f, -0.18f, 0.35f);
            var foot = P(-0.5f, 0.72f, -0.3f, 0.35f, 0.42f, 0.35f, 0.62f, 0.72f);
            p.Fill(Role.Metal, top | waist | foot | B(0.72f, -0.32f, 0.12f, 0.08f));
            p.Fill(Role.Wood, B(0.05f, 0.85f, 0.75f, 0.13f, 0.03f), 0.45f);
        }, -0.05f, -0.75f, 0.55f);

        Def(Sym.Tongs, SymKind.Long, p =>
        {
            p.Fill(Role.Metal, Pa(0.12f, -0.25f, 0.95f, 0.04f, -0.2f, 0.1f, -0.8f, 0.0f, -0.92f), 0.7f);
            p.Fill(Role.Metal, Pa(0.12f, 0.25f, 0.95f, -0.04f, -0.2f, -0.1f, -0.8f, 0.0f, -0.92f), 0.55f);
            p.Fill(Role.Metal, C(0, -0.2f, 0.07f), 0.85f);
            p.Fill(Role.Fire, E(0, -0.95f, 0.12f, 0.08f), 0.9f);
        });

        // A handsaw, upright: a broad blade tapering to its tip, big teeth cut along one edge, a closed
        // wooden grip with a hole for the hand, two rivets where they meet.
        Def(Sym.Saw, SymKind.Long, p =>
        {
            const float y0 = 0.36f, y1 = -0.95f, l0 = -0.32f, l1 = -0.14f;
            p.Fill(Role.Metal, P(l0, y0, 0.3f, y0, 0.08f, y1, l1, y1), 0.72f);
            for (int i = 0; i < 7; i++)
            {
                float y = y0 - 0.02f - i * 0.185f, x = l0 + (y0 - y) * (l1 - l0) / (y0 - y1);
                p.Fill(Role.Metal, P(x + 0.01f, y, x + 0.01f, y - 0.185f, x - 0.16f, y - 0.02f), 0.72f);
            }
            p.Fill(Role.Metal, L(0.26f, 0.3f, 0.06f, -0.9f, 0.035f), 0.95f);
            p.Fill(Role.Wood, P(-0.36f, 0.28f, 0.36f, 0.28f, 0.42f, 0.98f, -0.24f, 0.98f, -0.36f, 0.6f) - E(0.06f, 0.65f, 0.13f, 0.18f), 0.55f);
            p.Fill(Role.Gold, C(-0.16f, 0.34f, 0.05f) | C(0.18f, 0.34f, 0.05f), 0.9f);
        });

        Def(Sym.Axe, SymKind.Long, p =>
        {
            p.Fill(Role.Wood, Q(0.05f, 0.95f, -0.05f, 0.2f, 0, -0.85f, 0.18f, 0.15f));
            var head = P(0.02f, -0.75f, 0.42f, -0.95f, 0.62f, -0.6f, 0.42f, -0.25f, 0.02f, -0.45f);
            p.Fill(Role.Metal, head | B(-0.03f, -0.6f, 0.1f, 0.15f, 0.02f));
            p.Fill(Role.Light, Q(0.42f, -0.95f, 0.66f, -0.6f, 0.42f, -0.25f, 0.03f, 0.03f), 0.8f);
        });

        Def(Sym.Chisel, SymKind.Long, p =>
        {
            p.Fill(Role.Wood, B(0, 0.55f, 0.13f, 0.4f, 0.08f));
            p.Fill(Role.Metal, B(0, -0.3f, 0.1f, 0.5f) | P(-0.08f, -0.8f, 0.08f, -0.8f, 0.1f, -0.95f, -0.1f, -0.95f) | B(0, 0.15f, 0.12f, 0.05f));
        });

        Def(Sym.Needle, SymKind.Long, p =>
        {
            p.Fill(Role.Metal, T(0, -0.9f, 0, 0.95f, 0.15f, 0.02f) - E(0, -0.72f, 0.035f, 0.1f), 0.85f, 0.04f);
            p.Fill(Role.Cord, Q(0, -0.72f, 0.55f, -0.85f, 0.45f, -0.3f, 0.06f, 0.06f) | Q(0.45f, -0.3f, 0.35f, 0.2f, 0.65f, 0.5f, 0.06f, 0.06f), 0.65f);
        });

        Def(Sym.Spindle, SymKind.Long, p =>
        {
            p.Fill(Role.Wood, T(0, -0.95f, 0, 0.95f, 0.05f, 0.08f), 0.55f);
            p.Fill(Role.Cloth, E(0, -0.15f, 0.3f, 0.5f), 0.65f);
            for (int i = 0; i < 6; i++) p.Fill(Role.Ink, L(-0.28f, -0.45f + i * 0.12f, 0.28f, -0.35f + i * 0.12f, 0.02f) & E(0, -0.15f, 0.3f, 0.5f));
            p.Fill(Role.Wood, E(0, 0.62f, 0.3f, 0.08f), 0.5f);
        });

        // A weaver's shuttle: a boat of wood shod with iron points, the bobbin of weft wound in its hollow,
        // the thread running out of its side.
        Def(Sym.Shuttle, SymKind.Plain, p =>
        {
            const float a = -0.42f;
            p.Fill(Role.Cord, Q(0.1f, 0.06f, 0.35f, 0.75f, 0.95f, 0.72f, 0.04f, 0.03f), 0.75f);
            var body = P(-0.72f, 0, -0.5f, -0.22f, 0.5f, -0.22f, 0.72f, 0, 0.5f, 0.22f, -0.5f, 0.22f).Turn(a);
            p.Fill(Role.Ink, body.Grow(0.03f));
            p.Fill(Role.Wood, body, 0.62f);
            p.Fill(Role.Metal, P(-0.72f, 0, -0.98f, 0, -0.68f, -0.06f).Turn(a) | P(-0.72f, 0, -0.98f, 0, -0.68f, 0.06f).Turn(a)
                | P(0.72f, 0, 0.98f, 0, 0.68f, -0.06f).Turn(a) | P(0.72f, 0, 0.98f, 0, 0.68f, 0.06f).Turn(a), 0.85f);
            p.Fill(Role.Ink, B(0, 0, 0.36f, 0.11f, 0.03f).Turn(a));
            p.Fill(Role.Cord, B(0, 0, 0.28f, 0.08f, 0.04f).Turn(a), 0.8f);
            for (int i = -3; i <= 3; i++) p.Fill(Role.Ink, L(i * 0.07f, -0.08f, i * 0.07f + 0.03f, 0.08f, 0.012f).Turn(a));
        });

        Def(Sym.Shears, SymKind.Long, p =>
        {
            p.Fill(Role.Metal, P(-0.04f, 0.1f, -0.2f, -0.9f, 0.08f, 0.0f), 0.75f);
            p.Fill(Role.Metal, P(0.04f, 0.1f, 0.2f, -0.9f, -0.08f, 0.0f), 0.6f);
            p.Fill(Role.Metal, Q(-0.05f, 0.1f, -0.15f, 0.4f, -0.3f, 0.5f, 0.07f, 0.07f) | Q(0.05f, 0.1f, 0.15f, 0.4f, 0.3f, 0.5f, 0.07f, 0.07f)
                | R(-0.35f, 0.7f, 0.2f, 0.08f) | R(0.35f, 0.7f, 0.2f, 0.08f), 0.65f);
            p.Fill(Role.Metal, C(0, 0.05f, 0.05f), 0.9f);
        });

        Def(Sym.Knife, SymKind.Long, p =>
        {
            p.Fill(Role.Metal, P(-0.1f, 0.15f, 0.15f, 0.15f, 0.15f, -0.45f, -0.08f, -0.95f, -0.15f, -0.5f), 0.78f);
            p.Fill(Role.Wood, B(0.02f, 0.55f, 0.11f, 0.38f, 0.08f));
            p.Fill(Role.Metal, C(0.02f, 0.4f, 0.03f) | C(0.02f, 0.7f, 0.03f), 0.9f);
        });

        // A butcher's cleaver, upright: the broad square blade with its heavy spine and bright bevelled
        // edge, the hole to hang it by, and the wooden handle with its rivets. A knife was every cutting
        // mind's; the cleaver is the butcher's alone.
        Def(Sym.Cleaver, SymKind.Long, p =>
        {
            var blade = P(-0.12f, 0.12f, 0.2f, 0.12f, 0.24f, 0.02f, 0.24f, -0.92f, -0.56f, -0.86f, -0.6f, -0.78f, -0.58f, -0.02f, -0.4f, 0.12f);
            p.Fill(Role.Ink, blade.Grow(0.04f));
            p.Fill(Role.Metal, blade, 0.7f);
            p.Fill(Role.Metal, P(-0.56f, -0.86f, -0.44f, -0.86f, -0.46f, 0.0f, -0.58f, -0.02f, -0.6f, -0.78f), 0.95f, 0.02f);
            p.Fill(Role.Metal, B(0.17f, -0.4f, 0.07f, 0.5f), 0.55f, 0.03f);
            p.Fill(Role.Ink, C(0.02f, -0.7f, 0.07f));
            var handle = B(0.06f, 0.55f, 0.12f, 0.42f, 0.08f);
            p.Fill(Role.Ink, handle.Grow(0.035f));
            p.Fill(Role.Wood, handle, 0.55f);
            p.Fill(Role.Metal, C(0.06f, 0.36f, 0.04f) | C(0.06f, 0.62f, 0.04f) | C(0.06f, 0.86f, 0.04f), 0.9f);
        });

        // A thimble with a needle against it: the dome and its sides pricked all over with little
        // pits, the rolled rim at its foot; the needle leans on it, its thread trailing. A plain dome
        // reads as a cup or a bell: the pits and the needle make it the sewer's.
        Def(Sym.Thimble, SymKind.Plain, p =>
        {
            var shell = (E(-0.08f, -0.16f, 0.44f, 0.38f) & B(-0.08f, -0.3f, 0.5f, 0.24f)) | P(-0.52f, -0.16f, 0.36f, -0.16f, 0.42f, 0.62f, -0.58f, 0.62f);
            p.Fill(Role.Ink, shell.Grow(0.04f));
            p.Fill(Role.Metal, shell, 0.72f);
            Sd pits = default; bool any = false;
            for (int r = 0; r < 7; r++)
                for (int c = 0; c < 8; c++)
                {
                    float y = -0.44f + r * 0.14f, half = r == 0 ? 0.26f : 0.42f + r * 0.008f, x = -0.08f - half + (c + (r % 2) * 0.5f) * (2 * half / 7.5f);
                    var pit = C(x, y, 0.035f);
                    pits = any ? pits | pit : pit; any = true;
                }
            p.Fill(Role.Ink, pits & shell.Grow(-0.05f), 0.15f);
            var rim = E(-0.08f, 0.64f, 0.54f, 0.1f);
            p.Fill(Role.Ink, rim.Grow(0.03f));
            p.Fill(Role.Metal, rim, 0.88f);
            var needle = T(0.98f, -0.92f, 0.36f, 0.88f, 0.09f, 0.02f) - E(0.92f, -0.76f, 0.02f, 0.07f).Turn(0.34f, 0.92f, -0.76f);
            p.Fill(Role.Ink, needle.Grow(0.03f));
            p.Fill(Role.Metal, needle, 0.9f, 0.03f);
            p.Fill(Role.Cord, Q(0.92f, -0.76f, 0.5f, -0.98f, 0.3f, -0.68f, 0.05f, 0.04f) | Q(0.3f, -0.68f, 0.12f, -0.42f, -0.02f, -0.62f, 0.04f, 0.03f), 0.7f);
        });

        Def(Sym.Spade, SymKind.Long, p =>
        {
            p.Fill(Role.Wood, L(0, 0.1f, 0, -0.8f, 0.16f) | B(0, -0.88f, 0.2f, 0.06f, 0.04f));
            p.Fill(Role.Metal, P(-0.3f, 0.12f, 0.3f, 0.12f, 0.28f, 0.7f, 0, 0.95f, -0.28f, 0.7f));
            p.Fill(Role.Ink, L(0, 0.15f, 0, 0.55f, 0.025f));
        });

        Def(Sym.Sickle, SymKind.Long, p =>
        {
            p.Fill(Role.Wood, B(-0.05f, 0.7f, 0.1f, 0.26f, 0.06f));
            p.Fill(Role.Metal, A(0.15f, -0.2f, 0.55f, 0.13f, Pi * 0.35f, Pi * 1.55f) | L(-0.05f, 0.45f, -0.03f, 0.25f, 0.09f), 0.75f, 0.05f);
            p.Fill(Role.Light, A(0.15f, -0.2f, 0.47f, 0.03f, Pi * 0.6f, Pi * 1.45f), 0.8f);
        });

        // A heavy plough from the side, pulled to the right: the thick beam with its wheel at the fore
        // end, the two handles rising behind, the knife of the coulter through the beam, the broad iron
        // share and the curved mouldboard turning a slice of earth over, the furrow under it.
        Def(Sym.Plough, SymKind.Plain, p =>
        {
            p.Fill(Role.Wood, P(-0.98f, 0.78f, 0.98f, 0.78f, 0.98f, 0.98f, -0.98f, 0.98f), 0.28f);
            var handles = L(-0.36f, 0.45f, -0.9f, -0.6f, 0.13f) | L(-0.2f, 0.42f, -0.62f, -0.78f, 0.13f);
            var beam = L(-0.42f, 0.32f, 0.9f, -0.1f, 0.16f);
            var sole = B(-0.1f, 0.62f, 0.38f, 0.07f, 0.03f) | L(-0.3f, 0.3f, -0.25f, 0.6f, 0.12f);
            var wheel = R(0.76f, 0.48f, 0.24f, 0.07f) | L(0.76f, 0.24f, 0.76f, 0.72f, 0.04f) | L(0.52f, 0.48f, 1.0f, 0.48f, 0.04f) | L(0.84f, -0.05f, 0.78f, 0.3f, 0.08f);
            p.Fill(Role.Ink, (handles | beam | sole | wheel).Grow(0.035f));
            p.Fill(Role.Wood, handles, 0.52f);
            p.Fill(Role.Wood, wheel, 0.56f);
            p.Fill(Role.Wood, beam | sole, 0.7f);
            p.Fill(Role.Wood, L(-0.96f, -0.62f, -0.82f, -0.54f, 0.08f) | L(-0.69f, -0.8f, -0.55f, -0.73f, 0.08f), 0.62f);
            var coulter = T(0.3f, -0.14f, 0.42f, 0.62f, 0.1f, 0.03f);
            var share = P(0.18f, 0.56f, 0.62f, 0.72f, 0.18f, 0.76f);
            var board = P(-0.15f, 0.22f, 0.12f, 0.26f, 0.32f, 0.4f, 0.4f, 0.66f, 0.05f, 0.7f, -0.15f, 0.6f);
            p.Fill(Role.Ink, (coulter | share | board).Grow(0.035f));
            p.Fill(Role.Metal, board, 0.58f);
            p.Fill(Role.Metal, coulter | share, 0.85f);
            var slice = Q(-0.2f, 0.66f, -0.6f, 0.42f, -0.85f, 0.62f, 0.1f, 0.05f);
            p.Fill(Role.Ink, slice.Grow(0.03f));
            p.Fill(Role.Wood, slice, 0.38f);
        });

        Def(Sym.Fork, SymKind.Long, p =>
        {
            p.Fill(Role.Wood, L(0, 0.95f, 0, -0.25f, 0.16f));
            p.Fill(Role.Metal, A(0, -0.25f, 0.22f, 0.11f, 0, Pi) | L(-0.22f, -0.3f, -0.22f, -0.9f, 0.1f) | L(0, -0.3f, 0, -0.95f, 0.1f) | L(0.22f, -0.3f, 0.22f, -0.9f, 0.1f), 0.72f, 0.04f);
        });

        // A flail: the long handle and the shorter, heavier swipple hung from it by a leather link.
        Def(Sym.Flail, SymKind.Long, p =>
        {
            var handle = L(0.1f, 0.98f, 0.0f, -0.12f, 0.12f);
            var swipple = L(0.02f, -0.3f, 0.42f, -0.92f, 0.17f);
            p.Fill(Role.Ink, (handle | swipple).Grow(0.03f));
            p.Fill(Role.Wood, handle, 0.62f);
            p.Fill(Role.Wood, swipple, 0.75f);
            p.Fill(Role.Hide, R(0.0f, -0.2f, 0.08f, 0.04f) | B(0.0f, -0.08f, 0.07f, 0.05f), 0.55f);
            p.Fill(Role.Cord, B(0.07f, 0.55f, 0.08f, 0.03f) | B(0.08f, 0.7f, 0.08f, 0.03f), 0.5f);
        });

        Def(Sym.Rope, SymKind.Plain, p =>
        {
            for (int i = 0; i < 3; i++)
                p.Fill(Role.Cord, Sd.ERing(0, 0.05f - i * 0.05f, 0.62f - i * 0.12f, 0.42f - i * 0.08f, 0.13f), 0.65f - i * 0.05f, 0.06f);
            p.Fill(Role.Cord, Q(0.6f, 0.15f, 0.9f, 0.4f, 0.6f, 0.9f, 0.12f, 0.1f), 0.6f, 0.06f);
        });

        Def(Sym.Knot, SymKind.Plain, p =>
        {
            p.Fill(Role.Cord, Q(-0.95f, 0.3f, -0.3f, 0.35f, 0.05f, -0.1f, 0.15f, 0.15f) | A(0.05f, -0.35f, 0.28f, 0.15f, Pi * 0.4f, Pi * 2.1f), 0.6f, 0.06f);
            p.Fill(Role.Cord, Q(0.95f, 0.3f, 0.3f, 0.35f, -0.05f, -0.1f, 0.15f, 0.15f) | Q(-0.15f, 0.15f, 0.0f, 0.35f, 0.25f, 0.08f, 0.15f, 0.15f), 0.72f, 0.06f);
        });

        Def(Sym.Net, SymKind.Plain, p =>
        {
            var hang = E(0, -0.1f, 0.85f, 0.85f) & B(0, 0.25f, 0.9f, 0.7f);
            for (int i = -4; i <= 4; i++)
            {
                p.Fill(Role.Cord, (L(i * 0.22f - 0.6f, -0.5f, i * 0.22f + 0.6f, 0.95f, 0.04f) & hang), 0.6f, 0.02f);
                p.Fill(Role.Cord, (L(i * 0.22f + 0.6f, -0.5f, i * 0.22f - 0.6f, 0.95f, 0.04f) & hang), 0.6f, 0.02f);
            }
            p.Fill(Role.Wood, L(-0.95f, -0.45f, 0.95f, -0.45f, 0.1f));
            p.Fill(Role.Bone, C(-0.5f, 0.55f, 0.08f) | C(0.4f, 0.4f, 0.08f), 0.7f);
        });

        Def(Sym.Pick, SymKind.Long, p =>
        {
            p.Fill(Role.Wood, L(0, 0.95f, 0, -0.55f, 0.17f));
            p.Fill(Role.Metal, Q(-0.85f, -0.35f, -0.4f, -0.8f, 0, -0.72f, 0.06f, 0.22f) | Q(0.85f, -0.35f, 0.4f, -0.8f, 0, -0.72f, 0.06f, 0.22f));
        });

        Def(Sym.Hook, SymKind.Long, p =>
        {
            p.Fill(Role.Cord, L(0, -0.95f, 0, -0.55f, 0.09f), 0.55f);
            p.Fill(Role.Metal, R(0, -0.6f, 0.08f, 0.05f) | L(0, -0.52f, 0, 0.35f, 0.12f) | A(-0.25f, 0.35f, 0.25f, 0.12f, 0, Pi * 1.05f) | T(-0.5f, 0.35f, -0.5f, 0.05f, 0.12f, 0.01f), 0.72f, 0.04f);
        });

        Def(Sym.Bucket, SymKind.Holder, p =>
        {
            p.Fill(Role.Metal, A(0, -0.2f, 0.62f, 0.06f, Pi, Pi * 2), 0.6f);
            p.Fill(Role.Wood, P(-0.62f, -0.2f, 0.62f, -0.2f, 0.48f, 0.85f, -0.48f, 0.85f));
            p.Fill(Role.Metal, B(0, -0.05f, 0.6f, 0.05f) | B(0, 0.6f, 0.52f, 0.05f), 0.55f);
            p.Fill(Role.Water, E(0, -0.2f, 0.58f, 0.08f), 0.7f);
        }, 0, -0.55f, 0.45f);

        Def(Sym.Yoke, SymKind.Plain, p =>
        {
            p.Fill(Role.Wood, Q(-0.95f, -0.15f, 0, -0.55f, 0.95f, -0.15f, 0.14f, 0.14f));
            foreach (float s in new[] { -1f, 1f })
            {
                p.Fill(Role.Cord, L(s * 0.82f, -0.12f, s * 0.82f, 0.25f, 0.04f), 0.5f);
                p.Fill(Role.Wood, P(s * 0.82f - 0.25f, 0.25f, s * 0.82f + 0.25f, 0.25f, s * 0.82f + 0.2f, 0.85f, s * 0.82f - 0.2f, 0.85f), 0.55f);
                p.Fill(Role.Water, E(s * 0.82f, 0.27f, 0.24f, 0.05f), 0.7f);
            }
        });

        // A ladle: a deep round bowl and its long handle, hooked at the end to hang it by.
        Def(Sym.Ladle, SymKind.Long, p =>
        {
            var handle = L(0.08f, 0.38f, -0.08f, -0.8f, 0.09f) | A(0.02f, -0.82f, 0.1f, 0.06f, Pi, Pi * 2f);
            var bowl = (C(0.12f, 0.45f, 0.42f) & B(0.12f, 0.7f, 0.5f, 0.27f)) | E(0.12f, 0.45f, 0.42f, 0.1f);
            p.Fill(Role.Ink, (handle | bowl).Grow(0.03f));
            p.Fill(Role.Metal, handle, 0.7f);
            p.Fill(Role.Metal, bowl, 0.62f);
            p.Fill(Role.Metal, E(0.12f, 0.45f, 0.36f, 0.07f), 0.35f);
            p.Fill(Role.Metal, E(0.12f, 0.45f, 0.3f, 0.05f), 0.8f);
        });

        Def(Sym.Mortar, SymKind.Holder, p =>
        {
            p.Fill(Role.Wood, Q(0.15f, -0.25f, 0.5f, -0.6f, 0.62f, -0.95f, 0.16f, 0.11f), 0.6f);
            p.Fill(Role.Stone, (E(0, 0.0f, 0.68f, 0.68f) & B(0, 0.3f, 0.7f, 0.3f)) | B(0, 0.7f, 0.38f, 0.14f, 0.05f), 0.6f);
            p.Fill(Role.Ink, E(0, -0.02f, 0.62f, 0.09f));
        }, 0, -0.35f, 0.42f);

        Def(Sym.Brush, SymKind.Long, p =>
        {
            p.Fill(Role.Wood, T(0, 0.95f, 0, -0.2f, 0.11f, 0.15f));
            p.Fill(Role.Metal, B(0, -0.28f, 0.08f, 0.1f), 0.7f);
            p.Fill(Role.Fur, Q(0, -0.35f, -0.12f, -0.7f, 0.05f, -0.98f, 0.24f, 0.03f), 0.62f);
            p.Fill(Role.Body, E(0.03f, -0.9f, 0.05f, 0.09f), 0.7f);
        });

        // A magnifying glass: a true ring of brass round the glass, the light caught on the glass in an
        // arc, the neck and its ferrules, and a turned wooden handle with a knob. Ruled, not drawn by hand.
        Def(Sym.Lens, SymKind.Plain, p =>
        {
            const float cx = -0.18f, cy = -0.18f;
            var handle = T(0.34f, 0.34f, 0.84f, 0.84f, 0.15f, 0.12f) | C(0.88f, 0.88f, 0.1f);
            var neck = L(0.2f, 0.2f, 0.36f, 0.36f, 0.12f);
            var ring = R(cx, cy, 0.58f, 0.14f);
            p.Fill(Role.Ink, (handle | neck | ring).Grow(0.035f));
            p.Fill(Role.Wood, handle, 0.6f, 0.1f);
            foreach (float t in new[] { 0.48f, 0.7f })
                p.Fill(Role.Ink, L(t + 0.09f, t - 0.09f, t - 0.09f, t + 0.09f, 0.016f), 0.3f);
            p.Fill(Role.Metal, neck, 0.7f, 0.04f);
            p.Fill(Role.Metal, L(0.33f, 0.24f, 0.24f, 0.33f, 0.04f) | L(0.4f, 0.31f, 0.31f, 0.4f, 0.04f), 0.9f, 0.02f);
            p.Fill(Role.Glass, C(cx, cy, 0.52f), 0.4f, 0.06f);
            p.Fill(Role.Gold, ring, 0.78f, 0.06f);
            p.Fill(Role.Ink, R(cx, cy, 0.52f, 0.012f), 0.3f);
            p.Fill(Role.Light, A(cx, cy, 0.38f, 0.065f, -Pi * 0.95f, -Pi * 0.6f), 0.92f);
            p.Fill(Role.Light, C(cx - 0.2f, cy - 0.32f, 0.04f), 0.95f);
        });

        Def(Sym.Mirror, SymKind.Plain, p =>
        {
            p.Fill(Role.Gold, E(0, -0.2f, 0.52f, 0.68f) | B(0, 0.62f, 0.09f, 0.3f, 0.05f) | C(0, 0.95f, 0.1f), 0.7f);
            p.Fill(Role.Glass, E(0, -0.2f, 0.42f, 0.58f), 0.5f);
            p.Fill(Role.Light, L(-0.25f, -0.4f, -0.05f, -0.68f, 0.05f) | L(-0.18f, -0.15f, 0.08f, -0.52f, 0.04f), 0.85f);
        });

        Def(Sym.Comb, SymKind.Plain, p =>
        {
            p.Fill(Role.Bone, B(0, -0.45f, 0.85f, 0.2f, 0.1f), 0.75f);
            for (int i = 0; i < 13; i++)
            {
                float x = -0.78f + i * 0.13f;
                p.Fill(Role.Bone, B(x, 0.15f, 0.035f, 0.45f, 0.02f), 0.7f);
            }
        });

        // A scourge: a bound grip and five knotted thongs swung out from its head. A single lash is a thin
        // line and is gone at the size it is played; five, knotted, are a whip at a glance.
        Def(Sym.Whip, SymKind.Plain, p =>
        {
            const float hx = -0.22f, hy = -0.28f;
            float[] ends = { -0.62f, 0.86f, -0.18f, 0.94f, 0.26f, 0.86f, 0.62f, 0.64f, 0.88f, 0.3f };
            for (int i = 0; i < ends.Length; i += 2)
            {
                float ex = ends[i], ey = ends[i + 1];
                // Each thong bows a little, as if still swinging.
                float cx = (hx + ex) / 2 + (ey - hy) * 0.12f, cy = (hy + ey) / 2 - (ex - hx) * 0.12f;
                p.Fill(Role.Hide, Q(hx, hy, cx, cy, ex, ey, 0.14f, 0.1f), 0.7f, 0.04f);
                // Knotted twice: halfway, and at its end.
                float mx = 0.25f * hx + 0.5f * cx + 0.25f * ex, my = 0.25f * hy + 0.5f * cy + 0.25f * ey;
                p.Fill(Role.Hide, C(mx, my, 0.09f), 0.8f, 0.04f);
                p.Fill(Role.Hide, C(ex, ey, 0.12f), 0.82f, 0.05f);
            }
            // The grip, bound, with a ring where the thongs are tied and a knob at its end.
            p.Fill(Role.Wood, L(-0.82f, -0.86f, hx, hy, 0.24f), 0.55f);
            for (int i = 1; i < 6; i++)
            {
                float t = i / 6.5f, x = -0.82f + (hx + 0.82f) * t, y = -0.86f + (hy + 0.86f) * t;
                p.Fill(Role.Ink, L(x - 0.1f, y + 0.09f, x + 0.1f, y - 0.09f, 0.03f));
            }
            p.Fill(Role.Metal, C(hx, hy, 0.15f), 0.75f);
            p.Fill(Role.Metal, C(-0.86f, -0.9f, 0.12f), 0.7f);
        });

        // A mantrap set and open, seen from a little above: the two jaws laid flat round the pan make
        // one flattened ring, their teeth standing up from it all round (a jaw's teeth point at the
        // other jaw when shut, so at the sky when open), the far ones dimmer behind the pan, the near
        // ones bright before it; the long leaf springs out to each side, and the chain to its stake.
        // Drawn standing up, a ring of teeth facing each other, it read as a mouth or a wheel.
        Def(Sym.Trap, SymKind.Plain, p =>
        {
            const float cy = 0.18f, rx = 0.66f, ry = 0.4f;
            // The springs: a long loop of flat iron out to each side and back, bent round at its end.
            Sd springs = default;
            foreach (float s in new[] { -1f, 1f })
            {
                var spring = (Sd.ERing(s * 0.66f, cy + 0.3f, 0.3f, 0.11f, 0.1f) - B(s * 0.36f, cy + 0.3f, 0.1f, 0.2f)).Turn(-s * 0.35f, s * 0.66f, cy + 0.3f);
                springs = s < 0 ? spring : springs | spring;
            }
            p.Fill(Role.Ink, springs.Grow(0.04f));
            p.Fill(Role.Metal, springs, 0.5f);
            Sd farTeeth = default, nearTeeth = default; bool anyF = false, anyN = false;
            const int n = 9;
            for (int i = 0; i < n; i++)
            {
                float a = (i + 0.25f) * Pi * 2 / n, x = MathF.Cos(a) * rx, y = cy + MathF.Sin(a) * ry;
                float h = 0.42f, w = 0.13f;
                var tooth = P(x - w, y + 0.04f, x + w, y + 0.04f, x, y - h);
                if (MathF.Sin(a) < 0.05f) { farTeeth = anyF ? farTeeth | tooth : tooth; anyF = true; }
                else { nearTeeth = anyN ? nearTeeth | tooth : tooth; anyN = true; }
            }
            var ring = Sd.ERing(0, cy, rx, ry, 0.17f);
            var farRing = ring & B(0, cy - 0.5f, 1, 0.5f);
            var nearRing = ring & B(0, cy + 0.5f, 1, 0.5f);
            p.Fill(Role.Ink, E(0, cy, rx, ry));
            p.Fill(Role.Ink, farTeeth.Grow(0.04f) | farRing.Grow(0.04f));
            p.Fill(Role.Metal, farTeeth, 0.55f, 0.05f);
            p.Fill(Role.Metal, farRing, 0.55f);
            // The pan in the middle, and the dog that holds the jaws down across one of them.
            var pan = E(0, cy + 0.02f, 0.24f, 0.14f);
            p.Fill(Role.Metal, pan, 0.42f);
            p.Fill(Role.Metal, L(-0.62f, cy + 0.08f, -0.14f, cy + 0.04f, 0.07f), 0.6f);
            p.Fill(Role.Ink, nearRing.Grow(0.04f) | nearTeeth.Grow(0.04f));
            p.Fill(Role.Metal, nearRing, 0.8f);
            p.Fill(Role.Metal, nearTeeth, 0.92f, 0.05f);
            p.Fill(Role.Blood, P(0.0f, cy + 0.45f, 0.14f, cy + 0.45f, 0.06f, cy + 0.12f) & nearTeeth.Grow(0.01f), 0.62f);
            // The chain, link by link, to the stake driven into the ground.
            Sd chain = default;
            for (int i = 0; i < 4; i++)
            {
                float y = cy + ry + 0.12f + i * 0.09f, x = 0.42f + i * 0.08f;
                var link = i % 2 == 0 ? Sd.ERing(x, y, 0.06f, 0.05f, 0.03f) : B(x, y, 0.05f, 0.02f);
                chain = i == 0 ? link : chain | link;
            }
            var stake = P(0.66f, 0.9f, 0.86f, 0.9f, 0.78f, 1.0f, 0.74f, 1.0f) | B(0.76f, 0.9f, 0.13f, 0.035f);
            p.Fill(Role.Ink, chain.Grow(0.025f) | stake.Grow(0.025f));
            p.Fill(Role.Metal, chain, 0.62f);
            p.Fill(Role.Wood, stake, 0.5f);
        });

        // A pillory: a board on a post, split along its holes, one for the neck and one for each wrist,
        // bound with iron and shut with a lock.
        Def(Sym.Pillory, SymKind.Plain, p =>
        {
            p.Fill(Role.Wood, B(0, 0.3f, 0.12f, 0.62f), 0.66f);
            p.Fill(Role.Wood, B(0, 0.9f, 0.5f, 0.07f, 0.02f) | P(-0.12f, 0.68f, 0.12f, 0.68f, 0.3f, 0.84f, -0.3f, 0.84f), 0.55f);
            p.Fill(Role.Wood, P(-0.22f, -0.86f, 0.22f, -0.86f, 0.13f, -0.64f, -0.13f, -0.64f), 0.45f);
            var board = B(0, -0.36f, 0.94f, 0.29f, 0.03f);
            var holes = C(0, -0.36f, 0.2f) | C(-0.6f, -0.36f, 0.12f) | C(0.6f, -0.36f, 0.12f);
            p.Fill(Role.Wood, board - holes, 0.7f);
            p.Fill(Role.Ink, holes | L(-0.94f, -0.36f, 0.94f, -0.36f, 0.035f));
            p.Fill(Role.Metal, B(-0.88f, -0.36f, 0.07f, 0.31f) | B(0.88f, -0.36f, 0.07f, 0.31f), 0.6f);
            p.Fill(Role.Metal, A(0.42f, 0.0f, 0.09f, 0.035f, Pi, Pi * 2) | B(0.42f, 0.13f, 0.15f, 0.12f, 0.03f), 0.68f);
            p.Fill(Role.Ink, C(0.42f, 0.1f, 0.03f) | L(0.42f, 0.1f, 0.42f, 0.18f, 0.02f));
        });

        // A sluice: a plank gate between two stone posts, wound half up by the wheel and rack over it, the
        // water bursting out under it.
        Def(Sym.Sluice, SymKind.Plain, p =>
        {
            p.Fill(Role.Water, E(0, 0.75f, 0.98f, 0.24f) | B(0, 0.85f, 0.98f, 0.13f), 0.45f);
            for (int i = 0; i < 5; i++)
            {
                float x = -0.6f + i * 0.3f;
                p.Fill(Role.Water, Q(x, 0.38f, x + 0.12f, 0.62f, x + 0.05f + (i - 2) * 0.1f, 0.88f, 0.08f, 0.03f), 0.85f);
            }
            p.Fill(Role.Light, C(-0.5f, 0.62f, 0.05f) | C(0.1f, 0.7f, 0.04f) | C(0.55f, 0.6f, 0.05f), 0.7f);
            p.Fill(Role.Stone, B(-0.74f, 0.0f, 0.16f, 0.62f) | B(0.74f, 0.0f, 0.16f, 0.62f) | B(0, -0.66f, 0.9f, 0.08f), 0.6f);
            p.Fill(Role.Ink, L(-0.9f, -0.25f, -0.58f, -0.25f, 0.015f) | L(-0.9f, 0.15f, -0.58f, 0.15f, 0.015f) | L(0.58f, -0.1f, 0.9f, -0.1f, 0.015f) | L(0.58f, 0.3f, 0.9f, 0.3f, 0.015f));
            var gate = B(0, -0.05f, 0.56f, 0.38f);
            p.Fill(Role.Ink, gate.Grow(0.03f));
            p.Fill(Role.Wood, gate, 0.65f);
            for (int i = 1; i < 4; i++) p.Fill(Role.Ink, L(-0.56f, -0.43f + i * 0.19f, 0.56f, -0.43f + i * 0.19f, 0.02f));
            p.Fill(Role.Metal, B(0, -0.6f, 0.05f, 0.25f), 0.7f);
            p.Fill(Role.Metal, R(0, -0.82f, 0.16f, 0.04f) | L(-0.16f, -0.82f, 0.16f, -0.82f, 0.03f) | L(0, -0.98f, 0, -0.66f, 0.03f), 0.8f);
        });

        Def(Sym.Lever, SymKind.Long, p =>
        {
            p.Fill(Role.Metal, L(0.05f, 0.95f, -0.05f, -0.6f, 0.17f) | Q(-0.05f, -0.6f, -0.1f, -0.92f, 0.25f, -0.9f, 0.17f, 0.08f), 0.68f);
            p.Fill(Role.Ink, L(0.18f, -0.88f, 0.26f, -0.95f, 0.03f));
        });

        Def(Sym.Brand, SymKind.Long, p =>
        {
            p.Fill(Role.Wood, L(0, 0.95f, 0, 0.3f, 0.17f));
            p.Fill(Role.Metal, L(0, 0.3f, 0, -0.45f, 0.1f), 0.6f);
            p.Fill(Role.Fire, Pa(0.14f, -0.35f, -0.9f, -0.35f, -0.5f, 0.35f, -0.5f, 0.35f, -0.9f) | L(-0.35f, -0.7f, 0.35f, -0.7f, 0.14f), 0.95f);
            p.Glow(0, -0.7f, 0.7f, 0.35f, Hue.Gold);
        });

        Def(Sym.Gear, SymKind.Plain, p =>
        {
            var teeth = C(0, 0, 0.62f);
            for (int i = 0; i < 10; i++)
            {
                float a = i * Pi / 5;
                teeth |= B(0, -0.75f, 0.11f, 0.18f, 0.03f).Turn(a);
            }
            p.Fill(Role.Metal, teeth - C(0, 0, 0.22f), 0.68f);
            p.Fill(Role.Metal, R(0, 0, 0.42f, 0.05f), 0.45f);
        });

        Def(Sym.Dividers, SymKind.Long, p =>
        {
            p.Fill(Role.Metal, T(-0.03f, -0.75f, -0.42f, 0.95f, 0.15f, 0.02f), 0.75f);
            p.Fill(Role.Metal, T(0.03f, -0.75f, 0.42f, 0.95f, 0.15f, 0.02f), 0.6f);
            p.Fill(Role.Gold, C(0, -0.78f, 0.12f) | L(0, -0.9f, 0, -1.0f, 0.06f), 0.75f);
            p.Fill(Role.Metal, A(0, -0.78f, 0.85f, 0.04f, Pi * 0.36f, Pi * 0.64f), 0.5f);
        });

        Def(Sym.Hourglass, SymKind.Plain, p =>
        {
            p.Fill(Role.Wood, B(0, -0.85f, 0.55f, 0.08f, 0.03f) | B(0, 0.85f, 0.55f, 0.08f, 0.03f) | L(-0.48f, -0.8f, -0.48f, 0.8f, 0.07f) | L(0.48f, -0.8f, 0.48f, 0.8f, 0.07f));
            var glass = P(-0.35f, -0.76f, 0.35f, -0.76f, 0.05f, 0, 0.35f, 0.76f, -0.35f, 0.76f, -0.05f, 0);
            p.Fill(Role.Glass, glass, 0.45f);
            p.Fill(Role.Gold, P(-0.14f, -0.32f, 0.14f, -0.32f, 0.03f, -0.05f, -0.03f, -0.05f) | L(0, 0, 0, 0.5f, 0.025f) | P(-0.3f, 0.73f, 0.3f, 0.73f, 0, 0.45f), 0.8f);
        });

        Def(Sym.Scales, SymKind.Plain, p =>
        {
            p.Fill(Role.Metal, L(0, -0.75f, 0, 0.8f, 0.09f) | B(0, 0.85f, 0.35f, 0.06f, 0.03f) | L(-0.72f, -0.62f, 0.72f, -0.62f, 0.07f) | C(0, -0.78f, 0.08f), 0.7f);
            foreach (float s in new[] { -1f, 1f })
            {
                float x = s * 0.72f;
                p.Fill(Role.Cord, L(x, -0.62f, x - 0.25f, 0.1f, 0.025f) | L(x, -0.62f, x + 0.25f, 0.1f, 0.025f), 0.5f);
                p.Fill(Role.Gold, E(x, 0.12f, 0.3f, 0.12f) & B(x, 0.18f, 0.32f, 0.08f), 0.75f);
            }
        });

        Def(Sym.Abacus, SymKind.Plain, p =>
        {
            p.Fill(Role.Wood, Sd.Box(0, 0, 0.85f, 0.7f, 0.04f) - Sd.Box(0, 0, 0.72f, 0.58f));
            for (int r = 0; r < 4; r++)
            {
                float y = -0.42f + r * 0.28f;
                p.Fill(Role.Metal, L(-0.72f, y, 0.72f, y, 0.025f), 0.5f);
                int left = 2 + (r * 3) % 4;
                for (int i = 0; i < 6; i++)
                {
                    float x = i < left ? -0.6f + i * 0.17f : 0.6f - (5 - i) * 0.17f;
                    p.Fill(Role.Body, E(x, y, 0.08f, 0.1f), 0.65f);
                }
            }
        });

        Def(Sym.Wheel, SymKind.Plain, p =>
        {
            p.Fill(Role.Wood, R(0, 0, 0.78f, 0.17f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * Pi / 3;
                p.Fill(Role.Wood, L(0, 0, MathF.Cos(a) * 0.72f, MathF.Sin(a) * 0.72f, 0.09f), 0.5f);
            }
            p.Fill(Role.Metal, C(0, 0, 0.17f) | R(0, 0, 0.86f, 0.05f), 0.65f);
        });

        // An oil mill: the runner stone on its edge in the stone basin it crushes in, its axle beam
        // through the square eye to the post at the middle, oil running out of the spout.
        Def(Sym.Millstone, SymKind.Plain, p =>
        {
            p.Fill(Role.Stone, E(0, 0.66f, 0.95f, 0.22f) | B(0, 0.8f, 0.95f, 0.14f), 0.4f);
            p.Fill(Role.Stone, E(0, 0.62f, 0.8f, 0.13f), 0.2f);
            p.Fill(Role.Stone, B(0.92f, 0.72f, 0.1f, 0.05f), 0.48f);
            p.Fill(Role.Gold, C(0.98f, 0.88f, 0.045f) | P(0.94f, 0.88f, 1.0f, 0.88f, 0.98f, 0.76f), 0.85f);
            p.Fill(Role.Wood, B(-0.58f, 0.05f, 0.08f, 0.62f), 0.5f);
            var wheel = C(0.25f, 0.05f, 0.55f);
            p.Fill(Role.Ink, wheel.Grow(0.03f));
            p.Fill(Role.Stone, wheel, 0.68f);
            p.Fill(Role.Stone, R(0.25f, 0.05f, 0.42f, 0.03f) | R(0.25f, 0.05f, 0.28f, 0.025f), 0.45f);
            p.Fill(Role.Wood, L(-0.62f, -0.1f, 0.95f, -0.1f, 0.12f), 0.62f);
            p.Fill(Role.Ink, B(0.25f, 0.05f, 0.11f, 0.06f));
        });

        Def(Sym.Staff, SymKind.Long, p =>
        {
            p.Fill(Role.Wood, Q(0, 0.95f, 0.08f, 0.0f, -0.02f, -0.75f, 0.16f, 0.14f));
            p.Fill(Role.Wood, A(0.12f, -0.78f, 0.14f, 0.13f, -Pi * 1.05f, Pi * 0.1f), 0.6f);
            p.Fill(Role.Cloth, B(0, -0.2f, 0.09f, 0.1f, 0.03f), 0.6f);
            p.Fill(Role.Bone, C(0.06f, -0.38f, 0.14f) & B(0.06f, -0.45f, 0.14f, 0.09f), 0.8f);
        });

        Def(Sym.Crook, SymKind.Long, p =>
        {
            p.Fill(Role.Wood, L(0, 0.95f, 0, -0.55f, 0.16f) | A(-0.25f, -0.55f, 0.25f, 0.16f, -Pi * 1.15f, 0));
        });

        Def(Sym.Lantern, SymKind.Plain, p =>
        {
            p.Fill(Role.Metal, R(0, -0.82f, 0.12f, 0.05f) | P(-0.32f, -0.55f, 0.32f, -0.55f, 0.12f, -0.72f, -0.12f, -0.72f) | B(0, 0.72f, 0.38f, 0.08f, 0.03f), 0.6f);
            p.Fill(Role.Glass, B(0, 0.08f, 0.32f, 0.6f, 0.05f), 0.55f);
            p.Fill(Role.Metal, L(-0.32f, -0.55f, -0.32f, 0.68f, 0.06f) | L(0.32f, -0.55f, 0.32f, 0.68f, 0.06f) | L(0, -0.55f, 0, -0.25f, 0.04f), 0.65f);
            p.Fill(Role.Fire, E(0, 0.15f, 0.12f, 0.22f), 1f);
            p.Glow(0, 0.1f, 1.0f, 0.4f, Hue.Gold);
        });

        Def(Sym.Candle, SymKind.Long, p =>
        {
            p.Fill(Role.Paper, B(0, 0.3f, 0.16f, 0.55f, 0.03f) | E(-0.17f, -0.1f, 0.05f, 0.12f), 0.8f);
            p.Fill(Role.Gold, E(0, 0.9f, 0.42f, 0.08f) | B(0, 0.85f, 0.25f, 0.05f), 0.6f);
            p.Fill(Role.Ink, L(0, -0.25f, 0, -0.35f, 0.025f));
            p.Fill(Role.Fire, Q(0, -0.3f, -0.15f, -0.5f, 0, -0.85f, 0.18f, 0.01f), 1f);
            p.Glow(0, -0.55f, 0.9f, 0.45f, Hue.Gold);
        });

        Def(Sym.Key, SymKind.Long, p =>
        {
            p.Fill(Role.Gold, R(0, -0.6f, 0.26f, 0.15f) | L(0, -0.34f, 0, 0.88f, 0.15f) | B(0.15f, 0.78f, 0.14f, 0.06f) | B(0.12f, 0.56f, 0.1f, 0.05f));
            p.Fill(Role.Gold, R(0, -0.6f, 0.13f, 0.03f), 0.5f);
        });

        Def(Sym.Lock, SymKind.Plain, p =>
        {
            p.Fill(Role.Metal, A(0, -0.25f, 0.38f, 0.14f, Pi, Pi * 2) | L(-0.38f, -0.25f, -0.38f, 0.05f, 0.14f) | L(0.38f, -0.25f, 0.38f, 0.05f, 0.14f), 0.62f);
            p.Fill(Role.Gold, B(0, 0.42f, 0.6f, 0.45f, 0.1f), 0.68f);
            p.Fill(Role.Ink, C(0, 0.32f, 0.1f) | P(-0.06f, 0.35f, 0.06f, 0.35f, 0.09f, 0.65f, -0.09f, 0.65f));
        });

        Def(Sym.Bell, SymKind.Plain, p =>
        {
            var bell = P(-0.32f, -0.55f, 0.32f, -0.55f, 0.42f, 0.25f, 0.75f, 0.62f, -0.75f, 0.62f, -0.42f, 0.25f) | E(0, -0.55f, 0.32f, 0.2f);
            p.Fill(Role.Gold, bell, 0.72f);
            p.Fill(Role.Gold, R(0, -0.82f, 0.1f, 0.06f) | B(0, 0.62f, 0.78f, 0.06f, 0.03f), 0.55f);
            p.Fill(Role.Metal, C(0.12f, 0.78f, 0.12f), 0.65f);
            p.Fill(Role.Bone, A(0, 0.1f, 1.0f, 0.04f, -Pi * 0.18f, Pi * 0.0f) | A(0, 0.1f, 1.0f, 0.04f, Pi * 1.0f, Pi * 1.18f), 0.5f);
        });
    }
}
