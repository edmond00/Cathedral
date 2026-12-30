#nullable disable
namespace Cathedral.Game.AreaArt;

/// <summary>The country a location stands in: what its pictures' far relief is made of.</summary>
public enum Terrain { Unknown, Plain, Forest, Mountain, Peak, Coast, Desert, HotSteppe, Jungle, Canyon, SeaIce, Glacier, Snowfield, ColdSteppe, Cave }

/// <summary>
/// The great thing a location is built round, as it stands on the skyline of its outdoor pictures:
/// the keep and curtain of a castle, the church and its tower, the pyramid, the roofs and spires of
/// a town. <see cref="None"/> for the wild.
/// </summary>
public enum Landmark
{
    None,
    /// <summary>A lord's seat: a curtain with round towers and a tall square keep.</summary>
    Castle,
    /// <summary>A garrison: square towers close together on a long, heavy curtain.</summary>
    Fortress,
    /// <summary>A star fort by the sea: low angled bastions, a flag, no tall towers.</summary>
    StarFort,
    /// <summary>Long ranges of building under domes and slim towers.</summary>
    Palace,
    /// <summary>A great church: a long nave, two west towers, a crossing spire.</summary>
    Temple,
    /// <summary>A church with one bell tower and long low ranges round a cloister.</summary>
    Monastery,
    Pyramid,
    /// <summary>A school of the empire: a cluster of halls under a dome and a clock tower.</summary>
    School,
    /// <summary>A walled town: roofs behind a wall, a spire or two, a keep.</summary>
    Town,
    /// <summary>A few houses and a church tower among trees.</summary>
    Village,
    /// <summary>A farmhouse, a barn and ricks.</summary>
    Farm,
    /// <summary>Broken walls and a tower stump.</summary>
    Ruin,
    /// <summary>A headframe and spoil heaps.</summary>
    Mine,
    /// <summary>Standing stones on a rise.</summary>
    Sanctuary,
    /// <summary>Barrows and grave markers.</summary>
    BurialField,
    /// <summary>A hull on its side in the shallows, ribs showing.</summary>
    Wreck,
}

/// <summary>
/// What stands in the area itself, read off its points of interest by type: the one or two things a
/// generator can draw because they are really there. A set of flags so that a generator asks
/// <c>s.Has(Feature.Well)</c> and nothing has to be named.
/// </summary>
[System.Flags]
public enum Feature : long
{
    None = 0,
    Well = 1L << 0,
    Statue = 1L << 1,
    Anvil = 1L << 2,
    Hearth = 1L << 3,
    Grave = 1L << 4,
    Altar = 1L << 5,
    Banner = 1L << 6,
    Pool = 1L << 7,
    Chest = 1L << 8,
    Rubble = 1L << 9,
    Tree = 1L << 10,
    Fruit = 1L << 11,
    /// <summary>A standing stone; also a <see cref="Statue"/>, for the generators that only want something upright.</summary>
    Monolith = 1L << 12,
    Stall = 1L << 13,
    Boat = 1L << 14,
    Bones = 1L << 15,
    Cairn = 1L << 16,
    Stone = 1L << 17,
    Post = 1L << 19,
    Trough = 1L << 20,
    Bed = 1L << 21,
    Cart = 1L << 22,
    Hive = 1L << 23,
    Herbs = 1L << 24,
    Inscription = 1L << 25,
    Fire = 1L << 26,
    Battlement = 1L << 27,
    Door = 1L << 28,
    Stair = 1L << 29,
    Crossing = 1L << 30,
}

/// <summary>
/// Where a picture's place stands, as far as its picture can use it: the country (<see cref="Terrain"/>),
/// the location's great building (<see cref="Landmark"/>) and how near it is, what a ruin used to be,
/// whether the sea is in sight, what the area holds, and which of the location's areas of the same
/// kind this one is.
///
/// <para>Filled by the game for every area of a real location (<c>AreaPictures.For</c>, from the
/// scene) and given to the generator through its canvas (<see cref="Canvas.Around"/>). A generator
/// must draw a good picture with <see cref="None"/> too: the gallery, the audit and the get-up draw
/// without one.</para>
///
/// <para><b>It is part of the place</b>, and so of the seed's promise: one area of one location always
/// has the same surroundings, so it is drawn the same at every hour.</para>
/// </summary>
public sealed record Surround
{
    public static readonly Surround None = new();

    public Terrain Terrain { get; init; }
    public Landmark Landmark { get; init; }
    /// <summary>What a ruin was before it fell: a <see cref="Landmark"/> of the standing kind, or None.</summary>
    public Landmark Was { get; init; }
    /// <summary>
    /// How near the landmark is: 1 at its foot (an area its door or wall gives on), falling by a
    /// third per way between, 0 out of sight or with no landmark. Read through <see cref="NearLandmark"/>.
    /// </summary>
    public float Near { get; init; }
    /// <summary>Whether this area is itself inside the landmark's walls (a ward, a court, a garth).</summary>
    public bool Within { get; init; }
    /// <summary>The sea is part of the location: a shore, a quay, a sea wall.</summary>
    public bool Sea { get; init; }
    public Feature Features { get; init; }
    /// <summary>
    /// Which of the location's areas of this kind this one is (0-based), and how many there are: a
    /// ruin of five areas, a city of a dozen streets. A generator of several compositions deals them
    /// out by it (<see cref="Deal"/>) so that the five areas are five pictures, not one picture five times.
    /// </summary>
    public int Sibling { get; init; }
    public int Siblings { get; init; } = 1;
    /// <summary>A number of the location's own, the same for all its areas: shuffles the deal.</summary>
    public uint Salt { get; init; }

    public bool Has(Feature f) => (Features & f) != 0;
    public bool Wild => Landmark == Landmark.None;
    /// <summary>Whether a standing landmark is in sight from here.</summary>
    public bool NearLandmark => Landmark != Landmark.None && Near > 0.01f;
    /// <summary>What a ruin's stones were: <see cref="Was"/> for a ruin, the landmark for anything else.</summary>
    public Landmark Built => Landmark == Landmark.Ruin ? Was : Landmark;

    /// <summary>
    /// One of <paramref name="n"/> compositions for this area. Areas of the same kind in one location
    /// are dealt different ones while there are compositions to go round; past that, and for a picture
    /// with no surroundings, the seed decides (<paramref name="fallback"/>, drawn from the layout stream).
    /// </summary>
    public int Deal(int n, int fallback)
    {
        if (n <= 1) return 0;
        if (Siblings <= 1 || Sibling >= n) return ((fallback % n) + n) % n;
        int start = (int)(Salt % (uint)n);
        return (start + Sibling) % n;
    }

    /// <summary>A short note for the caption (gallery and <c>inspect scene</c>), or null.</summary>
    public string Note => Landmark switch
    {
        Landmark.None => null,
        Landmark.Ruin when Was != Landmark.None => $"near ruins of a {Was.ToString().ToLower()}",
        _ => Near > 0.01f ? $"by the {Landmark.ToString().ToLower()}" : null,
    };
}
