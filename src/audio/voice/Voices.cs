using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace Cathedral.Audio.Voice;

/// <summary>
/// One text a mind says aloud: its clip being made on the voice worker, then played while the text
/// is written to the rhythm of it (<see cref="CharsShown"/>). Made by <see cref="Voices.Speak"/> as
/// soon as the model has finished the text, so the voice is being read while the picture is still
/// being drawn.
/// </summary>
public sealed class VoiceLine
{
    private const int Waiting = 0, ReadyState = 1, FailedState = 2, CancelledState = 3;
    private int _state;
    private volatile bool _played;
    private long _startedAt;          // Stopwatch ticks of Play(), for a voice with no device to play on

    internal VoiceLine(string text, VoiceProfile profile, string who, int index)
    {
        Text = text;
        Profile = profile;
        Who = who;
        Index = index;
    }

    /// <summary>The text read, exactly as it is shown (without a line's prefix).</summary>
    public string Text { get; }

    internal VoiceProfile Profile { get; }

    /// <summary>Whose voice, for the log and the CLI.</summary>
    public string Who { get; }

    /// <summary>The accent it is sounded with, for the CLI: its id (<see cref="VoiceAccent.Id"/>), or none.</summary>
    public string AccentId => Profile.Accent?.Id ?? "none";

    /// <summary>Which clause of its text this is, from 0: how far the voice's pace has drifted (<see cref="VoiceDelivery.Drift"/>).</summary>
    public int Index { get; }

    public VoiceClip? Clip { get; private set; }

    /// <summary>How long the clip took to make, in milliseconds.</summary>
    public long RenderMs { get; private set; }

    /// <summary>The clip is made and may be played.</summary>
    public bool Ready => Volatile.Read(ref _state) == ReadyState;

    /// <summary>Nothing more will come of it: made, failed or given up. A failed line is shown as text alone.</summary>
    public bool Settled => Volatile.Read(ref _state) != Waiting;

    public bool Failed => Volatile.Read(ref _state) is FailedState or CancelledState;

    public bool Playing => _played && !Finished;

    public bool Started => _played;

    /// <summary>Starts the voice, once. The text is shown to its rhythm from now.</summary>
    public void Play()
    {
        if (_played || !Ready) return;
        _played = true;
        _startedAt = Stopwatch.GetTimestamp();
        VoiceOut.Play(this);
    }

    /// <summary>Stops the voice, or gives up making it.</summary>
    public void Stop()
    {
        Interlocked.CompareExchange(ref _state, CancelledState, Waiting);
        if (_played) VoiceOut.Stop(this);
    }

    /// <summary>Seconds of the clip heard so far: from the device when there is one, else from the clock.</summary>
    public double Position
    {
        get
        {
            if (!_played) return 0;
            double? heard = VoiceOut.PositionOf(this);
            return heard ?? Stopwatch.GetElapsedTime(_startedAt).TotalSeconds;
        }
    }

    /// <summary>Characters of <see cref="Text"/> said so far: all of it once the last word is.</summary>
    public int CharsShown => Clip == null ? Text.Length : _played ? Clip.CharsAt(Position) : 0;

    /// <summary>The last word has been said (the echoes may ring on).</summary>
    public bool Finished => _played && (Clip == null || Position >= Clip.SpeechEnd);

    /// <summary>
    /// The last word has been said and the pause after it waited out (<see cref="PauseAfter"/>), or
    /// nothing will be said at all: what is said next may begin. A text said a clause at a time
    /// pauses between its clauses as a reader does, the longer at a full stop. The next clause's
    /// swell into its first word (<see cref="VoiceClip.Lead"/>, the same for every clause of a mind)
    /// is heard in that pause and shortens it, down to none.
    /// </summary>
    public bool Through => Failed || _played && (Clip == null
        || Position >= Math.Min(Clip.Seconds, Clip.SpeechEnd + Math.Max(0, PauseAfter - Clip.Lead)));

    /// <summary>
    /// The pause after the text, by the mark it ends on (a full stop's is longer than a comma's), as
    /// long as the voice's delivery makes its pauses (<see cref="VoiceDelivery.Pause"/>).
    /// </summary>
    public double PauseAfter => PauseAfterText(Text) * (Profile.Delivery?.Pause ?? 1) / Cathedral.Config.Voice.Tempo;

    internal static double PauseAfterText(string text)
    {
        int i = text.Length - 1;
        while (i >= 0 && (char.IsWhiteSpace(text[i]) || text[i] is '"' or '\'' or '”' or '’' or ')' or '»')) i--;
        if (i < 0) return CommaPause;
        return text[i] switch
        {
            '.' or '!' or '?' or '…' => StopPause,
            ';' or ':' or '—' or '–' => PartPause,
            _ => CommaPause,
        };
    }

    /// <summary>Seconds of quiet after a sentence, after a semicolon, colon or dash, and after a comma, at the model's own pace (<see cref="Config.Voice.Tempo"/> divides them).</summary>
    internal const float StopPause = 0.30f, PartPause = 0.16f, CommaPause = 0.10f;

    internal bool TryBegin() => Volatile.Read(ref _state) == Waiting;

    internal void Done(VoiceClip? clip, long ms)
    {
        RenderMs = ms;
        Clip = clip;
        Interlocked.CompareExchange(ref _state, clip != null ? ReadyState : FailedState, Waiting);
    }
}

/// <summary>
/// The voices of the minds: whether they speak, and the worker that reads every text the model
/// finishes into a voice, one at a time, in the order they were finished. See
/// <see cref="InnerVoice"/> for what a voice is made of and <see cref="VoiceOut"/> for how it is
/// played and how the music makes room for it.
/// </summary>
public static class Voices
{
    private static readonly BlockingCollection<Action> Work = new();
    private static Thread? _worker;
    private static readonly object Gate = new();

    /// <summary>
    /// Whether a text written by a mind is said aloud: the flags (<see cref="Config.Voice.Enabled"/>),
    /// the player's setting (<see cref="UserSettings.VoiceEnabled"/>, which <c>--voice</c> overrides
    /// for a run), and a model to say it with.
    /// </summary>
    public static bool Enabled => Wanted && VoiceModel.Problem == null;

    private static bool Wanted => Config.Voice.Enabled && (UserSettings.VoiceEnabled || Config.Voice.Forced);

    /// <summary>
    /// The volume the voices are played at, 0..1: the player's VOICE slider
    /// (<see cref="UserSettings.VoiceVolume01"/>) over <see cref="Config.Voice.BaseGain"/>, the level a
    /// voice sits at under the music at full slider. Read as each block is filled, so a change is heard at once.
    /// </summary>
    public static float Volume => Config.Voice.BaseGain * UserSettings.VoiceVolume01;

    /// <summary>Stops every voice playing, faded: the player turned the voices off.</summary>
    public static void StopAll() => VoiceOut.StopAll();

    /// <summary>Loads the model on the worker, so the first text does not wait for it. Nothing if voices are off.</summary>
    public static void Warm()
    {
        if (!Wanted) return;
        Post(() =>
        {
            if (!VoiceModel.Ensure()) return;
            VoiceOut.EnsureOpen();
            if (Noises != null) VoiceModel.WarmNoises(Noises());
        });
    }

    /// <summary>
    /// Every noise the voices will ask for (<see cref="VoiceProfile.Noise"/>), so <see cref="Warm"/>
    /// loads their copies of the model before a voice waits for one. Set by the game.
    /// </summary>
    public static Func<IEnumerable<VoiceNoise>>? Noises { get; set; }

    /// <summary>How many copies of the model are loaded: its own, and one for each noise a voice asked for.</summary>
    public static int ModelCopies => VoiceModel.Copies;

    /// <summary>Whether a voice's accent is heard (<see cref="VoiceProfile.Accent"/>), and why not: for the log, the audit and <c>inspect voice</c>.</summary>
    public static string AccentState => VoiceModel.AccentState;

    /// <summary>
    /// Begins reading <paramref name="text"/> in <paramref name="profile"/>'s voice, on the worker,
    /// as the clause <paramref name="index"/> of the text it is part of (from 0).
    /// Null when voices are off; otherwise a line that settles ready, or failed, in its own time.
    /// </summary>
    public static VoiceLine? Speak(string text, VoiceProfile profile, string who, int index = 0)
    {
        if (!Enabled || string.IsNullOrWhiteSpace(text)) return null;
        var line = new VoiceLine(text, profile, who, index);
        Post(() => Make(line));
        return line;
    }

    /// <summary>
    /// The speakers to write into the model's table before it is loaded (see <see cref="DesignedSpeaker"/>),
    /// from the table as the model ships it. Set by the game before the first voice; a model already
    /// loaded is not loaded again.
    /// </summary>
    public static Func<float[][]?, IReadOnlyList<DesignedSpeaker>>? SpeakerDesign
    {
        get => VoiceModel.Design;
        set => VoiceModel.Design = value;
    }

    /// <summary>How the speakers' table stands in the loaded model, for the audit and the log.</summary>
    public static string SpeakerTableState => VoiceModel.TableState;

    /// <summary>Reads a text into a clip on the calling thread, as the clause <paramref name="index"/> of its text: the offline render.</summary>
    public static VoiceClip? Render(string text, VoiceProfile profile, int index = 0) => Read(text, profile, index);

    private static void Post(Action a)
    {
        lock (Gate)
        {
            if (_worker == null)
            {
                _worker = new Thread(Loop) { IsBackground = true, Name = "Voices", Priority = ThreadPriority.BelowNormal };
                _worker.Start();
            }
        }
        Work.Add(a);
    }

    private static void Loop()
    {
        foreach (var a in Work.GetConsumingEnumerable())
        {
            try { a(); }
            catch (Exception ex) { Console.WriteLine($"[voice] worker: {ex.GetType().Name}: {ex.Message}"); }
        }
    }

    private static void Make(VoiceLine line)
    {
        if (!line.TryBegin()) return;     // given up before its turn came
        var sw = Stopwatch.StartNew();
        VoiceClip? clip = null;
        try { clip = Read(line.Text, line.Profile, line.Index); }
        catch (Exception ex) { Console.WriteLine($"[voice] {line.Who}: {ex.GetType().Name}: {ex.Message}"); }
        line.Done(clip, sw.ElapsedMilliseconds);
        if (clip != null)
            Console.WriteLine($"[voice] {line.Who}: {clip.SpeechEnd:F1}s of voice made in {sw.ElapsedMilliseconds} ms ({line.Text.Length} chars).");
    }

    /// <summary>
    /// The voice of <paramref name="text"/>, the clause <paramref name="index"/> of its text: each phrase
    /// read at the delivery's pace for how far into the text it is, its end bent as the delivery bends
    /// a sentence's last words, the pauses between as long as the delivery makes them.
    /// </summary>
    private static VoiceClip? Read(string text, VoiceProfile p, int index)
    {
        if (!VoiceModel.Ensure()) return null;
        var d = p.Delivery ?? Plain;
        // Many voices: each clause of the text read by the next of them, at its own pitch.
        int reader = p.Speaker;
        if (p.Voices is { Count: > 0 } voices)
        {
            var (who, semis) = voices[index % voices.Count];
            reader = who;
            p = p with { Semitones = p.Semitones + semis };
        }
        double tape = Math.Pow(2, p.Semitones / 12.0);
        float speed = (float)(p.Speed * Cathedral.Config.Voice.ModelSpeed / tape);
        int rate = VoiceModel.SampleRate;
        var pieces = new List<float[]>();
        var spans = new List<VoiceClip.Span>();
        int pos = 0;
        var phrases = Phrases(text);
        for (int k = 0; k < phrases.Count; k++)
        {
            var (c0, c1, pause) = phrases[k];
            pause *= d.Pause;
            var y = VoiceModel.Read(Speakable(text[c0..c1]), reader, speed * d.PaceAt(index + k), p.Noise, p.Accent);
            if (y == null) return null;
            y = Trim(y, rate);
            if (y.Length == 0) continue;
            if (d.Final != 0) y = Bend(y, EndsSentence(text, c1) ? d.Final : d.Final * VoiceDelivery.OpenShare, d.FinalShare);
            spans.Add(new VoiceClip.Span(c0, c1, pos, pos + y.Length));
            pieces.Add(y);
            pos += y.Length;
            if (k < phrases.Count - 1)
            {
                var gap = new float[(int)(pause / Cathedral.Config.Voice.Tempo * tape * rate)];
                pieces.Add(gap);
                pos += gap.Length;
            }
        }
        if (pos == 0) return null;
        var raw = new float[pos];
        int at = 0;
        foreach (var piece in pieces) { Array.Copy(piece, 0, raw, at, piece.Length); at += piece.Length; }
        if (p.Possessor >= 0 && p.PossessorMix > 0) raw = Possess(raw, rate, spans, text, p, speed, d, index);
        p = p with { Clause = index };
        return InnerVoice.Render(raw, rate, spans, p, text);
    }

    /// <summary>
    /// A second speaker reading the same words under the voice, out of step with it: each phrase
    /// begun a little ahead of the voice's own and read slower, so it starts before the words and
    /// ends after them, at its own pitch. The spans stay the voice's own.
    /// </summary>
    private static float[] Possess(float[] raw, int rate, List<VoiceClip.Span> spans, string text, VoiceProfile p,
                                   float speed, VoiceDelivery d, int index)
    {
        var outp = new List<float>(raw);
        float own = Rms(raw);
        for (int k = 0; k < spans.Count; k++)
        {
            var sp = spans[k];
            var y = VoiceModel.Read(Speakable(text[sp.C0..sp.C1]), p.Possessor, speed * d.PaceAt(index + k) * 0.88f, p.Noise, p.Accent);
            if (y == null) continue;
            y = Trim(y, rate);
            if (y.Length == 0) continue;
            if (p.PossessorSemitones != 0) y = InnerVoice.Repitch(y, rate, p.PossessorSemitones);
            float g = p.PossessorMix * own / (Rms(y) + 1e-9f);
            int start = Math.Max(0, (int)sp.T0 - rate * 9 / 100);
            while (outp.Count < start + y.Length) outp.Add(0);
            for (int i = 0; i < y.Length; i++) outp[start + i] += g * y[i];
        }
        return outp.ToArray();
    }

    private static float Rms(float[] y)
    {
        double s = 0;
        foreach (var v in y) s += v * v;
        return (float)Math.Sqrt(s / Math.Max(1, y.Length));
    }

    /// <summary>
    /// The text cut where it is read apart: after a sentence (a long pause) and after a semicolon,
    /// a colon or a dash (a short one). Commas are left to the model, which pauses at them as a
    /// reader does; a phrase read apart is read with an ending's fall. Each is [start, end) in the
    /// text, with the pause after it in seconds.
    /// </summary>
    internal static List<(int C0, int C1, float Pause)> Phrases(string text)
    {
        var list = new List<(int, int, float)>();
        int start = 0;
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            bool stop = ch is '.' or '!' or '?' or '…';
            bool part = ch is ';' or ':' or '—' or '–';
            if (!stop && !part) continue;
            // A run of marks ("?!", "...") ends together; the cut is after a space or the end.
            int j = i;
            while (j + 1 < text.Length && (text[j + 1] is '.' or '!' or '?' or '…' or '"' or '\'' or '”' or '’' or ')')) j++;
            if (j + 1 < text.Length && !char.IsWhiteSpace(text[j + 1]) && !part) { i = j; continue; }
            Add(list, text, start, j + 1, stop ? VoiceLine.StopPause : VoiceLine.PartPause);
            start = j + 1;
            i = j;
        }
        Add(list, text, start, text.Length, VoiceLine.StopPause);
        return list;
    }

    private static void Add(List<(int, int, float)> list, string text, int c0, int c1, float pause)
    {
        while (c0 < c1 && char.IsWhiteSpace(text[c0])) c0++;
        while (c1 > c0 && char.IsWhiteSpace(text[c1 - 1])) c1--;
        bool letters = false;
        for (int i = c0; i < c1 && !letters; i++) letters = char.IsLetterOrDigit(text[i]);
        if (letters) list.Add((c0, c1, pause));
    }

    private static readonly VoiceDelivery Plain = new();

    /// <summary>Whether the phrase ending at <paramref name="c1"/> ends a sentence (its marks and closing quotes passed over).</summary>
    private static bool EndsSentence(string text, int c1)
    {
        int i = c1 - 1;
        while (i >= 0 && text[i] is '"' or '\'' or '”' or '’' or ')' or '»') i--;
        return i >= 0 && text[i] is '.' or '!' or '?' or '…';
    }

    /// <summary>
    /// The last <paramref name="share"/> of a phrase bent by <paramref name="semitones"/>, easing in, as
    /// a tape slowed (a fall) or hurried (a rise) at its end. The phrase's span is measured after it,
    /// so the text still follows the voice.
    /// </summary>
    private static float[] Bend(float[] y, float semitones, float share)
    {
        int s0 = (int)(y.Length * (1 - share));
        int n = y.Length - s0;
        if (n < 32) return y;
        var outp = new List<float>(y.Length + n);
        for (int i = 0; i < s0; i++) outp.Add(y[i]);
        double pos = s0;
        while (pos < y.Length - 1)
        {
            double u = (pos - s0) / n;
            double r = Math.Pow(2, semitones * u * u / 12.0);
            int i0 = (int)pos;
            double f = pos - i0;
            outp.Add((float)(y[i0] * (1 - f) + y[i0 + 1] * f));
            pos += r;
        }
        return outp.ToArray();
    }

    /// <summary>What the phonemiser is handed: the same words, without the marks it would read or stumble on.</summary>
    private static string Speakable(string s)
        => s.Replace('—', ',').Replace('–', ',').Replace('“', ' ').Replace('”', ' ').Replace('"', ' ')
            .Replace('«', ' ').Replace('»', ' ').Replace('*', ' ').Replace('_', ' ').Trim();

    /// <summary>The phrase without the silence the model puts round it, keeping 20 ms either side.</summary>
    private static float[] Trim(float[] y, int rate)
    {
        float peak = 0;
        foreach (var v in y) peak = Math.Max(peak, Math.Abs(v));
        if (peak <= 0) return Array.Empty<float>();
        float thr = 0.02f * peak;
        int a = 0, b = y.Length - 1;
        while (a < y.Length && Math.Abs(y[a]) <= thr) a++;
        while (b > a && Math.Abs(y[b]) <= thr) b--;
        int keep = rate / 50;
        a = Math.Max(0, a - keep);
        b = Math.Min(y.Length - 1, b + keep);
        return y[a..(b + 1)];
    }
}
