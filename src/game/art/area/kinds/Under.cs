#nullable disable
namespace Cathedral.Game.AreaArt;

// Under the ground: caves, mines, and the dug rooms of buildings.

public sealed class GrottoArt : HollowArt
{
    // A pool cave: the passage's water carrying the light of the mouth to the viewer's feet.
    protected override void Compose(Hollow h)
    {
        float side = UnderKit.Side(h);
        int eye = h.R.Chance(0.35f) ? 2 : 1;                       // level, or low and close to the water
        UnderKit.Eye(h, eye, side, 2.4f, 3.2f);
        bool glow = h.R.Chance(0.3f);
        var b = UnderKit.Bore(h, WallKind.Rock, FloorKind.Water, 0.9f, glow ? HollowLight.Glow : HollowLight.Mouth);
        b.Strata = h.R.R(18, 26);
        b.Paint();
        b.Dripstone(16);
        b.Rays();
        b.MouthStars();
        b.Glints("◊♦", 0.01f, false, 0.05f, 0.85f, glow: true);
        b.Lip(eye == 2 ? 1.4f : 1.2f);
        b.Near(Nearest.Stalagmite, side);
        b.Foreground("o°@O", 0.25f);
    }
}

public sealed class ChamberArt : HollowArt
{
    // A great room in the rock: wide and high, lit from one place in it.
    protected override void Compose(Hollow h)
    {
        float side = UnderKit.Side(h);
        h.A *= 1.25f; h.B *= 1.15f;
        UnderKit.Eye(h, 1, side, 3.5f, 5f);
        var b = UnderKit.Bore(h, WallKind.Rock, FloorKind.Rock, 0.75f, HollowLight.Shaft);
        b.Strata = h.R.R(14, 20); b.Ledges = 1.1f;
        b.ShaftZ = h.ZMax * h.R.R(0.4f, 0.55f);
        b.Paint();
        b.ShaftColumn();
        b.Dripstone(18);
        b.Rays();
        b.Glints("¤•", 0.006f, false, 0.6f, 0.1f);
        b.Near(Nearest.Boulder, side);
        b.Foreground("o.°", 0.2f);
    }
}

public sealed class ShaftArt : HollowArt
{
    // A mine's main way: squared and timbered, rails to the dark, a lamp hung down it.
    protected override void Compose(Hollow h)
    {
        float side = UnderKit.Side(h);
        h.Roof = 0.8f;
        UnderKit.Eye(h, h.R.Chance(0.4f) ? 2 : 1, side, 3f, 4f);   // down the middle, or off to a side
        h.LampZ = h.R.R(2.2f, 3.4f);
        var b = UnderKit.Bore(h, WallKind.Rock, FloorKind.Earth, 0.15f, HollowLight.Lamp);
        b.Strata = h.R.R(26, 34); b.Ledges = 2.2f;
        b.Rails = 0.3f;
        UnderKit.Timbers(b, h.R.R(1.5f, 2f), 1.25f);
        b.Paint();
        b.LampGlyph();
        b.Glints("¤", 0.006f, false, 0.6f, 0.1f);
        b.Foreground(".,°", 0.2f);
    }
}

public sealed class SeamArt : HollowArt
{
    // A low working along the coal: the black band in both walls, glittering where the lamp is.
    protected override void Compose(Hollow h)
    {
        float side = UnderKit.Side(h);
        h.Roof = 2.2f; h.B *= 0.75f; h.A *= 1.1f;
        UnderKit.Eye(h, 1, side, 3f, 4.5f);
        h.LampZ = h.R.R(1.6f, 2.6f);
        var b = UnderKit.Bore(h, WallKind.Rock, FloorKind.Earth, 0.35f, HollowLight.Lamp);
        b.LampX = side * 0.45f;
        b.Strata = h.R.R(7, 10); b.Ledges = 0.6f; b.Fill = 0.97f; b.Masses = 0.3f;
        b.SeamY0 = h.R.R(-0.4f, -0.2f); b.SeamY1 = b.SeamY0 + h.R.R(0.5f, 0.7f);
        UnderKit.Timbers(b, h.R.R(1.6f, 2.2f), 1.5f, props: true);
        b.Paint();
        b.LampGlyph();
        b.Foreground("▬■.", 0.3f, 2, 0.1f, 0.2f);
        h.Notes.Add("a coal seam");
    }
}

public sealed class ColonyArt : HollowArt
{
    // The bats' cave: their wings black against the mouth, their dung on the floor.
    protected override void Compose(Hollow h)
    {
        float side = UnderKit.Side(h);
        UnderKit.Eye(h, 1, side, 2.4f, 3.2f);
        var b = UnderKit.Bore(h, WallKind.Rock, FloorKind.Earth, 0.85f, HollowLight.Mouth);
        b.Strata = h.R.R(16, 24);
        b.Paint();
        b.Dripstone(10);
        b.Rays();
        b.MouthStars();
        b.Glints("^v", 0.05f, false, 0.0f, 0.35f, zMin: 1.2f);   // the roosting bats
        b.Glints("·:", 0.08f, true, 0.2f, 0.1f);                  // guano
        b.Flyers(h.R.I(14, 24));
        b.Lip(1.2f);
        b.Near(Nearest.Stalagmite, side);
        b.Foreground(":·.", 0.3f);
        h.Notes.Add("bats");
    }
}

public sealed class FlowstoneArt : HollowArt
{
    // Stone poured like wax: pools held in steps, a forest of dripstone over them.
    protected override void Compose(Hollow h)
    {
        float side = UnderKit.Side(h);
        h.A *= 1.15f;
        UnderKit.Eye(h, 1, side, 3.5f, 5f);
        h.LampZ = h.ZMax * h.R.R(0.4f, 0.6f);
        var b = UnderKit.Bore(h, WallKind.Rock, FloorKind.Water, 0.5f, h.R.Chance(0.6f) ? HollowLight.Lamp : HollowLight.Glow);
        b.Drapes = h.R.R(2.2f, 3.2f); b.Fill = 0.7f;
        b.Terraces = true; b.LampX = h.R.R(-0.4f, 0.4f); b.LampY = -0.2f;
        b.Paint();
        b.Dripstone(42);
        b.LampGlyph("i");
        b.Lip(1.15f);
        b.Near(Nearest.Stalagmite, side);
        h.Notes.Add("rimstone pools");
    }
}

public sealed class PitArt : HollowArt
{
    // A drop in the floor of a cave, daylight falling into it from a hole far up.
    protected override void Compose(Hollow h)
    {
        float side = UnderKit.Side(h);
        UnderKit.Eye(h, h.R.Chance(0.6f) ? 2 : 1, side, 2.5f, 3.5f);
        var b = UnderKit.Bore(h, WallKind.Rock, FloorKind.Earth, 0.8f, HollowLight.Shaft);
        b.Strata = h.R.R(16, 22);
        b.ShaftZ = h.ZMax * h.R.R(0.55f, 0.7f); b.ShaftX = h.R.R(-0.15f, 0.15f);
        b.PitR = h.R.R(0.55f, 0.7f);
        b.Paint();
        b.ShaftColumn();
        b.Rays();
        b.Glints("¬°∩", 0.04f, true, 0.2f, 0.2f);
        b.Lip(1.25f);
        b.Near(Nearest.Boulder, side);
        b.Foreground("¬°.", 0.25f);
    }
}

public sealed class SeaCaveArt : HollowArt
{
    // The sea come in under the rock: its horizon in the mouth, its swell running in to the viewer.
    protected override void Compose(Hollow h)
    {
        float side = UnderKit.Side(h);
        UnderKit.Eye(h, 1, side, 2.4f, 3.2f);
        var b = UnderKit.Bore(h, WallKind.Rock, FloorKind.Water, 0.9f, HollowLight.Mouth);
        b.View = Outside.Sea; b.MouthHorizon = h.R.R(-0.05f, 0.2f); b.MouthSize = 0.9f;
        b.Strata = h.R.R(16, 24);
        b.Paint();
        b.Rays();
        b.MouthStars();
        b.Flyers(h.R.I(2, 5), "v^");
        b.Glints("°@", 0.012f, false, 0.2f, 0.4f, zMax: 2.5f);    // limpets and anemones
        b.Lip(1.3f);
        b.Near(Nearest.Boulder, side);
        h.Notes.Add("the sea at the mouth");
    }
}

public sealed class CenoteArt : HollowArt
{
    // A sinkhole's pool: the roof fallen in, the sky's light straight down into deep water.
    protected override void Compose(Hollow h)
    {
        float side = UnderKit.Side(h);
        h.A *= 1.3f; h.B *= 1.2f;
        UnderKit.Eye(h, 1, side, 3f, 4f);
        var b = UnderKit.Bore(h, WallKind.Rock, FloorKind.Water, 0.6f, HollowLight.Shaft);
        b.Strata = h.R.R(14, 20);
        b.ShaftZ = h.ZMax * h.R.R(0.45f, 0.6f);
        b.Paint();
        b.ShaftColumn();
        b.Roots(h.R.I(8, 14));
        b.Rays();
        b.Dripstone(10);
        b.Lip(1.2f);
        b.Near(Nearest.Stalagmite, side, 0.8f);
    }
}

public sealed class AlcoveArt : HollowArt
{
    // A niche off a cave: short, close, a ledge at its back with a light set on it.
    protected override void Compose(Hollow h)
    {
        float side = UnderKit.Side(h);
        h.A *= 0.9f;
        UnderKit.Eye(h, 1, side, 1.8f, 2.6f);
        bool mouth = h.R.Chance(0.35f);
        var b = UnderKit.Bore(h, WallKind.Rock, FloorKind.Rock, 0.8f, mouth ? HollowLight.Mouth : HollowLight.Lamp);
        b.Strata = h.R.R(16, 22); b.FloorAlbedo = 0.55f;
        h.LampZ = h.ZMax * 0.9f; b.LampX = h.R.R(-0.3f, 0.3f); b.LampY = 0.1f;
        byte ledge = b.Mat("ledge", new[] { " ", ".", ":", "=", "▬" }, Edge.Contour, 5);
        if (!mouth) b.Box(ledge, -0.85f, 0.85f, 0.35f, 1f, h.ZMax * 0.95f, h.ZMax * 2);
        b.Paint();
        b.LampGlyph("ı");
        b.Rays();
        b.Glints("·,", 0.03f, true, 0.2f, 0.1f);
        b.Lip(1.1f);
        b.Foreground("o.,", 0.25f);
        h.Notes.Add(mouth ? "a niche open to the day" : "a light on the ledge");
    }
}

public sealed class EntranceArt : HollowArt
{
    // The way in, seen from inside: the day filling a great mouth, the path out to it.
    protected override void Compose(Hollow h)
    {
        float side = UnderKit.Side(h);
        h.A *= 1.2f; h.B *= 1.15f;
        UnderKit.Eye(h, h.R.Chance(0.35f) ? 3 : 1, side, 2f, 2.6f);   // level, or from up the slope
        var b = UnderKit.Bore(h, WallKind.Rock, FloorKind.Earth, 0.8f, HollowLight.Mouth);
        b.MouthSize = 0.95f; b.MouthHorizon = h.R.R(0.15f, 0.4f);
        b.Strata = h.R.R(16, 22);
        b.Paint();
        b.Dripstone(8);
        b.Rays();
        b.MouthStars();
        b.Glints("ψ'", 0.06f, true, 0.3f, 0.05f, zMin: h.ZMax * 0.6f);   // what grows in the daylight
        b.Glints("ψ\"", 0.03f, false, 0.3f, 0.05f, zMin: h.ZMax * 0.7f);
        b.Flyers(h.R.I(1, 4), "v");
        b.Lip(1.35f);
        b.Near(Nearest.Boulder, side, 0.9f);
        b.Foreground(".,'", 0.25f);
    }
}

public sealed class CryptArt : HollowArt
{
    // Vaulted and dressed: the dead shelved in the walls to the far end, a lamp among them.
    protected override void Compose(Hollow h)
    {
        float side = UnderKit.Side(h);
        int v = h.R.Chance(0.5f) ? 2 : h.R.Chance(0.5f) ? 3 : 1;   // a tomb in the aisle, a pillar, or neither
        h.Roof = 0.7f;
        UnderKit.Eye(h, v == 2 ? 2 : 1, side, 3.5f, 4.5f);
        h.LampZ = h.R.R(1.8f, 2.8f);
        var b = UnderKit.Bore(h, WallKind.Ashlar, FloorKind.Flags, 0.05f, HollowLight.Lamp);
        b.LampX = 0; b.LampY = -0.3f;
        float every = h.R.R(1.1f, 1.4f);
        UnderKit.Loculi(b, every);
        if (v == 2) UnderKit.Sarcophagus(b, h.R.R(-0.1f, 0.1f), h.R.R(1.25f, 1.5f));
        b.Paint();
        b.LampGlyph();
        for (float z = 1.15f; z < h.ZMax * 1.6f; z += every)
            foreach (float s in new[] { -0.62f, 0.62f })
                foreach (float y in new[] { 0.3f, -0.32f })
                    b.Mark(s, y, z, z < 2 ? '┼' : '+', 0.2f, 0.1f);
        if (v == 3) b.Near(Nearest.Pillar, side, 1.1f);
        b.Foreground(".,·", 0.15f);
    }
}

public sealed class DungeonArt : HollowArt
{
    // A cell below the keep: bars between the viewer and the passage, straw, a lamp beyond.
    protected override void Compose(Hollow h)
    {
        float side = UnderKit.Side(h);
        bool grating = h.R.Chance(0.3f);
        h.Roof = 0.9f;
        UnderKit.Eye(h, 1, side, 3f, 4f);
        h.LampZ = h.R.R(2, 3.2f);
        var b = UnderKit.Bore(h, WallKind.Ashlar, FloorKind.Straw, 0.1f, grating ? HollowLight.Shaft : HollowLight.Lamp);
        b.ShaftZ = h.ZMax * 0.5f; b.ShaftX = side * 0.5f;
        b.FloorAlbedo = 0.7f;
        b.Paint();
        b.ShaftColumn();
        b.LampGlyph();
        b.Rays();
        b.Glints("o-", 0.02f, true, 0.1f, 0.3f);          // chains
        b.Near(Nearest.Bars, side);
        b.Foreground(",'/\\", 0.3f, 2, 0.6f, 0);
    }
}

public sealed class CellarArt : HollowArt
{
    // The barrels in their rows down both sides of a vault, to a lamp at the end.
    protected override void Compose(Hollow h)
    {
        float side = UnderKit.Side(h);
        int tiers = h.R.Chance(0.3f) ? 2 : 1;
        h.Roof = 0.9f; h.A *= 1.05f;
        UnderKit.Eye(h, h.R.Chance(0.5f) ? 3 : 1, side, 3.5f, 4.5f);
        h.LampZ = h.R.R(2.2f, 3.2f);
        var b = UnderKit.Bore(h, WallKind.Ashlar, FloorKind.Flags, 0.05f, HollowLight.Lamp);
        b.LampX = 0; b.LampY = -0.3f; b.FloorAlbedo = 0.6f;
        UnderKit.Barrels(b, -1, tiers);
        UnderKit.Barrels(b, 1, tiers);
        b.Paint();
        b.LampGlyph();
        b.Foreground(".·", 0.15f);
        h.Notes.Add("barrels");
    }
}

public sealed class CellarwayArt : HollowArt
{
    // The steps up out of the cellar to the door at their head, the day standing in it.
    protected override void Compose(Hollow h)
    {
        float side = UnderKit.Side(h);
        h.Roof = 0.8f; h.A *= 0.8f;
        UnderKit.Eye(h, 1, side, 3f, 3.6f);
        var b = UnderKit.Bore(h, WallKind.Ashlar, FloorKind.Flags, 0.05f, HollowLight.Mouth);
        b.Arch = true; b.View = Outside.Court; b.MouthSize = 1f; b.MouthHorizon = 0.6f;
        UnderKit.Steps(b, h.R.I(6, 9));
        b.Paint();
        b.Rays();
        b.MouthStars();
        h.Notes.Add("steps up to the door");
    }
}

public sealed class GalleryArt : LandArt
{
    // A timber stage built out from a crag's head: its boards running away to the edge, the rails
    // either side closing on the drop, and the valley far below in its mist.
    protected override void Compose(Land l)
    {
        int v = l.R.Chance(0.35f) ? 2 : 1;   // the stage head-on, or seen from one rail
        float side = l.R.Chance(0.5f) ? -1 : 1;
        l.Heavens(v == 2 ? l.R.R(0.3f, 0.36f) : l.R.R(0.4f, 0.46f), 0.35f);
        l.Vx = v == 2 ? l.W * (0.5f + side * l.R.R(0.12f, 0.2f)) : l.W * l.R.R(0.42f, 0.58f);
        l.Relief(ReliefKind.Peaks, 6, 0f, snow: true);
        l.Relief(ReliefKind.Mountains, 4, 0.45f);
        // The valley floor far below, under its mist.
        l.Ground(GroundKind.Grass, null, null, 0.55f);
        l.Mist(0.55f, l.Horizon);
        float d0 = l.R.R(0.3f, 0.42f), y0 = l.YAt(d0);
        float half = l.W * (v == 2 ? 0.5f : 0.62f);
        Func<float, float> left = y => l.Vx + (v == 2 ? -side * 0.15f : -1f) * half * (y - l.Horizon) / (l.H - l.Horizon);
        Func<float, float> right = y => l.Vx + (v == 2 ? side : 1f) * half * (y - l.Horizon) / (l.H - l.Horizon);
        var plank = l.C.Mat("planks", Ramps.Wood, Edge.None, 10, bg: 1.3f);
        var gap = l.C.Mat("plank gaps", new[] { " ", " ", "." }, Edge.Contour, 9);
        float o = l.R.R(0, 100);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float a = MathF.Min(left(y), right(y)), b = MathF.Max(left(y), right(y));
            if (y < y0 || x < a || x > b) return;
            float dy = y - l.Horizon, d = l.DepthAt(y);
            // Boards along the stage to its edge, as the crop's rows to the horizon; their butt
            // joints across them, stepping from board to board.
            float u = (x - l.Vx) / dy * 3.2f / l.K * 0.75f;
            float board = MathF.Floor(u), f = u - board;
            float z = 40 * l.K / dy + board * 0.37f;
            bool seam = f > 0.84f || z - MathF.Floor(z) < 0.05f;
            float wind = 0.8f + 0.3f * MathF.Sin(x * 0.2f / l.K + y * 0.5f / l.K + l.N.Fbm(o + x * 0.05f, y * 0.1f, 3) * 6);
            p.M = seam ? gap : plank;
            p.L = seam ? 0.03f : (0.3f + 0.3f * d + 0.2f * l.N.Value(board * 3.3f, 1) + 0.15f * l.N.Fbm(x * 0.4f, y * 2, 2)) * wind * (0.35f + 0.65f * l.Li.K);
            (p.Y, p.P) = l.Li.Tint(0.6f, 0.03f);
        }, 0, y0, l.W, l.H);
        // The stage's end: a dark beam across it, over nothing.
        var beam = l.C.Mat("stage end", Ramps.Wood, Edge.Box, 11);
        l.C.Rect(beam, MathF.Min(left(y0), right(y0)), y0 - 0.3f, MathF.Max(left(y0), right(y0)), y0 + 0.6f, (x, y) => 0.25f * l.Li.K + 0.05f, 0.4f, 0.05f);
        // The rails, closing on the end of the stage.
        if (v != 2 || side < 0) l.Fence(left(l.H + 3), 1.05f, left(y0), d0, 9, 4.5f);
        if (v != 2 || side > 0) l.Fence(right(l.H + 3), 1.05f, right(y0), d0, 9, 4.5f);
        l.Birds(l.R.I(2, 5), 0.5f, 1.3f);
        l.Notes.Add("a stage over the drop");
    }
}

public sealed class SinkholeArt : LandArt
{
    // The ground fallen in: a round black throat in the grass, its far wall lit down to where the
    // dark takes it, ferns at the near lip.
    protected override void Compose(Land l)
    {
        bool close = l.R.Chance(0.35f);   // seen from back in the grass, or from its lip
        l.Heavens(close ? l.R.R(0.24f, 0.3f) : l.R.R(0.36f, 0.42f), 0.35f);
        l.Relief(ReliefKind.Hills, 3, 0.15f);
        l.Hedge(l.R.R(1.5f, 2.5f));
        l.Copse(false, 0.8f);
        l.Ground(GroundKind.Grass);
        float cx = l.W * l.R.R(0.42f, 0.58f), cy = l.YAt(close ? 0.5f : 0.5f);
        float rx = (close ? 26 : 17) * l.K, ry = (close ? 8.5f : 5f) * l.K;
        float o = l.R.R(0, 100);
        byte rock = l.C.Mat("sink wall", Sky.StrataRamp, Edge.Contour, 9, bg: 1.2f);
        Func<float, float, float> rim = (x, y) =>
        {
            float u = (x - cx) / rx, v2 = (y - cy) / ry;
            float rag = (l.N.Fbm(o + MathF.Atan2(v2, u) * 2, 1, 3) - 0.5f) * 0.35f;
            return u * u + v2 * v2 - (1 + rag);
        };
        l.C.Paint((float x, float y, ref Px p) =>
        {
            if (rim(x, y) > 0) return;
            float v2 = (y - cy) / ry, u = (x - cx) / rx;
            float top = -MathF.Sqrt(MathF.Max(0, 1 - u * u));               // the far rim at this column
            float down = (v2 - top) / 1.4f;                                // how far down the far wall
            // Ledges of rock round the throat, each lit on its lip and dark under it, closing in
            // with depth as the crop's rows do.
            float band = down * 7 + (l.N.Fbm(o + x * 0.15f, y * 0.2f, 2) - 0.5f) * 1.4f;
            float f = band - MathF.Floor(band);
            float lit = f < 0.35f ? 1f : 0.25f;
            float fall = MathF.Pow(MathF.Max(0, 1 - down * 1.1f), 1.6f);
            p.M = rock; p.L = (fall * lit * (0.7f + 0.3f * l.N.Fbm(x * 0.5f, y, 2))) * (0.3f + 0.7f * l.Li.K) * 1.25f + 0.005f;
            (p.Y, p.P) = l.Li.Tint(lit > 0.5f ? 0.6f : 0.2f, 0.2f);
        }, cx - rx * 1.4f, cy - ry * 1.4f, cx + rx * 1.4f, cy + ry * 1.4f);
        l.Scatter("|¦'", 0.12f, 0.45f, 0.15f, 0.1f, 0.4f, 0.6f, (x, y) => { float r = rim(x, y); return r < 0 && r > -0.35f && y < cy; }, "roots hanging");
        l.Scatter("♣%", 0.2f, 0.55f, 0.3f, 0, 0.3f, 1f, (x, y) => { float r = rim(x, y); return r > 0.02f && r < 0.45f && y > cy; }, "ferns at the lip");
        // A rope down into it from a stake at the near lip: the line the eye follows in.
        var rope = l.C.Mat("rope", new[] { "." }, Edge.Linear, 10);
        float sx = cx + l.R.R(-0.4f, 0.4f) * rx, sy = cy + ry * 1.1f;
        l.C.Line(rope, sx, sy, sx + l.R.R(-2, 2) * l.K, cy + ry * 0.35f, 0.5f, 0.55f * l.Li.K + 0.1f, 0.5f, l.Li.P);
        l.C.Line(rope, sx, sy, sx, sy - 1.6f * l.K, 0.8f, 0.5f * l.Li.K + 0.1f, 0.4f, l.Li.P);
        l.LeadFence(l.R.Chance(0.5f) ? -1 : 1, 7, 4f);
        l.Near("ψ\"ʷ", 0.4f, 0.75f, 0.4f);
        l.Notes.Add("a rope into the dark");
    }
}

/// <summary>The childhood's place: a memory, which is no place. Darkness, and a few shapes in it.</summary>
public sealed class MemoryArt : AreaArtGenerator
{
    protected override string Draw(Canvas c, Tod tod)
    {
        var m = c.Mat("dark", Ramps.Dark, Edge.None, 1);
        var rows = c.Mat("remembered rows", Ramps.Stubble, Edge.None, 2);
        float o = c.Rng.R(0, 100);
        float hz = c.H * c.Rng.R(0.4f, 0.48f), vx = c.W * c.Rng.R(0.35f, 0.65f);
        c.Paint((float x, float y, ref Px p) =>
        {
            float dx = (x - c.W * 0.5f) / c.W, dy = (y - c.H * 0.5f) / c.H;
            float vig = MathF.Max(0, 1 - 3 * (dx * dx + dy * dy));
            p.M = m; p.L = 0.1f * vig * c.N.Fbm(o + x * 0.1f, y * 0.2f, 3); p.P = 0.5f;
            // What is left of a place: rows of a field running to a point, half gone.
            if (y > hz + 0.5f)
            {
                float u = (x - vx) / (y - hz) * 3.5f;
                float f = u - MathF.Floor(u);
                float held = Math.Clamp((c.N.Fbm(o + 50 + x * 0.06f, y * 0.12f, 3) - 0.45f) * 4, 0, 1) * vig;
                if (f < 0.45f && vig > 0.1f) { p.M = rows; p.L = (0.05f + 0.25f * held) * vig; p.P = 0.6f; p.Y = 0.1f; }
            }
        });
        var r = c.Sub("motes");
        for (int i = 0; i < 12; i++) c.Stamp(r.I(0, c.W), r.I(0, c.H), r.Pick('·', '.', '∙'), r.R(0.2f, 0.5f), 0, 0.5f);
        return "a memory";
    }
}
