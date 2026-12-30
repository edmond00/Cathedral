#nullable disable
using System;
using System.Linq;
namespace Cathedral.Game.AreaArt;

// Fields, gardens and the beasts' grounds.

public sealed class VegetableArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.4f, 0.48f), 0.3f);
        l.Relief(ReliefKind.Roofs, 3, 0.2f);
        l.Hedge(l.R.R(1.5f, 2.5f));
        l.Copse(l.R.Chance(0.5f), 0.8f);
        // The field of a market garden: long rows of one crop and another, heads of cabbage, stiff leeks,
        // the beans on their poles, a scarecrow keeping it.
        l.Ground(GroundKind.Mud, null, null, 0.7f);
        var plants = l.R.Chance(0.5f) ? new[] { Plant.Cabbage, Plant.Cabbage, Plant.Leeks } : new[] { Plant.Leeks, Plant.Cabbage, Plant.Beans, Plant.Cabbage };
        StandingRows.Beds(l, 0, l.R.R(0.22f, 0.3f), plants, l.R.R(3f, 3.8f), across: true);
        float sx = l.W * l.R.R(0.15f, 0.85f), sd = l.R.R(0.35f, 0.6f);
        Scarecrow(l, sx, sd);
        l.Birds(l.R.I(2, 5), 0.25f, 0.7f);
        l.Notes.Add("a scarecrow");
    }

    /// <summary>A scarecrow, painted: a pole, the cross-arm with the coat hung on it, a hat.</summary>
    static void Scarecrow(Land l, float x, float d)
    {
        var C = l.C; float u = l.Scale(d) * 4.6f, b = l.YAt(d), lk = 0.5f + 0.6f * l.Li.K;
        byte wood = C.Mat("scarecrow pole", Ramps.Bark, Edge.Contour, 13);
        byte coat = C.Mat("scarecrow coat", Ramps.Cloth, Edge.Contour, 14, bg: 1.3f);
        C.Line(wood, x, b, x, b - 2.4f * u, 0.14f * u, 0.3f * lk + 0.03f, 0.3f);
        C.Line(wood, x - 0.8f * u, b - 1.75f * u, x + 0.8f * u, b - 1.8f * u, 0.12f * u, 0.32f * lk + 0.03f, 0.3f);
        C.Paint((float px, float py, ref Px p) =>
        {
            float t = (py - (b - 1.85f * u)) / (1.0f * u);
            if (t < 0 || t > 1) return;
            float half = (0.25f + 0.55f * (1 - t)) * u;
            float rag = (l.N.Value(px * 1.3f, 9) - 0.5f) * 0.25f * u * t;
            if (MathF.Abs(px - x) > half + rag) return;
            p.M = coat; p.L = (0.55f - 0.35f * t) * lk + 0.04f; p.Y = 0.5f; p.P = 0.1f;
        }, x - u, b - 1.9f * u, x + u, b - 0.8f * u);
        C.Ellipse(coat, x, b - 2.2f * u, 0.22f * u, 0.22f * u, (_, _) => 0.6f * lk + 0.05f, 0.55f, 0.05f);
        C.Line(wood, x - 0.45f * u, b - 2.4f * u, x + 0.45f * u, b - 2.38f * u, 0.12f * u, 0.22f * lk + 0.03f, 0.3f);
        C.Ellipse(wood, x, b - 2.52f * u, 0.22f * u, 0.14f * u, (_, _) => 0.2f * lk + 0.03f, 0.3f);
    }
}

public sealed class GardenArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.42f, 0.5f), 0.3f);
        l.Relief(ReliefKind.Roofs, 4, 0.2f);
        l.Hedge(2);
        // A cottage garden: beds of what is grown in it either side of the path to the door, beans up
        // their poles, flowers along the edges, the fence in front.
        l.Ground(GroundKind.Mud, null, null, 0.7f);
        float half = l.R.R(0.06f, 0.09f);
        PlainsAKit.Path(l, l.Vx, l.Vx, half * l.W / l.K * 0.35f, half * l.W / l.K * 2.2f, wiggle: 0.2f, bright: 0.9f);
        var all = new[] { Plant.Flowers, Plant.Cabbage, Plant.Beans, Plant.Leeks, Plant.Cabbage, Plant.Beans };
        int off = l.R.I(0, all.Length);
        var plants = Enumerable.Range(0, 5).Select(i => all[(i + off) % all.Length]).ToArray();
        plants[0] = Plant.Flowers;   // the path's edge is flowers
        StandingRows.Beds(l, 0, l.R.R(0.32f, 0.42f), plants, l.R.R(3.2f, 4f), across: true, lane: half * 1.3f);
        l.Hut(l.Vx, 0.04f, 10, 5, lit: true);
        if (l.R.Chance(0.5f)) { l.Sprite(l.W * l.R.R(0.08f, 0.2f), 0.78f, new[] { " _", "(_)", "(_)" }, 0.65f, 0.45f); l.Notes.Add("a skep"); }
        Pens.Run(l, PenWall.Rails, -1, 0.97f, l.Vx - half * l.W * 1.4f, 0.97f, 0.45f);
        Pens.Run(l, PenWall.Rails, l.Vx + half * l.W * 1.4f, 0.97f, l.W + 1, 0.97f, 0.45f);
        l.Notes.Add(plants.Contains(Plant.Beans) ? "beans up their poles" : "beds of cabbages");
    }
}

public sealed class HerbArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.36f, 0.44f), 0.3f);
        l.Relief(ReliefKind.Roofs, 3, 0.2f);
        l.Hedge(2);
        // A physic garden laid out in squares: beds edged with boards, each of one herb, between paths
        // of gravel crossing in perspective, a sundial where the two middle paths meet.
        l.Ground(GroundKind.Gravel, null, null, 0.9f);
        var C = l.C; var N = l.N;
        float bx = l.R.R(0.36f, 0.46f), bz = l.R.R(1.1f, 1.5f), pathW = l.R.R(0.12f, 0.16f);
        float shift = l.R.R(0f, 1f);
        var herbs = new[] { Ramps.Shoots, Ramps.Leafy, Ramps.Heath, Ramps.Moss, Ramps.Vine };
        var mats = herbs.Select((r, i) => C.Mat($"herb bed {i}", r, Edge.Contour, 8, bg: 1.3f)).ToArray();
        byte board = C.Mat("bed boards", Ramps.Wood, Edge.Contour, 9);
        float lk = 0.4f + 0.6f * l.Li.K, vx = l.Vx, hz = l.Horizon, depth = MathF.Max(1, l.H - hz), o = l.R.R(0, 200);
        var (ty, tp) = l.Li.Tint(0.3f, 0.08f);
        C.Paint((float px, float py, ref Px p) =>
        {
            float dy = py - hz; if (dy < 0.5f) return;
            float X = (px - vx) / dy * depth / l.W / bx + pathW * 0.5f, Z = depth / dy / bz + shift;
            float ix = MathF.Floor(X), iz = MathF.Floor(Z), fx = X - ix, fz = Z - iz;
            float pw = pathW, pz = pathW * bx / bz;
            if (fx < pw || fz < pz) return;                         // the gravel
            float ex = MathF.Min(fx - pw, 1 - fx) * bx * l.W * dy / depth, ez = MathF.Min(fz - pz, 1 - fz);
            int kind = (int)(N.H((int)ix + 50, (int)iz + 50) * herbs.Length);
            float d = dy / depth;
            if (ex < 0.7f || ez < 0.06f) { p.M = board; p.L = (0.55f + 0.2f * d) * lk + 0.04f; p.Y = 0.45f; p.P = tp; return; }
            float t = kind switch
            {
                0 => N.Fbm(o + px * 1.6f, py * 2.4f, 2),                            // fine and close
                1 => MathF.Max(0, 1 - MathF.Abs(MathF.Sin(fx * 9) * MathF.Sin(fz * 7))) * 0.6f + 0.3f * N.Fbm(px, py, 2),   // round tufts
                2 => 0.4f + 0.5f * MathF.Abs(MathF.Sin(px * 1.7f + N.Fbm(o + px * 0.2f, py, 2) * 3)),            // spiky
                _ => N.Fbm(o + 30 + px * 0.6f, py * 0.9f, 3),
            };
            p.M = mats[kind]; p.L = (0.18f + 0.65f * t) * (0.6f + 0.5f * d) * lk + 0.03f; p.Y = ty; p.P = tp;
        }, 0, hz, l.W, l.H);
        // The sundial: a pillar and its plate, where the middle paths cross.
        // Where the middle path crosses the first cross-path beyond the near beds.
        float zc = MathF.Ceiling(1 / bz + shift) - shift + pathW * bx / bz * 0.5f;
        float sd = Math.Clamp(1 / (zc * bz), 0.3f, 0.75f);
        float su = l.Scale(sd) * 4, sb = l.YAt(sd);
        byte stone = C.Mat("sundial", Ramps.Stone, Edge.Contour, 13, bg: 1.2f);
        C.Line(stone, vx, sb, vx, sb - 1.6f * su, 0.4f * su, 0.75f * lk + 0.08f, 0.15f);
        C.Line(stone, vx - 0.35f * su, sb, vx + 0.35f * su, sb, 0.3f * su, 0.55f * lk + 0.05f, 0.15f);
        C.Ellipse(stone, vx, sb - 1.65f * su, 0.6f * su, 0.18f * su, (_, _) => 0.95f * lk + 0.08f, 0.3f);
        C.Line(stone, vx, sb - 1.72f * su, vx + 0.3f * su, sb - 2.0f * su, 0.12f * su, 0.6f * lk, 0.4f);
        l.Notes.Add("a sundial");
        l.Near("♣ψ*%", 0.3f, 0.8f, 0.3f, 0.15f);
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
        l.Heavens(l.R.R(0.46f, 0.52f), 0.25f);
        l.Relief(ReliefKind.Hills, 5, 0.2f);
        l.Copse(true, 0.9f);
        // Vines trained along wires, post after post, each row standing on its own line to the point
        // and the lane between them leading the eye in.
        l.Ground(GroundKind.Grass, null, null, 0.5f);
        StandingRows.Vines(l, l.R.I(6, 9), l.R.R(0.13f, 0.17f), l.R.R(5f, 6.5f), grapes: l.R.Chance(0.7f));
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
        // Post and rail across the far side, a gate in it, the near run coming down one side.
        float side = l.R.Chance(0.5f) ? -1 : 1;
        Pens.Run(l, PenWall.Rails, -1, 0.2f, l.W + 1, 0.2f, 0.9f, gateAt: l.R.R(0.25f, 0.75f));
        Pens.Run(l, PenWall.Rails, side < 0 ? -2 : l.W + 2, 0.98f, side < 0 ? l.W * 0.06f : l.W * 0.94f, 0.2f, 0.9f);
        int n = l.R.I(1, 4);
        Livestock.Flock(l, LivestockKind.Horse, n, l.W * 0.2f, l.W * 0.8f, 0.3f, 0.7f, grazing: 0.6f);
        l.Notes.Add(n == 1 ? "a horse at grass" : "horses at grass");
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
        // Wattle hurdles round three sides, the near side open to the viewer, the sheep penned in them.
        float a = l.R.R(0.1f, 0.2f), b = l.R.R(0.8f, 0.9f), back = l.R.R(0.3f, 0.4f);
        Pens.Run(l, PenWall.Wattle, l.W * a, back, l.W * b, back);
        Pens.Run(l, PenWall.Wattle, -2, 1f, l.W * a, back);
        Pens.Run(l, PenWall.Wattle, l.W * b, back, l.W + 2, 1f);
        l.Scatter("~-", 0.12f, 0.5f, 0.5f, 0, back + 0.05f, 1f, tag: "straw");
        Livestock.Flock(l, LivestockKind.Sheep, l.R.I(5, 9), l.W * (a + 0.08f), l.W * (b - 0.08f), back + 0.08f, 0.8f, grazing: 0.3f);
        l.Notes.Add("sheep in the hurdles");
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
        Livestock.Flock(l, LivestockKind.Sheep, l.R.I(4, 8), cx - l.W * 0.3f, cx + l.W * 0.3f, 0.3f, 0.75f, 0.8f, grazing: 0.6f);
        l.Notes.Add("sheep in the fold");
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
        // The far half of the ring first, the horses inside, then the near half before them.
        const int seg = 16;
        int gate = l.R.I(2, 6);
        void Ring(bool far)
        {
            for (int i = 0; i < seg; i++)
            {
                float a0 = MathF.PI * 2 * i / seg, a1 = MathF.PI * 2 * (i + 1) / seg;
                if (i == gate || (MathF.Sin((a0 + a1) / 2) < 0) != far) continue;
                Pens.Run(l, PenWall.Rails, cx + MathF.Cos(a0) * l.W * 0.46f, 0.5f + MathF.Sin(a0) * 0.36f, cx + MathF.Cos(a1) * l.W * 0.46f, 0.5f + MathF.Sin(a1) * 0.36f, 0.85f);
            }
        }
        Ring(true);
        // The snubbing post in the middle, the ground trodden round it.
        var post = l.C.Mat("snubbing post", Ramps.Wood, Edge.Contour, 9);
        float ps = l.Scale(0.5f);
        l.C.Line(post, cx, l.YAt(0.5f), cx, l.YAt(0.5f) - 4 * ps, 0.5f * ps, 0.45f * l.Li.K + 0.05f, 0.4f);
        Livestock.Flock(l, LivestockKind.Horse, l.R.I(2, 5), cx - l.W * 0.3f, cx + l.W * 0.3f, 0.3f, 0.72f, grazing: 0.2f);
        Ring(false);
        l.Notes.Add("horses in the ring");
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
        Livestock.Flock(l, LivestockKind.Rabbit, l.R.I(4, 9), l.W * 0.08f, l.W * 0.92f, 0.45f, 0.95f, 2f, grazing: 0.5f);
        l.Notes.Add("rabbits out of their holes");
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
        l.Heavens(l.R.R(0.36f, 0.44f), 0.3f);
        l.Relief(ReliefKind.Treeline, 4, 0.6f);
        l.Ground(GroundKind.Mud);
        // How the yard is shut in is the seed's: a house and a barn either side, one long range across
        // the back, or the house on one hand and the yard open to the fields on the other.
        switch (l.R.I(0, 3))
        {
            case 0:
                l.Hut(l.W * l.R.R(0.12f, 0.26f), l.R.R(0.2f, 0.3f), l.R.R(13, 17), 8, lit: true);
                l.Hut(l.W * l.R.R(0.74f, 0.88f), l.R.R(0.25f, 0.35f), l.R.R(12, 16), 7, thatch: false);
                l.Notes.Add("the house and the barn");
                break;
            case 1:
                float cx = l.W * l.R.R(0.35f, 0.65f), d = l.R.R(0.12f, 0.2f);
                l.Hut(cx - l.Scale(d) * 14, d, 16, 7, lit: true);
                l.Hut(cx + l.Scale(d) * 14, d, 16, 7, thatch: l.R.Chance(0.5f));
                l.Notes.Add("a range of buildings across it");
                break;
            default:
                bool left = l.R.Chance(0.5f);
                l.Hut(l.W * (left ? l.R.R(0.12f, 0.22f) : l.R.R(0.78f, 0.88f)), l.R.R(0.28f, 0.4f), l.R.R(16, 20), 9, lit: true);
                Pens.Run(l, PenWall.Rails, left ? l.W * 0.45f : -1, 0.35f, left ? l.W + 1 : l.W * 0.55f, 0.35f, 0.6f, 0.5f);
                l.Notes.Add("the yard open to the fields");
                break;
        }
        l.Sprite(l.W * l.R.R(0.35f, 0.65f), l.R.R(0.42f, 0.58f), new[] { " ___", "|___|", "|   |" }, 0.75f, 0.2f);   // a well head
        Livestock.Flock(l, LivestockKind.Hen, l.R.I(3, 9), l.W * 0.1f, l.W * 0.9f, 0.45f, 0.95f, grazing: 0.6f);
        if (l.R.Chance(0.5f)) { Livestock.Draw(l, LivestockKind.Pig, l.W * l.R.R(0.3f, 0.7f), l.R.R(0.6f, 0.8f), l.R.Pick(-1, 1), 1, true); l.Notes.Add("a pig loose"); }
        if (l.R.Chance(0.5f)) l.Fence(-1, 0.42f, l.W * 0.35f, 0.42f, 5, 2);
        l.Near("'/\\~", 0.25f, 0.65f, 0.6f);
    }
}
