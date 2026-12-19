namespace Cathedral.Game.Narrative.Fit;

using Cathedral.Game.Npc;
using Cathedral.Game.Npc.Archetypes;
using static Cathedral.Game.Narrative.Fit.Aspect;

public static partial class ElementAspects
{
    static partial void FillSmallLife(ProfileTable<NpcArchetype> t)
    {
        // ── the hot and the cold country ─────────────────────────────────────────────────────
        t.Add<ArcticFoxArchetype>((Beasts, 3), (Ice, 2), (Sea, 1), (Hunt, 1));          // of the sea ice; trots after what it smells, pounces
        t.Add<ArcticTernArchetype>((Birds, 3), (Sea, 2), (Ice, 1), (Sky, 1));
        t.Add<ArmyAntArchetype>((Vermin, 3), (Danger, 1), (Trees, 1));                  // one ant of the river: a trace of danger, no more
        t.Add<BighornArchetype>((Beasts, 3), (Height, 2), (Agility, 1), (Stone, 1));
        t.Add<BumblebeeArchetype>((Vermin, 3), (Plants, 2), (Sound, 1));
        t.Add<CanyonWrenArchetype>((Birds, 3), (Sound, 2), (Stone, 2));
        t.Add<CapybaraArchetype>((Beasts, 3), (Water, 2), (Earth, 1));
        t.Add<CondorArchetype>((Birds, 3), (Height, 2), (Sky, 2), (Rot, 1));            // a carrion bird, but met as a shape on the canyon wall
        t.Add<CraneArchetype>((Birds, 3), (Water, 2), (Sound, 1));
        t.Add<DromedaryArchetype>((Livestock, 3), (Waste, 2), (Passage, 2));            // kept: it stands in the stock yard as well as the desert
        t.Add<DungBeetleArchetype>((Vermin, 3), (Rot, 2), (Waste, 1));
        t.Add<ErmineArchetype>((Beasts, 3), (Ice, 2), (Agility, 1));
        t.Add<FennecArchetype>((Beasts, 3), (Waste, 2), (Sound, 1));                    // the ears: it is all listening
        t.Add<FireflyArchetype>((Vermin, 3), (Dark, 2), (Beauty, 1));                   // a light looked at in the shade
        t.Add<GazelleArchetype>((Beasts, 3), (Agility, 2), (Hunt, 1));                  // quarry
        t.Add<GeckoArchetype>((Vermin, 3), (Stone, 2), (Agility, 1));                   // under a hare's size and creeping: vermin, as every tiny thing here
        t.Add<HummingbirdArchetype>((Birds, 3), (Plants, 2), (Sound, 1));
        t.Add<IceWormArchetype>((Vermin, 3), (Ice, 3), (Dark, 1));                      // lives in the ice and sinks from the light
        t.Add<JerboaArchetype>((Vermin, 3), (Waste, 2), (Agility, 2));                  // a hopping mouse
        t.Add<LeechArchetype>((Vermin, 3), (Water, 2), (Body, 1));
        t.Add<LemmingArchetype>((Vermin, 3), (Waste, 2), (Ice, 1));                     // the tundra's mouse
        t.Add<LocustArchetype>((Vermin, 3), (Waste, 2), (Plants, 1));
        t.Add<MeerkatArchetype>((Beasts, 3), (Earth, 2), (Sound, 1));                   // mound and burrow, and the alarm yapped from them
        t.Add<MonkeyArchetype>((Beasts, 3), (Trees, 2), (Agility, 2), (Sound, 1));
        t.Add<MosquitoArchetype>((Vermin, 3), (Sound, 2), (Water, 1), (Body, 1));
        t.Add<MuskOxArchetype>((Beasts, 3), (Ice, 2), (Waste, 1), (Danger, 1));         // the ring of horns
        t.Add<OstrichArchetype>((Birds, 3), (Agility, 2), (Danger, 1));                 // a bird that runs and threatens
        t.Add<ParrotArchetype>((Birds, 3), (Sound, 2), (Trees, 2));
        t.Add<PikaArchetype>((Beasts, 3), (Stone, 2), (Sound, 1), (Ice, 1));
        t.Add<PtarmiganArchetype>((Birds, 3), (Ice, 2), (Stealth, 1));                  // invisible in the snow until it moves
        t.Add<PuffinArchetype>((Birds, 3), (Sea, 2), (Fish, 1), (Ice, 1));
        t.Add<PythonArchetype>((Vermin, 3), (Danger, 2), (Trees, 1), (Water, 1));
        t.Add<RattlesnakeArchetype>((Vermin, 3), (Danger, 2), (Sound, 2), (Stone, 1));  // the snake that is heard first
        t.Add<ReindeerArchetype>((Beasts, 3), (Ice, 2), (Waste, 1), (Hunt, 1));         // wild here: the cold steppe's herd game
        t.Add<RingtailArchetype>((Beasts, 3), (Stone, 2), (Dark, 1), (Agility, 1));
        t.Add<RockDoveArchetype>((Birds, 3), (Stone, 2), (Height, 1), (Sound, 1));
        t.Add<SaigaArchetype>((Beasts, 3), (Waste, 2), (Agility, 1));
        t.Add<SandViperArchetype>((Vermin, 3), (Danger, 2), (Waste, 2), (Stealth, 1));  // half-buried, only its eyes showing
        t.Add<SandgrouseArchetype>((Birds, 3), (Waste, 2), (Water, 1));                 // the desert bird that flies to water
        t.Add<ScorpionArchetype>((Vermin, 3), (Danger, 2), (Waste, 2));
        t.Add<SkuaArchetype>((Birds, 3), (Theft, 2), (Sea, 1), (Ice, 1));               // robbing other birds of their catch is its whole trade
        t.Add<SnowBuntingArchetype>((Birds, 3), (Ice, 2), (Sound, 1));
        t.Add<SnowFleaArchetype>((Vermin, 3), (Ice, 2));
        t.Add<SnowyOwlArchetype>((Birds, 3), (Ice, 2), (Hunt, 1), (Stealth, 1));
        t.Add<SwiftArchetype>((Birds, 3), (Sky, 2), (Sound, 1), (Stone, 1));
        t.Add<TapirArchetype>((Beasts, 3), (Plants, 2), (Water, 1));                    // a browser of the undergrowth
        t.Add<TermiteArchetype>((Vermin, 3), (Earth, 2), (Dark, 1));                    // the mound and its galleries
        t.Add<TortoiseArchetype>((Beasts, 3), (Stillness, 2));                          // slowness is all there is to say of it
        t.Add<ToucanArchetype>((Birds, 3), (Trees, 2), (Height, 1), (Sound, 1));
        t.Add<TreeFrogArchetype>((Vermin, 3), (Trees, 2), (Sound, 1), (Agility, 1));    // tiny and clinging: vermin, not a water creature
        t.Add<VultureArchetype>((Birds, 3), (Rot, 2), (Waste, 1), (Death, 1));
        t.Add<WalrusArchetype>((Beasts, 3), (Sea, 2), (Ice, 2), (Sound, 1));
        t.Add<WeaverBirdArchetype>((Birds, 3), (Trees, 2), (Craft, 1), (Sound, 1));     // the one bird that is a maker
        t.Add<ZebraArchetype>((Beasts, 3), (Sound, 1));                                 // a herd beast, nothing more; the alarm bark

        // ── the settled country ──────────────────────────────────────────────────────────────
        t.Add<AphidArchetype>((Vermin, 3), (Plants, 2), (Farming, 1));
        t.Add<BarnOwlArchetype>((Birds, 3), (Dark, 2), (Death, 1), (Sound, 1));         // the burial field's owl
        t.Add<BlackbirdArchetype>((Birds, 3), (Sound, 2), (Trees, 1));
        t.Add<BullArchetype>((Livestock, 3), (Danger, 2), (Might, 1));
        t.Add<CalfArchetype>((Livestock, 3), (Care, 2), (Food, 1));
        t.Add<CarpArchetype>((Fish, 3), (Water, 2), (Sacred, 1), (Beauty, 1));          // the gold fish of the temple pond
        t.Add<CentipedeArchetype>((Vermin, 3), (Dark, 2), (Stone, 1), (Danger, 1));
        t.Add<CobraArchetype>((Vermin, 3), (Danger, 3), (Past, 1));                     // of pyramids and ruins
        t.Add<CormorantArchetype>((Birds, 3), (Sea, 2), (Fish, 2), (Agility, 1));       // the diver off the quay
        t.Add<DeathsHeadMothArchetype>((Vermin, 3), (Death, 2), (Uncanny, 2));          // the skull mark on a tomb
        t.Add<DonkeyArchetype>((Livestock, 3), (Passage, 2), (Sound, 1), (Stillness, 1));
        t.Add<DuckArchetype>((Livestock, 3), (Birds, 2), (Water, 2));                   // poultry: stock first, a bird second
        t.Add<FerretArchetype>((Beasts, 3), (Hunt, 2), (Vermin, 1), (Agility, 1));      // a ratter: rats are its quarry
        t.Add<FieldMouseArchetype>((Vermin, 3), (Farming, 2));
        t.Add<FoalArchetype>((Livestock, 3), (Play, 2), (Passage, 1));
        t.Add<FruitBatArchetype>((Beasts, 3), (Trees, 2), (Dark, 1), (Farming, 1));     // fox-faced and furred: a beast of the orchard, not a bird
        t.Add<GoatArchetype>((Livestock, 3), (Agility, 2), (Height, 1), (Play, 1));     // on top of what it should not be on; glad of a scratch
        t.Add<GooseArchetype>((Livestock, 3), (Birds, 2), (Sound, 2), (Food, 1));
        t.Add<GuineaFowlArchetype>((Livestock, 3), (Birds, 2), (Sound, 2));
        t.Add<HornetArchetype>((Vermin, 3), (Danger, 2), (Sound, 1), (Farming, 1));
        t.Add<HorseArchetype>((Livestock, 3), (Passage, 3));
        t.Add<HoundArchetype>((Beasts, 3), (Hunt, 2), (Home, 1), (Play, 1));
        t.Add<IbisArchetype>((Birds, 3), (Sacred, 2), (Water, 2));
        t.Add<JackalArchetype>((Beasts, 3), (Death, 2), (Rot, 1), (Dark, 1));           // slinks among graves and digs at them
        t.Add<JackdawArchetype>((Birds, 3), (Height, 2), (Theft, 1), (Sound, 1));       // tower and battlement
        t.Add<LadybirdArchetype>((Vermin, 3), (Plants, 2), (Beauty, 1));
        t.Add<LambArchetype>((Livestock, 3), (Care, 2), (Play, 2));
        t.Add<MagpieArchetype>((Birds, 3), (Theft, 2), (Sound, 1));
        t.Add<MastiffArchetype>((Beasts, 3), (Danger, 2), (Home, 2));                   // the dog chained at the gate
        t.Add<MongooseArchetype>((Beasts, 3), (Agility, 2), (Hunt, 1), (Farming, 1));
        t.Add<MuleArchetype>((Livestock, 3), (Passage, 2), (Might, 1));
        t.Add<OxArchetype>((Livestock, 3), (Might, 2), (Farming, 2));                   // the yoke
        t.Add<PartridgeArchetype>((Birds, 3), (Farming, 2), (Hunt, 1));
        t.Add<PeacockArchetype>((Birds, 3), (Beauty, 2), (Noble, 2), (Sound, 1));       // kept at a palace to be looked at
        t.Add<PelicanArchetype>((Birds, 3), (Sea, 2), (Fish, 1));
        t.Add<PheasantArchetype>((Birds, 3), (Hunt, 2), (Plants, 1));                   // game before anything; of the hedge and the margin
        t.Add<PigeonArchetype>((Birds, 3), (Passage, 1), (Forage, 1), (Sound, 1));      // the street's bird, gleaning crumbs
        t.Add<PigletArchetype>((Livestock, 3), (Food, 2), (Play, 1), (Sound, 1));
        t.Add<QuailArchetype>((Birds, 3), (Farming, 2), (Sound, 1));
        t.Add<RamArchetype>((Livestock, 3), (Cloth, 1), (Danger, 1));                   // fleece and horns
        t.Add<ScarabArchetype>((Vermin, 3), (Death, 2), (Rot, 1));                      // tomb life here; the dung ball is the trace
        t.Add<ShipRatArchetype>((Vermin, 3), (Sea, 2), (Stores, 1));
        t.Add<StarlingArchetype>((Birds, 3), (Sound, 2), (Home, 1));
        t.Add<SunbirdArchetype>((Birds, 3), (Plants, 2), (Beauty, 1));
        t.Add<SwallowArchetype>((Birds, 3), (Agility, 2), (Home, 1), (Sky, 1));
        t.Add<ThrushArchetype>((Birds, 3), (Sound, 2), (Farming, 1));
        t.Add<TombSpiderArchetype>((Vermin, 3), (Death, 2), (Dark, 2));
        t.Add<TurkeyArchetype>((Livestock, 3), (Birds, 2), (Food, 2));
        t.Add<VoleArchetype>((Vermin, 3), (Earth, 2), (Plants, 1));
        t.Add<WaspArchetype>((Vermin, 3), (Danger, 1), (Drink, 1), (Farming, 1));       // at the cup and the wine press
        t.Add<WaterBuffaloArchetype>((Livestock, 3), (Water, 2), (Farming, 2), (Might, 1));
        t.Add<WhiteDoveArchetype>((Birds, 3), (Sacred, 2), (Sound, 1));
        t.Add<YakArchetype>((Livestock, 3), (Ice, 2), (Cloth, 1));                      // kept in the cold for its hair
        t.Add<ZebuArchetype>((Livestock, 3), (Food, 2), (Waste, 1));                    // dry-country beef cattle
    }
}
