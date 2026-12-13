namespace Cathedral.Game.Narrative.Fit;

using Cathedral.Game.Narrative.ModiMentis;
using static Cathedral.Game.Narrative.Fit.Aspect;

public static partial class MindAffinities
{
    static partial void FillG(ProfileTable<ModusMentis> t)
    {
        t.Add<MudlarkingModusMentis>((Earth, 3), (Play, 3), (Rot, 2), (Water, 1), (Mirth, 1), (Agility, 1), (Passage, 1));
        t.Add<MurmurModusMentis>((Comfort, 3), (Sound, 2), (Charm, 2), (Stillness, 1), (Sacred, 1), (Secret, 1), (Folk, 1), (Care, 1));
        // A beast's claim on ground: the mark is a warning posted at a boundary.
        t.Add<MuskMarkingModusMentis>((Scent, 3), (Beasts, 3), (Threat, 2), (Passage, 1), (Danger, 1), (Pride, 1), (Rule, 1));
        // Human-nosed and close: the handler's reading of a beast's condition, byre as much as wild.
        t.Add<MuskReadingModusMentis>((Scent, 3), (Beasts, 3), (Livestock, 2), (Body, 2), (Care, 1), (Danger, 1));
        t.Add<MusterModusMentis>((War, 3), (Measure, 3), (Folk, 2), (Letters, 1), (Deceit, 1), (Livestock, 1), (Wealth, 1));
        t.Add<MycologyModusMentis>((Fungi, 3), (Rot, 3), (Forage, 2), (Inquiry, 1), (Scent, 1), (Trees, 1), (Food, 1));
        t.Add<MysticismModusMentis>((Sacred, 3), (Uncanny, 3), (Stillness, 2), (Inquiry, 1), (Sound, 1), (Beauty, 1), (Secret, 1));
        t.Add<MythomaniaModusMentis>((Deceit, 3), (Charm, 3), (Noble, 2), (Pride, 1), (Past, 1), (Folk, 1), (Passage, 1));
        t.Add<NatationModusMentis>((Water, 3), (Agility, 3), (Passage, 2), (Danger, 2), (Body, 1), (Sea, 1));
        t.Add<NauticalJargonModusMentis>((Sea, 3), (Folk, 2), (Candor, 2), (Passage, 2), (Trade, 1), (Cloth, 1), (Drink, 1));
        t.Add<NavigationModusMentis>((Sea, 3), (Sky, 3), (Passage, 2), (Measure, 2), (Letters, 1), (Sight, 1));
        // Not sneaking: the false face of belonging, worn where one is not allowed.
        t.Add<NerveModusMentis>((Deceit, 3), (Stealth, 2), (Secret, 2), (Danger, 2), (Passage, 2), (Rule, 1));
        t.Add<NightEarModusMentis>((Sound, 3), (Dark, 3), (Stillness, 2), (Beasts, 1), (Birds, 1), (Folk, 1), (Danger, 1));
        t.Add<NightwalkingModusMentis>((Dark, 3), (Passage, 3), (Sound, 2), (Architecture, 2), (Home, 1), (Measure, 1));
        t.Add<NuttingModusMentis>((Forage, 3), (Trees, 3), (Food, 2), (Stores, 2), (Beasts, 1), (Plants, 1));
        // Will not give a word it is not sure of: an uncertain promise is a lie to it.
        t.Add<OathmakingModusMentis>((Candor, 3), (Pride, 3), (Stillness, 2), (Inquiry, 2), (Trade, 1), (Folk, 1), (Deceit, -2));
        // A disposition with no province: the hardening that answers its own hurt.
        t.AddBroad<ObduracyModusMentis>((Body, 2), (Pride, 2), (Might, 1), (Danger, 1), (Stillness, 1));
        // Does whatever it is told; "without quarrel" is what it will not do.
        t.AddBroad<ObedienceModusMentis>((Rule, 3), (Plea, 2), (Might, 1), (Craft, 1), (Wrath, -2));
        t.Add<ObsequiesModusMentis>((Death, 3), (Sacred, 3), (Comfort, 2), (Sorrow, 2), (Earth, 1), (Body, 1));
        t.Add<OilPressingModusMentis>((Food, 3), (Craft, 3), (Farming, 2), (Scent, 2), (Mechanism, 1), (Might, 1));
        t.AddBroad<OpenMindednessModusMentis>((Inquiry, 3), (Folk, 2), (Uncanny, 1), (Letters, 1));
        // Rank read without a word: precedence among people, the order of a pack or a herd.
        t.Add<PackSenseModusMentis>((Folk, 3), (Rule, 2), (Noble, 2), (Beasts, 2), (Livestock, 1), (Outcast, 1), (Sight, 1));
        t.Add<PaddlingModusMentis>((Water, 3), (Play, 3), (Agility, 2), (Stone, 1), (Earth, 1), (Passage, 1), (Mirth, 1));
        t.Add<PaddycraftModusMentis>((Farming, 3), (Water, 3), (Earth, 2), (Plants, 1), (Food, 1), (Care, 1), (Mechanism, 1));
        t.Add<PageantryModusMentis>((Noble, 3), (Beauty, 3), (Cloth, 2), (Sound, 1), (Sight, 1), (Rule, 1), (Wealth, 1));
        // A beast's mind: heat shed and breath got back, effort paced against the day's warmth.
        t.Add<PantingModusMentis>((Body, 3), (Stillness, 3), (Sky, 2), (Agility, 2), (Hunt, 1), (Might, 1));
        // Concedes and soothes in front of the hostile; refuses to match the shouting.
        t.Add<ParleyModusMentis>((Comfort, 3), (Plea, 3), (Danger, 2), (Candor, 1), (Inquiry, 1), (Folk, 1), (Charm, 1), (Wrath, -2));
        t.AddBroad<PatienceModusMentis>((Stillness, 3), (Hunt, 2), (Might, 1), (Farming, 1));
        t.Add<PatrolModusMentis>((Passage, 3), (Folk, 3), (Rule, 2), (Sight, 1), (War, 1), (Outcast, 1), (Danger, 1));
        t.Add<PeasantryModusMentis>((Farming, 3), (Livestock, 3), (Might, 2), (Earth, 1), (Home, 1), (Craft, 1), (Folk, 1));
        t.Add<PedagogyModusMentis>((Inquiry, 3), (Letters, 2), (Folk, 2), (Comfort, 2), (Care, 1), (Candor, 1), (Body, 1));
        t.Add<PerfumeryModusMentis>((Scent, 3), (Plants, 3), (Craft, 2), (Body, 1), (Cloth, 1), (Forage, 1), (Deceit, 1));
        t.Add<PetitioningModusMentis>((Plea, 3), (Noble, 3), (Rule, 3), (Charm, 1), (Past, 1), (Stillness, 1));
        t.Add<PetrichorModusMentis>((Scent, 3), (Sky, 3), (Earth, 3), (Farming, 2), (Water, 1));
        // The small lift at a fair or a stall: unseen first, where the cutpurse is deft first.
        t.Add<PettyThiefModusMentis>((Theft, 3), (Stealth, 3), (Deftness, 2), (Wealth, 1), (Trade, 1), (Folk, 1), (Outcast, 1));
        t.Add<PhilosophyModusMentis>((Inquiry, 3), (Candor, 2), (Letters, 2), (Folk, 2), (Rule, 2), (Stillness, 1));
        // Pained by every hurt it sees.
        t.Add<PhysicModusMentis>((Remedy, 3), (Body, 3), (Care, 2), (Inquiry, 2), (Plants, 1), (Comfort, 1), (Violence, -2));
        t.Add<PhysiognomyModusMentis>((Body, 3), (Folk, 3), (Sight, 2), (Inquiry, 1), (Deceit, 1), (Craft, 1), (Secret, 1));
        t.Add<PidginModusMentis>((Trade, 3), (Folk, 3), (Passage, 2), (Sea, 1), (Charm, 1), (Mirth, 1), (Measure, 1));
        // "That is not for me to take", and sickened by a killing.
        t.Add<PietyModusMentis>((Sacred, 3), (Stillness, 2), (Candor, 2), (Plea, 2), (Comfort, 1), (Beauty, 1), (Folk, 1), (Theft, -2), (Violence, -2));
        t.Add<PilgrimageModusMentis>((Passage, 3), (Sacred, 3), (Might, 2), (Sky, 1), (Body, 1), (Pride, 1), (Danger, 1));
        t.Add<PilotageModusMentis>((Sea, 3), (Danger, 3), (Passage, 2), (Stone, 1), (Earth, 1), (Sight, 1), (Secret, 1));
        // Honest on purpose: names the flaw, holds the one price.
        t.Add<PlainDealingModusMentis>((Trade, 3), (Candor, 3), (Pride, 2), (Wealth, 2), (Measure, 1), (Folk, 1), (Deceit, -3));
        t.Add<PlantershipModusMentis>((Farming, 3), (Measure, 3), (Trade, 2), (Wealth, 1), (Rule, 1), (Letters, 1), (Might, 1));
        t.Add<PlayfulnessModusMentis>((Play, 3), (Mirth, 3), (Agility, 2), (Water, 1), (Trees, 1), (Livestock, 1), (Earth, 1));
        // Cold water as a dare: the cold is as much the point as the swim.
        t.Add<PlungeModusMentis>((Water, 3), (Ice, 3), (Agility, 2), (Danger, 2), (Play, 1), (Height, 1));
    }
}
