namespace Cathedral.Game.Narrative.Fit;

using Cathedral.Game.Narrative.ModiMentis;
using static Cathedral.Game.Narrative.Fit.Aspect;

public static partial class MindAffinities
{
    static partial void FillJ(ProfileTable<ModusMentis> t)
    {
        t.Add<StatecraftModusMentis>((Rule, 3), (Noble, 2), (War, 2), (Wealth, 2), (Folk, 1), (Measure, 1), (Inquiry, 1));
        t.Add<SteadyHandModusMentis>((Deftness, 3), (Might, 3), (Stillness, 2), (Craft, 2), (Agility, 2));   // a manner, but an acting one: broad would make it willing for a blow or a theft
        t.Add<StealthModusMentis>((Stealth, 3), (Dark, 2), (Sound, 2), (Secret, 2), (Hunt, 1), (Stillness, 1), (Agility, 1));
        t.Add<StevedoringModusMentis>((Might, 3), (Sea, 3), (Stores, 3), (Mechanism, 1), (Measure, 1), (Trade, 1));
        t.Add<StewardryModusMentis>((Rule, 3), (Measure, 3), (Farming, 2), (Folk, 1), (Stores, 1), (Threat, 1), (Candor, 1));   // speaks by command and plainly
        t.Add<StillnessModusMentis>((Stillness, 3), (Stealth, 3), (Hunt, 2), (Body, 2), (Beasts, 1), (Birds, 1));   // the body's patience, for hunting and hiding: not the broad patience
        t.Add<StonefaceModusMentis>((Deceit, 3), (Body, 2), (Secret, 2), (Stillness, 2), (Play, 1), (Trade, 1), (Folk, 1));   // the governed face: card table, market
        t.Add<StoneworkModusMentis>((Stone, 3), (Might, 3), (Craft, 2), (Architecture, 2), (Earth, 1), (Measure, 1));
        t.Add<StreetwiseModusMentis>((Outcast, 3), (Danger, 3), (Folk, 2), (Passage, 1), (Theft, 1), (Deceit, 1), (Sight, 1));
        t.Add<SummitFeverModusMentis>((Height, 3), (Agility, 3), (Stone, 2), (Danger, 2), (Sky, 1), (Ice, 1));
        t.AddBroad<SuperstitionModusMentis>((Uncanny, 3), (Danger, 2), (Birds, 2));   // reads anything for a sign
        t.Add<SurefootModusMentis>((Agility, 3), (Height, 2), (Stone, 2), (Ice, 2), (Danger, 2), (Earth, 1));
        t.Add<SurgeryModusMentis>((Body, 3), (Remedy, 3), (Deftness, 3), (Care, 2), (War, 1));   // the arrowhead drawn
        t.Add<SurvivalismModusMentis>((Food, 3), (Forage, 3), (Water, 2), (Fire, 2), (Vermin, 1), (Body, 1));
        t.Add<SwarmSenseModusMentis>((Vermin, 3), (Sight, 2), (Rot, 2), (Death, 2), (Food, 1), (Forage, 1), (Hunt, 1));   // flies over what died, the bee line to honey
        t.Add<SwineLoreModusMentis>((Livestock, 3), (Food, 2), (Care, 2), (Trees, 2), (Danger, 1), (Beasts, 1), (Farming, 1));   // mast under the oaks; the boar
        t.Add<SwingingModusMentis>((Agility, 3), (Play, 2), (Height, 2), (Trees, 2), (Danger, 1), (Cloth, 1), (Water, 1));
        t.Add<SwordsmanshipModusMentis>((Violence, 3), (War, 3), (Agility, 2), (Deftness, 1), (Measure, 1), (Metal, 1), (Danger, 1));
        t.Add<TacticsModusMentis>((War, 3), (Danger, 3), (Violence, 2), (Passage, 1), (Height, 1), (Inquiry, 1), (Sight, 1));
        t.Add<TailLashingModusMentis>((Violence, 3), (Danger, 3), (Might, 2), (Agility, 2), (Body, 1), (Sound, 1));
        t.Add<TailoringModusMentis>((Cloth, 3), (Craft, 3), (Deftness, 2), (Measure, 2), (Body, 1), (Trade, 1));
        t.Add<TaintSenseModusMentis>((Rot, 3), (Scent, 3), (Food, 2), (Water, 1), (Body, 1), (Remedy, 1), (Stores, 1));
        t.Add<TallycraftModusMentis>((Measure, 3), (Stores, 3), (Trade, 2), (Letters, 1), (Inquiry, 1), (Rule, 1), (Wealth, 1));
        t.Add<TanningModusMentis>((Hide, 3), (Craft, 3), (Rot, 2), (Deftness, 1), (Might, 1), (Stillness, 1), (Trade, 1));
        t.Add<TapsteringModusMentis>((Drink, 3), (Folk, 3), (Sound, 2), (Trade, 2), (Measure, 1), (Secret, 1));
        t.Add<TeaLoreModusMentis>((Drink, 3), (Scent, 3), (Plants, 2), (Farming, 2), (Forage, 1), (Fire, 1));
        t.AddBroad<TemerityModusMentis>((Danger, 3), (Secret, 2), (Mechanism, 1), (Body, 1));   // boldness has no province; the door that should have held
        t.Add<TerracingModusMentis>((Farming, 3), (Height, 2), (Stone, 2), (Earth, 2), (Water, 2), (Architecture, 1));
        t.AddBroad<TerritorialityModusMentis>((Home, 2), (Rule, 2), (Passage, 2), (Danger, 1));   // any place is somebody's: its own ground, the claim, the edge and its markers
        t.Add<TheologyModusMentis>((Sacred, 3), (Inquiry, 3), (Letters, 2), (Candor, 2), (Past, 2));
        t.Add<ThermodynamicsModusMentis>((Fire, 3), (Inquiry, 3), (Mechanism, 2), (Measure, 2), (Ice, 1), (Might, 1));   // heat, and work done
        t.Add<ThreadworkModusMentis>((Cloth, 3), (Craft, 3), (Deftness, 3), (Stillness, 2), (Mechanism, 1));
        t.Add<ThreatDisplayModusMentis>((Threat, 3), (Danger, 3), (Body, 2), (Violence, 2), (Pride, 1), (Might, 1));
        t.Add<ThresheryModusMentis>((Farming, 3), (Might, 3), (Food, 2), (Craft, 1), (Deftness, 1), (Forage, 1), (Sky, 1));   // the wind that takes the chaff
        t.Add<ThriftModusMentis>((Wealth, 3), (Stores, 2), (Craft, 2), (Measure, 2), (Trade, 1), (Cloth, 1), (Forage, 1));   // a care with an object, money and materials: not broad
        t.Add<ThrongModusMentis>((Folk, 3), (Stealth, 3), (Agility, 2), (Passage, 2), (Sight, 1), (Secret, 1));
        t.Add<TidewatchingModusMentis>((Sea, 3), (Fish, 2), (Measure, 2), (Danger, 2), (Sky, 1), (Earth, 1), (Passage, 1));
        t.Add<TillageModusMentis>((Earth, 3), (Farming, 3), (Might, 3), (Livestock, 1), (Craft, 1), (Stone, 1));
        t.Add<TimberEarModusMentis>((Sound, 3), (Danger, 2), (Wood, 2), (Architecture, 2), (Ice, 1), (Cloth, 1), (Height, 1));   // beam, roof, rope, ice, ladder
        t.Add<TithingModusMentis>((Measure, 3), (Sacred, 3), (Farming, 2), (Rule, 2), (Livestock, 1), (Deceit, 1));   // knows every trick to underpay
        t.Add<ToothDrawingModusMentis>((Body, 3), (Remedy, 3), (Deftness, 2), (Might, 1), (Care, 1), (Rot, 1), (Inquiry, 1));
        t.Add<TopographiaModusMentis>((Height, 3), (Earth, 2), (Stone, 2), (Sight, 2), (Passage, 1), (Water, 1), (War, 1));   // a way of looking, but at ground only
        t.Add<TrailcraftModusMentis>((Passage, 3), (Sight, 2), (Earth, 2), (Past, 2), (Inquiry, 1), (Folk, 1), (Water, 1));   // follows people, not quarry: no Hunt
        t.Add<TranshumanceModusMentis>((Livestock, 3), (Height, 2), (Plants, 2), (Sky, 2), (Water, 1), (Passage, 1), (Ice, 1));
        t.Add<TreasureHuntingModusMentis>((Wealth, 3), (Secret, 3), (Past, 2), (Earth, 1), (Metal, 1), (Inquiry, 1), (Death, 1));   // the buried, the grave dug
        t.Add<TrenchermanModusMentis>((Food, 3), (Scent, 3), (Drink, 2), (Home, 2), (Stores, 1), (Trade, 1));
    }
}
