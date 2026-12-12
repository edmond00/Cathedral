#nullable disable
namespace Cathedral.Game.AreaArt;

// Under trees, and the wet woods.

public sealed class ForestArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Wood(l, GroundKind.Leaves, 9, kind: l.R.Chance(0.35f) ? TreeKind.Conifer : TreeKind.Broadleaf);
        l.Trees(TreeKind.Shrub, 4, 0.6f, 1f);
        l.Scatter(",'`~", 0.15f, 0.4f, 0.5f, 0.1f, 0.6f, 1f);
    }
}

public sealed class GroveArt : LandArt
{
    protected override void Compose(Land l)
    {
        bool palm = l.R.Chance(0.3f);
        Kit.Wood(l, GroundKind.Moss, 6, 0.4f, palm ? TreeKind.Palm : TreeKind.Broadleaf, 0.2f, roots: true);
        l.Lights(14, l.Horizon - 6, l.H, 0.8f, 0.3f);
    }
}

public sealed class CoppiceArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.45f, 0.3f);
        l.Relief(ReliefKind.Treeline, 8, 0.5f);
        l.Ground(GroundKind.Leaves);
        // Stools of hazel: clumps of thin poles from one root.
        var r = l.C.Sub("stools");
        for (int i = 0; i < 9; i++)
        {
            float x = r.R(0, l.W), d = r.R(0.15f, 1f);
            for (int k = 0; k < 4; k++) l.Tree(TreeKind.Birch, x + r.R(-1.5f, 1.5f) * l.K, d, 0.7f);
        }
        l.Sprite(l.W * l.R.R(0.2f, 0.8f), 0.9f, new[] { "////", "‾‾‾‾‾" }, 0.6f, 0.4f);  // a stack of cut poles
    }
}

public sealed class CarrArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Wood(l, GroundKind.Mud, 7, 0.4f, TreeKind.Alder, 0.2f, roots: true, shafts: 1);
        l.Water(l.Pond(l.W * l.R.R(0.3f, 0.7f), 0.55f, 14, 0.4f), 0.9f, 0.4f);
        Kit.Fringe(l, "|¦ı'", 0.25f, 0.6f);
        l.Mist(0.35f);
    }
}

public sealed class RiverwoodArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Wood(l, GroundKind.Mud, 7, 0.42f, TreeKind.Willow, 0.15f, shafts: 2);
        l.Water(l.River(l.W * l.R.R(0.3f, 0.7f), l.W * l.R.R(0.2f, 0.8f), 1, 12), 0.7f);
    }
}

public sealed class UnderstoreyArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Wood(l, GroundKind.Leaves, 6, 0.55f, TreeKind.Broadleaf, 0.05f, roots: true, shafts: 1);
        l.Trees(TreeKind.Fig, 6, 0.4f, 1f, 1f);
        l.Scatter("♣%&", 0.18f, 0.45f, 0.15f, 0.05f, 0.5f, 1f, tag: "ferns");
        l.Lights(6, l.Horizon, l.H, 0.3f, 0.9f, always: true);
    }
}

public sealed class GapArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.45f, 0.2f);
        l.Relief(ReliefKind.Treeline, 14, 0.6f);
        l.Ground(GroundKind.Grass);
        l.Trees(TreeKind.Dead, 1, 0.75f, 0.8f, 2f);                       // the fallen giant that made the gap
        l.Sprite(l.W * l.R.R(0.3f, 0.7f), 0.85f, new[] { "____________", "‾‾‾‾‾‾‾‾‾‾‾‾" }, 0.5f, 0.4f);
        l.Scatter("ψʷ'", 0.3f, 0.65f, 0.3f, 0, 0.3f, 1f);
        l.Shafts(2, 0.1f);
    }
}

public sealed class KrummholzArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.High(l, GroundKind.Snow, snow: true, horizon: 0.38f);
        l.Trees(TreeKind.Krumm, 9, 0.1f, 1f, 1.3f);
        l.Scatter("\\'", 0.06f, 0.7f, 0, 0.3f, 0.2f, 1f, tag: "spindrift");
    }
}

public sealed class DeadwoodArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.42f, 0.5f);
        l.Relief(ReliefKind.Treeline, 6, 0.4f);
        l.Ground(GroundKind.Leaves);
        l.Trees(TreeKind.Dead, 6, 0.1f, 1f, 1.4f);
        l.Trees(TreeKind.Stump, 5, 0.3f, 1f, 1f);
        l.Scatter("♠↑", 0.03f, 0.6f, 0.3f, 0.3f, 0.5f, 1f, tag: "fungus");
    }
}

public sealed class CanopyArt : LandArt
{
    // Up in a great tree: branches all round, the forest roof below and beyond.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.4f, 0.5f), 0.4f);
        l.Relief(ReliefKind.Treeline, 5, 0.2f);
        l.Ground(GroundKind.Leaves, null, null, 0.8f);
        l.Canopy(0.28f, TreeKind.Broadleaf, 0.3f);
        l.Trunks(2, 0.95f, 1f, 3f);
        var bough = l.C.Mat("bough", Ramps.Bark, Edge.Contour, 12);
        float y = l.H * l.R.R(0.7f, 0.8f);
        l.C.Line(bough, -2, y, l.W + 2, y + l.R.R(-3, 3), 3 * l.K, 0.3f * l.Li.K + 0.05f, 0.3f, l.Li.P);
        l.Birds(3, 0.4f, 0.7f);
    }
}

public sealed class CrownArt : LandArt
{
    // Above the canopy: the treetops rolling away under the sky, each crown lit on its sunward shoulder.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.3f, 0.38f), 0.4f);
        l.Relief(ReliefKind.Treeline, 3, 0.05f);
        l.Ground(GroundKind.Leaves, null, null, 0.7f);
        byte leaf = l.C.Mat("crowns", Ramps.Foliage, Edge.Contour, 9, bg: 1.3f);
        var r = l.C.Rng;
        var puffs = Enumerable.Range(0, 70).Select(_ => (x: r.R(-4, l.W + 4), d: MathF.Pow(r.R(0, 1), 0.8f))).OrderBy(t => t.d).ToList();
        float sx = l.Sun.x < -50 ? l.W * 0.3f : l.Sun.x;
        foreach (var (x, d) in puffs)
        {
            float s = l.Scale(d), rx = 4.5f * s * r.R(0.8f, 1.3f), ry = 2.6f * s * r.R(0.8f, 1.2f), cy = l.YAt(d) - ry * 0.4f, o = r.R(0, 100);
            l.C.Paint((float px, float py, ref Px p) =>
            {
                float u = (px - x) / rx, v = (py - cy) / ry;
                float rag = (l.N.Fbm(o + px * 0.6f / l.K, py * 0.8f / l.K, 2) - 0.5f) * 0.5f;
                if (u * u + v * v > 1 + rag || v > 0.6f) return;
                float lit = Math.Clamp(0.55f - 0.45f * v + 0.3f * u * (sx > x ? 1 : -1), 0, 1);
                float leaves = l.N.Fbm(px * 1.2f / l.K + o, py * 1.6f / l.K, 3);
                p.M = leaf; p.L = (0.1f + 0.7f * lit * (0.6f + 0.6f * leaves)) * l.Li.K + 0.03f;
                (p.Y, p.P) = l.Li.Tint(0.3f, 0.05f);
            }, x - rx - 2, cy - ry - 2, x + rx + 2, cy + ry);
        }
        l.Birds(5, 0.2f, 0.55f);
    }
}

public sealed class HollowayArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.4f, 0.3f);
        l.Ground(GroundKind.Soil);
        l.Wall(true, l.W * l.R.R(0.25f, 0.35f), 0, 5, 0.7f, strata: true);
        l.Wall(false, l.W * l.R.R(0.65f, 0.75f), 0, 5, 0.7f, strata: true);
        l.Canopy(0.3f, TreeKind.Broadleaf, 0.3f);
        l.Trunks(3, 0.1f, 0.5f, 1.4f, roots: true);
        l.Scatter("♣%", 0.08f, 0.45f, 0.15f, 0, 0.6f, 1f, tag: "ferns");
    }
}

public sealed class WindbreakArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Soil, ReliefKind.Hills, 3);
        Kit.Rows(l, "·.,ʷψ", 0.1f, 0.6f, 0.3f);
        // The line of poplars across the field.
        for (int i = 0; i < 12; i++) l.Tree(TreeKind.Conifer, l.W * (i + 0.5f) / 12f, 0.25f, 1.6f);
    }
}

public sealed class MangroveArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.45f, 0.4f);
        l.Relief(ReliefKind.Treeline, 7, 0.4f);
        l.Ground(GroundKind.Mud);
        l.Water(l.Sea(0.8f, 0, 3), 0.9f, 0.4f);
        l.Trunks(9, 0.1f, 1f, 1f, roots: true);
        l.Canopy(0.35f, TreeKind.Broadleaf, 0.25f);
        l.Scatter("ʌ^", 0.05f, 0.5f, 0.2f, 0.1f, 0.5f, 1f, tag: "roots");
    }
}

public sealed class SwampArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Overcast(0.44f, 0.6f);
        l.Relief(ReliefKind.Treeline, 6, 0.5f);
        l.Ground(GroundKind.Mud);
        l.Water(l.Sea(0.95f, 0, 4), 0.95f, 0.6f);
        l.Trees(TreeKind.Dead, 4, 0.2f, 1f, 1.3f);
        l.Trees(TreeKind.Willow, 3, 0.2f, 0.8f, 1.4f);
        l.Mist(0.45f);
        l.Lights(8, l.Horizon, l.H, 0.4f, 0.8f);
    }
}

public sealed class DenArt : HollowArt
{
    protected override void Compose(Hollow h)
    {
        h.ZMax = h.R.R(3, 4.5f);
        Kit.Cave(h, FloorKind.Earth, WallKind.Rock, 0.95f, HollowLight.Mouth);
        h.Specks("~,;", 0.04f, true, 0.4f, 0.1f);       // bedding: leaves and moss
        h.Specks("¬°", 0.015f, true, 0.1f, 0.2f);       // bones
    }
}
