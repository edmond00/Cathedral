using System;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Reminescence;

namespace Cathedral.Game.Scene.Reminescence;

/// <summary>
/// A synthetic narration node tailored to the childhood reminescence phase.
/// Overrides <see cref="NarrationNode.BuildLocationContext"/> so the prompt frame becomes
/// "you are sitting exhausted at the foot of a tree, remembering …" plus the protagonist's
/// currently filled childhood-history summary, instead of the normal "you are in a [biome]
/// — you are currently [exploring …]" frame.
/// </summary>
public sealed class ReminescenceNarrationNode : SyntheticNarrationNode
{
    private readonly Protagonist _protagonist;
    private readonly ReminescenceData _data;

    public ReminescenceNarrationNode(
        string nodeId,
        string contextDescription,
        string transitionDescription,
        Area area,
        Protagonist protagonist,
        ReminescenceData data)
        : base(nodeId, contextDescription, transitionDescription, area)
    {
        _protagonist = protagonist;
        _data        = data;
    }

}
