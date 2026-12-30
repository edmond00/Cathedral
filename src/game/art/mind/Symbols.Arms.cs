#nullable disable
namespace Cathedral.Game.MindArt;

public static partial class Symbols
{
    static void Arms()
    {
        Def(Sym.Sword, SymKind.Long, p =>
        {
            p.Fill(Role.Metal, P(-0.1f, 0.36f, 0.1f, 0.36f, 0.1f, -0.7f, 0, -0.98f, -0.1f, -0.7f), 0.78f, 0.05f);
            p.Fill(Role.Ink, L(0, 0.3f, 0, -0.65f, 0.02f), 0.25f);
            p.Fill(Role.Gold, B(0, 0.42f, 0.38f, 0.07f, 0.03f) | C(0, 0.92f, 0.08f), 0.75f);
            p.Fill(Role.Cloth, B(0, 0.66f, 0.065f, 0.2f, 0.03f), 0.55f);
        });

        Def(Sym.Dagger, SymKind.Long, p =>
        {
            p.Fill(Role.Metal, P(-0.13f, 0.15f, 0.13f, 0.15f, 0.11f, -0.55f, 0, -0.95f, -0.11f, -0.55f), 0.8f, 0.05f);
            p.Fill(Role.Gold, Q(-0.35f, 0.05f, 0, 0.3f, 0.35f, 0.05f, 0.08f, 0.08f) | E(0, 0.85f, 0.11f, 0.09f), 0.72f);
            p.Fill(Role.Hide, B(0, 0.5f, 0.06f, 0.28f, 0.03f), 0.5f);
        });

        Def(Sym.Spear, SymKind.Long, p =>
        {
            p.Fill(Role.Wood, L(0, 0.98f, 0, -0.5f, 0.13f));
            p.Fill(Role.Metal, P(0, -0.98f, 0.19f, -0.58f, 0.06f, -0.42f, -0.06f, -0.42f, -0.19f, -0.58f), 0.78f, 0.05f);
            p.Fill(Role.Cord, B(0, -0.42f, 0.06f, 0.05f), 0.6f);
        });

        Def(Sym.Bow, SymKind.Long, p =>
        {
            p.Fill(Role.Wood, Q(0.05f, -0.95f, -0.75f, 0, 0.05f, 0.95f, 0.09f, 0.09f).Grow(0.02f), 0.6f);
            p.Fill(Role.Cord, L(0.05f, -0.92f, 0.05f, 0.92f, 0.04f), 0.75f);
            p.Fill(Role.Hide, B(-0.33f, 0, 0.06f, 0.12f), 0.5f);
        });

        Def(Sym.Arrow, SymKind.Long, p =>
        {
            p.Fill(Role.Wood, L(0, 0.9f, 0, -0.75f, 0.1f), 0.6f);
            p.Fill(Role.Metal, P(0, -0.98f, 0.17f, -0.66f, 0, -0.72f, -0.17f, -0.66f), 0.78f, 0.04f);
            p.Fill(Role.Feather, P(0, 0.5f, 0.2f, 0.6f, 0.2f, 0.98f, 0, 0.88f) | P(0, 0.5f, -0.2f, 0.6f, -0.2f, 0.98f, 0, 0.88f), 0.65f);
        });

        Def(Sym.Target, SymKind.Plain, p =>
        {
            p.Fill(Role.Paper, C(0, 0, 0.82f), 0.75f);
            p.Fill(Role.Body, R(0, 0, 0.6f, 0.15f) | C(0, 0, 0.18f), 0.6f);
            p.Fill(Role.Ink, R(0, 0, 0.35f, 0.04f));
            p.Fill(Role.Wood, L(0.15f, -0.15f, 0.72f, -0.72f, 0.06f), 0.6f);
            p.Fill(Role.Feather, P(0.68f, -0.68f, 0.9f, -0.78f, 0.82f, -0.9f) | P(0.68f, -0.68f, 0.78f, -0.9f, 0.62f, -0.88f), 0.6f);
        });

        Def(Sym.Mace, SymKind.Long, p =>
        {
            p.Fill(Role.Wood, L(0, 0.95f, 0, -0.3f, 0.16f));
            var head = C(0, -0.55f, 0.27f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Pi / 4;
                head |= T(MathF.Cos(a) * 0.2f, -0.55f + MathF.Sin(a) * 0.2f, MathF.Cos(a) * 0.42f, -0.55f + MathF.Sin(a) * 0.42f, 0.14f, 0.02f);
            }
            p.Fill(Role.Metal, head, 0.68f);
        });

        Def(Sym.Helm, SymKind.Plain, p =>
        {
            var helm = (E(0, 0.0f, 0.62f, 0.8f) & B(0, 0.08f, 0.65f, 0.72f));
            p.Fill(Role.Metal, helm, 0.68f);
            p.Fill(Role.Ink, B(0, -0.05f, 0.45f, 0.06f) | B(0, 0.35f, 0.05f, 0.3f));
            p.Fill(Role.Metal, B(0, -0.55f, 0.05f, 0.25f), 0.85f);
            p.Fill(Role.Cloth, Q(0, -0.75f, 0.45f, -1.0f, 0.75f, -0.55f, 0.14f, 0.05f), 0.6f);
        });

        Def(Sym.Shield, SymKind.Plain, p =>
        {
            var shield = B(0, -0.35f, 0.7f, 0.5f) & (C(0.62f, -0.85f, 1.8f) & C(-0.62f, -0.85f, 1.8f) | B(0, -0.6f, 0.75f, 0.3f));
            var heater = (B(0, -0.45f, 0.7f, 0.4f) | (C(-0.7f, -0.05f, 1.4f) & C(0.7f, -0.05f, 1.4f) & B(0, 0.4f, 0.75f, 0.55f)));
            p.Fill(Role.Body, heater, 0.62f);
            p.Fill(Role.Metal, (heater - heater.Grow(-0.1f)), 0.7f);
            p.Fill(Role.Accent, B(0, -0.05f, 0.1f, 0.85f) & heater.Grow(-0.1f) | B(0, -0.35f, 0.62f, 0.1f) & heater.Grow(-0.1f), 0.7f);
        });

        Def(Sym.Mail, SymKind.Plain, p =>
        {
            var shirt = P(-0.4f, -0.8f, 0.4f, -0.8f, 0.85f, -0.5f, 0.75f, 0.1f, 0.5f, 0.0f, 0.5f, 0.85f, -0.5f, 0.85f, -0.5f, 0.0f, -0.75f, 0.1f, -0.85f, -0.5f);
            p.Fill(Role.Metal, shirt, 0.55f);
            for (int r = 0; r < 8; r++)
                for (int i = -4; i <= 4; i++)
                    p.Fill(Role.Ink, R(i * 0.18f + (r % 2) * 0.09f, -0.6f + r * 0.18f, 0.06f, 0.025f) & shirt);
            p.Fill(Role.Ink, E(0, -0.8f, 0.2f, 0.1f));
        });
        // A plate gauntlet clenched: the flared cuff, the plates over the back of the hand, each finger
        // a row of small lames curled into the fist with a knuckle stud, the thumb's plates across them.
        // A fist was nine minds'; the iron one is the mind that rules by it.
        Def(Sym.Gauntlet, SymKind.Plain, p =>
        {
            var cuff = P(-0.36f, 0.42f, 0.38f, 0.42f, 0.56f, 0.98f, -0.54f, 0.98f);
            p.Fill(Role.Ink, cuff.Grow(0.04f));
            p.Fill(Role.Metal, cuff, 0.5f);
            p.Fill(Role.Gold, B(0.01f, 0.48f, 0.4f, 0.05f) | B(0.01f, 0.92f, 0.56f, 0.05f), 0.7f);
            var back = B(0.0f, 0.06f, 0.52f, 0.42f, 0.18f);
            p.Fill(Role.Ink, back.Grow(0.04f));
            p.Fill(Role.Metal, back, 0.62f, 0.12f);
            p.Fill(Role.Ink, Q(-0.48f, 0.2f, 0.0f, 0.32f, 0.5f, 0.2f, 0.03f, 0.03f) | Q(-0.48f, 0.34f, 0.0f, 0.46f, 0.5f, 0.34f, 0.03f, 0.03f), 0.2f);
            Sd lames = default, studs = default;
            for (int i = 0; i < 4; i++)
            {
                float x = -0.36f + i * 0.24f, top = -0.58f + MathF.Abs(i - 1.3f) * 0.05f, s = i == 3 ? 0.88f : 1f;
                for (int j = 0; j < 3; j++)
                {
                    var lame = B(x, top + 0.07f + j * 0.12f, 0.12f * s, 0.06f, 0.05f);
                    lames = i == 0 && j == 0 ? lame : lames | lame;
                }
                var stud = C(x, top + 0.2f, 0.04f);
                studs = i == 0 ? stud : studs | stud;
            }
            p.Fill(Role.Ink, lames.Grow(0.035f));
            p.Fill(Role.Metal, lames, 0.8f, 0.05f);
            p.Fill(Role.Gold, studs, 0.85f);
            var thumb = T(-0.62f, 0.12f, 0.14f, -0.06f, 0.2f, 0.15f);
            p.Fill(Role.Ink, thumb.Grow(0.035f));
            p.Fill(Role.Metal, thumb, 0.86f, 0.06f);
            p.Fill(Role.Ink, L(-0.36f, 0.12f, -0.33f, -0.04f, 0.025f) | L(-0.12f, 0.08f, -0.1f, -0.08f, 0.025f), 0.2f);
        });

    }
}
