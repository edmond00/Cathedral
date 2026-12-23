using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cathedral.Game.Dialogue.Tree;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Preview;
using Cathedral.LLM;

namespace Cathedral.Game.Dialogue.Runtime;

/// <summary>
/// The player's reply options at an <see cref="NpcLineNode"/>, in two steps: which minds may answer
/// (<see cref="Offer"/>, computed at once by the fit, no model asked), and what one of them says
/// (<see cref="VoiceAsync"/>, written by the model only when the player asks that mind). Offering:
/// <list type="number">
///   <item>sample <c>N</c> speaking Modi Mentis from the party member's known skills, where
///         <c>N = min(speech-fluency, held speaking MMs)</c> ([SpeechFluencyStat]);</item>
///   <item>each sampled MM scores every one of the node's options (its branches) by what the
///         reply is (<c>PlayerOption.About</c>, written with <c>PlayerOption.As</c>) against what
///         the mind is drawn to, via <c>Fit.Reply</c>;</item>
///   <item>the MMs are spread over the branches (<see cref="AssignBranches"/>): the best-scoring
///         pair of MM and still unvoiced branch first, until every branch is voiced, then each
///         remaining MM takes its own best branch — so with at least as many replies as branches every
///         branch is offered, and with fewer each reply is a different branch.</item>
/// </list>
/// Voicing then rewrites that branch's neutral replica in the MM's own voice (its slot freshly reset).
/// Two MMs pick the same option only once every branch is offered, and word it differently. Dialogue has no refusal — every sampled
/// MM offers a reply. The chosen option's MM later contributes its level to the dice pool.
/// </summary>
public class DialogueOptionGenerator
{
    private readonly PersonaRewriter        _rewriter;
    private readonly ModusMentisSlotManager _slots;
    private readonly LlamaServerManager     _llm;
    private readonly Random                 _rng = GameRng.Stream("dialogue-options");

    public DialogueOptionGenerator(LlamaServerManager llm, ModusMentisSlotManager slots)
    {
        _rewriter = new PersonaRewriter(llm);
        _slots    = slots;
        _llm      = llm;
    }

    /// <summary>
    /// The minds that may answer at <paramref name="node"/>, each already paired with the branch it
    /// would voice and none of them voiced yet. Empty when there is nobody to speak.
    /// </summary>
    public List<PlayerReplicaOption> Offer(NpcLineNode node, PartyMember pc, DialogueContext ctx)
    {
        var results = new List<PlayerReplicaOption>();
        if (node.Options.Count == 0) return results;

        var speaking = pc.GetUsableSpeakingModiMentis();
        if (speaking.Count == 0) return results;

        int n = Math.Min(SpeechFluency(pc), speaking.Count);
        var sampled = speaking.OrderBy(_ => _rng.Next()).Take(n).ToList();
        if (sampled.Count == 0) return results;

        // Each option is offered as the speech act it would be — "ask who they are" — from its intent,
        // never its neutral replica. Intents are authored as imperative speech acts ("greet them
        // warmly"), not verbatim lines, so they are told, not quoted.
        string Action(PlayerOption o) => DialogueTemplate.Expand(o.Intent, ctx);

        // 1. Every sampled MM scores every branch of the node (its reply options): how far what
        // the reply is (PlayerOption.About) lies along what the mind is drawn to. A table read, no
        // request made.
        var scored = sampled
            .Select(mm => (Mm: mm, Scores: node.Options.Select(o => Cathedral.Game.Narrative.Fit.Fit.Reply(mm, o.About)).ToArray()))
            .ToList();

        // 2. Spread the MMs over the branches, so every branch is offered when there are enough replies.
        // Where the fit does not decide (--playground without --fit) every branch is voiced, in the
        // tree's own order, each by the speaker it fits best: a script reaches any branch by its
        // place in the tree, whatever the kit holds. Nobody able to speak is still nobody.
        var assignment = Cathedral.Game.PlaygroundMode.IsActive && !Config.Debug.FitDecides && scored.Count > 0
            ? Enumerable.Range(0, node.Options.Count)
                  .Select(b => (Speaker: Enumerable.Range(0, scored.Count).OrderByDescending(w => scored[w].Scores[b]).First(), Branch: b))
                  .ToList()
            : AssignBranches(scored.Select(s => s.Scores).ToList(), node.Options.Count);
        foreach (var (who, branch) in assignment)
        {
            Console.WriteLine($"DialogueOptionGenerator: {scored[who].Mm.DisplayName} would voice branch {branch} " +
                              $"\"{Action(node.Options[branch])}\" (score {scored[who].Scores[branch]:0.00})");
            results.Add(new PlayerReplicaOption(scored[who].Mm, node.Options[branch]));
        }
        return results;
    }

    /// <summary>
    /// What <paramref name="option"/>'s mind says: its branch's neutral replica rewritten in its voice,
    /// streamed into <paramref name="preview"/>, real names restored. Throws when the model fails.
    /// </summary>
    public async Task<string> VoiceAsync(
        PlayerReplicaOption option,
        DialogueContext     ctx,
        string              subject,
        ILlmPreviewSink?    preview = null,
        CancellationToken   ct = default)
    {
        var mm = option.Skill;
        int slot = await _slots.GetOrCreateSlotForModusMentisAsync(mm);
        // The rewrite below keeps history, so it starts from the system prompt alone — no
        // earlier turn's reply colours this one.
        _llm.ResetInstance(slot);

        string text = await _rewriter.RewriteAsync(
            slot, DialogueTemplate.Expand(option.Option.Replica, ctx), NarrationKind.DialogueReplica,
            mm.PersonaReminder2, addressee: ctx.Names.Placeholder("npc"), keepHistory: true,
            styleInstruction: mm.StyleInstruction, dialogueContext: subject,
            speakerName: ctx.Names.Placeholder("you"), preview: preview, ct: ct, flavour: Cathedral.Game.Narrative.Sanitizer.PersonaFlavour.For(mm));
        // Same structural parse as the NPC side: unwrap the grammar's delimiter quotes.
        return ctx.Names.ToReal(DialogueReplicaWriter.NormalizeReply(text));
    }

    /// <summary>
    /// Pairs each speaker with the branch it will voice, from <paramref name="scores"/>[speaker][branch],
    /// so that the replies cover as many distinct branches as they can. While a branch is still
    /// unvoiced, the best-scoring (speaker, branch) pair among the unpaired speakers and the unvoiced
    /// branches is taken; once every branch is voiced, each remaining speaker takes its own best branch.
    /// So with at least as many replies as branches every branch is offered, and with fewer every reply
    /// is a different branch. A branch no speaker could score (<see cref="double.NegativeInfinity"/>:
    /// sampled out, or unreadable) is not sought. Returned in the order the pairs were made.
    /// </summary>
    public static List<(int Speaker, int Branch)> AssignBranches(IReadOnlyList<double[]> scores, int branchCount)
    {
        var result     = new List<(int, int)>();
        var unpaired   = Enumerable.Range(0, scores.Count).ToList();
        var unvoiced   = Enumerable.Range(0, branchCount)
            .Where(b => scores.Any(s => b < s.Length && !double.IsNegativeInfinity(s[b])))
            .ToHashSet();

        while (unpaired.Count > 0)
        {
            int bestSpeaker = -1, bestBranch = -1;
            double best = double.NegativeInfinity;
            foreach (int sp in unpaired)
                for (int b = 0; b < branchCount && b < scores[sp].Length; b++)
                {
                    if (unvoiced.Count > 0 && !unvoiced.Contains(b)) continue;
                    double v = scores[sp][b];
                    if (bestSpeaker < 0 || v > best) { best = v; bestSpeaker = sp; bestBranch = b; }
                }
            if (bestSpeaker < 0 || double.IsNegativeInfinity(best))
            {
                // Nothing this speaker set can score among what is left: give each its own best, if any.
                if (unvoiced.Count > 0) { unvoiced.Clear(); continue; }
                break;
            }
            result.Add((bestSpeaker, bestBranch));
            unpaired.Remove(bestSpeaker);
            unvoiced.Remove(bestBranch);
        }
        return result;
    }

    /// <summary>Max player replies this turn — the tongue-derived speech-fluency stat (0–5).</summary>
    public static int SpeechFluency(PartyMember m)
        => m.DerivedStats.FirstOrDefault(s => s.Name == "speech fluency")?.GetValue(m) ?? 1;
}
