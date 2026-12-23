using System;
using System.Collections.Generic;
using OpenTK.Mathematics;
using Cathedral.Terminal;
using Cathedral.Game.Narrative;

namespace Cathedral.Game.Management;

/// <summary>
/// The flow of the humors over the Humors tab's spirals: drops running along each queue from its
/// entry (index 0, where a new humor is secreted) to its end (where the oldest is spent), drawn in
/// the half cells OVER the art (<see cref="TerminalCell.FineOver"/>), so the humor symbols still
/// show under it. Decoration: it changes no rule and reads the queues only to colour itself.
///
/// <para>Built from the queue position maps and nothing else, so a new map flows with no work. The
/// channel of a queue is its cells in order, 0 to 48, laid in half cells, then on from the last
/// cell to the corner shared by every queue's end (the middle of the art, where the four meet).
/// No <c>Random</c>: where the drops stand is a function of the clock.</para>
///
/// <list type="bullet">
/// <item>the <b>entry</b> is a well that flares gold at each wave, and the wave runs out from it
/// along the channel, so where a queue starts and which way it runs is read at a glance;</item>
/// <item>the drops take the colour of the humor they are passing over, fade in at the well and
/// out at the end;</item>
/// <item>the <b>end</b> is where the flow stops: the corner in the middle while nothing blocks it,
/// or the front of the black bile stacked at the back of the queue, which is what is really spent
/// first (<see cref="HumorQueue.PeekConsumable"/>). The stack itself does not flow and is washed
/// a dark purple; a queue all black bile does not flow at all.</item>
/// </list>
/// </summary>
public sealed class HumorFlow
{
    // ── Motion ───────────────────────────────────────────────────
    private const float DropSpacing = 8f;   // half cells between two drops
    private const float DropSpeed   = 4f;   // half cells a second
    private const float WavePeriod  = 3.2f; // seconds between two waves leaving the well
    private const float WaveSpeed   = 38f;  // half cells a second
    private const float Fade        = 3f;   // half cells over which a drop appears and goes

    // ── Colour: within the three hues ────────────────────────────
    private static readonly Vector3 Wash      = new(0.80f, 0.72f, 0.50f); // pale greyish gold
    private static readonly Vector3 WellGlow  = new(0.98f, 0.82f, 0.36f); // gold
    private static readonly Vector3 Stuck     = new(0.40f, 0.10f, 0.50f); // dark purple
    private static readonly Vector3 White     = new(1f, 1f, 1f);

    private sealed class Channel
    {
        public required HumorQueuePositionMap Map;
        /// <summary>Half cells, art-relative, from the entry to the shared end.</summary>
        public required (int hx, int hy)[] Path;
        /// <summary>The queue index of the cell each half cell of <see cref="Path"/> lies in.</summary>
        public required int[] CellOf;
        public required (int x, int y) Entry;
    }

    private readonly List<Channel> _channels = new();
    private readonly HashSet<(int x, int y)> _cells = new();
    private readonly Dictionary<(int hx, int hy), float> _glow = new();
    private readonly Dictionary<(int hx, int hy), (float v, Vector3 ink)> _drops = new();

    /// <summary>Every art cell the flow is drawn over (each queue's cells).</summary>
    public IReadOnlyCollection<(int x, int y)> Cells => _cells;

    public HumorFlow(IEnumerable<HumorQueuePositionMap> maps)
    {
        var ordered = new List<(HumorQueuePositionMap map, (int x, int y)[] cells)>();
        foreach (var map in maps)
        {
            if (map.MaxIndex < 1) continue;
            var cells = new List<(int, int)>();
            for (int i = 0; i <= map.MaxIndex; i++)
            {
                if (!map.TryGetPosition(i, out int x, out int y)) { cells.Clear(); break; }
                cells.Add((x, y));
            }
            if (cells.Count < 2) continue;
            ordered.Add((map, cells.ToArray()));
        }
        if (ordered.Count == 0) return;

        // The shared end: the corner nearest the middle of every queue's last cell.
        float ex = 0, ey = 0;
        foreach (var (_, cells) in ordered) { ex += cells[^1].x + 0.5f; ey += cells[^1].y + 0.5f; }
        int cornerHx = (int)MathF.Round(ex / ordered.Count * 2f);
        int cornerHy = (int)MathF.Round(ey / ordered.Count * 2f);

        foreach (var (map, cells) in ordered)
        {
            var path = new List<(int, int)>();
            var cellOf = new List<int>();
            for (int i = 0; i < cells.Length; i++)
            {
                var (x, y) = cells[i];
                Add((2 * x, 2 * y), i);
                if (i + 1 < cells.Length)
                {
                    // Halfway to the next cell: the half cell that lies between the two.
                    var (nx, ny) = cells[i + 1];
                    int mx = (int)MathF.Floor(x + nx + 1f - 0.5f), my = (int)MathF.Floor(y + ny + 1f - 0.5f);
                    Add((mx, my), mx / 2 == x && my / 2 == y ? i : i + 1);
                }
                _cells.Add((x, y));
            }

            // On from the last cell to its quarter nearest the shared end, where the drops go.
            var (lx, ly) = cells[^1];
            int tx = 2 * lx + (cornerHx > 2 * lx ? 1 : 0);
            int ty = 2 * ly + (cornerHy > 2 * ly ? 1 : 0);
            var (hx, hy) = path[^1];
            int last = cells.Length - 1;
            while (hx != tx) { hx += Math.Sign(tx - hx); Add((hx, hy), last); }
            while (hy != ty) { hy += Math.Sign(ty - hy); Add((hx, hy), last); }

            _channels.Add(new Channel { Map = map, Path = path.ToArray(), CellOf = cellOf.ToArray(), Entry = cells[0] });

            void Add((int, int) h, int cell)
            {
                if (path.Count > 0 && path[^1] == h) return;
                path.Add(h);
                cellOf.Add(cell);
            }
        }
    }

    /// <summary>
    /// Draws the flow at <paramref name="seconds"/> over the cells <paramref name="shows"/> lets
    /// through (art-relative), the art drawn at (<paramref name="offX"/>, <paramref name="offY"/>).
    /// Writes only the half cells, never the art.
    /// </summary>
    public void Paint(TerminalHUD t, int offX, int offY, double seconds, HumorQueueSet queues, Func<int, int, bool> shows)
    {
        if (_channels.Count == 0) return;
        _glow.Clear();
        _drops.Clear();

        float wavePhase = (float)(seconds % WavePeriod);
        float wave = wavePhase * WaveSpeed;                                 // where the wave front stands
        float flare = MathF.Exp(-MathF.Pow(wavePhase / 0.22f, 2));          // the well, as a wave leaves it
        float run = (float)(seconds * DropSpeed);

        var fine = t.Fine;
        var clear = new Vector4(0f, 0f, 0f, 0f);

        foreach (var ch in _channels)
        {
            var queue = queues.GetByOrganId(ch.Map.OrganId);
            if (queue == null) continue;
            int cap = Math.Min(HumorQueue.Capacity, ch.Map.MaxIndex + 1);
            int depth = Math.Min(cap, queue.BlackBileStackDepth);
            int lastFlowing = cap - 1 - depth;   // -1: all black bile, nothing flows

            // The last half cell the flow reaches: the shared end, or the front of the stack.
            int end = -1;
            if (lastFlowing >= 0)
            {
                if (depth == 0) end = ch.Path.Length - 1;
                else
                    for (int k = 0; k < ch.Path.Length && ch.CellOf[k] <= lastFlowing; k++) end = k;
            }

            // The wave: a light running out from the well along the channel to its end, lighting
            // whole cells (the drops ride one lane of half cells, too thin to carry it). Under the
            // screen's dither a faint steady wash is lost, so only the crest is drawn.
            for (int k = 0; k < ch.Path.Length; k++)
            {
                if (k <= end)
                {
                    float dw = (k - wave) / 5f;
                    float a = 0.60f * MathF.Exp(-dw * dw);
                    if (a > 0.02f) GlowCell(ch.Path[k], a, Wash);
                }
                else if (ch.CellOf[k] > lastFlowing && ch.CellOf[k] < cap)
                    GlowCell(ch.Path[k], 0.28f, Stuck);     // black bile: still, corrupt
            }

            if (end < 0) continue;

            // The well: the entry's four half cells flare as each wave leaves them.
            var (wx, wy) = ch.Entry;
            GlowCell((2 * wx, 2 * wy), 0.26f + 0.60f * flare, WellGlow);

            // The drops, evenly spaced along what flows, wrapping from the end back to the well.
            float loop = MathF.Ceiling((end + 1) / DropSpacing) * DropSpacing;
            for (float o = 0; o < loop; o += DropSpacing)
            {
                float p = (o + run) % loop;
                if (p > end) continue;
                float life = MathF.Min(1f, MathF.Min(p / Fade, (end - p) / Fade + 0.34f));
                if (life <= 0f) continue;
                int k = (int)p;
                Drop(ch, k, life, queue);
                if (k >= 1) Drop(ch, k - 1, 0.45f * life, queue);
                if (k >= 2) Drop(ch, k - 2, 0.2f * life, queue);
                // The end glows as a drop reaches it: where the humor is spent.
                if (end - p < 3f) GlowCell(ch.Path[end], 0.20f + 0.50f * (1f - (end - p) / 3f), WellGlow);
            }
        }

        foreach (var (ax, ay) in _cells)
        {
            if (!shows(ax, ay)) continue;
            int tx = offX + ax, ty = offY + ay;
            for (int q = 0; q < 4; q++)
            {
                var h = (ax * 2 + q % 2, ay * 2 + q / 2);
                Vector4 bg = clear;
                if (_glow.TryGetValue(h, out float g) && g > 0f)
                {
                    // the strongest hue wins the cell; kept in _glowHue
                    bg = new Vector4(_glowHue[h], Math.Clamp(g, 0f, 1f));
                }
                char glyph = ' ';
                Vector4 fg = clear;
                if (_drops.TryGetValue(h, out var d))
                {
                    // A pale dot on a glow of its humor's colour: over a symbol of that same colour a
                    // dot of it alone could not be seen.
                    glyph = d.v > 0.7f ? '•' : '·';
                    fg = new Vector4(Vector3.Lerp(d.ink, White, 0.6f) * (0.5f + 0.5f * d.v), 1f);
                    float ga = 0.42f * d.v;
                    if (ga > bg.W) bg = new Vector4(d.ink, ga);
                }
                fine.SetCell(tx * 2 + q % 2, ty * 2 + q / 2, glyph, fg, bg);
            }
        }
        _glowHue.Clear();
    }

    private readonly Dictionary<(int hx, int hy), Vector3> _glowHue = new();

    /// <summary>Lights the four half cells of the art cell half cell <paramref name="h"/> lies in.</summary>
    private void GlowCell((int hx, int hy) h, float a, Vector3 hue)
    {
        int x = h.hx / 2 * 2, y = h.hy / 2 * 2;
        for (int q = 0; q < 4; q++) Glow((x + q % 2, y + q / 2), a, hue);
    }

    private void Glow((int hx, int hy) h, float a, Vector3 hue)
    {
        if (_glow.TryGetValue(h, out float had) && had >= a) return;
        _glow[h] = a;
        _glowHue[h] = hue;
    }

    private void Drop(Channel ch, int k, float v, HumorQueue queue)
    {
        var h = ch.Path[k];
        if (_drops.TryGetValue(h, out var had) && had.v >= v) return;
        // A drop is the humor it passes over, a little lit.
        int cell = Math.Clamp(ch.CellOf[k], 0, queue.Items.Count - 1);
        var c = queue.Items[cell].Color;
        _drops[h] = (v, Vector3.Lerp(new Vector3(c.X, c.Y, c.Z), White, 0.25f));
    }
}
