#nullable disable
namespace Cathedral.Game.AreaArt;

// The shops of a city, and the countinghouse. Each is the trade's own room: the thing a customer
// would name it by stands where the eye finds it first (the barber's chair, the butcher's carcasses on
// their rail, the chandler's racks of hanging candles, the potter's wheel and pots…), drawn large, and
// the room around it is laid out on one of three plans, so that eight shops are not one shop with
// eight shelves of goods.

/// <summary>
/// A shop seen from inside, on one of three plans drawn by the seed (or dealt among the shops of one
/// kind in a place): the counter <see cref="ShopPlan.Across"/> the foreground, the customer's view over
/// it into the trade; the counter <see cref="ShopPlan.Along"/> a side wall, the floor open; or no counter
/// at all, the trade's own thing <see cref="ShopPlan.Open"/> on the floor near the eye. The room's
/// width, depth and where the eye stands vary with it. The window on the street is in the left wall
/// (the picture's mirror puts it on the right for half the seeds), or for some in the back wall.
/// </summary>
public abstract class ShopArt : RoomArt
{
    protected virtual ShopPlan[] Plans => new[] { ShopPlan.Across, ShopPlan.Along, ShopPlan.Open };
    protected virtual Func<Hall, Hall.Surf> Wall => h => h.Planks(0.28f);
    protected virtual Func<Hall, Hall.Surf> Floor => h => h.Boards(0.28f);
    /// <summary>Whether the back wall is the trade's (a hearth, a kiln, a mirror) and must keep no window.</summary>
    protected virtual bool BackTaken => false;

    /// <summary>The trade: everything a customer would name the shop by, laid out for the plan.</summary>
    protected abstract void Trade(Hall h, Shop s);

    /// <summary>What the trade opens in the walls before they are painted: a kiln's mouth, a mirror.</summary>
    protected virtual void Walls(Hall h, Shop s) { }

    protected sealed override void Compose(Room r)
    {
        var plans = Plans;
        var plan = plans[r.C.Around.Deal(plans.Length, r.R.I(0, plans.Length))];
        // A shop is a small room: a high eye over a short floor, so its things are seen large.
        var h = new Hall(r, r.R.R(0.38f, 0.45f), plan == ShopPlan.Open ? r.R.R(0.32f, 0.38f) : r.R.R(0.36f, 0.44f),
            r.R.R(0.46f, 0.54f), r.R.R(0.44f, 0.52f), r.R.R(0.38f, 0.62f), 0.5f, 0f);
        h.Wall = Wall(h); h.Floor = Floor(h); h.Ceil = h.Joists(r.R.R(0.8f, 1.1f));
        h.DepthLight = 0.8f;
        var s = new Shop { Plan = plan, R = h.C.Sub("shop goods") };
        switch (plan)
        {
            case ShopPlan.Across:
                // The counter across the foreground, cut by the frame: the customer's side of it, the
                // trade just behind.
                s.Counter = r.R.R(1.18f, 1.28f); s.CounterA = 0.5f + r.R.R(-0.08f, 0.08f);
                s.A = r.R.R(0.38f, 0.62f); s.D = r.R.R(0.58f, 0.7f);
                break;
            case ShopPlan.Along:
                // The counter down the right wall, the floor open before the trade's thing.
                s.Side = 1; s.SideD = r.R.R(0.45f, 0.6f);
                s.A = r.R.R(0.3f, 0.42f); s.D = r.R.R(0.55f, 0.72f);
                break;
            default:
                s.A = r.R.R(0.4f, 0.6f); s.D = r.R.R(0.78f, 0.9f);
                break;
        }
        // The window on the street, its light falling across the floor; for some the window is behind,
        // on a yard, and the street door stands in the side wall.
        if (!BackTaken && r.R.Chance(0.3f))
        {
            s.BackWindow = r.R.R(0.3f, 0.7f);
            var w = h.BackWindow(s.BackWindow, 0.9f, 2.4f, 1.6f, arch: false, bars: true);
            w.Mullions = 2;
            h.SideOpening(-1, r.R.R(0.45f, 0.65f), 1.1f, 2.1f, HallOpen.Dark, arch: false);
        }
        else
        {
            var win = h.SideOpening(-1, r.R.R(0.35f, 0.6f), r.R.R(1.4f, 2f), 1.4f, HallOpen.Glass, false, 0.9f);
            win.Mullions = 2; h.LightThrough(win, -0.2f);
        }
        Walls(h, s);
        h.Shell(); h.Corners();
        var wood = h.Wood();
        if (s.Across)
        {
            float w = (h.Xr - h.Xl) / h.M * r.R.R(0.7f, 0.86f);
            h.Box(wood, s.CounterA, s.Counter, w, 0.7f, 0.95f);
            h.Box(wood, s.CounterA, s.Counter, w + 0.1f, 0.8f, 0.07f, 0.95f);
        }
        else if (s.Side > 0)
        {
            float l = r.R.R(2f, 2.8f), d = s.SideD;
            h.BoxU(wood, h.Xr - 0.75f * h.M, h.Xr - 0.15f * h.M, h.YUp(0.95f), h.Yf, h.ZOf(d) - l * h.M / 2, h.ZOf(d) + l * h.M / 2);
            h.BoxU(wood, h.Xr - 0.82f * h.M, h.Xr - 0.1f * h.M, h.YUp(1.02f), h.YUp(0.95f), h.ZOf(d) - l * h.M / 2 - 0.05f * h.M, h.ZOf(d) + l * h.M / 2 + 0.05f * h.M);
        }
        if (r.R.Chance(0.65f)) h.Hanging(r.R.R(0.4f, 0.6f), r.R.R(0.3f, 0.5f), 2.3f, 0.55f, 6f);
        Trade(h, s);
        h.Air();
    }

    // ── What the trades share ──

    /// <summary>A pot thrown on the wheel: a swelling body and a neck, standing at (a, d).</summary>
    protected static void Pot(Hall h, Hall.Surf s, float a, float d, float rad, float ht, float y0 = 0f, bool neck = true)
    {
        h.Drum(s, a, d, rad, ht, y0, 0.35f, !neck);
        if (neck) h.Drum(s, a, d, rad * 0.55f, ht * 0.16f, y0 + ht, 0, true);
    }

    /// <summary>A carcass hung by the heels at (a, d) from a hook <paramref name="top"/> metres up: the hind legs
    /// splayed to the hook, the haunches broad, the body narrowing to the shoulder and the neck.</summary>
    protected static void Carcass(Hall h, Hall.Surf meat, Hall.Surf fat, float a, float d, float top, float len, float rad)
    {
        float w = (h.Xr - h.Xl) / h.M;
        h.Drum(h.Metal(0.2f), a, d, 0.015f, 0.14f, top - 0.14f, 0, false);   // the hook
        foreach (float k in new[] { -0.55f, 0.55f })
            h.Drum(fat, a + k * rad / w, d, rad * 0.24f, 0.32f, top - 0.38f, 0, false);   // the hocks
        float y = top - 0.3f;
        (float r, float l)[] parts = { (1f, 0.3f), (0.86f, 0.3f), (0.7f, 0.22f), (0.42f, 0.18f) };
        foreach (var (pr, pl) in parts)
        {
            float l = pl * len;
            h.Drum(meat, a, d, rad * pr, l, y - l, 0.25f, false);
            y -= l;
        }
    }

    /// <summary>A rail across the room at depth d, from a0 to a1, hm metres up.</summary>
    protected static void Rail(Hall h, float a0, float a1, float d, float hm)
    {
        var iron = h.Metal(0.2f);
        h.BoxU(iron, h.XOf(a0), h.XOf(a1), h.YUp(hm + 0.04f), h.YUp(hm - 0.04f), h.ZOf(d) - 0.04f * h.M, h.ZOf(d) + 0.04f * h.M);
    }

    /// <summary>Clay, wax, leather: a material of a tint, with a grain of its own.</summary>
    protected static Hall.Surf Grain(Hall h, string[] ramp, float ty, float tp, float albedo, float rough = 3f)
        => h.Stuff(ramp, ty, tp, albedo, (u, v, f) => 0.7f + 0.3f * h.N.Fbm(u * rough + 7, v * rough, 2));
}

public enum ShopPlan { Across, Along, Open }

/// <summary>Where a shop's plan left room for the trade.</summary>
public sealed class Shop
{
    public ShopPlan Plan;
    /// <summary>Where the trade's own thing stands: a fraction across and a depth.</summary>
    public float A, D;
    /// <summary>The counter across the foreground (its depth and its middle), with <see cref="ShopPlan.Across"/>.</summary>
    public float Counter, CounterA = 0.5f;
    /// <summary>The wall the counter runs along (+1 right), with <see cref="ShopPlan.Along"/>; 0 otherwise.</summary>
    public int Side; public float SideD;
    /// <summary>Where the window in the back wall is, or 0 when the window is on the street side.</summary>
    public float BackWindow;
    /// <summary>Where the trade's own thing in the back wall stands (a kiln's mouth), a fraction across.</summary>
    public float Back;
    /// <summary>The trade's own stream, so that its goods do not move the room's layout.</summary>
    public Rng R;
    public bool Across => Plan == ShopPlan.Across;
    public bool Open => Plan == ShopPlan.Open;
    /// <summary>Whether the back wall is free for shelving (no window in it).</summary>
    public bool BackFree => BackWindow == 0;
    /// <summary>The fraction of the back wall left either side of a back window.</summary>
    public (float a0, float a1) BackRun(float a0, float a1)
    {
        if (BackFree) return (a0, a1);
        return BackWindow > 0.5f ? (a0, MathF.Min(a1, BackWindow - 0.22f)) : (MathF.Max(a0, BackWindow + 0.22f), a1);
    }
}

public sealed class BarbershopArt : ShopArt
{
    protected override Func<Hall, Hall.Surf> Floor => h => h.Tiles(0.9f);
    protected override bool BackTaken => true;

    protected override ShopPlan[] Plans => new[] { ShopPlan.Across, ShopPlan.Open };

    // The barber's chair seen side on, turned to the mirror in the right wall: high-backed leather on a
    // turned base, its arms and its footrest; bottles on the shelf under the mirror, the basin on its
    // stand behind the chair, towels on a line, hair swept to its foot.
    protected override void Walls(Hall h, Shop s)
    {
        var m = h.SideOpening(1, s.D - 0.02f, 1.3f, 1.15f, HallOpen.Glass, arch: s.R.Chance(0.5f), sill: 1f);   // the mirror
        m.Mullions = 0; m.Transom = false;
    }

    protected override void Trade(Hall h, Shop s)
    {
        var wood = h.Wood(); var leather = Grain(h, Ramps.Cloth, 0.3f, 0.3f, 0.9f, 5f);
        float w = (h.Xr - h.Xl) / h.M, k = h.M / (1 - h.Zn);
        float d = s.D, a = 1 - 1.45f / w;
        // The shelf under the mirror, its bottles.
        h.BoxU(wood, h.Xr - 0.25f * h.M, h.Xr, h.YUp(1f), h.YUp(0.95f), h.ZOf(d + 0.12f), h.ZOf(d - 0.15f));
        h.WallGoods(1, d - 0.12f, d + 0.1f, 1.08f, "ıi¡!", 0.12f, 0.5f, 0.1f, 0.12f);
        // Drawn a little larger than life: it is the one thing the shop is named by.
        const float c = 1.4f;
        h.Drum(wood, a, d, 0.28f * c, 0.32f * c);                       // the base
        h.Drum(wood, a, d, 0.09f * c, 0.22f * c, 0.32f * c, 0, false);
        h.Box(leather, a, d, 0.6f * c, 0.58f * c, 0.14f * c, 0.52f * c);          // the seat
        h.Box(leather, a - 0.3f * c / w, d, 0.13f * c, 0.6f * c, 0.9f * c, 0.62f * c);     // the back
        h.Box(leather, a - 0.3f * c / w, d, 0.15f * c, 0.34f * c, 0.24f * c, 1.52f * c);   // the headrest
        foreach (float e in new[] { -0.27f * c, 0.27f * c })
            h.Box(wood, a, d + e * k, 0.55f * c, 0.07f * c, 0.07f * c, 0.86f * c);         // the arms
        h.Box(wood, a + 0.42f * c / w, d, 0.1f * c, 0.12f * c, 0.3f * c, 0.2f * c);       // the footrest's post
        h.Box(wood, a + 0.52f * c / w, d, 0.22f * c, 0.42f * c, 0.05f * c, 0.18f * c);    // the footrest
        h.Sheet(h.Cloth(0.05f, 0f), a - 0.05f * c / w, d + 0.29f * c * k, 0.5f * c, 0.6f * c, 0.9f * c);   // a cloth over the arm
        // The basin on its stand behind the chair, a jug beside it.
        float ba = a - 0.95f / w, bd = d - 0.08f;
        h.Drum(wood, ba, bd, 0.05f, 0.85f);
        h.Drum(h.Metal(0.45f), ba, bd, 0.3f, 0.12f, 0.85f, 0.15f, true);
        Pot(h, h.Metal(0.4f), ba + 0.12f / w, bd - 0.03f, 0.1f, 0.24f, 0.97f);
        // Towels on a line along the back wall, hair swept to the foot of the chair.
        h.BackGoods(0.15f, 0.55f, 1.7f, "≈~", 0.25f, 0.1f, 0f);
        h.Goods(",'`", h.XOf(a - 0.1f), h.Yf, h.ZOf(d + 0.06f), h.XOf(a + 0.1f), h.Yf, h.ZOf(d + 0.16f), 0.1f, 0.2f, 0f, 0.7f, 0.6f);
        if (s.Across)
        {
            h.Drum(h.Metal(0.45f), s.CounterA - 0.15f, s.Counter - 0.03f, 0.22f, 0.1f, 1.02f, 0.15f, true);
            h.Box(h.Cloth(0.05f, 0f), s.CounterA + 0.12f, s.Counter - 0.03f, 0.5f, 0.3f, 0.08f, 1.02f);
        }
        h.Notes.Add("the barber's chair");
    }
}

public sealed class ButcheryArt : ShopArt
{
    protected override Func<Hall, Hall.Surf> Floor => h => h.Flags(0.8f);
    protected override Func<Hall, Hall.Surf> Wall => h => h.Plaster(0f);

    // The carcasses hung by the heels from a rail, sides of meat with their ribs, and the block with its
    // cleaver. On the open plan the rail runs across the foreground and the carcasses hang in front of
    // the eye, dark, the room behind them.
    protected override void Trade(Hall h, Shop s)
    {
        var meat = h.Stuff(Ramps.Cloth, 0.08f, 0.6f, 0.95f, (u, v, f) => MathF.Abs(MathF.Sin(v * 14f + h.N.Fbm(u * 2, v, 2) * 2)) < 0.3f ? 1.1f : 0.55f);
        var fat = h.Stuff(Ramps.Plaster, 0.12f, 0.2f, 0.9f);
        float rd = s.Open ? s.R.R(0.92f, 1.02f) : s.Across ? s.R.R(0.35f, 0.5f) : s.R.R(0.25f, 0.4f);
        float a0 = s.Side > 0 ? 0.08f : 0.12f, a1 = s.Side > 0 ? 0.68f : 0.88f;
        Rail(h, a0, a1, rd, 2.35f);
        int n = s.Open ? s.R.I(3, 5) : s.R.I(4, 7);
        for (int i = 0; i < n; i++)
        {
            float a = a0 + (a1 - a0) * (i + 0.5f + s.R.R(-0.2f, 0.2f)) / n;
            if (s.R.Chance(0.15f)) continue;   // a hook empty
            float len = s.R.R(0.9f, 1.35f), rad = s.R.R(0.18f, 0.26f);
            Carcass(h, meat, fat, a, rd, 2.3f, len, rad);
        }
        // The block, scored and hollowed, a cleaver bitten into it.
        float ba = s.Open ? s.R.R(0.25f, 0.4f) : s.A, bd = s.Open ? 0.55f : s.D + 0.15f;
        var block = h.Stuff(Ramps.Wood, 0.35f, 0.1f, 0.85f, (u, v, f) => f == Hall.Face.Floor ? 0.55f + 0.45f * h.N.Fbm(u * 9, v * 9, 2) : 0.6f + 0.4f * MathF.Abs(MathF.Sin(v * 25)));
        h.Drum(block, ba, bd, 0.42f, 0.82f);
        h.Box(h.Metal(0.35f), ba + 0.04f, bd, 0.32f, 0.03f, 0.2f, 0.82f);
        h.Box(h.Wood(), ba + 0.04f, bd, 0.05f, 0.05f, 0.18f, 1.02f);
        // A trestle of joints, and sawdust on the flags.
        float ta = s.Side > 0 ? 0.3f : 0.72f;
        h.Table(h.Wood(), ta, s.Across ? 0.2f : 0.3f, 1.5f, 0.7f, 0.85f);
        for (int i = 0; i < 4; i++)
            h.Drum(meat, ta - 0.08f + i * 0.05f, s.Across ? 0.2f : 0.3f, 0.09f, 0.12f, 0.85f, 0.4f, true);
        h.Goods("·,.", h.XOf(0.15f), h.Yf, h.ZOf(0.95f), h.XOf(0.75f), h.Yf, h.ZOf(0.45f), 0.25f, 0.3f, 0f, 0.6f, 0.5f);
        h.Notes.Add(s.Open ? "carcasses hung before the eye" : "carcasses on the rail");
    }
}

public sealed class ChandleryArt : ShopArt
{
    protected override Func<Hall, Hall.Surf> Wall => h => h.Plaster(1.5f);

    // Rods of candles hung by their wicks in pairs, rank behind rank, the tallow kettle on its fire, and
    // candles burning on the counter: the one shop that is lit by its own goods.
    protected override void Trade(Hall h, Shop s)
    {
        var wax = h.Stuff(Ramps.Plaster, 0.25f, 0f, 0.95f);
        int ranks = s.Open ? 3 : s.R.I(2, 4);
        float near = s.Open ? 0.98f : s.Across ? 0.75f : 0.65f;
        for (int k = 0; k < ranks; k++)
        {
            float d = 0.15f + (near - 0.15f) * (ranks == 1 ? 1 : k / (float)(ranks - 1));
            float a0 = s.Side > 0 ? 0.08f : 0.1f, a1 = s.Side > 0 ? 0.66f : 0.9f;
            Rail(h, a0, a1, d, 2.3f);
            int n = (int)((a1 - a0) * (h.Xr - h.Xl) / h.M / 0.16f);
            float len = s.R.R(0.3f, 0.45f);
            for (int i = 0; i < n; i++)
            {
                if (s.R.Chance(0.12f)) continue;
                float a = a0 + (a1 - a0) * (i + 0.5f) / n;
                float l = len * s.R.R(0.85f, 1.05f);
                foreach (float e in new[] { -0.025f, 0.025f })
                    h.Box(wax, a, d + e * h.M / (1 - h.Zn) * 4f, 0.035f, 0.035f, l, 2.26f - l);
            }
        }
        // The tallow kettle over its fire on the floor.
        float ka = s.Side > 0 ? 0.25f : s.R.Chance(0.5f) ? 0.22f : 0.78f, kd = s.Open ? 0.55f : 0.3f;
        h.Fire(h.XOf(ka), h.Yf, h.ZOf(kd), 0.6f, 0.4f, 0.8f, 7f);
        h.Drum(h.Metal(0.35f), ka, kd, 0.45f, 0.5f, 0.35f, 0.25f, true);
        foreach (float k in new[] { -1f, 1f })
            h.Box(h.Metal(0.2f), ka + k * 0.4f / ((h.Xr - h.Xl) / h.M), kd, 0.05f, 0.05f, 0.4f);
        // Candles burning where they are sold.
        if (s.Across)
            for (int i = 0; i < 5; i++) h.Candle(h.XOf(0.3f + i * 0.1f), h.YUp(1.02f), h.ZOf(s.Counter - 0.08f), 0.35f, 3f);
        else if (s.Side > 0)
            for (int i = 0; i < 4; i++) h.Candle(h.Xr - 0.45f * h.M, h.YUp(1.02f), h.ZOf(s.SideD - 0.15f + i * 0.1f), 0.35f, 3f);
        else
            for (int i = 0; i < 3; i++) h.Candle(h.XOf(0.4f + i * 0.08f), h.YUp(0f), h.ZOf(0.98f), 0.4f, 3f);
        var (b0, b1) = s.BackRun(0.1f, 0.9f);
        h.BackCase(h.Shelved(new[] { " ", ".", "|", "║", "▌" }, 0.35f, 0.06f, 0.15f, 0.45f), b0, b1, 1.8f, 0.3f);
        h.Notes.Add("racks of candles");
    }
}

public sealed class CobbleryArt : ShopArt
{
    // The cobbler's low bench and its last on an iron post, boots in pairs along the wall and on the
    // shelves, hides hung to cure, lasts on a rack.
    protected override void Trade(Hall h, Shop s)
    {
        var wood = h.Wood(); var iron = h.Metal(0.25f);
        var leather = Grain(h, Ramps.Cloth, 0.3f, 0.25f, 0.6f, 6f);
        // The bench: a long low seat with a tray of tools at one end.
        float a = s.A, d = s.D, w = (h.Xr - h.Xl) / h.M;
        h.Box(wood, a, d, 1.5f, 0.45f, 0.08f, 0.42f);
        foreach (float k in new[] { -1f, 1f }) h.Box(wood, a + k * 0.6f / w, d, 0.08f, 0.4f, 0.42f);
        h.Box(wood, a + 0.55f / w, d, 0.45f, 0.42f, 0.1f, 0.5f);
        h.Goods("┐┘¬", h.XOf(a + 0.45f / w), h.YUp(0.62f), h.ZOf(d), h.XOf(a + 0.65f / w), h.YUp(0.62f), h.ZOf(d), 0.08f, 0.4f, 0f, 1f, 1f);
        // The last on its post, a boot on it.
        float la = a - 0.95f / w;
        h.Drum(iron, la, d, 0.04f, 0.72f);
        h.Drum(iron, la, d, 0.2f, 0.04f);
        h.Box(leather, la, d, 0.12f, 0.3f, 0.09f, 0.72f);
        h.Box(leather, la, d - 0.1f * h.M / (1 - h.Zn), 0.12f, 0.12f, 0.3f, 0.72f);
        // Boots in pairs along the free wall's foot, toes out, and on the shelves.
        var (b0, b1) = s.BackRun(0.08f, 0.92f);
        int bs = s.Side > 0 ? -1 : 1;
        float bx = bs < 0 ? h.Xl + 0.08f * h.M : h.Xr - 0.08f * h.M;
        for (float m = 0.6f; ; m += s.R.R(0.42f, 0.55f))
        {
            float z = 1 - m * h.M;
            if (z < h.Zn * 0.8f) break;
            if (s.R.Chance(0.15f)) continue;
            float tall = s.R.R(0.12f, 0.5f);
            foreach (float e in new[] { -0.08f, 0.08f })
            {
                float zz = z + e * h.M;
                h.BoxU(leather, MathF.Min(bx, bx - bs * 0.3f * h.M), MathF.Max(bx, bx - bs * 0.3f * h.M), h.YUp(0.1f), h.Yf, zz - 0.055f * h.M, zz + 0.055f * h.M);
                h.BoxU(leather, MathF.Min(bx, bx - bs * 0.12f * h.M), MathF.Max(bx, bx - bs * 0.12f * h.M), h.YUp(0.1f + tall), h.YUp(0.1f), zz - 0.055f * h.M, zz + 0.055f * h.M);
            }
        }
        h.BackCase(h.Shelved(new[] { " ", ".", "J", "L", "⌐", "¬", "▄" }, 0.45f, 0.14f, 0.2f, 0.3f, 0.15f), b0, b1, 2.1f, 0.3f, 0.75f);
        // Hides hung on the free wall to cure, lasts on a rack.
        int side = bs;
        float hx = side < 0 ? h.Xl + 0.06f * h.M : h.Xr - 0.06f * h.M;
        for (int i = 0; i < 2; i++)
        {
            float z = h.ZOf(0.2f + i * 0.22f);
            h.BoxU(leather, hx - 0.03f * h.M, hx + 0.03f * h.M, h.YUp(2.2f), h.YUp(1.1f + 0.2f * i), z - 0.45f * h.M, z + 0.45f * h.M);
        }
        h.WallGoods(side, 0.65f, 0.85f, 1.6f, "JL", 0.15f, 0.35f, 0f);
        if (s.Across)
            foreach (float e in new[] { -0.09f, 0.09f })
            {
                h.Box(leather, s.CounterA + 0.1f + e / w, s.Counter - 0.02f, 0.11f, 0.3f, 0.1f, 1.02f);
                h.Box(leather, s.CounterA + 0.1f + e / w, s.Counter - 0.02f - 0.1f * h.M / (1 - h.Zn), 0.11f, 0.11f, 0.35f, 1.12f);
            }
        h.Notes.Add("the cobbler's bench");
    }
}

public sealed class TailoryArt : ShopArt
{
    // Bolts of cloth shelved on the back wall, the cutting table with a length laid out and the shears
    // on it, two dummies dressed, and garments hung side by side from a rail.
    protected override void Trade(Hall h, Shop s)
    {
        var (b0, b1) = s.BackRun(0.08f, 0.92f);
        h.BackCase(h.Flat(h.Stuff(Ramps.Cloth, 0.3f, 0.35f, 0.85f, (u, v, f) =>
        {
            float k = v / 0.3f, fk = k - MathF.Floor(k);
            return fk < 0.18f ? -0.5f : 0.45f + 0.55f * h.N.H((int)MathF.Floor(u / 0.3f), (int)k);
        }, Ramps.Wood)), b0, b1, 2.2f, 0.45f);
        float w = (h.Xr - h.Xl) / h.M;
        // The cutting table, a length of cloth over it hanging to the floor at one end.
        var wood = h.Wood();
        float ta = s.A, td = s.D;
        h.Table(wood, ta, td, 2.2f, 1f, 0.9f);
        var length = h.Stuff(Ramps.Cloth, 0.1f, 0.5f, 0.9f, (u, v, f) => 0.55f + 0.45f * MathF.Abs(MathF.Sin(u * 11 + v * 3)));
        h.Box(length, ta - 0.15f / w, td, 1.5f, 0.85f, 0.02f, 0.9f);
        h.Box(length, ta - 0.9f / w, td, 0.04f, 0.85f, 0.8f, 0.12f);
        h.Goods("×", h.XOf(ta + 0.35f / w), h.YUp(0.95f), h.ZOf(td), h.XOf(ta + 0.35f / w), h.YUp(0.95f), h.ZOf(td), 1f, 0.5f, 0f, 1f, 1f);
        // Two dummies, dressed.
        var cloth = h.Cloth(0.15f, 0.55f);
        for (int i = 0; i < 2; i++)
        {
            float da = s.Side > 0 ? 0.15f + i * 0.17f : 0.68f + i * 0.17f, dd = s.Open ? 0.35f + i * 0.08f : 0.25f + i * 0.12f;
            if (s.BackWindow > 0 && MathF.Abs(da - s.BackWindow) < 0.15f) da = 1 - da;
            h.Drum(wood, da, dd, 0.22f, 0.04f);
            h.Drum(wood, da, dd, 0.03f, 1f);
            h.Drum(cloth, da, dd, 0.21f, 0.7f, 0.95f, 0.25f, true);
            h.Drum(wood, da, dd, 0.06f, 0.12f, 1.65f, 0, true);
        }
        // Garments hung from a rail across the front of the free side.
        float ra0 = s.Side > 0 ? 0.08f : 0.62f, ra1 = ra0 + 0.3f, rd = s.Open ? 0.62f : 0.72f;
        if (!s.Across)
        {
            Rail(h, ra0, ra1, rd, 1.95f);
            int n = (int)((ra1 - ra0) * w / 0.22f);
            for (int i = 0; i < n; i++)
            {
                var g = h.Stuff(Ramps.Cloth, s.R.R(0f, 0.3f), s.R.R(0f, 0.6f), s.R.R(0.6f, 0.9f), (u, v, f) => 0.6f + 0.4f * MathF.Abs(MathF.Sin(u * 14)));
                float len = s.R.R(0.8f, 1.3f);
                h.Box(g, ra0 + (ra1 - ra0) * (i + 0.5f) / n, rd, 0.42f, 0.06f, len, 1.9f - len);
            }
        }
        else
            h.Goods("ΩΠ", h.XOf(0.3f), h.YUp(1.04f), h.ZOf(s.Counter - 0.1f), h.XOf(0.7f), h.YUp(1.04f), h.ZOf(s.Counter - 0.1f), 0.3f, 0.3f, 0.3f, 1f, 0.7f);
        h.Notes.Add("bolts and dummies");
    }
}

public sealed class DispensaryArt : ShopArt
{
    protected override Func<Hall, Hall.Surf> Wall => h => h.Planks(0.22f);

    // The wall of little drawers, each with its knob and its label, jars on the shelves over it, bundles
    // of herbs hung from the beams to dry, the mortar and the scales on the counter.
    protected override void Trade(Hall h, Shop s)
    {
        var (b0, b1) = s.BackRun(0.05f, 0.95f);
        var drawers = h.Flat(h.Stuff(new[] { " ", ".", ":", "▫", "□", "▪", "■" }, 0.4f, 0.05f, 0.85f, (u, v, f) =>
        {
            if (f == Hall.Face.Floor) return 0.6f;
            float cu = u / 0.32f, cv = v / 0.22f, fu = cu - MathF.Floor(cu), fv = cv - MathF.Floor(cv);
            if (fu < 0.08f || fv < 0.1f) return -0.7f;
            if (MathF.Abs(fu - 0.54f) < 0.1f && MathF.Abs(fv - 0.58f) < 0.14f) return -0.15f;   // the knob
            if (fv < 0.32f && MathF.Abs(fu - 0.54f) < 0.3f) return 0.95f;                     // the label
            return 0.55f + 0.15f * h.N.H((int)MathF.Floor(cu), (int)MathF.Floor(cv));
        }, Ramps.Wood));
        h.BackCase(drawers, b0, b1, 1.4f, 0.5f);
        h.BackCase(h.Shelved(new[] { " ", ".", "o", "ö", "ô", "∆", "◘" }, 0.36f, 0.12f, 0.15f, 0.4f, 0.1f), b0, b1, 1.1f, 0.3f, 1.4f);
        // Bundles of herbs hung head down from the beams, rank behind rank.
        var herb = h.Stuff(Ramps.Leafy, 0.3f, 0f, 0.7f, (u, v, f) => 0.5f + 0.5f * h.N.Fbm(u * 20, v * 20, 2));
        float w = (h.Xr - h.Xl) / h.M;
        int ranks = s.Open ? 3 : 2;
        for (int k = 0; k < ranks; k++)
        {
            float d = 0.3f + k * (s.Open ? 0.3f : 0.25f);
            int n = (int)(0.7f * w / 0.45f);
            for (int i = 0; i < n; i++)
            {
                if (s.R.Chance(0.25f)) continue;
                float a = 0.15f + 0.7f * (i + 0.5f) / n, len = s.R.R(0.3f, 0.5f);
                h.Drum(herb, a, d, s.R.R(0.07f, 0.11f), len, 2.45f - len, 0.3f, true);
                h.Drum(h.Wood(0.2f), a, d, 0.01f, 0.2f, 2.45f, 0, false);
            }
        }
        // The mortar and pestle, the scales, a jar or two, where the remedies are made up.
        float ma, md, my;
        if (s.Across) { ma = 0.42f; md = s.Counter - 0.05f; my = 1.02f; }
        else if (s.Side > 0) { ma = 1 - 0.5f / w; md = s.SideD; my = 1.02f; }
        else { ma = s.A; md = s.D; my = 0.85f; h.Table(h.Wood(), ma, md, 1.4f, 0.8f, 0.85f); }
        var stone = h.Stone(0.9f);
        h.Drum(stone, ma, md, 0.13f, 0.16f, my, 0.15f, true);
        h.Box(h.Wood(0.3f), ma + 0.02f, md, 0.04f, 0.04f, 0.28f, my + 0.08f);
        h.Goods("╤", h.XOf(ma + 0.18f), h.YUp(my + 0.3f), h.ZOf(md), h.XOf(ma + 0.18f), h.YUp(my + 0.3f), h.ZOf(md), 1f, 0.6f, 0f, 1f, 1f);
        Pot(h, h.Stuff(Ramps.Stone, 0.2f, 0.3f, 0.9f), ma - 0.12f, md, 0.08f, 0.18f, my);
        h.Notes.Add("the wall of drawers");
    }
}

public sealed class PotteryArt : ShopArt
{
    protected override Func<Hall, Hall.Surf> Floor => h => h.Earth();
    protected override Func<Hall, Hall.Surf> Wall => h => h.Brick();
    protected override bool BackTaken => true;

    // The kiln's mouth glowing in the back wall, the wheel with a pot half thrown on it and the stool
    // before it, pots drying on the floor in ranks and on boards along the wall, great jars near the eye.
    protected override void Walls(Hall h, Shop s)
    {
        s.Back = s.R.R(0.3f, 0.7f);
        h.Hearth(s.Back, 1.6f, 1.3f, 0.85f);
    }

    protected override void Trade(Hall h, Shop s)
    {
        float ka = s.Back;
        h.Notes.Add("the kiln");
        var clay = Grain(h, Ramps.Soil, 0.35f, 0.15f, 0.8f, 4f);
        var fired = Grain(h, Ramps.Tile, 0.45f, 0.05f, 0.85f, 2f);
        var wood = h.Wood();
        // The wheel: the kick wheel on the floor, the head on its shaft, the pot thrown on it.
        float a = s.A, d = s.D;
        h.Drum(wood, a, d, 0.5f, 0.08f, 0.05f);
        h.Drum(wood, a, d, 0.04f, 0.75f);
        h.Drum(wood, a, d, 0.24f, 0.05f, 0.75f);
        h.Drum(clay, a, d, 0.14f, 0.22f, 0.8f, 0.35f, true);
        h.Box(wood, a, d + 0.55f * h.M / (1 - h.Zn), 0.5f, 0.35f, 0.08f, 0.45f);   // the stool
        // Boards of pots along the walls.
        var (b0, b1) = (ka > 0.5f ? 0.06f : ka + 0.25f, ka > 0.5f ? ka - 0.25f : 0.94f);
        h.BackCase(h.Shelved(new[] { " ", ".", "u", "U", "∪", "ö", "ô" }, 0.42f, 0.2f, 0.25f, 0.5f), b0, b1, 2.1f, 0.35f);
        int side = s.Side > 0 ? -1 : 1;
        float wx = side < 0 ? 0.05f : 0.95f;
        // Pots drying on the floor, in ranks running back from the eye.
        int n = s.R.I(5, 9);
        for (int i = 0; i < n; i++)
        {
            float pd = 0.25f + 0.6f * i / n + s.R.R(-0.03f, 0.03f);
            float pa = wx + (side < 0 ? 1 : -1) * s.R.R(0.04f, 0.14f);
            Pot(h, s.R.Chance(0.5f) ? clay : fired, pa, pd, s.R.R(0.12f, 0.22f), s.R.R(0.25f, 0.45f), 0, s.R.Chance(0.7f));
        }
        // The great jars near the eye.
        int jars = s.Open ? 2 : s.Across ? 0 : 1;
        for (int i = 0; i < jars; i++)
            Pot(h, fired, side < 0 ? 0.82f - i * 0.12f : 0.18f + i * 0.12f, 0.95f + i * 0.05f, 0.32f, 0.75f);
        if (s.Across)
            for (int i = 0; i < 4; i++)
                Pot(h, i % 2 == 0 ? fired : clay, 0.28f + i * 0.14f, s.Counter - 0.08f, 0.09f, 0.18f, 1.02f);
        h.Notes.Add("the wheel");
    }
}

public sealed class CountinghouseArt : ShopArt
{
    protected override ShopPlan[] Plans => new[] { ShopPlan.Open, ShopPlan.Along };
    protected override Func<Hall, Hall.Surf> Wall => h => h.Planks(0.3f);

    // The counting table under its chequered cloth, the counters on the squares and coins in stacks, the
    // scales, the benches either side; strongboxes banded with iron against the wall, ledgers shelved.
    protected override void Trade(Hall h, Shop s)
    {
        var wood = h.Wood();
        float w = (h.Xr - h.Xl) / h.M;
        float ta = s.Side > 0 ? 0.4f : 0.5f, td = s.Open ? s.D - 0.08f : s.D;
        float tw = MathF.Min(3.2f, w * 0.55f);
        h.Table(wood, ta, td, tw, 1.3f, 0.85f);
        var board = h.Flat(h.Stuff(new[] { " ", ".", ":", "▒", "▓" }, 0.15f, 0.35f, 0.9f, (u, v, f) =>
        {
            if (f != Hall.Face.Floor) return 0.5f;
            int cu = (int)MathF.Floor(u / 0.3f), cv = (int)MathF.Floor(v / 0.3f);
            return ((cu + cv) & 1) == 0 ? 1f : 0.3f;
        }));
        h.Box(board, ta, td, tw + 0.1f, 1.35f, 0.02f, 0.85f);
        h.Box(board, ta, td + 0.67f * h.M / (1 - h.Zn), tw + 0.1f, 0.03f, 0.35f, 0.52f);   // the cloth hanging over the near edge
        var coin = h.Stuff(new[] { " ", ".", "=", "≡", "▬" }, 0.75f, 0f, 1f, (u, v, f) => f == Hall.Face.Floor ? 1f : 0.55f + 0.45f * MathF.Abs(MathF.Sin(v * 60)));
        for (int i = 0; i < 7; i++)
        {
            float ca = ta + s.R.R(-0.4f, 0.4f) * tw / w, cd = td + s.R.R(-0.15f, 0.15f);
            h.Drum(coin, ca, cd, 0.05f, s.R.R(0.03f, 0.14f), 0.87f, 0, true);
        }
        h.Goods("¤°·", h.XOf(ta - 0.4f * tw / w), h.YUp(0.9f), h.ZOf(td), h.XOf(ta + 0.4f * tw / w), h.YUp(0.9f), h.ZOf(td + 0.08f), 0.18f, 0.8f, 0f, 1f, 0.6f);
        h.Goods("╤", h.XOf(ta + 0.35f * tw / w), h.YUp(1.2f), h.ZOf(td - 0.06f), h.XOf(ta + 0.35f * tw / w), h.YUp(1.2f), h.ZOf(td - 0.06f), 1f, 0.7f, 0f, 1f, 1f);
        foreach (float k in new[] { -1f, 1f })
            h.Bench(wood, ta, td + k * 0.95f * h.M / (1 - h.Zn), tw * 0.8f, 0.35f, 0.45f);
        // Ledgers shelved behind, strongboxes against the free wall.
        var (b0, b1) = s.BackRun(0.1f, 0.9f);
        h.BackCase(h.Books(), b0, b1, 2.1f, 0.35f);
        int side = s.Side > 0 ? -1 : 1;
        for (int i = 0; i < 3; i++)
        {
            float da = side < 0 ? 0.06f : 0.94f, dd = 0.2f + i * 0.16f;
            h.Chest(wood, da + (side < 0 ? 0.04f : -0.04f), dd, 0.7f, 0.5f, 0.6f);
        }
        h.Notes.Add("the counting table");
    }
}
