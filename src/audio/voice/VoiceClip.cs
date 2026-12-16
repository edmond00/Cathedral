using System;
using System.Collections.Generic;

namespace Cathedral.Audio.Voice;

/// <summary>
/// A voice ready to play: stereo at <see cref="VoiceDsp.Rate"/>, and where in it each phrase of the
/// text it reads is spoken, so the text on screen can be written as the voice says it.
/// </summary>
public sealed class VoiceClip
{
    /// <summary>
    /// One phrase: characters [<see cref="C0"/>, <see cref="C1"/>) of the text read, spoken from
    /// <see cref="T0"/> to <see cref="T1"/> seconds into the clip.
    /// </summary>
    public readonly record struct Span(int C0, int C1, double T0, double T1);

    internal float[] Left { get; }
    internal float[] Right { get; }
    public IReadOnlyList<Span> Spans { get; }

    /// <summary>The text the clip reads.</summary>
    public string Text { get; }

    /// <summary>When the last word ends: the echoes and the room ring on after it, to <see cref="Seconds"/>.</summary>
    public double SpeechEnd { get; }

    /// <summary>
    /// Seconds of sound before the first word: the swell rising into it. Taken off the pause after
    /// the clause before (<see cref="VoiceLine.Through"/>), so it does not slow the reading.
    /// </summary>
    public double Lead { get; }

    public int Frames => Left.Length;
    public double Seconds => Left.Length / (double)VoiceDsp.Rate;

    internal VoiceClip(float[] left, float[] right, List<Span> spans, double speechEnd, string text, double lead = 0)
    {
        Left = left;
        Right = right;
        Spans = spans;
        SpeechEnd = speechEnd;
        Text = text;
        Lead = lead;
    }

    /// <summary>
    /// How many characters of <see cref="Text"/> have been said <paramref name="seconds"/> into the
    /// clip: within a phrase, in proportion to its time; between two, all of the one before. The
    /// whole text once the last word has been said, so the writing and the voice end together.
    /// </summary>
    public int CharsAt(double seconds)
    {
        if (Spans.Count == 0) return seconds >= SpeechEnd ? Text.Length : 0;
        if (seconds >= Spans[^1].T1) return Text.Length;
        int shown = 0;
        foreach (var s in Spans)
        {
            if (seconds < s.T0) return shown;
            if (seconds < s.T1)
                return s.C0 + (int)Math.Round((s.C1 - s.C0) * (seconds - s.T0) / Math.Max(1e-6, s.T1 - s.T0));
            shown = s.C1;
        }
        return shown;
    }
}
