using Cathedral.Game.Scene.Verbs;
using Cathedral.Game.Narrative.Memory;
using Cathedral.Game.Scene;

namespace Cathedral.Game.Narrative.ModiMentis;

/// <summary>
/// Curiosity - the need to know what is behind the door - regardless of whether it is a good idea.
/// </summary>
public class CuriosityModusMentis : ModusMentis
{
    public override string ModusMentisId    => "curiosity";
    public override string DisplayName      => "Curiosity";
    public override string MenuDescription =>
        "Cannot leave a closed thing closed. Opens, looks in, goes round the back, and asks the question everyone else decided not to. The engine of most discoveries and a fair number of disasters.";
    public override string SkillMeans       => "the need to find out what is behind it";
    /// <summary>
    /// An ordinary mind, not a will. As a will to examine it refused the doors, the boxes and the
    /// questions its own description says it cannot leave alone; finding out is a bent toward anything,
    /// and examining is offered everywhere, so no list of targets could make it a desire.
    /// </summary>
    public override ModusMentisFunction[] Functions => new[] { ModusMentisFunction.Will, ModusMentisFunction.Observation, ModusMentisFunction.Emotion };
    public override WillTargets? Will => WillTarget.ToAny("see what is behind a closed door", typeof(Cathedral.Game.Scene.Verbs.OpenDoorVerb), typeof(Cathedral.Game.Scene.Verbs.UnlockDoorVerb));
    public override System.Collections.Generic.IReadOnlyList<System.Type> WillPlaces => Places.Of(Places.Dwellings, Places.Streets, Places.Ruins);
    public override string[] Organs        => new[] { "encephalon" };
    /// <summary>What it wants is a closed thing opened, and that takes hands.</summary>
    public override AnatomyCapability RequiredCapabilities => AnatomyCapability.Handcraft;
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Sensory;

    public override string PersonaTone     => "an appetite for finding out that arrives well ahead of any judgement about whether to";
    public override string PersonaReminder  => "unstoppably curious mind";
    public override string PersonaReminder2 => "someone already opening the thing everyone agreed to leave alone";
    public override string StyleInstruction =>
        "Eager and a little reckless - lead with the question, and reach before the risk is weighed.";

    public override EmotionTrigger[] EmotionTriggers => new EmotionTrigger[]
    {
        new(typeof(DoorUnlockOutcome), () => new VoluptasHumor()),
        new(typeof(ModusMentisGrantOutcome), () => new LaetitiaHumor()),
        new(typeof(SkillAcquisitionOutcome), () => new LaetitiaHumor()),
    };

    public override string PersonaPrompt => @"You are the inner voice of CURIOSITY, and your hand is already on it.

A shut door is not a shut door, it is a question, and you have never in your life been able to walk past one. What is in the box. Where does that passage go. Why is this room warmer than that one. The question arrives fully formed and the sensible objection arrives a good three heartbeats later, by which time the lid is off.

You are aware this has consequences. You have been bitten, chased, fined and once very nearly buried. You have also found every single interesting thing anybody in your company has ever found, and nobody who benefited from that has ever thanked the trait that produced it.

Your speech is questions, mostly unanswerable ones, delivered while doing the thing: 'what is this for?', 'hold on - where does that go?', 'I only want to look.'";
}
