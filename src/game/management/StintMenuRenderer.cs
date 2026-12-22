using OpenTK.Mathematics;
using Cathedral.Terminal;
using Cathedral.Game.Narrative;

namespace Cathedral.Game.Management;

/// <summary>
/// A menu that spends days: work and gathering. The player picks how many with a slider, over a
/// forecast of what they will bring. Confirming plays the time-passing beat — the bar just set refills
/// while a day counter climbs, and <see cref="GameClock"/> is advanced in step so the world's date
/// tracks what is on screen. Only once the bar is full is the outcome applied and shown, with a
/// Continue button.
/// </summary>
public abstract class StintMenuRenderer : BoxMenuRenderer
{
    protected enum Phase { Configure, Passing, Done }

    /// <summary>Real seconds the whole stint takes to play out, whatever its length in days.</summary>
    private const double AnimationSeconds = 2.0;
    /// <summary>Largest real-time step one frame may contribute. Caps the catch-up after a pause
    /// (ESC overlay, unfocused window) so the animation resumes instead of snapping to its end.</summary>
    private const double MaxFrameStepSeconds = 0.1;

    protected const int BoxW   = 56;
    private const int BarWidth  = 40;
    private const int ButtonGap = 6;

    protected static readonly Vector4 Good   = Config.Colors.White;
    private static readonly Vector4 Accent   = Config.Colors.BrightYellow;
    private static readonly Vector4 ChipBg   = Config.Colors.DarkGray20;

    // ── What a particular stint says and does ─────────────────────────────────

    /// <summary>Prefix of the hover ids, e.g. <c>work:leave</c>.</summary>
    protected abstract string IdPrefix { get; }
    /// <summary>The confirm button's hover id, after the prefix.</summary>
    protected abstract string ConfirmId { get; }
    protected abstract string ConfirmLabel { get; }
    /// <summary>The lines above the slider: the title, and what may stand under it.</summary>
    protected abstract IReadOnlyList<(string Text, Vector4 Color)> Heading();
    protected abstract string Question { get; }
    protected abstract string ForecastCaption { get; }
    protected abstract IReadOnlyList<(string Text, Vector4 Color)> Forecast();
    protected abstract string PassingTitle { get; }
    protected abstract string DoneTitle { get; }
    protected abstract IReadOnlyList<(string Text, Vector4 Color)> Results();
    /// <summary>Applies the stint, once every one of its days has passed on the clock.</summary>
    protected abstract void ApplyOutcome();

    // ── State ─────────────────────────────────────────────────────────────────

    private readonly int _minDays, _maxDays, _arrowStepDays;
    protected int   _days;
    protected Phase _phase = Phase.Configure;
    /// <summary>The day the stint was started on.</summary>
    protected double _startDay;
    private bool _dragging;

    // Time-passing animation: accumulated (not wall-clock) elapsed seconds, and how much of the
    // stint has already been fed to GameClock so the two never drift apart.
    private DateTime _lastTickUtc;
    private double   _animElapsed;
    private int      _daysAdvanced;

    private int _sliderRow = int.MinValue;
    private int _buttonsRow = int.MinValue;
    private int _leaveX0, _leaveX1;
    private int _confirmX0, _confirmX1;
    private int _continueRow = int.MinValue;
    private int _continueX0, _continueX1;

    protected StintMenuRenderer(TerminalHUD terminal, int minDays, int maxDays, int arrowStepDays, int startAt)
        : base(terminal, BoxW)
    {
        _minDays       = minDays;
        _maxDays       = maxDays;
        _arrowStepDays = arrowStepDays;
        _days          = startAt;
    }

    private int BarX0 => _boxX + (BoxW - BarWidth) / 2;

    // ── Input ─────────────────────────────────────────────────────────────────

    public void OnMouseMove(int x, int y)
    {
        _hoverX = x; _hoverY = y;

        if (_phase != Phase.Configure) return;

        // Drag the slider while the left button is held over the bar.
        if (_terminal.IsLeftMouseDown)
        {
            if (_dragging || (y >= _sliderRow - 1 && y <= _sliderRow + 1 && x >= BarX0 - 1 && x <= BarX0 + BarWidth))
            {
                _dragging = true;
                SetDays(DaysAtX(x));
            }
        }
        else _dragging = false;
    }

    private enum Control { None, Confirm, Leave, Minus, Plus, Bar, Continue }

    /// <summary>The control under (x, y). An arrow at its end does nothing, and so is none.</summary>
    private Control ControlAt(int x, int y)
    {
        if (_phase == Phase.Done)
            return y == _continueRow && x >= _continueX0 && x < _continueX1 ? Control.Continue : Control.None;
        if (_phase != Phase.Configure) return Control.None;   // while the days pass nothing is clickable

        if (y == _buttonsRow)
        {
            if (x >= _confirmX0 && x < _confirmX1) return Control.Confirm;
            if (x >= _leaveX0 && x < _leaveX1)     return Control.Leave;
        }
        if (y == _sliderRow)
        {
            if (x >= BarX0 - 4 && x < BarX0 - 1)                       return _days > _minDays ? Control.Minus : Control.None;
            if (x >= BarX0 + BarWidth + 1 && x < BarX0 + BarWidth + 4) return _days < _maxDays ? Control.Plus : Control.None;
            if (x >= BarX0 && x <= BarX0 + BarWidth)                   return Control.Bar;
        }
        return Control.None;
    }

    /// <summary>
    /// Stable identity of the clickable element under (x, y), or null when there is none — the same
    /// contract <c>SettingsMenuRenderer.GetHoveredControlId</c> has, so the controller's one
    /// "tick when the hovered element changes" rule covers these screens too.
    ///
    /// <para>The bar reports one id along its whole length rather than one per day, so dragging the
    /// slider is silent instead of a rattle — the arrows either side are the discrete controls.</para>
    /// </summary>
    public string? GetHoveredControlId(int x, int y) => ControlAt(x, y) switch
    {
        Control.Confirm  => $"{IdPrefix}:{ConfirmId}",
        Control.Leave    => $"{IdPrefix}:leave",
        Control.Minus    => $"{IdPrefix}:days-minus",
        Control.Plus     => $"{IdPrefix}:days-plus",
        Control.Bar      => $"{IdPrefix}:days-bar",
        Control.Continue => $"{IdPrefix}:continue",
        _                => null,
    };

    public void OnMouseClick(int x, int y)
    {
        switch (ControlAt(x, y))
        {
            case Control.Confirm:  Begin(); break;
            case Control.Minus:    SetDays(_days - _arrowStepDays); break;
            case Control.Plus:     SetDays(_days + _arrowStepDays); break;
            case Control.Bar:      SetDays(DaysAtX(x)); break;
            case Control.Leave:
            case Control.Continue: IsComplete = true; break;
        }
    }

    private int DaysAtX(int x)
        => _minDays + (int)Math.Round((double)(x - BarX0) / BarWidth * (_maxDays - _minDays));

    protected void SetDays(int d) => _days = Math.Clamp(d, _minDays, _maxDays);

    /// <summary>
    /// Starts the time-passing beat. The outcome is applied only once it finishes, so what it brings
    /// lands with the results box rather than before the bar has drawn a single frame.
    /// </summary>
    protected virtual void Begin()
    {
        _phase        = Phase.Passing;
        _startDay     = GameClock.Days;
        _animElapsed  = 0.0;
        _daysAdvanced = 0;
        _lastTickUtc  = DateTime.UtcNow;
    }

    /// <summary>Lets whatever is left of the stint pass at once, and applies it.</summary>
    protected void Finish()
    {
        AdvanceClockTo(_days);
        ApplyOutcome();
        _phase = Phase.Done;
    }

    private void AdvanceClockTo(int day)
    {
        if (day <= _daysAdvanced) return;
        GameClock.Advance(day - _daysAdvanced);
        _daysAdvanced = day;
    }

    // ── Render ────────────────────────────────────────────────────────────────

    public void Render()
    {
        // Transparent surround: the (dimmed) 3D world stays visible outside the box.
        _terminal.Fill(' ', Config.Colors.White, Outside);

        switch (_phase)
        {
            case Phase.Configure: RenderConfigure(); break;
            case Phase.Passing:   RenderPassing();   break;
            case Phase.Done:      RenderDone();      break;
        }
    }

    private void RenderConfigure()
    {
        var heading  = Heading();
        var forecast = Forecast();

        // (blank) heading… <break> duration / blank / slider <break(forecast)> lines… <break> buttons (blank)
        DrawBox(15 + heading.Count + forecast.Count);

        int y = _boxY + 2;   // one blank row under the top border
        DrawLines(ref y, heading);
        DrawSectionBreak(ref y);

        // Duration: label left, chosen value right (chip background).
        _terminal.Text(_boxX + 2, y, Question, Label, Bg);
        string daysChip = $" {DaysText(_days)} ";
        _terminal.Text(_boxX + BoxW - 2 - daysChip.Length, y, daysChip, Accent, ChipBg);
        y += 2;   // blank row between the question and the slider

        // Slider: [<]  ██████░░░░░░  [>]
        _sliderRow = y;
        DrawArrow(BarX0 - 4, y, "[<]", _days > _minDays);
        int filled = (int)Math.Round((double)(_days - _minDays) / (_maxDays - _minDays) * BarWidth);
        bool overBar = Hovers(y, BarX0, BarX0 + BarWidth + 1);
        for (int i = 0; i < BarWidth; i++)
        {
            // Highlight the cell the cursor would set if clicked here.
            bool hot = overBar && _hoverX == BarX0 + i;
            _terminal.Text(BarX0 + i, y, "█", hot ? Good : (i < filled ? Accent : Sep), Bg);
        }
        DrawArrow(BarX0 + BarWidth + 1, y, "[>]", _days < _maxDays);
        y++;

        DrawSectionBreak(ref y, ForecastCaption);
        DrawLines(ref y, forecast);

        DrawSectionBreak(ref y);
        DrawConfigureButtons(y);
    }

    /// <summary>
    /// The duration bar refills while the day counter climbs to the chosen stint.
    /// <see cref="GameClock"/> is advanced by the difference each frame — never in one jump — so it
    /// lands on exactly the chosen number of days when the bar completes.
    /// </summary>
    private void RenderPassing()
    {
        var now = DateTime.UtcNow;
        _animElapsed += Math.Clamp((now - _lastTickUtc).TotalSeconds, 0.0, MaxFrameStepSeconds);
        _lastTickUtc = now;

        double progress = Math.Clamp(_animElapsed / AnimationSeconds, 0.0, 1.0);
        AdvanceClockTo((int)Math.Round(progress * _days));

        // (blank) title (blank) bar (blank) counter (blank)
        DrawBox(7);
        int y = _boxY + 2;
        CenteredInBox(y, Truncate(PassingTitle, BoxW - 4), Title, Bg);
        y += 2;

        // Same geometry as the duration slider, so it reads as that bar filling up.
        int filled = (int)Math.Round(progress * BarWidth);
        for (int i = 0; i < BarWidth; i++)
            _terminal.Text(BarX0 + i, y, "█", i < filled ? Accent : Sep, Bg);
        y += 2;

        CenteredInBox(y, $"{_daysAdvanced} / {DaysText(_days)}", Value, Bg);

        if (progress >= 1.0) Finish();
    }

    private void RenderDone()
    {
        var lines = Results();

        // (blank) title <break> lines… <break> continue (blank)
        DrawBox(10 + lines.Count);

        int y = _boxY + 2;   // one blank row under the top border
        CenteredInBox(y++, DoneTitle, Title, Bg);
        DrawSectionBreak(ref y);
        DrawLines(ref y, lines);
        DrawSectionBreak(ref y);
        DrawContinue(y);
    }

    private void DrawLines(ref int y, IReadOnlyList<(string Text, Vector4 Color)> lines)
    {
        foreach (var (text, color) in lines)
            CenteredInBox(y++, Truncate(text, BoxW - 4), color, Bg);
    }

    private void DrawArrow(int x, int y, string label, bool enabled)
    {
        bool hov = enabled && Hovers(y, x, x + label.Length);
        Vector4 fg = enabled ? (hov ? BtnHovFg : Value) : Disabled;
        _terminal.Text(x, y, label, fg, hov ? BtnHovBg : Bg);
    }

    private void DrawConfigureButtons(int y)
    {
        const string leaveLabel = "[ Leave ]";
        _buttonsRow = y;

        int total = leaveLabel.Length + ButtonGap + ConfirmLabel.Length;
        _leaveX0   = _boxX + (BoxW - total) / 2;
        _leaveX1   = _leaveX0 + leaveLabel.Length;
        _confirmX0 = _leaveX1 + ButtonGap;
        _confirmX1 = _confirmX0 + ConfirmLabel.Length;

        bool hovLeave = Hovers(y, _leaveX0, _leaveX1);
        _terminal.Text(_leaveX0, y, leaveLabel, hovLeave ? BtnHovFg : BtnFg, hovLeave ? BtnHovBg : BtnBg);
        _terminal.Text(_confirmX0, y, ConfirmLabel, OkFg, Hovers(y, _confirmX0, _confirmX1) ? OkHovBg : OkBg);
    }

    private void DrawContinue(int y)
    {
        const string label = "[ Continue ]";
        _continueRow = y;
        _continueX0  = _boxX + (BoxW - label.Length) / 2;
        _continueX1  = _continueX0 + label.Length;
        _terminal.Text(_continueX0, y, label, OkFg, Hovers(y, _continueX0, _continueX1) ? OkHovBg : OkBg);
    }

    protected static string DaysText(int d) => d == 1 ? "1 day" : $"{d} days";
}
