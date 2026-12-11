using System;
#nullable disable
namespace Cathedral.Game.AreaArt;

// Open country: grass, heath and steppe, hills and the things that stand on them.

public sealed class MeadowArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Meadow, ReliefKind.Hills, 5, near: ReliefKind.Treeline, nearH: 2.5f);
        l.Scatter("*✿·•", 0.05f, 0.9f, 0.8f, 0, 0.3f, 1f, tag: "flowers gold");
        l.Scatter("*•∙", 0.04f, 0.8f, 0, 0.8f, 0.3f, 1f, tag: "flowers purple");
        l.Trees(TreeKind.Broadleaf, 2, 0.25f, 0.6f, 1.6f);
        l.Scatter("ψʷ\"'", 0.25f, 0.7f, 0.15f, 0, 0.85f, 1f, tag: "blades");
        l.Birds(4);
        l.Lights(10, l.Horizon, l.H);
    }
}

public sealed class GrasslandArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Hills, 3, horizon: 0.46f, clouds: 0.5f);
        l.Scatter("ψʷ\"", 0.3f, 0.65f, 0.25f, 0, 0.7f, 1f, tag: "blades");
        if (l.R.Chance(0.6f)) Kit.Some(l, Kit.Deer, 3, 0.15f, 0.4f);
        l.Birds(3);
    }
}

public sealed class GreenArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Roofs, 4, near: ReliefKind.Treeline, nearH: 2);
        l.Hut(l.W * l.R.R(0.1f, 0.3f), 0.2f, 7, 4, lit: true);
        l.Hut(l.W * l.R.R(0.7f, 0.9f), 0.15f, 6, 4, lit: true, thatch: false);
        l.Tree(TreeKind.Broadleaf, l.W * l.R.R(0.4f, 0.6f), 0.4f, 1.8f);
        l.Track(l.W * 0.5f, l.W * l.R.R(0.3f, 0.7f), 1, 6);
        Kit.Some(l, Kit.Goat, 2, 0.5f, 0.8f);
    }
}

public sealed class CommonArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Heath, ReliefKind.Hills, 4);
        l.Trees(TreeKind.Shrub, 9, 0.2f, 1f, 1.4f);
        l.Scatter("*•", 0.08f, 0.95f, 0.9f, 0, 0.4f, 1f, tag: "gorse");
        l.Track(l.W * l.R.R(0.3f, 0.7f), l.W * l.R.R(0.2f, 0.8f), 0.5f, 4, GroundKind.Dust, 6);
    }
}

public sealed class HeathArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Heath, ReliefKind.Hills, 6, clouds: 0.55f);
        l.Scatter("*%&", 0.12f, 0.7f, 0.1f, 0.7f, 0.4f, 1f, tag: "heather");
        l.Trees(TreeKind.Birch, 2, 0.2f, 0.5f, 1.2f);
        l.Boulders(2, 0.4f, 0.9f, 0.8f);
        l.Mist(0.25f);
    }
}

public sealed class HillArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.3f, 0.36f), 0.4f);
        l.Relief(ReliefKind.Hills, 5, 0f);
        l.Relief(ReliefKind.Hills, 4, 0.3f);
        l.Ground(GroundKind.Grass);
        l.Boulder(l.W * l.R.R(0.6f, 0.9f), 0.7f, 1.4f);
        l.Scatter("ψʷ\"", 0.2f, 0.65f, 0.2f, 0, 0.7f, 1f);
        Kit.Some(l, Kit.Sheep, 4, 0.2f, 0.6f);
    }
}

public sealed class SlopeArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.28f, 0.34f), 0.3f);
        l.Relief(ReliefKind.Mountains, 5, 0f);
        l.Relief(ReliefKind.Treeline, 4, 0.4f);
        l.Ground(GroundKind.Leaves);
        l.Trees(TreeKind.Broadleaf, 6, 0.1f, 0.9f, 1.3f);
        l.Track(l.W * l.R.R(0.2f, 0.4f), l.W * l.R.R(0.5f, 0.8f), 0.8f, 4, GroundKind.Soil, 8);
    }
}

public sealed class PlateauArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.High(l, GroundKind.Lichen, horizon: 0.3f);
        l.Boulders(4, 0.3f, 1f, 0.7f);
        l.Scatter("·.:", 0.1f, 0.5f, 0, 0.2f, 0.2f, 1f);
    }
}

public sealed class ValleyArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.32f, 0.38f), 0.35f);
        l.Relief(ReliefKind.Mountains, 9, 0.05f, x1: l.W * 0.55f);
        l.Relief(ReliefKind.Mountains, 9, 0.1f, x0: l.W * 0.45f);
        l.Ground(GroundKind.Meadow);
        l.Water(l.River(l.W * 0.5f, l.W * l.R.R(0.3f, 0.7f), 0.5f, 9), 0.6f);
        l.Trees(TreeKind.Alder, 4, 0.2f, 0.8f, 1.2f);
    }
}

public sealed class ExposedArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Overcast(l.R.R(0.4f, 0.46f), 0.9f);
        l.Relief(ReliefKind.Hills, 3, 0.2f);
        l.Ground(GroundKind.Gravel);
        l.Trees(TreeKind.Dead, 1, 0.5f, 0.8f, 1.6f);
        l.Scatter("\\'", 0.08f, 0.35f, 0, 0.2f, 0.2f, 1f, tag: "wind");
    }
}

public sealed class GroundArt : LandArt
{
    // A burial ground: low mounds in rows, markers standing on them, a wall behind.
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Roofs, 3, clouds: 0.6f);
        l.Relief(ReliefKind.Treeline, 2, 0.5f);
        for (int i = 0; i < 8; i++)
        {
            float d = 0.2f + i % 4 * 0.2f, x = l.W * (0.15f + (i / 4) * 0.4f + l.R.R(0, 0.25f));
            l.Mound(x, d, 3, 0.7f, GroundKind.Soil);
            l.Sprite(x, d - 0.02f, new[] { "┼", "│" }, 0.75f, 0.05f, 0.1f);
        }
        l.Trees(TreeKind.Conifer, 1, 0.3f, 0.5f, 1.8f);
    }
}

public sealed class TreeArt : LandArt
{
    // A single great tree on the plain: the resting place.
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Hills, 3, horizon: 0.5f);
        l.Track(l.W * l.R.R(0.6f, 0.8f), l.W * l.R.R(0.7f, 1f), 0.4f, 4, GroundKind.Dust, 3);
        l.Tree(TreeKind.Broadleaf, l.W * l.R.R(0.3f, 0.45f), 0.65f, 2.6f);
        l.Scatter("ψʷ\"", 0.2f, 0.6f, 0.2f, 0, 0.7f, 1f);
        l.Birds(2);
    }
}

/// <summary>
/// The get-up phase: somebody asleep at the foot of the tree, back against the bark, head fallen on
/// the shoulder, knees drawn up. Painted as a body and not stamped as a sprite, so it is the size of
/// the tree it leans on and the converter outlines it like anything else in the place.
/// </summary>
public sealed class SleeperArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Hills, 3, horizon: 0.5f);
        const float d = 0.62f, size = 2.6f;
        float tx = l.W * l.R.R(0.3f, 0.4f);
        l.Tree(TreeKind.Broadleaf, tx, d, size);
        l.Scatter("ψʷ\"", 0.18f, 0.55f, 0.2f, 0, 0.7f, 1f);

        float u = l.Scale(d) * size * 0.8f, by = l.YAt(d) + 1.2f;
        var (yt, pt) = l.Li.Tint(0.55f, l.Li.Dark ? 0.3f : 0.05f);
        byte body = l.C.Mat("sleeper", Ramps.Cloth, Edge.Contour, 14);
        // Lit from above and from the side of the day's light, and never as pale as the sky.
        Func<float, float, float> shade = (x, y) => (0.3f + 0.3f * Math.Clamp((by - y) / (1.6f * u), 0, 1)) * l.Li.K;
        // Lying on the side in the grass before the roots: head by the trunk, the long hump of the
        // body, the hip, the knees drawn up.
        float bx = tx + 1.6f * u;
        l.C.Ellipse(body, bx + 2.3f * u, by - 0.65f * u, 2.2f * u, 0.7f * u, shade, yt, pt);     // the body
        l.C.Ellipse(body, bx + 3.6f * u, by - 0.9f * u, 1.0f * u, 0.85f * u, shade, yt, pt);     // the hip
        l.C.Line(body, bx + 4.2f * u, by - 0.8f * u, bx + 5.5f * u, by - 0.5f * u, 0.75f * u, 0.4f * l.Li.K, yt, pt); // thigh
        l.C.Line(body, bx + 5.5f * u, by - 0.5f * u, bx + 4.8f * u, by - 0.05f * u, 0.6f * u, 0.36f * l.Li.K, yt, pt); // shin, folded back
        l.C.Ellipse(body, bx, by - 0.85f * u, 0.7f * u, 0.62f * u, shade, yt, pt);               // the head on the arm
        l.C.Line(body, bx - 0.4f * u, by - 0.2f * u, bx + 1.4f * u, by - 0.3f * u, 0.45f * u, 0.46f * l.Li.K, yt, pt); // the arm under it
        // The breath of sleep, rising from the head.
        int zx = (int)(bx + 0.6f * u), zy = (int)(by - 2.2f * u);
        l.C.Stamp(zx, zy, 'z', 0.7f, 0.5f, 0.1f);
        l.C.Stamp(zx + 1, zy - 1, 'z', 0.8f, 0.55f, 0.1f);
        l.C.Stamp(zx + 2, zy - 2, 'Z', 0.9f, 0.6f, 0.1f);
        l.Notes.Add("asleep under the tree");
    }
}

public sealed class HedgerowArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Meadow, ReliefKind.Hills, 4);
        // The hedge itself: a bank of shrubs running down one side.
        bool left = l.R.Chance(0.5f);
        for (int i = 0; i < 14; i++)
        {
            float d = i / 14f;
            l.Tree(TreeKind.Shrub, left ? l.W * (0.45f - 0.45f * d) : l.W * (0.55f + 0.45f * d), d, 1.3f);
        }
        l.Scatter("*∙", 0.05f, 0.9f, 0.2f, 0.7f, 0.5f, 1f, tag: "berries");
        l.Birds(3);
    }
}

public sealed class ClearingArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.45f, 0.25f);
        l.Relief(ReliefKind.Treeline, 10, 0.55f);
        l.Ground(GroundKind.Grass);
        l.Trees(TreeKind.Broadleaf, 3, 0.7f, 1f, 1.8f, avoid: (l.W * 0.5f, l.W * 0.3f));
        l.Sprite(l.W * l.R.R(0.4f, 0.6f), 0.6f, new[] { "__==__", "‾‾‾‾‾‾" }, 0.6f, 0.4f);   // a felled log or a sawpit
        l.Scatter("ψʷ'", 0.2f, 0.6f, 0.2f, 0, 0.4f, 1f);
        l.Lights(8, l.Horizon - 4, l.H);
    }
}

public sealed class SavannaArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Straw, ReliefKind.Hills, 2, horizon: 0.5f, clouds: 0.25f);
        l.Trees(TreeKind.Acacia, 3, 0.15f, 0.7f, 1.6f);
        Kit.Some(l, Kit.Deer, 4, 0.2f, 0.45f, 0.55f, 0.3f);
        l.Scatter("'\"", 0.2f, 0.6f, 0.5f, 0, 0.6f, 1f);
        l.Birds(2);
    }
}

public sealed class ThornbrushArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Dust, ReliefKind.Hills, 2, horizon: 0.48f, clouds: 0.15f);
        l.Trees(TreeKind.Acacia, 5, 0.2f, 0.9f, 1.1f);
        l.Trees(TreeKind.Shrub, 8, 0.3f, 1f, 1f);
        l.Scatter("✝+‡", 0.04f, 0.5f, 0.2f, 0, 0.5f, 1f, tag: "thorns");
    }
}

public sealed class TussockArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Straw, ReliefKind.Mountains, 3, horizon: 0.46f, snow: true, clouds: 0.5f);
        l.Scatter("ψΨʷ", 0.2f, 0.65f, 0.35f, 0.05f, 0.25f, 1f, tag: "tussocks");
        l.Scatter("\\'", 0.06f, 0.35f, 0, 0.2f, 0.2f, 1f, tag: "wind");
    }
}

public sealed class TundraArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Moss, ReliefKind.Hills, 2, horizon: 0.5f, clouds: 0.5f);
        l.Water(l.Pond(l.W * l.R.R(0.3f, 0.7f), 0.3f, 8), 0.8f);
        l.Scatter("*·", 0.05f, 0.6f, 0.1f, 0.5f, 0.3f, 1f, tag: "cotton");
        if (l.R.Chance(0.5f)) Kit.Some(l, Kit.Deer, 3, 0.15f, 0.35f, 0.5f);
    }
}

public sealed class BarrensArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Lichen, ReliefKind.Hills, 2, horizon: 0.48f, clouds: 0.6f);
        l.Boulders(6, 0.1f, 1f, 0.7f);
    }
}

public sealed class FrostfieldArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Salt, ReliefKind.Mountains, 3, snow: true);
        l.Scatter("○o°", 0.05f, 0.6f, 0, 0.3f, 0.3f, 1f, tag: "rings");
    }
}

public sealed class PingoArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Moss, ReliefKind.None, horizon: 0.5f);
        l.Mound(l.W * l.R.R(0.35f, 0.65f), 0.35f, 16, 7, GroundKind.Moss, 0.4f);
        l.Water(l.Pond(l.W * l.R.R(0.2f, 0.8f), 0.7f, 10), 0.8f);
    }
}

public sealed class EskerArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Gravel, ReliefKind.Hills, 2);
        // The ridge of gravel snaking off to the horizon.
        for (int i = 0; i < 10; i++)
        {
            float d = i / 10f;
            l.Mound(l.W * (0.5f + 0.25f * MathF.Sin(d * 5 + 1)), d, 6, 2.5f, GroundKind.Gravel);
        }
        l.Water(l.Pond(l.W * l.R.R(0.1f, 0.3f), 0.6f, 9), 0.8f);
        l.Trees(TreeKind.Conifer, 3, 0.1f, 0.6f, 1.2f);
    }
}

public sealed class TermitaryArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Dust, ReliefKind.Hills, 2, horizon: 0.48f, clouds: 0.2f);
        for (int i = 0; i < 6; i++) l.Mound(l.R.R(0, l.W), l.R.R(0.1f, 0.9f), 2.2f, 6, GroundKind.Soil, 1.5f);
        l.Trees(TreeKind.Acacia, 2, 0.1f, 0.5f, 1.2f);
    }
}

public sealed class InselbergArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Straw, ReliefKind.None, horizon: 0.55f, clouds: 0.25f);
        l.Mound(l.W * l.R.R(0.35f, 0.65f), 0.2f, 40, 22, GroundKind.Rock);
        l.Trees(TreeKind.Acacia, 3, 0.2f, 0.8f, 1.3f);
    }
}

public sealed class KopjeArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.32f, 0.38f), 0.2f);
        l.Relief(ReliefKind.Hills, 2, 0f);
        l.Ground(GroundKind.Rock);
        l.Boulder(l.W * 0.25f, 0.6f, 2.4f);
        l.Boulder(l.W * 0.7f, 0.75f, 2.8f);
        l.Boulders(4, 0.3f, 0.9f, 1.2f);
        l.Trees(TreeKind.Fig, 1, 0.4f, 0.6f, 1.4f);
    }
}

public sealed class BarrowArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Hills, 3, clouds: 0.6f);
        float x = l.W * l.R.R(0.4f, 0.6f);
        l.Mound(x, 0.3f, 30, 6, GroundKind.Grass);
        l.Menhir(x - 2 * l.K, 0.42f, 0.8f);
        l.Menhir(x + 2 * l.K, 0.42f, 0.8f);
        l.Mist(0.3f);
    }
}

public sealed class HengeArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Hills, 3, clouds: 0.5f);
        var stones = new List<(float x, float d)>();
        for (int i = 0; i < 10; i++)
        {
            float a = i / 10f * MathF.Tau;
            stones.Add((l.W * (0.5f + 0.4f * MathF.Cos(a)), 0.45f + 0.28f * MathF.Sin(a)));
        }
        foreach (var (x, d) in stones.OrderBy(s => s.d)) l.Menhir(x, d, 1.3f);
    }
}

public sealed class BurnArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Overcast(l.R.R(0.4f, 0.46f), 0.7f);
        l.Relief(ReliefKind.Treeline, 3, 0.3f);
        l.Ground(GroundKind.Ash);
        l.Trees(TreeKind.Dead, 7, 0.1f, 1f, 1.3f);
        l.Scatter("·∙", 0.04f, 0.9f, 0.9f, 0.1f, 0.3f, 1f, tag: "embers");
        l.Scatter("ψ'", 0.05f, 0.5f, 0.3f, 0, 0.6f, 1f, tag: "regrowth");
    }
}

public sealed class RuinArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Hills, 3);
        l.Hut(l.W * l.R.R(0.2f, 0.4f), 0.4f, 12, 6, ruined: true);
        l.Hut(l.W * l.R.R(0.6f, 0.85f), 0.6f, 9, 5, ruined: true);
        l.Menhir(l.W * l.R.R(0.4f, 0.6f), 0.75f, 0.8f);
        l.Trees(TreeKind.Fig, 2, 0.3f, 0.7f, 1.2f);
        l.Scatter("ψ'%", 0.1f, 0.5f, 0.2f, 0, 0.4f, 1f);
    }
}

public sealed class BadlandsArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.36f, 0.42f), 0.15f);
        l.Relief(ReliefKind.Mesas, 6, 0.1f);
        l.Ground(GroundKind.Dust);
        for (int i = 0; i < 5; i++) l.Mound(l.R.R(0, l.W), l.R.R(0.2f, 0.8f), 3, 7, GroundKind.Dust, 1.2f);
    }
}

public sealed class TablelandArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.36f, 0.42f), 0.2f);
        l.Relief(ReliefKind.Mesas, 9, 0.2f);
        l.Ground(GroundKind.Straw);
        l.Trees(TreeKind.Shrub, 4, 0.3f, 1f);
    }
}

public sealed class MesaArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.3f, 0.36f), 0.2f);
        l.Relief(ReliefKind.Mesas, 5, 0f);
        l.Ground(GroundKind.Rock);
        l.Trees(TreeKind.Krumm, 3, 0.4f, 1f, 1.1f);
        l.Boulders(2, 0.6f, 1f);
    }
}

public sealed class RimArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.24f, 0.3f), 0.2f);
        l.Relief(ReliefKind.Mesas, 4, 0f);
        l.Ground(GroundKind.Dust, null, null, 0.6f);
        l.Mist(0.3f, l.Horizon);
        l.Ground(GroundKind.Rock, l.H * 0.62f);
        // Beyond the lip: the canyon's far wall far below.
        l.Relief(ReliefKind.Mesas, 8, 0.1f, baseY: l.H * 0.62f);
        l.Boulders(2, 0.85f, 1f);
    }
}

public sealed class YardangArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Desert(l, GroundKind.Sand, ReliefKind.None);
        for (int i = 0; i < 6; i++) l.Mound(l.R.R(0, l.W), 0.2f + i * 0.13f, 9, 3.5f, GroundKind.Rock, 0.6f);
        l.Scatter("~'", 0.05f, 0.5f, 0.4f, 0, 0.2f, 1f, tag: "sand blown");
    }
}

public sealed class LickArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Soil, ReliefKind.Treeline, 4);
        l.Mound(l.W * l.R.R(0.3f, 0.7f), 0.5f, 14, 3, GroundKind.Salt);
        l.Scatter("v·", 0.05f, 0.5f, 0.1f, 0, 0.4f, 1f, tag: "hoofprints");
        Kit.Some(l, Kit.Deer, 2, 0.3f, 0.6f);
    }
}

public sealed class WallowArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Treeline, 4);
        l.Ground(GroundKind.Mud, null, l.Pond(l.W * l.R.R(0.35f, 0.65f), 0.6f, 14));
        l.Water(l.Pond(l.W * l.R.R(0.4f, 0.6f), 0.55f, 6), 0.9f, 0.5f);
        Kit.Some(l, Kit.Pig, 2, 0.5f, 0.8f, 0.5f);
    }
}

public sealed class OutwashArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Gravel, ReliefKind.Peaks, 7, snow: true);
        for (int i = 0; i < 3; i++) l.Water(l.River(l.W * l.R.R(0.3f, 0.7f), l.W * l.R.R(0, 1f), 0.3f, 3, 8), 0.5f);
    }
}

public sealed class MoraineArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Gravel, ReliefKind.IceWall, 5);
        for (int i = 0; i < 4; i++) l.Mound(l.R.R(0, l.W), l.R.R(0.15f, 0.6f), 10, 3, GroundKind.Gravel, 0.5f);
        l.Boulders(6, 0.3f, 1f, 1f);
    }
}

public sealed class RunoutArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Snowfield(l, GroundKind.Snow, ReliefKind.Peaks, 8);
        l.Boulders(5, 0.2f, 1f, 0.9f, snow: true);
        l.Trees(TreeKind.Dead, 4, 0.3f, 1f, 1.1f);   // the broken trunks the slide brought down
        l.Scatter("▪■", 0.04f, 0.7f, 0, 0.3f, 0.3f, 1f, tag: "blocks");
    }
}
