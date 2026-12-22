using Cathedral.Game.Dialogue.Tree;
using Cathedral.Game.Narrative;
using Cathedral.Game.Npc;

namespace Cathedral.Game.Scene.Verbs;

/// <summary>
/// Starts a "Meet Stranger" dialogue with an NPC the protagonist has never spoken to.
/// Requires: target is a speakable NpcEntity, current affinity is Stranger,
/// and the protagonist has at least one Speaking modus mentis.
/// </summary>
public class MeetStrangerVerb : DialogueVerb
{
    public override string VerbId            => "meet_stranger";
    public override string DisplayName       => "Meet";
    public override int    BaseDifficulty    => 0;   // going over to speak is not rolled; the dialogue carries the stakes

    protected override bool IsPossibleFor(Scene scene, PoV pov, Element target, PartyMember? actor = null)
    {
        if (Listener(scene, pov, target) is not { } npc) return false;

        // Only for strangers
        var partyMemberId = actor?.AffinityKey ?? "Protagonist";
        return npc.AffinityTable.IsStranger(partyMemberId);
    }

    // Leads with the encounter itself — the introduction is only the intent behind it, since the
    // conversation proper is handled by the dialogue tree this verb triggers. The NPC is named once
    // in the prompt's attention line; the verbatim refers back with the neutral pronoun.
    public override string Verbatim(Scene scene, PoV pov, Element target)
        => $"strike up a conversation with {NpcPronoun(target)}, introducing myself";

    public override IReadOnlyList<Outcome> SuccessReports(Scene scene, PoV pov, PartyMember actor, Element target)
    {
        if (target is not SceneNpc sceneNpc || sceneNpc.Entity is not NpcEntity npc)
            return System.Array.Empty<Outcome>();
        return new[] { new DialogueTriggerOutcome(npc, DialogueTreeRegistry.Instance.Get("meet_stranger").TreeId) };
    }
}
