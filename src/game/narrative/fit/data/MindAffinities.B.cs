namespace Cathedral.Game.Narrative.Fit;

using Cathedral.Game.Narrative.ModiMentis;
using static Cathedral.Game.Narrative.Fit.Aspect;

public static partial class MindAffinities
{
    static partial void FillB(ProfileTable<ModusMentis> t)
    {
        t.Add<BirdsongModusMentis>((Birds, 3), (Sound, 3), (Trees, 2), (Stillness, 2), (Danger, 1), (Beasts, 1));
        t.Add<BlanchingModusMentis>((Fungi, 3), (Dark, 3), (Farming, 2), (Plants, 1), (Forage, 1), (Rot, 1), (Scent, 1));
        t.Add<BloodlinesModusMentis>((Livestock, 3), (Past, 2), (Care, 2), (Body, 2), (Beasts, 1), (Measure, 1), (Inquiry, 1));
        t.Add<BloodLustModusMentis>((Violence, 3), (Danger, 3), (Body, 2), (Wrath, 2), (Might, 1), (Beasts, 1));
        t.Add<BoastingModusMentis>((Pride, 3), (Folk, 3), (Deceit, 2), (Threat, 2), (Charm, 1), (Danger, 1));
        t.Add<BonesettingModusMentis>((Body, 3), (Remedy, 3), (Might, 2), (Deftness, 2), (Care, 2));
        t.Add<BookkeepingModusMentis>((Measure, 3), (Letters, 3), (Wealth, 2), (Inquiry, 2), (Trade, 1), (Theft, 1));
        t.Add<BouquetModusMentis>((Scent, 3), (Drink, 3), (Stores, 2), (Rot, 1), (Dark, 1), (Food, 1), (Trade, 1));
        t.Add<BrandingModusMentis>((Livestock, 3), (Metal, 2), (Fire, 2), (Might, 2), (Body, 1), (Theft, 1), (Deftness, 1));   // Theft: it knows a changed brand
        t.Add<BrawlingModusMentis>((Violence, 3), (Might, 3), (Danger, 2), (Wrath, 2), (Body, 1), (Outcast, 1));
        t.Add<BrewcraftModusMentis>((Drink, 3), (Craft, 3), (Scent, 2), (Farming, 1), (Forage, 1), (Stillness, 1), (Trade, 1));
        t.Add<BriberyModusMentis>((Wealth, 3), (Charm, 2), (Deceit, 2), (Secret, 2), (Rule, 2), (Folk, 1));
        t.Add<BrineSenseModusMentis>((Sea, 3), (Scent, 3), (Fish, 2), (Sky, 2), (Rot, 1), (Food, 1));
        t.Add<BrokerageModusMentis>((Trade, 3), (Folk, 3), (Charm, 2), (Wealth, 2), (Stores, 1), (Secret, 1));
        t.Add<BruteForceModusMentis>((Might, 3), (Violence, 3), (Architecture, 2), (Stores, 1), (Mechanism, 1), (Danger, 1), (Wrath, 1), (Deftness, -2));   // "why pick a lock": contempt for the delicate hand
        t.Add<BurrowingModusMentis>((Earth, 3), (Dark, 3), (Might, 2), (Beasts, 2), (Stealth, 1), (Danger, 1));   // Beasts: dens
        t.Add<BushcraftModusMentis>((Fire, 3), (Wood, 2), (Trees, 2), (Sky, 2), (Forage, 1), (Craft, 1), (Passage, 1));
        t.Add<BuskingModusMentis>((Folk, 3), (Sound, 3), (Mirth, 2), (Charm, 1), (Wealth, 1), (Beauty, 1), (Plea, 1));   // Plea: the hat passed
        t.Add<ButcheryModusMentis>((Body, 3), (Food, 2), (Death, 2), (Deftness, 2), (Violence, 1), (Livestock, 1), (Beasts, 1));
        t.Add<ByreSenseModusMentis>((Livestock, 3), (Scent, 3), (Rot, 2), (Care, 2), (Body, 1), (Inquiry, 1));
        t.Add<CalligraphyModusMentis>((Letters, 3), (Beauty, 3), (Deftness, 2), (Sight, 2), (Craft, 1), (Deceit, 1));   // Deceit: it tells a forged hand
        t.Add<CanecraftModusMentis>((Farming, 3), (Might, 3), (Plants, 2), (Forage, 2), (Deftness, 1), (Craft, 1));
        t.Add<CardSharpingModusMentis>((Deceit, 3), (Play, 3), (Deftness, 2), (Wealth, 2), (Folk, 1), (Outcast, 1));
        t.Add<CarousalModusMentis>((Drink, 3), (Mirth, 3), (Folk, 2), (Charm, 1), (Sound, 1), (Play, 1), (Secret, 1));   // Secret: what a loosened room lets slip
        t.Add<CarrionSenseModusMentis>((Death, 3), (Scent, 3), (Rot, 3), (Food, 1), (Danger, 1), (Forage, 1));
        t.Add<CartingModusMentis>((Passage, 3), (Livestock, 2), (Sight, 2), (Stores, 2), (Mechanism, 1), (Measure, 1), (Earth, 1));
        t.Add<CartographyModusMentis>((Passage, 3), (Measure, 3), (Sight, 2), (Letters, 2), (Architecture, 1), (Inquiry, 1));
        t.AddBroad<CautionModusMentis>((Danger, 3), (Stillness, 2), (Sight, 2), (Violence, -3));   // it notices danger and leaves it alone: never the blow
        t.Add<CellarcraftModusMentis>((Stores, 3), (Rot, 3), (Food, 2), (Vermin, 1), (Scent, 1), (Drink, 1), (Dark, 1));
        t.Add<ChandleryModusMentis>((Craft, 3), (Fire, 3), (Scent, 2), (Stillness, 1), (Trade, 1), (Forage, 1), (Deftness, 1));   // Fire: candles and the hot vat
        t.Add<ChantModusMentis>((Sacred, 3), (Sound, 3), (Beauty, 2), (Folk, 1), (Architecture, 1), (Stillness, 1), (Comfort, 1));
        t.Add<CharnelSenseModusMentis>((Death, 3), (Scent, 3), (Body, 2), (Violence, 2), (Rot, 1), (Inquiry, 1));   // blood and how it was done, where Carrion Sense has rot and what is left to eat
        t.Add<ChasingModusMentis>((Hunt, 3), (Agility, 3), (Livestock, 2), (Play, 2), (Beasts, 1), (Birds, 1));
        t.AddBroad<ChildhoodMemoryModusMentis>((Play, 3), (Past, 2), (Home, 2));   // the childhood carried, not recalled
        t.AddBroad<ChildhoodReminescenceModusMentis>((Past, 3), (Play, 2), (Stillness, 2));   // the only mind of the opening: no aversion, it must look at anything
        t.Add<CivicPrideModusMentis>((Folk, 3), (Passage, 3), (Architecture, 2), (Past, 2), (Sound, 1), (Trade, 1));   // streets, walls, bells, the market cross
        t.Add<ClairvoyanceModusMentis>((Uncanny, 3), (Secret, 3), (Sight, 2), (Sacred, 2), (Dark, 1), (Stillness, 1));
        t.Add<ClamberingModusMentis>((Height, 3), (Agility, 3), (Trees, 2), (Stone, 2), (Wood, 1), (Sight, 1));
        t.AddBroad<ClenchedGritModusMentis>((Body, 3), (Might, 2), (Danger, 2));   // endurance carries any task: a disposition, not a province
        t.Add<ClerkshipModusMentis>((Letters, 3), (Rule, 3), (Measure, 2), (Deftness, 2), (Wealth, 1), (Trade, 1));
        t.Add<CloisterSilenceModusMentis>((Sound, 3), (Stillness, 3), (Sacred, 2), (Folk, 2), (Home, 1), (Secret, 1));
        t.Add<CobblingModusMentis>((Hide, 3), (Craft, 3), (Deftness, 2), (Folk, 1), (Trade, 1), (Cloth, 1), (Body, 1));
        t.Add<CoinEyeModusMentis>((Wealth, 3), (Deceit, 2), (Inquiry, 2), (Metal, 2), (Measure, 1), (Trade, 1), (Sight, 1));
        t.Add<ColdBloodModusMentis>((Violence, 3), (Body, 2), (Death, 2), (Deftness, 2), (Danger, 2), (War, 1));   // the clean blow, where Brawling has Might and Blood Lust has Wrath
        t.Add<ComelinessModusMentis>((Beauty, 3), (Charm, 3), (Body, 2), (Folk, 2), (Sight, 1), (Pride, 1));
        t.Add<ComradeshipModusMentis>((Folk, 3), (Care, 3), (War, 2), (Body, 2), (Comfort, 2));
    }
}
