using System;
using System.Collections.Generic;

namespace Cathedral.Game.Narrative.Fit;

/// <summary>
/// A table from a content type to its <see cref="AspectProfile"/>, filled once at first use and
/// read-only after. Keyed by the <b>type</b>, so a row for a kind that was renamed or deleted is a
/// build error rather than a row nothing ever reads.
///
/// <para>A row may be written for a base class: <see cref="Find"/> walks up from the concrete type
/// to the nearest row, so a family shares one until a member is given its own.</para>
///
/// <para>Filling never throws. A second row for the same type is kept out and recorded in
/// <see cref="Faults"/>, which the fit audit prints and fails on: a table that threw from a static
/// initializer would take the game down at the first hover, with a
/// <c>TypeInitializationException</c> that names no row.</para>
/// </summary>
public sealed class ProfileTable<TBase> where TBase : class
{
    private readonly Dictionary<Type, AspectProfile> _rows = new();
    private readonly List<string> _faults = new();

    /// <summary>Every row as written, base-class rows included.</summary>
    public IReadOnlyDictionary<Type, AspectProfile> Rows => _rows;

    /// <summary>What went wrong while the table was filled: a type written twice, a weight out of range.</summary>
    public IReadOnlyList<string> Faults => _faults;

    /// <summary>Writes the row of <typeparamref name="T"/>: its aspects and their weights.</summary>
    public void Add<T>(params (Aspect Aspect, int Weight)[] weights) where T : TBase
        => Put(typeof(T), 0, weights);

    /// <summary>
    /// Writes the row of a mind that turns to anything: every aspect it does not list weighs 1
    /// (<see cref="AspectProfile.Rest"/>). For <see cref="MindAffinities"/> only.
    /// </summary>
    public void AddBroad<T>(params (Aspect Aspect, int Weight)[] weights) where T : TBase
        => Put(typeof(T), 1, weights);

    private void Put(Type type, int rest, (Aspect Aspect, int Weight)[] weights)
    {
        if (_rows.ContainsKey(type))
        {
            _faults.Add($"{type.Name} is written twice");
            return;
        }
        try { _rows[type] = new AspectProfile(weights, rest); }
        catch (ArgumentException e) { _faults.Add($"{type.Name}: {e.Message}"); }
    }

    /// <summary>The row of <paramref name="type"/> or of its nearest base class that has one; null when none does.</summary>
    public AspectProfile? Find(Type type)
    {
        for (Type? t = type; t != null && t != typeof(object); t = t.BaseType)
            if (_rows.TryGetValue(t, out var row)) return row;
        return null;
    }

    /// <summary>Whether <paramref name="type"/> has a row of its very own, not one inherited from a base.</summary>
    public bool HasOwn(Type type) => _rows.ContainsKey(type);
}
