#nullable disable
using System.Numerics;
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.PortraitArt;

/// <summary>
/// What grows past a silhouette: fur, a mane, hair coming loose. A sculpt's edge is an ellipsoid's, clean
/// as a helmet; this grows ragged tufts out of it into what is free around, each pixel taking the colour of
/// the nearest pixel that grows, fading with the distance, and drawn as strands along the way out.
/// </summary>
public static class Fringe
{
    /// <param name="len">Per sub-pixel, how far what grows there may reach (0: nothing grows).</param>
    /// <param name="free">Whether a sub-pixel may be grown into.</param>
    /// <param name="wisps">Tufts keyed to where they grow from (fine loose strands) rather than to where they reach (clumps).</param>
    public static void Grow(Canvas c, float[] len, Func<int, bool> free, HairStamps st, byte mat, float k, Noise nz, Strands shape, bool wisps)
    {
        int PW = c.PW, PH = c.PH, N = PW * PH;
        var src = new int[N];
        var dist = new float[N];
        for (int i = 0; i < N; i++) { bool f = len[i] > 0; src[i] = f ? i : -1; dist[i] = f ? 0 : 1e9f; }
        void Try(int i, int j, int x, int y)
        {
            int s = src[j];
            if (s < 0) return;
            float dx = x - s % PW, dy = y - s / PW, d = dx * dx + dy * dy;
            if (d < dist[i]) { dist[i] = d; src[i] = s; }
        }
        // Two chamfer passes: each sub-pixel learns the nearest sub-pixel that grows.
        for (int y = 0; y < PH; y++)
            for (int x = 0; x < PW; x++)
            {
                int i = y * PW + x;
                if (x > 0) Try(i, i - 1, x, y);
                if (y > 0) { Try(i, i - PW, x, y); if (x > 0) Try(i, i - PW - 1, x, y); if (x < PW - 1) Try(i, i - PW + 1, x, y); }
            }
        for (int y = PH - 1; y >= 0; y--)
            for (int x = PW - 1; x >= 0; x--)
            {
                int i = y * PW + x;
                if (x < PW - 1) Try(i, i + 1, x, y);
                if (y < PH - 1) { Try(i, i + PW, x, y); if (x < PW - 1) Try(i, i + PW + 1, x, y); if (x > 0) Try(i, i + PW - 1, x, y); }
            }
        var grown = new (float L, float Y, float P, byte M)[N];
        var did = new bool[N];
        for (int i = 0; i < N; i++)
        {
            if (src[i] < 0 || len[i] > 0 || !free(i)) continue;
            int s = src[i];
            float R = len[s] * k * 1.6f;
            float d = MathF.Sqrt(dist[i]);
            if (d > R * 1.4f) continue;
            int x = i % PW, y = i / PW, sx = s % PW, sy = s / PW;
            float t = wisps
                ? 0.45f * nz.Fbm(sx * 0.07f + 5, sy * 0.07f, 2) + 0.75f * nz.Fbm(sx * 0.85f + 1, sy * 0.85f + 2, 1)
                : nz.Fbm(x * 0.21f + 3, y * 0.21f, 2);
            float thr = R * (0.15f + 1.15f * t);
            if (d >= thr) continue;
            var sp = c.Px[s];
            grown[i] = (sp.L * (0.95f - 0.55f * d / thr), sp.Y, sp.P, mat);
            did[i] = true;
            var flow = new Vector2(x - sx, y - sy);
            if (flow.LengthSquared() > 0) st.Add(x, y, mat, Vector2.Normalize(flow), grown[i].L, 0, shape);
        }
        for (int i = 0; i < N; i++)
            if (did[i]) { ref Px px = ref c.Px[i]; (px.L, px.Y, px.P, px.M) = grown[i]; }
    }
}
