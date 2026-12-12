using System.Collections.Generic;
using System.Linq;

namespace Cathedral.Game.History;

/// <summary>
/// A node of the world's hierarchy to ask about: the whole world, a realm (the regions it holds
/// today), a region, or a place. Unclaimed regions belong to the world directly and to no realm.
/// </summary>
public sealed class KnowledgeWhere
{
    private KnowledgeWhere(WhereLevel level, Realm? realm, int region, Place? place)
    {
        Level = level;
        Realm = realm;
        Region = region;
        Place = place;
    }

    public WhereLevel Level { get; }
    public Realm? Realm { get; }
    public int Region { get; }
    public Place? Place { get; }

    public static readonly KnowledgeWhere World = new(WhereLevel.World, null, -1, null);
    public static KnowledgeWhere Of(Realm realm) => new(WhereLevel.Realm, realm, -1, null);
    public static KnowledgeWhere InRegion(int region) => new(WhereLevel.Region, null, region, null);
    public static KnowledgeWhere At(Place place) => new(WhereLevel.Place, null, place.Region, place);

    /// <summary>Whether a holding lies at this node or anywhere under it.</summary>
    public bool Contains(BookHolding h, WorldHistory world) => Level switch
    {
        WhereLevel.World  => true,
        WhereLevel.Realm  => h.Region >= 0 && world.OwnerOf(h.Region) == Realm,
        WhereLevel.Region => h.Region == Region,
        WhereLevel.Place  => h.Place == Place,
        _                 => false,
    };

    public override string ToString() => Level switch
    {
        WhereLevel.World  => "the whole world",
        WhereLevel.Realm  => Realm!.Name,
        WhereLevel.Region => $"region {Region}",
        WhereLevel.Place  => Place!.Name,
        _                 => "nowhere",
    };
}

/// <summary>
/// How one book brings one event to a location: the book held there (<see cref="Holding"/>), the
/// chain of books from it down to the one that tells the event (<see cref="Chain"/>, the held book
/// first, the teller last), and that teller's reference: its stance and its distortion.
/// <see cref="Depth"/> is the chain's length: 1 when the held book tells the event itself.
/// </summary>
public sealed record Provenance(BookHolding Holding, IReadOnlyList<Book> Chain, BookReference Reference)
{
    public int Depth => Chain.Count;
    public Book Teller => Chain[^1];
}

/// <summary>An event knowable at a location, with every way it is known there.</summary>
public sealed record KnownEvent(HistoricEvent Event, IReadOnlyList<Provenance> Provenance)
{
    /// <summary>The fewest books between the location and the event.</summary>
    public int Nearest => Provenance.Min(p => p.Depth);
}

/// <summary>
/// What can be known of history at a location, through its books. A location holds the books its
/// authors wrote there or brought with them, and the books expeditions landed there or their crews
/// carried there; a node holds the books of everything under it. Every event those books tell is
/// known, and every event the books they cite tell, down to <c>maxDepth</c> books from the shelf.
///
/// <para>Runs on demand over <see cref="WorldHistory.Holdings"/>: the history is regenerated from the
/// seed on every New and Continue, so a precomputed answer would only be this same pass made earlier,
/// for every location whether visited or not. Deterministic: lists are walked in their fixed order.</para>
/// </summary>
public static class HistoryKnowledge
{
    public const int DefaultMaxDepth = 2;

    /// <summary>The books held at <paramref name="where"/> or under it, one holding each (the first).</summary>
    public static List<BookHolding> HoldingsAt(WorldHistory world, KnowledgeWhere where)
    {
        var seen = new HashSet<Book>();
        var result = new List<BookHolding>();
        foreach (var h in world.Holdings)
            if (where.Contains(h, world) && seen.Add(h.Book)) result.Add(h);
        return result;
    }

    /// <summary>The events knowable at <paramref name="where"/>, oldest first, each with its provenance.</summary>
    public static List<KnownEvent> Query(WorldHistory world, KnowledgeWhere where, int maxDepth = DefaultMaxDepth)
    {
        var order = new List<HistoricEvent>();
        var found = new Dictionary<HistoricEvent, List<Provenance>>();

        foreach (var holding in HoldingsAt(world, where))
        {
            // Breadth first down this shelf book's citations; a book reached twice in one chain is not re-read.
            var queue = new Queue<List<Book>>();
            queue.Enqueue(new List<Book> { holding.Book });
            var visited = new HashSet<Book> { holding.Book };
            while (queue.Count > 0)
            {
                var chain = queue.Dequeue();
                var book = chain[^1];
                foreach (var r in book.References)
                {
                    if (r.Event != null)
                    {
                        if (!found.TryGetValue(r.Event, out var list)) { found[r.Event] = list = new List<Provenance>(); order.Add(r.Event); }
                        list.Add(new Provenance(holding, chain, r));
                    }
                    else if (r.Book != null && chain.Count < maxDepth && visited.Add(r.Book))
                    {
                        queue.Enqueue(new List<Book>(chain) { r.Book });
                    }
                }
            }
        }

        return order.OrderBy(e => e.Date.Round)
                    .Select(e => new KnownEvent(e, found[e]))
                    .ToList();
    }
}
