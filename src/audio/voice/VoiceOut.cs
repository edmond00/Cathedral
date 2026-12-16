using System;
using System.Diagnostics;
using System.Threading;

namespace Cathedral.Audio.Voice;

/// <summary>
/// Plays the minds' voices: a stream of its own beside the music's (waveOut on Windows, OpenAL
/// elsewhere, <see cref="PcmStreams"/>), opened on the first voice and kept, one line at a time.
///
/// <para>It knows when what it plays is heard: a block is filled a queue's depth before it reaches
/// the speakers, so a line's first sample is heard that long after it was filled, and the text on
/// screen is written to what is heard, not to what is filled (<see cref="PositionOf"/>).</para>
///
/// <para>It says when a voice is speaking (<see cref="SpeakingChanged"/>), so the music can make room:
/// raised as a line starts and again <see cref="Config.Voice.DuckHoldSeconds"/> after the last one
/// ends, so the music does not swell back between two lines said one after the other. Raised on the
/// stream's thread or the caller's; handlers must be thread-safe and quick.</para>
/// </summary>
internal static class VoiceOut
{
    private static readonly object Gate = new();
    private static IPcmStream? _stream;
    private static bool _opened;
    private static long _openedAt;

    // The line playing, how far it is filled, and when its first sample is heard (Stopwatch ticks).
    private static volatile VoiceLine? _line;
    // The line whose last block is filled and still in the queue: heard on the same clock until then.
    private static VoiceLine? _ending;
    // A line cut short by the next one (its echoes still ringing): faded out under it, not cut.
    private static VoiceLine? _tail;
    private static int _tailFilled, _tailFade;
    private static int _filled;
    private static long _heardFrom;
    private static long _quietSince;  // when the last line finished filling, for the hold
    private static int _fadeLeft = -1; // frames left of a stopped line's fade; -1 while it plays on
    private const int FadeFrames = VoiceDsp.Rate * 40 / 1000;
    private static volatile bool _speaking;

    /// <summary>True when a voice starts, false once the voices have been quiet a moment.</summary>
    public static event Action<bool>? SpeakingChanged;

    public static bool Speaking => _speaking;

    /// <summary>The volume voices are played at, 0..1.</summary>
    public static float Volume { get; set; } = 1f;

    /// <summary>Whether there is a device to play on (false under --silent and with no output).</summary>
    public static bool HasOutput => _stream != null;

    public static void Play(VoiceLine line)
    {
        EnsureOpen();
        lock (Gate)
        {
            if (_line is { Clip: { } oc } old && old != line && _filled < oc.Frames)
            {
                _tail = old;
                _tailFilled = _filled;
                _tailFade = _fadeLeft >= 0 ? _fadeLeft : FadeFrames;
            }
            _filled = 0;
            _heardFrom = 0;
            _fadeLeft = -1;
            _ending = null;
            _line = line;
        }
        SetSpeaking(true);
    }

    public static void Stop(VoiceLine line)
    {
        lock (Gate)
        {
            if (_ending == line) { _ending = null; return; }   // already filled; the queue cannot be called back
            if (_line != line) return;
            if (_stream == null) { _line = null; _quietSince = Stopwatch.GetTimestamp(); }
            // Not cut: faded out over a few tens of milliseconds, a queue later.
            else if (_fadeLeft < 0) _fadeLeft = FadeFrames;
        }
        if (_stream == null) SetSpeaking(false);
    }

    /// <summary>Seconds of <paramref name="line"/> heard so far; null when it is not played through a device.</summary>
    public static double? PositionOf(VoiceLine line)
    {
        if (_stream == null) return null;
        lock (Gate)
        {
            double end = line.Clip?.Seconds ?? 0;
            bool heard = _line == line && _fadeLeft < 0 || _ending == line;
            if (!heard) return end;                                                   // finished, or stopped
            if (_heardFrom == 0) return 0;
            return Math.Clamp(Stopwatch.GetElapsedTime(_heardFrom).TotalSeconds, 0, end);
        }
    }

    /// <summary>Closes the stream: the game is ending.</summary>
    public static void Shutdown()
    {
        lock (Gate)
        {
            _line = null;
            _ending = null;
            _tail = null;
            _stream?.Dispose();
            _stream = null;
        }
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
            if (_tail?.Clip is { } tc)
            {
                float tv = Volume;
                int m = Math.Min(frames, Math.Min(tc.Frames - _tailFilled, _tailFade));
                for (int i = 0; i < m; i++)
                {
                    float g = tv * (_tailFade - i) / (float)FadeFrames;
                    left[i] += tc.Left[_tailFilled + i] * g;
                    right[i] += tc.Right[_tailFilled + i] * g;
                }
                _tailFilled += m;
                _tailFade -= m;
                if (_tailFade <= 0 || _tailFilled >= tc.Frames) _tail = null;
            }
            var line = _line;
            var clip = line?.Clip;
            if (clip != null)
            {
                if (_filled == 0)
                    _heardFrom = Stopwatch.GetTimestamp() + (long)(QueueSeconds() * Stopwatch.Frequency);
                int n = Math.Min(frames, clip.Frames - _filled);
                float v = Volume;
                if (_fadeLeft >= 0) n = Math.Min(n, _fadeLeft);
                for (int i = 0; i < n; i++)
                {
                    float g = _fadeLeft >= 0 ? v * (_fadeLeft - i) / (float)FadeFrames : v;
                    left[i] += clip.Left[_filled + i] * g;
                    right[i] += clip.Right[_filled + i] * g;
                }
                _filled += n;
                if (_fadeLeft >= 0) _fadeLeft -= n;
                if (_filled >= clip.Frames || _fadeLeft == 0)
                {
                    _ending = _fadeLeft < 0 ? line : null;
                    _line = null;
                    // Heard a queue later than filled: the hold runs from then.
                    _quietSince = Stopwatch.GetTimestamp() + (long)(QueueSeconds() * Stopwatch.Frequency);
                }
            }
            else if (_speaking && _quietSince != 0
                     && Stopwatch.GetTimestamp() - _quietSince > Config.Voice.DuckHoldSeconds * Stopwatch.Frequency)
                ended = true;
        }
        if (ended) SetSpeaking(false);
    }

    private static void SetSpeaking(bool on)
    {
        if (_speaking == on) return;
        _speaking = on;
        if (on) _quietSince = 0;
        try { SpeakingChanged?.Invoke(on); }
        catch (Exception ex) { Console.WriteLine($"[voice] speaking handler: {ex.GetType().Name}: {ex.Message}"); }
    }
}
