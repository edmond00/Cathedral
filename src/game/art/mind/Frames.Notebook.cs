#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

public static partial class Frames
{
    // ── Notebook: a leaf of squared paper, worked on ──
    //
    // A loose leaf of a reckoner's notebook lies in the dark: squared in a faint purple, a margin ruled
    // down its left side, punched for the rings, foxed, ringed where a cup stood, a corner turned down.
    // The motif is the figure the page is working on, drawn in one of two ways: in a circle struck with
    // the compass, a triangle inscribed in it and its corners lettered; or standing over a pair of axes,
    // a curve plotted behind it. The mind's own ground is the figure's shading: the disc, or the area
    // under the curve. Round it the leaf is written as a notebook is: the mind's name for a heading,
    // underlined twice; formulas known by heart; problems worked line by line to an answer boxed in its
    // line, numbered in the margin; and, between the lines, older working rubbed out.
    //
    // Named by hand (frame=notebook), never drafted: it says reckoning so plainly that only the minds of
    // number and measure should wear it. It replaced a trial of a rain of figures falling in columns over
    // the dark, which read as a machine's screen and not as anybody's page.

    static readonly string[] NotebookLooks = { "a figure in a circle", "a figure on axes" };

    /// <summary>What is written down without being worked: a formula known by heart.</summary>
    static readonly string[] Known =
    {
        "x² + y² = r²", "a² + b² = c²", "A = πr²", "C = 2πr", "√2 ≈ 1.4142", "π ≈ 3.14159", "e ≈ 2.71828",
        "sin²θ + cos²θ = 1", "(a+b)² = a² + 2ab + b²", "a/b = c/d", "n! = n(n−1)!", "1+2+…+n = n(n+1)/2",
        "φ = (1+√5)/2", "∑ 1/n² = π²/6", "∫ f(x) dx", "Δy/Δx", "∂f/∂x", "∠A + ∠B + ∠C = 180°", "a ≤ b ≤ c",
        "x → ∞", "a ⇒ b", "V = 4πr³/3", "∴ Q.E.D.",
    };

    /// <summary>What older working, rubbed out, leaves on the page.</summary>
    const string Rubbed = "0123456789+−×=√∑∫π∴";

    /// <summary>A line written on the leaf; the answer of a problem is boxed.</summary>
    readonly record struct Written(string Text, bool Boxed);

    static string Notebook(V v, MindRecipe m, int look)
    {
        int w = v.W, h = v.H, S = Canvas.S, cpw = v.C.PW;
        var k = v.C.Sub("notebook-look");
        int pick = look >= 0 ? look % NotebookLooks.Length : k.I(0, NotebookLooks.Length);
        bool axes = pick == 1;
        bool left = k.F() < 0.5f;                 // the figure on the left of the leaf, the working on its right
        int ear = k.I(0, 3);                      // the corner turned down: none, the foot's, the head's
        int shape = k.I(0, 3);                    // the curve: a wave, a bell, a rise
        var hand = v.C.Sub("notebook-hand");      // the writer's: what is written, where a line ends
        var N = v.N;

        // ── The leaf ──
        const int Sq = 3;                         // a square, in cells
        float x0 = 3.5f, x1 = w - 2.5f, y0 = 1.5f, y1 = h - 1.5f, ef = 5.5f;
        float Wobble(float t, int s) => 0.35f * (N.Fbm(t * 0.25f + s * 17, s * 5.3f, 2) - 0.5f);
        (float a, float b) Corner(float x, float y) => ear == 1 ? (x1 - x, y1 - y) : (x1 - x, y - y0);
        // > 0 on the leaf: cells in from its edge. The turned corner is off it.
        float Leaf(float x, float y)
        {
            float s = MathF.Min(MathF.Min(x - x0 - Wobble(y, 1), x1 - x + Wobble(y, 2)), MathF.Min(y - y0 - Wobble(x, 3), y1 - y + Wobble(x, 4)));
            if (ear == 0) return s;
            var (a, b) = Corner(x, y);
            return MathF.Min(s, (a + b - ef) * 0.7071f);
        }
        // The turned corner lying on the leaf: the corner cut off, folded over its diagonal.
        bool Flap(float x, float y)
        {
            if (ear == 0) return false;
            var (a, b) = Corner(x, y);
            return a > 0 && b > 0 && a <= ef && b <= ef && a + b > ef;
        }
        float holeX = x0 + 2.3f;
        float[] holeY = { h * 0.18f, h * 0.5f, h * 0.82f };
        bool Hole(float x, float y)
        {
            foreach (float hy in holeY) if (V.Len(x - holeX, y - hy) < 1.2f) return true;
            return false;
        }
        int marginX = (int)(x0 + 7.5f);

        // The paper's tone: dim and warm, darker to its edges, foxed, and a ring where a cup stood.
        var fox = new List<(float x, float y, float r)>();
        for (int i = 0; i < 6; i++) fox.Add((hand.R(6, w - 6), hand.R(5, h - 5), hand.R(0.8f, 2.4f)));
        float ringX = hand.R(w * 0.15f, w * 0.85f), ringY = hand.R(h * 0.15f, h * 0.85f), ringR = hand.R(6, 9);
        float Tone(float x, float y, float edge)
        {
            float l = 0.17f + 0.06f * N.Fbm(x * 0.1f, y * 0.1f, 3);
            l *= 0.75f + 0.25f * Smooth(0, 3, edge);
            foreach (var (fx0, fy0, fr) in fox)
            {
                float d = V.Len(x - fx0, y - fy0) / fr;
                if (d < 1) l *= 0.75f + 0.25f * d * d;
            }
            float rd = V.Len(x - ringX, y - ringY);
            if (MathF.Abs(rd - ringR) < 0.6f) l *= 0.7f;
            else if (rd < ringR) l *= 0.94f;
            return l;
        }

        byte desk = v.Mat("desk", new[] { " ", " ", "." }, Edge.Contour, 0, bg: 0.4f);
        byte paper = v.Mat("paper", new[] { " ", " ", ".", "·" }, Edge.None, 5, bg: 0.7f);
        byte back = v.Mat("leaf-back", new[] { " ", ".", "·", ":" }, Edge.Contour, 6, bg: 0.75f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            if (Flap(x, y))
            {
                var (a, b) = Corner(x, y);
                p.M = back; p.L = 0.2f + 0.06f * (a + b - ef) / ef; p.Y = 0.2f; p.P = 0;
                return;
            }
            float s = Leaf(x, y);
            if (s > 0 && !Hole(x, y)) { p.M = paper; p.L = Tone(x, y, s); p.Y = 0.22f; p.P = 0.03f; return; }
            p.M = desk; p.L = 0.01f + 0.015f * N.Fbm(x * 0.06f, y * 0.4f, 2); p.Y = 0.04f; p.P = 0.02f;
        });

        // ── Where the figure stands ──
        // The lines of the squares, and the rows the writing sits on (just above a line).
        const int gy0 = 2;
        bool LineRow(int y) => (y - gy0) % Sq == 0;
        bool LineCol(int x) => ((x - marginX) % Sq + Sq) % Sq == 0;
        var rows = new List<int>();
        for (int y = gy0 + Sq - 1; y < h - 2; y += Sq) rows.Add(y);
        int titleY = rows[0];
        int xa = marginX + 2, xb = (int)x1 - 2;
        const float R = 18;
        float fy = (titleY + 3 + h - 3) / 2f;
        float fx = left ? xa + R + 2.5f : xb - R - 2f;
        // The axes: the origin at the plot's foot left, the curve over it.
        int ox = (int)(fx - R - (left ? 0 : 3)), xe = (int)(fx + R + (left ? 3 : 0)), oy = (int)(fy + R * 0.8f), yTop = (int)(fy - R);
        float muF = hand.R(0.8f, 1.5f), muP = hand.F(), mu = hand.R(0.38f, 0.62f), sg = hand.R(0.17f, 0.26f), gm = hand.Chance(0.5f) ? 0.5f : 2.2f;
        float Curve(float x)
        {
            float t = Math.Clamp((x - ox) / (xe - ox), 0, 1), u;
            if (shape == 0) u = 0.55f + 0.3f * MathF.Sin(2 * MathF.PI * (muF * t + muP));
            else if (shape == 1) u = 0.12f + 0.78f * MathF.Exp(-((t - mu) / sg) * ((t - mu) / sg));
            else u = 0.1f + 0.8f * MathF.Pow(t, gm);
            return oy - (oy - yTop - 1) * u;
        }

        // The figure's shading: the mind's own ground, laid on the paper as pencil is, never darker than
        // the page under it.
        int fieldFrom = v.C.Mats.Count;
        v.Cx = axes ? (ox + xe) / 2f : fx; v.Cy = axes ? fy - 2f : fy; v.S = axes ? R * 0.55f : R * 0.66f;
        if (axes) v.Inside = (x, y) => x > ox + 0.8f && x < xe && y > Curve(x) + 0.6f && y < oy - 0.2f;
        else v.Inside = (x, y) => V.Len(x - fx, y - fy) < R - 0.8f;
        m.Field(v);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            if (p.M < fieldFrom) return;
            p.L = Tone(x, y, Leaf(x, y)) * 1.05f + 0.015f + p.L * 0.17f;
        });

        // The motif: the figure itself, free to break out over its circle (and never as far as the leaf's edge).
        v.BeginMotif();
        v.Inside = (x, y) => true;
        m.Motif(v);
        v.Halo(1.5f, 0.85f);
        v.Inside = (x, y) => true;

        var motif = new bool[w * h];
        var drawn = new bool[w * h];
        for (int cy = 0; cy < h; cy++)
            for (int cx = 0; cx < w; cx++)
                for (int j = 0; j < S; j++)
                    for (int i = 0; i < S; i++)
                    {
                        byte mm = v.C.Px[(cy * S + j) * cpw + cx * S + i].M;
                        if (mm >= v.MotifFrom) motif[cy * w + cx] = true;
                        if (mm >= fieldFrom) drawn[cy * w + cx] = true;
                    }

        // ── The inks ──
        Hue headHue = v.Main == Hue.Grey ? Hue.Gold : v.Main;
        var (ty, tp) = v.T(headHue, 0.75f);                                       // the heading, the boxes
        var (ay, ap) = v.T(v.Accent == Hue.Grey ? headHue : v.Accent, 0.85f);     // the letters, the curve
        var (gy, gp) = v.T(Hue.Purple, 0.55f);                                    // the squares
        var (my, mp) = v.T(Hue.Purple, 0.9f);                                     // the margin
        const float InkL = 0.8f, Pencil = 0.55f;

        // ── The construction ──
        var fig = new bool[w * h];
        bool Free(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && !motif[y * w + x] && !v.C.Stamps[y * w + x].On
                                   && Leaf(x + 0.5f, y + 0.5f) > 0.6f && !Flap(x + 0.5f, y + 0.5f);
        void Put(int x, int y, char ch, float l, float yT, float pT)
        {
            if (!Free(x, y)) return;
            v.C.Stamp(x, y, ch, l, yT, pT);
            fig[y * w + x] = true;
        }
        void Line(float ax0, float ay0, float bx0, float by0, float l, float yT, float pT)
        {
            float dx = bx0 - ax0, dy = by0 - ay0;
            char ch = Slope(dx, dy);
            int n = (int)(V.Len(dx, dy) / 0.25f) + 1;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                Put((int)MathF.Floor(ax0 + dx * t), (int)MathF.Floor(ay0 + dy * t), ch, l, yT, pT);
            }
        }
        if (!axes)
        {
            // A triangle inscribed in the circle, its corners lettered outside it.
            float a0 = hand.R(0, 2 * MathF.PI), a1 = a0 + hand.R(1.8f, 2.4f), a2 = a1 + hand.R(1.8f, 2.4f);
            var corners = new[] { a0, a1, a2 };
            for (int i = 0; i < 3; i++)
            {
                float c = MathF.Cos(corners[i]), s = MathF.Sin(corners[i]);
                Put((int)MathF.Floor(fx + R * c), (int)MathF.Floor(fy + R * s), '•', 0.9f, ay, ap);
                Put((int)MathF.Floor(fx + (R + 2f) * c), (int)MathF.Floor(fy + (R + 1.6f) * s), "ABC"[i], InkL, ay, ap);
            }
            for (int i = 0; i < 3; i++)
            {
                float c0 = MathF.Cos(corners[i]), s0 = MathF.Sin(corners[i]), c1 = MathF.Cos(corners[(i + 1) % 3]), s1 = MathF.Sin(corners[(i + 1) % 3]);
                Line(fx + R * c0, fy + R * s0, fx + R * c1, fy + R * s1, Pencil * 0.85f, 0, 0);
            }
            // The circle the compass struck.
            for (float t = 0; t < 2 * MathF.PI; t += 0.25f / R)
                Put((int)MathF.Floor(fx + R * MathF.Cos(t)), (int)MathF.Floor(fy + R * MathF.Sin(t)), Slope(-MathF.Sin(t), MathF.Cos(t)), Pencil, 0, 0);
        }
        else
        {
            // The axes, ticked and numbered, then the curve.
            for (int x = ox + 4, i = 1; x <= xe; x += 4, i++)
            {
                Put(x, oy, '┬', Pencil + 0.1f, 0, 0);
                if (i % 2 == 0) foreach (char ch in i.ToString()) Put(x, oy + 1, ch, Pencil, 0, 0);
            }
            for (int y = oy - 4; y > yTop; y -= 4) Put(ox, y, '┤', Pencil + 0.1f, 0, 0);
            Put(ox, oy, '┼', Pencil + 0.1f, 0, 0);
            for (int x = ox - 2; x <= xe + 1; x++) Put(x, oy, '─', Pencil + 0.1f, 0, 0);
            Put(xe + 2, oy, '>', Pencil + 0.15f, 0, 0);
            for (int y = yTop; y <= oy + 2; y++) Put(ox, y, '│', Pencil + 0.1f, 0, 0);
            Put(ox, yTop - 1, '^', Pencil + 0.15f, 0, 0);
            Put(xe + 2, oy - 1, 'x', InkL, ay, ap);
            Put(ox - 2, yTop, 'y', InkL, ay, ap);
            Put(ox - 1, oy + 1, 'O', Pencil, 0, 0);
            for (float x = ox + 0.5f; x < xe; x += 0.2f)
            {
                float y = Curve(x), sl = (Curve(x + 0.1f) - Curve(x - 0.1f)) / 0.2f;
                Put((int)MathF.Floor(x), (int)MathF.Floor(y), Slope(1, sl), InkL, ay, ap);
            }
            int lx = xe - 3;
            foreach (char ch in "f(x)") Put(lx++, (int)MathF.Floor(Curve(xe - 2)) - 2, ch, InkL, ay, ap);
        }

        // ── The heading ──
        string title = m.Name ?? "";
        int tx = xa + 1;
        for (int i = 0; i < title.Length; i++) v.C.Stamp(tx + i, titleY, title[i], InkL + 0.1f, ty, tp);
        for (int i = -1; i <= title.Length; i++) v.C.Stamp(tx + i, titleY + 1, '═', 0.6f, ty, tp);
        string page = "p." + hand.I(3, 97);
        if (tx + title.Length + page.Length + 4 < xb) v.C.StampText(xb - page.Length, titleY, page, Pencil, 0, 0);

        // The margin, ruled down the leaf.
        for (int y = 0; y < h; y++)
            if (Leaf(marginX + 0.5f, y + 0.5f) > 0.3f && !Flap(marginX + 0.5f, y + 0.5f) && !v.C.Stamps[y * w + marginX].On)
                v.C.Stamp(marginX, y, '│', 0.5f, my, mp);

        // ── The writing ──
        // Kept off the edge, the margin, the heading and the figure, with a square's air round what is drawn.
        var blocked = new bool[w * h];
        int fx0 = axes ? ox - 3 : (int)(fx - R - 3), fx1 = axes ? xe + 3 : (int)(fx + R + 3);
        int fy0 = axes ? yTop - 2 : (int)(fy - R - 2), fy1 = axes ? oy + 2 : (int)(fy + R + 2);
        for (int cy = 0; cy < h; cy++)
            for (int cx = 0; cx < w; cx++)
            {
                float x = cx + 0.5f, y = cy + 0.5f;
                bool b = Leaf(x, y) < 1.6f || cx <= marginX + 1 || cx > xb || Flap(x, y) || v.C.Stamps[cy * w + cx].On
                         || (cx >= fx0 && cx <= fx1 && cy >= fy0 && cy <= fy1);
                for (int j = -1; j <= 1 && !b; j++)
                    for (int i = -2; i <= 2 && !b; i++)
                    {
                        int xx = cx + i, yy = cy + j;
                        if (xx >= 0 && yy >= 0 && xx < w && yy < h && (drawn[yy * w + xx] || fig[yy * w + xx])) b = true;
                    }
                blocked[cy * w + cx] = b;
            }

        bool BoxFits(int x, int y, int len)
        {
            for (int j = -1; j <= 1; j++)
                for (int i = 0; i <= len + 1; i++)
                {
                    int xx = x + i, yy = y + j;
                    if (xx < 0 || yy < 0 || xx >= w || yy >= h || blocked[yy * w + xx]) return false;
                }
            return true;
        }
        void Box(int x, int y, int len)
        {
            v.C.Stamp(x, y - 1, '┌', 0.7f, ty, tp); v.C.Stamp(x + len + 1, y - 1, '┐', 0.7f, ty, tp);
            v.C.Stamp(x, y + 1, '└', 0.7f, ty, tp); v.C.Stamp(x + len + 1, y + 1, '┘', 0.7f, ty, tp);
            v.C.Stamp(x, y, '│', 0.7f, ty, tp); v.C.Stamp(x + len + 1, y, '│', 0.7f, ty, tp);
            for (int i = 1; i <= len; i++) { v.C.Stamp(x + i, y - 1, '─', 0.7f, ty, tp); v.C.Stamp(x + i, y + 1, '─', 0.7f, ty, tp); }
            for (int i = 0; i <= len + 1; i++) { blocked[(y - 1) * w + x + i] = true; blocked[(y + 1) * w + x + i] = true; }
        }

        var queue = new Queue<Written>();
        var said = new HashSet<string>();
        int number = 1;
        foreach (int y in rows)
        {
            if (y == titleY) continue;
            if (queue.Count == 0 && hand.Chance(0.3f)) continue;          // a line left empty between two things
            for (int x = 0; x < w; )
            {
                if (blocked[y * w + x]) { x++; continue; }
                int s = x, e = x;
                while (e < w && !blocked[y * w + e]) e++;
                x = e;
                if (e - s < 5) continue;
                int cx = s;
                while (true)
                {
                    if (queue.Count == 0)
                    {
                        Written[] block = null;
                        for (int tries = 0; tries < 8 && block == null; tries++)
                        {
                            var b = Working(hand);
                            if (b[0].Text.Length + (b[0].Boxed ? 2 : 0) <= e - cx && said.Add(b[0].Text)) block = b;
                        }
                        if (block == null) break;
                        foreach (var wr in block) queue.Enqueue(wr);
                        if (block.Length > 1 && cx <= xa + 2)
                        {
                            string no = number++ + ")";
                            v.C.StampText(marginX - 1 - no.Length, y, no, InkL, 0, 0);
                        }
                    }
                    var line = queue.Peek();
                    int need = line.Text.Length + (line.Boxed ? 2 : 0);
                    if (cx + need > e)
                    {
                        if (cx == s) queue.Clear();                                // too long for any line here: left unfinished
                        break;
                    }
                    bool boxed = line.Boxed && BoxFits(cx, y, line.Text.Length);
                    v.C.StampText(cx + (boxed ? 1 : 0), y, line.Text, InkL, 0.1f, 0);
                    if (boxed) Box(cx, y, line.Text.Length);
                    queue.Dequeue();
                    cx += need + hand.I(4, 9);
                    if (queue.Count > 0 || hand.Chance(0.65f)) break;              // a problem goes on on the next line
                }
            }
        }

        // Older working, rubbed out, between the lines and where the writing left room.
        var rr = v.C.Sub("notebook-rubbed");
        for (int y = 1; y < h - 1; y++)
            for (int x = 1; x < w - 1; x++)
            {
                if (blocked[y * w + x] || v.C.Stamps[y * w + x].On || LineRow(y)) continue;
                if (N.Fbm(x * 0.08f + 40, y * 0.08f, 3) < 0.6f || rr.F() < 0.6f) continue;
                v.C.Stamp(x, y, Rubbed[rr.I(0, Rubbed.Length)], 0.3f + rr.R(0, 0.06f), 0, 0);
            }

        // The squares, last, wherever nothing is written or drawn: faint, and worn away in places.
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                if (v.C.Stamps[i].On || motif[i] || drawn[i]) continue;
                bool r = LineRow(y), c = LineCol(x);
                if (!r && !c) continue;
                float px = x + 0.5f, py = y + 0.5f;
                if (Leaf(px, py) < 0.5f || Flap(px, py) || Hole(px, py)) continue;
                float fade = N.Fbm(x * 0.07f + 11, y * 0.07f, 2);
                if (fade < 0.3f) continue;
                v.C.Stamp(x, y, r && c ? '┼' : r ? '─' : '│', 0.18f + 0.14f * fade, gy * (0.6f + 0.4f * fade), gp * (0.6f + 0.4f * fade));
            }

        return NotebookLooks[pick] + (left ? ", on the left" : ", on the right");
    }

    /// <summary>The glyph a pencil line leaves in a cell, by its direction (y down).</summary>
    static char Slope(float dx, float dy)
    {
        if (MathF.Abs(dx) < 1e-4f) return '│';
        float s = dy / dx;
        return MathF.Abs(s) < 0.58f ? '─' : MathF.Abs(s) > 1.73f ? '│' : s > 0 ? '╲' : '╱';
    }

    /// <summary>A problem worked line by line to its answer, or a formula known by heart.</summary>
    static Written[] Working(Rng r)
    {
        switch (r.I(0, 12))
        {
            case 0:
            {
                // A quadratic, solved by its discriminant.
                int p = r.I(1, 9), q = r.I(1, 10);
                if (q == p) q = p % 9 + 1;
                int lo = Math.Min(p, q), hi = Math.Max(p, q), s = p + q, pr = p * q, d = hi - lo;
                return new Written[] { new($"x² − {s}x + {pr} = 0", false), new($"Δ = {s * s} − {4 * pr} = {d * d}", false),
                                       new($"x = ({s} ± {d})/2", false), new($"x = {lo} or x = {hi}", true) };
            }
            case 1:
            {
                // A derivative, to where it turns.
                int a = r.I(2, 10), b = r.I(1, 10), c = r.I(1, 10);
                return new Written[] { new($"f(x) = {a}x² − {b}x + {c}", false), new($"f'(x) = {2 * a}x − {b}", false),
                                       new($"f'(x) = 0 ⇒ x = {Frac(b, 2 * a)}", true) };
            }
            case 2:
            {
                // A sum and a product.
                int a = r.I(102, 990), b = r.I(102, 990), d = r.I(3, 10);
                return new Written[] { new($"{a} + {b} = {a + b}", false), new($"{a + b} × {d} = {(a + b) * d}", true) };
            }
            case 3:
            {
                // A residue.
                int a = r.I(23, 400), mo = r.I(3, 13);
                return new Written[] { new($"{a} = {a / mo}·{mo} + {a % mo}", false), new($"{a} ≡ {a % mo} (mod {mo})", true) };
            }
            case 4:
            {
                // Two fractions added.
                int a = r.I(1, 7), b = r.I(2, 10), c = r.I(1, 7), d = r.I(2, 10), n = a * d + b * c, de = b * d;
                string sum = $"{a}/{b} + {c}/{d} = {n}/{de}";
                return Gcd(n, de) == 1 ? new Written[] { new(sum, true) } : new Written[] { new(sum, false), new($"= {Frac(n, de)}", true) };
            }
            case 5:
            {
                // A right triangle.
                var (a, b, c) = r.Pick((3, 4, 5), (5, 12, 13), (8, 15, 17), (7, 24, 25), (6, 8, 10), (9, 12, 15));
                return new Written[] { new($"{a}² + {b}² = {a * a} + {b * b}", false), new($"= {c * c} = {c}²", false), new($"∴ c = {c}", true) };
            }
            case 6:
            {
                // A proportion.
                int a = r.I(2, 10), b = r.I(2, 13), q = r.I(2, 7);
                return new Written[] { new($"{a}/{b} = {a * q}/x", false), new($"x = {b * q}", true) };
            }
            default:
                return new Written[] { new(r.Pick(Known), false) };
        }
    }

    static int Gcd(int a, int b) { while (b != 0) (a, b) = (b, a % b); return Math.Abs(a); }

    static string Frac(int n, int d)
    {
        int g = Gcd(n, d);
        n /= g; d /= g;
        return d == 1 ? n.ToString() : $"{n}/{d}";
    }
}
