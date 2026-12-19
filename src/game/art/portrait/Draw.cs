#nullable disable
// The kit's two doors: a person from their arguments and a seed, a beast from its kind and a seed. Each is modelled in
// a distance field, ray-marched at 640 pixels, read into parts and features, exposed, pushed through the film and cut
// into 80x80 characters in the game's palette. Either may hand over the frames of its making as it goes.
using Cathedral.Game.PortraitArt.Bestiary;

using Cathedral.Game.AreaArt;

namespace Cathedral.Game.PortraitArt;

static class Kit640
{
    /// <summary>The render's side in pixels: the cut reads 8 x 8 of them a character.</summary>
    public const int Px = Cut.Cells * Cut.C;

    /// <summary>A render takes every core but one: the game's own thread keeps one, and two faces drawn at once
    /// (a conversation's) share the rest through the thread pool.</summary>
    public static ParallelOptions Options() => new() { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1) };
}

public static class Sitters
{
    /// <summary>
    /// The portrait of a person (80x80): <paramref name="seed"/> is who they are (their face, build, pose and what they
    /// wear), <paramref name="a"/> what the game says of them. A <paramref name="plate"/> draws them as the species
    /// screen's ethnographic plate. <paramref name="onFrame"/>, when given, is handed the frames of the portrait's making
    /// on the drawing thread, the last some way before the portrait itself is returned.
    /// </summary>
    public static Art Draw(HumanArgs a, uint seed, Plate plate = null, Action<Art> onFrame = null)
    {
        Gen.Given = LookOf(a, plate);
        try
        {
            var b = Gen.Make(unchecked((int)seed));
            var po = Kit640.Options();
            var film = (ulong)(uint)b.Seed * 1_000_003UL + 23UL * 1009UL + 420UL;
            var rec = onFrame == null ? null : new Recorder(Kit640.Px, film, po, onFrame);
            rec?.Start();
            var r = Renderer.Run(b, Kit640.Px, po, new Timings(), rec);
            return Hollow.Make(b, r, Glyphs.Default, new Rng(film), po, Cut.Resize);
        }
        finally { Gen.Given = null; }
    }

    static Look LookOf(HumanArgs a, Plate plate)
    {
        static string Of<T>(T v, string[] set) where T : struct, Enum
        {
            var s = v.ToString().ToLowerInvariant();
            return Array.IndexOf(set, s) >= 0 ? s : throw new ArgumentException($"portrait: {typeof(T).Name}.{v} has no look");
        }
        return new Look
        {
            Sex = a.Sex == Sex.M ? "M" : "F",
            Age01 = a.AgeValue,
            Skin = Of(a.Skin, Look.Skins), Eyes = Of(a.Eyes, Look.EyeColors), Hair = Of(a.Hair, Look.HairColors),
            HairShape = Of(a.HairShape, Look.HairShapes), EyeShape = Of(a.EyeShape, Look.EyeShapes),
            Greying = a.Greying,
            Role = plate == null ? a.Role : null,
            Plate = plate?.Number ?? 0, People = plate?.Caption,
        };
    }
}

public static class Beasts
{
    /// <summary>The portrait of a beast or a reptile of <paramref name="kind"/> (80x80), the seed choosing the animal
    /// and how it is shown; <paramref name="onFrame"/> as for <see cref="Sitters.Draw"/>.</summary>
    public static Art Draw(Kind kind, uint seed, Action<Art> onFrame = null)
    {
        var b = BK.Make(kind, unchecked((int)seed));
        var po = Kit640.Options();
        var rec = onFrame == null ? null : new Recorder(Kit640.Px, (ulong)seed * 0x2545F4914F6CDD1DUL + 7, po, onFrame);
        rec?.Start();
        var r = BeastRender.Run(b, Kit640.Px, po, new Timings(), rec);
        return BeastHollow.Make(b, r, Glyphs.Default, po, new Timings());
    }
}
