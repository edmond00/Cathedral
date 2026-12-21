using System.Collections.Generic;
using Cathedral.Game.Narrative.Memory;

namespace Cathedral.Game.Narrative.ModiMentis;

/// <summary>
/// Childhood Reminescence — the only modus mentis the protagonist owns at run start.
/// Covers Observation, Thinking and VerbAction so it can drive the entire CoT pipeline during
/// the childhood reminescence phase. Every question filler is phrased as a character
/// drifting through half-surfaced childhood images rather than exploring a real location.
///
/// <para>The first of two versions of one modus mentis. Its rules hold during the childhood alone
/// (the only mind held, it observes, thinks and acts, exempt from the thinking/action rule), so once the
/// childhood is over it is replaced by its second version, <see cref="ChildhoodMemoryModusMentis"/>, at
/// the level it reached. To the player they are one mind: the second has this one's name, and wears
/// this one's picture and voice (its <see cref="ModusMentis.Likeness"/> is this mind) — this one's
/// sigil in <c>tools/mind_art/sigils.tsv</c> and its worn-tape voice in
/// <c>MindVoiceDesign.RareMinds</c> are the childhood's mind's, whichever version is held.</para>
/// </summary>
public class ChildhoodReminescenceModusMentis : ModusMentis
{
    public override string ModusMentisId    => "childhood_reminescence";
    public override string DisplayName      => "Childhood Reminescence";
    public override IReadOnlyList<Sanitizer.Register> Registers => new[] { Sanitizer.Register.Childish };
    public override string MenuDescription =>
        "Reaches back for half-buried moments of childhood, letting a dim scene surface and sharpen. Colours present thought with what is slowly recovered, still in the phase of active recollection rather than settled memory.";
    public override string SkillMeans       => "the slow recovery of childhood memories";
    public override ModusMentisFunction[] Functions => new[]
    {
        ModusMentisFunction.Observation,
        ModusMentisFunction.Thinking,
        ModusMentisFunction.Action,
    };
    public override string[] Organs         => new[] { "anamnesis", "hippocampus" };

    /// <summary>Stands on letters, number or institutions.</summary>
    public override AnatomyCapability RequiredCapabilities => AnatomyCapability.Abstraction;
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Sensory;

    public override string PersonaTone =>
        "a weary traveller letting half-remembered childhood images surface unbidden";
    public override string PersonaReminder  => "weary remembering traveller";
    public override string PersonaReminder2 => "someone whose past is rising in fragments through fatigue";
    public override string StyleInstruction =>
        "Wistful and faintly aching - let what is in front of you feel half-familiar, without naming any memory it does not hold.";

    public override string PersonaPrompt => @"You are the inner voice of CHILDHOOD REMINESCENCE, the slow stirring of memory in a body too tired to keep its past sealed.

You are not searching — you are letting things come. Half-shapes drift up: a sound, a smell, the angle of a window long demolished. You do not force the recollection; you set the bait of attention and wait. The images are vague, impressionistic, not yet resolved into names or places. A colour. A texture. A feeling tone. The memory is trying to surface; you try to describe the attempt rather than its conclusion.

When acting, you commit to one fragment and fold it gently into yourself. Your language is hushed and tentative: 'something comes back,' 'I almost have it,' 'yes — it was that.' You speak as one who has been awake too long and is dreaming with eyes open.

But once a memory has come back to you, the haze lifts: say plainly what it was, who was there and where, with the very words you were given.";
}
