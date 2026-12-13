#nullable disable
namespace Cathedral.Game.AreaArt;

/// <summary>
/// Hand-made templates for furniture, nine-sliced by Canvas.Prop so each stretches to the size the
/// generator asks for. A row is (left cap, fill pattern, right cap); a backquote is a hole.
/// </summary>
public static class Props
{
    /// <summary>The drawn weight of a glyph: lines and rails bright, fills dimmer, a space dark.</summary>
    public static float Shade(char ch) => ch switch
    {
        ' ' => 0.15f,
        '◘' or '♦' => 1f,
        '(' or ')' or 'o' => 0.85f,
        '|' or '/' or '\\' or '_' or '-' or '.' or '\'' or '‾' => 0.75f,
        '=' or '═' or '║' or '~' => 0.6f,
        '▌' or '▐' or '▄' => 0.45f,
        ':' or '·' => 0.4f,
        _ => 0.65f,
    };

    public static readonly Func<char, int, int, float> Plain = (ch, i, j) => Shade(ch);

    // A headboard of turned posts with spindles between two rails.
    public static readonly string[][] Headboard =
    {
        new[] { " ()", " ", "() " },
        new[] { " ||", "_", "|| " },
        new[] { " ||", " |", "|| " },
        new[] { " ||", "═", "|| " },
    };
    public const int HeadboardMid = 2;

    public static readonly string[][] Pillow =
    {
        new[] { " .-", "~", "-. " },
        new[] { "(", " ", ")" },
        new[] { " '", "-", "' " },
    };

    // The footboard, over the blanket's hem: posts, a rail, and the bed's feet.
    public static readonly string[][] Footboard =
    {
        new[] { "()", "`", "()" },
        new[] { "||", "═", "||" },
        new[] { "||", "-", "||" },
        new[] { "||", "`", "||" },
        new[] { "‾‾", "`", "‾‾" },
    };
    public const int FootboardMid = 3;

    public static readonly string[][] Stool =
    {
        new[] { ".", "-", "." },
        new[] { "'", "-", "'" },
        new[] { " /", "`", "\\ " },
        new[] { "/", "`", "\\" },
    };

    public static readonly string[][] Chest =
    {
        new[] { " ", "_", " " },
        new[] { "/", "═", "\\" },
        new[] { "|▌", " ", "▐|" },
        new[] { "|▌", "_", "▐|" },
    };
    public const int ChestMid = 2;

    // A baker's table: a thick top, square legs, feet.
    public static readonly string[][] Table =
    {
        new[] { " ", "_", " " },
        new[] { "[", "=", "]" },
        new[] { " ||", "`", "|| " },
        new[] { " ‾‾", "`", "‾‾ " },
    };
    public const int TableMid = 2;

    // ── Furniture and fittings for the shared interior kit ──

    public static readonly string[][] Bench =
    {
        new[] { "_", "_", "_" },
        new[] { "|", "=", "|" },
        new[] { "|", "`", "|" },
    };

    public static readonly string[][] Barrel =
    {
        new[] { " _", "_", "_ " },
        new[] { "(", "=", ")" },
        new[] { "|", " ", "|" },
        new[] { "(", "=", ")" },
        new[] { " ‾", "‾", "‾ " },
    };
    public const int BarrelMid = 2;

    public static readonly string[][] Sack =
    {
        new[] { " ", ")", " " },
        new[] { "/", " ", "\\" },
        new[] { "(", " ", ")" },
        new[] { " ‾", "‾", "‾ " },
    };

    public static readonly string[][] Crate =
    {
        new[] { "┌", "─", "┐" },
        new[] { "│", "╳", "│" },
        new[] { "└", "─", "┘" },
    };

    public static readonly string[][] Shelf =
    {
        new[] { "╤", "═", "╤" },
        new[] { "│", "`", "│" },
    };

    public static readonly string[][] Counter =
    {
        new[] { "_", "_", "_" },
        new[] { "[", "=", "]" },
        new[] { "|", "▒", "|" },
        new[] { "|", "_", "|" },
    };
    public const int CounterMid = 2;

    public static readonly string[][] Anvil =
    {
        new[] { "_", "_", "__" },
        new[] { "\\", "#", "/‾" },
        new[] { " ", "▐", " " },
        new[] { "/", "▄", "\\" },
    };

    public static readonly string[][] Vat =
    {
        new[] { " .", "-", ". " },
        new[] { "(", "~", ")" },
        new[] { "|", "=", "|" },
        new[] { "\\", "_", "/" },
    };
    public const int VatMid = 2;

    public static readonly string[][] Loom =
    {
        new[] { "╥", "═", "╥" },
        new[] { "║", "│", "║" },
        new[] { "║", "#", "║" },
        new[] { "╨", "═", "╨" },
    };
    public const int LoomMid = 1;

    public static readonly string[][] Bunk =
    {
        new[] { "┬", "─", "┬" },
        new[] { "│", "▄", "│" },
        new[] { "├", "─", "┤" },
        new[] { "│", "▄", "│" },
        new[] { "┴", "`", "┴" },
    };

    public static readonly string[][] Pew =
    {
        new[] { "╓", "─", "╖" },
        new[] { "║", "=", "║" },
        new[] { "╙", "`", "╜" },
    };

    public static readonly string[][] Altar =
    {
        new[] { " ", "†", " " },
        new[] { "_", "_", "_" },
        new[] { "[", "▒", "]" },
        new[] { "[", "_", "]" },
    };
    public const int AltarMid = 2;

    public static readonly string[][] Bookcase =
    {
        new[] { "┌", "─", "┐" },
        new[] { "│", "▌║▐|", "│" },
        new[] { "├", "─", "┤" },
        new[] { "└", "─", "┘" },
    };
    public const int BookcaseMid = 1;
    public const int BookcaseMidEnd = 3;

    public static readonly string[][] Desk =
    {
        new[] { "_", "_", "_" },
        new[] { "|", "▒", "|" },
        new[] { "|", "`", "|" },
    };

    public static readonly string[][] Tub =
    {
        new[] { "(", "~", ")" },
        new[] { " \\", "_", "/ " },
    };

    public static readonly string[][] Cauldron =
    {
        new[] { " ", "~", " " },
        new[] { "(", "▒", ")" },
        new[] { " ‾", "‾", "‾ " },
    };

    public static readonly string[][] Cupboard =
    {
        new[] { "╔", "═", "╗" },
        new[] { "║", " ", "║" },
        new[] { "╟", "─", "╢" },
        new[] { "║", " ", "║" },
        new[] { "╚", "═", "╝" },
    };
    public const int CupboardMid = 1;

    public static readonly string[][] Rack =
    {
        new[] { "┬", "─", "┬" },
        new[] { "│", "/|\\", "│" },
        new[] { "┴", "─", "┴" },
    };

    public static readonly string[][] Stall =
    {
        new[] { "/", "\\/", "\\" },
        new[] { "‾", "‾", "‾" },
        new[] { "|", "`", "|" },
        new[] { "[", "o∙o", "]" },
        new[] { "|", "_", "|" },
    };
    public const int StallMid = 2;

    public static readonly string[][] Boat =
    {
        new[] { "\\", "_", "/" },
        new[] { " \\", "_", "/ " },
    };

    public static readonly string[][] Trough =
    {
        new[] { "\\", "~", "/" },
        new[] { " ‾", "‾", "‾ " },
    };

    public static readonly string[][] Hay =
    {
        new[] { " .", "'", ". " },
        new[] { "(", "/", ")" },
        new[] { "(", "/", ")" },
    };
}
