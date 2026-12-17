using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Cathedral.Audio.Voice;
using Cathedral.Game.AreaArt;
using Cathedral.Game.Narrative.Sanitizer;

namespace Cathedral.Game.Narrative.Preview;

/// <summary>One rendered block in the preview box: its display text.</summary>
public readonly record struct PreviewSegment(string Text);

/// <summary>
/// Immutable view of the preview box for one rendered frame. The renderer reads only this.
/// </summary>
public readonly record struct PreviewSnapshot(bool Active, string Title, IReadOnlyList<PreviewSegment> Segments, bool Complete,
                                              ScenePicture? Picture = null, bool Written = true, TextReveal? Reveal = null,
                                              PreviewVoice? Voice = null, int At = -1)
{
    /// <summary>
    /// The text of the segment the box's title and picture belong to, alone: what a box that clears
    /// its text at each new segment shows (the conversation's replies). Empty while a new segment's
    /// picture appears with nothing written under it yet.
    /// </summary>
    public IReadOnlyList<PreviewSegment> Current
        => At < 0 ? Segments : At < Segments.Count ? new[] { Segments[At] } : System.Array.Empty<PreviewSegment>();

    /// <summary>
    /// Whether CONTINUE may be offered: the text is written by the model and shown on screen
    /// (<see cref="Written"/>), and the picture over it has finished appearing.
    /// </summary>
    public bool Ready => Complete && Written && (Picture?.Revealed ?? true);

    /// <summary>
    /// Whether something is left to show at once on a click: the picture still appearing, or text
    /// the model has written and the box not yet. Not the model's own pace, which no click hurries.
    /// </summary>
    public bool Behind => Picture is { Revealed: false } || !Written;

    /// <summary>Flat text shown (segments joined by newlines) — used by the CLI `preview` report.</summary>
    public string DisplayText => string.Join("\n", Segments.Select(s => s.Text));
    public static readonly PreviewSnapshot Inactive = new(false, "", System.Array.Empty<PreviewSegment>(), false);
}

/// <summary>
/// The voice of the segment a preview box is showing, as the CLI reads it: its clauses' lines (see
/// <see cref="SpokenSegment"/>) and whether the model has finished it.
/// </summary>
/// <summary>
/// Who says a part's text aloud: the voice it is read with, and who it is for <see cref="VoiceLine.Who"/>
/// (a mind's id, or <c>npc:&lt;archetype&gt;</c> for a person of a place).
/// </summary>
public sealed record SpokenVoice(VoiceProfile Profile, string Who)
{
    /// <summary>The voice of what <paramref name="mind"/> writes.</summary>
    public static SpokenVoice Of(ModusMentis mind) => new(MindVoices.For(mind), mind.ModusMentisId);
}

public sealed record PreviewVoice(IReadOnlyList<VoiceLine> Lines, bool Closed);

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
            if (_current != null) return _current.View();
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
    /// <see cref="BeginPart(string, Func{string, string}?)"/> for a text said aloud in
    /// <paramref name="voice"/> with no picture over it: what a person spoken to says.
    /// </summary>
    public PreviewPart BeginPart(string title, SpokenVoice? voice, Func<string, string>? transform = null)
        => Begin(title, accumulate: false, linePrefix: "", transform, mind: null, voice);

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

    private PreviewPart Begin(string title, bool accumulate, string linePrefix, Func<string, string>? transform, ModusMentis? mind,
        SpokenVoice? voice = null)
    {
        // The picture is drawn (or taken from the cache) before the lock: a first drawing takes
        // tens of milliseconds, and the UI thread reads the snapshot under this lock every frame.
        var art = mind != null ? MindPictures.For(mind) : null;
        lock (_lock)
        {
            var part = new PreviewPart(title, _lock, accumulate, linePrefix, transform);
            part.Speaker = voice ?? (mind != null ? SpokenVoice.Of(mind) : null);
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
            // A picture still appearing, or a text still being shown, is not continued past: the
            // press shows it whole.
            if (_current.FinishShowing()) return false;
            commit = _current.CommitAction;
            _current.StopVoices();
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

    /// <summary>
    /// A click on the box: the picture still appearing is shown whole, or else the text the model has
    /// written and the box not yet. True when it showed anything; nothing for the model's own pace.
    /// </summary>
    public bool FinishShowing()
    {
        lock (_lock) return _current?.FinishShowing() ?? false;
    }

    /// <summary>Force-clears the session (e.g. on cancellation / mode exit). Does not run pending commits.</summary>
    public void Reset()
    {
        lock (_lock)
        {
            _current?.StopVoices();
            foreach (var p in _pending) p.StopVoices();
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
    // The title and the picture each finalized segment was written under: a conversation's replies
    // are each in the voice of their own mind, and the box shows the one being shown, not the one
    // the model has reached.
    private readonly List<(string Title, ScenePicture? Picture)> _finalizedLooks = new();
    // The voice each finalized segment is said in, a clause at a time (null: not said aloud); the
    // segment is written as it is said (TextReveal).
    private readonly List<SpokenSegment?> _finalizedVoices = new();
    private string _liveTail = "";               // the text of the segment being streamed, as it is shown
    private bool _open;                          // a segment is begun and not yet finalized
    private readonly TextReveal _reveal = new(); // the pace the text is shown at, apart from the model's

    // The segment being streamed. Said aloud, it is shown and said a clause at a time as the clauses
    // come (OnClause), and the tokens are not shown; read only, it is shown a whole word at a time
    // as the tokens come, through the same words of the world the clauses go through.
    private bool _liveSpoken;
    private SpokenSegment? _liveVoice;
    private readonly StringBuilder _liveClauses = new();
    private readonly StringBuilder _rawStream = new();
    private string _lastSeenCandidate = "";
    private IReadOnlySet<string>? _sourceVocabulary;
    private Sanitizer.PersonaFlavour? _flavour;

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

    /// <summary>
    /// The voice the segment being streamed is said aloud in, a clause at a time as it is written
    /// (<see cref="Voices"/>): the mind writing it, or the person speaking; null for a part nobody
    /// says (an outcome no mind narrates), which is only ever read.
    /// </summary>
    internal SpokenVoice? Speaker { get; set; }

    /// <summary>Whether a segment begun now is said aloud: somebody says it, and the voices are on.</summary>
    private bool SpeakerSpeaks => Speaker != null && Voices.Enabled;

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
            lock (_lock) return Texts(null).Select(t => new PreviewSegment(t)).ToList();
        }
    }

    /// <summary>Every segment's text as the model has written it so far, and the look each is shown under.</summary>
    private List<string> Texts(List<(string Title, ScenePicture? Picture)>? looks)
    {
        var texts = new List<string>();
        for (int i = 0; i < _finalizedSegments.Count; i++)
        {
            texts.Add(_linePrefix + _finalizedSegments[i]);
            looks?.Add(_finalizedLooks[i]);
        }
        if (_liveTail.Length > 0)
        {
            texts.Add(_linePrefix + _liveTail);
            looks?.Add((_title, Picture));
        }
        return texts;
    }

    /// <summary>
    /// Whether segment <paramref name="i"/> may be begun on screen as far as its voice goes: a segment
    /// said aloud waits until its first clause is written by the model and its voice made (or failed,
    /// and it is only written); the clauses after it are said as they come. One no mind says waits
    /// for nothing.
    /// </summary>
    private bool VoiceAllows(int i)
    {
        if (!Voices.Enabled || VoiceOf(i) is not { } v) return true;
        return v.Pieces.Count > 0 ? v.Pieces[0].Line.Settled : v.Closed;
    }

    /// <summary>The voice of segment <paramref name="i"/>: a finalized one's, or the one being streamed.</summary>
    private SpokenSegment? VoiceOf(int i)
        => i < _finalizedVoices.Count ? _finalizedVoices[i] : i == _finalizedVoices.Count && _open ? _liveVoice : null;

    /// <summary>
    /// Stops what this part is saying and gives up what it has not begun to say: the part is
    /// continued past or thrown away. A clause whose last word is said is left to ring out.
    /// </summary>
    internal void StopVoices()
    {
        lock (_lock)
        {
            foreach (var v in _finalizedVoices) v?.Stop();
            _liveVoice?.Stop();
        }
    }

    /// <summary>
    /// The box as it is shown now: the text the model has written, brought on screen at its own
    /// pace (<see cref="TextReveal"/>) once the picture it is written under has appeared, and the
    /// title and picture of the segment being shown. Advances that pace; read once a frame or more.
    /// </summary>
    internal PreviewSnapshot View()
    {
        lock (_lock)
        {
            var looks = new List<(string Title, ScenePicture? Picture)>();
            var texts = Texts(looks);
            _reveal.Advance(texts, i => (looks[i].Picture?.Revealed ?? true) && VoiceAllows(i), VoiceOf, _linePrefix.Length);
            bool all = _reveal.AllShown(texts);
            // The look of the segment being shown; once all that has come is shown and another
            // segment is begun with nothing in it yet, that one's: its picture appears while the
            // model starts on it.
            bool fresh = texts.Count == 0 || all && _open && _liveTail.Length == 0;
            int at = fresh ? texts.Count : Math.Min(_reveal.Segment, looks.Count - 1);
            var look = fresh ? (Title: _title, Picture: Picture) : looks[at];
            // What is to be written under a picture still appearing is ready: the rest of it is drawn
            // faster, so the text and the voice are not kept waiting for it.
            if (look.Picture is { Revealed: false } drawing && at < texts.Count
                && texts[at].Length > _linePrefix.Length && VoiceAllows(at))
                drawing.Hasten();
            var shown = new List<PreviewSegment>();
            int current = -1;
            for (int i = 0; i < texts.Count; i++)
            {
                int n = _reveal.ShownOf(i, texts[i]);
                if (n <= 0) continue;
                if (i == at) current = shown.Count;
                shown.Add(new PreviewSegment(texts[i][..n]));
            }
            // The look's own segment among those shown. While the next has nothing yet it is past the
            // end, unless the same mind writes it under the same picture: the segment before then
            // stays, so a box shown a segment at a time is not blank while the model starts the next.
            if (current < 0)
                current = fresh && shown.Count > 0 && texts.Count > 0
                          && looks[texts.Count - 1].Picture is { } before && ReferenceEquals(before, look.Picture)
                    ? shown.Count - 1 : shown.Count;
            var spoken = texts.Count == 0 ? null : VoiceOf(Math.Min(_reveal.Segment, texts.Count - 1));
            var voice = spoken == null ? null : new PreviewVoice(spoken.Pieces.ConvertAll(p => p.Line), spoken.Closed);
            return new PreviewSnapshot(true, look.Title, shown, _complete, look.Picture, all, _reveal, voice, current);
        }
    }

    /// <summary>
    /// A click on the box: the picture of the segment being shown, still appearing, is shown whole;
    /// or else that segment's text as far as the model has written it. True when it showed anything.
    /// </summary>
    internal bool FinishShowing()
    {
        lock (_lock)
        {
            var snap = View();
            if (snap.Picture is { Revealed: false } drawing) { drawing.RevealAll(); return true; }
            if (snap.Written) return false;
            _reveal.ShowSegment(Texts(null));
            return true;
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
            Speaker = SpokenVoice.Of(mind);
        }
        StartSegment();
        return new PreviewSegmentSink(this);
    }

    /// <summary>Reset per-segment extraction state (called when a new segment starts streaming).</summary>
    internal void StartSegment()
    {
        lock (_lock)
        {
            _open = true;
            _rawStream.Clear();
            _lastSeenCandidate = "";
            _liveTail = "";
            _liveClauses.Clear();
            _liveSpoken = SpeakerSpeaks;
            _liveVoice = _liveSpoken ? new SpokenSegment() : null;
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
    /// segment is started and before the first token, so the words shown live are replaced exactly as
    /// the final text's are (see <see cref="ILlmPreviewSink.OnSourceVocabulary"/>).
    /// </summary>
    internal void SetSourceVocabulary(IReadOnlySet<string>? vocabulary)
    {
        lock (_lock) _sourceVocabulary = vocabulary;
    }

    /// <summary>
    /// Feed one raw token delta: accumulate the growing text and show it to its last whole word,
    /// through the forbidden words and the mind's register as the final text goes. Persona rewrites
    /// stream as raw text (no JSON envelope), so the stream is the growing sentence directly. A
    /// segment said aloud shows its clauses instead (<see cref="FeedClause"/>).
    /// </summary>
    internal void FeedToken(string raw)
    {
        lock (_lock)
        {
            if (!_open || _liveSpoken) return;
            _rawStream.Append(raw);
            string candidate = UpToLastWordBoundary(_rawStream.ToString());
            if (candidate.Length == 0 || candidate == _lastSeenCandidate) return;
            _lastSeenCandidate = candidate;
            string layered = TextSanitizationPipeline.Sanitize(candidate, _sourceVocabulary, log: false);
            _liveTail = Display((_flavour?.Apply(layered, _sourceVocabulary) ?? layered).TrimEnd());
        }
    }

    /// <summary>
    /// One clause of the segment being streamed, as it will stay: shown, and its voice begun at once
    /// on the voice worker, which reads it while the model writes the next.
    /// </summary>
    internal void FeedClause(string clause)
    {
        lock (_lock)
        {
            if (!_open || !_liveSpoken || string.IsNullOrEmpty(clause)) return;
            _liveClauses.Append(clause);
            string before = _liveTail;
            string now = Display(_liveClauses.ToString());
            _liveTail = now;
            AddPieces(_liveVoice!, now, now.StartsWith(before, StringComparison.Ordinal) ? before.Length : CommonPrefix(before, now));
        }
    }

    /// <summary>
    /// The voices of <paramref name="text"/> from <paramref name="from"/> on, a clause at a time, each
    /// read as it is shown, names and all: one clause when it is fed as one, several when a text came
    /// whole (the playground, a fallback).
    /// </summary>
    private void AddPieces(SpokenSegment voice, string text, int from)
    {
        if (Speaker is not { } speaker) return;
        foreach (var (at, clause) in NarrationClauses.Split(text[from..]))
        {
            int start = from + at;
            while (start < text.Length && char.IsWhiteSpace(text[start])) start++;
            string said = clause.Trim();
            if (!said.Any(char.IsLetterOrDigit)) continue;   // a mark alone is shown with the clause before
            if (Voices.Speak(said, speaker.Profile, speaker.Who, voice.Pieces.Count) is { } line)
                voice.Pieces.Add((start, line));
        }
    }

    /// <summary>Finalize the active segment with its authoritative text.</summary>
    internal void FinalizeSegment(string finalText)
    {
        lock (_lock)
        {
            if (!_accumulate)
            {
                foreach (var v in _finalizedVoices) v?.Stop();
                _finalizedSegments.Clear(); _finalizedLooks.Clear(); _finalizedVoices.Clear();
            }
            string shown = Display(finalText);
            SpokenSegment? voice = null;
            if (_liveSpoken)
            {
                voice = _liveVoice ?? new SpokenSegment();
                Reconcile(voice, _liveTail, shown);
                voice.Closed = true;
            }
            _finalizedSegments.Add(shown);
            _finalizedLooks.Add((_title, Picture));
            _finalizedVoices.Add(voice);
            _open = false;
            _liveTail = "";
            _liveClauses.Clear();
            _liveVoice = null;
            _rawStream.Clear();
            _lastSeenCandidate = "";
        }
    }

    /// <summary>
    /// The voice of a segment the model has finished, brought in line with its final text. Normally
    /// the clauses already said are that text but for its end ("..." where a text cut short stops):
    /// nothing to do. Where the final text parts from them (a text that came whole, the neutral line
    /// used in place of a rewrite), the clauses past where they part are given up and the rest of the
    /// final text is said a clause at a time.
    /// </summary>
    private void Reconcile(SpokenSegment voice, string streamed, string final)
    {
        int p = CommonPrefix(streamed, final);
        var pieces = voice.Pieces;
        while (pieces.Count > 0 && pieces[^1].Start >= p)
        {
            pieces[^1].Line.Stop();
            pieces.RemoveAt(pieces.Count - 1);
        }
        int from = 0;
        if (pieces.Count > 0)
        {
            var (start, line) = pieces[^1];
            // The last clause kept says what the final text says from there, but for its marks.
            if (Letters(line.Text) == Letters(final[Math.Min(start, final.Length)..])) return;
            if (line.Started)
            {
                // Already said, and what it says can no longer change: only what the final text
                // goes on to say after it is still to be said.
                int end = Math.Min(final.Length, start + line.Text.Length);
                if (final[end..].Any(char.IsLetterOrDigit)) AddPieces(voice, final, end);
                return;
            }
            line.Stop();
            pieces.RemoveAt(pieces.Count - 1);
            from = start;
        }
        AddPieces(voice, final, from);
    }

    private static string Letters(string s)
        => new string(s.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

    private static int CommonPrefix(string a, string b)
    {
        int n = Math.Min(a.Length, b.Length), i = 0;
        while (i < n && a[i] == b[i]) i++;
        return i;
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
    public void OnClause(string clause) => _part.FeedClause(clause);
    public void OnSourceVocabulary(IReadOnlySet<string>? vocabulary) => _part.SetSourceVocabulary(vocabulary);
    public void OnFlavour(Sanitizer.PersonaFlavour? flavour) => _part.SetFlavour(flavour);
}

