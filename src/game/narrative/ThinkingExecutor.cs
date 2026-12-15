using System;
using System.Threading;
using System.Threading.Tasks;
using Cathedral.LLM;
using Cathedral.Game.Npc;
using Cathedral.Game.Scene;
using Cathedral.Game.Scene.Verbs;
using Cathedral.Game.Narrative.Preview;

namespace Cathedral.Game.Narrative;

/// <summary>
/// Puts a thought, an intent and a refusal into a modus mentis's voice. It decides nothing: which
/// mind thinks of which act, which means may carry it out and whether it will are settled before a
/// word is written, by the fit (<see cref="Fit.Fit"/>, <see cref="Fit.MindPairing"/>) and the coded
/// rules above it. Each method builds the neutral meaning (<see cref="NeutralNarration"/>) and has
/// <see cref="PersonaRewriter"/> say it as the mind would; in playground mode the neutral text stands.
/// </summary>
public class ThinkingExecutor
{
    private readonly LlamaServerManager _llmManager;
    private readonly ModusMentisSlotManager _slotManager;
    private readonly PersonaRewriter _rewriter;

    public ThinkingExecutor(
        LlamaServerManager llmManager,
        ThinkingPromptConstructor promptConstructor,
        ModusMentisSlotManager slotManager)
    {
        _llmManager = llmManager;
        _slotManager = slotManager ?? throw new ArgumentNullException(nameof(slotManager));
        _rewriter = new PersonaRewriter(llmManager);
    }

    /// <summary>
    /// The thought: <paramref name="mind"/> notices <paramref name="about"/> and wants
    /// <paramref name="goal"/>. A will whose way is longer than the one step says the whole of it
    /// (<paramref name="way"/>). No means is named: who carries it out is asked afterwards, by a
    /// click on one of the means the thought leaves beside it. With no means at all in the body
    /// (<paramref name="noMeans"/>) the thought says so and lets the act go.
    /// </summary>
    public async Task<string> ThinkAsync(
        ModusMentis mind, NarrativeAnchor about, VerbAction goal, Scene.ActionPath? way,
        PartyMember actor, WorldContext worldContext, int locationId, bool isReminescence,
        PreviewPart? part, bool noMeans = false, CancellationToken ct = default)
    {
        int slot = await _slotManager.GetOrCreateSlotForModusMentisAsync(mind);
        _llmManager.ResetInstance(slot);

        // A person is named as the acting member knows them before any phrase is read off them.
        (about as INpcContextLabelStampable)?.StampContextLabel(actor, worldContext, locationId);
        // A description that is a clause ("a door that seems locked") is said as it stands.
        string target = about is ObservationObject { DescriptionIsClause: true } clause
            ? clause.NeutralPhrase : about.ToNaturalLanguageString();
        string goalPhrase = goal.ToNaturalLanguageString();
        string neutral = noMeans
            ? NeutralNarration.ReasoningNoMeans(target, goalPhrase, isReminescence)
            : way is { Steps.Count: > 1 } && mind.Will is { } will
            ? NeutralNarration.WillReasoningChain(target, way, "", will.PurposeOf(way), actor)
            : NeutralNarration.ReasoningChain(target, goalPhrase, "", isReminescence);
        Console.WriteLine($"ThinkingExecutor: [{mind.DisplayName}] thinks of '{goalPhrase}'");
        return await VoiceAsync(slot, mind, neutral, NarrationKind.Reasoning, part, ct);
    }

    /// <summary>
    /// A will shown a thing that offers it nothing: what it wants, and that this does nothing for
    /// it — or, with no way in the place at all (<paramref name="way"/> null), that only leaving
    /// offers it. Only a script reaches it: a will has no <c>?</c> on such a thing.
    /// </summary>
    public async Task<string> WillDeclinesAsync(
        ModusMentis will, NarrativeAnchor about, Scene.ActionPath? way, PartyMember actor,
        WorldContext worldContext, int locationId, PreviewPart? part, CancellationToken ct = default)
    {
        int slot = await _slotManager.GetOrCreateSlotForModusMentisAsync(will);
        _llmManager.ResetInstance(slot);
        (about as INpcContextLabelStampable)?.StampContextLabel(actor, worldContext, locationId);
        string target = about is ObservationObject { DescriptionIsClause: true } clause
            ? clause.NeutralPhrase : about.ToNaturalLanguageString();
        string neutral = way != null
            ? NeutralNarration.WillReasoningNotThisWay(target, way, will.Will!.PurposeOf(way), actor)
            : NeutralNarration.WillReasoningNotHere(target, will.Will!.Purpose);
        Console.WriteLine($"ThinkingExecutor: [{will.DisplayName}] wants nothing of '{target}'");
        return await VoiceAsync(slot, will, neutral, NarrationKind.Reasoning, part, ct);
    }

    /// <summary>
    /// The means takes the act on: <paramref name="goal"/> in <paramref name="means"/>'s own words,
    /// as an act waiting to be carried out at <paramref name="difficulty"/>.
    /// </summary>
    public async Task<ParsedNarrativeAction> IntendAsync(
        ModusMentis means, ModusMentis thinker, VerbAction goal, int difficulty,
        PreviewPart? part, CancellationToken ct = default)
    {
        int slot = await _slotManager.GetOrCreateSlotForModusMentisAsync(means);
        _llmManager.ResetInstance(slot);
        string goalPhrase = goal.ToNaturalLanguageString();

        // The forced prefix keeps the act an intent ("I will …"); the rest is the means' own wording.
        string styled = await _rewriter.RewriteAsync(
            slot, NeutralNarration.ActionIntent(goalPhrase, means.ActsDiscretely), NarrationKind.Action,
            means.PersonaReminder2, forcedPrefix: ActionPrefix, styleInstruction: means.StyleInstruction,
            preview: part?.NextSegment(), ct: ct, flavour: Cathedral.Game.Narrative.Sanitizer.PersonaFlavour.For(means));
        if (string.IsNullOrWhiteSpace(styled))
            styled = ActionPrefix + (means.ActsDiscretely ? "discreetly " : "") + goalPhrase;
        string bare = StripPrefix(styled, ActionPrefix);

        return new ParsedNarrativeAction
        {
            ActionModusMentisId = means.ModusMentisId,
            ActionModusMentis   = means,
            PreselectedOutcome  = goal,
            ActionText          = $"try to {bare}",
            DisplayText         = bare,
            NeutralActionText   = goalPhrase,
            ThinkingModusMentis = thinker,
            DifficultyLevel     = difficulty,
        };
    }

    /// <summary>The means refuses <paramref name="goal"/>, for <paramref name="reason"/> when a rule gave one.</summary>
    public async Task<string> RefuseAsync(
        ModusMentis means, VerbAction goal, string? reason, PreviewPart? part, CancellationToken ct = default)
    {
        int slot = await _slotManager.GetOrCreateSlotForModusMentisAsync(means);
        _llmManager.ResetInstance(slot);
        string goalPhrase = goal.ToNaturalLanguageString();
        string neutral = reason != null ? NeutralNarration.ActionRefusal(goalPhrase, reason)
                                        : NeutralNarration.ActionRefusal(goalPhrase);
        Console.WriteLine($"ThinkingExecutor: [{means.DisplayName}] refuses '{goalPhrase}'{(reason != null ? $" — {reason}" : "")}");
        return await VoiceAsync(slot, means, neutral, NarrationKind.Outcome, part, ct);
    }

    /// <summary>Rewrites <paramref name="neutral"/> in <paramref name="mm"/>'s voice; the neutral text when the rewrite comes back empty.</summary>
    private async Task<string> VoiceAsync(int slot, ModusMentis mm, string neutral, NarrationKind kind, PreviewPart? part, CancellationToken ct)
    {
        string text = await _rewriter.RewriteAsync(
            slot, neutral, kind, mm.PersonaReminder2, styleInstruction: mm.StyleInstruction, preview: part?.NextSegment(), ct: ct, flavour: Cathedral.Game.Narrative.Sanitizer.PersonaFlavour.For(mm));
        return string.IsNullOrWhiteSpace(text) ? neutral : text;
    }

    // ── Item combination (reasoning + reformulated action) ──────────────────────

    /// <summary>
    /// Reasons (in the action Modus Mentis's voice) about how a combined item helps the action.
    /// </summary>
    public async Task<string?> ExecuteItemReasoningAsync(
        ParsedNarrativeAction originalAction,
        Item item,
        NarrationNode node,
        Protagonist protagonist,
        WorldContext worldContext,
        CancellationToken cancellationToken = default,
        ILlmPreviewSink? preview = null)
    {
        var mm = originalAction.ActionModusMentis;
        if (mm == null) return null;

        int slot = await _slotManager.GetOrCreateSlotForModusMentisAsync(mm);
        _llmManager.ResetInstance(slot);
        string neutral = $"I could use {item.WithArticle()} to help me {ActionDisplay(originalAction)}.";
        return await _rewriter.RewriteAsync(slot, neutral, NarrationKind.Reasoning, mm.PersonaReminder2, styleInstruction: mm.StyleInstruction, preview: preview, ct: cancellationToken, flavour: Cathedral.Game.Narrative.Sanitizer.PersonaFlavour.For(mm));
    }

    /// <summary>
    /// Reformulates an action to incorporate a combined item, in the action Modus Mentis's voice.
    /// Returns the styled display text (the "I will " opening stripped, so it reads as a button label).
    /// <para>
    /// Generated exactly like the plain action above: the neutral sentence is the same
    /// <see cref="NeutralNarration.ActionIntent"/> "I will …" statement, the rewrite is GBNF-forced to
    /// open with the same literal, and the same literal is stripped off the answer. Without the forced
    /// prefix this path fell back to the kind's default "I ", and the persona wrote the deed as
    /// something already under way — "I slice into the pig's belly … using an arming sword" — where
    /// every other action button reads as an intention.
    /// </para>
    /// </summary>
    public async Task<string?> ExecuteItemReformulationAsync(
        ParsedNarrativeAction originalAction,
        Item item,
        NarrationNode node,
        Protagonist protagonist,
        WorldContext worldContext,
        CancellationToken cancellationToken = default,
        ILlmPreviewSink? preview = null)
    {
        var mm = originalAction.ActionModusMentis;
        if (mm == null) return null;

        int slot = await _slotManager.GetOrCreateSlotForModusMentisAsync(mm);
        _llmManager.ResetInstance(slot);
        string neutral = NeutralNarration.ActionIntent($"{ActionDisplay(originalAction)} using {item.WithArticle()}");
        string styled = await _rewriter.RewriteAsync(slot, neutral, NarrationKind.Action, mm.PersonaReminder2, forcedPrefix: ActionPrefix, styleInstruction: mm.StyleInstruction, preview: preview, ct: cancellationToken, flavour: Cathedral.Game.Narrative.Sanitizer.PersonaFlavour.For(mm));
        if (string.IsNullOrWhiteSpace(styled)) return null;
        return StripPrefix(styled, ActionPrefix);
    }

    /// <summary>
    /// The opening every action rewrite is generated behind, and stripped of afterwards to form the
    /// button label. It is <see cref="NeutralNarration.ActionIntent"/>'s opening, the GBNF forced
    /// prefix, and the fallback's opening — one literal, so the three cannot drift apart.
    /// </summary>
    private const string ActionPrefix = "I will ";

    private static string ActionDisplay(ParsedNarrativeAction action)
        => !string.IsNullOrWhiteSpace(action.DisplayText)
            ? action.DisplayText
            : StripTryToPrefix(action.ActionText ?? "");

    /// <summary>Drops a leading "try to " so an attempt phrase becomes the bare action used as a label.</summary>
    private static string StripTryToPrefix(string text) => StripPrefix(text, "try to ");

    /// <summary>Drops <paramref name="prefix"/> (case-insensitive) and surrounding whitespace if present.</summary>
    private static string StripPrefix(string text, string prefix)
        => text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? text.Substring(prefix.Length).Trim() : text.Trim();
}
