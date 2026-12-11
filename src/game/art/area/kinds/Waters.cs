#nullable disable
namespace Cathedral.Game.AreaArt;

// Running water, standing water, wet ground, and the shore.

public sealed class StreamArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Hills, 4, near: ReliefKind.Treeline, nearH: 3);
        var on = l.River(l.W * l.R.R(0.4f, 0.6f), l.W * l.R.R(0.25f, 0.75f), 0.4f, 7, 7);
        l.Water(on, 0.3f);
        l.Boulders(4, 0.5f, 1f, 0.6f);
        Kit.Fringe(l, "|¦'", 0.15f, 0.7f);
    }
}

public sealed class RiverArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Hills, 4, near: ReliefKind.Treeline, nearH: 3);
        l.Water(l.River(l.W * l.R.R(0.3f, 0.7f), l.W * l.R.R(0.3f, 0.7f), 4, 40, 10), 0.5f);
        l.Trees(TreeKind.Willow, 2, 0.3f, 0.7f, 1.3f, x0: 0, x1: l.W * 0.2f);
        l.Birds(3);
    }
}

public sealed class RiverbankArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Mud, ReliefKind.Treeline, 4);
        l.Water(l.Sea(0.55f, l.R.R(-0.6f, 0.6f), 2), 0.6f);
        Kit.Fringe(l, "|¦ı'", 0.3f, 0.6f);
        l.Trees(TreeKind.Willow, 2, 0.6f, 0.9f, 1.5f);
    }
}

public sealed class PoolArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Rock, ReliefKind.Crags, 4, near: ReliefKind.Treeline, nearH: 2);
        l.Water(l.Pond(l.W * l.R.R(0.4f, 0.6f), 0.55f, 18, 0.35f), 0.9f);
        l.Boulders(5, 0.4f, 1f, 0.8f);
    }
}

public sealed class PondArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Treeline, 4);
        l.Water(l.Pond(l.W * l.R.R(0.4f, 0.6f), 0.5f, 22, 0.25f), 0.95f);
        Kit.Fringe(l, "|¦ı", 0.25f, 0.65f);
        l.Scatter("o°", 0.02f, 0.6f, 0.2f, 0, 0.4f, 0.6f, tag: "lilies");
        l.Lights(8, l.Horizon, l.H, 0.6f, 0.2f);
    }
}

public sealed class LakeArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.38f, 0.44f), 0.3f);
        l.Relief(ReliefKind.Mountains, 6, 0.1f, snow: l.R.Chance(0.5f));
        l.Relief(ReliefKind.Conifers, 2, 0.4f);
        l.Ground(GroundKind.Gravel);
        l.Water(l.Sea(0.7f, l.R.R(-0.3f, 0.3f), 2), 0.9f);
        l.Birds(2, 0.3f, 0.5f);
    }
}

public sealed class TarnArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.26f, 0.32f), 0.3f);
        l.Relief(ReliefKind.Crags, 10, 0.3f, snow: true);
        l.Ground(GroundKind.Rock);
        l.Water(l.Pond(l.W * 0.5f, 0.45f, 26, 0.2f), 0.95f, 0.2f, frozen: l.R.Chance(0.3f));
        l.Boulders(4, 0.7f, 1f);
    }
}

public sealed class OxbowArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Meadow, ReliefKind.Treeline, 3);
        // The cut-off loop: a crescent of still water.
        var a = l.Pond(l.W * 0.5f, 0.5f, 26, 0.1f);
        var b = l.Pond(l.W * 0.5f, 0.42f, 18, 0.1f);
        l.Water((x, y) => a(x, y) && !b(x, y), 0.95f, 0.2f);
        Kit.Fringe(l, "|¦ı", 0.2f, 0.7f);
    }
}

public sealed class FordArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Hills, 4);
        l.Track(l.W * 0.5f, l.W * 0.5f, 1, 8, GroundKind.Gravel, 1);
        float d0 = l.R.R(0.45f, 0.55f);
        l.Water((x, y) => { float d = l.DepthAt(y); return d > d0 && d < d0 + 0.2f; }, 0.4f);
        l.Scatter("·o", 0.15f, 0.5f, 0.1f, 0.2f, d0, d0 + 0.2f, (x, y) => MathF.Abs(x - l.W * 0.5f) < 6 * l.K, "stepping stones");
    }
}

public sealed class WaterfallArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.2f, 0.25f), 0.3f);
        l.Ground(GroundKind.Rock, null, null, 0.6f);
        float fx = l.W * l.R.R(0.4f, 0.6f);
        l.Wall(true, fx - 4 * l.K, l.H * 0.15f, 3);
        l.Wall(false, fx + 4 * l.K, l.H * 0.15f, 3);
        l.Ground(GroundKind.Rock, l.H * 0.72f);
        var fall = l.C.Mat("fall", new[] { " ", ".", ":", "|", "¦", "║" }, Edge.Contour, 9, bg: 1.3f);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            if (MathF.Abs(x - fx) > 3.6f * l.K || y > l.H * 0.75f) return;
            p.M = fall; p.L = (0.4f + 0.5f * l.N.Fbm(x * 0.8f, y * 0.12f + x, 2)) * (0.4f + 0.6f * l.Li.K) + 0.1f; p.P = 0.3f; p.Y = 0.05f;
        }, fx - 4 * l.K, l.H * 0.15f, fx + 4 * l.K, l.H);
        l.Water(l.Pond(fx, 0.6f, 20, 0.2f), 0.2f);
        l.Mist(0.4f, l.H * 0.6f);
    }
}

public sealed class WellspringArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Moss, ReliefKind.Crags, 5);
        float x = l.W * l.R.R(0.4f, 0.6f);
        l.Boulder(x, 0.5f, 2f);
        l.Water(l.River(x, l.W * l.R.R(0.3f, 0.7f), 0.3f, 4, 4), 0.3f, from: l.YAt(0.5f));
        l.Scatter("♣%", 0.1f, 0.5f, 0.15f, 0, 0.5f, 1f, tag: "ferns");
    }
}

public sealed class SeepArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.25f, 0.2f);
        l.Wall(true, l.W * 0.9f, l.H * 0.1f, 4, 1f, strata: true);
        l.Ground(GroundKind.Moss, l.H * 0.78f);
        l.Scatter("'·", 0.08f, 0.7f, 0, 0.5f, 0, 1f, (x, y) => y < l.H * 0.78f && x < l.W * 0.85f, "drips");
        l.Scatter("♣%ψ", 0.15f, 0.5f, 0.2f, 0, 0, 1f, (x, y) => y > l.H * 0.5f && y < l.H * 0.78f && x < l.W * 0.85f, "maidenhair");
    }
}

public sealed class WatersideArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Flags, ReliefKind.Roofs, 4);
        l.Water(l.Sea(0.55f, 0, 0.3f), 0.7f);
        Kit.Some(l, Kit.Figure, 2, 0.6f, 0.9f, 0.6f);
        l.Sprite(l.W * l.R.R(0.2f, 0.8f), 0.4f, new[] { "\\____/" }, 0.5f, 0.3f);
    }
}

public sealed class WaterMeadowArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Meadow, ReliefKind.Treeline, 3);
        for (int i = 0; i < 5; i++)
        {
            float d = 0.2f + i * 0.17f;
            l.Water((x, y) => MathF.Abs(l.DepthAt(y) - d) < 0.012f + 0.01f * d, 0.9f);
        }
        l.Scatter("*•", 0.05f, 0.85f, 0.8f, 0, 0.4f, 1f, tag: "kingcups");
        Kit.Some(l, Kit.Cow, 2, 0.25f, 0.5f);
    }
}

public sealed class FenArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Reeds, ReliefKind.None, horizon: 0.5f, clouds: 0.6f);
        l.Water(l.Pond(l.W * l.R.R(0.3f, 0.7f), 0.35f, 30, 0.5f), 0.95f);
        Kit.Fringe(l, "|¦ı'", 0.45f, 0.55f);
        l.Mist(0.3f);
    }
}

public sealed class BogArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Peat, ReliefKind.Hills, 2, clouds: 0.6f);
        for (int i = 0; i < 4; i++) l.Water(l.Pond(l.R.R(0, l.W), l.R.R(0.2f, 0.9f), l.R.R(3, 8), 0.5f), 0.95f, 0.6f);
        l.Scatter("*·", 0.06f, 0.75f, 0.1f, 0.3f, 0.3f, 1f, tag: "bog cotton");
        l.Lights(5, l.Horizon, l.H, 0.3f, 0.9f);
    }
}

public sealed class MuskegArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Moss, ReliefKind.Conifers, 3);
        for (int i = 0; i < 5; i++) l.Water(l.Pond(l.R.R(0, l.W), l.R.R(0.2f, 0.9f), l.R.R(3, 7), 0.5f), 0.95f, 0.5f);
        l.Trees(TreeKind.Conifer, 7, 0.1f, 1f, 0.8f);
    }
}

public sealed class SaltmarshArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Reeds, ReliefKind.None, horizon: 0.5f);
        for (int i = 0; i < 3; i++) l.Water(l.River(l.R.R(0, l.W), l.R.R(0, l.W), 0.2f, 3, 12), 0.9f);
        l.Scatter("ψʷ", 0.15f, 0.55f, 0.1f, 0.2f, 0.3f, 1f, tag: "samphire");
        l.Birds(4, 0.3f, 0.55f);
    }
}

public sealed class MudflatArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Coast(l, GroundKind.Mud, 0.15f, 0.9f, horizon: 0.42f);
        l.Water(l.River(l.W * 0.5f, l.W * l.R.R(0.2f, 0.8f), 1, 6, 10), 0.9f);
        Kit.Some(l, Kit.Bird, 7, 0.2f, 0.9f, 0.7f);
    }
}

public sealed class EstuaryArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Coast(l, GroundKind.Sand, 0.25f, 0.7f, ReliefKind.Hills);
        l.Water(l.River(l.W * 0.5f, l.W * l.R.R(0.3f, 0.7f), 3, 18, 6), 0.7f);
        l.Ground(GroundKind.Mud, null, (x, y) => l.DepthAt(y) > 0.7f, 0.9f);
        l.Birds(4);
    }
}

public sealed class BeachArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Coast(l, GroundKind.Sand, 0.35f, 0.35f, ReliefKind.Crags);
        l.Scatter("~-", 0.12f, 0.8f, 0.1f, 0.2f, 0.33f, 0.42f, tag: "surf");
        l.Scatter("°@,", 0.02f, 0.6f, 0.3f, 0.1f, 0.5f, 1f, tag: "shells");
    }
}

public sealed class ShoreArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Coast(l, GroundKind.Rock, 0.4f, 0.3f, ReliefKind.Crags);
        l.Boulders(6, 0.4f, 1f, 1f);
        l.Scatter("~-", 0.1f, 0.85f, 0.1f, 0.2f, 0.38f, 0.48f, tag: "surf");
    }
}

public sealed class ShingleArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Coast(l, GroundKind.Gravel, 0.4f, 0.3f);
        l.Scatter("oO°", 0.08f, 0.6f, 0, 0.15f, 0.5f, 1f, tag: "pebbles");
        l.Sprite(l.W * l.R.R(0.2f, 0.8f), 0.8f, new[] { "~=__,", "‾‾‾‾‾‾" }, 0.5f, 0.3f);  // driftwood
    }
}

public sealed class SandbarArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.42f, 0.48f), 0.3f);
        l.Ground(GroundKind.Sand);
        var bar = l.Pond(l.W * 0.5f, 0.55f, 34, 0.15f);
        l.Water((x, y) => !bar(x, y), 0.7f);
        Kit.Some(l, Kit.Bird, 4, 0.5f, 0.7f, 0.7f);
    }
}

public sealed class IsletArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.4f, 0.46f), 0.3f);
        l.Ground(GroundKind.Moss);
        var isle = l.Pond(l.W * l.R.R(0.4f, 0.6f), 0.35f, 16, 0.3f);
        l.Water((x, y) => !isle(x, y) && l.DepthAt(y) < 0.75f, 0.5f);
        l.Mound(l.W * 0.5f, 0.35f, 10, 3, GroundKind.Rock);
        l.Trees(TreeKind.Conifer, 2, 0.3f, 0.36f, 1f, x0: l.W * 0.4f, x1: l.W * 0.6f);
    }
}

public sealed class HeadlandArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.3f, 0.36f), 0.4f);
        l.Ground(GroundKind.Grass);
        bool left = l.R.Chance(0.5f);
        l.Water((x, y) => left ? x > l.W * 0.55f + (y - l.Horizon) * 0.4f : x < l.W * 0.45f - (y - l.Horizon) * 0.4f, 0.4f);
        l.Scatter("ψʷ\"", 0.2f, 0.6f, 0.2f, 0, 0.6f, 1f);
        l.Birds(5, 0.3f, 0.7f);
    }
}

public sealed class HauloutArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Coast(l, GroundKind.Rock, 0.3f, 0.4f);
        Kit.Some(l, Kit.Seal, 6, 0.4f, 0.9f, 0.55f, 0.1f, 0.15f);
    }
}

public sealed class RookeryArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.3f, 0.3f);
        l.Water((x, y) => y > l.Horizon, 0.4f);
        l.Wall(l.R.Chance(0.5f), l.W * 0.55f, 0, 4, 1f, strata: true);
        l.Scatter("v^", 0.08f, 0.85f, 0, 0.1f, 0, 1f, (x, y) => true, "birds on the ledges");
        l.Birds(8, 0.1f, 0.6f);
    }
}

public sealed class PolynyaArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Snowfield(l, GroundKind.Ice, ReliefKind.None, horizon: 0.45f);
        l.Water(l.Pond(l.W * l.R.R(0.35f, 0.65f), 0.45f, 26, 0.3f), 0.8f, 0.4f);
        l.Mist(0.3f);
    }
}

public sealed class LeadArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Snowfield(l, GroundKind.Ice, ReliefKind.None, horizon: 0.45f);
        l.Water(l.River(l.W * l.R.R(0.3f, 0.7f), l.W * l.R.R(0.3f, 0.7f), 2, 14, 4), 0.85f, 0.5f);
    }
}

public sealed class ThawArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Moss, ReliefKind.Hills, 2);
        l.Water(l.Pond(l.W * 0.5f, 0.45f, 30, 0.5f), 0.95f);
        l.Scatter("▬=", 0.04f, 0.8f, 0, 0.3f, 0.3f, 0.6f, l.Pond(l.W * 0.5f, 0.45f, 30, 0.5f), "ice floating");
    }
}

public sealed class WaterholeArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Dust, ReliefKind.Hills, 2, horizon: 0.46f, clouds: 0.15f);
        l.Ground(GroundKind.Mud, null, l.Pond(l.W * 0.5f, 0.55f, 22));
        l.Water(l.Pond(l.W * 0.5f, 0.55f, 14), 0.95f, 0.3f);
        l.Trees(TreeKind.Acacia, 2, 0.1f, 0.4f, 1.3f);
        Kit.Some(l, Kit.Deer, 3, 0.4f, 0.7f, 0.55f, 0.3f);
    }
}

public sealed class OasisArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Desert(l, GroundKind.Sand, ReliefKind.Dunes, 3);
        l.Water(l.Pond(l.W * 0.5f, 0.55f, 16), 0.95f);
        l.Trees(TreeKind.Palm, 5, 0.35f, 0.75f, 1.5f, avoid: (l.W * 0.5f, 8));
    }
}

public sealed class CanalArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Hills, 2);
        float vx = l.W * l.R.R(0.4f, 0.6f);
        l.Water((x, y) => y > l.Horizon && MathF.Abs(x - vx) < 1 + 10 * l.DepthAt(y) * l.K, 0.95f);
        Kit.Rows(l, "·,ʷψ", 0.12f, 0.6f, 0.2f, vx: vx + 30 * l.K);
        l.Trees(TreeKind.Palm, 3, 0.1f, 0.5f, 1.1f);
    }
}

public sealed class DitchArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Roofs, 5);
        float vx = l.W * l.R.R(0.4f, 0.6f);
        l.Water((x, y) => y > l.Horizon && MathF.Abs(x - vx) < 1 + 16 * l.DepthAt(y) * l.K, 0.95f, 0.4f);
        Kit.Fringe(l, "|¦ı", 0.2f, 0.6f);
    }
}

public sealed class TroughArt : LandArt
{
    // The farm's water hole: a stone trough by a pond, the beasts come to drink.
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Mud, ReliefKind.Hills, 3);
        l.Water(l.Pond(l.W * l.R.R(0.3f, 0.7f), 0.4f, 14), 0.9f);
        l.Sprite(l.W * l.R.R(0.3f, 0.7f), 0.75f, new[] { "\\~~~~~~/", " ‾‾‾‾‾‾ " }, 0.65f, 0.1f);
        Kit.Some(l, Kit.Cow, 2, 0.4f, 0.7f);
    }
}
