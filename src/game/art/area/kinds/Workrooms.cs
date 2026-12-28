#nullable disable
namespace Cathedral.Game.AreaArt;

// The working rooms of houses, farms and towns, drawn with the hall kit (HallsKit.cs) as the shops are.
// Each is the room of its own work: the thing it is named by stands where the eye finds it first, drawn
// large (the kitchen's hearth and its pot, the bed, the bench or the loom, the bunches under the rafters,
// the stacked crates, the paper screens, the churn, the millstones and the great cogwheel), and the room
// round it is laid out on one of two or three plans the seed draws, dealt among the rooms of one kind in a
// place. They were eight variations of one picture: a window in the side wall, its panes on the boards,
// a table standing in them and a different thing black on it.

static class Work
{
    /// <summary>One of <paramref name="n"/> plans, dealt among the rooms of a kind in one place.</summary>
    public static int Plan(Room r, int n) => r.C.Around.Deal(n, r.C.Sub("plan").I(0, n));
    /// <summary>The room's width, and the depth of floor in sight, in metres.</summary>
    public static float Wide(Hall h) => (h.Xr - h.Xl) / h.M;
    public static float Deep(Hall h) => (1 - h.Zn) / h.M;
    /// <summary>Metres across as a fraction of the width; metres into the room as a depth.</summary>
    public static float A(Hall h, float m) => m / Wide(h);
    public static float D(Hall h, float m) => m * h.M / (1 - h.Zn);

    public static Hall.Surf Sacking(Hall h) => h.Stuff(Ramps.Cloth, 0.3f, 0.02f, 0.85f, (u, v, f) => 0.72f + 0.28f * MathF.Abs(MathF.Sin(u * 31 + v * 5)));

    /// <summary>Slatted crate wood: boards across with dark gaps, the ends darker.</summary>
    public static Hall.Surf Crating(Hall h)
    {
        var s = h.Stuff(Ramps.Wood, 0.42f, 0.02f, 0.85f, (u, v, f) =>
        {
            if (f == Hall.Face.Floor) return 0.7f + 0.2f * h.N.Fbm(u * 4, v * 4, 2);
            float k = v / 0.16f, fk = k - MathF.Floor(k);
            return fk < 0.16f ? -0.5f : 0.6f + 0.3f * h.N.H((int)MathF.Floor(k), (int)MathF.Floor(u * 2));
        });
        s.Side = s.A;
        return s;
    }

    /// <summary>A sack standing at (a, d): a swelling body and its tied neck.</summary>
    public static void Sack(Hall h, Hall.Surf s, float a, float d, float rad, float ht, float y0 = 0)
    {
        h.Drum(s, a, d, rad, ht, y0, 0.3f, true);
        h.Drum(s, a, d, rad * 0.35f, ht * 0.18f, y0 + ht, 0, true);
    }

    /// <summary>A chair at (a, d), its back on the side <paramref name="back"/> (-1 toward the back wall, 1 the eye).</summary>
    public static void Chair(Hall h, Hall.Surf s, float a, float d, int back = -1, float c = 1f)
    {
        float k = h.M / (1 - h.Zn), w = Wide(h);
        h.Box(s, a, d, 0.48f * c, 0.46f * c, 0.06f * c, 0.42f * c);
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
            h.Box(s, a + sx * 0.19f * c / w, d + sz * 0.18f * c * k, 0.05f * c, 0.05f * c, 0.42f * c);
        float bd = d + back * 0.2f * c * k;
        foreach (float sx in new[] { -1f, 1f }) h.Box(s, a + sx * 0.2f * c / w, bd, 0.05f * c, 0.05f * c, 0.55f * c, 0.48f * c);
        h.Box(s, a, bd, 0.48f * c, 0.05f * c, 0.12f * c, 0.88f * c);
        h.Box(s, a, bd, 0.48f * c, 0.04f * c, 0.06f * c, 0.66f * c);
    }

    /// <summary>A three-legged stool at (a, d).</summary>
    public static void Stool(Hall h, Hall.Surf s, float a, float d, float ht = 0.45f)
    {
        h.Drum(s, a, d, 0.2f, 0.05f, ht - 0.05f);
        float w = Wide(h), k = h.M / (1 - h.Zn);
        foreach (var (x, z) in new[] { (-0.13f, 0.08f), (0.13f, 0.08f), (0f, -0.13f) })
            h.Box(s, a + x / w, d + z * k, 0.04f, 0.04f, ht - 0.05f);
    }

    /// <summary>Herbs, a loaf, a jug: what stands on a board, as glyphs along it.</summary>
    public static void OnBoard(Hall h, string glyphs, float a0, float a1, float d, float hm, float every, float ty = 0.45f, float chance = 0.8f)
        => h.Goods(glyphs, h.XOf(a0), h.YUp(hm), h.ZOf(d), h.XOf(a1), h.YUp(hm), h.ZOf(d), every, ty, 0f, 1f, chance);
}

public sealed class KitchenArt : RoomArt
{
    // The hearth is the kitchen: a great fireplace in the back wall, the pot hung over its fire, pans
    // and ladles on its beam. Three plans: the hearth ahead and the table across the foreground; the
    // hearth to one side, the table running down the room toward it under hams hung from the joists;
    // or the bread oven's arched mouth glowing beside the hearth and the kneading trough near the eye.
    protected override void Compose(Room r)
    {
        int v = Work.Plan(r, 3);
        var h = new Hall(r, r.R.R(0.4f, 0.46f), r.R.R(0.44f, 0.52f), r.R.R(0.46f, 0.54f), r.R.R(0.42f, 0.5f),
            r.R.R(0.44f, 0.56f), v == 1 ? r.R.R(0.3f, 0.38f) : r.R.R(0.45f, 0.55f));
        h.Wall = r.R.Chance(0.5f) ? h.Plaster(r.R.R(1.3f, 1.9f)) : h.Brick();
        h.Floor = h.Flags(r.R.R(0.7f, 1f)); h.Ceil = h.Joists(r.R.R(0.9f, 1.2f));
        h.DepthLight = 0.6f; h.Daylit();
        float w = Work.Wide(h), fire = r.R.R(0.75f, 1f);
        float ha = v switch { 0 => r.R.R(0.44f, 0.56f), 1 => r.R.R(0.64f, 0.74f), _ => r.R.R(0.28f, 0.36f) };
        h.Hearth(ha, MathF.Min(2.6f, w * 0.4f), 1.65f, fire);
        Hall.Opening oven = null;
        if (v == 2) oven = h.BackOpening(MathF.Min(0.86f, ha + Work.A(h, 2.3f)), 0.95f, 0.7f, HallOpen.Fire, arch: true, sill: 0.75f);
        int ws = v == 1 ? -1 : r.R.Chance(0.5f) ? -1 : 1;
        float wd = r.R.R(0.35f, 0.6f);
        h.SideWindows(ws, 1, wd, wd, 1.1f, 2.1f, 0.9f, arch: false);
        h.Shell(); h.Corners();
        var wood = h.Wood(); var iron = h.Metal(0.25f); var stone = h.Stone(0.85f);
        if (oven != null)
        {
            float ox = (oven.U0 + oven.U1) / 2;
            h.Fire(ox, oven.V1, 1 - 0.04f * h.M, 0.6f, 0.4f, 0.7f, 5f);
            h.BoxU(stone, oven.U0 - 0.4f * h.M, oven.U1 + 0.4f * h.M, h.YUp(0.75f), h.Yf, 1 - 0.5f * h.M, 1);
            h.Notes.Add("the bread oven");
        }
        // The pot on its crane over the fire, its chain; pans and ladles on the mantel beam.
        h.Drum(iron, ha, 0.035f, 0.3f, 0.42f, 0.35f, 0.25f, true);
        h.Box(iron, ha, 0.035f, 0.03f, 0.03f, 0.75f, 0.77f);
        h.BackGoods(ha - Work.A(h, 1.4f), ha + Work.A(h, 1.4f), 2.05f, "ô§¥U∪", 0.22f, 0.5f);
        h.Notes.Add("the pot on the fire");
        // Crockery on a dresser against the wall the window is not in.
        h.Case(h.Shelved(new[] { " ", ".", "o", "ô", "◘", "@" }, 0.4f, 0.14f, 0.2f, 0.4f), -ws, 0.12f, 0.55f, 1.9f, 0.4f);
        var g = h.C.Sub("kitchen goods");
        switch (v)
        {
            case 0:
            {
                // The table across the foreground, dark, the work laid on it.
                float ta = r.R.R(0.4f, 0.6f), td = r.R.R(0.86f, 0.94f);
                h.Table(wood, ta, td, MathF.Min(2.6f, w * 0.55f), 0.85f, 0.85f);
                Work.OnBoard(h, "o♣∩ô°", ta - Work.A(h, 1f), ta + Work.A(h, 1f), td - Work.D(h, 0.15f), 0.88f, 0.22f);
                h.Drum(h.Stuff(Ramps.Tile, 0.4f, 0.1f, 0.85f), ta + Work.A(h, 0.7f), td, 0.13f, 0.32f, 0.85f, 0.3f, true);
                h.Barrel(wood, ws < 0 ? 0.88f : 0.12f, 0.35f, 0.38f, 0.95f);
                break;
            }
            case 1:
            {
                // The table down the room to the hearth, hams hanging over it from the joists.
                float ta = r.R.R(0.36f, 0.44f), len = Work.Deep(h) * 0.55f;
                h.Table(wood, ta, 0.55f, 0.95f, len, 0.82f);
                h.Bench(wood, ta + Work.A(h, 0.75f), 0.58f, 0.32f, len * 0.9f);
                Work.OnBoard(h, "o♣ô∩", ta, ta, 0.35f, 0.85f, 0.4f);
                h.Goods("o♣ô∩°", h.XOf(ta), h.YUp(0.86f), h.ZOf(0.3f), h.XOf(ta), h.YUp(0.86f), h.ZOf(0.85f), 0.3f, 0.45f, 0f, 1f, 0.7f);
                var meat = h.Stuff(Ramps.Cloth, 0.3f, 0.35f, 0.85f);
                for (float d = 0.25f; d < 1.05f; d += g.R(0.14f, 0.22f))
                {
                    float len2 = g.R(0.35f, 0.6f), a = ta + Work.A(h, g.R(-0.3f, 0.3f));
                    h.Box(h.Metal(0.2f), a, d, 0.02f, 0.02f, 0.25f, 2.55f);
                    h.Drum(meat, a, d, g.R(0.1f, 0.16f), len2, 2.55f - len2, 0.45f, true);
                }
                h.Notes.Add("hams hung from the joists");
                break;
            }
            default:
            {
                // The kneading trough near the eye, dough in it; the peel leaning by the oven; flour sacks.
                float ta = r.R.R(0.48f, 0.62f), td = r.R.R(0.88f, 0.96f);
                h.Box(wood, ta, td, 1.7f, 0.65f, 0.4f, 0.45f);
                foreach (float k in new[] { -1f, 1f }) h.Box(wood, ta + k * Work.A(h, 0.7f), td, 0.08f, 0.5f, 0.45f);
                h.Drum(h.Stuff(Ramps.Plaster, 0.3f, 0f, 1f), ta, td, 0.32f, 0.12f, 0.8f, 0.4f, true);
                float pa = MathF.Min(0.92f, ha + Work.A(h, 1.4f));
                h.Box(wood, pa, 0.08f, 0.06f, 0.04f, 2.1f);
                h.Box(wood, pa, 0.08f, 0.38f, 0.03f, 0.45f, 0.05f);
                var sack = Work.Sacking(h);
                for (int i = 0; i < 3; i++) Work.Sack(h, sack, ws > 0 ? 0.1f + i * 0.07f : 0.9f - i * 0.07f, 0.5f + i * 0.08f, 0.28f, 0.6f);
                h.Notes.Add("the kneading trough");
                break;
            }
        }
        h.Air(0.4f);
    }
}

public sealed class DwellingRoomArt : RoomArt
{
    public override string Name => "Room";
    // A room of a house: the bed is what says so, its blanket and its pillow, a chest at its foot, a
    // stool, a candle. Three plans: the bed down one wall under the window in the back; the bed across
    // the back wall under its window, a table and a chair near the eye; or a garret under the roof,
    // the bed under the slope and the light from the gable.
    protected override void Compose(Room r)
    {
        int v = Work.Plan(r, 3);
        var h = v == 2
            ? new Hall(r, r.R.R(0.44f, 0.5f), r.R.R(0.4f, 0.48f), r.R.R(0.28f, 0.34f), r.R.R(0.62f, 0.7f), r.R.R(0.44f, 0.56f), 0.5f, r.R.R(0.9f, 1.15f))
            : new Hall(r, r.R.R(0.4f, 0.46f), r.R.R(0.4f, 0.5f), r.R.R(0.44f, 0.52f), r.R.R(0.5f, 0.58f), r.R.R(0.4f, 0.6f), r.R.R(0.4f, 0.6f));
        h.Wall = h.Plaster(r.R.Chance(0.6f) ? r.R.R(1.2f, 1.8f) : 0f); h.Floor = h.Boards(r.R.R(0.22f, 0.32f));
        h.Ceil = v == 2 ? h.Ribbed(r.R.R(0.7f, 0.9f), Ramps.Wood) : h.Joists(r.R.R(0.8f, 1.1f));
        h.DepthLight = 0.8f; h.Daylit();
        float w = Work.Wide(h);
        int side = r.R.Chance(0.5f) ? -1 : 1;
        float wa = v switch { 0 => r.R.R(0.25f, 0.4f), 1 => r.R.R(0.4f, 0.6f), _ => 0.5f };
        if (v == 2) h.BackWindow(wa, 0.9f, 1.9f, 0.8f, arch: false);
        else h.BackWindow(wa, 0.9f, 2.2f, r.R.R(1.1f, 1.4f), arch: false);
        float sd = r.R.R(0.45f, 0.7f);
        if (v == 1) h.SideWindows(side, 1, sd, sd, 0.9f, 2.1f, 1.2f, arch: false);
        h.Shell(); h.Corners();
        var wood = h.Wood();
        // A quilt of patches, its seams dark: the one cloth in the room, and what says a bed at a glance.
        float patch = r.R.R(0.22f, 0.32f);
        var blanket = h.Stuff(Ramps.Cloth, 0.3f, r.R.R(0.1f, 0.45f), 1f, (u, vv, f) =>
        {
            float pu = u / patch, pv = vv / patch, fu = pu - MathF.Floor(pu), fv = pv - MathF.Floor(pv);
            if (fu < 0.1f || fv < 0.1f) return -0.5f;
            return 0.55f + 0.5f * h.N.H((int)MathF.Floor(pu), (int)MathF.Floor(pv));
        }, new[] { " ", ".", ":", "+" });
        var linen = h.Stuff(Ramps.Plaster, 0.15f, 0f, 1.15f);
        float k = h.M / (1 - h.Zn);
        // A rug on the boards, in the middle of what floor is left.
        var rug = h.Flat(h.Stuff(Ramps.Cloth, 0.35f, r.R.R(0.2f, 0.5f), 1f, (u, vv, f) =>
        {
            float bu = MathF.Abs(u - h.XOf(0.5f) / h.M), q = (bu + MathF.Abs(MathF.Sin(vv * 3))) / 0.18f;
            return q - MathF.Floor(q) < 0.25f ? -0.6f : 0.7f + 0.3f * h.N.Fbm(u * 5, vv * 5, 2);
        }, new[] { " ", ".", ":", "=" }));
        if (v != 2) h.Box(rug, v == 0 ? 0.5f - side * 0.08f : 0.5f, v == 0 ? 0.72f : 0.45f, MathF.Min(2f, w * 0.38f), 1.3f, 0.02f);
        switch (v)
        {
            case 0:
            {
                // The bed down the wall, its head at the back; the chest at its foot.
                float ba = side < 0 ? Work.A(h, 0.7f) : 1 - Work.A(h, 0.7f), bd = r.R.R(0.5f, 0.6f);
                h.Bed(wood, blanket, ba, bd, 1.25f, 2.1f, 0.65f);
                h.Box(wood, ba, bd - 1.07f * k, 1.3f, 0.08f, 1.2f);
                h.Box(linen, ba, bd - 0.82f * k, 0.95f, 0.38f, 0.16f, 0.65f);
                h.Chest(wood, ba, bd + 1.4f * k, 1f, 0.55f, 0.62f);
                float td = Work.D(h, 0.35f);
                h.Table(wood, wa, td, 0.9f, 0.6f, 0.8f);
                h.Candle(h.XOf(wa), h.YUp(0.8f), h.ZOf(td), 0.5f, 4f);
                Work.Stool(h, wood, r.R.R(0.45f, 0.6f), r.R.R(0.9f, 0.98f), 0.5f);
                break;
            }
            case 1:
            {
                // The bed across the back wall under the window; the table and a chair near the eye.
                float bd = Work.D(h, 0.56f);
                h.Bed(wood, blanket, wa, bd, 2f, 1.05f, 0.6f);
                h.Box(wood, wa - Work.A(h, 1.02f), bd, 0.08f, 1.1f, 1.1f);
                h.Box(linen, wa - Work.A(h, 0.75f), bd, 0.4f, 0.8f, 0.14f, 0.6f);
                float ta = side < 0 ? r.R.R(0.6f, 0.7f) : r.R.R(0.3f, 0.4f), td = r.R.R(0.72f, 0.82f);
                h.Table(wood, ta, td, 1.1f, 0.75f, 0.78f);
                h.Candle(h.XOf(ta), h.YUp(0.78f), h.ZOf(td), 0.5f, 4f);
                Work.OnBoard(h, "∪o", ta - Work.A(h, 0.3f), ta + Work.A(h, 0.3f), td, 0.8f, 0.25f, 0.45f);
                Work.Chair(h, wood, ta + side * Work.A(h, 0.75f), td + 0.25f * k, 1, 1.05f);
                h.Chest(wood, side < 0 ? 0.12f : 0.88f, 0.3f, 0.5f, 0.9f, 0.6f);
                break;
            }
            default:
            {
                // A garret: the bed under the roof's slope, a chest, the gable window; a candle by the bed.
                float ba = side < 0 ? Work.A(h, 0.75f) : 1 - Work.A(h, 0.75f);
                h.Bed(wood, blanket, ba, 0.68f, 1.2f, 2f, 0.5f);
                h.Box(linen, ba, 0.68f - 0.78f * k, 0.9f, 0.36f, 0.14f, 0.5f);
                h.Chest(wood, 1 - ba, 0.35f, 0.8f, 0.5f, 0.55f);
                Work.Stool(h, wood, ba + side * -Work.A(h, 0.8f), 0.32f, 0.45f);
                h.Candle(h.XOf(ba - side * Work.A(h, 0.8f)), h.YUp(0.45f), h.ZOf(0.32f), 0.55f, 4f);
                h.BackGoods(0.15f, 0.35f, 1.5f, "Ω∩", 0.3f, 0.2f);
                h.Notes.Add("a garret");
                break;
            }
        }
        h.Notes.Add("a bed");
        h.Air(0.4f);
    }
}

public sealed class WorkshopArt : RoomArt
{
    // A workshop is its bench or its machine. Three plans: the joiner's bench under the back window,
    // tools hung either side of it, boards leaning, a sawhorse near the eye; the loom in the middle,
    // the side window's light through its warp; or the wheelwright's, a cartwheel against the back
    // wall and another on its stand near the eye.
    protected override void Compose(Room r)
    {
        int v = Work.Plan(r, 3);
        var h = new Hall(r, r.R.R(0.4f, 0.46f), r.R.R(0.42f, 0.5f), r.R.R(0.48f, 0.54f), r.R.R(0.44f, 0.5f), r.R.R(0.42f, 0.58f), r.R.R(0.42f, 0.58f));
        h.Wall = h.Planks(r.R.R(0.22f, 0.3f), upright: false); h.Floor = h.Boards(r.R.R(0.26f, 0.34f)); h.Ceil = h.Joists(r.R.R(0.9f, 1.3f));
        h.DepthLight = 0.8f; h.Daylit();
        float w = Work.Wide(h), k = h.M / (1 - h.Zn);
        int side = r.R.Chance(0.5f) ? -1 : 1;
        if (v == 0) h.BackWindow(0.5f, 1.05f, 2.3f, MathF.Min(1.8f, w * 0.3f), arch: false);
        else h.SideWindows(side, v == 1 ? 2 : 1, 0.2f, 0.55f, 1f, 2.3f, 1f, arch: false, toward: -0.3f);
        h.Shell(); h.Corners();
        var wood = h.Wood(); var iron = h.Metal(0.3f);
        var g = h.C.Sub("workshop goods");
        switch (v)
        {
            case 0:
            {
                // The bench along the back wall, its vice; tools either side of the window.
                float bd = r.R.R(0.42f, 0.52f), bw = MathF.Min(3f, w * 0.6f);
                h.Box(wood, 0.5f, bd, bw, 0.8f, 0.12f, 0.82f);
                foreach (float a in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f })
                    h.Box(wood, 0.5f + a * Work.A(h, bw / 2 - 0.15f), bd + z * 0.3f * k, 0.12f, 0.12f, 0.82f);
                h.Box(wood, 0.5f, bd, bw - 0.2f, 0.6f, 0.06f, 0.2f);
                h.Box(iron, 0.5f - Work.A(h, bw / 2 - 0.15f), bd + 0.3f * k, 0.22f, 0.22f, 0.2f, 0.94f);
                h.Box(iron, 0.5f - Work.A(h, bw / 2 - 0.15f), bd + 0.42f * k, 0.32f, 0.04f, 0.04f, 1.04f);
                h.Goods("⌐¬=~", h.XOf(0.5f) - (bw / 2 - 0.5f) * h.M, h.YUp(0.97f), h.ZOf(bd), h.XOf(0.5f) + (bw / 2 - 0.3f) * h.M, h.YUp(0.97f), h.ZOf(bd), 0.25f, 0.5f, 0f, 1f, 0.7f);
                h.BackGoods(0.08f, 0.32f, 1.6f, "⌐¬/\\╒┤", 0.18f, 0.45f);
                h.BackGoods(0.68f, 0.92f, 1.6f, "⌐¬/\\╒┤", 0.18f, 0.45f);
                h.Goods("~,'`", h.XOf(0.3f), h.Yf, h.ZOf(bd + 0.15f), h.XOf(0.7f), h.Yf, h.ZOf(bd + 0.3f), 0.1f, 0.5f, 0f, 0.8f, 0.6f);
                // Boards leaning on a side wall.
                for (int i = 0; i < 6; i++)
                {
                    float d = 0.3f + i * 0.045f;
                    h.BoxU(wood, side < 0 ? h.Xl + 0.05f * h.M : h.Xr - 0.25f * h.M, side < 0 ? h.Xl + 0.25f * h.M : h.Xr - 0.05f * h.M,
                        h.YUp(g.R(1.9f, 2.5f)), h.Yf, h.ZOf(d) - 0.1f * h.M, h.ZOf(d) + 0.04f * h.M);
                }
                // The sawhorse near the eye, a plank across it.
                float sa = r.R.R(0.4f, 0.6f), sd = r.R.R(0.88f, 0.96f);
                foreach (float e in new[] { -0.45f, 0.45f })
                {
                    h.Box(wood, sa + e / w, sd, 0.1f, 0.6f, 0.08f, 0.55f);
                    foreach (float z in new[] { -0.22f, 0.22f }) h.Box(wood, sa + e / w, sd + z * k, 0.07f, 0.07f, 0.55f);
                }
                h.Box(wood, sa - 0.05f / w, sd, 2.4f, 0.28f, 0.05f, 0.63f);
                h.Goods("~,'`", h.XOf(sa - 0.15f), h.Yf, h.ZOf(sd - 0.1f), h.XOf(sa + 0.15f), h.Yf, h.ZOf(sd + 0.02f), 0.12f, 0.45f, 0f, 0.8f, 0.6f);
                h.Notes.Add("the joiner's bench");
                break;
            }
            case 1:
            {
                // The loom: its posts, beams and the warp drawn down between them, cloth woven at its foot.
                float la = r.R.R(0.42f, 0.58f), ld = r.R.R(0.5f, 0.62f), lw = MathF.Min(1.9f, w * 0.4f);
                foreach (float e in new[] { -1f, 1f })
                {
                    h.Box(wood, la + e * lw / 2 / w, ld, 0.12f, 0.12f, 1.95f);
                    h.Box(wood, la + e * lw / 2 / w, ld + 0.5f * k, 0.12f, 0.12f, 1f);
                    h.Box(wood, la + e * lw / 2 / w, ld + 0.25f * k, 0.1f, 1f, 0.1f, 0.95f);
                }
                h.Box(wood, la, ld, lw + 0.25f, 0.14f, 0.14f, 1.85f);
                h.Box(wood, la, ld + 0.5f * k, lw + 0.2f, 0.12f, 0.12f, 0.9f);
                var warp = h.Flat(h.Stuff(Ramps.Cloth, 0.3f, 0.15f, 0.95f, (u, vv, f) => { float q = u / 0.045f; return q - MathF.Floor(q) < 0.45f ? 0.95f : -0.2f; }, new[] { " ", " ", "." }));
                h.Sheet(warp, la, ld + 0.06f * k, lw - 0.1f, 0.85f, 1.85f);
                h.Sheet(h.Cloth(0.2f, 0.25f), la, ld + 0.45f * k, lw - 0.15f, 0.28f, 1.02f);
                h.Box(wood, la, ld + 0.25f * k, lw - 0.1f, 0.08f, 0.35f, 1.1f);   // the reed, swung toward the weaver
                h.Bench(wood, la, ld + 1.1f * k, lw * 0.8f, 0.35f, 0.5f);
                h.WallGoods(-side, 0.15f, 0.6f, 1.5f, "∞§@", 0.35f, 0.3f, 0.15f);
                h.WallGoods(-side, 0.15f, 0.6f, 1.1f, "∞§@", 0.35f, 0.3f, 0.15f);
                h.Notes.Add("a loom");
                break;
            }
            default:
            {
                // The wheelwright's: wheels against the back wall, one on its stand near the eye, spokes on the floor.
                int n = r.R.I(2, 4);
                for (int i = 0; i < n; i++)
                    h.Wheel(wood, 0.18f + i * 0.22f, 0.03f + i * 0.015f, 0.62f, 0.64f, 10, 0, 0.09f, g.R(0, 1f));
                float na = side < 0 ? r.R.R(0.6f, 0.7f) : r.R.R(0.3f, 0.4f), nd = r.R.R(0.86f, 0.95f);
                h.Box(wood, na, nd + 0.05f * k, 0.2f, 0.2f, 0.4f);
                h.Wheel(wood, na, nd, 0.68f, 0.95f, 12, 0, 0.1f, g.R(0, 1f));
                h.Barrel(wood, side < 0 ? 0.1f : 0.9f, 0.45f, 0.34f, 0.85f);
                h.Goods("/\\|", h.XOf(0.2f), h.Yf, h.ZOf(0.7f), h.XOf(0.8f), h.Yf, h.ZOf(0.62f), 0.25f, 0.45f, 0f, 0.8f, 0.5f);
                h.Notes.Add("cartwheels");
                break;
            }
        }
        h.Air(0.4f);
    }
}

public sealed class DryingArt : RoomArt
{
    // A loft under the rafters, poles across it one behind another and bunches hanging from every one,
    // the light coming in under them: through the loft door open on the day, through slats down one
    // side, or from a brazier on the floor for the night's drying.
    protected override void Compose(Room r)
    {
        int v = Work.Plan(r, 3);
        var h = new Hall(r, r.R.R(0.46f, 0.52f), r.R.R(0.34f, 0.42f), r.R.R(0.3f, 0.36f), r.R.R(0.55f, 0.65f), r.R.R(0.42f, 0.58f), 0.5f, r.R.R(1f, 1.3f));
        h.Wall = h.Planks(r.R.R(0.2f, 0.28f)); h.Floor = h.Boards(r.R.R(0.3f, 0.4f)); h.Ceil = h.Ribbed(r.R.R(0.55f, 0.75f), Ramps.Wood);
        h.HazeK = 1.3f; h.DepthLight = 0.8f; h.Daylit();
        float w = Work.Wide(h);
        if (v == 0) h.BackOpening(r.R.R(0.4f, 0.6f), 1.1f, 1.6f, HallOpen.Outside, arch: false, sill: 0.2f);
        else if (v == 1)
        {
            h.SideWindows(-1, 4, 0.05f, 0.75f, 0.6f, 1.9f, 0.7f, arch: false, toward: -0.2f);
            foreach (var o in h.Openings) { o.Mullions = 3; o.Transom = false; o.BarW = 0.18f; }
            h.BackWindow(0.5f, 1.2f, 1.9f, 0.6f, arch: false, light: false);
        }
        else h.BackWindow(0.5f, 1.1f, 1.8f, 0.6f, arch: false);
        h.Shell(); h.Corners();
        var wood = h.Wood();
        if (v == 2)
        {
            float ba = r.R.R(0.42f, 0.58f), bd = r.R.R(0.55f, 0.7f);
            h.Drum(h.Metal(0.2f), ba, bd, 0.32f, 0.22f, 0.45f);
            h.Box(h.Metal(0.2f), ba, bd, 0.06f, 0.06f, 0.45f);
            h.Fire(h.XOf(ba), h.YUp(0.67f), h.ZOf(bd), 0.45f, 0.4f, 0.75f, 7f);
            h.Notes.Add("a brazier");
        }
        // What hangs: herbs in tied bunches, strings of onions, or leaves in long ranks.
        int what = r.R.I(0, 3);
        var herb = what == 1
            ? h.Stuff(Ramps.Tile, 0.5f, 0.1f, 0.9f)
            : h.Stuff(Ramps.Thatch, 0.6f, what == 2 ? 0.05f : 0.15f, 0.95f, (u, vv, f) => 0.5f + 0.6f * h.N.Fbm(u * 9, vv * 9, 2));
        var g = h.C.Sub("bunches");
        float top = (h.Yf - h.Yc) / h.M - 0.25f;
        int poles = r.R.I(4, 6);
        for (int i = 0; i < poles; i++)
        {
            float d = 0.1f + i * (0.86f - 0.1f) / (poles - 1) + g.R(-0.03f, 0.03f);
            h.Box(wood, 0.5f, d, w, 0.08f, 0.08f, top - 0.08f);
            for (float m = g.R(0.1f, 0.25f); m < w - 0.1f; m += what == 2 ? g.R(0.14f, 0.2f) : g.R(0.2f, 0.32f))
            {
                if (g.Chance(0.12f)) continue;
                float a = m / w, len = what == 2 ? g.R(0.45f, 0.7f) : g.R(0.28f, 0.5f);
                if (what == 1)
                {
                    // A string of onions, one under another.
                    float y = top - 0.12f;
                    for (int j = 0; j < 4 && y > top - len; j++, y -= 0.13f) h.Drum(herb, a + g.R(-0.006f, 0.006f), d, 0.065f, 0.11f, y - 0.11f, 0.5f, true);
                }
                else
                {
                    h.Drum(herb, a, d, 0.025f, 0.12f, top - 0.16f, 0, false);
                    h.Drum(herb, a, d, what == 2 ? 0.07f : g.R(0.08f, 0.13f), len, top - 0.14f - len, 0.45f, true);
                }
            }
        }
        // Trays of what is laid flat, racked down the far side.
        h.Case(h.Shelved(new[] { " ", ".", "·", ":", "∙" }, 0.3f, 0.05f, 0.1f, 0.4f), 1, 0.15f, 0.65f, 1.4f, 0.6f);
        h.Goods("·,'", h.XOf(0.2f), h.Yf, h.ZOf(0.9f), h.XOf(0.8f), h.Yf, h.ZOf(0.3f), 0.3f, 0.4f, 0f, 0.6f, 0.4f);
        h.Notes.Add(what switch { 1 => "onions drying", 2 => "leaves drying", _ => "bunches drying" });
        h.Air(0.35f);
    }
}

public sealed class PackingArt : RoomArt
{
    // Crates: stacked down both walls to the loading door open on the day; stacked against the back
    // wall behind the packing table, the door in the side wall; or one swung up on the hoist's rope
    // from the beam while the rest stand in their stacks.
    protected override void Compose(Room r)
    {
        int v = Work.Plan(r, 3);
        var h = new Hall(r, r.R.R(0.42f, 0.48f), v == 0 ? r.R.R(0.3f, 0.36f) : r.R.R(0.42f, 0.5f), r.R.R(0.48f, 0.55f), r.R.R(0.42f, 0.48f), r.R.R(0.42f, 0.58f), r.R.R(0.42f, 0.58f));
        h.Wall = h.Planks(r.R.R(0.22f, 0.3f), upright: r.R.Chance(0.5f)); h.Floor = h.Boards(r.R.R(0.3f, 0.4f)); h.Ceil = h.Joists(r.R.R(1f, 1.4f));
        h.DepthLight = 0.8f; h.Daylit();
        float w = Work.Wide(h), k = h.M / (1 - h.Zn);
        int side = r.R.Chance(0.5f) ? -1 : 1;
        if (v == 0) h.BackOpening(0.5f, MathF.Min(2.4f, w * 0.5f), 2.5f, HallOpen.Outside, arch: false);
        else if (v == 1) { var dr = h.SideOpening(side, r.R.R(0.35f, 0.55f), 1.5f, 2.3f, HallOpen.Outside, arch: false); h.LightThrough(dr, -0.1f); }
        else h.BackWindow(r.R.R(0.3f, 0.7f), 1.2f, 2.4f, 1.2f, arch: false);
        h.Shell(); h.Corners();
        var crate = Work.Crating(h); var wood = h.Wood(); var sack = Work.Sacking(h);
        var g = h.C.Sub("stacks");
        void Stack(float a, float d, int high, float size)
        {
            for (int j = 0; j < high; j++)
                h.Box(crate, a + g.R(-0.008f, 0.008f), d + g.R(-0.01f, 0.01f), size * g.R(0.9f, 1.05f), size, size * 0.85f, j * size * 0.86f);
        }
        void Rank(int s, float d0, float d1, int maxHigh)
        {
            for (float m = 0.4f; ; m += 0.68f)
            {
                float d = d0 + m * h.M / (1 - h.Zn);
                if (d > d1) break;
                Stack(s < 0 ? Work.A(h, 0.4f) : 1 - Work.A(h, 0.4f), d, g.I(1, maxHigh + 1), 0.62f);
                if (g.Chance(0.5f)) Stack(s < 0 ? Work.A(h, 1.05f) : 1 - Work.A(h, 1.05f), d, g.I(1, maxHigh), 0.6f);
            }
        }
        switch (v)
        {
            case 0:
                Rank(-1, 0.05f, 1.1f, 4); Rank(1, 0.05f, 1.1f, 4);
                for (int i = 0; i < 3; i++) Work.Sack(h, sack, 0.5f + (i - 1) * Work.A(h, 0.55f), 0.15f + g.R(0, 0.04f), 0.28f, 0.62f);
                h.Notes.Add("the loading door open");
                break;
            case 1:
            {
                for (float a = 0.1f; a < 0.92f; a += Work.A(h, 0.66f)) Stack(a, 0.05f, g.I(2, 5), 0.62f);
                Rank(-side, 0.3f, 0.75f, 3);
                float ta = 0.5f + side * -0.05f, td = r.R.R(0.84f, 0.92f);
                h.Table(wood, ta, td, MathF.Min(2.6f, w * 0.5f), 0.9f, 0.85f);
                h.Box(crate, ta - Work.A(h, 0.4f), td, 0.6f, 0.5f, 0.42f, 0.85f);
                h.Goods("~,'\"", h.XOf(ta - Work.A(h, 0.6f)), h.YUp(1.3f), h.ZOf(td), h.XOf(ta - Work.A(h, 0.2f)), h.YUp(1.3f), h.ZOf(td), 0.06f, 0.6f, 0f, 1f, 0.9f);
                h.Box(crate, ta + Work.A(h, 0.55f), td + 0.05f * k, 0.7f, 0.04f, 0.5f, 0.86f);   // the lid
                h.Goods("~,'", h.XOf(0.25f), h.Yf, h.ZOf(0.98f), h.XOf(0.75f), h.Yf, h.ZOf(0.6f), 0.15f, 0.55f, 0f, 0.7f, 0.5f);
                h.Notes.Add("crates packed in straw");
                break;
            }
            default:
            {
                Rank(side, 0.05f, 1.05f, 3);
                for (float a = 0.1f; a < 0.6f; a += Work.A(h, 0.66f)) Stack(side < 0 ? 1 - a : a, 0.05f, g.I(1, 4), 0.62f);
                // The hoist: a block on the beam, its rope, a crate swung up in the sling.
                float ha = 0.5f - side * 0.1f, hd = r.R.R(0.62f, 0.72f), cy = r.R.R(0.9f, 1.2f), beam = (h.Yf - h.Yc) / h.M;
                h.Box(wood, 0.5f, hd, w, 0.2f, 0.22f, beam - 0.22f);
                h.Box(h.Metal(0.2f), ha, hd, 0.18f, 0.14f, 0.25f, beam - 0.47f);
                var rope = h.Stuff(Ramps.Bark, 0.35f, 0f, 0.8f);
                h.Box(rope, ha, hd, 0.04f, 0.04f, beam - 0.47f - cy - 0.75f, cy + 0.75f);
                h.Box(rope, ha + Work.A(h, 0.2f), hd, 0.03f, 0.03f, beam - 0.47f - 0.3f, 0.3f);
                h.Box(crate, ha, hd, 0.95f, 0.75f, 0.75f, cy);
                Work.Sack(h, sack, side < 0 ? 0.62f : 0.38f, 0.92f, 0.3f, 0.7f);
                h.Notes.Add("a crate on the hoist");
                break;
            }
        }
        h.Notes.Add("crates");
        h.Air(0.4f);
    }
}

public sealed class TeahouseArt : RoomArt
{
    // Paper screens glowing with the day, their lattice dark in them; low tables and cushions on the
    // boards, the kettle on its brazier, a lantern hung. The screens are the back wall, or run down one
    // side with the tables in a rank beside them.
    protected override void Compose(Room r)
    {
        int v = Work.Plan(r, 2);
        var h = new Hall(r, r.R.R(0.48f, 0.54f), r.R.R(0.44f, 0.52f), r.R.R(0.42f, 0.48f), r.R.R(0.34f, 0.4f), r.R.R(0.42f, 0.58f), v == 1 ? r.R.R(0.55f, 0.65f) : 0.5f);
        h.Wall = h.Plaster(r.R.R(0.9f, 1.2f)); h.Floor = h.Boards(r.R.R(0.8f, 1f)); h.Ceil = h.Joists(r.R.R(0.6f, 0.8f));
        h.DepthLight = 0.8f; h.HazeK = 1.4f; h.Daylit();
        float w = Work.Wide(h), k = h.M / (1 - h.Zn);
        if (v == 0)
        {
            var sc = h.BackWindow(0.5f, 0.15f, 2.15f, w * 0.82f, arch: false);
            sc.Mullions = (int)(w * 1.6f); sc.Transom = true; sc.BarW = 0.06f;
        }
        else
        {
            h.SideWindows(-1, 3, 0.15f, 0.85f, 0.15f, 2.1f, 1.5f, arch: false, toward: -0.15f);
            foreach (var o in h.Openings) { o.Mullions = 4; o.BarW = 0.07f; }
            h.BackOpening(0.5f, 1.1f, 2f, HallOpen.Dark, arch: false);
        }
        h.Shell(); h.Corners();
        var wood = h.Wood(0.5f); var cushion = h.Cloth(0.35f, 0.55f);
        var lac = h.Stuff(Ramps.Wood, 0.6f, 0.05f, 1.1f, (u, vv, f) => f == Hall.Face.Floor ? 1.05f + 0.15f * h.N.Fbm(u * 3, vv * 3, 2) : 0.55f);
        var g = h.C.Sub("teahouse");
        void Low(float a, float d)
        {
            h.Box(lac, a, d, 1.3f, 0.95f, 0.1f, 0.36f);
            foreach (float e in new[] { -1f, 1f }) h.Box(wood, a + e * 0.52f / w, d, 0.1f, 0.85f, 0.36f);
            foreach (float e in new[] { -1f, 1f }) h.Box(cushion, a + e * 1.05f / w, d, 0.6f, 0.6f, 0.14f);
            h.Goods("∪o", h.XOf(a) - 0.3f * h.M, h.YUp(0.48f), h.ZOf(d), h.XOf(a) + 0.3f * h.M, h.YUp(0.48f), h.ZOf(d), 0.2f, 0.4f, 0f, 1.1f, 0.7f);
        }
        if (v == 0)
            for (int i = 0; i < 3; i++) Low(i % 2 == 0 ? r.R.R(0.25f, 0.35f) : r.R.R(0.65f, 0.75f), 0.22f + i * 0.2f);
        else
            for (int i = 0; i < 3; i++) Low(r.R.R(0.34f, 0.42f), 0.15f + i * 0.24f);
        // The kettle on its brazier, its steam; the near table with the pot and cups.
        float ka = v == 0 ? (r.R.Chance(0.5f) ? 0.12f : 0.88f) : 0.82f, kd = v == 0 ? 0.55f : 0.35f;
        h.Drum(h.Metal(0.2f), ka, kd, 0.28f, 0.35f);
        h.Fire(h.XOf(ka), h.YUp(0.35f), h.ZOf(kd), 0.35f, 0.25f, 0.6f, 5f);
        h.Drum(h.Metal(0.35f), ka, kd, 0.2f, 0.25f, 0.5f, 0.3f, true);
        h.Box(h.Metal(0.35f), ka + 0.22f / w, kd, 0.18f, 0.04f, 0.04f, 0.65f);
        float na = r.R.R(0.45f, 0.6f), nd = r.R.R(0.92f, 1f);
        h.Box(wood, na, nd, 1.1f, 0.75f, 0.08f, 0.3f);
        foreach (float e in new[] { -1f, 1f }) h.Box(wood, na + e * 0.45f / w, nd, 0.08f, 0.6f, 0.3f);
        h.Drum(h.Stuff(Ramps.Tile, 0.3f, 0.2f, 0.85f), na - 0.1f / w, nd, 0.14f, 0.16f, 0.38f, 0.4f, true);
        foreach (float e in new[] { 0.2f, 0.36f }) h.Drum(h.Stuff(Ramps.Plaster, 0.2f, 0.1f, 0.95f), na + e / w, nd - 0.08f * k, 0.05f, 0.06f, 0.38f);
        h.Hanging(r.R.R(0.4f, 0.6f), r.R.R(0.35f, 0.55f), 2f, h.Li.Dark ? 0.8f : 0.45f, 6f);
        h.Notes.Add("paper screens"); h.Notes.Add("a teapot");
        h.Air(0.3f);
    }
}

public sealed class DairyArt : RoomArt
{
    // A cool room, whitewashed: wide pans of milk setting on the stone bench, cheeses ripening on their
    // shelves, the churn standing near the eye. Or the cheese press in the middle under the window; or a
    // vaulted cellar racked with cheeses to the dark.
    protected override void Compose(Room r)
    {
        int v = Work.Plan(r, 3);
        var h = v == 2
            ? new Hall(r, r.R.R(0.42f, 0.48f), r.R.R(0.3f, 0.36f), r.R.R(0.36f, 0.42f), r.R.R(0.5f, 0.58f), r.R.R(0.44f, 0.56f), 0.5f, 1f)
            : new Hall(r, r.R.R(0.4f, 0.46f), r.R.R(0.42f, 0.5f), r.R.R(0.46f, 0.52f), r.R.R(0.46f, 0.52f), r.R.R(0.42f, 0.58f), r.R.R(0.42f, 0.58f));
        h.Wall = v == 2 ? h.Ashlar(0.4f, 0.9f) : h.Plaster(0f); h.Floor = h.Flags(r.R.R(0.6f, 0.9f));
        h.Ceil = v == 2 ? h.Ribbed(r.R.R(2f, 3f)) : h.Joists(r.R.R(1f, 1.3f));
        h.DepthLight = 0.8f; h.Daylit();
        float w = Work.Wide(h), k = h.M / (1 - h.Zn);
        int side = r.R.Chance(0.5f) ? -1 : 1;
        if (v == 0) h.BackWindow(r.R.R(0.4f, 0.6f), 1.6f, 2.4f, 1f, arch: false);
        else if (v == 1) h.SideWindows(-side, 1, 0.3f, 0.3f, 1.2f, 2.3f, 1.1f, arch: false, toward: -0.2f);
        else h.BackWindow(0.5f, 1.8f, 2.2f, 0.7f, arch: true);
        h.Shell(); h.Corners();
        var wood = h.Wood(); var stone = h.Stone(0.95f);
        var milk = h.Stuff(Ramps.Plaster, 0.1f, 0.05f, 1.05f);
        var cheese = h.Stuff(Ramps.Straw, 0.6f, 0.05f, 0.95f);
        var g = h.C.Sub("dairy");
        // Shelves of cheeses down a wall: planks and the rounds on them.
        void Cheeses(int s, float d0, float d1, int rows)
        {
            float X0 = s < 0 ? h.Xl : h.Xr - 0.55f * h.M, X1 = s < 0 ? h.Xl + 0.55f * h.M : h.Xr;
            for (int j = 0; j < rows; j++)
            {
                float y = 0.45f + j * 0.48f;
                h.BoxU(wood, X0, X1, h.YUp(y), h.YUp(y - 0.05f), h.ZOf(d1), h.ZOf(d0));
                for (float d = d0 + 0.02f; d < d1; d += Work.D(h, g.R(0.4f, 0.5f)))
                    if (g.Chance(0.85f)) h.Drum(cheese, s < 0 ? Work.A(h, 0.27f) : 1 - Work.A(h, 0.27f), d, 0.21f, 0.15f, y, 0.15f, true);
            }
        }
        // The churn: a tall staved tub, its lid, the dasher's staff and handle.
        void Churn(float a, float d)
        {
            const float c = 1.3f;
            h.Drum(wood, a, d, 0.24f * c, 0.88f * c, 0, 0.06f, true);
            h.Drum(h.Metal(0.25f), a, d, 0.26f * c, 0.05f * c, 0.2f * c, 0, false);
            h.Drum(h.Metal(0.25f), a, d, 0.255f * c, 0.05f * c, 0.7f * c, 0, false);
            h.Drum(wood, a, d, 0.03f * c, 0.55f * c, 0.88f * c, 0, true);
            h.Box(wood, a, d, 0.34f * c, 0.05f * c, 0.05f * c, 1.38f * c);
            h.Notes.Add("a churn");
        }
        switch (v)
        {
            case 0:
            {
                // The stone bench down one wall, the milk setting in wide pans on it.
                float ba = side < 0 ? Work.A(h, 0.4f) : 1 - Work.A(h, 0.4f);
                h.Box(stone, ba, 0.45f, 0.75f, Work.Deep(h) * 0.75f, 0.12f, 0.78f);
                for (float d = 0.12f; d < 0.8f; d += Work.D(h, 0.36f)) h.Box(stone, ba, d, 0.6f, 0.12f, 0.78f);
                for (float d = 0.15f; d < 0.82f; d += Work.D(h, g.R(0.55f, 0.7f))) h.Drum(milk, ba, d, 0.28f, 0.1f, 0.9f, 0f, true);
                Cheeses(-side, 0.1f, 0.65f, 4);
                h.BackCase(h.Shelved(new[] { " ", ".", "o", "Ö", "◘" }, 0.5f, 0.22f, 0.3f, 0.35f), 0.25f, 0.75f, 1.3f, 0.35f);
                Churn(r.R.R(0.4f, 0.6f), r.R.R(0.95f, 1.02f));
                break;
            }
            case 1:
            {
                // The press: two posts, a crossbeam, the screw down to the follower on the vat.
                float pa = r.R.R(0.42f, 0.58f), pd = r.R.R(0.42f, 0.55f);
                h.Box(wood, pa, pd, 1.2f, 0.8f, 0.15f, 0.45f);
                foreach (float e in new[] { -1f, 1f }) h.Box(wood, pa + e * 0.5f / w, pd, 0.14f, 0.14f, 1.9f);
                h.Box(wood, pa, pd, 1.25f, 0.18f, 0.2f, 1.75f);
                h.Drum(h.Metal(0.3f), pa, pd, 0.05f, 0.85f, 0.9f);
                h.Box(wood, pa, pd, 0.7f, 0.06f, 0.06f, 1.5f);
                h.Drum(wood, pa, pd, 0.3f, 0.3f, 0.6f, 0, true);
                h.Drum(cheese, pa, pd, 0.27f, 0.12f, 0.9f);
                h.BackCase(h.Shelved(new[] { " ", ".", "o", "●", "●" }, 0.45f, 0.35f, 0.25f, 0.6f), 0.08f, 0.92f, 1.9f, 0.4f);
                Churn(side < 0 ? r.R.R(0.7f, 0.8f) : r.R.R(0.2f, 0.3f), r.R.R(0.88f, 0.95f));
                h.Notes.Add("the cheese press");
                break;
            }
            default:
            {
                Cheeses(-1, 0.05f, 1.05f, 4); Cheeses(1, 0.05f, 1.05f, 4);
                h.Hanging(0.5f, r.R.R(0.35f, 0.55f), 2.1f, h.Li.Dark ? 0.85f : 0.55f, 7f);
                h.Notes.Add("cheeses ripening in the cellar");
                break;
            }
        }
        h.Air(0.4f);
    }
}

public sealed class MillArt : RoomArt
{
    protected override float Height => 0.8f;
    // The stones in their wooden tun on the dais, the hopper over them, the shaft rising to the gear
    // above; the great cogwheel standing in its slot in the back wall, or turning near the eye cut by
    // the frame; sacks heaped; flour hanging in the light.
    protected override void Compose(Room r)
    {
        int v = Work.Plan(r, 2);
        var h = new Hall(r, r.R.R(0.42f, 0.48f), r.R.R(0.42f, 0.5f), r.R.R(0.54f, 0.6f), r.R.R(0.36f, 0.42f), r.R.R(0.42f, 0.58f), r.R.R(0.42f, 0.58f));
        h.Wall = r.R.Chance(0.5f) ? h.Planks(r.R.R(0.22f, 0.3f)) : h.Ashlar(0.45f, 1f); h.Floor = h.Boards(r.R.R(0.3f, 0.4f));
        h.Ceil = h.Joists(r.R.R(1.1f, 1.5f));
        h.HazeK = 1.7f; h.DepthLight = 0.75f; h.Daylit();
        float w = Work.Wide(h), k = h.M / (1 - h.Zn), wall = (h.Yf - h.Yc) / h.M;
        int side = r.R.Chance(0.5f) ? -1 : 1;
        float wd = r.R.R(0.3f, 0.5f);
        h.SideWindows(side, 1, wd, wd, 1.4f, 2.6f, 1f, arch: false, toward: -0.25f);
                h.Shell(); h.Corners();
        var wood = h.Wood(); var iron = h.Metal(0.2f);
        var g = h.C.Sub("mill");
        // A millstone's face is dressed in furrows running out from its eye.
        Hall.Surf Millstone(float a, float d) => h.Stuff(Ramps.Stone, 0.08f, 0.04f, 0.95f, (u, vv, f) =>
        {
            if (f != Hall.Face.Floor) return 0.7f + 0.2f * h.N.Fbm(u * 6, vv * 6, 2);
            float dx = u - h.XOf(a) / h.M, dz = vv - h.ZOf(d) / h.M, rr = MathF.Sqrt(dx * dx + dz * dz);
            if (rr < 0.1f) return -0.6f;
            float ang = MathF.Atan2(dz, dx) + rr * 0.9f, q = ang / MathF.Tau * 12;
            return q - MathF.Floor(q) < 0.22f ? -0.4f : 0.75f;
        });
        float sa = v == 0 ? r.R.R(0.4f, 0.6f) : (side < 0 ? r.R.R(0.55f, 0.65f) : r.R.R(0.35f, 0.45f)), sd = v == 0 ? r.R.R(0.42f, 0.52f) : r.R.R(0.3f, 0.42f);
        // The dais, the tun, the hopper on its horse, the shaft.
        h.Box(wood, sa, sd, 2.4f, 2.2f, 0.5f);
        h.Drum(wood, sa, sd, 0.85f, 0.5f, 0.5f, 0, true);
        h.Drum(Millstone(sa, sd), sa, sd, 0.72f, 0.12f, 1f, 0, true);
        foreach (float e in new[] { -1f, 1f }) h.Box(wood, sa + e * 0.5f / w, sd, 0.08f, 0.08f, 0.9f, 1.1f);
        h.Box(wood, sa, sd, 1.05f, 0.1f, 0.1f, 1.95f);
        h.Box(wood, sa, sd - 0.05f * k, 0.8f, 0.8f, 0.45f, 2.05f);
        h.Box(wood, sa, sd - 0.05f * k, 0.35f, 0.35f, 0.25f, 1.8f);
        h.Drum(wood, sa, sd - 0.55f * k, 0.13f, wall - 1f, 1f, 0, false);
        h.Notes.Add("the millstones");
        if (v == 0)
        {
            // The pit wheel in its slot in the back wall, its cogs, the wallower on the shaft above.
            float wr = MathF.Min(1.5f, wall * 0.42f);
            float pa = sa < 0.5f ? 0.5f + Work.A(h, wr + 0.4f) : 0.5f - Work.A(h, wr + 0.4f);
            h.Wheel(wood, pa, 0.01f, wr, wr + 0.15f, 8, 36, 0.14f, g.R(0, 1f));
            h.Drum(wood, sa, sd - 0.55f * k, 0.45f, 0.3f, wall - 0.75f, 0, true);
            h.Goods("▪", h.XOf(sa) - 0.48f * h.M, h.YUp(wall - 0.6f), h.ZOf(sd - 0.55f * k), h.XOf(sa) + 0.48f * h.M, h.YUp(wall - 0.6f), h.ZOf(sd - 0.55f * k), 0.12f, 0.3f, 0f, 1f, 1f);
        }
        else
        {
            // The great spur wheel turning near the eye, cut by the frame; the sack hoist's chain.
            float wa = side < 0 ? r.R.R(0.12f, 0.2f) : r.R.R(0.8f, 0.88f), wr = MathF.Min(1.6f, wall * 0.45f);
            h.Wheel(wood, wa, r.R.R(0.9f, 0.98f), wr, wr + 0.25f, 8, 40, 0.15f, g.R(0, 1f));
            h.Drum(wood, wa, r.R.R(0.9f, 0.98f) + 0.1f * k, 0.16f, wall, 0, 0, false);
            float ca = 1 - sa;
            h.Box(iron, ca, 0.55f, 0.03f, 0.03f, wall - 1.3f, 1.3f);
            Work.Sack(h, Work.Sacking(h), ca, 0.55f, 0.28f, 0.65f, 0.6f);
            h.Notes.Add("the great cogwheel");
        }
        var sack = Work.Sacking(h);
        float ka = side < 0 ? 0.82f : 0.18f;
        for (int i = 0; i < 5; i++)
            Work.Sack(h, sack, ka + (i % 3 - 1) * Work.A(h, 0.5f), 0.75f + (i / 3) * 0.12f + g.R(-0.02f, 0.02f), 0.3f, g.R(0.6f, 0.75f), i >= 3 ? 0.55f : 0f);
        h.Goods("·.", h.XOf(0.25f), h.Yf, h.ZOf(0.95f), h.XOf(0.75f), h.Yf, h.ZOf(0.55f), 0.2f, 0.1f, 0f, 0.7f, 0.5f);
        h.Notes.Add("flour in the air");
        h.Air(0.35f);
    }
}

public sealed class DormitoryArt : RoomArt
{
    // Where many sleep: bunks in two ranks down the walls, the aisle between them running to the
    // window at the end; or pallets laid in rows on the boards of a long attic under its rafters; or
    // a barrack's beds side by side under the windows, a chest at the foot of each.
    protected override void Compose(Room r)
    {
        int v = Work.Plan(r, 3);
        var h = v == 1
            ? new Hall(r, r.R.R(0.46f, 0.52f), r.R.R(0.3f, 0.36f), r.R.R(0.28f, 0.34f), r.R.R(0.6f, 0.68f), r.R.R(0.44f, 0.56f), 0.5f, r.R.R(1f, 1.3f))
            : new Hall(r, r.R.R(0.42f, 0.48f), v == 0 ? r.R.R(0.34f, 0.4f) : r.R.R(0.5f, 0.58f), r.R.R(0.44f, 0.5f), r.R.R(0.46f, 0.54f), r.R.R(0.42f, 0.58f), r.R.R(0.44f, 0.56f));
        h.Wall = v == 1 ? h.Planks(r.R.R(0.2f, 0.28f)) : h.Plaster(r.R.Chance(0.5f) ? r.R.R(1.3f, 1.8f) : 0f);
        h.Floor = h.Boards(r.R.R(0.24f, 0.32f));
        h.Ceil = v == 1 ? h.Ribbed(r.R.R(0.6f, 0.8f), Ramps.Wood) : h.Joists(r.R.R(0.9f, 1.2f));
        h.DepthLight = 0.8f; h.Daylit();
        float w = Work.Wide(h), k = h.M / (1 - h.Zn);
        if (v == 0) h.BackWindow(r.R.R(0.4f, 0.6f), 0.9f, 2.3f, MathF.Min(1.3f, w * 0.25f), arch: false);
        else if (v == 1) h.BackWindow(0.5f, 0.8f, 1.6f, 0.7f, arch: false);
        else h.BackWindow(0.5f, 1.2f, 2.4f, MathF.Min(1.1f, w * 0.18f), arch: false);
        if (v == 2) h.SideWindows(r.R.Chance(0.5f) ? -1 : 1, 2, 0.3f, 0.75f, 1.2f, 2.3f, 0.8f, arch: false);
        h.Shell(); h.Corners();
        var wood = h.Wood(); var linen = h.Stuff(Ramps.Plaster, 0.15f, 0f, 1.05f);
        var g = h.C.Sub("dormitory");
        // Every blanket its own: grey, brown or a dull red, a few in checks.
        Hall.Surf Blanket() => h.Stuff(Ramps.Cloth, g.R(0.1f, 0.4f), g.R(0f, 0.45f), g.R(0.85f, 1.1f), g.Chance(0.3f)
            ? (u, vv, f) => (((int)MathF.Floor(u / 0.25f) + (int)MathF.Floor(vv / 0.25f)) & 1) == 0 ? 0.95f : 0.55f
            : (u, vv, f) => 0.65f + 0.35f * MathF.Abs(MathF.Sin(u * 6 + vv * 2)));
        switch (v)
        {
            case 0:
            {
                // Bunks, their heads to the walls: two decks on four posts.
                int ranks = r.R.I(3, 5);
                float step = MathF.Min(0.25f, 0.8f / ranks);
                for (int i = ranks - 1; i >= 0; i--)
                {
                    float d = 0.1f + i * step;
                    foreach (int s in new[] { -1, 1 })
                    {
                        float a = s < 0 ? Work.A(h, 1f) : 1 - Work.A(h, 1f);
                        foreach (float pz in new[] { -0.42f, 0.42f }) foreach (float px in new[] { -0.92f, 0.92f })
                            h.Box(wood, a + px / w, d + pz * k, 0.08f, 0.08f, 1.75f);
                        foreach (float y in new[] { 0.3f, 1.15f })
                        {
                            h.Box(wood, a, d, 1.95f, 0.9f, 0.08f, y);
                            h.Box(Blanket(), a + s * 0.12f / w, d, 1.5f, 0.85f, 0.14f, y + 0.08f);
                            h.Box(linen, a - s * 0.75f / w, d, 0.35f, 0.6f, 0.12f, y + 0.08f);
                        }
                    }
                }
                if (r.R.Chance(0.5f)) { h.Drum(h.Metal(0.2f), 0.5f, 0.45f, 0.28f, 0.25f, 0.45f); h.Fire(h.XOf(0.5f), h.YUp(0.72f), h.ZOf(0.45f), 0.4f, 0.4f, 0.7f, 6f); h.Notes.Add("a brazier in the aisle"); }
                else h.Chest(wood, 0.5f, 0.12f, 1f, 0.55f, 0.6f);
                h.Notes.Add("rows of bunks");
                break;
            }
            case 1:
            {
                // Pallets on the boards in two rows, a lamp on its chain, clothes hung from the rafters.
                for (int i = 0; i < 5; i++)
                {
                    float d = 0.15f + i * 0.2f;
                    foreach (float a in new[] { Work.A(h, 1f), 1 - Work.A(h, 1f) })
                    {
                        if (g.Chance(0.15f)) continue;
                        // Laid across, the head to the wall: a tick of straw, the blanket over it.
                        float aa = a + g.R(-0.01f, 0.01f), sgn = a < 0.5f ? -1 : 1;
                        h.Box(h.Stuff(Ramps.Straw, 0.65f, 0.05f, 1f), aa, d, 1.95f, 0.85f, 0.15f);
                        h.Box(Blanket(), aa - sgn * 0.2f / w, d, 1.45f, 0.9f, 0.08f, 0.15f);
                        h.Box(linen, aa + sgn * 0.75f / w, d, 0.35f, 0.65f, 0.12f, 0.15f);
                    }
                }
                h.Hanging(0.5f, r.R.R(0.55f, 0.7f), 2f, h.Li.Dark ? 0.85f : 0.5f, 9f);
                h.Goods("Ω∩¥", h.XOf(0.15f), h.YUp(2.3f), h.ZOf(0.2f), h.XOf(0.85f), h.YUp(2.3f), h.ZOf(0.7f), 0.5f, 0.2f, 0.15f, 0.8f, 0.6f);
                h.Notes.Add("pallets under the rafters");
                break;
            }
            default:
            {
                // A barrack: beds side by side, their heads to the back wall, a chest at each foot.
                int n = Math.Clamp((int)(w / 1.5f), 3, 6);
                for (int i = 0; i < n; i++)
                {
                    float a = (i + 0.5f) / n, d = Work.D(h, 1f);
                    if (MathF.Abs(a - 0.5f) < 0.5f / n) continue;   // the window's bay is left free
                    h.Bed(wood, Blanket(), a, d, 0.9f, 1.95f, 0.55f);
                    h.Box(linen, a, d - 0.72f * k, 0.65f, 0.35f, 0.12f, 0.55f);
                    h.Chest(wood, a, d + 1.3f * k, 0.75f, 0.45f, 0.5f);
                }
                float ta = r.R.R(0.4f, 0.6f), td = r.R.R(0.85f, 0.93f);
                h.Table(wood, ta, td, 1.8f, 0.8f, 0.8f);
                h.Candle(h.XOf(ta), h.YUp(0.8f), h.ZOf(td), 0.5f, 5f);
                Work.OnBoard(h, "∪o♠", ta - Work.A(h, 0.6f), ta + Work.A(h, 0.6f), td, 0.82f, 0.3f, 0.4f, 0.6f);
                Work.Stool(h, wood, ta - Work.A(h, 0.6f), td + 0.6f * k);
                h.Notes.Add("a barrack's beds");
                break;
            }
        }
        h.Air(0.4f);
    }
}

public sealed class LandingArt : RoomArt
{
    // The head of the stair: a passage of boards to the window at its end, doors off it on both
    // hands, the banister and its newel near the eye; or the stair itself climbing along one wall to
    // the half-landing under its window.
    protected override void Compose(Room r)
    {
        int v = Work.Plan(r, 2);
        var h = v == 0
            ? new Hall(r, r.R.R(0.44f, 0.5f), r.R.R(0.24f, 0.3f), r.R.R(0.4f, 0.46f), r.R.R(0.46f, 0.54f), r.R.R(0.44f, 0.56f), r.R.R(0.46f, 0.54f))
            : new Hall(r, r.R.R(0.5f, 0.56f), r.R.R(0.4f, 0.48f), r.R.R(0.48f, 0.54f), r.R.R(0.32f, 0.38f), r.R.R(0.44f, 0.56f), 0.5f, 0.6f);
        h.Wall = h.Plaster(r.R.R(1.2f, 1.7f)); h.Floor = h.Boards(r.R.R(0.2f, 0.28f)); h.Ceil = h.Joists(r.R.R(0.8f, 1.1f));
        h.DepthLight = 0.8f; h.Daylit();
        float w = Work.Wide(h), k = h.M / (1 - h.Zn);
        int side = r.R.Chance(0.5f) ? -1 : 1;
        var wood = h.Wood(); var dark = h.Stuff(Ramps.Wood, 0.45f, 0.05f, 1f, (u, vv, f) => { float q = (f == Hall.Face.Back ? u : vv) / 0.18f; return q - MathF.Floor(q) < 0.12f ? -0.5f : 0.7f + 0.25f * h.N.Fbm(u * 3, vv * 3, 2); });
        dark.Side = dark.A;
        if (v == 0)
        {
            h.BackWindow(0.5f, 0.9f, 2.2f, MathF.Min(1f, w * 0.45f), arch: r.R.Chance(0.4f));
            h.Shell(); h.Corners();
            // The doors off it, as many as the seed says, one of them ajar on the dark.
            int doors = r.R.I(2, 5);
            for (int i = 0; i < doors; i++)
            {
                int s = (i & 1) == 0 ? -1 : 1;
                float d = 0.12f + i * 0.7f / doors, a = s < 0 ? Work.A(h, 0.03f) : 1 - Work.A(h, 0.03f);
                h.Box(dark, a, d, 0.07f, 0.95f, 2.05f);
                h.Box(h.Wood(0.25f), a, d, 0.09f, 1.15f, 0.12f, 2.05f);
                h.Goods("o", h.XOf(a) - s * 0.06f * h.M, h.YUp(1f), h.ZOf(d + 0.3f * k), h.XOf(a) - s * 0.06f * h.M, h.YUp(1f), h.ZOf(d + 0.3f * k), 1f, 0.5f, 0f, 1f, 1f);
            }
            h.Box(wood, r.R.R(0.4f, 0.6f), 0.05f, 1.1f, 0.4f, 0.75f);
            // The banister down the near side, its balusters and the newel post.
            float ba = side < 0 ? Work.A(h, 0.25f) : 1 - Work.A(h, 0.25f), d0 = 0.72f, d1 = 1.08f;
            h.Box(wood, ba, (d0 + d1) / 2, 0.09f, (d1 - d0) / k, 0.07f, 0.95f);
            for (float d = d0; d <= d1; d += 0.11f * k) h.Box(wood, ba, d, 0.04f, 0.04f, 0.95f);
            h.Box(wood, ba, d0, 0.16f, 0.16f, 1.15f);
            h.Drum(wood, ba, d0, 0.11f, 0.12f, 1.15f, 0.4f, true);
            h.Notes.Add("doors off the landing"); h.Notes.Add("the stair's head");
        }
        else
        {
            h.SideWindows(-side, 1, 0.3f, 0.3f, 1.4f, 2.8f, 0.9f, arch: true, toward: -0.2f);
            h.Shell(); h.Corners();
            // The stair along one wall, up to the half-landing at the back: each step a block,
            // the string and rail climbing with them, balusters to every other tread.
            int steps = 12;
            var treads = h.Stuff(Ramps.Wood, 0.5f, 0.05f, 1.15f, (u, vv, f) => f == Hall.Face.Floor ? 0.85f + 0.15f * h.N.Fbm(u * 4, vv * 4, 2) : 0.45f);
            treads.Side = treads.A;
            float a = side < 0 ? Work.A(h, 0.65f) : 1 - Work.A(h, 0.65f), rise = 0.19f, tread = 0.27f;
            float land = 0.08f;
            h.Box(treads, a, land, 1.3f, 1.2f, steps * rise);
            for (int i = 1; i <= steps; i++)
            {
                float d = land + (0.6f + (i - 0.5f) * tread) * k, ht = (steps - i) * rise;
                if (ht <= 0) break;
                h.Box(treads, a, d, 1.25f, tread, ht);
            }
            float ra = side < 0 ? a + Work.A(h, 0.62f) : a - Work.A(h, 0.62f);
            for (int i = 1; i <= steps; i += 2)
            {
                float d = land + (0.6f + (i - 0.5f) * tread) * k, ht = (steps - i) * rise;
                h.Box(wood, ra, d, 0.04f, 0.04f, 0.9f, ht);
                h.Box(wood, ra, d, 0.08f, 2 * tread, 0.06f, ht + 0.9f);
            }
            h.Box(wood, ra, land + 0.6f * k + steps * tread * k, 0.15f, 0.15f, 1.15f);
            h.Box(wood, 0.5f, land, w, 0.08f, 0.06f, steps * rise + 0.95f);
            // Doors on the landing's far side, a chest, a lamp.
            float oa = side < 0 ? 0.82f : 0.18f;
            h.Box(dark, oa, 0.03f, 0.95f, 0.07f, 2.05f);
            h.Box(wood, oa, 0.04f, 1.1f, 0.1f, 0.1f, 2.05f);
            h.Chest(wood, 1 - a, 0.5f, 0.9f, 0.5f, 0.55f);
            h.Hanging(0.5f, 0.45f, 2.3f, h.Li.Dark ? 0.7f : 0.35f, 6f);
            h.Notes.Add("the stair");
        }
        h.Air(0.4f);
    }
}

public sealed class PantryArt : RoomArt
{
    // A small cool room of shelves to the ceiling, crocks and jars full on every board, the light from
    // one high slit; a ham and bunches hung from the beam; or the larder's cold slab along the wall,
    // a joint and pies on it, game hung from hooks over it, the meat safe standing in the corner.
    protected override void Compose(Room r)
    {
        int v = Work.Plan(r, 2);
        int side = r.R.Chance(0.5f) ? -1 : 1;
        var h = new Hall(r, r.R.R(0.4f, 0.46f), r.R.R(0.5f, 0.58f), r.R.R(0.5f, 0.56f), r.R.R(0.5f, 0.58f), r.R.R(0.42f, 0.58f), v == 1 ? 0.5f + side * 0.2f : r.R.R(0.42f, 0.58f));
        h.Wall = h.Plaster(0f); h.Floor = h.Flags(r.R.R(0.5f, 0.7f)); h.Ceil = h.Joists(r.R.R(0.7f, 0.9f));
        h.DepthLight = 0.7f; h.Daylit();
        float w = Work.Wide(h), k = h.M / (1 - h.Zn), wall = (h.Yf - h.Yc) / h.M;
        float wa = r.R.R(0.35f, 0.65f);
        h.BackWindow(wa, wall - 0.75f, wall - 0.25f, 0.3f, arch: false);
        h.Shell(); h.Corners();
        var wood = h.Wood(); var stone = h.Stone(0.95f);
        var crocks = h.Shelved(new[] { " ", ".", "o", "ö", "ô", "◘", "U" }, 0.38f, 0.22f, 0.2f, 0.45f);
        var meat = h.Stuff(Ramps.Cloth, 0.3f, 0.4f, 0.85f);
        if (v == 0)
        {
            h.Case(crocks, -1, 0.05f, 1.05f, wall - 0.1f, 0.45f);
            h.Case(crocks, 1, 0.05f, 1.05f, wall - 0.1f, 0.45f);
            h.BackCase(crocks, 0.06f, MathF.Max(0.08f, wa - Work.A(h, 0.35f)), wall - 0.9f, 0.4f);
            h.BackCase(crocks, MathF.Min(0.92f, wa + Work.A(h, 0.35f)), 0.94f, wall - 0.9f, 0.4f);
            h.Barrel(wood, 0.3f, 0.6f, 0.34f, 0.85f);
            Work.Sack(h, Work.Sacking(h), 0.68f, 0.68f, 0.28f, 0.6f);
            // The ham on its hook from the near beam, and a bunch either side.
            float ha = r.R.R(0.4f, 0.6f), hd = 0.88f;
            h.Box(h.Metal(0.2f), ha, hd, 0.025f, 0.025f, 0.3f, wall - 0.3f);
            h.Drum(meat, ha, hd, 0.2f, 0.7f, wall - 1f, 0.45f, true);
            foreach (float e in new[] { -0.55f, 0.6f })
            {
                h.Box(h.Metal(0.2f), ha + e / w, hd, 0.02f, 0.02f, 0.25f, wall - 0.25f);
                h.Drum(h.Stuff(Ramps.Thatch, 0.5f, 0.1f, 0.85f), ha + e / w, hd, 0.12f, 0.4f, wall - 0.65f, 0.45f, true);
            }
            h.Notes.Add("a ham"); h.Notes.Add("shelves of crocks");
        }
        else
        {
            // The slab down one wall on its piers, what is on it; a rail over it with birds hung.
            h.BackCase(crocks, 0.08f, MathF.Max(0.1f, wa - Work.A(h, 0.3f)), 0.75f, 0.3f, 1.35f);
            h.BackCase(crocks, MathF.Min(0.9f, wa + Work.A(h, 0.3f)), 0.92f, 0.75f, 0.3f, 1.35f);
            float la = side < 0 ? Work.A(h, 0.38f) : 1 - Work.A(h, 0.38f), slab = 1.1f, len0 = Work.Deep(h) * 0.85f;
            var cold = h.Stone(1.15f);
            h.Box(cold, la, 0.55f, 0.75f, len0, 0.12f, 0.85f);
            for (float d = 0.2f; d < 1f; d += Work.D(h, 1f)) h.Box(stone, la, d, 0.6f, 0.25f, 0.85f);
            var g = h.C.Sub("larder");
            var pie = h.Stuff(Ramps.Straw, 0.65f, 0.1f, 1f, (u, vv, f) => 0.7f + 0.3f * MathF.Abs(MathF.Sin(u * 20)));
            int item = 0;
            for (float d = 0.25f; d < 0.98f; d += Work.D(h, g.R(0.45f, 0.65f)), item++)
                switch (item % 3)
                {
                    case 0: h.Drum(pie, la, d, 0.2f, 0.12f, 0.97f, 0.2f, true); break;
                    case 1: h.Box(meat, la, d, 0.4f, 0.3f, 0.22f, 0.97f); break;
                    default: h.Drum(h.Stuff(Ramps.Tile, 0.45f, 0.05f, 1f), la, d, 0.15f, 0.25f, 0.97f, 0.3f, true); break;
                }
            float ra = side < 0 ? Work.A(h, 0.25f) : 1 - Work.A(h, 0.25f);
            h.Box(wood, ra, 0.55f, 0.06f, len0, 0.06f, 2.05f);
            var bird = h.Stuff(Ramps.Thatch, 0.45f, 0.12f, 1.15f, (u, vv, f) => 0.45f + 0.6f * h.N.Fbm(u * 10, vv * 10, 2));
            for (float d = 0.2f; d < 0.95f; d += Work.D(h, g.R(0.35f, 0.5f)))
            {
                float len = g.R(0.45f, 0.65f);
                h.Box(h.Metal(0.2f), ra, d, 0.02f, 0.02f, 0.15f, 1.9f);
                h.Drum(bird, ra, d, g.R(0.12f, 0.16f), len, 1.9f - len, 0.45f, true);
            }
            // The meat safe: a cupboard of fine mesh on legs.
            float sa = side < 0 ? 0.8f : 0.2f;
            var mesh = h.Stuff(Ramps.Wood, 0.3f, 0f, 0.9f, (u, vv, f) => f == Hall.Face.Floor ? 0.7f
                : (MathF.Abs(MathF.Sin(u * 60)) < 0.4f || MathF.Abs(MathF.Sin(vv * 60)) < 0.4f) ? -0.5f : 0.75f, new[] { " ", ".", "+", "#" });
            h.Box(mesh, sa, 0.2f, 0.8f, 0.6f, 0.95f, 0.45f);
            foreach (float e in new[] { -0.35f, 0.35f }) h.Box(wood, sa + e / w, 0.2f, 0.06f, 0.55f, 0.45f);
            h.Barrel(wood, sa, 0.7f, 0.32f, 0.8f);
            h.Notes.Add("game hung over the cold slab");
        }
        h.Air(0.4f);
    }
}

public sealed class StoreArt : RoomArt
{
    // A dark store: an aisle between stacks of crates, sacks and barrels to the door at the end, a
    // lamp over it; or a granary's bins of grain under a ladder to the loft; or racks to the ceiling
    // down both walls, bolts and bales on every shelf.
    protected override void Compose(Room r)
    {
        int v = Work.Plan(r, 3);
        var h = new Hall(r, r.R.R(0.42f, 0.48f), v == 0 ? r.R.R(0.28f, 0.34f) : r.R.R(0.42f, 0.5f), r.R.R(0.48f, 0.56f), r.R.R(0.42f, 0.5f), r.R.R(0.42f, 0.58f), r.R.R(0.42f, 0.58f));
        h.Wall = h.Planks(r.R.R(0.2f, 0.3f), upright: v != 1); h.Floor = h.Boards(r.R.R(0.3f, 0.4f)); h.Ceil = h.Joists(r.R.R(1f, 1.4f));
        h.DepthLight = 0.6f; h.Amb *= 0.75f; h.Daylit();
        float w = Work.Wide(h), k = h.M / (1 - h.Zn), wall = (h.Yf - h.Yc) / h.M;
        var g = h.C.Sub("stock");
        if (v == 0) h.BackOpening(0.5f, 1.1f, 2.1f, HallOpen.Outside, arch: false);
        else if (v == 1) h.SideWindows(r.R.Chance(0.5f) ? -1 : 1, 1, 0.3f, 0.3f, 1.6f, 2.3f, 0.6f, arch: false, toward: -0.2f);
        else h.BackWindow(0.5f, 1.4f, 2.5f, 0.7f, arch: false);
        h.Shell(); h.Corners();
        var wood = h.Wood(); var crate = Work.Crating(h); var sack = Work.Sacking(h);
        switch (v)
        {
            case 0:
            {
                h.Hanging(0.5f, 0.12f, 2.4f, h.Li.Dark ? 0.8f : 0.5f, 6f);
                for (int i = 8; i >= 0; i--)
                {
                    float d = 0.06f + i * 0.12f, a = (i & 1) == 0 ? g.R(0.06f, 0.16f) : g.R(0.84f, 0.94f);
                    switch (g.I(0, 3))
                    {
                        case 0: for (int j = 0; j < g.I(1, 4); j++) h.Box(crate, a, d, 0.65f, 0.6f, 0.55f, j * 0.56f); break;
                        case 1: Work.Sack(h, sack, a, d, 0.3f, 0.65f); if (g.Chance(0.6f)) Work.Sack(h, sack, a, d, 0.27f, 0.55f, 0.66f); break;
                        default: h.Barrel(wood, a, d, 0.36f, 0.95f); break;
                    }
                }
                h.Notes.Add("an aisle between the stacks");
                break;
            }
            case 1:
            {
                // Bins down both walls, boarded fronts and grain heaped behind; a ladder to the loft hatch.
                var grain = h.Stuff(Ramps.Sand, 0.85f, 0.05f, 1.2f, (u, vv, f) => 0.6f + 0.4f * h.N.Fbm(u * 8, vv * 8, 2));
                foreach (int s in new[] { -1, 1 })
                    for (int i = 0; i < 3; i++)
                    {
                        float d = 0.12f + i * 0.28f, a = s < 0 ? Work.A(h, 0.75f) : 1 - Work.A(h, 0.75f);
                        h.Box(grain, a, d, 1.4f, 1f, 0.75f);
                        h.Drum(grain, a, d, 0.65f, g.R(0.45f, 0.75f), 0.75f, 0.9f, true);
                        h.Box(wood, a, d + 0.55f * k, 1.5f, 0.06f, 0.8f);
                        h.Box(wood, s < 0 ? Work.A(h, 1.5f) : 1 - Work.A(h, 1.5f), d, 0.06f, 1.1f, 0.8f);
                    }
                float la = 0.5f + r.R.R(-0.08f, 0.08f), ld = r.R.R(0.35f, 0.5f);
                foreach (float e in new[] { -0.22f, 0.22f }) h.Box(wood, la + e / w, ld, 0.06f, 0.06f, wall);
                for (float y = 0.3f; y < wall; y += 0.3f) h.Box(wood, la, ld, 0.44f, 0.04f, 0.04f, y);
                h.Box(sack, 0.5f, 0.92f, 0.7f, 0.35f, 0.08f);
                h.Goods("/", h.XOf(0.45f), h.Yf, h.ZOf(0.9f), h.XOf(0.45f), h.Yf, h.ZOf(0.9f), 1f, 0.4f, 0f, 1f, 1f);
                h.Notes.Add("bins of grain");
                break;
            }
            default:
            {
                // Racks floor to ceiling down both walls; bolts, bales and pots on them; a ladder leant.
                var bolts = h.Shelved(new[] { " ", ".", "=", "≡", "▬", "█" }, 0.5f, 0.32f, 0.15f, 0.3f, 0.15f);
                h.Case(bolts, -1, 0.05f, 0.95f, wall - 0.1f, 0.7f);
                h.Case(bolts, 1, 0.05f, 0.95f, wall - 0.1f, 0.7f);
                float la = r.R.Chance(0.5f) ? Work.A(h, 0.9f) : 1 - Work.A(h, 0.9f), ld = r.R.R(0.4f, 0.6f);
                foreach (float e in new[] { -0.2f, 0.2f }) h.Box(wood, la + e / w, ld, 0.05f, 0.05f, wall - 0.3f);
                for (float y = 0.3f; y < wall - 0.3f; y += 0.3f) h.Box(wood, la, ld, 0.4f, 0.04f, 0.04f, y);
                for (int i = 0; i < 3; i++) h.Box(crate, 0.5f + (i - 1) * Work.A(h, 0.7f), 0.15f, 0.65f, 0.6f, 0.55f);
                h.Hanging(0.5f, 0.55f, wall - 0.6f, h.Li.Dark ? 0.7f : 0.35f, 6f);
                h.Notes.Add("racks to the ceiling");
                break;
            }
        }
        h.Air(0.4f);
    }
}

public sealed class PressArt : RoomArt
{
    // The press is the room: the great screw press in its frame of posts and beam, the bar through its
    // screw, the bed and the cheese of pulp under it; or the beam press, one long timber running the
    // room's length from the wall to the stone that weighs it down near the eye. Barrels down the wall.
    protected override void Compose(Room r)
    {
        int v = Work.Plan(r, 2);
        var h = new Hall(r, r.R.R(0.42f, 0.48f), r.R.R(0.42f, 0.5f), r.R.R(0.5f, 0.56f), r.R.R(0.42f, 0.48f), r.R.R(0.42f, 0.58f), r.R.R(0.42f, 0.58f));
        h.Wall = h.Ashlar(r.R.R(0.4f, 0.5f), r.R.R(0.8f, 1.1f)); h.Floor = h.Flags(r.R.R(0.8f, 1.1f)); h.Ceil = h.Joists(r.R.R(1.1f, 1.4f));
        h.DepthLight = 0.75f; h.Daylit();
        float w = Work.Wide(h), k = h.M / (1 - h.Zn), wall = (h.Yf - h.Yc) / h.M;
        int side = r.R.Chance(0.5f) ? -1 : 1;
        if (v == 0) h.BackWindow(0.5f, 1.2f, 2.8f, MathF.Min(1.8f, w * 0.35f), arch: r.R.Chance(0.5f));
        else h.SideWindows(-side, 2, 0.2f, 0.6f, 1.2f, 2.5f, 0.9f, arch: false, toward: -0.3f);
        h.Shell(); h.Corners();
        var wood = h.Wood(0.4f); var stone = h.Stone(0.85f);
        var pulp = h.Stuff(Ramps.Mud, 0.45f, 0.35f, 0.9f, (u, vv, f) => 0.55f + 0.45f * h.N.Fbm(u * 6, vv * 6, 2));
        for (int i = 0; i < 3; i++) h.Barrel(wood, side < 0 ? 1 - Work.A(h, 0.5f) : Work.A(h, 0.5f), 0.2f + i * 0.22f, 0.4f, 1f);
        if (v == 0)
        {
            float pa = 0.5f + side * 0.05f, pd = r.R.R(0.48f, 0.58f), pw = 2.4f, top = MathF.Min(wall - 0.2f, 3f);
            h.Box(stone, pa, pd, pw + 0.4f, 1.9f, 0.35f);                       // the bed, its lip
            h.Box(pulp, pa, pd, 1.4f, 1.2f, 0.5f, 0.35f);                       // the cheese of pulp
            h.Box(wood, pa, pd, 1.55f, 1.35f, 0.18f, 0.85f);                    // the follower
            foreach (float e in new[] { -1f, 1f }) h.Box(wood, pa + e * (pw / 2) / w, pd, 0.32f, 0.36f, top);
            h.Box(wood, pa, pd, pw + 0.7f, 0.42f, 0.4f, top - 0.6f);           // the beam
            h.Drum(wood, pa, pd, 0.13f, top - 1.65f, 1.03f, 0, false);         // the screw
            h.Box(wood, pa + 0.4f / w, pd, 1.9f, 0.09f, 0.09f, 1.45f);         // its bar
            h.Goods("~", h.XOf(pa) - 0.7f * h.M, h.YUp(0.36f), h.ZOf(pd + 0.85f * k), h.XOf(pa) + 0.7f * h.M, h.YUp(0.36f), h.ZOf(pd + 0.85f * k), 0.25f, 0.35f, 0.3f, 0.8f, 0.8f);
            h.Drum(wood, pa, MathF.Min(1.05f, pd + 1.3f * k), 0.35f, 0.45f, 0, 0, true);   // the tub the juice runs to
            h.Notes.Add("the screw press");
        }
        else
        {
            // The beam: from its socket in the back wall the length of the room, the bed under its
            // first third, the screw and stone at its far end near the eye.
            float ba = side < 0 ? r.R.R(0.6f, 0.68f) : r.R.R(0.32f, 0.4f), y = 1.05f;
            h.BoxU(h.Wood(0.55f), h.XOf(ba) - 0.25f * h.M, h.XOf(ba) + 0.25f * h.M, h.YUp(y + 0.45f), h.YUp(y), h.ZOf(0.92f), h.ZOf(0f));
            foreach (float d in new[] { 0.06f, 0.3f })
                foreach (float e in new[] { -0.45f, 0.45f }) h.Box(wood, ba + e / w, d, 0.25f, 0.25f, wall);
            h.Box(stone, ba, 0.42f, 2f, 1.6f, 0.4f);
            h.Box(pulp, ba, 0.42f, 1.3f, 1.1f, 0.55f, 0.4f);
            h.Box(wood, ba, 0.42f, 1.4f, 1.2f, 0.15f, 0.95f);
            h.Drum(wood, ba, 0.88f, 0.1f, y - 0.6f, 0.6f, 0, false);
            h.Drum(h.Stone(1f), ba, 0.88f, 0.6f, 0.6f, 0, 0.1f, true);
            h.Notes.Add("the beam press");
        }
        h.Air(0.4f);
    }
}
