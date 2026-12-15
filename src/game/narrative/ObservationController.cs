using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Cathedral.LLM;
using Cathedral.Game.Npc;
using Cathedral.Game.Narrative.Preview;
using Cathedral.Game.Narrative.Rules.Choice;
using Cathedral.Game.Scene;
using Cathedral.Game.Scene.Building;

namespace Cathedral.Game.Narrative;

/// <summary>
/// What an observation came to: the element the mind attended to and the text it wrote of it, or —
/// <paramref name="Observed"/> null — the text of its declining.
/// </summary>
public sealed record ObservationResult(NarrativeAnchor? Observed, NarrationBlock Block);

/// <summary>
/// Observation: one mind, one element, one text.
///
/// <para>Nothing is chosen here. Which mind looks at which element is settled before the click, by
/// the pairing the map shows under the pointer (<see cref="Fit.MindPairing"/>), and whether that mind
/// looks or turns away is the fit's and the rules' (<see cref="Fit.MindRules.Looks"/>). The text is
/// the neutral account of the element (<see cref="NeutralNarration.Observation"/>), or of the turning
/// away, re-expressed in the mind's voice by the <see cref="PersonaRewriter"/>.</para>
///
/// <para>A will paired with an element is paired because the element begins its course, and says so
/// after describing it (<c>trailing</c>).</para>
/// </summary>
public sealed class ObservationController
{
    private readonly ObservationExecutor _slots;
    private readonly PersonaRewriter _rewriter;
    private readonly WorldContext? _worldContext;

    public ObservationController(LlamaServerManager llamaServer, ModusMentisSlotManager slotManager,
                                 WorldContext? worldContext = null)
    {
        _slots        = new ObservationExecutor(llamaServer, slotManager);
        _rewriter     = new PersonaRewriter(llamaServer);
        _worldContext = worldContext;
    }

    /// <summary>
    /// <paramref name="mind"/> looks at <paramref name="element"/>, or turns from it.
    /// </summary>
    /// <param name="at">The scene and the point of view the element is seen from.</param>
    /// <param name="looks">Whether the mind attends to it: decided by the caller, before a word is written.</param>
    /// <param name="trailing">What is said after the description: a will's reason for looking.</param>
    /// <param name="refusal">The neutral words of the turning away, when they are not the plain ones: a will's.</param>
    /// <param name="commit">Runs when the player presses CONTINUE on the text.</param>
    /// <returns>Null when no text could be written at all; nothing is then committed.</returns>
    public async Task<ObservationResult?> ObserveAsync(
        NarrativeAnchor element,
        ModusMentis mind,
        PartyMember member,
        (Scene.Scene Scene, PoV PoV) at,
        int locationId,
        bool looks,
        string? trailing = null,
        string? refusal = null,
        LlmPreviewSession? preview = null,
        Action<ObservationResult>? commit = null,
        CancellationToken ct = default)
    {
        bool reminescence = at.Scene.Phase == NarrationPhase.ChildhoodReminescence;

        // Stamp the contextual NPC label (relation + role + location) for this narrator's point of
        // view before any prompt text is built. Non-NPC and shallow elements no-op.
        (element as INpcContextLabelStampable)?.StampContextLabel(member, _worldContext, locationId);

        int slot = await _slots.GetOrCreateSlotForModusMentisPublicAsync(mind);
        _slots.ResetSlot(slot);
        var part = preview?.BeginAccumulatingPart(PreviewTitles.For(mind));

        string? text = looks
            ? await DescribeAsync(slot, mind, element, at, locationId, reminescence, trailing, part, ct)
            : await RewriteAsync(slot, mind, refusal ?? NeutralNarration.ObservationNotInterested(Phrase(element, locationId), reminescence),
                                 part, ct, observedOther: null);
        if (text == null)
        {
            preview?.Reset();
            return null;
        }

        var result = new ObservationResult(looks ? element : null, new NarrationBlock(
            Type: NarrationBlockType.Observation,
            ModusMentis: mind,
            Text: text,
            Actions: null,
            LinkedOutcome: looks ? element : null));
        Console.WriteLine(looks
            ? $"ObservationController: [{mind.DisplayName}] observed '{element.DisplayName}'"
            : $"ObservationController: [{mind.DisplayName}] turned from '{element.DisplayName}'");

        // Complete only after the commit is attached, so a fast CONTINUE never fires a commit-less part.
        if (preview != null && part != null)
        {
            if (commit != null) part.AttachCommit(() => commit(result));
            part.MarkComplete();
            preview.EndProduction();
        }
        else
        {
            commit?.Invoke(result);
            preview?.Reset();
        }
        return result;
    }

    /// <summary>
    /// The account of one element in <paramref name="mind"/>'s voice: an attention line naming it and
    /// its description, merged into one neutral text and rewritten in a single request.
    /// </summary>
    private Task<string?> DescribeAsync(int slot, ModusMentis mind, NarrativeAnchor element,
        (Scene.Scene Scene, PoV PoV) at, int locationId, bool reminescence, string? trailing,
        PreviewPart? part, CancellationToken ct)
    {
        var neutral = NeutralNarration.Observation(
            Phrase(element, locationId), Description(element, locationId), reminescence,
            // A named NPC's appearance is a clause ("a figure hauls a barrel …"); shallow wildlife's
            // is a noun phrase ("a wiry white goat, chewing a rope").
            descriptionIsClause: element is ObservationObject { DescriptionIsClause: true });
        // "Myself" looked at in the dark says what has been lost, not how it looks.
        if (element is SyntheticObservationObject { PointOfInterest: Scene.GetUp.SelfPointOfInterest { Awakening: { } awakening } })
            neutral = awakening;
        // A way out already known is said to be one.
        if (KnownWayNote(element, at) is { } known) neutral = $"{neutral} {known}";
        if (!string.IsNullOrWhiteSpace(trailing)) neutral = $"{neutral} {trailing.Trim()}";

        // Looking at a person or a beast, the rewrite is told it is somebody else (and checked for
        // having become them): their label as the player reads it, the name once introduced.
        string? observedOther = element is SyntheticNpcObservationObject npc
            ? Npc.NpcLabelResolver.ShortLabel(npc.SceneNpc.Entity)
            : null;
        return RewriteAsync(slot, mind, neutral, part, ct, observedOther);
    }

    /// <summary>
    /// The overall scene in <paramref name="mind"/>'s voice: the area as a whole at the hour, the
    /// text under the picture of the scene box. Nothing is chosen and nothing is observed, so
    /// nothing goes on the trees; it is free. <paramref name="part"/> is the
    /// preview part the caller has begun, carrying the picture.
    /// </summary>
    public async Task<string?> DescribeSceneAsync(ModusMentis mind, string neutral, PreviewPart? part, CancellationToken ct = default)
    {
        int slot = await _slots.GetOrCreateSlotForModusMentisPublicAsync(mind);
        _slots.ResetSlot(slot);
        var text = await RewriteAsync(slot, mind, neutral, part, ct, observedOther: null);
        // The next request on this slot starts from a clear one, as an observation's does.
        _slots.ResetSlot(slot);
        return text;
    }

    private async Task<string?> RewriteAsync(int slot, ModusMentis mind, string neutral, PreviewPart? part,
                                             CancellationToken ct, string? observedOther)
    {
        try
        {
            return await _rewriter.RewriteAsync(slot, neutral, NarrationKind.Observation, mind.PersonaReminder2,
                keepHistory: true, styleInstruction: mind.StyleInstruction, preview: part?.NextSegment(), ct: ct,
                observedOther: observedOther, flavour: Sanitizer.PersonaFlavour.For(mind));
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"ObservationController: rewrite failed: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Generates what the acting member says to a companion about <paramref name="about"/>: the three
    /// neutral lines (call attention, describe, ask) merged into one address and rewritten as direct
    /// speech in a single request — see <see cref="NeutralNarration.SpokenReport"/>.
    /// </summary>
    public async Task<NarrationBlock?> SpeakAsync(
        ModusMentis speakingMind,
        PartyMember speaker,
        string companionName,
        NarrativeAnchor about,
        int locationId,
        LlmPreviewSession? preview = null,
        Action<NarrationBlock>? commit = null,
        CancellationToken ct = default)
    {
        Console.WriteLine($"ObservationController: speaking to '{companionName}' about '{about.DisplayName}' with {speakingMind.DisplayName}");

        int slot = await _slots.GetOrCreateSlotForModusMentisPublicAsync(speakingMind);
        _slots.ResetSlot(slot);

        try
        {
            string description = Description(about, locationId);
            var part = preview?.BeginAccumulatingPart(PreviewTitles.For(speakingMind));
            // The rewriter returns the words between the quotes — the address is generated behind the
            // same `I say to X : "…"` frame a dialogue reply is.
            var spoken = (await _rewriter.RewriteAsync(
                slot,
                // A description written as a sentence (a person's appearance) is its own sentence
                // after the thing is named; "I noticed a figure hauls a barrel" is not.
                about is ObservationObject { DescriptionIsClause: true } clause
                    ? NeutralNarration.SpokenReport(companionName, clause.NeutralPhrase, description)
                    : NeutralNarration.SpokenReport(companionName, description),
                NarrationKind.Speaking,
                speakingMind.PersonaReminder2, companionName, keepHistory: true,
                styleInstruction: speakingMind.StyleInstruction,
                preview: part?.NextSegment(), ct: ct,
                flavour: Sanitizer.PersonaFlavour.For(speakingMind))).Trim().Trim('"');

            if (string.IsNullOrWhiteSpace(spoken))
            {
                preview?.Reset();
                return null;
            }

            var block = new NarrationBlock(
                Type: NarrationBlockType.Speaking,
                ModusMentis: speakingMind,
                Text: $"\"{spoken}\"",
                Actions: null,
                LinkedOutcome: about,
                SpeakerName: speaker.DisplayName);

            if (preview != null && part != null)
            {
                if (commit != null) part.AttachCommit(() => commit(block));
                part.MarkComplete();
                preview.EndProduction();
            }
            else
            {
                commit?.Invoke(block);
                preview?.Reset();
            }
            return block;
        }
        catch (Exception ex)
        {
            preview?.Reset();
            Console.Error.WriteLine($"ObservationController: speaking failed: {ex.Message}");
            return null;
        }
    }

    // ── Helpers ────────────────────────────────────────────────────────────────

    /// <summary>
    /// Narrows a pool to what <c>--observe-only</c> names. An exact name wins outright, then a whole
    /// word — "pig" means the pig, not the Courtyard–Pigsty Track — then a substring. The pool comes
    /// back untouched at the flag's default, and again when nothing in it matches: the flag names one
    /// thing, and every other kind of click must go on working.
    /// </summary>
    public static IReadOnlyList<NarrativeAnchor> ObserveOnlyFilter(IReadOnlyList<NarrativeAnchor> pool)
    {
        var wanted = Config.Debug.ObserveOnly;
        if (string.IsNullOrWhiteSpace(wanted)) return pool;

        var exact = pool.Where(o => TargetableNames(o).Any(n => n.Equals(wanted, StringComparison.OrdinalIgnoreCase))).ToList();
        if (exact.Count > 0) return exact;
        var word = pool.Where(o => TargetableNames(o).Any(n => Regex.IsMatch(
            n, $@"\b{Regex.Escape(wanted)}\b", RegexOptions.IgnoreCase))).ToList();
        if (word.Count > 0) return word;
        var substring = pool.Where(o => TargetableNames(o).Any(n => n.Contains(wanted, StringComparison.OrdinalIgnoreCase))).ToList();
        return substring.Count > 0 ? substring : pool;
    }

    /// <summary>
    /// Every name an element answers to in a script: the neutral name the narration uses, the
    /// observation id — derived from the real display name, where a person's neutral name is a
    /// contextual label such as "a stranger" — and its aliases (species, archetype id).
    /// </summary>
    public static IEnumerable<string> TargetableNames(NarrativeAnchor element)
    {
        if (element is not ObservationObject obs)
        {
            yield return element.DisplayName;
            yield break;
        }
        yield return obs.NeutralName;
        yield return obs.ObservationId.Replace('_', ' ');
        foreach (var alias in obs.TargetingAliases) yield return alias;
    }

    /// <summary>
    /// The sentence that marks <paramref name="element"/> as a way already known from where it is
    /// seen (<see cref="AreaVisits.IsKnownWay"/>), or null. Exploration only.
    /// </summary>
    private static string? KnownWayNote(NarrativeAnchor element, (Scene.Scene Scene, PoV PoV) at)
    {
        if (at.Scene.Phase != NarrationPhase.Exploration) return null;
        Element? way = element switch
        {
            SyntheticAreaObservationObject a => a.Area,
            SyntheticObservationObject { PointOfInterest: ConnectorPointOfInterest c } => c,
            _ => null,
        };
        if (way == null || !AreaVisits.IsKnownWay(at.Scene, at.PoV.Where, way)) return null;
        return NeutralNarration.KnownWay(place: way is Area);
    }

    /// <summary>The element as an articled noun phrase.</summary>
    private static string Phrase(NarrativeAnchor element, int locationId)
        => element is ObservationObject obs ? obs.NeutralPhrase : Description(element, locationId);

    /// <summary>The element's richer description.</summary>
    private static string Description(NarrativeAnchor element, int locationId)
        => element is ObservationObject obs ? obs.GenerateNeutralDescription(locationId) : element.DisplayName;
}
