using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.Narrative;
using Cathedral.Game.Scene;
using Cathedral.Game.Scene.Building;
using OpenTK.Mathematics;

namespace Cathedral.Game.AreaArt;

/// <summary>
/// The picture of an area at an hour: which generator draws each kind of area, the seed a place is
/// drawn from, the light an hour is drawn in, and the pictures already drawn.
///
/// <para><b>The kind is the type</b>, as everywhere: one explicit entry per <see cref="Area"/>
/// subclass, never a lookup by name. <c>--area-art-audit</c> fails any concrete area kind with no
/// entry here, and draws every generator at every light. This file lives outside
/// <c>src/game/art/area/</c> because <c>tools/area_art</c> compiles that folder alone, without the
/// game's area types.</para>
///
/// <para><b>One area is one picture.</b> The seed comes from the location and the area's
/// <see cref="Element.StableKey"/>, so a place looks the same on every visit and in every run of
/// the same world, and only the hour relights it.</para>
/// </summary>
public static class AreaPictures
{
    /// <summary>
    /// The room a scene picture takes on the terminal, in the terminal's cells: 80x40, or what
    /// <c>--area-art-size</c> asks for (a trial of another size). Set once at startup, before any
    /// picture is drawn and cached.
    /// </summary>
    public static int CellsW { get; set; } = 80;
    public static int CellsH { get; set; } = 40;

    /// <summary>
    /// Picture cells to a terminal cell, each way. 2, the default, draws a picture twice as wide and
    /// high as its room, in the half cells of the terminal's fine layer (<see cref="PictureCells"/>);
    /// 1 (<c>--area-art-coarse</c>) draws it in the terminal's own cells, as pictures were first drawn.
    /// </summary>
    public static int Scale { get; set; } = 2;

    /// <summary>Width and height of a scene picture in its own cells: the room times the scale, 160x80.</summary>
    public static int Width => CellsW * Scale;
    public static int Height => CellsH * Scale;

    /// <summary>Every concrete area kind, and what draws it.</summary>
    public static readonly IReadOnlyDictionary<Type, AreaArtGenerator> Generators = new Dictionary<Type, AreaArtGenerator>
    {
        // The base class: only the test location builds one, and its scripts want a picture to read.
        [typeof(Area)] = new MeadowArt(),
        [typeof(WaterfallArea)] = new WaterfallArt(),
        [typeof(ShielingArea)] = new ShielingArt(),
        [typeof(ColArea)] = new ColArt(),
        [typeof(CouloirArea)] = new CouloirArt(),
        [typeof(EyrieArea)] = new EyrieArt(),
        [typeof(CleftArea)] = new CleftArt(),
        [typeof(FalseSummitArea)] = new FalseSummitArt(),
        [typeof(BivouacArea)] = new BivouacArt(),
        [typeof(OverhangArea)] = new OverhangArt(),
        [typeof(SinkholeArea)] = new SinkholeArt(),
        [typeof(ColonyArea)] = new ColonyArt(),
        [typeof(FlowstoneArea)] = new FlowstoneArt(),
        [typeof(RiverArea)] = new RiverArt(),
        [typeof(ChasmArea)] = new ChasmArt(),
        [typeof(PitArea)] = new PitArt(),
        [typeof(ShingleArea)] = new ShingleArt(),
        [typeof(SaltmarshArea)] = new SaltmarshArt(),
        [typeof(MudflatArea)] = new MudflatArt(),
        [typeof(SeaCaveArea)] = new SeaCaveArt(),
        [typeof(IsletArea)] = new IsletArt(),
        [typeof(RookeryArea)] = new RookeryArt(),
        [typeof(CarrArea)] = new CarrArt(),
        [typeof(PondArea)] = new PondArt(),
        [typeof(RavineArea)] = new RavineArt(),
        [typeof(WellspringArea)] = new WellspringArt(),
        [typeof(CoppiceArea)] = new CoppiceArt(),
        [typeof(HollowayArea)] = new HollowayArt(),
        [typeof(WaterMeadowArea)] = new WaterMeadowArt(),
        [typeof(FordArea)] = new FordArt(),
        [typeof(OxbowArea)] = new OxbowArt(),
        [typeof(BarrowArea)] = new BarrowArt(),
        [typeof(HengeArea)] = new HengeArt(),
        [typeof(FenArea)] = new FenArt(),
        [typeof(CommonArea)] = new CommonArt(),
        [typeof(InselbergArea)] = new InselbergArt(),
        [typeof(YardangArea)] = new YardangArt(),
        [typeof(WallowArea)] = new WallowArt(),
        [typeof(LickArea)] = new LickArt(),
        [typeof(RiverwoodArea)] = new RiverwoodArt(),
        [typeof(TermitaryArea)] = new TermitaryArt(),
        [typeof(SandbarArea)] = new SandbarArt(),
        [typeof(CenoteArea)] = new CenoteArt(),
        [typeof(AmphitheatreArea)] = new AmphitheatreArt(),
        [typeof(BadlandsArea)] = new BadlandsArt(),
        [typeof(BrashArea)] = new BrashArt(),
        [typeof(IcefootArea)] = new IcefootArt(),
        [typeof(HauloutArea)] = new HauloutArt(),
        [typeof(LakeArea)] = new LakeArt(),
        [typeof(NeveArea)] = new NeveArt(),
        [typeof(SnoutArea)] = new SnoutArt(),
        [typeof(OutwashArea)] = new OutwashArt(),
        [typeof(RunoutArea)] = new RunoutArt(),
        [typeof(MuskegArea)] = new MuskegArt(),
        [typeof(FrostfieldArea)] = new FrostfieldArt(),
        [typeof(DuneArea)] = new DuneArt(),
        [typeof(RegArea)] = new RegArt(),
        [typeof(PanArea)] = new PanArt(),
        [typeof(WadiArea)] = new WadiArt(),
        [typeof(OasisArea)] = new OasisArt(),
        [typeof(SavannaArea)] = new SavannaArt(),
        [typeof(ThornbrushArea)] = new ThornbrushArt(),
        [typeof(KopjeArea)] = new KopjeArt(),
        [typeof(WaterholeArea)] = new WaterholeArt(),
        [typeof(TablelandArea)] = new TablelandArt(),
        [typeof(BurnArea)] = new BurnArt(),
        [typeof(UnderstoreyArea)] = new UnderstoreyArt(),
        [typeof(GapArea)] = new GapArt(),
        [typeof(RiverbankArea)] = new RiverbankArt(),
        [typeof(MangroveArea)] = new MangroveArt(),
        [typeof(SwampArea)] = new SwampArt(),
        [typeof(RuinArea)] = new RuinArt(),
        [typeof(RimArea)] = new RimArt(),
        [typeof(WashArea)] = new WashArt(),
        [typeof(SlotArea)] = new SlotArt(),
        [typeof(MesaArea)] = new MesaArt(),
        [typeof(SeepArea)] = new SeepArt(),
        [typeof(FloeArea)] = new FloeArt(),
        [typeof(HummockArea)] = new HummockArt(),
        [typeof(LeadArea)] = new LeadArt(),
        [typeof(BergArea)] = new BergArt(),
        [typeof(PolynyaArea)] = new PolynyaArt(),
        [typeof(CrevasseArea)] = new CrevasseArt(),
        [typeof(IcefallArea)] = new IcefallArt(),
        [typeof(MoraineArea)] = new MoraineArt(),
        [typeof(NunatakArea)] = new NunatakArt(),
        [typeof(GrottoArea)] = new GrottoArt(),
        [typeof(SnowpackArea)] = new SnowpackArt(),
        [typeof(DriftArea)] = new DriftArt(),
        [typeof(CorniceArea)] = new CorniceArt(),
        [typeof(ChuteArea)] = new ChuteArt(),
        [typeof(KrummholzArea)] = new KrummholzArt(),
        [typeof(TarnArea)] = new TarnArt(),
        [typeof(TundraArea)] = new TundraArt(),
        [typeof(TussockArea)] = new TussockArt(),
        [typeof(PingoArea)] = new PingoArt(),
        [typeof(ThawArea)] = new ThawArt(),
        [typeof(BarrensArea)] = new BarrensArt(),
        [typeof(EskerArea)] = new EskerArt(),
        [typeof(GatehouseArea)] = new GatehouseArt(),
        [typeof(CorridorArea)] = new CorridorArt(),
        [typeof(RefectoryArea)] = new RefectoryArt(),
        [typeof(BathhouseArea)] = new BathhouseArt(),
        [typeof(LatrineArea)] = new LatrineArt(),
        [typeof(CellArea)] = new CellArt(),
        [typeof(ChapelArea)] = new ChapelArt(),
        [typeof(LibraryArea)] = new LibraryArt(),
        [typeof(ScriptoriumArea)] = new ScriptoriumArt(),
        [typeof(ArmouryArea)] = new ArmouryArt(),
        [typeof(GuardroomArea)] = new GuardroomArt(),
        [typeof(InfirmaryArea)] = new InfirmaryArt(),
        [typeof(CellarArea)] = new CellarArt(),
        [typeof(CryptArea)] = new CryptArt(),
        [typeof(TreasuryArea)] = new TreasuryArt(),
        [typeof(SolarArea)] = new SolarArt(),
        [typeof(ClassroomArea)] = new ClassroomArt(),
        [typeof(BrewhouseArea)] = new BrewhouseArt(),
        [typeof(LaundryArea)] = new LaundryArt(),
        [typeof(DungeonArea)] = new DungeonArt(),
        [typeof(BattlementsArea)] = new BattlementsArt(),
        [typeof(CloisterArea)] = new CloisterArt(),
        [typeof(SanctumArea)] = new SanctumArt(),
        [typeof(CountinghouseArea)] = new CountinghouseArt(),
        [typeof(GatefrontArea)] = new GatefrontArt(),
        [typeof(WallfootArea)] = new WallfootArt(),
        [typeof(ChanceryArea)] = new ChanceryArt(),
        [typeof(SculleryArea)] = new SculleryArt(),
        [typeof(WardrobeArea)] = new WardrobeArt(),
        [typeof(ArchiveArea)] = new ArchiveArt(),
        [typeof(ObservatoryArea)] = new ObservatoryArt(),
        [typeof(LectureArea)] = new LectureArt(),
        [typeof(StreetArea)] = new StreetArt(),
        [typeof(AlleyArea)] = new AlleyArt(),
        [typeof(QuayArea)] = new QuayArt(),
        [typeof(DockArea)] = new DockArt(),
        [typeof(ShipyardArea)] = new ShipyardArt(),
        [typeof(GatewayArea)] = new GatewayArt(),
        [typeof(RopewalkArea)] = new RopewalkArt(),
        [typeof(FishmarketArea)] = new FishmarketArt(),
        [typeof(StripArea)] = new StripArt(),
        [typeof(ThreshingArea)] = new ThreshingArt(),
        [typeof(BarnArea)] = new BarnArt(),
        [typeof(TerraceArea)] = new TerraceArt(),
        [typeof(PaddyArea)] = new PaddyArt(),
        [typeof(PlantationArea)] = new PlantationArt(),
        [typeof(VineyardArea)] = new VineyardArt(),
        [typeof(PressArea)] = new PressArt(),
        [typeof(DryingArea)] = new DryingArt(),
        [typeof(PackingArea)] = new PackingArt(),
        [typeof(DitchsideArea)] = new DitchsideArt(),
        [typeof(HedgebankArea)] = new HedgebankArt(),
        [typeof(WindbreakArea)] = new WindbreakArt(),
        [typeof(CellarwayArea)] = new CellarwayArt(),
        [typeof(SpawnroomArea)] = new SpawnroomArt(),
        [typeof(ForcingArea)] = new ForcingArt(),
        [typeof(TeahouseArea)] = new TeahouseArt(),
        [typeof(CanalArea)] = new CanalArt(),
        [typeof(SeedbedArea)] = new SeedbedArt(),
        [typeof(PaddockArea)] = new PaddockArt(),
        [typeof(ByreArea)] = new ByreArt(),
        [typeof(FoldArea)] = new FoldArt(),
        [typeof(WarrenArea)] = new WarrenArt(),
        [typeof(CorralArea)] = new CorralArt(),
        [typeof(DairyArea)] = new DairyArt(),
        [typeof(ShearingArea)] = new ShearingArt(),
        [typeof(LambingArea)] = new LambingArt(),
        [typeof(TackroomArea)] = new TackroomArt(),
        [typeof(TroughArea)] = new TroughArt(),
        [typeof(FodderArea)] = new FodderArt(),
        [typeof(RampartArea)] = new RampartArt(),
        [typeof(ParadeArea)] = new ParadeArt(),
        [typeof(OutworksArea)] = new OutworksArt(),
        [typeof(CobbleryArea)] = new CobbleryArt(),
        [typeof(TailoryArea)] = new TailoryArt(),
        [typeof(ChandleryArea)] = new ChandleryArt(),
        [typeof(ButcheryArea)] = new ButcheryArt(),
        [typeof(TanneryArea)] = new TanneryArt(),
        [typeof(PotteryArea)] = new PotteryArt(),
        [typeof(DispensaryArea)] = new DispensaryArt(),
        [typeof(BarbershopArea)] = new BarbershopArt(),
        [typeof(AlcoveArea)] = new AlcoveArt(),
        [typeof(AlehouseArea)] = new AlehouseArt(),
        [typeof(BakeryArea)] = new BakeryArt(),
        [typeof(BasinArea)] = new BasinArt(),
        [typeof(BeachArea)] = new BeachArt(),
        [typeof(BogArea)] = new BogArt(),
        [typeof(BoulderArea)] = new BoulderArt(),
        [typeof(ChamberArea)] = new ChamberArt(),
        [typeof(ClearingArea)] = new ClearingArt(),
        [typeof(CliffArea)] = new CliffArt(),
        [typeof(CoopArea)] = new CoopArt(),
        [typeof(CourtyardArea)] = new CourtyardArt(),
        [typeof(CragArea)] = new CragArt(),
        [typeof(CropArea)] = new CropArt(),
        [typeof(CrownArea)] = new CrownArt(),
        [typeof(DeadwoodArea)] = new DeadwoodArt(),
        [typeof(DenArea)] = new DenArt(),
        [typeof(DitchArea)] = new DitchArt(),
        [typeof(EntranceArea)] = new EntranceArt(),
        [typeof(EstuaryArea)] = new EstuaryArt(),
        [typeof(ExposedArea)] = new ExposedArt(),
        [typeof(ForestArea)] = new ForestArt(),
        [typeof(ForgeArea)] = new ForgeArt(),
        [typeof(GardenArea)] = new GardenArt(),
        [typeof(GorgeArea)] = new GorgeArt(),
        [typeof(GrasslandArea)] = new GrasslandArt(),
        [typeof(GreenArea)] = new GreenArt(),
        [typeof(GroundArea)] = new GroundArt(),
        [typeof(GroveArea)] = new GroveArt(),
        [typeof(GullyArea)] = new GullyArt(),
        [typeof(HallArea)] = new HallArt(),
        [typeof(HeathArea)] = new HeathArt(),
        [typeof(HedgerowArea)] = new HedgerowArt(),
        [typeof(HerbArea)] = new HerbArt(),
        [typeof(HillArea)] = new HillArt(),
        [typeof(IceArea)] = new IceArt(),
        [typeof(LaneArea)] = new LaneArt(),
        [typeof(LedgeArea)] = new LedgeArt(),
        [typeof(MarketArea)] = new MarketArt(),
        [typeof(MeadowArea)] = new MeadowArt(),
        [typeof(MemoryArea)] = new MemoryArt(),
        [typeof(MillArea)] = new MillArt(),
        [typeof(OrchardArea)] = new OrchardArt(),
        [typeof(PenArea)] = new PenArt(),
        [typeof(PigstyArea)] = new PigstyArt(),
        [typeof(PlateauArea)] = new PlateauArt(),
        [typeof(PoolArea)] = new PoolArt(),
        [typeof(RidgeArea)] = new RidgeArt(),
        [typeof(RockArea)] = new RockArt(),
        [typeof(RoofArea)] = new RoofArt(),
        [typeof(RoomArea)] = new DwellingRoomArt(),
        [typeof(RowArea)] = new RowArt(),
        [typeof(ScreeArea)] = new ScreeArt(),
        [typeof(SeamArea)] = new SeamArt(),
        [typeof(ShaftArea)] = new ShaftArt(),
        [typeof(ShedArea)] = new ShedArt(),
        [typeof(ShoreArea)] = new ShoreArt(),
        [typeof(SlopeArea)] = new SlopeArt(),
        [typeof(SquareArea)] = new SquareArt(),
        [typeof(StreamArea)] = new StreamArt(),
        [typeof(SummitArea)] = new SummitArt(),
        [typeof(ThicketArea)] = new ThicketArt(),
        [typeof(TreeArea)] = new TreeArt(),
        [typeof(TunnelArea)] = new TunnelArt(),
        [typeof(ValleyArea)] = new ValleyArt(),
        [typeof(VegetableArea)] = new VegetableArt(),
        [typeof(WalkArea)] = new WalkArt(),
        [typeof(WatersideArea)] = new WatersideArt(),
        [typeof(WorkshopArea)] = new WorkshopArt(),
        [typeof(YardArea)] = new YardArt(),
        [typeof(BedroomArea)] = new BedroomArt(),
        [typeof(DormitoryArea)] = new DormitoryArt(),
        [typeof(KitchenArea)] = new KitchenArt(),
        [typeof(PantryArea)] = new PantryArt(),
        [typeof(StoreArea)] = new StoreArt(),
        [typeof(LandingArea)] = new LandingArt(),
        [typeof(LoftArea)] = new LoftArt(),
        [typeof(CanopyArea)] = new CanopyArt(),
        [typeof(HeadlandArea)] = new HeadlandArt(),
        [typeof(GalleryArea)] = new GalleryArt(),
    };

    /// <summary>The get-up opens on the sleeper under the tree, not on the tree alone.</summary>
    public static readonly AreaArtGenerator Sleeper = new SleeperArt();

    /// <summary>The light an hour is drawn in: morning, noon and afternoon are all day.</summary>
    public static Tod TodOf(TimePeriod period) => period switch
    {
        TimePeriod.Dawn => Tod.Dawn,
        TimePeriod.Evening => Tod.Dusk,
        TimePeriod.Night => Tod.Night,
        _ => Tod.Day,
    };

    // Keyed by the seed, which carries the master seed: a new world draws its own pictures; and by
    // the surroundings, which a later visit may find changed (a statue broken, a ruin dug out).
    private static readonly Dictionary<(uint Seed, Tod Tod, string Generator, int Around), Art> _cache = new();
    private static readonly object _lock = new();

    /// <summary>
    /// The picture of <paramref name="area"/> of location <paramref name="locationId"/> at
    /// <paramref name="period"/>, drawn once and kept. <paramref name="generator"/> overrides the
    /// area's own (the get-up's sleeper). Null for an area kind with no generator — which the audit
    /// forbids — or a generator that threw; the scene box then opens without a picture.
    /// </summary>
    public static Art? For(Area area, int locationId, TimePeriod period, AreaArtGenerator? generator = null, Scene.Scene? scene = null)
    {
        generator ??= Generators.TryGetValue(area.GetType(), out var own) ? own : null;
        if (generator == null)
        {
            Console.Error.WriteLine($"[area-art] no generator for {area.GetType().Name}");
            return null;
        }
        var tod = TodOf(period);
        string place = area.StableKey.Length > 0 ? area.StableKey : area.DisplayName;
        uint seed = unchecked((uint)GameRng.DerivedSeed($"area-art|{locationId}|{place}"));
        var around = generator == Sleeper ? Surround.None
                   : scene == null ? Surround.None
                   : scene.AreaSurrounds.TryGetValue(area.Id, out var own2) ? own2 : scene.Surround;
        var key = (seed, tod, generator.Name, Fingerprint(around));
        lock (_lock)
        {
            if (_cache.TryGetValue(key, out var kept)) return kept;
            try
            {
                var art = generator.Generate(seed, Width, Height, tod, around);
                _cache[key] = art;
                return art;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[area-art] {generator.Name} failed: {ex.Message}");
                return null;
            }
        }
    }

    private static int Fingerprint(Surround s) => HashCode.Combine(
        HashCode.Combine(s.Terrain, s.Landmark, s.Was, s.Near, s.Within, s.Sea),
        HashCode.Combine(s.Features, s.Sibling, s.Siblings, s.Salt));

    // ── What a picture is drawn against ─────────────────────────────────────

    /// <summary>
    /// Every area's <see cref="Surround"/>: the location's (<see cref="Scene.Scene.Surround"/>) with what
    /// is particular to the area. Called once, by <see cref="SceneFactory"/>, as the last step of a build.
    /// <paramref name="landmark"/> is the sections that are the landmark (null: every interior section;
    /// empty: the landmark is the whole place).
    /// </summary>
    public static Dictionary<Guid, Surround> Describe(Scene.Scene scene, int locationId, List<Section>? landmark)
    {
        var place = scene.Surround;
        var areas = scene.AllAreas;
        var near = NearnessOf(scene, areas, place.Landmark, landmark);
        uint salt = unchecked((uint)GameRng.DerivedSeed($"area-art-salt|{locationId}"));
        var counts = areas.GroupBy(a => a.GetType()).ToDictionary(g => g.Key, g => g.Count());
        var seen = new Dictionary<Type, int>();
        var result = new Dictionary<Guid, Surround>();
        foreach (var area in areas)
        {
            var t = area.GetType();
            seen.TryGetValue(t, out int sibling);
            seen[t] = sibling + 1;
            result[area.Id] = new Surround
            {
                Terrain = place.Terrain,
                Landmark = place.Landmark,
                Was = place.Was,
                Sea = place.Sea,
                Near = near.TryGetValue(area.Id, out float n) ? n : 0f,
                Features = FeaturesOf(area),
                Sibling = sibling,
                Siblings = counts[t],
                Salt = salt,
            };
        }
        return result;
    }

    /// <summary>
    /// How near the landmark stands to each outdoor area: 1 where an area gives on it, a third less
    /// for each way between, never under 0.3 (it is the location's own, and in sight from all of it).
    /// A landmark that is the whole place is at 0.55 everywhere.
    /// </summary>
    private static Dictionary<Guid, float> NearnessOf(Scene.Scene scene, List<Area> areas, Landmark landmark, List<Section>? sections)
    {
        var near = new Dictionary<Guid, float>();
        if (landmark == Landmark.None) return near;
        var outdoor = scene.Sections.Where(s => !s.IsInterior).SelectMany(s => s.Areas).ToList();
        if (sections is { Count: 0 })
        {
            foreach (var a in outdoor) near[a.Id] = 0.55f;
            return near;
        }
        var sources = (sections ?? scene.Sections.Where(s => s.IsInterior).ToList()).SelectMany(s => s.Areas).Select(a => a.Id).ToHashSet();
        if (sources.Count == 0)
        {
            foreach (var a in outdoor) near[a.Id] = 0.55f;
            return near;
        }
        // Ways both ways round: the graph is kept from each side, but a door may be listed from one.
        var adj = new Dictionary<Guid, HashSet<Guid>>();
        void Join(Guid from, Guid to)
        {
            (adj.TryGetValue(from, out var a) ? a : adj[from] = new()).Add(to);
            (adj.TryGetValue(to, out var b) ? b : adj[to] = new()).Add(from);
        }
        foreach (var (from, tos) in scene.AreaGraph)
            foreach (var to in tos) Join(from, to);
        // A door, a stair, a climb: a connector joins its two areas whether or not the plain graph has
        // the edge. Not a view: the battlements look down on every ground, and are near none of them.
        foreach (var c in areas.SelectMany(a => a.PointsOfInterest).OfType<ConnectorPointOfInterest>())
            if (c is not LandscapePointOfInterest && c.AreaA != null && c.AreaB != null) Join(c.AreaA.Id, c.AreaB.Id);
        var dist = sources.ToDictionary(id => id, _ => 0);
        var queue = new Queue<Guid>(sources);
        while (queue.Count > 0)
        {
            var id = queue.Dequeue();
            if (!adj.TryGetValue(id, out var next)) continue;
            foreach (var n in next)
                if (!dist.ContainsKey(n)) { dist[n] = dist[id] + 1; queue.Enqueue(n); }
        }
        foreach (var a in outdoor)
            near[a.Id] = dist.TryGetValue(a.Id, out int d) ? MathF.Max(0.3f, MathF.Pow(0.67f, Math.Max(0, d - 1))) : 0.3f;
        return near;
    }

    /// <summary>What stands in an area, read off its points of interest by type.</summary>
    private static Feature FeaturesOf(Area area)
    {
        var f = Feature.None;
        foreach (var poi in area.PointsOfInterest)
            f |= poi switch
            {
                WellPointOfInterest or CisternPointOfInterest or FountainPointOfInterest => Feature.Well,
                StatuePointOfInterest or MonolithPointOfInterest => Feature.Statue,
                StelePointOfInterest or PetroglyphPointOfInterest => Feature.Inscription,
                AnvilPointOfInterest or ForgeHearthPointOfInterest => Feature.Anvil,
                HearthPointOfInterest or OvenPointOfInterest or KilnPointOfInterest => Feature.Hearth,
                FirePointOfInterest or BrazierPointOfInterest => Feature.Fire,
                GravePointOfInterest or TombPointOfInterest or OssuaryPointOfInterest => Feature.Grave,
                AltarPointOfInterest => Feature.Altar,
                ShrinePointOfInterest => Feature.Shrine,
                BannerPointOfInterest => Feature.Banner,
                PoolPointOfInterest or PuddlePointOfInterest => Feature.Pool,
                ChestPointOfInterest or CratePointOfInterest or StrongboxPointOfInterest => Feature.Chest,
                RubblePointOfInterest => Feature.Rubble,
                TreePointOfInterest => Feature.Tree,
                CrossPointOfInterest => Feature.Cross,
                StallPointOfInterest => Feature.Stall,
                HullPointOfInterest => Feature.Boat,
                BonesPointOfInterest => Feature.Bones,
                CairnPointOfInterest => Feature.Cairn,
                StonesPointOfInterest or BoulderPointOfInterest or RockPointOfInterest => Feature.Stone,
                PostPointOfInterest or DummyPointOfInterest => Feature.Post,
                TroughPointOfInterest or MangerPointOfInterest => Feature.Trough,
                HivePointOfInterest => Feature.Hive,
                HerbPointOfInterest or SagePointOfInterest => Feature.Herbs,
                BattlementPointOfInterest => Feature.Battlement,
                DoorPointOfInterest => Feature.Door,
                StairPointOfInterest => Feature.Stair,
                WaterCrossingPointOfInterest => Feature.Crossing,
                _ => Feature.None,
            };
        return f;
    }

    /// <summary>A packed 0xRRGGBB colour of a picture, as the terminal draws it.</summary>
    public static Vector4 ToColor(uint rgb)
        => new(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
}
