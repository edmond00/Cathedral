using Cathedral.Game.Dialogue.Affinity;
using Cathedral.Game.Dialogue.Tree;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Preview;
using Cathedral.Game.Npc;
using Cathedral.LLM;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Cathedral.Game.Dialogue.Runtime;

/// <summary>
/// Orchestrates a full dialogue tree session.
/// Flow: NPC speaks a line → sampled Modi Mentis offer to answer, by name alone → the player asks one
/// to speak (its reply takes the place of its name; the others may be asked too) → player says one →
/// (advance to the next NPC line, or, at a <see cref="ResolutionNode"/>, roll the single accumulated
/// dice check) → the NPC speaks its success/failure line and outcomes fire.
///
/// <para>
/// A conversation rolls the dice <b>once</b>, at the branch end. The pool is the NPC affinity bonus,
/// the summed levels of every Modus Mentis that voiced a chosen reply along the branch, the speaker's
/// beauty, and what they are wearing as the NPC's own standing reads it; the difficulty is authored
/// on the <see cref="ResolutionNode"/>, clamped to the pool size.
/// </para>
/// </summary>
public class DialogueTreeController
{
    private readonly DialogueTree             _tree;
    private readonly NpcEntity                _npc;
    private readonly Protagonist              _protagonist;
    private readonly string                   _partyMemberId;
    private readonly int                      _npcSlotId;
    private readonly DialogueContext          _context;

    private readonly DialogueReplicaWriter    _replicaWriter;
    private readonly DialogueOptionGenerator  _optionGenerator;
    /// <summary>Narrates the emotional coda to a resolved conversation. See GenerateEmotionPreviewAsync.</summary>
    private readonly OutcomeNarrator          _outcomeNarrator;

    private readonly DialogueSessionState     _state = new();
    private readonly DialogueTreeUI           _ui;

    /// <summary>
    /// The narration session's shared text history. Spoken lines are appended here as they are
    /// produced; the panel renders from the same buffer, so scrolling up reaches the greyed-out
    /// narration that preceded the conversation.
    /// </summary>
    private readonly NarrationScrollBuffer    _buffer;

    // Unified dice-roll overlay (animation + humor modifiers + hit-testing).
    private readonly DiceRollComponent        _dice = new();

    // Streams the player replies being generated into a preview box, gated by CONTINUE.
    private readonly LlmPreviewSession        _preview = new();

    /// <summary>The reply being written in the box, or null: the box then closes by itself (<see cref="CloseReplyBox"/>).</summary>
    private PlayerReplicaOption?              _writing;
    /// <summary>When the reply in the box was first whole (<see cref="Environment.TickCount64"/>), or null.</summary>
    private long?                             _wholeSince;

    private NpcLineNode                       _currentNode;
    private readonly Random                   _rng = GameRng.Stream("dialogue-tree");

    // ── Branch accumulation (reset per conversation) ───────────────────────────
    /// <summary>Summed levels of the Modi Mentis that voiced each chosen reply so far.</summary>
    private int                               _accumulatedDice;
    /// <summary>The Modi Mentis that voiced chosen replies, awarded XP on a successful check.</summary>
    private readonly List<ModusMentis>        _chosenMMs = new();
    /// <summary>The resolution node awaiting the dice continue-click.</summary>
    private ResolutionNode?                   _pendingResolution;

    /// <summary>
    /// The buffer block holding the current node's replies, a mind's name standing for each until it
    /// has spoken. Options live inside the shared scroll buffer (so they scroll with the
    /// conversation); on selection the block is marked with the chosen index and stays in the log —
    /// selected highlighted, the rest greyed, the minds never asked gone.
    /// </summary>
    private NarrationBlock?                   _optionsBlock;

    /// <summary>
    /// The resolution dice, honouring <c>--debug</c>'s <c>strategy</c> preset.
    ///
    /// <para>This roll used to be a plain draw that consulted nothing, so <c>strategy succeed</c> and
    /// <c>strategy fail-dice</c> — which pin every other roll in the game, in narration and in a
    /// fight — did nothing to a conversation. A script could not choose whether it won or lost one,
    /// which made the failure branch of every dialogue tree untestable.</para>
    ///
    /// <para>A forced success fills exactly <paramref name="difficulty"/> sixes (capped at the pool,
    /// the same guard the narration roll uses so an impossible demand cannot spin); a forced failure
    /// fills none. Anything else draws as it always did.</para>
    /// </summary>
    private int[] RollResolution(int diceCount, int difficulty)
    {
        var values = Enumerable.Range(0, diceCount).Select(_ => _rng.Next(1, 7)).ToArray();
        if (!DebugMode.IsActive || DebugMode.IsAutoStrategy) return values;

        switch (DebugMode.CurrentStrategy)
        {
            case DebugStrategy.Succeed:
                int needed = Math.Min(difficulty, diceCount);
                for (int i = 0; i < values.Length; i++) values[i] = i < needed ? 6 : Math.Min(values[i], 5);
                Console.WriteLine($"DialogueTreeController: [debug] strategy Succeed — forcing {needed} six(es) of {diceCount}.");
                break;

            case DebugStrategy.FailDiceRoll:
                for (int i = 0; i < values.Length; i++) if (values[i] == 6) values[i] = 5;
                Console.WriteLine("DialogueTreeController: [debug] strategy FailDiceRoll — no sixes.");
                break;
        }
        return values;
    }

    /// <summary>Per-roll humor modifier budget from the viscera <c>humor_modifier_limit</c> stat.</summary>
    private static int HumorModifierLimit(PartyMember member)
        => member.DerivedStats.First(s => s.Name == "humor_modifier_limit").GetValue(member);

    public bool HasRequestedExit => _state.RequestedExit;

    /// <summary>
    /// What this conversation has been so far: the replies chosen, how it ended, what it changed.
    /// Read by the game controller when the conversation closes and kept by the narration as a node
    /// on the thought tree — this screen is gone by then.
    /// </summary>
    public DialogueRecord Record { get; private set; }

    private readonly Cathedral.Audio.AmbianceEngine? _ambianceEngine;

    public DialogueTreeController(
        DialogueTree           tree,
        NpcEntity              npc,
        Protagonist            protagonist,
        int                    npcSlotId,
        LlamaServerManager     llmManager,
        ModusMentisSlotManager slotManager,
        DialogueTreeUI         ui,
        DialogueContext        context,
        NarrationScrollBuffer  buffer,
        Cathedral.Audio.AmbianceEngine? ambianceEngine = null)
    {
        _buffer        = buffer;
        _tree          = tree;
        _npc           = npc;
        Record         = new DialogueRecord(npc);
        _protagonist   = protagonist;
        _partyMemberId = protagonist.AffinityKey;
        _npcSlotId     = npcSlotId;
        _context       = context;
        _ambianceEngine = ambianceEngine;

        _replicaWriter   = new DialogueReplicaWriter(llmManager);
        _optionGenerator = new DialogueOptionGenerator(llmManager, slotManager);
        // Its own narrator, over the SAME slot manager the option generator uses, so an emotion
        // modus mentis that already has a persona slot from narration reuses it here.
        _outcomeNarrator = new OutcomeNarrator(llmManager, slotManager);

        _currentNode = tree.EntryNode;
        _ui          = ui;

        _dice.OnDiceTick      = () => _ambianceEngine?.TriggerGameEvent(Cathedral.Audio.GameEventType.SmallInteraction);
        _dice.OnButtonHover   = () => _ambianceEngine?.TriggerGameEvent(Cathedral.Audio.GameEventType.SmallInteraction);
        _dice.OnButtonClick   = () => _ambianceEngine?.TriggerGameEvent(Cathedral.Audio.GameEventType.StrongInteraction);
        _dice.OnResultChanged = success => _ambianceEngine?.TriggerGameEvent(
            success ? Cathedral.Audio.GameEventType.PositiveOutcome : Cathedral.Audio.GameEventType.NegativeOutcome);
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void Start()
    {
        _state.Clear();
        _accumulatedDice = 0;
        _chosenMMs.Clear();
        _writing = null;
        _wholeSince = null;
        Record = new DialogueRecord(_npc);
        _pendingResolution = null;
        _optionsBlock = null;
        BeginNpcSpeakPhase();
    }

    public void Update()
    {
        if (_state.IsDiceRollActive) _dice.Advance();
        var preview = _preview.Snapshot();
        // A glyph tick for each step of the mind's picture being drawn over its reply, and for each
        // word of the reply written under it once it is whole: the text waits for its picture, so the
        // two never tick together.
        bool drawn = preview.Picture is { } picture && picture.TickDue();
        bool written = preview.Reveal is { } reveal && reveal.TickDue();
        if (drawn || written)
            _ambianceEngine?.PlaySoundEffect(Cathedral.Audio.SoundEffectType.GlyphTick);
        // A reply's box offers no CONTINUE: it closes by itself, and the reply is read again in the log.
        _ui.Render(_state, _dice, _writing != null ? preview with { Complete = false } : preview, _state.IsPreviewHovered);
        CloseReplyBox(preview);
    }

    /// <summary>
    /// A reply written, shown and said whole takes its mind's place in the log: the box closes by
    /// itself a moment after, with no CONTINUE to press between asking a mind and saying its line.
    /// </summary>
    private void CloseReplyBox(PreviewSnapshot preview)
    {
        if (_writing == null || !preview.Ready) { _wholeSince = null; return; }
        _wholeSince ??= Environment.TickCount64;
        int hold = Config.AnimationsAreInstant ? 0 : Config.NarrativeUI.ReplyBoxHoldMs;
        if (Environment.TickCount64 - _wholeSince >= hold) _preview.TryContinue();
    }

    public void OnMouseMove(int mx, int my)
    {
        if (_state.IsDiceRollActive && !_state.IsDiceRolling)
        {
            var r = _dice.ContinueButtonRegion;
            bool over = my == r.Y && mx >= r.X && mx < r.X + r.Width;
            if (over && !_state.IsContinueHovered)
                _ambianceEngine?.TriggerGameEvent(Cathedral.Audio.GameEventType.SmallInteraction);
            _state.IsContinueHovered = over;
            _dice.HandleHumorHover(mx, my);
            return;
        }

        // Preview box CONTINUE hover (while replies are being previewed).
        var pv = _state.PreviewContinueRegion;
        bool overPreview = pv.Width > 0 && my == pv.Y && mx >= pv.X && mx < pv.X + pv.Width;
        if (overPreview != _state.IsPreviewHovered)
        {
            _state.IsPreviewHovered = overPreview;
            if (overPreview) _ambianceEngine?.TriggerGameEvent(Cathedral.Audio.GameEventType.SmallInteraction);
        }

        // Footer exit button (LEAVE / INTERRUPT) — region is default while hidden.
        var exit = _state.ExitButtonRegion;
        bool overExit = exit.Width > 0 && my == exit.Y && mx >= exit.X && mx < exit.X + exit.Width;
        if (overExit != _state.IsExitButtonHovered)
        {
            _state.IsExitButtonHovered = overExit;
            if (overExit) _ambianceEngine?.TriggerGameEvent(Cathedral.Audio.GameEventType.SmallInteraction);
        }

        if (!_state.IsLoadingReply && !_preview.IsActive && !_state.IsDiceRollActive && !_state.ConversationEnded)
        {
            int hovered = _ui.GetOptionIndexAt(my);
            if (hovered != _state.HoveredOptionIndex && hovered >= 0)
                _ambianceEngine?.TriggerGameEvent(Cathedral.Audio.GameEventType.SmallInteraction);
            _state.HoveredOptionIndex = hovered;
        }
    }

    public void OnMouseClick(int mx, int my)
    {
        if (_state.RequestedExit) return;

        // A mind's picture still appearing over the replies, or a reply still being written under
        // it: the press shows it whole.
        if (_preview.FinishShowing())
        {
            _ambianceEngine?.TriggerGameEvent(Cathedral.Audio.GameEventType.StrongInteraction);
            return;
        }

        // Footer exit button: LEAVE (normal exit after the tree ends, or on error)
        // or INTERRUPT (early exit mid-conversation, with consequences).
        var exit = _state.ExitButtonRegion;
        if (exit.Width > 0 && my == exit.Y && mx >= exit.X && mx < exit.X + exit.Width)
        {
            _ambianceEngine?.TriggerGameEvent(Cathedral.Audio.GameEventType.StrongInteraction);
            if (_state.ConversationEnded || _state.ErrorMessage != null)
                _state.RequestedExit = true;
            else
                InterruptConversation();
            return;
        }

        // Preview box CONTINUE — commit the replies and make them selectable. Answered BEFORE the
        // ended-conversation guard below, because the preview outlives the conversation: the closing
        // line's commit is what ends it, and the emotional coda is a second part queued behind that
        // line. Guarded the other way round, its CONTINUE was swallowed and, with the footer hidden
        // while a preview is up, the game had no way forward at all. The CLI's continue never went
        // through this guard, which is why every script passed.
        var pv = _state.PreviewContinueRegion;
        if (pv.Width > 0 && my == pv.Y && mx >= pv.X && mx < pv.X + pv.Width)
        {
            _ambianceEngine?.TriggerGameEvent(Cathedral.Audio.GameEventType.StrongInteraction);
            _state.IsPreviewHovered = false;
            _preview.TryContinue();
            return;
        }

        if (_state.ConversationEnded) return;

        if (_state.IsDiceRollActive && !_state.IsDiceRolling)
        {
            var r = _dice.ContinueButtonRegion;
            if (my == r.Y && mx >= r.X && mx < r.X + r.Width)
            {
                // Read the (possibly humor-modified) verdict BEFORE tearing the roll down, so the
                // committed outcome can never depend on what Hide() happens to leave behind.
                bool succeeded = _dice.IsCurrentlySuccess;
                _state.ClearDiceRoll();
                _dice.Hide();
                ResolveRoll(succeeded);
                return;
            }
            _dice.HandleHumorClick(mx, my);
            return;
        }
        // A reply written whole and about to close: the press closes it now.
        if (_writing != null && _preview.TryContinue()) return;

        if (_state.IsDiceRollActive || _state.IsLoadingNpcReplica
            || _state.IsLoadingReply || _state.IsLoadingReaction || _preview.IsActive) return;

        int idx = _ui.GetOptionIndexAt(my);
        if (idx < 0 || idx >= _state.Options.Count) return;
        _ambianceEngine?.TriggerGameEvent(Cathedral.Audio.GameEventType.StrongInteraction);
        if (_state.Options[idx].IsVoiced) OnOptionSelected(idx);
        else                              AskToSpeak(idx);
    }

    public void OnMouseWheel(float delta)
    {
        // The buffer owns and clamps the scroll position, so scrolling up runs off the top of the
        // conversation into the greyed narration history rather than into dead travel.
        if (delta > 0) _buffer.ScrollUp(3);
        else           _buffer.ScrollDown(3);
    }

    public void OnKeyPress(Keys key)
    {
        // ESC is deliberately NOT handled here: it opens the pause menu at the launcher level
        // (same as narration) and must never interrupt the conversation. Walking away is done
        // through the footer button (INTERRUPT while running, END once ended) — see OnMouseClick
        // and CliPressExitButton.
    }

    /// <summary>
    /// Early exit mid-conversation. Walking away is rude: the NPC still remembers the
    /// meeting (first contact), then affinity drops one step. Suspicious NPCs are left
    /// untouched — stepping them "down" the scale would paradoxically make them friends.
    /// </summary>
    private void InterruptConversation()
    {
        _npc.AffinityTable.MarkFirstContact(_partyMemberId);

        // Walking away costs standing, so it gets the same chip a resolved outcome would. The panel
        // closes on this very press, so the chip is never read here: it goes into the record, and the
        // narration puts it up as a result over the map (NarrativeController.KeepConversation).
        // One object does both: an ordinary outcome applies the step and words its own chip, and
        // stays silent when the step was a no-op. This used to adjust the table by hand and then
        // build a separate report describing what it had just done.
        var walkedOut = new AffinityIncrementOutcome(-1);
        walkedOut.ApplyTo(OutcomeContext.ForDialogue(_npc, _partyMemberId, _protagonist));
        if (walkedOut.ShowInUI) AppendOutcomeReports(new List<Outcome> { walkedOut });
        Record.Ending = DialogueEnding.Interrupted;
        Record.Came(new[] { walkedOut });

        Console.WriteLine(
            $"DialogueTreeController: Conversation with {_npc.DisplayName} interrupted — " +
            $"affinity now {_npc.AffinityTable.GetLevel(_partyMemberId)}");
        _state.RequestedExit = true;
    }

    // ── CLI driving surface (--cli) ───────────────────────────────────────────

    /// <summary>Snapshot of the conversation state a --cli `state` command reports.</summary>
    public (bool Loading, bool DiceActive, bool DiceRolling, bool Ended, string? Error, int OptionCount)
        CliSnapshot() => (
            _state.IsLoadingNpcReplica || _state.IsLoadingReply || _state.IsLoadingReaction,
            _state.IsDiceRollActive,
            _state.IsDiceRolling,
            _state.ConversationEnded,
            _state.ErrorMessage,
            _state.Options.Count);

    /// <summary>The replies, as (index, skill, text): the text is null while the mind has not been asked to speak.</summary>
    public IReadOnlyList<(int Index, string Skill, string? Text)> CliOptions()
        => _state.Options.Select((o, i) => (i, o.Skill.DisplayName, o.ReplicaText)).ToList();

    /// <summary>Say a reply by index. Returns an error string, or null on success.</summary>
    public string? CliSelectOption(int index)
    {
        if (CliOptionError(index) is { } error) return error;
        if (!_state.Options[index].IsVoiced)
            return $"{_state.Options[index].Skill.DisplayName} has not spoken yet: `click mind {index}` first";
        OnOptionSelected(index);
        return null;
    }

    /// <summary>Ask a mind to speak, by the index of its reply. Returns an error string, or null on success.</summary>
    public string? CliAskMind(int index)
    {
        if (CliOptionError(index) is { } error) return error;
        if (_state.Options[index].IsVoiced) return $"{_state.Options[index].Skill.DisplayName} has spoken already";
        // Through the click handler at the button's own cell, as the preview's CONTINUE is.
        if (CliOptionCell(index) is not { } cell) return $"mind {index} is not on screen";
        OnMouseClick(cell.X, cell.Y);
        return null;
    }

    private string? CliOptionError(int index)
    {
        if (_state.IsDiceRollActive)    return "a dice roll is in progress";
        if (_state.ConversationEnded)   return "the conversation has ended";
        if (_state.IsLoadingReply)      return "a mind is speaking";
        if (index < 0 || index >= _state.Options.Count)
            return $"option {index} out of range (have {_state.Options.Count})";
        return null;
    }

    /// <summary>Click the footer button: END after the conversation, INTERRUPT during it.</summary>
    public void CliPressExitButton()
    {
        if (_state.ConversationEnded || _state.ErrorMessage != null) _state.RequestedExit = true;
        else                                                        InterruptConversation();
    }

    /// <summary>Confirm the dice overlay's [ Continue ] button, if it is showing.</summary>
    public string? CliDiceContinue()
    {
        if (!_state.IsDiceRollActive) return "no dice roll is active";
        if (_state.IsDiceRolling)     return "dice are still rolling";
        bool succeeded = _dice.IsCurrentlySuccess;
        _state.ClearDiceRoll();
        _dice.Hide();
        ResolveRoll(succeeded);
        return null;
    }

    // ── --record: where a player would click ─────────────────────────────────

    /// <summary>The conversation's dice box, when a roll is on screen.</summary>
    public DiceRollComponent? CliDice => _state.IsDiceRollActive ? _dice : null;

    /// <summary>The CONTINUE a player would press now: the preview box's, else the settled dice box's.</summary>
    public (int X, int Y, int Width)? CliContinueSpan()
    {
        var pv = _state.PreviewContinueRegion;
        if (_preview.IsActive && pv.Width > 0) return pv;
        var r = _dice.ContinueButtonRegion;
        if (_state.IsDiceRollActive && !_state.IsDiceRolling && r.Width > 0) return r;
        return null;
    }

    /// <summary>The footer button (END / INTERRUPT), when it is drawn.</summary>
    public (int X, int Y, int Width)? CliExitSpan()
        => _state.ExitButtonRegion.Width > 0 ? _state.ExitButtonRegion : null;

    /// <summary>A cell that picks reply <paramref name="index"/>, found with the UI's own hit-test.</summary>
    public (int X, int Y)? CliOptionCell(int index)
    {
        for (int y = 0; y < Config.Terminal.MainHeight; y++)
            for (int x = 0; x < Config.Terminal.MainWidth; x++)
                if (_ui.GetOptionIndexAt(y) == index)
                {
                    // Step a few cells in from the row's first hit, onto the text rather than its margin.
                    int x2 = x;
                    while (x2 - x < 6 && _ui.GetOptionIndexAt(y) == index) x2++;
                    return (x2, y);
                }
        return null;
    }

    /// <summary>
    /// Whether the reply-generation preview box is up, its title, text and completeness: written and
    /// shown whole, CONTINUE offered (<see cref="PreviewSnapshot.Ready"/>).
    /// </summary>
    public (bool Active, string Title, string Text, bool Complete) CliPreview()
    {
        var s = _preview.Snapshot();
        return (s.Active, s.Title, s.DisplayText, s.Ready);
    }

    /// <summary>The log as last drawn: its window, its scroll and the replies in sight (<c>inspect dialogue-log</c>).</summary>
    public string CliLog => _ui.CliLog(_state.Options.Count, _state.Options.Count(o => o.IsVoiced));

    /// <summary>The faces over the conversation: who is in the light (<c>inspect portraits</c>).</summary>
    public string CliPortraits => _ui.CliPortraits;

    /// <summary>Whether a face over the conversation is still being drawn: `wait` outlasts it.</summary>
    public bool CliFacesPending => _ui.CliFacesPending;

    /// <summary>The preview box as the renderer reads it: its picture among the rest (<c>inspect picture</c>).</summary>
    public PreviewSnapshot CliPreviewSnapshot() => _preview.Snapshot();

    /// <summary>Press the preview box [ CONTINUE ] (commits the replies). Returns an error, or null.</summary>
    public string? CliPreviewContinue()
    {
        if (!_preview.IsActive)          return "no preview is active";
        if (!_preview.Snapshot().Ready) return "replies are still generating";
        // Through the click handler at the button's own cell, not straight to the preview: calling
        // TryContinue here once skipped a guard the mouse path applied, and a CONTINUE that did
        // nothing for a player passed in every script.
        var pv = _state.PreviewContinueRegion;
        if (pv.Width <= 0) return "the preview CONTINUE is not on screen";
        OnMouseClick(pv.X, pv.Y);
        return null;
    }

    // ── Shared-history writers ────────────────────────────────────────────────

    /// <summary>A line the NPC speaks. No modus mentis, so no header — renders as "Emma: …".</summary>
    private void AppendNpcLine(string text) => Append(new NarrationBlock(
        Type: NarrationBlockType.Speaking,
        ModusMentis: null!,
        Text: $"{Cathedral.Game.Npc.NpcLabelResolver.ShortLabelCapitalized(_npc)}: {text}",
        Actions: null,
        SpeakerName: _npc.DisplayName));

    /// <summary>A bracketed system note (conversation end).</summary>
    private void AppendSystemLine(string text) => Append(new NarrationBlock(
        Type: NarrationBlockType.Outcome,
        ModusMentis: null!,
        Text: text,
        Actions: null));

    /// <summary>
    /// What the conversation actually changed, as the very chips the narration panel uses for an
    /// action's outcome — same <see cref="Outcome"/> type, same severity colours, same centred
    /// band. A dialogue outcome and an action outcome should not look like different systems.
    /// <para>And the same sound: narration plays the outcome cue as its chips appear, so a conversation's
    /// chips arriving in silence read as a different, lesser event. Negative when anything went against
    /// the player, positive otherwise.</para>
    /// </summary>
    private void AppendOutcomeReports(List<Outcome> reports)
    {
        Append(new NarrationBlock(
            Type: NarrationBlockType.Outcome,
            ModusMentis: null!,
            Text: "",
            Actions: null,
            OutcomeReports: reports));
        if (reports.Count > 0)
            _ambianceEngine?.TriggerGameEvent(reports.Any(r => r.Severity == OutcomeSeverity.Negative)
                ? Cathedral.Audio.GameEventType.NegativeOutcome
                : Cathedral.Audio.GameEventType.PositiveOutcome);
    }

    private void Append(NarrationBlock block)
    {
        _buffer.AddBlock(block);
        _buffer.ScrollToBottom();   // follow the conversation unless the player scrolls back
    }

    // ── Phase: NPC speaks the current line ────────────────────────────────────

    private void BeginNpcSpeakPhase()
    {
        _state.Options.Clear();          // previous node's replies are no longer selectable
        _state.HoveredOptionIndex = -1;
        _state.IsLoadingNpcReplica = true;
        // No placeholder line: the wait is already shown as a greyed panel + "{npc} is thinking…".
        _ = Task.Run(NpcSpeakAsync);
    }

    /// <summary>
    /// The voice the person spoken to says their lines in (<see cref="NpcVoices"/>): theirs for the
    /// rest of the process, heard outside the head, a few steps away.
    /// </summary>
    private SpokenVoice NpcVoice => _npcVoice ??= new SpokenVoice(NpcVoices.For(_npc), NpcVoices.WhoOf(_npc));
    private SpokenVoice? _npcVoice;

    private async Task NpcSpeakAsync()
    {
        _preview.Reset();
        // The NPC's line streams into a preview box titled with the NPC name; on CONTINUE it is added
        // to the log and the minds that may answer are offered under it. The
        // transform restores real names (the rewrite streams the simpler placeholder names).
        var part = _preview.BeginPart(_npc.DisplayName.ToUpper(), NpcVoice, _context.Names.ToReal);
        try
        {
            string text = await _replicaWriter.WriteAsync(
                _npcSlotId, _currentNode.Replica, _context, addresseeRole: "you", subject: _tree.NpcDescription,
                preview: part.Sink, flavour: Cathedral.Game.Narrative.Sanitizer.PersonaFlavour.For(_npc));

            _state.IsLoadingNpcReplica = false;

            void CommitNpcLine()
            {
                AppendNpcLine(text);
                BeginOptionsPhase();
            }
            part.AttachCommit(CommitNpcLine);
            part.MarkComplete();
            _preview.EndProduction();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"DialogueTreeController: NPC speak failed: {ex.Message}");
            _preview.Reset();
            _state.IsLoadingNpcReplica = false;
            _state.ErrorMessage = ex.Message;
        }
    }

    // ── Phase: the minds offer to answer, and speak when asked ───────────────

    /// <summary>
    /// The minds that may answer, by name alone, under the line just heard. Nothing is written until
    /// the player asks one of them to speak: which mind would voice which answer is the fit's, at once.
    /// </summary>
    private void BeginOptionsPhase()
    {
        _state.Options = _optionGenerator.Offer(_currentNode, _protagonist, _context);
        if (_state.Options.Count == 0)
        {
            // Nobody has anything to say (or a malformed node with no replies): end gracefully.
            EndConversation();
            return;
        }
        Cathedral.Game.AreaArt.MindPictures.Warm(_state.Options.Select(o => o.Skill));

        // Appended to the shared scroll buffer as clickable lines — they flow with the conversation
        // text (and scroll with it) instead of floating over the log.
        _optionsBlock = new NarrationBlock(
            Type: NarrationBlockType.DialogueOptions,
            ModusMentis: null!,
            Text: "",
            Actions: null,
            DialogueOptions: _state.Options
                .Select(o => new DialogueOptionItem(o.Skill.DisplayName, DiceOf(o.Skill)))
                .ToList());
        Append(_optionsBlock);
    }

    /// <summary>
    /// The mind of reply <paramref name="index"/> writes it, in the box under its own picture. Once
    /// whole the box closes (<see cref="CloseReplyBox"/>) and the reply stands where the name did.
    /// </summary>
    private void AskToSpeak(int index)
    {
        var option = _state.Options[index];
        var line   = _optionsBlock!.DialogueOptions![index];
        _writing = option;
        _state.HoveredOptionIndex = -1;
        _state.IsLoadingReply = true;
        // Begun here and not on the task: the box is up on the very frame of the click.
        _preview.Reset();
        var part = _preview.BeginPart(option.Skill, _context.Names.ToReal);
        _ = Task.Run(() => VoiceReplyAsync(option, line, part));
    }

    private async Task VoiceReplyAsync(PlayerReplicaOption option, DialogueOptionItem line, PreviewPart part)
    {
        try
        {
            string text = await _optionGenerator.VoiceAsync(option, _context, _tree.Description, part.Sink);
            part.AttachCommit(() =>
            {
                option.ReplicaText = text;
                line.Text = text;
                _buffer.Refresh();
                _writing = null;
                _state.IsLoadingReply = false;
            });
            part.MarkComplete();
            _preview.EndProduction();
        }
        catch (Exception ex)
        {
            // The mind keeps its place by name: it can be asked again, or another can.
            Console.Error.WriteLine($"DialogueTreeController: {option.Skill.DisplayName} could not speak: {ex.Message}");
            _preview.Reset();
            _writing = null;
            _state.IsLoadingReply = false;
        }
    }

    /// <summary>The dice a modus mentis lends: its usable level, capped by what wounds leave of its organs.</summary>
    private int DiceOf(ModusMentis skill) => Math.Max(0, _protagonist.GetEffectiveModusMentisLevel(skill));

    // ── Phase: player selects a reply ─────────────────────────────────────────

    private void OnOptionSelected(int index)
    {
        var option = _state.Options[index];

        // The chosen reply stays visible inside the options group in the log: mark the block and
        // the renderer highlights the selected line (player colour) and greys out the others.
        // No separate "You: …" block — that would repeat the same text right below the group.
        // The minds never asked to speak leave the log with it: they said nothing.
        if (_optionsBlock != null)
        {
            _optionsBlock.SelectedDialogueOptionIndex = index;
            _buffer.Refresh();
        }
        _optionsBlock = null;
        // The one reply spoken; the options left unpicked never reach the journal.
        JournalRecorder.Line(_protagonist.DisplayName, option.ReplicaText!);
        Record.Said(option.ReplicaText!);

        // This reply's Modus Mentis contributes its level to the branch dice pool.
        _accumulatedDice += DiceOf(option.Skill);
        _chosenMMs.Add(option.Skill);
        _state.Options.Clear();

        switch (option.Option.Next)
        {
            case NpcLineNode npcNode:
                _currentNode = npcNode;
                // No separator: blocks already emit a trailing blank line, and segment rules are
                // owned by ConvertToHistory.
                BeginNpcSpeakPhase();
                break;

            case ResolutionNode resolution:
                BeginResolution(resolution);
                break;

            default:
                Console.Error.WriteLine("DialogueTreeController: option leads to an unknown node type.");
                EndConversation();
                break;
        }
    }

    // ── Phase: the single dice check at a branch end ──────────────────────────

    private void BeginResolution(ResolutionNode resolution)
    {
        _pendingResolution = resolution;

        // A forced node commits its result with no roll (e.g. the caught-red-handed "provoke" branch,
        // which always ends in a fight). No dice overlay, no accumulated-pool math.
        if (resolution.Mode != ResolutionMode.DiceCheck)
        {
            bool forcedSuccess = resolution.Mode == ResolutionMode.ForceSuccess;
            Console.WriteLine(
                $"DialogueTreeController: resolution '{resolution.NodeId}' forced → " +
                $"{(forcedSuccess ? "SUCCESS" : "FAILURE")} (no roll)");
            ResolveRoll(forcedSuccess);
            return;
        }

        int affinityBonus = _npc.AffinityTable.GetLevel(_partyMemberId).BonusDice();

        // What the protagonist is wearing, judged by this NPC's own social standing. A garment
        // only counts while actually worn, and only for the standing it flatters — so the same
        // coat that helps with a craftsman does nothing for a hermit.
        var social      = _npc.Archetype is NamedNpcArchetype named ? named.Social : null;
        int attireBonus = social is { } sc ? WearingDialogueBonus.For(_protagonist, sc) : 0;

        // A fair face helps with everyone, so unlike attire this one owes nothing to who is listening.
        int beautyBonus = _protagonist.BeautyDice;

        int diceCount     = Math.Clamp(affinityBonus + _accumulatedDice + attireBonus + beautyBonus, 1, 15);
        // An authored difficulty above the pool size is unreachable — DialogueSessionState already
        // clamps it, so clamp here too or the overlay would judge by a target the pool cannot meet.
        int difficulty    = Math.Clamp(resolution.Difficulty, 1, diceCount);

        string attireNote = social is { } s2 && attireBonus > 0
            ? $" + attire {attireBonus} for {s2} ({WearingDialogueBonus.Explain(_protagonist, s2)})"
            : "";
        Console.WriteLine(
            $"DialogueTreeController: resolution '{resolution.NodeId}' — {diceCount} dice " +
            $"(affinity {affinityBonus} + replica levels {_accumulatedDice} + beauty {beautyBonus}{attireNote}), " +
            $"difficulty {difficulty}" +
            (difficulty != resolution.Difficulty ? $" (authored {resolution.Difficulty}, clamped to the pool)" : ""));

        _state.StartDiceRoll(diceCount, difficulty);
        _dice.Start(diceCount, difficulty);
        int limit = HumorModifierLimit(_protagonist);
        if (limit > 0) _dice.EnableHumorModifiers(_protagonist.HumorQueues, limit);

        _ = Task.Run(async () =>
        {
            await Task.Delay(Config.Dice.AnimationDurationMs); // Let the animation play
            int[] values = RollResolution(diceCount, difficulty);
            _state.IsDiceRolling = false;
            _dice.Complete(values);
            // Same verdict cue as narration: a click so the reveal is heard even with no MIDI device,
            // then the success/failure sting. This roll previously settled in complete silence unless
            // a humor modifier was applied.
            _ambianceEngine?.TriggerGameEvent(Cathedral.Audio.GameEventType.StrongInteraction);
            _ambianceEngine?.TriggerGameEvent(_dice.IsCurrentlySuccess
                ? Cathedral.Audio.GameEventType.PositiveOutcome
                : Cathedral.Audio.GameEventType.NegativeOutcome);
        });
    }

    /// <param name="succeeded">
    /// The final verdict, already including any humor modifiers the player applied during the roll.
    /// Captured by the caller before the overlay is hidden.
    /// </param>
    private void ResolveRoll(bool succeeded)
    {
        var resolution = _pendingResolution;
        _pendingResolution = null;
        if (resolution == null) return;

        Console.WriteLine(
            $"DialogueTreeController: resolution '{resolution.NodeId}' → {(succeeded ? "SUCCESS" : "FAILURE")}");

        _state.IsLoadingReaction = true;

        _ = Task.Run(async () =>
        {
            _preview.Reset();
            // The NPC's closing line streams into a preview box titled with the NPC name, just like its
            // opening lines; XP, outcomes and the conversation end commit on the preview CONTINUE.
            var part = _preview.BeginPart(_npc.DisplayName.ToUpper(), NpcVoice, _context.Names.ToReal);

            // The NPC's closing line — one of the node's two authored replicas.
            string neutral = succeeded ? resolution.SuccessReplica : resolution.FailureReplica;
            string reaction;
            try
            {
                reaction = await _replicaWriter.WriteAsync(
                    _npcSlotId, neutral, _context, addresseeRole: "you", subject: _tree.NpcDescription,
                    preview: part.Sink, flavour: Cathedral.Game.Narrative.Sanitizer.PersonaFlavour.For(_npc));
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"DialogueTreeController: Resolution line failed: {ex.Message}");
                reaction = succeeded ? $"{Cathedral.Game.Npc.NpcLabelResolver.ShortLabelCapitalized(_npc)} nods." : $"{Cathedral.Game.Npc.NpcLabelResolver.ShortLabelCapitalized(_npc)} doesn't react.";
            }

            _state.IsLoadingReaction = false;

            // Captured ONCE, before the commit closure. A tree hands out a FRESH outcome set on every
            // access (SuccessOutcomes => new[] {…}, expression-bodied, because an outcome settles its
            // own wording at apply time and trees are registry singletons) — so reading it twice
            // builds two sets, and the emotion would be resolved against instances the commit never
            // applies. Same for the lessons, whose factory also logs when it refuses.
            var treeOutcomes = (succeeded ? _tree.SuccessOutcomes : _tree.FailureOutcomes).ToList();

            var lessons = new List<Outcome>();
            if (succeeded)
            {
                // The tree's own lesson, plus any the branch decided — see
                // DialogueTree.AdditionalGrantedModusMentisIds.
                var taught = new List<string?> { _tree.GrantedModusMentisId };
                taught.AddRange(_tree.LessonsFor(_npc, resolution));
                foreach (var id in taught.Distinct())
                {
                    var lesson = ModusMentisGrantOutcome.For(_protagonist, id);
                    if (lesson != null) lessons.Add(lesson);
                }
            }

            // A branch can legitimately change nothing (a failure with no failure-outcome). That case
            // used to be discovered inside the commit, which is too late for the emotional coda to
            // see it — and a conversation that came to nothing is precisely the misanthrope's news.
            // Built here instead, and applied below like any other. Nothing diverges from the old
            // placement: practice is awarded only on success and every tree carries success
            // outcomes, so "tree + lessons empty" and "everything empty" are the same condition.
            NoDialogueConsequenceOutcome? fallbackNothing =
                treeOutcomes.Count == 0 && lessons.Count == 0
                    ? new NoDialogueConsequenceOutcome(_npc.DisplayName)
                    : null;

            void CommitResolution()
            {
                // Award +1 XP to every learned speaking MM that voiced a chosen reply on this branch.
                // Through a report rather than a bare award, so each one earns its own chip below —
                // the experience a conversation teaches used to accrue in complete silence.
                var practiceReports = new List<Outcome>();
                if (succeeded)
                {
                    foreach (var mm in _chosenMMs.DistinctBy(m => m.ModusMentisId))
                    {
                        var practice = ModusMentisPracticeOutcome.For(_protagonist, mm);
                        if (practice == null) continue;
                        practice.ApplyTo(OutcomeContext.For(_protagonist, null, null));
                        if (practice.ShowInUI) practiceReports.Add(practice);
                    }
                }

                AppendNpcLine(reaction);

                // Apply the tree's success or failure outcome set (shared by every branch).
                var reports = new List<Outcome>();
                foreach (var outcome in treeOutcomes)
                {
                    Console.WriteLine($"DialogueTreeController: applying outcome — {outcome.DisplayName}");
                    // The outcome IS the chip now: applying it settles its own wording, and one
                    // that changed nothing never reports, so ShowInUI keeps it off the screen.
                    outcome.ApplyTo(OutcomeContext.ForDialogue(_npc, _partyMemberId, _protagonist));
                    reports.Add(outcome);
                }

                // The conversation's own lesson, on top of the experience the replies already earned.
                // Only on success: talking your way into a fight teaches nothing about talking. Built
                // above so the emotional coda can see it; applied here.
                foreach (var lesson in lessons)
                {
                    lesson.ApplyTo(OutcomeContext.For(_protagonist, null, null));
                    if (lesson.ShowInUI) reports.Add(lesson);
                }

                _npc.AffinityTable.MarkFirstContact(_partyMemberId);

                // The replies' own practice reads as the coda to what the conversation came to, so
                // it goes after the relation outcomes and after the tree's lesson.
                reports.AddRange(practiceReports);

                // A branch can legitimately change nothing (a failure with no failure-outcome), and
                // silence there reads as a bug — say so plainly instead.
                if (reports.Count == 0 && fallbackNothing != null)
                {
                    // Applied like any other, even though applying it does nothing: an outcome that
                    // reaches the player should always have gone through ApplyTo, which is what
                    // records it. This was the one that did not, so `expect-outcome` could not see
                    // the only outcome whose whole job is to be seen.
                    fallbackNothing.ApplyTo(OutcomeContext.ForDialogue(_npc, _partyMemberId, _protagonist));
                    reports.Add(fallbackNothing);
                }
                AppendOutcomeReports(reports);
                Record.Ending = succeeded ? DialogueEnding.Success : DialogueEnding.Failure;
                Record.Came(reports);

                EndConversation();
            }

            part.AttachCommit(CommitResolution);
            part.MarkComplete();

            // The emotional coda, in a preview part of its own so it lands on its own CONTINUE — the
            // same shape the narration path has. Resolved from what the conversation came to plus what
            // it taught, which is everything the player will see chipped a moment later.
            var plannedReports = new List<Outcome>(treeOutcomes);
            plannedReports.AddRange(lessons);
            if (fallbackNothing != null) plannedReports.Add(fallbackNothing);
            await GenerateEmotionPreviewAsync(plannedReports);

            _preview.EndProduction();
        });
    }

    /// <summary>
    /// Streams the conversation's emotional coda into a preview part of its own — the dialogue twin of
    /// <c>NarrativeController.GenerateEmotionPreviewAsync</c>.
    ///
    /// <para>The dialogue side exists at all because five of the outcome types a disposition can react
    /// to are reachable ONLY here: alms given, an introduction granted, an enmity cleared, a trade or
    /// a job opened, and a conversation that changed nothing. Without it, pride would never feel the
    /// refused alm and misanthropy would never be confirmed by a conversation that came to nothing.</para>
    ///
    /// <para>The actor is the protagonist rather than an acting party member: a conversation is always
    /// theirs — <c>_partyMemberId</c> is <c>protagonist.AffinityKey</c> — so there is no companion
    /// hand-off to honour here the way there is in narration.</para>
    ///
    /// <para>Silent when nothing matched, and a failure costs the coda alone: the conversation has
    /// already resolved and its outcomes are already committed to fire.</para>
    /// </summary>
    private async Task GenerateEmotionPreviewAsync(List<Outcome> plannedReports)
    {
        var felt = EmotionResolver.Resolve(_protagonist, plannedReports);
        if (felt == null) return;
        var emotion = felt.Value;

        try
        {
            var part = _preview.BeginPart(emotion.ModusMentis);
            string text = await _outcomeNarrator.NarrateEmotionAsync(
                emotion, System.Threading.CancellationToken.None, part.Sink);

            var chip = emotion.ToOutcome();
            part.AttachCommit(() =>
            {
                chip.ApplyTo(OutcomeContext.For(_protagonist, null, null));
                Record.Came(new[] { chip });
                Append(new NarrationBlock(
                    Type:        NarrationBlockType.Emotion,
                    ModusMentis: emotion.ModusMentis,
                    Text:        text,
                    Actions:     null,
                    OutcomeReports: new List<Outcome> { chip }));
                Console.WriteLine($"DialogueTreeController: emotion — {emotion.ModusMentis.ModusMentisId} felt "
                                + $"{chip.Humor.Name} x{emotion.Count} (spleen)");
            });
            part.MarkComplete();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"DialogueTreeController: emotion narration failed, skipping the coda: {ex.Message}");
        }
    }

    private void EndConversation()
    {
        AppendSystemLine("[The conversation has ended.]");
        _state.ConversationEnded = true;
    }
}
