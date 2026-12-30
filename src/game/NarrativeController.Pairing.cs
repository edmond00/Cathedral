using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Fit;
using Cathedral.Game.Narrative.Rules;
using Cathedral.Game.Narrative.Rules.Choice;
using Cathedral.Game.Narrative.Tree;
using Cathedral.Game.Scene;
using Cathedral.Game.Scene.Verbs;

namespace Cathedral.Game;

// Who does what, settled before the click: which mind looks at each thing, which thinks of each act
// a thing affords, which three may carry a thought out, and which three things carried may serve
// an act. Nothing here asks a model anything: it is the fit (Fit, MindPairing), the coded rules
// above it (MindRules) and the tool tables (ToolFit), read off the scene as it stands.
//
// Every answer is kept until the trees, the pool or the scene change (CheckPairings), so the map
// can ask for all of it every frame.
public partial class NarrativeController
{
    /// <summary>How many means a thought leaves beside it, and how many implements an act.</summary>
    private const int MeansShown = 3;
    private const int ToolsShown = 3;

    /// <summary>
    /// Whether the fit's verdicts stand: a mind may turn from a thing, an act may go unthought, a
    /// means may be unwilling. Not in the two opening phases, where everything asked is the only
    /// way onward — and not under <c>--playground</c>, whose scripts count on every step being
    /// taken, unless <c>--fit</c> asks for the game's own answers. The pairings themselves (which
    /// mind stands on which symbol) are the fit's in every mode, and so is every coded rule.
    /// </summary>
    private bool FitDecides => !InOpeningPhase && (!PlaygroundMode.IsActive || Config.Debug.FitDecides);

    /// <summary>The minds that may carry an act out.</summary>
    private List<ModusMentis> ActionMinds => _active.GetActionModiMentis();

    /// <summary>
    /// The minds a means is ranked among: in the childhood the reminescence is the last resort
    /// (<see cref="LastResort"/>).
    /// </summary>
    private List<ModusMentis> MeansCandidates => LastResort(ActionMinds);

    /// <summary>
    /// In the childhood the reminescence is the run's first mind and, until the memories teach
    /// others, its only one: it observes, thinks and acts so that the phase can go on at all. Once
    /// another mind that thinks (or acts) is held and can be carried, that one is asked in its
    /// place, and the reminescence thinks or acts again only while no other can — the developer's
    /// ask (December 2026). It keeps its ordinary place for observation, which this is never
    /// applied to. Outside the childhood the list is as it was.
    /// </summary>
    private List<ModusMentis> LastResort(List<ModusMentis> minds)
    {
        if (_scene.Phase != NarrationPhase.ChildhoodReminescence) return minds;
        var others = minds.Where(m => m is not Narrative.ModiMentis.ChildhoodReminescenceModusMentis && !IsBroken(m)).ToList();
        return others.Count > 0 ? others : minds;
    }

    // ── What is kept ─────────────────────────────────────────────────────────

    private readonly Dictionary<NarrativeAnchor, Pairing> _looks = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<object> _lookGroups = new();
    private readonly Dictionary<ThoughtNode, List<ThinkOffer>> _offers = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<ThoughtNode, IReadOnlyList<StubSymbol>> _stubs = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<ThoughtNode, List<ThinkOffer>> _willOffers = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<NarrativeAnchor, bool> _wanted = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<ThoughtNode, IReadOnlyList<MeansSymbol>> _meansShelves = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<ThoughtNode, IReadOnlyList<ToolSymbol>> _toolShelves = new(ReferenceEqualityComparer.Instance);
    private (PartyMember? Who, Guid Where, TimePeriod When, int Nodes, int Noetic, int Proposed, int Refused, int Carried) _pairedFor;

    /// <summary>Every pairing is worked out again: the scene, the trees or the body changed.</summary>
    private void ForgetPairings()
    {
        _looks.Clear();
        _lookGroups.Clear();
        _offers.Clear();
        _stubs.Clear();
        _willOffers.Clear();
        _wanted.Clear();
        _meansShelves.Clear();
        _toolShelves.Clear();
    }

    /// <summary>
    /// Forgets the pairings when anything they were read from has moved: who is played and where,
    /// the hour, a node more or less on the trees, a point spent, an act proposed or withdrawn, a
    /// look refused, a thing picked up or put down. Cheap enough to ask before every reading.
    /// </summary>
    private void CheckPairings()
    {
        // A frame being read checked them as it began, and nothing it reads moves until it ends.
        if (Reading) return;
        var now = (_active, _pov.Where.Id, Period, Mind.AllNodes.Count(), Mind.Noetic, Mind.Proposals.Count,
                   Mind.RefusedLooks.Count, _active.GetAllItems().Count());
        if (now.Equals(_pairedFor)) return;
        _pairedFor = now;
        ForgetPairings();
    }

    // ── Looking ──────────────────────────────────────────────────────────────

    /// <summary>
    /// What a refused look is remembered under: a way's key (one way from either end), the two
    /// areas of a way with no line, else the element itself.
    /// </summary>
    private object LookKey(Area from, NarrativeAnchor anchor)
        => WayKeyOf(from, anchor) is { } way ? way
         : anchor is SyntheticAreaObservationObject { Area: var to } ? $"view|{from.Id}|{to.Id}"
         : (object?)ElementKinds.ElementOf(anchor) ?? anchor;

    /// <summary>The mind that turned from this, when one did: nothing looks at it again this visit.</summary>
    private ModusMentis? RefusedLook(Area from, NarrativeAnchor anchor)
        => Mind.RefusedLooks.TryGetValue(LookKey(from, anchor), out var mind) ? mind : null;

    /// <summary>
    /// The mind that stands on <paramref name="anchor"/>'s symbol, seen from <paramref name="from"/>:
    /// the one a click would ask to look at it. Null when no mind of this body observes at all.
    /// </summary>
    private Pairing? LookOf(Area from, NarrativeAnchor anchor)
    {
        CheckPairings();
        if (_lookGroups.Add(from.Id))
        {
            // Everything of the area, looked at already or not, so that a pairing does not move
            // when its neighbour is observed; and every way looked at from here.
            var things = Unobserved(from, all: true).Select(u => u.Anchor).ToList();
            things.AddRange(_frameSides.Values.Where(s => s.From.Id == from.Id).Select(s => s.Anchor));
            PairLooks(things);
        }
        return _looks.TryGetValue(anchor, out var pairing) ? pairing : null;
    }

    /// <summary>The same for what a container holds, by its place among <see cref="ContentsOf"/>.</summary>
    private Pairing? LookOf(ThoughtNode container, NarrativeAnchor part)
    {
        CheckPairings();
        if (_lookGroups.Add(container) && Locate(container) is { } held)
            PairLooks(AllContentsOf(container));
        return _looks.TryGetValue(part, out var pairing) ? pairing : null;
    }

    /// <summary>
    /// Pairs one group of things with the observing minds (<see cref="MindPairing.Assign{T}"/>): the
    /// best mind for each, a mind left with nothing taking from one with several. What a mind wants
    /// (<see cref="ModusMentis.Will"/>) has no part in it: a will shows once the thing is observed.
    /// </summary>
    private void PairLooks(IReadOnlyList<NarrativeAnchor> things)
    {
        var paired = MindPairing.Assign(things, ObservingMinds,
            (mind, thing) => ElementKinds.ElementOf(thing) is { } element ? LookPairing(mind, element) : null);
        foreach (var (thing, pairing) in paired) _looks[thing] = pairing;
    }

    /// <summary>A mind's standing toward a thing: the fit, a speaker's bent for a person, and nothing for a mind the body cannot carry.</summary>
    private Pairing LookPairing(ModusMentis mind, Element thing)
    {
        var pairing = MindRules.Look(mind, thing)!.Value;
        return IsBroken(mind) ? pairing with { Standing = Standing.Barred } : pairing;
    }

    /// <summary>
    /// Whether <paramref name="mind"/> looks at <paramref name="anchor"/>. Asked on the click, of the
    /// mind the symbol showed — or of the one a script named in its place.
    /// </summary>
    private bool DecideLook(ModusMentis mind, NarrativeAnchor anchor)
    {
        if (InOpeningPhase) return true;
        if (ElementKinds.ElementOf(anchor) is not { } element) return true;
        var pairing = LookPairing(mind, element);
        // A speaking mind never turns from a person.
        if (pairing.Standing == Standing.Favoured) return true;
        if (Config.Debug.RefuseFocus) return false;
        return !FitDecides || MindRules.Looks(pairing);
    }

    // ── Thinking ─────────────────────────────────────────────────────────────

    /// <summary>
    /// One act an observed element affords, with the mind that would think of it — and, when it is a
    /// will that wants it, the course the act is the first step of. A mind may bear both functions, so
    /// it is the course, not the mind, that tells a will's offer from a thinker's.
    /// </summary>
    private sealed record ThinkOffer(VerbAction Act, Pairing Pair, ActionPath? Way)
    {
        public bool ByWill => Way != null;
    }

    /// <summary>The act as it is thought of: a will's wait is settled on the hour its way needs.</summary>
    private static VerbAction Settled(ThinkOffer offer)
        => offer.Way is { First: { Settled: { } until } first } && ActionPathPlanner.SameAction(first.Action, offer.Act)
           && offer.Act.Verb.Settle(offer.Act, until) is { } settled ? settled : offer.Act;

    /// <summary>
    /// Whether an act that succeeded may be thought of again in the same visit. Going somewhere and
    /// letting the hours pass are never done for good, and a place could be left with no way on
    /// without them. Of the rest, these are afforded again only because what they settled has come
    /// undone: somebody fought and still standing, an enemy made anew, a sleeper asleep again, a question
    /// of history somebody would not answer.
    /// </summary>
    private static bool Recurs(Verb verb)
        => ActionPathPlanner.IsTransit(verb)
           || verb is VoyageTowardVerb or AttackVerb or ReconcileVerb or WakeUpVerb or AskOfHistoryVerb;

    /// <summary>
    /// The acts <paramref name="element"/> affords now that a thinking mind would think of, the best
    /// pairing first. An act a will wants is the will's (<see cref="WillOffersOf"/>) and no thinking
    /// mind's: an act is proposed once. An act already thought of is not offered again, nor is one that has already
    /// succeeded on this element (<see cref="ThoughtNode.IsAccomplished"/>): its mind goes on to the
    /// next thing it is drawn to, where it used to come back to its favourite for ever and
    /// whatever ranked second was never seen. What is worth repeating is a routine. One no thinking mind is
    /// drawn to is not offered at all — a mind does not think of what it does not want to do.
    /// </summary>
    private IReadOnlyList<ThinkOffer> OffersOf(ThoughtNode element)
    {
        CheckPairings();
        if (_offers.TryGetValue(element, out var known)) return known;
        var offers = new List<ThinkOffer>();
        _offers[element] = offers;
        if (element.Element == null || Locate(element) is not { } at) return offers;

        var pov = new PoV(at.Where, Period);
        var means = ActionMinds;
        var confrontation = ConfrontationOf(Mind);
        // Confronted, nothing counts as done: a second confrontation must find its answers again.
        var accomplished = confrontation != null ? new List<VerbAction>()
            : element.SelfAndDescendants().Where(n => n.IsAccomplished)
                     .Select(n => n.Action!.PreselectedOutcome).Where(a => !Recurs(a.Verb)).ToList();
        var acts = ActsToProposeOn(at.Anchor, confrontation)
            .Where(g => !accomplished.Any(a => ActionProposalLedger.Same(a, g))).ToList();
        if (acts.Count == 0) return offers;

        var about = ElementAspects.Of(element.Element);
        var memo = MemoOf(element);

        // The wills first: what one of them wants here is taken off the list the thinkers share.
        var wanted = _willOffers[element] = WillClaims(acts, pov, about, memo);
        // A hidden act is a will's or nobody's: what no will claimed of them is not thought of at all.
        acts.RemoveAll(a => a.Verb.OnlyByWill || wanted.Any(w => ReferenceEquals(w.Act, a)));
        if (acts.Count == 0) return offers;

        // A mind the body cannot carry thinks of nothing. Nor, here, does a mind whose thought on
        // this element is still open, or that was refused every means for one; and while the
        // element affords nothing new, only the minds already shown a `?` on it are paired, so the
        // acts a thought leaves go to those and the row of `?` shrinks (ThinkersOf).
        var busy = OpenThinkers(element);
        bool fresh = acts.Any(a => !memo.Acts.Contains(ActionProposalLedger.KeyOf(a)));
        var minds = LastResort(ThinkingMinds).Where(m => !IsBroken(m) && !busy.Contains(m) && !memo.Refused.Contains(m)
                                          && (fresh || memo.Shown.Count == 0 || memo.Shown.Contains(m))).ToList();
        var standings = minds.ToDictionary(m => m, m => InOpeningPhase
            ? acts.ToDictionary(a => a, _ => Standing.Open)
            : MindRules.ThinkStandings(m, acts, _scene, pov, _active, means));

        var paired = MindPairing.Assign(acts, minds,
            (mind, act) => new Pairing(mind, Fit.Think(mind, act.Verb, about), standings[mind][act]));

        foreach (var act in acts)
        {
            if (!paired.TryGetValue(act, out var pairing)) continue;
            // An act keeps the mind it was first shown with while that mind is free, so a `?` stays
            // where it was until its mind has thought — re-paired, a mind lost its act to another and
            // its `?` went, to come back a thought later.
            var key = ActionProposalLedger.KeyOf(act);
            if (memo.Owner.TryGetValue(key, out var owner) && !ReferenceEquals(owner, pairing.Mind)
                && standings.TryGetValue(owner, out var ownStandings) && ownStandings.TryGetValue(act, out var standing))
                pairing = new Pairing(owner, Fit.Think(owner, act.Verb, about), standing);
            memo.Owner[key] = pairing.Mind;
            // What a rule bars is barred in every mode; what the fit leaves unthought is left so
            // only where the fit decides.
            bool thought = FitDecides ? MindRules.Thinks(pairing) : pairing.Standing != Standing.Barred;
            if (thought) offers.Add(new ThinkOffer(act, pairing, null));
        }
        offers.Sort((a, b) => a.Pair.Beats(b.Pair) ? -1 : b.Pair.Beats(a.Pair) ? 1 : 0);
        return offers;
    }

    /// <summary>
    /// The acts <paramref name="anchor"/> affords that nobody has thought of yet. Confronted, only
    /// what answers the confronter — unless a discreet means is held.
    /// </summary>
    private IEnumerable<VerbAction> ActsToProposeOn(NarrativeAnchor anchor, Confrontation? confrontation)
    {
        bool anyAct = confrontation == null || ActionMinds.Any(m => m.ActsDiscretely);
        return GoalsOf(anchor).Where(g => g.Verb is not IgnoreVerb && !Mind.Proposals.WasProposed(g)
                                          && (anyAct || ConfrontedOffersOnlyAnswersRule.Answers(g.Verb, confrontation!)));
    }

    /// <summary>
    /// Whether <paramref name="anchor"/>, not observed yet and standing where the played member is,
    /// would show a <c>!</c> once it is: a will's course begins on it. Told under the pointer and
    /// nowhere else (<see cref="MapFrame.Wanted"/>, <see cref="LabelFor"/>), and never which will: it
    /// is a hint to the player, and the pairing, the look and its text know nothing of it.
    /// </summary>
    private bool WantedAt(NarrativeAnchor anchor)
    {
        CheckPairings();
        if (_wanted.TryGetValue(anchor, out bool known)) return known;
        return _wanted[anchor] = ElementKinds.ElementOf(anchor) is { } element
            && WillClaims(ActsToProposeOn(anchor, ConfrontationOf(Mind)).ToList(), new PoV(_pov.Where, Period),
                          ElementAspects.Of(element), new ThinkMemo()).Count > 0;
    }

    /// <summary>The same for a symbol of a card's frame: a thing of its tray, or a way on its line.</summary>
    private bool WantedAt(MapSymbol symbol) => symbol switch
    {
        TraySymbol { Spent: false } tray when tray.Area.Id == _pov.Where.Id => WantedAt(tray.Anchor),
        WaySymbol way when _frameWays.TryGetValue(way.Key, out var side) && side.From.Id == _pov.Where.Id => WantedAt(side.Anchor),
        _ => false,
    };

    /// <summary>
    /// What the wills held want of <paramref name="element"/> now: each act with the one will it is
    /// offered by, a mind's own offers in the order it would come to them.
    /// </summary>
    private IReadOnlyList<ThinkOffer> WillOffersOf(ThoughtNode element)
    {
        OffersOf(element);
        return _willOffers.TryGetValue(element, out var wanted) ? wanted : Array.Empty<ThinkOffer>();
    }

    /// <summary>
    /// Every act of <paramref name="acts"/> that begins a will's course here. Two wills may want the
    /// same step: the one with the shorter way claims first, so a will whose goal is this very act is
    /// not beaten to it by one passing through; then the one more drawn to it.
    /// </summary>
    private List<ThinkOffer> WillClaims(List<VerbAction> acts, PoV pov, AspectProfile about, ThinkMemo memo)
    {
        if (_scene.Phase != NarrationPhase.Exploration) return new();
        var claims = _active.GetWillModiMentis().Where(w => !IsBroken(w) && !memo.RefusedWills.Contains(w))
            .Select(w => WantsOf(w, acts, pov, about)).Where(c => c.Count > 0)
            .OrderBy(c => c.Min(o => o.Way!.Steps.Count)).ThenByDescending(c => c.Max(o => o.Pair.Fit)).ToList();
        var taken = new HashSet<VerbAction>(ReferenceEqualityComparer.Instance);
        return claims.SelectMany(c => c).Where(o => taken.Add(o.Act)).ToList();
    }

    /// <summary>
    /// What <paramref name="will"/> would propose here: the first step of each of its courses that
    /// begins on this element, in the area it stands in — one course a target
    /// (<see cref="WillPriority.CoursesFrom"/>), the one it is most drawn to first. A step already
    /// thought of (a wait on the hour its course needs included) is not thought of again: the course
    /// is the same until the scene changes.
    /// </summary>
    private List<ThinkOffer> WantsOf(ModusMentis will, List<VerbAction> acts, PoV pov, AspectProfile about)
    {
        var wants = new List<ThinkOffer>();
        foreach (var course in WillPriority.CoursesFrom(will, _scene, pov, _active, pov.Where))
        {
            if (Mind.Proposals.WasProposed(course.First.SettledAction)) continue;
            if (acts.FirstOrDefault(a => ActionPathPlanner.SameAction(a, course.First.Action)) is not { } step) continue;
            if (wants.Any(w => ReferenceEquals(w.Act, step))) continue;
            wants.Add(new ThinkOffer(step, new Pairing(will, Fit.Think(will, step.Verb, about), Standing.Favoured), course));
        }
        return wants.OrderByDescending(w => w.Pair.Fit).ToList();
    }

    /// <summary>
    /// The offer a click on <paramref name="mind"/>'s <c>?</c> comes to: its best. A script's goal
    /// pin (<c>--goal-only</c>, <c>goal</c>) names the act instead — this mind's own offer of it,
    /// or any act of that verb the element affords, thought of by this mind all the same.
    /// </summary>
    private ThinkOffer? PickOffer(ThoughtNode element, ModusMentis mind)
    {
        var offers = OffersOf(element);
        var wanted = Config.Debug.GoalOnly;
        if (!string.IsNullOrWhiteSpace(wanted) && Locate(element) is { } at)
        {
            bool Named(VerbAction a) => string.Equals(a.Verb.VerbId, wanted, StringComparison.OrdinalIgnoreCase);
            if (offers.FirstOrDefault(o => ReferenceEquals(o.Pair.Mind, mind) && Named(o.Act)) is { } own) return own;
            // Another mind's offer, thought of by this one: a will's course and its hour stay that will's.
            if (offers.Concat(WillOffersOf(element)).FirstOrDefault(o => Named(o.Act)) is { } others)
                return others with { Pair = others.Pair with { Mind = mind }, Way = null };
            if (GoalsOf(at.Anchor).FirstOrDefault(a => Named(a) && !a.Verb.OnlyByWill && !Mind.Proposals.WasProposed(a)) is { } afforded)
                return new ThinkOffer(afforded, new Pairing(mind, 0), null);
            DebugFlagAudit.Miss("--goal-only", wanted, $"what {NameOf(element)} affords");
        }
        if (offers.FirstOrDefault(o => ReferenceEquals(o.Pair.Mind, mind)) is { } best) return best;
        // A mind a script named in place of the one on the symbol thinks of the best there is.
        // With none, what a will claimed: the script says "think" of an act that has only a `!`.
        var any = offers.Count > 0 ? offers[0] : WillOffersOf(element).FirstOrDefault();
        return any == null ? null : any with { Pair = any.Pair with { Mind = mind }, Way = null };
    }

    /// <summary>
    /// The offer a click on <paramref name="will"/>'s mark comes to: the act it wants here, the one
    /// a script's goal pin names when it wants several. A will a script named in place of the one that
    /// claimed the step wants it all the same.
    /// </summary>
    private ThinkOffer? PickWant(ThoughtNode element, ModusMentis will)
    {
        var own = WillOffersOf(element).Where(o => ReferenceEquals(o.Pair.Mind, will)).ToList();
        if (own.Count == 0 && Locate(element) is { } at)
            own = WantsOf(will, GoalsOf(at.Anchor).ToList(), _pov, ElementAspects.Of(element.Element!));
        return own.FirstOrDefault(o => string.Equals(o.Act.Verb.VerbId, Config.Debug.GoalOnly, StringComparison.OrdinalIgnoreCase))
               ?? own.FirstOrDefault();
    }

    /// <summary>
    /// The stubs of an observed element: one <c>!</c> for each will it begins a course of, one
    /// <c>?</c> for each mind that would think of something else it affords, and one speech mark for
    /// each companion within hearing. A mind that both wants and thinks may have one of each.
    /// </summary>
    private IReadOnlyList<StubSymbol> StubsOf(ThoughtNode element)
    {
        CheckPairings();
        if (_stubs.TryGetValue(element, out var known)) return known;
        var stubs = new List<StubSymbol>();
        _stubs[element] = stubs;
        if (element.Kind != ThoughtNodeKind.Element) return stubs;

        foreach (var will in WillOffersOf(element).Select(o => o.Pair.Mind).Distinct())
            stubs.Add(new StubSymbol(element, StubKind.Will, will));
        foreach (var mind in ThinkersOf(element))
            stubs.Add(new StubSymbol(element, StubKind.Think, mind));

        if (Exploring && element.Element != null && SpeakerOf(element.Element) is { } speaker)
            foreach (var listener in WithinSpeech())
            {
                // Told once is told: the same element is not offered to the same listener again.
                if (element.Children.Any(c => c.Kind == ThoughtNodeKind.Speech && ReferenceEquals(c.Listener, listener)))
                    continue;
                stubs.Add(new StubSymbol(element, StubKind.Speak, speaker, listener));
            }
        return stubs;
    }

    /// <summary>
    /// What the <c>?</c> of an element have been: the minds shown one, the acts already afforded
    /// when they were, and the minds that thought and were refused every means (<see cref="ThinkersOf"/>).
    /// </summary>
    private sealed class ThinkMemo
    {
        public readonly HashSet<ModusMentis> Shown = new(ReferenceEqualityComparer.Instance);
        public readonly HashSet<ModusMentis> Refused = new(ReferenceEqualityComparer.Instance);
        /// <summary>The wills whose want here no means of the body could serve.</summary>
        public readonly HashSet<ModusMentis> RefusedWills = new(ReferenceEqualityComparer.Instance);
        public readonly HashSet<(string, Cathedral.Game.Scene.Element?, object?)> Acts = new();
        /// <summary>The mind each act was last paired with.</summary>
        public readonly Dictionary<(string, Cathedral.Game.Scene.Element?, object?), ModusMentis> Owner = new();
    }

    private readonly Dictionary<ThoughtNode, ThinkMemo> _thinkMemo = new(ReferenceEqualityComparer.Instance);

    private ThinkMemo MemoOf(ThoughtNode element)
        => _thinkMemo.TryGetValue(element, out var memo) ? memo : _thinkMemo[element] = new ThinkMemo();

    /// <summary>
    /// The minds with a <c>?</c> on <paramref name="element"/>: one thought each at a time. Every
    /// thought takes an act off the list and the rest are paired again, which used to hand the
    /// mind that had just thought another act and a mind never shown a <c>?</c> the act it gave up,
    /// so the row never shrank as it was spent. Now a mind with a thought still open on the element
    /// has no <c>?</c> there until that thought is done with (its act carried out, or lapsed); a mind
    /// shown none takes one only for an act the element did not afford before (a conversation that
    /// opened something new); a mind that thought and had no means for it is spent on it. A will is
    /// none of this: it has its mark whenever a course of its begins here that it has not yet
    /// thought of (<see cref="WillOffersOf"/>; the ledger keeps it to each step once).
    /// </summary>
    private IEnumerable<ModusMentis> ThinkersOf(ThoughtNode element)
    {
        var memo = MemoOf(element);
        var offers = OffersOf(element);
        foreach (var offer in offers)
            if (memo.Acts.Add(ActionProposalLedger.KeyOf(offer.Act)))
                memo.Shown.Add(offer.Pair.Mind);
        var open = OpenThinkers(element);
        return offers.Select(o => o.Pair.Mind).Distinct()
                     .Where(m => memo.Shown.Contains(m) && !open.Contains(m) && !memo.Refused.Contains(m));
    }

    /// <summary>
    /// The minds with a thought on <paramref name="element"/> not yet done with. What a mind wanted
    /// here (<see cref="ThoughtNode.ByWill"/>) does not keep it from thinking of something else.
    /// </summary>
    private HashSet<ModusMentis> OpenThinkers(ThoughtNode element)
        => element.Children
            .Where(c => c.Kind == ThoughtNodeKind.Thought && c.About != null && !c.Closed && c.Mind != null && !c.ByWill)
            .Select(c => c.Mind!).ToHashSet<ModusMentis>(ReferenceEqualityComparer.Instance);

    /// <summary>The speaking mind that would tell of a thing: the one most drawn to it, one the body can carry first.</summary>
    private ModusMentis? SpeakerOf(Element thing)
        => _active.GetSpeakingModiMentis()
               .OrderBy(m => IsBroken(m) ? 1 : 0)
               .ThenByDescending(m => Fit.Observe(m, thing))
               .ThenBy(m => m.ModusMentisId, StringComparer.Ordinal)
               .FirstOrDefault();

    // ── Carrying out ─────────────────────────────────────────────────────────

    /// <summary>
    /// What stands between a means and an act before the fit is asked: the rules of choice (a
    /// refusal imposed, or none left to it) and the rules of action that would refuse it on the
    /// click as things stand — a witness in sight of a means that is not discreet, a faculty the
    /// body cannot carry. A missing implement is not one of them: the act is then offered, and only
    /// an implement leads on.
    /// </summary>
    private sealed record MeansVerdict(MeansRuling Ruling, ActionRuleResult? Rule, ParsedNarrativeAction Probe)
    {
        public Standing Standing => Rule != null ? Standing.Barred : Ruling.Standing;
    }

    private MeansVerdict VerdictOf(ModusMentis means, ModusMentis thinker, VerbAction act, Area where)
    {
        var probe = new ParsedNarrativeAction
        {
            ActionModusMentisId = means.ModusMentisId,
            ActionModusMentis   = means,
            ThinkingModusMentis = thinker,
            PreselectedOutcome  = act,
            NeutralActionText   = act.ToNaturalLanguageString(),
            DisplayText         = act.ToNaturalLanguageString(),
        };
        if (InOpeningPhase) return new(new MeansRuling(Standing.Favoured, NeverRefuses: true, Reason: null), null, probe);
        var ruling = MindRules.Means(means, act, _scene, new PoV(where, Period), _active);
        var rule = ActionRulesChecker.Probe(BuildActionRuleContext(probe, where));
        return new(ruling, rule.Passed ? null : rule, probe);
    }

    /// <summary>
    /// The means a thought leaves beside it: the three best fitted to carry <paramref name="act"/>
    /// out, one the rules favour ahead of one they leave open, and one they bar last — the best
    /// fit can still be a bad one, and says so when asked. A script's pin (<c>--means-only</c>,
    /// <c>means</c>) puts the named means first, the ranked others after it.
    /// </summary>
    private List<ModusMentis> RankMeans(VerbAction act, ModusMentis thinker, Area where, AspectProfile about)
    {
        var pool = MindRules.MeansPool(act, MeansCandidates);
        var wanted = Config.Debug.MeansOnly;
        ModusMentis? named = null;
        if (!string.IsNullOrWhiteSpace(wanted))
        {
            named = ActionMinds.FirstOrDefault(m => string.Equals(m.ModusMentisId, wanted, StringComparison.OrdinalIgnoreCase));
            if (named == null) DebugFlagAudit.Miss("--means-only", wanted, $"all {ActionMinds.Count} action modi mentis");
        }
        var ranked = MindPairing.Best(pool,
            m => new Pairing(m, Fit.Act(m, act.Verb, about), VerdictOf(m, thinker, act, where).Standing),
            MeansShown).Select(p => p.Mind).ToList();
        // A script's pin comes first; the ranked rest stay behind it, so a refusal still leaves
        // another means to ask.
        if (named is { } first)
        {
            ranked.Remove(first);
            ranked.Insert(0, first);
            if (ranked.Count > MeansShown) ranked.RemoveAt(ranked.Count - 1);
        }
        return ranked;
    }

    /// <summary>
    /// How willingly <paramref name="means"/> takes the act on, once no rule has refused it: the
    /// fit's answer — or, where the fit does not decide, willing unless a script says otherwise
    /// (<c>--refuse-means</c>, <c>--willingness</c>).
    /// </summary>
    private (Willingness Willingness, string? Reason) WillingnessOf(ModusMentis means, VerbAction act, AspectProfile about, MeansRuling ruling)
    {
        if (InOpeningPhase) return (Willingness.Willing, null);
        if (ruling.Standing == Standing.Barred) return (Willingness.Unwilling, ruling.Reason);
        if (Config.Debug.RefuseMeans > 0 && !ruling.NeverRefuses)
        {
            Config.Debug.RefuseMeans--;
            Console.WriteLine($"NarrativeController: --refuse-means: {means.DisplayName} refuses ({Config.Debug.RefuseMeans} left)");
            return (Willingness.Unwilling, null);
        }
        if (Config.Debug.WillingnessOverride is { } forced and not Willingness.Unwilling) return (forced, null);
        if (!FitDecides) return (Willingness.Willing, null);
        return MindRules.WillingnessOf(means, act, about, ruling);
    }

    /// <summary>
    /// Where the act a thought is about is afforded now, and as what: the scene makes its acts
    /// afresh, so it is found again by what it is. A way's act is good from one end only, and is
    /// looked for at the end the element is seen from and then at the other. Null once the world
    /// no longer allows it.
    /// </summary>
    private (VerbAction Act, Area Where)? ActOf(ThoughtNode thought)
    {
        if (thought.About is not { } about) return null;
        var root = thought.ElementNode;
        if (Locate(root) is not { } at) return null;
        if (Afforded(at.Anchor, about) is { } here) return (here, at.Where);
        if (EndsOf(root) is { } ends)
        {
            var other = at.Where.Id == ends.Near.Id ? ends.Far : ends.Near;
            if (WayAnchor(root, other) is { } there && Afforded(there, about) is { } across) return (across, other);
        }
        return null;
    }

    /// <summary>
    /// <paramref name="act"/> among what <paramref name="anchor"/> affords now. An act settled on
    /// an hour (a will's wait) is itself while the plain act it was settled from is still afforded.
    /// </summary>
    private static VerbAction? Afforded(NarrativeAnchor anchor, VerbAction act)
    {
        foreach (var goal in GoalsOf(anchor))
            if (ActionProposalLedger.Same(goal, act)) return goal;
        if (act.Variant != null)
            foreach (var goal in GoalsOf(anchor))
                if (goal.Variant == null && goal.Verb.VerbId == act.Verb.VerbId && ReferenceEquals(goal.Target, act.Target)) return act;
        return null;
    }

    /// <summary>
    /// The means still to be asked beside a thought: those it was written with, less those asked,
    /// while the act is still to be done and the world still allows it.
    /// </summary>
    private IReadOnlyList<MeansSymbol> MeansOf(ThoughtNode thought)
    {
        if (thought.Kind != ThoughtNodeKind.Thought || thought.About == null || thought.Closed) return Array.Empty<MeansSymbol>();
        CheckPairings();
        if (_meansShelves.TryGetValue(thought, out var known)) return known;
        IReadOnlyList<MeansSymbol> shelf = ActOf(thought) == null
            ? Array.Empty<MeansSymbol>()
            : thought.Means.Where(m => !thought.MeansAsked.Contains(m)).Select(m => new MeansSymbol(thought, m)).ToList();
        return _meansShelves[thought] = shelf;
    }

    // ── Implements ───────────────────────────────────────────────────────────

    /// <summary>
    /// Whether <paramref name="item"/> serves <paramref name="verb"/> in these hands, and how it
    /// fails when it does not: the gates that need no judgement first (no skill of the hands at
    /// all, a weapon's medium, a thing made for this work or for other work, a verb no implement
    /// helps), then what the thing can do against what the act needs (<see cref="ToolFit"/>) — a
    /// thing apt for it serves any trained hand, a proper one a practised hand, a makeshift one
    /// only a master's.
    /// </summary>
    private (bool Serves, ToolFailureKind Failure) ToolVerdict(Verb verb, VerbAction act, Item item)
    {
        var proficiency = ToolUsageProficiencyStat.Of(_active);
        var gate = ToolCombinationRules.Resolve(verb, item, proficiency, wieldable: _active.CanWieldInSomeHand(item), view: act);
        switch (gate)
        {
            case ToolCombinationGate.MadeForIt:     return (true, ToolFailureKind.None);
            case ToolCombinationGate.NoProficiency: return (false, ToolFailureKind.NoProficiency);
            case ToolCombinationGate.NotItsPurpose: return (false, ToolFailureKind.NotItsPurpose);
            case ToolCombinationGate.ExcludedVerb:  return (false, ToolFailureKind.Senseless);
            case ToolCombinationGate.NotAWeapon:    return (false, ToolFailureKind.NotAWeapon);
            case ToolCombinationGate.TooHeavy:      return (false, ToolFailureKind.TooHeavy);
        }
        var degree = ToolFit.Degree(verb, item);
        if (ToolCombinationRules.RequiredFor(degree) is not { } required) return (false, ToolFailureKind.WrongTool);
        return proficiency >= required ? (true, ToolFailureKind.None) : (false, ToolFailureKind.BeyondSkill);
    }

    /// <summary>
    /// The implements beside a waiting act, or growing from the refusal of an act that cannot be done
    /// bare-handed (<see cref="ThoughtNode.IsAwaitingTool"/>): of the things carried, the three best fitted to it —
    /// one made for the work first, then by what it can do — less those already reached for. A
    /// thing plainly not for this (made for other work, no weapon where a weapon is wanted, too
    /// heavy) is not offered; one that could serve hands better trained is, and is refused. When
    /// nothing carried fits an act that cannot be done bare-handed, the best there is stands
    /// there all the same, so that the refusal says what is missing.
    /// </summary>
    private IReadOnlyList<ToolSymbol> ToolsOf(ThoughtNode act)
    {
        if (!act.OffersTools || InOpeningPhase || act.Action is not { CombinedItem: null } action) return Array.Empty<ToolSymbol>();
        CheckPairings();
        if (_toolShelves.TryGetValue(act, out var known)) return known;

        var verb = action.Verb;
        var goal = action.PreselectedOutcome;
        var ranked = GetCombinableItems()
            .GroupBy(i => i.ItemId).Select(g => g.First())
            .Where(i => !act.ToolsTried.Contains(i))
            .Select(i => (Item: i, Verdict: ToolVerdict(verb, goal, i), Made: ToolCombinationRules.IsMadeFor(verb, i, goal)
                                                                             || (verb.UsesFightingMedium && i is Cathedral.Fight.IWeaponItem),
                          Score: ToolFit.Score(verb, i)))
            .Where(t => t.Verdict.Failure is ToolFailureKind.None or ToolFailureKind.NoProficiency
                                          or ToolFailureKind.BeyondSkill or ToolFailureKind.WrongTool)
            .OrderByDescending(t => t.Made).ThenByDescending(t => t.Score).ThenBy(t => t.Item.ItemId, StringComparer.Ordinal)
            .ToList();
        var fitting = ranked.Where(t => t.Made || ToolFit.DegreeOf(t.Score) != ToolDegree.Useless).ToList();
        if (fitting.Count == 0 && action.NeedsTool) fitting = ranked;
        IReadOnlyList<ToolSymbol> shelf = fitting.Take(ToolsShown).Select(t => new ToolSymbol(act, t.Item)).ToList();
        return _toolShelves[act] = shelf;
    }
}
