namespace Cathedral.Game.Narrative.Fit;

using Cathedral.Game.Scene;
using static Cathedral.Game.Narrative.Fit.Aspect;

public static partial class ElementAspects
{
    static partial void FillSettledAreas(ProfileTable<Element> t)
    {
        t.Add<AlleyArea>((Passage, 3), (Outcast, 2), (Dark, 2));
        t.Add<ArchiveArea>((Letters, 3), (Past, 2), (Stores, 2));               // a muniment room: chests of rolled charters
        t.Add<ArmouryArea>((War, 3), (Metal, 2), (Stores, 2));
        t.Add<BarnArea>((Farming, 3), (Stores, 3), (Craft, 1));                 // the crop in sacks and a clamp, the farm's tools on the wall
        t.Add<BathhouseArea>((Body, 3), (Water, 3), (Fire, 1));
        t.Add<BattlementsArea>((War, 3), (Height, 3), (Sight, 2));              // the wall-walk, "the country spread below"
        t.Add<BrewhouseArea>((Drink, 3), (Craft, 2), (Fire, 1));
        t.Add<ByreArea>((Livestock, 3), (Care, 2), (Home, 1));                  // stalls and manger; in a house, the beasts' end of it
        t.Add<CanalArea>((Water, 3), (Farming, 2), (Mechanism, 1));             // irrigation, a sluice at its head
        t.Add<CellArea>((Home, 3), (Stillness, 2), (Sacred, 1));                // a religious's sleeping cell, not a gaol's: that is the dungeon
        t.Add<CellarArea>((Stores, 3), (Drink, 2), (Dark, 2));
        t.Add<CellarwayArea>((Passage, 3), (Dark, 3), (Farming, 1));            // the steps down to the growing cellar
        t.Add<ChanceryArea>((Letters, 3), (Rule, 2));
        t.Add<ChapelArea>((Sacred, 3), (Beauty, 1), (Architecture, 1));
        t.Add<ClassroomArea>((Letters, 3), (Inquiry, 2), (Measure, 1));
        t.Add<CloisterArea>((Sacred, 3), (Stillness, 2), (Architecture, 2));
        t.Add<CorralArea>((Livestock, 3), (Earth, 1), (Might, 1));              // pounded dust, a snubbing post: where stock is roped and branded
        t.Add<CorridorArea>((Passage, 3), (Architecture, 2));
        t.Add<CountinghouseArea>((Measure, 3), (Wealth, 2), (Letters, 2));
        t.Add<CryptArea>((Death, 3), (Dark, 2), (Sacred, 2));
        t.Add<DairyArea>((Food, 3), (Livestock, 2), (Craft, 1));
        t.Add<DitchsideArea>((Water, 3), (Earth, 2), (Farming, 1), (Plants, 1)); // a field's drainage ditch, reeds in it
        t.Add<DockArea>((Sea, 3), (Stores, 2), (Mechanism, 1), (Might, 1));     // cargo swung ashore on a treadwheel crane
        t.Add<DryingArea>((Farming, 3), (Craft, 2), (Sky, 1));                  // the crop on racks and mats in the open air
        t.Add<DungeonArea>((Rule, 3), (Dark, 3), (Rot, 1));
        t.Add<FishmarketArea>((Fish, 3), (Trade, 3), (Folk, 1));
        t.Add<FodderArea>((Livestock, 3), (Stores, 3), (Height, 1));            // a hay loft
        t.Add<FoldArea>((Livestock, 3), (Care, 1), (Cloth, 1));                 // a sheepfold: the flock penned, wool on the hurdles
        t.Add<ForcingArea>((Farming, 3), (Dark, 3), (Plants, 1));               // roots forced pale in beds of sand, underground
        t.Add<GatefrontArea>((Passage, 3), (War, 2), (Architecture, 1));        // drawbridge and gate of a stronghold, from outside
        t.Add<GatehouseArea>((Passage, 3), (Architecture, 2), (Rule, 1));       // a great building's entrance hall, where callers are looked over; a barbican
        t.Add<GatewayArea>((Passage, 3), (Rule, 2), (Architecture, 1));         // the town gate and its toll window
        t.Add<GuardroomArea>((War, 3), (Stillness, 2), (Play, 1));              // the watch waiting out its hours over dice
        t.Add<HedgebankArea>((Plants, 3), (Farming, 2), (Earth, 1));
        t.Add<InfirmaryArea>((Remedy, 3), (Body, 2), (Care, 2));
        t.Add<LambingArea>((Livestock, 3), (Care, 3));
        t.Add<LatrineArea>((Rot, 3), (Body, 1), (Height, 1));                   // a garderobe over the wall, its shaft dropping outside
        t.Add<LaundryArea>((Cloth, 3), (Water, 3), (Craft, 1));
        t.Add<LectureArea>((Letters, 3), (Inquiry, 2), (Folk, 1));
        t.Add<LibraryArea>((Letters, 3), (Inquiry, 2), (Stores, 1));
        t.Add<ObservatoryArea>((Sky, 3), (Mechanism, 2), (Sight, 2));
        t.Add<OutworksArea>((War, 3), (Earth, 2), (Past, 1));                   // banks and stakes, shot from an old siege
        t.Add<PackingArea>((Stores, 3), (Farming, 2), (Trade, 1));              // the crop crated "ready for the road"
        t.Add<PaddockArea>((Livestock, 3), (Plants, 2), (Sky, 1));              // grazed grass, open and windy
        t.Add<PaddyArea>((Farming, 3), (Water, 3), (Earth, 1));
        t.Add<ParadeArea>((War, 3), (Rule, 2), (Earth, 1));                     // a fort's drill square
        t.Add<PlantationArea>((Farming, 3), (Plants, 2));
        t.Add<PressArea>((Craft, 3), (Mechanism, 2), (Farming, 1), (Drink, 1)); // the press-house: a beam press and a settling vat
        t.Add<QuayArea>((Sea, 3), (Stone, 1), (Cloth, 1));                      // ships moored to a stone quay, ropes on the bollards
        t.Add<RampartArea>((War, 3), (Height, 3), (Sight, 1));
        t.Add<RefectoryArea>((Food, 3), (Folk, 2), (Letters, 1));               // the common table, and a desk read from during meals
        t.Add<RopewalkArea>((Cloth, 3), (Craft, 3), (Sea, 1));                  // a harbour trade; a walk in name only
        t.Add<SanctumArea>((Sacred, 3), (Stone, 2), (Past, 2));                 // an open ring of standing stones round an altar
        t.Add<ScriptoriumArea>((Letters, 3), (Craft, 2), (Deftness, 1));
        t.Add<SculleryArea>((Water, 3), (Food, 2), (Home, 1));
        t.Add<SeedbedArea>((Farming, 3), (Plants, 2), (Water, 2));              // a flooded nursery bed of rice seedlings
        t.Add<ShearingArea>((Livestock, 3), (Cloth, 3), (Craft, 1));
        t.Add<ShipyardArea>((Craft, 3), (Sea, 3), (Wood, 2));
        t.Add<SolarArea>((Home, 3), (Noble, 2), (Folk, 1), (Beauty, 1));        // the best room, kept for company; a house's parlour too
        t.Add<SpawnroomArea>((Fungi, 3), (Farming, 2), (Dark, 2), (Rot, 1));    // mushroom beds of rotted straw and dung, underground
        t.Add<StreetArea>((Passage, 3), (Folk, 2), (Trade, 2));
        t.Add<StripArea>((Farming, 3), (Plants, 2), (Earth, 1));                // a strip of the open field
        t.Add<TackroomArea>((Hide, 3), (Livestock, 2), (Stores, 1));
        t.Add<TeahouseArea>((Drink, 3), (Scent, 2), (Fire, 1));                 // a tasting house: cups in rows, a kettle on the brazier
        t.Add<TerraceArea>((Farming, 3), (Plants, 2), (Height, 1), (Drink, 1)); // a stepped terrace of tea bushes
        t.Add<ThreshingArea>((Farming, 3), (Earth, 1), (Might, 1));             // a beaten-earth floor, sheaves and flails
        t.Add<TreasuryArea>((Wealth, 3), (Secret, 2), (Stores, 1));
        t.Add<TroughArea>((Water, 3), (Livestock, 2), (Earth, 1));              // a muddy dug water hole with its trough
        t.Add<VineyardArea>((Farming, 3), (Plants, 2), (Drink, 1));
        t.Add<WallfootArea>((Architecture, 3), (War, 2), (Earth, 1));           // trampled ground under a curtain wall and its arrow slits
        t.Add<WardrobeArea>((Cloth, 3), (Stores, 3), (Home, 1));                // a room, not a cupboard: the household's linen and livery
        t.Add<WarrenArea>((Livestock, 3), (Earth, 2));                          // kept rabbits: hutches against a burrowed bank
        t.Add<WindbreakArea>((Trees, 3), (Sky, 2), (Farming, 1));
    }
}
