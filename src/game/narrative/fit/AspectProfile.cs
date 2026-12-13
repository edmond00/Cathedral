using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Cathedral.Game.Narrative.Fit;

/// <summary>
/// A few <see cref="Aspect"/>s, each with a weight: what a thing is about (weights 1 to 3, how much
/// of it is that), or what a mind is drawn to and put off by (-3 to 3). Sparse and immutable; an
/// aspect not listed weighs nothing in a thing, and weighs the mind's <see cref="Rest"/> in a mind.
/// </summary>
public sealed class AspectProfile
{
    /// <summary>How many aspects there are, read once: the length of every dense array here.</summary>
    // First of the statics on purpose: Empty below is built from it.
    public static readonly int AspectCount = Enum.GetValues<Aspect>().Length;

    /// <summary>The profile of a thing nobody has described: about nothing, drawn to nothing.</summary>
    public static readonly AspectProfile Empty = new(Array.Empty<(Aspect, int)>(), 0);

    private readonly sbyte[] _weights = new sbyte[AspectCount];
    private readonly bool[] _listed = new bool[AspectCount];

    /// <summary>The aspects written out, in the order they were written.</summary>
    public IReadOnlyList<(Aspect Aspect, int Weight)> Listed { get; }

    /// <summary>
    /// A mind's affinity for every aspect it does not list: 0 for a mind of one province, 1 for a
    /// mind that will turn to anything. Always 0 in the profile of a thing.
    /// </summary>
    public int Rest { get; }

    /// <summary>The sum of the positive weights written out: a thing's whole, a mind's reach.</summary>
    public int Total { get; }

    public AspectProfile(IEnumerable<(Aspect Aspect, int Weight)> weights, int rest = 0)
    {
        var listed = new List<(Aspect, int)>();
        foreach (var (aspect, weight) in weights)
        {
            if (weight is < -3 or > 3)
                throw new ArgumentOutOfRangeException(nameof(weights), $"{aspect} weighs {weight}: a weight is -3 to 3");
            if (_listed[(int)aspect])
                throw new ArgumentException($"{aspect} is listed twice", nameof(weights));
            _listed[(int)aspect] = true;
            _weights[(int)aspect] = (sbyte)weight;
            listed.Add((aspect, weight));
            if (weight > 0) Total += weight;
        }
        Listed = listed;
        Rest = rest;
    }

    /// <summary>The weight of <paramref name="aspect"/>: as written, else <see cref="Rest"/>.</summary>
    public int this[Aspect aspect] => _listed[(int)aspect] ? _weights[(int)aspect] : Rest;

    /// <summary>Whether <paramref name="aspect"/> is written out here, at any weight.</summary>
    public bool Lists(Aspect aspect) => _listed[(int)aspect];

    public bool IsEmpty => Listed.Count == 0;

    /// <summary>
    /// The two profiles as one thing: weights added, capped at 3. A person who is also a danger, a
    /// thing that is also somebody's property.
    /// </summary>
    public AspectProfile With(params (Aspect Aspect, int Weight)[] more)
    {
        if (more.Length == 0) return this;
        var sum = Listed.ToDictionary(l => l.Aspect, l => l.Weight);
        foreach (var (aspect, weight) in more)
            sum[aspect] = Math.Clamp(sum.GetValueOrDefault(aspect) + weight, -3, 3);
        return new AspectProfile(sum.Select(kv => (kv.Key, kv.Value)), Rest);
    }

    public override string ToString()
    {
        var text = new StringBuilder();
        foreach (var (aspect, weight) in Listed)
        {
            if (text.Length > 0) text.Append(' ');
            text.Append(aspect).Append(weight >= 0 ? "+" : "").Append(weight);
        }
        if (Rest != 0) text.Append(text.Length > 0 ? " " : "").Append("rest+").Append(Rest);
        return text.Length == 0 ? "(nothing)" : text.ToString();
    }
}
