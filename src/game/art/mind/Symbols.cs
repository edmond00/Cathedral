#nullable disable
namespace Cathedral.Game.MindArt;

/// <summary>
/// How a symbol stands beside another. Long things (a sword, a key, a quill) are drawn upright, haft
/// down, and two of them cross; a thing of the sky goes over the other; a holder (a hand, a bowl, a
/// glove) takes the other into itself; anything else stands beside.
/// </summary>
public enum SymKind { Plain, Long, Sky, Holder }

/// <summary>A symbol: how it stands, where a holder holds, and how it is drawn.</summary>
public sealed class SymDef
{
    public readonly SymKind Kind;
    /// <summary>Where a held thing's centre goes, in the holder's units, and how large it is drawn.</summary>
    public float HoldX, HoldY = -0.45f, HoldK = 0.5f;
    public readonly Action<Pen> Draw;
    /// <summary>
    /// A thing made exact (a die, a lens, a coin, a gear): drawn ruled, out of reach of the melt a
    /// frame gives its motif, which makes a straight edge or a true circle look drawn by hand.
    /// </summary>
    public bool Crisp { get; internal set; }

    readonly Lazy<(float X0, float Y0, float X1, float Y1)> _extent;
    /// <summary>The box the symbol's parts really fill, within its -1..1 (measured once, on any thread).</summary>
    public (float X0, float Y0, float X1, float Y1) Extent => _extent.Value;

    public SymDef(SymKind kind, Action<Pen> draw)
    {
        Kind = kind; Draw = draw;
        _extent = new(() => Pen.Measure(draw), LazyThreadSafetyMode.ExecutionAndPublication);
    }
}

/// <summary>
/// The vocabulary a mind without a picture of its own is drawn from: a hundred and some things, each
/// drawn as raised work in a square of -1..1 (y down) with the materials of <see cref="Role"/>. Two of
/// them, a ground and a frame make a mind's sigil (<see cref="Sigils"/>).
/// </summary>
public static partial class Symbols
{
    static readonly Dictionary<Sym, SymDef> _defs = new();

    /// <summary>The symbol's definition; null for <see cref="Sym.None"/> or one not drawn yet (the audit says which).</summary>
    public static SymDef Of(Sym s) => _defs.TryGetValue(s, out var d) ? d : null;

    public static IEnumerable<Sym> Drawn => _defs.Keys;

    static void Def(Sym s, SymKind k, Action<Pen> draw, float hx = 0, float hy = -0.45f, float hk = 0.5f)
        => _defs[s] = new SymDef(k, draw) { HoldX = hx, HoldY = hy, HoldK = hk };

    // Shorthands, to keep a drawing to the shapes that make it.
    static Sd C(float x, float y, float r) => Sd.Circle(x, y, r);
    static Sd E(float x, float y, float rx, float ry) => Sd.Ell(x, y, rx, ry);
    static Sd B(float x, float y, float hw, float hh, float r = 0) => Sd.Box(x, y, hw, hh, r);
    static Sd L(float ax, float ay, float bx, float by, float w) => Sd.Line(ax, ay, bx, by, w);
    static Sd P(params float[] xy) => Sd.Poly(xy);
    static Sd Pa(float w, params float[] xy) => Sd.Path(w, xy);
    static Sd Q(float ax, float ay, float cx, float cy, float bx, float by, float w0, float w1, int steps = 12) => Sd.Bez(ax, ay, cx, cy, bx, by, w0, w1, steps);
    static Sd R(float x, float y, float r, float w) => Sd.Ring(x, y, r, w);
    static Sd A(float x, float y, float r, float w, float a0, float a1) => Sd.Arc(x, y, r, w, a0, a1);
    static Sd T(float ax, float ay, float bx, float by, float w0, float w1) => Sd.Taper(ax, ay, bx, by, w0, w1);
    const float Pi = MathF.PI;

    static Symbols()
    {
        Body();
        Nature();
        Beasts();
        Tools();
        Things();
        Arms();
        Places();
        foreach (var s in Exact)
            if (_defs.TryGetValue(s, out var d)) d.Crisp = true;
    }

    /// <summary>The things made exact, drawn out of reach of a frame's melt (<see cref="SymDef.Crisp"/>).</summary>
    static readonly Sym[] Exact =
    {
        Sym.Dice, Sym.Lens, Sym.Coin, Sym.Coins, Sym.Ring, Sym.Gem, Sym.Gear, Sym.Dividers, Sym.Scales, Sym.Abacus,
        Sym.Wheel, Sym.Hourglass, Sym.Target, Sym.Key, Sym.Lock, Sym.Mirror, Sym.Cards, Sym.Initial, Sym.Seal, Sym.Millstone,
    };
}
