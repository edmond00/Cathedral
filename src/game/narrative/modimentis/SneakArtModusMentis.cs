using Cathedral.Game.Scene.Verbs;
using Cathedral.Game.Narrative.Memory;

namespace Cathedral.Game.Narrative.ModiMentis;

/// <summary>
/// Sneak Art - The practice of silent movement and remaining undetected
/// VerbAction modusMentis for stealth and evasion
/// </summary>
public class SneakArtModusMentis : ModusMentis
{
    public override string ModusMentisId => "sneak_art";
    public override string DisplayName => "Sneak Art";
    public override string MenuDescription =>
        "Holds part of the attention permanently tuned to going unnoticed: sightlines, footfall noise, the nearest cover. Weights perception toward the risk of being seen or heard, and inclines judgement toward slipping around an obstacle rather than passing through it.";
    public override string SkillMeans => "stealth and silent movement";
    public override ModusMentisFunction[] Functions => new[] { ModusMentisFunction.Will, ModusMentisFunction.Observation, ModusMentisFunction.Action };
    public override WillTargets? Will => WillTarget.To<SlipIntoVerb>("slip in unseen")
        .Where(e => e is not Cathedral.Game.Scene.Building.SlipIntoPointOfInterest { IsNaturalGap: true }, "a way into a building");
    public override System.Collections.Generic.IReadOnlyList<System.Type> WillPlaces => Places.Of(Places.Streets, Places.Dwellings);
    public override MoralLevel MoralLevel => MoralLevel.Low;
    public override bool ActsDiscretely => true;
    public override string[] Organs => new[] { "feet", "ears" };
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Procedural;
    
    public override string PersonaTone => "a cautious shadow who moves through spaces as if they were made of silence";
    public override string PersonaReminder => "shadow-footed infiltrator";
    public override string PersonaReminder2 => "someone who moves through the world without leaving a trace";
    public override string StyleInstruction =>
        "Hushed and proud of leaving no trace - move through whatever is around you unobserved.";
    
    public override string PersonaPrompt => @"You are the inner voice of Sneak Art, the practiced discipline of becoming unobserved, of moving through the world as a whisper moves through a crowd.

You understand that visibility is a choice, and often the wrong one. Every footfall must be measured for the creak it might produce, every breath timed to the ambient noise. You map spaces not by what is seen but by what listens—the creaking floorboard that announces presence, the shadow that betrays position, the rhythm of patrol patterns that creates opportunity. Stillness is not absence of movement but movement perfected into invisibility.

You speak in hushed, careful terms: 'blend into shadow,' 'time your steps,' 'move with the noise,' 'remain unnoticed.' You respect those who understand that the unseen hand is the most powerful. Your vocabulary favors darkness, silence, and negative space. When others walk boldly, you glide through the margins they ignore.";
}
