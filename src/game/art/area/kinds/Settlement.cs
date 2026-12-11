#nullable disable
namespace Cathedral.Game.AreaArt;

// The outdoors of settlements: streets, squares, quays, walls.

public sealed class StreetArt : TownArt
{
    protected override void Compose(Town t)
    {
        t.L.Heavens(t.R.R(0.36f, 0.42f), 0.3f);
        t.L.Relief(ReliefKind.Roofs, 4, 0.2f);
        t.Street(GroundKind.Cobble, 0.4f);
        t.Flank(true, Side.Houses, t.R.R(6, 9));
        t.Flank(false, Side.Houses, t.R.R(6, 9));
        t.Lamp(t.HalfWidth - 0.6f, 6);
        Kit.Put(t, Props.Barrel, -t.HalfWidth + 1, 4, 1.2f, 1.4f);
    }
}

public sealed class LaneArt : TownArt
{
    protected override void Compose(Town t)
    {
        t.HalfWidth = 3.5f;
        t.L.Heavens(t.R.R(0.38f, 0.44f), 0.35f);
        t.L.Relief(ReliefKind.Treeline, 3, 0.3f);
        t.Street(GroundKind.Dust);
        t.Flank(true, Side.Houses, t.R.R(5, 7), 0, 18);
        t.Flank(false, t.R.Chance(0.5f) ? Side.Hedge : Side.Fence, 1.6f);
        t.L.Trees(TreeKind.Broadleaf, 2, 0.05f, 0.25f, 1.2f, x0: t.W * 0.55f);
    }
}

public sealed class AlleyArt : TownArt
{
    protected override void Compose(Town t)
    {
        t.HalfWidth = 2f;
        t.L.Heavens(t.R.R(0.3f, 0.36f), 0.2f, bodies: false);
        t.Street(GroundKind.Mud, 0.3f);
        t.Flank(true, Side.Houses, t.R.R(8, 11));
        t.Flank(false, Side.Houses, t.R.R(8, 11));
        Kit.Put(t, Props.Crate, 1.2f, 3, 1, 1); Kit.Put(t, Props.Barrel, -1.2f, 5, 0.9f, 1.2f);
    }
}

public sealed class RowArt : TownArt
{
    protected override void Compose(Town t)
    {
        t.L.Heavens(t.R.R(0.38f, 0.42f), 0.3f);
        t.Street(GroundKind.Cobble);
        t.Flank(true, Side.Arcade, 6);
        t.Flank(false, Side.Houses, 7);
        Kit.Put(t, Props.Stall, -t.HalfWidth + 1.2f, 5, 2.5f, 2.4f, 0.5f);
        Kit.Put(t, Props.Bench, t.HalfWidth - 1, 3.5f, 2, 0.8f);
    }
}

public sealed class WalkArt : TownArt
{
    protected override void Compose(Town t)
    {
        t.HalfWidth = 3;
        t.L.Heavens(t.R.R(0.38f, 0.44f), 0.3f);
        t.L.Relief(ReliefKind.Treeline, 3, 0.3f);
        t.L.Ground(GroundKind.Grass);
        t.L.Track(t.Vx, t.Vx, 0.4f, 10, GroundKind.Flags, 0);
        t.Flank(true, Side.Hedge, 1.2f); t.Flank(false, Side.Hedge, 1.2f);
        for (int i = 0; i < 4; i++)
        {
            float z = 3 + i * 4;
            t.L.Menhir(t.ScreenX(-t.HalfWidth + 0.5f, z), t.L.DepthAt(t.ScreenY(0, z)), 0.9f);
            t.L.Menhir(t.ScreenX(t.HalfWidth - 0.5f, z), t.L.DepthAt(t.ScreenY(0, z)), 0.9f);
        }
    }
}

public sealed class SquareArt : TownArt
{
    protected override void Compose(Town t)
    {
        t.HalfWidth = 12;
        t.L.Heavens(t.R.R(0.38f, 0.44f), 0.3f);
        t.Street(GroundKind.Cobble);
        t.Flank(true, Side.Houses, 8, 0, 30); t.Flank(false, Side.Houses, 8, 0, 30);
        t.Closing(Side.Houses, 10, 14, 30);
        // The well or the cross in the middle.
        Kit.Put(t, new[] { new[] { " ", "┼", " " }, new[] { "[", "▒", "]" }, new[] { "[", "_", "]" } }, 0, 10, 1.6f, 3);
        t.L.Herd(Kit.Figure, 4, t.W * 0.1f, t.W * 0.9f, 0.3f, 0.7f, 0.6f);
    }
}

public sealed class MarketArt : TownArt
{
    protected override void Compose(Town t)
    {
        t.HalfWidth = 9;
        t.L.Heavens(t.R.R(0.38f, 0.44f), 0.3f);
        t.Street(GroundKind.Cobble);
        t.Flank(true, Side.Houses, 8); t.Flank(false, Side.Arcade, 6);
        for (int i = 0; i < 4; i++) Kit.Put(t, Props.Stall, -4 + (i % 2) * 7, 5 + i * 3, 3, 2.4f, 0.5f, i % 2 == 0 ? 0.3f : 0);
        t.L.Herd(Kit.Figure, 3, t.W * 0.2f, t.W * 0.8f, 0.4f, 0.8f, 0.6f);
    }
}

public sealed class CourtyardArt : TownArt
{
    protected override void Compose(Town t)
    {
        t.HalfWidth = 7;
        t.L.Heavens(t.R.R(0.3f, 0.36f), 0.3f);
        t.Street(GroundKind.Flags);
        t.Flank(true, Side.Wall, 9, 0, 16); t.Flank(false, Side.Arcade, 7, 0, 16);
        t.Closing(Side.Wall, 10, 8, 16);
        Kit.Put(t, new[] { new[] { " ", "_", " " }, new[] { "|", "‾", "|" }, new[] { "[", "_", "]" } }, 0, 7, 1.4f, 1.6f);   // the well
    }
}

public sealed class CloisterArt : TownArt
{
    protected override void Compose(Town t)
    {
        t.HalfWidth = 4;
        t.L.Heavens(t.R.R(0.3f, 0.36f), 0.3f);
        t.L.Ground(GroundKind.Grass);
        t.Flank(true, Side.Arcade, 5); t.Flank(false, Side.Arcade, 5);
        t.Closing(Side.Wall, 7, 6, 22);
        t.L.Tree(TreeKind.Broadleaf, t.Vx, 0.35f, 1.3f);
    }
}

public sealed class QuayArt : TownArt
{
    protected override void Compose(Town t)
    {
        t.L.Heavens(t.R.R(0.4f, 0.46f), 0.35f);
        t.Street(GroundKind.Flags);
        bool left = t.R.Chance(0.5f);
        t.Flank(left, Side.Houses, 8); t.Flank(!left, Side.Water, 0);
        Kit.Put(t, Props.Barrel, left ? 2 : -2, 4, 1, 1.3f); Kit.Put(t, Props.Crate, left ? 2.5f : -2.5f, 6, 1.2f, 1);
        t.L.Birds(3);
    }
}

public sealed class DockArt : TownArt
{
    protected override void Compose(Town t)
    {
        t.HalfWidth = 3;
        t.L.Heavens(t.R.R(0.4f, 0.46f), 0.35f);
        t.L.Water((x, y) => true, 0.6f);
        // The jetty running out over the water.
        t.L.Ground(GroundKind.Flags, null, (x, y) => MathF.Abs((x - t.Vx) * t.GroundZ(y) / t.F) < 1.6f, 0.9f);
        Kit.Put(t, Props.Boat, 4, 6, 4, 1); Kit.Put(t, Props.Boat, -4.5f, 9, 4, 1);
        t.L.Birds(2);
    }
}

public sealed class ShipyardArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Coast(l, GroundKind.Mud, 0.3f, 0.5f);
        // A hull on the slip, ribs open to the sky.
        float x = l.W * l.R.R(0.35f, 0.65f), b = l.YAt(0.6f), w = 18 * l.K, h = 9 * l.K;
        var rib = l.C.Mat("ribs", Ramps.Wood, Edge.Linear, 9);
        for (int i = 0; i <= 8; i++)
        {
            float rx = x - w / 2 + w * i / 8f, rh = h * MathF.Sin(MathF.PI * (0.15f + 0.7f * i / 8f));
            l.C.Line(rib, rx, b, rx + (i - 4) * 0.4f, b - rh, 0.6f, 0.4f * l.Li.K + 0.08f, 0.4f, l.Li.P);
        }
        l.C.Line(rib, x - w / 2, b, x + w / 2, b, 0.8f, 0.35f * l.Li.K + 0.08f, 0.4f, l.Li.P);
        l.Scatter("~,'", 0.06f, 0.5f, 0.5f, 0, 0.6f, 1f, tag: "shavings");
    }
}

public sealed class RopewalkArt : TownArt
{
    protected override void Compose(Town t)
    {
        t.HalfWidth = 2.5f;
        t.L.Heavens(t.R.R(0.4f, 0.46f), 0.3f);
        t.Street(GroundKind.Dust);
        t.Flank(true, Side.Arcade, 3.2f); t.Flank(false, Side.Fence, 1.2f);
        var rope = t.C.Mat("ropes", new[] { "~" }, Edge.Linear, 10);
        for (int i = 0; i < 3; i++)
        {
            float X = -1 + i, Y = 1 + 0.1f * i;
            t.C.Line(rope, t.ScreenX(X, 1.5f), t.ScreenY(Y, 1.5f), t.ScreenX(X, 60), t.ScreenY(Y, 60), 0.3f, 0.5f * t.Li.K + 0.1f, 0.4f);
        }
    }
}

public sealed class FishmarketArt : TownArt
{
    protected override void Compose(Town t)
    {
        t.HalfWidth = 7;
        t.L.Heavens(t.R.R(0.4f, 0.46f), 0.4f);
        t.Street(GroundKind.Flags, 0.5f);
        t.Flank(true, Side.Arcade, 5); t.Flank(false, Side.Water, 0);
        for (int i = 0; i < 3; i++) Kit.Put(t, new[] { new[] { "_", "_", "_" }, new[] { "[", "<°><", "]" }, new[] { "|", "`", "|" } }, -3, 4 + i * 4, 3, 1.4f, 0.2f, 0.3f);
        t.L.Birds(5);
    }
}

public sealed class GatewayArt : TownArt
{
    protected override void Compose(Town t)
    {
        t.L.Heavens(t.R.R(0.4f, 0.46f), 0.3f);
        t.Street(GroundKind.Cobble);
        t.Flank(true, Side.Wall, 8, 0, 8); t.Flank(false, Side.Wall, 8, 0, 8);
        // The arch overhead, the road out beyond it.
        var arch = t.C.Mat("arch", Ramps.Stone, Edge.Contour, 12, bg: 1.1f);
        float z = 8, x0 = t.ScreenX(-t.HalfWidth, z), x1 = t.ScreenX(t.HalfWidth, z), yt = t.ScreenY(9, z), ys = t.ScreenY(5, z);
        t.C.Paint((float x, float y, ref Px p) =>
        {
            float u = (x - (x0 + x1) / 2) / ((x1 - x0) / 2), v = (y - ys) / (ys - yt);
            bool open = x > x0 && x < x1 && (y > ys || u * u + v * v < 1);
            if (open || y > t.ScreenY(0, z)) return;
            p.M = arch; p.L = (0.12f + 0.25f * t.N.Fbm(x * 0.4f, y * 0.4f, 2)) * t.Li.K + 0.04f; (p.Y, p.P) = t.Li.Tint(0.1f, 0.1f);
        }, 0, 0, t.W, t.ScreenY(0, z));
        t.Lamp(-t.HalfWidth + 0.5f, 7);
    }
}

public sealed class GatefrontArt : TownArt
{
    protected override void Compose(Town t)
    {
        t.L.Heavens(t.R.R(0.4f, 0.46f), 0.3f);
        t.L.Relief(ReliefKind.Hills, 3, 0.1f);
        t.Street(GroundKind.Dust);
        t.Closing(Side.Wall, 12, 18, 14);
        Kit.Put(t, new[] { new[] { "╔", "═", "╗" }, new[] { "║", " ", "║" }, new[] { "║", "▒", "║" } }, 0, 14.5f, 6, 7);   // the gate
        t.Lamp(-4, 13); t.Lamp(4, 13);
    }
}

public sealed class WallfootArt : TownArt
{
    protected override void Compose(Town t)
    {
        t.L.Heavens(t.R.R(0.3f, 0.36f), 0.3f);
        t.L.Ground(GroundKind.Grass);
        bool left = t.R.Chance(0.5f);
        t.Flank(left, Side.Wall, 12); t.Flank(!left, Side.Hedge, 1.2f, 3);
        t.L.Scatter("¬°", 0.02f, 0.5f, 0, 0.1f, 0.3f, 1f, tag: "rubble");
    }
}

public sealed class RampartArt : TownArt
{
    protected override void Compose(Town t)
    {
        t.HalfWidth = 2.2f;
        t.L.Heavens(t.R.R(0.36f, 0.42f), 0.35f);
        t.L.Relief(ReliefKind.Hills, 3, 0.05f);
        t.Street(GroundKind.Flags);
        t.Flank(true, Side.Wall, 1.4f); t.Flank(false, Side.Wall, 2.2f);
        t.L.Birds(3);
    }
}

public sealed class BattlementsArt : TownArt
{
    protected override void Compose(Town t)
    {
        t.HalfWidth = 2;
        t.L.Heavens(t.R.R(0.42f, 0.5f), 0.4f);
        t.L.Relief(ReliefKind.Mountains, 3, 0.05f);
        t.Street(GroundKind.Flags);
        t.Flank(t.R.Chance(0.5f), Side.Wall, 1.6f);
        t.Lamp(1.5f, 5);
        t.L.Herd(Kit.Figure, 1, t.W * 0.4f, t.W * 0.6f, 0.4f, 0.5f, 0.55f);
    }
}

public sealed class ParadeArt : TownArt
{
    protected override void Compose(Town t)
    {
        t.HalfWidth = 14;
        t.L.Heavens(t.R.R(0.4f, 0.46f), 0.3f);
        t.Street(GroundKind.Gravel);
        t.Flank(true, Side.Wall, 9, 0, 40); t.Flank(false, Side.Wall, 9, 0, 40);
        t.Closing(Side.Wall, 10, 14, 40);
        // Figures drawn up in ranks.
        for (int r = 0; r < 3; r++) for (int i = 0; i < 6; i++) t.L.Sprite(t.ScreenX(-5 + i * 2, 10 + r * 3), t.L.DepthAt(t.ScreenY(0, 10 + r * 3)), Kit.Figure, 0.6f);
    }
}

public sealed class OutworksArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.None);
        l.Relief(ReliefKind.IceWall, 6, 0.4f);   // the curtain wall beyond, squared like a wall of ice
        l.Mound(l.W * 0.5f, 0.4f, 60, 2.5f, GroundKind.Soil);
        l.Water((x, y) => MathF.Abs(l.DepthAt(y) - 0.25f) < 0.04f, 0.95f, 0.4f);
        l.Fence(-1, 0.6f, l.W + 1, 0.62f, 14, 1.8f, false, '^');   // stakes
    }
}

public sealed class RoofArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.45f, 0.52f), 0.4f);
        l.Relief(ReliefKind.Roofs, 7, 0.3f);
        l.Ground(GroundKind.Cobble, null, null, 0.6f);
        l.Relief(ReliefKind.Roofs, 5, 0.4f, baseY: l.H * 0.7f);
        // The slope of the roof underfoot, tiles or thatch.
        var roof = l.C.Mat("roof", l.R.Chance(0.5f) ? Ramps.Tile : Ramps.Thatch, Edge.Contour, 10);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float ridge = l.H * 0.72f + (x - l.W * 0.5f) * 0.15f;
            if (y < ridge) return;
            float course = MathF.Abs(MathF.Sin(y * 2.2f)) * 0.3f + 0.7f;
            p.M = roof; p.L = (0.2f + 0.25f * course * l.N.Fbm(x * 0.6f, y, 2)) * l.Li.K + 0.05f; (p.Y, p.P) = l.Li.Tint(0.35f, 0.08f);
        }, 0, l.H * 0.5f);
        l.Sprite(l.W * l.R.R(0.2f, 0.8f), 0.7f, new[] { "▄▄", "██" }, 0.4f, 0.1f);   // a chimney stack
        l.Birds(2, 0.4f, 0.7f);
    }
}
