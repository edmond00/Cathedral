using System;
using System.Collections.Generic;
using System.Linq;

namespace Cathedral.Game.History;

/// <summary>Whose side an author is on when they write: the realm they live under, its faith, their order.</summary>
public sealed record Allegiance(Realm? Realm, Religion? Faith, HistoricFaction? Order)
{
    public static readonly Allegiance None = new(null, null, null);

    /// <summary>The realms this one has been at war with, up to the day of writing.</summary>
    public IReadOnlyList<HistoricFaction> Enemies { get; init; } = Array.Empty<HistoricFaction>();

    /// <summary>The events the books already held in the author's country tell: what there is to answer.</summary>
    public IReadOnlySet<HistoricEvent> TalkedOf { get; init; } = new HashSet<HistoricEvent>();

    public bool Owns(HistoricInfo? info) => info != null && (info == Realm || info == Faith || info == Order);

    /// <summary>An enemy of the author's: a realm theirs has fought, or a faith that is not their own.</summary>
    public bool Opposes(HistoricInfo? info) => info != null && !Owns(info)
        && ((info is Religion && Faith != null) || (info is HistoricFaction f && Enemies.Contains(f)));
}

/// <summary>
/// Who came out of an event ahead, and who behind: what an author's allegiance is weighed against.
/// A ruler's birth, crowning or wedding is their house's good, a death its loss, a founding the
/// founder's. Neither, where the event takes no side (a calamity, a chronicle entry).
/// </summary>
public static class EventSides
{
    public static (HistoricInfo? Ahead, HistoricInfo? Behind) Of(HistoricEvent e) => e switch
    {
        BattleEvent b           => (b.Victor, b.Loser),
        WarEndedEvent w         => w.War.Outcome switch
        {
            WarOutcome.AttackerWon => (w.War.Attackers.FirstOrDefault(), w.War.Defenders.FirstOrDefault()),
            WarOutcome.DefenderWon => (w.War.Defenders.FirstOrDefault(), w.War.Attackers.FirstOrDefault()),
            _                      => (null, null),
        },
        WarStartedEvent w       => (w.War.Defenders.FirstOrDefault(), w.War.Attackers.FirstOrDefault()),
        TerritoryEvent t        => (t.Gainer, t.Loser),
        RealmSplitEvent s       => (s.Breakaway, s.From),
        FactionFoundedEvent f   => (f.Faction, null),
        FactionDissolvedEvent f => (f.AbsorbedBy, f.Faction),
        DeathEvent d            => (d.Killer?.Affiliation, d.Figure.Affiliation),
        AccessionEvent a        => (a.Office, null),
        BirthEvent b            => (b.Figure.Affiliation, null),
        MarriageEvent m         => (m.A.Affiliation, m.B.Affiliation == m.A.Affiliation ? null : m.B.Affiliation),
        PlaceFoundedEvent p     => (p.By, null),
        PlaceRuinedEvent p      => (null, p.Place.Builder),
        OrganisationEvent o     => o.Change is OrganisationChange.Outlawed or OrganisationChange.WentUnderground or OrganisationChange.Absorbed
                                       ? (null, o.Organisation) : (o.Organisation, null),
        ExpeditionArrivedEvent x => (x.Expedition.Leader?.Affiliation, null),
        ReligiousChangeEvent { Proscribed: true } r => (r.Faction, r.Religion),
        ReligiousChangeEvent r  => (r.Religion, null),
        ReligionFoundedEvent r  => (r.Religion, r.Religion.Parent),
        FaithPresenceEvent f    => f.Becomes == FaithPresence.Extinct ? (null, f.Religion) : (f.Religion, null),
        _                       => (null, null),
    };
}

/// <summary>
/// A kind of book, one class per kind as with points of interest: what it may refer to, how many
/// references it takes, where it is written, and how it reads its subject.
///
/// <para>A kind that is <see cref="Generated"/> is written by a world's own authors (the book pulse);
/// the others exist for the empire's handwritten library only and accept whatever their text tells.
/// <c>--history-audit</c> checks every handwritten reference against its book's kind, and fails a
/// generated kind no sampled world ever produced.</para>
/// </summary>
public abstract class BookKind
{
    /// <summary>The kind's name, from its class: "Elegy", "WarAccount".</summary>
    public string Lemma => GetType().Name;

    public virtual bool Generated => true;

    /// <summary>Whether a place of this kind writes such books: a court annals, a monastery commentaries.</summary>
    public virtual bool HostedBy(PlaceKind place) => false;

    public virtual int MinEvents => 0;
    public virtual int MaxEvents => 0;
    public virtual int MinBooks => 0;
    public virtual int MaxBooks => 0;

    public virtual bool MayCite(HistoricEvent e) => false;
    public virtual bool MayCiteBook(Book b) => false;

    /// <summary>The take of the kind before the author's allegiance weighs in.</summary>
    public virtual Stance DefaultStance => Stance.Neutral;

    /// <summary>
    /// A kind written to take one side whatever its author's: a panegyric praises, a pasquil mocks.
    /// Every reference then carries <see cref="DefaultStance"/>.
    /// </summary>
    public virtual bool HoldsItsStance => false;

    /// <summary>
    /// Chooses a coherent set of events among <paramref name="candidates"/> (already those the author
    /// may cite and the kind accepts, oldest first), or null when the kind cannot be written from them.
    /// </summary>
    public virtual List<HistoricEvent>? ChooseEvents(IReadOnlyList<HistoricEvent> candidates, Allegiance a, Random rng)
        => MinEvents == 0 && candidates.Count == 0 ? new List<HistoricEvent>() : Some(candidates, rng);

    /// <summary>Chooses the earlier books it refers to, or null when it cannot be written from them.</summary>
    public virtual List<Book>? ChooseBooks(IReadOnlyList<Book> candidates, HistoricFigure author, Random rng)
    {
        if (MaxBooks == 0) return new List<Book>();
        var pool = candidates.Where(b => b.Author != author).ToList();
        if (pool.Count < MinBooks) return null;
        int n = Math.Min(pool.Count, rng.Next(MinBooks, MaxBooks + 1));
        return Shuffle(pool, rng).Take(n).OrderBy(b => b.Written.Round).ToList();
    }

    /// <summary>The book's title, from what it refers to.</summary>
    public abstract string Title(IReadOnlyList<HistoricEvent> events, IReadOnlyList<Book> books);

    // ── Helpers for the kinds ──────────────────────────────────────────────────

    /// <summary>Between the minimum and the maximum of the candidates, weighted to the recent.</summary>
    protected List<HistoricEvent>? Some(IReadOnlyList<HistoricEvent> c, Random rng)
    {
        if (c.Count < Math.Max(1, MinEvents)) return null;
        int n = Math.Min(c.Count, rng.Next(Math.Max(1, MinEvents), MaxEvents + 1));
        // The recent half is twice as likely: an author writes of their own times first.
        var recent = c.Skip(c.Count / 2).ToList();
        var older = c.Take(c.Count / 2).ToList();
        var chosen = new List<HistoricEvent>();
        while (chosen.Count < n)
        {
            var from = older.Count == 0 || (recent.Count > 0 && rng.Next(3) > 0) ? recent : older;
            int i = rng.Next(from.Count);
            chosen.Add(from[i]);
            from.RemoveAt(i);
        }
        return chosen.OrderBy(e => e.Date.Round).ToList();
    }

    /// <summary>
    /// The events of one subject (one war, one realm, one faith), the subject drawn among those with
    /// enough events, weighted toward the one most recently in the news.
    /// </summary>
    protected List<HistoricEvent>? OneSubject<TKey>(IReadOnlyList<HistoricEvent> c, Func<HistoricEvent, TKey?> key,
                                                     Random rng, Func<TKey, bool>? suits = null) where TKey : class
    {
        var order = new List<TKey>();
        var groups = new Dictionary<TKey, List<HistoricEvent>>();
        foreach (var e in c)
        {
            var k = key(e);
            if (k == null || (suits != null && !suits(k))) continue;
            if (!groups.TryGetValue(k, out var g)) { groups[k] = g = new List<HistoricEvent>(); order.Add(k); }
            g.Add(e);
        }
        var eligible = order.Where(k => groups[k].Count >= Math.Max(1, MinEvents)).ToList();
        if (eligible.Count == 0) return null;
        // Latest news first: the subjects whose last event is most recent are three times as likely.
        eligible = eligible.OrderByDescending(k => groups[k][^1].Date.Round).ToList();
        var pick = eligible[rng.Next(3) > 0 ? rng.Next(Math.Min(3, eligible.Count)) : rng.Next(eligible.Count)];
        var events = groups[pick];
        if (events.Count <= MaxEvents) return events.ToList();
        int start = rng.Next(events.Count - MaxEvents + 1);
        return events.Skip(start).Take(MaxEvents).ToList();
    }

    protected static List<T> Shuffle<T>(List<T> list, Random rng)
    {
        var l = list.ToList();
        for (int i = l.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (l[i], l[j]) = (l[j], l[i]);
        }
        return l;
    }

    protected static bool Court(PlaceKind k) => k is PlaceKind.Castle or PlaceKind.Citadel or PlaceKind.Palace;
    protected static bool Cloister(PlaceKind k) => k is PlaceKind.Temple or PlaceKind.Monastery or PlaceKind.Sanctuary or PlaceKind.ImperialTemple;
    protected static bool School(PlaceKind k) => k is PlaceKind.ImperialSchool;
    protected static bool Garrison(PlaceKind k) => k is PlaceKind.Fortress or PlaceKind.Commandery;

    protected static Realm? RealmOf(HistoricEvent e) => e.Involved.OfType<Realm>().FirstOrDefault();
}

// ── The kinds a world's authors write ───────────────────────────────────────────

/// <summary>A lament for one dead person.</summary>
public sealed class Elegy : BookKind
{
    public override bool HostedBy(PlaceKind k) => Court(k) || Cloister(k);
    public override int MinEvents => 1;
    public override int MaxEvents => 1;
    public override Stance DefaultStance => Stance.Grief;
    public override bool MayCite(HistoricEvent e) => e is DeathEvent;

    public override List<HistoricEvent>? ChooseEvents(IReadOnlyList<HistoricEvent> c, Allegiance a, Random rng)
    {
        // Nobody writes an elegy for an enemy: the dead belong to the author's own side, or to no side.
        var mourned = c.Where(e => e is DeathEvent d && !(d.Figure.Affiliation is Realm r && a.Realm != null && r != a.Realm)).ToList();
        return Some(mourned, rng);
    }

    public override string Title(IReadOnlyList<HistoricEvent> e, IReadOnlyList<Book> b)
        => $"Elegy for {((DeathEvent)e[0]).Figure.FullName}";
}

/// <summary>A realm's years: its rulers, its borders, its wars.</summary>
public sealed class Annals : BookKind
{
    public override bool HostedBy(PlaceKind k) => Court(k);
    public override int MinEvents => 3;
    public override int MaxEvents => 8;

    public override bool MayCite(HistoricEvent e) => e is AccessionEvent { Office: Realm } or TerritoryEvent or RealmSplitEvent
        or FactionFoundedEvent { Faction: Realm } or FactionDissolvedEvent { Faction: Realm } or WarStartedEvent or WarEndedEvent
        or ChronicleEvent;

    public override List<HistoricEvent>? ChooseEvents(IReadOnlyList<HistoricEvent> c, Allegiance a, Random rng)
        => OneSubject(c, RealmOf, rng);

    public override string Title(IReadOnlyList<HistoricEvent> e, IReadOnlyList<Book> b)
        => $"Annals of {RealmOf(e[0])?.Name ?? "the realm"}";
}

/// <summary>One war, from its cause to its end.</summary>
public sealed class WarAccount : BookKind
{
    public override bool HostedBy(PlaceKind k) => Court(k) || Garrison(k);
    public override int MinEvents => 2;
    public override int MaxEvents => 6;
    public override bool MayCite(HistoricEvent e) => e is WarStartedEvent or WarEndedEvent or BattleEvent { War: not null };

    private static War? WarOf(HistoricEvent e) => e switch
    {
        WarStartedEvent w => w.War,
        WarEndedEvent w   => w.War,
        BattleEvent b     => b.War,
        _                 => null,
    };

    public override List<HistoricEvent>? ChooseEvents(IReadOnlyList<HistoricEvent> c, Allegiance a, Random rng)
        => OneSubject(c, WarOf, rng);

    public override string Title(IReadOnlyList<HistoricEvent> e, IReadOnlyList<Book> b)
        => $"An Account of {WarOf(e[0])!.Name}";
}

/// <summary>A ruling line: births, marriages, accessions and deaths.</summary>
public sealed class Genealogy : BookKind
{
    public override bool HostedBy(PlaceKind k) => Court(k);
    public override int MinEvents => 3;
    public override int MaxEvents => 8;
    public override bool MayCite(HistoricEvent e) => e is BirthEvent or MarriageEvent or AccessionEvent { Office: Realm } or DeathEvent;

    private static Realm? LineOf(HistoricEvent e) => e switch
    {
        BirthEvent b     => b.Figure.Affiliation as Realm,
        MarriageEvent m  => m.A.Affiliation as Realm ?? m.B.Affiliation as Realm,
        AccessionEvent a => a.Office as Realm,
        DeathEvent d     => d.Figure.Affiliation as Realm,
        _                => null,
    };

    public override List<HistoricEvent>? ChooseEvents(IReadOnlyList<HistoricEvent> c, Allegiance a, Random rng)
        => OneSubject(c, LineOf, rng);

    public override string Title(IReadOnlyList<HistoricEvent> e, IReadOnlyList<Book> b)
        => $"The Line of {LineOf(e[0])?.Name ?? "the house"}";
}

/// <summary>A faith's founding, spread and trials, told by its own.</summary>
public sealed class Hagiography : BookKind
{
    public override bool HostedBy(PlaceKind k) => Cloister(k);
    public override int MinEvents => 1;
    public override int MaxEvents => 4;
    public override Stance DefaultStance => Stance.Praise;
    public override bool MayCite(HistoricEvent e) => e is ReligionFoundedEvent or ReligiousChangeEvent or FaithPresenceEvent;

    internal static Religion? FaithOf(HistoricEvent e) => e switch
    {
        ReligionFoundedEvent r => r.Religion,
        ReligiousChangeEvent r => r.Religion,
        FaithPresenceEvent f   => f.Religion,
        _                      => null,
    };

    public override List<HistoricEvent>? ChooseEvents(IReadOnlyList<HistoricEvent> c, Allegiance a, Random rng)
        => OneSubject(c, FaithOf, rng, f => a.Faith == null || f == a.Faith);

    public override string Title(IReadOnlyList<HistoricEvent> e, IReadOnlyList<Book> b)
        => $"The Wonders of {FaithOf(e[0])!.Name}";
}

/// <summary>A faith attacked by one who keeps another.</summary>
public sealed class Polemic : BookKind
{
    public override bool HostedBy(PlaceKind k) => Cloister(k) || School(k);
    public override int MinEvents => 1;
    public override int MaxEvents => 3;
    public override Stance DefaultStance => Stance.Scorn;
    public override bool MayCite(HistoricEvent e) => e is ReligionFoundedEvent or ReligiousChangeEvent or FaithPresenceEvent;

    public override List<HistoricEvent>? ChooseEvents(IReadOnlyList<HistoricEvent> c, Allegiance a, Random rng)
        => OneSubject(c, Hagiography.FaithOf, rng, f => a.Faith != null && f != a.Faith);

    public override string Title(IReadOnlyList<HistoricEvent> e, IReadOnlyList<Book> b)
        => $"Against {Hagiography.FaithOf(e[0])!.Name}";
}

/// <summary>The story of one place: its founding, its battles, its fall.</summary>
public sealed class PlaceChronicle : BookKind
{
    public override bool HostedBy(PlaceKind k) => Cloister(k) || School(k) || k is PlaceKind.Port or PlaceKind.Citadel;
    public override int MinEvents => 1;
    public override int MaxEvents => 4;
    public override bool MayCite(HistoricEvent e) => e is PlaceFoundedEvent or PlaceRuinedEvent or BattleEvent { Place: not null };

    private static Place? PlaceOf(HistoricEvent e) => e switch
    {
        PlaceFoundedEvent p => p.Place,
        PlaceRuinedEvent p  => p.Place,
        BattleEvent b       => b.Place,
        _                   => null,
    };

    public override List<HistoricEvent>? ChooseEvents(IReadOnlyList<HistoricEvent> c, Allegiance a, Random rng)
        => OneSubject(c, PlaceOf, rng);

    public override string Title(IReadOnlyList<HistoricEvent> e, IReadOnlyList<Book> b)
        => $"Of {PlaceOf(e[0])!.Name}";
}

/// <summary>Mourning for what fell: a ruined place, a realm gone.</summary>
public sealed class Lament : BookKind
{
    public override bool HostedBy(PlaceKind k) => Cloister(k);
    public override int MinEvents => 1;
    public override int MaxEvents => 2;
    public override Stance DefaultStance => Stance.Grief;
    public override bool MayCite(HistoricEvent e) => e is PlaceRuinedEvent or FactionDissolvedEvent { Faction: Realm };

    public override string Title(IReadOnlyList<HistoricEvent> e, IReadOnlyList<Book> b) => e[0] switch
    {
        PlaceRuinedEvent p      => $"Lament for {p.Place.Name}",
        FactionDissolvedEvent f => $"Lament for {f.Faction.Name}",
        _                       => "A Lament",
    };
}

/// <summary>A song of a fight or a fallen hero.</summary>
public sealed class Ballad : BookKind
{
    public override bool HostedBy(PlaceKind k) => Court(k) || Garrison(k) || k is PlaceKind.Port;
    public override int MinEvents => 1;
    public override int MaxEvents => 2;
    public override Stance DefaultStance => Stance.Praise;
    public override bool MayCite(HistoricEvent e) => e is BattleEvent or DeathEvent { Cause: DeathCause.Battle or DeathCause.Murder or DeathCause.Execution };

    public override string Title(IReadOnlyList<HistoricEvent> e, IReadOnlyList<Book> b) => e[0] switch
    {
        BattleEvent x => $"The Ballad of {(x.Name.StartsWith("The ") ? "the " + x.Name[4..] : x.Name)}",
        DeathEvent d  => $"The Ballad of {d.Figure.FullName}",
        _             => "A Ballad",
    };
}

/// <summary>What the ships from Pyr brought, told by one who came on them or met them.</summary>
public sealed class Travelogue : BookKind
{
    public override bool HostedBy(PlaceKind k) => School(k) || k is PlaceKind.Port or PlaceKind.Citadel;
    public override int MinEvents => 1;
    public override int MaxEvents => 3;
    public override bool MayCite(HistoricEvent e) => e is ExpeditionArrivedEvent or ImperialEvent;

    public override List<HistoricEvent>? ChooseEvents(IReadOnlyList<HistoricEvent> c, Allegiance a, Random rng)
    {
        // Always about one landing, the latest the author could know of; maybe a step of the empire beside it.
        var arrival = c.LastOrDefault(e => e is ExpeditionArrivedEvent);
        if (arrival == null) return null;
        var chosen = new List<HistoricEvent> { arrival };
        var imperial = c.Where(e => e is ImperialEvent).ToList();
        if (imperial.Count > 0 && rng.Next(2) == 0) chosen.Add(imperial[rng.Next(imperial.Count)]);
        return chosen.OrderBy(e => e.Date.Round).ToList();
    }

    public override string Title(IReadOnlyList<HistoricEvent> e, IReadOnlyList<Book> b)
        => e.OfType<ExpeditionArrivedEvent>().FirstOrDefault() is { } x ? $"A Relation of {x.Expedition.Name}" : "A Relation of the Ships";
}

/// <summary>A reading of one earlier book, and sometimes of what it tells.</summary>
public sealed class Commentary : BookKind
{
    public override bool HostedBy(PlaceKind k) => Cloister(k) || School(k);
    public override int MinBooks => 1;
    public override int MaxBooks => 1;
    public override bool MayCiteBook(Book b) => true;
    public override string Title(IReadOnlyList<HistoricEvent> e, IReadOnlyList<Book> b) => $"A Commentary on {b[0].Name}";
}

/// <summary>An earlier book answered and denied.</summary>
public sealed class Refutation : BookKind
{
    public override bool HostedBy(PlaceKind k) => Cloister(k) || School(k);
    public override int MinBooks => 1;
    public override int MaxBooks => 1;
    public override Stance DefaultStance => Stance.Scorn;
    public override bool MayCiteBook(Book b) => b.Kind is not Florilegium;
    public override string Title(IReadOnlyList<HistoricEvent> e, IReadOnlyList<Book> b) => $"Against {b[0].Name}";
}

/// <summary>Excerpts gathered from several books.</summary>
public sealed class Florilegium : BookKind
{
    public override bool HostedBy(PlaceKind k) => Cloister(k) || School(k) || Court(k);
    public override int MinBooks => 2;
    public override int MaxBooks => 4;
    public override bool MayCiteBook(Book b) => b.Kind is not Florilegium;
    public override string Title(IReadOnlyList<HistoricEvent> e, IReadOnlyList<Book> b) => $"A Garland from {b.Count} Books";
}

// ── The kinds written to take a side ────────────────────────────────────────────
// Any event may be told in any of them, so nothing of history is beyond praise, blame, grief or
// mockery; which of them an author can write of an event is a matter of whose side they are on.

/// <summary>
/// A short piece for or against something that happened, with maybe another event or two of the same
/// people. The author never writes against their own side, nor for an enemy's: an event on the wrong
/// side of the piece is passed over, one that takes no side will do.
/// </summary>
public abstract class PartisanKind : BookKind
{
    public override bool HoldsItsStance => true;
    public override int MinEvents => 1;
    public override int MaxEvents => 3;
    public override bool MayCite(HistoricEvent e) => Iconography.IsSubject(e);

    /// <summary>Whether this author would write such a piece of an event with these sides.</summary>
    protected abstract bool Suits(HistoricInfo? ahead, HistoricInfo? behind, Allegiance a);

    public override List<HistoricEvent>? ChooseEvents(IReadOnlyList<HistoricEvent> c, Allegiance a, Random rng)
    {
        var suited = new List<HistoricEvent>();
        var unsided = new List<HistoricEvent>();
        foreach (var e in c)
        {
            var (ahead, behind) = EventSides.Of(e);
            if (Suits(ahead, behind, a)) suited.Add(e);
            else if (!a.Owns(ahead) && !a.Owns(behind) && !a.Opposes(ahead) && !a.Opposes(behind)) unsided.Add(e);
        }
        var pool = suited.Count > 0 && (unsided.Count == 0 || rng.Next(3) > 0) ? suited : unsided;
        if (pool.Count == 0) return null;
        // Half of them answer a book their country already reads, which is how one event comes to be
        // held two ways there.
        var talked = pool.Where(a.TalkedOf.Contains).ToList();
        if (talked.Count > 0 && rng.Next(2) == 0) pool = talked;

        // The kind of event first, then one of that kind: drawn straight, a country of a hundred
        // battles and one wedding would never see its wedding written of. Of two kinds drawn the rarer
        // is taken, for the same reason.
        var kinds = pool.GroupBy(Opinions.KindOf).OrderBy(g => g.Count()).ThenBy(g => g.Key).Select(g => g.Key).ToList();
        var kind = kinds[Math.Min(rng.Next(kinds.Count), rng.Next(kinds.Count))];
        var ofKind = pool.Where(e => Opinions.KindOf(e) == kind).ToList();
        var main = ofKind[rng.Next(ofKind.Count)];
        var chosen = new List<HistoricEvent> { main };
        var kin = pool.Where(e => e != main && HistoryGraph.AreRelated(main, e)).ToList();
        for (int more = rng.Next(MaxEvents); more > 0 && kin.Count > 0; more--)
        {
            int i = rng.Next(kin.Count);
            chosen.Add(kin[i]);
            kin.RemoveAt(i);
        }
        // The one it is about stays first: it is what the piece is named for.
        return chosen;
    }
}

/// <summary>Praise of one's own: a triumph, a founder, an enemy's fall.</summary>
public sealed class Panegyric : PartisanKind
{
    public override bool HostedBy(PlaceKind k) => Court(k) || Cloister(k) || k is PlaceKind.Port;
    public override Stance DefaultStance => Stance.Praise;
    protected override bool Suits(HistoricInfo? ahead, HistoricInfo? behind, Allegiance a) => a.Owns(ahead) || a.Opposes(behind);
    public override string Title(IReadOnlyList<HistoricEvent> e, IReadOnlyList<Book> b) => $"A Panegyric on {Iconography.TitleOf(e[0])}";
}

/// <summary>An accusation: a wrong done to one's own, or an enemy's good fortune called a crime.</summary>
public sealed class Philippic : PartisanKind
{
    public override bool HostedBy(PlaceKind k) => Court(k) || Garrison(k) || School(k) || Cloister(k);
    public override Stance DefaultStance => Stance.Blame;
    protected override bool Suits(HistoricInfo? ahead, HistoricInfo? behind, Allegiance a) => a.Opposes(ahead) || (a.Owns(behind) && ahead != null);
    public override string Title(IReadOnlyList<HistoricEvent> e, IReadOnlyList<Book> b) => $"A Philippic on {Iconography.TitleOf(e[0])}";
}

/// <summary>A song of mourning for a loss of one's own, or for what an enemy's gain cost.</summary>
public sealed class Dirge : PartisanKind
{
    public override bool HostedBy(PlaceKind k) => Cloister(k) || Court(k) || k is PlaceKind.Port;
    public override Stance DefaultStance => Stance.Grief;
    protected override bool Suits(HistoricInfo? ahead, HistoricInfo? behind, Allegiance a) => a.Owns(behind) || a.Opposes(ahead);
    public override string Title(IReadOnlyList<HistoricEvent> e, IReadOnlyList<Book> b) => $"A Dirge for {Iconography.TitleOf(e[0])}";
}

/// <summary>A lampoon pinned to a door: anything of an enemy's, won or lost.</summary>
public sealed class Pasquil : PartisanKind
{
    public override bool HostedBy(PlaceKind k) => School(k) || Garrison(k) || k is PlaceKind.Port or PlaceKind.Citadel or PlaceKind.Castle;
    public override Stance DefaultStance => Stance.Scorn;
    protected override bool Suits(HistoricInfo? ahead, HistoricInfo? behind, Allegiance a) => a.Opposes(ahead) || a.Opposes(behind);
    public override string Title(IReadOnlyList<HistoricEvent> e, IReadOnlyList<Book> b) => $"A Pasquil on {Iconography.TitleOf(e[0])}";
}

/// <summary>
/// Charters copied into one volume: who was founded where, which guild was chartered or banned, which
/// land changed hands. The one kind that keeps the orders and guilds.
/// </summary>
public sealed class Cartulary : BookKind
{
    public override bool HostedBy(PlaceKind k) => School(k) || Cloister(k) || k is PlaceKind.Port or PlaceKind.Citadel;
    public override int MinEvents => 1;
    public override int MaxEvents => 5;

    public override bool MayCite(HistoricEvent e) => e is OrganisationEvent or PlaceFoundedEvent or TerritoryEvent
        or FactionFoundedEvent { Faction: not Realm } or FactionDissolvedEvent { Faction: not Realm };

    public override string Title(IReadOnlyList<HistoricEvent> e, IReadOnlyList<Book> b)
        => e.Select(OrderOf).FirstOrDefault(o => o != null) is { } order ? $"The Charters of {order.Name}" : "A Book of Charters";

    private static HistoricFaction? OrderOf(HistoricEvent e) => e switch
    {
        OrganisationEvent o     => o.Organisation,
        FactionFoundedEvent f   => f.Faction,
        FactionDissolvedEvent f => f.Faction,
        _                       => null,
    };
}

// ── The kinds of the empire's own library ───────────────────────────────────────
// Written by hand from lore/11_texts_and_sources.md; each takes whatever its text tells.

public abstract class EmpireBookKind : BookKind
{
    public override bool Generated => false;
    public override int MaxEvents => 16;
    public override int MaxBooks => 4;
    public override bool MayCite(HistoricEvent e) => true;
    public override bool MayCiteBook(Book b) => true;
    public override string Title(IReadOnlyList<HistoricEvent> e, IReadOnlyList<Book> b) => Lemma;
}

/// <summary>The Ten Chapters, the Eleventh, the Descent: the word of a faith.</summary>
public sealed class Scripture : EmpireBookKind { }

/// <summary>A doctrine argued: On the Sole Hand, Plain Questions, the Manual of Sowing.</summary>
public sealed class Treatise : EmpireBookKind { }

/// <summary>A court's or a people's account of its years: the Deeds, the Ash Chronicle, the Annals of the Salt Palace.</summary>
public sealed class Chronicle : EmpireBookKind { }

/// <summary>A voyage or a world described: Out Through the Throat, Josu's journal, the Northern Letters.</summary>
public sealed class Relation : EmpireBookKind { }

/// <summary>Counts and tables: the Tables of Barnutum, the Register of Worlds, the Testology.</summary>
public sealed class Register : EmpireBookKind { }

/// <summary>Drama over accuracy: the Four Knights of Ban, the Princess and the Seagull, the Tide-Opera.</summary>
public sealed class Romance : EmpireBookKind { }

/// <summary>Songs, lays, hymns and litanies.</summary>
public sealed class Song : EmpireBookKind { }

/// <summary>Every kind, in a fixed order.</summary>
public static class BookKinds
{
    public static readonly IReadOnlyList<BookKind> All = new BookKind[]
    {
        new Elegy(), new Annals(), new WarAccount(), new Genealogy(), new Hagiography(), new Polemic(),
        new PlaceChronicle(), new Lament(), new Ballad(), new Travelogue(), new Commentary(), new Refutation(),
        new Florilegium(), new Panegyric(), new Philippic(), new Dirge(), new Pasquil(), new Cartulary(),
        new Scripture(), new Treatise(), new Chronicle(), new Relation(), new Register(), new Romance(), new Song(),
    };

    public static IEnumerable<BookKind> Generated => All.Where(k => k.Generated);

    public static T Get<T>() where T : BookKind => All.OfType<T>().First();
}
