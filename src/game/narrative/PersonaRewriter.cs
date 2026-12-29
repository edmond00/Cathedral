using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Cathedral;
using Cathedral.LLM;
using Cathedral.LLM.JsonConstraints;
using Cathedral.Game.Narrative.Sanitizer;

namespace Cathedral.Game.Narrative;

/// <summary>The kind of text being rewritten — selects the persona styling instruction.</summary>
/// <remarks>
/// <c>Speaking</c> (an address to a companion during narration — "come look at this") and
/// <c>DialogueReplica</c> (a turn in a two-person conversation) are both <i>spoken</i> kinds: one
/// person says words to another, so both are generated the same way, behind the
/// <see cref="JsonConstraintGenerator.DialogueReplyFrame"/> and inside quotes. What differs is only
/// the situation line at the top of the prompt and what the caller gets back — a dialogue turn keeps
/// the quoted shape its parser expects, a spoken address is unwrapped to the bare words.
/// </remarks>
public enum NarrationKind { Observation, Reasoning, Action, Outcome, Speaking, DialogueReplica, Emotion }

/// <summary>
/// Turns neutral meaning text (from <see cref="NeutralNarration"/>) into persona-styled prose by
/// asking the speaker's LLM slot to re-express it. The slot already carries the persona as its
/// system prompt, so the rewrite prompt only supplies the neutral line + a kind-specific styling
/// instruction. In playground mode the neutral text is returned unchanged (no LLM call).
///
/// Reuses <see cref="LlamaServerManager.GenerateConstrainedStringAsync"/> (one-shot constrained
/// request that also manages slot history) rather than re-hand-rolling the streaming/event pattern.
/// </summary>
public class PersonaRewriter
{
    private readonly LlamaServerManager _llm;

    public PersonaRewriter(LlamaServerManager llm) => _llm = llm ?? throw new ArgumentNullException(nameof(llm));

    private const int RewriteMaxTokens = 280;

    // Lower bound (in characters) of the free-text body the GBNF grammar generates after the prefix.
    private const int RewriteMinChars = 15;

    /// <summary>
    /// Rewrites <paramref name="neutralText"/> in the persona of <paramref name="slotId"/>.
    /// <paramref name="keepHistory"/> preserves the slot's conversation for stylistic continuity
    /// across a multi-sentence batch (the caller resets the slot at the batch boundary).
    /// </summary>
    /// <param name="forcedPrefix">When set (e.g. <c>"I "</c>), the rewritten text is constrained by
    /// GBNF to start with this literal — used to force a first-person opening on the observation opener.</param>
    /// <param name="observedOther">
    /// For <see cref="NarrationKind.Observation"/> only: who is being looked at, when that is somebody
    /// else — a person or a beast, by the label the player reads ("Jeffrey", "the drover", "the hyena").
    /// See <see cref="OtherPersonNote"/> and <see cref="ClaimsToBe"/>.
    /// </param>
    /// <param name="speakerName">
    /// For <see cref="NarrationKind.DialogueReplica"/> only: the speaker's (placeholder) name, so the
    /// prompt can name the speaker ("You are Bob, the speaker"). Pass the placeholder, not the
    /// real name — the caller restores real names afterwards, like everywhere else in dialogue.
    /// </param>
    /// <param name="flavour">
    /// The voice of the modus mentis writing (<see cref="Sanitizer.PersonaFlavour.For"/>), applied after
    /// the sanitizer and before the real names come back, so it can neither bring back a forbidden word
    /// nor touch a character's name. Null for a mind that declares no register.
    /// </param>
    public async Task<string> RewriteAsync(
        int slotId,
        string neutralText,
        NarrationKind kind,
        string? personaReminder2 = null,
        string? addressee = null,
        bool keepHistory = false,
        string? forcedPrefix = null,
        string? styleInstruction = null,
        string? dialogueContext = null,
        string? speakerName = null,
        Preview.ILlmPreviewSink? preview = null,
        CancellationToken ct = default,
        string? observedOther = null,
        Sanitizer.PersonaFlavour? flavour = null)
    {
        string? observedOtherReal = string.IsNullOrWhiteSpace(observedOther) ? null : observedOther.Trim();
        // Single name boundary: everything that goes INTO the prompt is switched to the scene's simple,
        // sanitizer-safe false names; everything RETURNED is switched back to the real in-world names.
        // NameFaking is null-safe and idempotent (already-false text round-trips), so this is safe even
        // when upstream already faked (NpcLabelResolver) or when no scene table is active.
        neutralText     = NameFaking.Fake(neutralText);
        addressee       = addressee       == null ? null : NameFaking.Fake(addressee);
        dialogueContext = dialogueContext == null ? null : NameFaking.Fake(dialogueContext);
        speakerName     = speakerName     == null ? null : NameFaking.Fake(speakerName);
        observedOther   = observedOtherReal == null ? null : NameFaking.Fake(observedOtherReal);
        personaReminder2 = personaReminder2 == null ? null : HistoricNameFaking.Fake(personaReminder2);
        styleInstruction = styleInstruction == null ? null : HistoricNameFaking.Fake(styleInstruction);

        if (PlaygroundMode.IsActive)
        {
            // No LLM call in playground: hand the neutral placeholder straight to the preview (real
            // names restored) and return it.
            string playgroundText = NameFaking.Real(neutralText);
            preview?.OnComplete(playgroundText);
            return playgroundText;
        }

        string footer = FooterFor(kind, personaReminder2, styleInstruction);
        string prompt = kind switch
        {
            NarrationKind.DialogueReplica =>
                BuildDialoguePrompt(neutralText, addressee, dialogueContext, speakerName, footer),
            NarrationKind.Speaking =>
                BuildSpeakingPrompt(neutralText, addressee, footer),
            _ =>
                BuildPrompt(neutralText, InstructionFor(kind), footer,
                            kind == NarrationKind.Observation ? observedOther : null),
        };
        // Every first-person narration kind opens with "I " so a small model cannot drift into a
        // detached, non-first-person opening (e.g. "Data flows through my eyes..."). An explicit
        // forcedPrefix (the action's "I will ", say) still wins; spoken kinds (Speaking,
        // DialogueReplica) are exempt, since a reply or a call to a companion needn't begin with "I".
        forcedPrefix ??= DefaultForcedPrefix(kind);

        // The rewrite is emitted as raw text (no JSON envelope) whose charset excludes the double-quote:
        // the prompt shows the neutral line inside quotes, and a small model copies
        // that framing back into its answer ("...with warmth, \"I focus on this lane\""). Quoting itself
        // reads badly in narration and then breaks the sanitizer downstream, whose JSON envelope ends its
        // string at the first quote and truncates the passage. A spoken kind is structured instead: a
        // frame plus a double-quoted spoken line and nothing after it, so there the quotes are the shape
        // and are produced by the grammar itself — see GenerateDialogueReplyGrammar.
        string gbnf = IsSpokenKind(kind)
            ? JsonConstraintGenerator.GenerateDialogueReplyGrammar(
                  addressee: addressee,
                  spokenMinLen: RewriteMinChars,
                  spokenMaxLen: Config.Narrative.MaxNarrativeTextLength)
            : JsonConstraintGenerator.GenerateRawTextGrammar(
                  forcedPrefix: forcedPrefix,
                  minLen: RewriteMinChars,
                  maxLen: Config.Narrative.MaxNarrativeTextLength);

        // Everything game-authored that went INTO the prompt: the answer may echo any of it verbatim, and
        // when it does, the sanitizer must not treat it as the model's invention. See SourceVocabulary.
        var sourceVocabulary = SourceVocabulary.From(neutralText, addressee, dialogueContext, speakerName);
        preview?.OnSourceVocabulary(sourceVocabulary);
        preview?.OnFlavour(flavour);

        // The answer is cut into clauses as it streams (NarrationClauses): each is put through the words
        // of the world, the mind's register and the real names as soon as its comma or full stop has
        // come, and handed to the preview, which says it aloud while the model writes the next. The
        // text returned is those clauses joined, so what is read, heard and kept is one text.
        string Flavoured(string s) => flavour?.Apply(s, sourceVocabulary) ?? s;
        bool neutralAddresses = AddressesSomeone(neutralText);
        var clauses = new NarrationClauses(
            raw => NameFaking.Real(Flavoured(TextSanitizationPipeline.Sanitize(raw, sourceVocabulary, log: false))),
            kind == NarrationKind.Observation
                ? shown => LeavesTheObservation(shown, neutralAddresses, observedOtherReal)
                : null,
            preview == null ? null : preview.OnClause);

        // When a preview sink is supplied, stream the tokens through it; otherwise keep the one-shot
        // path. The grammar produces the rewritten sentence directly, so the returned string is the text
        // itself — no field to parse. A spoken kind arrives behind the "I say to X : " frame, which is
        // scaffolding for the model and must not be seen: the token stream is filtered so the preview
        // box never shows it either.
        Action<string, int>? onToken = preview == null ? null : MakeTokenForwarder(kind, addressee, shown =>
        {
            preview.OnToken(shown);
            lock (clauses) clauses.Feed(shown);
        });
        var history = _llm.GetInstance(slotId)?.GetMessages();
        var started = DateTime.Now;
        string text = preview != null
            ? await _llm.GenerateConstrainedStringStreamingAsync(
                  slotId, prompt, gbnf, RewriteMaxTokens, skipReset: keepHistory,
                  onTokenStreamed: onToken)
            : await _llm.GenerateConstrainedStringAsync(slotId, prompt, gbnf, RewriteMaxTokens, skipReset: keepHistory);

        RecordRewrite(new
        {
            kind = kind.ToString(), slotId, neutralText, personaReminder2, styleInstruction, addressee,
            dialogueContext, speakerName, observedOther, forcedPrefix, keepHistory,
            place = SceneSetting.Place, history, prompt, gbnf, output = text,
            ms = (DateTime.Now - started).TotalMilliseconds,
        });

        // The whole answer as the stream showed it: a spoken kind's frame taken off, and a spoken
        // address's quotes, as the forwarder took them off token by token. A dialogue turn keeps the
        // quoted shape — DialogueReplicaWriter.NormalizeReply is the one place that unwraps it, on both
        // sides of a conversation; a spoken address has no such parser waiting, so its caller is
        // handed the words themselves. What the stream did not bring is cut into clauses now; the
        // one-shot path brings all of it here.
        string forwarded = IsSpokenKind(kind) ? StripReplyFrame(text ?? "", addressee) : text ?? "";
        if (kind == NarrationKind.Speaking) forwarded = forwarded.Replace("\"", "");
        string? said;
        string raw;
        lock (clauses)
        {
            clauses.Complete(forwarded);
            // A narration kind cut off mid-sentence by the token limit ends on "..." where its last
            // clause ended; a spoken kind is a structured string ("spoken") whose shape the parser
            // reads as it is, cut short or not, so it is kept whole.
            said = clauses.Finish(mayBeCutShort: !IsSpokenKind(kind));
            raw = clauses.Raw;
        }
        TextSanitizationPipeline.Sanitize(raw, sourceVocabulary);   // said once, for the whole text: its log line

        string restored = said ?? NameFaking.Real(neutralText);
        if (said == null)
            Console.WriteLine($"PersonaRewriter: nothing of the rewrite kept — using the neutral text. Rewrite: {text}");
        preview?.OnComplete(restored);
        return restored;
    }

    /// <summary>
    /// Whether <paramref name="shown"/>, an observation as far as it has been cut into clauses, has
    /// left the observation; the clause that does is not shown or said, and the text ends before it.
    /// <para>An observation is a perception in the first person. A sociable persona handed a person to
    /// look at sometimes starts talking TO them instead — "I do find you to be curious…" — and invents
    /// a conversation the player never had. The neutral text never says "you" (FirstPerson has already
    /// turned every "you" into "me"), so a rewrite that does has left the observation.</para>
    /// <para>The same failure from the other side: looking at somebody, the rewrite becomes them — "I
    /// am Jeffrey, my hands never still". An NPC's appearance is a run of clauses that do not repeat
    /// their subject ("counts the herd compulsively"), and told that every "I" is its own, a small
    /// model takes them for its own. OtherPersonNote prevents most of it; this catches the rest.</para>
    /// <para>Not retried: what came before the clause is already said, and the slot's history would
    /// carry the first try into a second. Left from the first clause, the neutral text is used.</para>
    /// </summary>
    private static bool LeavesTheObservation(string shown, bool neutralAddresses, string? observedOther)
    {
        string? why = AddressesSomeone(shown) && !neutralAddresses ? "addressed someone as 'you'"
                    : observedOther != null && ClaimsToBe(shown, observedOther) ? $"took the identity of {observedOther}"
                    : null;
        if (why != null)
            Console.WriteLine($"PersonaRewriter: observation rewrite {why} — stopped before that clause. Rewrite: {shown}");
        return why != null;
    }

    /// <summary>
    /// Appends one rewrite's inputs, the slot's history and the raw answer to
    /// <c>rewrite_inputs.jsonl</c> in the session's log directory — the corpus
    /// <c>tools/prompts/</c> rebuilds every rewrite prompt from. Development logging only: a null
    /// session directory (a shipped build) writes nothing, and a failed write costs only the record.
    /// </summary>
    private void RecordRewrite(object record)
    {
        string? dir = _llm.SessionLogDir;
        if (dir == null) return;
        try
        {
            string line = JsonSerializer.Serialize(record) + "\n";
            lock (RecordLock) System.IO.File.AppendAllText(System.IO.Path.Combine(dir, "rewrite_inputs.jsonl"), line);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"PersonaRewriter: could not record a rewrite: {ex.Message}");
        }
    }

    private static readonly object RecordLock = new();

    /// <summary>
    /// Whether <paramref name="text"/> says the narrator is <paramref name="other"/>: "I am Jeffrey",
    /// "I'm the drover", "my name is Jeffrey". Matched on the label without its article, so "the
    /// drover" also catches "I am a drover".
    /// </summary>
    internal static bool ClaimsToBe(string text, string other)
    {
        string bare = System.Text.RegularExpressions.Regex.Replace(other.Trim(), @"^(the|a|an)\s+", "",
                          System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (bare.Length == 0) return false;
        string who = System.Text.RegularExpressions.Regex.Escape(bare);
        return System.Text.RegularExpressions.Regex.IsMatch(text ?? "",
            $@"\b(I am|I'm|I was|my name is)\s+((the|a|an)\s+)?{who}\b",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    }

    /// <summary>
    /// The paragraph that tells the model who is who when it is looking at somebody. The prompt insists
    /// the sentence's "I" is the model, and a person's description is clauses with no subject of their
    /// own — so without this, what the drover does reads as what "I" do.
    /// </summary>
    private static string OtherPersonNote(string other)
    {
        string label = other.Trim();
        string head  = char.ToUpperInvariant(label[0]) + label[1..];
        return $"{head} is someone else: the one you are looking at, not you. Everything the sentence says "
             + $"{label} is, does or carries is theirs — write of them as he, she, it or they, never as \"I\".";
    }

    /// <summary>Whether <paramref name="text"/> speaks to somebody in the second person.</summary>
    private static bool AddressesSomeone(string text)
        => System.Text.RegularExpressions.Regex.IsMatch(text ?? "", @"\b(you|your|yours|yourself)\b",
               System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    /// <summary>
    /// The kinds that are words one character says to another: generated behind the
    /// <see cref="JsonConstraintGenerator.DialogueReplyFrame"/> and inside quotes, rather than as a run
    /// of first-person narration.
    /// </summary>
    private static bool IsSpokenKind(NarrationKind kind)
        => kind is NarrationKind.Speaking or NarrationKind.DialogueReplica;

    /// <summary>
    /// Asks the persona slot to pick one of <paramref name="options"/> (constrained choice).
    /// Returns the chosen option string, or empty on failure. Caller handles the playground case
    /// (this returns empty there, since the LLM is not consulted).
    /// </summary>
    public async Task<string> ChooseAsync(
        int slotId,
        string prompt,
        List<string> options,
        string fieldName = "choice",
        bool keepHistory = false,
        CancellationToken ct = default)
    {
        if (PlaygroundMode.IsActive || options.Count == 0) return string.Empty;
        string gbnf = JsonConstraintGenerator.GenerateGBNF(LLMSchemaConfig.CreateChoiceSchema(fieldName, options));
        string json = await _llm.GenerateConstrainedStringAsync(slotId, prompt, gbnf, maxTokens: 64, skipReset: keepHistory);
        return ParseField(json, fieldName);
    }

    // ── The dialogue reply frame ───────────────────────────────────────────────

    /// <summary>
    /// Removes the <see cref="JsonConstraintGenerator.DialogueReplyFrame"/> opening, leaving the
    /// <c>"spoken"</c> shape the dialogue layer parses. Tolerant of a missing frame (a truncated
    /// generation, or a caller that changed the grammar) so a reply is never lost to it.
    /// </summary>
    private static string StripReplyFrame(string text, string? addressee)
    {
        string s     = (text ?? string.Empty).TrimStart();
        string frame = JsonConstraintGenerator.DialogueReplyFrame(addressee);
        return s.StartsWith(frame, StringComparison.OrdinalIgnoreCase)
            ? s.Substring(frame.Length).TrimStart()
            : s;
    }

    /// <summary>
    /// The per-token callback, which hands what is to be shown to <paramref name="forward"/> (the
    /// preview, and the clauses the text is cut into). For a narration kind it forwards tokens straight through; for a
    /// spoken kind it withholds the leading frame, then forwards everything after it, so the player
    /// watches the spoken line appear rather than <c>I say to Emily : "…</c>. The frame's length depends
    /// on the addressee's name, so it is measured here rather than assumed.
    /// <para>
    /// A <see cref="NarrationKind.Speaking"/> address also drops the delimiting quotes as they stream:
    /// its caller is handed the bare words, and the clauses said aloud are what was shown. The
    /// grammar's body excludes the double-quote, so the only ones in the stream are the delimiters
    /// and dropping every occurrence is exact. A dialogue reply keeps
    /// them: there the quoted shape is what the caller gets and what the box has always shown.
    /// </para>
    /// </summary>
    private static Action<string, int> MakeTokenForwarder(
        NarrationKind kind, string? addressee, Action<string> forward)
    {
        if (!IsSpokenKind(kind))
            return (token, _) => forward(token);

        bool dropQuotes = kind == NarrationKind.Speaking;
        Func<string, string> show = dropQuotes ? s => s.Replace("\"", "") : s => s;

        int frameLength = JsonConstraintGenerator.DialogueReplyFrame(addressee).Length;
        var head = new System.Text.StringBuilder();
        bool framePassed = false;

        return (token, _) =>
        {
            if (framePassed)
            {
                string shown = show(token);
                if (shown.Length > 0) forward(shown);
                return;
            }

            head.Append(token);
            if (head.Length < frameLength) return;   // still inside the frame — nothing to show yet

            framePassed = true;
            // Defensive: if no frame is there (grammar changed, or a stray leading space), show what
            // arrived rather than silently eating the first characters of the line.
            string rest = show(StripReplyFrame(head.ToString(), addressee));
            if (rest.Length > 0) forward(rest);
        };
    }

    // ── Prompt construction ────────────────────────────────────────────────────

    /// <summary>
    /// The request for a first-person narration kind: the sentence, then one paragraph of what to keep
    /// and how to say it. Written short for the current model, which reads ~9 ms a token on four cores
    /// before it writes the first word: it used to say "re-express … in your own voice" twice and
    /// explain the "I" at length, about 210 tokens; it is about 167 (tools/prompts/NOTES.md, "Shorter
    /// for Gemma"). What did not survive being shortened was put back: the long instruction for a
    /// thought and an act (both drifted from what was meant without it) and the length clauses.
    /// </summary>
    private static string BuildPrompt(string neutralText, string instruction, string footer, string? observedOther = null)
    {
        string other = string.IsNullOrWhiteSpace(observedOther) ? "" : " " + OtherPersonNote(observedOther);
        string what = string.IsNullOrEmpty(instruction) ? "" : " " + instruction;
        return $@"Say this in your own voice: ""{neutralText}""

The ""I"" is you.{other}{what} {footer}";
    }

    /// <summary>
    /// Prompt for a single line of dialogue in a two-person conversation. <paramref name="neutralText"/>
    /// arrives as the plain spoken line ("Good day to you.") and the answer is the same line in this
    /// persona's words. <paramref name="speakerName"/> names who is speaking,
    /// <paramref name="addressee"/> who is spoken to, and <paramref name="dialogueContext"/> what the
    /// conversation is about — that is the whole of the situation the model is given.
    /// <para>
    /// <b>One frame, on both sides.</b> The line is shown behind the same
    /// <see cref="JsonConstraintGenerator.DialogueReplyFrame"/> the grammar will force the answer to
    /// open with, so prompt and answer are the same shape and the only thing that differs is the part
    /// the model was asked to change. That is what makes "keep the opening, rewrite what is in the
    /// quotes" a concrete instruction rather than a description of a mood.
    /// </para>
    /// <para>
    /// <b>Name the operations.</b> A rewrite task lets a small model satisfy every instruction by
    /// handing the line straight back, and prohibitions ("never give it back word for word") did not
    /// stop it. Listing what a rewrite may actually <i>do</i> — reorder, substitute, invert, interject,
    /// add a figure of speech — gives it something to perform instead of something to avoid. The
    /// meaning clause immediately after is what keeps those operations from turning into invention.
    /// </para>
    /// <para>
    /// <b>Short, and the line stated twice.</b> Everything a 3B model does not need is gone: the
    /// previous turn of the conversation, the worked example, the pronoun rules, the length clause, and
    /// the parenthetical aside (which had its own failure — asked for an optional thought it had none
    /// for, the model wrote the literal word <c>(thought)</c>). What remains is one situation line, the
    /// line to say, the task, the output shape, and the line again at the end, where the closing lines
    /// of a prompt weigh most.
    /// </para>
    /// </summary>
    private static string BuildDialoguePrompt(string neutralText, string? addressee,
                                              string? dialogueContext, string? speakerName, string footer)
    {
        string who     = string.IsNullOrWhiteSpace(addressee) ? "the person in front of you" : addressee!.Trim();
        string speaker = string.IsNullOrWhiteSpace(speakerName) ? "the speaker" : speakerName!.Trim();
        string context = string.IsNullOrWhiteSpace(dialogueContext)
            ? ""
            : $" You are speaking of {dialogueContext.Trim().TrimEnd('.')}.";

        return BuildSpokenPrompt(neutralText, addressee,
                                 $"You are {speaker}. You are speaking directly to {who}.{context}", footer);
    }

    /// <summary>
    /// Prompt for an address to a companion during narration — the party member calling someone over to
    /// look at what they have just noticed. Same shape as <see cref="BuildDialoguePrompt"/>, because it
    /// is the same act: words one person says to another, framed and quoted so the model has a place to
    /// report the speaking outside the quotes and leaves the quotes to hold speech alone.
    /// <para>
    /// <paramref name="neutralText"/> is the whole address (see <c>NeutralNarration.SpokenReport</c>) —
    /// call attention, describe, ask — rewritten in one request. Sentence by sentence, a small model
    /// re-established the situation on every line and paid the persona and setting preamble three times
    /// for one utterance.
    /// </para>
    /// </summary>
    private static string BuildSpeakingPrompt(string neutralText, string? addressee, string footer)
    {
        string who = string.IsNullOrWhiteSpace(addressee) ? "your companion" : addressee!.Trim();

        return BuildSpokenPrompt(neutralText, addressee,
            $"You are speaking directly to {who}, calling {who} over to tell them what you have just noticed.",
            footer);
    }

    /// <summary>
    /// The body shared by every spoken kind: the situation, the line to say behind the
    /// <see cref="JsonConstraintGenerator.DialogueReplyFrame"/>, the rewrite task, the output shape, and
    /// the line again at the end. <paramref name="situation"/> is the one clause that differs between a
    /// dialogue turn and an address to a companion.
    /// </summary>
    private static string BuildSpokenPrompt(string neutralText, string? addressee, string situation, string footer)
    {
        string frame = JsonConstraintGenerator.DialogueReplyFrame(addressee);
        string framed = $"{frame}\"{neutralText.Trim().Trim('"')}\"";

        return $@"{situation}

This is what you must say:
{framed}

Say it again in your own words. Keep the opening ""{frame.Trim()}"" exactly as it is and rewrite only what is inside the quotes.

Change the word order, use other words, turn the sentence around, add an interjection or a figure of speech — whatever makes the line sound like you. The meaning must not change: add nothing, drop nothing, and a question stays a question. Do not give the line back unchanged. Write in English: other words means other English words, never another language.

{footer}

Output exactly:
{frame}""<your words>""

Do not add narration, actions, or explanations.

The line to say in your own words:
{framed}";
    }

    private static string InstructionFor(NarrationKind kind) => kind switch
    {
        // A perception needs nothing beyond the request itself.
        NarrationKind.Observation => "",
        NarrationKind.Reasoning =>
            "Re-express this as your own inner thought — your intent, what draws you, and how you mean to proceed — while keeping the same meaning.",
        NarrationKind.Action =>
            "Re-express this intended action in your own voice, concretely and naturally. The action you intend and its target are literal facts that must be preserved exactly: state plainly what you will do, never drop, blur, or replace the action itself — restyle only how it is told, not what is done.",
        NarrationKind.Outcome =>
            "Keep what happened, and whether it succeeded or failed.",
        // The neutral line is already <what happened> + <what it feels like>, and the second half is
        // the humor's own FeelsLike sentence. So the instruction insists on the feeling being KEPT
        // rather than restated: a persona given "it makes me feel ashamed" and told only to re-express
        // reliably talks itself out of the shame, because every persona prompt in the catalogue is
        // written to flatter its own disposition. The emotion is the fact here; the act is context.
        // Shortened with the request: blind, the short one kept the feeling as often (10 replies
        // preferred against 2, then 7 against 4).
        NarrationKind.Emotion =>
            "Keep the feeling it names: do not soften it or put another in its place.",
        // Speaking and DialogueReplica never reach here: a spoken kind's whole prompt is built by
        // BuildSpokenPrompt, which states the task itself rather than appending an instruction line.
        _ => "Re-express this in your own voice, keeping the same meaning.",
    };

    /// <summary>
    /// The default GBNF opening prefix for a rewrite kind when the caller doesn't force one. Every
    /// first-person narration kind (perception, thought, action, outcome) opens with "I " so a small
    /// model cannot start on a detached, non-first-person phrase. Spoken kinds return null: a spoken
    /// reply or a line addressed to a companion needn't begin with "I".
    /// </summary>
    private static string? DefaultForcedPrefix(NarrationKind kind) => kind switch
    {
        NarrationKind.Observation or NarrationKind.Reasoning
            or NarrationKind.Action or NarrationKind.Outcome or NarrationKind.Emotion => "I ",
        _ => null,
    };

    private static string FooterFor(NarrationKind kind, string? personaReminder2, string? styleInstruction) =>
        kind switch
        {
            // A spoken kind. The shape, the pronouns and the interlocutor's name are stated by
            // BuildSpokenPrompt, which owns the reply shape; the footer carries only voice, style and
            // setting.
            NarrationKind.DialogueReplica =>
                Config.Narrative.DialogueAnswerInstructionFor(personaReminder2, styleInstruction),
            NarrationKind.Speaking =>
                Config.Narrative.SpeakingAnswerInstructionFor(personaReminder2, styleInstruction),
            // Observation (merged attention + detail), Reasoning (inner thought), and Outcome
            // (success/failure of a tried action) all omit the length clause entirely to give the
            // persona freedom over how far it unfolds.
            NarrationKind.Observation or NarrationKind.Reasoning or NarrationKind.Outcome =>
                Config.Narrative.AnswerInstructionFor(personaReminder2, styleInstruction, includeLengthClause: false),
            // Emotion KEEPS the length clause, unlike the three above. It is a coda to an outcome the
            // player has just read, not a phase of its own, and an unbounded persona given a single
            // feeling to dwell on writes a paragraph about it.
            NarrationKind.Emotion =>
                Config.Narrative.AnswerInstructionFor(personaReminder2, styleInstruction),
            _ =>
                Config.Narrative.AnswerInstructionFor(personaReminder2, styleInstruction),
        };

    // ── Parsing helpers ────────────────────────────────────────────────────────

    private static string ParseField(string? json, string field)
    {
        if (string.IsNullOrWhiteSpace(json)) return string.Empty;
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.TryGetProperty(field, out var p) ? (p.GetString() ?? string.Empty) : string.Empty;
        }
        catch (JsonException)
        {
            return string.Empty;
        }
    }
}
