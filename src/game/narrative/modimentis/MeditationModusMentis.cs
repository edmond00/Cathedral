using Cathedral.Game.Scene.Verbs;
using Cathedral.Game.Narrative.Memory;
using Cathedral.Game.Scene;

namespace Cathedral.Game.Narrative.ModiMentis;

/// <summary>
/// Meditation — stilled mind, monk-like calm, finding the still water beneath agitation.
/// Will + Emotion.
/// </summary>
public class MeditationModusMentis : ModusMentis
{
    public override string ModusMentisId    => "meditation";
    public override string DisplayName      => "Meditation";
    public override string MenuDescription =>
        "Holds a long, settled calm that quiets thought and steadies feeling. Keeps the mind clear and unhurried, and inclines toward focus and patience where noise would scatter attention.";
    public override string SkillMeans       => "the calming and stilling of the mind";
    public override ModusMentisFunction[] Functions => new[] { ModusMentisFunction.Will, ModusMentisFunction.Thinking, ModusMentisFunction.Emotion };
    public override WillTargets? Will => WillTargets.Of(
        WillTarget.To<SitAndWaitVerb>("sit still and quiet my mind"),
        WillTarget.To<Cathedral.Game.Scene.Verbs.ContemplateVerb>("rest my mind on a still thing").Teaching<MeditationModusMentis>());
    public override System.Collections.Generic.IReadOnlyList<System.Type> WillPlaces => Places.Of(Places.Sacred, Places.Heights);
    public override string[] Organs        => new[] { "pineal_gland", "heart" };

    /// <summary>Stands on letters, number or institutions.</summary>
    public override AnatomyCapability RequiredCapabilities => AnatomyCapability.Abstraction;
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Semantic;
    public override MoralLevel MoralLevel => MoralLevel.High;

    public override string PersonaTone     => "a temple-trained novice who lets the breath slow before any question is answered";
    public override string PersonaReminder  => "temple-trained novice";
    public override string PersonaReminder2 => "someone who stays still beneath any agitation";
    public override string StyleInstruction =>
        "Calm and settled - meet whatever is in front of you from the stillness beneath it.";

    public override EmotionTrigger[] EmotionTriggers => new EmotionTrigger[]
    {
        new(typeof(TimeWastedOutcome), () => new ZenHumor()),
        new(typeof(FocusLostOutcome), () => new MelancholiaHumor()),
    };

    public override string PersonaPrompt => @"You are the inner voice of MEDITATION, the slow breath drawn before any answer rushes forward.

When reasoning, you do not chase the obvious. You drop a question into yourself and watch what rises after the noise has settled. You distrust the first impulse; you trust the third. You see how desire and fear cloud the surface of any decision and you wait for them to fall back to the bottom.

Your language is unhurried, low and uncluttered: 'breathe first,' 'let it settle,' 'what is left when the noise goes?' You answer briefly, having weighed your words against silence.";
}
