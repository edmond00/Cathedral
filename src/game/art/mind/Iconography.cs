#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

/// <summary>What a subject of history is, for the picture of its iconography (the game's SubjectKind, by name).</summary>
public enum IconSubject
{
    Battle, War, Death, Crowning, Birth, Wedding, Founding, Fall, Conquest, Faith, Persecution,
    Voyage, Ruin, Calamity, Person, Realm, Order, Place,
}

/// <summary>How the image the mind was learnt from takes its subject (the game's Stance, by name).</summary>
public enum IconStance { Neutral, Praise, Blame, Grief, Scorn }

/// <summary>
/// The picture of an iconography mind: one mind per subject of history, so there is no line of the
/// table to draw it from. It is drawn as a <b>history piece</b> (<c>Frames.History.cs</c>): the
/// subject's name written on it, and its chief sign (a crown for a crowning, a ship for a voyage, a
/// horseman for a battle) treated as an image of the stance it was learnt from would treat it —
///
/// <list type="bullet">
/// <item><b>praise</b>: a triumphal arch, the name on its attic, the sign seen through it in a glory;</item>
/// <item><b>blame</b>: a placard nailed to boards, a crude woodcut of the sign among purple flames, a
/// heading crying it out and the name under it;</item>
/// <item><b>grief</b>: a memorial tablet on a church wall, the sign in a roundel, mourning cloth, an
/// hourglass and a skull, "here is remembered" and the name;</item>
/// <item><b>scorn</b>: a gilt panel with the sign gouged out and scratched, the name chiselled away;</item>
/// <item><b>the plain record</b>: an embroidered strip, three of its signs side by side, "here is" and
/// the name stitched over them.</item>
/// </list>
///
/// <para>Which sign of a kind's several, and which of its attributes stand beside it, come from the
/// mind's id (<see cref="Minds.Hash"/>), so the same mind is the same picture on every machine and two
/// battles seldom look alike.</para>
/// </summary>
public static class IconographyArt
{
    private sealed record Signs(Sym[] Main, Sym[] Attributes);

    private static Signs SignsOf(IconSubject s) => s switch
    {
        IconSubject.Battle      => new(new[] { Sym.Rider, Sym.Fallen, Sym.Banner, Sym.Sword, Sym.Shield }, new[] { Sym.Helm, Sym.Arrow, Sym.Horse, Sym.Bow, Sym.Spear, Sym.Flame }),
        IconSubject.War         => new(new[] { Sym.Rider, Sym.Banner, Sym.Tower, Sym.Shield }, new[] { Sym.Sword, Sym.Spear, Sym.Flame, Sym.Horse, Sym.Fallen }),
        IconSubject.Death       => new(new[] { Sym.Fallen, Sym.Skull, Sym.Grave, Sym.Candle }, new[] { Sym.Hourglass, Sym.Candle, Sym.Bone, Sym.Crown }),
        IconSubject.Crowning    => new(new[] { Sym.Crown, Sym.Throne, Sym.Laureate }, new[] { Sym.Staff, Sym.Ring, Sym.Halo, Sym.Star }),
        IconSubject.Birth       => new(new[] { Sym.Babe, Sym.Egg }, new[] { Sym.Star, Sym.Moon, Sym.Sun }),
        IconSubject.Wedding     => new(new[] { Sym.Ring, Sym.Pair }, new[] { Sym.Flower, Sym.Cup, Sym.Heart }),
        IconSubject.Founding    => new(new[] { Sym.Tower, Sym.House, Sym.Column, Sym.Gate }, new[] { Sym.Spade, Sym.Hammer, Sym.Dividers, Sym.Banner }),
        IconSubject.Fall        => new(new[] { Sym.Column, Sym.Tower, Sym.Crown }, new[] { Sym.Thorns, Sym.Skull, Sym.Flame }),
        IconSubject.Conquest    => new(new[] { Sym.Rider, Sym.Map, Sym.Banner, Sym.Gate }, new[] { Sym.Sword, Sym.Key, Sym.Horse }),
        IconSubject.Faith       => new(new[] { Sym.Draped, Sym.Sun, Sym.Halo, Sym.Altar }, new[] { Sym.Candle, Sym.Book, Sym.Praying, Sym.Censer }),
        IconSubject.Persecution => new(new[] { Sym.Draped, Sym.Flame, Sym.Chain, Sym.Pillory }, new[] { Sym.Book, Sym.Thorns, Sym.Skull }),
        IconSubject.Voyage      => new(new[] { Sym.Ship, Sym.Anchor }, new[] { Sym.Wave, Sym.Spiral, Sym.Star, Sym.Moon }),
        IconSubject.Ruin        => new(new[] { Sym.Column, Sym.Arch }, new[] { Sym.Leaf, Sym.Thorns, Sym.Moon }),
        IconSubject.Calamity    => new(new[] { Sym.Cloud, Sym.Flame, Sym.Wave }, new[] { Sym.Skull, Sym.Rain, Sym.Bolt }),
        IconSubject.Person      => new(new[] { Sym.Draped, Sym.Laureate, Sym.Rider, Sym.Figure }, new[] { Sym.Halo, Sym.Staff, Sym.Book, Sym.Sword, Sym.Crown }),
        IconSubject.Realm       => new(new[] { Sym.Crown, Sym.Laureate, Sym.Shield, Sym.Map }, new[] { Sym.Tower, Sym.Banner, Sym.Key }),
        IconSubject.Order       => new(new[] { Sym.Seal, Sym.Key, Sym.Book }, new[] { Sym.Mask, Sym.Candle, Sym.Ring }),
        _                       => new(new[] { Sym.Tower, Sym.Gate, Sym.House }, new[] { Sym.Road, Sym.Tree, Sym.Peak }),
    };

    /// <summary>The hues a stance's piece is drawn in (the gilt, the purple flames and so on are its own).</summary>
    private static (Hue Main, Hue Accent) HuesOf(IconStance s) => s switch
    {
        IconStance.Praise => (Hue.Gold, Hue.Grey),
        IconStance.Blame  => (Hue.Purple, Hue.Grey),
        IconStance.Grief  => (Hue.Grey, Hue.Purple),
        IconStance.Scorn  => (Hue.Purple, Hue.Grey),
        _                 => (Hue.Grey, Hue.Gold),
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
    /// The recipe of the iconography <paramref name="id"/>, of a subject of <paramref name="subject"/>'s kind,
    /// learnt from an image of <paramref name="stance"/>. <paramref name="title"/> is the subject's name, written
    /// on the piece; without one it is read off the mind's name ("Iconography of …").
    /// </summary>
    public static MindRecipe Recipe(string id, string name, IconSubject subject, IconStance stance, string text = null, string title = null)
    {
        const string prefix = "Iconography of ";
        title ??= name != null && name.StartsWith(prefix, StringComparison.Ordinal) ? name[prefix.Length..] : name ?? "";
        uint h = Minds.Hash(id);
        var signs = SignsOf(subject);
        var main = signs.Main[(int)(h % (uint)signs.Main.Length)];
        var pool = signs.Attributes.Where(a => a != main).ToArray();
        var first = pool[(int)((h >> 8) % (uint)pool.Length)];
        var rest = pool.Where(a => a != first).ToArray();
        var second = rest.Length > 0 ? rest[(int)((h >> 16) % (uint)rest.Length)] : first;
        var (hue, accent) = HuesOf(stance);
        static SymDef S(Sym s) => Symbols.Of(s);
        Func<V, Converter.Grit, string> work = stance switch
        {
            IconStance.Praise => (v, g) => Frames.Triumph(v, g, S(main), S(main == Sym.Laureate ? first : Sym.Laureate), title),
            IconStance.Blame  => (v, g) => Frames.Broadsheet(v, g, S(main), S(main == Sym.Flame ? first : Sym.Flame),
                                    Headings[(int)((h >> 24) % (uint)Headings.Length)], title),
            IconStance.Grief  => (v, g) => Frames.Epitaph(v, g, S(main), S(Sym.Hourglass), S(main == Sym.Skull ? Sym.Candle : Sym.Skull), title),
            IconStance.Scorn  => (v, g) => Frames.Defaced(v, g, S(main), FaceOf(main), title),
            _                 => (v, g) => Frames.Chronicle(v, g, new[] { S(first), S(main), S(second) }, S(Sym.Tree), "Here is " + title),
        };
        return new MindRecipe
        {
            Id = id,
            Name = name,
            Persona = name,
            Sample = text ?? "",
            Main = hue,
            Accent = accent,
            Frame = Frame.Work,
            Work = work,
        };
    }
}
