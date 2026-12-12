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
        Kit.Open(l, GroundKind.Straw, ReliefKind.Mountains, 5, horizon: 0.44f, snow: true, clouds: 0.5f);
        // The tussocks themselves: hummocks of bleached grass, larger as they come near.
        var spots = new List<(float x, float d)>();
        for (int i = 0; i < 26; i++) spots.Add((l.R.R(-2, l.W + 2), l.R.R(0.1f, 1f)));
        foreach (var (x, d) in spots.OrderBy(s => s.d))
            l.Mound(x, d, l.R.R(2.2f, 3.4f), l.R.R(1.4f, 2.2f), GroundKind.Straw, 0.3f);
        l.Scatter("ψΨʷ", 0.12f, 0.75f, 0.4f, 0.05f, 0.4f, 1f, tag: "tussocks");
        l.Scatter("\\'", 0.06f, 0.35f, 0, 0.2f, 0.2f, 1f, tag: "wind");
    }
}

public sealed class TundraArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Moss, ReliefKind.Hills, 2.5f, horizon: 0.46f, clouds: 0.5f);
        // Polygon ground: the frost cracks the moss into cells, each rim a ridge.
        float o = l.R.R(0, 100);
        l.Ground(GroundKind.Peat, l.YAt(0.12f), (x, y) =>
        {
            float d = l.DepthAt(y), z = 1 / (d + 0.12f);
            var (d1, d2, _) = l.N.Voronoi(o + x * 0.1f * z * 0.4f, y * 0.4f * z * 0.4f);
            return d2 - d1 < 0.1f;
        }, 0.6f);
        for (int i = 0; i < 2; i++) l.Water(l.Pond(l.W * l.R.R(0.15f, 0.85f), l.R.R(0.25f, 0.6f), l.R.R(5, 9)), 0.9f);
        l.Scatter("*·", 0.06f, 0.85f, 0.1f, 0.5f, 0.3f, 1f, tag: "cotton");
        if (l.R.Chance(0.6f)) { Kit.Some(l, Kit.Deer, l.R.I(3, 6), 0.08f, 0.3f, 0.55f); l.Notes.Add("caribou"); }
        else l.Notes.Add("polygon ground");
    }
}

public sealed class BarrensArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Lichen, ReliefKind.Hills, 2, horizon: 0.44f, clouds: 0.6f);
        l.Relief(ReliefKind.Crags, 3, 0.4f);
        // Bare rock breaking through the lichen in slabs, and stones strewn over all of it.
        float o = l.R.R(0, 100);
        l.Ground(GroundKind.Rock, null, (x, y) => l.N.Fbm(o + x * 0.08f, y * 0.35f, 3) > 0.58f, 0.9f);
        l.Boulders(l.R.I(3, 6), 0.15f, 0.9f, 1.3f);
        l.Cairn(l.W * l.R.R(0.2f, 0.8f), l.R.R(0.35f, 0.6f), 1.3f);
        l.Scatter("o°.", 0.08f, 0.7f, 0, 0.1f, 0.4f, 1f, tag: "stones");
        l.Notes.Add("a cairn");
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
        Kit.Open(l, GroundKind.Moss, ReliefKind.Hills, 2, horizon: 0.5f);
        // The ice-cored hill, its summit split open where the ice beneath pushed through.
        float x = l.W * l.R.R(0.35f, 0.65f);
        l.Mound(x, 0.1f, 40, 26, GroundKind.Moss, 0.35f);
        if (l.R.Chance(0.6f))
        {
            float s = l.Scale(0.1f), top = l.YAt(0.1f) - 26 * s;
            byte ice = l.C.Mat("pingo ice", Ramps.Ice, Edge.Contour, 9);
            l.C.Ellipse(ice, x, top + 1.2f * s, 3.2f * s, 1.2f * s, (px, py) => (0.5f + 0.3f * l.N.Fbm(px, py, 2)) * l.Li.K, 0, 0.3f);
            l.Notes.Add("its crown split to the ice");
        }
        l.Water(l.Pond(l.W * l.R.R(0.15f, 0.85f), 0.72f, 10), 0.8f);
        l.Scatter("*·", 0.04f, 0.8f, 0.1f, 0.4f, 0.4f, 1f, tag: "cotton");
    }
}

public sealed class EskerArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Moss, ReliefKind.Hills, 2);
        // The ridge of gravel snaking off to the horizon, one continuous spine.
        float ph = l.R.R(0, 6), amp = l.R.R(0.18f, 0.3f);
        for (int i = 0; i <= 40; i++)
        {
            float d = i / 40f;
            l.Mound(l.W * (0.5f + amp * MathF.Sin(d * 4.5f + ph)), d, 7, 3.2f, GroundKind.Gravel, 0.2f);
        }
        l.Water(l.Pond(l.W * (0.5f - amp * 2.2f * MathF.Sign(MathF.Sin(ph + 2.5f))), 0.55f, 9), 0.85f);
        l.Trees(TreeKind.Conifer, 4, 0.05f, 0.5f, 1.2f);
    }
}

public sealed class TermitaryArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Dust, ReliefKind.Hills, 2, horizon: 0.46f, clouds: 0.2f);
        l.Trees(TreeKind.Acacia, 2, 0.05f, 0.3f, 1.2f);
        // The towers: tall fluted spires of red earth, the nearest taller than a man.
        var spots = new List<(float x, float d)>();
        for (int i = 0; i < 7; i++) spots.Add((l.R.R(0, l.W), l.R.R(0.1f, 0.85f)));
        foreach (var (x, d) in spots.OrderBy(s => s.d))
        {
            l.Spire(x, d, l.R.R(3f, 4.2f), l.R.R(9, 15), cap: false);
            if (l.R.Chance(0.5f)) l.Spire(x + l.Scale(d) * 1.8f, d + 0.01f, 1.2f, l.R.R(3, 5), cap: false);
        }
        l.Scatter("·.", 0.04f, 0.5f, 0.4f, 0.05f, 0.4f, 1f, tag: "crumbs");
    }
}

public sealed class InselbergArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Straw, ReliefKind.None, horizon: 0.58f, clouds: 0.25f);
        // One great dome of bare rock alone on the plain, its flanks peeling in sheets.
        float x = l.W * l.R.R(0.35f, 0.65f);
        l.Mound(x, 0.08f, l.R.R(36, 48), l.R.R(20, 26), GroundKind.Rock);
        float s = l.Scale(0.08f);
        byte sheet = l.C.Mat("exfoliation", new[] { "." }, Edge.Linear, 9);
        for (int i = 0; i < 3; i++)
        {
            float r = (14 + i * 5) * s;
            l.C.Curve(sheet, x - r, l.YAt(0.08f) - 1, x - r * 0.3f, l.YAt(0.08f) - r * 1.1f, x + r * 0.5f, l.YAt(0.08f) - r * 0.95f, 0.35f, 0.35f, 0.12f * l.Li.K + 0.05f);
        }
        l.Trees(TreeKind.Acacia, 3, 0.2f, 0.8f, 1.3f);
        l.Scatter("'\"", 0.15f, 0.6f, 0.5f, 0, 0.6f, 1f);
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
        Kit.Open(l, GroundKind.Grass, ReliefKind.Hills, 3, horizon: 0.42f, clouds: 0.6f);
        float x = l.W * l.R.R(0.35f, 0.65f), d = 0.3f, s = l.Scale(d);
        l.Mound(x, d, 34, 11, GroundKind.Grass);
        // The way in: two uprights and a lintel over a mouth of dark, at the foot of the mound.
        byte stone = l.C.Mat("barrow stone", Ramps.Rock, Edge.Contour, 12);
        byte dark = l.C.Mat("barrow mouth", Ramps.Dark, Edge.None, 11);
        float b = l.YAt(d), w = 2.4f * s, h = 3.6f * s;
        l.C.Rect(dark, x - w, b - h, x + w, b, (_, _) => 0.02f);
        l.C.Rect(stone, x - w - 1.1f * s, b - h, x - w, b, (_, py) => (0.35f + 0.1f * l.N.Fbm(x, py, 2)) * l.Li.K);
        l.C.Rect(stone, x + w, b - h, x + w + 1.1f * s, b, (_, py) => (0.3f + 0.1f * l.N.Fbm(x, py, 2)) * l.Li.K);
        l.C.Rect(stone, x - w - 1.6f * s, b - h - 1.1f * s, x + w + 1.6f * s, b - h, (_, _) => 0.42f * l.Li.K);
        if (l.R.Chance(0.5f)) { l.Menhir(x - 16 * s, d + 0.15f, 1f); l.Notes.Add("a stone stands guard"); }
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
        // A broken hall: a gable end still standing, a run of wall, an arch with nothing behind it.
        float x = l.W * l.R.R(0.25f, 0.5f), d = 0.35f, s = l.Scale(d), b = l.YAt(d);
        byte wall = l.C.Mat("ruin wall", Ramps.Stone, Edge.Contour, 9);
        float o = l.R.R(0, 100);
        float w = l.R.R(22, 30) * s, h = 9 * s;
        float sunSide = l.Sun.x > x ? 1 : -1;
        l.C.Paint((float px, float py, ref Px p) =>
        {
            float u = (px - x) / w;
            if (u < 0 || u > 1) return;
            float broken = b - h * (0.25f + 0.85f * l.N.Fbm(o + px * 0.18f / l.K, 1, 3)) * (u < 0.18f ? 1.35f : 1);
            if (py < broken) return;
            // Window holes and an arch cut through the standing wall.
            float wu = (u * 6) % 1;
            if (u > 0.2f && wu > 0.35f && wu < 0.65f && py > b - h * 0.75f && py < b - h * 0.4f) return;
            p.M = wall; p.L = (0.3f + 0.3f * l.N.Fbm(px * 0.7f, py * 0.9f, 2) + 0.1f * sunSide * (u - 0.5f)) * l.Li.K + 0.04f;
            (p.Y, p.P) = l.Li.Tint(0.08f, 0.08f);
        }, x - 1, b - h * 1.5f - 1, x + w + 1, b + 0.5f);
        l.Hut(l.W * l.R.R(0.7f, 0.9f), 0.65f, 9, 4, ruined: true);
        l.Trees(TreeKind.Fig, 1, 0.3f, 0.5f, 1.3f);
        l.Scatter("ψ'%", 0.1f, 0.5f, 0.2f, 0, 0.4f, 1f);
        l.Scatter("▪■", 0.03f, 0.55f, 0.05f, 0.05f, 0.4f, 1f, tag: "fallen stones");
    }
}

public sealed class BadlandsArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.34f, 0.4f), 0.15f);
        l.Relief(ReliefKind.Mesas, 9, 0.1f);
        l.Ground(GroundKind.Dust);
        // Gullies cut the ground into ribs, buttes stand in it, hoodoos crowd the near ground.
        for (int i = 0; i < 3; i++)
            l.Ground(GroundKind.Soil, null, l.River(l.W * l.R.R(0.1f, 0.9f), l.W * l.R.R(-0.2f, 1.2f), 0.3f, 2.5f, 12), 0.5f);
        l.Butte(l.W * l.R.R(0.15f, 0.85f), l.R.R(0.12f, 0.25f), l.R.R(12, 18), l.R.R(9, 13), broken: 0.5f);
        var spots = new List<(float x, float d)>();
        for (int i = 0; i < l.R.I(4, 7); i++) spots.Add((l.R.R(0, l.W), l.R.R(0.3f, 0.9f)));
        foreach (var (x, d) in spots.OrderBy(s => s.d)) l.Spire(x, d, l.R.R(1.6f, 2.6f), l.R.R(4, 8));
        l.Notes.Add("hoodoos");
    }
}

public sealed class TablelandArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.36f, 0.42f), 0.2f);
        l.Relief(ReliefKind.Mesas, 6, 0.05f);
        l.Ground(GroundKind.Straw);
        // The table itself, long and flat, its scarp running out of the picture.
        float x = l.W * l.R.R(0.3f, 0.7f);
        l.Butte(x, 0.08f, l.R.R(60, 80), l.R.R(10, 14));
        l.Trees(TreeKind.Shrub, 5, 0.3f, 1f);
        l.Scatter("'\"", 0.12f, 0.55f, 0.5f, 0, 0.5f, 1f);
    }
}

public sealed class MesaArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.3f, 0.36f), 0.2f);
        l.Relief(ReliefKind.Mesas, 6, 0f);
        l.Ground(GroundKind.Dust);
        // One mesa near and tall, sheer sides banded red and pale, its talus skirt at our feet.
        l.Butte(l.W * l.R.R(0.3f, 0.7f), 0.15f, l.R.R(34, 44), l.R.R(26, 32));
        l.Trees(TreeKind.Krumm, 3, 0.5f, 1f, 1.1f);
        l.Boulders(3, 0.55f, 1f);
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
        // Wind-carved ridges in ranks, blunt heads to the wind and long tails behind.
        bool toRight = l.R.Chance(0.5f);
        var spots = new List<(float x, float d)>();
        for (int i = 0; i < 9; i++) spots.Add((l.R.R(-4, l.W + 4), 0.08f + i * 0.1f + l.R.R(0, 0.05f)));
        foreach (var (x, d) in spots)
        {
            float s = l.Scale(d), len = l.R.R(14, 22) * s, h = l.R.R(4.5f, 7f) * s, b = l.YAt(d);
            byte m = l.C.Mat($"yardang{l.C.Mats.Count}", Sky.StrataRamp, Edge.Contour, 6 + (int)(d * 4));
            l.C.Paint((float px, float py, ref Px p) =>
            {
                float u = (px - x) / len * (toRight ? 1 : -1);    // 0 at the head, 1 at the tail
                if (u < 0 || u > 1) return;
                float prof = MathF.Sqrt(MathF.Min(1, u * 6)) * (1 - u * u);
                if (py < b - h * prof || py > b) return;
                p.M = m; p.L = (0.25f + 0.5f * (1 - u) + 0.15f * MathF.Sin(py * 2)) * l.Li.K + 0.04f;
                (p.Y, p.P) = l.Li.Tint(0.45f, 0.03f);
            }, x - len - 1, b - h - 1, x + len + 1, b + 0.5f);
        }
        l.Scatter("~'", 0.05f, 0.5f, 0.4f, 0, 0.2f, 1f, tag: "sand blown");
    }
}

public sealed class LickArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Treeline, 5);
        // A bare scar of salt-crusted earth, trampled, with the beasts that come to lick it.
        float x = l.W * l.R.R(0.3f, 0.7f);
        l.Ground(GroundKind.Soil, null, l.Pond(x, 0.5f, 22, 0.5f), 0.9f);
        l.Ground(GroundKind.Salt, null, l.Pond(x + l.R.R(-3, 3), 0.48f, 11, 0.6f), 0.85f);
        l.Scatter("v·", 0.08f, 0.45f, 0.1f, 0, 0.35f, 0.75f, tag: "hoofprints");
        Kit.Some(l, Kit.Deer, l.R.I(2, 4), 0.3f, 0.6f);
        l.Notes.Add("a salt lick");
    }
}

public sealed class WallowArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Treeline, 5);
        float x = l.W * l.R.R(0.35f, 0.65f);
        l.Ground(GroundKind.Mud, null, l.Pond(x, 0.6f, 24, 0.4f), 1.1f);
        l.Water(l.Pond(x + l.R.R(-4, 4), 0.58f, 10, 0.5f), 0.95f, 0.3f);
        l.Scatter("~≈", 0.08f, 0.55f, 0.2f, 0.1f, 0.45f, 0.8f, (px, py) => MathF.Abs(px - x) < 14 * l.K, "churned");
        if (l.R.Chance(0.5f)) { Kit.Some(l, Kit.Pig, l.R.I(2, 4), 0.5f, 0.8f, 0.65f); l.Notes.Add("boar in it"); }
        else l.Trees(TreeKind.Dead, 1, 0.4f, 0.6f, 1.2f);
    }
}

public sealed class OutwashArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Gravel, ReliefKind.Peaks, 9, snow: true);
        l.Relief(ReliefKind.IceWall, 3, 0.2f, x0: l.W * l.R.R(0.1f, 0.4f), x1: l.W * l.R.R(0.6f, 0.9f));
        // The braided river: channels splitting and joining across the gravel.
        float fx = l.W * l.R.R(0.35f, 0.65f);
        for (int i = 0; i < 5; i++) l.Water(l.River(fx + l.R.R(-4, 4), l.W * l.R.R(-0.1f, 1.1f), 0.4f, l.R.R(3, 6), 14), 0.55f);
        l.Notes.Add("braided channels");
    }
}

public sealed class MoraineArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Gravel, ReliefKind.Peaks, 7, snow: true);
        l.Relief(ReliefKind.IceWall, 5, 0.25f);
        // The heaped ridge of rubble the ice pushed before it, crossing the picture.
        float o = l.R.R(0, 100);
        for (int i = 0; i <= 24; i++)
        {
            float x = l.W * (i / 24f) + l.R.R(-1, 1);
            l.Mound(x, 0.25f + 0.12f * l.N.Fbm(o + i * 0.2f, 1, 2), 6, 5 + 3 * l.N.Fbm(o + i * 0.3f, 4, 2), GroundKind.Gravel, 0.5f);
        }
        l.Boulders(6, 0.35f, 1f, 1.3f);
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
