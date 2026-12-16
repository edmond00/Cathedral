using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.Scene;
using Cathedral.Game.Scene.Verbs;

namespace Cathedral.Game.Narrative.Rules.Choice;

/// <summary>
/// A modus mentis with the <see cref="ModusMentisFunction.Will"/> function wants a few things, and at
/// every stage of the chain it holds an office in, it wants only those: for each of its targets, one
/// <b>course</b> (<see cref="ActionPathPlanner.Course"/>) — the shortest path of actions to that
/// target from any area the body walks to for nothing — and of that course, only the first step.
///
/// <para><b>One course per target.</b> Walking by known ways is free, so every area the body could
/// walk to is as near as the one it stands in, and the will does not offer itself in each of them: a
/// course begins in one area, the one nearest its target in acts (between equally near ones, one
/// chosen once), and the will is offered there and nowhere else. A will with several targets may be
/// offered in several areas, one course each. The courses are planned again whenever the scene
/// changes (<see cref="ActionPathPlanner.Forget"/>).</para>
/// <list type="bullet">
/// <item>observing, it is paired with the thing its course begins on, in the area the course begins
///       in, and looks at it with the course as its reason; named for anything else, it refuses and
///       names its first step;</item>
/// <item>thinking, it is offered no goal but the first step of a course that begins on the element
///       thought about (<see cref="CoursesFrom"/>, <c>ThinkingExecutor</c>). On any other element it
///       proposes nothing. A step on the way has its means judged like any goal's, and is tried again
///       with another means when one refuses it;</item>
/// <item>acting, when it bears the Action function it carries out the act it wants — the means is not
///       chosen — and never refuses a step of its own course (<see cref="WillActionNeverRefusesItsPathRule"/>);</item>
/// <item>speaking, it is any other modus mentis: one bearing the Speaking function replies in every
///       conversation, whatever its target, and one without it replies in none.</item>
/// </list>
/// When no course exists in this place, every stage refuses and says why: the will cannot be done
/// here, and the body would have to leave.
///
/// <para>Only in exploration. The childhood reminescence and the get-up phase have one verb each, and
/// a will that refused it would leave the player with no way onward.</para>
/// </summary>
public static class WillPriority
{
    /// <summary>Whether <paramref name="mm"/> chooses by its will here — a will, in an exploration phase.</summary>
    public static bool Steers(ModusMentis mm, Scene.Scene? scene)
        => mm.Will != null && scene?.Phase == NarrationPhase.Exploration;

    /// <summary>
    /// The will's courses, one for each target that can be reached in this place, in the order the
    /// targets are declared. <paramref name="pov"/> says where the body stands and at what hour; the
    /// courses are the same from any area it walks to for nothing.
    /// </summary>
    public static IReadOnlyList<ActionPath> CoursesOf(ModusMentis mm, Scene.Scene scene, PoV pov, PartyMember actor)
    {
        if (mm.Will is not { } will) return Array.Empty<ActionPath>();
        var courses = new List<ActionPath>();
        foreach (var target in will)
            if (ActionPathPlanner.Course(scene, pov, actor, target) is { } course) courses.Add(course);
        return courses;
    }

    /// <summary>The courses that begin in <paramref name="area"/>: what the will is offered for there.</summary>
    public static IReadOnlyList<ActionPath> CoursesFrom(ModusMentis mm, Scene.Scene scene, PoV pov, PartyMember actor, Area area)
        => CoursesOf(mm, scene, pov, actor).Where(c => c.Start == area.Id).ToList();

    /// <summary>
    /// The will's nearest course, or null when it cannot be done in this place: the fewest steps, and
    /// between equally short ones the target declared first. What a refusal names as the way on.
    /// </summary>
    public static ActionPath? PathOf(ModusMentis mm, Scene.Scene scene, PoV pov, PartyMember actor)
        => CoursesOf(mm, scene, pov, actor).OrderBy(c => c.Steps.Count).FirstOrDefault();

    /// <summary>Whether <paramref name="anchor"/>, an object not yet observed, offers the first step of <paramref name="course"/>.</summary>
    public static bool Begins(NarrativeAnchor anchor, ActionPath course)
        => anchor is ObservationObject o
           && o.SubOutcomes.OfType<VerbAction>().Any(a => ActionPathPlanner.SameAction(a, course.First.Action));

    /// <summary>Whether <paramref name="goal"/> is an act the will wants, or the first step of one of its courses.</summary>
    public static bool OnItsWay(ModusMentis mm, Scene.Scene scene, PoV pov, PartyMember actor, VerbAction goal)
        => ActionPathPlanner.IsGoal(mm.Will!, goal, actor)
           || CoursesOf(mm, scene, pov, actor).Any(c => ActionPathPlanner.SameAction(goal, c.First.Action));

    /// <summary>
    /// Whether a will carries its step out itself: it bears the Action function and the body can still
    /// use it. Otherwise the means is chosen as for any goal.
    /// </summary>
    public static bool ActsItself(ModusMentis mm) => mm.IsWill && mm.Functions.Contains(ModusMentisFunction.Action);
}

/// <summary>
/// An action modus mentis with a will does not refuse a step of its own path — the goal itself, or the
/// way to it. The refusal is withheld and any imposed one lifted: what the body is asked to do is what
/// this mind wants. Refusals of circumstance (a locked door, a watching witness) are action rules and
/// still apply.
///
/// <para>The act it wants, as against a step on the way, it is eager for, with no question asked: a mind
/// whose whole nature is wanting that act cannot be merely willing to do it (−1 difficulty).</para>
/// </summary>
public class WillActionNeverRefusesItsPathRule : IWillingnessRule
{
    public WillingnessOptions Filter(WillingnessOptions offered, ChoiceRuleContext ctx)
    {
        if (!WillPriority.Steers(ctx.ModusMentis, ctx.Scene)) return offered;
        if (ctx.Goal is not VerbAction goal) return offered;

        if (!WillPriority.OnItsWay(ctx.ModusMentis, ctx.Scene, ctx.PoV, ctx.Actor, goal)) return offered;

        if (!ctx.Probe)
            Console.WriteLine($"ChoiceRules: [{ctx.ModusMentis.DisplayName}] wills it — no refusal offered for its own path.");
        var assent = offered.WithoutDecline() with { ImposedRefusal = null };
        return WillPriority.ActsItself(ctx.ModusMentis) && ActionPathPlanner.IsGoal(ctx.ModusMentis.Will!, goal, ctx.Actor)
               && assent.Stances.Contains(EagerStance)
            ? assent with { Stances = new[] { EagerStance } }
            : assent;
    }

    private const string EagerStance = "eager to do it";
}
