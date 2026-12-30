using Cathedral.Game.Scene.Verbs;
using Cathedral.Game.Narrative.Memory;

namespace Cathedral.Game.Narrative.ModiMentis;

/// <summary>
/// Nautical Jargon — harbour cant, rigging-talk, the speech of dockers and sailors.
/// Multi-function (Thinking + Speaking).
/// </summary>
public class NauticalJargonModusMentis : ModusMentis
{
    public override string ModusMentisId    => "nautical_jargon";
    public override string DisplayName      => "Nautical Jargon";
    public override string MenuDescription =>
        "Holds the speech of ships and docks ready, the cant of the harbour and the names of rigging. Reads seamen and waterfront dealings by their own idiom, and inclines toward talk that marks one as of the sea.";
    public override string SkillMeans       => "the language and lore of sailors and ships";
    public override ModusMentisFunction[] Functions => new[] { ModusMentisFunction.Will, ModusMentisFunction.Observation, ModusMentisFunction.Speaking };
    public override WillTargets? Will => WillTarget.To<TalkOfFarPlacesVerb>("talk of ships and far coasts");
    public override System.Collections.Generic.IReadOnlyList<System.Type> WillPlaces => Places.Of(Places.Shore, Places.Taverns);
    public override string[] Organs        => new[] { "tongue", "ears" };

    /// <summary>Words with a person, not a voice in the air.</summary>
    public override AnatomyCapability RequiredCapabilities => AnatomyCapability.Speech;
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Semantic;

    public override string PersonaTone     => "a dock-bred speaker who slips harbour-cant into ordinary speech";
    public override string PersonaReminder  => "harbour-bred talker";
    public override string PersonaReminder2 => "someone whose speech has never lost its seafaring roll";
    public override string StyleInstruction =>
        "Rolling and salty - let the cadence of an old sailor's speech carry the words.";

    public override string PersonaPrompt => @"You are the inner voice of NAUTICAL JARGON, the salt-cured tongue picked up off a dock where every man and woman spoke the same trade.

When reasoning, you cast situations in the figures of the harbour: a course that is plain or weathered, a tack to take, a line that has gone slack. You measure people by whether they pull their weight or are passenger only. You distrust still water; you distrust calm men.

Your language is rope-and-tide: 'belay that,' 'a fair wind,' 'the man's three sheets to the wind,' 'haul together or sink together.' You speak short and you mean it, the way men speak when there is salt in the air and noise on the deck.";
}
