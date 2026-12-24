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
/// row of the table, and the rows written are sound; every mind's voice listed; the people's pool,
/// rows and moods, the peoples' accents), <c>--voice-render</c> (a text read in a mind's voice to a WAV,
/// a clause at a time as play says it, with its timings) and <c>--voice-render-npc</c> (people's lines
/// in their voices, or in each accent of a world). Both headless; the render needs <c>models/voice/</c>,
/// and so does the audit's check of the rows and of espeak's voices (it says when it is skipped).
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
                              $"noise={(v.Noise is { } n ? $"{n.Scale:0.##}/{n.Width:0.##}" : "own")} broken={d.Broken} rare={d.Rare.ToString().ToLowerInvariant()} inward={d.Inward:F2} body={d.Body} " +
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
        Console.WriteLine(FormattableString.Invariant(
            $"body: head {designs.Min(d => d.Body.Formant):F2} to {designs.Max(d => d.Body.Formant):F2}, {designs.Count(d => d.Body.Formant < 0.97f)} bigger than 0.97, {designs.Count(d => d.Body.Formant > 1.03f)} smaller than 1.03; ") +
            $"growl {designs.Count(d => d.Body.Growl > 0)}, octave {designs.Count(d => d.Body.Octave > 0)}, vibrato {designs.Count(d => d.Body.VibratoHz > 0)}");
        // The body's bounds: a head no bigger than its floor (a broken mind's nearer), no octave on a
        // broken or rare mind, a growl only where the strain is, and every part of it in the colours.
        foreach (var d in designs)
        {
            var b = d.Body;
            float floor = d.Broken > 0 ? MindVoiceDesign.MinFormantBroken : MindVoiceDesign.MinFormant;
            if (b.Formant < floor - 1e-4f || b.Formant > MindVoiceDesign.MaxFormant + 1e-4f || !float.IsFinite(b.Formant))
                problems.Add($"{d.Id}: a head of {b.Formant:F3}, outside {floor} to {MindVoiceDesign.MaxFormant}");
            if (b.Octave > 0 && (d.Broken > 0 || d.Rare != RareVoice.None))
                problems.Add($"{d.Id}: an octave over the voice of a broken or rare mind");
            if (b.Growl > MindVoiceDesign.MaxGrowl + 1e-4f) problems.Add($"{d.Id}: a growl of {b.Growl:F2}, over {MindVoiceDesign.MaxGrowl}");
        }
        foreach (var m in minds)
        {
            var v = MindVoices.For(m);
            var b = MindVoiceDesign.Of(m).Body;
            int fi = v.Colours.ToList().FindIndex(c => c.Kind == Colour.Formant);
            bool wantsHead = MathF.Abs(b.Formant - 1) >= 0.005f;
            if (wantsHead != (fi >= 0)) problems.Add($"{m.ModusMentisId}: its head ({b.Formant:F3}) and its colours disagree");
            if (fi > 0 && v.Colours[0].Kind != Colour.Chant)
                problems.Add($"{m.ModusMentisId}: the formant shift is not its first colour (only a chant goes before it)");
            if ((b.Growl > 0) != v.Colours.Any(c => c.Kind == Colour.Growl))
                problems.Add($"{m.ModusMentisId}: its growl and its colours disagree");
        }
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
        problems.AddRange(AuditPeople());
        problems.AddRange(AuditAccents(minds));
        problems.AddRange(AuditRows());
        foreach (var p in problems) Console.WriteLine($"FAIL {p}");
        Console.WriteLine(problems.Count == 0 ? "PASS voice audit" : $"FAILED voice audit: {problems.Count} problem(s)");
        return problems.Count == 0 ? 0 : 1;
    }

    /// <summary>Every archetype a person can be spoken with, one of each kind.</summary>
    private static List<Cathedral.Game.Npc.NamedNpcArchetype> SpeakingArchetypes()
        => typeof(Cathedral.Game.Npc.NamedNpcArchetype).Assembly.GetTypes()
            .Where(t => !t.IsAbstract && typeof(Cathedral.Game.Npc.NamedNpcArchetype).IsAssignableFrom(t) && t.GetConstructor(Type.EmptyTypes) != null)
            .Select(t => (Cathedral.Game.Npc.NamedNpcArchetype)Activator.CreateInstance(t)!)
            .Where(a => a.CanSpeak).OrderBy(a => a.ArchetypeId, StringComparer.Ordinal).ToList();

    /// <summary>
    /// The people's voices: twenty of every archetype one speaks with, their moods counted (a census,
    /// to read), and every twenty given voices as one place would give them, none of a place sharing
    /// a speaker while the pool of their sex lasts.
    /// </summary>
    private static List<string> AuditPeople()
    {
        var problems = new List<string>();
        var archetypes = SpeakingArchetypes();
        var moods = new Dictionary<VoiceMood, int>();
        var lines = new List<string>();
        const int Each = 20;
        var places = Enumerable.Range(0, Each).Select(_ => new List<Cathedral.Game.Npc.NpcEntity>()).ToList();
        foreach (var a in archetypes)
        {
            var mine = new Dictionary<VoiceMood, int>();
            for (int k = 0; k < Each; k++)
            {
                var npc = a.Spawn(Cathedral.GameRng.ForWorld(k, "npc-voice-census"));
                var (m, _, _) = NpcVoices.MoodOf(npc);
                moods[m] = moods.GetValueOrDefault(m) + 1;
                mine[m] = mine.GetValueOrDefault(m) + 1;
                places[k].Add(npc);
            }
            lines.Add($"npc-voice {a.ArchetypeId}: " + string.Join(" ", mine.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key)
                .Select(kv => $"{kv.Key.ToString().ToLowerInvariant()}{kv.Value}")));
        }
        foreach (var l in lines) Console.WriteLine(l);
        int total = moods.Values.Sum();
        Console.WriteLine($"npc-voices: {archetypes.Count} archetypes, {total} people; moods " +
                          string.Join(", ", moods.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).Select(kv => $"{kv.Key.ToString().ToLowerInvariant()} {kv.Value}")) +
                          $"; pool {NpcVoices.Pool.Count(p => p.Male)} men, {NpcVoices.Pool.Count(p => !p.Male)} women, {NpcVoices.CopyCount} copied, " +
                          $"rows free {MindVoiceDesign.FreeRows.Count - ModusMentisRegistry.Instance.GetAllModiMentis().Count - NpcVoices.CopyCount}");
        // One place each: every archetype once, as a crowded village might hold them.
        foreach (var place in places)
        {
            NpcVoices.Forget();
            NpcVoices.Assign(place);
            foreach (var sex in place.GroupBy(n => NpcVoices.Pool.First(p => p.Sid == NpcVoices.DesignFor(n).Speaker).Male))
            {
                var shared = sex.GroupBy(n => NpcVoices.DesignFor(n).Speaker).Where(g => g.Count() > 1).ToList();
                int pool = NpcVoices.Pool.Count(p => p.Male == sex.Key);
                if (shared.Count > 0 && sex.Count() <= pool)
                    problems.Add($"two people of one place read with one speaker ({string.Join(", ", shared.Select(g => $"{g.Key}: {string.Join("+", g.Select(n => n.Archetype.ArchetypeId))}"))})");
            }
            foreach (var n in place)
            {
                var v = NpcVoices.For(n);
                if (v.Space == null) problems.Add($"{n.PersistentId}: a person heard inside the head");
                if (v.Speaker != NpcVoices.RowOf(NpcVoices.DesignFor(n).Speaker)) problems.Add($"{n.PersistentId}: read by row {v.Speaker}, not its speaker's");
            }
        }
        NpcVoices.Forget();
        return problems.Distinct().ToList();
    }

    /// <summary>
    /// The peoples' accents: drawn for two hundred worlds and held to their rules
    /// (<see cref="PeopleAccents.Audit"/>), counted (a census, to read), three worlds listed; no mind
    /// with one; and the plain voice the game writes for a mind exactly espeak's American English.
    /// </summary>
    private static List<string> AuditAccents(IReadOnlyCollection<ModusMentis> minds)
    {
        string? dir = VoiceModel.Directory;
        string? espeak = dir != null && System.IO.Directory.Exists(Path.Combine(dir, "espeak-ng-data")) ? Path.Combine(dir, "espeak-ng-data") : null;
        var seeds = Enumerable.Range(0, 200).Concat(new[] { 42, 7, 1234 }).Distinct().ToList();
        var problems = PeopleAccents.Audit(seeds, espeak);
        foreach (var m in minds)
            if (MindVoices.For(m).Accent != null) problems.Add($"{m.ModusMentisId}: a mind with an accent");
        var all = seeds.SelectMany(s => PeopleAccents.Of(Peoples.Of(s), s)).ToList();
        var changes = all.SelectMany(a => a.Id.Split(':')[1].Split(',')).GroupBy(k => k).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal);
        Console.WriteLine($"accents: {all.Count} peoples of {seeds.Count} worlds; bases " +
                          string.Join(", ", PeopleAccents.Bases.Select(b => $"{b.Key} {all.Count(a => a.Base == b.File)}")) +
                          $"; cost mean {all.Average(PeopleAccents.CostOf):F3}, most {all.Max(PeopleAccents.CostOf):F3} of {PeopleAccents.Budget}" +
                          "; changes " + string.Join(", ", all.GroupBy(a => a.Id.Split(':')[1].Split(',').Length).OrderBy(g => g.Key).Select(g => $"{g.Key}:{g.Count()}")) +
                          "; " + string.Join(", ", changes.Select(g => $"{g.Key} {g.Count()}")));
        foreach (int seed in new[] { 42, 7, 1234 })
        {
            var peoples = Peoples.Of(seed);
            var accents = PeopleAccents.Of(peoples, seed);
            Console.WriteLine($"accents of world {seed}: " + string.Join("  ", peoples.Select((p, i) => $"{p.Name}={accents[i].Id}")));
        }
        if (espeak == null) Console.WriteLine("accents: espeak's voices not checked (no models/voice/)");
        else
        {
            // What a mind is read with must be espeak's own American English, setting for setting.
            var own = File.ReadAllLines(Path.Combine(espeak, "lang", VoiceAccent.PlainBase)).Select(l => l.Trim())
                .Where(l => l.Length > 0 && l.Split(' ', 2)[0] is not ("name" or "language" or "maintainer" or "status")).ToList();
            var ours = EspeakVoice.ComposeFrom(espeak, null).Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0)
                .Where(l => l.Split(' ', 2)[0] is not ("name" or "language")).ToList();
            if (!own.SequenceEqual(ours)) problems.Add("the voice a mind is read with is not espeak's own American English");
        }
        return problems;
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
        // The people's speakers copied as the model ships them, into rows no mind writes.
        var copies = NpcVoices.Speakers(table);
        foreach (var c in copies)
        {
            if (!c.Embedding.SequenceEqual(table[c.Base])) problems.Add($"row {c.Row}: the copy of speaker {c.Base} differs from it");
            if (rows.Any(r => r.Row == c.Row)) problems.Add($"row {c.Row}: written for a mind and for speaker {c.Base} of the people");
        }
        Console.WriteLine($"rows: {rows.Count} written at {place.Offset} of {place.Rows}x{place.Width}; from the base {fromBase.Min():F2}-{fromBase.Max():F2} " +
                          $"(mean {fromBase.Average():F2}); nearest two minds {nearest:F2} apart; {copies.Count} of the people's speakers copied");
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
    /// <c>--voice-render-npc &lt;dir&gt; &lt;sample.tsv&gt; [--voice-dry] [--voice-people &lt;world&gt; | --voice-accents &lt;ids&gt;]</c>:
    /// people's lines read in their voices. Each line of the sample is a key, an archetype (its id or its
    /// class), m/f/-, traits wanted (comma-separated, or -), the least and the most age, and the line
    /// said: the first person of that archetype to fit (of a few thousand spawned) says it, as a stranger
    /// (and dry, beside it, with <c>--voice-dry</c>). A key seen before (<c>smith#2</c> after
    /// <c>smith</c>) is the same person again. The people of the sample are given voices as one place:
    /// none shares a speaker. Spawned with no world, they have no people and no accent; with
    /// <c>--voice-people</c>, every line is said once in the accent of each people of that world
    /// (<c>&lt;key&gt;_p&lt;index&gt;.wav</c>), the rest of the voice the person's own; with
    /// <c>--voice-accents</c>, in each accent named (<c>"plain;us:;rp:h=0"</c>, see
    /// <see cref="PeopleAccents.Parse"/>), to weigh what a base or a change costs.
    /// </summary>
    public static int RenderNpcs(string[] args)
    {
        string dir = args[1];
        bool dry = args.Contains("--voice-dry");
        int? world = Arg(args, "--voice-people") is { } w ? int.Parse(w, System.Globalization.CultureInfo.InvariantCulture) : null;
        // Accents named outright (ids joined by ';', "plain" for none): to weigh a base or a change alone.
        var named = new List<(string Tag, VoiceAccent? Accent)>();
        if (Arg(args, "--voice-accents") is { } ids)
            foreach (var id in ids.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                if (id == "plain") { named.Add(("plain", null)); continue; }
                var a = PeopleAccents.Parse(id);
                if (a == null) { Console.Error.WriteLine($"[voice] no accent '{id}'"); return 2; }
                named.Add(("a" + new string(id.Select(ch => char.IsLetterOrDigit(ch) ? ch : '-').ToArray()), a));
            }
        var lines = File.ReadAllLines(args[2]).Where(l => l.Trim().Length > 0 && !l.StartsWith('#')).ToList();
        MindVoices.Install();
        if (!VoiceModel.Ensure()) { Console.Error.WriteLine($"[voice] {VoiceModel.Problem}"); return 2; }
        Directory.CreateDirectory(dir);
        var archetypes = typeof(Cathedral.Game.Npc.NamedNpcArchetype).Assembly.GetTypes()
            .Where(t => !t.IsAbstract && typeof(Cathedral.Game.Npc.NamedNpcArchetype).IsAssignableFrom(t) && t.GetConstructor(Type.EmptyTypes) != null)
            .Select(t => (Type: t, Archetype: (Cathedral.Game.Npc.NamedNpcArchetype)Activator.CreateInstance(t)!)).ToList();
        var people = new Dictionary<string, Cathedral.Game.Npc.NpcEntity>();
        var said = new List<(string Key, Cathedral.Game.Npc.NpcEntity Npc, string Text)>();
        foreach (var l in lines)
        {
            var f = l.Split('\t');
            if (f.Length < 7) { Console.Error.WriteLine($"[voice] a sample line of {f.Length} fields, not 7: {l}"); return 2; }
            string key = f[0], who = key.Split('#')[0], sex = f[2], text = f[6];
            var want = f[3] == "-" ? Array.Empty<string>() : f[3].Split(',');
            double lo = double.Parse(f[4], System.Globalization.CultureInfo.InvariantCulture), hi = double.Parse(f[5], System.Globalization.CultureInfo.InvariantCulture);
            if (!people.TryGetValue(who, out var best))
            {
                var arch = archetypes.FirstOrDefault(a => a.Archetype.ArchetypeId == f[1] || a.Type.Name == f[1]).Archetype;
                if (arch == null) { Console.Error.WriteLine($"[voice] no archetype '{f[1]}'"); return 2; }
                int score = -1, most = 2 + Math.Min(2, Math.Max(1, want.Length));
                for (int k = 0; k < 3000 && score < most; k++)
                {
                    var npc = arch.Spawn(Cathedral.GameRng.ForWorld(k, "npc-voice." + who));
                    double age = npc.Combatant.GetAgeDays() / LifetimeStat.DaysPerYear;
                    int sc = (sex == "-" || (sex == "m") == (npc.Combatant.BiologicalSexMale ?? true) ? 1 : 0)
                           + (age >= lo && age <= hi ? 1 : 0)
                           + (want.Length == 0 ? 1 : Math.Min(2, want.Count(w => npc.Text.TraitIds.Contains(w))));
                    if (sc > score) { best = npc; score = sc; }
                }
                people[who] = best!;
            }
            said.Add((key.Replace('#', '_'), people[who], text));
        }
        NpcVoices.Assign(people.Values);
        if (world is { } ws)
        {
            var peoples = Peoples.Of(ws);
            var accents = PeopleAccents.Of(peoples, ws);
            for (int i = 0; i < peoples.Count; i++)
                Console.WriteLine($"npc-people {i} \"{peoples[i].Name}\" accent={accents[i].Id} rules={string.Join(";", accents[i].Rules)}");
        }
        foreach (var (key, npc, text) in said)
        {
            var own = NpcVoices.DesignFor(npc);
            var takes = new List<(string Tag, VoiceSpace? Space, NpcVoices.Design D)>();
            if (world is { } wseed)
                foreach (var p in Peoples.Of(wseed))
                    takes.Add(($"p{p.Index}", NpcVoices.Stranger(npc.PersistentId), own with { Accent = PeopleAccents.For(p) }));
            else if (named.Count > 0)
                foreach (var (tag, accent) in named)
                    takes.Add((tag, NpcVoices.Stranger(npc.PersistentId), own with { Accent = accent }));
            else
            {
                takes.Add(("stranger", NpcVoices.Stranger(npc.PersistentId), own));
                if (dry) takes.Add(("dry", null, own));
            }
            foreach (var (tag, space, d) in takes)
            {
                var profile = NpcVoices.For(d, space);
                var sw = Stopwatch.StartNew();
                var clip = Said(text, profile);
                long ms = sw.ElapsedMilliseconds;
                if (clip == null) { Console.Error.WriteLine($"[voice] {key}: nothing read"); return 1; }
                string path = Path.Combine(dir, $"{key}_{tag}.wav");
                WriteWav(path, clip);
                Console.WriteLine($"npc-render {key} {tag} archetype={npc.Archetype.ArchetypeId} male={d.Male} age={d.Age:F0} " +
                                  $"traits={string.Join(",", npc.Text.TraitIds)} mood={d.Mood.ToString().ToLowerInvariant()}:{d.Strength:F2} " +
                                  $"speaker={d.Speaker} row={profile.Speaker} semitones={profile.Semitones:+0.00;-0.00} pace={profile.Delivery!.Pace:F3} " +
                                  $"noise={(profile.Noise is { } nz ? $"{nz.Scale:0.##}/{nz.Width:0.##}" : "own")} colours={string.Join(",", profile.Colours.Select(c => c.Kind))} " +
                                  $"accent={d.Accent?.Id ?? "none"} speech={clip.SpeechEnd:F2}s made_in={ms}ms out={path}");
            }
        }
        Console.WriteLine($"table: {Voices.SpeakerTableState}; accents: {Voices.AccentState}");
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
