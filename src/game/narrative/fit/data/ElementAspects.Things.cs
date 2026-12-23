namespace Cathedral.Game.Narrative.Fit;

using Cathedral.Game.Scene;
using static Cathedral.Game.Narrative.Fit.Aspect;

public static partial class ElementAspects
{
    static partial void FillThings(ProfileTable<Element> t)
    {
        t.Add<AnvilPointOfInterest>((Metal, 3), (Craft, 3), (Fire, 1));
        t.Add<BarrelPointOfInterest>((Stores, 3), (Drink, 2), (Wood, 1));
        t.Add<BedrollPointOfInterest>((Stillness, 3), (Home, 2), (Cloth, 1));
        t.Add<BeetrootPointOfInterest>((Farming, 3), (Food, 2), (Plants, 2));
        t.Add<BellPointOfInterest>((Sound, 3), (Sacred, 2), (Metal, 1));              // the one bell built is a monastery's, hung to be heard
        t.Add<BellowsPointOfInterest>((Fire, 3), (Craft, 2), (Metal, 1));             // the forge's
        t.Add<BenchPointOfInterest>((Stillness, 3), (Home, 2));
        t.Add<BlockPointOfInterest>((Craft, 3), (Food, 2));                           // a chopping block: the butcher's two times in three, once a laundry's beating stone
        t.Add<BoulderPointOfInterest>((Stone, 3), (Earth, 1));                        // half-buried in the ground it lies on
        t.Add<BreadPointOfInterest>((Food, 3), (Stores, 1));                          // a shelf of loaves
        t.Add<BushPointOfInterest>((Plants, 3), (Food, 2));                           // berry bushes for the most part; a thorn or a hedge now and then
        t.Add<CabbagePointOfInterest>((Farming, 3), (Food, 2), (Plants, 2));
        t.Add<CairnPointOfInterest>((Stone, 3), (Passage, 2), (Past, 1));             // a mark left by those who passed
        t.Add<CandlePointOfInterest>((Fire, 3), (Home, 2));
        t.Add<CarrotPointOfInterest>((Farming, 3), (Food, 2), (Plants, 2));
        t.Add<ChamomilePointOfInterest>((Plants, 3), (Remedy, 2), (Scent, 1), (Beauty, 1)); // the herb's row, and a flower
        t.Add<ChestPointOfInterest>((Stores, 3), (Home, 2), (Wealth, 1));
        t.Add<ChurnPointOfInterest>((Food, 3), (Livestock, 2), (Craft, 1));
        t.Add<ClothPointOfInterest>((Cloth, 3), (Trade, 1));                          // finished bolts, the weaver's and the draper's wares
        t.Add<CoalPointOfInterest>((Fire, 3), (Stone, 1));                            // fuel first; a seam in the rock as often as a heap
        t.Add<CradlePointOfInterest>((Home, 3), (Care, 2));
        t.Add<CrevicePointOfInterest>((Stone, 3), (Dark, 2));
        t.Add<CropPointOfInterest>((Farming, 3), (Plants, 2), (Food, 1));             // a standing row of grain
        t.Add<CrossPointOfInterest>((Sacred, 3), (Stone, 1), (Passage, 1));           // a wayside cross
        t.Add<DeadfallPointOfInterest>((Trees, 3), (Wood, 2));
        t.Add<DitchPointOfInterest>((Water, 3), (Earth, 2), (Farming, 1));
        t.Add<DriftwoodPointOfInterest>((Wood, 3), (Sea, 3));
        t.Add<FirePointOfInterest>((Fire, 3), (Craft, 1));                            // a work camp's fire pit, a bloomery
        t.Add<FirewoodPointOfInterest>((Wood, 3), (Fire, 2), (Stores, 1));
        t.Add<FlaxPointOfInterest>((Cloth, 3), (Farming, 1));                         // fibre from the field
        t.Add<FlourPointOfInterest>((Food, 3), (Stores, 2), (Farming, 1));
        t.Add<FlowerPointOfInterest>((Plants, 3), (Beauty, 2), (Scent, 1));
        t.Add<FramePointOfInterest>((Craft, 3), (Hide, 1), (Cloth, 1));               // a trade's stretching frame: the tanner's, the fuller's tenter, once a fish-drier's
        t.Add<GrainPointOfInterest>((Farming, 3), (Stores, 2), (Food, 1));            // sacks of it
        t.Add<GravePointOfInterest>((Death, 3), (Earth, 2), (Sacred, 1));
        t.Add<HayPointOfInterest>((Livestock, 3), (Farming, 2));                      // fodder, and a harvest
        t.Add<HearthPointOfInterest>((Fire, 3), (Home, 2), (Food, 1));
        t.Add<HerbPointOfInterest>((Plants, 3), (Remedy, 2), (Scent, 1));
        t.Add<HivePointOfInterest>((Vermin, 3), (Food, 2), (Livestock, 1));           // a swarm, its honey, and kept in skeps two times in three
        t.Add<HollowPointOfInterest>((Stone, 3), (Stillness, 2), (Beasts, 1));        // a sheltered niche: a place to lie up, and as often some animal's larder
        t.Add<HoopPointOfInterest>((Metal, 3), (Craft, 2));                           // the cooper's iron hoops
        t.Add<IcePointOfInterest>((Ice, 3), (Beauty, 1), (Water, 1));                 // wind-carved, glittering; a tarn frozen over
        t.Add<KelpPointOfInterest>((Sea, 3), (Plants, 2));
        t.Add<LambPointOfInterest>((Livestock, 3), (Care, 2));                        // the pen of the season's young
        t.Add<LanternPointOfInterest>((Fire, 3), (Dark, 2));                          // hung in a mine, a cave, a cellar
        t.Add<LeekPointOfInterest>((Farming, 3), (Food, 2), (Plants, 2));
        t.Add<LichenPointOfInterest>((Fungi, 3), (Stone, 1));
        t.Add<LightPointOfInterest>((Fire, 3), (Home, 2));                            // a rush light
        t.Add<LogPointOfInterest>((Wood, 3), (Trees, 2));
        t.Add<LoomPointOfInterest>((Cloth, 3), (Craft, 3), (Mechanism, 1));
        t.Add<MarkerPointOfInterest>((Stone, 3), (Passage, 1), (Past, 1));            // a boundary stone
        t.Add<MatPointOfInterest>((Home, 3), (Cloth, 1));                             // woven rushes by the door
        t.Add<MiddenPointOfInterest>((Rot, 3), (Vermin, 1));
        t.Add<MillstonePointOfInterest>((Mechanism, 3), (Stone, 2), (Food, 1));
        t.Add<MintPointOfInterest>((Plants, 3), (Scent, 2), (Remedy, 1));
        t.Add<MortarPointOfInterest>((Craft, 3), (Remedy, 2), (Food, 1));             // the apothecary's and the kitchen's grinding
        t.Add<MossPointOfInterest>((Plants, 3), (Earth, 1));                          // a bank turf is cut from
        t.Add<MudPointOfInterest>((Earth, 3), (Water, 2));
        t.Add<MugPointOfInterest>((Drink, 3), (Stores, 1));                           // a rack of mugs
        t.Add<MushroomPointOfInterest>((Fungi, 3), (Food, 1));
        t.Add<NestPointOfInterest>((Birds, 3), (Food, 1));                            // eggs in nearly every one
        t.Add<NetPointOfInterest>((Fish, 3), (Cloth, 2), (Hunt, 1));                  // cordage made for catching
        t.Add<OnionPointOfInterest>((Farming, 3), (Food, 2), (Plants, 2));
        t.Add<OrePointOfInterest>((Metal, 3), (Stone, 2));
        t.Add<OvenPointOfInterest>((Food, 3), (Fire, 3), (Craft, 1));                 // the baker's
        t.Add<PailPointOfInterest>((Food, 3), (Livestock, 2), (Stores, 1));           // a pail of milk
        t.Add<PalletPointOfInterest>((Stillness, 3), (Home, 3));                      // a bed
        t.Add<ParsnipPointOfInterest>((Farming, 3), (Food, 2), (Plants, 2));
        t.Add<PeaPointOfInterest>((Farming, 3), (Food, 2), (Plants, 2));
        t.Add<PegPointOfInterest>((Home, 3), (Cloth, 2), (Stores, 1));                // clothes and livery hung on them; once the house keys
        t.Add<PoolPointOfInterest>((Water, 3), (Fish, 1));
        t.Add<PostPointOfInterest>((Livestock, 3), (Care, 1));                        // a post beasts are tied to: shearing, snubbing; once a quintain
        t.Add<PotPointOfInterest>((Rot, 3), (Home, 2), (Body, 1));                    // a chamber pot, a garderobe
        t.Add<PsalterPointOfInterest>((Letters, 3), (Sacred, 3));
        t.Add<RackPointOfInterest>((Craft, 3), (Stores, 2));                          // where a trade hangs its goods to dry and keeps its tools
        t.Add<RadishPointOfInterest>((Farming, 3), (Food, 2), (Plants, 2));
        t.Add<ReedPointOfInterest>((Plants, 3), (Water, 2));
        t.Add<RockPointOfInterest>((Stone, 3), (Height, 1));                          // an outcrop, a face, a ridge more often than a pavement
        t.Add<RoostPointOfInterest>((Birds, 3), (Dark, 1), (Rot, 1));                 // a bat roost, a dovecote's holes: winged, dim and rank
        t.Add<RubblePointOfInterest>((Stone, 3), (Past, 2), (Architecture, 1));       // fallen masonry of old places two times in three
        t.Add<SackPointOfInterest>((Stores, 3), (Trade, 1));                          // a place's yield tied and marked to go
        t.Add<SagePointOfInterest>((Plants, 3), (Remedy, 2), (Scent, 1));
        t.Add<ScarecrowPointOfInterest>((Farming, 3), (Birds, 2));
        t.Add<ShavingPointOfInterest>((Wood, 3), (Craft, 1));                         // the workshop's waste
        t.Add<ShelfPointOfInterest>((Stores, 3), (Craft, 1), (Home, 1));              // half a trade's shelves, half a household's
        t.Add<StallPointOfInterest>((Trade, 3), (Folk, 1), (Food, 1));
        t.Add<StavePointOfInterest>((Wood, 3), (Craft, 2));
        t.Add<StocksPointOfInterest>((Rule, 3), (Folk, 1), (Wood, 1));
        t.Add<StoolPointOfInterest>((Sacred, 3), (Stillness, 2), (Home, 1));          // the only stool built is a kneeling stool for prayer
        t.Add<StreamPointOfInterest>((Water, 3), (Earth, 1));                         // running water and its bank
        t.Add<StumpPointOfInterest>((Trees, 3), (Wood, 2));
        t.Add<TablePointOfInterest>((Home, 3), (Food, 2), (Folk, 1));
        t.Add<ThymePointOfInterest>((Plants, 3), (Remedy, 2), (Scent, 2));
        t.Add<TollPointOfInterest>((Measure, 3), (Rule, 2), (Wealth, 1));             // the miller's toll board and its coin-dish
        t.Add<ToolPointOfInterest>((Craft, 3), (Stores, 1));                          // a rack, a corner, a cache of tools
        t.Add<TreePointOfInterest>((Trees, 3), (Wood, 1), (Food, 1));                 // timber to fell; half of them bear fruit or nuts
        t.Add<TroughPointOfInterest>((Livestock, 3), (Water, 2));
        t.Add<TurnipPointOfInterest>((Farming, 3), (Food, 2), (Plants, 2));
        t.Add<UndergrowthPointOfInterest>((Plants, 3), (Trees, 1));
        t.Add<WashstandPointOfInterest>((Body, 3), (Home, 2), (Water, 1));
        t.Add<WellPointOfInterest>((Water, 3), (Mechanism, 1), (Dark, 1));            // a shaft into the dark, a windlass or a sweep over it
        t.Add<WheelPointOfInterest>((Mechanism, 3), (Water, 2));                      // a water wheel working the mine's pumps
        t.Add<WillowPointOfInterest>((Trees, 3), (Water, 2));
        t.Add<WoodPointOfInterest>((Wood, 3), (Stores, 1), (Craft, 1));               // seasoned planks stacked in the workshop
        t.Add<WoolPointOfInterest>((Cloth, 3), (Livestock, 1));                       // fibre from the flock
        t.Add<WorkbenchPointOfInterest>((Craft, 3), (Wood, 2));
        t.Add<WormwoodPointOfInterest>((Plants, 3), (Remedy, 3), (Scent, 1));         // a physic herb and nothing else
    }
}
