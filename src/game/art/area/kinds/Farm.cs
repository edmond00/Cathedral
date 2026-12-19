#nullable disable
using System.Linq;
namespace Cathedral.Game.AreaArt;

// Fields, gardens and the beasts' grounds.

public sealed class VegetableArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.32f, 0.4f), 0.3f);
        l.Relief(ReliefKind.Roofs, 3, 0.2f);
        l.Hedge(l.R.R(1.5f, 2.5f));
        l.Copse(l.R.Chance(0.5f), 0.8f);
        l.CropRows(Ramps.Leafy, 0.3f, 0.5f, 0.65f, wind: false, heads: 1f);
        l.Near("@◎§", 0.25f, 0.8f, 0.35f);
        l.Sprite(l.W * l.R.R(0.15f, 0.85f), l.R.R(0.35f, 0.6f), new[] { "_o_", " | ", "/ \\" }, 0.55f, 0.1f);   // a scarecrow
        l.LeadFence(l.R.Chance(0.5f) ? -1 : 1);
        l.Birds(l.R.I(2, 5), 0.25f, 0.7f);
    }
}

public sealed class GardenArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.34f, 0.42f), 0.3f);
        l.Relief(ReliefKind.Roofs, 4, 0.2f);
        l.Hedge(2);
        // Beds of several plants either side of a path running to the cottage.
        var ramps = new[] { Ramps.Leafy, Ramps.Shoots, Ramps.Vine, Ramps.Stubble };
        int off = l.R.I(0, 4);
        float half = l.R.R(0.12f, 0.2f);
        Func<float, float, bool> beds = (x, y) => MathF.Abs(x - l.Vx) > half * (y - l.Horizon) * 2.2f + 0.5f;
        l.Ground(GroundKind.Dust, null, (x, y) => !beds(x, y), 1.2f);
        l.CropRows(null, 0.45f, 0.6f, 0.8f, wind: false, heads: 0.6f, ramps: ramps, band: r => ((r + off) % 4 + 4) % 4, where: beds);
        l.Hut(l.Vx, 0.04f, 10, 5, lit: true);
        l.Near("*✿", 0.12f, 0.9f, 0.8f, 0.25f, rows: 4, where: beds);
        l.Fence(-1, 0.92f, l.W + 1, 0.92f, 14, 1.4f);
    }
}

public sealed class HerbArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.34f, 0.42f), 0.3f);
        l.Relief(ReliefKind.Roofs, 3, 0.2f);
        l.Hedge(2);
        l.Ground(GroundKind.Gravel, null, null, 0.8f);
        // Square beds edged with boards, each its own herb, laid out in the perspective of the paths.
        var ramps = new[] { Ramps.Shoots, Ramps.Vine, Ramps.Leafy, Ramps.Heath, Ramps.Stubble };
        int off = l.R.I(0, 5);
        float vx = l.Vx;
        l.CropRows(null, 0.35f, 0.75f, 0.5f, wind: false, ramps: ramps, band: r => ((r + off) % 5 + 5) % 5,
            where: (x, y) => { float z = (l.H - l.Horizon) / MathF.Max(0.5f, y - l.Horizon); return z % 1.6f < 1.15f; });
        l.Near("♣ψ*%", 0.3f, 0.8f, 0.3f, 0.15f);
        l.Sprite(l.W * l.R.R(0.2f, 0.8f), 0.55f, new[] { " o", "/|\\", "/ \\" }, 0.55f, 0.1f);   // the herbalist
    }
}

public sealed class SeedbedArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.34f, 0.42f), 0.35f);
        l.Relief(ReliefKind.Treeline, 3, 0.4f);
        l.Copse(false, 0.8f);
        // Fine rows of seedlings barely up out of raked soil.
        l.CropRows(Ramps.Shoots, 0.5f, 0.3f, 1.1f, wind: false, bright: 0.85f);
        l.Near(".,'ı", 0.35f, 0.7f, 0.45f);
        l.Sprite(l.W * l.R.R(0.6f, 0.9f), 0.7f, new[] { " _", "(_)", "/ \\" }, 0.6f, 0.2f);   // a watering pot set down
        l.LeadFence(l.R.Chance(0.5f) ? -1 : 1, height: 3.5f);
    }
}

public sealed class StripArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.34f, 0.42f), 0.35f);
        l.Relief(ReliefKind.Hills, 3, 0.15f);
        l.Hedge(l.R.R(1.5f, 3f));
        l.Copse(l.R.Chance(0.6f), l.R.R(0.8f, 1.2f));
        if (l.R.Chance(0.5f))
        {
            l.CropRows(Ramps.Wheat, 0.95f);
            l.Near("ψΨ¥ϒ", 0.4f, 0.75f, 0.95f);
            l.Scatter("*✱•", 0.012f, 0.75f, 0, 0.9f, 0.4f, 1f, tag: "cornflowers");
        }
        else
        {
            // Long strips side by side, each its own crop, all running to the one point.
            l.Notes.Add("strips of several crops");
            var ramps = new[] { Ramps.Wheat, Ramps.Leafy, Ramps.Stubble, Ramps.Shoots };
            int w = l.R.I(2, 4), off = l.R.I(0, 4);
            l.CropRows(null, 0.8f, 0.6f, 0.75f, ramps: ramps, band: r => (((r / w) + off) % 4 + 4) % 4);
            l.Near("ψΨ¦|", 0.3f, 0.7f, 0.8f);
        }
        l.LeadFence(l.R.Chance(0.5f) ? -1 : 1);
        l.Birds(l.R.I(2, 6), 0.25f, 0.7f);
    }
}

public sealed class TerraceArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.2f, 0.26f), 0.35f);
        l.Relief(ReliefKind.Mountains, 5, 0.1f);
        l.Relief(ReliefKind.Hills, 3, 0.7f);
        // Steps of level ground held up by drystone walls, climbing the slope: each tread a band of
        // crop lit from above, each riser a dark wall with a bright lip.
        var wall = l.C.Mat("terrace wall", Ramps.Stone, Edge.Contour, 8);
        var crop = l.C.Mat("terrace crop", Ramps.Wheat, Edge.None, 5, bg: 1.5f);
        int n = 6;
        float ph = l.R.R(0, 6), amp = l.R.R(1, 2.5f) * l.K / 0.75f;
        float o = l.R.R(0, 100);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            if (y < l.Horizon) return;
            float d = l.DepthAt(y);
            float k = MathF.Pow(d, 0.8f) * n;                 // terraces deepen towards the viewer
            float bend = MathF.Sin(x * 0.07f / l.K * 0.75f + ph) * amp / (1 + 4 * (1 - d));
            float t = MathF.Pow(Math.Clamp((y + bend - l.Horizon) / (l.H - l.Horizon), 0, 1), 0.8f) * n;
            float f = t - MathF.Floor(t);
            float riser = 0.18f + 0.1f * d;
            float tex = l.N.Fbm(o + x * 0.9f, y * 1.3f, 2);
            float wind = 0.75f + 0.35f * MathF.Sin(x * 0.18f / l.K + y * 0.55f / l.K + l.N.Fbm(o + x * 0.05f, y * 0.1f, 3) * 7);
            if (f > 1 - riser)
            {
                float lip = (f - (1 - riser)) / riser;
                p.M = wall; p.L = ((lip < 0.25f ? 0.75f : 0.18f) + 0.25f * l.N.Fbm(x * 0.6f, y, 2)) * (0.35f + 0.65f * l.Li.K) + 0.03f;
                (p.Y, p.P) = l.Li.Tint(0.15f, 0.05f);
            }
            else
            {
                p.M = crop; p.L = (0.35f + 0.3f * d + 0.3f * tex) * wind * (0.35f + 0.65f * l.Li.K);
                (p.Y, p.P) = l.Li.Tint(0.85f * (0.6f + 0.4f * wind), l.Li.Dark ? 0.55f : 0f);
            }
        }, 0, l.Horizon, l.W, l.H);
        l.Near("ψΨ¥", 0.35f, 0.75f, 0.9f);
        Kit.Some(l, Kit.Figure, 1, 0.3f, 0.7f, 0.6f);
    }
}

public sealed class PaddyArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.3f, 0.4f), 0.35f);
        l.Relief(ReliefKind.Hills, 4, 0.2f);
        l.Hedge(2, ReliefKind.Palms);
        if (l.R.Chance(0.5f))
        {
            l.Notes.Add("terraced mirrors");
            // Terraced mirrors: bands of standing water stepping down, each holding the sky, a dark bund between.
            l.Ground(GroundKind.Mud);
            l.Water((x, y) => { float t = MathF.Pow(l.DepthAt(y), 0.8f) * 6; return t - MathF.Floor(t) < 0.82f; }, 0.95f, -0.2f);
            l.CropRows(Ramps.Shoots, 0.6f, 0.25f, 1.2f, wind: false, soil: new[] { " " }, where: (x, y) => l.DepthAt(y) > 0.55f, bright: 0.9f);
        }
        else
        {
            // Rice in rows standing in water, the sky lying between the rows.
            l.Ground(GroundKind.Mud);
            l.Water((x, y) => true, 0.95f, -0.2f);
            l.CropRows(Ramps.Shoots, 0.55f, 0.45f, 0.75f, soil: new[] { " " }, where: (x, y) => { float u = (x - l.Vx) / MathF.Max(0.4f, y - l.Horizon) * 0.75f * 6 * 0.75f / l.K; return u - MathF.Floor(u) < 0.55f; });
        }
        l.Near("ı|ψ'", 0.3f, 0.7f, 0.55f);
        Kit.Some(l, Kit.Figure, 2, 0.4f, 0.8f, 0.6f);
    }
}

public sealed class PlantationArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.3f, 0.4f), 0.35f);
        l.Relief(ReliefKind.Hills, 5, 0.25f);
        l.Hedge(3, ReliefKind.Palms);
        l.CropRows(Ramps.Vine, 0.35f, 0.72f, 0.55f);
        l.Near("%&♣", 0.3f, 0.75f, 0.3f);
        Kit.Some(l, Kit.Figure, 2, 0.3f, 0.7f, 0.6f);
    }
}

public sealed class OrchardArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.32f, 0.4f), 0.3f);
        l.Relief(ReliefKind.Hills, 3, 0.2f);
        l.Hedge(2);
        l.Ground(GroundKind.Grass);
        // Trees in two ranks running to the vanishing point: the avenue between them leads the eye.
        float gap = l.R.R(0.36f, 0.44f);
        var spots = new List<(float x, float d)>();
        int n = 4;
        for (int side = -1; side <= 1; side += 2)
            for (int k = 0; k < n; k++)
            {
                float d = 0.1f + 0.85f * MathF.Pow(k / (n - 1f), 1.7f);
                spots.Add((l.Vx + side * gap * l.W * (0.25f + 0.75f * d), d));
            }
        // Fruit trees at the size of trees: at 1 they stood knee-high to the avenue they line.
        foreach (var (x, d) in spots.OrderBy(s => s.d)) if (x > -10 && x < l.W + 10) l.Tree(TreeKind.Fig, x, d, 1.7f, 0.2f);
        l.Near("ó●'", 0.12f, 0.8f, 0.6f, 0.3f);
        l.Sprite(l.Vx + l.R.R(-0.1f, 0.1f) * l.W, 0.7f, new[] { "|\\", "| \\", "|  \\" }, 0.6f, 0.4f);   // a ladder
    }
}

public sealed class VineyardArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.28f, 0.34f), 0.25f);
        l.Relief(ReliefKind.Hills, 5, 0.2f);
        l.Copse(true, 0.9f);
        // Vines trained along wires, post after post, each row its own line to the point.
        l.CropRows(Ramps.Vine, 0.3f, 0.5f, 0.6f, wind: false, heads: 0.9f, p: 0.15f);
        l.Near("♣&●", 0.3f, 0.75f, 0.2f, 0.5f);
        l.Scatter("●", 0.04f, 0.6f, 0f, 0.9f, 0.5f, 1f, tag: "grapes");
        l.LeadFence(l.R.Chance(0.5f) ? -1 : 1, 10, 4.5f);
    }
}

public sealed class ThreshingArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.34f, 0.42f), 0.3f);
        l.Relief(ReliefKind.Hills, 3, 0.2f);
        l.Copse(true);
        l.CropRows(Ramps.Stubble, 0.8f, 0.5f, 0.7f, wind: false);
        // The beaten floor: a round of flags swept clean, straw heaped at its edge.
        l.Ground(GroundKind.Flags, null, l.Pond(l.W * 0.5f, 0.6f, 26, 0.05f), 1.1f);
        l.Mound(l.W * 0.14f, 0.45f, 9, 6, GroundKind.Straw);
        l.Mound(l.W * 0.86f, 0.35f, 7, 4, GroundKind.Straw);
        l.Sprite(l.W * l.R.R(0.35f, 0.65f), 0.6f, new[] { "|", "|", "o" }, 0.6f, 0.4f);       // a flail
        Kit.Some(l, Kit.Figure, 2, 0.45f, 0.7f, 0.6f);
        l.Near("'`/\\", 0.3f, 0.75f, 0.8f);
    }
}

public sealed class PaddockArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.34f, 0.42f), 0.35f);
        l.Relief(ReliefKind.Hills, 3, 0.2f);
        l.Hedge(2);
        l.Copse(l.R.Chance(0.5f));
        l.Ground(GroundKind.Grass);
        l.Fence(-1, 0.22f, l.W + 1, 0.22f, 12, 2f);
        l.LeadFence(l.R.Chance(0.5f) ? -1 : 1);
        Kit.Some(l, Kit.Horse, 2, 0.4f, 0.8f, 0.6f, 0.1f);
        l.Near("ψʷ\"", 0.3f, 0.7f, 0.35f);
    }
}

public sealed class PenArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.34f, 0.42f), 0.3f);
        l.Relief(ReliefKind.Roofs, 3, 0.4f);
        l.Ground(GroundKind.Mud);
        // Hurdles round three sides, the near side open to the viewer.
        l.Fence(l.W * 0.12f, 0.3f, l.W * 0.88f, 0.3f, 9, 2f);
        l.Fence(l.W * 0.12f, 0.3f, -2, 1f, 6, 2f);
        l.Fence(l.W * 0.88f, 0.3f, l.W + 2, 1f, 6, 2f);
        Kit.Some(l, Kit.Sheep, 5, 0.4f, 0.85f, 0.8f);
        l.Near("~-≈", 0.25f, 0.5f, 0.3f, 0.15f);
    }
}

public sealed class FoldArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.3f, 0.38f), 0.35f);
        l.Relief(ReliefKind.Hills, 6, 0.3f);
        l.Ground(GroundKind.Grass);
        // A ring of drystone wall, its top lit and its face dark.
        var wall = l.C.Mat("fold wall", Ramps.Stone, Edge.Contour, 8);
        float cx = l.W * l.R.R(0.4f, 0.6f);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            if (y < l.Horizon) return;
            float d = l.DepthAt(y);
            float r = MathF.Sqrt(MathF.Pow((x - cx) / (l.W * 0.42f), 2) + MathF.Pow((d - 0.55f) / 0.4f, 2)) - 1;
            float thick = 0.05f + 0.04f * d;
            if (MathF.Abs(r) > thick) return;
            float top = (r + thick) / (2 * thick);
            p.M = wall; p.L = ((top < 0.3f ? 0.7f : 0.22f) + 0.25f * l.N.Fbm(x * 0.6f, y, 2)) * (0.3f + 0.7f * l.Li.K) + 0.03f;
            (p.Y, p.P) = l.Li.Tint(0.1f, 0.05f);
        });
        Kit.Some(l, Kit.Sheep, 6, 0.4f, 0.75f, 0.8f);
        l.Near("ʷ\",", 0.3f, 0.65f, 0.25f);
    }
}

public sealed class CorralArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.34f, 0.42f), 0.25f);
        l.Relief(ReliefKind.Mesas, 4, 0.3f);
        l.Ground(GroundKind.Dust);
        // A ring of rails round the trampled ground, the horses inside it, the gate standing open.
        float cx = l.W * l.R.R(0.4f, 0.6f);
        for (int i = 0; i < 12; i++)
        {
            float a0 = MathF.PI * 2 * i / 12, a1 = MathF.PI * 2 * (i + 1) / 12;
            if (i == 3) continue;   // the gate
            l.Fence(cx + MathF.Cos(a0) * l.W * 0.42f, 0.5f + MathF.Sin(a0) * 0.32f, cx + MathF.Cos(a1) * l.W * 0.42f, 0.5f + MathF.Sin(a1) * 0.32f, 2, 2.6f);
        }
        Kit.Some(l, Kit.Horse, 3, 0.35f, 0.65f, 0.75f, 0.15f);
        l.Near(".:∙~", 0.3f, 0.6f, 0.5f);
    }
}

public sealed class WarrenArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.34f, 0.42f), 0.35f);
        l.Relief(ReliefKind.Hills, 4, 0.25f);
        l.Hedge(2);
        l.Ground(GroundKind.Grass);
        for (int i = 0; i < 6; i++) l.Mound(l.R.R(0, l.W), l.R.R(0.25f, 0.9f), l.R.R(5, 9), 1.5f, GroundKind.Soil);
        l.Scatter("●", 0.015f, 0.05f, 0, 0.3f, 0.3f, 1f, tag: "burrows");
        Kit.Some(l, Kit.Rabbit, 4, 0.4f, 0.9f, 0.7f, 0.15f);
        l.Near("ʷ\",'", 0.3f, 0.65f, 0.3f);
    }
}

public sealed class DitchsideArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.34f, 0.42f), 0.35f);
        l.Relief(ReliefKind.Hills, 3, 0.2f);
        l.Hedge(2);
        l.Copse(l.R.Chance(0.5f));
        // A cut ditch running straight to the point, a field of rows on one side of it.
        float side = l.R.Chance(0.5f) ? -1 : 1;
        float x0 = l.Vx + side * l.W * 0.15f;
        Func<float, float, bool> ditch = (x, y) => MathF.Abs(x - (l.Vx + (x0 - l.Vx) * l.DepthAt(y))) < 0.4f + 5 * l.DepthAt(y) * l.K;
        l.Ground(GroundKind.Grass);
        l.CropRows(Ramps.Wheat, 0.9f, where: (x, y) => side * (x - (l.Vx + (x0 - l.Vx) * l.DepthAt(y))) < -(1 + 6 * l.DepthAt(y) * l.K));
        l.Water((x, y) => y > l.Horizon && ditch(x, y), 0.95f, 0.2f);
        l.Near("|¦ı", 0.2f, 0.6f, 0.3f, where: (x, y) => !ditch(x, y));
    }
}

public sealed class HedgebankArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.3f, 0.38f), 0.35f);
        l.Relief(ReliefKind.Hills, 3, 0.2f);
        l.Ground(GroundKind.Grass);
        // The bank running across the picture, dark under its hedge, a lane at its foot.
        float d0 = l.R.R(0.3f, 0.45f);
        l.Mound(l.W * 0.5f, d0, 70, 3.5f, GroundKind.Grass);
        for (int i = 0; i < 14; i++) l.Tree(TreeKind.Shrub, l.W * (i + l.R.R(0.2f, 0.8f)) / 13f - 2, d0 - 0.02f, l.R.R(1.1f, 1.5f), 0.35f);
        l.Track(l.Vx, l.W * l.R.R(0.3f, 0.7f), 2, 16);
        l.Scatter("*∙", 0.04f, 0.85f, 0.7f, 0.3f, d0 + 0.05f, 1f, tag: "primroses");
        l.Near("ʷ\"*", 0.3f, 0.7f, 0.35f, 0.1f);
    }
}

public sealed class YardArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.36f, 0.42f), 0.3f);
        l.Relief(ReliefKind.Treeline, 4, 0.6f);
        l.Ground(GroundKind.Mud);
        l.Hut(l.W * 0.2f, 0.25f, 16, 8, lit: true);
        l.Hut(l.W * 0.8f, 0.3f, 14, 7, thatch: false);
        l.Sprite(l.W * l.R.R(0.4f, 0.6f), 0.5f, new[] { " ___", "|___|", "|   |" }, 0.75f, 0.2f);   // a well head
        Kit.Some(l, Kit.Hen, 4, 0.55f, 0.9f, 0.75f, 0.2f);
        l.Fence(-1, 0.42f, l.W * 0.35f, 0.42f, 5, 2);
        l.Near("'/\\~", 0.25f, 0.65f, 0.6f);
    }
}
