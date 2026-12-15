using System;
using System.Collections.Generic;
using System.Linq;

namespace Cathedral.Game.History;

/// <summary>Whose side an author is on when they write: the realm they live under, its faith, their order.</summary>
public sealed record Allegiance(Realm? Realm, Religion? Faith, HistoricFaction? Order)
{
    public static readonly Allegiance None = new(null, null, null);

    public bool Owns(HistoricInfo? info) => info != null && (info == Realm || info == Faith || info == Order);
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
        new Florilegium(),
        new Scripture(), new Treatise(), new Chronicle(), new Relation(), new Register(), new Romance(), new Song(),
    };

    public static IEnumerable<BookKind> Generated => All.Where(k => k.Generated);

    public static T Get<T>() where T : BookKind => All.OfType<T>().First();
}
