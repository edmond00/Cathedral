#nullable disable
namespace Cathedral.Game.MindArt;

/// <summary>
/// A mind's sigil, as the table writes it: one or two symbols, the ground behind them, the two hues
/// and the frame. Everything the picture needs; the rest comes from the mind's id (the seed).
/// </summary>
public readonly record struct Sigil(Sym A, Sym B, Ground Ground, Hue Main, Hue Accent, Frame Frame);

/// <summary>How the two symbols of a sigil stand together.</summary>
public enum Composition { One, Beside, Over, Crossed, In }

/// <summary>
/// Makes a <see cref="MindRecipe"/> of a <see cref="Sigil"/>: the ground is its field, the symbols its
/// motif, composed by what kind of thing each is (<see cref="SymKind"/>) — a thing of the sky over the
/// other, a holder holding it, two long things crossed, any other two side by side.
/// </summary>
public static class Sigils
{
    public static Composition CompositionOf(Sym a, Sym b)
    {
        if (b == Sym.None) return Composition.One;
        var ka = Symbols.Of(a)?.Kind ?? SymKind.Plain;
        var kb = Symbols.Of(b)?.Kind ?? SymKind.Plain;
        if (ka == SymKind.Sky ^ kb == SymKind.Sky) return Composition.Over;
        if (ka == SymKind.Holder ^ kb == SymKind.Holder) return Composition.In;
        if (ka == SymKind.Long && kb == SymKind.Long) return Composition.Crossed;
        return Composition.Beside;
    }

    public static MindRecipe Recipe(string id, string name, Sigil s) => new()
    {
        Id = id,
        Name = name,
        Main = s.Main,
        Accent = s.Accent,
        Frame = s.Frame,
        Field = v => Grounds.Draw(v, s.Ground),
        Motif = v => Motif(v, s.A, s.B),
    };

    /// <summary>Draws the symbols at the motif's centre, at the size of the frame's motif (1 = S cells).</summary>
    public static void Motif(V v, Sym a, Sym b)
    {
        var mats = new Dictionary<Role, byte>();
        var comp = CompositionOf(a, b);
        // Keep the order the rule reads: the sky thing second, the holder first.
        if (comp == Composition.Over && Symbols.Of(a)?.Kind == SymKind.Sky) (a, b) = (b, a);
        if (comp == Composition.In && Symbols.Of(a)?.Kind != SymKind.Holder) (a, b) = (b, a);
        var r = v.C.Sub("sigil");
        // The frames that keep their motif small (a tunnel's far end, a plinth's top, a page's
        // picture) were sized for the drawn minds, whose motif fills its square; a symbol fills less
        // of it, so it is drawn a little larger there. Not in the inkblot, where it would cross the fold.
        float g = v.F == Frame.Inkblot ? 1 : Math.Clamp(0.26f * v.H / v.S, 1f, 1.3f);
        switch (comp)
        {
            case Composition.One:
                Put(v, mats, g, a, 0, 0.02f, 0.96f);
                break;
            case Composition.Over:
                Put(v, mats, g, b, 0, -0.6f, 0.44f);
                Put(v, mats, g, a, 0, 0.22f, 0.76f);
                break;
            case Composition.Crossed:
            {
                float t = r.R(0.5f, 0.68f);
                Put(v, mats, g, a, 0, 0.02f, 0.92f, -t);
                Put(v, mats, g, b, 0, 0.02f, 0.92f, t, mirror: true);
                break;
            }
            case Composition.In:
            {
                var h = Symbols.Of(a);
                var pen = Put(v, mats, g, a, 0, 0.1f, 0.92f);
                var held = pen.Child(h.HoldX, h.HoldY, h.HoldK);
                Symbols.Of(b)?.Draw(held);
                break;
            }
            default:
            {
                bool swap = r.F() < 0.5f;
                Put(v, mats, g, swap ? b : a, -0.53f, 0.04f, 0.64f);
                Put(v, mats, g, swap ? a : b, 0.53f, 0.04f, 0.64f, mirror: Symbols.Of(swap ? a : b)?.Kind == SymKind.Long);
                break;
            }
        }
    }

    static Pen Put(V v, Dictionary<Role, byte> mats, float g, Sym s, float x, float y, float k, float a = 0, bool mirror = false)
    {
        var pen = new Pen(v, mats) { X = x * g, Y = y * g, K = k * g, A = a, Mirror = mirror };
        Symbols.Of(s)?.Draw(pen);
        return pen;
    }
}
