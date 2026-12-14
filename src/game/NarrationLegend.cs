using System.Collections.Generic;
using System.Linq;
using OpenTK.Mathematics;
using Cathedral.Terminal;
using Cathedral.Terminal.Utils;

namespace Cathedral.Game;

/// <summary>
/// The legend of the narration's map, drawn on the narration screen itself in a few dim words: what
/// each symbol is, a word each, in inks that sit under the map's own (a dim gold glyph, a dark grey
/// word) so the cards and what a click acts on stay what the eye finds first. Four designs are on
/// trial (<c>--legend-style</c>): <c>rules</c> writes it into the two horizontal rules of the screen,
/// <c>cartouche</c> in a framed box in the map's corner, <c>ribbon</c> on two rows at the map's foot,
/// <c>context</c> on the status row, naming only the symbols on screen now.
/// </summary>
public static class NarrationLegend
{
    private readonly record struct Entry(string Glyph, string Word, bool Purple = false);

    // Dim inks: under the map's gold and grey, never competing with them.
    private static readonly Vector4 GlyphInk  = new(0.50f, 0.45f, 0.18f, 1f);
    private static readonly Vector4 PurpleInk = new(0.42f, 0.24f, 0.50f, 1f);
    private static readonly Vector4 WordInk   = new(0.34f, 0.34f, 0.32f, 1f);
    private static readonly Vector4 TitleInk  = new(0.42f, 0.40f, 0.34f, 1f);
    private static readonly Vector4 OrnInk    = new(0.30f, 0.28f, 0.22f, 1f);
    private static readonly Vector4 FrameInk  = new(0.26f, 0.25f, 0.22f, 1f);

    private static readonly Entry[] Place =
    {
        new($"{Config.GlyphSphere.ProtagonistChar}", "you"),
        new($"{Config.Symbols.MapThing}", "thing"),
        new($"{Config.Symbols.MapPerson}", "person"),
        new($"{Config.Symbols.MapHostile}", "foe", true),
        new($"{Config.Symbols.MapWay}", "way"),
        new($"{Config.Symbols.MapContent}", "held"),
        new("•", "seen"),
        new($"{Config.Symbols.MapScene}", "scene"),
        new($"{LocationMap.ExitGlyph}", "leave"),
    };

    // The letters a way known wears.
    private static readonly Entry[] Ways =
    {
        new("D", "door"), new("S", "stair"), new("P", "path"), new("C", "cliff"),
        new("W", "water"), new("X", "ford"), new("^", "climb"), new("I", "slip"),
    };

    private static readonly Entry[] Mind =
    {
        new($"{Config.Symbols.MapThink}", "think"),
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

    public static string Style => Config.Debug.LegendStyle;
    public static bool On => Style is "rules" or "cartouche" or "ribbon" or "context";

    /// <summary>Draws the legend in the style on trial. <paramref name="mapTop"/>..<paramref name="mapBottom"/>
    /// are the map's rows, <paramref name="ruleTop"/> and <paramref name="ruleBottom"/> the screen's
    /// two horizontal rules, <paramref name="statusY"/> the status row.</summary>
    public static void Draw(TerminalHUD t, int left, int right, int ruleTop, int mapTop, int mapBottom,
                            int ruleBottom, int statusY, Vector4 ground)
    {
        switch (Style)
        {
            case "rules":     Rules(t, 1, t.Width - 1, ruleTop, ruleBottom, ground); break;
            case "cartouche": Cartouche(t, left, mapBottom, ground); break;
            case "ribbon":    Ribbon(t, left, right, mapBottom, ground); break;
            case "context":   Context(t, left, right, mapTop, mapBottom, statusY, ground); break;
        }
    }

    // ── A. Inscribed in the rules ─────────────────────────────────────────────

    // The two rules of the screen carry it, as the frame of an old map carries its scale: what
    // stands in a place on the rule under the header, what a mind made of it on the rule over the
    // status row. Costs no row.
    private static void Rules(TerminalHUD t, int left, int right, int top, int bottom, Vector4 bg)
    {
        Inscribe(t, left, right, top, Place.Concat(new[] { new Entry("DSPCWX^I", "ways") }).ToArray(), bg);
        // The rule is too short for all of them: the rarest go (sure, felt, more).
        Inscribe(t, left, right, bottom, Mind.Where(e => e.Word is not ("sure" or "felt" or "more")).ToArray(), bg);
    }

    private static void Inscribe(TerminalHUD t, int left, int right, int y, Entry[] entries, Vector4 bg)
    {
        int width = Width(entries, 1, 2);
        int x = left + (right - left - (width + 6)) / 2;
        Put(t, x, y, "╡❦ ", OrnInk, bg);
        x += 3;
        x = Run(t, x, y, entries, 1, 2, bg);
        Put(t, x, y, " ❦╞", OrnInk, bg);
    }

    // ── B. A cartouche in the map's corner ────────────────────────────────────

    // A framed box at the map's foot on the left, as an old map keeps its legend in a corner: a
    // title on its top edge, the symbols in four columns, the kinds of way on its last row.
    private static void Cartouche(TerminalHUD t, int left, int mapBottom, Vector4 bg)
    {
        var all = Place.Concat(Mind).ToArray();
        const int cols = 4, colW = 11;
        int rows = (all.Length + cols - 1) / cols;
        int w = cols * colW + 3, h = rows + 4;
        int x0 = left - 2, y0 = mapBottom - h + 1;
        var ink = new Vector4(0.045f, 0.042f, 0.040f, 1f);
        t.FillRect(x0, y0, w, h, ' ', WordInk, ink);
        t.DrawBox(x0, y0, w, h, BoxStyle.Double, FrameInk, ink);
        t.SetCell(x0, y0, '❦', OrnInk, ink);
        t.SetCell(x0 + w - 1, y0 + h - 1, '❦', OrnInk, ink);
        const string title = " ❧ legenda ☙ ";
        Put(t, x0 + (w - title.Length) / 2, y0, title, TitleInk, ink);
        for (int i = 0; i < all.Length; i++)
        {
            int c = i / rows, r = i % rows;
            Pair(t, x0 + 2 + c * colW, y0 + 1 + r, all[i], ink);
        }
        int wy = y0 + h - 2;
        Put(t, x0 + 2, wy, "DSPCWX^I", GlyphInk, ink);
        Put(t, x0 + 11, wy, "door stair path cliff water…", WordInk, ink);
    }

    // ── C. A ribbon at the map's foot ─────────────────────────────────────────

    // Two rows over the status rule, each opened by a heading in spaced capitals: the place, then
    // the mind. Takes two rows of the map.
    private static void Ribbon(TerminalHUD t, int left, int right, int mapBottom, Vector4 bg)
    {
        int y1 = mapBottom - 1, y2 = mapBottom;
        var band = new Vector4(0.030f, 0.029f, 0.028f, 1f);
        t.FillRect(left - 3, y1, right - left + 6, 2, ' ', WordInk, band);
        Band(t, left, right, y1, "PLACE", Place.Concat(new[] { new Entry("DSPC", "ways") }), band);
        Band(t, left, right, y2, "MIND ", Mind, band);
    }

    private static void Band(TerminalHUD t, int x, int right, int y, string head, IEnumerable<Entry> entries, Vector4 bg)
    {
        Put(t, x - 2, y, "☙", OrnInk, bg);
        Put(t, x, y, string.Join(" ", head.ToCharArray()), TitleInk, bg);
        // As many as the row holds; the rarest are last.
        var list = entries.ToList();
        while (list.Count > 0 && x + 11 + Width(list.ToArray(), 1, 2) > right) list.RemoveAt(list.Count - 1);
        Run(t, x + 11, y, list.ToArray(), 1, 2, bg);
        Put(t, right + 1, y, "❧", OrnInk, bg);
    }

    // ── D. Only what is on screen, on the status row ──────────────────────────

    // The status row's right half names the symbols the map shows now, and no others: the legend
    // grows as the visit does. Costs no row, and never says more than the screen holds.
    private static void Context(TerminalHUD t, int left, int right, int top, int bottom, int statusY, Vector4 bg)
    {
        var seen = new HashSet<char>();
        for (int y = top; y <= bottom; y++)
            for (int x = left - 4; x < right + 4; x++)
                seen.Add(t.GetCharacter(x, y));
        var shown = Place.Concat(Mind).Where(e => e.Glyph.Length == 1 && seen.Contains(e.Glyph[0])).ToList();
        // After the status row's own text, with room between.
        int used = left;
        for (int x = left; x < right; x++) if (t.GetCharacter(x, statusY) != ' ') used = x + 1;
        while (shown.Count > 0 && right - (Width(shown.ToArray(), 1, 2) + 2) < used + 4) shown.RemoveAt(shown.Count - 1);
        if (shown.Count == 0) return;
        int width = Width(shown.ToArray(), 1, 2) + 2;
        int x0 = right - width;
        Put(t, x0, statusY, "❦ ", OrnInk, bg);
        Run(t, x0 + 2, statusY, shown.ToArray(), 1, 2, bg);
    }

    // ── Shared ────────────────────────────────────────────────────────────────

    private static int Width(Entry[] entries, int inner, int gap)
        => entries.Sum(e => e.Glyph.Length + inner + e.Word.Length) + gap * (entries.Length - 1);

    private static int Run(TerminalHUD t, int x, int y, Entry[] entries, int inner, int gap, Vector4 bg)
    {
        for (int i = 0; i < entries.Count(); i++)
        {
            if (i > 0) { Put(t, x, y, new string(' ', gap), WordInk, bg); x += gap; }
            var e = entries[i];
            Put(t, x, y, e.Glyph, e.Purple ? PurpleInk : GlyphInk, bg);
            Put(t, x + e.Glyph.Length, y, new string(' ', inner), WordInk, bg);
            x += e.Glyph.Length + inner;
            Put(t, x, y, e.Word, WordInk, bg);
            x += e.Word.Length;
        }
        return x;
    }

    private static void Pair(TerminalHUD t, int x, int y, Entry e, Vector4 bg)
    {
        Put(t, x, y, e.Glyph, e.Purple ? PurpleInk : GlyphInk, bg);
        Put(t, x + 2, y, e.Word, WordInk, bg);
    }

    // Every character, spaces included: Text leaves what was under a space.
    private static void Put(TerminalHUD t, int x, int y, string s, Vector4 fg, Vector4 bg)
    {
        for (int i = 0; i < s.Length; i++) t.SetCell(x + i, y, s[i], fg, bg);
    }
}
