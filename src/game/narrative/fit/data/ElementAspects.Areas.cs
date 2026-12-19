namespace Cathedral.Game.Narrative.Fit;

using Cathedral.Game.Scene;
using static Cathedral.Game.Narrative.Fit.Aspect;

public static partial class ElementAspects
{
    static partial void FillAreas(ProfileTable<Element> t)
    {
        t.Add<AlcoveArea>((Stone, 3), (Dark, 2), (Secret, 1));                  // a recess off a cave or a canyon wall, hidden
        t.Add<AlehouseArea>((Drink, 3), (Folk, 2), (Mirth, 1));                 // the one manner of speaking a place may carry: it is what the place is for
        t.Add<BakeryArea>((Food, 3), (Fire, 2), (Craft, 2));
        t.Add<BasinArea>((Ice, 3), (Height, 1), (Stone, 1));                    // both are snow bowls under a peak, not a washing basin
        t.Add<BeachArea>((Sea, 3), (Earth, 2), (Sky, 1));
        t.Add<BedroomArea>((Home, 3), (Stillness, 2), (Stores, 1));             // a pallet and a chest
        t.Add<BogArea>((Water, 3), (Earth, 2), (Plants, 2), (Danger, 1));
        t.Add<BoulderArea>((Stone, 3), (Waste, 1));
        t.Add<CanopyArea>((Trees, 3), (Height, 3));                             // a fork high in a great tree, among the leaves
        t.Add<ChamberArea>((Dark, 3), (Stone, 2), (Architecture, 1), (Past, 1)); // cave hall, barrow, ossuary, temple room; the edifice's bedchamber is the odd one
        t.Add<ClearingArea>((Trees, 3), (Sky, 2), (Plants, 1));
        t.Add<CliffArea>((Height, 3), (Stone, 2), (Danger, 1), (Sea, 1));       // two of the three are sea cliffs
        t.Add<CoopArea>((Livestock, 3), (Birds, 2), (Food, 1));
        t.Add<CourtyardArea>((Architecture, 3), (Folk, 2));                     // a yard walled by buildings where people wait and meet
        t.Add<CragArea>((Stone, 3), (Height, 3), (Danger, 1));
        t.Add<CropArea>((Farming, 3), (Plants, 2), (Earth, 1));
        t.Add<CrownArea>((Trees, 3), (Height, 3), (Sky, 1));                    // above the roof of the wood, open to the sun
        t.Add<DeadwoodArea>((Trees, 3), (Rot, 2), (Fungi, 2), (Wood, 1));
        t.Add<DenArea>((Beasts, 3), (Danger, 2), (Dark, 1));
        t.Add<DitchArea>((Water, 3), (War, 2), (Earth, 1), (Rot, 1));           // only ever a moat: stagnant water under a wall
        t.Add<DormitoryArea>((Home, 3), (Stillness, 2), (Folk, 1));
        t.Add<EntranceArea>((Stone, 3), (Dark, 2), (Passage, 2));               // a cave mouth: the way in
        t.Add<EstuaryArea>((Sea, 3), (Water, 2), (Earth, 2));
        t.Add<ExposedArea>((Sky, 3), (Height, 2), (Stone, 1));                  // no factory builds it; read as open high ground in the wind
        t.Add<ForestArea>((Trees, 3), (Wood, 1), (Beasts, 1));
        t.Add<ForgeArea>((Craft, 3), (Metal, 3), (Fire, 2));
        t.Add<GalleryArea>((Dark, 3), (Stone, 2), (Height, 1));                 // a worked-out level above a mine, not a hall of pictures
        t.Add<GardenArea>((Plants, 3), (Farming, 2), (Food, 1));
        t.Add<GorgeArea>((Stone, 3), (Water, 2));
        t.Add<GrasslandArea>((Plants, 3), (Sky, 2), (Livestock, 1));
        t.Add<GreenArea>((Plants, 3), (Folk, 2), (Death, 1));                   // a settlement's common grass; three of its five uses are graveyards
        t.Add<GroundArea>((Death, 3), (Earth, 3));                              // only ever the new graves of a burial field
        t.Add<GroveArea>((Trees, 3), (Sacred, 1), (Farming, 1));                // a stand of old trees, hung with ribbons or planted in rows
        t.Add<GullyArea>((Stone, 3), (Height, 3), (Danger, 2));
        t.Add<HallArea>((Folk, 3), (Home, 2), (Trade, 1), (Architecture, 1));   // the room for callers, where business is done
        t.Add<HeadlandArea>((Height, 3), (Sea, 2), (Sky, 1));
        t.Add<HeathArea>((Plants, 3), (Waste, 2), (Sky, 1));
        t.Add<HedgerowArea>((Plants, 3), (Trees, 1), (Farming, 1));
        t.Add<HerbArea>((Plants, 3), (Remedy, 2), (Farming, 2), (Scent, 1));
        t.Add<HillArea>((Plants, 3), (Height, 2), (Sky, 2));                    // a gentle rise of grass, grouped with the grasslands
        t.Add<IceArea>((Ice, 3), (Waste, 1), (Danger, 1));
        t.Add<KitchenArea>((Food, 3), (Fire, 2), (Home, 2));
        t.Add<LandingArea>((Passage, 3), (Home, 2), (Architecture, 1));         // the head of the stairs: a way and nothing else
        t.Add<LaneArea>((Passage, 3), (Folk, 2), (Earth, 1));
        t.Add<LedgeArea>((Height, 3), (Stone, 3), (Sky, 1));
        t.Add<LoftArea>((Stores, 3), (Height, 2), (Farming, 1));                // hay, straw and apples under the rafters
        t.Add<MarketArea>((Trade, 3), (Folk, 2), (Stores, 1));
        t.Add<MeadowArea>((Plants, 3), (Scent, 1), (Farming, 1));
        t.Add<MemoryArea>((Past, 3), (Play, 2), (Uncanny, 1));                  // the childhood remembered, half dream
        t.Add<MillArea>((Mechanism, 3), (Craft, 2), (Food, 2));
        t.Add<OrchardArea>((Trees, 3), (Farming, 3), (Food, 1));
        t.Add<PantryArea>((Stores, 3), (Food, 3), (Home, 1));
        t.Add<PenArea>((Livestock, 3), (Earth, 1), (Rot, 1));
        t.Add<PigstyArea>((Livestock, 3), (Earth, 2), (Rot, 2));
        t.Add<PlateauArea>((Height, 3), (Stone, 2), (Sky, 2), (Waste, 1));
        t.Add<PoolArea>((Water, 3), (Stone, 1));
        t.Add<RidgeArea>((Height, 3), (Stone, 2), (Danger, 2), (Sky, 1));
        t.Add<RockArea>((Stone, 3), (Metal, 1));                                // no factory builds it; the test rock is a bare face with an ore seam
        t.Add<RoofArea>((Height, 3), (Architecture, 2), (Sky, 1));
        t.Add<RoomArea>((Home, 3), (Architecture, 1));                          // no factory builds it; a plain room of a dwelling
        t.Add<RowArea>((Passage, 3), (Craft, 2), (Folk, 2));                    // a lane of workshop doors
        t.Add<ScreeArea>((Stone, 3), (Height, 2), (Danger, 2));
        t.Add<SeamArea>((Stone, 3), (Dark, 2), (Metal, 2));                     // coal or ore in the wall of a working
        t.Add<ShaftArea>((Dark, 3), (Stone, 2), (Passage, 1), (Height, 1));     // a cut way into the rock, level or straight down
        t.Add<ShedArea>((Stores, 3), (Craft, 2));
        t.Add<ShoreArea>((Sea, 3), (Stone, 2), (Fish, 1));
        t.Add<SlopeArea>((Trees, 3), (Earth, 1), (Height, 1));                  // both are in the forest: a wooded hillside, a ride through coppice
        t.Add<SquareArea>((Folk, 3), (Trade, 2), (Passage, 1));
        t.Add<StoreArea>((Stores, 3), (Food, 1), (Dark, 1));
        t.Add<StreamArea>((Water, 3), (Sound, 1), (Stone, 1));
        t.Add<SummitArea>((Height, 3), (Stone, 2), (Sky, 2));
        t.Add<ThicketArea>((Plants, 3), (Trees, 1), (Beasts, 1));
        t.Add<TreeArea>((Trees, 3), (Waste, 2), (Stillness, 1));                // the lone tree on the grey plain where the body rests
        t.Add<TunnelArea>((Dark, 3), (Passage, 2), (Stone, 2));
        t.Add<ValleyArea>((Plants, 3), (Earth, 1), (Water, 1));
        t.Add<VegetableArea>((Farming, 3), (Food, 2), (Plants, 2));
        t.Add<WalkArea>((Passage, 3), (Sacred, 2), (Death, 1));                 // every one leads to a church, a shrine or a tomb
        t.Add<WatersideArea>((Water, 3), (Passage, 2), (Trees, 1));             // a track along the stream, one of a village's ways
        t.Add<WorkshopArea>((Craft, 3), (Wood, 1), (Trade, 1));
        t.Add<YardArea>((Earth, 3), (Stores, 2), (Craft, 1));                   // beaten ground where stacks, ore, dung and firewood are heaped
    }
}
