using System;
using Cathedral.Terminal;
using OpenTK.Mathematics;

namespace Cathedral.Game.AreaArt;

/// <summary>
/// Puts an area picture on the terminal: in its own cells at <see cref="AreaPictures.Scale"/> 1,
/// in the half cells of <see cref="TerminalHUD.Fine"/> at 2 (twice the definition in the same
/// room). Everything that lays a picture out (the scene box, the time box) sizes it by
/// <see cref="CellsW"/> and <see cref="CellsH"/>, the main cells it covers, never by the picture's
/// own width and height.
/// </summary>
public static class PictureCells
{
    /// <summary>How many main cells wide <paramref name="art"/> is drawn.</summary>
    public static int CellsW(Art art) => (art.W + AreaPictures.Scale - 1) / AreaPictures.Scale;

    /// <summary>How many main cells high <paramref name="art"/> is drawn.</summary>
    public static int CellsH(Art art) => (art.H + AreaPictures.Scale - 1) / AreaPictures.Scale;

    /// <summary>
    /// Draws the first <paramref name="shown"/> cells of <paramref name="art"/> (in reading order) with
    /// its top-left at main cell (<paramref name="x"/>, <paramref name="y"/>); the rest is
    /// <paramref name="ground"/>. <paramref name="from"/> picks, per cell index, which picture that cell
    /// is taken from (the time box's dissolve between two hours); the same size as
    /// <paramref name="art"/>, or <paramref name="art"/> itself when null.
    /// </summary>
    public static void Draw(TerminalHUD t, Art art, int x, int y, int shown, Vector4 ground, Func<int, Art>? from = null)
    {
        int s = AreaPictures.Scale;
        if (s <= 1)
        {
            for (int k = 0; k < art.W * art.H; k++)
            {
                if (k >= shown) { t.SetCell(x + k % art.W, y + k / art.W, ' ', ground, ground); continue; }
                var a = from?.Invoke(k) ?? art;
                t.SetCell(x + k % art.W, y + k / art.W, a.G[k], AreaPictures.ToColor(a.Fg[k]), AreaPictures.ToColor(a.Bg[k]));
            }
            return;
        }

        // The half cells: (2x, 2y) is the top-left quarter of main cell (x, y).
        var fine = t.Fine;
        int w = CellsW(art), h = CellsH(art);
        for (int j = 0; j < h * 2; j++)
        for (int i = 0; i < w * 2; i++)
        {
            int k = j * art.W + i;
            if (i >= art.W || j >= art.H || k >= shown) { fine.SetCell(x * 2 + i, y * 2 + j, ' ', ground, ground); continue; }
            var a = from?.Invoke(k) ?? art;
            fine.SetCell(x * 2 + i, y * 2 + j, a.G[k], AreaPictures.ToColor(a.Fg[k]), AreaPictures.ToColor(a.Bg[k]));
        }

        // Each main cell under it keeps a glyph of its own (what `dump` reads: the first of its four
        // half cells that is not blank), then lets the half cells show through.
        for (int j = 0; j < h; j++)
        for (int i = 0; i < w; i++)
        {
            char g = ' ';
            Vector4 fg = ground, bg = ground;
            for (int q = 0; q < 4 && g == ' '; q++)
            {
                var c = fine[(x + i) * 2 + q % 2, (y + j) * 2 + q / 2];
                if (q == 0) bg = c.BackgroundColor;
                if (c.Character != ' ') { g = c.Character; fg = c.TextColor; }
            }
            t.SetCell(x + i, y + j, g, fg, bg);
            t.MarkFine(x + i, y + j);
        }
    }

    private static readonly Vector4 Ground = new(0f, 0f, 0f, 1f);

    /// <summary>
    /// Draws <paramref name="art"/> in the half cells of <see cref="TerminalHUD.Fine"/> whatever
    /// <see cref="AreaPictures.Scale"/> is, its top-left at main cell (<paramref name="x"/>,
    /// <paramref name="y"/>), every colour passed through <paramref name="tone"/>: a picture brought
    /// down to a vignette (<see cref="MindPictures.Vignette"/>), which is made for the half cells as a
    /// card's strip is. Its main cells keep a glyph each for <c>dump</c>, as <see cref="Draw"/>'s do.
    /// </summary>
    public static void DrawHalves(TerminalHUD t, Art art, int x, int y, Func<Vector4, Vector4> tone)
    {
        var fine = t.Fine;
        int w = (art.W + 1) / 2, h = (art.H + 1) / 2;
        for (int j = 0; j < h * 2; j++)
        for (int i = 0; i < w * 2; i++)
        {
            if (i >= art.W || j >= art.H) { fine.SetCell(x * 2 + i, y * 2 + j, ' ', Ground, Ground); continue; }
            int k = j * art.W + i;
            fine.SetCell(x * 2 + i, y * 2 + j, art.G[k], tone(AreaPictures.ToColor(art.Fg[k])), tone(AreaPictures.ToColor(art.Bg[k])));
        }
        for (int j = 0; j < h; j++)
        for (int i = 0; i < w; i++)
        {
            char g = ' ';
            Vector4 fg = Ground, bg = Ground;
            for (int q = 0; q < 4 && g == ' '; q++)
            {
                var c = fine[(x + i) * 2 + q % 2, (y + j) * 2 + q / 2];
                if (q == 0) bg = c.BackgroundColor;
                if (c.Character != ' ') { g = c.Character; fg = c.TextColor; }
            }
            t.SetCell(x + i, y + j, g, fg, bg);
            t.MarkFine(x + i, y + j);
        }
    }
}
