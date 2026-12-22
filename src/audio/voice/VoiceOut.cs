using System.Diagnostics;

namespace Cathedral.Audio.Voice;

/// <summary>
/// Plays the minds' voices: a stream of its own beside the music's (waveOut on Windows, OpenAL
/// elsewhere, <see cref="PcmStreams"/>), opened on the first voice and kept.
///
/// <para>A text is said a clause at a time, each clause a line of its own, so several lines are
/// mixed at once: a clause's echoes ring on under the next. A line cut short while it still speaks
/// (stopped, or another begun over it) is faded out over 40 ms, never cut.</para>
///
/// <para>It knows when what it plays is heard: a block is filled a queue's depth before it reaches
/// the speakers, so a line's first sample is heard that long after it was filled, and the text on
/// screen is written to what is heard, not to what is filled (<see cref="PositionOf"/>).</para>
///
/// <para>It says when a voice is speaking (<see cref="SpeakingChanged"/>), so the music can make room:
/// raised as a line starts and again <see cref="Config.Voice.DuckHoldSeconds"/> after the last one
/// ends, so the music does not swell back between two clauses or two lines said one after the other.
/// Raised on the stream's thread or the caller's; handlers must be thread-safe and quick.</para>
/// </summary>
internal static class VoiceOut
{
    private static readonly object Gate = new();
    private static IPcmStream? _stream;
    private static bool _opened;
    private static long _openedAt;

    /// <summary>A line being played: how far it is filled, when it is heard, its fade.</summary>
    private sealed class Playing
    {
        public Playing(VoiceLine line, VoiceClip clip) { Line = line; Clip = clip; }
        public readonly VoiceLine Line;
        public readonly VoiceClip Clip;
        public int Filled;
        public long HeardFrom;    // Stopwatch ticks when its first sample is heard; 0 until it is filled
        public long HeardTo;      // ... and its last, once all of it is filled
        public int FadeLeft = -1; // frames left of a stopped line's fade; -1 while it plays on

        public bool AllFilled => Filled >= Clip.Frames || FadeLeft == 0;
        public bool Stopped => FadeLeft >= 0;
    }

    private static readonly List<Playing> _playing = new();
    private static long _quietSince;  // when the last line is heard to its end, for the hold
    private const int FadeFrames = VoiceDsp.Rate * 40 / 1000;
    private static volatile bool _speaking;

    /// <summary>True when a voice starts, false once the voices have been quiet a moment.</summary>
    public static event Action<bool>? SpeakingChanged;

    public static bool Speaking => _speaking;

    /// <summary>Whether there is a device to play on (false under --silent and with no output).</summary>
    public static bool HasOutput => _stream != null;

    public static void Play(VoiceLine line)
    {
        if (line.Clip is not { } clip) return;
        EnsureOpen();
        lock (Gate)
        {
            // Two voices never speak at once: a line still saying its words is faded under the new
            // one. One whose words are said rings on under it.
            long now = Stopwatch.GetTimestamp();
            foreach (var p in _playing)
                if (!p.Stopped && p.Line != line && StillSpeaking(p, now))
                    p.FadeLeft = FadeFrames;
            if (_stream != null && !_playing.Exists(p => p.Line == line))
                _playing.Add(new Playing(line, clip));
        }
        SetSpeaking(true);
    }

    public static void Stop(VoiceLine line)
    {
        bool quiet = false;
        lock (Gate)
        {
            var p = _playing.Find(e => e.Line == line);
            if (p == null) quiet = _stream == null;
            // Already filled: the queue cannot be called back, and it is heard to its end.
            else if (p.AllFilled) _playing.Remove(p);
            // Not cut: faded out over a few tens of milliseconds, a queue later.
            else if (!p.Stopped) p.FadeLeft = FadeFrames;
        }
        if (quiet) SetSpeaking(false);
    }

    /// <summary>Fades out every line playing: the voices were turned off.</summary>
    public static void StopAll()
    {
        lock (Gate)
            foreach (var p in _playing)
                if (!p.AllFilled && !p.Stopped) p.FadeLeft = FadeFrames;
        if (_stream == null) SetSpeaking(false);
    }

    /// <summary>Seconds of <paramref name="line"/> heard so far; null when it is not played through a device.</summary>
    public static double? PositionOf(VoiceLine line)
    {
        if (_stream == null) return null;
        lock (Gate)
        {
            double end = line.Clip?.Seconds ?? 0;
            var p = _playing.Find(e => e.Line == line);
            if (p == null || p.Stopped) return end;                                   // heard through, or stopped
            if (p.HeardFrom == 0) return 0;
            return Math.Clamp(Stopwatch.GetElapsedTime(p.HeardFrom).TotalSeconds, 0, end);
        }
    }

    /// <summary>Closes the stream: the game is ending.</summary>
    public static void Shutdown()
    {
        IPcmStream? stream;
        lock (Gate)
        {
            _playing.Clear();
            stream = _stream;
            _stream = null;
        }
        // Outside the lock: closing waits for the stream's thread, which takes it to fill a block.
        stream?.Dispose();
    }

    /// <summary>Opens the stream if it is not open: on the first voice, or ahead of it (<see cref="Voices.Warm"/>).</summary>
    internal static void EnsureOpen()
    {
        lock (Gate)
        {
            if (_opened) return;
            _opened = true;
            if (Config.Debug.Silent) return;
            _openedAt = Stopwatch.GetTimestamp();
            _stream = PcmStreams.Open(VoiceDsp.Rate, Fill, "voice");
        }
    }

    /// <summary>Whether a line is still saying its words, by what is heard of it.</summary>
    private static bool StillSpeaking(Playing p, long now)
        => p.HeardFrom == 0 || (now - p.HeardFrom) / (double)Stopwatch.Frequency < p.Clip.SpeechEnd;

    /// <summary>The time a block filled now waits in the queue before it is heard.</summary>
    private static double QueueSeconds()
        => PcmStreams.Depth(Stopwatch.GetElapsedTime(_openedAt).TotalSeconds) * PcmStreams.Frames / (double)VoiceDsp.Rate;

    private static void Fill(float[] left, float[] right, int frames)
    {
        Array.Clear(left, 0, frames);
        Array.Clear(right, 0, frames);
        bool ended = false;
        lock (Gate)
        {
            long now = Stopwatch.GetTimestamp();
            long queue = (long)(QueueSeconds() * Stopwatch.Frequency);
            float v = Voices.Volume;
            bool filling = false;
            foreach (var p in _playing)
            {
                if (p.AllFilled) continue;
                if (p.Filled == 0) p.HeardFrom = now + queue;
                var clip = p.Clip;
                int n = Math.Min(frames, clip.Frames - p.Filled);
                if (p.FadeLeft >= 0) n = Math.Min(n, p.FadeLeft);
                for (int i = 0; i < n; i++)
                {
                    float g = p.FadeLeft >= 0 ? v * (p.FadeLeft - i) / (float)FadeFrames : v;
                    left[i] += clip.Left[p.Filled + i] * g;
                    right[i] += clip.Right[p.Filled + i] * g;
                }
                p.Filled += n;
                if (p.FadeLeft >= 0) p.FadeLeft -= n;
                if (p.AllFilled)
                {
                    // Heard a queue later than filled: the hold runs from then.
                    p.HeardTo = now + queue;
                    _quietSince = Math.Max(_quietSince, p.HeardTo);
                }
                else filling = true;
            }
            // A line is let go once its last sample is heard, a stopped one at once: its position
            // then reads as its end.
            _playing.RemoveAll(p => p.AllFilled && (p.Stopped || now >= p.HeardTo));
            if (filling) _quietSince = 0;
            else if (_speaking)
            {
                if (_quietSince == 0) _quietSince = now;
                ended = now - _quietSince > Config.Voice.DuckHoldSeconds * Stopwatch.Frequency;
            }
        }
        if (ended) SetSpeaking(false);
    }

    private static void SetSpeaking(bool on)
    {
        if (_speaking == on) return;
        _speaking = on;
        if (on) lock (Gate) _quietSince = 0;
        try { SpeakingChanged?.Invoke(on); }
        catch (Exception ex) { Console.WriteLine($"[voice] speaking handler: {ex.GetType().Name}: {ex.Message}"); }
    }
}
