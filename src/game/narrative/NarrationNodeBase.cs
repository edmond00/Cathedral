using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.Npc;

namespace Cathedral.Game.Narrative;

/// <summary>
/// Represents a discrete narrative context within a location that can be reached as an outcome.
/// Implements IObservation: a node IS its own observation whose outcomes are its items + child NarrationNodes.
/// </summary>
public abstract class NarrationNode : IObservation
{
    /// <summary>
    /// Unique identifier for this node (e.g., "clearing", "stream").
    /// </summary>
    public abstract string NodeId { get; }

    /// <summary>
    /// Short context description used in critic prompts (e.g., "exploring a clearing", "examining a stream").
    /// This provides context to the LLM about what the player is currently doing at this node.
    /// </summary>
    public abstract string ContextDescription { get; }

    /// <summary>
    /// Natural language description for transitioning to this node (e.g., "approach the stream").
    /// Used in LLM prompts to describe possible outcomes.
    /// </summary>
    public abstract string TransitionDescription { get; }

    /// <summary>
    /// All possible outcomes available from this node.
    /// Populated at runtime by NarrationGraphFactory.
    /// </summary>
    public List<INarratable> PossibleOutcomes { get; set; } = new();



    /// <summary>
    /// Gets all concrete outcomes directly available at this node (child nodes + items + spawned NPCs).
    /// Used for sampling which outcomes to generate observation sentences for.
    /// All ConcreteOutcomes are included regardless of keywords — keywords are found dynamically.
    /// </summary>
    public List<NarrativeAnchor> GetAllDirectConcreteOutcomes()
    {
        var outcomes = new List<NarrativeAnchor>();

        foreach (var outcome in PossibleOutcomes)
        {
            if (outcome is NarrativeAnchor co)
                outcomes.Add(co);
        }


        return outcomes;
    }
}
