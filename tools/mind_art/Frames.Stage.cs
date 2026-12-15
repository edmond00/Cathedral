#nullable disable
using Cathedral.Game.AreaArt;

namespace MindArtTool;

public static partial class Frames
{
    // ── Stage: the mind played before a crowd ──
    //
    // The field is the painted backdrop (or, behind a shadow screen, the coloured light through the
    // cloth) and the motif the figure played in front of it. The mind's id picks, in this order: the
    // theatre, the curtains' hue, the strings, the spotlight's side, an audience.

    static string Stage(V v, Mind m, int look)
    {
        int w = v.W, h = v.H;
        var k = v.C.Sub("stage-look");
        int pick = k.I(0, 3);
        var shape = look >= 0 ? (StageShape)(look % 3) : m.Stage ?? (StageShape)pick;
        Hue drape = k.F() < 0.6f ? (v.Main == Hue.Grey ? v.Accent : v.Main) : (v.Accent == Hue.Grey ? v.Main : v.Accent);
        if (drape == Hue.Grey) drape = Hue.Purple;
        bool strings = k.F() < 0.45f;
        float spot = k.R(-1, 1);
        bool crowd = k.F() < 0.6f;
        return shape switch
        {
            StageShape.Booth => Booth(v, m, drape, strings, crowd),
            StageShape.Shadow => ShadowPlay(v, m, crowd, k.F() < 0.5f),
            _ => Proscenium(v, m, drape, strings, spot, crowd),
        };
    }

    // ── A theatre's proscenium: gilt arch, curtains drawn and tied, a valance, footlights ──

    static string Proscenium(V v, Mind m, Hue drape, bool strings, float spot, bool crowd)
    {
        int w = v.W, h = v.H;
        float cx = w / 2f, ox0 = w * 0.12f, ox1 = w * 0.88f, hwo = (ox1 - ox0) / 2;
        float back = h * 0.73f, front = h * 0.86f, apron = h * 0.9f;
        float Top(float x) { float t = (x - cx) / hwo; return h * 0.14f - 4.5f * (1 - t * t); }
        bool Opening(float x, float y) => x > ox0 && x < ox1 && y > Top(x) && y < front;
        var (dy, dp) = v.T(drape, 0.75f);

        // The house: dark, the proscenium's wall round the opening.
        byte house = v.Mat("house", new[] { " ", " ", ".", ":" }, Edge.None, 0, bg: 0.4f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            p.M = house; p.L = 0.03f + 0.03f * v.N.Fbm(x * 0.2f, y * 0.2f, 2); p.Y = 0.2f; p.P = 0;
        });

        // The backdrop: the field, painted on cloth, in the spotlight's cone.
        v.Cx = cx; v.Cy = h * 0.46f; v.S = h * 0.22f;
        v.Inside = (x, y) => Opening(x, y) && y < back;
        m.Field(v);
        float sx = cx + spot * w * 0.35f, sy = Top(cx) - 2;
        float Cone(float x, float y)
        {
            // Distance from the beam's axis (from the lamp to the motif), against its widening radius.
            float ax = v.Cx - sx, ay = v.Cy + v.S - sy, al = V.Len(ax, ay);
            float t = ((x - sx) * ax + (y - sy) * ay) / (al * al);
            if (t < 0) return 0;
            float d = MathF.Abs((x - sx) * ay - (y - sy) * ax) / al, r = 3 + t * v.S * 1.15f;
            return Math.Clamp(1 - (d - r) / 4, 0, 1);
        }
        v.C.Paint((float x, float y, ref Px p) =>
        {
            if (!Opening(x, y) || y >= back) return;
            float c = Cone(x, y);
            p.L = p.L * (0.35f + 0.5f * c) + 0.1f * c;
        });

        // The boards, running back to the backdrop, and the light's pool on them.
        byte boards = v.Mat("boards", new[] { " ", ".", "-", "=" }, Edge.Contour, 2, bg: 0.6f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            if (y < back || y > apron || x < ox0 - 3 || x > ox1 + 3) return;
            float t = (y - back) / (front - back);
            float bx = cx + (x - cx) / (0.75f + 0.25f * MathF.Min(1, t));
            bool seam = MathF.Abs(bx % 4.6f) < 0.3f && y < front;
            float pool = MathF.Exp(-V.Len((x - v.Cx) / (v.S * 0.9f), (y - (back + 2)) / 2.5f));
            p.M = boards; p.Y = 0.5f; p.P = 0;
            p.L = y >= front ? 0.22f + (y < front + 0.6f ? 0.15f : 0) : (seam ? 0.03f : 0.1f + 0.05f * v.N.Value(bx * 0.3f, y * 2)) + 0.4f * pool;
        });

        v.Inside = (x, y) => Opening(x, y) && y < front;
        v.BeginMotif();
        m.Motif(v);
        v.Halo(1.5f, 0.85f);
        v.Inside = (x, y) => true;
        if (strings) Strings(v, Top(cx) + 5);

        // The curtains, drawn aside and tied back: gathered at the tie, falling free below it.
        byte velvet = v.Mat("velvet", new[] { " ", ".", ":", "¦", "|", "║" }, Edge.Contour, 10, bg: 0.8f);
        byte cord = v.Mat("tieback", MRamps.Solid, Edge.Contour, 12, bg: 0.8f);
        float tie = h * 0.52f;
        foreach (float s in new[] { -1f, 1f })
        {
            float edge = s < 0 ? ox0 : ox1;
            v.C.Paint((float x, float y, ref Px p) =>
            {
                if (y < Top(cx) - 6 || y > front) return;
                float cw = y < tie ? 5 + (w * 0.2f - 5) * MathF.Pow(1 - y / tie, 1.3f) : 5 + 5 * (y - tie) / (front - tie);
                float inset = (x - edge) * -s;           // cells in from the opening's edge, into the stage
                if (inset < -1 || inset > cw) return;
                if (MathF.Abs(y - tie) < 0.8f && inset < cw + 0.5f) { p.M = cord; p.L = 0.5f; p.Y = 0.8f; p.P = 0; return; }
                float fold = 0.5f + 0.5f * MathF.Sin(inset / MathF.Max(1, cw) * 5.5f * MathF.PI);
                p.M = velvet; p.L = 0.1f + 0.42f * fold * (1 - 0.35f * inset / MathF.Max(1, cw)); p.Y = dy; p.P = dp;
            });
        }
        // The valance, scalloped, with a tassel at every join.
        v.C.Paint((float x, float y, ref Px p) =>
        {
            if (x < ox0 - 1 || x > ox1 + 1) return;
            float t = Top(x), xm = ((x - ox0) % 8 + 8) % 8, bottom = t + 3 + 2.2f * MathF.Sqrt(MathF.Max(0, 1 - (xm - 4) * (xm - 4) / 16));
            if (y < t - 1 || y > bottom) return;
            float fold = 0.5f + 0.5f * MathF.Cos((xm - 4) / 4 * MathF.PI);
            p.M = velvet; p.L = 0.14f + 0.3f * fold + (y > bottom - 0.6f ? 0.15f : 0); p.Y = dy; p.P = dp;
        });
        for (float x = ox0 + 8; x < ox1 - 1; x += 8) v.C.Stamp((int)x, (int)(Top(x) + 4.2f), '♦', 0.75f, 0.85f, 0);

        // The proscenium's gilt: a band round the opening, a little ornament in it.
        byte gilt = v.Mat("gilt", new[] { " ", ".", ":", "=", "≡", "#" }, Edge.Contour, 14, bg: 0.8f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float t = Top(x);
            bool side = (MathF.Abs(x - ox0 + 1.2f) < 1.2f || MathF.Abs(x - ox1 - 1.2f) < 1.2f) && y > t - 2.5f && y < apron;
            bool arch = x > ox0 - 2.4f && x < ox1 + 2.4f && y < t && y > t - 2.4f;
            if (!side && !arch) return;
            float orn = 0.5f + 0.5f * MathF.Sin((arch ? x : y) * 2.1f);
            p.M = gilt; p.L = 0.25f + 0.25f * orn; p.Y = 0.85f; p.P = 0;
        });

        // Footlights along the apron, and the audience's heads in the dark below.
        var fr = v.C.Sub("stage-lights");
        for (float x = ox0 + 3; x < ox1 - 1; x += 6.5f)
        {
            v.C.Glow(x, front - 0.5f, 4.5f, 0.35f, 0.9f, 0, 1.6f);
            v.C.Stamp((int)x, (int)front, '▴', 1f, 0.9f, 0);
        }
        if (crowd) Heads(v, h + 1.2f, fr.I(6, 9), fr, 0.3f);

        string hue = drape == Hue.Gold ? "gold" : "purple";
        return $"proscenium, {hue} curtains{(strings ? ", on strings" : "")}, a spotlight{(crowd ? ", an audience" : "")}";
    }

    // ── A street booth: striped cloth, a sign with the name, the play in its window ──

    static string Booth(V v, Mind m, Hue drape, bool strings, bool crowd)
    {
        int w = v.W, h = v.H;
        float cx = w / 2f, bw = w * 0.34f, top = h * 0.13f;
        float wx = w * 0.27f, wy0 = h * 0.25f, wy1 = h * 0.72f;
        var (dy, dp) = v.T(drape, 0.75f);
        bool Window(float x, float y) => MathF.Abs(x - cx) < wx && y > wy0 && y < wy1;

        // The street at night: roofs against a dark sky, a lit window or two, cobbles.
        var sr = v.C.Sub("stage-street");
        var roofs = new List<(float x, float hw, float ridge)>();
        for (float x = -4; x < w + 8; x += sr.R(9, 15)) roofs.Add((x, sr.R(5, 8), h * sr.R(0.12f, 0.3f)));
        byte sky = v.Mat("night", MRamps.Stars, Edge.None, 0, bg: 0.5f);
        byte town = v.Mat("town", new[] { " ", " ", "." }, Edge.Contour, 1, bg: 0.3f);
        byte cobble = v.Mat("street", Ramps.Cobble, Edge.None, 1, bg: 0.5f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float roof = float.MaxValue;
            foreach (var (rx, hw, ridge) in roofs) roof = MathF.Min(roof, ridge + MathF.Abs(x - rx) * 0.9f + (MathF.Abs(x - rx) > hw ? 99 : 0));
            if (y > h * 0.86f) { p.M = cobble; p.L = 0.05f + 0.1f * v.N.Value(x * 0.8f, y * 1.6f); p.Y = 0.3f; p.P = 0; }
            else if (y > roof) { p.M = town; p.L = 0.03f; p.Y = 0.1f; p.P = 0.1f; }
            else { p.M = sky; p.L = 0.02f + 0.03f * y / h; p.Y = 0; p.P = 0.2f; }
        });
        for (int i = 0; i < 5; i++)
        {
            float x = sr.R(2, w - 3), y = sr.R(h * 0.35f, h * 0.7f);
            if (MathF.Abs(x - cx) < bw + 2) continue;
            v.C.Rect(town, x, y, x + 1.6f, y + 1.4f, (a, b) => 0.5f, 0.8f, 0);
        }
        for (int i = 0; i < 18; i++) v.C.Stamp(sr.I(0, w), sr.I(0, (int)(h * 0.12f)), sr.Pick('.', '·', '*'), sr.R(0.3f, 0.6f));

        // The backdrop in the window, then the play.
        v.Cx = cx; v.Cy = (wy0 + wy1) / 2 + 1.5f; v.S = (wy1 - wy0) * 0.43f;
        v.Inside = Window;
        m.Field(v);
        v.C.Paint((float x, float y, ref Px p) => { if (Window(x, y)) p.L = 0.04f + 0.4f * p.L; });
        v.BeginMotif();
        m.Motif(v);
        v.Halo(1.4f, 0.85f);
        v.Inside = (x, y) => true;
        if (strings) Strings(v, wy0 + 1.5f);

        // The booth: striped cloth over a frame, a pediment and a pennant, the window cut in it.
        byte cloth = v.Mat("booth", new[] { " ", ".", ":", "¦", "|", "║" }, Edge.Contour, 8, bg: 0.8f);
        byte wood = v.Mat("booth-wood", MRamps.Solid, Edge.Contour, 9, bg: 0.8f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float dx = MathF.Abs(x - cx);
            bool pediment = y < top && y > top - (bw + 1 - dx) * 0.45f && dx < bw + 1;
            bool body = y >= top && dx < bw;
            if (!pediment && !body) return;
            if (Window(x, y)) return;
            if (pediment || (y >= top && y < top + 1)) { p.M = wood; p.L = 0.22f + 0.1f * MathF.Max(0, 1 - y / top); p.Y = 0.7f; p.P = 0; return; }
            int stripe = (int)MathF.Floor((x - cx + bw) / 3.4f);
            float fold = 0.6f + 0.4f * MathF.Sin((x - cx) * 1.85f);
            bool dark = (stripe & 1) == 1;
            p.M = cloth; p.L = (dark ? 0.1f : 0.26f) * fold; (p.Y, p.P) = dark ? (0, 0) : (dy, dp);
        });
        // The pennant on its pole.
        v.C.Line(wood, cx, top - (bw + 1) * 0.45f, cx, 0.3f, 0.5f, 0.3f, 0.7f, 0);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float t = x - cx;
            if (t > 0 && t < 6 && MathF.Abs(y - 1.8f - 0.2f * MathF.Sin(t)) < 1.5f * (1 - t / 6)) { p.M = cloth; p.L = 0.4f; p.Y = dy; p.P = dp; }
        });
        // The playboard under the window, the swag over it, the sign with the name.
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float dx = MathF.Abs(x - cx);
            if (dx < wx + 1.5f && y >= wy1 && y < wy1 + 2) { p.M = wood; p.L = y < wy1 + 0.7f ? 0.45f : 0.2f; p.Y = 0.7f; p.P = 0; return; }
            float xm = ((x - cx + wx) % 6 + 6) % 6, swag = wy0 + 1 + 1.6f * MathF.Sqrt(MathF.Max(0, 1 - (xm - 3) * (xm - 3) / 9));
            if (dx < wx && y > wy0 - 0.2f && y < swag) { p.M = cloth; p.L = 0.3f + 0.15f * MathF.Cos((xm - 3) / 3 * MathF.PI); p.Y = dy; p.P = dp; }
        });
        string text = m.Name.ToUpperInvariant();
        float sw = text.Length / 2f + 2;
        bool sign = sw < bw - 1;
        if (sign)
        {
            float sy0 = top + 2.2f, sy1 = top + 5.4f;
            v.C.Paint((float x, float y, ref Px p) =>
            {
                if (MathF.Abs(x - cx) < sw && y > sy0 && y < sy1) { p.M = wood; p.L = MathF.Abs(x - cx) > sw - 0.8f || y < sy0 + 0.6f || y > sy1 - 0.6f ? 0.45f : 0.06f; p.Y = 0.75f; p.P = 0; }
            });
            v.C.StampText((int)MathF.Round(cx - text.Length / 2f), (int)((sy0 + sy1) / 2), text, 1f, 0, 0);
        }
        // Two lanterns on brackets, and the crowd in front.
        foreach (float s in new[] { -1f, 1f })
        {
            float lx = cx + s * (bw + 2.5f), ly = h * 0.34f;
            v.C.Line(wood, cx + s * bw, ly - 2, lx, ly - 2, 0.5f, 0.25f, 0.6f, 0);
            v.C.Glow(lx, ly, 9, 0.35f, 0.9f, 0);
            v.C.Rect(wood, lx - 0.8f, ly - 1.2f, lx + 0.8f, ly + 1.2f, (a, b) => 0.9f, 0.9f, 0);
        }
        if (crowd) Heads(v, h + 0.5f, 6, v.C.Sub("stage-crowd"), 0.35f);
        string hue = drape == Hue.Gold ? "gold" : "purple";
        return $"booth, {hue} stripes{(sign ? ", the name on its sign" : "")}{(strings ? ", on strings" : "")}{(crowd ? ", a crowd" : "")}";
    }

    // ── A shadow play: the figure on a lit screen, the light through the cloth coloured by the field ──

    static string ShadowPlay(V v, Mind m, bool crowd, bool arched)
    {
        int w = v.W, h = v.H;
        float cx = w / 2f, x0 = w * 0.09f, x1 = w * 0.91f, y0 = h * 0.06f, y1 = h * 0.74f;
        float Arch(float x) { float t = (x - cx) / ((x1 - x0) / 2); return arched ? y0 + 7 * t * t : y0; }
        bool Screen(float x, float y) => x > x0 && x < x1 && y < y1 && y > Arch(x);
        float lx = cx + w * 0.12f, ly = h * 0.42f;     // the lamp behind the cloth

        byte dark = v.Mat("tent", new[] { " ", " ", "." }, Edge.None, 0, bg: 0.3f);
        v.C.Paint((float x, float y, ref Px p) => { p.M = dark; p.L = 0.02f + 0.02f * v.N.Fbm(x * 0.3f, y * 0.1f, 2); p.Y = 0.2f; p.P = 0; });

        v.Cx = cx; v.Cy = h * 0.4f; v.S = h * 0.25f;
        v.Inside = Screen;
        m.Field(v);
        float fmax = 1e-3f;
        foreach (var px in v.C.Px) fmax = MathF.Max(fmax, px.L);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            if (!Screen(x, y)) return;
            float lamp = MathF.Exp(-V.Len(x - lx, (y - ly) * 1.3f) / 26f);
            p.L = 0.3f + 0.3f * p.L / fmax + 0.35f * lamp;
            p.Y = MathF.Max(p.Y, 0.45f * lamp + 0.15f);
        });

        // The figure: pressed to the cloth, dark, its own colours showing faintly through it.
        v.BeginMotif();
        m.Motif(v);
        float mmax = 1e-3f;
        for (int i = 0; i < v.C.Px.Length; i++) if (v.C.Px[i].M >= v.MotifFrom) mmax = MathF.Max(mmax, v.C.Px[i].L);
        for (int i = 0; i < v.C.Px.Length; i++)
        {
            ref var p = ref v.C.Px[i];
            if (p.M >= v.MotifFrom) p.L = 0.03f + 0.16f * p.L / mmax;
        }
        v.Inside = (x, y) => true;
        // The rods that work it, from below.
        byte rod = v.Mat("rod", new[] { " ", "." }, Edge.Linear, 15, bg: 0.1f);
        v.C.Line(rod, v.Cx - v.S * 0.35f, v.Cy + v.S * 0.55f, v.Cx - v.S * 0.75f, h + 1, 0.4f, 0.02f);
        v.C.Line(rod, v.Cx + v.S * 0.4f, v.Cy - v.S * 0.1f, v.Cx + v.S * 1.1f, h + 1, 0.4f, 0.02f);

        // The frame, the booth's cloth under it.
        byte frame = v.Mat("screen-frame", MRamps.Solid, Edge.Contour, 13, bg: 0.7f);
        byte skirt = v.Mat("skirt", new[] { " ", ".", ":", "¦" }, Edge.None, 12, bg: 0.6f);
        v.C.Paint((float x, float y, ref Px p) =>
        {
            float a = Arch(x);
            bool bar = (x > x0 - 1.4f && x < x1 + 1.4f && y > a - 1.4f && y < y1 + 1.4f) && !Screen(x, y);
            if (bar) { p.M = frame; p.L = 0.16f + 0.06f * v.N.Value(x, y); p.Y = 0.6f; p.P = 0; return; }
            if (y >= y1 + 1.4f && x > x0 - 3 && x < x1 + 3) { p.M = skirt; p.L = 0.04f + 0.03f * (0.5f + 0.5f * MathF.Sin(x * 1.3f)); p.Y = 0.3f; p.P = 0; }
        });
        if (crowd) Heads(v, h * 0.98f, 6, v.C.Sub("stage-crowd"), 0.15f, big: true);
        return $"shadow play, {(arched ? "an arched screen" : "a square screen")}, the rods below{(crowd ? ", an audience" : "")}";
    }

    /// <summary>A puppet's strings from a cross-bar above down to its head and hands.</summary>
    static void Strings(V v, float barY)
    {
        byte s = v.Mat("strings", new[] { " ", "." }, Edge.Linear, 16, bg: 0.1f);
        byte bar = v.Mat("control", MRamps.Solid, Edge.Contour, 17, bg: 0.7f);
        float bx = v.Cx, by = barY;
        v.C.Line(bar, bx - 6, by, bx + 6, by, 0.9f, 0.35f, 0.5f, 0);
        v.C.Line(bar, bx, by - 1.5f, bx, by + 1.5f, 0.9f, 0.35f, 0.5f, 0);
        (float u, float w)[] to = { (-0.75f, -0.35f), (0, -0.95f), (0.75f, -0.35f) };
        float[] from = { -6, 0, 6 };
        for (int i = 0; i < to.Length; i++)
            v.C.Line(s, bx + from[i], by, v.Cx + to[i].u * v.S, v.Cy + to[i].w * v.S, 0.4f, 0.6f);
    }

    /// <summary>A row of heads and shoulders, dark against what is behind them, their crowns caught by the stage's light.</summary>
    static void Heads(V v, float baseY, int count, Rng r, float rim, bool big = false)
    {
        byte crowd = v.Mat("crowd", new[] { " ", " ", "." }, Edge.Contour, 30, bg: 0.1f);
        float step = v.W / (float)count, scale = big ? 1.35f : 1;
        var heads = new List<(float x, float y, float r)>();
        for (int i = 0; i < count; i++) heads.Add((step * (i + 0.5f) + r.R(-step * 0.25f, step * 0.25f), baseY - r.R(5, 7) * scale, r.R(2.4f, 3.2f) * scale));
        v.C.Paint((float x, float y, ref Px p) =>
        {
            foreach (var (hx, hy, hr) in heads)
            {
                float head = V.Len(x - hx, (y - hy) * 0.9f), shoulders = V.Len((x - hx) / (hr * 2.3f), (y - (hy + hr * 2.4f)) / (hr * 1.6f));
                if (head < hr || shoulders < 1)
                {
                    p.M = crowd; p.Y = 0.6f; p.P = 0;
                    p.L = head < hr && head > hr - 0.6f && y < hy - hr * 0.3f ? rim : 0.015f;
                    return;
                }
            }
        }, 0, baseY - 9 * scale - 4, v.W, v.H);
    }
}
