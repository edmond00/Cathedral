using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using Cathedral.Glyph;
using Cathedral.Glyph.Microworld;
using Cathedral.Game.History;

namespace Cathedral.Game.Economy;

/// <summary>
/// <c>--coinage-audit [count] [out.json]</c>: generates the history of <c>count</c> moons (40 by
/// default), headless, and reports their money: how many coinages each world holds today, how many
/// coins a coinage has, what they are made of and worth, how many realms share one, how often the
/// empire's is still in use. Fails a world outside 3–10 coinages, a standing realm with none, a
/// coinage without a coin worth less than <see cref="CoinSystemGenerator.MaxValue"/>, and two coins of
/// one world that share a name or an icon.
///
/// <para>The same checks run inside <c>--history-audit</c> (<see cref="Check"/>) on its sample.</para>
/// </summary>
public static class CoinageAudit
{
    public static void Check(List<string> faults, string where, WorldHistory h)
    {
        var c = h.Coinage;
        if (c == null) { faults.Add($"{where}: no coinage was built"); return; }

        if (c.Current.Count < WorldCoinage.MinSystems || c.Current.Count > WorldCoinage.MaxSystems)
            faults.Add($"{where}: {c.Current.Count} coinages today, outside {WorldCoinage.MinSystems}–{WorldCoinage.MaxSystems}");
        foreach (var r in h.LivingRealms)
            if (c.SystemOf(r) is not { } s) faults.Add($"{where}: {r.Name} stands with no coinage");
            else if (!c.Current.Contains(s)) faults.Add($"{where}: {r.Name} reckons in {s.Name}, which is not among today's");

        foreach (var s in c.AllSystems)
        {
            if (s.Coins.Count < 2 || s.Coins.Count > 6) faults.Add($"{where}: {s.Name} has {s.Coins.Count} coins");
            for (int i = 1; i < s.Coins.Count; i++)
                if (s.Coins[i].Value < s.Coins[i - 1].Value) faults.Add($"{where}: {s.Name} is not ordered by value");
            if (!s.IsImperial && s.Smallest.Value > 5) faults.Add($"{where}: {s.Name}'s smallest coin is worth {s.Smallest.Value}");
        }

        // Names and icons need only be apart among the coinages passing today: the purse lists those.
        var all = c.Current.SelectMany(s => s.Coins).ToList();
        foreach (var dup in c.AllCoins.GroupBy(x => x.Id).Where(g => g.Count() > 1))
            faults.Add($"{where}: {dup.Count()} coins have the id {dup.Key}");
        foreach (var dup in all.GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
            faults.Add($"{where}: {dup.Count()} coins are called {dup.Key}");
        foreach (var dup in c.Current.SelectMany(s => s.Coins).GroupBy(x => (x.Glyph, x.Color)).Where(g => g.Count() > 1))
            faults.Add($"{where}: {string.Join(" and ", dup.Select(x => x.Name))} share the icon {dup.Key.Glyph}");
        foreach (var dup in c.Current.GroupBy(s => s.Name, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
            faults.Add($"{where}: two coinages are called {dup.Key}");
        foreach (var coin in all)
            if (!coin.Name.All(ch => ch < 128)) faults.Add($"{where}: the coin name {coin.Name} is not ASCII");
    }

    public static string BuildReport(int count, string? jsonPath)
    {
        var sb = new StringBuilder();
        var faults = new List<string>();
        sb.AppendLine("COINAGE AUDIT");
        sb.AppendLine("=============");
        var (positions, triangles) = IcosphereGeometry.Build(Config.GlyphSphere.SphereSubdivisions, Config.GlyphSphere.SphereRadius);
        var adjacency = IcosphereGeometry.Adjacency(positions.Count, triangles);

        var worlds = new List<object>();
        var systemsPerWorld = new List<int>();
        var coinsPerSystem = new List<int>();
        var realmsPerSystem = new List<int>();
        var materials = new Dictionary<string, int>();
        var smallest = new Dictionary<int, int>();
        var changes = new Dictionary<string, int>();
        var topValues = new List<int>();
        int imperialWorlds = 0, worldsWithEmpire = 0, generated = 0;

        sb.AppendLine("  moon  world            status     realms  coinages  imperial  events");
        for (int ordinal = 0; ordinal < count; ordinal++)
        {
            int seed = SkyMoons.WorldSeed(ordinal);
            var world = HeadlessWorld.Build(seed, positions, adjacency);
            var geography = HistoryGeography.Build(world.Regions, world.VertexCount, v => world.Adjacency[v], v => world.Biome[v],
                                                   world.Variant.Shape.SettlementDensity);
            WorldHistory h;
            try { h = WorldHistoryGenerator.Generate(geography, seed); }
            catch (Exception ex) { faults.Add($"moon {ordinal}: generation threw {ex.Message}"); continue; }
            generated++;
            var c = h.Coinage!;
            string where = $"moon {ordinal} ({h.World.Name})";
            Check(faults, where, h);

            bool imperialNow = c.Current.Any(s => s.IsImperial);
            if (h.World.Status != ImperialStatus.Unvisited) worldsWithEmpire++;
            if (imperialNow) imperialWorlds++;
            systemsPerWorld.Add(c.Current.Count);
            foreach (var s in c.Current)
            {
                coinsPerSystem.Add(s.Coins.Count);
                realmsPerSystem.Add(c.RealmsUsing(s).Count());
                if (!s.IsImperial)
                {
                    smallest[s.Smallest.Value] = smallest.GetValueOrDefault(s.Smallest.Value) + 1;
                    topValues.Add(s.Largest.Value);
                }
                foreach (var coin in s.Coins)
                    materials[coin.Material.ToString()] = materials.GetValueOrDefault(coin.Material.ToString()) + 1;
            }
            foreach (var e in c.Events) changes[e.Change.ToString()] = changes.GetValueOrDefault(e.Change.ToString()) + 1;

            sb.AppendLine($"  {ordinal,4}  {Trim(h.World.Name, 15),-15}  {h.World.Status,-9}  {h.LivingRealms.Count(),6}  {c.Current.Count,8}  {(imperialNow ? "yes" : "-"),8}  {c.Events.Count,6}");

            worlds.Add(new
            {
                moon = ordinal,
                name = h.World.Name,
                status = h.World.Status.ToString(),
                realms = h.LivingRealms.Count(),
                regions = geography.Regions.Count,
                systems = c.Current.Select(s => new
                {
                    id = s.Id,
                    name = s.Name,
                    imperial = s.IsImperial,
                    minted = s.Minted.IsKnown ? s.Minted.ToString() : null,
                    origin = s.Origin?.Name,
                    realms = c.RealmsUsing(s).Select(r => new { name = r.Name, regions = r.Regions.Count }).ToList(),
                    coins = s.Coins.Select(k => new
                    {
                        id = k.Id, name = k.Name, plural = k.Plural, glyph = k.Glyph.ToString(), material = k.Material.ToString(),
                        value = k.Value, color = $"#{(int)(k.Color.X * 255):X2}{(int)(k.Color.Y * 255):X2}{(int)(k.Color.Z * 255):X2}",
                    }).ToList(),
                }).ToList(),
                story = c.Events.Select(e => new { date = e.Date.ToString(), change = e.Change.ToString(), text = e.Describe() }).ToList(),
                everStruck = c.AllSystems.Count,
            });
        }

        sb.AppendLine();
        sb.AppendLine("STATS");
        sb.AppendLine($"  worlds: {generated}");
        sb.AppendLine($"  coinages per world: {Dist(systemsPerWorld)}");
        sb.AppendLine($"  coins per coinage:  {Dist(coinsPerSystem)}");
        sb.AppendLine($"  realms per coinage: {Dist(realmsPerSystem)}");
        sb.AppendLine($"  smallest coin (generated): {string.Join(", ", smallest.OrderBy(k => k.Key).Select(k => $"{k.Key}: {k.Value}"))}");
        sb.AppendLine($"  imperial coinage still in use on {imperialWorlds} of {worldsWithEmpire} worlds the empire reached");
        sb.AppendLine($"  stuff: {string.Join(", ", materials.OrderByDescending(k => k.Value).Select(k => $"{k.Key} {k.Value}"))}");
        sb.AppendLine($"  changes: {string.Join(", ", changes.OrderByDescending(k => k.Value).Select(k => $"{k.Key} {k.Value}"))}");
        sb.AppendLine();
        sb.AppendLine("FAULTS");
        if (faults.Count == 0) sb.AppendLine("  No faults.");
        foreach (var f in faults) sb.AppendLine("  ✗ " + f);

        if (jsonPath != null)
        {
            var doc = new
            {
                worlds,
                stats = new
                {
                    worlds = generated,
                    systemsPerWorld = Histogram(systemsPerWorld),
                    coinsPerSystem = Histogram(coinsPerSystem),
                    realmsPerSystem = Histogram(realmsPerSystem),
                    smallest,
                    topValues = Histogram(topValues.Select(v => v < 50 ? 1 : v < 200 ? 2 : v < 600 ? 3 : 4).ToList()),
                    materials,
                    changes,
                    imperialWorlds,
                    worldsWithEmpire,
                },
                faults,
            };
            System.IO.File.WriteAllText(jsonPath, JsonSerializer.Serialize(doc, new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            }));
            sb.AppendLine($"Wrote {jsonPath}");
        }
        return sb.ToString();
    }

    private static Dictionary<int, int> Histogram(List<int> xs)
        => xs.GroupBy(x => x).OrderBy(g => g.Key).ToDictionary(g => g.Key, g => g.Count());

    private static string Dist(List<int> xs) => xs.Count == 0 ? "-"
        : $"min {xs.Min()}, mean {xs.Average().ToString("0.0", CultureInfo.InvariantCulture)}, max {xs.Max()}  ("
          + string.Join(" ", Histogram(xs).Select(k => $"{k.Key}:{k.Value}")) + ")";

    private static string Trim(string s, int n) => s.Length <= n ? s : s[..(n - 1)] + "…";
}
