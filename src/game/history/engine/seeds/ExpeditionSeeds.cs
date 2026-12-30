using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.History.Generation;

namespace Cathedral.Game.History.Engine.Seeds;

// The ships from Pyr. The first contact is the first expedition; after it, a pulse brings more until
// the Hatching, more often to a world the empire holds than to one it only visits. A lore world may
// write its own (Josu Exculato on Belune), and then the pulse only takes over after the last of them.

/// <summary>
/// One expedition lands. Its leader is given (a lore figure, an empire captain) or made up; its crew
/// are always made up, born in the empire and from now on of this world. The books it carries are the
/// ones given, or drawn from the empire's library among those already written.
/// </summary>
public sealed class ExpeditionSeed : HistorySeed, ILibrarySeed
{
    public ExpeditionSeed(int due, ExpeditionKind kind, HistoricFigure? leader = null, IReadOnlyList<Book>? cargo = null,
                          string? name = null) : base(due)
    {
        Kind = kind;
        Leader = leader;
        Cargo = cargo;
        Name = name;
    }

    public ExpeditionKind Kind { get; }
    public HistoricFigure? Leader { get; }
    public IReadOnlyList<Book>? Cargo { get; }
    public string? Name { get; }

    public override bool CanSprout(HistorySimulation sim) => sim.Now < HistoryCalendar.HatchingRound;

    public override void Sprout(HistorySimulation sim) => Expeditions.Land(sim, Kind, Leader, Cargo, Name);
}

/// <summary>The ships keep coming, until Pyr's light goes out.</summary>
public sealed class ExpeditionPulseSeed : PulseSeed, ILibrarySeed
{
    public ExpeditionPulseSeed(int due) : base(due) { }

    public override bool CanSprout(HistorySimulation sim) => sim.Now < HistoryCalendar.HatchingRound;

    protected override HistorySeed? Next(HistorySimulation sim)
        => new ExpeditionPulseSeed(sim.History.World.Status == ImperialStatus.Held ? sim.Later(15, 45) : sim.Later(40, 140));

    protected override void Act(HistorySimulation sim)
    {
        bool held = sim.History.Province != null;
        ExpeditionKind kind;
        if (held)
        {
            int roll = sim.Rng.Next(10);
            kind = roll < 3 ? ExpeditionKind.Garrison
                 : roll < 5 ? ExpeditionKind.Settlement
                 : roll < 7 ? (sim.Now >= HistoryCalendar.InquisitionRound ? ExpeditionKind.Inquisition : ExpeditionKind.Mission)
                 : roll < 9 ? ExpeditionKind.Trade
                 : ExpeditionKind.Mission;
        }
        else
        {
            int roll = sim.Rng.Next(10);
            kind = roll < 5 ? ExpeditionKind.Trade : roll < 8 ? ExpeditionKind.Mission : ExpeditionKind.Exploration;
        }
        Expeditions.Land(sim, kind, null, null, null);
    }
}

/// <summary>How an expedition is put on a world.</summary>
public static class Expeditions
{
    private static readonly string[] Virtues = { "Patience", "Mercy", "Constancy", "Silence", "Vigil", "Grace", "Thrift", "Resolve", "Temperance", "Candour" };
    private static readonly string[] Principia = { "Rhesis", "Qoth", "Adswaru", "Repance", "Rhema", "Silance" };

    public static Expedition Land(HistorySimulation sim, ExpeditionKind kind, HistoricFigure? leader,
                                  IReadOnlyList<Book>? cargo, string? name)
    {
        var h = sim.History;
        int region = LandingRegion(sim, kind);
        var landing = region < 0 ? null
            : h.Places.Where(p => p.Region == region && !p.IsRuinedAt(sim.Now))
                      .OrderBy(p => p.Kind == PlaceKind.Port ? 0 : p.Kind is PlaceKind.Commandery or PlaceKind.Citadel ? 1 : 2)
                      .FirstOrDefault();

        string ship = $"the {sim.Pick(Virtues)} of {sim.Pick(Principia)}";
        var x = new Expedition(name ?? ship, kind)
        {
            Leader = leader ?? sim.NewAdult(null, imperial: true, why: $"Captain of {ship}, come down the vortex of {h.World.Name}."),
            Arrived = sim.Today,
            Region = region,
            Landing = landing,
        };
        int crew = sim.Rng.Next(1, 4);
        for (int i = 0; i < crew; i++)
            x.Members.Add(sim.NewAdult(null, imperial: true, why: $"{Role(kind)} who came on {x.Name} and stayed."));
        if (x.Leader!.Scope == HistoryScope.World && !x.Members.Contains(x.Leader)) x.Members.Insert(0, x.Leader);
        x.Cargo.AddRange(cargo ?? DrawCargo(sim, kind));
        h.Expeditions.Add(x);

        sim.Record(new ExpeditionArrivedEvent(sim.Today, HistoryScope.World, x, region >= 0 ? sim.RegionName(region) : null));
        foreach (var b in x.Cargo) sim.Hold(b, landing, region, x);
        foreach (var m in x.Members)
        {
            sim.Settle(m, landing, region);
            if (sim.Chance(0.4)) sim.Sow(new RelocationSeed(sim.Later(2, 25), m));
        }
        return x;
    }

    private static string Role(ExpeditionKind kind) => kind switch
    {
        ExpeditionKind.Mission     => "A missionary",
        ExpeditionKind.Inquisition => "A grey priest",
        ExpeditionKind.Garrison    => "A soldier",
        ExpeditionKind.Settlement  => "A settler",
        ExpeditionKind.Trade       => "A factor",
        _                          => "A sailor",
    };

    /// <summary>Where the ships put in: the province's seat for an arm of the empire, else a port, else a coast, else anywhere.</summary>
    private static int LandingRegion(HistorySimulation sim, ExpeditionKind kind)
    {
        var h = sim.History;
        if (kind is ExpeditionKind.Garrison or ExpeditionKind.Inquisition && h.Province is { CapitalRegion: >= 0 } p)
            return p.CapitalRegion;
        var ports = h.Places.Where(pl => pl.Kind == PlaceKind.Port && !pl.IsRuinedAt(sim.Now) && pl.Region >= 0)
                            .Select(pl => pl.Region).Distinct().ToList();
        if (ports.Count > 0 && sim.Chance(0.7)) return sim.Pick(ports);
        var coasts = sim.Regions.Where(r => r.Coastal).Select(r => r.Id).ToList();
        if (coasts.Count > 0) return sim.Pick(coasts);
        return sim.Regions.Count > 0 ? sim.Pick(sim.Regions.Select(r => r.Id).ToList()) : -1;
    }

    /// <summary>
    /// What a ship of this kind carries: up to three of the empire's books already written, those that
    /// suit its errand four times as likely (scripture with missionaries, relations with explorers).
    /// </summary>
    private static List<Book> DrawCargo(HistorySimulation sim, ExpeditionKind kind)
    {
        var library = sim.Empire.Books.Where(b => b.Written.IsKnown && b.Written.Round < sim.Now).ToList();
        var cargo = new List<Book>();
        if (library.Count == 0) return cargo;
        int n = kind is ExpeditionKind.Mission or ExpeditionKind.Inquisition ? sim.Rng.Next(1, 4) : sim.Rng.Next(0, 3);
        var weighted = new List<Book>();
        foreach (var b in library)
            for (int i = Suits(kind, b.Kind) ? 4 : 1; i > 0; i--) weighted.Add(b);
        while (cargo.Count < n && weighted.Count > 0)
        {
            var b = sim.Pick(weighted);
            cargo.Add(b);
            weighted.RemoveAll(w => w == b);
        }
        return cargo.OrderBy(b => b.Written.Round).ToList();
    }

    private static bool Suits(ExpeditionKind x, BookKind k) => x switch
    {
        ExpeditionKind.Mission or ExpeditionKind.Inquisition => k is Scripture or Treatise or Song,
        ExpeditionKind.Contact or ExpeditionKind.Exploration => k is Relation or Register,
        ExpeditionKind.Trade                                  => k is Romance or Song or Relation,
        _                                                     => k is Chronicle or Romance or Treatise,
    };
}
