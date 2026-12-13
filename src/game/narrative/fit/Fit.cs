using System;
using Cathedral.Game.Scene.Verbs;

namespace Cathedral.Game.Narrative.Fit;

/// <summary>How willingly a means carries an act out: what its fit for the act comes to.</summary>
public enum Willingness
{
    /// <summary>The act is this mind's own work: one easier.</summary>
    Eager,
    /// <summary>It will do it, as anybody would.</summary>
    Willing,
    /// <summary>It will, against its grain: one harder.</summary>
    Reluctant,
    /// <summary>It will not.</summary>
    Unwilling,
}

/// <summary>
/// How well a modus mentis suits a thing: the one number every pairing, ranking and refusal in the
/// narration is read from. It replaced a language model asked the same questions (the choice judge
/// and the item critic), whose answers were neither precise nor repeatable; this is a table lookup,
/// so every pair in a place can be scored before anything is drawn.
///
/// <para><b>The fit of a mind for a thing</b> is the mind's affinity averaged over what the thing is
/// about, each aspect counted by its weight in the thing (<see cref="Of"/>): 3 when everything the
/// thing is about is the mind's own, 0 when nothing is, below 0 when the mind is averse to it. A
/// broad mind (<see cref="AspectProfile.Rest"/> 1) reads 1 for anything it has no feeling about.
/// The scale is absolute on purpose: the thresholds below mean the same for every mind, so "the
/// best mind there is for this" can still be a poor one, and refuse.</para>
///
/// <para><b>An act</b> is a verb done to a thing, and both count: a mind for herbs thinks of
/// gathering a herb before it thinks of gathering a stone. A verb also has a
/// <see cref="VerbProfile.Plainness"/>, added whole: what anybody would think to do (walk through
/// a gap, pick a thing up) needs no bent, and what takes one (a theft, a blow) is thought of only
/// by a mind it suits.</para>
///
/// <para>Nothing here knows the coded rules (morality, discretion, a will's course): those rank
/// above any score, in <c>MindPairing</c>.</para>
/// </summary>
public static class Fit
{
    // ── Thresholds ───────────────────────────────────────────────────────────────────────────
    // One scale for all of them: 1 is "a mind with no feeling either way, about a plain thing".

    /// <summary>An observation is refused under this fit.</summary>
    public const double ObserveAccept = 1.0;

    /// <summary>A thinking icon is not offered at all under this fit: a mind does not think of what it would not want.</summary>
    public const double ThinkAccept = 1.0;

    /// <summary>At or above this fit a means is eager (one easier).</summary>
    public const double ActEager = 2.0;

    /// <summary>At or above this fit a means is willing.</summary>
    public const double ActWilling = 1.0;

    /// <summary>At or above this fit a means is reluctant (one harder); under it, it refuses.</summary>
    public const double ActReluctant = 0.5;

    /// <summary>
    /// The fit an unpaired mind needs for an element before it may take it from a mind paired with
    /// several (variety). Above the accept threshold: variety must not be bought with a refusal.
    /// </summary>
    public const double VarietyFloor = 1.5;

    /// <summary>How much of a thought's fit is the verb's; the rest is the thing's.</summary>
    public const double ThinkVerbShare = 0.5;

    /// <summary>How much of a means' fit is the verb's; the rest is the thing's. A means is a way of doing.</summary>
    public const double ActVerbShare = 0.7;

    // ── The number ───────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// <paramref name="mind"/>'s affinity averaged over what <paramref name="thing"/> is about. A
    /// thing about nothing reads the mind's <see cref="AspectProfile.Rest"/>.
    /// </summary>
    public static double Of(AspectProfile mind, AspectProfile thing)
    {
        if (thing.Total == 0) return mind.Rest;
        int sum = 0;
        foreach (var (aspect, weight) in thing.Listed)
            if (weight > 0) sum += mind[aspect] * weight;
        return (double)sum / thing.Total;
    }

    /// <summary>The fit of <paramref name="mind"/> for looking at something that is <paramref name="about"/>.</summary>
    public static double Observe(ModusMentis mind, AspectProfile about) => Of(MindAffinities.Of(mind), about);

    /// <summary>The fit of <paramref name="mind"/> for thinking of <paramref name="verb"/> done to something that is <paramref name="about"/>.</summary>
    public static double Think(ModusMentis mind, Verb verb, AspectProfile about)
        => Act(mind, verb, about, ThinkVerbShare);

    /// <summary>The fit of <paramref name="mind"/> for carrying <paramref name="verb"/> out on something that is <paramref name="about"/>.</summary>
    public static double Act(ModusMentis mind, Verb verb, AspectProfile about)
        => Act(mind, verb, about, ActVerbShare);

    private static double Act(ModusMentis mind, Verb verb, AspectProfile about, double verbShare)
    {
        var affinities = MindAffinities.Of(mind);
        var profile = VerbProfiles.Of(verb);
        return profile.Plainness
             + verbShare * Of(affinities, profile.Aspects)
             + (1 - verbShare) * Of(affinities, about);
    }

    /// <summary>The fit of <paramref name="mind"/> for saying something that is <paramref name="about"/>.</summary>
    public static double Reply(ModusMentis mind, AspectProfile about) => Of(MindAffinities.Of(mind), about);

    /// <summary>What a means' fit for an act comes to.</summary>
    public static Willingness WillingnessOf(double fit)
        => fit >= ActEager     ? Willingness.Eager
         : fit >= ActWilling   ? Willingness.Willing
         : fit >= ActReluctant ? Willingness.Reluctant
         :                       Willingness.Unwilling;
}
