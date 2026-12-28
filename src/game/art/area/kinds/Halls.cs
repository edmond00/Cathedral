#nullable disable
namespace Cathedral.Game.AreaArt;

// The rooms of strongholds, abbeys, colleges and towns (the shops of a city are in Shops.cs).

public sealed class GatehouseArt : RoomArt
{
    // The gate passage. Open on the day outside with the portcullis hung half down in its mouth, the
    // bars black against the light and their shadow down the passage; or shut, its two great leaves
    // barred across, and only the wicket in one of them open on the light.
    protected override void Compose(Room r)
    {
        int v = Work.Plan(r, 2);
        var h = new Hall(r, 0.5f, 0.3f, 0.42f, 0.35f, r.R.R(0.42f, 0.58f), r.R.R(0.42f, 0.58f), 1f);
        h.Wall = h.Ashlar(0.5f, 1.1f); h.Floor = h.Flags(1.1f); h.Ceil = h.Ribbed(4f);
        float gw = (h.Xr - h.Xl) / h.M * 0.62f, gh = (h.Yf - h.Yc) / h.M + h.Rise / h.M * 0.6f;
        float wk = v == 1 ? (h.R.Chance(0.5f) ? -1 : 1) * gw * 0.22f : 0;
        if (v == 0)
        {
            var gate = h.BackOpening(0.5f, gw, gh, HallOpen.Outside, arch: true);
            gate.Mullions = 6; gate.BarW = 0.07f; gate.BarTo = h.R.R(0.35f, 0.6f);
        }
        else h.BackOpening(0.5f + wk / Work.Wide(h), 0.8f, 1.7f, HallOpen.Outside, arch: false, sill: 0.15f);
        h.Shell(); h.Corners();
        var iron = h.Metal(0.15f);
        if (v == 1)
        {
            // The leaves: boards upright, iron straps across, studs; the wicket cut out of one.
            var leaf = h.Stuff(Ramps.Wood, 0.4f, 0.04f, 0.95f, (u, vv, f) =>
            {
                float q = vv / 0.7f, fq = q - MathF.Floor(q), b = u / 0.22f, fb = b - MathF.Floor(b);
                if (fq < 0.12f) return -0.4f;
                return fb < 0.1f ? 0.35f : 0.7f + 0.25f * h.N.Fbm(u * 3, vv * 2, 2);
            }, new[] { " ", ".", ":", "=", "≡", "#" });
            float lh = MathF.Min(gh - 0.4f, (h.Yf - h.Yc) / h.M - 0.2f), W = Work.Wide(h), x0 = 0.5f * W - gw / 2;
            float wx0 = 0.5f * W + wk - 0.4f, wx1 = wx0 + 0.8f, wy = 1.85f;
            void Panel(float m0, float m1, float y0, float y1) { if (m1 - m0 > 0.05f && y1 - y0 > 0.05f) h.Box(leaf, (m0 + m1) / 2 / W, 0.012f, m1 - m0, 0.2f, y1 - y0, y0); }
            Panel(x0, wx0, 0, lh); Panel(wx1, x0 + gw, 0, lh); Panel(wx0, wx1, wy, lh);
            h.Box(h.Wood(0.3f), 0.5f, 0.03f, 0.12f, 0.24f, lh);                              // where the leaves meet
            h.Box(h.Wood(0.35f), 0.5f, 0.04f, gw + 0.6f, 0.25f, 0.28f, lh * 0.42f);          // the bar across
            foreach (float e in new[] { -1f, 1f }) h.Box(iron, 0.5f + e * (gw / 2 + 0.15f) / W, 0.04f, 0.2f, 0.3f, 0.4f, lh * 0.42f - 0.06f);
            h.Notes.Add("the gate barred, the wicket open");
        }
        else h.Notes.Add("the portcullis half down");
        int side = h.R.Chance(0.5f) ? -1 : 1;
        float ba = side < 0 ? 0.14f : 0.86f, bd = h.R.R(0.55f, 0.75f);
        h.Drum(iron, ba, bd, 0.3f, 0.25f, 0.65f);
        h.Box(iron, ba, bd, 0.06f, 0.06f, 0.65f);
        h.Fire(h.XOf(ba), h.YUp(0.9f), h.ZOf(bd), 0.5f, 0.6f, 0.85f, 7f);
        h.Notes.Add("brazier");
        h.WallGoods(-side, 0.3f, 0.6f, 1.7f, "o¬♀", 0.45f, 0.5f);   // the key pegs
        h.Air();
    }
}

public sealed class CorridorArt : RoomArt
{
    protected override void Compose(Room r)
    {
        int v = r.R.Chance(0.5f) ? 1 : 0;   // two compositions, chosen by the seed
        // A vaulted passage lit by torches on both walls, or a cloister walk seen from one side,
        // its arcade of windows throwing their light across the flags.
        var h = v == 1
            ? new Hall(r, 0.46f, 0.18f, 0.32f, 0.45f, r.R.R(0.3f, 0.4f), 0.3f, 0f)
            : new Hall(r, 0.45f, 0.16f, 0.3f, 0.42f, r.R.R(0.42f, 0.58f), 0.5f, 1f);
        h.Wall = h.Ashlar(0.5f, 1f); h.Floor = h.Flags(0.9f); h.Ceil = v == 1 ? h.Joists(1.4f) : h.Ribbed(3f);
        h.BackOpening(0.5f, 1.2f, 2.3f, h.R.Chance(0.4f) ? HallOpen.Outside : HallOpen.Dark, arch: v != 1);
        if (v == 1) h.SideWindows(1, 4, 0.05f, 0.65f, 0.9f, 2.6f, 0.9f, arch: true, toward: -0.2f);
        h.Shell(); h.Corners();
        for (int i = 0; i < 4; i++)
        {
            int side = (i % 2 == 0) == (v == 1) ? 1 : -1;
            if (v == 1 && side > 0) continue;
            h.Sconce(side, 0.12f + i * 0.28f, 1.9f, 0.6f, 5f);
        }
        h.Air();
    }
}

public sealed class RefectoryArt : RoomArt
{
    protected override void Compose(Room r)
    {
        int v = r.R.Chance(0.5f) ? 1 : 0;   // two compositions, chosen by the seed
        // One high table down the middle seen from its foot, or two long tables down the hall.
        var h = v == 1
            ? new Hall(r, 0.4f, 0.3f, 0.32f, 0.5f, r.R.R(0.45f, 0.55f), 0.5f, 0f)
            : new Hall(r, 0.42f, 0.32f, 0.38f, 0.32f, r.R.R(0.42f, 0.58f), 0.5f, 0f);
        h.Wall = h.Ashlar(0.55f, 1.2f); h.Floor = h.Flags(1.2f); h.Ceil = h.Joists(1.3f);
        h.SideWindows(-1, 3, 0.1f, 0.65f, 2.2f, 4.2f, 1.1f, arch: true);
        if (v == 1) h.BackWindow(0.5f, 2f, 4f, 1.6f);
        h.Shell(); h.Corners();
        var wood = h.Wood();
        if (v == 1)
        {
            h.Table(wood, 0.5f, 0.55f, 1.3f, (h.ZOf(0.05f) - h.ZOf(1.15f)) / h.M, 0.8f);
            h.Bench(wood, 0.33f, 0.58f, 0.4f, (h.ZOf(0.08f) - h.ZOf(1.1f)) / h.M);
            h.Bench(wood, 0.67f, 0.58f, 0.4f, (h.ZOf(0.08f) - h.ZOf(1.1f)) / h.M);
            h.Goods("o∪ø", h.XOf(0.5f) - 0.4f * h.M, h.YUp(0.85f), h.ZOf(0.1f), h.XOf(0.5f) - 0.4f * h.M, h.YUp(0.85f), h.ZOf(1.05f), 0.9f, 0.4f, 0f);
            h.Goods("o∪ø", h.XOf(0.5f) + 0.4f * h.M, h.YUp(0.85f), h.ZOf(0.1f), h.XOf(0.5f) + 0.4f * h.M, h.YUp(0.85f), h.ZOf(1.05f), 0.9f, 0.4f, 0f);
        }
        else
        {
            float len = (h.ZOf(0.12f) - h.ZOf(1.2f)) / h.M;
            foreach (float a in new[] { 0.3f, 0.7f })
            {
                h.Table(wood, a, 0.66f, 1f, len);
                h.Bench(wood, a - 0.09f, 0.68f, 0.35f, len); h.Bench(wood, a + 0.09f, 0.68f, 0.35f, len);
                h.Goods("o∪", h.XOf(a), h.YUp(0.85f), h.ZOf(0.15f), h.XOf(a), h.YUp(0.85f), h.ZOf(1.1f), 1.1f, 0.4f, 0f, 1f, 0.6f);
            }
        }
        // The reader's pulpit at the far end, on its step.
        h.Box(h.Stone(), 0.5f, 0.03f, 2f, 1f, 0.4f);
        h.Lectern(wood, 0.5f, 0.04f, 1.25f);
        h.Air();
    }
}

public sealed class BathhouseArt : RoomArt
{
    protected override void Compose(Room r)
    {
        int v = r.R.Chance(0.5f) ? 1 : 0;   // two compositions, chosen by the seed
        var h = v == 1
            ? new Hall(r, 0.36f, 0.4f, 0.32f, 0.5f, r.R.R(0.44f, 0.56f), 0.5f, 1f)
            : new Hall(r, 0.44f, 0.36f, 0.34f, 0.4f, r.R.R(0.44f, 0.56f), 0.5f, 1f);
        h.Wall = h.Ashlar(0.4f, 0.8f); h.Floor = h.Tiles(0.7f); h.Ceil = h.Ribbed(2f);
        h.HazeK = 1.8f;
        h.Pool(0.2f, 0.8f, 0.22f, 0.85f);
        if (v == 1) h.BackWindow(0.5f, 1.4f, 3.6f, 2.2f);
        else { h.Skylight(0.42f, 0.58f, 0.4f, 0.55f); h.BackWindow(0.5f, 1.2f, 3f, 1.4f, light: false); }
        h.Shell(); h.Corners();
        var stone = h.Stone(0.9f);
        float w = (h.Xr - h.Xl) / h.M;
        // The lip of the pool, and the steps down into it.
        h.Box(stone, 0.5f, 0.205f, w * 0.64f, 0.35f, 0.25f);
        h.Box(stone, 0.185f, 0.53f, 0.35f, (h.ZOf(0.22f) - h.ZOf(0.85f)) / h.M, 0.25f);
        h.Box(stone, 0.815f, 0.53f, 0.35f, (h.ZOf(0.22f) - h.ZOf(0.85f)) / h.M, 0.25f);
        h.Drum(h.Metal(0.2f), 0.08f, 0.45f, 0.3f, 0.25f, 0.6f);
        h.Fire(h.XOf(0.08f), h.YUp(0.85f), h.ZOf(0.45f), 0.45f, 0.5f, 0.8f, 6f);
        h.Notes.Add("steam");
        h.Air(0.3f);
    }
}

public sealed class LatrineArt : RoomArt
{
    // A privy of boards: the seat across its back wall, three holes in it, a high window. Or the
    // common latrine of a stone house: a vaulted room, a bench of seats down one wall and the water
    // running in its channel at their feet, the light from slits in the other wall.
    protected override void Compose(Room r)
    {
        if (Work.Plan(r, 2) == 1) { Channel(r); return; }
        var h = new Hall(r, 0.42f, 0.46f, 0.42f, 0.6f, r.R.R(0.42f, 0.58f), 0.5f, 0f);
        h.Wall = h.Ashlar(0.4f, 0.8f); h.Floor = h.Flags(0.8f); h.Ceil = h.Joists(0.9f);
        h.BackWindow(0.75f, 1.9f, 2.5f, 0.3f, arch: false, bars: false);
        h.Shell(); h.Corners();
        var stone = h.Stone(0.85f); var wood = h.Wood(0.35f);
        h.Box(wood, 0.5f, 0.07f, (h.Xr - h.Xl) / h.M, 0.7f, 0.5f);
        for (int i = 0; i < 3; i++) h.Goods("O", h.XOf(0.25f + i * 0.25f), h.YUp(0.52f), h.ZOf(0.07f), h.XOf(0.25f + i * 0.25f), h.YUp(0.52f), h.ZOf(0.07f), 1f, 0f, 0.1f, 0.35f, 1f);
        h.Barrel(wood, 0.8f, 0.85f, 0.25f, 0.45f);
        h.Notes.Add("a privy seat");
        h.Air();
    }

    static void Channel(Room r)
    {
        int side = r.R.Chance(0.5f) ? -1 : 1;
        var h = new Hall(r, r.R.R(0.44f, 0.5f), r.R.R(0.3f, 0.38f), r.R.R(0.4f, 0.46f), r.R.R(0.5f, 0.58f), r.R.R(0.44f, 0.56f), 0.5f + side * 0.12f, 1f);
        h.Wall = h.Ashlar(0.35f, 0.7f); h.Floor = h.Flags(0.6f); h.Ceil = h.Ribbed(2.5f);
        h.SideWindows(-side, 2, 0.15f, 0.6f, 1.9f, 2.6f, 0.3f, arch: true, toward: -0.2f, bars: false);
        float c0 = side < 0 ? Work.A(h, 0.72f) : 1 - Work.A(h, 1.32f), c1 = c0 + Work.A(h, 0.6f);
        h.Pool(c0, c1, 0.02f, 1.02f);   // the channel, an opening in the floor: before the shell
        h.Shell(); h.Corners();
        float w = Work.Wide(h), k = h.M / (1 - h.Zn), deep = Work.Deep(h);
        var stone = h.Stone(1.3f); var wood = h.Wood(0.4f);
        // The bench of seats down the wall, the water running in its channel at their feet.
        float ba = side < 0 ? Work.A(h, 0.35f) : 1 - Work.A(h, 0.35f);
        h.Box(stone, ba, 0.5f, 0.7f, deep * 0.95f, 0.5f);
        // A low screen of boards between each seat and the next, and the hole in each.
        var boards = h.Wood(0.5f);
        for (float m = 0.2f; m < deep * 0.95f; m += 0.8f)
        {
            float d = 0.03f + Work.D(h, m);
            if (d > 1f) break;
            h.Box(boards, ba, d, 0.7f, 0.05f, 1.25f);
            float hd = d + Work.D(h, 0.4f);
            if (hd < 1f) h.Goods("●", h.XOf(ba), h.YUp(0.52f), h.ZOf(hd), h.XOf(ba), h.YUp(0.52f), h.ZOf(hd), 1f, 0f, 0.15f, 0.1f, 1f);
        }
        h.Bench(wood, 1 - ba, 0.75f, 0.4f, 1.6f, 0.45f);
        h.Drum(wood, 1 - ba, 0.32f, 0.22f, 0.4f, 0, 0.1f, true);   // the bucket
        h.Notes.Add("seats over a running channel");
        h.Air(0.45f);
    }
}

public sealed class CellArt : RoomArt
{
    protected override void Compose(Room r)
    {
        var h = new Hall(r, 0.36f, 0.5f, 0.46f, 0.6f, r.R.R(0.4f, 0.6f), 0.5f, 0.8f);
        h.Wall = h.Ashlar(0.45f, 0.9f); h.Floor = h.Earth(Ramps.Straw); h.Ceil = h.Ribbed(3f);
        h.Amb *= 0.6f;
        // The one window, high and barred: its light falls in a barred patch on the straw.
        var win = h.SideOpening(1, 0.25f, 0.7f, 0.8f, HallOpen.Glass, true, 1.9f);
        win.Mullions = 3; win.Transom = true; win.BarW = 0.08f;
        h.LightThrough(win, -0.3f);
        h.Shell(); h.Corners();
        var wood = h.Wood(0.3f);
        h.Box(wood, 0.25f, 0.2f, 0.9f, 2f, 0.45f);
        h.Box(h.Cloth(0.2f), 0.25f, 0.2f, 0.8f, 1.9f, 0.1f, 0.45f);
        h.Barrel(wood, 0.82f, 0.85f, 0.2f, 0.4f);
        h.Candle(h.XOf(0.85f), h.YUp(0.45f), h.ZOf(0.85f), 0.45f, 3f);
        h.Air(0.45f);
    }
}

public sealed class ChapelArt : RoomArt
{
    // The nave: benches either side of the aisle to the altar under the great window. Or a chantry,
    // low and vaulted: the altar to one side under its painted panel, the founder's tomb near the eye
    // with his effigy on it, a lamp burning before them.
    protected override void Compose(Room r)
    {
        if (Work.Plan(r, 2) == 1) { Chantry(r); return; }
        var h = new Hall(r, 0.46f, 0.3f, 0.34f, 0.3f, r.R.R(0.44f, 0.56f), 0.5f, 0.9f);
        h.Wall = h.Ashlar(); h.Floor = h.Tiles(1.1f); h.Ceil = h.Ribbed(2.4f);
        h.SideWindows(-1, 2, 0.15f, 0.5f, 2.6f, 5f, 1.2f);
        h.BackWindow(0.5f, 2.4f, 6.5f, 2.2f);
        h.Shell(); h.Corners();
        var stone = h.Stone(); var wood = h.Wood(0.5f);
        h.Box(stone, 0.5f, 0.08f, 4f, 2f, 0.3f);
        h.Box(stone, 0.5f, 0.07f, 2.4f, 1f, 1.1f, 0.3f);
        h.Box(h.Cloth(0.1f, 0.7f), 0.5f, 0.07f, 2.5f, 1.05f, 0.08f, 1.32f);
        foreach (float a in new[] { 0.4f, 0.6f }) h.Candle(h.XOf(a), h.YUp(1.45f), h.ZOf(0.07f));
        h.Box(h.Cloth(0.05f, 0.75f), 0.5f, 0.7f, 1.4f, (h.ZOf(0.2f) - h.ZOf(1.3f)) / h.M, 0.02f);   // the runner down the aisle
        int n = 4;
        for (int i = 0; i < n; i++)
        {
            float d = 0.42f + i * 0.2f;
            foreach (float a in new[] { 0.24f, 0.76f }) h.Bench(wood, a, d, 3.6f, 0.5f, 0.45f, 0.55f);
        }
        h.Notes.Add("the nave");
        h.Air();
    }

    static void Chantry(Room r)
    {
        int side = r.R.Chance(0.5f) ? -1 : 1;
        var h = new Hall(r, r.R.R(0.44f, 0.5f), r.R.R(0.42f, 0.5f), r.R.R(0.4f, 0.46f), r.R.R(0.45f, 0.52f), r.R.R(0.44f, 0.56f), 0.5f, 1f);
        h.Wall = h.Ashlar(r.R.R(0.35f, 0.45f), r.R.R(0.7f, 0.9f)); h.Floor = h.Flags(r.R.R(0.7f, 0.9f)); h.Ceil = h.Ribbed(r.R.R(1.6f, 2.2f));
        float w = Work.Wide(h), k = h.M / (1 - h.Zn);
        float aa = side < 0 ? r.R.R(0.3f, 0.36f) : r.R.R(0.64f, 0.7f);
        h.BackWindow(1 - aa, 1.6f, 3.4f, 0.55f, arch: true);
        h.SideWindows(-side, 1, 0.55f, 0.55f, 1.5f, 3.2f, 0.6f, arch: true, toward: -0.1f);
        h.Shell(); h.Corners();
        var stone = h.Stone(0.95f); var pale = h.Stone(1.3f);
        // The altar and its painted panel: figures in a row, gilt.
        h.Box(stone, aa, 0.06f, 1.8f, 0.85f, 1f);
        h.Box(h.Cloth(0.1f, 0.6f), aa, 0.06f, 1.9f, 0.9f, 0.06f, 1f);
        var panel = h.Stuff(Ramps.Plaster, 0.75f, 0.15f, 1.05f, (u, vv, f) =>
        {
            float q = u / 0.32f, fq = q - MathF.Floor(q), y = vv - 1.2f;
            if (fq < 0.08f || y < 0.06f) return -0.5f;
            float cx = MathF.Abs(fq - 0.54f) * 0.32f;
            return (y < 0.75f && cx < 0.07f + 0.03f * MathF.Sin(y * 6)) || (y > 0.75f && y < 0.95f && cx < 0.06f) ? 1.1f : 0.45f;
        });
        h.Box(panel, aa, 0.02f, 1.6f, 0.06f, 1.2f, 1.2f);
        foreach (float e in new[] { -0.55f, 0.55f }) h.Candle(h.XOf(aa + e / w), h.YUp(1.3f), h.ZOf(0.06f), 0.5f, 4f);
        // The tomb chest near the eye, the effigy laid on it, hands joined, feet toward the altar.
        float ta = side < 0 ? r.R.R(0.6f, 0.68f) : r.R.R(0.32f, 0.4f), td = r.R.R(0.72f, 0.8f);
        var chest = h.Stuff(Ramps.Stone, 0.06f, 0.04f, 0.95f, (u, vv, f) =>
        {
            if (f == Hall.Face.Floor) return 0.9f;
            float q = u / 0.45f, fq = q - MathF.Floor(q);
            return (fq < 0.08f || fq > 0.92f || vv < 0.12f || vv > 0.78f) ? 0.55f : 0.95f;
        });
        h.Hanging(0.5f, r.R.R(0.3f, 0.45f), 2.6f, h.Li.Dark ? 0.75f : 0.5f, 7f);
        h.Notes.Add("a tomb with its effigy");
        h.Box(chest, ta, td, 1f, 2.1f, 0.9f);
        h.Box(pale, ta, td, 1.1f, 2.2f, 0.1f, 0.9f);
        h.Box(pale, ta, td + 0.1f * k, 0.5f, 1.5f, 0.22f, 1f);
        h.Drum(pale, ta, td - 0.78f * k, 0.15f, 0.2f, 1f, 0.3f, true);
        h.Box(pale, ta, td - 0.92f * k, 0.6f, 0.2f, 0.15f, 1f);
        h.Box(pale, ta, td + 0.95f * k, 0.32f, 0.18f, 0.28f, 1f);
        // Four tall candles stand at its corners, as at a hearse.
        var iron = h.Metal(0.3f);
        foreach (float ex in new[] { -0.75f, 0.75f }) foreach (float ez in new[] { -1.3f, 1.3f })
        {
            float ca = ta + ex / w, cd = td + ez * k;
            h.Box(iron, ca, cd, 0.05f, 0.05f, 1.35f);
            h.Drum(iron, ca, cd, 0.14f, 0.05f, 0f);
            h.Candle(h.XOf(ca), h.YUp(1.35f), h.ZOf(cd), 0.55f, 3.5f);
        }
        h.Air(0.4f);
    }
}

public sealed class SanctumArt : RoomArt
{
    protected override void Compose(Room r)
    {
        int v = r.R.Chance(0.5f) ? 1 : 0;   // two compositions, chosen by the seed
        // Lit from above through a shaft in a flat ceiling, or by two hanging lamps under a vault.
        var h = v == 1
            ? new Hall(r, 0.44f, 0.36f, 0.36f, 0.34f, r.R.R(0.44f, 0.56f), 0.5f, 1f)
            : new Hall(r, 0.42f, 0.36f, 0.36f, 0.34f, r.R.R(0.44f, 0.56f), 0.5f, 0f);
        h.Wall = h.Ashlar(0.6f, 1.2f); h.Floor = h.Tiles(0.9f); h.Ceil = h.Rise > 0 ? h.Ribbed(2f) : h.Joists(1.4f);
        h.Amb *= 0.55f;
        float ad = 0.55f;
        if (v == 0) h.Skylight(0.4f, 0.6f, ad - 0.12f, ad + 0.04f);
        h.BackOpening(0.5f, 2.2f, 3.4f, HallOpen.Niche);
        h.Shell(); h.Corners();
        var stone = h.Stone(0.95f);
        h.Box(stone, 0.5f, ad, 3.2f, 2.2f, 0.3f);
        h.Box(stone, 0.5f, ad, 2.2f, 1.1f, 1f, 0.3f);
        h.Box(h.Cloth(0.15f, 0.75f), 0.5f, ad, 2.3f, 1.15f, 0.08f, 1.3f);
        h.Goods("†", h.XOf(0.5f), h.YUp(1.6f), h.ZOf(ad), h.XOf(0.5f), h.YUp(1.6f), h.ZOf(ad), 1f, 0.8f, 0f, 1f, 1f);
        foreach (float a in new[] { 0.36f, 0.64f })
        {
            h.Box(h.Metal(0.6f), a, ad, 0.1f, 0.1f, 1.3f);
            h.Candle(h.XOf(a), h.YUp(1.3f), h.ZOf(ad), 0.5f, 4f);
        }
        for (int i = 0; i < 5; i++) h.Candle(h.XOf(0.3f + i * 0.1f), h.YUp(0.45f), h.ZOf(0.04f), 0.25f, 2.5f);
        if (v == 1) foreach (float a in new[] { 0.2f, 0.8f }) h.Hanging(a, 0.35f, 2.6f, 0.4f, 5f);
        h.Sheet(h.Cloth(0.05f, 0.8f), 0.2f, 0f, 1.6f, 4f, 4.6f);
        h.Sheet(h.Cloth(0.05f, 0.8f), 0.8f, 0f, 1.6f, 4f, 4.6f);
        h.Air();
    }
}

public sealed class LibraryArt : RoomArt
{
    protected override void Compose(Room r)
    {
        var h = new Hall(r, 0.42f, 0.3f, 0.38f, 0.34f, r.R.R(0.42f, 0.58f), 0.5f, 0f);
        h.Wall = h.Planks(0.3f); h.Floor = h.Boards(0.28f); h.Ceil = h.Rise > 0 ? h.Ribbed(2.4f) : h.Joists(1.1f);
        h.BackWindow(0.5f, 1.6f, 4.2f, 1.8f);
        h.Shell(); h.Corners();
        var books = h.Shelved(Hall.BookRamp, 0.42f, 0.07f, 0.1f, 0.35f, 0f);
        float top = (h.Yf - h.Yc) / h.M * 0.85f;
        h.Case(books, -1, 0f, 1.3f, top, 0.5f);
        h.Case(books, 1, 0f, 1.3f, top, 0.5f);
        var wood = h.Wood();
        h.Table(wood, 0.5f, 0.55f, 1.6f, 0.9f);
        h.Candle(h.XOf(0.5f), h.YUp(0.8f), h.ZOf(0.55f), 0.6f, 5f);
        h.Goods("▬═", h.XOf(0.45f), h.YUp(0.82f), h.ZOf(0.55f), h.XOf(0.56f), h.YUp(0.82f), h.ZOf(0.55f), 0.4f, 0.5f);
        h.Bench(wood, 0.5f, 0.75f, 1.2f, 0.35f);
        h.Air();
    }
}

public sealed class ScriptoriumArt : RoomArt
{
    protected override void Compose(Room r)
    {
        var h = new Hall(r, 0.42f, 0.36f, 0.4f, 0.42f, r.R.R(0.44f, 0.56f), 0.5f, 0f);
        h.Wall = h.Ashlar(0.5f, 1f); h.Floor = h.Boards(0.3f); h.Ceil = h.Joists(1.1f);
        h.SideWindows(-1, 3, 0.1f, 0.7f, 1.1f, 3f, 1f, toward: -0.25f);
        h.Shell(); h.Corners();
        var wood = h.Wood();
        // A row of sloped desks under the windows, each with its stool, the light falling across them.
        const float a = 0.2f;
        for (int i = 0; i < 3; i++)
        {
            float d = 0.1f + i * 0.3f;
            h.Box(wood, a, d, 1.2f, 0.7f, 0.1f, 0.85f);
            h.Box(wood, a, d, 1f, 0.5f, 0.85f);
            h.Box(wood, a + 0.12f, d, 0.4f, 0.4f, 0.45f);
            h.Goods("¶§", h.XOf(a), h.YUp(0.97f), h.ZOf(d), h.XOf(a), h.YUp(0.97f), h.ZOf(d), 1f, 0.2f, 0f, 1f, 1f);
        }
        h.BackCase(h.Shelved(Hall.BookRamp, 0.4f, 0.07f), 0.55f, 0.95f, 2.2f);
        h.Candle(h.XOf(0.2f), h.YUp(0.95f), h.ZOf(0.7f), 0.5f, 4f);
        h.Air();
    }
}

public sealed class ArchiveArt : RoomArt
{
    protected override void Compose(Room r)
    {
        var h = new Hall(r, 0.44f, 0.2f, 0.38f, 0.38f, r.R.R(0.4f, 0.6f), 0.5f, 1f);
        h.Wall = h.Ashlar(0.5f, 1f); h.Floor = h.Flags(0.9f); h.Ceil = h.Rise > 0 ? h.Ribbed(2f) : h.Joists(1f);
        h.Amb *= 0.55f;
        h.BackWindow(0.5f, 2.2f, 3f, 0.35f, arch: true, bars: false);
        h.Shell(); h.Corners();
        var rolls = h.Shelved(new[] { " ", ".", "∙", "o", "◦", "○", "◎" }, 0.35f, 0.11f, 0.12f, 0.4f);
        float top = (h.Yf - h.Yc) / h.M * 0.92f;
        h.Case(rolls, -1, 0f, 1.4f, top, 0.6f);
        h.Case(rolls, 1, 0f, 1.4f, top, 0.6f);
        h.Hanging(0.5f, 0.45f, 2.3f, 0.7f, 7f);
        h.Air(0.45f);
    }
}

public sealed class ChanceryArt : RoomArt
{
    protected override void Compose(Room r)
    {
        var h = new Hall(r, 0.4f, 0.42f, 0.42f, 0.5f, r.R.R(0.4f, 0.6f), 0.5f, 0f);
        h.Wall = h.Plaster(1.6f); h.Floor = h.Boards(0.3f); h.Ceil = h.Joists(0.9f);
        h.SideWindows(-1, 1, 0.45f, 0.45f, 1f, 2.4f, 1.1f, arch: false);
        h.Shell(); h.Corners();
        var wood = h.Wood();
        h.BackCase(h.Shelved(new[] { " ", ".", "-", "=", "▬", "▭", "□" }, 0.3f, 0.25f, 0.1f, 0.3f), 0.08f, 0.62f, 2.3f, 0.35f);
        float dd = 0.5f;
        h.Box(wood, 0.5f, dd, 2.4f, 1f, 0.08f, 0.8f);
        h.Box(wood, 0.5f, dd, 2.2f, 0.85f, 0.8f);
        float y = h.YUp(0.9f), z = h.ZOf(dd);
        h.Goods("▬▭═", h.XOf(0.38f), y, z, h.XOf(0.6f), y, z, 0.25f, 0.4f);
        h.Candle(h.XOf(0.66f), h.YUp(0.9f), z, 0.6f, 5f);
        h.Chest(wood, 0.85f, 0.25f, 1f, 0.6f);
        h.Air();
    }
}

public sealed class TreasuryArt : RoomArt
{
    protected override void Compose(Room r)
    {
        int v = r.R.Chance(0.5f) ? 1 : 0;   // two compositions, chosen by the seed
        var h = new Hall(r, 0.42f, 0.34f, 0.36f, 0.5f, r.R.R(0.42f, 0.58f), 0.5f, 1f);
        h.Wall = h.Ashlar(0.45f, 0.9f); h.Floor = h.Flags(0.9f); h.Ceil = h.Ribbed(2f);
        h.Amb *= 0.5f;
        h.BackOpening(0.5f, 1.2f, 2f, HallOpen.Dark);
        h.Shell(); h.Corners();
        h.Hanging(0.5f, v == 1 ? 0.6f : 0.4f, 2.2f, 0.85f, 7f);
        var wood = h.Wood();
        if (v == 1)
        {
            h.Chest(wood, 0.5f, 0.85f, 1.6f, 0.9f, 0.8f);
            h.Goods("¤°•¤", h.XOf(0.4f), h.YUp(0.85f), h.ZOf(0.85f), h.XOf(0.6f), h.YUp(0.85f), h.ZOf(0.85f), 0.12f, 1f, 0f, 1f, 1f);
            for (int i = 0; i < 3; i++) { h.Chest(wood, 0.15f, 0.15f + i * 0.25f, 0.9f, 0.6f); h.Chest(wood, 0.85f, 0.15f + i * 0.25f, 0.9f, 0.6f); }
        }
        else
            for (int i = 0; i < 4; i++) { h.Chest(wood, 0.16f, 0.1f + i * 0.26f, 0.9f, 1.1f); h.Chest(wood, 0.84f, 0.1f + i * 0.26f, 0.9f, 1.1f); }
        var gold = h.C.Sub("treasury coins");
        for (int i = 0; i < 26; i++)
        {
            float a = gold.R(0.3f, 0.7f), d = gold.R(0.2f, 1f);
            h.Goods("¤°•", h.XOf(a), h.Yf, h.ZOf(d), h.XOf(a), h.Yf, h.ZOf(d), 1f, 1f, 0f, 1f, 1f);
        }
        h.Air(0.45f);
    }
}

public sealed class SolarArt : RoomArt
{
    protected override void Compose(Room r)
    {
        var h = new Hall(r, 0.42f, 0.42f, 0.42f, 0.45f, r.R.R(0.4f, 0.6f), 0.5f, 0f);
        h.Wall = h.Plaster(1.4f); h.Floor = h.Boards(0.3f); h.Ceil = h.Joists(1f);
        var bay = h.BackWindow(0.68f, 0.7f, 2.8f, 2.4f, arch: false);
        bay.Mullions = 3;
        h.Hearth(0.22f, 1.6f, 1.2f, 0.8f);
        h.Shell(); h.Corners();
        var wood = h.Wood();
        h.Bench(wood, 0.68f, 0.06f, 2.4f, 0.5f, 0.45f);
        h.Box(h.Cloth(0.05f, 0.7f), 0.68f, 0.06f, 2.3f, 0.45f, 0.1f, 0.45f);
        h.Bench(wood, 0.35f, 0.55f, 0.6f, 0.6f, 0.45f, 0.6f);
        h.Bench(wood, 0.65f, 0.6f, 0.6f, 0.6f, 0.45f, 0.6f);
        h.Box(h.Cloth(0.1f, 0.75f), 0.5f, 0.7f, 2.2f, 1.6f, 0.02f);   // a rug
        h.Chest(wood, 0.88f, 0.75f, 0.6f, 1f);
        h.Air();
    }
}

public sealed class ClassroomArt : RoomArt
{
    protected override void Compose(Room r)
    {
        var h = new Hall(r, 0.42f, 0.4f, 0.42f, 0.45f, r.R.R(0.42f, 0.58f), 0.5f, 0f);
        h.Wall = h.Plaster(0f); h.Floor = h.Boards(0.3f); h.Ceil = h.Joists(1f);
        h.SideWindows(-1, 3, 0.15f, 0.7f, 1f, 2.6f, 1f, arch: false, toward: -0.2f);
        h.Shell(); h.Corners();
        var wood = h.Wood();
        var slate = h.Stuff(Ramps.Dark, 0, 0.05f, 0.3f);
        float w = (h.Xr - h.Xl) / h.M;
        h.Box(slate, 0.5f, 0f, w * 0.4f, 0.05f, 1.2f, 1.1f);
        h.Goods("a·b·c", h.XOf(0.4f), h.YUp(1.8f), 1 - 0.04f * h.M, h.XOf(0.6f), h.YUp(1.8f), 1 - 0.04f * h.M, 0.25f, 0f, 0f, 1f, 1f);
        h.Box(wood, 0.5f, 0.12f, 1.6f, 0.7f, 0.85f);
        for (int i = 0; i < 4; i++)
        {
            float d = 0.35f + i * 0.2f;
            foreach (float a in new[] { 0.3f, 0.7f }) { h.Box(wood, a, d, w * 0.32f, 0.45f, 0.08f, 0.72f); h.Bench(wood, a, d + 0.06f, w * 0.32f, 0.3f); }
        }
        h.Air();
    }
}

public sealed class LectureArt : RoomArt
{
    protected override void Compose(Room r)
    {
        var h = new Hall(r, 0.34f, 0.34f, 0.36f, 0.55f, r.R.R(0.44f, 0.56f), 0.5f, 0.9f);
        h.Wall = h.Ashlar(0.55f, 1.1f); h.Floor = h.Boards(0.32f); h.Ceil = h.Ribbed(2.6f);
        h.SideWindows(-1, 3, 0.1f, 0.6f, 2.4f, 5f, 1.1f, toward: -0.3f);
        h.SideWindows(1, 3, 0.1f, 0.6f, 2.4f, 5f, 1.1f, toward: -0.3f, light: false);
        h.Shell(); h.Corners();
        var wood = h.Wood();
        float w = (h.Xr - h.Xl) / h.M;
        h.Box(wood, 0.5f, 0.06f, 3f, 1.6f, 0.6f);
        h.Lectern(wood, 0.5f, 0.07f, 1.9f);
        h.Bench(wood, 0.5f, 0.12f, 0.7f, 0.6f, 1.05f, 0.9f);   // the master's chair on the dais
        for (int i = 0; i < 5; i++) h.Bench(wood, 0.5f, 0.32f + i * 0.17f, w * 0.85f, 0.45f, 0.45f, 0.5f);
        h.Air();
    }
}

public sealed class ObservatoryArt : RoomArt
{
    protected override void Compose(Room r)
    {
        var h = new Hall(r, 0.5f, 0.4f, 0.3f, 0.45f, r.R.R(0.44f, 0.56f), 0.5f, 1f);
        h.Wall = h.Ashlar(0.5f, 1f); h.Floor = h.Boards(0.3f); h.Ceil = h.Ribbed(1.6f);
        // The slot open on the sky: along the crown of the dome, or a tall slit in the far wall.
        Hall.Opening slot;
        slot = h.BackWindow(0.5f, 1.2f, (h.Yf - h.Yc + h.Rise * 0.85f) / h.M, 1.3f, arch: true, bars: false);
        slot.Mullions = 0; slot.Transom = false;
        h.Shell(); h.Corners();
        if (h.Li.Dark || h.Li.Tod == Tod.Dusk)
        {
            var st = h.C.Sub("observatory stars");
            for (int i = 0; i < 18; i++)
            {
                float u = st.R(slot.U0, slot.U1), vv = st.R(slot.V0, slot.V1);
                float X = u, Y = vv, Z = 1;
                float sx = h.Sx(X, Z), sy = h.Sy(Y, Z);
                if (h.DepthAt(sx, sy) >= Z - 0.01f) h.C.Stamp((int)sx, (int)sy, st.Pick('·', '+', '*', '.'), st.R(0.6f, 1f), 0, 0.35f);
            }
        }
        // The great tube on its mount, aimed at the opening.
        var wood = h.Wood(0.5f); var brass = h.Metal(0.75f);
        float md = 0.62f, ma = 0.4f;
        h.Box(wood, ma, md, 0.9f, 0.9f, 0.9f);
        h.Drum(brass, ma, md, 0.12f, 0.5f, 0.9f);
        float x0 = h.XOf(ma), y0 = h.YUp(1.45f), z0 = h.ZOf(md);
        float x1 = h.XOf(0.5f), y1 = h.YUp(3.4f), z1 = h.ZOf(0.22f);
        byte tube = h.C.Mat("tube", Ramps.Wood, Edge.Contour, 13, bg: 1.1f);
        int seg = 14;
        float bx = x0 - (x1 - x0) * 0.35f, by = y0 - (y1 - y0) * 0.35f, bz = z0 - (z1 - z0) * 0.35f;
        for (int i = 0; i < seg; i++)
        {
            float t0 = i / (float)seg, t1 = (i + 1) / (float)seg;
            float ax = bx + (x1 - bx) * t0, ay = by + (y1 - by) * t0, az = bz + (z1 - bz) * t0;
            float cx = bx + (x1 - bx) * t1, cy = by + (y1 - by) * t1, cz = bz + (z1 - bz) * t1;
            var (l, ty, tp) = h.Lit(ax, ay, az, 0, -0.7f, -0.7f);
            float wd = 0.32f * (1 - 0.35f * t0) * h.CellsPerM(az);
            h.C.Line(tube, h.Sx(ax, az), h.Sy(ay, az), h.Sx(cx, cz), h.Sy(cy, cz), MathF.Max(0.8f, wd), h.Tone(l * 0.8f) + 0.04f, MathF.Max(ty, 0.5f), tp);
        }
        h.Table(wood, 0.15f, 0.5f, 0.8f, 1.6f);
        h.Goods("○◦◎", h.XOf(0.13f), h.YUp(0.85f), h.ZOf(0.45f), h.XOf(0.17f), h.YUp(0.85f), h.ZOf(0.55f), 0.35f, 0.5f);
        h.Candle(h.XOf(0.18f), h.YUp(0.85f), h.ZOf(0.4f), 0.5f, 4f);
        h.Air();
    }
}

public sealed class ArmouryArt : RoomArt
{
    protected override void Compose(Room r)
    {
        var h = new Hall(r, 0.42f, 0.34f, 0.42f, 0.42f, r.R.R(0.42f, 0.58f), 0.5f, 1f);
        h.Wall = h.Ashlar(0.5f, 1f); h.Floor = h.Flags(1f); h.Ceil = h.Rise > 0 ? h.Ribbed(2.2f) : h.Joists(1f);
        h.SideWindows(-1, 2, 0.1f, 0.45f, 1.9f, 2.9f, 0.5f, arch: true, bars: false);
        h.Shell(); h.Corners();
        var wood = h.Wood(0.4f);
        // The racks down both walls: a rail at hip and at head height, blades and hafts stood
        // in rows that run away to the far wall.
        foreach (int side in new[] { -1, 1 })
        {
            h.Case(wood, side, 0f, 1.3f, 0.12f, 0.25f, 1f);
            h.Case(wood, side, 0f, 1.3f, 0.1f, 0.2f, 2.1f);
            h.WallGoods(side, 0f, 1.25f, 1.4f, "|‡†|", 0.32f, 0.35f, 0f, 0.15f);
            h.WallGoods(side, 0f, 1.25f, 1.75f, "¦|†", 0.32f, 0.35f, 0f, 0.15f);
            h.WallGoods(side, 0f, 1.25f, 2.35f, "◊○", 0.9f, 0.5f, 0f, 0.1f);
        }
        h.BackGoods(0.15f, 0.85f, 2.2f, "◊Θ◊", 0.8f, 0.5f);
        h.Drum(h.Metal(0.2f), 0.5f, 0.55f, 0.32f, 0.25f, 0.6f);
        h.Fire(h.XOf(0.5f), h.YUp(0.85f), h.ZOf(0.55f), 0.55f, 0.65f, 0.85f, 8f);
        h.Notes.Add("brazier");
        h.Chest(wood, 0.5f, 0.95f, 1.4f, 0.7f);
        h.Air();
    }
}

public sealed class GuardroomArt : RoomArt
{
    protected override void Compose(Room r)
    {
        var h = new Hall(r, 0.36f, 0.44f, 0.4f, 0.6f, r.R.R(0.4f, 0.6f), 0.5f, 0f);
        h.Wall = h.Ashlar(0.5f, 1f); h.Floor = h.Flags(0.9f); h.Ceil = h.Joists(0.9f);
        h.Hearth(h.R.R(0.25f, 0.4f), 1.6f, 1.2f, h.R.R(0.6f, 1f));
        h.SideWindows(1, 1, 0.2f, 0.2f, 1.6f, 2.3f, 0.4f, arch: true, bars: false);
        h.Shell(); h.Corners();
        var wood = h.Wood();
        float td = 0.6f;
        h.Table(wood, 0.5f, td, 2f, 1f);
        foreach (float a in new[] { 0.3f, 0.7f }) h.Box(wood, a, td + 0.05f, 0.4f, 0.4f, 0.45f);
        h.Goods("∙:∙", h.XOf(0.47f), h.YUp(0.82f), h.ZOf(td), h.XOf(0.53f), h.YUp(0.82f), h.ZOf(td), 0.2f, 0.6f, 0f, 1f, 1f);   // dice
        h.Candle(h.XOf(0.4f), h.YUp(0.8f), h.ZOf(td), 0.5f, 4f);
        h.Case(wood, 1, 0.35f, 0.7f, 0.1f, 0.2f, 1.2f);
        h.WallGoods(1, 0.35f, 0.7f, 1.55f, "|†|‡", 0.28f, 0.3f);
        h.Air();
    }
}

public sealed class InfirmaryArt : RoomArt
{
    protected override void Compose(Room r)
    {
        var h = new Hall(r, 0.36f, 0.3f, 0.34f, 0.55f, r.R.R(0.44f, 0.56f), 0.5f, 0f);
        h.Wall = h.Plaster(0f); h.Floor = h.Boards(0.3f); h.Ceil = h.Joists(1.2f);
        h.SideWindows(-1, 3, 0.12f, 0.62f, 1.4f, 3f, 0.9f, arch: true, toward: -0.25f);
        h.BackWindow(0.5f, 1.2f, 3f, 1.2f, light: false);
        h.Shell(); h.Corners();
        var wood = h.Wood(0.35f);
        float hw = (h.Xr - h.Xl) / h.M;
        for (int i = 0; i < 4; i++)
        {
            float d = 0.08f + i * 0.27f;
            h.Bed(wood, h.Cloth(0.1f, i == 2 ? 0.6f : 0f), 1.1f / hw, d, 2f, 0.95f);
            h.Bed(wood, h.Cloth(0.1f, 0f), 1 - 1.1f / hw, d, 2f, 0.95f);
        }
        h.BackGoods(0.35f, 0.65f, 1.4f, "öô∆◘", 0.2f, 0.4f, 0.1f);
        h.Hanging(0.5f, 0.55f, 2.4f, 0.55f, 7f);
        h.Air();
    }
}

public sealed class BrewhouseArt : RoomArt
{
    protected override void Compose(Room r)
    {
        var h = new Hall(r, 0.42f, 0.4f, 0.42f, 0.42f, r.R.R(0.42f, 0.58f), 0.5f, 0f);
        h.Wall = h.Brick(); h.Floor = h.Flags(0.9f); h.Ceil = h.Joists(1f);
        h.HazeK = 1.6f;
        h.Hearth(0.35f, 1.8f, 0.8f, 0.9f);
        h.SideWindows(1, 1, 0.3f, 0.3f, 1.8f, 2.8f, 0.8f, arch: false);
        h.Shell(); h.Corners();
        var copper = h.Metal(0.75f); var wood = h.Wood();
        h.Drum(copper, 0.35f, 0.07f, 0.8f, 1f, 0.8f);   // the copper over the fire
        h.Drum(wood, 0.3f, 0.45f, 0.85f, 1.2f); h.Drum(wood, 0.66f, 0.6f, 0.85f, 1.2f);
        for (int i = 0; i < 4; i++) h.Barrel(wood, 0.9f, 0.15f + i * 0.22f, 0.35f, 0.85f);
        h.Notes.Add("steam");
        h.Air();
    }
}

public sealed class LaundryArt : RoomArt
{
    protected override void Compose(Room r)
    {
        var h = new Hall(r, 0.42f, 0.4f, 0.42f, 0.42f, r.R.R(0.42f, 0.58f), 0.5f, 0f);
        h.Wall = h.Plaster(0f); h.Floor = h.Flags(0.9f); h.Ceil = h.Joists(1f);
        h.HazeK = 1.5f;
        h.BackWindow(0.7f, 1.2f, 2.8f, 1.4f, arch: false);
        h.Hearth(0.25f, 1.4f, 1f, 0.75f);
        h.Shell(); h.Corners();
        var wood = h.Wood(); var linen = h.Flat(h.Cloth(0.15f));
        float hw = (h.Xr - h.Xl) / h.M;
        // Linen hung on lines across the room, one rank behind another, the light through it.
        var hang = h.C.Sub("laundry linen");
        int ranks = 3;
        for (int k = 0; k < ranks; k++)
        {
            float d = 0.25f + k * 0.25f;
            float a = 0.12f;
            while (a < 0.9f)
            {
                float w = h.R.R(0.7f, 1.3f) / hw, len = h.R.R(0.8f, 1.6f);
                if (h.R.Chance(0.8f)) h.Sheet(linen, a + w / 2, d, w * hw * 0.95f, len, 2.4f);
                a += w + h.R.R(0.03f, 0.12f);
            }
        }
        h.Drum(wood, 0.6f, 0.8f, 0.55f, 0.5f);
        h.Drum(wood, 0.25f, 0.95f, 0.45f, 0.45f);
        h.Air();
    }
}

public sealed class SculleryArt : RoomArt
{
    protected override void Compose(Room r)
    {
        var h = new Hall(r, 0.42f, 0.46f, 0.42f, 0.55f, r.R.R(0.4f, 0.6f), 0.5f, 0f);
        h.Wall = h.Brick(); h.Floor = h.Flags(0.8f); h.Ceil = h.Joists(0.9f);
        h.BackWindow(0.3f, 1.3f, 2.2f, 0.9f, arch: false);
        h.Shell(); h.Corners();
        var stone = h.Stone(0.85f); var wood = h.Wood();
        h.Box(stone, 0.12f, 0.5f, 0.8f, (h.ZOf(0.05f) - h.ZOf(0.95f)) / h.M, 0.85f);
        var water = h.Stuff(Ramps.Water, 0.1f, 0.2f, 0.7f);
        h.Box(water, 0.12f, 0.5f, 0.55f, (h.ZOf(0.1f) - h.ZOf(0.9f)) / h.M, 0.05f, 0.8f);
        h.Case(wood, 1, 0.05f, 0.6f, 0.06f, 0.3f, 1.4f);
        h.Case(wood, 1, 0.05f, 0.6f, 0.06f, 0.3f, 1.9f);
        h.WallGoods(1, 0.05f, 0.6f, 1.55f, "ôöo◘∪U", 0.25f, 0.5f);
        h.WallGoods(1, 0.05f, 0.6f, 2.05f, "ôöo∪", 0.3f, 0.5f);
        h.Drum(wood, 0.62f, 0.85f, 0.45f, 0.5f);
        h.Air();
    }
}

public sealed class WardrobeArt : RoomArt
{
    protected override void Compose(Room r)
    {
        var h = new Hall(r, 0.42f, 0.34f, 0.42f, 0.55f, r.R.R(0.42f, 0.58f), 0.5f, 0f);
        h.Wall = h.Planks(0.25f); h.Floor = h.Boards(0.28f); h.Ceil = h.Joists(0.9f);
        h.Amb *= 0.55f;
        h.Shell(); h.Corners();
        var wood = h.Wood();
        h.BackCase(h.Shelved(new[] { " ", ".", ":", "=", "≡", "▬" }, 0.5f, 0.3f), 0.25f, 0.75f, 2.1f, 0.5f);
        float hw = (h.Xr - h.Xl) / h.M;
        // Garments on the rails down both walls, each its own colour of the three.
        var cloth = new[] { h.Flat(h.Cloth(0.1f, 0f)), h.Flat(h.Cloth(0.6f, 0f)), h.Flat(h.Cloth(0f, 0.65f)) };
        foreach (int side in new[] { -1, 1 })
        {
            float a = side < 0 ? 0.55f / hw : 1 - 0.55f / hw;
            for (float d = 0.05f; d < 1.15f; d += h.R.R(0.08f, 0.14f))
                h.Box(cloth[h.R.I(0, 3)], a, d, 0.6f, 0.06f, h.R.R(0.9f, 1.4f), 2f - 1.4f);
            h.Case(wood, side, 0f, 1.3f, 0.05f, 0.06f, 2f);
        }
        h.Candle(h.XOf(0.5f), h.YUp(0.95f), h.ZOf(0.8f), 0.7f, 6f);
        h.Box(wood, 0.5f, 0.8f, 0.4f, 0.4f, 0.95f);
        h.Air(0.45f);
    }
}

// ── City shops ──

public sealed class TanneryArt : LandArt
{
    // The tan yard as a field of pits: ranks of stone-lipped vats of dark liquor running to the
    // vanishing point either side of a walk, closing up and growing finer toward the horizon as
    // the crop rows do, the sky caught on the liquor, and the frames of hides standing black against
    // the sky at the far end. The nearest vat is cut by the picture's foot.
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Mud, ReliefKind.Roofs, 4, horizon: 0.38f);
        float vx = l.Vx;
        // The frames at the far end: a rail on posts and the hides pegged out on it, catching the light.
        float fd = l.R.R(0.15f, 0.19f), fs = l.Scale(fd), rail = l.YAt(fd) - 9 * fs;
        l.Fence(l.W * 0.02f, fd, l.W * 0.98f, fd, 7, 9.5f, rails: true);
        byte hide = l.C.Mat("hides", Ramps.Cloth, Edge.Contour, 10, bg: 1.2f);
        int n = l.R.I(6, 9);
        for (int i = 0; i < n; i++)
        {
            float hx = l.W * (0.06f + 0.88f * (i + 0.5f) / n) + l.R.R(-1, 1), hw = l.R.R(4f, 5f) * fs, hh = l.R.R(7f, 8.5f) * fs, o = l.R.R(0, 100);
            l.C.Paint((float x, float y, ref Px p) =>
            {
                float u = (x - hx) / hw, v = (y - rail) / hh;
                float ragged = 0.85f + 0.2f * l.N.Fbm(o + y * 0.8f, x * 0.3f, 2);
                if (v < 0 || v > 1 || MathF.Abs(u) > ragged * (0.75f + 0.25f * MathF.Sin(v * 3.1f))) return;
                p.M = hide; p.L = (0.3f + 0.3f * l.N.Fbm(o + x * 0.6f, y * 0.6f, 2)) * l.Li.K + 0.04f;
                (p.Y, p.P) = l.Li.Tint(0.6f, 0.08f);
            }, hx - hw - 1, rail, hx + hw + 1, rail + hh + 1);
        }
        // The pits. Across, a pit is a band between two lines from the vanishing point; along, it
        // runs between two distances, each rank as long as the last, so the ranks shorten on the
        // screen as a field's rows close up.
        byte lip = l.C.Mat("pit lip", Ramps.Stone, Edge.Box, 9, bg: 1.2f);
        byte liquor = l.C.Mat("liquor", Ramps.Water, Edge.Contour, 10, bg: 1.3f);
        float pitch = l.R.R(0.16f, 0.2f), pw = pitch * 0.68f, w0 = l.R.R(0.75f, 0.95f), period = l.R.R(0.9f, 1.1f), len = 0.7f;
        float rim = 0.1f, o2 = l.R.R(0, 100), far = 1 / (fd + 0.04f);
        var (ly, lp) = l.Li.Tint(0.5f, 0.25f);
        var (sy, sp) = l.Li.Tint(0.9f, 0.15f);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            float d = l.DepthAt(y);
            if (d <= 0.01f) return;
            float w = 1 / d;
            if (w > far) return;
            float gx = (x - vx) / (d * l.W * 1.6f);
            float c = MathF.Round(gx / pitch);
            if (c == 0 || MathF.Abs(c) > 4) return;   // the walk down the middle
            float ax = MathF.Abs(gx - c * pitch) / (pw / 2);
            float k = (w - w0) / period;
            if (k < -0.3f) k = -0.3f;
            float fk = (w - w0) - MathF.Floor(k) * period;
            if (fk < 0 || fk > len + 2 * rim) return;
            float ad = MathF.Abs(fk - rim - len / 2) / (len / 2);
            float rimX = rim * 2 / pw, rimZ = rim * 2 / len;
            if (ax > 1 + rimX || ad > 1 + rimZ) return;
            if (ax < 1 && ad < 1)
            {
                // The liquor: dark, its far edge in the shadow of the lip, the sky caught on it more
                // the farther it lies, gold at the low hours.
                float shade = Math.Clamp((fk - rim) / (0.18f * len), 0.25f, 1f);
                float rip = l.N.Fbm(o2 + gx * 40f, w * 3f, 2);
                float sky = (0.12f + 0.55f * (1 - d) * (1 - d)) * l.Li.K;
                float lum = (0.06f + 0.12f * rip) * shade + sky * (0.6f + 0.4f * rip);
                p.M = liquor; p.L = lum + 0.02f;
                float g = Math.Clamp(sky * 2.2f, 0, 1);
                p.Y = ly + (sy - ly) * g; p.P = lp + (sp - lp) * g;
                return;
            }
            // The lip: the top of the stone lit, the near face (the side toward the eye) in shade.
            bool nearFace = fk < rim && ax < 1 + rimX;
            p.M = lip; p.L = (nearFace ? 0.28f : 0.62f) * (0.3f + 0.7f * l.Li.K) + 0.05f;
            (p.Y, p.P) = l.Li.Tint(0.15f, 0.05f);
        }, 0, l.Horizon, l.W, l.H);
        l.LeadFence(l.R.Chance(0.5f) ? -1 : 1, 8, 5f, 1.1f);
        Kit.Some(l, Kit.Figure, 1, 0.35f, 0.55f, 0.35f);
        l.Mist(0.15f);
        l.Notes.Add("hides on the frames");
    }
}
