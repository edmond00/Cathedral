using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Cathedral.Game.History;

/// <summary>
/// A subject art may show somewhere: an event or an entity, how the book that made it known there
/// takes it (<see cref="Stance"/>) and what that book says instead of the truth, if anything
/// (<see cref="Distortion"/>, an event's only).
/// </summary>
public sealed record KnownSubject(object Subject, string Key, SubjectKind Kind, string Title, Stance Stance,
                                  Distortion? Distortion, HistoricEvent? Through, Book Book);

/// <summary>
/// What the art of a region can show: everything its books tell (<see cref="HistoryKnowledge"/>, at
/// the region, depth 2), the events and the people, realms, faiths, places and wars they involve.
/// A region no book reached shows nothing, and has no art.
///
/// <para>Each event is taken as the nearest book that tells it takes it: its stance, and its
/// distortion if it has one. An entity is taken with the stance of the first event that names it
/// first; one named only further down an event is shown plainly. Cached per world and region, in a
/// fixed order (events by date, entities as first met), so a scene drawing from it draws the same
/// subjects on every visit.</para>
/// </summary>
public static class ArtKnowledge
{
    private static readonly ConditionalWeakTable<WorldHistory, Dictionary<int, List<KnownSubject>>> _cache = new();
    private static readonly object Gate = new();

    public static IReadOnlyList<KnownSubject> InRegion(WorldHistory world, int region)
    {
        lock (Gate)
        {
            var byRegion = _cache.GetOrCreateValue(world);
            if (byRegion.TryGetValue(region, out var cached)) return cached;
            var list = region < 0 ? new List<KnownSubject>() : Build(world, region);
            byRegion[region] = list;
            return list;
        }
    }

    private static List<KnownSubject> Build(WorldHistory world, int region)
    {
        var events = new List<KnownSubject>();
        var entities = new List<KnownSubject>();
        var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
        foreach (var known in HistoryKnowledge.Query(world, KnowledgeWhere.InRegion(region)))
        {
            var e = known.Event;
            var p = known.Provenance.OrderBy(x => x.Depth).First();
            var told = known.Provenance.Where(x => x.Reference.Distortion != null).OrderBy(x => x.Depth).FirstOrDefault() ?? p;
            if (Iconography.KeyOf(e, world) is { } key && seen.Add(e))
                events.Add(new KnownSubject(e, key, Iconography.KindOf(e), Iconography.TitleOf(e),
                                            told.Reference.Stance, told.Reference.Distortion, e, told.Teller));
            int i = 0;
            foreach (var info in e.Involved)
            {
                bool first = i++ == 0;
                if (!Iconography.IsSubject(info) || Iconography.KeyOf(info, world) is not { } ik || !seen.Add(info)) continue;
                entities.Add(new KnownSubject(info, ik, Iconography.KindOf(info), Iconography.TitleOf(info),
                                              first ? p.Reference.Stance : Stance.Neutral, null, e, p.Teller));
            }
        }
        return events.Concat(entities).ToList();
    }
}
