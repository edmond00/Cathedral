using System;

namespace Cathedral.Game.Npc.Naming;

/// <summary>
/// Facade for procedural NPC names. Callers seed a <see cref="Random"/> deterministically per NPC
/// (see <c>NamedNpcArchetype.Spawn</c>) and ask for a human or beast name.
/// </summary>
public static class NameGenerator
{
    /// <summary>
    /// Full human name: a fantasy first name plus an optional byname/surname. When the last-name
    /// generator rolls "no surname", the result is just the first name.
    /// </summary>
    public static string GenerateHuman(bool male, Random rng)
    {
        string first = FirstNameGenerator.Generate(male, rng);
        string last  = LastNameGenerator.Generate(rng);
        return last.Length == 0 ? first : $"{first} {last}";
    }

    /// <summary>
    /// A human name in the way <paramref name="people"/> names its own (see
    /// <see cref="FirstNameGenerator.Generate(bool, Random, Cathedral.Game.Narrative.People)"/>); with no
    /// people, as <see cref="GenerateHuman(bool, Random)"/>. The byname is everybody's.
    /// </summary>
    public static string GenerateHuman(bool male, Random rng, Cathedral.Game.Narrative.People? people)
    {
        if (people == null) return GenerateHuman(male, rng);
        string first = FirstNameGenerator.Generate(male, rng, people);
        string last  = LastNameGenerator.Generate(rng);
        return last.Length == 0 ? first : $"{first} {last}";
    }

    /// <summary>Descriptive beast name — an adjective glued to a beast noun (Sharptooth, Greyfur).</summary>
    public static string GenerateBeast(Random rng)
        => BeastNameData.Adjectives[rng.Next(BeastNameData.Adjectives.Length)]
         + BeastNameData.Nouns[rng.Next(BeastNameData.Nouns.Length)];

    /// <summary>Descriptive great-reptile name, built as the beast's is (Mudjaw, Stonehorn).</summary>
    public static string GenerateReptile(Random rng)
        => ReptileNameData.Adjectives[rng.Next(ReptileNameData.Adjectives.Length)]
         + ReptileNameData.Nouns[rng.Next(ReptileNameData.Nouns.Length)];
}
