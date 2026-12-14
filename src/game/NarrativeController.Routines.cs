// NarrativeController.Routines.cs — the routines of the place, played from its map: an icon on the
// card of each routine's area, and the replay a click on one makes — the tree goes back in, the
// protagonist walks by known ways to where the routine's hour was waited for, the hours pass, the
// walk goes on to the routine's area, and its menu opens over the map. Closing the menu leaves the
// party there, at that hour, and the tree grows again.
using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Routines;
using Cathedral.Game.Scene;

namespace Cathedral.Game;

public partial class NarrativeController
{
    /// <summary>
    /// A routine's menu is due: the protagonist stands in its area at its hour. Handed to the game
    /// controller as a <see cref="StartRoutineTransition"/>, which opens the menu over the map — the
    /// trade, the work, the bench, the gathering stay. The tree stays in until the menu is closed.
    /// </summary>
    private Routine? _pendingRoutine;

    /// <summary>
    /// Builds the place again with every item slot in place (no depletion), for a gathering routine's
    /// check, which counts the empty slots too. Set by the game controller; null leaves the live
    /// scene to answer.
    /// </summary>
    public Func<Scene.Scene?>? BuildCheckScene { get; set; }

    /// <summary>A routine being played: the tree goes back in, then the walks and the wait, then the menu.</summary>
    private sealed class RoutinePlay
    {
        public required Routine Routine { get; init; }
        public DateTime Start = DateTime.UtcNow;
        public int Frames;
        /// <summary>The tree is in and the walk has set out.</summary>
        public bool Started;
    }
    private RoutinePlay? _routinePlay;
    /// <summary>The last routine played, or stopped on the way, for <c>inspect map</c>.</summary>
    private string? _lastRoutine;

    /// <summary>Why each routine cannot be played now (null: it can), kept until the scene next changes.</summary>
    private readonly Dictionary<Routine, string?> _routineChecks = new(ReferenceEqualityComparer.Instance);
    private double _routineChecksDay = double.NaN;
    private Scene.Scene? _routineCheckScene;

    /// <summary>The routines learned in this place: the protagonist's, in its mental map, kind by kind.</summary>
    private IReadOnlyList<Routine> RoutinesHere
        => Exploring && _protagonist.MentalMapOf(_locationId) is { } map
            ? map.Routines.OrderBy(r => Array.IndexOf(RoutineCategories.All, r.Category)).ToList()
            : Array.Empty<Routine>();

    /// <summary>
    /// Why <paramref name="routine"/> cannot be played now, or null when it can: its area must be
    /// there and reached by ways the party knows from where the protagonist stands, and the kind's
    /// own check must pass (<see cref="Routine.Unavailability"/>) — the person there at the hour, the
    /// source still yielding, the station still to be used. The check reads the live scene, except a
    /// gathering's, which reads the place built with every slot in place.
    /// </summary>
    private string? RoutineCheck(Routine routine)
    {
        if (_routineChecksDay != GameClock.Days)
        {
            _routineChecks.Clear();
            _routineCheckScene = null;
            _routineChecksDay = GameClock.Days;
        }
        if (_routineChecks.TryGetValue(routine, out var why)) return why;
        return _routineChecks[routine] = CheckRoutine(routine);
    }

    private string? CheckRoutine(Routine routine)
    {
        if (!_minds.TryGetValue(_protagonist, out var own)) return "nobody here knows it";
        var area = routine.FindArea(_scene);
        if (area == null) return $"{routine.AreaName} is no longer there";
        if (area.Id != own.Pov.Where.Id && !Reach(own).ContainsKey(area)) return "no known way there";
        var scene = routine is GatherRoutine ? (_routineCheckScene ??= BuildCheckScene?.Invoke()) ?? _scene : _scene;
        return routine.Unavailability(new RoutineCheckContext(scene, _protagonist, GameClock.Days));
    }

    /// <summary>The scene changed: every routine is checked again when next drawn.</summary>
    private void ForgetRoutineChecks() => _routineChecks.Clear();

    /// <summary>
    /// Whether a click on <paramref name="routine"/>'s icon plays it: exploring, nobody of the party
    /// confronted, and the routine possible. Free, as a walk by known ways and a known hour are.
    /// </summary>
    private bool CanPlayRoutine(Routine routine)
        => Exploring && _frameConfronted.Count == 0 && _minds.ContainsKey(_protagonist) && RoutineCheck(routine) == null;

    /// <summary>The label under the pointer: what the routine is and at what hour, or why it cannot be played.</summary>
    private string RoutineLabel(Routine routine)
    {
        string hour = routine.Time.Label().ToLowerInvariant();
        string? why = _frameConfronted.Count > 0 ? "waits: confrontation" : RoutineCheck(routine);
        return why == null ? $"{routine.DisplayName} · {hour}" : $"{routine.DisplayName} · {why}";
    }

    /// <summary>
    /// Plays <paramref name="routine"/>: the protagonist is played if they were not, and the tree goes
    /// back in before anything moves (<see cref="AdvanceRoutine"/>).
    /// </summary>
    private void PlayRoutine(Routine routine)
    {
        if (!ReferenceEquals(_active, _protagonist)) Switch(_protagonist);
        _routinePlay = new RoutinePlay { Routine = routine };
        Console.WriteLine($"NarrativeController: playing the {routine.Category.CliId()} routine '{routine.Name}' "
                        + $"({routine.AreaName} / {routine.Time}, waited in '{routine.WaitAreaName}')");
    }

    /// <summary>
    /// Sets the routine going once the tree has gone back into its base: a walk to where its hour was
    /// waited for (or to its own area, when that place is out of reach or the routine was learned at
    /// the hour the visit opened at), the hours passing there, the walk on to its area — each step
    /// only when it is needed — and the menu. A walk stopped by somebody, or a wait cut short at
    /// night, ends it there.
    /// </summary>
    private void AdvanceRoutine()
    {
        if (_routinePlay is not { Started: false } play) return;
        play.Frames++;
        if (play.Frames < 2) return;
        if (_overlay.Withering && (DateTime.UtcNow - play.Start).TotalMilliseconds < WitherWaitMs) return;
        play.Started = true;

        var routine = play.Routine;
        var target = routine.FindArea(_scene);
        if (target == null) { EndRoutine(play, "its area is gone"); return; }

        Area? waitAt = null;
        if (routine.Time != Period)
        {
            var waited = routine.WaitAreaName.Length == 0 ? null
                       : _scene.AllAreas.FirstOrDefault(a => string.Equals(a.DisplayName, routine.WaitAreaName, StringComparison.OrdinalIgnoreCase));
            waitAt = waited != null && CanReach(waited) ? waited : target;
        }

        void Go(Area area, Action then)
            => WalkTo(area, () => { _scenesAsked.Add((area.Id, Period)); then(); },
                      stopped: () => EndRoutine(play, "the walk was stopped"));
        void Open()
        {
            // The world moved on the way: who stands where at this hour is checked once more.
            ForgetRoutineChecks();
            if (CheckRoutine(routine) is { } why) { EndRoutine(play, why); return; }
            _lastRoutine = $"routine {routine.Category.CliId()} played in {_pov.Where.DisplayName} at {Period}";
            Console.WriteLine($"NarrativeController: {_lastRoutine}");
            // Still held while the menu opens, so the map it is laid over has no tree on it; the
            // tree grows again when the narration resumes.
            _pendingRoutine = routine;
            _routinePlay = null;
        }
        void Onward() => Go(target, Open);

        if (waitAt != null)
            Go(waitAt, () => PassTimeTo(routine.Time, Onward, stopped: () => EndRoutine(play, "the wait was cut short")));
        else
            Onward();
    }

    /// <summary>The routine was not carried through: the party stays where it got to, and the tree grows again.</summary>
    private void EndRoutine(RoutinePlay play, string why)
    {
        if (!ReferenceEquals(_routinePlay, play)) return;
        _routinePlay = null;
        _lastRoutine = $"routine {play.Routine.Category.CliId()} stopped in {_pov.Where.DisplayName} at {Period}: {why}";
        Console.WriteLine($"NarrativeController: {_lastRoutine}");
    }
}
