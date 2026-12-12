using System;
using System.Collections.Generic;
using System.Linq;

namespace Cathedral.Game.Economy;

/// <summary>
/// The money of the world being played, for the game to read: which coins exist, which coinage is
/// spoken where the party stands, and what a coin is worth there.
///
/// <para>Published by <c>MicroworldInterface</c> once the world and its history are built, as
/// <see cref="History.WorldSites"/> is. Audits and tests that build scenes with no world behind them
/// get the empire's coinage as the money of everywhere, so nothing that pays or prices needs a world
/// to run.</para>
///
/// <para><b>Local and foreign.</b> The coinage of the realm holding the region the party stands in is
/// local and counts at its full worth; every other coin counts at <see cref="ForeignRate"/> of it,
/// whoever struck it, the empire included. A trader takes a foreign coin, but at a loss.</para>
/// </summary>
public static class Money
{
    /// <summary>What a coin of another coinage is worth to a trader, against its full worth at home.</summary>
    public const double ForeignRate = 0.8;

    private static WorldCoinage? _world;
    private static Func<int, int>? _regionOfVertex;
    private static Func<int>? _avatarVertex;
    private static CoinSystem? _fallback;

    public static WorldCoinage? World => _world;

    public static void Publish(WorldCoinage? world, Func<int, int>? regionOfVertex, Func<int>? avatarVertex)
    {
        _world = world;
        _regionOfVertex = regionOfVertex;
        _avatarVertex = avatarVertex;
    }

    public static void Clear() => Publish(null, null, null);

    /// <summary>The empire's coinage, standing in for every coinage when no world is published.</summary>
    private static CoinSystem Fallback => _fallback ??= ImperialCoinage.Create();

    /// <summary>The coinages of the world today, in the order the purse lists them (local first).</summary>
    public static IReadOnlyList<CoinSystem> Systems
    {
        get
        {
            if (_world == null) return new[] { Fallback };
            var local = LocalSystem;
            var list = new List<CoinSystem>();
            if (_world.Current.Contains(local)) list.Add(local);
            list.AddRange(_world.Current.Where(s => s != local));
            return list;
        }
    }

    /// <summary>The coinage spoken where the party stands.</summary>
    public static CoinSystem LocalSystem
        => _avatarVertex != null ? SystemAt(_avatarVertex()) : _world?.MostUsed ?? Fallback;

    /// <summary>The coinage spoken at <paramref name="vertex"/> (a location id is its vertex).</summary>
    public static CoinSystem SystemAt(int vertex)
    {
        if (_world == null) return Fallback;
        int region = _regionOfVertex?.Invoke(vertex) ?? -1;
        return _world.SystemOfRegion(region);
    }

    /// <summary>The coin a save or a script names, or null when this world struck none by that id.</summary>
    public static Coin? CoinById(string id)
    {
        if (_world != null) return _world.CoinById(id);
        return Fallback.Coins.FirstOrDefault(c => c.Id == id);
    }

    /// <summary>A coin of today's coinages by its name or plural, for scripts.</summary>
    public static Coin? CoinByName(string name)
        => Systems.SelectMany(s => s.Coins).FirstOrDefault(c =>
            string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)
            || string.Equals(c.Plural, name, StringComparison.OrdinalIgnoreCase)
            || string.Equals(c.Id, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>The world's money for <c>inspect coinage</c>: which coinage is local, then each of today's.</summary>
    public static IEnumerable<string> CliLines()
    {
        var local = LocalSystem;
        var systems = Systems;
        yield return $"coinage local={local.Id} systems={systems.Count} world={(_world != null ? "yes" : "no")}";
        foreach (var s in systems)
            yield return $"coinage system {s.Id} name=\"{s.Name}\" realms={_world?.RealmsUsing(s).Count() ?? 0} "
                       + $"coins={string.Join(",", s.Coins.Select(c => $"{c.Name}:{c.Value}"))}";
    }

    /// <summary>The names of the living realms that strike <paramref name="system"/> today.</summary>
    public static IReadOnlyList<string> RealmsUsing(CoinSystem system)
        => _world?.RealmsUsing(system).Select(r => r.Name).ToList() ?? new List<string>();

    public static bool IsLocal(Coin coin, CoinSystem? local = null) => coin.System == (local ?? LocalSystem);

    /// <summary>What <paramref name="count"/> of a coin are worth to a trader of <paramref name="local"/>, in base coins (not rounded).</summary>
    public static double WorthTo(Coin coin, int count, CoinSystem local)
        => coin.Value * (double)count * (coin.System == local ? 1.0 : ForeignRate);

    /// <summary>The whole of an offer, in base coins, rounded down: a fraction of a coin buys nothing.</summary>
    public static int WorthTo(IEnumerable<(Coin Coin, int Count)> offer, CoinSystem local)
        => (int)Math.Floor(offer.Sum(o => WorthTo(o.Coin, o.Count, local)) + 1e-9);
}
