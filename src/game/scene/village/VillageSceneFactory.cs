using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Items;
using Cathedral.Game.Narrative.World.Items;
using Cathedral.Game.Npc;
using Cathedral.Game.Npc.Archetypes;
using Cathedral.Game.Scene.Building;
using Cathedral.Game.Scene.Settled;
using Cathedral.Game.Scene.Shared;
using Cathedral.Fight.Generators;
using Cathedral.Glyph.Microworld;

namespace Cathedral.Game.Scene.Village;

/// <summary>
/// Builds a procedural village: a small outdoor green, and a <b>building</b> for every craftsman.
///
/// <para>Outdoors: Square (hub), Craft Row and Market End, joined by paths. Each of those is where a
/// cluster of buildings is entered from.</para>
///
/// <para>Buildings: Forge and Mill always, then 2–4 more from the optional pool. Each is a
/// public+individual <b>workshop</b> — the existing <see cref="WorkshopSubfactory"/> area becomes its
/// public hall, and the master sleeps upstairs or out back. Every apprentice gets a
/// private+individual <b>house</b> off the Square.</para>
///
/// <para>This replaces a flat layout where a workshop was a single outdoor-adjacent area, and every
/// villager in the place shared one anonymous dormitory. Craftsmen Hall and Sleeping Quarters are
/// gone; nobody sleeps in a room they do not own.</para>
///
/// <para><b>Every settlement of the settled country is a village told in its own climate</b>
/// (<see cref="SettlementTable.Settlements"/>). The key decides its size and its one great building;
/// the ground it stands on decides what everything is built of:</para>
/// <list type="bullet">
/// <item><b>village</b> - the plain's and the cold steppe's, as it always was.</item>
/// <item><b>burg</b> - the mountain's and the snowfield's: stone and timber round a longhall, where a
/// lord keeps a few guards.</item>
/// <item><b>hamlet</b> - the hot steppe's smallest: mudbrick, a forge and little else.</item>
/// <item><b>townlet</b> - the hot steppe's market village: more trades, an inn, a merchant's house.</item>
/// <item><b>fort</b> - the jungle's: a stone outpost, a parade ground for a square, a rampart for a lane,
/// and a garrison under a captain.</item>
/// </list>
/// </summary>
public class VillageSceneFactory : SettledSceneFactory
{
    protected override AreaArt.Landmark ArtLandmark
        => IsFort ? AreaArt.Landmark.Fortress
         : IsBurg || IsTownlet ? AreaArt.Landmark.Town
         : AreaArt.Landmark.Village;

    private readonly string _key;

    /// <summary>A village of the plain. Takes no session path: a lone string here is a settlement key.</summary>
    public VillageSceneFactory() : this("village") { }

    public VillageSceneFactory(string key, string? biome = null, string? sessionPath = null) : base(biome, sessionPath)
    {
        if (!SettlementTable.AllSettlements.Contains(key))
            throw new ArgumentException($"VillageSceneFactory: '{key}' is not a settlement");
        _key = key;
    }

    protected override string DefaultBiome => FirstBiomeListing(SettlementTable.Settlements, _key);

    private bool IsFort    => _key == "fort";
    private bool IsBurg    => _key == "burg";
    private bool IsHamlet  => _key == "hamlet";
    private bool IsTownlet => _key == "townlet";

    /// <summary>The great buildings beyond the workshops - a longhall, a barracks, an inn - with their people.</summary>
    private readonly List<(BuildingResult Building, List<NamedNpcArchetype> Roster)> _halls = new();

    private Area? _square;
    private LayoutShape _layout;

    /// <summary>Every workshop building, with the archetype that masters it.</summary>
    private readonly List<(BuildingResult Building, CraftsmanArchetype Master)> _workshops = new();

    /// <summary>Houses built for apprentices, paired with the workshop they are bound to.</summary>
    private readonly List<(BuildingResult House, BuildingResult Workshop, CraftsmanArchetype MasterTrade)> _houses = new();

    protected override void BuildPlace(Random rng, int locationId, Scene scene)
    {
        // ── 1. The outdoor village ───────────────────────────────────────────
        // The square is always there; how many ways lead off it, what they are called and how they
        // join up is rolled, so two villages are laid out differently rather than differing only in
        // which workshops they happen to contain.

        _square = IsFort ? BuildParadeGround() : BuildSquare(rng);
        var outdoorAreas = new List<Area> { _square };

        if (IsFort) outdoorAreas.Add(BuildRampart());

        int lanes = IsHamlet ? rng.Next(1, 3) : IsTownlet ? rng.Next(2, 4) : IsFort ? rng.Next(0, 2) : rng.Next(1, 4);
        foreach (var idx in SampleUniqueIndices(rng, LanePool.Length, lanes))
        {
            var (name, build, context, transition, description, moods) = LanePool[idx];
            var lane = build(name, context, transition, new List<string> { description }, moods);

            // The church walk runs past a churchyard, which is the only ground in the game anybody
            // is buried in. Without it grave-digging and standing over a grave were lessons keyed to
            // content that had never been built.
            if (name == "Church Walk")
            {
                lane.PointsOfInterest.Add(new GravePointOfInterest(
                    displayName: "Churchyard Ground",
                    descriptions: new() { "Uneven turf inside the low wall, humped where the parish has been buried and buried again" },
                    // DIG refuses a point of interest with nothing left in it, so ground with no
                    // spoil is ground nobody can open. Turf is what a grave-digger actually lifts.
                    items: new() { new ItemElement(new Clay()), new ItemElement(new Clay()) },
                    moods: new[] { "humped", "quiet", "green", "settled" }
                ) { Senses = SensoryProfile.Beautiful,
                    VerbModiMentis = new Dictionary<string, string> { ["contemplate"] = "elegy" } });
                // The sexton's spade is left by the wall: without one a grave could only be dug by
                // somebody who arrived carrying a shovel, and every will to dig one idled here.
                lane.PointsOfInterest.Add(new RackPointOfInterest(
                    displayName: "Sexton's Shovel",
                    descriptions: new() { "A shovel leant against the churchyard wall, the turf still on its blade" },
                    items: new() { new ItemElement(new Narrative.World.Items.Shovel()) },
                    moods: new[] { "leaning", "earthy", "plain" }
                ) { Senses = SensoryProfile.Examinable,
                    VerbModiMentis = new Dictionary<string, string> { ["examine"] = "sextonry" } });
            }

            outdoorAreas.Add(lane);
        }

        // What makes this village not the last one: one or two of the commons a settlement may or may
        // not have — kitchen gardens, a well yard, a threshing floor, a cattle pen, an orchard, a
        // wayside shrine. A settlement used to be its square, its lanes and its workshops, so two
        // hamlets were the same hamlet once their few workshops were drawn.
        foreach (var idx in SampleUniqueIndices(rng, Commons.Length, IsFort ? rng.Next(2, 4) : rng.Next(1, 3)))
            outdoorAreas.Add(Commons[idx]());

        var outdoors = new Section(
            Capitalise(_key),
            new() { SettlementBlurb() },
            seed => new GeometricGenerator { Seed = seed }
        );
        foreach (var area in outdoorAreas) outdoors.Areas.Add(area);
        scene.Sections.Add(outdoors);
        RegisterAll(scene, outdoors);

        _layout = OutdoorLayout.RollShape(rng);
        OutdoorLayout.Connect(scene, outdoorAreas, _layout, "Lane", rng);

        // ── 2. Which workshops ───────────────────────────────────────────────

        var trades = new List<(string Name, Func<Area> Hall, CraftsmanArchetype Master, string Noun, BuildingMaterial? Mat)>
        {
            ("Carpenter's Workshop", WorkshopSubfactory.BuildCarpenterWorkshop, new CarpenterArchetype(), "workshop", null),
            ("Cooper's Workshop",    WorkshopSubfactory.BuildCooperWorkshop,    new CooperArchetype(),    "workshop", null),
            ("Weaver's Workshop",    WorkshopSubfactory.BuildWeaverWorkshop,    new WeaverArchetype(),    "workshop", null),
            ("Bakery",               WorkshopSubfactory.BuildBakery,            new BakerArchetype(),     "bakery",   BuildingMaterial.Stone),
            ("Alehouse",             WorkshopSubfactory.BuildAlehouse,          new BrewerArchetype(),    "alehouse", null),
        };

        var chosen = new List<(string Name, Func<Area> Hall, CraftsmanArchetype Master, string Noun, BuildingMaterial? Mat)>
        {
            ("Forge", WorkshopSubfactory.BuildForge, new BlacksmithArchetype(), "forge", BuildingMaterial.Stone),
        };
        if (!IsHamlet && !IsFort && rng.NextDouble() < 0.65)
            chosen.Add(("Mill", WorkshopSubfactory.BuildMill, new MillerArchetype(), "mill", BuildingMaterial.Stone));
        // Sized to sit between the wilderness and the town: a village was sixty-odd areas, as big as a
        // castle and its grounds twice over.
        int optional = IsHamlet ? rng.Next(0, 2) : IsFort ? rng.Next(0, 2) : IsTownlet ? rng.Next(1, 4) : rng.Next(1, 3);
        foreach (var idx in SampleUniqueIndices(rng, trades.Count, optional))
            chosen.Add(trades[idx]);

        // Outside the plain, everything is built of what the climate builds with - the forge and the
        // mill included, which on the plain are stone because they are the two that must not burn.
        bool local = Biome != "plain";
        for (int i = 0; i < chosen.Count; i++)
            if (local) chosen[i] = chosen[i] with { Mat = RollMaterial(rng) };

        // ── 3. Where they stand ──────────────────────────────────────────────
        // Which lane a workshop opens onto is rolled too, so the forge is not always on the same
        // street. Every lane gets a building before any lane gets a second, so a rolled lane is never
        // an empty dead end.

        var workshopEntrances = OutdoorLayout.DistributeEntrances(outdoorAreas, chosen.Count, rng);
        for (int i = 0; i < chosen.Count; i++)
        {
            var (name, hall, master, noun, mat) = chosen[i];
            AddWorkshop(scene, rng, name, hall, master, workshopEntrances[i], noun, mat);
        }

        // ── 4. Apprentice houses ─────────────────────────────────────────────
        // Every workshop gets at least one apprentice, and this is a structural requirement rather
        // than flavour: a master must be out of their own shop for part of the day, and the shop
        // counter must be manned at every daylight hour, so somebody has to cover. A second
        // apprentice is a roll — with two, the cover rotates and the pair sometimes overlap with the
        // master in the hall.
        //
        // Each keeps their own roof — and the roof is anonymous. A workshop can hang a sign, so it is
        // named for its trade; a house cannot, so it is known only by how it looks from the street
        // ("the crooked house"). Naming these "Blacksmith Apprentice's House" told the player who
        // lived there before they had met a soul. The traits are drawn without replacement so the
        // houses stay tellable apart — the observation phase lists them side by side.

        var wear = BuildingDescriptions.BuildingWear.OrderBy(_ => rng.Next()).ToList();
        int nextWear = 0;

        // ── 3b. The great building, where the settlement has one ────────────
        BuildGreatHalls(scene, rng, outdoorAreas);

        foreach (var (workshop, master) in _workshops.ToList())
        {
            int apprentices = rng.NextDouble() < 0.15 ? 2 : 1;
            for (int i = 0; i < apprentices; i++)
            {
                string trait = wear[nextWear++ % wear.Count];
                string label = BuildingDescriptions.AnonymousLabel(trait, BuildingKind.House);

                var house = BuildingFactory.Build(new BuildingSpec
                {
                    BuildingName = label,
                    RoomPrefix   = label,
                    Access       = BuildingAccess.Private,
                    Occupancy    = BuildingOccupancy.Individual,
                    OutsideArea  = OutdoorLayout.DistributeEntrances(outdoorAreas, 1, rng)[0],
                    BedCount     = 1,
                    FunctionNoun = "house",
                    ExteriorWear = trait,
                    Material     = local ? RollMaterial(rng) : null,
                    Style        = TownQuarters.VillageDwelling(rng),
                }, rng);

                RegisterBuilding(scene, house);
                _houses.Add((house, workshop, master));
            }
        }

        Console.WriteLine($"VillageSceneFactory: {_key} built ({Biome}) — layout={_layout}, {outdoorAreas.Count} outdoor area(s), "
                        + $"{_workshops.Count} workshop(s), {_houses.Count} house(s), {scene.AllAreas.Count} areas");
    
        // ── Furnishing: somewhere to sit, somewhere to hide, a hard shortcut, a climb ──
        // Rolled, so two places of the same kind are not the same place. Runs after the sections and
        // paths exist: shortcuts need to know what is already adjacent, and the climb needs a section
        // to put its top area in.
        {
            var furnishable = scene.OutdoorAreas;
            FurnitureSubfactory.AddSitSpots(rng, furnishable, FurnitureSubfactory.Setting.Settlement);
            FurnitureSubfactory.AddHidingPlaces(rng, furnishable, FurnitureSubfactory.Setting.Settlement);
            FurnitureSubfactory.AddShortcuts(rng, scene, furnishable, FurnitureSubfactory.Setting.Settlement);
            FurnitureSubfactory.AddExtractionPoints(rng, furnishable, FurnitureSubfactory.Setting.Settlement);

        }

        // Every building has a roof, and from a roof you can see the rest of the outside.
        AddRoofLandscapes(scene);
}

    /// <summary>
    /// The ways that can lead off the square. A village draws 1–3 without replacement, so both how
    /// many streets it has and which ones vary. Deliberately no "market": business is done at a
    /// workshop counter, and a place called the market end implied trade happened there.
    /// </summary>
    /// <summary>
    /// The outdoor ways a village may roll. Each entry carries its own <b>constructor</b> rather than
    /// a lemma string: the kind of way is what a lesson asks about, and a table of strings put that
    /// one indirection away from the compiler.
    /// </summary>
    private static readonly (string Name, System.Func<string, string, string, List<string>, string[], Area> Build,
                             string Context, string Transition, string Description, string[] Moods)[] LanePool =
    {
        ("Craft Row", (n, c, t, d, m) => new RowArea(n, c, t, d, m), "on the village craft row", "walk down the craft row",
         "A rutted lane with workshop doors down both sides, loud with hammering and sawing",
         new[] { "noisy", "narrow", "busy", "rutted", "smoky" }),

        ("Mill Lane", (n, c, t, d, m) => new LaneArea(n, c, t, d, m), "on mill lane", "walk down mill lane",
         "A broad cart-track worn into ruts by loaded waggons, pale with spilled flour",
         new[] { "broad", "dusty", "trafficked", "flour-pale" }),

        ("Church Walk", (n, c, t, d, m) => new WalkArea(n, c, t, d, m), "on the church walk", "walk along the church walk",
         "A quieter way of packed earth, running past a low wall and a leaning yew",
         new[] { "quiet", "shaded", "walled", "still", "green" }),

        ("Back Lane", (n, c, t, d, m) => new LaneArea(n, c, t, d, m), "on the back lane", "slip into the back lane",
         "A narrow way behind the houses, muddy underfoot and hung with washing",
         new[] { "narrow", "muddy", "close", "overlooked", "dim" }),

        ("Waterside", (n, c, t, d, m) => new WatersideArea(n, c, t, d, m), "on the waterside", "walk down to the waterside",
         "A soft-verged track along the stream, alder-shaded and loud with water",
         new[] { "damp", "green", "murmuring", "soft-verged", "cool" }),

        ("Green Edge", (n, c, t, d, m) => new GreenArea(n, c, t, d, m), "at the village green's edge", "walk out to the green's edge",
         "The open edge of the village where the grazing begins, fenced with hurdles",
         new[] { "open", "grassy", "windy", "wide", "hurdle-fenced" }),
    };

    private string SettlementBlurb() => _key switch
    {
        "burg"    => "A huddle of stone and timber houses round a longhall, roofs weighted with stones against the wind",
        "hamlet"  => "A few flat-roofed mudbrick houses round a well, walls the colour of the ground",
        "townlet" => "A small market town of mudbrick and whitewash, its lanes shaded with awnings",
        "fort"    => "A stone outpost cut out of the green, walls squared off against the jungle",
        _         => "A cluster of workshops and houses around an open square",
    };

    /// <summary>
    /// The building a settlement is known by, when it has one: the burg's longhall and its lord, the
    /// townlet's inn and merchant house, the fort's barracks and garrison. Each is a public hall with
    /// its own crew, built off the square.
    /// </summary>
    /// <summary>The commons a settlement may have, each one area with its own furniture.</summary>
    private static readonly Func<Area>[] Commons =
    {
        () => Common((n, c, t, d, m) => new GardenArea(n, c, t, d, m), "Kitchen Gardens", "in the kitchen gardens",
            "Strips of vegetable garden behind the houses, beans on poles and a scarecrow leaning over them", new[] { "tended", "green", "fenced" },
            new CabbagePointOfInterest("Cabbage Rows", new() { "Rows of fat cabbages, slug-bitten at the edges" }, Items(() => new Cabbage()), new[] { "fat", "rowed" })
            { Senses = SensoryProfile.Examinable, VerbModiMentis = Teach(("examine", "tillage")) }),
        () => Common((n, c, t, d, m) => new CourtyardArea(n, c, t, d, m), "Well Yard", "at the well yard",
            "A paved yard round the common well, buckets and gossip, the stones worn hollow by the women's feet", new[] { "paved", "talkative", "wet" },
            new WellPointOfInterest("Common Well", new() { "A deep well under a little roof, its rope worn smooth" }, Items(() => new WaterDraught()), new[] { "deep", "roofed" })
            { Senses = SensoryProfile.Audible, VerbModiMentis = Teach(("examine", "water_bearing"), ("listen", "gossip")) }),
        () => Common((n, c, t, d, m) => new ThreshingArea(n, c, t, d, m), "Threshing Floor", "on the threshing floor",
            "A round floor of beaten earth at the edge of the houses, chaff blowing off it in every wind", new[] { "round", "chaffy", "beaten" },
            new SheafPointOfInterest("Sheaves", new() { "Sheaves stacked at the floor's edge, waiting for the flail" }, Items(() => new Straw()), new[] { "stacked", "golden" })
            { Senses = SensoryProfile.Examinable, VerbModiMentis = Teach(("examine", "threshery")) }),
        () => Common((n, c, t, d, m) => new PenArea(n, c, t, d, m), "Cattle Pen", "by the cattle pen",
            "A pen of hurdles at the village edge where the beasts are brought in at night, trodden to mud", new[] { "trodden", "rank", "noisy" },
            new TroughPointOfInterest("Water Trough", new() { "A long stone trough, the water green" }, Items(() => new Straw()), new[] { "long", "green" })
            { Senses = SensoryProfile.Odorous, VerbModiMentis = Teach(("examine", "husbandry"), ("smell", "byre_sense")) }),
        () => Common((n, c, t, d, m) => new OrchardArea(n, c, t, d, m), "Village Orchard", "in the village orchard",
            "A few old fruit trees shared by the village, the grass under them grazed short by a tethered goat", new[] { "old", "shared", "grazed" },
            TerrainSubfactory.BuildAppleTree()),
        () => Common((n, c, t, d, m) => new WalkArea(n, c, t, d, m), "Shrine Path", "on the shrine path",
            "A path out of the village to a wayside shrine, ribbons and little offerings on the bushes along it", new[] { "quiet", "ribboned", "worn" },
            new ShrinePointOfInterest("Wayside Shrine", new() { "A little roofed shrine with a saint in it, candle-ends at its foot" }, Items(() => new VotiveCandle()), new[] { "little", "candled" })
            { Senses = SensoryProfile.Beautiful, VerbModiMentis = Teach(("examine", "piety"), ("contemplate", "devotion")) }),
    };

    private static Area Common(Func<string, string, string, List<string>, string[], Area> ctor, string name, string ctx,
                               string text, string[] moods, PointOfInterest poi)
    {
        var a = ctor(name, ctx, $"go to the {name.ToLowerInvariant()}", new() { text }, moods);
        a.PointsOfInterest.Add(poi);
        return a;
    }

    private void BuildGreatHalls(Scene scene, Random rng, List<Area> outdoorAreas)
    {
        void Hall(string name, string noun, BuildingOccupancy occupancy, List<NamedNpcArchetype> roster)
        {
            var b = BuildingFactory.Build(new BuildingSpec
            {
                BuildingName = name,
                RoomPrefix   = name,
                Access       = BuildingAccess.Public,
                Occupancy    = occupancy,
                OutsideArea  = _square!,
                BedCount     = roster.Count,
                Material     = RollMaterial(rng),
                FunctionNoun = noun,
            }, rng);
            RegisterBuilding(scene, b);
            _halls.Add((b, roster));
        }

        if (IsBurg)
        {
            var roster = new List<NamedNpcArchetype> { new LordArchetype() };
            for (int i = 0, n = rng.Next(1, 3); i < n; i++) roster.Add(new GuardArchetype());
            Hall("Great House", "longhall", BuildingOccupancy.Communal, roster);
        }
        else if (IsTownlet)
        {
            Hall("Inn", "inn", BuildingOccupancy.Communal, new List<NamedNpcArchetype> { new InnkeeperArchetype() });
            Hall("Merchant's House", "merchant's house", BuildingOccupancy.Individual, new List<NamedNpcArchetype> { new MerchantArchetype() });
        }
        else if (IsFort)
        {
            var roster = new List<NamedNpcArchetype> { new CaptainArchetype() };
            for (int i = 0, n = rng.Next(3, 6); i < n; i++) roster.Add(new GuardArchetype());
            Hall("Barracks", "barracks", BuildingOccupancy.Communal, roster);
        }
    }

    private static Area BuildParadeGround()
    {
        var parade = new ParadeArea(
            displayName: "Parade Ground",
            contextDescription: "on the parade ground",
            transitionDescription: "step out onto the parade ground",
            descriptions: new() { "A square of beaten red earth inside the walls, swept and drilled on every morning" },
            moods: new[] { "hot", "open", "drilled", "watched" }
        );
        parade.PointsOfInterest.Add(new WellPointOfInterest(
            displayName: "Cistern Head",
            descriptions: new() { "A stone cistern head with a chained bucket, the water kept for a siege" },
            items: new() { new ItemElement(new Rope()) },
            moods: new[] { "deep", "guarded" }
        ) { Senses = SensoryProfile.Audible, VerbModiMentis = new Dictionary<string, string> { ["examine"] = "provisioning", ["listen"] = "water_voice" } });
        parade.PointsOfInterest.Add(new BannerPointOfInterest(
            displayName: "Flagstaff",
            descriptions: new() { "A tall flagstaff, the colours on it faded by the sun to a ghost of themselves" },
            moods: new[] { "tall", "faded", "proud" }
        ) { Senses = SensoryProfile.Beautiful, VerbModiMentis = new Dictionary<string, string> { ["examine"] = "heraldry", ["contemplate"] = "fealty" } });
        return parade;
    }

    private static Area BuildRampart()
    {
        var rampart = new RampartArea(
            displayName: "Rampart Walk",
            contextDescription: "on the rampart walk",
            transitionDescription: "climb to the rampart walk",
            descriptions: new() { "A walk along the top of the stone wall, the jungle pressing right up to the ditch below" },
            moods: new[] { "high", "exposed", "watchful", "humid" }
        );
        rampart.PointsOfInterest.Add(new BattlementPointOfInterest(
            displayName: "Embrasure",
            descriptions: new() { "A notch in the parapet looking out over the cleared ground to the trees" },
            moods: new[] { "narrow", "commanding" }
        ) { Senses = SensoryProfile.FullyAlive, VerbModiMentis = new Dictionary<string, string> { ["examine"] = "fortification", ["listen"] = "watchkeeping" } });
        return rampart;
    }

    private void AddWorkshop(
        Scene scene, Random rng, string name, Func<Area> hallBuilder,
        CraftsmanArchetype master, Area outside, string functionNoun, BuildingMaterial? material)
    {
        var building = BuildingFactory.Build(new BuildingSpec
        {
            BuildingName          = name,
            RoomPrefix            = name,
            Access                = BuildingAccess.Public,
            Occupancy             = BuildingOccupancy.Individual,
            OutsideArea           = outside,
            PublicHallBuilder     = hallBuilder,
            BedCount              = 1,
            Material              = material,
            FunctionNoun          = functionNoun,
            ArenaGeneratorFactory = seed => new CorridorGenerator { Seed = seed },
        }, rng);

        RegisterBuilding(scene, building);
        _workshops.Add((building, master));
    }

    private static string Capitalise(string s)
        => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];

    // ── Outdoor area builders ───────────────────────────────────────────────

    private static Area BuildSquare(Random rng)
    {
        var square = new SquareArea(
            displayName: "Square",
            contextDescription: "in the village square",
            transitionDescription: "step into the village square",
            descriptions: new() { "An open dirt square at the heart of the village, foot-traffic crossing every direction" },
            moods: new[] { "open", "noisy", "central", "muddy", "well-trodden" }
        );

        square.PointsOfInterest.Add(new WellPointOfInterest(
            displayName: "Well",
            descriptions: new() { "A stone-rimmed well at the centre of the square, a wooden bucket on its rope" },
            items: new()
            {
                new ItemElement(new Rope()),
            },
            moods: new[] { "central", "stone-rimmed", "deep", "echoing" }
        ) { Senses = SensoryProfile.Audible, VerbModiMentis = new Dictionary<string, string> { ["examine"] = "drainage", ["listen"] = "water_voice" } });

        if (rng.NextDouble() < 0.40)
        {
            square.PointsOfInterest.Add(new StallPointOfInterest(
            displayName: "Market Stall",
                descriptions: new() { "A trestle market-stall set out with goods for sale" },
                items: new()
                {
                    new ItemElement(new Bread()),
                    new ItemElement(new Ale()),
                    new ItemElement(new Cloth()),
                },
                moods: new[] { "bright", "cluttered", "bargain-shouted" }
            ) { Senses = SensoryProfile.FullyAlive, VerbModiMentis = new Dictionary<string, string> { ["examine"] = "bargaining", ["listen"] = "crowd_murmur", ["smell"] = "keen_nose" } });
        }

        // Two fixtures every village of this period had and this one did not: a cross to swear on
        // and a set of stocks to be put in. Both are placed unconditionally — they are what a square
        // IS, and they are also what makes reverence, pilgrimage and severity reachable at all.
        square.PointsOfInterest.Add(new CrossPointOfInterest(
            displayName: "Wayside Cross",
            descriptions: new() { "A weathered stone cross on a stepped base, its carving worn almost smooth" },
            moods: new[] { "worn", "still", "old", "leaned-on" }
        ) { Senses = SensoryProfile.Beautiful, IsNatural = false,
            VerbModiMentis = new Dictionary<string, string> { ["examine"] = "iconography" } });

        square.PointsOfInterest.Add(new StocksPointOfInterest(
            displayName: "Village Stocks",
            descriptions: new() { "A set of oak stocks beside the cross, the leg-holes polished by use" },
            moods: new[] { "grim", "public", "weathered", "waiting" }
        ) { Senses = SensoryProfile.Beautiful,
            VerbModiMentis = new Dictionary<string, string> { ["examine"] = "wear_reading" } });

        return square;
    }

    private static Area BuildCraftRow() => new RowArea(
        displayName: "Craft Row",
        contextDescription: "on the village craft row",
        transitionDescription: "walk down the craft row",
        descriptions: new() { "A rutted lane with workshop doors down both sides, loud with hammering and sawing" },
        moods: new[] { "noisy", "narrow", "busy", "rutted", "smoky" }
    );

    private static Area BuildMarketEnd() => new MarketArea(
        displayName: "Market End",
        contextDescription: "at the market end of the village",
        transitionDescription: "walk down to the market end",
        descriptions: new() { "The working end of the village, where carts are loaded and sacks come and go" },
        moods: new[] { "open", "dusty", "trafficked", "flour-pale" }
    );

    // ── NPC construction ────────────────────────────────────────────────────

    protected override void BuildNpcs(Random rng, int locationId, Scene scene)
    {
        if (_square is null) return;

        // Everywhere a villager might plausibly spend a period that is not their workplace: the open
        // village, and any public hall other than their own.
        var publicHalls = _workshops.Select(w => w.Building.PublicHall).ToList();
        // The outdoor section is whichever one holds the square — its area list is rolled, so it
        // cannot be reconstructed from fields the way a fixed layout could.
        var outdoorAreas = scene.Sections.First(s => s.Areas.Contains(_square)).Areas.ToList();

        var scheduleByWorkshop = new Dictionary<string, List<NpcSchedule>>();

        // ── Masters ─────────────────────────────────────────────────────────
        foreach (var (building, master) in _workshops)
        {
            var elsewhere = outdoorAreas
                .Concat(publicHalls.Where(h => h.Id != building.PublicHall.Id))
                .ToList();

            // A master is out of their own workshop for one or two periods — never none. That is the
            // rule the apprentice exists to serve: with the master always in, nobody would need to
            // cover, and the shop would have no reason to employ anyone.
            var schedule = BuildingSchedule.ForWorker(
                bed:         building.BedAreas.First(),
                workplace:   building.PublicHall,
                elsewhere:   elsewhere,
                rng:         rng,
                awayPeriods: rng.NextDouble() < 0.5 ? 1 : 2);

            TradeAt(SpawnInto(rng, scene, master, building, schedule), building.PublicHall);

            // The master is deliberately absent from the cover list — see StaffPublicHall.
            scheduleByWorkshop[building.Section.DisplayName] = new List<NpcSchedule>();
        }

        // ── Apprentices ─────────────────────────────────────────────────────
        foreach (var (house, workshop, masterTrade) in _houses)
        {
            var archetype = new ApprenticeArchetype { Master = masterTrade };

            var schedule = BuildingSchedule.ForWorker(
                bed:         house.BedAreas.First(),
                workplace:   workshop.PublicHall,
                elsewhere:   outdoorAreas.Concat(new[] { house.PublicHall }).ToList(),
                rng:         rng,
                awayPeriods: 2);

            TradeAt(SpawnInto(rng, scene, archetype, house, schedule), workshop.PublicHall);

            if (scheduleByWorkshop.TryGetValue(workshop.Section.DisplayName, out var staff))
                staff.Add(schedule);
        }

        // ── The great buildings' people ─────────────────────────────────────
        foreach (var (hall, roster) in _halls)
            SpawnCrew(rng, scene, roster, hall.BedAreas, hall.PublicHall, outdoorAreas.Append(hall.PublicHall).ToList(),
                      hall.PublicHall.ContextDescription, new[] { hall.Section });

        if (IsFort)
        {
            TrySpawnShallow(rng, scene, new MastiffArchetype(), outdoorAreas, 0.6);
            TrySpawnShallow(rng, scene, new ParrotArchetype(), outdoorAreas, 0.5);
        }
        else
        {
            TrySpawnShallow(rng, scene, new PigeonArchetype(), outdoorAreas, 0.5);
            TrySpawnShallow(rng, scene, rng.NextDouble() < 0.5 ? new GooseArchetype() : new ChickenArchetype(), outdoorAreas, 0.5);
        }

        // ── Keep every shop counter manned ──────────────────────────────────
        foreach (var (building, _) in _workshops)
        {
            if (scheduleByWorkshop.TryGetValue(building.Section.DisplayName, out var staff))
                BuildingSchedule.StaffPublicHall(building.PublicHall, staff);
        }
    
        // Small life. Every location has some; which and how many is rolled, so two
        // places of the same kind are not the same place.
        SprinkleSmallLife(rng, scene, scene.AllAreas, SmallLife.Settlement, 2, 6);
}

    /// <summary>
    /// Spawns an NPC, gives them the section of the building they live in, and files their schedule.
    /// Owning the section is what makes them the authority there — <c>WitnessSelector</c> and
    /// <c>ThreatSelector</c> both prefer the owner over anyone else present, and until buildings
    /// existed no villager owned anything, so a thief in a workshop faced whoever happened to be
    /// standing nearest.
    /// </summary>
    private NpcEntity SpawnInto(
        Random rng, Scene scene, NamedNpcArchetype archetype, BuildingResult home, NpcSchedule schedule)
    {
        var entity = archetype.Spawn(rng, home.PublicHall.ContextDescription,
            _locationState != null ? _locationState.AffinityFor : null);

        entity.OwnedSectionIds.Add(home.Section.Id.ToString());

        var sceneNpc = new SceneNpc(entity);
        sceneNpc.Register(scene);
        scene.Npcs.Add(sceneNpc);
        scene.NpcSchedules[sceneNpc.Id] = schedule;

        Console.WriteLine($"VillageSceneFactory: Spawned {entity.DisplayName} ({archetype.ArchetypeId}) in {home.Section.DisplayName}");
        return entity;
    }
}
