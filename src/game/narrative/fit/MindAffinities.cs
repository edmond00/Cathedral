using System;
using System.Collections.Generic;
using System.Linq;

namespace Cathedral.Game.Narrative.Fit;

/// <summary>
/// What each modus mentis is drawn to and put off by: one <see cref="AspectProfile"/> a mind, the
/// same one for every office it holds. This table and <see cref="ElementAspects"/>,
/// <see cref="VerbProfiles"/> and a dialogue reply's own aspects are everything
/// <see cref="Fit"/> reads; nothing asks a model which mind suits what.
///
/// <para><b>How a row is written</b> (the <c>fit-data</c> skill has the whole of it):</para>
/// <list type="bullet">
/// <item>Positive weights sum to <see cref="Reach"/> for a mind of one province (<c>Add</c>) and to
/// <see cref="BroadReach"/> for one that turns to anything (<c>AddBroad</c>, at most one 3).
/// The same reach for every mind is what keeps one from fitting everything better than
/// another.</item>
/// <item>An aversion (-2, -3) is what the mind would refuse, not what it merely lacks: a refusal
/// is an event the player pays for.</item>
/// <item>The row is the mind's <c>MenuDescription</c> read against <see cref="Aspect"/>'s
/// definitions, nothing else: not what would be useful in play, not what its name suggests.</item>
/// </list>
///
/// <para>The rows are in <c>data/MindAffinities.*.cs</c>, one partial method each, split only so
/// that no file is too long to read through.</para>
/// </summary>
public static partial class MindAffinities
{
    /// <summary>What the positive weights of a mind of one province sum to.</summary>
    public const int Reach = 12;

    /// <summary>What the positive weights of a broad mind sum to; the rest of its reach is its <see cref="AspectProfile.Rest"/>.</summary>
    public const int BroadReach = 7;

    private static readonly Lazy<ProfileTable<ModusMentis>> _table = new(Build);

    private static ProfileTable<ModusMentis> Build()
    {
        var t = new ProfileTable<ModusMentis>();
        FillA(t); FillB(t); FillC(t); FillD(t); FillE(t); FillF(t);
        FillG(t); FillH(t); FillI(t); FillJ(t); FillK(t); FillCrafts(t); FillArt(t);
        return t;
    }

    // Each implemented in its own file under data/. A part not yet written is no error here: the
    // fit audit names every mind left without a row.
    static partial void FillA(ProfileTable<ModusMentis> t);
    static partial void FillB(ProfileTable<ModusMentis> t);
    static partial void FillC(ProfileTable<ModusMentis> t);
    static partial void FillD(ProfileTable<ModusMentis> t);
    static partial void FillE(ProfileTable<ModusMentis> t);
    static partial void FillF(ProfileTable<ModusMentis> t);
    static partial void FillG(ProfileTable<ModusMentis> t);
    static partial void FillH(ProfileTable<ModusMentis> t);
    static partial void FillI(ProfileTable<ModusMentis> t);
    static partial void FillJ(ProfileTable<ModusMentis> t);
    static partial void FillK(ProfileTable<ModusMentis> t);
    static partial void FillCrafts(ProfileTable<ModusMentis> t);
    static partial void FillArt(ProfileTable<ModusMentis> t);

    /// <summary>The table itself, for the audits.</summary>
    public static ProfileTable<ModusMentis> Table => _table.Value;

    /// <summary>The affinities of <paramref name="mind"/>; drawn to nothing when it has no row.</summary>
    public static AspectProfile Of(ModusMentis mind) => mind is IHasOwnAspects own ? own.OwnAspects : Of(mind.GetType());

    public static AspectProfile Of(Type mindType) => _table.Value.Find(mindType) ?? AspectProfile.Empty;

    /// <summary>Whether <paramref name="mindType"/> has a row of its own.</summary>
    public static bool Has(Type mindType) => _table.Value.HasOwn(mindType);
}
