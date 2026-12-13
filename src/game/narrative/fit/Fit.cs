using System;
using Cathedral.Game.Scene.Verbs;

namespace Cathedral.Game.Narrative.Fit;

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

    /// <summary>
    /// At or above this <b>bent</b> a means is eager (one easier). Read from the bent and not from
    /// the fit: a plain act is nobody's own work for being plain.
    /// </summary>
    public const double EagerBent = 1.5;

    /// <summary>
    /// At or above this fit a means is willing: it will do it, as anybody would. A little over 1:
    /// what is wholly plain (walking through a gap) any mind does willingly, and what takes some
    /// doing (a climb, a catch) a mind with no hold on it at all does reluctantly.
    /// </summary>
    public const double ActWilling = 1.2;

    /// <summary>At or above this fit a means is reluctant (one harder); under it, it refuses.</summary>
    public const double ActReluctant = 0.5;

    /// <summary>
    /// What an act that takes a bent (a verb of plainness 0: a theft, a blow) starts from: a little
    /// under nothing. A mind with no feeling either way reads 1 for it at most (a broad one), which
    /// is then short of thinking of it and of doing it willingly: such a mind does not think of
    /// stealing, and steals reluctantly when another mind thought of it.
    /// </summary>
    public const double BentNeeded = -0.25;

    /// <summary>
    /// The fit an unpaired mind needs for an element before it may take it from a mind paired with
    /// several (variety). Above the accept threshold: variety must not be bought with a refusal.
    /// </summary>
    public const double VarietyFloor = 1.25;

    /// <summary>
    /// How much of a thought's bent is the verb's, the rest being the thing's, by the verb's
    /// plainness (0, 1, 2). What anybody would do says little of who thinks of it: the mind for
    /// "look closer at the anvil" is the mind for anvils, not the mind for looking. What takes a
    /// bent chooses its mind by the act: a theft is thought of by a thief whatever is stolen.
    /// </summary>
    private static readonly double[] ThinkVerbShare = { 0.65, 0.5, 0.25 };

    /// <summary>The same for a means, which is a way of doing and so leans further to the verb.</summary>
    private static readonly double[] ActVerbShare = { 0.8, 0.7, 0.4 };

    /// <summary>
    /// How much of a fit is the mind's strongest hold on the thing, the rest being its affinity
    /// averaged over all the thing is about. See <see cref="Of"/>.
    /// </summary>
    public const double PeakShare = 0.5;

    // ── The number ───────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// How well <paramref name="mind"/> suits <paramref name="thing"/>: half its affinity averaged
    /// over what the thing is about, each aspect counted by its weight in the thing, and half its
    /// strongest single hold on it (the affinity for one aspect, scaled by how much of the thing
    /// that aspect is). 3 when everything the thing is about is the mind's own, 0 when nothing is,
    /// below 0 when the mind is averse to it. A thing about nothing reads the mind's
    /// <see cref="AspectProfile.Rest"/>.
    ///
    /// <para>The average alone refused too much. A blacksmith is a craft, a metal, a fire and a
    /// person; a mind that reads people has one of the four, and averaged over all of them came
    /// to less than a mind with no feeling at all. The strongest hold is what a faculty attends
    /// by: one real hook is enough to look. The average stays in so that a thing wholly the
    /// mind's own still ranks above one it merely touches, and so that an aversion to the rest
    /// still weighs.</para>
    /// </summary>
    public static double Of(AspectProfile mind, AspectProfile thing)
    {
        if (thing.Total == 0) return mind.Rest;
        int sum = 0;
        double peak = double.MinValue;
        foreach (var (aspect, weight) in thing.Listed)
        {
            if (weight <= 0) continue;
            int affinity = mind[aspect];
            sum += affinity * weight;
            peak = Math.Max(peak, affinity * weight / 3.0);
        }
        double mean = (double)sum / thing.Total;
        // An aversion is not softened by a hook elsewhere: the peak only ever lifts a mean that is
        // not already a refusal of the thing's main matter.
        return mean < 0 ? mean : PeakShare * peak + (1 - PeakShare) * mean;
    }

    /// <summary>
    /// How readily a way is looked at by a mind with no feeling for it: wholly. Any mind notes a
    /// door, a path, the next field over, so a way is refused only by a mind averse to it. A place
    /// whose one way on no mind would look at is a visit ended by a table.
    /// </summary>
    public const double WayPlainness = 1.0;

    /// <summary>
    /// How readily anything else is looked at by a mind with no feeling for it: half way. A mind
    /// with any real hold on the thing looks; one with none does not, and the look is refused.
    /// </summary>
    public const double ThingPlainness = 0.5;

    /// <summary>
    /// The fit of <paramref name="mind"/> for looking at something that is <paramref name="about"/>
    /// and is looked at with <paramref name="plainness"/> by anybody.
    /// </summary>
    public static double Observe(ModusMentis mind, AspectProfile about, double plainness = ThingPlainness)
        => plainness + Of(MindAffinities.Of(mind), about);

    /// <summary>The fit of <paramref name="mind"/> for looking at <paramref name="thing"/>.</summary>
    public static double Observe(ModusMentis mind, Cathedral.Game.Scene.Element thing)
        => Observe(mind, ElementAspects.Of(thing), ElementAspects.IsWay(thing) ? WayPlainness : ThingPlainness);

    /// <summary>
    /// The pull of <paramref name="mind"/> toward thinking of (<paramref name="acting"/> false) or
    /// carrying out (true) <paramref name="verb"/> on something that is <paramref name="about"/>:
    /// what the mind itself brings, before the act's plainness.
    /// </summary>
    public static double Bent(ModusMentis mind, Verb verb, AspectProfile about, bool acting)
        => Bent(MindAffinities.Of(mind), verb.GetType(), about, acting);

    public static double Bent(AspectProfile affinities, Type verb, AspectProfile about, bool acting)
    {
        var profile = VerbProfiles.Of(verb);
        double share = (acting ? ActVerbShare : ThinkVerbShare)[Math.Clamp(profile.Plainness, 0, 2)];
        return share * Of(affinities, profile.Aspects) + (1 - share) * Of(affinities, about);
    }

    /// <summary>What <paramref name="verb"/> adds to any mind's fit for it: its plainness, or <see cref="BentNeeded"/> when it has none.</summary>
    public static double Plainness(Verb verb)
    {
        int plainness = VerbProfiles.Of(verb).Plainness;
        return plainness == 0 ? BentNeeded : plainness;
    }

    /// <summary>The fit of <paramref name="mind"/> for thinking of <paramref name="verb"/> done to something that is <paramref name="about"/>.</summary>
    public static double Think(ModusMentis mind, Verb verb, AspectProfile about)
        => Plainness(verb) + Bent(mind, verb, about, acting: false);

    /// <summary>The fit of <paramref name="mind"/> for carrying <paramref name="verb"/> out on something that is <paramref name="about"/>.</summary>
    public static double Act(ModusMentis mind, Verb verb, AspectProfile about)
        => Plainness(verb) + Bent(mind, verb, about, acting: true);

    /// <summary>The fit of <paramref name="mind"/> for saying something that is <paramref name="about"/>.</summary>
    public static double Reply(ModusMentis mind, AspectProfile about) => Of(MindAffinities.Of(mind), about);

    /// <summary>
    /// How willingly <paramref name="mind"/> carries <paramref name="verb"/> out on something that is
    /// <paramref name="about"/>: refusal, reluctance and plain assent from the fit, eagerness from
    /// the bent alone.
    /// </summary>
    public static Willingness WillingnessOf(ModusMentis mind, Verb verb, AspectProfile about)
    {
        double bent = Bent(mind, verb, about, acting: true);
        double fit = Plainness(verb) + bent;
        return fit < ActReluctant ? Willingness.Unwilling
             : fit < ActWilling   ? Willingness.Reluctant
             : bent >= EagerBent  ? Willingness.Eager
             :                      Willingness.Willing;
    }
}
