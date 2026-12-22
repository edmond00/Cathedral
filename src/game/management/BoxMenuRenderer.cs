using OpenTK.Mathematics;
using Cathedral.Terminal;
using Cathedral.Terminal.Utils;

namespace Cathedral.Game.Management;

/// <summary>
/// What the menus opened from a place share: one centred, bordered black box, transparent round it so
/// the world stays visible behind, and the colours that make trade, work, gathering and crafting read
/// as one family. ESC is not handled by any of them — the launcher opens the pause menu.
/// </summary>
public abstract class BoxMenuRenderer
{
    protected static readonly Vector4 Outside  = Config.Colors.Transparent;   // world shows through
    protected static readonly Vector4 Bg       = Config.Colors.Black;
    protected static readonly Vector4 Border   = Config.Colors.DarkYellowGrey;
    protected static readonly Vector4 Title    = Config.Colors.BrightYellow;
    protected static readonly Vector4 Label    = Config.Colors.MediumGray60;
    protected static readonly Vector4 Value    = Config.Colors.LightGray75;
    protected static readonly Vector4 Sep      = Config.Colors.DarkGray35;
    protected static readonly Vector4 Disabled = Config.Colors.DarkGray40;
    protected static readonly Vector4 RowHovBg = Config.Colors.DarkGray20;
    protected static readonly Vector4 BtnFg    = Config.TravelUI.ClearButtonTextColor;
    protected static readonly Vector4 BtnBg    = Config.TravelUI.ClearButtonBackgroundColor;
    protected static readonly Vector4 BtnHovFg = Config.TravelUI.ClearButtonHoverTextColor;
    protected static readonly Vector4 BtnHovBg = Config.TravelUI.ClearButtonHoverBackgroundColor;
    protected static readonly Vector4 OkFg     = Config.TravelUI.TravelButtonTextColor;
    protected static readonly Vector4 OkBg     = Config.TravelUI.TravelButtonBackgroundColor;
    protected static readonly Vector4 OkHovBg  = Config.TravelUI.TravelButtonHoverBackgroundColor;

    protected readonly TerminalHUD _terminal;
    private readonly int _boxW;

    // Box geometry, computed by DrawBox each Render and reused by hit-testing.
    protected int _boxX, _boxY, _boxH;
    protected int _hoverX = -1, _hoverY = -1;

    /// <summary>Set once the player leaves the menu.</summary>
    public bool IsComplete { get; protected set; }

    protected BoxMenuRenderer(TerminalHUD terminal, int boxWidth)
    {
        _terminal = terminal;
        _boxW     = boxWidth;
    }

    /// <summary>Fills and frames the centered box; <paramref name="innerRows"/> excludes the borders.</summary>
    protected void DrawBox(int innerRows)
    {
        _boxH = innerRows + 2;
        _boxX = Math.Max(0, (_terminal.Width  - _boxW) / 2);
        _boxY = Math.Max(0, (_terminal.Height - _boxH) / 2);

        _terminal.FillRect(_boxX, _boxY, _boxW, _boxH, ' ', Value, Bg);
        _terminal.DrawBox(_boxX, _boxY, _boxW, _boxH, BoxStyle.Single, Border, Bg);
    }

    /// <summary>Section rule with one blank row of breathing room either side; advances <paramref name="y"/> past all three.</summary>
    protected void DrawSectionBreak(ref int y, string? caption = null)
    {
        y++;                        // blank above
        DrawSeparator(y++, caption);
        y++;                        // blank below
    }

    /// <summary>Horizontal rule across the box, optionally with a centered caption.</summary>
    protected void DrawSeparator(int y, string? caption = null)
    {
        for (int x = _boxX + 1; x < _boxX + _boxW - 1; x++)
            _terminal.SetCell(x, y, '─', Sep, Bg);
        _terminal.SetCell(_boxX, y,             '├', Border, Bg);
        _terminal.SetCell(_boxX + _boxW - 1, y, '┤', Border, Bg);
        if (caption != null)
            CenteredInBox(y, $" {caption} ", Label, Bg);
    }

    protected void CenteredInBox(int y, string text, Vector4 fg, Vector4 bg)
    {
        if (text.Length == 0) return;
        _terminal.Text(_boxX + (_boxW - text.Length) / 2, y, text, fg, bg);
    }

    /// <summary>Whether the pointer is on row <paramref name="y"/>, from <paramref name="x0"/> up to <paramref name="x1"/>.</summary>
    protected bool Hovers(int y, int x0, int x1) => _hoverY == y && _hoverX >= x0 && _hoverX < x1;

    protected static string Truncate(string s, int max) =>
        s.Length <= max ? s : (max <= 1 ? s.Substring(0, Math.Max(0, max)) : s.Substring(0, max - 1) + "…");
}
