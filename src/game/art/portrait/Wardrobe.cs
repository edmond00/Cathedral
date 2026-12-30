#nullable disable
// What a sitter wears on the head, holds, has at the neck and hangs from it: the vocabularies the wardrobe draws from,
// and what each walk of life may draw from them.
namespace Cathedral.Game.PortraitArt;

enum Headgear { Bare, Hood, Helm, Crown, Mitre, Coif, Skullcap, Circlet, Thorns, Brim, Turban, Veil, Hennin, Wimple, Barbette, Kerchief, Kettle, Cap, Chaplet }
enum Gesture { Prayer, Blessing, Heart, Sword, Skull, Crossed, Candle, Chalice, Staff, Key, Oath, Cheek, Sleeves, Scroll, Spear, Dagger, Bowl, Purse, Hammer }
enum Neckline { None, Fur, High, Orphrey, Pallium, Cloak, Gorget }
/// <summary>What hangs at the neck or the ears; <c>Sign</c> is the sign of a made-up faith (the area kit's <c>Sign</c>), never a cross.</summary>
enum Trinket { None, Sign, Medallion, Torc, Earrings }
/// <summary>A sitter's walk of life: the game's social categories, in their order.</summary>
public enum Role { Bourgeois, Aristocrat, Peasant, Military, Urban, Religious, Outlaw, Pauper }

/// <summary>What one walk of life wears and holds, each with its weight; what is absent is never drawn for it.</summary>
sealed class Outfit
{
    public Dictionary<Headgear, double> Garb = new();
    public Dictionary<Gesture, double> Pose = new();
    public Dictionary<Neckline, double> Collar = new();
    public Dictionary<Trinket, double> Jewel = new();
    public double Tonsure, EyePatch;
}

static class Wardrobe
{
    // the Python prototype's sitters.json spells them in its own words
    static readonly Dictionary<string, Gesture> Poses = new()
    {
        ["prière"] = Gesture.Prayer, ["bénédiction"] = Gesture.Blessing, ["cœur"] = Gesture.Heart, ["épée"] = Gesture.Sword, ["crâne"] = Gesture.Skull,
        ["croisés"] = Gesture.Crossed, ["cierge"] = Gesture.Candle, ["calice"] = Gesture.Chalice, ["crosse"] = Gesture.Staff, ["clé"] = Gesture.Key,
        ["serment"] = Gesture.Oath, ["joue"] = Gesture.Cheek, ["manches"] = Gesture.Sleeves, ["rouleau"] = Gesture.Scroll,
    };
    public static Gesture PoseOf(string s) => Poses[s];
    public static Headgear GarbOf(string s) => Enum.Parse<Headgear>(s, true);

    /// <summary>Worn by women only, or by men only; every role offers both sexes enough without them.</summary>
    public static bool Fits(Headgear g, bool male) => g switch
    {
        Headgear.Veil or Headgear.Hennin or Headgear.Wimple or Headgear.Barbette or Headgear.Chaplet => !male,
        Headgear.Mitre => male,
        _ => true,
    };

    /// <summary>
    /// How much more or less often a woman wears a headgear than her role's weight says: less often what hides the
    /// hair and reads as a man's at eighty characters (a helm, a kettle hat, a skullcap, a cap), more often what
    /// leaves the hair seen or is a woman's own (a veil, a wimple, a circlet, a chaplet, nothing). A man wears his
    /// role's weights as they are.
    /// </summary>
    public static double Lean(Headgear g, bool male) => male ? 1 : g switch
    {
        Headgear.Helm => 0.35, Headgear.Kettle => 0.4, Headgear.Skullcap => 0.3, Headgear.Cap => 0.5,
        Headgear.Brim => 0.6, Headgear.Coif => 0.6, Headgear.Hood => 0.7, Headgear.Turban => 0.8,
        Headgear.Veil or Headgear.Wimple or Headgear.Barbette or Headgear.Hennin or Headgear.Kerchief => 1.3,
        Headgear.Circlet or Headgear.Chaplet or Headgear.Bare => 1.5,
        _ => 1,
    };

    static Dictionary<T, double> W<T>(params (T, double)[] kv) where T : notnull => kv.ToDictionary(x => x.Item1, x => x.Item2);

    /// <summary>Each walk of life: eight or more headgears for either sex, nine or more poses, four collars, three
    /// trinkets at least, so that no role is drawn from a poorer wardrobe than another.</summary>
    public static readonly Dictionary<Role, Outfit> Outfits = new()
    {
        [Role.Religious] = new()
        {
            Garb = W((Headgear.Hood, 1.2), (Headgear.Mitre, 0.6), (Headgear.Skullcap, 1), (Headgear.Thorns, 0.4), (Headgear.Bare, 0.9), (Headgear.Veil, 1.2),
                     (Headgear.Wimple, 1.2), (Headgear.Cap, 0.4), (Headgear.Kerchief, 0.3), (Headgear.Turban, 0.3), (Headgear.Circlet, 0.2), (Headgear.Chaplet, 0.3)),
            Pose = W((Gesture.Prayer, 1.4), (Gesture.Blessing, 1.2), (Gesture.Candle, 1.1), (Gesture.Chalice, 1), (Gesture.Staff, 0.8), (Gesture.Skull, 0.8),
                     (Gesture.Crossed, 0.9), (Gesture.Heart, 0.8), (Gesture.Scroll, 0.7), (Gesture.Sleeves, 0.8), (Gesture.Bowl, 0.4), (Gesture.Key, 0.3)),
            Collar = W((Neckline.None, 1), (Neckline.Orphrey, 1.2), (Neckline.Pallium, 1), (Neckline.Cloak, 0.6), (Neckline.High, 0.3)),
            Jewel = W((Trinket.None, 1), (Trinket.Sign, 1.6), (Trinket.Medallion, 0.25)),
            Tonsure = 0.45,
        },
        [Role.Aristocrat] = new()
        {
            Garb = W((Headgear.Crown, 0.8), (Headgear.Circlet, 1.2), (Headgear.Hennin, 1.3), (Headgear.Barbette, 1), (Headgear.Brim, 0.8), (Headgear.Turban, 1),
                     (Headgear.Bare, 1), (Headgear.Cap, 0.7), (Headgear.Veil, 0.5), (Headgear.Hood, 0.3), (Headgear.Coif, 0.3), (Headgear.Chaplet, 0.8)),
            Pose = W((Gesture.Heart, 1), (Gesture.Key, 0.9), (Gesture.Oath, 1), (Gesture.Cheek, 1), (Gesture.Sword, 1), (Gesture.Scroll, 0.8),
                     (Gesture.Staff, 0.6), (Gesture.Chalice, 0.5), (Gesture.Crossed, 0.6), (Gesture.Purse, 0.5), (Gesture.Dagger, 0.4), (Gesture.Prayer, 0.4)),
            Collar = W((Neckline.Fur, 1.3), (Neckline.High, 1.1), (Neckline.Cloak, 1), (Neckline.Orphrey, 0.8), (Neckline.None, 0.3), (Neckline.Gorget, 0.3)),
            Jewel = W((Trinket.None, 0.6), (Trinket.Medallion, 1.2), (Trinket.Earrings, 0.8), (Trinket.Torc, 0.5), (Trinket.Sign, 0.4)),
        },
        [Role.Military] = new()
        {
            Garb = W((Headgear.Helm, 1.3), (Headgear.Coif, 1.2), (Headgear.Kettle, 1.2), (Headgear.Bare, 1), (Headgear.Hood, 0.6), (Headgear.Cap, 0.6),
                     (Headgear.Brim, 0.3), (Headgear.Kerchief, 0.3), (Headgear.Circlet, 0.2)),
            Pose = W((Gesture.Sword, 1.4), (Gesture.Spear, 1.3), (Gesture.Oath, 1), (Gesture.Dagger, 0.9), (Gesture.Crossed, 0.8), (Gesture.Heart, 0.5),
                     (Gesture.Skull, 0.5), (Gesture.Staff, 0.5), (Gesture.Cheek, 0.5), (Gesture.Key, 0.4), (Gesture.Hammer, 0.4), (Gesture.Prayer, 0.3)),
            Collar = W((Neckline.Gorget, 1.4), (Neckline.Cloak, 1.1), (Neckline.Fur, 0.8), (Neckline.None, 0.8), (Neckline.High, 0.4)),
            Jewel = W((Trinket.None, 1.2), (Trinket.Torc, 0.7), (Trinket.Medallion, 0.5), (Trinket.Sign, 0.5)),
            EyePatch = 0.06,
        },
        [Role.Bourgeois] = new()
        {
            Garb = W((Headgear.Brim, 1.1), (Headgear.Skullcap, 0.8), (Headgear.Turban, 1.1), (Headgear.Hood, 0.7), (Headgear.Cap, 1.1), (Headgear.Bare, 0.9),
                     (Headgear.Veil, 0.8), (Headgear.Wimple, 0.6), (Headgear.Kerchief, 0.4), (Headgear.Barbette, 0.5), (Headgear.Circlet, 0.2), (Headgear.Chaplet, 0.5)),
            Pose = W((Gesture.Key, 1.1), (Gesture.Scroll, 1.1), (Gesture.Purse, 1.2), (Gesture.Cheek, 0.8), (Gesture.Sleeves, 0.8), (Gesture.Hammer, 0.6),
                     (Gesture.Crossed, 0.7), (Gesture.Heart, 0.7), (Gesture.Candle, 0.5), (Gesture.Oath, 0.4), (Gesture.Chalice, 0.3), (Gesture.Staff, 0.3)),
            Collar = W((Neckline.Fur, 1.2), (Neckline.High, 1), (Neckline.Cloak, 0.8), (Neckline.None, 0.8), (Neckline.Orphrey, 0.3)),
            Jewel = W((Trinket.None, 1), (Trinket.Medallion, 1), (Trinket.Sign, 0.4), (Trinket.Earrings, 0.4)),
        },
        [Role.Urban] = new()
        {
            Garb = W((Headgear.Hood, 1), (Headgear.Brim, 0.8), (Headgear.Bare, 1), (Headgear.Turban, 0.6), (Headgear.Skullcap, 0.5), (Headgear.Veil, 0.9),
                     (Headgear.Cap, 1), (Headgear.Kerchief, 0.9), (Headgear.Wimple, 0.4), (Headgear.Coif, 0.2), (Headgear.Chaplet, 0.8)),
            Pose = W((Gesture.Cheek, 0.9), (Gesture.Sleeves, 0.9), (Gesture.Crossed, 0.9), (Gesture.Heart, 0.7), (Gesture.Key, 0.6), (Gesture.Candle, 0.7),
                     (Gesture.Scroll, 0.5), (Gesture.Purse, 0.8), (Gesture.Hammer, 0.9), (Gesture.Bowl, 0.5), (Gesture.Dagger, 0.3), (Gesture.Prayer, 0.4)),
            Collar = W((Neckline.None, 1.2), (Neckline.Cloak, 1), (Neckline.High, 0.6), (Neckline.Fur, 0.4), (Neckline.Orphrey, 0.2)),
            Jewel = W((Trinket.None, 1.2), (Trinket.Medallion, 0.5), (Trinket.Earrings, 0.6), (Trinket.Sign, 0.6), (Trinket.Torc, 0.2)),
        },
        [Role.Peasant] = new()
        {
            Garb = W((Headgear.Hood, 1.2), (Headgear.Bare, 1.2), (Headgear.Brim, 1), (Headgear.Kerchief, 1.2), (Headgear.Cap, 1), (Headgear.Veil, 0.6),
                     (Headgear.Wimple, 0.4), (Headgear.Skullcap, 0.3), (Headgear.Chaplet, 1)),
            Pose = W((Gesture.Crossed, 1), (Gesture.Sleeves, 0.9), (Gesture.Cheek, 0.8), (Gesture.Staff, 1), (Gesture.Hammer, 1), (Gesture.Bowl, 0.9),
                     (Gesture.Heart, 0.6), (Gesture.Prayer, 0.7), (Gesture.Candle, 0.5), (Gesture.Purse, 0.3), (Gesture.Spear, 0.2)),
            Collar = W((Neckline.None, 1.4), (Neckline.Cloak, 1), (Neckline.Fur, 0.7), (Neckline.High, 0.2)),
            Jewel = W((Trinket.None, 2), (Trinket.Sign, 0.8), (Trinket.Medallion, 0.25), (Trinket.Torc, 0.2)),
        },
        [Role.Outlaw] = new()
        {
            Garb = W((Headgear.Hood, 1.5), (Headgear.Bare, 1.2), (Headgear.Kerchief, 1), (Headgear.Helm, 0.4), (Headgear.Cap, 0.7), (Headgear.Brim, 0.5),
                     (Headgear.Coif, 0.4), (Headgear.Kettle, 0.4), (Headgear.Turban, 0.3), (Headgear.Veil, 0.4), (Headgear.Chaplet, 0.3)),
            Pose = W((Gesture.Dagger, 1.3), (Gesture.Sword, 0.9), (Gesture.Crossed, 1), (Gesture.Skull, 0.8), (Gesture.Cheek, 0.8), (Gesture.Purse, 0.8),
                     (Gesture.Spear, 0.5), (Gesture.Sleeves, 0.6), (Gesture.Key, 0.4), (Gesture.Oath, 0.3), (Gesture.Candle, 0.3), (Gesture.Hammer, 0.3)),
            Collar = W((Neckline.Cloak, 1.3), (Neckline.Fur, 1), (Neckline.None, 1), (Neckline.Gorget, 0.3)),
            Jewel = W((Trinket.None, 1.2), (Trinket.Torc, 0.8), (Trinket.Earrings, 0.7), (Trinket.Medallion, 0.3)),
            EyePatch = 0.12,
        },
        [Role.Pauper] = new()
        {
            Garb = W((Headgear.Hood, 1.5), (Headgear.Bare, 1.3), (Headgear.Kerchief, 1.2), (Headgear.Cap, 0.7), (Headgear.Brim, 0.5), (Headgear.Veil, 0.6),
                     (Headgear.Wimple, 0.2), (Headgear.Skullcap, 0.2), (Headgear.Chaplet, 0.4)),
            Pose = W((Gesture.Bowl, 1.4), (Gesture.Sleeves, 1), (Gesture.Crossed, 0.9), (Gesture.Cheek, 0.9), (Gesture.Candle, 0.6), (Gesture.Prayer, 0.8),
                     (Gesture.Staff, 0.8), (Gesture.Heart, 0.6), (Gesture.Skull, 0.4), (Gesture.Purse, 0.2)),
            Collar = W((Neckline.None, 1.6), (Neckline.Cloak, 1), (Neckline.Fur, 0.5), (Neckline.High, 0.1)),
            Jewel = W((Trinket.None, 2.4), (Trinket.Sign, 0.6), (Trinket.Torc, 0.15), (Trinket.Medallion, 0.1)),
            EyePatch = 0.06,
        },
    };

    /// <summary>A draw's weights under a role: the drawn set's own weights times the role's, the role's alone where
    /// the product leaves nothing.</summary>
    public static double[] Mask<T>(T[] names, double[] wt, Dictionary<T, double> role) where T : notnull
    {
        var o = new double[names.Length];
        for (int k = 0; k < names.Length; k++) o[k] = wt[k] * role.GetValueOrDefault(names[k], 0);
        if (o.Sum() <= 0) for (int k = 0; k < names.Length; k++) o[k] = role.GetValueOrDefault(names[k], 0);
        return o;
    }
}
