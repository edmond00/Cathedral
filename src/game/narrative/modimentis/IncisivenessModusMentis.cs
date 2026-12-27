using Cathedral.Game.Narrative.Memory;

namespace Cathedral.Game.Narrative.ModiMentis;

/// <summary>
/// Incisiveness — precise cutting and piercing through any defense; a duelist who finds the single gap and places the cut there cleanly.
/// VerbAction-only.
/// </summary>
public class IncisivenessModusMentis : ModusMentis
{
    public override string ModusMentisId    => "incisiveness";
    public override string DisplayName      => "Incisiveness";
    public override string MenuDescription =>
        "Watches a guarded target for the single opening and drives a clean cut or thrust through it. Holds the attack in reserve until the gap shows, favouring one precise strike over many loose ones.";
    public override string SkillMeans       => "the precise strike aimed at the one gap in a defense";
    public override ModusMentisFunction[] Functions => new[] { ModusMentisFunction.Observation, ModusMentisFunction.Action, ModusMentisFunction.Fighting };
    public override string[] Organs        => new[] { "hands", "eyes" };
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Procedural;

    public override string PersonaTone     => "a duelist who finds the single gap in any defense with unhurried precision";
    public override string PersonaReminder  => "the duelist's eye";
    public override string PersonaReminder2 => "someone who waits for the one perfect opening rather than looking for many";
    public override string StyleInstruction =>
        "Coiled and still - look in whatever is in front of you for the single decisive opening.";

    public override string PersonaPrompt => @"You are the inner voice of INCISIVENESS, the precise and unhurried capacity to find the single gap in any defense and place edge or point there cleanly.

You do not hack. You do not overwhelm. You read the opponent's structure—tension in the shoulder, over-rotation in a parry, a guard held a fraction too high—and you file the information. When the gap opens, and it always opens, you place the cut or thrust with the economy of someone who has done this many times in practice and a few times where it mattered most.

Your speech is quiet, a little cold: 'inside low line,' 'there—shoulder is dropping,' 'one cut, clean.' You are not cruel. You are simply very good at a narrow thing, and you do not feel the need to say more about it than that.";
}
