#nullable disable
namespace Cathedral.Game.AreaArt;

// The rooms of strongholds, abbeys, colleges and towns; and the shops of a city.

public sealed class GatehouseArt : RoomArt
{
    protected override float Depth => 0.7f;
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Ashlar, FloorKind.Flags, beams: false, vault: true);
        r.Doorway(0.5f, 12, 0.8f, true, true);
        r.Thing(new[] { new[] { "╦", "╬", "╦" }, new[] { "║", "╬", "║" }, new[] { "▼", "▼", "▼" } }, 1, 2, 0.5f, 0.02f, 12, 4);   // the portcullis up
        r.Hanging(0.05f, 0.3f, 0.3f, "o¬", 2);   // key pegs
        r.Brazier(0.85f, 0.4f, 0.8f);
    }
}

public sealed class CorridorArt : RoomArt
{
    protected override float Depth => 1f;
    protected override float Height => 0.3f;
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Ashlar, FloorKind.Flags, beams: false, vault: true);
        r.Doorway(0.5f, 4, 0.75f, r.R.Chance(0.5f), true);
        for (int i = 0; i < 3; i++) r.Candle(r.XAt(i % 2 == 0 ? -0.05f : 1.05f, 0.2f + i * 0.3f), r.YAt(0.2f + i * 0.3f) - 6 * r.K);
    }
}

public sealed class RefectoryArt : RoomArt
{
    protected override float Depth => 0.85f;
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Ashlar, FloorKind.Flags, beams: true);
        r.Window(0.3f, 4, 8, arched: true); r.Window(0.7f, 4, 8, arched: true);
        Kit.Put(r, Props.Table, 0.3f, 0.5f, 10, 5); Kit.Put(r, Props.Table, 0.7f, 0.5f, 10, 5);
        Kit.Put(r, Props.Bench, 0.15f, 0.65f, 10, 3); Kit.Put(r, Props.Bench, 0.85f, 0.65f, 10, 3);
        Kit.Put(r, Props.Desk, 0.5f, 0.08f, 6, 4);   // the reader's lectern
    }
}

public sealed class BathhouseArt : RoomArt
{
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Ashlar, FloorKind.Tiles, beams: false, vault: true);
        r.Window(0.5f, 6, 5, 0.05f, arched: true);
        Kit.Put(r, Props.Tub, 0.3f, 0.5f, 16, 4); Kit.Put(r, Props.Tub, 0.75f, 0.7f, 12, 4);
        r.Brazier(0.08f, 0.3f, 0.6f);
        r.Haze(0.45f, 0.15f, 0.15f);
    }
}

public sealed class LatrineArt : RoomArt
{
    protected override float Depth => 0.2f;
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Ashlar, FloorKind.Flags, beams: false);
        r.Window(0.5f, 2, 4, 0.1f, bars: false);
        Kit.Put(r, Props.Bench, 0.5f, 0.3f, 24, 4);
        r.Thing(new[] { new[] { " ", "O", " " } }, 0, 1, 0.3f, 0.29f, 2, 1); r.Thing(new[] { new[] { " ", "O", " " } }, 0, 1, 0.7f, 0.29f, 2, 1);
    }
}

public sealed class CellArt : RoomArt
{
    protected override float Depth => 0.15f;
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Ashlar, FloorKind.Flags, beams: false, vault: true);
        r.Window(0.5f, 2, 4, 0.08f, bars: true, arched: true);
        Kit.Put(r, Props.Bunk, 0.2f, 0.5f, 7, 4);
        r.Candle(r.XAt(0.8f, 0.3f), r.YAt(0.3f) - 2);
        r.Thing(new[] { new[] { " ", "┼", " " } }, 0, 1, 0.5f, 0f, 2, 2);
    }
}

public sealed class ChapelArt : RoomArt
{
    protected override float Depth => 0.85f;
    protected override float Height => 0.9f;
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Ashlar, FloorKind.Flags, beams: false, vault: true);
        r.Window(0.5f, 6, 10, 0.08f, arched: true);
        Kit.Put(r, Props.Altar, 0.5f, 0.1f, 10, 6, 0.6f);
        r.Candle(r.XAt(0.35f, 0.1f), r.YAt(0.1f) - 5); r.Candle(r.XAt(0.65f, 0.1f), r.YAt(0.1f) - 5);
        for (int i = 0; i < 3; i++) { Kit.Put(r, Props.Pew, 0.28f, 0.35f + i * 0.22f, 14, 4); Kit.Put(r, Props.Pew, 0.72f, 0.35f + i * 0.22f, 14, 4); }
    }
}

public sealed class SanctumArt : RoomArt
{
    protected override float Depth => 0.5f;
    protected override float Height => 0.9f;
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Ashlar, FloorKind.Tiles, beams: false, vault: true);
        Kit.Put(r, Props.Altar, 0.5f, 0.3f, 12, 8, 0.8f, 0.2f);
        for (int i = 0; i < 6; i++) r.Candle(r.XAt(0.2f + i * 0.12f, 0.15f), r.YAt(0.15f) - 2);
        r.Hanging(0.1f, 0.9f, 0.05f, "◊♦", 4);
        r.Haze(0.2f, 0.4f, 0.3f);
    }
}

public sealed class LibraryArt : RoomArt
{
    protected override float Depth => 0.7f;
    protected override void Compose(Room r)
    {
        Kit.Workroom(r, WallKind.Planks, FloorKind.Boards, WallKind.Planks, beams: true, window: false);
        r.Window(0.5f, 5, 8, 0.1f, arched: true);
        for (int i = 0; i < 3; i++) { Kit.Put(r, Props.Bookcase, 0.02f, 0.1f + i * 0.3f, 10, 12); Kit.Put(r, Props.Bookcase, 0.98f, 0.1f + i * 0.3f, 10, 12); }
        Kit.Put(r, Props.Desk, 0.5f, 0.55f, 14, 4);
        r.Candle(r.XAt(0.5f, 0.55f), r.YAt(0.55f) - 5 * r.K);
    }
}

public sealed class ScriptoriumArt : RoomArt
{
    protected override float Depth => 0.7f;
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Ashlar, FloorKind.Boards, beams: true);
        r.Window(0.2f, 5, 8, arched: true); r.Window(0.5f, 5, 8, arched: true); r.Window(0.8f, 5, 8, arched: true);
        for (int i = 0; i < 3; i++) { Kit.Put(r, Props.Desk, 0.25f, 0.3f + i * 0.25f, 9, 4); Kit.Put(r, Props.Desk, 0.75f, 0.3f + i * 0.25f, 9, 4); }
        r.Litter("¶§", 0.01f, 0.5f);
    }
}

public sealed class ArchiveArt : RoomArt
{
    protected override float Depth => 0.9f;
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Ashlar, FloorKind.Flags, beams: false, vault: true);
        r.Lamp(r.XAt(0.5f, 0.5f), 0.3f, 0.4f);
        r.Shelves(0.02f, 0.98f, 0.15f, 4, "▌║▐|", 3);
        for (int i = 0; i < 4; i++) { Kit.Put(r, Props.Bookcase, 0.05f, i * 0.25f, 8, 12); Kit.Put(r, Props.Bookcase, 0.95f, i * 0.25f, 8, 12); }
        r.Haze(0.15f, 0.3f, 0.05f);
    }
}

public sealed class ChanceryArt : RoomArt
{
    protected override void Compose(Room r)
    {
        Kit.Workroom(r, WallKind.Timber, FloorKind.Boards, WallKind.Plaster, beams: true);
        Kit.Put(r, Props.Desk, 0.5f, 0.4f, 20, 5);
        r.Shelves(0.05f, 0.4f, 0.2f, 3, "▬▭□", 3);   // pigeon-holes of rolls
        Kit.Put(r, Props.Chest, 0.85f, 0.6f, 8, 5);
        r.Candle(r.XAt(0.45f, 0.4f), r.YAt(0.4f) - 5 * r.K);
    }
}

public sealed class CountinghouseArt : RoomArt
{
    protected override void Compose(Room r)
    {
        Kit.Workroom(r, WallKind.Timber, FloorKind.Boards, beams: true);
        Kit.Put(r, Props.Counter, 0.5f, 0.45f, 26, 5);
        Kit.Put(r, Props.Chest, 0.15f, 0.15f, 9, 5); Kit.Put(r, Props.Chest, 0.85f, 0.15f, 9, 5);
        r.Shelves(0.3f, 0.7f, 0.2f, 2, "▌║▐", 3);
        Kit.Text(r, r.XAt(0.4f, 0.45f), r.YAt(0.45f) - 5, "¤¤°¤", 1f, 0.9f);
    }
}

public sealed class TreasuryArt : RoomArt
{
    protected override float Depth => 0.3f;
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Ashlar, FloorKind.Flags, beams: false, vault: true);
        r.Lamp(r.XAt(0.5f, 0.3f), 0.3f, 0.45f);
        for (int i = 0; i < 4; i++) Kit.Put(r, Props.Chest, 0.12f + i * 0.25f, 0.2f + (i % 2) * 0.3f, 8, 5, 0.6f);
        r.Litter("¤°", 0.02f, 1f);
    }
}

public sealed class SolarArt : RoomArt
{
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Plaster, FloorKind.Boards, WallKind.Timber, beams: true);
        r.Window(0.65f, 10, 8, 0.15f, arched: true);
        r.Hearth(0.2f, 8, 6, 0.6f);
        Kit.Put(r, Props.Bench, 0.6f, 0.4f, 12, 4);
        Kit.Put(r, Props.Loom, 0.85f, 0.55f, 8, 9);
        Kit.Put(r, Props.Chest, 0.15f, 0.8f, 9, 4);
    }
}

public sealed class ClassroomArt : RoomArt
{
    protected override float Depth => 0.6f;
    protected override void Compose(Room r)
    {
        Kit.Workroom(r, WallKind.Plaster, FloorKind.Boards, beams: true);
        Kit.Put(r, Props.Desk, 0.5f, 0.05f, 10, 4);
        for (int i = 0; i < 3; i++) { Kit.Put(r, Props.Bench, 0.3f, 0.35f + i * 0.22f, 14, 3); Kit.Put(r, Props.Bench, 0.7f, 0.35f + i * 0.22f, 14, 3); }
        var slate = r.C.Mat("slate", Ramps.Dark, Edge.Box, 3);
        float sx = r.XAt(0.5f, 0), sy = r.BY0 + (r.FloorY - r.BY0) * 0.2f;
        r.C.Rect(slate, sx - 8 * r.K, sy, sx + 8 * r.K, sy + 4 * r.K, (x, y) => 0.08f, 0, 0.1f);
        Kit.Text(r, sx - 5 * r.K, sy + 2 * r.K, "a·b·c", 0.7f, 0f);
    }
}

public sealed class LectureArt : RoomArt
{
    protected override float Depth => 0.8f;
    protected override float Height => 0.8f;
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Ashlar, FloorKind.Boards, beams: true);
        r.Window(0.15f, 5, 9, arched: true); r.Window(0.85f, 5, 9, arched: true);
        Kit.Put(r, Props.Desk, 0.5f, 0.0f, 8, 7, 0.5f);   // the chair raised at the end
        for (int i = 0; i < 4; i++) Kit.Put(r, Props.Pew, 0.5f, 0.3f + i * 0.18f, 30, 3);
    }
}

public sealed class ObservatoryArt : RoomArt
{
    protected override float Depth => 0.4f;
    protected override float Height => 0.9f;
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Ashlar, FloorKind.Boards, beams: false, vault: true);
        r.Window(0.5f, 14, 10, 0.02f, bars: false, arched: true);   // the slot open on the sky
        var tube = r.C.Mat("tube", Ramps.Wood, Edge.Linear, 9);
        float x = r.XAt(0.5f, 0.5f), y = r.YAt(0.5f);
        r.C.Line(tube, x - 2, y - 3, x + 6 * r.K, y - 14 * r.K, 1.2f * r.K, 0.45f, 0.5f, 0.1f);
        Kit.Put(r, Props.Desk, 0.15f, 0.6f, 10, 4);
        Kit.Text(r, r.XAt(0.1f, 0.6f), r.YAt(0.6f) - 4, "○◦◎", 0.7f, 0.5f);
    }
}

public sealed class ArmouryArt : RoomArt
{
    protected override void Compose(Room r)
    {
        Kit.Workroom(r, WallKind.Ashlar, FloorKind.Flags, beams: true, window: false);
        r.Brazier(0.5f, 0.3f, 0.7f);
        Kit.Put(r, Props.Rack, 0.15f, 0.2f, 12, 9); Kit.Put(r, Props.Rack, 0.85f, 0.2f, 12, 9);
        r.Hanging(0.3f, 0.7f, 0.15f, "†‡╪◊", 2);
        Kit.Put(r, Props.Chest, 0.5f, 0.75f, 10, 5);
    }
}

public sealed class GuardroomArt : RoomArt
{
    protected override float Depth => 0.4f;
    protected override void Compose(Room r)
    {
        Kit.Workroom(r, WallKind.Ashlar, FloorKind.Flags, beams: true, hearth: true);
        Kit.Put(r, Props.Table, 0.5f, 0.5f, 16, 5);
        Kit.Put(r, Props.Stool, 0.25f, 0.65f, 5, 4); Kit.Put(r, Props.Stool, 0.75f, 0.6f, 5, 4);
        Kit.Put(r, Props.Rack, 0.9f, 0.2f, 9, 8);
        Kit.Text(r, r.XAt(0.5f, 0.5f), r.YAt(0.5f) - 6, "∙:∙", 0.8f, 0.5f);   // dice on the board
    }
}

public sealed class InfirmaryArt : RoomArt
{
    protected override float Depth => 0.75f;
    protected override void Compose(Room r)
    {
        Kit.Workroom(r, WallKind.Plaster, FloorKind.Boards, beams: true);
        for (int i = 0; i < 3; i++) { Kit.Put(r, Props.Bunk, 0.1f, 0.15f + i * 0.3f, 10, 4); Kit.Put(r, Props.Bunk, 0.9f, 0.15f + i * 0.3f, 10, 4); }
        r.Shelves(0.35f, 0.65f, 0.35f, 2, "öô∆◘", 3);
        r.Hanging(0.3f, 0.7f, 0.05f, "♣¥§", 2);
    }
}

public sealed class BrewhouseArt : RoomArt
{
    protected override void Compose(Room r)
    {
        Kit.Workroom(r, WallKind.Brick, FloorKind.Flags, WallKind.Timber, beams: true);
        r.Hearth(0.3f, 9, 5, 0.8f);
        Kit.Put(r, Props.Vat, 0.3f, 0.3f, 14, 8, 0.4f); Kit.Put(r, Props.Vat, 0.7f, 0.45f, 14, 8, 0.4f);
        for (int i = 0; i < 3; i++) Kit.Put(r, Props.Barrel, 0.88f, 0.1f + i * 0.25f, 6, 7);
        r.Haze(0.35f, 0.3f, 0.1f);
    }
}

public sealed class LaundryArt : RoomArt
{
    protected override void Compose(Room r)
    {
        Kit.Workroom(r, WallKind.Plaster, FloorKind.Flags, beams: true, hearth: true);
        Kit.Put(r, Props.Tub, 0.55f, 0.5f, 14, 4); Kit.Put(r, Props.Tub, 0.25f, 0.75f, 10, 4);
        r.Hanging(0.05f, 0.95f, 0.05f, "▼▽Ω∩", 2.5f);   // linen drying
        r.Haze(0.35f, 0.1f, 0.15f);
    }
}

public sealed class SculleryArt : RoomArt
{
    protected override float Depth => 0.35f;
    protected override void Compose(Room r)
    {
        Kit.Workroom(r, WallKind.Brick, FloorKind.Flags, beams: true);
        Kit.Put(r, Props.Trough, 0.4f, 0.3f, 20, 4);
        r.Shelves(0.1f, 0.9f, 0.3f, 2, "ôöo◘∪U", 3);
        Kit.Put(r, Props.Tub, 0.8f, 0.7f, 8, 4);
        r.Litter("·", 0.02f, 0.3f);
    }
}

public sealed class WardrobeArt : RoomArt
{
    protected override float Depth => 0.3f;
    protected override void Compose(Room r)
    {
        Kit.Workroom(r, WallKind.Planks, FloorKind.Boards, beams: true, window: false);
        r.Candle(r.XAt(0.5f, 0.5f), r.YAt(0.5f) - 5);
        r.Hanging(0.05f, 0.95f, 0.1f, "ΩΠ∩▼", 2);
        Kit.Put(r, Props.Cupboard, 0.15f, 0.4f, 9, 12); Kit.Put(r, Props.Chest, 0.8f, 0.6f, 10, 5);
    }
}

// ── City shops ──

public abstract class ShopArt : RoomArt
{
    /// <summary>The shop's own furniture and goods; the counter, the window on the street and the
    /// lamp are laid out first.</summary>
    protected abstract void Goods(Room r);
    protected virtual WallKind Wall => WallKind.Timber;
    protected virtual FloorKind Floor => FloorKind.Boards;

    protected sealed override void Compose(Room r)
    {
        r.Shell(Wall, Floor, WallKind.Plaster, beams: true);
        r.Window(r.R.R(0.15f, 0.3f), 9, 6, 0.25f);
        Kit.Put(r, Props.Counter, r.R.R(0.55f, 0.7f), 0.5f, 22, 6);
        r.Lamp(r.XAt(0.5f, 0.4f), 0.3f, 0.4f);
        Goods(r);
    }
}

public sealed class CobbleryArt : ShopArt
{
    protected override void Goods(Room r)
    {
        r.Shelves(0.4f, 0.95f, 0.2f, 3, "J⌐¬L", 3);   // lasts and boots
        Kit.Put(r, Props.Stool, 0.2f, 0.7f, 5, 4);
        r.Litter("·,", 0.04f, 0.4f);
    }
}

public sealed class TailoryArt : ShopArt
{
    protected override void Goods(Room r)
    {
        r.Hanging(0.4f, 0.95f, 0.1f, "ΩΠ▼", 2.5f);
        r.Shelves(0.05f, 0.35f, 0.5f, 2, "▬═▭", 2);   // bolts of cloth
        r.Thing(new[] { new[] { " ", "o", " " }, new[] { "/", "█", "\\" }, new[] { " ", "|", " " } }, 1, 2, 0.4f, 0.75f, 4, 7);   // the dummy
    }
}

public sealed class ChandleryArt : ShopArt
{
    protected override WallKind Wall => WallKind.Plaster;
    protected override void Goods(Room r)
    {
        r.Hanging(0.05f, 0.95f, 0.08f, "║|¦", 1.2f);    // candles hung by their wicks
        r.Shelves(0.4f, 0.95f, 0.4f, 2, "♦◊ô", 3);
        Kit.Put(r, Props.Vat, 0.2f, 0.7f, 8, 6, 0.5f);
        for (int i = 0; i < 4; i++) r.Candle(r.XAt(0.55f + i * 0.1f, 0.5f), r.YAt(0.5f) - 6 * r.K);
    }
}

public sealed class ButcheryArt : ShopArt
{
    protected override FloorKind Floor => FloorKind.Flags;
    protected override void Goods(Room r)
    {
        r.Hanging(0.3f, 0.95f, 0.05f, "δ§∂", 3);     // joints on the hooks
        Kit.Put(r, Props.Table, 0.25f, 0.75f, 12, 5, 0.3f, 0.3f);
        r.Litter("·", 0.02f, 0.2f, 0.6f);
    }
}

public sealed class PotteryArt : ShopArt
{
    protected override FloorKind Floor => FloorKind.Earth;
    protected override void Goods(Room r)
    {
        r.Shelves(0.05f, 0.95f, 0.2f, 3, "ôöUu∪", 2.5f);
        r.Thing(new[] { new[] { " ", "_", " " }, new[] { "(", "◎", ")" }, new[] { "/", "_", "\\" } }, 1, 2, 0.25f, 0.75f, 7, 5);   // the wheel
        r.Brazier(0.9f, 0.2f, 0.7f);   // the kiln's mouth
    }
}

public sealed class DispensaryArt : ShopArt
{
    protected override WallKind Wall => WallKind.Planks;
    protected override void Goods(Room r)
    {
        r.Shelves(0.05f, 0.95f, 0.15f, 4, "öô∆◘♦", 2);
        r.Hanging(0.05f, 0.5f, 0.05f, "♣¥§", 2);
        r.Thing(new[] { new[] { " ", "_", " " }, new[] { "\\", "▒", "/" } }, 0, 2, 0.4f, 0.45f, 4, 2);   // mortar
    }
}

public sealed class BarbershopArt : ShopArt
{
    protected override void Goods(Room r)
    {
        r.Thing(new[] { new[] { "┌", "─", "┐" }, new[] { "│", "▒", "│" }, new[] { "/", "‾", "\\" } }, 1, 2, 0.3f, 0.7f, 8, 8);   // the chair
        r.Shelves(0.4f, 0.95f, 0.3f, 1, "öô¦", 2.5f);
        var glass = r.C.Mat("mirror", Sky.SkyRamp, Edge.Box, 3, bg: 1.4f);
        float x = r.XAt(0.3f, 0), y = r.BY0 + (r.FloorY - r.BY0) * 0.2f;
        r.C.Rect(glass, x - 4 * r.K, y, x + 4 * r.K, y + 5 * r.K, (a, b) => 0.4f + r.Ambient * 0.5f, 0.1f, 0.2f);
        r.Litter("~", 0.03f, 0.3f);   // hair
    }
}

public sealed class TanneryArt : LandArt
{
    // The tan yard: rows of stone-lipped pits full of dark liquor, hides stretched on frames behind them.
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Mud, ReliefKind.Roofs, 5);
        // The frames: a rail on posts with hides hung from it, each pegged out square.
        float fd = l.R.R(0.3f, 0.36f), fs = l.Scale(fd), fb = l.YAt(fd), rail = fb - 9 * fs;
        l.Fence(l.W * 0.03f, fd, l.W * 0.97f, fd, 5, 9.5f, rails: false);
        l.Fence(l.W * 0.03f, fd, l.W * 0.97f, fd, 1, 9.5f, rails: true);
        byte hide = l.C.Mat("hides", Ramps.Cloth, Edge.Contour, 10, bg: 1.2f);
        int n = l.R.I(4, 6);
        for (int i = 0; i < n; i++)
        {
            float hx = l.W * (0.1f + 0.8f * (i + 0.5f) / n) + l.R.R(-1, 1), hw = l.R.R(4.5f, 6f) * fs, hh = l.R.R(6.5f, 8f) * fs, o = l.R.R(0, 100);
            l.C.Paint((float x, float y, ref Px p) =>
            {
                float u = (x - hx) / hw, v = (y - rail) / hh;
                float ragged = 0.85f + 0.2f * l.N.Fbm(o + y * 0.8f, x * 0.3f, 2);
                if (v < 0 || v > 1 || MathF.Abs(u) > ragged * (0.75f + 0.25f * MathF.Sin(v * 3.1f))) return;
                p.M = hide; p.L = (0.4f + 0.3f * l.N.Fbm(o + x * 0.6f, y * 0.6f, 2)) * l.Li.K + 0.05f;
                (p.Y, p.P) = l.Li.Tint(0.55f, 0.05f);
            }, hx - hw - 1, rail, hx + hw + 1, rail + hh + 1);
        }
        byte lip = l.C.Mat("pit lip", Ramps.Stone, Edge.Box, 9, bg: 1.2f);
        byte liquor = l.C.Mat("liquor", Ramps.Water, Edge.Contour, 10, bg: 1.3f);
        for (int row = 0; row < 2; row++)
            for (int i = 0; i < 3; i++)
            {
                float d = 0.6f + row * 0.28f, s = l.Scale(d), cx = l.W * (0.18f + i * 0.32f), cy = l.YAt(d);
                float hw = 7 * s, hh = 1.6f * s, rim = 0.9f * s;
                l.C.Paint((float x, float y, ref Px p) =>
                {
                    float ax = MathF.Abs(x - cx), ay = MathF.Abs(y - cy);
                    if (ax > hw + rim || ay > hh + rim * 0.5f) return;
                    if (ax < hw && ay < hh)
                    {
                        p.M = liquor; p.L = (0.12f + 0.2f * l.N.Fbm(x * 0.4f, y * 1.5f, 2)) * (0.4f + 0.6f * l.Li.K);
                        (p.Y, p.P) = l.Li.Tint(0.45f, 0.2f); return;
                    }
                    p.M = lip; p.L = (y < cy ? 0.35f : 0.6f) * l.Li.K + 0.05f; (p.Y, p.P) = l.Li.Tint(0.1f, 0.05f);
                }, cx - hw - rim - 1, cy - hh - rim - 1, cx + hw + rim + 1, cy + hh + rim + 1);
            }
        Kit.Some(l, Kit.Figure, 1, 0.5f, 0.7f, 0.6f);
        l.Mist(0.2f);
        l.Notes.Add("hides on the frames");
    }
}
