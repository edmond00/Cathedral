using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.History;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.ModiMentis;

namespace Cathedral.Game.Npc.Generation;

/// <summary>
/// What a person of a place holds of its history: one to four opinions (<see cref="HistoricalModusMentis"/>)
/// out of those the books of their region tell (<see cref="Opinions.InRegion"/>, at the region the party
/// stands in, where the scene is built). Nothing a person says can come from anywhere else, so what is
/// known in a region and what is thought of it there are both the books'.
///
/// <para><b>How many</b> goes by walk of life: priests and nobles three or four, burghers and soldiers
/// two or three, everybody else one or two. <b>Which events</b> leans the same way
/// (<see cref="Leaning"/>): a soldier remembers battles, a priest what became of the faith, a noble
/// crowns and weddings. <b>How they take each</b> is drawn evenly among the ways the region's books
/// take it, so two neighbours may disagree. A person holds one opinion of an event, never two.</para>
///
/// <para>Drawn on a generator of its own, so no other draw of the person moves; nothing with no world
/// published, or in a region no book reached.</para>
/// </summary>
public static class NpcHistory
{
    /// <summary>The fewest and the most opinions a walk of life holds.</summary>
    public static (int Least, int Most) Count(SocialCategory? social) => social switch
    {
        SocialCategory.Religious or SocialCategory.Aristocrat => (3, 4),
        SocialCategory.Bourgeois or SocialCategory.Military   => (2, 3),
        _                                                     => (1, 2),
    };

    /// <summary>How likely a walk of life is to have kept an event of this kind, against the 1 of any other.</summary>
    public static double Leaning(SocialCategory? social, EventKind kind) => social switch
    {
        SocialCategory.Military => kind switch
        {
            EventKind.Battle => 6, EventKind.WarStarted or EventKind.WarEnded => 5,
            EventKind.Territory or EventKind.PlaceRuined or EventKind.RealmSplit => 2, _ => 1,
        },
        SocialCategory.Religious => kind switch
        {
            EventKind.ReligionFounded or EventKind.Conversion or EventKind.Proscription or EventKind.FaithPresence => 6,
            EventKind.Death or EventKind.Birth or EventKind.Chronicle => 2, _ => 1,
        },
        SocialCategory.Aristocrat => kind switch
        {
            EventKind.Accession or EventKind.Marriage or EventKind.RealmFounded or EventKind.RealmDissolved or EventKind.RealmSplit => 5,
            EventKind.Birth or EventKind.Death or EventKind.Territory or EventKind.Imperial => 3, _ => 1,
        },
        SocialCategory.Bourgeois or SocialCategory.Urban => kind switch
        {
            EventKind.PlaceFounded or EventKind.Organisation => 5,
            EventKind.Expedition or EventKind.Imperial or EventKind.WarEnded => 3, _ => 1,
        },
        SocialCategory.Outlaw => kind switch
        {
            EventKind.Organisation or EventKind.RealmSplit or EventKind.Proscription => 4, _ => 1,
        },
        // The fields and the road remember what was done to them.
        _ => kind switch
        {
            EventKind.PlaceRuined or EventKind.Territory or EventKind.PlaceFounded => 4,
            EventKind.WarStarted or EventKind.Death or EventKind.Chronicle => 2, _ => 1,
        },
    };

    /// <summary>The opinions a person of this walk of life would hold in a region, drawn by <paramref name="rng"/>.</summary>
    public static List<HistoricOpinion> Draw(WorldHistory world, int region, SocialCategory? social, Random rng)
    {
        var events = Opinions.InRegion(world, region).GroupBy(o => o.Key).Select(g => g.ToList()).ToList();
        var (least, most) = Count(social);
        int count = Math.Min(rng.Next(least, most + 1), events.Count);
        var drawn = new List<HistoricOpinion>();
        while (drawn.Count < count)
        {
            double at = rng.NextDouble() * events.Sum(e => Leaning(social, e[0].Kind));
            int i = 0;
            while (i < events.Count - 1 && (at -= Leaning(social, events[i][0].Kind)) >= 0) i++;
            var ways = events[i];
            events.RemoveAt(i);
            drawn.Add(ways[rng.Next(ways.Count)]);
        }
        return drawn;
    }

    /// <summary>Gives <paramref name="body"/> what it holds of the history of the country the party stands in.</summary>
    public static void Grant(NamedNpcArchetype archetype, PartyMember body, string stableId)
    {
        var world = WorldSites.History;
        int region = WorldSites.RegionAt(WorldPeoples.AvatarVertex);
        if (world == null || region < 0) return;
        var rng = GameRng.For($"npc_history_{stableId}");
        var held = Draw(world, region, archetype.Social, rng).ToList();
        if (Config.Debug.NpcOpinions is { Count: > 0 } staged) held = Staged(staged, world);   // --npc-opinion
        foreach (var opinion in held)
        {
            ModusMentis mind = HistoricalModusMentis.Of(opinion);
            if (!ModusMentisAnatomy.IsLearnableBy(mind, body) || mind.HeldIn(body) != null) continue;
            mind.Level = NpcSkillGrant.RollLevel(body, mind, rng);
            body.AcquireModusMentis(mind);
        }
    }

    /// <summary>What <c>--npc-opinion</c> names, each on the world being played; one that names nothing there is a miss.</summary>
    private static List<HistoricOpinion> Staged(IReadOnlyList<string> ids, WorldHistory world)
    {
        var list = new List<HistoricOpinion>();
        foreach (var id in ids)
        {
            if (HistoryModusMentis.Known(HistoryStaging.Resolve(id)) is HistoricalModusMentis { Event: { } e } mind)
                list.Add(new HistoricOpinion(e, mind.SubjectKey, mind.EventKind, mind.Stance, null!, null));
            else DebugFlagAudit.Miss("--npc-opinion", id, "the events of this world's history");
        }
        return list;
    }
}
