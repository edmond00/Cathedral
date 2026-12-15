namespace Cathedral.Game.Narrative.Fit;

using Cathedral.Game.Narrative.ModiMentis;
using static Cathedral.Game.Narrative.Fit.Aspect;

public static partial class MindAffinities
{
    static partial void FillF(ProfileTable<ModusMentis> t)
    {
        t.Add<InsectChorusModusMentis>((Vermin, 3), (Sound, 3), (Plants, 2), (Water, 2), (Sky, 1), (Danger, 1));
        t.Add<InsolenceModusMentis>((Candor, 3), (Wrath, 3), (Pride, 2), (Mirth, 1), (Folk, 1), (Noble, 1), (Rule, 1), (Plea, -2));   // never once deferred
        t.AddBroad<InstinctModusMentis>((Danger, 3), (Uncanny, 2), (Stillness, 1), (Passage, 1));
        t.Add<IntercessionModusMentis>((Plea, 3), (Folk, 3), (Candor, 2), (Rule, 2), (Noble, 1), (Charm, 1));
        t.Add<InterrogationModusMentis>((Inquiry, 3), (Threat, 3), (Secret, 2), (Stillness, 1), (Folk, 1), (Rule, 1), (Violence, 1));   // not squeamish about the means
        t.Add<IntrigueModusMentis>((Secret, 3), (Deceit, 2), (Noble, 2), (Folk, 2), (Inquiry, 1), (Rule, 1), (Wealth, 1));
        t.AddBroad<IntrospectionModusMentis>((Inquiry, 3), (Stillness, 2), (Candor, 2));   // the inward eye has no province outside itself
        t.Add<InvectiveModusMentis>((Wrath, 3), (Candor, 2), (Pride, 2), (Threat, 2), (Inquiry, 1), (Folk, 1), (Past, 1));   // anger that argues, and keeps every earlier slight
        t.Add<IronFistModusMentis>((Violence, 3), (Might, 3), (Body, 2), (War, 2), (Agility, 1), (Danger, 1));   // drilled, where brawling is angry
        t.AddBroad<IronNervesModusMentis>((Danger, 3), (Stillness, 2), (War, 1), (Inquiry, 1));   // composure serves any act
        t.Add<IronStomachModusMentis>((Rot, 3), (Food, 3), (Drink, 2), (Body, 2), (Scent, 1), (Fungi, 1));
        t.Add<JailcraftModusMentis>((Rule, 3), (Mechanism, 3), (Secret, 2), (Sound, 1), (Measure, 1), (Outcast, 1), (War, 1));
        t.Add<JourneymanEyeModusMentis>((Craft, 3), (Sight, 3), (Inquiry, 2), (Wood, 1), (Architecture, 1), (Beauty, 1), (Trade, 1));   // an eye with a province: made things
        t.Add<JurisprudenceModusMentis>((Rule, 3), (Letters, 2), (Past, 2), (Inquiry, 2), (Plea, 2), (Candor, 1));
        t.Add<KeenEarModusMentis>((Sound, 3), (Stillness, 2), (Birds, 2), (Dark, 2), (Sky, 1), (Secret, 1), (Hunt, 1));   // the skill's reference row
        t.Add<KeenNoseModusMentis>((Scent, 3), (Rot, 2), (Food, 2), (Past, 2), (Fire, 1), (Livestock, 1), (Remedy, 1));   // a smell is a memory first
        t.Add<KeywiseModusMentis>((Mechanism, 3), (Inquiry, 3), (Craft, 2), (Secret, 2), (Metal, 1), (Sight, 1));   // the theory of a lock; the hands are Lockpicking's
        t.AddBroad<KnackModusMentis>((Deftness, 3), (Agility, 2), (Craft, 1), (Mechanism, 1));   // a manner with no matter of its own
        t.Add<KnotworkModusMentis>((Cloth, 3), (Deftness, 3), (Craft, 2), (Sea, 1), (Height, 1), (Might, 1), (Fish, 1));   // rope is cordage: Cloth
        t.Add<LambingModusMentis>((Livestock, 3), (Care, 3), (Body, 2), (Stillness, 1), (Dark, 1), (Deftness, 1), (Comfort, 1));
        t.Add<LargesseModusMentis>((Wealth, 3), (Noble, 3), (Pride, 2), (Charm, 1), (Folk, 1), (Outcast, 1), (Comfort, 1));
        t.Add<LaunderingModusMentis>((Cloth, 3), (Water, 3), (Might, 2), (Home, 1), (Secret, 1), (Craft, 1), (Inquiry, 1));   // a stain read for what it gives away
        t.Add<LineageLoreModusMentis>((Past, 3), (Folk, 3), (Body, 2), (Noble, 1), (Inquiry, 1), (Home, 1), (Death, 1));   // a face read for its parentage
        t.Add<LinguisticModusMentis>((Letters, 3), (Inquiry, 3), (Folk, 2), (Sound, 1), (Charm, 1), (Mirth, 1), (Secret, 1));
        t.Add<LiturgyModusMentis>((Sacred, 3), (Sound, 2), (Past, 2), (Beauty, 2), (Death, 1), (Plea, 1), (Folk, 1));
        t.Add<LockpickingModusMentis>((Mechanism, 3), (Deftness, 3), (Secret, 2), (Sound, 2), (Stealth, 1), (Stillness, 1));
        t.Add<LootingModusMentis>((Theft, 3), (Wealth, 3), (Death, 2), (Secret, 2), (Forage, 1), (Deftness, 1));
        t.Add<LopeModusMentis>((Agility, 3), (Hunt, 3), (Passage, 3), (Beasts, 1), (Body, 1), (Might, 1));
        t.Add<LowBlowModusMentis>((Violence, 3), (Body, 3), (Deceit, 2), (Death, 1), (Danger, 1), (Outcast, 1), (Agility, 1));
        t.Add<LoyaltyModusMentis>((Folk, 3), (Care, 3), (Past, 2), (Body, 2), (Home, 1), (Sight, 1));   // has an object, its own people: not broad
        t.Add<LullabyModusMentis>((Comfort, 3), (Sound, 3), (Care, 2), (Stillness, 2), (Home, 1), (Beasts, 1), (Threat, -2));   // eases, never commands
        t.Add<LutePlayingModusMentis>((Sound, 3), (Beauty, 3), (Deftness, 2), (Folk, 1), (Mirth, 1), (Sorrow, 1), (Charm, 1));
        t.Add<ManhuntModusMentis>((Hunt, 3), (Outcast, 2), (Inquiry, 2), (Folk, 2), (Sight, 1), (Rule, 1), (Passage, 1));
        t.Add<MarchstoneModusMentis>((Farming, 3), (Folk, 2), (Past, 2), (Rule, 2), (Passage, 1), (Earth, 1), (Trade, 1));   // whose field, by what custom, bounded where
        t.Add<MarksmanModusMentis>((Sight, 3), (Violence, 3), (Stillness, 2), (War, 2), (Hunt, 1), (Sky, 1));
        t.Add<MasqueradeModusMentis>((Deceit, 3), (Folk, 3), (Stealth, 2), (Body, 2), (Sight, 1), (Secret, 1));
        t.Add<MeditationModusMentis>((Stillness, 3), (Sacred, 2), (Sight, 2), (Beauty, 2), (Inquiry, 2), (Sound, 1));
        t.Add<MercyModusMentis>((Comfort, 3), (Care, 3), (Outcast, 2), (Body, 2), (Folk, 1), (Sorrow, 1), (Violence, -3));   // the skill's reference row
        t.Add<MetalcraftModusMentis>((Metal, 3), (Craft, 3), (Fire, 2), (Might, 2), (Deftness, 1), (Trade, 1));   // the skill's reference row
        t.Add<MidwiferyModusMentis>((Body, 3), (Care, 3), (Remedy, 2), (Comfort, 2), (Deftness, 1), (Home, 1));
        t.Add<MillcraftModusMentis>((Mechanism, 3), (Food, 3), (Farming, 2), (Craft, 1), (Stone, 1), (Sound, 1), (Measure, 1));
        t.Add<MimicryModusMentis>((Sound, 3), (Deceit, 3), (Birds, 2), (Folk, 2), (Mirth, 1), (Dark, 1));
        t.AddBroad<MisanthropyModusMentis>((Secret, 2), (Stillness, 2), (Inquiry, 1), (Candor, 1), (Sorrow, 1), (Folk, -3));   // turns to anything but people
        t.Add<MoonwaterModusMentis>((Water, 3), (Agility, 3), (Dark, 3), (Danger, 1), (Ice, 1), (Body, 1));
        t.Add<MortificationModusMentis>((Sacred, 3), (Body, 3), (Stillness, 2), (Ice, 1), (Stone, 1), (Plea, 1), (Cloth, 1), (Food, -2), (Home, -2));   // the fast; the soft bed and the warm hearth
        t.Add<MourningModusMentis>((Death, 3), (Sorrow, 3), (Past, 2), (Folk, 2), (Sacred, 1), (Home, 1));
    }
}
