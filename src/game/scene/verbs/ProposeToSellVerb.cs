using System.Collections.Generic;
using Cathedral.Game.Dialogue.Affinity;
using Cathedral.Game.Dialogue.Tree;
using Cathedral.Game.Narrative;
using Cathedral.Game.Npc;

namespace Cathedral.Game.Scene.Verbs;

/// <summary>
/// Proposes to sell goods to an NPC who buys things made of some material (<see cref="NpcEntity.Buying"/>):
/// whatever the player carries of it, at a share of its worth when only part of it is.
/// On success it opens the propose-to-sell dialogue; only succeeding THAT dialogue opens the
/// sell menu. Gated to the NPC's premises, and to anyone who does not count
/// you an enemy — no introduction is needed (see <see cref="TradeGate"/>).
/// </summary>
public class ProposeToSellVerb : DialogueVerb
{
    public override string VerbId            => "propose_to_sell";
    public override string DisplayName       => "Propose to sell";
    public override int    BaseDifficulty    => 0;   // the action only meets the NPC, which is not rolled; the dialogue carries the real stakes
    protected override string DialogueTreeId => "propose_to_sell";

    protected override bool IsPossibleFor(Scene scene, PoV pov, Element target, PartyMember? actor = null)
    {
        if (target is not SceneNpc sceneNpc) return false;
        if (SleeperGate.IsAsleep(scene, pov, target)) return false;  // wake them first
        if (sceneNpc.Entity is not NpcEntity npc) return false;
        if (!npc.CanSpeak || !npc.IsAlive) return false;
        if (npc.Buying == null) return false;   // sells, perhaps, but buys nothing
        if (!scene.GetNpcsAt(pov.Where, pov.When).Exists(n => n.Id == sceneNpc.Id)) return false;

        return TradeGate.CanTrade(npc, actor, pov.Where);
    }

    public override string Verbatim(Scene scene, PoV pov, Element target)
    {
        var npc = (target as SceneNpc)?.Entity as NpcEntity;
        string goods = npc?.BuysMaterials is { Count: > 0 } m ? $"things of {Cathedral.Game.Npc.Trade.TradeMaterials.Join(m)}" : "goods";
        return $"meet {NpcPronoun(target)} to propose to sell {goods}";
    }

    public override IReadOnlyList<Outcome> SuccessReports(Scene scene, PoV pov, PartyMember actor, Element target)
    {
        if (target is not SceneNpc sceneNpc || sceneNpc.Entity is not NpcEntity npc)
            return System.Array.Empty<Outcome>();
        return new[] { new DialogueTriggerOutcome(npc, DialogueTreeRegistry.Instance.Get("propose_to_sell").TreeId) };
    }
}
