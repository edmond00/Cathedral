using System;
using System.Collections.Generic;
using Cathedral.Game.Narrative;
using Cathedral.Game.Scene.Reminescence;

using Cathedral.Game.Narrative.ModiMentis;

namespace Cathedral.Game.Scene.Verbs;

/// <summary>
/// REMEMBER — the only action available in the childhood reminescence phase.
/// All state changes are expressed as <see cref="Outcome"/> objects returned by
/// <see cref="SuccessReports"/>, which are applied in sequence by the caller.
/// </summary>
public class RememberVerb : Verb
{
    public override string VerbId         => "remember";
    public override string DisplayName    => "Remember";

    /// <summary>Remembering never fails, and its phase has nothing a penalty could take.</summary>
    public override IReadOnlyList<FailurePenalty> FailurePenalties(Element? target) => NoPenalty;
    public override int    BaseDifficulty => 0;

    /// <summary>A phase transition inward. Nothing in the hands reaches what is being reached for.</summary>
    public override ToolUsage ToolUse => ToolUsage.Excluded;

    /// <summary>What a success teaches: reaching back into your own childhood.</summary>
    public override string? GrantedModusMentisId(Element? target) => "introspection";
    public override char?  DifficultyGlyphOverride => '○';

    protected override bool IsPossibleFor(Scene scene, PoV pov, Element target, PartyMember? actor = null)
    {
        if (scene.Phase != NarrationPhase.ChildhoodReminescence) return false;
        return target is FragmentPointOfInterest;
    }

    public override string Verbatim(Scene scene, PoV pov, Element target)
    {
        if (target is FragmentPointOfInterest frag)
            // Fragment names carry their own article ("a whisper", "numbers and symbols"), so the
            // name goes in as a whole noun phrase. "what was this {name}" read "what was this a
            // whisper", and the narrator copied the broken phrase into the prose word for word.
            return $"try to remember {frag.Fragment.Name} from my childhood";
        return "try to remember";
    }

    public override IReadOnlyList<Outcome> SuccessReports(Scene scene, PoV pov, PartyMember actor, Element target)
    {
        if (target is not FragmentPointOfInterest fragmentPoi)
            throw new InvalidOperationException("RememberVerb target must be a FragmentPointOfInterest");

        var data    = fragmentPoi.Fragment;
        var outcome = data.Outcome;
        var origin  = scene.CurrentReminescenceId ?? "";
        var reports = new List<Outcome>();

        // Skills — visible positive chips; Apply() grants a fresh level-1 instance.
        foreach (var skillType in outcome.SkillTypes)
        {
            var template = ModusMentisRegistry.Instance.GetModusMentis(skillType);
            if (template == null)
                throw new InvalidOperationException(
                    $"RememberVerb: modusMentis '{skillType.Name}' is not registered "
                    + "(it needs a public parameterless constructor to be auto-registered).");

            reports.Add(new SkillAcquisitionOutcome(template));
        }

        // Items — visible positive chips; Apply() calls protagonist.AcquireItem().
        foreach (var itemFactory in outcome.Items)
            reports.Add(new ItemGrantOutcome(itemFactory()));

        // Coins — visible positive chips; Apply() credits the shared party wallet.
        foreach (var (coinType, amount) in outcome.Coins)
            reports.Add(new CoinGrantOutcome(Cathedral.Game.Economy.Money.LocalSystem.AtRank(coinType), amount));

        // Internal: childhood history mutation (location + fragment record).
        reports.Add(new ChildhoodHistoryOutcome(origin, data.Name, data.Summary, data.ContextSummary, outcome.SetChildhoodLocation));

        // Internal: scene state capture for the consumed fragment.
        reports.Add(new StateCaptureOutcome(fragmentPoi));

        // Internal: phase transition request consumed by NarrativeController.
        reports.Add(new ReminescenceTransitionOutcome(origin, outcome.NextReminescenceId, data.Name));

        return reports;
    }
}
