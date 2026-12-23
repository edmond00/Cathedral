namespace Cathedral.Game.Narrative.Fit;

using Cathedral.Game.Npc.Corpse;
using Cathedral.Game.Scene;
using Cathedral.Game.Scene.Building;
using Cathedral.Game.Scene.GetUp;
using Cathedral.Game.Scene.Reminescence;
using static Cathedral.Game.Narrative.Fit.Aspect;

public static partial class ElementAspects
{
    static partial void FillOtherThings(ProfileTable<Element> t)
    {
        // ── A body ───────────────────────────────────────────────────────────────────────────
        t.Add<CorpsePointOfInterest>((Death, 3), (Body, 2));

        // ── The shops of a dense city, and what stands in them ───────────────────────────────
        t.Add<BarbershopArea>((Body, 3), (Remedy, 2), (Trade, 1));            // a barber-surgeon: shaving, bleeding, drawn teeth
        t.Add<ButcheryArea>((Food, 3), (Trade, 2), (Craft, 1));
        t.Add<CarcassPointOfInterest>((Food, 3), (Body, 2), (Death, 1));      // split sides on hooks: meat first, anatomy on a close look
        t.Add<ChairPointOfInterest>((Body, 3), (Remedy, 2));                  // the barber's chair, not a seat to wait on
        t.Add<ChandleryArea>((Craft, 3), (Fire, 2), (Trade, 1));              // candles, and the tallow vat over its fire
        t.Add<CobbleryArea>((Craft, 3), (Hide, 3), (Trade, 1));
        t.Add<DispensaryArea>((Remedy, 3), (Trade, 2), (Plants, 1));
        t.Add<DummyPointOfInterest>((Cloth, 3), (Craft, 2));                  // a tailor's dummy with a coat pinned to it
        t.Add<JarPointOfInterest>((Remedy, 3), (Stores, 2), (Letters, 1));    // apothecary's jars, each labelled
        t.Add<KilnPointOfInterest>((Fire, 3), (Craft, 2));
        t.Add<LastPointOfInterest>((Craft, 3), (Hide, 2));                    // shoemaker's lasts: a tool of the trade
        t.Add<PitPointOfInterest>((Hide, 3), (Craft, 2), (Rot, 2));           // a tanning pit, reeking
        t.Add<PotteryArea>((Craft, 3), (Earth, 2), (Fire, 2));                // clay, wheel and kiln
        t.Add<TailoryArea>((Craft, 3), (Cloth, 3), (Trade, 1));
        t.Add<TanneryArea>((Craft, 3), (Hide, 3), (Rot, 2));
        t.Add<TubPointOfInterest>((Water, 3), (Cloth, 2), (Craft, 1));        // wash tubs, linen soaking

        // ── The hot and cold country ─────────────────────────────────────────────────────────
        t.Add<ArchPointOfInterest>((Stone, 3), (Height, 1), (Sky, 1));        // a natural span of rock, not a built arch
        t.Add<BambooPointOfInterest>((Plants, 3), (Wood, 2), (Trees, 1));     // a grass that stands and is cut like timber
        t.Add<BonesPointOfInterest>((Death, 3), (Beasts, 2), (Past, 1));      // always a beast's bones, often old ones
        t.Add<BromeliadPointOfInterest>((Plants, 3), (Water, 1), (Vermin, 1)); // each rosette cups a pool with small life in it
        t.Add<BurrowPointOfInterest>((Beasts, 3), (Earth, 2), (Vermin, 1));   // warrens and lemming runs
        t.Add<CactusPointOfInterest>((Plants, 3), (Waste, 2), (Food, 1));
        t.Add<CrackPointOfInterest>((Ice, 3), (Danger, 1), (Sea, 1));         // a crack in ice, mostly sea ice working on the tide
        t.Add<CrevassePointOfInterest>((Ice, 3), (Danger, 2), (Dark, 1));
        t.Add<CrustPointOfInterest>((Earth, 3), (Waste, 1));                  // a mixed kind: salt crust, lick earth, clay face, dune crest, firn
        t.Add<CrystalPointOfInterest>((Stone, 3), (Beauty, 2), (Wealth, 1));
        t.Add<DriftPointOfInterest>((Ice, 3), (Sky, 2));                      // snow as the wind left it
        t.Add<HolePointOfInterest>((Ice, 3), (Beasts, 2), (Sea, 1));          // a seal's breathing hole: a beast's sign in the sea ice
        t.Add<HoodooPointOfInterest>((Stone, 3), (Waste, 1), (Uncanny, 1));
        t.Add<LianaPointOfInterest>((Plants, 3), (Trees, 2), (Play, 1));      // every one of them is swung on
        t.Add<MiragePointOfInterest>((Uncanny, 3), (Waste, 2), (Sight, 1));   // a thing that is only seen, and is not so
        t.Add<MoulinPointOfInterest>((Ice, 3), (Water, 2), (Danger, 1));
        t.Add<MoundPointOfInterest>((Earth, 3), (Vermin, 1));                 // a mixed kind: termite mounds mostly, also a barrow, a lodge, a guano heap
        t.Add<PetroglyphPointOfInterest>((Past, 3), (Beauty, 2), (Stone, 2)); // old images on rock
        t.Add<PitcherPointOfInterest>((Plants, 3), (Rot, 2), (Vermin, 1));    // pitcher plants, something drowned in each
        t.Add<PolygonPointOfInterest>((Earth, 3), (Ice, 2), (Measure, 1));    // frost-patterned ground, a honeycomb
        t.Add<SeepPointOfInterest>((Water, 3), (Stone, 2), (Plants, 1));
        t.Add<SeracPointOfInterest>((Ice, 3), (Height, 2), (Danger, 1));
        t.Add<SpringPointOfInterest>((Water, 3), (Plants, 1));
        t.Add<StelePointOfInterest>((Past, 3), (Letters, 3), (Stone, 1));
        t.Add<TussockPointOfInterest>((Plants, 3), (Sky, 1), (Waste, 1));     // steppe and dune grass, combed by the wind
        t.Add<YuccaPointOfInterest>((Plants, 3), (Waste, 2));

        // ── What is broken, dug and mined ────────────────────────────────────────────────────
        t.Add<BreakablePointOfInterest>((Stores, 3), (Wood, 2));              // a chest, a rack, a bin: boards that end as salvage timber
        t.Add<DiggableGroundPointOfInterest>((Earth, 3), (Might, 1));         // ground that is there to be dug
        t.Add<OreVeinPointOfInterest>((Metal, 3), (Stone, 2), (Might, 1));

        // ── Sign, views, hiding and sitting ──────────────────────────────────────────────────
        t.Add<FootprintPointOfInterest>((Beasts, 3), (Hunt, 2), (Earth, 1));  // a beast's tracks, there to be followed
        t.Add<LandscapePointOfInterest>((Sight, 3), (Passage, 3), (Height, 1)); // a view, and the way to what is seen
        t.Add<HidingPointOfInterest>((Secret, 3), (Stealth, 3));
        t.Add<SitSpotPointOfInterest>((Stillness, 3), (Sound, 1));            // a seat of the open ground, and somewhere to listen from

        // ── The wilderness ───────────────────────────────────────────────────────────────────
        t.Add<BothyPointOfInterest>((Home, 3), (Livestock, 2), (Stone, 1));   // a herdsman's summer hut
        t.Add<FallsPointOfInterest>((Water, 3), (Height, 2), (Sound, 1));
        t.Add<MonolithPointOfInterest>((Stone, 3), (Past, 3), (Sky, 1));      // standing stones, set for the sunrise

        // ── Ways between two areas ───────────────────────────────────────────────────────────
        t.Add<CliffPointOfInterest>((Height, 3), (Stone, 2), (Agility, 2));
        t.Add<CrossingPointOfInterest>((Passage, 3), (Agility, 2), (Danger, 1)); // brambles, scree, thin ice: an obstacle got across
        t.Add<DoorPointOfInterest>((Passage, 3), (Mechanism, 2), (Architecture, 1));
        t.Add<PathPointOfInterest>((Passage, 3), (Earth, 1));
        t.Add<ScalePointOfInterest>((Height, 3), (Agility, 2));               // a wall, a tree, a well shaft, a ladder, a stack: climbed
        t.Add<SlipIntoPointOfInterest>((Passage, 3), (Stealth, 2), (Secret, 1)); // a gap nobody meant as a way in
        t.Add<StairPointOfInterest>((Passage, 3), (Architecture, 2), (Height, 1));
        t.Add<WaterCrossingPointOfInterest>((Water, 3), (Passage, 2), (Fish, 1), (Agility, 1)); // swum across, and fished

        // ── The place a run opens in ─────────────────────────────────────────────────────────
        t.Add<GetUpPointOfInterest>((Body, 3), (Stillness, 2));               // a facet of the body's exhaustion
        t.Add<HorizonPointOfInterest>((Sky, 3), (Sight, 2), (Waste, 1));
        t.Add<RoadPointOfInterest>((Passage, 3), (Earth, 1));
        t.Add<SelfPointOfInterest>((Body, 3), (Past, 2), (Stillness, 1));     // myself, spent, and what I was

        // ── Things that exist to be played at ────────────────────────────────────────────────
        t.Add<BankPointOfInterest>((Earth, 3), (Play, 2), (Plants, 1));       // a grassy bank to roll down
        t.Add<EchoPointOfInterest>((Sound, 3), (Stone, 2), (Play, 2));
        t.Add<GrassPointOfInterest>((Plants, 3), (Play, 2));
        t.Add<HopscotchPointOfInterest>((Play, 3), (Agility, 2));
        t.Add<KnucklebonesPointOfInterest>((Play, 3), (Deftness, 2));
        t.Add<LeapPointOfInterest>((Height, 3), (Water, 2), (Play, 2));       // a rock shelf to jump from into a pool
        t.Add<LeavesPointOfInterest>((Trees, 3), (Play, 2), (Sound, 1));      // drifted dead leaves, rustling
        t.Add<MarkPointOfInterest>((Play, 3), (Deftness, 1));                 // a post to throw at
        t.Add<PebblesPointOfInterest>((Stone, 3), (Play, 2), (Water, 1));     // skipping stones
        t.Add<PuddlePointOfInterest>((Earth, 3), (Play, 2), (Water, 1));      // a mud puddle
        t.Add<SandPointOfInterest>((Earth, 3), (Play, 2), (Sea, 1));          // wet sand left by the tide
        t.Add<ShallowsPointOfInterest>((Water, 3), (Play, 2));
        t.Add<SlidePointOfInterest>((Ice, 3), (Play, 3));                     // ice polished by sliding feet: made by the game itself
        t.Add<SlipfacePointOfInterest>((Waste, 3), (Play, 2), (Earth, 1));    // the lee face of a dune
        t.Add<SnowPointOfInterest>((Ice, 3), (Play, 2));
        t.Add<SnowbankPointOfInterest>((Ice, 3), (Play, 2));
        t.Add<StonesPointOfInterest>((Stone, 3), (Water, 2), (Play, 2));      // stepping stones
        t.Add<SwingPointOfInterest>((Play, 3), (Agility, 1), (Trees, 1));     // a rope swing on a high branch
        t.Add<ToyPointOfInterest>((Play, 3), (Home, 1));

        // ── A childhood memory ───────────────────────────────────────────────────────────────
        t.Add<FragmentPointOfInterest>((Past, 3), (Play, 2));                 // Play is also childhood
    }
}
