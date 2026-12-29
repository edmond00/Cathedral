#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

/// <summary>What a subject of history is, for the picture of its iconography (the game's SubjectKind, by name).</summary>
public enum IconSubject
{
    Battle, War, Death, Crowning, Birth, Wedding, Founding, Fall, Conquest, Faith, Persecution,
    Voyage, Ruin, Calamity, Person, Realm, Order, Place,
}

/// <summary>
/// The picture of an iconography mind: one mind per subject of history, so there is no line of the
/// table to draw it from. It is always the same piece, <b>an embroidered strip</b>
/// (<see cref="Frames.Chronicle"/>): three of its subject's signs side by side (a crown for a
/// crowning, a ship for a voyage, a horseman for a battle), and "here is" and the subject's name
/// stitched over them. An iconography takes no side, whatever image it was learnt from; the settings
/// that do are the opinions' (<see cref="HistoricalArt"/>).
///
/// <para>Which sign of a kind's several, and which of its attributes stand beside it, come from the
/// mind's id (<see cref="Minds.Hash"/>), so the same mind is the same picture on every machine and two
/// battles seldom look alike.</para>
/// </summary>
public static class IconographyArt
{
    internal sealed record Signs(Sym[] Main, Sym[] Attributes);

    internal static Signs SignsOf(IconSubject s) => s switch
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

    /// <summary>The recipe of the iconography <paramref name="id"/>, of a subject of <paramref name="subject"/>'s
    /// kind. <paramref name="title"/> is the subject's name, stitched on the piece.</summary>
    public static MindRecipe Recipe(string id, string name, IconSubject subject, string text, string title)
    {
        var (main, first, second) = Draw(id, subject);
        static SymDef S(Sym s) => Symbols.Of(s);
        return new MindRecipe
        {
            Id = id, Name = name, Persona = name, Sample = text ?? "",
            Main = Hue.Grey, Accent = Hue.Gold, Frame = Frame.Work,
            Work = (v, g) => Frames.Chronicle(v, g, new[] { S(first), S(main), S(second) }, S(Sym.Tree), "Here is " + title),
        };
    }

    /// <summary>The chief sign of a subject and two of its attributes, by the mind's id.</summary>
    internal static (Sym Main, Sym First, Sym Second) Draw(string id, IconSubject subject)
    {
        uint h = Minds.Hash(id);
        var signs = SignsOf(subject);
        var main = signs.Main[(int)(h % (uint)signs.Main.Length)];
        var pool = signs.Attributes.Where(a => a != main).ToArray();
        var first = pool[(int)((h >> 8) % (uint)pool.Length)];
        var rest = pool.Where(a => a != first).ToArray();
        return (main, first, rest.Length > 0 ? rest[(int)((h >> 16) % (uint)rest.Length)] : first);
    }
}
