#nullable disable
using System.Numerics;
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.PortraitArt;

/// <summary>
/// An ethnographic plate: the one composition every people is shown in on the species screen, so that
/// screen reads as the pages of one atlas and the eye compares the faces, not the pictures. The sitter
/// is set square in a ruled window on an engraved ground, head and shoulders, turned three-quarters to the
/// same side under the same light and looking out. The plate's number is printed above the window and the
/// people's name below it, in the margin.
///
/// <para>What the seed draws for a picture of its own is put aside: the frame, the ground, the light,
/// the shot, the lean, where the sitter stands, and the strange touches (glowing eyes, an echo...).
/// Only the person stays: the face's cast and proportions, the build, the hair, the small
/// wrongnesses.</para>
/// </summary>
public sealed class Plate
{
    /// <summary>The plate's number, from 1, printed as a roman numeral.</summary>
    public int Number;
    /// <summary>What is printed under the window: the people's name.</summary>
    public string Caption;

    /// <summary>How far a plate's corners fall into the dark: less than a picture of its own, whose corners
    /// are its edge, since a plate's edge is its rules.</summary>
    public const float Vignette = 0.35f;

    /// <summary>The turn of every head on a plate (the drawn range is about -0.6 to 0.6).</summary>
    public const float Yaw = 0.3f;

    /// <summary>The window's margins, in 80ths of the picture's width: the sides, the head and the foot.</summary>
    const float Side = 4.5f, Head = 6.5f, Foot = 9.5f;

    /// <summary>Puts the sitter in the plate's pose and light, in place of the ones the seed drew.</summary>
    internal static void Pose(Genome g)
    {
        g.Shot = Shot.Bust; g.ShotK = 0.84f;
        g.ScaleK = 0; g.OffX = 0; g.OffY = 1.6f;
        g.Yaw = Yaw; g.Pitch = 0.02f; g.Roll = 0; g.Lean = 0;
        g.BodyTurn = MathF.Sign(Yaw) * 0.22f;
        g.GazeX = -MathF.Sin(Yaw) * 0.9f; g.GazeY = 0;
        g.Back = Backdrop.Kind.Engraved;
        g.Rig = Look.Rig.Plate();
        g.RigName = g.Rig.Name;
        g.Uncanny.Clear();
    }

    /// <summary>The window the sitter is seen through, in the canvas's cells: x0, y0 inclusive, x1, y1 exclusive.</summary>
    static (int x0, int y0, int x1, int y1) Window(Canvas c)
    {
        float k = c.W / 80f;
        return ((int)MathF.Round(Side * k), (int)MathF.Round(Head * k), c.W - (int)MathF.Round(Side * k), c.H - (int)MathF.Round(Foot * k));
    }

    /// <summary>
    /// Lays the plate over the canvas: the margin as a dark leaf, the window ruled round with a double
    /// rule and a thin one outside it, the number above and the caption below. Clears what was stamped
    /// in the margin.
    /// </summary>
    internal static void Draw(Canvas c, Plate plate)
    {
        int W = c.W, H = c.H;
        var (x0, y0, x1, y1) = Window(c);
        byte leaf = c.Mat("plate-leaf", new[] { " ", " ", " ", ".", "·" }, Edge.None, 14, bg: 0.6f);
        bool Margin(float x, float y) => x < x0 - 0.5f || x >= x1 + 0.5f || y < y0 - 0.5f || y >= y1 + 0.5f;
        c.Paint((float x, float y, ref Px p) =>
        {
            if (!Margin(x, y)) return;
            p.M = leaf; p.L = 0.05f + 0.05f * c.N.Fbm(x * 0.3f, y * 0.3f, 2); p.Y = 0.25f; p.P = 0;
        });
        for (int cy = 0; cy < H; cy++)
            for (int cx = 0; cx < W; cx++)
                if (Margin(cx + 0.5f, cy + 0.5f)) c.Stamps[cy * W + cx] = default;

        // The rules: a double one at the window's edge and a thin one two cells outside it.
        const float RuleL = 0.95f, RuleY = 0.6f;
        void Rule(int ax, int ay, int bx, int by, string g)   // g: horizontal, vertical, the four corners
        {
            for (int x = ax + 1; x < bx; x++) { c.Stamp(x, ay, g[0], RuleL, RuleY); c.Stamp(x, by, g[0], RuleL, RuleY); }
            for (int y = ay + 1; y < by; y++) { c.Stamp(ax, y, g[1], RuleL, RuleY); c.Stamp(bx, y, g[1], RuleL, RuleY); }
            c.Stamp(ax, ay, g[2], RuleL, RuleY); c.Stamp(bx, ay, g[3], RuleL, RuleY);
            c.Stamp(ax, by, g[4], RuleL, RuleY); c.Stamp(bx, by, g[5], RuleL, RuleY);
        }
        Rule(x0 - 1, y0 - 1, x1, y1, "═║╔╗╚╝");
        Rule(x0 - 3, y0 - 3, x1 + 2, y1 + 2, "─│┌┐└┘");

        // The number over the window, the name under it, both letter-spaced as a printed caption.
        string number = "PL. " + Roman(Math.Max(1, plate.Number));
        string caption = Spaced((plate.Caption ?? "").ToUpperInvariant());
        int ny = (y0 - 3) / 2, capY = y1 + 2 + (H - (y1 + 2)) / 2;
        c.StampText(W / 2 - number.Length / 2, ny, number, 1f, 0.7f);
        if (caption.Length > 0)
        {
            if (caption.Length > W - 4) caption = caption[..(W - 4)];
            c.StampText(W / 2 - caption.Length / 2, capY, caption, 1f, 0.8f);
        }
    }

    static string Spaced(string s) => string.Join(" ", s.ToCharArray());

    /// <summary>A number as a roman numeral, for a plate.</summary>
    public static string Roman(int n)
    {
        var parts = new (int v, string s)[] { (1000, "M"), (900, "CM"), (500, "D"), (400, "CD"), (100, "C"), (90, "XC"), (50, "L"), (40, "XL"), (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I") };
        var sb = new System.Text.StringBuilder();
        foreach (var (v, s) in parts) while (n >= v) { sb.Append(s); n -= v; }
        return sb.ToString();
    }
}
