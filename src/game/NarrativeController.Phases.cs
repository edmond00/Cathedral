using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cathedral.Audio;
using Cathedral.Game.Dialogue.Tree.Trees;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Preview;
using Cathedral.Game.Narrative.Tree;
using Cathedral.Game.Npc;
using Cathedral.Game.Scene;

namespace Cathedral.Game;

// Where the narration hands over to something else and takes it back: a fight, a conversation, a
// crafting menu; the member played; and the two phases a run opens on.
public partial class NarrativeController
{
    // ── Handing over ─────────────────────────────────────────────────────────

    /// <summary>The tree id of the last conversation queued — <c>inspect dialogue</c>, for scripts.</summary>
    private string _lastDialogueTreeId = "-";

    /// <summary>
    /// The node the conversation about to be held hangs from once it is over: the outcome of the act
    /// that opened it. Null for a conversation no act opened (a flight stopped by a witness), which
    /// hangs from whoever it was with.
    /// </summary>
    private ThoughtNode? _dialogueFrom;

    /// <summary>
    /// Queues a conversation for the game controller's next tick. It opens at once: nothing waits on
    /// it. <paramref name="from"/> is the outcome of the act that opened it, where its record is kept.
    /// </summary>
    private void SetPendingDialogue(DialogueTriggerOutcome outcome, ThoughtNode? from = null)
    {
        _result = null;
        _dialogueFrom = from;
        _pendingDialogueOutcome = outcome;
        _lastDialogueTreeId     = (outcome.Tree?.TreeId ?? outcome.TreeId ?? "-")
                                + (CaughtRedHandedTreeFactory.IsCameForward(outcome.Tree) ? " came_forward" : "");
    }

    /// <summary>
    /// What the narration wants to hand over to — a fight, a conversation, a crafting menu — read by
    /// the game controller every tick, and cleared by it once taken.
    /// </summary>
    public PhaseTransition? PendingPhaseTransition
    {
        get
        {
            if (_pendingFightOutcome != null)
                return new StartFightTransition(_pendingFightOutcome.Target, _pendingFightOutcome.CombatContext, _pendingFightOutcome.EnemyInitiative);
            if (_pendingDialogueOutcome != null)
                return new StartDialogueTransition(_pendingDialogueOutcome.Target, _pendingDialogueOutcome.TreeId, _pendingDialogueOutcome.Tree);
            if (_pendingCrafting != null)
                return new StartCraftingTransition(_pendingCrafting);
            if (_pendingRoutine != null)
                return new StartRoutineTransition(_pendingRoutine);
            return null;
        }
    }

    /// <summary>Clears whichever pending transition was just taken.</summary>
    public void ClearPendingPhaseTransition()
    {
        _pendingFightOutcome    = null;
        _pendingDialogueOutcome = null;
        _pendingCrafting        = null;
        _pendingRoutine         = null;
    }

    /// <summary>
    /// A conversation is about to be held: what earlier conversations of the visit wrote greys into
    /// history under a rule naming this one. Before the dialogue starts — its setup appends the first
    /// line when it completes, which must land live.
    /// </summary>
    public void BeginConversation(string label) => ScrollBuffer.ConvertToHistory(label);

    /// <summary>
    /// The narration takes the screen back from a fight, a conversation or a menu. Whoever stands
    /// where it happened comes back with a full pool, the people of the place are where the hour has
    /// them, and the trees are brought into line with whatever it changed.
    /// </summary>
    public void ResumeNarration()
    {
        foreach (var mind in _minds.Values.Where(m => m.Pov.Where.Id == _pov.Where.Id))
            mind.Refill();
        ApplyTimePeriod(Period);
    }

    /// <summary>
    /// Called by the game controller when a fight ends. A victory leaves a body — and, for a human,
    /// their belongings — where every enemy fell, and takes the dead out of play for good; a flight
    /// leaves every enemy still standing counting those who fled as enemies.
    /// </summary>
    public void OnFightCompleted(Fight.FightAdapterResult result, NpcEntity npc, IReadOnlyList<NpcEntity>? allEnemyNpcs = null)
    {
        Console.WriteLine($"NarrativeController: fight ended {result} against {npc.DisplayName}");
        var enemies = allEnemyNpcs ?? new List<NpcEntity> { npc };

        if (result == Fight.FightAdapterResult.Victory)
        {
            foreach (var enemy in enemies.Where(e => !e.IsAlive))
            {
                // Each body queues itself on the scene as it is added; the trees take them in when
                // the narration resumes (NoticeCorpses), and one is looked at for nothing.
                foreach (var remains in enemy.GenerateCorpse())
                    _scene.AddPointOfInterestToArea(_pov.Where, remains);
                // Out of play for good — the same door the slay verb and the two recruit routes use,
                // so a place does not stand its dead back up on the next visit. An enemy with no
                // SceneNpc (a --start-fight creature) was never in the scene and needs no removal.
                if (_scene.Npcs.FirstOrDefault(n => ReferenceEquals(n.Entity, enemy)) is { } fallen)
                    _scene.RemoveNpcFromPlay(fallen);
            }
        }
        else if (result == Fight.FightAdapterResult.Runaway)
        {
            var fled = _minds.Values.Where(m => m.Pov.Where.Id == _pov.Where.Id).Select(m => m.Member.AffinityKey).ToList();
            foreach (var enemy in enemies.Where(e => e.IsAlive))
                foreach (var key in fled)
                    enemy.AffinityTable.SetEnemy(key);
        }
    }

    /// <summary>
    /// Called by the game controller when a conversation ends: what it settled that only the scene
    /// can keep — leave to stay the night, leave to use a workshop — and the end of the confrontation
    /// it may have been. <paramref name="record"/> is what was said and what came of it, kept on the
    /// thought tree; null when the conversation never started.
    /// </summary>
    public void OnDialogueCompleted(NpcEntity npc, Cathedral.Game.Dialogue.Runtime.DialogueRecord? record = null)
    {
        Console.WriteLine($"NarrativeController: conversation ended with {npc.DisplayName}");
        KeepConversation(npc, record);

        // A householder who found the member waiting and let them stay: the house is theirs to wait
        // in for the rest of the visit. Read before the release below forgets who found them.
        if (npc.ToleratesTrespass)
        {
            npc.ToleratesTrespass = false;
            if (ConfrontationSelector.IsFoundWaitingBy(_scene, npc) && _scene.SectionOf(_pov.Where) is { } house)
            {
                _scene.ToleratedSections.Add(house);
                Console.WriteLine($"NarrativeController: {npc.DisplayName} lets the player stay — {house.DisplayName} tolerated for the visit");
            }
        }

        // A master who let the member use their workshop: the leave goes into the scene's authorized
        // set, which is the place's saved state by reference, so it holds on every later visit too.
        if (npc.GrantedWorkshop is { } workshop)
        {
            npc.GrantedWorkshop = null;
            _scene.AuthorizedWorkshops.Add(workshop);
            ActionPathPlanner.Forget();
            Console.WriteLine($"NarrativeController: {npc.DisplayName} gives the use of {workshop} — authorized for good");
        }
        npc.PendingWorkshop = null;

        // A witness who came for the member has had their say: the confrontation is over.
        ConfrontationSelector.Release(_scene, npc, _active);
    }

    /// <summary>
    /// Hangs a conversation on the played member's trees: under the outcome of the act that opened
    /// it, or — when no act did — under whoever it was with. The conversation's screen showed what it
    /// changed and is gone; the node is where that is read again, with what the protagonist said.
    ///
    /// <para>A conversation walked away from never showed its cost at all: the screen closes on the
    /// press. That one is put up as a result here, with its chip, as an act's is.</para>
    /// </summary>
    private void KeepConversation(NpcEntity npc, Cathedral.Game.Dialogue.Runtime.DialogueRecord? record)
    {
        var from = _dialogueFrom;
        _dialogueFrom = null;
        if (record == null) return;

        from ??= RootSpokenWith(Mind, npc);
        if (from == null)
        {
            Console.WriteLine($"NarrativeController: conversation with {npc.DisplayName} has no node to hang from — not kept");
            return;
        }
        from.Add(new ThoughtNode(ThoughtNodeKind.Dialogue) { Dialogue = record });
        Console.WriteLine($"NarrativeController: conversation with {npc.DisplayName} kept — {record.EndingWord}, "
                        + $"{record.Replies.Count} repl{(record.Replies.Count == 1 ? "y" : "ies")}, {record.Reports.Count} chip(s)");

        if (record.Ending == Cathedral.Game.Dialogue.Runtime.DialogueEnding.Interrupted)
            ShowResult(succeeded: false, $"I walked away from {NpcLabelResolver.ShortLabel(npc, _active)}", record.Reports, then: null,
                       title: "INTERRUPTED");
    }

    // ── The member played ────────────────────────────────────────────────────

    /// <summary>
    /// Plays <paramref name="member"/> from now on: their trees are the ones shown, they observe,
    /// think and act. Free, and nothing is said — which is the whole difference from speaking to them.
    /// </summary>
    /// <summary>
    /// A click on a member's token: the switch is shown first — the tree goes back into its base, the
    /// glyph of the member played goes out to their token, the clicked member's comes from theirs to
    /// the middle of their card — and made once that is over (<see cref="AdvanceSwap"/>). At once
    /// under <c>--cli</c> unless <c>--tree-growth</c>, as a walk is.
    /// </summary>
    private void BeginSwitch(PartyMember member)
    {
        if (ReferenceEquals(member, _active) || !_minds.ContainsKey(member)) return;
        if (InstantWalk) { Switch(member); return; }
        _hovered = null;
        _hoveredCard = null;
        _overlay.Swap = new MemberSwap { From = _active, To = member };
    }

    /// <summary>The longest a switch is shown before it is made regardless.</summary>
    private const int SwapMaxMs = 6000;

    /// <summary>Makes the switch shown once its glyphs have arrived, or at once when <paramref name="now"/>.</summary>
    private void AdvanceSwap(bool now = false)
    {
        if (_overlay.Swap is not { } swap) return;
        bool lapsed = Environment.TickCount64 - swap.Created > SwapMaxMs;
        if (!now && !_overlay.SwapDone && !lapsed && _minds.ContainsKey(swap.To)) return;
        _overlay.Swap = null;
        if (ReferenceEquals(_active, swap.From)) Switch(swap.To);
    }

    private void Switch(PartyMember member)
    {
        if (ReferenceEquals(member, _active) || !_minds.ContainsKey(member)) return;
        _active = member;
        _hovered = null;
        _hoveredCard = null;
        _map.Recentre();
        Console.WriteLine($"NarrativeController: now playing {member.DisplayName} in '{_pov.Where.DisplayName}'");
        // Every verb is gated for the body that would perform it.
        ReconcileTrees();
    }

    // ── The childhood reminescence ───────────────────────────────────────────

    /// <summary>
    /// True once the last memory of the childhood has been remembered. Polled by the game controller
    /// to leave <c>GameMode.ChildhoodReminescence</c>.
    /// </summary>
    public bool ReminescencePhaseFinished { get; private set; }

    /// <summary>
    /// How many memories have been remembered so far. Used by the game controller to unlock music
    /// tracks one by one (0 = noise only, 1 = +drone, 2 = +melody, …, 4 = full).
    /// </summary>
    public int ReminescenceCompletedCount { get; private set; }

    /// <summary>
    /// REMEMBER: never fails, never costs, never asks the critic. Like any other act its account is
    /// written by the acting modus mentis — the reminescence's own only while no other mind acts
    /// (<see cref="LastResort"/>) — so the memory is told in the voice of the mind reaching for it.
    /// </summary>
    private async Task RememberAsync(ThoughtNode actNode)
    {
        var action = actNode.Action!;
        action.DifficultyLevel = 0;
        if (action.PreselectedOutcome.Target is not { } target)
        {
            Console.Error.WriteLine("NarrativeController: REMEMBER has no target — aborting");
            return;
        }

        // Every verb report (skills, items, history, the transition), then the chain's own lesson —
        // REMEMBER rolls nothing, but the modi mentis that observed the fragment, chose to reach for
        // it and voiced the memory did the work all the same. Appended after the fragment's own
        // grants, so a skill the fragment has just taught is already known when its practice report
        // is built.
        //
        // Deliberately uncaught. Every throw on this path today happens while the list is being
        // built, so nothing has been applied and the world is consistent — but that ordering is an
        // accident nothing enforces. Letting it propagate reaches ActAsync's handler, which writes a
        // crash report and stops the narration; stopping is what keeps a half-applied character off
        // disk, since autosave fires on entry to the world map and a phase that cannot finish never
        // gets there.
        var reports = new List<Outcome>(action.Verb.SuccessReports(_scene, _pov, _protagonist, target));
        foreach (var report in reports)
            report.ApplyTo(OutcomeContext.For(_protagonist, _scene, _pov));
        foreach (var chained in action.GetModusMentisChain())
        {
            if (ModusMentisPracticeOutcome.For(_protagonist, chained) is not { } practice) continue;
            practice.ApplyTo(OutcomeContext.For(_protagonist, _scene, _pov));
            reports.Add(practice);
        }

        var actionMind = action.ActionModusMentis ?? action.ChainModusMentis;

        // The neutral outcome is built from the fragment itself — a plain "I tried to remember …, and
        // succeeded" plus the memory recovered — and handed to the narrator as an override, so the
        // rewrite styles the memory rather than the thinking's label for it.
        var fragment = (target as Cathedral.Game.Scene.Reminescence.FragmentPointOfInterest)?.Fragment;
        var neutral = fragment != null ? NeutralNarration.ReminescenceOutcome(fragment.Name, fragment.OutcomeText) : null;
        INarratable forPrompt = fragment != null
            ? new InlineNarratable(fragment.Name, $"remember: {fragment.OutcomeText}")
            : new InlineNarratable("memory", "remember this childhood moment");

        _loading = Config.LoadingMessages.Remembering;
        _previewSession.Reset();
        var part = _previewSession.BeginPart(actionMind);

        string text;
        try
        {
            text = await _actionExecutor.OutcomeNarrator.NarrateOutcomeAsync(
                action, actionMind, forPrompt, succeeded: true, difficulty: 0.0, _protagonist,
                CancellationToken.None, neutralOverride: neutral, preview: part.Sink);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"NarrativeController: outcome narration failed — {ex.Message}");
            // The sink never completed — the raw memory goes in the box so CONTINUE still appears.
            text = fragment?.OutcomeText ?? "You remember.";
            part.Sink.OnComplete(text);
        }
        _loading = null;

        var chips = reports.Where(r => r.ShowInUI).ToList();
        var block = new NarrationBlock(NarrationBlockType.Outcome, actionMind, text, Actions: null,
                                       ChainOrigin: action, OutcomeReports: chips.Count > 0 ? chips : null);
        var memory = _scene.PendingReminescenceTransition;
        CommitOnContinue(part, () =>
        {
            Chronicle(block);
            actNode.State = ActState.Done;
            actNode.Add(new ThoughtNode(ThoughtNodeKind.Success) { Block = block });
            CloseThought(actNode, Mind);
            _ambianceEngine?.TriggerGameEvent(GameEventType.PositiveOutcome);
            ShowResult(succeeded: true, OutcomeNarrator.ActionDisplay(action), chips,
                       then: memory == null ? null : () => NextReminescence(memory, actNode.ElementNode));
        });
    }

    /// <summary>
    /// The memory remembered leads on: to the next memory, whose scene takes this one's place and
    /// whose fragments hang from <paramref name="remembered"/>, the fragment just remembered, or —
    /// at the last — out of the childhood.
    /// </summary>
    private void NextReminescence(ReminescenceTransitionRequest request, ThoughtNode remembered)
    {
        Console.WriteLine($"NarrativeController: reminescence '{request.FromReminescenceId}' → '{request.NextReminescenceId}'");
        _scene.PendingReminescenceTransition = null;
        ReminescenceCompletedCount++;   // each memory unlocks one more music track

        var registry = Cathedral.Game.Narrative.Reminescence.ReminescenceRegistry.Get(request.NextReminescenceId);
        if (Cathedral.Game.Narrative.Reminescence.ReminescenceRegistry.IsEnd(request.NextReminescenceId) || registry == null)
        {
            if (registry == null && !Cathedral.Game.Narrative.Reminescence.ReminescenceRegistry.IsEnd(request.NextReminescenceId))
                Console.Error.WriteLine($"NarrativeController: unknown reminescence id '{request.NextReminescenceId}', ending phase.");
            ReminescencePhaseFinished = true;
            _requestedExit = true;
            return;
        }

        // The next memory's scene, in the same controller: the childhood is one sitting.
        ReplaceMemory(new Cathedral.Game.Scene.Reminescence.ReminescenceSceneFactory(registry).Build(_locationId), remembered);
    }

    /// <summary>
    /// The fragment last remembered: the fragments of the memory at hand hang from it. Null for the
    /// first memory, whose fragments stand on the card's frame and are rooted from its base.
    /// </summary>
    private ThoughtNode? _memoryTip;

    /// <summary>
    /// What holds the fragments of the memory at hand, as a container holds its contents: each
    /// fragment remembered in its turn — so the whole childhood is one tree, rooted on the first
    /// memory's fragments and grown a branch at a time. Null outside the childhood, and for the
    /// first memory, whose fragments are the card's own.
    /// </summary>
    private ThoughtNode? MemoryHolder
        => _scene.Phase != NarrationPhase.ChildhoodReminescence ? null : _memoryTip;

    /// <summary>
    /// Puts the next memory's scene in place of the one just remembered, and keeps the tree: every
    /// memory is its own scene — its own fragments, its own lines for the narrator — but what was
    /// remembered stays on the screen, and the new fragments hang from <paramref name="remembered"/>.
    ///
    /// <para>What is carried over is a record. Its elements are of a scene that is gone, so nothing
    /// of it is located (<see cref="Locate"/>): no thought is offered about an old fragment, and an
    /// act that was waiting on one — a fragment looked at and thought about but not the one
    /// remembered — is lapsed here, since the memory it reached for has closed. The texts stay to
    /// be read.</para>
    /// </summary>
    private void ReplaceMemory(Scene.Scene next, ThoughtNode remembered)
    {
        var tree = Mind.Roots.ToList();
        foreach (var act in tree.SelectMany(r => r.SelfAndDescendants()).Where(n => n.IsWaitingAct))
            act.State = ActState.Lapsed;
        SettleBygone(tree, remembered);

        AdoptScene(next);
        Mind.Roots.AddRange(tree);
        _memoryTip = remembered;
        ApplyTimePeriod(TimePeriod.Morning);
        Console.WriteLine($"NarrativeController: scene replaced with reminescence '{next.CurrentReminescenceId}', "
                        + $"hung from '{remembered.Element?.DisplayName}'");
    }

    // The nodes of closed memories that led nowhere, and every node already weighed for it.
    private readonly HashSet<ThoughtNode> _bygone = new(), _weighed = new();

    /// <summary>
    /// Whether a node is of a closed memory and led nowhere: a fragment of it that was not the one
    /// remembered, with all that was made of it, and under the one remembered a thought that came to
    /// no remembering and an act that lapsed. Drawn grey and left dark under the pointer: the eye
    /// follows the branch that grew.
    /// </summary>
    private bool Bygone(ThoughtNode node) => _scene.Phase == NarrationPhase.ChildhoodReminescence && _bygone.Contains(node);

    /// <summary>Weighs, as a memory closes, every node of it not yet weighed (see <see cref="Bygone"/>).</summary>
    private void SettleBygone(List<ThoughtNode> tree, ThoughtNode remembered)
    {
        foreach (var node in tree.SelectMany(r => r.SelfAndDescendants()))
        {
            if (!_weighed.Add(node) || ReferenceEquals(node, remembered)) continue;
            bool led = node.SelfAndDescendants().Any(n => ReferenceEquals(n, remembered) || n.Kind == ThoughtNodeKind.Success);
            bool spent = node.Kind switch
            {
                ThoughtNodeKind.Element  => !led,
                ThoughtNodeKind.Thought  => !led,
                ThoughtNodeKind.Act      => node.State == ActState.Lapsed,
                _                        => node.Parent != null && _bygone.Contains(node.Parent),
            };
            if (spent) _bygone.Add(node);
        }
    }

    // ── The get-up ───────────────────────────────────────────────────────────

    /// <summary>
    /// True once GET UP has succeeded. Polled by the game controller to leave <c>GameMode.GetUp</c>
    /// for the world.
    /// </summary>
    public bool GetUpPhaseFinished { get; private set; }

    /// <summary>
    /// GET UP: rolled at a forced difficulty of 1, with no critic and no cost. A failure has no
    /// penalty and the act may be thought of again; a success ends the phase.
    /// </summary>
    private async Task GetUpAsync(ThoughtNode actNode)
    {
        var action = actNode.Action!;
        const int difficulty = 1;
        action.DifficultyLevel = difficulty;

        int dice = Math.Max(1, action.GetTotalModusMentisLevel(_active));
        // Humor modifiers are offered here exactly as in any roll: rising from the ground exhausted is
        // precisely the check a spent humor should be able to swing.
        NarrationDiceStart(dice, difficulty, _active);

        var values = new int[dice];
        for (int i = 0; i < dice; i++) values[i] = _diceRandom.Next(1, 7);
        bool succeeded = values.Count(v => v == 6) >= difficulty;
        Console.WriteLine($"NarrativeController: GetUp dice — {values.Count(v => v == 6)}/{dice} sixes → {(succeeded ? "SUCCESS" : "FAILURE")}");

        // The rolled result is provisional: a humor modifier may still flip it, so the closure reads
        // the field on the dice CONTINUE, not now.
        var actionMind = action.ActionModusMentis ?? action.ChainModusMentis;
        _pendingSucceeded    = succeeded;
        _pendingGetUpOutcome = () => GenerateGetUpOutcomeAsync(actNode, actionMind, _pendingSucceeded, difficulty);

        await Task.Delay(Config.Dice.AnimationDurationMs);
        NarrationDiceComplete(values);
    }

    /// <summary>
    /// Generates the get-up's account after the dice CONTINUE and commits it on the preview's, as
    /// the main path does. <paramref name="succeeded"/> is final, humors applied.
    /// </summary>
    private async Task GenerateGetUpOutcomeAsync(ThoughtNode actNode, ModusMentis actionMind, bool succeeded, int difficulty)
    {
        var action = actNode.Action!;
        try
        {
            INarratable forPrompt = succeeded
                ? new InlineNarratable("getting up", "with great effort you push yourself to your feet and continue your travel")
                : new InlineNarratable("the effort", "your exhausted body refuses to rise — you slump back against the tree");

            _previewSession.Reset();
            var part = _previewSession.BeginPart(actionMind);

            string narration;
            try
            {
                narration = await _actionExecutor.OutcomeNarrator.NarrateOutcomeAsync(
                    action, actionMind, forPrompt, succeeded,
                    difficulty: ActionExecutionController.DifficultyLevelToScore(difficulty),
                    _protagonist, CancellationToken.None, preview: part.Sink);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"NarrativeController: GetUp narration failed — {ex.Message}");
                narration = succeeded
                    ? "With great effort, you force yourself to your feet."
                    : "Your body refuses to cooperate. You slump back against the tree.";
                // The sink never completed — the fallback goes in the box so CONTINUE still appears.
                part.Sink.OnComplete(narration);
            }

            // The actual outcome is the act itself, so the verb's own reports fire.
            var result = new ActionExecutionResult
            {
                Action              = action,
                ActionModusMentis   = actionMind,
                ThinkingModusMentis = action.ThinkingModusMentis ?? actionMind,
                Difficulty          = ActionExecutionController.DifficultyLevelToScore(difficulty),
                DifficultyLevel     = difficulty,
                Succeeded           = succeeded,
                ActualOutcome       = action.PreselectedOutcome,
                Narration           = narration,
            };

            _loading = null;
            part.AttachCommit(() => CommitOutcomeResult(actNode, result, deferredCommit: false));
            part.MarkComplete();
            _previewSession.EndProduction();
        }
        catch (Exception ex)
        {
            Fail("resolving the get-up outcome", ex);
        }
    }

    /// <summary>The body has risen: the phase is over, and the world begins.</summary>
    private void FinishGetUp()
    {
        Console.WriteLine("NarrativeController: Get-Up complete — the protagonist has risen");
        _scene.PendingGetUpTransition = false;
        GetUpPhaseFinished = true;
        _requestedExit = true;
    }
}
