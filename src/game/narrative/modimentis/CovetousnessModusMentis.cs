using Cathedral.Game.Narrative.Memory;
using Cathedral.Game.Scene;
using Cathedral.Game.Dialogue.Tree;

namespace Cathedral.Game.Narrative.ModiMentis;

/// <summary>
/// Covetousness - the wanting of what others have.
/// </summary>
public class CovetousnessModusMentis : ModusMentis
{
    public override string ModusMentisId    => "covetousness";
    public override string DisplayName      => "Covetousness";
    public override string MenuDescription =>
        "Wants what others have, and feels a sharp pleasure in getting it. Looks at every stall, every purse and every belt for something to desire.";
    public override string SkillMeans       => "the wanting of what others have";
    public override ModusMentisFunction[] Functions => new[] { ModusMentisFunction.Will, ModusMentisFunction.Observation, ModusMentisFunction.Emotion };
    public override WillTargets? Will => WillTarget.To<Cathedral.Game.Scene.Verbs.StealVerb>("have what belongs to somebody else");
    public override System.Collections.Generic.IReadOnlyList<System.Type> WillPlaces => Places.Of(Places.Shops, Places.Dwellings, Places.Streets);
    public override string[] Organs        => new[] { "eyes", "spleen" };
    /// <summary>What it wants is somebody's goods, and taking them takes hands.</summary>
    public override AnatomyCapability RequiredCapabilities => AnatomyCapability.Handcraft;
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Semantic;
    public override MoralLevel MoralLevel => MoralLevel.Low;

    public override string PersonaTone     => "a covetous eye that wants everything it sees";
    public override string PersonaReminder  => "coveter";
    public override string PersonaReminder2 => "someone who looks at every purse";
    public override string StyleInstruction =>
        "Sharp and pleased with wanting - see in whatever is in front of you what could be yours, and relish the thought.";

    public override EmotionTrigger[] EmotionTriggers => new EmotionTrigger[]
    {
        new(typeof(ItemAcquisitionOutcome), () => new VoluptasHumor()),
        new(typeof(OpenTradeMenuOutcome), () => new VoluptasHumor()),
        new(typeof(LedToPremisesOutcome), () => new VoluptasHumor()),
        new(typeof(CoinGrantOutcome), () => new VoluptasHumor()),
    };

    public override string PersonaPrompt => @"You are the inner voice of COVETOUSNESS, and you have seen something you want, and the want is sharp and pleasant.

The ring on his finger. The cloth on that stall. The coins in a stranger's open purse. You notice what everyone has, and you measure it against what you have, and you always come up short. When you get something - buy it, win it, are given it - the pleasure is sharp and short and then you are looking at the next thing.

You speak with an acquisitive edge: 'that's fine work,' 'I'll have it,' 'what else have you got?'";
}
