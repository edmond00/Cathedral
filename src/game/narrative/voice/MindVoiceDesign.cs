using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Audio.Voice;
using Cathedral.Game.Narrative.Fit;
using Cathedral.Game.Narrative.Memory;
using Cathedral.Game.Narrative.ModiMentis;
using static Cathedral.Game.Narrative.Fit.Aspect;
using Trait = Cathedral.Game.Narrative.SpeakerSpace.Trait;

namespace Cathedral.Game.Narrative;

/// <summary>The mood a mind speaks in whatever it says: one for each humor an emotion produces, or none.</summary>
public enum VoiceMood
{
    None,
    /// <summary>Zen: slower, longer pauses, a little lower.</summary>
    Calm,
    /// <summary>Choler: faster and faster, short pauses, a hard fall, strained.</summary>
    Anger,
    /// <summary>Nervus: hurried, higher, rising at the end, trembling, breathy.</summary>
    Fear,
    /// <summary>Melancholia: slow, long pauses, low, falling, creaking and dark.</summary>
    Sadness,
    /// <summary>Laetitia: a little quicker, higher, lifting at the end.</summary>
    Gladness,
    /// <summary>Pudor: slow, long pauses, falling, mostly breath.</summary>
    Shame,
    /// <summary>Voluptas: low and breathy, a slow waver.</summary>
    Craving,
    /// <summary>Constantia: measured, low, firm, a hard fall.</summary>
    Hardening,
    /// <summary>Nausea: slow, low, dark, catching and stumbling.</summary>
    Sickness,
}

/// <summary>
/// An effect heard in a few minds only, each where the persona calls for it, as the stutter is kept for
/// the broken minds (<see cref="MindVoiceDesign.RareMinds"/>). A mind has one at most, a broken mind none.
/// </summary>
public enum RareVoice
{
    None,
    /// <summary>Now and then a word played backwards (<see cref="Colour.Reverse"/>).</summary>
    Backwards,
    /// <summary>One held note, a fifth under it, in stone (<see cref="Colour.Chant"/>).</summary>
    Chant,
    /// <summary>Every clause in another voice, other minds' own (<see cref="VoiceProfile.Voices"/>).</summary>
    ManyVoices,
    /// <summary>A second speaker reading the same words under the voice (<see cref="VoiceProfile.Possessor"/>).</summary>
    Possession,
    /// <summary>A narrow band, hiss, and now and then the tape's warble or drag (<see cref="Colour.Wear"/>).</summary>
    WornTape,
    /// <summary>Heard through earth: muffled, a hollow ring, a small close room.</summary>
    Underground,
    /// <summary>The whole voice its own whisper.</summary>
    WhisperOnly,
}

/// <summary>
/// The voice a mind's persona asks for, worked out from what the mind is: its organs, its morality,
/// how it remembers, what it is drawn to (its row of <see cref="MindAffinities"/>, its temper) and
/// what it is written to feel (its <see cref="ModusMentis.EmotionTriggers"/>). Three things, each a
/// fixed thing like its picture, the same in every run:
///
/// <list type="number">
/// <item><b>A speaker of its own</b> (<see cref="Embedding"/>), written into the model's table of
/// speakers in a row no mind is read by (<see cref="Row"/>). The organs, the morality and the temper
/// place a target on five traits (<see cref="SpeakerSpace"/>): pitch, brightness, pace, liveliness,
/// breath. The nearest few speakers of <see cref="MindVoices.Pool"/> are found and one taken by the
/// mind's id (<see cref="Base"/>); it is pushed away from the average voice as far as the mind is
/// strange (<see cref="Strange"/>), moved the least distance along the five directions that reaches
/// the target, and given a step of its own in none of them, so no two minds share a voice.</item>
/// <item><b>A delivery from its temper</b>: hurried or deliberate, long or short pauses, a pace that
/// drifts as it speaks, a sentence's end falling (a statement made firm) or rising (a plea); a tremor,
/// a creak or a strain where the temper is strong; a breathier voice for what is hidden.</item>
/// <item><b>A standing mood</b> (<see cref="Mood"/>), from what the mind is written to feel and its
/// temper, laid over the delivery as far as it is strong (<see cref="Strength"/>, never under 0.6 of
/// it): a mind that rages is heard angry whatever it says. The mood moves the mind's own speaker
/// too (<see cref="SpeakerShift"/>: brighter and livelier for gladness, darker and slower for
/// sadness), and has the model read it steadier or rougher (<see cref="Noise"/>). Persona, never
/// context: the mood does not follow what is happening. A mind with no clear mood (about a third
/// of them) is heard by its delivery alone.</item>
/// </list>
///
/// <para>Two more from the persona. A mind that is not whole, haunted or seized
/// (<see cref="BrokenMinds"/>), catches on its own words: the stutter and the holes are its alone.
/// A mind of the unearthly, the hidden and the dark is heard further inside the head
/// (<see cref="Inward"/>), the shared bus stronger round it than round the rest.</para>
///
/// <para>Ported from the listening tests it was chosen on (the scripts are gone; the numbers are here).
/// The speaker's step of its own and the choice among the nearest are drawn from the game's hash, so
/// the voices are new draws of the same design, not the very voices of the tests.</para>
/// </summary>
/// <summary>
/// The body behind a mind's voice: the size of its head (<see cref="Formant"/>, the ratio its formants
/// move by with its pitch kept: 1 its own, over 1 smaller, under 1 bigger), a growl under it (a mix,
/// 0 none), an octave over it (a mix, 0 none) and a vibrato (its rate and depth, 0 none).
/// </summary>
public readonly record struct VoiceBody(float Formant, float Growl, float Octave, float VibratoHz, float VibratoMs)
{
    /// <summary>The colours that make it, in the order they are heard: the head first.</summary>
    public IEnumerable<VoiceColour> Colours()
    {
        if (MathF.Abs(Formant - 1) >= 0.005f) yield return new VoiceColour(Colour.Formant, Formant);
        if (Growl > 0) yield return new VoiceColour(Colour.Growl, Growl);
        if (Octave > 0) yield return new VoiceColour(Colour.Layer, 12, Octave);
        if (VibratoHz > 0) yield return new VoiceColour(Colour.Wow, VibratoHz, VibratoMs);
    }

    public override string ToString() =>
        FormattableString.Invariant($"head={Formant:F2}") + (Growl > 0 ? FormattableString.Invariant($",growl={Growl:F2}") : "")
        + (Octave > 0 ? FormattableString.Invariant($",octave={Octave:F2}") : "")
        + (VibratoHz > 0 ? FormattableString.Invariant($",vibrato={VibratoHz:F1}Hz") : "");
}

public sealed class MindVoiceDesign
{
    public string Id { get; }

    /// <summary>Where on the five traits the voice is aimed, in standard deviations of the speakers.</summary>
    public float[] Target { get; }

    /// <summary>How far from the average voice it is pushed: 1 is as far as its base speaker, up to 1.9.</summary>
    public float Strange { get; }

    /// <summary>Semitones the tape moves the voice: the body's size (a beast's organs deep, the spirit's light).</summary>
    public float Size { get; }

    /// <summary>The real speaker its own is made from, and who reads it where the table cannot be written.</summary>
    public int Base { get; }

    /// <summary>The row of the table its own speaker is written into; <see cref="Base"/> when there is none for it.</summary>
    public int Row { get; }

    public VoiceDelivery Delivery { get; }

    /// <summary>What the temper and the mood add to the voice's colours (after the organs'): a tremor, a creak, a strain, a darkening.</summary>
    public IReadOnlyList<VoiceColour> Colours { get; }

    public VoiceMood Mood { get; }

    /// <summary>How much of the mood is heard: 0.6 to 1 (<see cref="MoodStrengthFloor"/>).</summary>
    public float Strength { get; }

    /// <summary>The noise the model reads the voice with: its mood's (<see cref="MoodPreset.Noise"/>), or null for the model's own.</summary>
    public VoiceNoise? Noise => Mood == VoiceMood.None ? null : Presets[Mood].Noise;

    /// <summary>How broken the persona is (<see cref="BrokenMinds"/>): 0 whole, 1 catching, 2 coming apart.</summary>
    public int Broken { get; }

    /// <summary>The rare effect the persona has, if any (<see cref="RareMinds"/>).</summary>
    public RareVoice Rare { get; }

    /// <summary>The body behind the voice: the size of its head, a growl, an octave over it, a vibrato (<see cref="VoiceBody"/>).</summary>
    public VoiceBody Body { get; }

    /// <summary>
    /// How far inside the head the persona sits: the shared bus (<c>Config.Voice.Inner</c>) times
    /// this for this mind. 1 for most; up to <see cref="MaxInward"/> for a mind of the unearthly, the
    /// hidden, the dark, the dead and the sacred.
    /// </summary>
    public float Inward { get; }

    /// <summary>The temper's call for breath (what is hidden, stolen, cared for), 0 to 2.</summary>
    private readonly float _breathTemper;

    private MindVoiceDesign(string id, float[] target, float strange, float size, int @base, int row,
        VoiceDelivery delivery, IReadOnlyList<VoiceColour> colours, VoiceMood mood, float strength, float breathTemper,
        int broken, float inward, RareVoice rare, VoiceBody body)
    {
        Id = id; Target = target; Strange = strange; Size = size; Base = @base; Row = row;
        Delivery = delivery; Colours = colours; Mood = mood; Strength = strength; _breathTemper = breathTemper;
        Broken = broken; Inward = inward; Rare = rare; Body = body;
    }

    /// <summary>Semitones the mood adds to <see cref="Size"/>.</summary>
    public float MoodSemitones => Mood == VoiceMood.None ? 0 : Strength * Presets[Mood].Semitones;

    /// <summary>
    /// How much of the voice is its own whisper, given what the shared bus gives this mind
    /// (<paramref name="bus"/>, from <c>Config.Voice.Inner</c> and <see cref="Inward"/>): more for a
    /// mind of hidden things, and as its mood breathes. Scaled with the bus, so with the bus off it is off.
    /// </summary>
    public float BreathOver(float bus)
    {
        float scale = Math.Min(1f, bus / BusBreathHeard);
        float own = Math.Min(0.42f, bus + 0.12f * _breathTemper * scale);
        if (Mood == VoiceMood.None) return own;
        float full = Math.Min(0.45f, own + Presets[Mood].Breath * scale);
        return Math.Max(0f, own + Strength * (full - own));
    }

    /// <summary>The bus breath the designs were heard over (<c>Config.Voice.Inner</c> 1.75).</summary>
    private const float BusBreathHeard = 0.1925f;

    // ── The design ────────────────────────────────────────────────────────────────────────────

    /// <summary>Each design by mind id, built once for every mind the registry holds.</summary>
    private static readonly Lazy<Dictionary<string, MindVoiceDesign>> All = new(Build);

    /// <summary>
    /// The design of <paramref name="mind"/>: its <see cref="ModusMentis.Likeness"/>'s, so a later
    /// version of a mind (which the registry does not hold) has the first version's speaker, delivery,
    /// mood and rare voice rather than a design of its own with no row.
    /// </summary>
    public static MindVoiceDesign Of(ModusMentis mind)
    {
        mind = mind.Likeness;
        return All.Value.TryGetValue(mind.ModusMentisId, out var d) ? d : Make(mind, row: -1);
    }

    /// <summary>Every mind's design, in the order of their ids.</summary>
    public static IEnumerable<MindVoiceDesign> Every => All.Value.Values.OrderBy(d => d.Id, StringComparer.Ordinal);

    /// <summary>The rows of the table no speaker of <see cref="MindVoices.Pool"/> is in, from the first: one for each mind, in the order of their ids.</summary>
    public static IReadOnlyList<int> FreeRows { get; } = Enumerable.Range(0, SpeakerSpace.Speakers)
        .Where(r => !MindVoices.Pool.Any(p => p.Sid == r)).ToArray();

    private static Dictionary<string, MindVoiceDesign> Build()
    {
        var minds = ModusMentisRegistry.Instance.GetAllModiMentis()
            .OrderBy(m => m.ModusMentisId, StringComparer.Ordinal).ToList();
        var all = new Dictionary<string, MindVoiceDesign>();
        for (int i = 0; i < minds.Count; i++)
            all[minds[i].ModusMentisId] = Make(minds[i], i < FreeRows.Count ? FreeRows[i] : -1);
        return all;
    }

    /// <summary>A number from the mind's id and a purpose, the same in every process (FNV-1a).</summary>
    private static uint H(string id, string what) => Cathedral.Game.MindArt.Minds.Hash(id + "|" + what);

    /// <summary>A number from the id and a purpose, -1 to 1.</summary>
    private static float Hs(string id, string what) => H(id, what) % 2001 / 1000f - 1;

    private static float Clip(float x, float lo, float hi) => Math.Clamp(x, lo, hi);

    private static MindVoiceDesign Make(ModusMentis mind, int row)
    {
        string id = mind.ModusMentisId;
        var temper = MindAffinities.Of(mind);
        // The temper: the aspects' weights as the row lists them, each out of 3. A broad mind's rest
        // is not counted: what it is drawn to above everything is its temper.
        float T(params Aspect[] aspects) => aspects.Sum(a => temper.Lists(a) ? temper[a] : 0) / 3f;
        var moral = mind.MoralLevel;
        var families = mind.Organs.Select(MindVoices.FamilyOf).DefaultIfEmpty(MindVoices.Family.Mind).ToArray();
        float depth = families.Average(f => Depth[f]);

        // ── where the voice is aimed ──
        var z = new float[SpeakerSpace.Traits];
        // Pitch: the organs, deep to high; the morality; the temper. The minds sit low: a dark centre.
        z[(int)Trait.F0] = Clip((depth - 0.5f) * 3f + (moral switch { MoralLevel.Low => -0.5f, MoralLevel.High => 0.3f, _ => 0f })
                                - 0.45f * T(Might, Wrath, Threat, Violence) + 0.5f * T(Mirth, Charm, Plea, Play)
                                - 0.3f * T(Sorrow, Death) + 0.25f * Hs(id, "f0") - 0.9f, -2.6f, 1.4f);
        z[(int)Trait.Centroid] = Clip(-0.6f * T(Dark, Secret, Death, Stealth, Rot, Uncanny, Waste)
                                      + 0.6f * T(Sky, Beauty, Mirth, Candor, Charm)
                                      + (moral switch { MoralLevel.Low => -0.5f, MoralLevel.High => 0.2f, _ => 0f })
                                      - 0.5f + 0.3f * Hs(id, "cen"), -2.2f, 1.6f);
        z[(int)Trait.Dur] = Clip((mind.MemoryType switch { ModusMentisMemoryType.Procedural => -0.6f, ModusMentisMemoryType.Sensory => 0.5f, _ => 0f })
                                 + 0.6f * T(Stillness, Sacred, Sorrow, Measure, Past)
                                 - 0.6f * T(Agility, Hunt, Threat, Theft, Wrath) + 0.3f * Hs(id, "dur"), -2f, 2f);
        z[(int)Trait.Range] = Clip(0.8f * T(Mirth, Charm, Plea, Play, Wrath, Pride, Threat)
                                   - 0.8f * T(Stillness, Sacred, Measure, Letters, Comfort, Secret)
                                   + 0.3f * Hs(id, "range"), -2.2f, 2.2f);
        z[(int)Trait.Breath] = Clip(0.8f * T(Stealth, Secret, Sorrow, Care, Deceit, Comfort)
                                    - 0.6f * T(Might, Wrath, Candor, Pride, Threat)
                                    + 0.3f * Hs(id, "breath"), -2f, 2.2f);
        float strange = Clip(1 + 0.35f * T(Uncanny, Outcast, Death) + 0.15f * T(Secret)
                             + (moral == MoralLevel.Low ? 0.25f : 0f), 1f, 1.9f);
        float size = families.Average(f => SizeOf[f]) + (moral == MoralLevel.Low ? -0.6f : 0f);
        var (mood, strength) = MoodOf(mind, T);

        // The nearest few of the pool to the target (pitch counting most), one of them by the id.
        float Distance(int sid)
        {
            float d = 0;
            for (int k = 0; k < SpeakerSpace.Traits; k++)
            {
                float e = (SpeakerSpace.Z[k][sid] - z[k]) * (k == (int)Trait.F0 ? 1.5f : 1f);
                d += e * e;
            }
            return d;
        }
        var near = MindVoices.Pool.Select(p => p.Sid).OrderBy(Distance).Take(Nearest).ToArray();
        int @base = near[H(id, "base") % near.Length];
        // The mood moves the voice of its own, not the choice of whose it is made from: a mind in a
        // mood is the same person heard in it, and the base stays the one its persona found.
        if (mood != VoiceMood.None)
            for (int k = 0; k < SpeakerSpace.Traits; k++)
                z[k] = Clip(z[k] + strength * SpeakerShift[mood][k], Lo[k], Hi[k]);

        // ── the delivery, from the temper ──
        var delivery = new VoiceDelivery(
            Pace: Clip(1 + 0.07f * (T(Agility, Threat, Wrath, Hunt) - T(Stillness, Sacred, Sorrow, Comfort)), 0.85f, 1.15f),
            Drift: Clip(0.03f * (T(Wrath, Threat) + 0.5f * T(Danger)) - 0.03f * T(Sorrow, Stillness), -0.05f, 0.05f),
            Pause: Clip(1 + 0.6f * T(Stillness, Sacred, Sorrow) + 0.3f * T(Measure, Past) - 0.35f * T(Agility, Threat, Wrath), 0.6f, 2.4f),
            Final: Clip(-1.4f * T(Wrath, Pride, Candor, Threat) - 0.7f * T(Rule) + 1.3f * T(Plea, Charm)
                        + 0.6f * T(Mirth) - 1.6f * T(Sorrow), -3f, 2f));
        var colours = new List<VoiceColour>();
        float tremor = T(Plea, Sorrow) + 0.5f * T(Danger);
        // A tremor at a rate of the mind's own, 4.8 to 7.2 a second: at one rate for all, every
        // trembling mind shook alike.
        float tremorHz = 6f + 1.2f * Hs(id, "tremor");
        if (tremor > 0.6f) colours.Add(new VoiceColour(Colour.Wow, tremorHz, Math.Min(0.9f, 0.35f * tremor)));
        if (T(Sorrow, Death, Past) > 0.6f) colours.Add(new VoiceColour(Colour.Creak, 40, 0.5f, 1));
        float strain = T(Wrath, Threat, Violence);
        if (strain > 0.6f) colours.Add(new VoiceColour(Colour.Drive, 1.5f + 0.4f * strain));
        float breathTemper = Math.Min(2f, T(Stealth, Secret, Deceit, Care));

        // ── the standing mood, laid over the delivery ──
        if (mood != VoiceMood.None)
        {
            var m = Presets[mood];
            float s = strength;
            float Toward(float own, float full) => own + s * (full - own);
            delivery = new VoiceDelivery(
                Pace: Math.Max(MinPace, Toward(delivery.Pace, delivery.Pace * m.Pace)),
                Drift: Toward(delivery.Drift, 0.5f * delivery.Drift + m.Drift),
                Pause: Math.Min(MaxPause, Toward(delivery.Pause, delivery.Pause * m.Pause)),
                Final: Toward(delivery.Final, 0.35f * delivery.Final + m.Final),
                FinalShare: delivery.FinalShare);
            foreach (var c in m.Colours) Merge(colours, Scaled(c, s));
        }

        // ── a broken persona catches on its words ──
        int broken = BrokenMinds.TryGetValue(mind.GetType(), out int b) ? b : 0;
        if (broken == 1) colours.Add(new VoiceColour(Colour.Stutter, 0.08f, 30, 60, 2));
        if (broken >= 2)
        {
            colours.Add(new VoiceColour(Colour.Stutter, 0.12f, 25, 55, 3));
            colours.Add(new VoiceColour(Colour.Dropout, 0.02f));
        }

        // ── how far inside the head ──
        // Not for being broken as well: the stutter sets a broken mind apart, and the two together
        // left Rage a fifth of its words.
        float inward = 1 + Math.Min(MaxInward - 1,
            0.35f * (T(Uncanny) + 0.6f * T(Secret) + 0.5f * T(Dark) + 0.5f * T(Death) + 0.4f * T(Stealth) + 0.3f * T(Sacred)));

        // ── a rare effect, where the persona fits it ──
        var rare = RareMinds.TryGetValue(mind.GetType(), out var rv) ? rv : RareVoice.None;
        switch (rare)
        {
            case RareVoice.Backwards:
                // About one clause in two, a stretch of 0.28 to 0.46 s.
                colours.Add(new VoiceColour(Colour.Reverse, 0.6f, 280, 460));
                break;
            case RareVoice.Chant:
                // One held note (an eighth of its own movement kept, falling two semitones as a psalm
                // tone closes), a fifth under it (organum) and stone; slower, and the sentence's own
                // bend left to the chant's cadence. What the organs lend that doubles or smears the
                // note is cleared in MindVoices.Derive: with it, Vigil kept 0.04 of its words.
                colours.RemoveAll(c => c.Kind is Colour.Wow);
                colours.Insert(0, new VoiceColour(Colour.Chant, 0.12f, 2f));
                colours.Add(new VoiceColour(Colour.Layer, -7, 0.25f));
                colours.Add(new VoiceColour(Colour.Room, 0.4f, 0.3f));
                delivery = delivery with { Pace = delivery.Pace * 0.9f, Pause = Math.Min(MaxPause, delivery.Pause * 1.25f), Final = 0, Drift = 0 };
                break;
            case RareVoice.WornTape:
                colours.Add(new VoiceColour(Colour.Band, 220, 4200));
                colours.Add(new VoiceColour(Colour.Hiss, -40));
                colours.Add(new VoiceColour(Colour.Wear, 0.55f, 1f));
                break;
            case RareVoice.Underground:
                // Muffled, a short hollow ring and a small close room. A long room (0.95) kept 0.06 of
                // the words; this keeps about 0.4.
                colours.Add(new VoiceColour(Colour.LowPass, 2400));
                colours.Add(new VoiceColour(Colour.Comb, 5, 0.3f, 0.2f));
                colours.Add(new VoiceColour(Colour.Room, 0.35f, 0.45f));
                break;
            case RareVoice.WhisperOnly:
                colours.RemoveAll(c => c.Kind is Colour.Whisper or Colour.Drive or Colour.Creak);
                colours.Add(new VoiceColour(Colour.Whisper, 1f));
                break;
        }

        // ── the body behind the voice ──
        // The head: bigger for the beast's organs and the gut's, for might, the wild beasts and appetite;
        // smaller for the spirit's, for mirth and charm, and smallest for what creeps and flies. And a
        // step of its own for every mind, which is what parts two minds the rest made alike. A bigger
        // head costs words (at 0.82 with a growl the prototype's giant kept a fifth of them) and a
        // smaller none, so the floor is near and the ceiling far; nearer still for a broken mind,
        // which loses words to its stutter already.
        float head = families.Average(f => HeadOf[f])
                     - 0.07f * T(Might, Violence) - 0.05f * T(Beasts) - 0.04f * T(Food, Drink)
                     + 0.06f * T(Mirth, Play, Charm, Beauty) + 0.10f * T(Vermin, Birds)
                     + 0.07f * Hs(id, "head");
        float formant = Clip(MathF.Exp(head), broken > 0 ? MinFormantBroken : MinFormant, MaxFormant);
        // A growl under the voice for the strongest strain only (the drive has the rest), less for a
        // broken mind: rage and blood lust lost the most words to it.
        float growl = strain > GrowlFrom ? Math.Min(MaxGrowl, 0.15f + 0.4f * (strain - GrowlFrom)) * (broken > 0 ? 0.7f : 1f) : 0f;
        // A glint an octave over the voice for the fey and the vain, never for a mind broken or rare.
        float fey = T(Uncanny, Beauty, Charm, Sky);
        float octave = broken == 0 && rare == RareVoice.None && fey > OctaveFrom ? Math.Min(0.15f, 0.1f + 0.08f * (fey - OctaveFrom)) : 0f;
        // A vibrato: a quick buzz for what creeps and flies, a slow sway for the charming; a mind that
        // trembles has its tremor already.
        (float hz, float ms) vibrato = (0, 0);
        if (tremor <= 0.6f && rare != RareVoice.Chant)
        {
            if (T(Vermin) > 0.6f) vibrato = (10.5f + Hs(id, "buzz"), 0.3f);
            else if (T(Charm, Plea) > 0.6f) vibrato = (4.5f + 0.5f * Hs(id, "sway"), 0.5f);
        }
        var body = new VoiceBody(formant, growl, octave, vibrato.hz, vibrato.ms);

        return new MindVoiceDesign(id, z, strange, size, @base, row < 0 ? @base : row,
            delivery, colours, mood, strength, breathTemper, broken, inward, rare, body);
    }

    /// <summary>The body's head: no smaller than this, no bigger than that (and no bigger than <see cref="MinFormantBroken"/> for a broken mind).</summary>
    public const float MinFormant = 0.9f, MinFormantBroken = 0.94f, MaxFormant = 1.18f;

    /// <summary>The strain (wrath, violence, threat) a growl needs, and the fey (the uncanny, beauty, charm, the sky) an octave over the voice needs.</summary>
    public const float GrowlFrom = 0.7f, OctaveFrom = 1.1f;

    /// <summary>The most growl a mind is given: at 0.35 with the biggest head, brute force kept a third of its words.</summary>
    public const float MaxGrowl = 0.25f;

    /// <summary>What a family of organs does to the size of the head (the log of the formants' ratio), beside what it does to the pitch (<see cref="SizeOf"/>).</summary>
    private static readonly Dictionary<MindVoices.Family, float> HeadOf = new()
    {
        [MindVoices.Family.Beast] = -0.08f, [MindVoices.Family.Guts] = -0.05f, [MindVoices.Family.Force] = -0.03f,
        [MindVoices.Family.Mind] = 0f, [MindVoices.Family.Senses] = 0.03f, [MindVoices.Family.Spirit] = 0.05f,
    };

    /// <summary>The most <see cref="Inward"/> takes the shared bus: half again.</summary>
    public const float MaxInward = 1.5f;

    /// <summary>Where each trait's target is held, in standard deviations of the speakers: the speakers' own range.</summary>
    private static readonly float[] Lo = { -2.6f, -2.2f, -2f, -2.2f, -2f }, Hi = { 1.4f, 1.6f, 2f, 2.2f, 2.2f };

    /// <summary>
    /// The minds whose persona is not whole, and how far: 1 catches now and then on a word (a grain
    /// of it repeats), 2 catches more and drops out (holes in the voice) as well. The one place these
    /// effects are heard: no organ and no mood lends them, so the stutter means a mind coming apart
    /// and nothing else. By type, never by id.
    /// </summary>
    public static readonly IReadOnlyDictionary<Type, int> BrokenMinds = new Dictionary<Type, int>
    {
        // The feeling arrives first and the reason limps in after: the nerve goes before the words.
        [typeof(DreadModusMentis)] = 2,
        // Burning itself at full rate, past pain and doubt.
        [typeof(RageModusMentis)] = 2,
        // Each blow makes the next more reckless.
        [typeof(BloodLustModusMentis)] = 2,
        // Signs everywhere, absurd four times in five and unnerving the fifth.
        [typeof(SuperstitionModusMentis)] = 1,
        // The world narrowed to the next foot of rock, past dark and past food.
        [typeof(GoldFeverModusMentis)] = 1,
        // The answer arrives in the words it was given in, whether or not it was wanted.
        [typeof(RoteModusMentis)] = 1,
        // A wheeling fury that turns and turns again.
        [typeof(ArmouredWrathModusMentis)] = 1,
    };

    /// <summary>
    /// The minds with a rare effect, each where the persona fits it, and never a broken one: words
    /// backwards for the forbidden, a chant for the liturgical, many voices for the mimic, a second
    /// speaker under the voice for the seers, a worn tape for the keepers of the past, a voice from
    /// under the ground for the minds of the grave, and only a whisper for the hidden. By type.
    /// </summary>
    public static readonly IReadOnlyDictionary<Type, RareVoice> RareMinds = new Dictionary<Type, RareVoice>
    {
        // Reads between the lines of scripture: some of the words go the wrong way.
        [typeof(HeresyModusMentis)] = RareVoice.Backwards,
        // Does not flinch at what answers, and what answers speaks the wrong way round.
        [typeof(ExorcismModusMentis)] = RareVoice.Backwards,
        // A cantor whose voice fills stone.
        [typeof(ChantModusMentis)] = RareVoice.Chant,
        [typeof(LiturgyModusMentis)] = RareVoice.Chant,
        [typeof(HagiographyModusMentis)] = RareVoice.Chant,
        [typeof(VigilModusMentis)] = RareVoice.Chant,
        // An ear and a throat that copy anything.
        [typeof(MimicryModusMentis)] = RareVoice.ManyVoices,
        // Something else sees through them, and speaks with them; a paradox is two voices at once.
        [typeof(ClairvoyanceModusMentis)] = RareVoice.Possession,
        [typeof(MysticismModusMentis)] = RareVoice.Possession,
        [typeof(DreamloreModusMentis)] = RareVoice.Possession,
        // The past, played back off a worn copy.
        [typeof(LineageLoreModusMentis)] = RareVoice.WornTape,
        [typeof(RelicLoreModusMentis)] = RareVoice.WornTape,
        [typeof(ElegyModusMentis)] = RareVoice.WornTape,
        // Both versions of it: the one after the childhood is heard as this one (ModusMentis.Likeness).
        [typeof(ChildhoodReminescenceModusMentis)] = RareVoice.WornTape,
        // Heard from the grave's side of the earth.
        [typeof(GravesightModusMentis)] = RareVoice.Underground,
        [typeof(ObsequiesModusMentis)] = RareVoice.Underground,
        [typeof(SextonryModusMentis)] = RareVoice.Underground,
        [typeof(GraveRobbingModusMentis)] = RareVoice.Underground,
        // Behind every curtain, never louder than a breath.
        [typeof(EavesdroppingModusMentis)] = RareVoice.WhisperOnly,
        [typeof(StealthModusMentis)] = RareVoice.WhisperOnly,
        [typeof(SmugglingModusMentis)] = RareVoice.WhisperOnly,
        [typeof(SneakArtModusMentis)] = RareVoice.WhisperOnly,
    };

    /// <summary>How many of the pool's speakers nearest the target the base is chosen among.</summary>
    private const int Nearest = 5;

    /// <summary>A slow mind, not a stalled one: no mood takes the pace under this or the pauses over that.</summary>
    private const float MinPace = 0.78f, MaxPause = 2.6f;

    /// <summary>How far from the base its own step takes a voice, in no direction the five traits use.</summary>
    private const float OwnStep = 1.4f;

    /// <summary>Where a family of organs puts the pitch target (0 deep to 1 high), and what it does to the tape (semitones): a body's size.</summary>
    private static readonly Dictionary<MindVoices.Family, float> Depth = new()
    {
        [MindVoices.Family.Beast] = 0.10f, [MindVoices.Family.Guts] = 0.22f, [MindVoices.Family.Force] = 0.34f,
        [MindVoices.Family.Mind] = 0.50f, [MindVoices.Family.Senses] = 0.64f, [MindVoices.Family.Spirit] = 0.78f,
    };

    private static readonly Dictionary<MindVoices.Family, float> SizeOf = new()
    {
        [MindVoices.Family.Beast] = -1.6f, [MindVoices.Family.Guts] = -1.0f, [MindVoices.Family.Force] = -0.5f,
        [MindVoices.Family.Mind] = 0f, [MindVoices.Family.Senses] = 0.3f, [MindVoices.Family.Spirit] = 0.8f,
    };

    // ── The mood ─────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// The mood a mind's persona stands in, and how strongly: each mood scored from the temper (the
    /// aspects that lean to it, <see cref="MoodAspects"/>), a little craving and anger for a low mind,
    /// and, for a mind that feels, the humors its emotions produce (0.7 shared among them). The best
    /// above <see cref="MoodFloor"/>, heard from <see cref="MoodStrengthFloor"/> of it (at the floor)
    /// to all of it (a score of 0.8 or more); none below.
    /// </summary>
    public static (VoiceMood Mood, float Strength) MoodOf(ModusMentis mind)
    {
        var temper = MindAffinities.Of(mind);
        return MoodOf(mind, aspects => aspects.Sum(a => temper.Lists(a) ? temper[a] : 0) / 3f);
    }

    private static (VoiceMood, float) MoodOf(ModusMentis mind, Func<Aspect[], float> T)
    {
        var score = new Dictionary<VoiceMood, float>();
        foreach (var (mood, weights) in MoodAspects)
            score[mood] = weights.Sum(w => w.Weight * T(new[] { w.Aspect }));
        if (mind.MoralLevel == MoralLevel.Low)
        {
            score[VoiceMood.Craving] += 0.1f;
            score[VoiceMood.Anger] += 0.05f;
        }
        var felt = mind.EmotionTriggers.Select(t => MoodOfHumor(t.Humor())).Where(m => m != VoiceMood.None).ToList();
        foreach (var m in felt) score[m] += 0.7f / felt.Count;
        var (best, top) = score.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).Select(kv => (kv.Key, kv.Value)).First();
        if (top < MoodFloor) return (VoiceMood.None, 0f);
        return (best, MoodStrengthFloor + (1 - MoodStrengthFloor) * Math.Clamp((top - MoodFloor) / 0.5f, 0f, 1f));
    }

    /// <summary>A mood's score under which a mind has none.</summary>
    public const float MoodFloor = 0.3f;

    /// <summary>
    /// The least of its mood a mind that has one is heard in. At 0.35 a mood barely moved the voice,
    /// and two thirds of the minds in a mood were heard as in none.
    /// </summary>
    public const float MoodStrengthFloor = 0.6f;

    /// <summary>The mood a humor is felt as; none for a humor no emotion produces.</summary>
    public static VoiceMood MoodOfHumor(BodyHumor humor) => humor switch
    {
        ZenHumor => VoiceMood.Calm,
        CholerHumor => VoiceMood.Anger,
        NervusHumor => VoiceMood.Fear,
        MelancholiaHumor => VoiceMood.Sadness,
        LaetitiaHumor => VoiceMood.Gladness,
        PudorHumor => VoiceMood.Shame,
        VoluptasHumor => VoiceMood.Craving,
        ConstantiaHumor => VoiceMood.Hardening,
        NauseaHumor => VoiceMood.Sickness,
        _ => VoiceMood.None,
    };

    /// <summary>What leans a mind to each mood: an aspect of its temper and its weight, a point of the aspect out of 3.</summary>
    public static readonly IReadOnlyDictionary<VoiceMood, (Aspect Aspect, float Weight)[]> MoodAspects =
        new Dictionary<VoiceMood, (Aspect, float)[]>
        {
            [VoiceMood.Anger] = new[] { (Wrath, 1.0f), (Violence, 0.5f), (Threat, 0.4f), (War, 0.2f), (Pride, 0.2f) },
            [VoiceMood.Fear] = new[] { (Stealth, 0.5f), (Uncanny, 0.45f), (Outcast, 0.3f), (Dark, 0.3f), (Plea, 0.2f) },
            [VoiceMood.Sadness] = new[] { (Sorrow, 1.0f), (Death, 0.6f), (Past, 0.35f), (Rot, 0.15f) },
            [VoiceMood.Shame] = new[] { (Plea, 0.6f), (Outcast, 0.45f) },
            [VoiceMood.Gladness] = new[] { (Mirth, 1.0f), (Play, 0.8f), (Charm, 0.5f), (Beauty, 0.35f), (Drink, 0.25f) },
            [VoiceMood.Craving] = new[] { (Wealth, 0.5f), (Theft, 0.5f), (Drink, 0.3f), (Food, 0.2f), (Trade, 0.2f) },
            [VoiceMood.Hardening] = new[] { (Threat, 0.35f), (Rule, 0.45f), (Might, 0.3f), (Candor, 0.3f), (Measure, 0.25f), (Pride, 0.25f), (Stone, 0.15f), (Metal, 0.15f) },
            [VoiceMood.Sickness] = new[] { (Rot, 0.7f), (Vermin, 0.5f), (Fungi, 0.4f) },
            [VoiceMood.Calm] = new[] { (Stillness, 0.9f), (Sacred, 0.6f), (Comfort, 0.45f), (Letters, 0.25f), (Care, 0.2f), (Water, 0.15f) },
        };

    /// <summary>
    /// A mood at its full: the delivery's pace and pauses times these, its drift half its own plus
    /// this, a third of its fall plus this, the tape moved, breath added, colours, and the noise the
    /// model reads it with.
    /// </summary>
    public sealed record MoodPreset(float Pace, float Pause, float Drift, float Final, float Semitones, float Breath,
        VoiceColour[] Colours, VoiceNoise? Noise);

    private static VoiceColour C(Colour k, float a = 0, float b = 0, float c = 0, float d = 0) => new(k, a, b, c, d);

    /// <summary>
    /// The noises the moods are read with, three so the copies of the model stay three (about 120 MB
    /// each). Steady: the voice held level, each sound its set length. Rough: livelier than the
    /// model's own, uneven. Halting: as rough, and the lengths of the sounds wandering further.
    /// </summary>
    public static readonly VoiceNoise Steady = new(0.33f, 0.4f), Rough = new(0.9f, 1.0f), Halting = new(0.8f, 1.2f);

    /// <summary>
    /// The moods at their full. Chosen by ear and measured on a test line read through each and on 19
    /// minds (December 2026): the moods came out a third more distinct from each other than the first
    /// table (likeness 0.56 to 0.38) for as many words heard; a mood moves the pitch about 4.5
    /// semitones where the first moved it one. Each colour is scaled with the mood's strength
    /// (<see cref="Scaled"/>). No mood stutters: that is a broken mind's (<see cref="BrokenMinds"/>).
    /// Gladness reads with the model's own noise and no chorus: with the rough noise and a chorus of two
    /// the glad minds lost a quarter of their words (0.77 to 0.57 heard, 13 minds read twice); without
    /// them 0.73, and still higher, brighter and quicker.
    /// </summary>
    public static readonly IReadOnlyDictionary<VoiceMood, MoodPreset> Presets = new Dictionary<VoiceMood, MoodPreset>
    {
        [VoiceMood.Calm] = new(0.84f, 2.1f, -0.01f, -1.0f, -1.0f, 0.06f, new[] { C(Colour.LowPass, 6000) }, Steady),
        [VoiceMood.Anger] = new(1.25f, 0.35f, 0.05f, -3.0f, 1.2f, -0.08f, new[] { C(Colour.Drive, 4.0f), C(Colour.Crush, 8, 1) }, Rough),
        [VoiceMood.Fear] = new(1.28f, 0.6f, 0.06f, 2.5f, 2.0f, 0.12f, new[] { C(Colour.Wow, 7.5f, 1.5f) }, Halting),
        [VoiceMood.Sadness] = new(0.76f, 2.6f, -0.05f, -3.5f, -2.5f, 0.15f,
            new[] { C(Colour.Creak, 40, 0.9f, 1), C(Colour.LowPass, 2200), C(Colour.Wow, 1.5f, 0.6f) }, Steady),
        [VoiceMood.Gladness] = new(1.12f, 0.8f, 0.01f, 1.6f, 2.2f, -0.03f, Array.Empty<VoiceColour>(), null),
        [VoiceMood.Shame] = new(0.85f, 2.3f, -0.04f, -2.2f, -1.0f, 0.4f, new[] { C(Colour.Whisper, 0.35f), C(Colour.LowPass, 3500) }, Halting),
        [VoiceMood.Craving] = new(0.9f, 1.5f, 0.03f, -1.0f, -1.5f, 0.25f, new[] { C(Colour.Wow, 3.0f, 0.9f), C(Colour.Whisper, 0.2f) }, Rough),
        [VoiceMood.Hardening] = new(0.92f, 1.2f, 0f, -2.5f, -2.2f, -0.12f,
            new[] { C(Colour.Drive, 2.2f), C(Colour.Band, 180, 3800), C(Colour.Comb, 4, 0.4f, 0.25f) }, Steady),
        [VoiceMood.Sickness] = new(0.82f, 1.9f, -0.05f, -2.5f, -1.5f, 0.2f,
            new[] { C(Colour.Creak, 40, 0.8f, 0), C(Colour.LowPass, 2600), C(Colour.Wow, 2.2f, 0.9f) }, Halting),
    };

    /// <summary>
    /// Where a mood at its full moves the mind's own speaker on the five traits (pitch, brightness,
    /// pace, liveliness, breath), in standard deviations of the speakers; times its strength, held to
    /// the speakers' range. Applied after the base is chosen, so the person stays the same. Fear's is
    /// small: higher and breathier still, it was heard as a whisper nobody could follow.
    /// </summary>
    public static readonly IReadOnlyDictionary<VoiceMood, float[]> SpeakerShift = new Dictionary<VoiceMood, float[]>
    {
        [VoiceMood.Calm] = new[] { -0.4f, -0.3f, 0.6f, -0.9f, 0.3f },
        [VoiceMood.Anger] = new[] { 0.4f, 1.0f, -0.8f, 1.2f, -1.0f },
        [VoiceMood.Fear] = new[] { 0.7f, 0.3f, -0.4f, 0.4f, 0.5f },
        [VoiceMood.Sadness] = new[] { -0.6f, -0.9f, 1.1f, -1.2f, 0.8f },
        [VoiceMood.Gladness] = new[] { 0.7f, 0.9f, -0.4f, 1.3f, -0.4f },
        [VoiceMood.Shame] = new[] { -0.3f, -0.7f, 0.6f, -0.9f, 1.3f },
        [VoiceMood.Craving] = new[] { -0.5f, -0.4f, 0.6f, 0.5f, 0.8f },
        [VoiceMood.Hardening] = new[] { -0.9f, 0.2f, 0.2f, -1.1f, -0.9f },
        [VoiceMood.Sickness] = new[] { -0.4f, -1.0f, 0.9f, -0.7f, 0.9f },
    };

    /// <summary>A mood's colour at <paramref name="s"/> of its strength.</summary>
    private static VoiceColour Scaled(VoiceColour c, float s) => c.Kind switch
    {
        Colour.Wow => c with { B = c.B * s },
        Colour.Drive => c with { A = 1 + (c.A - 1) * s },
        Colour.Creak => c with { B = c.B * s },
        Colour.LowPass => c with { A = LogToward(12000, c.A, s) },
        Colour.Stutter => c with { A = c.A * s },
        Colour.Whisper => c with { A = c.A * s },
        Colour.Legion => c with { B = c.B * s },
        Colour.Comb => c with { C = c.C * s },
        Colour.Crush => c with { A = 16 + (c.A - 16) * s },
        Colour.Band => c with { A = LogToward(60, c.A, s), B = LogToward(12000, c.B, s) },
        _ => c,
    };

    /// <summary>From <paramref name="from"/> to <paramref name="to"/> on a log scale, <paramref name="s"/> of the way (a frequency).</summary>
    private static float LogToward(float from, float to, float s) => MathF.Exp(MathF.Log(from) + s * (MathF.Log(to) - MathF.Log(from)));

    /// <summary>A mood's colour into the temper's: one of each kind, the stronger (the darker, for a low pass).</summary>
    private static void Merge(List<VoiceColour> colours, VoiceColour c)
    {
        int i = colours.FindIndex(x => x.Kind == c.Kind);
        if (i < 0) { colours.Add(c); return; }
        var same = colours[i];
        colours[i] = c.Kind switch
        {
            Colour.Drive => same with { A = Math.Max(same.A, c.A) },
            Colour.Wow or Colour.Creak => same with { B = Math.Max(same.B, c.B) },
            Colour.LowPass => same with { A = Math.Min(same.A, c.A) },
            Colour.Whisper => same with { A = Math.Max(same.A, c.A) },
            Colour.Legion => same with { B = Math.Max(same.B, c.B) },
            Colour.Comb => same with { C = Math.Max(same.C, c.C) },
            Colour.Crush => same with { A = Math.Min(same.A, c.A) },
            Colour.Band => same with { A = Math.Max(same.A, c.A), B = Math.Min(same.B, c.B) },
            _ => same,
        };
    }

    // ── The speaker of its own ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Every mind's own speaker, from the table as the model ships it (<paramref name="table"/>); with no
    /// table, only which row stands for which base (the numbers left empty).
    /// </summary>
    public static IReadOnlyList<DesignedSpeaker> Speakers(float[][]? table)
    {
        var designs = Every.Where(d => d.Row != d.Base).ToList();
        if (table == null) return designs.Select(d => new DesignedSpeaker(d.Row, Array.Empty<float>(), d.Base)).ToList();
        if (table.Length != SpeakerSpace.Speakers || table[0].Length != SpeakerSpace.Width)
            throw new ArgumentException($"a table of {table.Length}x{table[0].Length}, not the {SpeakerSpace.Speakers}x{SpeakerSpace.Width} the speaker space was fitted on");
        int n = SpeakerSpace.Width;
        var mu = new double[n];
        foreach (var row in table)
            for (int j = 0; j < n; j++) mu[j] += row[j];
        for (int j = 0; j < n; j++) mu[j] /= table.Length;
        // A unit of movement along a trait's direction moves the trait by its gain: Wm, one row a trait.
        var wm = new double[SpeakerSpace.Traits][];
        for (int k = 0; k < SpeakerSpace.Traits; k++)
            wm[k] = SpeakerSpace.Direction[k].Select(v => (double)v * SpeakerSpace.Gain[k]).ToArray();
        var gram = new double[SpeakerSpace.Traits, SpeakerSpace.Traits];
        for (int a = 0; a < SpeakerSpace.Traits; a++)
            for (int b = 0; b < SpeakerSpace.Traits; b++) gram[a, b] = Dot(wm[a], wm[b]);
        var basis = Orthonormal(wm);
        return designs.Select(d => new DesignedSpeaker(d.Row, d.Embed(table, mu, wm, gram, basis), d.Base)).ToList();
    }

    private float[] Embed(float[][] table, double[] mu, double[][] wm, double[,] gram, double[][] basis)
    {
        int n = mu.Length, t = SpeakerSpace.Traits;
        var b = table[Base];
        // Away from the average voice, as strange as the mind is.
        var x = new double[n];
        for (int j = 0; j < n; j++) x[j] = mu[j] + Strange * (b[j] - mu[j]);
        // Where that is on the traits, and the least move that reaches the target on all five.
        var dz = new double[t];
        for (int k = 0; k < t; k++)
        {
            double now = SpeakerSpace.Z[k][Base];
            for (int j = 0; j < n; j++) now += wm[k][j] * (x[j] - b[j]);
            dz[k] = Target[k] - now;
        }
        var c = Solve(gram, dz);
        for (int k = 0; k < t; k++)
            for (int j = 0; j < n; j++) x[j] += wm[k][j] * c[k];
        // A step of its own, in no direction the traits use.
        var rng = new VoiceDsp.Gauss(H(Id, "own"));
        var v = new double[n];
        for (int j = 0; j < n; j++) v[j] = rng.Next();
        foreach (var q in basis)
        {
            double p = Dot(v, q);
            for (int j = 0; j < n; j++) v[j] -= p * q[j];
        }
        double norm = Math.Sqrt(Dot(v, v));
        var row = new float[n];
        for (int j = 0; j < n; j++) row[j] = (float)(x[j] + OwnStep * v[j] / norm);
        return row;
    }

    private static double Dot(double[] a, double[] b)
    {
        double s = 0;
        for (int i = 0; i < a.Length; i++) s += a[i] * b[i];
        return s;
    }

    /// <summary>An orthonormal basis of the rows (Gram-Schmidt, twice for its rounding).</summary>
    private static double[][] Orthonormal(double[][] rows)
    {
        var basis = new List<double[]>();
        foreach (var r in rows)
        {
            var v = (double[])r.Clone();
            for (int pass = 0; pass < 2; pass++)
                foreach (var q in basis)
                {
                    double p = Dot(v, q);
                    for (int j = 0; j < v.Length; j++) v[j] -= p * q[j];
                }
            double norm = Math.Sqrt(Dot(v, v));
            for (int j = 0; j < v.Length; j++) v[j] /= norm;
            basis.Add(v);
        }
        return basis.ToArray();
    }

    /// <summary><paramref name="a"/> x = <paramref name="b"/>, by elimination with partial pivoting.</summary>
    private static double[] Solve(double[,] a, double[] b)
    {
        int n = b.Length;
        var m = (double[,])a.Clone();
        var x = (double[])b.Clone();
        for (int col = 0; col < n; col++)
        {
            int piv = col;
            for (int r = col + 1; r < n; r++) if (Math.Abs(m[r, col]) > Math.Abs(m[piv, col])) piv = r;
            if (piv != col)
            {
                for (int k = 0; k < n; k++) (m[col, k], m[piv, k]) = (m[piv, k], m[col, k]);
                (x[col], x[piv]) = (x[piv], x[col]);
            }
            for (int r = col + 1; r < n; r++)
            {
                double f = m[r, col] / m[col, col];
                for (int k = col; k < n; k++) m[r, k] -= f * m[col, k];
                x[r] -= f * x[col];
            }
        }
        for (int r = n - 1; r >= 0; r--)
        {
            for (int k = r + 1; k < n; k++) x[r] -= m[r, k] * x[k];
            x[r] /= m[r, r];
        }
        return x;
    }
}
