using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.PortraitArt;

namespace Cathedral.Game.Narrative;

/// <summary>
/// One human species of one world: what a player is shown as a "species" when choosing who to be, and
/// what a person met on the road is one of. The game's <see cref="Species"/> stays
/// <see cref="HumanSpecies"/> for all of them — the anatomy, the wounds, the minds a body can hold and
/// every <c>is HumanSpecies</c> test are the same for every people — and a people rides beside it on
/// the member (<see cref="PartyMember.People"/>).
///
/// <para><b>Generated, never written.</b> A world has its own, four to twelve of them, drawn from the
/// world's seed alone (<see cref="Peoples.Of"/>): the same moon gives the same peoples in every run,
/// before its terrain is built, which is what lets the species be chosen over the sky before a run is
/// spent on the world. Where each lives is the world's terrain's business (<see cref="PeopleGeography"/>).</para>
///
/// <para>What one is: a name in the world's language, a look (the five things a portrait is drawn
/// from besides sex and age), and five pools of organ points, one per region of the body, which are
/// what a protagonist of it spends at creation, every point of every organ, the first one too. The pools
/// always add up to <see cref="Peoples.TotalPoints"/> (50, a little over half of what the whole body can hold), each
/// holds at least one point and at most one short of every organ of its region at its full score: a
/// people is good at something by being worse at something else, and a pool may be too short to give
/// each organ of its region a first point.</para>
/// </summary>
public sealed class People
{
    /// <summary>Its place in the world's list: what a save keeps.</summary>
    public int Index { get; }

    /// <summary>Its name, a word of the world's language ("Vaskor").</summary>
    public string Name { get; }

    public SkinColor Skin { get; }
    public EyeColor Eyes { get; }
    public HairColor Hair { get; }
    public HairShape HairShape { get; }
    public EyeShape EyeShape { get; }

    /// <summary>The points of each region of the body, in the anatomy's order (<see cref="Peoples.Regions"/>).</summary>
    public IReadOnlyList<int> Pools { get; }

    /// <summary>A number of its own, for seeds (its portraits, the accent of its names).</summary>
    public int Seed { get; }

    /// <summary>The spelling twists its names favour: indices into <c>NameModifiers.All</c>.</summary>
    public IReadOnlyList<int> Accent { get; }

    /// <summary>The seed of the world it is one of (<see cref="Peoples.Of"/>): what finds its neighbours.</summary>
    public int WorldSeed { get; }

    internal People(int index, string name, SkinColor skin, EyeColor eyes, HairColor hair, HairShape hairShape,
                    EyeShape eyeShape, int[] pools, int seed, int[] accent, int worldSeed)
    {
        Index = index; Name = name; Skin = skin; Eyes = eyes; Hair = hair; HairShape = hairShape;
        EyeShape = eyeShape; Pools = pools; Seed = seed; Accent = accent; WorldSeed = worldSeed;
    }

    /// <summary>The pool of the region <paramref name="part"/> is, or 0 for a part of no human region.</summary>
    public int PoolOf(BodyPart part)
    {
        int i = Peoples.RegionIndex(part);
        return i < 0 ? 0 : Pools[i];
    }

    public override string ToString() => Name;
}

/// <summary>The peoples of a world: how they are drawn from its seed, and the rules their pools keep.</summary>
public static class Peoples
{
    public const int MinCount = 4;
    public const int MaxCount = 12;

    /// <summary>The body's regions in the anatomy's order, by type: what a pool belongs to.</summary>
    public static readonly Type[] Regions =
    {
        typeof(EncephalonBodyPart), typeof(VisageBodyPart), typeof(TrunkBodyPart),
        typeof(UpperLimbsBodyPart), typeof(LowerLimbsBodyPart),
    };

    /// <summary>The region <paramref name="part"/> is, as an index into <see cref="Regions"/>; -1 for none.</summary>
    public static int RegionIndex(BodyPart part) => Array.IndexOf(Regions, part.GetType());

    // Per region: its name, its organ parts, and what raising every one of them from 0 to its full score costs.
    private static readonly (string Name, int Parts, int Full)[] _capacity = MeasureRegions();

    private static (string, int, int)[] MeasureRegions()
    {
        var parts = AnatomyFactoryRegistry.GetFactory(AnatomyType.Human).CreateBodyParts();
        var max = SpeciesRegistry.Human.OrganPartMaxScores;
        var result = new (string, int, int)[Regions.Length];
        foreach (var bp in parts)
        {
            int i = RegionIndex(bp);
            if (i < 0) continue;
            var all = bp.Organs.SelectMany(o => o.Parts).ToList();
            int full = all.Sum(p => max.TryGetValue(p.Id, out var m) ? m : p.DefaultMaxScore);
            result[i] = (bp.DisplayName, all.Count, full);
        }
        return result;
    }

    /// <summary>The region's name as the anatomy gives it ("Encephalon", "Upper Limbs").</summary>
    public static string RegionName(int region) => _capacity[region].Name;

    /// <summary>How many organ parts region <paramref name="region"/> holds.</summary>
    public static int PartsIn(int region) => _capacity[region].Parts;

    /// <summary>The most a pool of <paramref name="region"/> may hold: one short of every organ there at its full score.</summary>
    public static int MaxPool(int region) => _capacity[region].Full - 1;

    /// <summary>
    /// All the pools of a people together: 50, of the 93 the whole body can hold (every organ part at its full
    /// score). It was 56, what raising every organ part from 0 to 2 costs, and a region's expected share was then
    /// two points a part; the limbs, whose organs top out at 2 and 3, could hold 9 against an expected 8, and one
    /// people in two had a full pool in each limb. The developer asked for less, dealt by capacity
    /// (<see cref="DrawPools"/>): about 54% of each region's capacity, and a limb full in about one people in eight.
    /// Before the peoples a protagonist had 25 points over a free 1 in each of the 28 parts, 53 counted from 0.
    /// </summary>
    public const int TotalPoints = 50;

    /// <summary>How many organ parts the body holds, all regions together.</summary>
    public static int PartsInAll => _capacity.Sum(c => c.Parts);

    /// <summary>
    /// The peoples of the world <paramref name="worldSeed"/> names: four to twelve, a pure function of
    /// the seed, on streams of their own (<see cref="GameRng.ForWorld"/>), so they come out the same
    /// whether asked before the world is built (the species is chosen over the sky), after, or on
    /// another thread, and drawing them moves nothing else.
    /// </summary>
    public static IReadOnlyList<People> Of(int worldSeed)
        => _byWorld.GetOrAdd(worldSeed, seed => new Lazy<IReadOnlyList<People>>(() => Draw(seed))).Value;

    // One list a world, kept: the species screen asks before the world is built, the save is rebuilt
    // before it is, and the world publishes it once built; all three must hold the very same peoples.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, Lazy<IReadOnlyList<People>>> _byWorld = new();

    private static IReadOnlyList<People> Draw(int worldSeed)
    {
        var rng = GameRng.ForWorld(worldSeed, "peoples");
        var pointsRng = GameRng.ForWorld(worldSeed, "peoples-points");
        // The world's own sounds, forked so that the peoples' names are words of the language its
        // places are named in, but never one of those names.
        var language = new Cathedral.Game.History.Generation.WorldLanguage(GameRng.ForWorld(worldSeed, "history-language"))
            .Fork(GameRng.ForWorld(worldSeed, "peoples-language"));

        int count = rng.Next(MinCount, MaxCount + 1);
        var list = new List<People>(count);
        var looks = new HashSet<(SkinColor, EyeColor, HairColor, HairShape, EyeShape)>();
        for (int i = 0; i < count; i++)
        {
            // No two peoples of a world look alike in all five.
            (SkinColor, EyeColor, HairColor, HairShape, EyeShape) look;
            do look = (Pick<SkinColor>(rng), Pick<EyeColor>(rng), Pick<HairColor>(rng), Pick<HairShape>(rng), Pick<EyeShape>(rng));
            while (!looks.Add(look));

            int[] pools = DrawPools(rng, pointsRng);
            int seed = rng.Next();
            int[] accent = DrawAccent(rng);
            list.Add(new People(i, language.Word(), look.Item1, look.Item2, look.Item3, look.Item4, look.Item5,
                                pools, seed, accent, worldSeed));
        }
        return list;
    }

    private static T Pick<T>(Random rng) where T : struct, Enum
    {
        var all = Enum.GetValues<T>();
        return all[rng.Next(all.Length)];
    }

    /// <summary>
    /// Deals <see cref="TotalPoints"/> over the regions: one each first, then the rest a point at a
    /// time, each region drawn in proportion to a leaning of its own (so a people is lopsided rather
    /// than even) times its capacity (every organ of it at its full score), and never past
    /// <see cref="MaxPool"/>. By capacity, so each region expects the same share of what it can hold:
    /// by its count of parts, the limbs expected nearly their cap and reached it one people in two.
    ///
    /// <para>The world's stream (<paramref name="rng"/>) gives the leanings and as many points as it
    /// gave when the pools were counted above a first point every organ had for nothing, one draw a
    /// point; the rest are drawn from <paramref name="more"/>. Drawing more from the world's stream
    /// would have given every people after the first another look, name and accent, and every person
    /// of every place another name.</para>
    /// </summary>
    /// <summary>
    /// The least a region's leaning may be, as a share of the most (before it is squared): how lopsided a people
    /// may be. At 0.15 seven peoples in ten were too short somewhere to give each organ of a region a first point;
    /// at 0.48, with 56 points dealt by parts, about one in four. With 50 dealt by capacity 0.7 leaves about one in
    /// three short, mostly in a limb (the developer's choice, after the distributions were plotted);
    /// <c>--portrait-art-audit</c> counts them.
    /// </summary>
    public const double LeanFloor = 0.7;

    internal static int[] DrawPools(Random rng, Random more)
    {
        int n = Regions.Length;
        var pools = new int[n];
        var lean = new double[n];
        for (int r = 0; r < n; r++)
        {
            pools[r] = 1;
            double u = LeanFloor + (1 - LeanFloor) * rng.NextDouble();
            lean[r] = u * u * _capacity[r].Full;
        }
        int fromWorld = PartsInAll - n;
        for (int k = 0; k < TotalPoints - n; k++)
        {
            double total = 0;
            for (int r = 0; r < n; r++) if (pools[r] < MaxPool(r)) total += lean[r];
            if (total <= 0) break;
            double x = (k < fromWorld ? rng : more).NextDouble() * total;
            for (int r = 0; r < n; r++)
            {
                if (pools[r] >= MaxPool(r)) continue;
                x -= lean[r];
                if (x <= 0 || r == n - 1) { pools[r]++; break; }
            }
        }
        return pools;
    }

    private static int[] DrawAccent(Random rng)
    {
        int all = Cathedral.Game.Npc.Naming.NameModifiers.All.Count;
        return Enumerable.Range(0, all).OrderBy(_ => rng.Next()).Take(Math.Min(6, all)).ToArray();
    }

    /// <summary>Whether <paramref name="pools"/> keeps the three rules (the audit's and the save's check).</summary>
    public static string? Fault(IReadOnlyList<int> pools)
    {
        if (pools.Count != Regions.Length) return $"{pools.Count} pools, not {Regions.Length}";
        if (pools.Sum() != TotalPoints) return $"pools add up to {pools.Sum()}, not {TotalPoints}";
        for (int r = 0; r < pools.Count; r++)
        {
            if (pools[r] < 1) return $"{Regions[r].Name} holds {pools[r]}, under 1";
            if (pools[r] > MaxPool(r)) return $"{Regions[r].Name} holds {pools[r]}, over {MaxPool(r)}";
        }
        return null;
    }
}
