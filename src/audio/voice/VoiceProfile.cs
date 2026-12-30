using System;
using System.Collections.Generic;

namespace Cathedral.Audio.Voice;

/// <summary>What a voice's colour does to it: one of the small effects a mind's organs lend it.</summary>
public enum Colour
{
    /// <summary>Strained: soft clipping. A = drive.</summary>
    Drive,
    /// <summary>A narrowed band. A = low edge, B = high edge (Hz).</summary>
    Band,
    /// <summary>Muffled. A = cut-off (Hz).</summary>
    LowPass,
    /// <summary>A short resonant delay: down a pipe, inside a helm. A = ms, B = feedback, C = mix.</summary>
    Comb,
    /// <summary>A beat in the level: a stride, a heart. A = rate (Hz), B = depth, C = sharpness.</summary>
    Pulse,
    /// <summary>The pitch slowly unsteady, as a stretched tape. A = rate (Hz), B = depth (ms).</summary>
    Wow,
    /// <summary>Several slightly detuned, slightly late copies. A = voices, B = cents, C = spread (ms).</summary>
    Legion,
    /// <summary>The whispered double mixed into the voice itself. A = mix.</summary>
    Whisper,
    /// <summary>Irregular glottal pulses, strongest as the voice fades: a croak. A = rate, B = depth, C = 1 at the ends only.</summary>
    Creak,
    /// <summary>A few dark repeats of the thought. A = ms, B = repeats, C = feedback, D = mix.</summary>
    Taps,
    /// <summary>A double an interval under or over the voice. A = semitones, B = mix.</summary>
    Layer,
    /// <summary>Fewer bits and a held sample. A = bits, B = hold.</summary>
    Crush,
    /// <summary>A worn cylinder's hiss. A = level (dB).</summary>
    Hiss,
    /// <summary>Now and then a grain repeats, as if the thought caught on itself. A = chance, B and C = grain ms, D = most repeats.</summary>
    Stutter,
    /// <summary>Short holes and crushed bursts. A = chance a block.</summary>
    Dropout,
    /// <summary>A room round the voice. A = size, B = mix.</summary>
    Room,
    /// <summary>The voice arriving out of its own echo. A = size, B = mix.</summary>
    Swell,
    /// <summary>A whispered copy ahead of the voice: the thought before the words. A = lead (ms), B = mix.</summary>
    Forethought,
    /// <summary>Now and then a word played backwards. A = chance a clause, B and C = the stretch's ms.</summary>
    Reverse,
    /// <summary>The pitch held on one note, as chanted. A = share of its own movement kept, B = semitones the cadence falls at the end.</summary>
    Chant,
    /// <summary>A worn tape's faults: a warble or a drag. A = chance a clause, B = depth (1 the usual).</summary>
    Wear,
    /// <summary>The size of the head and not the note: the formants moved, the pitch kept. A = ratio (over 1 a smaller head, under 1 a bigger).</summary>
    Formant,
    /// <summary>A rough throat an octave under the voice, its level torn by noise: a growl, not the clean double of <see cref="Layer"/>. A = mix.</summary>
    Growl,
}

/// <summary>One colour and its settings (see each <see cref="Colour"/> for what A to D are).</summary>
public readonly record struct VoiceColour(Colour Kind, float A = 0, float B = 0, float C = 0, float D = 0);

/// <summary>
/// The randomness the model reads with: <see cref="Scale"/> how much the voice wanders from its
/// plain reading (its life), <see cref="Width"/> how much the length of each sound wanders (a halting
/// or a level gait). The model's own, <see cref="Piper"/>, is what a voice with none asked for reads
/// with. A setting is a whole loaded copy of the model (<c>VoiceModel</c>), so the game keeps to a few.
/// </summary>
public readonly record struct VoiceNoise(float Scale, float Width)
{
    /// <summary>Piper's own: what the model was trained to be read with.</summary>
    public static readonly VoiceNoise Piper = new(0.667f, 0.8f);
}

/// <summary>
/// Everything that makes one voice: which speaker of the model reads, how fast, how far the tape
/// moves its pitch, the colours of its organs, and how the shared inner-voice bus sits round it.
/// Built by the game from a mind (<c>MindVoices.For</c>) or a person (<c>NpcVoices.For</c>); the
/// audio side knows nothing of either.
///
/// <para>The bus: <see cref="Near"/> tones the voice as heard from inside the skull; a whispered
/// double (<see cref="WhisperMix"/>), a thought-echo (<see cref="EchoMix"/>) and a small closed space
/// (<see cref="SkullMix"/>) lie round it, each sinking while the voice speaks by its own duck
/// (<see cref="WhisperDuck"/>, <see cref="Duck"/> for the echo, <see cref="SkullDuck"/>) and
/// blooming in its pauses. Three more are heard on one speaker as well as on two:
/// <see cref="Breath"/>, how much of the voice itself is its own whisper (a thought is half
/// breathed); <see cref="Swell"/>, the room played backwards, rising into each word before it is
/// said; <see cref="Ghost"/>, the voice an octave down, dark and faint, under it.</para>
///
/// <para><see cref="Delivery"/> is how the voice says a phrase: its pace, its pauses, how it drifts
/// from clause to clause and how a sentence's last words bend. None is the model's own way.</para>
///
/// <para><see cref="Noise"/> is how the model reads it: steadier, rougher or more halting than its
/// own (<see cref="VoiceNoise"/>). Null is the model's own.</para>
///
/// <para>Two rare voices read with more than one speaker. <see cref="Voices"/> are the speakers that
/// take a phrase in turn, each with the semitones its tape adds (clause <i>n</i> is read by
/// <c>Voices[n % count]</c>); null or empty is <see cref="Speaker"/> alone. <see cref="Possessor"/>
/// is a second speaker reading every phrase again under the voice, a little slower and a little
/// ahead of it, moved <see cref="PossessorSemitones"/> and mixed at <see cref="PossessorMix"/> of
/// the voice's own loudness; -1 is none.</para>
///
/// <para><see cref="Clause"/> is which clause of a text this reading is, set by
/// <c>Voices.Read</c>: the colours that draw where they strike (stutter, dropout, reverse, wear)
/// draw afresh in each clause from it, or every clause would stumble in the same places.</para>
///
/// <para><see cref="Accent"/> is how the words are sounded before the model reads them: a person's
/// people's accent (<see cref="VoiceAccent"/>). Null is the model's own English, a mind's.</para>
///
/// <para><see cref="Space"/> puts the voice outside the head: somebody of the place speaking, heard in
/// a room beside the listener (<see cref="OuterVoice"/>) and never through the inner bus, whose
/// settings above it leaves unread. Null is a mind's voice, inside the head.</para>
/// </summary>
public sealed record VoiceProfile(
    int Speaker,
    float Speed,
    float Semitones,
    IReadOnlyList<VoiceColour> Colours,
    float EchoMs,
    float EchoMsRight,
    float EchoFeedback,
    float EchoMix,
    float SkullSize,
    float SkullMix,
    float WhisperMix,
    float Duck,
    uint Seed,
    float Near = 0,
    float WhisperDuck = 0.8f,
    float SkullDuck = 0.8f,
    float Breath = 0,
    float Swell = 0,
    float Ghost = 0,
    VoiceDelivery? Delivery = null,
    VoiceNoise? Noise = null,
    IReadOnlyList<(int Speaker, float Semitones)>? Voices = null,
    int Possessor = -1,
    float PossessorSemitones = 0,
    float PossessorMix = 0,
    int Clause = 0,
    VoiceSpace? Space = null,
    VoiceAccent? Accent = null);

/// <summary>
/// How a voice says what it says, beside who says it: the game gives each mind one from its temper
/// and its standing mood (<c>MindVoiceDesign</c>).
/// </summary>
/// <param name="Pace">The reading's speed, times the profile's (1 is the profile's own).</param>
/// <param name="Drift">How the pace moves from one clause of a text to the next, as a share a clause:
/// a mind that hurries as it goes (anger) above 0, one that slows (sorrow) below. Held between
/// <see cref="DriftFloor"/> and <see cref="DriftCeiling"/>, so a long text does not run away.</param>
/// <param name="Pause">The pauses between phrases and after a clause, times their usual length.</param>
/// <param name="Final">Semitones the last words of a sentence bend by: a fall below 0 (a statement
/// made firm), a rise above (a plea, a fright). A clause that ends on a comma or a dash bends by
/// <see cref="OpenShare"/> of it.</param>
/// <param name="FinalShare">How much of a phrase's end the bend takes.</param>
public sealed record VoiceDelivery(float Pace = 1, float Drift = 0, float Pause = 1, float Final = 0, float FinalShare = 0.35f)
{
    /// <summary>The share of <see cref="Final"/> a phrase gets that does not end a sentence.</summary>
    public const float OpenShare = 0.4f;

    /// <summary>The bounds of the pace a drift may reach, as a share of the voice's own.</summary>
    public const float DriftFloor = 0.8f, DriftCeiling = 1.25f;

    /// <summary>The pace of the phrase <paramref name="index"/> phrases into a text.</summary>
    public float PaceAt(int index) => Pace * Math.Clamp(1 + Drift * index, DriftFloor, DriftCeiling);
}
