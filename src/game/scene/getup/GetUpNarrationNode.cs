using Cathedral.Game.Narrative;

namespace Cathedral.Game.Scene.GetUp;

/// <summary>
/// A synthetic narration node tailored to the Get-Up phase.
/// Overrides <see cref="NarrationNode.BuildLocationContext"/> so the prompt frame becomes
/// "you are sitting exhausted at the foot of a lone tree on a plain" instead of the normal
/// location frame. This grounds the LLM narration in the protagonist's physical state.
/// </summary>
public sealed class GetUpNarrationNode : SyntheticNarrationNode
{
    public GetUpNarrationNode(
        string nodeId,
        string contextDescription,
        string transitionDescription,
        Area area)
        : base(nodeId, contextDescription, transitionDescription, area)
    {
    }

}
