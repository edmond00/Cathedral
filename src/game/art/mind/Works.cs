#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

public static partial class Minds
{
    /// <summary>
    /// The minds drawn as a work of their medium: the twelve lores of an art and Iconology over them.
    /// Each is a picture of its own like a hand-drawn mind (<see cref="All"/>), and so has no line in
    /// <c>tools/mind_art/sigils.tsv</c> (<c>draft_table.py</c> reads the ids here and refuses one); the
    /// works themselves are drawn in <c>Frames.Works*.cs</c>. What each work shows is chosen to read at
    /// 80x60 in its medium: a horseman for the woodcut, a robed saint in tesserae, on plaster and in
    /// glass, a laureate head on the medal.
    /// </summary>
    public static readonly List<MindRecipe> Works = new()
    {
        Work("print_lore", "Print Lore", Hue.Grey, Hue.Gold,
            (v, g) => Frames.Print(v, g, S(Sym.Rider), "THE TRUE PORTRAIT", "sold at the sign of the bell")),
        Work("mosaic_lore", "Mosaic Lore", Hue.Gold, Hue.Purple,
            (v, g) => Frames.Mosaic(v, g, S(Sym.Draped), DrapedHead)),
        Work("fresco_lore", "Fresco Lore", Hue.Grey, Hue.Gold,
            (v, g) => Frames.Fresco(v, g, S(Sym.Draped), DrapedHead)),
        Work("painting_lore", "Painting Lore", Hue.Gold, Hue.Grey,
            (v, g) => Frames.Painting(v, g, S(Sym.Ship), "THE DEPARTURE")),
        Work("tapestry_lore", "Tapestry Lore", Hue.Gold, Hue.Purple,
            (v, g) => Frames.Tapestry(v, g, S(Sym.Rider), S(Sym.Hound))),
        Work("ink_lore", "Ink Lore", Hue.Grey, Hue.Purple,
            (v, g) => Frames.InkWash(v, g)),
        Work("stained_glass_lore", "Stained Glass Lore", Hue.Purple, Hue.Gold,
            (v, g) => Frames.Glass(v, g, S(Sym.Draped), DrapedHead)),
        Work("bronze_lore", "Bronze Lore", Hue.Gold, Hue.Purple,
            (v, g) => Frames.Bronze(v, g, S(Sym.Laureate), "· VICTOR · PATER · PATRIAE ·", "ANNO · I")),
        Work("statuary_lore", "Statuary Lore", Hue.Grey, Hue.Gold,
            (v, g) => Frames.Statuary(v, g, S(Sym.Draped), DrapedNeck)),
        Work("marble_lore", "Marble Lore", Hue.Grey, Hue.Purple,
            (v, g) => Frames.Marble(v, g, S(Sym.Draped))),
        Work("relief_lore", "Relief Lore", Hue.Grey, Hue.Gold,
            (v, g) => Frames.Relief(v, g, S(Sym.Draped), S(Sym.Rider))),
        Work("altar_lore", "Altar Lore", Hue.Gold, Hue.Purple,
            (v, g) => Frames.Altar(v, g, S(Sym.Praying), Sign.Of(103))),
        Work("iconology", "Iconology", Hue.Gold, Hue.Purple,
            (v, g) => Frames.Gallery(v, g, S(Sym.Draped), new[] { S(Sym.Laureate), S(Sym.Ship), S(Sym.Grapes), S(Sym.Skull) })),
    };

    /// <summary>Where the draped figure's head is, and its neck, in its own square: a halo is set on the one, a mend on the other.</summary>
    internal static readonly (float x, float y) DrapedHead = (0.02f, -0.73f), DrapedNeck = (0.02f, -0.58f);

    static SymDef S(Sym s) => Symbols.Of(s);

    static MindRecipe Work(string id, string name, Hue main, Hue accent, Func<V, Converter.Grit, string> draw) => new()
    {
        Id = id,
        Name = name,
        Persona = name,
        Main = main,
        Accent = accent,
        Frame = Frame.Work,
        Work = draw,
    };
}
