namespace Cathedral.Game.Narrative.Fit;

using Cathedral.Game.Scene;
using static Cathedral.Game.Narrative.Fit.Aspect;

public static partial class ElementAspects
{
    static partial void FillSettledThings(ProfileTable<Element> t)
    {
        // ── crafting stations: each told from the next by its matter and its use ──────────────
        t.Add<CarvingBenchPointOfInterest>((Craft, 3), (Deftness, 2), (Death, 1));      // bone and horn: Death is the one aspect that names bones
        t.Add<CuttingTablePointOfInterest>((Cloth, 3), (Craft, 3), (Measure, 1));       // cloth measured, chalked, cut and sewn
        t.Add<ForgeHearthPointOfInterest>((Fire, 3), (Metal, 3), (Craft, 2));           // the fire-pot where ore becomes bar iron
        t.Add<GoldsmithsBenchPointOfInterest>((Craft, 3), (Metal, 2), (Wealth, 2), (Deftness, 1));
        t.Add<LeatherBenchPointOfInterest>((Hide, 3), (Craft, 3), (Deftness, 1));
        t.Add<MasonsBankerPointOfInterest>((Stone, 3), (Craft, 3), (Architecture, 1));  // where a building's stones are dressed
        t.Add<PottersWheelPointOfInterest>((Craft, 3), (Earth, 2), (Mechanism, 2));     // clay is Earth's
        t.Add<SpinningWheelPointOfInterest>((Cloth, 3), (Craft, 2), (Mechanism, 2));
        t.Add<TallowVatPointOfInterest>((Craft, 3), (Fire, 2), (Rot, 1));               // fat rendered over a hearth into candles, and it reeks
        t.Add<TanningPitPointOfInterest>((Hide, 3), (Craft, 2), (Rot, 2));              // hides soaking in reeking liquor
        t.Add<WritingDeskPointOfInterest>((Letters, 3), (Craft, 2), (Hide, 1));         // parchment is its matter

        // ── the settled country ──────────────────────────────────────────────────────────────
        t.Add<OfferingTablePointOfInterest>((Sacred, 3), (Beauty, 1), (Stone, 1));
        t.Add<ArmourstandPointOfInterest>((War, 3), (Metal, 2), (Stores, 1));           // mail and helms on pegs
        t.Add<AwningPointOfInterest>((Trade, 3), (Cloth, 2), (Folk, 1));                // a shopfront or street stall under its canvas
        t.Add<BannerPointOfInterest>((Noble, 3), (Cloth, 2), (War, 1));                 // a device, a holder's colours, a trophy of war
        t.Add<BasinPointOfInterest>((Water, 3), (Home, 2), (Rot, 1));                   // wash tubs and scullery sinks, grey with scum
        t.Add<BasketPointOfInterest>((Stores, 3), (Farming, 2), (Forage, 1));           // pickers' baskets at the row's end
        t.Add<BathtubPointOfInterest>((Body, 3), (Water, 3), (Home, 1));
        t.Add<BattlementPointOfInterest>((War, 3), (Architecture, 2), (Height, 2), (Sight, 1));
        t.Add<BollardPointOfInterest>((Sea, 3), (Metal, 2));                            // iron mooring posts on the quay
        t.Add<BookcasePointOfInterest>((Letters, 3), (Stores, 2), (Past, 1));
        t.Add<BrandingPointOfInterest>((Livestock, 3), (Fire, 3), (Metal, 1));          // a pit of embers with the irons across it
        t.Add<BrazierPointOfInterest>((Fire, 3), (Home, 1), (Metal, 1));
        t.Add<BunkPointOfInterest>((Stillness, 3), (War, 2), (Home, 1));                // the watch's bunks
        t.Add<CagePointOfInterest>((Rule, 3), (Metal, 2), (Mechanism, 1));              // the iron grille of a gaol cell
        t.Add<CanePointOfInterest>((Farming, 3), (Plants, 2), (Food, 1));               // a stand of sugarcane
        t.Add<CenserPointOfInterest>((Sacred, 3), (Fire, 2), (Scent, 1));
        t.Add<ChainPointOfInterest>((Rule, 3), (Metal, 3));                             // chains and cuffs bolted to a gaol wall
        t.Add<ChalkboardPointOfInterest>((Letters, 3), (Measure, 2), (Inquiry, 1));     // a master's board of figures and declensions
        t.Add<ChurnstandPointOfInterest>((Food, 3), (Livestock, 2), (Craft, 1));        // a butter churn
        t.Add<CisternPointOfInterest>((Water, 3), (Stores, 2), (Stone, 1));
        t.Add<ClampPointOfInterest>((Stores, 3), (Farming, 2), (Earth, 2));             // a root clamp: the crop heaped under straw and earth
        t.Add<CoilPointOfInterest>((Cloth, 3), (Sea, 2), (Craft, 1));                   // new rope coiled at the harbour's ropewalk
        t.Add<CoopPointOfInterest>((Livestock, 3), (Birds, 2));
        t.Add<CotPointOfInterest>((Remedy, 3), (Stillness, 2), (Body, 1));              // the infirmary's sick beds
        t.Add<CottonbollPointOfInterest>((Farming, 3), (Plants, 2), (Cloth, 2));
        t.Add<CounterPointOfInterest>((Trade, 3), (Measure, 1), (Wealth, 1));           // where wares and duties are weighed and paid
        t.Add<CranePointOfInterest>((Mechanism, 3), (Sea, 2), (Might, 2));              // a dock's treadwheel crane
        t.Add<CratePointOfInterest>((Stores, 3), (Trade, 2), (Wood, 1));
        t.Add<DeskPointOfInterest>((Letters, 3), (Measure, 1), (Rule, 1));              // reading and copying desks, a reckoning table, a seal press
        t.Add<DrysheafPointOfInterest>((Farming, 3), (Food, 2));                        // sheaves dried and waiting for the flail
        t.Add<FleecePointOfInterest>((Cloth, 3), (Livestock, 2), (Trade, 1));           // rolled and stacked for the wool-buyer
        t.Add<FontPointOfInterest>((Sacred, 3), (Water, 2), (Stone, 1));
        t.Add<FountainPointOfInterest>((Water, 3), (Beauty, 2), (Folk, 1));
        t.Add<FurrowPointOfInterest>((Farming, 3), (Earth, 2), (Plants, 1), (Food, 1)); // a row of cabbages, roots, onions
        t.Add<GallowsPointOfInterest>((Rule, 3), (Death, 3), (Outcast, 1));
        t.Add<HarnessPointOfInterest>((Hide, 3), (Livestock, 3), (Metal, 1));           // bridles and halters on pegs, shoes and hoof pick beside
        t.Add<HopbinePointOfInterest>((Farming, 3), (Plants, 2), (Drink, 2));
        t.Add<HullPointOfInterest>((Sea, 3), (Wood, 2), (Craft, 1));                    // half planked on the slip, or stove in on the rocks
        t.Add<HutchPointOfInterest>((Livestock, 3), (Care, 1), (Food, 1));              // rabbits kept for the pot, a doe and her kits
        t.Add<LadderPointOfInterest>((Height, 3), (Farming, 2), (Agility, 1));          // an orchard's picking ladder
        t.Add<LecternPointOfInterest>((Letters, 3), (Sacred, 2));                       // the refectory's reading desk
        t.Add<LedgerPointOfInterest>((Letters, 3), (Measure, 3), (Wealth, 1));
        t.Add<MangerPointOfInterest>((Livestock, 3), (Farming, 1), (Care, 1));          // hay set out for the stock to pull at
        t.Add<MapPointOfInterest>((Letters, 3), (Passage, 2), (Sea, 2));                // sea charts pricked with routes
        t.Add<MushroombedPointOfInterest>((Fungi, 3), (Farming, 3), (Dark, 1), (Rot, 1));
        t.Add<OrreryPointOfInterest>((Mechanism, 3), (Sky, 3), (Measure, 1));
        t.Add<OssuaryPointOfInterest>((Death, 3), (Past, 2), (Sacred, 1));
        t.Add<PalmPointOfInterest>((Farming, 3), (Trees, 2), (Food, 2));                // coconut palm and banana plant, in ranks
        t.Add<PenPointOfInterest>((Livestock, 3), (Care, 1));                           // hurdles for the flock, a lambing pen
        t.Add<PilloryPointOfInterest>((Rule, 3), (Folk, 2), (Rot, 1));                  // shame before the crowd, and what the crowd throws
        t.Add<PressPointOfInterest>((Mechanism, 3), (Farming, 2), (Drink, 2));          // the press-house's beam press, not a book press
        t.Add<ReliquaryPointOfInterest>((Sacred, 3), (Wealth, 2), (Death, 2));          // gilded, a saint's bone inside
        t.Add<SaddlePointOfInterest>((Hide, 3), (Livestock, 2), (Passage, 1));
        t.Add<SeedlingPointOfInterest>((Farming, 3), (Water, 2), (Plants, 2));          // rice shoots standing in the paddy
        t.Add<SheafPointOfInterest>((Farming, 3), (Food, 1), (Stores, 1));              // bound and stacked
        t.Add<ShearsPointOfInterest>((Craft, 3), (Livestock, 2), (Cloth, 1), (Metal, 1)); // a bench of wool shears by the whetstone
        t.Add<SignboardPointOfInterest>((Letters, 3), (Trade, 2));                      // painted shop signs over the doors
        t.Add<SluicePointOfInterest>((Water, 3), (Mechanism, 2), (Farming, 2));         // the gate that floods or holds a paddy
        t.Add<CurtainPointOfInterest>((Cloth, 3), (Home, 1), (Secret, 1));
        t.Add<StookPointOfInterest>((Farming, 3), (Food, 1), (Sky, 1));                 // sheaves stood up in the field to dry in the weather
        t.Add<StrongboxPointOfInterest>((Wealth, 3), (Mechanism, 2), (Secret, 2));
        // The art (ArtPoiKinds): the medium's row; what each piece shows adds its subject (SubjectAspects).
        t.Add<FrescoPointOfInterest>((Beauty, 3), (Architecture, 1), (Past, 2));
        t.Add<PaintingPointOfInterest>((Beauty, 3), (Wealth, 1), (Past, 2));
        t.Add<MarblePointOfInterest>((Beauty, 3), (Stone, 2), (Past, 2));
        t.Add<TapestryPointOfInterest>((Beauty, 3), (Cloth, 2), (Past, 2));
        t.Add<PrintPointOfInterest>((Trade, 3), (Beauty, 2), (Letters, 1), (Past, 1));
        t.Add<DrawingPointOfInterest>((Beauty, 3), (Letters, 2), (Past, 1));
        t.Add<WindowGlassPointOfInterest>((Beauty, 3), (Sacred, 2), (Sky, 1));
        t.Add<BronzePointOfInterest>((Beauty, 3), (Metal, 2), (Past, 2));
        t.Add<StatuePointOfInterest>((Stone, 3), (Beauty, 2), (Past, 2));
        t.Add<MosaicPointOfInterest>((Beauty, 3), (Stone, 1), (Past, 2));
        t.Add<ReliefPointOfInterest>((Stone, 3), (Beauty, 2), (Past, 2), (Architecture, 1));
        t.Add<AltarPointOfInterest>((Sacred, 3), (Beauty, 2), (Stone, 1), (Past, 2));  // raised in the open to something a faith remembers
        t.Add<TeaPointOfInterest>((Farming, 3), (Drink, 2), (Plants, 2), (Scent, 1));   // a tea bush
        t.Add<TelescopePointOfInterest>((Sky, 3), (Sight, 2), (Mechanism, 2));
        t.Add<ThronePointOfInterest>((Noble, 3), (Rule, 3), (Beauty, 1));
        t.Add<TombPointOfInterest>((Death, 3), (Stone, 2), (Past, 2));
        t.Add<TrellisPointOfInterest>((Farming, 3), (Plants, 2), (Food, 2));            // peas, beans and tomatoes on their sticks
        t.Add<VatPointOfInterest>((Drink, 3), (Stores, 2), (Craft, 1));                 // a mash tun, a settling vat; tanning and tallow have their own rows
        t.Add<VinePointOfInterest>((Farming, 3), (Drink, 2), (Plants, 1), (Food, 1));
        t.Add<WeaponrackPointOfInterest>((War, 3), (Stores, 2), (Metal, 1));
    }
}
