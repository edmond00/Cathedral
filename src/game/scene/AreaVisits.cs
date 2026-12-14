using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.Narrative;
using Cathedral.Game.Scene.Building;

namespace Cathedral.Game.Scene;

/// <summary>
/// What the party knows of a location's layout: the areas it has stood in and the ways it has gone
/// by. Written to <see cref="Scene.VisitedAreas"/> and <see cref="Scene.TakenLinks"/>, which are the
/// stores of the protagonist's <c>MentalMap</c> of the location, so it outlives the visit for as long
/// as the place is remembered. The ways an observation took in from where the party stood
/// (<see cref="See"/>) are kept beside them. <b>An area is visited or unknown</b>: the location map
/// draws the visited in full — named, with its picture, walked to for nothing by known ways — and
/// every other area as unknown. There used to be a third state, an area "seen" (named, dimmed, no
/// picture, no free walk) from a way looked at or a path followed past it; it decided nothing and
/// read on the map as an area that had been visited.
///
/// <para><b>Keys, not instances.</b> A scene is rebuilt on every arrival, so an area is recorded by
/// its <see cref="Element.StableKey"/>, a connector by its own, and a way between neighbours — which
/// has no element of its own — by the two areas' keys in a fixed order (<see cref="LinkKey"/>).</para>
///
/// <para><b>A move far away is walked, not jumped, and records only where it ends.</b> Following
/// somebody, being led to a trader's premises or presented to a reeve, tracking a quarry: each of
/// these lands the party some areas away, and in the world it walked there. <see cref="Route"/> finds
/// the walk — the shortest way over neighbours, stairs and doors open from this side — and the map
/// shows it; a private room is walked through like any other (a temple's chapel may lie past a
/// private corridor), and only a locked door stops it. When there is no such walk (a roof, a far
/// bank, a house locked from outside) the move is a jump. Either way the area reached is visited and
/// nothing on the way is: its areas were gone through behind somebody, never stood in, and its ways
/// are not known ways. Every area and way on such a walk used to be recorded, so the walk back, a
/// LEAVE among them, went for nothing through rooms the party had never stood in, whose scene had
/// never been told. A path is a named way past the areas between its ends: following one makes the
/// path itself the known way, and the areas it ran past and the plain ways beside it stay unknown.
/// A landscape's voyage records the view taken.</para>
///
/// <para>Recording only: none of this decides whether a move may happen. The verbs do that.</para>
/// </summary>
public static class AreaVisits
{
    /// <summary>The key of the way between two neighbouring areas, the same whichever end is named first.</summary>
    public static string LinkKey(Area a, Area b)
    {
        string first = a.StableKey, second = b.StableKey;
        if (string.CompareOrdinal(first, second) > 0) (first, second) = (second, first);
        return $"edge|{first}|{second}";
    }

    /// <summary>The party stands in <paramref name="area"/>.</summary>
    public static void Arrive(Scene scene, Area area) => scene.VisitedAreas.Add(area.StableKey);

    /// <summary>
    /// An observation made from <paramref name="here"/> took in <paramref name="observed"/>. The way
    /// to a neighbouring area looked at is a way seen; so is a door, a stair, a path, a climb or a view
    /// looked at. Anything else teaches the map nothing. A way seen is known as a way — it wears the
    /// letter of what it is and is drawn a shade brighter — but the area at its far end is not: that
    /// is known once it is stood in.
    /// </summary>
    public static void See(Scene scene, Area here, NarrativeAnchor observed)
    {
        switch (observed)
        {
            case SyntheticAreaObservationObject { Area: var area } when area.Id != here.Id:
                if (IsNeighbour(scene, here, area) && scene.SeenLinks.Add(LinkKey(here, area)))
                    Console.WriteLine($"AreaVisits: the way to {area.DisplayName} seen from {here.DisplayName}");
                break;

            case SyntheticObservationObject { PointOfInterest: ConnectorPointOfInterest connector }:
                See(scene, connector);
                break;
        }
    }

    /// <summary>A way seen.</summary>
    public static void See(Scene scene, ConnectorPointOfInterest connector) => scene.SeenLinks.Add(connector.StableKey);

    // ── Going back ───────────────────────────────────────────────────────────

    /// <summary>
    /// Whether <paramref name="way"/>, seen from <paramref name="here"/>, is a way the party knows and
    /// may go back by: the plain way to a neighbour, or a connector, already gone by, to an area
    /// already stood in. Never a view (one way, and not back), a door locked against the comer at
    /// <paramref name="when"/>, or a step from public ground into private — private ground is gone
    /// back to only from within it.
    /// </summary>
    public static bool IsWayBack(Scene scene, Area here, Element way, TimePeriod when)
        => BackStep(scene, here, way, when) != null;

    /// <summary>
    /// Whether <paramref name="way"/> is a way already known from here, walkable back or not: what an
    /// observation of it remarks on. Known is <b>gone by</b>, for a neighbour as for a door: an area
    /// stood in is not thereby joined to every area beside it — the party may have come to both by
    /// other ways, and the plain way between them is then as new as any.
    /// </summary>
    public static bool IsKnownWay(Scene scene, Area here, Element way) => way switch
    {
        Area area => area.Id != here.Id && IsNeighbour(scene, here, area) && scene.TakenLinks.Contains(LinkKey(here, area)),
        ConnectorPointOfInterest c => c is not LandscapePointOfInterest && c.Touches(here) && scene.TakenLinks.Contains(c.StableKey),
        _ => false,
    };

    /// <summary>
    /// Whether <paramref name="way"/>, seen from <paramref name="here"/>, is a way the party has never
    /// gone by that leads somewhere it has already stood: a door, a stair, a path, a climb, a
    /// crossing or the plain way to a neighbour, found to come out on known ground. What such a way
    /// teaches is how places join up (<see cref="Verbs.Verb.ResolveLesson"/>).
    /// </summary>
    public static bool IsNewWayBack(Scene scene, Area here, Element? way) => way switch
    {
        Area area => area.Id != here.Id && IsNeighbour(scene, here, area)
                     && !scene.TakenLinks.Contains(LinkKey(here, area))
                     && scene.VisitedAreas.Contains(area.StableKey),
        ConnectorPointOfInterest c and not LandscapePointOfInterest
            => c.AreaA.Id != c.AreaB.Id && c.Touches(here)
               && !scene.TakenLinks.Contains(c.StableKey)
               && scene.VisitedAreas.Contains(c.Other(here).StableKey),
        _ => false,
    };

    private static (Area To, string Key)? BackStep(Scene scene, Area here, Element way, TimePeriod when)
    {
        if (!IsKnownWay(scene, here, way)) return null;
        switch (way)
        {
            case Area area:
                return Allowed(here, area) ? (area, LinkKey(here, area)) : null;
            case ConnectorPointOfInterest c when c.AreaA.Id != c.AreaB.Id:
                if (c is DoorPointOfInterest door && here.Id != door.BackArea.Id
                    && door.EffectiveState(when) == DoorState.Locked) return null;
                var to = c.Other(here);
                return Allowed(here, to) ? (to, c.StableKey) : null;
        }
        return null;

        // A walk for nothing goes only where the party has stood: a way gone by leads to such an
        // area anyway, and this keeps it so whatever recorded the way.
        bool Allowed(Area from, Area to) => (from.IsPrivate || !to.IsPrivate) && scene.VisitedAreas.Contains(to.StableKey);
    }

    /// <summary>
    /// Every area the party may go back to from <paramref name="from"/> at <paramref name="when"/>, each
    /// with the way there as <see cref="Move"/> returns one: only ways back (<see cref="IsWayBack"/>),
    /// breadth first, so each is the fewest steps. <paramref name="from"/> itself is not among them.
    /// </summary>
    public static Dictionary<Area, List<(Area To, string? Link)>> BackReach(Scene scene, Area from, TimePeriod when)
    {
        var routes = new Dictionary<Area, List<(Area To, string? Link)>> { [from] = new() };
        var queue = new Queue<Area>();
        queue.Enqueue(from);
        while (queue.Count > 0)
        {
            var area = queue.Dequeue();
            var ways = new List<Element>();
            if (scene.AreaGraph.TryGetValue(area.Id, out var outs))
                foreach (var id in outs)
                    if (scene.GetArea(id) is { } next) ways.Add(next);
            foreach (var (fromId, tos) in scene.AreaGraph)
                if (tos.Contains(area.Id) && scene.GetArea(fromId) is { } prior) ways.Add(prior);
            ways.AddRange(area.PointsOfInterest.OfType<ConnectorPointOfInterest>());

            foreach (var way in ways)
                if (BackStep(scene, area, way, when) is { } step && !routes.ContainsKey(step.To))
                {
                    routes[step.To] = new List<(Area, string?)>(routes[area]) { (step.To, step.Key) };
                    queue.Enqueue(step.To);
                }
        }
        routes.Remove(from);
        return routes;
    }

    /// <summary>
    /// The fewest steps from <paramref name="from"/> to <paramref name="to"/> through areas the party
    /// has stood in, by any way between two of them that is open at <paramref name="when"/>, gone by
    /// or not: how somebody finds their way back across ground they know when no single known way
    /// joins it up. Null when the ground stood in does not join the two.
    /// </summary>
    public static List<(Area To, string? Link)>? VisitedRoute(Scene scene, Area from, Area to, TimePeriod when)
    {
        if (from.Id == to.Id) return new();
        bool Visited(Area a) => a.Id == from.Id || scene.VisitedAreas.Contains(a.StableKey);
        if (!Visited(to)) return null;
        var routes = new Dictionary<Area, List<(Area To, string? Link)>> { [from] = new() };
        var queue = new Queue<Area>();
        queue.Enqueue(from);
        while (queue.Count > 0)
        {
            var area = queue.Dequeue();
            var steps = new List<(Area To, string Key)>();
            if (scene.AreaGraph.TryGetValue(area.Id, out var outs))
                foreach (var id in outs)
                    if (scene.GetArea(id) is { } next) steps.Add((next, LinkKey(area, next)));
            foreach (var (fromId, tos) in scene.AreaGraph)
                if (tos.Contains(area.Id) && scene.GetArea(fromId) is { } prior) steps.Add((prior, LinkKey(area, prior)));
            foreach (var c in area.PointsOfInterest.OfType<ConnectorPointOfInterest>())
            {
                if (c is LandscapePointOfInterest || c is PathPointOfInterest || c.AreaA.Id == c.AreaB.Id || !c.Touches(area)) continue;
                if (c is DoorPointOfInterest door && area.Id != door.BackArea.Id && door.EffectiveState(when) == DoorState.Locked) continue;
                steps.Add((c.Other(area), c.StableKey));
            }
            foreach (var (next, key) in steps)
            {
                if (routes.ContainsKey(next) || !Visited(next) || (!area.IsPrivate && next.IsPrivate)) continue;
                routes[next] = new List<(Area, string?)>(routes[area]) { (next, key) };
                if (next.Id == to.Id) return routes[next];
                queue.Enqueue(next);
            }
        }
        return null;
    }

    /// <summary>
    /// The party went back from <paramref name="from"/> to <paramref name="to"/> by ways it knew:
    /// the way taken, as <see cref="Move"/> returns one, and nothing new to record but the two ends.
    /// </summary>
    public static IReadOnlyList<(Area To, string? Link)> MoveBack(Scene scene, Area from, Area to, TimePeriod when)
    {
        Arrive(scene, from);
        Arrive(scene, to);
        if (BackReach(scene, from, when).TryGetValue(to, out var route))
        {
            foreach (var (_, link) in route) if (link != null) scene.TakenLinks.Add(link);
            return route;
        }
        return new[] { (to, (string?)null) };
    }

    /// <summary>
    /// The party went from <paramref name="from"/> to <paramref name="to"/>, by acting on
    /// <paramref name="by"/> (a connector, or the area moved into, or a person followed; null for a
    /// walk nobody acted on).
    /// </summary>
    /// <returns>
    /// The way gone, as the area reached and the key of the way taken at each step, for the walk to be
    /// shown on the map: a path or a view is one step along itself, a walk is its steps, and a move
    /// with no walk at all is one step with no way (<c>null</c>).
    /// </returns>
    public static IReadOnlyList<(Area To, string? Link)> Move(Scene scene, Area from, Area to, Element? by, TimePeriod when)
    {
        Arrive(scene, from);
        Arrive(scene, to);

        switch (by)
        {
            case PathPointOfInterest path:
                // The areas a path runs past were gone by, not stood in, and stay unknown; so do the
                // plain ways beside it. The way known afterwards is the path itself.
                scene.TakenLinks.Add(path.StableKey);
                return new[] { (to, (string?)path.StableKey) };

            case LandscapePointOfInterest view:
                scene.TakenLinks.Add(view.StableKey);
                return new[] { (to, (string?)view.StableKey) };

            case ConnectorPointOfInterest connector when connector.Touches(from) && connector.Touches(to):
                scene.TakenLinks.Add(connector.StableKey);
                return new[] { (to, (string?)connector.StableKey) };
        }

        if (IsNeighbour(scene, from, to))
        {
            scene.TakenLinks.Add(LinkKey(from, to));
            return new[] { (to, (string?)LinkKey(from, to)) };
        }
        // A walk behind somebody: shown, and nothing on it recorded but where it ends.
        return Route(scene, from, to, when)?.Select(s => (s.Area, (string?)s.Link)).ToList()
               ?? new List<(Area, string?)> { (to, null) };
    }

    private static bool IsNeighbour(Scene scene, Area a, Area b)
        => (scene.AreaGraph.TryGetValue(a.Id, out var outA) && outA.Contains(b.Id))
        || (scene.AreaGraph.TryGetValue(b.Id, out var outB) && outB.Contains(a.Id));

    /// <summary>
    /// The shortest walk from <paramref name="from"/> to <paramref name="to"/> over ways anybody may
    /// take at <paramref name="when"/>, as (area reached, key of the way taken) per step; empty when
    /// the two are one area, null when there is no such walk. Breadth first, ways tried in the
    /// scene's own order, so the same scene always gives the same walk.
    /// </summary>
    public static List<(Area Area, string Link)>? Route(Scene scene, Area from, Area to, TimePeriod when)
    {
        if (from.Id == to.Id) return new();

        var cameBy = new Dictionary<Area, (Area From, string Link)>();
        var queue = new Queue<Area>();
        queue.Enqueue(from);
        cameBy[from] = (from, "");

        while (queue.Count > 0)
        {
            var here = queue.Dequeue();
            foreach (var (next, link) in Ways(scene, here, when))
            {
                if (cameBy.ContainsKey(next)) continue;
                cameBy[next] = (here, link);
                if (next.Id == to.Id) return Unwind(next);
                queue.Enqueue(next);
            }
        }
        return null;

        List<(Area, string)> Unwind(Area end)
        {
            var steps = new List<(Area, string)>();
            for (var a = end; a.Id != from.Id; a = cameBy[a].From)
                steps.Add((a, cameBy[a].Link));
            steps.Reverse();
            return steps;
        }
    }

    /// <summary>The ways out of an area that need no roll, no key and no climb.</summary>
    private static IEnumerable<(Area To, string Link)> Ways(Scene scene, Area area, TimePeriod when)
    {
        if (scene.AreaGraph.TryGetValue(area.Id, out var outs))
            foreach (var id in outs)
                if (scene.GetArea(id) is { } next)
                    yield return (next, LinkKey(area, next));

        foreach (var connector in area.PointsOfInterest.OfType<ConnectorPointOfInterest>())
        {
            switch (connector)
            {
                case StairPointOfInterest:
                    yield return (connector.Other(area), connector.StableKey);
                    break;
                // A door always opens from behind; from the front only when it is not locked.
                case DoorPointOfInterest door
                    when area.Id == door.BackArea.Id || door.EffectiveState(when) == DoorState.Unlocked:
                    yield return (door.Other(area), door.StableKey);
                    break;
            }
        }
    }

    /// <summary>
    /// Every way between two areas of the scene: the neighbours of the area graph (once per pair)
    /// and every connector (once), with the key each is recorded under. For listing what was taken.
    /// </summary>
    public static IEnumerable<(Area A, Area B, string Key, ConnectorPointOfInterest? Connector)> AllLinks(Scene scene)
    {
        var seen = new HashSet<string>();
        foreach (var (fromId, tos) in scene.AreaGraph)
            foreach (var toId in tos)
                if (scene.GetArea(fromId) is { } a && scene.GetArea(toId) is { } b && a.Id != b.Id
                    && seen.Add(LinkKey(a, b)))
                    yield return (a, b, LinkKey(a, b), null);

        foreach (var c in scene.AllAreas.SelectMany(a => a.PointsOfInterest).OfType<ConnectorPointOfInterest>())
            if (seen.Add(c.StableKey))
                yield return (c.AreaA, c.AreaB, c.StableKey, c);
    }
}
