using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.History;

namespace Cathedral.Game.Economy;

/// <summary>What happened to a realm's money.</summary>
public enum CoinageChange
{
    /// <summary>The realm strikes a coinage of its own, its first.</summary>
    Minted,
    /// <summary>A ruler replaces the realm's coinage with a new one.</summary>
    Reformed,
    /// <summary>The realm takes up a coinage another strikes.</summary>
    Adopted,
    /// <summary>The realm keeps the coinage of the realm it came out of.</summary>
    Kept,
    /// <summary>The empire's coinage is imposed on the realm.</summary>
    Imposed,
    /// <summary>After the Hatching, the realm goes back to a coinage it had before the empire's.</summary>
    Restored,
}

/// <summary>A realm's money changes. Kept in <see cref="WorldCoinage.Events"/>, not in the chronology.</summary>
public sealed class CoinageEvent : HistoricEvent
{
    public CoinageEvent(HistoricDate date, Realm realm, CoinSystem system, CoinageChange change, CoinSystem? previous)
        : base(date, HistoryScope.World)
    {
        Realm = realm;
        System = system;
        Change = change;
        Previous = previous;
    }

    public Realm Realm { get; }
    public CoinSystem System { get; }
    public CoinageChange Change { get; }
    public CoinSystem? Previous { get; }

    public override IEnumerable<HistoricInfo> Involved => new HistoricInfo[] { Realm };

    // Every sentence takes the coinage for its subject: a realm's name is singular or plural as it
    // happens to be ("the Kingdom of X", "the Clans of Y"), and a verb after it agrees with one only.
    public override string Describe() => Change switch
    {
        CoinageChange.Minted   => $"The {System.Name} is struck by {Realm.Name}: {Coins()}.",
        CoinageChange.Reformed => $"The {Previous?.Name} is replaced by the {System.Name} under {Realm.Ruler?.Name ?? Realm.Name}: {Coins()}.",
        CoinageChange.Adopted  => $"The {System.Name} is taken up by {Realm.Name}.",
        CoinageChange.Kept     => $"The {System.Name} is kept by {Realm.Name}, which was born with it.",
        CoinageChange.Imposed  => $"The {System.Name} is imposed on {Realm.Name}.",
        CoinageChange.Restored => $"The {System.Name} comes back to {Realm.Name} in place of the {Previous?.Name}.",
        _                      => $"The money of {Realm.Name} changes.",
    };

    private string Coins() => string.Join(", ", System.Coins.Select(c => c.Name));
}

/// <summary>
/// A world's money: every coinage ever struck on it, which realm reckons in which today, and the
/// story of how that came about.
///
/// <para>Built by <see cref="CoinageHistory"/> from the finished history, regenerated with it and
/// never saved; a save stores only coin ids, which come out the same from the same seed.</para>
/// </summary>
public sealed class WorldCoinage
{
    public const int MinSystems = 3;
    public const int MaxSystems = 10;

    internal WorldCoinage(WorldHistory history) => History = history;

    public WorldHistory History { get; }

    /// <summary>Every coinage the world has known, in the order it was struck (the empire's first, if it came).</summary>
    public List<CoinSystem> AllSystems { get; } = new();

    /// <summary>
    /// The coinages of the world today: those a standing realm reckons in, plus — only when fewer than
    /// <see cref="MinSystems"/> realms stand — older ones still passed from hand to hand. Between
    /// <see cref="MinSystems"/> and <see cref="MaxSystems"/>; the purse lists exactly these.
    /// </summary>
    public List<CoinSystem> Current { get; } = new();

    /// <summary>The empire's coinage, or null on a world it never reached.</summary>
    public CoinSystem? Imperial { get; internal set; }

    public List<CoinageEvent> Events { get; } = new();

    private readonly Dictionary<Realm, CoinSystem> _byRealm = new();
    private readonly Dictionary<string, Coin> _coins = new();

    internal void Set(Realm realm, CoinSystem system) => _byRealm[realm] = system;

    internal void Register(CoinSystem system)
    {
        AllSystems.Add(system);
        foreach (var c in system.Coins) _coins[c.Id] = c;
    }

    /// <summary>The coinage <paramref name="realm"/> reckons in (today, once built), or null.</summary>
    public CoinSystem? SystemOf(Realm realm) => _byRealm.GetValueOrDefault(realm);

    public Coin? CoinById(string id) => _coins.GetValueOrDefault(id);

    public IEnumerable<Coin> AllCoins => AllSystems.SelectMany(s => s.Coins);

    /// <summary>Standing realms that reckon in <paramref name="system"/>.</summary>
    public IEnumerable<Realm> RealmsUsing(CoinSystem system)
        => History.LivingRealms.Where(r => SystemOf(r) == system);

    /// <summary>
    /// The coinage spoken in <paramref name="region"/>: its holder's, else the nearest held region's
    /// holder's, else the most widely used. Never null on a built world.
    /// </summary>
    public CoinSystem SystemOfRegion(int region)
    {
        var regions = History.Geography.Regions;
        if (region < 0 || region >= regions.Count) return MostUsed;
        var seen = new HashSet<int> { region };
        var frontier = new List<int> { region };
        while (frontier.Count > 0)
        {
            foreach (int r in frontier)
                if (History.OwnerOf(r) is { } owner && SystemOf(owner) is { } s) return s;
            var next = new List<int>();
            foreach (int r in frontier)
                foreach (int n in regions[r].Neighbours)
                    if (seen.Add(n)) next.Add(n);
            frontier = next;
        }
        return MostUsed;
    }

    /// <summary>The coinage the most standing realms reckon in (ties: the oldest).</summary>
    public CoinSystem MostUsed
        => Current.OrderByDescending(s => RealmsUsing(s).Count()).ThenBy(s => AllSystems.IndexOf(s)).First();

    /// <summary>One line per coinage of today, for the CLI and the audit.</summary>
    public string Summary()
    {
        var lines = new List<string> { $"{Current.Count} coinage(s) today, {AllSystems.Count} ever struck." };
        foreach (var s in Current)
        {
            var users = RealmsUsing(s).Select(r => r.Name).ToList();
            lines.Add($"  {s.Name}{(s.IsImperial ? " [imperial]" : "")}: "
                    + string.Join(", ", s.Coins.Select(c => $"{c.Name} {c.Glyph} ={c.Value}"))
                    + $" — {(users.Count == 0 ? "still passed from hand to hand" : string.Join("; ", users))}");
        }
        return string.Join("\n", lines);
    }
}
