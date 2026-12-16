using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Cathedral.Audio.Voice;

namespace Cathedral.Game.Narrative;

/// <summary>
/// The voices offline: <c>--voice-audit</c> (every organ a mind names has a voice, every mind has a
/// row of the table, and the rows written are sound; every mind's voice listed) and
/// <c>--voice-render</c> (a text read in a mind's voice to a WAV, a clause at a time as play says it,
/// with its timings). Both headless; the render needs <c>models/voice/</c>, and so does the audit's
/// check of the rows (it says when it is skipped).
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
        foreach (var m in minds.OrderBy(m => m.ModusMentisId, StringComparer.Ordinal))
        {
            var v = MindVoices.For(m);
            var d = MindVoiceDesign.Of(m);
            var dl = v.Delivery!;
            Console.WriteLine($"voice {m.ModusMentisId} row={v.Speaker} base={d.Base} strange={d.Strange:F2} " +
                              $"target={string.Join(",", d.Target.Select(t => t.ToString("+0.00;-0.00")))} " +
                              $"speed={v.Speed:F2} semitones={v.Semitones:+0.00;-0.00} " +
                              $"mood={d.Mood.ToString().ToLowerInvariant()}{(d.Mood == VoiceMood.None ? "" : $":{d.Strength:F2}")} " +
                              $"noise={(v.Noise is { } n ? $"{n.Scale:0.##}/{n.Width:0.##}" : "own")} broken={d.Broken} rare={d.Rare.ToString().ToLowerInvariant()} inward={d.Inward:F2} " +
                              $"pace={dl.Pace:F2} pause={dl.Pause:F2} drift={dl.Drift:+0.000;-0.000} final={dl.Final:+0.0;-0.0} " +
                              $"organs={string.Join("+", m.Organs)} colours={string.Join(",", v.Colours.Select(c => c.Kind))} " +
                              $"echo={v.EchoMs:F0}/{v.EchoMsRight:F0}ms skull={v.SkullSize:F2} whisper={v.WhisperMix:F2} breath={v.Breath:F2} swell={v.Swell:F2} ghost={v.Ghost:F2}");
        }
        var speakers = minds.Select(m => MindVoices.For(m).Speaker).Distinct().Count();
        Console.WriteLine($"speakers used: {speakers} for {minds.Count} minds ({MindVoiceDesign.FreeRows.Count} rows free for them)");
        var moods = minds.GroupBy(m => MindVoiceDesign.Of(m).Mood).OrderByDescending(g => g.Count())
            .Select(g => $"{g.Key.ToString().ToLowerInvariant()} {g.Count()}");
        Console.WriteLine($"moods: {string.Join(", ", moods)}");
        var designs = minds.Select(MindVoiceDesign.Of).ToList();
        Console.WriteLine($"noises: {MindVoices.Noises().Count()} beside the model's own (a copy of the model each); " +
                          $"broken: {string.Join(", ", designs.Where(d => d.Broken > 0).Select(d => $"{d.Id}:{d.Broken}"))}; " +
                          $"rare: {string.Join(", ", designs.Where(d => d.Rare != RareVoice.None).Select(d => $"{d.Id}:{d.Rare.ToString().ToLowerInvariant()}"))}; " +
                          $"inward: mean {designs.Average(d => d.Inward):F2}, {designs.Count(d => d.Inward > 1.05f)} over 1.05, most {designs.Max(d => d.Inward):F2}");
        foreach (var m in minds)
            if (MindVoices.For(m).Colours.Any(c => c.Kind is Colour.Stutter or Colour.Dropout) && MindVoiceDesign.Of(m).Broken == 0)
                problems.Add($"{m.ModusMentisId}: catches on its words (a stutter or holes) and is not a broken mind");
        // The rare voices are their minds' alone: a reversed stretch, a held pitch or a worn tape on
        // any other mind is one of them leaking; and the two read by more speakers need them.
        var rowOf = minds.GroupBy(m => MindVoices.For(m).Speaker).ToDictionary(g => g.Key, g => g.First());
        foreach (var m in minds)
        {
            var v = MindVoices.For(m);
            var d = MindVoiceDesign.Of(m);
            var wants = d.Rare switch
            {
                RareVoice.Backwards => Colour.Reverse,
                RareVoice.Chant => Colour.Chant,
                RareVoice.WornTape => Colour.Wear,
                _ => (Colour?)null,
            };
            foreach (var k in new[] { Colour.Reverse, Colour.Chant, Colour.Wear })
            {
                bool has = v.Colours.Any(c => c.Kind == k);
                if (has && k != wants) problems.Add($"{m.ModusMentisId}: has the {k} colour and is not that rare voice");
                if (!has && k == wants) problems.Add($"{m.ModusMentisId}: is the {d.Rare} rare voice and lacks its {k} colour");
            }
            if (d.Rare == RareVoice.Chant && v.Colours.Count > 0 && v.Colours[0].Kind != Colour.Chant)
                problems.Add($"{m.ModusMentisId}: chants, and the chant is not its first colour (it would hold the layers' pitch too)");
            if (d.Rare == RareVoice.ManyVoices && (v.Voices is not { Count: >= 2 } || v.Voices.Select(x => x.Speaker).Distinct().Count() < v.Voices.Count))
                problems.Add($"{m.ModusMentisId}: has many voices and fewer than two speakers, or one twice");
            if (d.Rare != RareVoice.ManyVoices && v.Voices is { Count: > 0 })
                problems.Add($"{m.ModusMentisId}: is read by many speakers and is not that rare voice");
            if (d.Rare == RareVoice.Possession)
            {
                if (v.Possessor < 0 || v.PossessorMix <= 0) problems.Add($"{m.ModusMentisId}: is possessed and has no possessor");
                else if (!rowOf.TryGetValue(v.Possessor, out var p)) problems.Add($"{m.ModusMentisId}: its possessor reads with row {v.Possessor}, no mind's");
                else if (MindVoiceDesign.Of(p) is { } pd && (pd.Rare != RareVoice.None || pd.Broken > 0))
                    problems.Add($"{m.ModusMentisId}: is possessed by {p.ModusMentisId}, itself a rare or broken voice");
            }
            else if (v.Possessor >= 0) problems.Add($"{m.ModusMentisId}: has a possessor and is not that rare voice");
        }
        // A later version of a mind, which the registry does not hold (the childhood reminescence once the
        // childhood is over), is heard as the mind it is a version of (ModusMentis.Likeness): the very
        // voice, not one of its own with no row.
        foreach (var version in new ModusMentis[] { new ModiMentis.ChildhoodMemoryModusMentis("") })
        {
            var face = version.Likeness;
            if (ReferenceEquals(face, version) || !ReferenceEquals(MindVoices.For(version), MindVoices.For(face))
                || !ReferenceEquals(MindVoiceDesign.Of(version), MindVoiceDesign.Of(face)))
                problems.Add($"{version.ModusMentisId}: a version of {face.ModusMentisId}, and not heard in its voice");
            else
                Console.WriteLine($"voice {version.ModusMentisId} as {face.ModusMentisId} row={MindVoices.For(version).Speaker} rare={MindVoiceDesign.Of(version).Rare.ToString().ToLowerInvariant()}");
        }
        problems.AddRange(AuditRows());
        foreach (var p in problems) Console.WriteLine($"FAIL {p}");
        Console.WriteLine(problems.Count == 0 ? "PASS voice audit" : $"FAILED voice audit: {problems.Count} problem(s)");
        return problems.Count == 0 ? 0 : 1;
    }

    /// <summary>
    /// The rows the minds' own speakers would be written as, made from the model's table: every number
    /// finite, every row away from its base and from every other mind's. Skipped (and said) without the model.
    /// </summary>
    private static List<string> AuditRows()
    {
        var problems = new List<string>();
        string? model = VoiceModel.Directory is { } dir ? Path.Combine(dir, VoiceModel.ModelFile) : null;
        if (model == null || !File.Exists(model))
        {
            Console.WriteLine("rows: not checked (no models/voice/)");
            return problems;
        }
        var at = SpeakerTable.Find(model);
        if (at is not { } place)
        {
            problems.Add($"the voice model has no {SpeakerTable.Name} table of floats");
            return problems;
        }
        var table = SpeakerTable.Read(model, place);
        var rows = MindVoiceDesign.Speakers(table);
        var fromBase = new List<double>();
        foreach (var r in rows)
        {
            if (r.Embedding.Any(v => !float.IsFinite(v))) problems.Add($"row {r.Row}: a number that is not finite");
            if (MindVoices.Pool.Any(p => p.Sid == r.Row)) problems.Add($"row {r.Row}: a speaker of the pool would be overwritten");
            fromBase.Add(Math.Sqrt(r.Embedding.Zip(table[r.Base], (a, b) => (double)(a - b) * (a - b)).Sum()));
        }
        foreach (var g in rows.GroupBy(r => r.Row).Where(g => g.Count() > 1)) problems.Add($"row {g.Key}: written {g.Count()} times");
        // The nearest two minds: one step of its own apart is the least two voices of one base can be.
        double nearest = double.MaxValue;
        for (int i = 0; i < rows.Count; i++)
            for (int j = i + 1; j < rows.Count; j++)
            {
                double d = 0;
                var a = rows[i].Embedding; var b = rows[j].Embedding;
                for (int k = 0; k < a.Length; k++) d += (a[k] - b[k]) * (a[k] - b[k]);
                nearest = Math.Min(nearest, Math.Sqrt(d));
            }
        if (rows.Count > 1 && nearest < 1.0) problems.Add($"two minds' speakers are {nearest:F2} apart: as good as one voice");
        Console.WriteLine($"rows: {rows.Count} written at {place.Offset} of {place.Rows}x{place.Width}; from the base {fromBase.Min():F2}-{fromBase.Max():F2} " +
                          $"(mean {fromBase.Average():F2}); nearest two minds {nearest:F2} apart");
        return problems;
    }

    public static int Render(string[] args)
    {
        string outPath = args[1];
        string mindId = Arg(args, "--voice-mind") ?? "observation";
        string text = Arg(args, "--voice-text") ?? Sample;
        MindVoices.Install();
        if (!VoiceModel.Ensure())
        {
            Console.Error.WriteLine($"[voice] {VoiceModel.Problem}");
            return 2;
        }
        var registry = ModusMentisRegistry.Instance;
        // "all", one id, or several joined by commas: more than one is written into the folder named.
        var minds = mindId == "all"
            ? registry.GetAllModiMentis().OrderBy(m => m.ModusMentisId).ToList()
            : mindId.Split(',').Select(i => registry.GetModusMentis(i.Trim())).Where(m => m != null).Select(m => m!).ToList();
        bool many = mindId == "all" || mindId.Contains(',');
        if (minds.Count == 0)
        {
            Console.Error.WriteLine($"[voice] no modus mentis '{mindId}'");
            return 2;
        }
        if (many) Directory.CreateDirectory(outPath);
        foreach (var m in minds)
        {
            var profile = MindVoices.For(m);
            var sw = Stopwatch.StartNew();
            var clip = Said(text, profile);
            long ms = sw.ElapsedMilliseconds;
            if (clip == null) { Console.Error.WriteLine($"[voice] {m.ModusMentisId}: nothing read"); return 1; }
            string path = many ? Path.Combine(outPath, m.ModusMentisId + ".wav") : outPath;
            WriteWav(path, clip);
            var d = MindVoiceDesign.Of(m);
            Console.WriteLine($"voice-render {m.ModusMentisId} speaker={profile.Speaker} base={d.Base} mood={d.Mood.ToString().ToLowerInvariant()} " +
                              $"speech={clip.SpeechEnd:F2}s clip={clip.Seconds:F2}s " +
                              $"made_in={ms}ms ratio={ms / 1000.0 / Math.Max(0.01, clip.SpeechEnd):F3} out={path}");
            foreach (var s in clip.Spans)
                Console.WriteLine($"  span {s.T0:F2}-{s.T1:F2}s chars {s.C0}-{s.C1} \"{text[s.C0..s.C1]}\"");
        }
        Console.WriteLine($"table: {Voices.SpeakerTableState}");
        return 0;
    }

    /// <summary>
    /// <paramref name="text"/> said as play says it: cut into clauses (<see cref="NarrationClauses"/>),
    /// each read as the clause it is, and each begun once the one before is through
    /// (<see cref="VoiceLine.Through"/>: its last word said and the pause after it waited out, less the
    /// next clause's swell), the echoes of one ringing under the next.
    /// </summary>
    private static VoiceClip? Said(string text, VoiceProfile profile)
    {
        var parts = new List<(double At, int C0, VoiceClip Clip)>();
        double at = 0;
        foreach (var (start, clause) in NarrationClauses.Split(text))
        {
            string said = clause.Trim();
            if (!said.Any(char.IsLetterOrDigit)) continue;
            int c0 = start;
            while (c0 < text.Length && char.IsWhiteSpace(text[c0])) c0++;
            var clip = Voices.Render(said, profile, parts.Count);
            if (clip == null) return null;
            parts.Add((at, c0, clip));
            double pause = VoiceLine.PauseAfterText(said) * (profile.Delivery?.Pause ?? 1) / Cathedral.Config.Voice.Tempo;
            at += Math.Min(clip.Seconds, clip.SpeechEnd + Math.Max(0, pause - clip.Lead));
        }
        if (parts.Count == 0) return null;
        int frames = parts.Max(p => (int)Math.Round(p.At * VoiceDsp.Rate) + p.Clip.Frames);
        var left = new float[frames];
        var right = new float[frames];
        var spans = new List<VoiceClip.Span>();
        foreach (var (start, c0, clip) in parts)
        {
            int o = (int)Math.Round(start * VoiceDsp.Rate);
            for (int i = 0; i < clip.Frames; i++) { left[o + i] += clip.Left[i]; right[o + i] += clip.Right[i]; }
            foreach (var s in clip.Spans) spans.Add(new VoiceClip.Span(c0 + s.C0, c0 + s.C1, start + s.T0, start + s.T1));
        }
        var last = parts[^1];
        return new VoiceClip(left, right, spans, last.At + last.Clip.SpeechEnd, text, parts[0].Clip.Lead);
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
