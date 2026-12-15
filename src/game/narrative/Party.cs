using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.Economy;

namespace Cathedral.Game.Narrative;

/// <summary>
/// Holds global, party-wide state that is not attached to any single party member: the purse.
///
/// <para>Coins have no weight and occupy no inventory slots. The purse is one count per coin, kept
/// by the coin's id (<see cref="Coin.Id"/>), and every member of the party spends from it alike. It
/// holds any coin of any coinage the world strikes: the empire's, the local realm's, a neighbour's.
/// Counts are stored by id and resolved against the world's coinage when read, so a purse can be
/// rebuilt from a save before the world it came from is published.</para>
/// </summary>
public class Party
{
    private readonly Dictionary<string, int> _counts = new();

    /// <summary>Every coin id held with its count (zeros dropped), in id order. What a save stores.</summary>
    public IReadOnlyDictionary<string, int> Counts
        => _counts.Where(kv => kv.Value > 0).OrderBy(kv => kv.Key, StringComparer.Ordinal)
                  .ToDictionary(kv => kv.Key, kv => kv.Value);

    public int Get(Coin coin) => _counts.GetValueOrDefault(coin.Id);

    public int Get(string coinId) => _counts.GetValueOrDefault(coinId);

    /// <summary>Adds (or, with a negative amount, removes) coins of one kind. Never drops below zero.</summary>
    public void Add(Coin coin, int amount) => Add(coin.Id, amount);

    public void Add(string coinId, int amount)
    {
        int n = Math.Max(0, _counts.GetValueOrDefault(coinId) + amount);
        if (n == 0) _counts.Remove(coinId); else _counts[coinId] = n;
    }

    public bool CanAfford(Coin coin, int amount) => Get(coin) >= amount;

    /// <summary>Spends coins of one kind if the party holds enough; false (and nothing changed) otherwise.</summary>
    public bool TrySpend(Coin coin, int amount)
    {
        if (amount < 0 || !CanAfford(coin, amount)) return false;
        Add(coin, -amount);
        return true;
    }

    /// <summary>
    /// Pays <paramref name="baseValue"/> base coins into the purse in <paramref name="system"/>'s coins,
    /// largest first. What no coin is small enough for is lost. Returns what was paid.
    /// </summary>
    public List<(Coin Coin, int Count)> AddValue(int baseValue, CoinSystem system)
    {
        var paid = system.PayOut(baseValue, out _);
        foreach (var (coin, n) in paid) Add(coin, n);
        return paid;
    }

    /// <summary>The coins held, resolved against the world (an id the world does not strike is left out).</summary>
    public List<(Coin Coin, int Count)> Holdings()
        => Counts.Select(kv => (Coin: Money.CoinById(kv.Key), Count: kv.Value))
                 .Where(h => h.Coin != null).Select(h => (h.Coin!, h.Count)).ToList();

    /// <summary>
    /// The purse for <c>inspect coins</c>: its worth in base coins (which nothing on screen shows) and
    /// one line per coin held, by id, name and coinage.
    /// </summary>
    public IEnumerable<string> CliLines()
    {
        var held = Holdings();
        yield return $"coins value={TotalValue} kinds={held.Count}";
        foreach (var (coin, n) in held)
            yield return $"coin {coin.Id} name={coin.Name} system={coin.System?.Id} count={n}";
    }

    /// <summary>The purse's whole worth in base coins at full value (for scripts and logs, never shown).</summary>
    public int TotalValue => Holdings().Sum(h => h.Coin.Value * h.Count);
}
