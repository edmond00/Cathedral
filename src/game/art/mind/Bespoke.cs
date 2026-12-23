#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

/// <summary>
/// The minds under trial. Each is a field (the abstract, psychedelic ground that carries the mind's
/// temper) and a motif (the thing a player would name it by), both in local coordinates. Written by
/// hand from each mind's PersonaTone and MenuDescription.
/// </summary>
public static partial class Minds
{
    static float Fract(float x) => x - MathF.Floor(x);
    static float Smooth(float a, float b, float x) { float t = Math.Clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }

    public static readonly MindRecipe[] All =
    {
        // ── Nightwalking: the feet and ears that know a place without its light ──
        new MindRecipe
        {
            Id = "nightwalking", Frame = Frame.Tunnel, Name = "Nightwalking", Main = Hue.Grey, Accent = Hue.Purple, Fold = 4,
            Persona = "a sure-footed creature of unlit passages that hears the shape of a room",
            Sample = "Twelve steps from the yard door, then the cold. The floor rings here: flagstone, a passage. The draught is the open door, and it breathes on the left cheek. We go through it without a light.",
            Field = v =>
            {
                (float u, float v)[] src = { (-0.22f, 0.95f), (0.16f, 0.62f), (-0.12f, 0.32f), (0.09f, 0.06f), (-0.04f, -0.16f) };
                byte a = v.Mat("echo-a", MRamps.Rings, Edge.Contour, 2, bg: 0.6f), b = v.Mat("echo-b", MRamps.Dots, Edge.None, 1, bg: 0.4f);
                v.Bands((u, w) =>
                {
                    float s = 0;
                    foreach (var (su, sv) in src)
                    {
                        float d = V.Len(u - su, w - sv);
                        s += MathF.Cos(d * 22f) * MathF.Exp(-d * 1.6f);
                    }
                    return 0.5f + 0.22f * s;
                }, 5, a, b, Hue.Grey, Hue.Purple, 0.02f, 0.3f);
            },
            Motif = v =>
            {
                // The doorway at the end, darker than the dark, and its draught.
                byte door = v.Mat("door", new[] { " ", " ", "." }, Edge.Contour, 6, bg: 0.2f);
                v.Shape(door, (u, w) => MathF.Min(0.17f - MathF.Abs(u), MathF.Min(w + 1.15f, -0.72f - w)), (u, w, d) => 0.0f, Hue.Grey);
                byte draught = v.Mat("draught", MRamps.Smoke, Edge.None, 7, bg: 0.4f);
                for (int i = 0; i < 3; i++)
                {
                    float y = -1.05f + i * 0.13f;
                    v.Curve(draught, 0.035f, 0.01f, 0.55f, Hue.Purple, 0.7f, (0.19f, y), (0.55f, y - 0.12f), (0.95f, y + 0.05f));
                }
                // Three footprints coming up to it, left, right, left, smaller as they go: heel, ball, toes.
                byte sole = v.Mat("sole", MRamps.Shade, Edge.Contour, 8, bg: 0.9f);
                byte toe = v.Mat("toes", MRamps.Shade, Edge.Contour, 9, bg: 0.9f);
                (float s, float cv)[] prints = { (0.95f, 0.58f), (0.68f, -0.2f) };
                for (int i = 0; i < prints.Length; i++)
                {
                    var (s, cv) = prints[i];
                    float side = (i & 1) == 0 ? -1 : 1, cu = side * (i == 0 ? 0.36f : 0.3f);
                    float lit = 0.95f - 0.2f * i;
                    // The heel and the ball, apart, with the arch between them on the inner side.
                    v.Shape(sole, (u, w) => MathF.Max(V.Ell(u, w, cu, cv + s * 0.32f, s * 0.17f, s * 0.21f),
                                                      V.Ell(u, w, cu - side * s * 0.04f, cv - s * 0.12f, s * 0.24f, s * 0.25f)),
                        (u, w, d) => lit * (0.55f + 0.45f * MathF.Min(1, d * 2)), Hue.Purple, 0.4f);
                    // The toes, in an arc, the great toe on the inner side.
                    for (int k = 0; k < 5; k++)
                    {
                        float tu = cu - side * (-s * 0.2f + k * s * 0.1f), tv = cv - s * 0.5f + k * k * s * 0.012f, tr = s * (k == 0 ? 0.075f : 0.055f - k * 0.004f);
                        v.Shape(toe, (u, w) => V.Ell(u, w, tu, tv, tr, tr * 1.15f), (u, w, d) => lit, Hue.Purple, 0.4f);
                    }
                }
            },
        },

        // ── Algebraic Analysis: everything reduced to variables, patterns, transformations ──
        new MindRecipe
        {
            Id = "algebraic_analysis", Frame = Frame.Notebook, Look = 1, Name = "Algebraic Analysis", Main = Hue.Grey, Accent = Hue.Gold, Fold = 4,
            Persona = "a cold, abstract thinker who reduces everything to variables, patterns, and mathematical transformations",
            // The facing page of a book with a picture on each: the measure the variables are taken with.
            Facing = v => Sigils.Motif(v, Sym.Dividers),
            Sample = "Let the guard be g and the door d. The guard turns every forty breaths; the door is twelve paces off. Twelve paces take nine breaths. The inequality holds. Strip the fear out of it and it is a small problem.",
            Field = v =>
            {
                byte grid = v.Mat("grid", MRamps.Lattice, Edge.None, 1, bg: 0.5f);
                byte deep = v.Mat("grid-deep", MRamps.Dots, Edge.None, 0, bg: 0.4f);
                v.Bands((u, w) =>
                {
                    float r = V.Len(u, w);
                    float k = 1f / (0.35f + 0.65f * r);          // a lens: the lattice swells at the middle
                    float qu = u * k * 2.2f, qv = w * k * 2.2f;
                    float du = MathF.Abs(Fract(qu + 0.5f) - 0.5f), dv = MathF.Abs(Fract(qv + 0.5f) - 0.5f);
                    float diag = MathF.Abs(Fract((qu + qv) * 0.5f + 0.5f) - 0.5f);
                    float line = MathF.Max(1 - Smooth(0, 0.07f, MathF.Min(du, dv)), 0.5f * (1 - Smooth(0, 0.04f, diag)));
                    return 0.15f + 0.8f * line;
                }, 2, deep, grid, Hue.Grey, Hue.Gold, 0.02f, 0.62f, tint: 0.35f, focus: (u, w) => 0.4f + 0.6f * MathF.Exp(-V.Len(u, w) * 0.6f));
            },
            Motif = v =>
            {
                byte line = v.Mat("figure", MRamps.Glow, Edge.Contour, 9, bg: 1.1f);
                // A circle, the triangle in it, the circle in the triangle: one thing three ways.
                int n = 64;
                var circle = Enumerable.Range(0, n + 1).Select(i => (MathF.Cos(i * 2 * MathF.PI / n) * 0.9f, MathF.Sin(i * 2 * MathF.PI / n) * 0.9f)).ToArray();
                v.Stroke(line, 0.09f, 0.9f, Hue.Gold, 0.75f, circle);
                var tri = Enumerable.Range(0, 4).Select(i => { float a = -MathF.PI / 2 + 0.26f + i * 2 * MathF.PI / 3; return (MathF.Cos(a) * 0.9f, MathF.Sin(a) * 0.9f); }).ToArray();
                v.Stroke(line, 0.09f, 0.95f, Hue.Gold, 0.85f, tri);
                var inner = Enumerable.Range(0, n + 1).Select(i => (MathF.Cos(i * 2 * MathF.PI / n) * 0.45f, MathF.Sin(i * 2 * MathF.PI / n) * 0.45f)).ToArray();
                v.Stroke(line, 0.07f, 0.85f, Hue.Grey, 0.4f, inner);
                v.Glow(0, 0, 0.28f, 0.5f, Hue.Gold);
                v.Mark(0, 0, '·', 1f, Hue.Gold);
                foreach (var (p, ch) in tri.Take(3).Zip(new[] { 'x', 'y', 'z' }))
                    v.Mark(p.Item1 * 1.15f, p.Item2 * 1.15f, ch, 1f, Hue.Gold);
                (float, float, char)[] signs = { (-1.25f, -0.75f, '∑'), (1.3f, -0.7f, '∂'), (-1.35f, 0.65f, '√'), (1.25f, 0.75f, '∞'), (0f, 1.12f, '='), (0f, -1.15f, '≡') };
                foreach (var (su, sv, ch) in signs) v.Mark(su, sv, ch, 0.85f, Hue.Grey);
            },
        },

        // ── Astronomy: the embers, their returns, the eggmoons that name the worlds ──
        new MindRecipe
        {
            Id = "astronomy", Frame = Frame.Folio, Name = "Astronomy", Main = Hue.Gold, Accent = Hue.Purple, Fold = 0,
            Persona = "a star-watcher who tells the hour from the heavens",
            // The facing page of a book with a picture on each: the hour told from the heavens, kept.
            Facing = v => Sigils.Motif(v, Sym.Hourglass),
            Sample = "The third ember has cleared the roof-ridge, so it is past the middle of the night. Low in the east the green-veined eggmoon is rising: that is the world called Ashvale, and it rises late this month.",
            Field = v =>
            {
                byte orbit = v.Mat("orbit", MRamps.Dots, Edge.Contour, 2, bg: 0.6f), sky = v.Mat("sky", MRamps.Stars, Edge.None, 1, bg: 0.5f);
                v.Bands((u, w) =>
                {
                    float a = -0.26f, cu = u * MathF.Cos(a) - w * MathF.Sin(a), cv = u * MathF.Sin(a) + w * MathF.Cos(a);
                    float rr = MathF.Sqrt(cu * cu + (cv / 0.42f) * (cv / 0.42f));
                    float ring = MathF.Abs(Fract(rr * 1.6f) - 0.5f);
                    float dust = v.N.Fbm(u * 6, w * 6, 2);
                    return Math.Clamp(0.08f + 0.9f * (1 - Smooth(0, 0.06f, ring)) * (rr > 0.3f ? 1 : 0) + (dust > 0.72f ? 0.35f : 0), 0, 1);
                }, 2, sky, orbit, Hue.Purple, Hue.Gold, 0.03f, 0.55f);
            },
            Motif = v =>
            {
                v.Glow(0, 0, 0.6f, 0.75f, Hue.Gold);
                byte ember = v.Mat("ember", MRamps.Glow, Edge.Contour, 8, bg: 1.4f);
                v.Shape(ember, (u, w) => V.Ell(u, w, 0, 0, 0.2f, 0.2f), (u, w, d) => 0.7f + 0.3f * d, Hue.Gold, 0.9f);
                // The eggmoons on their orbits, lit from the ember: a crescent of light on each.
                byte moon = v.Mat("eggmoon", MRamps.Shade, Edge.Contour, 9, bg: 0.9f);
                (float u, float v, float r, Hue h)[] moons = { (0.8f, -0.32f, 0.27f, Hue.Purple), (-0.98f, 0.26f, 0.2f, Hue.Grey), (0.42f, 0.5f, 0.13f, Hue.Purple), (-0.5f, -0.55f, 0.1f, Hue.Gold) };
                foreach (var (mu, mv, mr, mh) in moons)
                {
                    float lu = -mu, lv = -mv, ll = V.Len(lu, lv); lu /= ll; lv /= ll;
                    v.Shape(moon, (u, w) => V.Ell(u, w, mu, mv, mr, mr * 1.22f), (u, w, d) =>
                    {
                        float nu = (u - mu) / mr, nv = (w - mv) / (mr * 1.22f);
                        float nz = MathF.Sqrt(MathF.Max(0, 1 - nu * nu - nv * nv));
                        float lit = MathF.Max(0, nu * lu + nv * lv + 0.15f * nz);
                        return 0.04f + 0.95f * lit;
                    }, mh, 0.7f);
                }
                // A constellation, joined as a star-watcher would join it.
                byte thread = v.Mat("constellation", MRamps.Thread, Edge.Linear, 7, bg: 0.3f);
                (float, float)[] stars = { (-1.35f, -0.85f), (-1.05f, -0.98f), (-0.8f, -0.78f), (-0.95f, -0.55f), (-0.62f, -0.95f) };
                v.Stroke(thread, 0.02f, 0.6f, Hue.Gold, 0.6f, stars);
                foreach (var (su, sv) in stars) v.Mark(su, sv, '*', 1f, Hue.Gold);
            },
        },

        // ── Augury: reads birds and reads people ──
        new MindRecipe
        {
            Id = "augury", Frame = Frame.Lancet, Name = "Augury", Main = Hue.Gold, Accent = Hue.Purple, Fold = 0,
            Persona = "an augur who reads birds and reads people",
            Sample = "Three crows went over from the left, low, and none of them called. A bad sign for a bargain. The innkeeper has the same look: he talks to the window and not to us.",
            Field = v =>
            {
                byte a = v.Mat("spiral-a", MRamps.Rings, Edge.Contour, 2, bg: 0.6f), b = v.Mat("spiral-b", MRamps.Dots, Edge.None, 1, bg: 0.4f);
                v.Bands((u, w) =>
                {
                    float r = V.Len(u, w) + 1e-3f, t = MathF.Atan2(w, u) / (2 * MathF.PI);
                    return Fract(t * 3 + MathF.Log(r) * 1.4f);
                }, 4, a, b, Hue.Gold, Hue.Purple, 0.03f, 0.35f, focus: (u, w) => 0.35f + 0.65f * Smooth(0.25f, 0.8f, V.Len(u, w)));
            },
            Motif = v =>
            {
                // The eye that reads: an almond, the iris in rings, the pupil, a glint.
                byte white = v.Mat("eye-white", MRamps.Shade, Edge.Contour, 6, bg: 0.8f);
                v.Shape(white, (u, w) => MathF.Abs(u) < 0.95f ? 0.4f * (1 - (u / 0.95f) * (u / 0.95f)) - MathF.Abs(w) : -1, (u, w, d) => 0.3f + 0.4f * MathF.Min(1, d * 5), Hue.Grey);
                byte iris = v.Mat("iris", MRamps.Rings, Edge.Contour, 7, bg: 1f);
                v.Shape(iris, (u, w) => V.Ell(u, w, 0, 0, 0.3f, 0.3f), (u, w, d) =>
                {
                    float a = MathF.Atan2(w, u);
                    return 0.35f + 0.5f * (0.5f + 0.5f * MathF.Sin(a * 18)) * (1 - d * 0.6f);
                }, Hue.Gold, 0.9f);
                byte pupil = v.Mat("pupil", new[] { " " }, Edge.Contour, 8, bg: 0.1f);
                v.Shape(pupil, (u, w) => V.Ell(u, w, 0, 0, 0.12f, 0.13f), (u, w, d) => 0, Hue.Grey);
                v.Mark(0.06f, -0.06f, '•', 1f, Hue.Grey, 0f);
                // Birds wheeling round it, larger as they come out of the spiral.
                byte bird = v.Mat("bird", MRamps.Feather, Edge.Contour, 9, bg: 0.9f);
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 0.74f + 0.3f, r = 0.62f + i * 0.085f;
                    float bu = MathF.Cos(a) * r * 1.3f, bv = MathF.Sin(a) * r * 0.98f, s = 0.07f + i * 0.016f;
                    v.Curve(bird, s * 0.8f, s * 0.25f, 0.9f, Hue.Grey, 0f, (bu, bv), (bu - s * 1.2f, bv - s * 1.4f), (bu - s * 2.4f, bv - s * 0.5f));
                    v.Curve(bird, s * 0.8f, s * 0.25f, 0.9f, Hue.Grey, 0f, (bu, bv), (bu + s * 1.2f, bv - s * 1.4f), (bu + s * 2.4f, bv - s * 0.5f));
                }
            },
        },

        // ── Blood Lust: more dangerous with every blow ──
        new MindRecipe
        {
            Id = "blood_lust", Frame = Frame.Shards, Name = "Blood Lust", Main = Hue.Purple, Accent = Hue.Grey, Fold = 8,
            Persona = "a fighter intoxicated by bloodshed who grows more dangerous with every blow struck",
            Sample = "He bleeds from the ear and it only makes the next blow come quicker. Again. The arm is not tired, the arm has never been less tired. Again, before he gets his feet.",
            Field = v =>
            {
                byte a = v.Mat("pulse-a", MRamps.Flesh, Edge.Contour, 2, bg: 0.8f), b = v.Mat("pulse-b", MRamps.Dots, Edge.None, 1, bg: 0.5f);
                v.Bands((u, w) =>
                {
                    float r = V.Len(u, w), t = MathF.Atan2(w, u);
                    float pulse = 0.5f + 0.5f * MathF.Cos(r * 13f - 2.5f * v.N.Fbm(u * 2, w * 2, 2));
                    float spike = MathF.Pow(MathF.Abs(MathF.Sin(t * 7 + 2.4f * v.N.Fbm(r * 3, t, 2))), 10) * Smooth(0.5f, 0.9f, r);
                    return Math.Clamp(pulse * MathF.Exp(-r * 0.5f) * 0.8f + spike, 0, 1);
                }, 5, a, b, Hue.Purple, Hue.Purple, 0.03f, 0.4f);
            },
            Motif = v =>
            {
                // A heart, dark in the middle and burning at its rim, and what it spills.
                byte heart = v.Mat("heart", MRamps.Flesh, Edge.Contour, 8, bg: 1.1f);
                v.Shape(heart, (u, w) =>
                {
                    // Two lobes and a point: the notch between the lobes is what makes it a heart.
                    float lobe = MathF.Max(V.Ell(u, w, -0.3f, -0.18f, 0.36f, 0.36f), V.Ell(u, w, 0.3f, -0.18f, 0.36f, 0.36f));
                    float tri = w > -0.12f && w < 0.78f ? (0.64f * (0.78f - w) / 0.9f) - MathF.Abs(u) : -1;
                    return MathF.Max(lobe, tri);
                }, (u, w, d) => 0.25f + 0.5f * MathF.Sqrt(MathF.Min(1, d * 3)) * (1 - 0.35f * (u + w + 0.2f)), Hue.Purple, 0.95f);
                v.Glow(-0.32f, -0.28f, 0.2f, 0.6f, Hue.Purple);
                byte vein = v.Mat("vein", MRamps.Flesh, Edge.Contour, 7, bg: 0.9f);
                (float, float, float, float)[] veins = { (-0.3f, -0.4f, -0.75f, -1.0f), (0.25f, -0.45f, 0.6f, -1.1f), (0.05f, -0.48f, 0.05f, -1.2f) };
                foreach (var (au, av, bu, bv) in veins)
                    v.Curve(vein, 0.09f, 0.03f, 0.55f, Hue.Purple, 0.9f, (au, av), ((au + bu) / 2 + 0.15f, (av + bv) / 2), (bu, bv));
                var r = v.C.Sub("drops");
                for (int i = 0; i < 14; i++)
                {
                    float a = r.R(0, 2 * MathF.PI), d = r.R(0.85f, 1.35f), s = r.R(0.025f, 0.06f);
                    float du = MathF.Cos(a) * d * 1.2f, dv = MathF.Sin(a) * d;
                    v.Shape(vein, (u, w) => V.Ell(u, w, du, dv, s, s * 1.6f), (u, w, dd) => 0.6f, Hue.Purple, 0.95f);
                }
            },
        },

        // ── Gluttony: the smell of pies and stews from a long way off ──
        new MindRecipe
        {
            Id = "gluttony", Frame = Frame.Pyre, Name = "Gluttony", Main = Hue.Gold, Accent = Hue.Grey, Fold = 6,
            Persona = "a soul that catches the smell of pies and stews from a long way off",
            Sample = "Mutton, and onions gone soft in the fat, and something with cloves. Down the lane, the door with the bench outside it. Whatever we came for can wait until there is a bowl in front of us.",
            Field = v =>
            {
                byte a = v.Mat("broth-a", MRamps.Broth, Edge.Contour, 2, bg: 0.8f), b = v.Mat("broth-b", MRamps.Dots, Edge.None, 1, bg: 0.6f);
                v.Bands((u, w) =>
                {
                    float r = V.Len(u, w);
                    return 0.5f + 0.5f * MathF.Sin(5 * u + 3.5f * v.N.Fbm(u * 1.4f + 3, w * 1.4f, 3) + 5 * r);
                }, 5, a, b, Hue.Gold, Hue.Gold, 0.05f, 0.55f, focus: (u, w) => 0.5f + 0.5f * MathF.Exp(-V.Len(u, w)));
            },
            Motif = v =>
            {
                byte bowl = v.Mat("bowl", MRamps.Solid, Edge.Contour, 8, bg: 0.9f);
                v.Shape(bowl, (u, w) => w > 0.32f ? V.Ell(u, w, 0, 0.32f, 0.68f, 0.5f) : -1, (u, w, d) => 0.18f + 0.45f * (1 - MathF.Abs(u) / 0.7f) * (1 - (w - 0.32f)), Hue.Grey, 0.3f);
                byte broth = v.Mat("broth", MRamps.Glow, Edge.Contour, 9, bg: 1.3f);
                v.Shape(broth, (u, w) => V.Ell(u, w, 0, 0.32f, 0.64f, 0.12f), (u, w, d) => 0.55f + 0.4f * d, Hue.Gold, 0.95f);
                v.Glow(0, 0.3f, 0.7f, 0.35f, Hue.Gold, 1.6f);
                // Steam, rising and curling: what the nose follows.
                byte steam = v.Mat("steam", MRamps.Smoke, Edge.None, 7, bg: 0.6f);
                for (int i = 0; i < 3; i++)
                {
                    float x = -0.3f + i * 0.3f, s = i == 1 ? 1 : -1;
                    v.Curve(steam, 0.16f, 0.08f, 0.85f, Hue.Gold, 0.5f, (x, 0.22f), (x + s * 0.3f, -0.15f), (x - s * 0.05f, -0.45f));
                    v.Curve(steam, 0.08f, 0.03f, 0.7f, Hue.Gold, 0.5f, (x - s * 0.05f, -0.45f), (x - s * 0.35f, -0.75f), (x + s * 0.15f, -1.05f));
                }
            },
        },

        // ── Mycology: decomposition, symbiosis, connections everywhere ──
        new MindRecipe
        {
            Id = "mycology", Frame = Frame.Vision, Name = "Mycology", Main = Hue.Purple, Accent = Hue.Grey, Fold = 6,
            Persona = "a quiet fungal expert who sees decomposition, symbiosis, and mycological connections everywhere",
            Sample = "The stump is not dead, it is being eaten slowly and politely. Those pale caps at its foot are the visible tenth of something that runs under the whole bank, as far as the alders.",
            Field = v =>
            {
                byte net = v.Mat("mycelium", MRamps.Mycel, Edge.None, 1, bg: 0.5f), deep = v.Mat("loam", MRamps.Dots, Edge.None, 0, bg: 0.4f);
                v.Bands((u, w) =>
                {
                    var (d1, d2, _) = v.N.Voronoi(u * 3.2f + 7, w * 3.2f + 3);
                    float edge = 1 - Smooth(0, 0.09f, d2 - d1);
                    float hair = v.N.Ridged(u * 9, w * 9, 2);
                    return Math.Clamp(0.1f + 0.75f * edge + 0.25f * hair * hair, 0, 1);
                }, 2, deep, net, Hue.Grey, Hue.Purple, 0.02f, 0.5f);
            },
            Motif = v =>
            {
                byte cap = v.Mat("cap", MRamps.Solid, Edge.Contour, 8, bg: 0.9f), gill = v.Mat("gills", new[] { " ", ".", "|", "¦", "‖" }, Edge.Contour, 9, bg: 0.9f);
                byte stem = v.Mat("stem", MRamps.Bone, Edge.Contour, 7, bg: 0.8f);
                (float u, float v, float s)[] shrooms = { (-0.75f, 0.42f, 0.55f), (0.8f, 0.5f, 0.45f), (0.05f, 0.05f, 1f) };
                foreach (var (mu, mv, s) in shrooms)
                {
                    float cw = 0.62f * s, ch = 0.42f * s, sw = 0.11f * s;
                    v.Shape(stem, (u, w) => w > mv && w < mv + 0.85f * s ? sw * (1 + 0.6f * (w - mv) / s) - MathF.Abs(u - mu) : -1,
                        (u, w, d) => 0.3f + 0.4f * MathF.Min(1, d / sw), Hue.Grey, 0.2f);
                    v.Shape(gill, (u, w) => w > mv - 0.02f && w < mv + 0.09f * s ? V.Ell(u, w, mu, mv, cw * 0.96f, 0.12f * s) : -1,
                        (u, w, d) => 0.25f + 0.6f * (0.5f + 0.5f * MathF.Sin((u - mu) / cw * 22)), Hue.Purple, 0.9f);
                    v.Shape(cap, (u, w) => w < mv ? V.Ell(u, w, mu, mv, cw, ch) : -1,
                        (u, w, d) => 0.15f + 0.6f * MathF.Sqrt(d) * (0.6f + 0.4f * (mu - u + cw) / (2 * cw)), Hue.Purple, 0.6f);
                    v.Glow(mu, mv + 0.04f, cw * 0.9f, 0.25f, Hue.Purple, 2.5f);
                }
                var r = v.C.Sub("spores");
                for (int i = 0; i < 26; i++)
                    v.Mark(r.R(-1.3f, 1.3f), r.R(-1.1f, -0.2f), r.Pick('·', '∘', '°', '.'), r.R(0.5f, 0.9f), Hue.Purple, 0.7f);
            },
        },

        // ── Lockpicking: a mechanism read by touch alone ──
        new MindRecipe
        {
            Id = "lockpicking", Frame = Frame.Emblem, Name = "Lockpicking", Main = Hue.Gold, Accent = Hue.Grey, Fold = 12,
            Persona = "a quiet pair of hands that learnt their craft on dormitory doors with a stolen hairpin",
            Sample = "Five pins. The third is stiff, so it binds first; lift it until it gives, and hold the tension. Fourth. The second sets with a sound like a fingernail on a tooth. Now the last, and gently.",
            Field = v =>
            {
                byte a = v.Mat("tumbler-a", MRamps.Solid, Edge.Contour, 2, bg: 0.7f), b = v.Mat("tumbler-b", MRamps.Dots, Edge.None, 1, bg: 0.4f);
                v.Bands((u, w) =>
                {
                    float r = V.Len(u, w), t = MathF.Atan2(w, u);
                    int ring = (int)(r * 4.5f);
                    float teeth = 0.5f + 0.5f * MathF.Sign(MathF.Sin(t * (8 + ring * 4) + ring * 1.7f));
                    float inRing = Fract(r * 4.5f);
                    float groove = inRing < 0.18f ? 0 : 1;
                    return Math.Clamp(0.08f + 0.7f * groove * (0.35f + 0.65f * teeth) * (r > 0.45f ? 1 : 0.2f), 0, 1);
                }, 3, b, a, Hue.Grey, Hue.Gold, 0.03f, 0.48f, focus: (u, w) => 0.4f + 0.6f * MathF.Exp(-V.Len(u, w) * 0.5f));
            },
            Motif = v =>
            {
                byte plate = v.Mat("plate", MRamps.Shade, Edge.Contour, 6, bg: 0.7f);
                v.Shape(plate, (u, w) => V.Ell(u, w, 0, 0.05f, 0.5f, 0.68f), (u, w, d) => 0.2f + 0.35f * MathF.Sqrt(d) * (1 - 0.4f * (u + w)), Hue.Gold, 0.55f);
                byte hole = v.Mat("keyhole", new[] { " " }, Edge.Contour, 9, bg: 0.1f);
                v.Shape(hole, (u, w) => MathF.Max(V.Ell(u, w, 0, -0.12f, 0.17f, 0.17f), w > -0.1f && w < 0.45f ? (0.07f + 0.12f * (w + 0.1f) / 0.55f) - MathF.Abs(u) : -1), (u, w, d) => 0, Hue.Grey);
                v.Glow(0, -0.05f, 0.35f, 0.2f, Hue.Gold);
                // The pick, entering from below and to the right, its tip at work in the dark.
                byte pick = v.Mat("pick", MRamps.Glow, Edge.Contour, 10, bg: 1.0f);
                v.Stroke(pick, 0.09f, 1f, Hue.Grey, 0.1f, (1.45f, 1.0f), (0.35f, 0.32f), (0.02f, 0.12f), (-0.02f, 0.02f));
                v.Stroke(pick, 0.14f, 0.8f, Hue.Gold, 0.6f, (1.45f, 1.0f), (0.95f, 0.69f));
                // The pins above, each at its own height: what the fingers feel.
                byte pin = v.Mat("pins", MRamps.Solid, Edge.Contour, 8, bg: 0.6f);
                float[] heights = { 0.18f, 0.3f, 0.12f, 0.26f, 0.2f };
                for (int i = 0; i < 5; i++)
                {
                    float pu = -0.36f + i * 0.18f, top = -0.98f + heights[i];
                    v.Shape(pin, (u, w) => w > top && w < -0.7f ? 0.055f - MathF.Abs(u - pu) : -1, (u, w, d) => i == 2 ? 0.95f : 0.55f, i == 2 ? Hue.Gold : Hue.Grey, 0.8f);
                }
            },
        },

        // ── Reverence: what has been set apart ──
        new MindRecipe
        {
            Id = "reverence", Frame = Frame.Lancet, Name = "Reverence", Main = Hue.Gold, Accent = Hue.Grey, Fold = 0,
            Persona = "an instinctive respect for consecrated ground that operates whether or not anyone is watching",
            Sample = "Someone has swept this threshold, and recently. The stone is worn into a dip where a great many people have stood still. Lower the voice. Whatever is kept here is not ours to take.",
            Field = v =>
            {
                byte a = v.Mat("rays-a", MRamps.Rays, Edge.None, 2, bg: 0.7f), b = v.Mat("rays-b", MRamps.Dots, Edge.None, 1, bg: 0.4f);
                v.Bands((u, w) =>
                {
                    float du = u, dw = w + 0.1f, r = V.Len(du, dw), t = MathF.Atan2(dw, du);
                    float ray = MathF.Pow(0.5f + 0.5f * MathF.Cos(t * 18), 3);
                    return Math.Clamp(ray * MathF.Exp(-r * 0.45f) * 0.9f + 0.1f * MathF.Cos(r * 9), 0, 1);
                }, 4, b, a, Hue.Grey, Hue.Gold, 0.03f, 0.5f);
            },
            Motif = v =>
            {
                // A pointed arch: the threshold, and the light kept behind it.
                static float Arch(float u, float w, float a, float spring, float foot)
                {
                    if (w > foot) return -1;
                    if (w >= spring) return a - MathF.Abs(u);
                    float r = 2 * a, l = r - V.Len(u - a, w - spring), rr = r - V.Len(u + a, w - spring);
                    return MathF.Min(l, rr) * 0.5f;
                }
                byte light = v.Mat("sanctum", MRamps.Glow, Edge.None, 7, bg: 1.4f);
                v.Shape(light, (u, w) => Arch(u, w, 0.36f, -0.2f, 0.92f), (u, w, d) => 0.35f + 0.55f * MathF.Exp(-V.Len(u, w - 0.35f) * 1.6f), Hue.Gold, 0.85f);
                byte stone = v.Mat("arch", MRamps.Solid, Edge.Contour, 8, bg: 0.8f);
                // In a window the window is the arch: a recipe may know its frame.
                if (v.F != Frame.Lancet)
                v.Shape(stone, (u, w) => Arch(u, w, 0.52f, -0.2f, 0.95f) > 0 && Arch(u, w, 0.36f, -0.2f, 0.92f) <= 0 ? 1 : -1,
                    (u, w, d) => 0.3f + 0.25f * v.N.Value(u * 14, w * 14) - 0.15f * MathF.Max(0, u), Hue.Grey, 0.3f);
                // A flame on the sill, small and steady.
                byte flame = v.Mat("flame", Ramps.Flame, Edge.Contour, 9, bg: 1.3f);
                v.Shape(flame, (u, w) => w < 0.78f ? V.Ell(u, w, 0, 0.66f, 0.05f, 0.14f) : -1, (u, w, d) => 0.7f + 0.3f * d, Hue.Gold, 1f);
                v.Glow(0, 0.62f, 0.4f, 0.5f, Hue.Gold);
                byte sill = v.Mat("sill", MRamps.Solid, Edge.Contour, 8, bg: 0.7f);
                v.Shape(sill, (u, w) => w > 0.9f && w < 1.02f ? 0.75f - MathF.Abs(u) : -1, (u, w, d) => 0.35f, Hue.Grey, 0.3f);
            },
        },

        // ── Birdsong: a wood's singing overheard, and its silence ──
        new MindRecipe
        {
            Id = "birdsong", Frame = Frame.Vision, Name = "Birdsong", Main = Hue.Grey, Accent = Hue.Gold, Fold = 0,
            Persona = "an ear that treats a wood's singing as a conversation it is overhearing",
            Sample = "The wren is shouting its ground from the holly, the same phrase over and over. The thrushes have stopped. Everything on the far side of the stream has stopped. Something has gone in there.",
            Field = v =>
            {
                byte a = v.Mat("song-a", MRamps.Waves, Edge.None, 2, bg: 0.6f), b = v.Mat("song-b", MRamps.Dots, Edge.None, 1, bg: 0.4f);
                v.Bands((u, w) =>
                {
                    float sp = 0.2f, k = MathF.Round(w / sp), y0 = k * sp;
                    // Each staff line sings in bursts; past the right of the picture the wood falls silent.
                    float env = MathF.Max(0, MathF.Sin(u * 2.1f + k * 1.7f)) * (1 - Smooth(0.6f, 1.1f, u));
                    float wave = env * 0.08f * MathF.Sin(u * 26 + k * 2.3f + 3 * v.N.Fbm(u * 2, k, 2));
                    float d = MathF.Abs(w - y0 - wave);
                    return 0.08f + 0.9f * (1 - Smooth(0.012f, 0.05f + env * 0.03f, d)) * (0.45f + 0.55f * env);
                }, 2, b, a, Hue.Grey, Hue.Gold, 0.03f, 0.75f);
            },
            Motif = v =>
            {
                // Birds perched on the lines of song; the last one silent, its head turned back.
                byte body = v.Mat("songbird", new[] { " ", ".", ":", "o", "▒", "▓", "█" }, Edge.Contour, 8, bg: 0.9f);
                byte wing = v.Mat("wing", new[] { " ", ".", ":", "=", "≡" }, Edge.Contour, 9, bg: 0.6f);
                (float u, float v, float s, bool sings)[] birds = { (-1.05f, -0.4f, 0.3f, true), (-0.38f, 0.2f, 0.36f, true), (0.25f, -0.6f, 0.28f, true), (0.95f, 0.4f, 0.34f, false) };
                foreach (var (bu, bv, s, sings) in birds)
                {
                    float dir = sings ? 1 : -1, by = bv - s * 0.62f;
                    float hu = bu + dir * s * 0.55f, hv = by - s * 0.4f;
                    v.Shape(body, (u, w) =>
                    {
                        float bodyE = V.Ell(u, w, bu, by, s * 0.62f, s * 0.38f);
                        float head = V.Ell(u, w, hu, hv, s * 0.26f, s * 0.26f);
                        float tail = s * 0.13f - V.Seg(u, w, bu - dir * s * 0.4f, by + s * 0.05f, bu - dir * s * 1.2f, by + s * 0.5f);
                        float beak = s * 0.06f - V.Seg(u, w, hu + dir * s * 0.2f, hv, hu + dir * s * 0.5f, hv + s * 0.04f);
                        float legs = MathF.Max(s * 0.035f - V.Seg(u, w, bu - s * 0.1f, by + s * 0.3f, bu - s * 0.12f, bv), s * 0.035f - V.Seg(u, w, bu + s * 0.1f, by + s * 0.3f, bu + s * 0.12f, bv));
                        return MathF.Max(MathF.Max(bodyE, head), MathF.Max(tail, MathF.Max(beak, legs)));
                    }, (u, w, d) => (sings ? 0.55f : 0.25f) + 0.35f * MathF.Min(1, d * 4) - 0.25f * MathF.Max(0, (w - by) / s), sings ? Hue.Gold : Hue.Grey, 0.6f);
                    // The wing, folded along the back: a darker blade on the body.
                    v.Curve(wing, s * 0.16f, s * 0.04f, sings ? 0.3f : 0.12f, Hue.Grey, 0.2f, (hu - dir * s * 0.3f, by - s * 0.15f), (bu, by - s * 0.05f), (bu - dir * s * 0.75f, by + s * 0.2f));
                    v.Mark(hu + dir * s * 0.06f, hv - s * 0.06f, '•', sings ? 0.1f : 0.6f, Hue.Grey, 0f);
                    if (sings)
                    {
                        var r = v.C.Sub("notes" + bu);
                        for (int i = 0; i < 3; i++)
                            v.Mark(hu + s * (0.9f + i * 0.55f), hv - s * (0.6f + 0.5f * i), r.Pick('♪', '♫'), 1f, Hue.Gold, 0.9f);
                    }
                }
                byte hush = v.Mat("hush", new[] { " " }, Edge.None, 6, bg: 0f);
                v.Shape(hush, (u, w) => u > 1.15f ? 1 : -1, (u, w, d) => 0, Hue.Grey);
            },
        },

        // ── Charnel Sense: knows too much about death, by the nose ──
        new MindRecipe
        {
            Id = "charnel_sense", Frame = Frame.Vision, Name = "Charnel Sense", Main = Hue.Purple, Accent = Hue.Grey, Fold = 6,
            Persona = "a nose that knows too much about death and cannot stop knowing it",
            Sample = "Under the lavender, under the lye: three days, perhaps four, and not an animal. It was cleaned up in a hurry by somebody who does not usually clean. The smell is in the floorboards now.",
            Field = v =>
            {
                byte a = v.Mat("smoke-a", MRamps.Smoke, Edge.Contour, 2, bg: 0.7f), b = v.Mat("smoke-b", MRamps.Dots, Edge.None, 1, bg: 0.4f);
                v.Bands((u, w) =>
                {
                    float rise = v.N.Fbm(u * 1.1f, w * 0.7f + 4, 3);
                    return 0.5f + 0.5f * MathF.Sin(u * 5.5f + 4.2f * rise + w * 1.2f);
                }, 5, b, a, Hue.Purple, Hue.Purple, 0.03f, 0.5f, focus: (u, w) => 0.45f + 0.55f * Smooth(1.4f, -0.2f, w));
            },
            Motif = v =>
            {
                // A skull going up in smoke, the nose's hollow the darkest thing in it.
                byte bone = v.Mat("skull", MRamps.Bone, Edge.Contour, 8, bg: 0.9f);
                float Crumb(float u, float w) => w < -0.25f ? (v.N.Fbm(u * 4, w * 4, 3) - 0.35f) * 2 + (w + 0.25f) * 1.2f : 1;
                v.Shape(bone, (u, w) =>
                {
                    float s = MathF.Max(V.Ell(u, w, 0, -0.12f, 0.56f, 0.52f), V.Ell(u, w, 0, 0.38f, 0.34f, 0.24f));
                    return s > 0 && Crumb(u, w) > 0 ? s : -1;
                }, (u, w, d) => 0.25f + 0.5f * MathF.Sqrt(d) * (1 - 0.3f * u), Hue.Grey, 0.35f);
                byte hollow = v.Mat("hollows", new[] { " ", " ", "." }, Edge.Contour, 9, bg: 0.1f);
                v.Shape(hollow, (u, w) => MathF.Max(V.Ell(u, w, -0.21f, 0.02f, 0.15f, 0.13f), V.Ell(u, w, 0.21f, 0.02f, 0.15f, 0.13f)), (u, w, d) => 0.02f, Hue.Purple, 0.9f);
                v.Shape(hollow, (u, w) => w > 0.12f && w < 0.32f ? 0.09f * (w - 0.12f) / 0.2f + 0.01f - MathF.Abs(u) : -1, (u, w, d) => 0, Hue.Purple);
                for (int i = -3; i <= 3; i++) v.Mark(i * 0.075f, 0.47f, '▌', 0.75f, Hue.Grey, 0.2f);
                // What the nose reads: tendrils leaving the hollow.
                byte reek = v.Mat("reek", MRamps.Smoke, Edge.None, 10, bg: 0.6f);
                v.Curve(reek, 0.07f, 0.02f, 0.6f, Hue.Purple, 0.9f, (0, 0.14f), (-0.5f, -0.4f), (-0.2f, -1.0f));
                v.Curve(reek, 0.06f, 0.02f, 0.55f, Hue.Purple, 0.9f, (0.02f, 0.14f), (0.6f, -0.3f), (0.4f, -1.05f));
            },
        },

        // ── Awe: the stillness in front of enormous things ──
        new MindRecipe
        {
            Id = "awe", Frame = Frame.Lancet, Name = "Awe", Main = Hue.Gold, Accent = Hue.Grey, Fold = 0,
            Persona = "a stillness in front of enormous things that other people mistake for dawdling",
            Sample = "The peak takes up half the sky and does not care that we are here. The trouble at the inn this morning is very small from this side of the valley. Stand a while. It will still be small after.",
            Field = v =>
            {
                byte a = v.Mat("burst-a", MRamps.Glow, Edge.None, 2, bg: 1.1f), b = v.Mat("burst-b", MRamps.Rays, Edge.None, 1, bg: 0.7f);
                v.Bands((u, w) =>
                {
                    float du = u, dw = w + 0.45f, r = V.Len(du, dw), t = MathF.Atan2(dw, du);
                    float ray = MathF.Pow(0.5f + 0.5f * MathF.Cos(t * 26 + 0.8f * MathF.Sin(r * 3)), 2);
                    return Math.Clamp(MathF.Exp(-r * 0.7f) * (0.45f + 0.55f * ray), 0, 1);
                }, 5, b, a, Hue.Gold, Hue.Gold, 0.05f, 0.75f);
            },
            Motif = v =>
            {
                // The sun behind the peak, too big to look at.
                byte sun = v.Mat("sun", MRamps.Glow, Edge.Contour, 7, bg: 1.5f);
                v.Shape(sun, (u, w) => V.Ell(u, w, 0.08f, -0.55f, 0.42f, 0.42f), (u, w, d) => 0.7f + 0.3f * d, Hue.Gold, 0.9f);
                v.Glow(0.08f, -0.55f, 1.0f, 0.5f, Hue.Gold);
                // The peak: half the sky, ridged, lit on one face, snow at its head.
                byte rock = v.Mat("peak", MRamps.Solid, Edge.Contour, 8, bg: 0.8f);
                float Ridge(float u) => -0.75f + MathF.Abs(u - 0.08f) * 1.15f + 0.1f * (v.N.Ridged(u * 2.5f + 4, 3, 3) - 0.5f);
                v.Shape(rock, (u, w) => MathF.Min(w - Ridge(u), 0.82f - w), (u, w, d) =>
                {
                    float face = u < 0.08f ? 0.34f - 0.12f * (0.08f - u) : 0.08f;
                    float gully = 0.14f * v.N.Ridged(u * 6 + w * 2, w * 5, 3);
                    float snow = w < -0.38f + 0.08f * MathF.Sin(u * 9) ? 0.5f : 0;
                    return face + gully + snow;
                }, Hue.Grey, 0.2f);
                // The plain at its foot, lit, and on it somebody very small.
                byte plain = v.Mat("plain", new[] { " ", ".", "-", "=", "≡" }, Edge.Contour, 9, bg: 0.9f);
                v.Shape(plain, (u, w) => w - 0.82f, (u, w, d) => 0.55f - 0.25f * MathF.Min(1, (w - 0.82f) * 3), Hue.Gold, 0.6f);
                // Somebody very small on the plain, lit against the dark of the mountain's foot.
                byte figure = v.Mat("figure", new[] { " ", ".", ":", "|", "I", "█" }, Edge.Contour, 10, bg: 1.2f);
                v.Shape(figure, (u, w) => MathF.Max(V.Ell(u, w, -0.3f, 0.6f, 0.04f, 0.04f),
                        MathF.Max(0.035f - V.Seg(u, w, -0.3f, 0.65f, -0.3f, 0.75f), MathF.Max(0.02f - V.Seg(u, w, -0.3f, 0.74f, -0.33f, 0.84f), 0.02f - V.Seg(u, w, -0.3f, 0.74f, -0.27f, 0.84f)))),
                    (u, w, d) => 1f, Hue.Grey);
                v.Glow(-0.3f, 0.72f, 0.12f, 0.35f, Hue.Gold);
            },
        },

        // ── Busking: a street performer who knows when to pass the hat ──
        new MindRecipe
        {
            Id = "busking", Frame = Frame.Aura, Name = "Busking", Main = Hue.Gold, Accent = Hue.Purple, Fold = 8,
            Persona = "a street performer who knows when to pass the hat",
            Sample = "A good corner: the well draws the water-carriers, and they have to wait their turn. Three balls first, to stop them, then the song with the chorus they all know. The hat goes round before the last verse, never after.",
            Field = v =>
            {
                // The ring of onlookers turning round the act: a spiral, gold and purple by turns.
                byte a = v.Mat("ring-a", MRamps.Rings, Edge.Contour, 2, bg: 0.7f), b = v.Mat("ring-b", MRamps.Dots, Edge.None, 1, bg: 0.5f);
                v.Bands((u, w) =>
                {
                    float r = V.Len(u, w * 1.25f), t = MathF.Atan2(w, u);
                    return 0.5f + 0.5f * MathF.Sin(t * 3 + r * 7 + 0.6f * MathF.Sin(r * 4));
                }, 6, a, b, Hue.Gold, Hue.Purple, 0.04f, 0.5f, focus: (u, w) => 0.35f + 0.65f * MathF.Exp(-V.Len(u, w) * 0.8f));
            },
            Motif = v =>
            {
                // The hat, upturned on the cobbles, a few coins in it and one on its way.
                byte felt = v.Mat("hat", MRamps.Solid, Edge.Contour, 8, bg: 0.9f);
                v.Shape(felt, (u, w) => w > 0.55f ? MathF.Min(0.33f - MathF.Abs(u) + (w - 0.55f) * 0.15f, 0.95f - w) : -1,
                    (u, w, d) => 0.2f + 0.3f * (1 - (w - 0.55f) / 0.4f) * (0.6f + 0.4f * (0.3f - u) / 0.6f), Hue.Purple, 0.6f);
                v.Shape(felt, (u, w) => V.Ell(u, w, 0, 0.56f, 0.72f, 0.12f), (u, w, d) => 0.3f + 0.25f * d, Hue.Purple, 0.5f);
                byte coin = v.Mat("coin", MRamps.Glow, Edge.Contour, 9, bg: 1.3f);
                (float u, float w)[] coins = { (-0.14f, 0.53f), (0.08f, 0.51f), (0.2f, 0.55f), (0.33f, 0.15f) };
                foreach (var (cu, cw) in coins)
                    v.Shape(coin, (u, w) => V.Ell(u, w, cu, cw, 0.08f, 0.05f), (u, w, d) => 0.75f + 0.25f * d, Hue.Gold, 0.9f);
                v.Glow(0.05f, 0.52f, 0.45f, 0.25f, Hue.Gold, 2.5f);
                // Three balls in the air, and the arc they keep.
                for (int i = 0; i <= 40; i++)
                {
                    float t = MathF.PI * (0.05f + 0.9f * i / 40f);
                    v.Mark(-MathF.Cos(t) * 0.62f, -0.25f - MathF.Sin(t) * 0.62f, i % 3 == 0 ? '·' : '.', 0.55f, Hue.Gold, 0.5f);
                }
                byte ball = v.Mat("ball", MRamps.Solid, Edge.Contour, 10, bg: 1.1f);
                (float u, float w, Hue hh)[] balls = { (-0.6f, -0.42f, Hue.Gold), (0.02f, -0.88f, Hue.Purple), (0.6f, -0.42f, Hue.Grey) };
                foreach (var (bu, bw, hh) in balls)
                    v.Shape(ball, (u, w) => V.Ell(u, w, bu, bw, 0.17f, 0.17f),
                        (u, w, d) => 0.3f + 0.65f * MathF.Max(0, 1 - V.Len(u - bu + 0.06f, w - bw + 0.07f) / 0.2f), hh, 0.85f);
            },
        },

        // ── Empathy: what passes between two people who say nothing ──
        new MindRecipe
        {
            Id = "empathy", Frame = Frame.Inkblot, Name = "Empathy", Main = Hue.Purple, Accent = Hue.Gold, Fold = 6,
            Persona = "a reader of hearts who feels what others will not say",
            Sample = "The smile stays on his mouth and leaves his eyes. Whatever he lost, he lost it this week, and he has told nobody yet. Ask about the boy, and then say nothing for a while.",
            Field = v =>
            {
                // Two sets of ripples, one from each of them, crossing in the space between.
                byte a = v.Mat("ripple-a", MRamps.Waves, Edge.Contour, 2, bg: 0.7f), b = v.Mat("ripple-b", MRamps.Dots, Edge.None, 1, bg: 0.5f);
                v.Bands((u, w) =>
                {
                    float r1 = V.Len(u + 0.75f, w * 1.1f), r2 = V.Len(u - 0.75f, w * 1.1f);
                    return 0.5f + 0.25f * MathF.Sin(r1 * 9 - 0.6f * v.N.Fbm(u * 2, w * 2, 2)) + 0.25f * MathF.Sin(r2 * 9);
                }, 5, a, b, Hue.Purple, Hue.Gold, 0.04f, 0.5f, focus: (u, w) => 0.35f + 0.65f * MathF.Exp(-MathF.Abs(u) * 1.2f - MathF.Abs(w) * 0.6f));
            },
            Motif = v =>
            {
                // Two faces in profile, close and facing, dark, the light caught on the line of each:
                // the space between them is what this mind looks at.
                (float v, float u)[] line =
                {
                    (-0.98f, -0.5f), (-0.75f, -0.32f), (-0.5f, -0.27f), (-0.32f, -0.22f), (-0.22f, -0.27f), (-0.05f, -0.06f),
                    (0.05f, -0.2f), (0.12f, -0.16f), (0.18f, -0.21f), (0.25f, -0.15f), (0.34f, -0.24f), (0.45f, -0.18f),
                    (0.56f, -0.32f), (0.64f, -0.38f), (1.05f, -0.34f),
                };
                float Profile(float w)
                {
                    if (w <= line[0].v) return line[0].u;
                    for (int i = 1; i < line.Length; i++)
                        if (w <= line[i].v) { float t = (w - line[i - 1].v) / (line[i].v - line[i - 1].v); return line[i - 1].u + (line[i].u - line[i - 1].u) * t; }
                    return line[^1].u;
                }
                float Face(float u, float w)
                {
                    float uu = -MathF.Abs(u);
                    if (w < -0.98f || w > 1.05f) return -1;
                    bool head = V.Ell(uu, w, -0.74f, -0.32f, 0.58f, 0.68f) > 0 || (w > 0.05f && uu > -0.98f);
                    return head ? Profile(w) - uu : -1;
                }
                byte skin = v.Mat("profile", MRamps.Solid, Edge.Contour, 8, bg: 0.9f);
                v.Shape(skin, Face, (u, w, d) => 0.1f + 0.16f * MathF.Max(0, 1 - d / 0.4f), Hue.Purple, 0.45f);
                byte rim = v.Mat("profile-rim", new[] { " ", ".", ":", "|", "¦" }, Edge.None, 9, bg: 1.1f);
                v.Shape(rim, (u, w) => { float d = Face(u, w); return d > 0 && d < 0.07f ? 1 : -1; }, (u, w, d) => 1f, Hue.Gold, 0.9f);
                // What passes between them.
                v.Glow(0, 0.05f, 0.26f, 0.3f, Hue.Gold, 0.45f);
                (float w, char ch)[] between = { (-0.42f, '·'), (-0.2f, '~'), (0.02f, '≈'), (0.24f, '~'), (0.46f, '·') };
                foreach (var (bw, ch) in between) v.Mark(0, bw, ch, 0.85f, Hue.Gold, 0.9f);
            },
        },

        // ── Dread: the wrongness felt before its cause ──
        new MindRecipe
        {
            Id = "dread", Frame = Frame.Shadow, Name = "Dread", Main = Hue.Purple, Accent = Hue.Grey, Fold = 0,
            Persona = "a physical certainty that something is wrong, arriving well before any reason for it",
            Sample = "The room is too quiet for a room with a fire in it. Nothing has moved, and that is the trouble. The back of the neck knows it before the eyes do. Leave by the way we came.",
            Field = v =>
            {
                // A pressure closing in: rings tightening on a point off to one side, crawling.
                byte a = v.Mat("press-a", MRamps.Smoke, Edge.Contour, 2, bg: 0.6f), b = v.Mat("press-b", MRamps.Dots, Edge.None, 1, bg: 0.4f);
                v.Bands((u, w) =>
                {
                    float r = V.Len((u - 0.55f) * 0.8f, w + 0.35f);
                    return 0.5f + 0.5f * MathF.Sin(MathF.Sqrt(r) * 16 + 3.5f * v.N.Fbm(u * 1.4f, w * 1.4f, 3));
                }, 5, a, b, Hue.Purple, Hue.Grey, 0.02f, 0.34f, focus: (u, w) => 0.3f + 0.7f * MathF.Exp(-V.Len(u - 0.55f, w + 0.35f) * 0.9f));
            },
            Motif = v =>
            {
                // Somebody seen from behind, shoulders up, too still, and what is in the dark round them.
                byte body = v.Mat("hunched", MRamps.Solid, Edge.Contour, 8, bg: 0.9f);
                float Body(float u, float w)
                {
                    float head = MathF.Max(V.Ell(u, w, 0.02f, -0.6f, 0.16f, 0.18f), V.Ell(u, w, 0.02f, -0.38f, 0.08f, 0.1f));
                    // Shoulders raised round the neck, then the cloak falling wide to the ground.
                    float half = w < -0.31f ? -1 : w < -0.16f ? 0.13f + (w + 0.31f) / 0.15f * 0.21f : 0.34f + 0.11f * (w + 0.16f);
                    float cloak = w < 0.88f ? half - MathF.Abs(u + 0.03f * w) : -1;
                    return MathF.Max(head, cloak);
                }
                v.Shape(body, Body, (u, w, d) =>
                {
                    // Pale, lit from the right, the cloak's folds running down it.
                    float fold = 0.5f + 0.5f * MathF.Sin(u * 22 + 2 * v.N.Fbm(u * 3, w * 1.5f, 2));
                    return 0.3f + 0.14f * fold * Math.Clamp((w + 0.2f) * 2, 0, 1) + 0.5f * MathF.Max(0, 1 - d / 0.06f) * (u > 0 ? 1 : 0.3f) + 0.15f * MathF.Max(0, u);
                }, Hue.Purple, 0.3f);
                // The prickle at the neck and shoulders.
                byte prickle = v.Mat("prickle", new[] { " ", ".", "'", "|" }, Edge.Linear, 9, bg: 0.9f);
                for (int i = 0; i < 9; i++)
                {
                    float a = -2.95f + i * 0.34f, r0 = 0.24f, r1 = 0.35f + 0.06f * (i % 2);
                    float ox = 0.02f, oy = -0.58f;
                    v.Stroke(prickle, 0.035f, 0.95f, Hue.Purple, 0.85f, (ox + MathF.Cos(a) * r0, oy + MathF.Sin(a) * r0), (ox + MathF.Cos(a) * r1, oy + MathF.Sin(a) * r1));
                }
                // Eyes in the dark, or nothing at all.
                (float u, float w)[] eyes = { (-0.78f, -0.62f), (0.82f, -0.12f), (-0.62f, 0.42f), (0.7f, 0.62f) };
                foreach (var (eu, ew) in eyes)
                {
                    v.Mark(eu - 0.07f, ew, '•', 0.95f, Hue.Purple, 0.95f);
                    v.Mark(eu + 0.07f, ew, '•', 0.95f, Hue.Purple, 0.95f);
                }
            },
        },

        // ── Fealty: everything measured against an oath ──
        new MindRecipe
        {
            Id = "fealty", Frame = Frame.Plinth, Name = "Fealty", Main = Hue.Gold, Accent = Hue.Purple, Fold = 8, Column = ColumnOrder.Ionic,
            Persona = "a sworn man who measures everything against his oath",
            Sample = "The steward wants the gate opened, and the steward is not the lord. What was sworn was sworn to the house, before witnesses, on the iron. The gate stays shut until he comes.",
            Field = v =>
            {
                // A house's colours: bendy stripes, gold and the other, bent a little as cloth is.
                byte a = v.Mat("bend-a", MRamps.Lattice, Edge.Contour, 2, bg: 0.6f), b = v.Mat("bend-b", MRamps.Dots, Edge.None, 1, bg: 0.4f);
                v.Bands((u, w) =>
                {
                    float t = (u * 0.8f + w) * 1.6f + 0.25f * MathF.Sin(u * 3.1f + w * 1.3f);
                    return t - MathF.Floor(t);
                }, 2, a, b, Hue.Gold, Hue.Purple, 0.03f, 0.42f, focus: (u, w) => 0.35f + 0.65f * MathF.Exp(-V.Len(u, w) * 0.7f));
            },
            Motif = v =>
            {
                // A sword set point down, sworn on: the blade, the guard, the grip, the pommel, and a
                // ring of light round where the hands would close.
                byte steel = v.Mat("blade", MRamps.Solid, Edge.Contour, 8, bg: 0.9f);
                v.Shape(steel, (u, w) =>
                {
                    if (w < -0.34f || w > 1.0f) return -1;
                    float half = 0.085f * (1 - MathF.Max(0, (w - 0.62f) / 0.38f));
                    return half - MathF.Abs(u);
                }, (u, w, d) => MathF.Abs(u) < 0.018f ? 0.35f : (u < 0 ? 0.85f : 0.55f), Hue.Grey, 0.2f);
                byte hilt = v.Mat("hilt", MRamps.Solid, Edge.Contour, 9, bg: 0.9f);
                v.Shape(hilt, (u, w) => MathF.Max(0.05f - MathF.Abs(w + 0.38f) - 0.02f * MathF.Max(0, MathF.Abs(u) - 0.42f) * 6 + (MathF.Abs(u) > 0.52f ? -1 : 0),
                        MathF.Max(0.045f - MathF.Abs(u) + (w < -0.82f || w > -0.4f ? -1 : 0), V.Ell(u, w, 0, -0.88f, 0.085f, 0.085f))),
                    (u, w, d) => 0.75f, Hue.Gold, 0.8f);
                byte oath = v.Mat("oath", new[] { " ", ".", "·", "∘", "○" }, Edge.None, 10, bg: 1.1f);
                v.Shape(oath, (u, w) => 0.028f - MathF.Abs(V.Len(u, (w + 0.38f) * 1.05f) - 0.34f), (u, w, d) => 0.95f, Hue.Gold, 0.95f);
                v.Glow(0, -0.38f, 0.45f, 0.25f, Hue.Gold);
            },
        },
    };
}
