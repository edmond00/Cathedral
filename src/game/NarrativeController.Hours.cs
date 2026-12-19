// NarrativeController.Hours.cs — the hours a member may pass the time to where they stand, for
// nothing: one symbol for each hour the area is known at, at the foot of its card, and the passage
// a click on one plays — the tree goes back in, the hours pass over the place's picture, and the
// tree grows again at the new hour.
using System;
using System.Linq;
using Cathedral.Game.Narrative;
using Cathedral.Game.Scene;

namespace Cathedral.Game;

public partial class NarrativeController
{
    /// <summary>
    /// The hours passing by a click on one of them, or on the way to a routine: the tree that stood
    /// goes back into its base first, then the time box plays the passage over the place's picture
    /// and closes by itself, and the tree grows again at the hour reached. Nothing is asked and
    /// nothing is told on the way.
    /// </summary>
    private sealed class HourShift
    {
        public required TimePeriod To { get; init; }
        /// <summary>What follows once the hour is reached.</summary>
        public Action? Then { get; init; }
        /// <summary>What follows instead when the wait was cut short (somebody came in at night).</summary>
        public Action? Stopped { get; init; }
        public DateTime Start = DateTime.UtcNow;
        public int Frames;
        /// <summary>The time box is up: the tree is in, and the hours are passing.</summary>
        public bool Passing;
    }
    private HourShift? _shift;
    /// <summary>The last passage of the hours made for nothing, for <c>inspect map</c>.</summary>
    private string? _lastShift;

    /// <summary>
    /// Whether the played member may pass the time to <paramref name="period"/> where they stand: an
    /// hour the area is known at, not the hour it is, while nobody holds them there.
    /// </summary>
    private bool CanPassTimeTo(TimePeriod period)
        => Exploring && period != Period && _frameConfrontation == null
        && _scene.KnownHoursOf(_pov.Where).Contains(period);

    /// <summary>
    /// Passes the hours to <paramref name="to"/> for nothing: no point, no roll. A wait through the
    /// night where the member trespasses in somebody's house ends at night, as any wait does
    /// (<see cref="WaitStopsAt"/>), and then <paramref name="stopped"/> follows in place of
    /// <paramref name="then"/>.
    /// </summary>
    private void PassTimeTo(TimePeriod to, Action? then = null, Action? stopped = null)
    {
        if (to == Period) { then?.Invoke(); return; }
        _shift = new HourShift { To = to, Then = then, Stopped = stopped };
        Console.WriteLine($"NarrativeController: passing the time to {to} in '{_pov.Where.DisplayName}'");
    }

    /// <summary>
    /// Opens the passage once the tree has gone back into its base: a frame for the wither to start,
    /// then as long as it takes, never longer than a walk waits for it. A tree already held back (a
    /// routine played puts it away before the hours pass) has nothing to wait for.
    /// </summary>
    private void AdvanceShift()
    {
        if (_shift is not { Passing: false } shift) return;
        shift.Frames++;
        if (shift.Frames < 2 && !_overlay.TreeHeld) return;
        if (_overlay.Withering && (DateTime.UtcNow - shift.Start).TotalMilliseconds < WitherWaitMs) return;
        shift.Passing = true;
        var from = Period;
        var (until, note) = WaitStopsAt(from, shift.To);
        ShowTimePassage(from, until, note, then: () => EndShift(shift, from, until), auto: true);
    }

    /// <summary>
    /// The hour reached: the calendar turns if the night did, the hour is applied to everybody, and a
    /// householder whose house the member stands in comes in at night. No scene is told — the hour is
    /// known here, and its picture is the one the passage ended on.
    /// </summary>
    private void EndShift(HourShift shift, TimePeriod from, TimePeriod until)
    {
        TurnTheDayIfWrapped(from, until);
        _scenesAsked.Add((_pov.Where.Id, until));
        _scene.SeenPeriods[_pov.Where.StableKey] = until;
        ApplyTimePeriod(until);
        if (until == TimePeriod.Night && Exploring)
        {
            foreach (var mind in _minds.Values)
                ConfrontationSelector.SummonHouseholder(_scene, mind.Pov, mind.Member.AffinityKey);
            ReconcileTrees();
        }
        _shift = null;
        bool cut = until != shift.To;
        _lastShift = $"hours from {from} to {until}" + (cut ? $" stopped (meant {shift.To})" : "") + $" in {_pov.Where.DisplayName}";
        Console.WriteLine($"NarrativeController: {_lastShift}");
        if (cut) shift.Stopped?.Invoke();
        else shift.Then?.Invoke();
    }
}
