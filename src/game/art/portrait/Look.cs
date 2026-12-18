#nullable disable
using System.Numerics;
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.PortraitArt;

/// <summary>The three hues a portrait may use (the root CLAUDE.md's rule).</summary>
public enum Hue { Grey, Gold, Purple }

/// <summary>
/// What a portrait has to say once its shape is known: the tints, the light, the backdrop and the grit,
/// shared by the human and the beast generators.
/// </summary>
public static class Look
{
    public static (float y, float p) T(Hue h, float k) => h switch { Hue.Gold => (k, 0), Hue.Purple => (0, k), _ => (0, 0) };

    public static float Smooth(float a, float b, float x) { float t = Math.Clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
    public static float Lerp(float a, float b, float t) => a + (b - a) * t;

    /// <summary>A bell-shaped draw in -1..1 (the mean of two uniforms), for the proportions of a face.</summary>
    public static float Z(Rng r) => r.F() + r.F() - 1;

    /// <summary>Distance from a point to a polyline.</summary>
    public static float DistPoly(float x, float y, (float x, float y)[] pts)
    {
        float best = float.MaxValue;
        for (int i = 1; i < pts.Length; i++) best = MathF.Min(best, Seg(x, y, pts[i - 1].x, pts[i - 1].y, pts[i].x, pts[i].y));
        return best;
    }

    public static float Seg(float px, float py, float ax, float ay, float bx, float by)
    {
        float dx = bx - ax, dy = by - ay, len2 = dx * dx + dy * dy + 1e-9f;
        float t = Math.Clamp(((px - ax) * dx + (py - ay) * dy) / len2, 0, 1);
        float ex = ax + dx * t - px, ey = ay + dy * t - py;
        return MathF.Sqrt(ex * ex + ey * ey);
    }

    /// <summary>Points of a quadratic curve.</summary>
    public static (float x, float y)[] Quad((float x, float y) a, (float x, float y) c, (float x, float y) b, int n = 10)
    {
        var p = new (float, float)[n + 1];
        for (int i = 0; i <= n; i++) { float t = i / (float)n, s = 1 - t; p[i] = (s * s * a.x + 2 * s * t * c.x + t * t * b.x, s * s * a.y + 2 * s * t * c.y + t * t * b.y); }
        return p;
    }

    /// <summary>A lighting rig: a key, a rim from behind and what fills the shadows.</summary>
    public sealed class Rig
    {
        public Vector3 Key;
        public float FillK = 0.3f; public Vector3 Fill;
        public float KeyK = 1, Amb = 0.22f, Wrap = 0.25f, RimK = 0.6f, SpecK = 0.35f;
        public Hue KeyHue = Hue.Grey, RimHue = Hue.Purple;
        public float KeyTint = 0.0f, RimTint = 0.8f;
        public string Name;

        public static Rig Pick(Rng r, out string name)
        {
            int k = r.I(0, 100);
            var g = new Rig();
            float side = r.Chance(0.5f) ? 1 : -1;
            if (k < 38) { name = "rembrandt"; g.Key = Vector3.Normalize(new(side * 0.7f, -0.55f, 0.6f)); g.Amb = 0.16f; }
            else if (k < 54) { name = "split"; g.Key = Vector3.Normalize(new(side * 1.0f, -0.15f, 0.25f)); g.Amb = 0.1f; g.Wrap = 0.1f; }
            else if (k < 60) { name = "icon"; g.Key = Vector3.Normalize(new(side * 0.15f, -0.3f, 1f)); g.Amb = 0.3f; g.RimK = 0.35f; }
            else if (k < 68) { name = "under"; g.Key = Vector3.Normalize(new(side * 0.35f, 0.85f, 0.55f)); g.Amb = 0.12f; }
            else if (k < 79) { name = "butterfly"; g.Key = Vector3.Normalize(new(side * 0.1f, -0.85f, 0.6f)); g.Amb = 0.18f; }
            else if (k < 92) { name = "candle"; g.Key = Vector3.Normalize(new(side * 0.85f, 0.12f, 0.5f)); g.Amb = 0.07f; g.Wrap = 0.15f; }
            else { name = "eclipse"; g.Key = Vector3.Normalize(new(side * 0.75f, -0.4f, 0.15f)); g.Amb = 0.14f; g.RimK = 1.1f; g.KeyK = 0.75f; }
            g.Fill = Vector3.Normalize(new(-g.Key.X, 0.1f, 0.9f));
            g.FillK = name switch { "split" => 0.2f, "eclipse" => 0.15f, "icon" => 0.15f, "candle" => 0.1f, _ => 0.3f };
            g.Amb += 0.08f;
            g.KeyHue = name == "candle" || r.Chance(0.55f) ? Hue.Gold : Hue.Grey;
            g.KeyTint = name == "candle" ? r.R(0.4f, 0.6f) : g.KeyHue == Hue.Gold ? r.R(0.1f, 0.3f) : 0;
            g.RimHue = r.Chance(0.7f) ? Hue.Purple : Hue.Gold;
            g.Name = name;
            return g;
        }

        /// <summary>The light of an ethnographic plate (<see cref="Plate"/>): the same for every sitter, from high on
        /// the side the head turns to, grey, with a soft purple rim.</summary>
        public static Rig Plate()
        {
            var g = new Rig
            {
                Key = Vector3.Normalize(new(-0.7f, -0.5f, 0.6f)), Amb = 0.22f, FillK = 0.25f,
                KeyHue = Hue.Grey, KeyTint = 0, RimHue = Hue.Purple, RimTint = 0.5f, RimK = 0.5f, Name = "plate",
            };
            g.Fill = Vector3.Normalize(new(-g.Key.X, 0.1f, 0.9f));
            return g;
        }

        /// <summary>Light on a surface of normal n: diffuse, specular, rim.</summary>
        public (float diff, float spec, float rim) At(Vector3 n, float shine)
        {
            float d = Vector3.Dot(n, Key);
            float diff = MathF.Max(0, (d + Wrap) / (1 + Wrap)) * KeyK + MathF.Max(0, Vector3.Dot(n, Fill)) * FillK;
            var h = Vector3.Normalize(Key + new Vector3(0, 0, 1));
            float spec = MathF.Pow(MathF.Max(0, Vector3.Dot(n, h)), shine) * SpecK;
            float rim = MathF.Pow(Math.Clamp(1 - n.Z, 0, 1), 2.6f) * RimK;
            return (diff, spec, rim);
        }
    }

    /// <summary>
    /// How gloomy a portrait is, past every picture's own darkness: the mid tones sunk further, the corners
    /// gone into the dark, no light drawn at full strength, and the gold and the purple a little muted.
    /// A face is seen in a dim room, not under a lamp. The ceiling sits well under white because the game's
    /// glow and dither lift a face's whites on screen past what the art holds. Burn is the share of the
    /// picture let go to white before the rest is stretched: the 3 to 7% the area pictures allow is the whole
    /// lit side of a face, which then came out one flat value and lost its modelling.
    /// </summary>
    public static class Gloom
    {
        public const float Darkness = 1f, Vignette = 0.9f, Ceiling = 0.64f, Muted = 0.3f, Burn = 0.01f;
    }

    /// <summary>A face's three planes of light, the lit one at 1: the half-light and the shadow, deep enough
    /// that the side away from the light falls toward the dark around it.</summary>
    public static float HalfLight => Overrides.Try.HasFlag(Trial.Tenebrism) ? 0.5f : 0.64f;
    public static float Shadow => Overrides.Try.HasFlag(Trial.Tenebrism) ? 0.1f : 0.27f;

    public static Converter.Grit Grit(Rng r) => new()
    {
        GlitchBands = r.I(0, 3), Corrupt = 0.005f, Scan = 0.9f, Tear = 0.3f, Dropout = 0.012f, BgLevel = 0.32f, Sharpen = Overrides.Sharpen,
        Darkness = Overrides.Darkness ?? Gloom.Darkness, Vignette = Overrides.Vignette ?? Gloom.Vignette,
        Ceiling = Overrides.Ceiling ?? Gloom.Ceiling, Muted = Overrides.Muted ?? Gloom.Muted,
        Burn = Overrides.Burn ?? Gloom.Burn,
    };

    // ── Glyph ramps, dark to light. Every glyph is in DejaVu Sans Mono. ──
    public static readonly string[] Skin = { " ", ".", "·", ":", "-", "=", "+", "*", "%", "#", "@" };
    public static readonly string[] SkinSoft = { " ", ".", "·", ":", ";", "=", "o", "O", "0", "@" };
    public static readonly string[] Sclera = { " ", ".", ":", "o", "O", "0" };
    public static readonly string[] Iris = { " ", ".", "o", "ø", "0", "@", "●" };
    public static readonly string[] Pupil = { " ", " ", ".", "•" };
    public static readonly string[] Lip = { " ", ".", ":", "=", "≡", "▒", "▓" };
    public static readonly string[] Line = { "." };
    public static readonly string[] Script = { " ", " ", ".", "rnvcx", "aeosuzw", "bdhklft", "ABDEHKMR" };
    public static readonly string[] Dust = { " ", " ", " ", ".", "·", ":", "∴" };
    public static readonly string[] Rings = { " ", "·", ":", "∘", "○", "◎", "◉" };
    public static readonly string[] Rays = { " ", ".", "'", ":", "¦", "|", "‖" };
    public static readonly string[] Shade = { " ", " ", "░", "▒", "▓", "█" };
    public static readonly string[] Drape = { " ", ".", ":", "|", "‖", "║" };
    public static readonly string[] Fur = { " ", ".", ",", "'", "\"", "w", "W", "M" };
    public static readonly string[] Scale = { " ", ".", "∘", "o", "◦", "°", "O", "◎" };
    public static readonly string[] Plate = { " ", ".", ":", "▪", "■", "▓", "█" };
    public static readonly string[] Horn = { " ", ".", ":", "=", "≡", "▒", "▓", "█" };
}
