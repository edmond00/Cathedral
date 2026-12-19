#nullable disable
namespace Cathedral.Game.AreaArt;

/// <summary>
/// The glyph ramps of the shared kits, dark to light. A level may hold several equivalent glyphs,
/// which the converter alternates. Kept in one place so a texture reads the same in every picture:
/// sand is always sand.
/// </summary>
public static class Ramps
{
    public static readonly string[] Grass = { " ", ".", ",", ";", "\"", "ʷ", "ψ", "Ψ" };
    public static readonly string[] Meadow = { " ", ".", ",", ";", "\"", "ʷ", "ψ", "Ψ" };
    public static readonly string[] Sand = { " ", " ", ".", "·", ":", "∙", "~" };
    public static readonly string[] Snow = { " ", " ", ".", "·", "-", ":", "=" };
    public static readonly string[] Ice = { " ", ".", "-", "=", "≡", "▬" };
    public static readonly string[] Mud = { " ", ".", "~", "-", "≈", "=" };
    public static readonly string[] Gravel = { " ", ".", "·", ":", "°", "o", "O" };
    public static readonly string[] Heath = { " ", ".", ",", ";", "*", "%", "&" };
    public static readonly string[] Reeds = { " ", ".", "'", "|", "¦", "ı", "|" };
    public static readonly string[] Moss = { " ", ".", "·", ":", "∙", "o", "%" };
    public static readonly string[] Ash = { " ", ".", "·", ":", ";", "x" };
    public static readonly string[] Salt = { " ", " ", ".", "·", "-", "=" };
    public static readonly string[] Soil = { " ", ".", "-", "~", "=", "≡" };
    public static readonly string[] Cobble = { " ", ".", "·", "o", "∙", "O", "@" };
    public static readonly string[] Flags = { " ", ".", "-", "=", "≡", "▬" };
    public static readonly string[] Straw = { " ", ".", ",", "'", "/", "\\", "~" };
    public static readonly string[] Peat = { " ", ".", ":", ";", "%", "&" };
    public static readonly string[] Lichen = { " ", ".", "·", "∙", "°", "o", "%" };
    public static readonly string[] Rock = { " ", ".", ":", ";", "=", "≡", "#", "@" };
    public static readonly string[] Foliage = Sky.FoliageRamp;
    public static readonly string[] Needles = { " ", ".", "'", "^", "A", "Λ", "▲" };
    public static readonly string[] Bark = { " ", ".", ":", "|", "║", "█" };
    public static readonly string[] Water = Sky.WaterRamp;
    public static readonly string[] Far = Sky.FarRamp;
    public static readonly string[] Thatch = { " ", ".", "'", "/", "\\", "≈", "#" };
    public static readonly string[] Tile = { " ", ".", "-", "=", "≡", "▬" };
    public static readonly string[] Plaster = Interior.PlasterRamp;
    public static readonly string[] Wood = Interior.WoodRamp;
    public static readonly string[] Cloth = Interior.ClothRamp;
    public static readonly string[] Stone = { " ", ".", "·", ":", "∙", ";", "▒" };
    public static readonly string[] Flame = { " ", ".", "'", "'^", ")(", "(){}", "{}#", "#%" };
    public static readonly string[] Dark = { " ", " ", ".", "·", ":" };
    public static readonly string[] Wheat = { " ", ".", ",", "'", ";", "|", "ψ", "¥" };
    public static readonly string[] Leafy = { " ", ".", "∙", "o", "ø", "◎", "@" };
    public static readonly string[] Stubble = { " ", ".", ",", "'", ":", "¦", "|" };
    public static readonly string[] Shoots = { " ", ".", ",", "'", "ı", "|", "ψ" };
    public static readonly string[] Vine = { " ", ".", ":", "¦", "%", "&", "♣" };
    public static readonly string[] Crystal = { " ", ".", "'", "^", "◊", "♦", "◆" };
}
