using Cathedral.Game.Narrative;

namespace Cathedral.Game.Npc.Traits;

/// <summary>
/// What a trait makes a person's voice sound like when they speak (<c>NpcVoices</c>): the mood it
/// stands them in and how much, and a push of the speaker they are read with on the five traits of
/// <c>SpeakerSpace</c>, in deviations of the pool of plain speakers. A person's traits are summed; the
/// strongest mood is heard, if it is strong enough.
/// </summary>
/// <remarks>
/// A global trait with no voice says nothing of it (a missing finger is not heard). An archetype's
/// own trait with none is heard through the minds it grants, at a third of their strength: a trade
/// is mostly calm.
/// </remarks>
/// <param name="Mood">The mood the trait stands the voice in, or <see cref="VoiceMood.None"/>.</param>
/// <param name="Weight">How much: 1 a whole mood on its own, under 0.4 heard only beside another.</param>
public sealed record TraitVoice(VoiceMood Mood = VoiceMood.None, float Weight = 0f)
{
    /// <summary>Higher (+) or lower (−) pitch.</summary>
    public float Pitch { get; init; }

    /// <summary>Brighter (+) or darker (−).</summary>
    public float Brightness { get; init; }

    /// <summary>Slower (+) or quicker (−) speech.</summary>
    public float Length { get; init; }

    /// <summary>More (+) or less (−) movement of the pitch.</summary>
    public float Liveliness { get; init; }

    /// <summary>Breathier (+) or cleaner (−).</summary>
    public float Breath { get; init; }

    /// <summary>The push on the five traits, in <c>SpeakerSpace</c>'s order.</summary>
    public float[] Push => new[] { Pitch, Brightness, Length, Liveliness, Breath };
}
