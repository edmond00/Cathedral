#nullable disable
using System.Linq;
namespace Cathedral.Game.AreaArt;

/// <summary>What stands along one side of a street, as <see cref="SettlementKit.Fronts"/> paints it.</summary>
public enum Front { Houses, Arcade, Wall, Warehouse }

/// <summary>
/// The settlement pictures painted as the crop field is: the street is the field. Its paving runs
/// in courses to the vanishing point and is cut by bands of sun falling between the houses; the
/// fronts either side are hard light against hard shade, their roofs a dark saw-edge on a bright
/// sky; lamps and bollards shrink down the street as the field's fence posts do; and something big
/// stands in the foreground for the viewer to stand behind. Built on <see cref="Town"/>, which
/// owns the perspective (<c>ScreenX</c>, <c>ScreenY</c>, <c>GroundZ</c>).
/// </summary>
public static class SettlementKit
{
    /// <summary>+1 when the light comes from the right of the vanishing point, -1 from the left.</summary>
    public static float SunSide(Town t) => t.L.Sun.x > -50 ? (t.L.Sun.x >= t.Vx ? 1 : -1) : (t.C.Sub("sunside").Chance(0.5f) ? 1 : -1);

    static float Frac(float v) => v - MathF.Floor(v);

    // ── The paving ──

    /// <summary>
    /// The street's paving in perspective: courses across the street, joints running to the
    /// vanishing point and staggered course by course, each sett lit on its face and dark at its
    /// joints. The side nearest the light's wall lies in the houses' shadow, broken by bands of sun
    /// through the gaps (the crop field's wind bands); a gutter, when given, runs down the middle as
    /// a bright line of wet stone. <paramref name="course"/> and <paramref name="width"/> are a
    /// sett's size in world units: small for cobbles, large for flags.
    /// </summary>
    public static byte Setts(Town t, string[] ramp = null, float course = 0.3f, float width = 0.3f, float bright = 1f,
        float gutter = 0f, float shade = 0.45f, float wet = 0f, float yT = 0.4f, Func<float, float, bool> where = null, float from = -1)
    {
        var C = t.C; var N = t.N; var Li = t.Li;
        byte sett = C.Mat($"setts{C.Mats.Count}", ramp ?? new[] { " ", ".", "·", ":", "∙", "o", "O" }, Edge.None, 3, bg: 1.7f);
        byte joint = C.Mat($"joints{C.Mats.Count}", new[] { " ", " ", ".", "·" }, Edge.None, 2, bg: 0.8f);
        byte wetM = C.Mat($"wet{C.Mats.Count}", Ramps.Water, Edge.None, 3, bg: 1.5f);
        float side = SunSide(t);
        float o = t.R.R(0, 100), ph = t.R.R(0, 10);
        float hw = t.HalfWidth;
        var (fl, fy, fp) = t.L.Far(1f);
        bool sun = !Li.Dark;
        float top = from < 0 ? t.Vy : from;
        C.Paint((float x, float y, ref Px p) =>
        {
            if (y <= t.Vy + 0.3f || y < top || (where != null && !where(x, y))) return;
            float Z = t.GroundZ(y), X = (x - t.Vx) * Z / t.F;
            float d = Math.Clamp((y - t.Vy) / MathF.Max(1, t.H - t.Vy), 0, 1);
            // How much of a sett one sub-pixel covers: far off the pattern melts into its average.
            float foot = 0.25f * Z * Z / (t.Eye * t.F);
            float crisp = Math.Clamp(1.4f - foot / course * 1.6f, 0, 1);
            // Lanes of setts along the street, their joints running to the vanishing point as the
            // crop's rows do; the joints across them staggered lane by lane, seen only near.
            float lx = X / width, li = MathF.Floor(lx), fx = lx - li;
            float cz = Z / course + N.H((int)li, 7), ci = MathF.Floor(cz), fc = cz - ci;
            bool isJoint = fx < 0.2f + 0.25f * (1 - crisp) || (crisp > 0.3f && fc < 0.16f);
            float tone = 0.88f + 0.24f * N.H((int)li, (int)ci);
            float face = 0.6f + 0.4f * MathF.Sin(MathF.PI * MathF.Min(1, (fx - 0.2f) / 0.8f));
            float tex = N.Fbm(o + x * 0.9f, y * 1.3f, 2);
            // Light: the shadow of the houses on the light's side, cut by bands of sun between them.
            float edge = hw * (1 - 2 * shade) + hw * 0.9f * Frac(Z / 6.5f + ph + 0.3f * N.Fbm(o + Z * 0.05f, 3, 2));
            float band = 0.8f + 0.3f * MathF.Sin(Z * 0.55f + X * 0.9f + N.Fbm(o + X * 0.2f, Z * 0.1f, 3) * 5);
            bool lit = sun && X * side < edge;
            float light = lit ? 1.15f : 0.62f;
            float lum = (0.2f + 0.65f * MathF.Pow(face * tone * (0.8f + 0.3f * tex), 1.2f) * (crisp + (1 - crisp) * 0.7f)) * light * (sun ? band : 1);
            if (isJoint) lum *= 0.45f;
            lum = lum * bright * (0.3f + 0.7f * Li.K) * (0.75f + 0.4f * d) + 0.025f;
            float ty = lit ? yT * (Li.Low ? 2f : 1f) : yT * 0.25f, tp = lit ? 0f : 0.22f;
            if (lit) ty = MathF.Min(1, ty); else (ty, tp) = Li.Tint(ty, tp);
            byte m = isJoint ? joint : sett;
            // A gutter down the middle, and puddles: wet stone that gives back the sky.
            bool isWet = (gutter > 0 && MathF.Abs(X) < gutter * (0.8f + 0.4f * N.Fbm(o + Z * 0.3f, 1, 2)))
                || (wet > 0 && N.Fbm(o + X * 0.6f, Z * 0.35f, 3) > 1 - wet * 0.5f);
            if (isWet)
            {
                m = wetM;
                float rip = 0.75f + 0.25f * MathF.Sin(Z * 4f + N.Fbm(x * 0.3f, y, 2) * 3);
                lum = fl * (0.7f + 0.25f * (1 - d)) * rip + 0.04f;
                ty = fy; tp = MathF.Max(fp, Li.Dark ? 0.5f : 0.1f);
            }
            float haze = MathF.Pow(1 - d, 5) * 0.55f;
            p.M = m;
            p.L = lum + (fl * 0.8f - lum) * haze;
            p.Y = ty + (fy - ty) * haze;
            p.P = tp + (fp - tp) * haze;
        }, 0, MathF.Max(top, t.Vy), t.W, t.H);
        return sett;
    }

    // ── The fronts ──

    public readonly record struct House(float Z0, float Z1, float H, int Tone, bool Timber, bool Lit, bool Gable, bool Chimney, bool Sign);

    /// <summary>
    /// One side of the street as a run of fronts, painted in hard light and hard shade: the side
    /// that faces the light pale and gold above the line of the opposite roofs' shadow, the other in
    /// shade; timbers, windows and doors in the perspective of the street; a dark band of eaves and a
    /// roof with its chimneys standing against the sky. Lit windows at dusk and night are the gold of
    /// the picture. Returns the houses so a caller can hang things on them.
    /// </summary>
    public static List<House> Fronts(Town t, bool left, Front kind = Front.Houses, float height = 7f, float offset = 0f,
        float zStart = 1.2f, float zEnd = 60f, float lit = 0.5f, float gap = 0.1f, float timber = 0.5f, float signs = 0.25f)
    {
        t.L.BeforeNear();
        var C = t.C; var N = t.N; var Li = t.Li;
        float X = (t.HalfWidth + offset) * (left ? -1 : 1);
        float o = t.R.R(0, 100);
        var hr = C.Sub("fronts" + left + kind);
        var houses = new List<House>();
        float zz = zStart;
        while (zz < zEnd)
        {
            float w = kind == Front.Warehouse ? hr.R(7, 12) : hr.R(3.5f, 7.5f);
            houses.Add(new House(zz, zz + w, height * hr.R(0.72f, 1.25f), hr.I(0, 3), hr.Chance(timber), hr.Chance(lit),
                hr.Chance(kind == Front.Warehouse ? 0.8f : 0.45f), hr.Chance(0.55f), hr.Chance(signs)));
            zz += w + (hr.Chance(gap) ? hr.R(0.6f, 1.8f) : 0);
        }
        string[] wallRamp = kind == Front.Wall ? Ramps.Stone : new[] { " ", " ", ".", "·", ":", "∙", ";", "▒" };
        byte wall = C.Mat($"front{left}{C.Mats.Count}", wallRamp, Edge.None, 4, bg: 1.9f);
        byte roof = C.Mat($"roof{left}{C.Mats.Count}", new[] { " ", ".", "-", "=", "≡", "▬" }, Edge.Contour, 6, bg: 0.8f);
        byte beam = C.Mat($"beam{left}{C.Mats.Count}", new[] { " ", ".", ":", "|", "║" }, Edge.None, 7, bg: 0.6f);
        byte glass = C.Mat($"glass{left}{C.Mats.Count}", new[] { " ", " ", ".", "▪", "■", "█" }, Edge.None, 8, bg: 1.8f);
        byte dark = C.Mat($"opening{left}{C.Mats.Count}", new[] { " ", " ", ".", ":" }, Edge.None, 8, bg: 0.5f);
        float sun = SunSide(t);
        bool facing = left ? sun > 0 : sun < 0;       // the left fronts face right
        bool day = !Li.Dark;
        float shadeH = height * 0.45f;                // how far up the opposite roofs' shadow climbs
        var (fl, fy, fp) = t.L.Far(0.95f);
        float evening = Li.Dark ? 1 : Li.Low ? 0.75f : 0;
        // Not every front stands on the line of the row: some come forward into the street, and the
        // end of one that stands out further than its neighbour is a wall of its own, facing down the
        // street, lit otherwise than the fronts. That return is what tells one house from the next.
        var jr = C.Sub("juts" + left + kind);
        var jut = new float[houses.Count];
        for (int i = 0; i < jut.Length; i++) jut[i] = kind == Front.Wall ? 0 : jr.Chance(0.5f) ? jr.R(0.25f, 0.9f) : 0;
        float ax = MathF.Abs(X);
        float Top(House h, float u) => (h.Gable ? h.H + 2.4f * (1 - MathF.Abs(u - 0.5f) * 2) : h.H + 1.6f)
            + (h.Chimney && MathF.Abs(u - 0.3f) < 0.07f ? 1.3f : 0) + (kind == Front.Wall ? 0.9f : 0);
        C.Paint((float x, float y, ref Px p) =>
        {
            float dx = x - t.Vx;
            if (left ? dx > -0.05f : dx < 0.05f) return;
            float adx = MathF.Abs(dx);
            // The nearest surface on this line of sight: a front, or a return.
            float Z = float.MaxValue, Y = 0, retLat = 0;
            int hi = -1; bool ret = false;
            float zMin = t.F * (ax - 0.9f) / adx, zMax = t.F * ax / adx;   // a front stands at most 0.9 out
            for (int i = 0; i < houses.Count; i++)
            {
                var h = houses[i];
                if (h.Z1 < zMin) continue;
                if (h.Z0 > Z || h.Z0 > zMax) break;
                float zf = t.F * (ax - jut[i]) / adx;
                if (zf >= h.Z0 && zf < h.Z1 && zf < Z && zf >= 0.6f)
                {
                    float yy = t.Eye - (y - t.Vy) * zf / t.F;
                    if (yy >= 0 && yy <= Top(h, (zf - h.Z0) / (h.Z1 - h.Z0))) { Z = zf; Y = yy; hi = i; ret = false; }
                }
                float prev = i > 0 && houses[i - 1].Z1 >= h.Z0 - 0.01f ? jut[i - 1] : 0;
                if (jut[i] > prev && h.Z0 < Z && h.Z0 >= 0.6f)
                {
                    float lat = adx * h.Z0 / t.F;
                    float yy = t.Eye - (y - t.Vy) * h.Z0 / t.F;
                    if (lat >= ax - jut[i] && lat <= ax - prev && yy >= 0 && yy <= h.H + (h.Gable ? 0 : 0.5f) + 0.25f)
                    { Z = h.Z0; Y = yy; hi = i; ret = true; retLat = (lat - (ax - jut[i])) / MathF.Max(0.01f, jut[i] - prev); }
                }
            }
            bool found = hi >= 0;
            if (!found)
            {
                Z = t.F * ax / adx;
                if (Z < 0.6f || Z > zEnd) return;
                Y = t.Eye - (y - t.Vy) * Z / t.F;
                if (Y < 0) return;
            }
            if (Z > zEnd) return;
            float fog = MathF.Pow(Math.Clamp(Z / zEnd, 0, 1), 1.6f) * 0.8f;
            House hs = found ? houses[hi] : default;
            byte m; float lum, ty = 0.05f, tp = 0.05f;
            float sunLine = shadeH * (0.75f + 0.5f * Frac(Z / 5f + o)) ;
            bool inSun = day && facing && Y > sunLine;
            float faceL = inSun ? 0.9f : facing && day ? 0.52f : 0.44f;
            float big = t.F / Z;                           // cells to a world unit here
            if (!found)
            {
                // A gap: the ginnel between two houses, deep in shade.
                if (Y > height * 0.85f) return;
                m = dark; lum = 0.05f + 0.04f * N.Fbm(o + Z, Y, 2);
                goto done;
            }
            if (ret)
            {
                // The end of a front standing forward: square to the street, in the other light from
                // the fronts, its corner picked out in quoins, its foot in the shadow of the street.
                m = wall;
                lum = (facing ? 0.5f : 0.74f) * (0.9f + 0.2f * N.Fbm(o + Y * 0.8f, retLat * 3, 2));
                if (Y > hs.H - 0.2f) lum *= 0.35f;
                bool quoin = retLat < 0.22f && (int)MathF.Floor(Y / 0.45f) % 2 == 0;
                if (quoin) lum *= 1.25f;
                if (big > 3 && Frac(Y / 0.45f) < 0.08f) lum *= 0.6f;
                lum *= 0.8f + 0.2f * MathF.Min(1, Y / 1.2f);
                ty = facing ? 0.1f : 0.35f; tp = facing ? 0.12f : 0.03f;
                goto done;
            }
            float u = (Z - hs.Z0) / (hs.Z1 - hs.Z0);
            float hh = hs.H;
            if (kind == Front.Wall)
            {
                float merlon = Frac(Z * 0.7f);
                if (Y > hh && !(Y < hh + 0.9f && merlon < 0.5f)) return;
                m = wall;
                int course = (int)MathF.Floor(Y / 0.6f);
                float b = Frac((Z + (course & 1) * 0.55f) / 1.1f);
                float jt = Frac(Y / 0.6f) < 0.14f || b < 0.07f ? 0.45f : 1f;
                float tex = N.Fbm(o + Z * 0.8f, Y * 1.2f, 3);
                lum = faceL * (0.7f + 0.45f * tex) * jt * (Y > hh ? 1.1f : 1f);
                ty = inSun ? 0.4f : 0.08f; tp = inSun ? 0.02f : 0.18f;
                // Arrow slits and a lit loophole now and then.
                float slit = Frac(Z / 4.5f + o);
                if (Y > hh * 0.45f && Y < hh * 0.45f + 1.4f && slit > 0.47f && slit < 0.53f)
                {
                    m = dark; lum = 0.04f;
                    if (hs.Lit && evening > 0) { m = glass; lum = 0.9f; ty = 1; tp = 0; }
                }
                goto done;
            }
            float ridge = hs.Gable ? hh + 2.4f * (1 - MathF.Abs(u - 0.5f) * 2) : hh + 1.6f;
            bool chim = hs.Chimney && MathF.Abs(u - 0.3f) < 0.07f;
            if (Y > hh - 0.3f)
            {
                // The roof and the dark eaves under it: the saw-edge against the sky.
                m = roof;
                float tile = hs.Gable ? Frac((Y - hh) / 0.45f) : Frac(Z / 0.5f);
                lum = (0.1f + 0.07f * tile) * (0.5f + 0.5f * Li.K);
                if (Y < hh + 0.15f) lum *= 0.3f;
                if (chim && Y > ridge - 0.3f) { m = dark; lum = 0.08f; }
                ty = 0.25f; tp = 0.15f;
                goto done;
            }
            m = wall;
            float tone = 0.88f + 0.12f * hs.Tone;
            float wtex = N.Fbm(o + Z * 0.6f, Y * 0.8f, 3);
            lum = faceL * tone * (0.92f + 0.14f * wtex);
            ty = inSun ? 0.45f : 0.1f; tp = inSun ? 0.02f : 0.12f;
            // What the front is built of, seen as near as it is: ashlar in courses, plaster with
            // the stone showing where it has fallen, or brick. Each block its own tone.
            {
                int mat = hs.Tone;
                if (mat == 1 && N.Fbm(o * 1.7f + Z * 0.9f, Y * 0.7f, 3) > 0.66f) mat = 0;
                float ch = mat == 2 ? 0.24f : 0.55f, cl = mat == 2 ? 0.52f : 1.15f;
                if (mat != 1 && big * ch > 1.6f)
                {
                    int course = (int)MathF.Floor(Y / ch);
                    float b = (Z + (course & 1) * cl * 0.5f) / cl;
                    bool joint = Frac(Y / ch) < MathF.Max(0.08f, 0.6f / (big * ch)) || Frac(b) < MathF.Max(0.05f, 0.5f / (big * cl));
                    lum *= joint ? 0.55f : 0.86f + 0.28f * N.H(course, (int)MathF.Floor(b) + 31 * hs.Tone);
                }
                else if (mat == 1) lum *= 0.84f + 0.32f * wtex;
                // a plinth of darker stone, grime at the foot, the shade under the eaves
                if (Y < 0.65f) lum *= 0.72f;
                lum *= 0.82f + 0.18f * MathF.Min(1, Y / 1.6f);
                lum *= 0.5f + 0.5f * Math.Clamp((hh - 0.3f - Y) / 0.8f, 0, 1);
            }
            bool detail = Z < 20 && big < 30;
            float storey = Y / 2.7f, sf = Frac(storey);
            float bays = MathF.Max(1, MathF.Round((hs.Z1 - hs.Z0) / 2.8f));
            float bay = u * bays, bf = Frac(bay);
            int bi = (int)bay, si = (int)storey;
            if (kind == Front.Arcade && storey < 1.2f)
            {
                // Arches on the ground storey: the walk behind them in deep shade.
                float a = (bf - 0.5f) / 0.36f;
                bool open = MathF.Abs(a) < 1 && Y < 2.1f + 0.9f * MathF.Sqrt(MathF.Max(0, 1 - a * a));
                if (open) { m = dark; lum = 0.05f + 0.05f * (1 - MathF.Abs(a)); goto done; }
                lum *= 1.08f;
                goto done;
            }
            bool isDoor = detail && si == 0 && bi == 0 && bf > 0.25f && bf < 0.75f && Y < 2.1f;
            bool isWin = detail && !isDoor && sf > 0.38f && sf < 0.8f && bf > 0.34f && bf < 0.66f && (kind != Front.Warehouse || si > 0);
            if (kind == Front.Warehouse && si == 0 && bf > 0.2f && bf < 0.8f && Y < 2.4f) isDoor = detail;
            if (isDoor) { m = dark; lum = 0.05f; ty = 0.2f; }
            else if (isWin)
            {
                bool on = hs.Lit && evening > 0 && N.H(bi + si * 7, (int)(hs.Z0 * 3)) > (Li.Dark ? 0.15f : 0.35f);
                float wx = (bf - 0.34f) / 0.32f, wy = (sf - 0.38f) / 0.42f;
                float rim = 0.09f * MathF.Max(1, big / 4);
                bool frame = big > 3.5f && (wx < rim || wx > 1 - rim || wy < rim * 1.4f || wy > 1 - rim * 1.4f);
                bool mull = big > 2.2f && (MathF.Abs(wx - 0.5f) < rim * 0.6f || MathF.Abs(wy - 0.45f) < rim * 0.7f);
                if (frame) { m = beam; lum = faceL * 0.55f; ty = 0.3f; }
                else if (on) { m = glass; lum = mull ? 0.3f : 0.95f; ty = 1; tp = 0; }
                else
                {
                    // Glass that gives back a little sky, darker toward its foot; a hole at night.
                    m = dark; lum = mull ? 0.05f : 0.08f + (day ? 0.22f * fl * (1 - wy) : 0.02f);
                }
            }
            else if (detail && hs.Timber && (bf < 0.07f || sf < 0.06f || (MathF.Abs(Frac(bay * 2 + storey) - 0.5f) < 0.04f && sf > 0.3f)))
            {
                m = beam; lum = 0.07f; ty = 0.25f; tp = 0.08f;
            }
            else if (sf > 0.94f || sf < 0.02f) lum *= 0.6f;     // a string course between storeys
            else if (detail && kind != Front.Warehouse && sf > 0.33f && sf <= 0.38f && bf > 0.31f && bf < 0.69f && si > 0)
            { lum = MathF.Min(1, lum * 1.3f); }                 // a sill, catching the light
            else if (detail && sf > 0.38f && sf < 0.8f && ((bf > 0.2f && bf <= 0.34f) || (bf >= 0.66f && bf < 0.8f))
                && N.H(bi + 3, (int)(hs.Z0 * 5) + si) > 0.55f && !(si == 0 && bi == 0))
            { m = beam; lum = faceL * 0.4f * (Frac(Y * 3.5f) < 0.2f ? 0.6f : 1f); ty = 0.3f; tp = 0.08f; }   // shutters
            done:
            lum = lum * (0.35f + 0.65f * Li.K) + 0.02f;
            p.M = m; p.L = lum + (fl * 0.85f - lum) * fog;
            if (m == wall && inSun) { ty = Li.Low ? 0.9f : 0.5f; tp = 0; ty += (fy - ty) * fog; }
            else if (m != glass) { (ty, tp) = Li.Tint(ty, tp); ty += (fy - ty) * fog; tp = MathF.Max(tp, fp * fog); }
            p.Y = ty; p.P = tp;
        }, left ? 0 : t.Vx, 0, left ? t.Vx : t.W, t.H);
        // Lit windows breathe a little light into the street.
        if (evening > 0)
            foreach (var hs in houses.Where(h => h.Lit && h.Z0 < 16))
            {
                float z = (hs.Z0 + hs.Z1) / 2;
                C.Glow(t.ScreenX(X, z), t.ScreenY(3.5f, z), 5 * t.K / MathF.Max(1, z * 0.18f), 0.12f * evening, 1, 0);
            }
        return houses;
    }

    /// <summary>Signs hung out from the fronts on brackets: a board seen edge-on, here and there a
    /// purple one.</summary>
    public static void Signs(Town t, bool left, List<House> houses)
    {
        float X = t.HalfWidth * (left ? -1 : 1);
        byte m = t.C.Mat($"sign{left}{t.C.Mats.Count}", new[] { " ", ".", ":", "▒", "▓", "█" }, Edge.Contour, 9);
        var r = t.C.Sub("signs" + left);
        foreach (var h in houses.Where(h => h.Sign && h.Z0 < 18))
        {
            float z = h.Z0 + 0.6f, x0 = t.ScreenX(X, z), x1 = t.ScreenX(X * 0.78f, z);
            float yb = t.ScreenY(3.1f, z), ys = t.ScreenY(2.2f, z);
            bool purple = r.Chance(0.4f);
            float l = 0.2f * t.Li.K + 0.06f;
            t.C.Line(m, x0, yb, x1, yb, MathF.Max(0.35f, 0.6f * t.F / z / 10), 0.1f, 0.1f, 0.1f);
            var (ty, tp) = t.Li.Tint(purple ? 0.05f : 0.5f, purple ? 0.85f : 0.05f);
            t.C.Rect(m, MathF.Min(x0, x1) + MathF.Abs(x1 - x0) * 0.25f, yb, MathF.Max(x0, x1) - MathF.Abs(x1 - x0) * 0.1f, ys, (_, _) => l + (purple ? 0.15f : 0.2f), ty, tp);
        }
    }

    // ── What closes the street ──

    /// <summary>
    /// A tower at the end of the street, dark against the bright sky where the street meets it: a
    /// church's spire, a keep's square top or a gate tower, by <paramref name="kind"/> (0 spire,
    /// 1 square with battlements, 2 a dome). A window in it is lit at dusk and night.
    /// </summary>
    public static void Tower(Town t, float X, float z, float width, float height, int kind)
    {
        t.L.BeforeNear();
        var C = t.C; var Li = t.Li;
        byte m = C.Mat($"tower{C.Mats.Count}", new[] { " ", ".", ":", "∙", "▒" }, Edge.Contour, 3, bg: 0.7f);
        var (fl, fy, fp) = t.L.Far(1f);
        float x0 = t.ScreenX(X - width / 2, z), x1 = t.ScreenX(X + width / 2, z);
        float yb = t.ScreenY(0, z), yt = t.ScreenY(height, z);
        float spire = kind == 0 ? (yb - yt) * 0.7f : kind == 2 ? (x1 - x0) * 0.5f : 0;
        float cx = (x0 + x1) / 2, w2 = (x1 - x0) / 2;
        float o = t.R.R(0, 100);
        float nightP = Li.Dark ? 0.55f : 0.12f;
        C.Paint((float x, float y, ref Px p) =>
        {
            float a = MathF.Abs(x - cx) / w2;
            bool body = a < 1 && y > yt;
            bool top = kind switch
            {
                0 => y > yt - spire * (1 - a / 0.8f) && a < 0.8f,
                2 => y > yt - spire * MathF.Sqrt(MathF.Max(0, 1 - a * a)),
                _ => a < 1.08f && y > yt - (yb - yt) * 0.06f && Frac((x - x0) / (w2 * 0.5f)) < 0.5f,
            };
            if (!body && !top) return;
            p.M = m; p.L = fl * 0.3f + 0.03f + 0.04f * t.N.Fbm(o + x, y, 2);
            p.Y = fy * 0.3f; p.P = MathF.Max(fp * 0.6f, nightP);
            // A belfry opening near the top.
            if (body && a < 0.25f && y > yt + (yb - yt) * 0.08f && y < yt + (yb - yt) * 0.2f) p.L *= 0.4f;
        }, x0 - 1, yt - spire - 1, x1 + 1, yb);
        if (Li.Dark || Li.Low)
        {
            float wy = yt + (yb - yt) * 0.32f;
            C.Glow(cx, wy, MathF.Max(1.5f, w2), 0.3f, 1, 0);
            C.Stamp((int)cx, (int)wy, '▪', 1f, 1, 0);
        }
    }

    /// <summary>
    /// The far end of the street, or the far side of a square: a row of fronts seen face-on at
    /// depth <paramref name="z"/>, its roofs and chimneys a dark saw-edge against the sky and its
    /// windows lit in the evening.
    /// </summary>
    public static void Skyline(Town t, float z, float height = 7, float width = 30, float bright = 0.35f, bool wall = false, bool sunlit = false)
    {
        t.L.BeforeNear();
        var C = t.C; var Li = t.Li; var N = t.N;
        byte m = C.Mat($"skyline{C.Mats.Count}", wall ? Ramps.Stone : new[] { " ", ".", "·", ":", "∙", "▒" }, Edge.Contour, 3, bg: 0.8f);
        byte win = C.Mat($"skywin{C.Mats.Count}", new[] { " ", ".", "▪", "■" }, Edge.None, 4, bg: 1.6f);
        var (fl, fy, fp) = t.L.Far(1f);
        var r = C.Sub("skyline" + z);
        var cuts = new List<(float X, float h, bool gable, bool chim)>();
        for (float X = -width; X < width;)
        {
            float w = r.R(2.5f, 5.5f);
            cuts.Add((X + w, height * r.R(0.7f, 1.3f), r.Chance(0.5f), r.Chance(0.5f)));
            X += w;
        }
        float x0 = t.ScreenX(-width, z), x1 = t.ScreenX(width, z), yb = t.ScreenY(0, z);
        float nightP = Li.Dark ? 0.55f : 0.1f;
        float evening = Li.Dark ? 1 : Li.Low ? 0.7f : 0;
        float o = t.R.R(0, 100);
        C.Paint((float x, float y, ref Px p) =>
        {
            float X = (x - t.Vx) * z / t.F, Y = t.Eye - (y - t.Vy) * z / t.F;
            int i = 0; float start = -width;
            while (i < cuts.Count - 1 && X > cuts[i].X) { start = cuts[i].X; i++; }
            var c = cuts[i];
            float u = (X - start) / MathF.Max(0.1f, c.X - start);
            float top = c.h + (c.gable && !wall ? 2f * (1 - MathF.Abs(u - 0.5f) * 2) : 0);
            if (wall && Frac(X * 0.8f) < 0.5f) top += 0.8f;
            bool chim = !wall && c.chim && MathF.Abs(u - 0.7f) < 0.08f && Y < top + 1.2f;
            if (Y > top && !chim) return;
            p.M = m; p.L = fl * bright + 0.04f * N.Fbm(o + x, y, 2) + (Y < c.h ? 0.04f : 0);
            p.Y = fy * 0.4f; p.P = MathF.Max(fp * 0.6f, nightP);
            if (sunlit && !Li.Dark && Y < c.h) { p.L = 0.85f * (0.4f + 0.6f * Li.K) + 0.06f * N.Fbm(o + x, y, 2); p.Y = Li.Low ? 0.95f : 0.5f; p.P = 0; }
            float sf = Frac(Y / 2.6f), bf = Frac(X / 1.6f);
            if (!wall && Y < c.h - 0.5f && sf > 0.35f && sf < 0.75f && bf > 0.35f && bf < 0.65f)
            {
                bool on = evening > 0 && N.H((int)MathF.Floor(X / 1.6f), (int)(Y / 2.6f) + (int)(z * 13)) > 0.55f;
                if (on) { p.M = win; p.L = 0.85f; p.Y = 1; p.P = 0; }
                else p.L *= 0.6f;
            }
        }, x0, t.ScreenY(height * 1.3f + 2.5f, z) - 1, x1, yb + 0.2f);
    }

    // ── Things down the street, and the foreground ──

    /// <summary>
    /// Lamps on posts down one side of the street, closing up with distance as the crop field's
    /// fence posts do: the line the eye runs down. Dark iron by day; lit at dusk and night, each
    /// throwing a pool of gold on the stones under it.
    /// </summary>
    public static void Lamps(Town t, float X, float z0 = 3f, float step = 5f, int n = 6, float height = 3.4f, bool torches = false)
    {
        var C = t.C; var Li = t.Li;
        byte post = C.Mat($"lamppost{C.Mats.Count}", new[] { "." }, Edge.Linear, 9);
        bool on = Li.Dark || Li.Low;
        for (int i = 0; i < n; i++)
        {
            float z = z0 + step * i;
            float x = t.ScreenX(X, z), yb = t.ScreenY(0, z), yt = t.ScreenY(height, z);
            if (x < -2 || x > t.W + 2) continue;
            float w = MathF.Max(0.35f, 0.18f * t.F / z);
            if (!torches) C.Line(post, x, yb, x, yt, w, on ? 0.3f : 0.1f, 0.2f, 0.1f);
            if (on)
            {
                C.Glow(x, yt, MathF.Max(2.2f, 8f * t.F / z / 8), 0.6f, 1, 0);
                C.Glow(x, yb, MathF.Max(2f, 14f * t.F / z / 8), 0.4f, 0.9f, 0, 2.2f);
            }
            float s = t.F / z;
            if (s > 7) C.StampText((int)x - 1, (int)yt, on ? "[♦]" : "[◊]", on ? 1f : 0.35f, on ? 1 : 0.2f, on ? 0 : 0.2f);
            else C.Stamp((int)x, (int)yt, on ? '♦' : '◊', on ? 1f : 0.3f, on ? 1 : 0.2f, 0.1f);
        }
    }

    /// <summary>Bollards along an edge, shrinking down it: a quay's edge, a square's kerb.</summary>
    public static void Bollards(Town t, float X, float z0 = 2.5f, float step = 3.5f, int n = 8, float height = 0.8f)
    {
        var C = t.C; var Li = t.Li;
        byte m = C.Mat($"bollard{C.Mats.Count}", new[] { " ", ".", ":", "▒", "█" }, Edge.Contour, 9);
        for (int i = 0; i < n; i++)
        {
            float z = z0 + step * i;
            float x = t.ScreenX(X, z), yb = t.ScreenY(0, z), yt = t.ScreenY(height, z);
            float w = MathF.Max(0.4f, 0.35f * t.F / z);
            C.Rect(m, x - w / 2, yt, x + w / 2, yb, (xx, yy) => (xx < x ? 0.35f : 0.12f) * Li.K + 0.05f, Li.Tint(0.15f, 0.1f).y, Li.Tint(0.15f, 0.1f).p);
            C.Ellipse(m, x, yt, w * 0.7f, MathF.Max(0.3f, w * 0.3f), (xx, yy) => 0.4f * Li.K + 0.06f, Li.Tint(0.15f, 0.1f).y, Li.Tint(0.15f, 0.1f).p);
        }
    }

    /// <summary>A cartwheel leaning in the near corner, as big as the viewer would see it standing
    /// beside it: rim, spokes and hub, painted, lit on its upper edge.</summary>
    public static void Wheel(Town t, float fx, float size = 1f)
    {
        var C = t.C; var Li = t.Li;
        byte m = C.Mat($"wheel{C.Mats.Count}", new[] { " ", ".", ":", "=", "▒", "█" }, Edge.Contour, 12);
        float r = 7.5f * size * t.K / 0.75f, cx = t.W * fx;
        float ry = r * 0.62f, cy = t.H - ry * 0.95f;
        var (ty, tp) = Li.Tint(0.45f, 0.08f);
        C.Paint((float x, float y, ref Px p) =>
        {
            float u = (x - cx) / r, v = (y - cy) / ry, d = MathF.Sqrt(u * u + v * v);
            if (d > 1) return;
            float ang = MathF.Atan2(v, u);
            bool rim = d > 0.82f, hub = d < 0.16f;
            bool spoke = MathF.Abs(Frac(ang / MathF.Tau * 10) - 0.5f) > 0.43f && d > 0.1f;
            if (!rim && !hub && !spoke) return;
            float top = 0.5f - 0.5f * v;
            p.M = m; p.L = (0.12f + 0.55f * top * (rim ? 1 : 0.7f)) * (0.35f + 0.65f * Li.K) + 0.03f;
            p.Y = ty; p.P = tp;
        }, cx - r - 1, cy - ry - 1, cx + r + 1, cy + ry + 1);
    }

    /// <summary>Barrels stood in the near foreground at fraction <paramref name="fx"/>: staves lit on
    /// one side, dark hoops.</summary>
    public static void Barrels(Town t, float fx, int n = 2, float size = 1f, float d = 1f)
    {
        var C = t.C; var Li = t.Li;
        byte m = C.Mat($"barrel{C.Mats.Count}", new[] { " ", ".", ":", "|", "‖", "█" }, Edge.None, 11, bg: 1.4f);
        byte hoop = C.Mat($"hoop{C.Mats.Count}", new[] { " ", " ", "-", "=", "═" }, Edge.None, 12, bg: 0.6f);
        byte lid = C.Mat($"lid{C.Mats.Count}", new[] { " ", ".", "-", "=", "≡" }, Edge.Contour, 12, bg: 1.2f);
        float side = SunSide(t);
        bool lit = !Li.Dark;
        float bw = 5f * size * t.K / 0.75f * (0.5f + 0.5f * d), bh = 6f * size * t.K / 0.75f * (0.5f + 0.5f * d);
        float yb = t.Vy + (t.H + 0.3f - t.Vy) * d;
        for (int i = 0; i < n; i++)
        {
            float cx = t.W * fx + (i - (n - 1) / 2f) * bw * 1.08f, top = yb - bh * (i % 2 == 0 ? 1 : 0.9f);
            float rx = bw / 2, ry = MathF.Max(0.6f, bw * 0.16f);
            C.Paint((float x, float y, ref Px p) =>
            {
                float u = (x - cx) / rx;
                float v = (y - top) / (yb - top);
                float bulge = 1 - 0.14f * MathF.Pow(2 * v - 1, 2);
                if (MathF.Abs(u) > bulge || y < top) return;
                bool isHoop = MathF.Abs(v - 0.18f) < 0.05f || MathF.Abs(v - 0.82f) < 0.05f;
                float shade = 0.5f + 0.5f * (u / bulge) * side;
                float stave = 0.7f + 0.3f * MathF.Abs(MathF.Cos(MathF.Asin(Math.Clamp(u / bulge, -1, 1)) * 4));
                p.M = isHoop ? hoop : m;
                p.L = (isHoop ? 0.12f : 0.08f + 0.7f * shade * shade * stave) * (0.35f + 0.65f * Li.K) + 0.03f;
                p.Y = lit ? (Li.Low ? 0.8f : 0.45f) : 0.2f; p.P = lit ? 0f : 0.5f;
            }, cx - rx - 1, top - 1, cx + rx + 1, yb);
            C.Ellipse(lid, cx, top, rx, ry, (_, _) => (0.45f + 0.2f * (1 - side)) * (0.35f + 0.65f * Li.K) + 0.05f, lit ? 0.5f : 0.2f, lit ? 0f : 0.45f);
        }
    }

    /// <summary>A post in the near foreground, a rope hung from it: a hitching post, a mooring
    /// post, the end of a rail.</summary>
    public static void Post(Town t, float fx, float size = 1f, bool rope = true)
    {
        var C = t.C; var Li = t.Li;
        byte m = C.Mat($"post{C.Mats.Count}", new[] { " ", ".", ":", "|", "‖", "█" }, Edge.Contour, 12);
        byte rp = C.Mat($"rope{C.Mats.Count}", new[] { "~" }, Edge.Linear, 13);
        float side = SunSide(t);
        float w = 2.2f * size * t.K / 0.75f, cx = t.W * fx, top = t.H * 0.42f;
        var (ty, tp) = Li.Tint(0.45f, 0.08f);
        C.Paint((float x, float y, ref Px p) =>
        {
            float u = (x - cx) / (w / 2);
            if (MathF.Abs(u) > 1 || y < top + MathF.Abs(u) * 0.6f) return;
            float lit = 0.5f + 0.5f * u * side;
            p.M = m; p.L = (0.08f + 0.5f * lit * lit) * (0.35f + 0.65f * Li.K) + 0.03f; p.Y = ty; p.P = tp;
        }, cx - w, top - 1, cx + w, t.H);
        if (rope)
            C.Curve(rp, cx, top + 2.5f, cx + (cx < t.W / 2 ? 9 : -9) * t.K, top + 6, cx + (cx < t.W / 2 ? 16 : -16) * t.K, t.H, 0.5f, 0.5f, 0.35f * Li.K + 0.06f, 0.4f, 0.05f);
    }

    // ── People and stalls ──

    /// <summary>A person standing at (X, Z), painted at their height in the street's perspective:
    /// a dark figure with its lit side toward the light, so a crowd reads as people at any depth.</summary>
    public static void Figure(Town t, float X, float Z, float tall = 1.7f, float bright = 1f, float p = 0f)
    {
        var C = t.C; var Li = t.Li;
        byte m = C.Mat($"figure{C.Mats.Count}", new[] { " ", ".", ":", "|", "▌", "█" }, Edge.Contour, 10, bg: 0.8f);
        float x = t.ScreenX(X, Z), yb = t.ScreenY(0, Z), yt = t.ScreenY(tall, Z);
        float h = yb - yt, w = MathF.Max(0.45f, h * 0.3f);
        if (h < 5.5f)
        {
            // Small and far: a figure as the other kits draw one, on its own dark ground.
            var rows = h < 2.6f ? new[] { "o", "^" } : new[] { "o", "|", "^" };
            var (sy, sp) = (Li.Dark ? 0.2f : Li.Low ? 0.6f : 0.25f, p > 0 ? 0.8f : Li.Dark ? 0.45f : 0f);
            t.L.Sprite(x, t.L.DepthAt(yb - 0.5f), rows, Li.Dark ? 0.45f : 0.85f, sy, sp);
            return;
        }
        float side = SunSide(t);
        var (ty, tp) = Li.Tint(0.3f, p);
        C.Paint((float xx, float yy, ref Px px) =>
        {
            float v = (yy - yt) / h, u = (xx - x) / w;
            bool head = v < 0.2f && (u * u * 4 + (v - 0.1f) * (v - 0.1f) * 100 < 1);
            float half = v < 0.2f ? 0 : v < 0.65f ? 0.5f + 0.15f * (v - 0.2f) : 0.62f - 0.2f * (v - 0.65f);
            if (!head && MathF.Abs(u) > half) return;
            float lit = Math.Clamp(0.5f + 0.8f * u * side, 0, 1);
            px.M = m; px.L = (0.06f + 0.35f * lit * (Li.Dark ? 0.4f : 1f)) * bright + 0.02f; px.Y = ty; px.P = tp;
        }, x - w - 1, yt - 1, x + w + 1, yb);
    }

    /// <summary>A crowd: <paramref name="n"/> people between the depths, nearer ones larger.</summary>
    public static void Crowd(Town t, int n, float x0, float x1, float z0, float z1, float purple = 0.2f)
    {
        var r = t.C.Sub("crowd" + n + x0);
        var spots = Enumerable.Range(0, n).Select(_ => (X: r.R(x0, x1), Z: r.R(z0, z1), p: r.Chance(purple))).OrderByDescending(s => s.Z).ToList();
        foreach (var s in spots) Figure(t, s.X, s.Z, 1.7f * r.R(0.9f, 1.1f), 1f, s.p ? 0.8f : 0f);
    }

    /// <summary>
    /// A market stall facing down the street at (X, Z): a counter, two posts and an awning of
    /// striped cloth, the stripes gold and purple, its scalloped edge throwing a shadow on the
    /// counter. The awning is the colour of a market.
    /// </summary>
    public static void Stall(Town t, float X, float Z, float w = 2.6f, float depth = 1.8f, bool purple = true)
    {
        var C = t.C; var Li = t.Li; var N = t.N;
        byte cloth = C.Mat($"awning{C.Mats.Count}", new[] { " ", ".", "-", "=", "≡", "▬" }, Edge.Contour, 9, bg: 1.7f);
        byte under = C.Mat($"underawning{C.Mats.Count}", new[] { " ", " ", ".", ":" }, Edge.None, 8, bg: 0.6f);
        byte wood = C.Mat($"counter{C.Mats.Count}", new[] { " ", ".", ":", "=", "▒" }, Edge.Contour, 8, bg: 1.1f);
        byte goods = C.Mat($"goods{C.Mats.Count}", new[] { " ", ".", "o", "ø", "@", "@" }, Edge.None, 9, bg: 1.4f);
        float zf = Z, zb = Z + depth, x0 = X - w / 2, x1 = X + w / 2;
        bool day = !Li.Dark;
        float yLow = 2.2f, yHigh = 2.8f, valance = 0.45f;
        float slope = (yHigh - yLow) / depth;
        float sw = w / 5f;
        float ox = t.R.R(0, 10);
        var (fl, fy, fp) = t.L.Far(1f);
        float sxa = t.ScreenX(x0, zf), sxb = t.ScreenX(x1, zf);
        float top = MathF.Min(t.ScreenY(yHigh, zb), t.ScreenY(yHigh, zf)) - 1, bot = t.ScreenY(0, zf) + 0.5f;
        float left = MathF.Min(sxa, t.ScreenX(x0, zb)) - 1, right = MathF.Max(sxb, t.ScreenX(x1, zb)) + 1;
        float lumK = 0.35f + 0.65f * Li.K;
        C.Paint((float x, float y, ref Px p) =>
        {
            // The front plane at zf: counter, goods, posts, the valance hanging from the awning.
            float Xf = (x - t.Vx) * zf / t.F, Yf = t.Eye - (y - t.Vy) * zf / t.F;
            bool inW = Xf > x0 && Xf < x1;
            float scal = 0.12f * MathF.Abs(MathF.Sin((Xf - x0) / sw * MathF.PI));
            if (inW && Yf > yLow - valance + scal && Yf < yLow)
            {
                bool stripe = Frac((Xf - x0) / sw) < 0.5f;
                p.M = cloth; p.L = (stripe ? (day ? 0.85f : 0.4f) : 0.3f) * lumK + 0.04f;
                p.Y = stripe ? (Li.Low || Li.Dark ? 0.95f : 0.75f) : 0.08f; p.P = stripe ? 0f : purple ? 0.9f : 0.3f;
                return;
            }
            // The awning's slope, seen from below (its shade) or from above (its stripes).
            float den = (y - t.Vy) / t.F + slope;
            if (MathF.Abs(den) > 1e-4f)
            {
                float Za = (t.Eye - yLow + slope * zf) / den;
                float Xa = (x - t.Vx) * Za / t.F;
                if (Za >= zf && Za <= zb && Xa > x0 && Xa < x1)
                {
                    bool above = t.Eye > yLow + slope * (Za - zf);
                    if (above)
                    {
                        bool stripe = Frac((Xa - x0) / sw) < 0.5f;
                        float sh = 0.85f + 0.15f * MathF.Sin((Za - zf) * 6);
                        p.M = cloth; p.L = (stripe ? (day ? 0.8f : 0.35f) : 0.28f) * sh * lumK + 0.04f;
                        p.Y = stripe ? (Li.Low || Li.Dark ? 0.95f : 0.75f) : 0.08f; p.P = stripe ? 0f : purple ? 0.9f : 0.3f;
                    }
                    else { p.M = under; p.L = 0.07f * lumK + 0.02f; p.Y = 0.2f; p.P = purple ? 0.4f : 0.15f; }
                    return;
                }
            }
            if (!inW) return;
            bool post = Xf - x0 < 0.12f || x1 - Xf < 0.12f;
            if (post && Yf > 0 && Yf < yLow) { p.M = wood; p.L = 0.1f * lumK + 0.02f; p.Y = 0.25f; p.P = 0.1f; return; }
            if (Yf > 0.9f && Yf < 1.25f + 0.12f * MathF.Sin(Xf * 7 + ox))
            {
                float g = N.H((int)(Xf * 6 + ox * 10), (int)(Yf * 8));
                p.M = goods; p.L = (0.3f + 0.55f * g) * (day ? 1 : 0.5f) * lumK + 0.04f;
                p.Y = day ? (g > 0.6f ? 0.8f : 0.45f) : 0.3f; p.P = g < 0.2f ? 0.7f : day ? 0 : 0.4f;
                return;
            }
            if (Yf >= 0 && Yf <= 0.9f)
            {
                float plank = Frac(Yf / 0.3f) < 0.15f ? 0.5f : 1f;
                p.M = wood; p.L = (0.22f + 0.1f * N.Fbm(x, y * 2, 2)) * plank * lumK + 0.03f; p.Y = 0.35f; p.P = day ? 0.05f : 0.4f;
            }
        }, left, top, right, bot);
        if (Li.Dark || Li.Low) C.Glow((sxa + sxb) / 2, t.ScreenY(1.1f, zf), MathF.Max(2, (sxb - sxa) * 0.6f), Li.Dark ? 0.35f : 0.2f, 1, 0);
    }

    // ── Water ──

    /// <summary>
    /// Water on one side of the street beyond the edge at lateral <paramref name="edgeX"/>, down to
    /// a level <paramref name="drop"/> below it, giving back what stands above it as the crop gives
    /// back the wind: everything already painted is mirrored about the far bank's foot (or the
    /// horizon, on open water), broken into ripples, darker, and the lit windows and lamps run down
    /// it as streaks of gold. <paramref name="farX"/> is the far bank's lateral offset, or 0 for none.
    /// </summary>
    public static void Water(Town t, int side, float edgeX, float drop = 1.2f, float farX = 0f, bool coping = true)
    {
        t.L.BeforeNear();
        var C = t.C; var Li = t.Li; var N = t.N;
        byte wm = C.Mat($"canal{C.Mats.Count}", new[] { " ", " ", "-", "~", "≈", "═" }, Edge.None, 3, bg: 1.6f);
        byte cop = C.Mat($"coping{C.Mats.Count}", new[] { " ", ".", "-", "=", "▬" }, Edge.Contour, 6, bg: 1.3f);
        float o = t.R.R(0, 100);
        int PW = C.PW;
        var src = (Px[])C.Px.Clone();
        float S = Canvas.S;
        C.Paint((float x, float y, ref Px p) =>
        {
            float dx = (x - t.Vx) * side;
            if (dx <= 0.05f || y <= t.Vy) return;
            float zEdge = t.F * edgeX / dx;
            float yEdge = t.ScreenY(0, zEdge);
            if (y > yEdge) return;
            float yMirror;
            if (farX > 0)
            {
                float zFar = t.F * farX / dx;
                float yFoot = t.ScreenY(-drop, zFar);
                if (y < yFoot) return;
                yMirror = yFoot - (y - yFoot) * 0.9f;
            }
            else yMirror = t.Vy - (y - t.Vy) * 0.9f;
            // Ripples: rows of swell, finer toward the far side, shifting the reflection sideways.
            float Zw = (t.Eye + drop) * t.F / MathF.Max(0.2f, y - t.Vy);
            float swell = MathF.Sin(Zw * 3.1f + N.Fbm(o + x * 0.15f, Zw * 0.4f, 2) * 6);
            float sx = x + swell * 0.6f;
            int ix = Math.Clamp((int)(sx * S), 0, PW - 1), iy = Math.Clamp((int)(yMirror * S), 0, C.PH - 1);
            var q = src[iy * PW + ix];
            float br = 0.55f + 0.25f * swell;
            p.M = wm;
            p.L = q.L * br * 0.85f + 0.03f;
            p.Y = q.Y; p.P = MathF.Max(q.P, Li.Dark ? 0.55f : 0.25f) * (q.Y > 0.8f ? 0.3f : 1f);
            if (coping && y > yEdge - MathF.Max(0.3f, 0.35f * t.F / zEdge * 0.35f))
            {
                p.M = cop; p.L = (Li.Dark ? 0.25f : 0.75f) * (0.4f + 0.6f * Li.K); p.Y = Li.Low ? 0.7f : 0.25f; p.P = Li.Dark ? 0.4f : 0.05f;
            }
        }, side < 0 ? 0 : t.Vx, t.Vy, side < 0 ? t.Vx : t.W, t.H);
    }

    /// <summary>Masts standing up from the water at lateral X, depths z: dark poles with a yard
    /// across and the stays running down, against the sky.</summary>
    public static void Masts(Town t, float X, float z0, float step, int n, float tall = 9f)
    {
        var C = t.C; var Li = t.Li;
        byte m = C.Mat($"mast{C.Mats.Count}", new[] { "." }, Edge.Linear, 8);
        byte hull = C.Mat($"hull{C.Mats.Count}", new[] { " ", ".", ":", "=", "▒" }, Edge.Contour, 7, bg: 0.7f);
        var r = C.Sub("masts" + X);
        var (fl, fy, fp) = t.L.Far(1f);
        for (int i = 0; i < n; i++)
        {
            float z = z0 + step * i + r.R(-0.5f, 0.5f), Xi = X + r.R(-0.6f, 0.6f);
            float h = tall * r.R(0.8f, 1.15f);
            float x = t.ScreenX(Xi, z), yb = t.ScreenY(-0.6f, z), yt = t.ScreenY(h, z);
            float l = fl * 0.25f + 0.03f;
            float w = MathF.Max(0.35f, 0.15f * t.F / z);
            C.Line(m, x, yb, x, yt, w, l, 0.1f, 0.2f);
            float ya = t.ScreenY(h * 0.72f, z), half = 1.6f * t.F / z;
            C.Line(m, x - half, ya, x + half, ya, MathF.Max(0.3f, w * 0.8f), l, 0.1f, 0.2f);
            C.Line(m, x, yt, t.ScreenX(Xi + 2.5f, z), t.ScreenY(0.4f, z), 0.3f, l, 0.1f, 0.2f);
            C.Line(m, x, yt, t.ScreenX(Xi - 2.5f, z), t.ScreenY(0.4f, z), 0.3f, l, 0.1f, 0.2f);
            // The hull, low on the water.
            float xh0 = t.ScreenX(Xi - 1.4f, z), xh1 = t.ScreenX(Xi + 1.4f, z), yh0 = t.ScreenY(0.7f, z), yh1 = t.ScreenY(-0.6f, z);
            C.Paint((float xx, float yy, ref Px p) =>
            {
                float u = (xx - (xh0 + xh1) / 2) / ((xh1 - xh0) / 2), v = (yy - yh0) / MathF.Max(0.3f, yh1 - yh0);
                if (MathF.Abs(u) > 1 - 0.35f * v * v) return;
                p.M = hull; p.L = (v < 0.15f ? 0.4f : 0.12f) * (0.4f + 0.6f * Li.K) + 0.03f; p.Y = 0.3f; p.P = Li.Dark ? 0.5f : 0.15f;
            }, xh0 - 1, yh0 - 1, xh1 + 1, yh1 + 1);
            if (r.Chance(0.5f) && (Li.Dark || Li.Low)) { C.Glow(x, t.ScreenY(1.4f, z), 2.2f, 0.4f, 1, 0); C.Stamp((int)x, (int)t.ScreenY(1.4f, z), '♦', 1f, 1, 0); }
        }
    }

    // ── Overhead and underfoot ──

    /// <summary>A line strung across the alley at depth z, washing hung from it: sheets and shirts,
    /// one or two of them purple.</summary>
    public static void Washing(Town t, float z, float Y = 4.5f)
    {
        var C = t.C; var Li = t.Li;
        byte line = C.Mat($"wline{C.Mats.Count}", new[] { "." }, Edge.Linear, 9);
        byte cloth = C.Mat($"wash{C.Mats.Count}", new[] { " ", ".", ":", "▒", "▓", "█" }, Edge.Contour, 10, bg: 1.5f);
        var r = C.Sub("washing" + z);
        float x0 = t.ScreenX(-t.HalfWidth, z), x1 = t.ScreenX(t.HalfWidth, z), y0 = t.ScreenY(Y, z);
        float sag = 0.6f * t.F / z;
        C.Curve(line, x0, y0, (x0 + x1) / 2, y0 + sag * 2, x1, y0, 0.3f, 0.3f, 0.2f * Li.K + 0.05f, 0.1f, 0.1f);
        for (float u = r.R(0.08f, 0.2f); u < 0.9f; u += r.R(0.14f, 0.26f))
        {
            float xa = x0 + (x1 - x0) * u, wa = (x1 - x0) * r.R(0.06f, 0.12f);
            float ya = y0 + sag * 2 * 4 * u * (1 - u), ha = r.R(0.6f, 1.3f) * t.F / z;
            bool purple = r.Chance(0.35f);
            float l = (Li.Dark ? 0.25f : 0.7f) * (0.4f + 0.6f * Li.K) + 0.05f;
            C.Rect(cloth, xa, ya, xa + wa, ya + ha, (x, y) => l * (0.85f + 0.15f * MathF.Sin(x * 3)), purple ? 0.05f : Li.Low ? 0.6f : 0.2f, purple ? 0.85f : 0.05f);
        }
    }

    /// <summary>Two wheel ruts down a lane, running to the vanishing point: the lane's leading
    /// lines, wet and bright at their bottoms.</summary>
    public static void Ruts(Town t, float gauge = 0.75f, float w = 0.22f)
    {
        var C = t.C; var Li = t.Li; var N = t.N;
        byte m = C.Mat($"ruts{C.Mats.Count}", Ramps.Mud, Edge.None, 4, bg: 1.3f);
        var (fl, fy, fp) = t.L.Far(1f);
        float o = t.R.R(0, 100);
        C.Paint((float x, float y, ref Px p) =>
        {
            if (y <= t.Vy + 0.4f) return;
            float Z = t.GroundZ(y), X = (x - t.Vx) * Z / t.F;
            float a = MathF.Abs(MathF.Abs(X + 0.3f * (N.Fbm(o + Z * 0.08f, 1, 2) - 0.5f)) - gauge);
            if (a > w) return;
            float k = a / w;
            float d = Math.Clamp((y - t.Vy) / (t.H - t.Vy), 0, 1);
            p.M = m;
            p.L = (k < 0.45f ? fl * 0.8f * (0.6f + 0.4f * N.Fbm(o + x * 0.3f, y, 2)) : 0.08f) * (0.4f + 0.6f * Li.K) * (0.6f + 0.5f * d) + 0.03f;
            p.Y = k < 0.45f ? fy : 0.2f; p.P = MathF.Max(fp * 0.6f, Li.Dark ? 0.5f : 0.1f);
        }, 0, t.Vy, t.W, t.H);
    }

    // ── Monuments, posts and frames ──

    /// <summary>
    /// What stands in the middle of a square or a yard at (X, Z), painted at its size: a well with
    /// its little roof (<paramref name="kind"/> 0), an altar on its steps with the sign of its faith
    /// over it (1), a fountain's basin with a jet (2), a statue on its plinth (3), or a worn standing
    /// stone (4). Lit on its side toward the light, a dark silhouette against the sky.
    /// </summary>
    public static void Monument(Town t, float X, float Z, int kind, float size = 1f)
    {
        var C = t.C; var Li = t.Li;
        byte m = C.Mat($"monument{C.Mats.Count}", new[] { " ", ".", ":", "∙", ";", "▒", "█" }, Edge.Contour, 9, bg: 1.4f);
        byte dk = C.Mat($"monshade{C.Mats.Count}", new[] { " ", " ", ".", ":" }, Edge.None, 10, bg: 0.6f);
        float side = SunSide(t);
        bool day = !Li.Dark;
        float s = size;
        Func<float, float> tone = u => (0.12f + (day ? 0.7f : 0.25f) * Math.Clamp(0.5f + 0.6f * u * side, 0, 1)) * (0.35f + 0.65f * Li.K) + 0.03f;
        var (ty, tp) = (day ? (Li.Low ? 0.85f : 0.4f) : 0.1f, day ? 0f : 0.45f);
        // Each part is a box (half width, from Y0 to Y1) in the plane at Z.
        void Box(float hw, float y0, float y1, byte mat, float taper = 0)
        {
            float xc = t.ScreenX(X, Z), x0 = t.ScreenX(X - hw * s, Z), yb = t.ScreenY(y0 * s, Z), yt = t.ScreenY(y1 * s, Z);
            float half = xc - x0;
            C.Paint((float x, float y, ref Px p) =>
            {
                float k = (yb - y) / MathF.Max(0.1f, yb - yt);
                float hh = half * (1 - taper * k);
                float u = (x - xc) / MathF.Max(0.1f, hh);
                if (MathF.Abs(u) > 1) return;
                p.M = mat; p.L = mat == dk ? 0.05f : tone(u); p.Y = ty; p.P = tp;
            }, xc - half - 1, yt, xc + half + 1, yb);
        }
        switch (kind)
        {
            case 0:
                Box(1.1f, 0, 0.9f, m);                 // the well head
                Box(0.85f, 0.75f, 0.9f, dk);           // its dark mouth
                Box(0.08f, 0.9f, 2.4f, m); Box(0.08f, 0.9f, 2.4f, m);
                {
                    float xc = t.ScreenX(X, Z);
                    C.Line(m, t.ScreenX(X - 0.95f * s, Z), t.ScreenY(0.9f * s, Z), t.ScreenX(X - 0.95f * s, Z), t.ScreenY(2.4f * s, Z), MathF.Max(0.4f, 0.15f * t.F / Z), tone(-1), ty, tp);
                    C.Line(m, t.ScreenX(X + 0.95f * s, Z), t.ScreenY(0.9f * s, Z), t.ScreenX(X + 0.95f * s, Z), t.ScreenY(2.4f * s, Z), MathF.Max(0.4f, 0.15f * t.F / Z), tone(1), ty, tp);
                }
                Box(1.35f, 2.3f, 3.1f, m, 0.85f);      // the little roof
                break;
            case 1:
                Box(1.6f, 0, 0.3f, m); Box(1.2f, 0.3f, 0.6f, m); Box(0.8f, 0.6f, 0.9f, m);
                Box(0.62f, 0.9f, 1.75f, m); Box(0.8f, 1.7f, 1.95f, m);        // the altar's block and its slab
                {
                    float half = 1.35f * s * t.F / Z;
                    byte sg = C.Mat($"sign{C.Mats.Count}", new[] { ".", ":", "∙", "▒", "▓", "█" }, Edge.Contour, 11, bg: 1.4f);
                    var sign = Sign.Of(Sign.SeedOf(C));
                    sign.Paint(C, sg, t.ScreenX(X, Z), t.ScreenY(1.95f * s, Z) - half * sign.Low, half, u => MathF.Min(1, tone(u) * 1.25f + 0.08f), MathF.Max(ty, day ? 0.5f : 0.35f), tp);
                    // Two candles on the slab, kept burning.
                    foreach (int k in new[] { -1, 1 })
                    {
                        float cx = t.ScreenX(X + k * 0.68f * s, Z), cy = t.ScreenY(2.2f * s, Z);
                        C.Glow(cx, cy, day ? 1.6f : 3f, day ? 0.2f : 0.4f, 1, 0);
                        C.Stamp((int)cx, (int)cy, '♦', day ? 0.8f : 1f, 1, 0);
                    }
                }
                break;
            case 3:
                Box(1.1f, 0, 0.3f, m); Box(0.75f, 0.3f, 1.5f, m); Box(0.9f, 1.4f, 1.6f, m);
                {
                    // A robed figure, one arm out over the square.
                    float xc = t.ScreenX(X, Z), k = s * t.F / Z, yb = t.ScreenY(1.6f * s, Z);
                    float arm = side >= 0 ? 1 : -1;
                    C.Paint((float x, float y, ref Px p) =>
                    {
                        float u = (x - xc) / k, v = (yb - y) / k;
                        float hw = v < 0 ? 0 : v < 1.9f ? 0.7f - 0.16f * v : v < 2.2f ? 0.44f - 0.9f * (v - 1.9f) : 0;
                        bool body = MathF.Abs(u) < hw;
                        bool head = (u * u + (v - 2.42f) * (v - 2.42f)) < 0.085f;
                        float a = u * arm;
                        bool reach = a > 0.1f && a < 0.95f && MathF.Abs(v - (1.72f + 0.35f * (a - 0.1f))) < 0.12f;
                        if (!body && !head && !reach) return;
                        float fold = body ? 0.16f * MathF.Sin(u * 14 + v) : 0;
                        p.M = m; p.L = Math.Clamp(tone(Math.Clamp(u / 0.45f, -1, 1)) * 0.8f + 0.12f + fold, 0.06f, 1); p.Y = ty; p.P = tp;
                    }, xc - k * 1.2f, yb - k * 2.9f, xc + k * 1.2f, yb);
                }
                break;
            case 4:
                Box(0.75f, 0, 0.2f, m); Box(0.55f, 0.1f, 3f, m, 0.45f);
                break;
            default:
                Box(2.2f, 0, 0.7f, m);
                Box(1.9f, 0.55f, 0.7f, dk);
                Box(0.25f, 0.7f, 2f, m, 0.4f);
                Box(0.9f, 1.8f, 2f, m);
                {
                    byte jet = C.Mat($"jet{C.Mats.Count}", new[] { " ", ".", "'", ":", "¦" }, Edge.None, 11, bg: 1.5f);
                    float xc = t.ScreenX(X, Z), yj0 = t.ScreenY(2f * s, Z), yj1 = t.ScreenY(3.4f * s, Z);
                    C.Line(jet, xc, yj0, xc, yj1, MathF.Max(0.4f, 0.12f * t.F / Z), day ? 0.85f : 0.3f, day ? 0.2f : 0, day ? 0.15f : 0.5f);
                }
                break;
        }
        if (!day) C.Glow(t.ScreenX(X, Z), t.ScreenY(1.4f * s, Z), 3.5f * t.F / Z / 4, 0.15f, 1, 0);
    }

    /// <summary>
    /// A row of posts at lateral X from depth z0, every <paramref name="step"/>, closing up to the
    /// vanishing point as the crop field's fence posts do: menhirs, stakes, trestles, piles.
    /// <paramref name="shape"/> 0 a post, 1 a stone rounded at the top, 2 a sharpened stake,
    /// 3 a T-shaped trestle.
    /// </summary>
    public static void Posts(Town t, float X, float z0, float step, int n, float height, float width = 0.3f, int shape = 0, float yT = 0.3f)
    {
        var C = t.C; var Li = t.Li;
        byte m = C.Mat($"posts{C.Mats.Count}", new[] { " ", ".", ":", "|", "▌", "█" }, Edge.Contour, 9, bg: 1.2f);
        float side = SunSide(t);
        bool day = !Li.Dark;
        var r = C.Sub("posts" + X + z0);
        for (int i = n - 1; i >= 0; i--)
        {
            float z = z0 + step * i, h = height * r.R(0.85f, 1.15f);
            float xc = t.ScreenX(X, z), yb = t.ScreenY(-0.2f, z), yt = t.ScreenY(h, z);
            float half = MathF.Max(0.3f, width * t.F / z * 0.5f);
            float cross = shape == 3 ? 1.2f * t.F / z * 0.5f : 0;
            float yc = yt + 0.6f;   // the trestle's bar lies on the post's top: under it, it was a cross
            C.Paint((float x, float y, ref Px p) =>
            {
                float u = (x - xc) / half;
                float v = (y - yt) / MathF.Max(0.1f, yb - yt);
                bool on = MathF.Abs(u) <= 1;
                if (shape == 1) on = MathF.Abs(u) <= MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(MathF.Max(0, 0.25f - v) / 0.25f, 2))) * (1 - 0.15f * v);
                if (shape == 2) on = MathF.Abs(u) <= MathF.Min(1, v * 6);
                if (shape == 3 && y < yc + 0.5f && y > yc - 0.6f && MathF.Abs(x - xc) < cross) on = true;
                if (!on) return;
                float lit = Math.Clamp(0.5f + 0.6f * u * side, 0, 1);
                p.M = m; p.L = (0.08f + (day ? 0.6f : 0.2f) * lit) * (0.35f + 0.65f * Li.K) + 0.03f;
                p.Y = day ? (Li.Low ? yT * 2.5f : yT) : 0.1f; p.P = day ? 0.02f : 0.45f;
            }, xc - MathF.Max(half, cross) - 1, yt - 1, xc + MathF.Max(half, cross) + 1, yb + 0.5f);
        }
    }

    /// <summary>
    /// An arch overhead and the wall it is cut in, framing everything already painted: the wall in
    /// near shade, its inner edge (the intrados) catching the light, the view through bright. A
    /// gate seen from inside its passage, a bridge passed under.
    /// </summary>
    public static void ArchFrame(Town t, float half = 0.32f, float spring = 0.55f, float foot = 1.05f)
    {
        var C = t.C; var Li = t.Li; var N = t.N;
        byte m = C.Mat($"archwall{C.Mats.Count}", Ramps.Stone, Edge.Contour, 14, bg: 1.1f);
        float cx = t.Vx, hw = t.W * half, ys = t.H * spring;
        float o = t.R.R(0, 100);
        bool day = !Li.Dark;
        C.Paint((float x, float y, ref Px p) =>
        {
            float u = (x - cx) / hw, v = (ys - y) / (hw * 0.55f);
            bool open = MathF.Abs(u) < 1 && (y > ys || u * u + v * v < 1);
            if (open || y > t.H * foot) return;
            float rim = MathF.Abs(u) < 1.18f && (y > ys ? MathF.Abs(u) < 1.18f : u * u + v * v < 1.4f) ? 1 : 0;
            int course = (int)MathF.Floor(y / 1.6f);
            float b = Frac((x / 3.2f) + (course & 1) * 0.5f);
            float joint = Frac(y / 1.6f) < 0.18f || b < 0.08f ? 0.55f : 1f;
            p.M = m;
            p.L = ((rim > 0 ? (day ? 0.5f : 0.2f) : 0.12f) + 0.08f * N.Fbm(o + x * 0.3f, y * 0.4f, 2)) * joint * (0.4f + 0.6f * Li.K) + 0.02f;
            p.Y = rim > 0 && day ? (Li.Low ? 0.8f : 0.35f) : 0.12f; p.P = rim > 0 && day ? 0.02f : 0.3f;
        }, 0, 0, t.W, t.H);
    }

    /// <summary>The parapet the viewer leans on, across the foot of the picture: merlons standing
    /// against the sky and the land below, lit on their tops and one face.</summary>
    public static void Crenels(Town t, float top = 0.72f, float merlon = 0.2f, float rise = 0.14f)
    {
        var C = t.C; var Li = t.Li; var N = t.N;
        byte m = C.Mat($"crenel{C.Mats.Count}", Ramps.Stone, Edge.Contour, 14, bg: 1.3f);
        float side = SunSide(t);
        bool day = !Li.Dark;
        float yTop = t.H * top, yM = t.H * (top - rise), mw = t.W * merlon;
        float o = t.R.R(0, 100);
        C.Paint((float x, float y, ref Px p) =>
        {
            float f = Frac(x / mw + o);
            bool up = f < 0.55f;
            float yy = up ? yM : yTop;
            if (y < yy) return;
            float edgeLit = up ? Math.Clamp((side > 0 ? f / 0.55f : 1 - f / 0.55f), 0, 1) : 0.4f;
            bool cap = y < yy + 0.7f;
            int course = (int)MathF.Floor((y - yM) / 1.3f);
            float b = Frac(x / 2.6f + (course & 1) * 0.5f);
            float joint = Frac((y - yM) / 1.3f) < 0.15f || b < 0.07f ? 0.55f : 1f;
            p.M = m;
            p.L = ((cap ? (day ? 0.75f : 0.3f) : 0.1f + (day ? 0.25f : 0.08f) * edgeLit) + 0.08f * N.Fbm(o + x * 0.3f, y * 0.5f, 2)) * joint * (0.4f + 0.6f * Li.K) + 0.02f;
            p.Y = day ? (Li.Low ? 0.85f : 0.35f) * (cap ? 1 : 0.5f) : 0.1f; p.P = day ? 0.02f : 0.4f;
        }, 0, yM, t.W, t.H);
    }
}
