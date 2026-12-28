#nullable disable
namespace Cathedral.Game.AreaArt;

// Mountains and broken ground: tops, ridges, walls, gullies and the shelters among them.
// Drawn on the crop field's lessons with the family's own kit (HeightsKit): rock lit gold on one
// face and dark on the other, ledges and strata laid in perspective to the vanishing point, a dark
// mass against the sky, a near band of stones, a line of cairns or a stream to lead the eye.

public sealed class SummitArt : LandArt
{
    protected override void Compose(Land l)
    {
        if (l.R.Chance(0.5f))
        {
            // The last of the summit cone, ledge over ledge, running up to the cairn against the sky.
            l.Heavens(l.R.R(0.56f, 0.62f), 0.25f);
            l.Relief(ReliefKind.Peaks, 5, 0f, snow: true);
            l.Relief(ReliefKind.Mountains, 3, 0.2f, snow: true);
            l.Mist(0.45f, l.Horizon - 2);
            float cx = l.W * l.R.R(0.4f, 0.6f), crest = l.H * l.R.R(0.28f, 0.34f), o = l.R.R(0, 100);
            float half = l.W * 0.7f;
            Func<float, float> top = x => crest + MathF.Pow(MathF.Abs(x - cx) / half, 1.3f) * (l.H - crest) * 1.1f + (l.N.Fbm(o + x * 0.25f, 1, 3) - 0.5f) * 2f * l.K;
            l.Horizon = crest; l.Vx = cx;
            HeightsKit.Slope(l, HeightsKit.Lay.Ledges, Ramps.Rock, Ramps.Dark, 0.85f, 1.4f, (x, y) => y > top(x), crest - 1);
            l.Cairn(cx, 0.0f, 1.4f);
            HeightsKit.CairnLine(l, l.R.Chance(0.5f) ? -0.6f : 0.6f, 6, 0.7f, 0.9f);
            HeightsKit.Rubble(l, 0.3f, 2);
            HeightsKit.Gentians(l, 5, 0.4f, 1f, (x, y) => y > top(x));
            l.Birds(2, 0.4f, 0.8f);
            l.Notes.Add("a cairn on the top");
        }
        else
        {
            // Above a sea of cloud: the crown dark against the white, peaks standing out of it.
            l.Heavens(l.R.R(0.4f, 0.46f), 0.15f);
            float p1 = l.W * l.R.R(0.15f, 0.85f);
            HeightsKit.Peak(l, p1, l.H * l.R.R(0.3f, 0.38f), l.W * l.R.R(0.22f, 0.3f), l.Horizon + 2, 0.5f, 0.25f);
            HeightsKit.Peak(l, l.W - p1 + l.R.R(-6, 6), l.H * l.R.R(0.15f, 0.2f), l.W * l.R.R(0.14f, 0.2f), l.Horizon + 2, 0.4f, 0.1f);
            HeightsKit.CloudSea(l);
            float cx = l.W * l.R.R(0.3f, 0.7f), crown = l.H * 0.72f, o = l.R.R(0, 100);
            l.Vx = cx;
            Func<float, float> top = x => crown + MathF.Pow((x - cx) / (l.W * 0.45f), 2) * l.H * 0.4f + (l.N.Fbm(o + x * 0.2f, 1, 3) - 0.5f) * 2f * l.K;
            l.Horizon = crown;
            HeightsKit.Slope(l, HeightsKit.Lay.Blocks, Ramps.Rock, Ramps.Dark, 0.85f, 1.8f, (x, y) => y > top(x), crown - 1, 0.9f);
            l.Cairn(cx + l.R.R(-3, 3), 0.02f, 3f);
            HeightsKit.Rubble(l, 0.3f, 2);
            l.Notes.Add("a cairn on the top");
            l.Notes.Add("above the clouds");
        }
    }
}

public sealed class FalseSummitArt : LandArt
{
    protected override void Compose(Land l)
    {
        // The crest just ahead that looked like the top, and the real top standing far above it.
        l.Heavens(l.R.R(0.42f, 0.48f), 0.3f);
        float px = l.W * l.R.R(0.25f, 0.75f);
        HeightsKit.Peak(l, px, l.H * l.R.R(0.36f, 0.42f), l.W * l.R.R(0.3f, 0.38f), l.Horizon + 1, 0.45f, 0.15f, 1.3f);
        l.Mist(0.4f, l.Horizon - 3);
        float cx = l.W * l.R.R(0.3f, 0.7f), crest = l.H * l.R.R(0.5f, 0.56f), o = l.R.R(0, 100);
        Func<float, float> top = x => crest + MathF.Pow(MathF.Abs(x - cx) / (l.W * 0.8f), 1.6f) * (l.H - crest) * 1.3f + (l.N.Fbm(o + x * 0.25f, 1, 3) - 0.5f) * 1.5f * l.K;
        l.Horizon = crest; l.Vx = cx;
        HeightsKit.Slope(l, l.R.Chance(0.5f) ? HeightsKit.Lay.Scree : HeightsKit.Lay.Ledges, Ramps.Gravel, Ramps.Dark, 0.8f, 1.3f, (x, y) => y > top(x), crest - 1);
        HeightsKit.CairnLine(l, l.R.Chance(0.5f) ? -0.5f : 0.5f, 7, 0.6f, 0.9f);
        HeightsKit.Rubble(l, 0.3f, 2);
        HeightsKit.Gentians(l, 4, 0.5f, 1f, (x, y) => y > top(x));
        l.Notes.Add("the real top beyond");
    }
}

public sealed class RidgeArt : LandArt
{
    protected override void Compose(Land l)
    {
        // The crest running away from the viewer to a peak, one flank lit, the other falling into shade,
        // the valleys far below on either hand.
        l.Heavens(l.R.R(0.32f, 0.38f), 0.3f);
        l.Vx = l.W * l.R.R(0.4f, 0.6f);
        l.Relief(ReliefKind.Mountains, 4, 0f, snow: true);
        HeightsKit.Peak(l, l.Vx + l.R.R(-3, 3), l.H * l.R.R(0.2f, 0.26f), l.W * l.R.R(0.2f, 0.26f), l.Horizon + 1, 0.4f, 0.4f);
        l.Ground(GroundKind.Meadow, null, null, 0.5f);
        l.Mist(0.75f, l.Horizon - 1);
        float o = l.R.R(0, 100);
        bool sunLeft = HeightsKit.SunLeft(l);
        Func<float, float> crest = y => l.Vx + (l.N.Fbm(o + y * 0.15f, 2, 2) - 0.5f) * 0.25f * (y - l.Horizon);
        Func<float, float, bool> onRidge = (x, y) => MathF.Abs(x - crest(y)) < 0.5f + (y - l.Horizon) * 0.8f * (1 + 0.25f * (l.N.Fbm(o + x * 0.1f, y * 0.1f, 2) - 0.5f));
        Func<float, float, bool> litFlank = (x, y) => onRidge(x, y) && (sunLeft ? x < crest(y) : x > crest(y));
        Func<float, float, bool> darkFlank = (x, y) => onRidge(x, y) && !litFlank(x, y);
        HeightsKit.Slope(l, HeightsKit.Lay.Runnels, Ramps.Rock, Ramps.Dark, 0.85f, 1.2f, litFlank);
        HeightsKit.Slope(l, HeightsKit.Lay.Blocks, Ramps.Rock, Ramps.Rock, 0.4f, 1.4f, darkFlank, bright: 0.5f, shadeP: 0.45f, darkL: 1.8f);
        HeightsKit.CairnLine(l, 0, 6, 0, 1f);
        HeightsKit.Rubble(l, 0.3f, 2, onRidge);
        HeightsKit.Gentians(l, 5, 0.5f, 1f, litFlank);
        l.Birds(2, 0.5f, 0.85f);
    }
}

public sealed class ColArt : LandArt
{
    protected override void Compose(Land l)
    {
        // Two shoulders of mountain and the saddle between, the far side's peaks through it, the way
        // up to it marked.
        l.Heavens(l.R.R(0.4f, 0.46f), 0.3f);
        float mid = l.W * l.R.R(0.42f, 0.58f);
        l.Vx = mid;
        l.Relief(ReliefKind.Peaks, 6, 0f, snow: true);
        HeightsKit.Peak(l, mid - l.W * l.R.R(0.32f, 0.42f), l.H * l.R.R(0.38f, 0.46f), l.W * 0.42f, l.Horizon + 3, 0.5f, 0.85f, 1.1f);
        HeightsKit.Peak(l, mid + l.W * l.R.R(0.32f, 0.42f), l.H * l.R.R(0.32f, 0.42f), l.W * 0.42f, l.Horizon + 3, 0.45f, 0.85f, 1.1f);
        bool snow = l.R.Chance(0.5f);
        if (snow)
        {
            HeightsKit.Snow(l);
            HeightsKit.PoleLine(l, l.R.Chance(0.5f) ? -0.5f : 0.5f, 8, 0.6f);
            HeightsKit.Footprints(l, l.R.Chance(0.5f) ? -0.1f : 0.1f);
            l.Notes.Add("snow on the pass");
        }
        else
        {
            HeightsKit.Slope(l, HeightsKit.Lay.Scree, Ramps.Gravel, Ramps.Dark, 0.8f, 1.2f);
            HeightsKit.CairnLine(l, l.R.Chance(0.5f) ? -0.5f : 0.5f, 7, 0.6f, 1.1f);
            HeightsKit.Rubble(l, 0.3f, 2);
            HeightsKit.Gentians(l, 5, 0.4f, 1f);
            l.Notes.Add("cairns to the pass");
        }
        l.Scatter("\\'", 0.03f, 0.7f, 0, 0.3f, 0.2f, 1f, tag: "wind");
    }
}

public sealed class CouloirArt : LandArt
{
    protected override void Compose(Land l)
    {
        // The gully of snow climbing steeply between dark walls, its flutes running up to the notch of
        // sky where the walls draw together.
        l.Heavens(l.R.R(0.2f, 0.24f), 0.2f, bodies: false);
        l.Vx = l.W * l.R.R(0.42f, 0.58f);
        HeightsKit.Snow(l, HeightsKit.Lay.Runnels, 1.4f, null, null, 1.15f);
        var g = HeightsKit.Corridor(l, 0.55f, 2.6f, l.R.R(-0.2f, 0.2f));
        g.Lean = 0.05f; g.Wander = 0.35f; g.Strata = false; g.SunLine = 1.3f; g.Jag = 0.5f;
        g.Paint();
        HeightsKit.Footprints(l, l.R.R(-0.05f, 0.05f), 12, 0.05f);
        l.Scatter("▪·", 0.04f, 0.7f, 0, 0.2f, 0.3f, 1f, g.Floor, "debris");
        HeightsKit.Rubble(l, 0.25f, 2, (x, y) => !g.Floor(x, y));
    }
}

public sealed class ChuteArt : LandArt
{
    protected override void Compose(Land l)
    {
        // A fan of rubble poured out of the chute between its walls, every stone of it running down to
        // the viewer's feet.
        l.Heavens(l.R.R(0.2f, 0.26f), 0.2f);
        l.Vx = l.W * l.R.R(0.42f, 0.58f);
        HeightsKit.Slope(l, HeightsKit.Lay.Scree, Ramps.Gravel, Ramps.Dark, 0.85f, 1.5f);
        var g = HeightsKit.Corridor(l, 0.7f, 3f, l.R.R(-0.2f, 0.2f));
        g.Lean = 0.03f; g.Wander = 0.3f; g.Strata = false; g.SunLine = 0.6f; g.Jag = 0.5f;
        g.Paint();
        float vx = l.Vx, hz = l.Horizon;
        for (int i = 0; i < 5; i++)
        {
            float d = l.R.R(0.35f, 0.95f);
            HeightsKit.Stone(l, vx + l.R.R(-1, 1) * (l.YAt(d) - hz) * 0.5f, d, l.R.R(0.5f, 1f));
        }
        HeightsKit.Rubble(l, 0.4f, 3);
        l.Notes.Add("rubble poured from the chute");
    }
}

public sealed class CragArt : LandArt
{
    protected override void Compose(Land l)
    {
        // One crag of broken rock standing out of the slope, lit on one face and dark on the other,
        // its scree fanning from its foot to the grass.
        l.Heavens(l.R.R(0.34f, 0.4f), 0.35f);
        l.Relief(ReliefKind.Mountains, 4, 0f);
        float x = l.W * l.R.R(0.3f, 0.7f);
        l.Vx = x;
        l.Ground(GroundKind.Grass);
        float foot = l.YAt(0.5f), half = l.W * l.R.R(0.24f, 0.32f);
        HeightsKit.Peak(l, x, foot - l.H * 0.08f, half, foot, 0f, 1f, 0.7f, 0.85f, 2.2f);
        HeightsKit.Slope(l, HeightsKit.Lay.Scree, Ramps.Gravel, Ramps.Dark, 0.75f, 2f,
            (px, py) => py > foot - 1 && MathF.Abs(px - x) < half * (1.1f - 0.6f * l.DepthAt(py) + 0.4f) && py < l.YAt(0.75f) + (l.N.Fbm(px * 0.2f, 3, 2) - 0.5f) * 4, foot - 1);
        for (int i = 0; i < 4; i++) HeightsKit.Stone(l, x + l.R.R(-1, 1) * half, l.R.R(0.55f, 0.75f), l.R.R(0.5f, 0.9f));
        l.Near("ψʷ\",", 0.35f, 0.7f, 0.5f);
        HeightsKit.Gentians(l, 6, 0.7f, 1f);
        l.Birds(2, 0.2f, 0.6f);
    }
}

public sealed class RockArt : LandArt
{
    protected override void Compose(Land l)
    {
        // One great rock alone on the grass, big enough to climb, the path running to it; lichen on
        // its lit shoulder, its shadow long on the grass.
        l.Heavens(l.R.R(0.36f, 0.42f), 0.35f);
        l.Relief(ReliefKind.Hills, 3, 0.1f);
        l.Hedge(l.R.R(1, 2), ReliefKind.Treeline);
        float x = l.W * l.R.R(0.35f, 0.65f);
        l.Vx = x;
        l.Ground(GroundKind.Grass, null, null, 1f, streaks: l.R.Chance(0.4f));
        l.Track(x, x + l.R.R(-8, 8), 0.4f, 8, GroundKind.Dust, 1.5f);
        HeightsKit.Stone(l, x, 0.4f, 4.6f, tall: 1.25f, lichen: 0.5f);
        HeightsKit.Stone(l, x + l.Scale(0.5f) * 10 * (l.R.Chance(0.5f) ? 1 : -1), 0.5f, 1.3f);
        l.Near("ψʷ\"ψ", 0.4f, 0.75f, 0.55f);
        HeightsKit.Gentians(l, 7, 0.55f, 1f);
        l.Birds(2, 0.3f, 0.7f);
    }
}

public sealed class BoulderArt : LandArt
{
    protected override void Compose(Land l)
    {
        // A field of erratics dropped by the ice, standing in rows of their own light and shade into the
        // distance, the near ones bigger than a cart.
        l.Heavens(l.R.R(0.36f, 0.42f), 0.35f);
        l.Relief(ReliefKind.Mountains, 6, 0f, snow: true);
        l.Ground(GroundKind.Grass);
        var spots = new List<(float x, float d, float s)>();
        for (int i = 0; i < 12; i++) spots.Add((l.R.R(-2, l.W + 2), l.R.R(0.08f, 0.9f), l.R.R(1.1f, 2f)));
        foreach (var (x, d, s) in spots.OrderBy(t => t.d)) HeightsKit.Stone(l, x, d, s, lichen: 0.25f);
        l.Near("ψʷ\",", 0.35f, 0.7f, 0.5f);
        HeightsKit.Gentians(l, 5, 0.4f, 1f);
    }
}

public sealed class LedgeArt : LandArt
{
    protected override void Compose(Land l)
    {
        // A shelf along the foot of a cliff that runs away to the vanishing point, the drop on the
        // open side and the country far below it.
        l.Heavens(l.R.R(0.3f, 0.36f), 0.3f);
        l.Vx = l.W * l.R.R(0.4f, 0.6f);
        l.Relief(ReliefKind.Mountains, 5, 0f);
        l.Ground(GroundKind.Meadow, null, null, 0.45f);   // the country far below
        l.Mist(0.45f, l.Horizon - 1);
        bool left = l.R.Chance(0.5f);
        var g = HeightsKit.Corridor(l, 0.9f, 5f);
        if (left) g.TopR = 0; else g.TopL = 0;
        g.SunLeft = !left; g.SunLine = 0.3f;
        // The shelf: from the wall's foot out to its lip, running to the vanishing point.
        float o = l.R.R(0, 100);
        Func<float, float> lip = y => l.Vx + (left ? 1 : -1) * (y - l.Horizon) * (0.45f + 0.1f * l.N.Fbm(o + y * 0.3f, 1, 2));
        Func<float, float, bool> shelf = (x, y) => y > l.Horizon && (left ? x < lip(y) : x > lip(y));
        HeightsKit.Slope(l, HeightsKit.Lay.Ledges, Ramps.Rock, Ramps.Dark, 0.8f, 1.6f, shelf);
        g.Paint();
        HeightsKit.Rubble(l, 0.35f, 2, shelf);
        HeightsKit.Gentians(l, 4, 0.5f, 1f, shelf);
        l.Birds(3, 0.4f, 0.8f);
    }
}

public sealed class ScreeArt : LandArt
{
    protected override void Compose(Land l)
    {
        // A slope of loose stones filling the view in runnels that climb to the crags it fell from,
        // a path traversing it.
        l.Heavens(l.R.R(0.2f, 0.26f), 0.3f);
        l.Vx = l.W * l.R.R(0.3f, 0.7f);
        HeightsKit.Peak(l, l.W * l.R.R(0.2f, 0.8f), l.Horizon * 0.8f, l.W * 0.55f, l.Horizon + 2, 0f, 0.9f, 0.9f, 0.8f, 2.2f);
        HeightsKit.Slope(l, HeightsKit.Lay.Scree, Ramps.Gravel, Ramps.Dark, 0.85f, 1.2f);
        float a = l.R.R(-0.25f, 0.25f), y0 = l.YAt(l.R.R(0.35f, 0.55f));
        byte path = l.C.Mat("scree path", Ramps.Sand, Edge.None, 5, bg: 1.3f);
        var (py, pp) = HeightsKit.Lit(l, 0.6f);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float c = y0 + (x - l.W / 2f) * a;
            float w = 0.4f + 0.8f * l.DepthAt(c);
            if (MathF.Abs(y - c) > w) return;
            p.M = path; p.L = (0.55f + 0.2f * l.N.Fbm(x, y, 2)) * (0.3f + 0.7f * l.Li.K); p.Y = py; p.P = pp;
        }, 0, y0 - l.W * 0.3f - 2, l.W, y0 + l.W * 0.3f + 2);
        for (int i = 0; i < 3; i++) HeightsKit.Stone(l, l.R.R(0, l.W), l.R.R(0.4f, 0.9f), l.R.R(0.5f, 1f));
        HeightsKit.Rubble(l, 0.45f, 3);
        l.Notes.Add("a path across the scree");
    }
}

public sealed class GullyArt : LandArt
{
    protected override void Compose(Land l)
    {
        // A stream falling between broken walls to where the gully turns, boulders in its bed.
        l.Heavens(l.R.R(0.3f, 0.36f), 0.3f);
        l.Vx = l.W * l.R.R(0.4f, 0.6f);
        l.Ground(GroundKind.Gravel, null, null, 0.7f);
        l.Water(l.River(l.Vx, l.Vx + l.R.R(-6, 6), 1f, 14, 3), 0.4f);
        var g = HeightsKit.Corridor(l, 0.8f, 2.6f, l.R.R(-0.3f, 0.3f));
        g.ZEnd = g.F * l.R.R(0.35f, 0.5f); g.TopEnd = 2f; g.Strata = false; g.Jag = 0.6f; g.Wander = 0.4f; g.SunLine = 0.4f;
        g.Paint();
        for (int i = 0; i < 5; i++)
        {
            float d = l.R.R(0.3f, 0.95f), y = l.YAt(d);
            HeightsKit.Stone(l, l.R.R(g.FootL(y), g.FootR(y)), d, l.R.R(0.4f, 0.9f));
        }
        HeightsKit.Rubble(l, 0.3f, 2, (x, y) => MathF.Abs(x - l.Vx) > 6);
    }
}

public sealed class GorgeArt : LandArt
{
    protected override void Compose(Land l)
    {
        // The river runs away between two walls of bedded rock, every stratum and the line where the
        // sun stops on the walls running to the one point, to where the gorge opens on far peaks.
        l.Heavens(l.R.R(0.4f, 0.46f), 0.25f);
        l.Vx = l.W * l.R.R(0.4f, 0.6f);
        l.Relief(ReliefKind.Peaks, 8, 0f, snow: true);
        l.Relief(ReliefKind.Mountains, 4, 0.4f);
        l.Ground(GroundKind.Dust, null, null, 0.6f);
        l.Water(l.River(l.Vx, l.Vx + l.R.R(-6, 6), 0.8f, 24, 2), 0.25f);
        var g = HeightsKit.Corridor(l, 0.7f, 3.5f, l.R.R(-0.2f, 0.2f));
        g.ZEnd = g.F * l.R.R(0.25f, 0.4f); g.SunLine = 0.4f; g.Wander = 0.25f;
        g.Paint();
        HeightsKit.Rubble(l, 0.3f, 3, (x, y) => MathF.Abs(x - l.Vx) > 9);
        l.Birds(2, 0.3f, 0.7f);
    }
}

public sealed class CleftArt : LandArt
{
    protected override void Compose(Land l)
    {
        // A crack in the rock barely wider than a body, the walls leaning together overhead, the sky a
        // thread of light, a stone jammed between them.
        l.Heavens(l.R.R(0.55f, 0.6f), 0f, 20, bodies: false);
        l.Vx = l.W * l.R.R(0.44f, 0.56f);
        l.Ground(GroundKind.Rock, null, null, 0.6f);
        var g = HeightsKit.Corridor(l, 1.1f, 12f, l.R.R(-0.15f, 0.15f));
        g.Lean = 0.04f; g.Wander = 0.3f; g.SunLine = 3f;
        g.Paint();
        if (l.R.Chance(0.6f))
        {
            float z = g.F * l.R.R(0.06f, 0.12f), hgt = l.R.R(3.5f, 6f);
            var (ax, ay) = g.At(-(g.AL - g.Lean * hgt), hgt, z);
            var (bx, by) = g.At(g.AR - g.Lean * hgt, hgt, z);
            byte m = l.C.Mat("chockstone", Ramps.Rock, Edge.Contour, 12);
            float cx = (ax + bx) / 2, cy = (ay + by) / 2, rx = MathF.Max(1.5f, (bx - ax) / 2 + 1), ry = MathF.Max(1, rx * 0.45f);
            l.C.Ellipse(m, cx, cy, rx, ry, (x, y) => 0.06f + 0.1f * MathF.Max(0, (y - cy) / ry) * l.Li.K);
            l.Notes.Add("a chockstone overhead");
        }
        HeightsKit.Rubble(l, 0.25f, 2);
    }
}

public sealed class ChasmArt : LandArt
{
    protected override void Compose(Land l)
    {
        // The lip we stand on, the gap, and the far side's cliff lit across it and falling away into
        // the dark; the rope bridge or the fallen tree running out from our feet to the far lip.
        l.Heavens(l.R.R(0.2f, 0.26f), 0.3f);
        l.Relief(ReliefKind.Mountains, 4, 0.3f);
        l.Ground(GroundKind.Grass, null, null, 0.7f);
        float far = l.H * l.R.R(0.36f, 0.42f), lipY = l.H * l.R.R(0.76f, 0.82f);
        float o = l.R.R(0, 100);
        Face(l, far, lipY);
        // The near lip, dark under foot, its stones lit on top.
        Func<float, float> lip = x => lipY + (l.N.Fbm(o + x * 0.12f, 2, 3) - 0.5f) * 3 * l.K;
        float hz = l.Horizon; l.Horizon = lipY - 6; l.Vx = l.W * l.R.R(0.4f, 0.6f);
        HeightsKit.Slope(l, HeightsKit.Lay.Blocks, Ramps.Rock, Ramps.Dark, 0.8f, 1.6f, (x, y) => y > lip(x), lipY - 3, 0.6f);
        float bx = l.Vx;
        l.Horizon = hz;
        float fx = bx + l.R.R(-6, 6);
        float k = 0.3f + 0.7f * l.Li.K;
        var (ly, lp) = HeightsKit.Lit(l, 0.8f);
        var (dy, dp) = HeightsKit.Shade(l, 0.45f);
        bool bridge = l.R.Chance(0.5f);
        // The span from our feet (t 0) to the far lip (t 1), sagging, narrowing with distance.
        float sag = (lipY - far) * (bridge ? 0.18f : 0f), y0 = lipY + 2, y1 = far + 0.3f;
        float cy0 = (y0 + y1) / 2 + sag;
        float half0 = (bridge ? 8f : 4f) * l.K, half1 = (bridge ? 1f : 0.7f) * l.K;
        var ts = new float[256]; var ys = new float[256];
        for (int i = 0; i < 256; i++) { float t = i / 255f, u = 1 - t; ts[i] = t; ys[i] = u * u * y0 + 2 * u * t * cy0 + t * t * y1; }
        float TAt(float y)
        {
            for (int i = 1; i < 256; i++) if (ys[i] <= y) return ts[i - 1] + (ts[i] - ts[i - 1]) * (ys[i - 1] - y) / MathF.Max(1e-4f, ys[i - 1] - ys[i]);
            return 1;
        }
        float CxAt(float t) { float u = 1 - t; return u * u * bx + 2 * u * t * (bx + fx) / 2 + t * t * fx; }
        float persp(float t) => 1 / (1 - 0.92f * t);              // distance along the span
        byte deck = l.C.Mat(bridge ? "planks" : "trunk", bridge ? HeightsKit.WallRamp : Ramps.Bark, Edge.Contour, 14, bg: 1.2f);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float t = TAt(y);
            if (t <= 0 || t >= 1) return;
            float hw = half0 + (half1 - half0) * t;
            float u = (x - CxAt(t)) / hw;
            if (MathF.Abs(u) > 1) return;
            if (bridge)
            {
                // Planks with the void showing between them, the side ropes' lashings along the edge.
                float z = persp(t) * 2.2f, f = z - MathF.Floor(z);
                bool rail = MathF.Abs(u) >= 0.9f;
                bool plank = f < 0.55f && !rail;
                if (!plank && !rail) return;
                p.M = deck;
                p.L = plank ? (0.3f + 0.25f * (1 - t)) * k * (0.8f + 0.4f * l.N.Value(z * 3, u * 4)) + 0.04f : 0.08f * k + 0.02f;
                p.Y = ly * 0.7f; p.P = plank ? lp : dp;
            }
            else
            {
                p.M = deck;
                float round = MathF.Sqrt(MathF.Max(0, 1 - u * u));
                float top = Math.Clamp(-u * 0.6f + round * 0.6f, 0, 1);
                p.L = (0.12f + 0.6f * top * (0.7f + 0.3f * l.N.Fbm(x * 0.8f, y * 2, 2))) * k + 0.03f;
                p.Y = ly * top; p.P = top > 0.4f ? lp : dp;
            }
        }, 0, y1 - 1, l.W, y0 + 1);
        if (bridge)
        {
            byte rope = l.C.Mat("ropes", new[] { "." }, Edge.Linear, 15);
            for (int side = -1; side <= 1; side += 2)
            {
                float rx0 = bx + side * half0, rx1 = fx + side * half1;
                l.C.Curve(rope, rx0, y0 - 5 * l.K, (rx0 + rx1) / 2 + side * 2 * l.K, cy0 - 2.5f, rx1, y1 - 0.8f, 1f, 0.4f, 0.4f * k + 0.06f, ly * 0.6f, lp);
                l.C.Line(rope, rx0, y0 + 1, rx0, y0 - 5 * l.K, 1.1f, 0.35f * k + 0.05f, ly * 0.5f, lp);   // the post it is tied to
            }
            l.Notes.Add("a rope bridge");
        }
        else l.Notes.Add("a fallen trunk across");
        HeightsKit.Rubble(l, 0.3f, 2);
        l.Scatter("¬°", 0.04f, 0.5f, 0, 0.1f, 0.9f, 1f, tag: "bones");
    }

    /// <summary>
    /// The far side's face across the gap: columns and fissures running down from its lip, the light
    /// on their upper part, falling away into a dark that has no bottom, mist lying in the depth.
    /// </summary>
    static void Face(Land l, float far, float lipY)
    {
        var c = l.C; var N = l.N; float K = l.K;
        float o = l.R.R(0, 100), jag = l.R.R(1f, 2.2f);
        byte face = c.Mat("chasm face", Ramps.Rock, Edge.Contour, 5, bg: 1.2f);
        byte mist = c.Mat("chasm mist", Ramps.Far, Edge.None, 5, bg: 1.3f);
        var (ly, lp) = HeightsKit.Lit(l, 0.85f);
        var (dy, dp) = HeightsKit.Shade(l, 0.5f);
        var (fl, fy, fp) = l.Far(0.9f);
        float k = 0.3f + 0.7f * l.Li.K;
        float fall = l.R.R(2.2f, 3.2f);
        bool fog = l.R.Chance(0.6f);
        if (fog) l.Notes.Add("mist in the depth");
        c.Paint((float x, float y, ref Px p) =>
        {
            float top = far + (N.Fbm(o + x * 0.12f / K, 1, 3) - 0.5f) * jag * 2 * K;
            if (y < top) return;
            float down = Math.Clamp((y - top) / MathF.Max(1, lipY - top), 0, 1.5f);
            // Columns stretched down the face, split by dark fissures; a ledge here and there.
            float col = N.Fbm(o + x * 0.32f / K, y * 0.035f / K, 3);
            float fiss = N.Fbm(o + 40 + x * 0.9f / K, y * 0.05f / K, 2);
            float lum = 0.62f * (0.45f + 0.8f * col) * (fiss > 0.6f ? 0.25f : 1);
            float ledge = (y * 0.11f / K + col * 1.5f) % 1f;
            if (ledge < 0.04f && down < 0.6f) lum *= 1.5f;
            if (y - top < 0.8f * K) lum = MathF.Max(lum, 0.7f);   // the far lip catching the light
            float dark = MathF.Exp(-down * fall);
            lum = lum * dark * k + 0.015f;
            p.M = face; p.L = lum;
            p.Y = ly * dark; p.P = dp * (1 - dark) + lp * dark;
            if (fog && down > 0.35f)
            {
                // Mist lying in the gap, in drifting bands, pale against the dark below the far lip.
                float m = N.Fbm(o + 70 + x * 0.025f / K, y * 0.18f / K, 3) * Math.Clamp((down - 0.35f) * 3, 0, 1);
                if (m > 0.42f)
                {
                    float a = Math.Clamp((m - 0.42f) * 3.5f, 0, 0.85f);
                    p.M = a > 0.3f ? mist : face;
                    p.L += (fl * 0.75f * (0.4f + 0.6f * l.Li.K) + 0.04f - p.L) * a;
                    p.Y += (fy * 0.8f - p.Y) * a; p.P += (MathF.Max(fp, 0.3f) - p.P) * a;
                }
            }
        }, 0, far - jag * 2 * K - 1, l.W, l.H);
    }
}

public sealed class SlotArt : LandArt
{
    protected override void Compose(Land l)
    {
        // Sinuous walls polished by floods, so close they all but meet overhead, their swirled bedding
        // glowing gold where the light bounces down between them and dark in the depth.
        l.Heavens(l.R.R(0.5f, 0.56f), 0f, 10, bodies: false);
        l.Vx = l.W * l.R.R(0.44f, 0.56f);
        l.Ground(GroundKind.Sand, null, null, 0.7f);
        var g = HeightsKit.Corridor(l, 0.9f, 8f, l.R.R(-0.15f, 0.15f));
        g.Lean = 0.04f; g.Wander = 0.6f; g.Gold = 1f; g.StrataF = 0.8f; g.Swirl = true;
        g.Paint(1.2f);
        HeightsKit.Rubble(l, 0.2f, 2, null, "o°.");
    }
}

public sealed class WashArt : LandArt
{
    protected override void Compose(Land l)
    {
        // The dry bed: a pale ribbon of cracked silt and cobbles running to the vanishing point between
        // low cut banks, mesas dark on the skyline.
        l.Heavens(l.R.R(0.36f, 0.42f), 0.12f);
        l.Vx = l.W * l.R.R(0.35f, 0.65f);
        l.Relief(ReliefKind.Mesas, 7, 0.6f);
        l.Ground(GroundKind.Dust, null, null, 0.6f);
        var bed = l.River(l.Vx, l.W * l.R.R(0.35f, 0.65f), 3, 50, 8);
        HeightsKit.Slope(l, HeightsKit.Lay.Blocks, Ramps.Salt, Ramps.Dark, 0.4f, 2.2f, bed, bright: 1.7f, darkL: 1.5f);
        l.Scatter("oO°", 0.06f, 0.6f, 0.05f, 0, 0.2f, 1f, bed, "cobbles");
        l.Trees(TreeKind.Shrub, 5, 0.3f, 1f, 0.9f);
        if (l.R.Chance(0.4f)) { l.Trees(TreeKind.Dead, 1, 0.4f, 0.7f, 1.1f); l.Notes.Add("flood wrack"); }
        l.Near("oO°.", 0.3f, 0.7f, 0.5f, 0, 2, bed);
        HeightsKit.Gentians(l, 5, 0.3f, 1f, (x, y) => !bed(x, y));
    }
}

public sealed class WadiArt : LandArt
{
    protected override void Compose(Land l)
    {
        // A dry valley between walls of banded sandstone, gold where the sun is on them, an acacia
        // dark on the sand, the wadi opening on the desert beyond.
        l.Heavens(l.R.R(0.38f, 0.44f), 0.1f);
        l.Vx = l.W * l.R.R(0.4f, 0.6f);
        l.Relief(ReliefKind.Mesas, 5, 0.1f);
        l.Ground(GroundKind.Sand);
        var g = HeightsKit.Corridor(l, 1.1f, 2.2f, l.R.R(-0.3f, 0.3f));
        g.ZEnd = g.F * l.R.R(0.3f, 0.45f); g.SunLine = 0.2f; g.Wander = 0.3f; g.Gold = 1f; g.StrataF = 0.9f;
        g.Paint();
        // The acacias of the dry bed, at the size of a tree beside those walls: the one the eye finds
        // after the cliffs, near enough to stand above the floor's far end.
        int acacias = l.R.Chance(0.5f) ? 1 : 2;
        var spots = Enumerable.Range(0, acacias).Select(i => (x: l.W * l.R.R(0.32f, 0.68f), d: l.R.R(0.5f, 0.85f)))
                              .OrderBy(q => q.d).ToList();
        foreach (var (x, d) in spots) PlainsAKit.Lone(l, TreeKind.Acacia, x, d, acacias == 1 ? 1.9f : 1.5f);
        l.Scatter("oO", 0.04f, 0.5f, 0.2f, 0, 0.4f, 1f, tag: "stones");
        HeightsKit.Rubble(l, 0.25f, 2, null, "oO°.");
    }
}

public sealed class AmphitheatreArt : LandArt
{
    protected override void Compose(Land l)
    {
        // A bowl of cliffs curving round the floor, its tiers in bands that follow the curve, one half
        // of the bowl in the sun and the other in its own shadow; a pool in the floor.
        l.Heavens(l.R.R(0.2f, 0.26f), 0.2f);
        float cx = l.W * l.R.R(0.4f, 0.6f), back = l.H * l.R.R(0.5f, 0.56f), o = l.R.R(0, 100);
        l.Horizon = back; l.Vx = cx;
        float tall = back - l.H * l.R.R(0.08f, 0.14f);
        bool sunLeft = HeightsKit.SunLeft(l);
        Func<float, float> near = x => MathF.Min(1.3f, MathF.Pow((x - cx) / (l.W * 0.55f), 2));
        Func<float, float> foot = x => back + near(x) * (l.H - back) * 0.85f;
        Func<float, float> rim = x => foot(x) - tall * (1 + 1.3f * near(x)) * (1 + (l.N.Fbm(o + x * 0.15f, 1, 3) - 0.5f) * 0.25f);
        HeightsKit.Slope(l, HeightsKit.Lay.Sastrugi, Ramps.Sand, Ramps.Dark, 0.85f, 1.2f);
        l.Water(l.Pond(cx + l.R.R(-4, 4), 0.35f, 10), 0.95f);
        byte litM = l.C.Mat("tiers lit", HeightsKit.WallRamp, Edge.Contour, 6, bg: 1.3f);
        byte darkM = l.C.Mat("tiers dark", Ramps.Rock, Edge.Contour, 6, bg: 1.1f);
        var (ly, lp) = HeightsKit.Lit(l, 0.95f);
        var (dy, dp) = HeightsKit.Shade(l, 0.38f);
        float k = 0.3f + 0.7f * l.Li.K;
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float f0 = foot(x), r0 = rim(x);
            if (y > f0 || y < r0) return;
            float t = (f0 - y) / MathF.Max(1, f0 - r0);
            float s = t * 8 + (l.N.Fbm(o + x * 0.08f, y * 0.1f, 2) - 0.5f) * 0.8f;
            float f = s - MathF.Floor(s);
            float ledge = f < 0.18f ? 1.3f : f > 0.75f ? 0.25f : 0.8f;
            // The far half of the curve faces the light; the near half throws its shadow down its foot.
            float side = (x - cx) / (l.W * 0.5f) * (sunLeft ? 1 : -1);
            bool inSun = side + (l.N.Fbm(o + x * 0.1f, 5, 2) - 0.5f) * 0.3f > -0.35f + 0.7f * (1 - t) * MathF.Max(0, -side);
            float tex = l.N.Fbm(x * 0.6f, y * 0.8f, 2);
            if (inSun) { p.M = litM; p.L = (0.45f + 0.3f * tex) * ledge * k * (0.8f + 0.25f * HeightsKit.Bands(l, o, x, y)) + 0.04f; p.Y = ly; p.P = lp; }
            else { p.M = darkM; p.L = (0.08f + 0.14f * tex) * ledge * k + 0.03f; p.Y = dy; p.P = dp; }
        }, 0, 0, l.W, l.H);
        l.Trees(TreeKind.Shrub, 4, 0.3f, 1f);
        HeightsKit.Rubble(l, 0.25f, 2, null, "oO°.");
    }
}

public sealed class EyrieArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.5f, 0.6f), 0.4f);
        float px = l.W * l.R.R(0.15f, 0.85f);
        HeightsKit.Peak(l, px, l.H * l.R.R(0.3f, 0.38f), l.W * l.R.R(0.25f, 0.32f), l.Horizon + 1, 0.4f, 0.35f);
        l.Ground(GroundKind.Meadow, null, null, 0.6f);              // the valley far below
        l.Mist(0.4f, l.Horizon);
        // The ledge the nest is built on, its lip against the drop.
        float o = l.R.R(0, 100), lipY = l.H * 0.74f;
        Func<float, float> lip = x => lipY + (l.N.Fbm(o + x * 0.15f, 1, 3) - 0.5f) * 2.5f * l.K;
        float hz = l.Horizon; l.Horizon = lipY - 5; l.Vx = l.W * 0.5f;
        HeightsKit.Slope(l, HeightsKit.Lay.Ledges, Ramps.Rock, Ramps.Dark, 0.8f, 1.6f, (x, y) => y > lip(x), lipY - 3);
        l.Horizon = hz;
        // The nest: a bowl of sticks heaped on the ledge, crossed every way, dark in its hollow.
        float nx = l.W * l.R.R(0.35f, 0.65f), rx = 13 * l.K, ry = 4.5f * l.K, ny = lipY + 0.3f * ry;
        byte stick = l.C.Mat("nest", Ramps.Wood, Edge.Contour, 12, bg: 1.2f);
        var r = l.C.Rng;
        var sticks = new List<(float a, float c, float w)>();
        for (int i = 0; i < 14; i++) sticks.Add((r.R(-0.6f, 0.6f), r.R(0, 100), r.R(0.6f, 1f)));
        var (ny0, np0) = HeightsKit.Lit(l, 0.7f);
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
            float hollow = v < 0.1f && u * u + (v + 0.35f) * (v + 0.35f) * 3 < 0.45f ? 0.2f : 1;
            p.M = stick;
            p.L = (0.15f + 0.85f * Math.Clamp(best, 0, 1) * (1 - 0.45f * MathF.Max(0, v))) * hollow * (0.3f + 0.7f * l.Li.K) + 0.04f;
            p.Y = ny0; p.P = np0;
        }, nx - rx - 1, ny - ry - 1, nx + rx + 1, ny + ry + 1);
        if (l.R.Chance(0.5f))
        {
            byte egg = l.C.Mat("eggs", Ramps.Snow, Edge.Contour, 14);
            foreach (float ex in new[] { -1.3f, 1.3f })
                l.C.Ellipse(egg, nx + ex * l.K, ny - 0.5f * l.K, 1.1f * l.K, 0.8f * l.K, (px2, py) => (0.7f + 0.15f * (ny - py) / l.K) * l.Li.K + 0.08f, 0.05f, 0.05f);
            l.Notes.Add("eggs in the nest");
        }
        HeightsKit.Rubble(l, 0.3f, 2);
        l.Birds(2, 0.2f, 0.5f);
    }
}

public sealed class BivouacArt : LandArt
{
    protected override void Compose(Land l)
    {
        // A scrap of shelter on the snow under a boulder, the tracks that came to it, a peak over it
        // and the lamp lit inside when the light goes.
        l.Heavens(l.R.R(0.36f, 0.42f), 0.3f);
        l.Vx = l.W * l.R.R(0.4f, 0.6f);
        l.Relief(ReliefKind.Peaks, 5, 0f, snow: true);
        HeightsKit.Peak(l, l.W * l.R.R(0.55f, 0.85f), l.H * l.R.R(0.24f, 0.3f), l.W * 0.3f, l.Horizon + 1, 0.55f, 0.5f);
        HeightsKit.Snow(l, HeightsKit.Lay.Sastrugi, 1f);
        HeightsKit.Footprints(l, l.R.Chance(0.5f) ? -0.15f : 0.15f);
        float bx = l.W * l.R.R(0.15f, 0.35f);
        HeightsKit.Stone(l, bx, 0.7f, 3.2f, true);
        float sx = bx + l.Scale(0.75f) * 5, sy = l.YAt(0.75f), s = l.Scale(0.75f);
        byte tarp = l.C.Mat("tarp", Ramps.Cloth, Edge.Contour, 14);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float u = (x - sx) / (9 * s);
            if (u < 0 || u > 1 || y > sy) return;
            if (y < sy - 4.5f * s * (1 - u)) return;
            p.M = tarp; p.L = (0.35f + 0.3f * (1 - u)) * l.Li.K + 0.05f; (p.Y, p.P) = l.Li.Tint(0.15f, 0.6f);
        }, sx, sy - 5 * s, sx + 9 * s + 1, sy + 0.5f);
        if (l.Li.Dark || l.Li.Low)
        {
            l.C.Glow(sx + 3 * s, sy - 1, 5 * l.K, 0.35f, 1, 0);
            l.C.Stamp((int)(sx + 3 * s), (int)sy - 1, '▲', 1, 1, 0);
        }
        l.Near("·.'", 0.25f, 0.8f, 0.1f, 0.15f, 2);
        l.Notes.Add("a sheet against the wind");
    }
}

public sealed class ShielingArt : LandArt
{
    protected override void Compose(Land l)
    {
        // The summer hut on the high pasture, the grass running to it in the wind, a drystone dyke
        // leading in, goats, the mountain over it all.
        l.Heavens(l.R.R(0.34f, 0.4f), 0.35f);
        float hx = l.W * l.R.R(0.3f, 0.7f);
        l.Vx = hx;
        HeightsKit.Peak(l, l.W * l.R.R(0.15f, 0.85f), l.H * l.R.R(0.24f, 0.3f), l.W * l.R.R(0.3f, 0.38f), l.Horizon + 1, 0.4f, 0.35f);
        l.Ground(GroundKind.Meadow, null, null, 1.05f, streaks: true);
        HeightsKit.Bothy(l, hx, 0.3f, 2.4f);
        l.LeadFence(l.R.Chance(0.5f) ? -1 : 1, 9, 3f);
        Livestock.Flock(l, LivestockKind.Goat, l.R.I(2, 5), l.W * 0.08f, l.W * 0.92f, 0.4f, 0.85f, grazing: 0.5f);
        l.Near("ψʷ\"ψ", 0.4f, 0.75f, 0.6f);
        HeightsKit.Gentians(l, 10, 0.4f, 1f);
        l.Birds(2, 0.3f, 0.7f);
    }
}

public sealed class OverhangArt : LandArt
{
    protected override void Compose(Land l)
    {
        // The rock roof over the viewer and its back wall framing, dark, the sunlit country outside;
        // old paintings on the wall.
        l.Heavens(l.R.R(0.44f, 0.5f), 0.3f);
        l.Vx = l.W * l.R.R(0.4f, 0.6f);
        HeightsKit.Peak(l, l.W * l.R.R(0.25f, 0.75f), l.H * 0.2f, l.W * 0.3f, l.Horizon + 1, 0.3f, 0.2f);
        l.Relief(ReliefKind.Hills, 3, 0.4f);
        l.Ground(GroundKind.Grass);
        bool left = l.R.Chance(0.5f);
        // The floor of the shelter, dust and ash, under the roof.
        float shelter = l.H * 0.78f, o = l.R.R(0, 100);
        HeightsKit.Slope(l, HeightsKit.Lay.Blocks, Ramps.Sand, Ramps.Dark, 0.5f, 2f, (x, y) => y > shelter + (l.N.Fbm(o + x * 0.1f, 4, 2) - 0.5f) * 3, null, 0.45f, 0.4f, 1f, 0f);
        var roof = l.C.Mat("overhang", Ramps.Rock, Edge.Contour, 12, bg: 1.2f);
        var (ly, lp) = HeightsKit.Lit(l, 0.7f);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float lip = l.H * 0.3f + (l.N.Fbm(o + x * 0.1f, 1, 3) - 0.5f) * 5 * l.K - (left ? 1 - x / l.W : x / l.W) * l.H * 0.12f;
            if (y > lip) return;
            p.M = roof;
            if (lip - y < 0.8f) { p.L = 0.4f * l.Li.K + 0.06f; p.Y = ly; p.P = lp; return; }      // the lip catching the light
            p.L = (0.04f + 0.12f * l.N.Fbm(x * 0.3f, y * 0.4f, 2)) * (0.3f + 0.7f * l.Li.K) + 0.02f; (p.Y, p.P) = HeightsKit.Shade(l, 0.4f);
        });
        l.Wall(left, left ? l.W * 0.18f : l.W * 0.82f, 0, 3, 0.4f);
        var r = l.C.Sub("paintings");
        for (int i = 0; i < 4; i++)
        {
            int x = (int)(left ? r.R(1, l.W * 0.15f) : r.R(l.W * 0.85f, l.W - 1)), y = (int)r.R(l.H * 0.35f, l.H * 0.7f);
            l.C.Stamp(x, y, r.Pick('Ψ', '¥', '≈', 'Y'), 0.65f * (0.4f + 0.6f * l.Li.K), i % 2 == 0 ? 0.9f : 0f, i % 2 == 0 ? 0f : 0.9f);
        }
        l.Notes.Add("paintings on the wall");
    }
}

public sealed class BasinArt : LandArt
{
    protected override void Compose(Land l)
    {
        // A cirque: a hollow of snow under a ring of crags, a frozen tarn in its floor.
        l.Heavens(l.R.R(0.3f, 0.36f), 0.3f);
        float cx = l.W * l.R.R(0.4f, 0.6f);
        l.Vx = cx;
        HeightsKit.Peak(l, l.W * l.R.R(0.05f, 0.25f), l.H * l.R.R(0.3f, 0.36f), l.W * 0.4f, l.Horizon + 3, 0.5f, 0.8f, 1f, 0.85f, 1.8f);
        HeightsKit.Peak(l, l.W * l.R.R(0.75f, 0.95f), l.H * l.R.R(0.26f, 0.32f), l.W * 0.4f, l.Horizon + 3, 0.5f, 0.8f, 1f, 0.85f, 1.8f);
        HeightsKit.Peak(l, cx + l.R.R(-6, 6), l.H * 0.18f, l.W * 0.3f, l.Horizon + 2, 0.6f, 0.5f, 1f, 0.85f, 1.8f);
        HeightsKit.Snow(l, HeightsKit.Lay.Sastrugi, 1f);
        l.Water(l.Pond(cx, 0.35f, 14, 0.3f), 0.9f, frozen: true);
        for (int i = 0; i < 3; i++) HeightsKit.Stone(l, l.R.R(0, l.W), l.R.R(0.5f, 0.95f), l.R.R(0.6f, 1.2f), true);
        l.Near("·.'", 0.25f, 0.8f, 0.1f, 0.15f, 2);
        l.Notes.Add("a frozen tarn");
    }
}

public sealed class CorniceArt : LandArt
{
    protected override void Compose(Land l)
    {
        // The crest of snow running away along the edge, its lip curling out over the drop, the
        // glacier far below in shadow; the tracks keep well back from the edge.
        l.Heavens(l.R.R(0.32f, 0.38f), 0.3f);
        bool left = l.R.Chance(0.5f);
        l.Vx = l.W * l.R.R(0.4f, 0.6f);
        HeightsKit.Peak(l, l.Vx + (left ? -1 : 1) * l.W * l.R.R(0.2f, 0.3f), l.H * 0.26f, l.W * 0.3f, l.Horizon + 1, 0.55f, 0.3f);
        HeightsKit.Snow(l, HeightsKit.Lay.Blocks, 1.5f, null, null, 0.45f);   // the glacier far below the drop
        l.Mist(0.5f, l.Horizon);
        float o = l.R.R(0, 100);
        Func<float, float> lip = y => l.Vx + (left ? -1 : 1) * (y - l.Horizon) * (0.4f + 0.1f * l.N.Fbm(o + y * 0.4f, 1, 2));
        Func<float, float, bool> crest = (x, y) => y > l.Horizon && (left ? x > lip(y) : x < lip(y));
        HeightsKit.Snow(l, HeightsKit.Lay.Sastrugi, 1f, crest);
        // The curl: a bright rim along the lip, the dark hollow under it.
        byte curl = l.C.Mat("cornice", Ramps.Snow, Edge.Contour, 9, bg: 1.4f);
        var (ly, lp) = HeightsKit.Lit(l, 0.35f);
        var (dy, dp) = HeightsKit.Shade(l, 0.6f);
        float k = 0.3f + 0.7f * l.Li.K;
        l.C.Paint((float x, float y, ref Px p) =>
        {
            if (y < l.Horizon) return;
            float e = lip(y), w = 0.4f + 2.6f * l.DepthAt(y) * l.K;
            float dx = (left ? e - x : x - e);
            if (dx < -w * 0.4f || dx > w * 2.2f) return;
            p.M = curl;
            if (dx < w) { p.L = (0.95f + 0.1f * l.N.Fbm(x, y, 2)) * k + 0.08f; p.Y = ly; p.P = lp; }
            else { p.L = 0.06f * k + 0.03f; p.Y = dy; p.P = dp; }
        }, 0, l.Horizon, l.W, l.H);
        HeightsKit.Footprints(l, left ? 0.25f : -0.25f);
        HeightsKit.PoleLine(l, left ? 0.75f : -0.75f, 7, 0.75f, 5f);
        l.Scatter("\\'", 0.05f, 0.8f, 0, 0.3f, 0.2f, 1f, tag: "spindrift");
    }
}

public sealed class NunatakArt : LandArt
{
    protected override void Compose(Land l)
    {
        // A peak of bare rock standing out of the ice sheet, the only dark thing for miles; the wind
        // has carved the snow into ridges that all run to it.
        l.Heavens(l.R.R(0.42f, 0.48f), 0.25f);
        l.Relief(ReliefKind.IceWall, 2, 0f);
        float x = l.W * l.R.R(0.35f, 0.65f);
        l.Vx = x;
        HeightsKit.Snow(l, HeightsKit.Lay.Sastrugi, 1f);
        HeightsKit.Peak(l, x, l.H * l.R.R(0.3f, 0.36f), l.W * l.R.R(0.18f, 0.24f), l.YAt(0.12f), 0.18f, 0.9f, 0.9f, 0.85f, 2.4f);
        HeightsKit.PoleLine(l, l.R.Chance(0.5f) ? -0.6f : 0.6f, 8, 0.7f);
        l.Near("·.'", 0.25f, 0.8f, 0.1f, 0.15f, 2);
    }
}
