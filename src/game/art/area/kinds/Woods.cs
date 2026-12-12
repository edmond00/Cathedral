#nullable disable
using System.Linq;
namespace Cathedral.Game.AreaArt;

// Under trees, and the wet woods.
//
// Seen as the crop field is seen: a ground laid in perspective and lit in bands, a dark wall of
// crowns on the horizon against the sky, a foreground of big glyphs, and a line the eye follows in
// (a path, a river, a fallen trunk, a rank of trees). See WoodsColdKit for the shared strokes.

public sealed class ForestArt : LandArt
{
    // Under the eaves of the wood, looking out over a clearing to the wood's far wall: the near
    // trees a dark frame overhead and at one side, a path running across the lit grass into the trees.
    protected override void Compose(Land l)
    {
        bool pine = l.R.Chance(0.35f);
        l.Heavens(l.R.R(0.38f, 0.44f), 0.3f);
        float vx = l.Vx;
        l.Relief(ReliefKind.Hills, 3, 0.1f);
        WoodsColdKit.WoodWall(l, 9, pine);
        l.Ground(GroundKind.Meadow);
        float nx = l.W * l.R.R(0.3f, 0.7f);
        l.Ground(GroundKind.Dust, null, WoodsColdKit.Path(l, vx, nx, 9, 4), 1.5f);
        var bands = WoodsColdKit.Bands(l, 0.6f, 0.7f, 2f);
        WoodsColdKit.Lay(l, (x, y) => 0.35f + 0.8f * bands(x, y), l.Horizon, l.H, 0.3f, 0.85f);
        float side = l.R.Chance(0.5f) ? -1 : 1;
        float tx = side < 0 ? l.W * l.R.R(0.04f, 0.12f) : l.W * l.R.R(0.88f, 0.96f);
        WoodsColdKit.Vault(l, l.W / 2f - side * l.W * 0.1f, -3, l.H * 0.42f, 0.55f, pine, 0.3f);
        WoodsColdKit.Trunk(l, tx, 1.15f, 2.4f, -2, -side * 0.02f, roots: true);
        WoodsColdKit.Trunk(l, tx + side * l.W * 0.14f, 0.7f, 1.6f, -2, side * 0.01f);
        l.Near("♣%&ψ", 0.35f, 0.6f, 0.5f);
        WoodsColdKit.Accent(l, "♠↑*", 0.02f, 0.5f, 1f);
        l.Notes.Add(pine ? "under the pines' eaves" : "under the eaves of the wood");
    }
}

public sealed class GroveArt : LandArt
{
    // A knot of great trees on a rise in the open, dark against the light behind them: the one
    // thing on the horizon, a path running to it, fireflies about it after dark.
    protected override void Compose(Land l)
    {
        bool palm = l.R.Chance(0.3f);
        l.Heavens(l.R.R(0.44f, 0.5f), 0.25f);
        float vx = l.Vx;
        l.Relief(ReliefKind.Hills, 3, 0.1f);
        l.Hedge(1.5f, palm ? ReliefKind.Palms : ReliefKind.Treeline);
        l.Ground(GroundKind.Meadow);
        float nx = l.W * l.R.R(0.3f, 0.7f);
        l.Ground(GroundKind.Dust, null, WoodsColdKit.Path(l, vx, nx, 7, 3), 1.4f);
        var bands = WoodsColdKit.Bands(l, 0.6f, 0.6f, 2f);
        WoodsColdKit.Lay(l, (x, y) => 0.35f + 0.8f * bands(x, y), l.Horizon, l.H, 0.3f, 0.85f);
        // the grove: a mound and its trees, the nearest largest
        float gx = vx + l.R.R(-0.08f, 0.08f) * l.W, gd = l.R.R(0.14f, 0.24f);
        l.Mound(gx, gd, 22, 3f, GroundKind.Moss);
        var kind = palm ? TreeKind.Palm : TreeKind.Broadleaf;
        int n = l.R.I(4, 7);
        var trees = Enumerable.Range(0, n).Select(i => (x: gx + l.R.R(-12, 12) * l.K, d: gd + l.R.R(-0.05f, 0.03f), s: l.R.R(2f, 2.8f)))
            .OrderBy(t => t.d).ToList();
        foreach (var (x, d, s) in trees) l.Tree(kind, x, MathF.Max(0.01f, d), s, 0.35f);
        l.Lights(14, l.Horizon - 8 * l.K, l.H, 0.8f, 0.3f);
        l.Near("ψʷ\",", 0.35f, 0.65f, 0.55f);
        WoodsColdKit.Accent(l, "*✿", 0.015f, 0.4f, 1f);
        l.Notes.Add(palm ? "a grove of palms" : "a grove on a rise");
    }
}

public sealed class CoppiceArt : LandArt
{
    // A ride between hazel stools: each stool a fan of thin poles from one root, in ranks closing
    // on the vanishing point, the cut poles stacked in the foreground.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.4f, 0.46f), 0.3f);
        float vx = l.Vx;
        WoodsColdKit.WoodWall(l, 7, false);
        l.Ground(GroundKind.Leaves);
        float gap = l.R.R(0.1f, 0.16f);
        var ride = WoodsColdKit.RideLight(l, vx, gap);
        var bands = WoodsColdKit.Bands(l, 0.7f, 0.6f, 2f);
        WoodsColdKit.Lay(l, (x, y) => 0.3f + 0.8f * ride(x, y) * (0.5f + 0.6f * bands(x, y)), l.Horizon, l.H, 0.35f, 0.9f);
        // the stools: clumps of hazel poles in rows to the vanishing point, the regrowth of years
        l.CropRows(new[] { " ", ".", "'", "ı", "|", "¦", "|" }, 0.6f, 0.45f, 0.55f, wind: false, heads: 0.45f, soil: Ramps.Straw,
            where: (x, y) => ride(x, y) < 0.6f);
        // the standards left to grow among them
        l.Tree(TreeKind.Broadleaf, vx + l.W * l.R.R(0.2f, 0.4f) * (l.R.Chance(0.5f) ? -1 : 1), l.R.R(0.15f, 0.3f), 1.8f, 0.5f);
        l.Tree(TreeKind.Broadleaf, l.R.Chance(0.5f) ? l.W * l.R.R(-0.05f, 0.1f) : l.W * l.R.R(0.9f, 1.05f), l.R.R(0.55f, 0.75f), 2.2f, 0.6f);
        float px = l.W * (l.R.Chance(0.5f) ? l.R.R(0.08f, 0.25f) : l.R.R(0.75f, 0.92f));
        l.Sprite(px, 0.93f, new[] { "_/_/_/_", "=======", "///////" }, 0.7f, 0.5f);   // the cut poles, stacked
        l.Near(",'`;", 0.3f, 0.55f, 0.6f);
        WoodsColdKit.Accent(l, "♠*", 0.012f, 0.5f, 1f);
        l.Notes.Add("hazel stools along a ride");
    }
}

public sealed class CarrArt : LandArt
{
    // Black water among alders: the wood's wall and the light of the sky lying in the pools, the
    // trunks standing on their own reflections, reeds at the feet.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.4f, 0.46f), 0.3f);
        float vx = l.Vx;
        WoodsColdKit.WoodWall(l, 8, false);
        l.Ground(GroundKind.Mud);
        float o = l.R.R(0, 100);
        Func<float, float, bool> pool = (x, y) =>
        {
            float d = l.DepthAt(y), u = (x - vx) / MathF.Max(0.5f, y - l.Horizon);
            return y > l.Horizon + 0.3f && l.N.Fbm(o + u * 1.4f, 2.5f / (d + 0.15f), 3) + (1 - d) * 0.25f > 0.47f;
        };
        l.Water(pool, 0.95f, 0.2f);
        var spots = Enumerable.Range(0, 11).Select(_ => (x: l.R.R(-2, l.W + 2), d: MathF.Pow(l.R.F(), 1.3f) * 1.15f)).OrderBy(t => t.d).ToList();
        foreach (var (x, d) in spots)
        {
            WoodsColdKit.Trunk(l, x, d, 1f, l.YAt(d) - l.R.R(10, 16) * l.Scale(d), l.R.R(-0.06f, 0.06f), roots: true);
            if (d < 0.8f) l.Tree(TreeKind.Alder, x, d, 0.9f, 0.5f);
        }
        WoodsColdKit.Mirror(l, pool, l.Horizon + 0.3f, 0.65f);
        Kit.Fringe(l, "|¦ı'", 0.25f, 0.7f);
        l.Near("|¦ıψ", 0.3f, 0.55f, 0.35f);
        WoodsColdKit.Accent(l, "*", 0.01f, 0.4f, 0.9f);
        l.Mist(0.3f);
        l.Notes.Add("alders in black water");
    }
}

public sealed class RiverwoodArt : LandArt
{
    // A river running away between willows to the light: the water the bright line in the dark
    // wood, the willows leaning over it in ranks that close on the bend.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.4f, 0.46f), 0.3f);
        float vx = l.Vx;
        WoodsColdKit.WoodWall(l, 7, false);
        l.Ground(GroundKind.Mud);
        l.Ground(GroundKind.Grass, l.YAt(0.05f));
        float nx = l.W * l.R.R(0.35f, 0.65f);
        var river = l.River(vx, nx, 2, 34, 5);
        l.Water(river, 0.8f);
        var bands = WoodsColdKit.Bands(l, 0.5f, 0.6f, 2f);
        WoodsColdKit.Lay(l, (x, y) => river(x, y) ? 1f : 0.3f + 0.6f * bands(x, y), l.Horizon, l.H, 0.3f, 0.8f);
        var spots = new List<(float x, float d)>();
        for (int side = -1; side <= 1; side += 2)
            for (int k = 0; k < 6; k++)
            {
                float d = MathF.Pow(0.66f, k + l.R.R(0, 0.6f)) * 1.1f;
                float w = (2 + 32 * d * d) * l.K * 0.5f;
                float cx = vx + (nx - vx) * d * d;
                spots.Add((cx + side * (w + l.R.R(1, 5) * l.Scale(d)), d));
            }
        foreach (var (x, d) in spots.OrderBy(q => q.d)) l.Tree(TreeKind.Willow, x, d, 1.2f, 0.45f);
        WoodsColdKit.Mirror(l, river, l.Horizon + 0.3f, 0.5f);
        l.Near("|¦ψ'", 0.3f, 0.55f, 0.4f, where: (x, y) => !river(x, y));
        WoodsColdKit.Accent(l, "*", 0.01f, 0.5f, 1f);
        l.Notes.Add("willows down the river");
    }
}

public sealed class UnderstoreyArt : LandArt
{
    // Deep under the trees, in the ferns: a sea of fronds in perspective up to the dim far trunks,
    // the leaves closed overhead, shafts of light falling slantwise into it.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.42f, 0.48f), 0f, 0, bodies: false);
        float vx = l.Vx;
        l.Sun = (vx, l.Horizon - 3, 3, Sky.Daylight.Veil);
        WoodsColdKit.Haze(l, vx, 0, 14 * l.K, 0.8f, 0.6f);
        l.Ground(GroundKind.Moss);
        l.CropRows(Ramps.Vine, 0.55f, 0.7f, 0.9f, wind: false, heads: 0.5f, bright: 0.9f);
        var bands = WoodsColdKit.Bands(l, 0.7f, 1.2f, 3f);
        WoodsColdKit.Lay(l, (x, y) => 0.25f + 0.95f * bands(x, y), l.Horizon, l.H, 0.25f, 0.85f);
        WoodsColdKit.Vault(l, vx, l.H * 0.1f, l.H * 0.55f, 0.6f, false, 0.2f);
        WoodsColdKit.Stand(l, 9, 0.05f, 1.1f, 1.4f, roots: true, avoid: (vx, 0.06f));
        l.Trees(TreeKind.Fig, 2, 0.5f, 0.9f, 1f);
        l.Shafts(3, 0.4f);
        l.Near("♣%&", 0.45f, 0.6f, 0.45f, rows: 4);
        l.Lights(6, l.Horizon, l.H, 0.3f, 0.9f, always: true);
        l.Notes.Add("deep in the ferns");
    }
}

public sealed class GapArt : LandArt
{
    // The gap a fallen giant made: its trunk lying across the new grass towards the far trees, its
    // root plate reared up at the near end, and the light pouring into the hole in the roof.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.36f, 0.42f), 0.2f);
        float vx = l.Vx;
        WoodsColdKit.WoodWall(l, 8, l.R.Chance(0.3f));
        l.Ground(GroundKind.Grass);
        var bands = WoodsColdKit.Bands(l, 0.6f, 0.9f, 2f);
        WoodsColdKit.Lay(l, (x, y) => 0.4f + 0.8f * bands(x, y), l.Horizon, l.H, 0.3f, 0.9f);
        // the fallen trunk: from the root plate near one side to the wall at the vanishing point
        float side = l.R.Chance(0.5f) ? -1 : 1;
        float rx = l.W * (0.5f + side * l.R.R(0.2f, 0.32f)), rd = l.R.R(0.7f, 0.85f);
        float ex = vx + side * l.R.R(0.05f, 0.15f) * l.W, ed = l.R.R(0.08f, 0.15f);
        byte bark = l.C.Mat("fallen", Ramps.Bark, Edge.Contour, 12);
        byte root = l.C.Mat("rootplate", Ramps.Peat, Edge.Contour, 13);
        int steps = 24;
        for (int i = steps; i >= 0; i--)
        {
            float t = i / (float)steps, d = rd + (ed - rd) * t, x = rx + (ex - rx) * t;
            float w = 3.4f * l.Scale(d), y = l.YAt(d) - w * 0.5f;
            float lit = 0.12f + 0.5f * (1 - t) * 0.5f;
            l.C.Line(bark, x, y - w * 0.3f, x, y + w * 0.3f, w, lit * l.Li.K + 0.03f, 0.2f, l.Li.P);
            l.C.Line(bark, x, y - w * 0.45f, x + 0.6f, y - w * 0.45f, MathF.Max(0.35f, w * 0.18f), (0.35f + 0.35f * (1 - t)) * l.Li.K + 0.05f, 0.7f, l.Li.P);
        }
        float s = l.Scale(rd);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float u = (x - rx) / (4.2f * s), v = (y - (l.YAt(rd) - 3.4f * s)) / (4f * s);
            float r2 = u * u + v * v;
            if (r2 > 1 + (l.N.Fbm(x * 0.5f, y * 0.5f, 2) - 0.5f) * 0.6f) return;
            p.M = root; p.L = (0.05f + 0.25f * l.N.Fbm(x * 0.8f, y * 0.8f, 3) * (1 - r2)) * l.Li.K + 0.03f;
            (p.Y, p.P) = l.Li.Tint(0.25f, 0.2f);
        }, rx - 6 * s, l.YAt(rd) - 8 * s, rx + 6 * s, l.YAt(rd) + 1);
        l.Shafts(3, 0.15f);
        l.Scatter("ψʷ'", 0.25f, 0.65f, 0.4f, 0, 0.3f, 1f);
        l.Near("ψʷ\"", 0.35f, 0.65f, 0.55f);
        WoodsColdKit.Accent(l, "*✿", 0.015f, 0.3f, 1f);
        l.Notes.Add("a fallen giant");
    }
}

public sealed class KrummholzArt : LandArt
{
    // The last trees under the peaks: stunted pines crouched in the snow and leaning all one way,
    // the wind's spindrift running across the slope in bands.
    protected override void Compose(Land l)
    {
        Kit.High(l, GroundKind.Snow, snow: true, horizon: 0.36f);
        var bands = WoodsColdKit.Bands(l, 0.8f, 1.6f, 2.5f);
        WoodsColdKit.Lay(l, (x, y) => 0.45f + 0.7f * bands(x, y), l.Horizon, l.H, 0.4f, 0.55f, 1.15f);
        var spots = Enumerable.Range(0, 14).Select(_ => (x: l.R.R(-2, l.W + 2), d: MathF.Pow(l.R.F(), 0.8f) * 1.05f)).OrderBy(t => t.d).ToList();
        foreach (var (x, d) in spots) l.Tree(TreeKind.Krumm, x, d, l.R.R(1.8f, 2.8f), 0.45f);
        WoodsColdKit.Line(l, l.W * (l.R.Chance(0.5f) ? -0.2f : 1.2f), l.Vx, 9, 4, 0.55f, 0.3f);
        l.Scatter("\\'", 0.06f, 0.7f, 0, 0.3f, 0.2f, 1f, tag: "spindrift");
        l.Notes.Add("crooked pines");
    }
}

public sealed class DeadwoodArt : LandArt
{
    // A dead wood against a low, bright sky: the bare trees black and branching, the stumps and the
    // fallen, bracket fungus the only colour.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.5f, 0.56f), 0.35f);
        l.Relief(ReliefKind.Treeline, 4, 0.4f);
        l.Ground(GroundKind.Ash);
        var bands = WoodsColdKit.Bands(l, 0.6f, 0.8f, 2f);
        WoodsColdKit.Lay(l, (x, y) => 0.4f + 0.7f * bands(x, y), l.Horizon, l.H, 0.35f, 0.6f);
        var spots = Enumerable.Range(0, 7).Select(_ => (x: l.R.R(0, l.W), d: MathF.Pow(l.R.F(), 0.7f))).OrderBy(t => t.d).ToList();
        foreach (var (x, d) in spots) l.Tree(TreeKind.Dead, x, d, l.R.R(1.5f, 2.3f), 0.8f);
        l.Trees(TreeKind.Stump, 5, 0.3f, 1f, 1.1f);
        WoodsColdKit.Line(l, l.W * (l.R.Chance(0.5f) ? -0.15f : 1.15f), l.Vx, 8, 3.5f, 0.35f, 0.15f, 0.2f, glyph: null, width: 1f);
        WoodsColdKit.Accent(l, "♠↑", 0.04f, 0.4f, 1f, "fungus");
        l.Near(",.'`", 0.25f, 0.5f, 0.2f);
        l.Notes.Add("dead trees");
    }
}

public sealed class CanopyArt : LandArt
{
    // Up in a great tree: a bough under the feet, leaves round about, and the forest roof rolling
    // away below to the horizon.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.32f, 0.38f), 0.35f);
        l.Relief(ReliefKind.Hills, 3, 0.05f);
        WoodsColdKit.Roof(l, 0f, l.R.Chance(0.25f));
        bool left = l.R.Chance(0.5f);
        WoodsColdKit.Vault(l, left ? l.W * 0.9f : l.W * 0.1f, -4, l.H * 0.55f, 0.75f, false, 0.35f);
        var bough = l.C.Mat("bough", Ramps.Bark, Edge.Contour, 14);
        float y0 = l.H * l.R.R(0.78f, 0.88f), y1 = l.H * l.R.R(0.86f, 0.98f);
        l.C.Curve(bough, left ? -3 : l.W + 3, y0, l.W * 0.5f, y0 - 2, left ? l.W + 3 : -3, y1, 5 * l.K, 2.5f * l.K, 0.12f * l.Li.K + 0.03f, 0.3f, l.Li.P);
        l.C.Curve(bough, left ? -3 : l.W + 3, y0 - 2.3f * l.K, l.W * 0.5f, y0 - 4.3f * l.K, left ? l.W + 3 : -3, y1 - 1.2f * l.K, 0.6f, 0.4f, 0.55f * l.Li.K + 0.05f, 0.8f, l.Li.P);
        l.Birds(3, 0.4f, 0.7f);
        l.Notes.Add("on a bough above the roof of the forest");
    }
}

public sealed class CrownArt : LandArt
{
    // Above the canopy: the treetops rolling away under the sky in rows that close on the horizon,
    // each crown lit on its sunward shoulder, the wind running over them in bands.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.3f, 0.38f), 0.4f);
        l.Relief(ReliefKind.Mountains, 4, 0.05f);
        WoodsColdKit.Roof(l, 0f, l.R.Chance(0.3f), 1.1f);
        l.Birds(5, 0.2f, 0.55f);
    }
}

public sealed class HollowayArt : LandArt
{
    // A lane worn deep into the ground: its banks rising either side with their bedding running
    // away to the vanishing point, roots hanging from their lips, the trees meeting overhead, and the
    // lane going on to the light at its end.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.44f, 0.5f), 0.2f, 0, bodies: false);
        float vx = l.W * l.R.R(0.4f, 0.6f), hy = l.Horizon;
        l.Vx = vx;
        l.Sun = (vx, hy - 2, 3, Sky.Daylight.Veil);
        WoodsColdKit.Haze(l, vx, 0, 14 * l.K, 1.2f, 0.4f);
        l.Ground(GroundKind.Soil);
        float a = l.R.R(0.9f, 1.3f), lip = l.R.R(0.55f, 0.8f);   // floor's spread, the banks' rise
        byte bank = l.C.Mat("bank", Sky.StrataRamp, Edge.Contour, 10, bg: 1.2f);
        float o = l.R.R(0, 100), lit = WoodsColdKit.Side(l, 0) > 0 ? 1 : -1;
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float dx = x - vx, ax = MathF.Abs(dx);
            if (ax < 0.5f) return;
            float u = (y - hy) / ax;                         // constant along a line from the vanishing point
            if (u > 1 / a || u < -lip) return;               // on the lane's floor, or above the bank
            float t = (u + lip) / (1 / a + lip);              // 0 at the lip, 1 at the foot
            float strata = 0.6f + 0.4f * MathF.Sin(u * 18 + l.N.Fbm(o + ax * 0.08f, u * 4, 2) * 3);
            float face = MathF.Sign(dx) == lit ? 0.6f : 1.05f;   // the bank facing the light is the far one
            float near = Math.Clamp(ax / (l.W * 0.5f), 0, 1);
            float lum = (0.06f + 0.8f * face * strata * (0.4f + 0.6f * (1 - t)) * (1 - 0.45f * near)) * (0.4f + 0.6f * l.Li.K);
            lum *= 0.8f + 0.4f * l.N.Fbm(x * 0.6f, y * 0.6f, 2);
            p.M = bank; p.L = lum + 0.02f;
            (p.Y, p.P) = l.Li.Tint(0.45f * strata, 0.12f);
        });
        // the lane's floor: ruts to the light, a pool of it falling at the far end
        var bands = WoodsColdKit.Bands(l, 0.8f, 0.4f, 2f);
        WoodsColdKit.Lay(l, (x, y) =>
        {
            float ax = MathF.Abs(x - vx), dy = y - hy;
            if (dy <= 0 || dy / MathF.Max(0.5f, ax) < 1 / a) return 1;
            return 0.4f + 0.8f * bands(x, y) * (1 - 0.6f * l.DepthAt(y));
        }, hy, l.H, 0.3f, 0.85f);
        // roots hanging from the lips of the banks
        byte root = l.C.Mat("roots", new[] { "." }, Edge.Linear, 11);
        var r = l.R;
        for (int i = 0; i < 14; i++)
        {
            float side = i % 2 == 0 ? -1 : 1, ax = r.R(3, l.W * 0.55f) * l.K / 0.75f, x = vx + side * ax, y = hy - lip * ax;
            l.C.Line(root, x, y, x + r.R(-1, 1), y + r.R(1, 4) * (ax / l.W * 3), 0.4f, 0.35f * l.Li.K + 0.05f, 0.3f, l.Li.P);
        }
        WoodsColdKit.Vault(l, x => hy - 1.5f * l.K - lip * MathF.Abs(x - vx) * 0.95f, hy, false, 0.3f);
        l.Near("♣%~", 0.3f, 0.5f, 0.4f, where: (x, y) => MathF.Abs(x - vx) > (y - hy) / (1 / a) * 0.8f);
        WoodsColdKit.Accent(l, "*", 0.012f, 0.4f, 1f);
        l.Notes.Add("a sunken lane");
    }
}

public sealed class WindbreakArt : LandArt
{
    // A row of poplars standing across the fields, running away to the horizon along one side:
    // the field's furrows converging beside them, the wind laying the crop over in bands.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.36f, 0.42f), 0.35f);
        l.Relief(ReliefKind.Hills, 3, 0.1f);
        l.Hedge(1.5f);
        l.Copse(l.R.Chance(0.5f), 0.7f);
        float vx = l.Vx;
        l.CropRows(l.R.Chance(0.5f) ? Ramps.Wheat : Ramps.Stubble, 0.85f, 0.55f, 0.6f);
        float side = l.R.Chance(0.5f) ? -1 : 1;
        float x0 = vx + side * l.W * l.R.R(0.6f, 0.9f);
        for (int k = 11; k >= 0; k--)
        {
            float t = MathF.Pow(0.75f, k + 0.2f);
            float y = l.Horizon + (l.H + 3 - l.Horizon) * t, x = vx + (x0 - vx) * t;
            float d = (y - l.Horizon) / MathF.Max(1, l.H - l.Horizon);
            l.Tree(TreeKind.Conifer, x, d, 1.9f, 0.55f);
        }
        l.Near("ψΨ¦|", 0.35f, 0.75f, 0.85f);
        l.Birds(l.R.I(2, 5), 0.25f, 0.7f);
        WoodsColdKit.Accent(l, "*•", 0.01f, 0.4f, 1f);
        l.Notes.Add("a windbreak of poplars");
    }
}

public sealed class MangroveArt : LandArt
{
    // Mangroves standing in the tide on their arched roots, in ranks going away along the channel,
    // the sky lying in the water between them.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.42f, 0.48f), 0.35f);
        float vx = l.Vx;
        WoodsColdKit.WoodWall(l, 7, false);
        l.Ground(GroundKind.Mud);
        Func<float, float, bool> sea = (x, y) => y > l.Horizon + 0.3f;
        l.Water(sea, 0.9f, -0.4f);
        byte rootM = l.C.Mat("mangrove roots", Ramps.Bark, Edge.Linear, 10);
        var spots = new List<(float x, float d)>();
        for (int side = -1; side <= 1; side += 2)
            for (int k = 0; k < 4; k++)
            {
                float d = MathF.Pow(0.58f, k + l.R.R(0, 0.5f)) * 0.95f;
                spots.Add((vx + side * l.W * (0.1f + l.R.R(0, 0.2f)) * (0.3f + d * 1.4f), d));
            }
        foreach (var (x, d) in spots.OrderBy(q => q.d))
        {
            float s = l.Scale(d) * 1.5f, b = l.YAt(d), hub = b - 3.2f * s;
            float lum = 0.06f * l.Li.K + 0.02f;
            for (int i = 0; i < 7; i++)
            {
                float fx = x + (i - 3f) * 1.3f * s;
                l.C.Curve(rootM, x + (i - 3f) * 0.25f * s, hub, fx - (i - 3f) * 0.1f * s, hub - 1.2f * s, fx, b, MathF.Max(0.45f, 0.6f * s), MathF.Max(0.4f, 0.45f * s), lum, 0.2f, l.Li.P);
            }
            WoodsColdKit.Trunk(l, x, d - 0.001f, 0.6f, b - 7 * s, 0, false, false, 0.8f);
            l.Tree(TreeKind.Broadleaf, x, MathF.Max(0.01f, d - 0.002f), 1.4f, 0.6f);
        }
        WoodsColdKit.Mirror(l, sea, l.Horizon + 0.3f, 0.4f);
        l.Scatter("ʌ^", 0.04f, 0.5f, 0.2f, 0.1f, 0.6f, 1f, tag: "roots");
        WoodsColdKit.Accent(l, "*", 0.008f, 0.5f, 1f);
        l.Notes.Add("mangroves in the tide");
    }
}

public sealed class SwampArt : LandArt
{
    // Still black water to the far trees, dead trunks standing in it doubled by their reflections,
    // mist lying on it, and lights moving over it after dark.
    protected override void Compose(Land l)
    {
        l.Overcast(l.R.R(0.44f, 0.5f), 0.6f);
        float vx = l.Vx;
        WoodsColdKit.WoodWall(l, 6, l.R.Chance(0.3f));
        l.Ground(GroundKind.Mud);
        float o = l.R.R(0, 100);
        Func<float, float, bool> water = (x, y) =>
        {
            if (y <= l.Horizon + 0.3f) return false;
            float d = l.DepthAt(y), u = (x - vx) / MathF.Max(0.5f, y - l.Horizon);
            return l.N.Fbm(o + u * 1.1f, 2f / (d + 0.2f), 3) + (1 - d) * 0.3f > 0.4f;
        };
        l.Water(water, 0.97f, 0.3f);
        var spots = Enumerable.Range(0, 7).Select(_ => (x: l.R.R(0, l.W), d: MathF.Pow(l.R.F(), 0.8f) * 0.95f)).OrderBy(t => t.d).ToList();
        foreach (var (x, d) in spots) l.Tree(l.R.Chance(0.7f) ? TreeKind.Dead : TreeKind.Willow, x, d, l.R.R(1.1f, 1.6f), 0.7f);
        WoodsColdKit.Mirror(l, water, l.Horizon + 0.3f, 0.7f, 0.6f);
        Kit.Fringe(l, "|¦ı'", 0.2f, 0.75f);
        l.Mist(0.45f);
        l.Lights(8, l.Horizon, l.H, 0.4f, 0.8f);
        WoodsColdKit.Accent(l, "*", 0.01f, 0.5f, 1f);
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
