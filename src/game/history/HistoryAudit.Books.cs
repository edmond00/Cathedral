using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Cathedral.Game.History.Lore;

namespace Cathedral.Game.History;

// The library half of --history-audit: the empire's handwritten books against their own rules, each
// world's books, expeditions and holdings against the rules of who may write what, and the knowledge
// filter against itself. Every one of these is silent when wrong: a book citing what its author never
// heard of, a ship landing a book not yet written, a realm that knows less than its own regions.
public static partial class HistoryAudit
{
    private static void CheckLibrary(StringBuilder sb, List<string> faults, EmpireLore lore)
    {
        sb.AppendLine("LIBRARY");
        sb.AppendLine("-------");
        sb.AppendLine($"  {lore.Books.Count} empire books, {lore.Books.Sum(b => b.References.Count)} references, "
                    + $"{lore.Books.Sum(b => b.References.Count(r => r.Distortion != null))} told otherwise than they happened.");
        foreach (var b in lore.Books)
        {
            string at = $"empire book «{b.Name}»";
            if (b.Scope != HistoryScope.Empire) faults.Add($"{at}: not empire-scoped");
            if (!b.Written.IsKnown) faults.Add($"{at}: no date of writing");
            if (b.Author is { } a && b.Written.IsKnown
                && ((a.Born.IsKnown && b.Written.Round < a.Born.Round) || (a.Died.IsKnown && b.Written.Round > a.Died.Round)))
                faults.Add($"{at}: written in {b.Written}, outside its author {a.Name}'s life ({a.Born} to {a.Died})");
            CheckReferences(faults, at, b);
            foreach (var e in b.CitedEvents.Where(e => e.Scope != HistoryScope.Empire))
                faults.Add($"{at}: cites a world event ({e.Describe()})");
        }
        sb.AppendLine();
    }

    /// <summary>What every book must keep: its kind's rules and counts, and nothing cited from its own future.</summary>
    private static void CheckReferences(List<string> faults, string at, Book b)
    {
        var events = b.CitedEvents.ToList();
        var books = b.CitedBooks.ToList();
        foreach (var e in events)
        {
            if (!b.Kind.MayCite(e)) faults.Add($"{at}: a {b.Kind.Lemma} may not cite {e.GetType().Name} ({e.Describe()})");
            if (e.Date.Round > b.Written.Round) faults.Add($"{at}, written {b.Written}, cites an event of {e.Date}");
        }
        foreach (var c in books)
        {
            if (!b.Kind.MayCiteBook(c)) faults.Add($"{at}: a {b.Kind.Lemma} may not cite the {c.Kind.Lemma} «{c.Name}»");
            if (c.Written.Round > b.Written.Round || c == b) faults.Add($"{at}, written {b.Written}, cites «{c.Name}», written {c.Written}");
        }
        if (events.Count < b.Kind.MinEvents || events.Count > b.Kind.MaxEvents)
            faults.Add($"{at}: {events.Count} event(s), a {b.Kind.Lemma} takes {b.Kind.MinEvents} to {b.Kind.MaxEvents}");
        if (books.Count < b.Kind.MinBooks || books.Count > b.Kind.MaxBooks)
            faults.Add($"{at}: {books.Count} book(s), a {b.Kind.Lemma} takes {b.Kind.MinBooks} to {b.Kind.MaxBooks}");
    }

    private static void CheckBooks(List<string> faults, string where, WorldHistory h)
    {
        int present = HistoryCalendar.PresentRound;

        // Every world event knows where it happened.
        foreach (var e in h.Chronology.Events)
        {
            if (e.Where == null) { faults.Add($"{where}: an event with no WHERE ({e.Describe()})"); break; }
            if (e.Where.Level == WhereLevel.Place && e.Where.Place!.Region != e.Where.Region)
            { faults.Add($"{where}: an event placed at {e.Where.Place.Name} but in region {e.Where.Region}"); break; }
        }

        // Residences are a world's to give, and in order.
        foreach (var f in h.Figures.Where(f => f.Residences.Count > 0))
            for (int i = 1; i < f.Residences.Count; i++)
                if (f.Residences[i].From < f.Residences[i - 1].From)
                    faults.Add($"{where}: {f.Name} moves into the past ({f.Residences[i].From} after {f.Residences[i - 1].From})");
        foreach (var f in h.Empire.Figures.Where(f => f.Residences.Count > 0))
            faults.Add($"{where}: the empire figure {f.Name} was given a residence");

        // Books: their author lived where they cite from, and wrote alive.
        foreach (var b in h.Books)
        {
            string at = $"{where}: «{b.Name}» ({b.Written})";
            if (b.Author == null) { faults.Add($"{at} has no author"); continue; }
            if (b.Written.Round > present) faults.Add($"{at} is written after the present");
            if (!b.Author.IsAliveAt(b.Written.Round)) faults.Add($"{at} is written by {b.Author.Name}, who is not alive then");
            if (b.Author.Residences.All(r => r.From > b.Written.Round)) faults.Add($"{at}: its author lived nowhere yet");
            CheckReferences(faults, at, b);
            foreach (var e in b.CitedEvents)
            {
                if (e.Scope != HistoryScope.World) faults.Add($"{at} cites an empire event first-hand ({e.Describe()})");
                else if (b.Reach == null || !b.Reach.Covers(e.Where))
                    faults.Add($"{at} cites {e.Describe()} ({e.Where}), which its author's places never heard of");
            }
            foreach (var c in b.CitedBooks)
                if (!h.Holdings.Any(x => x.Book == c && x.Since <= b.Written.Round))
                    faults.Add($"{at} cites «{c.Name}», not yet on the world");
        }

        // Holdings come after the book, and stand where they say.
        foreach (var x in h.Holdings)
        {
            if (x.Since < x.Book.Written.Round) faults.Add($"{where}: «{x.Book.Name}» is held from {x.Since}, before it was written ({x.Book.Written})");
            if (x.Place != null && x.Place.Region != x.Region) faults.Add($"{where}: «{x.Book.Name}» held at {x.Place.Name} but in region {x.Region}");
        }

        // Expeditions: before the Hatching, carrying only what was written, and only to a world the empire reached.
        foreach (var x in h.Expeditions)
        {
            if (x.Arrived.Round >= HistoryCalendar.HatchingRound) faults.Add($"{where}: {x.Name} lands in {x.Arrived}, after the last ship");
            foreach (var b in x.Cargo.Where(b => b.Written.Round >= x.Arrived.Round))
                faults.Add($"{where}: {x.Name} ({x.Arrived}) carries «{b.Name}», written {b.Written}");
            foreach (var b in x.Cargo.Where(b => b.Scope != HistoryScope.Empire))
                faults.Add($"{where}: {x.Name} carries the world book «{b.Name}»");
        }
        if (h.World.Status == ImperialStatus.Unvisited && h.Expeditions.Count > 0)
            faults.Add($"{where}: an unvisited world received {h.Expeditions.Count} expedition(s)");
        if (h.World.Status != ImperialStatus.Unvisited && h.Expeditions.Count == 0)
            faults.Add($"{where}: the empire reached this world and no expedition ever landed");

        // The filter against itself: a node knows everything under it, and a deeper search knows more.
        var world = EventSet(h, KnowledgeWhere.World, HistoryKnowledge.DefaultMaxDepth);
        foreach (var realm in h.LivingRealms.Take(4))
        {
            var r = EventSet(h, KnowledgeWhere.Of(realm), HistoryKnowledge.DefaultMaxDepth);
            var union = new HashSet<HistoricEvent>();
            foreach (int region in realm.Regions) union.UnionWith(EventSet(h, KnowledgeWhere.InRegion(region), HistoryKnowledge.DefaultMaxDepth));
            if (!r.IsSubsetOf(world)) faults.Add($"{where}: {realm.Name} knows events the whole world does not");
            if (!r.SetEquals(union)) faults.Add($"{where}: {realm.Name} knows {r.Count} event(s), its regions together {union.Count}");
        }
        var shallow = EventSet(h, KnowledgeWhere.World, 1);
        if (!shallow.IsSubsetOf(world)) faults.Add($"{where}: following citations deeper loses events");
        foreach (var known in HistoryKnowledge.Query(h, KnowledgeWhere.World))
            foreach (var p in known.Provenance.Where(p => p.Depth > HistoryKnowledge.DefaultMaxDepth))
                faults.Add($"{where}: {known.Event.Describe()} known through {p.Depth} books, past the limit");
    }

    private static HashSet<HistoricEvent> EventSet(WorldHistory h, KnowledgeWhere where, int depth)
        => HistoryKnowledge.Query(h, where, depth).Select(k => k.Event).ToHashSet();

    private static string BookRow(WorldHistory h)
    {
        var world = HistoryKnowledge.Query(h, KnowledgeWhere.World);
        var placesWithBooks = h.Holdings.Where(x => x.Place != null).Select(x => x.Place!).Distinct().ToList();
        double perPlace = placesWithBooks.Count == 0 ? 0
            : placesWithBooks.Average(p => HistoryKnowledge.Query(h, KnowledgeWhere.At(p)).Count);
        int imperial = world.Count(k => k.Event.Scope == HistoryScope.Empire);
        return $"  {Trim(h.World.Name, 15),-15}  {h.Expeditions.Count,5}  {h.BooksHeld.Count(b => b.Scope == HistoryScope.Empire),6}  "
             + $"{h.Books.Count,6}  {h.Figures.Count(f => f.Residences.Count > 0),7}  {h.Holdings.Count,8}  "
             + $"{world.Count,6} ({imperial,3} imp.)  {perPlace,8:0.0}";
    }

    private static void ReportBooks(StringBuilder sb, List<string> faults, List<string> rows, HashSet<Type> produced, WorldHistory? showcase)
    {
        sb.AppendLine("BOOKS");
        sb.AppendLine("-----");
        sb.AppendLine("  world            ships  brought  written  movers  holdings  known (world)      per place");
        foreach (var r in rows) sb.AppendLine(r);
        sb.AppendLine();
        foreach (var kind in BookKinds.Generated.Where(k => !produced.Contains(k.GetType())))
            faults.Add($"the book kind {kind.Lemma} was written on none of the sampled worlds");

        if (showcase == null) return;
        sb.AppendLine($"SAMPLE: the books of {showcase.World.Name}");
        sb.AppendLine("----------------------------------");
        foreach (var x in showcase.Expeditions.Take(3))
            sb.AppendLine($"  {x.Arrived}: {showcase.Chronology.Events.OfType<ExpeditionArrivedEvent>().First(e => e.Expedition == x).Describe()}");
        foreach (var kind in BookKinds.Generated)
        {
            var b = showcase.Books.FirstOrDefault(x => x.Kind == kind);
            if (b == null) continue;
            sb.AppendLine($"  {b} [{kind.Lemma}]");
            foreach (var r in b.References.Take(3)) sb.AppendLine($"      {r}");
        }
        var shelf = showcase.Holdings.Where(x => x.Place != null).GroupBy(x => x.Place!)
            .OrderByDescending(g => g.Count()).ThenBy(g => g.Key.Name).FirstOrDefault()?.Key;
        if (shelf != null)
        {
            var known = HistoryKnowledge.Query(showcase, KnowledgeWhere.At(shelf));
            sb.AppendLine();
            sb.AppendLine($"  What can be known at {shelf.Name} ({shelf.Kind}): {HistoryKnowledge.HoldingsAt(showcase, KnowledgeWhere.At(shelf)).Count} book(s), {known.Count} event(s).");
            foreach (var k in known.TakeLast(10))
            {
                var p = k.Provenance[0];
                string chain = string.Join(" > ", p.Chain.Select(c => $"«{c.Name}»"));
                sb.AppendLine($"    {k.Event.Date}: {k.Event.Describe()}");
                sb.AppendLine($"        via {chain}, {p.Reference.Stance}{(p.Reference.Distortion == null ? "" : ", " + p.Reference.Distortion.Describe(k.Event))}"
                            + (k.Provenance.Count > 1 ? $" (+{k.Provenance.Count - 1} other)" : ""));
            }
        }
        sb.AppendLine();
    }
}
