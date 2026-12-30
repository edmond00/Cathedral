using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.Scene;
using Cathedral.Game.Scene.Verbs;

namespace Cathedral.Game.Narrative.Rules.Choice;

/// <summary>
/// A modus mentis with the <see cref="ModusMentisFunction.Will"/> function wants a few things. It is
/// another way to come to an act than thinking: once an element is observed, a will whose course
/// begins on it proposes that act, and the act is then carried out exactly as one a mind thought of
/// (observation, will, action, where the ordinary chain is observation, thinking, action). For each of
/// its targets there is one <b>course</b> (<see cref="ActionPathPlanner.Course"/>) — the shortest path
/// of actions to that target from any area the body walks to for nothing — and of that course the will
/// proposes only the first step.
///
/// <para><b>One course per target.</b> Walking by known ways is free, so every area the body could
/// walk to is as near as the one it stands in, and the will does not offer itself in each of them: a
/// course begins in one area, the one nearest its target in acts (between equally near ones, one
/// chosen once), and the will is offered there and nowhere else. A will with several targets may be
/// offered in several areas, one course each. The courses are planned again whenever the scene
/// changes (<see cref="ActionPathPlanner.Forget"/>).</para>
///
/// <para><b>It narrows nothing else.</b> A will bears Observation, Thinking or Action besides (rule
/// R2), and in those offices it is any other mind: it looks at what it fits, thinks of what it fits,
/// is ranked as a means by its fit. Two things follow from wanting: an act a will proposes is not
/// offered to the thinkers as well (<c>NarrativeController.WillClaims</c>), and asked to carry out a
/// step of its own course it does not refuse (<see cref="WillActionNeverRefusesItsPathRule"/>).</para>
///
/// <para>Only in exploration: the childhood reminescence and the get-up phase have one verb each, and
/// neither is a place to want something in.</para>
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

    /// <summary>Whether <paramref name="goal"/> is an act the will wants, or the first step of one of its courses.</summary>
    public static bool OnItsWay(ModusMentis mm, Scene.Scene scene, PoV pov, PartyMember actor, VerbAction goal)
        => ActionPathPlanner.IsGoal(mm.Will!, goal, actor)
           || CoursesOf(mm, scene, pov, actor).Any(c => ActionPathPlanner.SameAction(goal, c.First.Action));
}

/// <summary>
/// An action modus mentis with a will does not refuse a step of its own path — the goal itself, or the
/// way to it. The refusal is withheld and any imposed one lifted: what the body is asked to do is what
/// this mind wants. Refusals of circumstance (a locked door, a watching witness) are action rules and
/// still apply. Nothing more is granted: it is ranked among the means by its fit like any other
/// (<see cref="WillingnessOptions.HeldByWill"/>), and by its fit it is eager, willing or reluctant.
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
        // Withheld by another rule already, the act is one this mind is sent to for that rule's reason.
        bool already = offered.DeclineOption == null && offered.ImposedRefusal == null;
        return offered.WithoutDecline() with { ImposedRefusal = null, HeldByWill = !already };
    }
}
