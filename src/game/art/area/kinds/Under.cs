#nullable disable
namespace Cathedral.Game.AreaArt;

// Under the ground: caves, mines, and the dug rooms of buildings.

public sealed class GrottoArt : HollowArt
{
    protected override void Compose(Hollow h)
    {
        Kit.Cave(h, FloorKind.Water, WallKind.Rock, 0.9f, HollowLight.Glow, HollowLight.Mouth);
        h.Dripstone(26);
        h.Specks("◊♦'^", 0.02f, false, 0.0f, 0.7f, glow: h.Lit == HollowLight.Glow);
    }
}

public sealed class ChamberArt : HollowArt
{
    protected override void Compose(Hollow h)
    {
        h.A *= 1.2f; h.B *= 1.1f; h.ZMax = h.R.R(3.5f, 5);
        Kit.Cave(h, FloorKind.Rock, WallKind.Rock, 0.7f, HollowLight.Lamp, HollowLight.Shaft, HollowLight.Glow);
        h.Dripstone(14);
        h.Specks("¤•", 0.01f, false, 0.6f, 0.1f);
    }
}

public sealed class ShaftArt : HollowArt
{
    // A mine's main shaft: squared, timbered, a lamp hung down it.
    protected override void Compose(Hollow h)
    {
        h.Ragged = 0.15f; h.Roof = 0.8f; h.Lit = HollowLight.Lamp; h.LampZ = h.R.R(1.6f, 3);
        h.Passage(WallKind.Rock, FloorKind.Earth, 1f);
        h.Specks("¤", 0.008f, false, 0.6f, 0.1f);
    }
}

public sealed class SeamArt : HollowArt
{
    protected override void Compose(Hollow h)
    {
        h.Ragged = 0.35f; h.Roof = 2.2f; h.B *= 0.7f; h.Lit = HollowLight.Lamp;
        h.Passage(WallKind.Rock, FloorKind.Earth, 0.6f);
        h.Specks("▬═■", 0.08f, false, 0.0f, 0.1f);   // the black band in the rock
    }
}

public sealed class GalleryArt : LandArt
{
    // A timber stage on a crag's head: planks out over the drop.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.4f, 0.5f), 0.35f);
        l.Relief(ReliefKind.Mountains, 5, 0.05f);
        l.Ground(GroundKind.Leaves, null, null, 0.8f);
        l.Mist(0.3f, l.Horizon);
        l.Relief(ReliefKind.Treeline, 3, 0.3f, baseY: l.H * 0.75f);
        var plank = l.C.Mat("planks", Ramps.Wood, Edge.Contour, 10);
        float y0 = l.H * 0.78f;
        l.C.Paint((float x, float y, ref Px p) =>
        {
            if (y < y0) return;
            p.M = plank; p.L = (0.25f + 0.25f * l.N.Value(MathF.Floor(x / (3 * l.K)), 3) + (((int)(x / (3 * l.K))) % 2) * 0.05f) * l.Li.K + 0.05f; (p.Y, p.P) = l.Li.Tint(0.4f, 0.05f);
        }, 0, y0);
        l.Fence(-1, 0.6f, l.W + 1, 0.62f, 12, 1.4f);
        l.Birds(3, 0.3f, 0.6f);
    }
}

public sealed class SinkholeArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Grass, ReliefKind.Treeline, 4);
        // The ground fallen in: the far wall of the shaft lit down to where the dark takes it.
        float cx = l.W * l.R.R(0.42f, 0.58f), cy = l.YAt(0.55f), rx = 18 * l.K, ry = 5.5f * l.K, o = l.R.R(0, 100);
        byte rock = l.C.Mat("sink wall", Ramps.Rock, Edge.Contour, 9, bg: 1.2f);
        Func<float, float, float> rim = (x, y) =>
        {
            float u = (x - cx) / rx, v = (y - cy) / ry;
            float rag = (l.N.Fbm(o + MathF.Atan2(v, u) * 2, 1, 3) - 0.5f) * 0.35f;
            return u * u + v * v - (1 + rag);
        };
        l.C.Paint((float x, float y, ref Px p) =>
        {
            if (rim(x, y) > 0) return;
            float v = (y - cy) / ry, u = (x - cx) / rx;
            float top = -MathF.Sqrt(MathF.Max(0, 1 - u * u));                // the far rim at this column
            float down = (v - top) / 1.5f;                                   // how far down the wall
            var (d1, d2, _) = l.N.Voronoi(o + x / (3 * l.K), y / (1.3f * l.K));
            float lum = MathF.Pow(MathF.Max(0, 1 - down * 0.85f), 1.5f);
            lum *= 0.5f + 0.4f * Math.Clamp((d2 - d1) * 4, 0, 1);
            p.M = rock; p.L = lum * l.Li.K + 0.01f; (p.Y, p.P) = l.Li.Tint(0.05f, 0.25f);
        }, cx - rx * 1.4f, cy - ry * 1.4f, cx + rx * 1.4f, cy + ry * 1.4f);
        l.Scatter("|¦'", 0.12f, 0.45f, 0.15f, 0.1f, 0.4f, 0.6f, (x, y) => { float r = rim(x, y); return r < 0 && r > -0.35f && y < cy; }, "roots hanging");
        l.Scatter("♣%", 0.1f, 0.5f, 0.2f, 0, 0.3f, 1f, (x, y) => rim(x, y) > 0.05f, "ferns at the lip");
    }
}

public sealed class ColonyArt : HollowArt
{
    protected override void Compose(Hollow h)
    {
        Kit.Cave(h, FloorKind.Earth, WallKind.Rock, 0.85f, HollowLight.Mouth);
        h.Specks("^v", 0.06f, false, 0.0f, 0.4f);   // the roosting bats
        h.Specks("·:", 0.08f, true, 0.2f, 0.1f);    // guano
    }
}

public sealed class FlowstoneArt : HollowArt
{
    protected override void Compose(Hollow h)
    {
        h.A *= 1.15f; h.ZMax = h.R.R(4, 6);
        Kit.Cave(h, FloorKind.Water, WallKind.Rock, 0.5f, HollowLight.Lamp, HollowLight.Glow);
        h.Dripstone(40);
        h.Specks("≈~", 0.04f, false, 0.4f, 0.2f);
    }
}

public sealed class PitArt : HollowArt
{
    protected override void Compose(Hollow h)
    {
        h.ZMax = h.R.R(2.5f, 3.5f); h.Vy = h.H * 0.65f;
        Kit.Cave(h, FloorKind.Earth, WallKind.Rock, 0.8f, HollowLight.Shaft);
        h.Specks("¬°∩", 0.05f, true, 0.2f, 0.2f);
    }
}

public sealed class SeaCaveArt : HollowArt
{
    protected override void Compose(Hollow h)
    {
        Kit.Cave(h, FloorKind.Water, WallKind.Rock, 0.9f, HollowLight.Mouth);
        h.Specks("~-", 0.06f, true, 0.1f, 0.3f);
        h.Specks("°@", 0.01f, false, 0.2f, 0.3f);    // limpets and anemones
    }
}

public sealed class CenoteArt : HollowArt
{
    protected override void Compose(Hollow h)
    {
        h.A *= 1.3f; h.B *= 1.2f; h.ZMax = h.R.R(3, 4);
        Kit.Cave(h, FloorKind.Water, WallKind.Rock, 0.6f, HollowLight.Shaft);
        h.Dripstone(10);
        h.Specks("|¦", 0.02f, false, 0.2f, 0.1f);   // roots hanging in from above
    }
}

public sealed class AlcoveArt : HollowArt
{
    protected override void Compose(Hollow h)
    {
        h.ZMax = h.R.R(2, 3); h.A *= 0.9f;
        Kit.Cave(h, FloorKind.Rock, WallKind.Rock, 0.8f, HollowLight.Mouth, HollowLight.Lamp);
        h.Specks("·,", 0.03f, true, 0.2f, 0.1f);
    }
}

public sealed class EntranceArt : HollowArt
{
    protected override void Compose(Hollow h)
    {
        h.A *= 1.2f; h.B *= 1.15f; h.ZMax = h.R.R(3, 4.5f);
        Kit.Cave(h, FloorKind.Earth, WallKind.Rock, 0.8f, HollowLight.Mouth);
        h.Dripstone(8);
        h.Specks("ψ'", 0.03f, true, 0.2f, 0.05f);    // what grows in the daylight
    }
}

public sealed class CryptArt : HollowArt
{
    protected override void Compose(Hollow h)
    {
        h.Ragged = 0.05f; h.Roof = 0.7f; h.Lit = HollowLight.Lamp; h.LampZ = h.R.R(1.5f, 2.5f);
        h.Passage(WallKind.Ashlar, FloorKind.Flags, 0.8f);
        h.Specks("┼†▬", 0.02f, false, 0.1f, 0.3f);   // tombs in the walls
    }
}

public sealed class DungeonArt : HollowArt
{
    protected override void Compose(Hollow h)
    {
        h.Ragged = 0.1f; h.Roof = 0.9f; h.Lit = HollowLight.Lamp; h.LampZ = h.R.R(2, 3.5f);
        h.Passage(WallKind.Ashlar, FloorKind.Straw, 1f);
        h.Specks("#║", 0.03f, false, 0.1f, 0.4f);    // grilles
        h.Specks("o-", 0.02f, true, 0.1f, 0.3f);     // chains
    }
}

public sealed class CellarArt : RoomArt
{
    protected override float Depth => 0.7f;
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Ashlar, FloorKind.Flags, beams: false, vault: true);
        r.Lamp(r.XAt(r.R.R(0.3f, 0.7f), 0.3f), 0.3f, 0.4f);
        for (int i = 0; i < 5; i++) Kit.Put(r, Props.Barrel, 0.08f + i * 0.21f, 0.15f, 6, 6);
        Kit.Put(r, Props.Barrel, 0.05f, 0.85f, 7, 7);
        r.Shelves(0.1f, 0.9f, 0.15f, 2, "ô°o", 4);
    }
}

public sealed class CellarwayArt : RoomArt
{
    protected override float Depth => 0.3f;
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Rock, FloorKind.Flags, WallKind.Ashlar, false, true);
        r.Doorway(r.R.R(0.4f, 0.6f), 6, 0.75f, false, true);
        r.Lamp(r.XAt(0.2f, 0.2f), 0.4f, 0.35f);
        // The steps coming down to the viewer.
        for (int i = 0; i < 4; i++) Kit.Put(r, Props.Bench, 0.5f, 0.55f + i * 0.12f, 18, 1.2f, 0.2f, 0.1f);
    }
}

/// <summary>The childhood's place: a memory, which is no place. Darkness, and a few shapes in it.</summary>
public sealed class MemoryArt : AreaArtGenerator
{
    protected override string Draw(Canvas c, Tod tod)
    {
        var m = c.Mat("dark", Ramps.Dark, Edge.None, 1);
        float o = c.Rng.R(0, 100);
        c.Paint((float x, float y, ref Px p) =>
        {
            float dx = (x - c.W * 0.5f) / c.W, dy = (y - c.H * 0.5f) / c.H;
            p.M = m; p.L = 0.08f * MathF.Max(0, 1 - 3 * (dx * dx + dy * dy)) * c.N.Fbm(o + x * 0.1f, y * 0.2f, 3); p.P = 0.5f;
        });
        var r = c.Sub("motes");
        for (int i = 0; i < 12; i++) c.Stamp(r.I(0, c.W), r.I(0, c.H), r.Pick('·', '.', '∙'), r.R(0.2f, 0.5f), 0, 0.5f);
        return "a memory";
    }
}
