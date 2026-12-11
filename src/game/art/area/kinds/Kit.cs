#nullable disable
namespace Cathedral.Game.AreaArt;

/// <summary>
/// Recipes shared by the kind generators: the few compositions most places are variations of (an
/// open view, a wood, a shore, a snowfield, rows of a crop, a working room, a cave), and the small
/// sprites that stand in them. A kind's generator is a recipe with its own parameters plus the one
/// or two things that make that kind itself; when two kinds would call the same recipe with the
/// same arguments, one of them is missing its thing.
/// </summary>
public static class Kit
{
    // ── Sprites (rows bottom-aligned on the ground; a space leaves the ground showing) ──

    public static readonly string[] Sheep = { " ,@@@.", "  ' '‾" };
    public static readonly string[] Cow = { " ,____ ", "(|____|>", "  || ||" };
    public static readonly string[] Pig = { " ,__.", "(____)>", "  ' '" };
    public static readonly string[] Hen = { " ,>", "(_)" };
    public static readonly string[] Goat = { "  ,_ ,", " (___)", "  / \\" };
    public static readonly string[] Horse = { "     ,", " ,___/'", "/|___|", " /  \\" };
    public static readonly string[] Seal = { "   _", "__/ o\\", "‾‾‾‾‾‾" };
    public static readonly string[] Figure = { "o", "|", "^" };
    public static readonly string[] Rabbit = { "(\\", "(_)" };
    public static readonly string[] Bird = { "v" };
    public static readonly string[] Deer = { " Y", "/|__", " | |" };
    public static readonly string[] Bat = { "^v^" };
    public static readonly string[] Penguin = { "o", "▌" };

    // ── Outdoor recipes ──

    /// <summary>The open view most of the wild is: a sky down to the horizon, a far relief, maybe a
    /// nearer one, and a ground.</summary>
    public static void Open(Land l, GroundKind g, ReliefKind far = ReliefKind.Hills, float farH = 5f, float horizon = 0.42f,
        ReliefKind near = ReliefKind.None, float nearH = 3f, bool snow = false, float clouds = 0.35f)
    {
        l.Heavens(l.R.R(horizon - 0.04f, horizon + 0.04f), clouds);
        if (far != ReliefKind.None) l.Relief(far, farH, 0.1f, snow: snow);
        if (near != ReliefKind.None) l.Relief(near, nearH, 0.45f, snow: snow);
        l.Ground(g);
    }

    /// <summary>A high place: the horizon low in the frame and far ranges under it.</summary>
    public static void High(Land l, GroundKind g, bool snow = false, float horizon = 0.32f)
    {
        l.Heavens(l.R.R(horizon - 0.03f, horizon + 0.03f), 0.3f);
        l.Relief(ReliefKind.Peaks, 6, 0f, snow: true);
        l.Relief(ReliefKind.Mountains, 4, 0.2f, snow: snow);
        l.Ground(g);
    }

    /// <summary>Under trees: a far treeline closing the view, the floor, a canopy and trunks.</summary>
    public static void Wood(Land l, GroundKind floor = GroundKind.Leaves, int trunks = 8, float canopy = 0.45f,
        TreeKind kind = TreeKind.Broadleaf, float gaps = 0.12f, bool roots = false, bool pale = false, int shafts = 3)
    {
        l.Heavens(0.5f, 0f, bodies: false);
        l.Relief(kind == TreeKind.Conifer ? ReliefKind.Conifers : ReliefKind.Treeline, 14, 0.5f);
        l.Ground(floor);
        l.Canopy(canopy, kind, gaps);
        l.Trunks(trunks, 0.05f, 1f, 1.8f, roots, pale);
        if (shafts > 0) l.Shafts(shafts);
    }

    /// <summary>A shore: the water out to the horizon above a ragged edge at depth d, the strand below.</summary>
    public static void Coast(Land l, GroundKind strand, float edge = 0.35f, float calm = 0.4f, ReliefKind headland = ReliefKind.None,
        float horizon = 0.4f, bool frozen = false)
    {
        l.Heavens(l.R.R(horizon - 0.03f, horizon + 0.03f));
        if (headland != ReliefKind.None) l.Relief(headland, 4, 0.3f, x0: l.R.Chance(0.5f) ? 0 : l.W * 0.6f, x1: l.R.Chance(0.5f) ? l.W * 0.4f : l.W);
        l.Ground(strand);
        l.Water(l.Sea(edge, l.R.R(-0.4f, 0.4f)), calm, frozen: frozen);
    }

    /// <summary>Snow or ice to the horizon under far white ranges.</summary>
    public static void Snowfield(Land l, GroundKind g = GroundKind.Snow, ReliefKind far = ReliefKind.Mountains, float farH = 5f, float horizon = 0.42f)
    {
        l.Heavens(l.R.R(horizon - 0.04f, horizon + 0.04f), 0.3f);
        if (far != ReliefKind.None) l.Relief(far, farH, 0.05f, snow: true);
        l.Ground(g);
    }

    /// <summary>Sand or stone under a wide sky with nothing but heat between.</summary>
    public static void Desert(Land l, GroundKind g = GroundKind.Sand, ReliefKind far = ReliefKind.Dunes, float farH = 3f)
    {
        l.Heavens(l.R.R(0.36f, 0.44f), 0.12f);
        if (far != ReliefKind.None) l.Relief(far, farH, 0.05f);
        l.Ground(g);
    }

    /// <summary>Rows of a crop running to the vanishing point: one glyph a plant, growing with nearness.</summary>
    public static void Rows(Land l, string glyphs, float spacing = 0.09f, float lum = 0.75f, float y = 0.5f, float p = 0f, float every = 1.3f, float? vx = null)
    {
        float cx = vx ?? l.W * l.R.R(0.35f, 0.65f);
        var r = l.C.Sub("rows" + glyphs);
        var (ty, tp) = l.Li.Tint(y, p);
        int n = (int)(1.4f / spacing);
        for (int i = -n; i <= n; i++)
        {
            float acc = r.R(0, every);
            for (int cy = (int)l.Horizon + 1; cy < l.H; cy++)
            {
                float d = l.DepthAt(cy + 0.5f);
                float x = cx + i * spacing * l.W * (cy - l.Horizon) / (l.H - l.Horizon) * 1.6f;
                if (x < 0 || x >= l.W) continue;
                acc += 1;
                if (acc < every * (1.2f - d)) continue;
                acc = 0;
                int k = Math.Clamp((int)(d * glyphs.Length), 0, glyphs.Length - 1);
                l.C.Stamp((int)x, cy, glyphs[k], MathF.Min(1, lum * (0.35f + 0.65f * d) * (0.35f + 0.65f * l.Li.K) + 0.08f), ty, tp);
            }
        }
    }

    /// <summary>A stand of reeds, rushes or tall grass along the near edge of the picture.</summary>
    public static void Fringe(Land l, string glyphs = "|¦ı'", float density = 0.35f, float from = 0.75f, float lum = 0.55f, float y = 0.2f)
        => l.Scatter(glyphs, density, lum, y, 0, from, 1f, tag: "fringe" + glyphs);

    /// <summary>Animals or figures standing about: n sprites between x0..x1 and depths d0..d1.</summary>
    public static void Some(Land l, string[] sprite, int n, float d0 = 0.3f, float d1 = 0.8f, float lum = 0.7f, float y = 0.05f, float p = 0f)
        => l.Herd(sprite, n, l.W * 0.05f, l.W * 0.95f, d0, d1, lum, y, p);

    // ── Indoor recipes ──

    /// <summary>The midFrom/midTo pair a prop stretches on.</summary>
    static (int a, int b) Mid(string[][] rows)
    {
        if (rows == Props.Headboard) return (Props.HeadboardMid, Props.HeadboardMid + 1);
        if (rows == Props.Footboard) return (Props.FootboardMid, Props.FootboardMid + 1);
        if (rows == Props.Chest) return (Props.ChestMid, Props.ChestMid + 1);
        if (rows == Props.Table) return (Props.TableMid, Props.TableMid + 1);
        if (rows == Props.Barrel) return (Props.BarrelMid, Props.BarrelMid + 1);
        if (rows == Props.Counter) return (Props.CounterMid, Props.CounterMid + 1);
        if (rows == Props.Vat) return (Props.VatMid, Props.VatMid + 1);
        if (rows == Props.Loom) return (Props.LoomMid, Props.LoomMid + 2);
        if (rows == Props.Altar) return (Props.AltarMid, Props.AltarMid + 1);
        if (rows == Props.Bookcase) return (Props.BookcaseMid, Props.BookcaseMidEnd);
        if (rows == Props.Cupboard) return (Props.CupboardMid, Props.CupboardMid + 3);
        if (rows == Props.Stall) return (Props.StallMid, Props.StallMid + 2);
        return rows.Length > 2 ? (1, rows.Length - 1) : (0, rows.Length);
    }

    /// <summary>A prop standing in a room at fraction f across, depth d into the floor.</summary>
    public static void Put(Room r, string[][] rows, float f, float d, float w, float h, float y = 0.45f, float p = 0f)
    {
        var (a, b) = Mid(rows);
        r.Thing(rows, a, b, f, d, w, h, y, p);
    }

    /// <summary>A prop standing in a street at lateral X, depth Z.</summary>
    public static void Put(Town t, string[][] rows, float X, float Z, float w, float h, float y = 0.4f, float p = 0f)
    {
        var (a, b) = Mid(rows);
        t.Thing(rows, a, b, X, Z, w, h, y, p);
    }

    /// <summary>A sprite (an animal, a figure) standing on a room's floor at fraction f, depth d.</summary>
    public static void Sprite(Room r, string[] rows, float f, float d, float lum = 0.7f, float y = 0.1f, float p = 0f)
    {
        int bx = (int)r.XAt(f, d), by = (int)r.YAt(d);
        float lit = MathF.Min(1, 0.3f + r.LightAt(bx, by) * 1.1f);
        var (ty, tp) = r.TintAt(bx, by, y, p);
        for (int j = 0; j < rows.Length; j++)
            for (int i = 0; i < rows[j].Length; i++)
                if (rows[j][i] != ' ') r.C.Stamp(bx + i - rows[j].Length / 2, by - (rows.Length - 1 - j), rows[j][i], lum * lit, ty, tp);
    }

    /// <summary>A few characters written into a room at screen (x, y), lit where they stand.</summary>
    public static void Text(Room r, float x, float y, string s, float lum, float yT, float pT = 0f)
        => r.C.StampText((int)x, (int)y, s, lum * MathF.Min(1, 0.35f + r.LightAt(x, y)), yT, pT);

    /// <summary>A working room: a back wall with one opening, its own light, and a few props.</summary>
    public static Room Workroom(Room r, WallKind wall = WallKind.Plaster, FloorKind floor = FloorKind.Boards, WallKind? sides = null,
        bool beams = true, bool window = true, bool hearth = false, bool door = false, bool vault = false)
    {
        r.Shell(wall, floor, sides, beams, vault);
        if (window) r.Window(r.R.R(0.6f, 0.85f), r.R.R(5, 8), r.R.R(5, 7), arched: vault);
        if (door) r.Doorway(r.R.R(0.1f, 0.3f), 5, 0.65f, r.R.Chance(0.5f), vault);
        if (hearth) r.Hearth(r.R.R(0.25f, 0.45f), r.R.R(7, 10), 6, r.R.R(0.6f, 1f));
        return r;
    }

    // ── Underground ──

    /// <summary>A natural cave: ragged walls, the light chosen from <paramref name="lights"/>.</summary>
    public static void Cave(Hollow h, FloorKind floor = FloorKind.Rock, WallKind walls = WallKind.Rock, float ragged = 0.85f, params HollowLight[] lights)
    {
        h.Ragged = ragged;
        if (lights.Length > 0) h.Lit = lights[h.R.I(0, lights.Length)];
        h.Passage(walls, floor);
    }
}
