#nullable disable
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
/// table to draw it from. It is drawn as a small history piece of its own — a <b>scene</b> rather than
/// a sigil's single thing: the subject's chief sign (a crown for a crowning, a ship for a voyage)
/// with its <b>attributes</b> beside or over it, the way a painted saint is known by what he holds.
///
/// <para>The subject's kind chooses the signs, the stance of the image it was learnt from chooses
/// the ground, the hues and the frame — a triumph radiant and gold, an accusation broken in purple
/// shards, a lament in shadow, a mockery as an inkblot, a plain record in a window's lancet or on a
/// page. Which sign of several, which frame of a stance's, and how the scene is laid out come from the
/// mind's id (<see cref="Minds.Hash"/>), so the same mind is the same picture on every machine and two
/// battles seldom look alike.</para>
/// </summary>
public static class IconographyArt
{
    private sealed record Signs(Sym[] Main, Sym[] Attributes);

    private static Signs SignsOf(IconSubject s) => s switch
    {
        IconSubject.Battle      => new(new[] { Sym.Sword, Sym.Spear, Sym.Shield, Sym.Banner }, new[] { Sym.Helm, Sym.Arrow, Sym.Horse, Sym.Bow, Sym.Flame }),
        IconSubject.War         => new(new[] { Sym.Banner, Sym.Tower, Sym.Shield }, new[] { Sym.Sword, Sym.Spear, Sym.Flame, Sym.Horse }),
        IconSubject.Death       => new(new[] { Sym.Skull, Sym.Grave, Sym.Candle }, new[] { Sym.Hourglass, Sym.Candle, Sym.Bone, Sym.Crown }),
        IconSubject.Crowning    => new(new[] { Sym.Crown, Sym.Throne }, new[] { Sym.Staff, Sym.Ring, Sym.Halo, Sym.Star }),
        IconSubject.Birth       => new(new[] { Sym.Babe, Sym.Egg }, new[] { Sym.Star, Sym.Moon, Sym.Sun }),
        IconSubject.Wedding     => new(new[] { Sym.Ring, Sym.Pair }, new[] { Sym.Flower, Sym.Cup, Sym.Heart }),
        IconSubject.Founding    => new(new[] { Sym.Tower, Sym.House, Sym.Column, Sym.Gate }, new[] { Sym.Spade, Sym.Hammer, Sym.Dividers, Sym.Banner }),
        IconSubject.Fall        => new(new[] { Sym.Column, Sym.Tower, Sym.Crown }, new[] { Sym.Thorns, Sym.Skull, Sym.Flame }),
        IconSubject.Conquest    => new(new[] { Sym.Map, Sym.Banner, Sym.Gate }, new[] { Sym.Sword, Sym.Key, Sym.Horse }),
        IconSubject.Faith       => new(new[] { Sym.Sun, Sym.Halo, Sym.Altar }, new[] { Sym.Candle, Sym.Book, Sym.Praying, Sym.Censer }),
        IconSubject.Persecution => new(new[] { Sym.Flame, Sym.Chain, Sym.Pillory }, new[] { Sym.Book, Sym.Thorns, Sym.Skull }),
        IconSubject.Voyage      => new(new[] { Sym.Ship, Sym.Anchor }, new[] { Sym.Wave, Sym.Spiral, Sym.Star, Sym.Moon }),
        IconSubject.Ruin        => new(new[] { Sym.Column, Sym.Arch }, new[] { Sym.Leaf, Sym.Thorns, Sym.Moon }),
        IconSubject.Calamity    => new(new[] { Sym.Cloud, Sym.Flame, Sym.Wave }, new[] { Sym.Skull, Sym.Rain, Sym.Bolt }),
        IconSubject.Person      => new(new[] { Sym.Figure }, new[] { Sym.Halo, Sym.Staff, Sym.Book, Sym.Sword, Sym.Crown }),
        IconSubject.Realm       => new(new[] { Sym.Crown, Sym.Shield, Sym.Map }, new[] { Sym.Tower, Sym.Banner, Sym.Key }),
        IconSubject.Order       => new(new[] { Sym.Seal, Sym.Key, Sym.Book }, new[] { Sym.Mask, Sym.Candle, Sym.Ring }),
        _                       => new(new[] { Sym.Tower, Sym.Gate, Sym.House }, new[] { Sym.Road, Sym.Tree, Sym.Peak }),
    };

    private sealed record Manner(Ground[] Grounds, Hue Main, Hue Accent, Frame[] Frames);

    private static Manner MannerOf(IconStance s) => s switch
    {
        IconStance.Praise => new(new[] { Ground.Rays, Ground.Stars }, Hue.Gold, Hue.Grey, new[] { Frame.Aura, Frame.Vision }),
        IconStance.Blame  => new(new[] { Ground.Smoke, Ground.Contours }, Hue.Purple, Hue.Gold, new[] { Frame.Shards, Frame.Pyre }),
        IconStance.Grief  => new(new[] { Ground.Ripples, Ground.Waves }, Hue.Grey, Hue.Purple, new[] { Frame.Shadow, Frame.Tunnel }),
        IconStance.Scorn  => new(new[] { Ground.Spiral, Ground.Stripes }, Hue.Purple, Hue.Grey, new[] { Frame.Inkblot }),
        _                 => new(new[] { Ground.Lattice, Ground.Hex, Ground.Marble }, Hue.Grey, Hue.Gold, new[] { Frame.Lancet, Frame.Folio, Frame.Emblem }),
    };

    /// <summary>How the scene is laid out: the sign alone and large, flanked by two attributes, crowned by one, or beside one.</summary>
    private enum Layout { Flanked, Crowned, Beside }

    /// <summary>The recipe of the iconography <paramref name="id"/>, of a subject of <paramref name="subject"/>'s kind, learnt from an image of <paramref name="stance"/>.</summary>
    public static MindRecipe Recipe(string id, string name, IconSubject subject, IconStance stance, string text = null)
    {
        uint h = Minds.Hash(id);
        var signs = SignsOf(subject);
        var manner = MannerOf(stance);
        var main = signs.Main[(int)(h % (uint)signs.Main.Length)];
        var pool = signs.Attributes.Where(a => a != main).ToArray();
        var first = pool[(int)((h >> 8) % (uint)pool.Length)];
        var rest = pool.Where(a => a != first).ToArray();
        var second = rest.Length > 0 ? rest[(int)((h >> 16) % (uint)rest.Length)] : first;
        var layout = (Layout)((h >> 24) % 3);
        var ground = manner.Grounds[(int)((h >> 4) % (uint)manner.Grounds.Length)];
        var frame = manner.Frames[(int)((h >> 12) % (uint)manner.Frames.Length)];
        return new MindRecipe
        {
            Id = id,
            Name = name,
            Persona = name,
            Sample = text ?? "",
            Main = manner.Main,
            Accent = manner.Accent,
            Frame = frame,
            Look = -1,
            Long = false,
            Rest = Sigils.RestOf(main, true),
            Lie = Sigils.RestOf(main, false),
            Field = v => Grounds.Draw(v, ground),
            Motif = v => Scene(v, main, first, second, layout),
            Facing = v => Scene(v, first, main, second, Layout.Crowned),
        };
    }

    /// <summary>The sign and its attributes, in the motif's square (1 = S cells, centred).</summary>
    private static void Scene(V v, Sym main, Sym first, Sym second, Layout layout)
    {
        var mats = new Dictionary<Role, byte>();
        void Put(Sym s, float x, float y, float size)
        {
            var def = Symbols.Of(s);
            if (def == null) return;
            Sigils.Put(v, mats, def, x, y, size * Sigils.Fit(def), v.Turn);
        }
        switch (layout)
        {
            case Layout.Flanked:
                Put(first, -0.64f, 0.30f, 0.36f);
                Put(second, 0.64f, 0.30f, 0.36f);
                Put(main, 0, -0.06f, 0.60f);
                break;
            case Layout.Crowned:
                Put(main, 0, 0.16f, 0.58f);
                Put(first, 0, -0.62f, 0.34f);
                break;
            default:
                Put(main, -0.20f, 0.02f, 0.58f);
                Put(first, 0.56f, 0.32f, 0.36f);
                break;
        }
    }
}
