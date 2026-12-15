using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Cathedral.Game.Dialogue.Tree;
using Cathedral.Game.Narrative.Rules;
using Cathedral.Game.Narrative.Rules.Choice;
using Cathedral.Game.Npc;
using Cathedral.Game.Scene;
using Cathedral.Game.Scene.Building;
using Cathedral.Game.Scene.Verbs;

namespace Cathedral.Game.Narrative.Fit;

/// <summary>
/// A large sample of the decisions the fit makes, drawn from real places: bodies holding a random
/// set of minds are stood in areas of every kind of location, and every pairing the narration would
/// make there is recorded — who looks at what and whether it refuses, who thinks of which act, who
/// carries it out and how willingly, which reply each speaker voices, which implement serves.
///
/// <para>Two readers. <see cref="FitAudit"/> measures balance on it (how often a look is refused,
/// whether every mind is paired somewhere). And it is written out (<c>--fit-sample</c>) to be read
/// by eye: a table lookup has no opinion of its own, so an inconsistency is found by reading what it
/// decided — the <c>fit-data</c> skill has the procedure.</para>
///
/// <para>Deterministic for a seed: everything is drawn from <see cref="GameRng"/>.</para>
/// </summary>
public static class FitSample
{
    /// <summary>One pairing, as the narration would make it.</summary>
    public sealed class Decision
    {
        /// <summary>look, think, means, reply or tool.</summary>
        public string Kind { get; init; } = "";
        public string Where { get; init; } = "";
        /// <summary>What it is about, as the tables know it.</summary>
        public string Thing { get; init; } = "";
        public string? Act { get; init; }
        public string Mind { get; init; } = "";
        public double Fit { get; init; }
        /// <summary>looks / refuses; thinks / silent; eager … unwilling; says; apt … useless.</summary>
        public string Answer { get; init; } = "";
        public string? Standing { get; init; }
        /// <summary>The minds that came next, with their fit.</summary>
        public string? Next { get; init; }
        /// <summary>For a look: way, person, thing or item. How many minds stood for it.</summary>
        public string? Class { get; init; }
        public int? Among { get; init; }
    }

    /// <summary>A mind choosing from a list: the form the deleted choice judge was asked the same thing in, kept for reading the options and their scores side by side.</summary>
    public sealed class Question
    {
        /// <summary>Focus, KeepFocus, Goal, Means, Willingness or Reply.</summary>
        public string Judge { get; init; } = "";
        public string Mind { get; init; } = "";
        public string Place { get; init; } = "";
        public string Area { get; init; } = "";
        public string? Object { get; init; }
        public string? Act { get; init; }
        public string[] Options { get; init; } = Array.Empty<string>();
        public double[] Scores { get; init; } = Array.Empty<double>();
        /// <summary>The fit's own answer: the option it ranks first, or the word it answers with.</summary>
        public string Answer { get; init; } = "";
    }

    public sealed class Sample
    {
        public List<Decision> Decisions { get; } = new();
        public List<Question> Questions { get; } = new();
        public int Scenes, Standings;
        /// <summary>Elements that afford a plain act (one that takes no bent), and those of them no mind thinks of any act about.</summary>
        public int Actionable, Unthought;
        /// <summary>Acts thought of, and those of them every candidate means refuses.</summary>
        public int Thought, Unwilling;
        /// <summary>Every act met, as a verb and what it was done to: what thinkers and means are compared over.</summary>
        public HashSet<(Type Verb, AspectProfile About)> Acts { get; } = new();
    }

    /// <summary>The minds one body holds, by office.</summary>
    public sealed record Kit(List<ModusMentis> All)
    {
        public List<ModusMentis> Observers { get; } = All.Where(m => m.Functions.Contains(ModusMentisFunction.Observation)).ToList();
        public List<ModusMentis> Thinkers  { get; } = All.Where(m => m.Functions.Contains(ModusMentisFunction.Thinking)).ToList();
        public List<ModusMentis> Means     { get; } = All.Where(m => m.Functions.Contains(ModusMentisFunction.Action)).ToList();
        public List<ModusMentis> Speakers  { get; } = All.Where(m => m.Functions.Contains(ModusMentisFunction.Speaking)).ToList();
    }

    /// <summary>What a character leaves childhood holding, give or take: five memories of two or three minds.</summary>
    public const int KitSize = 13;

    /// <summary>
    /// A random body's minds: <see cref="KitSize"/> of them, with at least one that looks, one that
    /// thinks and one that acts, as the childhood rules guarantee.
    /// </summary>
    public static Kit DrawKit(Random rng, IReadOnlyList<ModusMentis> all, int size = KitSize)
    {
        for (int attempt = 0; ; attempt++)
        {
            var kit = new Kit(all.OrderBy(_ => rng.Next()).Take(size).ToList());
            if ((kit.Observers.Count > 0 && kit.Thinkers.Count > 0 && kit.Means.Count > 0) || attempt > 50) return kit;
        }
    }

    public static List<ModusMentis> AllMinds()
        => ModusMentisRegistry.Instance.GetAllModiMentis().OrderBy(m => m.ModusMentisId, StringComparer.Ordinal).ToList();

    /// <summary>
    /// Draws the sample: <paramref name="perFactory"/> places of every kind of location,
    /// <paramref name="areasPerScene"/> areas of each, a new body in every area.
    /// </summary>
    public static Sample Draw(int perFactory = 2, int areasPerScene = 3)
    {
        var rng = GameRng.For("fit-sample");
        var all = AllMinds();
        var actor = new Protagonist();
        var sample = new Sample();

        foreach (var (label, build, samples) in VerbAudit.Factories())
        for (int id = 1; id <= Math.Min(samples, perFactory); id++)
        {
            Scene.Scene scene;
            try { scene = build(id); } catch { continue; }
            sample.Scenes++;
            ActionPathPlanner.Forget();
            string place = "a " + label.ToLowerInvariant().Replace('_', ' ');
            foreach (var area in scene.AllAreas.OrderBy(_ => rng.Next()).Take(areasPerScene))
            {
                var pov = new PoV(area, TimePeriod.Morning);
                SceneView view;
                try { view = scene.View(pov, actor); } catch { continue; }
                sample.Standings++;
                var kit = DrawKit(rng, all);
                string where = $"{label}#{id}/{area.DisplayName}";
                Looks(sample, rng, kit, view, where, place, area);
                foreach (var entry in view.Entries)
                    Thoughts(sample, rng, kit, entry, scene, pov, actor, where, place, area);
            }
        }
        ActionPathPlanner.Forget();
        Replies(sample, rng, all);
        Tools(sample);
        return sample;
    }

    // ── Looking ──────────────────────────────────────────────────────────────────────────────

    private static void Looks(Sample sample, Random rng, Kit kit, SceneView view, string where, string place, Area area)
    {
        var things = view.Entries.Select(e => e.Source).Distinct().ToList();
        if (things.Count == 0 || kit.Observers.Count == 0) return;
        var paired = MindPairing.Assign(things, kit.Observers, (m, t) => MindRules.Look(m, t));
        foreach (var thing in things)
        {
            if (!paired.TryGetValue(thing, out var p)) continue;
            var about = ElementAspects.Of(thing);
            sample.Decisions.Add(new Decision
            {
                Kind = "look", Where = where, Thing = Describe(thing, about), Mind = p.Mind.ModusMentisId, Fit = Round(p.Fit),
                Answer = MindRules.Looks(p) ? "looks" : "refuses",
                Standing = p.Standing == Standing.Open ? null : p.Standing.ToString(),
                Next = Next(kit.Observers, p.Mind, m => Fit.Observe(m, thing)),
                Class = thing switch { SceneNpc => "person", ItemElement => "item", Area => "way",
                                       ConnectorPointOfInterest and not LandscapePointOfInterest => "way", _ => "thing" },
                Among = kit.Observers.Count,
            });
        }

        // The same asked as a judge was: one mind, a few things, which holds it; and one thing, yes or no.
        var mind = kit.Observers[rng.Next(kit.Observers.Count)];
        var named = things.GroupBy(Phrase).Select(g => g.First()).OrderBy(_ => rng.Next()).Take(6).ToList();
        if (named.Count >= 3)
        {
            var scores = named.Select(t => Round(Fit.Observe(mind, t))).ToArray();
            sample.Questions.Add(new Question
            {
                Judge = "Focus", Mind = mind.ModusMentisId, Place = place, Area = AreaWords(area),
                Options = named.Select(Phrase).ToArray(), Scores = scores,
                Answer = scores.Max() >= Fit.ObserveAccept ? Phrase(named[Array.IndexOf(scores, scores.Max())]) : "(none)",
            });
        }
        var one = things[rng.Next(things.Count)];
        sample.Questions.Add(new Question
        {
            Judge = "KeepFocus", Mind = mind.ModusMentisId, Place = place, Area = AreaWords(area), Object = Phrase(one),
            Scores = new[] { Round(Fit.Observe(mind, one)) },
            Answer = MindRules.Looks(MindRules.Look(mind, one)!.Value) ? "yes" : "no",
        });
    }

    // ── Thinking and carrying out ────────────────────────────────────────────────────────────

    private static void Thoughts(Sample sample, Random rng, Kit kit, SceneViewEntry entry, Scene.Scene scene, PoV pov,
                                 PartyMember actor, string where, string place, Area area)
    {
        var acts = entry.ApplicableVerbs.Where(a => a.Verb is not IgnoreVerb).ToList();
        if (acts.Count == 0 || kit.Thinkers.Count == 0) return;
        var about = ElementAspects.Of(entry.Source);
        string thing = Describe(entry.Source, about);
        var standings = kit.Thinkers.ToDictionary(m => m, m => MindRules.ThinkStandings(m, acts, scene, pov, actor, kit.Means));
        var paired = MindPairing.Assign(acts, kit.Thinkers,
            (m, a) => new Pairing(m, Fit.Think(m, a.Verb, about), standings[m][a]));

        // A thing that affords only what takes a bent (somebody's purse: a theft) is rightly left
        // alone by a body with no such bent, and is not counted among the things left unthought.
        bool plain = acts.Any(a => VerbProfiles.Of(a.Verb).Plainness > 0);
        if (plain) sample.Actionable++;
        foreach (var act in acts) sample.Acts.Add((act.Verb.GetType(), about));
        bool any = false;
        foreach (var act in acts)
        {
            if (!paired.TryGetValue(act, out var p)) continue;
            bool thinks = MindRules.Thinks(p);
            any |= thinks;
            sample.Decisions.Add(new Decision
            {
                Kind = "think", Where = where, Thing = thing, Act = $"{act.Verb.VerbId}: {act.Verbatim}",
                Mind = p.Mind.ModusMentisId, Fit = Round(p.Fit), Answer = thinks ? "thinks" : "silent",
                Standing = p.Standing == Standing.Open ? null : p.Standing.ToString(),
                Next = Next(kit.Thinkers, p.Mind, m => Fit.Think(m, act.Verb, about)),
            });
            if (!thinks) continue;

            // Who carries it out: the three best, and how willingly each.
            var pool = MindRules.MeansPool(act, kit.Means);
            var rulings = pool.ToDictionary(m => m, m => MindRules.Means(m, act, scene, pov, actor));
            var best = MindPairing.Best(pool, m => new Pairing(m, Fit.Act(m, act.Verb, about), rulings[m].Standing), 3);
            sample.Thought++;
            bool willing = false;
            foreach (var means in best)
            {
                var (w, _) = MindRules.WillingnessOf(means.Mind, act, about, rulings[means.Mind]);
                willing |= w != Willingness.Unwilling;
                sample.Decisions.Add(new Decision
                {
                    Kind = "means", Where = where, Thing = thing, Act = $"{act.Verb.VerbId}: {act.Verbatim}",
                    Mind = means.Mind.ModusMentisId, Fit = Round(means.Fit), Answer = w.ToString().ToLowerInvariant(),
                    Standing = means.Standing == Standing.Open ? null : means.Standing.ToString(),
                });
            }
            if (!willing) sample.Unwilling++;

            if (rng.Next(6) == 0 && pool.Count >= 3)
            {
                var some = pool.OrderBy(_ => rng.Next()).Take(6).ToList();
                var scores = some.Select(m => rulings[m].Standing == Standing.Barred ? -9 : Round(Fit.Act(m, act.Verb, about))).ToArray();
                sample.Questions.Add(new Question
                {
                    Judge = "Means", Mind = p.Mind.ModusMentisId, Place = place, Area = AreaWords(area), Object = Phrase(entry.Source),
                    Act = act.Verbatim, Options = some.Select(m => m.ModusMentisId).ToArray(), Scores = scores,
                    Answer = some[Array.IndexOf(scores, scores.Max())].ModusMentisId,
                });
                var asked = some[rng.Next(some.Count)];
                sample.Questions.Add(new Question
                {
                    Judge = "Willingness", Mind = asked.ModusMentisId, Place = place, Area = AreaWords(area), Object = Phrase(entry.Source),
                    Act = act.Verbatim, Scores = new[] { Round(Fit.Act(asked, act.Verb, about)) },
                    Answer = MindRules.WillingnessOf(asked, act, about, rulings[asked]).Willingness.ToString().ToLowerInvariant(),
                });
            }
        }
        if (!any && plain) sample.Unthought++;

        // One mind, the acts of one thing: which it would think of.
        if (acts.Count >= 3 && rng.Next(3) == 0)
        {
            var mind = kit.Thinkers[rng.Next(kit.Thinkers.Count)];
            var left = acts.Where(a => standings[mind][a] != Standing.Barred).GroupBy(a => a.Verbatim).Select(g => g.First())
                           .OrderBy(_ => rng.Next()).Take(6).ToList();
            if (left.Count >= 3)
            {
                var scores = left.Select(a => Round(Fit.Think(mind, a.Verb, about))).ToArray();
                sample.Questions.Add(new Question
                {
                    Judge = "Goal", Mind = mind.ModusMentisId, Place = place, Area = AreaWords(area), Object = Phrase(entry.Source),
                    Options = left.Select(a => a.Verbatim).ToArray(), Scores = scores,
                    Answer = scores.Max() >= Fit.ThinkAccept ? left[Array.IndexOf(scores, scores.Max())].Verbatim : "(none)",
                });
            }
        }
    }

    // ── Speaking ─────────────────────────────────────────────────────────────────────────────

    private static void Replies(Sample sample, Random rng, List<ModusMentis> all)
    {
        var speakers = all.Where(m => m.Functions.Contains(ModusMentisFunction.Speaking)).ToList();
        foreach (var tree in FitAudit.AllTrees())
        foreach (var line in FitAudit.LinesOf(tree))
        {
            if (line.Options.Count < 2) continue;
            var some = speakers.OrderBy(_ => rng.Next()).Take(3).ToList();
            foreach (var mind in some)
            {
                var scores = line.Options.Select(o => Fit.Reply(mind, o.About)).ToArray();
                int best = Array.IndexOf(scores, scores.Max());
                sample.Decisions.Add(new Decision
                {
                    Kind = "reply", Where = $"{tree.TreeId}/{line.NodeId}", Thing = $"{line.Options[best].OptionId} [{line.Options[best].About}]",
                    Act = line.Options[best].Intent, Mind = mind.ModusMentisId, Fit = Round(scores[best]), Answer = "says",
                    Next = string.Join(", ", line.Options.Select((o, i) => (o, i)).Where(x => x.i != best)
                                                 .Select(x => $"{x.o.OptionId} {scores[x.i]:0.00}")),
                });
            }
            if (rng.Next(3) == 0 && line.Options.Count <= 6)
            {
                var mind = some[0];
                var scores = line.Options.Select(o => Round(Fit.Reply(mind, o.About))).ToArray();
                sample.Questions.Add(new Question
                {
                    Judge = "Reply", Mind = mind.ModusMentisId, Place = tree.TreeId, Area = line.NodeId,
                    Object = line.ReplicaIndirect, Act = tree.DisplayName,
                    Options = line.Options.Select(o => o.Intent).ToArray(), Scores = scores,
                    Answer = line.Options[Array.IndexOf(scores, scores.Max())].Intent,
                });
            }
        }
    }

    // ── Implements ───────────────────────────────────────────────────────────────────────────

    private static void Tools(Sample sample)
    {
        var implements = ItemRegistry.Instance.All.Where(ToolCombinationRules.IsCombinable).OrderBy(i => i.ItemId, StringComparer.Ordinal).ToList();
        foreach (var verb in VerbRegistry.Instance.GetAll().OrderBy(v => v.VerbId, StringComparer.Ordinal))
        {
            if (verb.ToolUse == ToolUsage.Excluded || VerbProfiles.Of(verb).Needs.Count == 0) continue;
            foreach (var item in implements)
            {
                int score = ToolFit.Score(verb, item);
                sample.Decisions.Add(new Decision
                {
                    Kind = "tool", Where = "", Thing = $"{item.ItemId} [{ItemAffordances.Of(item)}]", Act = verb.VerbId,
                    Mind = "", Fit = score, Answer = ToolFit.DegreeOf(score).ToString().ToLowerInvariant(),
                });
            }
        }
    }

    // ── Wording ──────────────────────────────────────────────────────────────────────────────

    private static double Round(double x) => Math.Round(x, 2);

    private static string Describe(Element thing, AspectProfile about)
        => $"{(thing is SceneNpc { Entity: NpcEntity e } ? e.Archetype.GetType().Name : thing.GetType().Name)} \"{thing.DisplayName}\" [{about}]";

    private static string Phrase(Element thing) => thing switch
    {
        SceneNpc { Entity: NpcEntity e } => "the " + e.Archetype.ArchetypeId.Replace('_', ' '),
        Area a                           => AreaWords(a),
        _                                => NeutralNarration.ThingPhrase(thing.DisplayName),
    };

    private static string AreaWords(Area area) => NeutralNarration.AreaPhrase(area.DisplayName);

    private static string? Next(List<ModusMentis> minds, ModusMentis taken, Func<ModusMentis, double> fit)
    {
        var rest = minds.Where(m => !ReferenceEquals(m, taken)).Select(m => (m, f: fit(m))).OrderByDescending(x => x.f).Take(2).ToList();
        return rest.Count == 0 ? null : string.Join(", ", rest.Select(x => $"{x.m.ModusMentisId} {x.f:0.00}"));
    }

    /// <summary>Writes the sample as JSON lines: every decision, then every question.</summary>
    public static void Write(Sample sample, string path)
    {
        var options = new JsonSerializerOptions { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull };
        using var w = new StreamWriter(path);
        foreach (var d in sample.Decisions) w.WriteLine(JsonSerializer.Serialize(d, options));
        foreach (var q in sample.Questions) w.WriteLine(JsonSerializer.Serialize(q, options));
    }
}
