using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace Cathedral.Game.History;

/// <summary>
/// The kinds of event a mind of history can be about. Read from the event's type
/// (<see cref="Opinions.KindOf"/>), never from its words; each has a name, a creed and a manner of its
/// own for every stance but the neutral one (<c>HistoricalMinds</c>).
/// </summary>
public enum EventKind
{
    Battle, WarStarted, WarEnded, Death, Accession, Birth, Marriage,
    RealmFounded, PlaceFounded, ReligionFounded, RealmDissolved, RealmSplit, Territory,
    Conversion, Proscription, FaithPresence, PlaceRuined, Expedition, Imperial, Chronicle, Organisation,
}

/// <summary>
/// An event taken one way: what somebody holds of it. The stance is never neutral (the neutral
/// knowledge of an event is its iconography), and <see cref="Teller"/> is the book it was taken from.
/// </summary>
public sealed record HistoricOpinion(HistoricEvent Event, string Key, EventKind Kind, Stance Stance, Book Teller, Distortion? Distortion);

/// <summary>
/// The opinions of history that can be held somewhere: every way the books of a region take each
/// event they tell. Where <see cref="ArtKnowledge"/> gives an event one stance (the nearest book's),
/// this gives all of them, one opinion a stance, since two people of one country may disagree.
/// Cached per world and region, in a fixed order (events by date, stances in their own order).
/// </summary>
public static class Opinions
{
    /// <summary>The stances a mind of history may be of.</summary>
    public static readonly IReadOnlyList<Stance> Stances = new[] { Stance.Praise, Stance.Blame, Stance.Grief, Stance.Scorn };

    private sealed class Cache
    {
        public readonly Dictionary<int, List<HistoricOpinion>> ByRegion = new();
        public Dictionary<HistoricEvent, string>? Objects;
    }

    private static readonly ConditionalWeakTable<WorldHistory, Cache> _cache = new();
    private static readonly object Gate = new();

    public static IReadOnlyList<HistoricOpinion> InRegion(WorldHistory world, int region)
    {
        if (region < 0) return Array.Empty<HistoricOpinion>();
        lock (Gate)
        {
            var cache = _cache.GetOrCreateValue(world);
            if (cache.ByRegion.TryGetValue(region, out var known)) return known;
            return cache.ByRegion[region] = Build(world, region);
        }
    }

    private static List<HistoricOpinion> Build(WorldHistory world, int region)
    {
        var list = new List<HistoricOpinion>();
        foreach (var known in HistoryKnowledge.Query(world, KnowledgeWhere.InRegion(region)))
        {
            if (Iconography.KeyOf(known.Event, world) is not { } key) continue;
            foreach (var stance in Stances)
            {
                // The nearest book of that stance speaks for it.
                var p = known.Provenance.Where(x => x.Reference.Stance == stance).OrderBy(x => x.Depth).FirstOrDefault();
                if (p != null)
                    list.Add(new HistoricOpinion(known.Event, key, KindOf(known.Event), stance, p.Teller, p.Reference.Distortion));
            }
        }
        return list;
    }

    /// <summary>What kind of event it is, for the minds of history.</summary>
    public static EventKind KindOf(HistoricEvent e) => e switch
    {
        BattleEvent                                 => EventKind.Battle,
        WarStartedEvent                             => EventKind.WarStarted,
        WarEndedEvent                               => EventKind.WarEnded,
        DeathEvent                                  => EventKind.Death,
        AccessionEvent                              => EventKind.Accession,
        BirthEvent                                  => EventKind.Birth,
        MarriageEvent                               => EventKind.Marriage,
        FactionFoundedEvent { Faction: Realm }      => EventKind.RealmFounded,
        FactionDissolvedEvent { Faction: Realm }    => EventKind.RealmDissolved,
        FactionFoundedEvent or FactionDissolvedEvent or OrganisationEvent => EventKind.Organisation,
        PlaceFoundedEvent                           => EventKind.PlaceFounded,
        PlaceRuinedEvent                            => EventKind.PlaceRuined,
        ReligionFoundedEvent                        => EventKind.ReligionFounded,
        RealmSplitEvent                             => EventKind.RealmSplit,
        TerritoryEvent                              => EventKind.Territory,
        ReligiousChangeEvent { Proscribed: true }   => EventKind.Proscription,
        ReligiousChangeEvent                        => EventKind.Conversion,
        FaithPresenceEvent                          => EventKind.FaithPresence,
        ExpeditionArrivedEvent                      => EventKind.Expedition,
        ImperialEvent                               => EventKind.Imperial,
        _ => e.DepictedAs == SubjectKind.Battle ? EventKind.Battle : EventKind.Chronicle,
    };

    // ── What a mind of an event is named after ──────────────────────────────────

    /// <summary>
    /// The thing an event is about, as it stands in a mind's name after its first word: "Hessa" in the
    /// Threnody of Hessa, "King Aldric" in the Usurpation of King Aldric. Where two events of one kind
    /// are about the same thing (a land that changed hands twice) each carries its round, so no two
    /// minds of history share a name.
    /// </summary>
    public static string ObjectOf(HistoricEvent e, WorldHistory world)
    {
        lock (Gate)
        {
            var cache = _cache.GetOrCreateValue(world);
            if (cache.Objects == null)
            {
                cache.Objects = new Dictionary<HistoricEvent, string>();
                var all = world.Empire.Chronology.Events.Concat(world.Chronology.Events).Where(x => Iconography.IsSubject(x));
                foreach (var group in all.GroupBy(x => (KindOf(x), BareObject(x))))
                {
                    var same = group.ToList();
                    foreach (var x in same)
                        cache.Objects[x] = same.Count == 1 ? group.Key.Item2 : $"{group.Key.Item2} in {Year(x, same)}";
                }
            }
            return cache.Objects.TryGetValue(e, out var o) ? o : BareObject(e);
        }
    }

    /// <summary>The round as a chronicle writes it; two events of one round and one name are told apart by a numeral.</summary>
    private static string Year(HistoricEvent e, List<HistoricEvent> same)
    {
        var twins = same.Where(x => x.Date.Round == e.Date.Round).ToList();
        return twins.Count == 1 ? e.Date.ToString() : $"{e.Date}, {twins.IndexOf(e) + 1}";
    }

    private static readonly Regex _fought = new("^the (battle|siege|sack|fall|storming) of (?=.)", RegexOptions.IgnoreCase);

    internal static string BareObject(HistoricEvent e) => e switch
    {
        // "The battle of Hessa" is a triumph of Hessa; a fight with a name of its own keeps it.
        BattleEvent b           => _fought.Replace(Lower(b.Name), ""),
        WarStartedEvent w       => Lower(w.War.Name),
        WarEndedEvent w         => Lower(w.War.Name),
        DeathEvent d            => d.Figure.FullName,
        AccessionEvent a        => a.Figure.FullName,
        BirthEvent b            => b.Figure.FullName,
        MarriageEvent m         => $"{m.A.Name} and {m.B.Name}",
        FactionFoundedEvent f   => Lower(f.Faction.Name),
        FactionDissolvedEvent f => Lower(f.Faction.Name),
        OrganisationEvent o     => Lower(o.Organisation.Name),
        PlaceFoundedEvent p     => Lower(p.Place.Name),
        PlaceRuinedEvent p      => Lower(p.Place.Name),
        ReligionFoundedEvent r  => Lower(r.Religion.Name),
        RealmSplitEvent s       => Lower(s.From.Name),
        TerritoryEvent t        => t.RegionNames.Count switch
        {
            0 => Lower(t.Gainer.Name),
            1 => t.RegionNames[0],
            2 => $"{t.RegionNames[0]} and {t.RegionNames[1]}",
            _ => $"{t.RegionNames[0]} and its Marches",
        },
        ReligiousChangeEvent { Proscribed: true } r => Lower(r.Religion.Name),
        ReligiousChangeEvent r  => Lower(r.Faction.Name),
        FaithPresenceEvent f    => Lower(f.Religion.Name),
        ExpeditionArrivedEvent x => Lower(x.Expedition.Name),
        ImperialEvent i         => i.World.Name,
        _                       => Iconography.TitleOf(e),
    };

    private static string Lower(string s) => s.StartsWith("The ", StringComparison.Ordinal) ? "the " + s[4..] : s;
}

/// <summary>
/// How the matters of history hang together. Two are related when they are the same event, or share a
/// person, a house or order, a faith, a place or a war: the death of a king and every event that names
/// him. Sharing only a realm, a world or the empire itself does not count, since nearly everything on
/// one side of a border would then be related to everything else there.
/// </summary>
public static class HistoryGraph
{
    private static readonly ConditionalWeakTable<object, HashSet<object>> _entities = new();

    /// <summary>What a subject (an event, a person, a place…) brings into the graph.</summary>
    public static IReadOnlySet<object> EntitiesOf(object subject) => _entities.GetValue(subject, Gather);

    private static HashSet<object> Gather(object subject)
    {
        var set = new HashSet<object>(ReferenceEqualityComparer.Instance);
        void Add(object? o) { if (o != null && Counts(o)) set.Add(o); }
        switch (subject)
        {
            case HistoricEvent e:
                foreach (var i in e.Involved) Add(i);
                switch (e)
                {
                    // Where a realm is all an event names, the person who made or lost it is what it hangs by.
                    case RealmSplitEvent s:                          Add(s.Breakaway.Founder); break;
                    case FactionDissolvedEvent { Faction: Realm r }: Add(r.Rulers.LastOrDefault()); break;
                    case MarriageEvent m:                            Add(m.A); Add(m.B); break;
                }
                if (e.Where is { Level: WhereLevel.Place, Place: { } at }) Add(at);
                break;
            case Realm realm:
                set.Add(realm);
                Add(realm.Founder);
                foreach (var ruler in realm.Rulers) Add(ruler);
                break;
            default:
                set.Add(subject);
                break;
        }
        return set;
    }

    private static bool Counts(object o) => o switch
    {
        HistoricFigure or Religion or Place or War => true,
        // The empire is on every page of its own lore, as a realm is on its country's.
        HistoricFaction f => f is not Realm && f != Lore.EmpireLore.Instance.Empire,
        _ => false,
    };

    public static bool AreRelated(object a, object b)
    {
        if (ReferenceEquals(a, b)) return true;
        // An image of a realm is related to that realm's own making and unmaking.
        if (a is Realm ra && MakesOrUnmakes(b, ra)) return true;
        if (b is Realm rb && MakesOrUnmakes(a, rb)) return true;
        // Land that changed hands, and what stands on it.
        if (a is TerritoryEvent ta && OnLand(b, ta)) return true;
        if (b is TerritoryEvent tb && OnLand(a, tb)) return true;
        var x = EntitiesOf(a);
        var y = EntitiesOf(b);
        return x.Count <= y.Count ? x.Any(y.Contains) : y.Any(x.Contains);
    }

    private static bool MakesOrUnmakes(object o, Realm realm) => o switch
    {
        FactionFoundedEvent f   => f.Faction == realm,
        FactionDissolvedEvent f => f.Faction == realm,
        RealmSplitEvent s       => s.From == realm || s.Breakaway == realm,
        _                       => false,
    };

    private static bool OnLand(object o, TerritoryEvent t) => o switch
    {
        TerritoryEvent other => other.Regions.Any(t.Regions.Contains),
        HistoricEvent { Scope: HistoryScope.Empire } or HistoricInfo { Scope: HistoryScope.Empire } => false,
        _ => EntitiesOf(o).OfType<Place>().Any(p => p.Region >= 0 && t.Regions.Contains(p.Region)),
    };
}
