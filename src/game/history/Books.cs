using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.History.Generation;

namespace Cathedral.Game.History;

/// <summary>
/// A stretch of a person's life in one place: from <see cref="From"/>, at <see cref="Place"/> (or only
/// somewhere in <see cref="Region"/>, for an expeditioner landed where nothing stands), under the realm
/// that held that region <b>then</b>. Only authors and expeditioners are given residences.
/// </summary>
public sealed record Residence(Place? Place, int Region, Realm? Realm, int From);

/// <summary>How a book takes what it tells.</summary>
public enum Stance
{
    Neutral,
    Praise,
    Blame,
    Grief,
    Scorn,
}

/// <summary>
/// How a book's telling of an event departs from the truth. The true event is always the one referred
/// to; the distortion is what this book says instead. Nothing here is ever invented whole.
/// </summary>
public abstract class Distortion
{
    /// <summary>What the book says, as one sentence about the event.</summary>
    public abstract string Describe(HistoricEvent truth);
}

/// <summary>The book puts the event at another round.</summary>
public sealed class DateShifted : Distortion
{
    public DateShifted(int round) => Round = round;
    public int Round { get; }
    public override string Describe(HistoricEvent truth) => $"dates it to {HistoricDate.At(Round)}";
}

/// <summary>The book lays the deed at someone else's door.</summary>
public sealed class BlameShifted : Distortion
{
    public BlameShifted(HistoricInfo onto) => Onto = onto;
    public HistoricInfo Onto { get; }
    public override string Describe(HistoricEvent truth) => $"lays it at the door of {Onto.Name}";
}

/// <summary>The book tells a death otherwise: a murder as a natural end, an illness as a poisoning.</summary>
public sealed class DeathRecast : Distortion
{
    public DeathRecast(DeathCause told, HistoricInfo? by = null)
    {
        Told = told;
        By = by;
    }

    public DeathCause Told { get; }
    public HistoricInfo? By { get; }

    public override string Describe(HistoricEvent truth)
        => By == null ? $"tells it as a death by {Told.ToString().ToLowerInvariant()}"
                      : $"tells it as a death by {Told.ToString().ToLowerInvariant()} at the hands of {By.Name}";
}

/// <summary>The book's own version of what happened, in a sentence (the lore's "versions in circulation").</summary>
public sealed class Retold : Distortion
{
    public Retold(string version) => Version = version;
    public string Version { get; }
    public override string Describe(HistoricEvent truth) => Version;
}

/// <summary>One thing a book refers to: an event, or an earlier book, with the author's take on it.</summary>
public sealed class BookReference
{
    private BookReference(HistoricEvent? e, Book? b, Stance stance, Distortion? distortion)
    {
        Event = e;
        Book = b;
        Stance = stance;
        Distortion = distortion;
    }

    public static BookReference ToEvent(HistoricEvent e, Stance stance, Distortion? distortion = null) => new(e, null, stance, distortion);
    public static BookReference ToBook(Book b, Stance stance) => new(null, b, stance, null);

    public HistoricEvent? Event { get; }
    public Book? Book { get; }
    public Stance Stance { get; }
    public Distortion? Distortion { get; }

    public override string ToString()
    {
        string what = Event != null ? $"{Event.Date}: {Event.Describe()}" : $"«{Book!.Name}»";
        string how = Distortion == null ? "" : $" — but {Distortion.Describe(Event!)}";
        return $"[{Stance}] {what}{how}";
    }
}

/// <summary>
/// A written work: who wrote it, when and where, what kind of book it is, and what it refers to.
///
/// <para>Empire books are the lore's named texts (<c>lore/11_texts_and_sources.md</c>), written by hand
/// in <c>EmpireLore.Books.cs</c> and shared by every world; a world holds them only once an expedition
/// has brought them. World books are written by the world's own authors during its history. Where a
/// book is held on a world is the world's (<see cref="WorldHistory.Holdings"/>), never the book's,
/// because an empire book is shared.</para>
/// </summary>
public sealed class Book : HistoricInfo
{
    public Book(string title, BookKind kind, HistoryScope scope) : base(title, scope) => Kind = kind;

    public BookKind Kind { get; }

    /// <summary>The author, or null for an anonymous empire text (a song, a court's annals).</summary>
    public HistoricFigure? Author { get; init; }

    public HistoricDate Written { get; init; }

    /// <summary>Where a world book was written. Null for an empire book, and for one written in a region with no place.</summary>
    public Place? WrittenAt { get; init; }

    /// <summary>For an empire book written on one of the lore's worlds (Josu's journal, on Belune): that world.</summary>
    public WorldInfo? WrittenOn { get; init; }

    public List<BookReference> References { get; } = new();

    /// <summary>
    /// For a world book: where its author had lived when they wrote it, the whole of what they could
    /// cite first-hand. Kept so the audit can check every reference against it.
    /// </summary>
    public AuthorReach? Reach { get; init; }

    public IEnumerable<HistoricEvent> CitedEvents => References.Where(r => r.Event != null).Select(r => r.Event!);
    public IEnumerable<Book> CitedBooks => References.Where(r => r.Book != null).Select(r => r.Book!);

    public override string ToString() => Author == null ? $"«{Name}» ({Written})" : $"«{Name}», {Author.Name} ({Written})";
}

/// <summary>
/// A book held on this world: in a place, or only somewhere in a region (landed with an expedition
/// where nothing stands). <see cref="Via"/> is what brought it: its author, an expedition, a carrier.
/// Books are never lost; a book can be held in several places, one holding each.
/// </summary>
public sealed record BookHolding(Book Book, Place? Place, int Region, int Since, HistoricInfo? Via);

/// <summary>What an imperial ship came down the vortex for.</summary>
public enum ExpeditionKind
{
    /// <summary>The first ship: the world is found.</summary>
    Contact,
    Exploration,
    Trade,
    Mission,
    /// <summary>Troops and governors for a held world.</summary>
    Garrison,
    /// <summary>The Principian Inquisition's grey priests.</summary>
    Inquisition,
    /// <summary>Settlers, physicians, the sick: Belune's sanatoria.</summary>
    Settlement,
}

/// <summary>
/// One imperial ship, or a small fleet, that came down a world's vortex: who led it, who came with it
/// (world figures born in the empire, who stay and live here), where it landed, and the books it
/// carried. A lore world's expeditions may be led by an empire figure (Josu Exculato), who is named
/// and never given a life on the world; the crew always is.
/// </summary>
public sealed class Expedition : HistoricInfo
{
    public Expedition(string name, ExpeditionKind kind) : base(name, HistoryScope.World) => Kind = kind;

    public ExpeditionKind Kind { get; }
    public HistoricFigure? Leader { get; init; }
    public List<HistoricFigure> Members { get; } = new();
    public HistoricDate Arrived { get; init; }

    /// <summary>The region it landed in.</summary>
    public int Region { get; init; } = -1;

    /// <summary>The place it put in at, when one stood there.</summary>
    public Place? Landing { get; init; }

    public List<Book> Cargo { get; } = new();
}
