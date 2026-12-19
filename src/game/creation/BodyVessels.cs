using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using OpenTK.Mathematics;
using Cathedral.Terminal;

namespace Cathedral.Game.Creation;

/// <summary>
/// The blood in a body's art: a network of arteries and veins grown inside the silhouette of any
/// <see cref="BodyArtData"/>, and the blood carried along it, drawn in the half cells of
/// <see cref="TerminalHUD.Fine"/> OVER the art (<see cref="TerminalHUD.MarkFineOver"/>), so the art's
/// own glyphs still drawn under every vessel. Decoration only: it decides nothing, and
/// <c>dump</c> reads the art as before.
///
/// <para><b>Generated, never drawn.</b> Nothing is authored per body: the network is grown from the
/// art's body cells alone, so a body added tomorrow bleeds with no work. In half cells, from the
/// heart (the cells of the subject's <see cref="Narrative.HeartOrgan"/>, found by type; the deepest
/// point of the body when the art has none):</para>
/// <list type="number">
/// <item>each body cell is given a cost to cross, high near the skin and noisy within, so a vessel
/// runs down the middle of a limb and meanders a little (<see cref="CrossCost"/>);</item>
/// <item>the great vessels go to the body's extremities, the cells furthest from the heart along the
/// body, each a local maximum of that distance (the crown, the hands, the feet, a tail's tip);</item>
/// <item>then twigs to a jittered grid of points through the body, on the same costs with the vessels
/// already laid made cheap, so each twig rides the nearest vessel and branches off it;</item>
/// <item>the veins the same way on a noise of their own, kept off the arteries and beside them.</item>
/// </list>
///
/// <para><b>Deterministic without a generator.</b> The noise and the jitter are a hash of the cell,
/// never a <c>Random</c>: the same body bleeds the same way in every run, and nothing touches
/// <c>GameRng</c>. Built once per art (<see cref="For"/>), some milliseconds.</para>
///
/// <para><b>Discreet, and in the three hues.</b> A vessel is a faint wash under the art, its
/// shape (arteries purple, veins a greyish purple); a drop of blood is a dot, a <c>•</c> with a
/// fading <c>·</c> tail, never a lit square; the heart's cells flush purple on
/// each beat, with the heartbeat's sound, and a pulse wave runs down the arteries. Blood is never
/// red here.</para>
/// </summary>
public sealed class BodyVessels
{
    // ── tuning ──────────────────────────────────────────────────────────────────────────────
    private const int ExtremityWindow = 6;        // half cells: a terminal is the furthest within this
    private const float ExtremitySpacing = 13f;   // half cells between two great vessels' tips
    private const int MaxExtremities = 36;
    private const int ArteryTwigGrid = 6;         // half cells between two twig targets
    private const int VeinTwigGrid = 8;
    private const int TwigClearance = 2;          // a twig target this close to a vessel is dropped
    private const int MaxTwigLength = 34;         // half cells; a twig longer than this is left out
    private const int LeadIn = 6;                 // half cells of the parent vessel a segment's blood starts in
    private const float ParticleSpacing = 11f;    // half cells between two drops on a segment
    private const float ArterySpeed = 10f;        // half cells a second, on average
    private const float VeinSpeed = 5.5f;
    private const float BeatPeriod = BeatSeconds;

    /// <summary>Seconds between two beats of the heart: seventy a minute. Each beat starts on a multiple of it.</summary>
    public const float BeatSeconds = 0.86f;

    // The dub after the lub, as the heartbeat's sound has it (Audio.UiSfxPlayer.HeartbeatDub).
    private const float DubPhase = Cathedral.Audio.UiSfxPlayer.HeartbeatDub / BeatSeconds;
    private const float JointShare = 0.2f;        // of a limb's length, from the end nearest the heart
    private const float MinElongation = 1.7f;     // a zone longer than wide by this has joints
    private const float WaveSpeed = 60f;          // half cells a second: the pulse wave down the arteries

    // ── colours (purple: r and b above g) ──────────────────────────────────────────────────────
    private static readonly Vector3 ArteryWash = new(0.46f, 0.03f, 0.68f);
    private static readonly Vector3 VeinWash = new(0.34f, 0.26f, 0.46f);
    private static readonly Vector3 ArteryDrop = new(0.76f, 0.36f, 1.00f);
    private static readonly Vector3 ArteryDropDim = new(0.52f, 0.06f, 0.74f);
    private static readonly Vector3 VeinDrop = new(0.60f, 0.52f, 0.72f);
    private static readonly Vector3 VeinDropDim = new(0.42f, 0.34f, 0.52f);
    private static readonly Vector3 HeartWash = new(0.72f, 0.08f, 1.00f);

    private static readonly ConditionalWeakTable<BodyArtData, BodyVessels> Cache = new();

    /// <summary>
    /// The network of <paramref name="art"/>, grown on first ask and kept with the art. The heart
    /// cells are art cells; null or empty grows it from the deepest point of the body instead.
    /// </summary>
    public static BodyVessels For(BodyArtData art, IReadOnlyCollection<(int x, int y)>? heart)
    {
        lock (Cache)
        {
            if (Cache.TryGetValue(art, out var v)) return v;
            v = new BodyVessels(art, heart);
            Cache.Add(art, v);
            return v;
        }
    }

    private readonly int _w, _h;                   // half-cell grid, twice the art each way
    private readonly byte[] _kind;                 // 0 none, 1 artery, 2 vein
    private readonly float[] _weight;              // 0..1, the share of the flow through a cell
    private readonly float[] _arc;                 // half cells along the arteries from the heart
    private readonly bool[] _heart;
    private readonly int[] _zone;                  // the art's zone of each half cell, -1 outside
    private readonly bool[] _proximal;             // a zone may be entered through this cell
    private float[] _zoneReach = Array.Empty<float>(); // each zone's middle, how far from the heart
    private readonly List<Segment> _segments = new();
    private readonly List<(int ax, int ay)> _cells = new();   // art cells holding anything

    // Per-frame buffers, reused.
    private readonly float[] _drop;
    private readonly byte[] _dropKind;

    /// <summary>The art cells the network is drawn over (vessels and heart).</summary>
    public IReadOnlyList<(int ax, int ay)> Cells => _cells;

    /// <summary>How many half cells carry a vessel, arteries and veins.</summary>
    public int VesselCount { get; }

    private sealed class Segment
    {
        public required int[] Path;      // in the direction the blood flows
        public required bool Vein;
        public required float[] Offsets; // where each drop starts, in half cells
    }

    private BodyVessels(BodyArtData art, IReadOnlyCollection<(int x, int y)>? heartCells)
    {
        _w = art.Width * 2;
        _h = art.Height * 2;
        int n = _w * _h;
        _kind = new byte[n];
        _weight = new float[n];
        _arc = new float[n];
        _heart = new bool[n];
        _zone = new int[n];
        _proximal = new bool[n];
        _drop = new float[n];
        _dropKind = new byte[n];

        var inside = new bool[n];
        for (int y = 0; y < _h; y++)
        for (int x = 0; x < _w; x++)
        {
            int ax = x / 2, ay = y / 2;
            char g = art.ArtGrid[ax, ay];
            inside[y * _w + x] = g != ' ' && g != '\0' && art.IsBodyCell(ax, ay);
        }

        int[] depth = Depth(inside);
        int root = Root(inside, depth, heartCells);
        if (root < 0) return;

        if (heartCells != null)
            foreach (var (hx, hy) in heartCells)
                for (int q = 0; q < 4; q++)
                {
                    int i = (hy * 2 + q / 2) * _w + hx * 2 + q % 2;
                    if (i >= 0 && i < n && inside[i]) _heart[i] = true;
                }
        if (!Array.Exists(_heart, b => b))
            MarkDisc(_heart, root, 3, inside);

        Joints(art, inside, root);

        // ── arteries: the great vessels, then the twigs ────────────────────────────────────────
        var flow = new int[n];
        var cost = new float[n];
        for (int i = 0; i < n; i++)
            cost[i] = inside[i] ? CrossCost(i % _w, i / _w, depth[i], 0x5eed1u) : float.PositiveInfinity;

        var (dist, parent, len) = Dijkstra(root, cost, null, 1f);
        Array.Copy(len, _arc, n);
        _kind[root] = 1;
        foreach (int t in Extremities(inside, depth, dist))
            Trace(t, parent, 1, flow, int.MaxValue, false);

        (dist, parent, _) = Dijkstra(root, cost, _kind, 0.25f);
        foreach (int t in TwigTargets(inside, depth, ArteryTwigGrid, 0x71u, 0))
            Trace(t, parent, 1, flow, MaxTwigLength, true);

        // ── veins: on a noise of their own, beside the arteries rather than on them ────────────
        var vcost = new float[n];
        var nearArtery = Dilate(_kind, 1);
        for (int i = 0; i < n; i++)
        {
            if (!inside[i]) { vcost[i] = float.PositiveInfinity; continue; }
            vcost[i] = CrossCost(i % _w, i / _w, depth[i], 0xbe11u)
                + (_kind[i] == 1 ? 5f : 0f) + (nearArtery[i] ? 1.2f : 0f);
        }
        var veinKind = new byte[n];
        veinKind[root] = 2;
        var vflow = new int[n];
        (dist, parent, _) = Dijkstra(root, vcost, null, 1f);
        foreach (int t in Extremities(inside, depth, dist))
            TraceVein(t, parent, veinKind, vflow, int.MaxValue, false);
        (dist, parent, _) = Dijkstra(root, vcost, veinKind, 0.25f);
        foreach (int t in TwigTargets(inside, depth, VeinTwigGrid, 0x9e1u, VeinTwigGrid / 2))
            TraceVein(t, parent, veinKind, vflow, MaxTwigLength, true);

        // ── weights, the kinds merged (an artery is drawn over a vein) ─────────────────────────
        int maxFlow = 1, maxVFlow = 1;
        for (int i = 0; i < n; i++) { maxFlow = Math.Max(maxFlow, flow[i]); maxVFlow = Math.Max(maxVFlow, vflow[i]); }
        int count = 0;
        for (int i = 0; i < n; i++)
        {
            if (_kind[i] == 1)
                _weight[i] = MathF.Log(1 + flow[i]) / MathF.Log(1 + maxFlow);
            else if (veinKind[i] == 2)
            {
                _kind[i] = 2;
                _weight[i] = MathF.Log(1 + vflow[i]) / MathF.Log(1 + maxVFlow);
            }
            if (_kind[i] != 0) count++;
        }
        VesselCount = count;

        var seen = new HashSet<(int, int)>();
        for (int i = 0; i < n; i++)
            if (_kind[i] != 0 || _heart[i])
            {
                var c = ((i % _w) / 2, (i / _w) / 2);
                if (seen.Add(c)) _cells.Add(c);
            }
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════
    // Growing
    // ═══════════════════════════════════════════════════════════════════════════════════════

    /// <summary>Half cells to the nearest cell outside the body (8-neighbour), 1 on the skin.</summary>
    private int[] Depth(bool[] inside)
    {
        int n = _w * _h;
        var d = new int[n];
        var q = new Queue<int>();
        for (int i = 0; i < n; i++)
        {
            if (!inside[i]) { d[i] = 0; continue; }
            d[i] = int.MaxValue;
            int x = i % _w, y = i / _w;
            bool edge = false;
            for (int dy = -1; dy <= 1 && !edge; dy++)
            for (int dx = -1; dx <= 1 && !edge; dx++)
            {
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= _w || ny >= _h || !inside[ny * _w + nx]) edge = true;
            }
            if (edge) { d[i] = 1; q.Enqueue(i); }
        }
        while (q.Count > 0)
        {
            int i = q.Dequeue();
            int x = i % _w, y = i / _w;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= _w || ny >= _h) continue;
                int j = ny * _w + nx;
                if (d[j] > d[i] + 1) { d[j] = d[i] + 1; q.Enqueue(j); }
            }
        }
        return d;
    }

    /// <summary>
    /// Where one part of the body may be entered from another. The parts are the art's zones (a
    /// trunk, an arm, a leg, a head); two of them may touch along a long seam (an arm hanging against
    /// the trunk), and a vessel let through anywhere on it ran from the chest straight into the
    /// elbow. So each zone is measured along its long axis, and a vessel crosses between two zones
    /// only through the cells of the OUTER one (its middle further from the heart) that lie in the
    /// first <see cref="JointShare"/> of its length from the end nearest the heart: the shoulder, the
    /// hip, the neck, a tail's root. A zone hardly longer than wide (a head, a trunk) is open all over.
    /// </summary>
    private void Joints(BodyArtData art, bool[] inside, int root)
    {
        int n = _w * _h;
        int zones = 0;
        for (int i = 0; i < n; i++)
        {
            int z = inside[i] ? art.PartsGrid[(i % _w) / 2, (i / _w) / 2] : -1;
            _zone[i] = z;
            zones = Math.Max(zones, z + 1);
        }
        _zoneReach = new float[Math.Max(1, zones)];
        var sx = new double[zones]; var sy = new double[zones]; var cnt = new int[zones];
        for (int i = 0; i < n; i++)
            if (_zone[i] >= 0) { int z = _zone[i]; sx[z] += i % _w; sy[z] += i / _w; cnt[z]++; }
        float rx = root % _w, ry = root / _w;
        var cx = new float[zones]; var cy = new float[zones];
        var ux = new float[zones]; var uy = new float[zones];
        var near = new float[zones]; var span = new float[zones]; var open = new bool[zones];
        var cxx = new double[zones]; var cyy = new double[zones]; var cxy = new double[zones];
        for (int z = 0; z < zones; z++)
        {
            if (cnt[z] == 0) { open[z] = true; continue; }
            cx[z] = (float)(sx[z] / cnt[z]); cy[z] = (float)(sy[z] / cnt[z]);
            _zoneReach[z] = MathF.Sqrt((cx[z] - rx) * (cx[z] - rx) + (cy[z] - ry) * (cy[z] - ry));
        }
        for (int i = 0; i < n; i++)
        {
            int z = _zone[i]; if (z < 0) continue;
            double dx = i % _w - cx[z], dy = i / _w - cy[z];
            cxx[z] += dx * dx; cyy[z] += dy * dy; cxy[z] += dx * dy;
        }
        for (int z = 0; z < zones; z++)
        {
            if (cnt[z] == 0) continue;
            double a = cxx[z] / cnt[z], b = cxy[z] / cnt[z], c = cyy[z] / cnt[z];
            double tr = a + c, det = a * c - b * b, disc = Math.Sqrt(Math.Max(0, tr * tr / 4 - det));
            double l1 = tr / 2 + disc, l2 = Math.Max(1e-6, tr / 2 - disc);
            double ex = b, ey = l1 - a;
            if (Math.Abs(ex) + Math.Abs(ey) < 1e-9) { ex = a >= c ? 1 : 0; ey = a >= c ? 0 : 1; }
            double norm = Math.Sqrt(ex * ex + ey * ey);
            ux[z] = (float)(ex / norm); uy[z] = (float)(ey / norm);
            open[z] = Math.Sqrt(l1 / l2) < MinElongation || _zone[root] == z;
        }
        var pmin = new float[zones]; var pmax = new float[zones];
        Array.Fill(pmin, float.MaxValue); Array.Fill(pmax, float.MinValue);
        for (int i = 0; i < n; i++)
        {
            int z = _zone[i]; if (z < 0) continue;
            float p = (i % _w - cx[z]) * ux[z] + (i / _w - cy[z]) * uy[z];
            pmin[z] = MathF.Min(pmin[z], p); pmax[z] = MathF.Max(pmax[z], p);
        }
        for (int z = 0; z < zones; z++)
        {
            if (cnt[z] == 0) continue;
            float dMin = Dist2(cx[z] + ux[z] * pmin[z], cy[z] + uy[z] * pmin[z]);
            float dMax = Dist2(cx[z] + ux[z] * pmax[z], cy[z] + uy[z] * pmax[z]);
            near[z] = dMin <= dMax ? pmin[z] : pmax[z];
            span[z] = dMin <= dMax ? pmax[z] - pmin[z] : pmin[z] - pmax[z];
        }
        for (int i = 0; i < n; i++)
        {
            int z = _zone[i]; if (z < 0) continue;
            if (open[z] || MathF.Abs(span[z]) < 1f) { _proximal[i] = true; continue; }
            float p = (i % _w - cx[z]) * ux[z] + (i / _w - cy[z]) * uy[z];
            _proximal[i] = (p - near[z]) / span[z] <= JointShare;
        }

        float Dist2(float x, float y) => (x - rx) * (x - rx) + (y - ry) * (y - ry);
    }

    /// <summary>The heart's middle, on the body; else the deepest cell, nearest the body's middle.</summary>
    private int Root(bool[] inside, int[] depth, IReadOnlyCollection<(int x, int y)>? heart)
    {
        float sx = 0, sy = 0; int cnt = 0;
        if (heart != null && heart.Count > 0)
        {
            foreach (var (hx, hy) in heart) { sx += hx * 2 + 1; sy += hy * 2 + 1; cnt++; }
        }
        else
        {
            for (int i = 0; i < inside.Length; i++)
                if (inside[i]) { sx += i % _w; sy += i / _w; cnt++; }
        }
        if (cnt == 0) return -1;
        float cx = sx / cnt, cy = sy / cnt;
        int best = -1; float bestScore = float.MaxValue;
        for (int i = 0; i < inside.Length; i++)
        {
            if (!inside[i]) continue;
            float dx = i % _w - cx, dy = i / _w - cy;
            // With a heart: the nearest body cell to its middle. Without: deep and central.
            float score = heart is { Count: > 0 } ? dx * dx + dy * dy : -depth[i] * 40f + MathF.Sqrt(dx * dx + dy * dy);
            if (score < bestScore) { bestScore = score; best = i; }
        }
        return best;
    }

    /// <summary>What a half cell costs to cross: dear on the skin, cheap deep in, a little noise.</summary>
    private static float CrossCost(int x, int y, int depth, uint salt)
    {
        float d = Math.Max(1, depth);
        return 1f + 7f / (d * d) + 1.6f * Noise(x, y, 5f, salt) + 0.6f * Noise(x, y, 2f, salt ^ 0x77u);
    }

    private (float[] dist, int[] parent, float[] len) Dijkstra(int root, float[] cost, byte[]? cheap, float cheapFactor)
    {
        int n = _w * _h;
        var dist = new float[n];
        var len = new float[n];
        var parent = new int[n];
        Array.Fill(dist, float.PositiveInfinity);
        Array.Fill(parent, -1);
        var pq = new PriorityQueue<int, float>();
        dist[root] = 0;
        pq.Enqueue(root, 0);
        while (pq.TryDequeue(out int i, out float di))
        {
            if (di > dist[i]) continue;
            int x = i % _w, y = i / _w;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0) continue;
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= _w || ny >= _h) continue;
                int j = ny * _w + nx;
                float cj = cost[j];
                if (float.IsInfinity(cj)) continue;
                float cross = 0f;
                if (_zone[i] != _zone[j])
                {
                    // Into another part of the body only through its joint (see Joints).
                    int outer = _zoneReach[_zone[i]] >= _zoneReach[_zone[j]] ? i : j;
                    if (!_proximal[outer]) continue;
                    cross = 2f;
                }
                if (cheap != null && cheap[j] != 0) cj *= cheapFactor;
                float step = dx != 0 && dy != 0 ? 1.4142f : 1f;
                float nd = di + step * cj + cross;
                if (nd < dist[j])
                {
                    dist[j] = nd;
                    parent[j] = i;
                    len[j] = len[i] + step;
                    pq.Enqueue(j, nd);
                }
            }
        }
        return (dist, parent, len);
    }

    /// <summary>The body's ends: local maxima of the distance from the heart, the furthest first, apart.</summary>
    private List<int> Extremities(bool[] inside, int[] depth, float[] dist)
    {
        var cands = new List<int>();
        for (int i = 0; i < inside.Length; i++)
        {
            if (!inside[i] || float.IsInfinity(dist[i]) || depth[i] < 1) continue;
            int x = i % _w, y = i / _w;
            bool max = true;
            for (int dy = -ExtremityWindow; dy <= ExtremityWindow && max; dy++)
            for (int dx = -ExtremityWindow; dx <= ExtremityWindow && max; dx++)
            {
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= _w || ny >= _h) continue;
                int j = ny * _w + nx;
                if (j != i && inside[j] && dist[j] > dist[i]) max = false;
            }
            if (max) cands.Add(i);
        }
        cands.Sort((a, b) => dist[b].CompareTo(dist[a]));
        var kept = new List<int>();
        foreach (int c in cands)
        {
            bool far = true;
            foreach (int k in kept)
            {
                float dx = c % _w - k % _w, dy = c / _w - k / _w;
                if (dx * dx + dy * dy < ExtremitySpacing * ExtremitySpacing) { far = false; break; }
            }
            if (far) kept.Add(c);
            if (kept.Count >= MaxExtremities) break;
        }
        return kept;
    }

    /// <summary>A jittered grid of points well inside the body, in a hashed order.</summary>
    private List<int> TwigTargets(bool[] inside, int[] depth, int grid, uint salt, int offset)
    {
        var list = new List<(uint key, int i)>();
        for (int gy = offset; gy < _h; gy += grid)
        for (int gx = offset; gx < _w; gx += grid)
        {
            uint h = Hash(gx, gy, salt);
            int x = gx + (int)(h % (uint)grid) - grid / 2;
            int y = gy + (int)((h >> 8) % (uint)grid) - grid / 2;
            if (x < 0 || y < 0 || x >= _w || y >= _h) continue;
            int i = y * _w + x;
            if (!inside[i] || depth[i] < 2) continue;
            list.Add((Hash(x, y, salt ^ 0xabcdu), i));
        }
        list.Sort((a, b) => a.key.CompareTo(b.key));
        var result = new List<int>(list.Count);
        foreach (var (_, i) in list) result.Add(i);
        return result;
    }

    private bool NearVessel(int i, byte[] kind, int r)
    {
        int x = i % _w, y = i / _w;
        for (int dy = -r; dy <= r; dy++)
        for (int dx = -r; dx <= r; dx++)
        {
            int nx = x + dx, ny = y + dy;
            if (nx < 0 || ny < 0 || nx >= _w || ny >= _h) continue;
            if (kind[ny * _w + nx] != 0) return true;
        }
        return false;
    }

    /// <summary>
    /// Lays the artery from the heart to <paramref name="tip"/>: back up the parents to the first
    /// cell already a vessel, the new cells marked, the flow counted all the way to the heart, and
    /// the new stretch (with a little of the vessel it leaves) made a segment for the blood.
    /// </summary>
    private void Trace(int tip, int[] parent, byte kindMark, int[] flow, int maxLen, bool twig)
    {
        if (_kind[tip] != 0) return;
        if (twig && NearVessel(tip, _kind, TwigClearance)) return;
        var fresh = new List<int>();
        int c = tip;
        while (c >= 0 && _kind[c] == 0)
        {
            fresh.Add(c);
            if (fresh.Count > maxLen) return;
            c = parent[c];
        }
        if (c < 0) return;
        int junction = c;
        fresh.Reverse();                         // junction side first
        float arc = _arc[junction];
        int prev = junction;
        foreach (int f in fresh)
        {
            _kind[f] = kindMark;
            arc += Step(prev, f);
            _arc[f] = arc;
            prev = f;
        }
        for (int k = tip; k >= 0; k = parent[k]) flow[k]++;
        AddSegment(LeadUp(junction, parent, LeadIn), fresh, vein: false);
    }

    private void TraceVein(int tip, int[] parent, byte[] veinKind, int[] flow, int maxLen, bool twig)
    {
        // A great vein's tip is where the artery's is, more often than not: it starts beside it.
        if (!twig && _kind[tip] != 0) tip = Beside(tip, parent);
        if (tip < 0 || veinKind[tip] != 0 || _kind[tip] != 0) return;
        if (twig && (NearVessel(tip, veinKind, TwigClearance) || NearVessel(tip, _kind, 2))) return;
        var fresh = new List<int>();
        int c = tip;
        while (c >= 0 && veinKind[c] == 0)
        {
            fresh.Add(c);
            if (fresh.Count > maxLen) return;
            c = parent[c];
        }
        if (c < 0) return;
        int junction = c;
        foreach (int f in fresh) veinKind[f] = 2;
        for (int k = tip; k >= 0; k = parent[k]) flow[k]++;
        fresh.Reverse();
        AddSegment(LeadUp(junction, parent, LeadIn), fresh, vein: true);
    }

    /// <summary>The nearest cell to <paramref name="i"/> (within three) that the heart reaches and no artery holds.</summary>
    private int Beside(int i, int[] parent)
    {
        int x = i % _w, y = i / _w;
        for (int r = 1; r <= 3; r++)
            for (int dy = -r; dy <= r; dy++)
            for (int dx = -r; dx <= r; dx++)
            {
                if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= _w || ny >= _h) continue;
                int j = ny * _w + nx;
                if (parent[j] >= 0 && _kind[j] == 0) return j;
            }
        return -1;
    }

    /// <summary>The <paramref name="count"/> cells before <paramref name="junction"/> toward the heart, heart side first, junction included.</summary>
    private static List<int> LeadUp(int junction, int[] parent, int count)
    {
        var up = new List<int>();
        for (int k = junction; k >= 0 && up.Count <= count; k = parent[k]) up.Add(k);
        up.Reverse();
        return up;
    }

    private void AddSegment(List<int> lead, List<int> fresh, bool vein)
    {
        var path = new List<int>(lead.Count + fresh.Count);
        path.AddRange(lead);
        path.AddRange(fresh);
        if (path.Count < 4) return;
        if (vein) path.Reverse();                // a vein carries the blood back to the heart
        int drops = Math.Max(1, (int)MathF.Round(path.Count / ParticleSpacing));
        uint h = Hash(path[0], path[^1], 0x5e9u);
        var offsets = new float[drops];
        for (int k = 0; k < drops; k++)
            offsets[k] = (k + ((h >> (k % 24)) & 0xff) / 255f * 0.6f) * path.Count / drops;
        _segments.Add(new Segment { Path = path.ToArray(), Vein = vein, Offsets = offsets });
    }

    private float Step(int a, int b) => (a % _w != b % _w && a / _w != b / _w) ? 1.4142f : 1f;

    private bool[] Dilate(byte[] kind, int r)
    {
        var o = new bool[kind.Length];
        for (int i = 0; i < kind.Length; i++)
            if (kind[i] != 0) o[i] = true;
            else o[i] = NearVessel(i, kind, r);
        return o;
    }

    private void MarkDisc(bool[] mark, int centre, int r, bool[] inside)
    {
        int cx = centre % _w, cy = centre / _w;
        for (int dy = -r; dy <= r; dy++)
        for (int dx = -r; dx <= r; dx++)
        {
            int x = cx + dx, y = cy + dy;
            if (x < 0 || y < 0 || x >= _w || y >= _h || dx * dx + dy * dy > r * r) continue;
            if (inside[y * _w + x]) mark[y * _w + x] = true;
        }
    }

    // ── hashing: the only source of chance here ────────────────────────────────────────────
    private static uint Hash(int x, int y, uint salt)
    {
        uint h = (uint)x * 0x8da6b343u ^ (uint)y * 0xd8163841u ^ salt * 0xcb1ab31fu;
        h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
        return h;
    }

    private static float Hash01(int x, int y, uint salt) => (Hash(x, y, salt) & 0xffffff) / (float)0xffffff;

    private static float Noise(int x, int y, float scale, uint salt)
    {
        float fx = x / scale, fy = y / scale;
        int ix = (int)MathF.Floor(fx), iy = (int)MathF.Floor(fy);
        float tx = fx - ix, ty = fy - iy;
        tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty);
        float a = Hash01(ix, iy, salt), b = Hash01(ix + 1, iy, salt);
        float c = Hash01(ix, iy + 1, salt), d = Hash01(ix + 1, iy + 1, salt);
        return a + (b - a) * tx + (c - a) * ty + (a - b - c + d) * tx * ty;
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════
    // Drawing
    // ═══════════════════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Writes the four half cells of every art cell <paramref name="shows"/> lets through (its
    /// art coordinates), the art's top-left at main cell (<paramref name="offX"/>,
    /// <paramref name="offY"/>), as the blood stands at <paramref name="seconds"/>. A half cell with
    /// nothing in it is left transparent, the art showing through it.
    /// </summary>
    public void Paint(TerminalHUD t, int offX, int offY, double seconds, float brightness, Func<int, int, bool> shows)
    {
        if (_cells.Count == 0) return;
        Array.Clear(_drop);
        Array.Clear(_dropKind);

        // The beat: lub-dub, then the slow fill.
        double cycles = seconds / BeatPeriod;
        double whole = Math.Floor(cycles);
        float f = (float)(cycles - whole);
        float beat = MathF.Exp(-MathF.Pow(f / 0.05f, 2)) + 0.6f * MathF.Exp(-MathF.Pow((f - DubPhase) / 0.05f, 2));
        if (f > 0.9f) beat += MathF.Exp(-MathF.Pow((f - 1f) / 0.05f, 2));
        float wave = f * BeatPeriod * WaveSpeed;   // where the pulse wave stands on the arteries

        // How far the blood has gone: a surge after each beat, a slower drift between.
        float ArteryRun() => (float)((whole + f + 0.75f * MathF.Sin(2 * MathF.PI * f) / (2 * MathF.PI)) * BeatPeriod * ArterySpeed);
        float VeinRun() => (float)((whole + f + 0.2f * MathF.Sin(2 * MathF.PI * f) / (2 * MathF.PI)) * BeatPeriod * VeinSpeed);
        float arun = ArteryRun(), vrun = VeinRun();

        foreach (var s in _segments)
        {
            int len = s.Path.Length;
            float run = s.Vein ? vrun : arun;
            foreach (float o in s.Offsets)
            {
                float p = (o + run) % len;
                int k = (int)p;
                Lay(s.Path[k], 1f, s.Vein);
                if (k >= 1) Lay(s.Path[k - 1], 0.5f, s.Vein);
                if (k >= 2) Lay(s.Path[k - 2], 0.22f, s.Vein);
            }
        }

        var fine = t.Fine;
        var clear = new Vector4(0f, 0f, 0f, 0f);
        foreach (var (ax, ay) in _cells)
        {
            int tx = offX + ax, ty = offY + ay;
            if (!shows(ax, ay)) continue;
            for (int q = 0; q < 4; q++)
            {
                int hx = ax * 2 + q % 2, hy = ay * 2 + q / 2;
                int i = hy * _w + hx;
                // The vessel is a faint wash under the art (its shape); the blood moving in it is dots.
                char g = ' ';
                Vector3 ink = Vector3.Zero;
                Vector4 bg = clear;
                if (_kind[i] != 0)
                {
                    bool vein = _kind[i] == 2;
                    float w = _weight[i];
                    float alpha = vein ? 0.06f + 0.09f * w : 0.085f + 0.135f * w;
                    if (!vein)
                    {
                        float dw = (_arc[i] - wave) / 7f;
                        alpha += 0.20f * MathF.Exp(-dw * dw) * MathF.Max(0f, 1f - _arc[i] / 200f);
                    }
                    bg = new Vector4(vein ? VeinWash : ArteryWash, Math.Clamp(alpha * brightness, 0f, 1f));
                    float d = _drop[i];
                    if (d > 0f)
                    {
                        bool dv = _dropKind[i] == 2;
                        ink = Vector3.Lerp(dv ? VeinDropDim : ArteryDropDim, dv ? VeinDrop : ArteryDrop, d);
                        g = d > 0.7f ? '•' : '·';
                    }
                }
                if (_heart[i])
                {
                    // The heart flushes on each beat, the lub strongest, the dub after it: what the
                    // heartbeat's sound is heard with.
                    float hb = MathF.Min(1f, beat);
                    float ha = 0.06f + 0.50f * hb;
                    if (ha > bg.W) bg = new Vector4(HeartWash, Math.Clamp(ha * brightness, 0f, 1f));
                }
                Vector4 fg = g == ' ' ? clear : new Vector4(ink * brightness, 1f);
                fine.SetCell(tx * 2 + q % 2, ty * 2 + q / 2, g, fg, bg);
            }
        }

        void Lay(int i, float v, bool vein)
        {
            if (v <= _drop[i]) return;
            // An artery's drop is not drawn on a vein's cell, nor a vein's on an artery's.
            if ((_kind[i] == 2) != vein) return;
            _drop[i] = v;
            _dropKind[i] = (byte)(vein ? 2 : 1);
        }
    }
}
