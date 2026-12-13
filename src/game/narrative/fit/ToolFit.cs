using System;
using System.Collections.Generic;
using Cathedral.Game.Scene.Verbs;

namespace Cathedral.Game.Narrative.Fit;

/// <summary>
/// How far an implement serves an act it was not made for. Each degree is cleared by a band of the
/// hand's proficiency (<c>ToolCombinationRules.BandFor</c>): the more of a detour the use is, the
/// more practised the hand has to be to make it.
/// </summary>
public enum ToolDegree
{
    /// <summary>It brings nothing to the act: refused at every band.</summary>
    Useless,
    /// <summary>A detour: it can be made to serve, clumsily. A High hand only.</summary>
    Makeshift,
    /// <summary>It does the work properly, if less well than the right tool. A Medium hand.</summary>
    Proper,
    /// <summary>It does what the right tool does. Any hand that can use a tool at all.</summary>
    Apt,
}

/// <summary>
/// What an item can physically do: a few <see cref="Affordance"/>s, each 1 to 3.
/// </summary>
public sealed class AffordanceProfile
{
    public static readonly AffordanceProfile None = new(Array.Empty<(Affordance, int)>());

    private readonly Dictionary<Affordance, int> _weights = new();

    public AffordanceProfile(IEnumerable<(Affordance Affordance, int Weight)> weights)
    {
        foreach (var (affordance, weight) in weights)
        {
            if (weight is < 1 or > 3)
                throw new ArgumentOutOfRangeException(nameof(weights), $"{affordance} weighs {weight}: an affordance is 1 to 3");
            if (!_weights.TryAdd(affordance, weight))
                throw new ArgumentException($"{affordance} is listed twice", nameof(weights));
        }
    }

    public int this[Affordance affordance] => _weights.GetValueOrDefault(affordance);
    public IReadOnlyDictionary<Affordance, int> Weights => _weights;
    public bool IsEmpty => _weights.Count == 0;

    public override string ToString()
        => _weights.Count == 0 ? "(nothing)" : string.Join(' ', System.Linq.Enumerable.Select(_weights, kv => $"{kv.Key}{kv.Value}"));
}

/// <summary>
/// The fit of an implement for an act: what it can do (<see cref="ItemAffordances"/>) against what
/// the verb can use (<see cref="VerbProfile.Needs"/>). It replaced the item critic, a language
/// model asked "does this give a meaningful advantage over bare hands?" of every improvised tool.
///
/// <para><b>The fit is the item's best single way of serving</b>: over every affordance the verb
/// names, the item's weight times the verb's, the highest taken. 9 is the made-for edge on the
/// act that wants an edge; 6 a proper one, or a made-for edge where an edge only helps; 3 and 4 a
/// thing pressed into service. Best single way, not a sum: a net does not fish better for also
/// being long.</para>
///
/// <para>This is asked only where nothing coded has already settled the matter
/// (<c>ToolCombinationRules.Resolve</c>): an item made for the act, a weapon in a blow, a
/// single-purpose thing offered for other work never reach it.</para>
/// </summary>
public static class ToolFit
{
    /// <summary>The item's best way of serving <paramref name="verb"/>, 0 to 9.</summary>
    public static int Score(Verb verb, Item item)
    {
        var has = ItemAffordances.Of(item);
        int best = 0;
        foreach (var (affordance, need) in VerbProfiles.Of(verb).Needs)
            best = Math.Max(best, need * has[affordance]);
        return best;
    }

    /// <summary>How far <paramref name="item"/> serves <paramref name="verb"/>.</summary>
    public static ToolDegree Degree(Verb verb, Item item) => DegreeOf(Score(verb, item));

    public static ToolDegree DegreeOf(int score)
        => score >= 9 ? ToolDegree.Apt
         : score >= 6 ? ToolDegree.Proper
         : score >= 3 ? ToolDegree.Makeshift
         :              ToolDegree.Useless;
}

/// <summary>
/// What each combinable item can physically do, by type. Only what may be offered as an implement
/// needs a row (<c>ToolCombinationRules.IsCombinable</c>: a tool, a weapon, a thing made for an
/// act, a trade's implement); <c>--fit-audit</c> names any such item without one.
///
/// <para>The rows are in <c>data/ItemAffordances.Rows.cs</c>. A row may be written for a base
/// class and a family shares it.</para>
/// </summary>
public static partial class ItemAffordances
{
    private static readonly Lazy<Table> _table = new(() => { var t = new Table(); Fill(t); return t; });

    static partial void Fill(Table t);

    /// <summary>The table itself, for the audits.</summary>
    public static Table Rows => _table.Value;

    /// <summary>What <paramref name="item"/> can do; nothing when it has no row.</summary>
    public static AffordanceProfile Of(Item item) => _table.Value.Find(item.GetType()) ?? AffordanceProfile.None;

    /// <summary>The rows, by item type. Filling never throws: a fault is recorded for the audit.</summary>
    public sealed class Table
    {
        private readonly Dictionary<Type, AffordanceProfile> _rows = new();
        private readonly List<string> _faults = new();

        public IReadOnlyDictionary<Type, AffordanceProfile> All => _rows;
        public IReadOnlyList<string> Faults => _faults;

        /// <summary>Writes the row of <typeparamref name="T"/>. No affordance at all is a row too: the item was considered and serves nothing.</summary>
        public void Add<T>(params (Affordance Affordance, int Weight)[] weights) where T : Item
        {
            if (_rows.ContainsKey(typeof(T))) { _faults.Add($"{typeof(T).Name} is written twice"); return; }
            try { _rows[typeof(T)] = new AffordanceProfile(weights); }
            catch (ArgumentException e) { _faults.Add($"{typeof(T).Name}: {e.Message}"); }
        }

        public AffordanceProfile? Find(Type type)
        {
            for (Type? t = type; t != null && t != typeof(object); t = t.BaseType)
                if (_rows.TryGetValue(t, out var row)) return row;
            return null;
        }

        public bool HasOwn(Type type) => _rows.ContainsKey(type);
    }
}
