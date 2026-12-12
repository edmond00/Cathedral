#nullable disable
namespace Cathedral.Game.AreaArt;

// Ice and snow; and the dry country, which is drawn with the same few strokes.

public sealed class IceArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Snowfield(l, GroundKind.Ice, ReliefKind.Mountains, 4);
        l.Scatter("─═", 0.03f, 0.7f, 0, 0.4f, 0.3f, 1f, tag: "cracks");
    }
}

public sealed class NeveArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Snowfield(l, GroundKind.Snow, ReliefKind.Peaks, 10, 0.32f);
        l.Scatter("~-", 0.05f, 0.6f, 0, 0.25f, 0.2f, 1f, tag: "sastrugi");
    }
}

public sealed class SnoutArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Gravel, ReliefKind.IceWall, 12, horizon: 0.36f);
        l.Water(l.River(l.W * l.R.R(0.4f, 0.6f), l.W * l.R.R(0.3f, 0.7f), 2, 10, 5), 0.4f);
        l.Boulders(4, 0.3f, 1f, 0.8f);
    }
}

public sealed class IcefallArt : LandArt
{
    protected override void Compose(Land l)
    {
        // The glacier tumbling down a step: seracs heaped on seracs up to the sky.
        l.Heavens(l.R.R(0.14f, 0.2f), 0.3f);
        l.Relief(ReliefKind.IceWall, 6, 0.3f);
        l.Ground(GroundKind.Snow);
        float o = l.R.R(0, 100);
        l.Blocks(x => l.Horizon + (l.N.Fbm(o + x * 0.08f, 1, 3) - 0.5f) * 4 * l.K, l.YAt(0.75f), 3.2f, ice: true);
        l.Scatter("·.", 0.05f, 0.7f, 0, 0.3f, 0.75f, 1f, tag: "ice dust");
    }
}

public sealed class CrevasseArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Snowfield(l, GroundKind.Snow, ReliefKind.Peaks, 7);
        // The crack opening towards the feet, its blue walls going down into the dark.
        float fx = l.W * l.R.R(0.35f, 0.65f), nx = l.W * l.R.R(0.3f, 0.7f), o = l.R.R(0, 100);
        bool bridge = l.R.Chance(0.4f);
        float bridgeAt = l.R.R(0.35f, 0.55f);
        byte ice = l.C.Mat("crevasse", Ramps.Ice, Edge.Contour, 9, bg: 1.3f);
        bool sunLeft = l.Sun.x < l.W / 2;
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float t = l.DepthAt(y);
            if (t <= 0) return;
            float c = fx + (nx - fx) * t + (l.N.Fbm(o + y * 0.2f, 1, 3) - 0.5f) * 6 * l.K * t;
            float hw = 0.25f + t * t * 9 * l.K;
            float u = (x - c) / hw;
            if (MathF.Abs(u) > 1) return;
            if (bridge && MathF.Abs(t - bridgeAt) < 0.035f) return;   // a bridge of snow across it
            // The wall facing the light is pale near the lip and darkens with depth; the far wall is in shadow.
            bool litWall = sunLeft ? u > 0 : u < 0;
            float depth = 1 - MathF.Abs(u);
            float lum = (litWall ? 0.75f : 0.35f) * MathF.Pow(1 - depth, 1.6f);
            p.M = ice; p.L = lum * l.Li.K + 0.02f; p.Y = 0; p.P = MathF.Max(l.Li.P, 0.35f + 0.3f * depth);
        });
        if (bridge) l.Notes.Add("a snow bridge");
        for (int i = 0; i < 3; i++)
        {
            float d = l.R.R(0.15f, 0.9f), sk = l.R.R(-0.2f, 0.2f), x0 = l.R.R(0, l.W);
            l.Water((x, y) => MathF.Abs(x - x0) < 12 * l.K && MathF.Abs(l.DepthAt(y) - d - sk * (x - x0) / l.W) < 0.006f + 0.01f * d, 0.9f, 0.95f);
        }
    }
}

public sealed class SnowpackArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Snowfield(l, GroundKind.Snow, l.R.Chance(0.5f) ? ReliefKind.Mountains : ReliefKind.Hills, 5);
        l.Scatter("·.", 0.03f, 0.7f, 0, 0.3f, 0.4f, 1f, tag: "tracks");
        if (l.R.Chance(0.4f)) l.Fall(true, 0.03f);
    }
}

public sealed class DriftArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Snowfield(l, GroundKind.Snow, ReliefKind.Hills, 3);
        for (int i = 0; i < 6; i++) l.Mound(l.R.R(0, l.W), l.R.R(0.2f, 0.95f), l.R.R(8, 16), l.R.R(2, 4), GroundKind.Snow, 0.3f);
        l.Fall(true, 0.04f);
    }
}

public sealed class BergArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.4f, 0.46f), 0.3f);
        l.Water((x, y) => true, 0.5f);
        // One great berg out on the water, a lesser one far off, ice bits rocking near.
        bool tabular = l.R.Chance(0.5f);
        l.Berg(l.W * l.R.R(0.65f, 0.9f), 0.04f, 24, 14, !tabular);
        l.Berg(l.W * l.R.R(0.3f, 0.6f), 0.18f, l.R.R(34, 46), l.R.R(18, 26), tabular);
        l.Scatter("▪▬", 0.04f, 0.8f, 0, 0.3f, 0.55f, 1f, tag: "bergy bits");
        l.Notes.Add(tabular ? "a tabular berg" : "a broken berg");
        l.Birds(2, 0.3f, 0.6f);
    }
}

public sealed class FloeArt : LandArt
{
    protected override void Compose(Land l)
    {
        // Plates of ice adrift on black water, the leads between them opening.
        l.Heavens(l.R.R(0.4f, 0.46f), 0.3f);
        l.Water((x, y) => true, 0.8f, 0.7f);
        byte ice = l.C.Mat("floes", Ramps.Snow, Edge.Contour, 8, bg: 1.4f);
        float o = l.R.R(0, 100), gap = l.R.R(0.18f, 0.3f);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float d = l.DepthAt(y);
            if (d <= 0) return;
            float z = 1 / (d + 0.12f);
            var (d1, d2, id) = l.N.Voronoi(o + x * 0.035f * z, y * 0.16f * z);
            float edge = d2 - d1;
            if (edge < gap || ((id >> 4) & 7) == 0) return;         // a lead, or a plate gone
            float rim = edge < gap + 0.08f ? 0.25f : 0;
            p.M = ice; p.L = (0.55f + 0.25f * (((id >> 8) & 0xFF) / 255f) + rim) * (0.35f + 0.7f * l.Li.K);
            (p.Y, p.P) = l.Li.Tint(0.02f, 0.2f);
        });
        if (l.R.Chance(0.5f)) { Kit.Some(l, Kit.Seal, 2, 0.4f, 0.8f, 0.5f); l.Notes.Add("seals hauled out"); }
    }
}

public sealed class HummockArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Snowfield(l, GroundKind.Snow, ReliefKind.None);
        // Pressure ridges: where the floes met, slabs of ice thrown up on edge.
        for (int k = 0; k < 2; k++)
        {
            float d = k == 0 ? l.R.R(0.15f, 0.25f) : l.R.R(0.5f, 0.6f), b = l.YAt(d), h = (k == 0 ? 4f : 10f) * l.K;
            float o = l.R.R(0, 100), sk = l.R.R(-0.08f, 0.08f) * l.H;
            l.Blocks(x => b + sk * (x / l.W - 0.5f) - h * (0.3f + 0.7f * l.N.Ridged(o + x * 0.12f / l.K, 1, 3)),
                b + sk * 0.5f + 1, k == 0 ? 1.6f : 2.4f, ice: true);
        }
        l.Scatter("▪·", 0.04f, 0.75f, 0, 0.3f, 0.6f, 1f, tag: "ice rubble");
    }
}

public sealed class BrashArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.4f, 0.46f), 0.4f);
        l.Water((x, y) => true, 0.8f, 0.4f);
        l.Scatter("▪■▬=", 0.25f, 0.8f, 0, 0.3f, 0.05f, 1f, tag: "ice rubble");
    }
}

public sealed class IcefootArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Coast(l, GroundKind.Ice, 0.45f, 0.6f, ReliefKind.Crags, frozen: false);
        l.Scatter("▪▬", 0.08f, 0.8f, 0, 0.3f, 0.1f, 0.45f, tag: "floes");
    }
}

// ── Dry country ──

public sealed class DuneArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Desert(l, GroundKind.Sand, ReliefKind.Dunes, 6);
        for (int i = 0; i < 3; i++) l.Mound(l.R.R(0, l.W), l.R.R(0.3f, 0.8f), l.R.R(14, 24), l.R.R(4, 7), GroundKind.Sand, 0.4f);
    }
}

public sealed class RegArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Desert(l, GroundKind.Gravel, ReliefKind.Mesas, 3);
        // The stone pavement swept bare by the wind, and the few stones it has carved.
        for (int i = 0; i < 4; i++) l.Boulder(l.R.R(0, l.W), l.R.R(0.25f, 0.95f), l.R.R(0.4f, 0.9f), y: 0.35f);
        if (l.R.Chance(0.5f)) { l.Butte(l.W * l.R.R(0.2f, 0.8f), 0.03f, 10, 6); l.Notes.Add("a lone butte"); }
        l.Scatter("oO°·", 0.1f, 0.55f, 0.25f, 0, 0.2f, 1f, tag: "stones");
        l.Mist(0.15f);   // the shimmer
    }
}

public sealed class PanArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Desert(l, GroundKind.Salt, ReliefKind.Mountains, 2);
        l.Mist(0.2f);   // the shimmer over the white
    }
}
