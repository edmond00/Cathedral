using System;
using System.Collections.Generic;
using Cathedral.Audio.Voice;

namespace Cathedral.Game.Narrative.Preview;

/// <summary>
/// The voice of one segment of a preview box: its clauses, each said apart as soon as the model has
/// written it (<see cref="ILlmPreviewSink.OnClause"/>), and where each begins in the segment's text.
/// </summary>
internal sealed class SpokenSegment
{
    /// <summary>
    /// Each clause's voice, in order, with the index in the segment's shown text (without a line's
    /// prefix) of the clause's first character: the text the voice reads begins there.
    /// </summary>
    public readonly List<(int Start, VoiceLine Line)> Pieces = new();

    /// <summary>The model has finished the segment: no more clauses will come.</summary>
    public bool Closed;

    /// <summary>Stops what is said and gives up what is not yet: the box is continued past.</summary>
    public void Stop()
    {
        foreach (var (_, line) in Pieces)
            if (!line.Finished) line.Stop();
    }
}

/// <summary>
/// The pace a preview box's text is written at on screen, which is not the pace the model writes
/// it at. The model streams into the part as fast as it can, from the moment the part is begun; the
/// box shows that text a word at a time, each word a tick, and no faster than
/// <see cref="Config.NarrativeUI.TextMaxCharsPerSecond"/> (never two words closer than
/// <see cref="Config.NarrativeUI.RevealStepMs"/>). A slower model is shown as fast as it writes.
///
/// <para>The text under a picture waits for it: a segment is not begun on screen before the
/// picture it is written under has finished appearing (the gate handed to <see cref="Advance"/>).
/// The picture and the text used to appear together, the text's ticks and the picture's taking
/// turns, and the text arrived as the model sent it, a burst at a time.</para>
///
/// <para>Runs on the clock, from the frame its first word may be written, never on the frame count:
/// a slow frame writes every word that fell due since the last, with one tick. Under <c>--cli</c>
/// (not <c>--record</c>) it is whole at once, as the picture is. A click on the box while it is
/// behind the model shows the segment being written as far as it has come
/// (<see cref="ShowSegment"/>); what comes after is written at the pace again.</para>
///
/// <para>One per <see cref="PreviewPart"/>, read under the session's lock: the UI thread advances it
/// as it reads the snapshot, as a picture's clock runs when it is read.</para>
///
/// <para><b>A text a mind says aloud is written as it is said, a clause at a time.</b> Its segment
/// has a voice (<see cref="SpokenSegment"/>): one line a clause, made on the voice worker as soon as
/// the model has written the clause, while it writes the next. The first clause starts the voice and
/// the text together; each word is written as the voice reaches it, and makes no tick of its own;
/// the next clause is begun once the last is said and the pause after it is waited out
/// (<see cref="VoiceLine.Through"/>), so a long text is said as it is written, with no wait for the
/// model to finish and no gap but a reader's. A clause not yet made holds the text where it is; one
/// whose voice failed is written at the pace above. A click shows the segment whole and the voice goes
/// on to its end; where another segment follows (a conversation's next reply), the writing moves on to
/// it and only the clause being said is finished. Under <c>--cli</c> with <c>--voice</c> nothing is instant, as under
/// <c>--record</c>, so a script can watch it.</para>
/// </summary>
public sealed class TextReveal
{
    private static bool Instant => Cli.CliMode.IsActive && !Record.RecordMode.IsActive && !Voices.Enabled;
    // Where the writing has reached: a segment, and how many of its characters are shown.
    private int _seg, _char;
    private long _nextAt;   // when the next word is due; 0, long past, until the first
    private int _words, _ticked;
    // Where the voice has reached: the segment, and the clause said or to be said next in it.
    private int _vSeg = -1, _vPiece;
    // The clause said last: the next waits out the pause after it.
    private VoiceLine? _lastSaid;

    /// <summary>The segment the writing is in: the first not shown whole, or the last.</summary>
    internal int Segment => _seg;

    /// <summary>
    /// Brings the writing up to now over <paramref name="texts"/> as they stand: a word more, at the
    /// most, when its time has come and <paramref name="mayWrite"/> lets its segment be written. A
    /// segment <paramref name="voiceOf"/> gives a voice is written as that voice says it; its clauses'
    /// places are in the text without the line's prefix, <paramref name="offset"/> long.
    /// </summary>
    internal void Advance(IReadOnlyList<string> texts, Func<int, bool> mayWrite,
                          Func<int, SpokenSegment?>? voiceOf = null, int offset = 0)
    {
        if (texts.Count == 0) return;
        if (Instant) { ShowAllAllowed(texts, mayWrite); return; }
        long now = Environment.TickCount64;
        bool wrote = false;
        while (true)
        {
            Settle(texts);
            string t = texts[_seg];
            if (!mayWrite(_seg)) break;
            // Said aloud: the voice leads, a clause at a time, and the writing follows it.
            if (Voices.Enabled && voiceOf?.Invoke(_seg) is { } spoken && (spoken.Pieces.Count > 0 || !spoken.Closed))
            {
                if (_vSeg != _seg) { _vSeg = _seg; _vPiece = 0; }
                var step = Say(t, spoken, offset, now, ref wrote);
                if (step == Step.Wait) break;
                continue;
            }
            if (_char >= t.Length) break;
            if (!Paced(t, t.Length, now)) break;
            wrote = true;
        }
        // The words a frame wrote together are one tick, as a picture's steps are.
        if (wrote) _words++;
    }

    private enum Step { Wait, Go }

    /// <summary>
    /// One move of a segment said aloud: the clause the voice is at played, its words written as it
    /// says them, and the next clause taken once this one is through.
    /// </summary>
    private Step Say(string t, SpokenSegment spoken, int offset, long now, ref bool wrote)
    {
        var pieces = spoken.Pieces;
        if (_vPiece >= pieces.Count)
        {
            // Every clause come so far is said. A closed segment's text is all theirs; an open one
            // waits for the model's next clause.
            if (spoken.Closed && _char < t.Length) { _char = t.Length; return Step.Go; }
            return Step.Wait;
        }
        var (start, line) = pieces[_vPiece];
        int from = offset + start;
        int end = _vPiece + 1 < pieces.Count ? offset + pieces[_vPiece + 1].Start : t.Length;
        if (!line.Settled) return Step.Wait;           // being made: the text holds where it is
        if (line.Failed)
        {
            // Nothing to say: its words are written at the pace, and the next clause follows them.
            if (_char >= end) { _vPiece++; return Step.Go; }
            if (!Paced(t, end, now)) return Step.Wait;
            wrote = true;
            return Step.Go;
        }
        if (!line.Started)
        {
            if (_lastSaid is { Through: false }) return Step.Wait;   // the pause after the last clause
            line.Play();
            _lastSaid = line;
        }
        int said = line.Finished ? end : Math.Min(end, from + line.CharsShown);
        while (_char < t.Length && WordStart(t, _char) < said) _char = NextWordEnd(t, _char);
        _nextAt = now;
        if (!line.Through) return Step.Wait;
        _vPiece++;
        return Step.Go;
    }

    /// <summary>
    /// The next word up to <paramref name="end"/> written at the pace, when it is due: true when it
    /// was. The pace is kept from word to word, so a slow frame writes the words it was owed; but
    /// after a wait (the model slower than the pace, the picture being drawn) it starts again from
    /// now, and what came in the meantime is not written in one burst.
    /// </summary>
    private bool Paced(string t, int end, long now)
    {
        if (now < _nextAt) return false;
        if (now - _nextAt > CatchUpMs) _nextAt = now;
        int next = Math.Min(Math.Max(end, _char), NextWordEnd(t, _char));
        if (next <= _char) next = NextWordEnd(t, _char);
        long ms = (long)((next - _char) * 1000 / Config.NarrativeUI.TextMaxCharsPerSecond);
        _nextAt += Math.Max(Config.NarrativeUI.RevealStepMs, ms);
        _char = next;
        return true;
    }

    /// <summary>How far behind the pace a frame may be and still be owed its words.</summary>
    private const long CatchUpMs = 250;

    /// <summary>Passes over the segments shown whole to the next there is, and keeps the place inside the text.</summary>
    private void Settle(IReadOnlyList<string> texts)
    {
        if (_seg >= texts.Count) { _seg = texts.Count - 1; _char = texts[_seg].Length; }
        _char = Math.Min(_char, texts[_seg].Length);
        while (_char >= texts[_seg].Length && _seg + 1 < texts.Count) { _seg++; _char = 0; }
    }

    /// <summary>
    /// The segment being shown, as far as the model has written it, shown at once: a click on the
    /// box. The segments after it are shown at the pace, each under its own picture. A voice goes on.
    /// </summary>
    internal void ShowSegment(IReadOnlyList<string> texts)
    {
        if (texts.Count == 0) return;
        Settle(texts);
        _char = texts[_seg].Length;
        _ticked = _words;
        Settle(texts);
    }

    /// <summary>
    /// Everything that has come, shown at once: the CLI. Every segment at once, as far as each may be written. A segment still waits
    /// for the picture it is written under, which matters only under <c>--picture-reveal</c> (every
    /// other picture is whole at once there): a box of replies by several minds then goes from one
    /// mind's picture to the next as a player sees it, and a script can watch it do so. It used to
    /// show everything at once whatever the pictures, and the box opened on its last reply.
    /// </summary>
    private void ShowAllAllowed(IReadOnlyList<string> texts, Func<int, bool> mayWrite)
    {
        while (true)
        {
            Settle(texts);
            if (!mayWrite(_seg)) break;
            _char = texts[_seg].Length;
            if (_seg + 1 >= texts.Count) break;
        }
        _ticked = _words;
    }

    /// <summary>How much of segment <paramref name="i"/> is shown, in characters.</summary>
    internal int ShownOf(int i, string text) => i < _seg ? text.Length : i == _seg ? Math.Min(_char, text.Length) : 0;

    /// <summary>Whether every character that has come is shown.</summary>
    internal bool AllShown(IReadOnlyList<string> texts)
        => texts.Count == 0 || _seg == texts.Count - 1 && _char >= texts[_seg].Length;

    /// <summary>Whether a word was written since the last asked: a tick. Asked once a frame.</summary>
    public bool TickDue()
    {
        if (_words <= _ticked) return false;
        _ticked = _words;
        return true;
    }

    /// <summary>Where the next word from <paramref name="at"/> begins: past the spaces.</summary>
    private static int WordStart(string t, int at)
    {
        while (at < t.Length && char.IsWhiteSpace(t[at])) at++;
        return at;
    }

    /// <summary>
    /// Where the word from <paramref name="at"/> ends: the spaces before it, the word, and a run of
    /// marks alone (a line's " - ") taken with the word after it.
    /// </summary>
    private static int NextWordEnd(string t, int at)
    {
        int i = at;
        while (true)
        {
            while (i < t.Length && char.IsWhiteSpace(t[i])) i++;
            int start = i;
            bool letters = false;
            while (i < t.Length && !char.IsWhiteSpace(t[i])) { letters |= char.IsLetterOrDigit(t[i]); i++; }
            if (letters || i >= t.Length || i == start) return i;
        }
    }
}
