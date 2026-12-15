using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Cathedral.Game.Scene.Verbs;

namespace Cathedral.Game.Narrative.Fit;

// The balance of the fit tables: not whether a row is well formed, but what the rows together come
// to in play. Measured two ways — over the tables themselves (every mind against every thing there
// is), and over a sample of real places (FitSample).
public static partial class FitAudit
{
    // ── What is held to ──────────────────────────────────────────────────────────────────────
    // Set from what the tables came to when they were first filled, with room either side. A rate
    // outside its band says the rows, the thresholds or the content moved together in one direction.

    /// <summary>The share of looks the best mind held may refuse: enough that a refusal happens, never the rule.</summary>
    private const double LookRefusedMin = 0.03, LookRefusedMax = 0.25;

    /// <summary>The share of things affording an act that no mind held thinks of any act about.</summary>
    private const double UnthoughtMax = 0.05;

    /// <summary>The share of acts thought of that every candidate means refuses.</summary>
    private const double UnwillingMax = 0.12;

    /// <summary>A mind of one province that fits more of everything than this is no province.</summary>
    private const double NarrowReachMax = 0.45;

    static partial void CheckBalance(List<string> failures, List<string> notes, StringBuilder sb)
    {
        sb.AppendLine();
        sb.AppendLine("── Balance ───────────────────────────────────────────────────────────");
        var minds = FitSample.AllMinds().Where(IsFitted).ToList();
        var things = Things();
        var sample = FitSample.Draw();
        CheckReach(failures, notes, sb, minds, things);
        CheckShadows(failures, notes, sb, minds, things, sample);
        CheckSample(failures, notes, sb, minds, sample);
        CheckTools(failures, notes, sb);
    }

    /// <summary>Everything a mind can be asked to look at, as the tables describe it: every kind, every archetype.</summary>
    private static List<(string Name, AspectProfile About)> Things()
        => ElementAspects.Kinds.Rows.Select(r => (r.Key.Name, r.Value))
            .Concat(ElementAspects.Archetypes.Rows.Select(r => (r.Key.Name, r.Value)))
            .OrderBy(t => t.Name, StringComparer.Ordinal).ToList();

    // ── Reach: how much of the world each mind fits ──────────────────────────────────────────

    private static void CheckReach(List<string> failures, List<string> notes, StringBuilder sb,
                                   List<ModusMentis> minds, List<(string Name, AspectProfile About)> things)
    {
        var reaches = new List<(ModusMentis Mind, double Reach, int Home)>();
        foreach (var mind in minds)
        {
            var row = MindAffinities.Of(mind);
            int fits = 0, home = 0;
            foreach (var (_, about) in things)
            {
                double f = Fit.Of(row, about);
                if (f + Fit.ThingPlainness >= Fit.ObserveAccept) fits++;
                if (f >= 2.0) home++;
            }
            reaches.Add((mind, (double)fits / things.Count, home));
        }

        var narrow = reaches.Where(r => MindAffinities.Of(r.Mind).Rest == 0).ToList();
        sb.AppendLine($"reach        a mind of one province fits {100 * narrow.Average(r => r.Reach):0}% of the {things.Count} kinds of thing "
                    + $"(least {100 * narrow.Min(r => r.Reach):0}%, most {100 * narrow.Max(r => r.Reach):0}%)");
        foreach (var r in narrow.Where(r => r.Reach > NarrowReachMax).OrderByDescending(r => r.Reach))
            failures.Add($"mind {r.Mind.ModusMentisId} fits {100 * r.Reach:0}% of everything there is: no province (write it broad, or narrow its row)");
        // A mind that is nothing's own is never the best mind for anything: it is held and never seen.
        foreach (var r in reaches.Where(r => r.Home == 0 && r.Mind.CanObserve).OrderBy(r => r.Mind.ModusMentisId, StringComparer.Ordinal))
            notes.Add($"mind {r.Mind.ModusMentisId} looks, and no kind of thing is its own (no fit of 2 or more): it is paired only for want of a better");
        var least = narrow.Where(r => r.Mind.CanObserve).OrderBy(r => r.Reach).Take(5);
        sb.AppendLine("             narrowest: " + string.Join(", ", least.Select(r => $"{r.Mind.ModusMentisId} {100 * r.Reach:0.#}%")));
    }

    // ── Shadows: a mind another is always better than ────────────────────────────────────────

    /// <summary>
    /// A mind is shadowed when another of its office fits better everything it fits at all: held
    /// together, the first is never the one paired. Each office is compared on its own ground —
    /// looking over every kind of thing, thinking and carrying out over every act met in the sample
    /// (a verb and what it is done to), speaking over every reply.
    /// </summary>
    private static void CheckShadows(List<string> failures, List<string> notes, StringBuilder sb,
                                     List<ModusMentis> minds, List<(string Name, AspectProfile About)> things, FitSample.Sample sample)
    {
        var acts = sample.Acts.ToList();
        var replies = AllTrees().SelectMany(LinesOf).SelectMany(l => l.Options).Select(o => o.About).Where(a => !a.IsEmpty).ToList();
        int shadows = 0;
        shadows += Shadows(failures, notes, "looking", minds.Where(m => m.Functions.Contains(ModusMentisFunction.Observation)).ToList(),
                           m => things.Select(t => Fit.Of(MindAffinities.Of(m), t.About)).ToArray());
        shadows += Shadows(failures, notes, "thinking", minds.Where(m => m.Functions.Contains(ModusMentisFunction.Thinking)).ToList(),
                           m => acts.Select(a => Fit.Bent(MindAffinities.Of(m), a.Verb, a.About, acting: false)).ToArray());
        shadows += Shadows(failures, notes, "carrying out", minds.Where(m => m.Functions.Contains(ModusMentisFunction.Action)).ToList(),
                           m => acts.Select(a => Fit.Bent(MindAffinities.Of(m), a.Verb, a.About, acting: true)).ToArray(), atLeast: 3);
        shadows += Shadows(failures, notes, "speaking", minds.Where(m => m.Functions.Contains(ModusMentisFunction.Speaking)).ToList(),
                           m => replies.Select(r => Fit.Of(MindAffinities.Of(m), r)).ToArray());
        sb.AppendLine($"shadows      {shadows} mind(s) another of the same office is better than on all of its own ground "
                    + $"({things.Count} things, {acts.Count} acts, {replies.Count} replies)");
    }

    /// <summary>A mind's own ground: what it fits at 1 or more, where no rule or plainness is needed for it to be chosen.</summary>
    private const double OwnGround = 1.0;

    /// <summary>Under this many things of its own, a mind's being outdone on all of them is noted, not failed.</summary>
    private const int SmallGround = 12;

    private static int Shadows(List<string> failures, List<string> notes, string office, List<ModusMentis> minds, Func<ModusMentis, double[]> fitsOf, int atLeast = 1)
    {
        var fits = minds.ToDictionary(m => m, fitsOf);
        int shadows = 0;
        foreach (var under in minds)
        {
            var mine = fits[under];
            int own = mine.Count(f => f >= OwnGround);
            if (own == 0) continue;   // reported by reach, for looking; a mind with no ground of its own is not outdone on it
            var over = new List<string>();
            foreach (var other in minds)
            {
                if (ReferenceEquals(other, under)) continue;
                var theirs = fits[other];
                bool always = true;
                for (int i = 0; i < mine.Length && always; i++)
                    if (mine[i] >= OwnGround && theirs[i] <= mine[i]) always = false;
                if (always) over.Add(other.ModusMentisId);
            }
            // Three means are offered for an act, so a means is out of sight only behind three.
            if (over.Count < atLeast) continue;
            shadows++;
            string said = $"{office}: {under.ModusMentisId} is always outdone by {string.Join(", ", over.Take(4))}{(over.Count > 4 ? ", ..." : "")} "
                        + $"on every one of the {own} things it fits";
            // A handful of things is too small a ground to judge on: a craft whose own work is done
            // at a bench meets few acts in a place, and is outdone on those by chance.
            if (own >= SmallGround) failures.Add(said); else notes.Add(said);
        }
        return shadows;
    }

    // ── The sample: what the pairings come to in real places ────────────────────────────────

    private static void CheckSample(List<string> failures, List<string> notes, StringBuilder sb, List<ModusMentis> minds, FitSample.Sample sample)
    {
        var by = sample.Decisions.ToLookup(d => d.Kind);
        sb.AppendLine($"sample       {sample.Scenes} places, {sample.Standings} bodies of {FitSample.KitSize} random minds, {sample.Decisions.Count} decisions");

        // Looking.
        var looks = by["look"].ToList();
        double refused = Share(looks, d => d.Answer == "refuses");
        sb.AppendLine($"looking      {looks.Count} things: the best mind held refuses {100 * refused:0.0}% ("
                    + string.Join(", ", looks.GroupBy(d => d.Class).OrderBy(g => g.Key).Select(g => $"{g.Key} {100 * Share(g.ToList(), d => d.Answer == "refuses"):0}%"))
                    + $"), {Distinct(looks)} minds paired");
        sb.AppendLine("             by minds that look: " + string.Join(", ", looks.GroupBy(d => d.Among ?? 0).OrderBy(g => g.Key)
                          .Select(g => $"{g.Key}: {100 * Share(g.ToList(), d => d.Answer == "refuses"):0}%")));
        if (refused < LookRefusedMin) failures.Add($"only {100 * refused:0.0}% of looks are refused (under {100 * LookRefusedMin:0}%): a mind that never refuses to look says nothing of itself");
        if (refused > LookRefusedMax) failures.Add($"{100 * refused:0.0}% of looks are refused (over {100 * LookRefusedMax:0}%): the point spent on a look is mostly lost");

        // Thinking.
        var thoughts = by["think"].ToList();
        double silent = Share(thoughts, d => d.Answer == "silent");
        double unthought = sample.Actionable == 0 ? 0 : (double)sample.Unthought / sample.Actionable;
        sb.AppendLine($"thinking     {thoughts.Count} acts on {sample.Actionable} things: {100 * silent:0.0}% not thought of by the best mind held; "
                    + $"{100 * unthought:0.0}% of the things that afford a plain act left with no thought at all");
        if (unthought > UnthoughtMax) failures.Add($"{100 * unthought:0.0}% of things that afford a plain act are thought about by no mind held (over {100 * UnthoughtMax:0}%)");

        // Carrying out.
        var means = by["means"].ToList();
        var degrees = means.GroupBy(d => d.Answer).ToDictionary(g => g.Key, g => g.Count());
        double unwilling = sample.Thought == 0 ? 0 : (double)sample.Unwilling / sample.Thought;
        sb.AppendLine($"carrying out {means.Count} means of {sample.Thought} acts: "
                    + string.Join(", ", new[] { "eager", "willing", "reluctant", "unwilling" }.Select(k => $"{k} {100.0 * degrees.GetValueOrDefault(k) / Math.Max(1, means.Count):0}%"))
                    + $"; {100 * unwilling:0.0}% of acts refused by every means offered");
        if (unwilling > UnwillingMax) failures.Add($"{100 * unwilling:0.0}% of acts thought of are refused by every means offered (over {100 * UnwillingMax:0}%)");
        if (degrees.GetValueOrDefault("eager") < means.Count * 0.03) failures.Add("under 3% of means are eager: the easier roll of a mind at its own work almost never happens");

        // Speaking.
        var replies = by["reply"].ToList();
        sb.AppendLine($"speaking     {replies.Count} replies voiced, mean fit {replies.Average(d => d.Fit):0.00}, "
                    + $"{100 * Share(replies, d => d.Fit < 1.0):0}% by a speaker with no feeling for what it says");

        // Who is never paired with anything. A mind held by one body in forty is seldom seen at all,
        // so this is read over every office together and noted, not failed.
        var seen = sample.Decisions.Select(d => d.Mind).ToHashSet();
        var unseen = minds.Where(m => !seen.Contains(m.ModusMentisId) && !m.IsWill).Select(m => m.ModusMentisId).ToList();
        if (unseen.Count > 0)
            notes.Add($"{unseen.Count} general mind(s) were paired with nothing in the sample (seldom held, or seldom best): "
                    + string.Join(", ", unseen.Take(12)) + (unseen.Count > 12 ? ", ..." : ""));

        // The minds that take the most: one mind best for a large share of everything is every body's answer.
        foreach (var kind in new[] { "look", "think", "means" })
        {
            var top = by[kind].GroupBy(d => d.Mind).OrderByDescending(g => g.Count()).First();
            double share = (double)top.Count() / by[kind].Count();
            if (share > 0.04) notes.Add($"{top.Key} is the mind paired in {100 * share:0.0}% of every '{kind}' decision of the sample");
        }
    }

    private static double Share(List<FitSample.Decision> of, Func<FitSample.Decision, bool> test)
        => of.Count == 0 ? 0 : (double)of.Count(test) / of.Count;

    private static int Distinct(List<FitSample.Decision> of) => of.Select(d => d.Mind).Distinct().Count();

    // ── Implements ───────────────────────────────────────────────────────────────────────────

    private static void CheckTools(List<string> failures, List<string> notes, StringBuilder sb)
    {
        var implements = ItemRegistry.Instance.All.Where(Rules.ToolCombinationRules.IsCombinable).ToList();
        int verbs = 0;
        var lines = new List<string>();
        foreach (var verb in VerbRegistry.Instance.GetAll().OrderBy(v => v.VerbId, StringComparer.Ordinal))
        {
            if (verb.ToolUse == ToolUsage.Excluded || VerbProfiles.Of(verb).Needs.Count == 0) continue;
            verbs++;
            var degrees = implements.GroupBy(i => ToolFit.Degree(verb, i)).ToDictionary(g => g.Key, g => g.Count());
            int apt = degrees.GetValueOrDefault(ToolDegree.Apt), proper = degrees.GetValueOrDefault(ToolDegree.Proper),
                makeshift = degrees.GetValueOrDefault(ToolDegree.Makeshift);
            lines.Add($"{verb.VerbId} {apt}/{proper}/{makeshift}");
            if (apt + proper == 0)
                failures.Add($"verb {verb.VerbId} takes an implement and nothing carried serves it well (no apt or proper implement among {implements.Count})");
            if (apt + proper + makeshift > implements.Count * 0.6)
                failures.Add($"verb {verb.VerbId}: {apt + proper + makeshift} of {implements.Count} implements serve it: its needs are too loose to refuse anything");
        }
        sb.AppendLine($"implements   {verbs} verbs take one (apt/proper/makeshift of {implements.Count}): " + string.Join(", ", lines));
    }
}
