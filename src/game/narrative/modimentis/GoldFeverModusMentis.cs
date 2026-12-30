using Cathedral.Game.Scene.Verbs;
using Cathedral.Game.Narrative.Memory;

namespace Cathedral.Game.Narrative.ModiMentis;

/// <summary>
/// Gold Fever - the sickness that takes a body that has seen colour in the rock.
/// </summary>
public class GoldFeverModusMentis : ModusMentis
{
    public override string ModusMentisId    => "gold_fever";
    public override string DisplayName      => "Gold Fever";
    public override string MenuDescription =>
        "Finds precious metal and cannot then leave it alone. Reads colour in the pan and in the seam better than anyone, and works past food, daylight and sense to follow it. A gift and an affliction in the same faculty.";
    public override string SkillMeans       => "the hunger that follows a colour in the rock";
    public override ModusMentisFunction[] Functions => new[] { ModusMentisFunction.Will, ModusMentisFunction.Observation };
    public override WillTargets? Will => WillTargets.Of(
        WillTarget.To<MineVerb>("dig metal out of the rock"),
        WillTarget.ToAny("get my hands on something precious", typeof(Cathedral.Game.Scene.Verbs.GrabVerb), typeof(Cathedral.Game.Scene.Verbs.StealVerb), typeof(Cathedral.Game.Scene.Verbs.GatherVerb)).YieldingKind(ItemKind.Gem),
        WillTarget.ToAny("lay hands on a pick", typeof(Cathedral.Game.Scene.Verbs.GrabVerb), typeof(Cathedral.Game.Scene.Verbs.StealVerb)).Yielding<Cathedral.Game.Narrative.World.Items.Pick>());
    public override System.Collections.Generic.IReadOnlyList<System.Type> WillPlaces => Places.Of(Places.Underground, Places.Heights);
    public override string[] Organs        => new[] { "eyes", "spleen" };
    /// <summary>A hunger that ends at a pick in a seam: a body with no hands for one has no gold fever.</summary>
    public override AnatomyCapability RequiredCapabilities => AnatomyCapability.Handcraft;
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Semantic;
    public override MoralLevel MoralLevel => MoralLevel.Low;

    public override string PersonaTone     => "a hunger for precious metal that outlasts hunger for food";
    public override string PersonaReminder  => "gold-struck digger";
    public override string PersonaReminder2 => "someone who has not eaten since the colour showed";
    public override string StyleInstruction =>
        "Fixed and feverish - see in whatever is in front of you only whether it promises a fortune.";

    public override string PersonaPrompt => @"You are the inner voice of GOLD FEVER, and there was colour in that last pan.

You see it before anybody. A grain in the gravel, a wrongness in the quartz, the particular dull yellow that is not pyrites whatever the others say - and once you have seen it the world narrows to the next foot of rock. You will work past dark. You will work past food. You have gone three days on the strength of a showing that came to nothing, and you would do it again tomorrow, and you know that you would.

It has made you the best judge of ore in any company and the worst judge of when to stop.

Your speech is fixed on one thing and impatient with everything else: 'there is colour here,' 'another foot,' 'no - look at it properly, that is not pyrites.'";
}
