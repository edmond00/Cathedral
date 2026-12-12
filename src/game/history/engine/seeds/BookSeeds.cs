using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.History.Generation;

namespace Cathedral.Game.History.Engine.Seeds;

// The world's own writing: a court's annals, a monastery's commentaries, a port's relations of the
// ships. The pulse picks a house of letters, an author there, and a kind of book that house writes.

/// <summary>
/// Somewhere with a court, a cloister or a school, someone writes a book. The author is someone
/// already living there, an expeditioner from the same region who comes to it, or a new writer who
/// settles there for it. Of the kinds the place writes, the first the author has matter for is written.
/// </summary>
public sealed class BookPulseSeed : PulseSeed, ILibrarySeed
{
    public BookPulseSeed(int due) : base(due) { }

    /// <summary>Rounds between two books, on the whole world.</summary>
    public const int MinInterval = 8, MaxInterval = 24;

    protected override HistorySeed? Next(HistorySimulation sim) => new BookPulseSeed(sim.Later(MinInterval, MaxInterval));

    public static bool IsHouseOfLetters(Place p, int now)
        => !p.IsRuinedAt(now) && BookKinds.Generated.Any(k => k.HostedBy(p.Kind));

    protected override void Act(HistorySimulation sim)
    {
        var hosts = sim.History.Places.Where(p => IsHouseOfLetters(p, sim.Now)).ToList();
        if (hosts.Count == 0) return;
        var place = sim.Pick(hosts);
        var author = AuthorAt(sim, place);

        var citable = BookWriter.Citable(author, sim);
        var kinds = BookKinds.Generated.Where(k => k.HostedBy(place.Kind)).ToList();
        for (int i = kinds.Count - 1; i > 0; i--)
        {
            int j = sim.Rng.Next(i + 1);
            (kinds[i], kinds[j]) = (kinds[j], kinds[i]);
        }
        foreach (var kind in kinds)
        {
            if (BookWriter.Write(sim, author, place, kind, citable) == null) continue;
            if (sim.Chance(0.2)) sim.Sow(new RelocationSeed(sim.Later(3, 20), author));
            return;
        }
    }

    private static HistoricFigure AuthorAt(HistorySimulation sim, Place place)
    {
        bool LivesAt(HistoricFigure f, System.Func<Residence, bool> test)
            => f.IsAliveAt(sim.Now) && f.Residences.Count > 0 && test(f.Residences[^1]);

        var residents = sim.History.Figures.Where(f => LivesAt(f, r => r.Place == place)).ToList();
        if (residents.Count > 0 && sim.Chance(0.45)) return sim.Pick(residents);

        var expeditioners = sim.History.Expeditions.SelectMany(x => x.Members)
            .Where(f => LivesAt(f, r => r.Region == place.Region && r.Place != place)).Distinct().ToList();
        if (expeditioners.Count > 0 && sim.Chance(0.3))
        {
            var newcomer = sim.Pick(expeditioners);
            sim.Settle(newcomer, place);
            return newcomer;
        }

        var holder = sim.History.OwnerOf(place.Region);
        var order = sim.History.LivingOrganisations.Where(o => o.HomeRegion == place.Region && !o.Clandestine).ToList();
        HistoricFaction? affiliation = order.Count > 0 && sim.Chance(0.4) ? sim.Pick(order) : holder;
        var writer = sim.NewAdult(affiliation, imperial: place.IsImperialWork, minYearsLeft: 5, maxYearsLeft: 40,
            why: $"A writer of {place.Name}.");
        sim.Settle(writer, place);
        return writer;
    }
}

/// <summary>An author or an expeditioner moves on to another house of letters, taking their books with them.</summary>
public sealed class RelocationSeed : HistorySeed, ILibrarySeed
{
    public RelocationSeed(int due, HistoricFigure who) : base(due) => Who = who;

    public HistoricFigure Who { get; }

    public override bool CanSprout(HistorySimulation sim) => Who.IsAliveAt(sim.Now);

    public override void Sprout(HistorySimulation sim)
    {
        var here = Who.Residences.LastOrDefault();
        var hosts = sim.History.Places.Where(p => BookPulseSeed.IsHouseOfLetters(p, sim.Now) && p != here?.Place).ToList();
        if (hosts.Count == 0) return;
        // Most go somewhere else entirely: another region is twice as likely as their own.
        var away = hosts.Where(p => p.Region != here?.Region).ToList();
        var to = away.Count > 0 && sim.Rng.Next(3) > 0 ? sim.Pick(away) : sim.Pick(hosts);
        sim.Settle(Who, to);
    }
}
