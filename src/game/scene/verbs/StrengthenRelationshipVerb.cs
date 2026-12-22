using Cathedral.Game.Dialogue.Tree;
using Cathedral.Game.Narrative;
using Cathedral.Game.Npc;

namespace Cathedral.Game.Scene.Verbs;

/// <summary>
/// Starts a "Strengthen Relationship" dialogue with an NPC the protagonist already knows.
/// Requires: target is a speakable NpcEntity, current affinity is NOT Stranger,
/// and the protagonist has at least one Speaking modus mentis.
/// </summary>
public class StrengthenRelationshipVerb : DialogueVerb
{
    public override string VerbId            => "strengthen_relationship";
    public override string DisplayName       => "Talk";
    public override int    BaseDifficulty    => 0;   // going over to speak is not rolled; the dialogue carries the stakes

    protected override bool IsPossibleFor(Scene scene, PoV pov, Element target, PartyMember? actor = null)
    {
        if (Listener(scene, pov, target) is not { } npc) return false;

        // Only for known party members (non-strangers)
        var partyMemberId = actor?.AffinityKey ?? "Protagonist";
        return !npc.AffinityTable.IsStranger(partyMemberId);
    }

    // The NPC (and their affinity) is named once in the prompt's attention line; the verbatim
    // refers back with the neutral pronoun — embedding the affinity display here used to double up
    // with the contextual label ("meet a distant acquaintance (my acquaintance …), to talk").
    public override string Verbatim(Scene scene, PoV pov, Element target)
        => $"talk with {NpcPronoun(target)} to grow closer";

    public override IReadOnlyList<Outcome> SuccessReports(Scene scene, PoV pov, PartyMember actor, Element target)
    {
        if (target is not SceneNpc sceneNpc || sceneNpc.Entity is not NpcEntity npc)
            return System.Array.Empty<Outcome>();
        return new[] { new DialogueTriggerOutcome(npc, DialogueTreeRegistry.Instance.Get("strengthen_relationship").TreeId) };
    }
}
