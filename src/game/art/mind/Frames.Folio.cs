#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

public static partial class Frames
{
    // ── Folio: a page of a palimpsest ──
    //
    // The page is an object lying in the dark: an open book, the picture across the gutter and darkened
    // by its fold, or a scroll between its rolls. The picture is a miniature painted in the middle of the
    // page: its ground laid inside ruled lines (a roundel, a panel, or a panel arched at the top), a little
    // smaller than the motif would like so whole lines of words run either side of it, and the motif
    // standing on it, free to break out over the rules as an illuminator's figures do. The mind's own
    // words (its name, then what its description says of it) run round whatever is drawn, and an older
    // text in runes, scraped off, shows between the lines. The mind's id picks, in this order: the page,
    // the miniature's shape, whether the motif is annotated like a diagram, the leaf's number.
    //
    // Two more pages carry two pictures, the mind's own thing on the left and what faces it on the right
    // (MindRecipe.Facing): the open book with a small miniature in the middle of each page (Diptych,
    // look 2), and the same book with the left page's miniature at its head and the right page's at its
    // foot (Staggered, look 3), the words running under the one and over the other. A mind names
    // either (sigils.tsv's look=2 or look=3); no mind is drawn on them otherwise.
    //
    // There were two other pages, the picture on one page of an open book and a torn leaf, and a
    // fourth shape of miniature, a wash fading into the vellum with no edge. The two pages were let go
    // for the two that read best as a book and as parchment (a book's minds went to the open book, a
    // leaf's to the scroll); the wash read as a stain on the page and not a picture on it. The
    // miniature stood a little high, to leave the words room under it, and read as off its page.

    /// <summary>The newer text's ink: read before the runes scraped off under it, and before the vellum.</summary>
    const float Ink = 0.8f;

    static readonly char[] Runes = "ᚠᚢᚦᚨᚱᚲᚷᚹᚺᚾᛁᛃᛇᛈᛉᛊᛏᛒᛖᛗᛚᛜᛞᛟ".ToCharArray();

    static string Folio(V v, MindRecipe m, int look)
    {
        int w = v.W, h = v.H;
        var k = v.C.Sub("folio-look");
        int pick = k.I(0, 4);                                   // four pages once: two each now
        var layout = look >= 0 ? (FolioLayout)(look % Looks(Frame.Folio)) : m.Page ?? (FolioLayout)(pick / 2);
        float shape = k.F();
        int pic = shape < 0.4f ? 0 : shape < 0.72f ? 1 : 2;     // roundel, panel, arched panel
        bool labels = k.F() < 0.55f;
        bool recto = k.F() < 0.5f;
        k.I(0, 4);                                              // the torn leaf's corner, once: still drawn, so the numbers stand
        int folioNo = k.I(9, 140);
        var hand = v.C.Sub("folio-hand");      // the scribe's: where a line breaks, the marks, the foxing

        float gx = w / 2f;
        bool book = layout != FolioLayout.Scroll, stagger = layout == FolioLayout.Staggered, two = layout == FolioLayout.Diptych || stagger;
        float bx0 = 3.5f, bx1 = w - 3.5f, half = gx - bx0;
        float YT(float x) { float g = MathF.Abs(x - gx) / half; return 3.6f + 1.5f * MathF.Exp(-g * half / 3.5f) - 1.0f * g * g; }
        float YB(float x) { float g = MathF.Abs(x - gx) / half; return h - 4.2f - 1.2f * MathF.Exp(-g * half / 3.5f) + 0.8f * g * g; }
        float sx0 = 9, sx1 = w - 9, rt0 = 2.0f, rt1 = 6.6f, rb0 = h - 6.6f, rb1 = h - 2.0f;

        // > 0 on the page: cells in from its edge.
        float Page(float x, float y)
        {
            if (layout == FolioLayout.Scroll)
            {
                float e = 0.9f * (v.N.Fbm(y * 0.3f, 7, 2) - 0.5f);
                return MathF.Min(MathF.Min(x - sx0 - e, sx1 - x + e), MathF.Min(y - rt1 + 0.5f, rb0 + 0.5f - y));
            }
            return MathF.Min(MathF.Min(x - bx0, bx1 - x), MathF.Min(y - YT(x), YB(x) - y));
        }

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

        // Where the picture stands, and how big: in the middle of the page, which on both is the
        // middle of the picture (the book's leaves bow as much at its head as at its foot, the
        // scroll's rolls are the same height); with a picture on each page, in the middle of each, or
        // staggered, across the head of the left page and the foot of the right, set in from the
        // leaves' edges as far as from the gutter, the words running under the one and over the
        // other. Set against the outer margin, a column of words beside it, the picture read as
        // pressed to the book's edge.
        // The rule is sized in cells, so that the words have room round it and the page reads as a
        // page, and the motif from the rule: a symbol is drawn up to 1.3 times its frame's size where
        // that size is small (Sigils.Motif), which would fill a smaller box as fully as the large one.
        // A panel is a little smaller than a roundel, which leaves the words its corners.
        float pw, ph, rc;
        if (two) { pw = 11f; ph = 11.5f; rc = 12f; }
        else if (book) { pw = 15.5f; ph = 15f; rc = 17f; }
        else { pw = 14.5f; ph = 14f; rc = 15.5f; }
        // Two pictures are two shapes, as an illuminator varies them down a book: the facing page's
        // is another of the three, from a stream of its own so that nothing else the id picks moves.
        int[] pics = two ? new[] { pic, (pic + 1 + v.C.Sub("folio-facing-shape").I(0, 2)) % 3 } : new[] { pic };
        float HW(int s) => s == 0 ? rc : pw;
        float HH(int s) => s == 0 ? rc : ph;
        float pageMid = gx - (gx - bx0) / 2f - 0.5f;
        (float x, float y)[] centres;
        if (stagger)
            centres = new[] { (pageMid, YT(pageMid) + 4.65f + HH(pics[0])), (w - pageMid, YB(w - pageMid) - 4.65f - HH(pics[1])) };
        else if (two) centres = new[] { (pageMid, h / 2f), (w - pageMid, h / 2f) };
        else centres = new[] { (gx, h / 2f) };
        v.Cx = gx; v.Cy = h / 2f;
        v.S = HW(pic) * 0.62f;
        // Whose picture a point is nearest: the page it is on.
        int Side(float x) => centres.Length == 1 || x < gx ? 0 : 1;
        // The miniature's rule: < 0 inside it, in cells from the inner line.
        float RimAt(float x, float y, int i)
        {
            var c = centres[i];
            float dx = MathF.Abs(x - c.x), dy = y - c.y;
            switch (pics[i])
            {
                case 0: return V.Len(x - c.x, dy) - rc;
                case 1: return MathF.Max(dx - pw, MathF.Abs(dy) - ph);
                default:
                {
                    float ay = c.y - ph + pw;
                    return y < ay ? V.Len(x - c.x, y - ay) - pw : MathF.Max(dx - pw, dy - ph);
                }
            }
        }

        // The picture: the ground laid inside the rule, the motif free to break out over it. On the
        // spread each page has its own, the same mind drawn twice as a book repeats its device.
        int fieldFrom = v.C.Mats.Count;
        for (int i = 0; i < centres.Length; i++)
        {
            int ci = i;
            v.Cx = centres[i].x; v.Cy = centres[i].y; v.S = HW(pics[i]) * 0.62f;
            v.Inside = (x, y) => RimAt(x, y, ci) < -0.7f && Page(x, y) > 1;
            m.Field(v);
        }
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
        v.BeginMotif();
        // A picture on each page is two things, the mind's own on the left and what faces it on the right
        // (MindRecipe.Facing): one thing twice read as a printer's ornament, not a book about anything.
        for (int i = 0; i < centres.Length; i++)
        {
            int ci = i;
            v.Cx = centres[i].x; v.Cy = centres[i].y; v.S = HW(pics[i]) * 0.62f;
            v.Inside = (x, y) => Page(x, y) > 0.8f && RimAt(x, y, ci) < v.S * 0.3f;
            (i == 1 && m.Facing != null ? m.Facing : m.Motif)(v);
        }
        v.Cx = gx; v.Cy = h / 2f; v.S = HW(pic) * 0.62f;
        v.Halo(1.7f, 0.9f);
        v.Inside = (x, y) => true;

        // The rule: two inked lines round the ground, and at a panel's corners a gilded boss.
        byte ink = v.Mat("ink", new[] { " ", ".", "·", "o" }, Edge.Contour, 12, bg: 0.8f);
        byte gilt = v.Mat("gilt", MRamps.Solid, Edge.Contour, 13, bg: 0.9f);
        var (iy, ip) = v.T(v.Main == Hue.Grey ? Hue.Gold : v.Main, 0.75f);
        var (gy0, gp0) = v.T(Hue.Gold, 0.9f);
        float boss = two ? 1.0f : 1.3f;
        v.C.Paint((float x, float y, ref Px p) =>
        {
            if (p.M >= v.MotifFrom || Page(x, y) < 0.6f) return;
            int si = Side(x);
            var c = centres[si];
            float d = RimAt(x, y, si);
            if (pics[si] != 0)
            {
                float bx = MathF.Abs(MathF.Abs(x - c.x) - pw - 0.45f), by = MathF.Abs(MathF.Abs(y - c.y) - ph - 0.45f);
                bool lower = y > c.y;
                if (bx < boss && by < boss && (pics[si] == 1 || lower)) { p.M = gilt; p.L = 0.75f - 0.2f * MathF.Max(bx, by); p.Y = gy0; p.P = gp0; return; }
            }
            if ((d > -0.5f && d < 0) || (d > 0.8f && d < 1.15f)) { p.M = ink; p.L = 0.7f; p.Y = iy; p.P = ip; }
        });
        // The gutter: the picture runs into the fold like everything else on the page, but the fold darkens
        // the picture less than the bare vellum, so what stands across it is shaded there and not put out.
        if (book)
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float g = MathF.Abs(x - gx);
                if (g >= 7 || Page(x, y) <= 0) return;
                float k = p.M == vellum || p.M == fore || p.M == board || p.M == desk ? 0.85f : 0.5f;
                p.L *= 1 - k * MathF.Exp(-g / 1.8f);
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
                var c = centres[Side(ax + 0.5f)];
                float dx = ax + 0.5f - c.x, dy = (ay + 0.5f - c.y) * 0.5f, dl = V.Len(dx, dy);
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
            v.C.StampText(x1 - no.Length, y, no, 0.55f, 0.15f, 0);
            for (int i = -1; i <= no.Length; i++) if (x1 - no.Length + i >= 0 && x1 - no.Length + i < w) blocked[y * w + x1 - no.Length + i] = true;
            break;
        }

        // The mind's own words, the newer text, run round the picture. A paragraph may end at a full
        // stop; the next opens with a pilcrow and a rubricated word.
        var words = (m.Persona + ". " + m.Sample).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int wi = 0;
        bool first = true, rubric = false;
        string carry = null;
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
                        // The initial is the first word's first letter; the rest of the word follows it. The
                        // first word is the mind's name: it waits for a line it fits whole, and is broken only
                        // on a line wide enough that it could never fit one (then at its own hyphen, if any).
                        string w0 = words[0];
                        int fit = end - cx;
                        if (w0.Length > fit)
                        {
                            if (fit < 12) break;
                            int at = w0.LastIndexOf('-', fit - 1) + 1;
                            if (at < 3) at = fit - 1;
                            carry = w0[at..];
                            w0 = w0[..at] + (w0[at - 1] == '-' ? "" : "-");
                        }
                        v.C.Stamp(cx, y, char.ToUpperInvariant(w0[0]), 0.95f, py, pp);
                        for (int i = 1; i < w0.Length; i++) v.C.Stamp(cx + i, y, w0[i], Ink, 0.12f, 0);
                        cx += w0.Length + 1; wi = 1; first = false; textRows.Add(y);
                        if (carry != null) break;
                        continue;
                    }
                    string word = carry ?? words[wi % words.Length];
                    int lead = rubric ? 2 : 0;
                    if (cx + word.Length + lead > end)
                    {
                        // A word longer than a narrow column (the mind's name beside the picture) would
                        // wait for a wide line and leave every column under it empty: break it as a scribe
                        // would, at its own hyphen if one falls in the room, else with one.
                        int room = end - cx - lead;
                        if (cx != x || room < 5) break;
                        int cut = word.LastIndexOf('-', room - 1) + 1;
                        if (cut < 3) cut = room - 1;
                        string head = word[..cut] + (word[cut - 1] == '-' ? "" : "-");
                        if (rubric) { v.C.Stamp(cx, y, '¶', 0.9f, py, pp); cx += 2; }
                        for (int i = 0; i < head.Length; i++)
                            v.C.Stamp(cx + i, y, head[i], rubric ? Ink + 0.06f : Ink, rubric ? py * 0.7f : 0.12f, rubric ? pp * 0.7f : 0);
                        textRows.Add(y);
                        rubric = false;
                        carry = word[cut..];
                        break;
                    }
                    if (rubric) { v.C.Stamp(cx, y, '¶', 0.9f, py, pp); cx += 2; }
                    for (int i = 0; i < word.Length; i++)
                        v.C.Stamp(cx + i, y, word[i], rubric ? Ink + 0.06f : Ink, rubric ? py * 0.7f : 0.12f, rubric ? pp * 0.7f : 0);
                    textRows.Add(y);
                    rubric = false;
                    carry = null;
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
                v.C.Stamp(x, y, Runes[rr.I(0, Runes.Length)], 0.44f + rr.R(0, 0.08f), py * 0.8f, pp * 0.8f);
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
        // The fold itself: the shadow above darkens the paint, but the converter draws an edge, a
        // contour or a rule lit whatever lies under it, so the panel's lines ran on across the gutter
        // as bright as anywhere. In the two cells either side of the fold every material is drawn
        // as a twin with no edge: the same glyphs, read off the shaded paint alone, so the motif and
        // its rules go on through the fold darkened, never blanked. (Blanking it parted the picture
        // in two, which hid what of the motif stood on the fold.)
        if (book)
        {
            var twin = new Dictionary<byte, byte>();
            int f0 = (int)MathF.Floor(gx) - 1, f1 = f0 + 2;
            v.C.Paint((float x, float y, ref Px p) =>
            {
                if (Page(x, y) <= 0) return;
                var mt = v.C.Mats[p.M];
                if (mt.Edge == Edge.None) return;
                if (!twin.TryGetValue(p.M, out byte t))
                    twin[p.M] = t = v.C.Mat(mt.Name + " in the fold", mt.Ramp, Edge.None, mt.Z, mt.SketchLines, mt.Bg);
                p.M = t;
            }, f0, 0, f1, h);
            for (int cy = 0; cy < h; cy++)
                for (int cx = f0; cx < f1; cx++)
                    if (Page(cx + 0.5f, cy + 0.5f) > 0 && v.C.Stamps[cy * w + cx].On) v.C.Stamps[cy * w + cx].L *= 0.45f;
        }

        string layoutName = stagger ? "open book, a picture at the head of one page and the foot of the other" : two ? "open book, a picture on each page" : book ? "open book, across the gutter" : "scroll";
        static string ShapeName(int s) => s == 0 ? "roundel" : s == 1 ? "panel" : "arched panel";
        return $"{layoutName}, {string.Join(" and ", pics.Select(ShapeName))}{(labels ? ", labelled" : "")}";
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
