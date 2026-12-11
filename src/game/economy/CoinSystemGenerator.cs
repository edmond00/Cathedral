using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.History;
using Cathedral.Game.History.Generation;

namespace Cathedral.Game.Economy;

/// <summary>
/// Makes a coinage for a realm: two to six coins, each a whole number of base coins, the cheapest
/// stuff the smallest coin.
///
/// <para><b>Values.</b> The smallest coin is worth 1 base coin most of the time and up to 5 now and
/// then — a realm with no small change, where an egg is bought by overpaying for it. Each coin above is
/// the one below times a step drawn from the ratios real reckonings used (2, 3, 4, 5, 6, 8, 10, 12, 20,
/// 24, 25), and the top coin stops short of <see cref="MaxValue"/>: goods run from 1 to about 100 base
/// coins, and a coin worth more than a few hundred buys nothing a market sells.</para>
///
/// <para><b>Stuff, after the lore.</b> Gold and silver are the great coins, copper and bronze the
/// working ones, iron, lead, bone and clay the poor ones. <b>Salt ranks with silver</b>: the seas are
/// fresh and salt comes only from mines where a world's shells are cracked, so a mountain realm, where
/// those mines are, mints salt more often and gold more often too (Prunil's salt-guilds and Aurimont).
/// A realm of the forest or the steppe strikes iron and bone before it strikes gold.</para>
/// </summary>
public static class CoinSystemGenerator
{
    public const int MaxValue = 1500;

    private static readonly int[] Ratios = { 2, 3, 4, 5, 6, 8, 10, 12, 20, 24, 25 };
    private static readonly int[] RatioWeights = { 6, 8, 10, 8, 6, 7, 10, 10, 6, 4, 3 };

    /// <summary>How rich the ground the realm sits on is, for what it can strike coins of.</summary>
    public sealed record Ground(bool Mountainous, bool Forested, bool Coastal);

    public static CoinSystem Generate(Random rng, WorldLanguage names, string id, Realm? realm, string place,
                                      HistoricFigure? ruler, Ground ground, ISet<string> takenNames, WorldIcons icons,
                                      ISet<string> takenSystemNames)
    {
        int count = Weighted(rng, new[] { 2, 3, 4, 5, 6 }, new[] { 12, 28, 32, 18, 10 });
        var values = DrawValues(rng, count);
        var materials = DrawMaterials(rng, values.Count, ground);

        var coins = new List<Coin>();
        for (int i = 0; i < values.Count; i++)
            coins.Add(CoinGenerator.Make(rng, names, $"{id}.{i}", materials[i], values[i], takenNames, icons,
                                         ruler: i == values.Count - 1 || rng.Next(4) == 0 ? ruler?.Name : null));

        string name = SystemName(rng, realm, place, ruler, coins, takenSystemNames);
        return new CoinSystem(id, name, coins);
    }

    /// <summary>
    /// Ascending values: the smallest, then each the last times a ratio, under <see cref="MaxValue"/>.
    /// A ratio is drawn only among those that leave room for the coins still to come (each at least
    /// twice the last), so a reckoning of five or six coins climbs by small steps and one of two may
    /// leap by twenty; only when not even doubling fits does it stop short.
    /// </summary>
    public static List<int> DrawValues(Random rng, int count)
    {
        var values = new List<int> { Weighted(rng, new[] { 1, 2, 3, 4, 5 }, new[] { 62, 14, 9, 8, 7 }) };
        while (values.Count < count)
        {
            int still = count - values.Count - 1;          // coins to come after this one
            long room = MaxValue >> still;                  // each of them needs at least a doubling
            var fits = Ratios.Select((r, i) => (r, w: RatioWeights[i])).Where(t => (long)values[^1] * t.r <= room).ToList();
            if (fits.Count == 0) break;
            values.Add(values[^1] * Weighted(rng, fits.Select(t => t.r).ToArray(), fits.Select(t => t.w).ToArray()));
        }
        if (values.Count < 2) values.Add(values[0] * 4);
        return values;
    }

    /// <summary>A stuff per coin, cheapest first, drawn without repeating while the list allows.</summary>
    public static List<CoinMaterial> DrawMaterials(Random rng, int count, Ground ground)
    {
        var weights = new Dictionary<CoinMaterial, int>
        {
            [CoinMaterial.Clay] = 3, [CoinMaterial.Bone] = ground.Forested ? 6 : 3, [CoinMaterial.Lead] = 4,
            [CoinMaterial.Iron] = ground.Forested ? 10 : 7, [CoinMaterial.Tin] = 4,
            [CoinMaterial.Copper] = 14, [CoinMaterial.Bronze] = 10, [CoinMaterial.Glass] = 3,
            [CoinMaterial.Salt] = ground.Mountainous ? 14 : 6,
            [CoinMaterial.Silver] = 13, [CoinMaterial.Electrum] = 4,
            [CoinMaterial.Gold] = ground.Mountainous ? 12 : ground.Forested ? 5 : 8,
        };

        var chosen = new List<CoinMaterial>();
        // The great coin of most systems is a precious one: draw it first among the precious stuffs,
        // so a five-coin system is not five shades of base metal.
        if (count >= 3 || rng.Next(2) == 0)
        {
            var precious = new[] { CoinMaterial.Gold, CoinMaterial.Silver, CoinMaterial.Salt, CoinMaterial.Electrum };
            chosen.Add(Weighted(rng, precious, precious.Select(m => weights[m]).ToArray()));
        }
        while (chosen.Count < count)
        {
            var pool = weights.Keys.Where(m => !chosen.Contains(m)).ToArray();
            if (pool.Length == 0) pool = weights.Keys.ToArray();
            chosen.Add(Weighted(rng, pool, pool.Select(m => weights[m]).ToArray()));
        }
        return chosen.OrderBy(m => m.Rank()).ThenBy(m => (int)m).ToList();
    }

    private static string SystemName(Random rng, Realm? realm, string place, HistoricFigure? ruler, List<Coin> coins,
                                     ISet<string> taken)
    {
        string top = coins[^1].Name;
        string firstName = ruler?.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? place;
        string[] options =
        {
            $"{place} reckoning",
            $"{place} standard",
            $"coinage of {firstName}",
            $"{Capital(top)} money",
            $"{place} mint",
            $"{Capital(top)} reckoning",
        };
        int start = rng.Next(options.Length);
        for (int i = 0; i < options.Length; i++)
        {
            string n = options[(start + i) % options.Length];
            if (taken.Add(n)) return n;
        }
        string fallback = $"new {place} reckoning";
        for (int k = 2; !taken.Add(fallback); k++) fallback = $"{place} reckoning {k}";
        return fallback;
    }

    public static string Capital(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];

    public static T Weighted<T>(Random rng, IReadOnlyList<T> items, IReadOnlyList<int> weights)
    {
        int total = weights.Sum();
        int roll = rng.Next(total);
        for (int i = 0; i < items.Count; i++)
            if ((roll -= weights[i]) < 0) return items[i];
        return items[^1];
    }
}

/// <summary>
/// The empire's coinage, written from the lore (<c>lore/10_culture_and_daily_life.md</c>, section 4),
/// never generated: the same on every world it reached.
///
/// <list type="table">
/// <item><term>pellet</term><description>copper, small change: 1 base coin</description></item>
/// <item><term>scute</term><description>silver, the working coin, 12 pellets: "a scute a day was a soldier's pay"</description></item>
/// <item><term>aquila</term><description>gold, "the Lame", the one-legged emperor and "o(": 20 scutes</description></item>
/// <item><term>ember</term><description>gold, the Cosmic Empire's crowned ember: one aquila</description></item>
/// <item><term>pearl</term><description>gold, the Nine Pearls' coin struck at Aurimont, nine pearls round the rim: 1½ aquilae</description></item>
/// </list>
/// </summary>
public static class ImperialCoinage
{
    public const string SystemId = "imperial";

    public static CoinSystem Create() => new(SystemId, "Imperial coinage", new[]
    {
        new Coin("imperial.pellet", "pellet", "pellets", '⊚', CoinMaterial.Copper, 1),
        new Coin("imperial.scute",  "scute",  "scutes",  '◉', CoinMaterial.Silver, 12),
        new Coin("imperial.aquila", "aquila", "aquilae", '⎊', CoinMaterial.Gold,   240),
        new Coin("imperial.ember",  "ember",  "embers",  '✹', CoinMaterial.Gold,   240, Config.Colors.Ochre),
        new Coin("imperial.pearl",  "pearl",  "pearls",  '❂', CoinMaterial.Gold,   360, Config.Colors.LightYellow),
    }, imperial: true);
}
