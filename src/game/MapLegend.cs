using System.Collections.Generic;
using OpenTK.Mathematics;
using Cathedral.Terminal;

namespace Cathedral.Game;

/// <summary>
/// What every symbol on a location's map means, in a few words each: drawn at the top of the main
/// menu when it is opened over a narration, where the map is what the player just left. Two
/// columns: what stands in a place, and what a mind has made of it.
/// </summary>
public static class MapLegend
{
    private readonly record struct Entry(string Glyphs, Vector4 Ink, string Text);

    private static readonly Vector4 Gold = Config.Colors.GoldYellow;
    private static readonly Vector4 Grey = Config.Colors.LightGray75;
    private static readonly Vector4 Purple = Config.Colors.LightPurple;

    private static readonly Entry[] Place =
    {
        new($"{Config.GlyphSphere.ProtagonistChar}", Gold, "you; a click folds your tree"),
        new($"{Config.Symbols.MapThing}", Gold, "a thing to look at"),
        new($"{Config.Symbols.MapPerson}", Gold, "a person to look at"),
        new($"{Config.Symbols.MapHostile}", Purple, "somebody hostile"),
        new($"{Config.Symbols.MapWay}", Gold, "a way on, to look at"),
        new("D S P C", Gold, "door, stair, path, cliff"),
        new("W X ^ I", Gold, "water, crossing, climb, slip-in"),
        new($"{Config.Symbols.MapContent}", Gold, "something it holds"),
        new("•", Grey, "observed: its root runs to you"),
        new($"{Config.Symbols.MapThing}3", Gold, "three more of the kind"),
        new($"{Config.Symbols.MapScene}", Gold, "the scene of the place, again"),
        new($"{LocationMap.ExitGlyph}", Gold, "leave the place"),
    };

    private static readonly Entry[] Mind =
    {
        new($"{Config.Symbols.MapThink}", Gold, "think of an act on it"),
        new($"{Config.Symbols.MapSpeak}", Gold, "speak of it to a companion"),
        new($"{Config.Symbols.MapThought}", Grey, "a thought written"),
        new($"{Config.Symbols.MapMeans}", Gold, "a mind to carry the act out"),
        new($"{Config.Symbols.MapTool}", Gold, "an implement to use for it"),
        new($"{Config.Symbols.DifficultyGlyphs[0]}{Config.Symbols.DifficultyGlyphs[1]}{Config.Symbols.DifficultyGlyphs[2]}", Gold, "an act: the sixes it needs"),
        new($"{Config.Symbols.AutomaticDifficultyGlyph}", Gold, "an act that cannot fail"),
        new($"{Config.Symbols.MapSuccess}", Gold, "it succeeded"),
        new($"{Config.Symbols.MapFailure}", Purple, "it failed"),
        new($"{Config.Symbols.MapRefusal}", Purple, "a mind refused"),
        new($"{Config.Symbols.MapEmotion} {Config.Symbols.MapDialogue}", Grey, "a feeling stirred; a talk held"),
        new($"{Config.Symbols.MapFolded}", Gold, "folded: there is more"),
    };

    /// <summary>The rows the legend takes, from its title to its last line.</summary>
    public const int Rows = 18;

    /// <summary>Draws the legend from row <paramref name="top"/>, centred on the terminal.</summary>
    public static void Draw(TerminalHUD t, int top)
    {
        var bg = Config.Colors.Black;
        t.CenteredText(top, "─ ·  T H E   M A P  · ─", Config.Colors.MediumGray60, bg);

        const int colW = 46, gap = 2, glyphW = 9;
        int left = (t.Width - (2 * colW + gap)) / 2;
        Column(t, left, top + 2, "IN A PLACE", Place, colW, glyphW);
        Column(t, left + colW + gap, top + 2, "WHAT A MIND MADE OF IT", Mind, colW, glyphW);

        // How the colours read, on the last line: a sample of the clickable ground first.
        int y = top + 4 + System.Math.Max(Place.Length, Mind.Length) + 1;
        const string tail = " a click acts   · purple: danger, loss   · grey: a record, out of reach";
        int x = (t.Width - (3 + tail.Length)) / 2;
        t.SetCell(x, y, ' ', Config.Colors.BrightYellow, Config.Colors.DarkYellow);
        t.SetCell(x + 1, y, Config.Symbols.MapThing, Config.Colors.BrightYellow, Config.Colors.DarkYellow);
        t.SetCell(x + 2, y, ' ', Config.Colors.BrightYellow, Config.Colors.DarkYellow);
        t.Text(x + 3, y, tail, Config.Colors.MediumGray60, bg);
    }

    private static void Column(TerminalHUD t, int x, int y, string title, IReadOnlyList<Entry> entries, int width, int glyphW)
    {
        var bg = Config.Colors.Black;
        t.Text(x, y, title, Config.Colors.MediumGray50, bg);
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            int row = y + 2 + i;
            t.Text(x + glyphW - e.Glyphs.Length - 1, row, e.Glyphs, e.Ink, bg);
            var text = e.Text.Length > width - glyphW ? e.Text[..(width - glyphW)] : e.Text;
            t.Text(x + glyphW, row, text, Config.Colors.LightGray75, bg);
        }
    }
}
