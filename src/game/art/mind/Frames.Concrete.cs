#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

// ── The concrete frames ──
//
// A concrete frame is a thing that holds the mind's one symbol, and in holding it says what a second
// symbol used to: bread in chains, a rat in jaws, a sword on an anvil. Each is drawn in **stage**
// units, (0,0) the picture's centre, 1 half its height, y down (the picture runs to ±4/3 across),
// with a pen whose parts are lit as raised work, as a symbol's are (Pen.Fill). The field stays what
// it is in the abstract frames, the light the thing stands in: a glory, a sky, a sea, a throat.
// The mind's id picks a look, and within a look the rest (a side, a count, a lean).

public static partial class Frames
{
    /// <summary>Whether a frame is a thing that holds the symbol (and is named by hand) rather than a mood (and is drafted).</summary>
    public static bool IsConcrete(Frame f) => f >= Frame.Plinth && f <= Frame.Anvil;

    /// <summary>Whether a frame is only ever named by hand, though it holds no thing: never drafted, never a fallback.</summary>
    public static bool IsNamedOnly(Frame f) => IsConcrete(f) || f == Frame.Notebook || f == Frame.Work;

    /// <summary>How many looks a frame has: the look drawn is the mind's own unless one is asked for (Draw's look).</summary>
    public static int Looks(Frame f) => f switch
    {
        Frame.Emblem => 6, Frame.Lancet => 4, Frame.Folio => 4, Frame.Tunnel => 4, Frame.Inkblot => 2, Frame.Aura => 3,
        Frame.Pyre => 4, Frame.Shadow => 4, Frame.Notebook => 2, Frame.Tapestry => 3, Frame.Eclipse => 4, Frame.Plinth => 4, Frame.Vessel => 4, Frame.Hands => 3, Frame.Chains => 4,
        Frame.Fangs => 3, Frame.Lightning => 3, Frame.Flower => 4, Frame.Web => 3, Frame.Door => 5, Frame.Leaves => 4,
        Frame.Roots => 3, Frame.Sea => 4, Frame.Anvil => 3,
        _ => 1,
    };

    static string Concrete(V v, MindRecipe m, Frame f, int look) => f switch
    {
        Frame.Hands => Hands(v, m, look),
        Frame.Chains => Chains(v, m, look),
        Frame.Fangs => Fangs(v, m, look),
        Frame.Lightning => Lightning(v, m, look),
        Frame.Flower => Flower(v, m, look),
        Frame.Web => Web(v, m, look),
        Frame.Door => Door(v, m, look),
        Frame.Leaves => Leaves(v, m, look),
        Frame.Roots => Roots(v, m, look),
        Frame.Sea => Sea(v, m, look),
        Frame.Anvil => Anvil(v, m, look),
        _ => "",
    };

    // ── Stage units ──

    /// <summary>Puts the motif's coordinates on the stage: the picture's centre, 1 = half its height.</summary>
    static void Stage(V v) { v.Cx = v.W / 2f; v.Cy = v.H / 2f; v.S = v.H / 2f; }

    /// <summary>A pen over the stage, with materials of its own (so its parts meet another pen's in a contour).</summary>
    static Pen StagePen(V v) { Stage(v); return new Pen(v, new Dictionary<Role, byte>()); }

    static float SX(V v, float x) => v.W / 2f + x * v.H / 2f;
    static float SY(V v, float y) => v.H / 2f + y * v.H / 2f;
    static float UX(V v, float cx) => (cx - v.W / 2f) / (v.H / 2f);
    static float UY(V v, float cy) => (cy - v.H / 2f) / (v.H / 2f);

    /// <summary>
    /// The field, centred at (x, y) and s across, within <paramref name="inside"/> (stage units), its
    /// light then multiplied by <paramref name="light"/> (stage units).
    /// </summary>
    static void Backdrop(V v, MindRecipe m, float x, float y, float s, Func<float, float, bool> inside, Func<float, float, float> light, float warp = 0.15f)
    {
        v.Cx = SX(v, x); v.Cy = SY(v, y); v.S = s * v.H / 2f;
        v.Inside = (cx, cy) => inside(UX(v, cx), UY(v, cy));
        v.Warp = warp;
        m.Field(v);
        v.Warp = 0;
        v.Inside = (cx, cy) => true;
        v.C.Paint((float cx, float cy, ref Px p) =>
        {
            float sx = UX(v, cx), sy = UY(v, cy);
            if (inside(sx, sy)) p.L = Math.Clamp(p.L * light(sx, sy), 0, 1);
        });
    }

    /// <summary>The motif at (x, y), s its size, all in stage units; turned by <paramref name="turn"/>.</summary>
    static void PutMotif(V v, MindRecipe m, float x, float y, float s, float halo = 1.4f, float strength = 0.85f, float turn = 0)
    {
        v.Cx = SX(v, x); v.Cy = SY(v, y); v.S = s * v.H / 2f; v.Turn = turn;
        v.BeginMotif();
        m.Motif(v);
        v.Turn = 0;
        if (halo > 0) v.Halo(halo, strength);
    }

    /// <summary>Points along a quadratic curve from a to b bent toward c, every <paramref name="step"/> of its length.</summary>
    static List<(float x, float y, float a)> Along((float x, float y) a, (float x, float y) c, (float x, float y) b, float step)
    {
        var fine = new List<(float x, float y)>();
        for (int i = 0; i <= 200; i++)
        {
            float t = i / 200f, u = 1 - t;
            fine.Add((u * u * a.x + 2 * u * t * c.x + t * t * b.x, u * u * a.y + 2 * u * t * c.y + t * t * b.y));
        }
        var outp = new List<(float, float, float)>();
        float carried = 0;
        for (int i = 1; i < fine.Count; i++)
        {
            float dx = fine[i].x - fine[i - 1].x, dy = fine[i].y - fine[i - 1].y, len = V.Len(dx, dy);
            float ang = MathF.Atan2(dy, dx);
            while (carried <= len)
            {
                float t = carried / MathF.Max(len, 1e-6f);
                outp.Add((fine[i - 1].x + dx * t, fine[i - 1].y + dy * t, ang));
                carried += step;
            }
            carried -= len;
        }
        return outp;
    }

    // ── Hands: held up, offered, reached for ──
    //
    // A hand is drawn as a sculptor would block it, not as a sign: a forearm, the heel and the palm, four
    // fingers of their own lengths jointed twice and a thumb, lit from the upper left. Seen from the
    // side, palm up, the far fingers stand a little higher than the near ones (the eye is above them),
    // and the near fingers curl over the thing they hold.

    static string Hands(V v, MindRecipe m, int look)
    {
        var k = v.C.Sub("hands-look");
        int pick = look >= 0 ? look % 3 : k.I(0, 3);   // 0 two hands holding it up, 1 one hand offering it, 2 a hand reaching for it
        bool sleeve = k.F() < 0.65f;
        bool ring = k.F() < 0.3f;
        float side = k.F() < 0.5f ? -1 : 1;
        Void(v, 0.03f);

        // Behind: a glory of the field round where the motif will be.
        float my = pick == 2 ? -0.32f : pick == 1 ? 0.1f : 0.04f;
        float mx = pick == 1 ? 0.36f * side : 0;
        float nim = pick == 2 ? 0.7f : 0.86f;
        int rays = 2 * k.I(7, 12);
        Backdrop(v, m, mx, my, 0.7f, (x, y) => V.Len(x - mx, y - my) < nim, (x, y) =>
        {
            float d = V.Len(x - mx, y - my), an = MathF.Atan2(y - my, x - mx);
            float ray = 0.6f + 0.4f * MathF.Pow(0.5f + 0.5f * MathF.Cos(an * rays), 2);
            return Smooth01((nim - d) / (nim * 0.8f)) * ray * 1.6f;
        });

        var p = StagePen(v);
        switch (pick)
        {
            case 0:
            {
                // Two hands from either side, palms up, the fingertips nearly meeting under it.
                float k0 = k.R(0.3f, 0.34f);
                var right = p.Child(0.09f + 1.08f * k0, 0.5f, k0);
                var left = p.Child(-(0.09f + 1.08f * k0), 0.5f, k0, mirror: true);
                HandThumb(left); HandThumb(right);
                PutMotif(v, m, mx, my, 0.56f, 1.3f, 0.6f);
                Stage(v);
                SideHand(left, sleeve, false); SideHand(right, sleeve, ring);
                return "held up in two hands" + (sleeve ? ", sleeved" : "");
            }
            case 1:
            {
                // One hand, palm up, from one side: it rests on the palm.
                float k1 = k.R(0.4f, 0.44f);
                var hand = p.Child(side * (0.34f + 0.35f * k1), 0.58f, k1, mirror: side < 0);
                HandThumb(hand);
                PutMotif(v, m, mx, my, 0.54f, 1.3f, 0.6f);
                Stage(v);
                SideHand(hand, sleeve, ring);
                return "offered on one hand" + (sleeve ? ", sleeved" : "");
            }
            default:
            {
                // A hand reaching up for it, fingers open, the palm to us; it hangs just out of reach.
                PutMotif(v, m, mx, my, 0.52f, 1.5f, 0.75f);
                Stage(v);
                float k2 = k.R(0.38f, 0.42f);
                var hand = p.Child(0.08f * side, 0.62f, k2, side * 0.12f, mirror: side < 0);
                OpenHand(hand, sleeve, ring);
                return "reached for by an open hand" + (sleeve ? ", sleeved" : "");
            }
        }
    }

    /// <summary>The thumb of a palm-up hand seen from the side: it rises behind what the hand holds.</summary>
    static void HandThumb(Pen p)
    {
        p.Fill(Role.Flesh, Sd.Taper(0.55f, -0.08f, 0.36f, -0.48f, 0.26f, 0.21f) | Sd.Taper(0.36f, -0.48f, 0.2f, -0.74f, 0.21f, 0.17f), 0.64f, 0.08f);
        p.Fill(Role.Bone, Sd.Ell(0.23f, -0.69f, 0.055f, 0.08f).Turn(-0.6f, 0.23f, -0.69f), 0.8f, 0.03f);
    }

    /// <summary>A right hand, palm up, seen from the side, fingers to the left: forearm, palm and fingers.</summary>
    static void SideHand(Pen p, bool sleeve, bool ring)
    {
        p.Fill(Role.Flesh, Sd.Taper(0.7f, 0.04f, 3.6f, 2.1f, 0.46f, 0.64f), 0.6f, 0.14f);
        p.Fill(Role.Flesh, Sd.Poly(0.86f, -0.15f, 0.94f, 0.25f, -0.4f, 0.27f, -0.47f, -0.05f).Grow(0.07f), 0.66f, 0.14f);
        // The far fingers first and a little higher: little, ring, middle, index.
        float[] lift = { -0.22f, -0.15f, -0.075f, 0f }, len = { 0.6f, 0.76f, 0.84f, 0.77f }, wd = { 0.12f, 0.135f, 0.145f, 0.14f };
        for (int i = 0; i < 4; i++)
        {
            float y0 = 0.08f + lift[i], x0 = -0.38f, l = len[i], w = wd[i];
            float jx = x0 - l * 0.52f, jy = y0 + 0.03f;
            var f = Sd.Taper(x0 + 0.05f, y0, jx, jy, w * 1.05f, w * 0.95f) | Sd.Taper(jx, jy, x0 - l, y0 - 0.13f - 0.03f * i, w * 0.95f, w * 0.78f);
            p.Fill(Role.Flesh, f, 0.58f + 0.05f * i, 0.055f);
            if (ring && i == 1) p.Fill(Role.Gold, Sd.Box(x0 - 0.16f, y0 + 0.01f, 0.035f, w * 0.62f, 0.02f), 0.85f, 0.02f);
        }
        // A crease across the palm.
        p.Fill(Role.Ink, Sd.Bez(0.62f, 0.02f, 0.2f, -0.06f, -0.28f, 0.0f, 0.025f, 0.02f));
        if (sleeve)
        {
            p.Fill(Role.Cloth, Sd.Taper(1.5f, 0.6f, 3.8f, 2.25f, 0.8f, 0.96f), 0.55f, 0.16f);
            p.Fill(Role.Cloth, Sd.Line(1.32f, 0.3f, 1.75f, 1.02f, 0.2f), 0.72f, 0.06f);
        }
    }

    /// <summary>A right hand open, palm to us, fingers up, from a forearm below.</summary>
    static void OpenHand(Pen p, bool sleeve, bool ring)
    {
        p.Fill(Role.Flesh, Sd.Taper(0.04f, 0.6f, 0.2f, 2.8f, 0.66f, 0.76f), 0.58f, 0.14f);
        // The thumb, out to the side, behind the palm's edge.
        p.Fill(Role.Flesh, Sd.Taper(-0.3f, 0.42f, -0.72f, 0.02f, 0.3f, 0.24f) | Sd.Taper(-0.72f, 0.02f, -0.86f, -0.3f, 0.24f, 0.19f), 0.62f, 0.08f);
        // The fingers, each of its own length, spread a little; two creases each.
        (float x, float a, float l, float w)[] fingers = { (-0.3f, -0.16f, 0.72f, 0.19f), (-0.09f, -0.04f, 0.86f, 0.2f), (0.12f, 0.07f, 0.8f, 0.19f), (0.31f, 0.2f, 0.62f, 0.17f) };
        foreach (var (fx, fa, fl, fw) in fingers)
        {
            float bx = fx, by = -0.12f, tx = bx + MathF.Sin(fa) * fl, ty = by - MathF.Cos(fa) * fl;
            p.Fill(Role.Flesh, Sd.Taper(bx, by + 0.1f, tx, ty, fw, fw * 0.78f), 0.66f, 0.07f);
            foreach (float t in new[] { 0.42f, 0.72f })
            {
                float cx = bx + (tx - bx) * t, cy = by + (ty - by) * t;
                p.Fill(Role.Ink, Sd.Line(cx - fw * 0.28f * MathF.Cos(fa), cy - fw * 0.28f * MathF.Sin(fa), cx + fw * 0.28f * MathF.Cos(fa), cy + fw * 0.28f * MathF.Sin(fa), 0.022f));
            }
            if (ring && fx > 0.1f && fx < 0.2f)
            {
                float rx = bx + (tx - bx) * 0.22f, ry = by + (ty - by) * 0.22f;
                p.Fill(Role.Gold, Sd.Box(rx, ry, fw * 0.6f, 0.035f, 0.02f).Turn(fa, rx, ry), 0.85f, 0.02f);
            }
        }
        // The palm, over the fingers' roots, its lines.
        p.Fill(Role.Flesh, Sd.Poly(-0.42f, -0.16f, 0.42f, -0.1f, 0.36f, 0.62f, -0.34f, 0.64f).Grow(0.08f), 0.7f, 0.16f);
        p.Fill(Role.Ink, Sd.Bez(-0.38f, 0.02f, -0.05f, 0.12f, 0.34f, -0.02f, 0.022f, 0.018f));
        p.Fill(Role.Ink, Sd.Bez(-0.3f, 0.12f, -0.18f, 0.42f, 0.0f, 0.6f, 0.022f, 0.018f));
        if (sleeve)
        {
            p.Fill(Role.Cloth, Sd.Taper(0.1f, 1.05f, 0.25f, 2.9f, 0.94f, 1.05f), 0.55f, 0.16f);
            p.Fill(Role.Cloth, Sd.Line(-0.38f, 1.0f, 0.55f, 1.04f, 0.18f), 0.72f, 0.06f);
        }
    }

    // ── Chains: bound, crossed, hung, locked ──

    static string Chains(V v, MindRecipe m, int look)
    {
        var k = v.C.Sub("chains-look");
        int pick = look >= 0 ? look % 4 : k.I(0, 4);   // 0 crossed and locked, 1 wound across, 2 hung from above, 3 a loop locked round it
        float side = k.F() < 0.5f ? -1 : 1;
        float link = k.R(0.15f, 0.18f);
        Void(v, 0.02f);
        // The field, dim, as a wall in the dark the chains are fixed to.
        Backdrop(v, m, 0, 0, 0.9f, (x, y) => true, (x, y) => 0.55f * Smooth01(1.45f - 0.6f * V.Len(x, y * 1.2f)), 0.1f);
        var a = StagePen(v);
        var b = new Pen(v, new Dictionary<Role, byte>());
        float w = link * 0.27f;

        void Chain(List<(float x, float y, float a)> pts, int from = 0, int to = int.MaxValue)
        {
            for (int i = Math.Max(0, from); i < Math.Min(pts.Count, to); i++)
            {
                var (x, y, an) = pts[i];
                float c = MathF.Cos(an), s = MathF.Sin(an);
                if (i % 2 == 0) a.Fill(Role.Metal, Sd.ERing(0, 0, link * 0.56f, link * 0.32f, w).Turn(an).At(x, y), 0.7f, w * 0.7f);
                else b.Fill(Role.Metal, Sd.Line(x - c * link * 0.42f, y - s * link * 0.42f, x + c * link * 0.42f, y + s * link * 0.42f, w * 1.3f), 0.62f, w * 0.6f);
            }
        }
        void Padlock(float x, float y, float s)
        {
            var q = a.Child(x, y, s);
            q.Fill(Role.Metal, Sd.Arc(0, -0.3f, 0.38f, 0.15f, MathF.PI, 2 * MathF.PI) | Sd.Line(-0.38f, -0.3f, -0.38f, 0, 0.15f) | Sd.Line(0.38f, -0.3f, 0.38f, 0, 0.15f), 0.72f, 0.06f);
            q.Fill(Role.Gold, Sd.Box(0, 0.28f, 0.56f, 0.4f, 0.1f), 0.72f, 0.12f);
            q.Fill(Role.Ink, Sd.Circle(0, 0.2f, 0.1f) | Sd.Poly(-0.06f, 0.22f, 0.06f, 0.22f, 0.1f, 0.5f, -0.1f, 0.5f));
        }
        void Staple(float x, float y)
        {
            a.Fill(Role.Metal, Sd.Ring(x, y, 0.07f, 0.035f), 0.6f, 0.03f);
            b.Fill(Role.Stone, Sd.Box(x, y + 0.02f, 0.12f, 0.1f, 0.03f), 0.3f, 0.05f);
        }

        switch (pick)
        {
            case 0:
            {
                PutMotif(v, m, 0, -0.04f, 0.6f, 1.2f, 0.7f);
                Stage(v);
                var c1 = Along((-1.5f, -1.15f), (0, 0.12f), (1.5f, 1.15f), link * 0.78f);
                var c2 = Along((1.5f, -1.15f), (0, 0.12f), (-1.5f, 1.15f), link * 0.78f);
                Chain(c1); Chain(c2);
                Padlock(0.02f, 0.26f, 0.2f);
                return "crossed with chains, locked";
            }
            case 1:
            {
                PutMotif(v, m, 0, 0, 0.6f, 1.2f, 0.7f);
                Stage(v);
                float y1 = k.R(-0.28f, -0.18f), y2 = k.R(0.18f, 0.3f), t = side * k.R(0.04f, 0.1f);
                Staple(-1.22f, y1 - t); Staple(1.22f, y1 + t); Staple(-1.22f, y2 + t); Staple(1.22f, y2 - t);
                Chain(Along((-1.22f, y1 - t), (0, y1 + 0.14f), (1.22f, y1 + t), link * 0.78f));
                Chain(Along((-1.22f, y2 + t), (0, y2 + 0.14f), (1.22f, y2 - t), link * 0.78f));
                Padlock(side * 0.34f, y2 + 0.2f, 0.17f);
                return "wound across with chains";
            }
            case 2:
            {
                PutMotif(v, m, 0, 0.22f, 0.56f, 1.2f, 0.7f);
                Stage(v);
                float sx = k.R(0.55f, 0.8f), ax = 0.2f, ay = -0.22f;
                Chain(Along((-sx, -1.1f), (-(sx + ax) / 2 - 0.05f, (-1.1f + ay) / 2), (-ax, ay), link * 0.78f));
                Chain(Along((sx, -1.1f), ((sx + ax) / 2 + 0.05f, (-1.1f + ay) / 2), (ax, ay), link * 0.78f));
                a.Fill(Role.Metal, Sd.Ring(-ax, ay + 0.04f, 0.07f, 0.035f) | Sd.Ring(ax, ay + 0.04f, 0.07f, 0.035f), 0.75f, 0.03f);
                return "hung on chains";
            }
            default:
            {
                // A loop round it, tilted: the far side behind it, the near side and the lock before it.
                float tilt = side * k.R(0.12f, 0.28f), rx = 0.92f, ry = 0.34f;
                var loop = new List<(float x, float y, float a)>();
                int n = (int)(2 * MathF.PI * MathF.Sqrt((rx * rx + ry * ry) / 2) / (link * 0.78f));
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)n * 2 * MathF.PI, ex = rx * MathF.Cos(t), ey = ry * MathF.Sin(t) + 0.08f;
                    float x = ex * MathF.Cos(tilt) - ey * MathF.Sin(tilt), y = ex * MathF.Sin(tilt) + ey * MathF.Cos(tilt);
                    float dx = -rx * MathF.Sin(t), dy = ry * MathF.Cos(t);
                    loop.Add((x, y, MathF.Atan2(dx * MathF.Sin(tilt) + dy * MathF.Cos(tilt), dx * MathF.Cos(tilt) - dy * MathF.Sin(tilt))));
                }
                Chain(loop, n / 2, n);
                PutMotif(v, m, 0, -0.06f, 0.58f, 1.2f, 0.7f);
                Stage(v);
                Chain(loop, 0, n / 2);
                var low = loop[n / 4];
                Padlock(low.x, low.y + 0.14f, 0.19f);
                return "looped in a chain, locked";
            }
        }
    }

    // ── Fangs: in open jaws ──

    static string Fangs(V v, MindRecipe m, int look)
    {
        var k = v.C.Sub("fangs-look");
        int pick = look >= 0 ? look % 3 : k.I(0, 3);   // 0 a beast's maw, 1 a serpent's, 2 a skull's jaws
        float rx = pick == 1 ? 1.0f : 1.12f, ry = pick == 1 ? 0.8f : 0.72f, cy = 0.04f;
        float Mouth(float x, float y) => 1 - V.Len(x / rx, (y - cy) / ry);
        Void(v, 0.01f);

        // Round the mouth: fur, scales or the dark of the skull.
        var (oy, op) = v.T(pick == 1 ? Hue.Purple : v.Main, 0.3f);
        byte hide = v.Mat("jaw-hide", pick == 1 ? new[] { " ", ".", "∩", "⌒", "≈", "%" } : new[] { " ", ".", "'", "\"", "≈", "%", "▓" }, Edge.None, 2, bg: 0.7f);
        if (pick != 2)
            v.C.Paint((float x, float y, ref Px p) =>
            {
                float sx = UX(v, x), sy = UY(v, y);
                if (Mouth(sx, sy) > -0.02f) return;
                float n = pick == 1 ? 0.5f + 0.5f * MathF.Sin(sx * 22 + MathF.Sin(sy * 26) * 1.4f) * MathF.Sin(sy * 26) : v.N.Fbm(x * 0.35f, y * 0.9f, 3);
                float muzzle = Smooth01(1 - (V.Len(sx / (rx + 0.5f), (sy - cy) / (ry + 0.45f)) - 1) * 2.5f);
                p.M = hide; p.L = (0.05f + 0.22f * n) * (0.35f + 0.65f * muzzle); p.Y = oy; p.P = op;
            });

        // The throat: dark, the field deep in it.
        Backdrop(v, m, 0, cy, 0.6f, (x, y) => Mouth(x, y) > 0, (x, y) => 0.15f + 0.85f * Smooth01(Mouth(x, y) * 1.6f), 0.25f);
        var p = StagePen(v);
        if (pick == 0)
            p.Fill(Role.Blood, Sd.Ell(0, cy + ry * 0.78f, rx * 0.42f, ry * 0.3f), 0.42f, 0.1f);   // the tongue
        else if (pick == 1)
        {
            // A serpent's tongue, forked, flicking out over the lower jaw.
            float ty = cy + ry * 0.5f;
            p.Fill(Role.Blood, Sd.Bez(0, ty - 0.12f, 0.04f, ty + 0.2f, 0, ty + ry * 0.62f, 0.07f, 0.045f), 0.45f, 0.03f);
            foreach (float s in new[] { -1f, 1f })
                p.Fill(Role.Blood, Sd.Taper(0, ty + ry * 0.6f, s * 0.13f, ty + ry * 0.9f, 0.045f, 0.015f), 0.45f, 0.02f);
        }
        PutMotif(v, m, 0, cy - 0.02f, pick == 1 ? 0.54f : 0.5f, 1.4f, 0.85f);
        Stage(v);

        if (pick == 2)
        {
            // Bone: an upper jaw and a lower, square teeth set in them, gaps where some are gone.
            var gap = v.C.Sub("fangs-gaps");
            p.Fill(Role.Bone, Sd.ERing(0, cy, rx + 0.12f, ry + 0.1f, 0.26f) - Sd.Box(0, cy, rx + 0.5f, ry * 0.42f), 0.6f, 0.1f);
            for (int row = 0; row < 2; row++)
                for (int i = -6; i <= 6; i++)
                {
                    if (gap.F() < 0.14f) continue;
                    float t = i / 6.6f, x = t * rx * 0.92f, rim = cy + (row == 0 ? -1 : 1) * ry * MathF.Sqrt(MathF.Max(0, 1 - t * t * 0.95f));
                    float hw = 0.055f, hl = MathF.Abs(i) is 3 ? 0.16f : 0.11f;
                    float y0 = row == 0 ? rim : rim - hl * 2;
                    p.Fill(Role.Bone, Sd.Box(x, y0 + hl, hw, hl, 0.025f), 0.82f, 0.03f);
                }
            return "in a skull's jaws";
        }

        // The gums round the mouth.
        p.Fill(Role.Blood, Sd.ERing(0, cy, rx, ry, 0.11f), 0.4f, 0.06f);
        void Tooth(float x, float rimY, bool upper, float hw, float len, float curl = 0)
        {
            float d = upper ? 1 : -1;
            var t = Sd.Poly(x - hw, rimY, x + hw, rimY, x + hw * 0.18f + curl, rimY + d * len, x - hw * 0.18f + curl, rimY + d * len).Grow(0.015f);
            p.Fill(Role.Bone, t, 0.84f, 0.035f);
        }
        float RimAt(float x, bool upper) => cy + (upper ? -1 : 1) * ry * MathF.Sqrt(MathF.Max(0, 1 - x * x / (rx * rx))) * 0.94f;

        if (pick == 1)
        {
            // Two long fangs, curved, a drop at each tip; the lower jaw's teeth small and many.
            for (int i = -5; i <= 5; i++)
            {
                float x = i / 5.6f * rx * 0.8f;
                Tooth(x, RimAt(x, false), false, 0.03f, 0.07f);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                float x0 = s * rx * 0.36f, y0 = RimAt(x0, true);
                p.Fill(Role.Bone, Sd.Bez(x0, y0, x0 + s * 0.04f, y0 + 0.36f, x0 - s * 0.12f, y0 + 0.6f, 0.13f, 0.02f), 0.86f, 0.035f);
                p.Fill(Role.Light, Sd.Ell(x0 - s * 0.13f, y0 + 0.68f, 0.025f, 0.04f), 0.8f);
            }
            return "in a serpent's jaws";
        }

        // A beast's: small incisors, long canines that interlock, then the cheek teeth.
        var jag = v.C.Sub("fangs-teeth");
        foreach (bool upper in new[] { true, false })
        {
            float cx = upper ? 0.5f : 0.64f;
            for (int i = -2; i <= 2; i++)
            {
                if (i == 0 && !upper) continue;
                float x = (i + (upper ? 0 : 0.5f * MathF.Sign(i))) * 0.13f;
                Tooth(x, RimAt(x, upper), upper, 0.05f, jag.R(0.09f, 0.13f));
            }
            foreach (float s in new[] { -1f, 1f })
            {
                float x = s * cx * rx;
                Tooth(x, RimAt(x, upper), upper, 0.09f, upper ? 0.44f : 0.34f, -s * 0.04f);
                for (int j = 1; j <= 3; j++)
                {
                    float xx = s * (cx * rx + j * 0.13f);
                    if (MathF.Abs(xx) > rx * 0.93f) break;
                    Tooth(xx, RimAt(xx, upper), upper, 0.06f, 0.15f - 0.025f * j);
                }
            }
        }
        return "in a beast's open jaws";
    }
}
