using System;
#nullable disable
namespace Cathedral.Game.AreaArt;

// Open country: grass, heath and steppe, hills and the things that stand on them.

public sealed class MeadowArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.34f, 0.4f), 0.35f);
        l.Relief(ReliefKind.Hills, 3, 0.1f);
        l.Hedge(l.R.R(1.5f, 2.5f));
        bool tree = l.R.Chance(0.5f);
        if (!tree) l.Copse(true, l.R.R(0.8f, 1.1f));
        PlainsAKit.Sward(l, Ramps.Meadow, 0.75f, gap: 0.12f);
        // Drifts of flowers lying in the grass along the wind.
        float o = l.R.R(0, 100);
        l.Scatter("*✿•", 0.25f, 1f, 0.95f, 0, 0.15f, 1f, (x, y) => l.N.Fbm(o + x * 0.07f / l.K, y * 0.25f / l.K, 3) > 0.56f, "drift gold");
        l.Scatter("*•∙", 0.18f, 0.9f, 0, 0.9f, 0.15f, 1f, (x, y) => l.N.Fbm(o + 50 + x * 0.07f / l.K, y * 0.25f / l.K, 3) > 0.6f, "drift purple");
        if (tree) { PlainsAKit.Lone(l, TreeKind.Broadleaf, l.W * l.R.R(0.25f, 0.75f), l.R.R(0.3f, 0.45f), 2.6f); l.Notes.Add("a lone oak"); }
        l.Near("ψΨʷ✿ψ", 0.45f, 0.8f, 0.8f);
        l.Birds(l.R.I(2, 5), 0.25f, 0.7f);
        l.Lights(10, l.Horizon, l.H);
    }
}

public sealed class GrasslandArt : LandArt
{
    // Big sky, the grass to the edge of the world, the wind running over it in bands.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.5f, 0.56f), 0.5f);
        l.Relief(ReliefKind.Hills, 1.5f, 0.2f);
        PlainsAKit.Lone(l, TreeKind.Broadleaf, l.W * l.R.R(0.1f, 0.9f), 0.01f, 1.2f);
        PlainsAKit.Sward(l, Ramps.Grass, 0.7f, gap: 0.12f, wind: 1.4f);
        if (l.R.Chance(0.6f)) { l.Herd(Kit.Deer, l.R.I(2, 5), l.W * 0.15f, l.W * 0.85f, 0.06f, 0.22f, 0.12f, 0.3f); l.Notes.Add("deer"); }
        l.Scatter("*•", 0.012f, 0.8f, 0, 0.9f, 0.3f, 1f, tag: "flowers");
        l.Near("ψʷ\"'ψ", 0.4f, 0.75f, 0.7f);
        l.Birds(3);
    }
}

public sealed class GreenArt : LandArt
{
    // The village green: mown grass in stripes to the vanishing point, the cottages round it dark
    // on the skyline with their windows lit at dusk, the great tree, the path across.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.36f, 0.42f), 0.35f);
        l.Relief(ReliefKind.Hills, 2.5f, 0.1f);
        l.Hedge(1.5f);
        PlainsAKit.Cottages(l, -3, l.W + 3, l.R.I(6, 9), 4.5f);
        PlainsAKit.Sward(l, Ramps.Grass, 0.55f, gap: 0.12f, streaks: true, wind: 0.8f);
        float tx = l.W * l.R.R(0.25f, 0.75f);
        PlainsAKit.Path(l, l.Vx, l.W * l.R.R(0.4f, 0.6f), 0.6f, 9);
        PlainsAKit.Lone(l, TreeKind.Broadleaf, tx, l.R.R(0.3f, 0.45f), 1.9f);
        if (l.R.Chance(0.35f)) { l.Herd(Kit.Goat, 3, l.W * 0.2f, l.W * 0.8f, 0.5f, 0.75f, 0.55f, 0.1f); l.Notes.Add("goats"); }
        l.Scatter("*•", 0.015f, 0.85f, 0, 0.9f, 0.4f, 1f, tag: "daisies");
        l.Near("ʷ\"ψ,", 0.35f, 0.7f, 0.5f);
    }
}

public sealed class CommonArt : LandArt
{
    // Rough grazing: short turf, a track worn across it, and the gorse standing in dark bushes
    // spattered gold with blossom.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.38f, 0.44f), 0.4f);
        l.Relief(ReliefKind.Hills, 3.5f, 0.1f);
        l.Copse(l.R.Chance(0.5f), l.R.R(0.7f, 1f));
        PlainsAKit.Sward(l, Ramps.Grass, 0.6f, gap: 0.12f, swell: 0.4f);
        PlainsAKit.Path(l, l.Vx, l.W * l.R.R(0.3f, 0.7f), 0.4f, 9, wiggle: 6);
        var spots = new List<(float x, float d)>();
        for (int i = 0; i < 4; i++) spots.Add((l.R.R(-2, l.W + 2), l.R.R(0.15f, 0.95f)));
        foreach (var (x, d) in spots.OrderBy(q => q.d))
        {
            float sz = 2.2f * l.R.R(0.8f, 1.2f);
            PlainsAKit.Lone(l, TreeKind.Shrub, x, d, sz, rim: 1.2f);
            float s = l.Scale(d) * sz;
            for (int k = 0; k < (int)(10 * s) + 2; k++)
                l.C.Stamp((int)(x + l.R.R(-2.6f, 2.6f) * s), (int)(l.YAt(d) - l.R.R(0.3f, 2.2f) * s), l.R.Pick('*', '•', '*', '✱'), 0.9f * l.Li.K + 0.1f, 1f, l.Li.Dark ? 0.4f : 0f);
        }
        l.Notes.Add("gorse in flower");
        if (l.R.Chance(0.4f)) { l.Herd(Kit.Goat, 3, l.W * 0.2f, l.W * 0.8f, 0.35f, 0.65f, 0.6f, 0.1f); l.Notes.Add("goats grazing"); }
        l.Scatter("*•", 0.015f, 0.8f, 0, 0.9f, 0.3f, 1f, tag: "heather");
        l.Near("ʷψ\"*", 0.35f, 0.7f, 0.6f);
    }
}

public sealed class HeathArt : LandArt
{
    // Heather to the skyline, gold on the crests of the wind and purple in its troughs, birches or
    // a standing stone the one upright thing on it.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.38f, 0.44f), 0.55f);
        l.Relief(ReliefKind.Hills, 4.5f, 0.1f);
        l.Relief(ReliefKind.Hills, 2.5f, 0.6f);
        PlainsAKit.Sward(l, Ramps.Heath, 0.45f, p: 0.7f, gap: 0.3f, swell: 0.6f, cell: 2.6f);
        float x = l.W * l.R.R(0.2f, 0.8f);
        if (l.R.Chance(0.6f))
        {
            PlainsAKit.Lone(l, TreeKind.Birch, x + l.R.Pick(-1, 1) * l.R.R(7, 11) * l.K, l.R.R(0.2f, 0.3f), 1.8f);
            PlainsAKit.Lone(l, TreeKind.Birch, x, l.R.R(0.4f, 0.55f), 2.1f);
            l.Notes.Add("birches");
        }
        else
        {
            PlainsAKit.Stone(l, x, l.R.R(0.35f, 0.5f), 1.6f, 9f);
            l.Notes.Add("a standing stone");
        }
        l.Mist(0.25f);
        l.Near("%&*", 0.4f, 0.65f, 0.3f, 0.6f);
    }
}

public sealed class HillArt : LandArt
{
    // The hill seen whole: a dome of grass ringed by sheep tracks, lit on the side of the light,
    // a tree dark on its crown against the sky.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.5f, 0.56f), 0.4f);
        l.Relief(ReliefKind.Hills, 2.5f, 0.1f);
        PlainsAKit.Sward(l, Ramps.Grass, 0.6f, gap: 0.12f);
        float x = l.W * l.R.R(0.35f, 0.65f);
        float top = PlainsAKit.Dome(l, x, 0.12f, l.R.R(44, 56), l.R.R(28, 34), Ramps.Grass, 0.7f);
        PlainsAKit.Lone(l, TreeKind.Broadleaf, x + l.R.R(-3, 3) * l.K, 0.12f, 2.6f, at: top + 0.6f);
        l.Notes.Add("a tree on the crown");
        l.Herd(Kit.Sheep, 4, l.W * 0.1f, l.W * 0.9f, 0.55f, 0.9f, 0.75f, 0.05f);
        l.Near("ψʷ\"'", 0.35f, 0.7f, 0.6f);
        l.Scatter("*•", 0.01f, 0.8f, 0, 0.9f, 0.3f, 1f, tag: "harebells");
        l.Birds(2);
    }
}

public sealed class SlopeArt : LandArt
{
    // Standing on the side of the hill: the ground tilts across the picture, the trees standing
    // plumb on it, the far range level behind.
    protected override void Compose(Land l)
    {
        float mid = l.R.R(0.3f, 0.36f);
        float tilt = l.R.Pick(-1, 1) * l.R.R(0.18f, 0.26f);
        // The sky and the far range go down to where the tilted ground is lowest; the ground then
        // covers them on the high side.
        l.Heavens(mid + Math.Abs(tilt) * l.W * 0.5f / l.H, 0.3f);
        l.Relief(ReliefKind.Mountains, 6, 0f);
        l.Horizon = mid * l.H;
        PlainsAKit.Sward(l, Ramps.Straw, 0.75f, p: 0.05f, gap: 0.12f, tilt: tilt);
        float h0 = l.Horizon;
        var spots = new List<(float x, float d)>();
        for (int i = 0; i < 4; i++) spots.Add((l.R.R(0, l.W), l.R.R(0.1f, 0.6f)));
        foreach (var (x, d) in spots.OrderBy(q => q.d))
        {
            l.Horizon = h0 + tilt * (x - l.W * 0.5f);
            PlainsAKit.Lone(l, TreeKind.Broadleaf, x, d, 1.8f);
        }
        l.Horizon = h0;
        l.Near("/\\'ψ", 0.35f, 0.7f, 0.7f);
        l.Scatter("•*", 0.01f, 0.8f, 0, 0.9f, 0.3f, 1f, tag: "foxgloves");
    }
}

public sealed class PlateauArt : LandArt
{
    // The table of the plateau to the edge of the sky: a high flat of straw and lichen combed by
    // the wind, the snow peaks risen out of the haze at its end, one stone men raised on it.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.46f, 0.5f), 0.3f);
        l.Relief(ReliefKind.Peaks, 8, 0f, snow: true);
        l.Mist(0.45f, l.Horizon - 1.5f * l.K);
        PlainsAKit.Sward(l, Ramps.Straw, 0.85f, p: 0.08f, gap: 0.12f, wind: 1.3f, windAngle: 0.3f);
        float x0 = l.W * l.R.R(0.25f, 0.75f);
        if (l.R.Chance(0.5f)) { PlainsAKit.Stone(l, x0, l.R.R(0.45f, 0.55f), 7f, 14f, cairn: true); l.Notes.Add("a cairn"); }
        else { PlainsAKit.Stone(l, x0, l.R.R(0.45f, 0.55f), 2.2f, 14f); l.Notes.Add("a standing stone"); }
        l.Boulders(3, 0.4f, 1f, 0.9f);
        l.Near(".:°'", 0.3f, 0.55f, 0.3f, 0.1f);
        l.Scatter("•*", 0.008f, 0.8f, 0, 0.9f, 0.3f, 1f, tag: "saxifrage");
        l.Birds(1);
    }
}

public sealed class ValleyArt : LandArt
{
    // Between the two dark flanks, the floor of meadow and the river running in to the far end.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.3f, 0.36f), 0.35f);
        l.Relief(ReliefKind.Mountains, 6, 0f, snow: true);
        float vx = l.Vx;
        PlainsAKit.Sward(l, Ramps.Meadow, 0.75f, gap: 0.12f);
        var river = l.River(vx, l.W * l.R.R(0.35f, 0.65f), 0.4f, 12, 6);
        l.Water(river, 0.75f, -0.3f);
        PlainsAKit.Flank(l, -1, l.R.R(13, 17));
        PlainsAKit.Flank(l, 1, l.R.R(13, 17));
        var spots = new List<(float x, float d)>();
        for (int i = 0; i < 5; i++) spots.Add((l.W * l.R.R(0.2f, 0.8f), l.R.R(0.2f, 0.8f)));
        foreach (var (x, d) in spots.OrderBy(q => q.d))
            if (!river(x, l.YAt(d)) && MathF.Abs(x - vx) < l.W * 0.5f * d) PlainsAKit.Lone(l, TreeKind.Alder, x, d, 1.1f);
        l.Near("ψʷ\"", 0.35f, 0.75f, 0.7f);
        l.Scatter("*•", 0.015f, 0.85f, 0, 0.9f, 0.3f, 1f, tag: "flowers");
    }
}

public sealed class ExposedArt : LandArt
{
    // Nothing between here and the weather: the grass combed flat in long streaks, one dead tree.
    protected override Converter.Grit Grit() => new() { GlitchBands = 4 };

    protected override void Compose(Land l)
    {
        l.Overcast(l.R.R(0.4f, 0.46f), 0.9f);
        l.Relief(ReliefKind.Hills, 3, 0.2f);
        PlainsAKit.Sward(l, Ramps.Grass, 0.3f, p: 0.1f, streaks: true, wind: 1.5f, windAngle: 0.25f);
        PlainsAKit.Lone(l, TreeKind.Dead, l.W * l.R.R(0.25f, 0.75f), l.R.R(0.5f, 0.65f), 2.2f);
        l.Scatter("\\'", 0.08f, 0.35f, 0, 0.2f, 0.2f, 1f, tag: "wind");
        l.Near("\\/'\"", 0.35f, 0.5f, 0.1f, 0.15f);
    }
}

public sealed class GroundArt : LandArt
{
    // A burial ground: low mounds in rows running to the chapel, a marker at the head of each.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.36f, 0.42f), 0.6f);
        l.Relief(ReliefKind.Hills, 2.5f, 0.1f);
        float cx = l.W * l.R.R(0.25f, 0.75f);
        l.Vx = cx;
        PlainsAKit.Cottages(l, cx - 3 * l.K, cx + 3 * l.K, 1, 6f, thatch: false);
        PlainsAKit.Spire(l, cx + l.R.Pick(-1, 1) * 3 * l.K, l.R.R(9, 12));
        for (int i = 0; i < 3; i++) PlainsAKit.Lone(l, TreeKind.Conifer, cx + l.R.Pick(-1, 1) * l.R.R(7, 18) * l.K, 0.02f, l.R.R(1.2f, 1.8f));
        PlainsAKit.Sward(l, Ramps.Grass, 0.4f, gap: 0.12f, wind: 0.7f);
        PlainsAKit.Path(l, cx, cx + l.R.R(-3, 3) * l.K, 0.5f, 7, wiggle: 0.5f, bright: 0.9f);
        // The graves, far to near: rows either side of the path closing on the chapel.
        var mk = l.C.Mat("markers", new[] { "." }, Edge.Linear, 9);
        var graves = new List<(float x, float y, float t)>();
        for (int k = 8; k >= 0; k--)
        {
            float t = MathF.Pow(0.74f, k + 0.2f);
            for (int r = -3; r <= 3; r++)
            {
                if (r == 0) continue;
                float off = r * l.W * 0.16f;
                float x = cx + off * t + l.R.R(-0.5f, 0.5f) * t, y = l.Horizon + (l.H + 1 - l.Horizon) * t;
                if (x < -2 || x > l.W + 2 || l.R.Chance(0.15f)) continue;
                graves.Add((x, y, t));
            }
        }
        foreach (var (x, y, t) in graves)
        {
            float d = l.DepthAt(y);
            l.Mound(x, d, 3.2f, 0.9f, GroundKind.Grass);
            float h = 4.2f * t * l.K / 0.75f, lum = 0.65f * l.Li.K + 0.12f;
            float yy = y - 0.7f * t;
            l.C.Line(mk, x, yy, x, yy - h, MathF.Max(0.45f, 0.9f * t), lum, 0.15f, l.Li.Dark ? 0.5f : 0.05f);
            l.C.Line(mk, x - h * 0.3f, yy - h * 0.7f, x + h * 0.3f, yy - h * 0.7f, MathF.Max(0.4f, 0.7f * t), lum, 0.15f, l.Li.Dark ? 0.5f : 0.05f);
        }
        l.Scatter("*•", 0.012f, 0.8f, 0, 0.9f, 0.3f, 1f, tag: "violets");
        l.Near(",'\"", 0.25f, 0.5f, 0.3f);
        l.Mist(0.2f);
    }
}

public sealed class TreeArt : LandArt
{
    // A single great tree on the plain: the resting place.
    protected override void Compose(Land l)
    {
        if (l.R.Chance(0.5f))
        {
            // Close under it: the crown fills the top of the picture, the plain seen beneath.
            l.Heavens(l.R.R(0.55f, 0.6f), 0.4f);
            l.Relief(ReliefKind.Hills, 2, 0.1f);
            PlainsAKit.Sward(l, Ramps.Grass, 0.7f, gap: 0.12f);
            PlainsAKit.Lone(l, TreeKind.Broadleaf, l.W * l.R.R(0.35f, 0.45f), 0.85f, 3.2f);
            l.Notes.Add("under its crown");
        }
        else
        {
            l.Heavens(l.R.R(0.46f, 0.52f), 0.4f);
            l.Relief(ReliefKind.Hills, 2.5f, 0.1f);
            PlainsAKit.Sward(l, Ramps.Grass, 0.7f, gap: 0.12f);
            PlainsAKit.Path(l, l.Vx, l.W * l.R.R(0.6f, 0.9f), 0.3f, 7, wiggle: 5);
            PlainsAKit.Lone(l, TreeKind.Broadleaf, l.W * l.R.R(0.3f, 0.45f), 0.5f, 2.4f);
        }
        l.Near("ψʷ\"'", 0.4f, 0.75f, 0.7f);
        l.Scatter("*•", 0.01f, 0.8f, 0, 0.9f, 0.3f, 1f, tag: "flowers");
        l.Birds(2);
    }
}

/// <summary>
/// The get-up phase: somebody asleep at the foot of the tree, lying on their side in the grass, head
/// on the arm, knees drawn up. Painted as a body and not stamped as a sprite, so it is the size of
/// the tree it lies under and the converter outlines it like anything else in the place. The tree
/// stands dark against the sky; the sleeper lies just out of its shadow, in the light.
/// </summary>
public sealed class SleeperArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.44f, 0.5f), 0.35f);
        l.Relief(ReliefKind.Hills, 3, 0.1f);
        PlainsAKit.Sward(l, Ramps.Grass, 0.65f, gap: 0.12f);
        const float d = 0.66f, size = 2.8f;
        float tx = l.W * l.R.R(0.24f, 0.32f);
        PlainsAKit.Lone(l, TreeKind.Broadleaf, tx, d, size);

        // The body lies a little in front of the trunk, at the size of a body seen from a few
        // steps away, lit gold against the dark of the shade it sleeps in.
        float bd = 0.8f, u = l.K * 2.7f, by = l.YAt(bd);
        var (yt, pt) = l.Li.Dark ? (0.2f, 0.55f) : (0.8f, 0f);
        byte body = l.C.Mat("sleeper", Ramps.Cloth, Edge.Contour, 14, bg: 1.6f);
        float lk = 0.45f + 0.55f * l.Li.K;
        // Lit from above, darker toward the ground it lies on.
        Func<float, float, float> shade = (x, y) => (0.5f + 0.5f * Math.Clamp((by - y) / (1.6f * u), 0, 1)) * lk + 0.06f;
        float lo = 0.62f * lk + 0.06f;
        // Lying on the side in the grass before the roots: head by the trunk, the long hump of the
        // body, the hip, the knees drawn up.
        float bx = tx + 1.6f * u;
        l.C.Ellipse(body, bx + 2.3f * u, by - 0.65f * u, 2.2f * u, 0.7f * u, shade, yt, pt);     // the body
        l.C.Ellipse(body, bx + 3.5f * u, by - 1.05f * u, 1.15f * u, 1.05f * u, shade, yt, pt);     // the hip
        l.C.Line(body, bx + 4.2f * u, by - 0.8f * u, bx + 5.5f * u, by - 0.5f * u, 0.75f * u, lo, yt, pt); // thigh
        l.C.Line(body, bx + 5.5f * u, by - 0.5f * u, bx + 4.8f * u, by - 0.05f * u, 0.6f * u, lo * 0.9f, yt, pt); // shin, folded back
        l.C.Ellipse(body, bx - 0.2f * u, by - 1.0f * u, 0.8f * u, 0.72f * u, shade, yt, pt);               // the head on the arm
        l.C.Line(body, bx - 0.4f * u, by - 0.2f * u, bx + 1.4f * u, by - 0.3f * u, 0.45f * u, lo * 1.1f, yt, pt); // the arm under it
        // The breath of sleep, rising from the head.
        int zx = (int)(bx + 0.6f * u), zy = (int)(by - 2.2f * u);
        l.C.Stamp(zx, zy, 'z', 0.7f, 0.5f, 0.1f);
        l.C.Stamp(zx + 1, zy - 1, 'z', 0.8f, 0.55f, 0.1f);
        l.C.Stamp(zx + 2, zy - 2, 'Z', 0.9f, 0.6f, 0.1f);
        float x0 = bx - u, x1 = bx + 6 * u;
        l.Near("ψʷ\"'", 0.35f, 0.7f, 0.65f, where: (x, y) => x < x0 || x > x1);
        l.Notes.Add("asleep under the tree");
    }
}

public sealed class HedgerowArt : LandArt
{
    // The hedge running away to the vanishing point, its lumps shrinking as it goes: alone beside a
    // field path, or two of them closing a lane between.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.36f, 0.42f), 0.35f);
        l.Relief(ReliefKind.Hills, 3.5f, 0.1f);
        l.Hedge(1.5f);
        PlainsAKit.Sward(l, Ramps.Meadow, 0.7f, gap: 0.12f);
        float side = l.R.Pick(-1, 1);
        if (l.R.Chance(0.5f))
        {
            PlainsAKit.Path(l, l.Vx, l.Vx + l.R.R(-2, 2) * l.K, 0.6f, 22, wiggle: 2);
            PlainsAKit.HedgeBank(l, -1, 0.28f, l.R.R(9, 12));
            PlainsAKit.HedgeBank(l, 1, 0.28f, l.R.R(9, 12));
            l.Notes.Add("a lane");
        }
        else
        {
            PlainsAKit.Path(l, l.Vx, l.Vx - side * l.W * 0.15f, 0.4f, 9, wiggle: 2);
            PlainsAKit.HedgeBank(l, side, 0.55f, l.R.R(10, 14));
        }
        l.Scatter("•∙", 0.05f, 0.85f, 0.1f, 0.9f, 0.3f, 1f, (x, y) => side * (x - l.Vx) > 0, "berries");
        l.Near("ψʷ\"*", 0.35f, 0.7f, 0.6f);
        l.Birds(3);
    }
}

public sealed class ClearingArt : LandArt
{
    protected override void Compose(Land l)
    {
        bool shafts = l.R.Chance(0.5f);
        // The far side of the clearing a dark wall of trees, the grass between lit by the sky that
        // the wood lets in, and the near trunks framing it in their shade.
        l.Heavens(l.R.R(0.4f, 0.46f), 0.25f);
        PlainsAKit.Treeline(l, l.R.R(8, 10), crown: l.R.R(9f, 12f), bump: 0.45f);
        PlainsAKit.Sward(l, Ramps.Grass, 0.75f, gap: 0.12f, bright: 1.15f);
        float o = l.R.R(0, 100);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float d = l.DepthAt(y);
            float k = Math.Clamp((d - 0.65f - 0.2f * l.N.Fbm(o + x * 0.08f, 2, 2)) * 3, 0, 0.75f);
            p.L *= 1 - k;
        }, 0, l.Horizon, l.W, l.H);
        l.Sprite(l.W * l.R.R(0.35f, 0.65f), 0.45f, new[] { "__==__", "‾‾‾‾‾‾" }, 0.6f, 0.4f);   // a felled log
        // The trunks at the edges, rising out of the picture.
        var (sl, sy, sp) = l.Far(1f);
        byte bark = l.C.Mat("edge trunks", Ramps.Bark, Edge.Contour, 12);
        float lx = l.W * l.R.R(0.02f, 0.12f), rx = l.W * l.R.R(0.88f, 0.98f);
        foreach (var (x, w) in new[] { (lx, l.R.R(2.2f, 3.2f)), (rx, l.R.R(2.2f, 3.2f)) })
            l.C.Paint((float px, float py, ref Px p) =>
            {
                float flare = 1 + 1.5f * MathF.Pow(Math.Clamp((py - l.H * 0.75f) / (l.H * 0.25f), 0, 1), 2);
                float uu = (px - x) / (w * l.K / 0.75f * flare);
                if (MathF.Abs(uu) > 1) return;
                p.M = bark; p.L = sl * 0.12f + 0.03f + 0.05f * l.N.Value(px * 2, py * 0.4f); p.Y = sy * 0.3f; p.P = l.Li.Dark ? 0.6f : sp * 0.5f;
            }, x - 8, 0, x + 8, l.H);
        if (shafts) l.Shafts(3, 0.3f);
        l.Scatter("*•", 0.02f, 0.85f, 0, 0.9f, 0.3f, 0.7f, tag: "foxgloves");
        l.Lights(8, l.Horizon - 4, l.H);
    }
}

public sealed class SavannaArt : LandArt
{
    // Gold grass to the end of the world under the thorn trees' flat crowns.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.48f, 0.54f), 0.25f);
        l.Relief(ReliefKind.Hills, 2, 0.1f);
        PlainsAKit.Sward(l, Ramps.Straw, 0.9f, gap: 0.12f, wind: 1.2f);
        if (l.R.Chance(0.5f))
        {
            // One great thorn tree near, the herd small beyond.
            PlainsAKit.Lone(l, TreeKind.Acacia, l.W * l.R.R(0.25f, 0.75f), 0.7f, 2.4f);
            l.Herd(Kit.Deer, l.R.I(4, 7), l.W * 0.1f, l.W * 0.9f, 0.03f, 0.12f, 0.12f, 0.4f);
        }
        else
        {
            var spots = new List<(float x, float d)>();
            for (int i = 0; i < 4; i++) spots.Add((l.R.R(0, l.W), l.R.R(0.02f, 0.4f)));
            foreach (var (x, d) in spots.OrderBy(q => q.d)) PlainsAKit.Lone(l, TreeKind.Acacia, x, d, 1.4f);
            l.Herd(Kit.Deer, l.R.I(3, 6), l.W * 0.1f, l.W * 0.9f, 0.1f, 0.3f, 0.12f, 0.4f);
        }
        l.Notes.Add("a herd");
        l.Near("'\"/\\", 0.4f, 0.75f, 0.85f);
        l.Scatter("*•", 0.008f, 0.8f, 0, 0.9f, 0.3f, 1f, tag: "flowers");
        l.Birds(2);
    }
}

public sealed class ThornbrushArt : LandArt
{
    // Pale dry grass under a hot sky, the thorn standing in dark tangles across it, a thorn tree
    // above the rest, a goat track winding through.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.44f, 0.5f), 0.15f);
        l.Relief(ReliefKind.Hills, 2, 0.1f);
        PlainsAKit.Sward(l, Ramps.Straw, 0.85f, p: 0.05f, gap: 0.12f, cell: 2.6f, bright: 1.15f, wind: 0.5f);
        if (l.R.Chance(0.5f)) PlainsAKit.Path(l, l.Vx, l.W * l.R.R(0.3f, 0.7f), 0.4f, 8, wiggle: 6);
        var spots = new List<(float x, float d, bool tree)>();
        spots.Add((l.W * l.R.R(0.15f, 0.85f), l.R.R(0.2f, 0.4f), true));
        for (int i = 0; i < 5; i++) spots.Add((l.R.R(-2, l.W + 2), l.R.R(0.15f, 0.9f), false));
        foreach (var (x, d, tree) in spots.OrderBy(q => q.d))
        {
            if (tree) PlainsAKit.Lone(l, TreeKind.Acacia, x, d, 1.8f);
            else PlainsAKit.Thorn(l, x, d, 2.6f);
        }
        l.Scatter("•", 0.01f, 0.8f, 0, 0.9f, 0.3f, 1f, tag: "berries");
        l.Near(",'.+", 0.3f, 0.6f, 0.5f);
    }
}

public sealed class TussockArt : LandArt
{
    // Hummocks of bleached grass in their hundreds, gold on top and dark between, set out to the
    // snows like the rows of a crop nobody sowed.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.4f, 0.46f), 0.5f);
        l.Relief(ReliefKind.Mountains, 6, 0.05f, snow: true);
        PlainsAKit.Sward(l, Ramps.Straw, 0.7f, cell: 3f, gap: 0.12f, wind: 0.8f, bright: 0.75f);
        PlainsAKit.TussockField(l, 6, 6.5f, 2.2f, 0.25f);
        l.Scatter("*•", 0.01f, 0.8f, 0, 0.9f, 0.3f, 1f, tag: "gentians");
    }
}

public sealed class TundraArt : LandArt
{
    // The moss cracked into polygons by the frost, pools lying in it holding the sky.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.42f, 0.48f), 0.5f);
        l.Relief(ReliefKind.Hills, 2.5f, 0.1f, snow: true);
        PlainsAKit.Sward(l, Ramps.Moss, 0.7f, p: 0.1f, gap: 0.2f, cell: 1.6f, bright: 1.1f, wind: 0.9f);
        float o = l.R.R(0, 100);
        float vx = l.Vx, depth = l.H - l.Horizon;
        byte crack = l.C.Mat("frost crack", new[] { " ", " ", "." }, Edge.None, 5);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float dy = MathF.Max(0.4f, y - l.Horizon);
            var (d1, d2, _) = l.N.Voronoi(o + (x - vx) / dy * 1.2f, depth / dy * 0.9f);
            if (d2 - d1 > 0.13f) return;
            p.M = crack; p.L *= 0.15f;
        }, 0, l.YAt(0.05f), l.W, l.H);
        for (int i = 0; i < 3; i++) l.Water(l.Pond(l.W * l.R.R(0.1f, 0.9f), l.R.R(0.15f, 0.7f), l.R.R(8, 14), 0.4f), 0.95f, -0.4f);
        l.Scatter("*·", 0.05f, 0.9f, 0.1f, 0.5f, 0.3f, 1f, tag: "cotton");
        if (l.R.Chance(0.6f)) { l.Herd(Kit.Deer, l.R.I(3, 6), l.W * 0.1f, l.W * 0.9f, 0.04f, 0.2f, 0.12f, 0.2f); l.Notes.Add("caribou"); }
        else l.Notes.Add("polygon ground");
        l.Near(".·o%", 0.3f, 0.6f, 0.2f, 0.1f);
    }
}

public sealed class BarrensArt : LandArt
{
    // Bare rock and lichen in plates to the skyline, and the cairn standing dark on it.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.44f, 0.5f), 0.6f);
        l.Relief(ReliefKind.Crags, 3, 0.4f);
        PlainsAKit.Sward(l, Ramps.Lichen, 0.55f, p: 0.12f, cell: 2.2f, gap: 0.3f, wind: 1.2f, bright: 1.1f);
        float x = l.W * l.R.R(0.25f, 0.75f);
        PlainsAKit.Path(l, l.Vx, x, 0.3f, 5, wiggle: 3, bright: 0.7f);
        l.Boulders(l.R.I(3, 6), 0.2f, 0.9f, 1.3f);
        PlainsAKit.Stone(l, x, l.R.R(0.42f, 0.52f), 6f, 16f, cairn: true);
        l.Scatter("o°.", 0.06f, 0.7f, 0, 0.1f, 0.4f, 1f, tag: "stones");
        l.Near("o°.,", 0.3f, 0.6f, 0.1f, 0.1f);
        l.Notes.Add("a cairn");
    }
}

public sealed class FrostfieldArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.36f, 0.42f), 0.3f);
        l.Relief(ReliefKind.Mountains, 5, 0.05f, snow: true);
        l.Relief(ReliefKind.Crags, 1.8f, 1f, x0: l.W * l.R.R(-0.2f, 0.4f), x1: l.W * l.R.R(0.6f, 1.2f));
        float side = l.R.Chance(0.5f) ? -1 : 1;
        // Frost polygons: frosted, heaved centres lit, the ice-wedge troughs dark between them, the
        // net of them closing up to the horizon.
        PlainsBKit.Field(l, Ramps.Snow, Ramps.Gravel, 0.3f, 0.12f, Lay.Cells, freq: 0.75f, fill: 0.72f, wind: 0.7f, yDark: 0.05f, pDark: 0.25f, bright: 1.6f, darkL: 0.8f);
        l.Near("○oO°", 0.22f, 0.8f, 0.35f, 0.15f);
        // Marker cairns running off to the vanishing point.
        PlainsBKit.Along(l, side, 6, (x, by, t) => PlainsBKit.Stone(l, x, by, 7 * t * l.K / 0.75f, 1.3f * t * l.K / 0.75f + 0.3f, top: 0.6f), spread: 0.75f, ratio: 0.62f, start: 0.85f);
        PlainsBKit.Accent(l, "*✱", 10, 0.3f, 1f);   // purple saxifrage in the cracks
    }
}

public sealed class PingoArt : LandArt
{
    protected override void Compose(Land l)
    {
        bool near = l.R.Chance(0.5f);    // the hill far on the tundra, or close and huge
        l.Heavens(l.R.R(near ? 0.5f : 0.4f, near ? 0.56f : 0.46f), 0.35f);
        l.Relief(ReliefKind.Hills, 2, 0.05f);
        float x = l.W * l.R.R(0.35f, 0.65f);
        l.Vx = x;
        // Ice-wedge polygons of sedge and moss, lit gold, dark wet troughs between.
        PlainsBKit.Field(l, Ramps.Grass, Ramps.Peat, 0.7f, 0f, Lay.Cells, freq: 0.7f, fill: 0.65f, wind: 1f, yDark: 0.2f, pDark: 0.3f);
        // A thaw stream running from our feet to the hill: the line the eye follows.
        float nx = x + (l.R.Chance(0.5f) ? -1 : 1) * l.W * l.R.R(0.2f, 0.4f);
        PlainsBKit.Mirror(l, l.River(x, nx, 0.4f, 3.5f, 3f), 0.9f);
        // The ice-cored hill, its summit split open where the ice beneath pushed through.
        float d = near ? 0.18f : 0.03f, b = l.YAt(d), s = l.K / 0.75f;
        float hw = (near ? 28 : 15) * s, h = (near ? 16 : 10) * s, cw = l.R.R(0.12f, 0.2f);
        var dome = PlainsBKit.Dome(x, b, hw, h, 1.3f);
        Func<float, float> top = px =>
        {
            float t = dome(px), u = (px - x) / hw;
            return MathF.Abs(u) < cw ? t + h * 0.18f * (1 - (u / cw) * (u / cw)) : t;
        };
        PlainsBKit.Mass(l, top, b, x, hw, Ramps.Moss, 0.35f, 0.05f, sil: near ? 0.15f : 0.55f, shade: dome);
        byte ice = l.C.Mat("pingo ice", Ramps.Ice, Edge.Contour, 9, bg: 1.4f);
        float iy = b - h * 0.9f;
        l.C.Ellipse(ice, x, iy, hw * cw * 0.8f, h * 0.08f + 0.4f, (px, py) => (0.6f + 0.3f * l.N.Fbm(px, py, 2)) * l.Li.K + 0.1f, 0.05f, 0.45f);
        l.Mist(0.2f);
        l.Near("ψ\"'*", 0.3f, 0.75f, 0.6f);
        PlainsBKit.Accent(l, "*•", 8, 0.4f, 1f);
        l.Notes.Add(near ? "the hill close" : "the hill far");
    }
}

public sealed class EskerArt : LandArt
{
    protected override void Compose(Land l)
    {
        bool lake = l.R.Chance(0.7f);
        var N = l.N;
        // The esker side on: a long gravel ridge snaking across the middle distance, dark pines on its crest.
        l.Heavens(l.R.R(0.32f, 0.38f), 0.35f);
        l.Relief(ReliefKind.Hills, 3, 0.05f);
        float dR = lake ? 0.1f : 0.22f, b = l.YAt(dR), s = l.K / 0.75f, h = l.R.R(3.2f, 4.5f) * s, o = l.R.R(0, 100);
        float a = l.R.R(-0.15f, 0.2f) * l.W, z = l.R.R(0.8f, 1.15f) * l.W;
        l.Vx = l.W * l.R.R(0.35f, 0.65f);
        PlainsBKit.Field(l, Ramps.Heath, Ramps.Peat, 0.6f, 0.12f, Lay.Rows, freq: 0.6f, fill: 0.55f, wobble: 0.3f, yDark: 0.15f, pDark: 0.25f);
        Func<float, float> top = px =>
        {
            float u = (px - a) / (z - a);
            if (u < 0 || u > 1) return b + 1;
            float taper = MathF.Min(1, MathF.Min(u, 1 - u) * 5);
            return b - h * MathF.Sqrt(taper) * (0.7f + 0.4f * N.Fbm(o + px * 0.07f / l.K, 1, 2));
        };
        PlainsBKit.Mass(l, top, b, (a + z) / 2, (z - a) / 2, Ramps.Gravel, 0.45f, 0.05f, sil: 0.35f);
        var pines = Enumerable.Range(0, 10).Select(_ => l.R.R(a, z)).OrderBy(px => px).ToList();
        foreach (float px in pines)
        {
            float ty = top(px);
            if (ty > b - 1) continue;
            l.Tree(TreeKind.Conifer, px, (ty + 0.4f - l.Horizon) / (l.H - l.Horizon), l.R.R(1.4f, 2f), 0.65f);
        }
        if (lake)
        {
            // A lake at its foot, holding the ridge and its pines upside down.
            float far = b + 0.3f, near = l.YAt(l.R.R(0.42f, 0.55f));
            PlainsBKit.Mirror(l, (px, py) => py > far && py < near + 1.2f * MathF.Sin(px * 0.15f / l.K + o) * l.K, 1f, far, 0.7f);
            l.Notes.Add("a lake under it");
        }
        else
        {
            // A track runs to it and climbs its flank.
            l.Track(l.Vx, l.Vx + l.R.R(-0.3f, 0.3f) * l.W, 0.4f, 4f, GroundKind.Gravel, 2f);
            l.Notes.Add("a track to it");
        }
        l.Near("ψ%\"*", 0.3f, 0.7f, 0.4f, 0.2f);
        PlainsBKit.Accent(l, "*•", 8, 0.5f, 1f);
    }
}

public sealed class TermitaryArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.5f, 0.56f), 0.2f);
        l.Relief(ReliefKind.Hills, 2, 0.05f);
        for (int i = 0; i < 3; i++) l.Tree(TreeKind.Acacia, l.W * l.R.R(0.05f, 0.95f), 0.01f, l.R.R(0.8f, 1.1f), 0.65f);
        // Golden grass in the wind, red earth between the tussocks.
        PlainsBKit.Field(l, Ramps.Grass, Ramps.Soil, 0.9f, 0f, Lay.Rows, freq: 0.6f, fill: 0.55f, wobble: 0.3f, yDark: 0.45f, pDark: 0.08f);
        float s = l.K / 0.75f;
        for (int i = 0; i < 4; i++) { float d = l.R.R(0.02f, 0.2f); Mound(l, l.W * l.R.R(0, 1), l.YAt(d), l.Scale(d) * 6, l.Scale(d) * 2.2f); }
        // One cathedral of earth near us, its spires fluted by the rain; its fellows in a file to the
        // vanishing point on the other side.
        float x = l.W * (l.R.Chance(0.5f) ? l.R.R(0.2f, 0.4f) : l.R.R(0.6f, 0.8f)), by = l.YAt(0.8f);
        float side = x < l.W / 2 ? 1 : -1;
        PlainsBKit.Along(l, side, 4, (mx, my, t) => Mound(l, mx, my, 16 * t * s + 1f, 5.5f * t * s + 0.6f), spread: 0.55f, ratio: 0.55f, start: 0.55f);
        Mound(l, x, by, 21 * s, 7f * s);
        l.Near("ψʷ\"'", 0.35f, 0.75f, 0.85f);
        PlainsBKit.Accent(l, "*•", 6, 0.4f, 1f);
    }

    /// <summary>A termite tower: a buttressed mass of red earth rising into fluted spires, lit on the
    /// light's side, its tips catching gold.</summary>
    public static void Mound(Land l, float x, float by, float h, float w)
    {
        byte m = l.C.Mat($"termitary{l.C.Mats.Count}", Sky.StrataRamp, Edge.Contour, 8);
        float lx = l.Sun.x > x ? 1 : -1, o = l.R.R(0, 100);
        var sp = new (float dx, float h)[] { (0, h), (-w * 0.45f, h * l.R.R(0.5f, 0.7f)), (w * 0.5f, h * l.R.R(0.35f, 0.55f)) };
        var N = l.N; var Li = l.Li;
        l.C.Paint((float px, float py, ref Px p) =>
        {
            float best = -1, face = 0, tt = 0;
            foreach (var (dx, hh) in sp)
            {
                float t = (by - py) / hh;
                if (t < 0 || t > 1) continue;
                float hw = w * (0.75f - 0.65f * MathF.Pow(t, 0.6f)) * (1 + 0.1f * MathF.Sin(t * 11 + o + dx));
                float u = (px - x - dx) / MathF.Max(0.3f, hw);
                if (MathF.Abs(u) > 1) continue;
                float f = Math.Clamp(0.45f + 0.55f * u * lx, 0, 1);
                if (best < 0 || hh > best) { best = hh; face = f; tt = t; }
            }
            if (best < 0) return;
            float flute = 0.8f + 0.2f * MathF.Sin((px - x) * 2.2f / MathF.Max(0.5f, w * 0.2f) + o);
            float lum = (0.12f + 0.95f * face) * flute * (0.85f + 0.3f * N.Fbm(o + px * 0.8f, py * 0.4f, 2));
            var (ty, tp) = Li.Tint(0.4f + 0.45f * face, 0.06f + 0.12f * (1 - face));
            if (tt > 0.92f) { lum = MathF.Max(lum, 0.7f); (ty, tp) = Li.Tint(0.9f, 0.05f); }
            p.M = m; p.L = lum * Li.K + 0.03f; p.Y = ty; p.P = tp;
        }, x - w * 1.3f - 1, by - h - 1, x + w * 1.3f + 1, by + 0.3f);
    }
}

public sealed class InselbergArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.52f, 0.58f), 0.25f);
        float x = l.W * l.R.R(0.35f, 0.65f), s = l.K / 0.75f;
        l.Vx = x + l.R.R(-4, 4) * s;
        for (int i = 0; i < 3; i++) l.Tree(TreeKind.Acacia, l.W * l.R.R(0, 1), 0.01f, l.R.R(0.7f, 1f), 0.65f);
        PlainsBKit.Field(l, Ramps.Grass, Ramps.Soil, 0.9f, 0f, Lay.Rows, freq: 0.55f, fill: 0.55f, wobble: 0.3f, yDark: 0.4f);
        // One great dome of bare rock alone on the plain, its flanks peeling in sheets.
        float b = l.Horizon + 0.4f, hw = 15 * s, h = 10 * s;
        var dome = PlainsBKit.Dome(x, b, hw, h, 0.55f, px => 0.92f + 0.1f * l.N.Fbm(px * 0.15f, 3, 2));
        float o = l.R.R(0, 100);
        PlainsBKit.Mass(l, dome, b, x, hw, Ramps.Rock, 0.3f, 0.06f, sil: 0.5f,
            hole: (px, py) => { float r = MathF.Sqrt(MathF.Pow((px - x) / hw, 2) + MathF.Pow((b - py) / h, 2)); float f = r * 3.2f + l.N.Fbm(o + px * 0.1f, py * 0.1f, 2) * 0.3f; return f - MathF.Floor(f) < 0.06f && r < 0.95f; });
        // A track running out to it.
        l.Track(l.Vx, l.Vx + l.R.R(-0.3f, 0.3f) * l.W, 0.3f, 4.5f, GroundKind.Dust, 2f);
        l.Near("ψ\"'ʷ", 0.35f, 0.75f, 0.9f);
        PlainsBKit.Accent(l, "*•", 6, 0.4f, 1f);
    }
}

public sealed class KopjeArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.44f, 0.5f), 0.2f);
        l.Relief(ReliefKind.Hills, 2, 0.05f);
        for (int i = 0; i < 2; i++) l.Tree(TreeKind.Acacia, l.W * l.R.R(0, 1), 0.01f, l.R.R(0.7f, 1f), 0.65f);
        float s = l.K / 0.75f;
        bool left = l.R.Chance(0.5f);
        // Another kopje out on the plain, where the rows of grass run to.
        float fx = l.W * (left ? l.R.R(0.6f, 0.85f) : l.R.R(0.15f, 0.4f));
        l.Vx = fx;
        PlainsBKit.Field(l, Ramps.Grass, Ramps.Soil, 0.9f, 0f, Lay.Rows, freq: 0.6f, fill: 0.55f, wobble: 0.3f, yDark: 0.4f);
        Tor(l, fx, l.YAt(0.03f), 0.75f * s);
        // The kopje we stand on: great rounded boulders heaped up one side of the view, lit on their
        // crowns, dark in the clefts, the plain running away beyond them.
        Tor(l, (left ? 6 : l.W - 6) * s, l.H + 2, 3.2f * s);
        l.Near("ψ\"'ʷ", 0.3f, 0.75f, 0.9f);
        PlainsBKit.Accent(l, "*•", 6, 0.4f, 1f);
    }

    /// <summary>A tor: rounded boulders heaped in courses, each lit on its top and the light's side,
    /// dark in the clefts between, the highest balanced on the rest.</summary>
    static void Tor(Land l, float cx, float by, float k)
    {
        var stones = new List<(float x, float y, float rx, float ry)>();
        float y = by;
        int[] course = { 4, 3, 2, 1 };
        float w = 7 * k;
        for (int c = 0; c < course.Length; c++)
        {
            float ry = l.R.R(1.6f, 2.2f) * k * (1 - c * 0.12f);
            for (int i = 0; i < course[c]; i++)
            {
                float fx = course[c] == 1 ? 0 : (i / (course[c] - 1f) - 0.5f) * w * (1 - c * 0.22f);
                stones.Add((cx + fx + l.R.R(-0.6f, 0.6f) * k, y - ry * 0.8f, ry * l.R.R(1.2f, 1.7f), ry));
            }
            y -= ry * 1.45f;
            if (c == 2 && l.R.Chance(0.4f)) break;
        }
        byte m = l.C.Mat($"tor{l.C.Mats.Count}", Ramps.Rock, Edge.Contour, 8, bg: 1.2f);
        float lx = l.Sun.x > cx ? 1 : -1;
        var N = l.N; var Li = l.Li;
        float o = l.R.R(0, 100);
        foreach (var st in stones)
        {
            var (sx, sy, rx, ry) = st;
            l.C.Paint((float px, float py, ref Px p) =>
            {
                float u = (px - sx) / rx, vv = (py - sy) / ry;
                float d2 = u * u + vv * vv;
                if (d2 > 1 + (N.Fbm(o + px * 0.4f, py * 0.4f, 2) - 0.5f) * 0.25f) return;
                float nz = MathF.Sqrt(MathF.Max(0, 1 - d2));
                float face = Math.Clamp(0.35f + 0.5f * u * lx - 0.45f * vv + 0.2f * nz, 0, 1);
                float lum = (0.06f + 0.85f * face * face) * (0.85f + 0.3f * N.Fbm(px * 0.7f, py * 0.7f, 2));
                if (d2 > 0.8f) lum *= 0.55f;                 // the cleft where it meets the next
                var (ty, tp) = Li.Tint(0.25f + 0.55f * face, 0.05f + 0.15f * (1 - face));
                p.M = m; p.L = lum * Li.K + 0.03f; p.Y = ty; p.P = tp;
            }, sx - rx - 1, sy - ry - 1, sx + rx + 1, sy + ry + 1);
        }
    }
}

public sealed class BarrowArt : LandArt
{
    protected override void Compose(Land l)
    {
        float s = l.K / 0.75f;
        {
            // A long barrow lying across the view, its stone mouth facing us, a path of stones to it.
            l.Heavens(l.R.R(0.4f, 0.46f), 0.5f);
            l.Relief(ReliefKind.Hills, 3, 0.05f);
            l.Hedge(1.5f);
            float x = l.W * l.R.R(0.38f, 0.62f), d = 0.16f, b = l.YAt(d);
            l.Vx = x;
            PlainsBKit.Field(l, Ramps.Grass, Ramps.Peat, 0.65f, 0f, Lay.Rows, freq: 0.6f, fill: 0.6f, wobble: 0.2f, yDark: 0.2f, pDark: 0.15f);
            float hw = l.R.R(17, 22) * s, h = l.R.R(6, 7.5f) * s;
            var mound = PlainsBKit.Dome(x, b, hw, h, 0.45f);
            PlainsBKit.Mass(l, mound, b, x, hw, Ramps.Grass, 0.35f, 0.05f, sil: 0.5f);
            Mouth(l, x, b, s * 1.1f);
            PlainsBKit.Along(l, l.R.Chance(0.5f) ? -0.25f : 0.25f, 6, (sx, sy, t) => PlainsBKit.Stone(l, sx, sy, 3.5f * t * s + 0.5f, 1.2f * t * s + 0.3f, top: 0.5f), spread: 1f, ratio: 0.7f, start: 0.9f);
        }
        l.Mist(0.25f);
        l.Near("ψʷ\"'", 0.3f, 0.7f, 0.5f);
        PlainsBKit.Accent(l, "*•%", 10, 0.3f, 1f);
    }

    /// <summary>The way in: two uprights and a capstone over a mouth of dark.</summary>
    static void Mouth(Land l, float x, float b, float s)
    {
        byte dark = l.C.Mat("barrow mouth", Ramps.Dark, Edge.None, 11);
        float w = 1.6f * s, h = 2.6f * s;
        l.C.Rect(dark, x - w, b - h, x + w, b, (_, _) => 0.01f);
        PlainsBKit.Stone(l, x - w - 0.6f * s, b + 0.2f, h + 0.2f, 0.7f * s, top: 0.1f);
        PlainsBKit.Stone(l, x + w + 0.6f * s, b + 0.2f, h + 0.2f, 0.7f * s, top: 0.1f);
        byte cap = l.C.Mat("capstone", Ramps.Rock, Edge.Contour, 12);
        l.C.Rect(cap, x - w - 1.6f * s, b - h - 1.2f * s, x + w + 1.6f * s, b - h, (_, py) => (py < b - h - 0.9f * s ? 0.7f : 0.3f) * l.Li.K + 0.04f, l.Li.Tint(0.6f, 0.05f).y, l.Li.P);
    }
}

public sealed class HengeArt : LandArt
{
    protected override void Compose(Land l)
    {
        float s = l.K / 0.75f;
        {
            // Close under the ring, the eye low: the stones and their lintels black against the sky,
            // the light coming through between them.
            l.Heavens(l.R.R(0.5f, 0.56f), 0.4f);
            l.Relief(ReliefKind.Hills, 2, 0.05f);
            float cx = l.W * l.R.R(0.4f, 0.6f);
            l.Vx = cx;
            PlainsBKit.Field(l, Ramps.Grass, Ramps.Peat, 0.65f, 0f, Lay.Rows, freq: 0.6f, fill: 0.6f, wobble: 0.15f, yDark: 0.2f, pDark: 0.15f);
            var stones = new List<(float x, float d)>();
            int n = 12;
            float ph = l.R.R(0, 1);
            for (int i = 0; i < n; i++)
            {
                float a = (i + ph) / n * MathF.Tau;
                if (l.R.Chance(0.2f)) continue;   // fallen
                stones.Add((cx + l.W * 0.55f * MathF.Cos(a), 0.12f + 0.2f * (1 + MathF.Sin(a))));
            }
            foreach (var (x, d) in stones.OrderBy(t => t.d))
            {
                float k = l.Scale(d) / l.K * s * 1.4f, by = l.YAt(d);
                PlainsBKit.Stone(l, x, by, 11 * k, 1.8f * k, top: 0.1f, y: 0.05f);
            }
            // Lintels over the pairs standing far side of the ring.
            var far = stones.Where(t => t.d < 0.2f).OrderBy(t => t.x).ToList();
            byte lin = l.C.Mat("lintel", Ramps.Rock, Edge.Contour, 9);
            for (int i = 0; i + 1 < far.Count; i += 2)
            {
                var (a, b) = (far[i], far[i + 1]);
                float k = l.Scale(a.d) / l.K * s * 1.4f, ty = l.YAt(a.d) - 11 * k;
                if (MathF.Abs(b.x - a.x) > 12 * k) continue;
                l.C.Rect(lin, a.x - 2 * k, ty - 1.4f * k, b.x + 2 * k, ty + 0.2f, (_, py) => (py < ty - 1.1f * k ? 0.65f : 0.18f) * l.Li.K + 0.03f, l.Li.Tint(0.7f, 0.05f).y, l.Li.P);
            }
        }
        l.Near("ψʷ\"'", 0.3f, 0.7f, 0.5f);
        PlainsBKit.Accent(l, "*•", 8, 0.3f, 1f);
    }
}

public sealed class BurnArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Overcast(l.R.R(0.4f, 0.46f), 0.7f);
        var r = l.C.Sub("burn glow");
        if (l.R.Chance(0.5f))
        {
            // The fire front still burning along the horizon, gold under the smoke.
            l.C.Glow(l.W * 0.5f, l.Horizon, l.W * 0.7f, 0.55f, 1f, 0.2f, 4f);
            l.Notes.Add("the fire front");
        }
        l.Relief(ReliefKind.Treeline, 3, 1f);
        // Pale ash in rows where the stand was, black char between.
        PlainsBKit.Field(l, Ramps.Ash, Ramps.Ash, 0.1f, 0.1f, Lay.Rows, freq: 0.6f, fill: 0.5f, wind: 0.5f, wobble: 0.3f, yDark: 0f, pDark: 0.15f, bright: 1.3f, darkL: 0.5f);
        // Charred trunks standing in ranks to the vanishing point, the nearest huge.
        float side = l.R.Chance(0.5f) ? -1 : 1;
        PlainsBKit.Along(l, side, 7, (x, by, t) => Snag(l, x, by, 20 * t * l.K / 0.75f + 1.5f, 1.2f * t * l.K / 0.75f + 0.3f), spread: 0.7f, ratio: 0.66f, start: 0.95f);
        PlainsBKit.Along(l, -side * 0.5f, 6, (x, by, t) => Snag(l, x, by, 16 * t * l.K / 0.75f + 1.2f, 1f * t * l.K / 0.75f + 0.3f), spread: 0.9f, ratio: 0.66f, start: 0.7f);
        // Embers glowing in the ash, the stronger the darker the hour.
        int n = l.Li.Dark ? 18 : l.Li.Low ? 12 : 6;
        for (int i = 0; i < n; i++)
        {
            float d = r.R(0.15f, 1f), x = r.R(0, l.W), y = l.YAt(d);
            l.C.Glow(x, y, 1.2f + 1.5f * d, l.Li.Dark ? 0.5f : 0.3f, 1f, 0f);
            l.C.Stamp((int)x, (int)y, r.Pick('·', '∙', '*'), 1f, 1f, 0f);
        }
        // Smoke rising from a smoulder.
        float sx = l.W * l.R.R(0.2f, 0.8f), o = l.R.R(0, 100);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float t = 1 - y / l.Horizon;
            float c = sx + t * t * 8 * l.K + (l.N.Fbm(o + y * 0.2f, 1, 2) - 0.5f) * 3 * l.K;
            float w = (1 + 6 * t) * l.K;
            float k = Math.Clamp(1 - MathF.Abs(x - c) / w, 0, 1) * (0.3f + 0.5f * l.N.Fbm(o + x * 0.3f, y * 0.3f, 3)) * 0.6f;
            p.L += (0.5f * l.Li.K - p.L) * k; p.P = MathF.Max(p.P, 0.15f * k);
        }, 0, 0, l.W, l.Horizon + 1);
        l.Near("ψ'.,", 0.15f, 0.5f, 0.1f);
        PlainsBKit.Accent(l, "ψ*", 10, 0.4f, 1f, tag: "fireweed");   // fireweed coming up, the first colour back
    }

    /// <summary>A burnt trunk: a black post, its stubs of branch, a glint of ember low on it.</summary>
    static void Snag(Land l, float x, float by, float h, float w)
    {
        byte m = l.C.Mat($"snag{l.C.Mats.Count}", Ramps.Bark, Edge.Contour, 9);
        float lx = l.Sun.x > x ? 1 : -1, top = by - h * l.R.R(0.6f, 1f);
        float lum = 0.07f;
        l.C.Line(m, x, by, x + l.R.R(-0.3f, 0.3f) * w, top, w * 2, lum, 0.05f, 0.15f);
        for (int i = 0; i < 3; i++)
        {
            float yy = top + (by - top) * l.R.R(0.05f, 0.5f), dir = l.R.Chance(0.5f) ? 1 : -1;
            l.C.Line(m, x, yy, x + dir * w * l.R.R(2, 5), yy - w * l.R.R(1, 3), MathF.Max(0.4f, w * 0.7f), lum, 0.05f, 0.15f);
        }
        // the edge towards the light, charred silver
        l.C.Line(m, x + lx * w * 0.8f, by, x + lx * w * 0.8f, top + 0.5f, MathF.Max(0.3f, w * 0.4f), 0.3f * l.Li.K + 0.05f, 0.1f, 0.15f);
    }
}

public sealed class RuinArt : LandArt
{
    protected override void Compose(Land l)
    {
        float s = l.K / 0.75f;
        l.Heavens(l.R.R(0.4f, 0.46f), 0.4f);
        l.Relief(ReliefKind.Hills, 3, 0.05f);
        {
            // A broken hall: a gable end still standing, a run of wall holed with windows, the sky through them.
            float x = l.W * l.R.R(0.2f, 0.45f), d = 0.12f, b = l.YAt(d);
            float w = l.R.R(28, 36) * s, h = 13 * s;
            l.Vx = x + w * l.R.R(0.3f, 0.7f);
            PlainsBKit.Field(l, Ramps.Grass, Ramps.Soil, 0.6f, 0f, Lay.Rows, freq: 0.6f, fill: 0.6f, wobble: 0.2f, yDark: 0.25f, pDark: 0.1f);
            float o = l.R.R(0, 100), gable = l.R.R(0.05f, 0.25f);
            Func<float, float> top = px =>
            {
                float u = (px - x) / w;
                if (u < 0 || u > 1) return b + 1;
                float g = MathF.Max(0, 1 - MathF.Abs(u - gable) / 0.12f);    // the gable's peak
                return b - h * (0.35f + 0.5f * l.N.Fbm(o + px * 0.2f / l.K, 1, 3) * (1 - g) + 0.75f * g);
            };
            int bays = 5;
            Func<float, float, bool> holes = (px, py) =>
            {
                float u = (px - x) / w, bu = u * bays - MathF.Floor(u * bays);
                float wt = b - h * 0.62f, wb = b - h * 0.18f;
                if (bu < 0.32f || bu > 0.68f || py > wb) return false;
                float cxw = 0.5f, r = 0.18f / bays * w;
                if (py > wt) return true;
                float dx = (bu - cxw) * w / bays, dyy = py - wt;
                return dx * dx + dyy * dyy * 1.2f < r * r;          // the round head of the window
            };
            PlainsBKit.Mass(l, top, b, x + w / 2, w / 2, Ramps.Stone, 0.25f, 0.06f, sil: 0.5f, strata: 0.4f, hole: holes);
            l.Tree(TreeKind.Fig, x + w * l.R.R(0.6f, 1.05f), d + 0.02f, 1.1f, 0.4f);
            l.Notes.Add("a broken hall");
        }
        l.Near("ψ'%\"", 0.25f, 0.7f, 0.3f);
        l.Scatter("▪■", 0.03f, 0.55f, 0.05f, 0.05f, 0.4f, 1f, tag: "fallen stones");
        PlainsBKit.Accent(l, "*•", 8, 0.3f, 1f);
    }
}

public sealed class BadlandsArt : LandArt
{
    protected override void Compose(Land l)
    {
        float s = l.K / 0.75f;
        l.Heavens(l.R.R(0.36f, 0.42f), 0.15f);
        l.Relief(ReliefKind.Mesas, 5, 0.1f);
        float bx = l.W * l.R.R(0.15f, 0.85f);
        PlainsBKit.Mass(l, Butte(l, bx, l.Horizon + 0.4f, l.R.R(5, 7) * s, l.R.R(5, 7) * s), l.Horizon + 0.4f, bx, 6 * s, Sky.StrataRamp, 0.45f, 0.06f, sil: 0.3f, bands: 0.5f);
        {
            // Gullies cut the ground into ribs that run to the butte: lit ochre crests, black runnels.
            l.Vx = bx;
            PlainsBKit.Field(l, Sky.StrataRamp, Ramps.Soil, 0.6f, 0.05f, Lay.Rows, freq: 0.45f, fill: 0.5f, wind: 0.4f, wobble: 0.6f, yDark: 0.3f, pDark: 0.15f, bright: 1.2f);
        }
        // Hoodoos crowd the near ground, capped with harder stone.
        var spots = Enumerable.Range(0, l.R.I(4, 7)).Select(_ => (x: l.R.R(0, l.W), d: l.R.R(0.2f, 0.75f))).OrderBy(t => t.d).ToList();
        foreach (var (x, d) in spots) PlainsBKit.Hoodoo(l, x, l.YAt(d), l.Scale(d) * l.R.R(7, 11), l.Scale(d) * l.R.R(1.2f, 1.8f));
        float hx = l.W * (l.R.Chance(0.5f) ? l.R.R(0.05f, 0.25f) : l.R.R(0.75f, 0.95f));
        PlainsBKit.Hoodoo(l, hx, l.H + 1, 22 * s, 3.2f * s);
        l.Near(".,:'", 0.25f, 0.6f, 0.5f);
        PlainsBKit.Accent(l, "*•", 5, 0.4f, 1f);
        l.Notes.Add("hoodoos");
    }

    public static Func<float, float> Butte(Land l, float x, float b, float hw, float h)
    {
        float o = l.R.R(0, 100);
        return px =>
        {
            float u = MathF.Abs(px - x) / hw;
            if (u > 1.6f) return b + 1;
            float wall = u < 1 ? 1 : MathF.Max(0, 1 - (u - 1) / 0.6f) * 0.3f;  // the talus skirt
            return b - h * wall * (0.95f + 0.08f * l.N.Fbm(o + px * 0.3f, 1, 2));
        };
    }
}

public sealed class TablelandArt : LandArt
{
    protected override void Compose(Land l)
    {
        float s = l.K / 0.75f;
        l.Heavens(l.R.R(0.42f, 0.48f), 0.25f);
        l.Relief(ReliefKind.Mesas, 3, 0.05f);
        // The table itself, long and flat, its scarp running out of the picture on one side.
        float b = l.Horizon + 0.4f, h = l.R.R(7, 9) * s, o = l.R.R(0, 100);
        bool left = l.R.Chance(0.5f);
        float end = l.W * l.R.R(0.2f, 0.45f) * (left ? 1 : -1) + (left ? 0 : l.W);
        Func<float, float> top = px =>
        {
            float u = left ? end - px : px - end;     // >0 under the table
            if (u < -h * 1.2f) return b + 1;
            float wall = u > 0 ? 1 : MathF.Max(0, 1 + u / (h * 1.2f)) * 0.35f;
            return b - h * wall * (0.97f + 0.05f * l.N.Fbm(o + px * 0.2f, 1, 2));
        };
        PlainsBKit.Mass(l, top, b, left ? end - l.W * 0.3f : end + l.W * 0.3f, l.W * 0.4f, Sky.StrataRamp, 0.45f, 0.06f, sil: 0.3f, bands: 0.45f);
        l.Vx = left ? end + l.R.R(2, 8) * s : end - l.R.R(2, 8) * s;
        PlainsBKit.Field(l, Ramps.Grass, Ramps.Soil, 0.85f, 0f, Lay.Rows, freq: 0.55f, fill: 0.55f, wobble: 0.25f, yDark: 0.4f);
        l.Track(l.Vx, l.Vx + l.R.R(-0.35f, 0.35f) * l.W, 0.3f, 4.5f, GroundKind.Dust, 2f);
        l.Trees(TreeKind.Shrub, 4, 0.3f, 0.9f);
        l.Near("ψ\"'ʷ", 0.3f, 0.75f, 0.85f);
        PlainsBKit.Accent(l, "*•", 6, 0.4f, 1f);
    }
}

public sealed class MesaArt : LandArt
{
    protected override void Compose(Land l)
    {
        bool one = l.R.Chance(0.5f);    // one mesa near and tall, or a file of them to the vanishing point
        float s = l.K / 0.75f;
        l.Heavens(l.R.R(0.4f, 0.46f), 0.2f);
        l.Relief(ReliefKind.Mesas, 4, 0.05f);
        if (one)
        {
            // One mesa near and tall, sheer sides banded red and pale, its talus skirt at our feet.
            float x = l.W * l.R.R(0.3f, 0.7f), b = l.YAt(0.1f), hw = l.R.R(11, 15) * s, h = l.R.R(15, 19) * s;
            l.Vx = x + l.R.R(-0.3f, 0.3f) * hw;
            PlainsBKit.Field(l, Ramps.Sand, Ramps.Soil, 0.7f, 0.03f, Lay.Rows, freq: 0.5f, fill: 0.5f, wobble: 0.3f, yDark: 0.4f, pDark: 0.08f, bright: 1.2f);
            PlainsBKit.Mass(l, BadlandsArt.Butte(l, x, b, hw, h), b, x, hw, Sky.StrataRamp, 0.5f, 0.06f, sil: 0.2f, bands: 0.4f);
        }
        else
        {
            // Mesas in a file to the vanishing point, the nearest the tallest.
            l.Vx = l.W * l.R.R(0.35f, 0.65f);
            PlainsBKit.Field(l, Ramps.Sand, Ramps.Soil, 0.7f, 0.03f, Lay.Rows, freq: 0.5f, fill: 0.5f, wobble: 0.3f, yDark: 0.4f, pDark: 0.08f, bright: 1.2f);
            float side = l.R.Chance(0.5f) ? -1 : 1;
            PlainsBKit.Along(l, side, 4, (x, by, t) =>
            {
                float hw = (3 + 8 * t) * s, h = (3 + 13 * t) * s;
                PlainsBKit.Mass(l, BadlandsArt.Butte(l, x, by, hw, h), by, x, hw, Sky.StrataRamp, 0.5f, 0.06f, sil: 0.25f, bands: 0.45f);
            }, spread: 0.7f, ratio: 0.45f, start: 0.7f);
            l.Track(l.Vx, l.Vx - side * l.R.R(0.1f, 0.3f) * l.W, 0.3f, 4f, GroundKind.Dust, 2f);
            l.Notes.Add("mesas in a file");
        }
        l.Trees(TreeKind.Krumm, 3, 0.5f, 1f, 1.1f);
        l.Near(".,:'", 0.25f, 0.6f, 0.6f);
        PlainsBKit.Accent(l, "*•", 5, 0.4f, 1f);
    }
}

public sealed class RimArt : LandArt
{
    protected override void Compose(Land l)
    {
        float s = l.K / 0.75f, o = l.R.R(0, 100);
        l.Heavens(l.R.R(0.24f, 0.3f), 0.2f);
        l.Relief(ReliefKind.Mesas, 3, 0f);
        // The canyon's far wall: one great cliff across the view, banded pale and dark, its rim gold.
        float wallTop = l.Horizon + 1.5f * s, wallFoot = l.H * l.R.R(0.7f, 0.76f);
        Func<float, float> top = px => wallTop - (1.5f + 3 * l.N.Fbm(o + px * 0.05f / l.K, 1, 3)) * s * (1 - 0.8f * MathF.Max(0, l.N.Fbm(o + px * 0.025f / l.K, 4, 2) - 0.55f) * 3);
        PlainsBKit.Mass(l, top, wallFoot, l.W * (l.Sun.x > l.W / 2 ? 0.2f : 0.8f), l.W * 0.6f, Sky.StrataRamp, 0.5f, 0.06f, sil: 0f, bands: 0.42f);
        // Its foot lost in the shadow of the depth: a void with a breath of haze in it.
        float shadow = 9 * s;
        l.C.Paint((float px, float py, ref Px p) =>
        {
            float k = MathF.Pow(Math.Clamp((py - (wallFoot - shadow)) / shadow, 0, 1), 0.8f) * (0.85f + 0.15f * l.N.Fbm(o + px * 0.1f, py * 0.3f, 2));
            p.L += (0.04f - p.L) * k; p.Y *= 1 - k * 0.8f; p.P = MathF.Max(p.P, (l.Li.Dark ? 0.5f : 0.3f) * k);
        }, 0, wallFoot - shadow, l.W, wallFoot + 0.5f);
        l.Mist(0.2f, wallFoot - shadow * 0.6f);
        // The lip we stand on: rock plates in shadow, the edge a hard gold line against the void.
        float lip = wallFoot - 2.5f * s;
        float nx = l.W * l.R.R(0.3f, 0.7f);
        Func<float, float> edge = px => lip + (l.N.Fbm(o + 7 + px * 0.08f / l.K, 3, 3) - 0.5f) * 4 * s;
        l.Vx = nx;
        float hz = l.Horizon;
        l.Horizon = lip - 6 * s;
        PlainsBKit.Field(l, Ramps.Rock, Ramps.Rock, 0.4f, 0.05f, Lay.Cells, freq: 0.9f, fill: 0.65f, wind: 0.3f, where: (px, py) => py > edge(px), yDark: 0.1f, pDark: 0.15f, darkL: 0.5f, bright: 0.75f);
        l.Horizon = hz;
        byte m = l.C.Mat("lip", Ramps.Rock, Edge.Contour, 9);
        l.C.Paint((float px, float py, ref Px p) =>
        {
            float e = edge(px);
            if (py < e || py > e + 0.7f) return;
            p.M = m; p.L = 0.75f * l.Li.K + 0.05f; (p.Y, p.P) = l.Li.Tint(0.85f, 0.05f);
        }, 0, lip - 6 * s, l.W, l.H);
        // A twisted pine clinging to the edge.
        float tx = l.W * (l.R.Chance(0.5f) ? l.R.R(0.08f, 0.25f) : l.R.R(0.75f, 0.92f));
        l.Tree(TreeKind.Krumm, tx, l.DepthAt(edge(tx) + 1), 2.2f, 0.6f);
        l.Near(".:;'", 0.15f, 0.5f, 0.3f);
        PlainsBKit.Accent(l, "*•", 4, 0.85f, 1f);
    }
}

public sealed class YardangArt : LandArt
{
    protected override void Compose(Land l)
    {
        int v = l.R.Chance(0.5f) ? 1 : 2;    // ranks of ridges, or a few great ones close
        float s = l.K / 0.75f;
        l.Heavens(l.R.R(0.38f, 0.44f), 0.12f);
        l.Relief(ReliefKind.Dunes, 2, 0.05f);
        // Sand rippled in bands across the view, the corridors the wind scoured between the ridges.
        PlainsBKit.Field(l, Ramps.Sand, Ramps.Sand, 0.65f, 0f, Lay.Ridges, freq: 0.9f, fill: 0.55f, wind: 1f, wobble: 1f, yDark: 0.35f, bright: 1f, darkL: 0.75f);
        // Wind-carved ridges in ranks, all lying the one way, blunt heads to the wind and long tails behind.
        bool toRight = l.R.Chance(0.5f);
        int ranks = v == 1 ? 6 : 3;
        for (int i = 0; i < ranks; i++)
        {
            float d = v == 1 ? 0.04f + MathF.Pow(i / (ranks - 1f), 1.4f) * 0.8f : 0.1f + i * 0.35f;
            int per = v == 1 ? (i < 3 ? 3 : 2) : 1;
            for (int j = 0; j < per; j++)
            {
                float x = l.W * ((j + l.R.R(0.1f, 0.6f)) / per) + (toRight ? -1 : 1) * 4 * s;
                Hull(l, x, d + l.R.R(0, 0.04f), (v == 1 ? 15 : 26) * s * l.R.R(0.8f, 1.2f), (v == 1 ? 5.5f : 9f) * s * l.R.R(0.8f, 1.2f), toRight);
            }
        }
        l.Near("~'.,", 0.2f, 0.6f, 0.5f);
        PlainsBKit.Accent(l, "*•", 4, 0.4f, 1f);
        l.Notes.Add(v == 1 ? "ranks of ridges" : "great ridges");
    }

    /// <summary>One yardang seen side on at depth d: a blunt, steep head, a crest running back and down to a
    /// long tail, banded, its top lit and its flank in shadow, a band of shadow on the sand at its foot.</summary>
    static void Hull(Land l, float x, float d, float len, float h, bool toRight)
    {
        float sc = l.Scale(d) / l.K, L = len * sc, Hh = h * sc, b = l.YAt(d);
        float o = l.R.R(0, 100);
        Func<float, float> top = px =>
        {
            float u = (px - x) / L * (toRight ? 1 : -1);    // 0 at the head, 1 at the tail
            if (u < 0 || u > 1) return b + 1;
            float prof = MathF.Sqrt(MathF.Min(1, u * 7)) * (1 - u) * (1 - u * 0.2f);
            return b - Hh * prof * (0.95f + 0.1f * l.N.Fbm(o + px * 0.3f, 1, 2));
        };
        float cx = x + (toRight ? 1 : -1) * L * 0.35f;
        PlainsBKit.Mass(l, top, b, cx, L * 0.5f, Sky.StrataRamp, 0.5f, 0.05f, sil: 0f, bands: 0.55f, z: 6 + (int)(d * 4), bright: 1.35f);
    }
}

public sealed class LickArt : LandArt
{
    protected override void Compose(Land l)
    {
        float s = l.K / 0.75f;
        l.Heavens(l.R.R(0.38f, 0.44f), 0.35f);
        l.Relief(ReliefKind.Hills, 3, 0.05f);
        l.Hedge(l.R.R(4, 6));
        // A bare scar of salt-crusted earth in the grass, trampled, the beasts' paths all running to it.
        float x = l.W * l.R.R(0.35f, 0.65f), dc = 0.4f;
        l.Vx = x;
        PlainsBKit.Field(l, Ramps.Grass, Ramps.Peat, 0.6f, 0f, Lay.Rows, freq: 0.7f, fill: 0.6f, wobble: 0.3f, yDark: 0.2f, pDark: 0.15f);
        var scar = l.Pond(x, dc, 26, 0.45f);
        var crust = l.Pond(x + l.R.R(-3, 3), dc - 0.02f, 19, 0.6f);
        PlainsBKit.Field(l, Ramps.Soil, Ramps.Mud, 0.35f, 0.05f, Lay.Rows, freq: 1.4f, fill: 0.4f, wind: 0, where: scar, yDark: 0.25f, pDark: 0.2f);
        PlainsBKit.Field(l, Ramps.Salt, Ramps.Salt, 0.15f, 0.1f, Lay.Cells, freq: 1.2f, fill: 0.75f, wind: 0, where: crust, bright: 1.7f, yDark: 0.05f, pDark: 0.2f, darkL: 1.3f);
        // The paths: worn lines of bare earth from our feet to the scar.
        for (int i = 0; i < 3; i++)
            l.Ground(GroundKind.Mud, null, l.River(x + l.R.R(-4, 4), x + l.R.R(-0.6f, 0.6f) * l.W, 0.2f, 1.6f, 4f), 0.9f);
        // The beasts at it, dark against the salt.
        int n = l.R.I(2, 5);
        var r = l.R;
        for (int i = 0; i < n; i++)
        {
            float d = dc + r.R(-0.05f, 0.04f), bx = x + r.R(-12, 12) * s;
            l.Sprite(bx, d, Kit.Deer, 0.08f, 0.1f, 0.1f, halo: false);   // dark against the salt
        }
        l.Near("ψʷ\"'", 0.3f, 0.7f, 0.5f);
        PlainsBKit.Accent(l, "*•", 8, 0.3f, 1f);
        l.Notes.Add("a salt lick");
    }
}

public sealed class WallowArt : LandArt
{
    protected override void Compose(Land l)
    {
        float s = l.K / 0.75f;
        l.Heavens(l.R.R(0.36f, 0.42f), 0.35f);
        l.Relief(ReliefKind.Hills, 3, 0.05f);
        l.Hedge(l.R.R(3, 5));
        float x = l.W * l.R.R(0.35f, 0.65f);
        l.Vx = x;
        PlainsBKit.Field(l, Ramps.Grass, Ramps.Peat, 0.6f, 0f, Lay.Rows, freq: 0.7f, fill: 0.6f, wobble: 0.3f, yDark: 0.2f, pDark: 0.15f);
        // A ring of churned mud, ridged by trotters and rolling bodies, the pool in it holding the sky.
        float dc = 0.6f;
        var mud = l.Pond(x, dc, 34, 0.4f);
        PlainsBKit.Field(l, Ramps.Mud, Ramps.Mud, 0.35f, 0.2f, Lay.Ridges, freq: 2.2f, fill: 0.45f, wind: 0, where: mud, yDark: 0.2f, pDark: 0.25f, wobble: 2.5f, bright: 0.7f, darkL: 0.7f);
        float pd = dc - 0.03f;
        var pool = l.Pond(x + l.R.R(-4, 4), pd, 18, 0.5f);
        PlainsBKit.Mirror(l, pool, 1.3f, l.YAt(pd) - 18 * l.K * (0.12f + 0.35f * pd) + 0.5f, 0.5f);
        if (l.R.Chance(0.6f))
        {
            var r = l.R;
            int n = r.I(2, 4);
            for (int i = 0; i < n; i++) l.Sprite(x + r.R(-9, 9) * s, pd + r.R(-0.03f, 0.03f), Kit.Pig, 0.06f, 0.1f, 0.1f, halo: false);   // black against the bright water
            l.Notes.Add("boar in it");
        }
        else l.Tree(TreeKind.Dead, x + l.R.R(-16, 16) * s, dc - 0.12f, 1.2f, 0.3f);
        l.Near("ψʷ\"'", 0.3f, 0.7f, 0.5f);
        PlainsBKit.Accent(l, "*•", 8, 0.3f, 1f);
    }
}

public sealed class OutwashArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.36f, 0.42f), 0.3f);
        l.Relief(ReliefKind.Peaks, 9, 0f, snow: true);
        float vx = l.W * l.R.R(0.35f, 0.65f);
        l.Vx = vx;
        // The glacier's snout on the horizon, white, the river coming out from under it.
        l.Relief(ReliefKind.IceWall, 3.5f, 0.2f, x0: vx - l.W * l.R.R(0.2f, 0.35f), x1: vx + l.W * l.R.R(0.2f, 0.35f));
        // The braided river: threads of water splitting and joining across the gravel, all running at us.
        PlainsBKit.Field(l, Ramps.Gravel, Ramps.Gravel, 0.3f, 0.05f, Lay.Rows, freq: 0.5f, fill: 0.6f, wind: 0.5f, wobble: 0.4f, yDark: 0.1f, pDark: 0.15f);
        float o = l.R.R(0, 100);
        var N = l.N;
        Func<float, float, bool> threads = (px, py) =>
        {
            float dy = py - l.Horizon;
            if (dy < 0.4f) return false;
            float u = (px - vx) / dy * 1.6f + N.Fbm(o + px * 0.04f, py * 0.12f, 3) * 2.2f;
            float f = u - MathF.Floor(u);
            return f < 0.16f + 0.08f * N.Fbm(o + 3 + px * 0.1f, py * 0.3f, 2) && MathF.Abs(px - vx) < dy * 3.2f;
        };
        PlainsBKit.Mirror(l, threads, 1.15f);
        l.Near("oO°.", 0.3f, 0.7f, 0.15f, 0.1f);
        PlainsBKit.Accent(l, "*•", 6, 0.4f, 1f);
        l.Notes.Add("braided channels");
    }
}

public sealed class MoraineArt : LandArt
{
    protected override void Compose(Land l)
    {
        float s = l.K / 0.75f;
        l.Heavens(l.R.R(0.34f, 0.4f), 0.3f);
        l.Relief(ReliefKind.Peaks, 7, 0f, snow: true);
        l.Relief(ReliefKind.IceWall, 4, 0.2f);
        float o = l.R.R(0, 100);
        {
            // The heaped ridge of rubble the ice pushed before it, across the whole view, boulders on its back.
            PlainsBKit.Field(l, Ramps.Gravel, Ramps.Moss, 0.35f, 0.05f, Lay.Cells, freq: 0.9f, fill: 0.6f, wind: 0.5f, yDark: 0.15f, pDark: 0.2f);
            float b = l.YAt(0.28f), h = l.R.R(6, 8) * s;
            Func<float, float> top = px => b - h * (0.55f + 0.55f * l.N.Fbm(o + px * 0.06f / l.K, 1, 3)) - 1.2f * s * MathF.Max(0, l.N.Value(o + px * 0.5f / l.K, 3) - 0.6f) * 4;
            Func<float, float> smooth = px => b - h * (0.55f + 0.55f * l.N.Fbm(o + px * 0.06f / l.K, 1, 3));
            PlainsBKit.Mass(l, top, b, l.W / 2, l.W / 2, Ramps.Gravel, 0.35f, 0.05f, sil: 0.15f, bright: 1.2f, shade: smooth);
            l.Boulders(5, 0.32f, 1f, 1.3f);
        }
        l.Near("oO°.", 0.3f, 0.7f, 0.15f, 0.1f);
        PlainsBKit.Accent(l, "*•", 6, 0.4f, 1f);
    }
}

public sealed class RunoutArt : LandArt
{
    protected override void Compose(Land l)
    {
        float s = l.K / 0.75f;
        l.Heavens(l.R.R(0.2f, 0.26f), 0.3f);
        // The mountain the slide came down, its track a white swath through the dark forest on its flank.
        float tx = l.W * l.R.R(0.35f, 0.65f), o = l.R.R(0, 100);
        float foot = l.H * 0.58f;
        Func<float, float> ridge = px => l.Horizon - (6 + 8 * MathF.Max(0, 1 - MathF.Abs(px - tx) / (l.W * 0.6f))) * s + (l.N.Fbm(o + px * 0.08f, 1, 3) - 0.5f) * 3 * s;
        Func<float, float, float> trackHalf = (px, py) => (1.2f + 8f * Math.Clamp((py - l.Horizon + 6 * s) / (foot - l.Horizon + 6 * s), 0, 1.4f)) * s;
        Func<float, float> trackX = py => tx + MathF.Sin(py * 0.15f / l.K + o) * 2.5f * s;
        byte snow = l.C.Mat("slope snow", Ramps.Snow, Edge.Contour, 3, bg: 1.4f);
        byte forest = l.C.Mat("slope forest", Ramps.Needles, Edge.Contour, 4, bg: 1.1f);
        float lx = l.Sun.x > tx ? 1 : -1;
        l.C.Paint((float px, float py, ref Px p) =>
        {
            float top = ridge(px);
            if (py < top || py > foot) return;
            bool inTrack = MathF.Abs(px - trackX(py)) < trackHalf(px, py);
            float vv = (py - top) / MathF.Max(1, foot - top);
            if (inTrack || vv < 0.18f + 0.1f * l.N.Fbm(o + px * 0.2f, 2, 2))
            {
                float face = Math.Clamp(0.6f + 0.35f * lx * (px - tx) / l.W * 2, 0, 1);
                float streak = 0.8f + 0.25f * MathF.Sin((px - trackX(py)) * 1.3f / s);
                p.M = snow; p.L = (0.45f + 0.5f * face) * (inTrack ? streak : 1) * (0.85f + 0.2f * l.N.Fbm(px * 0.5f, py * 0.5f, 2)) * l.Li.K + 0.05f;
                (p.Y, p.P) = l.Li.Tint(0.25f * face, 0.18f);
            }
            else
            {
                p.M = forest; p.L = (0.14f + 0.3f * l.N.Fbm(o + px * 0.9f, py * 1.4f, 2)) * l.Li.K + 0.03f;
                (p.Y, p.P) = l.Li.Tint(0.05f, l.Li.Dark ? 0.5f : 0.2f);
            }
        }, 0, l.Horizon - 16 * s, l.W, foot + 0.5f);
        // The debris fan at our feet: blocks of packed snow, broken trunks thrown among them.
        float hz = l.Horizon;
        l.Horizon = foot;
        l.Vx = tx;
        PlainsBKit.Field(l, Ramps.Snow, Ramps.Ice, 0.25f, 0.15f, Lay.Cells, freq: 0.9f, fill: 0.7f, wind: 0.3f, yDark: 0.05f, pDark: 0.3f, bright: 1.6f, darkL: 0.8f);
        var r = l.R;
        for (int i = 0; i < 7; i++)
        {
            float d = r.R(0.15f, 1f), x = r.R(0, l.W), y = l.YAt(d), len = l.Scale(d) * r.R(4, 8), a = r.R(-0.5f, 0.5f);
            byte m = l.C.Mat($"trunk{l.C.Mats.Count}", Ramps.Bark, Edge.Contour, 9);
            l.C.Line(m, x - len * MathF.Cos(a), y - len * MathF.Sin(a) * 0.4f, x + len * MathF.Cos(a), y + len * MathF.Sin(a) * 0.4f, MathF.Max(0.5f, l.Scale(d) * 0.9f), 0.12f * l.Li.K + 0.03f, 0.1f, 0.2f);
        }
        l.Horizon = hz;
        l.Near("▪■o.", 0.2f, 0.85f, 0.05f, 0.2f);
        PlainsBKit.Accent(l, "*•", 4, 0.6f, 1f);
        l.Notes.Add("the slide's track");
    }
}
