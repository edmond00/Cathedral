#nullable disable
using System.Linq;
namespace Cathedral.Game.AreaArt;

/// <summary>
/// The mountain family's own kit, on the crop field's lessons: two materials of strong contrast
/// (rock lit gold on the face the light finds, dark purple-grey in the shade), a pattern laid in
/// perspective so the eye has lines to follow into the picture, broad bands of light (cloud shadow)
/// running over it, a dark silhouette against the sky, a near band of big glyphs, a leading line and
/// a small purple accent.
///
/// <para>Three ways a high place is seen: a slope under foot running away to the vanishing point
/// (<see cref="Slope"/>), a peak standing in the sky with one face lit and one in shadow
/// (<see cref="Peak"/>), and a corridor of rock walls whose strata all run to the vanishing point
/// (<see cref="Canyon"/>).</para>
/// </summary>
public static class HeightsKit
{
    /// <summary>Bedded rock seen edge on: the layers read as level strokes.</summary>
    public static readonly string[] WallRamp = { " ", ".", "·", "-", "=", "≡", "#" };

    // ── Colour ──

    /// <summary>The tint of rock the light finds: gold by day, alpenglow at the low hours.</summary>
    public static (float y, float p) Lit(Land l, float gold = 0.85f) => l.Li.Tint(gold * (l.Li.Low ? 1.1f : 1f), 0f);
    /// <summary>The tint of rock in the shade: a cold purple-grey.</summary>
    public static (float y, float p) Shade(Land l, float p = 0.3f) => l.Li.Tint(0.05f, p);

    /// <summary>Broad bands of light and cloud shadow running diagonally over a slope or a wall:
    /// 0.45 in a shadow band to 1.15 in the light.</summary>
    public static float Bands(Land l, float o, float x, float y, float scale = 1f)
    {
        float s = MathF.Sin((x * 0.11f + y * 0.42f) / (l.K * scale) + l.N.Fbm(o + x * 0.03f, y * 0.08f, 3) * 5);
        return 0.8f + 0.35f * MathF.Tanh(s * 2.2f);
    }

    // ── A slope in perspective ──

    public enum Lay { Ledges, Runnels, Blocks, Sastrugi, Scree }

    /// <summary>
    /// The ground under foot, from the horizon (or <paramref name="from"/>) down, where
    /// <paramref name="where"/> says: two materials, the one the light finds and the one in the
    /// shade, in a pattern laid in perspective towards <see cref="Land.Vx"/>. Ledges are bands across
    /// the slope with a lit lip; runnels are ribs and gullies running to the vanishing point; blocks
    /// are slabs lit on their sunward side; sastrugi are wind-carved snow ridges; scree is stones in
    /// runnels. <paramref name="gold"/> is how gold the lit material is (snow takes little).
    /// </summary>
    public static void Slope(Land l, Lay lay, string[] litRamp, string[] darkRamp, float gold = 0.8f, float freq = 1f,
        Func<float, float, bool> where = null, float? from = null, float bright = 1f, float shadeP = 0.3f, float darkL = 1f, float bands = 1f)
    {
        var C = l.C; var N = l.N;
        byte lit = C.Mat($"slopeLit{C.Mats.Count}", litRamp, Edge.None, 4, bg: 1.3f);
        byte dark = C.Mat($"slopeDark{C.Mats.Count}", darkRamp, Edge.None, 3, bg: 1.1f);
        float top = from ?? l.Horizon, o = l.R.R(0, 500), vx = l.Vx, depth = MathF.Max(1, l.H - l.Horizon);
        bool sunLeft = SunLeft(l);
        var (fl, fy, fp) = l.Far(1f);
        var (ly, lp) = Lit(l, gold);
        var (dy0, dp) = Shade(l, shadeP);
        float k = 0.3f + 0.7f * l.Li.K;
        C.Paint((float x, float y, ref Px p) =>
        {
            if (y < top || (where != null && !where(x, y))) return;
            float dy = MathF.Max(0.35f, y - l.Horizon);
            float d = Math.Clamp(dy / depth, 0, 1);
            float zf = depth / dy, u = (x - vx) / dy;
            float tex = N.Fbm(o + x * 0.9f, y * 1.3f, 2);
            float lv;                                     // 0 shade .. 1 lit
            switch (lay)
            {
                case Lay.Ledges:
                {
                    float t = zf * 0.9f * freq + (N.Fbm(o + u * 1.4f, zf * 0.15f, 3) - 0.5f) * 1.2f;
                    float f = t - MathF.Floor(t);
                    lv = f < 0.16f ? 1f : f < 0.62f ? 0.62f + 0.2f * N.Value(o + MathF.Floor(t) * 3.7f, u * 4) : 0.08f;
                    break;
                }
                case Lay.Runnels:
                {
                    float f0 = u * 3.4f * freq / l.K * 0.75f + (N.Fbm(o + x * 0.05f, y * 0.12f, 2) - 0.5f) * 0.7f;
                    float f = f0 - MathF.Floor(f0);
                    float side = sunLeft ? 1 - f : f;
                    float along = N.Value(o + MathF.Floor(f0) * 5.3f, zf * 1.2f);
                    lv = f < 0.55f ? (0.45f + 0.55f * side) * (0.75f + 0.4f * along) : 0.06f;
                    break;
                }
                case Lay.Scree:
                {
                    float f0 = u * 2.6f * freq / l.K * 0.75f + (N.Fbm(o + x * 0.05f, y * 0.12f, 2) - 0.5f) * 0.9f;
                    var (d1, d2, id) = N.Voronoi(o + f0 * 2.2f, zf * 3.2f * freq);
                    float joint = Math.Clamp((d2 - d1) * 4f, 0, 1);
                    float stream = 0.5f + 0.5f * MathF.Sin(f0 * MathF.Tau);
                    lv = joint * (0.3f + 0.7f * stream) * (0.7f + 0.5f * ((id >> 4) & 7) / 7f);
                    break;
                }
                case Lay.Sastrugi:
                {
                    float r = zf * 2.2f * freq + u * (sunLeft ? 1.1f : -1.1f) + N.Fbm(o + x * 0.05f / l.K, y * 0.12f, 3) * 1.6f;
                    float f = r - MathF.Floor(r);
                    lv = f < 0.7f ? 0.62f + 0.38f * (f / 0.7f) : 0.12f + 0.3f * (1 - (f - 0.7f) / 0.3f);
                    break;
                }
                default:
                {
                    float sh = sunLeft ? -0.35f : 0.35f;
                    var (d1, d2, id) = N.Voronoi(o + u * 2.4f * freq, zf * 2f * freq);
                    var (e1, _, _) = N.Voronoi(o + (u + sh / dy * 2) * 2.4f * freq, (zf + 0.1f) * 2f * freq);
                    float face = 0.35f + 0.65f * (((id >> 5) & 0xFF) / 255f);
                    float side = Math.Clamp(0.5f + (d1 - e1) * 5, 0, 1);
                    float joint = Math.Clamp((d2 - d1) * 5, 0, 1);
                    lv = (face * 0.45f + side * 0.6f) * joint;
                    break;
                }
            }
            float w = bands > 0 ? 1 + (Bands(l, o, x, y) - 1) * bands : 1;
            float haze = MathF.Pow(1 - d, 4) * 0.5f;
            if (lv > 0.34f)
            {
                p.M = lit;
                p.L = (0.3f + 0.6f * lv) * (0.6f + 0.5f * d) * (0.85f + 0.3f * tex) * w * k * bright + 0.03f;
                p.Y = ly * (0.55f + 0.45f * MathF.Min(1, w)); p.P = lp;
            }
            else
            {
                p.M = dark;
                p.L = (0.05f + 0.2f * lv + 0.12f * tex) * (0.6f + 0.6f * d) * k * darkL + 0.02f;
                p.Y = dy0; p.P = dp;
            }
            p.L += (fl * 0.8f - p.L) * haze; p.Y += (fy - p.Y) * haze; p.P += (fp - p.P) * haze;
        }, 0, top, l.W, l.H);
    }

    /// <summary>A snowfield in perspective: bright crests, the shade between them a clear purple, not dark.</summary>
    public static void Snow(Land l, Lay lay = Lay.Sastrugi, float freq = 1f, Func<float, float, bool> where = null, float? from = null, float bright = 1f)
        => Slope(l, lay, Ramps.Snow, Ramps.Snow, 0.3f, freq, where, from, 1.6f * bright, 0.55f, 3.5f * bright, 0.7f);

    /// <summary>Which side the light comes from: the sun's, else the seed's (drawn from a stream of its own).</summary>
    public static bool SunLeft(Land l) => l.Sun.x > -50 ? l.Sun.x < l.W / 2f : l.C.Sub("sunside").Chance(0.5f);

    // ── A peak in the sky ──

    /// <summary>
    /// A mountain standing on <paramref name="baseY"/> with its summit at x = <paramref name="px"/>,
    /// <paramref name="height"/> cells high and <paramref name="half"/> wide either side: one face lit
    /// gold, the other in shade, divided by the arête that runs down from the summit; gullies on both
    /// faces converge on the top, snow in them above <paramref name="snow"/> (a share of the height,
    /// 0 for none). <paramref name="near"/> 0 is far and hazed, 1 a near dark mass. Returns the top
    /// line.
    /// </summary>
    public static Func<float, float> Peak(Land l, float px, float height, float half, float baseY, float snow = 0.4f, float near = 0.5f,
        float sharp = 1.2f, float gold = 0.85f, float rough = 1f, float bottom = float.NaN)
    {
        var C = l.C; var N = l.N;
        float o = l.R.R(0, 500), lean = l.R.R(-0.35f, 0.35f);
        float sumY = baseY - height;
        float bot = float.IsNaN(bottom) ? baseY + 0.5f : bottom;
        Func<float, float> top = x =>
        {
            float u = (x - px) / half;
            float a = MathF.Abs(u);
            if (a >= 1.25f) return baseY + 1;
            float prof = MathF.Pow(MathF.Max(0, 1 - a), sharp);
            float n = (N.Ridged(o + x * 0.12f / l.K, o, 4) - 0.5f) * 0.22f * rough * (0.4f + a);
            return baseY - height * MathF.Max(0, prof + n * MathF.Min(1, (1 - a) * 4 + 0.2f));
        };
        bool sunLeft = SunLeft(l);
        byte litM = C.Mat($"peakLit{C.Mats.Count}", Sky.StrataRamp, Edge.Contour, 2 + (int)(near * 3), bg: 1.3f);
        byte darkM = C.Mat($"peakDark{C.Mats.Count}", Ramps.Rock, Edge.Contour, 2 + (int)(near * 3), bg: 1.1f);
        byte snowM = C.Mat($"peakSnow{C.Mats.Count}", Ramps.Snow, Edge.Contour, 2 + (int)(near * 3), bg: 1.5f);
        var (sl, sy, sp) = l.Far(0.95f);
        var (ly, lp) = Lit(l, gold);
        var (dy, dp) = Shade(l, 0.35f);
        float haze = 0.55f * (1 - near);
        float k = 0.3f + 0.7f * l.Li.K;
        C.Paint((float x, float y, ref Px p) =>
        {
            float t = top(x);
            if (y < t || y > bot) return;
            float h = MathF.Max(0.5f, y - sumY);
            float arete = px + lean * h + (N.Fbm(o + y * 0.2f, 3, 2) - 0.5f) * 2.5f * l.K;
            bool litFace = sunLeft ? x < arete : x > arete;
            float g0 = (x - px) / (h + 2) * 5.5f + N.Fbm(o + x * 0.08f, y * 0.1f, 2) * 0.8f;
            float g = g0 - MathF.Floor(g0);
            bool gully = g < 0.35f;
            float depthT = Math.Clamp((y - sumY) / height, 0, 1);
            bool snowy = snow > 0 && depthT < snow * (0.75f + 0.5f * N.Fbm(o + x * 0.15f, 7, 2)) && (gully || depthT < snow * 0.45f);
            float tex = N.Fbm(x * 0.6f, y * 0.8f, 2);
            float rim = y - t < 0.9f ? 1 : 0;
            if (snowy)
            {
                p.M = snowM;
                p.L = (litFace ? 0.85f + 0.15f * tex : 0.42f + 0.15f * tex) * k + 0.06f;
                if (litFace) { (p.Y, p.P) = l.Li.Tint(gold * 0.45f, 0.05f); }
                else { (p.Y, p.P) = Shade(l, 0.45f); }
            }
            else if (litFace)
            {
                p.M = litM;
                p.L = ((gully ? 0.45f : 0.7f) + 0.25f * tex + 0.2f * rim) * k * (0.7f + 0.3f * (1 - depthT)) + 0.04f;
                p.Y = ly; p.P = lp;
            }
            else
            {
                p.M = darkM;
                p.L = ((gully ? 0.1f : 0.2f) + 0.12f * tex + 0.45f * rim) * k + 0.03f;
                p.Y = rim > 0 ? ly * 0.7f : dy; p.P = dp;
            }
            p.L += (sl * 0.9f - p.L) * haze; p.Y += (sy - p.Y) * haze; p.P += (MathF.Max(sp, p.P) - p.P) * haze;
        }, px - half * 1.3f - 1, sumY - height * 0.3f - 1, px + half * 1.3f + 1, bot);
        return top;
    }

    // ── A corridor of rock in one-point perspective ──

    /// <summary>
    /// Two walls of rock running away from the viewer to the vanishing point: the eye stands on the
    /// floor between them, so every stratum, every ledge and the line where the sun stops on the walls
    /// run to the one point as the crop field's rows do. World units are the eye's height.
    /// </summary>
    public sealed class Canyon
    {
        public Land L;
        public float Vx, F;
        /// <summary>Half-gap of each wall from the line of sight, and its height (eye heights).</summary>
        public float AL, AR, TopL, TopR;
        /// <summary>How far the walls run before the canyon turns (eye heights); beyond, the far wall or the open.</summary>
        public float ZEnd = 1e6f, TopEnd = 0;
        /// <summary>Walls drawing together as they rise (a slot, a couloir), per eye height.</summary>
        public float Lean;
        /// <summary>How much the walls wander in and out along their length.</summary>
        public float Wander;
        /// <summary>The height (eye heights) above which the sunward wall is lit.</summary>
        public float SunLine = 0.5f;
        public bool SunLeft;
        public float Gold = 0.85f, Jag = 0.35f, StrataF = 1.2f;
        public bool Strata = true;
        /// <summary>Flood-polished walls: the bedding swirls, and the light is what bounces down from
        /// above, gold high up and fading into the depth, with no sun line.</summary>
        public bool Swirl;
        /// <summary>The two materials of the walls, once painted: what a later pass hangs moss or ferns on.</summary>
        public byte LitM, DarkM;
        float _o;

        /// <summary>Screen x of the left and right foot of the walls at screen row y.</summary>
        public float FootL(float y) => Vx - AL * MathF.Max(0, y - L.Horizon);
        public float FootR(float y) => Vx + AR * MathF.Max(0, y - L.Horizon);
        /// <summary>Whether (x, y) is on the floor between the walls.</summary>
        public bool Floor(float x, float y) => y > L.Horizon && x > FootL(y) && x < FootR(y);
        /// <summary>The depth (0 horizon, 1 foot) at which the floor is x cells from the vanishing line, either side.</summary>
        public float DepthAtGap(float frac) => frac;

        float Rim(float z, bool left)
        {
            float h = (left ? TopL : TopR) * (1 + Jag * (L.N.Fbm(_o + z * 0.35f + (left ? 0 : 50), 1, 3) - 0.5f) * 2);
            // Where the canyon opens (no far wall) the walls fall away towards its mouth.
            if (TopEnd <= 0 && ZEnd < 1e5f) h *= Math.Clamp((ZEnd - z) / (ZEnd * 0.6f), 0, 1);
            return h;
        }
        float Gap(float z, bool left) => (left ? AL : AR) * (1 + Wander * (L.N.Fbm(_o * 0.5f + z * 0.09f + (left ? 9 : 77), 2, 2) - 0.5f) * 2);

        /// <summary>Paint both walls (and the far wall where the canyon turns).</summary>
        public void Paint(float bright = 1f, float shadowL = 1f)
        {
            var l = L; var C = l.C; var N = l.N;
            _o = l.R.R(0, 500);
            float o = _o;
            byte litM = C.Mat($"canyonLit{C.Mats.Count}", Strata ? WallRamp : Ramps.Rock, Edge.Contour, 8, bg: 1.3f);
            byte darkM = C.Mat($"canyonDark{C.Mats.Count}", Ramps.Rock, Edge.Contour, 7, bg: 1.1f);
            LitM = litM; DarkM = darkM;
            var (ly, lp) = Lit(l, Gold);
            var (dy, dp) = Shade(l, 0.38f);
            var (fl, fy, fp) = l.Far(1f);
            float k = 0.3f + 0.7f * l.Li.K;
            float hz = l.Horizon;
            C.Paint((float x, float y, ref Px p) =>
            {
                bool left = x < Vx;
                float A = MathF.Abs(x - Vx) / F, B = (y - hz) / F;
                // Where the ray meets the wall plane, the wall drawing in by Lean as it rises.
                float a = left ? AL : AR;
                float z = 0;
                for (int i = 0; i < (Wander > 0 ? 3 : 1); i++)
                {
                    float den = A - Lean * B;
                    if (den <= 1e-4f) { z = -1; break; }
                    z = (a - Lean) / den;
                    if (Wander > 0) a = Gap(z, left);
                }
                float wz = 0, wy = 0; bool far = false;
                if (z <= 0 || z > ZEnd)
                {
                    // Beyond the turn: the far wall facing us, or nothing.
                    if (TopEnd <= 0) return;
                    z = ZEnd; wy = 1 - B * z;
                    float wx = (x - Vx) / F * z;
                    if (MathF.Abs(wx) > MathF.Max(AL, AR) * 3) return;
                    if (wy < 0 || wy > TopEnd * (1 + Jag * (N.Fbm(o + wx * 0.6f, 4, 2) - 0.5f) * 2)) return;
                    wz = wx * 3; far = true;
                }
                else
                {
                    wy = 1 - B * z;
                    if (wy < 0) return;                                  // the floor
                    if (wy > Rim(z, left)) return;                       // the sky over the rim
                    wz = z;
                }
                if (Swirl)
                {
                    float rimS = Rim(z, left);
                    float sw = wy * StrataF * 2.6f + MathF.Sin(wz * 1.1f + wy * 0.6f + (left ? 0 : 2)) * 1.6f + N.Fbm(o + wz * 0.4f, wy * 0.5f, 2) * 0.8f;
                    float band = 0.6f + 0.45f * MathF.Sin(sw * MathF.Tau);
                    float glow = MathF.Pow(Math.Clamp(wy / MathF.Max(0.5f, rimS), 0, 1), 0.8f);
                    float edge = Math.Clamp(1 - MathF.Abs(MathF.Abs(x - Vx) / F * z - (left ? AL : AR)) * 2, 0, 1);
                    float lumS = (0.1f + 0.75f * glow) * band * (0.85f + 0.3f * N.Fbm(x * 0.7f, y * 0.9f, 2)) * k * bright + 0.03f;
                    p.M = glow > 0.3f ? litM : darkM;
                    p.L = lumS; p.Y = ly * (0.4f + 0.6f * glow); p.P = glow > 0.3f ? lp : dp;
                    return;
                }
                bool sunward = far || (SunLeft ? !left : left);
                float rimH = far ? TopEnd : Rim(z, left);
                float hShare = wy / MathF.Max(0.1f, rimH);
                float sunAt = SunLine * (1 + (N.Fbm(o + wz * 0.3f, 11, 2) - 0.5f) * 0.8f);
                bool inSun = sunward ? wy > sunAt : hShare > 0.93f;
                // Strata and the blocks they break into, in the wall's own coordinates.
                float s = wy * StrataF * 7f + (N.Fbm(o + wz * 0.6f, wy * 0.8f, 2) - 0.5f) * 1.2f;
                float f = s - MathF.Floor(s);
                var (d1, d2, id) = N.Voronoi(o + wz * 2.2f * StrataF, MathF.Floor(s) * 1.7f + f * 0.4f);
                float joint = 0.55f + 0.45f * Math.Clamp((d2 - d1) * 6, 0, 1);
                float face = 0.75f + 0.25f * (((id >> 4) & 0xFF) / 255f);
                float ledge = !Strata ? 0.85f : f < 0.2f ? 1.3f : f > 0.72f ? 0.22f : 0.8f;
                float tex = N.Fbm(x * 0.7f, y * 0.9f, 2);
                float fade = Math.Clamp(1 - (far ? ZEnd : z) / (F * 3.5f), 0.25f, 1);   // far rock paler and flatter
                float hazeK = (1 - fade) * 0.7f;
                float lum;
                if (inSun)
                {
                    p.M = litM;
                    lum = (0.35f + 0.45f * face) * ledge * joint * (0.85f + 0.3f * tex) * (0.75f + 0.25f * HeightsKit.Bands(l, o, x, y, 1.4f)) * k * bright + 0.06f;
                    p.Y = ly; p.P = lp;
                    if (hShare > 0.95f) lum += 0.12f;
                }
                else
                {
                    p.M = darkM;
                    float bounce = sunward ? 0.14f : 0.1f + 0.1f * hShare;       // light thrown down from the lit wall
                    lum = (0.04f + bounce + 0.2f * face * ledge) * joint * (0.85f + 0.3f * tex) * k * shadowL + 0.02f;
                    p.Y = sunward ? ly * 0.35f : dy; p.P = dp;
                }
                p.L = lum + (fl * 0.85f - lum) * hazeK; p.Y += (fy - p.Y) * hazeK; p.P += (MathF.Max(fp, p.P) - p.P) * hazeK;
            }, 0, 0, l.W, l.H);
        }

        /// <summary>The screen point of a world point (x across, height, z along).</summary>
        public (float x, float y) At(float wx, float wy, float wz) => (Vx + wx * F / wz, L.Horizon + (1 - wy) * F / wz);
    }

    /// <summary>
    /// A canyon whose floor at the picture's foot is <paramref name="footGap"/> of the width wide,
    /// with walls <paramref name="tall"/> eye heights high (the near rims leave the top of the picture
    /// when it is more than about two). The ground and anything on the floor are drawn before
    /// <see cref="Canyon.Paint"/>; set <see cref="Land.Vx"/> first so the floor runs to the same point.
    /// </summary>
    public static Canyon Corridor(Land l, float footGap, float tall, float skew = 0f)
    {
        float depth = l.H - l.Horizon;
        float a = footGap * l.W / depth * 0.5f;
        var c = new Canyon
        {
            L = l, Vx = l.Vx, F = l.H,
            AL = a * (1 + skew), AR = a * (1 - skew),
            TopL = tall * l.R.R(0.85f, 1.15f), TopR = tall * l.R.R(0.85f, 1.15f),
            SunLeft = SunLeft(l),
        };
        return c;
    }

    // ── Things that lead the eye, and things that stand against the sky ──

    /// <summary>
    /// Cairns from the near edge of the picture to the vanishing point, closing up with distance as
    /// the crop field's fence posts do: the line of a path over bare rock.
    /// </summary>
    public static void CairnLine(Land l, float side, int n = 7, float spread = 0.7f, float size = 1.2f, float r = 0.68f)
    {
        float x0 = l.Vx + side * l.W * spread;
        var spots = new List<(float x, float d, float s)>();
        for (int k = 0; k < n; k++)
        {
            float t = MathF.Pow(r, k + 0.6f);
            float y = l.Horizon + (l.H - l.Horizon) * t, x = l.Vx + (x0 - l.Vx) * t;
            if (x < -2 || x > l.W + 2) continue;
            spots.Add((x, l.DepthAt(y), size));
        }
        foreach (var (x, d, s) in spots.OrderBy(t => t.d)) l.Cairn(x, d, s);
    }

    /// <summary>Marker poles in a line to the vanishing point (a snow route, a pass), tops dark against the snow.</summary>
    public static void PoleLine(Land l, float side, int n = 8, float spread = 0.8f, float height = 6f)
    {
        byte pole = l.C.Mat($"pole{l.C.Mats.Count}", new[] { "." }, Edge.Linear, 9);
        float x0 = l.Vx + side * l.W * spread, hgt = height * l.K / 0.75f;
        for (int k = 0; k < n; k++)
        {
            float t = MathF.Pow(0.7f, k + 0.3f);
            float y = l.Horizon + (l.H + 2 - l.Horizon) * t, x = l.Vx + (x0 - l.Vx) * t;
            if (x < -1 || x > l.W + 1) continue;
            l.C.Line(pole, x, y, x + 0.2f * t, y - hgt * t, MathF.Max(0.35f, 0.8f * t), 0.12f * l.Li.K + 0.04f, 0.1f, 0.3f);
            if (t > 0.3f) l.C.Stamp((int)(x + 0.2f * t), (int)(y - hgt * t), '▪', 0.7f, 0f, 0.9f);   // a rag tied on: the purple
        }
    }

    /// <summary>A few small purple flowers (gentian, saxifrage) between depths d0 and d1: the accent.</summary>
    public static void Gentians(Land l, int n, float d0 = 0.45f, float d1 = 1f, Func<float, float, bool> where = null)
    {
        var r = l.C.Sub("gentians");
        for (int i = 0; i < n; i++)
        {
            float x = r.R(0, l.W), y = l.YAt(r.R(d0, d1));
            char ch = r.Pick('*', '✱', '•', '*');
            if (where != null && !where(x, y)) continue;
            l.C.Stamp((int)x, (int)y, ch, 0.8f * (0.45f + 0.55f * l.Li.K), 0f, 0.95f);
        }
    }

    /// <summary>The near band of rubble: big stones in the last rows, the viewer standing among them.</summary>
    public static void Rubble(Land l, float density = 0.35f, int rows = 3, Func<float, float, bool> where = null, string glyphs = "▪■o@O°")
        => l.Near(glyphs, density, 0.8f, 0.55f, 0.05f, rows, where);

    /// <summary>A dark tree standing on a rim or a skyline at (x, y), a silhouette against the sky.</summary>
    public static void Pine(Land l, float x, float y, float size = 1f, bool krumm = false)
    {
        float s = size * l.K / 0.75f, h = (krumm ? 4 : 7) * s;
        byte m = l.C.Mat($"pine{l.C.Mats.Count}", Ramps.Needles, Edge.Contour, 10, bg: 0.8f);
        float lean = krumm ? 1.5f * s : 0;
        var (ty, tp) = l.Li.Tint(0.1f, 0.4f);
        l.C.Paint((float px, float py, ref Px p) =>
        {
            float t = (y - py) / h;
            if (t < 0 || t > 1) return;
            float cx = x + lean * t;
            float half = (t < 0.12f ? 0.25f : (1 - t) * 2.2f * (0.75f + 0.25f * MathF.Abs(MathF.Sin(t * 14)))) * s;
            if (MathF.Abs(px - cx) > half) return;
            p.M = m; p.L = 0.07f + 0.08f * l.Li.K; p.Y = ty; p.P = tp;
        }, x - 3 * s - 1, y - h - 1, x + 3 * s + 2, y + 0.5f);
    }

    // ── Stones and walls seen whole ──

    /// <summary>
    /// A stone at (x, depth d): one side lit gold, the other in purple shade with a hard line between,
    /// and its shadow thrown on the ground away from the light. <paramref name="tall"/> above 1 makes
    /// it a standing rock rather than a lump.
    /// </summary>
    public static void Stone(Land l, float x, float d, float size = 1f, bool snowCap = false, float tall = 1f, float gold = 0.75f, float lichen = 0f)
    {
        var C = l.C; var N = l.N;
        float s = l.Scale(d) * size, rx = 3f * s, ry = 2.1f * s * tall, b = l.YAt(d), cy = b - ry * 0.8f;
        bool sunLeft = SunLeft(l);
        float lx = sunLeft ? -0.75f : 0.75f, o = l.R.R(0, 100);
        // The shadow on the ground, cast away from the light.
        float shx = x - lx * rx * 0.9f;
        C.Paint((float px, float py, ref Px p) =>
        {
            float u = (px - shx) / (rx * 1.25f), v = (py - b + 0.1f * s) / (0.55f * s + 0.3f);
            if (u * u + v * v > 1) return;
            p.L *= 0.35f; p.P = MathF.Max(p.P, 0.35f);
        }, shx - rx * 1.3f, b - s - 1, shx + rx * 1.3f, b + s + 1);
        byte m = C.Mat($"stone{C.Mats.Count}", Ramps.Rock, Edge.Contour, 6 + (int)(d * 4), bg: 1.2f);
        var (ly, lp) = Lit(l, gold);
        var (dy, dp) = Shade(l, 0.38f);
        float k = 0.3f + 0.7f * l.Li.K;
        C.Paint((float px, float py, ref Px p) =>
        {
            float u = (px - x) / rx, v = (py - cy) / ry;
            float r2 = u * u + v * v * (v > 0 ? 2.2f : 1f);
            if (r2 > 1 + (N.Fbm(o + px * 0.4f / l.K, py * 0.4f / l.K, 3) - 0.5f) * 0.7f || py > b) return;
            float nz = MathF.Sqrt(MathF.Max(0, 1 - r2));
            float lit = u * lx - v * 0.55f + nz * 0.25f + (N.Fbm(o + px * 0.3f, py * 0.3f, 2) - 0.5f) * 0.5f;
            float tex = N.Fbm(px * 0.8f, py * 0.9f, 2);
            float crack = MathF.Abs(MathF.Sin((px - x) * 0.9f / s + N.Fbm(o + py * 0.4f, 3, 2) * 4)) < 0.12f ? 0.45f : 1f;
            p.M = m;
            if (lit > -0.1f)
            {
                p.L = (0.55f + 0.4f * MathF.Min(1, lit) + 0.2f * tex) * crack * k + 0.04f;
                p.Y = ly; p.P = lp;
                if (lichen > 0 && N.Fbm(o + px * 0.9f, py * 1.1f, 2) > 1 - lichen * 0.5f) { p.L *= 0.6f; p.P = MathF.Max(p.P, 0.6f); p.Y *= 0.4f; }
            }
            else
            {
                p.L = (0.08f + 0.12f * tex + 0.1f * MathF.Max(0, -v)) * crack * k + 0.02f;
                p.Y = dy; p.P = dp;
            }
            if (snowCap && v < -0.35f + (N.Fbm(o + px, 1, 2) - 0.5f) * 0.4f) { p.L = MathF.Min(1, (lit > 0 ? 0.95f : 0.5f) * k + 0.08f); p.Y = ly * 0.35f; p.P = MathF.Max(lp, 0.12f); }
        }, x - rx * 1.4f - 1, cy - ry * 1.4f - 1, x + rx * 1.4f + 1, b + 0.5f);
    }

    /// <summary>
    /// A cliff seen face on, from <paramref name="topY"/> (ragged) down to <paramref name="bottomY"/>, between x0
    /// and x1: level strata lit gold with dark bands under each ledge, fading into the depth below.
    /// </summary>
    public static void FrontWall(Land l, float x0, float x1, float topY, float bottomY, float jag = 2f, float lit = 1f, float fadeDown = 0.7f)
    {
        var C = l.C; var N = l.N;
        float o = l.R.R(0, 100);
        byte m = C.Mat($"frontWall{C.Mats.Count}", WallRamp, Edge.Contour, 5, bg: 1.3f);
        var (ly, lp) = Lit(l, 0.85f);
        var (fl, fy, fp) = l.Far(1f);
        float k = 0.3f + 0.7f * l.Li.K;
        C.Paint((float x, float y, ref Px p) =>
        {
            float t = topY + (N.Fbm(o + x * 0.15f / l.K, 1, 3) - 0.5f) * jag * 2 * l.K;
            if (y < t || y > bottomY) return;
            float s = (y - t) * 0.55f / l.K + (N.Fbm(o + x * 0.05f, y * 0.1f, 2) - 0.5f) * 1.2f;
            float f = s - MathF.Floor(s);
            var (d1, d2, _) = N.Voronoi(o + x * 0.3f / l.K, MathF.Floor(s) * 1.7f);
            float joint = 0.55f + 0.45f * Math.Clamp((d2 - d1) * 6, 0, 1);
            float ledge = f < 0.2f ? 1.3f : f > 0.72f ? 0.25f : 0.8f;
            float down = Math.Clamp((y - t) / MathF.Max(1, bottomY - t), 0, 1);
            float dark = 1 - fadeDown * MathF.Pow(down, 0.6f);
            float lum = (0.35f + 0.4f * N.Fbm(x * 0.5f, y * 0.7f, 2)) * ledge * joint * dark * lit * k * (0.8f + 0.25f * Bands(l, o, x, y)) + 0.03f;
            p.M = m; p.L = lum; p.Y = ly * dark; p.P = MathF.Max(lp, 0.5f * (1 - dark));
            if (y - t < 0.8f) p.L += 0.2f * k;
        }, x0, topY - jag * 2 * l.K - 1, x1, bottomY);
    }

    /// <summary>Footprints in a line to the vanishing point, paired and closing up with distance.</summary>
    public static void Footprints(Land l, float side, int n = 14, float spread = 0.3f)
    {
        var r = l.C.Sub("prints");
        float x0 = l.Vx + side * l.W * spread;
        var (ty, tp) = Shade(l, 0.5f);
        for (int k = 0; k < n; k++)
        {
            float t = MathF.Pow(0.84f, k + 0.5f);
            float y = l.Horizon + (l.H - l.Horizon) * t, x = l.Vx + (x0 - l.Vx) * t + (k % 2 == 0 ? -1 : 1) * 0.7f * t * l.K / 0.75f;
            if (y >= l.H) continue;
            l.C.Stamp((int)x, (int)y, t > 0.5f ? 'o' : t > 0.25f ? '∙' : '.', 0.25f * (0.45f + 0.55f * l.Li.K), ty, tp);
        }
    }

    /// <summary>A sea of cloud filling everything below the horizon, lit on its billows: the view from above it.</summary>
    public static void CloudSea(Land l)
    {
        byte cloud = l.C.Mat("cloud sea", Sky.CloudRamp, Edge.None, 3, bg: 1.6f);
        var (sl, sy, sp) = l.Far(1f);
        float o = l.R.R(0, 100);
        l.C.Paint((float x, float y, ref Px p) =>
        {
            if (y < l.Horizon) return;
            float d = l.DepthAt(y);
            float b = l.N.Fbm(o + x * 0.08f / (0.3f + d), y * 0.5f / (0.3f + d), 4);
            p.M = cloud; p.L = MathF.Min(1, (0.55f + 0.6f * b) * (sl + 0.15f) + 0.1f * l.Li.K); p.Y = sy * (0.5f + b); p.P = sp;
        }, 0, l.Horizon, l.W, l.H);
    }

    /// <summary>
    /// A stone bothy at (x, depth d): its gable end facing the viewer and one long side running back
    /// towards the vanishing point, the face the light is on gold and the other dark, a turf roof, a
    /// door, and a window lit at dusk and night.
    /// </summary>
    public static void Bothy(Land l, float x, float d, float size = 1f)
    {
        var C = l.C; var N = l.N;
        float s = l.Scale(d) * size, w = 7 * s, h = 3.2f * s, roofH = 2.6f * s, b = l.YAt(d);
        float side = x < l.Vx ? 1 : -1;                     // the long side shows towards the vanishing point
        float len = 9 * s * (0.5f + 0.5f * MathF.Min(1, MathF.Abs(l.Vx - x) / (l.W * 0.3f)));
        float x0 = x - w / 2, x1 = x + w / 2, ex = side > 0 ? x1 : x0;    // the corner the side wall leaves from
        float shrink = 0.25f;                                // the far end is lower: it is further
        bool sunLeft = SunLeft(l);
        bool gableLit = sunLeft ? side > 0 : side < 0;
        byte stone = C.Mat($"bothy{C.Mats.Count}", Ramps.Stone, Edge.Contour, 9, bg: 1.2f);
        byte turf = C.Mat($"turf{C.Mats.Count}", Ramps.Thatch, Edge.Contour, 10, bg: 1.1f);
        var (ly, lp) = Lit(l, 0.75f);
        var (dy, dp) = Shade(l, 0.4f);
        float k = 0.3f + 0.7f * l.Li.K, o = l.R.R(0, 100);
        C.Paint((float px, float py, ref Px p) =>
        {
            float tex = N.Fbm(o + px * 0.9f, py * 1.1f, 2);
            // the gable end
            if (px >= x0 && px <= x1 && py <= b)
            {
                float ridge = b - h - roofH * (1 - MathF.Abs(px - x) / (w / 2));
                if (py >= b - h || py >= ridge)
                {
                    bool eave = py < b - h;
                    p.M = stone;
                    p.L = (gableLit ? 0.6f + 0.25f * tex : 0.12f + 0.1f * tex) * k + 0.03f;
                    if (eave && py - ridge < 0.6f) p.L += 0.15f * k;
                    (p.Y, p.P) = gableLit ? (ly, lp) : (dy, dp);
                    return;
                }
            }
            // the long side and its roof, running back
            float t = (px - ex) * side / len;
            if (t < 0 || t > 1) return;
            float sh = 1 - shrink * t;
            float bottom = b - (b - l.Horizon) * 0.08f * t;
            float eaves = bottom - h * sh, ridgeY = eaves - roofH * sh, ridgeShift = side * (w / 2) * (1 - 0.3f * t);
            if (py <= bottom && py >= eaves)
            {
                p.M = stone; p.L = (gableLit ? 0.13f + 0.1f * tex : 0.55f + 0.25f * tex) * k + 0.03f;
                (p.Y, p.P) = gableLit ? (dy, dp) : (ly, lp);
                return;
            }
            // the roof's long slope, from the eaves up to the ridge line that runs back from the gable's apex
            float rx = px - ridgeShift;
            float tr = (rx - x) * side / len;
            if (py < eaves && tr >= -0.02f && tr <= 1)
            {
                float rsh = 1 - shrink * MathF.Max(0, tr);
                float rb = b - (b - l.Horizon) * 0.08f * MathF.Max(0, tr);
                float ridgeAt = rb - (h + roofH) * rsh;
                if (py >= ridgeAt)
                {
                    p.M = turf; p.L = (0.25f + 0.25f * tex + (py - ridgeAt < 0.6f ? 0.2f : 0)) * k + 0.03f;
                    (p.Y, p.P) = l.Li.Tint(0.45f, 0.1f);
                }
            }
        }, MathF.Min(x0, ex - len) - 2, b - h - roofH - 2, MathF.Max(x1, ex + len) + 2, b + 0.5f);
        // the door, dark, and the window, lit when the light goes
        byte dark = C.Mat($"door{C.Mats.Count}", Ramps.Dark, Edge.Contour, 11);
        C.Rect(dark, x - 0.8f * s, b - 2.2f * s, x + 0.8f * s, b, (_, _) => 0.02f, 0, 0.3f);
        bool on = l.Li.Dark || l.Li.Low;
        float wx = x + side * w * 0.28f, wy = b - h * 0.6f;
        C.Stamp((int)wx, (int)wy, '▪', on ? 1f : 0.06f, on ? 1f : 0, 0);
        if (on) C.Glow(wx, wy, 3.5f * l.K, 0.4f, 1, 0);
    }
}
