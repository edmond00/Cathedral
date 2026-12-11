using System;
using System.Collections.Generic;
using Cathedral.Game.Economy;
using Cathedral.Game.Narrative;

namespace Cathedral.Game;

/// <summary>
/// <c>--grant-coins &lt;coin=n[,coin=n…]&gt;</c>: puts coins straight into a new party's purse.
///
/// <para><b>What it is for.</b> The purse starts with whatever the childhood gave (or the random kit of
/// <c>--skip-childhood</c>), and the coins a world strikes are generated, so a script about the trade
/// menu could not otherwise know what it holds. A coin is named by <c>low</c>, <c>middle</c> or
/// <c>high</c> — that rank of the coinage spoken where the party wakes, which is what keeps a script
/// independent of generated names — or by a coin's name or id.</para>
///
/// <para>Inert at its default. An unknown coin is reported on stderr and skipped.</para>
/// </summary>
public static class GrantCoinsMode
{
    /// <summary>(coin, count) pairs from the command line. Empty means the flag was not passed.</summary>
    public static IReadOnlyList<(string Coin, int Count)> Grants { get; set; } = Array.Empty<(string, int)>();

    public static void ApplyIfActive(Protagonist protagonist)
    {
        foreach (var (name, n) in Grants)
        {
            var coin = name.ToLowerInvariant() switch
            {
                "low" or "lowest"   => Money.LocalSystem.AtRank(CoinRank.Lowest),
                "middle"            => Money.LocalSystem.AtRank(CoinRank.Middle),
                "high" or "highest" => Money.LocalSystem.AtRank(CoinRank.Highest),
                _                   => Money.CoinByName(name),
            };
            if (coin == null) { Console.Error.WriteLine($"[debug] --grant-coins: no coin '{name}' — skipped."); continue; }
            protagonist.Party.Add(coin, n);
            Console.WriteLine($"*** --grant-coins: party starts with {coin.Count(n)} ***");
        }
    }
}
