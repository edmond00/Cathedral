#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

/// <summary>How a historical mind takes its event (the game's Stance less the neutral one, by name).</summary>
public enum OpinionStance { Praise, Blame, Grief, Scorn }

/// <summary>
/// The picture of a historical mind: an event of history taken one way, so no line of the table draws
/// it either. The event's chief sign, as an iconography's is chosen, in a setting that says how it is
/// taken, the mind's own name written on it. Two settings a stance, the id choosing:
///
/// <list type="bullet">
/// <item><b>praise</b>: a triumphal arch with the sign in a glory, or a banner carried among lances;</item>
/// <item><b>blame</b>: a placard nailed to boards, a woodcut of the sign among flames under a heading
/// crying it out, or the sign behind a gaol's bars with a plate saying what for;</item>
/// <item><b>grief</b>: a memorial tablet on a church wall, or a night of candles on the steps before it;</item>
/// <item><b>scorn</b>: a gilt panel with the sign gouged out and its name chiselled off, or a puppet
/// booth where it hangs on strings before a crowd.</item>
/// </list>
/// </summary>
public static class HistoricalArt
{
    /// <summary>The hues a stance's piece is drawn in (the gilt, the purple flames and so on are its own).</summary>
    private static (Hue Main, Hue Accent) HuesOf(OpinionStance s) => s switch
    {
        OpinionStance.Praise => (Hue.Gold, Hue.Grey),
        OpinionStance.Blame  => (Hue.Purple, Hue.Grey),
        OpinionStance.Grief  => (Hue.Grey, Hue.Purple),
        _                 => (Hue.Purple, Hue.Grey),
    };

    /// <summary>What a placard cries out over the name: the broadsheet's heading.</summary>
    private static readonly string[] Headings = { "A TRUE AND DREADFUL ACCOUNT", "LET ALL MEN KNOW", "BEHOLD AND BEWARE", "A WARNING TO ALL" };

    /// <summary>Where the face is on a figure, and how large, in its own square: what a scorned image is
    /// gouged at. None for a sign that is not a figure: that is struck through instead.</summary>
    private static (float x, float y, float r)? FaceOf(Sym s) => s switch
    {
        Sym.Draped   => (Minds.DrapedHead.x, Minds.DrapedHead.y, 0.135f),
        Sym.Figure   => (0f, -0.72f, 0.16f),
        Sym.Rider    => (0.03f, -0.60f, 0.11f),
        Sym.Laureate => (0.22f, -0.07f, 0.24f),      // the profile's eye, nose and mouth, not the whole head
        Sym.Fallen   => (-0.74f, 0.36f, 0.15f),
        _            => null,
    };

    /// <summary>
    /// The recipe of the historical mind <paramref name="id"/>, called <paramref name="name"/>, of an event of
    /// <paramref name="subject"/>'s kind taken as <paramref name="stance"/>. <paramref name="setting"/> asks for one
    /// of the stance's two settings (the harness's and the audit's); -1 lets the id choose, as the game does.
    /// </summary>
    public static MindRecipe Recipe(string id, string name, IconSubject subject, OpinionStance stance, string text = null, int setting = -1)
    {
        uint h = Minds.Hash(id);
        var (main, first, _) = IconographyArt.Draw(id, subject);
        var (hue, accent) = HuesOf(stance);
        static SymDef S(Sym s) => Symbols.Of(s);
        bool second = setting < 0 ? ((h >> 20) & 1) == 1 : setting == 1;
        Func<V, Converter.Grit, string> work = (stance, second) switch
        {
            (OpinionStance.Praise, false) => (v, g) => Frames.Triumph(v, g, S(main), S(main == Sym.Laureate ? first : Sym.Laureate), name),
            (OpinionStance.Praise, true)  => (v, g) => Frames.Gonfalon(v, g, S(main), name),
            (OpinionStance.Blame, false)  => (v, g) => Frames.Broadsheet(v, g, S(main), S(main == Sym.Flame ? first : Sym.Flame),
                                                 Headings[(int)((h >> 24) % (uint)Headings.Length)], name),
            (OpinionStance.Blame, true)   => (v, g) => Frames.Gaol(v, g, S(main), name),
            (OpinionStance.Grief, false)  => (v, g) => Frames.Epitaph(v, g, S(main), S(Sym.Hourglass), S(main == Sym.Skull ? Sym.Candle : Sym.Skull), name),
            (OpinionStance.Grief, true)   => (v, g) => Frames.Vigil(v, g, S(main), name),
            (_, false)                    => (v, g) => Frames.Defaced(v, g, S(main), FaceOf(main), name),
            _                             => (v, g) => Frames.Booth(v, g, S(main), name),
        };
        return new MindRecipe
        {
            Id = id, Name = name, Persona = name, Sample = text ?? "",
            Main = hue, Accent = accent, Frame = Frame.Work, Work = work,
        };
    }
}
