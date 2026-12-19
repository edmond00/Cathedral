using Cathedral.Terminal;
using OpenTK.Mathematics;

namespace Cathedral.Game;

/// <summary>
/// The location map as it stood when a menu opened over it — a conversation, a trade, the crafting
/// bench, work, gathering — darkened, and drawn wherever the menu leaves the terminal transparent.
///
/// <para>The narration fills the screen and the world is not drawn behind it, so a menu opened from
/// it is a window over the map, not over the world: its padding and margins, which are transparent
/// cells, would otherwise show the black of an undrawn world. The map is captured once, on the
/// change of mode, from a frame drawn for the purpose with nothing over it; it does not move while
/// the menu is up, because nothing on it can.</para>
/// </summary>
public sealed class MapBackdrop
{
    // How dark the map lies under a menu: as dark as under a box of the narration's own.
    private const float Shade = 0.38f;

    private readonly int _w, _h;
    private readonly char[] _g;
    private readonly Vector4[] _fg, _bg;

    private MapBackdrop(int w, int h)
    {
        _w = w; _h = h;
        _g = new char[w * h];
        _fg = new Vector4[w * h];
        _bg = new Vector4[w * h];
    }

    /// <summary>What the terminal shows now, darkened.</summary>
    public static MapBackdrop Capture(TerminalHUD terminal)
    {
        var view = terminal.View;
        var backdrop = new MapBackdrop(view.Width, view.Height);
        for (int y = 0; y < view.Height; y++)
            for (int x = 0; x < view.Width; x++)
            {
                var cell = view[x, y];
                int i = y * view.Width + x;
                backdrop._g[i] = cell.Character;
                backdrop._fg[i] = Dark(cell.TextColor);
                // A cell the map left transparent is black under a menu: the world is not drawn.
                backdrop._bg[i] = cell.BackgroundColor.W < 0.01f ? new Vector4(0, 0, 0, 1) : Dark(cell.BackgroundColor);
            }
        return backdrop;
    }

    private static Vector4 Dark(Vector4 c) => new(c.X * Shade, c.Y * Shade, c.Z * Shade, c.W);

    /// <summary>
    /// Puts the map into every cell the menu left transparent and blank — what would show the world.
    /// A cell the menu drew anything in is left as it is.
    /// </summary>
    public void Under(TerminalHUD terminal)
    {
        var view = terminal.View;
        int w = System.Math.Min(_w, view.Width), h = System.Math.Min(_h, view.Height);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var cell = view[x, y];
                if (cell.BackgroundColor.W >= 0.01f) continue;
                if (cell.Character != ' ' && cell.TextColor.W >= 0.01f) continue;
                int i = y * _w + x;
                terminal.SetCell(x, y, _g[i], _fg[i], _bg[i]);
            }
    }
}
