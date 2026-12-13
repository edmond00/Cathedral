namespace Cathedral.Game.Narrative.Fit;

using Cathedral.Game.Narrative.ModiMentis;
using static Cathedral.Game.Narrative.Fit.Aspect;

public static partial class MindAffinities
{
    static partial void FillK(ProfileTable<ModusMentis> t)
    {
        t.Add<TrufflingModusMentis>((Fungi, 3), (Forage, 3), (Waste, 2), (Earth, 1), (Food, 1), (Scent, 1), (Deftness, 1));
        t.Add<TumblingModusMentis>((Agility, 3), (Play, 3), (Mirth, 2), (Height, 2), (Body, 1), (Plants, 1));   // the bank's top and the way down it; grass and hay
        t.Add<TurfcuttingModusMentis>((Earth, 3), (Might, 2), (Fire, 2), (Measure, 2), (Water, 1), (Plants, 1), (Stores, 1));   // fuel, reckoned against a winter
        t.Add<TuskHuntingModusMentis>((Ice, 3), (Forage, 3), (Wealth, 2), (Earth, 2), (Past, 1), (Death, 1));
        t.Add<UppercutModusMentis>((Violence, 3), (Might, 3), (Body, 2), (Agility, 2), (Danger, 2));
        t.Add<UsuryModusMentis>((Wealth, 3), (Measure, 3), (Trade, 2), (Folk, 2), (Threat, 2));   // what to take when they cannot pay
        t.Add<VagabondageModusMentis>((Passage, 3), (Outcast, 3), (Folk, 2), (Plea, 1), (Deceit, 1), (Stealth, 1), (Food, 1));
        t.Add<ValorModusMentis>((Danger, 3), (Violence, 2), (War, 2), (Folk, 2), (Might, 1), (Candor, 1), (Care, 1));   // Care: the people behind
        t.Add<VanitasModusMentis>((Wealth, 3), (Beauty, 3), (Cloth, 2), (Metal, 1), (Noble, 1), (Theft, 1), (Trade, 1));
        t.Add<VantageModusMentis>((Height, 3), (Sight, 3), (Passage, 2), (Agility, 2), (Inquiry, 1), (Fire, 1));   // Fire: smoke read from above
        t.Add<VaultingModusMentis>((Agility, 3), (Passage, 3), (Danger, 2), (Might, 1), (Architecture, 1), (Earth, 1), (Sight, 1));   // fence and low wall, ditch
        t.Add<VeinsightModusMentis>((Stone, 3), (Metal, 3), (Sight, 2), (Inquiry, 2), (Dark, 1), (Measure, 1));   // the knowledge half: no Might
        t.Add<VibrissaeModusMentis>((Dark, 3), (Passage, 3), (Architecture, 2), (Measure, 2), (Sky, 1), (Danger, 1));   // the gap and its width, the wall, the draught
        t.AddBroad<VigilanceModusMentis>((Danger, 3), (Sight, 2), (War, 2));   // alertness: turns to anything, for the threat in it
        t.Add<VigilModusMentis>((Stillness, 3), (Dark, 3), (Sacred, 2), (Death, 2), (Sound, 1), (Fire, 1));
        t.AddBroad<VigorModusMentis>((Might, 3), (Agility, 2), (Body, 2));   // a surplus that meets any effort
        t.Add<VinicultureModusMentis>((Farming, 3), (Plants, 2), (Drink, 2), (Scent, 2), (Deftness, 1), (Care, 1), (Forage, 1));
        t.Add<VoyageModusMentis>((Passage, 3), (Might, 2), (Agility, 2), (Body, 2), (Sky, 1), (Stores, 1), (Stillness, 1));   // endures the road: stamina, wear, supplies
        t.Add<WanderlustModusMentis>((Passage, 3), (Sea, 2), (Inquiry, 2), (Sight, 2), (Sky, 1), (Height, 1), (Past, 1), (Home, -2));   // restless where it is comfortable
        t.Add<WarWearinessModusMentis>((Death, 3), (War, 3), (Body, 2), (Sorrow, 2), (Folk, 1), (Past, 1));   // sees the dead and the wounds; tired of it, not turned from it
        t.Add<WatchkeepingModusMentis>((Stillness, 3), (War, 2), (Dark, 2), (Sound, 2), (Danger, 2), (Sight, 1));
        t.Add<WaterBearingModusMentis>((Water, 3), (Might, 3), (Agility, 2), (Folk, 1), (Stores, 1), (Passage, 1), (Rot, 1));   // Rot: the well gone bad
        t.Add<WaterlineModusMentis>((Water, 3), (Sight, 3), (Passage, 2), (Danger, 2), (Measure, 1), (Earth, 1));
        t.Add<WaterVoiceModusMentis>((Water, 3), (Sound, 3), (Passage, 2), (Danger, 1), (Stone, 1), (Stillness, 1), (Past, 1));   // Past: the note since yesterday
        t.Add<WayfaringModusMentis>((Passage, 3), (Sky, 2), (Earth, 2), (Measure, 2), (Body, 1), (Agility, 1), (Water, 1));   // reads the road: ground, weather, leagues owed
        t.AddBroad<WearReadingModusMentis>((Past, 3), (Craft, 2), (Sight, 2));   // an eye for what any thing has been through
        t.Add<WeatherEarModusMentis>((Sky, 3), (Sound, 3), (Measure, 2), (Danger, 2), (Birds, 1), (Stillness, 1));
        t.Add<WeaveReadingModusMentis>((Cloth, 3), (Trade, 2), (Folk, 2), (Wealth, 2), (Sight, 1), (Craft, 1), (Inquiry, 1));
        t.Add<WeepingModusMentis>((Sorrow, 3), (Comfort, 2), (Candor, 2), (Folk, 2), (Body, 1), (Death, 1), (Plea, 1), (Deceit, -2));   // the face that refused every lesson in lying
        t.Add<WheedlingModusMentis>((Plea, 3), (Charm, 2), (Folk, 2), (Outcast, 2), (Wealth, 1), (Food, 1), (Deceit, 1));
        t.Add<WhirligigModusMentis>((Play, 3), (Deftness, 3), (Mechanism, 2), (Agility, 1), (Measure, 1), (Home, 1), (Mirth, 1));
        t.Add<WhistlingModusMentis>((Sound, 3), (Birds, 2), (Beauty, 2), (Secret, 2), (Folk, 2), (Deceit, 1));   // tunes, calls, signals; the call that is no bird
        t.Add<WhittlecraftModusMentis>((Wood, 3), (Deftness, 3), (Craft, 2), (Stillness, 2), (Beauty, 1), (Sight, 1));
        t.Add<WindReadingModusMentis>((Sky, 3), (Scent, 3), (Hunt, 2), (Fire, 1), (Danger, 1), (Beasts, 1), (Stealth, 1));   // who is downwind of whom
        t.Add<WinnowingModusMentis>((Farming, 3), (Sky, 3), (Food, 2), (Sound, 1), (Stillness, 1), (Deftness, 1), (Craft, 1));
        t.Add<WithdrawalModusMentis>((Passage, 3), (Danger, 3), (War, 2), (Sight, 2), (Agility, 1), (Architecture, 1));   // the way out, marked on the way in
        t.Add<WoodcraftModusMentis>((Wood, 3), (Craft, 3), (Trees, 2), (Deftness, 1), (Measure, 1), (Architecture, 1), (Trade, 1));
        t.Add<WorldlinessModusMentis>((Folk, 3), (Charm, 3), (Passage, 2), (Trade, 2), (Sea, 1), (Comfort, 1));
        t.AddBroad<WorryTheBoneModusMentis>((Stillness, 3), (Might, 2), (Death, 1), (Deftness, 1));   // stubbornness for any task that yields to persistence
        t.Add<ZealModusMentis>((Sacred, 3), (Candor, 3), (Wrath, 2), (Pride, 2), (Threat, 1), (Folk, 1), (Deceit, -2));   // cannot let a falsehood pass
    }
}
