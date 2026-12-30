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
    /// on the drawing thread, the last some way before the portrait itself is returned; while <paramref name="filming"/>
    /// says no, no frame is made (a face drawn ahead of being looked at, filmed from the moment it is).
    /// </summary>
    public static Art Draw(HumanArgs a, uint seed, Plate plate = null, Action<Art> onFrame = null, Func<bool> filming = null)
        => Draw(a, seed, plate, onFrame, filming, new Timings());

    /// <summary>The same, with what each stage cost added to <paramref name="tm"/> (the tool's profile).</summary>
    internal static Art Draw(HumanArgs a, uint seed, Plate plate, Action<Art> onFrame, Func<bool> filming, Timings tm)
    {
        Gen.Given = LookOf(a, plate);
        try
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var b = Gen.Make(unchecked((int)seed));
            tm.Add("bust", sw.Elapsed.TotalMilliseconds);
            var po = Kit640.Options();
            var film = (ulong)(uint)b.Seed * 1_000_003UL + 23UL * 1009UL + 420UL;
            var rec = onFrame == null ? null : new Recorder(Kit640.Px, film, po, onFrame) { Filming = filming };
            rec?.Start();
            var r = Renderer.Run(b, Kit640.Px, po, tm, rec);
            var art = Hollow.Make(b, r, Glyphs.Default, new Rng(film), po, Cut.Resize, tm);
            rec?.Finish();
            return art;
        }
        finally { Gen.Given = null; }
    }

    /// <summary>Whether the seed's sitter holds or wears <paramref name="what"/> (a <see cref="Gesture"/>'s or a <see cref="Trinket"/>'s name), known without drawing them: how the tool finds one to look at.</summary>
    internal static bool Holds(HumanArgs a, uint seed, string what)
    {
        Gen.Given = LookOf(a, null);
        try
        {
            var b = Gen.Make(unchecked((int)seed));
            return b.Pose.ToString().Equals(what, StringComparison.OrdinalIgnoreCase) || b.Jewel.ToString().Equals(what, StringComparison.OrdinalIgnoreCase);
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
            Garb = plate != null ? Headgear.Bare : a.Garb, Bare = plate != null,      // a plate is bare-headed
        };
    }
}

public static class Beasts
{
    /// <summary>The portrait of a beast or a reptile of <paramref name="kind"/> (80x80), the seed choosing the animal
    /// and how it is shown; <paramref name="onFrame"/> as for <see cref="Sitters.Draw"/>.</summary>
    public static Art Draw(Kind kind, uint seed, Action<Art> onFrame = null, Func<bool> filming = null)
        => Draw(kind, seed, onFrame, filming, new Timings());

    internal static Art Draw(Kind kind, uint seed, Action<Art> onFrame, Func<bool> filming, Timings tm)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var b = BK.Make(kind, unchecked((int)seed));
        tm.Add("bust", sw.Elapsed.TotalMilliseconds);
        var po = Kit640.Options();
        var rec = onFrame == null ? null : new Recorder(Kit640.Px, (ulong)seed * 0x2545F4914F6CDD1DUL + 7, po, onFrame) { Filming = filming };
        rec?.Start();
        var r = BeastRender.Run(b, Kit640.Px, po, tm, rec);
        var art = BeastHollow.Make(b, r, Glyphs.Default, po, tm);
        rec?.Finish();
        return art;
    }
}
