using System.Globalization;
using OpenTK.Mathematics;
using Cathedral.Terminal;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Routines;
using Cathedral.Game.Scene;
using Cathedral.Game.Scene.Verbs;

namespace Cathedral.Game.Management;

/// <summary>
/// The gathering phase, opened only by a Gather routine: how many days to stay at the source, and what
/// the stay will yield, which is simply how many times the source fills within it
/// (<see cref="GatherYield"/>). The slider, the time-passing beat and the results box are
/// <see cref="StintMenuRenderer"/>'s.
/// </summary>
public sealed class GatherMenuRenderer : StintMenuRenderer
{
    // A day takes what is there now; a year sees a wild source regrow forty times and a cultivated one
    // ten (ResourceRegen). The bar's forty cells are nine days apiece — one wild regrowth per cell.
    private const int MinDays = 1;
    private const int MaxDays = 360;

    private readonly Protagonist     _protagonist;
    private readonly GatherRoutine   _routine;
    private readonly PointOfInterest _source;
    private readonly Scene.Scene     _scene;
    private readonly IReadOnlyList<GatherSlot> _slots;
    private readonly double _regenDays;
    private GatherResult? _result;

    public GatherMenuRenderer(TerminalHUD terminal, Protagonist protagonist, GatherRoutine routine,
        Verb verb, PointOfInterest source, Scene.Scene scene)
        : base(terminal, MinDays, MaxDays, arrowStepDays: 5, startAt: 30)
    {
        _protagonist = protagonist;
        _routine     = routine;
        _source      = source;
        _scene       = scene;
        _slots       = GatherYield.Slots(routine, verb, source, scene, GameClock.Days);
        _regenDays   = source.RegenDays;
    }

    protected override string IdPrefix     => "gather";
    protected override string ConfirmId    => "stay";
    protected override string ConfirmLabel => "[ Gather ]";

    protected override IReadOnlyList<(string, Vector4)> Heading() => new[]
    {
        ($"Gathering at {_source.DisplayName}", Title),
        ($"{_routine.ItemName} · {_routine.AreaName} · {_routine.Time.Label().ToLowerInvariant()}", Label),
    };

    protected override string Question        => "How long will you stay?";
    protected override string ForecastCaption => "what the stay offers";
    protected override string PassingTitle    => $"You gather at {_source.DisplayName}…";
    protected override string DoneTitle       => $"— {DaysText(_days)} of gathering —";

    private GatherForecast ComputeForecast() => GatherYield.Forecast(_slots, GameClock.Days, _days);

    protected override IReadOnlyList<(string, Vector4)> Forecast()
    {
        int expected = ComputeForecast().Expected;
        var lines = new List<(string, Vector4)>
        {
            ($"it grows back every {DaysText((int)Math.Round(_regenDays))}", Value),
            expected == 0 ? ("nothing ripens in so short a stay", Disabled)
                          : ($"yield: {expected} × {_routine.ItemName}", Good),
        };
        if (_routine.NeedsTool)
            lines.Add(($"with your {_routine.ToolItemName}", Label));
        return lines;
    }

    protected override IReadOnlyList<(string, Vector4)> Results()
    {
        var lines = new List<(string, Vector4)>();
        if (_result!.Gathered == 0)
            lines.Add(("Nothing gathered.", Disabled));
        foreach (var (name, count) in _result.ByItem.OrderBy(kv => kv.Key))
            lines.Add(($"Gathered {count} × {name}", Good));
        if (_result.NoRoom > 0)
            lines.Add(($"{_result.NoRoom} left where they grew — no room to carry them", Label));
        return lines;
    }

    /// <summary>
    /// With animations off (<c>--playground</c>) the stay completes on the spot, so a script sees its
    /// result without waiting on a bar.
    /// </summary>
    protected override void Begin()
    {
        base.Begin();
        if (Config.AnimationsAreInstant) Finish();
    }

    /// <summary>The attempts are dated from the day the stay started, wherever the clock has got to.</summary>
    protected override void ApplyOutcome()
        => _result = GatherYield.Run(_slots, _scene, _protagonist, _startDay, _days);

    // ── CLI seams: the same actions, addressed by meaning ──────────

    public bool CliSetDays(int days)
    {
        if (_phase != Phase.Configure) return false;
        SetDays(days);
        return true;
    }

    public bool CliStart()
    {
        if (_phase != Phase.Configure) return false;
        Begin();
        if (_phase == Phase.Passing) Finish();   // a script does not watch the bar fill
        return true;
    }

    public bool CliContinue()
    {
        if (_phase != Phase.Done) return false;
        IsComplete = true;
        return true;
    }

    public bool CliLeave()
    {
        if (_phase != Phase.Configure) return false;
        IsComplete = true;
        return true;
    }

    /// <summary>The menu's numbers as assertable lines — see <c>inspect gather</c>.</summary>
    public List<string> CliLines()
    {
        var inv = CultureInfo.InvariantCulture;
        if (_phase == Phase.Done && _result != null)
            return new List<string>
            {
                $"gather phase=done days={_result.Days} gathered={_result.Gathered} noroom={_result.NoRoom}",
            };

        var f = ComputeForecast();
        return new List<string>
        {
            $"gather phase={(_phase == Phase.Configure ? "configure" : "staying")} days={_days} attempts={f.Attempts} "
          + $"expected={f.Expected} regen={_regenDays.ToString("0.#", inv)} "
          + $"source=\"{_source.DisplayName}\" item={_routine.ItemId} slots={_slots.Count}",
        };
    }
}
