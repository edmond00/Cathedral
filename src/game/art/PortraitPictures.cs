using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cathedral.Game.Narrative;
using Cathedral.Game.PortraitArt;

namespace Cathedral.Game.AreaArt;

/// <summary>
/// The face of a party member or of a person met: an 80x80 picture drawn in the terminal's half
/// cells, so it takes 40x40 of its own (<see cref="CellsW"/>, <see cref="CellsH"/>), whatever
/// <c>--area-art-coarse</c> says. Shown on the Semblance tab, in the creation's portrait screen, over
/// the species screen and at the head of a conversation.
///
/// <para><b>One seed, one face, at every age.</b> A person is drawn from their
/// <see cref="PartyMember.PortraitSeed"/> and from what they are now: their sex (the gender stat),
/// their years (the clock against their birth), and their people's look (<see cref="People"/>: skin,
/// eyes, hair and its shape, the eyes' shape). The same person met ten years later is the same face
/// grown older. A beast is drawn by its species (<see cref="KindOf"/>).</para>
///
/// <para>The kit is <c>src/game/art/portrait/</c> (<c>Cathedral.Game.PortraitArt</c>), compiled by the
/// game and by <c>tools/portrait_art</c>; this file lives outside it because it names game types.</para>
/// </summary>
public static class PortraitPictures
{
    /// <summary>The room a portrait takes, in the terminal's cells.</summary>
    public const int CellsW = 40;
    public const int CellsH = 40;

    /// <summary>Its size in its own cells: always the half cells, 80x80.</summary>
    public const int Width = CellsW * 2;
    public const int Height = CellsH * 2;

    // One drawing a face and age, made once and kept for the process: a second ask waits for the first,
    // two faces draw at once (the kit keeps no state outside its canvas; the audit draws in parallel).
    private static readonly ConcurrentDictionary<string, Lazy<Art?>> _cache = new();

    /// <summary>The portrait of <paramref name="member"/> as they are today, drawn now if it is not yet.</summary>
    public static Art? For(PartyMember member)
    {
        var (key, draw) = Recipe(member);
        return _cache.GetOrAdd(key, _ => new Lazy<Art?>(draw)).Value;
    }

    /// <summary>
    /// The portrait of <paramref name="member"/> if it is drawn, else null, having set it drawing on a
    /// thread of its own: for a screen that must not wait the 100 ms a face takes on the frame it opens.
    /// </summary>
    public static Art? Ready(PartyMember member)
    {
        var (key, draw) = Recipe(member);
        var lazy = _cache.GetOrAdd(key, _ => new Lazy<Art?>(draw));
        if (lazy.IsValueCreated) return lazy.Value;
        Task.Run(() => lazy.Value);
        return null;
    }

    /// <summary>Sets <paramref name="members"/>' portraits drawing on a thread of their own.</summary>
    public static void Warm(IEnumerable<PartyMember> members)
    {
        foreach (var m in members) Ready(m);
    }

    /// <summary>
    /// A face of <paramref name="people"/>, by seed, sex and age, drawn as an ethnographic plate
    /// (<see cref="Plate"/>): the species screen's sample. Every people is shown in the one composition,
    /// numbered by its place in the world's list and captioned with its name, so the screen reads as one
    /// atlas and only the faces differ.
    /// </summary>
    public static Art? Sample(People people, bool male, float age01, uint seed)
    {
        var (key, draw) = SampleRecipe(people, male, age01, seed);
        return _cache.GetOrAdd(key, _ => new Lazy<Art?>(draw)).Value;
    }

    /// <summary>A sample of <paramref name="people"/> if drawn, else null, having set it drawing.</summary>
    public static Art? SampleReady(People people, bool male, float age01, uint seed)
    {
        var (key, draw) = SampleRecipe(people, male, age01, seed);
        var lazy = _cache.GetOrAdd(key, _ => new Lazy<Art?>(draw));
        if (lazy.IsValueCreated) return lazy.Value;
        Task.Run(() => lazy.Value);
        return null;
    }

    private static (string Key, Func<Art?> Draw) SampleRecipe(People people, bool male, float age01, uint seed)
    {
        var a = ArgsOf(people, male, age01, seed);
        var plate = new Plate { Number = people.Index + 1, Caption = people.Name };
        return ($"plate|{plate.Number}|{plate.Caption}|" + KeyOf(a, seed), () => DrawHuman(a, seed, plate));
    }

    public static Art? Human(HumanArgs a, uint seed)
        => _cache.GetOrAdd(KeyOf(a, seed), _ => new Lazy<Art?>(() => DrawHuman(a, seed))).Value;

    public static Art? Beast(Kind kind, uint seed)
        => _cache.GetOrAdd($"beast|{kind}|{seed}", _ => new Lazy<Art?>(() => DrawBeast(kind, seed))).Value;

    private static (string Key, Func<Art?> Draw) Recipe(PartyMember m)
    {
        uint seed = m.PortraitSeed;
        if (m.Species is HumanSpecies)
        {
            var a = ArgsOf(m);
            return (KeyOf(a, seed), () => DrawHuman(a, seed));
        }
        var kind = KindOf(m.Species) ?? Kind.Wolf;
        return ($"beast|{kind}|{seed}", () => DrawBeast(kind, seed));
    }

    // A year of age is a new face; a day is not.
    private static string KeyOf(HumanArgs a, uint seed)
        => $"human|{seed}|{a.Sex}|{a.Skin}|{a.Eyes}|{a.Hair}|{a.HairShape}|{a.EyeShape}|{MathF.Round(a.AgeValue * 56)}";

    /// <summary>What a person's portrait is drawn from: sex, years, and their people's look.</summary>
    public static HumanArgs ArgsOf(PartyMember m)
    {
        bool male = Cathedral.Game.Npc.NpcLabelResolver.GenderIsMale(m);
        double years = m.GetAgeDays() / LifetimeStat.DaysPerYear;
        float age01 = Age01Of(years);
        if (m.People != null) return ArgsOf(m.People, male, age01, m.PortraitSeed);

        // A person of no people (made with no world published): a look of their own, from the seed.
        var r = new Random(unchecked((int)m.PortraitSeed ^ 0x51A7E));
        T Pick<T>() where T : struct, Enum { var all = Enum.GetValues<T>(); return all[r.Next(all.Length)]; }
        return new HumanArgs(male ? Sex.M : Sex.F, BandOf(age01), Pick<SkinColor>(), Pick<EyeColor>(), Pick<HairColor>(),
                             Pick<HairShape>(), Pick<EyeShape>()) { Age01 = age01 };
    }

    private static HumanArgs ArgsOf(People p, bool male, float age01, uint seed)
        => new(male ? Sex.M : Sex.F, BandOf(age01), p.Skin, p.Eyes, p.Hair, p.HairShape, p.EyeShape) { Age01 = age01 };

    /// <summary>The kit's age (0 a youth of about sixteen, 1 past seventy) for an age in years.</summary>
    public static float Age01Of(double years) => (float)Math.Clamp((years - 16) / 56, 0, 1);

    private static AgeBand BandOf(float age01) => age01 < 0.3f ? AgeBand.Young : age01 < 0.7f ? AgeBand.Adult : AgeBand.Old;

    private static Art? DrawHuman(HumanArgs a, uint seed, Plate? plate = null)
    {
        try { return Sitters.Draw(a, seed, Width, Height, out _, plate); }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[portrait-art] {a} seed {seed} failed: {ex.Message}");
            return null;
        }
    }

    private static Art? DrawBeast(Kind kind, uint seed)
    {
        try { return Beasts.Draw(kind, seed, Width, Height, out _); }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[portrait-art] {kind} seed {seed} failed: {ex.Message}");
            return null;
        }
    }

    /// <summary>The kit's beast or reptile for a species, by type; null for a person or a species with none.</summary>
    public static Kind? KindOf(Species species) => species switch
    {
        WolfSpecies => Kind.Wolf,
        FoxSpecies => Kind.Fox,
        CatSpecies => Kind.Cat,
        DogSpecies => Kind.Dog,
        BearSpecies => Kind.Bear,
        BoarSpecies => Kind.Boar,
        LionSpecies => Kind.Lion,
        TigerSpecies => Kind.Tiger,
        JaguarSpecies => Kind.Jaguar,
        PumaSpecies => Kind.Puma,
        SnowLeopardSpecies => Kind.SnowLeopard,
        HyenaSpecies => Kind.Hyena,
        WarthogSpecies => Kind.Warthog,
        CrocodileSpecies => Kind.Crocodile,
        GiantMonitorSpecies => Kind.GiantMonitor,
        HornedLizardSpecies => Kind.HornedLizard,
        CaveLizardSpecies => Kind.CaveLizard,
        CarnotaurusSpecies => Kind.Carnotaurus,
        StegosaurusSpecies => Kind.Stegosaurus,
        TriceratopsSpecies => Kind.Triceratops,
        AnkylosaurusSpecies => Kind.Ankylosaurus,
        _ => null,
    };

    /// <summary>Every species a party member can be but a person, with its kit kind (the audit's check).</summary>
    public static IEnumerable<(string Name, Kind? Kind)> SpeciesKinds()
        => SpeciesRegistry.All.Where(s => s is not HumanSpecies).Select(s => (s.DisplayName, KindOf(s)));
}
