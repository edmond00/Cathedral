namespace Cathedral.Game.Narrative.Fit;

using Cathedral.Game.Narrative.ModiMentis;
using static Cathedral.Game.Narrative.Fit.Aspect;

public static partial class MindAffinities
{
    static partial void FillCrafts(ProfileTable<ModusMentis> t)
    {
        t.Add<BlacksmithingModusMentis>((Metal, 3), (Craft, 3), (Might, 3), (Fire, 2), (Livestock, 1));                       // the hammer-arm; horseshoes
        t.Add<BladesmithingModusMentis>((Metal, 3), (Craft, 3), (Fire, 2), (Sight, 2), (Deftness, 1), (War, 1));              // a temper read by its colour
        t.Add<CandlemakingModusMentis>((Craft, 3), (Fire, 3), (Scent, 2), (Food, 1), (Deftness, 1), (Trade, 1), (Sacred, 1)); // fat is larder stuff; votive candles
        t.Add<CooperageModusMentis>((Wood, 3), (Craft, 3), (Stores, 3), (Might, 1), (Drink, 1), (Water, 1));
        t.Add<HarnessMakingModusMentis>((Hide, 3), (Craft, 3), (Livestock, 3), (Might, 1), (Passage, 1), (Deftness, 1));
        t.Add<HideCuringModusMentis>((Hide, 3), (Craft, 3), (Rot, 2), (Might, 2), (Stillness, 1), (Letters, 1));              // the pits' stench; a season's wait; parchment
        t.Add<JoineryModusMentis>((Wood, 3), (Craft, 3), (Measure, 2), (Deftness, 2), (Sight, 1), (Home, 1));
        t.Add<NeedleworkModusMentis>((Cloth, 3), (Craft, 3), (Deftness, 2), (Sight, 2), (Body, 1), (Measure, 1));             // how a garment hangs on a body
        t.Add<PlainSewingModusMentis>((Cloth, 3), (Craft, 3), (Deftness, 2), (Death, 1), (Remedy, 1), (Outcast, 1), (Stores, 1)); // shrouds, bandages, cloaks for the poor, sacks
        t.Add<ShoemakingModusMentis>((Hide, 3), (Craft, 3), (Deftness, 2), (Passage, 2), (Body, 1), (Sight, 1));              // how far a shoe will walk
        t.Add<SmeltingModusMentis>((Metal, 3), (Fire, 3), (Craft, 2), (Might, 2), (Stone, 1), (Stillness, 1));                // the long heat: more hearth than bench
        t.Add<SpinningModusMentis>((Cloth, 3), (Craft, 3), (Deftness, 2), (Home, 2), (Sight, 1), (Mechanism, 1));             // by the evening fire
        t.Add<WeavingModusMentis>((Cloth, 3), (Craft, 3), (Sight, 2), (Measure, 1), (Deftness, 1), (Sound, 1), (Mechanism, 1)); // threads counted by eye; the loom's beat
        t.Add<WheelThrowingModusMentis>((Earth, 3), (Craft, 3), (Deftness, 2), (Stores, 2), (Mechanism, 1), (Fire, 1));       // clay; vessels; the wheel; the kiln
        t.Add<WoodturningModusMentis>((Wood, 3), (Craft, 3), (Deftness, 2), (Sight, 2), (Home, 1), (Play, 1));                // bowls and spoons, and dolls
        t.Add<ApronMakingModusMentis>((Cloth, 3), (Craft, 3), (Deftness, 2), (Might, 1), (Drink, 1), (Sea, 1), (Sight, 1));   // clothes worked in: tavern aprons, sailor's slops
        t.Add<ArmouryModusMentis>((Metal, 3), (Craft, 3), (War, 3), (Body, 1), (Danger, 1), (Might, 1));                      // what keeps a man whole
        t.Add<ArmsJoineryModusMentis>((Wood, 3), (Craft, 3), (War, 3), (Stillness, 2), (Deftness, 1));                        // glued work: patience while it cures
        t.Add<BagmakingModusMentis>((Cloth, 3), (Craft, 3), (Stores, 3), (Passage, 2), (Deftness, 1));
        t.Add<BasketryModusMentis>((Craft, 3), (Plants, 2), (Cloth, 2), (Stores, 2), (Deftness, 2), (Farming, 1));            // willow, rush and straw: whatever grows pliant
        t.Add<BoneCarvingModusMentis>((Craft, 3), (Deftness, 3), (Play, 2), (Death, 2), (Uncanny, 1), (Fish, 1));             // dice; bones; luck charms; fish hooks
        t.Add<BookbindingModusMentis>((Letters, 3), (Craft, 3), (Deftness, 2), (Hide, 2), (Sacred, 1), (Cloth, 1));           // parchment and leather, sewn on cords
        t.Add<BowyeryModusMentis>((Wood, 3), (Craft, 3), (Hunt, 2), (War, 2), (Deftness, 1), (Sight, 1));
        t.Add<ClogmakingModusMentis>((Wood, 3), (Craft, 3), (Passage, 2), (Livestock, 2), (Might, 1), (Body, 1));             // the walking and the herding
        t.Add<ClothieryModusMentis>((Cloth, 3), (Craft, 3), (Trade, 2), (Folk, 2), (Wealth, 1), (Hide, 1));                   // the market shop, the debt book, fur trim
        t.Add<CutleryModusMentis>((Metal, 3), (Craft, 3), (Deftness, 2), (Farming, 2), (Stone, 1), (Trade, 1));               // scythe, pruning hook, vine knife; the whetstone
        t.Add<DaggersmithingModusMentis>((Metal, 3), (Craft, 3), (Deftness, 2), (Secret, 2), (Beauty, 1), (War, 1));          // blades for those who never say what they do
        t.Add<EdgeToolmakingModusMentis>((Metal, 3), (Craft, 3), (Deftness, 2), (Wood, 2), (Measure, 1), (Sight, 1));         // the joiner's irons, filed flat and true
        t.Add<FineTailoringModusMentis>((Cloth, 3), (Craft, 3), (Measure, 2), (Noble, 2), (Beauty, 1), (Secret, 1));          // tells neither client about the other
        t.Add<FoundingModusMentis>((Metal, 3), (Craft, 3), (Fire, 2), (Sound, 2), (Sacred, 1), (Drink, 1));                   // the poured and the rung; censers, tankards
        t.Add<GlovemakingModusMentis>((Hide, 3), (Craft, 3), (Deftness, 3), (Body, 1), (Beauty, 1), (Sight, 1));
        t.Add<GoldsmithingModusMentis>((Metal, 3), (Craft, 3), (Wealth, 3), (Deftness, 1), (Beauty, 1), (Measure, 1));        // weighs everything
        t.Add<HandBuildingModusMentis>((Earth, 3), (Craft, 3), (Remedy, 2), (Sacred, 2), (Deftness, 1), (Death, 1));          // apothecary jars, offering bowls, burial urns
        t.Add<HornworkModusMentis>((Craft, 3), (Sound, 3), (Drink, 2), (Beasts, 1), (Livestock, 1), (Letters, 1), (Deftness, 1)); // no aspect is horn: the note, the cup, the beast it came off
        t.Add<InstrumentMakingModusMentis>((Measure, 3), (Craft, 3), (Metal, 2), (Mechanism, 2), (Deftness, 1), (Sky, 1));    // the astrolabe
        t.Add<LeatherGoodsModusMentis>((Hide, 3), (Craft, 3), (Might, 2), (Stores, 2), (Water, 1), (Metal, 1));               // buckets that hold water; rivets
        t.Add<MacesmithingModusMentis>((Metal, 3), (Craft, 3), (Violence, 2), (War, 2), (Might, 1), (Wood, 1));               // the crushing blow; the haft
        t.Add<NettingModusMentis>((Cloth, 3), (Craft, 3), (Fish, 2), (Deftness, 2), (Hunt, 1), (Sea, 1));
        t.Add<PinmakingModusMentis>((Metal, 3), (Craft, 3), (Deftness, 3), (Cloth, 1), (Sight, 1), (Measure, 1));             // needles; the gauge of a wire
        t.Add<PlaneWorkModusMentis>((Wood, 3), (Craft, 3), (Deftness, 2), (Farming, 1), (Food, 1), (Drink, 1), (Sea, 1));     // woodware of barn, dairy, brewhouse and ship
        t.Add<PolearmMakingModusMentis>((Wood, 3), (Craft, 3), (War, 3), (Metal, 1), (Measure, 1), (Might, 1));
        t.Add<PursemakingModusMentis>((Hide, 3), (Craft, 3), (Wealth, 2), (Secret, 2), (Stores, 1), (Deftness, 1));           // the hidden pocket
        t.Add<QuiltingModusMentis>((Cloth, 3), (Craft, 3), (War, 2), (Might, 2), (Deftness, 1), (Ice, 1));                    // padded against the sword and the cold
        t.Add<RobemakingModusMentis>((Cloth, 3), (Craft, 3), (Sacred, 3), (Deftness, 2), (Letters, 1));                       // the cloister, and the school's gowns
        t.Add<RoughCarpentryModusMentis>((Wood, 3), (Craft, 3), (Might, 2), (Stores, 2), (Home, 1), (Fire, 1));               // baskets, caskets, packs; torches
        t.Add<ScriveningModusMentis>((Letters, 3), (Craft, 3), (Rule, 2), (Deftness, 2), (Secret, 1), (Wealth, 1));           // writs; the seal; what is written is owed
        t.Add<ShieldmakingModusMentis>((Wood, 3), (Craft, 3), (War, 2), (Might, 2), (Metal, 1), (Danger, 1));
        t.Add<SmockmakingModusMentis>((Cloth, 3), (Craft, 3), (Farming, 2), (Livestock, 1), (Home, 1), (Care, 1), (Deftness, 1)); // cut big, for a child to grow into
        t.Add<StableIronworkModusMentis>((Metal, 3), (Craft, 3), (Livestock, 3), (Food, 1), (Care, 1), (Deftness, 1));        // stall and larder; no edge to catch the coat
        t.Add<StonecuttingModusMentis>((Stone, 3), (Craft, 3), (Might, 2), (Sight, 1), (Death, 1), (Past, 1), (Deftness, 1)); // finding the bed; grave markers; what is not in stone is forgotten
        t.Add<SwordsmithingModusMentis>((Metal, 3), (Craft, 3), (War, 3), (Measure, 1), (Fire, 1), (Might, 1));               // lengths and balance points
        t.Add<TinsmithingModusMentis>((Metal, 3), (Craft, 3), (Deftness, 2), (Fire, 2), (Mechanism, 2));                      // lanterns and lamps; hinges and a key's wards
        t.Add<ToolforgingModusMentis>((Metal, 3), (Craft, 3), (Fire, 2), (Mechanism, 2), (Might, 1), (Livestock, 1));         // jaws and pivots; the shearing pen
        t.Add<ToolsmithingModusMentis>((Metal, 3), (Craft, 3), (Might, 2), (Wood, 2), (Earth, 1), (Fire, 1));                 // axe heads and their hafts; spade, hoe, mattock
        t.Add<WeaponsmithingModusMentis>((Metal, 3), (Craft, 3), (War, 3), (Might, 2), (Violence, 1));
        t.Add<WoodcarvingModusMentis>((Wood, 3), (Craft, 3), (Beauty, 2), (Sacred, 2), (Deftness, 1), (Sight, 1));            // icons and prayer beads
        t.Add<YardIronworkModusMentis>((Metal, 3), (Craft, 3), (Farming, 3), (Might, 1), (Death, 1), (Earth, 1));             // the farmyard, and the churchyard's grave spade
    }
}
