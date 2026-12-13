namespace Cathedral.Game.Narrative.Fit;

using Cathedral.Game.Narrative.ModiMentis;
using static Cathedral.Game.Narrative.Fit.Aspect;

public static partial class MindAffinities
{
    static partial void FillA(ProfileTable<ModusMentis> t)
    {
        t.Add<AbsolutionModusMentis>((Comfort, 3), (Sacred, 3), (Candor, 2), (Sorrow, 1), (Folk, 1), (Rule, 1), (Care, 1));   // Rule: the penance that fits
        // Its matter is the plate and the table it pushes back from; the drink is the one thing its description declines outright.
        t.Add<AbstinenceModusMentis>((Food, 3), (Body, 3), (Stillness, 2), (Pride, 2), (Candor, 1), (Home, 1), (Drink, -2));
        t.Add<AcrobaticsModusMentis>((Agility, 3), (Height, 3), (Danger, 2), (Passage, 2), (Body, 1), (Outcast, 1));
        t.AddBroad<AestheticModusMentis>((Beauty, 3), (Sight, 2), (Craft, 1), (Architecture, 1));   // a way of looking at anything
        t.Add<AlchemyModusMentis>((Fire, 3), (Inquiry, 2), (Metal, 2), (Scent, 2), (Secret, 1), (Uncanny, 1), (Craft, 1));
        t.AddBroad<AlgebraicAnalysisModusMentis>((Measure, 3), (Inquiry, 2), (Mechanism, 1), (Letters, 1));   // reduces any situation to a system
        t.Add<AlmanacModusMentis>((Farming, 3), (Measure, 3), (Sky, 2), (Sacred, 2), (Ice, 1), (Plants, 1));   // Sacred: the feasts it dates by
        t.Add<AlmsgivingModusMentis>((Comfort, 3), (Outcast, 3), (Wealth, 2), (Sacred, 1), (Care, 1), (Folk, 1), (Food, 1));
        // Not broad: the wanting has an object (standing), and what gladdens it is named: a skill learned, an introduction, a step up.
        t.Add<AmbitionModusMentis>((Noble, 3), (Folk, 2), (Inquiry, 2), (Rule, 2), (Pride, 2), (Charm, 1));
        t.Add<AmbuscadeModusMentis>((Stealth, 3), (Stillness, 3), (Violence, 2), (War, 1), (Passage, 1), (Hunt, 1), (Danger, 1));
        t.Add<AnatomyLoreModusMentis>((Body, 3), (Death, 2), (Remedy, 2), (Inquiry, 2), (Sight, 1), (Violence, 1), (Danger, 1));
        t.Add<AngleryModusMentis>((Fish, 3), (Water, 3), (Stillness, 2), (Hunt, 2), (Sight, 1), (Deftness, 1));
        t.Add<AnointingModusMentis>((Sacred, 3), (Care, 2), (Body, 2), (Scent, 2), (Death, 1), (Deftness, 1), (Comfort, 1));
        t.Add<AnonymityModusMentis>((Stealth, 3), (Deceit, 3), (Folk, 3), (Cloth, 1), (Passage, 1), (Secret, 1));
        // Against Herblore: the nose first, the poison that must not be mistaken, and no garden.
        t.Add<ApothecaryNoseModusMentis>((Scent, 3), (Remedy, 3), (Plants, 2), (Rot, 2), (Dark, 1), (Forage, 1));
        t.Add<AppraisalModusMentis>((Trade, 3), (Wealth, 3), (Deceit, 2), (Measure, 1), (Sight, 1), (Deftness, 1), (Cloth, 1));   // goods and their price; Deceit: the trick it knows from a bargain
        t.Add<ArcheologyModusMentis>((Past, 3), (Stone, 3), (Earth, 2), (Architecture, 2), (Inquiry, 1), (Death, 1));
        t.Add<ArchitectureModusMentis>((Architecture, 3), (Stone, 2), (Measure, 2), (Inquiry, 2), (Wood, 1), (Craft, 1), (Height, 1));
        t.Add<AristocracyModusMentis>((Noble, 3), (Pride, 3), (Charm, 2), (Rule, 2), (Folk, 1), (Past, 1));
        t.Add<ArithmeticLogicModusMentis>((Measure, 3), (Wealth, 2), (Trade, 2), (Letters, 2), (Inquiry, 2), (Stores, 1));   // counts coin, sacks and columns: a province, unlike Algebraic Analysis
        t.Add<ArmouredWrathModusMentis>((Violence, 3), (Wrath, 3), (Might, 3), (Danger, 2), (Body, 1));
        t.Add<ArmouryLoreModusMentis>((War, 3), (Metal, 3), (Craft, 2), (Trade, 1), (Past, 1), (Sight, 1), (Wealth, 1));
        t.Add<ArmsCareModusMentis>((War, 3), (Craft, 3), (Metal, 2), (Deftness, 2), (Hide, 1), (Sight, 1));   // no Care: that is for what lives
        t.Add<ArsonFireModusMentis>((Fire, 3), (Wood, 2), (Architecture, 2), (Stealth, 2), (Violence, 1), (Danger, 1), (Sky, 1));   // Sky: the draught it reads
        t.Add<AssessmentModusMentis>((Wealth, 3), (Home, 2), (Sight, 2), (Measure, 1), (Rule, 1), (Cloth, 1), (Livestock, 1), (Folk, 1));   // a household's worth from the doorway, for the tax
        t.Add<AstronomyModusMentis>((Sky, 3), (Measure, 3), (Dark, 2), (Passage, 1), (Inquiry, 1), (Sight, 1), (Letters, 1));
        t.Add<AsylumModusMentis>((Sacred, 3), (Rule, 3), (Pride, 2), (Candor, 1), (Outcast, 1), (Danger, 1), (Passage, 1));   // Pride: the one in the doorway who does not bend
        t.Add<AthleticsModusMentis>((Agility, 3), (Might, 3), (Body, 2), (Height, 1), (Passage, 1), (Pride, 1), (Play, 1));
        t.Add<AuguryModusMentis>((Uncanny, 3), (Birds, 3), (Sky, 2), (Folk, 2), (Sacred, 1), (Body, 1));   // Folk: half of it is reading the people who ask
        t.Add<AvariceModusMentis>((Wealth, 3), (Stores, 3), (Measure, 3), (Trade, 2), (Candor, 1));
        t.Add<AweModusMentis>((Height, 3), (Sky, 3), (Sea, 2), (Stillness, 2), (Sight, 2));
        t.Add<BacktrailModusMentis>((Scent, 3), (Passage, 3), (Home, 2), (Hunt, 2), (Earth, 1), (Past, 1));
        t.Add<BalanceModusMentis>((Agility, 3), (Passage, 3), (Body, 2), (Might, 2), (Height, 1), (Water, 1));   // Might: the load carried over the hips
        t.Add<BanterModusMentis>((Mirth, 3), (Folk, 3), (Charm, 2), (Drink, 2), (Sound, 1), (Inquiry, 1));
        t.Add<BargainingModusMentis>((Trade, 3), (Deceit, 2), (Wealth, 2), (Measure, 1), (Folk, 1), (Charm, 1), (Pride, 1), (Plea, 1));
        t.Add<BarrackWitModusMentis>((War, 3), (Mirth, 3), (Folk, 2), (Wrath, 1), (Charm, 1), (Drink, 1), (Candor, 1));
        t.Add<BastionEyeModusMentis>((War, 3), (Sight, 3), (Danger, 2), (Architecture, 1), (Passage, 1), (Height, 1), (Stillness, 1));
        t.Add<BattlecraftModusMentis>((War, 3), (Violence, 3), (Danger, 2), (Might, 2), (Rule, 1), (Measure, 1));
        t.Add<BeachcombingModusMentis>((Sea, 3), (Forage, 3), (Fish, 2), (Wealth, 1), (Wood, 1), (Stone, 1), (Sight, 1));   // shells, amber, driftwood, shingle
        t.Add<BearingModusMentis>((Pride, 3), (Body, 3), (Stillness, 2), (Candor, 2), (Folk, 1), (Rule, 1));   // no Noble: "the rank no one can strip" is not rank
        t.Add<BeastCallModusMentis>((Sound, 3), (Birds, 3), (Beasts, 2), (Care, 2), (Stillness, 1), (Comfort, 1));
        t.Add<BeastSenseModusMentis>((Beasts, 3), (Livestock, 3), (Care, 2), (Body, 1), (Scent, 1), (Sound, 1), (Danger, 1));
        t.Add<BeggaryModusMentis>((Plea, 3), (Outcast, 3), (Folk, 2), (Wealth, 1), (Passage, 1), (Candor, 1), (Sight, 1));
        t.Add<BellRingingModusMentis>((Sound, 3), (Might, 2), (Mechanism, 2), (Sacred, 1), (Death, 1), (Measure, 1), (Height, 1), (Danger, 1));   // the knell, the changes counted, the alarm
        t.Add<BerryingModusMentis>((Forage, 3), (Plants, 3), (Food, 2), (Deftness, 2), (Trees, 1), (Farming, 1));
        t.Add<BilletingModusMentis>((Home, 3), (Threat, 3), (Rule, 2), (Charm, 2), (War, 1), (Folk, 1));
    }
}
