using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Audio.Voice;
using Cathedral.Game.Npc;
using Cathedral.Game.Npc.Traits;

namespace Cathedral.Game.Narrative;

/// <summary>
/// The voice of somebody of a place, saying what they say in a conversation. Plainer than a mind's: a
/// clear speaker of the model (<see cref="Pool"/>, screened for words heard), of their sex, chosen near
/// what their age, their build and their temper ask on the five traits of <see cref="SpeakerSpace"/>;
/// a step of pitch and pace of their own; and the mood their traits stand them in
/// (<see cref="TraitVoice"/>), heard at <see cref="Config.Voice.NpcFeeling"/> of its strength; and the
/// accent of their people (<see cref="PeopleAccents"/>), the one thing of it they share. No
/// colours of a mind, no inner bus: they are heard outside the head, a few steps away in a plain room,
/// slightly cool (<see cref="Stranger"/>), the developer's choice of four spaces tried.
/// </summary>
/// <remarks>
/// <para>
/// <b>Nobody of a place shares a speaker with anybody else there</b> (<see cref="Assign"/>, in the order
/// of their ids, so the same in every run), and a person keeps the voice they were first given for the
/// rest of the process. Somebody met where no place assigned voices (an encounter on the road) is
/// given one alone.
/// </para>
/// <para>
/// <b>The rows.</b> A speaker of the pool is read by its own row of the model's table where no mind
/// writes it: the 27 that are also among the minds' 206 (<see cref="MindVoices.Pool"/>), whose rows are
/// never written. Each of the others is copied, as the model ships it, into one of the rows the minds
/// leave free (<see cref="MindVoiceDesign.FreeRows"/>, from the end), since a mind may have been written
/// over its own. <c>--voice-audit</c> fails when minds and copies would need more rows than are free.
/// </para>
/// </remarks>
public static class NpcVoices
{
    /// <summary>
    /// The plain speakers, by sex: the 71 men (pitch under 148 Hz) and the 71 women (over 165) of the
    /// model that a recogniser heard best, two test lines read plain (<c>tools/voice/npc_screen.tsv</c>,
    /// at least 0.90 of the words). (speaker id, a man's, own pitch in Hz). Written by
    /// <c>tools/voice/npc_pool.py</c>; do not edit by hand.
    /// </summary>
    internal static readonly (int Sid, bool Male, int F0)[] Pool =
    {
        // npc_pool.py: begin
        (132, true, 91), (400, true, 93), (629, true, 93), (533, true, 96), (22, true, 97), (641, true, 98),
        (248, true, 99), (426, true, 99), (90, true, 101), (547, true, 102), (868, true, 102), (156, true, 104),
        (168, true, 104), (501, true, 105), (769, true, 105), (854, true, 105), (643, true, 106), (634, true, 107),
        (899, true, 107), (86, true, 108), (105, true, 109), (353, true, 109), (739, true, 109), (858, true, 109),
        (636, true, 111), (633, true, 112), (813, true, 112), (882, true, 112), (34, true, 114), (51, true, 114),
        (538, true, 114), (891, true, 114), (388, true, 115), (506, true, 115), (272, true, 116), (808, true, 116),
        (21, true, 118), (116, true, 119), (405, true, 119), (663, true, 119), (803, true, 119), (671, true, 120),
        (589, true, 121), (44, true, 122), (70, true, 123), (72, true, 123), (401, true, 123), (104, true, 124),
        (191, true, 124), (49, true, 125), (212, true, 125), (460, true, 126), (861, true, 126), (58, true, 128),
        (328, true, 128), (497, true, 128), (716, true, 128), (416, true, 130), (110, true, 131), (583, true, 131),
        (789, true, 131), (81, true, 132), (542, true, 132), (834, true, 132), (176, true, 133), (519, true, 134),
        (367, true, 135), (24, true, 137), (888, true, 137), (362, true, 138), (89, true, 140), (480, false, 166),
        (240, false, 167), (635, false, 167), (2, false, 168), (462, false, 168), (387, false, 170), (530, false, 170),
        (865, false, 170), (262, false, 171), (422, false, 172), (654, false, 172), (903, false, 172), (403, false, 174),
        (682, false, 174), (197, false, 178), (64, false, 181), (143, false, 181), (777, false, 181), (874, false, 181),
        (516, false, 182), (202, false, 184), (45, false, 185), (458, false, 185), (178, false, 187), (154, false, 188),
        (215, false, 188), (258, false, 188), (434, false, 188), (179, false, 190), (733, false, 190), (273, false, 193),
        (485, false, 193), (580, false, 193), (897, false, 193), (112, false, 195), (220, false, 195), (464, false, 197),
        (389, false, 198), (193, false, 199), (319, false, 199), (599, false, 199), (109, false, 200), (340, false, 200),
        (790, false, 200), (170, false, 202), (650, false, 202), (745, false, 202), (128, false, 204), (310, false, 204),
        (424, false, 206), (661, false, 212), (69, false, 214), (76, false, 216), (466, false, 216), (68, false, 218),
        (443, false, 218), (581, false, 220), (525, false, 223), (698, false, 223), (587, false, 225), (91, false, 227),
        (556, false, 227), (20, false, 230), (396, false, 230), (150, false, 232), (267, false, 232), (517, false, 248),
        (693, false, 248), (785, false, 248), (449, false, 251), (603, false, 251),
        // npc_pool.py: end
    };

    /// <summary>
    /// The voice a person of a place is given: chosen once, kept for the process. <see cref="Accent"/> is
    /// their people's (<see cref="PeopleAccents"/>), the one thing of the voice that is not their own.
    /// </summary>
    public sealed record Design(string Id, int Speaker, bool Male, double Age, VoiceMood Mood, float Strength,
        float Semitones, float Pace, float[] Target, string Why, VoiceAccent? Accent = null);

    private static readonly Dictionary<string, Design> Cache = new();

    /// <summary>A number from the person's id and a purpose, the same in every process (FNV-1a).</summary>
    private static uint H(string id, string what) => Cathedral.Game.MindArt.Minds.Hash(id + "|" + what);

    /// <summary>A number from the id and a purpose, -1 to 1.</summary>
    private static float U(string id, string what) => (H(id, what) % 10007) / 10006f * 2f - 1f;

    // ── The rows ─────────────────────────────────────────────────────────────────────────────

    /// <summary>The pool's speakers whose rows a mind may write, each with the free row its copy goes into.</summary>
    private static readonly Lazy<Dictionary<int, int>> Copies = new(() =>
    {
        var minds = new HashSet<int>(MindVoices.Pool.Select(p => p.Sid));
        var copied = Pool.Where(p => !minds.Contains(p.Sid)).Select(p => p.Sid).OrderBy(s => s).ToList();
        var free = MindVoiceDesign.FreeRows;
        var rows = new Dictionary<int, int>();
        for (int j = 0; j < copied.Count; j++)
            rows[copied[j]] = free.Count - copied.Count + j >= 0 ? free[free.Count - copied.Count + j] : copied[j];
        return rows;
    });

    /// <summary>How many of the pool's speakers are copied into rows the minds leave free.</summary>
    public static int CopyCount => Copies.Value.Count;

    /// <summary>The row of the table <paramref name="sid"/> is read by: its own, or its copy's.</summary>
    public static int RowOf(int sid) => Copies.Value.TryGetValue(sid, out var row) ? row : sid;

    /// <summary>
    /// The copies of the pool's speakers, from the table as the model ships it; with no table, only
    /// which row stands for which speaker. Written into the model beside the minds' own
    /// (<see cref="MindVoices.Install"/>).
    /// </summary>
    public static IReadOnlyList<DesignedSpeaker> Speakers(float[][]? table)
        => Copies.Value.OrderBy(kv => kv.Value)
            .Select(kv => new DesignedSpeaker(kv.Value, table == null ? Array.Empty<float>() : (float[])table[kv.Key].Clone(), kv.Key))
            .ToList();

    // ── The space ────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Where a stranger stands: a few steps away, in a plain room, slightly cool, the middle lifted for
    /// the words; to one side or the other by their id, never quite in front.
    /// </summary>
    public static VoiceSpace Stranger(string id)
    {
        float side = 0.45f * U(id, "side");
        if (Math.Abs(side) < 0.15f) side = side < 0 ? -0.2f : 0.2f;
        return new VoiceSpace(Distance: 0.30f, Cold: 0.45f, Room: 0.30f, Side: side, Presence: 2f);
    }

    // ── The design ───────────────────────────────────────────────────────────────────────────

    /// <summary>Every trait of the catalogue by its id, and whether it is one of the global pool's.</summary>
    private static readonly Lazy<Dictionary<string, (PersonalityTrait Trait, bool Global)>> Traits = new(() =>
    {
        var reg = PersonalityTraitRegistry.Instance;
        var all = new Dictionary<string, (PersonalityTrait, bool)>();
        foreach (var t in reg.Global) all.TryAdd(t.TraitId, (t, true));
        foreach (var a in reg.ArchetypeIds)
            foreach (var t in reg.ForArchetype(a)) all.TryAdd(t.TraitId, (t, false));
        return all;
    });

    /// <summary>
    /// The mood <paramref name="npc"/>'s traits stand them in, how strongly (0 to 1), and why: the
    /// traits' voices summed by mood, an archetype's trait with no voice heard through the minds it
    /// grants at a third of their strength. The strongest wins (a mood over calm on a tie); under 0.4
    /// is none.
    /// </summary>
    public static (VoiceMood Mood, float Strength, string Why) MoodOf(NpcEntity npc)
    {
        var score = new Dictionary<VoiceMood, float>();
        var why = new List<string>();
        foreach (var tid in npc.Text.TraitIds)
        {
            if (!Traits.Value.TryGetValue(tid, out var found)) continue;
            var (trait, global) = found;
            if (trait.Voice is { } v)
            {
                if (v.Mood == VoiceMood.None || v.Weight <= 0) continue;
                score[v.Mood] = score.GetValueOrDefault(v.Mood) + v.Weight;
                why.Add($"{tid}:{v.Mood.ToString().ToLowerInvariant()}");
                continue;
            }
            if (global) continue;
            foreach (var mid in trait.ModiMentis)
            {
                var m = ModusMentisRegistry.Instance.GetModusMentis(mid);
                if (m == null) continue;
                var (mood, s) = MindVoiceDesign.MoodOf(m);
                if (mood == VoiceMood.None) continue;
                score[mood] = score.GetValueOrDefault(mood) + 0.35f * s / Math.Max(1, trait.ModiMentis.Length);
                why.Add($"{tid}>{mid}:{mood.ToString().ToLowerInvariant()}");
            }
        }
        string because = string.Join(" ", why);
        if (score.Count == 0) return (VoiceMood.None, 0, because);
        var (best, top) = score.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key == VoiceMood.Calm).ThenBy(kv => kv.Key)
            .Select(kv => (kv.Key, kv.Value)).First();
        if (top < 0.4f) return (VoiceMood.None, 0, because);
        return (best, Math.Clamp(top, 0f, 1f), because);
    }

    /// <summary>What the person's years, build and temper ask of the speaker, on the five traits, in the pool's deviations.</summary>
    private static float[] TargetOf(NpcEntity npc, double age, VoiceMood mood, float k)
    {
        string id = npc.PersistentId;
        var t = new float[SpeakerSpace.Traits];
        // Older: lower, darker, slower, flatter, breathier; younger the other way, less far.
        float old = (float)Math.Clamp((age - 35) / 25, -0.7, 1.0);
        t[0] -= 0.55f * old; t[1] -= 0.4f * old; t[2] += 0.5f * old; t[3] -= 0.3f * old; t[4] += 0.55f * old;
        foreach (var tid in npc.Text.TraitIds)
            if (Traits.Value.TryGetValue(tid, out var found) && found.Trait.Voice is { } v)
            {
                var push = v.Push;
                for (int i = 0; i < t.Length; i++) t[i] += push[i];
            }
        // The same person heard in the mood, not another person: the mind's move along the traits.
        if (mood != VoiceMood.None && MindVoiceDesign.SpeakerShift.TryGetValue(mood, out var sh))
            for (int i = 0; i < t.Length; i++) t[i] += sh[i] * k;
        for (int i = 0; i < t.Length; i++) t[i] += 0.6f * U(id, "t" + i);
        return t;
    }

    /// <summary>
    /// The voice of <paramref name="npc"/>: the speaker nearest what they ask, among three of the pool
    /// nobody in <paramref name="taken"/> reads with (added to it).
    /// </summary>
    private static Design DesignOf(NpcEntity npc, ISet<int>? taken)
    {
        string id = npc.PersistentId;
        bool male = npc.Combatant.BiologicalSexMale ?? true;
        double age = npc.Combatant.GetAgeDays() / LifetimeStat.DaysPerYear;
        var (mood, strength, why) = MoodOf(npc);
        float k = strength * Config.Voice.NpcFeeling;
        var target = TargetOf(npc, age, mood, k);

        // A boy whose voice has not broken reads with a woman's speaker, raised a little.
        bool boy = male && age < 15;
        if (boy) { target[0] += 0.8f; target[1] += 0.6f; }
        var pool = Pool.Where(p => p.Male == (male && !boy)).Select(p => p.Sid).ToArray();
        var mean = new float[SpeakerSpace.Traits];
        var sd = new float[SpeakerSpace.Traits];
        for (int i = 0; i < mean.Length; i++)
        {
            mean[i] = pool.Average(s => SpeakerSpace.Z[i][s]);
            sd[i] = (float)Math.Sqrt(pool.Average(s => Math.Pow(SpeakerSpace.Z[i][s] - mean[i], 2))) + 1e-6f;
        }
        var ranked = pool.OrderBy(s =>
        {
            double d = 0;
            for (int i = 0; i < mean.Length; i++) { double z = (SpeakerSpace.Z[i][s] - mean[i]) / sd[i] - target[i]; d += z * z; }
            return d;
        }).ThenBy(s => s).ToArray();
        var free = taken == null ? ranked : ranked.Where(r => !taken.Contains(r)).DefaultIfEmpty(ranked[0]).ToArray();
        int speaker = free[(int)(H(id, "pick") % (uint)Math.Min(3, free.Length))];
        taken?.Add(speaker);

        float semitones = 1.1f * U(id, "pitch") - (age > 50 ? 0.4f : 0f) + (float)Math.Clamp((17 - age) * 0.5, 0, 2.5);
        float pace = 1f + 0.06f * U(id, "pace") - (age > 50 ? 0.05f : 0f);
        return new Design(id, speaker, male, age, mood, k, semitones, pace, target, why, PeopleAccents.For(npc.Combatant.People));
    }

    /// <summary>
    /// Gives the people of a place their voices, none sharing a speaker, in the order of their ids; one
    /// who has a voice already keeps it. Called as a scene is adopted.
    /// </summary>
    public static void Assign(IEnumerable<NpcEntity> people)
    {
        var list = people.Where(p => p.CanSpeak).GroupBy(p => p.PersistentId).Select(g => g.First())
            .OrderBy(p => p.PersistentId, StringComparer.Ordinal).ToList();
        lock (Cache)
        {
            var taken = new HashSet<int>(list.Where(p => Cache.ContainsKey(p.PersistentId)).Select(p => Cache[p.PersistentId].Speaker));
            foreach (var p in list)
                if (!Cache.ContainsKey(p.PersistentId)) Cache[p.PersistentId] = DesignOf(p, taken);
        }
    }

    /// <summary>The voice <paramref name="npc"/> was given, or one designed alone where none was.</summary>
    public static Design DesignFor(NpcEntity npc)
    {
        lock (Cache)
        {
            if (!Cache.TryGetValue(npc.PersistentId, out var d))
                Cache[npc.PersistentId] = d = DesignOf(npc, null);
            return d;
        }
    }

    /// <summary>Forgets every voice given (a tool comparing designs; never in play).</summary>
    internal static void Forget() { lock (Cache) Cache.Clear(); }

    /// <summary>What <see cref="VoiceLine.Who"/> says of a person's line: <c>npc:&lt;archetype&gt;</c>.</summary>
    public static string WhoOf(NpcEntity npc) => "npc:" + npc.Archetype.ArchetypeId;

    /// <summary>
    /// The voice <paramref name="npc"/> speaks with: their speaker, their own step of pitch and pace,
    /// their mood's delivery as far as it is felt, their people's accent, and the stranger's space.
    /// </summary>
    public static VoiceProfile For(NpcEntity npc) => For(DesignOfNow(npc), Stranger(npc.PersistentId));

    /// <summary>
    /// The design <paramref name="npc"/> was given, with the accent of the people they are of now: the
    /// voice is kept for the process, and a person of the same id in another run's world may be of
    /// another people.
    /// </summary>
    public static Design DesignOfNow(NpcEntity npc)
    {
        var d = DesignFor(npc);
        var accent = PeopleAccents.For(npc.Combatant.People);
        return ReferenceEquals(d.Accent, accent) ? d : d with { Accent = accent };
    }

    /// <summary>The voice of a design, heard in <paramref name="space"/> (null: dry, for a comparison).</summary>
    public static VoiceProfile For(Design d, VoiceSpace? space)
    {
        float k = d.Strength;
        var colours = new List<VoiceColour>();
        float pace = d.Pace, pause = 1f, drift = 0f, final = -1.0f, semis = d.Semitones;
        VoiceNoise? noise = null;
        if (d.Mood != VoiceMood.None && MindVoiceDesign.Presets.TryGetValue(d.Mood, out var p))
        {
            pace *= 1 + (p.Pace - 1) * k;
            pause = 1 + (p.Pause - 1) * k;
            drift = p.Drift * k;
            final = -1.0f + (p.Final + 1.0f) * k;
            semis += 0.6f * p.Semitones * k;
            // The model's own noise, but for the moods heard in how the voice moves: a rough or halting
            // reading made a calm or a sad person sound flat and unwell.
            if (k >= 0.3f && d.Mood is VoiceMood.Anger or VoiceMood.Fear) noise = p.Noise;
            // Of the mood's colours, only those a throat makes: the push, the wavering, the creak, at half.
            foreach (var c in p.Colours)
                switch (c.Kind)
                {
                    case Colour.Drive: colours.Add(c with { A = 1 + (c.A - 1) * k * 0.5f }); break;
                    case Colour.Wow: colours.Add(c with { B = c.B * k * 0.5f }); break;
                    case Colour.Creak: colours.Add(c with { B = c.B * k * 0.5f }); break;
                }
        }
        if (d.Age > 55 && !colours.Any(c => c.Kind == Colour.Creak)) colours.Add(new VoiceColour(Colour.Creak, 40, 0.3f, 1));
        return new VoiceProfile(RowOf(d.Speaker), 1f, semis, colours, 0, 0, 0, 0, 0, 0, 0, 0, H(d.Id, "seed"),
            Delivery: new VoiceDelivery(pace, drift, pause, final), Noise: noise, Space: space, Accent: d.Accent);
    }

    /// <summary>
    /// What is wrong with the people's voices, for <c>--voice-audit</c>: the pool, the rows, the
    /// traits' voices. Empty when all is well.
    /// </summary>
    public static List<string> Audit(int minds)
    {
        var problems = new List<string>();
        if (Pool.Length == 0) problems.Add("the people's pool of speakers is empty (run tools/voice/npc_pool.py)");
        foreach (var g in Pool.GroupBy(p => p.Sid).Where(g => g.Count() > 1))
            problems.Add($"speaker {g.Key} is in the people's pool {g.Count()} times");
        foreach (var p in Pool)
        {
            if (p.Sid < 0 || p.Sid >= SpeakerSpace.Speakers) problems.Add($"speaker {p.Sid} of the people's pool is not in the model");
            else if (p.Male != p.F0 < 148) problems.Add($"speaker {p.Sid} of the people's pool is a {(p.Male ? "man" : "woman")} at {p.F0} Hz");
        }
        if (Pool.Count(p => p.Male) < 3 || Pool.Count(p => !p.Male) < 3) problems.Add("the people's pool needs three speakers of each sex");
        // The copies go into the free rows from the end, the minds from the start: they must not meet.
        int free = MindVoiceDesign.FreeRows.Count;
        if (minds + CopyCount > free)
            problems.Add($"{minds} minds and {CopyCount} copied speakers of the people want {minds + CopyCount} of the {free} free rows of the speakers' table");
        var mindRows = new HashSet<int>(MindVoiceDesign.FreeRows.Take(minds));
        foreach (var (sid, row) in Copies.Value)
        {
            if (mindRows.Contains(row)) problems.Add($"speaker {sid} of the people is copied into row {row}, a mind's");
            if (MindVoices.Pool.Any(p => p.Sid == row)) problems.Add($"speaker {sid} of the people is copied into row {row}, a speaker the minds are made from");
        }
        foreach (var p in Pool.Where(p => !Copies.Value.ContainsKey(p.Sid)))
            if (mindRows.Contains(p.Sid)) problems.Add($"speaker {p.Sid} of the people is read in place and a mind writes its row");
        if (Copies.Value.Values.Distinct().Count() != CopyCount) problems.Add("two of the people's speakers are copied into one row");
        // A trait's voice must say something, and say it within reason.
        foreach (var (tid, (trait, _)) in Traits.Value)
            if (trait.Voice is { } v)
            {
                if (v.Weight < 0 || v.Weight > 1.5f) problems.Add($"trait {tid}: a voice of weight {v.Weight}");
                if ((v.Mood == VoiceMood.None) != (v.Weight == 0)) problems.Add($"trait {tid}: a voice of mood {v.Mood} and weight {v.Weight}");
                if (v.Push.Any(x => Math.Abs(x) > 1.5f)) problems.Add($"trait {tid}: a push of the speaker past 1.5 deviations");
                if (v.Mood == VoiceMood.None && v.Push.All(x => x == 0)) problems.Add($"trait {tid}: a voice that changes nothing");
            }
        return problems;
    }
}
