using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Cathedral.Audio.Voice;

namespace Cathedral.Game.Narrative;

/// <summary>
/// The voices offline: <c>--voice-audit</c> (every organ a mind names has a voice; every mind's voice
/// listed) and <c>--voice-render</c> (a text read in a mind's voice to a WAV, with its timings). Both
/// headless; the render needs <c>models/voice/</c>.
/// </summary>
public static class VoiceTool
{
    private const string Sample =
        "Under the straw, by the smell of it, and someone has tried to hide it with lime. Leave it; nobody here will thank you for finding it.";

    public static int Audit()
    {
        var minds = ModusMentisRegistry.Instance.GetAllModiMentis();
        var problems = MindVoices.Audit(minds);
        Console.WriteLine($"=== Voice audit: {minds.Count} modi mentis ===");
        foreach (var m in minds.OrderBy(m => m.ModusMentisId))
        {
            var v = MindVoices.For(m);
            Console.WriteLine($"voice {m.ModusMentisId} speaker={v.Speaker} speed={v.Speed:F2} semitones={v.Semitones:+0.00;-0.00} " +
                              $"organs={string.Join("+", m.Organs)} colours={string.Join(",", v.Colours.Select(c => c.Kind))} " +
                              $"echo={v.EchoMs:F0}/{v.EchoMsRight:F0}ms skull={v.SkullSize:F2} whisper={v.WhisperMix:F2} breath={v.Breath:F2} swell={v.Swell:F2} ghost={v.Ghost:F2}");
        }
        var speakers = minds.Select(m => MindVoices.For(m).Speaker).Distinct().Count();
        Console.WriteLine($"speakers used: {speakers} for {minds.Count} minds");
        foreach (var p in problems) Console.WriteLine($"FAIL {p}");
        Console.WriteLine(problems.Count == 0 ? "PASS voice audit" : $"FAILED voice audit: {problems.Count} problem(s)");
        return problems.Count == 0 ? 0 : 1;
    }

    public static int Render(string[] args)
    {
        string outPath = args[1];
        string mindId = Arg(args, "--voice-mind") ?? "observation";
        string text = Arg(args, "--voice-text") ?? Sample;
        if (!VoiceModel.Ensure())
        {
            Console.Error.WriteLine($"[voice] {VoiceModel.Problem}");
            return 2;
        }
        var registry = ModusMentisRegistry.Instance;
        var minds = mindId == "all"
            ? registry.GetAllModiMentis().OrderBy(m => m.ModusMentisId).ToList()
            : new[] { registry.GetModusMentis(mindId) }.Where(m => m != null).Select(m => m!).ToList();
        if (minds.Count == 0)
        {
            Console.Error.WriteLine($"[voice] no modus mentis '{mindId}'");
            return 2;
        }
        if (mindId == "all") Directory.CreateDirectory(outPath);
        foreach (var m in minds)
        {
            var profile = MindVoices.For(m);
            var sw = Stopwatch.StartNew();
            var clip = Voices.Render(text, profile);
            long ms = sw.ElapsedMilliseconds;
            if (clip == null) { Console.Error.WriteLine($"[voice] {m.ModusMentisId}: nothing read"); return 1; }
            string path = mindId == "all" ? Path.Combine(outPath, m.ModusMentisId + ".wav") : outPath;
            WriteWav(path, clip);
            Console.WriteLine($"voice-render {m.ModusMentisId} speaker={profile.Speaker} speech={clip.SpeechEnd:F2}s clip={clip.Seconds:F2}s " +
                              $"made_in={ms}ms ratio={ms / 1000.0 / Math.Max(0.01, clip.SpeechEnd):F3} out={path}");
            foreach (var s in clip.Spans)
                Console.WriteLine($"  span {s.T0:F2}-{s.T1:F2}s chars {s.C0}-{s.C1} \"{text[s.C0..s.C1]}\"");
        }
        return 0;
    }

    private static string? Arg(string[] args, string name)
    {
        int i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    private static void WriteWav(string path, VoiceClip clip)
    {
        int n = clip.Frames, rate = VoiceDsp.Rate;
        using var w = new BinaryWriter(File.Create(path));
        w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 4);
        w.Write(Encoding.ASCII.GetBytes("WAVE")); w.Write(Encoding.ASCII.GetBytes("fmt "));
        w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(rate); w.Write(rate * 4); w.Write((short)4); w.Write((short)16);
        w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n * 4);
        for (int i = 0; i < n; i++)
        {
            w.Write((short)Math.Clamp(clip.Left[i] * 32767f, -32768f, 32767f));
            w.Write((short)Math.Clamp(clip.Right[i] * 32767f, -32768f, 32767f));
        }
    }
}
