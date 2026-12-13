namespace Cathedral.Game.Narrative.Fit;

using Cathedral.Game.Narrative.ModiMentis;
using static Cathedral.Game.Narrative.Fit.Aspect;

public static partial class MindAffinities
{
    static partial void FillH(ProfileTable<ModusMentis> t)
    {
        t.Add<PoetryModusMentis>((Beauty, 3), (Letters, 2), (Sound, 2), (Sky, 2), (Water, 1), (Dark, 1), (Sorrow, 1));   // an art of words, so not broad: rain, shadow, rhythm
        t.Add<PoisoningModusMentis>((Rot, 3), (Stealth, 2), (Food, 2), (Drink, 2), (Violence, 1), (Deceit, 1), (Scent, 1));
        t.Add<PomologyModusMentis>((Trees, 3), (Farming, 3), (Food, 2), (Past, 1), (Rot, 1), (Sight, 1), (Care, 1));
        t.Add<PotcraftModusMentis>((Earth, 3), (Craft, 3), (Fire, 2), (Deftness, 2), (Mechanism, 1), (Stores, 1));
        t.Add<PotholingModusMentis>((Dark, 3), (Stone, 3), (Agility, 2), (Passage, 1), (Height, 1), (Inquiry, 1), (Secret, 1));   // a squeeze, not a sneak: no Stealth
        t.Add<PounceModusMentis>((Hunt, 3), (Agility, 3), (Stillness, 2), (Vermin, 1), (Birds, 1), (Beasts, 1), (Sight, 1));
        t.Add<PrecedenceModusMentis>((Noble, 3), (Folk, 3), (Rule, 2), (Home, 1), (Sacred, 1), (Sight, 1), (Pride, 1));
        t.Add<PredatorModusMentis>((Hunt, 3), (Beasts, 2), (Stealth, 2), (Violence, 2), (Stillness, 1), (Danger, 1), (Sight, 1));
        t.Add<PrideModusMentis>((Pride, 3), (Folk, 3), (Wrath, 2), (Candor, 2), (Threat, 1), (Noble, 1), (Plea, -3));   // goes hungry rather than ask from below
        t.AddBroad<ProsaicGrammarModusMentis>((Letters, 3), (Beauty, 2), (Noble, 1), (Inquiry, 1));   // a manner of sentence with no topic of its own
        t.AddBroad<ProvenanceModusMentis>((Inquiry, 3), (Past, 2), (Craft, 1), (Theft, 1));   // an eye for any object: how it got here
        t.Add<ProvisioningModusMentis>((Stores, 3), (Food, 3), (Measure, 2), (Trade, 1), (War, 1), (Water, 1), (Candor, 1));
        t.Add<ProwlModusMentis>((Stealth, 3), (Sight, 2), (Dark, 2), (Hunt, 2), (Stillness, 1), (Secret, 1), (Agility, 1));
        t.Add<PruningModusMentis>((Trees, 3), (Farming, 2), (Deftness, 2), (Care, 2), (Wood, 2), (Craft, 1));
        t.Add<PugilitasModusMentis>((Violence, 3), (Agility, 2), (Body, 2), (Might, 2), (Danger, 2), (Sight, 1));
        t.Add<PuppetTheatherModusMentis>((Play, 3), (Mirth, 3), (Deceit, 2), (Deftness, 1), (Folk, 1), (Charm, 1), (Sound, 1));
        t.Add<QuickeningModusMentis>((Livestock, 3), (Farming, 3), (Trade, 2), (Earth, 1), (Body, 1), (Plants, 1), (Care, 1));
        t.Add<RageModusMentis>((Violence, 3), (Wrath, 3), (Might, 2), (Danger, 2), (War, 1), (Body, 1));
        t.Add<RankModusMentis>((War, 3), (Rule, 3), (Threat, 2), (Plea, 2), (Candor, 1), (Folk, 1));   // down, up and across the chain
        t.Add<RatcatcherModusMentis>((Vermin, 3), (Hunt, 3), (Home, 2), (Stores, 1), (Rot, 1), (Sight, 1), (Inquiry, 1));
        t.Add<ReceivingModusMentis>((Trade, 3), (Theft, 3), (Wealth, 2), (Outcast, 1), (Secret, 1), (Deceit, 1), (Candor, 1));
        t.AddBroad<RecklessnessModusMentis>((Danger, 3), (Agility, 2), (Violence, 1), (Height, 1), (Stillness, -2));   // moves before the doubt arrives: it does not wait
        t.AddBroad<RecollectionModusMentis>((Past, 3), (Scent, 2), (Home, 1), (Sound, 1));
        t.Add<RelicLoreModusMentis>((Sacred, 3), (Past, 3), (Death, 2), (Inquiry, 1), (Remedy, 1), (Wealth, 1), (Trade, 1));
        t.Add<RelishModusMentis>((Food, 3), (Drink, 3), (Scent, 3), (Rot, 1), (Deceit, 1), (Inquiry, 1));
        t.Add<RendingGripModusMentis>((Violence, 3), (Might, 3), (Body, 2), (Hunt, 1), (Cloth, 1), (Stores, 1), (Beasts, 1));   // prey, and rope, sacking, baskets alike
        t.AddBroad<ResolveModusMentis>((Might, 3), (Passage, 2), (Danger, 1), (Agility, 1));
        t.Add<RetracingModusMentis>((Passage, 3), (Past, 3), (Sight, 2), (Architecture, 1), (Home, 1), (Sound, 1), (Scent, 1));
        t.Add<ReverenceModusMentis>((Sacred, 3), (Death, 3), (Stillness, 2), (Passage, 1), (Sound, 1), (Past, 1), (Care, 1), (Theft, -3));   // does not take what is there
        t.Add<RhetoricModusMentis>((Charm, 3), (Inquiry, 3), (Folk, 2), (Rule, 1), (Letters, 1), (Pride, 1), (Candor, 1));
        t.Add<RiggingModusMentis>((Height, 3), (Agility, 3), (Sea, 2), (Deftness, 1), (Cloth, 1), (Danger, 1), (Play, 1));
        t.Add<RipeloreModusMentis>((Farming, 3), (Food, 2), (Livestock, 2), (Scent, 2), (Forage, 1), (Rot, 1), (Plants, 1));
        t.Add<RivalReadingModusMentis>((Danger, 3), (Beasts, 2), (War, 2), (Body, 2), (Sight, 1), (Violence, 1), (Measure, 1));
        t.Add<RooftopsModusMentis>((Height, 3), (Agility, 3), (Architecture, 2), (Passage, 2), (Stealth, 1), (Danger, 1));
        t.Add<RopingModusMentis>((Livestock, 3), (Hunt, 2), (Deftness, 2), (Might, 1), (Cloth, 1), (Sight, 1), (Beasts, 1), (Care, 1));   // a catch more than a taming
        t.Add<RoteModusMentis>((Sacred, 3), (Rule, 2), (Letters, 2), (Past, 2), (Candor, 1), (Plea, 1), (Inquiry, 1));
        t.Add<RuinationModusMentis>((Violence, 3), (Might, 2), (Craft, 2), (Architecture, 2), (Fire, 1), (Wood, 1), (Mechanism, 1));   // made things coming apart, not people
        t.Add<RuinSenseModusMentis>((Past, 3), (Architecture, 2), (Rot, 2), (Inquiry, 2), (Plants, 1), (Home, 1), (Waste, 1));
        t.Add<RustlingModusMentis>((Livestock, 3), (Theft, 3), (Stealth, 2), (Dark, 1), (Deceit, 1), (Trade, 1), (Outcast, 1));
        t.Add<SacrilegeModusMentis>((Sacred, 3), (Theft, 3), (Danger, 2), (Wealth, 1), (Outcast, 1), (Violence, 1), (Death, 1));
        t.Add<SaddleryModusMentis>((Hide, 3), (Craft, 3), (Deftness, 2), (Livestock, 2), (Trade, 1), (Cloth, 1));
        t.Add<SailmakingModusMentis>((Cloth, 3), (Craft, 3), (Sea, 2), (Deftness, 2), (Trade, 1), (Sky, 1));
        t.Add<SalvageModusMentis>((Sea, 3), (Forage, 3), (Stores, 2), (Wealth, 1), (Wood, 1), (Agility, 1), (Metal, 1));
        t.Add<SandCastlesModusMentis>((Play, 3), (Earth, 3), (Architecture, 2), (Craft, 1), (Sea, 1), (Water, 1), (War, 1));
        t.Add<SandcraftModusMentis>((Waste, 3), (Sky, 2), (Passage, 2), (Earth, 2), (Stone, 1), (Water, 1), (Plants, 1));
        t.AddBroad<SangfroidModusMentis>((Danger, 3), (Stillness, 2), (Violence, 1), (War, 1));
    }
}
