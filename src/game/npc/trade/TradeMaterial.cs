using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Crafting;

namespace Cathedral.Game.Npc.Trade;

/// <summary>
/// What a trader reckons a thing to be made of when they are asked to buy it. A trader buys by
/// <b>material</b>, never from a list of goods: a carpenter takes in anything of wood, a tanner
/// anything of hide or leather, whatever it is.
///
/// <para>The first eleven are the crafting materials (<see cref="CraftMaterial"/>), one for one: a thing
/// that holds any is made of those and nothing else. The last five are for what holds none — what is
/// eaten and drunk, the only things <see cref="ItemMaterials"/> leaves out — read off the item's kinds
/// (<see cref="TradeMaterials.ProvisionOf"/>), so a baker still buys grain and an innkeeper still buys
/// a bottle of ale. They are trade's alone: crafting never sees them.</para>
/// </summary>
public enum TradeMaterial
{
    // ── The crafting materials ─────────────────────────────────────────
    Ore,
    Metal,
    Wood,
    Fibre,
    Cloth,
    Hide,
    Leather,
    Clay,
    Fat,
    Bone,
    Stone,

    // ── Provisions: what is eaten and drunk, which holds no crafting material ──
    /// <summary>Grain, flour, bread.</summary>
    Grain,
    /// <summary>Fruit, berries, nuts, roots, greens, mushrooms, honey — and any food not otherwise read.</summary>
    Produce,
    /// <summary>Meat, fish, shellfish, eggs, cheese and butter.</summary>
    Flesh,
    /// <summary>Herbs, flowers, spices, incense, remedies.</summary>
    Herbs,
    /// <summary>Whatever is drunk: ale, wine, milk, water.</summary>
    Drink,
}

/// <summary>
/// The material content of an item as a trader reads it: which <see cref="TradeMaterial"/>s, and how
/// many units of each. Units are <see cref="ItemMaterials.Units(Item)"/>, the same for every material
/// the item holds, so a knife of metal and wood is half metal and half wood.
/// </summary>
public static class TradeMaterials
{
    public static readonly TradeMaterial[] All = Enum.GetValues<TradeMaterial>();

    /// <summary>Lower-case, for sentences and the menu ("wood", "grain").</summary>
    public static string Label(this TradeMaterial m) => m switch
    {
        TradeMaterial.Produce => "produce",
        TradeMaterial.Drink   => "drink",
        _                     => m.ToString().ToLowerInvariant(),
    };

    /// <summary>"wood", "wood and metal", "wood, metal and leather" (or "or", for <paramref name="conjunction"/>).</summary>
    public static string Join(IEnumerable<TradeMaterial> materials, string conjunction = "and")
    {
        var labels = materials.Select(m => m.Label()).ToList();
        return labels.Count switch
        {
            0 => "nothing",
            1 => labels[0],
            _ => $"{string.Join(", ", labels.Take(labels.Count - 1))} {conjunction} {labels[^1]}",
        };
    }

    /// <summary>Whether this is one of the provisions, which holds no crafting material.</summary>
    public static bool IsProvision(this TradeMaterial m) => m >= TradeMaterial.Grain;

    /// <summary>The trade material a crafting material is.</summary>
    public static TradeMaterial From(CraftMaterial m) => m switch
    {
        CraftMaterial.Ore     => TradeMaterial.Ore,
        CraftMaterial.Metal   => TradeMaterial.Metal,
        CraftMaterial.Wood    => TradeMaterial.Wood,
        CraftMaterial.Fibre   => TradeMaterial.Fibre,
        CraftMaterial.Cloth   => TradeMaterial.Cloth,
        CraftMaterial.Hide    => TradeMaterial.Hide,
        CraftMaterial.Leather => TradeMaterial.Leather,
        CraftMaterial.Clay    => TradeMaterial.Clay,
        CraftMaterial.Fat     => TradeMaterial.Fat,
        CraftMaterial.Bone    => TradeMaterial.Bone,
        CraftMaterial.Stone   => TradeMaterial.Stone,
        _ => throw new ArgumentOutOfRangeException(nameof(m), m, null),
    };

    /// <summary>
    /// What a thing holding no crafting material is made of, read off its kinds in this order: a
    /// liquid is drink; an herb, a flower or a remedy (or anything smoked or burnt) herbs; meat,
    /// fish, eggs and dairy flesh; grain and bread grain; everything else eaten produce.
    /// </summary>
    public static TradeMaterial ProvisionOf(Item item)
    {
        var kinds = item.Kinds;
        if (item.IsLiquid || kinds.Contains(ItemKind.Drink) && !kinds.Contains(ItemKind.Food)) return TradeMaterial.Drink;
        if (item is ConsumableItem { ConsumableType: ConsumableType.Inhalant }
            || kinds.Contains(ItemKind.Herb) || kinds.Contains(ItemKind.Flower) || kinds.Contains(ItemKind.Remedy))
            return TradeMaterial.Herbs;
        if (kinds.Contains(ItemKind.Meat) || kinds.Contains(ItemKind.Fish) || kinds.Contains(ItemKind.Shellfish)
            || kinds.Contains(ItemKind.Egg) || kinds.Contains(ItemKind.Dairy))
            return TradeMaterial.Flesh;
        if (kinds.Contains(ItemKind.Grain) || kinds.Contains(ItemKind.Bread)) return TradeMaterial.Grain;
        return TradeMaterial.Produce;
    }

    /// <summary>Every trade material <paramref name="item"/> is made of. Never empty.</summary>
    public static IReadOnlyList<TradeMaterial> Of(Item item)
    {
        var craft = ItemMaterials.Of(item);
        return craft.Count > 0 ? craft.Select(From).Distinct().ToArray() : new[] { ProvisionOf(item) };
    }

    /// <summary>
    /// Units of each material in <paramref name="item"/>, and in the <paramref name="vessel"/> it is
    /// traded in when there is one (a bottle of ale is the bottle's clay and the ale's drink).
    /// </summary>
    public static Dictionary<TradeMaterial, int> UnitsOf(Item item, Item? vessel = null)
    {
        var units = new Dictionary<TradeMaterial, int>();
        void Add(Item it)
        {
            int u = ItemMaterials.Units(it);
            foreach (var m in Of(it)) units[m] = units.GetValueOrDefault(m) + u;
        }
        Add(item);
        if (vessel != null) Add(vessel);
        return units;
    }

    /// <summary>
    /// The share of <paramref name="item"/> (with its <paramref name="vessel"/>) made of
    /// <paramref name="wanted"/>, by units: 1 for a thing wholly of what is wanted, ⅓ for one unit of
    /// wood in three, 0 for nothing of it. A drink is sold in its vessel, so to a trader who wants
    /// the drink the vessel goes with it whole; to one who wants only what the vessel is made of, the
    /// drink counts against the share like any other material.
    /// </summary>
    public static double ShareOf(Item item, Item? vessel, IReadOnlyCollection<TradeMaterial> wanted)
    {
        if (vessel != null && Of(item).Any(wanted.Contains))
            return ShareOf(item, null, wanted);
        var units = UnitsOf(item, vessel);
        int total = units.Values.Sum();
        if (total == 0) return 0;
        return units.Where(kv => wanted.Contains(kv.Key)).Sum(kv => kv.Value) / (double)total;
    }

    /// <summary>The share as the menu writes it: "all", "1/2", "1/3", "2/3", "3/4"…</summary>
    public static string ShareLabel(double share)
    {
        if (share >= 1 - 1e-9) return "all";
        for (int d = 2; d <= 16; d++)
        {
            int n = (int)Math.Round(share * d);
            if (n > 0 && Math.Abs(share - n / (double)d) < 1e-6) return $"{n}/{d}";
        }
        return $"{Math.Round(share * 100)}%";
    }
}
