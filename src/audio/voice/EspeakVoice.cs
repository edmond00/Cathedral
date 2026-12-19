using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace Cathedral.Audio.Voice;

/// <summary>
/// The espeak voice the model sounds its words with, rewritten before every reading: how a person of a
/// people is given their accent (<see cref="VoiceAccent"/>) with no second copy of the model.
///
/// <para><b>Why a file.</b> Piper does not read letters: espeak turns the text into sounds first, with
/// the voice the model file names (its <c>voice</c> metadata, "en-us" as shipped), and sherpa-onnx
/// takes no other voice for a request. But it asks espeak for that voice by name before every reading,
/// and espeak reads the voice's file each time it is asked. So the copy of the model the game writes
/// (<see cref="SpeakerTable"/>) names a voice of the game's own, <see cref="Name"/>, whose file is
/// rewritten before each reading: a person's accent, or espeak's own American English for a mind and
/// for anybody with none. The plain voice is espeak's <c>en-US</c> file itself, so a mind is read
/// exactly as with the model as shipped (measured: the same reading, sample for sample in length).
/// An accent per copy of the model would have cost 78 MB of disk and 120 MB of memory each.</para>
///
/// <para><b>Where.</b> espeak's data is copied once into the cache beside the model's copy (19 MB),
/// since the shipped folder need not be writable, and every reading of the process uses that copy:
/// espeak takes its folder once, from the first model loaded, so the model's noise copies must agree.</para>
///
/// <para><b>Two games at once</b> share the file: the writing and the reading are held under a lock
/// named across processes (<see cref="Enter"/>), so one never reads with the other's accent.</para>
/// </summary>
internal static class EspeakVoice
{
    /// <summary>
    /// The voice the model's copy names: as long as the name it ships with ("en-us"), since the name is
    /// written over it in place. Not a voice of espeak's own, so espeak finds the game's file by it.
    /// </summary>
    public const string Name = "en-xv";

    /// <summary>Why accents are not heard, once tried; null while they are (or not tried yet).</summary>
    public static string State { get; private set; } = "not tried";

    /// <summary>The writable copy of espeak's data, once made; null otherwise.</summary>
    public static string? Folder { get; private set; }

    private static string? _file;
    private static string? _written;
    private static DateTime _writtenAt;
    private static readonly Dictionary<string, string> _bases = new();
    private static readonly object Gate = new();
    private static Mutex? _shared;
    private static bool _sharedTried;

    /// <summary>
    /// The writable copy of <paramref name="shipped"/> (espeak's data as the model ships it) with the
    /// game's voice in it, made or found in the cache; null, with <see cref="State"/> saying why, where
    /// it cannot be.
    /// </summary>
    public static string? Prepare(string shipped)
    {
        lock (Gate)
        {
            if (Folder != null) return Folder;
            try
            {
                var files = Directory.EnumerateFiles(shipped, "*", SearchOption.AllDirectories)
                    .Select(f => (Rel: Path.GetRelativePath(shipped, f), Len: new FileInfo(f).Length))
                    .OrderBy(f => f.Rel, StringComparer.Ordinal).ToList();
                // FNV-1a over every file's path and length: a new espeak makes a new copy.
                ulong h = 14695981039346656037UL;
                foreach (var (rel, len) in files)
                    foreach (var b in System.Text.Encoding.UTF8.GetBytes(rel.Replace('\\', '/') + ":" + len + ";")) { h ^= b; h *= 1099511628211UL; }
                string cache = SpeakerTable.CacheFolder;
                Directory.CreateDirectory(cache);
                string dir = Path.Combine(cache, $"espeak-{h:x16}");
                if (!File.Exists(Path.Combine(dir, ".whole")))
                {
                    string tmp = dir + $".{Environment.ProcessId}.tmp";
                    if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
                    foreach (var (rel, _) in files)
                    {
                        string to = Path.Combine(tmp, rel);
                        Directory.CreateDirectory(Path.GetDirectoryName(to)!);
                        File.Copy(Path.Combine(shipped, rel), to);
                    }
                    File.WriteAllText(Path.Combine(tmp, ".whole"), "");
                    try { Directory.Move(tmp, dir); }
                    catch (IOException) when (File.Exists(Path.Combine(dir, ".whole")))
                    {
                        // Another instance made the same copy first.
                        try { Directory.Delete(tmp, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                    }
                }
                // Earlier espeaks, and anything a stopped run left half made.
                foreach (var old in Directory.EnumerateDirectories(cache, "espeak-*"))
                    if (!string.Equals(Path.GetFullPath(old), Path.GetFullPath(dir), StringComparison.OrdinalIgnoreCase)
                        && (!old.EndsWith(".tmp", StringComparison.Ordinal) || Directory.GetLastWriteTimeUtc(old) < DateTime.UtcNow.AddHours(-1)))
                        try { Directory.Delete(old, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                // The game's voice must be in the folder before espeak first lists its voices.
                Folder = dir;
                _file = Path.Combine(dir, "lang", "gmw", Name);
                if (!File.Exists(Path.Combine(dir, "lang", VoiceAccent.PlainBase)))
                    throw new FileNotFoundException($"no {VoiceAccent.PlainBase} in espeak's data");
                // Made if it is not there; left as it is if it is (another game may be reading with it):
                // every reading writes what it needs first (Use).
                if (!File.Exists(_file)) Write(Compose(null));
                State = "on";
                return dir;
            }
            catch (Exception ex)
            {
                Folder = null;
                _file = null;
                State = $"off ({ex.GetType().Name}: {ex.Message})";
                return null;
            }
        }
    }

    /// <summary>The voice's file for <paramref name="accent"/>: its base's settings, then its changes. Null is plain.</summary>
    public static string Compose(VoiceAccent? accent)
        => ComposeFrom(Folder ?? throw new InvalidOperationException("no espeak folder"), accent);

    /// <summary><see cref="Compose"/> with the bases read from <paramref name="espeakData"/> (the audit reads the shipped folder).</summary>
    public static string ComposeFrom(string espeakData, VoiceAccent? accent)
    {
        var lines = new List<string> { "name Cathedral voice", $"language {Name} 1" };
        lines.AddRange(BaseLines(espeakData, accent?.Base ?? VoiceAccent.PlainBase));
        if (accent != null) lines.AddRange(accent.Rules.Select(r => "replace " + r));
        return string.Join("\n", lines) + "\n";
    }

    /// <summary>Sounds the next reading with <paramref name="accent"/> (null: plain). Under <see cref="Enter"/>.</summary>
    public static void Use(VoiceAccent? accent)
    {
        lock (Gate)
        {
            if (_file == null) return;
            string text = Compose(accent);
            // Unchanged since this process wrote it, and nobody else has written it since: as it is.
            if (text == _written && File.GetLastWriteTimeUtc(_file) == _writtenAt) return;
            Write(text);
        }
    }

    private static void Write(string text)
    {
        if (Path.GetDirectoryName(_file) is { } d) Directory.CreateDirectory(d);
        File.WriteAllText(_file!, text);
        _written = text;
        _writtenAt = File.GetLastWriteTimeUtc(_file!);
    }

    /// <summary>A base voice's own settings, its name and languages left out: they are the game's voice's.</summary>
    private static IEnumerable<string> BaseLines(string espeakData, string baseVoice)
    {
        string key = espeakData + "|" + baseVoice;
        string? body;
        lock (_bases)
            if (!_bases.TryGetValue(key, out body))
            {
                string path = Path.Combine(espeakData, "lang", baseVoice);
                body = string.Join("\n", File.ReadAllLines(path)
                    .Select(l => l.Trim())
                    .Where(l => l.Length > 0 && l.Split(' ', 2)[0] is not ("name" or "language" or "maintainer" or "status")));
                _bases[key] = body;
            }
        return body.Length == 0 ? Array.Empty<string>() : body.Split('\n');
    }

    /// <summary>Whether <paramref name="baseVoice"/> is a voice of espeak's data (for the audit).</summary>
    public static bool HasBase(string espeakData, string baseVoice) => File.Exists(Path.Combine(espeakData, "lang", baseVoice));

    /// <summary>
    /// Takes the lock every game shares on the voice's file, before it is written and read; false when
    /// the system will give none (the reading then goes on without it).
    /// </summary>
    public static bool Enter()
    {
        if (!_sharedTried)
        {
            _sharedTried = true;
            try { _shared = new Mutex(false, "Cathedral.voice.espeak"); }
            catch (Exception ex) { Console.WriteLine($"[voice] no lock shared with other games ({ex.GetType().Name}): accents read unguarded."); }
        }
        if (_shared == null) return false;
        try { return _shared.WaitOne(TimeSpan.FromSeconds(10)); }
        catch (AbandonedMutexException) { return true; }   // a game that stopped holding it: ours now
    }

    public static void Exit() => _shared?.ReleaseMutex();
}
