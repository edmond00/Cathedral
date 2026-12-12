using System;
using System.Collections.Generic;
using System.Linq;
using OpenTK.Mathematics;

namespace Cathedral.Game.Economy;

/// <summary>
/// What a coin is struck (or cut, or pressed) from. Decides its colour, the shapes it may take and
/// where it sits among its system's coins: a cheaper stuff is a smaller coin.
///
/// <para>Salt ranks with silver, as the lore has it: the seas of an eggmoon are fresh, and salt reaches
/// the ground only where the shells are cracked (Vu, Prunil), so a compressed salt bar was money.</para>
/// </summary>
public enum CoinMaterial
{
    Clay,
    Bone,
    Lead,
    Iron,
    Tin,
    Copper,
    Bronze,
    Glass,
    Salt,
    Silver,
    Electrum,
    Gold,
}

public static class CoinMaterials
{
    /// <summary>How precious the stuff is: a system orders its coins by it, the cheapest smallest.</summary>
    public static int Rank(this CoinMaterial m) => m switch
    {
        CoinMaterial.Clay     => 0,
        CoinMaterial.Bone     => 1,
        CoinMaterial.Lead     => 1,
        CoinMaterial.Iron     => 2,
        CoinMaterial.Tin      => 2,
        CoinMaterial.Copper   => 3,
        CoinMaterial.Bronze   => 3,
        CoinMaterial.Glass    => 4,
        CoinMaterial.Salt     => 5,
        CoinMaterial.Silver   => 6,
        CoinMaterial.Electrum => 7,
        CoinMaterial.Gold     => 8,
        _                     => 0,
    };

    /// <summary>The word for the stuff, as it reads in a coin's name ("salt cake", "iron ring").</summary>
    public static string Word(this CoinMaterial m) => m.ToString().ToLowerInvariant();

    /// <summary>
    /// The coin's colour, always one of the game's three hues: gold and the warm metals yellow, the
    /// white metals and salt grey. Nothing a player sees is red, green or blue, and a coin is no
    /// exception: copper is an ochre, not an orange.
    /// </summary>
    public static Vector4 Color(this CoinMaterial m) => m switch
    {
        CoinMaterial.Gold     => Config.Colors.CoinGold,
        CoinMaterial.Electrum => Config.Colors.LightYellow,
        CoinMaterial.Silver   => Config.Colors.CoinSilver,
        CoinMaterial.Salt     => Config.Colors.White,
        CoinMaterial.Glass    => Config.Colors.Gray90,
        CoinMaterial.Bronze   => Config.Colors.Ochre,
        CoinMaterial.Copper   => Config.Colors.CoinCopper,
        CoinMaterial.Tin      => Config.Colors.MediumGray60,
        CoinMaterial.Iron     => Config.Colors.MediumGray50,
        CoinMaterial.Lead     => Config.Colors.DarkGray40,
        CoinMaterial.Bone     => Config.Colors.LightGray85,
        CoinMaterial.Clay     => Config.Colors.DarkYellowGrey,
        _                     => Config.Colors.LightGray75,
    };
}

/// <summary>
/// One kind of coin: a name and an icon (a glyph in a colour), and what it is worth in base coins.
///
/// <para><b>The base coin is the economy's unit and is never shown.</b> Every price and wage is
/// counted in it, the way a price used to be counted in copper; a player only ever sees real coins,
/// each worth some whole number of base coins. Nothing in the UI may print a value in base coins:
/// that number is what the haggling hides.</para>
///
/// <para>A coin belongs to exactly one <see cref="CoinSystem"/>. Realms that share coins share the
/// system, not single coins.</para>
/// </summary>
public sealed class Coin
{
    public Coin(string id, string name, string plural, char glyph, CoinMaterial material, int value, Vector4? color = null)
    {
        Id = id;
        Name = name;
        Plural = plural;
        Glyph = glyph;
        Material = material;
        Value = Math.Max(1, value);
        Color = color ?? material.Color();
    }

    /// <summary>Stable across regenerations of the same world: what a save stores.</summary>
    public string Id { get; }

    /// <summary>Singular, lower case: "aquila", "salt cake".</summary>
    public string Name { get; internal set; }

    public string Plural { get; internal set; }

    public char Glyph { get; internal set; }

    public Vector4 Color { get; }

    public CoinMaterial Material { get; }

    /// <summary>Worth in base coins. Hidden from the player.</summary>
    public int Value { get; }

    /// <summary>The system that strikes it. Set once, when the system is built.</summary>
    public CoinSystem System { get; internal set; } = null!;

    /// <summary>"an aquila", "a salt cake".</summary>
    public string WithArticle() => $"{Article(Name)} {Name}";

    /// <summary>"1 aquila", "3 aquilae".</summary>
    public string Count(int n) => $"{n} {(n == 1 ? Name : Plural)}";

    public static string Article(string word)
        => word.Length > 0 && "aeiou".Contains(char.ToLowerInvariant(word[0])) ? "an" : "a";

    /// <summary>An English plural for a coin name, the last word inflected ("salt cakes", "iron nails").</summary>
    public static string Pluralise(string name)
    {
        if (name.Length == 0) return name;
        if (name.EndsWith("s") || name.EndsWith("x") || name.EndsWith("sh") || name.EndsWith("ch") || name.EndsWith("z"))
            return name + "es";
        if (name.Length > 1 && name.EndsWith("y") && !"aeiou".Contains(name[^2])) return name[..^1] + "ies";
        return name + "s";
    }

    public override string ToString() => $"{Name} ({Value})";
}

/// <summary>
/// A set of two to six coins struck together and reckoned against each other, under one name: the
/// imperial coinage, "the Varsk reckoning". Realms use a system; several realms may share one.
/// </summary>
public sealed class CoinSystem
{
    public CoinSystem(string id, string name, IEnumerable<Coin> coins, bool imperial = false)
    {
        Id = id;
        Name = name;
        IsImperial = imperial;
        Coins = coins.OrderBy(c => c.Value).ThenBy(c => c.Material.Rank()).ToList();
        foreach (var c in Coins) c.System = this;
    }

    public string Id { get; }

    /// <summary>What the UI calls it: "Imperial coinage", "the Varsk reckoning".</summary>
    public string Name { get; internal set; }

    public bool IsImperial { get; }

    /// <summary>Cheapest first.</summary>
    public IReadOnlyList<Coin> Coins { get; }

    public Coin Smallest => Coins[0];
    public Coin Largest => Coins[^1];

    /// <summary>The realm that first struck it, if a generated one did.</summary>
    public Cathedral.Game.History.Realm? Origin { get; internal set; }

    /// <summary>When it was first struck. Unknown for the imperial coinage, which predates every world.</summary>
    public Cathedral.Game.History.HistoricDate Minted { get; internal set; } = Cathedral.Game.History.HistoricDate.Unknown;

    /// <summary>The system it replaced, for a reform; null for a coinage of its own.</summary>
    public CoinSystem? ReformOf { get; internal set; }

    /// <summary>
    /// <paramref name="value"/> base coins paid out in this system's coins, largest first; whatever no
    /// coin is small enough to pay is lost (<paramref name="remainder"/>). A realm with no small change
    /// pays a small debt with nothing.
    /// </summary>
    public List<(Coin Coin, int Count)> PayOut(int value, out int remainder)
    {
        var result = new List<(Coin, int)>();
        remainder = Math.Max(0, value);
        for (int i = Coins.Count - 1; i >= 0 && remainder > 0; i--)
        {
            int n = remainder / Coins[i].Value;
            if (n <= 0) continue;
            result.Add((Coins[i], n));
            remainder -= n * Coins[i].Value;
        }
        result.Reverse();
        return result;
    }

    /// <summary>
    /// The coin at a rank of the system: <see cref="CoinRank.Highest"/> its largest,
    /// <see cref="CoinRank.Middle"/> one in the middle (rounded up), <see cref="CoinRank.Lowest"/> its smallest.
    /// </summary>
    public Coin AtRank(CoinRank rank) => rank switch
    {
        CoinRank.Highest => Largest,
        CoinRank.Middle  => Coins[Coins.Count / 2],
        _                => Smallest,
    };

    public override string ToString()
        => $"{Name}: " + string.Join(", ", Coins.Select(c => $"{c.Name}={c.Value}"));
}

/// <summary>A coin named by its standing in a system rather than by its name, for grants written
/// before anyone knows which realm the player will be born in.</summary>
public enum CoinRank
{
    Lowest,
    Middle,
    Highest,
}
