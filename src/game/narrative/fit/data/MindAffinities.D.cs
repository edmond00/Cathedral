namespace Cathedral.Game.Narrative.Fit;

using Cathedral.Game.Narrative.ModiMentis;
using static Cathedral.Game.Narrative.Fit.Aspect;

public static partial class MindAffinities
{
    static partial void FillD(ProfileTable<ModusMentis> t)
    {
        t.Add<EnciphermentModusMentis>((Letters, 3), (Secret, 3), (Inquiry, 2), (Deceit, 2), (Measure, 2));
        // The strength that lasts, not the one that lifts: patience first, labour second.
        t.Add<EnduranceModusMentis>((Stillness, 3), (Might, 2), (Passage, 2), (Body, 2), (Ice, 1), (Agility, 1), (Waste, 1));
        t.Add<EnterpriseModusMentis>((Trade, 3), (Wealth, 2), (Passage, 2), (Inquiry, 2), (Stores, 1), (Measure, 1), (Charm, 1));
        t.Add<ExorcismModusMentis>((Uncanny, 3), (Sacred, 3), (Threat, 2), (Rule, 1), (Danger, 1), (Water, 1), (Pride, 1));
        t.Add<ExplorationModusMentis>((Passage, 3), (Water, 2), (Sight, 2), (Height, 1), (Sky, 1), (Trees, 1), (Stone, 1), (Dark, 1));
        t.Add<ExtortionModusMentis>((Threat, 3), (Wealth, 3), (Outcast, 2), (Folk, 1), (Trade, 1), (Theft, 1), (Charm, 1));
        // Neither cruelty nor rage, by its own account: no Wrath.
        t.Add<ExultationModusMentis>((Violence, 3), (Might, 3), (Danger, 2), (War, 1), (Death, 1), (Mirth, 1), (Body, 1));
        t.Add<FablesAndTalesModusMentis>((Past, 3), (Folk, 2), (Charm, 2), (Comfort, 2), (Play, 1), (Uncanny, 1), (Mirth, 1));
        t.Add<FalconryModusMentis>((Birds, 3), (Care, 3), (Hunt, 2), (Stillness, 2), (Sight, 1), (Hide, 1));
        t.Add<FarrieryModusMentis>((Livestock, 3), (Metal, 3), (Craft, 2), (Deftness, 2), (Fire, 1), (Body, 1));
        t.Add<FealtyModusMentis>((Noble, 3), (Rule, 3), (Candor, 2), (Pride, 1), (Plea, 1), (Sacred, 1), (War, 1));
        t.Add<FellingModusMentis>((Trees, 3), (Wood, 3), (Might, 2), (Danger, 2), (Sight, 1), (Craft, 1));
        // It slows the hand that would kill; it does not stay it, so -2 and not Mercy's -3.
        t.Add<FellowFeelingModusMentis>((Beasts, 3), (Care, 3), (Livestock, 2), (Birds, 2), (Vermin, 2), (Violence, -2));
        t.Add<FencraftModusMentis>((Water, 3), (Earth, 2), (Plants, 2), (Passage, 2), (Agility, 1), (Danger, 1), (Forage, 1));
        // "You are not angry": no Wrath here either.
        t.Add<FerocityModusMentis>((Violence, 3), (Danger, 3), (Might, 2), (War, 2), (Beasts, 1), (Agility, 1));
        t.Add<FieldcraftModusMentis>((Farming, 3), (Earth, 2), (Plants, 2), (Sky, 2), (Might, 2), (Care, 1));
        // A manner with no matter of its own, so broad; control over force is the one thing it will not trade.
        t.AddBroad<FinesseModusMentis>((Deftness, 3), (Mechanism, 2), (Craft, 1), (Beauty, 1), (Might, -2));
        t.Add<FirecraftModusMentis>((Fire, 3), (Wood, 2), (Craft, 2), (Food, 1), (Home, 1), (Metal, 1), (Stillness, 1), (Sight, 1));
        t.Add<FlatteryModusMentis>((Charm, 3), (Deceit, 2), (Noble, 2), (Folk, 2), (Pride, 1), (Beauty, 1), (Wealth, 1));
        t.Add<FletchingModusMentis>((Craft, 3), (Deftness, 3), (Wood, 2), (Birds, 2), (War, 1), (Sight, 1));
        t.Add<FloodwatchModusMentis>((Water, 3), (Sky, 3), (Danger, 2), (Height, 2), (Waste, 1), (Stone, 1));
        t.Add<ForageLoreModusMentis>((Forage, 3), (Plants, 3), (Food, 2), (Trees, 2), (Farming, 1), (Sight, 1));
        // Violence at 2 because breaking is its whole act, and the verb table counts a break two-fifths violence.
        t.Add<ForcingModusMentis>((Might, 3), (Violence, 2), (Architecture, 2), (Stores, 2), (Secret, 1), (Mechanism, 1), (Wood, 1));
        t.Add<FordingModusMentis>((Water, 3), (Passage, 3), (Agility, 2), (Danger, 2), (Sight, 1), (Inquiry, 1));
        // Planning has no province: what will be needed, what will run out, the road and its reckoning.
        t.AddBroad<ForesightModusMentis>((Inquiry, 3), (Stores, 2), (Measure, 1), (Passage, 1));
        t.Add<ForgeEarModusMentis>((Sound, 3), (Craft, 3), (Metal, 2), (Cloth, 1), (Wood, 1), (Mechanism, 1), (Folk, 1));
        t.Add<ForgeryModusMentis>((Letters, 3), (Deceit, 3), (Deftness, 2), (Craft, 1), (Rule, 1), (Secret, 1), (Theft, 1));
        t.Add<FortificationModusMentis>((War, 3), (Architecture, 3), (Stone, 2), (Height, 1), (Passage, 1), (Sight, 1), (Inquiry, 1));
        t.Add<FoulPlayModusMentis>((Deceit, 3), (Play, 3), (Stealth, 2), (Deftness, 1), (Violence, 1), (Outcast, 1), (Secret, 1));
        t.Add<FowlingModusMentis>((Birds, 3), (Forage, 3), (Height, 2), (Food, 2), (Agility, 1), (Danger, 1));
        t.Add<FriendshipModusMentis>((Folk, 3), (Charm, 3), (Comfort, 2), (Candor, 2), (Care, 1), (Mirth, 1));
        t.Add<GamblingModusMentis>((Play, 3), (Wealth, 3), (Measure, 2), (Danger, 2), (Deceit, 1), (Mirth, 1));
        t.Add<GatekeepingModusMentis>((Passage, 3), (Folk, 2), (Inquiry, 2), (Threat, 2), (Rule, 1), (War, 1), (Secret, 1));
        t.Add<GeometricSchemeModusMentis>((Measure, 3), (Architecture, 2), (Inquiry, 2), (Sight, 2), (Mechanism, 1), (Letters, 1), (Craft, 1));
        t.Add<GleaningModusMentis>((Forage, 3), (Farming, 3), (Food, 2), (Plants, 1), (Outcast, 1), (Sight, 1), (Rule, 1));
        t.Add<GlissadeModusMentis>((Agility, 3), (Play, 3), (Ice, 2), (Mirth, 1), (Height, 1), (Waste, 1), (Danger, 1));
        // The nose first: what tells it from Gourmandise, which is the table and the company at it.
        t.Add<GluttonyModusMentis>((Food, 3), (Scent, 3), (Drink, 2), (Stores, 2), (Home, 1), (Folk, 1));
        // Everything worth having is inside something: the shell and the shut thing as much as the meal.
        t.Add<GnawingModusMentis>((Food, 3), (Stores, 3), (Stillness, 2), (Body, 1), (Death, 1), (Forage, 1), (Secret, 1));
        t.Add<GoldFeverModusMentis>((Wealth, 3), (Metal, 3), (Stone, 2), (Might, 1), (Sight, 1), (Dark, 1), (Theft, 1));
        t.Add<GoringModusMentis>((Violence, 3), (Might, 3), (Danger, 2), (Beasts, 2), (Agility, 1), (Pride, 1));
        t.Add<GossipModusMentis>((Folk, 3), (Secret, 3), (Sound, 2), (Charm, 2), (Inquiry, 1), (Home, 1));
        t.Add<GourmandiseModusMentis>((Food, 3), (Drink, 3), (Home, 2), (Stores, 1), (Folk, 1), (Mirth, 1), (Scent, 1));
        t.Add<GraftingModusMentis>((Trees, 3), (Deftness, 3), (Farming, 3), (Care, 1), (Wood, 1), (Plants, 1));
        t.Add<GraveRobbingModusMentis>((Death, 3), (Theft, 3), (Earth, 2), (Wealth, 2), (Dark, 1), (Stealth, 1));
        t.Add<GravesightModusMentis>((Death, 3), (Body, 3), (Inquiry, 2), (Sight, 2), (Rot, 1), (Violence, 1));
        t.Add<GraveworkModusMentis>((Death, 3), (Earth, 3), (Might, 2), (Rot, 1), (Sacred, 1), (Craft, 1), (Outcast, 1));
    }
}
