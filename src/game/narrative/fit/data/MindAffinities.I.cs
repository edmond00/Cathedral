namespace Cathedral.Game.Narrative.Fit;

using Cathedral.Game.Narrative.ModiMentis;
using static Cathedral.Game.Narrative.Fit.Aspect;

public static partial class MindAffinities
{
    static partial void FillI(ProfileTable<ModusMentis> t)
    {
        t.Add<ScalingModusMentis>((Height, 3), (Agility, 3), (Might, 2), (Stone, 2), (Architecture, 1), (Danger, 1));
        t.Add<ScentDrawModusMentis>((Scent, 3), (Inquiry, 3), (Sky, 2), (Hunt, 1), (Body, 1), (Rot, 1), (Beasts, 1));   // the scent taken apart, and the air it rides on
        t.Add<ScentingModusMentis>((Scent, 3), (Past, 2), (Folk, 2), (Beasts, 2), (Fire, 1), (Rot, 1), (Hunt, 1));      // the scent remembered: who passed, and when
        t.Add<ScholarshipModusMentis>((Letters, 3), (Inquiry, 3), (Past, 2), (Candor, 2), (Plea, 1), (Stillness, 1));
        t.AddBroad<ScientificResearchModusMentis>((Inquiry, 3), (Measure, 2), (Letters, 1), (Sight, 1));                // a method, put to any problem
        t.AddBroad<ScrutinyModusMentis>((Sight, 3), (Inquiry, 2), (Deftness, 1), (Measure, 1));
        t.Add<SeaLegsModusMentis>((Sea, 3), (Agility, 2), (Passage, 2), (Water, 2), (Folk, 2), (Sky, 1));               // a deck, a bridge, a pontoon, a crowd: whatever moves underfoot
        t.Add<SeamanshipModusMentis>((Sea, 3), (Cloth, 2), (Might, 2), (Deftness, 2), (Agility, 1), (Sky, 1), (Craft, 1));
        t.Add<SecondWindModusMentis>((Agility, 3), (Body, 3), (Hunt, 2), (Might, 2), (Passage, 1), (Danger, 1));
        t.Add<SeductionModusMentis>((Charm, 3), (Folk, 3), (Body, 2), (Deceit, 2), (Comfort, 1), (Secret, 1));
        t.Add<SeedLoreModusMentis>((Farming, 3), (Earth, 3), (Plants, 2), (Sky, 2), (Measure, 1), (Deftness, 1));
        t.AddBroad<SelfCommandModusMentis>((Stillness, 3), (Body, 2), (Danger, 2), (Wrath, -2));                        // refuses to be governed by the impulse: no anger shown
        t.AddBroad<SelfPreservationModusMentis>((Passage, 3), (Danger, 2), (Stealth, 1), (Agility, 1));                 // the way out first, then the odds
        t.AddBroad<SenseOfHumorModusMentis>((Mirth, 3), (Charm, 2), (Folk, 1), (Play, 1));
        t.Add<SeverityModusMentis>((Rule, 3), (Candor, 2), (Measure, 2), (Threat, 2), (Pride, 1), (Trade, 1), (Folk, 1));
        t.Add<SextonryModusMentis>((Death, 3), (Earth, 3), (Might, 2), (Sacred, 2), (Letters, 1), (Plants, 1));
        t.Add<ShantyModusMentis>((Sound, 3), (Might, 3), (Folk, 2), (Mirth, 2), (Sea, 2));
        t.Add<SharpPracticeModusMentis>((Trade, 3), (Deceit, 3), (Secret, 2), (Measure, 1), (Wealth, 1), (Charm, 1), (Candor, 1));   // cheats by the true sentence
        t.Add<ShearingModusMentis>((Livestock, 3), (Cloth, 3), (Deftness, 2), (Might, 2), (Craft, 1), (Care, 1));
        t.Add<ShipwrightingModusMentis>((Wood, 3), (Craft, 3), (Sea, 3), (Fire, 1), (Might, 1), (Cloth, 1));            // steam and tar; oakum
        t.Add<ShyingModusMentis>((Play, 3), (Sight, 2), (Deftness, 2), (Mirth, 2), (Violence, 1), (Stone, 1), (Ice, 1));
        t.Add<SiegecraftModusMentis>((War, 3), (Architecture, 3), (Measure, 2), (Might, 1), (Stillness, 1), (Height, 1), (Earth, 1));
        t.Add<SignallingModusMentis>((Sound, 3), (Fire, 2), (War, 2), (Sight, 2), (Secret, 1), (Height, 1), (Cloth, 1));   // horn, beacon, flag; the agreed code
        t.Add<SilverhaulModusMentis>((Fish, 3), (Deftness, 3), (Cloth, 2), (Craft, 1), (Sea, 1), (Water, 1), (Hunt, 1));   // netcraft
        t.Add<SimonyModusMentis>((Sacred, 3), (Wealth, 3), (Trade, 2), (Deceit, 2), (Charm, 1), (Rule, 1));
        t.Add<SimplingModusMentis>((Forage, 3), (Plants, 3), (Care, 2), (Remedy, 2), (Deftness, 1), (Scent, 1));        // the gathering, and what is left to grow
        t.Add<SkyReadingModusMentis>((Sky, 3), (Measure, 2), (Sight, 2), (Passage, 2), (Dark, 2), (Stillness, 1));
        t.AddBroad<SlothModusMentis>((Stillness, 3), (Home, 2), (Fire, 1), (Mirth, 1));                                 // least effort is a manner of doing anything; it refuses no task
        t.Add<SluicecraftModusMentis>((Water, 3), (Mechanism, 3), (Farming, 2), (Measure, 1), (Earth, 1), (Might, 1), (Rule, 1));
        t.Add<SmokeReadingModusMentis>((Fire, 3), (Scent, 3), (Sight, 2), (Wood, 1), (Danger, 1), (Craft, 1), (Home, 1));
        t.Add<SmugglingModusMentis>((Secret, 3), (Deceit, 3), (Stealth, 2), (Stores, 1), (Trade, 1), (Wealth, 1), (Sea, 1));
        t.Add<SnarlingModusMentis>((Threat, 3), (Danger, 2), (Wrath, 2), (Sound, 2), (Body, 1), (Beasts, 1), (Pride, 1));   // the display in place of the blow: no Violence
        t.Add<SnatchModusMentis>((Deftness, 3), (Hunt, 3), (Stillness, 2), (Vermin, 1), (Birds, 1), (Sight, 1), (Care, 1));
        t.Add<SneakArtModusMentis>((Stealth, 3), (Sound, 2), (Dark, 2), (Agility, 2), (Secret, 1), (Sight, 1), (Stillness, 1));
        t.Add<SnowcraftModusMentis>((Ice, 3), (Danger, 3), (Height, 2), (Sound, 1), (Sky, 1), (Trees, 1), (Passage, 1));
        t.AddBroad<SocialInteractionModusMentis>((Folk, 3), (Charm, 2), (Comfort, 1), (Mirth, 1));                      // easy talk with anybody, of anything
        t.Add<SoftMouthModusMentis>((Care, 3), (Deftness, 3), (Birds, 2), (Body, 2), (Might, 1), (Beasts, 1));          // the egg, the nestling, the wounded thing
        t.Add<SoldieryModusMentis>((War, 3), (Rule, 3), (Candor, 2), (Folk, 1), (Stillness, 1), (Plea, 1), (Stores, 1));
        t.Add<SolfegeModusMentis>((Sound, 3), (Beauty, 3), (Measure, 2), (Mechanism, 1), (Inquiry, 1), (Folk, 1), (Sacred, 1));
        t.Add<SpadeworkModusMentis>((Earth, 3), (Might, 3), (Craft, 2), (Farming, 1), (Stone, 1), (Death, 1), (Measure, 1));
        t.Add<SpeleologyModusMentis>((Dark, 3), (Stone, 3), (Water, 2), (Passage, 2), (Sound, 1), (Past, 1));
        t.Add<SpikedGuardModusMentis>((Danger, 3), (Violence, 2), (Stillness, 2), (Might, 2), (Body, 1), (Pride, 1), (Threat, 1));   // holds ground; the blow is the attacker's to walk into
        t.Add<SpiteModusMentis>((Wrath, 3), (Pride, 2), (Past, 2), (Folk, 2), (Threat, 1), (Mirth, 1), (Stillness, 1));
        t.Add<SpoorEyeModusMentis>((Hunt, 3), (Sight, 3), (Inquiry, 2), (Beasts, 1), (Earth, 1), (Plants, 1), (Stone, 1));   // by eye and inference, no nose
        t.Add<SpoorReadingModusMentis>((Hunt, 3), (Scent, 2), (Sight, 2), (Beasts, 2), (Inquiry, 1), (Earth, 1), (Plants, 1));
        t.Add<StalkingModusMentis>((Hunt, 3), (Stealth, 3), (Stillness, 2), (Sight, 2), (Agility, 1), (Beasts, 1));
    }
}
