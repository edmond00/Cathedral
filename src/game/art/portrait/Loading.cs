#nullable disable
// The loading animation: the render hands over what it has after every band of rows of every pass (and every step of
// the march), and each such picture is exposed, filmed with a fresh grain and cut into characters as the finished
// portrait is, so the face is seen being modelled: the depth closing in, the clay, the shadow, the light.
using System.Diagnostics;

using Cathedral.Game.AreaArt;

namespace Cathedral.Game.PortraitArt;

/// <summary>A picture of the render as it stands: its light, its two tints, what is figure.</summary>
sealed class Snap
{
    public double Ms; public string Stage; public float Progress;
    public float[] L, Y, P; public byte[] Fig;
    public int Front = -1; public float Hi;      // the row a pass has reached (-1: none); a fixed exposure (0: the figure's own)
}

/// <summary>
/// Turns the render's pictures into frames as it goes, at most one every <see cref="MinGapMs"/> of render time. Only
/// the picture is taken on the render's time (its clock stops for it); the frame is exposed, filmed and cut on a thread
/// of its own while the render goes on, one at a time, a picture taken while one is being made waiting for the next
/// chance. A frame costs some tens of milliseconds (the film's noise made once for them all, <see cref="Stock"/>);
/// nothing records when nobody watches (<see cref="Filming"/>).
/// </summary>
sealed class Recorder
{
    public double MinGapMs = 150;
    readonly Stopwatch clock = new();
    double last = double.NegativeInfinity;
    readonly int px; readonly ulong seed; readonly ParallelOptions po; readonly Action<Art> onFrame;
    readonly Stock stock = new();
    ulong count;
    Task inFlight = Task.CompletedTask;
    /// <summary>Whether frames are wanted now; null: always. Asked before each, so filming may start and stop midway.</summary>
    public Func<bool> Filming;

    public Recorder(int px, ulong seed, ParallelOptions po, Action<Art> onFrame)
    {
        this.px = px; this.seed = seed; this.onFrame = onFrame;
        this.po = new ParallelOptions { MaxDegreeOfParallelism = 1 };      // a frame's cut runs beside the render, not across it
    }
    public void Start() => clock.Start();

    public void Checkpoint(Func<Snap> make, bool force = false)
    {
        if (Filming != null && !Filming()) return;
        if (!inFlight.IsCompleted) return;
        double now = clock.Elapsed.TotalMilliseconds;
        if (now - last < (force ? MinGapMs * 0.4 : MinGapMs)) return;
        clock.Stop();
        try
        {
            var sn = make(); ulong grain = ++count;
            inFlight = Task.Run(() => onFrame(Loading.Frame(sn, px, seed, grain, po, stock)));
        }
        finally { last = now; clock.Start(); }
    }

    /// <summary>Waits for the frame being made, so that none is handed over after the portrait.</summary>
    public void Finish()
    {
        try { inFlight.Wait(); } catch (AggregateException) { }
    }
}

static class Loading
{
    /// <summary>How bright the line a pass has reached is drawn across the figure (the scan's head).</summary>
    public const float Head = 0.9f;

    public static Art Frame(Snap sn, int px, ulong seed, ulong grain, ParallelOptions po, Stock stock = null)
    {
        const int OUT = Cut.Cells * Cut.C;
        var L = Film.Expose(sn.L, sn.Fig, sn.Hi);
        if (sn.Front >= 0)
            for (int y = sn.Front; y < Math.Min(px, sn.Front + Math.Max(2, px / 160)); y++)
                for (int x = 0; x < px; x++) L[y * px + x] = MathF.Max(L[y * px + x], Head * (sn.Fig[y * px + x] != 0 ? 1 : 0.7f));
        float[] Y = sn.Y, P = sn.P;
        if (px != OUT) { L = Cut.Resize(L, px, OUT); Y = Cut.Resize(Y, px, OUT); P = Cut.Resize(P, px, OUT); }
        else { Y = (float[])Y.Clone(); P = (float[])P.Clone(); }
        Film.Push3(L, Y, P, OUT, OUT, new Rng(seed), new Rng(seed ^ (grain * 0x9E3779B97F4A7C15UL + 1)), stock: stock);
        var G = Glyphs.Default;
        var (g, fg, bg) = Cut.Fit(L, OUT, G, po: po);
        for (int i = 0; i < fg.Length; i++) { fg[i] *= 0.86f; bg[i] *= 0.86f; }
        return Cut.ToArt(sn.Stage, G, g, fg, bg, Cut.CellMean(Y, OUT), Cut.CellMean(P, OUT));
    }
}
