namespace Cathedral.Game.Narrative.Fit;

using Cathedral.Game.Npc;
using Cathedral.Game.Npc.Archetypes;
using static Cathedral.Game.Narrative.Fit.Aspect;

public static partial class ElementAspects
{
    static partial void FillPeople(ProfileTable<NpcArchetype> t)
    {
        t.Add<ApprenticeArchetype>((Craft, 3), (Folk, 2));                                   // trade-neutral until bound to a master: the workshop and the youth in it
        t.Add<BakerArchetype>((Food, 3), (Fire, 2), (Folk, 2), (Craft, 1));
        t.Add<BlacksmithArchetype>((Metal, 3), (Craft, 2), (Folk, 2), (Fire, 1));
        t.Add<BondmanArchetype>((Folk, 3), (Farming, 2), (Earth, 1));                        // "nobody worth a name": the peasant and nothing more
        t.Add<BrewerArchetype>((Drink, 3), (Folk, 2), (Craft, 1));
        t.Add<CarpenterArchetype>((Wood, 3), (Craft, 2), (Folk, 2), (Architecture, 1));      // beams and roofs: every barn hereabouts
        t.Add<CharcoalBurnerArchetype>((Fire, 3), (Wood, 2), (Trees, 1), (Folk, 1));
        t.Add<ApothecaryArchetype>((Remedy, 3), (Body, 2), (Folk, 2), (Plants, 1));
        t.Add<BarberArchetype>((Body, 3), (Remedy, 2), (Folk, 2));                           // barber-surgeon: razor, teeth, blood, bones
        t.Add<BeggarArchetype>((Outcast, 3), (Plea, 2), (Folk, 2));                          // asking is the whole of the trade
        t.Add<ButcherArchetype>((Food, 3), (Folk, 2), (Livestock, 1), (Violence, 1));        // slaughters at dawn before he sells
        t.Add<ChandlerArchetype>((Fire, 3), (Craft, 2), (Folk, 2), (Rot, 1));                // candles, and the reek of rendered tallow
        t.Add<CobblerArchetype>((Hide, 3), (Craft, 2), (Folk, 2));
        t.Add<LaundressArchetype>((Water, 3), (Cloth, 2), (Folk, 2));
        t.Add<PorterArchetype>((Might, 3), (Folk, 2), (Passage, 2));                         // a strong back for hire, and every street and stair
        t.Add<PotterArchetype>((Earth, 3), (Craft, 2), (Folk, 2), (Fire, 1));                // clay is the matter, the kiln the fire
        t.Add<TailorArchetype>((Cloth, 3), (Craft, 2), (Folk, 2), (Measure, 1));             // cannot look at anyone without measuring them
        t.Add<TannerArchetype>((Hide, 3), (Rot, 2), (Craft, 2), (Folk, 1));
        t.Add<WaterCarrierArchetype>((Water, 3), (Folk, 2), (Might, 1), (Passage, 1));
        t.Add<CooperArchetype>((Stores, 3), (Wood, 2), (Craft, 2), (Folk, 1));               // barrels first: what tells him from the carpenter
        t.Add<DairymaidArchetype>((Food, 3), (Livestock, 2), (Folk, 2));
        t.Add<DruidArchetype>((Trees, 3), (Sacred, 2), (Plants, 2), (Folk, 1));              // keeper of the wood; the trees are the congregation
        t.Add<FarmerArchetype>((Farming, 3), (Folk, 2), (Earth, 1), (Livestock, 1));
        t.Add<FarmhandArchetype>((Farming, 3), (Might, 2), (Folk, 2), (Livestock, 1));       // hired for hard labour, most of it among the beasts
        t.Add<FishermanArchetype>((Fish, 3), (Sea, 2), (Folk, 1), (Sky, 1));                 // reads the weather because getting it wrong is the last mistake
        t.Add<HaywardArchetype>((Farming, 3), (Rule, 2), (Folk, 1), (Plants, 1));            // the boundary's officer: hedges mended, strays and trespassers turned back
        t.Add<HermitArchetype>((Stillness, 3), (Secret, 2), (Height, 2), (Folk, 1));         // withdrawn to the mountain; what he knows is kept until earned
        t.Add<CellarerArchetype>((Stores, 3), (Sacred, 2), (Drink, 1), (Folk, 1));           // a monk who keeps cellar, brewhouse and larder
        t.Add<QuartermasterArchetype>((Stores, 3), (War, 3), (Measure, 1), (Folk, 1));
        t.Add<SacristanArchetype>((Sacred, 3), (Stores, 2), (Fire, 1), (Folk, 1));           // keeps the vessels and vestments; the candles are his
        t.Add<MillerArchetype>((Mechanism, 3), (Farming, 2), (Folk, 2), (Food, 1));          // wheel, stone and sluice; grain in, meal out
        t.Add<MinerArchetype>((Stone, 3), (Metal, 2), (Dark, 2), (Folk, 1));
        t.Add<PlowmanArchetype>((Farming, 3), (Earth, 2), (Livestock, 2), (Folk, 1));        // knows his oxen better than people
        t.Add<PoultryKeeperArchetype>((Livestock, 3), (Birds, 2), (Folk, 2), (Food, 1));
        t.Add<ReaperArchetype>((Farming, 3), (Folk, 2), (Food, 1));
        t.Add<ReeveArchetype>((Rule, 3), (Farming, 2), (Measure, 2), (Folk, 1));             // set over the field with a tally-stick
        t.Add<SavageArchetype>((Danger, 3), (Outcast, 3), (Hunt, 1), (Folk, 1));             // the one human who is an enemy on sight
        t.Add<CaptainArchetype>((War, 3), (Rule, 3), (Folk, 1));
        t.Add<ClerkArchetype>((Letters, 3), (Rule, 2), (Folk, 1));                           // the office's documents, by its forms
        t.Add<DroverArchetype>((Livestock, 3), (Passage, 2), (Folk, 1), (Sky, 1));           // the herd on the drove roads, under no roof
        t.Add<GravediggerArchetype>((Death, 3), (Earth, 2), (Folk, 1), (Past, 1));           // knows who lies where and how they got there
        t.Add<GroomArchetype>((Livestock, 3), (Care, 2), (Folk, 1), (Hide, 1));              // horses tended, and their tack
        t.Add<GuardArchetype>((War, 3), (Rule, 2), (Folk, 2), (Stillness, 1));               // most of it is standing watch
        t.Add<InnkeeperArchetype>((Drink, 3), (Folk, 2), (Home, 2), (Food, 1));              // ale, a bed, a hot meal
        t.Add<LordArchetype>((Noble, 3), (Rule, 3), (Wealth, 1), (Folk, 1));
        t.Add<MerchantArchetype>((Trade, 3), (Wealth, 2), (Folk, 2), (Measure, 1));
        t.Add<MonkArchetype>((Sacred, 3), (Letters, 2), (Stillness, 1), (Folk, 1));          // the rule, the scriptorium, silence in between
        t.Add<OrchardistArchetype>((Trees, 3), (Farming, 2), (Folk, 1), (Food, 1));
        t.Add<PickerArchetype>((Farming, 3), (Forage, 2), (Folk, 2));                        // picking is the whole of the work
        t.Add<PlanterArchetype>((Farming, 3), (Rule, 2), (Trade, 1), (Folk, 1));             // master of the gangs; thinks in prices at the coast
        t.Add<PriestArchetype>((Sacred, 3), (Folk, 2), (Letters, 1), (Death, 1));            // the rites and the people; buries the dead, sits with the dying
        t.Add<SailorArchetype>((Sea, 3), (Folk, 2), (Passage, 1), (Drink, 1));               // between voyages, drinking the pay away in port
        t.Add<ScholarArchetype>((Letters, 3), (Inquiry, 2), (Measure, 1), (Folk, 1));        // letters and number; lives for a genuine question
        t.Add<StewardArchetype>((Rule, 3), (Stores, 2), (Noble, 2), (Folk, 1));              // runs the lord's house: keys, stores, fine manners
        t.Add<VintnerArchetype>((Drink, 3), (Farming, 2), (Folk, 2), (Trade, 1));
        t.Add<ShepherdArchetype>((Livestock, 3), (Stillness, 2), (Folk, 1), (Cloth, 1));     // whole days watching the flock; wool and shears
        t.Add<SwineherdArchetype>((Livestock, 3), (Folk, 2), (Food, 1), (Rot, 1));           // smells of the pigs and will not apologise for it
        t.Add<WeaverArchetype>((Cloth, 3), (Craft, 2), (Folk, 1), (Mechanism, 1));           // the loom
        t.Add<WoodcutterArchetype>((Trees, 3), (Wood, 3), (Folk, 1), (Might, 1));
    }
}
