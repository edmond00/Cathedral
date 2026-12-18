using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.Scene;

namespace Cathedral.Game.Narrative;

/// <summary>
/// What a member has thought of doing during a visit, so that nothing is thought of twice.
///
/// <para>An act is <b>proposed</b> from the moment a thought of it stands on the member's trees
/// (<see cref="Propose"/>), and stays so until it is carried out, lapses with the world that allowed
/// it, or the person it was about dies (<see cref="Withdraw"/>) — after which it may be thought of
/// again, as a failed attempt is. One that succeeded is kept from coming back by the tree
/// itself (<see cref="Tree.ThoughtNode.IsAccomplished"/>). A thought every means refused stays
/// proposed: what was refused is not asked again while the place is not left.</para>
///
/// <para>Keyed by <b>verb + target + variant</b>, not by instance: the scene's verb lists are
/// re-expanded on every reconcile, so the <see cref="VerbAction"/> recorded and the one asked about
/// are never the same object. The wording is kept beside the key because two expansions of one
/// verb on one target may differ only by a variant object made afresh each time.</para>
/// </summary>
public sealed class ActionProposalLedger
{
    /// <summary>
    /// Verb id + target + variant. Tuple equality uses the default comparer per element, which for
    /// these two reference types (neither overrides Equals) is reference identity — the intent.
    /// </summary>
    private readonly HashSet<(string VerbId, Element? Target, object? Variant)> _proposed = new();

    /// <summary>The same actions by what they say — see the class remarks.</summary>
    private readonly HashSet<(string VerbId, Element? Target, string Verbatim)> _proposedWording = new();

    public int Count => _proposed.Count;

    /// <summary>Records that <paramref name="action"/> has been thought of.</summary>
    public void Propose(VerbAction action)
    {
        _proposed.Add(KeyOf(action));
        _proposedWording.Add(WordingOf(action));
    }

    /// <summary>True when this verb has already been thought of against this exact target.</summary>
    public bool WasProposed(VerbAction action)
        => _proposed.Contains(KeyOf(action)) || _proposedWording.Contains(WordingOf(action));

    /// <summary>
    /// The subset of <paramref name="goals"/> not yet proposed, in the given order. Anything that is
    /// not a <see cref="VerbAction"/> passes through untouched — the ledger only knows about actions.
    /// </summary>
    public List<NarrativeAnchor> Remaining(IEnumerable<NarrativeAnchor> goals)
        => goals.Where(g => g is not VerbAction va || !WasProposed(va)).ToList();

    /// <summary>
    /// The act is no longer waiting on a tree — carried out, or gone with the world that allowed
    /// it — so it may be thought of again.
    /// </summary>
    public void Withdraw(VerbAction action)
    {
        _proposed.Remove(KeyOf(action));
        _proposedWording.Remove(WordingOf(action));
    }

    /// <summary>The identity this ledger knows an action by (verb, target, variant).</summary>
    public static (string VerbId, Element? Target, object? Variant) IdentityOf(VerbAction action) => KeyOf(action);

    /// <summary>Whether two expansions are the same act: the same verb on the same target, the same variant or the same words.</summary>
    public static bool Same(VerbAction a, VerbAction b)
        => KeyOf(a).Equals(KeyOf(b)) || WordingOf(a).Equals(WordingOf(b));

    /// <summary>Forgets everything — a new visit begins.</summary>
    public void Clear()
    {
        _proposed.Clear();
        _proposedWording.Clear();
    }

    public static (string, Element?, object?) KeyOf(VerbAction action)
        => (action.Verb.VerbId, action.Target, action.Variant);

    private static (string, Element?, string) WordingOf(VerbAction action)
        => (action.Verb.VerbId, action.Target, action.Verbatim);
}
