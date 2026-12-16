using System;
using System.Collections.Generic;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Tree;
using Cathedral.Game.Scene;

namespace Cathedral.Game;

// One frame's reading of the game. The map asks the same questions hundreds of times a frame —
// whether a symbol answers, where an element stands now, what a container holds, whether the
// pairings still hold — and between the first question and the last nothing they are read from
// moves: drawing changes nothing. So while a frame is read (BuildFrame and the map it is painted
// on, the label under the pointer) each answer is worked out once and kept until the reading ends.
//
// The answers are the same ones, asked once instead of each time: nothing here decides anything.
// Only the thread reading uses them. A mind at work on another thread asks afresh, as it always did,
// and outside a reading every question is asked of the game as it stands.
public partial class NarrativeController
{
    // The thread reading a frame, or -1 when none is.
    private int _readingThread = -1;

    /// <summary>Whether the frame is being read on this thread: answers are kept until it ends.</summary>
    private bool Reading => _readingThread == Environment.CurrentManagedThreadId;

    private bool? _readBusy;
    private bool? _readOutOfPoints;
    private List<Area>? _readAreas;
    private readonly Dictionary<Guid, SyntheticNarrationNode> _readAreaNodes = new();
    private readonly Dictionary<ThoughtNode, (NarrativeAnchor Anchor, Area Where)?> _readLocated = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<ThoughtNode, string?> _readWayKeys = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<ThoughtNode, IReadOnlyList<NarrativeAnchor>> _readContents = new(ReferenceEqualityComparer.Instance);
    // The played member's element nodes by element, in the order MemberMind.NodeOf walks them.
    private Dictionary<Element, List<ThoughtNode>>? _readObserved;
    private readonly Dictionary<ModusMentis, bool> _readBroken = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// Starts reading a frame: the pairings are checked once against the game as it stands, and
    /// then held for the length of the reading. Dispose the result to end it. A reading already
    /// under way on this thread goes on, and is ended by whoever began it.
    /// </summary>
    private FrameReading ReadFrame()
    {
        if (Reading) return default;
        CheckPairings();
        ForgetReading();
        _readingThread = Environment.CurrentManagedThreadId;
        return new FrameReading(this);
    }

    private void EndReading()
    {
        _readingThread = -1;
        ForgetReading();
    }

    private void ForgetReading()
    {
        _readBusy = null;
        _readOutOfPoints = null;
        _readAreas = null;
        _readAreaNodes.Clear();
        _readLocated.Clear();
        _readWayKeys.Clear();
        _readContents.Clear();
        _readObserved = null;
        _readBroken.Clear();
    }

    /// <summary>
    /// What is read off the frame being built has changed (who is confronted, how far the member
    /// may walk): the answers that read it are worked out again.
    /// </summary>
    private void FrameStateChanged() => _readOutOfPoints = null;

    private readonly struct FrameReading : IDisposable
    {
        private readonly NarrativeController? _owner;
        public FrameReading(NarrativeController owner) => _owner = owner;
        public void Dispose() => _owner?.EndReading();
    }

    // ── The questions kept ───────────────────────────────────────────────────

    private bool ReadBusy => _readBusy ??= BusyNow;

    private bool ReadOutOfPoints => _readOutOfPoints ??= OutOfPointsNow;

    /// <summary>Every area of the scene: a list made afresh each time it is asked outside a reading.</summary>
    private List<Area> SceneAreas => Reading ? _readAreas ??= _scene.AllAreas : _scene.AllAreas;

    private bool InScene(Area area) => SceneAreas.Contains(area);

    /// <summary>
    /// Whether the played member's wounds have taken <paramref name="mind"/> away
    /// (<see cref="PartyMember.IsModusMentisBroken"/>): worked out from the body, and asked of every
    /// mind for every thing paired.
    /// </summary>
    private bool IsBroken(ModusMentis mind)
    {
        if (!Reading) return _active.IsModusMentisBroken(mind);
        if (_readBroken.TryGetValue(mind, out bool kept)) return kept;
        return _readBroken[mind] = _active.IsModusMentisBroken(mind);
    }

    /// <summary>
    /// The node of the played member's trees that <paramref name="element"/> was observed as, seen
    /// from <paramref name="seenFrom"/> — <see cref="MemberMind.NodeOf"/>, by an index while a frame
    /// is read.
    /// </summary>
    private ThoughtNode? ObservedNode(Element element, Area? seenFrom)
    {
        if (!Reading) return Mind.NodeOf(element, seenFrom);
        if (_readObserved == null)
        {
            _readObserved = new Dictionary<Element, List<ThoughtNode>>(ReferenceEqualityComparer.Instance);
            foreach (var node in Mind.ElementNodes)
            {
                if (node.Element is not { } of) continue;
                if (!_readObserved.TryGetValue(of, out var nodes)) _readObserved[of] = nodes = new List<ThoughtNode>();
                nodes.Add(node);
            }
        }
        if (!_readObserved.TryGetValue(element, out var observed)) return null;
        foreach (var n in observed)
            if (n.SeenFrom == null || seenFrom == null || n.SeenFrom.Id == seenFrom.Id) return n;
        return null;
    }
}
