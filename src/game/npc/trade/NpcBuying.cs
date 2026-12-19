using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.Narrative;

namespace Cathedral.Game.Npc.Trade;

/// <summary>
/// What a trader buys, and for how much: <b>anything made of their materials</b>
/// (<see cref="NamedNpcArchetype.BuysMaterials"/>, a few chosen for their trade), not a fixed list of
/// goods. Whatever the player carries is offered; the trader takes what holds any of their materials.
///
/// <para><b>The price is the thing's worth times the share of it they want.</b> The worth is the
/// item's <see cref="Item.PriceReference"/> (with its vessel's, for a drink), varied a little per
/// trader and per kind of thing — seeded from the NPC's id and the item's, so the same trader always
/// pays the same. The share is by material units (<see cref="TradeMaterials.ShareOf"/>): a knife of
/// metal and wood fetches half its worth from a carpenter, all of it from a smith.</para>
///
/// <para><b>A thing on the trader's own shelf is paid at half</b> (it carries their
/// <see cref="NamedNpcArchetype.SellTag"/>), whatever it is made of, so that nothing bought from them
/// can be sold straight back at a profit. The lowest they ever sell a line for is above half of it.</para>
/// </summary>
public sealed class NpcBuying
{
    public string NpcId { get; }

    /// <summary>What they buy things made of, in the order the archetype declares them.</summary>
    public IReadOnlyList<TradeMaterial> Materials { get; }

    /// <summary>Their own shelf, bought back at half; null when they sell nothing.</summary>
    public ItemTag? OwnLine { get; }

    public NpcBuying(string npcId, IReadOnlyList<TradeMaterial> materials, ItemTag? ownLine)
    {
        NpcId     = npcId;
        Materials = materials;
        OwnLine   = ownLine;
    }

    /// <summary>The share of the thing made of what this trader buys, 0 to 1.</summary>
    public double ShareOf(Item item, Item? vessel = null) => TradeMaterials.ShareOf(item, vessel, Materials.ToArray());

    /// <summary>Whether they buy it at all: whether any of it is made of their materials.</summary>
    public bool Buys(Item item, Item? vessel = null) => ShareOf(item, vessel) > 0;

    /// <summary>Whether it is on their own shelf, and so bought at half.</summary>
    public bool IsOwnLine(Item item) => OwnLine is { } t && item.Tags.Contains(t);

    /// <summary>The materials of the thing this trader wants, in their order.</summary>
    public IReadOnlyList<TradeMaterial> WantedIn(Item item, Item? vessel = null)
    {
        var held = TradeMaterials.UnitsOf(item, vessel).Keys;
        return Materials.Where(held.Contains).ToList();
    }

    /// <summary>
    /// What they pay for one, in base coins: the thing's worth (varied, or halved on their own shelf)
    /// times the share they want, at least 1. 0 when they would not buy it.
    /// </summary>
    public int PriceOf(Item item, Item? vessel = null)
    {
        double share = ShareOf(item, vessel);
        if (share <= 0) return 0;
        int worth = item.PriceReference + (vessel?.PriceReference ?? 0);
        int full  = IsOwnLine(item)
            ? Math.Clamp(worth / 2, 1, 100)
            : NpcTradeCatalog.VaryPrice(worth, new Random(Seed(item, vessel)));
        return Math.Max(1, (int)Math.Round(full * share, MidpointRounding.AwayFromZero));
    }

    /// <summary>
    /// One line for each kind of thing carried that they would buy, the most wanted first: a plain
    /// item, or a vessel and the drink in it sold together ("bottle of ale"). A container that holds
    /// anything else is not for sale until it is emptied.
    /// </summary>
    public List<TradeOffer> OffersFor(PartyMember member)
        => Sellable(member)
            .GroupBy(s => (Primary: s.Primary.GetType(), Vessel: s.Vessel?.GetType()))
            .Select(g => g.First())
            .Where(s => Buys(s.Primary, s.Vessel))
            .Select(s => new TradeOffer(s.Primary, PriceOf(s.Primary, s.Vessel), s.Vessel, ShareOf(s.Primary, s.Vessel)))
            .OrderByDescending(o => o.Share)
            .ThenBy(o => o.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>
    /// Every unit a body could hand over: each item it holds, except a liquid (which goes with its
    /// vessel) and a container holding anything (which must be emptied first); a vessel holding one
    /// liquid and nothing else is a unit of the two together.
    /// </summary>
    public static List<(Item Primary, Item? Vessel)> Sellable(PartyMember member)
    {
        var units = new List<(Item, Item?)>();
        foreach (var it in member.GetAllItems())
        {
            if (it.IsLiquid) continue;
            if (it is IContainer c && c.Contents.Count > 0)
            {
                if (c.Contents.Count == 1 && c.Contents[0].IsLiquid) units.Add((c.Contents[0], it));
                continue;
            }
            units.Add((it, null));
        }
        return units;
    }

    /// <summary>The units of <paramref name="offer"/>'s kind <paramref name="member"/> holds, ready to hand over.</summary>
    public static List<(Item Primary, Item? Vessel)> StockOf(PartyMember member, TradeOffer offer)
        => Sellable(member).Where(s => s.Primary.GetType() == offer.Prototype.GetType()
                                    && s.Vessel?.GetType() == offer.VesselPrototype?.GetType()).ToList();

    private int Seed(Item item, Item? vessel)
    {
        unchecked
        {
            uint hash = 2166136261;
            foreach (char ch in $"{NpcId}|sell|{item.ItemId}|{vessel?.ItemId}")
            {
                hash ^= ch;
                hash *= 16777619;
            }
            return (int)hash;
        }
    }
}
