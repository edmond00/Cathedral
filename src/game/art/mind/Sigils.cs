#nullable disable
namespace Cathedral.Game.MindArt;

/// <summary>
/// A mind's sigil, as the table writes it: one symbol, the ground behind it, the two hues and the
/// frame. Everything the picture needs; the rest comes from the mind's id (the seed).
/// <para>
/// One symbol and never two: two things side by side read as a charade (bread and a lock for
/// abstinence) and the pictures went cartoonish. Where a mind needs a second thing to be itself, a
/// <b>concrete frame</b> carries it (<see cref="Frames.IsConcrete"/>): the bread in chains.
/// </para>
/// </summary>
public readonly record struct Sigil(Sym Symbol, Ground Ground, Hue Main, Hue Accent, Frame Frame, int Look = -1);

/// <summary>Makes a <see cref="MindRecipe"/> of a <see cref="Sigil"/>: the ground is its field, the symbol its motif.</summary>
public static class Sigils
{
    public static MindRecipe Recipe(string id, string name, Sigil s) => new()
    {
        Id = id,
        Name = name,
        Main = s.Main,
        Accent = s.Accent,
        Frame = s.Frame,
        Look = s.Look,
        Long = Symbols.Of(s.Symbol)?.Kind == SymKind.Long,
        Field = v => Grounds.Draw(v, s.Ground),
        Motif = v => Motif(v, s.Symbol),
    };

    /// <summary>
    /// Draws the symbol at the motif's centre, at the size of the frame's motif (1 = S cells), turned by
    /// <see cref="V.Turn"/>.
    /// </summary>
    public static void Motif(V v, Sym a)
    {
        var mats = new Dictionary<Role, byte>();
        // The frames that keep their motif small (a tunnel's far end, a plinth's top, a page's picture)
        // were sized for the drawn minds, whose motif fills its square; a symbol fills less of it, so it
        // is drawn a little larger there. Not in the inkblot, where it would cross the fold, nor in a
        // concrete frame after the plinth, which sizes its motif to the thing that holds it.
        float g = v.F == Frame.Inkblot || v.F > Frame.Plinth ? 1 : Math.Clamp(0.26f * v.H / v.S, 1f, 1.3f);
        var pen = new Pen(v, mats) { X = 0, Y = 0.02f * g, K = 0.96f * g, A = v.Turn };
        Symbols.Of(a)?.Draw(pen);
    }
}
