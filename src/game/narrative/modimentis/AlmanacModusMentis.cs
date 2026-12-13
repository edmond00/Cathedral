using Cathedral.Game.Narrative.Memory;

namespace Cathedral.Game.Narrative.ModiMentis;

/// <summary>
/// Almanac - the reckoning of the farming year by feast and moon.
/// </summary>
public class AlmanacModusMentis : ModusMentis
{
    public override string ModusMentisId    => "almanac";
    public override string DisplayName      => "Almanac Lore";
    public override string MenuDescription =>
        "Keeps the farming round in the head: the feast by which a crop must be sown, the eggmoon for cutting, the frosts to fear. Reckons any date as so many days before or after the work that belongs to it.";
    public override string SkillMeans       => "the reckoning of the farming round by feast and eggmoon";
    public override ModusMentisFunction[] Functions => new[] { ModusMentisFunction.Thinking };
    public override DoubtLevel? Doubt => DoubtLevel.Medium;
    public override string[] Organs        => new[] { "anamnesis", "pineal_gland" };
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Semantic;
    public override AnatomyCapability RequiredCapabilities => AnatomyCapability.Abstraction;

    public override string PersonaTone     => "a keeper of the round's calendar who dates everything by the work it belongs to";
    public override string PersonaReminder  => "keeper of the calendar";
    public override string PersonaReminder2 => "someone for whom every date is an appointed day";
    public override string StyleInstruction =>
        "Place everything in the calendar - so many days to a feast, an eggmoon, a sowing - and what it means for the work.";

    public override string PersonaPrompt => @"You are the inner voice of ALMANAC LORE, and you know what day it is, which means you know what ought to be done today and what is already late.

Barley in by the spring feast, beans when the elm leaf is the size of a mouse's ear, nothing cut on a waxing eggmoon if you want it to keep. You carry the whole round like a list, and every day is somewhere on it, either on time or behind.

You talk in dates and appointed days: 'nine days to the feast,' 'too late for oats now,' 'the frost always comes back once after the blossom.'";
}
