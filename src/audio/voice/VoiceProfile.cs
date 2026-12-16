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
}

/// <summary>One colour and its settings (see each <see cref="Colour"/> for what A to D are).</summary>
public readonly record struct VoiceColour(Colour Kind, float A = 0, float B = 0, float C = 0, float D = 0);

/// <summary>
/// Everything that makes one voice: which speaker of the model reads, how fast, how far the tape
/// moves its pitch, the colours of its organs, and how the shared inner-voice bus sits round it.
/// Built by the game from a mind (<c>MindVoices.For</c>); the audio side knows nothing of minds.
///
/// <para>The bus: <see cref="Near"/> tones the voice as heard from inside the skull; a whispered
/// double (<see cref="WhisperMix"/>), a thought-echo (<see cref="EchoMix"/>) and a small closed space
/// (<see cref="SkullMix"/>) lie round it, each sinking while the voice speaks by its own duck
/// (<see cref="WhisperDuck"/>, <see cref="Duck"/> for the echo, <see cref="SkullDuck"/>) and
/// blooming in its pauses. Three more are heard on one speaker as well as on two:
/// <see cref="Breath"/>, how much of the voice itself is its own whisper (a thought is half
/// breathed); <see cref="Swell"/>, the room played backwards, rising into each word before it is
/// said; <see cref="Ghost"/>, the voice an octave down, dark and faint, under it.</para>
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
    float Ghost = 0);
