using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Cathedral.Game.Narrative;

/// <summary>
/// One people's part of a region's population, in whole percents.
/// </summary>
public readonly record struct PeopleShare(People People, int Percent);

/// <summary>
/// Where each people lives: for every region of a world, the one to three peoples found there and in
/// what proportion ("25% Vaskor, 75% Oreth").
///
/// <para><b>Coherent the way the climate is.</b> Each people has a smooth field of its own over the
/// sphere (Perlin noise at a scale of a few regions, at an offset of its own drawn from the world's
/// seed), read as the mean over a region's land cells and then blended with the neighbouring regions'
/// (<see cref="SmoothingPasses"/>). A region is peopled by the three that score highest there, in
/// proportion to how far each stands above the others; neighbouring regions come out peopled nearly
/// alike, and a people's country thins out across several regions rather than stopping at a line. An island is read off the
/// same field, so it is peopled like whatever lies across the water from it.</para>
///
/// <para>Every people lives somewhere: one that came out on top nowhere is given the region where it
/// fell least short, and the regions round it, as a homeland.</para>
/// </summary>
public static class PeopleGeography
{
    /// <summary>The field's scale against the sphere's radius of 45: a people's country is a few regions across.</summary>
    public const float FieldScale = 40f;

    /// <summary>
    /// How many times each region's field is blended with its neighbours' (half and half) before the
    /// shares are read. The field alone left bordering regions sharing a fifth of their mix on average,
    /// barely more than regions far apart; three passes take that to about two thirds (measured with
    /// <c>inspect peoples</c>'s <c>border-overlap</c> on three worlds), while regions far apart stay unlike.
    /// </summary>
    public const int SmoothingPasses = 3;

    /// <summary>How sharply the leading people takes a region: smaller is more lopsided.</summary>
    public const double Sharpness = 0.03;

    /// <summary>A people with less than this share of a region is not counted there.</summary>
    public const int MinPercent = 8;

    public const int MaxPerRegion = 3;

    /// <summary>
    /// The shares of every region of <paramref name="regions"/>, indexed by region id. Pure: the same
    /// peoples on the same terrain give the same shares.
    /// </summary>
    public static PeopleShare[][] Build(IReadOnlyList<People> peoples, int worldSeed,
                                        Cathedral.Glyph.Microworld.WorldRegionMap regions,
                                        int vertexCount, Func<int, Vector3> position)
    {
        int k = peoples.Count, n = regions.Regions.Count;
        var shares = new PeopleShare[n][];
        if (k == 0 || n == 0) { for (int r = 0; r < n; r++) shares[r] = Array.Empty<PeopleShare>(); return shares; }

        var rng = GameRng.ForWorld(worldSeed, "peoples-field");
        var offsets = new Vector3[k];
        for (int i = 0; i < k; i++)
            offsets[i] = new Vector3(rng.Next(-5000, 5000), rng.Next(-5000, 5000), rng.Next(-5000, 5000));

        // The mean of each people's field over each region's cells.
        var value = new double[n, k];
        var cells = new int[n];
        for (int v = 0; v < vertexCount; v++)
        {
            int r = regions.RegionAt(v);
            if (r < 0 || r >= n) continue;
            cells[r]++;
            var p = position(v);
            for (int i = 0; i < k; i++)
            {
                var q = (p + offsets[i]) / FieldScale;
                value[r, i] += Cathedral.Glyph.Perlin.Noise(q.X, q.Y, q.Z);
            }
        }
        for (int r = 0; r < n; r++)
            for (int i = 0; i < k; i++)
                value[r, i] = cells[r] > 0 ? value[r, i] / cells[r] : 0;

        // Blended with the neighbours' (an island has none, and keeps its own).
        for (int pass = 0; pass < SmoothingPasses; pass++)
        {
            var next = new double[n, k];
            for (int r = 0; r < n; r++)
            {
                var nbs = regions.Regions[r].Neighbours.Where(x => x < n && cells[x] > 0).ToList();
                for (int i = 0; i < k; i++)
                    next[r, i] = cells[r] == 0 || nbs.Count == 0 ? value[r, i]
                               : 0.5 * value[r, i] + 0.5 * nbs.Average(x => value[x, i]);
            }
            value = next;
        }

        for (int r = 0; r < n; r++) shares[r] = SharesOf(value, r, peoples);

        // A homeland for every people that came out nowhere.
        for (int i = 0; i < k; i++)
        {
            if (shares.Any(s => s.Any(x => x.People.Index == i))) continue;
            int best = -1; double gap = double.MaxValue;
            for (int r = 0; r < n; r++)
            {
                if (cells[r] == 0) continue;
                double top = Enumerable.Range(0, k).Max(j => value[r, j]);
                if (top - value[r, i] < gap) { gap = top - value[r, i]; best = r; }
            }
            if (best < 0) continue;
            Raise(value, best, i, k, lead: 0.03);
            foreach (int nb in regions.Regions[best].Neighbours.OrderBy(x => x)) Raise(value, nb, i, k, lead: -0.04);
            shares[best] = SharesOf(value, best, peoples);
            foreach (int nb in regions.Regions[best].Neighbours.OrderBy(x => x)) shares[nb] = SharesOf(value, nb, peoples);
        }
        return shares;
    }

    // Brings people i up to `lead` over the best of the others in region r (a negative lead: just under it).
    private static void Raise(double[,] value, int r, int i, int k, double lead)
    {
        double top = Enumerable.Range(0, k).Where(j => j != i).Max(j => value[r, j]);
        value[r, i] = Math.Max(value[r, i], top + lead);
    }

    private static PeopleShare[] SharesOf(double[,] value, int r, IReadOnlyList<People> peoples)
    {
        int k = peoples.Count;
        var order = Enumerable.Range(0, k).OrderByDescending(i => value[r, i]).ThenBy(i => i).Take(MaxPerRegion).ToList();
        double top = value[r, order[0]];
        var weights = order.Select(i => Math.Exp((value[r, i] - top) / Sharpness)).ToList();
        double sum = weights.Sum();

        // Whole percents, the smallest dropped below MinPercent, the leader taking what rounding leaves.
        var kept = new List<(int People, double W)>();
        for (int j = 0; j < order.Count; j++)
            if (j == 0 || weights[j] / sum * 100 >= MinPercent) kept.Add((order[j], weights[j]));
        double keptSum = kept.Sum(x => x.W);
        var percents = kept.Select(x => (int)Math.Round(x.W / keptSum * 100)).ToArray();
        percents[0] += 100 - percents.Sum();
        return kept.Select((x, j) => new PeopleShare(peoples[x.People], percents[j])).ToArray();
    }
}

/// <summary>
/// The peoples of the world being played and where they live, published as the world is built (as
/// <c>Money</c> publishes its coinages), so a person can be drawn from the region they are met in.
/// Nothing is published while no world is (the audits, the main menu): a human then has no people,
/// and is named and drawn as before there were any.
/// </summary>
public static class WorldPeoples
{
    private static IReadOnlyList<People> _all = Array.Empty<People>();
    private static PeopleShare[][] _shares = Array.Empty<PeopleShare[]>();
    private static Func<int, int>? _regionOfVertex;
    private static Func<int>? _avatarVertex;

    /// <summary>The peoples of the world, in their order (an index is what a save keeps).</summary>
    public static IReadOnlyList<People> All => _all;

    public static bool Published => _all.Count > 0;

    public static void Publish(IReadOnlyList<People> peoples, PeopleShare[][] shares,
                               Func<int, int> regionOfVertex, Func<int> avatarVertex)
    {
        _all = peoples;
        _shares = shares;
        _regionOfVertex = regionOfVertex;
        _avatarVertex = avatarVertex;
    }

    public static void Clear()
    {
        _all = Array.Empty<People>();
        _shares = Array.Empty<PeopleShare[]>();
        _regionOfVertex = null;
        _avatarVertex = null;
    }

    /// <summary>The people of index <paramref name="index"/>, or null when this world has none such.</summary>
    public static People? ById(int index) => index >= 0 && index < _all.Count ? _all[index] : null;

    /// <summary>Who lives at <paramref name="vertex"/>: its region's shares, empty at sea or with no world.</summary>
    public static IReadOnlyList<PeopleShare> At(int vertex)
    {
        int r = _regionOfVertex?.Invoke(vertex) ?? -1;
        return r >= 0 && r < _shares.Length ? _shares[r] : Array.Empty<PeopleShare>();
    }

    /// <summary>Who lives in region <paramref name="region"/>.</summary>
    public static IReadOnlyList<PeopleShare> InRegion(int region)
        => region >= 0 && region < _shares.Length ? _shares[region] : Array.Empty<PeopleShare>();

    /// <summary>How many regions <paramref name="people"/> lives in.</summary>
    public static int RegionsOf(People people) => _shares.Count(s => s.Any(x => x.People == people));

    /// <summary>The vertex the party stands on, or -1.</summary>
    public static int AvatarVertex => _avatarVertex?.Invoke() ?? -1;

    /// <summary>
    /// A people drawn by <paramref name="rng"/> from the shares where the party stands (a place's
    /// people are met there; a scene is built where the avatar is). At sea, or anywhere no region
    /// covers, any people of the world; null with no world published.
    /// </summary>
    public static People? SampleHere(Random rng)
    {
        if (_all.Count == 0) return null;
        var shares = At(AvatarVertex);
        if (shares.Count == 0) return _all[rng.Next(_all.Count)];
        int x = rng.Next(100);
        foreach (var s in shares)
        {
            if (x < s.Percent) return s.People;
            x -= s.Percent;
        }
        return shares[0].People;
    }

    /// <summary>The people most of <paramref name="vertex"/>'s region are, or the first with none.</summary>
    public static People? MostCommonAt(int vertex)
    {
        var shares = At(vertex);
        return shares.Count > 0 ? shares[0].People : _all.Count > 0 ? _all[0] : null;
    }
}
