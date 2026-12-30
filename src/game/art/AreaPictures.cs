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

    // Keyed by the seed, which carries the master seed: a new world draws its own pictures; by the
    // country's cover; and by the surroundings, which a later visit may find changed (a statue broken,
    // a ruin dug out).
    private static readonly Dictionary<(uint Seed, Tod Tod, string Generator, Cover Cover, int Around), Art> _cache = new();
    private static readonly object _lock = new();

    /// <summary>
    /// The picture of <paramref name="area"/> of location <paramref name="locationId"/> at
    /// <paramref name="period"/>, drawn once and kept. <paramref name="generator"/> overrides the
    /// area's own (the get-up's sleeper). <paramref name="scene"/> is the place the area stands in: its
    /// cover (<see cref="Scene.Scene.Cover"/>) and what the area is drawn against
    /// (<see cref="Scene.Scene.AreaSurrounds"/>); null draws it out of any location. Null for an area
    /// kind with no generator — which the audit forbids — or a generator that threw; the scene box
    /// then opens without a picture.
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
        var cover = scene?.Cover ?? Cover.Open;
        var key = (seed, tod, generator.Name, cover, Fingerprint(around));
        lock (_lock)
        {
            if (_cache.TryGetValue(key, out var kept)) return kept;
            try
            {
                var art = generator.Generate(seed, Width, Height, tod, around, cover);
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

    private static readonly Dictionary<(Art Full, int W, int H), Art> _strips = new();

    /// <summary>
    /// A small picture of <paramref name="area"/> for its card on the narration's map,
    /// <paramref name="w"/> by <paramref name="h"/> cells, each cell a 2x2 image written in the
    /// middle dots of a braille character (<see cref="Terminal.MiddleDots"/>) on a ground. It is
    /// the scene box's own picture brought down, not a second one drawn small: the full picture is
    /// read back into light (each glyph's ink in its four quarters, <see cref="Terminal.GlyphInk"/>,
    /// laid between its ground and its ink), its middle band kept, averaged down to twice the
    /// card's cells each way, and every cell given the pattern of dots and the two colours that
    /// keep its four quarters best — the brighter as the dots. Null where <see cref="For"/> is.
    /// </summary>
    public static Art? Strip(Area area, int locationId, TimePeriod period, int w, int h, Scene.Scene? scene = null)
    {
        var full = For(area, locationId, period, null, scene);
        if (full == null) return null;
        lock (_lock)
        {
            if (_strips.TryGetValue((full, w, h), out var kept)) return kept;
            var strip = Reduce(full, w, h);
            _strips[(full, w, h)] = strip;
            return strip;
        }
    }

    /// <summary>How the light read back is lifted: a picture in glyphs is mostly dark ground between thin strokes.</summary>
    private const float StripGamma = 0.62f;

    /// <summary>
    /// <paramref name="full"/> brought down to <paramref name="w"/> by <paramref name="h"/> cells of
    /// braille middle dots, as a card's <see cref="Strip"/> is: read back into light, the band the
    /// proportions leave kept (the whole picture when they are its own), averaged down and fitted
    /// cell by cell. Any picture: a mind's vignette on the Memory tab is one too
    /// (<see cref="MindPictures.Vignette"/>). <paramref name="stretch"/> spreads the light averaged
    /// down over the whole range first (a mind's picture is a lit motif on a dark field, and averaged
    /// it sinks into its field). Pure, so safe from any thread; callers keep the result.
    /// </summary>
    public static Art Reduce(Art full, int w, int h, bool stretch = false)
    {
        // The picture as light, a quarter of a cell to a pixel.
        int rw = 2 * full.W, rh = 2 * full.H;
        var light = new Vector3[rw * rh];
        for (int y = 0; y < full.H; y++)
            for (int x = 0; x < full.W; x++)
            {
                int k = y * full.W + x;
                var fg = Rgb(full.Fg[k]);
                var bg = Rgb(full.Bg[k]);
                var ink = Terminal.GlyphInk.Quarters(full.G[k]);
                for (int q = 0; q < 4; q++)
                    light[(2 * y + q / 2) * rw + 2 * x + q % 2] = bg + (fg - bg) * ink[q];
            }

        // The band kept: the whole width, as high as the card's proportions leave, a little below the middle.
        int pw = 2 * w, ph = 2 * h;
        float band = Math.Min(rh, (float)rw * ph / pw);
        float top = Math.Clamp((rh - band) / 2f + rh / 40f, 0, rh - band);
        var px = new Vector3[pw * ph];
        for (int j = 0; j < ph; j++)
        {
            int y0 = (int)(top + j * band / ph), y1 = Math.Max(y0 + 1, (int)(top + (j + 1) * band / ph));
            for (int i = 0; i < pw; i++)
            {
                int x0 = i * rw / pw, x1 = Math.Max(x0 + 1, (i + 1) * rw / pw);
                var sum = Vector3.Zero;
                int n = 0;
                for (int y = y0; y < y1 && y < rh; y++)
                    for (int x = x0; x < x1 && x < rw; x++) { sum += light[y * rw + x]; n++; }
                px[j * pw + i] = n > 0 ? sum / n : Vector3.Zero;
            }
        }
        if (stretch) Stretch(px);
        for (int k = 0; k < px.Length; k++)
        {
            var c = px[k];
            px[k] = new Vector3(MathF.Pow(c.X, StripGamma), MathF.Pow(c.Y, StripGamma), MathF.Pow(c.Z, StripGamma));
        }
        if (stretch && PaleGround(px) is { } ground) SetOff(px, pw, ph, ground);

        var strip = new Art { W = w, H = h, G = new char[w * h], Fg = new uint[w * h], Bg = new uint[w * h], Caption = full.Caption };
        Span<Vector3> four = stackalloc Vector3[4];
        for (int cy = 0; cy < h; cy++)
            for (int cx = 0; cx < w; cx++)
            {
                for (int q = 0; q < 4; q++) four[q] = px[(2 * cy + q / 2) * pw + 2 * cx + q % 2];
                var (mask, on, off) = Fit(four);
                int k = cy * w + cx;
                strip.G[k] = Terminal.MiddleDots.Of(mask);
                strip.Fg[k] = Pack(on);
                strip.Bg[k] = Pack(off);
            }
        return strip;
    }

    /// <summary>
    /// Spreads the light of <paramref name="px"/> from its darkest few hundredths to its brightest
    /// few thousandths over the whole range (no less than <see cref="StretchMinRange"/> of it), by
    /// luminance: each colour scaled, its hue kept.
    /// </summary>
    private static void Stretch(Vector3[] px)
    {
        var lum = new float[px.Length];
        for (int k = 0; k < px.Length; k++) lum[k] = Luma(px[k]);
        var sorted = (float[])lum.Clone();
        Array.Sort(sorted);
        float lo = sorted[(int)(sorted.Length * StretchLow)];
        float hi = sorted[Math.Min(sorted.Length - 1, (int)(sorted.Length * StretchHigh))];
        float range = Math.Max(hi - lo, StretchMinRange);
        for (int k = 0; k < px.Length; k++)
        {
            float l = lum[k];
            if (l <= 0f) continue;
            float to = Math.Clamp((l - lo) / range, 0f, 1f);
            px[k] = Vector3.ComponentMin(px[k] * (to / l), Vector3.One);
        }
    }

    /// <summary>
    /// The colour of the cloth or paper a small picture is drawn on, when it is pale and takes a good
    /// part of the picture (an iconography's linen, a placard's sheet); null for the lit motif on a dark
    /// field nearly every mind's picture is. The commonest light, and the mean of the cells that have it.
    /// </summary>
    private static Vector3? PaleGround(Vector3[] px)
    {
        const int bins = 20;
        var count = new int[bins];
        foreach (var c in px) count[Math.Min(bins - 1, (int)(Luma(c) * bins))]++;
        int from = (int)(PaleLeast * bins), at = -1, most = 0;
        for (int b = from; b < bins; b++)
        {
            int n = count[b] + count[b - 1] + (b + 1 < bins ? count[b + 1] : 0);
            if (n > most) (at, most) = (b, n);
        }
        if (most < PaleShare * px.Length) return null;
        var sum = Vector3.Zero;
        int of = 0;
        foreach (var c in px)
            if (Math.Abs(Math.Min(bins - 1, (int)(Luma(c) * bins)) - at) <= 1) { sum += c; of++; }
        return sum / of;
    }

    /// <summary>
    /// Sets what is drawn on a pale <paramref name="ground"/> off from it. Stretched, the ground takes the
    /// light and the motif, a little brighter or a little darker, is lost in it. So the ground is laid
    /// at a light of its own — low under a motif brighter than it (wool on linen), middling under a darker
    /// one (ink on paper) — the motif's difference from it is widened, its colour deepened, and a
    /// brighter one is given a dark contour one dot wide.
    /// </summary>
    private static void SetOff(Vector3[] px, int w, int h, Vector3 ground)
    {
        float g = Luma(ground);
        var hue = ground / g;                       // the cloth's own tint, which is no colour of the motif's
        float Tint(Vector3 c, float l) => (c - hue * l).Length;

        // Which of the two it is, by the motif's coloured dots: a dark one that has no colour (a tree, the
        // frayed edge of the cloth) says nothing, as both have some.
        int coloured = 0, lighter = 0;
        float top = g + 0.05f;
        foreach (var c in px)
        {
            float l = Luma(c);
            if (l < g * 0.45f || Tint(c, l) <= SetOffTint) continue;
            coloured++;
            if (l > g * 0.93f) lighter++;
            top = MathF.Max(top, l);
        }
        bool brighter = 2 * lighter > coloured;
        float laid = brighter ? GroundUnderLight : GroundUnderDark;

        var motif = new bool[px.Length];
        for (int k = 0; k < px.Length; k++)
        {
            float l = Luma(px[k]);
            if (l < g * 0.45f) continue;            // off the cloth, or its frayed edge
            motif[k] = Tint(px[k], l) > SetOffTint || !brighter && l < g * SetOffDark;
        }

        // A thin part (a banner's pole, a leg of the dividers) is half cloth in every dot, and faint: a sign
        // takes in the fainter dots that touch it, and no others, or the weave would be taken for one.
        var reach = new Queue<int>(Enumerable.Range(0, px.Length).Where(k => motif[k]));
        while (reach.TryDequeue(out int at))
            for (int y = Math.Max(0, at / w - 1); y <= Math.Min(h - 1, at / w + 1); y++)
                for (int x = Math.Max(0, at % w - 1); x <= Math.Min(w - 1, at % w + 1); x++)
                {
                    int k = y * w + x;
                    float l = Luma(px[k]);
                    if (motif[k] || l < g * 0.45f || Tint(px[k], l) <= SetOffFaint) continue;
                    motif[k] = true;
                    reach.Enqueue(k);
                }

        var to = new Vector3[px.Length];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int k = y * w + x;
                float l = Luma(px[k]);
                float light = l >= g ? laid + MathF.Pow((l - g) / (top - g), 1.2f) * (brighter ? 0.95f - laid : 0.1f)
                                     : laid * MathF.Pow(l / g, brighter ? 4f : 5f);
                if (brighter ? motif[k] : l >= g * 0.45f && l < g * 0.93f)
                {
                    var c = px[k] - hue * l;        // what is the motif's own of its colour
                    var deep = hue * l * 0.8f + c * (brighter ? SetOffDeepen : 2 * SetOffDeepen);
                    deep = Vector3.ComponentMax(deep, Vector3.Zero);
                    bool gold = c.Z < 0;
                    // Stretched to white a colour loses its first part, and deepened from there gold goes green.
                    if (gold) deep.X = MathF.Max(deep.X, deep.Y * 1.06f);
                    float d = MathF.Max(0.01f, Luma(deep));
                    if (brighter)
                    {
                        // The fainter the dot, the more of it is cloth, contour or a hollow of the sign (a
                        // skull's eye, an arch's opening): lit as a whole one, it would fill them.
                        float whole = Math.Clamp((Tint(px[k], l) - SetOffFaint) / (SetOffTint - SetOffFaint), 0f, 1f);
                        float least = laid * SetOffContour + (laid + (gold ? 0.1f : 0.25f) - laid * SetOffContour) * whole;
                        // Gold is brighter than the cloth and purple a little darker: under that, a hollow.
                        float own = gold ? g : g * 0.88f;
                        if (l < own) least *= MathF.Pow(l / own, 5f);
                        light = whole < 1f ? least : MathF.Max(light, least);
                    }
                    deep *= light / d;
                    float over = MathF.Max(deep.X, MathF.Max(deep.Y, deep.Z));
                    to[k] = over > 1f ? deep / over : deep;
                    continue;
                }
                bool beside = false;
                for (int dy = -1; dy <= 1 && !beside; dy++)
                    for (int dx = -1; dx <= 1 && !beside; dx++)
                        beside = x + dx >= 0 && x + dx < w && y + dy >= 0 && y + dy < h && motif[(y + dy) * w + x + dx];
                to[k] = hue * (light * (beside && brighter ? SetOffContour : 1f));
            }
        Array.Copy(to, px, px.Length);
    }

    /// <summary>What <see cref="PaleGround"/> calls pale, and how much of the picture it must take.</summary>
    private const float PaleLeast = 0.6f, PaleShare = 0.35f;

    /// <summary>The light a pale ground is laid at, under a motif brighter than it and under a darker one.</summary>
    private const float GroundUnderLight = 0.26f, GroundUnderDark = 0.62f;

    /// <summary>How far in colour a dot beside the motif is still of it (<see cref="SetOff"/>).</summary>
    private const float SetOffFaint = 0.045f;

    /// <summary>How far in colour, or how much darker, a dot is no longer the ground; how much its colour is
    /// deepened; how much of the ground's light is left in the contour.</summary>
    private const float SetOffTint = 0.1f, SetOffDark = 0.82f, SetOffDeepen = 1.8f, SetOffContour = 0.15f;

    /// <summary>The share of a picture <see cref="Stretch"/> takes for its black, and for its white.</summary>
    private const float StretchLow = 0.03f, StretchHigh = 0.995f;

    /// <summary>
    /// The narrowest range <see cref="Stretch"/> spreads over the whole: a picture all of one dim
    /// field is lifted no more than two and a half times, and keeps its motif above it.
    /// </summary>
    private const float StretchMinRange = 0.4f;

    /// <summary>The dots (bit q for quarter q) and the two colours that keep four quarters best: the dots the brighter.</summary>
    private static (int Mask, Vector3 On, Vector3 Off) Fit(ReadOnlySpan<Vector3> four)
    {
        float best = float.MaxValue;
        int mask = 15;
        Vector3 on = Vector3.Zero, off = Vector3.Zero;
        for (int k = 1; k < 16; k++)
        {
            Vector3 a = Vector3.Zero, z = Vector3.Zero;
            int na = 0, nz = 0;
            for (int q = 0; q < 4; q++)
                if ((k >> q & 1) != 0) { a += four[q]; na++; } else { z += four[q]; nz++; }
            a /= na;
            z = nz > 0 ? z / nz : a;
            float err = 0;
            for (int q = 0; q < 4; q++) err += ((k >> q & 1) != 0 ? four[q] - a : four[q] - z).LengthSquared;
            if (err < best) { best = err; mask = k; on = a; off = z; }
        }
        if (mask != 15 && Luma(on) < Luma(off)) (mask, on, off) = (15 - mask, off, on);
        return (mask, on, off);
    }

    private static float Luma(Vector3 c) => 0.299f * c.X + 0.587f * c.Y + 0.114f * c.Z;

    private static Vector3 Rgb(uint rgb) => new(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);

    private static uint Pack(Vector3 c)
        => ((uint)Math.Clamp(c.X * 255 + 0.5f, 0, 255) << 16) | ((uint)Math.Clamp(c.Y * 255 + 0.5f, 0, 255) << 8) | (uint)Math.Clamp(c.Z * 255 + 0.5f, 0, 255);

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
                MonolithPointOfInterest => Feature.Statue | Feature.Monolith,
                StatuePointOfInterest or BronzePointOfInterest or MarblePointOfInterest => Feature.Statue,
                StelePointOfInterest or PetroglyphPointOfInterest => Feature.Inscription,
                AnvilPointOfInterest or ForgeHearthPointOfInterest => Feature.Anvil,
                HearthPointOfInterest or OvenPointOfInterest or KilnPointOfInterest => Feature.Hearth,
                FirePointOfInterest or BrazierPointOfInterest => Feature.Fire,
                GravePointOfInterest or TombPointOfInterest or OssuaryPointOfInterest => Feature.Grave,
                AltarPointOfInterest or OfferingTablePointOfInterest => Feature.Altar,
                BannerPointOfInterest => Feature.Banner,
                PoolPointOfInterest or PuddlePointOfInterest => Feature.Pool,
                ChestPointOfInterest or CratePointOfInterest or StrongboxPointOfInterest => Feature.Chest,
                RubblePointOfInterest => Feature.Rubble,
                TreePointOfInterest => Feature.Tree,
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
