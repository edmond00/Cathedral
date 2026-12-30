using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.Dialogue.Tree.Trees;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.ModiMentis;
using Cathedral.Game.Npc;

namespace Cathedral.Game.Scene.Verbs;

/// <summary>
/// Asks an acquaintance what they hold of one event of history. One act for each opinion the person
/// carries (<see cref="HistoricalModusMentis"/>) and the asker does not, named by its event alone:
/// how they take it is what the conversation is for, and is said only when it is won
/// (<see cref="AskOfHistoryTree"/>).
///
/// <para><b>A hidden act</b> (<see cref="Verb.OnlyByWill"/>): nobody thinks of asking a weaver about
/// a battle three hundred rounds gone. Only a member who already carries a matter of history wants
/// to hear of what touches it, so a mind of history is what brings the question up.</para>
/// </summary>
public class AskOfHistoryVerb : SocialDialogueVerb
{
    public override string VerbId      => "ask_of_history";
    public override string DisplayName => "Ask Of History";

    protected override string DialogueTreeId => AskOfHistoryTree.Id;

    public override bool OnlyByWill => true;

    protected override bool IsPossibleFor(Scene scene, PoV pov, Element target, PartyMember? actor = null)
        => Available(scene, pov, target, actor) is { } npc && Untold(npc, actor).Any();

    /// <summary>The opinions <paramref name="npc"/> holds that <paramref name="actor"/> does not, of events the world knows.</summary>
    public static IEnumerable<HistoricalModusMentis> Untold(NpcEntity npc, PartyMember? actor)
        => npc.Combatant.ModiMentis.OfType<HistoricalModusMentis>()
              .Where(m => m.Event != null && (actor == null || m.HeldIn(actor) == null));

    public override string Verbatim(Scene scene, PoV pov, Element target)
        => $"ask {NpcPronoun(target)} about a matter of history";

    public override IEnumerable<VerbAction> ExpandViews(Scene scene, PoV pov, Element target, PartyMember? actor = null)
    {
        if (!IsPossible(scene, pov, target, actor) || Available(scene, pov, target, actor) is not { } npc) yield break;
        // Two opinions of one event would be one question asked twice, and the wording would say so:
        // a person is asked of an event once, and holds one opinion of it (NpcHistory).
        foreach (var mind in Untold(npc, actor))
            yield return new VerbAction(this, $"ask {NpcPronoun(target)} what {NpcSubjectPronoun(target)} knows of {mind.Title}", target, variant: mind);
    }

    public override IReadOnlyList<Outcome> SuccessReports(Scene scene, PoV pov, PartyMember actor, Element target, VerbAction view, Item? tool = null)
    {
        if (Available(scene, pov, target, actor) is not { } npc || view.Variant is not HistoricalModusMentis mind)
            return System.Array.Empty<Outcome>();
        return new Outcome[] { new DialogueTriggerOutcome(npc, AskOfHistoryTree.Id, new AskOfHistoryTree(mind)) };
    }
}
