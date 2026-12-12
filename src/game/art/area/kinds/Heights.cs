#nullable disable
namespace Cathedral.Game.AreaArt;

// Mountains and broken ground: tops, ridges, walls, gullies and the shelters among them.

public sealed class SummitArt : LandArt
{
    protected override void Compose(Land l)
    {
        // On top: the ranges and the country far below, the crown of rock under foot, the cairn on it.
        l.Heavens(l.R.R(0.4f, 0.46f), 0.3f);
        l.Relief(ReliefKind.Peaks, 5, 0f, snow: true);
        l.Relief(ReliefKind.Mountains, 3, 0.15f, snow: true);
        l.Ground(GroundKind.Meadow, null, null, 0.45f);
        l.Mist(0.45f, l.Horizon);
        float cx = l.W * l.R.R(0.35f, 0.65f), crown = l.H * 0.62f, o = l.R.R(0, 100);
        byte rock = l.C.Mat("summit crown", Ramps.Rock, Edge.Contour, 9, bg: 1.2f);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float u = (x - cx) / (l.W * 0.6f);
            float top = crown + u * u * l.H * 0.5f + (l.N.Fbm(o + x * 0.2f, 1, 3) - 0.5f) * 2.5f * l.K;
            if (y < top) return;
            float lit = Math.Clamp(0.55f + (l.Sun.x > x ? 0.2f : -0.15f) + (y - top < 1 ? 0.25f : 0), 0, 1);
            p.M = rock; p.L = (0.25f + 0.55f * lit * (0.7f + 0.4f * l.N.Fbm(x * 0.5f, y * 0.7f, 2))) * l.Li.K + 0.04f;
            (p.Y, p.P) = l.Li.Tint(0.05f, 0.1f);
        });
        l.Horizon = crown;   // the cairn stands on the crown
        l.Cairn(cx + l.R.R(-3, 3), 0.02f, 2.4f);
        l.Birds(2, 0.5f, 0.8f);
        l.Notes.Add("a cairn on the top");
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
        l.Heavens(l.R.R(0.4f, 0.46f), 0.3f);
        // Two shoulders of mountain and the saddle between them, the far side's peaks beyond it.
        float mid = l.W * l.R.R(0.4f, 0.6f);
        l.Relief(ReliefKind.Peaks, 5, 0.05f, snow: true);
        l.Relief(ReliefKind.Mountains, 20, 0.75f, snow: true, shape: x => 0.18f + 0.82f * MathF.Min(1, MathF.Pow(MathF.Abs(x - mid) / (l.W * 0.42f), 1.4f)));
        l.Ground(l.R.Chance(0.5f) ? GroundKind.Snow : GroundKind.Gravel);
        l.Track(mid, l.W * l.R.R(0.35f, 0.65f), 0.6f, 5, GroundKind.Gravel, 4);
        if (l.R.Chance(0.5f)) { l.Cairn(mid + l.R.R(-4, 4), 0.15f, 1f); l.Notes.Add("a cairn on the pass"); }
        l.Scatter("\\'", 0.06f, 0.7f, 0, 0.3f, 0.2f, 1f, tag: "wind");
    }
}

public sealed class CouloirArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.15f, 0.2f, bodies: false);
        // The gully of snow climbing steeply between the walls, narrowing to the sky.
        l.Ground(GroundKind.Snow, l.H * 0.12f);
        l.Scatter("▪·", 0.05f, 0.7f, 0, 0.2f, 0, 1f, tag: "debris");
        l.Wall(true, l.W * 0.3f, 0, 3, lean: 0.22f);
        l.Wall(false, l.W * 0.7f, 0, 3, lean: 0.22f);
    }
}

public sealed class ChuteArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.2f, 0.2f);
        l.Ground(GroundKind.Snow, l.H * 0.2f);
        // A fan of rubble poured down the chute.
        l.Ground(GroundKind.Gravel, null, (x, y) => MathF.Abs(x - l.W * 0.5f) < (y - l.Horizon) * 0.6f + 1, 0.9f);
        l.Scatter("▪■o", 0.1f, 0.8f, 0, 0.3f, 0, 1f, (x, y) => MathF.Abs(x - l.W * 0.5f) < (y - l.Horizon) * 0.7f + 1, "debris");
        l.Wall(true, l.W * 0.3f, 0, 7);
        l.Wall(false, l.W * 0.7f, 0, 7);
    }
}

public sealed class CragArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.3f, 0.36f), 0.4f);
        l.Relief(ReliefKind.Mountains, 4, 0f);
        l.Ground(GroundKind.Grass, null, null, 0.7f);
        // One crag of broken rock standing out of the slope, its scree at its foot.
        float x = l.W * l.R.R(0.3f, 0.7f), half = l.W * l.R.R(0.22f, 0.3f), foot = l.YAt(0.45f);
        l.Relief(ReliefKind.Crags, 20, 0.7f, baseY: foot, x0: x - half, x1: x + half,
            shape: px => MathF.Max(0, 1 - MathF.Pow((px - x) / half, 2)));
        for (int i = 0; i < 5; i++) l.Boulder(x + l.R.R(-1, 1) * half, l.R.R(0.47f, 0.6f), l.R.R(0.6f, 1.2f));
        l.Scatter("▪·", 0.06f, 0.55f, 0, 0.1f, 0.45f, 0.7f, (px, py) => MathF.Abs(px - x) < half, "scree");
        l.Birds(2, 0.4f, 0.7f);
    }
}

public sealed class RockArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Hills, 3, horizon: 0.4f);
        // One great rock alone, big enough to climb, lichen on its lit shoulder.
        float x = l.W * l.R.R(0.35f, 0.65f);
        l.Boulder(x, 0.55f, 5.2f);
        l.Boulder(x + l.Scale(0.6f) * 9, 0.62f, 1.6f);
        l.Scatter("♣%", 0.06f, 0.6f, 0.1f, 0.1f, 0.4f, 1f, tag: "lichen");
        l.Scatter("ψʷ\"", 0.12f, 0.55f, 0.2f, 0, 0.6f, 1f);
    }
}

public sealed class BoulderArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Mountains, 6, horizon: 0.38f);
        // A field of erratics dropped by the ice, near ones bigger than a cart.
        var spots = new List<(float x, float d, float s)>();
        for (int i = 0; i < 9; i++) spots.Add((l.R.R(-2, l.W + 2), l.R.R(0.05f, 0.95f), l.R.R(1.2f, 2.6f)));
        foreach (var (x, d, s) in spots.OrderBy(t => t.d)) l.Boulder(x, d, s);
        l.Scatter("ψʷ\"", 0.15f, 0.6f, 0.2f, 0, 0.5f, 1f);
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
        l.Ground(GroundKind.Gravel, l.H * 0.22f);
        l.Water(l.River(l.W * 0.5f, l.W * l.R.R(0.4f, 0.6f), 0.4f, 3, 4), 0.4f, from: l.H * 0.25f);
        l.Boulders(4, 0.3f, 1f, 0.9f);
        l.Wall(true, l.W * 0.3f, l.H * 0.05f, 6);
        l.Wall(false, l.W * 0.7f, l.H * 0.05f, 6);
    }
}

public sealed class GorgeArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.18f, 0.2f);
        l.Ground(GroundKind.Rock, l.H * 0.18f, null, 0.7f);
        l.Water(l.River(l.W * 0.5f, l.W * 0.5f, 3, 30, 3), 0.2f, from: l.H * 0.3f);
        l.Mist(0.3f, l.H * 0.3f);
        l.Wall(true, l.W * 0.32f, 0, 5, 0.9f, strata: true);
        l.Wall(false, l.W * 0.68f, 0, 5, 0.9f, strata: true);
    }
}

public sealed class RavineArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.2f, 0.3f);
        l.Ground(GroundKind.Moss, l.H * 0.2f);
        l.Water(l.River(l.W * 0.5f, l.W * l.R.R(0.4f, 0.6f), 0.3f, 3, 5), 0.5f, from: l.H * 0.25f);
        l.Trees(TreeKind.Birch, 3, 0.2f, 0.7f, 0.9f, x0: l.W * 0.35f, x1: l.W * 0.65f);
        l.Scatter("♣%", 0.1f, 0.5f, 0.15f, 0, 0.2f, 1f, tag: "ferns");
        l.Wall(true, l.W * 0.36f, 0, 7);
        l.Wall(false, l.W * 0.64f, 0, 7);
    }
}

public sealed class CleftArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.1f, 0f, 20, bodies: false);
        l.Ground(GroundKind.Rock, l.H * 0.1f, null, 0.6f);
        l.Wall(true, l.W * 0.44f, 0, 3, 0.8f);
        l.Wall(false, l.W * 0.56f, 0, 3, 0.8f);
        // A chockstone jammed between the walls overhead.
        if (l.R.Chance(0.6f))
        {
            byte m = l.C.Mat("chockstone", Ramps.Rock, Edge.Contour, 12);
            float cy = l.H * l.R.R(0.25f, 0.4f);
            l.C.Ellipse(m, l.W * 0.5f, cy, l.W * 0.09f, 1.6f * l.K, (x, y) => (0.25f + 0.35f * MathF.Max(0, cy - y)) * l.Li.K + 0.04f);
            l.Notes.Add("a chockstone overhead");
        }
    }
}

public sealed class ChasmArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.08f, 0f, 20, bodies: false);
        l.Ground(GroundKind.Rock, l.H * 0.08f, null, 0.4f);
        l.Mist(0.5f, l.H * 0.2f);
        l.Wall(true, l.W * 0.4f, 0, 5, 0.7f, strata: true);
        l.Wall(false, l.W * 0.6f, 0, 5, 0.7f, strata: true);
        // The lip we stand on, and the rope bridge or the fallen tree across the gap.
        l.Ground(GroundKind.Gravel, l.H * 0.78f, (x, y) => true, 0.7f);
        byte rope = l.C.Mat("span", new[] { "." }, Edge.Linear, 14);
        float y0 = l.H * l.R.R(0.35f, 0.5f);
        if (l.R.Chance(0.5f))
        {
            l.C.Curve(rope, 0, y0, l.W * 0.5f, y0 + 3 * l.K, l.W, y0, 0.45f, 0.45f, 0.4f * l.Li.K + 0.06f, 0.3f);
            l.C.Curve(rope, 0, y0 - 2 * l.K, l.W * 0.5f, y0 + 1 * l.K, l.W, y0 - 2 * l.K, 0.35f, 0.35f, 0.32f * l.Li.K + 0.06f, 0.3f);
            l.Notes.Add("a rope bridge");
        }
        else
        {
            l.C.Line(rope, l.W * 0.2f, y0 + 2, l.W * 0.85f, y0 - 1, 1.1f, 0.3f * l.Li.K + 0.05f, 0.3f);
            l.Notes.Add("a fallen trunk across");
        }
        l.Scatter("¬°", 0.04f, 0.5f, 0, 0.1f, 0.85f, 1f, tag: "bones");
    }
}

public sealed class SlotArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(0.06f, 0f, 10, bodies: false);
        l.Ground(GroundKind.Sand, l.H * 0.06f);
        // Sinuous walls polished by floods, glowing where the light bounces down between them.
        float o = l.R.R(0, 100);
        byte[] bands = { l.C.Mat("slotA", Sky.StrataRamp, Edge.Contour, 8, bg: 1.3f), l.C.Mat("slotB", Sky.StrataRamp, Edge.Contour, 9, bg: 1.3f) };
        for (int side = 0; side < 2; side++)
        {
            bool left = side == 0;
            l.C.Paint((float x, float y, ref Px p) =>
            {
                float e = l.W * (left ? 0.45f : 0.55f) + MathF.Sin(y * 0.35f + o + side) * 4 * l.K + (left ? -1 : 1) * MathF.Max(0, y - l.H * 0.6f) * 0.8f;
                float dist = left ? e - x : x - e;
                if (dist < 0) return;
                float swirl = MathF.Sin(y * 1.1f + MathF.Sin(x * 0.25f + o) * 2.5f);
                float glow = MathF.Exp(-dist / (6 * l.K)) * (0.5f + 0.5f * (1 - y / l.H));
                p.M = bands[swirl > 0 ? 0 : 1]; p.L = (0.12f + 0.55f * glow + 0.08f * swirl) * l.Li.K + 0.03f;
                (p.Y, p.P) = l.Li.Tint(0.55f * glow + 0.1f, 0.12f);
            });
        }
        l.Shafts(1, 0.05f);
    }
}

public sealed class WashArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Desert(l, GroundKind.Dust, ReliefKind.Mesas, 7);
        // The dry bed: a broad pale ribbon of gravel and cracked silt between low cut banks.
        var bed = l.River(l.W * l.R.R(0.4f, 0.6f), l.W * l.R.R(0.25f, 0.75f), 3, 26, 10);
        l.Ground(GroundKind.Salt, null, bed, 0.8f);
        l.Scatter("oO°", 0.08f, 0.6f, 0.05f, 0, 0.2f, 1f, bed, "cobbles");
        l.Trees(TreeKind.Shrub, 5, 0.3f, 1f, 0.9f);
        if (l.R.Chance(0.4f)) { l.Trees(TreeKind.Dead, 1, 0.4f, 0.7f, 1.1f); l.Notes.Add("flood wrack"); }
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
        l.Heavens(0.3f, 0.2f);
        // A bowl of cliffs curving round the floor, higher at the back, its tiers in bands.
        float cx = l.W * l.R.R(0.4f, 0.6f);
        l.Relief(ReliefKind.Mesas, 10, 0.7f, shape: x => 0.55f + 0.45f * MathF.Cos(Math.Clamp((x - cx) / l.W * 1.6f, -1.5f, 1.5f)));
        l.Ground(GroundKind.Sand);
        l.Wall(true, l.W * 0.12f, l.H * 0.15f, 3, 0.9f, strata: true);
        l.Wall(false, l.W * 0.88f, l.H * 0.15f, 3, 0.9f, strata: true);
        l.Trees(TreeKind.Shrub, 4, 0.3f, 1f);
        l.Water(l.Pond(cx, 0.35f, 9), 0.95f);
    }
}

public sealed class EyrieArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.5f, 0.6f), 0.4f);
        l.Relief(ReliefKind.Mountains, 4, 0.05f, snow: true);
        l.Ground(GroundKind.Meadow, null, null, 0.6f);              // the valley far below
        l.Mist(0.4f, l.Horizon);
        // The ledge the nest is built on, its lip against the drop.
        float o = l.R.R(0, 100), lipY = l.H * 0.74f;
        byte ledge = l.C.Mat("eyrie ledge", Ramps.Rock, Edge.Contour, 9, bg: 1.2f);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float lip = lipY + (l.N.Fbm(o + x * 0.15f, 1, 3) - 0.5f) * 2.5f * l.K;
            if (y < lip) return;
            p.M = ledge;
            p.L = ((y - lip < 0.8f ? 0.6f : 0.18f) + 0.2f * l.N.Fbm(x * 0.4f, y * 0.6f, 2)) * l.Li.K + 0.04f;
            (p.Y, p.P) = l.Li.Tint(0.05f, 0.1f);
        });
        // The nest: a bowl of sticks heaped on the ledge, crossed every way, dark in its hollow.
        float nx = l.W * l.R.R(0.35f, 0.65f), rx = 13 * l.K, ry = 4.5f * l.K, ny = lipY + 0.3f * ry;
        byte stick = l.C.Mat("nest", Ramps.Wood, Edge.Contour, 12, bg: 1.2f);
        var r = l.C.Rng;
        var sticks = new List<(float a, float c, float w)>();
        for (int i = 0; i < 14; i++) sticks.Add((r.R(-0.6f, 0.6f), r.R(0, 100), r.R(0.6f, 1f)));
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float u = (x - nx) / rx, v = (y - ny) / ry;
            if (u * u + v * v > 1) return;
            float best = 0;
            foreach (var (a, c, w) in sticks)
            {
                float s = MathF.Sin(a) * (x - nx) - MathF.Cos(a) * (y - ny) * 2.2f + c;
                float f = 1 - MathF.Abs(s - MathF.Round(s / 2.6f) * 2.6f) / 0.6f;
                best = MathF.Max(best, f * w);
            }
            float hollow = v < 0.1f && u * u + (v + 0.35f) * (v + 0.35f) * 3 < 0.45f ? 0.35f : 1;
            p.M = stick;
            p.L = (0.22f + 0.75f * Math.Clamp(best, 0, 1) * (1 - 0.35f * MathF.Max(0, v))) * hollow * l.Li.K + 0.05f;
            (p.Y, p.P) = l.Li.Tint(0.35f, 0.08f);
        }, nx - rx - 1, ny - ry - 1, nx + rx + 1, ny + ry + 1);
        if (l.R.Chance(0.5f))
        {
            byte egg = l.C.Mat("eggs", Ramps.Snow, Edge.Contour, 14);
            foreach (float ex in new[] { -1.3f, 1.3f })
                l.C.Ellipse(egg, nx + ex * l.K, ny - 0.5f * l.K, 1.1f * l.K, 0.8f * l.K, (px, py) => (0.7f + 0.15f * (ny - py) / l.K) * l.Li.K + 0.08f, 0.05f, 0.05f);
            l.Notes.Add("eggs in the nest");
        }
        l.Birds(2, 0.2f, 0.5f);
    }
}

public sealed class BivouacArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.High(l, GroundKind.Snow, snow: true, horizon: 0.38f);
        float bx = l.W * l.R.R(0.15f, 0.35f);
        l.Boulder(bx, 0.7f, 3.4f, true);
        // A scrap of shelter: a sheet stretched from the boulder to the snow, a pack beside it.
        float sx = bx + l.Scale(0.75f) * 5, sy = l.YAt(0.75f), s = l.Scale(0.75f);
        byte tarp = l.C.Mat("tarp", Ramps.Cloth, Edge.Contour, 14);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float u = (x - sx) / (9 * s);
            if (u < 0 || u > 1 || y > sy) return;
            if (y < sy - 4.5f * s * (1 - u)) return;
            p.M = tarp; p.L = (0.35f + 0.3f * (1 - u)) * l.Li.K + 0.05f; (p.Y, p.P) = l.Li.Tint(0.35f, 0.15f);
        }, sx, sy - 5 * s, sx + 9 * s + 1, sy + 0.5f);
        if (l.Li.Dark || l.Li.Low)
        {
            l.C.Glow(sx + 3 * s, sy - 1, 5 * l.K, 0.35f, 1, 0);
            l.C.Stamp((int)(sx + 3 * s), (int)sy - 1, '▲', 1, 1, 0);
        }
        l.Notes.Add("a sheet against the wind");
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
        l.Relief(ReliefKind.Peaks, 7, 0.05f, snow: true);
        l.Ground(GroundKind.Snow, null, null, 0.35f);   // the glacier far below the drop
        l.Mist(0.55f, l.Horizon);
        // The curl of snow overhanging the drop, its lip a wave about to break.
        bool left = l.R.Chance(0.5f);
        float o = l.R.R(0, 100);
        byte snow = l.C.Mat("cornice", Ramps.Snow, Edge.Contour, 9, bg: 1.4f);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float t = (y - l.Horizon) / (l.H - l.Horizon);
            if (t < 0) return;
            float lip = l.W * (left ? 0.38f : 0.62f) + (left ? -1 : 1) * (t * 0.25f * l.W - MathF.Max(0, 0.25f - t) * 0.35f * l.W) + (l.N.Fbm(o + y * 0.3f, 1, 2) - 0.5f) * 3;
            if (left ? x < lip : x > lip) return;
            float edge = MathF.Abs(x - lip);
            p.M = snow; p.L = (0.6f + 0.35f * Math.Clamp(1 - edge / (4 * l.K), 0, 1) - (t < 0.2f ? 0.2f : 0)) * l.Li.K + 0.05f;
            (p.Y, p.P) = l.Li.Tint(0.05f, 0.15f);
        });
        l.Scatter("\\'", 0.06f, 0.8f, 0, 0.3f, 0.2f, 1f, tag: "spindrift");
    }
}

public sealed class NunatakArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.4f, 0.46f), 0.25f);
        l.Relief(ReliefKind.IceWall, 2, 0f);
        l.Ground(GroundKind.Snow);
        // A peak of bare rock standing out of the ice sheet, the only dark thing for miles.
        float x = l.W * l.R.R(0.35f, 0.65f);
        l.Relief(ReliefKind.Crags, 17, 0.6f, baseY: l.YAt(0.25f), x0: x - 13 * l.K, x1: x + 13 * l.K,
            shape: px => MathF.Max(0, 1 - MathF.Pow((px - x) / (13 * l.K), 2)), snow: true);
        l.Scatter("·", 0.05f, 0.5f, 0, 0.2f, 0.4f, 1f, tag: "drift");
    }
}
