#nullable disable
namespace Cathedral.Game.AreaArt;

public sealed class CliffArt : AreaArtGenerator
{

    protected override string Draw(Canvas c, Tod tod)
    {
        int W = c.W, H = c.H; uint seed = c.Seed;
        var rng = c.Rng; var N = c.N;
        float horizon = H * rng.R(0.52f, 0.62f);

        Sky.Paint(c, tod, horizon);
        Sky.Stars(c, tod, horizon, 70);
        float orbX = rng.R(W * 0.6f, W * 0.85f); // kept so the layout stream is unchanged
        var orb = Sky.Heavens(c, tod, horizon);
        float cover = rng.R(0.3f, 0.5f);
        Sky.Clouds(c, tod, 1, horizon * 0.8f, tod == Tod.Night ? (orb.jelly ? 0.12f : 0.35f) : cover, tod == Tod.Night ? null : (orb.x, orb.y, orb.r));

        // A far headland across the water, paled by distance.
        var (sl, sy, sp) = Sky.At(tod, 0.95f);
        byte far = c.Mat("far", Sky.FarRamp, Edge.Contour, 2, bg: 1.4f);
        Sky.Ridge(c, far, horizon + 0.3f, rng.R(2, 5), 0.05f, (x, y) => sl * 0.7f + 0.05f, sy * 0.5f, MathF.Max(sp, 0.25f), W * 0.45f, W, horizon + 0.3f);

        // Sea: horizontal swell, widening towards the viewer, and the orb's broken reflection.
        byte sea = c.Mat("sea", Sky.WaterRamp, Edge.None, 1, bg: 1.3f);
        float ox = rng.R(0, 100);
        c.Paint((float x, float y, ref Px p) =>
        {
            float d = (y - horizon) / (H - horizon);
            float z = 1 / (d + 0.08f);
            float wave = N.Fbm(ox + x * 0.07f * z * 0.3f, y * 1.1f * z * 0.25f, 4);
            float l = sl * (0.55f + 0.25f * (1 - d)) * (0.55f + 0.8f * wave);
            float yy = sy * 0.7f, pp = MathF.Max(sp, 0.35f);
            float dx = MathF.Abs(x - orb.x) / (orb.r * (1.2f + d * 2.5f));
            if (dx < 1 && wave > 0.45f)
            {
                float k = (1 - dx) * (wave - 0.45f) * 3;
                l = MathF.Min(1, l + k * 0.9f);
                if (tod == Tod.Night) pp = MathF.Max(pp, 0.4f); else yy = MathF.Max(yy, k);
            }
            p.M = sea; p.L = l; p.Y = yy; p.P = pp;
        }, 0, horizon, W, H);

        // The cliff: a jagged face falling from a turf brink into the sea.
        float brinkX = W * rng.R(0.38f, 0.5f);
        float topY = H * rng.R(0.12f, 0.24f);
        float oc = rng.R(0, 100), lean = rng.R(-2, 7);
        Func<float, float> faceX = y =>
        {
            float t = (y - topY) / (H - topY);
            float ledge = MathF.Floor(N.Value(oc, y * 0.22f) * 4) * 1.8f;
            return brinkX - 2 + (N.Fbm(oc + y * 0.09f, 3.3f, 4) - 0.5f) * 12 + ledge + t * lean;
        };
        Func<float, float> topOf = x => MathF.Max(1.5f, topY - (brinkX - x) * 0.18f + (N.Fbm(oc + x * 0.1f, 9, 3) - 0.5f) * 3);
        // The face is built of shards, each a flat plane facing its own way. Three materials
        // alternate between neighbouring shards so the converter draws their joints as lines.
        string[] rockRamp = { " ", ".", ":", ";", "=", "≡", "#", "@" };
        byte[] rocks = { c.Mat("rockA", rockRamp, Edge.Contour, 6, bg: 1.4f), c.Mat("rockB", rockRamp, Edge.Contour, 5, bg: 1.4f), c.Mat("rockC", rockRamp, Edge.Contour, 4, bg: 1.4f) };
        float bright = tod switch { Tod.Day => 0.8f, Tod.Dawn => 0.7f, Tod.Dusk => 0.6f, _ => 0.4f };
        float shardW = rng.R(4.5f, 6.5f), shardH = rng.R(2.5f, 3.5f);
        c.Paint((float x, float y, ref Px p) =>
        {
            if (x > faceX(y) || y < topOf(x)) return;
            var (d1, d2, id) = N.Voronoi(oc + x / shardW, y / shardH);
            // A shard's facing: mostly towards the light on the seaward side.
            float face = ((id >> 3) & 0xFF) / 255f;
            float seaward = Math.Clamp(1 - (faceX(y) - x) / 14f, 0, 1);
            float facet = Math.Clamp(face * 0.75f + seaward * 0.45f, 0, 1);
            float joint = Math.Clamp((d2 - d1) * 3f, 0, 1);       // darker in the cracks between shards
            float grain = N.Fbm(x * 0.7f, y * 1.4f, 2);
            float wet = y > horizon ? 0.6f : 1f;
            p.M = rocks[id % 3];
            p.L = (0.12f + bright * facet * (0.55f + 0.45f * joint) + 0.12f * grain) * wet;
            p.Y = tod is Tod.Dawn or Tod.Dusk ? 0.7f * facet : tod == Tod.Day ? 0.12f : 0f;
            p.P = tod == Tod.Night ? 0.6f : tod == Tod.Dusk ? 0.45f * (1 - facet) : 0f;
        }, 0, 0, brinkX + 14, H);

        // Cracks and strata seams cut into the face.
        byte crack = c.Mat("crack", new[] { "." }, Edge.Linear, 7);
        for (int i = 0; i < 9; i++)
        {
            float y = rng.R(topY + 3, H - 2), x = rng.R(2, faceX(y) - 3);
            float len = rng.R(4, 12);
            for (int s = 0; s < 6 && y < H; s++)
            {
                float nx = x + rng.R(-2.2f, 2.2f), ny = y + len / 6;
                if (nx > faceX(ny) - 1) break;
                c.Line(crack, x, y, nx, ny, 0.55f, 0.06f);
                x = nx; y = ny;
            }
        }
        for (int i = 0; i < 6; i++)
        {
            float y = rng.R(topY + 4, horizon + 4), x0 = rng.R(0, W * 0.2f), x1 = MathF.Min(faceX(y) - 1, x0 + rng.R(6, 18));
            c.Line(crack, x0, y, x1, y + rng.R(-1.2f, 1.2f), 0.5f, 0.07f);
        }

        // Turf on the brink, tufts hanging over the edge.
        byte turf = c.Mat("turf", new[] { " ", ",", "'", "\"", "ʷ", "ψ" }, Edge.Contour, 8);
        c.Paint((float x, float y, ref Px p) =>
        {
            float t = topOf(x);
            float depth = 1.2f + N.Fbm(x * 0.4f, 7, 2) * 1.8f;
            if (y < t - 0.9f || y > t + depth || x > faceX(y) + 0.6f) return;
            p.M = turf; p.L = (0.25f + 0.4f * N.Fbm(x * 0.7f, y * 0.7f, 2)) * (bright + 0.2f);
            p.Y = tod is Tod.Dawn or Tod.Dusk ? 0.6f : 0.1f; p.P = tod == Tod.Night ? 0.5f : 0f;
        }, 0, topY - 5, brinkX + 6, topY + 8);

        // Surf where the face meets the sea.
        for (float y = horizon + 1; y < H; y += 1)
        {
            int fx = (int)faceX(y);
            for (int k = 0; k < 3; k++)
                if (rng.Chance(0.55f)) c.Stamp(fx + 1 + k, (int)y, rng.Pick('°', '*', '~', '·', '≈'), 0.75f - k * 0.15f, 0, tod == Tod.Night ? 0.4f : 0);
        }

        int birds = rng.I(3, 7);
        if (tod != Tod.Night) Sky.Birds(c, birds, W * 0.55f, W * 0.9f, horizon * 0.2f, horizon * 0.6f, tod == Tod.Day ? 0.2f : 0.1f);
        var nr = c.Sub("shore window");
        if (tod == Tod.Night && nr.Chance(0.7f)) // a lit window on the far shore
        {
            int lx = (int)nr.R(W * 0.6f, W * 0.95f);
            c.Glow(lx, horizon - 0.5f, 3, 0.35f, 1, 0);
            c.Stamp(lx, (int)(horizon - 0.3f), '▪', 1f, 1f, 0);
        }

        return $"{tod.ToString().ToLower()}{Sky.Caption(orb.light, tod, orb.jelly)}";
    }
}

public sealed class ThicketArt : AreaArtGenerator
{

    protected override string Draw(Canvas c, Tod tod)
    {
        int W = c.W, H = c.H; uint seed = c.Seed;
        var rng = c.Rng; var N = c.N;
        bool fog = rng.Chance(0.4f);
        float light = tod switch { Tod.Day => 1f, Tod.Dawn => 0.9f, Tod.Dusk => 0.75f, _ => 0.55f };
        float lY = tod is Tod.Dawn or Tod.Day ? 0.8f : 0.2f, lP = tod is Tod.Dusk or Tod.Night ? 0.8f : 0f;
        bool night = tod == Tod.Night;

        // Deep wood: a dim gradient, with a pale opening where the canopy parts.
        byte air = c.Mat("air", Sky.SkyRamp, Edge.None, 0, bg: 1.8f);
        float gapX = rng.R(W * 0.25f, W * 0.75f), gapY = rng.R(H * 0.1f, H * 0.35f);
        c.Paint((float x, float y, ref Px p) =>
        {
            float dx = (x - gapX) / (W * 0.35f), dy = (y - gapY) / (H * 0.45f);
            float open = MathF.Max(0, 1 - MathF.Sqrt(dx * dx + dy * dy));
            p.M = air; p.L = 0.1f + open * 0.85f * light; p.Y = lY * open; p.P = MathF.Max(lP * 0.8f, 0.3f * (1 - open));
        });

        // Trunks behind the brush.
        byte trunk = c.Mat("trunk", new[] { " ", ".", ":", "|", "║", "█" }, Edge.Contour, 2);
        int trunks = rng.I(2, 5);
        for (int i = 0; i < trunks; i++)
        {
            float tx = rng.R(0, W), tw = rng.R(1.2f, 3.2f), lean = rng.R(-0.08f, 0.08f);
            float d = rng.R(0.3f, 1f);
            c.Paint((float x, float y, ref Px p) =>
            {
                float cx = tx + lean * (H - y);
                float u = (x - cx) / tw;
                if (MathF.Abs(u) > 1) return;
                float bark = N.Fbm(x * 1.5f, y * 0.25f, 3);
                p.M = trunk; p.L = (0.1f + 0.25f * d * (1 - u) * 0.5f + 0.12f * bark) * light;
                p.Y = lY * 0.3f; p.P = MathF.Max(lP * 0.6f, 0.15f);
            }, tx - tw - H * 0.1f, 0, tx + tw + H * 0.1f, H);
        }

        if (night)
        {
            var mr = c.Sub("glade moon");
            byte body = c.Mat("body", Sky.BodyRamp, Edge.Contour, 1, bg: 1.6f);
            byte bring = c.Mat("ring", new[] { "." }, Edge.Linear, 1);
            float br = mr.R(2.2f, 3.2f) * W / 80f;
            // Where the trunks leave the most open sky near the gap.
            float bestX = gapX, bestY = gapY, best = -1;
            for (int k = 0; k < 8; k++)
            {
                float qx = gapX + mr.R(-W * 0.15f, W * 0.15f), qy = MathF.Max(br + 1, gapY + mr.R(-4, 2));
                int open = 0;
                for (int j = -2; j <= 2; j++) for (int i = -2; i <= 2; i++) if (c.At(qx + i * br * 0.5f, qy + j * br * 0.4f).M == air) open++;
                if (open > best) { best = open; bestX = qx; bestY = qy; }
            }
            var egg = Sky.RandomBody(mr, mr.Chance(0.5f) ? Sky.BodyKind.Egg : Sky.BodyKind.Ringed, bestX, bestY, br);
            egg.Pt = 0.8f; egg.Yt = 0;
            c.Glow(egg.X, egg.Y, br * 5, 0.25f, 0, 0.8f);
            Sky.DrawBody(c, body, bring, egg, 1f, H);
            for (int i = 0; i < 8; i++) c.StampLit(air, (int)(gapX + mr.R(-W * 0.18f, W * 0.18f)), (int)mr.R(0, gapY + 3), mr.Pick('·', '+', '.'), 1f, 0, 0.5f);
        }

        // Foliage as clumps: each a small sphere lit from above, so every bush reads as a volume.
        // Clumps crowd the frame's edges and the ground and leave the glade open; the nearer
        // ones come later, larger and darker. Two materials alternate so clump edges draw.
        byte[] leaves = { c.Mat("leafA", Sky.FoliageRamp, Edge.Contour, 3, bg: 1.2f), c.Mat("leafB", Sky.FoliageRamp, Edge.Contour, 4, bg: 1.2f) };
        int clumps = 170;
        float lx = -0.45f, ly = -0.8f; // light direction, from above and the gap's side
        if (gapX > W / 2) lx = -lx;
        for (int i = 0; i < clumps; i++)
        {
            float t = i / (float)clumps;                // 0 far .. 1 near
            float x = rng.R(-4, W + 4), y = rng.R(-3, H + 3);
            float dx = (x - gapX) / (W * 0.5f), dy = (y - gapY) / (H * 0.7f);
            float openness = 1 - MathF.Min(1, MathF.Sqrt(dx * dx + dy * dy)); // 1 in the glade
            if (rng.F() < openness * 1.6f - 0.1f && y < H * 0.75f) continue;
            float r = rng.R(2.2f, 3.8f) * (0.8f + t * 0.8f);
            float shade = (1.25f - t * 0.6f) * light;   // far clumps lit, near ones in shadow
            if (night) shade = (0.9f - t * 0.75f) * light; // at night the near brush is a silhouette
            float yy = lY * (1 - t) * 0.7f, pp = MathF.Max(lP * 0.7f, t * 0.35f);
            byte m = leaves[i & 1];
            float cx0 = x, cy0 = y;
            // A second light: the glade itself. The side of each clump that faces it catches a rim.
            float gx = gapX - x, gy = gapY - y, gl = MathF.Max(1e-3f, MathF.Sqrt(gx * gx + gy * gy));
            gx /= gl; gy /= gl;
            float rimK = (night ? 0.75f : 0.35f) * (1 - openness * 0.5f) * (1.1f - t * 0.5f);
            c.Paint((float px, float py, ref Px p) =>
            {
                float u = (px - cx0) / r, v = (py - cy0) / (r * 0.8f);
                float d2 = u * u + v * v;
                float lumpy = 1 + (N.Value(px * 1.3f, py * 1.3f) - 0.5f) * 0.5f;
                if (d2 > lumpy) return;
                float nz = MathF.Sqrt(MathF.Max(0, 1 - d2));
                float lit = Math.Clamp((u * lx + v * ly) * 0.6f + nz * 0.5f, 0, 1);
                float dl = MathF.Sqrt(d2) + 1e-3f;
                float rim = MathF.Max(0, (u * gx + v * gy) / dl - 0.2f) * 1.25f * MathF.Pow(MathF.Min(1, dl / MathF.Sqrt(lumpy)), 1.5f);
                p.M = m; p.L = 0.03f + shade * (0.25f + 0.75f * lit) * (0.9f + 0.2f * N.Value(px * 2.1f, py * 2.1f)) + rimK * rim;
                p.Y = yy * lit + (night ? 0 : lY * rim * 0.5f); p.P = MathF.Max(pp, night ? rim * 0.9f : 0);
            }, x - r - 1, y - r - 1, x + r + 1, y + r + 1);
        }

        // Brambles: arching canes with thorns, the near ones over everything.
        byte cane = c.Mat("cane", new[] { "." }, Edge.Linear, 9);
        int canes = rng.I(3, 6);
        for (int i = 0; i < canes; i++)
        {
            float ax = rng.R(-5, W + 5), ay = H + 1;
            float bx = ax + rng.R(-W * 0.45f, W * 0.45f), by = rng.R(H * 0.35f, H * 0.95f);
            float cx = (ax + bx) / 2 + rng.R(-8, 8), cy = rng.R(H * 0.05f, H * 0.45f);
            float l = rng.R(0.18f, 0.45f) * light + 0.08f;
            c.Curve(cane, ax, ay, cx, cy, bx, by, 0.9f, 0.45f, l, lY * 0.2f, lP * 0.3f, 20);
            for (int k = 1; k < 9; k++)
            {
                float t = k / 9f, u = 1 - t;
                float x = u * u * ax + 2 * u * t * cx + t * t * bx, y = u * u * ay + 2 * u * t * cy + t * t * by;
                if (rng.Chance(0.6f)) c.Stamp((int)(x + rng.Pick(-1, 1)), (int)y, rng.Pick('\'', '`', '‚', '´'), l + 0.15f, lY * 0.2f, lP * 0.3f);
            }
            // Berry clusters near the tip.
            if (rng.Chance(0.75f))
            {
                int n = rng.I(2, 6);
                for (int k = 0; k < n; k++)
                    c.Stamp((int)(bx + rng.R(-2, 2)), (int)(by + rng.R(-1.5f, 1.5f)), rng.Pick('●', '•', '•', '∙'), rng.R(0.55f, 0.85f), 0, 0.95f);
            }
        }

        // Shafts of light falling through the gap.
        var sr = c.Sub("shafts");
        if (tod != Tod.Night)
        {
            var rng0 = rng; rng = sr;
            int shafts = rng.I(2, 5);
            for (int i = 0; i < shafts; i++)
            {
                float u0 = gapX + rng.R(-W * 0.2f, W * 0.2f), w = rng.R(0.8f, 2.5f), slope = rng.R(0.25f, 0.5f);
                c.Paint((float x, float y, ref Px p) =>
                {
                    float d = MathF.Abs(x - (u0 + (y - gapY) * slope)) / w;
                    if (d > 1 || y < gapY - 2) return;
                    float k = (1 - d) * 0.28f * light * (0.6f + 0.6f * N.Value(y * 0.3f, i * 9));
                    p.L = MathF.Min(1, p.L + k); p.Y = MathF.Max(p.Y, tod == Tod.Dusk ? 0.2f : 0.7f); if (tod == Tod.Dusk) p.P = MathF.Max(p.P, 0.6f);
                });
            }
            rng = rng0;
        }

        // Leaf litter.
        byte litter = c.Mat("litter", new[] { " ", ".", ",", "'", "~", "`" }, Edge.None, 8);
        float floorY = H * rng.R(0.86f, 0.93f);
        c.Paint((float x, float y, ref Px p) =>
        {
            if (y < floorY + (N.Fbm(x * 0.15f, 3, 2) - 0.5f) * 3) return;
            if (p.M == cane) return;
            p.M = litter; p.L = (0.12f + 0.3f * N.Fbm(x * 0.8f, y * 0.8f, 2)) * light + 0.04f; p.Y = lY * 0.5f; p.P = MathF.Max(lP * 0.6f, 0.15f);
        }, 0, floorY - 3, W, H);

        if (fog)
            c.Paint((float x, float y, ref Px p) =>
            {
                float k = 0.35f * (y / H) * N.Fbm(x * 0.05f, y * 0.2f, 3);
                p.L += (0.55f * light + 0.1f - p.L) * k; p.P = MathF.Max(p.P, tod == Tod.Night ? 0.6f : 0);
            });

        if (tod == Tod.Night || tod == Tod.Dusk)
        {
            var hr = c.Sub("fireflies");
            int flies = hr.I(6, 16);
            for (int i = 0; i < flies; i++)
            {
                float fx = hr.R(2, W - 2), fy = hr.R(H * 0.3f, H * 0.9f);
                c.Glow(fx, fy, 2.2f, 0.25f, 1, 0);
                c.Stamp((int)fx, (int)fy, hr.Pick('·', '*', '∙'), 1f, 1f, 0);
            }
        }

        return $"{tod.ToString().ToLower()}{(fog ? ", mist" : "")}";
    }
}

public sealed class CropArt : AreaArtGenerator
{

    enum Kind { Wheat, Cabbage, Stubble }

    protected override string Draw(Canvas c, Tod tod)
    {
        int W = c.W, H = c.H; uint seed = c.Seed;
        var rng = c.Rng; var N = c.N;
        var kind = (Kind)((seed / 4) % 3);
        float horizon = H * rng.R(0.34f, 0.44f);
        float light = tod switch { Tod.Day => 1f, Tod.Dawn => 0.85f, Tod.Dusk => 0.75f, _ => 0.35f };

        Sky.Paint(c, tod, horizon);
        Sky.Stars(c, tod, horizon, 60);
        rng.R(0, 1); // kept so the layout stream is unchanged
        var sky = Sky.Heavens(c, tod, horizon);
        float cover = rng.R(0.25f, 0.45f);
        Sky.Clouds(c, tod, 1, horizon * 0.85f, sky.jelly && tod == Tod.Night ? cover * 0.35f : cover, tod == Tod.Night ? null : (sky.x, sky.y, sky.r));

        // Hedges and a copse on the horizon, a farmhouse among them.
        var (sl, sy, sp) = Sky.At(tod, 1f);
        byte hedge = c.Mat("hedge", Sky.FoliageRamp, Edge.Contour, 3);
        Sky.Ridge(c, hedge, horizon + 0.5f, rng.R(1.5f, 3.5f), 0.18f, (x, y) => sl * 0.35f + 0.04f + 0.08f * N.Value(x, y), sy * 0.4f, MathF.Max(sp * 0.7f, tod == Tod.Night ? 0.6f : 0), 0, W, horizon + 0.5f);
        float copse = rng.R(W * 0.1f, W * 0.9f);
        byte trees = c.Mat("copse", Sky.FoliageRamp, Edge.Contour, 3);
        c.Paint((float x, float y, ref Px p) =>
        {
            float dx = (x - copse) / rng.R(7, 7.01f);
            float top = horizon - 5.5f * MathF.Max(0, 1 - dx * dx) * (0.7f + 0.5f * N.Fbm(x * 0.5f, 1, 2));
            if (y < top || y > horizon + 0.5f || MathF.Abs(dx) > 1) return;
            p.M = trees; p.L = sl * 0.3f + 0.05f + 0.1f * N.Fbm(x, y, 2); p.Y = sy * 0.4f; p.P = MathF.Max(sp * 0.7f, tod == Tod.Night ? 0.6f : 0);
        }, copse - 8, horizon - 7, copse + 8, horizon + 1);
        float hx = copse + rng.Pick(-1, 1) * rng.R(9, 14);
        if (hx > 4 && hx < W - 8)
        {
            byte house = c.Mat("house", new[] { " ", ".", ":", "▒" }, Edge.Contour, 4);
            c.Paint((float x, float y, ref Px p) =>
            {
                float roof = horizon - 3.2f - MathF.Max(0, 2.2f - MathF.Abs(x - hx - 2.5f) * 0.9f);
                if (x < hx || x > hx + 5 || y < roof || y > horizon + 0.3f) return;
                p.M = house; p.L = sl * 0.25f + 0.06f; p.Y = sy * 0.3f; p.P = MathF.Max(sp * 0.5f, tod == Tod.Night ? 0.6f : 0);
            }, hx - 1, horizon - 7, hx + 6, horizon + 1);
            if (tod is Tod.Night or Tod.Dusk) { c.Glow(hx + 2, horizon - 1.5f, 2.5f, 0.4f, 1, 0); c.Stamp((int)(hx + 2), (int)(horizon - 1.5f), '▪', 1, 1, 0); }
        }
        // The location's landmark stands over the copse, where the field's own farmhouse is.
        string landmark = null;
        if (c.Around.NearLandmark)
        {
            var l = new Land(c, tod) { Horizon = horizon, Sun = (sky.x, sky.y, sky.r, sky.light) };
            l.Landmark(Math.Clamp(copse, W * 0.2f, W * 0.8f));
            landmark = string.Join(", ", l.Notes);
        }

        // The field in perspective: rows converge on a vanishing point on the horizon.
        float vpx = rng.R(W * 0.3f, W * 0.7f);
        float rowFreq = rng.R(0.5f, 0.8f);
        string[] cropRamp = kind switch
        {
            Kind.Wheat => new[] { " ", ".", ",", "'", ";", "|", "ψ", "¥" },
            Kind.Cabbage => new[] { " ", ".", "∙", "o", "ø", "◎", "@" },
            _ => new[] { " ", ".", ",", "'", ":", "¦", "|" },
        };
        byte crop = c.Mat("crop", cropRamp, Edge.None, 5, bg: 1.5f);
        byte soil = c.Mat("soil", new[] { " ", ".", "-", "~", "=", "≡" }, Edge.None, 4, bg: 1.2f);
        float cropY = kind == Kind.Wheat ? 0.95f : kind == Kind.Cabbage ? 0.25f : 0.7f;
        float rowFill = kind == Kind.Cabbage ? 0.5f : kind == Kind.Wheat ? 0.6f : 0.45f;
        float ow = rng.R(0, 100);
        c.Paint((float x, float y, ref Px p) =>
        {
            float dy = y - horizon;
            if (dy <= 0.4f) return;
            float d = dy / (H - horizon);
            float u = (x - vpx) / dy * rowFreq * 6;
            float f = u - MathF.Floor(u);
            float wind = kind == Kind.Wheat ? 0.75f + 0.35f * MathF.Sin(x * 0.18f + y * 0.55f + N.Fbm(ow + x * 0.05f, y * 0.1f, 3) * 7) : 1;
            bool inRow = f < rowFill + (1 - d) * 0.2f;
            if (kind == Kind.Cabbage && inRow)
            {
                // Heads along the row at perspective-correct spacing.
                float z = 1 / dy * 40 + MathF.Floor(u) * 0.5f;
                float g = z * 1.1f - MathF.Floor(z * 1.1f);
                inRow = g < 0.7f;
            }
            float tex = N.Fbm(x * 0.9f, y * 1.3f, 2);
            if (inRow)
            {
                p.M = crop; p.L = (0.38f + 0.35f * d + 0.3f * tex) * wind * light;
                p.Y = cropY * (0.6f + 0.4f * wind); p.P = tod == Tod.Night ? 0.55f : 0;
            }
            else
            {
                p.M = soil; p.L = (0.16f + 0.22f * tex) * light * (0.6f + 0.6f * d) + 0.03f; p.Y = 0.35f; p.P = tod == Tod.Night ? 0.6f : 0;
            }
        }, 0, horizon, W, H);

        // The foreground: individual heads, large, the first row of the picture.
        int fy0 = (int)(H - 3);
        for (int x = 0; x < W; x++)
            for (int y = fy0; y < H; y++)
            {
                if (!rng.Chance(kind == Kind.Cabbage ? 0.15f : 0.4f)) continue;
                char ch = kind switch { Kind.Wheat => rng.Pick('ψ', 'Ψ', '¥', 'ϒ', '⌠'), Kind.Cabbage => rng.Pick('@', '◎', '§'), _ => rng.Pick('¦', '|', ',', '\'') };
                c.Stamp(x, y, ch, (0.6f + rng.R(0, 0.3f)) * light + 0.05f, cropY, tod == Tod.Night ? 0.5f : 0);
            }
        if (kind == Kind.Wheat) // cornflowers: the purple in the gold
            for (int i = 0; i < 14; i++) c.Stamp(rng.I(0, W), rng.I((int)(horizon + (H - horizon) * 0.4f), H), rng.Pick('*', '✱', '•'), 0.75f, 0, 0.9f);
        if (kind == Kind.Stubble) // sheaves standing in rows
            for (int i = 0; i < 10; i++)
            {
                float d = rng.R(0.15f, 1f), y = horizon + d * (H - horizon - 3);
                int x = (int)(vpx + rng.R(-1, 1) * (y - horizon) * 2.2f);
                if (d > 0.55f) { c.StampText(x - 1, (int)y - 1, "/|\\", 0.75f * light, 0.9f); c.StampText(x - 1, (int)y, "/||\\", 0.6f * light, 0.9f); }
                else c.Stamp(x, (int)y, '^', 0.7f * light, 0.9f);
            }

        // A fence running into the distance.
        byte post = c.Mat("fence", new[] { "." }, Edge.Linear, 7);
        float side = rng.Chance(0.5f) ? -1 : 1;
        float fx0 = vpx + side * W * 0.9f;
        for (int k = 0; k < 9; k++)
        {
            float t = MathF.Pow(0.72f, k);
            float py = horizon + (H + 4 - horizon) * t, px = vpx + (fx0 - vpx) * t;
            float hgt = 5.5f * t;
            if (px < -1 || px > W + 1) continue;
            c.Line(post, px, py, px, py - hgt, MathF.Max(0.35f, 0.9f * t), 0.25f * light + 0.05f, 0.3f);
            float t2 = MathF.Pow(0.72f, k + 1);
            float py2 = horizon + (H + 4 - horizon) * t2, px2 = vpx + (fx0 - vpx) * t2;
            c.Line(post, px, py - hgt * 0.75f, px2, py2 - 5.5f * t2 * 0.75f, MathF.Max(0.3f, 0.5f * t), 0.22f * light + 0.05f, 0.3f);
        }

        int crows = rng.I(2, 6);
        if (tod != Tod.Night) Sky.Birds(c, crows, W * 0.1f, W * 0.9f, horizon * 0.25f, horizon * 0.7f, 0.12f);
        string kindName = kind.ToString().ToLower();
        return $"{kindName}, {tod.ToString().ToLower()}{Sky.Caption(sky.light, tod, sky.jelly)}{(landmark is { Length: > 0 } ? ", " + landmark : "")}";
    }
}
