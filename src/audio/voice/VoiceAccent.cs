using System.Collections.Generic;

namespace Cathedral.Audio.Voice;

/// <summary>
/// How a voice sounds its words before the model reads them: one of espeak's own English voices for
/// the vowels, the r and the stress (<see cref="Base"/>, its file under <c>espeak-ng-data/lang</c>,
/// "gmw/en-GB-x-rp"), and sound changes over it (<see cref="Rules"/>, espeak's own <c>replace</c>
/// lines: "00 D d" says every "th" of "this" as a "d", "01 d t" a "d" that ends a word as a "t").
/// The speaker stays whoever the voice is: an accent changes the sounds, not the person.
///
/// <para>Built by the game for a people of the world (<c>PeopleAccents</c>); null on a profile is
/// the model's own American English, which every mind speaks.</para>
/// </summary>
/// <param name="Id">What it is called in the log and in <c>inspect voice</c>: its base and its changes.</param>
public sealed record VoiceAccent(string Id, string Base, IReadOnlyList<string> Rules)
{
    /// <summary>The voice every mind speaks with, and anybody with no accent: espeak's American English.</summary>
    public const string PlainBase = "gmw/en-US";
}
