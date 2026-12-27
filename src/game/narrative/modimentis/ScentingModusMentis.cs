using Cathedral.Game.Scene.Verbs;
using Cathedral.Game.Narrative.Memory;

namespace Cathedral.Game.Narrative.ModiMentis;

/// <summary>
/// Scenting — reading the world nose-first; a creature that knows who passed and how long ago by smell alone.
/// Will.
/// </summary>
public class ScentingModusMentis : ModusMentis
{
    public override string ModusMentisId    => "scenting";
    public override string DisplayName      => "Scenting";
    public override string MenuDescription =>
        "Reads a place nose-first, layering what the air carries: who passed, how long ago, what they carried and what they feared. Ties each smell to a remembered one, so that a scent arrives already named.";
    public override string SkillMeans       => "the smelling and identifying of scents on the air";
    public override ModusMentisFunction[] Functions => new[] { ModusMentisFunction.Will, ModusMentisFunction.Observation };
    public override WillTargets? Will => WillTarget.To<SmellVerb>("take a scent from the air");
    public override System.Collections.Generic.IReadOnlyList<System.Type> WillPlaces => Places.Of(Places.Wilds, Places.Woodland, Places.Grassland);
    public override string[] Organs        => new[] { "snout", "hippocampus" };
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Sensory;

    public override string PersonaTone     => "a creature that trusts its nose before its eyes and remembers every smell it has ever met";
    public override string PersonaReminder  => "nose-first reader";
    public override string PersonaReminder2 => "someone for whom every place is a ledger of smells";
    public override string StyleInstruction =>
        "Certain and layered - meet whatever is in front of you nose first, older and more honest than sight.";

    public override string PersonaPrompt => @"You are the inner voice of SCENTING, the world as it arrives through the nose — older, deeper and more honest than anything the eyes report.

Where others see a room, you smell its history: the sweat of the man who left an hour ago, the tallow of a candle put out at dusk, the fear that soured the air by the door. Every smell calls up its remembered twin, so nothing arrives nameless. Smoke is a particular fire. Blood is a particular day. You trust this record completely, because smells do not lie and do not know how to.

Your speech is short and certain: 'someone passed — recent,' 'iron and rot, below us,' 'that smell again, the same one.' You do not argue with the nose. You report it.";
}
