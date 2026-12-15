namespace Cathedral.Game.Narrative.Fit;

using Cathedral.Game.Narrative.ModiMentis;
using static Cathedral.Game.Narrative.Fit.Aspect;

public static partial class MindAffinities
{
    static partial void FillE(ProfileTable<ModusMentis> t)
    {
        t.Add<GreedModusMentis>((Wealth, 3), (Theft, 2), (Stores, 2), (Metal, 2), (Trade, 1), (Forage, 1), (Danger, 1));   // a vice with an object: the chest, the vein of ore, the honest gain as well as the seized one
        t.Add<GregariousnessModusMentis>((Folk, 3), (Charm, 3), (Mirth, 2), (Comfort, 2), (Sound, 1), (Inquiry, 1));
        t.Add<GrimaceryModusMentis>((Mirth, 3), (Body, 2), (Folk, 2), (Play, 2), (Deceit, 1), (Wrath, 1), (Comfort, 1));   // the face: mocks (Wrath), soothes a child (Comfort), wears another's (Deceit)
        t.Add<GroomingModusMentis>((Body, 3), (Care, 3), (Remedy, 2), (Deftness, 1), (Vermin, 1), (Stillness, 1), (Beasts, 1));
        t.Add<GrudgekeepingModusMentis>((Past, 3), (Wrath, 3), (Measure, 2), (Folk, 2), (Stillness, 1), (Pride, 1));   // an account of wrongs, kept cold and waited on
        t.AddBroad<GutFeelingModusMentis>((Danger, 3), (Deceit, 2), (Uncanny, 2));
        t.Add<HagiographyModusMentis>((Sacred, 3), (Past, 3), (Death, 2), (Uncanny, 2), (Letters, 1), (Comfort, 1));   // Uncanny: the miracles
        t.Add<HallmarkModusMentis>((Craft, 3), (Sight, 3), (Metal, 2), (Deceit, 2), (Inquiry, 1), (Wood, 1));   // Deceit: the forgery told from what it copies
        t.Add<HallooModusMentis>((Sound, 3), (Stone, 3), (Height, 2), (Architecture, 1), (Dark, 1), (Measure, 1), (Inquiry, 1));   // the shout at rock: gorge, wall, hall
        t.Add<HardLaborModusMentis>((Might, 3), (Earth, 2), (Farming, 2), (Stone, 1), (Wood, 1), (Body, 1), (Stores, 1), (Livestock, 1));   // stable, dock and field: the matter toiled at, thinly
        t.Add<HarvestJoyModusMentis>((Forage, 3), (Stores, 3), (Food, 2), (Farming, 2), (Folk, 1), (Comfort, 1));   // the gladness of the full barn, not the reaping (Harvestry)
        t.Add<HarvestryModusMentis>((Farming, 3), (Forage, 3), (Plants, 2), (Might, 1), (Deftness, 1), (Sky, 1), (Food, 1));   // Sky: in before the rain
        t.Add<HaulageModusMentis>((Might, 3), (Stores, 3), (Passage, 2), (Agility, 1), (Measure, 1), (Body, 1), (Wood, 1));   // the load itself, its weight and balance, and the distance it goes
        t.Add<HawkingModusMentis>((Trade, 3), (Charm, 2), (Mirth, 2), (Sound, 2), (Folk, 2), (Wealth, 1));
        t.Add<HearkeningModusMentis>((Sound, 3), (Folk, 3), (Rule, 2), (Danger, 1), (Deceit, 1), (Care, 1), (Stillness, 1));   // one known voice: its command (Rule), its fear, its lie
        t.Add<HearthlongingModusMentis>((Home, 3), (Fire, 2), (Food, 2), (Sorrow, 2), (Folk, 1), (Care, 1), (Past, 1));
        t.Add<HedgecraftModusMentis>((Plants, 3), (Wood, 2), (Craft, 2), (Livestock, 2), (Farming, 2), (Deftness, 1));   // thorn and stake, laid to keep stock in
        t.Add<HenwiferyModusMentis>((Livestock, 3), (Birds, 2), (Sound, 2), (Care, 2), (Forage, 1), (Food, 1), (Violence, 1));   // Violence 1: the neck wrung quickly
        t.Add<HeraldryModusMentis>((Noble, 3), (Sight, 3), (War, 2), (Deceit, 1), (Beauty, 1), (Cloth, 1), (Folk, 1));
        t.Add<HerbloreModusMentis>((Plants, 3), (Remedy, 3), (Forage, 2), (Scent, 2), (Food, 1), (Farming, 1));
        t.Add<HerdEyeModusMentis>((Livestock, 3), (Sight, 3), (Measure, 2), (Body, 2), (Past, 1), (Folk, 1));   // the count and the one that is wrong; Folk: a crowd taken in the same way
        t.Add<HeresyModusMentis>((Sacred, 3), (Secret, 3), (Inquiry, 2), (Letters, 2), (Deceit, 1), (Danger, 1));
        t.Add<HighSocietyMannersModusMentis>((Noble, 3), (Charm, 3), (Plea, 2), (Folk, 2), (Cloth, 1), (Beauty, 1));   // Plea: the deferring "if I may, my lord"
        t.Add<HollowEarModusMentis>((Sound, 3), (Dark, 3), (Passage, 2), (Architecture, 2), (Stone, 1), (Measure, 1));   // the quiet ear underground: whether it goes on
        t.AddBroad<HomesicknessModusMentis>((Home, 3), (Sorrow, 2), (Past, 2));   // notices everything, as unlike home
        t.Add<HomilyModusMentis>((Sacred, 3), (Candor, 2), (Folk, 2), (Letters, 2), (Threat, 1), (Comfort, 1), (Inquiry, 1));   // the lesson drawn plainly; Threat: the warning
        t.Add<HomingModusMentis>((Passage, 3), (Past, 2), (Sky, 2), (Height, 1), (Home, 1), (Measure, 1), (Dark, 1), (Water, 1));   // the way back held by sun, slope and stream
        t.Add<HoneyHuntingModusMentis>((Food, 3), (Forage, 3), (Vermin, 2), (Birds, 1), (Trees, 1), (Fire, 1), (Danger, 1));   // Vermin: the bees; Fire: the smoking; Danger: the stings
        t.Add<HopLoreModusMentis>((Drink, 3), (Plants, 3), (Farming, 2), (Scent, 2), (Forage, 1), (Trade, 1));
        t.Add<HopscotchModusMentis>((Play, 3), (Agility, 3), (Measure, 2), (Mirth, 1), (Deftness, 1), (Passage, 1), (Stone, 1));   // Stone: the flagged street it is chalked on
        t.Add<HornHookModusMentis>((Violence, 3), (Might, 3), (Danger, 2), (Body, 2), (Beasts, 1), (Death, 1));
        t.Add<HorsemanshipModusMentis>((Livestock, 3), (Agility, 2), (Passage, 2), (Care, 2), (Hide, 1), (Body, 1), (Stillness, 1));   // the seat and the asking; Hide: rein and saddle
        t.Add<HorseSenseModusMentis>((Livestock, 3), (Body, 2), (Sight, 2), (Candor, 2), (Beasts, 1), (Stillness, 1), (Care, 1));   // Candor: the animal that does not lie
        t.Add<HospitalityModusMentis>((Home, 3), (Comfort, 3), (Food, 2), (Care, 2), (Folk, 1), (Charm, 1));
        t.Add<HousewaysModusMentis>((Architecture, 3), (Home, 3), (Passage, 3), (Past, 1), (Secret, 1), (Measure, 1));
        t.Add<HowlingModusMentis>((Sound, 3), (Beasts, 3), (Dark, 2), (Care, 1), (Danger, 1), (Sky, 1), (Sorrow, 1));   // the pack called across the night
        t.Add<HumilityModusMentis>((Plea, 3), (Charm, 3), (Folk, 2), (Comfort, 2), (Candor, 1), (Outcast, 1), (Pride, -3));   // claims less than is due: the boast is what it will not make
        t.Add<HuntModusMentis>((Hunt, 3), (Beasts, 3), (Stealth, 2), (Stillness, 1), (Sight, 1), (Deftness, 1), (Food, 1));
        t.Add<HusbandryModusMentis>((Livestock, 3), (Care, 3), (Farming, 2), (Body, 2), (Forage, 1), (Stillness, 1));
        t.Add<IcecraftModusMentis>((Ice, 3), (Danger, 3), (Sight, 2), (Sound, 1), (Passage, 1), (Inquiry, 1), (Water, 1));
        t.Add<IconographyModusMentis>((Sacred, 3), (Beauty, 3), (Sight, 2), (Past, 2), (Secret, 1), (Stone, 1));   // Secret: the image recut so as to be forgotten
        t.Add<IlluminationModusMentis>((Letters, 3), (Beauty, 3), (Deftness, 2), (Craft, 2), (Sight, 1), (Stillness, 1));
        t.AddBroad<ImpatienceModusMentis>((Craft, 2), (Measure, 2), (Wrath, 2), (Passage, 1), (Stillness, -3));   // a temperament with no province; a wait is the one thing it refuses
        t.Add<IncensingModusMentis>((Sacred, 3), (Scent, 3), (Fire, 2), (Deftness, 2), (Sound, 1), (Folk, 1));
        t.Add<IncisivenessModusMentis>((Violence, 3), (Deftness, 3), (Sight, 2), (Stillness, 1), (Body, 1), (War, 1), (Danger, 1));   // the one placed cut, waited for
        t.Add<InquiryModusMentis>((Inquiry, 3), (Folk, 3), (Secret, 2), (Past, 1), (Charm, 1), (Stillness, 1), (Sound, 1));   // asks people, and listens into the silence after
    }
}
