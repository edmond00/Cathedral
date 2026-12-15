using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Cathedral.Game.AreaArt;
using Cathedral.Game.Narrative.Sanitizer;

namespace Cathedral.Game.Narrative.Preview;

/// <summary>One rendered block in the preview box: its display text.</summary>
public readonly record struct PreviewSegment(string Text);

/// <summary>
/// Immutable view of the preview box for one rendered frame. The renderer reads only this.
/// </summary>
public readonly record struct PreviewSnapshot(bool Active, string Title, IReadOnlyList<PreviewSegment> Segments, bool Complete,
                                              ScenePicture? Picture = null)
{
    /// <summary>
    /// Whether CONTINUE may be offered: the text is written, and a picture over it — the scene box —
    /// has finished appearing.
    /// </summary>
    public bool Ready => Complete && (Picture?.Revealed ?? true);

    /// <summary>Flat text (segments joined by newlines) — used by the CLI `preview` report.</summary>
    public string DisplayText => string.Join("\n", Segments.Select(s => s.Text));
    public static readonly PreviewSnapshot Inactive = new(false, "", System.Array.Empty<PreviewSegment>(), false);
}

/// <summary>
/// Drives the live "text being generated" preview box shown over the narration/dialogue menu while an
/// LLM streams a persona rewrite. One session is owned per generation flow (narration, dialogue).
///
/// Producer side (the generation orchestrators, on a background task): call <see cref="BeginPart"/>
/// (or <see cref="BeginDialoguePart"/>) per request, stream tokens into the returned part's sink,
/// then <see cref="PreviewPart.AttachCommit"/> the buffer-append and <see cref="PreviewPart.MarkComplete"/>.
/// Subsequent parts keep generating in the background ("generate ahead") and queue up.
///
/// Consumer side (UI thread): read <see cref="Snapshot"/> each frame; call <see cref="TryContinue"/>
/// when the CONTINUE button is clicked — it commits the current part and advances to the next.
///
/// All shared state is guarded by a single lock so the background producer and the UI reader are safe.
/// </summary>
public sealed class LlmPreviewSession
{
    private readonly object _lock = new();
    private PreviewPart? _current;
    private readonly Queue<PreviewPart> _pending = new();
    private bool _productionEnded;
    private bool _active;
    private string _lastTitle = "";
    /// <summary>The mind of the part begun last, whose picture the next part of the same mind keeps.</summary>
    private string? _lastMind;

    /// <summary>True while the box should be shown (generation in flight or awaiting CONTINUE).</summary>
    public bool IsActive { get { lock (_lock) return _active; } }

    /// <summary>Snapshot for the renderer. Never touches producer state directly.</summary>
    public PreviewSnapshot Snapshot()
    {
        lock (_lock)
        {
            if (!_active) return PreviewSnapshot.Inactive;
            if (_current != null)
                return new PreviewSnapshot(true, _current.Title, _current.Segments, _current.IsComplete,
                                           _current.Picture);
            // Committed the last shown part but the next one hasn't been begun yet → dots, keep last title.
            return new PreviewSnapshot(true, _lastTitle, System.Array.Empty<PreviewSegment>(), false);
        }
    }

    // ── Producer API ────────────────────────────────────────────────────────────

    /// <summary>
    /// Begins a single-request preview part (one streamed segment): thinking / action / outcome / NPC
    /// line. <paramref name="transform"/> post-processes each displayed line (e.g. dialogue's placeholder
    /// → real name substitution) so the preview shows what the committed text will.
    /// </summary>
    public PreviewPart BeginPart(string title, Func<string, string>? transform = null)
        => Begin(title, accumulate: false, linePrefix: "", transform, mind: null);

    /// <summary>
    /// <see cref="BeginPart(string, Func{string, string}?)"/> for a text <paramref name="mind"/> writes:
    /// titled with its name and level, and headed by its picture (<see cref="MindPictures"/>), in a box
    /// sized to the picture.
    /// </summary>
    public PreviewPart BeginPart(ModusMentis mind, Func<string, string>? transform = null)
        => Begin(PreviewTitles.For(mind), accumulate: false, linePrefix: "", transform, mind);

    /// <summary>
    /// Begins an accumulating preview part: several streamed segments are appended as separate lines
    /// (each prefixed with <paramref name="linePrefix"/>, e.g. <c>" - "</c> for a dialogue reply list,
    /// or <c>""</c> to just stack them). Start each segment with <see cref="PreviewPart.NextSegment"/>;
    /// the part completes only when the whole batch is done (<see cref="PreviewPart.MarkComplete"/>).
    /// Used for the two-sentence observation, the three-line speaking block, and the dialogue replies.
    /// </summary>
    public PreviewPart BeginAccumulatingPart(string title, string linePrefix = "", Func<string, string>? transform = null)
        => Begin(title, accumulate: true, linePrefix, transform, mind: null);

    /// <summary>
    /// <see cref="BeginAccumulatingPart(string, string, Func{string, string}?)"/> for what
    /// <paramref name="mind"/> writes, headed by its picture.
    /// </summary>
    public PreviewPart BeginAccumulatingPart(ModusMentis mind, string linePrefix = "", Func<string, string>? transform = null)
        => Begin(PreviewTitles.For(mind), accumulate: true, linePrefix, transform, mind);

    private PreviewPart Begin(string title, bool accumulate, string linePrefix, Func<string, string>? transform, ModusMentis? mind)
    {
        // The picture is drawn (or taken from the cache) before the lock: a first drawing takes
        // tens of milliseconds, and the UI thread reads the snapshot under this lock every frame.
        var art = mind != null ? MindPictures.For(mind) : null;
        lock (_lock)
        {
            var part = new PreviewPart(title, _lock, accumulate, linePrefix, transform);
            if (!accumulate) part.StartSegment();
            // The same mind going on from the part before keeps its picture standing: it is shown
            // whole, not drawn again from the black.
            if (art != null)
                part.Picture = new ScenePicture(art, mind!.DisplayName, whole: _lastMind == mind.ModusMentisId) { Mind = mind.ModusMentisId };
            _lastMind = mind?.ModusMentisId;
            _active = true;
            _lastTitle = title;
            if (_current == null) _current = part;
            else _pending.Enqueue(part);
            return part;
        }
    }

    /// <summary>Signals that no more parts will be begun. When the queue drains, the session ends.</summary>
    public void EndProduction()
    {
        lock (_lock)
        {
            _productionEnded = true;
            if (_current == null && _pending.Count == 0) _active = false;
        }
    }

    // ── Consumer API (UI thread) ─────────────────────────────────────────────────

    /// <summary>
    /// CONTINUE handler: if the current part is complete, commit it and advance to the next part
    /// (or end the session). Returns true if it advanced, false if there was nothing to continue yet.
    /// </summary>
    public bool TryContinue()
    {
        Action? commit = null;
        lock (_lock)
        {
            if (_current == null || !_current.IsComplete) return false;
            // A picture still appearing is not continued past: the press finishes it.
            if (_current.Picture is { Revealed: false } drawing) { drawing.RevealAll(); return false; }
            commit = _current.CommitAction;
            if (_pending.Count > 0)
            {
                _current = _pending.Dequeue();
                _lastTitle = _current.Title;
            }
            else
            {
                _current = null;
                if (_productionEnded) _active = false;
            }
        }
        commit?.Invoke(); // run the buffer-append outside the lock
        return true;
    }

    /// <summary>Force-clears the session (e.g. on cancellation / mode exit). Does not run pending commits.</summary>
    public void Reset()
    {
        lock (_lock)
        {
            _current = null;
            _pending.Clear();
            _productionEnded = false;
            _active = false;
            _lastTitle = "";
            _lastMind = null;
        }
    }
}

/// <summary>
/// One preview part = one displayed unit gated by a single CONTINUE. A single part holds exactly one
/// streamed segment (replaced on finalize); an accumulating part stacks several streamed segments as
/// separate lines, each prefixed with <c>_linePrefix</c> (e.g. <c>" - "</c> for a dialogue reply list).
/// </summary>
public sealed class PreviewPart
{
    private readonly object _lock;
    private readonly bool _accumulate;
    private readonly string _linePrefix;
    private readonly Func<string, string>? _transform; // display post-process (e.g. placeholder → real name)

    private string _title;
    private Action? _commit;
    private bool _complete;

    private readonly List<string> _finalizedSegments = new();
    private string _liveTail = "";               // gated, whole-word text of the segment being streamed

    // Active-segment incremental accumulation state (the model's raw streamed text).
    private readonly StringBuilder _rawStream = new();
    private string _lastSeenCandidate = "";
    private bool _frozen;                          // a forbidden term appeared → stop updating until finalize
    private IReadOnlySet<string>? _sourceVocabulary;
    private Sanitizer.PersonaFlavour? _flavour; // words this request supplied → never a detection hit

    public PreviewPart(string title, object lockObj, bool accumulate, string linePrefix, Func<string, string>? transform = null)
    {
        _title      = title;
        _lock       = lockObj;
        _accumulate = accumulate;
        _linePrefix = linePrefix ?? "";
        _transform  = transform;
    }

    private string Display(string text)
    {
        // The stream carries the scene's false names; the preview always shows the real in-world names.
        // Any explicit per-part transform is composed on top (it is now the same ToReal, so idempotent).
        string real = NameFaking.Real(text);
        return _transform != null ? _transform(real) : real;
    }

    public string Title { get { lock (_lock) return _title; } }

    /// <summary>
    /// The picture the part is written under, drawn above the text: a place's in the scene box, or
    /// the picture of the mind writing (<see cref="ScenePicture.Mind"/>) in a box sized to it. Null for
    /// a part no mind writes (a line of a person spoken to, an outcome nobody narrates).
    /// </summary>
    public ScenePicture? Picture { get; set; }

    public bool IsComplete { get { lock (_lock) return _complete; } }
    internal Action? CommitAction { get { lock (_lock) return _commit; } }

    /// <summary>
    /// The blocks to render: each finalized segment with the line prefix, plus the segment currently
    /// streaming.
    /// </summary>
    public IReadOnlyList<PreviewSegment> Segments
    {
        get
        {
            lock (_lock)
            {
                var list = new List<PreviewSegment>();
                foreach (var text in _finalizedSegments)
                    list.Add(new PreviewSegment(_linePrefix + text));
                if (_liveTail.Length > 0)
                    list.Add(new PreviewSegment(_linePrefix + _liveTail));
                return list;
            }
        }
    }

    /// <summary>Attach the closure that appends this part's block to the scroll buffer on CONTINUE.</summary>
    public void AttachCommit(Action commit) { lock (_lock) _commit = commit; }

    /// <summary>Mark this part done so CONTINUE becomes available. Call AFTER AttachCommit.</summary>
    public void MarkComplete() { lock (_lock) _complete = true; }

    // ── Streaming sinks ──────────────────────────────────────────────────────────

    /// <summary>Sink for the single-request case (the one segment was already started by BeginPart).</summary>
    public ILlmPreviewSink Sink => new PreviewSegmentSink(this);

    /// <summary>
    /// Start a new streamed segment on an accumulating part, optionally switching the title (e.g. to the
    /// next reply's modus mentis).
    /// </summary>
    public ILlmPreviewSink NextSegment(string? title = null)
    {
        lock (_lock) { if (title != null) _title = title; }
        StartSegment();
        return new PreviewSegmentSink(this);
    }

    /// <summary>
    /// Start a new streamed segment written by <paramref name="mind"/>: the title and the picture turn
    /// to it (the dialogue replies, each in the voice of its own mind). The same mind keeps its picture.
    /// </summary>
    public ILlmPreviewSink NextSegment(ModusMentis mind)
    {
        var art = MindPictures.For(mind);
        lock (_lock)
        {
            _title = PreviewTitles.For(mind);
            if (art != null && Picture?.Mind != mind.ModusMentisId)
                Picture = new ScenePicture(art, mind.DisplayName) { Mind = mind.ModusMentisId };
        }
        StartSegment();
        return new PreviewSegmentSink(this);
    }

    /// <summary>Reset per-segment extraction state (called when a new segment starts streaming).</summary>
    internal void StartSegment()
    {
        lock (_lock)
        {
            _rawStream.Clear();
            _lastSeenCandidate = "";
            _liveTail = "";
            _frozen = false;
            _sourceVocabulary = null;   // each segment declares its own (see SetSourceVocabulary)
            _flavour = null;            // and its own voice (see SetFlavour)
        }
    }

    /// <summary>The voice the segment's final text is rewritten into (see <see cref="ILlmPreviewSink.OnFlavour"/>).</summary>
    internal void SetFlavour(Sanitizer.PersonaFlavour? flavour)
    {
        lock (_lock) _flavour = flavour;
    }

    /// <summary>
    /// The words the request feeding this segment handed the model. Set by the rewriter right after the
    /// segment is started and before the first token, so the live gate exempts exactly what the
    /// committed sanitizer will (see <see cref="ILlmPreviewSink.OnSourceVocabulary"/>).
    /// </summary>
    internal void SetSourceVocabulary(IReadOnlySet<string>? vocabulary)
    {
        lock (_lock) _sourceVocabulary = vocabulary;
    }

    /// <summary>Feed one raw token delta: accumulate the growing text and gate it on whole words + the
    /// sanitizer. Persona rewrites stream as raw text (no JSON envelope), so the stream is the growing
    /// sentence directly.</summary>
    internal void FeedToken(string raw)
    {
        lock (_lock)
        {
            _rawStream.Append(raw);
            if (_frozen) return;

            string candidate = UpToLastWordBoundary(_rawStream.ToString());
            if (candidate.Length == 0 || candidate == _lastSeenCandidate) return;
            _lastSeenCandidate = candidate;

            // Layer 1 (deterministic replacement) then Layers 2/3 detection — no LLM rewrite here.
            // Detection runs on the pre-transform text (as the committed sanitizer does); the transform
            // (e.g. placeholder → real name) is applied only to what is displayed.
            string layered = ForbiddenWordsDictionary.Apply(candidate, _sourceVocabulary);
            var (anach, names) = TextSanitizationPipeline.Detect(layered, _sourceVocabulary);
            if (anach.Count == 0 && names.Count == 0)
                _liveTail = Display((_flavour?.Apply(layered, _sourceVocabulary) ?? layered).TrimEnd());
            else
                _frozen = true; // keep the last clean tail; the flagged word never shows
        }
    }

    /// <summary>Finalize the active segment with its authoritative post-sanitizer text.</summary>
    internal void FinalizeSegment(string finalText)
    {
        lock (_lock)
        {
            if (!_accumulate) _finalizedSegments.Clear();
            _finalizedSegments.Add(Display(finalText));
            _liveTail = "";
            _frozen = false;
            _rawStream.Clear();
            _lastSeenCandidate = "";
        }
    }

    // ── Word-boundary helper ─────────────────────────────────────────────────────

    /// <summary>
    /// Trims a partial string back to its last completed word so an in-flight final word (which could
    /// still turn into a forbidden term once finished) is never previewed. Returns "" if no word is
    /// complete yet.
    /// </summary>
    private static string UpToLastWordBoundary(string s)
    {
        if (s.Length == 0) return s;
        if (IsBoundary(s[^1])) return s;
        for (int k = s.Length - 1; k >= 0; k--)
            if (IsBoundary(s[k])) return s.Substring(0, k + 1);
        return "";
    }

    private static bool IsBoundary(char c) => char.IsWhiteSpace(c) || char.IsPunctuation(c);
}

/// <summary>Builds the box title for a modus mentis — just the name (no level dots).</summary>
public static class PreviewTitles
{
    /// <summary>The mind's name and its level, one mark a level: a level is a die it brings to a roll.</summary>
    public static string For(ModusMentis mm)
        => $"{mm.DisplayName.ToUpper()} {new string(Config.Symbols.ModusMentisLevelIndicator, System.Math.Clamp(mm.Level, 0, 10))}".TrimEnd();
}

/// <summary>Adapts a <see cref="PreviewPart"/> segment to the <see cref="ILlmPreviewSink"/> the rewriter calls.</summary>
internal sealed class PreviewSegmentSink : ILlmPreviewSink
{
    private readonly PreviewPart _part;
    public PreviewSegmentSink(PreviewPart part) => _part = part;
    public void OnToken(string rawToken) => _part.FeedToken(rawToken);
    public void OnComplete(string finalText) => _part.FinalizeSegment(finalText);
    public void OnSourceVocabulary(IReadOnlySet<string>? vocabulary) => _part.SetSourceVocabulary(vocabulary);
    public void OnFlavour(Sanitizer.PersonaFlavour? flavour) => _part.SetFlavour(flavour);
}

