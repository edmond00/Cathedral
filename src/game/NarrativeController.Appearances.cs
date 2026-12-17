using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Tree;
using Cathedral.Game.Npc.Corpse;
using Cathedral.Game.Scene;

namespace Cathedral.Game;

// What comes into a place while a member stands in it — a body that has just fallen, somebody who
// heard an act go wrong and walked in, a householder come to bed, somebody the hour brings in — is
// looked at once, for nothing, by the mind that stands on its symbol: the thing nobody had to go
// looking for gets the observation any other thing gets, in the voice of a mind, before anything is
// thought of it. One a burst: what else came in at the same time stays on the card's frame, to be
// looked at for a point like anything there.
public partial class NarrativeController
{
    /// <summary>How something came into the place.</summary>
    private enum Came
    {
        /// <summary>It came for the member: drawn in by a noise, or a householder who found them waiting.</summary>
        ForMe,
        /// <summary>The hour brought them in, as their day has them.</summary>
        WithTheHour,
        /// <summary>A body that has just fallen there.</summary>
        Fell,
    }

    /// <summary>Something that has just come into <paramref name="Where"/>, in the order it came.</summary>
    private sealed record Appearance(Element Element, Area Where, Came How);

    /// <summary>
    /// What has come in since the screen was last free, waiting for the one look it is given
    /// (<see cref="SettleAppearance"/>). Emptied the first time it is settled, looked at or not.
    /// </summary>
    private readonly List<Appearance> _appeared = new();

    /// <summary>The look at what came in last, for <c>inspect where</c>: the element, the mind, why.</summary>
    private string? _lastNoticed;

    /// <summary>Whether the hour has been set once this visit: the first one brings nobody in.</summary>
    private bool _hourSet;

    /// <summary>Queues <paramref name="element"/>, come into <paramref name="where"/>; once only, the most pressing way it came kept.</summary>
    private void NoteAppearance(Element element, Area where, Came how)
    {
        if (!Exploring) return;
        int at = _appeared.FindIndex(a => ReferenceEquals(a.Element, element));
        if (at >= 0)
        {
            if (how < _appeared[at].How) _appeared[at] = _appeared[at] with { How = how, Where = where };
            return;
        }
        _appeared.Add(new Appearance(element, where, how));
    }

    /// <summary>
    /// Everybody the turn of the hour from <paramref name="from"/> to <paramref name="to"/> brings
    /// into an area a member stands in: there at the new hour, not at the old. Somebody drawn in by a
    /// noise stands where they were drawn at every hour, and is queued by <see cref="NoticeArrivals"/>.
    /// </summary>
    private void NoticeComers(TimePeriod from, TimePeriod to)
    {
        foreach (var area in _minds.Values.Select(m => m.Pov.Where).DistinctBy(a => a.Id).ToList())
        {
            var before = _scene.GetNpcsAt(area, from);
            foreach (var npc in _scene.GetNpcsAt(area, to).Where(n => !before.Contains(n)))
                NoteAppearance(npc, area, Came.WithTheHour);
        }
    }

    /// <summary>
    /// Whether the look at what came in is settled on the next tick: something came in, and nothing
    /// holds the screen — no text, no roll, no box, no walk, no scene about to be told, no phase
    /// about to be handed over. The CLI's <c>wait</c> holds while it is.
    /// </summary>
    private bool AppearanceDue
        => _appeared.Count > 0
        && (!Exploring || _requestedExit || (!Busy && !ScenePending && PendingPhaseTransition == null));

    /// <summary><see cref="AppearanceDue"/>, for the CLI's idle test.</summary>
    public bool CliAppearanceDue => AppearanceDue;

    /// <summary>
    /// The first tick the screen is free after something came in: the most pressing of it, where the
    /// member played stands, is looked at for nothing by the mind on its symbol. An enemy first, then
    /// whoever came for the member, then whoever the hour brought, then a body; of the same, what
    /// came first. The rest is left on the card as anything else is, and the list is emptied —
    /// what came into an area the member played does not stand in is found there like anything else.
    /// </summary>
    private void SettleAppearance()
    {
        if (!AppearanceDue) return;
        var came = _appeared.ToList();
        _appeared.Clear();
        if (!Exploring || _requestedExit) return;

        var here = _pov.Where;
        var unobserved = Unobserved(here).Select(u => u.Anchor).ToList();
        var pick = came
            .Select((seen, order) => (Seen: seen, Order: order,
                                      Anchor: seen.Where.Id == here.Id ? unobserved.FirstOrDefault(a => Shows(a, seen.Element)) : null))
            .Where(c => c.Anchor != null && RefusedLook(here, c.Anchor) == null && !IsGone(c.Seen.Element))
            .Select(c => (c.Seen, c.Order, Anchor: c.Anchor!, Mind: LookOf(here, c.Anchor!)?.Mind))
            .Where(c => c.Mind != null && !IsBroken(c.Mind))
            .OrderBy(c => Urgency(c.Seen)).ThenBy(c => c.Order)
            .FirstOrDefault();
        if (pick.Anchor == null)
        {
            Console.WriteLine($"NarrativeController: {came.Count} thing(s) came in — none to look at where {_active.DisplayName} stands");
            return;
        }

        string why = WhyHere(pick.Seen, pick.Anchor);
        _lastNoticed = $"noticed \"{NameOf(pick.Anchor)}\" by {pick.Mind!.ModusMentisId} came={pick.Seen.How} of={came.Count}";
        Console.WriteLine($"NarrativeController: {pick.Mind.DisplayName} looks at '{pick.Anchor.DisplayName}', which has just come in "
                        + $"({pick.Seen.How}; {came.Count - 1} other(s) left to be looked at for a point) — free");
        _loading = Config.LoadingMessages.GeneratingObservations;
        _ = ObserveAsync(new LookAsk(here, pick.Anchor, pick.Mind), noticed: why);
    }

    /// <summary>Whether <paramref name="anchor"/> is what shows <paramref name="element"/> on the card: itself, or the sleeper in a bed.</summary>
    private static bool Shows(NarrativeAnchor anchor, Element element)
        => ElementKinds.ElementOf(anchor) is { } shown
        && (ReferenceEquals(shown, element)
            || shown is SleepingNpcPointOfInterest sleeping && ReferenceEquals(sleeping.Sleeper, element));

    /// <summary>A person no longer alive is not looked at: their body is, if it came in with them.</summary>
    private static bool IsGone(Element element) => element is SceneNpc { IsAlive: false };

    /// <summary>The order the things that came in are looked at in: an enemy, whoever came for the member, whoever the hour brought, a body.</summary>
    private int Urgency(Appearance seen)
        => seen.Element is SceneNpc npc && ElementKinds.IsHostile(npc, _active) ? 0
         : seen.How switch { Came.ForMe => 1, Came.WithTheHour => 2, _ => 3 };

    /// <summary>
    /// What the look adds to the account of the thing: why it is there now. It is what stood on the
    /// map in place of an observation when nothing was looked at.
    /// </summary>
    private string WhyHere(Appearance seen, NarrativeAnchor anchor) => seen.Element switch
    {
        CorpsePointOfInterest => NeutralNarration.JustFallen(),
        SceneNpc npc when seen.How == Came.ForMe
            => ElementKinds.IsHostile(npc, _active) ? NeutralNarration.ArrivalEnemyCaution()
             : _scene.FoundWaitingBy.Contains(npc.Id) ? NeutralNarration.ArrivalHouseholder()
             : NeutralNarration.ArrivalWitnessNotice(),
        // Somebody the hour brought to their bed is seen asleep in it.
        _ when ElementKinds.ElementOf(anchor) is SleepingNpcPointOfInterest => NeutralNarration.CameToBed(),
        SceneNpc npc => ElementKinds.IsHostile(npc, _active) ? NeutralNarration.ArrivalHostile() : NeutralNarration.JustCameIn(),
        _ => NeutralNarration.JustCameIn(),
    };
}
