using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cathedral.Audio;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Fit;
using Cathedral.Game.Narrative.Preview;
using Cathedral.Game.Narrative.Rules;
using Cathedral.Game.Narrative.Tree;
using Cathedral.Game.Scene;
using Cathedral.Game.Scene.Building;

namespace Cathedral.Game;

// The steps a mind takes before any roll: looking at an element, thinking of an act it affords,
// taking that act on, and speaking of an element to a companion. Which mind takes each step is on
// the symbol clicked (NarrativeController.Pairing); every step is one text and one noetic point.
public partial class NarrativeController
{
    /// <summary>The minds the played member looks with, and thinks with.</summary>
    private List<ModusMentis> ObservingMinds => Askable(_active.GetObservationModiMentis());
    private List<ModusMentis> ThinkingMinds  => Askable(_active.GetThinkingModiMentis());

    /// <summary>
    /// While the childhood comes back a will is not asked: a will looks and thinks only toward what
    /// it wants in a place, and a memory is no place. The reminescence's own mind and any other
    /// that observes or thinks answer.
    /// </summary>
    private List<ModusMentis> Askable(List<ModusMentis> minds)
        => _scene.Phase == NarrationPhase.ChildhoodReminescence ? minds.Where(m => !m.IsWill).ToList() : minds;

    // ── Looking ──────────────────────────────────────────────────────────────

    /// <summary>
    /// A look asked by a click: <paramref name="Mind"/> at <paramref name="Anchor"/>, seen from
    /// <paramref name="Area"/> — something <paramref name="Container"/> holds, or the way
    /// <paramref name="Way"/> on its line.
    /// </summary>
    private sealed record LookAsk(Area Area, NarrativeAnchor Anchor, ModusMentis Mind, ThoughtNode? Container = null, string? Way = null);

    /// <summary>
    /// A mind turned from what it was asked to look at: the thing is not looked at again this
    /// visit, and the refusal hangs where the observation would have — under the container, on the
    /// way's line, or alone on the area's card (to join the thing's tree should it ever have one).
    /// </summary>
    private void HangLookRefusal(MemberMind owner, LookAsk ask, ThoughtNode refusal)
    {
        owner.RefusedLooks[LookKey(ask.Area, ask.Anchor)] = ask.Mind;
        if (ask.Container != null) ask.Container.Add(refusal);
        else if (ask.Way != null) owner.WayStrays.Add((ask.Way, refusal));
        else
        {
            owner.Strays.Add((ask.Area, refusal));
            if (ElementKinds.ElementOf(ask.Anchor) is { } about) owner.StrayAbout[refusal] = about;
        }
    }

    /// <summary>
    /// The played member looks at what the click named, with the mind its symbol showed. Looking
    /// needs presence: the member goes there first, by ways the party knows.
    /// </summary>
    private void Look(LookAsk ask)
    {
        Console.WriteLine($"NarrativeController: {ask.Mind.DisplayName} is asked to look at '{ask.Anchor.DisplayName}' in {ask.Area.DisplayName}");
        // A faculty this body can no longer carry is still on its symbol, and says so when asked.
        if (_active.IsModusMentisBroken(ask.Mind))
        {
            var owner = Mind;
            _ = RefuseBrokenModusMentisAsync(ask.Mind, NeutralNarration.BrokenFaculty.Observation,
                                             refusal => HangLookRefusal(owner, ask, refusal));
            return;
        }
        WalkTo(ask.Area, then: () =>
        {
            _loading = Exploring ? Config.LoadingMessages.GeneratingObservations : Config.LoadingMessages.Remembering;
            _ = ObserveAsync(ask);
        });
    }

    /// <summary>
    /// The mind looks, or turns away (<see cref="DecideLook"/>). A point either way; what is looked
    /// at becomes the root of a tree, what is turned from stays greyed for the visit.
    ///
    /// <para>With <paramref name="noticed"/>, the look at something that has just come in
    /// (<see cref="SettleAppearance"/>): nobody clicked, so it costs nothing and the mind does not
    /// turn from it — what walks in or falls in front of a member is seen whether a mind cares for
    /// it or not — and <paramref name="noticed"/> says why it is there.</para>
    /// </summary>
    private async Task ObserveAsync(LookAsk ask, string? noticed = null)
    {
        try
        {
            _previewSession.Reset();
            var owner = Mind;
            var area = ask.Area;
            var (looks, trailing, refusal) = DecideLook(ask.Mind, ask.Anchor, area);
            if (noticed != null)
            {
                // A will's reason, when what came in is on its course, comes after why it is there.
                trailing = looks && !string.IsNullOrWhiteSpace(trailing) ? $"{noticed} {trailing}" : noticed;
                (looks, refusal) = (true, null);
            }

            var result = await _observationController.ObserveAsync(
                ask.Anchor, ask.Mind, _active, (_scene, owner.Pov), _locationId, looks, trailing, refusal,
                preview: _previewSession, commit: Commit);

            _loading = null;
            // No text at all: nothing was observed and nothing is owed. Nor is anything for a look
            // nobody asked for.
            if (result != null && noticed == null) SpendPoint();

            void Commit(ObservationResult observed)
            {
                Chronicle(observed.Block);
                _ambianceEngine?.PlaySoundEffect(SoundEffectType.NarrativeReveal);

                if (observed.Observed == null)
                {
                    HangLookRefusal(owner, ask, new ThoughtNode(ThoughtNodeKind.Refusal) { Block = observed.Block });
                    return;
                }

                Root(owner, observed.Observed, area, observed.Block, ask.Container);
                if (!Exploring) return;
                // What an observation takes in is remembered with the place: a way seen is on the
                // map, a thing or a person is named on the next visit.
                AreaVisits.See(_scene, area, observed.Observed);
                ElementMemory.Learn(_scene, observed.Observed, _active);
            }
        }
        catch (Exception ex)
        {
            Fail("observing", ex);
        }
    }

    // ── Thinking ─────────────────────────────────────────────────────────────

    /// <summary>
    /// <paramref name="mind"/> thinks of the act of <paramref name="element"/> it is most drawn to
    /// (<see cref="PickOffer"/>). The thought hangs under the element and leaves beside it the
    /// means that may carry it out (<see cref="RankMeans"/>); the act is proposed from then on, and
    /// no other thought is about it. One point.
    /// </summary>
    private async Task ThinkAsync(ThoughtNode element, ModusMentis mind)
    {
        try
        {
            _previewSession.Reset();
            var owner = Mind;

            // Verb gates read mutable world state (affinity, item presence, …) — re-expand every verb
            // list right before the act is chosen so it can only be one possible now.
            RefreshSceneVerbs();
            if (Locate(element) is not { } at) { _loading = null; return; }

            // A will a script named for a thing that offers it nothing says so, in its own voice.
            if (Steers(mind) && string.IsNullOrWhiteSpace(Config.Debug.GoalOnly)
                && !OffersOf(element).Any(o => ReferenceEquals(o.Pair.Mind, mind)) && WillOfferOf(element, mind) == null)
            {
                var path = Cathedral.Game.Narrative.Rules.Choice.WillPriority.PathOf(mind, _scene, new PoV(at.Where, Period), _active);
                var declinePart = _previewSession.BeginAccumulatingPart(mind);
                string said = await _thinkingExecutor.WillDeclinesAsync(mind, at.Anchor, path, _active, _worldContext, _locationId, declinePart);
                var declined = new NarrationBlock(NarrationBlockType.Thinking, mind, said, Actions: null, ChainOrigin: element.Block);
                CommitOnContinue(declinePart, () =>
                {
                    element.Add(new ThoughtNode(ThoughtNodeKind.Refusal) { Block = declined });
                    Chronicle(declined);
                });
                _loading = null;
                SpendPoint();
                return;
            }

            if (PickOffer(element, mind) is not { } offer) { _loading = null; return; }
            var act = Settled(offer);
            Console.WriteLine($"NarrativeController: {mind.DisplayName} thinks about '{at.Anchor.DisplayName}' in {at.Where.DisplayName} — "
                            + $"'{act.Verbatim}' (fit {offer.Pair.Fit:0.00}{(offer.Pair.ByWill ? ", its will" : "")})");

            var means = RankMeans(act, mind, at.Where, ElementAspects.Of(element.Element!));
            bool reminescence = _scene.Phase == NarrationPhase.ChildhoodReminescence;

            var part = _previewSession.BeginAccumulatingPart(mind);
            string text = await _thinkingExecutor.ThinkAsync(
                mind, at.Anchor, act, offer.Way, _active, _worldContext, _locationId, reminescence, part,
                noMeans: means.Count == 0);

            // The observation is the root of the chain the dice read.
            var block = new NarrationBlock(NarrationBlockType.Thinking, mind, text, Actions: null, ChainOrigin: element.Block);
            // A body with no means for it has thought of nothing it can do: a refusal, and the act
            // stays to be thought of once there is one.
            var thought = means.Count == 0
                ? new ThoughtNode(ThoughtNodeKind.Refusal) { Block = block }
                : new ThoughtNode(ThoughtNodeKind.Thought) { Block = block, About = act };
            thought.Means.AddRange(means);

            CommitOnContinue(part, () =>
            {
                if (thought.About != null) owner.Proposals.Propose(act);
                if (thought.About == null) MemoOf(element).Refused.Add(mind);
                element.Add(thought);
                Chronicle(block);
                _ambianceEngine?.PlaySoundEffect(SoundEffectType.NarrativeReveal);
            });

            _loading = null;
            SpendPoint();
            Console.WriteLine($"NarrativeController: thought — means [{string.Join(", ", means.Select(m => m.ModusMentisId))}], {owner.Noetic} point(s) left");
        }
        catch (Exception ex)
        {
            Fail("thinking", ex);
        }
    }

    // ── Taking an act on ─────────────────────────────────────────────────────

    /// <summary>
    /// <paramref name="means"/> is asked to carry out what <paramref name="thought"/> is about. It
    /// takes it on — the act then waits under the thought, at the difficulty its willingness makes
    /// it (eager one less, reluctant one more) — or refuses: by a rule of choice, by a rule of
    /// action that would stop it on the click as things stand, or because it is not drawn to it. A
    /// means is asked once. One point either way.
    /// </summary>
    private async Task MeansAsync(ThoughtNode thought, ModusMentis means)
    {
        try
        {
            _previewSession.Reset();
            var owner = Mind;
            RefreshSceneVerbs();
            if (ActOf(thought) is not { } found) { _loading = null; return; }
            var (act, where) = found;
            var thinker = thought.Block!.ModusMentis!;
            var about = ElementAspects.Of(thought.ElementNode.Element!);
            var pov = new PoV(where, Period);

            var verdict = VerdictOf(means, thinker, act, where);
            var (willingness, reason) = verdict.Rule != null
                ? (Willingness.Unwilling, verdict.Rule.ErrorMessage)
                : WillingnessOf(means, act, about, verdict.Ruling);
            Console.WriteLine($"NarrativeController: {means.DisplayName} is asked to '{act.Verbatim}' — {willingness}"
                            + (reason != null ? $" ({reason})" : "") + $", fit {Fit.Act(means, act.Verb, about):0.00}");
            thought.MeansAsked.Add(means);

            if (willingness == Willingness.Unwilling)
            {
                string refusalText;
                PreviewPart refusalPart;
                if (verdict.Rule != null)
                {
                    // A rule of the moment: said as the refusal on the click was.
                    refusalPart = _previewSession.BeginPart(means);
                    refusalText = await _actionExecutor.OutcomeNarrator.NarrateRefusalAsync(
                        verdict.Probe, means, verdict.Rule.ErrorMessage ?? "", _active, CancellationToken.None,
                        preview: refusalPart.Sink, neededTool: null);
                    if (string.IsNullOrWhiteSpace(refusalText)) refusalText = RawRefusal(verdict.Probe, verdict.Rule);
                }
                else
                {
                    refusalPart = _previewSession.BeginAccumulatingPart(means);
                    refusalText = await _thinkingExecutor.RefuseAsync(means, act, reason, refusalPart);
                }
                var refusal = new NarrationBlock(NarrationBlockType.Outcome, means, refusalText, Actions: null, ChainOrigin: thought.Block);
                CommitOnContinue(refusalPart, () =>
                {
                    Chronicle(refusal);
                    thought.Add(new ThoughtNode(ThoughtNodeKind.Refusal) { Block = refusal });
                    _ambianceEngine?.PlaySoundEffect(SoundEffectType.NarrativeReveal);
                });
                _loading = null;
                SpendPoint();
                return;
            }

            // REMEMBER cannot fail; GET UP is the dice's tutorial, rolled at the verb's own
            // difficulty whoever takes it on; anything else is the verb's, moved by the willingness.
            int modifier = willingness switch { Willingness.Eager => -1, Willingness.Reluctant => +1, _ => 0 };
            int difficulty = _scene.Phase == NarrationPhase.ChildhoodReminescence ? 0
                           : InOpeningPhase ? act.Verb.BaseDifficulty
                           : act.Verb.ActionDifficulty(act.Target, modifier, _scene, pov, _active);

            // An act that cannot be done bare-handed is not taken on bare: the means says what it
            // would need, and the act waits in that refusal for an implement to be reached for.
            if (!InOpeningPhase && act.Verb.RequiresTool)
            {
                await NeedToolAsync(thought, means, thinker, act, difficulty, where);
                return;
            }

            var part = _previewSession.BeginAccumulatingPart(means);
            var action = await _thinkingExecutor.IntendAsync(means, thinker, act, difficulty, part);
            action.ChainOrigin = thought.Block;

            CommitOnContinue(part, () =>
            {
                thought.Add(new ThoughtNode(ThoughtNodeKind.Act) { Action = action });
                _ambianceEngine?.PlaySoundEffect(SoundEffectType.NarrativeReveal);
            });

            _loading = null;
            SpendPoint();
            Console.WriteLine($"NarrativeController: '{action.ActionText}' waits (difficulty {difficulty}), {owner.Noetic} point(s) left");
            if (DebugMode.IsActive) DebugMode.PrintAvailableActions(new List<ParsedNarrativeAction> { action });
        }
        catch (Exception ex)
        {
            Fail("thinking", ex);
        }
    }

    /// <summary>
    /// <paramref name="means"/> took on an act that cannot be done bare-handed: it says so, in its
    /// own voice, naming what the work takes (<see cref="RequiredToolRule"/>), and that refusal is
    /// where the act waits (<see cref="ThoughtNode.IsAwaitingTool"/>). The implements carried grow
    /// from it (<see cref="ToolsOf"/>), and a click on one has the same means either reword the act
    /// with it, or refuse it, saying why (<see cref="CombineItemAsync"/>). One point, as for any
    /// means asked.
    /// </summary>
    private async Task NeedToolAsync(ThoughtNode thought, ModusMentis means, ModusMentis thinker, VerbAction act, int difficulty, Area where)
    {
        string phrase = act.ToNaturalLanguageString();
        var action = new ParsedNarrativeAction
        {
            ActionModusMentisId = means.ModusMentisId,
            ActionModusMentis   = means,
            PreselectedOutcome  = act,
            ActionText          = $"try to {phrase}",
            DisplayText         = phrase,
            NeutralActionText   = phrase,
            ThinkingModusMentis = thinker,
            DifficultyLevel     = difficulty,
            NeedsTool           = true,
            ChainOrigin         = thought.Block,
        };
        var rule = new RequiredToolRule().Check(BuildActionRuleContext(action, where));
        var part = _previewSession.BeginPart(means);
        string text = await _actionExecutor.OutcomeNarrator.NarrateRefusalAsync(
            action, means, rule.ErrorMessage ?? "", _active, CancellationToken.None,
            preview: part.Sink, neededTool: rule.NeededTool);
        if (string.IsNullOrWhiteSpace(text)) text = RawRefusal(action, rule);
        var refusal = new NarrationBlock(NarrationBlockType.Outcome, means, text, Actions: null, ChainOrigin: thought.Block);
        CommitOnContinue(part, () =>
        {
            Chronicle(refusal);
            thought.Add(new ThoughtNode(ThoughtNodeKind.Refusal) { Block = refusal, Action = action });
            _ambianceEngine?.PlaySoundEffect(SoundEffectType.NarrativeReveal);
        });
        _loading = null;
        SpendPoint();
        Console.WriteLine($"NarrativeController: {means.DisplayName} would '{phrase}' with an implement only (difficulty {difficulty}), "
                        + $"{GetCombinableItems().Count} thing(s) carried to reach for");
    }

    /// <summary>
    /// The thought an act came of is done with: its act was carried out, or the world no longer
    /// allows it. Nothing more is asked about it, and the act may be thought of afresh.
    /// </summary>
    private static void CloseThought(ThoughtNode act, MemberMind owner)
    {
        if (act.Action?.PreselectedOutcome is { } goal) owner.Proposals.Withdraw(goal);
        for (var node = act.Parent; node != null; node = node.Parent)
        {
            if (node.Kind != ThoughtNodeKind.Thought || node.About == null) continue;
            node.Closed = true;
            // A refusal still waiting for an implement under it offers none any more.
            foreach (var awaiting in node.SelfAndDescendants().Where(n => n.IsAwaitingTool))
                awaiting.State = act.State == ActState.Lapsed ? ActState.Lapsed : ActState.Done;
            owner.Proposals.Withdraw(node.About);
            return;
        }
    }

    /// <summary>
    /// Attaches <paramref name="commit"/> to the last preview part and completes it only once it is
    /// attached (so a fast CONTINUE can never fire a commit-less part) — or commits at once when
    /// nothing was previewed.
    /// </summary>
    private void CommitOnContinue(PreviewPart? lastPart, Action commit)
    {
        if (lastPart != null)
        {
            lastPart.AttachCommit(commit);
            lastPart.MarkComplete();
            _previewSession.EndProduction();
        }
        else
        {
            commit();
            _previewSession.Reset();
        }
    }

    // ── Speaking ─────────────────────────────────────────────────────────────

    /// <summary>
    /// The companions the played member may speak to: those standing in the same area or in one next
    /// to it. Speaking is across a room or a doorway, not across the place.
    /// </summary>
    private List<PartyMember> WithinSpeech()
        => _minds.Values.Where(m => !ReferenceEquals(m.Member, _active)
                                 && (m.Pov.Where.Id == _pov.Where.Id || AreNextTo(m.Pov.Where, _pov.Where)))
                 .Select(m => m.Member).ToList();

    /// <summary>Whether two areas are neighbours, or joined by a door, a stair or any other connector but a view.</summary>
    private bool AreNextTo(Area a, Area b)
        => (_scene.AreaGraph.TryGetValue(a.Id, out var fromA) && fromA.Contains(b.Id))
        || (_scene.AreaGraph.TryGetValue(b.Id, out var fromB) && fromB.Contains(a.Id))
        || a.PointsOfInterest.OfType<ConnectorPointOfInterest>()
            .Any(c => c is not LandscapePointOfInterest && c.Touches(a) && c.Touches(b));

    /// <summary>
    /// The played member speaks to <paramref name="companion"/> of an element they observed, with
    /// the speaking mind its mark showed. What is said is a node on the speaker's tree, and plants
    /// the element on the listener's trees with the words as its root — the listener thinks about
    /// it from what they were told. It costs the speaker a point, and the view stays on the
    /// speaker: speaking is not switching.
    /// </summary>
    private async Task SpeakAsync(ThoughtNode element, ModusMentis speakingMind, PartyMember companion)
    {
        try
        {
            if (Locate(element) is not { } at) { _loading = null; return; }
            if (_active.IsModusMentisBroken(speakingMind))
            {
                await RefuseBrokenModusMentisAsync(speakingMind, NeutralNarration.BrokenFaculty.Speech, refusal => element.Add(refusal));
                return;
            }
            _previewSession.Reset();
            var speaker = Mind;
            var listener = _minds[companion];

            void Commit(NarrationBlock spoken)
            {
                Chronicle(spoken);
                element.Add(new ThoughtNode(ThoughtNodeKind.Speech) { Block = spoken, Note = $"to {companion.DisplayName}", Listener = companion });
                // A way on a line is one tree from either end.
                bool told = WayKeyOf(element) is { } way ? WayRoot(listener, way) != null
                                                         : listener.NodeOf(element.Element!, element.SeenFrom) != null;
                if (!told) Root(listener, at.Anchor, at.Where, spoken);
                // Told of it, the listener knows it from now on: named on their own map of a
                // later visit, as what they looked at themselves is.
                ElementMemory.Learn(_scene, at.Anchor, companion);
                speaker.Noetic = Math.Max(0, speaker.Noetic - 1);
                _ambianceEngine?.PlaySoundEffect(SoundEffectType.NarrativeReveal);
            }

            var block = await _observationController.SpeakAsync(
                speakingMind, _active, companion.DisplayName, at.Anchor, _locationId, _previewSession, Commit);
            _loading = null;
            if (block == null)
                Console.Error.WriteLine("NarrativeController: speaking produced nothing");
        }
        catch (Exception ex)
        {
            Fail("speaking", ex);
        }
    }

    // ── A faculty the body can no longer carry ───────────────────────────────

    /// <summary>
    /// Narrates a modus mentis the body can no longer carry, in its own voice, and spends the noetic
    /// point the attempt cost. The observation / speaking counterpart of
    /// <c>BrokenModusMentisRule</c>, which does the same job for an action — see
    /// <see cref="BrokenModusMentis"/> for why this refuses rather than withholding. The refusal
    /// hangs where what was asked would have (<paramref name="hang"/>).
    ///
    /// <para>It swallows its own exception rather than failing the narration. This is a refusal, not
    /// a step: taking the visit down because the account of a ruined arm could not be generated would
    /// turn a wound into a lost run.</para>
    /// </summary>
    private async Task RefuseBrokenModusMentisAsync(ModusMentis mind, NeutralNarration.BrokenFaculty faculty, Action<ThoughtNode> hang)
    {
        try
        {
            Console.WriteLine($"NarrativeController: '{mind.DisplayName}' is broken on this body "
                            + $"(effective level {_active.GetEffectiveModusMentisLevel(mind)}) — refusing {faculty}");

            _previewSession.Reset();
            var part = _previewSession.BeginPart(mind);
            string text = await _actionExecutor.OutcomeNarrator.NarrateBrokenModusMentisAsync(
                mind, _active, faculty, CancellationToken.None, preview: part.Sink);
            if (string.IsNullOrWhiteSpace(text))
                text = $"[IMPOSSIBLE] {BrokenModusMentis.NeutralFor(_active, mind, faculty)}";

            var block = new NarrationBlock(NarrationBlockType.Outcome, mind, text, Actions: null);
            CommitOnContinue(part, () =>
            {
                Chronicle(block);
                hang(new ThoughtNode(ThoughtNodeKind.Refusal) { Block = block });
            });
            SpendPoint();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"NarrativeController: error narrating broken modus mentis: {ex.Message}");
            _previewSession.Reset();
        }
        finally
        {
            _loading = null;
        }
    }
}
