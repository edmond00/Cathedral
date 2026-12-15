using System;

namespace Cathedral.Game.AreaArt;

/// <summary>
/// A picture as the scene box shows it: drawn glyph by glyph, as a text is written, in reading
/// order and quickly (<see cref="RevealMs"/>), every new glyph a tick. The first time a scene opens
/// it is revealed; opened again from the eye before the area's name it is whole at once. A mind's
/// picture over the text it writes (<see cref="Mind"/>) is shown the same way.
///
/// <para>The reveal runs on the clock from the first frame it is drawn, never on the frame count,
/// so it takes as long at any frame rate. A click on the box while it runs finishes it. Under
/// <c>--cli</c> (not <c>--record</c>) it is whole at once, as a walk is.</para>
///
/// <para>A place seen before at another hour is not drawn from the black: given the picture of the
/// hour it was last seen at (<see cref="From"/>), it shows that one whole and turns it into the hour
/// now cell by cell, in the time box's order (<see cref="DissolveOrder"/>), over the same time.</para>
/// </summary>
public sealed class ScenePicture
{
    /// <summary>How long a whole picture takes to appear.</summary>
    public const double RevealMs = 2500;

    /// <summary>The shortest gap between two ticks: a run of them at the reveal's pace is a buzz.</summary>
    public const long TickGapMs = 28;

    public Art Art { get; }

    /// <summary>The picture it dissolves from, the place at the hour it was last seen; null to reveal it from black.</summary>
    public Art? From { get; }

    /// <summary>What it is a picture of, for the CLI: the area's name and the hour, or the mind's name.</summary>
    public string Of { get; }

    /// <summary>
    /// The id of the mind it is the picture of (<see cref="MindPictures"/>), shown over the text that
    /// mind writes in a box sized to it; null for a place's picture, shown in the scene box.
    /// </summary>
    public string? Mind { get; init; }

    /// <summary>Whether it is a mind's picture and not a place's.</summary>
    public bool IsMind => Mind != null;

    private long _start = -1;
    private bool _whole;
    private int _lastShown;
    private long _lastTick;

    public ScenePicture(Art art, string of, bool whole = false, Art? from = null)
    {
        Art = art;
        Of = of;
        From = from is { } f && f.W == art.W && f.H == art.H && !ReferenceEquals(f, art) ? f : null;
        _whole = whole || (Cli.CliMode.IsActive && !Record.RecordMode.IsActive);
    }

    public int Total => Art.W * Art.H;

    /// <summary>How far the reveal or the dissolve has gone, 0 to 1. Starts the clock on its first read.</summary>
    private double Fraction
    {
        get
        {
            if (_whole) return 1;
            long now = Environment.TickCount64;
            if (_start < 0) _start = now;
            double f = Math.Min(1, (now - _start) / RevealMs);
            if (f >= 1) _whole = true;
            return f;
        }
    }

    /// <summary>
    /// How many cells are shown now, in reading order: all of them while dissolving, since every
    /// cell shows one hour or the other.
    /// </summary>
    public int Shown
    {
        get
        {
            double f = Fraction;
            return From != null ? Total : (int)Math.Min(Total, f * Total);
        }
    }

    /// <summary>
    /// While dissolving, which picture each cell shows now (the hour before until its turn comes);
    /// null once whole or when there is nothing to dissolve from.
    /// </summary>
    public Func<int, Art>? CellSource
    {
        get
        {
            if (From is not { } from) return null;
            float f = (float)Fraction;
            if (f >= 1) return null;
            var order = OrderFor(Art.W, Art.H);
            return k => order[k] > f ? from : Art;
        }
    }

    private static float[]? _order;
    private static float[] OrderFor(int w, int h)
        => _order is { } o && o.Length == w * h ? o : _order = DissolveOrder(w, h);

    /// <summary>
    /// When in a dissolve each cell turns: a scatter, leaning from the top down, as light comes over a
    /// place from the sky. A fixed hash, so the same in every run. The time box's too.
    /// </summary>
    public static float[] DissolveOrder(int w, int h)
    {
        var order = new float[w * h];
        for (int j = 0; j < h; j++)
        for (int i = 0; i < w; i++)
        {
            uint z = (uint)(i * 73856093) ^ (uint)(j * 19349663) ^ 0x9E3779B9u;
            z ^= z >> 13; z *= 0x5bd1e995; z ^= z >> 15;
            float noise = (z & 0xFFFF) / 65536f;
            order[j * w + i] = Math.Clamp(0.65f * noise + 0.35f * j / (float)h, 0f, 0.999f);
        }
        return order;
    }

    /// <summary>Whether every cell is shown.</summary>
    public bool Revealed => _whole || Fraction >= 1;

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
        bool fresh = false;
        if (From != null)
        {
            // A dissolve: a softer patter than the reveal, one tick a sixtieth of the way.
            int step = (int)(Fraction * 60);
            fresh = step > _lastShown;
            _lastShown = step;
        }
        else
        {
            int shown = Shown;
            for (int i = _lastShown; i < shown && !fresh; i++) fresh = Art.G[i] != ' ';
            _lastShown = shown;
        }
        if (!running || !fresh) return false;
        long now = Environment.TickCount64;
        if (now - _lastTick < TickGapMs) return false;
        _lastTick = now;
        return true;
    }
}
