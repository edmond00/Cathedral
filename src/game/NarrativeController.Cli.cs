using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Rules.Choice;
using Cathedral.Game.Narrative.Tree;
using Cathedral.Game.Narrative.Routines;
using Cathedral.Game.Npc;
using Cathedral.Game.Scene.Building;
using Cathedral.Game.Scene;

namespace Cathedral.Game;

// The script driver's seams (--cli, --record). They exist so an automated run can act on named
// things instead of cells: a symbol is found by what it stands for and clicked through the same
// routine the pointer uses.
public partial class NarrativeController
{
    /// <summary>What a --cli <c>state</c> reports of the narration.</summary>
    public (bool Busy, string Loading, bool DiceActive, bool DiceRolling, bool Result, int Noetic, int MaxNoetic,
            string? Error, int Observed, int Unobserved) CliSnapshot() => (
        _loading != null || (_previewSession.IsActive && !_previewSession.Snapshot().Ready),
        _loading ?? "",
        _dice.IsVisible,
        _dice.IsVisible && _dice.IsRolling,
        _result != null,
        Mind.Noetic,
        _active.MaxNoeticPoints,
        _error,
        Mind.ElementNodes.Count(),
        Unobserved(_pov.Where).Count());

    // ── Symbols by name ──────────────────────────────────────────────────────

    /// <summary>
    /// Every symbol of the frame last drawn, as a script names it, with whether a click would act.
    /// One line a handle, as it is typed: <c>click observe person in "Alehouse"</c>,
    /// <c>click think "the reeve"</c>, <c>click act 0 "I will greet him"</c>; an observed element is listed
    /// beside them, for what it offers.
    /// </summary>
    public IReadOnlyList<string> CliSymbols()
    {
        SettleSpent();
        var lines = new List<string>();
        if (_overlay.Frame is not { } frame) return lines;
        string On(MapSymbol s) => IsEnabled(s) ? "" : " (disabled)";

        // The mind on a symbol is named after everything a script asserts on (the handle, then
        // "(disabled)"), so a line reads the same up to there whichever mind the fit pairs.
        static string By(ModusMentis? mind) => mind == null ? " by nobody" : $" by {mind.ModusMentisId}";
        foreach (var card in frame.Cards)
        {
            foreach (var group in card.Tray.Where(t => !t.Known && !t.Spent).GroupBy(t => t.Kind))
                lines.Add($"click observe {ElementKinds.Word(group.Key)} in \"{card.Area.DisplayName}\" x{group.Count()}"
                        + $"{(group.Any(IsEnabled) ? "" : " (disabled)")} by {string.Join(",", group.Select(t => t.Mind?.ModusMentisId ?? "nobody").Distinct())}");
            foreach (var known in card.Tray.Where(t => t.Known && !t.Spent))
                lines.Add($"click observe \"{HandleOf(known.Anchor)}\" in \"{card.Area.DisplayName}\"{On(known)}{By(known.Mind)}");
            // What a mind turned from stays on the card, greyed, for the visit.
            foreach (var spent in card.Tray.Where(t => t.Spent))
                lines.Add($"refused observe {(spent.Known ? $"\"{HandleOf(spent.Anchor)}\"" : ElementKinds.Word(spent.Kind))} in \"{card.Area.DisplayName}\" (disabled){By(spent.Mind)}");
            foreach (var token in card.Tokens)
                lines.Add($"click member \"{token.DisplayName}\" in \"{card.Area.DisplayName}\"{(ReferenceEquals(token, _active) ? " (played)" : "")}");
        }
        // The ways on their lines, each named from the end it would be looked at from.
        foreach (var (key, side) in _frameWays)
            lines.Add($"click observe \"{HandleOf(side.Anchor)}\" in \"{side.From.DisplayName}\" (way){On(new WaySymbol(key))}"
                    + By(RefusedLook(side.From, side.Anchor) ?? LookOf(side.From, side.Anchor)?.Mind));
        // The root of each area's tree: a click folds the whole of it away, or brings it back.
        if (AreaRoots)
            foreach (var card in frame.Cards.Where(c => c.Roots.Count + c.Strays.Count > 0))
                lines.Add($"click root \"{card.Area.DisplayName}\"{(Mind.FoldedAreas.Contains(card.Area.Id) ? " (folded)" : "")}");
        // What a tree folded away holds and offers is not drawn, and is not listed.
        foreach (var element in Mind.ElementNodes.Where(n => Locate(n) != null && !FoldedAway(n)))
        {
            lines.Add($"element \"{HandleOf(element)}\" in \"{Locate(element)!.Value.Where.DisplayName}\"");
            // What it holds is anonymous on the screen and listed by name here: a script may name one.
            var parts = ContentsOf(element);
            for (int i = 0; i < parts.Count; i++)
                lines.Add($"click observe \"{HandleOf(parts[i])}\" in \"{HandleOf(element)}\"{On(new ContentSymbol(element, i))}"
                        + By(RefusedLook(Locate(element)!.Value.Where, parts[i]) ?? LookOf(element, parts[i])?.Mind));
            foreach (var stub in StubsOf(element))
                lines.Add(stub.Kind is StubKind.Think or StubKind.Will
                    ? $"click {(stub.Kind == StubKind.Will ? "will" : "think")} \"{HandleOf(element)}\"{On(stub)}{By(stub.Mind)}"
                    : $"click speak \"{HandleOf(element)}\" to \"{stub.Listener!.DisplayName}\"{On(stub)}{By(stub.Mind)}");
        }
        // A thought leaves beside it the means that may carry it out: each is asked by a click.
        var means = CliMeans();
        for (int i = 0; i < means.Count; i++)
            lines.Add($"click means {i} {means[i].Mind.ModusMentisId} for \"{means[i].Thought.About!.Verbatim}\" on \"{HandleOf(means[i].Thought.ElementNode)}\"{On(means[i])}");
        // A waiting act is rolled by a click on it; the implements it may be done with stand
        // beside it, each a symbol of its own.
        var acts = CliActs();
        for (int i = 0; i < acts.Count; i++)
        {
            lines.Add($"click act {i} \"{acts[i].Action!.DisplayText}\" on \"{HandleOf(acts[i].ElementNode)}\"{On(new NodeSymbol(acts[i]))}");
            foreach (var tool in ToolsOf(acts[i]))
                lines.Add($"click tool {tool.Item.ItemId} on {i}{On(tool)}");
        }
        // An act that cannot be done bare-handed waits in the refusal that said so: the implements
        // carried grow from it.
        foreach (var refusal in CliAwaitingTool())
            foreach (var tool in ToolsOf(refusal))
                lines.Add($"click tool {tool.Item.ItemId} for \"{refusal.Action!.DisplayText}\" on \"{HandleOf(refusal.ElementNode)}\"{On(tool)}");
        if (SceneHere() != null) lines.Add($"click scene{On(new SceneSymbol(_pov.Where))}");
        // The hours the area is known at, at the foot of its card: a click passes the time to one.
        foreach (var card in frame.Cards.Where(c => c.Hours.Count > 0))
            foreach (var hour in card.Hours)
                lines.Add($"click hour {hour} in \"{card.Area.DisplayName}\"{(hour == Period ? " (now)" : On(new PeriodSymbol(card.Area, hour)))}");
        // The routines of the place, each on the card of its area: a click plays it from wherever the member stands.
        foreach (var card in frame.Cards)
            foreach (var routine in card.Routines)
                lines.Add($"click routine {routine.Category.CliId()} \"{routine.Name}\" in \"{card.Area.DisplayName}\"{On(new RoutineSymbol(routine))}");
        if (Exploring) lines.Add($"click exit  ({ExitLabel})");
        return lines;
    }

    /// <summary>The refusals on the played member's trees that hold an act waiting for an implement, in the order they were made.</summary>
    private List<ThoughtNode> CliAwaitingTool()
        => Mind.AllNodes.Where(n => n.IsAwaitingTool && LocateAct(n) != null && !FoldedAway(n)).ToList();

    /// <summary>The acts waiting on the played member's trees, in the order they were proposed.</summary>
    private List<ThoughtNode> CliActs() => Mind.WaitingActs.Where(a => LocateAct(a) != null && !FoldedAway(a)).ToList();

    /// <summary>The means still to be asked on the played member's trees, the latest thought first.</summary>
    private List<MeansSymbol> CliMeans()
        => Mind.AllNodes.Where(n => n.Kind == ThoughtNodeKind.Thought && n.About != null && !FoldedAway(n))
               .Reverse().SelectMany(MeansOf).ToList();

    /// <summary>
    /// Whether <paramref name="name"/> names something that answers to <paramref name="names"/>: the
    /// whole name first, then a whole word of one, then any part — the order <c>--observe-only</c>
    /// matches in, and for the same reason ("pig" is the pig, not the Pigsty Track).
    /// </summary>
    private static int MatchRank(IEnumerable<string> names, string name)
    {
        var all = names.ToList();
        if (all.Any(n => n.Equals(name, StringComparison.OrdinalIgnoreCase))) return 0;
        if (all.Any(n => Regex.IsMatch(n, $@"\b{Regex.Escape(name)}\b", RegexOptions.IgnoreCase))) return 1;
        return all.Any(n => n.Contains(name, StringComparison.OrdinalIgnoreCase)) ? 2 : int.MaxValue;
    }

    /// <summary>
    /// What a script calls an element: its title as the scene has it ("Test Chest", "the way to
    /// Test Yard"), a person as the map names them. Not the label's wording, which names a thing as
    /// a sentence does — a handle is typed, and stays what it was when the label is reworded.
    /// </summary>
    private static string HandleOf(NarrativeAnchor anchor) => anchor switch
    {
        SyntheticNpcObservationObject npc => NpcLabelResolver.ShortLabel(npc.SceneNpc.Entity),
        SyntheticObservationObject { PointOfInterest: SleepingNpcPointOfInterest asleep } => asleep.Label(),
        SyntheticAreaObservationObject area => $"the way to {area.Area.DisplayName}",
        ObservationObject obs => obs.NeutralName,
        _ => anchor.DisplayName,
    };

    private string HandleOf(ThoughtNode element) => element.Element switch
    {
        SceneNpc npc => NpcLabelResolver.ShortLabel(npc.Entity),
        SleepingNpcPointOfInterest asleep => asleep.Label(),
        // A way is named from the end it is now seen from.
        Area or ConnectorPointOfInterest when Locate(element) is { } at => HandleOf(at.Anchor),
        Area area    => $"the way to {area.DisplayName}",
        ItemElement item => item.Item.DisplayName,
        { } other    => other.DisplayName,
        null         => "",
    };

    private IEnumerable<string> NamesOf(NarrativeAnchor anchor)
        => ObservationController.TargetableNames(anchor).Append(HandleOf(anchor)).Append(NameOf(anchor));

    private IEnumerable<string> NamesOf(ThoughtNode element)
        => Locate(element) is { } at ? NamesOf(at.Anchor).Append(HandleOf(element)).Append(NameOf(element))
                                     : new[] { HandleOf(element), NameOf(element) };

    private static T? Best<T>(IEnumerable<T> candidates, Func<T, int> rank) where T : class
        => candidates.Select(c => (c, r: rank(c))).Where(x => x.r != int.MaxValue).OrderBy(x => x.r).Select(x => x.c).FirstOrDefault();

    private Area? CliArea(string? name)
        => name == null ? null : Best(_scene.AllAreas, a => MatchRank(new[] { a.DisplayName }, name));

    /// <summary>
    /// The symbol a script names, or the reason there is none. <paramref name="what"/> is one of
    /// <c>observe</c>, <c>think</c>, <c>speak</c>, <c>act</c>, <c>member</c>; <paramref name="name"/> a
    /// kind (<c>observe person</c>), an element's name, an act's index or a word of its text, or a
    /// member's name; <paramref name="areaName"/> narrows an observation to an area, which is
    /// otherwise the one the played member stands in when it offers any.
    /// </summary>
    public (MapSymbol? Symbol, string? Error) CliFindSymbol(string what, string name, string? areaName = null,
                                                             bool playerOnly = false, string? listenerName = null, string? mindName = null)
    {
        SettleSpent();
        var frame = _overlay.Frame;
        if (frame == null) return (null, "the map has not been drawn yet");
        var area = CliArea(areaName);
        if (areaName != null && area == null) return (null, $"no area '{areaName}'");

        switch (what)
        {
            case "observe":
            {
                var trays = frame.Cards.Where(c => area == null || c.Area.Id == area.Id)
                                 .OrderBy(c => c.Area.Id == _pov.Where.Id ? 0 : 1).SelectMany(c => c.Tray).ToList();
                // The ways on their lines, those looked at from the area named — or from where the
                // played member stands — first.
                var ways = _frameWays.Where(w => area == null || w.Value.From.Id == area.Id)
                                     .OrderBy(w => w.Value.From.Id == _pov.Where.Id ? 0 : 1).ToList();
                // What a mind turned from is on its card and answers nothing: it is never what a
                // name or a kind finds while something else answers to it.
                var open = trays.Where(t => !t.Spent).ToList();
                if (ElementKinds.Parse(name) is { } kind)
                {
                    // Where the member stands (or the area named) first: every card shows what
                    // stands in it now, and a kind with no area means the one in front of them.
                    // --observe-only narrows which of that kind, as it always did.
                    var here = area ?? _pov.Where;
                    TraySymbol? Of(IEnumerable<TraySymbol> pool)
                    {
                        var unknown = pool.Where(t => t.Kind == kind && !t.Known).ToList();
                        if (unknown.Count == 0) return null;
                        var wanted = ObservationController.ObserveOnlyFilter(unknown.Select(t => t.Anchor).ToList());
                        return unknown.OrderBy(t => wanted.Contains(t.Anchor) ? 0 : 1).ThenBy(t => IsEnabled(t) ? 0 : 1).First();
                    }
                    if (Of(open.Where(t => t.Area.Id == here.Id)) is { } anonymous) return (anonymous, null);
                    // A way on a line is its own symbol: the kind names the first seen from there.
                    if (kind == ElementKind.Way && ways.Any(w => w.Value.From.Id == here.Id))
                        return (new WaySymbol(ways.First(w => w.Value.From.Id == here.Id).Key), null);
                    if (area == null && Of(open) is { } elsewhere) return (elsewhere, null);
                    if (trays.FirstOrDefault(t => t.Spent && t.Kind == kind && !t.Known && (area == null || t.Area.Id == here.Id)) is { } turned)
                        return (turned, null);
                    return (null, $"nothing unobserved of kind '{name}'" + (area != null ? $" in {area.DisplayName}" : ""));
                }
                // A thing on a card, known or not: every symbol is a thing of its own. A recording
                // takes only what a player can do, and a player cannot name what they have not
                // learned: on camera the anonymous symbol is clicked by its kind.
                // The nearer name wins between a thing on a card and a way on its line, and of two
                // as near the one a click would act on: "Test Yard" is the way to it before it is
                // the yard's own trough two areas off.
                var things = open.Where(t => t.Known || !playerOnly)
                                 .Select(t => (Symbol: t, Rank: MatchRank(NamesOf(t.Anchor), name)))
                                 .Where(t => t.Rank != int.MaxValue).OrderBy(t => t.Rank).ThenBy(t => IsEnabled(t.Symbol) ? 0 : 1).ToList();
                // A way is named as anything known is; a recording names only the ways the party
                // has seen or gone by, as a player would.
                var named = ways.Where(w => !playerOnly || ElementMemory.IsKnown(_scene, w.Value.From, w.Value.Anchor, _active))
                                .Select(w => (w.Key, Rank: MatchRank(NamesOf(w.Value.Anchor), name)))
                                .Where(w => w.Rank != int.MaxValue).OrderBy(w => w.Rank).ToList();
                if (things.Count > 0 && (named.Count == 0 || things[0].Rank < named[0].Rank
                                         || (things[0].Rank == named[0].Rank && IsEnabled(things[0].Symbol))))
                    return (things[0].Symbol, null);
                if (named.Count > 0) return (new WaySymbol(named[0].Key), null);
                // What a container holds is anonymous on the screen; a script may name one, a
                // recording may not.
                var contents = Mind.ElementNodes.Where(n => !FoldedAway(n))
                                   .SelectMany(n => ContentsOf(n).Select((p, i) => Tuple.Create(n, p, i)));
                if (Best(contents, c => MatchRank(NamesOf(c.Item2), name)) is { } content)
                    return playerOnly ? (null, $"'{name}' is not known yet — name what holds it (\"{HandleOf(content.Item1)}\")")
                                      : (new ContentSymbol(content.Item1, content.Item3), null);
                // Naming the holder asks for the first thing it holds that still answers.
                ContentSymbol FirstOf(ThoughtNode holder)
                {
                    int count = ContentsOf(holder).Count;
                    for (int i = 0; i < count; i++)
                        if (IsEnabled(new ContentSymbol(holder, i))) return new ContentSymbol(holder, i);
                    return new ContentSymbol(holder, 0);
                }
                if (Best(Mind.ElementNodes.Where(n => ContentsOf(n).Count > 0), n => MatchRank(NamesOf(n), name)) is { } holding)
                    return (FirstOf(holding), null);
                // In the childhood the memory at hand stands on the card's frame, then hangs from
                // whatever was remembered last, which a script on the real model cannot name:
                // "Myself" asks for one of its fragments all the same.
                if (name.Equals("Myself", StringComparison.OrdinalIgnoreCase) && Remembering)
                {
                    if (MemoryHolder is { } tip && ContentsOf(tip).Count > 0) return (FirstOf(tip), null);
                    if (MemoryHolder == null && open.FirstOrDefault(t => t.Area.Id == _pov.Where.Id && IsEnabled(t)) is { } fragment)
                        return (fragment, null);
                }
                if (Best(trays.Where(t => t.Spent), t => MatchRank(NamesOf(t.Anchor), name)) is { } refused)
                    return (refused, null);
                return (null, playerOnly ? $"'{name}' is not known — observe by kind (way, person, hostile, thing)"
                                         : $"nothing unobserved named '{name}'");
            }
            case "think" or "will" or "speak":
            {
                // "last" is whatever this member's trees took in last: on the real model the mind
                // chooses what it looks at, and a script has no name to give.
                var element = name.Equals("last", StringComparison.OrdinalIgnoreCase)
                    ? _lastRooted.TryGetValue(_active, out var latest) && Locate(latest) != null ? latest : null
                    : Best(Mind.ElementNodes.Where(n => Locate(n) != null), n => MatchRank(NamesOf(n), name));
                if (element == null) return (null, $"no observed element named '{name}'");
                // A speech mark is to one companion: the one named, or the first within hearing.
                var stubs = StubsOf(element).Where(s => s.Kind == (what switch { "think" => StubKind.Think, "will" => StubKind.Will, _ => StubKind.Speak })).ToList();
                // A will's mark is its own: `with` says which, where several want something here.
                if (what == "will" && mindName != null)
                    stubs = stubs.Where(s => s.Mind.ModusMentisId.Equals(mindName, StringComparison.OrdinalIgnoreCase)).ToList();
                // Two wills may begin with the same step, and one of them claims it. A script about the
                // other names it, and it wants the step in that one's place.
                if (what == "will" && mindName != null && !playerOnly && stubs.Count == 0
                    && _active.GetWillModiMentis().FirstOrDefault(m => m.ModusMentisId.Equals(mindName, StringComparison.OrdinalIgnoreCase)) is { } other
                    && PickWant(element, other) != null)
                    return (new StubSymbol(element, StubKind.Will, other), null);
                if (listenerName != null)
                    stubs = stubs.Where(s => s.Listener != null && MatchRank(new[] { s.Listener.DisplayName }, listenerName) != int.MaxValue).ToList();
                // A will's claim leaves no `?` for the act it wants. A script about that act thinks of it
                // all the same, whichever will the body was dealt; a player has the will's mark.
                if (what == "think" && !playerOnly && stubs.Count == 0
                    && WillOffersOf(element).FirstOrDefault() is { } claimed)
                    return (new StubSymbol(element, StubKind.Think, claimed.Pair.Mind), null);
                if (stubs.Count == 0)
                    return (null, $"'{HandleOf(element)}' offers no '{what}'" + (listenerName != null ? $" to '{listenerName}'" : mindName != null ? $" by '{mindName}'" : ""));
                // One ? a mind: with a goal pinned (--goal-only, `goal`), the one whose mind would
                // think of that act; else the first, the best pairing.
                if (what == "think" && Config.Debug.GoalOnly is { Length: > 0 } pinned
                    && stubs.FirstOrDefault(s => OffersOf(element).Any(o => ReferenceEquals(o.Pair.Mind, s.Mind)
                           && o.Act.Verb.VerbId.Equals(pinned, StringComparison.OrdinalIgnoreCase))) is { } wanted)
                    return (wanted, null);
                // The same for the marks of several wills: the one that wants the pinned act.
                if (what == "will" && Config.Debug.GoalOnly is { Length: > 0 } act
                    && stubs.FirstOrDefault(s => WillOffersOf(element).Any(o => ReferenceEquals(o.Pair.Mind, s.Mind)
                           && o.Act.Verb.VerbId.Equals(act, StringComparison.OrdinalIgnoreCase))) is { } willing)
                    return (willing, null);
                return (stubs[0], null);
            }
            case "means":
            {
                // A means beside a thought: by its place in `regions`, by the mind's id, or — with
                // no name — the first of the latest thought. --means-only puts its mind first.
                var all = CliMeans();
                if (all.Count == 0) return (null, "no means waits to be asked (think about something first)");
                if (name.Length == 0) return (all[0], null);
                if (int.TryParse(name, out int nth))
                    return nth >= 0 && nth < all.Count ? (all[nth], null) : (null, $"no means '{name}' ({all.Count} to ask)");
                return all.FirstOrDefault(m => m.Mind.ModusMentisId.Equals(name, StringComparison.OrdinalIgnoreCase)) is { } byMind
                    ? (byMind, null)
                    : (null, $"no means '{name}' beside a thought (to ask: {string.Join(", ", all.Select(m => m.Mind.ModusMentisId))})");
            }
            case "tool":
            {
                // An implement beside a waiting act, or growing from the refusal of an act that
                // cannot be done bare-handed: by the thing's id or a word of its name, or by its
                // place among those offered. The refusals first: an act that waits for an implement
                // has no other way on.
                var tools = CliAwaitingTool().Concat(CliActs()).SelectMany(ToolsOf).ToList();
                static IEnumerable<string> Names(Item i) => new[] { i.ItemId, i.DisplayName, i.ItemId.Replace('_', ' ') };
                if (name.Length > 0 && !int.TryParse(name, out _))
                {
                    if (Best(tools, t => MatchRank(Names(t.Item), name)) is { } tool) return (tool, null);
                    // A script may hand over a thing the shelf does not offer (the wrong implement,
                    // a fourth one), to the latest waiting act that has none yet. A recording may not.
                    var bare = CliAwaitingTool().LastOrDefault()
                               ?? CliActs().LastOrDefault(a => a.Action is { CombinedItem: null } && !InOpeningPhase);
                    if (!playerOnly && bare != null
                        && Best(GetCombinableItems().Where(i => !bare.ToolsTried.Contains(i)), i => MatchRank(Names(i), name)) is { } carried)
                        return (new ToolSymbol(bare, carried), null);
                    return (null, $"no implement '{name}' beside a waiting act (offered: {string.Join(", ", tools.Select(t => t.Item.ItemId))})");
                }
                if (tools.Count == 0) return (null, "no implement stands beside a waiting act");
                if (name.Length == 0) return (tools[0], null);
                return int.Parse(name) is var nth && nth >= 0 && nth < tools.Count
                    ? (tools[nth], null) : (null, $"no implement '{name}' ({tools.Count} offered)");
            }
            case "act":
            {
                var acts = CliActs();
                var act = int.TryParse(name, out int index)
                    ? (index >= 0 && index < acts.Count ? acts[index] : null)
                    : Best(acts, a => MatchRank(new[] { a.Action!.ActionText, a.Action.Verb.VerbId }, name));
                return act != null ? (new NodeSymbol(act), null) : (null, $"no waiting act '{name}' ({acts.Count} waiting)");
            }
            case "knot":
            {
                // The knot on the frame where something observed here stood: pointed at, never clicked.
                var element = Best(Mind.ElementNodes.Where(n => Locate(n) != null && !FoldedAway(n)), n => MatchRank(NamesOf(n), name));
                return element != null ? (new KnotSymbol(element), null) : (null, $"no observed element named '{name}'");
            }
            case "node":
            {
                // Any element or act drawn on the trees, a record included (a lapsed act, a fragment
                // of a closed memory): pointed at, for its label, its light and its text.
                var node = Best(Mind.AllNodes.Where(n => !FoldedAway(n) && n.Kind is ThoughtNodeKind.Element or ThoughtNodeKind.Act),
                                n => n.Kind == ThoughtNodeKind.Act ? MatchRank(new[] { n.Action!.ActionText, n.Action.Verb.VerbId }, name)
                                                                   : MatchRank(NamesOf(n), name));
                return node != null ? (new NodeSymbol(node), null) : (null, $"no node named '{name}'");
            }
            case "dialogue":
            {
                // A conversation held, by whom it was with (their name, their role or their
                // archetype id) — or `last`, the latest of the visit.
                var talks = Mind.AllNodes.Where(n => n.Kind == ThoughtNodeKind.Dialogue && !FoldedAway(n)).ToList();
                var talk = name.Equals("last", StringComparison.OrdinalIgnoreCase) ? talks.LastOrDefault()
                         : Best(Enumerable.Reverse(talks), n => MatchRank(new[]
                           {
                               n.Dialogue!.Npc.DisplayName, NpcLabelResolver.ShortLabel(n.Dialogue.Npc, _active),
                               n.Dialogue.Npc.Archetype.ArchetypeId,
                           }, name));
                return talk != null ? (new NodeSymbol(talk), null) : (null, $"no conversation held with '{name}' ({talks.Count} kept)");
            }
            case "root":
            {
                // The root of an area's tree, by the area's name: there once something observed
                // there (or a refusal standing alone) hangs under its card.
                if (!AreaRoots) return (null, "no area tree has a root to fold here");
                var cards = frame.Cards.Where(c => c.Roots.Count + c.Strays.Count > 0).ToList();
                var card = Best(cards, c => MatchRank(new[] { c.Area.DisplayName }, name));
                return card != null ? (new RootSymbol(card.Area), null) : (null, $"no tree under an area named '{name}' ({cards.Count} with one)");
            }
            case "member":
            {
                var member = Best(_minds.Keys, m => MatchRank(new[] { m.DisplayName }, name));
                return member != null ? (new TokenSymbol(member), null) : (null, $"no member '{name}' in this place");
            }
        }
        return (null, $"unknown symbol kind '{what}'");
    }

    /// <summary>
    /// Clicks a symbol found by <see cref="CliFindSymbol"/>. <paramref name="mindId"/> names the
    /// mind that looks, thinks or speaks in place of the one on the symbol (a script's
    /// <c>with &lt;mm-id&gt;</c>): what a player cannot do, and what keeps a script about something
    /// else from depending on which mind the fit pairs. Returns an error, or null.
    /// </summary>
    public string? CliClickSymbol(MapSymbol symbol, string? mindId = null)
    {
        if (Busy) return "the map does not answer a click now";
        SettleSpent();
        // The out-of-points box holds the screen: its buttons are the way out (`click exit`) and
        // the members who can still act (`click member`).
        if (OutOfPoints && symbol is not TokenSymbol) return "no noetic point left: only the way out and another member answer";
        if (Exploring && symbol is TokenSymbol { Member: var other } && !ReferenceEquals(other, _active)
            && _minds.TryGetValue(other, out var theirs) && !CanStillAct(theirs))
            return $"{other.DisplayName} has no noetic point left and cannot be played";
        if (Exploring && symbol is TokenSymbol { Member: var waiting } && !ReferenceEquals(waiting, _active)
            && _minds.TryGetValue(waiting, out var held) && HeldBack(held))
            return $"{waiting.DisplayName} waits while {ConfrontedMinds[0].Member.DisplayName} is confronted and cannot be played";
        if (symbol is TraySymbol { Spent: true } spent) return $"{spent.Mind?.DisplayName} turned from that already: it is not looked at again this visit";
        ModusMentis? named = null;
        if (mindId != null)
        {
            if (symbol is not (TraySymbol or WaySymbol or ContentSymbol or StubSymbol)) return "`with` names the mind that looks, thinks or speaks";
            named = _active.ModiMentis.FirstOrDefault(m => m.ModusMentisId.Equals(mindId, StringComparison.OrdinalIgnoreCase));
            if (named == null) return $"{_active.DisplayName} holds no modus mentis '{mindId}'";
        }
        // A symbol no mind is paired with answers a script that names one (IsEnabled reads _cliMind).
        _cliMind = named;
        if (!IsEnabled(symbol)) { _cliMind = null; return "that symbol is disabled"; }
        ClickSymbol(symbol);
        _cliMind = null;
        return null;
    }

    /// <summary>Clicks the way out: LEAVE, or RUNAWAY when somebody confronts the played member.</summary>
    public string? CliClickExit()
    {
        if (Busy) return "the map does not answer a click now";
        if (!Exploring) return "there is no way out of this phase";
        SettleSpent();
        OnExitClicked();
        return null;
    }

    /// <summary>What the way out would be now — LEAVE or RUNAWAY — or null where there is none.</summary>
    public string? CliExitLabel => Exploring ? ExitLabel : null;

    /// <summary>Walks the played member to an area by ways the party knows, as a click on its card does.</summary>
    public string? CliWalkTo(string areaName)
    {
        if (Busy) return "the map does not answer a click now";
        if (CliArea(areaName) is not { } area) return $"no area '{areaName}'";
        if (area.Id == _pov.Where.Id) return null;
        if (OutOfPoints) return "no noetic point left: only the way out and another member answer";
        if (ConfrontationOf(Mind) != null) return "confronted: only the way out leads away";
        if (!CanReach(area)) return $"no known way to '{area.DisplayName}'";
        WalkTo(area, then: () => { });
        return null;
    }

    /// <summary>
    /// The screen cell a symbol is drawn at, for a recorder that drives the real pointer: the map is
    /// panned to it first when it is off the view. Null when the frame does not hold it.
    /// </summary>
    public (int X, int Y)? CliSymbolCell(MapSymbol symbol)
    {
        // With the out-of-points box up a member is played from its button, not from their token.
        if (SpentBoxUp && symbol is TokenSymbol { Member: var member } && MembersWithPoints.IndexOf(member) is >= 0 and var i
            && i + 1 < _spentRegions.Count)
            return (_spentRegions[i + 1].X + 2, _spentRegions[i + 1].Y);
        // The symbols are found where the last paint put them, and a command just run (a fold, a
        // walk) may have moved them since: paint now, or the pointer lands where a symbol was.
        RenderPanel();
        if (_map.CellOf(tag => Equals(tag, symbol)) is not { } cell) return null;
        // Off the screen, or under the legend (where the pointer reaches nothing of the map): panned.
        if (_map.ScreenCellOf(cell.X, cell.Y) is not { } seen || NarrationLegend.Under(seen.X, seen.Y))
            _map.CentreOnCell(cell.X, cell.Y);
        return _map.ScreenCellOf(cell.X, cell.Y);
    }

    /// <summary>The screen cell of the way out's glyph, panned into view; null where there is none.</summary>
    public (int X, int Y)? CliExitCell()
    {
        // With the out-of-points box up the way out is its first button, not the glyph under it.
        if (SpentBoxUp && _spentRegions.Count > 0) return (_spentRegions[0].X + 2, _spentRegions[0].Y);
        if (!Exploring || _map.ExitCellOf(_scene) is not { } cell) return null;
        if (_map.ScreenCellOf(cell.X, cell.Y) is not { } seen || NarrationLegend.Under(seen.X, seen.Y))
            _map.CentreOnCell(cell.X, cell.Y);
        return _map.ScreenCellOf(cell.X, cell.Y);
    }

    /// <summary>The middle of the legend's cartouche at the map's foot; null where none is drawn.</summary>
    public (int X, int Y)? CliLegendCell() => Remembering ? null : _ui.LegendCell();

    /// <summary>
    /// The screen cell of the eye before the name of where the played member stands, panned into
    /// view; null when no scene was told there (no eye is drawn).
    /// </summary>
    public (int X, int Y)? CliSceneEyeCell() => CliSymbolCell(new SceneSymbol(_pov.Where));

    /// <summary>
    /// The symbol of an hour at the foot of the card where the played member stands, or why there is
    /// none: <paramref name="name"/> is a period (dawn…night), known there or the hour it is.
    /// </summary>
    public (PeriodSymbol? Symbol, string? Error) CliHourSymbol(string name)
    {
        if (!Exploring) return (null, "no hours to pass in this phase");
        if (!Enum.TryParse<TimePeriod>(name, ignoreCase: true, out var period) || !Enum.IsDefined(period))
            return (null, $"'{name}' is not an hour (dawn, morning, noon, afternoon, evening, night)");
        var known = _scene.KnownHoursOf(_pov.Where).ToList();
        if (period != Period && !known.Contains(period))
            return (null, $"{_pov.Where.DisplayName} is not known at {period} (known: {string.Join(", ", known.Append(Period).Distinct())})");
        return (new PeriodSymbol(_pov.Where, period), null);
    }

    /// <summary>A click on an hour at the foot of the card: the time passes to it. Returns an error, or null.</summary>
    public string? CliClickHour(string name)
    {
        var (symbol, error) = CliHourSymbol(name);
        if (symbol == null) return error;
        if (symbol.Period == Period) return $"it is {Period} already";
        return CliClickSymbol(symbol);
    }

    /// <summary>The screen cell of an hour at the foot of the card, panned into view; null when it is not drawn.</summary>
    public (int X, int Y)? CliHourCell(string name) => CliHourSymbol(name).Symbol is { } s ? CliSymbolCell(s) : null;

    /// <summary>
    /// The icon of a routine of the place, or why there is none: <paramref name="name"/> is a kind
    /// (gather, buy, sell, work, craft) — the first of it — or a word of the routine's name.
    /// </summary>
    public (RoutineSymbol? Symbol, string? Error) CliRoutineSymbol(string name)
    {
        if (!Exploring) return (null, "no routines in this phase");
        var here = RoutinesHere;
        if (here.Count == 0) return (null, "no routine is known in this place");
        var routine = here.FirstOrDefault(r => r.Category.CliId().Equals(name, StringComparison.OrdinalIgnoreCase))
                   ?? here.FirstOrDefault(r => r.Name.Contains(name, StringComparison.OrdinalIgnoreCase));
        return routine == null
            ? (null, $"no routine '{name}' here (known: {string.Join(", ", here.Select(r => $"{r.Category.CliId()} \"{r.Name}\""))})")
            : (new RoutineSymbol(routine), null);
    }

    /// <summary>A click on a routine's icon: the routine is played. Returns an error, or null.</summary>
    public string? CliClickRoutine(string name)
    {
        var (symbol, error) = CliRoutineSymbol(name);
        return symbol == null ? error : CliClickSymbol(symbol);
    }

    /// <summary>The screen cell of a routine's icon, panned into view; null when it is not drawn.</summary>
    public (int X, int Y)? CliRoutineCell(string name) => CliRoutineSymbol(name).Symbol is { } s ? CliSymbolCell(s) : null;

    /// <summary>A click on that eye: the scene opened again. Returns an error, or null.</summary>
    public string? CliClickScene() => CliClickSymbol(new SceneSymbol(_pov.Where));

    /// <summary>The CONTINUE of the scene opened from its eye, while it is open.</summary>
    public (bool Present, int X, int Y, int Width) CliSceneOpenContinue() =>
        (_sceneOpen != null && _sceneOpenRegion.Width > 0, _sceneOpenRegion.X, _sceneOpenRegion.Y, _sceneOpenRegion.Width);

    /// <summary>The screen cell of an area's card, panned into view; null when the map has no such card.</summary>
    public (int X, int Y)? CliAreaCell(string areaName)
    {
        if (CliArea(areaName) is not { } area) return null;
        _map.Reveal(area);
        return _map.ScreenCellOf(area);
    }

    // ── Boxes ────────────────────────────────────────────────────────────────

    /// <summary>The dice [ Continue ] button region, if the dice box is showing one.</summary>
    public (bool Present, int X, int Y, int Width) CliDiceContinue()
    {
        var r = _dice.ContinueButtonRegion;
        return (_dice.IsVisible && !_dice.IsRolling && r.Width > 0, r.X, r.Y, r.Width);
    }

    /// <summary>The narration's dice box, when a roll is on screen.</summary>
    public DiceRollComponent? CliDice => _dice.IsVisible ? _dice : null;

    /// <summary>
    /// The time box's state: none, choosing, passing (animating) or settled. The hours passed for
    /// nothing (a click on an hour at the foot of the card) read as passing from the click until the
    /// hour is reached: their box closes by itself.
    /// </summary>
    public string CliTimeBoxState()
        => !_timeBox.IsVisible ? (_shift != null ? "passing" : "none")
         : _timeBox.IsChoosing ? "choosing"
         : _timeBox.IsAnimating || _timeBox.AutoClose ? "passing" : "settled";

    /// <summary>The periods the time box offers while it asks, with their button regions.</summary>
    public IReadOnlyList<(TimePeriod Period, int X, int Y, int Width)> CliTimeBoxChoices() => _timeBox.PeriodRegions;

    /// <summary>The time box's [ Continue ] region, once the hours have passed.</summary>
    public (bool Present, int X, int Y, int Width) CliTimeBoxContinue()
    {
        var r = _timeBox.ContinueButtonRegion;
        return (_timeBox.IsSettled && r.Width > 0, r.X, r.Y, r.Width);
    }

    /// <summary>Whether somebody is walking on the map.</summary>
    public bool CliWalking => _walk != null || _overlay.Swap != null;

    /// <summary>
    /// Whether the preview box is up, its title, its text, and whether it is complete: written by the
    /// model and shown whole, CONTINUE offered (<see cref="PreviewSnapshot.Ready"/>). Under plain
    /// <c>--cli</c> that is the model's own completeness; under <c>--record</c> it waits for the
    /// picture and the text to be shown, as a player would.
    /// </summary>
    public (bool Active, string Title, string Text, bool Complete) CliPreview()
    {
        var s = _previewSession.Snapshot();
        return (s.Active, s.Title, s.DisplayText, s.Ready);
    }

    /// <summary>The preview box as the renderer reads it: its picture among the rest (<c>inspect picture</c>).</summary>
    public Cathedral.Game.Narrative.Preview.PreviewSnapshot CliPreviewSnapshot() => _previewSession.Snapshot();

    /// <summary>The preview box's [ CONTINUE ] region, when generation is done.</summary>
    public (bool Present, int X, int Y, int Width) CliPreviewContinue() =>
        (_previewContinueRegion.Width > 0, _previewContinueRegion.X, _previewContinueRegion.Y, _previewContinueRegion.Width);

    /// <summary>The result box: its title and chips, and its [ CONTINUE ] region; null when no result is up.</summary>
    public (string Title, IReadOnlyList<string> Chips, int X, int Y, int Width)? CliResult()
        => _result == null ? null
         : ($"{_result.Title}{(_result.Act.Length > 0 ? $" — {_result.Act}" : "")}",
            _result.Chips.Select(c => c.Text).ToList(),
            _resultContinueRegion.X, _resultContinueRegion.Y, _resultContinueRegion.Width);

    // ── Staging and reading ──────────────────────────────────────────────────

    /// <summary>
    /// The script driver's <c>hostile</c>: puts a person of this scene in <paramref name="areaName"/>
    /// for the rest of the visit (<see cref="Scene.Scene.DisplacedNpcs"/>, as a drawn-in witness is)
    /// and makes them count the protagonist an enemy. Returns an error, or null.
    /// </summary>
    public string? CliMakeHostile(string who, string areaName)
    {
        var area = _scene.AllAreas.FirstOrDefault(a => a.DisplayName.Equals(areaName, StringComparison.OrdinalIgnoreCase));
        if (area == null) return $"no area '{areaName}'";
        var sceneNpc = _scene.Npcs.FirstOrDefault(n => n.IsAlive && n.Entity is NpcEntity e
                           && (e.Archetype.ArchetypeId.Equals(who, StringComparison.OrdinalIgnoreCase)
                               || e.DisplayName.Equals(who, StringComparison.OrdinalIgnoreCase)));
        if (sceneNpc?.Entity is not NpcEntity npc) return $"no person '{who}' in this scene";
        _scene.DisplacedNpcs[sceneNpc.Id] = area;
        foreach (var member in _minds.Keys) npc.AffinityTable.SetEnemy(member.AffinityKey);
        ApplyTimePeriod(Period);
        return null;
    }

    /// <summary>
    /// The verb id of the last act put through execution, or null before any. Read by the script
    /// driver's <c>expect-verb</c>: the outcome banner is the same for every verb, so it is the only
    /// thing a verb test can assert that a wrong verb cannot satisfy.
    /// </summary>
    public string? CliLastExecutedVerbId() => _cliLastExecutedVerbId;
    private string? _cliLastExecutedVerbId;

    /// <summary>A stable name for what a will's first step acts on: a person by archetype id, anything else by name.</summary>
    private static string CliTargetId(Element? target) => target switch
    {
        SceneNpc { Entity: NpcEntity npc } => npc.Archetype.ArchetypeId,
        null => "-",
        _    => target.DisplayName.Replace(' ', '_'),
    };

    /// <summary>
    /// A flat, greppable dump of the game state an <see cref="Outcome"/> can change. Read by the
    /// script driver's <c>inspect</c>: a chip proves the player was told something happened, and this
    /// proves it did.
    ///
    /// <para>Everything is named by <b>stable id</b> — item ids, modus mentis ids, archetype ids —
    /// never by display name, because names come from content and a test that spells one breaks the
    /// day somebody rewrites it. One fact per line, prefixed by subject.</para>
    /// </summary>
    public IReadOnlyList<string> CliInspect(string subject)
    {
        SettleSpent();
        var outp = new List<string>();
        bool All(string s) => subject is "all" or "" || subject == s;
        var actor = _active;

        if (All("items"))
            foreach (var i in actor.GetAllItems())
                outp.Add($"item {i.ItemId}");

        if (All("coins"))
            outp.AddRange(_protagonist.Party.CliLines());

        // The phase's budget, and the acting body's implement band. Both appear in the `state` line
        // too, but `state` only emits — `expect` scans the rendered terminal and never sees it, so
        // this is the seam that makes them assertable, exactly as `inspect menu` is for a greyed
        // button. The budget is what proves a refused combination was CHARGED for: the refusal
        // narration reads much like any other failure, so nothing on screen distinguishes a
        // combination that cost a point from one that did not.
        if (All("noetic"))
            outp.Add($"noetic points={Mind.Noetic}/{actor.MaxNoeticPoints} "
                   + $"tool_proficiency={ToolUsageProficiencyStat.Of(actor)}");

        // trespass= is what the header's TRESPASSING tag shows, and the condition under which every act
        // is a crime — assertable, where the tag is only a colour on screen. confronted= is the kind of
        // confrontation the actor is in (ConfrontationSelector.Current), the one the exit button reads.
        // The time box: whether it asks, is passing, or waits on Continue, and between which hours.
        if (All("time"))
            outp.Add($"time box={CliTimeBoxState()} destination={(_timeBox.IsVisible ? _timeBox.Destination.ToString() : "-")}"
                   + $" picture={(_timeBox.PictureCaption is { } cap ? $"\"{cap}\"" : "none")}");

        // Every will the actor holds and its courses (WillPriority.CoursesOf, one per target that can be
        // reached in this place): first the nearest, as `will <id> …` — how many steps, the first to take
        // and the goal, which of its targets it reaches, the area it begins in — or none when no target
        // can be reached here; then every course, one `will-course <id> aim=<k>/<n> …` line each. What a
        // will proposes is derived from exactly these, so they are the seam a script asserts on.
        if (All("will"))
            foreach (var mm in actor.LearnedModiMentis.Where(m => m.Will != null).OrderBy(m => m.ModusMentisId))
            {
                var courses = WillPriority.CoursesOf(mm, _scene, _pov, actor);
                var path = courses.OrderBy(c => c.Steps.Count).FirstOrDefault();
                outp.Add(path == null ? $"will {mm.ModusMentisId} steps=none" : $"will {mm.ModusMentisId} {Course(path)}");
                foreach (var course in courses)
                    outp.Add($"will-course {mm.ModusMentisId} {Course(course)}");

                string Course(ActionPath c)
                    => $"steps={c.Steps.Count} first=\"{c.First.Verbatim}\" goal=\"{c.Goal.Verbatim}\""
                       + $" target={CliTargetId(c.First.Action.Target)}"
                       + $" from=\"{_scene.AllAreas.FirstOrDefault(a => a.Id == c.Start)?.DisplayName}\""
                       + (c.ToolStep >= 0 ? $" tool_step={c.ToolStep + 1}" : "")
                       // Which of the will's targets the course reaches, by declaration order (1 = first), and its purpose.
                       + (c.Target is { } aim ? $" aim={AimOf(mm.Will!, aim)}/{mm.Will!.Count} purpose=\"{aim.Purpose}\"" : "");
            }

        // A will's targets are built afresh on every read, so the one a path reaches is found by what it is.
        static int AimOf(WillTargets will, WillTarget aim)
            => will.ToList().FindIndex(t => t.Purpose == aim.Purpose && t.Describe() == aim.Describe()) + 1;

        // The scene box: whether it is up and what it shows — the picture's area and hour, how much
        // of it has appeared, the text — and every scene told this visit. box=again is the scene
        // opened from the eye before the area's name (`click scene`); eye= whether that eye is drawn,
        // reading= whether the pointer is on it and its text is read at the bottom (`point scene`).
        if (All("scene"))
        {
            var snap = _previewSession.Snapshot();
            outp.Add(_sceneOpen is { Picture: { } again }
                ? $"scene box=again picture=\"{again.Of}\" caption=\"{again.Art.Caption}\" revealed={again.Shown}/{again.Total} text=\"{_sceneOpen.Text.Replace("\n", " ")}\""
                : SceneBoxUp
                ? $"scene box=up picture={(snap.Picture is { } pic ? $"\"{pic.Of}\" caption=\"{pic.Art.Caption}\" revealed={pic.Shown}/{pic.Total}" : "none")} "
                  + $"complete={(snap.Complete ? "yes" : "no")} mind=\"{snap.Title}\" text=\"{snap.DisplayText.Replace("\n", " ")}\""
                : $"scene box=none opens_by_self={(SceneOpensBySelf ? "yes" : "no")}"
                  + $" eye={(EyeShown ? "yes" : "no")}"
                  + $" reading={(!Busy && _hovered is SceneSymbol && SceneHere() != null ? "yes" : "no")}");
            foreach (var told in _scenesTold)
                outp.Add($"scene told area=\"{told.Area.DisplayName}\" period={told.Period} from={(told.Passed ? "passage" : told.From?.ToString() ?? "black")} mind={told.Mind.ModusMentisId} "
                       + $"picture={(told.Picture != null ? $"{told.Picture.Art.W}x{told.Picture.Art.H} caption=\"{told.Picture.Art.Caption}\"" : "none")} text=\"{told.Text.Replace("\n", " ")}\"");
        }

        if (All("where"))
        {
            var confrontation = ConfrontationOf(Mind);
            outp.Add($"where area=\"{_pov.Where.DisplayName}\" period={_pov.When} "
                   + $"day={(int)Cathedral.Game.Narrative.GameClock.Days} trespass={(IsTrespassing ? "yes" : "no")} "
                   + $"confronted={(confrontation == null ? "none" : $"{confrontation.Kind}:{confrontation.Npc.Archetype.ArchetypeId}")}"
                   + (Exploring ? $" exit={ExitLabel} out_of_points={(OutOfPoints ? "yes" : "no")}" : ""));
            // The last thing that came in and was looked at for nothing: what, by which mind, how it
            // came, and out of how many that came in with it.
            if (_lastNoticed != null) outp.Add($"where {_lastNoticed}");
        }

        // What the location map knows: every area stood in, every way gone by (AreaVisits). Read from
        // the mental map of the place, so after a revisit this is what the last visit left behind —
        // or nothing, once the place is forgotten.
        if (All("map"))
        {
            foreach (var area in _scene.AllAreas.Where(a => _scene.VisitedAreas.Contains(a.StableKey)))
                outp.Add($"map visited {area.DisplayName}");
            // The visited cards drawn with their picture (a remembered one at once; a new one once its scene is shown whole).
            foreach (var area in _scene.AllAreas.Where(a => _scene.VisitedAreas.Contains(a.StableKey)
                                                         && (_map.StripShown?.Invoke(a) ?? true)))
                outp.Add($"map picture {area.DisplayName}");
            foreach (var (a, b, key, connector) in AreaVisits.AllLinks(_scene).Where(l => _scene.TakenLinks.Contains(l.Key)))
                outp.Add(connector == null
                    ? $"map taken between {string.Join(" and ", new[] { a.DisplayName, b.DisplayName }.OrderBy(n => n, StringComparer.Ordinal))}"
                    : $"map taken {connector.DisplayName}");
            // The ways an observation took in and nobody has gone by: known as ways, the areas at
            // their far ends not (an area is visited or unknown).
            foreach (var (a, b, key, connector) in AreaVisits.AllLinks(_scene)
                         .Where(l => _scene.SeenLinks.Contains(l.Key) && !_scene.TakenLinks.Contains(l.Key)))
                outp.Add(connector == null
                    ? $"map seen-way between {string.Join(" and ", new[] { a.DisplayName, b.DisplayName }.OrderBy(n => n, StringComparer.Ordinal))}"
                    : $"map seen-way {connector.DisplayName}");
            // Whether the legend was drawn in the last frame (not under the pointer, nor under a box).
            outp.Add($"map legend={(NarrationLegend.Drawn != null ? "shown" : "hidden")}");
            // The card lit under the pointer, a click on which walks there (point card).
            outp.Add($"map hover-card={(_hoveredCard is { } lit && _scene.AllAreas.FirstOrDefault(a => a.Id == lit) is { } litArea ? litArea.DisplayName : "none")}");
            // How much of the tree the pointer lights: the spots of the branch it is over (point knot, point think…).
            outp.Add($"map lit spots={_overlay.LitCount}");
            // How the tree here was laid: symbols on one cell, symbols touching, spots forced, its height over the card.
            var shape = _overlay.TreeShape;
            outp.Add($"map tree overlaps={shape.Overlaps} touching={shape.Touching} forced={shape.Forced} height={shape.Height}");
            if (_lastWalk != null) outp.Add($"map {_lastWalk}");
            // The hours the area where the member stands is known at, and the last passed for nothing.
            if (Exploring)
                outp.Add($"map hours area=\"{_pov.Where.DisplayName}\" known={string.Join(",", _scene.KnownHoursOf(_pov.Where))} now={Period}");
            if (_lastShift != null) outp.Add($"map {_lastShift}");
            // The routines of the place, each on its area's card: playable, or why not. Then the
            // last played or stopped on the way, and where.
            foreach (var routine in RoutinesHere)
                outp.Add($"map routine kind={routine.Category.CliId()} area=\"{routine.AreaName}\" time={routine.Time} "
                       + $"wait={(routine.WaitAreaName.Length > 0 ? $"\"{routine.WaitAreaName}\"" : "-")} "
                       + $"state={(CanPlayRoutine(routine) ? "ready" : $"\"{(_frameConfronted.Count > 0 ? "waits: confrontation" : RoutineCheck(routine))}\"")}");
            if (_routinePlay != null) outp.Add($"map routine playing {_routinePlay.Routine.Category.CliId()}");
            if (_lastRoutine != null) outp.Add($"map {_lastRoutine}");
        }

        // Who is in the party, and for those in the place where each stands, what they have left, and
        // which of them is played.
        if (All("party"))
        {
            foreach (var c in _protagonist.CompanionParty)
                outp.Add($"companion \"{c.DisplayName}\" species=\"{c.PartyDescription}\"");
            foreach (var mind in _minds.Values)
                outp.Add($"member \"{mind.Member.DisplayName}\" area=\"{mind.Pov.Where.DisplayName}\" "
                       + $"noetic={mind.Noetic}/{mind.Member.MaxNoeticPoints} played={(ReferenceEquals(mind.Member, _active) ? "yes" : "no")}");
        }

        // What the map offers a click now, as `regions` lists it: the tray symbols of each card, the
        // stubs and the waiting acts. Asked for by name only, for an assertion on what is NOT offered.
        // What each mark on an observed element would propose, the wills' first: asked for by name
        // only, since a player learns it by the click.
        if (subject == "offers")
            foreach (var element in Mind.ElementNodes.Where(n => Locate(n) != null && !FoldedAway(n)))
                foreach (var offer in WillOffersOf(element).Concat(OffersOf(element)))
                    outp.Add($"offer {(offer.ByWill ? "will" : "think")} verb={offer.Act.Verb.VerbId} mind={offer.Pair.Mind.ModusMentisId} on \"{HandleOf(element)}\" text=\"{offer.Act.Verbatim}\"");
        if (subject == "symbols")
            foreach (var line in CliSymbols())
                outp.Add($"symbol {line.Trim()}");

        // What every node of the played member's trees says: on screen a text is read once, in the
        // preview box, and after that only by hovering its symbol. Asked for by name only.
        if (subject == "texts")
            foreach (var node in Mind.AllNodes)
            {
                if ((node.Block?.Text ?? node.Note) is { Length: > 0 } said)
                    outp.Add($"text {node.Kind.ToString().ToLowerInvariant()} mind={node.Mind?.ModusMentisId ?? "-"} \"{said}\"");
                // A conversation: each reply the protagonist chose, then each chip it came to.
                if (node.Dialogue is { } talk)
                {
                    foreach (var reply in talk.Replies)
                        outp.Add($"text dialogue reply \"{reply}\"");
                    foreach (var chip in talk.Reports)
                        outp.Add($"text dialogue chip \"{chip.Text}\"");
                }
            }

        // The played member's thought trees: every observed element with where it now is, and under
        // each every node in order. What the screen draws as symbols, as lines a script can assert on.
        if (All("trees"))
        {
            foreach (var root in Mind.Roots) Describe(root, 0);
            foreach (var (area, refusal) in Mind.Strays)
                outp.Add($"tree refusal area=\"{area.DisplayName}\" mind={refusal.Mind?.ModusMentisId ?? "-"}");
            // A refusal to look at a way hangs from the way's symbol on its line.
            foreach (var (way, refusal) in Mind.WayStrays)
                outp.Add($"tree refusal way=\"{(_frameWays.TryGetValue(way, out var side) ? HandleOf(side.Anchor) : way)}\" mind={refusal.Mind?.ModusMentisId ?? "-"}");

            void Describe(ThoughtNode node, int depth)
            {
                string pad = new string(' ', depth * 2);
                switch (node.Kind)
                {
                    case ThoughtNodeKind.Element:
                        var at = Locate(node);
                        outp.Add($"tree {pad}element \"{HandleOf(node)}\" kind={ElementKinds.Word(KindOf(node))} "
                               + $"area=\"{at?.Where.DisplayName ?? "-"}\" observer={node.Mind?.ModusMentisId ?? "none"}"
                               + (depth == 0 && AreaFolded(node) ? " area_folded=yes" : ""));
                        break;
                    case ThoughtNodeKind.Act:
                        outp.Add($"tree {pad}act state={node.State.ToString().ToLowerInvariant()} verb={node.Action!.Verb.VerbId} "
                               + $"means={node.Action.ActionModusMentisId} difficulty={node.Action.DifficultyLevel} text=\"{node.Action.DisplayText}\"");
                        break;
                    case ThoughtNodeKind.Refusal when node.Action != null:
                        // The refusal of an act that cannot be done bare-handed, which holds the act.
                        outp.Add($"tree {pad}refusal mind={node.Mind?.ModusMentisId ?? "-"} needs_tool=yes "
                               + $"state={(node.IsAwaitingTool ? "awaiting" : node.State.ToString().ToLowerInvariant())} "
                               + $"verb={node.Action.Verb.VerbId} tools={ToolsOf(node).Count}");
                        break;
                    case ThoughtNodeKind.Dialogue:
                        outp.Add($"tree {pad}dialogue with={node.Dialogue!.Npc.Archetype.ArchetypeId} "
                               + $"ending={node.Dialogue.EndingWord.Replace(' ', '_')} replies={node.Dialogue.Replies.Count} chips={node.Dialogue.Reports.Count}");
                        break;
                    default:
                        outp.Add($"tree {pad}{node.Kind.ToString().ToLowerInvariant()} mind={node.Mind?.ModusMentisId ?? "-"}");
                        break;
                }
                // A node of a closed memory that led nowhere is drawn grey and answers no pointer light.
                if (Bygone(node)) outp[^1] += " bygone=yes";
                foreach (var child in node.Children) Describe(child, depth + 1);
            }
        }

        // What is remembered of the place's things and people (ElementMemory), by key.
        if (All("known"))
            foreach (var key in _scene.KnownElements.OrderBy(k => k, StringComparer.Ordinal))
                outp.Add($"known {key}");

        // Which conversation was last queued, by tree id — the confrontation's id carries the crime it
        // accuses you of (caught_red_handed_murderer), which nothing on screen states plainly.
        if (All("dialogue"))
            outp.Add($"dialogue last={_lastDialogueTreeId}");

        // Learned routines — see Routine.CliLine. Reported here rather than read off the routines panel
        // because recording happens with no UI open at all: the panel is where a player reads them,
        // not where they are made.
        if (All("routines"))
            foreach (var r in _protagonist.RecordedRoutines)
                outp.Add(r.CliLine());

        // Every workshop holding a crafting station: its master, and whether the leave is given.
        if (All("workshops"))
            foreach (var section in _scene.Sections)
            {
                var stations = section.Areas.SelectMany(ar => ar.PointsOfInterest)
                                            .Where(Cathedral.Game.Scene.CraftingStations.IsStation).ToList();
                if (stations.Count == 0) continue;
                var master = Cathedral.Game.Narrative.Crafting.CraftingAccess.MasterOf(_scene, section);
                outp.Add($"workshop \"{section.DisplayName}\" stations={string.Join(",", stations.Select(s => s.DisplayName.Replace(' ', '_')))} "
                       + $"master={master?.Archetype.ArchetypeId ?? "none"} "
                       + $"authorized={(Cathedral.Game.Narrative.Crafting.CraftingAccess.IsAuthorized(_scene, section) ? "yes" : "no")} "
                       // Which of them the acting member may lawfully USE from where it stands, and which it is
                       // offered only as a crime: the gates themselves, read directly, so a script need not get a
                       // thinking mind to choose it.
                       + $"usable={string.Join(",", stations.Where(st => st is Cathedral.Game.Scene.PointOfInterest p
                                       && Cathedral.Game.Scene.Verbs.VerbRegistry.Instance.Get("use") is { } use && use.IsPossible(_scene, _pov, p, actor)
                                       && !use.IsIllegal(_scene, _pov, p, actor))
                                     .Select(st => st.DisplayName.Replace(' ', '_')).DefaultIfEmpty("none"))} "
                       + $"crime={string.Join(",", stations.Where(st => st is Cathedral.Game.Scene.PointOfInterest p
                                       && Cathedral.Game.Scene.Verbs.VerbRegistry.Instance.Get("use") is { } use && use.IsPossible(_scene, _pov, p, actor)
                                       && use.IsIllegal(_scene, _pov, p, actor))
                                     .Select(st => st.DisplayName.Replace(' ', '_')).DefaultIfEmpty("none"))}");
            }

        if (All("wounds"))
            foreach (var w in actor.Wounds)
                outp.Add($"wound {w.WoundName} target={w.TargetId}");

        // The four humor queues by composition, newest first. This is the only assertable proof that
        // an emotion reached the spleen: the chip says "Voluptas × 4" and `expect` can scan for that,
        // but a chip proves what the player was TOLD — the queue is what actually moved. Reported as
        // counts per humor name rather than slot by slot, because a queue is 49 slots deep and a
        // script cares that N instances arrived, not where they landed.
        //
        // All four queues, not just the spleen, because the same line is what makes eating and the
        // travel drain assertable later, and a subject that answers only the question of the day
        // would need widening the first time anything else wanted it.
        if (All("humors"))
            foreach (var q in actor.HumorQueues.All)
            {
                var counts = q.Items.GroupBy(h => h.Name)
                                    .OrderByDescending(g => g.Count()).ThenBy(g => g.Key)
                                    .Select(g => $"{g.Key}={g.Count()}");
                outp.Add($"humors {q.OrganId} {string.Join(" ", counts)}");
            }

        // xp as well as level: practice is the commonest thing a verb does and the slowest to show,
        // since a level takes several successes. Without the raw count a script cannot tell a modus
        // mentis that was paid for its work from one that was not — which is how the Get-Up phase
        // came to award none at all without a single test noticing.
        // xp as well as level, and `effective` as well as `level`: a wound caps what a modus mentis
        // may reach without touching the level it stored, so the stored number alone cannot say
        // whether the thing can still be used. `broken=` is the flag every test in this area asserts
        // — it is the whole of the rule, and deriving it in a script from two numbers would be a
        // paraphrase of BrokenModusMentis rather than a reading of it.
        if (All("skills"))
            foreach (var m in actor.ModiMentis)
                outp.Add($"skill {m.ModusMentisId} level={m.Level} xp={m.CurrentXp}"
                       + $" effective={actor.GetEffectiveModusMentisLevel(m)}"
                       + $" max={actor.GetMaxLevelForModusMentis(m)}"
                       + $" broken={actor.IsModusMentisBroken(m)}");
        // ALWAYS REJECT's ignore list: refused for good, never learned again.
        if (All("skills"))
            foreach (var id in actor.RejectedModiMentisIds.OrderBy(i => i, System.StringComparer.Ordinal))
                outp.Add($"skill-rejected {id}");

        if (All("npcs"))
            foreach (var npc in _scene.Npcs)
            {
                string key   = _protagonist.AffinityKey;
                string where = _scene.GetAreaOf(npc, _pov.When)?.DisplayName ?? "-";
                var ent = npc.Entity as Cathedral.Game.Npc.NpcEntity;
                outp.Add($"npc {npc.Entity.Archetype.ArchetypeId} alive={npc.Entity.IsAlive}"
                       + (ent != null ? $" affinity={ent.AffinityTable.GetLevel(key)}"
                                      + $" enemy={ent.AffinityTable.IsEnemy(key)}"
                                      // What a blow does to them. Hit points are derived from the
                                      // wound count, so the pair is one fact read two ways — but a
                                      // test asserting the first blow landed needs the count, and
                                      // one asserting it was withheld from a dying man needs the
                                      // hit points. Nothing else surfaces either.
                                      + $" hp={ent.Combatant.CurrentHp}/{ent.Combatant.MaxHp}"
                                      + $" wounds={ent.Combatant.Wounds.Count}"
                                      // What a conversation's outcomes write. None of it is visible
                                      // any other way, and it is the whole state change of half the
                                      // catalogue: join_party, alms, the trade and job menus, the
                                      // goad into a fight, the introduction.
                                      + $" roused={npc.Roused}"
                                      + $" join={ent.JoinRequested}"
                                      + $" alms={ent.AlmsGiven}"
                                      + $" trade={ent.TradeRequest}"
                                      + $" job={(ent.JobRequest != null)}"
                                      + $" goaded={ent.FightRequestedByDialogue}"
                                      + $" introduced={(ent.IntroductionGranted != null)}" : "")
                       + $" area=\"{where}\"");
            }

        if (All("pois"))
            foreach (var poi in _pov.Where.PointsOfInterest)
                outp.Add($"poi \"{poi.DisplayName}\" lemma={poi.ReferenceLemma} items={poi.Items.Count}"
                       + (poi is Cathedral.Game.Scene.Building.DoorPointOfInterest d ? $" door={d.DoorState}" : ""));

        return outp;
    }
}
