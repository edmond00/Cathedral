using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.Narrative.Rules.Choice;
using Cathedral.Game.Scene;
using Cathedral.Game.Scene.Verbs;

namespace Cathedral.Game.Narrative.Fit;

/// <summary>What the coded rules make of a mind for a thing. It ranks above any fit.</summary>
public enum Standing
{
    /// <summary>A rule forbids it: a principled mind and a crime, a faculty the body can no longer carry.</summary>
    Barred = 0,
    /// <summary>No rule speaks.</summary>
    Open = 1,
    /// <summary>A rule sends this mind to it: an unscrupulous mind and a crime, a speaker and a conversation.</summary>
    Favoured = 2,
}

/// <summary>A mind paired with a thing: how well it fits, and what the rules say.</summary>
public readonly record struct Pairing(ModusMentis Mind, double Fit, Standing Standing = Standing.Open, bool ByWill = false)
{
    /// <summary>Whether this pick ranks above <paramref name="other"/>: the rules first, then the fit, then a fixed order.</summary>
    public bool Beats(Pairing other)
    {
        if (Standing != other.Standing) return Standing > other.Standing;
        if (Math.Abs(Fit - other.Fit) > 1e-9) return Fit > other.Fit;
        if (Mind.Level != other.Mind.Level) return Mind.Level > other.Mind.Level;
        return string.CompareOrdinal(Mind.ModusMentisId, other.Mind.ModusMentisId) < 0;
    }
}

/// <summary>
/// Which mind goes with which thing. Every symbol of the narration that asks a mind for something
/// — a thing to look at, an act to think of, an act to carry out — is paired with its mind before
/// it is drawn, so the player sees whose it is under the pointer and no popup asks.
///
/// <para>The method is the same for looking and for thinking (<see cref="Assign{T}"/>):</para>
/// <list type="number">
/// <item>each thing takes its best mind, the same mind as often as it comes out best;</item>
/// <item>a mind left with nothing takes, from a mind holding several, the thing it fits best,
/// when it fits it well (<see cref="Fit.VarietyFloor"/>) and no rule ranks it under the holder:
/// variety, never bought with a worse standing or a refusal;</item>
/// <item>a will takes the thing its course begins with, whoever held it: a will must be seen
/// where it has something to want.</item>
/// </list>
///
/// <para>Pure: it reads the minds, the fit tables and what it is handed, and decides nothing about
/// the world. The controller hands it what stands in the place and draws what it answers.</para>
/// </summary>
public static class MindPairing
{
    /// <summary>
    /// Pairs each of <paramref name="things"/> with one of <paramref name="minds"/>.
    /// <paramref name="score"/> is a mind's pick for a thing, or null when it is no candidate for it
    /// at all. <paramref name="wills"/> each claim, of what <paramref name="claims"/> lists for them
    /// (best first), the first thing no other will has claimed. A thing no mind is a candidate for
    /// is left out of the answer.
    /// </summary>
    public static Dictionary<T, Pairing> Assign<T>(
        IReadOnlyList<T> things,
        IReadOnlyList<ModusMentis> minds,
        Func<ModusMentis, T, Pairing?> score,
        IReadOnlyList<ModusMentis>? wills = null,
        Func<ModusMentis, IEnumerable<(T Thing, Pairing Pick)>>? claims = null)
        where T : notnull
    {
        var paired = new Dictionary<T, Pairing>();
        var scores = new Dictionary<(ModusMentis, T), Pairing?>();
        Pairing? Score(ModusMentis m, T t) => scores.TryGetValue((m, t), out var p) ? p : scores[(m, t)] = score(m, t);

        // 1. The best mind for each thing.
        foreach (var thing in things)
        {
            Pairing? best = null;
            foreach (var mind in minds)
                if (Score(mind, thing) is { } p && (best is not { } b || p.Beats(b))) best = p;
            if (best is { } found) paired[thing] = found;
        }

        // 2. Variety: a mind with nothing takes from a mind with several.
        var held = minds.ToDictionary(m => m, m => paired.Values.Count(p => ReferenceEquals(p.Mind, m)));
        while (true)
        {
            (T Thing, Pairing Pick)? swap = null;
            foreach (var mind in minds)
            {
                if (held[mind] > 0) continue;
                foreach (var thing in things)
                {
                    if (!paired.TryGetValue(thing, out var holder) || held[holder.Mind] < 2) continue;
                    if (Score(mind, thing) is not { } p) continue;
                    if (p.Standing == Standing.Barred || p.Standing < holder.Standing || p.Fit < Fit.VarietyFloor) continue;
                    if (swap is not { } s || p.Beats(s.Pick)) swap = (thing, p);
                }
            }
            if (swap is not { } take) break;
            held[paired[take.Thing].Mind]--;
            held[take.Pick.Mind]++;
            paired[take.Thing] = take.Pick;
        }

        // 3. A will takes what its course begins with.
        if (wills != null && claims != null)
        {
            var claimed = new HashSet<T>();
            foreach (var will in wills)
                foreach (var (thing, pick) in claims(will))
                {
                    if (!claimed.Add(thing)) continue;
                    paired[thing] = pick with { ByWill = true };
                    break;
                }
        }
        return paired;
    }

    /// <summary>The <paramref name="count"/> best of <paramref name="minds"/> by <paramref name="score"/>, best first.</summary>
    public static List<Pairing> Best(IEnumerable<ModusMentis> minds, Func<ModusMentis, Pairing?> score, int count)
    {
        var picks = new List<Pairing>();
        foreach (var mind in minds)
            if (score(mind) is { } p) picks.Add(p);
        picks.Sort((a, b) => a.Beats(b) ? -1 : b.Beats(a) ? 1 : 0);
        return picks.Count > count ? picks.GetRange(0, count) : picks;
    }
}

/// <summary>What the coded rules of choice say of a means for an act.</summary>
public readonly record struct MeansRuling(Standing Standing, bool NeverRefuses, bool Eager, string? Reason);

/// <summary>
/// The coded rules of choice (<see cref="ChoiceRulesChecker"/>) read as a <see cref="Standing"/>.
/// The rules themselves are unchanged and still say what they always said — what a principled mind
/// is not offered, what an unscrupulous one never refuses — and <c>--crime-audit</c> still checks
/// them as filters. Here their answers rank the minds for a thing, above the fit: a mind a rule
/// bars never comes out ahead of one it leaves alone, however well it fits.
/// </summary>
public static class MindRules
{
    /// <summary>The whole scale a means may answer on, before any rule narrows it.</summary>
    public static readonly WillingnessOptions Scale = new(
        new[] { EagerStance, "willing to do it", "reluctant to do it" },
        DeclineOption: "unwilling to do it");

    private const string EagerStance = "eager to do it";

    /// <summary>
    /// What <paramref name="mind"/> may think of among <paramref name="offered"/>, the acts one
    /// element affords, by the rules of choice: each act it is left, with whether a rule narrowed
    /// the list toward it. <paramref name="means"/> are the acting minds the body holds (a discreet
    /// one lifts what a confrontation withholds).
    /// </summary>
    public static Dictionary<VerbAction, Standing> ThinkStandings(
        ModusMentis mind, IReadOnlyList<VerbAction> offered, Scene.Scene scene, PoV pov, PartyMember actor,
        IReadOnlyList<ModusMentis> means)
    {
        var ctx = new ChoiceRuleContext(scene, pov, actor, mind, Probe: true, Means: means);
        var all = offered.ToList<NarrativeAnchor>();
        var left = ChoiceRulesChecker.FilterGoals(all, ctx);
        // A list is narrowed TOWARD an act only by what sends the mind to it (an unscrupulous mind
        // to the crime, a speaker to the conversation). What a rule merely withholds — from every
        // mind under a confrontation, the crime from a principled one — favours nothing of the rest.
        var lawful = Avoids.Filter(Answers.Filter(all, ctx), ctx);
        var sent = Speaks.Filter(Prefers.Filter(lawful, ctx), ctx);
        var favoured = sent.Count < lawful.Count ? Standing.Favoured : Standing.Open;
        var standings = new Dictionary<VerbAction, Standing>();
        foreach (var act in offered)
            standings[act] = left.Contains(act) ? favoured : Standing.Barred;
        return standings;
    }

    private static readonly ConfrontedOffersOnlyAnswersRule Answers = new();
    private static readonly HighMoralityAvoidsCrimeRule Avoids = new();
    private static readonly LowMoralityPrefersCrimeRule Prefers = new();
    private static readonly SpeakingMindPrefersDialogueRule Speaks = new();

    // ── Looking ──────────────────────────────────────────────────────────────────────────────

    /// <summary>A living person of the speaking kind: what a speaking mind never turns from.</summary>
    public static bool IsPerson(Element? thing)
        => thing is SceneNpc { IsAlive: true, Entity: Npc.NpcEntity e } && e.Archetype.Species is HumanSpecies;

    /// <summary>
    /// <paramref name="mind"/> as the one to look at <paramref name="thing"/>: its fit, and favoured
    /// when it is a speaking mind and the thing a person, since speech is of people.
    /// </summary>
    public static Pairing? Look(ModusMentis mind, Element thing)
        => new Pairing(mind, Fit.Observe(mind, thing),
                       SpeakingPriority.Speaks(mind) && IsPerson(thing) ? Standing.Favoured : Standing.Open);

    /// <summary>Whether a mind paired with a thing looks at it when asked, or refuses.</summary>
    public static bool Looks(Pairing pairing)
        => pairing.Standing switch
        {
            Standing.Barred   => false,
            Standing.Favoured => true,
            _                 => pairing.ByWill || pairing.Fit >= Fit.ObserveAccept,
        };

    // ── Thinking ─────────────────────────────────────────────────────────────────────────────

    /// <summary>Whether a mind paired with an act thinks of it at all: an act its best mind would not want is not offered.</summary>
    public static bool Thinks(Pairing pairing)
        => pairing.Standing != Standing.Barred && (pairing.ByWill || pairing.Fit >= Fit.ThinkAccept);

    // ── Carrying out ─────────────────────────────────────────────────────────────────────────

    /// <summary>The minds that may carry <paramref name="act"/> out: for a conversation the speaking ones, when one is held.</summary>
    public static List<ModusMentis> MeansPool(VerbAction act, IReadOnlyList<ModusMentis> means)
    {
        if (!SpeakingPriority.IsDialogue(act)) return means.ToList();
        var speakers = means.Where(SpeakingPriority.Speaks).ToList();
        return speakers.Count > 0 ? speakers : means.ToList();
    }

    /// <summary>What the rules of choice say of <paramref name="mind"/> carrying <paramref name="act"/> out.</summary>
    public static MeansRuling Means(ModusMentis mind, VerbAction act, Scene.Scene scene, PoV pov, PartyMember actor)
    {
        var ctx = new ChoiceRuleContext(scene, pov, actor, mind, act, Probe: true);
        var left = ChoiceRulesChecker.FilterWillingness(Scale, ctx);
        if (left.ImposedRefusal != null) return new(Standing.Barred, false, false, left.ImposedRefusal);
        bool never = left.DeclineOption == null;
        bool eager = never && left.Stances.Count == 1 && left.Stances[0] == EagerStance;
        return new(never ? Standing.Favoured : Standing.Open, never, eager, null);
    }

    /// <summary>
    /// How willingly <paramref name="mind"/> carries <paramref name="act"/> out on something that is
    /// <paramref name="about"/>, the rules applied to what its fit comes to: a refusal a rule imposes,
    /// the eagerness of a will for its own act, and no refusal where a rule allows none.
    /// </summary>
    public static (Willingness Willingness, string? Reason) WillingnessOf(
        ModusMentis mind, VerbAction act, AspectProfile about, MeansRuling ruling)
    {
        if (ruling.Standing == Standing.Barred) return (Willingness.Unwilling, ruling.Reason);
        if (ruling.Eager) return (Willingness.Eager, null);
        var fitted = Fit.WillingnessOf(mind, act.Verb, about);
        if (fitted == Willingness.Unwilling && ruling.NeverRefuses) fitted = Willingness.Reluctant;
        return (fitted, null);
    }
}
