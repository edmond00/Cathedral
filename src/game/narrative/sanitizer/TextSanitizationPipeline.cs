using System;
using System.Collections.Generic;

namespace Cathedral.Game.Narrative.Sanitizer;

/// <summary>
/// What every text the model writes goes through before it is shown or said: the forbidden words
/// replaced in place by words of the world (<see cref="ForbiddenWordsDictionary"/>). Synchronous and
/// cheap, so a text is put through it a clause at a time as it streams (see
/// <see cref="NarrationClauses"/>), each clause on to the screen and the voice at once.
///
/// <para><b>There is no judge any more.</b> This used to be three layers: the dictionary, then two
/// detectors (Catalyst's WikiNER for real-world names, a Spotter over a list of anachronisms) whose
/// hits sent the whole text back to the model in a slot of its own to be rewritten. The rewrite cost
/// a second request on every text that tripped a detector, could only run once the text was whole,
/// and so held up everything behind it — a text could not be shown or said before it was. The
/// dictionary alone decides now: a word the model reaches for that the list does not know is added
/// to it (generate narration with the shipped model and read it through
/// <c>--forbidden-words-scan</c>; the log line below says what was replaced in play).</para>
/// </summary>
public static class TextSanitizationPipeline
{
    /// <summary>
    /// <paramref name="text"/> with every forbidden word replaced. <paramref name="sourceVocabulary"/>
    /// holds the words the request itself supplied (see <see cref="SourceVocabulary"/>): a name the
    /// game handed the model is kept. <paramref name="log"/> off for a text put through again as it
    /// grows (a clause at a time), which would say the same replacement once a clause.
    /// </summary>
    public static string Sanitize(string text, IReadOnlySet<string>? sourceVocabulary = null, bool log = true)
    {
        if (string.IsNullOrWhiteSpace(text))
            return text;
        string layered = ForbiddenWordsDictionary.Apply(text, sourceVocabulary);
        // Logged, so a playtest's log says which words the model reached for.
        if (log && layered != text)
            Console.WriteLine("TextSanitizationPipeline: Layer 1 replaced [" +
                string.Join(", ", ForbiddenWordsDictionary.FindForms(text, sourceVocabulary)) + "]");
        return layered;
    }
}
