using System;

namespace Cathedral.Game.AreaArt;

/// <summary>
/// A picture as the scene box shows it: drawn glyph by glyph, as a text is written, in reading
/// order and quickly (<see cref="RevealMs"/>), every new glyph a tick. The first time a scene opens
/// it is revealed; opened again from the eye before the area's name it is whole at once.
///
/// <para>The reveal runs on the clock from the first frame it is drawn, never on the frame count,
/// so it takes as long at any frame rate. A click on the box while it runs finishes it. Under
/// <c>--cli</c> (not <c>--record</c>) it is whole at once, as a walk is.</para>
/// </summary>
public sealed class ScenePicture
{
    /// <summary>How long a whole picture takes to appear.</summary>
    public const double RevealMs = 2500;

    /// <summary>The shortest gap between two ticks: a run of them at the reveal's pace is a buzz.</summary>
    public const long TickGapMs = 28;

    public Art Art { get; }

    /// <summary>What it is a picture of, for the CLI: the area's name and the hour.</summary>
    public string Of { get; }

    private long _start = -1;
    private bool _whole;
    private int _lastShown;
    private long _lastTick;

    public ScenePicture(Art art, string of, bool whole = false)
    {
        Art = art;
        Of = of;
        _whole = whole || (Cli.CliMode.IsActive && !Record.RecordMode.IsActive);
    }

    public int Total => Art.W * Art.H;

    /// <summary>How many cells are shown now, in reading order. Starts the clock on its first read.</summary>
    public int Shown
    {
        get
        {
            if (_whole) return Total;
            long now = Environment.TickCount64;
            if (_start < 0) _start = now;
            int shown = (int)Math.Min(Total, (now - _start) / RevealMs * Total);
            if (shown >= Total) _whole = true;
            return shown;
        }
    }

    /// <summary>Whether every cell is shown.</summary>
    public bool Revealed => _whole || Shown >= Total;

    /// <summary>Shows the rest at once: a click on the box while it is being drawn.</summary>
    public void RevealAll() => _whole = true;

    /// <summary>
    /// Whether a tick is due now: a glyph that is not a blank appeared since the last frame, and the
    /// last tick is far enough behind.
    /// </summary>
    public bool TickDue()
    {
        // A picture whole from the start (shown again, or under the CLI) or finished by a click
        // makes no sound for what it shows at once.
        bool running = !_whole;
        int shown = Shown;
        bool fresh = false;
        for (int i = _lastShown; i < shown && !fresh; i++) fresh = Art.G[i] != ' ';
        _lastShown = shown;
        if (!running || !fresh) return false;
        long now = Environment.TickCount64;
        if (now - _lastTick < TickGapMs) return false;
        _lastTick = now;
        return true;
    }
}
