using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Audio.Voice;
using Cathedral.Game.Narrative.Memory;

namespace Cathedral.Game.Narrative;

/// <summary>
/// Every mind's voice, derived from what the mind is: a fixed thing, like its picture
/// (<c>Minds.Hash</c>), the same in every run and on every machine, never drawn from the run's seed.
///
/// <list type="bullet">
/// <item><b>Who reads</b>: a speaker of the mind's own, written into the model's table, aimed by its
/// organs, morality and temper and made from one of a pool screened for being dark and for being
/// understood; and <b>how it says things</b>: a delivery from its temper and a standing mood from its
/// persona. All three are <see cref="MindVoiceDesign"/>.</item>
/// <item><b>The pace</b> by how it remembers: what the body knows is clipped, what is learned is
/// measured, what is sensed drifts.</item>
/// <item><b>The pitch</b>, moved on a tape after the reading, by the body's size (a beast's organs
/// deep, the spirit's light; a low mind lower) and the mood.</item>
/// <item><b>The colours</b> its organs lend it (<see cref="OrganColours"/>): every organ named, each
/// effect once; then its temper's and its mood's, and a broken mind's stutter.</item>
/// <item><b>The bus</b> every mind shares, set by its id (the echo's time), how it remembers (the
/// size of the closed space) and its morality (the whisper under it), and kept under the words as
/// far as <c>Config.Voice.Inner</c> says, times how far inside the head the persona sits
/// (<see cref="MindVoiceDesign.Inward"/>); the breath in it as the design asks.</item>
/// <item><b>The noise</b> the model reads it with, the mood's.</item>
/// </list>
/// </summary>
public static class MindVoices
{
    private static readonly Dictionary<string, VoiceProfile> Cache = new();

    /// <summary>
    /// The voice of <paramref name="mind"/>: its <see cref="ModusMentis.Likeness"/>'s, which is itself
    /// for every mind but a later version of another (the childhood reminescence once the childhood is
    /// over is heard as it was during the childhood).
    /// </summary>
    public static VoiceProfile For(ModusMentis mind)
    {
        mind = mind.Likeness;
        lock (Cache)
        {
            if (Cache.TryGetValue(mind.ModusMentisId, out var v)) return v;
            v = Derive(mind);
            Cache[mind.ModusMentisId] = v;
            return v;
        }
    }

    /// <summary>
    /// Writes every mind's own speaker into the model's table when it is loaded (see
    /// <see cref="MindVoiceDesign.Speakers"/>). Called once at startup, before the first voice, and by
    /// the voice tools; nothing until the model is loaded.
    /// </summary>
    public static void Install()
    {
        Voices.SpeakerDesign ??= t => MindVoiceDesign.Speakers(t).Concat(NpcVoices.Speakers(t)).ToList();
        Voices.Noises ??= Noises;
    }

    /// <summary>Every noise a mind's voice asks for: the copies of the model <see cref="Voices.Warm"/> loads.</summary>
    public static IEnumerable<VoiceNoise> Noises()
        => MindVoiceDesign.Every.Select(d => d.Noise).OfType<VoiceNoise>().Distinct().ToList();

    /// <summary>A number from the mind's id and a purpose, the same in every process (FNV-1a).</summary>
    private static uint H(string id, string what) => Cathedral.Game.MindArt.Minds.Hash(id + "|" + what);

    private static VoiceProfile Derive(ModusMentis mind)
    {
        string id = mind.ModusMentisId;
        string[] organs = mind.Organs;
        var moral = mind.MoralLevel;
        var memory = mind.MemoryType;
        var design = MindVoiceDesign.Of(mind);
        int speaker = design.Row;
        float semitones = design.Size + design.MoodSemitones;

        float speed = memory switch
        {
            ModusMentisMemoryType.Procedural => 1.05f,
            ModusMentisMemoryType.Sensory => 0.88f,
            _ => 0.97f,
        } * (1 + ((int)(H(id, "speed") % 9) - 4) / 100f);

        var colours = new List<VoiceColour>();
        var used = new HashSet<Colour>();
        foreach (var organ in organs)
            if (OrganColours.TryGetValue(organ, out var list))
                foreach (var c in list)
                    if (used.Add(c.Kind)) colours.Add(c);
        // The temper's, the mood's and a broken mind's after the organs', even of a kind the organs
        // lend too: a mind strained by its arms and by its wrath is strained twice, as it was heard.
        // A chant clears what would double or smear its one note (it brings its own fifth and stone).
        if (design.Rare == RareVoice.Chant) colours.RemoveAll(c => c.Kind is Colour.Layer or Colour.Swell or Colour.Taps);
        colours.AddRange(design.Colours);
        // The chant follows the voice's own pitch, so it goes before anything that doubles or smears it.
        // The body: the head first of all, on the voice as it was read (its formants are what is
        // moved), then the growl, the octave and the vibrato after the rest.
        var body = design.Body.Colours().ToList();
        colours.AddRange(body.Where(c => c.Kind != Colour.Formant));
        colours.InsertRange(0, body.Where(c => c.Kind == Colour.Formant));
        int chant = colours.FindIndex(c => c.Kind == Colour.Chant);
        if (chant > 0) { var c = colours[chant]; colours.RemoveAt(chant); colours.Insert(0, c); }

        float echo = 160 + H(id, "echo") % 141;
        // How strong the shared bus is (Config.Voice.Inner, 1.5 by default), times how far inside the
        // head this persona sits (1 to 1.5): at 0 the whisper and the closed space sank with the echo
        // while the voice spoke and a mind its organs colour little was heard as somebody in the room.
        // As it rises the whisper grows and stops sinking, the closed space shrinks and stays, the
        // voice is toned as the skull carries it (full by 1.5), and the three layers heard on one
        // speaker come in: the breath (what costs the most words, so it rises slowest), the swell,
        // and the ghost (which costs none).
        float k = Math.Max(0f, Cathedral.Config.Voice.Inner) * design.Inward;
        // Many voices: its own, then other minds' across the range of pitch, a clause each, each at
        // its own pitch. Possession: the mind furthest from it in pitch and brightness under it.
        IReadOnlyList<(int, float)>? voices = null;
        int possessor = -1;
        float possessorSemis = 0;
        if (design.Rare is RareVoice.ManyVoices or RareVoice.Possession)
        {
            var others = MindVoiceDesign.Every.Where(o => o.Id != id && o.Rare == RareVoice.None && o.Broken == 0).ToList();
            float Pitch(MindVoiceDesign o) => o.Size + o.MoodSemitones;
            if (design.Rare == RareVoice.ManyVoices)
            {
                var byPitch = others.OrderBy(o => o.Target[0] + 0.15f * Pitch(o)).ThenBy(o => o.Id, StringComparer.Ordinal).ToList();
                var list = new List<(int, float)> { (speaker, 0f) };
                foreach (float q in new[] { 0.95f, 0.08f, 0.62f, 0.3f, 0.82f })
                {
                    var o = byPitch[(int)(q * (byPitch.Count - 1))];
                    list.Add((o.Row, Math.Clamp(Pitch(o) - semitones, -6f, 6f)));
                }
                voices = list;
            }
            else
            {
                var far = others.OrderByDescending(o => 1.5f * Math.Abs(o.Target[0] - design.Target[0]) + Math.Abs(o.Target[1] - design.Target[1]))
                                .ThenBy(o => o.Id, StringComparer.Ordinal).First();
                possessor = far.Row;
                possessorSemis = Math.Clamp(Pitch(far) - semitones, -6f, 6f);
            }
        }

        float skull = memory switch { ModusMentisMemoryType.Procedural => 0.08f, ModusMentisMemoryType.Sensory => 0.24f, _ => 0.14f };
        float whisper = moral switch { MoralLevel.Low => 0.30f, MoralLevel.High => 0.12f, _ => 0.20f };
        return new VoiceProfile(
            Speaker: speaker,
            Speed: speed,
            Semitones: semitones,
            Colours: colours,
            EchoMs: echo,
            EchoMsRight: echo * (1.15f + (H(id, "echo2") % 20) / 100f),
            EchoFeedback: 0.22f + (H(id, "fb") % 14) / 100f,
            EchoMix: 0.10f + (H(id, "emix") % 11) / 100f,
            SkullSize: skull * Math.Max(0.3f, 1 - 0.45f * k),
            SkullMix: 0.2f + 0.08f * k,
            WhisperMix: whisper * (1 + 0.5f * k),
            Duck: 0.8f,
            Seed: H(id, "seed"),
            Near: Math.Min(k, 1.5f),
            WhisperDuck: Math.Max(0f, 0.8f - 0.5f * k),
            SkullDuck: Math.Max(0f, 0.8f - 0.35f * k),
            Breath: design.BreathOver(Math.Min(0.4f, 0.11f * k)),
            Swell: Math.Min(0.6f, 0.18f * k),
            Ghost: Math.Min(0.3f, 0.11f * k),
            Delivery: design.Delivery,
            Noise: design.Noise,
            Voices: voices,
            Possessor: possessor,
            PossessorSemitones: possessorSemis,
            PossessorMix: possessor >= 0 ? PossessorMix : 0f);
    }

    /// <summary>
    /// How loud a possessed mind's second speaker is against its own voice. At 0.6 the three possessed
    /// minds kept 0.39 of their words; at 0.4, 0.53, and the second voice is still plainly there.
    /// </summary>
    public const float PossessorMix = 0.4f;

    /// <summary>The kind of organ, which places a voice: deep to high.</summary>
    public enum Family { Beast, Guts, Force, Mind, Senses, Spirit }

    /// <summary>
    /// The family of every organ or region a mind may name. An id missing here is a mind with no
    /// place in the voices; <c>--voice-audit</c> fails it (and every id here must be one a mind names).
    /// </summary>
    public static readonly IReadOnlyDictionary<string, Family> Families = new Dictionary<string, Family>
    {
        ["arms"] = Family.Force, ["upper_limbs"] = Family.Force, ["lower_limbs"] = Family.Force,
        ["limbs"] = Family.Force, ["legs"] = Family.Force, ["feet"] = Family.Force,
        ["hands"] = Family.Force, ["backbone"] = Family.Force, ["trunk"] = Family.Force,
        ["claws"] = Family.Beast, ["fangs"] = Family.Beast, ["horns"] = Family.Beast,
        ["muzzle"] = Family.Beast, ["snout"] = Family.Beast, ["teeths"] = Family.Beast,
        ["thagomizer"] = Family.Beast,
        ["viscera"] = Family.Guts, ["paunch"] = Family.Guts, ["hepar"] = Family.Guts,
        ["spleen"] = Family.Guts, ["genitories"] = Family.Guts,
        ["cerebrum"] = Family.Mind, ["encephalon"] = Family.Mind, ["cerebellum"] = Family.Mind,
        ["eyes"] = Family.Senses, ["ears"] = Family.Senses, ["nose"] = Family.Senses,
        ["tongue"] = Family.Senses, ["visage"] = Family.Senses,
        ["anamnesis"] = Family.Spirit, ["hippocampus"] = Family.Spirit, ["pineal_gland"] = Family.Spirit,
        ["heart"] = Family.Spirit, ["pulmones"] = Family.Spirit,
    };

    internal static Family FamilyOf(string organ) => Families.TryGetValue(organ, out var f) ? f : Family.Mind;

    private static VoiceColour C(Colour k, float a = 0, float b = 0, float c = 0, float d = 0) => new(k, a, b, c, d);

    /// <summary>
    /// What each organ lends the voice. None is a fixed-pitch buzz, a ring modulator, a bit gate or
    /// a high-feedback comb: those read as a machine, and the listening tests turned them away. And
    /// none stutters or drops out: a voice catching on itself is a broken mind's
    /// (<see cref="MindVoiceDesign.BrokenMinds"/>), and the eyes, the teeth, the tail and the old
    /// memory that once lent it had a third of the minds catching.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, VoiceColour[]> OrganColours = new Dictionary<string, VoiceColour[]>
    {
        ["arms"] = new[] { C(Colour.Drive, 3.0f) },
        ["upper_limbs"] = new[] { C(Colour.Drive, 2.6f) },
        ["limbs"] = new[] { C(Colour.Drive, 2.4f), C(Colour.Band, 160, 5500) },
        ["legs"] = new[] { C(Colour.Pulse, 2.1f, 0.4f, 2) },
        ["lower_limbs"] = new[] { C(Colour.Pulse, 1.8f, 0.4f, 2) },
        ["feet"] = new[] { C(Colour.Layer, -12, 0.3f) },
        ["hands"] = new[] { C(Colour.Band, 240, 4800), C(Colour.Drive, 1.8f) },
        ["backbone"] = new[] { C(Colour.Creak, 38, 0.5f, 1) },
        ["trunk"] = new[] { C(Colour.Comb, 11, 0.3f, 0.35f), C(Colour.LowPass, 3200) },
        ["claws"] = new[] { C(Colour.Whisper, 0.4f), C(Colour.Drive, 2.4f) },
        ["fangs"] = new[] { C(Colour.Creak, 55, 0.6f, 0), C(Colour.Drive, 2.2f) },
        ["horns"] = new[] { C(Colour.Layer, -12, 0.45f) },
        ["muzzle"] = new[] { C(Colour.LowPass, 1900), C(Colour.Comb, 3.5f, 0.3f, 0.3f) },
        ["snout"] = new[] { C(Colour.Comb, 2.0f, 0.35f, 0.35f), C(Colour.Whisper, 0.35f) },
        // A jaw set hard: the voice ground at its ends.
        ["teeths"] = new[] { C(Colour.Creak, 48, 0.45f, 1) },
        // The tail's swing, a slow heavy beat.
        ["thagomizer"] = new[] { C(Colour.Pulse, 1.4f, 0.35f, 3), C(Colour.Creak, 30, 0.4f, 1) },
        ["viscera"] = new[] { C(Colour.Layer, -12, 0.4f), C(Colour.Creak, 32, 0.5f, 1) },
        ["paunch"] = new[] { C(Colour.Wow, 0.5f, 6), C(Colour.LowPass, 3200) },
        // A detuned double beating against the voice, where the prototype shifted its frequency.
        ["hepar"] = new[] { C(Colour.Layer, -0.4f, 0.45f) },
        ["spleen"] = new[] { C(Colour.Whisper, 0.45f), C(Colour.Creak, 45, 0.4f, 1) },
        ["genitories"] = new[] { C(Colour.Pulse, 6.5f, 0.35f, 1), C(Colour.Drive, 1.8f) },
        ["cerebrum"] = new[] { C(Colour.Forethought, 90, 0.35f) },
        // The prototype pressed the formants down; here the pressure is a slow wow under a dark lid.
        ["encephalon"] = new[] { C(Colour.Wow, 0.3f, 3), C(Colour.LowPass, 3000) },
        ["cerebellum"] = new[] { C(Colour.Wow, 0.5f, 4) },
        // The commonest organ lends nothing: the mind's other organ is what is heard.
        ["eyes"] = Array.Empty<VoiceColour>(),
        ["ears"] = new[] { C(Colour.Band, 450, 2600), C(Colour.Taps, 110, 2, 0.4f, 0.25f) },
        ["nose"] = new[] { C(Colour.Comb, 2.6f, 0.35f, 0.35f) },
        ["tongue"] = new[] { C(Colour.Legion, 3, 18, 14) },
        // A mask: a short comb and a narrowed band, where the prototype also lifted the formants.
        ["visage"] = new[] { C(Colour.Comb, 4, 0.3f, 0.3f), C(Colour.Band, 200, 6000) },
        ["anamnesis"] = new[] { C(Colour.Band, 300, 3800), C(Colour.Crush, 9, 2), C(Colour.Hiss, -38) },
        ["hippocampus"] = new[] { C(Colour.Swell, 0.6f, 0.35f), C(Colour.Taps, 170, 2, 0.4f, 0.18f) },
        ["pineal_gland"] = new[] { C(Colour.Layer, 12, 0.2f), C(Colour.Swell, 0.5f, 0.4f) },
        ["heart"] = new[] { C(Colour.Pulse, 1.2f, 0.5f, 4), C(Colour.Wow, 0.9f, 2.5f) },
        ["pulmones"] = new[] { C(Colour.Legion, 4, 22, 18), C(Colour.Room, 0.5f, 0.2f) },
    };

    /// <summary>
    /// The speakers the minds' own are made from: LibriTTS-R voices among the darkest of the model's 904
    /// (lowest spectral centroid), each kept only if Whisper caught at least nine words in ten of
    /// two test lines. (speaker id, its own pitch in Hz), sorted by pitch. Their rows of the table
    /// are never written: a mind's own speaker goes into a row none of them is in.
    /// </summary>
    internal static readonly (int Sid, int F0)[] Pool =
    {
        (805, 89), (132, 91), (797, 91), (36, 92), (50, 92), (564, 92), (841, 93), (182, 94), (687, 95), (743, 97),
        (594, 98), (641, 98), (518, 98), (113, 99), (543, 99), (278, 100), (736, 100), (90, 101), (811, 101), (859, 101),
        (435, 102), (868, 102), (187, 103), (735, 103), (48, 104), (413, 104), (514, 104), (269, 105), (473, 105), (769, 105),
        (854, 105), (159, 106), (571, 106), (288, 106), (428, 106), (52, 106), (842, 106), (847, 107), (838, 107), (742, 108),
        (760, 108), (520, 109), (858, 109), (739, 109), (297, 109), (264, 110), (704, 110), (822, 110), (219, 110), (341, 110),
        (481, 110), (474, 111), (636, 111), (839, 111), (752, 111), (633, 112), (375, 112), (445, 112), (813, 112), (139, 113),
        (334, 113), (429, 113), (51, 114), (569, 114), (459, 114), (395, 115), (6, 115), (287, 115), (767, 115), (680, 116),
        (233, 116), (483, 117), (809, 117), (432, 117), (303, 117), (304, 117), (730, 117), (787, 117), (814, 117), (259, 118),
        (788, 118), (198, 118), (653, 118), (222, 119), (405, 119), (498, 119), (559, 119), (663, 119), (55, 119), (848, 119),
        (867, 119), (801, 120), (369, 120), (414, 120), (477, 120), (622, 120), (491, 120), (740, 120), (578, 121), (225, 121),
        (609, 121), (44, 122), (678, 122), (72, 123), (427, 123), (763, 125), (793, 125), (406, 125), (758, 125), (460, 126),
        (878, 126), (718, 127), (725, 127), (836, 127), (393, 128), (437, 128), (716, 128), (42, 128), (58, 128), (173, 129),
        (106, 129), (151, 129), (415, 129), (398, 129), (243, 130), (286, 130), (495, 130), (335, 131), (834, 132), (71, 133),
        (404, 133), (586, 133), (901, 133), (317, 133), (486, 134), (509, 134), (519, 134), (779, 134), (816, 136), (827, 136),
        (610, 137), (888, 137), (320, 140), (828, 141), (152, 142), (598, 143), (549, 144), (361, 145), (230, 147), (728, 149),
        (390, 151), (397, 158), (866, 158), (208, 160), (570, 163), (346, 164), (480, 166), (365, 168), (430, 171), (798, 172),
        (323, 174), (433, 174), (507, 174), (165, 176), (197, 178), (194, 179), (0, 181), (534, 182), (120, 182), (516, 182),
        (13, 184), (196, 184), (759, 186), (79, 187), (206, 187), (515, 187), (573, 187), (644, 187), (535, 188), (748, 188),
        (485, 193), (302, 193), (46, 195), (157, 197), (505, 197), (626, 197), (599, 199), (864, 199), (103, 206), (108, 206),
        (305, 206), (833, 206), (122, 209), (95, 210), (614, 212), (171, 213), (719, 214), (101, 216), (566, 216), (557, 218),
        (23, 220), (177, 223), (679, 227), (840, 227), (15, 228), (408, 237),
    };

    /// <summary>
    /// What <c>--voice-audit</c> checks: every organ a mind names has a family and colours, every
    /// organ in the tables is one some mind names, every mind has a row of the speakers' table for a
    /// voice of its own, and every broken and rare mind is a mind of the registry, none of them both.
    /// Empty when all is well.
    /// </summary>
    public static List<string> Audit(IEnumerable<ModusMentis> minds)
    {
        var problems = new List<string>();
        var named = new HashSet<string>();
        foreach (var m in minds)
            foreach (var o in m.Organs)
            {
                named.Add(o);
                if (!Families.ContainsKey(o)) problems.Add($"{m.ModusMentisId}: organ '{o}' has no voice family");
                if (!OrganColours.ContainsKey(o)) problems.Add($"{m.ModusMentisId}: organ '{o}' lends no colour");
            }
        foreach (var o in Families.Keys.Concat(OrganColours.Keys).Distinct())
            if (!named.Contains(o)) problems.Add($"organ '{o}' is in the voice tables and no mind names it");
        // A broken mind no mind is: a type in the table the registry does not hold.
        var held = new HashSet<Type>(minds.Select(m => m.GetType()));
        foreach (var t in MindVoiceDesign.BrokenMinds.Keys)
            if (!held.Contains(t)) problems.Add($"{t.Name} is a broken mind of the voices and no modus mentis of the registry");
        // A rare voice no mind has, and a mind both rare and broken: the two are each a few minds'
        // own, and one voice carrying both would be neither.
        foreach (var (t, rare) in MindVoiceDesign.RareMinds)
        {
            if (!held.Contains(t)) problems.Add($"{t.Name} has a rare voice ({rare}) and is no modus mentis of the registry");
            if (MindVoiceDesign.BrokenMinds.ContainsKey(t)) problems.Add($"{t.Name} is both a rare voice ({rare}) and a broken mind");
        }
        // A mind past the free rows is read by its base speaker: a voice another mind may share. The
        // people's copied speakers take the free rows from the other end (NpcVoices.Audit).
        int count = minds.Count();
        if (count > MindVoiceDesign.FreeRows.Count)
            problems.Add($"{count} minds and {MindVoiceDesign.FreeRows.Count} free rows of the speakers' table: {count - MindVoiceDesign.FreeRows.Count} would have no voice of their own");
        problems.AddRange(NpcVoices.Audit(count));
        return problems.Distinct().ToList();
    }
}
