using System.Linq;
using Cathedral.Game.History;
using Cathedral.Game.Narrative.ModiMentis;

namespace Cathedral.Game;

/// <summary>
/// Debug-only names for the minds of history, for <c>--grant-mm</c> and <c>--npc-opinion</c>: an
/// opinion's own id holds a position in the world's event list, which moves with any change to the
/// history's content, so a script says what it means instead.
///
/// <list type="bullet">
///   <item><c>history-here</c>: an opinion the books of the avatar's region tell, one whose event is
///   related to another they tell too;</item>
///   <item><c>history-related</c>: that other one;</item>
///   <item><c>history-unrelated</c>: one that touches neither;</item>
///   <item><c>history-image</c>: the iconography of the event of <c>history-here</c>.</item>
/// </list>
/// Every other name is returned as it is.
/// </summary>
public static class HistoryStaging
{
    public static string Resolve(string name)
    {
        if (!name.StartsWith("history-", System.StringComparison.Ordinal)
            || WorldSites.History is not { } world) return name;
        var known = Opinions.InRegion(world, WorldSites.RegionAt(Cathedral.Game.Narrative.WorldPeoples.AvatarVertex));
        var pair = (from a in known
                    from b in known
                    where a.Event != b.Event && HistoryGraph.AreRelated(a.Event, b.Event)
                    select (Here: a, Related: b)).FirstOrDefault();
        if (pair.Here == null) return name;
        var found = name switch
        {
            "history-here"      => HistoricalModusMentis.IdOf(pair.Here.Key, pair.Here.Stance),
            "history-related"   => HistoricalModusMentis.IdOf(pair.Related.Key, pair.Related.Stance),
            "history-image"     => IconographyModusMentis.Prefix + pair.Here.Key,
            "history-unrelated" => known.FirstOrDefault(o => !HistoryGraph.AreRelated(o.Event, pair.Here.Event)
                                                             && !HistoryGraph.AreRelated(o.Event, pair.Related.Event)) is { } far
                                   ? HistoricalModusMentis.IdOf(far.Key, far.Stance) : name,
            _ => name,
        };
        System.Console.WriteLine($"[debug] {name} is {found}");
        return found;
    }
}
