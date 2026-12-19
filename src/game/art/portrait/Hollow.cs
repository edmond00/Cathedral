#nullable disable
// The hollow look: the pushed film, read through the sculpture's segmentation. Every part has its hue (within gold,
// purple and grey) and, inside it, its own texture of glyphs, the light carried by the colour; the hair is stroked
// along its flow; the eyes are emptied to black, with a pin of light where each pupil was.
using System.Diagnostics;
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.PortraitArt;

/// <summary>The readability levers. The default is "soft" (every lever, mild); "as was" turns them all off.</summary>
sealed class ReadOpt
{
    public bool Dodge, Recede, Rim, Lead, Calm, Bed, Lift, Quiet, Sil, Mild;
    public string Name = "as was";
    public static ReadOpt Soft => Parse("soft");
    public static ReadOpt Parse(string spec)
    {
        var o = new ReadOpt { Name = spec };
        foreach (var k in spec.Split('+'))
            switch (k) { case "dodge": o.Dodge = true; break; case "recede": o.Recede = true; break; case "rim": o.Rim = true; break; case "lead": o.Lead = true; break; case "calm": o.Calm = true; break; case "bed": o.Bed = true; break; case "lift": o.Lift = true; break; case "quiet": o.Quiet = true; break; case "sil": o.Sil = true; break; case "mild": o.Mild = true; break;
                    case "soft": o.Dodge = o.Recede = o.Calm = o.Bed = o.Lift = o.Quiet = o.Sil = o.Mild = true; break;
                    case "read": o.Dodge = o.Recede = o.Calm = o.Bed = o.Lift = o.Quiet = o.Sil = true; break; }
        return o;
    }
}

static class Hollow
{
    /// <summary>A part's family, for the readability levers: which parts a line is drawn between.</summary>
    static int Family(Seg k) => k switch
    {
        Seg.Face or Seg.Lips or Seg.Neck or Seg.Hand or Seg.Sclera or Seg.Iris or Seg.Pupil or Seg.Teeth => 1,
        Seg.Hair or Seg.Brow or Seg.Beard => 2, Seg.Cloth => 3, Seg.Metal => 4, Seg.Prop => 5, Seg.Fur => 6, Seg.Glow => 7, _ => 0,
    };

    static float Quantile(List<float> v, float q)
    {
        if (v.Count == 0) return 0;
        v.Sort(); return v[(int)(q * (v.Count - 1))];
    }
    const int N = Cut.Cells, C = Cut.C, OUT = N * C;

    // sparse to dense: a part's texture
    static readonly Dictionary<string, string> Ramp = new()
    {
        ["skin"] = " ·.:;+=≡", ["beard"] = " ,~≈§&%", ["cloth"] = " .,:;=≡#", ["metal"] = " ░▒▓█",
        ["prop"] = " .:=≡#§", ["nimbus"] = " ·:*✶✦", ["ground"] = " ", ["fur"] = " ,;~≈§&%", ["glow"] = " ·*✶✦",
        ["pattern"] = " ·.:+", ["stone"] = " .:;=#▒", ["sky"] = " ",
    };

    static string Part(Seg s) => s switch
    {
        Seg.Ground => "ground", Seg.Nimbus => "nimbus", Seg.Face or Seg.Lips or Seg.Neck or Seg.Hand => "skin",
        Seg.Sclera or Seg.Iris or Seg.Pupil => "eye", Seg.Hair => "hair", Seg.Brow or Seg.Beard => "beard", Seg.Teeth => "teeth",
        Seg.Cloth => "cloth", Seg.Metal => "metal", Seg.Prop => "prop", Seg.Fur => "fur", Seg.Glow => "glow",
        Seg.Corona => "nimbus", Seg.Pattern => "pattern", Seg.Stone => "stone", Seg.Sky => "sky", Seg.Star => "glow", _ => null,
    };

    /// <summary>A hue per part: (yellow, purple) amounts for Cut.Color.</summary>
    static (float y, float p) Hue(Seg k, Bust s, bool goldEyes) => k switch
    {
        Seg.Face or Seg.Neck or Seg.Hand => SkinLit(s),                                     // the game's skin, lit
        Seg.Lips => !s.Male ? (0, 1f) : s.SkinC == "pink" ? (0, 0.95f) : (0, 0.75f),
        Seg.Hair or Seg.Brow or Seg.Beard => HairHue(s),
        Seg.Iris => Look.IrisTone(s.EyeC) is var (_, iy, ip) ? (iy, ip) : (0, 0),
        Seg.Cloth => s.ClothHue switch { "grey" => (0, 0), "umber" => (0.3f, 0), _ => (0, 0.35f) },
        Seg.Metal => (s.Gold ? 0.8f : 0, 0),
        Seg.Prop => (0.45f, 0),
        Seg.Nimbus => (0.8f, 0),
        Seg.Fur => (0, 0),                                                                   // grey pelt
        Seg.Glow or Seg.Star => (1f, 0),
        Seg.Corona => (0.85f, 0),
        Seg.Pattern => s.PatGold ? (0.45f, 0) : (0, 0.6f),
        Seg.Stone => (0, 0),
        Seg.Sky => (0, 0.55f),
        Seg.Ground => (0, 0.45f),
        _ => (0, 0),
    };

    /// <summary>The skin's hue lit and in shadow: the game's tones, pushed apart so the five read at a glance, and
    /// greyed with the years (an old skin loses its colour, a young one keeps it).</summary>
    static (float y, float p) SkinLit(Bust s)
    {
        var (y, p) = s.SkinC switch { "white" => (0.34f, 0f), "bronze" => (0.95f, 0f), "dark" => (0.8f, 0.1f), "pink" => (0f, 0.5f), _ => (0f, 0.16f) };
        float a = AgeHue(s); return (y * a, p * a);
    }
    static (float y, float p) SkinShade(Bust s)
    {
        var (y, p) = s.SkinC switch { "white" => (0.1f, 0.22f), "bronze" => (0.72f, 0.08f), "dark" => (0.35f, 0.5f), "pink" => (0f, 0.62f), _ => (0f, 0.36f) };
        float a = AgeHue(s); return (y * a, p * a);
    }
    static float AgeHue(Bust s) => 1.1f - 0.4f * Math.Clamp((s.Age - 0.35f) / 0.55f, 0, 1);
    /// <summary>How light each skin is drawn, relative to the face's working light: the lever that parts white from
    /// pale and bronze from dark, since within the three hues two of each pair differ by little else.</summary>
    static float SkinGain(Bust s) => s.SkinC switch { "pale" => 1.22f, "white" => 1.0f, "pink" => 1.02f, "bronze" => 0.86f, _ => 0.56f };
    /// <summary>How light each hair colour is drawn: blond and white light, black near black, bronze and grey between.</summary>
    static float HairGain(Bust s)
    {
        float g = s.HairC switch { "blond" => 1.7f, "white" => 1.6f, "bronze" => 0.9f, "grey" => 0.95f, _ => 0.62f };
        return g + (1.3f - g) * s.Grey;     // greying lifts every colour toward the same silver
    }
    /// <summary>The hair's hue: the game's, brought up to the hollow look's strength (its black is a faint violet there).</summary>
    static (float y, float p) HairHue(Bust s)
    {
        var (_, y, p) = Look.HairTone(s.HairC, s.Grey);
        // blond a pale straw, bronze a full copper gold, black a violet black, white a cold silver, grey a plain grey
        if (s.HairC == "white") return (0, 0.1f * (1 - s.Grey * 0.5f));     // a cold silver: a trace of violet, no more
        float k = s.HairC switch { "blond" => 0.5f, "bronze" => 1.25f, _ => 1.1f };     // blond pale straw, nearer white than gold
        return (Math.Clamp(y * k, 0, 1), Math.Clamp(p * 3f, 0, 1));
    }

    /// <summary>An ethnographic plate: the sitter in a ruled window on an engraved ground, the plate's number over the
    /// window and the people's name under it. The same composition for every people, so a box of them reads as the
    /// pages of one atlas and only the faces differ.</summary>
    static void PlateFrame(char[] ch, float[] fg, float[] bg, float[] Yc, float[] Pc, string[] part, int no, string people)
    {
        const int top = 6, bot = 72, left = 5, right = 74;
        static bool Fig(string p) => p is "skin" or "eye" or "hair" or "beard" or "teeth" or "cloth" or "metal" or "prop" or "fur" or "glow";
        void Put(int x, int y, char c, float f, float yy = 0.3f, float pp = 0)
        { int i = y * N + x; ch[i] = c; fg[i] = f; bg[i] = 0; Yc[i] = yy; Pc[i] = pp; }
        var figure = new bool[N * N];
        for (int i = 0; i < N * N; i++) figure[i] = Fig(part[i]);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                int i = y * N + x;
                bool inside = y > top && y < bot && x > left && x < right;
                if (!inside) { ch[i] = ' '; fg[i] = bg[i] = 0; continue; }
                if (figure[i]) continue;
                // the engraved ground: level lines a row apart, darker behind the lit side of the head and lighter
                // behind its dark side (the light comes from image-left), kept a cell clear of the figure
                bool near = false;
                for (int dy = -1; dy <= 1 && !near; dy++) for (int dx = -1; dx <= 1; dx++) { int yy = y + dy, xx = x + dx; if (yy >= 0 && yy < N && xx >= 0 && xx < N && figure[yy * N + xx]) { near = true; break; } }
                if (near || y % 2 == 1) { ch[i] = ' '; fg[i] = bg[i] = 0; continue; }
                float t = (x - left) / (float)(right - left);
                Put(x, y, '─', 0.13f + 0.2f * t, 0.12f, 0);
            }
        // the ruled window: a double rule, and a thin one round it
        for (int x = left; x <= right; x++) { Put(x, top, '═', 0.5f); Put(x, bot, '═', 0.5f); }
        for (int y = top; y <= bot; y++) { Put(left, y, '║', 0.5f); Put(right, y, '║', 0.5f); }
        Put(left, top, '╔', 0.5f); Put(right, top, '╗', 0.5f); Put(left, bot, '╚', 0.5f); Put(right, bot, '╝', 0.5f);
        for (int x = left - 2; x <= right + 2; x++) { Put(x, top - 2, '─', 0.3f); Put(x, bot + 2, '─', 0.3f); }
        for (int y = top - 2; y <= bot + 2; y++) { Put(left - 2, y, '│', 0.3f); Put(right + 2, y, '│', 0.3f); }
        Put(left - 2, top - 2, '┌', 0.3f); Put(right + 2, top - 2, '┐', 0.3f); Put(left - 2, bot + 2, '└', 0.3f); Put(right + 2, bot + 2, '┘', 0.3f);
        void Text(string t, int y, float f, float yy)
        {
            int x0 = (N - t.Length) / 2;
            for (int k = 0; k < t.Length; k++) if (x0 + k >= 0 && x0 + k < N) Put(x0 + k, y, t[k], t[k] == ' ' ? 0 : f, yy);
        }
        Text("PL. " + Roman(no), top - 4, 0.8f, 0.7f);
        string name = string.Join(" ", (people ?? "gens ignota").ToUpperInvariant().ToCharArray()).Replace("   ", "  ");
        Text(name, bot + 4, 0.85f, 0.75f);
    }

    /// <summary>
    /// The plate's measures, as an anthropometric plate takes them: white marks on the ground, never on the
    /// figure. A ruler down the left side, ticked every four rows and marked every sixteen; a bracket beside the head
    /// from the crown to the chin, dotted leaders run to it; callipers closing on the face at the eyes and on the
    /// shoulders at their breadth, each with its figure in centimetres beside it (a plate's scale, 0.82 a cell: the numbers
    /// are made up, but they agree with the marks). Read off the figure as it was cut, so each people's proportions are
    /// what is measured.
    /// </summary>
    static void PlateMeasures(char[] ch, float[] fg, float[] bg, float[] Yc, float[] Pc, string[] part, int eyeRow, int chinRow)
    {
        const int top = 6, bot = 72, left = 5, right = 74, mid = N / 2;
        const float ink = 1f, faint = 0.78f;
        static bool Fig(string p) => p is "skin" or "eye" or "hair" or "beard" or "teeth" or "cloth" or "metal" or "prop" or "fur" or "glow";
        bool IsFig(int x, int y) => x >= 0 && x < N && y >= 0 && y < N && Fig(part[y * N + x]);
        bool Inside(int x, int y) => x > left && x < right && y > top && y < bot;
        void Put(int x, int y, char c, float f)
        {
            if (!Inside(x, y) || IsFig(x, y)) return;
            int i = y * N + x; ch[i] = c; fg[i] = f; bg[i] = 0.07f; Yc[i] = 0; Pc[i] = 0;      // a faint ground lifts it off the engraving
        }
        // the figure's run through the middle column on a row: its two edges, or none
        // a figure written beside a mark, whole or not at all: a number half hidden by the figure reads as noise
        bool Label(int x, int y, string t)
        {
            for (int k = 0; k < t.Length; k++) if (!Inside(x + k, y) || IsFig(x + k, y) || IsFig(x + k, y - 1) || IsFig(x + k, y + 1)) return false;
            for (int k = 0; k < t.Length; k++) Put(x + k, y, t[k], faint);
            return true;
        }
        // the plate's own scale, so the numbers agree with the marks they stand by: a cell is 0.82 of a centimetre
        static string Cm(int cells) => (cells * 0.82f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        (int l, int r)? Run(int y)
        {
            if (!IsFig(mid, y)) return null;
            int l = mid, r = mid;
            while (IsFig(l - 1, y)) l--;
            while (IsFig(r + 1, y)) r++;
            return (l, r);
        }
        int crown = -1;
        for (int y = top + 1; y < bot && crown < 0; y++) for (int x = mid - 8; x <= mid + 8; x++) if (IsFig(x, y)) { crown = y; break; }
        if (crown < 0) return;
        if (eyeRow < 0) eyeRow = crown + 12;
        if (chinRow <= eyeRow) chinRow = eyeRow + Math.Max(6, (eyeRow - crown) * 9 / 10);

        // the ruler: a rule down the left of the window, a tick every four rows, a longer one every sixteen
        int rx = left + 2;
        for (int y = top + 2; y <= bot - 2; y++)
        {
            int k = y - (top + 2);
            Put(rx, y, k % 4 == 0 ? '┣' : '┃', faint);
            if (k % 16 == 0) { Put(rx + 1, y, '━', faint); Label(rx + 3, y, ((int)MathF.Round(k * 0.82f)).ToString()); }
        }

        // the head's height: a bracket beside it, crown to chin, and a dotted leader to each end
        int far = mid;
        for (int y = crown; y <= chinRow; y++) if (Run(y) is var (_, r0)) far = Math.Max(far, r0);
        int bx = Math.Min(far + 4, right - 3);
        for (int y = crown; y <= chinRow; y++) Put(bx, y, y == crown ? '┓' : y == chinRow ? '┛' : '┃', ink);
        string hh = Cm(chinRow - crown);
        int hy = (crown + chinRow) / 2;
        if (Math.Abs(hy - eyeRow) < 4) hy = Math.Min(chinRow - 2, eyeRow + 5);      // clear of the callipers' row
        _ = Label(bx + 2, hy, hh) || Label(bx - 1 - hh.Length, hy, hh)
            || Label(bx - hh.Length + 1, chinRow + 2, hh) || Label(bx - hh.Length + 1, crown - 2, hh);
        foreach (int y in new[] { crown, chinRow })
        {
            int from = Run(y) is var (_, r1) ? r1 + 2 : mid + 2;
            for (int x = from; x < bx; x++) Put(x, y, (x - from) % 2 == 0 ? '•' : ' ', faint);
        }

        // callipers: two jaws closing on the figure from either side, a cell short of it
        void Calliper(int y)
        {
            if (Run(y) is not var (l, r)) return;
            Put(l - 2, y, '┫', ink); for (int x = l - 6; x <= l - 3; x++) Put(x, y, '━', ink);
            Put(r + 2, y, '┣', ink); for (int x = r + 3; x <= r + 6; x++) Put(x, y, '━', ink);
            string w = Cm(r - l + 1);      // over the left jaw, else under it
            if (!Label(l - 6, y - 2, w)) Label(l - 6, y + 2, w);
        }
        Calliper(eyeRow);
        // the shoulders: the row below the chin where the figure is first near its full breadth
        int widest = 0, wRow = -1;
        for (int y = chinRow + 2; y < bot - 2; y++) if (Run(y) is var (l2, r2) && r2 - l2 > widest) { widest = r2 - l2; wRow = y; }
        for (int y = chinRow + 2; y < bot - 2 && wRow > 0; y++)
            if (Run(y) is var (l3, r3) && r3 - l3 >= widest * 0.92f) { Calliper(y); break; }
    }

    static string Roman(int n)
    {
        var (v, r) = (new[] { 1000, 900, 500, 400, 100, 90, 50, 40, 10, 9, 5, 4, 1 }, new[] { "M", "CM", "D", "CD", "C", "XC", "L", "XL", "X", "IX", "V", "IV", "I" });
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < v.Length; i++) while (n >= v[i]) { sb.Append(r[i]); n -= v[i]; }
        return sb.ToString();
    }

    public static Art Make(Bust s, Render r, Glyphs G, Rng film, ParallelOptions po, Func<float[], int, int, float[]> resize, Timings tm = null, ReadOpt ro = null)
    {
        ro ??= ReadOpt.Soft;
        tm ??= new Timings();
        var sw = Stopwatch.StartNew();
        int px = r.Px, n = px * px;
        var seg = SegMap.Build(s, r, out var F);
        tm.Add("segmentation", sw.Elapsed.TotalMilliseconds); sw.Restart();
        float k640 = px / 640f;
        bool goldEyes = s.EyeHue != "violet";

        var L = Film.Expose(r);
        var Y = new float[n]; var P = new float[n];
        for (int i = 0; i < n; i++) (Y[i], P[i]) = Hue((Seg)seg[i], s, goldEyes);
        {
            // the skin's own hue in its shadow (the game's second skin tone): a white skin shades violet, a bronze one stays gold
            var (sy, sp) = SkinShade(s); var (ly, lp) = SkinLit(s);
            for (int i = 0; i < n; i++)
                if (seg[i] is (byte)Seg.Face or (byte)Seg.Neck or (byte)Seg.Hand)
                {
                    float t = 1 - Math.Clamp((L[i] - 0.06f) / 0.3f, 0, 1); t = t * t * (3 - 2 * t);
                    Y[i] = ly + (sy - ly) * t; P[i] = lp + (sp - lp) * t;
                }
        }
        int K(float v) => Math.Max(1, (int)MathF.Round(v * k640));
        float[] focal = null;
        if (ro.Dodge || ro.Calm)
        {
            focal = new float[n];
            for (int i = 0; i < n; i++) focal[i] = Family((Seg)seg[i]) == 1 && seg[i] != (byte)Seg.Hand ? 1 : 0;
            focal = Film.Box(focal, px, px, K(6));
        }
        if (ro.Dodge)
        {
            // the face and the hands brought up to a working light; what is worn, a little
            var face = new List<float>(); var worn = new List<float>(); var hand = new List<float>();
            for (int i = 0; i < n; i++)
            {
                var k = (Seg)seg[i];
                if (k is Seg.Face or Seg.Lips) face.Add(L[i]); else if (k == Seg.Hand) hand.Add(L[i]);
                else if (k is Seg.Metal or Seg.Prop or Seg.Fur) worn.Add(L[i]);
            }
            float skinK = SkinGain(s);     // each skin brought up to its own light: a dark skin stays dark, a pale one pale
            float gf = Math.Clamp((ro.Mild ? 0.44f : 0.52f) * skinK / MathF.Max(Quantile(face, 0.75f), 0.02f), MathF.Min(1, skinK), 2.6f);
            float gh = Math.Clamp(0.45f / MathF.Max(Quantile(hand, 0.75f), 0.02f), 1, 2.0f);
            float gw = Math.Clamp(0.45f / MathF.Max(Quantile(worn, 0.75f), 0.02f), 1, 1.8f);
            var mh = new float[n]; var mw = new float[n];
            for (int i = 0; i < n; i++) { mh[i] = seg[i] == (byte)Seg.Hand ? 1 : 0; mw[i] = seg[i] is (byte)Seg.Metal or (byte)Seg.Prop or (byte)Seg.Fur ? 1 : 0; }
            mh = Film.Box(mh, px, px, K(4)); mw = Film.Box(mw, px, px, K(3));
            for (int i = 0; i < n; i++)
            {
                L[i] *= 1 + (gf - 1) * focal[i] + (gh - 1) * mh[i] * (1 - focal[i]) + (gw - 1) * mw[i] * (1 - focal[i]);
            }
        }
        if (ro.Recede || ro.Rim)
        {
            var fig = new float[n];
            for (int i = 0; i < n; i++) fig[i] = r.Fig[i] != 0 ? 1 : 0;
            if (ro.Recede)
            {
                // the ground falls away round the silhouette: a dark margin the figure stands out from
                var near = Film.Box(fig, px, px, K(9));
                for (int i = 0; i < n; i++) if (fig[i] == 0) L[i] *= 1 - 0.8f * Math.Clamp(near[i] * 2.2f, 0, 1);
            }
            if (ro.Rim)
            {
                // a thin light inside the silhouette, in the part's own hue
                var inner = Film.Box(fig, px, px, K(2));
                for (int i = 0; i < n; i++) if (fig[i] != 0) L[i] += 0.2f * Math.Clamp((1 - inner[i]) * 2.5f, 0, 1);
            }
        }
        if (ro.Lead)
        {
            // dark leading between parts of different matter, as in a window's glass
            var lead = new float[n]; int w = K(1.6f);
            Parallel.For(0, px, po, y =>
            {
                for (int x = 0; x < px; x++)
                {
                    int i = y * px + x, f = Family((Seg)seg[i]);
                    if (f == 0) continue;
                    bool edge = false;
                    for (int dy = -w; dy <= w && !edge; dy++)
                        for (int dx = -w; dx <= w; dx++)
                        {
                            int yy = y + dy, xx = x + dx;
                            if (yy < 0 || yy >= px || xx < 0 || xx >= px) continue;
                            int f2 = Family((Seg)seg[yy * px + xx]);
                            if (f2 != 0 && f2 != f) { edge = true; break; }
                        }
                    if (edge) lead[i] = 1;
                }
            });
            for (int i = 0; i < n; i++) if (lead[i] > 0) L[i] *= 0.25f;
        }
        if (s.BareBody && F.TryGetValue("chin", out var co) && co is Dictionary<string, float> cd)
        {
            // a bare body is shaded under the face, as the game's chest is: darker toward the foot and the sides, so
            // the face stays the brightest thing on the plate
            float cy0 = cd["y"], cx0 = px * 0.5f;
            for (int i = 0; i < n; i++)
            {
                if (seg[i] != (byte)Seg.Neck) continue;
                int y = i / px, x = i % px;
                float down = Math.Clamp((y - cy0) / (0.45f * px), 0, 1), side = Math.Clamp(MathF.Abs(x - cx0) / (0.36f * px), 0, 1);
                L[i] *= (1 - 0.62f * down * (2 - down)) * (1 - 0.45f * side * side) * 0.82f;
            }
        }
        {
            // the hair's colour carried by its light too; a woman's hair and lips a little brighter, as a jewel is
            float hg = HairGain(s) * (s.Male ? 1 : 1.18f);
            for (int i = 0; i < n; i++)
            {
                if (seg[i] is (byte)Seg.Hair or (byte)Seg.Brow or (byte)Seg.Beard) L[i] *= hg;
                else if (seg[i] == (byte)Seg.Lips && !s.Male) L[i] = L[i] * 1.25f + 0.05f;
            }
        }
        if (ro.Lift)
        {
            // the figure's shadows opened a little, the robe most: the toe crushed it to a black shape
            var cloth = new List<float>();
            for (int i = 0; i < n; i++) if (seg[i] == (byte)Seg.Cloth) cloth.Add(L[i]);
            float gc = Math.Clamp((ro.Mild ? 0.3f : 0.34f) / MathF.Max(Quantile(cloth, 0.8f), 0.02f), 1, ro.Mild ? 1.8f : 2.2f);
            for (int i = 0; i < n; i++)
            {
                if (r.Fig[i] == 0) continue;
                float v = seg[i] == (byte)Seg.Cloth ? L[i] * gc : L[i];
                L[i] = ro.Mild ? MathF.Pow(Math.Clamp(v, 0, 1.5f), 0.9f) + 0.03f : MathF.Pow(Math.Clamp(v, 0, 1.5f), 0.8f) + 0.06f;
            }
        }
        if (ro.Quiet)
        {
            // what stands behind is kept behind: the ground, its nimbus, its pattern, its stars
            for (int i = 0; i < n; i++) if (r.Fig[i] == 0) L[i] *= 0.62f;
        }
        // the eyes emptied, a little beyond their lids
        var eye = new float[n];
        for (int i = 0; i < n; i++) eye[i] = seg[i] is (byte)Seg.Sclera or (byte)Seg.Iris or (byte)Seg.Pupil ? 1 : 0;
        eye = Film.Box(eye, px, px, Math.Max(1, (int)MathF.Round(5 * k640)));
        for (int i = 0; i < n; i++) if (eye[i] > 0.03f) L[i] = 0;
        // light round each pupil, before the film, so the film blooms it
        var pupils = new List<(float x, float y)>();
        foreach (var key in new[] { "pupil_right", "pupil_left" })
            if (F.TryGetValue(key, out var o) && o is Dictionary<string, float> d) pupils.Add((d["x"], d["y"]));
        float gr = 6 * k640;
        foreach (var (x0, y0) in pupils)
            for (int y = Math.Max(0, (int)(y0 - 4 * gr)); y < Math.Min(px, (int)(y0 + 4 * gr) + 1); y++)
                for (int x = Math.Max(0, (int)(x0 - 4 * gr)); x < Math.Min(px, (int)(x0 + 4 * gr) + 1); x++)
                    L[y * px + x] += 1.6f * MathF.Exp(-((x - x0) * (x - x0) + (y - y0) * (y - y0)) / (2 * gr * gr));
        // a flame lights the air round it
        {
            double gx = 0, gy = 0; int gn = 0;
            for (int i = 0; i < n; i++) if (seg[i] == (byte)Seg.Glow) { gx += i % px; gy += i / px; gn++; }
            if (gn > 0)
            {
                float fx = (float)(gx / gn), fy = (float)(gy / gn), fr = 18 * k640;
                for (int y = Math.Max(0, (int)(fy - 3 * fr)); y < Math.Min(px, (int)(fy + 3 * fr) + 1); y++)
                    for (int x = Math.Max(0, (int)(fx - 3 * fr)); x < Math.Min(px, (int)(fx + 3 * fr) + 1); x++)
                    {
                        float a = MathF.Exp(-((x - fx) * (x - fx) + (y - fy) * (y - fy)) / (2 * fr * fr));
                        int i = y * px + x;
                        L[i] += 0.35f * a; Y[i] = MathF.Max(Y[i], 0.9f * a); P[i] *= 1 - a;
                    }
            }
        }
        float[] calm = ro.Calm ? focal : null;
        if (px != OUT) { L = resize(L, px, OUT); Y = resize(Y, px, OUT); P = resize(P, px, OUT); if (calm != null) calm = resize(calm, px, OUT); }
        tm.Add("layers", sw.Elapsed.TotalMilliseconds); sw.Restart();

        Film.Push3(L, Y, P, OUT, OUT, film, calm: calm);
        tm.Add("film", sw.Elapsed.TotalMilliseconds); sw.Restart();

        // ---- the edges: the ordinary fit
        var (g, fg, bg) = Cut.Fit(L, OUT, G, po: po);
        var ch = new char[N * N];
        for (int i = 0; i < ch.Length; i++) ch[i] = G.Chars[g[i]];
        // ---- each cell's part: the most common in it
        var part = new string[N * N]; var lipsF = new float[N * N];
        Parallel.For(0, N, po, cy =>
        {
            var count = new int[32];
            for (int cx = 0; cx < N; cx++)
            {
                Array.Clear(count);
                for (int y = 0; y < C; y++)
                    for (int x = 0; x < C; x++)
                    {
                        int sy = (int)((cy * C + y + 0.5f) * k640), sx = (int)((cx * C + x + 0.5f) * k640);
                        count[seg[Math.Min(sy, px - 1) * px + Math.Min(sx, px - 1)]]++;
                    }
                int best = 0; for (int j = 1; j < count.Length; j++) if (count[j] > count[best]) best = j;
                part[cy * N + cx] = Part((Seg)best);
                lipsF[cy * N + cx] = count[(int)Seg.Lips] / (float)(C * C);
            }
        });
        // ---- the hair's flow: the structure tensor of the light
        var Lb = Film.Box(L, OUT, OUT, 1);
        var gxx = new float[OUT * OUT]; var gyy = new float[OUT * OUT]; var gxy = new float[OUT * OUT];
        Parallel.For(0, OUT, po, y =>
        {
            for (int x = 0; x < OUT; x++)
            {
                int i = y * OUT + x;
                float gx = x == 0 ? Lb[i + 1] - Lb[i] : x == OUT - 1 ? Lb[i] - Lb[i - 1] : (Lb[i + 1] - Lb[i - 1]) / 2;
                float gy = y == 0 ? Lb[i + OUT] - Lb[i] : y == OUT - 1 ? Lb[i] - Lb[i - OUT] : (Lb[i + OUT] - Lb[i - OUT]) / 2;
                gxx[i] = gx * gx; gyy[i] = gy * gy; gxy[i] = gx * gy;
            }
        });
        var Jxx = Cut.CellMean(Film.Box(gxx, OUT, OUT, 4), OUT); var Jyy = Cut.CellMean(Film.Box(gyy, OUT, OUT, 4), OUT); var Jxy = Cut.CellMean(Film.Box(gxy, OUT, OUT, 4), OUT);
        var mean = Cut.CellMean(L, OUT);
        // ---- inside a part: its texture, its light carried by the colour
        for (int i = 0; i < N * N; i++)
        {
            string p = part[i];
            if (p is null or "eye" or "teeth") continue;
            int cy = i / N, cx = i % N; bool inner = true;
            for (int dy = -1; dy <= 1 && inner; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int yy = (cy + dy + N) % N, xx = (cx + dx + N) % N;      // wrapped, as the prototype's roll
                    if (part[yy * N + xx] != p) { inner = false; break; }
                }
            if (!inner) continue;
            float m = mean[i]; char c;
            if (Ramp.TryGetValue(p, out var rp) && rp == " " && m > 0.18f) continue;     // a star on the dark keeps its glyph
            if (p == "hair")
            {
                if (m < 0.06f) { ch[i] = ' '; fg[i] = bg[i] = 0; continue; }
                float phi = 0.5f * MathF.Atan2(2 * Jxy[i], Jxx[i] - Jyy[i]);
                float coh = MathF.Sqrt((Jxx[i] - Jyy[i]) * (Jxx[i] - Jyy[i]) + 4 * Jxy[i] * Jxy[i]) / (Jxx[i] + Jyy[i] + 1e-9f);
                float th = ((phi * 180 / MathF.PI + 90) % 180 + 180) % 180;      // the strand's angle on the picture, 0 = level
                bool level = th < 22 || th >= 158, fall = th >= 68 && th < 112;
                switch (s.HairShape)
                {
                    case "curly":       // knots and spirals, denser where the light is
                    {
                        string k = (cx + 2 * cy) % 3 == 0 ? "°cɔ@&" : "·oeɞ%";
                        c = k[Math.Min(k.Length - 1, (int)(MathF.Sqrt(Math.Clamp(m, 0, 1)) * k.Length))];
                        break;
                    }
                    case "wavy":        // a fall that sways: brackets alternating down a lock, a tilde across it
                        c = level ? '~' : fall ? ((cy + (cx % 4 < 2 ? 0 : 1)) % 2 == 0 ? '(' : ')') : th < 68 ? ((cy % 2 == 0) ? '/' : ')') : ((cy % 2 == 0) ? '\\' : '(');
                        if (coh < 0.25f) c = m > 0.3f ? '≈' : '~';
                        break;
                    default:            // straight: the strand's own direction
                        c = level ? '-' : th < 68 ? '/' : fall ? '|' : '\\';
                        if (coh < 0.25f) c = m > 0.3f ? ':' : '\'';
                        break;
                }
            }
            else if (p == "skin")
            {
                // the skin's grain tells the years: a young skin smooth and even, an old one creased along its folds
                float yrs = s.Age;
                float bay = new[,] { { 0, 2 }, { 3, 1 } }[cy % 2, cx % 2] / 4f + 0.125f;
                if (yrs < 0.3f)
                {
                    const string ramp = " ·.::==≡";
                    c = ramp[Math.Min(ramp.Length - 1, (int)(MathF.Sqrt(Math.Clamp(m, 0, 1)) * (ramp.Length - 1) + 0.5f))];
                }
                else
                {
                    string ramp = yrs > 0.62f ? " .,:;~=≈" : Ramp[p];
                    c = ramp[Math.Min(ramp.Length - 1, (int)(MathF.Sqrt(Math.Clamp(m, 0, 1)) * (ramp.Length - 1) + bay))];
                    if (yrs > 0.62f)
                    {
                        float coh = MathF.Sqrt((Jxx[i] - Jyy[i]) * (Jxx[i] - Jyy[i]) + 4 * Jxy[i] * Jxy[i]) / (Jxx[i] + Jyy[i] + 1e-9f);
                        float phi = 0.5f * MathF.Atan2(2 * Jxy[i], Jxx[i] - Jyy[i]);
                        float th = ((phi * 180 / MathF.PI + 90) % 180 + 180) % 180;
                        uint hsh = (uint)(i * 2654435761u + (uint)s.Seed * 40503u); float rnd = (hsh >> 8) / 16777216f;
                        float crease = (yrs - 0.62f) / 0.38f;
                        if (coh > 0.5f - 0.15f * crease && m > 0.08f && rnd < 0.35f + 0.4f * crease)
                            c = th < 25 || th >= 155 ? (m > 0.3f ? '~' : '-') : th < 70 ? '/' : th < 110 ? '(' : '\\';
                        else if (rnd > 0.93f && m > 0.12f) c = '°';      // a mark of the years
                    }
                }
            }
            else
            {
                string ramp = p == "beard" ? s.HairShape switch { "curly" => " ,°co@&%", "straight" => " ,;!|lI#", _ => Ramp[p] } : Ramp[p];
                float bay = new[,] { { 0, 2 }, { 3, 1 } }[cy % 2, cx % 2] / 4f + 0.125f;
                int q = Math.Min(ramp.Length - 1, (int)(MathF.Sqrt(Math.Clamp(m, 0, 1)) * (ramp.Length - 1) + bay));
                c = ramp[q];
            }
            ch[i] = c;
            if (c == ' ') { fg[i] = bg[i] = 0.08f * m; continue; }
            fg[i] = MathF.Min(1, 0.25f + m / MathF.Max(G.InkOf.GetValueOrDefault(c, 0.2f), 0.08f) * 0.35f); bg[i] = 0.06f * m;
            if (p == "hair" && !s.Male) { fg[i] = MathF.Min(1, fg[i] * 1.12f + 0.06f); bg[i] += 0.05f * m; }
        }
        if (ro.Bed || ro.Sil)
        {
            // which cells are the figure's: a part that is not the ground's
            static bool FigPart(string p) => p is "skin" or "eye" or "hair" or "beard" or "teeth" or "cloth" or "metal" or "prop" or "fur" or "glow";
            var figc = new bool[N * N];
            for (int i = 0; i < N * N; i++) figc[i] = FigPart(part[i]);
            for (int i = 0; i < N * N; i++)
            {
                if (!figc[i] || part[i] == "eye") continue;
                if (ro.Bed)
                {
                    // a ground of the cell's own light under its character, as a cell of the game's face has
                    float m = mean[i];
                    bg[i] = MathF.Max(bg[i], (ro.Mild ? 0.22f : 0.34f) * MathF.Pow(Math.Clamp(m, 0, 1), ro.Mild ? 1.1f : 0.85f));
                    fg[i] = MathF.Max(fg[i], bg[i] + (ro.Mild ? 0.22f : 0.12f));
                }
                if (ro.Sil)
                {
                    int cy = i / N, cx = i % N; int out_ = 0;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int yy = cy + dy, xx = cx + dx;
                            if (yy < 0 || yy >= N || xx < 0 || xx >= N || !figc[yy * N + xx]) out_++;
                        }
                    if (out_ >= 2) { fg[i] = MathF.Max(fg[i], 0.5f) + 0.12f; if (ch[i] == ' ') ch[i] = '·'; }
                }
            }
        }
        for (int i = 0; i < fg.Length; i++) { fg[i] = Math.Clamp(fg[i], 0, 1) * 0.86f; bg[i] = Math.Clamp(bg[i], 0, 1) * 0.86f; }
        var Yc = Cut.CellMean(Y, OUT); var Pc = Cut.CellMean(P, OUT);
        if (!s.Male)
            for (int i = 0; i < N * N; i++)
                if (lipsF[i] > 0.3f)
                {
                    // a woman's mouth stands out as a jewel does: a coloured cell with its own ground
                    if (ch[i] == ' ') ch[i] = '·';
                    fg[i] = MathF.Max(fg[i], 0.62f); bg[i] = MathF.Max(bg[i], 0.1f); Yc[i] = 0; Pc[i] = 0.8f;
                }
        // ---- each emptied eye drawn by its shape, the iris a pin in the eye's colour
        foreach (var (x0, y0) in pupils)
        {
            // the eye's corners: the extent of its pixels on the pupil's side of the face
            int lo = int.MaxValue, hi = int.MinValue, cnt = 0, wx = (int)(60 * k640), wy = (int)(16 * k640);
            for (int y = Math.Max(0, (int)y0 - wy); y <= Math.Min(px - 1, (int)y0 + wy); y++)
                for (int x = Math.Max(0, (int)x0 - wx); x <= Math.Min(px - 1, (int)x0 + wx); x++)
                    if (seg[y * px + x] is (byte)Seg.Sclera or (byte)Seg.Iris or (byte)Seg.Pupil && pupils.All(q => MathF.Abs(x - x0) <= MathF.Abs(x - q.x)))
                    {
                        // keep to this eye: the run of eye pixels through the pupil's row
                        lo = Math.Min(lo, x); hi = Math.Max(hi, x); cnt++;
                    }
            int pcx = (int)(x0 / k640) / C, pcy = (int)(y0 / k640) / C, pi = pcy * N + pcx;
            if (cnt > 0)
            {
                int c0 = Math.Clamp((int)(lo / k640) / C, pcx - 3, pcx), c1 = Math.Clamp((int)(hi / k640) / C, pcx, pcx + 3);
                bool imgLeft = pupils.Count < 2 || x0 <= pupils.Min(q => q.x);
                char a = ' ', z = ' ';
                switch (s.EyeShape)
                {
                    case "round": a = '('; z = ')'; break;
                    case "slanted": a = imgLeft ? '‾' : '_'; z = imgLeft ? '_' : '‾'; break;      // the outer corner raised
                    default: a = '<'; z = '>'; break;                                              // almond: pointed corners
                }
                void Put(int cxx, char g)
                {
                    if (cxx == pcx || cxx < 0 || cxx >= N) return;
                    int j = pcy * N + cxx; ch[j] = g; fg[j] = 0.56f; bg[j] = 0; Yc[j] = 0; Pc[j] = 0.08f;
                }
                if (c0 < pcx) Put(c0, a); else Put(pcx - 1, a);
                if (c1 > pcx) Put(c1, z); else Put(pcx + 1, z);
                for (int cxx = Math.Min(c0, pcx - 1) + 1; cxx < Math.Max(c1, pcx + 1); cxx++) if (cxx != pcx) { int j = pcy * N + cxx; ch[j] = ' '; fg[j] = bg[j] = 0; }
            }
            // the iris: a full disc in the eye's colour, on a ground of the same colour, so it reads as a hue at a glance
            ch[pi] = '●';
            switch (s.EyeC)
            {
                case "black": fg[pi] = 0.3f; bg[pi] = 0; Yc[pi] = 0; Pc[pi] = 0.15f; break;
                case "mauve": fg[pi] = 0.95f; bg[pi] = 0.34f; Yc[pi] = 0; Pc[pi] = 0.45f; break;
                case "purple": fg[pi] = 0.9f; bg[pi] = 0.3f; Yc[pi] = 0; Pc[pi] = 1f; break;
                case "golden": fg[pi] = 0.88f; bg[pi] = 0.3f; Yc[pi] = 1f; Pc[pi] = 0; break;
                default: fg[pi] = 1f; bg[pi] = 0.4f; Yc[pi] = 0.55f; Pc[pi] = 0; break;      // yellow: lighter, paler
            }
        }
        if (s.Given.Plate > 0)
        {
            PlateFrame(ch, fg, bg, Yc, Pc, part, s.Given.Plate, s.Given.People);
            int Row(string key) => F.TryGetValue(key, out var o) && o is Dictionary<string, float> d ? (int)(d["y"] / k640) / C : -1;
            int eyes = pupils.Count > 0 ? (int)(pupils.Average(q => q.y) / k640) / C : -1;
            PlateMeasures(ch, fg, bg, Yc, Pc, part, eyes, Row("chin"));
        }
        tm.Add("cut", sw.Elapsed.TotalMilliseconds);
        string male = s.Male ? "M" : "F", age = s.Age > 0.66f ? "old" : s.Age > 0.33f ? "adult" : "young";
        return Cut.ToArt($"s{s.Seed} [{ro.Name}] {male} {age} {s.Garb} {s.Hair} hair{(s.Beard ? " beard" : "")} | {s.Pose} | {s.Emotion} | {s.Light} {s.Ground} {s.Collar} {s.Build} {s.Nose} | {s.SkinC} skin, {s.EyeC} {s.EyeShape} eyes, {s.HairC} {s.HairShape} hair{(s.Grey > 0.05f ? $" grey{s.Grey:F1}" : "")}, {s.ClothHue} robe{(s.Jewel != Trinket.None ? " " + s.Jewel : "")}", ch, fg, bg, Yc, Pc);
    }
}
