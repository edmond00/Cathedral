#nullable disable
namespace Cathedral.Game.AreaArt;

// Rooms of houses, inns and workplaces.

public sealed class KitchenArt : RoomArt
{
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Plaster, FloorKind.Flags, WallKind.Brick, beams: true);
        r.Hearth(0.3f, 10, 6, r.R.R(0.6f, 1f));
        r.Window(0.78f, 7, 6);
        r.Hanging(0.55f, 0.95f, 0.05f, "♣¥ô§", 2.5f);
        r.Shelves(0.55f, 0.95f, 0.45f, 2, "ôöo◘∪U");
        Kit.Put(r, Props.Table, 0.55f, 0.55f, 18, 5);
        Kit.Put(r, Props.Stool, 0.25f, 0.75f, 6, 4);
        Kit.Put(r, Props.Barrel, 0.9f, 0.6f, 5, 6);
        Kit.Put(r, Props.Cauldron, 0.3f, 0.02f, 4, 3);
    }
}

public sealed class DwellingRoomArt : RoomArt
{
    public override string Name => "Room";
    protected override void Compose(Room r)
    {
        Kit.Workroom(r, WallKind.Plaster, FloorKind.Boards);
        Kit.Put(r, Props.Table, 0.4f, 0.5f, 14, 5);
        Kit.Put(r, Props.Stool, 0.2f, 0.7f, 5, 4);
        Kit.Put(r, Props.Chest, 0.85f, 0.3f, 8, 5);
        r.Candle(r.XAt(0.4f, 0.5f), r.YAt(0.5f) - 5 * r.K);
    }
}

public sealed class HallArt : RoomArt
{
    protected override float Depth => 0.8f;
    protected override float Height => 0.9f;
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Ashlar, FloorKind.Flags, beams: true);
        r.Hearth(0.5f, 12, 7, 0.9f);
        r.Window(0.15f, 5, 9, arched: true); r.Window(0.85f, 5, 9, arched: true);
        Kit.Put(r, Props.Table, 0.5f, 0.4f, 34, 5);
        Kit.Put(r, Props.Bench, 0.5f, 0.6f, 34, 3);
        r.Hanging(0.1f, 0.9f, 0.05f, "▼♦", 6);   // banners
    }
}

public sealed class AlehouseArt : RoomArt
{
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Timber, FloorKind.Boards, WallKind.Plaster, beams: true);
        r.Hearth(0.2f, 8, 6, 0.9f);
        Kit.Put(r, Props.Counter, 0.7f, 0.15f, 22, 6);
        for (int i = 0; i < 3; i++) Kit.Put(r, Props.Barrel, 0.6f + i * 0.13f, 0f, 4, 5);
        Kit.Put(r, Props.Table, 0.3f, 0.65f, 14, 5);
        Kit.Put(r, Props.Stool, 0.12f, 0.8f, 5, 4); Kit.Put(r, Props.Stool, 0.5f, 0.85f, 5, 4);
        r.Hanging(0.55f, 0.95f, 0.02f, "∪Uô", 2);    // tankards on their hooks
        r.Lamp(r.XAt(0.4f, 0.5f), 0.35f, 0.45f);
        r.Haze(0.2f, 0.3f, 0.1f);
    }
}

public sealed class ForgeArt : RoomArt
{
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Brick, FloorKind.Earth, WallKind.Timber, beams: true);
        r.Hearth(0.35f, 12, 7, 1f);
        Kit.Put(r, Props.Anvil, 0.55f, 0.55f, 8, 5, 0.2f);
        Kit.Put(r, Props.Tub, 0.85f, 0.5f, 7, 3);
        r.Hanging(0.6f, 0.95f, 0.15f, "⌐¬╒╕", 2);   // tongs and hammers
        r.Litter("·∙", 0.03f, 0.9f, 0f);              // scale and sparks
        r.Haze(0.25f, 0.5f, 0.1f);
    }
}

public sealed class WorkshopArt : RoomArt
{
    protected override void Compose(Room r)
    {
        Kit.Workroom(r, WallKind.Timber, FloorKind.Boards, WallKind.Planks);
        Kit.Put(r, Props.Desk, 0.5f, 0.5f, 22, 5);
        Kit.Put(r, r.R.Chance(0.5f) ? Props.Loom : Props.Barrel, 0.15f, 0.25f, 9, 9);
        r.Hanging(0.1f, 0.6f, 0.2f, "⌐¬/\\", 2.5f);
        r.Litter("~,'", 0.06f, 0.5f);                 // shavings
    }
}

public sealed class MillArt : RoomArt
{
    protected override void Compose(Room r)
    {
        Kit.Workroom(r, WallKind.Timber, FloorKind.Boards, WallKind.Planks, window: true);
        // The millstones: a great ring on the floor, and the hopper over it.
        Kit.Put(r, Props.Vat, 0.45f, 0.4f, 18, 5, 0.3f);
        Kit.Put(r, Props.Crate, 0.45f, 0.05f, 8, 6);
        for (int i = 0; i < 4; i++) Kit.Put(r, Props.Sack, 0.75f + i * 0.06f, 0.55f + i * 0.08f, 5, 5, 0.4f);
        r.Haze(0.35f, 0.4f, 0.05f);   // flour in the air
    }
}

public sealed class DormitoryArt : RoomArt
{
    protected override float Depth => 0.75f;
    protected override void Compose(Room r)
    {
        Kit.Workroom(r, WallKind.Plaster, FloorKind.Boards, beams: true);
        for (int i = 0; i < 3; i++) { Kit.Put(r, Props.Bunk, 0.08f, 0.15f + i * 0.3f, 9, 8); Kit.Put(r, Props.Bunk, 0.92f, 0.15f + i * 0.3f, 9, 8); }
        Kit.Put(r, Props.Chest, 0.5f, 0.3f, 7, 4);
    }
}

public sealed class PantryArt : RoomArt
{
    protected override float Depth => 0.3f;
    protected override void Compose(Room r)
    {
        Kit.Workroom(r, WallKind.Plaster, FloorKind.Flags, beams: true, window: false);
        r.Window(0.5f, 4, 3, 0.1f);
        r.Shelves(0.05f, 0.95f, 0.25f, 3, "ôöo◘∪U●", 3.5f);
        r.Hanging(0.1f, 0.9f, 0.05f, "♣¥§", 3);
        Kit.Put(r, Props.Barrel, 0.15f, 0.7f, 6, 7); Kit.Put(r, Props.Sack, 0.85f, 0.65f, 6, 6);
    }
}

public sealed class StoreArt : RoomArt
{
    protected override void Compose(Room r)
    {
        Kit.Workroom(r, WallKind.Planks, FloorKind.Boards, beams: true, window: false);
        r.Lamp(r.XAt(0.5f, 0.4f), 0.3f, 0.4f);
        var g = r.C.Sub("stock");
        for (int i = 0; i < 9; i++)
        {
            var kind = g.Pick(Props.Crate, Props.Sack, Props.Barrel);
            Kit.Put(r, kind, g.R(0.05f, 0.95f), g.R(0f, 0.8f), g.R(5, 8), g.R(4, 7));
        }
    }
}

public sealed class LandingArt : RoomArt
{
    protected override float Depth => 0.6f;
    protected override float Height => 0.3f;
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Plaster, FloorKind.Boards, WallKind.Timber, beams: true);
        r.Doorway(0.25f, 5, 0.75f, false, false); r.Doorway(0.75f, 5, 0.75f, false, false);
        r.Window(0.5f, 4, 5);
        Kit.Put(r, Props.Chest, 0.5f, 0.75f, 9, 4);
    }
}

public sealed class LoftArt : RoomArt
{
    protected override float Depth => 0.6f;
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Planks, FloorKind.Straw, beams: true);
        r.Window(0.5f, 4, 4, 0.05f, bars: false);
        Kit.Put(r, Props.Hay, 0.2f, 0.4f, 12, 8, 0.6f); Kit.Put(r, Props.Hay, 0.8f, 0.6f, 12, 7, 0.6f);
        r.Litter("'`,", 0.08f, 0.6f);
        r.Haze(0.3f, 0.5f, 0f);
    }
}

public sealed class TeahouseArt : RoomArt
{
    protected override void Compose(Room r)
    {
        Kit.Workroom(r, WallKind.Planks, FloorKind.Boards, WallKind.Canvas, beams: true);
        r.Window(0.25f, 9, 6, 0.2f); r.Window(0.75f, 9, 6, 0.2f);
        Kit.Put(r, Props.Table, 0.35f, 0.55f, 12, 3); Kit.Put(r, Props.Table, 0.7f, 0.7f, 12, 3);
        r.Shelves(0.1f, 0.9f, 0.62f, 1, "ôöo∪", 3);
        r.Haze(0.15f, 0.2f, 0.05f);   // the steam of the kettles
    }
}

public sealed class SpawnroomArt : RoomArt
{
    // A mushroom house: dark, damp, shelves of beds bristling with caps.
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Rock, FloorKind.Earth, beams: false, vault: true);
        r.Lamp(r.XAt(0.5f, 0.3f), 0.3f, 0.3f);
        r.Shelves(0.02f, 0.98f, 0.2f, 4, "♠↑∩", 3.5f);
        r.Haze(0.2f, 0f, 0.2f);
    }
}

public sealed class ForcingArt : RoomArt
{
    // A forcing house: glazed roof, beds of early growth, the warmth of a stove.
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Brick, FloorKind.Earth, beams: true);
        r.Window(0.2f, 8, 9, 0.05f); r.Window(0.5f, 8, 9, 0.05f); r.Window(0.8f, 8, 9, 0.05f);
        Kit.Put(r, Props.Trough, 0.3f, 0.5f, 16, 3); Kit.Put(r, Props.Trough, 0.7f, 0.7f, 16, 3);
        r.Litter("ψʷ♣", 0.05f, 0.3f);
        r.Brazier(0.9f, 0.3f, 0.6f);
    }
}

public sealed class PackingArt : RoomArt
{
    protected override void Compose(Room r)
    {
        Kit.Workroom(r, WallKind.Planks, FloorKind.Boards, beams: true, door: true);
        Kit.Put(r, Props.Table, 0.5f, 0.5f, 24, 5);
        for (int i = 0; i < 6; i++) Kit.Put(r, Props.Crate, 0.08f + (i % 3) * 0.08f, 0.2f + (i / 3) * 0.3f, 6, 5);
        r.Litter("~,", 0.05f, 0.5f);
    }
}

public sealed class PressArt : RoomArt
{
    protected override void Compose(Room r)
    {
        Kit.Workroom(r, WallKind.Ashlar, FloorKind.Flags, WallKind.Timber, beams: true);
        Kit.Put(r, Props.Vat, 0.45f, 0.4f, 16, 8, 0.2f, 0.4f);
        r.Thing(new[] { new[] { "═", "╦", "═" }, new[] { " ", "║", " " }, new[] { " ", "║", " " } }, 1, 2, 0.45f, 0.2f, 12, 9);
        for (int i = 0; i < 3; i++) Kit.Put(r, Props.Barrel, 0.8f + i * 0.06f, 0.4f + i * 0.15f, 6, 7);
    }
}

public sealed class DryingArt : RoomArt
{
    protected override float Depth => 0.6f;
    protected override void Compose(Room r)
    {
        Kit.Workroom(r, WallKind.Planks, FloorKind.Boards, beams: true);
        r.Hanging(0.05f, 0.95f, 0.05f, "♣¥§%", 1.5f);
        r.Hanging(0.05f, 0.95f, 0.25f, "♣¥§%", 1.5f);
        r.Litter("·,'", 0.12f, 0.6f);
    }
}

public sealed class BarnArt : RoomArt
{
    protected override float Depth => 0.7f;
    protected override float Height => 0.9f;
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Planks, FloorKind.Straw, beams: true);
        r.Doorway(0.5f, 12, 0.85f, true, false);
        Kit.Put(r, Props.Hay, 0.15f, 0.3f, 14, 10, 0.6f); Kit.Put(r, Props.Hay, 0.85f, 0.5f, 14, 9, 0.6f);
        Kit.Put(r, Props.Trough, 0.5f, 0.7f, 14, 3);
        r.Haze(0.25f, 0.5f, 0f);
    }
}

public sealed class ByreArt : RoomArt
{
    protected override float Depth => 0.7f;
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Wattle, FloorKind.Straw, beams: true);
        r.Window(0.5f, 4, 3, 0.1f, bars: false);
        for (int i = 0; i < 3; i++) Kit.Put(r, Props.Trough, 0.2f + i * 0.3f, 0.1f, 10, 2);
        Kit.Sprite(r, Kit.Cow, 0.3f, 0.35f); Kit.Sprite(r, Kit.Cow, 0.7f, 0.5f);
        r.Litter("'`,", 0.06f, 0.5f);
    }
}

public sealed class LambingArt : RoomArt
{
    protected override float Depth => 0.6f;
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Wattle, FloorKind.Straw, beams: true);
        r.Lamp(r.XAt(0.5f, 0.4f), 0.35f, 0.45f);
        for (int i = 0; i < 4; i++) Kit.Put(r, Props.Pew, 0.15f + i * 0.23f, 0.35f, 9, 3, 0.3f);   // hurdles of the pens
        r.Litter("'`,", 0.08f, 0.6f);
    }
}

public sealed class ShearingArt : RoomArt
{
    protected override float Depth => 0.6f;
    protected override void Compose(Room r)
    {
        Kit.Workroom(r, WallKind.Planks, FloorKind.Boards, beams: true, door: true);
        Kit.Put(r, Props.Bench, 0.5f, 0.5f, 18, 3);
        for (int i = 0; i < 4; i++) Kit.Put(r, Props.Sack, 0.75f + i * 0.06f, 0.2f + i * 0.12f, 6, 6, 0.3f);
        r.Litter("@&%", 0.05f, 0.4f);   // fleece
    }
}

public sealed class DairyArt : RoomArt
{
    protected override void Compose(Room r)
    {
        Kit.Workroom(r, WallKind.Plaster, FloorKind.Flags, beams: true);
        Kit.Put(r, Props.Table, 0.5f, 0.45f, 22, 4);
        r.Shelves(0.05f, 0.95f, 0.3f, 2, "●○◘", 4);   // cheeses
        Kit.Put(r, Props.Vat, 0.15f, 0.7f, 7, 7); Kit.Put(r, Props.Barrel, 0.88f, 0.7f, 5, 7);
    }
}

public sealed class TackroomArt : RoomArt
{
    protected override float Depth => 0.3f;
    protected override void Compose(Room r)
    {
        Kit.Workroom(r, WallKind.Planks, FloorKind.Boards, beams: true);
        r.Hanging(0.05f, 0.95f, 0.15f, "Ω∩Uo", 2.5f);   // bridles, collars, stirrups
        Kit.Put(r, Props.Rack, 0.3f, 0.55f, 12, 6); Kit.Put(r, Props.Chest, 0.75f, 0.6f, 9, 5);
    }
}

public sealed class FodderArt : RoomArt
{
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Planks, FloorKind.Straw, beams: true);
        r.Window(0.5f, 5, 5, 0.05f, bars: false);
        for (int i = 0; i < 5; i++) Kit.Put(r, Props.Hay, 0.1f + i * 0.2f, 0.2f + (i % 2) * 0.25f, 10, 7, 0.6f);
        for (int i = 0; i < 3; i++) Kit.Put(r, Props.Sack, 0.7f + i * 0.08f, 0.7f, 6, 5, 0.4f);
    }
}

public sealed class ShedArt : RoomArt
{
    protected override float Depth => 0.35f;
    protected override void Compose(Room r)
    {
        Kit.Workroom(r, WallKind.Planks, FloorKind.Earth, beams: true, door: true);
        r.Hanging(0.4f, 0.95f, 0.2f, "⌐¬/\\╒", 2.5f);
        Kit.Put(r, Props.Crate, 0.2f, 0.4f, 7, 6); Kit.Put(r, Props.Sack, 0.35f, 0.6f, 6, 5);
        r.Litter("·~", 0.04f, 0.4f);
    }
}

public sealed class CoopArt : RoomArt
{
    protected override float Depth => 0.3f;
    protected override void Compose(Room r)
    {
        r.Shell(WallKind.Planks, FloorKind.Straw, beams: true);
        r.Window(0.7f, 3, 3, 0.15f, bars: false);
        r.Shelves(0.05f, 0.6f, 0.35f, 2, "@0o", 4);     // hens on their nests
        r.Litter("'`·", 0.1f, 0.5f);
        Kit.Sprite(r, Kit.Hen, 0.5f, 0.6f); Kit.Sprite(r, Kit.Hen, 0.7f, 0.8f);
    }
}

public sealed class PigstyArt : LandArt
{
    protected override void Compose(Land l)
    {
        Kit.Open(l, GroundKind.Mud, ReliefKind.Roofs, 3);
        l.Hut(l.W * l.R.R(0.6f, 0.8f), 0.4f, 10, 3, thatch: true);
        l.Fence(0, 0.35f, l.W * 0.55f, 0.35f, 8, 2);
        l.Fence(l.W * 0.55f, 0.35f, l.W * 0.6f, 1f, 6, 2);
        Kit.Some(l, Kit.Pig, 3, 0.5f, 0.85f, 0.55f, 0.05f, 0.1f);
    }
}
