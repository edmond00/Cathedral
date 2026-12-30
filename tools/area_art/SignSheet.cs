#nullable disable
using Cathedral.Game.AreaArt;

/// <summary>
/// The signs of the made-up faiths (<see cref="Sign"/>), a page of them: each picture 5x3 signs, seeded from
/// the picture's own, the upper row of the page whole as an altar bears them, the last as they are worn.
/// Drawn by <c>dotnet run -c Release -- out.json 160x80 '^SignSheet$'</c>, and only when asked for by name.
/// </summary>
public sealed class SignSheet : AreaArtGenerator
{
    public override string Name => "SignSheet";
    protected override bool Mirrorable => false;

    protected override string Draw(Canvas c, Tod tod)
    {
        byte ground = c.Mat("sheet", new[] { " ", " " }, Edge.None, 0);
        byte stone = c.Mat("sign", new[] { ".", ":", "∙", "▒", "▓", "█" }, Edge.Contour, 5, bg: 1.3f);
        c.Paint((float x, float y, ref Px p) => { p.M = ground; p.L = 0.06f; });
        float half = MathF.Min(c.W / 5f, c.H / 3f) * 0.42f;
        for (int j = 0; j < 3; j++)
            for (int i = 0; i < 5; i++)
            {
                uint seed = c.Seed * 100 + (uint)(j * 5 + i);
                (j == 2 ? Sign.Worn(seed) : Sign.Of(seed))
                    .Paint(c, stone, (i + 0.5f) * c.W / 5f, (j + 0.5f) * c.H / 3f, half, u => 0.62f - 0.25f * u, 0.5f);
            }
        return "signs";
    }
}
