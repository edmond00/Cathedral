#nullable disable
namespace Cathedral.Game.AreaArt;

public enum HollowLight { Dark, Lamp, Mouth, Glow, Shaft }

/// <summary>
/// The underground kit: a passage or a chamber seen along its length. Every point of the picture is
/// a depth along the passage (<see cref="DepthAt"/>), from the near cross-section at the frame's
/// edge to the far end; the rock, its texture and its light are functions of that depth. Light is
/// what makes a hole a picture, so a hollow always has one: a lamp somewhere along it, the daylight
/// of a mouth at the far end, a glow (fungus, crystal, ice), or a shaft of light from above.
/// </summary>
public sealed class Hollow
{
    public readonly Canvas C;
    public readonly Rng R;
    public readonly Noise N;
    public readonly Light Li;
    public readonly Tod Tod;
    public readonly int W, H;
    public readonly float K;
    public float Vx, Vy, A, B, ZMax;
    public HollowLight Lit = HollowLight.Lamp;
    public float LampZ = 2f;
    /// <summary>0 a smooth arch (a mine, a tunnel), 1 a ragged natural cave.</summary>
    public float Ragged = 0.6f;
    /// <summary>How flat the roof is against the walls (1 a round tube).</summary>
    public float Roof = 1.3f;
    public readonly List<string> Notes = new();

    public Hollow(Canvas c, Tod tod)
    {
        C = c; R = c.Rng; N = c.N; Tod = tod; Li = new Light(tod);
        W = c.W; H = c.H; K = W / 80f;
        Vx = W * R.R(0.4f, 0.6f); Vy = H * R.R(0.38f, 0.5f);
        A = W * 0.52f; B = H * 0.58f;
        ZMax = R.R(5, 8);
    }

    public string Caption => string.Join(", ", Notes.Count == 0 ? new[] { "underground" } : Notes.ToArray());

    byte M(string name, string[] ramp, Edge e, int z, float bg = 1f) => C.Mat(name, ramp, e, z, bg: bg);

    float _o;

    /// <summary>Depth along the passage at a point: 1 at the near cross-section, ZMax at the far end.</summary>
    public float DepthAt(float x, float y)
    {
        float dx = (x - Vx) / A, dy = (y - Vy) / B;
        float ang = MathF.Atan2(dy, dx);
        float wob = 1 + (N.Fbm(_o + ang * 2.2f, 1, 3) - 0.5f) * Ragged * 0.6f;
        float rho = MathF.Pow(MathF.Pow(MathF.Abs(dx), 4) + MathF.Pow(MathF.Abs(dy), 4) * (dy < 0 ? Roof : 1), 0.25f) / wob;
        return 1 / MathF.Max(rho, 1e-3f);
    }

    public bool IsFloor(float x, float y)
    {
        float dx = (x - Vx) / A, dy = (y - Vy) / B;
        return dy > 0 && MathF.Abs(dy) > MathF.Abs(dx) * 0.85f;
    }

    /// <summary>The light at a depth along the passage.</summary>
    public float LightAt(float z)
    {
        float l = Lit switch
        {
            HollowLight.Lamp => MathF.Max(0.05f, 1.3f / (1 + MathF.Pow(MathF.Abs(z - LampZ), 2) * 0.25f)),
            HollowLight.Mouth => 0.5f / (1 + z * 0.22f) + 0.5f * MathF.Pow(MathF.Min(1, z / ZMax), 1.4f) * MouthDay,
            HollowLight.Glow => 0.35f / (1 + z * 0.25f) + 0.55f * MathF.Pow(MathF.Min(1, z / ZMax), 1.6f),
            HollowLight.Shaft => 0.25f / (1 + z * 0.2f) + 0.8f / (1 + MathF.Pow(z - ZMax * 0.5f, 2) * 0.15f) * MouthDay
                + 0.3f * MathF.Pow(MathF.Min(1, z / ZMax), 1.6f) * MouthDay,
            _ => 0.3f / (1 + z * 0.3f),
        };
        return l;
    }

    /// <summary>How bright daylight from outside is at this hour (a mouth, a shaft).</summary>
    public float MouthDay => Tod switch { Tod.Day => 1f, Tod.Night => 0.25f, _ => 0.65f };

    (float y, float p) Tint(float z)
    {
        return Lit switch
        {
            HollowLight.Lamp => (0.7f / (1 + MathF.Abs(z - LampZ) * 0.5f), 0.3f),
            HollowLight.Glow => (0.05f, 0.7f),
            HollowLight.Mouth or HollowLight.Shaft => (Li.Y * 0.6f, MathF.Max(0.2f, Li.P)),
            _ => (0, 0.4f),
        };
    }

    /// <summary>Walls, roof and floor along the passage; the far end in its own light.</summary>
    public void Passage(WallKind walls = WallKind.Rock, FloorKind floor = FloorKind.Rock, float frames = 0f)
    {
        _o = R.R(0, 100);
        string[] rr = walls switch
        {
            WallKind.Ice => Ramps.Ice,
            WallKind.Ashlar or WallKind.Brick => Ramps.Stone,
            _ => new[] { " ", ".", ":", ";", "=", "%", "#", "@" },
        };
        // One material for the rock: shards change its light, not its material, or every shard
        // boundary would draw a contour and the passage would dissolve into lines.
        byte rockM = M("hrock", rr, Edge.Contour, 3);
        byte[] rocks = { rockM, rockM, rockM };
        byte end = M("hend", new[] { " ", " ", ".", "·", "∙" }, Edge.Contour, 0, bg: 1.5f);
        byte fl = M("hfloor", floor switch
        {
            FloorKind.Water => Ramps.Water,
            FloorKind.Sand => Ramps.Sand,
            FloorKind.Earth => Ramps.Soil,
            _ => new[] { " ", ".", ",", ":", "∙", "°" },
        }, Edge.None, 1, bg: floor == FloorKind.Water ? 1.3f : 1f);
        byte timber = M("htimber", Ramps.Wood, Edge.Box, 4);
        float every = R.R(1.8f, 2.6f);
        C.Paint((float x, float y, ref Px p) =>
        {
            float z = DepthAt(x, y);
            float light = LightAt(z);
            var (ty, tp) = Tint(z);
            // A far end in no light of its own is the passage going on into the dark: it is drawn on,
            // fading, and only its last throat is black. Cut off at ZMax it read as a hole in the picture.
            bool lightEnd = Lit is HollowLight.Mouth or HollowLight.Glow;
            if (!lightEnd && z > ZMax)
            {
                light *= 1 / (1 + (z - ZMax) * 0.35f);
                if (z > ZMax * 2.6f) { p.M = end; p.L = 0.01f; p.Y = 0; p.P = 0.3f; return; }
            }
            if (lightEnd && z > ZMax)
            {
                p.M = end;
                p.L = Lit switch
                {
                    HollowLight.Mouth => (0.35f + 0.5f * MouthDay) * (0.75f + 0.25f * N.Fbm(x * 0.3f, y * 0.3f, 3)),
                    HollowLight.Glow => 0.6f + 0.3f * N.Fbm(x * 0.4f, y * 0.4f, 3),
                    _ => 0.02f,
                };
                if (Lit == HollowLight.Mouth) { var (sl, sy, sp) = Sky.At(Tod, 0.8f); p.Y = sy; p.P = sp; }
                else { p.Y = 0; p.P = Lit == HollowLight.Glow ? 0.9f : 0.3f; }
                return;
            }
            float ang = MathF.Atan2((y - Vy) / B, (x - Vx) / A);
            float tex = N.Fbm(ang * 6 + 10, z * 1.4f, 4);
            if (IsFloor(x, y))
            {
                float lat = (x - Vx) / MathF.Max(y - Vy, 1e-3f);
                float pat = floor == FloorKind.Water ? 0.5f + 0.7f * N.Fbm(x * 0.1f * z, y * 0.9f * z * 0.4f, 3) : 0.6f + 0.6f * N.Fbm(lat * 3, z * 0.9f, 3);
                p.M = fl; p.L = (0.06f + light * 0.5f) * pat; p.Y = ty; p.P = floor == FloorKind.Water ? MathF.Max(tp, 0.4f) : tp;
                if (floor == FloorKind.Water && Lit == HollowLight.Mouth)
                {
                    float col = MathF.Max(0, 1 - MathF.Abs(lat) / (0.22f + 0.08f * N.Value(x * 0.35f, y * 1.6f)));
                    p.L += col * (0.2f + 0.4f * (MathF.Sin(y * 2.2f) * 0.5f + 0.5f)) * MathF.Min(1, z / 4) * MouthDay;
                }
                return;
            }
            if (frames > 0)
            {
                float f = z / every - MathF.Floor(z / every);
                float thick = MathF.Max(0.12f, 0.025f * z * z) / every;
                if (f < thick && z > 0.9f) { p.M = timber; p.L = 0.05f + light * 0.45f; p.Y = MathF.Max(ty, 0.35f); p.P = tp; return; }
            }
            var (d1, d2, id) = N.Voronoi(ang * 4 + 50, z * 1.2f);
            float joint = Math.Clamp((d2 - d1) * 3, 0, 1);
            p.M = rocks[id % 3];
            float lum = (0.04f + light * (0.5f + 0.5f * tex) * (0.55f + 0.45f * joint));
            if (walls == WallKind.Ice) { lum = lum * 0.8f + 0.12f; tp = MathF.Max(tp, 0.35f); }
            p.L = lum; p.Y = ty; p.P = tp;
        });
        if (Lit == HollowLight.Lamp)
        {
            // The lamp hangs from the roof at its depth.
            float ly = Vy - B / LampZ * 0.75f, lx = Vx + A / LampZ * 0.3f;
            C.Glow(lx, ly + 1, 6 * K, 0.4f, 1, 0);
            C.StampText((int)lx - 1, (int)ly, "(◘)", 1f, 1f);
            C.Stamp((int)lx, (int)ly - 1, '|', 0.4f, 0.4f);
            Notes.Add("lamp");
        }
        if (Lit == HollowLight.Shaft)
        {
            // A column of daylight falling from a hole in the roof.
            float sx = Vx + R.R(-A * 0.15f, A * 0.15f), w = R.R(2, 4) * K;
            C.Paint((float x, float y, ref Px p) =>
            {
                float d = MathF.Abs(x - sx - (y - Vy) * 0.15f) / w;
                if (d > 1) return;
                float k = (1 - d) * 0.35f * MouthDay;
                p.L = MathF.Min(1, p.L + k); p.Y = MathF.Max(p.Y, Li.Dark ? 0 : 0.5f); p.P = MathF.Max(p.P, Li.Dark ? 0.6f : 0);
            }, 0, 0, W, H);
            Notes.Add("shaft of light");
        }
        if (Lit == HollowLight.Mouth) Notes.Add(Li.Dark ? "night at the mouth" : "daylight at the mouth");
        if (Lit == HollowLight.Glow) Notes.Add("glow");
    }

    /// <summary>Stalactites hanging from the roof and stalagmites rising from the floor.</summary>
    public void Dripstone(int n, bool ice = false)
    {
        byte m = M("drip", ice ? Ramps.Ice : new[] { " ", ".", ":", "|", "¦", "▼" }, Edge.Contour, 5);
        var r = C.Sub("dripstone");
        for (int i = 0; i < n; i++)
        {
            float x = r.R(0, W);
            bool up = r.Chance(0.4f);
            // Find the roof (or the floor) at this column: the first point inside the passage.
            float y0 = up ? H - 1 : 0;
            float step = up ? -0.5f : 0.5f;
            float y = y0;
            while (y >= 0 && y < H && DepthAt(x, y) < 1.05f) y += step;
            float z = DepthAt(x, y);
            float len = r.R(2, 6) * K / MathF.Max(1, z * 0.5f), w = r.R(0.6f, 1.4f) * K / MathF.Max(1, z * 0.4f);
            float l = LightAt(z) * 0.6f + 0.05f;
            C.Paint((float px, float py, ref Px p) =>
            {
                float t = up ? (y - py) / len : (py - y) / len;
                if (t < 0 || t > 1) return;
                if (MathF.Abs(px - x) > w * (1 - t)) return;
                p.M = m; p.L = l * (0.7f + 0.5f * (1 - t)); p.Y = 0.05f; p.P = ice ? 0.35f : 0.15f;
            }, x - w - 1, up ? y - len - 1 : y - 1, x + w + 1, up ? y + 1 : y + len + 1);
        }
        Notes.Add(ice ? "icicles" : "dripstone");
    }

    /// <summary>Glyphs scattered over the walls or floor (crystals, fungus, bones, ore), lit by depth.</summary>
    public void Specks(string glyphs, float density, bool onFloor, float y = 0, float p = 0.3f, bool glow = false)
    {
        var r = C.Sub("specks" + glyphs);
        for (int cy = 0; cy < H; cy++)
            for (int cx = 0; cx < W; cx++)
            {
                float z = DepthAt(cx + 0.5f, cy + 0.5f);
                if (z > ZMax || IsFloor(cx + 0.5f, cy + 0.5f) != onFloor) continue;
                if (!r.Chance(density / MathF.Max(1, z * 0.4f))) continue;
                float l = glow ? 0.9f : MathF.Min(1, LightAt(z) * 0.8f + 0.12f);
                if (glow) C.Glow(cx, cy, (2.5f + 4f / z) * K, 0.2f, y, p);
                C.Stamp(cx, cy, glyphs[r.I(0, glyphs.Length)], l, y, p);
            }
    }
}

/// <summary>An underground place composed with the <see cref="Hollow"/> kit.</summary>
public abstract class HollowArt : AreaArtGenerator
{
    protected sealed override string Draw(Canvas c, Tod tod)
    {
        var h = new Hollow(c, tod);
        Compose(h);
        return h.Caption;
    }

    protected abstract void Compose(Hollow h);
}
