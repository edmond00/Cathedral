#nullable disable
namespace Cathedral.Game.AreaArt;

// Running water, standing water, wet ground, and the shore.

public sealed class StreamArt : LandArt
{
    protected override void Compose(Land l)
    {
        if (l.R.Chance(0.6f)) Down(l); else Steps(l);
    }

    void Down(Land l)
    {
        // Low on the bank: the beck coming down at the viewer out of the vanishing point, bright over
        // its stones, the banks dark, big stones in the near water.
        l.Heavens(l.R.R(0.34f, 0.4f), 0.3f);
        l.Relief(ReliefKind.Hills, 4, 0.1f);
        WatersKit.Skyline(l, l.R.R(1.5f, 2.5f), true, l.R.Chance(0.4f));
        l.Ground(GroundKind.Moss, null, null, 0.5f);
        var on = l.River(l.Vx, l.Vx + l.R.Pick(-1, 1) * l.W * l.R.R(0.05f, 0.2f), 0.8f, 26, 9);
        l.Ground(GroundKind.Gravel, null, (x, y) => on(x - 1.8f * l.K, y) || on(x + 1.8f * l.K, y), 0.8f);
        WatersKit.Sheet(l, on, 0.3f);
        l.Scatter("~≈", 0.12f, 0.95f, 0.1f, 0.15f, 0.15f, 1f, on, "riffles");
        for (int i = 0; i < 4; i++)
        {
            float d = l.R.R(0.55f, 0.95f), y = l.YAt(d);
            float x = l.Vx + (l.R.R(-0.8f, 0.8f)) * 13 * l.K * d;
            if (on(x, y)) l.Boulder(x, d, l.R.R(0.6f, 1.1f));
        }
        l.Notes.Add("stones in the bed");
        WatersKit.Reeds(l, l.R.Chance(0.5f) ? 0 : 0.7f, 1, 6, 0.4f);
    }

    void Steps(Land l)
    {
        // From above, the beck stepping down through its pools: a line of falls across the water,
        // white over dark, the hillside rising either side.
        l.Heavens(l.R.R(0.24f, 0.3f), 0.3f);
        l.Relief(ReliefKind.Crags, 6, 0.2f);
        l.Relief(ReliefKind.Conifers, 3, 0.7f);
        l.Ground(GroundKind.Heath, null, null, 0.55f);
        var on = l.River(l.Vx, l.W * l.R.R(0.35f, 0.65f), 1.2f, 18, 14);
        l.Ground(GroundKind.Rock, null, (x, y) => on(x - 2 * l.K, y) || on(x + 2 * l.K, y), 0.7f);
        WatersKit.Sheet(l, on, 0.25f);
        float ph = l.R.R(0, 1);
        l.Scatter("≈═~", 0.7f, 1f, 0.05f, 0.25f, 0.1f, 1f, (x, y) => on(x, y) && ((1 / MathF.Max(0.05f, l.DepthAt(y)) * 0.6f + ph) % 1) < 0.18f, "steps");
        l.Notes.Add("falls stepping down");
        l.Near("♣%ψ", 0.3f, 0.6f, 0.3f, 0.2f);
    }
}

public sealed class RiverArt : LandArt
{
    protected override void Compose(Land l)
    {
        if (l.R.Chance(0.5f)) Along(l); else Across(l);
    }

    void Along(Land l)
    {
        // Low on the bank: the river a road of light from the vanishing point to the foot, between dark
        // meadow banks, a willow leaning over, reeds at the near corner.
        l.Heavens(l.R.R(0.36f, 0.42f), 0.3f);
        l.Relief(ReliefKind.Hills, 4, 0.1f);
        WatersKit.Skyline(l, l.R.R(1.5f, 2.5f), true, l.R.Chance(0.5f));
        l.Ground(GroundKind.Meadow, null, null, 0.45f);
        float nx = l.Vx + l.R.Pick(-1, 1) * l.W * l.R.R(0.05f, 0.25f);
        WatersKit.Sheet(l, l.River(l.Vx, nx, 1.5f, 34, 14), 0.55f);
        bool left = nx > l.W * 0.5f;
        l.Tree(TreeKind.Willow, left ? l.W * 0.92f : l.W * 0.08f, 0.75f, 1.5f);
        WatersKit.Reeds(l, left ? 0 : 0.62f, left ? 0.38f : 1f, 9);
        l.Birds(3, 0.25f, 0.6f);
    }

    void Across(Land l)
    {
        // On the bank, the river crossing the view: the far bank a dark wood doubled in the water, a boat
        // on it, the near bank in reeds.
        l.Heavens(l.R.R(0.34f, 0.4f), 0.3f);
        l.Relief(ReliefKind.Hills, 4, 0.1f);
        l.Ground(GroundKind.Meadow, null, null, 0.45f);
        float far = l.R.R(0.12f, 0.2f), near = l.R.R(0.66f, 0.74f);
        l.Relief(ReliefKind.Treeline, 7, 1f, baseY: l.YAt(far));
        var band = l.Sea(near, l.R.R(-0.3f, 0.3f), 1.5f);
        WatersKit.Sheet(l, (x, y) => y > l.YAt(far) && band(x, y), 0.6f, axis: x => l.YAt(far));
        WatersKit.Boat(l, l.W * l.R.R(0.25f, 0.75f), (far + near) / 2);
        WatersKit.Reeds(l, 0, 1, 6, 0.45f);
        l.Birds(3, 0.25f, 0.6f);
    }
}

public sealed class RiverbankArt : LandArt
{
    protected override void Compose(Land l)
    {
        // Low on the bank, looking across: the far bank's trees doubled in the slow water, a boat drawn
        // up on the near mud, the reeds standing over the viewer.
        l.Heavens(l.R.R(0.3f, 0.36f), 0.3f);
        l.Relief(ReliefKind.Hills, 3, 0.1f);
        l.Ground(GroundKind.Mud, null, null, 0.55f);
        float far = l.R.R(0.08f, 0.14f), near = l.R.R(0.55f, 0.62f);
        l.Relief(ReliefKind.Treeline, 8, 1f, baseY: l.YAt(far));
        var band = l.Sea(near, l.R.R(-0.4f, 0.4f), 1.5f);
        WatersKit.Sheet(l, (x, y) => y > l.YAt(far) && band(x, y), 0.7f, axis: x => l.YAt(far));
        WatersKit.Surf(l, band, "~-", 0.5f, 0.75f, 0.2f, 1.2f, "wet edge");
        l.Sprite(l.W * l.R.R(0.3f, 0.7f), near + 0.12f, new[] { "\\______/" }, 0.4f, 0.3f);
        l.Notes.Add("a boat drawn up");
        l.Tree(TreeKind.Willow, l.R.Chance(0.5f) ? l.W * 0.1f : l.W * 0.9f, 0.7f, 1.4f);
        WatersKit.Reeds(l, 0, 1, 7, 0.5f);
    }
}

public sealed class PoolArt : LandArt
{
    protected override void Compose(Land l)
    {
        // Down in the gorge: the walls closing either side, the fall at the back, the pool filling the floor.
        l.Heavens(l.R.R(0.16f, 0.22f), 0.2f);
        float gap = l.R.R(0.18f, 0.26f) * l.W, cx = l.Vx;
        l.Ground(GroundKind.Rock, null, null, 0.5f);
        var pool = l.Pond(cx, 0.6f, 40, 0.25f);
        byte w = l.Water(pool, 0.9f, 0.1f);
        byte fall = l.C.Mat("fall", Ramps.Water, Edge.Contour, 9, bg: 1.3f);
        float fx = cx + l.R.R(-2, 2), ft = l.H * 0.12f, fb = l.YAt(0.4f);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float hw = 1.2f * l.K + (y - ft) * 0.05f;
            if (MathF.Abs(x - fx) > hw) return;
            p.M = fall; p.L = (0.7f + 0.3f * l.N.Fbm(x * 2, y * 0.3f, 2)) * (0.45f + 0.65f * l.Li.K); p.Y = l.Li.Y * 0.5f; p.P = MathF.Max(l.Li.P, 0.2f);
        }, fx - 5, ft, fx + 5, fb);
        WatersKit.Mirror(l, w, 0.85f, 0.9f, x => l.YAt(0.4f));
        l.Wall(true, cx - gap / 2, 0, 4, 0.8f, strata: true, lean: 0.05f);
        l.Wall(false, cx + gap / 2, 0, 4, 0.8f, strata: true, lean: 0.05f);
        l.Scatter("°·", 0.35f, 0.95f, 0, 0.25f, 0.3f, 0.7f, (x, y) => MathF.Abs(x - fx) < 5 * l.K && pool(x, y), "foam");
        l.Boulders(3, 0.75f, 1f, 1.4f);
        l.Mist(0.25f, l.YAt(0.3f));
    }
}

public sealed class PondArt : LandArt
{
    protected override void Compose(Land l)
    {
        if (l.R.Chance(0.5f)) Edge(l); else Above(l);
    }

    void Edge(Land l)
    {
        // At the water's edge: the far bank a dark wood doubled in the still water, reeds framing the
        // near corner, lilies on the mirror.
        l.Heavens(l.R.R(0.3f, 0.36f), 0.3f);
        l.Relief(ReliefKind.Hills, 3, 0.1f);
        l.Ground(GroundKind.Meadow, null, null, 0.45f);
        float bank = l.R.R(0.1f, 0.18f);
        l.Relief(ReliefKind.Treeline, 9, 1f, baseY: l.YAt(bank));
        var pond = l.Pond(l.W * l.R.R(0.4f, 0.6f), 0.5f, 46, 0.2f);
        WatersKit.Sheet(l, (x, y) => y > l.YAt(bank) && pond(x, y), 0.9f, axis: x => l.YAt(bank));
        l.Scatter("o°", 0.03f, 0.75f, 0.35f, 0, 0.35f, 0.75f, pond, "lilies");
        bool left = l.R.Chance(0.5f);
        WatersKit.Reeds(l, left ? 0 : 0.65f, left ? 0.35f : 1, 11);
        l.Lights(8, l.Horizon, l.H, 0.6f, 0.2f);
    }

    void Above(Land l)
    {
        // Looking down on it: a round pond in the meadow with the sky in it, rushes round the rim, a
        // willow leaning over.
        l.Heavens(l.R.R(0.22f, 0.28f), 0.3f);
        l.Relief(ReliefKind.Treeline, 4, 0.5f);
        l.Hedge(2);
        l.Ground(GroundKind.Meadow, null, null, 0.5f);
        float cx = l.W * l.R.R(0.35f, 0.65f);
        var pond = l.Pond(cx, 0.55f, 26, 0.15f);
        WatersKit.Sheet(l, pond, 0.95f);
        l.Scatter("|¦ı", 0.4f, 0.55f, 0.3f, 0, 0.2f, 1f, (x, y) => !pond(x, y) && (pond(x, y + 1.5f) || pond(x, y - 1) || pond(x + 2, y) || pond(x - 2, y)), "rushes");
        l.Scatter("o°", 0.03f, 0.75f, 0.35f, 0, 0.35f, 0.75f, pond, "lilies");
        l.Tree(TreeKind.Willow, cx + l.R.Pick(-1, 1) * 22 * l.K, 0.5f, 1.4f);
        l.Near("ψΨ\"ʷ", 0.3f, 0.65f, 0.4f);
        l.Lights(8, l.Horizon, l.H, 0.6f, 0.2f);
    }
}

public sealed class LakeArt : LandArt
{
    protected override void Compose(Land l)
    {
        // From the shingle: the mountains standing in the lake upside down, a dark shore of pines
        // between, the light's path coming down to the stones at the viewer's feet.
        l.Heavens(l.R.R(0.3f, 0.36f), 0.3f);
        l.Relief(ReliefKind.Mountains, 7, 0.1f, snow: l.R.Chance(0.5f));
        float shore = l.R.R(0.04f, 0.08f);
        l.Relief(ReliefKind.Conifers, 3, 0.9f, baseY: l.YAt(shore));
        l.Ground(GroundKind.Gravel, null, null, 0.6f);
        var lake = l.Sea(0.78f, l.R.R(-0.3f, 0.3f), 1.5f);
        WatersKit.Sheet(l, (x, y) => y > l.YAt(shore) && lake(x, y), 0.9f, axis: x => l.YAt(shore));
        WatersKit.Surf(l, lake, "-~", 0.4f, 0.8f, 0.1f, 1.2f, "lap");
        l.Near("oO°@", 0.3f, 0.7f, 0.15f, 0.05f, rows: 3);
        if (l.R.Chance(0.5f)) WatersKit.Boat(l, l.W * l.R.R(0.2f, 0.8f), l.R.R(0.3f, 0.5f));
        l.Birds(2, 0.3f, 0.5f);
    }
}

public sealed class TarnArt : LandArt
{
    protected override void Compose(Land l)
    {
        if (l.R.Chance(0.5f)) Ring(l); else Outflow(l);
    }

    void Ring(Land l)
    {
        // A black tarn in a ring of crags: the cliffs doubled in it, boulders big and dark at the viewer.
        l.Heavens(l.R.R(0.24f, 0.3f), 0.3f);
        l.Relief(ReliefKind.Crags, 11, 0.3f, snow: true);
        l.Ground(GroundKind.Rock, null, null, 0.55f);
        bool frozen = l.R.Chance(0.3f);
        var tarn = l.Pond(l.W * 0.5f, 0.42f, 34, 0.2f);
        if (frozen) l.Water(tarn, 0.95f, 0.2f, frozen: true);
        else WatersKit.Sheet(l, tarn, 0.95f, axis: x => l.YAt(0.12f));
        l.Boulder(l.W * l.R.R(0.05f, 0.25f), 0.95f, 2.4f, true);
        l.Boulder(l.W * l.R.R(0.75f, 0.95f), 0.9f, 2f, true);
        l.Boulders(3, 0.6f, 0.85f, 1f, true);
    }

    void Outflow(Land l)
    {
        // Low at the outflow: the tarn filling the view to the foot of the crag, the lip of rock in the
        // foreground where the water spills.
        l.Heavens(l.R.R(0.2f, 0.26f), 0.3f);
        l.Relief(ReliefKind.Peaks, 12, 0.35f, snow: true);
        l.Ground(GroundKind.Rock, null, null, 0.5f);
        var tarn = l.Sea(0.72f, l.R.R(-0.4f, 0.4f), 2f);
        WatersKit.Sheet(l, tarn, 0.95f);
        WatersKit.Surf(l, tarn, "~-", 0.4f, 0.8f, 0.1f, 1.2f, "lap");
        l.Boulders(4, 0.75f, 1f, 1.5f, true);
    }
}

public sealed class OxbowArt : LandArt
{
    protected override void Compose(Land l)
    {
        // From the rise above it: the old loop of the river a bright crescent of still water lying in the
        // meadow, willows along its inner bank.
        l.Heavens(l.R.R(0.22f, 0.28f), 0.3f);
        l.Relief(ReliefKind.Hills, 4, 0.2f);
        WatersKit.Skyline(l, 2, true, false);
        l.Ground(GroundKind.Meadow, null, null, 0.5f);
        float cx = l.W * l.R.R(0.4f, 0.6f);
        var a = l.Pond(cx, 0.5f, 34, 0.1f);
        var b = l.Pond(cx + l.R.R(-4, 4), 0.42f, 24, 0.1f);
        WatersKit.Sheet(l, (x, y) => a(x, y) && !b(x, y), 0.95f);
        l.Trees(TreeKind.Willow, 3, 0.35f, 0.5f, 1f, x0: cx - 12 * l.K, x1: cx + 12 * l.K);
        l.Near("ψΨ\"ʷ", 0.3f, 0.65f, 0.4f);
    }
}

public sealed class FordArt : LandArt
{
    protected override void Compose(Land l)
    {
        // Down the track to the water: the river crossing the view, the stepping stones going over it in a
        // line that closes up to the far bank, the track climbing on to the vanishing point.
        l.Heavens(l.R.R(0.34f, 0.4f), 0.3f);
        l.Relief(ReliefKind.Hills, 4, 0.1f);
        WatersKit.Skyline(l, 2, true, l.R.Chance(0.5f));
        l.Ground(GroundKind.Grass, null, null, 0.5f);
        float tx = l.Vx;
        l.Track(tx, tx + l.R.R(-6, 6) * l.K, 1, 12, GroundKind.Gravel, 1);
        float d0 = l.R.R(0.3f, 0.38f), d1 = d0 + 0.3f;
        var w = (Func<float, float, bool>)((x, y) => { float d = l.DepthAt(y); return d > d0 && d < d1; });
        WatersKit.Sheet(l, w, 0.4f, axis: x => l.YAt(d0));
        l.Scatter("~≈", 0.1f, 0.9f, 0.05f, 0.2f, d0, d1, w, "riffles");
        for (float d = d0 + 0.03f; d < d1; d += 0.045f) l.Boulder(tx + (d - d0) * l.R.R(-4, 4) * l.K, d, 0.8f);
        l.Notes.Add("stepping stones");
        l.Trees(TreeKind.Willow, 2, d1 + 0.05f, 1f, 1.4f, (tx, 16 * l.K));
    }
}

public sealed class WaterfallArt : LandArt
{
    protected override void Compose(Land l)
    {
        // Under the fall: the white water dropping out of the sky between black walls into its pool,
        // the pool mirroring it, spray hanging low.
        l.Heavens(l.R.R(0.2f, 0.25f), 0.3f);
        l.Ground(GroundKind.Rock, null, null, 0.5f);
        float fx = l.Vx;
        float gap = l.R.R(7, 10) * l.K;
        var pool = l.Pond(fx, 0.62f, 34, 0.2f);
        byte w = l.Water(pool, 0.3f);
        l.Wall(true, fx - gap, l.H * 0.12f, 3, 0.7f, strata: true);
        l.Wall(false, fx + gap, l.H * 0.12f, 3, 0.7f, strata: true);
        var fall = l.C.Mat("fall", new[] { " ", ".", ":", "|", "¦", "║" }, Edge.Contour, 9, bg: 1.3f);
        float hw = gap * 0.75f, bottom = l.YAt(0.45f);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float u = MathF.Abs(x - fx) / (hw * (1 + 0.25f * y / l.H));
            if (u > 1 || y > bottom) return;
            p.M = fall; p.L = (0.55f + 0.45f * l.N.Fbm(x * 0.8f, y * 0.12f + x, 2)) * (0.5f + 0.6f * l.Li.K) * (1 - 0.3f * u * u) + 0.12f;
            p.P = MathF.Max(0.2f, l.Li.P * 0.8f); p.Y = l.Li.Y * 0.4f;
        }, fx - hw * 1.5f, l.H * 0.1f, fx + hw * 1.5f, bottom + 1);
        WatersKit.Mirror(l, w, 0.7f, 0.3f, x => bottom);
        l.Scatter("°·*", 0.4f, 1f, 0, 0.2f, 0.4f, 0.75f, (x, y) => MathF.Abs(x - fx) < hw * 1.6f && y > bottom - 1, "spray");
        l.Boulders(3, 0.8f, 1f, 1.5f);
        l.Mist(0.35f, bottom - 3);
    }
}

public sealed class WellspringArt : LandArt
{
    protected override void Compose(Land l)
    {
        // Close over the spring: the ring of old stones big in the foreground, the water welling in it
        // bright with the sky, its rill running off to the vanishing point, ferns dark about it.
        l.Heavens(l.R.R(0.3f, 0.36f), 0.3f);
        l.Relief(ReliefKind.Crags, 5, 0.2f);
        WatersKit.Skyline(l, 2, true, false);
        l.Ground(GroundKind.Moss, null, null, 0.5f);
        float x = l.W * l.R.R(0.42f, 0.58f), d = 0.75f, s = l.Scale(d), y = l.YAt(d);
        float rx = 17 * s, ry = 4.6f * s;
        WatersKit.Sheet(l, l.River(l.Vx, x, 0.5f, 7, 3), 0.4f, from: l.Horizon);
        byte stone = l.C.Mat("spring stones", Ramps.Rock, Edge.Contour, 10, bg: 1.2f);
        byte pool = l.C.Mat("spring", Ramps.Water, Edge.Contour, 11, bg: 1.3f);
        float o = l.R.R(0, 100);
        l.C.Paint((float px, float py, ref Px p) =>
        {
            float u = (px - x) / rx, v = (py - y) / ry, r = u * u + v * v;
            if (r > 1) return;
            if (r > 0.55f)
            {
                var (d1, d2, id) = l.N.Voronoi(o + px / (2.2f * s), py / (1.3f * s));
                p.M = stone; p.L = (0.3f + 0.55f * (((id >> 4) & 0xFF) / 255f) * (v < 0 ? 0.7f : 1.1f)) * Math.Clamp((d2 - d1) * 5, 0.25f, 1) * l.Li.K + 0.04f;
                (p.Y, p.P) = l.Li.Tint(0.15f, 0.05f);
                return;
            }
            float ring = MathF.Sin(MathF.Sqrt(r) * 16 - 1) * 0.5f + 0.5f;
            var m = l.C.At(px, l.Horizon * (0.6f + 0.4f * (1 - v)));
            p.M = pool; p.L = MathF.Min(1, m.L * (0.7f + 0.6f * ring) * 1.3f); p.Y = m.Y; p.P = MathF.Max(m.P, 0.25f);
        }, x - rx - 1, y - ry - 1, x + rx + 1, y + ry + 1);
        l.Near("♣%ψ", 0.35f, 0.55f, 0.25f, 0.1f, where: (px, py) => MathF.Abs(px - x) > rx * 0.8f);
    }
}

public sealed class SeepArt : LandArt
{
    protected override void Compose(Land l)
    {
        // The weeping face from close under it: the rock wet and shining in long streaks, the drips
        // catching the light, the pool and its ferns dark at the foot.
        l.Heavens(0.1f, 0.2f);
        float o = l.R.R(0, 100);
        l.Wall(true, l.W + 8, l.H * 0.06f, 2, 1.1f, strata: true);
        byte wet = l.C.Mat("weep", Ramps.Water, Edge.Linear, 9);
        var streaks = new List<(float x, float w, float top)>();
        for (int i = 0; i < 7; i++) streaks.Add((l.R.R(0.05f, 0.95f) * l.W, l.R.R(0.8f, 2f) * l.K, l.H * l.R.R(0.1f, 0.4f)));
        l.C.Paint((float x, float y, ref Px p) =>
        {
            if (y > l.H * 0.74f) return;
            foreach (var (sx, w, top) in streaks)
            {
                float c = sx + MathF.Sin(y * 0.4f + sx) * 0.6f;
                if (y < top || MathF.Abs(x - c) > w) continue;
                float glint = l.N.Fbm(x * 1.5f + o, y * 0.6f, 2);
                p.M = wet; p.L = glint > 0.5f ? 0.95f * l.Li.K + 0.15f : 0.12f;
                if (glint > 0.5f) p.Y = MathF.Max(p.Y, l.Li.Dark ? 0 : 0.5f); p.P = MathF.Max(p.P, 0.3f); return;
            }
        });
        l.Ground(GroundKind.Moss, l.H * 0.74f, null, 0.45f);
        var pool = l.Pond(l.W * l.R.R(0.3f, 0.7f), 0.85f, 26, 0.4f);
        WatersKit.Sheet(l, pool, 0.9f, axis: x => l.H * 0.74f, from: l.H * 0.76f);
        l.Scatter("'·", 0.06f, 0.95f, 0.3f, 0.3f, 0, 1f, (x, y) => y < l.H * 0.74f, "drips");
        WatersKit.Reeds(l, 0, 0.3f, 8, 0.4f);
        l.Near("♣%ψ", 0.4f, 0.45f, 0.2f, 0.1f, rows: 3);
    }
}

public sealed class WatersideArt : LandArt
{
    protected override void Compose(Land l)
    {
        // Across the harbour: the town's houses a dark row on the far quay with their windows lit,
        // doubled in the water; the near quay edge and its bollards at the viewer's feet.
        l.Heavens(l.R.R(0.32f, 0.38f), 0.3f);
        float far = l.R.R(0.08f, 0.14f);
        l.Relief(ReliefKind.Roofs, 7, 1f, baseY: l.YAt(far));
        l.Lights(6, l.YAt(far) - 5 * l.K, l.YAt(far) - 1, 1, 0);
        l.Ground(GroundKind.Flags, null, null, 0.7f);
        float near = l.R.R(0.72f, 0.8f);
        WatersKit.Sheet(l, (x, y) => l.DepthAt(y) > far && l.DepthAt(y) < near, 0.75f, axis: x => l.YAt(far));
        WatersKit.Boat(l, l.W * l.R.R(0.2f, 0.8f), l.R.R(0.35f, 0.55f));
        for (int i = 0; i < 3; i++) l.Sprite(l.W * (0.2f + 0.3f * i) + l.R.R(-3, 3), near + 0.06f, new[] { "_", "█" }, 0.35f, 0.1f);
        l.Notes.Add("bollards");
    }
}

public sealed class WaterMeadowArt : LandArt
{
    protected override void Compose(Land l)
    {
        if (l.R.Chance(0.55f)) Carriers(l); else Flood(l);
    }

    void Carriers(Land l)
    {
        // The meadow flooded in its carriers: long bright strips of water between the grass, running to
        // the vanishing point as the crop field's rows do, kingcups in the near grass.
        l.Heavens(l.R.R(0.34f, 0.4f), 0.3f);
        l.Relief(ReliefKind.Hills, 3, 0.1f);
        WatersKit.Skyline(l, l.R.R(1.5f, 2.5f), true, l.R.Chance(0.5f));
        l.Ground(GroundKind.Meadow, null, null, 0.55f);
        float freq = l.R.R(0.22f, 0.32f), vx = l.Vx;
        WatersKit.Sheet(l, (x, y) =>
        {
            float dy = y - l.Horizon; if (dy < 0.4f) return false;
            float u = (x - vx) / dy * freq * 4.5f / l.K;
            return u - MathF.Floor(u) < 0.42f;
        }, 0.9f);
        l.Scatter("*•", 0.05f, 0.95f, 0.95f, 0, 0.4f, 1f, tag: "kingcups");
        l.Near("ψΨ\"ʷ*", 0.35f, 0.7f, 0.5f);
        Kit.Some(l, Kit.Cow, 2, 0.2f, 0.45f);
    }

    void Flood(Land l)
    {
        // Over the flooded meadow: sheets of water lying between the low hedges, the sky in them, the
        // grass standing up through, cattle on the dry ridges.
        l.Heavens(l.R.R(0.3f, 0.36f), 0.35f);
        l.Relief(ReliefKind.Treeline, 3, 0.4f);
        l.Ground(GroundKind.Meadow, null, null, 0.55f);
        float o = l.R.R(0, 100);
        var flood = (Func<float, float, bool>)((x, y) => l.N.Fbm(o + x * 0.06f / l.K, y * 0.3f / l.K / MathF.Max(0.15f, l.DepthAt(y)) * 0.25f, 3) > 0.5f);
        WatersKit.Sheet(l, flood, 0.95f);
        l.Scatter("ψ\"", 0.12f, 0.7f, 0.4f, 0, 0.2f, 1f, flood, "grass through the water");
        l.Scatter("*•", 0.04f, 0.95f, 0.95f, 0, 0.4f, 1f, (x, y) => !flood(x, y), "kingcups");
        Kit.Some(l, Kit.Cow, 3, 0.25f, 0.6f);
        l.Near("ψΨ\"ʷ", 0.3f, 0.65f, 0.45f);
    }
}

public sealed class FenArt : LandArt
{
    protected override void Compose(Land l)
    {
        // Low in the fen: a great sky over a flat land of water and reed, the pools mirroring it, a dead
        // tree the only height, the reeds standing tall at the viewer.
        l.Heavens(l.R.R(0.48f, 0.54f), 0.55f);
        l.Hedge(1.2f, ReliefKind.Treeline);
        l.Ground(GroundKind.Reeds, null, null, 0.55f);
        float o = l.R.R(0, 100);
        WatersKit.Sheet(l, (x, y) => { float dy = MathF.Max(0.4f, y - l.Horizon); return l.N.Fbm(o + (x - l.Vx) / dy * 0.45f + x * 0.03f / l.K, (l.H - l.Horizon) / dy * 0.8f, 3) > 0.5f && l.DepthAt(y) < 0.8f; }, 0.95f);
        l.Tree(TreeKind.Dead, l.W * l.R.R(0.15f, 0.85f), l.R.R(0.15f, 0.3f), 1.2f);
        WatersKit.Reeds(l, 0, 0.45f, 10, 0.55f);
        WatersKit.Reeds(l, 0.6f, 1, 8, 0.5f);
        l.Mist(0.25f);
    }
}

public sealed class BogArt : LandArt
{
    protected override void Compose(Land l)
    {
        // Out on the moss: pools lying everywhere in the dark peat, each pale with the sky, a hummock of
        // sphagnum, bog cotton white at the viewer's feet, a lone stone on the skyline.
        l.Heavens(l.R.R(0.34f, 0.4f), 0.6f);
        l.Relief(ReliefKind.Hills, 2, 0.4f);
        l.Ground(GroundKind.Peat, null, null, 0.6f);
        for (int i = 0; i < 5; i++) WatersKit.Sheet(l, l.Pond(l.R.R(0, l.W), l.R.R(0.12f, 0.85f), l.R.R(5, 14), 0.5f), 0.95f);
        l.Menhir(l.W * l.R.R(0.15f, 0.85f), 0.02f, 1.2f);
        l.Mound(l.R.R(0.2f, 0.8f) * l.W, l.R.R(0.6f, 0.85f), l.R.R(10, 14), 2.5f, GroundKind.Moss, 0.3f);
        l.Near("*·", 0.25f, 0.95f, 0.1f, 0.15f, rows: 4);
        l.Notes.Add("bog cotton");
        l.Lights(5, l.Horizon, l.H, 0.3f, 0.9f);
    }
}

public sealed class MuskegArt : LandArt
{
    protected override void Compose(Land l)
    {
        // A black pond in the muskeg: the thin spruces round it standing dark against the sky and upside
        // down in the water, moss hummocks at the viewer's feet.
        l.Heavens(l.R.R(0.3f, 0.36f), 0.35f);
        float bank = l.R.R(0.1f, 0.16f);
        l.Relief(ReliefKind.Conifers, 9, 1f, baseY: l.YAt(bank));
        l.Ground(GroundKind.Moss, null, null, 0.55f);
        var pond = l.Pond(l.W * l.R.R(0.4f, 0.6f), 0.45f, 48, 0.3f);
        WatersKit.Sheet(l, (x, y) => y > l.YAt(bank) && pond(x, y), 0.95f, axis: x => l.YAt(bank));
        l.Trees(TreeKind.Conifer, 3, 0.75f, 1f, 1.3f, (l.W * 0.5f, 18 * l.K));
        l.Near("o%·", 0.3f, 0.55f, 0.15f, 0.15f);
    }
}

public sealed class SaltmarshArt : LandArt
{
    protected override void Compose(Land l)
    {
        if (l.R.Chance(0.5f)) Creeks(l); else Pans(l);
    }

    void Creeks(Land l)
    {
        // The creeks: bright channels winding out of the vanishing point through the dark marsh to the
        // viewer, a heron, samphire at the edge.
        l.Heavens(l.R.R(0.4f, 0.46f), 0.4f);
        l.Hedge(1f);
        l.Ground(GroundKind.Reeds, null, null, 0.55f);
        var a = l.River(l.Vx, l.W * l.R.R(0.2f, 0.45f), 0.8f, 16, 14);
        var b = l.River(l.Vx + l.R.R(-4, 4), l.W * l.R.R(0.6f, 0.85f), 0.4f, 11, 16);
        WatersKit.Sheet(l, (x, y) => a(x, y) || b(x, y), 0.9f);
        WatersKit.Surf(l, (x, y) => a(x, y) || b(x, y), "~-", 0.4f, 0.6f, 0.2f, 1.2f, "mud edge");
        l.Sprite(l.W * l.R.R(0.15f, 0.85f), l.R.R(0.35f, 0.6f), new[] { " _", " |)", " /", "/" }, 0.3f, 0.1f);
        l.Notes.Add("a heron");
        l.Near("ψʷ'", 0.35f, 0.65f, 0.35f, 0.25f);
        l.Birds(4, 0.3f, 0.55f);
    }

    void Pans(Land l)
    {
        // From the sea wall: the marsh a maze of pans and creeks below, the open sea a bright line beyond.
        l.Heavens(l.R.R(0.28f, 0.34f), 0.4f);
        float sea = l.R.R(0.08f, 0.14f);
        WatersKit.Sheet(l, (x, y) => l.DepthAt(y) < sea, 0.6f);
        l.Ground(GroundKind.Reeds, l.YAt(sea), null, 0.55f);
        for (int i = 0; i < 9; i++) WatersKit.Sheet(l, l.Pond(l.R.R(0, l.W), l.R.R(sea + 0.1f, 0.8f), l.R.R(3, 9), 0.5f), 0.95f);
        for (int i = 0; i < 3; i++) WatersKit.Sheet(l, l.River(l.R.R(0, l.W), l.R.R(0, l.W), 0.3f, 3, 14), 0.9f, from: l.YAt(sea));
        l.Near("ψʷ'", 0.35f, 0.65f, 0.35f, 0.25f);
        l.Birds(5, 0.3f, 0.55f);
    }
}

public sealed class MudflatArt : LandArt
{
    protected override void Compose(Land l)
    {
        // Low tide: the wet mud shining with the sky to the horizon, a channel winding out of it to the
        // viewer, the stakes of a fish weir running out, waders.
        l.Heavens(l.R.R(0.38f, 0.44f), 0.35f);
        l.Ground(GroundKind.Mud, null, null, 0.6f);
        float o = l.R.R(0, 100);
        WatersKit.Sheet(l, (x, y) => { float dy = MathF.Max(0.4f, y - l.Horizon); return l.N.Fbm(o + (x - l.Vx) / dy * 0.9f, (l.H - l.Horizon) / dy * 1.1f, 3) > 0.52f; }, 0.95f, 0.5f);
        var ch = l.River(l.Vx, l.W * l.R.R(0.2f, 0.8f), 1, 14, 12);
        WatersKit.Sheet(l, ch, 0.9f);
        WatersKit.Stakes(l, l.R.Chance(0.5f) ? -1 : 1, 10, 3.5f, l.R.R(0.4f, 0.8f), 0.76f);
        l.Notes.Add("a fish weir");
        Kit.Some(l, Kit.Bird, 7, 0.2f, 0.9f, 0.7f);
    }
}

public sealed class EstuaryArt : LandArt
{
    protected override void Compose(Land l)
    {
        // Where the river meets the sea: its mouth opening wide to the bright horizon between sandbanks,
        // the hills dark either side, birds over the water.
        l.Heavens(l.R.R(0.34f, 0.4f), 0.35f);
        WatersKit.Point(l, true, l.R.R(0.2f, 0.35f), 5, 0.15f);
        WatersKit.Point(l, false, l.R.R(0.2f, 0.35f), 4, 0.15f);
        l.Ground(GroundKind.Sand, null, null, 0.6f);
        var river = l.River(l.Vx, l.W * l.R.R(0.35f, 0.65f), 60, 14, 6);
        var mouth = (Func<float, float, bool>)((x, y) => river(x, y) || l.DepthAt(y) < 0.05f);
        WatersKit.Sheet(l, mouth, 0.7f);
        l.Ground(GroundKind.Mud, null, (x, y) => !mouth(x, y) && l.DepthAt(y) > 0.75f, 0.6f);
        WatersKit.Surf(l, (x, y) => mouth(x, y) && (!mouth(x + 1.5f, y) || !mouth(x - 1.5f, y)), "~-", 0.5f, 0.75f, 0.2f, 0, "wet edge");
        l.Birds(4);
    }
}

public sealed class BeachArt : LandArt
{
    protected override void Compose(Land l)
    {
        if (l.R.Chance(0.5f)) FacingOut(l); else Along(l);
    }

    void FacingOut(Land l)
    {
        // Low on the sand, facing out: the sea a mirror to the horizon with the light's path down it, a
        // dark headland on one side, a groyne running out, shells at the viewer's feet.
        l.Heavens(l.R.R(0.36f, 0.42f), 0.3f);
        bool left = l.R.Chance(0.5f);
        l.Ground(GroundKind.Sand, null, null, 0.8f);
        var sea = l.Sea(0.4f, l.R.R(-0.3f, 0.3f), 1.2f);
        WatersKit.Sheet(l, sea, 0.45f);
        WatersKit.Point(l, left, l.R.R(0.25f, 0.4f), l.R.R(5, 8), 0.3f);
        WatersKit.Surf(l, sea, "~≈", 0.5f, 1f, 0.1f, 1.2f, "surf");
        l.Near("°@,.", 0.12f, 0.7f, 0.5f, 0.1f);
        WatersKit.Stakes(l, left ? 1 : -1, 8, 4, 0.8f, rail: true);
        l.Notes.Add("a groyne");
        l.Birds(3, 0.3f, 0.6f);
    }

    void Along(Land l)
    {
        // Along the strand: the water's edge running from the foot to the vanishing point, the sea bright
        // on one side, the sand on the other, a dark point standing out beyond.
        l.Heavens(l.R.R(0.34f, 0.4f), 0.3f);
        bool left = l.R.Chance(0.5f);
        l.Ground(GroundKind.Sand, null, null, 0.85f);
        var sea = WatersKit.Side(l, left, 1.4f, 3f);
        WatersKit.Sheet(l, sea, 0.45f);
        WatersKit.Point(l, !left, l.R.R(0.2f, 0.3f), l.R.R(3, 5), 0.05f);
        WatersKit.Surf(l, (x, y) => sea(x, y) && !sea(x + (left ? 1.5f : -1.5f), y), "~≈", 0.6f, 1f, 0.1f, 0, "surf");
        l.Near("°@,.", 0.12f, 0.7f, 0.5f, 0.1f, where: (x, y) => !sea(x, y));
        l.Birds(4, 0.3f, 0.6f);
    }
}

public sealed class ShoreArt : LandArt
{
    protected override void Compose(Land l)
    {
        // On the rocks, facing out: black rocks big in the foreground against the bright sea, the light's
        // path coming in between them, surf on the ledges.
        l.Heavens(l.R.R(0.36f, 0.42f), 0.35f);
        l.Relief(ReliefKind.Crags, 5, 0.7f, x0: l.R.Chance(0.5f) ? 0 : l.W * 0.65f, x1: l.R.Chance(0.5f) ? l.W * 0.35f : l.W);
        l.Ground(GroundKind.Rock, null, null, 0.45f);
        var sea = l.Sea(0.62f, l.R.R(-0.3f, 0.3f), 2f);
        WatersKit.Sheet(l, sea, 0.35f);
        WatersKit.Surf(l, sea, "~≈°", 0.55f, 1f, 0.05f, 1.2f, "surf");
        for (int i = 0; i < 6; i++) l.Boulder(l.R.R(0, l.W), l.R.R(0.35f, 0.6f), l.R.R(0.8f, 1.4f), y: 0.1f);
        l.Boulder(l.W * l.R.R(0, 0.2f), 0.98f, 3f, y: 0.1f);
        l.Boulder(l.W * l.R.R(0.8f, 1f), 0.95f, 2.6f, y: 0.1f);
    }
}

public sealed class ShingleArt : LandArt
{
    protected override void Compose(Land l)
    {
        // On the steep shingle: big pebbles at the viewer's feet, the bank dropping to the waves, the
        // sea bright to the horizon, driftwood thrown up.
        l.Heavens(l.R.R(0.38f, 0.44f), 0.3f);
        l.Ground(GroundKind.Gravel, null, null, 0.95f);
        var sea = l.Sea(0.35f, l.R.R(-0.3f, 0.3f), 0.8f);
        WatersKit.Sheet(l, sea, 0.4f);
        WatersKit.Surf(l, sea, "~≈", 0.6f, 1f, 0.05f, 1.2f, "surf");
        l.Near("oO@0°", 0.5f, 0.7f, 0.15f, 0.08f, rows: 5);
        l.Sprite(l.W * l.R.R(0.2f, 0.8f), 0.72f, new[] { "~=__,", "‾‾‾‾‾‾" }, 0.6f, 0.4f);
        l.Notes.Add("driftwood");
        WatersKit.Stakes(l, l.R.Chance(0.5f) ? -1 : 1, 7, 4, 0.75f, rail: true);
    }
}

public sealed class SandbarArt : LandArt
{
    protected override void Compose(Land l)
    {
        // Out on the flats: the bar a long bank of pale sand lying in the bright water, the tide lapping
        // round it, birds standing on it.
        l.Heavens(l.R.R(0.4f, 0.46f), 0.3f);
        l.Ground(GroundKind.Sand, null, null, 0.75f);
        var bar = l.Pond(l.W * l.R.R(0.4f, 0.6f), 0.58f, 40, 0.18f);
        WatersKit.Sheet(l, (x, y) => !bar(x, y), 0.6f);
        WatersKit.Surf(l, (x, y) => !bar(x, y) && (bar(x, y - 1.2f) || bar(x + 1.5f, y) || bar(x - 1.5f, y)), "~-", 0.6f, 0.95f, 0.1f, 0, "lap");
        Kit.Some(l, Kit.Bird, 5, 0.45f, 0.7f, 0.25f);
    }
}

public sealed class IsletArt : LandArt
{
    protected override void Compose(Land l)
    {
        if (l.R.Chance(0.5f)) FromShore(l); else FromAbove(l);
    }

    void FromShore(Land l)
    {
        // From the shore: the islet a dark knoll with its trees standing out in the bright water, doubled
        // in it, the light's path running past it to the viewer's rocks.
        l.Heavens(l.R.R(0.36f, 0.42f), 0.3f);
        l.Ground(GroundKind.Rock, null, null, 0.5f);
        var sea = l.Sea(0.8f, l.R.R(-0.3f, 0.3f), 1.5f);
        WatersKit.Sheet(l, sea, 0.7f);
        float ix = l.W * l.R.R(0.25f, 0.75f), iw = l.R.R(9, 14) * l.K;
        byte isle = l.C.Mat("islet", Ramps.Foliage, Edge.Contour, 6);
        float o = l.R.R(0, 100), b = l.YAt(0.12f);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float u = (x - ix) / iw;
            float top = b - (4 + 2 * l.N.Fbm(o + x * 0.5f, 1, 2)) * l.K * MathF.Max(0, 1 - u * u);
            if (MathF.Abs(u) > 1 || y < top || y > b + 0.6f) return;
            p.M = isle; p.L = 0.08f + 0.12f * l.N.Fbm(x, y, 2) * l.Li.K; (p.Y, p.P) = l.Li.Tint(0.1f, l.Li.Dark ? 0.5f : 0.1f);
        }, ix - iw - 1, b - 8 * l.K, ix + iw + 1, b + 1);
        l.Tree(TreeKind.Conifer, ix - iw * 0.2f, 0.1f, 1.1f, 0.7f);
        l.Tree(TreeKind.Conifer, ix + iw * 0.25f, 0.1f, 0.9f, 0.7f);
        WatersKit.Surf(l, sea, "~-", 0.4f, 0.9f, 0.1f, 1.2f, "lap");
        l.Boulders(3, 0.85f, 1f, 1.6f);
    }

    void FromAbove(Land l)
    {
        // From above: the islet a round knoll of moss and rock in a ring of bright water, two pines on it.
        l.Heavens(l.R.R(0.26f, 0.32f), 0.3f);
        l.Ground(GroundKind.Moss, null, null, 0.55f);
        float cx = l.W * l.R.R(0.4f, 0.6f);
        var isle = l.Pond(cx, 0.45f, 18, 0.3f);
        WatersKit.Sheet(l, (x, y) => !isle(x, y) && l.DepthAt(y) < 0.78f, 0.6f);
        l.Mound(cx, 0.45f, 14, 4, GroundKind.Rock);
        l.Trees(TreeKind.Conifer, 2, 0.4f, 0.46f, 1.2f, x0: cx - 8 * l.K, x1: cx + 8 * l.K);
        WatersKit.Surf(l, (x, y) => !isle(x, y) && isle(x, y - 1.2f), "~-", 0.5f, 0.9f, 0.1f, 0, "lap");
    }
}

public sealed class HeadlandArt : LandArt
{
    protected override void Compose(Land l)
    {
        // From the cliff top: the headland running out dark into the bright sea, its face falling sheer,
        // the turf at the viewer's feet, birds wheeling below.
        l.Heavens(l.R.R(0.34f, 0.4f), 0.4f);
        bool left = l.R.Chance(0.5f);
        WatersKit.Sheet(l, (x, y) => y > l.Horizon, 0.45f);
        WatersKit.Point(l, left, l.R.R(0.45f, 0.6f), l.R.R(7, 10), 0.55f);
        WatersKit.Surf(l, (x, y) => y > l.Horizon + 1 && l.C.At(x + (left ? -1.2f : 1.2f), y).M != l.C.At(x, y).M, "~≈°", 0.6f, 1f, 0.05f, 0, "surf");
        float lip = l.R.R(0.78f, 0.86f);
        l.Ground(GroundKind.Grass, null, (x, y) => l.DepthAt(y) > lip + (l.N.Fbm(x * 0.1f, 2, 2) - 0.5f) * 0.1f, 0.75f);
        l.Near("ψʷ\"", 0.45f, 0.7f, 0.35f);
        l.Birds(5, 0.3f, 0.7f);
    }
}

public sealed class HauloutArt : LandArt
{
    protected override void Compose(Land l)
    {
        // Among the rocks: seals hauled out on the ledges, dark against the bright sea behind them, the
        // surf white along the rock.
        l.Heavens(l.R.R(0.36f, 0.42f), 0.35f);
        l.Ground(GroundKind.Rock, null, null, 0.75f);
        var sea = l.Sea(0.5f, l.R.R(-0.3f, 0.3f), 1.5f);
        WatersKit.Sheet(l, sea, 0.4f);
        WatersKit.Surf(l, sea, "~≈°", 0.55f, 1f, 0.05f, 1.2f, "surf");
        Kit.Some(l, Kit.Seal, 5, 0.5f, 0.62f, 0.15f, 0.1f, 0.1f);
        Kit.Some(l, Kit.Seal, 3, 0.7f, 0.95f, 0.9f, 0.3f, 0.1f);
        l.Boulder(l.W * l.R.R(0, 0.15f), 0.98f, 2.5f, y: 0.1f);
    }
}

public sealed class RookeryArt : LandArt
{
    protected override void Compose(Land l)
    {
        // Under the bird cliff: the sheer face dark on one side, its ledges white with birds, the sea
        // bright below, the air full of them.
        l.Heavens(0.32f, 0.3f);
        WatersKit.Sheet(l, (x, y) => y > l.Horizon, 0.4f);
        bool left = l.R.Chance(0.5f);
        l.Wall(left, l.W * 0.55f, 0, 4, 0.7f, strata: true);
        l.Scatter("v^·", 0.14f, 0.95f, 0, 0.05f, 0, 1f, (x, y) => left ? x < l.W * 0.5f : x > l.W * 0.6f, "birds on the ledges");
        WatersKit.Surf(l, (x, y) => (left ? x > l.W * 0.5f && x < l.W * 0.6f : x < l.W * 0.6f && x > l.W * 0.5f) && y > l.Horizon, "~≈", 0.5f, 1f, 0.05f, 0, "surf");
        l.Birds(10, 0.1f, 0.8f);
    }
}

public sealed class PolynyaArt : LandArt
{
    protected override void Compose(Land l)
    {
        // On the ice at the edge of the open water: the floe plates running to the vanishing point, the
        // black water steaming, a seal's head in it.
        l.Heavens(l.R.R(0.36f, 0.42f), 0.3f);
        l.Relief(ReliefKind.IceWall, 2, 0.2f);
        l.Ground(GroundKind.Ice, null, null, 1.1f);
        var hole = l.Pond(l.W * l.R.R(0.35f, 0.65f), 0.42f, 40, 0.35f);
        byte w = l.Water(hole, 0.8f, 0.7f);
        WatersKit.Mirror(l, w, 0.25f, 0.8f, glitter: 1f, bright: 1f);
        WatersKit.Surf(l, (x, y) => !hole(x, y) && hole(x, y - 1.2f), "=▬", 0.5f, 1f, 0, 1.2f, "ice edge");
        l.Sprite(l.W * l.R.R(0.4f, 0.6f), 0.4f, new[] { "o" }, 0.3f);
        l.Mist(0.3f);
    }
}

public sealed class LeadArt : LandArt
{
    protected override void Compose(Land l)
    {
        // Standing at the lead: a black lane of open water cutting the white ice to the vanishing point,
        // its edges raised in blocks, the light lying along it.
        l.Heavens(l.R.R(0.38f, 0.44f), 0.3f);
        l.Ground(GroundKind.Ice, null, null, 1.15f);
        var lead = l.River(l.Vx, l.Vx + l.R.R(-12, 12) * l.K, 0.6f, 18, 6);
        byte w = l.Water(lead, 0.8f, 0.7f);
        WatersKit.Mirror(l, w, 0.25f, 0.8f, glitter: 1f, bright: 1f);
        WatersKit.Surf(l, (x, y) => !lead(x, y) && (lead(x + 1.5f, y) || lead(x - 1.5f, y)), "▬=", 0.7f, 1f, 0, 0, "raised edge");
    }
}

public sealed class ThawArt : LandArt
{
    protected override void Compose(Land l)
    {
        // The thaw: a sheet of meltwater on the moss mirroring the sky, broken ice lying out on it, the
        // snow going in patches.
        l.Heavens(l.R.R(0.34f, 0.4f), 0.4f);
        l.Relief(ReliefKind.Hills, 3, 0.2f, snow: true);
        l.Ground(GroundKind.Moss, null, null, 0.55f);
        var melt = l.Pond(l.W * 0.5f, 0.5f, 46, 0.5f);
        WatersKit.Sheet(l, melt, 0.95f);
        l.Scatter("▬=", 0.07f, 0.95f, 0, 0.3f, 0.2f, 0.7f, melt, "ice floating");
        l.Ground(GroundKind.Snow, null, (x, y) => !melt(x, y) && l.N.Fbm(x * 0.15f, y * 0.5f, 2) > 0.55f, 1f);
        l.Near("'·,", 0.3f, 0.5f, 0.2f);
    }
}

public sealed class WaterholeArt : LandArt
{
    protected override void Compose(Land l)
    {
        // At the waterhole: the water a bright eye in the dust, the beasts dark against it as they drink,
        // an acacia's flat crown against the sky.
        l.Heavens(l.R.R(0.38f, 0.44f), 0.15f);
        l.Relief(ReliefKind.Hills, 2, 0.1f);
        l.Ground(GroundKind.Dust, null, null, 0.75f);
        float cx = l.W * l.R.R(0.4f, 0.6f);
        l.Ground(GroundKind.Mud, null, l.Pond(cx, 0.55f, 30), 0.5f);
        WatersKit.Sheet(l, l.Pond(cx, 0.55f, 21), 0.95f);
        l.Tree(TreeKind.Acacia, l.R.Chance(0.5f) ? l.W * 0.15f : l.W * 0.85f, 0.25f, 1.6f);
        l.Herd(Kit.Deer, 3, cx - 18 * l.K, cx + 18 * l.K, 0.42f, 0.5f, 0.3f, 0.2f);
        l.Near("',.", 0.2f, 0.6f, 0.5f);
    }
}

public sealed class OasisArt : LandArt
{
    protected override void Compose(Land l)
    {
        // The oasis from the dune: palms standing dark round a pool of sky in the sand, their crowns
        // doubled in it, the dunes running on.
        l.Heavens(l.R.R(0.34f, 0.4f), 0.12f);
        l.Relief(ReliefKind.Dunes, 4, 0.1f);
        l.Ground(GroundKind.Sand, null, null, 0.85f);
        float cx = l.W * l.R.R(0.4f, 0.6f);
        l.Ground(GroundKind.Moss, null, l.Pond(cx, 0.5f, 30, 0.3f), 0.5f);
        WatersKit.Sheet(l, l.Pond(cx, 0.5f, 20), 0.95f);
        l.Trees(TreeKind.Palm, 6, 0.3f, 0.7f, 1.6f, avoid: (cx, 10 * l.K));
        l.Near("~·.", 0.15f, 0.6f, 0.6f);
    }
}

public sealed class CanalArt : LandArt
{
    protected override void Compose(Land l)
    {
        // Along the towpath: the canal dead straight to the vanishing point, bright between its banks,
        // a row of trees and the path running with it, a barge far down.
        l.Heavens(l.R.R(0.36f, 0.42f), 0.3f);
        l.Relief(ReliefKind.Hills, 2, 0.1f);
        l.Ground(GroundKind.Grass, null, null, 0.5f);
        var canal = WatersKit.Straight(l, 12, l.R.R(-10, 10) * l.K);
        WatersKit.Sheet(l, canal, 0.95f);
        var path = WatersKit.Straight(l, 26, 0);
        l.Ground(GroundKind.Dust, null, (x, y) => path(x, y) && !canal(x, y), 0.9f);
        bool palms = l.R.Chance(0.4f);
        for (int k = 0; k < 7; k++)
        {
            float t = MathF.Pow(0.7f, k), d = t * 0.95f;
            l.Tree(palms ? TreeKind.Palm : TreeKind.Broadleaf, l.Vx - (l.H - l.Horizon) * d * 2.1f, d, 1.1f);
        }
        WatersKit.Boat(l, l.Vx, 0.15f, false);
    }
}

public sealed class DitchArt : LandArt
{
    protected override void Compose(Land l)
    {
        // Along the dyke: the ditch straight to the vanishing point between the fields, bright with the
        // sky, a fence running with it, the hedge and a farmhouse dark at the end.
        l.Heavens(l.R.R(0.36f, 0.42f), 0.3f);
        WatersKit.Skyline(l, 2f, true, true);
        l.Ground(GroundKind.Grass, null, null, 0.5f);
        var ditch = WatersKit.Straight(l, 7, l.R.R(-6, 6) * l.K);
        WatersKit.Sheet(l, ditch, 0.95f);
        l.Scatter("|¦ı", 0.4f, 0.6f, 0.3f, 0, 0.1f, 1f, (x, y) => !ditch(x, y) && (ditch(x + 1.5f, y) || ditch(x - 1.5f, y)), "rushes");
        l.LeadFence(l.R.Chance(0.5f) ? -1 : 1, 9, 5f, 0.6f);
        l.Near("ψΨ\"ʷ", 0.3f, 0.65f, 0.4f);
    }
}

public sealed class TroughArt : LandArt
{
    protected override void Compose(Land l)
    {
        // At the trough: the long stone basin across the foreground, its water bright with the sky, the
        // beasts come down to it, the farm dark on the skyline.
        l.Heavens(l.R.R(0.34f, 0.4f), 0.3f);
        WatersKit.Skyline(l, 2f, true, true);
        l.Ground(GroundKind.Mud, null, null, 0.6f);
        Kit.Some(l, Kit.Cow, 2, 0.3f, 0.6f, 0.4f);
        float x = l.W * l.R.R(0.4f, 0.6f), d = 0.82f, s = l.Scale(d), b = l.YAt(d);
        float hw = 20 * s, h = 3.6f * s, lip = 1.1f * s;
        byte stone = l.C.Mat("trough", Ramps.Rock, Edge.Contour, 10, bg: 1.2f);
        byte water = l.C.Mat("trough water", Ramps.Water, Edge.Contour, 11, bg: 1.3f);
        l.C.Paint((float px, float py, ref Px p) =>
        {
            float u = (px - x) / hw;
            if (MathF.Abs(u) > 1 || py < b - h - lip || py > b) return;
            if (py < b - h && MathF.Abs(u) < 0.94f)
            {
                var m = l.C.At(px, l.Horizon * (0.5f + 0.5f * (py - (b - h - lip)) / lip));
                float rip = 0.75f + 0.35f * l.N.Fbm(px * 0.3f, py * 2, 2);
                p.M = water; p.L = MathF.Min(1, m.L * rip * 1.4f); p.Y = m.Y; p.P = MathF.Max(m.P, 0.2f); return;
            }
            float face = py < b - h ? 0.85f : 0.3f + 0.2f * l.N.Fbm(px * 0.6f, py * 0.6f, 2);
            p.M = stone; p.L = face * l.Li.K + 0.04f; (p.Y, p.P) = l.Li.Tint(0.15f, 0.05f);
        }, x - hw - 1, b - h - lip - 1, x + hw + 1, b + 1);
        float sx = x + hw * (l.R.Chance(0.5f) ? -1 : 1);
        l.Fence(sx, 0.8f, sx, 0.8f, 1, 6, rails: false);
        l.C.Line(water, sx, b - h - lip - 4 * s, sx, b - h - lip, 0.5f, 0.85f * l.Li.K + 0.1f, 0, 0.3f);
        l.Scatter("v·", 0.03f, 0.5f, 0.1f, 0.05f, 0.6f, 1f, tag: "hoofprints");
    }
}
