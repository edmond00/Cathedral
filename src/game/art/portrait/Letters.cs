#nullable disable
using System;
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.PortraitArt;

/// <summary>What a pixel of a portrait is, for the character its cell is cut in (<see cref="Letters"/>).</summary>
public enum Part : byte { Ground, Skin, Hair, Eye }

/// <summary>
/// A figure cut in characters, not in shades. Every material of a sitter used to be drawn from a ramp of block
/// shades (░▒▓█), and a face read as a patch of coloured squares: pixel art, not the ASCII art of the game's other
/// pictures. Each cell of the figure now takes the character the light within it asks for (<see cref="Canvas.Letter"/>,
/// read by the converter where a ramp would have chosen):
/// <list type="bullet">
/// <item>where the figure meets the ground, its edge: <c>( ) / \ _ - ‾</c>, by which way the figure lies and how much
/// of the cell it fills;</item>
/// <item>where the light steps inside the figure (the shadow's edge, a cheek on hair, a nostril, the iris on the
/// white), the same edge characters, by which way the light lies;</item>
/// <item>where a thin line crosses the cell (a lid, a crease, the mouth, a seam), a stroke along it: <c>- | / \</c>;</item>
/// <item>elsewhere a character of the tone, from a ramp of the part's own: skin, hair or the eye.</item>
/// </list>
/// The glyph's light and the cell's ground are the converter's as before, so the value of the face is kept: only
/// what is drawn in each cell changes. Stamps (strands of hair, glints, teeth) are laid over it as before.
/// </summary>
public static class Letters
{
    /// <summary>The skin's tone, dark to light. A level may hold several characters, one drawn by the cell.</summary>
    public static readonly string[] Skin = { " ", ".", "·", ":", ";", "=", "+", "*", "x", "o", "e", "%" };
    /// <summary>The hair's: strokes, as hair is drawn with a pen.</summary>
    public static readonly string[] Hair = { " ", "'", ",", ";", "!", "il", "|", "1I", "%", "#", "@" };
    /// <summary>
    /// The eye's, in solid characters: the pupil a dot, the iris a disc, the white a block, so the white and the
    /// iris's colour are seen and not a stroke of them. The lid round it keeps its strokes (a cell mostly skin).
    /// </summary>
    public static readonly string[] Eye = { " ", "·", "•", "●", "●", "▓", "█" };

    /// <summary>The ground under a cell of the figure, as a share of its light (and how far it is spared the gloom's
    /// darkness, <see cref="Canvas.Hold"/>): the tone the characters are drawn on.</summary>
    public const float Ground = 0.4f, GroundCurve = 1.3f;

    /// <summary>
    /// The choice for a canvas: <paramref name="part"/> says what each pixel (by its index in <see cref="Canvas.Px"/>) is.
    /// The buffers are this call's own, so two portraits drawn on two threads at once share nothing.
    /// </summary>
    public static LetterFn For(Canvas c, Func<int, Part> part)
    {
        int S = Canvas.S, PW = c.PW;
        uint salt = c.Seed * 0x9E3779B9u + 0x51u;
        var hold = c.Hold = new float[c.W * c.H];
        static float Tone(float l) => Ground * MathF.Pow(Math.Clamp(l, 0, 1), GroundCurve);
        // One canvas is converted on one thread, a cell at a time: the cell's buffers are the choice's own.
        var L = new float[S * S];
        var fig = new bool[S * S];
        return (int cx, int cy, char ramp, ref float light, ref float ground) =>
        {
            Array.Clear(fig);
            int nFig = 0, nHair = 0, nEye = 0;
            float sum = 0, mn = float.MaxValue, mx = float.MinValue;
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    int idx = (cy * S + j) * PW + cx * S + i, k = j * S + i;
                    float v = c.Px[idx].L;
                    L[k] = v; sum += v; mn = MathF.Min(mn, v); mx = MathF.Max(mx, v);
                    var q = part(idx);
                    if (q == Part.Ground) continue;
                    fig[k] = true; nFig++;
                    if (q == Part.Hair) nHair++;
                    else if (q == Part.Eye) nEye++;
                }
            if (nFig < 3) return ramp;                                        // the ground's cell: its own ramp
            int n = S * S;
            float mean = sum / n;
            hold[cy * c.W + cx] = nFig / (float)n;

            // The figure's edge on the ground: which way the figure lies, and how much of the cell it fills.
            if (nFig <= n - 3)
            {
                float fx = 0, fy = 0, gx = 0, gy = 0, fl = 0, gl = 0;
                for (int k = 0; k < n; k++)
                {
                    float x = k % S - 1.5f, y = k / S - 1.5f;
                    if (fig[k]) { fx += x; fy += y; fl += L[k]; }
                    else { gx += x; gy += y; gl += L[k]; }
                }
                int ng = n - nFig;
                // The edge is drawn in the light of its lit side on the tone of its dark one, so a lit cheek is a lit
                // line on the dark ground and a dark one is a dark line on a lit ground.
                float lf = fl / nFig, lg = gl / ng;
                light = MathF.Max(light, MathF.Max(lf, lg));
                ground = MathF.Max(ground, Tone(MathF.Min(lf, lg)));
                return Edge(fx / nFig - gx / ng, fy / nFig - gy / ng, nFig / (float)n);
            }

            // An eye is drawn solid, its tone alone: a line or a step through it cut the white and the iris to strokes.
            bool eye = 2 * nEye >= nFig;

            // Inside the figure: a step of the light, a thin line, or a tone.
            float Q(int a, int b, int c2, int d) => (L[a] + L[b] + L[c2] + L[d]) * 0.25f;
            float q00 = Q(0, 1, 4, 5), q01 = Q(2, 3, 6, 7), q10 = Q(8, 9, 12, 13), q11 = Q(10, 11, 14, 15);
            float sx = (q01 + q11 - q00 - q10) * 0.5f, sy = (q10 + q11 - q00 - q01) * 0.5f;
            float step = MathF.Sqrt(sx * sx + sy * sy);
            float Row(int j) => (L[j * S] + L[j * S + 1] + L[j * S + 2] + L[j * S + 3]) * 0.25f;
            float Col(int i) => (L[i] + L[S + i] + L[2 * S + i] + L[3 * S + i]) * 0.25f;
            float hb = (Row(1) + Row(2) - Row(0) - Row(3)) * 0.5f, vb = (Col(1) + Col(2) - Col(0) - Col(3)) * 0.5f;
            float d1 = 0, d1o = 0, d2 = 0, d2o = 0;
            for (int k = 0; k < n; k++)
            {
                int i = k % S, j = k / S;
                if (i == j) d1 += L[k]; else if (Math.Abs(i - j) >= 2) d1o += L[k];
                if (i + j == S - 1) d2 += L[k]; else if (Math.Abs(i + j - (S - 1)) >= 2) d2o += L[k];
            }
            float db1 = d1 / 4 - d1o / 6, db2 = d2 / 4 - d2o / 6;
            // What counts as drawn: a share of the cell's own light, so a dark cheek keeps its lines as a lit one does.
            float floor = 0.07f + 0.3f * mean;
            // A line runs through the cell only where both its middle rows (or columns) are darker, or both lighter,
            // than both outer ones: the grain of the skin makes bands of one row that are not lines.
            bool Across(float m1, float m2, float o1, float o2) => hbSign(m1, m2, o1, o2) != 0;
            static int hbSign(float m1, float m2, float o1, float o2)
                => MathF.Max(m1, m2) < MathF.Min(o1, o2) ? -1 : MathF.Min(m1, m2) > MathF.Max(o1, o2) ? 1 : 0;
            if (!Across(Row(1), Row(2), Row(0), Row(3))) hb = 0;
            if (!Across(Col(1), Col(2), Col(0), Col(3))) vb = 0;
            float band = MathF.Max(MathF.Max(MathF.Abs(hb), MathF.Abs(vb)), MathF.Max(MathF.Abs(db1), MathF.Abs(db2)) * 0.7f);
            if (!eye && band > floor && band > step * 1.15f)
            {
                // A line: drawn in its own light on the tone round it, a dark stroke for a lid or a crease.
                char ch; float on, off;
                if (MathF.Abs(hb) >= band) { ch = '-'; on = (Row(1) + Row(2)) * 0.5f; off = (Row(0) + Row(3)) * 0.5f; }
                else if (MathF.Abs(vb) >= band) { ch = '|'; on = (Col(1) + Col(2)) * 0.5f; off = (Col(0) + Col(3)) * 0.5f; }
                else if (MathF.Abs(db1) >= MathF.Abs(db2)) { ch = '\\'; on = d1 / 4; off = d1o / 6; }
                else { ch = '/'; on = d2 / 4; off = d2o / 6; }
                light = on; ground = Tone(off);
                return ch;
            }
            if (!eye && step > floor && mx - mn > floor * 1.6f)
            {
                // A step of the light, where the lit pixels lie together on one side: grain scatters them.
                float mid = (mn + mx) * 0.5f, hi = 0, lo = 0, bx = 0, by = 0, dx = 0, dy = 0;
                int lit = 0;
                for (int k = 0; k < n; k++)
                {
                    float x = k % S - 1.5f, y = k / S - 1.5f;
                    if (L[k] > mid) { lit++; hi += L[k]; bx += x; by += y; } else { lo += L[k]; dx += x; dy += y; }
                }
                if (lit > 0 && lit < n)
                {
                    float vx = bx / lit - dx / (n - lit), vy = by / lit - dy / (n - lit);
                    if (vx * vx + vy * vy >= 1.1f)
                    {
                        light = MathF.Max(light, hi / lit); ground = Tone(lo / (n - lit));
                        return Edge(vx, vy, lit / (float)n);
                    }
                }
            }

            ground = Tone(mean);

            string[] tone = eye ? Eye : 2 * nHair >= nFig ? Hair : Skin;
            float lv = MathF.Pow(Math.Clamp(light, 0, 1), 0.8f) * (tone.Length - 1)
                       + (Converter.Bayer(cx, cy) - 0.5f) * 0.6f + ((Noise.Hash(cx, cy, salt) & 0xFF) / 255f - 0.5f) * 0.2f;
            string lvl = tone[Math.Clamp((int)MathF.Round(lv), 0, tone.Length - 1)];
            return lvl.Length == 1 ? lvl[0] : lvl[(int)(Noise.Hash(cx, cy, salt + 1) % (uint)lvl.Length)];
        };
    }

    /// <summary>
    /// The character of an edge in a cell: (vx, vy) points from the dark (or the ground) into the light (or the
    /// figure), and <paramref name="cover"/> is how much of the cell that side fills, which places a level edge high or
    /// low in the cell. An upright edge is the side of a round thing, <c>(</c> on its left and <c>)</c> on its right.
    /// </summary>
    static char Edge(float vx, float vy, float cover)
    {
        float ax = MathF.Abs(vx), ay = MathF.Abs(vy);
        if (ay > ax * 2.2f)
        {
            if (vy > 0) return cover < 0.35f ? '_' : cover < 0.7f ? '-' : '‾';
            return cover < 0.35f ? '‾' : cover < 0.7f ? '-' : '_';
        }
        if (ax > ay * 2.2f) return cover > 0.4f && cover < 0.6f ? '|' : vx > 0 ? '(' : ')';
        return vx * vy > 0 ? '/' : '\\';
    }
}
