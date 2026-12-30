#nullable disable
namespace Cathedral.Game.AreaArt;

// The outdoors of settlements: streets, squares, quays, walls.

public sealed class StreetArt : TownArt
{
    protected override void Compose(Town t)
    {
        // Down the street at a walker's height toward a spire, or from an upper window over the
        // roofs toward a dome: the setts and both rows of fronts run to one point.
        if (t.R.Chance(0.55f)) Level(t); else Above(t);
    }

    static void Level(Town t)
    {
        t.HalfWidth = 8f; t.F = t.W * 0.4f;
        t.L.Heavens(t.R.R(0.46f, 0.52f), 0.3f);
        SettlementKit.Tower(t, t.R.R(-3, 3), 40, 5, 16, 0);
        SettlementKit.Skyline(t, 34, 5, 16);
        SettlementKit.Setts(t, gutter: 0.15f);
        var l = SettlementKit.Fronts(t, true, Front.Houses, t.R.R(4f, 5f));
        var r = SettlementKit.Fronts(t, false, Front.Houses, t.R.R(4f, 5f));
        SettlementKit.Signs(t, true, l); SettlementKit.Signs(t, false, r);
        SettlementKit.Lamps(t, t.HalfWidth - 0.8f, 4, 6, 6);
        SettlementKit.Barrels(t, 0.1f, 2);
    }

    static void Above(Town t)
    {
        t.HalfWidth = 7f; t.Eye = 5f; t.F = t.W * 0.4f;
        t.L.Heavens(t.R.R(0.34f, 0.4f), 0.3f);
        SettlementKit.Tower(t, t.R.R(-4, 4), 45, 6, 22, 2);
        SettlementKit.Skyline(t, 38, 6, 16);
        SettlementKit.Setts(t, gutter: 0.15f);
        SettlementKit.Fronts(t, true, Front.Houses, 6);
        SettlementKit.Fronts(t, false, Front.Houses, 6);
        SettlementKit.Lamps(t, -t.HalfWidth + 0.8f, 4, 6, 6);
    }
}

public sealed class LaneArt : TownArt
{
    protected override void Compose(Town t)
    {
        if (t.R.Chance(0.65f)) A(t); else C(t);
    }

    static void A(Town t)
    {
        t.HalfWidth = 3.2f; t.F = t.W * 0.45f;
        t.L.Heavens(t.R.R(0.44f, 0.5f), 0.35f);
        t.L.Relief(ReliefKind.Hills, 3, 0.2f);
        t.L.Copse(true, 0.9f, t.Vx + t.W * 0.18f);
        t.L.Ground(GroundKind.Grass);
        t.L.Ground(GroundKind.Dust, null, (x, y) => MathF.Abs((x - t.Vx) * t.GroundZ(y) / t.F) < t.HalfWidth * 0.8f, 1.1f);
        SettlementKit.Ruts(t);
        SettlementKit.Fronts(t, true, Front.Houses, t.R.R(4f, 5f), 0.5f, 1.2f, 26, timber: 0.8f, gap: 0.35f);
        t.L.Trees(TreeKind.Broadleaf, 2, 0.05f, 0.25f, 1.2f, x0: t.W * 0.6f);
        t.L.LeadFence(1, height: 4.5f, spread: 0.6f);
        t.L.Near("ψ\"',", 0.3f, 0.6f, 0.4f);
    }

    static void C(Town t)
    {
        t.HalfWidth = 2.6f; t.F = t.W * 0.5f; t.Eye = 1.6f;
        t.L.Heavens(t.R.R(0.4f, 0.46f), 0.35f);
        t.L.Copse(false, 1.1f, t.Vx);
        t.L.Ground(GroundKind.Grass);
        t.L.Ground(GroundKind.Dust, null, (x, y) => MathF.Abs((x - t.Vx) * t.GroundZ(y) / t.F) < t.HalfWidth * 0.8f, 1.1f);
        SettlementKit.Ruts(t, 0.6f);
        bool left = t.R.Chance(0.5f);
        SettlementKit.Fronts(t, left, Front.Houses, 5f, 0.3f, 1.2f, 20, timber: 0.9f, gap: 0.3f);
        t.Flank(!left, Side.Hedge, 2.2f);
        t.L.Near("ψ\"',", 0.3f, 0.6f, 0.4f);
    }
}

public sealed class AlleyArt : TownArt
{
    protected override void Compose(Town t)
    {
        A(t);
    }

    static void A(Town t)
    {
        t.HalfWidth = 1.9f; t.F = t.W * 0.42f;
        t.L.Heavens(t.R.R(0.42f, 0.48f), 0.2f, bodies: false);
        SettlementKit.Skyline(t, 24, 6, 4, sunlit: true);
        SettlementKit.Setts(t, course: 0.25f, width: 0.25f, gutter: 0.12f, wet: 0.3f, shade: 0.7f);
        SettlementKit.Fronts(t, true, Front.Houses, t.R.R(8, 10), zEnd: 24, gap: 0.15f, signs: 0);
        SettlementKit.Fronts(t, false, Front.Houses, t.R.R(8, 10), zEnd: 24, gap: 0.15f, signs: 0);
        SettlementKit.Washing(t, t.R.R(5, 7), t.R.R(4.5f, 6));
        SettlementKit.Washing(t, t.R.R(10, 14), t.R.R(5, 7));
        SettlementKit.Lamps(t, -t.HalfWidth + 0.3f, 6, 9, 2, 3f);
    }

}

public sealed class RowArt : TownArt
{
    protected override void Compose(Town t)
    {
        A(t);
    }

    // A row of shops: an arcade along one side with stalls in its shade, signs hung out opposite.
    static void A(Town t)
    {
        t.HalfWidth = 6f; t.F = t.W * 0.4f;
        t.L.Heavens(t.R.R(0.44f, 0.5f), 0.3f);
        bool left = t.R.Chance(0.5f);
        SettlementKit.Tower(t, t.R.R(-3, 3), 40, 5, 15, 1);
        SettlementKit.Skyline(t, 34, 5, 16);
        SettlementKit.Setts(t, gutter: 0.12f);
        SettlementKit.Fronts(t, left, Front.Arcade, 6.5f, lit: 0.6f);
        var r = SettlementKit.Fronts(t, !left, Front.Houses, 5f, signs: 0.6f);
        SettlementKit.Signs(t, !left, r);
        float s = left ? -1 : 1;
        for (int i = 3; i >= 0; i--) SettlementKit.Stall(t, s * (t.HalfWidth - 1.6f), 6 + i * 5, 2.6f, 1.6f, i % 2 == 0);
        SettlementKit.Crowd(t, 5, -3, 3, 6, 22);
        SettlementKit.Lamps(t, -s * (t.HalfWidth - 0.6f), 4, 6, 6);
    }

}

public sealed class WalkArt : TownArt
{
    protected override void Compose(Town t)
    {
        B(t);
    }

    // An avenue: trees in two ranks running to the end, the path between them.
    static void B(Town t)
    {
        t.HalfWidth = 3f; t.F = t.W * 0.45f;
        t.L.Heavens(t.R.R(0.42f, 0.48f), 0.35f);
        t.L.Relief(ReliefKind.Hills, 3, 0.2f);
        t.L.Ground(GroundKind.Grass);
        SettlementKit.Setts(t, new[] { " ", ".", "-", "=", "≡", "▬" }, course: 0.7f, width: 1.3f, shade: 0.2f, where: (x, y) => MathF.Abs((x - t.Vx) * t.GroundZ(y) / t.F) < 1.5f);
        for (int i = 7; i >= 0; i--)
        {
            float z = 3 + i * 4;
            foreach (float sd in new[] { -1f, 1f })
                t.L.Tree(TreeKind.Broadleaf, t.ScreenX(sd * (t.HalfWidth + 0.5f), z), t.L.DepthAt(t.ScreenY(0, z)), 2.2f * 4.5f / z + 0.3f);
        }
        t.L.Near("ψ\"',", 0.3f, 0.65f, 0.35f);
    }
}

public sealed class SquareArt : TownArt
{
    protected override void Compose(Town t)
    {
        A(t);
    }

    // The square at eye level: the far side a skyline with its tower, the well, the fountain, the altar or
    // the statue in the middle, people crossing.
    static void A(Town t)
    {
        t.HalfWidth = 13; t.F = t.W * 0.4f;
        t.L.Heavens(t.R.R(0.46f, 0.52f), 0.3f);
        SettlementKit.Tower(t, t.R.R(-6, 6), 32, 6, 17, t.R.I(0, 3));
        SettlementKit.Skyline(t, 26, 6, 16);
        SettlementKit.Setts(t, course: 0.4f, width: 0.4f, shade: 0.3f);
        SettlementKit.Fronts(t, true, Front.Houses, 6, 0, 1.2f, 26);
        SettlementKit.Fronts(t, false, Front.Arcade, 6, 0, 1.2f, 26);
        int kind = t.R.I(0, 3);
        // What the place really has in it goes before what the seed would put there.
        var has = t.C.Around.Features;
        if ((has & Feature.Altar) != 0) kind = 1;
        else if ((has & Feature.Monolith) != 0) kind = 4;
        else if ((has & Feature.Statue) != 0) kind = 3;
        else if ((has & Feature.Well) != 0) kind = 0;
        else if (kind == 1 && !ReferenceEquals(t.C.Around, Surround.None)) kind = 2;      // never an altar in a real place that has none
        t.L.Notes.Add(kind switch { 0 => "the well", 1 => "the altar, " + Sign.Of(Sign.SeedOf(t.C)).Name + " over it", 3 => "the statue", 4 => "the standing stone", _ => "the fountain" });
        SettlementKit.Monument(t, t.R.R(-1.5f, 1.5f), 7.5f, kind, 1.3f);
        SettlementKit.Crowd(t, 7, -9, 9, 5, 22);
        SettlementKit.Lamps(t, -5, 5, 7, 4);
    }

}

public sealed class MarketArt : TownArt
{
    protected override void Compose(Town t)
    {
        A(t);
    }

    // An aisle between two rows of stalls running to the far side, the crowd in it.
    static void A(Town t)
    {
        t.HalfWidth = 9; t.F = t.W * 0.42f;
        t.L.Heavens(t.R.R(0.44f, 0.5f), 0.3f);
        SettlementKit.Tower(t, t.R.R(-5, 5), 36, 5, 16, t.R.I(0, 3));
        SettlementKit.Skyline(t, 30, 6, 16);
        SettlementKit.Setts(t, course: 0.4f, width: 0.4f, shade: 0.3f);
        SettlementKit.Fronts(t, true, Front.Houses, 6, 0, 1.2f, 30);
        SettlementKit.Fronts(t, false, Front.Arcade, 6, 0, 1.2f, 30);
        for (int i = 5; i >= 0; i--)
        {
            SettlementKit.Stall(t, -2.8f, 4 + i * 3.6f, 2.8f, 1.8f, i % 2 == 0);
            SettlementKit.Stall(t, 2.8f, 5.5f + i * 3.6f, 2.8f, 1.8f, i % 2 == 1);
        }
        SettlementKit.Crowd(t, 8, -1.2f, 1.2f, 4, 24, 0.3f);
    }

}

public sealed class CourtyardArt : TownArt
{
    protected override void Compose(Town t)
    {
        A(t);
    }

    // A yard shut in on three sides: a wall, an arcade, the far range in the light; the well.
    static void A(Town t)
    {
        t.HalfWidth = 7; t.F = t.W * 0.42f;
        t.L.Heavens(t.R.R(0.42f, 0.48f), 0.3f);
        SettlementKit.Skyline(t, 18, 7, 9, sunlit: true);
        SettlementKit.Setts(t, new[] { " ", ".", "-", "=", "≡", "▬" }, course: 0.9f, width: 0.9f, shade: 0.5f);
        bool left = t.R.Chance(0.5f);
        SettlementKit.Fronts(t, left, Front.Wall, 7, 0, 1.2f, 18);
        SettlementKit.Fronts(t, !left, Front.Arcade, 7, 0, 1.2f, 18);
        SettlementKit.Monument(t, t.R.R(-1, 1), 8, 0);
        SettlementKit.Barrels(t, left ? 0.85f : 0.15f, 2, 0.8f);
    }

}

public sealed class CloisterArt : TownArt
{
    protected override void Compose(Town t)
    {
        B(t);
    }

    // Down one walk of the cloister: the arcade's columns closing up, the light falling through
    // them across the floor in bands.
    static void B(Town t)
    {
        t.HalfWidth = 1.8f; t.F = t.W * 0.42f;
        bool left = t.R.Chance(0.5f);
        t.Vx = t.W * (left ? 0.62f : 0.38f); t.L.Vx = t.Vx;
        t.L.Heavens(t.R.R(0.42f, 0.48f), 0.3f);
        t.L.Ground(GroundKind.Grass, null, null, 1.1f, streaks: true);
        SettlementKit.Setts(t, new[] { " ", ".", "-", "=", "≡", "▬" }, course: 0.9f, width: 0.9f, shade: 0.5f, where: (x, y) => (x - t.Vx) * (left ? 1 : -1) < (t.HalfWidth + 0.2f) * t.F / t.GroundZ(y));
        SettlementKit.Fronts(t, left, Front.Wall, 5, 0, 1.2f, 30);
        SettlementKit.Posts(t, (left ? 1 : -1) * t.HalfWidth, 1.5f, 2.4f, 12, 3.6f, 0.45f, 0);
        SettlementKit.Fronts(t, !left, Front.Wall, 9, 0.2f, 1.2f, 30);
    }
}

public sealed class QuayArt : TownArt
{
    protected override void Compose(Town t)
    {
        B(t);
    }

    // A harbour quay: water open to the sky on one side, ships at their moorings.
    static void B(Town t)
    {
        t.HalfWidth = 3.5f; t.F = t.W * 0.42f; t.Eye = 1.4f;
        bool left = t.R.Chance(0.5f);
        int ws = left ? 1 : -1;
        t.Vx = t.W * (left ? 0.4f : 0.6f); t.L.Vx = t.Vx;
        t.L.Heavens(t.R.R(0.5f, 0.56f), 0.35f);
        t.L.Relief(ReliefKind.Hills, 2.5f, 0.1f, x0: left ? t.Vx : 0, x1: left ? t.W : t.Vx);
        SettlementKit.Masts(t, ws * 3.5f, 6, 6, 5);
        SettlementKit.Setts(t, course: 0.6f, width: 0.9f, shade: 0.35f);
        SettlementKit.Water(t, ws, 1f, 1.2f);
        SettlementKit.Fronts(t, left, Front.Warehouse, t.R.R(6, 8), 0, 1.2f, 50, lit: 0.5f);
        SettlementKit.Bollards(t, ws * 0.7f, 2.5f, 4, 8);
        SettlementKit.Barrels(t, left ? 0.12f : 0.88f, 2, 0.9f);
        t.L.Birds(4);
    }

}

public sealed class DockArt : TownArt
{
    protected override void Compose(Town t)
    {
        if (t.R.Chance(0.5f)) A(t); else B(t);
    }

    // A jetty running out over open water to the vanishing point.
    static void A(Town t)
    {
        t.HalfWidth = 1.4f; t.F = t.W * 0.45f; t.Eye = 1.8f;
        t.L.Heavens(t.R.R(0.48f, 0.54f), 0.35f);
        t.L.Relief(ReliefKind.Hills, 2, 0.05f);
        SettlementKit.Masts(t, 4.5f, 8, 9, 3);
        SettlementKit.Masts(t, -5f, 12, 9, 2);
        SettlementKit.Water(t, 1, 0.01f, 1.0f, coping: false);
        SettlementKit.Water(t, -1, 0.01f, 1.0f, coping: false);
        var planks = new[] { " ", ".", "-", "=", "≡", "▬" };
        SettlementKit.Setts(t, planks, course: 0.35f, width: 5f, shade: 0.3f, bright: 1.4f, yT: 0.55f, where: (x, y) => MathF.Abs((x - t.Vx) * t.GroundZ(y) / t.F) < t.HalfWidth);
        SettlementKit.Bollards(t, -t.HalfWidth, 2.2f, 3, 9, 1.2f);
        SettlementKit.Bollards(t, t.HalfWidth, 2.2f, 3, 9, 1.2f);
        t.L.Birds(3);
    }

    // The basin: a quay along one side, boats and ships tied up in the water beside it.
    static void B(Town t)
    {
        t.HalfWidth = 2.5f; t.F = t.W * 0.42f; t.Eye = 2.2f;
        bool left = t.R.Chance(0.5f);
        int ws = left ? 1 : -1;
        t.Vx = t.W * (left ? 0.34f : 0.66f); t.L.Vx = t.Vx;
        t.L.Heavens(t.R.R(0.46f, 0.52f), 0.35f);
        SettlementKit.Masts(t, ws * 3f, 4, 5, 6);
        SettlementKit.Setts(t, new[] { " ", ".", "-", "=", "≡", "▬" }, course: 0.35f, width: 5f, shade: 0.3f);
        SettlementKit.Water(t, ws, 0.8f, 1.0f);
        SettlementKit.Fronts(t, left, Front.Warehouse, 7, 0, 1.2f, 50);
        SettlementKit.Bollards(t, ws * 0.5f, 2.5f, 3.5f, 8);
        SettlementKit.Post(t, left ? 0.92f : 0.08f);
        t.L.Birds(3);
    }
}

public sealed class ShipyardArt : TownArt
{
    protected override void Compose(Town t)
    {
        A(t);
    }

    // Down the slip from the stern: the hull's ribs standing open to the sky, closing up toward
    // the bow and the water beyond, the keel the line the eye runs down.
    static void A(Town t)
    {
        t.HalfWidth = 3f; t.F = t.W * 0.42f; t.Eye = 2.4f;
        t.L.Heavens(t.R.R(0.5f, 0.56f), 0.35f);
        t.L.Relief(ReliefKind.Hills, 2.5f, 0.1f);
        SettlementKit.Water(t, 1, 0.01f, 0.5f, coping: false);
        SettlementKit.Water(t, -1, 0.01f, 0.5f, coping: false);
        float zw = t.R.R(22, 30);
        t.L.Ground(GroundKind.Mud, null, (x, y) => t.GroundZ(y) < zw);
        float side = t.R.R(1.6f, 2.4f) * (t.R.Chance(0.5f) ? 1 : -1);
        SettlementKit.Setts(t, new[] { " ", ".", "-", "=", "≡", "▬" }, course: 0.5f, width: 6f, shade: 0.3f,
            where: (x, y) => t.GroundZ(y) < zw && MathF.Abs((x - t.Vx) * t.GroundZ(y) / t.F - side) < 1.6f);
        Ribs(t, 7f, 1.8f, 9, 1.7f, side);
        SettlementKit.Posts(t, -side * 1.4f, 3f, 2.2f, 5, 1.1f, 0.45f, 3);
        SettlementKit.Barrels(t, side > 0 ? 0.12f : 0.88f, 2, 1.1f);
        t.L.Scatter("~,'", 0.06f, 0.5f, 0.5f, 0, 0.6f, 1f, tag: "shavings");
        t.L.Birds(3);
    }

    // Ribs as U-shaped frames across a keel at X = 0 running from depth z0, every dz.
    static void Ribs(Town t, float z0, float dz, int n, float beam, float side = 0)
    {
        var rib = t.C.Mat("ribs", new[] { ".", ":" }, Edge.Linear, 9, bg: 0.6f);
        bool day = !t.Li.Dark;
        float l = (day ? 0.25f : 0.12f) * (0.4f + 0.6f * t.Li.K) + 0.05f;
        for (int i = n - 1; i >= 0; i--)
        {
            float z = z0 + i * dz;
            float b = beam * (1 - MathF.Pow(i / (float)n, 2) * 0.6f), h = 3.2f;
            float X0 = side;
            float px = 0, py = 0;
            for (int k = 0; k <= 12; k++)
            {
                float a = MathF.PI * k / 12f;
                float X = X0 - MathF.Cos(a) * b, Y = h - MathF.Sin(a) * (h - 0.4f) - (k == 0 || k == 12 ? 0 : 0);
                Y = 0.4f + (h - 0.4f) * MathF.Pow(MathF.Abs(MathF.Cos(a)), 0.6f);
                float x = t.ScreenX(X, z), y = t.ScreenY(Y, z);
                if (k > 0) t.C.Line(rib, px, py, x, y, MathF.Max(0.4f, 0.14f * t.F / z), l, day ? 0.5f : 0.2f, day ? 0.05f : 0.4f);
                px = x; py = y;
            }
        }
        // The keel and the stocks under it.
        t.C.Line(rib, t.ScreenX(side, z0), t.ScreenY(0.4f, z0), t.ScreenX(side, z0 + n * dz), t.ScreenY(0.4f, z0 + n * dz), MathF.Max(0.5f, 0.2f * t.F / z0), l, 0.5f, 0.05f);
    }
}

public sealed class RopewalkArt : TownArt
{
    protected override void Compose(Town t)
    {
        A(t);
    }

    // The ropes laid out down the walk on trestles, running together far off as the crop's rows do.
    static void A(Town t)
    {
        t.HalfWidth = 2.8f; t.F = t.W * 0.45f;
        t.L.Heavens(t.R.R(0.44f, 0.5f), 0.3f);
        t.L.Relief(ReliefKind.Hills, 2.5f, 0.1f);
        t.L.Ground(GroundKind.Dust);
        bool left = t.R.Chance(0.5f);
        SettlementKit.Fronts(t, left, Front.Arcade, 3.4f, 0, 1.2f, 60, lit: 0.2f, timber: 0, signs: 0);
        t.L.LeadFence(left ? 1 : -1, height: 3.5f, spread: 0.7f);
        for (int i = -1; i <= 1; i++) SettlementKit.Posts(t, i * 0.9f, 2.5f, 3.2f, 14, 1.1f, 0.18f, 3);
        Ropes(t, new[] { -1.05f, -0.75f, 0.75f, 1.05f, -0.15f, 0.15f }, 1.0f);
    }

    static void Ropes(Town t, float[] xs, float Y)
    {
        var rope = t.C.Mat("ropes", new[] { "~" }, Edge.Linear, 10);
        bool day = !t.Li.Dark;
        foreach (float X in xs)
            t.C.Line(rope, t.ScreenX(X, 1.2f), t.ScreenY(Y, 1.2f), t.ScreenX(X, 80), t.ScreenY(Y, 80), 0.35f, (day ? 0.75f : 0.3f) * (0.4f + 0.6f * t.Li.K) + 0.05f, day ? (t.Li.Low ? 0.95f : 0.6f) : 0.2f, day ? 0 : 0.4f);
    }
}

public sealed class FishmarketArt : TownArt
{
    protected override void Compose(Town t)
    {
        A(t);
    }

    // Stalls of fish along the harbour's edge, the water and the boats beside them.
    static void A(Town t)
    {
        t.HalfWidth = 4f; t.F = t.W * 0.42f;
        bool left = t.R.Chance(0.5f);
        int ws = left ? 1 : -1;
        t.Vx = t.W * (left ? 0.42f : 0.58f); t.L.Vx = t.Vx;
        t.L.Heavens(t.R.R(0.48f, 0.54f), 0.4f);
        SettlementKit.Masts(t, ws * 3.5f, 7, 6, 4);
        SettlementKit.Setts(t, new[] { " ", ".", "-", "=", "≡", "▬" }, course: 0.8f, width: 0.9f, wet: 0.45f, shade: 0.3f);
        SettlementKit.Water(t, ws, 1f, 1.2f);
        SettlementKit.Fronts(t, left, Front.Arcade, 5, 0, 1.2f, 50, lit: 0.4f);
        for (int i = 4; i >= 0; i--) SettlementKit.Stall(t, -ws * 1.6f, 3 + i * 3.6f, 2.2f, 1.4f, i % 2 == 0);
        t.L.Birds(6, 0.2f, 0.8f);
    }

}

public sealed class GatewayArt : TownArt
{
    protected override void Compose(Town t)
    {
        A(t);
    }

    // In the gate's mouth: the arch overhead and its dark wall frame the road going out, bright.
    static void A(Town t)
    {
        t.HalfWidth = 3f; t.F = t.W * 0.45f;
        t.L.Heavens(t.R.R(0.5f, 0.56f), 0.35f);
        t.L.Relief(ReliefKind.Hills, 4, 0.15f);
        t.L.Copse(t.R.Chance(0.6f), 1f);
        t.L.Ground(GroundKind.Grass);
        t.L.Ground(GroundKind.Dust, null, (x, y) => MathF.Abs((x - t.Vx) * t.GroundZ(y) / t.F) < 1.6f, 1.1f);
        SettlementKit.Ruts(t, 0.7f);
        t.L.LeadFence(t.R.Chance(0.5f) ? -1 : 1, height: 4, spread: 0.5f);
        SettlementKit.ArchFrame(t, t.R.R(0.27f, 0.32f), 0.5f);
        SettlementKit.Lamps(t, -2.5f, 1.6f, 4, 1, 2.6f, true);
    }

}

public sealed class GatefrontArt : TownArt
{
    protected override void Compose(Town t)
    {
        if (t.R.Chance(0.5f)) A(t); else B(t);
    }

    // The road up to the gate: the wall across the picture, the gatehouse at the end of the ruts.
    static void A(Town t)
    {
        t.HalfWidth = 3f; t.F = t.W * 0.45f;
        t.L.Heavens(t.R.R(0.48f, 0.54f), 0.3f);
        Behind(t);
        float z = t.R.R(12, 16);
        SettlementKit.Skyline(t, z, 5, 60, 0.5f, wall: true);
        Gatehouse(t, z - 0.5f);
        t.L.Ground(GroundKind.Grass);
        t.L.Ground(GroundKind.Dust, null, (x, y) => MathF.Abs((x - t.Vx) * t.GroundZ(y) / t.F) < 1.8f && t.GroundZ(y) < z, 1.1f);
        SettlementKit.Ruts(t, 0.7f);
        t.L.Near("ψ\"',", 0.3f, 0.6f, 0.35f);
    }

    // From further off and lower: the wall long across the land, the road climbing to its gate.
    static void B(Town t)
    {
        t.HalfWidth = 3f; t.F = t.W * 0.5f; t.Eye = 1.2f;
        t.Vx = t.W * t.R.R(0.4f, 0.6f); t.L.Vx = t.Vx;
        t.L.Heavens(t.R.R(0.52f, 0.58f), 0.3f);
        Behind(t);
        float z = t.R.R(22, 28);
        SettlementKit.Skyline(t, z, 6, 80, 0.45f, wall: true);
        Gatehouse(t, z - 0.5f);
        t.L.Ground(GroundKind.Grass);
        t.L.Ground(GroundKind.Dust, null, (x, y) => MathF.Abs((x - t.Vx) * t.GroundZ(y) / t.F) < 1.8f && t.GroundZ(y) < z, 1.1f);
        SettlementKit.Ruts(t, 0.7f);
        SettlementKit.Posts(t, -3.2f, 2, 3, 6, 1.5f, 0.35f, 2);
        SettlementKit.Posts(t, 3.2f, 3.5f, 3, 6, 1.5f, 0.35f, 2);
    }

    // What rises behind the wall: the keep and towers of the place, or a town's roofs.
    static void Behind(Town t)
    {
        if (t.L.LandmarkPending) t.L.Landmark(t.Vx + t.W * t.C.Sub("keep").R(-0.18f, 0.18f), 1f);
        else t.L.Relief(ReliefKind.Roofs, 3, 0.2f);
    }

    static void Gatehouse(Town t, float z)
    {
        SettlementKit.Tower(t, -3.2f, z, 3, 9, 1);
        SettlementKit.Tower(t, 3.2f, z, 3, 9, 1);
        var m = t.C.Mat("gatearch", Ramps.Stone, Edge.Contour, 5, bg: 0.8f);
        var dark = t.C.Mat("gatemouth", new[] { " ", " ", ".", ":" }, Edge.Contour, 6, bg: 0.4f);
        float x0 = t.ScreenX(-1.8f, z), x1 = t.ScreenX(1.8f, z), yb = t.ScreenY(0, z), yt = t.ScreenY(7, z), ys = t.ScreenY(3, z);
        var (fl, fy, fp) = t.L.Far(1f);
        float cx = (x0 + x1) / 2, hw = (x1 - x0) / 2 * 0.62f;
        t.C.Paint((float x, float y, ref Px p) =>
        {
            float u = (x - cx) / hw, v = (ys - y) / (hw * 0.6f);
            bool mouth = MathF.Abs(u) < 1 && (y > ys || u * u + v * v < 1);
            if (mouth)
            {
                p.M = dark; p.L = 0.04f; p.Y = 0.1f; p.P = 0.3f;
                if (t.Li.Dark || t.Li.Low) { p.L = 0.3f + 0.4f * MathF.Max(0, 1 - MathF.Abs(u)); p.Y = 1; p.P = 0; }
                return;
            }
            p.M = m; p.L = fl * 0.35f + 0.03f; p.Y = fy * 0.3f; p.P = MathF.Max(fp * 0.6f, t.Li.Dark ? 0.55f : 0.1f);
        }, x0, yt, x1, yb);
        SettlementKit.Lamps(t, -2.1f, z - 0.4f, 1, 1, 3.6f, true);
        SettlementKit.Lamps(t, 2.1f, z - 0.4f, 1, 1, 3.6f, true);
    }
}

public sealed class WallfootArt : TownArt
{
    protected override void Compose(Town t)
    {
        if (t.R.Chance(0.5f)) A(t); else B(t);
    }

    // At the foot of the curtain wall: it towers on one side and runs away to the vanishing point.
    static void A(Town t)
    {
        t.HalfWidth = 2.5f; t.F = t.W * 0.42f;
        bool left = t.R.Chance(0.5f);
        t.Vx = t.W * (left ? 0.6f : 0.4f); t.L.Vx = t.Vx;
        t.L.Heavens(t.R.R(0.44f, 0.5f), 0.35f);
        t.L.Relief(ReliefKind.Hills, 3, 0.2f, x0: left ? t.Vx : 0, x1: left ? t.W : t.Vx);
        t.L.Landmark(t.Vx + (left ? -1 : 1) * t.W * 0.12f, MathF.Max(0.85f, t.C.Around.Near));
        t.L.Ground(GroundKind.Grass);
        SettlementKit.Ruts(t, 0.5f, 0.18f);
        SettlementKit.Fronts(t, left, Front.Wall, 11, 0, 1.2f, 80, lit: 0.3f);
        SettlementKit.Posts(t, (left ? -1 : 1) * (t.HalfWidth + 0.4f), 6, 14, 4, 14, 2.6f, 0, 0.25f);
        t.L.Scatter("¬°", 0.02f, 0.5f, 0, 0.1f, 0.3f, 1f, tag: "rubble");
        t.L.Near("ψ\"',", 0.3f, 0.6f, 0.35f);
    }

    // The wall with a ditch of still water at its foot that gives it back.
    static void B(Town t)
    {
        t.HalfWidth = 3f; t.F = t.W * 0.42f;
        bool left = t.R.Chance(0.5f);
        int ws = left ? -1 : 1;
        t.Vx = t.W * (left ? 0.62f : 0.38f); t.L.Vx = t.Vx;
        t.L.Heavens(t.R.R(0.42f, 0.48f), 0.35f);
        t.L.Relief(ReliefKind.Hills, 3, 0.2f, x0: left ? t.Vx : 0, x1: left ? t.W : t.Vx);
        t.L.Landmark(t.Vx + (left ? -1 : 1) * t.W * 0.12f, MathF.Max(0.85f, t.C.Around.Near));
        t.L.Ground(GroundKind.Grass);
        SettlementKit.Fronts(t, left, Front.Wall, 10, 1.5f, 1.2f, 80, lit: 0.3f);
        SettlementKit.Water(t, ws, 0.6f, 0.9f, t.HalfWidth + 1.5f, false);
        t.L.Near("ψ\"',", 0.3f, 0.6f, 0.35f);
    }
}

public sealed class RampartArt : TownArt
{
    protected override void Compose(Town t)
    {
        t.L.NoLandmark();   // on the walls or within them: the place is all round, not on the skyline
        A(t);
    }

    // Along the wall walk: the parapets' merlons closing up toward a tower, the land beyond.
    static void A(Town t)
    {
        t.HalfWidth = 2.2f; t.F = t.W * 0.45f;
        t.L.Heavens(t.R.R(0.44f, 0.5f), 0.35f);
        t.L.Relief(ReliefKind.Hills, 4, 0.1f);
        t.L.Ground(GroundKind.Grass);
        SettlementKit.Tower(t, 0, 30, 5, 9, 1);
        SettlementKit.Setts(t, new[] { " ", ".", "-", "=", "≡", "▬" }, course: 0.7f, width: 0.8f, shade: 0.4f);
        SettlementKit.Fronts(t, true, Front.Wall, 1.3f, 0, 1.2f, 30);
        SettlementKit.Fronts(t, false, Front.Wall, 1.3f, 0, 1.2f, 30);
        SettlementKit.Figure(t, t.R.R(-0.8f, 0.8f), t.R.R(9, 14));
        t.L.Birds(3);
    }

}

public sealed class BattlementsArt : TownArt
{
    protected override void Compose(Town t)
    {
        t.L.NoLandmark();   // on the walls or within them: the place is all round, not on the skyline
        B(t);
    }

    // Along the battlement: the parapet's merlons closing up, a sentry and his brazier.
    static void B(Town t)
    {
        t.HalfWidth = 1.8f; t.F = t.W * 0.45f;
        bool left = t.R.Chance(0.5f);
        t.Vx = t.W * (left ? 0.62f : 0.38f); t.L.Vx = t.Vx;
        t.L.Heavens(t.R.R(0.44f, 0.5f), 0.4f);
        t.L.Relief(ReliefKind.Mountains, 4, 0.05f);
        t.L.Relief(ReliefKind.Hills, 2.5f, 0.3f);
        SettlementKit.Setts(t, new[] { " ", ".", "-", "=", "≡", "▬" }, course: 0.7f, width: 0.8f, shade: 0.5f);
        SettlementKit.Fronts(t, left, Front.Wall, 1.4f, 0, 1.2f, 14);
        SettlementKit.Figure(t, (left ? 1 : -1) * 0.6f, t.R.R(6, 9));
        SettlementKit.Lamps(t, (left ? -1 : 1) * 0.8f, 4.5f, 5, 1, 1.4f, true);
        t.L.Birds(4, 0.3f, 0.9f);
    }
}

public sealed class ParadeArt : TownArt
{
    protected override void Compose(Town t)
    {
        t.L.NoLandmark();   // on the walls or within them: the place is all round, not on the skyline
        A(t);
    }

    // The ground drawn up in ranks: files of figures running to the far wall, as the crop's rows.
    static void A(Town t)
    {
        t.HalfWidth = 14; t.F = t.W * 0.42f;
        t.L.Heavens(t.R.R(0.44f, 0.5f), 0.3f);
        SettlementKit.Tower(t, t.R.R(-6, 6), 34, 6, 15, 1);
        SettlementKit.Skyline(t, 28, 6, 30, 0.45f, wall: true);
        t.L.Ground(GroundKind.Gravel);
        SettlementKit.Fronts(t, true, Front.Wall, 6, 0, 1.2f, 28);
        SettlementKit.Fronts(t, false, Front.Wall, 6, 0, 1.2f, 28);
        Ranks(t, 4, 4, 7, 1.4f, 1.8f);
    }

    static void Ranks(Town t, int files, int ranks, float z0, float dx, float dz)
    {
        var banner = t.C.Mat("banner", new[] { " ", ".", ":", "▒", "▓" }, Edge.Contour, 11, bg: 1.6f);
        for (int r = ranks - 1; r >= 0; r--)
            for (int f = 0; f < files; f++)
            {
                float X = (f - (files - 1) / 2f) * dx, Z = z0 + r * dz;
                SettlementKit.Figure(t, X, Z, 1.75f, 1f, r == 0 && f == 0 ? 0.8f : 0f);
            }
        // The standard at the head of the column, purple.
        float bx = t.ScreenX(-(files - 1) / 2f * dx - 0.8f, z0), by = t.ScreenY(3.2f, z0), bb = t.ScreenY(0, z0);
        t.C.Line(banner, bx, bb, bx, by, MathF.Max(0.35f, 0.08f * t.F / z0), 0.3f, 0.2f, 0.2f);
        t.C.Rect(banner, bx, by, bx + 0.9f * t.F / z0, by + 0.7f * t.F / z0, (x, y) => (t.Li.Dark ? 0.3f : 0.65f) * (0.4f + 0.6f * t.Li.K), 0.05f, 0.9f);
    }
}

public sealed class OutworksArt : TownArt
{
    protected override void Compose(Town t)
    {
        B(t);
    }

    // Along the palisade: the stakes running away beside a ditch to the vanishing point.
    static void B(Town t)
    {
        t.HalfWidth = 2f; t.F = t.W * 0.45f;
        bool left = t.R.Chance(0.5f);
        t.Vx = t.W * (left ? 0.62f : 0.38f); t.L.Vx = t.Vx;
        t.L.Heavens(t.R.R(0.44f, 0.5f), 0.35f);
        SettlementKit.Skyline(t, 40, 5, 60, 0.4f, wall: true);
        t.L.Ground(GroundKind.Grass);
        SettlementKit.Water(t, left ? -1 : 1, 1.2f, 0.8f, 3f, false);
        SettlementKit.Posts(t, (left ? -1 : 1) * 3.3f, 1.6f, 0.9f, 40, 2.4f, 0.32f, 2, 0.2f);
        SettlementKit.Ruts(t, 0.5f, 0.18f);
    }

    static void Stakes(Town t, float z)
    {
        for (float X = -14; X <= 14; X += 0.75f) SettlementKit.Posts(t, X, z, 1, 1, 2f, 0.3f, 2, 0.2f);
    }
}

public sealed class RoofArt : TownArt
{
    protected override void Compose(Town t)
    {
        B(t);
    }

    // Lower: among the chimneys, the roofs close around, the slope underfoot dropping away.
    static void B(Town t)
    {
        t.HalfWidth = 6; t.F = t.W * 0.4f; t.Eye = 8;
        t.L.Heavens(t.R.R(0.38f, 0.44f), 0.4f);
        SettlementKit.Tower(t, t.R.R(-6, 6), 40, 5, 22, t.R.I(0, 3));
        for (int i = 2; i >= 0; i--) SettlementKit.Skyline(t, 16 + i * 8, 7f, 30, 0.3f + 0.1f * (2 - i));
        SettlementKit.Fronts(t, true, Front.Houses, 8.5f, 0, 6, 30, lit: 0.4f, signs: 0);
        RoofUnderfoot(t);
        t.L.Birds(3, 0.4f, 0.7f);
    }

    // The slope of tiles the viewer is on, from the foot of the picture to a ridge line.
    static void RoofUnderfoot(Town t)
    {
        var roof = t.C.Mat("roof", t.R.Chance(0.5f) ? Ramps.Tile : Ramps.Thatch, Edge.Contour, 10, bg: 1.3f);
        float ridge = t.H * t.R.R(0.68f, 0.76f), tilt = t.R.R(-0.12f, 0.12f);
        float side = SettlementKit.SunSide(t);
        bool day = !t.Li.Dark;
        t.C.Paint((float x, float y, ref Px p) =>
        {
            float r = ridge + (x - t.W * 0.5f) * tilt;
            if (y < r) return;
            float k = (y - r) / (t.H - r + 1);
            float course = MathF.Abs(MathF.Sin((y - r) * 2.2f / (0.5f + k)));
            float tile = MathF.Abs(MathF.Sin(x * 1.3f / (0.6f + k) + ((int)((y - r) * 0.7f) & 1) * 1.5f));
            p.M = roof;
            p.L = ((day ? 0.25f : 0.1f) + (day ? 0.35f : 0.1f) * course * (0.7f + 0.3f * tile)) * (y < r + 0.7f ? 1.5f : 1f) * (0.4f + 0.6f * t.Li.K) + 0.03f;
            p.Y = day ? (t.Li.Low ? 0.85f : 0.45f) : 0.15f; p.P = day ? 0.05f : 0.4f;
        }, 0, t.H * 0.5f, t.W, t.H);
    }
}
