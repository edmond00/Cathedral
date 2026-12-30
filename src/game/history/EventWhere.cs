using System.Collections.Generic;
using System.Linq;

namespace Cathedral.Game.History;

/// <summary>How far an event's news is local: one place, one region, one realm, or the whole world.</summary>
public enum WhereLevel
{
    Place,
    Region,
    Realm,
    World,
    /// <summary>A world event that names nothing with a position: nobody on the world can cite it first-hand.</summary>
    Nowhere,
}

/// <summary>
/// Where a world event happened, at the level its news belongs to. Stamped once, when the event is
/// recorded (<see cref="WhereRules"/>), and never recomputed: a realm's regions and the ownership table
/// are the present's, so only the moment of recording knows the world as it was.
///
/// <para>This is not <see cref="HistoryScope"/>. Scope says whose catalogue an event belongs to (the
/// shared empire, or one world) and gates what a world may write; this says where on a world it
/// happened. Empire events have no <see cref="EventWhere"/> at all: they reach a world only through
/// the books that tell them.</para>
/// </summary>
public sealed class EventWhere
{
    private EventWhere(WhereLevel level, Place? place, int region, IReadOnlyList<Realm> realms)
    {
        Level = level;
        Place = place;
        Region = region;
        Realms = realms;
    }

    public WhereLevel Level { get; }

    /// <summary>The place, at <see cref="WhereLevel.Place"/>.</summary>
    public Place? Place { get; }

    /// <summary>The region, at <see cref="WhereLevel.Place"/> (the place's) and <see cref="WhereLevel.Region"/>; else -1.</summary>
    public int Region { get; }

    /// <summary>The realms concerned, at <see cref="WhereLevel.Realm"/>: one, or both sides of a war.</summary>
    public IReadOnlyList<Realm> Realms { get; }

    private static readonly Realm[] NoRealms = System.Array.Empty<Realm>();

    public static EventWhere AtPlace(Place place) => new(WhereLevel.Place, place, place.Region, NoRealms);
    public static EventWhere InRegion(int region) => new(WhereLevel.Region, null, region, NoRealms);
    public static EventWhere InRealms(IEnumerable<Realm> realms) => new(WhereLevel.Realm, null, -1, realms.Distinct().ToArray());
    public static readonly EventWhere World = new(WhereLevel.World, null, -1, NoRealms);
    public static readonly EventWhere Nowhere = new(WhereLevel.Nowhere, null, -1, NoRealms);

    public override string ToString() => Level switch
    {
        WhereLevel.Place  => $"place {Place!.Name}",
        WhereLevel.Region => $"region {Region}",
        WhereLevel.Realm  => "realm " + string.Join(" + ", Realms.Select(r => r.Name)),
        WhereLevel.World  => "world",
        _                 => "nowhere",
    };
}

/// <summary>
/// The rule, per event type, for the level of an event's news. Reads the event's own fields and the
/// world as it stands at the moment of recording; nothing else. A realm holding half the world or more
/// (the province, a great kingdom) makes its affairs the whole world's.
/// </summary>
public static class WhereRules
{
    public static EventWhere For(HistoricEvent e, WorldHistory h) => e switch
    {
        PlaceFoundedEvent p         => AtPlace(p.Place),
        // Nobody lives in a ruin to tell of it: its fall is its country's news.
        PlaceRuinedEvent p          => p.Place.Region >= 0 ? EventWhere.InRegion(p.Place.Region) : EventWhere.World,
        ResidenceEvent r            => r.Place != null ? AtPlace(r.Place) : EventWhere.InRegion(r.Region),
        BookWrittenEvent b          => b.Book.WrittenAt != null ? AtPlace(b.Book.WrittenAt) : OfFigure(b.Book.Author, h),
        ExpeditionArrivedEvent x    => x.Expedition.Region >= 0 ? EventWhere.InRegion(x.Expedition.Region) : EventWhere.World,
        ImperialEvent               => EventWhere.World,
        ReligionFoundedEvent        => EventWhere.World,
        BattleEvent b               => b.Place is { Region: >= 0 } bp ? AtPlace(bp) : OfFactions(h, b.Victor, b.Loser),
        WarStartedEvent w           => OfFactions(h, w.War.Belligerents.ToArray()),
        WarEndedEvent w             => OfFactions(h, w.War.Belligerents.ToArray()),
        TerritoryEvent t            => OfFactions(h, t.Gainer, t.Loser),
        RealmSplitEvent s           => OfFactions(h, s.From, s.Breakaway),
        FactionFoundedEvent f       => OfFactions(h, f.Faction),
        FactionDissolvedEvent f     => OfFactions(h, f.Faction),
        AccessionEvent a            => OfFactions(h, a.Office),
        ReligiousChangeEvent r      => OfFactions(h, r.Faction),
        OrganisationEvent o         => OfFactions(h, o.Organisation),
        // A union of two crowns is talked of everywhere: it ends a realm without a war.
        MarriageEvent               => EventWhere.World,
        BirthEvent b                => OfFigures(h, b.Figure.Parents.Append(b.Figure).ToArray()),
        DeathEvent d                => OfDeath(d, h),
        FaithPresenceEvent f        => OfInvolved(f.Involved.Skip(1), h, EventWhere.World),
        ChronicleEvent c            => OfInvolved(c.Involved, h, EventWhere.World),
        _                           => OfInvolved(e.Involved, h, EventWhere.Nowhere),
    };

    private static EventWhere AtPlace(Place p) => p.Region >= 0 ? EventWhere.AtPlace(p) : EventWhere.World;

    private static bool Dominant(Realm r, WorldHistory h)
        => r == h.Province || r.Regions.Count * 2 >= h.Geography.Regions.Count;

    /// <summary>
    /// Realms among <paramref name="factions"/> make it realm news, the whole world's when one is
    /// dominant or one is the empire's own; an order or guild makes it its home region's.
    /// </summary>
    private static EventWhere OfFactions(WorldHistory h, params HistoricFaction?[] factions)
    {
        if (factions.Any(f => f is { Scope: HistoryScope.Empire })) return EventWhere.World;
        var realms = factions.OfType<Realm>().ToList();
        if (realms.Any(r => Dominant(r, h))) return EventWhere.World;
        if (realms.Count > 0) return EventWhere.InRealms(realms);
        foreach (var o in factions.OfType<Organisation>())
            if (o.HomeRegion >= 0) return EventWhere.InRegion(o.HomeRegion);
        return EventWhere.Nowhere;
    }

    /// <summary>A person's affairs: their realm's, by what they ruled or belong to; else where they live.</summary>
    private static EventWhere OfFigures(WorldHistory h, params HistoricFigure[] figures)
    {
        var ruled = figures.SelectMany(f => RuledBy(f, h)).ToList();
        if (ruled.Count > 0) return OfFactions(h, ruled.ToArray());
        foreach (var f in figures)
            if (f.Residences.Count > 0) return OfResidence(f.Residences[^1]);
        var affiliated = figures.Select(f => f.Affiliation).Where(a => a != null).ToArray();
        return affiliated.Length > 0 ? OfFactions(h, affiliated) : EventWhere.Nowhere;
    }

    private static EventWhere OfFigure(HistoricFigure? f, WorldHistory h)
        => f == null ? EventWhere.Nowhere : OfFigures(h, f);

    private static EventWhere OfDeath(DeathEvent d, WorldHistory h)
    {
        var figures = d.Killer == null ? new[] { d.Figure } : new[] { d.Figure, d.Killer };
        return OfFigures(h, figures);
    }

    private static EventWhere OfResidence(Residence r)
        => r.Place != null ? AtPlace(r.Place) : r.Region >= 0 ? EventWhere.InRegion(r.Region) : EventWhere.Nowhere;

    private static IEnumerable<Realm> RuledBy(HistoricFigure f, WorldHistory h)
        => h.Realms.Where(r => r.Rulers.Contains(f));

    /// <summary>The narrowest thing the event names: a place, then realms, then an order's region.</summary>
    private static EventWhere OfInvolved(IEnumerable<HistoricInfo> involved, WorldHistory h, EventWhere fallback)
    {
        var list = involved.ToList();
        if (list.OfType<Place>().FirstOrDefault(p => p.Region >= 0) is { } place) return EventWhere.AtPlace(place);
        var factions = list.OfType<HistoricFaction>().ToArray();
        if (factions.Length > 0)
        {
            var w = OfFactions(h, factions);
            if (w.Level != WhereLevel.Nowhere) return w;
        }
        var figures = list.OfType<HistoricFigure>().Where(f => f.Scope == HistoryScope.World).ToArray();
        if (figures.Length > 0)
        {
            var w = OfFigures(h, figures);
            if (w.Level != WhereLevel.Nowhere) return w;
        }
        return fallback;
    }
}

/// <summary>
/// The world's events by where they happened, kept as they are recorded so that an author's candidate
/// events are a few lookups and not a scan of thousands.
/// </summary>
public sealed class WhereIndex
{
    private readonly Dictionary<Place, List<HistoricEvent>> _byPlace = new();
    private readonly Dictionary<int, List<HistoricEvent>> _byRegion = new();
    private readonly Dictionary<Realm, List<HistoricEvent>> _byRealm = new();

    public List<HistoricEvent> WorldWide { get; } = new();

    public void Add(HistoricEvent e)
    {
        var w = e.Where;
        if (w == null) return;
        switch (w.Level)
        {
            case WhereLevel.Place:  Get(_byPlace, w.Place!).Add(e); break;
            case WhereLevel.Region: Get(_byRegion, w.Region).Add(e); break;
            case WhereLevel.Realm:  foreach (var r in w.Realms) Get(_byRealm, r).Add(e); break;
            case WhereLevel.World:  WorldWide.Add(e); break;
        }
    }

    public IReadOnlyList<HistoricEvent> At(Place p) => _byPlace.TryGetValue(p, out var l) ? l : Empty;
    public IReadOnlyList<HistoricEvent> In(int region) => _byRegion.TryGetValue(region, out var l) ? l : Empty;
    public IReadOnlyList<HistoricEvent> Of(Realm r) => _byRealm.TryGetValue(r, out var l) ? l : Empty;

    private static readonly List<HistoricEvent> Empty = new();

    private static List<HistoricEvent> Get<TK>(Dictionary<TK, List<HistoricEvent>> d, TK key) where TK : notnull
    {
        if (!d.TryGetValue(key, out var l)) d[key] = l = new List<HistoricEvent>();
        return l;
    }
}
