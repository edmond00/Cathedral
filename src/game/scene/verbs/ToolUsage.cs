namespace Cathedral.Game.Scene.Verbs;

/// <summary>
/// How a verb stands towards implements. Every verb declares one; the default is
/// <see cref="Optional"/>, so a new verb behaves as every verb did before this existed.
///
/// <para>The line between the three is drawn by what a combined item mechanically <i>does</i>: it
/// joins the die chain as its leaf. So the question a category answers is "can holding a thing
/// change how well this goes?" — not "would it read well".</para>
/// </summary>
public enum ToolUsage
{
    /// <summary>
    /// Nothing carried can help. Speech (the tree decides what follows, and cannot see the item),
    /// the senses (no state change at all — the narration is the outcome), thought and phase
    /// transitions, waiting, walking on the flat, swimming, and the acts of persuasion turned upon
    /// an animal, where showing a beast an axe is the opposite of the goal.
    ///
    /// <para>No implement is offered beside such an act (<c>ToolCombinationRules.Resolve</c>,
    /// <c>ExcludedVerb</c>) — unless the implement carries an explicit exception for this very verb.</para>
    /// </summary>
    Excluded,

    /// <summary>
    /// Bare hands will do, and an implement may help. The fit (<c>ToolFit</c>) scores whatever is
    /// reached for against what the verb needs done, and the body's proficiency decides how good a
    /// degree it needs. This is the default and by far the largest group.
    /// </summary>
    Optional,

    /// <summary>
    /// The verb cannot be attempted bare-handed at all: <c>ReferenceToolIds</c> names what it wants,
    /// <c>RequiredToolRule</c> refuses the attempt when nothing is combined, and a substitute for
    /// the named tool is scored by the fit like any other implement.
    ///
    /// <para>Implies <see cref="AnatomyCapability.Handcraft"/> — see
    /// <c>Verb.EffectiveCapabilities</c> — so a body that cannot hold a tool is never offered the
    /// verb rather than being charged for attempting it.</para>
    /// </summary>
    Required,
}
