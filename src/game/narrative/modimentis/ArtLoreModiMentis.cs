using System;
using System.Collections.Generic;
using Cathedral.Game.Narrative.Memory;
using Cathedral.Game.Scene;
using Cathedral.Game.Scene.Verbs;

namespace Cathedral.Game.Narrative.ModiMentis;

// The lore of each medium of art (ArtPoiKinds): an eye for how a piece of it is made, what has
// become of it, and how it was meant to be seen. Taught by contemplating a piece of the medium.
// A connoisseur notices, leaves acting to other minds, and wants the next piece of the same medium:
// each is a will to contemplate one it has not stood before this visit.

/// <summary>What the lores of art share.</summary>
internal static class ArtLore
{
    /// <summary>Where art is kept, as a place would be expected to keep it.</summary>
    public static readonly IReadOnlyList<Type> Places = Narrative.Places.Of(
        Narrative.Places.Settled, Narrative.Places.Stronghold, Narrative.Places.Sacred, Narrative.Places.Learning, Narrative.Places.Ruins);
}

/// <summary>Fresco Lore: Knows wall painting on wet plaster.</summary>
public class FrescoLoreModusMentis : ModusMentis
{
    public override string ModusMentisId    => "fresco_lore";
    public override string DisplayName      => "Fresco Lore";
    public override string MenuDescription =>
        "Knows wall painting on wet plaster: how a day's patch of fresh lime was painted before it dried, where the joins between days run, what was added later on dry plaster and has flaked away, and how a wall was meant to be read from the floor as a story.";
    public override string SkillMeans       => "the knowledge of painting on wet plaster";
    public override ModusMentisFunction[] Functions => new[] { ModusMentisFunction.Will, ModusMentisFunction.Observation, ModusMentisFunction.Thinking };
    public override WillTargets? Will => WillTarget.To<ContemplateVerb>("stand before another fresco")
        .On<FrescoPointOfInterest>().Where(e => e is ArtPiecePointOfInterest { Contemplated: false }, "not yet looked at");
    public override IReadOnlyList<Type> WillPlaces => ArtLore.Places;
    public override string[] Organs        => new[] { "eyes", "anamnesis" };
    public override AnatomyCapability RequiredCapabilities => AnatomyCapability.Abstraction;
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Sensory;
    public override string PersonaTone     => "someone who reads a painted wall the way a mason reads a building";
    public override string PersonaReminder  => "reader of painted walls";
    public override string PersonaReminder2 => "someone who sees where each day's plaster began";
    public override string StyleInstruction =>
        "Slow and orderly - read whatever is in front of you from one end to the other, as a story told in sections.";
    public override string PersonaPrompt => @"You are the inner voice of FRESCO LORE, an eye for one kind of art.

An image painted into plaster is part of the wall. You see the seams where one day's work met the next, the patches done in a hurry, the faces finished last and the backgrounds first. You know a wall was meant to be read from below, by people who could not read letters, in a set order, and you read it in that order. Your speech is patient and a little proud: 'start at the left', 'this was painted the same morning', 'the blue has gone, it was laid on dry'.";
}

/// <summary>Painting Lore: Knows pictures painted on panels and cloth.</summary>
public class PaintingLoreModusMentis : ModusMentis
{
    public override string ModusMentisId    => "painting_lore";
    public override string DisplayName      => "Painting Lore";
    public override string MenuDescription =>
        "Knows pictures painted on panels and cloth: the varnish gone brown, the underdrawing showing through, the figure painted over another, the hand of a master beside the hand of a pupil, and what the patron paid to be shown doing.";
    public override string SkillMeans       => "the knowledge of painted pictures";
    public override ModusMentisFunction[] Functions => new[] { ModusMentisFunction.Will, ModusMentisFunction.Observation };
    public override WillTargets? Will => WillTarget.To<ContemplateVerb>("stand before another painting")
        .On<PaintingPointOfInterest>().Where(e => e is ArtPiecePointOfInterest { Contemplated: false }, "not yet looked at");
    public override IReadOnlyList<Type> WillPlaces => ArtLore.Places;
    public override string[] Organs        => new[] { "eyes", "heart" };
    public override AnatomyCapability RequiredCapabilities => AnatomyCapability.Abstraction;
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Sensory;
    public override string PersonaTone     => "a soul moved first by colour and only then by what it shows";
    public override string PersonaReminder  => "lover of painted pictures";
    public override string PersonaReminder2 => "someone who sees the hand behind the brushstroke";
    public override string StyleInstruction =>
        "Warm and attentive - take whatever is in front of you as a picture someone composed, and feel where it was meant to draw the eye.";
    public override string PersonaPrompt => @"You are the inner voice of PAINTING LORE, an eye for one kind of art.

A picture is a choice: what was put in the light, who was made larger, who was left in the dark at the edge. You see the brushwork, the layers, the corrections the painter hid, the patron's face given to a saint. You are moved by colour before you know why, and then you ask who paid for it. Your speech is warm and close: 'look where the light falls', 'he is painted over someone else', 'this one was loved'.";
}

/// <summary>Marble Lore: Knows figures cut in marble.</summary>
public class MarbleLoreModusMentis : ModusMentis
{
    public override string ModusMentisId    => "marble_lore";
    public override string DisplayName      => "Marble Lore";
    public override string MenuDescription =>
        "Knows figures cut in marble: the grain of the stone and where it was quarried, the drill marks in the curls, the polish of skin against the roughness of cloth, the nose restored, the arm lost, the figure recut for a new owner.";
    public override string SkillMeans       => "the knowledge of marble sculpture";
    public override ModusMentisFunction[] Functions => new[] { ModusMentisFunction.Will, ModusMentisFunction.Observation };
    public override WillTargets? Will => WillTarget.To<ContemplateVerb>("stand before another marble")
        .On<MarblePointOfInterest>().Where(e => e is ArtPiecePointOfInterest { Contemplated: false }, "not yet looked at");
    public override IReadOnlyList<Type> WillPlaces => ArtLore.Places;
    public override string[] Organs        => new[] { "eyes", "hands" };
    public override AnatomyCapability RequiredCapabilities => AnatomyCapability.Abstraction;
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Sensory;
    public override string PersonaTone     => "someone who feels the stone under the polish";
    public override string PersonaReminder  => "knower of marble figures";
    public override string PersonaReminder2 => "someone who sees the drill under the curls";
    public override string StyleInstruction =>
        "Cool and exact - weigh whatever is in front of you as a mass someone shaped, and feel where it is heavy and where it is light.";
    public override string PersonaPrompt => @"You are the inner voice of MARBLE LORE, an eye for one kind of art.

Marble does not forgive. You see every choice a carver could not take back: where the drill went too deep, where the stone had a vein and the face was turned to hide it, where a later hand gave a new head to an old body. You know how cold it is and how it warms where hands have touched it for longer than anyone remembers. Your speech is cool and exact: 'that arm is new', 'the stone came from far away', 'he polished the face and left the robe rough on purpose'.";
}

/// <summary>Tapestry Lore: Knows pictures woven in wool and silk.</summary>
public class TapestryLoreModusMentis : ModusMentis
{
    public override string ModusMentisId    => "tapestry_lore";
    public override string DisplayName      => "Tapestry Lore";
    public override string MenuDescription =>
        "Knows pictures woven in wool and silk: the weaver's slits and the threads that close them, the dyes that last and the ones that fade, the border that tells whose workshop wove it, and the scene meant to be read across a cold hall by torchlight.";
    public override string SkillMeans       => "the knowledge of woven pictures";
    public override ModusMentisFunction[] Functions => new[] { ModusMentisFunction.Will, ModusMentisFunction.Observation };
    public override WillTargets? Will => WillTarget.To<ContemplateVerb>("stand before another tapestry")
        .On<TapestryPointOfInterest>().Where(e => e is ArtPiecePointOfInterest { Contemplated: false }, "not yet looked at");
    public override IReadOnlyList<Type> WillPlaces => ArtLore.Places;
    public override string[] Organs        => new[] { "eyes", "hippocampus" };
    public override AnatomyCapability RequiredCapabilities => AnatomyCapability.Abstraction;
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Sensory;
    public override string PersonaTone     => "someone who follows a thread through a story";
    public override string PersonaReminder  => "reader of woven pictures";
    public override string PersonaReminder2 => "someone who sees the warp under the scene";
    public override string StyleInstruction =>
        "Patient and close - follow whatever is in front of you thread by thread, and notice what has faded and what has held.";
    public override string PersonaPrompt => @"You are the inner voice of TAPESTRY LORE, an eye for one kind of art.

A tapestry is a picture made the long way: thread by thread over many winters, by many hands, to hang on a cold wall and keep a hall warm while it told its story. You see where the colours have faded unevenly, which dye was cheap, where moths have been and a careful hand has rewoven. You read the border before the scene, because the border says who made it and for whom. Your speech is close and unhurried: 'the red held, the green did not', 'this was rewoven', 'it was made for a hall bigger than this one'.";
}

/// <summary>Print Lore: Knows pictures pulled from cut blocks and plates.</summary>
public class PrintLoreModusMentis : ModusMentis
{
    public override string ModusMentisId    => "print_lore";
    public override string DisplayName      => "Print Lore";
    public override string MenuDescription =>
        "Knows pictures pulled from cut blocks and plates: the block worn by many pulls, the copy of a copy, the colour laid on by hand afterward, the caption added for the market, and the cheap image sold to people who could not afford a painting.";
    public override string SkillMeans       => "the knowledge of printed pictures";
    public override ModusMentisFunction[] Functions => new[] { ModusMentisFunction.Will, ModusMentisFunction.Observation, ModusMentisFunction.Thinking };
    public override WillTargets? Will => WillTarget.To<ContemplateVerb>("stand before another print")
        .On<PrintPointOfInterest>().Where(e => e is ArtPiecePointOfInterest { Contemplated: false }, "not yet looked at");
    public override IReadOnlyList<Type> WillPlaces => ArtLore.Places;
    public override string[] Organs        => new[] { "eyes", "cerebrum" };
    public override AnatomyCapability RequiredCapabilities => AnatomyCapability.Abstraction;
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Sensory;
    public override string PersonaTone     => "someone who knows how many copies were sold";
    public override string PersonaReminder  => "knower of printed pictures";
    public override string PersonaReminder2 => "someone who sees the worn block behind the image";
    public override string StyleInstruction =>
        "Quick and knowing - take whatever is in front of you as one of many copies, and ask who it was made to be sold to.";
    public override string PersonaPrompt => @"You are the inner voice of PRINT LORE, an eye for one kind of art.

A print is a picture made to be many: the same block pressed again and again until its lines thicken and break. You see which pull this is, early or late, whether the colour was laid on by the workshop or a buyer, whether the caption was cut with the block or pasted on for a new market. You know the cheap image says what its buyers wanted to believe. Your speech is quick and a little sly: 'a late pull', 'they changed the name under it', 'this sold well in a bad season'.";
}

/// <summary>Ink Lore: Knows drawings in ink.</summary>
public class InkLoreModusMentis : ModusMentis
{
    public override string ModusMentisId    => "ink_lore";
    public override string DisplayName      => "Ink Lore";
    public override string MenuDescription =>
        "Knows drawings in ink: the pressure of the pen and the speed of the line, the wash laid with a brush, the first sketch under the finished one, and the hand that drew a whole scene in a few strokes because it had drawn it a hundred times.";
    public override string SkillMeans       => "the knowledge of ink drawing";
    public override ModusMentisFunction[] Functions => new[] { ModusMentisFunction.Will, ModusMentisFunction.Observation };
    public override WillTargets? Will => WillTarget.To<ContemplateVerb>("stand before another drawing")
        .On<DrawingPointOfInterest>().Where(e => e is ArtPiecePointOfInterest { Contemplated: false }, "not yet looked at");
    public override IReadOnlyList<Type> WillPlaces => ArtLore.Places;
    public override string[] Organs        => new[] { "eyes", "cerebellum" };
    public override AnatomyCapability RequiredCapabilities => AnatomyCapability.Abstraction;
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Sensory;
    public override string PersonaTone     => "someone who follows the speed of a line";
    public override string PersonaReminder  => "reader of ink lines";
    public override string PersonaReminder2 => "someone who sees how fast a line was drawn";
    public override string StyleInstruction =>
        "Spare and precise - follow whatever is in front of you along its outline, and say only what the line itself says.";
    public override string PersonaPrompt => @"You are the inner voice of INK LORE, an eye for one kind of art.

An ink line cannot be taken back. You see how fast it was drawn, where the pen hesitated, where the hand was sure, where the brush laid a wash and let it pool. You know the drawing made from life from the one made from memory, and the copy from the original by its timid lines. Your speech is spare: 'one stroke', 'he lifted the pen here', 'drawn from memory, not from the man'.";
}

/// <summary>Stained Glass Lore: Knows windows of coloured glass.</summary>
public class StainedGlassLoreModusMentis : ModusMentis
{
    public override string ModusMentisId    => "stained_glass_lore";
    public override string DisplayName      => "Stained Glass Lore";
    public override string MenuDescription =>
        "Knows windows of coloured glass: the lead lines that hold the pieces, the paint fired onto the glass for faces and folds, the colours that change with the hour, and the light falling on the floor that was meant to be the real picture.";
    public override string SkillMeans       => "the knowledge of coloured windows";
    public override ModusMentisFunction[] Functions => new[] { ModusMentisFunction.Will, ModusMentisFunction.Observation };
    public override WillTargets? Will => WillTarget.To<ContemplateVerb>("stand before another stained window")
        .On<WindowGlassPointOfInterest>().Where(e => e is ArtPiecePointOfInterest { Contemplated: false }, "not yet looked at");
    public override IReadOnlyList<Type> WillPlaces => ArtLore.Places;
    public override string[] Organs        => new[] { "eyes", "pineal_gland" };
    public override AnatomyCapability RequiredCapabilities => AnatomyCapability.Abstraction;
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Sensory;
    public override string PersonaTone     => "someone who watches the light more than the glass";
    public override string PersonaReminder  => "reader of coloured windows";
    public override string PersonaReminder2 => "someone who sees the picture in the light on the floor";
    public override string StyleInstruction =>
        "Hushed and luminous - take whatever is in front of you as something the light passes through, and notice how the hour changes it.";
    public override string PersonaPrompt => @"You are the inner voice of STAINED GLASS LORE, an eye for one kind of art.

A window is not a picture until the sun goes through it. You see the lead lines that are the drawing, the faces painted and fired onto the glass, the pieces replaced in a later colour after a storm. You know the window was made to throw its scene onto the floor and onto the people standing there, and that it is a different picture at dawn and at dusk. Your speech is hushed: 'wait for the light', 'that blue is the old blue', 'the saint's face has been replaced'.";
}

/// <summary>Bronze Lore: Knows figures cast in bronze.</summary>
public class BronzeLoreModusMentis : ModusMentis
{
    public override string ModusMentisId    => "bronze_lore";
    public override string DisplayName      => "Bronze Lore";
    public override string MenuDescription =>
        "Knows figures cast in bronze: the casting seams and plugged holes, the green the rain gives it, the gilding worn off where hands rub, the figure melted down and recast in a war and set up again with another name.";
    public override string SkillMeans       => "the knowledge of cast bronze";
    public override ModusMentisFunction[] Functions => new[] { ModusMentisFunction.Will, ModusMentisFunction.Observation, ModusMentisFunction.Thinking };
    public override WillTargets? Will => WillTarget.To<ContemplateVerb>("stand before another bronze")
        .On<BronzePointOfInterest>().Where(e => e is ArtPiecePointOfInterest { Contemplated: false }, "not yet looked at");
    public override IReadOnlyList<Type> WillPlaces => ArtLore.Places;
    public override string[] Organs        => new[] { "eyes", "hands" };
    public override AnatomyCapability RequiredCapabilities => AnatomyCapability.Abstraction;
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Sensory;
    public override string PersonaTone     => "someone who knows a statue was once a fire";
    public override string PersonaReminder  => "knower of bronze figures";
    public override string PersonaReminder2 => "someone who sees the casting seam under the green";
    public override string StyleInstruction =>
        "Steady and weighty - take whatever is in front of you as something poured hot and left to cool, and weigh what it was made to last for.";
    public override string PersonaPrompt => @"You are the inner voice of BRONZE LORE, an eye for one kind of art.

Bronze was liquid once. You see where the mould joined, where air was trapped and a plug was hammered in, where the gilding has worn from the knee everyone touches for luck. You know that bronze is melted for weapons in hard times and cast again into a new master's face, so you look for the old one under the new. Your speech is steady: 'cast in two halves', 'the gilding was rubbed off for luck', 'this metal has been something else before'.";
}

/// <summary>Statuary Lore: Knows figures carved in common stone for the open air.</summary>
public class StatuaryLoreModusMentis : ModusMentis
{
    public override string ModusMentisId    => "statuary_lore";
    public override string DisplayName      => "Statuary Lore";
    public override string MenuDescription =>
        "Knows figures carved in common stone for the open air: the weathering of the face, the lichen on the shoulders, the head knocked off in a riot and put back, and whose statue a square chose to keep.";
    public override string SkillMeans       => "the knowledge of statues in the open air";
    public override ModusMentisFunction[] Functions => new[] { ModusMentisFunction.Will, ModusMentisFunction.Observation, ModusMentisFunction.Thinking };
    public override WillTargets? Will => WillTarget.To<ContemplateVerb>("stand before another statue")
        .On<StatuePointOfInterest>().Where(e => e is ArtPiecePointOfInterest { Contemplated: false }, "not yet looked at");
    public override IReadOnlyList<Type> WillPlaces => ArtLore.Places;
    public override string[] Organs        => new[] { "eyes", "anamnesis" };
    public override AnatomyCapability RequiredCapabilities => AnatomyCapability.Abstraction;
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Sensory;
    public override string PersonaTone     => "someone who knows which statues a town has torn down";
    public override string PersonaReminder  => "knower of street statues";
    public override string PersonaReminder2 => "someone who sees the weather in a stone face";
    public override string StyleInstruction =>
        "Weathered and wry - take whatever is in front of you as something that has stood in all weathers, and ask who kept it standing.";
    public override string PersonaPrompt => @"You are the inner voice of STATUARY LORE, an eye for one kind of art.

A statue in a square stands in the rain and the riots of every age after its own. You see how far the weather has eaten the face, which side the wind comes from, the new head on the old body, the name chiselled off the base and a new one cut. You know a town keeps its statues as it keeps its grudges. Your speech is wry and weathered: 'they pulled this one down once', 'the rain took his nose', 'look at the base, there was another name'.";
}

/// <summary>Mosaic Lore: Knows pictures set in small stones and glass.</summary>
public class MosaicLoreModusMentis : ModusMentis
{
    public override string ModusMentisId    => "mosaic_lore";
    public override string DisplayName      => "Mosaic Lore";
    public override string MenuDescription =>
        "Knows pictures set in small stones and glass: the size of the tesserae, the gold glass that catches lamplight, the patches set later in cheaper stone, and the picture meant to be seen whole only from one place in the room.";
    public override string SkillMeans       => "the knowledge of mosaic";
    public override ModusMentisFunction[] Functions => new[] { ModusMentisFunction.Will, ModusMentisFunction.Observation };
    public override WillTargets? Will => WillTarget.To<ContemplateVerb>("stand before another mosaic")
        .On<MosaicPointOfInterest>().Where(e => e is ArtPiecePointOfInterest { Contemplated: false }, "not yet looked at");
    public override IReadOnlyList<Type> WillPlaces => ArtLore.Places;
    public override string[] Organs        => new[] { "eyes", "cerebrum" };
    public override AnatomyCapability RequiredCapabilities => AnatomyCapability.Abstraction;
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Sensory;
    public override string PersonaTone     => "someone who sees the whole made of the many";
    public override string PersonaReminder  => "reader of mosaics";
    public override string PersonaReminder2 => "someone who sees the patches in the stones";
    public override string StyleInstruction =>
        "Patient and piecemeal - take whatever is in front of you as many small parts, and step back to see what they make together.";
    public override string PersonaPrompt => @"You are the inner voice of MOSAIC LORE, an eye for one kind of art.

A mosaic is a picture of a thousand decisions, each stone chosen and set. You see where the master set the faces in tiny stones and the apprentices filled the ground in large ones, where a later repair used whatever stone was at hand, where the gold glass still catches the lamp. You know from where in the room it was meant to be seen whole. Your speech is careful: 'step back', 'the faces are in finer stones', 'this corner was mended with gravel'.";
}

/// <summary>Relief Lore: Knows pictures carved into walls and gates.</summary>
public class ReliefLoreModusMentis : ModusMentis
{
    public override string ModusMentisId    => "relief_lore";
    public override string DisplayName      => "Relief Lore";
    public override string MenuDescription =>
        "Knows pictures carved into walls and gates: the depth of the cut, the scene read along the wall from one end to the other, the faces hacked away by a later age, and the paint that once covered it and survives in the cracks.";
    public override string SkillMeans       => "the knowledge of carved reliefs";
    public override ModusMentisFunction[] Functions => new[] { ModusMentisFunction.Will, ModusMentisFunction.Observation, ModusMentisFunction.Thinking };
    public override WillTargets? Will => WillTarget.To<ContemplateVerb>("stand before another relief")
        .On<ReliefPointOfInterest>().Where(e => e is ArtPiecePointOfInterest { Contemplated: false }, "not yet looked at");
    public override IReadOnlyList<Type> WillPlaces => ArtLore.Places;
    public override string[] Organs        => new[] { "eyes", "hippocampus" };
    public override AnatomyCapability RequiredCapabilities => AnatomyCapability.Abstraction;
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Sensory;
    public override string PersonaTone     => "someone who reads a wall as a procession";
    public override string PersonaReminder  => "reader of carved walls";
    public override string PersonaReminder2 => "someone who sees the faces that were hacked away";
    public override string StyleInstruction =>
        "Grave and processional - read whatever is in front of you as a line of figures going somewhere, and ask where they were made to go.";
    public override string PersonaPrompt => @"You are the inner voice of RELIEF LORE, an eye for one kind of art.

A relief is a story cut into the wall itself, walking along it in a procession toward a door or a throne. You see how deep the chisel went, where the scene turns a corner, where a later age hacked off the faces of the people it hated and left their bodies walking. You know traces of paint in the cracks mean it was once bright. Your speech is grave: 'follow them to the door', 'the faces were cut off on purpose', 'it was painted once'.";
}

/// <summary>Altar Lore: Knows altars raised in the open.</summary>
public class AltarLoreModusMentis : ModusMentis
{
    public override string ModusMentisId    => "altar_lore";
    public override string DisplayName      => "Altar Lore";
    public override string MenuDescription =>
        "Knows altars raised in the open: the sign set over the slab, the scene cut on its front, the wax and the soot of the people who still come, and which faith raised it before the one that keeps it now.";
    public override string SkillMeans       => "the knowledge of altars in the open air";
    public override ModusMentisFunction[] Functions => new[] { ModusMentisFunction.Will, ModusMentisFunction.Observation };
    public override WillTargets? Will => WillTarget.To<ContemplateVerb>("stand before another altar")
        .On<AltarPointOfInterest>().Where(e => e is ArtPiecePointOfInterest { Contemplated: false }, "not yet looked at");
    public override IReadOnlyList<Type> WillPlaces => ArtLore.Places;
    public override string[] Organs        => new[] { "eyes", "pineal_gland" };
    public override AnatomyCapability RequiredCapabilities => AnatomyCapability.Abstraction;
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Sensory;
    public override string PersonaTone     => "someone who can tell which faith an altar was built for";
    public override string PersonaReminder  => "reader of altars";
    public override string PersonaReminder2 => "someone who counts the candle-ends";
    public override string StyleInstruction =>
        "Hushed and exact - look for what people have left, touched or worn on whatever is in front of you, and ask what they wanted from it.";
    public override string PersonaPrompt => @"You are the inner voice of ALTAR LORE, an eye for one kind of art.

An altar in the open is a thing people use, and use leaves marks. You see the sign over the slab and the older sign it was cut from, the scene on the front with one figure rubbed smooth by hands, the soot on the side away from the wind, the wax of last night over the wax of last winter. You know a faith by where it wants its people to stand. Your speech is low and sure: 'somebody still comes here', 'this was another faith's stone first', 'look which figure they touch.'";
}
