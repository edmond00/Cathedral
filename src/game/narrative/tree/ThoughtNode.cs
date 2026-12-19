using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.Scene;

namespace Cathedral.Game.Narrative.Tree;

/// <summary>What a symbol of a thought tree stands for.</summary>
public enum ThoughtNodeKind
{
    /// <summary>An observed element: the root of a tree, or a container's content observed in its turn.</summary>
    Element,
    /// <summary>A thinking mind's reasoning (or an acting mind's, over an implement).</summary>
    Thought,
    /// <summary>A mind that would not: to observe, to carry an act out, a coded rule, a refused implement.</summary>
    Refusal,
    /// <summary>An act proposed, waiting to be carried out or carried out already.</summary>
    Act,
    /// <summary>The account of an act that succeeded.</summary>
    Success,
    /// <summary>The account of an act that failed.</summary>
    Failure,
    /// <summary>What the outcome stirred in the one who caused it.</summary>
    Emotion,
    /// <summary>What was said of the element to a companion.</summary>
    Speech,
    /// <summary>A conversation held with somebody of the place: what was said in it and what it came to.</summary>
    Dialogue,
}

/// <summary>Where an act node stands.</summary>
public enum ActState
{
    /// <summary>Proposed and not yet carried out: the one state a click executes.</summary>
    Waiting,
    /// <summary>Carried out, whatever came of it.</summary>
    Done,
    /// <summary>Refused on the click by a rule of the moment: it is not tried again.</summary>
    Refused,
    /// <summary>No longer possible as the world now stands.</summary>
    Lapsed,
}

/// <summary>
/// One symbol of a thought tree: an observed element at the root, and under it every text a mind
/// wrote about it and every act those texts came to. The tree is the modus mentis chain made
/// visible — observation, thinking, action — and each node keeps the <see cref="NarrationBlock"/> or
/// <see cref="ParsedNarrativeAction"/> the dice read (<see cref="ModusMentisChainElement"/>), so the
/// roll needs nothing the tree does not already hold.
///
/// <para>A tree belongs to one party member and lasts one visit. It is rooted on the scene
/// <see cref="Element"/>, not on the observation object, which the scene may make afresh.</para>
/// </summary>
public sealed class ThoughtNode
{
    public ThoughtNodeKind Kind { get; }

    /// <summary>The text of this node and the mind that wrote it. Null for an element nobody observed (a corpse just made).</summary>
    public NarrationBlock? Block { get; init; }

    /// <summary>
    /// The act, for an <see cref="ThoughtNodeKind.Act"/> node — and for a
    /// <see cref="ThoughtNodeKind.Refusal"/> that refused it for want of an implement
    /// (<see cref="IsAwaitingTool"/>): the act the means took on and cannot do bare-handed, held
    /// there until a thing carried is reached for with it.
    /// </summary>
    public ParsedNarrativeAction? Action { get; init; }

    /// <summary>The element observed, for an <see cref="ThoughtNodeKind.Element"/> node.</summary>
    public Element? Element { get; init; }

    /// <summary>
    /// The area an element was observed from, when that tells one observation from another: a door
    /// is one thing seen from the street and another from the hall, and a neighbouring area is a way
    /// only from somewhere. Null for what is the same from anywhere (a person, who moves besides).
    /// </summary>
    public Area? SeenFrom { get; init; }

    /// <summary>
    /// What is said of a node no mind wrote: a body just made, somebody who came at a noise. Read
    /// where the text of a mind would be.
    /// </summary>
    public string? Note { get; init; }

    /// <summary>
    /// Who a <see cref="ThoughtNodeKind.Speech"/> node was said to. An element told to a companion
    /// is not offered to them again (<c>StubsOf</c>).
    /// </summary>
    public PartyMember? Listener { get; init; }

    /// <summary>
    /// The conversation, for a <see cref="ThoughtNodeKind.Dialogue"/> node: the replies chosen and
    /// what it changed. Its own screen is gone once it closes, so this is where it is read again.
    /// </summary>
    public Cathedral.Game.Dialogue.Runtime.DialogueRecord? Dialogue { get; init; }

    /// <summary>
    /// For a <see cref="ThoughtNodeKind.Thought"/> that is the thought of an act: the act thought
    /// of, as the scene offered it then. It is found again among what the element offers now by
    /// what it is (<see cref="ActionProposalLedger.Same"/>), since the scene makes its acts afresh.
    /// </summary>
    public Cathedral.Game.Scene.VerbAction? About { get; init; }

    /// <summary>
    /// For such a thought: the minds that may carry it out, best fit first, as they stood when it
    /// was written, and those of them already asked — each is asked once.
    /// </summary>
    public List<ModusMentis> Means { get; } = new();
    public HashSet<ModusMentis> MeansAsked { get; } = new();

    /// <summary>
    /// For such a thought: its act was carried out, or the world no longer allows it. No means is
    /// asked about it any more, and it may be thought of afresh.
    /// </summary>
    public bool Closed { get; set; }

    /// <summary>For an act, or a refusal awaiting an implement: the things carried that were already reached for with it — each once.</summary>
    public HashSet<Item> ToolsTried { get; } = new();

    public ActState State { get; set; } = ActState.Waiting;

    /// <summary>
    /// An element whose tree the player has folded away: only its own symbol is drawn, with a mark
    /// that there is more, until a click unfolds it. Nothing under it is lost or changed — folding
    /// is the screen's, not the game's — and what is folded offers no click of its own meanwhile.
    /// </summary>
    public bool Folded { get; set; }

    public ThoughtNode? Parent { get; private set; }

    private readonly List<ThoughtNode> _children = new();
    public IReadOnlyList<ThoughtNode> Children => _children;

    public ThoughtNode(ThoughtNodeKind kind) => Kind = kind;

    /// <summary>Hangs <paramref name="child"/> under this node and returns it.</summary>
    public ThoughtNode Add(ThoughtNode child)
    {
        child.Parent = this;
        _children.Add(child);
        return child;
    }

    public void Remove(ThoughtNode child)
    {
        if (_children.Remove(child)) child.Parent = null;
    }

    /// <summary>The mind that wrote this node, when one did.</summary>
    public ModusMentis? Mind => Kind == ThoughtNodeKind.Act ? Action?.ChainModusMentis : Block?.ModusMentis;

    /// <summary>The element node this node hangs from: itself, for one.</summary>
    public ThoughtNode ElementNode
    {
        get
        {
            var n = this;
            while (n.Kind != ThoughtNodeKind.Element && n.Parent != null) n = n.Parent;
            return n;
        }
    }

    /// <summary>Whether this is an act a click may still carry out.</summary>
    public bool IsWaitingAct => Kind == ThoughtNodeKind.Act && State == ActState.Waiting;

    /// <summary>
    /// Whether this is the refusal a means voices on taking on an act that cannot be done
    /// bare-handed, still open: the implements carried grow from it, and one that serves leads to
    /// the act. It closes (<see cref="State"/> no longer <see cref="ActState.Waiting"/>) when the
    /// thought it came of is done with.
    /// </summary>
    public bool IsAwaitingTool => Kind == ThoughtNodeKind.Refusal && Action != null && State == ActState.Waiting;

    /// <summary>
    /// Whether this is an act carried out with success. An act that opens a conversation
    /// only meets somebody, which cannot fail: what succeeds or not is the conversation hung under
    /// it, so one refused, walked away from or never begun leaves the act undone.
    /// </summary>
    public bool IsAccomplished
        => Kind == ThoughtNodeKind.Act && State == ActState.Done
           && Children.FirstOrDefault(c => c.Kind == ThoughtNodeKind.Success) is { } success
           && (Action?.PreselectedOutcome is not { Verb: Cathedral.Game.Scene.Verbs.DialogueVerb }
               || success.Children.Any(c => c.Dialogue is { Ending: Cathedral.Game.Dialogue.Runtime.DialogueEnding.Success }));

    /// <summary>Whether the implements carried stand beside this node: a waiting act, or a refusal awaiting an implement.</summary>
    public bool OffersTools => IsWaitingAct || IsAwaitingTool;

    /// <summary>This node and everything under it, parents first.</summary>
    /// <remarks>
    /// Walked with a stack of its own: nested iterators cost a step through every level above a
    /// node for each node, and the map walks the trees many times a frame.
    /// </remarks>
    public IEnumerable<ThoughtNode> SelfAndDescendants()
    {
        var pending = new Stack<ThoughtNode>();
        pending.Push(this);
        while (pending.Count > 0)
        {
            var node = pending.Pop();
            yield return node;
            for (int i = node._children.Count - 1; i >= 0; i--) pending.Push(node._children[i]);
        }
    }

    /// <summary>
    /// Whether anything under this node is still to be done: an act waiting, or a thought with a
    /// means still to ask. A branch with nothing left is drawn dimmed, and stays as the record of
    /// what was thought.
    /// </summary>
    public bool IsLive => SelfAndDescendants().Any(n => n.IsWaitingAct || n.IsAwaitingTool
        || (n.Kind == ThoughtNodeKind.Thought && n.About != null && !n.Closed && n.Means.Any(m => !n.MeansAsked.Contains(m))));
}
