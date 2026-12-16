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
/// sentence at a time by the voice worker alone (<see cref="Voices"/>), so it needs no lock of its
/// own beyond the one guarding the load.
///
/// <para>Optional, like the music's SoundFont: a build without <c>models/voice/</c>, or a machine
/// the native runtime will not load on, plays every text as before, silently, and says so once in
/// the log.</para>
///
/// <para>The game writes a speaker of its own for every mind into the model's table of speakers
/// (<see cref="Design"/>, <see cref="SpeakerTable"/>), and the model loaded is a copy carrying them.
/// Where that copy cannot be made or will not load, the model is loaded as shipped and each mind is
/// read by the real speaker its own was made from (<see cref="DesignedSpeaker.Base"/>).</para>
/// </summary>
internal static class VoiceModel
{
    /// <summary>The files, as the sherpa-onnx bundle names them: see models/README.md, "voice".</summary>
    public const string Folder = "voice";
    public const string ModelFile = "en_US-libritts_r-medium.onnx";

    private static readonly object Gate = new();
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

    /// <summary>How the table was written for this run, for the log and <c>--voice-audit</c>: "copy", "shipped" (no design asked) or why not.</summary>
    public static string TableState { get; private set; } = "not loaded";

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
            string? copy = Design == null ? null : DesignedCopy(model!);
            if (copy != null && Load(copy, dir, sw, last: false)) return true;
            if (copy != null)
            {
                TableState = "the copy would not load: the minds are read by the speakers theirs were made from";
                Console.WriteLine($"[voice] {TableState}.");
                try { File.Delete(copy); } catch (Exception) { }
                _standIns = StandIns(null);
            }
            return Load(model!, dir, sw, last: true);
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
            string copy = SpeakerTable.WriteCopy(model, at, rows);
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

    private static bool Load(string model, string dir, Stopwatch sw, bool last)
    {
        try
        {
            var cfg = new OfflineTtsConfig();
            cfg.Model.Vits.Model = model;
            cfg.Model.Vits.Tokens = Path.Combine(dir, "tokens.txt");
            cfg.Model.Vits.DataDir = Path.Combine(dir, "espeak-ng-data");
            // Piper's own defaults. The noise cannot be changed per sentence through this API
            // (it is the model's, not the request's), so the minds differ by speaker, pace, pitch
            // and colour instead.
            cfg.Model.Vits.NoiseScale = 0.667f;
            cfg.Model.Vits.NoiseScaleW = 0.8f;
            cfg.Model.Vits.LengthScale = 1f;
            cfg.Model.NumThreads = Config.Voice.Threads;
            cfg.Model.Provider = "cpu";
            cfg.Model.Debug = 0;
            cfg.MaxNumSentences = 1;
            _tts = new OfflineTts(cfg);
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
    /// own pace), at <see cref="SampleRate"/>. Null when the model is not there.
    /// </summary>
    public static float[]? Read(string text, int speaker, float speed)
    {
        if (!Ensure()) return null;
        var tts = _tts!;
        if (_standIns != null && _standIns.TryGetValue(speaker, out int standIn)) speaker = standIn;
        int sid = Math.Clamp(speaker, 0, Math.Max(0, tts.NumSpeakers - 1));
        var audio = tts.Generate(text, speed, sid);
        return audio.Samples;
    }
}
