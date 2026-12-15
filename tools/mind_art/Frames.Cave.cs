#nullable disable
using Cathedral.Game.AreaArt;

namespace MindArtTool;

public static partial class Frames
{
    // ── Cave: the mind painted on the rock by torchlight ──
    //
    // The wall is a height field lit by a torch off one side, so its bumps catch the light and its
    // hollows keep the dark. The motif is laid on it as pigment (ochre for gold, haematite for purple,
    // white clay for grey), flaking where the rock has shed it; the field is not painted at all but
    // read for its pattern, which becomes finger dots, flutings drawn in the soft rock, or a blown cloud.
    // The mind's id picks, in this order: the wall, the marks, the hands, the torch's side, a tally.

    static string Cave(V v, Mind m, int look)
    {
        int w = v.W, h = v.H, pw = v.C.PW, ph = v.C.PH;
        var k = v.C.Sub("cave-look");
        int pick = k.I(0, 4);
        var wall = look >= 0 ? (CaveWall)(look % 4) : m.Wall ?? (CaveWall)pick;
        int marks = k.I(0, 3);                   // 0 finger dots, 1 flutings, 2 a blown cloud
        int hands = k.I(0, 4);
        float torch = k.F() < 0.5f ? -1 : 1;
        bool tally = k.F() < 0.5f;

        float cx = w / 2f;
        float tx = cx + torch * w * 0.6f, ty = h * 0.68f, tz = 16;
        float Ceil(float x) => h * 0.17f + 6 * v.N.Fbm(x * 0.06f, 1.5f, 2);
        float Floor(float x) => h * 0.88f + 2.5f * v.N.Fbm(x * 0.09f, 8.5f, 2);
        // Curtains of flowstone hanging at the sides, each with its own ragged foot.
        var cr = v.C.Sub("cave-curtains");
        var curtains = new List<(float x, float hw, float foot)>();
        if (wall == CaveWall.Flowstone)
            foreach (float s in new[] { -1f, 1f })
            {
                curtains.Add((cx + s * w * cr.R(0.36f, 0.42f), cr.R(5, 7.5f), h * cr.R(0.62f, 0.95f)));
                if (cr.F() < 0.5f) curtains.Add((cx + s * w * cr.R(0.22f, 0.27f), cr.R(2.2f, 3.5f), h * cr.R(0.25f, 0.45f)));
            }
        float Drape(float x, float y)
        {
            float best = 0;
            foreach (var (ccx, hw, foot) in curtains)
            {
                float t = (x - ccx) / hw, end = foot + 2.5f * MathF.Sin(x * 1.7f);
                if (MathF.Abs(t) >= 1 || y > end) continue;
                float fold = 0.55f + 0.45f * MathF.Sin((x - ccx) * 1.9f);
                best = MathF.Max(best, (1 - t * t) * fold * MathF.Min(1, (end - y) / 3));
            }
            return best;
        }
        float rx = w * 0.38f, ry = h * 0.43f;
        float Bowl(float x, float y) => MathF.Max(0, 1 - V.Len((x - cx) / rx, (y - h * 0.5f) / ry));

        float Height(float x, float y)
        {
            float hgt = 1.4f * v.N.Fbm(x * 0.05f, y * 0.07f, 4) + 0.3f * v.N.Fbm(x * 0.22f + 9, y * 0.22f, 2);
            if (wall == CaveWall.Flowstone) hgt += 1.7f * Drape(x, y);
            if (wall == CaveWall.Recess) { float b = Bowl(x, y); hgt -= 5f * MathF.Sqrt(b); }
            return hgt;
        }

        // ── The rock, lit ──
        var light = new float[pw * ph];
        var grain = new float[pw * ph];
        for (int py = 0; py < ph; py++)
            for (int px = 0; px < pw; px++)
            {
                float x = (px + 0.5f) / Canvas.S, y = (py + 0.5f) / Canvas.S;
                const float e = 0.45f;
                float gx = (Height(x + e, y) - Height(x - e, y)) / (2 * e), gy = (Height(x, y + e) - Height(x, y - e)) / (2 * e);
                float nx = -gx * 9, ny = -gy * 9, nz = 1, nl = MathF.Sqrt(nx * nx + ny * ny + nz * nz);
                float lx = tx - x, ly = ty - y, lz = tz, ll = MathF.Sqrt(lx * lx + ly * ly + lz * lz);
                float lam = MathF.Max(0, (nx * lx + ny * ly + nz * lz) / (nl * ll));
                float fall = MathF.Exp(-ll / 95f);
                int i = py * pw + px;
                light[i] = (0.3f + 0.7f * lam) * fall;
                grain[i] = v.N.Fbm(x * 0.6f, y * 0.6f, 2);
            }
        // Normalise: the brightest of the wall is the torch's full light.
        var sorted = (float[])light.Clone();
        Array.Sort(sorted);
        float top = MathF.Max(1e-3f, sorted[(int)(sorted.Length * 0.97f)]);
        for (int i = 0; i < light.Length; i++) light[i] = MathF.Min(1, light[i] / top);

        var rock = new float[pw * ph];
        for (int py = 0; py < ph; py++)
            for (int px = 0; px < pw; px++)
            {
                float x = (px + 0.5f) / Canvas.S, y = (py + 0.5f) / Canvas.S;
                int i = py * pw + px;
                float crack = v.N.Ridged(x * 0.08f + 3, y * 0.11f, 3);
                float l = 0.07f + 0.58f * light[i] * (0.7f + 0.3f * grain[i]);
                if (crack > 0.9f) l *= 0.3f;
                if (wall == CaveWall.Recess)
                {
                    // Round the hollow the rock is darker; its lip catches the torch on the side facing it.
                    float b = Bowl(x, y);
                    if (b <= 0) l *= 0.5f;
                    else if (b < 0.07f) l += 0.3f * light[i] * MathF.Max(0, (x - cx) * torch / rx + 0.3f);
                }
                if (wall == CaveWall.Flowstone && Drape(x, y) > 0.05f) l = 0.12f + 0.55f * light[i] * (0.6f + 0.4f * Drape(x, y)) * (0.6f + 0.4f * MathF.Sin(x * 1.9f));
                rock[i] = l;
            }

        // ── The field: read, then painted over by the rock ──
        v.Cx = cx;
        v.Cy = wall == CaveWall.Overhang ? h * 0.52f : h * 0.48f;
        v.S = wall == CaveWall.Panel ? h * 0.31f : h * 0.28f;
        m.Field(v);
        var field = new float[pw * ph];
        float fmax = 1e-3f;
        for (int i = 0; i < field.Length; i++) { field[i] = v.C.Px[i].L; fmax = MathF.Max(fmax, field[i]); }
        for (int i = 0; i < field.Length; i++) field[i] /= fmax;

        // The rock is a sparse speckle, so the paint on it, dense and flat, is the first thing seen.
        byte stone = v.Mat("cave-rock", new[] { " ", ".", "·", ":", "∙", ";" }, Edge.None, 0, bg: 0.45f);
        byte paint = v.Mat("paint", new[] { " ", ":", "▒", "▓", "█" }, Edge.None, 4, bg: 0.95f);
        byte drape = v.Mat("flowstone", new[] { " ", ".", ":", "¦", "|", "‖" }, Edge.Contour, 1, bg: 0.7f);
        for (int i = 0; i < rock.Length; i++)
        {
            ref var p = ref v.C.Px[i];
            bool dr = wall == CaveWall.Flowstone && Drape((i % pw + 0.5f) / Canvas.S, (i / pw + 0.5f) / Canvas.S) > 0.05f;
            p.M = dr ? drape : stone; p.L = rock[i]; p.Y = (dr ? 0.1f : 0.3f) * light[i]; p.P = 0;
        }

        // The pigments: the motif's from its main hue, the marks' and hands' from the other.
        Hue pigA = v.Main, pigB = v.Accent == v.Main ? v.Main : v.Accent;
        if (pigB == Hue.Grey && pigA != Hue.Grey) pigB = Hue.Grey;
        void Pigment(ref Px p, int i, Hue hue, float amount)
        {
            float l = (hue == Hue.Purple ? 0.36f : 0.28f) + 0.66f * light[i] * (0.85f + 0.15f * grain[i]);
            var (yy, pp) = v.T(hue, hue == Hue.Purple ? 0.75f : 0.9f);
            p.L = p.L + (l * amount - p.L) * MathF.Min(1, amount * 1.4f);
            p.Y = yy; p.P = pp;
        }

        string markName;
        switch (marks)
        {
            case 1:
            {
                markName = "flutings";
                // Grooves where the field crosses two of its levels: finger-drawn lines in the soft rock.
                byte groove = v.Mat("fluting", new[] { " ", ".", "-", "~", "≈" }, Edge.None, 1, bg: 0.5f);
                for (int py = 1; py < ph - 1; py++)
                    for (int px = 1; px < pw - 1; px++)
                    {
                        int i = py * pw + px;
                        float f = field[i], fx = field[i + 1] - field[i - 1], fy = field[i + pw] - field[i - pw];
                        float g = MathF.Sqrt(fx * fx + fy * fy) * 0.5f + 1e-4f;
                        float d = MathF.Min(MathF.Abs(f - 0.38f), MathF.Abs(f - 0.68f)) / g / Canvas.S;
                        // The finger scrapes off the dark skin of the rock: the groove is paler than the wall.
                        if (d < 0.4f) { ref var p = ref v.C.Px[i]; p.M = groove; p.L = 0.14f + 0.5f * light[i]; p.Y = 0.15f * light[i]; p.P = 0; }
                    }
                break;
            }
            case 2:
            {
                markName = "a blown cloud";
                byte cloud = v.Mat("blown", new[] { " ", ".", ":", "∴", "∷" }, Edge.None, 2, bg: 0.7f);
                for (int py = 0; py < ph; py++)
                    for (int px = 0; px < pw; px++)
                    {
                        int i = py * pw + px;
                        float a = Math.Clamp((field[i] - 0.45f) / 0.4f, 0, 1);
                        if (a <= 0 || v.N.H(px, py) > a * 0.8f) continue;
                        ref var p = ref v.C.Px[i];
                        p.M = cloud; Pigment(ref p, i, pigB, 0.6f);
                    }
                break;
            }
            default:
            {
                markName = "finger dots";
                var dr = v.C.Sub("cave-dots");
                byte dot = v.Mat("dot", new[] { " ", "·", "•", "●" }, Edge.None, 2, bg: 0.9f);
                var fs = (float[])field.Clone();
                Array.Sort(fs);
                float thr = fs[(int)(fs.Length * 0.68f)];
                for (float gy = 2.5f; gy < h - 1; gy += 4.2f)
                    for (float gx = 2.5f + (((int)(gy / 4.2f)) % 2) * 2.1f; gx < w - 1; gx += 4.2f)
                    {
                        float dx = gx + dr.R(-0.6f, 0.6f), dy = gy + dr.R(-0.6f, 0.6f), r = dr.R(0.95f, 1.3f);
                        int si = (int)(dy * Canvas.S) * pw + (int)(dx * Canvas.S);
                        if (field[si] < thr) continue;
                        v.C.Paint((float x, float y, ref Px p) =>
                        {
                            if (V.Len(x - dx, (y - dy) * 1.1f) > r) return;
                            int i = (int)(y * Canvas.S) * pw + (int)(x * Canvas.S);
                            p.M = dot; Pigment(ref p, i, pigB, 0.9f);
                        }, dx - r, dy - r, dx + r, dy + r);
                    }
                break;
            }
        }

        // ── The motif, as pigment ──
        v.BeginMotif();
        m.Motif(v);
        float mmax = 1e-3f;
        for (int i = 0; i < pw * ph; i++) if (v.C.Px[i].M >= v.MotifFrom) mmax = MathF.Max(mmax, v.C.Px[i].L);
        for (int py = 0; py < ph; py++)
            for (int px = 0; px < pw; px++)
            {
                int i = py * pw + px;
                ref var p = ref v.C.Px[i];
                if (p.M < v.MotifFrom) continue;
                float x = (px + 0.5f) / Canvas.S, y = (py + 0.5f) / Canvas.S;
                float mn = p.L / mmax;
                bool flaked = v.N.Fbm(x * 0.28f + 5, y * 0.28f, 3) > 0.66f || v.N.H(px + 7, py) < 0.06f;
                if (mn < 0.12f || flaked) { p.M = stone; p.L = rock[i]; p.Y = 0.3f * light[i]; p.P = 0; continue; }
                p.L = 0; p.M = paint;
                Pigment(ref p, i, pigA, 0.78f + 0.22f * mn);
            }

        // ── Hands blown round, and a tally ──
        var hr = v.C.Sub("cave-hands");
        var spots = new List<(float x, float y)> { (w * 0.15f, h * 0.3f), (w * 0.85f, h * 0.32f), (w * 0.14f, h * 0.72f), (w * 0.86f, h * 0.7f) };
        for (int i = spots.Count - 1; i > 0; i--) { int j = hr.I(0, i + 1); (spots[i], spots[j]) = (spots[j], spots[i]); }
        if (wall == CaveWall.Overhang)
        {
            // Under the roof there is room for one hand a side, at mid height, and the tally below.
            bool flip = hr.F() < 0.5f;
            spots = new List<(float x, float y)> { (w * (flip ? 0.87f : 0.13f), h * 0.57f), (w * (flip ? 0.13f : 0.87f), h * 0.59f), (w * (flip ? 0.24f : 0.76f), h * 0.79f), (w * (flip ? 0.24f : 0.76f), h * 0.79f) };
            hands = Math.Min(hands, 2);
        }
        byte spray = v.Mat("spray", new[] { " ", ".", ":", "▒", "▓" }, Edge.None, 3, bg: 0.95f);
        for (int n = 0; n < hands; n++)
        {
            var (hx, hy) = spots[n];
            float s = hr.R(1.3f, 1.6f), rot = hr.R(-0.45f, 0.45f);
            bool right = hr.F() < 0.5f;
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float d = Hand(x, y, hx, hy, s, rot, right);
                if (d > 0 || d < -4.5f) return;
                int px = (int)(x * Canvas.S), py = (int)(y * Canvas.S);
                // Densest at the hand's edge, so its outline is crisp, thinning outward.
                float a = MathF.Exp(d / 1.7f) * (0.9f + 0.5f * v.N.Fbm(x * 0.5f, y * 0.5f, 2));
                if (v.N.H(px + 31, py + 17) > a * 1.15f) return;
                p.M = spray; Pigment(ref p, py * pw + px, pigB, 0.95f);
            }, hx - 11 * s, hy - 11 * s, hx + 11 * s, hy + 11 * s);
        }
        if (tally)
        {
            var (sx, sy) = spots[Math.Min(hands, 3)];
            int count = hr.I(5, 12);
            float x0 = sx - count * 0.7f;
            for (int n = 0; n < count; n++)
            {
                float lx = x0 + n * 1.45f + (n / 5) * 1.2f, lean = hr.R(-0.25f, 0.25f);
                v.C.Paint((float x, float y, ref Px p) =>
                {
                    if (V.Seg(x, y, lx, sy - 1.7f, lx + lean, sy + 1.7f) > 0.38f) return;
                    int i = (int)(y * Canvas.S) * pw + (int)(x * Canvas.S);
                    p.M = spray; Pigment(ref p, i, pigA, 0.8f);
                }, lx - 1, sy - 2.5f, lx + 1.5f, sy + 2.5f);
            }
        }

        // ── The ceiling's lip and the floor's ledge, in front of the wall ──
        if (wall == CaveWall.Overhang)
        {
            byte over = v.Mat("overhang", Ramps.Rock, Edge.Contour, 20, bg: 0.6f);
            var sr = v.C.Sub("cave-stalactites");
            var tips = new List<(float x, float len, float hw)>();
            for (int n = 0, c = sr.I(7, 12); n < c; n++) tips.Add((sr.R(2, w - 2), sr.R(3, 11), sr.R(0.7f, 1.6f)));
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float lip = Ceil(x), fl = Floor(x);
                float hang = 0;
                foreach (var (sx, len, hw) in tips)
                {
                    float t = 1 - (y - lip) / len;
                    if (t > 0 && t <= 1 && MathF.Abs(x - sx) < hw * t) hang = MathF.Max(hang, t);
                }
                int i = (int)(y * Canvas.S) * pw + (int)(x * Canvas.S);
                float lit = MathF.Min(1, light[i] * 1.2f);
                if (y < lip || hang > 0)
                {
                    // The roof in shadow, its lip and the stalactites lit from below by the torch.
                    float edge = y < lip ? MathF.Max(0, 1 - (lip - y) / 2.2f) : 0.35f + 0.65f * (1 - hang);
                    p.M = over; p.L = 0.05f + 0.06f * grain[i] + 0.55f * edge * lit; p.Y = 0.35f * lit; p.P = 0;
                }
                else if (y > fl)
                {
                    float d = y - fl;
                    p.M = over; p.L = d < 1.5f ? 0.15f + 0.45f * lit : 0.05f + 0.12f * grain[i] * lit; p.Y = 0.3f * lit; p.P = 0;
                }
            });
            var pr = v.C.Sub("cave-pebbles");
            for (int n = 0; n < 14; n++)
            {
                float x = pr.R(1, w - 1);
                v.C.Stamp((int)x, (int)(Floor(x) + pr.R(1.5f, 4)), pr.Pick('.', '°', 'o', '∙'), pr.R(0.25f, 0.5f), 0.3f, 0);
            }
        }

        // The torch's warmth from its side, and its smoke darkening the roof.
        v.C.Glow(Math.Clamp(tx, -4, w + 4), ty, w * 0.55f, 0.12f, 0.8f, 0);
        v.C.Paint((float x, float y, ref Px p) => { if (y < h * 0.2f) p.L *= 0.55f + 0.45f * y / (h * 0.2f); });

        string wallName = wall switch { CaveWall.Overhang => "under an overhang", CaveWall.Recess => "in a hollow", CaveWall.Flowstone => "between flowstone", _ => "a panel" };
        string handName = hands switch { 0 => "", 1 => ", a hand", _ => $", {hands} hands" };
        return $"{wallName}, {markName}{handName}{(tally ? ", a tally" : "")}, lit from the {(torch < 0 ? "left" : "right")}";
    }

    /// <summary>A hand pressed flat, fingers up: positive inside, in cells.</summary>
    static float Hand(float x, float y, float hx, float hy, float s, float rot, bool right)
    {
        float dx = x - hx, dy = y - hy, c = MathF.Cos(rot), sn = MathF.Sin(rot);
        float u = (dx * c + dy * sn) / s, w = (-dx * sn + dy * c) / s;
        if (right) u = -u;
        float d = RBox(u, w, 0, 0.6f, 1.9f, 2.0f, 1.2f);
        float Cap(float ax, float ay, float bx, float by, float r) => r - V.Seg(u, w, ax, ay, bx, by);
        // Fingers spread wide, so the gaps between them survive the spray at this size.
        d = MathF.Max(d, Cap(-1.3f, -1.1f, -2.7f, -5.0f, 0.55f));
        d = MathF.Max(d, Cap(-0.45f, -1.3f, -0.75f, -5.9f, 0.58f));
        d = MathF.Max(d, Cap(0.45f, -1.2f, 1.35f, -5.4f, 0.55f));
        d = MathF.Max(d, Cap(1.3f, -0.8f, 2.9f, -3.9f, 0.48f));
        d = MathF.Max(d, Cap(-1.6f, 0.7f, -4.4f, -0.9f, 0.62f));
        d = MathF.Max(d, Cap(0, 2.4f, 0, 4.8f, 1.3f));
        return d * s;
    }
}
