using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.History.Engine;

namespace Cathedral.Game.History.Generation;

/// <summary>
/// Where an author has lived, as of the day they write: the places, the regions, and the realms that
/// held those regions while they lived there. What an author may cite first-hand is exactly what
/// happened at one of these, or to the whole world.
/// </summary>
public sealed class AuthorReach
{
    public List<Place> Places { get; } = new();
    public List<int> Regions { get; } = new();
    public List<Realm> Realms { get; } = new();

    public static AuthorReach Of(HistoricFigure author, WorldHistory h, int now)
    {
        var reach = new AuthorReach();
        foreach (var r in author.Residences.Where(r => r.From <= now))
        {
            if (r.Place != null && !reach.Places.Contains(r.Place)) reach.Places.Add(r.Place);
            if (r.Region >= 0 && !reach.Regions.Contains(r.Region)) reach.Regions.Add(r.Region);
            if (r.Realm != null && !reach.Realms.Contains(r.Realm)) reach.Realms.Add(r.Realm);
        }
        // Whoever holds the region they live in today is their realm too, even if it changed hands
        // since they settled.
        if (author.Residences.LastOrDefault(r => r.From <= now) is { Region: >= 0 } here
            && h.OwnerOf(here.Region) is { } holder && !reach.Realms.Contains(holder))
            reach.Realms.Add(holder);
        return reach;
    }

    /// <summary>Whether an event's news reached here: the whole world's, or of a place, region or realm lived in.</summary>
    public bool Covers(EventWhere? w) => w != null && w.Level switch
    {
        WhereLevel.World  => true,
        WhereLevel.Place  => Places.Contains(w.Place!),
        WhereLevel.Region => Regions.Contains(w.Region),
        WhereLevel.Realm  => w.Realms.Any(Realms.Contains),
        _                 => false,
    };
}

/// <summary>
/// Writes one book for an author: what they may cite (<see cref="AuthorReach"/>), what the kind takes
/// from it, how they take each thing (their allegiance against the event's sides), and where it is
/// then held. Everything through <see cref="HistorySimulation"/>, so the book is recorded and held
/// like any other change.
/// </summary>
public static class BookWriter
{
    /// <summary>The chance a partisan author tells a thing their own way.</summary>
    private const double DistortChance = 0.35;

    /// <summary>The events an author may cite first-hand today, oldest first, each once.</summary>
    public static List<HistoricEvent> Citable(HistoricFigure author, HistorySimulation sim)
    {
        var h = sim.History;
        var reach = AuthorReach.Of(author, h, sim.Now);
        var seen = new HashSet<HistoricEvent>();
        var all = new List<HistoricEvent>();
        void Take(IReadOnlyList<HistoricEvent> from)
        {
            foreach (var e in from)
                if (e.Date.Round < sim.Now && e is not (ResidenceEvent or BookWrittenEvent) && seen.Add(e)) all.Add(e);
        }
        Take(h.Index.WorldWide);
        foreach (var p in reach.Places) Take(h.Index.At(p));
        foreach (int r in reach.Regions) Take(h.Index.In(r));
        foreach (var k in reach.Realms) Take(h.Index.Of(k));
        // Stable: equal dates keep the order they were taken in, which is fixed.
        return all.OrderBy(e => e.Date.Round).ToList();
    }

    public static Allegiance AllegianceOf(HistoricFigure author, HistorySimulation sim)
    {
        var here = author.Residences.LastOrDefault();
        var realm = here is { Region: >= 0 } ? sim.History.OwnerOf(here.Region) : null;
        var faith = realm?.StateReligion ?? (author.Affiliation as Organisation)?.Faith;
        return new Allegiance(realm, faith, author.Affiliation);
    }

    /// <summary>
    /// Writes a book of <paramref name="kind"/>, or returns null when the author has nothing such a book
    /// could be made of. <paramref name="citable"/> is <see cref="Citable"/>, passed in so several kinds
    /// can be tried for one author without reading the index again.
    /// </summary>
    public static Book? Write(HistorySimulation sim, HistoricFigure author, Place? at, BookKind kind, List<HistoricEvent> citable)
    {
        var rng = sim.Rng;
        var allegiance = AllegianceOf(author, sim);

        List<HistoricEvent> events = new();
        if (kind.MaxEvents > 0)
        {
            var chosen = kind.ChooseEvents(citable.Where(kind.MayCite).ToList(), allegiance, rng);
            if (chosen == null) return null;
            events = chosen;
        }
        var books = kind.ChooseBooks(sim.History.BooksHeld.Where(b => b.Written.Round < sim.Now && kind.MayCiteBook(b)).ToList(), author, rng);
        if (books == null) return null;
        if (events.Count < kind.MinEvents || books.Count < kind.MinBooks || events.Count + books.Count == 0) return null;

        var book = new Book(kind.Title(events, books), kind, HistoryScope.World)
        {
            Author = author,
            Written = sim.Today,
            WrittenAt = at,
            Reach = AuthorReach.Of(author, sim.History, sim.Now),
        };
        foreach (var e in events)
        {
            var (stance, partisan) = StanceOn(e, kind, allegiance);
            var distortion = partisan && sim.Chance(DistortChance) ? Distort(e, allegiance, sim) : null;
            book.References.Add(BookReference.ToEvent(e, stance, distortion));
        }
        foreach (var b in books)
            book.References.Add(BookReference.ToBook(b, kind.DefaultStance == Stance.Scorn ? Stance.Scorn
                                                        : b.Author?.Affiliation != null && allegiance.Owns(b.Author.Affiliation) ? Stance.Praise
                                                        : kind.DefaultStance));

        sim.History.Books.Add(book);
        sim.Record(new BookWrittenEvent(sim.Today, HistoryScope.World, book));
        var here = author.Residences.LastOrDefault();
        sim.Hold(book, at, at?.Region ?? here?.Region ?? -1, author);
        return book;
    }

    /// <summary>Who came out of an event ahead, and who behind: the sides an allegiance takes.</summary>
    private static (HistoricInfo? Ahead, HistoricInfo? Behind) Sides(HistoricEvent e) => e switch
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
        FactionDissolvedEvent f => (f.AbsorbedBy, f.Faction),
        DeathEvent { Killer: { } k } d => (k.Affiliation, d.Figure.Affiliation),
        ReligiousChangeEvent { Proscribed: true } r => (r.Faction, r.Religion),
        ReligiousChangeEvent r  => (r.Religion, null),
        ReligionFoundedEvent r  => (r.Religion, r.Religion.Parent),
        FaithPresenceEvent f    => f.Becomes == FaithPresence.Extinct ? (null, f.Religion) : (f.Religion, null),
        _                       => (null, null),
    };

    /// <summary>The kind's take, turned by whose side the author is on. Partisan when they are on one.</summary>
    private static (Stance Stance, bool Partisan) StanceOn(HistoricEvent e, BookKind kind, Allegiance a)
    {
        var (ahead, behind) = Sides(e);
        if (a.Owns(ahead)) return (kind.DefaultStance == Stance.Grief ? Stance.Grief : Stance.Praise, true);
        if (a.Owns(behind)) return (kind.DefaultStance is Stance.Grief or Stance.Praise ? Stance.Grief : Stance.Blame, true);
        // A faith's own events, read by someone of another faith.
        if (kind.DefaultStance == Stance.Scorn) return (Stance.Scorn, a.Faith != null);
        return (kind.DefaultStance, false);
    }

    /// <summary>A partisan's version: a murder by their own side hidden, a war's start blamed on the other, or a wrong date.</summary>
    private static Distortion Distort(HistoricEvent e, Allegiance a, HistorySimulation sim)
    {
        switch (e)
        {
            case DeathEvent { Killer: { } k } d when a.Owns(k.Affiliation):
                return new DeathRecast(DeathCause.Natural);
            case DeathEvent { Killer: null, Cause: DeathCause.Natural or DeathCause.Illness } d
                when d.Figure.Affiliation != null && a.Owns(d.Figure.Affiliation):
                // Our ruler did not just die: the enemy, or someone, poisoned him.
                return new DeathRecast(DeathCause.Murder);
            case WarStartedEvent w when w.War.Attackers.Any(a.Owns) && w.War.Defenders.Count > 0:
                return new BlameShifted(w.War.Defenders[0]);
            case BattleEvent b when a.Owns(b.Loser) && b.Victor != null:
                return new Retold($"tells it as treachery by {b.Victor.Name}, not a defeat");
            case TerritoryEvent t when a.Owns(t.Gainer):
                return new Retold($"tells it as {t.Gainer.Name} taking back what was always its own");
            default:
                int shift = sim.Rng.Next(1, 16) * (sim.Chance(0.5) ? -1 : 1);
                return new DateShifted(e.Date.Round + shift);
        }
    }
}
