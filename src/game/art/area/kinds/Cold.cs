#nullable disable
namespace Cathedral.Game.AreaArt;

// Ice and snow; and the dry country, which is drawn with the same few strokes.
//
// Seen as the crop field is seen: the snow, the sand and the ice laid in perspective, crests lit on
// one face and dark on the other running across to the horizon, the wind's bands of light over
// them, and a line for the eye to follow in (marker wands, footprints, a crack, a meltwater stream,
// a snow fence, cairns). See WoodsColdKit for the shared strokes.

public sealed class IceArt : LandArt
{
    // A sheet of ice to the mountains: its plates in perspective, long cracks running away to the
    // vanishing point, snow smoking across it in bands.
    protected override void Compose(Land l)
    {
        Kit.Snowfield(l, GroundKind.Ice, ReliefKind.Mountains, 5, 0.4f);
        float vx = l.Vx;
        var bands = WoodsColdKit.Bands(l, 0.7f, 1.4f, 2.5f);
        WoodsColdKit.Lay(l, (x, y) => 0.45f + 0.75f * bands(x, y), l.Horizon, l.H, 0.45f, 0.45f, 1.2f);
        byte crack = l.C.Mat("cracks", new[] { "." }, Edge.Linear, 9);
        int n = l.R.I(2, 4);
        for (int i = 0; i < n; i++)
        {
            float x0 = vx + l.R.R(-1.2f, 1.2f) * l.W, px = x0, py = l.H + 1f;
            for (int k = 1; k <= 8; k++)
            {
                float t = MathF.Pow(0.7f, k);
                float x = vx + (x0 - vx) * t + l.R.R(-1.5f, 1.5f) * t * l.K * 3, y = l.Horizon + (l.H + 1 - l.Horizon) * t;
                l.C.Line(crack, px, py, x, y, MathF.Max(0.35f, 0.7f * t + 0.2f), 0.12f * l.Li.K + 0.04f, 0, 0.8f);
                px = x; py = y;
            }
        }
        l.Scatter("─═", 0.03f, 0.7f, 0, 0.4f, 0.3f, 1f, tag: "cracks");
        l.Near("▬═=-", 0.3f, 0.8f, 0.05f, 0.3f);
        l.Notes.Add("cracks running away over the ice");
    }
}

public sealed class NeveArt : LandArt
{
    // The high snowfield under the peaks: sastrugi carved by the wind running across it, lit on one
    // face and blue on the other, and a line of marker wands going away up it.
    protected override void Compose(Land l)
    {
        Kit.Snowfield(l, GroundKind.Snow, ReliefKind.Peaks, 11, 0.34f);
        WoodsColdKit.Crests(l, GroundKind.Snow, 1.6f, 0.8f, 0.75f);
        float side = l.R.Chance(0.5f) ? -1 : 1;
        WoodsColdKit.Line(l, l.Vx + side * l.W * l.R.R(0.3f, 0.6f), l.Vx, 10, 5, 0.25f, 0.2f, 0.35f);
        l.Near("~-=", 0.25f, 0.85f, 0.05f, 0.25f);
        l.Notes.Add("marker wands up the névé");
    }
}

public sealed class SnoutArt : LandArt
{
    // The glacier's snout: its ice wall standing across the head of the valley, and its meltwater
    // running out from under it across the gravel to the feet, the wall's image lying in it.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.32f, 0.38f), 0.3f);
        l.Relief(ReliefKind.Mountains, 6, 0.1f, snow: true);
        l.Ground(GroundKind.Gravel);
        float vx = l.Vx;
        // the snout: a wall of broken ice across the valley's head, highest where the stream leaves it
        float o = l.R.R(0, 100), hgt = l.R.R(7, 10) * l.K;
        l.Blocks(x => l.Horizon + 0.5f - hgt * (0.55f + 0.45f * l.N.Fbm(o + x * 0.07f / l.K, 2, 3)) * (1 - 0.25f * MathF.Exp(-MathF.Pow((x - vx) / (6 * l.K), 2))),
            l.Horizon + 0.6f, 2.2f, ice: true, 1.1f);
        var bands = WoodsColdKit.Bands(l, 0.7f, 0.8f, 2f);
        WoodsColdKit.Lay(l, (x, y) => 0.4f + 0.7f * bands(x, y), l.Horizon + 0.6f, l.H, 0.4f, 0.5f);
        var stream = l.River(vx, l.W * l.R.R(0.3f, 0.7f), 3, 22, 6);
        l.Water(stream, 0.5f, -0.6f);
        WoodsColdKit.Mirror(l, stream, l.Horizon + 0.6f, 0.4f);
        l.Boulders(5, 0.2f, 1f, 0.9f);
        l.Near("oO°·", 0.3f, 0.65f, 0.1f, 0.15f, where: (x, y) => !stream(x, y));
        l.Notes.Add("meltwater from under the ice");
    }
}

public sealed class IcefallArt : LandArt
{
    // The glacier tumbling down a step: seracs heaped on seracs up to the sky, raked by the light,
    // and a line of wands picking a way into them over the snow.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.14f, 0.2f), 0.3f);
        l.Relief(ReliefKind.IceWall, 6, 0.3f);
        l.Ground(GroundKind.Snow);
        float o = l.R.R(0, 100);
        float foot = l.YAt(l.R.R(0.65f, 0.75f));
        l.Blocks(x => l.Horizon + (l.N.Fbm(o + x * 0.08f, 1, 3) - 0.5f) * 4 * l.K, foot, 3.2f, ice: true);
        var bands = WoodsColdKit.Bands(l, 0.5f, 1.6f, 2f);
        WoodsColdKit.Lay(l, (x, y) => 0.5f + 0.7f * bands(x, y), 0, foot, 0.5f, 0.35f, 1.15f);
        WoodsColdKit.Crests(l, GroundKind.Snow, 2.2f, 0.4f, 0.6f, foot);
        float side = l.R.Chance(0.5f) ? -1 : 1;
        WoodsColdKit.Line(l, l.W * (0.5f + side * 0.55f), l.W * l.R.R(0.35f, 0.65f), 7, 4.5f, 0.25f, 0.2f, 0.35f);
        l.Scatter("·.", 0.05f, 0.7f, 0, 0.3f, 0.75f, 1f, tag: "ice dust");
        l.Notes.Add("seracs");
    }
}

public sealed class CrevasseArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Snowfield(l, GroundKind.Snow, ReliefKind.Peaks, 8);
        WoodsColdKit.Crests(l, GroundKind.Snow, 1.4f, 0.5f, 0.6f);
        // The crack opening towards the feet, its blue walls going down into the dark.
        float fx = l.W * l.R.R(0.35f, 0.65f), nx = l.W * l.R.R(0.3f, 0.7f), o = l.R.R(0, 100);
        bool bridge = l.R.Chance(0.4f);
        float bridgeAt = l.R.R(0.35f, 0.55f);
        byte ice = l.C.Mat("crevasse", Ramps.Ice, Edge.Contour, 9, bg: 1.3f);
        bool sunLeft = l.Sun.x < l.W / 2;
        Func<float, float> centre = y => { float t = l.DepthAt(y); return fx + (nx - fx) * t + (l.N.Fbm(o + y * 0.2f, 1, 3) - 0.5f) * 6 * l.K * t; };
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float t = l.DepthAt(y);
            if (t <= 0) return;
            float hw = 0.25f + t * t * 9 * l.K;
            float u = (x - centre(y)) / hw;
            if (MathF.Abs(u) > 1) return;
            if (bridge && MathF.Abs(t - bridgeAt) < 0.035f) return;   // a bridge of snow across it
            // The wall facing the light is pale near the lip and darkens with depth; the far wall is in shadow.
            bool litWall = sunLeft ? u > 0 : u < 0;
            float depth = 1 - MathF.Abs(u);
            float lum = (litWall ? 0.75f : 0.35f) * MathF.Pow(1 - depth, 1.6f);
            p.M = ice; p.L = lum * l.Li.K + 0.02f; p.Y = 0; p.P = MathF.Max(l.Li.P, 0.35f + 0.3f * depth);
        });
        if (bridge) l.Notes.Add("a snow bridge");
        // wands along the lip, the way round it
        var r = l.R;
        float off = r.Chance(0.5f) ? -1 : 1;
        for (int k = 0; k < 7; k++)
        {
            float t = MathF.Pow(0.72f, k + 0.3f), y = l.Horizon + (l.H - l.Horizon) * t;
            float x = centre(y) + off * (0.25f + t * t * 9 * l.K + 2.5f * l.Scale(t));
            l.Fence(x, t, x, t, 0, 3.5f, false);
        }
        for (int i = 0; i < 3; i++)
        {
            float d = l.R.R(0.15f, 0.9f), sk = l.R.R(-0.2f, 0.2f), x0 = l.R.R(0, l.W);
            l.Water((x, y) => MathF.Abs(x - x0) < 12 * l.K && MathF.Abs(l.DepthAt(y) - d - sk * (x - x0) / l.W) < 0.006f + 0.01f * d, 0.9f, 0.95f);
        }
        l.Near("~-=", 0.2f, 0.85f, 0.05f, 0.25f);
    }
}

public sealed class SnowpackArt : LandArt
{
    // Deep snow under the mountains, the wind's crests across it, and one line of footprints going
    // away over it to the horizon.
    protected override void Compose(Land l)
    {
        Kit.Snowfield(l, GroundKind.Snow, l.R.Chance(0.5f) ? ReliefKind.Mountains : ReliefKind.Hills, 6);
        WoodsColdKit.Crests(l, GroundKind.Snow, 1.2f, 0.6f, 0.55f);
        float vx = l.Vx, x0 = l.W * l.R.R(0.3f, 0.7f);
        var r = l.C.Rng;
        float wob = l.R.R(2, 5);
        for (int k = 0; k < 40; k++)
        {
            float t = MathF.Pow(0.9f, k);
            float y = l.Horizon + (l.H + 0.5f - l.Horizon) * t;
            float x = vx + (x0 - vx) * t + MathF.Sin(k * 0.35f + wob) * wob * t * l.K + ((k & 1) == 0 ? -0.6f : 0.6f) * t * 1.5f;
            if (y < l.Horizon + 0.6f) break;
            l.C.Stamp((int)x, (int)y, t > 0.45f ? '●' : t > 0.2f ? '•' : '·', 0.3f + 0.15f * l.Li.K, 0, 0.85f);
        }
        if (l.R.Chance(0.4f)) l.Fall(true, 0.03f);
        l.Notes.Add("footprints in the snow");
    }
}

public sealed class DriftArt : LandArt
{
    // Snow drifted against a snow fence: the fence's slats running away to the vanishing point, the
    // drifts piled along it and carved by the wind, the snow still blowing.
    protected override void Compose(Land l)
    {
        Kit.Snowfield(l, GroundKind.Snow, ReliefKind.Hills, 3);
        WoodsColdKit.Crests(l, GroundKind.Snow, 0.9f, 1.2f, 0.85f);
        for (int i = 0; i < 4; i++) l.Mound(l.R.R(0, l.W), l.R.R(0.2f, 0.9f), l.R.R(10, 18), l.R.R(2, 4), GroundKind.Snow, 0.3f);
        l.LeadFence(l.R.Chance(0.5f) ? -1 : 1, 11, 4.5f);
        l.Fall(true, 0.045f);
        l.Notes.Add("a snow fence");
    }
}

public sealed class BergArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.4f, 0.46f), 0.3f);
        Func<float, float, bool> sea = (x, y) => true;
        l.Water(sea, 0.6f, 0.35f);
        // One great berg out on the water, a lesser one far off, its image under it in the dark sea,
        // and plates of the pack rocking in the foreground.
        bool tabular = l.R.Chance(0.5f);
        l.Berg(l.W * l.R.R(0.65f, 0.9f), 0.04f, 24, 14, !tabular);
        l.Berg(l.W * l.R.R(0.3f, 0.6f), 0.18f, l.R.R(34, 46), l.R.R(18, 26), tabular);
        var bands = WoodsColdKit.Bands(l, 0.5f, 0.3f, 3f);
        WoodsColdKit.Lay(l, (x, y) => 0.5f + 0.6f * bands(x, y), l.Horizon + l.Scale(0.2f) * 4, l.H, 0.55f, 0.3f, 1.1f);
        l.Scatter("▪▬", 0.04f, 0.8f, 0, 0.3f, 0.55f, 1f, tag: "bergy bits");
        l.Near("▬▪═", 0.2f, 0.9f, 0.02f, 0.3f, rows: 2);
        l.Notes.Add(tabular ? "a tabular berg" : "a broken berg");
        l.Birds(2, 0.3f, 0.6f);
    }
}

public sealed class FloeArt : LandArt
{
    protected override void Compose(Land l)
    {
        // Plates of ice adrift on black water, the leads between them opening and running away.
        l.Heavens(l.R.R(0.4f, 0.46f), 0.3f);
        l.Water((x, y) => true, 0.8f, 0.7f);
        byte ice = l.C.Mat("floes", Ramps.Snow, Edge.Contour, 8, bg: 1.4f);
        float o = l.R.R(0, 100), gap = l.R.R(0.2f, 0.3f), vx = l.Vx;
        float side = WoodsColdKit.Side(l, l.W / 2f);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float d = l.DepthAt(y);
            if (d <= 0) return;
            float dy = MathF.Max(0.4f, y - l.Horizon), z = (l.H - l.Horizon) / dy;
            var (d1, d2, id) = l.N.Voronoi(o + (x - vx) / dy * 1.5f, z * 0.9f);
            float edge = d2 - d1;
            if (edge < gap || ((id >> 4) & 7) == 0) return;         // a lead, or a plate gone
            float rim = edge < gap + 0.07f ? 0.3f : 0;
            float tilt = (((id >> 8) & 0xFF) / 255f - 0.5f) * side;
            p.M = ice; p.L = (0.5f + 0.35f * tilt + 0.2f + rim) * (0.35f + 0.7f * l.Li.K);
            (p.Y, p.P) = l.Li.Tint(0.1f + 0.4f * MathF.Max(0, tilt), 0.2f);
        });
        if (l.R.Chance(0.5f)) { Kit.Some(l, Kit.Seal, 2, 0.4f, 0.8f, 0.5f); l.Notes.Add("seals hauled out"); }
        l.Near("▬═", 0.15f, 0.9f, 0.02f, 0.25f, rows: 2);
    }
}

public sealed class HummockArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Snowfield(l, GroundKind.Snow, ReliefKind.None);
        WoodsColdKit.Crests(l, GroundKind.Snow, 1.3f, 0.7f, 0.55f);
        // Pressure ridges: where the floes met, slabs of ice thrown up on edge.
        for (int k = 0; k < 2; k++)
        {
            float d = k == 0 ? l.R.R(0.15f, 0.25f) : l.R.R(0.5f, 0.6f), b = l.YAt(d), h = (k == 0 ? 4f : 10f) * l.K;
            float o = l.R.R(0, 100), sk = l.R.R(-0.08f, 0.08f) * l.H;
            l.Blocks(x => b + sk * (x / l.W - 0.5f) - h * (0.3f + 0.7f * l.N.Ridged(o + x * 0.12f / l.K, 1, 3)),
                b + sk * 0.5f + 1, k == 0 ? 1.6f : 2.4f, ice: true);
        }
        float side = l.R.Chance(0.5f) ? -1 : 1;
        WoodsColdKit.Line(l, l.Vx + side * l.W * 0.5f, l.Vx, 9, 4, 0.25f, 0.2f, 0.35f);
        l.Scatter("▪·", 0.04f, 0.75f, 0, 0.3f, 0.6f, 1f, tag: "ice rubble");
        l.Notes.Add("pressure ridges");
    }
}

public sealed class BrashArt : LandArt
{
    // A sea choked with broken ice: small plates crowding to the horizon in perspective, black
    // water showing between, the light lying in a glittering band across it.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.4f, 0.46f), 0.4f);
        l.Water((x, y) => true, 0.8f, 0.4f);
        byte ice = l.C.Mat("brash", Ramps.Ice, Edge.None, 8, bg: 1.3f);
        float o = l.R.R(0, 100), vx = l.Vx, side = WoodsColdKit.Side(l, l.W / 2f);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            if (y <= l.Horizon + 0.3f) return;
            float dy = y - l.Horizon, z = (l.H - l.Horizon) / dy;
            var (d1, d2, id) = l.N.Voronoi(o + (x - vx) / dy * 3.2f, z * 2.2f);
            if (d2 - d1 < 0.22f || (id & 3) == 0) return;
            float tilt = (((id >> 8) & 0xFF) / 255f - 0.5f) * side;
            p.M = ice; p.L = (0.45f + 0.4f * tilt + 0.25f) * (0.35f + 0.7f * l.Li.K);
            (p.Y, p.P) = l.Li.Tint(0.15f + 0.5f * MathF.Max(0, tilt), 0.25f);
        });
        var bands = WoodsColdKit.Bands(l, 0.5f, 0.5f, 3f);
        WoodsColdKit.Lay(l, (x, y) => 0.45f + 0.7f * bands(x, y), l.Horizon, l.H, 0.5f, 0.6f, 1.2f);
        l.Near("▪■▬=", 0.3f, 0.85f, 0.03f, 0.3f);
        l.Notes.Add("brash ice");
    }
}

public sealed class IcefootArt : LandArt
{
    // The ice foot: a shelf of ice frozen to the shore, its edge a lit step running away along the
    // coast, the open sea dark beyond it with floes adrift.
    protected override void Compose(Land l)
    {
        Kit.Coast(l, GroundKind.Ice, 0.45f, 0.6f, ReliefKind.Crags, frozen: false);
        WoodsColdKit.Crests(l, GroundKind.Snow, 1.5f, 0.4f, 0.5f, l.YAt(0.45f) + 1);
        // the shelf's lip: a bright edge with its dark face under it, along the water's line
        float o = l.R.R(0, 100);
        byte lip = l.C.Mat("ice lip", Ramps.Ice, Edge.Contour, 9, bg: 1.3f);
        float e0 = l.YAt(0.45f);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float e = e0 + (l.N.Fbm(o + x * 0.12f, 3, 3) - 0.5f) * 3 * l.K;
            if (y < e - 0.4f || y > e + 1.4f * l.K) return;
            bool top = y < e + 0.3f;
            p.M = lip; p.L = (top ? 0.95f : 0.18f) * (0.35f + 0.7f * l.Li.K); (p.Y, p.P) = l.Li.Tint(top ? 0.2f : 0, top ? 0.15f : 0.6f);
        }, 0, e0 - 3 * l.K, l.W, e0 + 4 * l.K);
        l.Scatter("▪▬", 0.08f, 0.8f, 0, 0.3f, 0.1f, 0.42f, tag: "floes");
        l.Near("~-=", 0.25f, 0.85f, 0.05f, 0.25f);
        l.Notes.Add("the ice foot");
    }
}

// ── Dry country ──

public sealed class DuneArt : LandArt
{
    // Dunes to the end of the world: crest behind crest, each with its lit face gold and its slip
    // face in deep shade, and a line of tracks going over them.
    protected override void Compose(Land l)
    {
        Kit.Desert(l, GroundKind.Sand, ReliefKind.Dunes, 6);
        WoodsColdKit.Crests(l, GroundKind.Sand, 0.8f, 1.1f, 0.8f, -1, 0.95f);
        // One great dune across the middle distance and a lesser one nearer, off to a side: the
        // crests on the ground run up to them.
        var dunes = new List<(float x, float d, float w, float h)>();
        for (int i = 0; i < 2; i++) dunes.Add((l.R.R(0, l.W), l.R.R(0.3f, 0.8f), l.R.R(14, 24), l.R.R(4, 7)));
        var (gx, _, _, _) = dunes[0];
        l.Dune(gx, 0.18f, 46, 11);
        var (nx, nd, nw, nh) = dunes[1];
        l.Dune(nx < l.W / 2 ? l.W * 0.08f : l.W * 0.92f, 0.62f + nd * 0.3f, nw * 1.2f, nh * 1.4f);
        if (l.R.Chance(0.5f))
        {
            l.Herd(new[] { " _/\\_", "/|  |\\" }, l.R.I(3, 6), l.W * 0.2f, l.W * 0.8f, 0.03f, 0.08f, 0.15f, 0.2f, 0);
            l.Notes.Add("a caravan on the crests");
        }
        float x0 = l.W * l.R.R(0.3f, 0.7f), vx = l.Vx;
        for (int k = 0; k < 30; k++)
        {
            float t = MathF.Pow(0.88f, k), y = l.Horizon + (l.H + 0.5f - l.Horizon) * t;
            if (y < l.Horizon + 0.6f) break;
            float x = vx + (x0 - vx) * t + MathF.Sin(k * 0.5f) * 3 * t * l.K;
            l.C.Stamp((int)x, (int)y, t > 0.4f ? '•' : '·', 0.3f + 0.15f * l.Li.K, 0.2f, 0.85f);
        }
        l.Near("~∙·", 0.25f, 0.85f, 0.9f);
    }
}

public sealed class RegArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Desert(l, GroundKind.Gravel, ReliefKind.Mesas, 4);
        // The stone pavement swept bare by the wind, a line of cairns marking the way over it.
        var bands = WoodsColdKit.Bands(l, 0.6f, 0.8f, 2f);
        WoodsColdKit.Lay(l, (x, y) => 0.4f + 0.7f * bands(x, y), l.Horizon, l.H, 0.4f, 0.85f);
        if (l.R.Chance(0.5f)) { l.Butte(l.W * l.R.R(0.2f, 0.8f), 0.03f, 10, 6); l.Notes.Add("a lone butte"); }
        float vx = l.Vx, x0 = vx + (l.R.Chance(0.5f) ? -1 : 1) * l.W * l.R.R(0.25f, 0.45f);
        for (int k = 6; k >= 0; k--)
        {
            float t = MathF.Pow(0.62f, k + 0.4f), d = t * 0.95f;
            l.Cairn(vx + (x0 - vx) * t, d, 0.9f);
        }
        for (int i = 0; i < 3; i++) l.Boulder(l.R.R(0, l.W), l.R.R(0.25f, 0.95f), l.R.R(0.4f, 0.8f), y: 0.35f);
        l.Scatter("oO°·", 0.08f, 0.55f, 0.25f, 0, 0.2f, 1f, tag: "stones");
        l.Near("oO°", 0.3f, 0.7f, 0.5f);
        l.Mist(0.12f);   // the shimmer
        l.Notes.Add("cairns over the reg");
    }
}

public sealed class PanArt : LandArt
{
    // The salt pan: white plates to a horizon that shivers in a mirage, the far range floating on
    // it, and a lone track running straight away across the white.
    protected override void Compose(Land l)
    {
        Kit.Desert(l, GroundKind.Salt, ReliefKind.Mountains, 3);
        float vx = l.Vx;
        var bands = WoodsColdKit.Bands(l, 0.5f, 0.6f, 2f);
        WoodsColdKit.Lay(l, (x, y) => 0.5f + 0.6f * bands(x, y), l.Horizon, l.H, 0.5f, 0.45f, 1.15f);
        // the mirage: the sky lying on the ground just under the horizon
        var (sl, sy, sp) = l.Far(0.9f);
        float o = l.R.R(0, 100);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float t = (y - l.Horizon) / (2.5f * l.K);
            if (t < 0 || t > 1) return;
            float k = (1 - t) * (0.6f + 0.4f * l.N.Fbm(o + x * 0.2f, y * 2, 2));
            p.L += (sl - p.L) * k; p.Y += (sy - p.Y) * k; p.P += (sp - p.P) * k;
        }, 0, l.Horizon, l.W, l.Horizon + 3 * l.K);
        var track = l.River(vx, l.W * l.R.R(0.35f, 0.65f), 0.5f, 7, 0.5f);
        WoodsColdKit.Lay(l, (x, y) => track(x, y) ? 0.25f : 1f, l.Horizon, l.H, 0.35f, 0.3f, 1f);
        l.Near("=-·", 0.2f, 0.85f, 0.1f, 0.15f, where: (x, y) => !track(x, y));
        l.Notes.Add("a track across the salt");
    }
}
