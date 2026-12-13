namespace Cathedral.Game.Narrative.Fit;

using Cathedral.Game.Narrative.ModiMentis;
using static Cathedral.Game.Narrative.Fit.Aspect;

public static partial class MindAffinities
{
    static partial void FillC(ProfileTable<ModusMentis> t)
    {
        t.Add<CondolenceModusMentis>((Comfort, 3), (Sorrow, 3), (Death, 2), (Folk, 1), (Stillness, 1), (Care, 1), (Candor, 1));
        t.Add<ConfessionModusMentis>((Candor, 3), (Secret, 2), (Folk, 2), (Inquiry, 2), (Sound, 1), (Comfort, 1), (Sacred, 1));
        // Restraint is a disposition toward anything; the second cup is what it declines.
        t.AddBroad<ContinenceModusMentis>((Stillness, 3), (Pride, 2), (Candor, 2), (Drink, -2));
        // It aches after every blow, so it will not think of the next one.
        t.Add<ContritionModusMentis>((Sorrow, 3), (Plea, 2), (Candor, 2), (Sacred, 2), (Comfort, 1), (Care, 1), (Death, 1), (Violence, -2));
        t.Add<CookeryModusMentis>((Food, 3), (Fire, 2), (Scent, 2), (Craft, 2), (Plants, 1), (Forage, 1), (Trade, 1));
        // Farming timber: the standing wood and the cut pole both, and the cycle between.
        t.Add<CoppicingModusMentis>((Trees, 3), (Wood, 3), (Farming, 2), (Care, 1), (Deftness, 1), (Might, 1), (Stillness, 1));
        t.Add<CopyingModusMentis>((Letters, 3), (Deftness, 3), (Sight, 2), (Craft, 2), (Stillness, 1), (Measure, 1));
        t.Add<CossetingModusMentis>((Care, 3), (Beasts, 3), (Livestock, 2), (Comfort, 2), (Charm, 1), (Stillness, 1));
        // A beast's mind: the tail that balances a heavy body and times its lash.
        t.Add<CounterweightModusMentis>((Agility, 3), (Might, 3), (Violence, 2), (Body, 1), (Stillness, 1), (Danger, 1), (Earth, 1));
        t.Add<CourtesyModusMentis>((Charm, 3), (Folk, 3), (Noble, 2), (Comfort, 2), (Plea, 1), (Home, 1));
        t.Add<CovetousnessModusMentis>((Wealth, 3), (Trade, 3), (Beauty, 2), (Theft, 2), (Folk, 1), (Sight, 1));
        t.Add<CreatureLoreModusMentis>((Beasts, 3), (Birds, 3), (Vermin, 2), (Inquiry, 2), (Fish, 1), (Livestock, 1));
        // The room's mood by its noise: more of the crowd than Eavesdropping, less of the secret.
        t.Add<CrowdMurmurModusMentis>((Sound, 3), (Folk, 3), (Secret, 2), (Stealth, 1), (Deceit, 1), (Danger, 1), (Inquiry, 1));
        // Mercy is waste to it: it presses where another would ease off.
        t.Add<CrueltyModusMentis>((Threat, 3), (Violence, 3), (Folk, 2), (Body, 2), (Rule, 1), (Vermin, 1), (Comfort, -2));
        t.AddBroad<CuriosityModusMentis>((Inquiry, 3), (Secret, 2), (Mechanism, 1), (Past, 1));
        t.Add<CutpurseModusMentis>((Theft, 3), (Deftness, 3), (Stealth, 2), (Wealth, 2), (Folk, 1), (Outcast, 1));
        t.Add<DairycraftModusMentis>((Food, 3), (Livestock, 3), (Craft, 2), (Deftness, 1), (Care, 1), (Stores, 1), (Water, 1));
        t.Add<DanceModusMentis>((Agility, 3), (Sound, 2), (Beauty, 2), (Mirth, 2), (Folk, 1), (Play, 1), (Noble, 1));
        // Distance as arithmetic, the breath held: a shot is reckoned before it is loosed.
        t.Add<DeadeyeModusMentis>((Sight, 3), (Measure, 3), (Stillness, 2), (Violence, 2), (Hunt, 1), (War, 1));
        // A beast's mind: the seize and the whip of the spine that ends caught prey.
        t.Add<DeathShakeModusMentis>((Violence, 3), (Might, 3), (Hunt, 2), (Death, 1), (Beasts, 1), (Vermin, 1), (Body, 1));
        t.Add<DecipherModusMentis>((Letters, 3), (Inquiry, 3), (Secret, 2), (Past, 2), (Sight, 1), (Stillness, 1));
        // Perfect form given to those above, whatever is thought of them.
        t.Add<DeferenceModusMentis>((Plea, 3), (Rule, 3), (Noble, 3), (Charm, 1), (Deceit, 1), (Folk, 1));
        t.Add<DelvingModusMentis>((Stone, 3), (Might, 3), (Dark, 2), (Metal, 1), (Craft, 1), (Danger, 1), (Sight, 1));
        // The hours of the day are its matter: Sky for the sun's turning, Sound for the bell.
        t.Add<DevotionModusMentis>((Sacred, 3), (Stillness, 3), (Plea, 2), (Sky, 2), (Comfort, 1), (Sound, 1));
        t.Add<DiagnosisModusMentis>((Body, 3), (Remedy, 3), (Sight, 2), (Scent, 2), (Inquiry, 1), (Folk, 1));
        // A beast's mind: the cache buried and found again, disturbed ground read for what it hides.
        t.Add<DiggingModusMentis>((Earth, 3), (Secret, 3), (Stores, 2), (Might, 2), (Forage, 1), (Sight, 1));
        // Its province is honest work, at the bench, in the field and with the stock: wide, not broad.
        t.Add<DiligenceModusMentis>((Craft, 3), (Might, 2), (Farming, 2), (Livestock, 1), (Trade, 1), (Plea, 1), (Candor, 1), (Stillness, 1));
        t.Add<DiplomacyModusMentis>((Charm, 3), (Comfort, 3), (Inquiry, 2), (War, 1), (Folk, 1), (Stillness, 1), (Plea, 1));
        t.Add<DirtyLaborModusMentis>((Rot, 3), (Might, 3), (Body, 2), (Death, 2), (Livestock, 1), (Earth, 1));
        // Self-control with no province; provocation is outlasted, never answered.
        t.AddBroad<DisciplineModusMentis>((Stillness, 3), (Pride, 2), (Body, 1), (Rule, 1), (Wrath, -2));
        // What it notices is the common and the low; the affinity is attention, not liking.
        t.Add<DisdainModusMentis>((Pride, 3), (Folk, 3), (Noble, 2), (Wrath, 2), (Outcast, 2));
        t.Add<DisputationModusMentis>((Inquiry, 3), (Letters, 3), (Candor, 2), (Pride, 2), (Rule, 1), (Mirth, 1));
        t.Add<DoughcraftModusMentis>((Food, 3), (Craft, 2), (Deftness, 2), (Fire, 2), (Farming, 1), (Stillness, 1), (Might, 1));
        t.Add<DowsingModusMentis>((Water, 3), (Earth, 3), (Plants, 2), (Trees, 1), (Vermin, 1), (Sight, 1), (Inquiry, 1));
        t.Add<DrainageModusMentis>((Water, 3), (Earth, 3), (Might, 3), (Farming, 1), (Plants, 1), (Sight, 1));
        t.Add<DramaturgyModusMentis>((Folk, 3), (Beauty, 2), (Deceit, 2), (Charm, 2), (Sight, 1), (Pride, 1), (Cloth, 1));
        // A gut feeling: it can settle on anything, and reads dark, silence and enclosure first.
        t.AddBroad<DreadModusMentis>((Dark, 3), (Danger, 2), (Uncanny, 1), (Sound, 1));
        t.Add<DreamloreModusMentis>((Uncanny, 3), (Past, 2), (Inquiry, 2), (Stillness, 2), (Dark, 2), (Secret, 1));
        t.Add<DrillModusMentis>((War, 3), (Agility, 3), (Rule, 2), (Folk, 1), (Stillness, 1), (Danger, 1), (Might, 1));
        t.Add<DrovingModusMentis>((Livestock, 3), (Passage, 3), (Water, 2), (Care, 2), (Sky, 1), (Sound, 1));
        t.Add<DucksAndDrakesModusMentis>((Play, 3), (Water, 3), (Stone, 2), (Deftness, 2), (Sight, 1), (Measure, 1));
        t.Add<DungingModusMentis>((Rot, 3), (Farming, 3), (Earth, 2), (Scent, 2), (Livestock, 1), (Sight, 1));
        t.Add<EavesdroppingModusMentis>((Sound, 3), (Secret, 3), (Stealth, 2), (Folk, 2), (Deceit, 1), (Stillness, 1));
        // A lens on anything present: the ending seen inside it.
        t.AddBroad<ElegyModusMentis>((Sorrow, 3), (Past, 2), (Death, 1), (Beauty, 1));
        t.Add<EmbalmingModusMentis>((Death, 3), (Body, 3), (Deftness, 2), (Rot, 2), (Cloth, 1), (Craft, 1));
        t.Add<EmpathyModusMentis>((Folk, 3), (Comfort, 3), (Body, 2), (Sorrow, 1), (Care, 1), (Sound, 1), (Charm, 1));
    }
}
