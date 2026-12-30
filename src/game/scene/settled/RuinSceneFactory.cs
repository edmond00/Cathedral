using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Fight.Generators;
using Cathedral.Game.History;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Items;
using Cathedral.Game.Narrative.World.Items;
using Cathedral.Game.Npc.Archetypes;
using Cathedral.Game.Scene.Building;
using Cathedral.Game.Scene.Shared;

namespace Cathedral.Game.Scene.Settled;

/// <summary>
/// Every ruined place of history, whatever it was: one factory, as agreed — a ruin does not sprawl and
/// is not rebuilt in its old kind's image. What it was survives only in its <b>name</b> ("the ruins of
/// the castle of Varsk", from <see cref="WorldSites"/>) and in what the rubble gives up: a castle's
/// ruins yield a corroded coin and a broken helm, a temple's a broken idol and an inscription.
///
/// <para>Nobody keeps a ruin. Now and then somebody has moved into one — a hermit, one time in five —
/// and the jackals, owls and snakes always have.</para>
/// </summary>
public sealed class RuinSceneFactory : SettledSceneFactory
{
    /// <summary>What is left of a ruin's art is weathered and broken (<see cref="ArtPlacement"/>).</summary>
    protected override bool ArtIsWeathered => true;

    protected override AreaArt.Landmark ArtLandmark => AreaArt.Landmark.Ruin;

    protected override AreaArt.Landmark ArtWas => _was switch
    {
        PlaceKind.Castle or PlaceKind.Citadel => AreaArt.Landmark.Castle,
        PlaceKind.Fortress => AreaArt.Landmark.Fortress,
        PlaceKind.Commandery => AreaArt.Landmark.StarFort,
        PlaceKind.Temple or PlaceKind.ImperialTemple => AreaArt.Landmark.Temple,
        PlaceKind.Sanctuary => AreaArt.Landmark.Sanctuary,
        PlaceKind.Monastery => AreaArt.Landmark.Monastery,
        PlaceKind.Palace => AreaArt.Landmark.Palace,
        PlaceKind.ImperialSchool => AreaArt.Landmark.School,
        PlaceKind.Port => AreaArt.Landmark.Town,
        PlaceKind.Mine => AreaArt.Landmark.Mine,
        PlaceKind.Pyramid => AreaArt.Landmark.Pyramid,
        PlaceKind.BurialField => AreaArt.Landmark.BurialField,
        null => AreaArt.Landmark.None,
        _ => AreaArt.Landmark.Village,
    };

    // A ruin is its landmark everywhere: there is no door to be near.
    protected override List<Section>? ArtLandmarkSections(Scene scene) => new();

    private readonly List<Area> _areas = new();
    private PlaceKind? _was;

    public RuinSceneFactory(string? biome = null, string? sessionPath = null) : base(biome, sessionPath) { }

    protected override string DefaultBiome => "plain";

    private string Title => Site?.Place is { } p ? $"Ruins of {p.Name}" : "Ruins";

    private string WhatItWas => _was switch
    {
        PlaceKind.Castle or PlaceKind.Fortress or PlaceKind.Citadel or PlaceKind.Commandery => "fortress",
        PlaceKind.Temple or PlaceKind.ImperialTemple or PlaceKind.Sanctuary or PlaceKind.Monastery => "temple",
        PlaceKind.Palace or PlaceKind.ImperialSchool                                       => "palace",
        PlaceKind.Port                                                                       => "harbour",
        PlaceKind.Mine                                                                       => "mine",
        PlaceKind.Pyramid or PlaceKind.BurialField                                           => "tomb",
        null                                                                                 => "building",
        _                                                                                    => "settlement",
    };

    protected override void BuildPlace(Random rng, int locationId, Scene scene)
    {
        _was = Site?.Place?.Kind;
        string what = WhatItWas;

        _areas.Add(Ruin("Fallen Gate", "by the fallen gate", $"The tumbled gateway of a {what}, its lintel broken across the way",
            new[] { "broken", "overgrown", "silent" },
            new RubblePointOfInterest("Gate Rubble", new() { "Dressed blocks fallen in a heap, tool-marks still on them" },
                Items(() => new Rock(), () => new MosaicTile()), new[] { "tumbled", "mossy" })
            { Senses = SensoryProfile.Examinable, VerbModiMentis = Teach(("examine", "archeology")) }));

        _areas.Add(Ruin("Roofless Hall", "in the roofless hall", $"The shell of the {what}'s great room, open to the sky, a tree growing in it",
            new[] { "open", "echoing", "green" },
            new RubblePointOfInterest("Empty Niche", new() { "A niche in the wall whose figure has fallen and gone, a broken idol in the grass below it" },
                Items(() => new Idol()), new[] { "empty", "weathered" })
            { Senses = SensoryProfile.Beautiful, VerbModiMentis = Teach(("examine", "iconology"), ("contemplate", "ruin_sense")) }));

        if (rng.NextDouble() < 0.7)
            _areas.Add(Ruin("Undercroft", "in the undercroft", "A vault still standing under the rubble, dark and dripping",
                new[] { "dark", "dripping", "cold" },
                new CratePointOfInterest("Rotted Chests", new() { "Chests fallen apart, their contents spilled in the silt" },
                    Items(Find(rng), Find(rng), () => new Potsherd()), new[] { "rotted", "silted" })
                { Senses = SensoryProfile.Examinable, VerbModiMentis = Teach(("examine", "treasure_hunting")) }));

        _areas.Add(Ruin("Old Wall", "along the old wall", "A run of wall still standing to head height, ivy over it",
            new[] { "ivied", "crumbling", "sheltered" },
            new RubblePointOfInterest("Inscribed Stone", new() { "A stone set in the wall, cut with lines of a script nobody reads now" },
                Items(() => new Inscription(), () => new OldCoin()), new[] { "cut", "worn" })
            { Senses = SensoryProfile.Beautiful, VerbModiMentis = Teach(("examine", "decipher"), ("contemplate", "elegy")) }));

        // Where the place had a forge — a garrison, a settlement, a mine — its anvil outlived the roof.
        // Nobody owns a ruin, so whoever finds the anvil may work it without asking anyone's leave.
        if (what is "fortress" or "settlement" or "mine")
        {
            var smithy = Ruin("Old Smithy", "in the old smithy", "Three walls of a forge, the hearth still standing and an anvil rusting by it",
                new[] { "rusted", "roofless", "sooty" },
                new AnvilPointOfInterest("Old Anvil", new() { "A pitted anvil on a rotting stump, its face still true under the rust" },
                    Items(() => new Horseshoe()), new[] { "rusted", "pitted", "heavy" })
                { Senses = SensoryProfile.Examinable, VerbModiMentis = Teach(("examine", "blacksmithing")) });
            smithy.PointsOfInterest.Add(new ForgeHearthPointOfInterest("Cold Forge Hearth",
                new() { "A brick hearth black with old fires, the bellows long rotted away from its side" },
                Items(() => new Coal()), new[] { "cold", "blackened", "cracked" })
                { Senses = SensoryProfile.Examinable, VerbModiMentis = Teach(("examine", "smelting")) });
            _areas.Add(smithy);
        }

        var section = new Section(Title, new() { $"What is left of a {what}, given back to the weather" },
            seed => new NoisyGenerator { Seed = seed, Density = 0.80f });
        foreach (var a in _areas) section.Areas.Add(a);
        scene.Sections.Add(section);
        RegisterAll(scene, section);
        OutdoorLayout.Connect(scene, _areas, OutdoorLayout.RollShape(rng), "Way", rng);

        FurnitureSubfactory.AddSitSpots(rng, _areas, FurnitureSubfactory.Setting.Highland);
        FurnitureSubfactory.AddHidingPlaces(rng, _areas, FurnitureSubfactory.Setting.Highland);
        FurnitureSubfactory.AddShortcuts(rng, scene, _areas, FurnitureSubfactory.Setting.Highland);
        FurnitureSubfactory.AddExtractionPoints(rng, _areas, FurnitureSubfactory.Setting.Highland);
        Console.WriteLine($"RuinSceneFactory: Built {Title} (was {what}) — biome={Biome}, {_areas.Count} areas");
    }

    private static Area Ruin(string name, string ctx, string text, string[] moods, PointOfInterest poi)
    {
        var a = new RuinArea(name, ctx, $"pick your way to the {name.ToLowerInvariant()}", new() { text }, moods);
        a.PointsOfInterest.Add(poi);
        return a;
    }

    /// <summary>What the rubble of this kind of place gives up.</summary>
    private Func<Item> Find(Random rng)
    {
        Func<Item>[] pool = WhatItWas switch
        {
            "fortress"  => new Func<Item>[] { () => new OldCoin(), () => new Horseshoe(), () => new KeyRing(), () => new Manacles() },
            "temple"    => new Func<Item>[] { () => new Idol(), () => new Relic(), () => new Censer(), () => new Ampulla() },
            "palace"    => new Func<Item>[] { () => new Signet(), () => new GraveRing(), () => new Tome(), () => new Astrolabe() },
            "harbour"   => new Func<Item>[] { () => new Compass(), () => new Amphora(), () => new OldCoin(), () => new Chart() },
            "mine"      => new Func<Item>[] { () => new IronOre(), () => new MinersLamp(), () => new CopperOre(), () => new Pick() },
            "tomb"      => new Func<Item>[] { () => new DeathMask(), () => new Scarab(), () => new BurialUrn(), () => new Shroud() },
            _           => new Func<Item>[] { () => new OldCoin(), () => new Potsherd(), () => new ClayPot(), () => new Knife() },
        };
        return pool[rng.Next(pool.Length)];
    }

    protected override void BuildNpcs(Random rng, int locationId, Scene scene)
    {
        // A hermit, now and then, sleeping on a pallet in whatever corner keeps the rain off.
        if (rng.NextDouble() < 0.2)
        {
            var corner = _areas[rng.Next(_areas.Count)];
            var bedroll = new PalletPointOfInterest("Hermit's Pallet", new() { "A pallet of old sacking and bracken in the lee of a wall" },
                Items(() => new Straw()), new[] { "makeshift", "musty" })
                { Senses = SensoryProfile.Examinable };
            corner.PointsOfInterest.Add(bedroll);
            bedroll.Register(scene);
            var day = BuildingSchedule.ForHand(corner, _areas, rng);
            // What a hermit has to trade is what they have gathered, and it is kept by the pallet.
            BuildingSchedule.EnsureVisit(day, corner, rng);
            TradeAt(SpawnResident(rng, scene, new HermitArchetype(), "among the ruins", day), corner);
        }

        TrySpawnShallow(rng, scene, new OwlArchetype(), _areas, 0.6);
        TrySpawnShallow(rng, scene, new BatArchetype(), _areas, 0.5);
        TrySpawnShallow(rng, scene, Biome == Glyph.Microworld.BiomeDatabase.HotSteppe || Biome == Glyph.Microworld.BiomeDatabase.Desert
            ? new JackalArchetype() : new CrowArchetype(), _areas, 0.5);
        TrySpawnShallow(rng, scene, Biome == Glyph.Microworld.BiomeDatabase.Jungle ? new CobraArchetype() : new AdderArchetype(), _areas, 0.4);
        SprinkleSmallLife(rng, scene, _areas, SmallLife.Tomb, 2, 4);
    }
}
