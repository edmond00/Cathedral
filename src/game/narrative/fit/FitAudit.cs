using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using Cathedral.Game.Dialogue.Tree;
using Cathedral.Game.Npc;
using Cathedral.Game.Scene;
using Cathedral.Game.Scene.Verbs;

namespace Cathedral.Game.Narrative.Fit;

/// <summary>
/// The audit of the fit tables (<c>--fit-audit</c>): that every thing a mind can be paired with has
/// a row, that every row is written to its rules, and that the rows together are balanced. Headless
/// — it reads the registries and the tables, builds no scene and asks no model.
///
/// <para>It exists because every failure here is silent. A kind with no row is about nothing, so
/// every mind of one province refuses it and nothing says why; a mind whose weights sum to more
/// than its fellows' fits everything a little better and is simply chosen more.</para>
///
/// <para>A line starting <c>✗</c> fails the audit (<c>run_tests.sh</c> reads the mark).</para>
/// </summary>
public static partial class FitAudit
{
    private static readonly HashSet<Aspect> SpeechManners = new()
    {
        Aspect.Charm, Aspect.Plea, Aspect.Threat, Aspect.Mirth, Aspect.Comfort,
        Aspect.Candor, Aspect.Pride, Aspect.Sorrow, Aspect.Wrath,
    };

    public static string BuildReport(string? only = null)
    {
        var sb = new StringBuilder();
        sb.AppendLine("── Fit audit ─────────────────────────────────────────────────────────");
        sb.AppendLine();

        var failures = new List<string>();
        var notes = new List<string>();

        CheckFaults(failures);
        CheckMinds(failures, notes, sb);
        CheckElements(failures, notes, sb);
        CheckItems(failures, notes, sb);
        CheckVerbs(failures, notes, sb);
        CheckReplies(failures, notes, sb);
        if (failures.Count == 0 || only == "balance") CheckBalance(failures, notes, sb);
        else notes.Add("balance not measured while rows are missing or malformed");

        sb.AppendLine();
        if (notes.Count > 0)
        {
            sb.AppendLine($"Notes ({notes.Count}):");
            foreach (var n in notes) sb.AppendLine("  · " + n);
            sb.AppendLine();
        }
        if (failures.Count == 0)
            sb.AppendLine("Every mind, kind, archetype, item, verb and reply has a row, and every row keeps its rules.");
        else
        {
            sb.AppendLine($"{failures.Count} fault(s):");
            foreach (var f in failures) sb.AppendLine("  ✗ " + f);
        }
        return sb.ToString();
    }

    // ── Tables that could not be filled cleanly ──────────────────────────────────────────────

    private static void CheckFaults(List<string> failures)
    {
        foreach (var f in MindAffinities.Table.Faults) failures.Add($"MindAffinities: {f}");
        foreach (var f in ElementAspects.Kinds.Faults) failures.Add($"ElementAspects.Kinds: {f}");
        foreach (var f in ElementAspects.Archetypes.Faults) failures.Add($"ElementAspects.Archetypes: {f}");
        foreach (var f in ItemAffordances.Rows.Faults) failures.Add($"ItemAffordances: {f}");
    }

    // ── Minds ────────────────────────────────────────────────────────────────────────────────

    /// <summary>Whether a mind is ever fitted to anything: one that looks, thinks, acts or speaks.</summary>
    internal static bool IsFitted(ModusMentis mm)
        => mm.Functions.Any(f => f is ModusMentisFunction.Observation or ModusMentisFunction.Thinking
                                   or ModusMentisFunction.Action or ModusMentisFunction.Speaking
                                   or ModusMentisFunction.Will);

    private static void CheckMinds(List<string> failures, List<string> notes, StringBuilder sb)
    {
        var minds = ModusMentisRegistry.Instance.GetAllModiMentis().OrderBy(m => m.ModusMentisId).ToList();
        int rows = 0, broad = 0;
        foreach (var mm in minds)
        {
            var type = mm.GetType();
            if (!MindAffinities.Has(type))
            {
                failures.Add($"mind {type.Name} has no row in MindAffinities");
                continue;
            }
            rows++;
            var p = MindAffinities.Of(type);
            var positive = p.Listed.Where(l => l.Weight > 0).ToList();
            var averse = p.Listed.Where(l => l.Weight < 0).ToList();
            if (p.Listed.Any(l => l.Weight == 0)) failures.Add($"mind {type.Name}: a weight of 0 is not a weight");
            if (averse.Any(l => l.Weight == -1)) failures.Add($"mind {type.Name}: an aversion is -2 or -3");
            if (averse.Count > 2) failures.Add($"mind {type.Name}: {averse.Count} aversions (at most 2)");
            if (p.Rest == 1)
            {
                broad++;
                if (p.Total != MindAffinities.BroadReach)
                    failures.Add($"mind {type.Name}: a broad mind's positive weights sum to {MindAffinities.BroadReach}, not {p.Total}");
                if (positive.Count is < 3 or > 5)
                    failures.Add($"mind {type.Name}: a broad mind lists 3 to 5 aspects, not {positive.Count}");
                if (positive.Count(l => l.Weight == 3) > 1)
                    failures.Add($"mind {type.Name}: a broad mind has at most one 3");
            }
            else
            {
                if (p.Total != MindAffinities.Reach)
                    failures.Add($"mind {type.Name}: positive weights sum to {MindAffinities.Reach}, not {p.Total}");
                if (positive.Count is < 5 or > 8)
                    failures.Add($"mind {type.Name}: lists 5 to 8 aspects, not {positive.Count}");
                int threes = positive.Count(l => l.Weight == 3);
                if (threes is < 1 or > 3)
                    failures.Add($"mind {type.Name}: one to three 3s, not {threes}");
            }
        }
        foreach (var type in MindAffinities.Table.Rows.Keys)
            if (minds.All(m => m.GetType() != type))
                notes.Add($"MindAffinities has a row for {type.Name}, which the registry does not hold");

        sb.AppendLine($"minds        {rows,4} of {minds.Count} have a row, {broad} broad "
                    + $"({(rows == 0 ? 0 : 100.0 * broad / rows):0}%)");
        if (rows > 0 && broad > rows * 0.20)
            failures.Add($"{broad} of {rows} minds are broad: over one in five, and a broad mind refuses nothing");
    }

    // ── Things ───────────────────────────────────────────────────────────────────────────────

    /// <summary>Every concrete class under <typeparamref name="T"/> in the game's assembly.</summary>
    internal static List<Type> ConcreteTypes<T>()
        => typeof(T).Assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && typeof(T).IsAssignableFrom(t))
            .OrderBy(t => t.Name).ToList();

    /// <summary>
    /// The element classes that are not a kind of thing: a person and an item are described through
    /// what they wrap, a section is never looked at, and the two bases are what an unwritten kind
    /// falls back to.
    /// </summary>
    private static readonly HashSet<Type> NotAKind = new()
    {
        typeof(SceneNpc), typeof(ItemElement), typeof(Section), typeof(PointOfInterest), typeof(Area),
        typeof(SleepingNpcPointOfInterest),
    };

    private static void CheckElements(List<string> failures, List<string> notes, StringBuilder sb)
    {
        var kinds = ConcreteTypes<Element>().Where(t => !NotAKind.Contains(t)).ToList();
        int have = 0;
        foreach (var type in kinds)
        {
            var row = ElementAspects.Kinds.Find(type);
            if (row == null) { failures.Add($"kind {type.Name} has no row in ElementAspects"); continue; }
            have++;
            if (ElementAspects.Kinds.HasOwn(type)) CheckThingRow(failures, $"kind {type.Name}", row, person: false);
        }
        sb.AppendLine($"kinds        {have,4} of {kinds.Count} have a row");

        var archetypes = ConcreteTypes<NpcArchetype>();
        have = 0;
        foreach (var type in archetypes)
        {
            var row = ElementAspects.Archetypes.Find(type);
            if (row == null) { failures.Add($"archetype {type.Name} has no row in ElementAspects"); continue; }
            have++;
            if (ElementAspects.Archetypes.HasOwn(type)) CheckThingRow(failures, $"archetype {type.Name}", row, person: true);
        }
        sb.AppendLine($"archetypes   {have,4} of {archetypes.Count} have a row");
    }

    private static void CheckThingRow(List<string> failures, string what, AspectProfile row, bool person)
    {
        if (row.Listed.Any(l => l.Weight <= 0)) failures.Add($"{what}: a thing's weights are 1 to 3");
        if (row.Listed.Count is < 2 or > 4) failures.Add($"{what}: lists 2 to 4 aspects, not {row.Listed.Count}");
        if (row.Listed.Count > 0 && row.Listed[0].Weight != 3) failures.Add($"{what}: the first aspect weighs 3");
        if (row.Total is < 4 or > 8) failures.Add($"{what}: a whole of 4 to 8, not {row.Total}");
        int speech = row.Listed.Count(l => SpeechManners.Contains(l.Aspect));
        if (speech > (person ? 1 : 1) && speech > 0 && row.Listed.Count(l => SpeechManners.Contains(l.Aspect)) > 1)
            failures.Add($"{what}: more than one manner of speaking on a thing");
    }

    // ── Items ────────────────────────────────────────────────────────────────────────────────

    private static void CheckItems(List<string> failures, List<string> notes, StringBuilder sb)
    {
        foreach (var kind in Enum.GetValues<ItemKind>())
            if (!ElementAspects.DescribedItemKinds.Contains(kind))
                failures.Add($"item kind {kind} has no row in ElementAspects");

        var items = ItemRegistry.Instance.All.OrderBy(i => i.ItemId).ToList();
        var combinable = items.Where(Cathedral.Game.Narrative.Rules.ToolCombinationRules.IsCombinable).ToList();
        int have = 0;
        foreach (var item in combinable)
        {
            if (ItemAffordances.Rows.Find(item.GetType()) == null)
                failures.Add($"item {item.GetType().Name} ({item.ItemId}) may be offered as an implement and has no row in ItemAffordances");
            else have++;
        }
        int nothing = items.Count(i => i.Kinds.Count == 0);
        sb.AppendLine($"implements   {have,4} of {combinable.Count} have a row ({items.Count} items, {nothing} of no kind)");
        if (nothing > 0) notes.Add($"{nothing} item(s) declare no ItemKind and so are about nothing when looked at (see --item-audit)");
    }

    // ── Verbs ────────────────────────────────────────────────────────────────────────────────

    private static void CheckVerbs(List<string> failures, List<string> notes, StringBuilder sb)
    {
        var verbs = ConcreteTypes<Verb>();
        int have = 0;
        foreach (var type in verbs)
        {
            if (!VerbProfiles.Rows.ContainsKey(type)) { failures.Add($"verb {type.Name} has no row in VerbProfiles"); continue; }
            have++;
            var p = VerbProfiles.Rows[type];
            if (p.Plainness is < 0 or > 2) failures.Add($"verb {type.Name}: plainness is 0 to 2");
            if (p.Needs.Values.Any(w => w is < 1 or > 3)) failures.Add($"verb {type.Name}: a need weighs 1 to 3");
        }
        sb.AppendLine($"verbs        {have,4} of {verbs.Count} have a row");

        foreach (var verb in VerbRegistry.Instance.GetAll())
        {
            var p = VerbProfiles.Of(verb);
            if (verb.ToolUse == ToolUsage.Excluded && p.Needs.Count > 0)
                failures.Add($"verb {verb.VerbId} admits no implement and names needs");
            if (verb.ToolUse == ToolUsage.Optional && p.Needs.Count == 0 && !verb.UsesFightingMedium)
                failures.Add($"verb {verb.VerbId} takes an implement and names no need: nothing improvised can ever serve it");
        }
    }

    // ── Dialogue replies ─────────────────────────────────────────────────────────────────────

    /// <summary>Every tree the game can open, the ones built per situation included.</summary>
    internal static List<DialogueTree> AllTrees()
    {
        var trees = DialogueTreeRegistry.Instance.All.OrderBy(t => t.TreeId).ToList();
        foreach (var crime in Enum.GetValues<Cathedral.Game.Dialogue.Affinity.CriminalAffinityType>())
            trees.Add(Cathedral.Game.Dialogue.Tree.Trees.CaughtRedHandedTreeFactory.Create(crime));
        trees.Add(new Cathedral.Game.Dialogue.Tree.Trees.FoundWaitingTree());
        return trees;
    }

    /// <summary>Every NPC line of <paramref name="tree"/>, each once.</summary>
    internal static IEnumerable<NpcLineNode> LinesOf(DialogueTree tree)
    {
        var seen = new HashSet<NpcLineNode>();
        var open = new Stack<NpcLineNode>();
        open.Push(tree.EntryNode);
        while (open.Count > 0)
        {
            var node = open.Pop();
            if (!seen.Add(node)) continue;
            yield return node;
            foreach (var option in node.Options)
                if (option.Next is NpcLineNode next) open.Push(next);
        }
    }

    private static void CheckReplies(List<string> failures, List<string> notes, StringBuilder sb)
    {
        int replies = 0, have = 0;
        foreach (var tree in AllTrees())
        foreach (var line in LinesOf(tree))
        {
            foreach (var option in line.Options)
            {
                replies++;
                string what = $"reply {tree.TreeId}/{line.NodeId}/{option.OptionId}";
                if (option.About.IsEmpty) { failures.Add($"{what} says nothing of itself (PlayerOption.As)"); continue; }
                have++;
                if (option.About.Listed.Any(l => l.Weight <= 0)) failures.Add($"{what}: a reply's weights are 1 to 3");
                if (option.About.Listed.Count is < 2 or > 3) failures.Add($"{what}: lists 2 or 3 aspects, not {option.About.Listed.Count}");
                if (option.About.Total is < 4 or > 6) failures.Add($"{what}: a whole of 4 to 6, not {option.About.Total}");
            }
            // Replies offered together are told apart by who voices which: two that say the same of
            // themselves are one reply.
            var described = line.Options.Where(o => !o.About.IsEmpty).ToList();
            for (int i = 0; i < described.Count; i++)
            for (int j = i + 1; j < described.Count; j++)
                if (Same(described[i].About, described[j].About))
                    failures.Add($"replies {tree.TreeId}/{line.NodeId}: '{described[i].OptionId}' and '{described[j].OptionId}' are written the same");
        }
        sb.AppendLine($"replies      {have,4} of {replies} say what they are");
    }

    private static bool Same(AspectProfile a, AspectProfile b)
        => a.Listed.Count == b.Listed.Count
        && a.Listed.All(l => b.Lists(l.Aspect) && b[l.Aspect] == l.Weight);

    // Balance: FitAudit.Balance.cs.
    static partial void CheckBalance(List<string> failures, List<string> notes, StringBuilder sb);
}
