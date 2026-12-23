#nullable disable
namespace Cathedral.Game.AreaArt;

/// <summary>
/// The location's great building on the skyline of its outdoor pictures: the keep and curtain of a
/// castle, the towers of a church, a pyramid, the roofs and spires of a town, a farmhouse and its
/// barn, the broken walls of a ruin (<see cref="Landmark"/>). Drawn by <see cref="Land.Landmark"/>,
/// which the kit calls on its own before the first near thing a picture paints, so a generator that
/// knows nothing of it still stands its place in the location it belongs to.
///
/// <para>A silhouette is a few shapes in the distance colour (<see cref="Land.Far"/>), darker and
/// larger the nearer the landmark stands (<see cref="Surround.Near"/>), lit on the sun's side, its
/// windows dark by day and lit at dusk and at night. Its layout is drawn from a stream of its own
/// (<c>landmark</c>), so it rearranges nothing else in the picture, and its lights from another
/// (<c>landmark-lights</c>), so the hour relights it and moves nothing.</para>
/// </summary>
public static class Landmarks
{
    /// <summary>A silhouette in local cells: u across from its middle, v up from its foot.</summary>
    sealed class Sil
    {
        public readonly List<Shape> S = new();
        public readonly List<(float u0, float u1, float v0, float v1, bool lit)> Win = new();
        public readonly List<Func<float, float, bool>> Holes = new();

        public sealed class Shape
        {
            public float U0, U1, V0, V1;
            public Func<float, float, bool> In;
            public bool Round, Earth;
        }

        public void Add(float u0, float u1, float v0, float v1, Func<float, float, bool> f, bool round = false, bool earth = false)
            => S.Add(new Shape { U0 = MathF.Min(u0, u1), U1 = MathF.Max(u0, u1), V0 = MathF.Min(v0, v1), V1 = MathF.Max(v0, v1), In = f, Round = round, Earth = earth });

        public void Rect(float u0, float u1, float v0, float v1, bool round = false) => Add(u0, u1, v0, v1, (u, v) => true, round);

        /// <summary>A wall to <paramref name="wall"/> under a pitched roof to <paramref name="apex"/>.</summary>
        public void Gable(float u0, float u1, float v0, float wall, float apex)
        {
            float c = (u0 + u1) / 2, h = (u1 - u0) / 2;
            Add(u0 - h * 0.06f, u1 + h * 0.06f, v0, apex, (u, v) => v <= wall ? u >= u0 && u <= u1 : v <= apex - (apex - wall) * MathF.Abs(u - c) / (h * 1.06f));
        }

        /// <summary>A roof seen side on: the ridge runs across, the gable ends slope.</summary>
        public void Hip(float u0, float u1, float v0, float wall, float ridge, float slope)
            => Add(u0, u1, v0, ridge, (u, v) => v <= wall || v <= ridge - MathF.Max(0, MathF.Max(u0 + slope - u, u - (u1 - slope))) * (ridge - wall) / slope);

        public void Spire(float c, float w, float v0, float v1)
            => Add(c - w / 2, c + w / 2, v0, v1, (u, v) => MathF.Abs(u - c) <= w / 2 * (1 - (v - v0) / (v1 - v0)));

        /// <summary>A dome: a half ellipse of radius <paramref name="r"/> rising <paramref name="rise"/> from <paramref name="v0"/>.</summary>
        public void Dome(float c, float r, float v0, float rise, bool earth = false)
            => Add(c - r, c + r, v0, v0 + rise, (u, v) => { float a = (u - c) / r, b = (v - v0) / rise; return a * a + b * b <= 1; }, round: !earth, earth: earth);

        /// <summary>Merlons along a top: teeth of <paramref name="m"/> cells rising <paramref name="rise"/>.</summary>
        public void Crenels(float u0, float u1, float top, float m, float rise)
            => Add(u0, u1, top, top + rise, (u, v) => ((u - u0) / m % 2 + 2) % 2 < 1);

        /// <summary>A broken top: a wall whose upper edge is ragged noise between <paramref name="lo"/> and <paramref name="hi"/>.</summary>
        public void Jag(float u0, float u1, float v0, float lo, float hi, float o, Noise n)
            => Add(u0, u1, v0, hi, (u, v) =>
            {
                float t = n.Fbm(o + u * 0.35f, o, 3);
                float step = MathF.Floor(t * 6) / 6;
                return v <= lo + (hi - lo) * step;
            });

        /// <summary>A thick straight stroke, for legs, masts, braces and posts that lean.</summary>
        public void Leg(float ua, float va, float ub, float vb, float w)
        {
            float dx = ub - ua, dy = vb - va, len2 = dx * dx + dy * dy + 1e-6f;
            Add(MathF.Min(ua, ub) - w, MathF.Max(ua, ub) + w, MathF.Min(va, vb) - w, MathF.Max(va, vb) + w, (u, v) =>
            {
                float t = Math.Clamp(((u - ua) * dx + (v - va) * dy) / len2, 0, 1);
                float ex = u - (ua + dx * t), ey = v - (va + dy * t);
                return ex * ex + ey * ey <= w * w / 4;
            });
        }

        public void Ring(float c, float vc, float r, float w)
            => Add(c - r - w, c + r + w, vc - r - w, vc + r + w, (u, v) => { float d = MathF.Sqrt((u - c) * (u - c) + (v - vc) * (v - vc)); return MathF.Abs(d - r) <= w / 2; });

        /// <summary>Earth under the building: a rise it stands on, in the colour of the hills.</summary>
        public void Rise(float c, float r, float v0, float rise) => Dome(c, r, v0, rise, earth: true);

        public void Window(float u0, float u1, float v0, float v1, bool lit = true) => Win.Add((u0, u1, v0, v1, lit));

        /// <summary>Rows of windows along a front, every <paramref name="step"/> cells.</summary>
        public void Windows(float u0, float u1, float v, float step, float w, float h, int rows = 1, float rowStep = 0)
        {
            for (int k = 0; k < rows; k++)
                for (float u = u0 + step / 2; u < u1 - w; u += step)
                    Window(u - w / 2, u + w / 2, v + k * rowStep, v + k * rowStep + h);
        }

        public void Hole(Func<float, float, bool> f) => Holes.Add(f);
    }

    /// <summary>
    /// Draw <paramref name="kind"/> on the skyline of <paramref name="l"/> at <paramref name="near"/>
    /// (0..1), its middle at <paramref name="cx"/> cells, its foot at <paramref name="baseY"/>.
    /// <paramref name="ground"/> is the top of whatever relief it stands on, if any.
    /// </summary>
    public static void Draw(Land l, Landmark kind, Landmark was, float near, float cx, float baseY, Func<float, float> ground)
    {
        if (kind == Landmark.None) return;
        var c = l.C;
        var r = c.Sub("landmark");
        var n = l.N;
        // Height in cells: a farm stays small in the distance, a castle at its gate fills the sky.
        float room = MathF.Max(4, baseY - 2.5f * l.K);
        float frac = kind switch
        {
            Landmark.Farm => 0.2f + 0.25f * near,
            Landmark.Village => 0.22f + 0.3f * near,
            Landmark.Sanctuary or Landmark.BurialField => 0.16f + 0.22f * near,
            Landmark.Wreck => 0.18f + 0.24f * near,
            Landmark.Town => 0.28f + 0.36f * near,
            Landmark.Ruin => 0.24f + 0.42f * near,
            _ => 0.26f + 0.56f * near,
        };
        float a = MathF.Min(room, baseY * frac);
        if (a < 2.5f * l.K * 0.5f) return;

        var s = new Sil();
        string note = Compose(s, kind, was, a, r, n);

        // The rise it stands on: a hill when the relief under it is lower than its foot, or a mound
        // of its own for a great building on open ground, now and then.
        if (ground != null)
        {
            float g = ground(cx);
            if (g < baseY - 1) { baseY = g + 0.4f; }
        }
        bool great = kind is Landmark.Castle or Landmark.Fortress or Landmark.Temple or Landmark.Monastery or Landmark.Ruin or Landmark.Sanctuary;
        if (great && r.Chance(0.45f))
        {
            float w = Width(s) * r.R(0.65f, 0.9f);
            float rise = a * r.R(0.12f, 0.22f);
            s.S.Insert(0, new Sil.Shape { U0 = -w, U1 = w, V0 = 0, V1 = rise, Earth = true, In = (u, v) => { float q = u / w, b = v / rise; return q * q + b * b <= 1; } });
            foreach (var sh in s.S.Skip(1)) { sh.V0 += rise * 0.85f; sh.V1 += rise * 0.85f; Shift(sh, rise * 0.85f); }
            for (int i = 0; i < s.Win.Count; i++) { var w0 = s.Win[i]; s.Win[i] = (w0.u0, w0.u1, w0.v0 + rise * 0.85f, w0.v1 + rise * 0.85f, w0.lit); }
            var holes = s.Holes.ToList(); s.Holes.Clear();
            foreach (var h in holes) s.Holes.Add((u, v) => h(u, v - rise * 0.85f));
        }
        Paint(l, s, cx, baseY, near, kind);
        if (note != null) l.Notes.Add(note);
    }

    static void Shift(Sil.Shape sh, float dv) { var f = sh.In; sh.In = (u, v) => f(u, v - dv); }

    static float Width(Sil s) => s.S.Count == 0 ? 1 : MathF.Max(-s.S.Min(x => x.U0), s.S.Max(x => x.U1));

    // ── The kinds ────────────────────────────────────────────────────────────

    static string Compose(Sil s, Landmark kind, Landmark was, float a, Rng r, Noise n)
    {
        switch (kind)
        {
            case Landmark.Castle: Castle(s, a, r); return "the castle on the skyline";
            case Landmark.Fortress: Fortress(s, a, r); return "the fortress walls";
            case Landmark.StarFort: StarFort(s, a, r); return "the low bastions of the fort";
            case Landmark.Palace: Palace(s, a, r); return "the palace domes";
            case Landmark.Temple: Temple(s, a, r); return "the temple towers";
            case Landmark.Monastery: Monastery(s, a, r); return "the monastery bell tower";
            case Landmark.Pyramid: Pyramid(s, a, r); return "the pyramid";
            case Landmark.School: School(s, a, r); return "the school's dome and clock tower";
            case Landmark.Town: Town(s, a, r); return "the town's roofs and spires";
            case Landmark.Village: Village(s, a, r); return "the village roofs";
            case Landmark.Farm: Farm(s, a, r); return "the farmstead";
            case Landmark.Ruin: Ruin(s, was, a, r, n); return "broken walls";
            case Landmark.Mine: Mine(s, a, r); return "the mine's headframe";
            case Landmark.Sanctuary: Stones(s, a, r); return "standing stones";
            case Landmark.BurialField: Barrows(s, a, r); return "barrows";
            case Landmark.Wreck: Wreck(s, a, r); return "a wreck on the shore";
        }
        return null;
    }

    static void Castle(Sil s, float a, Rng r)
    {
        float half = a * r.R(1.0f, 1.35f), wall = a * r.R(0.28f, 0.36f), m = MathF.Max(0.45f, a * 0.045f);
        s.Rect(-half, half, 0, wall);
        s.Crenels(-half, half, wall, m, m * 0.9f);
        bool cones = r.Chance(0.45f);
        int towers = r.I(3, 6);
        float tw = a * r.R(0.16f, 0.22f), th = a * r.R(0.44f, 0.56f);
        for (int i = 0; i < towers; i++)
        {
            float u = -half + 2 * half * i / (towers - 1);
            float h = th * r.R(0.9f, 1.08f);
            s.Rect(u - tw / 2, u + tw / 2, 0, h, round: true);
            if (cones) s.Spire(u, tw * 1.25f, h, h + tw * 1.1f);
            else s.Crenels(u - tw / 2, u + tw / 2, h, m, m * 0.9f);
            s.Window(u - 0.04f * a, u + 0.04f * a, h * 0.55f, h * 0.55f + 0.09f * a);
        }
        // The keep, off the middle, with turrets at its corners and a banner.
        float kc = a * r.R(-0.45f, 0.45f), kw = a * r.R(0.36f, 0.48f), kh = a * r.R(0.86f, 1f);
        s.Rect(kc - kw / 2, kc + kw / 2, 0, kh);
        float trt = kw * 0.16f;
        s.Rect(kc - kw / 2 - trt * 0.2f, kc - kw / 2 + trt, kh, kh + a * 0.1f, round: true);
        s.Rect(kc + kw / 2 - trt, kc + kw / 2 + trt * 0.2f, kh, kh + a * 0.1f, round: true);
        s.Crenels(kc - kw / 2 + trt, kc + kw / 2 - trt, kh, m, m * 0.9f);
        if (cones) { s.Spire(kc - kw / 2 + trt * 0.4f, trt * 1.8f, kh + a * 0.1f, kh + a * 0.24f); s.Spire(kc + kw / 2 - trt * 0.4f, trt * 1.8f, kh + a * 0.1f, kh + a * 0.24f); }
        s.Leg(kc, kh + m, kc, kh + a * 0.32f, MathF.Max(0.25f, a * 0.018f));
        s.Rect(kc, kc + a * 0.12f, kh + a * 0.22f, kh + a * 0.31f);
        for (int row = 0; row < 3; row++)
            for (int k = -1; k <= 1; k += 2)
                s.Window(kc + k * kw * 0.22f - 0.03f * a, kc + k * kw * 0.22f + 0.03f * a, kh * (0.35f + 0.2f * row), kh * (0.35f + 0.2f * row) + 0.1f * a);
        // The gate between two towers, dark.
        float gc = kc + (kc > 0 ? -1 : 1) * a * r.R(0.45f, 0.7f);
        s.Window(gc - a * 0.07f, gc + a * 0.07f, 0, wall * 0.62f, lit: false);
    }

    static void Fortress(Sil s, float a, Rng r)
    {
        float half = a * r.R(1.3f, 1.6f), wall = a * r.R(0.3f, 0.38f), m = MathF.Max(0.45f, a * 0.045f);
        s.Rect(-half, half, 0, wall);
        s.Crenels(-half, half, wall, m, m * 0.9f);
        float step = a * r.R(0.4f, 0.55f), tw = a * r.R(0.18f, 0.24f);
        for (float u = -half; u <= half + 0.01f; u += step)
        {
            float h = a * r.R(0.48f, 0.58f);
            s.Rect(u - tw / 2, u + tw / 2, 0, h);
            s.Crenels(u - tw / 2 - m * 0.3f, u + tw / 2 + m * 0.3f, h, m, m * 0.9f);
            s.Window(u - 0.025f * a, u + 0.025f * a, h * 0.6f, h * 0.6f + 0.1f * a);
        }
        float dc = a * r.R(-0.5f, 0.5f), dw = a * r.R(0.5f, 0.7f), dh = a * r.R(0.66f, 0.78f);
        s.Rect(dc - dw / 2, dc + dw / 2, 0, dh);
        s.Crenels(dc - dw / 2, dc + dw / 2, dh, m, m * 0.9f);
        s.Windows(dc - dw / 2, dc + dw / 2, dh * 0.5f, a * 0.14f, a * 0.04f, a * 0.08f);
    }

    static void StarFort(Sil s, float a, Rng r)
    {
        float half = a * r.R(1.6f, 2f), wall = a * r.R(0.18f, 0.24f);
        // A long battered rampart with angled bastions jutting on the skyline.
        int bastions = r.I(3, 5);
        s.Add(-half - wall, half + wall, 0, wall * 1.15f, (u, v) =>
        {
            float x = MathF.Abs(u);
            if (x > half + wall - v) return false;
            float t = (u + half) / (2 * half) * (bastions - 1);
            float nearB = MathF.Abs(t - MathF.Round(t)) * 2 * half / (bastions - 1);
            return v <= wall + MathF.Max(0, wall * 0.15f - nearB * 0.2f);
        });
        for (int i = 0; i < r.I(2, 4); i++)
        {
            float u = a * r.R(-1.1f, 1.1f), w = a * r.R(0.2f, 0.36f);
            s.Gable(u - w / 2, u + w / 2, 0, wall + a * r.R(0.06f, 0.14f), wall + a * r.R(0.2f, 0.3f));
        }
        float lu = a * r.R(-0.9f, 0.9f);
        if (r.Chance(0.6f))
        {
            float lh = a * r.R(0.55f, 0.75f);
            s.Rect(lu - a * 0.08f, lu + a * 0.08f, 0, lh, round: true);
            s.Rect(lu - a * 0.11f, lu + a * 0.11f, lh, lh + a * 0.04f);
            s.Window(lu - a * 0.06f, lu + a * 0.06f, lh + a * 0.04f, lh + a * 0.12f);
            s.Spire(lu, a * 0.18f, lh + a * 0.12f, lh + a * 0.2f);
        }
        float fu = lu + a * (lu > 0 ? -0.6f : 0.6f);
        s.Leg(fu, wall, fu, wall + a * 0.55f, MathF.Max(0.25f, a * 0.016f));
        s.Rect(fu, fu + a * 0.16f, wall + a * 0.42f, wall + a * 0.53f);
        s.Windows(-half * 0.8f, half * 0.8f, wall * 0.45f, a * 0.3f, a * 0.04f, a * 0.06f);
    }

    static void Palace(Sil s, float a, Rng r)
    {
        float core = a * r.R(0.5f, 0.7f), wing = a * r.R(1.3f, 1.6f), h = a * r.R(0.4f, 0.48f), hw = h * r.R(0.72f, 0.85f);
        s.Rect(-core, core, 0, h);
        s.Rect(-wing, -core, 0, hw);
        s.Rect(core, wing, 0, hw);
        // Pavilions at the ends of the wings.
        foreach (int k in new[] { -1, 1 })
        {
            float u = k * (wing - a * 0.12f);
            s.Rect(u - a * 0.13f, u + a * 0.13f, 0, hw + a * 0.08f);
            s.Dome(u, a * 0.11f, hw + a * 0.08f, a * 0.12f);
        }
        float dr = a * r.R(0.2f, 0.26f);
        s.Rect(-dr * 0.85f, dr * 0.85f, h, h + a * 0.12f);
        s.Dome(0, dr, h + a * 0.12f, dr * 1.25f);
        s.Spire(0, a * 0.05f, h + a * 0.12f + dr * 1.2f, h + a * 0.12f + dr * 1.2f + a * 0.14f);
        if (r.Chance(0.7f))
            foreach (int k in new[] { -1, 1 })
            {
                float u = k * core * r.R(1.05f, 1.25f), th = a * r.R(0.85f, 1f);
                s.Rect(u - a * 0.045f, u + a * 0.045f, 0, th, round: true);
                s.Rect(u - a * 0.065f, u + a * 0.065f, th * 0.82f, th * 0.85f);
                s.Spire(u, a * 0.09f, th, th + a * 0.12f);
            }
        s.Windows(-wing, wing, hw * 0.25f, a * 0.11f, a * 0.04f, a * 0.08f, 2, hw * 0.35f);
    }

    static void Temple(Sil s, float a, Rng r)
    {
        int style = r.I(0, 3);
        float west = a * r.R(0.45f, 0.6f), east = -a * r.R(0.9f, 1.15f), wall = a * r.R(0.36f, 0.44f), apex = wall + a * r.R(0.14f, 0.2f);
        s.Gable(east, west, 0, wall, apex);
        // Aisles, low on both sides, and the apse.
        s.Rect(east, west, 0, wall * 0.62f);
        s.Dome(east, a * 0.16f, 0, wall * 0.9f);
        // Buttresses with pinnacles along the nave.
        for (float u = east + a * 0.2f; u < west - a * 0.1f; u += a * 0.22f)
            s.Spire(u, a * 0.05f, wall * 0.62f, wall * 1.02f);
        s.Windows(east + a * 0.1f, west - a * 0.05f, wall * 0.3f, a * 0.22f, a * 0.045f, a * 0.14f);
        if (style == 0)
        {
            // Two towers on the west front, each with a spire.
            float tw = a * 0.17f, th = a * r.R(0.66f, 0.76f);
            foreach (float u in new[] { west - tw / 2, west + tw * 1.1f })
            {
                s.Rect(u - tw / 2, u + tw / 2, 0, th);
                s.Spire(u, tw * 0.95f, th, th + a * r.R(0.24f, 0.3f));
                s.Window(u - a * 0.025f, u + a * 0.025f, th * 0.62f, th * 0.62f + a * 0.12f);
            }
            s.Rect(west - tw / 2, west + tw * 1.1f, 0, wall * 1.15f);
            s.Ring(west + tw * 0.3f, wall * 0.75f, a * 0.06f, MathF.Max(0.3f, a * 0.03f));
        }
        else if (style == 1)
        {
            // One great spire over the crossing.
            float cu = (east + west) * 0.45f, tw = a * 0.2f, th = apex + a * 0.16f;
            s.Rect(cu - tw / 2, cu + tw / 2, 0, th);
            s.Crenels(cu - tw / 2, cu + tw / 2, th, MathF.Max(0.4f, a * 0.035f), a * 0.035f);
            s.Spire(cu, tw * 0.8f, th, th + a * r.R(0.35f, 0.45f));
            s.Rect(west - a * 0.03f, west + a * 0.12f, 0, apex * 0.95f);
        }
        else
        {
            // A dome on a drum over the crossing, and a bell tower apart.
            float cu = (east + west) * 0.45f, dr = a * 0.24f;
            s.Rect(cu - dr * 0.8f, cu + dr * 0.8f, 0, apex + a * 0.08f);
            s.Dome(cu, dr, apex + a * 0.08f, dr * 1.1f);
            s.Spire(cu, a * 0.04f, apex + a * 0.08f + dr * 1.05f, apex + a * 0.2f + dr * 1.05f);
            float bu = west + a * 0.35f, bh = a * r.R(0.75f, 0.9f);
            s.Rect(bu - a * 0.07f, bu + a * 0.07f, 0, bh);
            s.Window(bu - a * 0.03f, bu + a * 0.03f, bh * 0.78f, bh * 0.92f, lit: false);
            s.Spire(bu, a * 0.16f, bh, bh + a * 0.1f);
        }
    }

    static void Monastery(Sil s, float a, Rng r)
    {
        float e = -a * r.R(0.4f, 0.6f), w = a * r.R(0.35f, 0.5f), wall = a * r.R(0.32f, 0.38f), apex = wall + a * 0.16f;
        s.Gable(e, w, 0, wall, apex);
        s.Windows(e, w, wall * 0.35f, a * 0.2f, a * 0.04f, a * 0.13f);
        float tu = r.Chance(0.5f) ? w + a * 0.08f : e - a * 0.08f, th = a * r.R(0.72f, 0.86f);
        s.Rect(tu - a * 0.09f, tu + a * 0.09f, 0, th);
        s.Window(tu - a * 0.035f, tu + a * 0.035f, th * 0.75f, th * 0.9f, lit: false);
        s.Spire(tu, a * 0.22f, th, th + a * 0.14f);
        // The ranges round the cloister, long and low, and the precinct wall.
        float rw = a * 0.2f;
        s.Hip(-a * 1.4f, e, 0, rw, rw + a * 0.1f, a * 0.08f);
        s.Hip(w, a * 1.25f, 0, rw * 0.9f, rw * 0.9f + a * 0.1f, a * 0.08f);
        s.Windows(-a * 1.35f, e, rw * 0.4f, a * 0.12f, a * 0.035f, a * 0.06f);
        s.Windows(w, a * 1.2f, rw * 0.4f, a * 0.12f, a * 0.035f, a * 0.06f);
        s.Rect(-a * 1.7f, a * 1.5f, 0, a * 0.09f);
        for (int i = 0; i < r.I(1, 3); i++)
        {
            float u = r.Chance(0.5f) ? -a * r.R(1.5f, 1.8f) : a * r.R(1.35f, 1.6f), cr = a * r.R(0.12f, 0.18f);
            s.Rect(u - a * 0.015f, u + a * 0.015f, 0, cr);
            s.Dome(u, cr, cr * 0.6f, cr * 1.4f);
        }
    }

    static void Pyramid(Sil s, float a, Rng r)
    {
        int steps = r.I(6, 11);
        float half = a * r.R(1f, 1.15f);
        s.Add(-half, half, 0, a, (u, v) =>
        {
            float tier = MathF.Floor(v / (a / steps));
            return MathF.Abs(u) <= half * (1 - (tier + 0.5f) / steps) + half * 0.04f;
        }, round: true);
        if (r.Chance(0.7f))
        {
            float u2 = (r.Chance(0.5f) ? -1 : 1) * a * r.R(1.3f, 1.6f), a2 = a * r.R(0.4f, 0.55f), h2 = half * a2 / a;
            s.Add(u2 - h2, u2 + h2, 0, a2, (u, v) => MathF.Abs(u - u2) <= h2 * (1 - v / a2), round: true);
        }
        // The causeway temple at its foot.
        float tu = a * r.R(-0.5f, 0.5f);
        s.Rect(tu - a * 0.18f, tu + a * 0.18f, 0, a * 0.12f);
        s.Window(tu - a * 0.04f, tu + a * 0.04f, 0, a * 0.08f, lit: false);
    }

    static void School(Sil s, float a, Rng r)
    {
        float half = a * r.R(0.55f, 0.7f), wall = a * r.R(0.36f, 0.42f);
        s.Gable(-half, half, 0, wall, wall + a * 0.18f);
        s.Gable(-half - a * 0.6f, -half, 0, wall * 0.75f, wall * 0.75f + a * 0.14f);
        s.Gable(half, half + a * 0.55f, 0, wall * 0.75f, wall * 0.75f + a * 0.14f);
        float du = -half * 0.4f, dr = a * 0.2f;
        s.Rect(du - dr * 0.8f, du + dr * 0.8f, wall, wall + a * 0.18f);
        s.Dome(du, dr, wall + a * 0.18f, dr * 1.05f);
        float tu = half + a * 0.12f, th = a * r.R(0.85f, 0.98f);
        s.Rect(tu - a * 0.08f, tu + a * 0.08f, 0, th);
        s.Spire(tu, a * 0.2f, th, th + a * 0.12f);
        s.Ring(tu, th * 0.82f, a * 0.045f, MathF.Max(0.3f, a * 0.02f));
        s.Windows(-half - a * 0.55f, half + a * 0.5f, wall * 0.2f, a * 0.12f, a * 0.04f, a * 0.08f, 2, wall * 0.32f);
    }

    static void Town(Sil s, float a, Rng r)
    {
        float half = a * r.R(1.7f, 2.2f), wall = a * r.R(0.16f, 0.22f), m = MathF.Max(0.4f, a * 0.035f);
        // Roofs behind the wall, crowded and of every height.
        for (float u = -half; u < half;)
        {
            float w = a * r.R(0.12f, 0.24f), hw = wall + a * r.R(0.06f, 0.22f);
            s.Gable(u, u + w, 0, hw, hw + w * r.R(0.4f, 0.7f));
            if (r.Chance(0.35f)) s.Rect(u + w * 0.6f, u + w * 0.72f, hw, hw + w * 0.75f);
            s.Window(u + w * 0.35f, u + w * 0.5f, hw * 0.75f, hw * 0.75f + a * 0.04f);
            u += w * r.R(0.8f, 1.05f);
        }
        int spires = r.I(1, 4);
        for (int i = 0; i < spires; i++)
        {
            float u = a * r.R(-1.5f, 1.5f), th = a * r.R(0.5f, 0.72f);
            s.Rect(u - a * 0.06f, u + a * 0.06f, 0, th);
            s.Spire(u, a * 0.13f, th, th + a * r.R(0.2f, 0.32f));
        }
        if (r.Chance(0.5f))
        {
            float ku = a * r.R(-1.2f, 1.2f), kh = a * r.R(0.55f, 0.7f);
            s.Rect(ku - a * 0.18f, ku + a * 0.18f, 0, kh);
            s.Crenels(ku - a * 0.18f, ku + a * 0.18f, kh, m, m);
        }
        s.Rect(-half - a * 0.1f, half + a * 0.1f, 0, wall);
        s.Crenels(-half - a * 0.1f, half + a * 0.1f, wall, m, m * 0.9f);
        for (float u = -half; u <= half + 0.01f; u += a * r.R(0.6f, 0.9f))
        {
            float h = wall + a * r.R(0.1f, 0.16f);
            s.Rect(u - a * 0.08f, u + a * 0.08f, 0, h, round: true);
            s.Crenels(u - a * 0.08f, u + a * 0.08f, h, m, m * 0.9f);
        }
    }

    static void Village(Sil s, float a, Rng r)
    {
        float half = a * r.R(1.2f, 1.7f);
        var spots = new List<float>();
        for (float u = -half; u < half; u += a * r.R(0.4f, 0.65f)) spots.Add(u);
        int church = r.I(0, spots.Count);
        for (int i = 0; i < spots.Count; i++)
        {
            float u = spots[i];
            if (i == church)
            {
                float th = a * r.R(0.62f, 0.8f);
                s.Gable(u + a * 0.08f, u + a * 0.5f, 0, a * 0.26f, a * 0.4f);
                s.Rect(u - a * 0.07f, u + a * 0.08f, 0, th);
                if (r.Chance(0.6f)) s.Spire(u, a * 0.15f, th, th + a * 0.26f);
                else s.Crenels(u - a * 0.07f, u + a * 0.08f, th, MathF.Max(0.35f, a * 0.04f), a * 0.04f);
                s.Window(u - a * 0.02f, u + a * 0.03f, th * 0.72f, th * 0.86f, lit: false);
                continue;
            }
            if (r.Chance(0.35f))
            {
                float cr = a * r.R(0.14f, 0.22f);
                s.Rect(u - a * 0.02f, u + a * 0.02f, 0, cr);
                s.Dome(u, cr, cr * 0.7f, cr * 1.3f);
                continue;
            }
            float w = a * r.R(0.26f, 0.4f), wall = a * r.R(0.16f, 0.22f);
            s.Gable(u - w / 2, u + w / 2, 0, wall, wall + w * r.R(0.35f, 0.5f));
            s.Rect(u + w * 0.2f, u + w * 0.3f, wall, wall + w * 0.55f);
            s.Window(u - w * 0.25f, u - w * 0.1f, wall * 0.35f, wall * 0.35f + a * 0.05f);
        }
    }

    static void Farm(Sil s, float a, Rng r)
    {
        var parts = new List<int> { 0, 1, 2 };
        if (r.Chance(0.6f)) parts.Add(2);
        if (r.Chance(0.7f)) parts.Add(3);
        for (int i = parts.Count - 1; i > 0; i--) { int j = r.I(0, i + 1); (parts[i], parts[j]) = (parts[j], parts[i]); }
        float u = -a * 0.2f * parts.Count;
        foreach (int p in parts)
        {
            switch (p)
            {
                case 0: // the farmhouse
                {
                    float w = a * r.R(0.4f, 0.5f), wall = a * r.R(0.3f, 0.36f);
                    s.Gable(u, u + w, 0, wall, wall + w * 0.45f);
                    s.Rect(u + w * 0.72f, u + w * 0.84f, wall, wall + w * 0.55f);
                    s.Window(u + w * 0.18f, u + w * 0.32f, wall * 0.35f, wall * 0.35f + a * 0.08f);
                    s.Window(u + w * 0.6f, u + w * 0.74f, wall * 0.35f, wall * 0.35f + a * 0.08f);
                    u += w + a * r.R(0.08f, 0.2f);
                    break;
                }
                case 1: // the barn: a great roof on low walls
                {
                    float w = a * r.R(0.6f, 0.8f), wall = a * r.R(0.26f, 0.32f);
                    s.Gable(u, u + w, 0, wall, wall + w * 0.5f);
                    s.Window(u + w * 0.38f, u + w * 0.62f, 0, wall * 0.85f, lit: false);
                    u += w + a * r.R(0.08f, 0.2f);
                    break;
                }
                case 2: // a rick
                {
                    float rr = a * r.R(0.12f, 0.17f);
                    s.Rect(u, u + rr * 2, 0, rr * 0.9f);
                    s.Dome(u + rr, rr * 1.05f, rr * 0.9f, rr * 1.1f);
                    u += rr * 2 + a * r.R(0.06f, 0.14f);
                    break;
                }
                default: // a tree
                {
                    float cr = a * r.R(0.2f, 0.3f);
                    s.Rect(u + cr - a * 0.025f, u + cr + a * 0.025f, 0, cr);
                    s.Dome(u + cr, cr, cr * 0.8f, cr * 1.2f);
                    u += cr * 2 + a * r.R(0.04f, 0.1f);
                    break;
                }
            }
        }
        // Centre it.
        float mid = (u - a * 0.1f - (-a * 0.2f * parts.Count)) / 2 + (-a * 0.2f * parts.Count);
        foreach (var sh in s.S) { sh.U0 -= mid; sh.U1 -= mid; var f = sh.In; sh.In = (x, v) => f(x + mid, v); }
        for (int i = 0; i < s.Win.Count; i++) { var w0 = s.Win[i]; s.Win[i] = (w0.u0 - mid, w0.u1 - mid, w0.v0, w0.v1, w0.lit); }
    }

    static void Ruin(Sil s, Landmark was, float a, Rng r, Noise n)
    {
        float o = r.R(0, 500);
        switch (was)
        {
            case Landmark.Castle or Landmark.Fortress or Landmark.StarFort:
            {
                float half = a * r.R(1.0f, 1.3f);
                for (float u = -half; u < half;)
                {
                    float w = a * r.R(0.3f, 0.6f);
                    s.Jag(u, u + w, 0, a * 0.08f, a * r.R(0.25f, 0.38f), o + u, n);
                    u += w + a * r.R(0.08f, 0.3f);
                }
                float tu = a * r.R(-0.6f, 0.6f), tw = a * r.R(0.3f, 0.4f);
                s.Jag(tu - tw / 2, tu + tw / 2, 0, a * 0.45f, a * r.R(0.85f, 1f), o + 77, n);
                s.Window(tu - a * 0.03f, tu + a * 0.03f, a * 0.4f, a * 0.52f, lit: false);
                s.Hole((u, v) => MathF.Abs(u - tu) < a * 0.04f && v > a * 0.62f && v < a * 0.72f);
                break;
            }
            case Landmark.Temple or Landmark.Monastery:
            {
                // A gable end standing alone, its great window empty to the sky.
                float gu = a * r.R(-0.4f, 0.4f), gw = a * r.R(0.36f, 0.46f), gh = a * r.R(0.62f, 0.72f);
                s.Gable(gu - gw / 2, gu + gw / 2, 0, gh, gh + a * 0.24f);
                float wr = gw * 0.22f, wv = gh * 0.55f;
                s.Hole((u, v) => MathF.Abs(u - gu) < wr && v > gh * 0.25f && (v < wv || (u - gu) * (u - gu) + (v - wv) * (v - wv) * 0.6f < wr * wr * 1.4f));
                // Columns of the nave, broken at different heights.
                int cols = r.I(3, 7);
                float side = r.Chance(0.5f) ? 1 : -1;
                for (int i = 0; i < cols; i++)
                {
                    float u = gu + side * (gw * 0.7f + i * a * 0.2f), h = a * r.R(0.12f, 0.55f);
                    s.Rect(u - a * 0.035f, u + a * 0.035f, 0, h);
                }
                s.Jag(gu - side * gw * 1.6f - a * 0.3f, gu - side * gw * 0.6f, 0, a * 0.05f, a * 0.25f, o, n);
                break;
            }
            case Landmark.Palace or Landmark.School or Landmark.Town:
            {
                float half = a * r.R(0.8f, 1.1f), col = a * r.R(0.14f, 0.2f), ch = a * r.R(0.45f, 0.55f);
                for (float u = -half; u <= half; u += col)
                {
                    float h = n.H((int)(u * 10 + o), 3) < 0.25f ? ch * r.R(0.2f, 0.6f) : ch;
                    s.Rect(u - a * 0.03f, u + a * 0.03f, 0, h);
                }
                float lintel0 = -half * r.R(0.3f, 1f), lintel1 = half * r.R(-0.2f, 0.6f);
                s.Rect(lintel0, lintel1, ch, ch + a * 0.07f);
                // A dome broken open.
                float du = (r.Chance(0.5f) ? -1 : 1) * (half + a * 0.35f), dr = a * 0.3f;
                s.Rect(du - dr, du + dr, 0, a * 0.35f);
                s.Add(du - dr, du + dr, a * 0.35f, a * 0.35f + dr, (u, v) =>
                {
                    float q = (u - du) / dr, b = (v - a * 0.35f) / dr;
                    return q * q + b * b <= 1 && q * q + b * b > 0.6f && q < 0.25f + n.Fbm(o + v * 0.3f, 1, 2) * 0.4f;
                });
                break;
            }
            case Landmark.Pyramid:
            {
                float half = a * 1.1f;
                s.Add(-half, half, 0, a * 0.85f, (u, v) =>
                {
                    float t = MathF.Floor(v / (a * 0.11f));
                    float lim = half * (1 - (t + 0.5f) * 0.11f / 0.85f * 0.85f) - n.Fbm(o + u * 0.3f, t, 2) * a * 0.3f;
                    return MathF.Abs(u) <= lim;
                }, round: true);
                break;
            }
            default:
            {
                float half = a * r.R(0.8f, 1.2f);
                for (float u = -half; u < half;)
                {
                    float w = a * r.R(0.2f, 0.45f);
                    s.Jag(u, u + w, 0, a * 0.05f, a * r.R(0.2f, 0.5f), o + u * 3, n);
                    u += w + a * r.R(0.1f, 0.35f);
                }
                float cu = a * r.R(-0.6f, 0.6f);
                s.Rect(cu - a * 0.06f, cu + a * 0.06f, 0, a * r.R(0.6f, 0.8f));
                s.Hole((u, v) => MathF.Abs(u - cu) < a * 0.025f && v > a * 0.3f && v < a * 0.4f);
                break;
            }
        }
    }

    static void Mine(Sil s, float a, Rng r)
    {
        float hu = a * r.R(-0.3f, 0.3f), hh = a * r.R(0.8f, 0.95f), leg = MathF.Max(0.3f, a * 0.03f);
        s.Leg(hu - a * 0.26f, 0, hu - a * 0.04f, hh, leg);
        s.Leg(hu + a * 0.26f, 0, hu + a * 0.04f, hh, leg);
        s.Leg(hu - a * 0.18f, hh * 0.3f, hu + a * 0.18f, hh * 0.3f, leg * 0.8f);
        s.Leg(hu - a * 0.12f, hh * 0.6f, hu + a * 0.12f, hh * 0.6f, leg * 0.8f);
        s.Leg(hu - a * 0.18f, hh * 0.3f, hu + a * 0.12f, hh * 0.6f, leg * 0.6f);
        s.Ring(hu, hh, a * 0.11f, leg * 0.9f);
        s.Leg(hu, hh, hu + a * 0.55f, a * 0.25f, leg * 0.5f);
        s.Gable(hu + a * 0.35f, hu + a * 0.75f, 0, a * 0.22f, a * 0.34f);
        s.Rect(hu + a * 0.78f, hu + a * 0.84f, 0, a * 0.62f);
        s.Window(hu + a * 0.45f, hu + a * 0.55f, a * 0.06f, a * 0.14f);
        float side = r.Chance(0.5f) ? -1 : 1;
        s.Rise(hu - side * a * r.R(0.8f, 1.1f), a * r.R(0.4f, 0.6f), 0, a * r.R(0.22f, 0.34f));
        s.Rise(hu - side * a * r.R(1.4f, 1.8f), a * r.R(0.3f, 0.45f), 0, a * r.R(0.14f, 0.22f));
    }

    static void Stones(Sil s, float a, Rng r)
    {
        float half = a * r.R(1.1f, 1.4f), rise = a * r.R(0.12f, 0.2f);
        s.Rise(0, half * 1.3f, 0, rise);
        int nStones = r.I(6, 10);
        for (int i = 0; i < nStones; i++)
        {
            float u = -half + 2 * half * (i + r.R(0.2f, 0.8f)) / nStones, w = a * r.R(0.05f, 0.1f), h = a * r.R(0.25f, 0.55f);
            float lean = r.R(-0.12f, 0.12f) * h;
            float v0 = rise * MathF.Sqrt(MathF.Max(0, 1 - u * u / (half * half * 1.69f))) * 0.9f;
            s.Add(u - w, u + w + MathF.Abs(lean), v0 - 0.3f, v0 + h, (x, v) => MathF.Abs(x - u - lean * (v - v0) / h) <= w / 2 * (1 - 0.25f * (v - v0) / h));
        }
        if (r.Chance(0.6f))
        {
            float tu = a * r.R(-0.4f, 0.4f), th = a * r.R(0.55f, 0.7f);
            s.Rect(tu - a * 0.16f, tu - a * 0.08f, rise * 0.8f, rise * 0.8f + th);
            s.Rect(tu + a * 0.08f, tu + a * 0.16f, rise * 0.8f, rise * 0.8f + th);
            s.Rect(tu - a * 0.2f, tu + a * 0.2f, rise * 0.8f + th, rise * 0.8f + th + a * 0.08f);
        }
    }

    static void Barrows(Sil s, float a, Rng r)
    {
        float u = -a * r.R(1.2f, 1.6f);
        for (int i = 0; i < r.I(3, 6); i++)
        {
            float rr = a * r.R(0.3f, 0.55f);
            s.Rise(u + rr, rr, 0, a * r.R(0.14f, 0.24f));
            if (r.Chance(0.5f))
            {
                float pu = u + rr * r.R(0.6f, 1.4f), ph = a * r.R(0.25f, 0.4f);
                s.Rect(pu - a * 0.025f, pu + a * 0.025f, a * 0.1f, a * 0.1f + ph);
                if (r.Chance(0.4f)) s.Rect(pu - a * 0.08f, pu + a * 0.08f, a * 0.1f + ph * 0.7f, a * 0.1f + ph * 0.78f);
            }
            u += rr * 2 * r.R(0.8f, 1.2f);
        }
    }

    static void Wreck(Sil s, float a, Rng r)
    {
        float half = a * r.R(0.8f, 1.1f), hh = a * r.R(0.3f, 0.4f), tilt = r.R(-0.15f, 0.15f);
        s.Add(-half, half, 0, hh * 1.3f, (u, v) =>
        {
            float q = u / half;
            float keel = hh * (1 - q * q * 0.7f) + tilt * u;
            return v <= keel && v >= -0.2f;
        }, round: true);
        for (float u = -half * 0.7f; u < half * 0.7f; u += a * 0.12f)
            s.Leg(u, hh * 0.8f, u + a * 0.05f, hh + a * r.R(0.12f, 0.25f), MathF.Max(0.25f, a * 0.025f));
        float mu = a * r.R(-0.3f, 0.3f);
        s.Leg(mu, hh, mu + a * r.R(0.25f, 0.5f), hh + a * r.R(0.5f, 0.75f), MathF.Max(0.3f, a * 0.04f));
    }

    // ── Painting ─────────────────────────────────────────────────────────────

    static void Paint(Land l, Sil s, float cx, float baseY, float near, Landmark kind)
    {
        if (s.S.Count == 0) return;
        var c = l.C; var N = l.N; var Li = l.Li;
        float u0 = s.S.Min(x => x.U0), u1 = s.S.Max(x => x.U1), v1 = s.S.Max(x => x.V1);
        var (sl, sy, sp) = l.Far(0.95f);
        // Farther is paler; nearer is a dark silhouette with some stone in it.
        float l0 = sl * (0.6f - 0.36f * near) + 0.05f + 0.06f * near;
        float earthL = sl * (0.72f - 0.3f * near) + 0.05f;
        float yT = sy * (0.55f - 0.25f * near), pT = MathF.Max(sp * 0.75f, Li.Dark ? 0.55f : near * 0.15f);
        float sun = l.Sun.x > -50 ? (l.Sun.x >= cx ? 1 : -1) : 1;
        byte m = c.Mat($"landmark{c.Mats.Count}", near > 0.55f ? Ramps.Stone : new[] { " ", ".", "·", ":", "∙", "▒" }, Edge.Contour, 2 + (int)(near * 3), bg: 0.8f);
        byte earth = c.Mat($"landmarkEarth{c.Mats.Count}", Ramps.Far, Edge.Contour, 2, bg: 1.2f);
        float o = c.Sub("landmark-tex").R(0, 100);
        var shapes = s.S;
        Sil.Shape Hit(float u, float v)
        {
            for (int i = shapes.Count - 1; i >= 0; i--)
            {
                var sh = shapes[i];
                if (u < sh.U0 || u > sh.U1 || v < sh.V0 || v > sh.V1) continue;
                if (sh.In(u, v))
                {
                    foreach (var h in s.Holes) if (h(u, v)) return null;
                    return sh;
                }
            }
            return null;
        }
        // The edge against the sky catches the light: the moon's at night, the low sun's at dawn and dusk.
        float rimL = Li.Dark ? 0.26f : Li.Low ? 0.22f : 0.1f;
        var (rimY, rimP) = Li.Dark ? (0f, 0.75f) : Li.Low ? (0.6f, 0.3f) : (yT, pT);
        float rimW = MathF.Max(0.35f, 0.5f * l.K);
        c.Paint((float x, float y, ref Px p) =>
        {
            float u = x - cx, v = baseY - y;
            var hit = Hit(u, v);
            if (hit == null) return;
            float tex = N.Fbm(o + x * 0.7f, y * 0.9f, 2);
            bool rim = Hit(u, v + rimW) == null || Hit(u + sun * rimW, v) == null;
            if (hit.Earth)
            {
                p.M = earth;
                p.L = earthL * (0.85f + 0.3f * tex) * (0.45f + 0.55f * Li.K) + (rim ? rimL * 0.6f : 0.03f);
                p.Y = rim ? rimY : yT; p.P = rim ? rimP : pT;
                return;
            }
            float w2 = MathF.Max(0.5f, (hit.U1 - hit.U0) / 2), side = (u - (hit.U0 + hit.U1) / 2) / w2 * sun;
            float lum = l0 * (0.82f + 0.25f * tex);
            if (hit.Round) lum *= 0.78f + 0.42f * Math.Clamp(0.5f + side * 0.6f, 0, 1);
            else if (side > 0.7f) lum *= 1.18f;
            if (near > 0.5f && ((v * 1.1f) % 1f) < 0.12f) lum *= 0.85f;
            lum = lum * (0.45f + 0.55f * Li.K) + 0.02f + (Li.Dark ? 0.05f : 0);
            foreach (var w in s.Win)
                if (u >= w.u0 && u <= w.u1 && v >= w.v0 && v <= w.v1) { lum *= 0.45f; break; }
            p.M = m; p.L = rim ? MathF.Max(lum, rimL) : lum;
            p.Y = rim ? rimY : yT; p.P = rim ? rimP : pT;
        }, cx + u0 - 1, baseY - v1 - 1, cx + u1 + 1, baseY + 0.6f);

        // The windows lit after dark: which ones from a stream of their own, so the hour moves nothing.
        if (Li.Dark || Li.Low)
        {
            bool inhabited = kind is not (Landmark.Ruin or Landmark.Sanctuary or Landmark.BurialField or Landmark.Wreck or Landmark.Pyramid);
            if (!inhabited) return;
            var lr = c.Sub("landmark-lights");
            float share = Li.Dark ? 0.55f : 0.3f;
            foreach (var w in s.Win)
            {
                if (!w.lit || !lr.Chance(share)) continue;
                float wx = cx + (w.u0 + w.u1) / 2, wy = baseY - (w.v0 + w.v1) / 2;
                c.Glow(wx, wy, MathF.Max(1f, (w.u1 - w.u0) * 1.5f), Li.Dark ? 0.4f : 0.22f, 1, 0);
                c.Paint((float x, float y, ref Px p) =>
                {
                    p.L = MathF.Max(p.L, Li.Dark ? 0.9f : 0.7f); p.Y = 0.95f; p.P = 0;
                }, cx + w.u0, baseY - w.v1, cx + w.u1, baseY - w.v0);
                if (w.u1 - w.u0 < 1.2f) c.Stamp((int)wx, (int)wy, '▪', Li.Dark ? 1f : 0.8f, 1, 0);
            }
        }
    }
}
