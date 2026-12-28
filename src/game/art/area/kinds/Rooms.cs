#nullable disable
namespace Cathedral.Game.AreaArt;

// Rooms of houses, inns and workplaces.

public sealed class KitchenArt : RoomArt
{
    // The hearth at the back, the sun's panes across the flags from a big side window and over
    // the table standing in them, a jug and a loaf black on its near end; or the pans on the
    // near beam.
    protected override void Compose(Room r)
    {
        float u = r.K / 0.75f, fire = r.R.R(0.6f, 1f), hf = r.R.R(0.5f, 0.7f);
        bool pans = r.R.Chance(0.4f);
        var m = RoomsKit.SideLit(r, WallKind.Plaster, FloorKind.Flags, WallKind.Brick);
        RoomsKit.HearthGlow(r, hf, 6, fire);
        r.Hearth(hf, 8, 6, fire); RoomsKit.Unlight(r);
        RoomsKit.Settle(r, m, FloorKind.Flags);
        r.Hanging(0.0f, 0.95f, 0.05f, "♣¥ô§", 2.5f);
        r.Shelves(0.02f, 0.35f, 0.45f, 2, "ôöo◘∪U");
        Kit.Put(r, Props.Cauldron, hf, 0.02f, 4, 3);
        Kit.Put(r, Props.Barrel, 0.06f, 0.3f, 5, 6);
        RoomsKit.Slab(r, 0.34f, 0.6f, 0.55f, 0.88f, 0.3f, 0.06f, yT: 0.55f);
        RoomsKit.Along(r, 0.42f, 0.58f, 0.8f, 0.3f, "oô∪♣", 0.09f, tag: "board");
        RoomsKit.Shafts(r);
        if (pans)
        {
            RoomsKit.TieBeam(r, 0.02f, 1.6f);
            var g = r.C.Sub("pans");
            for (int i = 0; i < 6; i++)
            {
                float px = r.W * (0.08f + i * 0.17f + g.R(-0.03f, 0.03f)), len = g.R(3, 8) * u, rad = g.R(1.2f, 2.4f) * u;
                bool pan = g.Chance(0.5f);
                RoomsKit.Silhouette(r, RoomsKit.Or(RoomsKit.Box(px - 0.3f, 0, px + 0.3f, 2 + len),
                    pan ? RoomsKit.Ell(px, 2 + len + rad * 0.6f, rad, rad * 0.6f) : RoomsKit.Ell(px, 2 + len + rad, rad * 0.6f, rad * 1.2f)));
            }
            r.Notes.Add("pans on the beam");
        }
        else
        {
            var (jx, jy) = RoomsKit.At(r, 0.52f, 0.86f, 0.3f);
            float sc = RoomsKit.ScaleAt(r, 0.86f);
            RoomsKit.Silhouette(r, RoomsKit.Or(RoomsKit.Ell(jx, jy - 2.2f * sc, 2.2f * sc, 2.4f * sc), RoomsKit.Box(jx - 0.8f * sc, jy - 5.4f * sc, jx + 0.8f * sc, jy),
                RoomsKit.Bar(jx + 1.8f * sc, jy - 4.2f * sc, jx + 2.6f * sc, jy - 1.6f * sc, 0.6f * sc),
                RoomsKit.Ell(jx - 7 * sc, jy - 0.9f * sc, 3.6f * sc, 1.5f * sc)));
            r.Notes.Add("a jug on the table");
        }
    }
}

public sealed class DwellingRoomArt : RoomArt
{
    public override string Name => "Room";
    // The sun's panes across the boards and over the table with its candle; a chest; a chair's
    // back black in the light.
    protected override void Compose(Room r)
    {
        float u = r.K / 0.75f;
        bool chair = r.R.Chance(0.7f);
        var m = RoomsKit.SideLit(r, WallKind.Plaster, FloorKind.Boards);
        var (cx, cy) = RoomsKit.At(r, 0.5f, 0.55f, 0.33f);
        r.Sources.Add((cx, cy - 1, r.W * 0.28f, 0.35f, 1, 0));
        RoomsKit.Settle(r, m, FloorKind.Boards);
        r.Sources.RemoveAt(r.Sources.Count - 1);
        Kit.Put(r, Props.Chest, 0.1f, 0.2f, 8, 5);
        RoomsKit.Slab(r, 0.38f, 0.62f, 0.42f, 0.68f, 0.3f, 0.05f, yT: 0.5f);
        r.Candle(cx, cy - 1);
        RoomsKit.Shafts(r);
        if (chair)
        {
            var (x0, y0) = RoomsKit.At(r, 0.36f, 0.95f, 0);
            float sc = RoomsKit.ScaleAt(r, 0.95f);
            RoomsKit.Silhouette(r, RoomsKit.Or(RoomsKit.Box(x0, y0 - 14 * sc, x0 + 1.2f * sc, y0), RoomsKit.Box(x0 + 9 * sc, y0 - 14 * sc, x0 + 10.2f * sc, y0),
                RoomsKit.Box(x0, y0 - 14 * sc, x0 + 10.2f * sc, y0 - 12.6f * sc), RoomsKit.Box(x0, y0 - 10.5f * sc, x0 + 10.2f * sc, y0 - 9.7f * sc),
                RoomsKit.Box(x0 + 3.5f * sc, y0 - 12.6f * sc, x0 + 4.3f * sc, y0 - 10.5f * sc), RoomsKit.Box(x0 + 5.9f * sc, y0 - 12.6f * sc, x0 + 6.7f * sc, y0 - 10.5f * sc),
                RoomsKit.Box(x0 - 0.5f * sc, y0 - 6.5f * sc, x0 + 10.7f * sc, y0 - 5.5f * sc)));
            r.Notes.Add("a chair");
        }
    }
}

public sealed class HallArt : RoomArt
{
    protected override float Depth => 0.8f;
    protected override float Height => 0.9f;
    // A long hall seen down its length: the high table's board running to the hearth at the end,
    // the high windows laying their bars across it, banners down the walls.
    protected override void Compose(Room r)
    {
        float u = r.K / 0.75f, fire = r.R.R(0.7f, 1f);
        var m = RoomsKit.BackLit(r, WallKind.Ashlar, FloorKind.Flags, s: 0.28f, vy: 0.4f);
        RoomsKit.HearthGlow(r, 0.5f, 7, fire);
        r.Hearth(0.5f, 10, 7, fire); RoomsKit.Unlight(r);
        RoomsKit.SideSun(r, 1, 0.2f, 0.35f, 0.45f, 0.95f, 1, 3);
        RoomsKit.SideSun(r, 1, 0.55f, 0.72f, 0.45f, 0.95f, 1, 3);
        RoomsKit.Settle(r, m, FloorKind.Flags, 4f);
        r.Hanging(0.05f, 0.95f, 0.05f, "▼♦", 6);
        RoomsKit.Slab(r, 0.38f, 0.62f, 0.12f, 0.95f, 0.3f, 0.06f, yT: 0.5f);
        RoomsKit.Slab(r, 0.27f, 0.33f, 0.14f, 0.95f, 0.18f, 0.05f, yT: 0.4f);
        RoomsKit.Slab(r, 0.67f, 0.73f, 0.14f, 0.95f, 0.18f, 0.05f, yT: 0.4f);
        RoomsKit.Along(r, 0.44f, 0.15f, 0.9f, 0.3f, "∪ô·", 0.1f, tag: "cups");
        RoomsKit.Along(r, 0.56f, 0.15f, 0.9f, 0.3f, "∪o·", 0.1f, tag: "plates");
        RoomsKit.Shafts(r, 0.5f);
        // Banners hung down the near wall, black against the windows' light.
        var g = r.C.Sub("banners");
        for (int i = 0; i < 2; i++)
        {
            float t = 0.62f + i * 0.3f;
            var (bx, by) = RoomsKit.At(r, 0, t, 0.95f);
            var (_, fy) = RoomsKit.At(r, 0, t, 0.45f);
            float bw = 3.2f * u * (0.6f + t * 0.6f);
            RoomsKit.Silhouette(r, (x, y) => x > bx + 0.5f && x < bx + 0.5f + bw && y > by && y < fy - MathF.Abs(x - bx - 0.5f - bw / 2) * 0.8f, 0.45f);
        }
    }
}

public sealed class AlehouseArt : RoomArt
{
    // The counter running down one wall to the hearth, its tankards and barrels, the lamp, smoke;
    // and a drinker on the near bench seen from behind, black against the fire.
    protected override void Compose(Room r)
    {
        float fire = r.R.R(0.75f, 1f), hf = r.R.R(0.38f, 0.5f);
        var m = RoomsKit.BackLit(r, WallKind.Timber, FloorKind.Boards, WallKind.Plaster, s: 0.36f, vy: 0.4f, gloom: 0.55f);
        RoomsKit.HearthGlow(r, hf, 6, fire, 1.4f);
        r.Hearth(hf, 8, 6, fire); RoomsKit.Unlight(r);
        float lx = r.BX0 + (r.BX1 - r.BX0) * 0.8f;
        RoomsKit.LampGlow(r, lx, 0.3f, 0.5f);
        r.Lamp(lx, 0.3f, 0.5f); RoomsKit.Unlight(r);
        RoomsKit.Settle(r, m, FloorKind.Boards);
        r.Hanging(0.6f, 0.98f, 0.02f, "∪Uô", 2);
        for (int i = 0; i < 3; i++) Kit.Put(r, Props.Barrel, 0.66f + i * 0.12f, 0f, 4, 5);
        RoomsKit.Slab(r, 0.74f, 0.9f, 0.1f, 0.85f, 0.32f, 0.3f, yT: 0.55f);
        RoomsKit.Along(r, 0.8f, 0.14f, 0.8f, 0.32f, "∪U", 0.08f, tag: "tankards");
        RoomsKit.Slab(r, 0.2f, 0.5f, 0.45f, 0.62f, 0.28f, 0.05f, yT: 0.5f);
        RoomsKit.Along(r, 0.35f, 0.46f, 0.6f, 0.28f, "∪U", 0.12f, tag: "table");
        r.Haze(0.25f, 0.3f, 0.1f);
        var (sx, sy) = RoomsKit.At(r, 0.36f, 0.86f, 0.42f);
        float sc = RoomsKit.ScaleAt(r, 0.86f);
        RoomsKit.Silhouette(r, RoomsKit.Or(RoomsKit.Sitter(sx, sy, sc * 1.1f), RoomsKit.Box(sx - 5 * sc, sy, sx + 5 * sc, r.H + 1)), 0.9f);
        r.Notes.Add("a drinker");
    }
}

public sealed class ForgeArt : RoomArt
{
    // A dark smithy: the forge's fire the only real light, and the anvil black and huge between
    // the viewer and it, rim-lit; sparks, smoke.
    protected override void Compose(Room r)
    {
        float fire = r.R.R(0.85f, 1f), hf = r.R.R(0.42f, 0.58f);
        var m = RoomsKit.BackLit(r, WallKind.Brick, FloorKind.Earth, WallKind.Timber, s: 0.42f, vy: 0.4f, gloom: 0.35f);
        RoomsKit.HearthGlow(r, hf, 7, fire, 1.5f);
        r.Hearth(hf, 12, 7, fire); RoomsKit.Unlight(r);
        RoomsKit.Settle(r, m, FloorKind.Earth);
        Kit.Put(r, Props.Tub, 0.85f, 0.4f, 7, 3);
        r.Hanging(0.7f, 0.98f, 0.12f, "⌐¬╒╕", 2);
        r.Litter("·∙", 0.03f, 0.9f, 0f);
        r.Haze(0.3f, 0.5f, 0.1f);
        // The anvil: horn, face, waist, foot, on its block, standing before the fire.
        float hx = r.BX0 + (r.BX1 - r.BX0) * hf;
        var (_, ay) = RoomsKit.At(r, 0.5f, 0.78f, 0.36f);
        float sc = RoomsKit.ScaleAt(r, 0.78f) * 1.1f, ax = hx + r.W * r.R.R(0.04f, 0.1f);
        RoomsKit.Silhouette(r, RoomsKit.Or(
            RoomsKit.Box(ax - 6 * sc, ay, ax + 6 * sc, ay + 2.2f * sc),
            (x, y) => y >= ay && x < ax - 6 * sc && x > ax - 12 * sc && y < ay + 2.2f * sc * (1 - (ax - 6 * sc - x) / (6 * sc)) + 0.3f,
            RoomsKit.Box(ax - 2.6f * sc, ay + 2.2f * sc, ax + 2.6f * sc, ay + 4.6f * sc),
            RoomsKit.Box(ax - 5 * sc, ay + 4.6f * sc, ax + 5 * sc, ay + 6 * sc),
            RoomsKit.Box(ax - 5.8f * sc, ay + 6 * sc, ax + 5.8f * sc, r.H + 1)), 0.95f);
        r.Notes.Add("the anvil");
    }
}

public sealed class WorkshopArt : RoomArt
{
    // The bench standing in the sun's panes, its vice and tools black against them; tools on the
    // wall; shavings on the boards.
    protected override void Compose(Room r)
    {
        bool loom = r.R.Chance(0.5f);
        var m = RoomsKit.SideLit(r, WallKind.Timber, FloorKind.Boards, WallKind.Planks);
        RoomsKit.Settle(r, m, FloorKind.Boards);
        r.Hanging(0.05f, 0.95f, 0.2f, "⌐¬/\\", 2.5f);
        if (loom) Kit.Put(r, Props.Loom, 0.15f, 0.15f, 9, 9); else Kit.Put(r, Props.Barrel, 0.15f, 0.15f, 5, 6);
        RoomsKit.Slab(r, 0.36f, 0.62f, 0.5f, 0.9f, 0.32f, 0.08f, yT: 0.55f);
        r.Litter("~,'", 0.05f, 0.5f);
        RoomsKit.Shafts(r);
        // On the bench: the vice at its near end, a plane, a mallet; black against the lit board.
        var (vx, vy) = RoomsKit.At(r, 0.56f, 0.86f, 0.32f);
        float sc = RoomsKit.ScaleAt(r, 0.86f);
        var (px, py) = RoomsKit.At(r, 0.44f, 0.7f, 0.32f);
        float ps = RoomsKit.ScaleAt(r, 0.7f);
        RoomsKit.Silhouette(r, RoomsKit.Or(
            RoomsKit.Box(vx - 2 * sc, vy - 3 * sc, vx + 2 * sc, vy), RoomsKit.Box(vx - 0.3f * sc, vy - 4.6f * sc, vx + 0.3f * sc, vy - 3 * sc), RoomsKit.Box(vx - 3 * sc, vy - 5 * sc, vx + 3 * sc, vy - 4.4f * sc),
            RoomsKit.Box(px - 3 * ps, py - 1.6f * ps, px + 3 * ps, py), RoomsKit.Bar(px - 1 * ps, py - 1.6f * ps, px + 0.4f * ps, py - 3f * ps, 0.9f * ps),
            RoomsKit.Bar(vx - 7 * sc, vy - 0.4f, vx - 3.5f * sc, vy - 3.4f * sc, 0.7f * sc), RoomsKit.Ell(vx - 3.3f * sc, vy - 3.8f * sc, 1.5f * sc, 1f * sc)), 0.8f);
        if (loom) r.Notes.Add("a loom");
    }
}

public sealed class MillArt : RoomArt
{
    // The millstones on their dais in the sun's shaft, the hopper over them, flour hanging in the
    // light, and a sack black in it.
    protected override void Compose(Room r)
    {
        var m = RoomsKit.SideLit(r, WallKind.Timber, FloorKind.Boards, WallKind.Planks, cols: 2, rows: 3);
        RoomsKit.Settle(r, m, FloorKind.Boards);
        RoomsKit.Disc(r, 0.46f, 0.6f, 0.17f, 0.12f, 0.12f, Ramps.Stone, 0.2f);
        RoomsKit.Disc(r, 0.46f, 0.6f, 0.13f, 0.2f, 0.08f, Ramps.Stone, 0.25f, hole: 0.18f);
        // The hopper: a box narrowing to the eye, on a frame.
        var (hx, hy) = RoomsKit.At(r, 0.46f, 0.6f, 0.52f);
        float hs = RoomsKit.ScaleAt(r, 0.6f);
        RoomsKit.Silhouette(r, RoomsKit.Or((x, y) => y > hy - 4 * hs && y < hy && MathF.Abs(x - hx) < 1.2f * hs + 4 * hs * (hy - y) / (4 * hs),
            RoomsKit.Box(hx - 0.4f * hs, hy, hx + 0.4f * hs, hy + 5.5f * hs), RoomsKit.Box(hx - 6.5f * hs, hy - 4.6f * hs, hx - 5.8f * hs, hy + 8 * hs), RoomsKit.Box(hx + 5.8f * hs, hy - 4.6f * hs, hx + 6.5f * hs, hy + 8 * hs)), 0.6f);
        r.Haze(0.45f, 0.4f, 0.05f);
        RoomsKit.Shafts(r, 0.8f);
        var (sx, sy) = RoomsKit.At(r, 0.3f, 0.95f, 0);
        float sc = RoomsKit.ScaleAt(r, 0.95f);
        RoomsKit.Silhouette(r, RoomsKit.Or(RoomsKit.Sack(sx, sy, 9 * sc, 9 * sc), RoomsKit.Sack(sx - 8 * sc, sy + 1, 8 * sc, 7 * sc)));
        r.Notes.Add("flour in the air");
    }
}

public sealed class DormitoryArt : RoomArt
{
    protected override float Depth => 0.75f;
    // Two ranks of bunks running down the walls to the window at the end, its light coming down
    // the aisle between them; the posts of the nearest bunks black at either edge.
    protected override void Compose(Room r)
    {
        var m = RoomsKit.BackLit(r, WallKind.Plaster, FloorKind.Boards, s: 0.3f, vy: 0.42f, wander: 0.14f, deep: 0.3f);
        float wc = r.R.R(0.3f, 0.7f), ww = r.R.R(0.1f, 0.18f);
        RoomsKit.BackSun(r, wc - ww, wc + ww, r.R.R(0.25f, 0.4f), 0.85f, r.R.I(1, 4), 3, r.R.R(-0.25f, 0.25f));
        RoomsKit.Settle(r, m, FloorKind.Boards, 3.5f);
        // How many sleep here and how close they lie, and what stands down the aisle, are the seed's.
        int ranks = r.R.I(3, 6);
        float step = 0.72f / ranks, side = r.R.R(0.1f, 0.16f);
        bool cots = r.R.Chance(0.35f);
        for (int i = ranks - 1; i >= 0; i--)
        {
            float d = 0.08f + i * step;
            if (cots) { Kit.Put(r, Props.Bench, side, d, 9, 3); Kit.Put(r, Props.Bench, 1 - side, d, 9, 3); }
            else { Kit.Put(r, Props.Bunk, side, d, 9, 8); Kit.Put(r, Props.Bunk, 1 - side, d, 9, 8); }
        }
        switch (r.R.I(0, 4))
        {
            case 0: Kit.Put(r, Props.Chest, 0.5f, 0.15f, 7, 4); break;
            case 1: r.Brazier(0.5f, r.R.R(0.3f, 0.5f), 0.7f); r.Notes.Add("a brazier in the aisle"); break;
            case 2: Kit.Put(r, Props.Table, 0.5f, r.R.R(0.25f, 0.45f), 10, 4); Kit.Put(r, Props.Stool, 0.42f, r.R.R(0.5f, 0.6f), 4, 3); r.Notes.Add("a table down the aisle"); break;
            default: Kit.Put(r, Props.Tub, 0.5f, r.R.R(0.2f, 0.4f), 6, 3); break;
        }
        if (cots) r.Notes.Add("pallets along the walls");
        RoomsKit.Shafts(r, 0.5f);
        // The nearest bunks' posts and rails, and a blanket hanging off one.
        float u = r.K / 0.75f, W = r.W, H = r.H;
        RoomsKit.Silhouette(r, RoomsKit.Or(RoomsKit.Box(0, H * 0.2f, 1.6f * u, H), RoomsKit.Box(W * 0.13f, H * 0.3f, W * 0.13f + 1.6f * u, H),
            RoomsKit.Box(0, H * 0.32f, W * 0.13f + 1.6f * u, H * 0.32f + 1.2f * u), RoomsKit.Box(0, H * 0.7f, W * 0.13f + 1.6f * u, H * 0.7f + 1.4f * u),
            RoomsKit.Box(W - 1.6f * u, H * 0.2f, W, H), RoomsKit.Box(W * 0.87f - 1.6f * u, H * 0.3f, W * 0.87f, H),
            RoomsKit.Box(W * 0.87f - 1.6f * u, H * 0.32f, W, H * 0.32f + 1.2f * u), RoomsKit.Box(W * 0.87f - 1.6f * u, H * 0.7f, W, H * 0.7f + 1.4f * u),
            (x, y) => x > W * 0.87f && y > H * 0.72f && y < H * 0.92f + MathF.Sin(x * 1.3f) * 0.6f), 0.5f);
        r.Notes.Add("rows of bunks");
    }
}

public sealed class PantryArt : RoomArt
{
    protected override float Depth => 0.3f;
    // A small cool room: one high slit of a window and its single shaft, shelves of crocks and jars
    // full to the ceiling, and a ham hanging black against the light.
    protected override void Compose(Room r)
    {
        float u = r.K / 0.75f;
        var m = RoomsKit.BackLit(r, WallKind.Plaster, FloorKind.Flags, s: 0.58f, vy: 0.45f, gloom: 0.45f, wander: 0.12f, deep: 0.15f);
        float wf = r.R.R(0.4f, 0.6f);
        RoomsKit.BackSun(r, wf - 0.06f, wf + 0.06f, 0.78f, 0.95f, 1, 1, r.R.R(-0.3f, 0.3f));
        RoomsKit.Settle(r, m, FloorKind.Flags, 3f);
        r.Shelves(0.02f, 0.98f, 0.12f, 1, "ôöo◘∪U●", 3.5f);
        r.Shelves(0.02f, 0.98f, 0.36f, 4, "ôöo◘∪U●", 3.2f);
        Kit.Put(r, Props.Barrel, 0.12f, 0.55f, 6, 7); Kit.Put(r, Props.Sack, 0.85f, 0.5f, 6, 6);
        RoomsKit.Shafts(r, 0.7f);
        // A ham and two bunches hung from the near beam.
        float hx = r.W * r.R.R(0.55f, 0.75f);
        RoomsKit.TieBeam(r, 0.0f, 1.4f);
        RoomsKit.Silhouette(r, RoomsKit.Or(RoomsKit.Box(hx - 0.3f, 0, hx + 0.3f, 4 * u),
            (x, y) => { float v = (y - 4 * u) / (11 * u); return v >= 0 && v <= 1 && MathF.Abs(x - hx) < (1.2f + 3.6f * MathF.Sin(MathF.Min(1, v * 1.15f) * MathF.PI * 0.85f)) * u; },
            RoomsKit.Box(hx - 9 * u - 0.3f, 0, hx - 9 * u + 0.3f, 3 * u), RoomsKit.Ell(hx - 9 * u, 6 * u, 1.6f * u, 3.4f * u),
            RoomsKit.Box(hx + 8 * u - 0.3f, 0, hx + 8 * u + 0.3f, 6 * u), RoomsKit.Ell(hx + 8 * u, 8 * u, 1.3f * u, 2.4f * u)), 0.7f);
        r.Notes.Add("a ham");
    }
}

public sealed class StoreArt : RoomArt
{
    // A dark store: an aisle between stacks of crates, sacks and barrels running to the door at the
    // end, a lamp over it; a stack black in the foreground.
    protected override void Compose(Room r)
    {
        float u = r.K / 0.75f;
        var m = RoomsKit.BackLit(r, WallKind.Planks, FloorKind.Boards, s: 0.34f, vy: 0.42f, gloom: 0.4f);
        RoomsKit.BackSun(r, 0.42f, 0.58f, 0f, 0.7f, door: true, slant: r.R.R(-0.2f, 0.2f));
        var (lx, _) = RoomsKit.At(r, 0.5f, 0.45f, 0.9f);
        RoomsKit.LampGlow(r, lx, 0.25f, 0.4f);
        r.Lamp(lx, 0.25f, 0.4f); RoomsKit.Unlight(r);
        RoomsKit.Settle(r, m, FloorKind.Boards);
        var g = r.C.Sub("stock");
        for (int i = 8; i >= 0; i--)
        {
            var kind = g.Pick(Props.Crate, Props.Sack, Props.Barrel);
            float d = i / 9f * 0.9f, f = (i & 1) == 0 ? g.R(0.02f, 0.18f) : g.R(0.82f, 0.98f);
            Kit.Put(r, kind, f, d, g.R(6, 9), g.R(5, 8));
        }
        RoomsKit.Shafts(r, 0.5f);
        // A stack of crates near the viewer: boxes with their battens.
        float x0 = r.W * 0.72f, y0 = r.H * 0.42f;
        RoomsKit.Silhouette(r, RoomsKit.Or(RoomsKit.Box(x0, y0 + 8 * u, r.W + 1, r.H + 1), RoomsKit.Box(x0 + 3 * u, y0, r.W + 1, y0 + 8.4f * u),
            RoomsKit.Sack(x0 - 2 * u, r.H + 0.5f, 8 * u, 8 * u)), 0.6f);
    }
}

public sealed class LandingArt : RoomArt
{
    protected override float Depth => 0.6f;
    protected override float Height => 0.3f;
    // A passage of boards running to a window at its end, doors off it on both hands; the newel
    // and banister of the stair black in the foreground.
    protected override void Compose(Room r)
    {
        float u = r.K / 0.75f;
        var m = RoomsKit.BackLit(r, WallKind.Plaster, FloorKind.Boards, WallKind.Timber, s: 0.3f, vy: 0.45f, wander: 0.16f, deep: 0.3f);
        float wc = r.R.R(0.3f, 0.7f), ww = r.R.R(0.08f, 0.16f);
        RoomsKit.BackSun(r, wc - ww, wc + ww, r.R.R(0.2f, 0.4f), 0.85f, r.R.I(1, 3), 3, r.R.R(-0.3f, 0.3f));
        RoomsKit.Settle(r, m, FloorKind.Boards, 3f);
        // The doors off it, on either hand, as many and as far along as the seed says.
        int doors = r.R.I(2, 6);
        for (int i = 0; i < doors; i++)
        {
            float a = 0.15f + (i + r.R.R(0.1f, 0.5f)) * 0.75f / doors;
            RoomsKit.Panel(r, r.R.Chance(0.5f) ? -1 : 1, a, a + MathF.Min(0.2f, 0.7f / doors), 0f, 0.75f);
        }
        switch (r.R.I(0, 3))
        {
            case 0: Kit.Put(r, Props.Chest, 0.5f, 0.1f, 9, 4); break;
            case 1: Kit.Put(r, Props.Bench, r.R.R(0.3f, 0.7f), r.R.R(0.15f, 0.3f), 10, 3); r.Notes.Add("a bench by the doors"); break;
            default: Kit.Put(r, Props.Cupboard, r.R.R(0.35f, 0.65f), 0.08f, 8, 8); r.Notes.Add("a press at the end"); break;
        }
        RoomsKit.Shafts(r, 0.5f);
        float nx = r.W * 0.16f, ny = r.H * 0.38f;
        RoomsKit.Silhouette(r, RoomsKit.Or(RoomsKit.Box(nx - 1.4f * u, ny, nx + 1.4f * u, r.H), RoomsKit.Ell(nx, ny - 0.8f * u, 1.8f * u, 1.2f * u),
            RoomsKit.Bar(nx, ny + 1.2f * u, -2, r.H * 0.72f, 1.4f * u),
            (x, y) => x < nx && ((int)MathF.Floor(x / (2.2f * u)) & 1) == 0 && y > ny + 1.2f * u + (nx - x) * (r.H * 0.72f - ny) / (nx + 2) && y < r.H), 0.6f);
        r.Notes.Add("the stair's head");
    }
}

public sealed class LoftArt : RoomArt
{
    protected override float Depth => 0.6f;
    // Under the roof: the gable's little window and the shaft of dusty light from it over the hay,
    // the rafters black against it from the corners down.
    protected override void Compose(Room r)
    {
        float u = r.K / 0.75f;
        var m = RoomsKit.BackLit(r, WallKind.Planks, FloorKind.Straw, s: 0.4f, vy: 0.48f, gloom: 0.5f, wander: 0.14f, deep: 0.25f);
        RoomsKit.BackSun(r, 0.42f, 0.58f, 0.55f, 0.82f, 2, 2, r.R.R(-0.3f, 0.3f));
        RoomsKit.Settle(r, m, FloorKind.Straw);
        Kit.Put(r, Props.Hay, 0.2f, 0.35f, 14, 8, 0.6f); Kit.Put(r, Props.Hay, 0.8f, 0.5f, 14, 7, 0.6f);
        r.Litter("'`,", 0.06f, 0.6f);
        r.Haze(0.35f, 0.5f, 0f);
        RoomsKit.Shafts(r, 0.9f);
        // The roof: two rafters from the top corners down to the floor's edges, a collar between.
        float W = r.W, H = r.H;
        var (bx0, by0) = RoomsKit.At(r, 0, 0, 0.5f); var (bx1, _) = RoomsKit.At(r, 1, 0, 0.5f);
        RoomsKit.Silhouette(r, RoomsKit.Or(
            (x, y) => y < (W / 2 - MathF.Abs(x - W / 2)) * 0.95f * H / W - 1,
            RoomsKit.Bar(-1, H * 0.62f, W * 0.5f, -1, 2.4f * u), RoomsKit.Bar(W + 1, H * 0.62f, W * 0.5f, -1, 2.4f * u),
            RoomsKit.Box(W * 0.18f, H * 0.2f, W * 0.82f, H * 0.2f + 1.4f * u)), 0.5f);
        r.Notes.Add("light through the gable");
    }
}

public sealed class TeahouseArt : RoomArt
{
    // Paper screens glowing in the side wall, their lattice laid across the boards; low tables;
    // the kettle's steam; a pot and two cups black on the nearest table.
    protected override void Compose(Room r)
    {
        var m = RoomsKit.SideLit(r, WallKind.Planks, FloorKind.Boards, WallKind.Canvas, cols: 4, rows: 3, v0: 0.2f, v1: 0.9f, t0: 0.15f, t1: 0.9f);
        RoomsKit.Settle(r, m, FloorKind.Boards);
        r.Shelves(0.1f, 0.9f, 0.55f, 1, "ôöo∪", 3);
        RoomsKit.Slab(r, 0.25f, 0.45f, 0.3f, 0.45f, 0.14f, 0.05f, yT: 0.5f);
        RoomsKit.Slab(r, 0.4f, 0.65f, 0.65f, 0.85f, 0.14f, 0.05f, yT: 0.5f);
        r.Haze(0.2f, 0.2f, 0.05f);
        RoomsKit.Shafts(r, 0.4f);
        var (px, py) = RoomsKit.At(r, 0.52f, 0.78f, 0.14f);
        float sc = RoomsKit.ScaleAt(r, 0.78f);
        RoomsKit.Silhouette(r, RoomsKit.Or(RoomsKit.Ell(px, py - 2.2f * sc, 3f * sc, 2.2f * sc), RoomsKit.Box(px - 1 * sc, py - 4.8f * sc, px + 1 * sc, py - 3.8f * sc),
            RoomsKit.Bar(px + 2.6f * sc, py - 2.6f * sc, px + 5f * sc, py - 4.4f * sc, 0.7f * sc), RoomsKit.Bar(px - 2.8f * sc, py - 3.6f * sc, px - 4.2f * sc, py - 1.8f * sc, 0.8f * sc),
            RoomsKit.Box(px + 6.5f * sc, py - 1.6f * sc, px + 8.5f * sc, py), RoomsKit.Box(px - 8.5f * sc, py - 1.6f * sc, px - 6.5f * sc, py)), 0.8f);
        r.Notes.Add("a teapot");
    }
}

public sealed class SpawnroomArt : RoomArt
{
    // A mushroom house: a damp vault, one lamp, beds of caps on shelves running into the dark, a
    // purple damp in the air; the nearest caps black and huge against the lamp.
    protected override void Compose(Room r)
    {
        float u = r.K / 0.75f;
        var m = RoomsKit.BackLit(r, WallKind.Rock, FloorKind.Earth, beams: false, vault: true, s: 0.34f, vy: 0.42f, gloom: 0.3f, wander: 0.14f, deep: 0.3f);
        var (lx, _) = RoomsKit.At(r, 0.5f, 0.35f, 0.9f);
        RoomsKit.LampGlow(r, lx, 0.45f, 0.45f);
        r.Lamp(lx, 0.45f, 0.45f); RoomsKit.Unlight(r);
        RoomsKit.Settle(r, m, FloorKind.Earth);
        for (int k = 0; k < 3; k++)
        {
            float V = 0.15f + k * 0.25f;
            RoomsKit.Slab(r, 0.02f, 0.2f, 0.05f, 0.95f, V, 0.03f, Ramps.Soil, 0.2f, 0.3f);
            RoomsKit.Slab(r, 0.8f, 0.98f, 0.05f, 0.95f, V, 0.03f, Ramps.Soil, 0.2f, 0.3f);
            RoomsKit.Along(r, 0.12f, 0.08f, 0.9f, V + 0.02f, "♠↑∩", 0.05f, 0.9f, 0f, 0.7f, "caps" + k);
            RoomsKit.Along(r, 0.88f, 0.08f, 0.9f, V + 0.02f, "♠↑∩", 0.05f, 0.9f, 0f, 0.7f, "caps r" + k);
        }
        r.Haze(0.45f, 0f, 0.6f);
        float b = r.H + 1, x0 = r.W * 0.42f;
        RoomsKit.Silhouette(r, RoomsKit.Or(RoomsKit.Box(x0 - 2 * u, r.H * 0.9f, r.W + 1, b),
            RoomsKit.Ell(x0 + 4 * u, r.H * 0.9f - 3.5f * u, 4.5f * u, 2.2f * u), RoomsKit.Box(x0 + 3.2f * u, r.H * 0.9f - 3.5f * u, x0 + 4.8f * u, r.H),
            RoomsKit.Ell(x0 + 11 * u, r.H * 0.9f - 2.5f * u, 3f * u, 1.6f * u), RoomsKit.Box(x0 + 10.4f * u, r.H * 0.9f - 2.5f * u, x0 + 11.6f * u, r.H),
            RoomsKit.Ell(x0 - 1 * u, r.H * 0.9f - 1.5f * u, 2f * u, 1.1f * u)), 0.7f);
        r.Notes.Add("beds of mushrooms");
    }
}

public sealed class ForcingArt : RoomArt
{
    // A forcing house: the glazed roof's bars laid across beds of early growth that run to the
    // stove at the end in rows, as a field's do; a potted plant black against the glass.
    protected override void Compose(Room r)
    {
        float u = r.K / 0.75f;
        var m = RoomsKit.BackLit(r, WallKind.Brick, FloorKind.Earth, beams: false, s: 0.34f, vy: 0.5f);
        RoomsKit.Glaze(r);
        RoomsKit.SideSun(r, 1, 0.05f, 0.95f, 0.75f, 1f, 6, 1);
        var (bx, by) = RoomsKit.At(r, 0.5f, 0.02f, 0.12f);
        r.Sources.Add((bx, by, r.W * 0.3f, 0.4f, 1, 0));
        RoomsKit.Settle(r, m, FloorKind.Earth);
        r.Sources.RemoveAt(r.Sources.Count - 1);
        r.Brazier(0.5f, 0.02f, 0.6f);
        foreach (var (x0, x1) in new[] { (0.06f, 0.38f), (0.62f, 0.94f) })
        {
            RoomsKit.Slab(r, x0, x1, 0.08f, 0.98f, 0.1f, 0.1f, Ramps.Soil, 0.3f);
            for (int k = 0; k < 4; k++)
                RoomsKit.Along(r, x0 + (x1 - x0) * (0.15f + k * 0.23f), 0.1f, 0.96f, 0.1f, "ψʷ♣'", 0.035f, 0.9f, 0.4f, 0f, "row" + x0 + k);
        }
        RoomsKit.Shafts(r, 0.4f);
        var (px, py) = RoomsKit.At(r, 0.88f, 0.98f, 0.1f);
        float sc = RoomsKit.ScaleAt(r, 0.98f);
        RoomsKit.Silhouette(r, RoomsKit.Or((x, y) => y > py - 3 * sc && y < py + 1 && MathF.Abs(x - px) < 2.4f * sc - (y - py + 3 * sc) * 0.25f,
            RoomsKit.Bar(px, py - 3 * sc, px - 5 * sc, py - 11 * sc, 0.8f * sc), RoomsKit.Bar(px, py - 3 * sc, px + 4 * sc, py - 12 * sc, 0.8f * sc),
            RoomsKit.Ell(px - 5.5f * sc, py - 11.5f * sc, 2.4f * sc, 1.2f * sc), RoomsKit.Ell(px + 4.5f * sc, py - 12.5f * sc, 2.4f * sc, 1.2f * sc),
            RoomsKit.Ell(px - 2.5f * sc, py - 7 * sc, 2.2f * sc, 1f * sc), RoomsKit.Ell(px + 2.4f * sc, py - 8 * sc, 2.2f * sc, 1f * sc)), 0.7f);
        r.Notes.Add("rows of seedlings");
    }
}

public sealed class PackingArt : RoomArt
{
    // The long packing table standing in the sun's panes, crates stacked down the wall, straw on
    // the boards; a crate and its lid black in the light.
    protected override void Compose(Room r)
    {
        var m = RoomsKit.SideLit(r, WallKind.Planks, FloorKind.Boards);
        RoomsKit.Settle(r, m, FloorKind.Boards);
        for (int i = 5; i >= 0; i--) Kit.Put(r, Props.Crate, 0.06f + (i % 2) * 0.1f, 0.05f + (i / 2) * 0.25f, 7, 5);
        RoomsKit.Slab(r, 0.36f, 0.62f, 0.25f, 0.85f, 0.3f, 0.06f, yT: 0.5f);
        RoomsKit.Along(r, 0.49f, 0.28f, 0.8f, 0.3f, "▪◘o~", 0.08f, tag: "packed");
        r.Litter("~,", 0.05f, 0.5f);
        RoomsKit.Shafts(r);
        var (cx, cy) = RoomsKit.At(r, 0.3f, 0.9f, 0);
        float sc = RoomsKit.ScaleAt(r, 0.9f);
        RoomsKit.Silhouette(r, RoomsKit.Or((x, y) => RoomsKit.InRect(x, y, cx - 4 * sc, cy - 5 * sc, cx + 4 * sc, cy + 1) && MathF.Abs(y - cy + 2.5f * sc) > 0.35f * sc,
            RoomsKit.Bar(cx + 3.6f * sc, cy - 5.5f * sc, cx + 9 * sc, cy - 0.5f * sc, 0.8f * sc), RoomsKit.Heap(r.N, cx - 6 * sc, cy + 1, 7 * sc, 2.5f * sc, 9)), 0.7f);
        r.Notes.Add("crates");
    }
}

public sealed class PressArt : RoomArt
{
    // The great screw press black against the window behind it: posts, beam, the screw and its
    // bar, the vat under; barrels down the wall.
    protected override void Compose(Room r)
    {
        var m = RoomsKit.BackLit(r, WallKind.Ashlar, FloorKind.Flags, WallKind.Timber, s: 0.4f, vy: 0.44f, wander: 0.14f, deep: 0.25f);
        RoomsKit.BackSun(r, 0.3f, 0.7f, 0.3f, 0.85f, 3, 2, r.R.R(-0.25f, 0.25f));
        RoomsKit.Settle(r, m, FloorKind.Flags);
        for (int i = 2; i >= 0; i--) Kit.Put(r, Props.Barrel, 0.9f, 0.2f + i * 0.25f, 6, 7);
        RoomsKit.Disc(r, 0.45f, 0.45f, 0.16f, 0.14f, 0.14f, Ramps.Wood, 0.4f);
        RoomsKit.Shafts(r, 0.6f);
        var (px, py) = RoomsKit.At(r, 0.45f, 0.45f, 0f);
        float sc = RoomsKit.ScaleAt(r, 0.45f);
        float top = py - 22 * sc;
        RoomsKit.Silhouette(r, RoomsKit.Or(RoomsKit.Box(px - 10 * sc, top, px - 8.4f * sc, py - 3 * sc), RoomsKit.Box(px + 8.4f * sc, top, px + 10 * sc, py - 3 * sc),
            RoomsKit.Box(px - 11 * sc, top - 1.6f * sc, px + 11 * sc, top + 1.2f * sc),
            (x, y) => y > top + 1.2f * sc && y < py - 9 * sc && MathF.Abs(x - px) < 1.1f * sc + 0.5f * sc * MathF.Sin(y * 2.2f / sc),
            RoomsKit.Box(px - 7 * sc, py - 9 * sc, px + 7 * sc, py - 7.8f * sc),
            RoomsKit.Bar(px - 8 * sc, py - 13 * sc, px + 8 * sc, py - 15 * sc, 0.8f * sc)), 0.7f);
        r.Notes.Add("the press");
    }
}

public sealed class DryingArt : RoomArt
{
    protected override float Depth => 0.6f;
    // Poles across the room one behind another, bunches hanging from each, the window's light
    // through them; the nearest pole and its bunches black against it.
    protected override void Compose(Room r)
    {
        float u = r.K / 0.75f;
        var m = RoomsKit.SideLit(r, WallKind.Planks, FloorKind.Boards, cols: 2, rows: 2);
        RoomsKit.Settle(r, m, FloorKind.Boards);
        r.Hanging(0.05f, 0.95f, 0.05f, "♣¥§%", 1.5f);
        foreach (float t in new[] { 0.25f, 0.45f, 0.65f })
        {
            var (x0, y0) = RoomsKit.At(r, 0.02f, t, 0.88f); var (x1, _) = RoomsKit.At(r, 0.98f, t, 0.88f);
            float sc = RoomsKit.ScaleAt(r, t);
            r.C.Line(r.C.Mat($"pole{t}", Ramps.Wood, Edge.Linear, 7), x0, y0, x1, y0, 0.5f, 0.2f + r.LightAt(r.W / 2, y0) * 0.3f, 0.4f, 0.05f);
            var g = r.C.Sub("bunch" + t);
            for (float x = x0 + 1; x < x1 - 1; x += g.R(1.5f, 3f) * sc)
            {
                int len = (int)MathF.Max(1, g.R(2, 4) * sc);
                for (int j = 1; j <= len; j++) RoomsKit.Dot(r, x, y0 + j, j == len ? "♣¥§%"[g.I(0, 4)] : '|', 0.5f);
            }
        }
        r.Litter("·,'", 0.1f, 0.6f);
        RoomsKit.Shafts(r);
        var gn = r.C.Sub("near bunches");
        var parts = new List<Func<float, float, bool>> { RoomsKit.Box(-1, 3 * u, r.W + 1, 4.2f * u) };
        for (float x = gn.R(1, 4) * u; x < r.W; x += gn.R(5, 9) * u)
        {
            float len = gn.R(4, 9) * u, w = gn.R(1.4f, 2.4f) * u, bx = x;
            parts.Add(RoomsKit.Box(bx - 0.25f, 4 * u, bx + 0.25f, 4 * u + len * 0.4f));
            parts.Add((xx, yy) => { float v = (yy - 4 * u - len * 0.3f) / len; return v >= 0 && v <= 1 && MathF.Abs(xx - bx) < w * (0.3f + v) * (1 - v * v * 0.5f) + 0.3f * MathF.Sin(yy * 3 + bx); });
        }
        RoomsKit.Silhouette(r, RoomsKit.Or(parts.ToArray()), 0.6f);
        r.Notes.Add("bunches drying");
    }
}

public sealed class BarnArt : RoomArt
{
    protected override float Depth => 0.7f;
    protected override float Height => 0.9f;
    // The great doors open at the end on the day, its light poured down the threshing floor; hay
    // heaped either side; a cartwheel or a fork black in the foreground.
    protected override void Compose(Room r)
    {
        float u = r.K / 0.75f;
        bool wheel = r.R.Chance(0.5f);
        var m = RoomsKit.BackLit(r, WallKind.Planks, FloorKind.Straw, s: 0.36f, vy: 0.44f, gloom: 0.45f);
        RoomsKit.BackSun(r, 0.3f, 0.7f, 0f, 0.8f, door: true, slant: r.R.R(-0.2f, 0.2f));
        if (r.Li.Dark) { var (lx, ly) = RoomsKit.At(r, 0.62f, 0.55f, 0.5f); RoomsKit.Lantern(r, lx, ly, 0.45f); }
        RoomsKit.Settle(r, m, FloorKind.Straw);
        RoomsKit.Slab(r, 0.0f, 0.24f, 0.05f, 0.7f, 0.35f, 0.35f, Ramps.Straw, 0.7f, face: 0.7f, faceRamp: Ramps.Straw);
        RoomsKit.Slab(r, 0.78f, 1f, 0.05f, 0.55f, 0.45f, 0.45f, Ramps.Straw, 0.7f, face: 0.7f, faceRamp: Ramps.Straw);
        Kit.Put(r, Props.Trough, 0.75f, 0.75f, 12, 3);
        r.Haze(0.25f, 0.5f, 0f);
        RoomsKit.Shafts(r, 0.6f);
        if (wheel)
        {
            var (wx, wy) = RoomsKit.At(r, 0.3f, 0.98f, 0);
            float rad = 9 * RoomsKit.ScaleAt(r, 0.98f);
            RoomsKit.Silhouette(r, (x, y) =>
            {
                float dx = x - wx, dy = (y - (wy - rad)) * 1.6f, d = MathF.Sqrt(dx * dx + dy * dy);
                if (d > rad) return false;
                if (d > rad * 0.82f || d < rad * 0.18f) return true;
                float a = MathF.Atan2(dy, dx) * 8 / MathF.PI;
                return MathF.Abs(a - MathF.Round(a)) * MathF.Max(d, 1) < 0.7f;
            }, 0.7f);
            r.Notes.Add("a cartwheel");
        }
        else
        {
            var (fx, fy) = RoomsKit.At(r, 0.4f, 0.92f, 0);
            float sc = RoomsKit.ScaleAt(r, 0.95f);
            RoomsKit.Silhouette(r, RoomsKit.Or(RoomsKit.Bar(fx, fy + 1, fx + 6 * sc, fy - 26 * sc, 0.9f * sc),
                RoomsKit.Bar(fx + 4.4f * sc, fy - 18.5f * sc, fx + 7.6f * sc, fy - 19.5f * sc, 0.8f * sc),
                RoomsKit.Bar(fx + 4.6f * sc, fy - 19 * sc, fx + 4.6f * sc, fy - 25 * sc, 0.5f * sc), RoomsKit.Bar(fx + 7.4f * sc, fy - 19.5f * sc, fx + 8f * sc, fy - 25.5f * sc, 0.5f * sc),
                RoomsKit.Heap(r.N, fx - 6 * sc, r.H + 1, 18 * sc, 6 * sc)), 0.7f);
            r.Notes.Add("a pitchfork");
        }
    }
}

public sealed class ByreArt : RoomArt
{
    protected override float Depth => 0.7f;
    // The cows in a line down the byre, rumps to the viewer, each black against the light the
    // door at the end lays down the straw; the stalls' partitions down the other wall.
    protected override void Compose(Room r)
    {
        var m = RoomsKit.BackLit(r, WallKind.Wattle, FloorKind.Straw, s: 0.34f, vy: 0.42f, gloom: 0.5f);
        RoomsKit.BackSun(r, 0.05f, 0.35f, 0f, 0.75f, door: true, slant: r.R.R(0.05f, 0.25f));
        if (r.Li.Dark) { var (lx, ly) = RoomsKit.At(r, 0.75f, 0.4f, 0.6f); RoomsKit.Lantern(r, lx, ly, 0.45f); }
        RoomsKit.Settle(r, m, FloorKind.Straw);
        r.Litter("'`,", 0.05f, 0.5f);
        // The stalls' partitions and the cows in them, back to front.
        for (int i = 3; i >= 0; i--)
        {
            float t = 0.2f + i * 0.22f;
            RoomsKit.Slab(r, 0.6f, 0.98f, t - 0.01f, t + 0.01f, 0.32f, 0.32f, Ramps.Wood, 0.3f);
            var (cx, cy) = RoomsKit.At(r, 0.3f + 0.04f * i, t + 0.1f, 0);
            float sc = RoomsKit.ScaleAt(r, t + 0.1f);
            RoomsKit.Silhouette(r, Rump(cx, cy, sc, r.C.Sub("tail" + i).R(-1, 1)), 0.75f);
        }
        RoomsKit.Shafts(r, 0.5f);
        r.Notes.Add("cows in their stalls");
    }

    /// <summary>A cow seen from behind: haunches, tail, hocks, standing on (x, y).</summary>
    static Func<float, float, bool> Rump(float x, float y, float s, float swing) => RoomsKit.Or(
        RoomsKit.Ell(x, y - 12 * s, 6.5f * s, 5.5f * s), RoomsKit.Box(x - 6 * s, y - 14 * s, x + 6 * s, y - 9 * s),
        RoomsKit.Box(x - 5.5f * s, y - 9 * s, x - 3.2f * s, y), RoomsKit.Box(x + 3.2f * s, y - 9 * s, x + 5.5f * s, y),
        RoomsKit.Bar(x, y - 16.5f * s, x + swing * 1.5f * s, y - 5 * s, 0.6f * s), RoomsKit.Ell(x + swing * 1.5f * s, y - 4.5f * s, 0.7f * s, 1.2f * s),
        RoomsKit.Ell(x, y - 17 * s, 4.5f * s, 1.5f * s));
}

public sealed class LambingArt : RoomArt
{
    protected override float Depth => 0.6f;
    // Night work: a lantern on a post, pens of hurdles running away down both sides, ewes in the
    // straw; the nearest hurdle black across the foreground.
    protected override void Compose(Room r)
    {
        float u = r.K / 0.75f;
        var m = RoomsKit.BackLit(r, WallKind.Wattle, FloorKind.Straw, s: 0.38f, vy: 0.42f, gloom: 0.3f);
        var (lx, ly) = RoomsKit.At(r, 0.5f, 0.72f, 0.5f);
        RoomsKit.Lantern(r, lx, ly, 0.75f);
        RoomsKit.Settle(r, m, FloorKind.Straw);
        var (_, fy) = RoomsKit.At(r, 0.5f, 0.72f, 0);
        r.C.Line(r.C.Mat("post", Ramps.Wood, Edge.Linear, 7), lx, ly + 1, lx, fy, 0.6f, 0.3f, 0.4f);
        foreach (float X in new[] { 0.3f, 0.7f })
            for (int i = 3; i >= 0; i--)
            {
                float t = 0.1f + i * 0.22f;
                RoomsKit.Slab(r, X - 0.01f, X + 0.01f, t, t + 0.18f, 0.2f, 0.2f, Ramps.Wood, 0.35f);
            }
        var g = r.C.Sub("ewes");
        for (int i = 0; i < 4; i++)
        {
            float f = i % 2 == 0 ? g.R(0.08f, 0.22f) : g.R(0.78f, 0.92f);
            Kit.Sprite(r, Kit.Sheep, f, g.R(0.2f, 0.75f), 0.8f, 0.3f);
        }
        r.Litter("'`,", 0.06f, 0.6f);
        // A hurdle across the near edge: rails and uprights.
        float y0 = r.H * 0.82f, x1 = r.W * r.R.R(0.35f, 0.45f);
        RoomsKit.Silhouette(r, (x, y) =>
        {
            if (x > x1 || y < y0) return false;
            float rr = (y - y0) / (2.4f * u);
            bool rail = rr - MathF.Floor(rr) < 0.32f;
            float cx = x / (5 * u);
            bool up = cx - MathF.Floor(cx) < 0.18f;
            bool brace = MathF.Abs(((x + (y - y0)) / (5 * u)) % 1f) < 0.12f;
            return rail || up || brace || x > x1 - 1.2f * u;
        }, 0.7f);
        r.Notes.Add("ewes in the pens");
    }
}

public sealed class ShearingArt : RoomArt
{
    protected override float Depth => 0.6f;
    // The shearing floor in the door's light: the bench, fleeces heaped, wool on the boards; a
    // rolled fleece and the shears black in the foreground.
    protected override void Compose(Room r)
    {
        var m = RoomsKit.BackLit(r, WallKind.Planks, FloorKind.Boards, s: 0.42f, vy: 0.42f);
        RoomsKit.BackSun(r, 0.2f, 0.45f, 0f, 0.75f, door: true, slant: r.R.R(0f, 0.3f));
        RoomsKit.Settle(r, m, FloorKind.Boards);
        RoomsKit.Slab(r, 0.35f, 0.7f, 0.4f, 0.55f, 0.22f, 0.12f, yT: 0.45f);
        for (int i = 3; i >= 0; i--) Kit.Put(r, Props.Sack, 0.8f + (i % 2) * 0.08f, 0.15f + i * 0.12f, 6, 6, 0.3f);
        r.Litter("@&%", 0.05f, 0.4f);
        RoomsKit.Shafts(r, 0.5f);
        var (fx, fy) = RoomsKit.At(r, 0.4f, 0.95f, 0);
        float sc = RoomsKit.ScaleAt(r, 0.95f);
        RoomsKit.Silhouette(r, RoomsKit.Or(RoomsKit.Heap(r.N, fx, fy + 1, 16 * sc, 7 * sc, 5),
            RoomsKit.Bar(fx + 9 * sc, fy, fx + 15 * sc, fy - 5 * sc, 0.8f * sc), RoomsKit.Bar(fx + 10 * sc, fy - 1 * sc, fx + 16 * sc, fy - 3 * sc, 0.8f * sc),
            RoomsKit.Ell(fx + 9 * sc, fy - 0.2f * sc, 1.4f * sc, 1.4f * sc)), 0.7f);
        r.Notes.Add("fleeces");
    }
}

public sealed class DairyArt : RoomArt
{
    // A cool room of flags: the sun's panes across them and the long table of pans, cheeses on
    // the shelves, and a churn black in the light.
    protected override void Compose(Room r)
    {
        var m = RoomsKit.SideLit(r, WallKind.Plaster, FloorKind.Flags, cols: 2, rows: 3);
        RoomsKit.Settle(r, m, FloorKind.Flags, 3.6f);
        r.Shelves(0.02f, 0.98f, 0.25f, 3, "●○◘", 3.5f);
        Kit.Put(r, Props.Vat, 0.1f, 0.4f, 7, 6);
        RoomsKit.Slab(r, 0.4f, 0.62f, 0.25f, 0.75f, 0.3f, 0.06f, Ramps.Stone, 0.2f);
        RoomsKit.Along(r, 0.51f, 0.28f, 0.72f, 0.3f, "○◘o", 0.09f, 0.9f, 0.2f, tag: "pans");
        RoomsKit.Shafts(r);
        var (cx, cy) = RoomsKit.At(r, 0.36f, 0.95f, 0);
        float sc = RoomsKit.ScaleAt(r, 0.95f);
        RoomsKit.Silhouette(r, RoomsKit.Or((x, y) => y < cy + 1 && y > cy - 14 * sc && MathF.Abs(x - cx) < (3.4f - (cy - y) / (14 * sc) * 1.2f) * sc,
            RoomsKit.Box(cx - 2.6f * sc, cy - 15 * sc, cx + 2.6f * sc, cy - 14 * sc), RoomsKit.Box(cx - 0.35f * sc, cy - 21 * sc, cx + 0.35f * sc, cy - 14 * sc),
            RoomsKit.Box(cx - 1.4f * sc, cy - 21.5f * sc, cx + 1.4f * sc, cy - 20.8f * sc)), 0.7f);
        r.Notes.Add("a churn");
    }
}

public sealed class TackroomArt : RoomArt
{
    protected override float Depth => 0.3f;
    // Bridles and collars on the pegs, the small window's light; a saddle on its tree black in
    // the foreground.
    protected override void Compose(Room r)
    {
        var m = RoomsKit.SideLit(r, WallKind.Planks, FloorKind.Boards, s: 0.55f, cols: 1, rows: 2, t0: 0.3f, t1: 0.6f, v0: 0.4f, v1: 0.85f);
        RoomsKit.Settle(r, m, FloorKind.Boards);
        r.Hanging(0.02f, 0.98f, 0.12f, "Ω∩Uo", 2.5f);
        r.Hanging(0.1f, 0.9f, 0.4f, "Ω∩@", 3.5f);
        Kit.Put(r, Props.Chest, 0.15f, 0.4f, 9, 5);
        RoomsKit.Shafts(r);
        var (sx, sy) = RoomsKit.At(r, 0.5f, 0.92f, 0);
        float sc = RoomsKit.ScaleAt(r, 0.92f);
        float top = sy - 12 * sc;
        RoomsKit.Silhouette(r, RoomsKit.Or(
            (x, y) => { float dx = (x - sx) / (9 * sc); return MathF.Abs(dx) < 1 && y > top + 3 * sc * (1 - dx * dx) * 0.4f - (MathF.Abs(dx) > 0.75f ? 2 * sc * (MathF.Abs(dx) - 0.75f) * 4 : 0) && y < top + 4 * sc + 3 * sc * MathF.Abs(dx); },
            RoomsKit.Box(sx - 6.5f * sc, top + 3 * sc, sx - 5.3f * sc, top + 9 * sc), RoomsKit.Ell(sx - 5.9f * sc, top + 9.5f * sc, 1.2f * sc, 0.8f * sc),
            RoomsKit.Box(sx - 1 * sc, top + 4 * sc, sx + 1 * sc, sy + 1), RoomsKit.Box(sx - 6 * sc, sy - 1 * sc, sx + 6 * sc, sy + 1)), 0.75f);
        r.Notes.Add("a saddle");
    }
}

public sealed class FodderArt : RoomArt
{
    // Bales stacked to the rafters, the high window's light over them and down; sacks; the
    // nearest bale black, its twine catching the light.
    protected override void Compose(Room r)
    {
        float u = r.K / 0.75f;
        var m = RoomsKit.BackLit(r, WallKind.Planks, FloorKind.Straw, s: 0.4f, vy: 0.44f, gloom: 0.5f);
        RoomsKit.BackSun(r, 0.4f, 0.6f, 0.55f, 0.85f, 2, 2, r.R.R(-0.3f, 0.3f));
        RoomsKit.Settle(r, m, FloorKind.Straw);
        for (int k = 0; k < 3; k++)
        {
            RoomsKit.Slab(r, 0.02f, 0.3f - k * 0.04f, 0.1f, 0.75f - k * 0.1f, 0.18f + k * 0.17f, 0.17f, Ramps.Straw, 0.7f, face: 0.8f, faceRamp: Ramps.Straw);
            RoomsKit.Slab(r, 0.72f + k * 0.04f, 0.98f, 0.1f, 0.6f - k * 0.1f, 0.18f + k * 0.17f, 0.17f, Ramps.Straw, 0.7f, face: 0.8f, faceRamp: Ramps.Straw);
        }
        for (int i = 0; i < 3; i++) Kit.Put(r, Props.Sack, 0.45f + i * 0.08f, 0.2f, 6, 5, 0.4f);
        r.Haze(0.25f, 0.5f, 0f);
        RoomsKit.Shafts(r, 0.7f);
        var (bx, by) = RoomsKit.At(r, 0.42f, 0.92f, 0);
        float sc = RoomsKit.ScaleAt(r, 0.92f);
        RoomsKit.Silhouette(r, (x, y) => RoomsKit.InRect(x, y, bx - 8 * sc, by - 6 * sc, bx + 8 * sc, by + 1) && MathF.Abs(x - bx + 3 * sc) > 0.3f && MathF.Abs(x - bx - 3 * sc) > 0.3f, 0.8f);
        r.Notes.Add("bales");
    }
}

public sealed class ShedArt : RoomArt
{
    protected override float Depth => 0.35f;
    // A narrow shed: the door ajar on a blade of daylight, the spade, rake and fork leaning black
    // against it; a sack, a crate.
    protected override void Compose(Room r)
    {
        var m = RoomsKit.BackLit(r, WallKind.Planks, FloorKind.Earth, s: 0.5f, vy: 0.45f, gloom: 0.35f, wander: 0.13f, deep: 0.2f);
        float df = r.R.R(0.35f, 0.65f);
        RoomsKit.BackSun(r, df - 0.06f, df + 0.06f, 0f, 0.8f, door: true, slant: (0.5f - df) * 0.8f);
        RoomsKit.Settle(r, m, FloorKind.Earth);
        r.Hanging(0.05f, 0.35f, 0.2f, "⌐¬/\\╒", 2.5f);
        Kit.Put(r, Props.Crate, 0.15f, 0.4f, 7, 6); Kit.Put(r, Props.Sack, 0.85f, 0.5f, 6, 5);
        r.Litter("·~", 0.04f, 0.4f);
        RoomsKit.Shafts(r, 0.6f);
        var (dx, dy) = RoomsKit.At(r, df, 0.8f, 0);
        float sc = RoomsKit.ScaleAt(r, 0.8f) * 1.1f, bx = dx;
        RoomsKit.Silhouette(r, RoomsKit.Or(
            RoomsKit.Bar(bx - 6 * sc, dy, bx - 2 * sc, dy - 22 * sc, 0.8f * sc), RoomsKit.Box(bx - 8 * sc, dy - 3.5f * sc, bx - 4.2f * sc, dy),
            RoomsKit.Bar(bx + 1 * sc, dy, bx + 3 * sc, dy - 24 * sc, 0.7f * sc), RoomsKit.Bar(bx + 0.5f * sc, dy - 23 * sc, bx + 5.5f * sc, dy - 24.5f * sc, 0.7f * sc),
            RoomsKit.Bar(bx + 7 * sc, dy, bx + 6 * sc, dy - 20 * sc, 0.7f * sc), RoomsKit.Bar(bx + 4.5f * sc, dy - 20 * sc, bx + 7.5f * sc, dy - 20 * sc, 0.6f * sc),
            RoomsKit.Bar(bx + 4.6f * sc, dy - 20 * sc, bx + 4.4f * sc, dy - 24 * sc, 0.4f * sc), RoomsKit.Bar(bx + 7.4f * sc, dy - 20 * sc, bx + 7.8f * sc, dy - 24 * sc, 0.4f * sc)), 0.8f);
        r.Notes.Add("tools against the door");
    }
}

public sealed class CoopArt : RoomArt
{
    protected override float Depth => 0.3f;
    // Nest boxes along the wall, hens on them and in the straw, the small window's light; a hen
    // on the near perch black against it.
    protected override void Compose(Room r)
    {
        var m = RoomsKit.SideLit(r, WallKind.Planks, FloorKind.Straw, s: 0.55f, cols: 2, rows: 2, t0: 0.25f, t1: 0.6f, v0: 0.45f, v1: 0.85f);
        RoomsKit.Settle(r, m, FloorKind.Straw);
        r.Shelves(0.02f, 0.7f, 0.35f, 2, "@0o", 4);
        r.Litter("'`·", 0.08f, 0.5f);
        Kit.Sprite(r, Kit.Hen, 0.45f, 0.5f); Kit.Sprite(r, Kit.Hen, 0.62f, 0.75f); Kit.Sprite(r, Kit.Hen, 0.3f, 0.65f);
        RoomsKit.Shafts(r);
        float y0 = r.H * 0.6f, u = r.K / 0.75f, hx = r.W * r.R.R(0.3f, 0.6f);
        RoomsKit.Silhouette(r, RoomsKit.Or(RoomsKit.Box(-1, y0, r.W + 1, y0 + 1.2f * u),
            RoomsKit.Ell(hx, y0 - 3 * u, 4 * u, 3 * u), RoomsKit.Ell(hx + 3.6f * u, y0 - 6 * u, 1.6f * u, 1.7f * u), RoomsKit.Bar(hx + 5 * u, y0 - 6 * u, hx + 6.4f * u, y0 - 5.6f * u, 0.8f * u),
            (x, y) => y > y0 - 7 * u && y < y0 - 2 * u && x < hx - 2 * u && x > hx - 6.5f * u && y > y0 - 2 * u - (hx - 2 * u - x) * 1.1f,
            RoomsKit.Box(hx + 3.3f * u, y0 - 8.4f * u, hx + 3.9f * u, y0 - 7.4f * u)), 0.7f);
        r.Notes.Add("a hen on the perch");
    }
}

public sealed class PigstyArt : LandArt
{
    // The sty as the crop field is drawn: mud trodden in ruts to the vanishing point, the sty's
    // roof on the horizon with a copse, the hurdle fence running in as the leading line, pigs in
    // the wallow and the nearest rail big across the foreground.
    protected override void Compose(Land l)
    {
        l.Heavens(l.R.R(0.5f, 0.56f), 0.3f);
        l.Relief(ReliefKind.Hills, 3, 0.2f);
        l.Hedge(l.R.R(1.5f, 2.5f));
        l.Copse(false, l.R.R(0.7f, 1f));
        l.Ground(GroundKind.Mud);
        l.Water(l.Pond(l.W * l.R.R(0.3f, 0.6f), 0.5f, 10, 0.4f), 0.8f, 0.5f);
        bool left = l.R.Chance(0.5f);
        l.Hut(l.W * (left ? l.R.R(0.72f, 0.85f) : l.R.R(0.15f, 0.28f)), 0.08f, 10, 4, lit: true, thatch: true);
        int plan = l.R.I(0, 3);
        if (plan != 1) l.LeadFence(l.R.Chance(0.5f) ? -1 : 1, 10, 5f);
        Livestock.Flock(l, LivestockKind.Pig, l.R.I(2, 5), l.W * 0.08f, l.W * 0.92f, 0.2f, 0.5f, grazing: 0.7f);
        l.Near("~-≈,", 0.3f, 0.5f, 0.3f, 0.15f);
        if (plan == 1)
        {
            // The sty's wall across the foreground, the pigs nosing at it from the near side.
            float wd = l.R.R(0.7f, 0.8f);
            Pens.Run(l, PenWall.Drystone, -1, wd + l.R.R(-0.04f, 0.04f), l.W + 1, wd + l.R.R(-0.04f, 0.04f), l.R.R(2.2f, 2.8f));
            Livestock.Flock(l, LivestockKind.Pig, l.R.I(1, 3), l.W * 0.15f, l.W * 0.85f, 0.85f, 1f, 1.2f, grazing: 0.8f, tag: "near");
            l.Notes.Add("the sty wall");
            l.Birds(l.R.I(1, 4), 0.25f, 0.6f);
            return;
        }
        if (plan == 2)
        {
            // A wattle pen in the wallow, a big pig at its gap.
            Pens.Run(l, PenWall.Wattle, l.W * l.R.R(0.02f, 0.15f), 0.68f, l.W * l.R.R(0.85f, 0.98f), 0.68f, 1.7f, l.R.R(0.3f, 0.7f));
            Livestock.Draw(l, LivestockKind.Pig, l.W * l.R.R(0.3f, 0.7f), 0.9f, l.R.Pick(-1, 1), 1.4f, true);
            l.Notes.Add("a pig at the pen's gap");
            l.Birds(l.R.I(1, 4), 0.25f, 0.6f);
            return;
        }
        // The sow, near and low against the sky: her back rises over the horizon.
        float cx = l.W * l.R.R(0.3f, 0.7f), cy = l.H * 0.84f, rx = l.W * l.R.R(0.14f, 0.2f), ry = (cy - l.Horizon) * 1.3f;
        float hd = left ? -1 : 1, hx = cx + hd * rx * 1.05f, hy = cy - ry * 0.5f, u = l.K / 0.75f;
        RoomsKit.Silhouette(l, RoomsKit.Or(
            RoomsKit.Ell(cx, cy, rx, ry),
            RoomsKit.Ell(hx, hy, rx * 0.36f, ry * 0.36f),
            RoomsKit.Box(MathF.Min(hx, hx + hd * rx * 0.56f), hy - 0.6f * u, MathF.Max(hx, hx + hd * rx * 0.56f), hy + 2.2f * u),
            (x, y) => { float t = (hx - x) * hd; return t > -1 * u && t < 4 * u && y < hy - ry * 0.25f && y > hy - ry * 0.25f - (4 * u - t) * 0.9f; },
            RoomsKit.Bar(cx - hd * rx * 0.95f, cy - ry * 0.4f, cx - hd * rx * 1.12f, cy - ry * 0.65f, 0.6f * u)), 0.75f);
        l.Notes.Add("the sow");
        l.Birds(l.R.I(1, 4), 0.25f, 0.6f);
    }
}
