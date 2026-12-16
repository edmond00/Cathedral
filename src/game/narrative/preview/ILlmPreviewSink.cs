namespace Cathedral.Game.Narrative.Preview;

/// <summary>
/// Receives streaming output from a single persona rewrite: the raw token deltas as they arrive,
/// then the final fully-sanitized text once generation completes.
///
/// This is the seam the LLM/rewriter layers depend on — kept deliberately minimal so
/// <see cref="PersonaRewriter"/> and <see cref="Cathedral.LLM.LlamaServerManager"/> know nothing
/// about the UI-facing preview session. <c>PreviewPart</c> (see <c>LlmPreviewSession</c>) implements it.
/// </summary>
public interface ILlmPreviewSink
{
    /// <summary>Called for each raw token delta as it streams from the model.</summary>
    void OnToken(string rawToken);

    /// <summary>
    /// Declares the words this request handed the model (see
    /// <see cref="Cathedral.Game.Narrative.Sanitizer.SourceVocabulary"/>), so the words streamed live
    /// are replaced exactly as the final text's are: a game-authored name is kept.
    /// <para>Optional: sinks that replace nothing need not implement it.</para>
    /// </summary>
    void OnSourceVocabulary(System.Collections.Generic.IReadOnlySet<string>? vocabulary) { }

    /// <summary>
    /// Declares the voice the final text will be rewritten into (see
    /// <see cref="Cathedral.Game.Narrative.Sanitizer.PersonaFlavour"/>), so the streamed words are the
    /// ones the finished text holds rather than changing under the player's eyes when it lands.
    /// <para>Optional, like <see cref="OnSourceVocabulary"/>.</para>
    /// </summary>
    void OnFlavour(Cathedral.Game.Narrative.Sanitizer.PersonaFlavour? flavour) { }

    /// <summary>
    /// Called with each clause of the text as soon as the model has written it to its comma or full
    /// stop, put through the forbidden words, the mind's register and the real names
    /// (<see cref="Cathedral.Game.Narrative.NarrationClauses"/>): the clauses joined are the final
    /// text, but for the "..." that ends a text cut short. A text said aloud is said a clause at a
    /// time from these, while the model writes the next.
    /// <para>Optional: a sink that only shows the text need not implement it.</para>
    /// </summary>
    void OnClause(string clause) { }

    /// <summary>
    /// Called once with the final text after generation completes. This is the authoritative text;
    /// it supersedes anything shown incrementally.
    /// </summary>
    void OnComplete(string finalText);
}
