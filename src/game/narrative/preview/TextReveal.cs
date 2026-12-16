using System;
using System.Collections.Generic;
using Cathedral.Audio.Voice;

namespace Cathedral.Game.Narrative.Preview;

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
/// <para><b>A text a mind says aloud is written as it is said.</b> When its segment has a voice
/// (<see cref="VoiceLine"/>), the gate holds it until the voice is made, the voice starts as the
/// segment does, and each word is written as the voice reaches it: the writing starts and ends with
/// the voice, and makes no tick of its own. A voice that failed leaves its text to the pace above.
/// Under <c>--cli</c> with <c>--voice</c> nothing is instant, as under <c>--record</c>, so a script
/// can watch it.</para>
/// </summary>
public sealed class TextReveal
{
    private readonly bool _instant = Cli.CliMode.IsActive && !Record.RecordMode.IsActive && !Voices.Enabled;
    // Where the writing has reached: a segment, and how many of its characters are shown.
    private int _seg, _char;
    private long _nextAt;   // when the next word is due; 0, long past, until the first
    private int _words, _ticked;

    /// <summary>The segment the writing is in: the first not shown whole, or the last.</summary>
    internal int Segment => _seg;

    /// <summary>
    /// Brings the writing up to now over <paramref name="texts"/> as they stand: a word more, at the
    /// most, when its time has come and <paramref name="mayWrite"/> lets its segment be written.
    /// </summary>
    internal void Advance(IReadOnlyList<string> texts, Func<int, bool> mayWrite,
                          Func<int, VoiceLine?>? voiceOf = null, int offset = 0)
    {
        if (texts.Count == 0) return;
        if (_instant) { ShowAll(texts); return; }
        long now = Environment.TickCount64;
        bool wrote = false;
        while (true)
        {
            Settle(texts);
            string t = texts[_seg];
            if (_char >= t.Length || !mayWrite(_seg)) break;
            // Said aloud: every word the voice has reached, and nothing ahead of it. The text read
            // is the segment without its line's prefix (offset), which is shown with the first word.
            if (voiceOf?.Invoke(_seg) is { Ready: true } voice)
            {
                voice.Play();
                int said = voice.Finished ? t.Length : Math.Min(t.Length, offset + voice.CharsShown);
                while (_char < t.Length && WordStart(t, _char) < said) _char = NextWordEnd(t, _char);
                _nextAt = now;
                if (_char < t.Length) break;
                continue;
            }
            if (now < _nextAt) break;
            // The pace is kept from word to word, so a slow frame writes the words it was owed; but
            // after a wait (the model slower than the pace, the picture being drawn) it starts again
            // from now, and what came in the meantime is not written in one burst.
            if (now - _nextAt > CatchUpMs) _nextAt = now;
            int end = NextWordEnd(t, _char);
            long ms = (long)((end - _char) * 1000 / Config.NarrativeUI.TextMaxCharsPerSecond);
            _nextAt += Math.Max(Config.NarrativeUI.RevealStepMs, ms);
            _char = end;
            wrote = true;
        }
        // The words a frame wrote together are one tick, as a picture's steps are.
        if (wrote) _words++;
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
    /// box. The segments after it are shown at the pace, each under its own picture.
    /// </summary>
    internal void ShowSegment(IReadOnlyList<string> texts)
    {
        if (texts.Count == 0) return;
        Settle(texts);
        _char = texts[_seg].Length;
        _ticked = _words;
        Settle(texts);
    }

    /// <summary>Everything that has come, shown at once: the CLI.</summary>
    internal void ShowAll(IReadOnlyList<string> texts)
    {
        if (texts.Count == 0) return;
        _seg = texts.Count - 1;
        _char = texts[_seg].Length;
        _ticked = _words;
    }

    /// <summary>How much of segment <paramref name="i"/> is shown, in characters.</summary>
    internal int ShownOf(int i, string text) => i < _seg ? text.Length : i == _seg ? Math.Min(_char, text.Length) : 0;

    /// <summary>Whether every character that has come is shown.</summary>
    internal bool AllShown(IReadOnlyList<string> texts)
        => _instant || texts.Count == 0 || _seg == texts.Count - 1 && _char >= texts[_seg].Length;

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
