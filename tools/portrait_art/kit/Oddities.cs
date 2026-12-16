#nullable disable
using System.Numerics;
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.PortraitArt;

/// <summary>
/// Small wrongnesses of a face, beside the one strange note: a proportion a little off, a smile that is
/// not quite a smile, teeth. Each is a type, never a string, and each is drawn from the seed alone, so
/// a face keeps its quirks from youth to old age.
/// </summary>
public enum Quirk
{
    Teeth, Grin, ArchaicSmile, LopsidedSmile, SmallMouth, LongPhiltrum, UnevenEyes, EyesAskew,
    CrookedNose, BigIrises, SmallIrises, UnevenPupils, DriftingEye, LowFeatures, DoubleLids, PointedTeeth,
}

public sealed class Quirks
{
    public readonly List<Quirk> List = new();
    public readonly float[] EyeK = { 1, 1 }, EyeDy = { 0, 0 }, PupilK = { 1, 1 };
    public readonly Vector2[] Gaze = { Vector2.Zero, Vector2.Zero };
    public float LiftL, LiftR, NoseBend;
    /// <summary>0 no teeth, 1 the upper row, 2 both rows clenched, 3 the upper row filed to points.</summary>
    public int TeethKind;
    /// <summary>The tooth that is missing, counted from the middle (0, 1, 2…), or -1.</summary>
    public int GapTooth = -1;

    static readonly (Quirk q, int w)[] Weights =
    {
        (Quirk.Teeth, 10), (Quirk.Grin, 6), (Quirk.ArchaicSmile, 9), (Quirk.LopsidedSmile, 8), (Quirk.SmallMouth, 7),
        (Quirk.LongPhiltrum, 7), (Quirk.UnevenEyes, 9), (Quirk.EyesAskew, 8), (Quirk.CrookedNose, 7), (Quirk.BigIrises, 6),
        (Quirk.SmallIrises, 5), (Quirk.UnevenPupils, 6), (Quirk.DriftingEye, 6), (Quirk.LowFeatures, 6), (Quirk.DoubleLids, 5),
        (Quirk.PointedTeeth, 3),
    };

    static bool Mouth(Quirk q) => q is Quirk.Teeth or Quirk.Grin or Quirk.ArchaicSmile or Quirk.LopsidedSmile or Quirk.SmallMouth or Quirk.PointedTeeth;
    static bool Iris(Quirk q) => q is Quirk.BigIrises or Quirk.SmallIrises;

    public bool Has(Quirk q) => List.Contains(q);

    /// <summary>Draws this face's quirks and bends the shape to them. One always, often two, rarely three.</summary>
    public static Quirks Of(uint seed, Shape s, IReadOnlyList<Quirk> force = null)
    {
        var r = new Rng(seed * 0x165667B1u ^ 0x6B3A9u);
        var k = new Quirks();
        int n = 1 + (r.Chance(0.45f) ? 1 : 0) + (r.Chance(0.12f) ? 1 : 0);
        int total = Weights.Sum(t => t.w);
        if (force != null) { k.List.AddRange(force); n = 0; }
        for (int tries = 0; k.List.Count < n && tries < 30; tries++)
        {
            float pick = r.F() * total;
            Quirk q = Weights[^1].q;
            foreach (var t in Weights) { pick -= t.w; if (pick < 0) { q = t.q; break; } }
            if (k.List.Contains(q)) continue;
            if (Mouth(q) && k.List.Any(Mouth)) continue;
            if (Iris(q) && k.List.Any(Iris)) continue;
            k.List.Add(q);
        }
        // Each quirk's own numbers come after the choice, so choosing never moves them.
        foreach (var q in k.List)
        {
            float side = r.Chance(0.5f) ? 1 : -1;
            int e = r.I(0, 2);
            switch (q)
            {
                case Quirk.Teeth: s.Open = MathF.Max(s.Open, r.R(0.075f, 0.1f)); k.TeethKind = 1; if (r.Chance(0.35f)) k.GapTooth = r.I(0, 3); break;
                case Quirk.PointedTeeth: s.Open = MathF.Max(s.Open, r.R(0.08f, 0.1f)); k.TeethKind = 3; break;
                case Quirk.Grin:
                    s.MouthW *= 1.28f; s.LipU *= 0.6f; s.LipL *= 0.65f; s.Open = 0.09f; k.LiftL = k.LiftR = r.R(0.045f, 0.065f); k.TeethKind = 2;
                    if (r.Chance(0.25f)) k.GapTooth = r.I(1, 3);
                    break;
                case Quirk.ArchaicSmile: k.LiftL = k.LiftR = r.R(0.04f, 0.055f); s.Open = 0; break;
                case Quirk.LopsidedSmile:
                {
                    float up = r.R(0.06f, 0.08f), down = -r.R(0.015f, 0.03f);
                    if (side > 0) { k.LiftR = up; k.LiftL = down; } else { k.LiftL = up; k.LiftR = down; }
                    break;
                }
                case Quirk.SmallMouth: s.MouthW *= 0.68f; s.LipU *= 1.18f; s.LipL *= 1.2f; break;
                case Quirk.LongPhiltrum: s.MouthY += r.R(0.05f, 0.07f); s.MouthW *= 0.92f; break;
                case Quirk.UnevenEyes: k.EyeK[e] = r.R(1.2f, 1.32f); k.EyeK[1 - e] = 0.9f; break;
                case Quirk.EyesAskew: k.EyeDy[e] = -r.R(0.04f, 0.06f); break;
                case Quirk.CrookedNose: k.NoseBend = side * r.R(0.05f, 0.08f); break;
                case Quirk.BigIrises: s.IrisK *= r.R(1.35f, 1.5f); break;
                case Quirk.SmallIrises: s.IrisK *= r.R(0.55f, 0.65f); break;
                case Quirk.UnevenPupils: k.PupilK[e] = r.R(1.7f, 2.1f); break;
                case Quirk.DriftingEye: k.Gaze[e] = new Vector2(side * r.R(0.5f, 0.8f), r.R(-0.2f, 0.3f)); break;
                case Quirk.LowFeatures: s.EyeY += 0.05f; s.NoseLen += 0.12f; s.MouthY += 0.05f; break;
            }
        }
        return k;
    }

    public string Names => string.Join("+", List.Select(q => q switch
    {
        Quirk.Teeth => GapTooth >= 0 ? "teeth, one missing" : "teeth",
        Quirk.Grin => "grin",
        Quirk.ArchaicSmile => "archaic smile",
        Quirk.LopsidedSmile => "lopsided smile",
        Quirk.SmallMouth => "small mouth",
        Quirk.LongPhiltrum => "long philtrum",
        Quirk.UnevenEyes => "uneven eyes",
        Quirk.EyesAskew => "eyes askew",
        Quirk.CrookedNose => "crooked nose",
        Quirk.BigIrises => "great irises",
        Quirk.SmallIrises => "pinprick irises",
        Quirk.UnevenPupils => "uneven pupils",
        Quirk.DriftingEye => "drifting eye",
        Quirk.LowFeatures => "low-set features",
        Quirk.DoubleLids => "doubled lids",
        Quirk.PointedTeeth => "filed teeth",
        _ => q.ToString(),
    }));
}

/// <summary>
/// What keeps a picture from being clean: grain in the skin, and the signal failing in small places,
/// a band slipped sideways, a drip, a block stuttered, a few cells turned inside out.
/// </summary>
public static class Surface
{
    /// <summary>
    /// Skin grain, decided per cell so it shows as glyphs rather than being averaged away: a light
    /// jitter everywhere, dark specks (pores, freckles, pits) thick in rough patches and thin elsewhere,
    /// rare pale flecks where the gesso has crumbled, and blotches of blood or sallow under the skin.
    /// </summary>
    public static void Grain(Canvas c, Func<int, float> amount, uint salt)
    {
        var n = c.N;
        int S = Canvas.S, PW = c.PW;
        for (int cy = 0; cy < c.H; cy++)
            for (int cx = 0; cx < c.W; cx++)
            {
                uint h = Noise.Hash(cx, cy, salt);
                float u = (h & 0xFFFF) / 65535f, v = (h >> 16) / 65535f;
                float rough = n.Fbm(cx * 0.12f + 5, cy * 0.12f - 3, 2);
                float blot = n.Fbm(cx * 0.09f + 3, cy * 0.09f + 7, 2);
                float dense = 0.04f + 0.19f * Look.Smooth(0.42f, 0.68f, rough);
                for (int sy = 0; sy < S; sy++)
                    for (int sx = 0; sx < S; sx++)
                    {
                        int i = (cy * S + sy) * PW + cx * S + sx;
                        float a = amount(i);
                        if (a <= 0) continue;
                        ref Px p = ref c.Px[i];
                        float fine = (Noise.Hash(cx * S + sx, cy * S + sy, salt + 1) & 0xFF) / 255f - 0.5f;
                        float k = 1 + a * (0.12f * (u - 0.5f) + 0.1f * fine);
                        if (v < dense * MathF.Min(a, 1.1f)) k *= 1 - MathF.Min(0.5f, a * (0.2f + 0.25f * u));
                        else if (v > 1 - 0.025f * a) k *= 1 + 0.3f * a;
                        p.L *= k;
                        if (blot > 0.58f) p.P = MathF.Min(1, p.P + 0.35f * a * (blot - 0.58f) / 0.42f);
                        else if (blot < 0.36f) p.Y = MathF.Min(1, p.Y + 0.2f * a * (0.36f - blot) / 0.36f);
                    }
            }
    }

    /// <summary>
    /// One to three small failures of the signal, near the face (fx0..fx1, fy0..fy1 in cells): a band of
    /// rows slipped sideways, a drip of colour run down a column, a block stuttered a few cells over,
    /// a row held and smeared down.
    /// </summary>
    public static List<string> Glitch(Canvas c, Rng r, int fx0, int fx1, int fy0, int fy1)
    {
        var done = new List<string>();
        int S = Canvas.S, PW = c.PW;
        int n = 1 + (r.Chance(0.5f) ? 1 : 0) + (r.Chance(0.2f) ? 1 : 0);
        int fw = Math.Max(4, fx1 - fx0), fh = Math.Max(4, fy1 - fy0);
        for (int g = 0; g < n; g++)
        {
            int kind = r.I(0, 4);
            switch (kind)
            {
                case 0:
                {
                    // A slip: a band of rows across part of the face moved sideways, the stamps with it.
                    int h = r.I(1, 4), y0 = fy0 + r.I(fh / 5, fh - h), x0 = fx0 - 3 + r.I(0, fw / 2), len = (int)(fw * r.R(0.4f, 0.9f)), dx = (r.Chance(0.5f) ? 1 : -1) * r.I(1, 4);
                    for (int cy = y0; cy < y0 + h && cy < c.H; cy++)
                    {
                        for (int sy = cy * S; sy < cy * S + S; sy++)
                        {
                            var row = new Px[len * S];
                            for (int q = 0; q < len * S; q++) { int sx = Math.Clamp((x0 * S + q) - dx * S, 0, PW - 1); row[q] = c.Px[sy * PW + sx]; }
                            for (int q = 0; q < len * S; q++) { int tx = x0 * S + q; if (tx >= 0 && tx < PW) c.Px[sy * PW + tx] = row[q]; }
                        }
                        var st = new StampCell[len];
                        for (int q = 0; q < len; q++) { int sx = Math.Clamp(x0 + q - dx, 0, c.W - 1); st[q] = c.Stamps[cy * c.W + sx]; }
                        for (int q = 0; q < len; q++) { int tx = x0 + q; if (tx >= 0 && tx < c.W) c.Stamps[cy * c.W + tx] = st[q]; }
                    }
                    done.Add("slip");
                    break;
                }
                case 1:
                {
                    // A drip: a column's colour run down past where it belongs, fading.
                    int cols = r.I(1, 3), x0 = fx0 + r.I(fw / 6, fw - fw / 6), y0 = fy0 + r.I(fh / 4, fh * 3 / 4), len = r.I(4, 12);
                    for (int sx = x0 * S; sx < (x0 + cols) * S && sx < PW; sx++)
                    {
                        var src = c.Px[y0 * S * PW + sx];
                        for (int sy = y0 * S; sy < Math.Min(c.PH, (y0 + len) * S); sy++)
                        {
                            float t = (sy - y0 * S) / (float)(len * S);
                            if ((Noise.Hash(sx, sy >> 1, 99) & 7) == 0) continue;
                            ref Px p = ref c.Px[sy * PW + sx];
                            float m = 0.85f * (1 - t);
                            p.L += (src.L - p.L) * m; p.Y += (src.Y - p.Y) * m; p.P += (src.P - p.P) * m;
                            if (m > 0.5f) p.M = src.M;
                        }
                    }
                    done.Add("drip");
                    break;
                }
                case 2:
                {
                    // A stutter: a small block of the face repeated a few cells over.
                    int w = r.I(3, 7), h = r.I(2, 4), sx0 = fx0 + r.I(0, Math.Max(1, fw - w)), sy0 = fy0 + r.I(fh / 5, Math.Max(fh / 5 + 1, fh - h));
                    int dx = (r.Chance(0.5f) ? 1 : -1) * r.I(w / 2 + 1, w + 3), dy = r.I(-1, 2);
                    for (int sy = 0; sy < h * S; sy++)
                        for (int sx = 0; sx < w * S; sx++)
                        {
                            int fxp = sx0 * S + sx, fyp = sy0 * S + sy, txp = fxp + dx * S, typ = fyp + dy * S;
                            if (fxp < 0 || fyp < 0 || txp < 0 || typ < 0 || fxp >= PW || txp >= PW || fyp >= c.PH || typ >= c.PH) continue;
                            c.Px[typ * PW + txp] = c.Px[fyp * PW + fxp];
                        }
                    done.Add("stutter");
                    break;
                }
                default:
                {
                    // A held row: one row of the signal repeated down a short band.
                    int y0 = fy0 + r.I(fh / 3, fh), h = r.I(1, 3), x0 = fx0 - r.I(0, 4), x1 = fx1 + r.I(0, 4);
                    int src = Math.Clamp(y0 * S, 0, c.PH - 1);
                    for (int sy = y0 * S + 1; sy < Math.Min(c.PH, (y0 + h) * S); sy++)
                        for (int sx = Math.Max(0, x0 * S); sx < Math.Min(PW, x1 * S); sx++)
                            c.Px[sy * PW + sx] = c.Px[src * PW + sx];
                    done.Add("held row");
                    break;
                }
            }
        }
        return done;
    }

    /// <summary>A few cells turned inside out, glyph and ground trading colours, in a short run.</summary>
    public static void Invert(Art art, Rng r, int fx0, int fx1, int fy0, int fy1)
    {
        int w = r.I(2, 7), h = r.I(1, 3);
        int x0 = r.I(fx0 - 2, Math.Max(fx0 - 1, fx1 - w + 2)), y0 = r.I(fy0, Math.Max(fy0 + 1, fy1 - h));
        for (int y = y0; y < y0 + h; y++)
            for (int x = x0; x < x0 + w; x++)
            {
                if (x < 0 || y < 0 || x >= art.W || y >= art.H) continue;
                int i = y * art.W + x;
                if (art.G[i] == ' ') continue;
                (art.Fg[i], art.Bg[i]) = (art.Bg[i], art.Fg[i]);
            }
    }
}
