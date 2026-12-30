namespace Cathedral.Game.Narrative.Fit;

using Cathedral.Game.Narrative.ModiMentis;
using static Cathedral.Game.Narrative.Fit.Aspect;

public static partial class MindAffinities
{
    // The lore of each medium of art, and the family of iconography minds (built per subject: their
    // own row is IconographyModusMentis.OwnAspects; this one stands for the type in the audits).
    static partial void FillArt(ProfileTable<ModusMentis> t)
    {
        t.Add<FrescoLoreModusMentis>((Beauty, 3), (Past, 3), (Architecture, 2), (Sight, 2), (Sacred, 1), (Measure, 1));
        t.Add<PaintingLoreModusMentis>((Beauty, 3), (Sight, 3), (Past, 3), (Wealth, 1), (Noble, 1), (Comfort, 1));
        t.Add<MarbleLoreModusMentis>((Beauty, 3), (Stone, 3), (Sight, 2), (Craft, 1), (Past, 2), (Noble, 1));
        t.Add<TapestryLoreModusMentis>((Beauty, 3), (Cloth, 3), (Craft, 2), (Past, 2), (Home, 1), (Sight, 1));
        t.Add<PrintLoreModusMentis>((Trade, 3), (Folk, 3), (Beauty, 2), (Letters, 2), (Past, 1), (Deceit, 1));
        t.Add<InkLoreModusMentis>((Letters, 3), (Sight, 3), (Beauty, 2), (Deftness, 2), (Stillness, 1), (Past, 1));
        t.Add<StainedGlassLoreModusMentis>((Beauty, 3), (Sacred, 3), (Sky, 2), (Sight, 2), (Stillness, 1), (Past, 1));
        t.Add<BronzeLoreModusMentis>((Beauty, 3), (Metal, 3), (Craft, 2), (Past, 2), (Sky, 1), (Pride, 1));
        t.Add<StatuaryLoreModusMentis>((Stone, 3), (Past, 3), (Beauty, 3), (Folk, 1), (Sky, 1), (Pride, 1));
        t.Add<MosaicLoreModusMentis>((Beauty, 3), (Craft, 3), (Stone, 2), (Past, 2), (Measure, 1), (Sight, 1));
        t.Add<ReliefLoreModusMentis>((Past, 3), (Stone, 3), (Beauty, 2), (Architecture, 2), (Rule, 1), (Sight, 1));
        t.Add<AltarLoreModusMentis>((Sacred, 3), (Beauty, 3), (Stone, 2), (Past, 2), (Folk, 1), (Stillness, 1));
        t.Add<IconographyModusMentis>((Beauty, 2), (Sight, 2), (Past, 3));
    }
}
