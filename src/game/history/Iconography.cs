using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Cathedral.Game.History.Lore;

namespace Cathedral.Game.History;

/// <summary>
/// One way of showing a subject: what is painted, carved or woven, in a phrase, and the stance it is
/// shown with (a triumph, an accusation, a lament, a mockery, a plain record). A subject holds several
/// (<see cref="HistoricEvent.Iconography"/>, <see cref="HistoricInfo.Iconography"/>); the book that
/// made it known somewhere picks among them by its own stance.
/// </summary>
public sealed record Depiction(Stance Stance, string Scene);

/// <summary>
/// What kind of thing a subject is, for what may show it (<c>ArtMedium</c>), what a mind of it is
/// drawn to and how its picture is drawn. Read from the subject's type, never from its words.
/// </summary>
public enum SubjectKind
{
    Battle, War, Death, Crowning, Birth, Wedding, Founding, Fall, Conquest, Faith, Persecution,
    Voyage, Ruin, Calamity, Person, Realm, Order, Place,
}

/// <summary>
/// The subjects art may show: a world's events and the entities they involve, and the empire's,
/// each with a key that names it in every regeneration of the same world (its index in its list),
/// a kind, a title for a mind's name ("the Burning of Yr") and its depictions.
/// </summary>
public static class Iconography
{
    // ── Keys ────────────────────────────────────────────────────────────────────

    private sealed class Keys
    {
        public readonly Dictionary<object, string> ToKey = new(ReferenceEqualityComparer.Instance);
        public readonly Dictionary<string, object> FromKey = new(StringComparer.Ordinal);

        public void Add(string key, object o)
        {
            if (ToKey.ContainsKey(o)) return;
            ToKey[o] = key;
            FromKey[key] = o;
        }
    }

    private static readonly ConditionalWeakTable<object, Keys> _keys = new();
    private static readonly object Gate = new();

    private static Keys KeysOf(WorldHistory? world)
    {
        lock (Gate)
        {
            object owner = (object?)world ?? EmpireLore.Instance;
            if (_keys.TryGetValue(owner, out var k)) return k;
            k = new Keys();
            var lore = EmpireLore.Instance;
            if (world == null)
            {
                Index(k, "e.e", lore.Chronology.Events);
                Index(k, "e.f", lore.Figures);
                Index(k, "e.o", lore.Factions);
                Index(k, "e.g", lore.Religions);
                Index(k, "e.p", lore.Places);
                Index(k, "e.x", lore.Wars);
            }
            else
            {
                Index(k, "w.e", world.Chronology.Events);
                Index(k, "w.f", world.Figures);
                Index(k, "w.r", world.Realms);
                Index(k, "w.o", world.Organisations);
                Index(k, "w.g", world.Religions.Where(r => r.Scope == HistoryScope.World).ToList());
                Index(k, "w.p", world.Places);
                Index(k, "w.x", world.Wars);
            }
            _keys.Add(owner, k);
            return k;
        }
    }

    private static void Index<T>(Keys k, string prefix, IReadOnlyList<T> list) where T : class
    {
        for (int i = 0; i < list.Count; i++) k.Add(prefix + i, list[i]);
    }

    /// <summary>The key of a subject, or null for one art does not show (a residence, a book's writing, a world).</summary>
    public static string? KeyOf(object subject, WorldHistory? world)
    {
        if (!IsSubject(subject)) return null;
        bool empire = subject is HistoricEvent { Scope: HistoryScope.Empire } or HistoricInfo { Scope: HistoryScope.Empire };
        return KeysOf(empire ? null : world).ToKey.TryGetValue(subject, out var key) ? key : null;
    }

    /// <summary>The subject a key names, on <paramref name="world"/> (or the empire's, for an <c>e.</c> key), or null.</summary>
    public static object? Resolve(string key, WorldHistory? world)
    {
        if (key.StartsWith("e.", StringComparison.Ordinal)) return KeysOf(null).FromKey.GetValueOrDefault(key);
        return world == null ? null : KeysOf(world).FromKey.GetValueOrDefault(key);
    }

    /// <summary>Whether art shows this kind of thing at all.</summary>
    public static bool IsSubject(object o) => o switch
    {
        ResidenceEvent or BookWrittenEvent => false,
        HistoricEvent                      => true,
        HistoricFigure or HistoricFaction or Religion or Place or War => true,
        _                                  => false,
    };

    // ── Kind and title ──────────────────────────────────────────────────────────

    public static SubjectKind KindOf(object subject) => subject switch
    {
        HistoricEvent { DepictedAs: { } told }          => told,
        BattleEvent                                     => SubjectKind.Battle,
        WarStartedEvent or WarEndedEvent or War         => SubjectKind.War,
        DeathEvent                                      => SubjectKind.Death,
        AccessionEvent                                  => SubjectKind.Crowning,
        BirthEvent                                      => SubjectKind.Birth,
        MarriageEvent                                   => SubjectKind.Wedding,
        FactionFoundedEvent or PlaceFoundedEvent or ReligionFoundedEvent => SubjectKind.Founding,
        FactionDissolvedEvent or RealmSplitEvent        => SubjectKind.Fall,
        TerritoryEvent                                  => SubjectKind.Conquest,
        ImperialEvent { Stage: ImperialStage.Contact }  => SubjectKind.Voyage,
        ImperialEvent { Stage: ImperialStage.Stranding } => SubjectKind.Calamity,
        ImperialEvent                                   => SubjectKind.Conquest,
        ExpeditionArrivedEvent                          => SubjectKind.Voyage,
        ReligiousChangeEvent { Proscribed: true }       => SubjectKind.Persecution,
        ReligiousChangeEvent                            => SubjectKind.Faith,
        FaithPresenceEvent { Becomes: FaithPresence.Open } => SubjectKind.Faith,
        FaithPresenceEvent                              => SubjectKind.Persecution,
        OrganisationEvent                               => SubjectKind.Order,
        PlaceRuinedEvent                                => SubjectKind.Ruin,
        ChronicleEvent                                  => SubjectKind.Calamity,
        HistoricFigure                                  => SubjectKind.Person,
        Realm                                           => SubjectKind.Realm,
        Religion                                        => SubjectKind.Faith,
        Place                                           => SubjectKind.Place,
        HistoricFaction                                 => SubjectKind.Order,
        _                                               => SubjectKind.Calamity,
    };

    /// <summary>
    /// Whether a subject belongs to the history of a faith, which is what an altar may be raised to: a
    /// religion, what happened to one (founded, taken up, forbidden, hidden, returned), an event of the
    /// lore told as one of faith, a holy place, a monastic order, and what happened to either.
    /// </summary>
    public static bool IsOfFaith(object subject) => subject switch
    {
        Religion or ReligionFoundedEvent or ReligiousChangeEvent or FaithPresenceEvent => true,
        HistoricEvent { DepictedAs: SubjectKind.Faith } => true,
        Place p                  => IsHoly(p.Kind),
        PlaceFoundedEvent p      => IsHoly(p.Place.Kind),
        PlaceRuinedEvent p       => IsHoly(p.Place.Kind),
        Organisation o           => o.Kind == OrganisationKind.MonasticOrder,
        OrganisationEvent o      => o.Organisation.Kind == OrganisationKind.MonasticOrder,
        FactionFoundedEvent f    => f.Faction is Organisation { Kind: OrganisationKind.MonasticOrder },
        FactionDissolvedEvent f  => f.Faction is Organisation { Kind: OrganisationKind.MonasticOrder },
        _                        => false,
    };

    private static bool IsHoly(PlaceKind k)
        => k is PlaceKind.Temple or PlaceKind.Sanctuary or PlaceKind.Monastery or PlaceKind.ImperialTemple;

    /// <summary>"the Burning of Yr", "Aqilon I Ban-Aloid": what a mind of it is named after.</summary>
    public static string TitleOf(object subject) => subject switch
    {
        HistoricEvent { ArtTitle: { } t } => t,
        BattleEvent b           => Titled(b.Name),
        ChronicleEvent c        => Capitals(c.Title.Length > 0 ? c.Title : Cut(c.Text)),
        DeathEvent d            => $"the Death of {d.Figure.FullName}",
        AccessionEvent a        => $"the Crowning of {a.Figure.Name}",
        BirthEvent b            => $"the Birth of {b.Figure.Name}",
        MarriageEvent m         => $"the Wedding of {m.A.Name} and {m.B.Name}",
        FactionFoundedEvent f   => $"the Founding of {Bare(f.Faction.Name)}",
        PlaceFoundedEvent p     => $"the Founding of {Bare(p.Place.Name)}",
        ReligionFoundedEvent r  => $"the Founding of {Bare(r.Religion.Name)}",
        FactionDissolvedEvent f => $"the Fall of {Bare(f.Faction.Name)}",
        RealmSplitEvent s       => $"the Breaking of {Bare(s.From.Name)}",
        TerritoryEvent t        => $"the Taking of {Names.List(t.RegionNames)}",
        WarStartedEvent w       => $"the Outbreak of {Bare(w.War.Name)}",
        WarEndedEvent w         => $"the End of {Bare(w.War.Name)}",
        ReligiousChangeEvent { Proscribed: true } r => $"the Proscription of {Bare(r.Religion.Name)}",
        ReligiousChangeEvent r  => $"the Conversion of {Bare(r.Faction.Name)}",
        FaithPresenceEvent f    => f.Becomes switch
        {
            FaithPresence.Open        => $"the Return of {Bare(f.Religion.Name)}",
            FaithPresence.Clandestine => $"{Bare(f.Religion.Name)} in Hiding",
            _                         => $"the Passing of {Bare(f.Religion.Name)}",
        },
        OrganisationEvent o     => $"the Fortunes of {Bare(o.Organisation.Name)}",
        PlaceRuinedEvent p      => $"the Ruin of {Bare(p.Place.Name)}",
        ImperialEvent i         => i.Stage switch
        {
            ImperialStage.Contact            => $"the Coming of the Ship to {i.World.Name}",
            ImperialStage.ConquestBegun      => $"the Conquest of {i.World.Name}",
            ImperialStage.ConquestCompleted  => $"the Province of {i.World.Name}",
            ImperialStage.InquisitionArrives => $"the Coming of the Grey Priests",
            _                                => "the Last Light of Pyr",
        },
        ExpeditionArrivedEvent x => $"the Landing of {Bare(x.Expedition.Name)}",
        HistoricFigure f         => f.FullName,
        HistoricInfo i           => Bare(i.Name),
        HistoricEvent e          => Lower(Cut(e.Describe())),
        _                        => "something long ago",
    };

    /// <summary>"The battle of X" becomes "the battle of X" inside a name.</summary>
    private static string Lower(string s) => s.StartsWith("The ", StringComparison.Ordinal) ? "the " + s[4..] : s;

    /// <summary>A name as a title after "of": "The battle of Hessa" becomes "the Battle of Hessa".</summary>
    private static string Titled(string s)
    {
        var t = Lower(s);
        if (!t.StartsWith("the ", StringComparison.Ordinal) || t.Length < 5) return t;
        return "the " + char.ToUpperInvariant(t[4]) + t[5..];
    }

    /// <summary>A chronicle's heading as a title: "The four knights" becomes "the Four Knights".</summary>
    private static string Capitals(string s)
    {
        var words = Lower(s).Split(' ');
        for (int i = 0; i < words.Length; i++)
            if (words[i].Length > 0 && !(words[i] is "the" or "of" or "in" or "a" or "an" or "and" or "to" or "from" or "that" or "by" or "on" or "at" or "for"))
                words[i] = char.ToUpperInvariant(words[i][0]) + words[i][1..];
        return string.Join(' ', words);
    }

    /// <summary>A name as it stands after "of": "the Salt War" stays, "Yr" stays.</summary>
    private static string Bare(string s) => Lower(s);

    /// <summary>A name as it stands after "of", for an event that is given the name its art bears.</summary>
    public static string AfterOf(string name) => Lower(name);

    private static string Cut(string s)
    {
        var w = s.TrimEnd('.').Split(' ');
        return string.Join(' ', w.Take(6));
    }

    // ── Depictions ──────────────────────────────────────────────────────────────

    /// <summary>
    /// The depictions of a subject: the lore's own, written by hand, for an empire subject that has
    /// them; otherwise drawn from the templates (<see cref="IconographyTemplates"/>), from the
    /// subject's key, so the same battle is shown the same way on every visit and two battles are not.
    /// Filled once, on first ask.
    /// </summary>
    public static IReadOnlyList<Depiction> Of(object subject, WorldHistory? world)
    {
        var list = subject switch
        {
            HistoricEvent e => e.Iconography,
            HistoricInfo i  => i.Iconography,
            _               => null,
        };
        if (list == null) return Array.Empty<Depiction>();
        lock (Gate)
        {
            if (list.Count == 0)
                list.AddRange(IconographyTemplates.Make(subject, KeyOf(subject, world) ?? TitleOf(subject)));
            return list.ToList();
        }
    }

    /// <summary>
    /// The depiction a piece shows when the book that made its subject known takes it with
    /// <paramref name="stance"/>: one of that stance, else a plain one, else any; which of several,
    /// by <paramref name="salt"/> (the piece's own draw).
    /// </summary>
    public static Depiction Choose(object subject, WorldHistory? world, Stance stance, int salt)
    {
        var all = Of(subject, world);
        if (all.Count == 0) return new Depiction(Stance.Neutral, TitleOf(subject));
        var pool = all.Where(d => d.Stance == stance).ToList();
        if (pool.Count == 0) pool = all.Where(d => d.Stance == Stance.Neutral).ToList();
        if (pool.Count == 0) pool = all.ToList();
        return pool[(int)((uint)salt % (uint)pool.Count)];
    }

    /// <summary>FNV-1a: a number from a string, the same in every process.</summary>
    public static uint Hash(string s)
    {
        unchecked
        {
            uint h = 2166136261u;
            foreach (char c in s) { h ^= c; h *= 16777619u; }
            return h;
        }
    }
}
