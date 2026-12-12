#nullable disable
namespace Cathedral.Game.AreaArt;

// Fields, gardens and the beasts' grounds.

public sealed class VegetableArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Soil, ReliefKind.Roofs, 3, near: ReliefKind.Treeline, nearH: 2);
        Kit.Rows(l, "·∙oO@", 0.08f, 0.75f, 0.25f, 0f, 1.6f);       // cabbages swelling with nearness
        l.Fence(0, 0.2f, l.W, 0.2f, 12, 1.8f);
    }
}

public sealed class GardenArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Soil, ReliefKind.Roofs, 4);
        Kit.Rows(l, "·,ψ♣", 0.11f, 0.7f, 0.25f);
        l.Hut(l.W * l.R.R(0.15f, 0.85f), 0.15f, 8, 4, lit: true);
        l.Scatter("*✿", 0.03f, 0.85f, 0.8f, 0.2f, 0.4f, 1f, tag: "flowers");
        l.Fence(-1, 0.85f, l.W + 1, 0.85f, 14, 1.6f);
    }
}

public sealed class HerbArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Soil, ReliefKind.Roofs, 3);
        // Square beds edged with boards, each with its own plant.
        string[] plants = { "♣", "ψ", "*", "¥", "%" };
        for (int i = 0; i < 6; i++)
        {
            float x = l.W * (0.2f + (i % 3) * 0.3f), d = 0.3f + (i / 3) * 0.4f;
            string g = plants[l.R.I(0, plants.Length)];
            l.Scatter(g, 0.7f, 0.65f, i % 2 == 0 ? 0.2f : 0.05f, i % 2 == 0 ? 0f : 0.4f, d - 0.12f, d + 0.12f, (x2, y2) => MathF.Abs(x2 - x) < (4 + 8 * d) * l.K, "bed" + i);
        }
    }
}

public sealed class SeedbedArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Soil, ReliefKind.Treeline, 3);
        Kit.Rows(l, "...,'", 0.05f, 0.6f, 0.3f, 0, 0.8f);
        l.Sprite(l.W * l.R.R(0.6f, 0.9f), 0.7f, new[] { " _", "(_)", "/ \\" }, 0.6f, 0.2f);   // a watering pot set down
    }
}

public sealed class StripArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Soil, ReliefKind.Hills, 3);
        // Long strips, each its own crop.
        string[] crops = { "ψΨ", "'\"", "·o", ",;" };
        for (int i = 0; i < 4; i++)
        {
            float x0 = l.W * i / 4f, x1 = l.W * (i + 1) / 4f;
            l.Scatter(crops[i], 0.35f, 0.65f, 0.3f + 0.1f * i, 0, 0.05f, 1f, (x, y) => x > x0 + 1 && x < x1 - 1, "strip" + i);
        }
    }
}

public sealed class TerraceArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.2f, 0.26f), 0.35f);
        l.Relief(ReliefKind.Mountains, 5, 0.1f);
        l.Ground(GroundKind.Grass);
        // Steps of level ground held up by drystone walls, climbing the slope.
        var wall = l.C.Mat("terrace wall", Ramps.Stone, Edge.Contour, 8);
        for (int i = 0; i < 6; i++)
        {
            float y = l.Horizon + (l.H - l.Horizon) * (i + 1) / 7f, h = (1 + i * 0.4f) * l.K;
            l.C.Paint((float x, float yy, ref Px p) =>
            {
                float lip = y + MathF.Sin(x * 0.08f + i) * 1.5f;
                if (yy < lip || yy > lip + h) return;
                p.M = wall; p.L = (0.18f + 0.3f * l.N.Fbm(x * 0.5f, yy, 2)) * l.Li.K + 0.04f; (p.Y, p.P) = l.Li.Tint(0.1f, 0.05f);
            }, 0, y - 2, l.W, y + h + 2);
        }
        l.Scatter("ψΨ'", 0.25f, 0.65f, 0.35f, 0, 0.05f, 1f, tag: "crop");
    }
}

public sealed class PaddyArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Mud, ReliefKind.Hills, 4);
        l.Water((x, y) => (int)(l.DepthAt(y) * 8) % 3 != 2, 0.95f);
        Kit.Rows(l, "ı'|ψ", 0.06f, 0.6f, 0.3f, 0, 1.5f);
        Kit.Some(l, Kit.Figure, 2, 0.4f, 0.8f, 0.6f);
    }
}

public sealed class PlantationArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Soil, ReliefKind.Hills, 4);
        for (int row = 0; row < 5; row++)
        {
            float d = 0.12f + row * 0.2f;
            for (int i = 0; i < 6; i++) l.Tree(TreeKind.Shrub, l.W * (i + 0.5f + (row % 2) * 0.5f) / 6f, d, 1.1f);
        }
    }
}

public sealed class OrchardArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Hills, 3);
        var spots = new List<(float x, float d)>();
        for (int row = 0; row < 4; row++)
            for (int i = 0; i < 4; i++)
                spots.Add((l.W * (0.12f + i * 0.26f + row * 0.03f), 0.15f + row * 0.25f));
        foreach (var (x, d) in spots) l.Tree(TreeKind.Fig, x, d, 1.2f);
        l.Scatter("ó●", 0.04f, 0.8f, 0.6f, 0.3f, 0.4f, 1f, tag: "fallen fruit");
        l.Sprite(l.W * l.R.R(0.3f, 0.7f), 0.9f, new[] { "|\\", "| \\", "|  \\" }, 0.6f, 0.4f);   // a ladder
    }
}

public sealed class VineyardArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.3f, 0.36f), 0.25f);
        l.Relief(ReliefKind.Hills, 5, 0.2f);
        l.Ground(GroundKind.Soil);
        Kit.Rows(l, "·:¦╫%", 0.07f, 0.75f, 0.3f, 0.15f, 0.9f);
        l.Scatter("●∙", 0.03f, 0.8f, 0.1f, 0.8f, 0.5f, 1f, tag: "grapes");
    }
}

public sealed class ThreshingArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Straw, ReliefKind.Hills, 3);
        l.Ground(GroundKind.Flags, null, l.Pond(l.W * 0.5f, 0.55f, 28, 0.05f), 0.9f);
        l.Sprite(l.W * l.R.R(0.3f, 0.7f), 0.6f, new[] { "|", "|", "o" }, 0.6f, 0.4f);       // a flail
        Kit.Some(l, Kit.Figure, 2, 0.45f, 0.7f, 0.6f);
        l.Mound(l.W * 0.12f, 0.4f, 8, 5, GroundKind.Straw);
        l.Scatter("'`", 0.1f, 0.7f, 0.6f, 0, 0.2f, 1f, tag: "chaff");
    }
}

public sealed class PaddockArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Hills, 3);
        l.Fence(-1, 0.25f, l.W + 1, 0.25f, 12, 2.2f);
        l.Fence(l.W * 0.1f, 0.25f, -2, 1f, 6, 2.2f);
        Kit.Some(l, Kit.Horse, 2, 0.4f, 0.8f, 0.6f, 0.1f);
    }
}

public sealed class PenArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Mud, ReliefKind.Roofs, 3);
        l.Fence(l.W * 0.15f, 0.35f, l.W * 0.85f, 0.35f, 8, 1.8f);
        l.Fence(l.W * 0.15f, 0.35f, l.W * 0.05f, 0.9f, 5, 1.8f);
        l.Fence(l.W * 0.85f, 0.35f, l.W * 0.95f, 0.9f, 5, 1.8f);
        Kit.Some(l, Kit.Sheep, 5, 0.45f, 0.85f, 0.75f);
    }
}

public sealed class FoldArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Hills, 5);
        // A ring of drystone wall.
        var wall = l.C.Mat("fold wall", Ramps.Stone, Edge.Contour, 8);
        float cx = l.W * 0.5f;
        l.C.Paint((float x, float y, ref Px p) =>
        {
            if (y < l.Horizon) return;
            float d = l.DepthAt(y), ring = MathF.Abs(MathF.Sqrt(MathF.Pow((x - cx) / (l.W * 0.42f), 2) + MathF.Pow((d - 0.55f) / 0.4f, 2)) - 1);
            if (ring > 0.04f + 0.03f * d) return;
            p.M = wall; p.L = (0.2f + 0.3f * l.N.Fbm(x * 0.6f, y, 2)) * l.Li.K + 0.04f; (p.Y, p.P) = l.Li.Tint(0.05f, 0.05f);
        });
        Kit.Some(l, Kit.Sheep, 6, 0.4f, 0.75f, 0.75f);
    }
}

public sealed class CorralArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Dust, ReliefKind.Mesas, 3);
        // A ring of rails round the trampled ground, the horses inside it, the gate standing open.
        float cx = l.W * l.R.R(0.4f, 0.6f);
        for (int i = 0; i < 12; i++)
        {
            float a0 = MathF.PI * 2 * i / 12, a1 = MathF.PI * 2 * (i + 1) / 12;
            if (i == 3) continue;   // the gate
            l.Fence(cx + MathF.Cos(a0) * l.W * 0.42f, 0.5f + MathF.Sin(a0) * 0.32f, cx + MathF.Cos(a1) * l.W * 0.42f, 0.5f + MathF.Sin(a1) * 0.32f, 2, 2.6f);
        }
        Kit.Some(l, Kit.Horse, 3, 0.35f, 0.65f, 0.75f, 0.15f);
    }
}

public sealed class WarrenArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Hills, 3);
        for (int i = 0; i < 6; i++) l.Mound(l.R.R(0, l.W), l.R.R(0.25f, 0.9f), l.R.R(5, 9), 1.5f, GroundKind.Soil);
        l.Scatter("●", 0.015f, 0.08f, 0, 0.3f, 0.3f, 1f, tag: "burrows");
        Kit.Some(l, Kit.Rabbit, 4, 0.4f, 0.9f, 0.65f, 0.15f);
    }
}

public sealed class DitchsideArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Hills, 3);
        float x0 = l.W * l.R.R(0.4f, 0.6f);
        l.Water((x, y) => y > l.Horizon && MathF.Abs(x - x0 - (y - l.Horizon) * 0.8f) < 1 + 8 * l.DepthAt(y) * l.K, 0.95f, 0.3f);
        Kit.Rows(l, "·,ψ", 0.12f, 0.55f, 0.3f, vx: x0 - 30 * l.K);
        Kit.Fringe(l, "|¦ı", 0.15f, 0.7f);
    }
}

public sealed class HedgebankArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Hills, 3);
        l.Mound(l.W * 0.5f, 0.35f, 60, 3, GroundKind.Grass);
        for (int i = 0; i < 12; i++) l.Tree(TreeKind.Shrub, l.W * (i + 0.5f) / 12f, 0.33f, 1.2f);
        l.Scatter("*∙", 0.04f, 0.85f, 0.7f, 0.3f, 0.5f, 1f, tag: "primroses");
    }
}

public sealed class YardArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Mud, ReliefKind.None, horizon: 0.4f);
        l.Hut(l.W * 0.18f, 0.25f, 16, 8, lit: true);
        l.Hut(l.W * 0.82f, 0.3f, 14, 7, thatch: false);
        l.Sprite(l.W * l.R.R(0.4f, 0.6f), 0.5f, new[] { " ___", "|___|", "|   |" }, 0.75f, 0.2f);   // a well head
        Kit.Some(l, Kit.Hen, 4, 0.55f, 0.9f, 0.7f, 0.2f);
        l.Fence(-1, 0.4f, l.W * 0.35f, 0.4f, 5, 2);
    }
}
