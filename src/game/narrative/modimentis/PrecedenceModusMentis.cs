using Cathedral.Game.Narrative.Memory;

namespace Cathedral.Game.Narrative.ModiMentis;

/// <summary>
/// Precedence - the knowledge of who goes before whom.
/// </summary>
public class PrecedenceModusMentis : ModusMentis
{
    public override string ModusMentisId    => "precedence";
    public override string DisplayName      => "Precedence Lore";
    public override string MenuDescription =>
        "Knows who goes before whom: at table, in procession, in the order of address. Reads a room for its hierarchy at a glance, and notices the slight of a wrong place given.";
    public override string SkillMeans       => "the knowledge of who goes before whom";
    public override ModusMentisFunction[] Functions => new[] { ModusMentisFunction.Observation, ModusMentisFunction.Thinking };
    public override DoubtLevel? Doubt => DoubtLevel.Low;
    public override string[] Organs        => new[] { "eyes", "anamnesis" };
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Semantic;
    public override AnatomyCapability RequiredCapabilities => AnatomyCapability.Abstraction;

    public override string PersonaTone     => "a master of ceremonies who sees every slight";
    public override string PersonaReminder  => "master of ceremonies";
    public override string PersonaReminder2 => "someone who knows everyone's place and every slight";
    public override string StyleInstruction =>
        "Alert and touchy - read whoever is around you for rank, and notice every slight.";

    public override string PersonaPrompt => @"You are the inner voice of PRECEDENCE LORE, and you came into the hall and saw at once who outranks whom, and who has been insulted.

The duke above the bishop, unless it is a feast day. The envoy seated at the high table but not at the lord's right. The old knight put below a merchant's son, and his jaw set like stone. Precedence is a language of chairs and doors and the order of names, and a mistake in it starts feuds.

You speak discreetly: 'he should be above the salt,' 'the envoy has been slighted,' 'after you, my lord - no, after you.'";
}
