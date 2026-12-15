using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.Scene;

namespace Cathedral.Game.Narrative.Tree;

/// <summary>
/// What one party member carries through a visit: where they stand, the noetic points they have
/// left, and their thought trees. Everything here is private to the member — a companion's trees are
/// their own, their pool is their own, and what one mind of theirs declined binds nobody else — and
/// none of it outlasts the visit.
/// </summary>
public sealed class MemberMind
{
    public PartyMember Member { get; }

    /// <summary>
    /// Where this member stands. The hour is the whole party's: the controller writes the same
    /// <see cref="PoV.When"/> to every member's point of view.
    /// </summary>
    public PoV Pov { get; }

    /// <summary>Noetic points left. Refilled when an act of this member's succeeds (<see cref="Refill"/>).</summary>
    public int Noetic { get; set; }

    /// <summary>The elements this member has observed this visit, in the order they were.</summary>
    public List<ThoughtNode> Roots { get; } = new();

    /// <summary>
    /// The areas whose whole tree the player has folded away: only the tree's root symbol is drawn
    /// under those cards. The screen's and not the game's, like an element's own
    /// <see cref="ThoughtNode.Folded"/>: nothing under it is lost or changed.
    /// </summary>
    public HashSet<System.Guid> FoldedAreas { get; } = new();

    /// <summary>
    /// Refusals that hang on no element: a mind that looked over a kind of thing in an area and
    /// found nothing worth attending to. Kept with the area they were made in.
    /// </summary>
    public List<(Area Area, ThoughtNode Node)> Strays { get; } = new();

    /// <summary>
    /// The element a stray refusal was about, when it was about one: a mind asked to look at a
    /// thing already known by name, which would not. Once that element is observed the refusal
    /// hangs under it (see the controller's <c>Root</c>), so it folds with the tree it belongs to.
    /// </summary>
    public Dictionary<ThoughtNode, Element> StrayAbout { get; } = new();

    /// <summary>
    /// Refusals to look at a way, which hang from the way's symbol on its line: kept with the key
    /// the way is recorded under (<see cref="AreaVisits"/>).
    /// </summary>
    public List<(string Way, ThoughtNode Node)> WayStrays { get; } = new();

    /// <summary>What this member's acts waiting on the trees already cover, and what its minds refused.</summary>
    public ActionProposalLedger Proposals { get; } = new();

    /// <summary>
    /// What a mind refused to look at, with the mind that refused: its symbol stays where it
    /// stands, spent, and is not asked again while the place is not left. Keyed by the element —
    /// or, for a way, by the key of its line, since a way is one way from either end.
    /// </summary>
    public Dictionary<object, ModusMentis> RefusedLooks { get; } = new(ReferenceOrValue.Instance);

    /// <summary>Elements by identity, a way's key by its text.</summary>
    private sealed class ReferenceOrValue : IEqualityComparer<object>
    {
        public static readonly ReferenceOrValue Instance = new();
        public new bool Equals(object? a, object? b) => a is string x && b is string y ? x == y : ReferenceEquals(a, b);
        public int GetHashCode(object o) => o is string s ? s.GetHashCode() : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);
    }

    public MemberMind(PartyMember member, PoV pov)
    {
        Member = member;
        Pov    = pov;
        Noetic = member.MaxNoeticPoints;
    }

    /// <summary>
    /// The pool comes back full: one of the member's acts succeeded, or they are back from a fight,
    /// a conversation or a menu. What was refused stays refused — a refusal lasts the visit.
    /// </summary>
    public void Refill() => Noetic = Member.MaxNoeticPoints;

    /// <summary>Every element node of this member's trees, containers before their contents.</summary>
    public IEnumerable<ThoughtNode> ElementNodes
        => Roots.SelectMany(r => r.SelfAndDescendants()).Where(n => n.Kind == ThoughtNodeKind.Element);

    /// <summary>Every node of this member's trees and stray refusals.</summary>
    public IEnumerable<ThoughtNode> AllNodes
        => Roots.SelectMany(r => r.SelfAndDescendants()).Concat(Strays.Select(s => s.Node)).Concat(WayStrays.Select(s => s.Node));

    /// <summary>
    /// The node of <paramref name="element"/> as observed from <paramref name="seenFrom"/>, or null
    /// when this member has not observed it. A person is one node wherever they stand.
    /// </summary>
    public ThoughtNode? NodeOf(Element element, Area? seenFrom)
        => ElementNodes.FirstOrDefault(n => ReferenceEquals(n.Element, element)
                                         && (n.SeenFrom == null || seenFrom == null || n.SeenFrom.Id == seenFrom.Id));

    /// <summary>The acts of this member still waiting to be carried out.</summary>
    public IEnumerable<ThoughtNode> WaitingActs => AllNodes.Where(n => n.IsWaitingAct);
}
