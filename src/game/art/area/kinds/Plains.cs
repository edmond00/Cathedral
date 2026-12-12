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
