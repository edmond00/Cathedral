using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using SherpaOnnx;

namespace Cathedral.Audio.Voice;

/// <summary>
/// The speech model: a Piper voice (VITS, LibriTTS-R, 904 speakers) run by sherpa-onnx, on the CPU,
/// from <c>models/voice/</c>. Loaded once, on first use or on <see cref="Warm"/>, and asked one
/// sentence at a time, by the voice worker in play (<see cref="Voices"/>); a reading is held under a
/// lock all the same (<see cref="ReadGate"/>), since the accent it is sounded with is written first.
///
/// <para>Optional, like the music's SoundFont: a build without <c>models/voice/</c>, or a machine
/// the native runtime will not load on, plays every text as before, silently, and says so once in
/// the log.</para>
///
/// <para>The game writes a speaker of its own for every mind into the model's table of speakers
/// (<see cref="Design"/>, <see cref="SpeakerTable"/>), and the model loaded is a copy carrying them.
/// Where that copy cannot be made or will not load, the model is loaded as shipped and each mind is
/// read by the real speaker its own was made from (<see cref="DesignedSpeaker.Base"/>).</para>
///
/// <para>A voice may have an accent (<see cref="VoiceAccent"/>, a person's people's): the copy names
/// an espeak voice of the game's own (<see cref="EspeakVoice"/>), rewritten before each reading, so an
/// accent costs no copy of the model. Where it cannot be (no copy, no writable espeak data, a model
/// whose voice is named otherwise), every voice is read plain (<see cref="AccentState"/>).</para>
///
/// <para>A voice may ask for a noise of its own (<see cref="VoiceNoise"/>: the mood's steadiness or
/// roughness). The model takes its noise once, as it is loaded, so each setting asked for is a copy
/// of the model loaded beside the first (<see cref="WarmNoises"/>), about 120 MB each.</para>
/// </summary>
internal static class VoiceModel
{
    /// <summary>The files, as the sherpa-onnx bundle names them: see models/README.md, "voice".</summary>
    public const string Folder = "voice";
    public const string ModelFile = "en_US-libritts_r-medium.onnx";

    private static readonly object Gate = new();
    private static readonly object ReadGate = new();
    private static OfflineTts? _tts;
    private static bool _tried;

    /// <summary>
    /// The speakers to write into the table before the model is loaded, from the table as shipped:
    /// set by the game (<c>MindVoices.Install</c>) before the first voice. Null: the model as shipped.
    /// </summary>
    /// <remarks>Asked with no table when the shipped one cannot be read: the rows and their bases
    /// then come back with no numbers, and only the bases are used.</remarks>
    internal static Func<float[][]?, IReadOnlyList<DesignedSpeaker>>? Design;

    /// <summary>The designed rows that are not in the loaded table, and the speaker each is read by instead.</summary>
    private static Dictionary<int, int>? _standIns;

    /// <summary>The file and folder the model was loaded from, for a copy read with another noise.</summary>
    private static string? _loadedModel, _loadedDir;

    /// <summary>
    /// The model loaded again for each noise a voice asked for (<see cref="VoiceNoise"/>): the noise is
    /// the model's, not the request's (the VITS reader takes only the speaker and the speed a call), so
    /// each setting is a copy of its own, about 120 MB. Made the first time it is asked for; null where
    /// it would not load, and the model's own read in its place.
    /// </summary>
    private static readonly Dictionary<VoiceNoise, OfflineTts?> _noisy = new();

    /// <summary>How the table was written for this run, for the log and <c>--voice-audit</c>: "copy", "shipped" (no design asked) or why not.</summary>
    public static string TableState { get; private set; } = "not loaded";

    /// <summary>
    /// espeak's data every reading of the process uses: the writable copy where accents can be had
    /// (<see cref="EspeakVoice.Prepare"/>), the shipped folder otherwise. espeak takes its folder once,
    /// from the first model loaded, so every copy of the model is opened with this one.
    /// </summary>
    private static string? _espeak;

    /// <summary>Whether the loaded model sounds its words with the game's voice, so accents are heard.</summary>
    public static bool Accents { get; private set; }

    /// <summary>Whether accents are heard, and why not, for the log and <c>--voice-audit</c>.</summary>
    public static string AccentState { get; private set; } = "not loaded";

    /// <summary>Why the model is not there, once it has been tried and is not; null otherwise.</summary>
    public static string? Problem { get; private set; }

    public static bool Loaded => _tts != null;

    /// <summary>The model's own rate (22.05 kHz for this one).</summary>
    public static int SampleRate => _tts?.SampleRate ?? 22050;

    public static int Speakers => _tts?.NumSpeakers ?? 0;

    /// <summary>Where the model would be, or null when there is no models/ folder at all.</summary>
    public static string? Directory => ModelsDirectory.PathTo(Folder);

    /// <summary>Loads the model if it is not loaded and has not failed. True when it is there.</summary>
    public static bool Ensure()
    {
        lock (Gate)
        {
            if (_tts != null) return true;
            if (_tried) return false;
            _tried = true;
            var dir = Directory;
            string? model = dir == null ? null : Path.Combine(dir, ModelFile);
            if (dir == null || !File.Exists(model) || !File.Exists(Path.Combine(dir, "tokens.txt"))
                || !System.IO.Directory.Exists(Path.Combine(dir, "espeak-ng-data")))
            {
                Problem = $"no voice model (models/{Folder}/{ModelFile}, tokens.txt, espeak-ng-data)";
                Console.WriteLine($"[voice] {Problem}: the minds stay silent.");
                return false;
            }
            var sw = Stopwatch.StartNew();
            string shippedEspeak = Path.Combine(dir, "espeak-ng-data");
            _espeak = Design == null ? shippedEspeak : EspeakVoice.Prepare(shippedEspeak) ?? shippedEspeak;
            string? copy = Design == null ? null : DesignedCopy(model!);
            if (copy != null && Load(copy, dir, sw, last: false)) { Settle(); return true; }
            if (copy != null)
            {
                TableState = "the copy would not load: the minds are read by the speakers theirs were made from";
                Console.WriteLine($"[voice] {TableState}.");
                try { File.Delete(copy); } catch (Exception) { }
                _standIns = StandIns(null);
            }
            _accentsInCopy = false;
            bool loaded = Load(model!, dir, sw, last: true);
            Settle();
            return loaded;
        }
    }

    /// <summary>
    /// The model with the designed speakers written into its table, made or found in the cache; null
    /// when it could not be, the minds then read by their stand-ins (<see cref="_standIns"/>).
    /// </summary>
    private static string? DesignedCopy(string model)
    {
        IReadOnlyList<DesignedSpeaker>? rows = null;
        try
        {
            var sw = Stopwatch.StartNew();
            var at = SpeakerTable.Find(model) ?? throw new InvalidDataException($"no {SpeakerTable.Name} table of floats");
            rows = Design!(SpeakerTable.Read(model, at));
            var voice = AccentVoice(model);
            string copy = SpeakerTable.WriteCopy(model, at, rows, voice);
            _accentsInCopy = voice != null;
            TableState = $"copy: {rows.Count} speakers written ({Path.GetFileName(copy)})";
            Console.WriteLine($"[voice] {rows.Count} minds' own speakers in the table, in {sw.ElapsedMilliseconds} ms: {copy}");
            return copy;
        }
        catch (Exception ex)
        {
            TableState = $"no copy ({ex.GetType().Name}: {ex.Message}): the minds are read by the speakers theirs were made from";
            Console.WriteLine($"[voice] {TableState}.");
            _standIns = StandIns(rows);
            return null;
        }
    }

    /// <summary>Whether the copy being loaded names the game's voice.</summary>
    private static bool _accentsInCopy;

    /// <summary>
    /// The game's voice to name in the copy, over the shipped one; null, with <see cref="AccentState"/>
    /// saying why, where accents cannot be had.
    /// </summary>
    private static (SpeakerTable.VoiceName, string)? AccentVoice(string model)
    {
        if (EspeakVoice.Folder == null) { AccentState = EspeakVoice.State; return null; }
        try
        {
            if (SpeakerTable.FindVoice(model) is not { } named) { AccentState = "off (the model names no espeak voice)"; return null; }
            if (named.Length != EspeakVoice.Name.Length)
            {
                AccentState = $"off (the model's voice '{named.Value}' is not as long as '{EspeakVoice.Name}')";
                return null;
            }
            return (named, EspeakVoice.Name);
        }
        catch (Exception ex)
        {
            AccentState = $"off ({ex.GetType().Name}: {ex.Message})";
            return null;
        }
    }

    /// <summary>Says, once the model is loaded, whether accents are heard.</summary>
    private static void Settle()
    {
        Accents = _tts != null && _accentsInCopy;
        if (Accents) AccentState = "on";
        else if (AccentState is "on" or "not loaded") AccentState = _tts == null ? "off (no model)" : "off (the model loaded is the one shipped)";
        Console.WriteLine($"[voice] accents: {AccentState}.");
    }

    /// <summary>Every designed row and the real speaker read in its place; empty when even that cannot be had.</summary>
    private static Dictionary<int, int> StandIns(IReadOnlyList<DesignedSpeaker>? rows)
    {
        try
        {
            rows ??= Design!(null);
            return rows.ToDictionary(r => r.Row, r => r.Base);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[voice] no stand-ins either ({ex.GetType().Name}: {ex.Message}).");
            return new Dictionary<int, int>();
        }
    }

    /// <summary>The model at <paramref name="model"/> read with <paramref name="noise"/>.</summary>
    private static OfflineTts Open(string model, string dir, VoiceNoise noise)
    {
        var cfg = new OfflineTtsConfig();
        cfg.Model.Vits.Model = model;
        cfg.Model.Vits.Tokens = Path.Combine(dir, "tokens.txt");
        cfg.Model.Vits.DataDir = _espeak ?? Path.Combine(dir, "espeak-ng-data");
        // The noise cannot be changed per sentence through this API (it is the model's, not the
        // request's): a voice that asks for another is read by another copy (_noisy).
        cfg.Model.Vits.NoiseScale = noise.Scale;
        cfg.Model.Vits.NoiseScaleW = noise.Width;
        cfg.Model.Vits.LengthScale = 1f;
        cfg.Model.NumThreads = Config.Voice.Threads;
        cfg.Model.Provider = "cpu";
        cfg.Model.Debug = 0;
        cfg.MaxNumSentences = 1;
        return new OfflineTts(cfg);
    }

    private static bool Load(string model, string dir, Stopwatch sw, bool last)
    {
        try
        {
            _tts = Open(model, dir, VoiceNoise.Piper);
            _loadedModel = model;
            _loadedDir = dir;
            if (Design == null) TableState = "shipped";
            Console.WriteLine($"[voice] model loaded in {sw.ElapsedMilliseconds} ms: {_tts.NumSpeakers} speakers at {_tts.SampleRate} Hz, {Config.Voice.Threads} thread(s).");
            Problem = null;
            return true;
        }
        catch (Exception ex)
        {
            // A DllNotFoundException or a BadImageFormatException from the native runtime: a
            // platform the package has no build for, or a damaged install.
            Problem = $"{ex.GetType().Name}: {ex.Message}";
            Console.WriteLine($"[voice] the voice model would not load ({Problem}){(last ? ": the minds stay silent" : "")}.");
            _tts = null;
            return false;
        }
    }

    /// <summary>
    /// One phrase read by <paramref name="speaker"/> at <paramref name="speed"/> (1 is the model's
    /// own pace), with <paramref name="noise"/> (null: the model's own), sounded with
    /// <paramref name="accent"/> (null: plain; and plain whatever is asked where accents are off), at
    /// <see cref="SampleRate"/>.
    /// Null when the model is not there.
    /// </summary>
    public static float[]? Read(string text, int speaker, float speed, VoiceNoise? noise = null, VoiceAccent? accent = null)
    {
        if (!Ensure()) return null;
        var tts = noise is { } n && n != VoiceNoise.Piper ? Noisy(n) ?? _tts! : _tts!;
        if (_standIns != null && _standIns.TryGetValue(speaker, out int standIn)) speaker = standIn;
        int sid = Math.Clamp(speaker, 0, Math.Max(0, tts.NumSpeakers - 1));
        if (!Accents) return tts.Generate(text, speed, sid).Samples;
        // The voice's file is written for this reading and read by it: nobody else may write it between.
        lock (ReadGate)
        {
            bool shared = EspeakVoice.Enter();
            try
            {
                EspeakVoice.Use(accent);
                return tts.Generate(text, speed, sid).Samples;
            }
            finally { if (shared) EspeakVoice.Exit(); }
        }
    }

    /// <summary>The model read with <paramref name="noise"/>, loaded the first time; null where it would not load.</summary>
    private static OfflineTts? Noisy(VoiceNoise noise)
    {
        lock (Gate)
        {
            if (_noisy.TryGetValue(noise, out var tts)) return tts;
            var sw = Stopwatch.StartNew();
            try
            {
                tts = Open(_loadedModel!, _loadedDir!, noise);
                Console.WriteLine($"[voice] the model read with noise {noise.Scale:0.###}/{noise.Width:0.###} loaded in {sw.ElapsedMilliseconds} ms.");
            }
            catch (Exception ex)
            {
                tts = null;
                Console.WriteLine($"[voice] the model with noise {noise.Scale:0.###}/{noise.Width:0.###} would not load ({ex.GetType().Name}: {ex.Message}): its own is read instead.");
            }
            _noisy[noise] = tts;
            return tts;
        }
    }

    /// <summary>Loads the copies for <paramref name="noises"/> not loaded yet, so a voice that asks for one first does not wait for it.</summary>
    public static void WarmNoises(IEnumerable<VoiceNoise> noises)
    {
        if (!Ensure()) return;
        foreach (var n in noises.Distinct())
            if (n != VoiceNoise.Piper) Noisy(n);
    }

    /// <summary>How many copies of the model are loaded: the model's own and one for each noise asked for.</summary>
    public static int Copies
    {
        get { lock (Gate) return (_tts == null ? 0 : 1) + _noisy.Values.Count(t => t != null); }
    }
}
