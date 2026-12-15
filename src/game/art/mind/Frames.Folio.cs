#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

public static partial class Frames
{
    // ── Folio: a page of a palimpsest ──
    //
    // The page is an object lying in the dark: an open book (the picture across the gutter, or on one
    // page with the text on the other), a torn leaf, or a scroll between its rolls. The picture is a
    // miniature painted on the page: its ground laid inside ruled lines (a roundel, a panel, or a
    // panel arched at the top) and the motif standing on it, free to break out over the rules as an
    // illuminator's figures do. The mind's own words run round whatever is drawn, and an older text
    // in runes, scraped off, shows between the lines. The mind's id picks, in this order: the page,
    // the miniature's shape, whether the motif is annotated like a diagram, which side the picture
    // takes, the torn corner.
    //
    // There was once a fourth shape, a wash: the ground fading into the vellum with no edge and a
    // tide line where it dried. It read as a stain on the page and not a picture on it.

    static readonly char[] Runes = "ᚠᚢᚦᚨᚱᚲᚷᚹᚺᚾᛁᛃᛇᛈᛉᛊᛏᛒᛖᛗᛚᛜᛞᛟ".ToCharArray();

    static string Folio(V v, MindRecipe m, int look)
    {
        int w = v.W, h = v.H;
        var k = v.C.Sub("folio-look");
        int pick = k.I(0, 4);
        var layout = look >= 0 ? (FolioLayout)(look % 4) : m.Page ?? (FolioLayout)pick;
        float shape = k.F();
        int pic = shape < 0.4f ? 0 : shape < 0.72f ? 1 : 2;     // roundel, panel, arched panel
        bool labels = k.F() < 0.55f;
        bool recto = k.F() < 0.5f;
        int corner = k.I(0, 4);
        int folioNo = k.I(9, 140);
        var hand = v.C.Sub("folio-hand");      // the scribe's: where a line breaks, the marks, the foxing

        float gx = w / 2f;
        bool book = layout is FolioLayout.Spread or FolioLayout.Codex;
        float bx0 = 3.5f, bx1 = w - 3.5f, half = gx - bx0;
        float YT(float x) { float g = MathF.Abs(x - gx) / half; return 3.6f + 1.5f * MathF.Exp(-g * half / 3.5f) - 1.0f * g * g; }
        float YB(float x) { float g = MathF.Abs(x - gx) / half; return h - 4.2f - 1.2f * MathF.Exp(-g * half / 3.5f) + 0.8f * g * g; }
        float sx0 = 9, sx1 = w - 9, rt0 = 2.0f, rt1 = 6.6f, rb0 = h - 6.6f, rb1 = h - 2.0f;
        float lx0 = 5, lx1 = w - 5, ly0 = 3, ly1 = h - 3.5f;
        float ccx = corner % 2 == 0 ? lx0 : lx1, ccy = corner < 2 ? ly0 : ly1;

        // > 0 on the page: cells in from its edge.
        float Page(float x, float y)
        {
            switch (layout)
            {
                case FolioLayout.Leaf:
                {
                    float e = 1.1f * (v.N.Fbm(x * 0.35f + 50, y * 0.35f, 2) - 0.5f);
                    float s = MathF.Min(MathF.Min(x - lx0, lx1 - x), MathF.Min(y - ly0, ly1 - y)) + e;
                    float cut = MathF.Abs(x - ccx) + MathF.Abs(y - ccy) * 1.3f - 12 + 2.4f * (v.N.Fbm(x * 0.9f, y * 0.9f + 9, 2) - 0.5f);
                    return MathF.Min(s, cut);
                }
                case FolioLayout.Scroll:
                {
                    float e = 0.9f * (v.N.Fbm(y * 0.3f, 7, 2) - 0.5f);
                    return MathF.Min(MathF.Min(x - sx0 - e, sx1 - x + e), MathF.Min(y - rt1 + 0.5f, rb0 + 0.5f - y));
                }
                default:
                    return MathF.Min(MathF.Min(x - bx0, bx1 - x), MathF.Min(y - YT(x), YB(x) - y));
            }
        }
        // Which side of the gutter holds the picture, for a codex.
        bool Side(float x) => layout != FolioLayout.Codex || (recto ? x > gx + 1.2f : x < gx - 1.2f);

        // The vellum's tone at a point: dim and warm, the gutter in shadow, the leaf bowed, a few foxed spots.
        var fox = new List<(float x, float y, float r)>();
        for (int i = 0; i < 7; i++) fox.Add((hand.R(6, w - 6), hand.R(5, h - 5), hand.R(0.8f, 2.6f)));
        float Vellum(float x, float y, float edge)
        {
            float l = 0.19f + 0.06f * v.N.Fbm(x * 0.12f, y * 0.12f, 3);
            l *= 0.72f + 0.28f * Smooth(0, 4, edge);
            if (book)
            {
                float g = MathF.Abs(x - gx);
                l *= (1 - 0.6f * MathF.Exp(-g / 2.5f)) * (1 + 0.14f * MathF.Exp(-((g - 10) / 7) * ((g - 10) / 7)));
            }
            if (layout == FolioLayout.Scroll) l *= 0.55f + 0.45f * Smooth(0, 3.5f, MathF.Min(y - rt1, rb0 - y));
            foreach (var (fx, fy, fr) in fox)
            {
                float d = V.Len(x - fx, y - fy) / fr;
                if (d < 1) l *= 0.72f + 0.28f * d * d;
            }
            return l;
        }

        // The dark the page lies on, and what holds it: a board, two rolls.
        // The desk draws the page's edge: a contour on the vellum would outline the wash too, a box again.
        byte desk = v.Mat("desk", new[] { " ", " ", "." }, Edge.Contour, 0, bg: 0.4f);
        byte board = v.Mat("board", MRamps.Solid, Edge.Contour, 3, bg: 0.6f);
        byte fore = v.Mat("fore-edge", new[] { " ", "." }, Edge.Linear, 4, bg: 0.4f);
        byte vellum = v.Mat("vellum", new[] { " ", " ", ".", "·" }, Edge.None, 5, bg: 0.7f);
        var (my, mp) = v.T(v.Main == Hue.Grey ? Hue.Gold : v.Main, 0.35f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float s = Page(x, y);
            if (s > 0)
            {
                p.M = vellum; p.L = Vellum(x, y, s); p.Y = 0.25f; p.P = 0;
                if (book)
                {
                    // The fore-edges: the leaves of the block seen edge on.
                    float e = MathF.Min(x - bx0, bx1 - x);
                    if (e < 1.6f && (MathF.Abs(e - 0.3f) < 0.12f || MathF.Abs(e - 0.85f) < 0.12f || MathF.Abs(e - 1.4f) < 0.12f)) { p.M = fore; p.L = 0.3f; }
                }
                return;
            }
            p.M = desk; p.L = 0.01f + 0.015f * v.N.Fbm(x * 0.06f, y * 0.4f, 2); p.Y = 0.05f; p.P = 0;
            if (layout == FolioLayout.Leaf && Page(x - 0.9f, y - 0.7f) > 0) p.L *= 0.3f;   // the leaf's shadow
            if (book && x > bx0 - 1.6f && x < bx1 + 1.6f && y > YT(x) - 0.3f && y < YB(x) + 1.5f)
            {
                p.M = board; p.L = 0.09f + 0.04f * v.N.Value(x * 0.8f, y * 0.8f); p.Y = my; p.P = mp;
            }
        });
        if (layout == FolioLayout.Scroll)
        {
            byte roll = v.Mat("roll", new[] { " ", ".", ":", "=", "≡" }, Edge.Contour, 6, bg: 0.7f);
            byte knob = v.Mat("knob", MRamps.Solid, Edge.Contour, 7, bg: 0.9f);
            foreach (var (y0, y1) in new[] { (rt0, rt1), (rb0, rb1) })
            {
                float yc = (y0 + y1) / 2, rad = (y1 - y0) / 2;
                v.C.Paint((float x, float y, ref Px p) =>
                {
                    float t = (y - yc) / rad;
                    if (MathF.Abs(t) >= 1) return;
                    p.M = roll; p.L = 0.08f + 0.24f * MathF.Sqrt(1 - t * t) - 0.06f * t; p.Y = 0.3f; p.P = 0;
                }, sx0 - 2.5f, y0, sx1 + 2.5f, y1);
                foreach (float kx in new[] { sx0 - 4.2f, sx1 + 4.2f })
                    v.C.Paint((float x, float y, ref Px p) =>
                    {
                        float d = V.Ell(x, y, kx, yc, 1.7f, rad * 0.9f);
                        if (d <= 0) return;
                        p.M = knob; p.L = 0.25f + 0.3f * d; p.Y = my * 2; p.P = mp * 2;
                    }, kx - 2, y0, kx + 2, y1);
            }
        }

        // Where the picture stands, and how big.
        switch (layout)
        {
            case FolioLayout.Spread: v.Cx = gx; v.Cy = h * 0.40f; v.S = h * 0.26f; break;
            case FolioLayout.Codex: v.Cx = recto ? (gx + bx1) / 2 : (bx0 + gx) / 2; v.Cy = h * 0.38f; v.S = h * 0.2f; break;
            case FolioLayout.Leaf: v.Cx = recto ? w * 0.6f : w * 0.4f; v.Cy = h * 0.42f; v.S = h * 0.23f; break;
            default: v.Cx = w / 2f; v.Cy = h * 0.41f; v.S = h * 0.23f; break;
        }
        float roomX = layout == FolioLayout.Codex ? half / 2 - 1.5f : 99;
        float rc = MathF.Min(v.S * 1.3f, roomX - 0.5f), pw = MathF.Min(v.S * 1.3f, roomX - 0.5f), ph = v.S * 1.28f;
        // The miniature's rule: < 0 inside it, in cells from the inner line.
        float Rim(float x, float y)
        {
            float dx = MathF.Abs(x - v.Cx), dy = y - v.Cy;
            switch (pic)
            {
                case 0: return V.Len(x - v.Cx, dy) - rc;
                case 1: return MathF.Max(dx - pw, MathF.Abs(dy) - ph);
                default:
                {
                    float ay = v.Cy - ph + pw;
                    return y < ay ? V.Len(x - v.Cx, y - ay) - pw : MathF.Max(dx - pw, dy - ph);
                }
            }
        }

        // The picture: the ground laid inside the rule, the motif free to break out over it.
        int fieldFrom = v.C.Mats.Count;
        v.Inside = (x, y) => Rim(x, y) < -0.7f && Page(x, y) > 1 && Side(x);
        m.Field(v);
        // The ground is paint laid on the vellum, never darker than the page under it: a field drawn
        // dark on dark vellum is a blot. Its darks become the vellum's own tone and its lights are
        // laid over it, so the pattern reads as worked into a painted ground. Before the motif, so
        // that the halo then cuts the motif out of it.
        v.C.Paint((float x, float y, ref Px p) =>
        {
            if (p.M < fieldFrom) return;
            float base0 = Vellum(x, y, Page(x, y));
            p.L = base0 * 1.15f + 0.03f + p.L * 0.4f;
        });
        v.Inside = (x, y) => Page(x, y) > 0.8f && Side(x) && Rim(x, y) < v.S * 0.3f;
        v.BeginMotif();
        m.Motif(v);
        v.Halo(1.7f, 0.9f);
        v.Inside = (x, y) => true;

        // The rule: two inked lines round the ground, and at a panel's corners a gilded boss.
        byte ink = v.Mat("ink", new[] { " ", ".", "·", "o" }, Edge.Contour, 12, bg: 0.8f);
        byte gilt = v.Mat("gilt", MRamps.Solid, Edge.Contour, 13, bg: 0.9f);
        var (iy, ip) = v.T(v.Main == Hue.Grey ? Hue.Gold : v.Main, 0.75f);
        var (gy0, gp0) = v.T(Hue.Gold, 0.9f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            if (p.M >= v.MotifFrom || Page(x, y) < 0.6f || !Side(x)) return;
            float d = Rim(x, y);
            if (pic != 0)
            {
                float bx = MathF.Abs(MathF.Abs(x - v.Cx) - pw - 0.45f), by = MathF.Abs(MathF.Abs(y - v.Cy) - ph - 0.45f);
                bool lower = y > v.Cy;
                if (bx < 1.3f && by < 1.3f && (pic == 1 || lower)) { p.M = gilt; p.L = 0.75f - 0.2f * MathF.Max(bx, by); p.Y = gy0; p.P = gp0; return; }
            }
            if ((d > -0.5f && d < 0) || (d > 0.8f && d < 1.15f)) { p.M = ink; p.L = 0.7f; p.Y = iy; p.P = ip; }
        });
        // The gutter: the picture runs into the fold like everything else on the page.
        if (book)
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float g = MathF.Abs(x - gx);
                if (g < 7 && Page(x, y) > 0) p.L *= 1 - 0.85f * MathF.Exp(-g / 1.8f);
            });

        // What is drawn, cell by cell: anything on the page that is not bare vellum keeps the words off.
        var drawn = new bool[w * h];
        for (int cy = 0; cy < h; cy++)
            for (int cx = 0; cx < w; cx++)
            {
                int n = 0;
                for (int j = 0; j < Canvas.S && n == 0; j++)
                    for (int i = 0; i < Canvas.S; i++)
                    {
                        byte mm = v.C.Px[(cy * Canvas.S + j) * v.C.PW + cx * Canvas.S + i].M;
                        if (mm >= fieldFrom) { n++; break; }
                    }
                drawn[cy * w + cx] = n > 0;
            }
        var (gy, gp) = v.T(v.Main == Hue.Grey ? Hue.Gold : v.Main, 0.85f);
        var (py, pp) = v.T(Hue.Purple, 0.9f);

        // A diagram's labels: leaders from parts of the motif out to a letter in the clear.
        if (labels)
        {
            var parts = new List<(int x, int y)>();
            for (int cy = 0; cy < h; cy++)
                for (int cx = 0; cx < w; cx++)
                {
                    int n = 0;
                    for (int j = 0; j < Canvas.S; j++)
                        for (int i = 0; i < Canvas.S; i++)
                            if (v.C.Px[(cy * Canvas.S + j) * v.C.PW + cx * Canvas.S + i].M >= v.MotifFrom) n++;
                    if (n >= 10) parts.Add((cx, cy));
                }
            var chosen = new List<(int x, int y)>();
            if (parts.Count > 0) chosen.Add(parts[hand.I(0, parts.Count)]);
            while (chosen.Count < 3 && chosen.Count < parts.Count)
            {
                (int x, int y) far = parts[0]; float fd = -1;
                foreach (var q in parts)
                {
                    float d = float.MaxValue;
                    foreach (var c in chosen) d = MathF.Min(d, V.Len(q.x - c.x, q.y - c.y));
                    if (d > fd) { fd = d; far = q; }
                }
                chosen.Add(far);
            }
            for (int li = 0; li < chosen.Count; li++)
            {
                var (ax, ay) = chosen[li];
                float dx = ax + 0.5f - v.Cx, dy = (ay + 0.5f - v.Cy) * 0.5f, dl = V.Len(dx, dy);
                if (dl < 1e-3f) { dx = 1; dy = 0; dl = 1; }
                dx /= dl; dy /= dl;
                int clear = 0, lastX = -1, lastY = -1;
                var dots = new List<(int x, int y)>();
                for (float t = 0.5f; t < 40; t += 0.5f)
                {
                    int x = (int)MathF.Floor(ax + 0.5f + dx * t), y = (int)MathF.Floor(ay + 0.5f + dy * t);
                    if (x < 0 || y < 0 || x >= w || y >= h || Page(x + 0.5f, y + 0.5f) < 1.5f) { dots.Clear(); break; }
                    if (x == lastX && y == lastY) continue;
                    lastX = x; lastY = y;
                    bool free = !drawn[y * w + x];
                    clear = free ? clear + 1 : 0;
                    dots.Add((x, y));
                    if (clear >= 3) break;
                }
                if (dots.Count < 2 || clear < 3) continue;
                bool outside = false;
                for (int i = 0; i < dots.Count - 1; i++)
                {
                    var (x, y) = dots[i];
                    var px = v.C.Px[(y * Canvas.S + 2) * v.C.PW + x * Canvas.S + 2];
                    outside |= px.M < v.MotifFrom;
                    if (outside) v.C.Stamp(x, y, '.', 0.85f, gy, gp);
                    drawn[y * w + x] = true;
                }
                var (lx, ly) = dots[^1];
                v.C.Stamp(lx, ly, "abc"[li], 0.95f, gy, gp);
                drawn[ly * w + lx] = true;
            }
        }

        // Where the words may go: on the page, in from its edge and the gutter, clear of anything drawn.
        var blocked = new bool[w * h];
        for (int cy = 0; cy < h; cy++)
            for (int cx = 0; cx < w; cx++)
            {
                float x = cx + 0.5f, y = cy + 0.5f;
                bool b = Page(x, y) < 2.2f || (book && MathF.Abs(x - gx) < 3.2f);
                for (int j = -1; j <= 1 && !b; j++)
                    for (int i = -2; i <= 2 && !b; i++)
                    {
                        int xx = cx + i, yy = cy + j;
                        if (xx >= 0 && yy >= 0 && xx < w && yy < h && drawn[yy * w + xx]) b = true;
                    }
                blocked[cy * w + cx] = b;
            }

        // The leaf's number at its foot, in the outer corner.
        string no = "f." + Roman(folioNo) + (recto ? "r" : "v");
        for (int y = h - 2; y > 0; y--)
        {
            int x1 = w - 1;
            while (x1 > 0 && Page(x1 + 0.5f, y + 0.5f) < 2.2f) x1--;
            if (x1 < w / 2) continue;
            if (Page(x1 - no.Length + 0.5f, y + 0.5f) < 2.2f) continue;
            v.C.StampText(x1 - no.Length, y, no, 0.4f, 0.15f, 0);
            for (int i = -1; i <= no.Length; i++) if (x1 - no.Length + i >= 0 && x1 - no.Length + i < w) blocked[y * w + x1 - no.Length + i] = true;
            break;
        }

        // The mind's own words, the newer text, run round the picture. A paragraph may end at a full
        // stop; the next opens with a pilcrow and a rubricated word.
        var words = (m.Persona + ". " + m.Sample).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int wi = 0;
        bool first = true, rubric = false;
        var textRows = new HashSet<int>();
        for (int y = 1; y < h - 1; y += 2)
        {
            bool broke = false;
            for (int x = 0; x < w && !broke; )
            {
                if (blocked[y * w + x]) { x++; continue; }
                int end = x;
                while (end < w && !blocked[y * w + end]) end++;
                int cx = x;
                while (true)
                {
                    if (first)
                    {
                        if (cx + 2 > end) break;
                        // The initial is the first word's first letter; the rest of the word follows it.
                        string w0 = words[0];
                        v.C.Stamp(cx, y, char.ToUpperInvariant(w0[0]), 0.95f, py, pp);
                        for (int i = 1; i < w0.Length && cx + i < end; i++) v.C.Stamp(cx + i, y, w0[i], 0.55f, 0.12f, 0);
                        cx += w0.Length + 1; wi = 1; first = false; textRows.Add(y);
                        continue;
                    }
                    string word = words[wi % words.Length];
                    if (cx + word.Length + (rubric ? 2 : 0) > end) break;
                    if (rubric) { v.C.Stamp(cx, y, '¶', 0.9f, py, pp); cx += 2; }
                    for (int i = 0; i < word.Length; i++)
                        v.C.Stamp(cx + i, y, word[i], rubric ? 0.65f : 0.55f, rubric ? py * 0.7f : 0.12f, rubric ? pp * 0.7f : 0);
                    textRows.Add(y);
                    rubric = false;
                    wi++;
                    cx += word.Length + 1;
                    if (word.EndsWith('.') && hand.F() < 0.3f) { rubric = true; broke = true; break; }
                }
                x = end;
            }
        }

        // The older text, scraped off and showing through between the lines: runes, faint, in patches.
        var rr = v.C.Sub("runes");
        for (int y = 2; y < h - 1; y += 2)
            for (int x = 1; x < w - 1; x++)
            {
                if (blocked[y * w + x] || v.C.Stamps[y * w + x].On) continue;
                if (v.N.Fbm(x * 0.09f + 40, y * 0.09f, 3) < 0.5f || rr.F() < 0.3f) continue;
                v.C.Stamp(x, y, Runes[rr.I(0, Runes.Length)], 0.62f + rr.R(0, 0.1f), py * 0.8f, pp * 0.8f);
            }

        // A hand pointing at a line from the margin.
        var rows = textRows.OrderBy(y => y).ToList();
        if (rows.Count > 4)
        {
            int my0 = rows[hand.I(1, rows.Count - 1)];
            for (int x = 0; x < w; x++)
                if (Page(x + 0.5f, my0 + 0.5f) > 0.6f)
                {
                    if (!v.C.Stamps[my0 * w + x].On && !drawn[my0 * w + x]) v.C.Stamp(x, my0, '☞', 0.85f, 0, 0);
                    break;
                }
        }
        string layoutName = layout switch
        {
            FolioLayout.Spread => "open book, across the gutter",
            FolioLayout.Codex => $"open book, on the {(recto ? "right" : "left")} page",
            FolioLayout.Leaf => "torn leaf",
            _ => "scroll",
        };
        return $"{layoutName}, {(pic == 0 ? "roundel" : pic == 1 ? "panel" : "arched panel")}{(labels ? ", labelled" : "")}";
    }

    static float Smooth(float a, float b, float x) { float t = Math.Clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }

    static string Roman(int n)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var (val, s) in new[] { (100, "c"), (90, "xc"), (50, "l"), (40, "xl"), (10, "x"), (9, "ix"), (5, "v"), (4, "iv"), (1, "i") })
            while (n >= val) { sb.Append(s); n -= val; }
        return sb.ToString();
    }
}
