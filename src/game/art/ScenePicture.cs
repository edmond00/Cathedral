using System;

namespace Cathedral.Game.AreaArt;

/// <summary>
/// A picture as the scene box shows it: drawn glyph by glyph, as a text is written, in reading
/// order and quickly (<see cref="RevealMs"/>), in steps of <see cref="Config.NarrativeUI.RevealStepMs"/>
/// that each show the next stretch of glyphs with a tick (<see cref="TickDue"/>). The first time a
/// scene opens it is revealed; opened again from the eye before the area's name it is whole at
/// once. A mind's picture over the text it writes (<see cref="Mind"/>) is shown the same way, and
/// the text waits for it (<see cref="Narrative.Preview.TextReveal"/>).
///
/// <para>The reveal runs on the clock from the first frame it is drawn, never on the frame count,
/// so it takes as long at any frame rate. A click on the box while it runs finishes it. Once what is
/// to be written under it is ready (its first clause said, or its first words written where nothing
/// is said), the rest is drawn <see cref="Config.NarrativeUI.PictureHaste"/> times faster
/// (<see cref="Hasten"/>), from where it had got to. Under <c>--cli</c> (not <c>--record</c>, nor
/// <c>--picture-reveal</c>) it is whole at once, as a walk is.</para>
///
/// <para>It used to show as much as the clock said each frame and tick when 28 ms had passed since
/// the last tick: at sixty frames a second a step fell between two ticks one frame in two, and a
/// slow frame swallowed several. A step is a tick, and a step is wide enough to hear.</para>
///
/// <para>A place seen before at another hour is not drawn from the black: given the picture of the
/// hour it was last seen at (<see cref="From"/>), it shows that one whole and turns it into the hour
/// now cell by cell, in the time box's order (<see cref="DissolveOrder"/>), over the same time.</para>
/// </summary>
public sealed class ScenePicture
{
    /// <summary>How long a whole picture takes to appear.</summary>
    public const double RevealMs = 2500;

    /// <summary>How many steps a whole reveal or dissolve takes, one tick each.</summary>
    public static int Steps => (int)Math.Ceiling(RevealMs / Config.NarrativeUI.RevealStepMs);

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

    // The reveal's own clock: how far into RevealMs it has got, at the rate it was drawn at, and the
    // tick it was last read at (-1 before the first read, which starts it).
    private double _elapsed;
    private long _last = -1;
    private double _rate = 1;
    private readonly object _clock = new();
    // Whole: every cell shown. Silent: whole without having been drawn (shown again, under the CLI,
    // or finished by a click), which makes no sound for what it shows at once.
    private bool _whole, _silent;
    private int _lastStep;

    public ScenePicture(Art art, string of, bool whole = false, Art? from = null)
    {
        Art = art;
        Of = of;
        From = from is { } f && f.W == art.W && f.H == art.H && !ReferenceEquals(f, art) ? f : null;
        _whole = _silent = whole || (Cli.CliMode.IsActive && !Record.RecordMode.IsActive && !Config.Debug.PictureRevealForced);
    }

    public int Total => Art.W * Art.H;

    /// <summary>
    /// The step the reveal or the dissolve has reached, 1 to <see cref="Steps"/>: the first shows at
    /// once, the last falls on <see cref="RevealMs"/> of the reveal's clock, which runs faster once
    /// hastened. Starts the clock on its first read.
    /// </summary>
    private int Step
    {
        get
        {
            if (_whole) return Steps;
            lock (_clock)
            {
                long now = Environment.TickCount64;
                if (_last >= 0) _elapsed += (now - _last) * _rate;
                _last = now;
                int step = (int)Math.Min(Steps, _elapsed / Config.NarrativeUI.RevealStepMs + 1);
                if (step >= Steps) _whole = true;
                return step;
            }
        }
    }

    /// <summary>
    /// Draws the rest <see cref="Config.NarrativeUI.PictureHaste"/> times faster, from the glyph it
    /// has reached: what is to be written under it is ready, and is not kept waiting for the picture
    /// at full length. Still a step a tick. Once is enough; asked again it changes nothing.
    /// </summary>
    public void Hasten()
    {
        if (_whole) return;
        lock (_clock)
        {
            if (_rate >= Config.NarrativeUI.PictureHaste) return;
            _ = Step;   // the time gone by so far counts at the rate it was drawn at
            _rate = Config.NarrativeUI.PictureHaste;
        }
    }

    /// <summary>Whether the rest was drawn faster (<see cref="Hasten"/>), for the CLI.</summary>
    public bool Hastened => _rate > 1;

    /// <summary>How far the reveal or the dissolve has gone, 0 to 1, in whole steps.</summary>
    private double Fraction => Step / (double)Steps;

    /// <summary>How many cells a reveal shows at a step.</summary>
    private int ShownAt(int step) => (int)Math.Min(Total, (long)Total * step / Steps);

    /// <summary>
    /// How many cells are shown now, in reading order: all of them while dissolving, since every
    /// cell shows one hour or the other.
    /// </summary>
    public int Shown
    {
        get
        {
            int step = Step;
            return From != null ? Total : ShownAt(step);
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
    public bool Revealed => _whole || Step >= Steps;

    /// <summary>Shows the rest at once: a click on the box while it is being drawn.</summary>
    public void RevealAll() => _whole = _silent = true;

    /// <summary>
    /// Whether a tick is due now: the reveal has taken a step since the last asked and it showed a
    /// glyph that is not a blank, or the dissolve turned a step's cells. One tick for the steps a
    /// slow frame took together, as they were drawn together. Asked once a frame.
    /// </summary>
    public bool TickDue()
    {
        if (_silent) return false;
        int step = Step;
        if (step <= _lastStep) return false;
        int from = ShownAt(_lastStep), to = ShownAt(step);
        _lastStep = step;
        if (From != null) return true;
        for (int i = from; i < to; i++)
            if (Art.G[i] != ' ') return true;
        return false;
    }
}
