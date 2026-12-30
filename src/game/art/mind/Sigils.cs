#nullable disable
namespace Cathedral.Game.MindArt;

/// <summary>
/// A mind's sigil, as the table writes it: one symbol, the ground behind it, the two hues and the
/// frame. Everything the picture needs; the rest comes from the mind's id (the seed).
/// <para>
/// One symbol, not two side by side: two things beside each other read as a charade (bread and a
/// lock for abstinence) and the pictures went cartoonish. Where a mind needs a second thing to be
/// itself, a <b>concrete frame</b> carries it (<see cref="Frames.IsConcrete"/>): the bread in chains.
/// The one pairing kept is the guild's: two long implements <b>crossed</b> (<see cref="Cross"/>), a
/// sword over a hammer, a saw over a chisel, as a craft hangs its sign.
/// </para>
/// </summary>
public readonly record struct Sigil(Sym Symbol, Ground Ground, Hue Main, Hue Accent, Frame Frame, int Look = -1, Sym Cross = Sym.None, Sym Facing = Sym.None)
{
    /// <summary>Whether two symbols may be crossed: both long things (<see cref="SymKind.Long"/>).</summary>
    public static bool Crossable(Sym a, Sym b)
        => Symbols.Of(a)?.Kind == SymKind.Long && Symbols.Of(b)?.Kind == SymKind.Long;
}

/// <summary>Makes a <see cref="MindRecipe"/> of a <see cref="Sigil"/>: the ground is its field, the symbol its motif.</summary>
public static class Sigils
{
    public static MindRecipe Recipe(string id, string name, Sigil s, string text = "") => new()
    {
        Id = id,
        Name = name,
        // What a page is written with (Folio): the name as its heading, then what is said of the mind.
        Persona = name,
        Sample = text,
        Main = s.Main,
        Accent = s.Accent,
        Frame = s.Frame,
        Look = s.Look,
        // A bare sigil: no symbol, the ground the whole picture, and not folded into a kaleidoscope.
        Bare = s.Symbol == Sym.None,
        Fold = s.Symbol == Sym.None ? 0 : 6,
        Long = s.Cross == Sym.None && Symbols.Of(s.Symbol)?.Kind == SymKind.Long,
        Rest = s.Cross == Sym.None ? RestOf(s.Symbol, true) : 0.92f,
        Lie = s.Cross == Sym.None ? RestOf(s.Symbol, false) : 0.92f,
        Field = v => Grounds.Draw(v, s.Ground),
        Motif = s.Cross == Sym.None ? v => Motif(v, s.Symbol) : v => Crossed(v, s.Symbol, s.Cross),
        Facing = s.Facing == Sym.None ? null : v => Motif(v, s.Facing),
    };

    /// <summary>How far below the motif's centre a symbol reaches, in the motif's size (see <see cref="Motif"/>):
    /// standing, or laid on its side.</summary>
    internal static float RestOf(Sym a, bool standing)
    {
        var def = Symbols.Of(a);
        if (def == null) return 0.96f;
        var (x0, y0, x1, y1) = def.Extent;
        return (standing ? 0.02f : 0) + 0.96f * Fit(def) * (standing ? y1 - y0 : x1 - x0) / 2;
    }

    internal static float Fit(SymDef def)
    {
        var (x0, y0, x1, y1) = def.Extent;
        return Math.Clamp(1.9f / MathF.Max(x1 - x0, y1 - y0), 1f, 1.4f);
    }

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
        var def = Symbols.Of(a);
        if (def == null) return;
        // Few symbols fill their square (a coin, an ear, a horseshoe leave a third of it empty), and a
        // motif is read by its size in the picture, not by the square it was drawn in: each is drawn
        // at the size that makes its longer side about the square's, and centred on what it fills.
        Put(v, mats, def, 0, 0.02f * g, 0.96f * g * Fit(def), v.Turn);
    }

    /// <summary>
    /// Two long things crossed at their middles, the second mirrored so the two heads part at the top:
    /// a sword over a hammer. Drawn as one motif, at the size one is.
    /// </summary>
    public static void Crossed(V v, Sym a, Sym b)
    {
        var mats = new Dictionary<Role, byte>();
        float g = v.F == Frame.Inkblot || v.F > Frame.Plinth ? 1 : Math.Clamp(0.26f * v.H / v.S, 1f, 1.3f);
        var r = v.C.Sub("crossed");
        float t = r.R(0.52f, 0.66f);
        var da = Symbols.Of(a);
        var db = Symbols.Of(b);
        if (da != null) Put(v, mats, da, 0, 0.02f * g, 0.92f * g * Fit(da), v.Turn - t);
        if (db != null) Put(v, mats, db, 0, 0.02f * g, 0.92f * g * Fit(db), v.Turn + t, mirror: true);
    }

    /// <summary>A symbol centred on what it fills, at (x, y), k its size, turned by a.</summary>
    internal static void Put(V v, Dictionary<Role, byte> mats, SymDef def, float x, float y, float k, float a, bool mirror = false)
    {
        var (x0, y0, x1, y1) = def.Extent;
        float cx = (x0 + x1) / 2 * (mirror ? -1 : 1), cy = (y0 + y1) / 2;
        float c = MathF.Cos(a), s = MathF.Sin(a);
        // A thing made exact is drawn out of reach of the melt, which is the drawing's own (one canvas).
        float melt = v.Melt;
        if (def.Crisp) v.Melt = 0;
        def.Draw(new Pen(v, mats) { X = x - (cx * c - cy * s) * k, Y = y - (cx * s + cy * c) * k, K = k, A = a, Mirror = mirror });
        v.Melt = melt;
    }
}
