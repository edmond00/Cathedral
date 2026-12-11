namespace AreaArt;

public static class Interior
{
    public static readonly string[] PlasterRamp = { " ", " ", ".", "·", ":", "∙", ";" };
    public static readonly string[] WoodRamp = { " ", ".", "-", "=", "≡", "▬" };
    public static readonly string[] ClothRamp = { " ", ".", ":", "-", "~", "≈", "=" };

    /// <summary>Courses of brick drawn as an ASCII artist would: |___|___| staggered, one course a row.</summary>
    public static void Brick(Canvas c, byte brick, byte mortar, Func<float, float, bool> where, Func<float, float, float> lum, float yT, float pT, float courseH = 1f, float brickW = 4f)
    {
        c.Paint((float x, float y, ref Px p) =>
        {
            if (!where(x, y)) return;
            float l = lum(x, y);
            int course = (int)MathF.Floor(y / courseH);
            float b = c.N.H((int)((x + (course & 1) * brickW * 0.5f) / brickW), course);
            p.M = brick; p.L = l * (0.75f + 0.4f * b); p.Y = yT; p.P = pT;
        });
        int bw = (int)brickW;
        for (int cy = 0; cy < c.H; cy++)
            for (int cx = 0; cx < c.W; cx++)
            {
                if (!where(cx + 0.5f, cy + 0.5f)) continue;
                int off = (cy & 1) * bw / 2;
                bool joint = (cx + off) % bw == 0;
                // The patch's ragged edge loses its mortar first, as old plaster does.
                if (!where(cx - 0.5f, cy + 0.5f) || !where(cx + 1.5f, cy + 0.5f)) continue;
                c.StampLit(brick, cx, cy, joint ? '|' : '_', joint ? 0.55f : 0.45f, yT, pT);
            }
    }

    /// <summary>Floor boards in one-point perspective below floorY.</summary>
    public static void Boards(Canvas c, byte board, byte seam, float floorY, float vpx, float vpy, float gap, Func<float, float, float> lum, float yT, float pT)
    {
        c.Paint((float x, float y, ref Px p) =>
        {
            if (y < floorY) return;
            float u = (x - vpx) / (y - vpy) * gap;
            float f = u - MathF.Floor(u);
            float z = 1 / (y - vpy) * 30;
            float jointZ = z * 0.5f + MathF.Floor(u) * 0.37f;
            bool end = (jointZ - MathF.Floor(jointZ)) < 0.04f;
            bool line = f < 0.06f * (1 + (y - floorY) * 0.05f) || end;
            float grain = c.N.Fbm(u * 3, z * 0.8f, 3);
            p.M = line ? seam : board; p.L = lum(x, y) * (line ? 0.4f : 0.75f + 0.45f * grain); p.Y = yT; p.P = pT;
        }, 0, floorY, c.W, c.H);
    }
}

public sealed class BakeryArt : AreaArtGenerator
{
    public override string Name => "Bakery";

    public override Art Generate(uint seed, int W, int H, Tod? hour = null)
    {
        var c = new Canvas(W, H, seed);
        var rng = c.Rng; var N = c.N;
        var tod = hour ?? TodOf(seed);
        float fire = seed % 8 < 4 ? rng.R(0.85f, 1f) : rng.R(0.45f, 0.6f); // roaring or banked
        float amb = tod switch { Tod.Day => 0.45f, Tod.Dawn => 0.35f, Tod.Dusk => 0.25f, _ => 0.12f };
        float floorY = H * rng.R(0.78f, 0.84f);
        float vpx = W * rng.R(0.4f, 0.6f), vpy = H * 0.42f;

        // Back wall: plaster flaking off brick.
        byte plaster = c.Mat("plaster", Interior.PlasterRamp, Edge.None, 1);
        byte brick = c.Mat("brick", new[] { " ", ".", ":", ";", "=" }, Edge.None, 1);
        byte mortar = c.Mat("mortar", new[] { "." }, Edge.Linear, 2);
        float po = rng.R(0, 99);
        c.Rect(plaster, 0, 0, W, floorY, (x, y) => amb * (0.35f + 0.55f * N.Fbm(x * 0.2f, y * 0.2f, 4)) + 0.03f, 0.1f, tod == Tod.Night ? 0.3f : 0);
        Interior.Brick(c, brick, mortar, (x, y) => y < floorY && N.Fbm(po + x * 0.08f, y * 0.12f, 4) > 0.6f, (x, y) => amb * 0.8f + 0.04f, 0.2f, tod == Tod.Night ? 0.3f : 0);

        // Ceiling beam and hanging rack.
        byte beam = c.Mat("beam", Interior.WoodRamp, Edge.BoxDouble, 6);
        c.Rect(beam, 0, 1.3f, W, 2.2f, (x, y) => amb * 0.6f + 0.05f, 0.5f);

        // The window, showing the hour.
        float k = W / 80f; // fixed sizes are set for 80 columns and scale with the canvas
        float wx = W * rng.R(0.62f, 0.78f), wy = H * 0.14f, ww = rng.R(8, 12) * k, wh = rng.R(7, 9) * k;
        byte glass = c.Mat("glass", Sky.SkyRamp, Edge.None, 3);
        c.Paint((float x, float y, ref Px p) =>
        {
            var (l, yy, pp) = Sky.At(tod, (y - wy) / wh * 0.6f + 0.4f);
            p.M = glass; p.L = l; p.Y = yy; p.P = pp;
        }, wx, wy, wx + ww, wy + wh);
        var st = c.Sub("window stars");
        if (tod == Tod.Night) for (int i = 0; i < 4; i++) c.Stamp((int)st.R(wx + 1, wx + ww - 1), (int)st.R(wy + 1, wy + wh - 1), st.Pick('·', '+', '.'), 0.8f, 0, 0.4f);
        byte frame = c.Mat("frame", Interior.WoodRamp, Edge.Box, 5);
        c.Rect(frame, wx - 0.5f, wy - 0.5f, wx + ww + 0.5f, wy + 0.3f, (x, y) => 0.35f, 0.5f);
        c.Rect(frame, wx - 0.5f, wy + wh - 0.3f, wx + ww + 0.5f, wy + wh + 0.5f, (x, y) => 0.35f, 0.5f);
        c.Rect(frame, wx - 0.5f, wy - 0.5f, wx + 0.3f, wy + wh + 0.5f, (x, y) => 0.35f, 0.5f);
        c.Rect(frame, wx + ww - 0.3f, wy - 0.5f, wx + ww + 0.5f, wy + wh + 0.5f, (x, y) => 0.35f, 0.5f);
        c.Rect(frame, wx + ww / 2 - 0.3f, wy, wx + ww / 2 + 0.3f, wy + wh, (x, y) => 0.35f, 0.5f);
        c.Rect(frame, wx, wy + wh / 2 - 0.3f, wx + ww, wy + wh / 2 + 0.3f, (x, y) => 0.35f, 0.5f);
        if (tod != Tod.Night) c.Glow(wx + ww / 2, wy + wh / 2, ww * 1.4f, 0.12f * amb * 2, tod == Tod.Day ? 0.2f : 0.6f, tod == Tod.Dusk ? 0.5f : 0);

        // The oven: a brick dome, its mouth an arch with the fire inside.
        float ox = W * rng.R(0.22f, 0.34f), orx = W * rng.R(0.17f, 0.21f), ory = (floorY - H * 0.16f);
        float baseY = floorY - 1.5f;
        byte oven = c.Mat("oven", new[] { " ", ".", ":", ";", "=", "#" }, Edge.Contour, 7);
        byte ovenJoint = c.Mat("ovenJoint", new[] { "." }, Edge.Linear, 8);
        c.Paint((float x, float y, ref Px p) =>
        {
            float u = (x - ox) / orx, v = (baseY - y) / ory;
            if (y > baseY + 1.5f || MathF.Abs(u) > 1) return;
            float vd = (v - 0.25f) / 0.75f;                   // a short upright base, then the dome
            if (vd > 0 && u * u + vd * vd > 1) return;
            float course = (y / 1.8f) - MathF.Floor(y / 1.8f);
            float rnd = N.H((int)((x + ((int)(y / 1.8f) & 1) * 1.5f) / 3), (int)(y / 1.8f));
            bool j = course > 0.82f;
            p.M = j ? ovenJoint : oven;
            p.L = (0.3f + 0.25f * rnd) * (j ? 0.45f : 1) + amb * 0.25f; p.Y = 0.3f; p.P = 0;
        }, ox - orx, baseY - ory, ox + orx, baseY + 2);
        // Chimney.
        float cw = orx * 0.35f;
        c.Rect(oven, ox - cw, 0, ox + cw, baseY - ory * 0.95f, (x, y) => 0.22f + 0.12f * N.Fbm(x, y, 2), 0.2f);
        // Mouth.
        float mrx = orx * 0.5f, mry = ory * 0.5f, my = baseY - 0.5f;
        byte mouth = c.Mat("mouth", new[] { " ", " ", ".", "'" }, Edge.Contour, 9);
        byte flame = c.Mat("flame", new[] { " ", ".", "'", "'^", ")(", "(){}", "{}#", "#%" }, Edge.None, 10, bg: 1.5f);
        float of = rng.R(0, 99);
        c.Paint((float x, float y, ref Px p) =>
        {
            float u = (x - ox) / mrx, v = (my - y) / mry;
            if (v < 0 || u * u + v * v > 1) return;
            float h = 1 - v;                         // 1 at the hearth, 0 at the arch's crown
            float tongue = 0.5f + 0.5f * MathF.Sin(x * 1.7f + of + N.Value(x * 0.6f, of) * 4); // each column its own height
            float f = N.Fbm(of + x * 0.45f, y * 0.35f + of, 4) * 1.1f * h + h * (0.1f + 0.3f * tongue) - MathF.Abs(u) * 0.25f;
            if (f * fire > 0.36f) { p.M = flame; p.L = MathF.Min(1, 0.6f + f * fire * 0.8f); p.Y = 1; p.P = 0; }
            else { p.M = mouth; p.L = 0.06f + 0.1f * h * fire; p.Y = 0.8f; p.P = 0; }
        }, ox - mrx, my - mry, ox + mrx, my + 0.5f);
        // Voussoirs around the arch.
        for (int v = 0; v <= 8; v++)
        {
            float a = MathF.PI * v / 8;
            float x0 = ox + MathF.Cos(a) * (mrx + 0.4f), y0 = my - MathF.Sin(a) * (mry + 0.4f);
            float x1 = ox + MathF.Cos(a) * (mrx + 2.2f), y1 = my - MathF.Sin(a) * (mry + 1.8f);
            c.Line(ovenJoint, x0, y0, x1, y1, 0.3f, 0.12f, 0.6f);
        }
        // Embers spilling on the hearth.
        for (int i = 0; i < 5; i++) c.Stamp((int)(ox + rng.R(-mrx, mrx)), (int)(my + 0.2f), rng.Pick('·', '∙', '*', ','), 0.9f, 1f);

        // Shelves of bread on the far side.
        float sx0 = W * 0.8f, sx1 = W - 1;
        if (sx0 < wx + ww + 2) { sx0 = W * 0.48f; sx1 = wx - 2; }
        byte shelf = c.Mat("shelf", Interior.WoodRamp, Edge.BoxDouble, 6);
        int shelves = 3;
        for (int s = 0; s < shelves; s++)
        {
            float sy = H * 0.3f + s * (floorY - H * 0.36f) / shelves;
            c.Rect(shelf, sx0, sy, sx1, sy + 0.6f, (x, y) => 0.4f, 0.55f);
            float x = sx0 + 1;
            while (x < sx1 - 4)
            {
                int pick = rng.I(0, 4);
                string top = pick switch { 0 => ".-~-.", 1 => "_.-._", 2 => ".---.", _ => "" };
                string bot = pick switch { 0 => "(:::)", 1 => "<===>", 2 => "(▒▒▒)", _ => "" };
                if (pick == 3) { x += rng.R(1, 3); continue; }
                c.StampText((int)x, (int)sy - 2, top, 0.75f, 0.9f);
                c.StampText((int)x, (int)sy - 1, bot, 0.6f, 0.95f);
                x += 5 + rng.I(0, 2);
            }
        }

        // The table, with dough and a rolling pin, and a flour sack beside it.
        float tx0 = W * 0.44f, tx1 = W * rng.R(0.72f, 0.8f), ty = floorY - rng.R(4.5f, 6f);
        byte table = c.Mat("table", Interior.WoodRamp, Edge.None, 11);
        c.Prop(table, tx0, ty - 1, (int)MathF.Round(tx1 - tx0), (int)MathF.Round(floorY + 2.5f - ty), Props.Table, Props.TableMid, Props.TableMid + 1, Props.Plain, 0.55f, 0, 0.3f);
        byte leg = c.Mat("leg", new[] { "." }, Edge.Linear, 11);
        c.StampText((int)(tx0 + 3), (int)ty - 2, rng.Pick(".--.", "_.._", ".oO."), 0.8f, 0.6f);
        c.StampText((int)(tx0 + 2), (int)ty - 1, rng.Pick("(____)", "(::::)", "(____)"), 0.85f, 0.6f);
        c.StampText((int)(tx0 + 9), (int)ty - 1, "o=====o", 0.7f, 0.6f);
        for (int i = 0; i < 6; i++) c.Stamp((int)rng.R(tx0 + 17, tx1 - 1), (int)ty - 1, rng.Pick('.', '·', ',', '\''), 0.85f, 0.2f);
        byte sack = c.Mat("sack", Interior.ClothRamp, Edge.Contour, 12);
        float skx = tx1 + rng.R(2, 4), sky = floorY + 0.5f;
        if (skx + 3 < W)
            c.Paint((float x, float y, ref Px p) =>
            {
                float u = (x - skx) / 3.2f, v = (sky - y) / 5.5f;
                if (v < 0 || v > 1 || MathF.Abs(u) > (1 - v * v * 0.6f) * (v > 0.85f ? 0.5f : 1)) return;
                p.M = sack; p.L = 0.4f + 0.25f * N.Fbm(x * 0.8f, y * 0.5f, 2) - u * 0.1f; p.Y = 0.25f; p.P = 0;
            }, skx - 4, sky - 6, skx + 4, sky + 0.5f);

        // A peel leaning on the oven.
        float pxl = ox + orx + 0.5f;
        c.Line(leg, pxl + 4, floorY + 1, pxl - 1, ty - 8, 0.45f, 0.3f, 0.55f);

        // Flagstone floor.
        byte flag = c.Mat("flag", new[] { " ", ".", "·", ":", "∙" }, Edge.None, 4);
        byte seam = c.Mat("flagSeam", new[] { "." }, Edge.Linear, 5);
        Interior.Boards(c, flag, seam, floorY, vpx, vpy, 0.9f, (x, y) => amb * 0.55f + 0.08f, 0.45f, tod == Tod.Night ? 0.2f : 0);

        // Firelight over everything, strongest at the mouth.
        c.Glow(ox, my - mry * 0.4f, W * 0.55f * fire, 0.45f * fire, 1, 0, 1.1f);
        c.Glow(ox, my - mry * 0.3f, mrx * 2.2f, 0.35f * fire, 1, 0);

        var art = Converter.Convert(c, new Converter.Grit(), $"{(fire > 0.8f ? "oven roaring" : "oven banked")}, {tod.ToString().ToLower()}");
        if (rng.Chance(0.5f)) Converter.Mirror(art);
        return art;
    }
}

public sealed class BedroomArt : AreaArtGenerator
{
    public override string Name => "Bedroom";

    public override Art Generate(uint seed, int W, int H, Tod? hour = null)
    {
        var c = new Canvas(W, H, seed);
        var rng = c.Rng; var N = c.N;
        var tod = hour ?? TodOf(seed);
        bool candleByDay = rng.Chance(0.3f);
        bool candle = tod is Tod.Night or Tod.Dusk || candleByDay;
        bool quilt = rng.Chance(0.5f);
        float amb = tod switch { Tod.Day => 0.42f, Tod.Dawn => 0.3f, Tod.Dusk => 0.2f, _ => 0.1f };
        float wP = tod is Tod.Night or Tod.Dusk ? 0.55f : 0.1f, wY = tod is Tod.Dawn ? 0.5f : tod == Tod.Day ? 0.25f : 0f;
        float floorY = H * rng.R(0.66f, 0.72f);
        float vpx = W * rng.R(0.35f, 0.65f), vpy = H * 0.35f;

        // Half-timbered plaster wall.
        byte plaster = c.Mat("plaster", Interior.PlasterRamp, Edge.None, 1);
        c.Rect(plaster, 0, 0, W, floorY, (x, y) => amb * (0.6f + 0.6f * N.Fbm(x * 0.15f, y * 0.25f, 4)) + 0.04f, wY * 0.3f, wP * 0.7f);
        byte timber = c.Mat("timber", Interior.WoodRamp, Edge.Box, 4);
        float tl = 0.22f;
        c.Rect(timber, 0, 2, W, 2.8f, (x, y) => tl, 0.5f, wP * 0.5f);
        c.Rect(timber, 0, floorY - 0.8f, W, floorY, (x, y) => tl, 0.5f, wP * 0.5f);
        float[] posts = { W * 0.12f, W * rng.R(0.42f, 0.5f), W * 0.88f };
        foreach (var px in posts) c.Rect(timber, px - 0.6f, 2, px + 0.6f, floorY, (x, y) => tl, 0.5f, wP * 0.5f);
        byte brace = c.Mat("brace", new[] { "." }, Edge.Linear, 5);
        c.Line(brace, posts[0] + 0.5f, floorY - 1, posts[0] + 7, 3, 0.7f, tl, 0.5f, wP * 0.5f);
        c.Line(brace, posts[2] - 0.5f, floorY - 1, posts[2] - 7, 3, 0.7f, tl, 0.5f, wP * 0.5f);

        // The window between the posts, and the light it throws on the floor.
        float k = W / 80f; // fixed sizes are set for 80 columns and scale with the canvas
        float wx = rng.Chance(0.5f) ? posts[0] + 6 * k : posts[1] + 5 * k, ww = rng.R(9, 12) * k, wy = H * 0.12f, wh = rng.R(9, 12) * k;
        byte glass = c.Mat("glass", Sky.SkyRamp, Edge.None, 2);
        c.Paint((float x, float y, ref Px p) =>
        {
            var (l, yy, pp) = Sky.At(tod, (y - wy) / wh * 0.7f + 0.3f);
            p.M = glass; p.L = l; p.Y = yy; p.P = pp;
        }, wx, wy, wx + ww, wy + wh);
        if (tod == Tod.Night)
        {
            var hr = c.Sub("window moon");
            // Two eggmoons in the panes: never a lone moon.
            byte body = c.Mat("body", Sky.BodyRamp, Edge.Contour, 3, bg: 1.6f);
            byte bring = c.Mat("ring", new[] { "." }, Edge.Linear, 3);
            float mx = wx + ww * hr.R(0.25f, 0.45f), my = wy + wh * 0.3f;
            c.Glow(mx, my, 3.5f, 0.35f, 0, 0.6f);
            Sky.DrawBody(c, body, bring, new Sky.Body { X = mx, Y = my, R = 1.6f, Elong = 1.3f, Tilt = hr.R(-0.6f, 0.6f), Egg = 0.25f, Phase = hr.R(0.4f, 0.9f), PhaseAng = hr.R(0, 6.28f), Pt = 0.3f, Kind = Sky.BodyKind.Egg }, 1f, H);
            Sky.DrawBody(c, body, bring, new Sky.Body { X = wx + ww * hr.R(0.65f, 0.85f), Y = wy + wh * hr.R(0.55f, 0.75f), R = 0.8f, Elong = 1, Phase = 1, Pt = 0.7f, Kind = Sky.BodyKind.Pearl }, 0.9f, H);
            for (int i = 0; i < 6; i++) c.Stamp((int)hr.R(wx + 1, wx + ww - 1), (int)hr.R(wy + 1, wy + wh - 1), hr.Pick('·', '+', '.', '*'), 0.8f, 0, 0.4f);
        }
        byte frame = c.Mat("frame", Interior.WoodRamp, Edge.BoxDouble, 6);
        void Bar(float a, float b, float x1, float y1) => c.Rect(frame, a, b, x1, y1, (x, y) => 0.3f, 0.45f, wP * 0.4f);
        Bar(wx - 0.6f, wy - 0.6f, wx + ww + 0.6f, wy + 0.2f); Bar(wx - 0.6f, wy + wh - 0.2f, wx + ww + 0.6f, wy + wh + 0.6f);
        Bar(wx - 0.6f, wy - 0.6f, wx + 0.2f, wy + wh + 0.6f); Bar(wx + ww - 0.2f, wy - 0.6f, wx + ww + 0.6f, wy + wh + 0.6f);
        Bar(wx + ww / 2 - 0.3f, wy, wx + ww / 2 + 0.3f, wy + wh); Bar(wx, wy + wh / 2 - 0.3f, wx + ww, wy + wh / 2 + 0.3f);

        // Floor boards.
        byte board = c.Mat("board", Interior.WoodRamp, Edge.None, 2);
        byte seam = c.Mat("seam", new[] { "." }, Edge.Linear, 3);
        Interior.Boards(c, board, seam, floorY, vpx, vpy, 0.55f, (x, y) => amb * 0.5f + 0.04f, 0.45f, wP * 0.5f);

        // The pane of light on the floor, with the window's cross in its shadow.
        float lightStrength = tod switch { Tod.Night => 0.35f, Tod.Day => 0.4f, Tod.Dawn => 0.45f, _ => 0.2f };
        float shear = rng.R(-0.9f, 0.9f), drop = floorY + 1.5f;
        c.Paint((float x, float y, ref Px p) =>
        {
            float t = (y - drop) / (H - drop);
            if (t < 0 || t > 1) return;
            float wxl = wx + shear * t * 14 - t * 2, wxr = wx + ww + shear * t * 14 + t * 2;
            if (x < wxl || x > wxr) return;
            float u = (x - wxl) / (wxr - wxl);
            if (MathF.Abs(u - 0.5f) < 0.04f || MathF.Abs(t - 0.5f) < 0.05f) return;
            p.L = MathF.Min(1, p.L + lightStrength * (1 - t * 0.4f));
            p.Y = MathF.Max(p.Y, wY * 1.5f); p.P = MathF.Max(p.P, wP * 1.3f);
        }, 0, drop, W, H);

        // The bed, seen from its foot at three-quarters.
        float bx0 = W * rng.R(0.5f, 0.58f), bx1 = MathF.Min(W - 2, bx0 + W * rng.R(0.36f, 0.42f));
        if (wx > W * 0.45f) { float w = bx1 - bx0; bx0 = W * rng.R(0.04f, 0.1f); bx1 = bx0 + w; }
        float headTop = floorY - rng.R(9, 12), mattTop = floorY - 4.5f, bedBottom = H - rng.R(2, 5);
        byte head = c.Mat("headboard", Interior.WoodRamp, Edge.None, 7);
        int bw = (int)MathF.Round(bx1 - bx0);
        int hh = (int)MathF.Round(mattTop - headTop);
        c.Prop(head, bx0, headTop, bw, hh, Props.Headboard, Props.HeadboardMid, Props.HeadboardMid + 1, Props.Plain, 0.6f, wP * 0.3f, 0.3f);
        // Pillows, over the headboard's foot.
        byte pillow = c.Mat("pillow", Interior.ClothRamp, Edge.None, 8, bg: 1.6f);
        int pw = (int)MathF.Round((bx1 - bx0) * 0.38f);
        for (int q = 0; q < 2; q++)
        {
            float pcx = bx0 + (bx1 - bx0) * (q == 0 ? 0.27f : 0.73f);
            c.Prop(pillow, pcx - pw / 2f, mattTop - 2.4f, pw, 3, Props.Pillow, 1, 2, (ch, i, j) => ch == ' ' ? 0.3f : 0.95f, 0.05f, wP * 0.3f, 0.8f);
        }
        // Blanket in perspective: wider at the foot.
        byte blanket = c.Mat("blanket", Interior.ClothRamp, Edge.Contour, 9, bg: 1.4f);
        float bo = rng.R(0, 99);
        c.Paint((float x, float y, ref Px p) =>
        {
            float t = (y - mattTop) / (bedBottom - mattTop);
            if (t < 0 || t > 1) return;
            float spread = t * 3.5f;
            float l0 = bx0 - spread * 0.6f, l1 = bx1 + spread * 0.6f;
            if (x < l0 || x > l1) return;
            float u = (x - l0) / (l1 - l0);
            float fold = 0.75f + 0.25f * MathF.Sin(u * 18 + N.Fbm(bo + x * 0.1f, y * 0.2f, 3) * 5);
            float l = (0.4f + 0.35f * (1 - t * 0.5f)) * fold;
            float pp = wP * 0.6f, yy = 0.1f;
            if (quilt)
            {
                int cxq = (int)(u * 7), cyq = (int)(t * 4);
                bool odd = ((cxq + cyq) & 1) == 1;
                if (odd) { pp = MathF.Max(pp, 0.75f); l *= 0.85f; } else yy = 0.45f;
                float fu = u * 7 - cxq, ft = t * 4 - cyq;
                if (fu < 0.06f || ft < 0.08f) l *= 0.55f; // stitched seams
            }
            if (t > 0.92f) l *= 0.6f; // the hem turning down
            p.M = blanket; p.L = l; p.Y = yy; p.P = pp;
        }, bx0 - 4, mattTop, bx1 + 4, bedBottom);
        byte bleg = c.Mat("bedleg", new[] { "." }, Edge.Linear, 10);
        byte foot = c.Mat("footboard", Interior.WoodRamp, Edge.None, 10);
        float fl = bx0 - 3.5f * 0.6f - 1, fr = bx1 + 3.5f * 0.6f + 1;
        c.Prop(foot, fl, bedBottom - 1.5f, (int)MathF.Round(fr - fl), (int)MathF.Ceiling(H - bedBottom + 1.5f), Props.Footboard, Props.FootboardMid, Props.FootboardMid + 1, Props.Plain, 0.6f, wP * 0.3f, 0.3f);

        // A chest, a stool, a candle.
        float stx = bx0 > W * 0.3f ? bx0 - rng.R(7, 10) : bx1 + rng.R(4, 7);
        float sty = floorY + 1;
        byte stool = c.Mat("stool", Interior.WoodRamp, Edge.None, 10);
        c.Prop(stool, stx - 3, sty - 3, 7, 4, Props.Stool, 1, 2, Props.Plain, 0.55f, wP * 0.3f, 0.35f);
        if (candle)
        {
            c.Stamp((int)stx, (int)(sty - 4), '▐', 0.8f, 0.2f);
            c.Stamp((int)stx, (int)(sty - 5), '♦', 1f, 1f);
            c.Stamp((int)stx - 1, (int)(sty - 4), '_', 0.6f, 0.6f); c.Stamp((int)stx + 1, (int)(sty - 4), '_', 0.6f, 0.6f);
            c.Glow(stx, sty - 5, W * 0.32f, 0.38f, 1, 0, 1.1f);
            c.Glow(stx, sty - 5, 3.5f, 0.35f, 1, 0);
        }
        if (rng.Chance(0.7f))
        {
            float cx0 = W * rng.R(0.02f, 0.2f);
            if (cx0 + 10 > bx0 && cx0 < bx1 + 2) cx0 = MathF.Min(W - 12, bx1 + 3);
            byte chest = c.Mat("chest", Interior.WoodRamp, Edge.None, 11);
            float cy0 = H - 6.5f;
            c.Prop(chest, cx0, cy0, 11, 5, Props.Chest, Props.ChestMid, Props.ChestMid + 1, Props.Plain, 0.6f, wP * 0.3f, 0.35f);
            c.Stamp((int)(cx0 + 5), (int)cy0 + 3, '◘', 0.8f, 0.9f);
        }

        // A rug before the bed.
        if (rng.Chance(0.6f))
        {
            float rx = (bx0 + bx1) / 2 + rng.R(-6, 6), ry = H - 1.6f;
            for (int i = -9; i <= 9; i += 3) c.Stamp((int)(rx + i), (int)ry, i % 2 == 0 ? '◊' : '◇', 0.55f, 0, 0.85f);
        }

        var art = Converter.Convert(c, new Converter.Grit(), $"{(quilt ? "patchwork quilt" : "wool blanket")}, {tod.ToString().ToLower()}{(candle ? ", candle" : "")}");
        return art;
    }
}

public sealed class TunnelArt : AreaArtGenerator
{
    public override string Name => "Tunnel";
    public override bool HasHours => false; // underground: no hour reaches it

    enum Kind { Lantern, Glow, Flooded, Collapse }

    public override Art Generate(uint seed, int W, int H, Tod? hour = null)
    {
        var c = new Canvas(W, H, seed);
        var rng = c.Rng; var N = c.N;
        var kind = (Kind)(seed % 4);
        float vx = W * rng.R(0.42f, 0.58f), vy = H * rng.R(0.4f, 0.5f);
        float a = W * 0.5f, b = H * 0.55f; // the near cross-section's half extents
        float zMax = rng.R(9, 13);
        float frameEvery = rng.R(1.8f, 2.6f);
        float lanZ = rng.R(1.6f, 2.6f);
        bool lamp = kind is Kind.Lantern or Kind.Collapse;
        float farP = kind == Kind.Glow ? 1f : 0.3f;
        // The flooded tunnel has no lamp: its second light is the far mouth, grey daylight that the
        // water carries back towards the viewer.
        bool mouthLit = kind == Kind.Flooded;

        string[] rockRamp = { " ", ".", ":", ";", "=", "%", "#", "@" };
        byte[] rocks = { c.Mat("rockA", rockRamp, Edge.Contour, 3), c.Mat("rockB", rockRamp, Edge.Contour, 2), c.Mat("rockC", rockRamp, Edge.Contour, 1) };
        byte end = c.Mat("dark", new[] { " ", " ", ".", "·", "∙" }, Edge.Contour, 0);
        byte floor = c.Mat("floor", new[] { " ", ".", ",", ":", "∙" }, Edge.None, 1);
        byte timber = c.Mat("timber", Interior.WoodRamp, Edge.Box, 4);
        byte water = c.Mat("water", Sky.WaterRamp, Edge.None, 2);

        c.Paint((float x, float y, ref Px p) =>
        {
            float dx = (x - vx) / a, dy = (y - vy) / b;
            float rho = MathF.Pow(MathF.Pow(MathF.Abs(dx), 4) + MathF.Pow(MathF.Abs(dy), 4) * (dy < 0 ? 1.3f : 1), 0.25f); // rounded rectangle, arched roof
            float z = 1 / MathF.Max(rho, 1e-3f);
            float light = lamp ? MathF.Max(0.06f, 1.3f / (1 + MathF.Pow(MathF.Abs(z - lanZ), 2) * 0.25f)) : 0.5f / (1 + z * 0.25f);
            float glow = kind == Kind.Glow ? MathF.Pow(MathF.Min(1, z / zMax), 2) : 0;
            // Without a lamp the far end is the light: it reaches back along the rock, fading towards the viewer.
            if (!lamp) light = 0.55f / (1 + z * 0.2f) + 0.45f * MathF.Pow(MathF.Min(1, z / zMax), 1.4f);
            if (z > zMax)
            {
                p.M = end; p.L = kind == Kind.Glow ? 0.65f + 0.3f * N.Fbm(x * 0.4f, y * 0.4f, 3) : mouthLit ? 0.45f + 0.15f * N.Fbm(x * 0.3f, y * 0.3f, 3) : 0.02f;
                p.Y = 0; p.P = mouthLit ? 0.1f : farP;
                return;
            }
            float ang = MathF.Atan2(dy, dx);
            bool isFloor = dy > 0 && MathF.Abs(dy) > MathF.Abs(dx) * 0.9f;
            float tex = N.Fbm(ang * 6 + 10, z * 1.4f, 4);
            float frameF = (z / frameEvery) - MathF.Floor(z / frameEvery);
            float thick = MathF.Max(0.12f, 0.025f * z * z) / frameEvery;
            bool frame = frameF < thick && !isFloor && z > 0.9f;
            float shade = light * (0.6f + 0.5f * tex);
            if (isFloor)
            {
                float lateral = dx / MathF.Max(dy, 1e-3f);
                float tieF = (z * 1.6f) - MathF.Floor(z * 1.6f);
                bool tie = tieF < 0.32f && MathF.Abs(lateral) < 0.3f + 0.03f * N.Value(z * 3, 1);
                if (kind == Kind.Flooded && z > 1.3f)
                {
                    float w = N.Fbm(x * 0.1f * z, y * 0.9f * z * 0.4f, 3);
                    p.M = water; p.L = (0.1f + shade * 0.35f) * (0.5f + w) + glow * 0.3f; p.Y = lamp ? 0.6f : 0; p.P = 0.45f + glow * 0.4f;
                    if (mouthLit)
                    {
                        // The mouth's reflection: a broken column of light down the middle, ripples across it.
                        float lat = dx / MathF.Max(dy, 1e-3f);
                        float ripple = N.Value(x * 0.35f, y * 1.6f);
                        float col = MathF.Max(0, 1 - MathF.Abs(lat) / (0.22f + 0.08f * ripple));
                        float band = (MathF.Sin(y * 2.2f + ripple * 3) * 0.5f + 0.5f);
                        p.L += col * (0.25f + 0.45f * band) * MathF.Min(1, z / 4);
                        p.P = MathF.Max(0.15f, p.P * (1 - col));
                    }
                    return;
                }
                // Duckboards: planks laid across the wet middle of the floor, puddles either side.
                float puddle = N.Fbm(lateral * 3 + 7, z * 0.9f, 3);
                if (!tie && puddle > 0.62f && MathF.Abs(lateral) < 0.75f)
                {
                    p.M = water; p.L = (0.08f + shade * 0.45f) * (0.6f + 0.6f * N.Value(x * 0.7f, y * 2)) + glow * 0.3f; p.Y = lamp ? 0.6f : 0; p.P = 0.45f + glow * 0.4f;
                    return;
                }
                p.M = tie ? timber : floor; p.L = shade * (tie ? 0.55f : 0.4f) + glow * 0.25f; p.Y = lamp ? 0.5f : 0.1f; p.P = MathF.Max(glow, 0.15f);
                return;
            }
            if (frame) { p.M = timber; p.L = shade * 0.75f + glow * 0.3f; p.Y = 0.6f; p.P = glow * 0.8f; return; }
            // Rock in shards that recede with the tunnel: cellular noise in (angle, log depth).
            var (d1, d2, id) = N.Voronoi(ang * 2.6f + 20, MathF.Log(z + 0.3f) * 4.5f);
            float face = ((id >> 5) & 0xFF) / 255f;
            float jt = Math.Clamp((d2 - d1) * 3, 0, 1);
            p.M = rocks[id % 3]; p.L = light * (0.25f + 0.55f * face) * (0.5f + 0.5f * jt) + glow * 0.35f;
            p.Y = lamp ? 0.5f * MathF.Min(1, light) : 0; p.P = MathF.Max(0.2f, glow);
        });

        if (lamp)
        {
            // The lantern hangs from the frame nearest its light.
            float zf = MathF.Round(lanZ / frameEvery) * frameEvery;
            float lx = vx + a / zf * rng.R(-0.5f, 0.5f), ly = vy - b / zf * 0.9f;
            c.Glow(lx, ly + 1.5f, 6, 0.5f, 1, 0);
            c.Stamp((int)lx, (int)ly, '┬', 0.6f, 0.6f); c.Stamp((int)lx, (int)ly + 1, '│', 0.6f, 0.6f);
            c.Stamp((int)lx, (int)ly + 2, '◘', 1f, 1f);
        }
        if (kind == Kind.Glow)
        {
            // Fungus clinging to the walls, shining.
            for (int i = 0; i < 30; i++)
            {
                float zz = rng.R(1.2f, zMax * 0.8f), an = rng.R(-MathF.PI * 0.9f, -0.1f) * (rng.Chance(0.5f) ? 1 : -1);
                float fx = vx + MathF.Cos(an) * a / zz * 0.95f, fy = vy + MathF.Sin(an) * b / zz * 0.95f;
                c.Glow(fx, fy, 2.5f + 7f / zz, 0.32f, 0, 1); // the nearer the patch, the more rock it lights
                c.Stamp((int)fx, (int)fy, rng.Pick('°', '∙', '•', '*'), 0.95f, 0, 0.9f);
            }
        }
        if (kind == Kind.Collapse)
        {
            byte rubble = c.Mat("rubble", new[] { " ", ".", "▖", "▄", "▙", "█" }, Edge.Contour, 6);
            float rz = rng.R(3, 5), rx = vx + rng.R(-0.3f, 0.3f) * a / rz;
            float ry = vy + b / rz;
            c.Paint((float x, float y, ref Px p) =>
            {
                float u = (x - rx) / (a / rz * 1.8f);
                float top = ry - (1 - u * u) * (b / rz * 1.2f) * (0.7f + 0.5f * N.Fbm(x * 0.5f, 3, 3));
                if (MathF.Abs(u) > 1 || y < top) return;
                p.M = rubble; p.L = 0.2f + 0.4f * N.Fbm(x * 0.8f, y * 0.8f, 3); p.Y = 0.4f; p.P = 0.1f;
            }, rx - a, ry - b, rx + a, ry + 1);
        }
        for (int i = 0; i < 10; i++) c.Stamp(rng.I(0, W), rng.I(0, (int)vy), rng.Pick('\'', '·', ','), 0.3f, 0, 0.3f); // drips

        string cap = kind switch { Kind.Lantern => "lantern-lit", Kind.Glow => "glowing deep", Kind.Flooded => "flooded, dark", _ => "cave-in, lantern" };
        return Converter.Convert(c, new Converter.Grit(), cap);
    }
}
