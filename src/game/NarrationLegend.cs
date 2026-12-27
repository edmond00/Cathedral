using OpenTK.Mathematics;
using Cathedral.Terminal;
using Cathedral.Terminal.Utils;
using Cathedral.Game.Narrative.Routines;

namespace Cathedral.Game;

/// <summary>
/// The legend of the narration's map: a cartouche in the map's bottom-left corner, as an old map
/// keeps its legend, holding every symbol with one word each. It is drawn in inks that sit under the
/// map's own — a dim gold glyph, a dark grey word, a dark frame — so the cards and what a click acts
/// on stay what the eye finds first. The letters a way wears once known (D, S, P…) are not in it:
/// they are read on the line itself, and the pointer's label says what each is.
/// <para>It lies over the map, and the pointer over it is over nothing of the map: what it covers
/// is neither pointed at nor clicked until the map is panned. The foot of the map is mostly empty —
/// the trees grow upward.</para>
/// </summary>
public static class NarrationLegend
{
    /// <summary>One symbol and its word. <paramref name="Plate"/>: drawn as the map draws it, a dark
    /// letter on a yellow plate (a routine's icon), in the legend's own dimmer yellow.</summary>
    private readonly record struct Entry(string Glyph, string Word, bool Purple = false, bool Plate = false);

    private static readonly Vector4 GlyphInk  = new(0.46f, 0.42f, 0.17f, 1f);
    private static readonly Vector4 PurpleInk = new(0.40f, 0.23f, 0.48f, 1f);
    private static readonly Vector4 WordInk   = new(0.34f, 0.34f, 0.32f, 1f);
    private static readonly Vector4 TitleInk  = new(0.42f, 0.40f, 0.34f, 1f);
    private static readonly Vector4 OrnInk    = new(0.30f, 0.28f, 0.22f, 1f);
    private static readonly Vector4 FrameInk  = new(0.26f, 0.25f, 0.22f, 1f);
    private static readonly Vector4 Ground    = new(0.045f, 0.042f, 0.040f, 1f);

    // What stands in a place, then what a mind made of it; read down the columns.
    private static readonly Entry[] Entries =
    {
        new($"{Config.GlyphSphere.ProtagonistChar}", "you"),
        new($"{Config.Symbols.MapThing}", "thing"),
        new($"{Config.Symbols.MapPerson}", "person"),
        new($"{Config.Symbols.MapHostile}", "foe", true),
        new($"{Config.Symbols.MapWay}", "way"),
        new($"{Config.Symbols.MapContent}", "held"),
        new("•", "seen"),
        new($"{Config.Symbols.MapScene}", "scene"),
        new($"{Config.Symbols.MapPeriod(Cathedral.Game.Narrative.TimePeriod.Afternoon)}", "hour"),
        new($"{RoutineCategory.Buy.Icon()}", "routine", Plate: true),
        new($"{LocationMap.ExitGlyph}", "leave"),
        new($"{Config.Symbols.MapThink}", "think"),
        new($"{Config.Symbols.MapWill}", "want"),
        new($"{Config.Symbols.MapSpeak}", "speak"),
        new($"{Config.Symbols.MapThought}", "text"),
        new($"{Config.Symbols.MapMeans}", "means"),
        new($"{Config.Symbols.MapTool}", "tool"),
        new($"{Config.Symbols.DifficultyGlyphs[0]}", "act"),
        new($"{Config.Symbols.AutomaticDifficultyGlyph}", "sure"),
        new($"{Config.Symbols.MapSuccess}", "won"),
        new($"{Config.Symbols.MapFailure}", "lost", true),
        new($"{Config.Symbols.MapRefusal}", "refused", true),
        new($"{Config.Symbols.MapEmotion}", "felt"),
        new($"{Config.Symbols.MapDialogue}", "talk"),
        new($"{Config.Symbols.MapFolded}", "more"),
    };

    private const int Cols = 4, ColW = 11;
    private static int RowsOf => (Entries.Length + Cols - 1) / Cols;

    /// <summary>The cells the cartouche takes, its foot on <paramref name="mapBottom"/>.</summary>
    public static (int X, int Y, int W, int H) Rect(int left, int mapBottom)
    {
        int w = Cols * ColW + 3, h = RowsOf + 2;
        return (left - 2, mapBottom - h + 1, w, h);
    }

    /// <summary>Whether (<paramref name="x"/>, <paramref name="y"/>) is a cell of the cartouche
    /// drawn in the last frame: the pointer there is over the legend, and over nothing of the map.</summary>
    public static bool Under(int x, int y)
        => Drawn is { } d && x >= d.X && y >= d.Y && x < d.X + d.Cells.GetLength(0) && y < d.Y + d.Cells.GetLength(1);

    /// <summary>Draws the cartouche at the map's foot on the left.</summary>
    public static void Draw(TerminalHUD t, int left, int mapBottom)
    {
        var (x0, y0, w, h) = Rect(left, mapBottom);
        t.FillRect(x0, y0, w, h, ' ', WordInk, Ground);
        t.DrawBox(x0, y0, w, h, BoxStyle.Double, FrameInk, Ground);
        t.SetCell(x0, y0, '❦', OrnInk, Ground);
        t.SetCell(x0 + w - 1, y0 + h - 1, '❦', OrnInk, Ground);
        const string title = " ❧ legenda ☙ ";
        Put(t, x0 + (w - title.Length) / 2, y0, title, TitleInk);
        int rows = RowsOf;
        for (int i = 0; i < Entries.Length; i++)
        {
            var e = Entries[i];
            int x = x0 + 2 + (i / rows) * ColW, y = y0 + 1 + i % rows;
            if (e.Plate) t.SetCell(x, y, e.Glyph[0], Ground, GlyphInk);
            else Put(t, x, y, e.Glyph, e.Purple ? PurpleInk : GlyphInk);
            Put(t, x + 2, y, e.Word, WordInk);
        }
        var cells = new (char C, Vector4 Fg, Vector4 Bg)[w, h];
        for (int dy = 0; dy < h; dy++)
            for (int dx = 0; dx < w; dx++)
            {
                var cell = t[x0 + dx, y0 + dy];
                cells[dx, dy] = (cell.Character, cell.TextColor, cell.BackgroundColor);
            }
        Drawn = (x0, y0, cells);
    }

    /// <summary>
    /// The cells the legend wrote in the last frame that drew it, as written: what a script's
    /// <c>expect</c> leaves out of the screen it scans, since a glyph asserted on the map (a ① or a ⊘)
    /// would otherwise always be found in the key. A cell a box has since written over is the box's,
    /// and is read. Null when the last narration frame did not draw it.
    /// </summary>
    public static (int X, int Y, (char C, Vector4 Fg, Vector4 Bg)[,] Cells)? Drawn { get; private set; }

    /// <summary>Not drawn this frame: a box holds the map, or the blackout.</summary>
    public static void Forget() => Drawn = null;

    /// <summary>Whether the cell at (x, y) still holds what the legend wrote there, glyph and inks:
    /// a box written over it in other inks is the box's, even where a letter falls on a letter.</summary>
    public static bool Holds(int x, int y, char c, Vector4 fg, Vector4 bg)
    {
        if (Drawn is not { } d) return false;
        int dx = x - d.X, dy = y - d.Y;
        if (dx < 0 || dy < 0 || dx >= d.Cells.GetLength(0) || dy >= d.Cells.GetLength(1)) return false;
        var was = d.Cells[dx, dy];
        return was.C == c && was.Fg == fg && was.Bg == bg;
    }

    // Every character, spaces included: Text leaves what was under a space.
    private static void Put(TerminalHUD t, int x, int y, string s, Vector4 fg)
    {
        for (int i = 0; i < s.Length; i++) t.SetCell(x + i, y, s[i], fg, Ground);
    }
}
