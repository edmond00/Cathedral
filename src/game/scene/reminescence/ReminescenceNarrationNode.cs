using Cathedral.Game.Narrative;

namespace Cathedral.Game.Scene.Reminescence;

/// <summary>
/// A synthetic narration node tailored to the childhood reminescence phase.
/// Its context description makes the prompt frame
/// "you are sitting exhausted at the foot of a tree, remembering …" plus the protagonist's
/// currently filled childhood-history summary, instead of the normal "you are in a [biome]
/// — you are currently [exploring …]" frame.
/// </summary>
public sealed class ReminescenceNarrationNode : SyntheticNarrationNode
{
    public ReminescenceNarrationNode(
        string nodeId,
        string contextDescription,
        string transitionDescription,
        Area area)
        : base(nodeId, contextDescription, transitionDescription, area) { }
}
