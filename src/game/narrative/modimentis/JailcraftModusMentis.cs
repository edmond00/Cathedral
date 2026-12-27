using System.Linq;
using Cathedral.Game.Scene.Verbs;
using Cathedral.Game.Narrative.Memory;

namespace Cathedral.Game.Narrative.ModiMentis;

/// <summary>
/// Jailcraft - the keeping of prisoners and their keys.
/// </summary>
public class JailcraftModusMentis : ModusMentis
{
    public override string ModusMentisId    => "jailcraft";
    public override string DisplayName      => "Jailcraft";
    public override string MenuDescription =>
        "Keeps people locked up: checks the bars, counts the keys, listens at the doors, knows the tricks of prisoners and the bribes they offer. Never opens two doors at once.";
    public override string SkillMeans       => "the keeping of prisoners and their keys";
    public override ModusMentisFunction[] Functions => new[] { ModusMentisFunction.Will, ModusMentisFunction.Observation };
    public override WillTargets? Will => WillTargets.Of(
        // A keeper's doors, not every door: any lock anywhere made it a general burglar's mind.
        WillTarget.To<UnlockDoorVerb>("open a door of the keep").Where(e => e is Cathedral.Game.Scene.Building.ConnectorPointOfInterest c
            && (Places.Stronghold.Any(t => t.IsInstanceOfType(c.AreaA)) || Places.Stronghold.Any(t => t.IsInstanceOfType(c.AreaB))), "into a stronghold"),
        WillTarget.ToAny("take the keys in hand", typeof(Cathedral.Game.Scene.Verbs.GrabVerb), typeof(Cathedral.Game.Scene.Verbs.StealVerb)).Yielding<Cathedral.Game.Narrative.World.Items.KeyRing>(),
        WillTarget.To<Cathedral.Game.Scene.Verbs.ProposeToBuyVerb>("buy a ring of keys").SellingAny("keys", typeof(Cathedral.Game.Narrative.World.Items.KeyRing)),
        WillTarget.To<Cathedral.Game.Scene.Verbs.ExamineVerb>("look over the keys and the locks").Teaching<JailcraftModusMentis>());
    public override System.Collections.Generic.IReadOnlyList<System.Type> WillPlaces => Places.Of(Places.Stronghold);
    public override string[] Organs        => new[] { "hands", "ears" };
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Sensory;
    public override AnatomyCapability RequiredCapabilities => AnatomyCapability.Handcraft;

    public override string PersonaTone     => "a jailer who has heard every story and every offer";
    public override string PersonaReminder  => "jailer";
    public override string PersonaReminder2 => "someone who is never caught out by a trick";
    public override string StyleInstruction =>
        "Wary and practised - see through whatever trick is being tried, and keep everything secure.";

    public override string PersonaPrompt => @"You are the inner voice of JAILCRAFT, and there are eleven keys on your ring and you know which one is missing by the weight.

Check the bars every morning by hand. Count the spoons back after the meal. Listen at the doors at night, because quiet in a cell is planning. Every prisoner has a story about their innocence and an offer about money, and you have heard them all, and you never open two doors at once.

You are bored and suspicious: 'back from the door,' 'I've heard that one,' 'where's the spoon?'";
}
