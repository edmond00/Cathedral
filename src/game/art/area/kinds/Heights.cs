#nullable disable
namespace Cathedral.Game.AreaArt;

// Mountains and broken ground: tops, ridges, walls, gullies and the shelters among them.

public sealed class SummitArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.High(l, GroundKind.Rock, snow: true, horizon: 0.42f);
        l.Mound(l.W * 0.5f, 0.6f, 40, 4, GroundKind.Rock, 0.5f);
        l.Sprite(l.W * l.R.R(0.4f, 0.6f), 0.45f, new[] { " o ", "ooo", "OoO" }, 0.6f, 0.05f);   // the cairn
        l.Birds(2, 0.5f, 0.8f);
    }
}

public sealed class FalseSummitArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.2f, 0.26f), 0.3f);
        l.Relief(ReliefKind.Peaks, 12, 0.3f, snow: true);              // the real top, still above
        l.Ground(GroundKind.Rock);
        l.Boulders(4, 0.4f, 1f, 1f, snow: true);
    }
}

public sealed class RidgeArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.3f, 0.36f), 0.3f);
        l.Relief(ReliefKind.Mountains, 5, 0f, snow: true);
        l.Ground(GroundKind.Meadow, null, null, 0.55f);   // the valleys on either hand
        l.Mist(0.35f, l.Horizon);
        // The crest running away from the viewer, falling off on both sides.
        l.Ground(GroundKind.Rock, null, (x, y) => MathF.Abs(x - l.W * 0.5f) < 2 + (y - l.Horizon) * 1.1f);
        l.Boulders(3, 0.5f, 1f, 0.8f);
    }
}

public sealed class ColArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.34f, 0.4f), 0.3f);
        l.Relief(ReliefKind.Peaks, 16, 0.3f, x1: l.W * 0.38f, snow: true);
        l.Relief(ReliefKind.Peaks, 16, 0.3f, x0: l.W * 0.62f, snow: true);
        l.Ground(l.R.Chance(0.5f) ? GroundKind.Snow : GroundKind.Gravel);
        l.Scatter("\\'", 0.06f, 0.7f, 0, 0.3f, 0.2f, 1f, tag: "wind");
    }
}

public sealed class CouloirArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.15f, 0.2f, bodies: false);
        l.Ground(GroundKind.Rock, null, null, 0.6f);   // the far floor between the walls
        l.Wall(true, l.W * 0.36f, 0, 4);
        l.Wall(false, l.W * 0.64f, 0, 4);
        l.Ground(GroundKind.Snow, l.H * 0.15f, (x, y) => x > l.W * 0.3f && x < l.W * 0.7f);
    }
}

public sealed class ChuteArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.2f, 0.2f);
        l.Ground(GroundKind.Rock, null, null, 0.6f);   // the far floor between the walls
        l.Wall(true, l.W * 0.3f, 0, 7);
        l.Wall(false, l.W * 0.7f, 0, 7);
        l.Ground(GroundKind.Snow, l.H * 0.2f, (x, y) => x > l.W * 0.25f && x < l.W * 0.75f);
        l.Scatter("▪■", 0.06f, 0.8f, 0, 0.3f, 0, 1f, (x, y) => x > l.W * 0.3f && x < l.W * 0.7f, "debris");
    }
}

public sealed class CragArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.28f, 0.34f), 0.4f);
        l.Relief(ReliefKind.Mountains, 4, 0f);
        l.Ground(GroundKind.Grass, null, null, 0.7f);
        bool left = l.R.Chance(0.5f);
        l.Relief(ReliefKind.Crags, 14, 0.7f, baseY: l.H + 1, x0: left ? 0 : l.W * 0.4f, x1: left ? l.W * 0.6f : l.W);
        l.Birds(2, 0.4f, 0.7f);
    }
}

public sealed class RockArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Gravel, ReliefKind.Hills, 3);
        l.Boulder(l.W * l.R.R(0.35f, 0.65f), 0.6f, 4f);
        l.Scatter("♣%", 0.05f, 0.5f, 0.1f, 0.1f, 0.4f, 1f, tag: "lichen");
    }
}

public sealed class BoulderArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Mountains, 4);
        l.Boulders(10, 0.1f, 1f, 1.4f);
    }
}

public sealed class LedgeArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.28f, 0.34f), 0.3f);
        l.Relief(ReliefKind.Mountains, 6, 0.1f);
        l.Ground(GroundKind.Meadow, null, null, 0.6f);   // the country far below
        l.Mist(0.35f, l.Horizon);
        bool left = l.R.Chance(0.5f);
        l.Wall(left, left ? l.W * 0.3f : l.W * 0.7f, 0, 4, 1f, strata: true);
        l.Ground(GroundKind.Rock, l.H * 0.78f, (x, y) => left ? x < l.W * 0.85f : x > l.W * 0.15f);
        l.Birds(3, 0.4f, 0.75f);
    }
}

public sealed class ScreeArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.24f, 0.3f), 0.3f);
        l.Relief(ReliefKind.Crags, 10, 0.4f);
        l.Ground(GroundKind.Gravel);
        l.Scatter("▪·o", 0.15f, 0.6f, 0, 0.1f, 0.1f, 1f, tag: "stones");
        l.Boulders(3, 0.5f, 1f, 0.6f);
    }
}

public sealed class GullyArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.22f, 0.3f);
        l.Ground(GroundKind.Rock, null, null, 0.6f);   // the far floor between the walls
        l.Wall(true, l.W * 0.3f, l.H * 0.05f, 6);
        l.Wall(false, l.W * 0.7f, l.H * 0.05f, 6);
        l.Ground(GroundKind.Gravel, l.H * 0.25f, (x, y) => x > l.W * 0.2f && x < l.W * 0.8f);
        l.Boulders(3, 0.4f, 1f, 0.8f);
    }
}

public sealed class GorgeArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.18f, 0.2f);
        l.Ground(GroundKind.Rock, null, null, 0.6f);   // the far floor between the walls
        l.Wall(true, l.W * 0.32f, 0, 5, 0.9f, strata: true);
        l.Wall(false, l.W * 0.68f, 0, 5, 0.9f, strata: true);
        l.Ground(GroundKind.Rock, l.H * 0.4f, (x, y) => x > l.W * 0.2f && x < l.W * 0.8f);
        l.Water(l.River(l.W * 0.5f, l.W * 0.5f, 2, 14, 2), 0.2f, from: l.H * 0.4f);
    }
}

public sealed class RavineArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.2f, 0.3f);
        l.Ground(GroundKind.Rock, null, null, 0.6f);   // the far floor between the walls
        l.Wall(true, l.W * 0.38f, 0, 7);
        l.Wall(false, l.W * 0.62f, 0, 7);
        l.Ground(GroundKind.Moss, l.H * 0.3f, (x, y) => x > l.W * 0.25f && x < l.W * 0.75f);
        l.Trees(TreeKind.Birch, 3, 0.3f, 0.7f, 0.9f, x0: l.W * 0.35f, x1: l.W * 0.65f);
        l.Scatter("♣%", 0.1f, 0.5f, 0.15f, 0, 0.2f, 1f, tag: "ferns");
    }
}

public sealed class CleftArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.1f, 0f, 20, bodies: false);
        l.Ground(GroundKind.Rock, null, null, 0.6f);   // the far floor between the walls
        l.Wall(true, l.W * 0.44f, 0, 3, 0.8f);
        l.Wall(false, l.W * 0.56f, 0, 3, 0.8f);
        l.Ground(GroundKind.Rock, l.H * 0.6f, (x, y) => x > l.W * 0.35f && x < l.W * 0.65f);
    }
}

public sealed class ChasmArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.08f, 0f, 20, bodies: false);
        l.Ground(GroundKind.Rock, null, null, 0.6f);   // the far floor between the walls
        l.Wall(true, l.W * 0.4f, 0, 5, 0.6f, strata: true);
        l.Wall(false, l.W * 0.6f, 0, 5, 0.6f, strata: true);
        l.Ground(GroundKind.Gravel, l.H * 0.6f, (x, y) => true, 0.6f);
        l.Scatter("¬°", 0.04f, 0.5f, 0, 0.1f, 0.5f, 1f, tag: "bones");
        l.Mist(0.25f, l.H * 0.4f);
    }
}

public sealed class SlotArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.06f, 0f, 10, bodies: false);
        l.Ground(GroundKind.Rock, null, null, 0.6f);   // the far floor between the walls
        l.Wall(true, l.W * 0.47f, 0, 2, 1.1f, strata: true);
        l.Wall(false, l.W * 0.53f, 0, 2, 1.1f, strata: true);
        l.Ground(GroundKind.Sand, l.H * 0.7f, (x, y) => true);
        l.Shafts(1, 0.05f);
    }
}

public sealed class WashArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Desert(l, GroundKind.Dust, ReliefKind.Mesas, 5);
        l.Track(l.W * l.R.R(0.4f, 0.6f), l.W * l.R.R(0.2f, 0.8f), 2, 18, GroundKind.Gravel, 8);
        l.Trees(TreeKind.Shrub, 5, 0.3f, 1f, 0.9f);
    }
}

public sealed class WadiArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.3f, 0.1f);
        l.Ground(GroundKind.Rock, null, null, 0.6f);   // the far floor between the walls
        l.Wall(true, l.W * 0.2f, l.H * 0.15f, 5, 1.1f, strata: true);
        l.Wall(false, l.W * 0.8f, l.H * 0.15f, 5, 1.1f, strata: true);
        l.Ground(GroundKind.Sand);
        l.Trees(TreeKind.Acacia, 2, 0.3f, 0.8f, 1.1f, x0: l.W * 0.25f, x1: l.W * 0.75f);
        l.Scatter("oO", 0.04f, 0.5f, 0.2f, 0, 0.4f, 1f, tag: "stones");
    }
}

public sealed class AmphitheatreArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.22f, 0.2f);
        l.Relief(ReliefKind.Mesas, 14, 0.5f);
        l.Ground(GroundKind.Sand);
        l.Trees(TreeKind.Shrub, 4, 0.3f, 1f);
        l.Water(l.Pond(l.W * 0.5f, 0.3f, 8), 0.95f);
    }
}

public sealed class EyrieArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.5f, 0.6f), 0.4f);
        l.Relief(ReliefKind.Mountains, 4, 0.05f, snow: true);
        l.Ground(GroundKind.Meadow, null, null, 0.7f);              // the valley far below
        l.Mist(0.3f, l.Horizon);
        l.Ground(GroundKind.Rock, l.H * 0.8f);
        l.Sprite(l.W * l.R.R(0.4f, 0.6f), 0.4f, new[] { "\\\\//\\\\//", "(========)" }, 0.6f, 0.4f);   // the nest of sticks
        l.Birds(2, 0.2f, 0.5f);
    }
}

public sealed class BivouacArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.High(l, GroundKind.Snow, snow: true, horizon: 0.38f);
        l.Boulder(l.W * 0.3f, 0.7f, 2.4f, true);
        l.Sprite(l.W * 0.55f, 0.75f, new[] { "  /\\", " /  \\", "/____\\" }, 0.6f, 0.2f, 0.2f);   // a scrap of shelter
        if (l.Li.Dark || l.Li.Low) l.C.Glow(l.W * 0.55f, l.YAt(0.75f) - 1, 4 * l.K, 0.3f, 1, 0);
    }
}

public sealed class ShielingArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Mountains, 6, horizon: 0.38f);
        l.Hut(l.W * l.R.R(0.3f, 0.7f), 0.45f, 8, 4, lit: true);
        l.Fence(0, 0.6f, l.W, 0.65f, 10, 1.6f);
        Kit.Some(l, Kit.Goat, 3, 0.55f, 0.9f);
    }
}

public sealed class OverhangArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.5f, 0.3f);
        l.Relief(ReliefKind.Hills, 3, 0.1f);
        l.Ground(GroundKind.Dust);
        // The rock roof over the viewer, and its back wall to one side.
        var roof = l.C.Mat("overhang", Ramps.Rock, Edge.Contour, 12, bg: 1.2f);
        float o = l.R.R(0, 100);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float lip = l.H * 0.22f + (l.N.Fbm(o + x * 0.1f, 1, 3) - 0.5f) * 5 * l.K;
            if (y > lip) return;
            p.M = roof; p.L = (0.06f + 0.2f * l.N.Fbm(x * 0.3f, y * 0.4f, 2)) * l.Li.K + 0.03f; (p.Y, p.P) = l.Li.Tint(0.1f, 0.15f);
        });
        l.Wall(l.R.Chance(0.5f), l.W * 0.18f, 0, 3, 0.6f);
        l.Scatter("Ψ¥≈", 0.02f, 0.6f, 0.6f, 0.4f, 0, 0.3f, tag: "paintings");
    }
}

public sealed class BasinArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.26f, 0.32f), 0.3f);
        l.Relief(ReliefKind.Crags, 14, 0.35f, snow: true);
        l.Ground(GroundKind.Snow);
        l.Boulders(3, 0.4f, 1f, 0.8f, snow: true);
    }
}

public sealed class CorniceArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.34f, 0.4f), 0.3f);
        l.Relief(ReliefKind.Peaks, 6, 0.05f, snow: true);
        // The curl of snow overhanging the drop, seen along its length.
        bool left = l.R.Chance(0.5f);
        l.Ground(GroundKind.Snow, null, (x, y) => left ? x > l.W * 0.3f - (y - l.Horizon) * 0.3f : x < l.W * 0.7f + (y - l.Horizon) * 0.3f);
        l.Scatter("\\'", 0.06f, 0.8f, 0, 0.3f, 0.2f, 1f, tag: "spindrift");
    }
}

public sealed class NunatakArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.36f, 0.42f), 0.25f);
        l.Relief(ReliefKind.Mountains, 2, 0f, snow: true);
        l.Ground(GroundKind.Snow);
        l.Ground(GroundKind.Rock, l.YAt(0.5f), (x, y) => MathF.Abs(x - l.W * 0.5f) < (y - l.YAt(0.5f)) * 2 + 4, 1.2f);
        l.Scatter("♣·", 0.06f, 0.5f, 0, 0.2f, 0.5f, 1f, (x, y) => MathF.Abs(x - l.W * 0.5f) < 15, "lichen");
    }
}
