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
        l.Heavens(l.R.R(0.18f, 0.24f), 0.3f);
        l.Relief(ReliefKind.IceWall, 10, 0.3f);
        l.Ground(GroundKind.Ice);
        for (int i = 0; i < 9; i++) l.Mound(l.R.R(0, l.W), l.R.R(0.1f, 0.9f), l.R.R(3, 6), l.R.R(4, 8), GroundKind.Ice, 1f);
    }
}

public sealed class CrevasseArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Snowfield(l, GroundKind.Snow, ReliefKind.Peaks, 7);
        for (int i = 0; i < 5; i++)
        {
            float d = 0.15f + i * 0.18f, sk = l.R.R(-0.15f, 0.15f);
            l.Water((x, y) => MathF.Abs(l.DepthAt(y) - d - sk * (x / l.W - 0.5f)) < 0.012f + 0.02f * d, 0.9f, 0.95f);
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
        l.Heavens(l.R.R(0.42f, 0.48f), 0.3f);
        l.Water((x, y) => true, 0.5f);
        l.Ground(GroundKind.Snow, l.YAt(0.45f), (x, y) => MathF.Abs(x - l.W * 0.5f) < 6 + (y - l.YAt(0.45f)) * 3);
        l.Mound(l.W * l.R.R(0.2f, 0.4f), 0.15f, 8, 6, GroundKind.Ice, 0.8f);
    }
}

public sealed class FloeArt : LandArt
{
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.4f, 0.46f), 0.3f);
        l.Ground(GroundKind.Ice);
        float o = l.R.R(0, 100);
        l.Water((x, y) =>
        {
            float d = l.DepthAt(y), z = 1 / (d + 0.1f);
            var (d1, d2, _) = l.N.Voronoi(o + x * 0.12f * z * 0.3f, y * 0.5f * z * 0.3f);
            return d2 - d1 < 0.12f;
        }, 0.9f, 0.6f);
        if (l.R.Chance(0.5f)) Kit.Some(l, Kit.Seal, 2, 0.4f, 0.8f, 0.5f);
    }
}

public sealed class HummockArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Snowfield(l, GroundKind.Ice, ReliefKind.None);
        for (int i = 0; i < 12; i++) l.Mound(l.W * (i / 12f) + l.R.R(-2, 2), 0.5f + l.R.R(-0.05f, 0.05f), l.R.R(2, 5), l.R.R(3, 6), GroundKind.Ice, 1.2f);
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
        l.Scatter("oO°·", 0.1f, 0.55f, 0.25f, 0, 0.2f, 1f, tag: "stones");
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
